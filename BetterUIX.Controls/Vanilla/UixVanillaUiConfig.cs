using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Which vanilla UI the BetterUIX mod replaces (<c>ModConfig/betteruix-vanilla.json</c>). Every switch defaults to
/// true. Lives in the library (not the mod) only so its parsing can be unit tested; the mod owns the file.
/// </summary>
public sealed record UixVanillaUiConfig
{
    /// <summary>
    /// Default <see cref="HotbarIncompatibleMods"/>: mods that restyle or move the hotbar themselves (modinfo ids of
    /// HUD UI, Open Hand and ES Config GUI). HUD Shelf Essentials is not listed: the BetterUIX hotbar follows vanilla's
    /// slot bounds every frame, so a moved bar is followed. Users can edit the list.
    /// </summary>
    public static IReadOnlyList<string> DefaultHotbarIncompatibleMods { get; } =
        Array.AsReadOnly(new[] { "hudui", "openhand", "esconfiggui" });

    /// <summary>
    /// Chests, crates, labelled chests and other generic containers, plus the creature contents dialog (pack animal /
    /// saddlebag inventories, carcass harvesting: vanilla <c>GuiDialogCreatureContents</c>).
    /// </summary>
    public bool ReplaceContainerDialog { get; init; } = true;

    /// <summary>The hotbar HUD.</summary>
    public bool ReplaceHotbar { get; init; } = true;

    /// <summary>The add / edit waypoint dialogs of the world map.</summary>
    public bool ReplaceWaypointDialogs { get; init; } = true;

    /// <summary>The world map dialog and minimap frame.</summary>
    public bool ReplaceWorldMapFrame { get; init; } = true;

    /// <summary>
    /// Every vanilla dialog title bar: the menu icon and its Fixed / Movable list become an inline "Movable" label and
    /// switch (BetterUIX's own themed title bars always use the switch).
    /// </summary>
    public bool ReplaceTitleBarMovableMenu { get; init; } = true;

    /// <summary>The machine dialogs: quern, barrel and firepit.</summary>
    public bool ReplaceMachineDialogs { get; init; } = true;

    /// <summary>
    /// The selector dialogs: the tool mode dialog (F key, vanilla <c>GuiDialogToolMode</c>) and the knapping / clay
    /// forming / smithing recipe selector (vanilla <c>GuiDialogBlockEntityRecipeSelector</c>).
    /// </summary>
    public bool ReplaceSelectorDialogs { get; init; } = true;

    /// <summary>
    /// The survival / guest "Inventory and Crafting" window (vanilla <c>GuiDialogInventory</c>; the creative inventory has its own
    /// switch, <see cref="ReplaceCreativeInventory"/>).
    /// </summary>
    public bool ReplaceInventoryDialog { get; init; } = true;

    /// <summary>
    /// The character window (vanilla <c>GuiDialogCharacter</c>): themed frame and tabs, themed character tab; mod tabs keep
    /// their own content.
    /// </summary>
    public bool ReplaceCharacterDialog { get; init; } = true;

    /// <summary>The death / respawn screen (vanilla <c>GuiDialogDead</c>).</summary>
    public bool ReplaceDeathScreen { get; init; } = true;

    /// <summary>
    /// The character window's stats panel (vanilla <c>CharacterExtraDialogs.ComposeStatsGui</c>): a collapsible drawer attached to
    /// the BetterUIX character window instead of a separate "Stats" window (needs <see cref="ReplaceCharacterDialog"/>).
    /// </summary>
    public bool ReplaceCharacterStatsPanel { get; init; } = true;

    /// <summary>
    /// The in-game settings window (vanilla <c>GuiCompositeSettings</c> hosted by the escape menu): a themed window with a page
    /// list, a global search and grouped rows instead of vanilla's toggle-button pages. The main-menu settings screen stays vanilla.
    /// </summary>
    public bool ReplaceSettingsWindow { get; init; } = true;

    /// <summary>
    /// The text dialogs: sign / label / chiseled block name text (vanilla <c>GuiDialogTextInput</c> and
    /// <c>GuiDialogBlockEntityTextInput</c>) and the sign post directions (vanilla <c>GuiDialogSignPost</c>).
    /// </summary>
    public bool ReplaceTextInputDialogs { get; init; } = true;

    /// <summary>The book dialogs: reading a book (vanilla <c>GuiDialogReadonlyBook</c>) and writing one (<c>GuiDialogEditableBook</c>).</summary>
    public bool ReplaceBookDialogs { get; init; } = true;

    /// <summary>The lore journal (vanilla <c>GuiDialogJournal</c>): the entry list and the reading window.</summary>
    public bool ReplaceJournalDialog { get; init; } = true;

    /// <summary>The generic yes / no confirmation dialog (vanilla <c>GuiDialogConfirm</c>).</summary>
    public bool ReplaceConfirmDialog { get; init; } = true;

    /// <summary>
    /// The survival handbook (vanilla <c>GuiDialogSurvivalHandbook</c>) and (batch 7a) the command handbook (<c>GuiDialogCommandHandbook</c>,
    /// no item category dropdown): overview list and detail pages in one themed window with the category tabs inside. Mods' handbook
    /// subclasses stay vanilla.
    /// </summary>
    public bool ReplaceHandbookDialog { get; init; } = true;

    /// <summary>
    /// Character creation (vanilla <c>GuiDialogCreateCharacter</c>: first join and <c>.charsel</c>) and the barber (vanilla
    /// <c>GuiDialogHairStyling</c>): themed window with the tabs inside, colour swatches, arrow pickers and a compact barber with
    /// per-part costs. Mods' subclasses stay vanilla; any failure composes the vanilla dialog.
    /// </summary>
    public bool ReplaceCharacterCreation { get; init; } = true;

    /// <summary>
    /// NPC dialogue (vanilla <c>GuiDialogueDialog</c>): themed window with a portrait column (the NPC rendered live) and the player
    /// answers as numbered buttons (number keys 1 - 8 still answer). Mods' subclasses stay vanilla; any failure composes the vanilla
    /// dialog.
    /// </summary>
    public bool ReplaceNpcDialogue { get; init; } = true;

    /// <summary>
    /// Minor system dialogs on the compact themed shell: first launch info (<c>GuiDialogFirstlaunchInfo</c>), story generation
    /// failed (<c>GuiDialogStoryGenFailed</c>), confirm remapping (<c>GuiDialogConfirmRemapping</c>), the startup log viewer
    /// (<c>GuiDialogLogViewer</c>) and the "host not responding" HUD (<c>HudDisconnected</c>).
    /// </summary>
    public bool ReplaceSystemDialogs { get; init; } = true;

    /// <summary>
    /// Trader windows (batch 6d): the trader (<c>GuiDialogTrader</c>: tabs inside the window, one fixed size, price tags on the
    /// trade slots, themed auction list), the auction purchase confirmation (<c>GuiDialogConfirmPurchase</c>) and the create auction
    /// dialog (<c>GuiDialogCreateAuction</c>). Mods' subclasses stay vanilla; any failure composes the vanilla dialog.
    /// </summary>
    public bool ReplaceTraderDialogs { get; init; } = true;

    /// <summary>
    /// The chat (batch 6e, <c>HudDialogChat</c>): themed group tabs with an unread dot, a themed chat input with the target group;
    /// vanilla's composers, element keys and types, key handling, chat events and history stay vanilla. Skipped (vanilla) when another
    /// mod patches the chat's compose, text, render or key methods; any failure composes the vanilla chat.
    /// </summary>
    public bool ReplaceChatDialog { get; init; } = true;

    /// <summary>
    /// Chat copy (only with the BetterUIX chat, <see cref="ReplaceChatDialog"/>): right-click a message in the chat history for "Copy message"
    /// and "Copy all (this tab)" (plain text to the clipboard, a short toast confirms). "Copy all" reads BetterUIX's own per-group chat log
    /// (session only, <see cref="ChatCopyHistoryMax"/> lines per group) instead of vanilla's 30-line history. False: no menu, no log.
    /// </summary>
    public bool ChatCopy { get; init; } = true;

    /// <summary>
    /// Lines per chat group BetterUIX's own chat log keeps for "Copy all" (<see cref="ChatCopy"/>), clamped to
    /// [<see cref="UixChatCopy.MinHistoryMax"/>, <see cref="UixChatCopy.MaxHistoryMax"/>]; never written to disk.
    /// </summary>
    public int ChatCopyHistoryMax { get; init; } = UixChatCopy.DefaultHistoryMax;

    /// <summary>
    /// The creative inventory (batch 7a, vanilla <c>GuiDialogInventory</c> in creative mode): themed resizable window with the
    /// category tabs inside (the nav shrinks / scrolls when mods add many tabs), themed search and slot grid; vanilla element keys,
    /// Ctrl+F search and deleting the held stack by clicking the grid kept. Skipped (vanilla) when another mod patches the creative
    /// compose / search / tab methods; any failure composes the vanilla window.
    /// </summary>
    public bool ReplaceCreativeInventory { get; init; } = true;

    /// <summary>
    /// The creative / admin tool dialogs (batch 7b) on the compact themed shell: command, conditional and ticker block editors, the loot /
    /// block and item stack randomizers, the dungeon tile constraint, the macro editor and (VSCreativeMod, when present) the WorldEdit scroll
    /// tool mode picker and file confirmation. Vanilla element keys and types kept (switches stay vanilla, restyled); mods' subclasses and
    /// dialogs another mod patches stay vanilla; any failure keeps the vanilla dialog.
    /// </summary>
    public bool ReplaceCreativeToolDialogs { get; init; } = true;

    /// <summary>
    /// Escape routing (batch 7a): while a BetterUIX popup (a dropdown in a converted dialog) is open, Escape closes only that popup instead
    /// of every open dialog. False: Escape behaves exactly like vanilla.
    /// </summary>
    public bool RouteEscapeToPopups { get; init; } = true;

    /// <summary>
    /// Generic JSON dialogs (batch 7c, <c>GuiJsonDialog</c>: the teleporter manager and the WorldEdit tool bar, settings, controls and tool
    /// options): themed controls in vanilla's layout and footprint, every keyed element still castable (sliders, dropdowns, toggle buttons and
    /// number fields are vanilla subclasses, switches stay vanilla). Only the allow-listed dialog codes convert; dialogs another mod patches
    /// stay vanilla; any failure keeps the vanilla dialog.
    /// </summary>
    public bool ReplaceJsonDialogs { get; init; } = true;

    /// <summary>
    /// The nutrition bar (HUD): a thin stacked bar flush with the bottom of the satiety (hunger) stat bar showing the five food
    /// categories (fruit, vegetable, grain, protein, dairy), each segment its category's fill, so a full bar means every category
    /// is full. Drawn over vanilla's or the restyled satiety bar; vanilla bounds never move. Hidden with the satiety bar.
    /// </summary>
    public bool ShowNutritionBar { get; init; } = true;

    /// <summary>
    /// The character window's Environment panel (vanilla <c>CharacterExtraDialogs.ComposeEnvGui</c>): no separate window; its
    /// lines (date, temperature, rainfall and any mod lines from <c>OnEnvText</c>) are shown in a strip inside the BetterUIX
    /// character window and update live (needs <see cref="ReplaceCharacterDialog"/>). False: the vanilla Environment window.
    /// </summary>
    public bool MergeEnvironmentPanel { get; init; } = true;

    /// <summary>
    /// The main menu welcome screen (FEAT-0057): the BetterUIX logo as the title, the menu buttons grouped (Worlds = one screen with
    /// Singleplayer / Multiplayer tabs, Mods, no Credits button) and the game's credit names slowly scrolling on the right. Only when
    /// BetterMods is installed and enabled (its early-load hook makes it work on the first menu after launch). False: vanilla menu.
    /// </summary>
    public bool ReplaceMainMenu { get; init; } = true;

    /// <summary>
    /// Main menu round 2: one BetterUIX Worlds window (Singleplayer and Multiplayer merged, search / sort, direct connect, public
    /// servers side by side) instead of vanilla's two screens. Needs the main-menu gate (<see cref="ReplaceMainMenu"/> on and
    /// BetterMods installed and enabled). False: vanilla's Singleplayer / Multiplayer screens (with the welcome screen's tab strip).
    /// </summary>
    public bool ReplaceMainMenuWorlds { get; init; } = true;

    /// <summary>
    /// Main menu round 2, decision 12: Create New World, Modify World and Customize Playstyle drawn inside the BetterUIX Worlds window
    /// shell (audit CF-01: its own key, was part of <see cref="ReplaceMainMenuWorlds"/>). Part of <see cref="ReplaceMainMenuWorlds"/> (no
    /// effect without it). False: vanilla's full-page New World / Modify World / Customize screens, reached from the BetterUIX Worlds window.
    /// </summary>
    public bool ReplaceMainMenuWorldEdit { get; init; } = true;

    /// <summary>
    /// Main menu round 2: the main menu's Settings screen uses the BetterUIX settings window layout (as in game, see
    /// <see cref="ReplaceSettingsWindow"/>). Needs the main-menu gate. False: vanilla's main-menu Settings screen.
    /// </summary>
    public bool ReplaceMainMenuSettings { get; init; } = true;

    /// <summary>
    /// Main menu round 2: Customize Playstyle (from Create New World and Modify World) opens as a modal dialog over the frozen parent
    /// window (scrim, card sized to its content and clamped to the Worlds window) instead of a full page inside the Worlds window.
    /// Part of <see cref="ReplaceMainMenuWorldEdit"/> (no effect without it). False: the full-page Customize inside the Worlds window.
    /// </summary>
    public bool CustomizePlaystyleAsDialog { get; init; } = true;

    /// <summary>
    /// Main menu: the home screen's credits column shows the curated "movie credits" (FEAT-0057 c6: title card, department headings,
    /// role / name rows, translator languages, a linear fade band at both edges) from the mod's data file
    /// (<c>assets/betteruix/config/mainmenu-credits.json</c>; missing or invalid: the game's own credits in the same look). Part of
    /// <see cref="ReplaceMainMenu"/> (no effect without it). False: the plain scrolling list of the game's credit names.
    /// </summary>
    public bool ShowMovieCredits { get; init; } = true;

    /// <summary>
    /// Main menu continuity (user decision 2026-12-08): going home (a menu window's close button, Escape, the Settings window's leave)
    /// switches back to the home screen the way vanilla's logo click does (<c>ScreenManager.LoadScreen(mainScreen)</c>): the sidebar,
    /// the background and every cached screen stay as they are (the Worlds window keeps its search, selection and scroll, Settings its
    /// page). A full menu rebuild (<c>ScreenManager.StartMainMenu</c>) still runs when the menu needs one (language or fonts, mod
    /// enable / disable or the BetterMods profile changed, <see cref="UixMainMenuReinitKey"/>) and after a screen failed. Part of
    /// <see cref="ReplaceMainMenu"/> (no effect without it). False: every way home rebuilds the whole menu (the old behaviour).
    /// </summary>
    public bool QuickReturnHome { get; init; } = true;

    /// <summary>
    /// Main menu continuity (user decision 2026-12-08, reverses FEAT-0057's "other screens: no logo, no credits"): the home screen's
    /// full-window logo and credits roll keep drawing behind every other menu screen (Worlds, Settings, Mods, ...), dimmed by the
    /// <c>mainmenu.home.scrim</c> overlay, so those windows read as drawn on top of the home screen (draw only: no hover, no clicks).
    /// The greeting box and the bar quote stay home-only. Part of <see cref="ReplaceMainMenu"/> (no effect without it). False: other
    /// menu screens show only vanilla's background (the old behaviour).
    /// </summary>
    public bool ShowHomeLayerBehindScreens { get; init; } = true;

    /// <summary>
    /// Main menu (run 2, item m1): vanilla's confirmation screen (<c>GuiScreenConfirmAction</c>: delete / back up / repair / upgrade a
    /// world, coremod warning, open an external link, game update, join via link, restart, server-entry and Vintagehosting deletes) is
    /// drawn as a themed modal card over the menu (title with icon, body, Cancel / Confirm; the confirm in <c>button.danger</c> only for
    /// destructive answers). Same questions, texts and answers as vanilla. Part of <see cref="ReplaceMainMenu"/> (no effect without it).
    /// False: vanilla's confirmation dialog.
    /// </summary>
    public bool ReplaceMainMenuConfirm { get; init; } = true;

    /// <summary>
    /// Main menu: vanilla's message screen (<c>GuiScreenMessage</c>: a title, a text and a Back button, e.g. "Unable to save changes"
    /// when Modify World cannot open the save) shows as a themed card (the modal surface: title bar with close, muted body, Back) on top
    /// of the home layer, centred in the area right of the menu buttons. Back, the close button and Escape all run vanilla's own Back
    /// handler. Part of <see cref="ReplaceMainMenu"/> (no effect without it). False: vanilla's message screen.
    /// </summary>
    public bool ReplaceMainMenuMessage { get; init; } = true;

    /// <summary>
    /// Main menu run 2 (window inventory TODO-0309): vanilla's mod download screen (<c>GuiScreenDownloadMods</c>: the mods a server
    /// needs, missing dependencies, a <c>vintagestorymodinstall://</c> link) as a themed card over the home layer: the disclaimer
    /// card, then one row per mod with its status and a progress bar, and vanilla's buttons (every handler, download and join stays
    /// vanilla's). Part of <see cref="ReplaceMainMenu"/> (no effect without it). False: vanilla's screen.
    /// </summary>
    public bool ReplaceMainMenuModDownloads { get; init; } = true;

    /// <summary>
    /// Main menu account screens: vanilla's login form (GuiScreenLogin: e-mail, password, TOTP code, Forgot Password?, Login, Quit,
    /// status) and the game update download (GuiScreenGetUpdate) recomposed as a themed modal card over the menu background. Vanilla's
    /// composer codes, element keys, inputs, handlers and credential handling stay; only the look changes. A login screen the game
    /// composed before the main-menu patches were applied (the start-up login) stays vanilla. Part of <see cref="ReplaceMainMenu"/>
    /// (no effect without it). False: vanilla's login and update screens.
    /// </summary>
    public bool ReplaceMainMenuLoginUpdate { get; init; } = true;

    /// <summary>
    /// Main menu: the Vintagehosting server dashboard (vanilla <c>GuiScreenServerDashboard</c>, the "Game server" screen) repainted in
    /// place: the window frame as the converted windows' card, the text buttons in the BetterUIX button look and the shared close X that
    /// goes home (<see cref="UixServerDashboardStyles"/>); vanilla's sub-screens, element keys, handlers and status probes stay. Needs the
    /// main-menu gate. False: vanilla's dashboard.
    /// </summary>
    public bool ReplaceMainMenuServerDashboard { get; init; } = true;

    /// <summary>
    /// Developer mode's world loading dialog (vanilla <c>GuiScreenConnectingToServer.ComposeDeveloperLogDialog</c>: the singleplayer world
    /// load and leaving a world while developer mode is on) repainted in place as a themed log viewer window (title bar, log well with the
    /// themed scrollbar, Open Logs folder and Cancel buttons) over a full-window backdrop, consistent with the BetterUIX log viewer. Needs
    /// the main-menu gate (independent of <see cref="RestyleLoadingScreens"/>). False: vanilla's developer log dialog.
    /// </summary>
    public bool RestyleMainMenuDevLog { get; init; } = true;

