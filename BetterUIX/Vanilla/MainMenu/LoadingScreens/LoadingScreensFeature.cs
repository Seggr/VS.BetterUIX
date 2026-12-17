using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.LoadingScreens;

/// <summary>
/// The world loading screens in the welcome-screen look (<see cref="UixVanillaUiConfig.RestyleLoadingScreens"/>, applied by
/// <see cref="MainMenuHost"/> through the main-menu gate: these screens compose before a world's mods load, so only the BetterUIX copy
/// early-loaded through BetterMods can patch them). Vanilla's screens are repainted IN PLACE, never replaced: the classes, the composer
/// codes and every element key with a castable type stay (ScreenManager, <c>GuiScreenMainRight.ensureLOHCompacted</c> and BetterMods'
/// RestartGate test the screen types; vanilla reads <c>centertext</c> as a dynamic text, <c>scrollbar</c>, <c>cancelButton</c>,
/// <c>logsButton</c>):
/// <list type="bullet">
/// <item>POSTFIX on <c>GuiScreenConnectingToServer.ComposePlayerLogDialog(string, string)</c>: the singleplayer world load
/// (<c>startingspserver</c>) and leaving a world (<c>exitingspserver</c>, GuiScreenExitingServer: status "Saving the world...", its Cancel
/// hidden because it only reloads the same screen). Developer mode composes <c>ComposeDeveloperLogDialog</c> instead: restyled by
/// <see cref="DevLogScreenFeature"/> under its own key (<see cref="UixVanillaUiConfig.RestyleMainMenuDevLog"/>), through the same
/// <see cref="Restyle"/>, window watcher and failure switch.</item>
/// <item>POSTFIX on the <c>GuiScreenConnectingToServer(bool, ScreenManager, GuiScreen)</c> constructor: the multiplayer connect
/// (<c>connectingtoserver</c>); the panel switches to <c>loading.panel.error</c> while the message is vanilla's <c>error-connecting</c>.</item>
/// <item>POSTFIX on the <c>GuiScreenDisconnected(string, ScreenManager, GuiScreen, string)</c> constructor
/// (<c>mainmenu-disconnected</c>): title + reason, the panel fitting the reason (<see cref="UixDisconnectedLayout.FitPanelHeight"/>).</item>
/// <item><see cref="MainMenuLeftPatch"/>'s logo prefix also blanks vanilla's green wordmark while a restyled screen is current
/// (<see cref="HidesVanillaLogo"/>); these screens show no logo at all (user decision 2026-12-06).</item>
/// </list>
/// Each postfix builds a full-window composer under vanilla's code (<see cref="LoadingScreenBuilder"/>), which disposes vanilla's; a
/// build failure composes vanilla's composer again and puts it back. Every element contains its own exceptions
/// (<see cref="Fail"/>: logged once, the feature off for the session, elements draw like vanilla). A window or GUI scale change rebuilds
/// the screen on the next main-thread tick. Vanilla's version texture is still drawn by vanilla (bottom right, over the bar).
/// </summary>
internal static class LoadingScreensFeature
{
    public const string Name = "main menu loading screens restyle";

    /// <summary>Composer codes of vanilla's screens.</summary>
    public const string StartingCode = "startingspserver";
    public const string ExitingCode = "exitingspserver";
    public const string ConnectingCode = "connectingtoserver";
    public const string DisconnectedCode = "mainmenu-disconnected";

    private static ConditionalWeakTable<GuiScreen, LoadingScreenState> restyled = new();
    private static AccessTools.FieldRef<ScreenManager, GuiScreen>? currentScreenRef;
    private static MethodInfo? onCancel, onOpenLogs, onBack, didClickLink;

    /// <summary>True after the first failure (logged once): no further restyles this activation, elements draw like vanilla.</summary>
    public static bool Failed { get; private set; }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Reset();
        Type? connecting = AccessTools.TypeByName("Vintagestory.Client.GuiScreenConnectingToServer");
        Type disconnected = typeof(GuiScreenDisconnected);
        MethodInfo? composeLog = connecting is null ? null
            : AccessTools.DeclaredMethod(connecting, "ComposePlayerLogDialog", new[] { typeof(string), typeof(string) });
        ConstructorInfo? connectingCtor = connecting is null ? null
            : AccessTools.DeclaredConstructor(connecting, new[] { typeof(bool), typeof(ScreenManager), typeof(GuiScreen) });
        ConstructorInfo? disconnectedCtor = AccessTools.DeclaredConstructor(disconnected,
            new[] { typeof(string), typeof(ScreenManager), typeof(GuiScreen), typeof(string) });
        onCancel = connecting is null ? null : AccessTools.DeclaredMethod(connecting, "onCancel", Type.EmptyTypes);
        onOpenLogs = connecting is null ? null : AccessTools.DeclaredMethod(connecting, "onOpenLogs", Type.EmptyTypes);
        onBack = AccessTools.DeclaredMethod(disconnected, "OnBack", Type.EmptyTypes);
        didClickLink = AccessTools.DeclaredMethod(disconnected, "didClickLink", new[] { typeof(LinkTextComponent) });
        FieldInfo? current = AccessTools.Field(typeof(ScreenManager), "CurrentScreen");

