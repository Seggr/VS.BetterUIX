using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Compat;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Util;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The vanilla-replacement controls (DES-0010): a display-only <see cref="UixItemSlotGrid"/> over a client-only sample
/// inventory (real items looked up by code; missing ones are skipped), the four slot frame states, a static hotbar
/// preview (<see cref="UixHotbarStyles"/> / <see cref="UixHotbarLayout"/>), colour and icon <see cref="UixChoiceGrid"/>s,
/// and the current <c>betteruix-vanilla.json</c> switches. Mirrors the playground's "Inventory" view.
/// </summary>
public sealed class InventoryView : IShowcaseView
{
    private const double SectionGap = 16;
    private const double ColumnGap = 16;

    /// <summary>Sample inventory size and columns (2 rows of 8).</summary>
    private const int SampleSlots = 16;
    private const int SampleColumns = 8;

    /// <summary>Slot ids shown highlighted / active / tinted in the sample grid (same as the playground).</summary>
    private const int HighlightedSlot = 3;
    private const int ActiveSlot = 5;
    private const int TintedSlot = 7;
    private const string TintHex = "#8a5a2b";

    /// <summary>Active slot of the hotbar preview.</summary>
    private const int HotbarActive = 2;

    /// <summary>Colour choice grid: cell / gap as the waypoint dialog's colour row.</summary>
    private static readonly string[] SwatchHex =
    {
        "#e6194b", "#f58231", "#ffe119", "#bfef45", "#3cb44b", "#42d4f4",
        "#4363d8", "#911eb4", "#f032e6", "#a9a9a9", "#ffffff", "#000000",
    };

    private const int SwatchSelected = 6;

    /// <summary>Vanilla waypoint icons (drawn with the game's "wp…" icon renderers; unknown names are skipped).</summary>
    private static readonly string[] WaypointIcons =
    {
        "circle", "home", "cave", "pick", "rocks", "ruins", "star1", "star2", "trader", "vessel", "bee", "ladder", "spiral",
    };

    private const int IconSelected = 1;

    internal sealed record SampleItem(int Slot, string Code, bool Block, int Quantity, float Durability = 1f);

    /// <summary>The sample stacks (slot, code, block?, quantity, remaining durability fraction for tools).</summary>
    private static readonly SampleItem[] Samples =
    {
        new(0, "game:stick", false, 24),
        new(1, "game:flint", false, 7),
        new(2, "game:pickaxe-copper", false, 1, 0.4f),
        new(3, "game:axe-felling-copper", false, 1, 0.8f),
        new(4, "game:ingot-copper", false, 5),
        new(5, "game:cobblestone-granite", true, 32),
        new(8, "game:knife-generic-flint", false, 1, 0.15f),
    };

    public string Id => "inventory";

    public string Title => "Inventory";

    public UixIcon Icon => UixIcon.Pickaxe;

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        ICoreClientAPI capi = context.Capi;
        var t = new ShowcaseText(context.Theme);
        double width = context.Width;
        DummyInventory inventory = SampleInventory(capi);

        // Item slot grid.
        double y = t.Header(composer, "Item slot grid (UixItemSlotGrid)", 0, 0, width);
        y = t.Hint(composer, "Client-only sample inventory, display only: clicks, wheel and keys do nothing.", 0, y, width);
        y = t.Hint(composer, $"Hover a slot for the item tooltip. Slot {HighlightedSlot + 1} highlighted, slot {ActiveSlot + 1} active, slot {TintedSlot + 1} tinted.", 0, y, width)
            + ShowcaseText.HeaderGap;
        int columns = Math.Max(1, Math.Min(SampleColumns, (int)Math.Floor((width + UixSlotGridLayout.SlotPadding) / UixSlotGridLayout.Pitch)));
        var layout = new UixSlotGridLayout(SampleSlots, columns);
        var grid = new ShowcaseSlotGrid(capi, inventory, columns, ElementBounds.Fixed(0, y, layout.Width, layout.ContentHeight),
            () => context.IsShowing(composer))
        {
            SelectedSlotId = ActiveSlot,
        };
        grid.HighlightSlot(HighlightedSlot);
        composer.AddInteractiveElement(grid, "inv-slotgrid");
        GuiElementItemSlotGridBase.UpdateLastSlotGridFlag(composer);
        y += layout.ContentHeight + SectionGap;

