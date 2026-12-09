using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.ModDb;

namespace BetterUIX.Vanilla.MainMenu.ModDownloads;

/// <summary>
/// Vanilla's mod download screen (<c>GuiScreenDownloadMods</c>: the mods a server needs, missing mod dependencies, a
/// <c>vintagestorymodinstall://</c> link) as themed cards over the home layer (<see cref="UixVanillaUiConfig.ReplaceMainMenuModDownloads"/>,
/// main menu run 2, applied by <see cref="MainMenuHost"/> through the main-menu gate). Repainted IN PLACE like the loading screens
/// (<see cref="LoadingScreens.LoadingScreensFeature"/>): the class, its composer codes, its data and every handler stay vanilla's; only
/// the composers are rebuilt (<see cref="ModDownloadsBuilder"/>), with every element vanilla reads back under its key and castable type
/// (vanilla's download tasks write into them from worker threads):
/// <list type="bullet">
/// <item>POSTFIX on the private constructor (<c>mainmenu-downloadmods</c>, the disclaimer): <c>confirmButton</c> (a
/// <see cref="BetterUIX.Controls.Controls.UixTextButton"/>), <c>centertext</c> (rich text), <c>errortext</c> (a hidden text sink shown by a
/// <c>label.danger</c> label).</item>
/// <item>POSTFIX on <c>layoutMainScreen</c> (<c>downloadmods</c>, the install list; also after "Install Anyways" re-lays it out):
/// <c>titleText</c>, <c>retractionWarning</c> (sinks), <c>joinBtn</c>, <c>ignoreRetractionsBtn</c>, and each mod's <c>StatusEl</c> pointed
/// at a sink of ours (shown by a status label and a <c>progress.*</c> bar classified by <see cref="UixModDownloadStatus"/>).
/// Vanilla's <c>container</c> / <c>scrollbar</c> are only read inside <c>layoutMainScreen</c> itself, before the postfix.</item>
/// <item>PREFIX on <c>RenderToDefaultFramebuffer</c> (only while one of our composers shows): the screen shows the sidebar
/// (<c>ShowMainMenu</c>, set by the restyle; vanilla hid it), so the home layer and its scrim draw behind the card
/// (<see cref="MainMenuHomeLayerFeature"/>) like every other menu screen; Escape (vanilla's per-frame key check) runs the Cancel route
/// (<see cref="CancelHandler"/>: an install link goes home through <see cref="MainMenuUi.GoHome"/>, a server's or world's mods keep
/// vanilla's <c>goBackToMainMenu</c>: home rebuilt, then Multiplayer for a server); window, GUI scale, sidebar or theme changes
/// rebuild the card; the sinks are synced into the visible labels and bars every frame.</item>
/// <item>FINALIZERS on <c>GuiScreen</c>'s input methods (<see cref="MainMenuScreenGuard.Contain"/>): an exception while one of our
/// composers shows that passed through BetterUIX code is contained like a render failure; vanilla's own handlers, which our buttons call
/// through <see cref="MainMenuScreenGuard.VanillaHandler(ActionConsumable)"/>, keep vanilla's behaviour.</item>
/// </list>
/// Elements a worker thread captured from a replaced composer (vanilla's join button reference, a text set while we swapped composers,
/// a row's previous <c>StatusEl</c>) are forwarded to the current ones each frame (<see cref="ModDownloadsState.Forward"/>), for the last
/// <see cref="UixModDownloadsForwarding.RetiredGenerations"/> builds of the stage. Without the menu runtime the screen stays vanilla's.
/// Any exception logs once (<see cref="MainMenuScreenGuard"/>), the feature is off for the activation and vanilla's composer of the
/// stage is put back (<see cref="ShowVanilla"/>: composed again, what vanilla wrote carried over, <c>StatusEl</c> re-pointed at vanilla's
/// elements); <see cref="Reset"/> does the same for a screen still showing ours. <c>GuiScreenOnlineMods</c> is not touched: 1.22.7
/// never opens it.
/// </summary>
internal static class MainMenuModDownloadsFeature
{
    public const string Name = "main menu mod downloads";

