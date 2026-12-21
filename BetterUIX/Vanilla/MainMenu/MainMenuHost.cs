using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.ConfirmScreen;
using BetterUIX.Vanilla.MainMenu.LoadingScreens;
using BetterUIX.Vanilla.MainMenu.LoginScreens;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using BetterUIX.Vanilla.MainMenu.ServerDashboard;
using BetterUIX.Vanilla.MainMenu.SettingsScreen;
using BetterUIX.Vanilla.MainMenu.WorldsWindow;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;
using Vintagestory.Common;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// Process-lifetime owner of the main menu welcome screen patches (FEAT-0057, gated per FEAT-0015). Unlike
/// <see cref="VanillaUiHost"/> it lives for the whole process: the main menu exists before the first world (BetterMods' early-load
/// hook calls <see cref="MainMenuEarlyEntry.Load"/> then) and after every world, while the in-game host is disposed on every return
/// to the menu. It needs no game API: logging goes to <c>ScreenManager.Platform.Logger</c>, the config and theme come from
/// <c>GamePaths.ModConfig</c>.
/// <para>
/// Patches (Harmony id <see cref="VanillaUiHost.HarmonyId"/>, explicit <c>Patch</c> per method, VintagestoryLib types only, each
/// through <see cref="VanillaUiPatching.TryPatch"/>: log and stay vanilla on failure): the Worlds tab strip on the Singleplayer /
/// Multiplayer screens (<see cref="WorldsTabsPatch"/>) and the left column (<see cref="MainMenuLeftPatch"/>: logo, ornate buttons
/// with one Worlds button only when the tab strip is in place, else Singleplayer + Multiplayer, the scrolling credits read by
/// <see cref="MainMenuCredits"/> without a patch, the account footer), Escape navigation (<see cref="MainMenuEscapePatch"/>) and the
/// vanilla "2" key fix (<see cref="MainMenuKeyPressPatch"/>). Then the round-2 FEATURES (<see cref="Features"/>: Worlds window, Settings
/// screen, BetterMods Mods screen restyle, world loading screens restyle, login and update screens), each behind its own <see cref="UixVanillaUiConfig"/> key and applied through the same
/// <see cref="VanillaUiPatching.TryPatch"/>. <see cref="Activate"/> is idempotent (lock + flag; Harmony does not de-duplicate) and
/// re-applies when another mod removed the patches; <see cref="Deactivate"/> removes exactly the patch entries (original + patch
/// method) these apply steps added, never the in-game host's patches of the same id (<see cref="VanillaUiPatching.Unpatch"/>).
/// </para>
/// <para>
/// Theme: a main-menu <see cref="ThemeHost"/> (loaded with <c>writesGuiStyle: false</c>, so vanilla's GuiStyle statics and the vanilla
/// menu screens stay untouched) whenever no in-game host is current; the in-game session's host wins while a world runs. The BetterUIX
/// runtime on the menu is <see cref="MainMenuUixRuntime"/>; screens use the <see cref="MainMenuUi"/> facade.
/// </para>
/// </summary>
internal static class MainMenuHost
{
    private static readonly object Gate = new();
    private static readonly List<MethodBase> PatchedMethods = new();

    /// <summary>The exact patch entries the menu's apply steps added (what <see cref="RemovePatches"/> removes).</summary>
    private static readonly List<OwnedPatch> OwnedPatches = new();
    private static readonly List<string> Applied = new();

