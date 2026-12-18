using System;
using System.Collections.Generic;
using System.Linq;

namespace BetterUIX.Controls.Vanilla;

/// <summary>How the main menu goes back to its home screen (<see cref="UixMainMenuHome.Route"/>).</summary>
public enum UixMainMenuHomeRoute
{
    /// <summary>
    /// Vanilla's logo click: <c>ScreenManager.LoadScreen(mainScreen)</c>. The sidebar, the background (pan, zoom, parallax, particles)
    /// and every cached screen stay as they are.
    /// </summary>
    Switch,

    /// <summary>
    /// Vanilla's <c>ScreenManager.StartMainMenu</c>: every composer and cached screen disposed, a new sidebar / background, the home
    /// screen composed again.
    /// </summary>
    Rebuild,
}

/// <summary>
/// The state the main menu was built with that only a full rebuild (<c>StartMainMenu</c>) picks up (user decision 2026-12-08, quick
/// return home): the game language and the two font names vanilla's Settings switch with it, the disabled mods and the mod paths
/// (Mods screen enable / disable), and BetterMods' active profile. Compared by value (<see cref="Create"/> normalises the lists).
/// </summary>
/// <param name="Language">The game language (<c>ClientSettings.Language</c>; null reads as empty).</param>
/// <param name="DefaultFont">Vanilla's base font name (<c>ClientSettings.DefaultFontName</c>).</param>
/// <param name="DecorativeFont">Vanilla's decorative font name (<c>ClientSettings.DecorativeFontName</c>).</param>
/// <param name="DisabledMods">The disabled mods as a set: see <see cref="Create"/>.</param>
/// <param name="ModPaths">The mod folders in order: see <see cref="Create"/>.</param>
/// <param name="ActiveProfile">BetterMods' active profile id (empty when unknown or BetterMods' bridge is not loaded).</param>
public sealed record UixMainMenuReinitKey(string Language, string DefaultFont, string DecorativeFont, string DisabledMods, string ModPaths,
    string ActiveProfile)
{
    /// <summary>Separator of the joined list entries (never part of a mod id or a path).</summary>
    public const char ListSeparator = '\n';

    /// <summary>
    /// A key from the raw settings: null strings read as empty. <paramref name="disabledMods"/> is a set (order and duplicates do not
    /// count: blank entries dropped, distinct, sorted ordinal, joined with <see cref="ListSeparator"/>); <paramref name="modPaths"/> is
    /// a list (the order is the search order: blank entries dropped, joined in order). Entries are compared exactly (ordinal).
    /// </summary>
    public static UixMainMenuReinitKey Create(string? language, string? defaultFont, string? decorativeFont, IEnumerable<string?>? disabledMods,
        IEnumerable<string?>? modPaths, string? activeProfile)
    {
        string disabled = string.Join(ListSeparator, (disabledMods ?? Array.Empty<string?>())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal));
        string paths = string.Join(ListSeparator, (modPaths ?? Array.Empty<string?>())
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(path => path!));
        return new UixMainMenuReinitKey(language ?? "", defaultFont ?? "", decorativeFont ?? "", disabled, paths, activeProfile ?? "");
    }
}

/// <summary>
/// The main menu's continuity rules (user decision 2026-12-08; pure, the mod's <c>MainMenuUi.GoHome</c> and
/// <c>MainMenuHomeLayerFeature</c> apply them):
/// <list type="bullet">
/// <item>Going home (<see cref="Route"/>) switches back to the cached home screen like vanilla's logo click, unless the switch is off,
/// the home screen is not available, or the menu needs a full rebuild (the <see cref="UixMainMenuReinitKey"/> it was built with is
/// unknown or differs from the current one).</item>
/// <item>The home layer (the full-window logo and the credits roll, without the greeting box and the bar quote) keeps drawing behind
/// every other menu screen (<see cref="ShowsLayerBehind"/>), under the <c>mainmenu.home.scrim</c> overlay
/// (<see cref="UixMainMenuStyles.HomeScrimClass"/>). Draw order (<see cref="LayerOrder"/>): vanilla's background, the logo, the
/// credits, the scrim, then the screen's own composers; the layer draws with the depth test off, so only that order counts.</item>
/// </list>
/// </summary>
public static class UixMainMenuHome
{
    /// <summary>The parts of the home layer behind another menu screen, in draw order (after vanilla's background).</summary>
    public static IReadOnlyList<string> LayerOrder { get; } = new[] { "logo", "credits", UixMainMenuStyles.HomeScrimClass };

