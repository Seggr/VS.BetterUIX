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

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// Crash containment for BetterUIX's main-menu screens (crash fix round 2). Vanilla's <c>ScreenManager</c> calls a screen's
/// <c>RenderToDefaultFramebuffer</c> / <c>OnMouse*</c> / <c>OnKey*</c> / <c>OnBackPressed</c> straight from the game loop, so an exception
/// there is fatal. The screens catch it, <see cref="Report"/> it (logged ONCE per feature for the activation, with the full exception),
/// switch their feature off and show vanilla's screen; <see cref="GoHomeSafely"/> is the last resort when even that fails.
/// <para>
/// The features that restyle a vanilla screen IN PLACE (message, mod downloads, login / update, server dashboard) share the finalizer
/// rules: FINALIZERS on <see cref="GuiScreen"/>'s own render and input methods (<see cref="ScreenRenderMethod"/>,
/// <see cref="ScreenInputMethods"/>) call <see cref="Contain"/> when their screen shows their composer. Only an exception that passed
/// through BetterUIX code (the mod and the BetterUIX.Controls assembly, <see cref="PassedThroughBetterUix"/>) is swallowed, and never one
/// that escaped a vanilla handler BetterUIX called on vanilla's behalf: the vanilla handlers our elements call are wrapped with
/// <see cref="VanillaHandler(ActionConsumable)"/>, which marks what they throw as vanilla's own, so it propagates exactly as in vanilla.
/// </para>
/// </summary>
internal static class MainMenuScreenGuard
{
    private static readonly HashSet<string> Logged = new(StringComparer.Ordinal);

    /// <summary>The assemblies whose frames count as BetterUIX code (one at run time: the mod compiles the controls in).</summary>
    private static readonly Assembly[] OwnAssemblies = typeof(MainMenuScreenGuard).Assembly == typeof(UixElement).Assembly
        ? new[] { typeof(MainMenuScreenGuard).Assembly }
        : new[] { typeof(MainMenuScreenGuard).Assembly, typeof(UixElement).Assembly };

    /// <summary>Exceptions that escaped a vanilla handler called through <see cref="VanillaHandler(ActionConsumable)"/>.</summary>
    private static readonly ConditionalWeakTable<Exception, object> VanillaExceptions = new();

    private static readonly object Mark = new();

    /// <summary>Logs the first failure of <paramref name="feature"/> (later ones are dropped). Never throws.</summary>
    public static void Report(string feature, string where, Exception ex)
    {
        try
        {
            if (Logged.Add(feature))
            {
                MainMenuHost.Logger.Error("[BetterUIX] {0}: {1} failed; switched off for this session, vanilla's screen is used instead: {2}",
                    feature, where, ex);
            }
        }
        catch (Exception)
        {
            // Logging must never be the thing that crashes the menu.
        }
    }

    /// <summary>
    /// Goes to the home screen through a full menu rebuild (<see cref="MainMenuUi.RebuildMenu"/>, never the quick switch: the failed
    /// screen is cached and must be dropped so the sidebar opens vanilla's screen next); logs and swallows a failure (the player can
    /// still use the sidebar).
    /// </summary>
    public static void GoHomeSafely(ScreenManager? manager)
    {
        try
        {
            MainMenuUi.RebuildMenu(manager);
        }
        catch (Exception ex)
        {
            Report("main menu home", "going home after a failure", ex);
        }
    }

    /// <summary>Forgets what was logged (main-menu patches re-applied).</summary>
    public static void Reset() => Logged.Clear();

    // ---------- shared finalizer rules ----------

