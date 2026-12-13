using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.SettingsScreen;

/// <summary>
/// Main menu round 2: the main-menu Settings screen with the BetterUIX settings window (FEAT-0062,
/// <see cref="UixVanillaUiConfig.ReplaceMainMenuSettings"/>, main-menu gate; registered in <see cref="MainMenuHost"/>'s feature table).
/// <para>
/// One REPLACING prefix on <c>GuiCompositeMainMenuLeft.OnSettings</c> (the sidebar's Settings button handler, private, only ever
/// called through the button's delegate, so no inlined copy exists): while the feature is usable and the main-menu runtime is
/// available it marks the Settings button active and loads <see cref="GuiScreenUixSettings"/> (cached like vanilla's screens) instead
/// of vanilla's <c>GuiScreenSettings</c>; otherwise vanilla runs untouched. Any exception logs once and keeps vanilla's Settings screen
/// until the next <see cref="Reset"/>.
/// </para>
/// <para>
/// Other mods' settings: BetterMods 1.2.10 (VS 1.22.7) adds per-mod config tabs to vanilla's settings window through postfixes on
/// <c>GuiCompositeSettings.ComposerHeader</c> / <c>updateButtonBounds</c>, which the BetterUIX window never calls. Like in game, those
/// tabs (and any other mod's header or page hooks) are listed on the window's "Mod settings" page with a hand-off to vanilla's pages
/// for one load (<see cref="ModSettingsLink"/>), and the bypassed hooks are logged once per owner (<see cref="BypassLog"/>).
/// </para>
/// <para>
/// Leak fix (2026-12-12): a second REPLACING prefix on <c>GuiCompositeSettings.OpenSettingsMenu</c> skips vanilla's page build for a
/// <see cref="GuiScreenUixSettings"/> that is about to show (or shows) the BetterUIX window (<see cref="GuiScreenUixSettings.SkipsVanillaPages"/>).
/// <c>GuiScreenSettings</c>' constructor and every <c>OnScreenLoaded</c> call <c>OpenSettingsMenu</c>, which built a full vanilla page
/// composer (with BetterMods' header postfixes adding its tab and paging buttons, the subclass matching their handler checks) only for it to
/// be thrown away again; now none is built while the BetterUIX window is used. Vanilla mode, fallbacks and the classic hand-off still build it.
/// Missing method: logged, the screen works as before.
/// </para>
/// </summary>
internal static class MainMenuSettingsFeature
{
    public const string Name = "main menu settings screen";

    private static AccessTools.FieldRef<GuiCompositeMainMenuLeft, ScreenManager>? screenManagerRef;
    private static bool applied;
    private static bool failed;

    /// <summary>Once per foreign owner until <see cref="Reset"/>: the bypassed-hook Notifications of the main-menu window.</summary>
    internal static UixBypassedHookLog BypassLog { get; } = new();

    /// <summary>True while the patch is in place, nothing failed and the main-menu gate is open.</summary>
    internal static bool CanUseUix => applied && !failed && MainMenuUi.IsGateOpen;

    /// <summary>Patches and returns the patched originals; null keeps vanilla's main-menu Settings screen (logged).</summary>
    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? onSettings = AccessTools.DeclaredMethod(typeof(GuiCompositeMainMenuLeft), "OnSettings", Type.EmptyTypes);
        FieldInfo? manager = AccessTools.Field(typeof(GuiCompositeMainMenuLeft), "screenManager");
        if (onSettings is null || onSettings.ReturnType != typeof(bool) || manager?.FieldType != typeof(ScreenManager))
        {
            logger.Warning("[BetterUIX] {0}: GuiCompositeMainMenuLeft.OnSettings / screenManager not found; the Settings screen stays vanilla.", Name);
            return null;
        }
        screenManagerRef = AccessTools.FieldRefAccess<GuiCompositeMainMenuLeft, ScreenManager>(manager);
        failed = false;
        harmony.Patch(onSettings, prefix: new HarmonyMethod(typeof(MainMenuSettingsFeature), nameof(OnSettingsPrefix)));
        applied = true;
        var patched = new List<MethodBase> { onSettings };
        MethodInfo? open = AccessTools.DeclaredMethod(typeof(GuiCompositeSettings), "OpenSettingsMenu", Type.EmptyTypes);
        FieldInfo? handler = AccessTools.Field(typeof(GuiCompositeSettings), "handler");
        if (open is null || open.ReturnType != typeof(bool) || handler?.FieldType != typeof(IGameSettingsHandler))
        {
            logger.Warning("[BetterUIX] {0}: GuiCompositeSettings.OpenSettingsMenu / handler not found; vanilla's settings pages are still built "
                + "behind the BetterUIX window.", Name);
            return patched;
        }
        handlerRef = AccessTools.FieldRefAccess<GuiCompositeSettings, IGameSettingsHandler>(handler);
        // Last, like the in-game replacement: every foreign prefix runs before it (VS 1.22.7's Harmony skips later prefixes that affect the
        // original once one returned false); postfixes and finalizers run anyway; only transpilers and the original body's callees are bypassed.
        harmony.Patch(open, prefix: new HarmonyMethod(typeof(MainMenuSettingsFeature), nameof(OpenSettingsMenuPrefix)) { priority = Priority.Last });
        patched.Add(open);
        return patched;
    }

    private static AccessTools.FieldRef<GuiCompositeSettings, IGameSettingsHandler>? handlerRef;

    /// <summary>
    /// Skips vanilla's page build (<c>OpenSettingsMenu</c> -> <c>OnGraphicsOptions</c> -> <c>ComposerHeader</c>) for a BetterUIX settings screen that
    /// shows its own window; every other handler (vanilla's screen, the escape menu) runs vanilla. Never throws (vanilla on failure).
    /// </summary>
    private static bool OpenSettingsMenuPrefix(GuiCompositeSettings __instance, ref bool __result)
    {
        try
        {
            if (handlerRef?.Invoke(__instance) is GuiScreenUixSettings { SkipsVanillaPages: true } screen)
            {
                screen.NoteVanillaSkipped();
                __result = true;
                return false;
            }
        }
        catch (Exception)
        {
            // Vanilla builds its pages (as before the fix).
        }
        return true;
    }

    /// <summary>Drops cached state after the main-menu patches were removed (an open BetterUIX screen falls back to vanilla's pages).</summary>
    public static void Reset()
    {
        applied = false;
        failed = false;
        screenManagerRef = null;
        BypassLog.Reset();
        ModSettingsLink.Reset();
    }

    private static bool OnSettingsPrefix(GuiCompositeMainMenuLeft __instance, ref bool __result)
    {
        if (!CanUseUix || screenManagerRef is null)
        {
            return true;
        }
        try
        {
            ScreenManager manager = screenManagerRef(__instance);
            if (manager is null || !MainMenuUi.IsRuntimeAvailable(manager.api))
            {
                return true;
            }
            __instance.updateButtonActiveFlag("settings");
            manager.LoadAndCacheScreen(typeof(GuiScreenUixSettings));
            __result = true;
            return false;
        }
        catch (Exception ex)
        {
            Fail(ex);
            return true;
        }
    }

    /// <summary>Logs a failure once; the Settings button opens vanilla's screen until the next <see cref="Reset"/>.</summary>
    internal static void Fail(Exception ex)
    {
        if (failed)
        {
            return;
        }
        failed = true;
        MainMenuHost.Logger.Error("[BetterUIX] {0} failed; using vanilla's Settings screen: {1}", Name, ex);
    }
}
