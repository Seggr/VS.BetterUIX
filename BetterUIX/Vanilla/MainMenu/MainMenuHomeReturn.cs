using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// Quick return home (<see cref="UixVanillaUiConfig.QuickReturnHome"/>, user decision 2026-12-08), used by <see cref="MainMenuUi.GoHome"/>:
/// instead of vanilla's <c>ScreenManager.StartMainMenu</c> (every composer and cached screen disposed, a new sidebar and background, the
/// next screen opens cold) it does what vanilla's logo click does (<c>GuiCompositeMainMenuLeft.OnMouseDown</c>):
/// <c>ScreenManager.LoadScreen(mainScreen)</c>, whose <c>GuiScreenMainRight.OnScreenLoaded</c> marks the sidebar's "home" flag (no button
/// highlighted), then releases the mouse like <c>StartMainMenu</c> (<c>Platform.MouseGrabbed = false</c>). <c>LoadScreen</c> disposes a
/// leaving screen that is not cached when the incoming (home) screen's <c>ShouldDisposePreviousScreen</c> is true; otherwise the switch
/// disposes it itself (<see cref="UixMainMenuHome.MustDisposeLeaving"/>), so nothing that is neither cached nor current is leaked. Cached
/// screens (Worlds, Settings, Mods, New World) keep their state. Before the switch the leaving screen's and the home screen's composers
/// lose their keyboard focus (DES-0012: a cached screen must not come back with a stale focus ring; the greeting's close button included).
/// <para>
/// A full rebuild still runs when the menu needs one (<see cref="UixMainMenuBuildTracker.Route"/>): the <see cref="UixMainMenuReinitKey"/>
/// the menu was built with (<see cref="RecordBuild"/>, from <see cref="MainMenuLeftPatch"/>'s compose postfix, i.e. every
/// <c>StartMainMenu</c>) is unknown, was <see cref="Invalidate"/>d, or differs from the current settings (language / fonts, disabled mods,
/// mod paths, BetterMods' active profile), or the home screen is not there. Invalidated by this feature's patches (applied by
/// <see cref="MainMenuHost"/> as the <see cref="Name"/> feature; without them the switch is off and every way home rebuilds):
/// POSTFIX on vanilla's <c>GuiScreenMods.SwitchModStatus</c> (a mod toggled on the Mods screen; BetterMods' cards call it too) and on
/// <c>ScreenManager.loadMods</c> (the mod list reloaded: Reload Mods, BetterMods); and by <see cref="MainMenuHost.Recompose"/> (also
/// reached from <c>MainMenuHost.Activate(recompose: true)</c>). Never throws.
/// </para>
/// </summary>
internal static class MainMenuHomeReturn
{
    public const string Name = "main menu quick return home";

    private static readonly UixMainMenuBuildTracker Tracker = new();
    private static AccessTools.FieldRef<ScreenManager, GuiScreenMainRight>? mainScreenRef;
    private static AccessTools.FieldRef<ScreenManager, GuiScreen>? currentScreenRef;
    private static AccessTools.FieldRef<ScreenManager, Dictionary<GuiScreen, Type>>? cachedScreensRef;
    private static bool resolved;
    private static WeakReference<GuiCompositeMainMenuLeft>? lastSidebar;