    /// <summary>
    /// EvenBetterHandbook skin: when the mod EvenBetterHandbook (mod id <c>evenbetterhandbook</c>) replaces the survival handbook,
    /// BetterUIX registers its native handbook window (the converted handbook's frame, tabs, list and page well) as EvenBetterHandbook's
    /// presenter through EvenBetterHandbook's public API (bound by reflection, contract version 1; no compile dependency). The hotkeys
    /// and handbook links stay EvenBetterHandbook's; it routes them to this window. No effect without EvenBetterHandbook. False:
    /// EvenBetterHandbook's own window.
    /// </summary>
    public bool SkinEvenBetterHandbook { get; init; } = true;

    /// <summary>
    /// Main menu round 2: BetterMods' Mods screen (cards, detail pane, profiles, notices) restyled with BetterUIX elements. Needs the
    /// main-menu gate. False: the Mods screen as BetterMods draws it.
    /// </summary>
    public bool RestyleBetterModsScreen { get; init; } = true;

    /// <summary>
    /// BetterMods' icon card buttons (its diagnostics on/off toggle on its own mod card, BetterMods 1.2.15+) drawn as BetterUIX icon
    /// buttons (<c>mods.cardbutton.icon</c> / <c>.off</c> / <c>.slash</c>, tooltip in the BetterUIX tooltip) on the restyled card, as an icon
    /// button on the row beside the "more" button in BetterUIX's mod manager layout, and with the themed glyph in BetterMods' own native
    /// layout. Needs <see cref="RestyleBetterModsScreen"/>. False: as before (an elided label on the restyled card, an entry in the row's
    /// "more" menu, BetterMods' own glyph in its native layout).
    /// </summary>
    public bool RestyleBetterModsIconButtons { get; init; } = true;

    /// <summary>
    /// Main menu: BetterMods' license window (<c>GuiScreenLicensePrompt</c>) painted with BetterUIX elements: header with icon,
    /// hairline and a close X (= Escape, closes without an answer), outline buttons, Accept primary. Which texts must be opened first,
    /// the pages and the answers stay BetterMods'. Needs <see cref="RestyleBetterModsScreen"/>. False: BetterMods' look.
    /// </summary>
    public bool RestyleBetterModsLicense { get; init; } = true;

    /// <summary>
    /// Main menu: BetterMods' install queue (<c>GuiScreenModInstallQueue</c> and its cards) painted with BetterUIX elements. Needs
    /// <see cref="RestyleBetterModsScreen"/>. False: BetterMods' look.
    /// </summary>
    public bool RestyleBetterModsInstallQueue { get; init; } = true;

    /// <summary>
    /// Main menu: BetterMods' log window (<c>GuiScreenBetterModsLog</c>) painted with BetterUIX elements; the colours of its lines and
    /// its monospaced font stay. Needs <see cref="RestyleBetterModsScreen"/>. False: BetterMods' look.
    /// </summary>
    public bool RestyleBetterModsLog { get; init; } = true;

    /// <summary>
    /// Main menu: BetterMods' progress window (<c>GuiScreenBetterModsProgress</c>) painted with BetterUIX elements. Needs
    /// <see cref="RestyleBetterModsScreen"/>. False: BetterMods' look.
    /// </summary>
    public bool RestyleBetterModsProgress { get; init; } = true;

    /// <summary>
    /// Main menu: BetterMods' notifications (<c>BetterModsToast</c>) in the <c>bettermods.toast.*</c> looks, with a hover look on the
    /// clickable ones. Timers and clicks stay BetterMods'. Needs <see cref="RestyleBetterModsScreen"/>. False: BetterMods' look.
    /// </summary>
    public bool RestyleBetterModsToasts { get; init; } = true;

    /// <summary>
    /// In a world: BetterMods' license dialog (<c>GuiDialogLicensePrompt</c>): Accept as the primary button, the others outline (the
    /// global restyle does the rest). Needs <see cref="RestyleTextButtons"/>. False: every button in the global look.
    /// </summary>
    public bool RestyleBetterModsLicenseDialog { get; init; } = true;

    /// <summary>
    /// In a world: BetterMods' "Open mod page" question (<c>GuiDialogOpenModPage</c>): Open as the primary button, the others outline.
    /// Needs <see cref="RestyleTextButtons"/>. False: every button in the global look.
    /// </summary>
    public bool RestyleBetterModsOpenPageDialog { get; init; } = true;

    /// <summary>
    /// In a world: the buttons of BetterMods' performance window (<c>GuiDialogModPerformance</c>) in the outline look. Needs
    /// <see cref="RestyleTextButtons"/>. False: the global look.
    /// </summary>
    public bool RestyleBetterModsPerformanceDialog { get; init; } = true;

    /// <summary>
    /// In a world: BetterMods' Mod Profiles window (<c>GuiDialogModProfiles</c>, both layouts): profile list / tabs, chips, toggle-all
    /// box, mod rows and cards, version menu, rename panel, notices, and a text when the filter finds nothing. Paint only. Window, well,
    /// buttons and fields come from the global restyles. False: BetterMods' look.
    /// </summary>
    public bool RestyleBetterModsProfilesDialog { get; init; } = true;

    /// <summary>
    /// In a world: BetterMods' mod browser (<c>GuiDialogModDbBrowser</c>): rows, texts, Queue install as the primary button. Paint only.
    /// False: BetterMods' look.
    /// </summary>
    public bool RestyleBetterModsBrowserDialog { get; init; } = true;

    /// <summary>
    /// In a world: BetterMods' config editor (<c>GuiDialogConfigEditor</c>): its own clipped controls drawn like the rest (large switch,
    /// tall slider with its value), fields with an error, lighter error texts, Save as the primary button. Paint only. False: BetterMods'
    /// look.
    /// </summary>
    public bool RestyleBetterModsConfigDialog { get; init; } = true;

    /// <summary>
    /// World loading screens: vanilla's singleplayer load / multiplayer connect (GuiScreenConnectingToServer), leaving a world
    /// (GuiScreenExitingServer) and the disconnected screen (GuiScreenDisconnected) repainted in place in the welcome-screen look
    /// (logo, translucent panel, themed scrollbar, ornate button, bottom bar). Needs the main-menu gate. Developer mode's loading
    /// dialog has its own switch (<see cref="RestyleMainMenuDevLog"/>). False: vanilla's loading screens.
    /// </summary>
    public bool RestyleLoadingScreens { get; init; } = true;

