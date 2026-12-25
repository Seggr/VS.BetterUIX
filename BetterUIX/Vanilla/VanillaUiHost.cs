using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Compat;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// Owns the Harmony patches that replace vanilla UI with BetterUIX UI (one patch per replaced piece, each behind a
/// <see cref="UixVanillaUiConfig"/> switch). Every patch is applied through <see cref="TryPatch"/>: a failure is
/// logged as a warning and leaves that piece vanilla. All patches use the unique Harmony id <see cref="HarmonyId"/>;
/// <see cref="Dispose"/> removes exactly the patch entries (original + patch method) this host's apply steps added, never other mods'
/// patches and never the main menu's patches of the same id (<see cref="MainMenu.MainMenuHost"/>: process lifetime, and the Mods
/// screen's shared patches on the dialog background, inset, text button, switch and scrollbar draws, which the in-game restyle patches
/// too; disposal runs on every return to the main menu, where those must stay). See <see cref="VanillaUiPatching.Unpatch"/>
/// (TODO-0295: it used to unpatch every patch of the id from those methods).
/// Static patch code reaches the session through <see cref="Current"/>.
/// </summary>
internal sealed class VanillaUiHost : IDisposable
{
    public const string HarmonyId = "betteruix.vanilla";

    /// <summary>The exact patch entries this host's apply steps added (what <see cref="Dispose"/> removes).</summary>
    private readonly List<OwnedPatch> ownedPatches = new();
    private readonly List<string> applied = new();
    private Harmony? harmony;
    private bool disposed;

    /// <summary>Whether this host holds the shared focus-overlay prefix (<see cref="FocusOverlayPatch"/>; not in the patched list).</summary>
    private bool focusOverlayHeld;

    private bool levelFinalizeSubscribed;

    private VanillaUiHost(ICoreClientAPI api, ILogger logger, UixVanillaUiConfig config)
    {
        Api = api;
        Logger = logger;
        Config = config;
        Compat = new VanillaCompat(api, logger, config);
    }

    /// <summary>The running host, or null outside a client session.</summary>
    public static VanillaUiHost? Current { get; private set; }

    public ICoreClientAPI Api { get; }

    public ILogger Logger { get; }

    public UixVanillaUiConfig Config { get; }

    /// <summary>Yield mode: which features apply and which forfeit to vanilla + another mod (see <see cref="VanillaCompat"/>).</summary>
    public VanillaCompat Compat { get; }

    /// <summary>
    /// Whether <paramref name="feature"/> (<see cref="UixCompatFeatures"/>) must behave like vanilla now: yielded to another mod,
    /// disabled or no-op. Cached (render-path safe). False without a host (callers gate on the host anyway).
    /// </summary>
    public static bool ShouldYield(string feature) => Current?.Compat.Yields(feature) ?? false;

    /// <summary>Like <see cref="ShouldYield"/>, re-evaluated now for a dialog feature: call once per dialog open / compose.</summary>
    public static bool ShouldYieldOnOpen(string feature) => Current?.Compat.YieldsOnOpen(feature) ?? false;

    /// <summary>Adds the methods whose foreign patches decide <paramref name="feature"/> (from a patch's Apply, during the host start).</summary>
    public static void AddCompatTargets(string feature, UixTargetRole role, params MethodBase?[] methods)
        => Current?.Compat.AddTargets(feature, role, methods);

    /// <summary>Adds a source of foreign non-Harmony hooks (event handlers) for <paramref name="feature"/> (see <see cref="VanillaCompat.AddHookSource"/>).</summary>
    public static void AddCompatHookSource(string feature, Func<IEnumerable<UixForeignPatch>> source)
        => Current?.Compat.AddHookSource(feature, source);

    /// <summary>Adds a source of foreign hooks <paramref name="feature"/> reproduces itself (see <see cref="VanillaCompat.AddHonouredSource"/>).</summary>
    public static void AddCompatHonouredSource(string feature, Func<IEnumerable<UixHonouredHook>> source)
        => Current?.Compat.AddHonouredSource(feature, source);

    /// <summary>Drops the feature's cached compat decision (see <see cref="VanillaCompat.Invalidate"/>).</summary>
    public static void InvalidateCompat(string feature) => Current?.Compat.Invalidate(feature);

    /// <summary>The feature's patch is in place but does nothing (a transpiler found no matching IL): reported as no-op.</summary>
    public static void MarkCompatNoOp(string feature, string reason) => Current?.Compat.MarkNoOp(feature, reason);

    /// <summary>Names of the patches that were applied (for logs / diagnostics).</summary>
    public IReadOnlyList<string> AppliedPatches => applied;

    /// <summary>Creates the host (disposing any previous one), makes it <see cref="Current"/> and applies the enabled patches.</summary>
    public static VanillaUiHost Start(ICoreClientAPI api, ILogger logger, UixVanillaUiConfig config)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(config);
        Current?.Dispose();
        var host = new VanillaUiHost(api, logger, config);
        Current = host;
        // World join: every mod has started and applied its patches; render-path features are decided here.
        api.Event.LevelFinalize += host.OnLevelFinalize;
        host.levelFinalizeSubscribed = true;

