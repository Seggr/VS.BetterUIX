using System;
using System.IO;
using System.Linq;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// Loads <c>ModConfig/betteruix-vanilla.json</c> (which vanilla UI BetterUIX replaces). A missing file is created
/// with every switch on; a valid file that lacks some switches is rewritten with them added; a malformed file is
/// left alone (the defaults are used meanwhile). Parsing and sanitising are in <see cref="UixVanillaUiConfigJson"/>.
/// </summary>
internal static class VanillaUiConfig
{
    public const string FileName = "betteruix-vanilla.json";

    public static string FilePath => Path.Combine(GamePaths.ModConfig, FileName);

    public static UixVanillaUiConfig Load(ILogger logger)
    {
        string path = FilePath;
        try
        {
            if (!File.Exists(path))
            {
                Write(path, UixVanillaUiConfig.Default);
                logger.Notification("[BetterUIX] Wrote vanilla UI replacement config to {0}", path);
                return UixVanillaUiConfig.Default;
            }

            UixVanillaUiConfigResult result = UixVanillaUiConfigJson.Parse(File.ReadAllText(path));
            foreach (string error in result.Errors)
            {
                logger.Error("[BetterUIX] {0}: {1}", path, error);
            }
            foreach (string warning in result.Warnings)
            {
                logger.Warning("[BetterUIX] {0}: {1}", path, warning);
            }
            if (result.NeedsRewrite || result.MissingRestyleKeys || result.MissingHudKeys || result.MissingModApiKeys
                || result.MissingModWorkaroundKeys || result.MissingMainMenuBackgroundKeys || result.MissingCompatKeys || result.MissingFontKeys
                || result.MissingCinematicKeys || result.MissingVanillaFixKeys || result.MissingChatKeys)
            {
                Write(path, result.Config);
                logger.Notification("[BetterUIX] Added missing settings to {0}", path);
            }
            else if (result.HasRetiredKeys)
            {
                // A retired setting (no longer read) is dropped by rewriting the file.
                Write(path, result.Config);
                logger.Notification("[BetterUIX] Removed retired settings from {0}", path);
            }
            UixVanillaUiConfig c = result.Config;
            logger.Notification("[BetterUIX] Vanilla UI replacement: containers={0}, hotbar={1}, waypoints={2}, world map={3}, title bar switch={4}, "
                + "machine dialogs={5}, selector dialogs={6}, inventory={7}, character={8}, death screen={9}, character stats drawer={10}, "
                + "settings window={11}, text input dialogs={12}, book dialogs={13}, journal={14}, confirm dialog={15}, handbook={16}, "
                + "character creation={17}, NPC dialogue={18}, system dialogs={19}, trader dialogs={20}, chat={21}, creative inventory={22}, "
                + "creative tool dialogs={23}, Escape to popups={24}, JSON dialogs={25}, nutrition bar={26}, environment in character window={27}, "
                + "main menu={28}, main menu worlds={29}, main menu settings={30}, BetterMods screen restyle={31}, "
                + "loading screens restyle={32}, pause menu restyle={33}, customize playstyle as dialog={34}, movie credits={35}, "
                + "main menu world edit={36}, quick return home={37}, home layer behind screens={38}, main menu confirm={39}, "
                + "main menu message={40}, mod downloads={41}, login and update screens={42}, server dashboard={43}, "
                + "developer log restyle={44}, EvenBetterHandbook skin={46}, BetterMods icon buttons={47}, BetterMods windows: license={48}, "
                + "install queue={49}, log={50}, progress={51}, toasts={52}, license dialog={53}, open page dialog={54}, performance dialog={55}, profiles dialog={56}, browser dialog={57}, config dialog={58}; "
                + "hotbar-incompatible mods: [{45}]",
                c.ReplaceContainerDialog, c.ReplaceHotbar, c.ReplaceWaypointDialogs, c.ReplaceWorldMapFrame, c.ReplaceTitleBarMovableMenu,
                c.ReplaceMachineDialogs, c.ReplaceSelectorDialogs, c.ReplaceInventoryDialog, c.ReplaceCharacterDialog, c.ReplaceDeathScreen,
                c.ReplaceCharacterStatsPanel, c.ReplaceSettingsWindow, c.ReplaceTextInputDialogs, c.ReplaceBookDialogs, c.ReplaceJournalDialog,
                c.ReplaceConfirmDialog, c.ReplaceHandbookDialog, c.ReplaceCharacterCreation, c.ReplaceNpcDialogue, c.ReplaceSystemDialogs,
                c.ReplaceTraderDialogs, c.ReplaceChatDialog, c.ReplaceCreativeInventory, c.ReplaceCreativeToolDialogs,
                c.RouteEscapeToPopups, c.ReplaceJsonDialogs, c.ShowNutritionBar, c.MergeEnvironmentPanel, c.ReplaceMainMenu,
                c.ReplaceMainMenuWorlds, c.ReplaceMainMenuSettings, c.RestyleBetterModsScreen, c.RestyleLoadingScreens,
                c.RestylePauseMenu, c.CustomizePlaystyleAsDialog, c.ShowMovieCredits, c.ReplaceMainMenuWorldEdit, c.QuickReturnHome,
                c.ShowHomeLayerBehindScreens, c.ReplaceMainMenuConfirm, c.ReplaceMainMenuMessage, c.ReplaceMainMenuModDownloads,
                c.ReplaceMainMenuLoginUpdate, c.ReplaceMainMenuServerDashboard, c.RestyleMainMenuDevLog, string.Join(", ", c.HotbarIncompatibleMods),
                c.SkinEvenBetterHandbook, c.RestyleBetterModsIconButtons, c.RestyleBetterModsLicense, c.RestyleBetterModsInstallQueue,
                c.RestyleBetterModsLog, c.RestyleBetterModsProgress, c.RestyleBetterModsToasts, c.RestyleBetterModsLicenseDialog,
                c.RestyleBetterModsOpenPageDialog, c.RestyleBetterModsPerformanceDialog, c.RestyleBetterModsProfilesDialog,
                c.RestyleBetterModsBrowserDialog, c.RestyleBetterModsConfigDialog);
            logger.Notification("[BetterUIX] Vanilla UI global restyle: scrollbars={0}, slot tints={1}, insets={2}, switches={3}, "
                + "dialog backgrounds={4}, game overlays={5}, stat bars={6}, item tooltips={7}, key hints={8}, "
                + "hide vanilla focus overlay={9}, block info HUD={10}, tutorial HUD={11}, boss bar label={12}, dev tool dialogs={13}, "
                + "text buttons={14}, sliders={15}, dropdowns={16}, toggle buttons={17}, text inputs={18}, slot grids={29}; HUD: in-game error={19}, "
                + "discovery={20}, move block info={26}, move tool-mode icon={27}, move held-item name={28}; modder API: mod toasts={21}; "
                + "main menu background: animated={22}, vanilla motion={23}, particles={24}, file=\"{25}\"",
                c.RestyleScrollbars, c.RestyleSlotTints, c.RestyleInsets, c.RestyleSwitches, c.RestyleDialogBackgrounds,
                c.RestyleGameOverlays, c.RestyleStatbars, c.RestyleItemTooltips, c.RestyleKeyHints, c.HideVanillaFocusOverlay,
                c.RestyleBlockInfoHud, c.RestyleTutorialHud, c.RestyleBossBarLabel, c.RestyleDevToolDialogs, c.RestyleTextButtons,
                c.RestyleSliders, c.RestyleDropDowns, c.RestyleToggleButtons, c.RestyleTextInputs, c.ReplaceIngameError,
                c.ReplaceIngameDiscovery, c.AllowModToasts, c.AnimatedMainMenuBackground, c.MainMenuBackgroundMotion,
                c.MainMenuBackgroundParticles, c.MainMenuBackgroundFile, c.MoveBlockInfoHud, c.MoveToolModeIcon, c.MoveHeldItemName,
                c.RestyleSlotGrids);
            logger.Notification("[BetterUIX] Vanilla UI yield mode: non-Auto modes [{0}]; ignored Harmony owners [{1}]; incompatible mods [{2}]",
                string.Join(", ", c.CompatModes.Select(p => p.Key + "=" + p.Value)), string.Join(", ", c.CompatIgnoreOwners),
                string.Join("; ", c.IncompatibleMods.Select(p => p.Key + ": " + string.Join(", ", p.Value))));
            logger.Notification("[BetterUIX] UI font: weight={0}, italic={1}, language fonts={2}, Arabic text={3}", UixUiFontWeights.Name(c.UiFontWeight), c.UiFontItalic,
                c.LanguageFonts, c.ArabicText);
            logger.Notification("[BetterUIX] Other-mod compat switches (each only while that mod is loaded): Gourmand summary alignment={0}, "
                + "HydrateOrDiedrate stats bridge={1}, settings Mod settings page={2}, settings native BetterMods tabs={3}, "
                + "host foreign character tab={4}, A Culinary Artillery mixing bowl={5}, Combat Overhaul character tab={6}, Combat Overhaul armor tab={7}, "
                + "Overhaul lib UnpatchAll(null) scope={8}, HydrateOrDiedrate deficit strip={9}",
                c.FixGourmandSummaryAlignment, c.BridgeHydrateOrDiedrateStats, c.SettingsModTabsPage, c.SettingsNativeModTabs,
                c.HostForeignCharacterTab, c.ReplaceMixingBowlDialog, c.ReplaceCombatOverhaulCharacterTab, c.ReplaceCombatOverhaulArmorTab,
                c.FixOverhaulLibUnpatchAll, c.RestyleHydrateOrDiedrateDeficitBar);
            logger.Notification("[BetterUIX] Cinematic mode: HUD fade={0}, chat fade={1}, title cards={5}, welcome text={6}, "
                + "fade transitions={7}, letterbox={8}, idle={2} s, critical health={3}, satiety={4}",
                c.CinematicHudFade, c.CinematicChatFade, c.CinematicHudIdleSeconds, c.CinematicHudHealthCritical, c.CinematicHudSatietyCritical,
                c.CinematicTitleCards, c.CinematicWelcomeText, c.CinematicFadeTransitions, c.CinematicLetterbox);
            logger.Notification("[BetterUIX] Vanilla fixes: crafting grid batching={0}, main menu GC catch-up cap={1}",
                c.CoalesceCraftingGridMatching, c.CapMainMenuGcCatchUp);
            logger.Notification("[BetterUIX] Chat copy (BetterUIX chat only): enabled={0}, own log={1} lines per group",
                c.ChatCopy, c.ChatCopyHistoryMax);
            return c;
        }
        catch (Exception ex)
        {
            logger.Error("[BetterUIX] Could not read/write {0}: {1}. Using the defaults.", path, ex.Message);
            return UixVanillaUiConfig.Default;
        }
    }

