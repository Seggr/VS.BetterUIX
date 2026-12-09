using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>
/// Main menu round 2: the merged Worlds window (FEAT-0061, <see cref="UixVanillaUiConfig.ReplaceMainMenuWorlds"/>, main-menu gate).
/// Registered in <see cref="MainMenuHost"/>'s feature table, applied after the Worlds tab strip and BEFORE the sidebar: when this
/// feature is applied the sidebar shows the single Worlds button even if the tab strip failed.
/// <para>
/// Patch (Harmony id <see cref="VanillaUiHost.HarmonyId"/>): a PREFIX on <c>ScreenManager.LoadAndCacheScreen(Type)</c>, the one path
/// into vanilla's <see cref="GuiScreenSingleplayer"/> / <see cref="GuiScreenMultiplayer"/> / <see cref="GuiScreenPublicServers"/> (the
/// sidebar's Worlds button, the Back / Cancel / Save of vanilla's New World, Modify World, server and connecting screens). While the
/// gate is open and the BetterUIX runtime runs on the menu, it loads <see cref="GuiScreenUixWorlds"/> (cached like vanilla's screens)
/// in the matching mode instead: Singleplayer requested from a world sub-screen (Modify, New World, Customize, a confirmation) shows
/// Singleplayer, a request from anywhere else (the sidebar) shows the remembered mode; Multiplayer shows your servers; the public
/// list shows the public browser. Without the runtime (failed, gate closed) or after a compose failure (<see cref="Disable"/>, logged)
/// the request runs unchanged: vanilla's screens with the Worlds tab strip. The method is large (no inlining); nothing calls it
/// from a method BetterMods patches with a stale inlined copy. Any exception logs once and keeps vanilla for the session.
/// </para>
/// </summary>
internal static class MainMenuWorldsFeature
{
    public const string Name = "main menu worlds window";

    /// <summary>Vanilla screens that return to the Singleplayer list (full names: GuiScreenConfirmAction is internal).</summary>
    private static readonly HashSet<string> SingleplayerSubScreens = new(StringComparer.Ordinal)
    {
        "Vintagestory.Client.GuiScreenSingleplayerModify",
        "Vintagestory.Client.GuiScreenSingleplayerNewWorld",
        "Vintagestory.Client.GuiScreenWorldCustomize",
        "Vintagestory.Client.GuiScreenConfirmAction",
        // The themed confirmation (MainMenuConfirmFeature) shows in place of GuiScreenConfirmAction.
        typeof(ConfirmScreen.GuiScreenUixConfirm).FullName!,
    };

    private static AccessTools.FieldRef<ScreenManager, GuiScreen>? currentScreen;
    private static bool bypass;
    private static bool disabled;