        // Slot states.
        y = t.Header(composer, "Slot frame states (UixSlotStyles)", 0, y, width);
        composer.AddInteractiveElement(new ShowcaseSlotStates(capi, ElementBounds.Fixed(0, y, ShowcaseSlotStates.Width, UixSlotGridLayout.SlotSize)));
        y += UixSlotGridLayout.SlotSize + ShowcaseText.HintGap;
        string[] stateNames = { "Normal", "Hover", "Highlighted", "Selected" };
        for (int i = 0; i < stateNames.Length; i++)
        {
            t.Hint(composer, stateNames[i], i * ShowcaseSlotStates.ColumnWidth, y, ShowcaseSlotStates.ColumnWidth);
        }
        y += t.HintLine + SectionGap;

        // Hotbar preview.
        y = t.Header(composer, "Hotbar (UixHotbarStyles / UixHotbarLayout)", 0, y, width);
        y = t.Hint(composer, $"Static preview: offhand, skill-item gap, 10 slots, slot {HotbarActive + 1} active (backpack slots omitted).", 0, y, width)
            + ShowcaseText.HeaderGap;
        (float fit, double barWidth, double barHeight) = ShowcaseHotbarPreview.Measure(width);
        ItemSlot?[] hotbarItems = Enumerable.Range(0, UixHotbarLayout.HotbarSlotCount)
            .Select(i => i < inventory.Count && inventory[i].Itemstack is not null ? inventory[i] : null)
            .ToArray();
        composer.AddInteractiveElement(new ShowcaseHotbarPreview(capi, ElementBounds.Fixed(0, y, barWidth, barHeight), hotbarItems, HotbarActive, fit));
        y += barHeight + SectionGap;

        // Choice grids.
        y = t.Header(composer, "Choice grid (UixChoiceGrid)", 0, y, width);
        double half = Math.Floor((width - ColumnGap) / 2);
        double right = half + ColumnGap;
        t.Label(composer, "Colour", 0, y, half);
        y = t.Label(composer, "Icon", right, y, half);
        UixColor[] swatches = SwatchHex.Select(h => UixColor.FromHex(h)).ToArray();
        float colorHeight = UixChoiceGrid.MeasureHeight(half, swatches.Length, UixWaypointDialogLayout.ColorCell, UixWaypointDialogLayout.ColorGap);
        // Ring around the selected swatch sticks out RingOffset + 2 px: inset the grid so it is not clipped.
        double ring = UixChoiceGrid.RingOffset + 2;
        composer.AddUixChoiceGrid(ElementBounds.Fixed(ring, y + ring, half - ring, colorHeight), swatches.Length,
            UixWaypointDialogLayout.ColorCell, UixWaypointDialogLayout.ColorGap, swatches, selectedIndex: SwatchSelected,
            onSelected: i => context.ReportClick($"Colour: {SwatchHex[i]}"), key: "inv-colors");

        string[] icons = AvailableIcons(capi);
        float iconHeight = 0;
        if (icons.Length > 0)
        {
            var white = new double[] { 1, 1, 1, 1 };
            iconHeight = UixChoiceGrid.MeasureHeight(half, icons.Length, UixWaypointDialogLayout.IconCell, UixWaypointDialogLayout.IconGap);
            composer.AddUixChoiceGrid(ElementBounds.Fixed(right, y + ring, half, iconHeight), icons.Length,
                UixWaypointDialogLayout.IconCell, UixWaypointDialogLayout.IconGap,
                drawGlyph: (i, ctx, x, yy, size) => capi.Gui.Icons.DrawIcon(ctx, IconKey(icons[i]), x, yy, size, size, white),
                selectedIndex: Math.Min(IconSelected, icons.Length - 1),
                onSelected: i => context.ReportClick($"Icon: {icons[i]}"), key: "inv-icons");
        }
        else
        {
            iconHeight = (float)t.HintLine;
            t.Hint(composer, "No waypoint icons registered.", right, y + ring, half);
        }
        y += ring + Math.Max(colorHeight + ring, iconHeight) + ShowcaseText.HintGap;
        y = t.Hint(composer, "Arrows move, Home / End jump, Enter / Space pick. Same cells as the waypoint dialogs.", 0, y, width)
            + SectionGap;