        if (host.Feature(UixCompatFeatures.ReplaceContainerDialog, config.ReplaceContainerDialog))
        {
            host.TryPatch(ContainerDialogPatch.Name, ContainerDialogPatch.Apply, UixCompatFeatures.ReplaceContainerDialog);
        }
        if (host.Feature(UixCompatFeatures.ReplaceCreatureContents, config.ReplaceContainerDialog))
        {
            host.TryPatch(MachineDialogPatch.CreatureName, MachineDialogPatch.ApplyCreature, UixCompatFeatures.ReplaceCreatureContents);
        }
        // HotbarIncompatibleMods (and IncompatibleMods.ReplaceHotbar) are checked by the feature: an enabled one skips the patch.
        if (host.Feature(UixCompatFeatures.ReplaceHotbar, config.ReplaceHotbar, renderPath: true))
        {
            host.TryPatch(HotbarPatch.Name, HotbarPatch.Apply, UixCompatFeatures.ReplaceHotbar);
        }
        if (host.Feature(UixCompatFeatures.ReplaceAddWaypointDialog, config.ReplaceWaypointDialogs))
        {
            host.TryPatch(WaypointDialogPatch.AddName, WaypointDialogPatch.ApplyAdd, UixCompatFeatures.ReplaceAddWaypointDialog);
        }
        if (host.Feature(UixCompatFeatures.ReplaceEditWaypointDialog, config.ReplaceWaypointDialogs))
        {
            host.TryPatch(WaypointDialogPatch.EditName, WaypointDialogPatch.ApplyEdit, UixCompatFeatures.ReplaceEditWaypointDialog);
        }
        if (host.Feature(UixCompatFeatures.ReplaceWorldMapFrame, config.ReplaceWorldMapFrame))
        {
            const string map = UixCompatFeatures.ReplaceWorldMapFrame;
            host.TryPatchMany(WorldMapFramePatch.Name, WorldMapFramePatch.Apply, map);
            host.TryPatch(WorldMapSizePatch.Name, WorldMapSizePatch.Apply, map);
            // The in-map ore filter lives in the sidebar: only with the sidebar.
            if (host.TryPatchMany(WorldMapSidebarPatch.Name, WorldMapSidebarPatch.Apply, map))
            {
                host.TryPatch(WorldMapProspectingPatch.Name, WorldMapProspectingPatch.Apply, map);
            }
        }
        if (config.ReplaceTitleBarMovableMenu)
        {
            host.TryPatchMany(TitleBarMovablePatch.Name, TitleBarMovablePatch.Apply);
        }
        // Always answered (0 when the switch is off or its patch failed), so a caller can tell "BetterUIX, nothing reserved" from "no BetterUIX".
        TitleBarMovablePatch.RegisterReserveQuery(host);
        if (host.Feature(UixCompatFeatures.ReplaceQuernDialog, config.ReplaceMachineDialogs))
        {
            host.TryPatch(MachineDialogPatch.QuernName, MachineDialogPatch.ApplyQuern, UixCompatFeatures.ReplaceQuernDialog);
        }
        if (host.Feature(UixCompatFeatures.ReplaceBarrelDialog, config.ReplaceMachineDialogs))
        {
            host.TryPatch(MachineDialogPatch.BarrelName, MachineDialogPatch.ApplyBarrel, UixCompatFeatures.ReplaceBarrelDialog);
        }
        if (host.Feature(UixCompatFeatures.ReplaceFirepitDialog, config.ReplaceMachineDialogs))
        {
            host.TryPatch(MachineDialogPatch.FirepitName, MachineDialogPatch.ApplyFirepit, UixCompatFeatures.ReplaceFirepitDialog);
        }
        if (host.Feature(UixCompatFeatures.ReplaceToolModeDialog, config.ReplaceSelectorDialogs))
        {
            host.TryPatch(SelectorDialogPatch.ToolModeName, SelectorDialogPatch.ApplyToolMode, UixCompatFeatures.ReplaceToolModeDialog);
        }
        if (host.Feature(UixCompatFeatures.ReplaceRecipeSelectorDialog, config.ReplaceSelectorDialogs))
        {
            host.TryPatch(SelectorDialogPatch.RecipeSelectorName, SelectorDialogPatch.ApplyRecipeSelector, UixCompatFeatures.ReplaceRecipeSelectorDialog);
        }
        if (host.Feature(UixCompatFeatures.ReplaceInventoryDialog, config.ReplaceInventoryDialog))
        {
            host.TryPatch(CoreWindowPatch.InventoryName, CoreWindowPatch.ApplyInventory, UixCompatFeatures.ReplaceInventoryDialog);
        }
        // The stats drawer and the environment strip attach to the BetterUIX character window: only when it is patched.
        bool characterWindow = host.Feature(UixCompatFeatures.ReplaceCharacterDialog, config.ReplaceCharacterDialog);
        if (characterWindow)
        {
            host.TryPatch(CoreWindowPatch.CharacterName, CoreWindowPatch.ApplyCharacter, UixCompatFeatures.ReplaceCharacterDialog);
        }
        if (host.Feature(UixCompatFeatures.ReplaceDeathScreen, config.ReplaceDeathScreen))
        {
            host.TryPatch(CoreWindowPatch.DeathScreenName, CoreWindowPatch.ApplyDeathScreen, UixCompatFeatures.ReplaceDeathScreen);
        }
        if (characterWindow && host.Feature(UixCompatFeatures.ReplaceCharacterStatsPanel, config.ReplaceCharacterStatsPanel))
        {
            // The drawer attaches to the BetterUIX character window: only with it.
            host.TryPatch(CharacterStatsDrawerPatch.Name, CharacterStatsDrawerPatch.Apply, UixCompatFeatures.ReplaceCharacterStatsPanel);
        }
        if (host.Feature(UixCompatFeatures.ReplaceSettingsWindow, config.ReplaceSettingsWindow))
        {
            // In-game host only (the escape menu); the main-menu settings screen stays vanilla.
            host.TryPatchMany(SettingsWindowPatch.Name, SettingsWindowPatch.Apply, UixCompatFeatures.ReplaceSettingsWindow);
        }
        host.DialogFeature(UixCompatFeatures.ReplaceTextInputDialog, config.ReplaceTextInputDialogs, TextDialogPatch.TextInputName,
            TextDialogPatch.ApplyTextInput);
        host.DialogFeature(UixCompatFeatures.ReplaceSignPostDialog, config.ReplaceTextInputDialogs, TextDialogPatch.SignPostName,
            TextDialogPatch.ApplySignPost);
        host.DialogFeature(UixCompatFeatures.ReplaceReadonlyBookDialog, config.ReplaceBookDialogs, TextDialogPatch.ReadonlyBookName,
            TextDialogPatch.ApplyReadonlyBook);
        host.DialogFeature(UixCompatFeatures.ReplaceEditableBookDialog, config.ReplaceBookDialogs, TextDialogPatch.EditableBookName,
            TextDialogPatch.ApplyEditableBook);
        host.DialogFeature(UixCompatFeatures.ReplaceJournalDialog, config.ReplaceJournalDialog, TextDialogPatch.JournalName,
            TextDialogPatch.ApplyJournal);
        host.DialogFeature(UixCompatFeatures.ReplaceConfirmDialog, config.ReplaceConfirmDialog, TextDialogPatch.ConfirmName,
            TextDialogPatch.ApplyConfirm);
        if (host.Feature(UixCompatFeatures.ReplaceHandbookDialog, config.ReplaceHandbookDialog))
        {
            host.TryPatchMany(HandbookDialogPatch.Name, HandbookDialogPatch.Apply, UixCompatFeatures.ReplaceHandbookDialog);
        }
        host.DialogFeature(UixCompatFeatures.ReplaceCharacterCreation, config.ReplaceCharacterCreation, CharacterCreationPatch.Name,
            CharacterCreationPatch.Apply);
        if (host.Feature(UixCompatFeatures.ReplaceNpcDialogue, config.ReplaceNpcDialogue))
        {
            host.TryPatchMany(NpcDialoguePatch.Name, NpcDialoguePatch.Apply, UixCompatFeatures.ReplaceNpcDialogue);
        }
        host.DialogFeature(UixCompatFeatures.ReplaceFirstLaunchDialog, config.ReplaceSystemDialogs, SystemDialogPatch.FirstLaunchName,
            SystemDialogPatch.ApplyFirstLaunch);
        host.DialogFeature(UixCompatFeatures.ReplaceStoryGenFailedDialog, config.ReplaceSystemDialogs, SystemDialogPatch.StoryGenFailedName,
            SystemDialogPatch.ApplyStoryGenFailed);
        host.DialogFeature(UixCompatFeatures.ReplaceConfirmRemappingDialog, config.ReplaceSystemDialogs, SystemDialogPatch.ConfirmRemappingName,
            SystemDialogPatch.ApplyConfirmRemapping);
        host.DialogFeature(UixCompatFeatures.ReplaceLogViewerDialog, config.ReplaceSystemDialogs, SystemDialogPatch.LogViewerName,
            SystemDialogPatch.ApplyLogViewer);
        host.DialogFeature(UixCompatFeatures.ReplaceDisconnectedHud, config.ReplaceSystemDialogs, SystemDialogPatch.DisconnectedName,
            SystemDialogPatch.ApplyDisconnected);
        host.DialogFeature(UixCompatFeatures.ReplaceTraderDialog, config.ReplaceTraderDialogs, TraderDialogPatch.TraderName,
            TraderDialogPatch.ApplyTrader);
        host.DialogFeature(UixCompatFeatures.ReplaceAuctionPurchaseDialog, config.ReplaceTraderDialogs, TraderDialogPatch.ConfirmName,
            TraderDialogPatch.ApplyConfirm);
        host.DialogFeature(UixCompatFeatures.ReplaceCreateAuctionDialog, config.ReplaceTraderDialogs, TraderDialogPatch.CreateName,
            TraderDialogPatch.ApplyCreate);
        // Composed in the chat's constructor before mods start: converted by a deferred recompose at world join (see ChatDialogPatch).
        if (host.DialogFeature(UixCompatFeatures.ReplaceChatDialog, config.ReplaceChatDialog, ChatDialogPatch.Name, ChatDialogPatch.Apply))
        {
            ChatDialogPatch.ScheduleDeferredConversion(api);
            // Chat copy: its own chat log starts now (mod load), so lines that arrive before the chat is converted are kept too.
            ChatCopyFeature.Start(api, config);
        }
        if (host.Feature(UixCompatFeatures.ReplaceCreativeInventory, config.ReplaceCreativeInventory))
        {
            host.TryPatch(CreativeInventoryPatch.Name, CreativeInventoryPatch.Apply, UixCompatFeatures.ReplaceCreativeInventory);
        }
        bool tools = config.ReplaceCreativeToolDialogs;
        host.DialogFeature(UixCompatFeatures.ReplaceCommandBlockDialog, tools, CreativeToolDialogPatch.CommandName, CreativeToolDialogPatch.ApplyCommand);
        host.DialogFeature(UixCompatFeatures.ReplaceConditionalBlockDialog, tools, CreativeToolDialogPatch.ConditionalName,
            CreativeToolDialogPatch.ApplyConditional);
        host.DialogFeature(UixCompatFeatures.ReplaceTickerBlockDialog, tools, CreativeToolDialogPatch.TickerName, CreativeToolDialogPatch.ApplyTicker);
        host.DialogFeature(UixCompatFeatures.ReplaceLootRandomizerDialog, tools, CreativeToolDialogPatch.LootRandomizerName,
            CreativeToolDialogPatch.ApplyLootRandomizer);
        host.DialogFeature(UixCompatFeatures.ReplaceStackRandomizerDialog, tools, CreativeToolDialogPatch.StackRandomizerName,
            CreativeToolDialogPatch.ApplyStackRandomizer);
        host.DialogFeature(UixCompatFeatures.ReplaceTiledDungeonDialog, tools, CreativeToolDialogPatch.TiledDungeonName,
            CreativeToolDialogPatch.ApplyTiledDungeon);
        host.DialogFeature(UixCompatFeatures.ReplaceMacroEditorDialog, tools, CreativeToolDialogPatch.MacroEditorName,
            CreativeToolDialogPatch.ApplyMacroEditor);
        // VSCreativeMod (WorldEdit): types resolved by name; skipped silently when the mod is not loaded (reported as no-op).
        host.DialogFeature(UixCompatFeatures.ReplaceScrollToolModeDialog, tools, CreativeToolDialogPatch.ScrollToolModeName,
            CreativeToolDialogPatch.ApplyScrollToolMode);
        host.DialogFeature(UixCompatFeatures.ReplaceConfirmAcceptFileDialog, tools, CreativeToolDialogPatch.ConfirmAcceptFileName,
            CreativeToolDialogPatch.ApplyConfirmAcceptFile);
        host.DialogFeature(UixCompatFeatures.ReplaceSpawnerDialog, tools, SpawnerDialogPatch.Name, SpawnerDialogPatch.Apply);
        if (host.Feature(UixCompatFeatures.RouteEscapeToPopups, config.RouteEscapeToPopups))
        {
            // Escape closes an open BetterUIX popup (dropdown in a converted vanilla dialog) instead of the dialogs (TODO-0150); it only
            // acts while a BetterUIX popup is open.
            host.TryPatch(EscapeRoutingPatch.Name, EscapeRoutingPatch.Apply, UixCompatFeatures.RouteEscapeToPopups);
        }
        if (host.Feature(UixCompatFeatures.ReplaceJsonDialogs, config.ReplaceJsonDialogs))
        {
            // GuiJsonDialog (teleporter manager, WorldEdit panels): replacing prefix on ComposeDialog for allow-listed dialog codes.
            host.TryPatch(JsonDialogPatch.Name, JsonDialogPatch.Apply, UixCompatFeatures.ReplaceJsonDialogs);
        }
        if (config.ShowNutritionBar)
        {
            // Thin stacked food-category bar under the satiety stat bar (postfix on HudStatbar.OnRenderGUI; bounds never move).
            host.TryPatch(NutritionBarPatch.Name, NutritionBarPatch.Apply);
        }
        if (characterWindow && host.Feature(UixCompatFeatures.MergeEnvironmentPanel, config.MergeEnvironmentPanel))
        {
            // The environment strip lives in the BetterUIX character window: only with it.
            host.TryPatch(CharacterEnvironmentPatch.Name, CharacterEnvironmentPatch.Apply, UixCompatFeatures.MergeEnvironmentPanel);
        }
        if (config.RestylePauseMenu)
        {
            // The escape menu repainted in place (postfixes on EscapeMenuHome / RequireConfirm); not gated on BetterMods.
            host.TryPatchMany(PauseMenuPatch.Name, PauseMenuPatch.Apply);
        }

