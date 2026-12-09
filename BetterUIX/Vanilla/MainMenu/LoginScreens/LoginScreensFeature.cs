using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.LoginScreens;

/// <summary>
/// The account screens in the BetterUIX look (<see cref="UixVanillaUiConfig.ReplaceMainMenuLoginUpdate"/>, applied by
/// <see cref="MainMenuHost"/> through the main-menu gate): vanilla's login form (<c>GuiScreenLogin</c>) and the game update download
/// (<c>GuiScreenGetUpdate</c>) recomposed as a themed card over the menu background (<see cref="LoginScreenBuilder"/>,
/// <see cref="UixLoginScreenLayout"/>). Vanilla's screens, composer codes, element keys and types, input handlers, key handling
/// (Enter logs in), render loop and every line of credential handling stay vanilla's: <c>OnLogin</c> still reads the fields with
/// <c>GetTextInput(key).GetText()</c> and calls the session manager; nothing here reads, copies or stores a credential.
/// <list type="bullet">
/// <item>PREFIX on the private <c>GuiScreenLogin.compose()</c> (run from its constructor and again by vanilla when the server asks for a
/// TOTP code): builds our composer for the screen's current mode (<c>requireTOTPCode</c>), then runs vanilla's own two post-compose
/// lines unchanged (<c>GetTextInput("password")?.HideCharacters()</c>, <c>GetTextInput("email")?.SetValue(ClientSettings.UserEmail)</c>)
/// and skips vanilla's compose. Any failure lets vanilla's compose run (its same-code <c>Create</c> disposes ours).</item>
/// <item>PREFIX on the private <c>GuiScreenGetUpdate.Compose()</c> (run once from its constructor): same pattern.</item>
/// <item>FINALIZERS on <c>GuiScreenLogin.RenderToDefaultFramebuffer</c> and on <c>GuiScreen</c>'s <c>RenderToDefaultFramebuffer</c>,
/// <c>OnKeyDown</c> / <c>OnKeyPress</c> / <c>OnKeyUp</c>, <c>OnMouseDown</c> / <c>OnMouseUp</c> / <c>OnMouseMove</c> /
/// <c>OnMouseWheel</c> (crash containment, DES-0012 lesson c18.3): only when the screen shows OUR composer and the exception passed
/// through BetterUIX code is it swallowed: logged once, the feature switched off for the activation and vanilla's own compose run
/// again (vanilla's form, e-mail prefilled from the settings like vanilla's). Every other exception is returned unchanged.</item>
/// </list>
/// The login screen is cached by the game (<c>LoadAndCacheScreen</c>): a login screen created before the main-menu patches were in
/// place (the start-up login runs before mods load) keeps vanilla's look for the process; it is never recomposed afterwards, because
/// that would drop what vanilla keeps in its fields. A fresh screen (logout from the menu with a session that was valid at start-up)
/// shows ours.
/// </summary>
internal static class LoginScreensFeature
{
    public const string Name = "main menu login and update screens";

    private static readonly Assembly OwnAssembly = typeof(LoginScreensFeature).Assembly;

    private static ConditionalWeakTable<GuiScreen, GuiComposer> restyled = new();
    private static Type? loginType, updateType;
    private static MethodInfo? loginCompose, updateCompose;
    private static MethodInfo? onLogin, onForgotPwd, onQuit, onCancel;
    private static FieldInfo? requireTotp;
    private static bool warned;

    /// <summary>True after the first failure (logged once): no further restyles this activation.</summary>
    public static bool Failed { get; private set; }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Reset();
        loginType = AccessTools.TypeByName("Vintagestory.Client.GuiScreenLogin");
        updateType = AccessTools.TypeByName("Vintagestory.Client.GuiScreenGetUpdate");
        loginCompose = loginType is null ? null : AccessTools.DeclaredMethod(loginType, "compose", Type.EmptyTypes);
        updateCompose = updateType is null ? null : AccessTools.DeclaredMethod(updateType, "Compose", Type.EmptyTypes);
        MethodInfo? loginRender = loginType is null ? null
            : AccessTools.DeclaredMethod(loginType, "RenderToDefaultFramebuffer", new[] { typeof(float) });
        onLogin = loginType is null ? null : AccessTools.DeclaredMethod(loginType, "OnLogin", Type.EmptyTypes);
        onForgotPwd = loginType is null ? null : AccessTools.DeclaredMethod(loginType, "OnForgotPwd", Type.EmptyTypes);
        onQuit = loginType is null ? null : AccessTools.DeclaredMethod(loginType, "OnQuit", Type.EmptyTypes);
        onCancel = updateType is null ? null : AccessTools.DeclaredMethod(updateType, "OnCancel", Type.EmptyTypes);
        requireTotp = loginType is null ? null : AccessTools.DeclaredField(loginType, "requireTOTPCode");