    /// <summary>
    /// The round-2 feature registration point: one entry per feature, each implemented in its own file (its <c>Apply</c> patches and
    /// returns the patched methods, or null / empty to stay vanilla; its <c>Reset</c> drops cached state when the patches are removed).
    /// Applied in this order after the Worlds tab strip and before the sidebar (so the Worlds feature can decide the sidebar's buttons).
    /// </summary>
    private static readonly MainMenuFeature[] Features =
    {
        new(MainMenuWorldsFeature.Name, UixVanillaUiConfigJson.ReplaceMainMenuWorldsKey, c => c.ReplaceMainMenuWorlds,
            MainMenuWorldsFeature.Apply, MainMenuWorldsFeature.Reset),
        new(MainMenuSettingsFeature.Name, UixVanillaUiConfigJson.ReplaceMainMenuSettingsKey, c => c.ReplaceMainMenuSettings,
            MainMenuSettingsFeature.Apply, MainMenuSettingsFeature.Reset),
        new(MainMenuModsFeature.Name, UixVanillaUiConfigJson.RestyleBetterModsScreenKey, c => c.RestyleBetterModsScreen,
            MainMenuModsFeature.Apply, MainMenuModsFeature.Reset),
        new(LoadingScreensFeature.Name, UixVanillaUiConfigJson.RestyleLoadingScreensKey, c => c.RestyleLoadingScreens,
            LoadingScreensFeature.Apply, LoadingScreensFeature.Reset),
        // Quick return home: the invalidation hooks (mod toggled, mod list reloaded); not applied = every way home rebuilds.
        new(MainMenuHomeReturn.Name, UixVanillaUiConfigJson.QuickReturnHomeKey, c => c.QuickReturnHome,
            MainMenuHomeReturn.Apply, MainMenuHomeReturn.Reset),
        // Draws only while the sidebar patch below is live (MainMenuLeftPatch.IsLive); its own failure isolation.
        new(MainMenuHomeLayerFeature.Name, UixVanillaUiConfigJson.ShowHomeLayerBehindScreensKey, c => c.ShowHomeLayerBehindScreens,
            MainMenuHomeLayerFeature.Apply, MainMenuHomeLayerFeature.Reset),
        // Run 2 item m1: vanilla's confirmation screen as a themed modal card (falls back to the vanilla instance it wraps).
        new(MainMenuConfirmFeature.Name, UixVanillaUiConfigJson.ReplaceMainMenuConfirmKey, c => c.ReplaceMainMenuConfirm,
            MainMenuConfirmFeature.Apply, MainMenuConfirmFeature.Reset),
        // Vanilla's message screen (GuiScreenMessage) as a themed card on top of the home layer.
        new(MainMenuMessageFeature.Name, UixVanillaUiConfigJson.ReplaceMainMenuMessageKey, c => c.ReplaceMainMenuMessage,
            MainMenuMessageFeature.Apply, MainMenuMessageFeature.Reset),
        // Run 2: vanilla's mod download screen (server mods, dependencies, install links) as themed cards over the home layer.
        new(ModDownloads.MainMenuModDownloadsFeature.Name, UixVanillaUiConfigJson.ReplaceMainMenuModDownloadsKey,
            c => c.ReplaceMainMenuModDownloads, ModDownloads.MainMenuModDownloadsFeature.Apply, ModDownloads.MainMenuModDownloadsFeature.Reset),
        new(LoginScreensFeature.Name, UixVanillaUiConfigJson.ReplaceMainMenuLoginUpdateKey, c => c.ReplaceMainMenuLoginUpdate,
            LoginScreensFeature.Apply, LoginScreensFeature.Reset),
        // The Vintagehosting server dashboard repainted in place (frame, text buttons, close X).
        new(MainMenuServerDashboardFeature.Name, UixVanillaUiConfigJson.ReplaceMainMenuServerDashboardKey,
            c => c.ReplaceMainMenuServerDashboard, MainMenuServerDashboardFeature.Apply, MainMenuServerDashboardFeature.Reset),
        // Developer mode's loading dialog; shares the loading screens' rebuild and failure switch, not their key.
        new(DevLogScreenFeature.Name, UixVanillaUiConfigJson.RestyleMainMenuDevLogKey, c => c.RestyleMainMenuDevLog,
            DevLogScreenFeature.Apply, DevLogScreenFeature.Reset),
        // The animated menu background (GIF / WebP) in place of vanilla's still image; vanilla's motion / particles per key.
        new(MainMenuBackgroundFeature.Name, UixVanillaUiConfigJson.AnimatedMainMenuBackgroundKey, c => c.AnimatedMainMenuBackground,
            MainMenuBackgroundFeature.Apply, MainMenuBackgroundFeature.Reset),
        // Vanilla fix: one long frame (leaving a world, a forced GC) no longer chains the home screen's forced GCs on consecutive frames.
        new(MainMenuGcCatchUpFeature.Name, UixVanillaUiConfigJson.CapMainMenuGcCatchUpKey, c => c.CapMainMenuGcCatchUp,
            MainMenuGcCatchUpFeature.Apply, MainMenuGcCatchUpFeature.Reset),
    };

    private static Harmony? harmony;

    /// <summary>Whether the menu holds the shared focus-overlay prefix (<see cref="FocusOverlayPatch"/>; not in <see cref="PatchedMethods"/>).</summary>
    private static bool focusOverlayHeld;
    private static ILogger? logger;
    private static UixTheme? theme;
    private static ThemeHost? menuThemeHost;
    private static bool menuThemeFailed;
    private static WeakReference<ScreenManager>? screenManager;
    private static AccessTools.FieldRef<ScreenManager, GuiCompositeMainMenuLeft>? leftRef;
    private static AccessTools.FieldRef<ScreenManager, GuiScreen>? currentScreenRef;
    private static bool refsResolved;