        // Tier B: global restyle of legacy vanilla elements in every unconverted vanilla / mod window (one switch each).
        if (host.Feature(UixCompatFeatures.RestyleScrollbars, config.RestyleScrollbars, renderPath: true))
        {
            host.TryPatchMany(LegacyScrollbarPatch.Name, LegacyScrollbarPatch.Apply, UixCompatFeatures.RestyleScrollbars);
        }
        if (host.Feature(UixCompatFeatures.RestyleSlotTints, config.RestyleSlotTints, renderPath: true))
        {
            host.TryPatch(LegacySlotTintPatch.Name, LegacySlotTintPatch.Apply, UixCompatFeatures.RestyleSlotTints);
        }
        if (host.Feature(UixCompatFeatures.RestyleInsets, config.RestyleInsets, renderPath: true))
        {
            host.TryPatch(LegacyInsetPatch.Name, LegacyInsetPatch.Apply, UixCompatFeatures.RestyleInsets);
        }
        if (config.RestyleSwitches)
        {
            host.TryPatchMany(LegacySwitchPatch.Name, LegacySwitchPatch.Apply);
        }
        if (host.Feature(UixCompatFeatures.RestyleDialogBackgrounds, config.RestyleDialogBackgrounds, renderPath: true))
        {
            host.TryPatch(LegacyDialogBackgroundPatch.Name, LegacyDialogBackgroundPatch.Apply, UixCompatFeatures.RestyleDialogBackgrounds);
        }
        if (host.Feature(UixCompatFeatures.RestyleGameOverlays, config.RestyleGameOverlays, renderPath: true))
        {
            host.TryPatch(LegacyGameOverlayPatch.Name, LegacyGameOverlayPatch.Apply, UixCompatFeatures.RestyleGameOverlays);
        }
        if (host.Feature(UixCompatFeatures.RestyleStatbars, config.RestyleStatbars, renderPath: true))
        {
            host.TryPatch(LegacyStatbarPatch.Name, LegacyStatbarPatch.Apply, UixCompatFeatures.RestyleStatbars);
        }
        if (host.Feature(UixCompatFeatures.RestyleItemTooltips, config.RestyleItemTooltips, renderPath: true))
        {
            host.TryPatch(LegacyItemTooltipPatch.Name, LegacyItemTooltipPatch.Apply, UixCompatFeatures.RestyleItemTooltips);
        }
        // Two independent pieces: the chips (public API method) and the help-line pills (VintagestoryLib, own feature id).
        if (host.Feature(UixCompatFeatures.RestyleKeyHints, config.RestyleKeyHints, renderPath: true))
        {
            host.TryPatch(LegacyKeyHintPatch.Name, LegacyKeyHintPatch.Apply, UixCompatFeatures.RestyleKeyHints);
        }
        if (host.Feature(UixCompatFeatures.RestyleInteractionHelp, config.RestyleKeyHints, renderPath: true))
        {
            host.TryPatch(LegacyInteractionHelpPatch.Name, LegacyInteractionHelpPatch.Apply, UixCompatFeatures.RestyleInteractionHelp);
        }
        if (config.HideVanillaFocusOverlay && FocusOverlayPatch.Acquire(logger))
        {
            // Shared with the main-menu host (same id): held by reference count, removed by its own patch method only.
            host.focusOverlayHeld = true;
            host.applied.Add(FocusOverlayPatch.Name);
        }
        if (host.Feature(UixCompatFeatures.RestyleBlockInfoHud, config.RestyleBlockInfoHud, renderPath: true))
        {
            // The block / entity info HUD text (the panel is RestyleGameOverlays).
            host.TryPatch(BlockInfoHudPatch.Name, BlockInfoHudPatch.Apply, UixCompatFeatures.RestyleBlockInfoHud);
        }
        if (host.Feature(UixCompatFeatures.RestyleTutorialHud, config.RestyleTutorialHud))
        {
            // Tutorial HUD (survival HudTutorial): replacing prefix on loadHud (10 px inset, themed step text; TODO-0139).
            host.TryPatch(TutorialHudPatch.Name, TutorialHudPatch.Apply, UixCompatFeatures.RestyleTutorialHud);
        }
        if (config.RestyleBossBarLabel)
        {
            // The boss health bar name label (HudBosshealthBars, Survival): themed label font, re-applied after a theme change (TODO-0140).
            host.TryPatchMany(BossBarLabelPatch.Name, BossBarLabelPatch.Apply);
        }
        if (config.RestyleDevToolDialogs)
        {
            // Run 2 item d1: themed vertical tabs of the Transform / Block Hitbox editors (composer "transformeditor" only).
            host.TryPatch(DevToolTabsPatch.Name, DevToolTabsPatch.Apply);
        }
        if (config.RestyleTextButtons)
        {
            // TODO-0127. Coexists with the Mods screen's shared postfix on GuiElementTextButton.ComposeElements (own patch methods, owned
            // entries); buttons the Mods screen marks keep its look.
            host.TryPatchMany(LegacyTextButtonPatch.Name, LegacyTextButtonPatch.Apply);
        }
        if (config.RestyleSliders)
        {
            host.TryPatchMany(LegacySliderPatch.Name, LegacySliderPatch.Apply);
        }
        if (config.RestyleDropDowns)
        {
            host.TryPatchMany(LegacyDropDownPatch.Name, LegacyDropDownPatch.Apply);
        }
        if (config.RestyleToggleButtons)
        {
            host.TryPatchMany(LegacyToggleButtonPatch.Name, LegacyToggleButtonPatch.Apply);
        }
        if (config.RestyleTextInputs)
        {
            host.TryPatchMany(LegacyTextInputPatch.Name, LegacyTextInputPatch.Apply);
        }
        if (host.Feature(UixCompatFeatures.RestyleSlotGrids, config.RestyleSlotGrids, renderPath: true))
        {
            // Vanilla and mod slot grids drawn like UixItemSlotGrid (replacing prefix on GuiElementItemSlotGridBase.RenderInteractiveElements,
            // drawing only; subclasses with their own drawing and BetterUIX's grids are left alone).
            host.TryPatchMany(LegacySlotGridPatch.Name, LegacySlotGridPatch.Apply, UixCompatFeatures.RestyleSlotGrids);
        }

