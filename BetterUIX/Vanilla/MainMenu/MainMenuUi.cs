using System;
using System.Diagnostics.CodeAnalysis;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Client.Gui;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// The ONE entry point for main-menu screens that build BetterUIX controls (main menu round 2: Worlds window, Settings screen, Mods
/// screen restyle). Everything here is main-thread only and never throws.
/// <para>
/// Pattern for a screen (vanilla <c>GuiScreen</c> subclass or a patched vanilla screen; its composer comes from
/// <c>ScreenManager.GuiComposers</c> as usual, the API is <c>ScreenManager.api</c>):
/// </para>
/// <code>
/// ICoreClientAPI api = screenManager.api;
/// if (MainMenuUi.TryGetRuntime(api, out UixRuntime? runtime))
/// {
///     // Uix* elements (composer.AddUixButton(...) etc.) resolve UixRuntime.Current (= runtime) and MainMenuUi.Theme.
///     ComposeUix(api, runtime.Theme);
/// }
/// else
/// {
///     ComposeVanilla(api); // Cairo / vanilla GuiElements: runtime unavailable (failed, gate closed, world session running).
/// }
/// seenVersion = MainMenuUi.Version;
///
/// // Once per frame (RenderToDefaultFramebuffer / OnScreenLoaded): recompose after a theme switch or a runtime (un)availability change.
/// if (MainMenuUi.Poll(api, ref seenVersion)) { Recompose(); }
/// </code>
/// <para>
/// Rules on the menu: no <c>api.World</c>, no <c>Event.RegisterCallback</c> / <c>RegisterGameTickListener</c> /
/// <c>RegisterRenderer</c> (use per-frame dt or <c>api.Event.EnqueueMainThreadTask</c>), no <c>Gui.PlaySound(AssetLocation)</c>
/// (the string overload works), no in-game <c>VanillaUiHost</c>. Mod lang is not loaded before the first world: use <see cref="Text"/>
/// with an English fallback. Theme switches on the menu go through <see cref="SelectThemePreset"/>.
/// </para>
/// </summary>
internal static class MainMenuUi
{
    /// <summary>True while the main-menu gate is open (BetterMods present, ReplaceMainMenu on, the main-menu patches in place).</summary>
    public static bool IsGateOpen => MainMenuHost.IsActive;

    /// <summary>The <c>betteruix-vanilla.json</c> switches of the current activation (each round-2 feature reads its own key).</summary>
    public static UixVanillaUiConfig Config => MainMenuHost.Config;

    /// <summary>True when the named feature / patch set is applied (e.g. <c>MainMenuWorldsFeature.Name</c>).</summary>
    public static bool IsApplied(string name) => MainMenuHost.IsApplied(name);

    /// <summary>
    /// The BetterUIX runtime to compose Uix controls with. With the menu's API (<c>ScreenManager.api</c>, a <c>MainMenuAPI</c>) it starts
    /// the main-menu runtime when needed; false when unavailable (gate closed, start / shader failure, a world session running): then
    /// compose the Cairo / vanilla fallback. With an in-game API it returns the session's runtime, if any (code shared with in-game UI).
    /// </summary>
    public static bool TryGetRuntime(ICoreClientAPI? api, [NotNullWhen(true)] out UixRuntime? runtime)
    {
        runtime = api is MainMenuAPI ? MainMenuUixRuntime.Ensure(api) : api is null ? null : UixRuntime.Current;
        return runtime is not null;
    }

    /// <summary>True when <see cref="TryGetRuntime"/> would succeed (starts the menu runtime when needed).</summary>
    public static bool IsRuntimeAvailable(ICoreClientAPI? api) => TryGetRuntime(api, out _);

    /// <summary>True once the menu runtime failed to start (logged once); the menu stays on Cairo / vanilla controls.</summary>
    public static bool RuntimeFailed => MainMenuUixRuntime.Failed;

    /// <summary>The menu's API (<c>MainMenuAPI</c>) of a screen manager.</summary>
    public static ICoreClientAPI? Api(ScreenManager? manager) => manager?.api;