        // betteruix-vanilla.json switches.
        y = t.Header(composer, $"Vanilla UI replacement ({VanillaUiConfig.FileName})", 0, y, width);
        y = t.Hint(composer, "Read at game start; edit the file in ModConfig and restart to change.", 0, y, width) + ShowcaseText.HintGap;
        VanillaUiHost? host = VanillaUiHost.Current;
        UixVanillaUiConfig? config = host?.Config;
        double keyWidth = Math.Min(260, half);
        foreach ((string key, bool? on, string[] patches) in Switches(config))
        {
            t.Label(composer, key, 0, y, keyWidth);
            y = t.Label(composer, Describe(key, on, patches, host), keyWidth + ColumnGap, y, width - keyWidth - ColumnGap);
        }
    }

    private static (string Key, bool? On, string[] Patches)[] Switches(UixVanillaUiConfig? c) => new[]
    {
        (UixVanillaUiConfigJson.ReplaceContainerDialogKey, c?.ReplaceContainerDialog, new[] { ContainerDialogPatch.Name, MachineDialogPatch.CreatureName }),
        (UixVanillaUiConfigJson.ReplaceHotbarKey, c?.ReplaceHotbar, new[] { HotbarPatch.Name }),
        (UixVanillaUiConfigJson.ReplaceWaypointDialogsKey, c?.ReplaceWaypointDialogs, new[] { WaypointDialogPatch.AddName, WaypointDialogPatch.EditName }),
        (UixVanillaUiConfigJson.ReplaceWorldMapFrameKey, c?.ReplaceWorldMapFrame, new[] { WorldMapFramePatch.Name }),
        (UixVanillaUiConfigJson.ReplaceTitleBarMovableMenuKey, c?.ReplaceTitleBarMovableMenu, new[] { TitleBarMovablePatch.Name }),
        (UixVanillaUiConfigJson.ReplaceMachineDialogsKey, c?.ReplaceMachineDialogs,
            new[] { MachineDialogPatch.QuernName, MachineDialogPatch.BarrelName, MachineDialogPatch.FirepitName }),
        (UixVanillaUiConfigJson.ReplaceSelectorDialogsKey, c?.ReplaceSelectorDialogs,
            new[] { SelectorDialogPatch.ToolModeName, SelectorDialogPatch.RecipeSelectorName }),
        (UixVanillaUiConfigJson.ReplaceInventoryDialogKey, c?.ReplaceInventoryDialog, new[] { CoreWindowPatch.InventoryName }),
        (UixVanillaUiConfigJson.ReplaceCharacterDialogKey, c?.ReplaceCharacterDialog, new[] { CoreWindowPatch.CharacterName }),
        (UixVanillaUiConfigJson.ReplaceDeathScreenKey, c?.ReplaceDeathScreen, new[] { CoreWindowPatch.DeathScreenName }),
        (UixVanillaUiConfigJson.ReplaceCharacterStatsPanelKey, c?.ReplaceCharacterStatsPanel, new[] { CharacterStatsDrawerPatch.Name }),
        (UixVanillaUiConfigJson.ReplaceSettingsWindowKey, c?.ReplaceSettingsWindow, new[] { SettingsWindowPatch.Name }),
        (UixVanillaUiConfigJson.ReplaceTextInputDialogsKey, c?.ReplaceTextInputDialogs, new[] { TextDialogPatch.TextInputName, TextDialogPatch.SignPostName }),
        (UixVanillaUiConfigJson.ReplaceBookDialogsKey, c?.ReplaceBookDialogs, new[] { TextDialogPatch.ReadonlyBookName, TextDialogPatch.EditableBookName }),
        (UixVanillaUiConfigJson.ReplaceJournalDialogKey, c?.ReplaceJournalDialog, new[] { TextDialogPatch.JournalName }),
        (UixVanillaUiConfigJson.ReplaceConfirmDialogKey, c?.ReplaceConfirmDialog, new[] { TextDialogPatch.ConfirmName }),
        (UixVanillaUiConfigJson.ReplaceHandbookDialogKey, c?.ReplaceHandbookDialog, new[] { HandbookDialogPatch.Name }),
        (UixVanillaUiConfigJson.ReplaceCharacterCreationKey, c?.ReplaceCharacterCreation, new[] { CharacterCreationPatch.Name }),
        (UixVanillaUiConfigJson.ReplaceNpcDialogueKey, c?.ReplaceNpcDialogue, new[] { NpcDialoguePatch.Name }),
        (UixVanillaUiConfigJson.ReplaceSystemDialogsKey, c?.ReplaceSystemDialogs,
            new[] { SystemDialogPatch.FirstLaunchName, SystemDialogPatch.StoryGenFailedName, SystemDialogPatch.ConfirmRemappingName,
                SystemDialogPatch.LogViewerName, SystemDialogPatch.DisconnectedName }),
        (UixVanillaUiConfigJson.ReplaceTraderDialogsKey, c?.ReplaceTraderDialogs,
            new[] { TraderDialogPatch.TraderName, TraderDialogPatch.ConfirmName, TraderDialogPatch.CreateName }),
        (UixVanillaUiConfigJson.ReplaceChatDialogKey, c?.ReplaceChatDialog, new[] { ChatDialogPatch.Name }),
        (UixVanillaUiConfigJson.ReplaceCreativeInventoryKey, c?.ReplaceCreativeInventory, new[] { CreativeInventoryPatch.Name }),
        (UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey, c?.ReplaceCreativeToolDialogs,
            new[] { CreativeToolDialogPatch.CommandName, CreativeToolDialogPatch.ConditionalName, CreativeToolDialogPatch.TickerName,
                CreativeToolDialogPatch.LootRandomizerName, CreativeToolDialogPatch.StackRandomizerName, CreativeToolDialogPatch.TiledDungeonName,
                CreativeToolDialogPatch.MacroEditorName, CreativeToolDialogPatch.ScrollToolModeName, CreativeToolDialogPatch.ConfirmAcceptFileName,
                SpawnerDialogPatch.Name }),
        (UixVanillaUiConfigJson.RouteEscapeToPopupsKey, c?.RouteEscapeToPopups, new[] { EscapeRoutingPatch.Name }),
        (UixVanillaUiConfigJson.ReplaceJsonDialogsKey, c?.ReplaceJsonDialogs, new[] { JsonDialogPatch.Name }),
        (UixVanillaUiConfigJson.ShowNutritionBarKey, c?.ShowNutritionBar, new[] { NutritionBarPatch.Name }),
        (UixVanillaUiConfigJson.MergeEnvironmentPanelKey, c?.MergeEnvironmentPanel, new[] { CharacterEnvironmentPatch.Name }),
        (UixVanillaUiConfigJson.RestylePauseMenuKey, c?.RestylePauseMenu, new[] { PauseMenuPatch.Name }),
        (UixVanillaUiConfigJson.RestyleScrollbarsKey, c?.RestyleScrollbars, new[] { LegacyScrollbarPatch.Name }),
        (UixVanillaUiConfigJson.RestyleSlotTintsKey, c?.RestyleSlotTints, new[] { LegacySlotTintPatch.Name }),
        (UixVanillaUiConfigJson.RestyleInsetsKey, c?.RestyleInsets, new[] { LegacyInsetPatch.Name }),
        (UixVanillaUiConfigJson.RestyleSwitchesKey, c?.RestyleSwitches, new[] { LegacySwitchPatch.Name }),
        (UixVanillaUiConfigJson.RestyleDialogBackgroundsKey, c?.RestyleDialogBackgrounds, new[] { LegacyDialogBackgroundPatch.Name }),
        (UixVanillaUiConfigJson.RestyleGameOverlaysKey, c?.RestyleGameOverlays, new[] { LegacyGameOverlayPatch.Name }),
        (UixVanillaUiConfigJson.RestyleStatbarsKey, c?.RestyleStatbars, new[] { LegacyStatbarPatch.Name }),
        (UixVanillaUiConfigJson.RestyleItemTooltipsKey, c?.RestyleItemTooltips, new[] { LegacyItemTooltipPatch.Name }),
        (UixVanillaUiConfigJson.RestyleKeyHintsKey, c?.RestyleKeyHints, new[] { LegacyKeyHintPatch.Name, LegacyInteractionHelpPatch.Name }),
        (UixVanillaUiConfigJson.HideVanillaFocusOverlayKey, c?.HideVanillaFocusOverlay, new[] { FocusOverlayPatch.Name }),
        (UixVanillaUiConfigJson.RestyleBlockInfoHudKey, c?.RestyleBlockInfoHud, new[] { BlockInfoHudPatch.Name }),
        (UixVanillaUiConfigJson.RestyleTutorialHudKey, c?.RestyleTutorialHud, new[] { TutorialHudPatch.Name }),
        (UixVanillaUiConfigJson.RestyleBossBarLabelKey, c?.RestyleBossBarLabel, new[] { BossBarLabelPatch.Name }),
        (UixVanillaUiConfigJson.RestyleDevToolDialogsKey, c?.RestyleDevToolDialogs, new[] { DevToolTabsPatch.Name }),
        (UixVanillaUiConfigJson.RestyleTextButtonsKey, c?.RestyleTextButtons, new[] { LegacyTextButtonPatch.Name }),
        (UixVanillaUiConfigJson.RestyleSlidersKey, c?.RestyleSliders, new[] { LegacySliderPatch.Name }),
        (UixVanillaUiConfigJson.RestyleDropDownsKey, c?.RestyleDropDowns, new[] { LegacyDropDownPatch.Name }),
        (UixVanillaUiConfigJson.RestyleToggleButtonsKey, c?.RestyleToggleButtons, new[] { LegacyToggleButtonPatch.Name }),
        (UixVanillaUiConfigJson.RestyleTextInputsKey, c?.RestyleTextInputs, new[] { LegacyTextInputPatch.Name }),
        (UixVanillaUiConfigJson.RestyleSlotGridsKey, c?.RestyleSlotGrids, new[] { LegacySlotGridPatch.Name }),
        (UixVanillaUiConfigJson.ReplaceIngameErrorKey, c?.ReplaceIngameError, new[] { IngameErrorPatch.Name }),
        (UixVanillaUiConfigJson.ReplaceIngameDiscoveryKey, c?.ReplaceIngameDiscovery, new[] { IngameDiscoveryPatch.Name }),
        (UixVanillaUiConfigJson.MoveBlockInfoHudKey, c?.MoveBlockInfoHud, new[] { BlockInfoHudPatch.Placement.Name }),
        (UixVanillaUiConfigJson.MoveToolModeIconKey, c?.MoveToolModeIcon, new[] { ToolModeIconPatch.Name }),
        (UixVanillaUiConfigJson.MoveHeldItemNameKey, c?.MoveHeldItemName, new[] { HotbarPatch.Name }),
        (UixVanillaUiConfigJson.FixGourmandSummaryAlignmentKey, c?.FixGourmandSummaryAlignment, new[] { GourmandSummaryAlignmentPatch.Name }),
    };

    /// <summary>Switches that only patch while another mod is loaded (workarounds for that mod's bugs): key to (mod id, mod name).</summary>
    private static readonly Dictionary<string, (string ModId, string ModName)> RequiredMods = new(StringComparer.Ordinal)
    {
        [UixVanillaUiConfigJson.FixGourmandSummaryAlignmentKey] = (GourmandSummaryAlignmentPatch.GourmandModId, "Gourmand"),
    };

    private static string Describe(string key, bool? on, string[] patches, VanillaUiHost? host)
    {
        if (on is null || host is null)
        {
            return "unknown (vanilla UI replacement not running)";
        }
        if (on == false)
        {
            return "false (vanilla UI)";
        }
        if (RequiredMods.TryGetValue(key, out (string ModId, string ModName) required) && !ModCompat.IsActive(required.ModId))
        {
            return $"not applied ({required.ModName} not loaded)";
        }
        int applied = patches.Count(p => host.AppliedPatches.Contains(p));
        return applied == patches.Length ? "true (patched)"
            : applied == 0 ? "true (not patched, see client log)"
            : $"true ({applied} of {patches.Length} patched, see client log)";
    }

    /// <summary>The sample inventory: real stacks by code (null-safe: unknown codes leave their slot empty), one tinted slot.</summary>
    private static DummyInventory SampleInventory(ICoreClientAPI capi)
    {
        var inventory = new DummyInventory(capi, SampleSlots);
        foreach (SampleItem sample in Samples)
        {
            if (Stack(capi, sample) is { } stack)
            {
                inventory[sample.Slot].Itemstack = stack;
            }
        }
        inventory[TintedSlot].HexBackgroundColor = TintHex;
        return inventory;
    }

    /// <summary>A sample stack by code (null when the code is unknown; also used by <see cref="InterfacesView"/>).</summary>
    internal static ItemStack? Stack(ICoreClientAPI capi, SampleItem sample)
    {
        try
        {
            var code = new AssetLocation(sample.Code);
            CollectibleObject? collectible = sample.Block ? capi.World.GetBlock(code) : capi.World.GetItem(code);
            if (collectible?.Code is null || (collectible is Block block && block.Id == 0))
            {
                return null;
            }
            var stack = new ItemStack(collectible, Math.Max(1, Math.Min(sample.Quantity, Math.Max(1, collectible.MaxStackSize))));
            int max = collectible.GetMaxDurability(stack);
            if (max > 1 && sample.Durability < 1f)
            {
                stack.Attributes.SetInt("durability", Math.Max(1, (int)Math.Round(max * sample.Durability)));
            }
            return stack;
        }
        catch (Exception ex)
        {
            capi.Logger.Debug("[BetterUIX] Showcase sample item '{0}' unavailable: {1}", sample.Code, ex.Message);
            return null;
        }
    }

    private static string IconKey(string icon) => "wp" + icon.UcFirst();

    private static string[] AvailableIcons(ICoreClientAPI capi)
    {
        var custom = capi.Gui.Icons?.CustomIcons;
        return custom is null ? Array.Empty<string>() : WaypointIcons.Where(i => custom.ContainsKey(IconKey(i))).ToArray();
    }
}