        // Per-HUD replacements (batch 2 HUD).
        if (config.ReplaceIngameError)
        {
            host.TryPatch(IngameErrorPatch.Name, IngameErrorPatch.Apply);
        }
        if (config.ReplaceIngameDiscovery)
        {
            host.TryPatchMany(IngameDiscoveryPatch.Name, IngameDiscoveryPatch.Apply);
        }

        // HUD placement (approved HUD layout mockup): block info above the gear, tool-mode icon at the crosshair, held-item name beside
        // the gear. Yield to FancyHUD / HUD UI (UixCompatFeatures.DefaultIncompatibleMods).
        if (host.Feature(UixCompatFeatures.MoveBlockInfoHud, config.MoveBlockInfoHud, renderPath: true))
        {
            host.TryPatchMany(BlockInfoHudPatch.Placement.Name, BlockInfoHudPatch.Placement.Apply, UixCompatFeatures.MoveBlockInfoHud);
        }
        if (host.Feature(UixCompatFeatures.MoveToolModeIcon, config.MoveToolModeIcon, renderPath: true))
        {
            host.TryPatch(ToolModeIconPatch.Name, ToolModeIconPatch.Apply, UixCompatFeatures.MoveToolModeIcon);
        }
        if (host.Feature(UixCompatFeatures.MoveHeldItemName, config.MoveHeldItemName, renderPath: true))
        {
            // No patch of its own: the BetterUIX hotbar (HotbarPatch, ReplaceHotbar) draws the popup; foreign patches on
            // HudHotbar.OnRenderGUI decide it like the hotbar's.
            Type? hudHotbar = AccessTools.TypeByName(HotbarPatch.HudHotbarTypeName);
            AddCompatTargets(UixCompatFeatures.MoveHeldItemName, UixTargetRole.Render,
                hudHotbar is null ? null : AccessTools.DeclaredMethod(hudHotbar, nameof(HudElement.OnRenderGUI), new[] { typeof(float) }));
        }