    /// <summary><see cref="GuiScreen"/>'s own <c>RenderToDefaultFramebuffer(float)</c>; null when missing.</summary>
    public static MethodInfo? ScreenRenderMethod()
        => AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.RenderToDefaultFramebuffer), new[] { typeof(float) });

    /// <summary>
    /// <see cref="GuiScreen"/>'s own input methods (<c>OnKeyDown</c> / <c>OnKeyPress</c> / <c>OnKeyUp</c>, <c>OnMouseDown</c> /
    /// <c>OnMouseUp</c> / <c>OnMouseMove</c> / <c>OnMouseWheel</c>); null when one is missing.
    /// </summary>
    public static MethodInfo[]? ScreenInputMethods()
    {
        Type screen = typeof(GuiScreen);
        MethodInfo?[] methods =
        {
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnKeyDown), new[] { typeof(KeyEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnKeyPress), new[] { typeof(KeyEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnKeyUp), new[] { typeof(KeyEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnMouseDown), new[] { typeof(MouseEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnMouseUp), new[] { typeof(MouseEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnMouseMove), new[] { typeof(MouseEvent) }),
            AccessTools.DeclaredMethod(screen, nameof(GuiScreen.OnMouseWheel), new[] { typeof(MouseWheelEventArgs) }),
        };
        var found = new MethodInfo[methods.Length];
        for (int i = 0; i < methods.Length; i++)
        {
            if (methods[i] is not { } method)
            {
                return null;
            }
            found[i] = method;
        }
        return found;
    }

    /// <summary>
    /// <paramref name="handler"/> (a vanilla method bound to its screen) as called by one of our elements: an exception escaping it is
    /// marked vanilla's own (<see cref="IsVanillaException"/>) and rethrown unchanged, so the finalizers let it through like vanilla.
    /// </summary>
    public static ActionConsumable VanillaHandler(ActionConsumable handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return () =>
        {
            try
            {
                return handler();
            }
            catch (Exception ex)
            {
                MarkVanilla(ex);
                throw;
            }
        };
    }

    /// <summary>Like <see cref="VanillaHandler(ActionConsumable)"/> for a one-argument vanilla callback (a link click).</summary>
    public static Action<T> VanillaHandler<T>(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return arg =>
        {
            try
            {
                handler(arg);
            }
            catch (Exception ex)
            {
                MarkVanilla(ex);
                throw;
            }
        };
    }

    /// <summary>Marks <paramref name="ex"/> as thrown by vanilla code BetterUIX called on vanilla's behalf. Never throws.</summary>
    public static void MarkVanilla(Exception ex)
    {
        try
        {
            VanillaExceptions.AddOrUpdate(ex, Mark);
        }
        catch (Exception)
        {
            // Unmarked: the guards judge it by its stack.
        }
    }

    /// <summary>True for an exception that escaped a vanilla handler (<see cref="VanillaHandler(ActionConsumable)"/>).</summary>
    public static bool IsVanillaException(Exception? ex) => ex is not null && VanillaExceptions.TryGetValue(ex, out _);

    /// <summary>
    /// Whether <paramref name="ex"/> is BetterUIX's to contain: not a vanilla handler's own (<see cref="IsVanillaException"/>) and its stack
    /// trace passed through BetterUIX code (the mod or BetterUIX.Controls; frames of <paramref name="ignore"/> and its nested types do not
    /// count; <see cref="UixMainMenuScreenGuard.PassedThrough"/>). Never throws (false when the stack cannot be read).
    /// </summary>
    public static bool PassedThroughBetterUix(Exception ex, Type? ignore = null)
    {
        try
        {
            if (ex is null || IsVanillaException(ex))
            {
                return false;
            }
            StackFrame[]? frames = new StackTrace(ex, false).GetFrames();
            if (frames is null)
            {
                return false;
            }
            var types = new Type?[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                types[i] = frames[i].GetMethod()?.DeclaringType;
            }
            return UixMainMenuScreenGuard.PassedThrough(types, OwnAssemblies, ignore);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// The shared finalizer body, for a screen that shows the feature's composer: when <paramref name="exception"/> is BetterUIX's
    /// (<see cref="PassedThroughBetterUix"/>), runs <paramref name="recover"/> (log, switch the feature off, put vanilla's composer back) and
    /// returns null (swallowed); otherwise, or when <paramref name="recover"/> throws (logged), returns the exception unchanged.
    /// </summary>
    public static Exception? Contain(string feature, Exception exception, Action recover, Type? ignore = null)
    {
        if (!PassedThroughBetterUix(exception, ignore))
        {
            return exception;
        }
        try
        {
            recover();
            return null;
        }
        catch (Exception again)
        {
            try
            {
                MainMenuHost.Logger.Error("[BetterUIX] {0}: putting vanilla's screen back failed too: {1}", feature, again);
            }
            catch (Exception)
            {
                // Logging must never be the thing that crashes the menu.
            }
            return exception;
        }
    }
}