    /// <summary>
    /// The way home: <see cref="UixMainMenuHomeRoute.Switch"/> only when <paramref name="quickReturn"/> is on, the home screen is
    /// <paramref name="homeAvailable"/>, and <paramref name="builtWith"/> (the key of the last full rebuild) is known and equals
    /// <paramref name="current"/>; else <see cref="UixMainMenuHomeRoute.Rebuild"/>.
    /// </summary>
    public static UixMainMenuHomeRoute Route(bool quickReturn, bool homeAvailable, UixMainMenuReinitKey? builtWith, UixMainMenuReinitKey? current)
        => quickReturn && homeAvailable && builtWith is not null && current is not null && builtWith == current
            ? UixMainMenuHomeRoute.Switch
            : UixMainMenuHomeRoute.Rebuild;

    /// <summary>
    /// True when the quick switch must dispose the screen it leaves itself: vanilla's <c>ScreenManager.LoadScreen(home)</c> disposes the
    /// previous screen only when it is not cached and the INCOMING screen's <c>ShouldDisposePreviousScreen</c> is true
    /// (<paramref name="incomingDisposesPrevious"/>; the home screen's is true in 1.22.7, a patch could change it). A leaving screen that
    /// is the home screen or a cached one (<c>LoadAndCacheScreen</c>) is never disposed: cached screens are meant to come back.
    /// </summary>
    public static bool MustDisposeLeaving(bool leavingIsHome, bool leavingCached, bool incomingDisposesPrevious)
        => !leavingIsHome && !leavingCached && !incomingDisposesPrevious;

    /// <summary>
    /// True when the home layer draws behind the current screen: the menu's sidebar is <paramref name="sidebarLive"/>, the screen shows
    /// the menu (<c>GuiScreen.ShowMainMenu</c>) and it is not the home screen itself (that one draws its own logo and credits).
    /// </summary>
    public static bool ShowsLayerBehind(bool sidebarLive, bool screenShowsMenu, bool isHomeScreen)
        => sidebarLive && screenShowsMenu && !isHomeScreen;

    /// <summary>
    /// True when vanilla's green title logo is blanked for one <c>GuiCompositeMainMenuLeft.Render</c> call: the current screen shows
    /// the menu (<paramref name="screenShowsMenu"/>, its <c>GuiScreen.ShowMainMenu</c>; null when the current screen cannot be read,
    /// then vanilla's <paramref name="vanillaMenuVisible"/> argument decides), or it is a restyled loading screen
    /// (<paramref name="restyledLoadingScreen"/>: those show no logo at all).
    /// <para>
    /// Not vanilla's <c>mainMenuVisible</c> argument when the screen is known: <c>ScreenManager.Render</c> passes its
    /// <c>withMainMenu</c> field, which the screen's own render sets only AFTER the background drew (<c>RenderMainMenuParts</c>), so it is
    /// one frame stale. On the first frame after a screen change it still describes the previous screen; after leaving a world that is
    /// the loading screen (false), and the home screen's first frame (which a long GC can keep on screen for seconds) showed vanilla's
    /// logo under ours. Every vanilla 1.22.7 screen passes its own <c>ShowMainMenu</c> to <c>RenderMainMenuParts</c> or does not call it
    /// at all with <c>ShowMainMenu</c> false, so both agree from the second frame on.
    /// </para>
    /// </summary>
    public static bool HidesVanillaLogo(bool? screenShowsMenu, bool vanillaMenuVisible, bool restyledLoadingScreen)
        => (screenShowsMenu ?? vanillaMenuVisible) || restyledLoadingScreen;
}

/// <summary>
/// What the main menu was last built with (quick return home): <see cref="Record"/> after a full rebuild, <see cref="Invalidate"/>
/// whenever something the key cannot see may have changed (a mod toggled or the mod list reloaded, the menu recomposed in place,
/// the main-menu patches applied again): the next <see cref="Route"/> then rebuilds, and the rebuild records a fresh key. Thread-safe
/// for one writer per call (vanilla reloads the mod list on a worker thread at startup).
/// </summary>
public sealed class UixMainMenuBuildTracker
{
    private UixMainMenuReinitKey? builtWith;

    /// <summary>The key of the last full rebuild, or null (unknown or invalidated: the next way home rebuilds).</summary>
    public UixMainMenuReinitKey? BuiltWith => System.Threading.Volatile.Read(ref builtWith);

    /// <summary>A full rebuild ran with <paramref name="key"/> (null: unknown, like <see cref="Invalidate"/>).</summary>
    public void Record(UixMainMenuReinitKey? key) => System.Threading.Volatile.Write(ref builtWith, key);

    /// <summary>Forgets the key: the next <see cref="Route"/> is <see cref="UixMainMenuHomeRoute.Rebuild"/> until a rebuild records one.</summary>
    public void Invalidate() => System.Threading.Volatile.Write(ref builtWith, null);

    /// <summary><see cref="UixMainMenuHome.Route"/> against <see cref="BuiltWith"/>.</summary>
    public UixMainMenuHomeRoute Route(bool quickReturn, bool homeAvailable, UixMainMenuReinitKey? current)
        => UixMainMenuHome.Route(quickReturn, homeAvailable, BuiltWith, current);
}