        if (config.CinematicHudFade)
        {
            // Cinematic mode, contextual HUD fade: the vitals and hotbar HUDs fade out when idle and the hotbar slides down with the vitals
            // following (prefix + finalizer on their OnRenderGUI and on HudHotbar.renderGear; the hotbar's translate sits in
            // HotbarPatch.RenderComposers; no replacing prefix), a per-frame ticker samples the triggers, peek hotkey betteruix-cinematic-peek.
            UixCinematicHudSettings cinematic = config.CinematicHudSettings();
            host.TryPatchMany(CinematicHudFadePatch.Name, (h, log) => CinematicHudFadePatch.Apply(h, log, api, cinematic));
        }

        if (config.CinematicChatFade)
        {
            // Cinematic mode, chat fade: the unfocused chat fades out into vanilla's timeout close instead of a hard cut (transpiler on the one
            // Color.W store + prefix + finalizer on HudDialogChat.OnRenderGUI, postfix on OnGuiOpened; no replacing prefix).
            UixCinematicHudSettings chatFade = config.CinematicHudSettings();
            host.TryPatchMany(CinematicChatFadePatch.Name, (h, log) => CinematicChatFadePatch.Apply(h, log, api, chatFade));
        }

        if (config.CinematicTitleCards)
        {
            // Cinematic mode, title cards (FEAT-0078): the welcome and the temporal storm messages as large fading title text (observing
            // prefix on ClientEventManager.TriggerNewServerChatLine only; every line still reaches the chat unchanged; the overlay is a
            // focus-less HUD dialog).
            bool welcomeText = config.CinematicWelcomeText;
            host.TryPatchMany(CinematicTitleCardPatch.Name, (h, log) => CinematicTitleCardPatch.Apply(h, log, api, welcomeText));
        }