    /// <summary>
    /// Patches the invalidation hooks (feature apply, see the class summary); null when a member is missing (logged: the switch stays
    /// off, every way home rebuilds the menu).
    /// </summary>
    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Reset();
        MethodInfo? toggle = AccessTools.DeclaredMethod(typeof(GuiScreenMods), "SwitchModStatus");
        MethodInfo? load = AccessTools.DeclaredMethod(typeof(ScreenManager), "loadMods", Type.EmptyTypes);
        string? missing = toggle is null ? "GuiScreenMods.SwitchModStatus"
            : load is null ? "ScreenManager.loadMods()"
            : !Resolve() ? "ScreenManager.mainScreen / CurrentScreen / CachedScreens"
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; going home rebuilds the whole menu.", Name, missing);
            return null;
        }
        var invalidate = new HarmonyMethod(typeof(MainMenuHomeReturn), nameof(InvalidatePostfix));
        harmony.Patch(toggle, postfix: invalidate);
        try
        {
            harmony.Patch(load, postfix: invalidate);
        }
        catch
        {
            // TryPatch records nothing for a throwing apply: take the first postfix off again (only this class's patch method).
            VanillaUiPatching.RollBack(harmony, new MethodBase[] { toggle! }, typeof(MainMenuHomeReturn));
            throw;
        }
        return new MethodBase[] { toggle!, load! };
    }

    /// <summary>
    /// <paramref name="sidebar"/> was composed: when it is a new sidebar (vanilla's <c>initMainMenu</c> creates one per
    /// <c>StartMainMenu</c>), remembers the settings the menu was built with. A recompose of the same sidebar
    /// (<see cref="MainMenuHost.Recompose"/>: theme, GUI scale) is no rebuild and keeps the key (or its invalidation).
    /// </summary>
    public static void RecordBuild(GuiCompositeMainMenuLeft sidebar)
    {
        if (lastSidebar is not null && lastSidebar.TryGetTarget(out GuiCompositeMainMenuLeft? known) && ReferenceEquals(known, sidebar))
        {
            return;
        }
        lastSidebar = new WeakReference<GuiCompositeMainMenuLeft>(sidebar);
        try
        {
            Tracker.Record(Current());
        }
        catch (Exception ex)
        {
            Tracker.Invalidate();
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu: reading the menu's build settings failed (going home rebuilds the menu): {0}", ex.Message);
        }
    }

    /// <summary>Something the build key cannot see may have changed: the next way home rebuilds the menu.</summary>
    public static void Invalidate() => Tracker.Invalidate();

    /// <summary>
    /// Forgets the build key (main-menu patches removed or applied again): the next way home rebuilds. The last sidebar is kept on
    /// purpose, so a later compose of that same live sidebar never records a key for settings its cached screens were not built with;
    /// only a new sidebar (a real <c>StartMainMenu</c>) records again.
    /// </summary>
    public static void Reset() => Tracker.Invalidate();

    /// <summary>The home screen of <paramref name="manager"/> (vanilla's internal <c>mainScreen</c>), or null.</summary>
    public static GuiScreenMainRight? HomeScreen(ScreenManager? manager)
        => manager is not null && Resolve() ? mainScreenRef!(manager) : null;

    /// <summary>The current screen of <paramref name="manager"/> (vanilla's internal <c>CurrentScreen</c>), or null.</summary>
    public static GuiScreen? CurrentScreen(ScreenManager? manager)
        => manager is not null && Resolve() ? currentScreenRef!(manager) : null;

    /// <summary>
    /// Switches to the home screen the cheap way when the route allows it; false when the caller must rebuild the menu (switch off or
    /// its hooks missing, home screen missing, settings changed or invalidated since the last build, or the switch failed before the
    /// home screen became current: logged). A failure after the home screen became current (its <c>OnScreenLoaded</c> threw) counts as
    /// switched: a rebuild then would dispose the home screen twice (vanilla's <c>initMainMenu</c> disposes <c>CurrentScreen</c> and
    /// <c>mainScreen</c>).
    /// </summary>
    public static bool TrySwitch(ScreenManager manager)
    {
        GuiScreenMainRight? home = null;
        try
        {
            home = HomeScreen(manager);
            UixMainMenuReinitKey current = Current();
            bool enabled = MainMenuUi.Config.QuickReturnHome && MainMenuHost.IsApplied(Name);
            UixMainMenuHomeRoute route = Tracker.Route(enabled, home is not null, current);
            if (route != UixMainMenuHomeRoute.Switch || home is null)
            {
                UixMainMenuReinitKey? built = Tracker.BuiltWith;
                if (enabled && built is not null && built != current)
                {
                    MainMenuHost.Logger.Notification("[BetterUIX] Main menu: language, fonts, mods or the mod profile changed; rebuilding the menu.");
                }
                return false;
            }
            GuiScreen? leaving = CurrentScreen(manager);
            if (ReferenceEquals(leaving, home))
            {
                ReleaseMouse();
                return true;
            }
            Unfocus(leaving?.ElementComposer);
            Unfocus(home.ElementComposer);
            bool cached = leaving is not null && cachedScreensRef!(manager) is { } cache && cache.ContainsKey(leaving);
            bool disposeLeaving = leaving is not null
                && UixMainMenuHome.MustDisposeLeaving(false, cached, home.ShouldDisposePreviousScreen);
            manager.LoadScreen(home);
            if (disposeLeaving)
            {
                DisposeLeaving(leaving!);
            }
            ReleaseMouse();
            return true;
        }
        catch (Exception ex)
        {
            if (home is not null && ReferenceEquals(CurrentScreen(manager), home))
            {
                MainMenuHost.Logger.Warning("[BetterUIX] Main menu: the home screen failed while loading; staying on it (no rebuild): {0}", ex.Message);
                ReleaseMouse();
                return true;
            }
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu: switching back home failed; rebuilding the menu: {0}", ex.Message);
            return false;
        }
    }

    private static void InvalidatePostfix() => Tracker.Invalidate();

    /// <summary>The current settings a menu build depends on.</summary>
    private static UixMainMenuReinitKey Current()
    {
        string? profile = null;
        try
        {
            profile = ModsScreenState.Bridge?.ActiveProfileId();
        }
        catch (Exception)
        {
            // BetterMods' profile is optional: the mod lists still count.
        }
        return UixMainMenuReinitKey.Create(ClientSettings.Language, ClientSettings.DefaultFontName, ClientSettings.DecorativeFontName,
            ClientSettings.DisabledMods, ClientSettings.ModPaths, profile);
    }

    /// <summary>The menu does not grab the mouse (vanilla's <c>StartMainMenu</c> sets the same after its switch).</summary>
    private static void ReleaseMouse()
    {
        try
        {
            ScreenManager.Platform.MouseGrabbed = false;
        }
        catch (Exception)
        {
            // Best effort: the menu never grabs the mouse itself.
        }
    }

    private static void DisposeLeaving(GuiScreen leaving)
    {
        try
        {
            leaving.Dispose();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu: disposing the screen left for home failed: {0}", ex.Message);
        }
    }

    private static void Unfocus(GuiComposer? composer)
    {
        try
        {
            composer?.UnfocusOwnElements();
        }
        catch (Exception)
        {
            // Best effort: a stale focus is cosmetic.
        }
    }

    private static bool Resolve()
    {
        if (!resolved)
        {
            resolved = true;
            FieldInfo? main = AccessTools.Field(typeof(ScreenManager), "mainScreen");
            FieldInfo? current = AccessTools.Field(typeof(ScreenManager), "CurrentScreen");
            FieldInfo? cached = AccessTools.Field(typeof(ScreenManager), "CachedScreens");
            if (main?.FieldType == typeof(GuiScreenMainRight) && current?.FieldType == typeof(GuiScreen)
                && cached?.FieldType == typeof(Dictionary<GuiScreen, Type>))
            {
                mainScreenRef = AccessTools.FieldRefAccess<ScreenManager, GuiScreenMainRight>(main);
                currentScreenRef = AccessTools.FieldRefAccess<ScreenManager, GuiScreen>(current);
                cachedScreensRef = AccessTools.FieldRefAccess<ScreenManager, Dictionary<GuiScreen, Type>>(cached);
            }
            else
            {
                MainMenuHost.Logger.Warning("[BetterUIX] Main menu: ScreenManager.mainScreen / CurrentScreen / CachedScreens not found; going home rebuilds the menu.");
            }
        }
        return mainScreenRef is not null && currentScreenRef is not null && cachedScreensRef is not null;
    }
}
