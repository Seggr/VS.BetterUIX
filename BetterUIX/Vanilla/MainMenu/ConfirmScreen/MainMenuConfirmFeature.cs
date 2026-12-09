using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu.ConfirmScreen;

/// <summary>What vanilla's <c>GuiScreenConfirmAction</c> was constructed with (texts unresolved: the lang keys / texts as passed).</summary>
internal sealed record MainMenuConfirmArgs(string Title, string Text, string CancelText, string ConfirmText, Action<bool> Answer,
    string? ComposerSubcode, bool OnlyCancel);

/// <summary>
/// Run 2 item m1: vanilla's main-menu confirmation (<c>GuiScreenConfirmAction</c>, internal) as a themed modal card
/// (<see cref="GuiScreenUixConfirm"/>; <see cref="UixVanillaUiConfig.ReplaceMainMenuConfirm"/>, main-menu gate; registered in
/// <see cref="MainMenuHost"/>'s feature table).
/// <para>
/// Two patches (Harmony id <see cref="VanillaUiHost.HarmonyId"/>): a POSTFIX on the confirmation's composing constructor (the
/// 9-argument one; the 5-argument one chains into it, so an inlined short constructor still reaches it) records its arguments for that
/// instance, and a PREFIX on <c>GuiScreen.OnScreenLoaded</c> (virtual, called by <c>ScreenManager.LoadScreen</c> right after it made the
/// screen current; the confirmation does not override it, so the base method runs, and a virtual call is never inlined) that, for the
/// exact confirmation type while the feature is usable and the BetterUIX runtime runs on the menu, loads a
/// <see cref="GuiScreenUixConfirm"/> wrapping that instance instead and skips vanilla's body (the wrapper runs it itself). Vanilla's
/// instance keeps its composed dialog as the fallback: any failure of the wrapper logs once, switches the feature off until the next
/// <see cref="Reset"/> and loads vanilla's instance, which then shows exactly as before. Without a recorded instance (constructed before
/// the patches, or handed back to vanilla) the prefix does nothing.
/// </para>
/// </summary>
internal static class MainMenuConfirmFeature
{
    public const string Name = "main menu confirm dialog";

    private static readonly ConditionalWeakTable<GuiScreen, MainMenuConfirmArgs> Recorded = new();
    private static Type? confirmType;
    private static bool applied;
    private static bool failed;

    /// <summary>Vanilla's internal <c>ScreenManager.RenderMainMenuParts</c> (the sidebar and the version number), resolved at apply.</summary>
    internal static Action<ScreenManager, float, ElementBounds, bool, bool>? RenderMainMenuParts { get; private set; }

    /// <summary>True while the patches are in place, nothing failed and the main-menu gate is open.</summary>
    internal static bool CanUseUix => applied && !failed && MainMenuUi.IsGateOpen;

    /// <summary>Patches and returns the patched originals; null keeps vanilla's confirmation dialog (logged).</summary>
    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Type? type = typeof(ScreenManager).Assembly.GetType(UixMainMenuConfirm.VanillaScreenTypeName, throwOnError: false);
        ConstructorInfo? ctor = type is null ? null : AccessTools.DeclaredConstructor(type, new[]
        {
            typeof(string), typeof(string), typeof(string), typeof(string), typeof(Action<bool>), typeof(ScreenManager), typeof(GuiScreen),
            typeof(string), typeof(bool),
        });
        MethodInfo? loaded = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnScreenLoaded), Type.EmptyTypes);
        MethodInfo? parts = AccessTools.DeclaredMethod(typeof(ScreenManager), "RenderMainMenuParts",
            new[] { typeof(float), typeof(ElementBounds), typeof(bool), typeof(bool) });
        string? missing = type is null ? UixMainMenuConfirm.VanillaScreenTypeName
            : ctor is null ? "GuiScreenConfirmAction(string, string, string, string, Action<bool>, ScreenManager, GuiScreen, string, bool)"
            : loaded is null ? "GuiScreen.OnScreenLoaded()"
            // An own override would bypass the base prefix.
            : AccessTools.DeclaredMethod(type, nameof(GuiScreen.OnScreenLoaded), Type.EmptyTypes) is not null ? "no own OnScreenLoaded"
            : parts is null ? "ScreenManager.RenderMainMenuParts(float, ElementBounds, bool, bool)"
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; confirmations stay vanilla.", Name, missing);
            return null;
        }
        RenderMainMenuParts = AccessTools.MethodDelegate<Action<ScreenManager, float, ElementBounds, bool, bool>>(parts);
        confirmType = type;
        failed = false;
        harmony.Patch(ctor, postfix: new HarmonyMethod(typeof(MainMenuConfirmFeature), nameof(CtorPostfix)));
        try
        {
            harmony.Patch(loaded, prefix: new HarmonyMethod(typeof(MainMenuConfirmFeature), nameof(LoadedPrefix)));
        }
        catch
        {
            // TryPatch records nothing for a throwing apply: take the constructor postfix off again (only this class's patch method).
            VanillaUiPatching.RollBack(harmony, new MethodBase[] { ctor! }, typeof(MainMenuConfirmFeature));
            throw;
        }
        applied = true;
        return new MethodBase[] { ctor!, loaded! };
    }

    /// <summary>Drops cached state after the main-menu patches were removed (a showing confirmation falls back to vanilla's).</summary>
    public static void Reset()
    {
        applied = false;
        failed = false;
        confirmType = null;
        RenderMainMenuParts = null;
        Recorded.Clear();
    }

    /// <summary>Logs a failure once (<see cref="MainMenuScreenGuard"/>); confirmations stay vanilla until the next <see cref="Reset"/>.</summary>
    internal static void Fail(string where, Exception ex)
    {
        failed = true;
        MainMenuScreenGuard.Report(Name, where, ex);
    }

    /// <summary>Hands <paramref name="vanilla"/> back to vanilla: it is never wrapped again.</summary>
    internal static void Release(GuiScreen vanilla) => Recorded.Remove(vanilla);

    private static void CtorPostfix(GuiScreen __instance, string __0, string __1, string __2, string __3, Action<bool> __4, string __7, bool __8)
    {
        try
        {
            if (applied && !failed && __instance is not null && __instance.GetType() == confirmType && __4 is not null)
            {
                Recorded.AddOrUpdate(__instance, new MainMenuConfirmArgs(__0 ?? "", __1 ?? "", __2 ?? "", __3 ?? "", __4, __7, __8));
            }
        }
        catch (Exception ex)
        {
            Fail("recording a confirmation", ex);
        }
    }

    /// <summary>The recorded confirmation just became current: show the BetterUIX card instead (vanilla's body runs in the wrapper).</summary>
    private static bool LoadedPrefix(GuiScreen __instance)
    {
        if (!applied || failed || __instance is null || __instance.GetType() != confirmType
            || !Recorded.TryGetValue(__instance, out MainMenuConfirmArgs? args))
        {
            return true;
        }
        ScreenManager? manager = null;
        try
        {
            manager = __instance.ScreenManager;
            if (!CanUseUix || manager is null || !__instance.IsOpened || !MainMenuUi.IsRuntimeAvailable(manager.api))
            {
                return true;
            }
            manager.LoadScreen(new GuiScreenUixConfirm(manager, __instance, args));
            return false;
        }
        catch (Exception ex)
        {
            Fail("opening", ex);
            Release(__instance);
            if (manager is not null && !__instance.IsOpened)
            {
                // The wrapper became current before it threw: vanilla's instance again (it does not dispose the wrapper, nothing shows it).
                manager.LoadScreenNoLoadCall(__instance);
            }
            return true;
        }
    }
}