        if (config.CinematicFadeTransitions || config.CinematicLetterbox || config.CinematicTitleCards)
        {
            // Cinematic mode, transitions and letterbox (FEAT-0077): fade from black on world entry, to black on death (drawn below the death
            // screen), from black on respawn; letterbox bars while sleeping, on the death screen and during the welcome card; the world-entry
            // intro the HUD and chat fades stay hidden through (title cards alone still run it). Observing prefix on GuiDialog.OnRenderGUI
            // (acts for GuiDialogDead only; no replacing prefix); drawn by the shared focus-less overlay HUD.
            bool fades = config.CinematicFadeTransitions;
            bool letterbox = config.CinematicLetterbox;
            bool titleCards = config.CinematicTitleCards;
            host.TryPatchMany(CinematicTransitionPatch.Name,
                (h, log) => CinematicTransitionPatch.Apply(h, log, api, fades, letterbox, titleCards));
        }

        // Vanilla fixes (not UI looks). VS 1.22.7 backport of VS 1.23's crafting grid batching: a left-drag split matches the grid's recipe
        // once per step instead of once per slot change (prefix + finalizer on GuiElementItemSlotGridBase.RedistributeStacks, skip-original
        // prefix on InventoryCraftingGrid.OnItemSlotModified, client thread only). Not applied on 1.23+ (native batching); yields to
        // itemsyncfixes (DefaultIncompatibleMods) and to foreign prefixes / transpilers on those two methods.
        if (host.Feature(UixCompatFeatures.CoalesceCraftingGridMatching, config.CoalesceCraftingGridMatching, renderPath: true))
        {
            host.TryPatchMany(CraftingGridBatchPatch.Name, CraftingGridBatchPatch.Apply, UixCompatFeatures.CoalesceCraftingGridMatching);
        }