    /// <summary>Vanilla's composer codes (ours use the same).</summary>
    public const string DisclaimerCode = "mainmenu-downloadmods";
    public const string InstallCode = "downloadmods";

    private static ConditionalWeakTable<GuiScreen, ModDownloadsState> restyled = new();
    private static FieldInfo? statesField;
    private static FieldInfo? sourceField;
    private static FieldInfo? idField, versionField, infoField, statusField;
    private static MethodInfo? onConfirm, onCancel, onContinue, onIgnore, onLink;
    private static Action<ScreenManager, float, ElementBounds, bool, bool>? renderMenuParts;
    private static AccessTools.FieldRef<ScreenManager, GuiComposer>? menuComposerRef;

    /// <summary>True after the first failure (logged once): no further restyles this activation.</summary>
    public static bool Failed { get; private set; }

    private static bool Active => !Failed && MainMenuHost.IsActive;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Reset();
        Type screen = typeof(GuiScreenDownloadMods);
        ConstructorInfo? ctor = AccessTools.GetDeclaredConstructors(screen).FirstOrDefault(IsVanillaCtor);
        MethodInfo? layout = AccessTools.DeclaredMethod(screen, "layoutMainScreen", Type.EmptyTypes);
        MethodInfo? render = AccessTools.DeclaredMethod(screen, nameof(GuiScreen.RenderToDefaultFramebuffer), new[] { typeof(float) });
        Type? entry = AccessTools.Inner(screen, "ModInstallState");
        statesField = AccessTools.Field(screen, "modInstallStates");
        sourceField = AccessTools.Field(screen, "sourceServerConnection");
        idField = entry is null ? null : AccessTools.Field(entry, "ModIdentifier");
        versionField = entry is null ? null : AccessTools.Field(entry, "ModVersion");
        infoField = entry is null ? null : AccessTools.Field(entry, "Info");
        statusField = entry is null ? null : AccessTools.Field(entry, "StatusEl");
        onConfirm = AccessTools.DeclaredMethod(screen, "onConfirmDisclaimer", Type.EmptyTypes);
        onCancel = AccessTools.DeclaredMethod(screen, "goBackToMainMenu", Type.EmptyTypes);
        onContinue = AccessTools.DeclaredMethod(screen, "onClickContinue", Type.EmptyTypes);
        onIgnore = AccessTools.DeclaredMethod(screen, "onClickIgnoreRetractions", Type.EmptyTypes);
        onLink = AccessTools.DeclaredMethod(screen, "didClickLink", new[] { typeof(LinkTextComponent) });
        MethodInfo? menuParts = AccessTools.DeclaredMethod(typeof(ScreenManager), "RenderMainMenuParts",
            new[] { typeof(float), typeof(ElementBounds), typeof(bool), typeof(bool) });
        FieldInfo? menuComposer = AccessTools.Field(typeof(ScreenManager), "mainMenuComposer");
        MethodInfo[]? input = MainMenuScreenGuard.ScreenInputMethods();