        string? missing = connecting is null ? "GuiScreenConnectingToServer"
            : composeLog is null ? "GuiScreenConnectingToServer.ComposePlayerLogDialog(string, string)"
            : connectingCtor is null ? "GuiScreenConnectingToServer(bool, ScreenManager, GuiScreen)"
            : disconnectedCtor is null ? "GuiScreenDisconnected(string, ScreenManager, GuiScreen, string)"
            : !IsButtonHandler(onCancel) ? "GuiScreenConnectingToServer.onCancel"
            : !IsButtonHandler(onOpenLogs) ? "GuiScreenConnectingToServer.onOpenLogs"
            : !IsButtonHandler(onBack) ? "GuiScreenDisconnected.OnBack"
            : didClickLink is null || didClickLink.ReturnType != typeof(void) ? "GuiScreenDisconnected.didClickLink"
            : current?.FieldType != typeof(GuiScreen) ? "ScreenManager.CurrentScreen"
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping vanilla's loading screens.", Name, missing);
            return null;
        }
        currentScreenRef = AccessTools.FieldRefAccess<ScreenManager, GuiScreen>(current!);

        MethodBase[] patched = { composeLog!, connectingCtor!, disconnectedCtor! };
        try
        {
            harmony.Patch(composeLog, postfix: new HarmonyMethod(typeof(LoadingScreensFeature), nameof(ComposeLogPostfix)));
            harmony.Patch(connectingCtor, postfix: new HarmonyMethod(typeof(LoadingScreensFeature), nameof(ConnectingPostfix)));
            harmony.Patch(disconnectedCtor, postfix: new HarmonyMethod(typeof(LoadingScreensFeature), nameof(DisconnectedPostfix)));
        }
        catch
        {
            // Only this class's own patch methods: other owners of the shared id keep theirs (TODO-0295).
            VanillaUiPatching.RollBack(harmony, patched, typeof(LoadingScreensFeature));
            throw;
        }
        return patched;
    }

    /// <summary>Patches removed (or re-applied): forget every screen, the failure and the handlers.</summary>
    public static void Reset()
    {
        restyled = new ConditionalWeakTable<GuiScreen, LoadingScreenState>();
        Failed = false;
        currentScreenRef = null;
    }

    private static bool IsButtonHandler(MethodInfo? method)
        => method is not null && method.GetParameters().Length == 0 && method.ReturnType == typeof(bool);

    /// <summary>Whether a screen may be restyled now (no failure this activation, the main-menu gate on).</summary>
    internal static bool Active => !Failed && MainMenuHost.IsActive;

    /// <summary>Logs the first failure (with the exception) and switches the feature off for the activation. Never throws.</summary>
    public static void Fail(string where, Exception ex)
    {
        Failed = true;
        MainMenuScreenGuard.Report(Name, where, ex);
    }

    /// <summary>
    /// Whether vanilla's title logo (GuiCompositeMainMenuLeft's green wordmark, drawn behind every screen without the menu) must be
    /// blanked: the current screen is one of ours (our composer shows; also after a render failure, the layout has no logo slot). A
    /// build failure puts vanilla's composer back, and with it vanilla's wordmark.
    /// </summary>
    public static bool HidesVanillaLogo(ScreenManager? manager)
    {
        try
        {
            if (manager is null || currentScreenRef is null)
            {
                return false;
            }
            GuiScreen? current = currentScreenRef(manager);
            return current is not null && restyled.TryGetValue(current, out LoadingScreenState? state)
                && ReferenceEquals(current.ElementComposer, state.Composer);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void ComposeLogPostfix(GuiScreen __instance, string __0)
    {
        if (!Active || ClientSettings.DeveloperMode)
        {
            return;
        }
        try
        {
            bool exit = __0 == ExitingCode;
            if (!exit && __0 != StartingCode)
            {
                return;
            }
            var state = new LoadingScreenState(UixLoadingScreenKind.Log, __0)
            {
                Exit = exit,
                Cancel = Handler(__instance, onCancel!),
                OpenLogs = Handler(__instance, onOpenLogs!),
            };
            Restyle(__instance, state);
        }
        catch (Exception ex)
        {
            Fail("restyling the log screen", ex);
        }
    }

    private static void ConnectingPostfix(GuiScreen __instance)
    {
        if (!Active)
        {
            return;
        }
        try
        {
            // Singleplayer composes "startingspserver" (ComposeLogPostfix did it); GuiScreenExitingServer's base call composes nothing.
            if (__instance.ElementComposer?.DialogName != ConnectingCode)
            {
                return;
            }
            var state = new LoadingScreenState(UixLoadingScreenKind.Message, ConnectingCode)
            {
                Cancel = Handler(__instance, onCancel!),
            };
            Restyle(__instance, state);
        }
        catch (Exception ex)
        {
            Fail("restyling the multiplayer connect screen", ex);
        }
    }

    private static void DisconnectedPostfix(GuiScreen __instance, string __0, string __3)
    {
        if (!Active)
        {
            return;
        }
        try
        {
            if (__instance.ElementComposer?.DialogName != DisconnectedCode)
            {
                return;
            }
            var state = new LoadingScreenState(UixLoadingScreenKind.Disconnected, DisconnectedCode)
            {
                Reason = __0 ?? "",
                TitleKey = __3 ?? "",
                Cancel = Handler(__instance, onBack!),
                Link = (Action<LinkTextComponent>)Delegate.CreateDelegate(typeof(Action<LinkTextComponent>), __instance, didClickLink!),
            };
            Restyle(__instance, state);
        }
        catch (Exception ex)
        {
            Fail("restyling the disconnected screen", ex);
        }
    }

    /// <summary>
    /// Repaints a loading screen that vanilla composed while the menu's patches were missing (another mod removed them while a world
    /// closed; <see cref="MainMenuWorldExitRecheck"/> calls this right after re-applying them): the singleplayer log screens
    /// (<see cref="ExitingCode"/>, <see cref="StartingCode"/>; not in developer mode, whose dialog title is not recoverable) and the
    /// multiplayer connect screen (<see cref="ConnectingCode"/>), with the same state their postfixes build; the current text and Cancel
    /// state carry over (<see cref="Restyle"/>). A screen that already shows our composer is rebuilt like after a window change. The
    /// disconnected screen is left as it is (its reason VTML is not recoverable from the composed screen). Returns the composer code
    /// repainted, or null when nothing was. Never throws.
    /// </summary>
    internal static string? RestyleComposed(GuiScreen? screen)
    {
        MethodInfo? cancel = onCancel, logs = onOpenLogs;
        if (screen is null || !Active || cancel is null || logs is null || cancel.DeclaringType?.IsInstanceOfType(screen) != true)
        {
            return null;
        }
        string? code = null;
        try
        {
            code = screen.ElementComposer?.DialogName;
            LoadingScreenState state;
            if (code == ExitingCode || code == StartingCode)
            {
                if (ClientSettings.DeveloperMode)
                {
                    return null;
                }
                state = new LoadingScreenState(UixLoadingScreenKind.Log, code)
                {
                    Exit = code == ExitingCode,
                    Cancel = Handler(screen, cancel),
                    OpenLogs = Handler(screen, logs),
                };
            }
            else if (code == ConnectingCode)
            {
                state = new LoadingScreenState(UixLoadingScreenKind.Message, ConnectingCode)
                {
                    Cancel = Handler(screen, cancel),
                };
            }
            else
            {
                return null;
            }
            Restyle(screen, state);
            return Failed ? null : code;
        }
        catch (Exception ex)
        {
            Fail("repainting the " + (code ?? "loading") + " screen composed while the patches were missing", ex);
            return null;
        }
    }

    internal static ActionConsumable Handler(GuiScreen screen, MethodInfo method)
        => (ActionConsumable)Delegate.CreateDelegate(typeof(ActionConsumable), screen, method);

    /// <summary>
    /// Builds our composer for <paramref name="screen"/> (vanilla's composer is disposed by the same-code Create) and installs it; on
    /// failure the previous composer is composed again and put back. Carries the current text and the Cancel state over.
    /// </summary>
    internal static void Restyle(GuiScreen screen, LoadingScreenState state)
    {
        GuiComposer? previous = screen.ElementComposer;
        string? text = (previous?.GetElement("centertext") as GuiElementDynamicText)?.GetText();
        bool cancelEnabled = (previous?.GetElement("cancelButton") as GuiElementTextButton)?.Enabled ?? true;
        try
        {
            ScreenManager manager = screen.ScreenManager;
            GuiComposer ours = LoadingScreenBuilder.Build(screen, manager, state, text, cancelEnabled);
            screen.ElementComposer = ours;
            state.Composer = ours;
            state.Window = WindowKey(manager);
            restyled.AddOrUpdate(screen, state);
        }
        catch (Exception ex)
        {
            Fail("composing the " + state.Code + " screen", ex);
            restyled.Remove(screen);
            try
            {
                if (previous is not null)
                {
                    previous.Compose();
                    screen.ElementComposer = previous;
                }
            }
            catch (Exception again)
            {
                MainMenuHost.Logger.Error("[BetterUIX] {0}: composing vanilla's {1} screen again failed too: {2}", Name, state.Code, again.Message);
            }
        }
    }

    private static (int Width, int Height, float Scale) WindowKey(ScreenManager manager)
        => (manager.GamePlatform.WindowSize.Width, manager.GamePlatform.WindowSize.Height, LoadingDraw.Scale);

    /// <summary>
    /// Called every frame by the screen's <see cref="LoadingWindowWatcher"/>: after a window or GUI scale change the screen is rebuilt on the next main-thread
    /// tick (never inside the composer's own render).
    /// </summary>
    public static void WatchWindow(GuiScreen screen)
    {
        if (Failed || !restyled.TryGetValue(screen, out LoadingScreenState? state) || state.RebuildQueued
            || !ReferenceEquals(screen.ElementComposer, state.Composer))
        {
            return;
        }
        if (WindowKey(screen.ScreenManager) == state.Window)
        {
            return;
        }
        state.RebuildQueued = true;
        var target = new WeakReference<GuiScreen>(screen);
        ScreenManager.EnqueueMainThreadTask(() =>
        {
            try
            {
                state.RebuildQueued = false;
                if (!Failed && target.TryGetTarget(out GuiScreen? owner) && ReferenceEquals(owner.ElementComposer, state.Composer))
                {
                    Restyle(owner, state);
                }
            }
            catch (Exception ex)
            {
                Fail("rebuilding the " + state.Code + " screen after a window change", ex);
            }
        });
    }
}

/// <summary>What a restyled screen was built from (kept for rebuilds after a window change).</summary>
internal sealed class LoadingScreenState
{
    public LoadingScreenState(UixLoadingScreenKind kind, string code)
    {
        Kind = kind;
        Code = code;
    }

    public UixLoadingScreenKind Kind { get; }

    /// <summary>Vanilla's composer code (ours uses the same).</summary>
    public string Code { get; }

    /// <summary>GuiScreenExitingServer (status "Saving the world...", Cancel hidden).</summary>
    public bool Exit { get; init; }

    /// <summary>Vanilla's Cancel (connecting screens) or Back to main menu (disconnected) handler, bound to the screen.</summary>
    public ActionConsumable? Cancel { get; init; }

    /// <summary>
    /// Developer mode's log dialog (<see cref="DevLogScreenFeature"/>, <see cref="UixLoadingScreenKind.Log"/>): the log viewer window
    /// (<see cref="UixDevLogLayout"/>) instead of the loading stack.
    /// </summary>
    public bool DevLog { get; init; }

    /// <summary>Vanilla's title line of the developer log dialog (e.g. "Launching singleplayer server..."), shown in the title bar.</summary>
    public string Title { get; init; } = "";

    /// <summary>Vanilla's Open Logs folder handler (log screens).</summary>
    public ActionConsumable? OpenLogs { get; init; }

    /// <summary>Vanilla's link handler of the disconnected screen.</summary>
    public Action<LinkTextComponent>? Link { get; init; }

    /// <summary>The disconnect reason (VTML) and title lang key.</summary>
    public string Reason { get; init; } = "";

    public string TitleKey { get; init; } = "";

    /// <summary>Our composer (the screen shows it while it is its ElementComposer).</summary>
    public GuiComposer? Composer { get; set; }

    /// <summary>Window width, height and GUI scale the composer was built for.</summary>
    public (int Width, int Height, float Scale) Window { get; set; }

    public bool RebuildQueued { get; set; }
}