        // Workarounds for other mods' bugs: each patched only while the offending mod is loaded (ModCompat rules).
        if (config.FixGourmandSummaryAlignment && ModCompat.IsActive(GourmandSummaryAlignmentPatch.GourmandModId))
        {
            // Gourmand 1.9.7: the character tab summary's value column misaligned at GUI scale != 1 (postfix on AddGourmandSummary).
            host.TryPatch(GourmandSummaryAlignmentPatch.Name, (h, log) => GourmandSummaryAlignmentPatch.Apply(h, log, api));
        }

        // Other mods' windows converted natively (not workarounds: the other mod does nothing wrong). Registered only while that mod is loaded.
        if (ModCompat.IsActive(UixMixingBowlCompat.ModId)
            && host.Feature(UixCompatFeatures.ReplaceMixingBowlDialog, config.ReplaceMixingBowlDialog))
        {
            // A Culinary Artillery 2.0.0-dev.33: its mixing bowl dialog as a BetterUIX window like the quern (postfix on its SetupDialog).
            host.TryPatch(MixingBowlDialogPatch.Name, MixingBowlDialogPatch.Apply, UixCompatFeatures.ReplaceMixingBowlDialog);
        }

        // Other mods' HUD elements restyled (not workarounds). TODO-0471: HydrateOrDiedrate 2.5.12's nutrition-deficit bar becomes a strip in the
        // top third of the restyled satiety bar (prefix on its element's render; LegacyStatbarPatch draws the split), so only with RestyleStatbars.
        if (config.RestyleHydrateOrDiedrateDeficitBar && config.RestyleStatbars && ModCompat.IsActive(UixHydrateOrDiedrateDeficit.ModId))
        {
            host.TryPatch(HydrateOrDiedrateDeficitStrip.Name, HydrateOrDiedrateDeficitStrip.Apply);
        }