    /// <summary>
    /// In-game pause (escape) menu: vanilla's GuiDialogEscapeMenu repainted in place (scrim over the world and HUD, small logo,
    /// translucent panel, ornate buttons in vanilla's order and groups, themed hosting lines; the open-to-LAN / internet confirm in
    /// the same panel, Escape there returns to the menu). Not gated on BetterMods. False: vanilla's escape menu.
    /// </summary>
    public bool RestylePauseMenu { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B): every vanilla scrollbar (<c>GuiElementScrollbar</c>, and <c>GuiElementCompactScrollbar</c> in
    /// dropdown popups and chat) is drawn as a thin themed pill instead of vanilla's brown track and handle.
    /// </summary>
    public bool RestyleScrollbars { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B): vanilla slots with their own background colour (bag slots, gear slots) get a themed well
    /// tinted toward that colour instead of a solid fill in the raw colour.
    /// </summary>
    public bool RestyleSlotTints { get; init; } = true;

    /// <summary>Global restyle (tier B): vanilla insets (<c>AddInset</c>) are drawn as themed wells.</summary>
    public bool RestyleInsets { get; init; } = true;

    /// <summary>Global restyle (tier B): vanilla switches (<c>AddSwitch</c>) are drawn as compact themed toggles.</summary>
    public bool RestyleSwitches { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B): vanilla dialog backgrounds (<c>AddDialogBG</c> / <c>AddShadedDialogBG</c>) get the themed card
    /// look instead of the dirt pattern and brown stroke.
    /// </summary>
    public bool RestyleDialogBackgrounds { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B): vanilla HUD overlay panels (<c>AddGameOverlay</c>: block info, coordinates, tutorial, chat
    /// backdrop) get the themed translucent panel instead of the flat brown rectangle.
    /// </summary>
    public bool RestyleGameOverlays { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B): vanilla stat bars (health, oxygen, satiety, boss bars, nutrition, mod bars) are drawn as themed
    /// bars (theme colours for the vanilla bar colours, ticks, previous-value ghost, flash ring). Bounds never move.
    /// </summary>
    public bool RestyleStatbars { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B): item tooltips (slot hover info everywhere, handbook stacks) get a themed card and preview well.
    /// </summary>
    public bool RestyleItemTooltips { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B): key hints (<c>HotkeyComponent.DrawHotkey</c>: interaction help, VTML hotkeys, handbook, tutorial)
    /// become themed key chips, and the world interaction help lines get translucent pills.
    /// </summary>
    public bool RestyleKeyHints { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B, wave 5 review of ST-02 / ST-04): hides vanilla's focus overlay (<c>GuiElement.RenderFocusOverlay</c>, a
    /// translucent white rectangle over the Tab-focused element) for elements that draw their own BetterUIX focus ring
    /// (<c>IUixFocusRingOwner</c>: every UixElement, the themed dropdown / number input, the main-menu buttons and greeting close, the
    /// map layer sidebar). Plain vanilla elements keep vanilla's overlay.
    /// </summary>
    public bool HideVanillaFocusOverlay { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B, run 2 item h1): the text of the block / entity info HUD (vanilla <c>HudElementBlockAndEntityInfo</c>,
    /// Ctrl+B) in the theme's faces and label colours: the title in the medium face (<c>label</c>), the rich-text detail in the body
    /// face (<c>label.muted</c>), VTML trait / flavour colours mapped to the theme. Content, sizes, links, icons and vanilla's auto
    /// layout stay vanilla; the overlay panel itself is <see cref="RestyleGameOverlays"/>.
    /// </summary>
    public bool RestyleBlockInfoHud { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B, TODO-0139): the tutorial HUD (<c>HudTutorial</c>) sits 10 px off the right screen edge and its steps
    /// use the theme step classes (<c>tutorial.step</c>, <c>tutorial.step.done</c>, a <c>tutorial.check</c> checkmark instead of
    /// vanilla's VTML green). Content, sizes, links and hotkeys stay vanilla.
    /// </summary>
    public bool RestyleTutorialHud { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B, TODO-0140): the boss health bar name label (vanilla <c>HudBosshealthBars</c>) gets the themed label font
    /// (style class <c>bossbar.label</c>: theme medium face, outline for legibility). Text and bounds stay vanilla.
    /// </summary>
    public bool RestyleBossBarLabel { get; init; } = true;

    /// <summary>
    /// Restyle (tier B, scoped to the developer tool dialogs, run 2 item d1): the vertical tabs of the Transform Editor and the
    /// Block Hitbox Editor (composer <c>transformeditor</c>) become a themed side nav (<c>nav.item</c> / <c>nav.item.selected</c> on a
    /// tab rail drawn in the <c>card</c> class at elevation 0, attached to the window's left edge) at vanilla's geometry. Text buttons, sliders, dropdowns,
    /// toggles and text inputs of those dialogs follow their own global switches; the tick profiler is covered by
    /// <see cref="RestyleGameOverlays"/> and the GuiStyle bridge.
    /// </summary>
    public bool RestyleDevToolDialogs { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B, TODO-0127): vanilla text buttons (<c>AddButton</c> / <c>AddSmallButton</c>, every style except the
    /// text-only <c>None</c>) are drawn in the <c>button.secondary</c> look with vanilla's text, bounds and hit area.
    /// </summary>
    public bool RestyleTextButtons { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B, TODO-0127): vanilla sliders (<c>AddSlider</c>) are drawn like <c>UixSliderControl</c> (slider.track,
    /// slider.fill, slider thumb, slider.value bubble, slider.alarm wash); values, input and hit area stay vanilla's.
    /// </summary>
    public bool RestyleSliders { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B, TODO-0208): vanilla dropdowns (<c>AddDropDown</c> / <c>AddMultiSelectDropDown</c>) get the themed field with a
    /// chevron and the themed list (the <c>dropdown</c>, <c>dropdown.menu</c>, <c>dropdown.option</c>, <c>dropdown.option.selected</c> classes
    /// of <c>UixDropDown</c>).
    /// </summary>
    public bool RestyleDropDowns { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B, TODO-0208): vanilla toggle and icon buttons (<c>AddToggleButton</c>, <c>AddIconButton</c>, toggle button groups)
    /// are drawn like <c>UixToggleButton</c> (the <c>toggle</c> / <c>toggle.on</c> classes).
    /// </summary>
    public bool RestyleToggleButtons { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B, TODO-0208): vanilla text inputs, text areas and number inputs (<c>AddTextInput</c>, <c>AddTextArea</c>,
    /// <c>AddNumberInput</c>) get the themed field (<c>input</c>, focus ring, themed caret; number inputs also the <c>input.stepper</c> halves).
    /// </summary>
    public bool RestyleTextInputs { get; init; } = true;

    /// <summary>
    /// Global restyle (tier B): vanilla and mod item slot grids (<c>GuiElementItemSlotGrid</c>, <c>GuiElementItemSlotGridExcl</c> and other
    /// <c>GuiElementItemSlotGridBase</c> subclasses that keep vanilla's slot drawing) draw their slot wells like BetterUIX's own
    /// <c>UixItemSlotGrid</c> (style classes <c>slot</c> / <c>slot.selected</c>, a slot's own background colour through <c>slot.tinted</c>).
    /// Clicks, packets, tooltips, items and overlays stay vanilla; a subclass that overrides the drawing keeps its own.
    /// </summary>
    public bool RestyleSlotGrids { get; init; } = true;

    /// <summary>The in-game error HUD (vanilla <c>HudIngameError</c>): a themed danger toast in vanilla's lane.</summary>
    public bool ReplaceIngameError { get; init; } = true;

    /// <summary>The discovery banner HUD (vanilla <c>HudIngameDiscovery</c>): themed font and colour, centred, flanking rules.</summary>
    public bool ReplaceIngameDiscovery { get; init; } = true;

    /// <summary>
    /// The block / entity info HUD (vanilla <c>HudElementBlockAndEntityInfo</c>, Ctrl+B) moves from the top centre to above the
    /// temporal gear (<see cref="UixHudPlacement"/>): its bottom sits lift above min(gear top, highest status bar) - gap and it grows
    /// upward, capped below the crosshair clearance line and at the height cap; extra detail lines are clipped with a fade. Falls back
    /// to vanilla's top centre when not even the name line fits. Content, fonts and timing stay vanilla (fonts: <see cref="RestyleBlockInfoHud"/>).
    /// </summary>
    public bool MoveBlockInfoHud { get; init; } = true;

    /// <summary>
    /// The tool-mode icon (drawn by vanilla <c>HudHotbar</c> at centre + 200, top 8 while the held item has modes) moves next to the
    /// crosshair (<see cref="UixHudPlacement.ToolModeIconRect"/>) on a themed box (style class <c>hud.toolmode</c>).
    /// </summary>
    public bool MoveToolModeIcon { get; init; } = true;

    /// <summary>
    /// The held-item name popup moves from its lane above the hotbar to beside the gear, left of the widest info panel and above the
    /// highest status bar (<see cref="UixHudPlacement.HeldItemNameRect"/>). Applies to the BetterUIX hotbar (<see cref="ReplaceHotbar"/>);
    /// vanilla's own hotbar keeps its lane.
    /// </summary>
    public bool MoveHeldItemName { get; init; } = true;

    /// <summary>
    /// Modder API (<c>BetterUIX.Api.BetterUixApi</c> and the <c>betteruix:toast</c> event): whether other mods may show toasts.
    /// Off suppresses every API toast (BetterUIX's own toasts are unaffected).
    /// </summary>
    public bool AllowModToasts { get; init; } = true;

    /// <summary>
    /// Workaround for another mod's bug (only while Gourmand is loaded; without it nothing is patched): Gourmand 1.9.7's character tab
    /// summary mixes device-pixel text widths into the unscaled <c>PaddingRight</c> of its description column, so the value column is
    /// misaligned at GUI scale other than 1. True: BetterUIX rescales those paddings (<c>GourmandSummaryAlignmentPatch</c>).
    /// </summary>
    public bool FixGourmandSummaryAlignment { get; init; } = true;

    /// <summary>
    /// Compat bridge (only while HydrateOrDiedrate is loaded; without it nothing changes): HydrateOrDiedrate (2.5.11) adds its thirst rows to
    /// vanilla's stats window with a transpiler on <c>CharacterExtraDialogs.ComposeStatsGui</c>, which BetterUIX's stats drawer
    /// (<see cref="ReplaceCharacterStatsPanel"/>) replaces. True: the drawer calls HydrateOrDiedrate's row builder itself, lays its rows
    /// out on the drawer's columns and does not yield the drawer to that transpiler. False: the drawer yields to it (vanilla stats window).
    /// </summary>
    public bool BridgeHydrateOrDiedrateStats { get; init; } = true;

    /// <summary>
    /// Compat bridge (only while another mod adds settings to vanilla's settings window; without one nothing changes): VS 1.22.7 has no
    /// API for settings tabs, so mods patch <c>GuiCompositeSettings</c>'s header (<c>ComposerHeader</c> / <c>updateButtonBounds</c>, e.g.
    /// BetterMods 1.2.10's per-mod config tabs) or its page builders (<c>On*Options</c>), which BetterUIX's settings window
    /// (<see cref="ReplaceSettingsWindow"/>, <see cref="ReplaceMainMenuSettings"/>) never calls. True: the window gets a "Mod settings"
    /// page listing those mods with a button that opens vanilla's settings window once, and a void prefix on <c>OpenSettingsMenu</c>
    /// (it cannot skip vanilla) no longer makes the in-game window yield (<see cref="UixForeignSettingsTabs"/>). False: no page, and
    /// such a prefix makes the in-game window yield as before.
    /// </summary>
    public bool SettingsModTabsPage { get; init; } = true;

    /// <summary>
    /// Compat bridge (only while BetterMods publishes its settings tabs API, <c>BetterMods.Api.SettingsTabsApi</c> version 1; without it
    /// nothing changes): BetterMods' per-mod config tabs become native pages of BetterUIX's settings window (in game and on the main
    /// menu) under a "Mods" heading in the page list, with BetterUIX rows and a Save / Revert bar (<see cref="UixModSettingsTabs"/>). BetterMods
    /// is then left off the "Mod settings" hand-off page (<see cref="SettingsModTabsPage"/>), which stays for other mods and as the
    /// fallback when the API is missing or fails. False: BetterMods' tabs are reachable through the hand-off page only, as before.
    /// </summary>
    public bool SettingsNativeModTabs { get; init; } = true;

    /// <summary>
    /// Compat bridge (only while another mod patches <c>GuiDialogCharacter.ComposeCharacterTab</c>; without such a patch nothing changes):
    /// the BetterUIX character window (<see cref="ReplaceCharacterDialog"/>) stays, and its Character tab is the dialog's real (patched)
    /// <c>ComposeCharacterTab</c> hosted in the window's tab area like other mods' tabs (the window sizes itself to that tab), instead of
    /// BetterUIX's native Character tab. False: such a patch makes the whole character window yield to vanilla, as before.
    /// </summary>
    public bool HostForeignCharacterTab { get; init; } = true;

    /// <summary>
    /// Native conversion of another mod's window (only while A Culinary Artillery, mod id <c>aculinaryartillery</c>, is loaded; without it
    /// nothing changes): its mixing bowl dialog becomes a BetterUIX window like the quern (recipe preview well with a lock badge, themed
    /// progress arrow, cooking-container hint on the empty pot slot), keeping ACA's element keys so its own updates keep working
    /// (<see cref="UixMixingBowlCompat"/>). False: ACA's own dialog (with the global restyles).
    /// </summary>
    public bool ReplaceMixingBowlDialog { get; init; } = true;

    /// <summary>
    /// Native version of another mod's Character tab (only while Overhaul lib legacy compat, mod id <c>overhaulliblegacycompat</c>, is loaded;
    /// without it nothing changes): its Character tab (armour, gear, belt, backpack and misc slots, the player model) is rebuilt with BetterUIX
    /// elements on one uniform grid, bound to its inventory and slot ids (its Vanity view is not rebuilt: unfinished in that mod, see
    /// <see cref="UixCombatOverhaulCompat"/>). Only while that mod's prefix is the only foreign patch on <c>ComposeCharacterTab</c>; otherwise, or when a member it
    /// needs is missing, its own tab is hosted (<see cref="HostForeignCharacterTab"/>) (<see cref="UixCombatOverhaulCompat"/>). False: its
    /// own tab, hosted as is.
    /// </summary>
    public bool ReplaceCombatOverhaulCharacterTab { get; init; } = true;

    /// <summary>
    /// Native version of another mod's Armor character tab (only while Overhaul lib legacy compat, mod id <c>overhaulliblegacycompat</c>, is
    /// loaded and adds its "Armor" tab, i.e. with Combat Overhaul or its fork; without it nothing changes): the tab's attack tier slider, mode
    /// button, legends, the Outer / Middle / Skin armour slots per body zone and the protection stats are rebuilt with BetterUIX elements sized
    /// to the character window (no sideways scrolling; taller than the window it scrolls vertically), bound to the same inventory, slot ids,
    /// stat calculation, attack tier and mode (<see cref="UixCombatOverhaulArmorCompat"/>). Only while no other mod patches that mod's tab
    /// handler; otherwise, when a member it needs is missing or after a failure, its own tab is hosted as before. False: its own tab, hosted as is.
    /// </summary>
    public bool ReplaceCombatOverhaulArmorTab { get; init; } = true;

    /// <summary>
    /// Restyle of another mod's HUD element (only while HydrateOrDiedrate, mod id <c>hydrateordiedrate</c>, is loaded and
    /// <see cref="RestyleStatbars"/> is on; without it nothing changes): its nutrition-deficit bar, a baked orange fill with ticks laid over
    /// the satiety bar, becomes the top third of the restyled satiety bar's fill area, drawn as one bar with it (one track, no divider,
    /// colour alone tells them apart; <see cref="UixSatietySplitLayout"/>; satiety keeps the bottom two thirds, its ticks run through
    /// both), filled with the same value through the style class
    /// <see cref="UixHydrateOrDiedrateDeficitStyles.ClassName"/>; HydrateOrDiedrate's own drawing of that bar is skipped while the strip is
    /// drawn. The strip is always reserved while the mod's bar is there (an empty track without a deficit) and fades with the vitals.
    /// False: the satiety bar keeps its full height and the mod draws its own bar.
    /// </summary>
    public bool RestyleHydrateOrDiedrateDeficitBar { get; init; } = true;

    /// <summary>
    /// Workaround for another mod's bug (only while Overhaul lib legacy compat, mod id <c>overhaulliblegacycompat</c>, is loaded; found in
    /// 1.2.18): its <c>CombatOverhaulSystem.Dispose</c> calls <c>new Harmony("OverhaulLib:Transpilers").UnpatchAll(null)</c>, and a null id
    /// removes every mod's Harmony patches in the process (BetterUIX's main menu and world exit screens then show vanilla until re-applied).
    /// True: that one call is scoped to its own Harmony id (<see cref="UixUnpatchAllScope"/>), so other mods' patches stay. False: the call
    /// runs as the mod wrote it.
    /// </summary>
    public bool FixOverhaulLibUnpatchAll { get; init; } = true;

    /// <summary>
    /// Vanilla fix (backport, client only; VS 1.22.7): a left-drag even split of a held stack across the crafting grid runs a full recipe
    /// scan for every slot change of the split (about 72 scans for a 9-slot sweep). True: the changes of one split step are batched and
    /// the grid matches once afterwards, like VS 1.23's <c>BeginMultiUpdate</c> / <c>EndMultiUpdate</c> (<see cref="UixCraftingMatchBatch"/>;
    /// not applied when the game has that API). Yields to the mod <c>itemsyncfixes</c> (it patches the same drag path). False: vanilla.
    /// </summary>
    public bool CoalesceCraftingGridMatching { get; init; } = true;

    /// <summary>
    /// Vanilla fix (VS 1.22.7; needs the main-menu gate): the home screen (<c>GuiScreenMainRight.ensureLOHCompacted</c>) forces a full
    /// compacting GC when the heap is over 300 MB (with the game's RAM optimisation on) each time its frame-time accumulator passes 1 s,
    /// up to 7 times, starting 5 s after the screen loads. The frame time is uncapped, so the first menu frame after leaving a world
    /// carries the whole exit freeze and collects at once, and every collection's long frame triggers the next on the following frame:
    /// the menu stutters for seconds. True: each frame adds at most <see cref="UixMainMenuGcCatchUp.MaxFrameSeconds"/> to that
    /// accumulator (<see cref="UixMainMenuGcCatchUp"/>); vanilla's memory threshold, attempt limit and 1 s period stay. False: vanilla.
    /// </summary>
    public bool CapMainMenuGcCatchUp { get; init; } = true;

    /// <summary>
    /// Cinematic mode, contextual HUD fade (<see cref="UixCinematicHudFade"/>): vanilla's status HUDs (the vitals bars of
    /// <c>HudStatbar</c>; the hotbar of <c>HudHotbar</c>) fade out after <see cref="CinematicHudIdleSeconds"/> without a relevant change
    /// and fade back in on damage / healing / hunger / oxygen changes, a hotbar slot switch or contents change, an open dialog, a free
    /// cursor or the held peek key; a hotbar wake also wakes the vitals, never the reverse; a critical vital keeps the vitals visible. The hotbar slides down as it fades and the vitals bars follow
    /// it into its place; the temporal stability gear slides with the hotbar but never fades. False: the HUD never fades.
    /// </summary>
    public bool CinematicHudFade { get; init; } = true;

    /// <summary>
    /// Seconds without a trigger before a HUD group fades out (<see cref="CinematicHudFade"/>); clamped to
    /// [<see cref="UixCinematicHudSettings.MinIdleDelaySeconds"/>, <see cref="UixCinematicHudSettings.MaxIdleDelaySeconds"/>].
    /// </summary>
    public float CinematicHudIdleSeconds { get; init; } = UixCinematicHudSettings.DefaultIdleDelaySeconds;

    /// <summary>Health fraction (0..1) below which the vitals stay visible (<see cref="CinematicHudFade"/>).</summary>
    public float CinematicHudHealthCritical { get; init; } = UixCinematicHudSettings.DefaultHealthCriticalFraction;

    /// <summary>Satiety fraction (0..1) below which the vitals stay visible (<see cref="CinematicHudFade"/>).</summary>
    public float CinematicHudSatietyCritical { get; init; } = UixCinematicHudSettings.DefaultSatietyCriticalFraction;

    /// <summary>
    /// Cinematic mode, chat fade (<see cref="UixChatFade"/>): vanilla hides the unfocused chat with a hard cut after its inactivity
    /// timeout (client setting AutoChat); this fades it out over the slow fade-out so it is gone when vanilla closes it, and fades it in
    /// quickly when it opens or a new message arrives. Focused (typing): fully visible. False: vanilla's hard cut. Independent of
    /// <see cref="CinematicHudFade"/>.
    /// </summary>
    public bool CinematicChatFade { get; init; } = true;

    /// <summary>
    /// Cinematic mode, title cards (FEAT-0078, <see cref="UixTitleCardQueue"/>): the join welcome message and the temporal storm messages
    /// (approaching, imminent, waning, the first-storm countdown on a new world, and a storm-has-begun card from the storm state) show as
    /// large title text in the upper third of the screen that fades in, holds and fades out; several queue one after another. The cards
    /// are shown in addition: every chat line, the welcome and the storm lines included, stays in the chat as the server sent it. Never
    /// takes input or focus. False: chat lines only.
    /// </summary>
    public bool CinematicTitleCards { get; init; } = true;

    /// <summary>
    /// With <see cref="CinematicTitleCards"/>: the vanilla default welcome message (lang <c>survive-and-star-trek</c>) shows as the BetterUIX
    /// welcome card (lang <c>betteruix:titlecard-welcome</c>, "Survive and then Prosper, {0}" with the player name, no subtitle); a custom
    /// server welcome is always shown as-is. False: the default welcome card shows vanilla's text. The chat line is never changed. No effect
    /// without title cards.
    /// </summary>
    public bool CinematicWelcomeText { get; init; } = true;

    /// <summary>
    /// Cinematic mode, fade-through-black transitions (FEAT-0077, <see cref="UixCinematicFade"/> driven by <see cref="UixCinematicDirector"/>):
    /// the world fades in from black once it is visible on world entry (<see cref="UixCinematicTransitionTiming.WorldEntryFadeSeconds"/>), the
    /// screen fades to black when the player dies (<see cref="UixCinematicTransitionTiming.DeathFadeSeconds"/>; the black is drawn below the
    /// death screen, which stays fully usable) and fades in from black on respawn
    /// (<see cref="UixCinematicTransitionTiming.RespawnFadeSeconds"/>). Sleeping has no BetterUIX fade: vanilla already closes the eyes
    /// (<c>ModSleeping</c>'s eye overlay). Never takes input. False: no fades.
    /// </summary>
    public bool CinematicFadeTransitions { get; init; } = true;

    /// <summary>
    /// Cinematic mode, letterbox bars (FEAT-0077, <see cref="UixLetterbox"/>): black bars ease in from the top and bottom
    /// (<see cref="UixLetterboxLayout.HeightFraction"/> of the frame height each, not GUI-scaled) while sleeping in a bed, while the death
    /// screen is up and during the welcome title card on world entry; never for storm warnings. While they are up the cinematic HUD fade hides
    /// the HUD (<see cref="UixCinematicHudFade.ForceHidden"/>; its holds still win). Never takes input. False: no bars, no forced HUD hide.
    /// </summary>
    public bool CinematicLetterbox { get; init; } = true;

    /// <summary>The cinematic HUD fade tunables from this config (sanitized).</summary>
    public UixCinematicHudSettings CinematicHudSettings() => new UixCinematicHudSettings
    {
        IdleDelaySeconds = CinematicHudIdleSeconds,
        HealthCriticalFraction = CinematicHudHealthCritical,
        SatietyCriticalFraction = CinematicHudSatietyCritical,
    }.Sanitized();

    /// <summary>
    /// Main menu (user decision 2026-12-09): vanilla's static menu background (<c>mainmenu1-7.png</c>) is replaced by an animated
    /// GIF or WebP: <see cref="MainMenuBackgroundFile"/> in <c>ModConfig/betteruix-backgrounds/</c>, else the bundled default
    /// (<see cref="UixMainMenuBackground.BundledRelativePaths"/>). No file, an unreadable file or a decode failure logs once and keeps
    /// vanilla's background. Part of <see cref="ReplaceMainMenu"/> (no effect without it). False: vanilla's background always.
    /// </summary>
    public bool AnimatedMainMenuBackground { get; init; } = true;

    /// <summary>
    /// With the animated background showing: vanilla's slow pan, zoom and mouse parallax move it (vanilla's motion applied to the
    /// animation). Default false: the animation fills the window (cover-fit, centred) and stays still. No effect on vanilla's own
    /// background.
    /// </summary>
    public bool MainMenuBackgroundMotion { get; init; }

    /// <summary>
    /// With the animated background showing: vanilla's floating 2D particles draw over it. Default false (no particles). No effect on
    /// vanilla's own background.
    /// </summary>
    public bool MainMenuBackgroundParticles { get; init; }

    /// <summary>
    /// The animated background's file name inside <c>ModConfig/betteruix-backgrounds/</c> (a bare file name, e.g.
    /// <c>"forest.webp"</c>). Empty (default): the bundled default. A configured file that is missing or cannot be decoded falls
    /// back to the bundled default (one warning naming it), then to vanilla's background. Never null; an invalid name (a path) is
    /// read as empty, with a warning.
    /// </summary>
    public string MainMenuBackgroundFile { get; init; } = "";

    /// <summary>
    /// The Alegreya Sans weight of the UI font (settings window, Interface page, BetterUIX section; applies live in game and on the main
    /// menu): body text draws in this cut, the medium role (buttons, labels) one step heavier (<see cref="UixUiFontWeights.MediumWeightOf"/>)
    /// and text drawn bold in a heavier real cut (<see cref="UixUiFontWeights.BoldWeightOf"/>); picked when Cairo selects the face
    /// (<see cref="UixUiFontWeights.Remap"/>), the theme and GuiStyle keep the family names. Default
    /// <see cref="UixUiFontWeight.Regular"/> (the look before the picker existed). Ignored while another font replaces it (a CJK / Thai /
    /// Arabic language or a font the player set, <see cref="UixLanguageFonts.Decide"/>). Stored as its name (<c>"Light"</c>); an unknown name reads as
    /// Regular, with a warning.
    /// </summary>
    public UixUiFontWeight UiFontWeight { get; init; } = UixUiFontWeights.Default;

    /// <summary>With <see cref="UiFontWeight"/>: the UI font's italic cut (text already italic stays italic). Default false.</summary>
    public bool UiFontItalic { get; init; }

    /// <summary>
    /// Japanese, Korean and Thai use a font BetterUIX ships for that language, Chinese vanilla's font for it, in game and on the main menu
    /// (<see cref="UixLanguageFonts"/>: it follows the loaded language, a font the player set wins, and vanilla's font for the language is
    /// the fallback). False: the behaviour before (the font the game started with; the main menu keeps Alegreya Sans).
    /// </summary>
    public bool LanguageFonts { get; init; } = true;

    /// <summary>
    /// Arabic text is drawn joined and from right to left, in vanilla windows, BetterUIX and other mods alike, in game and on the main menu
    /// (<see cref="Core.UixArabicText"/>). False: vanilla's separate letters from left to right.
    /// </summary>
    public bool ArabicText { get; init; } = true;

    /// <summary>
    /// Mod ids (lower case, trimmed, no duplicates) that disable the hotbar replacement while any of them is enabled.
    /// Compared by content in <see cref="Equals(UixVanillaUiConfig?)"/>.
    /// </summary>
    public IReadOnlyList<string> HotbarIncompatibleMods { get; init; } = DefaultHotbarIncompatibleMods;

    /// <summary>
    /// Yield mode per feature (<see cref="UixCompatFeatures"/> ids, case-insensitive): <see cref="UixCompatMode.Auto"/> (default for
    /// every feature not listed) applies BetterUIX but yields to vanilla + the other mod when another mod changes the same target,
    /// <see cref="UixCompatMode.Force"/> always applies, <see cref="UixCompatMode.Off"/> never applies. A mode set for a switch key also
    /// covers its sub-features (<see cref="UixCompatFeatures.ConfigKeyOf"/>). A switch set to false is always Off. Compared by content.
    /// </summary>
    public IReadOnlyDictionary<string, UixCompatMode> CompatModes { get; init; } = EmptyModes;

    /// <summary>
    /// Harmony ids (trimmed, case-insensitive, no duplicates) whose patches never make a feature yield (e.g. a mod known to coexist).
    /// Compared by content.
    /// </summary>
    public IReadOnlyList<string> CompatIgnoreOwners { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Per feature (<see cref="UixCompatFeatures"/> ids): mod ids that make the feature yield while any of them is enabled (in Auto
    /// mode; Force ignores them). Default <see cref="UixCompatFeatures.DefaultIncompatibleMods"/>. The hotbar's list is
    /// <see cref="HotbarIncompatibleMods"/> (an entry here for <c>ReplaceHotbar</c> is added to it). Compared by content.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> IncompatibleMods { get; init; } = UixCompatFeatures.DefaultIncompatibleMods;

    private static readonly IReadOnlyDictionary<string, UixCompatMode> EmptyModes =
        new System.Collections.ObjectModel.ReadOnlyDictionary<string, UixCompatMode>(
            new Dictionary<string, UixCompatMode>(StringComparer.OrdinalIgnoreCase));

    public static UixVanillaUiConfig Default { get; } = new();

    /// <summary>
    /// The effective mode of <paramref name="feature"/>: <see cref="UixCompatMode.Off"/> when <paramref name="enabled"/> (its switch) is
    /// false, else its <see cref="CompatModes"/> entry, else the entry of its switch key, else <see cref="UixCompatMode.Auto"/>.
    /// </summary>
    public UixCompatMode CompatModeOf(string feature, bool enabled)
    {
        if (!enabled)
        {
            return UixCompatMode.Off;
        }
        IReadOnlyDictionary<string, UixCompatMode> modes = CompatModes ?? EmptyModes;
        if (FindMode(modes, feature) is { } own)
        {
            return own;
        }
        if (UixCompatFeatures.ConfigKeyOf(feature) is { } key && !string.Equals(key, feature, StringComparison.OrdinalIgnoreCase)
            && FindMode(modes, key) is { } inherited)
        {
            return inherited;
        }
        return UixCompatMode.Auto;
    }

    /// <summary>The incompatible mod ids of <paramref name="feature"/> (for the hotbar: <see cref="HotbarIncompatibleMods"/> first).</summary>
    public IReadOnlyList<string> IncompatibleModsOf(string feature)
    {
        var ids = new List<string>();
        if (string.Equals(feature, UixCompatFeatures.ReplaceHotbar, StringComparison.OrdinalIgnoreCase) && HotbarIncompatibleMods is not null)
        {
            ids.AddRange(HotbarIncompatibleMods);
        }
        if (IncompatibleMods is not null)
        {
            foreach (KeyValuePair<string, IReadOnlyList<string>> pair in IncompatibleMods)
            {
                if (string.Equals(pair.Key, feature, StringComparison.OrdinalIgnoreCase) && pair.Value is not null)
                {
                    foreach (string id in pair.Value)
                    {
                        if (!ids.Contains(id, StringComparer.OrdinalIgnoreCase))
                        {
                            ids.Add(id);
                        }
                    }
                }
            }
        }
        return ids;
    }

    private static UixCompatMode? FindMode(IReadOnlyDictionary<string, UixCompatMode> modes, string key)
    {
        foreach (KeyValuePair<string, UixCompatMode> pair in modes)
        {
            if (string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Value;
            }
        }
        return null;
    }

    public bool Equals(UixVanillaUiConfig? other)
    {
        if (other is null)
        {
            return false;
        }
        if (ReferenceEquals(this, other))
        {
            return true;
        }
        return ReplaceContainerDialog == other.ReplaceContainerDialog
            && ReplaceHotbar == other.ReplaceHotbar
            && ReplaceWaypointDialogs == other.ReplaceWaypointDialogs
            && ReplaceWorldMapFrame == other.ReplaceWorldMapFrame
            && ReplaceTitleBarMovableMenu == other.ReplaceTitleBarMovableMenu
            && ReplaceMachineDialogs == other.ReplaceMachineDialogs
            && ReplaceSelectorDialogs == other.ReplaceSelectorDialogs
            && ReplaceInventoryDialog == other.ReplaceInventoryDialog
            && ReplaceCharacterDialog == other.ReplaceCharacterDialog
            && ReplaceDeathScreen == other.ReplaceDeathScreen
            && ReplaceCharacterStatsPanel == other.ReplaceCharacterStatsPanel
            && ReplaceSettingsWindow == other.ReplaceSettingsWindow
            && ReplaceTextInputDialogs == other.ReplaceTextInputDialogs
            && ReplaceBookDialogs == other.ReplaceBookDialogs
            && ReplaceJournalDialog == other.ReplaceJournalDialog
            && ReplaceConfirmDialog == other.ReplaceConfirmDialog
            && ReplaceHandbookDialog == other.ReplaceHandbookDialog
            && ReplaceCharacterCreation == other.ReplaceCharacterCreation
            && ReplaceNpcDialogue == other.ReplaceNpcDialogue
            && ReplaceSystemDialogs == other.ReplaceSystemDialogs
            && ReplaceTraderDialogs == other.ReplaceTraderDialogs
            && ReplaceChatDialog == other.ReplaceChatDialog
            && ReplaceCreativeInventory == other.ReplaceCreativeInventory
            && ReplaceCreativeToolDialogs == other.ReplaceCreativeToolDialogs
            && RouteEscapeToPopups == other.RouteEscapeToPopups
            && ReplaceJsonDialogs == other.ReplaceJsonDialogs
            && ShowNutritionBar == other.ShowNutritionBar
            && MergeEnvironmentPanel == other.MergeEnvironmentPanel
            && ReplaceMainMenu == other.ReplaceMainMenu
            && ReplaceMainMenuWorlds == other.ReplaceMainMenuWorlds
            && ReplaceMainMenuWorldEdit == other.ReplaceMainMenuWorldEdit
            && ReplaceMainMenuSettings == other.ReplaceMainMenuSettings
            && CustomizePlaystyleAsDialog == other.CustomizePlaystyleAsDialog
            && ShowMovieCredits == other.ShowMovieCredits
            && QuickReturnHome == other.QuickReturnHome
            && ShowHomeLayerBehindScreens == other.ShowHomeLayerBehindScreens
            && ReplaceMainMenuConfirm == other.ReplaceMainMenuConfirm
            && ReplaceMainMenuMessage == other.ReplaceMainMenuMessage
            && ReplaceMainMenuModDownloads == other.ReplaceMainMenuModDownloads
            && ReplaceMainMenuLoginUpdate == other.ReplaceMainMenuLoginUpdate
            && ReplaceMainMenuServerDashboard == other.ReplaceMainMenuServerDashboard
            && RestyleMainMenuDevLog == other.RestyleMainMenuDevLog
            && SkinEvenBetterHandbook == other.SkinEvenBetterHandbook
            && RestyleBetterModsIconButtons == other.RestyleBetterModsIconButtons
            && RestyleBetterModsLicense == other.RestyleBetterModsLicense
            && RestyleBetterModsInstallQueue == other.RestyleBetterModsInstallQueue
            && RestyleBetterModsLog == other.RestyleBetterModsLog
            && RestyleBetterModsProgress == other.RestyleBetterModsProgress
            && RestyleBetterModsToasts == other.RestyleBetterModsToasts
            && RestyleBetterModsLicenseDialog == other.RestyleBetterModsLicenseDialog
            && RestyleBetterModsOpenPageDialog == other.RestyleBetterModsOpenPageDialog
            && RestyleBetterModsPerformanceDialog == other.RestyleBetterModsPerformanceDialog
            && RestyleBetterModsProfilesDialog == other.RestyleBetterModsProfilesDialog
            && RestyleBetterModsBrowserDialog == other.RestyleBetterModsBrowserDialog
            && RestyleBetterModsConfigDialog == other.RestyleBetterModsConfigDialog
            && RestyleBetterModsScreen == other.RestyleBetterModsScreen
            && RestyleLoadingScreens == other.RestyleLoadingScreens
            && RestylePauseMenu == other.RestylePauseMenu
            && RestyleScrollbars == other.RestyleScrollbars
            && RestyleSlotTints == other.RestyleSlotTints
            && RestyleInsets == other.RestyleInsets
            && RestyleSwitches == other.RestyleSwitches
            && RestyleDialogBackgrounds == other.RestyleDialogBackgrounds
            && RestyleGameOverlays == other.RestyleGameOverlays
            && RestyleStatbars == other.RestyleStatbars
            && RestyleItemTooltips == other.RestyleItemTooltips
            && RestyleKeyHints == other.RestyleKeyHints
            && HideVanillaFocusOverlay == other.HideVanillaFocusOverlay
            && RestyleBlockInfoHud == other.RestyleBlockInfoHud
            && RestyleTutorialHud == other.RestyleTutorialHud
            && RestyleBossBarLabel == other.RestyleBossBarLabel
            && RestyleDevToolDialogs == other.RestyleDevToolDialogs
            && RestyleTextButtons == other.RestyleTextButtons
            && RestyleSliders == other.RestyleSliders
            && RestyleDropDowns == other.RestyleDropDowns
            && RestyleToggleButtons == other.RestyleToggleButtons
            && RestyleTextInputs == other.RestyleTextInputs
            && RestyleSlotGrids == other.RestyleSlotGrids
            && ReplaceIngameError == other.ReplaceIngameError
            && ReplaceIngameDiscovery == other.ReplaceIngameDiscovery
            && MoveBlockInfoHud == other.MoveBlockInfoHud
            && MoveToolModeIcon == other.MoveToolModeIcon
            && MoveHeldItemName == other.MoveHeldItemName
            && AllowModToasts == other.AllowModToasts
            && FixGourmandSummaryAlignment == other.FixGourmandSummaryAlignment
            && BridgeHydrateOrDiedrateStats == other.BridgeHydrateOrDiedrateStats
            && SettingsModTabsPage == other.SettingsModTabsPage
            && SettingsNativeModTabs == other.SettingsNativeModTabs
            && HostForeignCharacterTab == other.HostForeignCharacterTab
            && ReplaceMixingBowlDialog == other.ReplaceMixingBowlDialog
            && ReplaceCombatOverhaulCharacterTab == other.ReplaceCombatOverhaulCharacterTab
            && ReplaceCombatOverhaulArmorTab == other.ReplaceCombatOverhaulArmorTab
            && RestyleHydrateOrDiedrateDeficitBar == other.RestyleHydrateOrDiedrateDeficitBar
            && FixOverhaulLibUnpatchAll == other.FixOverhaulLibUnpatchAll
            && CoalesceCraftingGridMatching == other.CoalesceCraftingGridMatching
            && CapMainMenuGcCatchUp == other.CapMainMenuGcCatchUp
            && ChatCopy == other.ChatCopy
            && ChatCopyHistoryMax == other.ChatCopyHistoryMax
            && CinematicHudFade == other.CinematicHudFade
            && CinematicHudIdleSeconds.Equals(other.CinematicHudIdleSeconds)
            && CinematicHudHealthCritical.Equals(other.CinematicHudHealthCritical)
            && CinematicHudSatietyCritical.Equals(other.CinematicHudSatietyCritical)
            && CinematicChatFade == other.CinematicChatFade
            && CinematicTitleCards == other.CinematicTitleCards
            && CinematicWelcomeText == other.CinematicWelcomeText
            && CinematicFadeTransitions == other.CinematicFadeTransitions
            && CinematicLetterbox == other.CinematicLetterbox
            && AnimatedMainMenuBackground == other.AnimatedMainMenuBackground
            && MainMenuBackgroundMotion == other.MainMenuBackgroundMotion
            && MainMenuBackgroundParticles == other.MainMenuBackgroundParticles
            && string.Equals(MainMenuBackgroundFile, other.MainMenuBackgroundFile, StringComparison.Ordinal)
            && UiFontWeight == other.UiFontWeight
            && UiFontItalic == other.UiFontItalic
            && LanguageFonts == other.LanguageFonts
            && ArabicText == other.ArabicText
            && SameList(HotbarIncompatibleMods, other.HotbarIncompatibleMods)
            && SameModes(CompatModes, other.CompatModes)
            && SameList(CompatIgnoreOwners, other.CompatIgnoreOwners)
            && SameModMap(IncompatibleMods, other.IncompatibleMods);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ReplaceContainerDialog);
        hash.Add(ReplaceHotbar);
        hash.Add(ReplaceWaypointDialogs);
        hash.Add(ReplaceWorldMapFrame);
        hash.Add(ReplaceTitleBarMovableMenu);
        hash.Add(ReplaceMachineDialogs);
        hash.Add(ReplaceSelectorDialogs);
        hash.Add(ReplaceInventoryDialog);
        hash.Add(ReplaceCharacterDialog);
        hash.Add(ReplaceDeathScreen);
        hash.Add(ReplaceCharacterStatsPanel);
        hash.Add(ReplaceSettingsWindow);
        hash.Add(ReplaceTextInputDialogs);
        hash.Add(ReplaceBookDialogs);
        hash.Add(ReplaceJournalDialog);
        hash.Add(ReplaceConfirmDialog);
        hash.Add(ReplaceHandbookDialog);
        hash.Add(ReplaceCharacterCreation);
        hash.Add(ReplaceNpcDialogue);
        hash.Add(ReplaceSystemDialogs);
        hash.Add(ReplaceTraderDialogs);
        hash.Add(ReplaceChatDialog);
        hash.Add(ReplaceCreativeInventory);
        hash.Add(ReplaceCreativeToolDialogs);
        hash.Add(RouteEscapeToPopups);
        hash.Add(ReplaceJsonDialogs);
        hash.Add(ShowNutritionBar);
        hash.Add(MergeEnvironmentPanel);
        hash.Add(ReplaceMainMenu);
        hash.Add(ReplaceMainMenuWorlds);
        hash.Add(ReplaceMainMenuWorldEdit);
        hash.Add(ReplaceMainMenuSettings);
        hash.Add(CustomizePlaystyleAsDialog);
        hash.Add(ShowMovieCredits);
        hash.Add(QuickReturnHome);
        hash.Add(ShowHomeLayerBehindScreens);
        hash.Add(ReplaceMainMenuConfirm);
        hash.Add(ReplaceMainMenuMessage);
        hash.Add(ReplaceMainMenuModDownloads);
        hash.Add(ReplaceMainMenuLoginUpdate);
        hash.Add(ReplaceMainMenuServerDashboard);
        hash.Add(RestyleMainMenuDevLog);
        hash.Add(SkinEvenBetterHandbook);
        hash.Add(RestyleBetterModsIconButtons);
        hash.Add(RestyleBetterModsLicense);
        hash.Add(RestyleBetterModsInstallQueue);
        hash.Add(RestyleBetterModsLog);
        hash.Add(RestyleBetterModsProgress);
        hash.Add(RestyleBetterModsToasts);
        hash.Add(RestyleBetterModsLicenseDialog);
        hash.Add(RestyleBetterModsOpenPageDialog);
        hash.Add(RestyleBetterModsPerformanceDialog);
        hash.Add(RestyleBetterModsProfilesDialog);
        hash.Add(RestyleBetterModsBrowserDialog);
        hash.Add(RestyleBetterModsConfigDialog);
        hash.Add(RestyleBetterModsScreen);
        hash.Add(RestyleLoadingScreens);
        hash.Add(RestylePauseMenu);
        hash.Add(RestyleScrollbars);
        hash.Add(RestyleSlotTints);
        hash.Add(RestyleInsets);
        hash.Add(RestyleSwitches);
        hash.Add(RestyleDialogBackgrounds);
        hash.Add(RestyleGameOverlays);
        hash.Add(RestyleStatbars);
        hash.Add(RestyleItemTooltips);
        hash.Add(RestyleKeyHints);
        hash.Add(HideVanillaFocusOverlay);
        hash.Add(RestyleBlockInfoHud);
        hash.Add(RestyleTutorialHud);
        hash.Add(RestyleBossBarLabel);
        hash.Add(RestyleDevToolDialogs);
        hash.Add(RestyleTextButtons);
        hash.Add(RestyleSliders);
        hash.Add(RestyleDropDowns);
        hash.Add(RestyleToggleButtons);
        hash.Add(RestyleTextInputs);
        hash.Add(RestyleSlotGrids);
        hash.Add(ReplaceIngameError);
        hash.Add(ReplaceIngameDiscovery);
        hash.Add(MoveBlockInfoHud);
        hash.Add(MoveToolModeIcon);
        hash.Add(MoveHeldItemName);
        hash.Add(AllowModToasts);
        hash.Add(FixGourmandSummaryAlignment);
        hash.Add(BridgeHydrateOrDiedrateStats);
        hash.Add(SettingsModTabsPage);
        hash.Add(SettingsNativeModTabs);
        hash.Add(HostForeignCharacterTab);
        hash.Add(ReplaceMixingBowlDialog);
        hash.Add(ReplaceCombatOverhaulCharacterTab);
        hash.Add(ReplaceCombatOverhaulArmorTab);
        hash.Add(RestyleHydrateOrDiedrateDeficitBar);
        hash.Add(FixOverhaulLibUnpatchAll);
        hash.Add(CoalesceCraftingGridMatching);
        hash.Add(CapMainMenuGcCatchUp);
        hash.Add(ChatCopy);
        hash.Add(ChatCopyHistoryMax);
        hash.Add(CinematicHudFade);
        hash.Add(CinematicHudIdleSeconds);
        hash.Add(CinematicHudHealthCritical);
        hash.Add(CinematicHudSatietyCritical);
        hash.Add(CinematicChatFade);
        hash.Add(CinematicTitleCards);
        hash.Add(CinematicWelcomeText);
        hash.Add(CinematicFadeTransitions);
        hash.Add(CinematicLetterbox);
        hash.Add(AnimatedMainMenuBackground);
        hash.Add(MainMenuBackgroundMotion);
        hash.Add(MainMenuBackgroundParticles);
        hash.Add(MainMenuBackgroundFile, StringComparer.Ordinal);
        hash.Add(UiFontWeight);
        hash.Add(UiFontItalic);
        hash.Add(LanguageFonts);
        hash.Add(ArabicText);
        if (HotbarIncompatibleMods is not null)
        {
            foreach (string id in HotbarIncompatibleMods)
            {
                hash.Add(id, StringComparer.Ordinal);
            }
        }
        hash.Add(CompatModes?.Count ?? 0);
        hash.Add(CompatIgnoreOwners?.Count ?? 0);
        hash.Add(IncompatibleMods?.Count ?? 0);
        return hash.ToHashCode();
    }

    private static bool SameModes(IReadOnlyDictionary<string, UixCompatMode>? a, IReadOnlyDictionary<string, UixCompatMode>? b)
    {
        if (ReferenceEquals(a, b))
        {
            return true;
        }
        if (a is null || b is null || a.Count != b.Count)
        {
            return false;
        }
        foreach (KeyValuePair<string, UixCompatMode> pair in a)
        {
            if (FindMode(b, pair.Key) != pair.Value)
            {
                return false;
            }
        }
        return true;
    }

    private static bool SameModMap(IReadOnlyDictionary<string, IReadOnlyList<string>>? a, IReadOnlyDictionary<string, IReadOnlyList<string>>? b)
    {
        if (ReferenceEquals(a, b))
        {
            return true;
        }
        if (a is null || b is null || a.Count != b.Count)
        {
            return false;
        }
        foreach (KeyValuePair<string, IReadOnlyList<string>> pair in a)
        {
            IReadOnlyList<string>? other = null;
            foreach (KeyValuePair<string, IReadOnlyList<string>> candidate in b)
            {
                if (string.Equals(candidate.Key, pair.Key, StringComparison.OrdinalIgnoreCase))
                {
                    other = candidate.Value;
                    break;
                }
            }
            if (other is null || !SameList(pair.Value, other))
            {
                return false;
            }
        }
        return true;
    }

    private static bool SameList(IReadOnlyList<string>? a, IReadOnlyList<string>? b)
    {
        if (ReferenceEquals(a, b))
        {
            return true;
        }
        if (a is null || b is null || a.Count != b.Count)
        {
            return false;
        }
        for (int i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i], b[i], StringComparison.Ordinal))
            {
                return false;
            }
        }
        return true;
    }
}

/// <summary>The outcome of reading the vanilla-replacement config.</summary>
/// <param name="Config">The sanitised settings (defaults for anything missing or invalid).</param>
/// <param name="NeedsRewrite">
/// True when the file parsed but lacks known switch keys (e.g. written by an older version): the host may rewrite it
/// with <see cref="UixVanillaUiConfigJson.Serialize"/> so every switch is visible. False for a malformed file (left
/// for the user to fix) and for a complete one. The optional <see cref="UixVanillaUiConfigJson.HotbarIncompatibleModsKey"/>
/// does not count as missing.
/// </param>
/// <param name="Warnings">
/// Non-fatal problems: malformed JSON, invalid non-switch values, quoted "true" / "false" switches, unknown or duplicate keys.
/// Invalid switch values are in <see cref="Errors"/> instead.
/// </param>
public sealed record UixVanillaUiConfigResult(UixVanillaUiConfig Config, bool NeedsRewrite, IReadOnlyList<string> Warnings)
{
    /// <summary>
    /// Errors: a switch key holding anything but true / false (<see cref="UixCompatHints.SwitchValueError"/>). The key still falls
    /// back to its default (parsing never fails); the host logs these at error level. Empty when there are none.
    /// </summary>
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    /// <summary>
    /// True when the file parsed but lacks some <see cref="UixVanillaUiConfigJson.RestyleKeys"/> (written before the global
    /// restyle existed). Kept apart from <see cref="NeedsRewrite"/> (which covers the replacement switches only); the host
    /// rewrites the file when either is set so every switch becomes visible.
    /// </summary>
    public bool MissingRestyleKeys { get; init; }

    /// <summary>
    /// True when the file parsed but lacks some <see cref="UixVanillaUiConfigJson.HudKeys"/> (written before the HUD replacements
    /// existed). Independent of the other flags; the host rewrites the file when any flag is set.
    /// </summary>
    public bool MissingHudKeys { get; init; }

    /// <summary>
    /// True when the file parsed but lacks some <see cref="UixVanillaUiConfigJson.ModApiKeys"/> (written before the modder API
    /// existed). Independent of the other flags; the host rewrites the file when any flag is set.
    /// </summary>
    public bool MissingModApiKeys { get; init; }

    /// <summary>
    /// True when the file parsed but lacks some <see cref="UixVanillaUiConfigJson.ModWorkaroundKeys"/> (written before that workaround
    /// existed). Independent of the other flags; the host rewrites the file when any flag is set.
    /// </summary>
    public bool MissingModWorkaroundKeys { get; init; }

    /// <summary>
    /// True when the file parsed but lacks some <see cref="UixVanillaUiConfigJson.MainMenuBackgroundKeys"/> or
    /// <see cref="UixVanillaUiConfigJson.MainMenuBackgroundFileKey"/> (written before the animated main menu background existed).
    /// Independent of the other flags; the host rewrites the file when any flag is set.
    /// </summary>
    public bool MissingMainMenuBackgroundKeys { get; init; }

    /// <summary>
    /// True when the file parsed but lacks some <see cref="UixVanillaUiConfigJson.CompatKeys"/> (written before yield mode existed).
    /// Independent of the other flags; the host rewrites the file when any flag is set.
    /// </summary>
    public bool MissingCompatKeys { get; init; }

    /// <summary>
    /// True when the file parsed but lacks some <see cref="UixVanillaUiConfigJson.FontKeys"/> (written before the UI font weight picker
    /// or the language fonts existed). Independent of the other flags; the host rewrites the file when any flag is set.
    /// </summary>
    public bool MissingFontKeys { get; init; }

    /// <summary>
    /// True when the file parsed but lacks some <see cref="UixVanillaUiConfigJson.CinematicKeys"/> (written before the cinematic HUD fade
    /// existed). Independent of the other flags; the host rewrites the file when any flag is set.
    /// </summary>
    public bool MissingCinematicKeys { get; init; }

    /// <summary>
    /// True when the file parsed but lacks some <see cref="UixVanillaUiConfigJson.VanillaFixKeys"/> (written before that fix existed).
    /// Independent of the other flags; the host rewrites the file when any flag is set.
    /// </summary>
    public bool MissingVanillaFixKeys { get; init; }

    /// <summary>
    /// True when the file parsed but lacks some <see cref="UixVanillaUiConfigJson.ChatKeys"/> (written before chat copy existed).
    /// Independent of the other flags; the host rewrites the file when any flag is set.
    /// </summary>
    public bool MissingChatKeys { get; init; }

    /// <summary>
    /// True when the file holds a <see cref="UixVanillaUiConfigJson.RetiredKeys"/> key (a setting a newer version dropped). It is ignored
    /// without a warning; the host rewrites the file, which drops it.
    /// </summary>
    public bool HasRetiredKeys { get; init; }
}

/// <summary>
/// Reads and writes <see cref="UixVanillaUiConfig"/>. Lenient: comments and trailing commas are allowed, key names
/// are matched case-insensitively (a key given more than once keeps its first value, with a warning),
/// <c>"true"</c> / <c>"false"</c> strings are accepted (with a warning), any other value on a switch key keeps its default (with an
/// error, <see cref="UixVanillaUiConfigResult.Errors"/>) and any other invalid value keeps that setting's default (with a warning).
/// It never throws for bad input.
/// </summary>
public static class UixVanillaUiConfigJson
{
    public const string ReplaceContainerDialogKey = nameof(UixVanillaUiConfig.ReplaceContainerDialog);
    public const string ReplaceHotbarKey = nameof(UixVanillaUiConfig.ReplaceHotbar);
    public const string ReplaceWaypointDialogsKey = nameof(UixVanillaUiConfig.ReplaceWaypointDialogs);
    public const string ReplaceWorldMapFrameKey = nameof(UixVanillaUiConfig.ReplaceWorldMapFrame);
    public const string ReplaceTitleBarMovableMenuKey = nameof(UixVanillaUiConfig.ReplaceTitleBarMovableMenu);
    public const string ReplaceMachineDialogsKey = nameof(UixVanillaUiConfig.ReplaceMachineDialogs);
    public const string ReplaceSelectorDialogsKey = nameof(UixVanillaUiConfig.ReplaceSelectorDialogs);
    public const string ReplaceInventoryDialogKey = nameof(UixVanillaUiConfig.ReplaceInventoryDialog);
    public const string ReplaceCharacterDialogKey = nameof(UixVanillaUiConfig.ReplaceCharacterDialog);
    public const string ReplaceDeathScreenKey = nameof(UixVanillaUiConfig.ReplaceDeathScreen);
    public const string ReplaceCharacterStatsPanelKey = nameof(UixVanillaUiConfig.ReplaceCharacterStatsPanel);
    public const string ReplaceSettingsWindowKey = nameof(UixVanillaUiConfig.ReplaceSettingsWindow);
    public const string ReplaceTextInputDialogsKey = nameof(UixVanillaUiConfig.ReplaceTextInputDialogs);
    public const string ReplaceBookDialogsKey = nameof(UixVanillaUiConfig.ReplaceBookDialogs);
    public const string ReplaceJournalDialogKey = nameof(UixVanillaUiConfig.ReplaceJournalDialog);
    public const string ReplaceConfirmDialogKey = nameof(UixVanillaUiConfig.ReplaceConfirmDialog);
    public const string ReplaceHandbookDialogKey = nameof(UixVanillaUiConfig.ReplaceHandbookDialog);
    public const string ReplaceCharacterCreationKey = nameof(UixVanillaUiConfig.ReplaceCharacterCreation);
    public const string ReplaceNpcDialogueKey = nameof(UixVanillaUiConfig.ReplaceNpcDialogue);
    public const string ReplaceSystemDialogsKey = nameof(UixVanillaUiConfig.ReplaceSystemDialogs);
    public const string ReplaceTraderDialogsKey = nameof(UixVanillaUiConfig.ReplaceTraderDialogs);
    public const string ReplaceChatDialogKey = nameof(UixVanillaUiConfig.ReplaceChatDialog);
    public const string ReplaceCreativeInventoryKey = nameof(UixVanillaUiConfig.ReplaceCreativeInventory);
    public const string ReplaceCreativeToolDialogsKey = nameof(UixVanillaUiConfig.ReplaceCreativeToolDialogs);
    public const string RouteEscapeToPopupsKey = nameof(UixVanillaUiConfig.RouteEscapeToPopups);
    public const string ReplaceJsonDialogsKey = nameof(UixVanillaUiConfig.ReplaceJsonDialogs);
    public const string ShowNutritionBarKey = nameof(UixVanillaUiConfig.ShowNutritionBar);
    public const string MergeEnvironmentPanelKey = nameof(UixVanillaUiConfig.MergeEnvironmentPanel);
    public const string ReplaceMainMenuKey = nameof(UixVanillaUiConfig.ReplaceMainMenu);
    public const string ReplaceMainMenuWorldsKey = nameof(UixVanillaUiConfig.ReplaceMainMenuWorlds);
    public const string ReplaceMainMenuSettingsKey = nameof(UixVanillaUiConfig.ReplaceMainMenuSettings);
    public const string RestyleBetterModsScreenKey = nameof(UixVanillaUiConfig.RestyleBetterModsScreen);
    public const string RestyleLoadingScreensKey = nameof(UixVanillaUiConfig.RestyleLoadingScreens);
    public const string RestylePauseMenuKey = nameof(UixVanillaUiConfig.RestylePauseMenu);
    public const string CustomizePlaystyleAsDialogKey = nameof(UixVanillaUiConfig.CustomizePlaystyleAsDialog);
    public const string ShowMovieCreditsKey = nameof(UixVanillaUiConfig.ShowMovieCredits);
    public const string ReplaceMainMenuWorldEditKey = nameof(UixVanillaUiConfig.ReplaceMainMenuWorldEdit);
    public const string QuickReturnHomeKey = nameof(UixVanillaUiConfig.QuickReturnHome);
    public const string ShowHomeLayerBehindScreensKey = nameof(UixVanillaUiConfig.ShowHomeLayerBehindScreens);
    public const string ReplaceMainMenuConfirmKey = nameof(UixVanillaUiConfig.ReplaceMainMenuConfirm);
    public const string ReplaceMainMenuMessageKey = nameof(UixVanillaUiConfig.ReplaceMainMenuMessage);
    public const string ReplaceMainMenuModDownloadsKey = nameof(UixVanillaUiConfig.ReplaceMainMenuModDownloads);
    public const string ReplaceMainMenuLoginUpdateKey = nameof(UixVanillaUiConfig.ReplaceMainMenuLoginUpdate);
    public const string ReplaceMainMenuServerDashboardKey = nameof(UixVanillaUiConfig.ReplaceMainMenuServerDashboard);
    public const string RestyleMainMenuDevLogKey = nameof(UixVanillaUiConfig.RestyleMainMenuDevLog);
    public const string SkinEvenBetterHandbookKey = nameof(UixVanillaUiConfig.SkinEvenBetterHandbook);
    public const string RestyleBetterModsIconButtonsKey = nameof(UixVanillaUiConfig.RestyleBetterModsIconButtons);
    public const string RestyleBetterModsLicenseKey = nameof(UixVanillaUiConfig.RestyleBetterModsLicense);
    public const string RestyleBetterModsInstallQueueKey = nameof(UixVanillaUiConfig.RestyleBetterModsInstallQueue);
    public const string RestyleBetterModsLogKey = nameof(UixVanillaUiConfig.RestyleBetterModsLog);
    public const string RestyleBetterModsProgressKey = nameof(UixVanillaUiConfig.RestyleBetterModsProgress);
    public const string RestyleBetterModsToastsKey = nameof(UixVanillaUiConfig.RestyleBetterModsToasts);
    public const string RestyleBetterModsLicenseDialogKey = nameof(UixVanillaUiConfig.RestyleBetterModsLicenseDialog);
    public const string RestyleBetterModsOpenPageDialogKey = nameof(UixVanillaUiConfig.RestyleBetterModsOpenPageDialog);
    public const string RestyleBetterModsPerformanceDialogKey = nameof(UixVanillaUiConfig.RestyleBetterModsPerformanceDialog);
    public const string RestyleBetterModsProfilesDialogKey = nameof(UixVanillaUiConfig.RestyleBetterModsProfilesDialog);
    public const string RestyleBetterModsBrowserDialogKey = nameof(UixVanillaUiConfig.RestyleBetterModsBrowserDialog);
    public const string RestyleBetterModsConfigDialogKey = nameof(UixVanillaUiConfig.RestyleBetterModsConfigDialog);
    public const string RestyleScrollbarsKey = nameof(UixVanillaUiConfig.RestyleScrollbars);
    public const string RestyleSlotTintsKey = nameof(UixVanillaUiConfig.RestyleSlotTints);
    public const string RestyleInsetsKey = nameof(UixVanillaUiConfig.RestyleInsets);
    public const string RestyleSwitchesKey = nameof(UixVanillaUiConfig.RestyleSwitches);
    public const string RestyleDialogBackgroundsKey = nameof(UixVanillaUiConfig.RestyleDialogBackgrounds);
    public const string RestyleGameOverlaysKey = nameof(UixVanillaUiConfig.RestyleGameOverlays);
    public const string RestyleStatbarsKey = nameof(UixVanillaUiConfig.RestyleStatbars);
    public const string RestyleItemTooltipsKey = nameof(UixVanillaUiConfig.RestyleItemTooltips);
    public const string RestyleKeyHintsKey = nameof(UixVanillaUiConfig.RestyleKeyHints);
    public const string HideVanillaFocusOverlayKey = nameof(UixVanillaUiConfig.HideVanillaFocusOverlay);
    public const string RestyleBlockInfoHudKey = nameof(UixVanillaUiConfig.RestyleBlockInfoHud);
    public const string RestyleTutorialHudKey = nameof(UixVanillaUiConfig.RestyleTutorialHud);
    public const string RestyleBossBarLabelKey = nameof(UixVanillaUiConfig.RestyleBossBarLabel);
    public const string RestyleDevToolDialogsKey = nameof(UixVanillaUiConfig.RestyleDevToolDialogs);
    public const string RestyleTextButtonsKey = nameof(UixVanillaUiConfig.RestyleTextButtons);
    public const string RestyleSlidersKey = nameof(UixVanillaUiConfig.RestyleSliders);
    public const string RestyleDropDownsKey = nameof(UixVanillaUiConfig.RestyleDropDowns);
    public const string RestyleToggleButtonsKey = nameof(UixVanillaUiConfig.RestyleToggleButtons);
    public const string RestyleTextInputsKey = nameof(UixVanillaUiConfig.RestyleTextInputs);
    public const string RestyleSlotGridsKey = nameof(UixVanillaUiConfig.RestyleSlotGrids);
    public const string ReplaceIngameErrorKey = nameof(UixVanillaUiConfig.ReplaceIngameError);
    public const string ReplaceIngameDiscoveryKey = nameof(UixVanillaUiConfig.ReplaceIngameDiscovery);
    public const string MoveBlockInfoHudKey = nameof(UixVanillaUiConfig.MoveBlockInfoHud);
    public const string MoveToolModeIconKey = nameof(UixVanillaUiConfig.MoveToolModeIcon);
    public const string MoveHeldItemNameKey = nameof(UixVanillaUiConfig.MoveHeldItemName);
    public const string AllowModToastsKey = nameof(UixVanillaUiConfig.AllowModToasts);
    public const string FixGourmandSummaryAlignmentKey = nameof(UixVanillaUiConfig.FixGourmandSummaryAlignment);
    public const string BridgeHydrateOrDiedrateStatsKey = nameof(UixVanillaUiConfig.BridgeHydrateOrDiedrateStats);
    public const string SettingsModTabsPageKey = nameof(UixVanillaUiConfig.SettingsModTabsPage);
    public const string SettingsNativeModTabsKey = nameof(UixVanillaUiConfig.SettingsNativeModTabs);
    public const string HostForeignCharacterTabKey = nameof(UixVanillaUiConfig.HostForeignCharacterTab);
    public const string ReplaceMixingBowlDialogKey = nameof(UixVanillaUiConfig.ReplaceMixingBowlDialog);
    public const string ReplaceCombatOverhaulCharacterTabKey = nameof(UixVanillaUiConfig.ReplaceCombatOverhaulCharacterTab);
    public const string ReplaceCombatOverhaulArmorTabKey = nameof(UixVanillaUiConfig.ReplaceCombatOverhaulArmorTab);
    public const string RestyleHydrateOrDiedrateDeficitBarKey = nameof(UixVanillaUiConfig.RestyleHydrateOrDiedrateDeficitBar);
    public const string FixOverhaulLibUnpatchAllKey = nameof(UixVanillaUiConfig.FixOverhaulLibUnpatchAll);
    public const string CoalesceCraftingGridMatchingKey = nameof(UixVanillaUiConfig.CoalesceCraftingGridMatching);
    public const string CapMainMenuGcCatchUpKey = nameof(UixVanillaUiConfig.CapMainMenuGcCatchUp);
    public const string ChatCopyKey = nameof(UixVanillaUiConfig.ChatCopy);

    /// <summary>A whole number (not a switch), see <see cref="ChatKeys"/>.</summary>
    public const string ChatCopyHistoryMaxKey = nameof(UixVanillaUiConfig.ChatCopyHistoryMax);
    public const string CinematicHudFadeKey = nameof(UixVanillaUiConfig.CinematicHudFade);
    public const string CinematicHudIdleSecondsKey = nameof(UixVanillaUiConfig.CinematicHudIdleSeconds);
    public const string CinematicHudHealthCriticalKey = nameof(UixVanillaUiConfig.CinematicHudHealthCritical);
    public const string CinematicHudSatietyCriticalKey = nameof(UixVanillaUiConfig.CinematicHudSatietyCritical);
    public const string CinematicChatFadeKey = nameof(UixVanillaUiConfig.CinematicChatFade);
    public const string CinematicTitleCardsKey = nameof(UixVanillaUiConfig.CinematicTitleCards);
    public const string CinematicWelcomeTextKey = nameof(UixVanillaUiConfig.CinematicWelcomeText);
    public const string CinematicFadeTransitionsKey = nameof(UixVanillaUiConfig.CinematicFadeTransitions);
    public const string CinematicLetterboxKey = nameof(UixVanillaUiConfig.CinematicLetterbox);

    /// <summary>
    /// Retired setting (cinematic HUD fade preview, dropped 2026-12-12): the temporal gear no longer fades, so stability no longer holds the
    /// hotbar. Listed in <see cref="RetiredKeys"/>.
    /// </summary>
    public const string RetiredCinematicHudStabilityCriticalKey = "CinematicHudStabilityCritical";
    public const string AnimatedMainMenuBackgroundKey = nameof(UixVanillaUiConfig.AnimatedMainMenuBackground);
    public const string MainMenuBackgroundMotionKey = nameof(UixVanillaUiConfig.MainMenuBackgroundMotion);
    public const string MainMenuBackgroundParticlesKey = nameof(UixVanillaUiConfig.MainMenuBackgroundParticles);

    /// <summary>The animated background's file name (a string, not a switch: not in <see cref="MainMenuBackgroundKeys"/>).</summary>
    public const string MainMenuBackgroundFileKey = nameof(UixVanillaUiConfig.MainMenuBackgroundFile);

    /// <summary>Optional list setting (not in <see cref="Keys"/>; missing does not request a rewrite).</summary>
    public const string HotbarIncompatibleModsKey = nameof(UixVanillaUiConfig.HotbarIncompatibleMods);

    /// <summary>Yield mode per feature: an object of feature id to "Auto" / "Force" / "Off" (<see cref="CompatKeys"/>).</summary>
    public const string CompatModesKey = nameof(UixVanillaUiConfig.CompatModes);

    /// <summary>Harmony ids whose patches never make a feature yield: a list of strings (<see cref="CompatKeys"/>).</summary>
    public const string CompatIgnoreOwnersKey = nameof(UixVanillaUiConfig.CompatIgnoreOwners);

    /// <summary>Per-feature incompatible mods: an object of feature id to a list of mod ids (<see cref="CompatKeys"/>).</summary>
    public const string IncompatibleModsKey = nameof(UixVanillaUiConfig.IncompatibleMods);

    /// <summary>The UI font weight: a weight name (<see cref="UixUiFontWeights.Name"/>), not a switch (<see cref="FontKeys"/>).</summary>
    public const string UiFontWeightKey = nameof(UixVanillaUiConfig.UiFontWeight);

    /// <summary>The UI font's italic switch (<see cref="FontKeys"/>).</summary>
    public const string UiFontItalicKey = nameof(UixVanillaUiConfig.UiFontItalic);

    /// <summary>The switch of the shipped per-language fonts (<see cref="FontKeys"/>).</summary>
    public const string LanguageFontsKey = nameof(UixVanillaUiConfig.LanguageFonts);

    /// <summary>The switch of joined, right-to-left Arabic text (<see cref="FontKeys"/>).</summary>
    public const string ArabicTextKey = nameof(UixVanillaUiConfig.ArabicText);

    /// <summary>
    /// The UI font settings, written after <see cref="MainMenuBackgroundFileKey"/> and before <see cref="CompatKeys"/>. A missing one sets
    /// <see cref="UixVanillaUiConfigResult.MissingFontKeys"/> only.
    /// </summary>
    public static IReadOnlyList<string> FontKeys { get; } = new[]
    {
        UiFontWeightKey, UiFontItalicKey, LanguageFontsKey, ArabicTextKey,
    };

    /// <summary>The known switch keys, in file order.</summary>
    public static IReadOnlyList<string> Keys { get; } = new[]
    {
        ReplaceContainerDialogKey, ReplaceHotbarKey, ReplaceWaypointDialogsKey, ReplaceWorldMapFrameKey, ReplaceTitleBarMovableMenuKey,
        ReplaceMachineDialogsKey, ReplaceSelectorDialogsKey, ReplaceInventoryDialogKey, ReplaceCharacterDialogKey, ReplaceDeathScreenKey,
        ReplaceCharacterStatsPanelKey, ReplaceSettingsWindowKey, ReplaceTextInputDialogsKey, ReplaceBookDialogsKey, ReplaceJournalDialogKey,
        ReplaceConfirmDialogKey, ReplaceHandbookDialogKey, ReplaceCharacterCreationKey, ReplaceNpcDialogueKey, ReplaceSystemDialogsKey,
        ReplaceTraderDialogsKey, ReplaceChatDialogKey, ReplaceCreativeInventoryKey, ReplaceCreativeToolDialogsKey, RouteEscapeToPopupsKey,
        ReplaceJsonDialogsKey, ShowNutritionBarKey, MergeEnvironmentPanelKey, ReplaceMainMenuKey, ReplaceMainMenuWorldsKey,
        ReplaceMainMenuSettingsKey, RestyleBetterModsScreenKey, RestyleLoadingScreensKey, RestylePauseMenuKey,
        CustomizePlaystyleAsDialogKey, ShowMovieCreditsKey, ReplaceMainMenuWorldEditKey, QuickReturnHomeKey,
        ShowHomeLayerBehindScreensKey, ReplaceMainMenuConfirmKey, ReplaceMainMenuMessageKey, ReplaceMainMenuModDownloadsKey,
        ReplaceMainMenuLoginUpdateKey, ReplaceMainMenuServerDashboardKey, RestyleMainMenuDevLogKey, SkinEvenBetterHandbookKey,
        RestyleBetterModsIconButtonsKey, RestyleBetterModsLicenseKey, RestyleBetterModsInstallQueueKey, RestyleBetterModsLogKey,
        RestyleBetterModsProgressKey, RestyleBetterModsToastsKey, RestyleBetterModsLicenseDialogKey, RestyleBetterModsOpenPageDialogKey,
        RestyleBetterModsPerformanceDialogKey, RestyleBetterModsProfilesDialogKey, RestyleBetterModsBrowserDialogKey,
        RestyleBetterModsConfigDialogKey,
    };

    /// <summary>
    /// The global restyle switches (tier B), in file order after <see cref="Keys"/>. Read and written like the replacement
    /// switches; a missing one sets <see cref="UixVanillaUiConfigResult.MissingRestyleKeys"/> instead of
    /// <see cref="UixVanillaUiConfigResult.NeedsRewrite"/>.
    /// </summary>
    public static IReadOnlyList<string> RestyleKeys { get; } = new[]
    {
        RestyleScrollbarsKey, RestyleSlotTintsKey, RestyleInsetsKey, RestyleSwitchesKey, RestyleDialogBackgroundsKey,
        RestyleGameOverlaysKey, RestyleStatbarsKey, RestyleItemTooltipsKey, RestyleKeyHintsKey, HideVanillaFocusOverlayKey,
        RestyleBlockInfoHudKey,
        RestyleTutorialHudKey,
        RestyleBossBarLabelKey,
        RestyleDevToolDialogsKey,
        RestyleTextButtonsKey, RestyleSlidersKey,
        RestyleDropDownsKey, RestyleToggleButtonsKey, RestyleTextInputsKey,
        RestyleSlotGridsKey,
    };

    /// <summary>
    /// The per-HUD replacement switches (batch 2 HUD), in file order after <see cref="RestyleKeys"/>. Read and written like the
    /// other switches; a missing one sets <see cref="UixVanillaUiConfigResult.MissingHudKeys"/> only.
    /// </summary>
    public static IReadOnlyList<string> HudKeys { get; } = new[]
    {
        ReplaceIngameErrorKey, ReplaceIngameDiscoveryKey, MoveBlockInfoHudKey, MoveToolModeIconKey, MoveHeldItemNameKey,
    };

    /// <summary>
    /// The modder API switches, in file order after <see cref="HudKeys"/>. Read and written like the other switches; a missing one
    /// sets <see cref="UixVanillaUiConfigResult.MissingModApiKeys"/> only.
    /// </summary>
    public static IReadOnlyList<string> ModApiKeys { get; } = new[]
    {
        AllowModToastsKey,
    };

    /// <summary>
    /// The other-mod compatibility switches (each only acts while that mod is loaded): workarounds for other mods' bugs and compat
    /// bridges that reproduce another mod's hook on a surface BetterUIX replaces, in file order after <see cref="ModApiKeys"/>. Read
    /// and written like the other switches; a missing one sets <see cref="UixVanillaUiConfigResult.MissingModWorkaroundKeys"/> only.
    /// </summary>
    public static IReadOnlyList<string> ModWorkaroundKeys { get; } = new[]
    {
        FixGourmandSummaryAlignmentKey, BridgeHydrateOrDiedrateStatsKey, SettingsModTabsPageKey, SettingsNativeModTabsKey,
        HostForeignCharacterTabKey, ReplaceMixingBowlDialogKey, ReplaceCombatOverhaulCharacterTabKey, ReplaceCombatOverhaulArmorTabKey,
        RestyleHydrateOrDiedrateDeficitBarKey, FixOverhaulLibUnpatchAllKey,
    };

    /// <summary>
    /// The cinematic mode settings, in file order after <see cref="ModWorkaroundKeys"/> and before <see cref="VanillaFixKeys"/>:
    /// the switches <see cref="CinematicHudFadeKey"/>, <see cref="CinematicChatFadeKey"/>, <see cref="CinematicTitleCardsKey"/>,
    /// <see cref="CinematicWelcomeTextKey"/>, <see cref="CinematicFadeTransitionsKey"/> and <see cref="CinematicLetterboxKey"/>, then the HUD
    /// fade's numeric tunables (idle seconds, critical fractions; out-of-range numbers are clamped with a warning, non-numbers keep the default
    /// with a warning). A missing one sets <see cref="UixVanillaUiConfigResult.MissingCinematicKeys"/> only.
    /// </summary>
    public static IReadOnlyList<string> CinematicKeys { get; } = new[]
    {
        CinematicHudFadeKey, CinematicChatFadeKey, CinematicTitleCardsKey, CinematicWelcomeTextKey, CinematicFadeTransitionsKey,
        CinematicLetterboxKey, CinematicHudIdleSecondsKey, CinematicHudHealthCriticalKey, CinematicHudSatietyCriticalKey,
    };

    /// <summary>
    /// The vanilla fix switches (backports of fixes from later game versions and fixes of vanilla bugs, each acting on its own vanilla
    /// code path; not UI looks), in file order after <see cref="CinematicKeys"/> and before <see cref="HotbarIncompatibleModsKey"/>.
    /// Read and written like the other switches; a missing one sets <see cref="UixVanillaUiConfigResult.MissingVanillaFixKeys"/> only. A file without
    /// <see cref="CoalesceCraftingGridMatchingKey"/> (written before it existed) also gets that feature's default
    /// <see cref="IncompatibleModsKey"/> entry when its <c>IncompatibleMods</c> object has none, so the rewrite adds it.
    /// </summary>
    public static IReadOnlyList<string> VanillaFixKeys { get; } = new[]
    {
        CoalesceCraftingGridMatchingKey, CapMainMenuGcCatchUpKey,
    };

    /// <summary>
    /// The chat copy settings, in file order after <see cref="VanillaFixKeys"/> and before <see cref="HotbarIncompatibleModsKey"/>: the switch
    /// <see cref="ChatCopyKey"/>, then <see cref="ChatCopyHistoryMaxKey"/> (a whole number; out-of-range values are clamped to
    /// [<see cref="UixChatCopy.MinHistoryMax"/>, <see cref="UixChatCopy.MaxHistoryMax"/>] and fractions rounded, with a warning; non-numbers keep
    /// the default with a warning). A missing one sets <see cref="UixVanillaUiConfigResult.MissingChatKeys"/> only.
    /// </summary>
    public static IReadOnlyList<string> ChatKeys { get; } = new[]
    {
        ChatCopyKey, ChatCopyHistoryMaxKey,
    };

    /// <summary>
    /// Settings an earlier version wrote that no longer exist. Parse ignores them without the unknown-setting warning and sets
    /// <see cref="UixVanillaUiConfigResult.HasRetiredKeys"/> (the host rewrites the file without them); <see cref="IsKnownKey"/> stays false.
    /// </summary>
    public static IReadOnlyList<string> RetiredKeys { get; } = new[] { RetiredCinematicHudStabilityCriticalKey };

    /// <summary>
    /// The animated main menu background switches (user decision 2026-12-09), written after <see cref="HotbarIncompatibleModsKey"/>
    /// and followed by <see cref="MainMenuBackgroundFileKey"/>. Unlike <see cref="Keys"/> they do not all default to true (motion and
    /// particles default to false). A missing one (or a missing file key) sets
    /// <see cref="UixVanillaUiConfigResult.MissingMainMenuBackgroundKeys"/> only.
    /// </summary>
    public static IReadOnlyList<string> MainMenuBackgroundKeys { get; } = new[]
    {
        AnimatedMainMenuBackgroundKey, MainMenuBackgroundMotionKey, MainMenuBackgroundParticlesKey,
    };

    /// <summary>
    /// The yield-mode settings (not switches), written last, after <see cref="FontKeys"/>. A missing one sets
    /// <see cref="UixVanillaUiConfigResult.MissingCompatKeys"/> only.
    /// </summary>
    public static IReadOnlyList<string> CompatKeys { get; } = new[]
    {
        CompatModesKey, CompatIgnoreOwnersKey, IncompatibleModsKey,
    };

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    /// <summary>Parses a config document; null / blank / malformed input gives the defaults (see the result's flags).</summary>
    public static UixVanillaUiConfigResult Parse(string? json)
    {
        var warnings = new List<string>();
        if (string.IsNullOrWhiteSpace(json))
        {
            warnings.Add("The file is empty; using the defaults.");
            return new UixVanillaUiConfigResult(UixVanillaUiConfig.Default, NeedsRewrite: true, warnings);
        }

        // JsonDocument (unlike JsonObject) tolerates duplicate property names, so enumeration cannot throw.
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, DocumentOptions);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            warnings.Add($"The file is not valid JSON ({ex.Message}); using the defaults.");
            return new UixVanillaUiConfigResult(UixVanillaUiConfig.Default, NeedsRewrite: false, warnings);
        }

        using (document)
        {
            JsonElement obj = document.RootElement;
            if (obj.ValueKind != JsonValueKind.Object)
            {
                warnings.Add("The file must contain a JSON object; using the defaults.");
                return new UixVanillaUiConfigResult(UixVanillaUiConfig.Default, NeedsRewrite: false, warnings);
            }

            UixVanillaUiConfig defaults = UixVanillaUiConfig.Default;
            var errors = new List<string>();
            bool missing = false;
            bool missingRestyle = false;
            bool missingHud = false;
            bool missingModApi = false;
            bool missingModWorkaround = false;
            bool missingBackground = false;
            bool missingCompat = false;
            bool missingFont = false;
            bool missingCinematic = false;
            bool missingVanillaFix = false;
            bool missingChat = false;
            bool missingCoalesce = false;

            bool Find(string key, out JsonElement value)
            {
                value = default;
                bool found = false;
                bool duplicate = false;
                foreach (JsonProperty property in obj.EnumerateObject())
                {
                    if (!string.Equals(property.Name, key, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (found)
                    {
                        duplicate = true;
                        break;
                    }
                    value = property.Value;
                    found = true;
                }
                if (duplicate)
                {
                    warnings.Add($"\"{key}\" is given more than once; using the first value.");
                }
                return found;
            }

            bool Read(string key, bool fallback)
            {
                if (!Find(key, out JsonElement node))
                {
                    missing = true;
                    return fallback;
                }
                if (TryReadBool(node, out bool value, out bool lenient))
                {
                    if (lenient)
                    {
                        warnings.Add($"\"{key}\" should be true or false without quotes; read it as {(value ? "true" : "false")}.");
                    }
                    return value;
                }
                errors.Add(UixCompatHints.SwitchValueError(key,
                    node.ValueKind == JsonValueKind.String ? node.GetString() : null, node.GetRawText(), fallback));
                return fallback;
            }

            bool ReadRestyle(string key, bool fallback)
            {
                // A missing restyle key sets missingRestyle (never NeedsRewrite), even when replacement keys are missing too.
                bool before = missing;
                missing = false;
                bool value = Read(key, fallback);
                if (missing)
                {
                    missingRestyle = true;
                }
                missing = before;
                return value;
            }

            bool ReadHud(string key, bool fallback)
            {
                // A missing HUD key sets missingHud only (never NeedsRewrite / MissingRestyleKeys).
                bool before = missing;
                missing = false;
                bool value = Read(key, fallback);
                if (missing)
                {
                    missingHud = true;
                }
                missing = before;
                return value;
            }

            bool ReadModApi(string key, bool fallback)
            {
                // A missing modder API key sets missingModApi only.
                bool before = missing;
                missing = false;
                bool value = Read(key, fallback);
                if (missing)
                {
                    missingModApi = true;
                }
                missing = before;
                return value;
            }

            bool ReadModWorkaround(string key, bool fallback)
            {
                // A missing mod workaround key sets missingModWorkaround only.
                bool before = missing;
                missing = false;
                bool value = Read(key, fallback);
                if (missing)
                {
                    missingModWorkaround = true;
                }
                missing = before;
                return value;
            }

            bool ReadVanillaFix(string key, bool fallback)
            {
                // A missing vanilla fix key sets missingVanillaFix only.
                bool before = missing;
                missing = false;
                bool value = Read(key, fallback);
                if (missing)
                {
                    missingVanillaFix = true;
                    missingCoalesce |= string.Equals(key, CoalesceCraftingGridMatchingKey, StringComparison.Ordinal);
                }
                missing = before;
                return value;
            }

            bool ReadCinematic(string key, bool fallback)
            {
                // A missing cinematic key sets missingCinematic only.
                bool before = missing;
                missing = false;
                bool value = Read(key, fallback);
                if (missing)
                {
                    missingCinematic = true;
                }
                missing = before;
                return value;
            }

            float ReadCinematicNumber(string key, float fallback, float min, float max)
            {
                if (!Find(key, out JsonElement node))
                {
                    missingCinematic = true;
                    return fallback;
                }
                return ReadNumber(key, node, fallback, min, max);
            }

            float ReadNumber(string key, JsonElement node, float fallback, float min, float max)
            {
                double raw;
                if (node.ValueKind == JsonValueKind.Number && node.TryGetDouble(out double number))
                {
                    raw = number;
                }
                else if (node.ValueKind == JsonValueKind.String
                    && double.TryParse(node.GetString()?.Trim(), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out double parsed))
                {
                    warnings.Add($"\"{key}\" should be a number without quotes; read it as {parsed.ToString(System.Globalization.CultureInfo.InvariantCulture)}.");
                    raw = parsed;
                }
                else
                {
                    warnings.Add($"\"{key}\" must be a number; using {fallback.ToString(System.Globalization.CultureInfo.InvariantCulture)}.");
                    return fallback;
                }
                if (!double.IsFinite(raw))
                {
                    warnings.Add($"\"{key}\" must be a finite number; using {fallback.ToString(System.Globalization.CultureInfo.InvariantCulture)}.");
                    return fallback;
                }
                if (raw < min || raw > max)
                {
                    float clamped = (float)Math.Clamp(raw, min, max);
                    warnings.Add($"\"{key}\" must be between {min.ToString(System.Globalization.CultureInfo.InvariantCulture)} and "
                        + $"{max.ToString(System.Globalization.CultureInfo.InvariantCulture)}; using {clamped.ToString(System.Globalization.CultureInfo.InvariantCulture)}.");
                    return clamped;
                }
                return (float)raw;
            }

            bool ReadChat(string key, bool fallback)
            {
                // A missing chat key sets missingChat only.
                bool before = missing;
                missing = false;
                bool value = Read(key, fallback);
                if (missing)
                {
                    missingChat = true;
                }
                missing = before;
                return value;
            }

            int ReadChatCount(string key, int fallback, int min, int max)
            {
                if (!Find(key, out JsonElement node))
                {
                    missingChat = true;
                    return fallback;
                }
                float value = ReadNumber(key, node, fallback, min, max);
                int rounded = (int)Math.Round(value, MidpointRounding.AwayFromZero);
                if (rounded != value)
                {
                    warnings.Add($"\"{key}\" must be a whole number; using {rounded.ToString(System.Globalization.CultureInfo.InvariantCulture)}.");
                }
                return Math.Clamp(rounded, min, max);
            }

            bool ReadBackground(string key, bool fallback)
            {
                // A missing animated-background key sets missingBackground only.
                bool before = missing;
                missing = false;
                bool value = Read(key, fallback);
                if (missing)
                {
                    missingBackground = true;
                }
                missing = before;
                return value;
            }

            string ReadBackgroundFile(string key, string fallback)
            {
                if (!Find(key, out JsonElement node))
                {
                    missingBackground = true;
                    return fallback;
                }
                if (node.ValueKind == JsonValueKind.Null)
                {
                    return "";
                }
                if (node.ValueKind != JsonValueKind.String)
                {
                    warnings.Add($"\"{key}\" must be a file name in quotes (or \"\" for the bundled background); using the bundled background.");
                    return "";
                }
                string? raw = node.GetString();
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return "";
                }
                string? name = UixMainMenuBackground.SanitizeFileName(raw);
                if (name is null)
                {
                    warnings.Add($"\"{key}\" must be a bare file name inside ModConfig/{UixMainMenuBackground.OverrideFolderName}/ "
                        + "(no folders, no drive); using the bundled background.");
                    return "";
                }
                return name;
            }

            UixUiFontWeight ReadFontWeight(string key, UixUiFontWeight fallback)
            {
                if (!Find(key, out JsonElement node))
                {
                    missingFont = true;
                    return fallback;
                }
                if (node.ValueKind == JsonValueKind.String && UixUiFontWeights.TryParse(node.GetString(), out UixUiFontWeight weight))
                {
                    return weight;
                }
                warnings.Add($"\"{key}\" must be one of {string.Join(", ", UixUiFontWeights.All.Select(w => "\"" + UixUiFontWeights.Name(w) + "\""))}; "
                    + $"using {UixUiFontWeights.Name(fallback)}.");
                return fallback;
            }

            bool ReadFont(string key, bool fallback)
            {
                // A missing UI font key sets missingFont only.
                bool before = missing;
                missing = false;
                bool value = Read(key, fallback);
                if (missing)
                {
                    missingFont = true;
                }
                missing = before;
                return value;
            }

            IReadOnlyList<string> ReadModList(string key, IReadOnlyList<string> fallback)
            {
                if (!Find(key, out JsonElement node))
                {
                    return fallback;
                }
                if (node.ValueKind != JsonValueKind.Array)
                {
                    warnings.Add($"\"{key}\" must be a list of mod ids; using the default.");
                    return fallback;
                }
                var ids = new List<string>();
                bool invalid = false;
                foreach (JsonElement item in node.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.String)
                    {
                        invalid = true;
                        continue;
                    }
                    string? id = SanitizeModId(item.GetString());
                    if (id is null)
                    {
                        invalid = true;
                        continue;
                    }
                    if (!ids.Contains(id))
                    {
                        ids.Add(id);
                    }
                }
                if (invalid)
                {
                    warnings.Add($"\"{key}\" contains entries that are not mod ids; they are ignored.");
                }
                return ids.AsReadOnly();
            }

            IReadOnlyDictionary<string, UixCompatMode> ReadModes(string key)
            {
                var modes = new Dictionary<string, UixCompatMode>(StringComparer.OrdinalIgnoreCase);
                if (!Find(key, out JsonElement node))
                {
                    missingCompat = true;
                    return Freeze(modes);
                }
                if (node.ValueKind == JsonValueKind.Null)
                {
                    return Freeze(modes);
                }
                if (node.ValueKind != JsonValueKind.Object)
                {
                    warnings.Add($"\"{key}\" must be an object of feature names to \"Auto\", \"Force\" or \"Off\"; every feature uses Auto.");
                    return Freeze(modes);
                }
                foreach (JsonProperty property in node.EnumerateObject())
                {
                    string? feature = UixCompatFeatures.CanonicalModeKey(property.Name);
                    if (feature is null)
                    {
                        warnings.Add($"\"{key}\": unknown feature \"{property.Name}\" is ignored (known: {string.Join(", ", UixCompatFeatures.All)}).");
                        continue;
                    }
                    if (property.Value.ValueKind != JsonValueKind.String
                        || !UixCompatClassifier.TryParseMode(property.Value.GetString(), out UixCompatMode mode))
                    {
                        warnings.Add($"\"{key}\": \"{property.Name}\" must be \"Auto\", \"Force\" or \"Off\"; using Auto.");
                        continue;
                    }
                    if (!modes.TryAdd(feature, mode))
                    {
                        warnings.Add($"\"{key}\": \"{property.Name}\" is given more than once; using the first value.");
                    }
                }
                return Freeze(modes);
            }

            IReadOnlyList<string> ReadOwners(string key)
            {
                if (!Find(key, out JsonElement node))
                {
                    missingCompat = true;
                    return Array.Empty<string>();
                }
                if (node.ValueKind == JsonValueKind.Null)
                {
                    return Array.Empty<string>();
                }
                if (node.ValueKind != JsonValueKind.Array)
                {
                    warnings.Add($"\"{key}\" must be a list of Harmony ids; none are ignored.");
                    return Array.Empty<string>();
                }
                var owners = new List<string>();
                bool invalid = false;
                foreach (JsonElement item in node.EnumerateArray())
                {
                    string? owner = item.ValueKind == JsonValueKind.String ? SanitizeOwner(item.GetString()) : null;
                    if (owner is null)
                    {
                        invalid = true;
                        continue;
                    }
                    if (!owners.Contains(owner, StringComparer.OrdinalIgnoreCase))
                    {
                        owners.Add(owner);
                    }
                }
                if (invalid)
                {
                    warnings.Add($"\"{key}\" contains entries that are not Harmony ids; they are ignored.");
                }
                return owners.AsReadOnly();
            }

            IReadOnlyDictionary<string, IReadOnlyList<string>> ReadIncompatible(string key, IReadOnlyDictionary<string, IReadOnlyList<string>> fallback)
            {
                if (!Find(key, out JsonElement node))
                {
                    missingCompat = true;
                    return fallback;
                }
                if (node.ValueKind != JsonValueKind.Object)
                {
                    warnings.Add($"\"{key}\" must be an object of feature names to lists of mod ids; using the default.");
                    return fallback;
                }
                var map = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
                foreach (JsonProperty property in node.EnumerateObject())
                {
                    string? feature = UixCompatFeatures.Canonical(property.Name);
                    if (feature is null)
                    {
                        warnings.Add($"\"{key}\": unknown feature \"{property.Name}\" is ignored (known: {string.Join(", ", UixCompatFeatures.All)}).");
                        continue;
                    }
                    if (property.Value.ValueKind != JsonValueKind.Array)
                    {
                        warnings.Add($"\"{key}\": \"{property.Name}\" must be a list of mod ids; it is ignored.");
                        continue;
                    }
                    var ids = new List<string>();
                    bool invalid = false;
                    foreach (JsonElement item in property.Value.EnumerateArray())
                    {
                        string? id = item.ValueKind == JsonValueKind.String ? SanitizeModId(item.GetString()) : null;
                        if (id is null)
                        {
                            invalid = true;
                            continue;
                        }
                        if (!ids.Contains(id))
                        {
                            ids.Add(id);
                        }
                    }
                    if (invalid)
                    {
                        warnings.Add($"\"{key}\": \"{property.Name}\" contains entries that are not mod ids; they are ignored.");
                    }
                    if (!map.TryAdd(feature, ids.AsReadOnly()))
                    {
                        warnings.Add($"\"{key}\": \"{property.Name}\" is given more than once; using the first value.");
                    }
                }
                return new System.Collections.ObjectModel.ReadOnlyDictionary<string, IReadOnlyList<string>>(map);
            }

            var config = new UixVanillaUiConfig
            {
                ReplaceContainerDialog = Read(ReplaceContainerDialogKey, defaults.ReplaceContainerDialog),
                ReplaceHotbar = Read(ReplaceHotbarKey, defaults.ReplaceHotbar),
                ReplaceWaypointDialogs = Read(ReplaceWaypointDialogsKey, defaults.ReplaceWaypointDialogs),
                ReplaceWorldMapFrame = Read(ReplaceWorldMapFrameKey, defaults.ReplaceWorldMapFrame),
                ReplaceTitleBarMovableMenu = Read(ReplaceTitleBarMovableMenuKey, defaults.ReplaceTitleBarMovableMenu),
                ReplaceMachineDialogs = Read(ReplaceMachineDialogsKey, defaults.ReplaceMachineDialogs),
                ReplaceSelectorDialogs = Read(ReplaceSelectorDialogsKey, defaults.ReplaceSelectorDialogs),
                ReplaceInventoryDialog = Read(ReplaceInventoryDialogKey, defaults.ReplaceInventoryDialog),
                ReplaceCharacterDialog = Read(ReplaceCharacterDialogKey, defaults.ReplaceCharacterDialog),
                ReplaceDeathScreen = Read(ReplaceDeathScreenKey, defaults.ReplaceDeathScreen),
                ReplaceCharacterStatsPanel = Read(ReplaceCharacterStatsPanelKey, defaults.ReplaceCharacterStatsPanel),
                ReplaceSettingsWindow = Read(ReplaceSettingsWindowKey, defaults.ReplaceSettingsWindow),
                ReplaceTextInputDialogs = Read(ReplaceTextInputDialogsKey, defaults.ReplaceTextInputDialogs),
                ReplaceBookDialogs = Read(ReplaceBookDialogsKey, defaults.ReplaceBookDialogs),
                ReplaceJournalDialog = Read(ReplaceJournalDialogKey, defaults.ReplaceJournalDialog),
                ReplaceConfirmDialog = Read(ReplaceConfirmDialogKey, defaults.ReplaceConfirmDialog),
                ReplaceHandbookDialog = Read(ReplaceHandbookDialogKey, defaults.ReplaceHandbookDialog),
                ReplaceCharacterCreation = Read(ReplaceCharacterCreationKey, defaults.ReplaceCharacterCreation),
                ReplaceNpcDialogue = Read(ReplaceNpcDialogueKey, defaults.ReplaceNpcDialogue),
                ReplaceSystemDialogs = Read(ReplaceSystemDialogsKey, defaults.ReplaceSystemDialogs),
                ReplaceTraderDialogs = Read(ReplaceTraderDialogsKey, defaults.ReplaceTraderDialogs),
                ReplaceChatDialog = Read(ReplaceChatDialogKey, defaults.ReplaceChatDialog),
                ReplaceCreativeInventory = Read(ReplaceCreativeInventoryKey, defaults.ReplaceCreativeInventory),
                ReplaceCreativeToolDialogs = Read(ReplaceCreativeToolDialogsKey, defaults.ReplaceCreativeToolDialogs),
                RouteEscapeToPopups = Read(RouteEscapeToPopupsKey, defaults.RouteEscapeToPopups),
                ReplaceJsonDialogs = Read(ReplaceJsonDialogsKey, defaults.ReplaceJsonDialogs),
                ShowNutritionBar = Read(ShowNutritionBarKey, defaults.ShowNutritionBar),
                MergeEnvironmentPanel = Read(MergeEnvironmentPanelKey, defaults.MergeEnvironmentPanel),
                ReplaceMainMenu = Read(ReplaceMainMenuKey, defaults.ReplaceMainMenu),
                ReplaceMainMenuWorlds = Read(ReplaceMainMenuWorldsKey, defaults.ReplaceMainMenuWorlds),
                ReplaceMainMenuSettings = Read(ReplaceMainMenuSettingsKey, defaults.ReplaceMainMenuSettings),
                RestyleBetterModsScreen = Read(RestyleBetterModsScreenKey, defaults.RestyleBetterModsScreen),
                RestyleLoadingScreens = Read(RestyleLoadingScreensKey, defaults.RestyleLoadingScreens),
                RestylePauseMenu = Read(RestylePauseMenuKey, defaults.RestylePauseMenu),
                CustomizePlaystyleAsDialog = Read(CustomizePlaystyleAsDialogKey, defaults.CustomizePlaystyleAsDialog),
                ShowMovieCredits = Read(ShowMovieCreditsKey, defaults.ShowMovieCredits),
                ReplaceMainMenuWorldEdit = Read(ReplaceMainMenuWorldEditKey, defaults.ReplaceMainMenuWorldEdit),
                QuickReturnHome = Read(QuickReturnHomeKey, defaults.QuickReturnHome),
                ShowHomeLayerBehindScreens = Read(ShowHomeLayerBehindScreensKey, defaults.ShowHomeLayerBehindScreens),
                ReplaceMainMenuConfirm = Read(ReplaceMainMenuConfirmKey, defaults.ReplaceMainMenuConfirm),
                ReplaceMainMenuMessage = Read(ReplaceMainMenuMessageKey, defaults.ReplaceMainMenuMessage),
                ReplaceMainMenuModDownloads = Read(ReplaceMainMenuModDownloadsKey, defaults.ReplaceMainMenuModDownloads),
                ReplaceMainMenuLoginUpdate = Read(ReplaceMainMenuLoginUpdateKey, defaults.ReplaceMainMenuLoginUpdate),
                ReplaceMainMenuServerDashboard = Read(ReplaceMainMenuServerDashboardKey, defaults.ReplaceMainMenuServerDashboard),
                RestyleMainMenuDevLog = Read(RestyleMainMenuDevLogKey, defaults.RestyleMainMenuDevLog),
                SkinEvenBetterHandbook = Read(SkinEvenBetterHandbookKey, defaults.SkinEvenBetterHandbook),
                RestyleBetterModsIconButtons = Read(RestyleBetterModsIconButtonsKey, defaults.RestyleBetterModsIconButtons),
                RestyleBetterModsLicense = Read(RestyleBetterModsLicenseKey, defaults.RestyleBetterModsLicense),
                RestyleBetterModsInstallQueue = Read(RestyleBetterModsInstallQueueKey, defaults.RestyleBetterModsInstallQueue),
                RestyleBetterModsLog = Read(RestyleBetterModsLogKey, defaults.RestyleBetterModsLog),
                RestyleBetterModsProgress = Read(RestyleBetterModsProgressKey, defaults.RestyleBetterModsProgress),
                RestyleBetterModsToasts = Read(RestyleBetterModsToastsKey, defaults.RestyleBetterModsToasts),
                RestyleBetterModsLicenseDialog = Read(RestyleBetterModsLicenseDialogKey, defaults.RestyleBetterModsLicenseDialog),
                RestyleBetterModsOpenPageDialog = Read(RestyleBetterModsOpenPageDialogKey, defaults.RestyleBetterModsOpenPageDialog),
                RestyleBetterModsPerformanceDialog = Read(RestyleBetterModsPerformanceDialogKey, defaults.RestyleBetterModsPerformanceDialog),
                RestyleBetterModsProfilesDialog = Read(RestyleBetterModsProfilesDialogKey, defaults.RestyleBetterModsProfilesDialog),
                RestyleBetterModsBrowserDialog = Read(RestyleBetterModsBrowserDialogKey, defaults.RestyleBetterModsBrowserDialog),
                RestyleBetterModsConfigDialog = Read(RestyleBetterModsConfigDialogKey, defaults.RestyleBetterModsConfigDialog),
                RestyleScrollbars = ReadRestyle(RestyleScrollbarsKey, defaults.RestyleScrollbars),
                RestyleSlotTints = ReadRestyle(RestyleSlotTintsKey, defaults.RestyleSlotTints),
                RestyleInsets = ReadRestyle(RestyleInsetsKey, defaults.RestyleInsets),
                RestyleSwitches = ReadRestyle(RestyleSwitchesKey, defaults.RestyleSwitches),
                RestyleDialogBackgrounds = ReadRestyle(RestyleDialogBackgroundsKey, defaults.RestyleDialogBackgrounds),
                RestyleGameOverlays = ReadRestyle(RestyleGameOverlaysKey, defaults.RestyleGameOverlays),
                RestyleStatbars = ReadRestyle(RestyleStatbarsKey, defaults.RestyleStatbars),
                RestyleItemTooltips = ReadRestyle(RestyleItemTooltipsKey, defaults.RestyleItemTooltips),
                RestyleKeyHints = ReadRestyle(RestyleKeyHintsKey, defaults.RestyleKeyHints),
                HideVanillaFocusOverlay = ReadRestyle(HideVanillaFocusOverlayKey, defaults.HideVanillaFocusOverlay),
                RestyleBlockInfoHud = ReadRestyle(RestyleBlockInfoHudKey, defaults.RestyleBlockInfoHud),
                RestyleTutorialHud = ReadRestyle(RestyleTutorialHudKey, defaults.RestyleTutorialHud),
                RestyleBossBarLabel = ReadRestyle(RestyleBossBarLabelKey, defaults.RestyleBossBarLabel),
                RestyleDevToolDialogs = ReadRestyle(RestyleDevToolDialogsKey, defaults.RestyleDevToolDialogs),
                RestyleTextButtons = ReadRestyle(RestyleTextButtonsKey, defaults.RestyleTextButtons),
                RestyleSliders = ReadRestyle(RestyleSlidersKey, defaults.RestyleSliders),
                RestyleDropDowns = ReadRestyle(RestyleDropDownsKey, defaults.RestyleDropDowns),
                RestyleToggleButtons = ReadRestyle(RestyleToggleButtonsKey, defaults.RestyleToggleButtons),
                RestyleTextInputs = ReadRestyle(RestyleTextInputsKey, defaults.RestyleTextInputs),
                RestyleSlotGrids = ReadRestyle(RestyleSlotGridsKey, defaults.RestyleSlotGrids),
                ReplaceIngameError = ReadHud(ReplaceIngameErrorKey, defaults.ReplaceIngameError),
                ReplaceIngameDiscovery = ReadHud(ReplaceIngameDiscoveryKey, defaults.ReplaceIngameDiscovery),
                MoveBlockInfoHud = ReadHud(MoveBlockInfoHudKey, defaults.MoveBlockInfoHud),
                MoveToolModeIcon = ReadHud(MoveToolModeIconKey, defaults.MoveToolModeIcon),
                MoveHeldItemName = ReadHud(MoveHeldItemNameKey, defaults.MoveHeldItemName),
                AllowModToasts = ReadModApi(AllowModToastsKey, defaults.AllowModToasts),
                FixGourmandSummaryAlignment = ReadModWorkaround(FixGourmandSummaryAlignmentKey, defaults.FixGourmandSummaryAlignment),
                BridgeHydrateOrDiedrateStats = ReadModWorkaround(BridgeHydrateOrDiedrateStatsKey, defaults.BridgeHydrateOrDiedrateStats),
                SettingsModTabsPage = ReadModWorkaround(SettingsModTabsPageKey, defaults.SettingsModTabsPage),
                SettingsNativeModTabs = ReadModWorkaround(SettingsNativeModTabsKey, defaults.SettingsNativeModTabs),
                HostForeignCharacterTab = ReadModWorkaround(HostForeignCharacterTabKey, defaults.HostForeignCharacterTab),
                ReplaceMixingBowlDialog = ReadModWorkaround(ReplaceMixingBowlDialogKey, defaults.ReplaceMixingBowlDialog),
                ReplaceCombatOverhaulCharacterTab = ReadModWorkaround(ReplaceCombatOverhaulCharacterTabKey, defaults.ReplaceCombatOverhaulCharacterTab),
                ReplaceCombatOverhaulArmorTab = ReadModWorkaround(ReplaceCombatOverhaulArmorTabKey, defaults.ReplaceCombatOverhaulArmorTab),
                RestyleHydrateOrDiedrateDeficitBar = ReadModWorkaround(RestyleHydrateOrDiedrateDeficitBarKey,
                    defaults.RestyleHydrateOrDiedrateDeficitBar),
                FixOverhaulLibUnpatchAll = ReadModWorkaround(FixOverhaulLibUnpatchAllKey, defaults.FixOverhaulLibUnpatchAll),
                CinematicHudFade = ReadCinematic(CinematicHudFadeKey, defaults.CinematicHudFade),
                CinematicChatFade = ReadCinematic(CinematicChatFadeKey, defaults.CinematicChatFade),
                CinematicTitleCards = ReadCinematic(CinematicTitleCardsKey, defaults.CinematicTitleCards),
                CinematicWelcomeText = ReadCinematic(CinematicWelcomeTextKey, defaults.CinematicWelcomeText),
                CinematicFadeTransitions = ReadCinematic(CinematicFadeTransitionsKey, defaults.CinematicFadeTransitions),
                CinematicLetterbox = ReadCinematic(CinematicLetterboxKey, defaults.CinematicLetterbox),
                CinematicHudIdleSeconds = ReadCinematicNumber(CinematicHudIdleSecondsKey, defaults.CinematicHudIdleSeconds,
                    UixCinematicHudSettings.MinIdleDelaySeconds, UixCinematicHudSettings.MaxIdleDelaySeconds),
                CinematicHudHealthCritical = ReadCinematicNumber(CinematicHudHealthCriticalKey, defaults.CinematicHudHealthCritical, 0f, 1f),
                CinematicHudSatietyCritical = ReadCinematicNumber(CinematicHudSatietyCriticalKey, defaults.CinematicHudSatietyCritical, 0f, 1f),
                CoalesceCraftingGridMatching = ReadVanillaFix(CoalesceCraftingGridMatchingKey, defaults.CoalesceCraftingGridMatching),
                CapMainMenuGcCatchUp = ReadVanillaFix(CapMainMenuGcCatchUpKey, defaults.CapMainMenuGcCatchUp),
                ChatCopy = ReadChat(ChatCopyKey, defaults.ChatCopy),
                ChatCopyHistoryMax = ReadChatCount(ChatCopyHistoryMaxKey, defaults.ChatCopyHistoryMax, UixChatCopy.MinHistoryMax,
                    UixChatCopy.MaxHistoryMax),
                HotbarIncompatibleMods = ReadModList(HotbarIncompatibleModsKey, defaults.HotbarIncompatibleMods),
                AnimatedMainMenuBackground = ReadBackground(AnimatedMainMenuBackgroundKey, defaults.AnimatedMainMenuBackground),
                MainMenuBackgroundMotion = ReadBackground(MainMenuBackgroundMotionKey, defaults.MainMenuBackgroundMotion),
                MainMenuBackgroundParticles = ReadBackground(MainMenuBackgroundParticlesKey, defaults.MainMenuBackgroundParticles),
                MainMenuBackgroundFile = ReadBackgroundFile(MainMenuBackgroundFileKey, defaults.MainMenuBackgroundFile),
                UiFontWeight = ReadFontWeight(UiFontWeightKey, defaults.UiFontWeight),
                UiFontItalic = ReadFont(UiFontItalicKey, defaults.UiFontItalic),
                LanguageFonts = ReadFont(LanguageFontsKey, defaults.LanguageFonts),
                ArabicText = ReadFont(ArabicTextKey, defaults.ArabicText),
                CompatModes = ReadModes(CompatModesKey),
                CompatIgnoreOwners = ReadOwners(CompatIgnoreOwnersKey),
                IncompatibleMods = ReadIncompatible(IncompatibleModsKey, defaults.IncompatibleMods),
            };

            if (missingCoalesce)
            {
                // A file from before the crafting grid batching: its IncompatibleMods object (if any) gets that feature's default entry
                // (itemsyncfixes) unless it names the feature already; the rewrite then shows it in the file.
                config = config with
                {
                    IncompatibleMods = WithDefaultEntry(config.IncompatibleMods, UixCompatFeatures.CoalesceCraftingGridMatching),
                };
            }

            bool retired = false;
            foreach (JsonProperty property in obj.EnumerateObject())
            {
                if (IsRetiredKey(property.Name))
                {
                    retired = true;
                }
                else if (!IsKnownKey(property.Name))
                {
                    warnings.Add($"Unknown setting \"{property.Name}\" is ignored.");
                }
            }
            return new UixVanillaUiConfigResult(config, missing, warnings) {
                Errors = errors,
                MissingRestyleKeys = missingRestyle,
                MissingHudKeys = missingHud,
                MissingModApiKeys = missingModApi,
                MissingModWorkaroundKeys = missingModWorkaround,
                MissingMainMenuBackgroundKeys = missingBackground,
                MissingCompatKeys = missingCompat,
                MissingFontKeys = missingFont,
                MissingCinematicKeys = missingCinematic,
                MissingVanillaFixKeys = missingVanillaFix,
                MissingChatKeys = missingChat,
                HasRetiredKeys = retired,
            };
        }
    }

    /// <summary>
    /// The file text with the UI font choice set (settings window): <paramref name="json"/> parsed (<see cref="Parse"/>), its
    /// <see cref="UixVanillaUiConfig.UiFontWeight"/> / <see cref="UixVanillaUiConfig.UiFontItalic"/> replaced and serialized again. A
    /// missing or blank file gives the defaults with the choice. Null when <paramref name="json"/> is not a JSON object (a malformed file
    /// is left for the user to fix; the choice then applies to the running session only).
    /// </summary>
    public static string? WithFontChoice(string? json, UixUiFontWeight weight, bool italic)
    {
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                using JsonDocument document = JsonDocument.Parse(json, DocumentOptions);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
                return null;
            }
        }
        UixVanillaUiConfig config = Parse(json).Config;
        return Serialize(config with { UiFontWeight = Enum.IsDefined(weight) ? weight : UixUiFontWeights.Default, UiFontItalic = italic });
    }

    /// <summary>The file text for <paramref name="config"/> (indented, every key).</summary>
    public static string Serialize(UixVanillaUiConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        // Same normalisation as Parse: sanitised, blanks dropped, duplicates (case-insensitive) removed, first wins.
        var mods = new JsonArray();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in config.HotbarIncompatibleMods ?? UixVanillaUiConfig.DefaultHotbarIncompatibleMods)
        {
            if (SanitizeModId(id) is { } clean && seen.Add(clean))
            {
                mods.Add(clean);
            }
        }
        var modes = new JsonObject();
        foreach (KeyValuePair<string, UixCompatMode> pair in config.CompatModes ?? new Dictionary<string, UixCompatMode>())
        {
            if (UixCompatFeatures.CanonicalModeKey(pair.Key) is { } feature && !modes.ContainsKey(feature))
            {
                modes[feature] = pair.Value.ToString();
            }
        }
        var owners = new JsonArray();
        var seenOwners = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string owner in config.CompatIgnoreOwners ?? Array.Empty<string>())
        {
            if (SanitizeOwner(owner) is { } clean && seenOwners.Add(clean))
            {
                owners.Add(clean);
            }
        }
        var incompatible = new JsonObject();
        foreach (KeyValuePair<string, IReadOnlyList<string>> pair in config.IncompatibleMods ?? UixCompatFeatures.DefaultIncompatibleMods)
        {
            if (UixCompatFeatures.Canonical(pair.Key) is not { } feature || incompatible.ContainsKey(feature))
            {
                continue;
            }
            var ids = new JsonArray();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in pair.Value ?? Array.Empty<string>())
            {
                if (SanitizeModId(id) is { } clean && seenIds.Add(clean))
                {
                    ids.Add(clean);
                }
            }
            incompatible[feature] = ids;
        }
        var obj = new JsonObject
        {
            [ReplaceContainerDialogKey] = config.ReplaceContainerDialog,
            [ReplaceHotbarKey] = config.ReplaceHotbar,
            [ReplaceWaypointDialogsKey] = config.ReplaceWaypointDialogs,
            [ReplaceWorldMapFrameKey] = config.ReplaceWorldMapFrame,
            [ReplaceTitleBarMovableMenuKey] = config.ReplaceTitleBarMovableMenu,
            [ReplaceMachineDialogsKey] = config.ReplaceMachineDialogs,
            [ReplaceSelectorDialogsKey] = config.ReplaceSelectorDialogs,
            [ReplaceInventoryDialogKey] = config.ReplaceInventoryDialog,
            [ReplaceCharacterDialogKey] = config.ReplaceCharacterDialog,
            [ReplaceDeathScreenKey] = config.ReplaceDeathScreen,
            [ReplaceCharacterStatsPanelKey] = config.ReplaceCharacterStatsPanel,
            [ReplaceSettingsWindowKey] = config.ReplaceSettingsWindow,
            [ReplaceTextInputDialogsKey] = config.ReplaceTextInputDialogs,
            [ReplaceBookDialogsKey] = config.ReplaceBookDialogs,
            [ReplaceJournalDialogKey] = config.ReplaceJournalDialog,
            [ReplaceConfirmDialogKey] = config.ReplaceConfirmDialog,
            [ReplaceHandbookDialogKey] = config.ReplaceHandbookDialog,
            [ReplaceCharacterCreationKey] = config.ReplaceCharacterCreation,
            [ReplaceNpcDialogueKey] = config.ReplaceNpcDialogue,
            [ReplaceSystemDialogsKey] = config.ReplaceSystemDialogs,
            [ReplaceTraderDialogsKey] = config.ReplaceTraderDialogs,
            [ReplaceChatDialogKey] = config.ReplaceChatDialog,
            [ReplaceCreativeInventoryKey] = config.ReplaceCreativeInventory,
            [ReplaceCreativeToolDialogsKey] = config.ReplaceCreativeToolDialogs,
            [RouteEscapeToPopupsKey] = config.RouteEscapeToPopups,
            [ReplaceJsonDialogsKey] = config.ReplaceJsonDialogs,
            [ShowNutritionBarKey] = config.ShowNutritionBar,
            [MergeEnvironmentPanelKey] = config.MergeEnvironmentPanel,
            [ReplaceMainMenuKey] = config.ReplaceMainMenu,
            [ReplaceMainMenuWorldsKey] = config.ReplaceMainMenuWorlds,
            [ReplaceMainMenuSettingsKey] = config.ReplaceMainMenuSettings,
            [RestyleBetterModsScreenKey] = config.RestyleBetterModsScreen,
            [RestyleLoadingScreensKey] = config.RestyleLoadingScreens,
            [RestylePauseMenuKey] = config.RestylePauseMenu,
            [CustomizePlaystyleAsDialogKey] = config.CustomizePlaystyleAsDialog,
            [ShowMovieCreditsKey] = config.ShowMovieCredits,
            [ReplaceMainMenuWorldEditKey] = config.ReplaceMainMenuWorldEdit,
            [QuickReturnHomeKey] = config.QuickReturnHome,
            [ShowHomeLayerBehindScreensKey] = config.ShowHomeLayerBehindScreens,
            [ReplaceMainMenuConfirmKey] = config.ReplaceMainMenuConfirm,
            [ReplaceMainMenuMessageKey] = config.ReplaceMainMenuMessage,
            [ReplaceMainMenuModDownloadsKey] = config.ReplaceMainMenuModDownloads,
            [ReplaceMainMenuLoginUpdateKey] = config.ReplaceMainMenuLoginUpdate,
            [ReplaceMainMenuServerDashboardKey] = config.ReplaceMainMenuServerDashboard,
            [RestyleMainMenuDevLogKey] = config.RestyleMainMenuDevLog,
            [SkinEvenBetterHandbookKey] = config.SkinEvenBetterHandbook,
            [RestyleBetterModsIconButtonsKey] = config.RestyleBetterModsIconButtons,
            [RestyleBetterModsLicenseKey] = config.RestyleBetterModsLicense,
            [RestyleBetterModsInstallQueueKey] = config.RestyleBetterModsInstallQueue,
            [RestyleBetterModsLogKey] = config.RestyleBetterModsLog,
            [RestyleBetterModsProgressKey] = config.RestyleBetterModsProgress,
            [RestyleBetterModsToastsKey] = config.RestyleBetterModsToasts,
            [RestyleBetterModsLicenseDialogKey] = config.RestyleBetterModsLicenseDialog,
            [RestyleBetterModsOpenPageDialogKey] = config.RestyleBetterModsOpenPageDialog,
            [RestyleBetterModsPerformanceDialogKey] = config.RestyleBetterModsPerformanceDialog,
            [RestyleBetterModsProfilesDialogKey] = config.RestyleBetterModsProfilesDialog,
            [RestyleBetterModsBrowserDialogKey] = config.RestyleBetterModsBrowserDialog,
            [RestyleBetterModsConfigDialogKey] = config.RestyleBetterModsConfigDialog,
            [RestyleScrollbarsKey] = config.RestyleScrollbars,
            [RestyleSlotTintsKey] = config.RestyleSlotTints,
            [RestyleInsetsKey] = config.RestyleInsets,
            [RestyleSwitchesKey] = config.RestyleSwitches,
            [RestyleDialogBackgroundsKey] = config.RestyleDialogBackgrounds,
            [RestyleGameOverlaysKey] = config.RestyleGameOverlays,
            [RestyleStatbarsKey] = config.RestyleStatbars,
            [RestyleItemTooltipsKey] = config.RestyleItemTooltips,
            [RestyleKeyHintsKey] = config.RestyleKeyHints,
            [HideVanillaFocusOverlayKey] = config.HideVanillaFocusOverlay,
            [RestyleBlockInfoHudKey] = config.RestyleBlockInfoHud,
            [RestyleTutorialHudKey] = config.RestyleTutorialHud,
            [RestyleBossBarLabelKey] = config.RestyleBossBarLabel,
            [RestyleDevToolDialogsKey] = config.RestyleDevToolDialogs,
            [RestyleTextButtonsKey] = config.RestyleTextButtons,
            [RestyleSlidersKey] = config.RestyleSliders,
            [RestyleDropDownsKey] = config.RestyleDropDowns,
            [RestyleToggleButtonsKey] = config.RestyleToggleButtons,
            [RestyleTextInputsKey] = config.RestyleTextInputs,
            [RestyleSlotGridsKey] = config.RestyleSlotGrids,
            [ReplaceIngameErrorKey] = config.ReplaceIngameError,
            [ReplaceIngameDiscoveryKey] = config.ReplaceIngameDiscovery,
            [MoveBlockInfoHudKey] = config.MoveBlockInfoHud,
            [MoveToolModeIconKey] = config.MoveToolModeIcon,
            [MoveHeldItemNameKey] = config.MoveHeldItemName,
            [AllowModToastsKey] = config.AllowModToasts,
            [FixGourmandSummaryAlignmentKey] = config.FixGourmandSummaryAlignment,
            [BridgeHydrateOrDiedrateStatsKey] = config.BridgeHydrateOrDiedrateStats,
            [SettingsModTabsPageKey] = config.SettingsModTabsPage,
            [SettingsNativeModTabsKey] = config.SettingsNativeModTabs,
            [HostForeignCharacterTabKey] = config.HostForeignCharacterTab,
            [ReplaceMixingBowlDialogKey] = config.ReplaceMixingBowlDialog,
            [ReplaceCombatOverhaulCharacterTabKey] = config.ReplaceCombatOverhaulCharacterTab,
            [ReplaceCombatOverhaulArmorTabKey] = config.ReplaceCombatOverhaulArmorTab,
            [RestyleHydrateOrDiedrateDeficitBarKey] = config.RestyleHydrateOrDiedrateDeficitBar,
            [FixOverhaulLibUnpatchAllKey] = config.FixOverhaulLibUnpatchAll,
            [CinematicHudFadeKey] = config.CinematicHudFade,
            [CinematicChatFadeKey] = config.CinematicChatFade,
            [CinematicTitleCardsKey] = config.CinematicTitleCards,
            [CinematicWelcomeTextKey] = config.CinematicWelcomeText,
            [CinematicFadeTransitionsKey] = config.CinematicFadeTransitions,
            [CinematicLetterboxKey] = config.CinematicLetterbox,
            [CinematicHudIdleSecondsKey] = SanitizeNumber(config.CinematicHudIdleSeconds, UixCinematicHudSettings.DefaultIdleDelaySeconds,
                UixCinematicHudSettings.MinIdleDelaySeconds, UixCinematicHudSettings.MaxIdleDelaySeconds),
            [CinematicHudHealthCriticalKey] = SanitizeNumber(config.CinematicHudHealthCritical,
                UixCinematicHudSettings.DefaultHealthCriticalFraction, 0f, 1f),
            [CinematicHudSatietyCriticalKey] = SanitizeNumber(config.CinematicHudSatietyCritical,
                UixCinematicHudSettings.DefaultSatietyCriticalFraction, 0f, 1f),
            [CoalesceCraftingGridMatchingKey] = config.CoalesceCraftingGridMatching,
            [CapMainMenuGcCatchUpKey] = config.CapMainMenuGcCatchUp,
            [ChatCopyKey] = config.ChatCopy,
            [ChatCopyHistoryMaxKey] = UixChatCopy.ClampHistoryMax(config.ChatCopyHistoryMax),
            [HotbarIncompatibleModsKey] = mods,
            [AnimatedMainMenuBackgroundKey] = config.AnimatedMainMenuBackground,
            [MainMenuBackgroundMotionKey] = config.MainMenuBackgroundMotion,
            [MainMenuBackgroundParticlesKey] = config.MainMenuBackgroundParticles,
            [MainMenuBackgroundFileKey] = UixMainMenuBackground.SanitizeFileName(config.MainMenuBackgroundFile) ?? "",
            [UiFontWeightKey] = UixUiFontWeights.Name(Enum.IsDefined(config.UiFontWeight) ? config.UiFontWeight : UixUiFontWeights.Default),
            [UiFontItalicKey] = config.UiFontItalic,
            [LanguageFontsKey] = config.LanguageFonts,
            [ArabicTextKey] = config.ArabicText,
            [CompatModesKey] = modes,
            [CompatIgnoreOwnersKey] = owners,
            [IncompatibleModsKey] = incompatible,
        };
        return obj.ToJsonString(WriteOptions);
    }

    /// <summary>Whether <paramref name="key"/> names a known setting (case-insensitive).</summary>
    public static bool IsKnownKey(string? key)
    {
        if (key is null)
        {
            return false;
        }
        foreach (string known in Keys)
        {
            if (string.Equals(known, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (string known in RestyleKeys)
        {
            if (string.Equals(known, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (string known in HudKeys)
        {
            if (string.Equals(known, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (string known in ModApiKeys)
        {
            if (string.Equals(known, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (string known in ModWorkaroundKeys)
        {
            if (string.Equals(known, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (string known in MainMenuBackgroundKeys)
        {
            if (string.Equals(known, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (string known in CompatKeys)
        {
            if (string.Equals(known, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (string known in FontKeys)
        {
            if (string.Equals(known, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (string known in CinematicKeys)
        {
            if (string.Equals(known, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (string known in VanillaFixKeys)
        {
            if (string.Equals(known, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        foreach (string known in ChatKeys)
        {
            if (string.Equals(known, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return string.Equals(HotbarIncompatibleModsKey, key, StringComparison.OrdinalIgnoreCase)
            || string.Equals(MainMenuBackgroundFileKey, key, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// <paramref name="map"/> with <paramref name="feature"/>'s <see cref="UixCompatFeatures.DefaultIncompatibleMods"/> entry added when
    /// it has no entry for that feature (case-insensitive) and the feature has a default; otherwise <paramref name="map"/> unchanged.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> WithDefaultEntry(
        IReadOnlyDictionary<string, IReadOnlyList<string>>? map, string feature)
    {
        IReadOnlyDictionary<string, IReadOnlyList<string>> source = map ?? UixCompatFeatures.DefaultIncompatibleMods;
        if (!UixCompatFeatures.DefaultIncompatibleMods.TryGetValue(feature, out IReadOnlyList<string>? defaults)
            || source.Keys.Any(k => string.Equals(k, feature, StringComparison.OrdinalIgnoreCase)))
        {
            return source;
        }
        var merged = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, IReadOnlyList<string>> pair in source)
        {
            merged[pair.Key] = pair.Value;
        }
        merged[feature] = defaults;
        return new System.Collections.ObjectModel.ReadOnlyDictionary<string, IReadOnlyList<string>>(merged);
    }

    /// <summary>Whether <paramref name="key"/> is a <see cref="RetiredKeys"/> entry (case-insensitive).</summary>
    public static bool IsRetiredKey(string? key)
    {
        if (key is null)
        {
            return false;
        }
        foreach (string retired in RetiredKeys)
        {
            if (string.Equals(retired, key, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>A numeric setting as written: <paramref name="fallback"/> when not finite, else clamped to [min, max].</summary>
    public static float SanitizeNumber(float value, float fallback, float min, float max)
        => float.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;

    /// <summary>A Harmony id trimmed (case kept); null when blank.</summary>
    public static string? SanitizeOwner(string? owner) => string.IsNullOrWhiteSpace(owner) ? null : owner.Trim();

    private static IReadOnlyDictionary<string, UixCompatMode> Freeze(Dictionary<string, UixCompatMode> modes)
        => new System.Collections.ObjectModel.ReadOnlyDictionary<string, UixCompatMode>(modes);

    /// <summary>A mod id trimmed and lower-cased; null when blank.</summary>
    public static string? SanitizeModId(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }
        return id.Trim().ToLowerInvariant();
    }

    private static bool TryReadBool(JsonElement node, out bool value, out bool lenient)
    {
        value = false;
        lenient = false;
        switch (node.ValueKind)
        {
            case JsonValueKind.True:
                value = true;
                return true;
            case JsonValueKind.False:
                value = false;
                return true;
            case JsonValueKind.String when bool.TryParse(node.GetString()?.Trim(), out bool parsed):
                value = parsed;
                lenient = true;
                return true;
            default:
                return false;
        }
    }
}
