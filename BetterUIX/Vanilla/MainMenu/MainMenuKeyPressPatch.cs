using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// Fixes a VANILLA bug on the main menu (main-menu gate, applied by <see cref="MainMenuHost"/>): typing the character "2" acts as
/// "back". Vanilla 1.22 <c>ScreenManager.OnKeyPress(KeyEvent)</c> runs <c>if (e.KeyCode == 50) CurrentScreen.OnBackPressed();</c>
/// before forwarding the press to the screen; 50 is <c>GlKeys.Escape</c>, but key PRESS events come from GLFW text input
/// (<c>ClientPlatformWindows.game_KeyPress</c>: <c>KeyCode = e.Unicode</c>), where 50 is '2' and Escape never arrives. So on the
/// Singleplayer screen (<c>OnBackPressed</c> = <c>StartMainMenu</c>) typing "2" jumps home, and on BetterMods' prompt / confirm screens
/// it answers Cancel. Escape itself is handled on key DOWN by <see cref="MainMenuEscapePatch"/>.
/// <para>
/// A PREFIX on <c>ScreenManager.OnKeyPress</c> takes over only the code-50 case (<see cref="UixMainMenuEscape.IsMisroutedBackPress"/>):
/// it forwards the press to <c>CurrentScreen.OnKeyPress</c> exactly like vanilla and skips the original (the misrouted back call).
/// Every other press runs vanilla. The method is reached only through the platform's <c>KeyEventHandler</c> interface call, so no
/// stale inlined copy bypasses the prefix. If the screen field cannot be read the prefix logs once and lets vanilla run.
/// </para>
/// </summary>
internal static class MainMenuKeyPressPatch
{
    public const string Name = "main menu '2' key fix";

    private static AccessTools.FieldRef<ScreenManager, GuiScreen>? currentScreen;
    private static bool disabled;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? keyPress = AccessTools.DeclaredMethod(typeof(ScreenManager), nameof(ScreenManager.OnKeyPress), new[] { typeof(KeyEvent) });
        FieldInfo? current = AccessTools.Field(typeof(ScreenManager), "CurrentScreen");
        if (keyPress is null || current?.FieldType != typeof(GuiScreen))
        {
            logger.Warning("[BetterUIX] {0}: ScreenManager.OnKeyPress / CurrentScreen not found; typing '2' keeps vanilla's back behaviour.", Name);
            return null;
        }
        currentScreen = AccessTools.FieldRefAccess<ScreenManager, GuiScreen>(current);
        disabled = false;
        harmony.Patch(keyPress, prefix: new HarmonyMethod(typeof(MainMenuKeyPressPatch), nameof(KeyPressPrefix)));
        return new MethodBase[] { keyPress };
    }

    public static void Reset()
    {
        disabled = false;
    }

    /// <summary>Returns false (skip vanilla) only after forwarding a code-50 press to the screen itself.</summary>
    private static bool KeyPressPrefix(ScreenManager __instance, KeyEvent __0)
    {
        if (disabled || __0 is null || !UixMainMenuEscape.IsMisroutedBackPress(__0.KeyCode))
        {
            return true;
        }
        GuiScreen? screen;
        try
        {
            screen = currentScreen!(__instance);
        }
        catch (Exception ex)
        {
            disabled = true;
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: could not read the current screen, vanilla key presses this session: {1}", Name, ex);
            return true;
        }
        if (screen is null)
        {
            return true;
        }
        // Outside the try: an exception in the screen's own handler propagates exactly as it would from vanilla (no double delivery).
        screen.OnKeyPress(__0);
        return false;
    }
}