    /// <summary>
    /// Saves the UI font choice (settings window) into the file, keeping every other setting. Returns false (logged) when the file is
    /// malformed or cannot be written: the choice then applies to the running session only.
    /// </summary>
    public static bool SaveFontChoice(ILogger logger, UixUiFontWeight weight, bool italic)
    {
        string path = FilePath;
        try
        {
            string? current = File.Exists(path) ? File.ReadAllText(path) : null;
            string? updated = UixVanillaUiConfigJson.WithFontChoice(current, weight, italic);
            if (updated is null)
            {
                logger.Warning("[BetterUIX] {0} is not valid JSON; the UI font '{1}'{2} applies to this session only (set \"{3}\" in the file to keep it).",
                    path, UixUiFontWeights.Name(weight), italic ? " italic" : "", UixVanillaUiConfigJson.UiFontWeightKey);
                return false;
            }
            if (updated != current)
            {
                Directory.CreateDirectory(GamePaths.ModConfig);
                File.WriteAllText(path, updated);
                logger.Notification("[BetterUIX] Saved UI font weight={0}, italic={1} to {2}", UixUiFontWeights.Name(weight), italic, path);
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            logger.Error("[BetterUIX] Could not save the UI font to {0}: {1}", path, ex.Message);
            return false;
        }
    }

    private static void Write(string path, UixVanillaUiConfig config)
    {
        Directory.CreateDirectory(GamePaths.ModConfig);
        File.WriteAllText(path, UixVanillaUiConfigJson.Serialize(config));
    }
}