        // BetterMods' license, open mod page and performance windows: the primary button and two text tones on top of the global restyles
        // (a key each, only with RestyleTextButtons; postfixes on their private Compose()).
        BetterModsDialogs.Register(host, config);
        // BetterMods' Mod Profiles, mod browser and config editor in a world.
        BetterModsIngame.Register(host, config);
        return host;
    }

    /// <summary>
    /// Registers a yield-mode feature (<see cref="VanillaCompat.Begin"/>): false when it is disabled or yields to an enabled
    /// incompatible mod (do not patch it). <paramref name="renderPath"/>: asked per element / frame (decision cached).
    /// </summary>
    public bool Feature(string feature, bool enabled, bool renderPath = false) => !disposed && Compat.Begin(feature, enabled, renderPath);

    /// <summary>
    /// A dialog feature in one step: registers <paramref name="feature"/> (<see cref="Feature"/>) and, when it is to be patched, applies
    /// <paramref name="apply"/> with the outcome recorded for the compat report. Returns whether the patch was applied.
    /// </summary>
    private bool DialogFeature(string feature, bool enabled, string name, System.Func<Harmony, ILogger, IReadOnlyList<MethodBase>?> apply)
        => Feature(feature, enabled) && TryPatchMany(name, apply, feature);

    /// <summary>
    /// The compat report: one line per yield-mode feature (applied / yielded to &lt;owner&gt;: reason / no-op / disabled), then the GuiStyle
    /// bridge (fields left to other mods). <paramref name="reevaluate"/>: re-evaluate every feature first.
    /// </summary>
    public List<string> CompatReport(bool reevaluate)
    {
        if (reevaluate)
        {
            Compat.EvaluateAll();
            ThemeHost.Current?.CheckGuiStyle();
        }
        List<string> lines = Compat.ReportLines();
        if (ThemeHost.Current is { } theme)
        {
            IReadOnlyList<string> fields = theme.YieldedGuiStyleFields;
            UixCompatDecision bridge = theme.GuiStyleMode == UixCompatMode.Off ? UixCompatDecision.Disabled
                : fields.Count == 0 ? UixCompatDecision.Applied
                : UixCompatDecision.Yield("another mod", "GuiStyle." + string.Join(", GuiStyle.", fields) + " left to it");
            lines.Add(bridge.Line(UixCompatFeatures.GuiStyleBridge));
        }
        return lines;
    }

    /// <summary>World join: every mod has started and patched. Re-evaluates every feature and logs the report.</summary>
    private void OnLevelFinalize()
    {
        if (disposed)
        {
            return;
        }
        try
        {
            foreach (string line in CompatReport(reevaluate: true))
            {
                Logger.Notification("[BetterUIX] Compat report: {0}", line);
            }
        }
        catch (Exception ex)
        {
            Logger.Warning("[BetterUIX] Compat report failed: {0}", ex.Message);
        }
    }

    /// <summary>
    /// Applies one patch. <paramref name="apply"/> returns the patched method, or null when it decided not to patch
    /// (it logs why). Any exception is logged as a warning; that piece of UI then stays vanilla. With <paramref name="feature"/>, the
    /// outcome is recorded for that yield-mode feature's report.
    /// </summary>
    public bool TryPatch(string name, System.Func<Harmony, ILogger, MethodBase?> apply, string? feature = null)
    {
        ArgumentNullException.ThrowIfNull(apply);
        return TryPatchMany(name, (h, log) => apply(h, log) is { } method ? new[] { method } : null, feature);
    }

    /// <summary>
    /// Like <see cref="TryPatch"/> for a piece of UI that needs several patched methods: <paramref name="apply"/> returns
    /// all of them (it must undo its own partial patches before throwing), or null / empty when it decided not to patch.
    /// </summary>
    public bool TryPatchMany(string name, System.Func<Harmony, ILogger, IReadOnlyList<MethodBase>?> apply, string? feature = null)
    {
        ArgumentNullException.ThrowIfNull(apply);
        if (disposed)
        {
            return false;
        }
        harmony ??= new Harmony(HarmonyId);
        IReadOnlyList<MethodBase>? originals = VanillaUiPatching.TryPatch(harmony, Logger, name, apply, ownedPatches);
        if (feature is not null)
        {
            Compat.RecordPatch(feature, originals is not null);
        }
        if (originals is null)
        {
            return false;
        }
        applied.Add(name);
        return true;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        if (levelFinalizeSubscribed)
        {
            levelFinalizeSubscribed = false;
            try
            {
                Api.Event.LevelFinalize -= OnLevelFinalize;
            }
            catch (Exception)
            {
                // The session's event bus may already be gone.
            }
        }
        if (harmony is not null)
        {
            // Only this host's own entries: the Mods screen's shared prefixes on the same vanilla draw methods stay (TODO-0295).
            VanillaUiPatching.Unpatch(harmony, Logger, ownedPatches, "vanilla UI");
        }
        if (focusOverlayHeld)
        {
            focusOverlayHeld = false;
            FocusOverlayPatch.Release(Logger);
        }
        ownedPatches.Clear();
        applied.Clear();
        harmony = null;
        HotbarPatch.Reset();
        WaypointDialogPatch.Reset();
        WorldMapFramePatch.Reset();
        WorldMapSizePatch.Reset();
        WorldMapSidebarPatch.Reset();
        WorldMapProspectingPatch.Reset();
        TitleBarMovablePatch.Reset();
        MachineDialogPatch.Reset();
        MixingBowlDialogPatch.Reset();
        SelectorDialogPatch.Reset();
        CoreWindowPatch.Reset();
        CharacterStatsDrawerPatch.Reset();
        CharacterEnvironmentPatch.Reset();
        UixCharacterWindow.Reset();
        NutritionBarPatch.Reset();
        CinematicHudFadePatch.Reset();
        CinematicChatFadePatch.Reset();
        CinematicTitleCardPatch.Reset();
        CinematicTransitionPatch.Reset();
        UixCinematicOverlayHud.ResetShared();
        CraftingGridBatchPatch.Reset();
        LegacySlotGridPatch.Reset();
        SettingsWindowPatch.Reset();
        PauseMenuPatch.Reset();
        TextDialogPatch.Reset();
        HandbookDialogPatch.Reset();
        CharacterCreationPatch.Reset();
        NpcDialoguePatch.Reset();
        SystemDialogPatch.Reset();
        TraderDialogPatch.Reset();
        ChatDialogPatch.Reset();
        ChatCopyFeature.Reset();
        CreativeInventoryPatch.Reset();
        CreativeToolDialogPatch.Reset();
        SpawnerDialogPatch.Reset();
        JsonDialogPatch.Reset();
        DialogSizeStore.Reset();
        LegacyScrollbarPatch.Reset();
        LegacySwitchPatch.Reset();
        LegacyStatbarPatch.Reset();
        BossBarLabelPatch.Reset();
        BlockInfoHudPatch.Placement.Reset();
        ToolModeIconPatch.Reset();
        HudPlacementProbe.Reset();
        HudExtraStatbars.Reset();
        HydrateOrDiedrateDeficitStrip.Reset();
        BetterModsDialogs.Reset();
        BetterModsIngame.Reset();
        LegacyTextButtonPatch.Reset();
        LegacySliderPatch.Reset();
        LegacyDropDownPatch.Reset();
        LegacyToggleButtonPatch.Reset();
        LegacyTextInputPatch.Reset();
        LegacyFormRestyle.Reset();
        IngameErrorPatch.Reset();
        IngameDiscoveryPatch.Reset();
        TutorialHudPatch.Reset();
        LegacyRestyle.Reset();
        if (ReferenceEquals(Current, this))
        {
            Current = null;
        }
    }
}