    /// <summary>Patches and returns the patched originals; null keeps vanilla's Singleplayer / Multiplayer screens (logged).</summary>
    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? load = AccessTools.DeclaredMethod(typeof(ScreenManager), nameof(ScreenManager.LoadAndCacheScreen), new[] { typeof(Type) });
        FieldInfo? current = AccessTools.Field(typeof(ScreenManager), "CurrentScreen");
        if (load is null || current?.FieldType != typeof(GuiScreen))
        {
            logger.Warning("[BetterUIX] {0}: ScreenManager.LoadAndCacheScreen / CurrentScreen not found; keeping the vanilla Singleplayer / Multiplayer screens.", Name);
            return null;
        }
        if (!WorldsData.Resolve(logger))
        {
            return null;
        }
        currentScreen = AccessTools.FieldRefAccess<ScreenManager, GuiScreen>(current);
        disabled = false;
        bypass = false;
        harmony.Patch(load, prefix: new HarmonyMethod(typeof(MainMenuWorldsFeature), nameof(LoadPrefix)));
        var patched = new List<MethodBase> { load };
        // The window's sub-screens (Modify World, Customize Playstyle, Create New World; decision 12): own key (ReplaceMainMenuWorldEdit,
        // audit CF-01, read by MainMenuHost.Activate before the features apply), own failure isolation. Off: vanilla's full-page screens.
        if (!MainMenuUi.Config.ReplaceMainMenuWorldEdit)
        {
            logger.Notification("[BetterUIX] {0} is off ({1} is false); Modify World / Customize / Create New World stay vanilla.",
                MainMenuWorldEditFeature.Name, UixVanillaUiConfigJson.ReplaceMainMenuWorldEditKey);
            return patched;
        }
        try
        {
            patched.AddRange(MainMenuWorldEditFeature.Apply(harmony, logger));
        }
        catch (Exception ex)
        {
            logger.Error("[BetterUIX] {0}: patching failed; Modify World / Customize / Create New World stay vanilla: {1}", MainMenuWorldEditFeature.Name, ex);
        }
        return patched;
    }

    /// <summary>Drops cached state after the main-menu patches were removed (the window, if showing, hands over to vanilla's screen).</summary>
    public static void Reset()
    {
        disabled = false;
        bypass = false;
        GuiScreenUixWorlds.PendingRequest = GuiScreenUixWorlds.RequestRemembered;
        WorldsPrefsStore.Reset();
        MainMenuWorldEditFeature.Reset();
    }

    /// <summary>Stops redirecting for this activation (the window failed to compose; logged by the caller).</summary>
    internal static void Disable() => disabled = true;

    /// <summary>Loads vanilla's <paramref name="screenType"/> without the redirect (the window's fallback when the runtime is gone).</summary>
    internal static void LoadVanilla(ScreenManager manager, Type screenType)
    {
        bool previous = bypass;
        bypass = true;
        try
        {
            manager.LoadAndCacheScreen(screenType);
        }
        finally
        {
            bypass = previous;
        }
    }

    private static bool LoadPrefix(ScreenManager __instance, Type __0)
    {
        if (bypass || disabled || __0 is null)
        {
            return true;
        }
        int request = __0 == typeof(GuiScreenSingleplayer) ? GuiScreenUixWorlds.RequestSingleplayer
            : __0 == typeof(GuiScreenMultiplayer) ? GuiScreenUixWorlds.RequestSaved
            : __0 == typeof(GuiScreenPublicServers) ? GuiScreenUixWorlds.RequestPublic
            : int.MinValue;
        if (request == int.MinValue)
        {
            return true;
        }
        try
        {
            if (!MainMenuUi.IsGateOpen || !MainMenuUi.IsApplied(Name) || !MainMenuUi.TryGetRuntime(MainMenuUi.Api(__instance), out _))
            {
                return true;
            }
            if (request == GuiScreenUixWorlds.RequestSingleplayer && !FromSingleplayerSubScreen(__instance))
            {
                request = GuiScreenUixWorlds.RequestRemembered;
            }
            GuiScreenUixWorlds.PendingRequest = request;
            bypass = true;
            try
            {
                __instance.LoadAndCacheScreen(typeof(GuiScreenUixWorlds));
            }
            finally
            {
                bypass = false;
            }
            return false;
        }
        catch (Exception ex)
        {
            if (!disabled)
            {
                disabled = true;
                MainMenuHost.Logger.Error("[BetterUIX] {0}: opening the Worlds window failed; using the vanilla screens this session: {1}", Name, ex);
            }
            GuiScreenUixWorlds.PendingRequest = GuiScreenUixWorlds.RequestRemembered;
            return true;
        }
    }

    private static bool FromSingleplayerSubScreen(ScreenManager manager)
    {
        GuiScreen? current = currentScreen?.Invoke(manager);
        if (current is null)
        {
            return false;
        }
        for (Type? type = current.GetType(); type is not null && type != typeof(GuiScreen); type = type.BaseType)
        {
            if (type.FullName is { } name && SingleplayerSubScreens.Contains(name))
            {
                return true;
            }
        }
        return false;
    }
}