    /// <summary>
    /// The GUI scale for main-menu code (STYLE-GUIDE §9.1, App. A D10): the one menu-side accessor. Reads
    /// <c>RuntimeEnv.GUIScale</c>, the same source as the library (<c>UixElement.GuiScale</c>), sanitised by
    /// <see cref="UixPixel.SafeScale(float)"/> (finite and &gt; <see cref="UixPixel.MinScale"/> 0.01, else 1). VS 1.22.7's
    /// <c>ScreenManager.registerSettingsWatchers</c> sets <c>RuntimeEnv.GUIScale</c> synchronously whenever <c>ClientSettings.GUIScale</c>
    /// changes, so the two agree; only a brand-new settings file's first session auto-picks <c>ClientSettings.GUIScale</c> before that
    /// watcher exists, leaving <c>RuntimeEnv</c> (and vanilla) at 1 until the slider moves or a restart. Reading the stored setting here
    /// would mismatch the library controls then. Every main-menu screen, element and patch reads the scale here; never a copied
    /// <c>x &gt; 0 ? x : 1</c> ternary, never the raw value in a division.
    /// </summary>
    public static float GuiScale => UixPixel.SafeScale(RuntimeEnv.GUIScale);

    /// <summary>
    /// The theme for main-menu UI (also for Cairo fallbacks): the menu's (or a running session's) theme host, with theme font families
    /// Cairo cannot resolve replaced by the game's font. The same instance the menu runtime uses.
    /// </summary>
    public static UixTheme Theme
    {
        get
        {
            try
            {
                return MainMenuUixRuntime.Theme;
            }
            catch (Exception)
            {
                return MainMenuHost.Theme;
            }
        }
    }

    /// <summary>
    /// A font for mod-drawn main-menu text (STYLE-GUIDE §6, TY-04): <see cref="UixFonts.Create"/> on <see cref="Theme"/>'s typography
    /// (Alegreya Sans, or the game's font where Cairo cannot resolve a theme family), white unless <paramref name="color"/> is given.
    /// </summary>
    public static CairoFont Font(float unscaledSize, UixFontWeight weight, UixColor? color = null)
        => UixFonts.Create(Theme.Typography, unscaledSize, weight, color);

    /// <summary>Vanilla's detail text size (<c>GuiStyle.DetailFontSize</c>, 14): the size the menu bar texts keep (§6 exception).</summary>
    public static float DetailFontSize => (float)GuiStyle.DetailFontSize;

    /// <summary>The active theme preset (null when no theme host could be loaded).</summary>
    public static UixThemePreset? Preset => MainMenuHost.ActiveThemeHost?.Preset;

    /// <summary>
    /// Bumped whenever <see cref="Theme"/> changed (preset switch, theme re-read after a world) or the runtime became available /
    /// unavailable. Remember it when composing; <see cref="Poll"/> tells when to recompose.
    /// </summary>
    public static int Version
    {
        get
        {
            _ = Theme;
            return MainMenuUixRuntime.Version;
        }
    }

    /// <summary>
    /// Call once per frame (and in <c>OnScreenLoaded</c>): keeps the menu runtime and theme current (also recompiles a shader vanilla
    /// disposed) and returns true, updating <paramref name="seenVersion"/>, when the screen should recompose.
    /// </summary>
    public static bool Poll(ICoreClientAPI? api, ref int seenVersion)
    {
        if (api is MainMenuAPI)
        {
            MainMenuUixRuntime.Ensure(api);
        }
        int current = Version;
        if (current == seenVersion)
        {
            return false;
        }
        seenVersion = current;
        return true;
    }

