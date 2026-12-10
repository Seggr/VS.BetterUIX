using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
        if (config.ReplaceWaypointDialogs)
        {
            host.TryPatch(WaypointDialogPatch.AddName, WaypointDialogPatch.ApplyAdd);
            host.TryPatch(WaypointDialogPatch.EditName, WaypointDialogPatch.ApplyEdit);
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
        if (config.ReplaceSelectorDialogs)
        {
            host.TryPatch(SelectorDialogPatch.ToolModeName, SelectorDialogPatch.ApplyToolMode);
            host.TryPatch(SelectorDialogPatch.RecipeSelectorName, SelectorDialogPatch.ApplyRecipeSelector);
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
        if (config.ReplaceCharacterStatsPanel && characterWindow)
        {
            // The drawer attaches to the BetterUIX character window: only with it.
            host.TryPatch(CharacterStatsDrawerPatch.Name, CharacterStatsDrawerPatch.Apply);
        }
        if (host.Feature(UixCompatFeatures.ReplaceSettingsWindow, config.ReplaceSettingsWindow))
        {
            // In-game host only (the escape menu); the main-menu settings screen stays vanilla.
            host.TryPatchMany(SettingsWindowPatch.Name, SettingsWindowPatch.Apply, UixCompatFeatures.ReplaceSettingsWindow);
        }
        if (config.ReplaceTextInputDialogs)
        {
            host.TryPatchMany(TextDialogPatch.TextInputName, TextDialogPatch.ApplyTextInput);
            host.TryPatchMany(TextDialogPatch.SignPostName, TextDialogPatch.ApplySignPost);
        }
        if (config.ReplaceBookDialogs)
        {
            host.TryPatchMany(TextDialogPatch.ReadonlyBookName, TextDialogPatch.ApplyReadonlyBook);
            host.TryPatchMany(TextDialogPatch.EditableBookName, TextDialogPatch.ApplyEditableBook);
        }
        if (config.ReplaceJournalDialog)
        {
            host.TryPatchMany(TextDialogPatch.JournalName, TextDialogPatch.ApplyJournal);
        }
        if (config.ReplaceConfirmDialog)
        {
            host.TryPatchMany(TextDialogPatch.ConfirmName, TextDialogPatch.ApplyConfirm);
        }
        if (host.Feature(UixCompatFeatures.ReplaceHandbookDialog, config.ReplaceHandbookDialog))
        {
            host.TryPatchMany(HandbookDialogPatch.Name, HandbookDialogPatch.Apply, UixCompatFeatures.ReplaceHandbookDialog);
        }
        if (config.ReplaceCharacterCreation)
        {
            host.TryPatchMany(CharacterCreationPatch.Name, CharacterCreationPatch.Apply);
        }
        // The NPC dialogue keeps its own foreign-patch check; the feature adds its mode and incompatible mods (betterdialogue).
        if (host.Feature(UixCompatFeatures.ReplaceNpcDialogue, config.ReplaceNpcDialogue))
        {
            host.TryPatchMany(NpcDialoguePatch.Name, NpcDialoguePatch.Apply, UixCompatFeatures.ReplaceNpcDialogue);
        }
        if (config.ReplaceSystemDialogs)
        {
            host.TryPatchMany(SystemDialogPatch.FirstLaunchName, SystemDialogPatch.ApplyFirstLaunch);
            host.TryPatchMany(SystemDialogPatch.StoryGenFailedName, SystemDialogPatch.ApplyStoryGenFailed);
            host.TryPatchMany(SystemDialogPatch.ConfirmRemappingName, SystemDialogPatch.ApplyConfirmRemapping);
            host.TryPatchMany(SystemDialogPatch.LogViewerName, SystemDialogPatch.ApplyLogViewer);
            host.TryPatchMany(SystemDialogPatch.DisconnectedName, SystemDialogPatch.ApplyDisconnected);
        }
        if (config.ReplaceTraderDialogs)
        {
            host.TryPatchMany(TraderDialogPatch.TraderName, TraderDialogPatch.ApplyTrader);
            host.TryPatchMany(TraderDialogPatch.ConfirmName, TraderDialogPatch.ApplyConfirm);
            host.TryPatchMany(TraderDialogPatch.CreateName, TraderDialogPatch.ApplyCreate);
        }
        if (config.ReplaceChatDialog)
        {
            // Composed in the chat's constructor before mods start: converted by a deferred recompose (see ChatDialogPatch).
            if (host.TryPatchMany(ChatDialogPatch.Name, ChatDialogPatch.Apply))
            {
                ChatDialogPatch.ScheduleDeferredConversion(api);
            }
        }
        if (config.ReplaceCreativeInventory)
        {
            host.TryPatch(CreativeInventoryPatch.Name, CreativeInventoryPatch.Apply);
        }
        if (config.ReplaceCreativeToolDialogs)
        {
            host.TryPatchMany(CreativeToolDialogPatch.CommandName, CreativeToolDialogPatch.ApplyCommand);
            host.TryPatchMany(CreativeToolDialogPatch.ConditionalName, CreativeToolDialogPatch.ApplyConditional);
            host.TryPatchMany(CreativeToolDialogPatch.TickerName, CreativeToolDialogPatch.ApplyTicker);
            host.TryPatchMany(CreativeToolDialogPatch.LootRandomizerName, CreativeToolDialogPatch.ApplyLootRandomizer);
            host.TryPatchMany(CreativeToolDialogPatch.StackRandomizerName, CreativeToolDialogPatch.ApplyStackRandomizer);
            host.TryPatchMany(CreativeToolDialogPatch.TiledDungeonName, CreativeToolDialogPatch.ApplyTiledDungeon);
            host.TryPatchMany(CreativeToolDialogPatch.MacroEditorName, CreativeToolDialogPatch.ApplyMacroEditor);
            // VSCreativeMod (WorldEdit): types resolved by name; skipped silently when the mod is not loaded.
            host.TryPatchMany(CreativeToolDialogPatch.ScrollToolModeName, CreativeToolDialogPatch.ApplyScrollToolMode);
            host.TryPatchMany(CreativeToolDialogPatch.ConfirmAcceptFileName, CreativeToolDialogPatch.ApplyConfirmAcceptFile);
            host.TryPatchMany(SpawnerDialogPatch.Name, SpawnerDialogPatch.Apply);
        }
        if (host.Feature(UixCompatFeatures.RouteEscapeToPopups, config.RouteEscapeToPopups))
        {
            // Escape closes an open BetterUIX popup (dropdown in a converted vanilla dialog) instead of the dialogs (TODO-0150); it only
            // acts while a BetterUIX popup is open.
            host.TryPatch(EscapeRoutingPatch.Name, EscapeRoutingPatch.Apply, UixCompatFeatures.RouteEscapeToPopups);
        }
        if (config.ReplaceJsonDialogs)
        {
            // GuiJsonDialog (teleporter manager, WorldEdit panels): replacing prefix on ComposeDialog for allow-listed dialog codes.
            host.TryPatch(JsonDialogPatch.Name, JsonDialogPatch.Apply);
        }
        if (config.ShowNutritionBar)
        {
            // Thin stacked food-category bar under the satiety stat bar (postfix on HudStatbar.OnRenderGUI; bounds never move).
            host.TryPatch(NutritionBarPatch.Name, NutritionBarPatch.Apply);
        }
        if (config.MergeEnvironmentPanel && characterWindow)
        {
            // The environment strip lives in the BetterUIX character window: only with it.
            host.TryPatch(CharacterEnvironmentPatch.Name, CharacterEnvironmentPatch.Apply);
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

        // Per-HUD replacements (batch 2 HUD).
        if (config.ReplaceIngameError)
        {
            host.TryPatch(IngameErrorPatch.Name, IngameErrorPatch.Apply);
        }
        if (config.ReplaceIngameDiscovery)
        {
            host.TryPatchMany(IngameDiscoveryPatch.Name, IngameDiscoveryPatch.Apply);
        }
        return host;
    }

    /// <summary>
    /// Registers a yield-mode feature (<see cref="VanillaCompat.Begin"/>): false when it is disabled or yields to an enabled
    /// incompatible mod (do not patch it). <paramref name="renderPath"/>: asked per element / frame (decision cached).
    /// </summary>
    public bool Feature(string feature, bool enabled, bool renderPath = false) => !disposed && Compat.Begin(feature, enabled, renderPath);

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
        SelectorDialogPatch.Reset();
        CoreWindowPatch.Reset();
        CharacterStatsDrawerPatch.Reset();
        CharacterEnvironmentPatch.Reset();
        NutritionBarPatch.Reset();
        SettingsWindowPatch.Reset();
        PauseMenuPatch.Reset();
        TextDialogPatch.Reset();
        HandbookDialogPatch.Reset();
        CharacterCreationPatch.Reset();
        NpcDialoguePatch.Reset();
        SystemDialogPatch.Reset();
        TraderDialogPatch.Reset();
        ChatDialogPatch.Reset();
        CreativeInventoryPatch.Reset();
        CreativeToolDialogPatch.Reset();
        SpawnerDialogPatch.Reset();
        JsonDialogPatch.Reset();
        DialogSizeStore.Reset();
        LegacyScrollbarPatch.Reset();
        LegacySwitchPatch.Reset();
        LegacyStatbarPatch.Reset();
        BossBarLabelPatch.Reset();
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