    /// <summary>True while the main menu patches are in place (the main-menu gate: BetterMods present, ReplaceMainMenu on).</summary>
    public static bool IsActive { get; private set; }

    /// <summary>The <c>betteruix-vanilla.json</c> switches read by the last <see cref="Activate"/> (defaults before that).</summary>
    public static UixVanillaUiConfig Config { get; private set; } = UixVanillaUiConfig.Default;

    /// <summary>True when the named patch set or round-2 feature (e.g. <see cref="MainMenuWorldsFeature.Name"/>) is applied.</summary>
    public static bool IsApplied(string name)
    {
        lock (Gate)
        {
            return Applied.Contains(name);
        }
    }

    /// <summary>The client log (works before any world); a null logger if the platform is not up yet.</summary>
    public static ILogger Logger
    {
        get
        {
            ILogger? platform = ScreenManager.Platform?.Logger;
            if (platform is not null)
            {
                logger = platform;
            }
            return logger ??= new NullLogger();
        }
    }

    /// <summary>
    /// The theme the main menu pieces resolve their style classes with: the current <see cref="ThemeHost"/>'s (the running session's,
    /// else the main menu's, loaded on demand), else the config file's. Main-menu BetterUIX UI uses <see cref="MainMenuUi.Theme"/>
    /// (this theme with the font fallback applied).
    /// </summary>
    public static UixTheme Theme => ActiveThemeHost?.Theme ?? theme ?? (theme = LoadTheme());

    /// <summary>
    /// The current theme host: the in-game session's while one is current, else the main menu's (created here when the gate is open
    /// and no world runs; it re-reads the config, so a preset switched in game shows after the world). Null when none can be loaded.
    /// </summary>
    public static ThemeHost? ActiveThemeHost
    {
        get
        {
            if (ThemeHost.Current is { } current)
            {
                return current;
            }
            if (!IsActive || MainMenuUixRuntime.Suspended || menuThemeFailed)
            {
                return null;
            }
            LoadMenuThemeHost();
            return ThemeHost.Current;
        }
    }

    /// <summary>Makes sure a theme host exists (the preset may have been switched in game). Called when the sidebar composes.</summary>
    public static void RefreshTheme()
    {
        _ = ActiveThemeHost;
    }

    /// <summary>A world session starts (or the patches go): drop the main menu's theme host so the in-game one owns the theme.</summary>
    public static void ReleaseMenuTheme()
    {
        ThemeHost? host = menuThemeHost;
        menuThemeHost = null;
        host?.Dispose();
    }

    private static void LoadMenuThemeHost()
    {
        try
        {
            ReleaseMenuTheme();
            // The UI font weight check (does Cairo resolve the chosen cut?) runs when the host computes its theme: fonts first.
            MainMenuUixRuntime.EnsureFonts();
            menuThemeHost = ThemeHost.Load(Logger, writesGuiStyle: false);
            theme = menuThemeHost.Theme;
        }
        catch (Exception ex)
        {
            // Not retried every frame; the next Activate tries again. Theme then falls back to the config file / default preset.
            menuThemeFailed = true;
            Logger.Warning("[BetterUIX] Could not load the theme host for the main menu: {0}", ex.Message);
        }
    }

    /// <summary>
    /// A BetterUIX lang key: the game's translation, else our own lang file's (mod translations load with the first world, the menu can come
    /// before it; <see cref="UseOwnLangFiles"/>), else English. Unformatted (<see cref="UixLang"/>): a template keeps its placeholders for the
    /// caller's <c>string.Format</c>.
    /// </summary>
    public static string Text(string key, string fallback) => UixLang.Template(key, fallback);

    /// <summary>
    /// Gives <see cref="UixLang"/> the lang files next to BetterUIX.dll (the game loads a zipped mod's dll from its unpack folder, assets
    /// included). Read later, one language at a time; kept for the process.
    /// </summary>
    private static void UseOwnLangFiles()
    {
        if (UixLang.Files is not null)
        {
            return;
        }
        string? folder = null;
        try
        {
            string location = typeof(MainMenuHost).Assembly.Location;
            string? dir = string.IsNullOrEmpty(location) ? null : Path.GetDirectoryName(location);
            folder = dir is null ? null : Path.Combine(dir, "assets", BetterUixModSystem.AssetDomain, "lang");
        }
        catch (Exception)
        {
            // UixLangFiles reports the missing folder.
        }
        UixLang.Files = new UixLangFiles(BetterUixModSystem.AssetDomain, folder, message => Logger.Warning("[BetterUIX] {0}", message));
    }