    /// <summary>
    /// Switches the theme preset live on the menu and saves it to the theme config (the in-game settings window's Theme row path).
    /// False for an unknown id, an invalid config, or when no theme host is loaded. Screens recompose through <see cref="Poll"/>.
    /// </summary>
    public static bool SelectThemePreset(string presetId, string source)
    {
        try
        {
            if (MainMenuHost.ActiveThemeHost is not { } host)
            {
                return false;
            }
            bool ok = host.SelectAndSave(presetId, source);
            MainMenuUixRuntime.SyncTheme();
            return ok;
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu: switching the theme preset to '{0}' failed: {1}", presetId, ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Applies the UI font choice live on the menu (the settings window's Font weight / Italic rows; the caller saved it): the theme host's
    /// theme and the font plan (<see cref="ThemeHost.SetFontChoice"/>), then the menu runtime (<see cref="MainMenuUixRuntime.SyncTheme"/>),
    /// which bumps <see cref="Version"/> so screens recompose through <see cref="Poll"/>. With no theme host (gate closed) only the
    /// process-wide choice is remembered for the next host. Never throws.
    /// </summary>
    public static void SetFontChoice(UixUiFontWeight weight, bool italic)
    {
        try
        {
            if (MainMenuHost.ActiveThemeHost is { } host)
            {
                host.SetFontChoice(weight, italic, live: true);
                MainMenuUixRuntime.SyncTheme();
            }
            else
            {
                ThemeHost.RememberFontChoice(weight, italic);
            }
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu: changing the UI font failed: {0}", ex.Message);
        }
    }

    /// <summary>
    /// Goes to the home screen (a menu window's close button, Escape's home route, the Settings window's leave). With
    /// <see cref="UixVanillaUiConfig.QuickReturnHome"/> on it switches back like vanilla's logo click (<see cref="MainMenuHomeReturn"/>:
    /// the menu and the cached screens stay) unless the menu needs a full rebuild; otherwise, and with the switch off, it rebuilds the
    /// menu (<see cref="RebuildMenu"/>). False when even the rebuild failed (logged).
    /// </summary>
    public static bool GoHome(ScreenManager? manager)
    {
        if (manager is null)
        {
            return false;
        }
        return MainMenuHomeReturn.TrySwitch(manager) || RebuildMenu(manager);
    }

    /// <summary>
    /// Rebuilds the whole menu and shows the home screen (vanilla's internal <c>ScreenManager.StartMainMenu</c>: every composer and cached
    /// screen disposed). For a real reinit (<see cref="GoHome"/> decides) and after a menu screen failed and switched its feature off
    /// (<see cref="MainMenuScreenGuard.GoHomeSafely"/>: the failed screen must not stay cached). False when the method is missing or
    /// threw (logged).
    /// </summary>
    public static bool RebuildMenu(ScreenManager? manager)
    {
        if (manager is null)
        {
            return false;
        }
        try
        {
            startMainMenu ??= HarmonyLib.AccessTools.MethodDelegate<Action<ScreenManager>>(
                HarmonyLib.AccessTools.DeclaredMethod(typeof(ScreenManager), "StartMainMenu", Type.EmptyTypes));
            startMainMenu(manager);
            return true;
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu: going home failed: {0}", ex.Message);
            return false;
        }
    }

    private static Action<ScreenManager>? startMainMenu;

    /// <summary>A BetterUIX lang entry (full key, e.g. <c>"betteruix:worlds-search"</c>) or the English fallback before mod lang loads.</summary>
    public static string Text(string key, string fallback) => MainMenuHost.Text(key, fallback);

    /// <summary>BetterUIX's <c>StartClientSide</c>, before the in-game theme host and runtime: the menu runtime and theme host step aside.</summary>
    internal static void OnSessionStarting()
    {
        try
        {
            MainMenuUixRuntime.SessionStarting();
            MainMenuHost.ReleaseMenuTheme();
            MainMenuBackgroundFeature.OnSessionStarting();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu UI could not step aside for the world: {0}", ex.Message);
        }
    }

    /// <summary>BetterUIX's mod system <c>Dispose</c> (world left), after the in-game runtime and theme host are gone.</summary>
    internal static void OnSessionEnded()
    {
        try
        {
            MainMenuUixRuntime.SessionEnded();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu UI could not resume after the world: {0}", ex.Message);
        }
    }
}
