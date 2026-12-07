using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu.SettingsScreen;

/// <summary>
/// Main menu round 2: the main-menu Settings screen with the BetterUIX settings window (FEAT-0062,
/// <see cref="UixVanillaUiConfig.ReplaceMainMenuSettings"/>, main-menu gate; registered in <see cref="MainMenuHost"/>'s feature table).
/// <para>
/// One REPLACING prefix on <c>GuiCompositeMainMenuLeft.OnSettings</c> (the sidebar's Settings button handler, private, only ever
/// called through the button's delegate, so no inlined copy exists): while the feature is usable and the main-menu runtime is
/// available it marks the Settings button active and loads <see cref="GuiScreenUixSettings"/> (cached like vanilla's screens) instead
/// of vanilla's <c>GuiScreenSettings</c>; otherwise vanilla runs untouched. Nothing BetterMods patches is involved (BetterMods adds no
/// settings page). Any exception logs once and keeps vanilla's Settings screen until the next <see cref="Reset"/>.
/// </para>
/// </summary>
internal static class MainMenuSettingsFeature
{
    public const string Name = "main menu settings screen";

    private static AccessTools.FieldRef<GuiCompositeMainMenuLeft, ScreenManager>? screenManagerRef;
    private static bool applied;
    private static bool failed;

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
        return new MethodBase[] { onSettings };
    }

    /// <summary>Drops cached state after the main-menu patches were removed (an open BetterUIX screen falls back to vanilla's pages).</summary>
    public static void Reset()
    {
        applied = false;
        failed = false;
        screenManagerRef = null;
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