        string? missing = ctor is null ? "GuiScreenDownloadMods(..., string title, string text, ScreenManager, GuiScreen)"
            : layout is null || layout.ReturnType != typeof(bool) ? "GuiScreenDownloadMods.layoutMainScreen"
            : render is null ? "GuiScreenDownloadMods.RenderToDefaultFramebuffer"
            : entry is null || statesField?.FieldType != entry.MakeArrayType() ? "GuiScreenDownloadMods.modInstallStates"
            : sourceField is null || sourceField.FieldType.IsValueType ? "GuiScreenDownloadMods.sourceServerConnection"
            : idField?.FieldType != typeof(string) || versionField?.FieldType != typeof(string) ? "ModInstallState.ModIdentifier / ModVersion"
            : infoField?.FieldType != typeof(ModDbUtil.ModInstallInformation) ? "ModInstallState.Info"
            : statusField?.FieldType != typeof(GuiElementDynamicText) ? "ModInstallState.StatusEl"
            : !IsButtonHandler(onConfirm) ? "GuiScreenDownloadMods.onConfirmDisclaimer"
            : !IsButtonHandler(onCancel) ? "GuiScreenDownloadMods.goBackToMainMenu"
            : !IsButtonHandler(onContinue) ? "GuiScreenDownloadMods.onClickContinue"
            : !IsButtonHandler(onIgnore) ? "GuiScreenDownloadMods.onClickIgnoreRetractions"
            : onLink is null || onLink.ReturnType != typeof(void) ? "GuiScreenDownloadMods.didClickLink"
            : menuParts is null ? "ScreenManager.RenderMainMenuParts(float, ElementBounds, bool, bool)"
            : menuComposer?.FieldType != typeof(GuiComposer) ? "ScreenManager.mainMenuComposer"
            : input is null ? "GuiScreen's input methods"
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping vanilla's mod download screen.", Name, missing);
            return null;
        }
        renderMenuParts = AccessTools.MethodDelegate<Action<ScreenManager, float, ElementBounds, bool, bool>>(menuParts);
        menuComposerRef = AccessTools.FieldRefAccess<ScreenManager, GuiComposer>(menuComposer!);

        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(ctor, postfix: new HarmonyMethod(typeof(MainMenuModDownloadsFeature), nameof(CtorPostfix)));
            patched.Add(ctor!);
            harmony.Patch(layout, postfix: new HarmonyMethod(typeof(MainMenuModDownloadsFeature), nameof(LayoutPostfix)));
            patched.Add(layout!);
            harmony.Patch(render, prefix: new HarmonyMethod(typeof(MainMenuModDownloadsFeature), nameof(RenderPrefix)));
            patched.Add(render!);
            foreach (MethodInfo method in input!)
            {
                harmony.Patch(method, finalizer: new HarmonyMethod(typeof(MainMenuModDownloadsFeature), nameof(GuardFinalizer)));
                patched.Add(method);
            }
        }
        catch
        {
            // Only this class's own patch methods (STYLE-GUIDE §8, TODO-0295): never HarmonyPatchType.All on an original.
            VanillaUiPatching.RollBack(harmony, patched, typeof(MainMenuModDownloadsFeature));
            throw;
        }
        return patched;
    }

    /// <summary>
    /// Patches removed (or re-applied): a screen still showing our composer gets vanilla's back (<see cref="ShowVanilla"/>: composer,
    /// carried-over texts and buttons, <c>StatusEl</c> on vanilla's elements); then every screen, the failure and the resolved members
    /// are forgotten.
    /// </summary>
    public static void Reset()
    {
        foreach (KeyValuePair<GuiScreen, ModDownloadsState> pair in restyled)
        {
            GuiComposer? ours = pair.Value.Composer;
            if (ours is not null && ours.Composed && ReferenceEquals(pair.Key.ElementComposer, ours))
            {
                ShowVanillaSafely(pair.Key, pair.Value);
            }
        }
        restyled = new ConditionalWeakTable<GuiScreen, ModDownloadsState>();
        Failed = false;
        renderMenuParts = null;
        menuComposerRef = null;
    }

    /// <summary>The private constructor: (ServerConnectData, StartServerArgs, string installPath, List&lt;string&gt;, string title, string text, ScreenManager, GuiScreen).</summary>
    private static bool IsVanillaCtor(ConstructorInfo ctor)
    {
        ParameterInfo[] p = ctor.GetParameters();
        return p.Length == 8 && p[2].ParameterType == typeof(string) && p[3].ParameterType == typeof(List<string>)
            && p[4].ParameterType == typeof(string) && p[5].ParameterType == typeof(string) && p[6].ParameterType == typeof(ScreenManager)
            && p[7].ParameterType == typeof(GuiScreen);
    }

    private static bool IsButtonHandler(MethodInfo? method)
        => method is not null && method.GetParameters().Length == 0 && method.ReturnType == typeof(bool);

    /// <summary>
    /// Vanilla's handler bound to the screen; what it throws stays vanilla's (<see cref="MainMenuScreenGuard.VanillaHandler(ActionConsumable)"/>).
    /// </summary>
    private static ActionConsumable Handler(GuiScreen screen, MethodInfo method)
        => MainMenuScreenGuard.VanillaHandler((ActionConsumable)Delegate.CreateDelegate(typeof(ActionConsumable), screen, method));

    /// <summary>
    /// Cancel, the close button and Escape: an install link (no source server) goes home through <see cref="MainMenuUi.GoHome"/> (quick
    /// return); a server's or a world's missing mods keep vanilla's <c>goBackToMainMenu</c> (its own target: home rebuilt, then the
    /// Multiplayer screen for a server), as does a failed quick return.
    /// </summary>
    private static ActionConsumable CancelHandler(GuiScreen screen)
    {
        ActionConsumable vanilla = Handler(screen, onCancel!);
        FieldInfo source = sourceField!;
        return () =>
        {
            if (source.GetValue(screen) is null && MainMenuUi.GoHome(screen.ScreenManager))
            {
                return true;
            }
            return vanilla();
        };
    }

    /// <summary>Logs the first failure (with the exception) and switches the feature off for the activation. Never throws.</summary>
    public static void Fail(string where, Exception ex)
    {
        Failed = true;
        MainMenuScreenGuard.Report(Name, where, ex);
    }

    /// <summary>The disclaimer stage: vanilla composed <c>mainmenu-downloadmods</c>; replace it with our card.</summary>
    private static void CtorPostfix(GuiScreen __instance, string __4, string __5)
    {
        if (!Active || __instance.ElementComposer?.DialogName != DisclaimerCode || !MainMenuUi.IsRuntimeAvailable(__instance.ScreenManager?.api))
        {
            return;
        }
        try
        {
            var state = new ModDownloadsState(__instance, __4 ?? "", __5 ?? "",
                Handler(__instance, onConfirm!), CancelHandler(__instance), Handler(__instance, onContinue!), Handler(__instance, onIgnore!),
                MainMenuScreenGuard.VanillaHandler(
                    (Action<LinkTextComponent>)Delegate.CreateDelegate(typeof(Action<LinkTextComponent>), __instance, onLink!)));
            Restyle(__instance, state, ModDownloadsStage.Disclaimer);
        }
        catch (Exception ex)
        {
            Fail("restyling the mod download disclaimer", ex);
        }
    }

    /// <summary>The install stage: vanilla composed <c>downloadmods</c> (first time, or again after "Install Anyways").</summary>
    private static void LayoutPostfix(GuiScreen __instance)
    {
        if (!Active || __instance.ElementComposer?.DialogName != InstallCode)
        {
            return;
        }
        try
        {
            if (!restyled.TryGetValue(__instance, out ModDownloadsState? state) || !MainMenuUi.IsRuntimeAvailable(__instance.ScreenManager?.api))
            {
                return;
            }
            Restyle(__instance, state, ModDownloadsStage.Install);
        }
        catch (Exception ex)
        {
            Fail("restyling the mod download list", ex);
        }
    }

    /// <summary>
    /// Builds our composer for <paramref name="stage"/> over the screen's current one (vanilla's, or ours on a rebuild; the same-code
    /// Create disposes it) and installs it. Vanilla's composer it replaces first (and vanilla's <c>StatusEl</c> elements) is kept on the
    /// state. On failure vanilla's composer of the stage is put back (<see cref="ShowVanilla"/>, also after a failed rebuild of ours) and
    /// the screen shows vanilla's layout (no sidebar) for the rest of the activation.
    /// </summary>
    private static void Restyle(GuiScreen screen, ModDownloadsState state, ModDownloadsStage stage)
    {
        GuiComposer? previous = screen.ElementComposer;
        // Vanilla's composer: the constructor's, layoutMainScreen's (first time or after "Install Anyways"); else ours being rebuilt.
        bool fromVanilla = previous is not null && !ReferenceEquals(previous, state.Composer);
        try
        {
            if (stage != state.Stage)
            {
                state.BeginStage(stage);
            }
            IReadOnlyList<ModDownloadsEntry> entries = stage == ModDownloadsStage.Install ? ReadEntries(screen) : Array.Empty<ModDownloadsEntry>();
            if (fromVanilla)
            {
                state.Vanilla = previous;
                state.VanillaStatus = entries.Select(e => (e.Handle, e.Status)).ToList();
            }
            state.BeginBuild();
            ModDownloadsBuilder.Build(screen, state, previous, entries);
            screen.ElementComposer = state.Composer!;
            screen.ShowMainMenu = true;
            // Vanilla's download tasks write into StatusEl through the entry: point it at our sinks only once ours is installed.
            foreach (ModDownloadsRow row in state.Rows)
            {
                statusField!.SetValue(row.Entry.Handle, row.Sink);
            }
            state.PruneRetired();
            // A worker thread may have written into the replaced composer while we built (forwarded from now on, every frame).
            state.Forward();
            restyled.AddOrUpdate(screen, state);
        }
        catch (Exception ex)
        {
            Fail("composing the " + (stage == ModDownloadsStage.Install ? InstallCode : DisclaimerCode) + " screen", ex);
            restyled.Remove(screen);
            ShowVanillaSafely(screen, state);
        }
    }

    /// <summary>
    /// Puts vanilla's composer of the current stage back: composed again when a build's Create disposed it (valid in 1.22.7:
    /// <c>GuiComposer.Dispose</c> keeps the element tree and <c>Compose</c> rebuilds the textures; vanilla's <c>recomposeallguis</c>
    /// hotkey does the same for disposed registered composers), what vanilla wrote into ours carried over
    /// (<see cref="ModDownloadsBuilder.CarryOver"/>), registered under its code; each install entry's <c>StatusEl</c> pointed at vanilla's
    /// element again with the text its row shows; ours and a half-built composer disposed. No sidebar (vanilla's render hides it).
    /// </summary>
    private static void ShowVanilla(GuiScreen screen, ModDownloadsState state)
    {
        GuiComposer? ours = state.Composer;
        GuiComposer? building = state.Building;
        GuiComposer? vanilla = state.Vanilla;
        state.Composer = null;
        state.Building = null;
        screen.ShowMainMenu = false;
        if (vanilla is not null)
        {
            if (!vanilla.Composed)
            {
                vanilla.Compose();
            }
            if (ours is not null)
            {
                ModDownloadsBuilder.CarryOver(ours, vanilla);
            }
            screen.ElementComposer = vanilla;
            ScreenManager.GuiComposers.Composers[vanilla.DialogName] = vanilla;
        }
        foreach ((object handle, GuiElementDynamicText? element) in state.VanillaStatus)
        {
            string text = (statusField?.GetValue(handle) as GuiElementDynamicText)?.GetText() ?? "";
            statusField?.SetValue(handle, element);
            if (element is not null && (element.GetText() ?? "") != text)
            {
                element.SetNewText(text);
            }
        }
        if (ours is not null && !ReferenceEquals(ours, vanilla) && ours.Composed)
        {
            ours.Dispose();
        }
        if (building is not null && !ReferenceEquals(building, ours) && !ReferenceEquals(building, vanilla))
        {
            building.Dispose();
        }
    }

    /// <summary><see cref="ShowVanilla"/>, logging a failure (the screen then keeps whatever composer it has). Never throws.</summary>
    private static void ShowVanillaSafely(GuiScreen screen, ModDownloadsState state)
    {
        try
        {
            ShowVanilla(screen, state);
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Error("[BetterUIX] {0}: putting vanilla's mod download screen back failed: {1}", Name, ex);
        }
    }

    /// <summary>
    /// Input crash containment while one of our composers shows (<see cref="MainMenuScreenGuard.Contain"/>): an exception that passed
    /// through BetterUIX code switches the feature off and puts vanilla's composer back; anything else passes through unchanged.
    /// </summary>
    private static Exception? GuardFinalizer(GuiScreen __instance, Exception? __exception)
    {
        if (__exception is null || Failed || __instance is null || !restyled.TryGetValue(__instance, out ModDownloadsState? state)
            || state.Composer is null || !ReferenceEquals(__instance.ElementComposer, state.Composer))
        {
            return __exception;
        }
        return MainMenuScreenGuard.Contain(Name, __exception, () =>
        {
            Fail("handling input on the mod download screen", __exception);
            restyled.Remove(__instance);
            ShowVanilla(__instance, state);
        });
    }

    /// <summary>Vanilla's per-mod install states (entry handle, id, version, ModDB info, current status element).</summary>
    private static IReadOnlyList<ModDownloadsEntry> ReadEntries(GuiScreen screen)
    {
        var list = new List<ModDownloadsEntry>();
        if (statesField!.GetValue(screen) is not Array states)
        {
            return list;
        }
        foreach (object? handle in states)
        {
            if (handle is null)
            {
                continue;
            }
            list.Add(new ModDownloadsEntry(handle,
                idField!.GetValue(handle) as string ?? "",
                versionField!.GetValue(handle) as string,
                infoField!.GetValue(handle) is ModDbUtil.ModInstallInformation info ? info : default,
                statusField!.GetValue(handle) as GuiElementDynamicText));
        }
        return list;
    }

    /// <summary>
    /// Replaces vanilla's render while our composer shows: the screen with the sidebar (and so the home layer behind it), vanilla's
    /// Escape check, rebuilds after a window / GUI scale / sidebar / theme change, and the per-frame sink sync. Vanilla renders when the
    /// screen is not ours (failed, runtime gone, vanilla's composer).
    /// </summary>
    private static bool RenderPrefix(GuiScreen __instance, float __0)
    {
        if (Failed || renderMenuParts is null || !restyled.TryGetValue(__instance, out ModDownloadsState? state)
            || !ReferenceEquals(__instance.ElementComposer, state.Composer))
        {
            return true;
        }
        try
        {
            ScreenManager manager = __instance.ScreenManager;
            bool[] keys = ScreenManager.KeyboardKeyState;
            if (keys is not null && UixMainMenuEscape.EscapeKeyCode < keys.Length && keys[UixMainMenuEscape.EscapeKeyCode])
            {
                // Vanilla: StartMainMenu on Escape. Ours: the Cancel route (CancelHandler).
                state.Cancel();
                return false;
            }
            bool themeChanged = MainMenuUi.Poll(manager.api, ref state.SeenVersion);
            if (themeChanged || !state.Window.Equals(ModDownloadsBuilder.WindowKey(manager)) || state.RebuildRequested)
            {
                state.RebuildRequested = false;
                Restyle(__instance, state, state.Stage);
                if (Failed || !ReferenceEquals(__instance.ElementComposer, state.Composer))
                {
                    return true;
                }
            }
            state.Sync();

            GuiComposer composer = __instance.ElementComposer;
            composer.Render(__0);
            if (composer.MouseOverCursor != null)
            {
                __instance.FocusedMouseCursor = composer.MouseOverCursor;
            }
            renderMenuParts(manager, __0, composer.Bounds, true, true);
            GuiComposer? menu = menuComposerRef?.Invoke(manager);
            if (menu?.MouseOverCursor != null)
            {
                __instance.FocusedMouseCursor = menu.MouseOverCursor;
            }
            composer.PostRender(__0);
            return false;
        }
        catch (Exception ex) when (!MainMenuScreenGuard.IsVanillaException(ex))
        {
            // Vanilla renders this frame with its own composer again; a vanilla handler's own exception (Escape's Cancel route)
            // propagates like in vanilla.
            Fail("rendering the mod download screen", ex);
            restyled.Remove(__instance);
            ShowVanillaSafely(__instance, state);
            return true;
        }
    }
}

/// <summary>One of vanilla's per-mod install states, read through reflection (<see cref="Handle"/> is the private ModInstallState).</summary>
internal sealed record ModDownloadsEntry(object Handle, string Id, string? Version, ModDbUtil.ModInstallInformation Info, GuiElementDynamicText? Status);