    /// <summary><see cref="Text"/> for a label the game translates too: a language without our text uses the game's (<see cref="UixLang.OwnOrGame(string, string, string)"/>).</summary>
    public static string TextOrGame(string key, string gameKey, string fallback) => UixLang.OwnOrGame(key, gameKey, fallback);

    /// <summary>"Worlds": the sidebar button.</summary>
    public static string WorldsButton => TextOrGame("betteruix:mainmenu-worlds", "singleplayer-worlds", "Worlds");

    /// <summary>"Worlds": the window title and the way back to it.</summary>
    public static string WorldsTitle => TextOrGame("betteruix:worlds-title", "singleplayer-worlds", "Worlds");

    /// <summary>"Mods": the sidebar button and the window title.</summary>
    public static string ModsTitle => TextOrGame("betteruix:mainmenu-mods", "mainmenu-mods", UixModManagerText.Title);

    /// <summary>"Singleplayer": the Worlds tab.</summary>
    public static string SingleplayerTab => TextOrGame("betteruix:mainmenu-tab-singleplayer", "mainmenu-sp", "Singleplayer");

    /// <summary>"Multiplayer": the Worlds tab.</summary>
    public static string MultiplayerTab => TextOrGame("betteruix:mainmenu-tab-multiplayer", "mainmenu-mp", "Multiplayer");

    /// <summary>Remembers the game's screen manager (seen by the patches) so <see cref="Recompose"/> can reach the live menu.</summary>
    public static void Remember(ScreenManager? manager)
    {
        if (manager is not null)
        {
            screenManager = new WeakReference<ScreenManager>(manager);
        }
    }

    /// <summary>
    /// Applies the patches unless they are already in place (and still there). Reads <c>ReplaceMainMenu</c> from
    /// <c>betteruix-vanilla.json</c> first: false leaves the vanilla menu. With <paramref name="recompose"/> the live menu (if one
    /// is showing) is rebuilt so the change is visible at once (BetterMods switching the mod back on).
    /// </summary>
    public static void Activate(string source, bool recompose)
    {
        bool changed;
        lock (Gate)
        {
            if (IsActive && StillPatched())
            {
                return;
            }
            if (IsActive)
            {
                // Another mod removed them (UnpatchAll(null)): drop what is left of ours, then patch again.
                Logger.Notification("[BetterUIX] Main menu patches were removed by someone else; applying them again ({0}).", source);
                RemovePatches();
            }

            UixVanillaUiConfig config = VanillaUiConfig.Load(Logger);
            Config = config;
            // Also for the vanilla menu.
            ArabicTextPatch.Install(Logger, config);
            UseOwnLangFiles();
            if (!config.ReplaceMainMenu)
            {
                Logger.Notification("[BetterUIX] Main menu welcome screen is off ({0} is false); keeping the vanilla main menu.",
                    UixVanillaUiConfigJson.ReplaceMainMenuKey);
                return;
            }

            // The theme early (before any menu piece resolves a class): the main menu's ThemeHost unless an in-game one is current. The
            // UI font choice comes from the same file (the settings window keeps it current afterwards).
            ThemeHost.RememberFontChoice(config.UiFontWeight, config.UiFontItalic);
            ThemeHost.RememberLanguageFonts(config.LanguageFonts);
            menuThemeFailed = false;
            if (ThemeHost.Current is null || ReferenceEquals(ThemeHost.Current, menuThemeHost))
            {
                LoadMenuThemeHost();
            }
            theme ??= LoadTheme();
            // Data-defined style classes (playground exports) apply to the main menu classes too.
            StyleConfig.Load(Logger);

            harmony ??= new Harmony(VanillaUiHost.HarmonyId);
            bool tabs = TryPatch(WorldsTabsPatch.Name, WorldsTabsPatch.Apply);
            foreach (MainMenuFeature feature in Features)
            {
                if (feature.IsEnabled(config))
                {
                    TryPatch(feature.Name, feature.Apply);
                }
                else
                {
                    Logger.Notification("[BetterUIX] Main menu {0} is off ({1} is false).", feature.Name, feature.ConfigKey);
                }
            }
            MainMenuLeftPatch.UseWorldsButton = tabs || Applied.Contains(MainMenuWorldsFeature.Name);
            MainMenuCredits.Load(Logger, config.ShowMovieCredits);
            TryPatch(MainMenuLeftPatch.Name, MainMenuLeftPatch.Apply);
            TryPatch(MainMenuEscapePatch.Name, MainMenuEscapePatch.Apply);
            TryPatch(MainMenuKeyPressPatch.Name, MainMenuKeyPressPatch.Apply);
            IsActive = PatchedMethods.Count > 0;
            // Only with an active menu (its RemovePatches releases the hold; an inactive menu never runs it, so it must not hold).
            if (IsActive && config.HideVanillaFocusOverlay && !focusOverlayHeld && FocusOverlayPatch.Acquire(Logger))
            {
                // The menu's own focus rings (ornate buttons, greeting close). Shared with the in-game host (same id): reference counted,
                // removed by its own patch method only, never through the menu's own teardown.
                focusOverlayHeld = true;
                Applied.Add(FocusOverlayPatch.Name);
            }
            if (!IsActive)
            {
                ReleaseMenuTheme();
            }
            changed = IsActive;
            Logger.Notification("[BetterUIX] Main menu welcome screen ({0}): {1}.", source,
                IsActive ? string.Join(", ", Applied) : "no patch applied, vanilla main menu");
        }
        if (changed && recompose)
        {
            Recompose();
        }
    }