        Type screen = typeof(GuiScreen);
        var guarded = new List<MethodInfo?>
        {
            loginRender,
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.RenderToDefaultFramebuffer), new[] { typeof(float) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnKeyDown), new[] { typeof(KeyEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnKeyPress), new[] { typeof(KeyEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnKeyUp), new[] { typeof(KeyEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnMouseDown), new[] { typeof(MouseEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnMouseUp), new[] { typeof(MouseEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnMouseMove), new[] { typeof(MouseEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnMouseWheel), new[] { typeof(MouseWheelEventArgs) }),
        };

        string? missing = loginType is null ? "GuiScreenLogin"
            : updateType is null ? "GuiScreenGetUpdate"
            : !IsVoidNoArgs(loginCompose) ? "GuiScreenLogin.compose()"
            : !IsVoidNoArgs(updateCompose) ? "GuiScreenGetUpdate.Compose()"
            : !IsButtonHandler(onLogin) ? "GuiScreenLogin.OnLogin"
            : !IsButtonHandler(onForgotPwd) ? "GuiScreenLogin.OnForgotPwd"
            : !IsButtonHandler(onQuit) ? "GuiScreenLogin.OnQuit"
            : !IsButtonHandler(onCancel) ? "GuiScreenGetUpdate.OnCancel"
            : requireTotp?.FieldType != typeof(bool) ? "GuiScreenLogin.requireTOTPCode"
            : guarded.Contains(null) ? "GuiScreen input / render methods"
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping vanilla's login and update screens.", Name, missing);
            return null;
        }

        var patched = new List<(MethodBase Original, MethodInfo Patch)>();
        try
        {
            Patch(harmony, patched, loginCompose!, nameof(LoginComposePrefix), prefix: true);
            Patch(harmony, patched, updateCompose!, nameof(UpdateComposePrefix), prefix: true);
            foreach (MethodInfo? method in guarded)
            {
                Patch(harmony, patched, method!, nameof(GuardFinalizer), prefix: false);
            }
        }
        catch
        {
            // Only our own entries: GuiScreen's methods may carry other patches of the same id.
            foreach ((MethodBase original, MethodInfo patch) in patched)
            {
                harmony.Unpatch(original, patch);
            }
            throw;
        }
        var originals = new List<MethodBase>();
        foreach ((MethodBase original, _) in patched)
        {
            originals.Add(original);
        }
        return originals;
    }

    private static void Patch(Harmony harmony, List<(MethodBase, MethodInfo)> patched, MethodInfo original, string patchName, bool prefix)
    {
        MethodInfo patch = AccessTools.DeclaredMethod(typeof(LoginScreensFeature), patchName)
            ?? throw new MissingMethodException(nameof(LoginScreensFeature), patchName);
        var method = new HarmonyMethod(patch);
        if (prefix)
        {
            harmony.Patch(original, prefix: method);
        }
        else
        {
            harmony.Patch(original, finalizer: method);
        }
        patched.Add((original, patch));
    }

    /// <summary>Patches removed (or re-applied): forget every screen, the failure and the resolved members.</summary>
    public static void Reset()
    {
        restyled = new ConditionalWeakTable<GuiScreen, GuiComposer>();
        Failed = false;
        warned = false;
    }

    private static bool IsButtonHandler(MethodInfo? method)
        => method is not null && method.GetParameters().Length == 0 && method.ReturnType == typeof(bool);

    private static bool IsVoidNoArgs(MethodInfo? method)
        => method is not null && method.GetParameters().Length == 0 && method.ReturnType == typeof(void);

    private static bool Active => !Failed && MainMenuHost.IsActive;

    /// <summary>Logs the first failure (with the exception) and switches the feature off for the activation. Never throws.</summary>
    private static void Fail(string where, Exception ex)
    {
        Failed = true;
        MainMenuScreenGuard.Report(Name, where, ex);
    }

    /// <summary>A non-fatal problem in a restyled element (it keeps vanilla's drawing for that step): logged once per activation.</summary>
    public static void Warn(string what, Exception ex)
    {
        if (warned)
        {
            return;
        }
        warned = true;
        MainMenuHost.Logger.Warning("[BetterUIX] {0}: {1} failed; drawing it like vanilla: {2}", Name, what, ex);
    }

    private static ActionConsumable Handler(GuiScreen screen, MethodInfo method)
        => (ActionConsumable)Delegate.CreateDelegate(typeof(ActionConsumable), screen, method);

    private static bool LoginComposePrefix(GuiScreen __instance)
    {
        if (!Active || __instance.GetType() != loginType)
        {
            return true;
        }
        try
        {
            ScreenManager manager = __instance.ScreenManager;
            if (!MainMenuUi.TryGetRuntime(manager.api, out UixRuntime? runtime))
            {
                return true;
            }
            bool totp = (bool)requireTotp!.GetValue(__instance)!;
            var handlers = new LoginScreenBuilder.LoginHandlers(Handler(__instance, onLogin!), Handler(__instance, onForgotPwd!),
                Handler(__instance, onQuit!));
            GuiComposer composer = LoginScreenBuilder.BuildLogin(manager, runtime.Theme, handlers, totp);
            __instance.ElementComposer = composer;
            // Vanilla's own last two lines of compose(), unchanged (credential handling stays vanilla's).
            __instance.ElementComposer.GetTextInput(LoginScreenBuilder.PasswordKey)?.HideCharacters();
            __instance.ElementComposer.GetTextInput(LoginScreenBuilder.EmailKey)?.SetValue(ClientSettings.UserEmail);
            restyled.AddOrUpdate(__instance, composer);
            return false;
        }
        catch (Exception ex)
        {
            restyled.Remove(__instance);
            Fail("composing the login screen", ex);
            return true;
        }
    }

    private static bool UpdateComposePrefix(GuiScreen __instance)
    {
        if (!Active || __instance.GetType() != updateType)
        {
            return true;
        }
        try
        {
            ScreenManager manager = __instance.ScreenManager;
            if (!MainMenuUi.TryGetRuntime(manager.api, out UixRuntime? runtime))
            {
                return true;
            }
            GuiComposer composer = LoginScreenBuilder.BuildUpdate(manager, runtime.Theme, Handler(__instance, onCancel!));
            __instance.ElementComposer = composer;
            restyled.AddOrUpdate(__instance, composer);
            return false;
        }
        catch (Exception ex)
        {
            restyled.Remove(__instance);
            Fail("composing the update screen", ex);
            return true;
        }
    }

    /// <summary>
    /// Crash containment for a restyled screen: swallows an exception that passed through BetterUIX code while the screen shows our
    /// composer, switches the feature off and puts vanilla's composer in place. Anything else is returned unchanged.
    /// </summary>
    private static Exception? GuardFinalizer(GuiScreen __instance, Exception? __exception)
    {
        if (__exception is null)
        {
            return null;
        }
        try
        {
            if (__instance is null || !restyled.TryGetValue(__instance, out GuiComposer? ours)
                || !ReferenceEquals(__instance.ElementComposer, ours) || !PassedThroughBetterUix(__exception))
            {
                return __exception;
            }
            Fail("drawing or handling input on the " + (__instance.GetType() == loginType ? "login" : "update") + " screen", __exception);
            restyled.Remove(__instance);
            MethodInfo? vanilla = __instance.GetType() == loginType ? loginCompose : updateCompose;
            // Our prefix sees Failed and lets vanilla's compose run (it replaces and disposes our composer).
            vanilla?.Invoke(__instance, null);
            return null;
        }
        catch (Exception again)
        {
            MainMenuHost.Logger.Error("[BetterUIX] {0}: putting vanilla's screen back failed too: {1}", Name, again);
            return __exception;
        }
    }

    private static bool PassedThroughBetterUix(Exception ex)
    {
        StackFrame[]? frames = new StackTrace(ex, false).GetFrames();
        if (frames is null)
        {
            return false;
        }
        foreach (StackFrame frame in frames)
        {
            MethodBase? method = frame.GetMethod();
            if (method?.DeclaringType?.Assembly == OwnAssembly && method.DeclaringType != typeof(LoginScreensFeature))
            {
                return true;
            }
        }
        return false;
    }
}