    /// <summary>Removes exactly the main menu patches (this id, these methods) and rebuilds the live menu as vanilla.</summary>
    public static void Deactivate(string source)
    {
        bool removed;
        lock (Gate)
        {
            removed = PatchedMethods.Count > 0;
            RemovePatches();
            Logger.Notification("[BetterUIX] Main menu welcome screen removed ({0}).", source);
        }
        if (removed)
        {
            Recompose();
        }
    }

    /// <summary>
    /// True when the menu is active but some of its own patch entries are gone (another mod's <c>UnpatchAll</c>): the next
    /// <see cref="Activate"/> re-applies them. For <see cref="MainMenuWorldExitRecheck"/>, which rebuilds a menu composed meanwhile.
    /// </summary>
    internal static bool PatchesMissing
    {
        get
        {
            lock (Gate)
            {
                return IsActive && !StillPatched();
            }
        }
    }

    /// <summary>
    /// Re-applies the shared patches the active menu relies on but does not record as its own (each re-checks only on its own
    /// triggers): the focus-overlay prefix the menu holds (<see cref="FocusOverlayPatch"/>; <see cref="Activate"/> re-acquires it only
    /// after its own patches were found missing), the UI font weight postfix (<see cref="FontWeightPatch"/>, held by the theme hosts)
    /// and the Mods screen's shared draw patches (<see cref="ModsScreenPatch.TryEnsureShared"/>). Each is a no-op when it
    /// is held / applied and still in place. Never throws.
    /// </summary>
    internal static void EnsureSharedPatches()
    {
        try
        {
            lock (Gate)
            {
                if (!IsActive)
                {
                    return;
                }
                if (focusOverlayHeld)
                {
                    FocusOverlayPatch.EnsurePatched(Logger);
                }
            }
            FontWeightPatch.EnsurePatched(Logger);
            ArabicTextPatch.Sync(Logger);
            ModsScreenPatch.TryEnsureShared();
        }
        catch (Exception ex)
        {
            Logger.Warning("[BetterUIX] Main menu: re-applying the shared patches failed: {0}", ex.Message);
        }
    }

    /// <summary>
    /// Rebuilds the sidebar of the menu that is showing (not while a world runs: the next main menu composes anyway) and marks the
    /// button of the current screen. Never throws.
    /// </summary>
    public static void Recompose()
    {
        try
        {
            // Also when nothing is recomposed now (no menu showing): the next way home rebuilds.
            MainMenuHomeReturn.Invalidate();
            ScreenManager? manager = FindScreenManager();
            if (manager is null || !ResolveRefs())
            {
                return;
            }
            GuiScreen? current = currentScreenRef!(manager);
            GuiCompositeMainMenuLeft? left = leftRef!(manager);
            if (current is null || left is null || !current.ShowMainMenu)
            {
                return;
            }
            left.Compose();
            // Recomposed in place (theme, GUI scale, patches applied again through Activate(recompose: true)): the cached screens
            // were built before it, so the next way home rebuilds the whole menu (quick return home).
            MainMenuHomeReturn.Invalidate();
            left.updateButtonActiveFlag(current switch
            {
                GuiScreenSingleplayer => "singleplayer",
                GuiScreenMultiplayer => "multiplayer",
                GuiScreenSettings => "settings",
                GuiScreenMods => "mods",
                _ => "home",
            });
        }
        catch (Exception ex)
        {
            Logger.Warning("[BetterUIX] Could not rebuild the main menu sidebar: {0}", ex.Message);
        }
    }

    private static bool TryPatch(string name, System.Func<Harmony, ILogger, IReadOnlyList<MethodBase>?> apply)
    {
        IReadOnlyList<MethodBase>? originals = VanillaUiPatching.TryPatch(harmony!, Logger, name, apply, OwnedPatches);
        if (originals is null)
        {
            return false;
        }
        PatchedMethods.AddRange(originals);
        Applied.Add(name);
        return true;
    }

    private static bool StillPatched()
    {
        foreach (MethodBase method in PatchedMethods)
        {
            Patches? info = Harmony.GetPatchInfo(method);
            if (info is null || !info.Owners.Contains(VanillaUiHost.HarmonyId))
            {
                return false;
            }
        }
        // The id on a method may be the in-game host's alone: the menu's own entries must all still be there.
        return PatchedMethods.Count > 0
            && UixPatchOwnership.AllPresent(OwnedPatches, VanillaUiPatching.PatchesOf(VanillaUiHost.HarmonyId, PatchedMethods));
    }

    private static void RemovePatches()
    {
        if (harmony is not null)
        {
            // Only the menu's own entries (TODO-0295): the in-game host's patches of the same id stay.
            VanillaUiPatching.Unpatch(harmony, Logger, OwnedPatches, "main menu");
        }
        if (focusOverlayHeld)
        {
            focusOverlayHeld = false;
            FocusOverlayPatch.Release(Logger);
        }
        PatchedMethods.Clear();
        OwnedPatches.Clear();
        Applied.Clear();
        IsActive = false;
        WorldsTabsPatch.Reset();
        MainMenuLeftPatch.Reset();
        MainMenuEscapePatch.Reset();
        MainMenuKeyPressPatch.Reset();
        foreach (MainMenuFeature feature in Features)
        {
            try
            {
                feature.Reset();
            }
            catch (Exception ex)
            {
                Logger.Warning("[BetterUIX] Main menu {0}: reset failed: {1}", feature.Name, ex.Message);
            }
        }
        MainMenuUixRuntime.Reset();
        ReleaseMenuTheme();
    }

    private static UixTheme LoadTheme()
    {
        try
        {
            return ThemeConfig.Load(Logger).Selection.Theme;
        }
        catch (Exception ex)
        {
            Logger.Warning("[BetterUIX] Could not load the theme for the main menu: {0}", ex.Message);
            return UixThemePresets.Get(ThemeConfig.DefaultPreset).Theme;
        }
    }

    private static bool ResolveRefs()
    {
        if (!refsResolved)
        {
            refsResolved = true;
            FieldInfo? left = AccessTools.Field(typeof(ScreenManager), "guiMainmenuLeft");
            FieldInfo? current = AccessTools.Field(typeof(ScreenManager), "CurrentScreen");
            if (left?.FieldType == typeof(GuiCompositeMainMenuLeft) && current?.FieldType == typeof(GuiScreen))
            {
                leftRef = AccessTools.FieldRefAccess<ScreenManager, GuiCompositeMainMenuLeft>(left);
                currentScreenRef = AccessTools.FieldRefAccess<ScreenManager, GuiScreen>(current);
            }
            else
            {
                Logger.Warning("[BetterUIX] ScreenManager.guiMainmenuLeft / CurrentScreen not found; the main menu updates at its next rebuild.");
            }
        }
        return leftRef is not null && currentScreenRef is not null;
    }

    /// <summary>The remembered screen manager, else the one behind the main menu API of <c>ScreenManager.GuiComposers</c>.</summary>
    private static ScreenManager? FindScreenManager()
    {
        if (screenManager is not null && screenManager.TryGetTarget(out ScreenManager? known))
        {
            return known;
        }
        try
        {
            object? api = AccessTools.Field(typeof(GuiComposerManager), "api")?.GetValue(ScreenManager.GuiComposers);
            if (api is not null && AccessTools.Field(api.GetType(), "screenManager")?.GetValue(api) is ScreenManager found)
            {
                Remember(found);
                return found;
            }
        }
        catch (Exception)
        {
            // Best effort only.
        }
        return null;
    }
}
