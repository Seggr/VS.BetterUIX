using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Util;
using Sample = BetterUIX.Showcase.Views.InventoryView.SampleItem;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The BetterUIX replacement windows (DES-0010 / DES-0011), previewed display-only at the geometry of the real pure layout
/// classes: the compact frame (<see cref="UixDialogShellLayout"/>, themed title bar with ellipsized title + tooltip and the
/// Movable switch), the resizable container / creature windows (<see cref="UixSlotGridDialogLayout"/>, drag to resize),
/// quern / barrel / firepit (<see cref="UixMachineDialogLayout"/>), tool mode / recipe selector
/// (<see cref="UixSelectorDialogLayout"/>), the core windows (survival inventory <see cref="UixInventoryDialogLayout"/>, character
/// window <see cref="UixCharacterDialogLayout"/>, death screen <see cref="UixDeathScreenLayout"/>), the waypoint dialogs (<see cref="UixWaypointDialogLayout"/>), the world map
/// frame with the layer sidebar and ore filter (<see cref="UixMapSidebarLayout"/>) and the hotbar. Items live in
/// client-only <see cref="DummyInventory"/>s; nothing is sent to the server. Mirrors the playground's "Interfaces" view.
/// </summary>
public sealed partial class InterfacesView : IShowcaseView
{
    private const double SectionGap = 18;
    private const double ItemGap = 16;

    /// <summary>The container preview: an ellipsized title, 18 slots opening at 4 x 3 (scrolls), at most 310 high.</summary>
    private const string ContainerTitle = "Tree Hollow Contents of the Old Oak";
    private const int ContainerSlots = 18;
    private const int ContainerColumns = 4;
    private const int ContainerRows = 3;
    private const float ReservedHeight = 310f;

    private const int CreatureSlots = 8;

    /// <summary>Tool mode lines (split like vanilla's <c>SkillItem.Linebreak</c>) with stand-in glyphs.</summary>
    private static readonly (string Name, UixIcon Glyph)[][] ToolModes =
    {
        new[] { ("Single voxel", UixIcon.Hammer), ("Two voxels", UixIcon.Pickaxe), ("Four voxels", UixIcon.Axe), ("Eight voxels", UixIcon.Shovel) },
        new[] { ("Rotate", UixIcon.Refresh), ("Flip", UixIcon.Layers), ("Rename", UixIcon.Edit) },
    };

    private static readonly (string Name, string Code)[] Recipes =
    {
        ("Knife blade", "game:knifeblade-flint"), ("Axe head", "game:axehead-flint"), ("Shovel head", "game:shovelhead-flint"),
        ("Spear head", "game:spearhead-flint"), ("Arrowhead", "game:arrowhead-flint"), ("Hoe head", "game:hoehead-flint"),
        ("Scythe head", "game:scythehead-flint"), ("Hammer head", "game:hammerhead-flint"), ("Saw blade", "game:sawblade-flint"),
    };

    /// <summary>Waypoint colours (sample palette) and the vanilla icon names (drawn with the game's "wp…" icons when registered).</summary>
    private static readonly string[] WaypointColors =
    {
        "#e6194b", "#f58231", "#ffe119", "#bfef45", "#3cb44b", "#42d4f4", "#4363d8", "#911eb4", "#f032e6", "#a9a9a9", "#ffffff", "#000000",
        "#800000", "#9a6324", "#808000", "#469990", "#000075", "#fabed4", "#ffd8b1", "#fffac8", "#aaffc3", "#dcbeff",
    };

    private static readonly string[] WaypointIcons =
    {
        "circle", "home", "cave", "pick", "rocks", "ruins", "star1", "star2", "trader", "vessel", "bee", "ladder", "spiral",
    };

    private static readonly string[] OreNames = { "Native copper", "Cassiterite", "Galena" };

    private static readonly (float X, float Y, int Ore)[] OreMarkers =
    {
        (300, 60, 1), (340, 95, 1), (420, 70, 2), (470, 120, 3), (250, 200, 2), (520, 220, 1), (380, 255, 3), (210, 120, 1),
    };

    private const string WaterHex = "#3a6ea5";

    public string Id => "interfaces";

    public string Title => "Interfaces";

    public UixIcon Icon => UixIcon.PanelTop;

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        var t = new ShowcaseText(context.Theme);
        double width = context.Width;
        double y = 0;

        // Window shell + resizable slot grid windows.
        y = t.Header(composer, "Window shell (UixDialogShellLayout)", 0, y, width);
        y = t.Hint(composer, $"Compact frame: padding {UixDialogShellLayout.Padding}, title bar {UixDialogShellLayout.TitleBarHeight}, content at {UixDialogShellLayout.ContentTop}, inset padding {UixDialogShellLayout.InsetPadding} (vanilla 20 / 31 / 50 / 6).", 0, y, width);
        y = t.Hint(composer, "Long titles end in … (hover for the full title). Movable switch and close only act on the preview.", 0, y, width);
        y = t.Hint(composer, "Container / creature: drag the right edge, bottom edge or corner grip; snaps to whole slots.", 0, y, width)
            + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        float creatureWidth = UixSlotGridDialogLayout.NaturalWidth(UixMachineDialogLayout.CreatureColumns, false);
        float containerWidth = (float)Math.Max(UixSlotGridDialogLayout.MinWidth, width - creatureWidth - ItemGap);
        ComposeSlotGridWindow(composer, context, row, "Container (resizable)", ContainerTitle, ContainerInventory(context.Capi),
            new UixGridSize(ContainerColumns, ContainerRows), containerWidth);
        ComposeSlotGridWindow(composer, context, row, "Creature contents", "Pack goat", CreatureInventory(context.Capi),
            UixSlotGridDialogLayout.DefaultSize(CreatureSlots, UixMachineDialogLayout.CreatureColumns, int.MaxValue), creatureWidth);
        y = row.End() + SectionGap;

        // Machines.
        y = t.Header(composer, "Machines (UixMachineDialogLayout)", 0, y, width);
        y = t.Hint(composer, "Quern progress arrow, barrel liquid meter + Seal, firepit fuel flame, cooking arrow and temperatures (gauges loop).", 0, y, width)
            + ShowcaseText.HeaderGap;
        row = new Flow(composer, t, width, y);
        ComposeQuern(composer, context, row);
        ComposeBarrel(composer, context, row);
        ComposeFirepit(composer, context, row);
        y = row.End() + SectionGap;

        // Other mods' machines converted natively.
        y = t.Header(composer, "Mod machines (UixMixingBowlLayout, A Culinary Artillery)", 0, y, width);
        y = t.Hint(composer, "Mixing bowl: recipe preview well (recipe.preview; cycles recipe, locked badge, ratio error in recipe.preview.error, empty hint), "
                + "the empty pot slot's cooking pot hint (slot.hint; hover it for the tooltip) and the mixing arrow (gauge loops).", 0, y, width)
            + ShowcaseText.HeaderGap;
        row = new Flow(composer, t, width, y);
        ComposeMixingBowl(composer, context, row);
        y = row.End() + SectionGap;

        // Selectors.
        y = t.Header(composer, "Selectors (UixSelectorDialogLayout)", 0, y, width);
        y = t.Hint(composer, "Tool modes (no title bar; hover a mode for its name) and the recipe selector (hover a recipe).", 0, y, width);
        y = t.Hint(composer, $"More than {UixSelectorDialogLayout.RecipeMaxVisibleRows} rows scroll: wheel over the window or drag the scrollbar (the real UixSkillItemGrid in its clip + UixScrollbar).", 0, y, width)
            + ShowcaseText.HeaderGap;
        row = new Flow(composer, t, width, y);
        ComposeToolMode(composer, context, row);
        ComposeRecipeSelector(composer, context, row);
        ComposeScrollingRecipeSelector(composer, context, row);
        y = row.End() + SectionGap;

        // Core windows (batch 4).
        y = t.Header(composer, "Core windows (UixInventoryDialogLayout / UixCharacterDialogLayout / UixDeathScreenLayout)", 0, y, width);
        y = t.Hint(composer, "Survival inventory (backpack 6 x 7 visible + scrollbar, crafting grid + output), character window (compact tabs, gear and armour slots, player model well) with its stats drawer open and closed (the tab on the right edge toggles it in game), and the death screen card on its backdrop.", 0, y, width)
            + ShowcaseText.HeaderGap;
        row = new Flow(composer, t, width, y);
        ComposeInventoryWindow(composer, context, row);
        ComposeCharacterWindow(composer, context, row, drawerOpen: true);
        ComposeCharacterWindow(composer, context, row, drawerOpen: false);
        ComposeCombatOverhaulWindow(composer, context, row);
        ComposeCombatOverhaulArmorWindow(composer, context, row);
        ComposeDeathScreen(composer, context, row, width);
        y = row.End() + SectionGap;

        // Settings window.
        y = ComposeSettingsSection(composer, context, t, y, width) + SectionGap;

        // Pause menu (SH-01): the restyled escape menu and its confirm, composed by the real builder.
        y = ComposePauseMenuSection(composer, context, t, y, width) + SectionGap;

        // Text dialogs (batch 5).
        y = ComposeTextDialogsSection(composer, context, t, y, width) + SectionGap;

        // Survival handbook (batch 6a).
        y = ComposeHandbookSection(composer, context, t, y, width) + SectionGap;

        // Creative inventory (batch 7a).
        y = ComposeCreativeInventorySection(composer, context, t, y, width) + SectionGap;

        // Creative / admin tool dialogs (batch 7b).
        y = ComposeCreativeToolsSection(composer, context, t, y, width) + SectionGap;

        // JSON dialogs, castable vanilla controls (G11 / G12 / G13) and the spawner config (batch 7c).
        y = ComposeJsonDialogsSection(composer, context, t, y, width) + SectionGap;

        // Character creation and barber (batch 6b).
        y = ComposeCharacterCreationSection(composer, context, t, y, width) + SectionGap;

        // NPC dialogue and minor system dialogs (batch 6c).
        y = ComposeNpcDialogueSection(composer, context, t, y, width) + SectionGap;
        y = ComposeSystemDialogsSection(composer, context, t, y, width) + SectionGap;

        // Trader, purchase confirmation and create auction (batch 6d).
        y = ComposeTraderSection(composer, context, t, y, width) + SectionGap;

        // Chat (batch 6e).
        y = ComposeChatSection(composer, context, t, y, width) + SectionGap;

        // Waypoints.
        y = t.Header(composer, "Waypoints (UixWaypointDialogLayout)", 0, y, width);
        y = t.Hint(composer, "Add / edit waypoint with real BetterUIX controls; buttons only report the click.", 0, y, width) + ShowcaseText.HeaderGap;
        row = new Flow(composer, t, width, y);
        ComposeWaypoint(composer, context, row, edit: false);
        ComposeWaypoint(composer, context, row, edit: true);
        y = row.End() + SectionGap;

        // World map.
        y = t.Header(composer, "World map (UixWorldMapSizing / UixMapSidebarLayout)", 0, y, width);
        y = t.Hint(composer, "Layer sidebar inside the map: click rows to toggle, the header to collapse; Prospecting shows the ore filter.", 0, y, width)
            + ShowcaseText.HeaderGap;
        row = new Flow(composer, t, width, y);
        ComposeWorldMap(composer, context, row);
        y = row.End() + SectionGap;

        // Hotbar.
        y = t.Header(composer, "Hotbar (UixHotbarStyles / UixHotbarLayout)", 0, y, width);
        y = t.Hint(composer, "Themed panel, offhand, skill-item gap, 10 slots, slot 3 active (backpack slots omitted).", 0, y, width) + ShowcaseText.HeaderGap;
        (float fit, double barWidth, double barHeight) = ShowcaseHotbarPreview.Measure(width);
        DummyInventory hotbar = ContainerInventory(context.Capi);
        ItemSlot?[] hotbarItems = Enumerable.Range(0, UixHotbarLayout.HotbarSlotCount)
            .Select(i => hotbar[i].Itemstack is not null ? hotbar[i] : null).ToArray();
        composer.AddInteractiveElement(new ShowcaseHotbarPreview(context.Capi, ElementBounds.Fixed(0, y, barWidth, barHeight), hotbarItems, 2, fit));
        y += barHeight + SectionGap;

        // Restyled vanilla elements (tier B global restyle).
        y = t.Header(composer, "Restyled vanilla elements (global restyle, tier B)", 0, y, width);
        y = t.Hint(composer, "REAL vanilla elements drawn through the RestyleX switches of betteruix-vanilla.json; a switch set to false shows vanilla's look.", 0, y, width);
        y = t.Hint(composer, "Shaded BG: stroke 5, alpha 0.75. Scrollbars: drag or hover the thumb (it widens). Switches: off, on, disabled, disabled on (click to toggle). Buttons (button.secondary): AddButton, AddSmallButton, SetActive(true), disabled; vanilla's text and bounds. Sliders: plain with % unit, alarm above 80, disabled. Slots (RestyleSlotGrids: the UixItemSlotGrid frames, classes slot / slot.selected): plain, mining bag, sturdy mining bag, quiver and gear colours, their colour laid over the themed well through slot.tinted. Dropdowns, toggle / icon buttons and text / number inputs (RestyleDropDowns, RestyleToggleButtons, RestyleTextInputs) take the UixDropDown, UixToggleButton and UixNumberEditor looks (dropdown, toggle, toggle.on, input, input.stepper).", 0, y, width)
            + ShowcaseText.HeaderGap;
        row = new Flow(composer, t, width, y);
        ComposeLegacyElements(composer, context, row);
        y = row.End() + SectionGap;

        // HUD (batch 2): tier B restyles of HUD elements + the per-HUD replacements.
        ComposeHudSection(composer, context, t, y, width);
    }

    // ---------- Core windows ----------

    /// <summary>Backpack slots of the inventory preview (bag slots excluded): 8 rows, 7 visible, so it scrolls.</summary>
    private const int BackpackSlots = 48;

    /// <summary>The death screen preview's backdrop (stands in for the screen).</summary>
    private const double DeathBackdropHeight = 330;

    private static void ComposeInventoryWindow(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixInventoryDialogGeometry g = UixInventoryDialogLayout.Compute(BackpackSlots);
        DummyInventory backpack = ContainerInventory(context.Capi);
        DummyInventory crafting = Inventory(context.Capi, UixInventoryDialogLayout.CraftingSlotCount + 1,
            new Sample(0, "game:flint", false, 1), new Sample(3, "game:stick", false, 1), new Sample(9, "game:knife-generic-flint", false, 1));
        const float pitch = UixSlotGridDialogLayout.Pitch;
        var parts = new List<PreviewPart> { new InsetPart(g.Inset) };
        int visible = Math.Min(g.SlotCount, UixInventoryDialogLayout.Columns * g.VisibleRows);
        for (int i = 0; i < visible; i++)
        {
            parts.Add(new SlotPart(new UixRect(g.Grid.X + i % UixInventoryDialogLayout.Columns * pitch, g.Grid.Y + i / UixInventoryDialogLayout.Columns * pitch,
                pitch, pitch), i < backpack.Count ? backpack[i] : null));
        }
        parts.Add(new ScrollbarPart(g.Scrollbar, g.IsScrollable ? (float)g.VisibleRows / g.Rows : 1f));
        for (int i = 0; i < UixInventoryDialogLayout.CraftingSlotCount; i++)
        {
            parts.Add(new SlotPart(new UixRect(g.CraftingGrid.X + i % UixInventoryDialogLayout.CraftingColumns * pitch,
                g.CraftingGrid.Y + i / UixInventoryDialogLayout.CraftingColumns * pitch, pitch, pitch), crafting[i]));
        }
        parts.Add(new SlotPart(g.OutputSlot, crafting[UixInventoryDialogLayout.OutputSlotId]));
        parts.Add(new GaugePart(g.CraftingArrow, UixMachineGaugeKind.CraftingArrow, static _ => 0f));
        (double x, double y) = row.Place("Inventory and Crafting (survival)", g.Width, g.Height);
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, g.Width, g.Height),
            L("Inventory and Crafting", "Inventory and Crafting"), g.Width, g.Height, parts, context.ReportClick));
    }

    private static void ComposeCharacterWindow(GuiComposer composer, ShowcaseViewContext context, Flow row, bool drawerOpen)
    {
        UixTheme theme = context.Theme;
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, true);
        // MergeEnvironmentPanel: the environment lines (vanilla's text, sample values) in a strip under the content.
        UixEnvironmentLine[] envLines = UixCharacterEnvironmentLayout.Parse(SampleEnvironmentText());
        UixCharacterEnvironmentGeometry env = UixCharacterEnvironmentLayout.Compute(g, envLines.Length, envLines.Select(l => l.IsNote).ToArray());
        float height = env.WindowHeight;
        UixCharacterStatsDrawerGeometry d = UixCharacterStatsDrawerLayout.Compute(height, DrawerRows.Select(r => r.Kind).ToArray());
        DummyInventory gear = Inventory(context.Capi, 15,
            new Sample(1, "game:clothes-upperbody-tailor-shirt-linen", false, 1), new Sample(4, "game:clothes-lowerbody-tailor-trousers-linen", false, 1),
            new Sample(12, "game:armor-head-chain-copper", false, 1), new Sample(13, "game:armor-body-chain-copper", false, 1));
        var parts = new List<PreviewPart>();
        if (g.ShowArmorSlots)
        {
            int[] armor = UixCharacterDialogLayout.ArmorSlotIds();
            parts.Add(new SlotPart(g.ArmorHead, gear[armor[0]]));
            parts.Add(new SlotPart(g.ArmorBody, gear[armor[1]]));
            parts.Add(new SlotPart(g.ArmorLegs, gear[armor[2]]));
        }
        AddColumn(parts, g.LeftSlots, gear, UixCharacterDialogLayout.LeftSlotIds());
        parts.Add(new InsetPart(g.Inset));
        AddColumn(parts, g.RightSlots, gear, UixCharacterDialogLayout.RightSlotIds());
        float itemWidth = g.Width + (drawerOpen ? d.Width : 0f) + UixCharacterStatsDrawerLayout.ToggleWidth;
        (double x, double y) = row.Place(drawerOpen ? "Character window + stats drawer (open)" : "Character window (stats drawer closed)",
            itemWidth, height);
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, g.Width, height),
            "Tyron - Commoner", g.Width, height, parts, context.ReportClick));
        string[] tabNames = { L("charactertab-character", "Character"), L("charactertab-traits", "Traits") };
        composer.AddUixTabs(tabNames.Select(n => new UixTabItem(n)).ToArray(), 0,
            i => context.ReportClick($"Character window: tab {tabNames[i]} (preview only)"), At(x, y, g.Tabs), UixTabsVariant.Underline,
            tabHeight: UixCharacterDialogLayout.TabHeight);
        AddCentredLabel(composer, theme, "(player model)", x, y, g.Inset with { Y = g.Inset.Y + g.Inset.Height / 2f - 10f, Height = 20f },
            UixTextSize.Sm, UixLabelTone.Muted);
        ComposeEnvironmentStrip(composer, theme, env, envLines, x, y);

        Action toggle = () => context.ReportClick($"Character window: stats drawer {(drawerOpen ? "close" : "open")} tab (preview only)");
        if (!drawerOpen)
        {
            composer.AddInteractiveElement(new UixDrawerToggle(context.Capi, At(x, y, UixCharacterStatsDrawerLayout.ToggleRect(g.Width, height)),
                expanded: false, toggle));
            return;
        }
        ComposeStatsDrawer(composer, context, d, x + g.Width, y, toggle);
    }

    /// <summary>
    /// BetterUIX's native version of Overhaul lib legacy compat's Character tab (<see cref="UixCombatOverhaulTabLayout"/>, every slot group of
    /// <see cref="UixCombatOverhaulSlotFlags.All"/>): the uniform grid in its panel with the environment card on the panel's edges. Display
    /// only; the gear, belt and backpack slots show their hover label (their lang). No Vanity view (unfinished in that mod, see
    /// <see cref="UixCombatOverhaulCompat"/>).
    /// </summary>
    private static void ComposeCombatOverhaulWindow(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        (UixCharacterDialogGeometry g, UixCombatOverhaulTabGeometry t) = UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight,
            true, UixCombatOverhaulSlotFlags.All);
        UixEnvironmentLine[] envLines = UixCharacterEnvironmentLayout.Parse(SampleEnvironmentText());
        UixCharacterEnvironmentGeometry env = UixCharacterEnvironmentLayout.Compute(g, envLines.Length, envLines.Select(l => l.IsNote).ToArray());
        float height = env.WindowHeight;
        var parts = new List<PreviewPart> { new InsetPart(t.Container) };
        const float pitch = UixSlotGridDialogLayout.Pitch;
        DummyInventory gear = Inventory(context.Capi, 15,
            new Sample(1, "game:clothes-upperbody-tailor-shirt-linen", false, 1), new Sample(4, "game:clothes-lowerbody-tailor-trousers-linen", false, 1),
            new Sample(12, "game:armor-head-chain-copper", false, 1), new Sample(13, "game:armor-body-chain-copper", false, 1));
        int[] armor = UixCombatOverhaulCompat.ArmorSlotIds();
        parts.Add(new SlotPart(t.ArmorHead, gear[armor[0]]));
        parts.Add(new SlotPart(t.ArmorBody, gear[armor[1]]));
        parts.Add(new SlotPart(t.ArmorLegs, gear[armor[2]]));
        parts.AddRange(t.Misc.Select(r => (PreviewPart)new SlotPart(r)));
        AddColumn(parts, t.LeftSlots, gear, UixCombatOverhaulCompat.LeftSlotIds());
        parts.Add(new InsetPart(t.Well));
        AddColumn(parts, t.RightSlots, gear, UixCombatOverhaulCompat.RightSlotIds());
        parts.AddRange(t.Gear.Concat(t.Belt).Concat(t.Backpack).Select(r => (PreviewPart)new SlotPart(r)));
        (double x, double y) = row.Place("Combat Overhaul: native Character tab (ReplaceCombatOverhaulCharacterTab)", g.Width, height);
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, g.Width, height),
            "Tyron - Commoner", g.Width, height, parts, context.ReportClick));
        string[] tabNames = { L("charactertab-character", "Character"), L("charactertab-traits", "Traits") };
        composer.AddUixTabs(tabNames.Select(n => new UixTabItem(n)).ToArray(), 0,
            i => context.ReportClick($"Combat Overhaul character tab: tab {tabNames[i]} (preview only)"), At(x, y, g.Tabs), UixTabsVariant.Underline,
            tabHeight: UixCharacterDialogLayout.TabHeight);
        UixRect well = t.Well;
        AddCentredLabel(composer, theme, "(player model)", x, y, well with { Y = well.Y + well.Height / 2f - 10f, Height = 20f },
            UixTextSize.Sm, UixLabelTone.Muted);
        // Their hover labels (their lang keys; English fallback) on the gear, belt and backpack slots.
        string[] fallbacks =
        {
            "head equipment", "front equipment", "back equipment", "right shoulder equipment", "left shoulder equipment", "waist equipment",
            "belt left attachment", "belt right attachment", "belt back attachment", "belt front attachment",
            "backpack first attachment", "backpack second attachment", "backpack third attachment", "backpack fourth attachment",
        };
        string[] keys = UixCombatOverhaulCompat.GearLangKeys.Concat(UixCombatOverhaulCompat.BeltLangKeys)
            .Concat(UixCombatOverhaulCompat.BackpackLangKeys).ToArray();
        UixRect[] cells = t.Gear.Concat(t.Belt).Concat(t.Backpack).ToArray();
        for (int i = 0; i < cells.Length; i++)
        {
            UixRect cell = cells[i];
            composer.AddInteractiveElement(new ShowcaseHoverArea(context.Capi, At(x, y, cell with { Width = pitch - UixSlotGridDialogLayout.SlotPadding,
                Height = pitch - UixSlotGridDialogLayout.SlotPadding })));
            composer.AddUixTooltipForLast(L(keys[i], fallbacks[i]));
        }
        ComposeEnvironmentStrip(composer, theme, env, envLines, x, y);
    }

    /// <summary>
    /// BetterUIX's native version of Overhaul lib legacy compat's Armor tab (<see cref="UixCombatOverhaulArmorTabLayout"/>) in the Combat
    /// Overhaul character window: the panel as wide as the content (never a sideways scrollbar), the real attack tier slider, mode button
    /// (cycles their four modes here) and texts (<see cref="UixStaticText"/>, aligned like theirs), the Outer / Middle / Skin slots per zone
    /// and sample stats. Taller than the window: shown scrolled to the top (the rows that fit whole) with the tab viewport's thumb.
    /// </summary>
    private static void ComposeCombatOverhaulArmorWindow(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        (UixCharacterDialogGeometry g, _) = UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight, true,
            UixCombatOverhaulSlotFlags.All);
        UixEnvironmentLine[] envLines = UixCharacterEnvironmentLayout.Parse(SampleEnvironmentText());
        UixCharacterEnvironmentGeometry env = UixCharacterEnvironmentLayout.Compute(g, envLines.Length, envLines.Select(l => l.IsNote).ToArray());
        float height = env.WindowHeight;

        string[] zoneFallbacks = { "Head:", "Face:", "Neck:", "Torso:", "Arms:", "Hands:", "Legs:", "Feet:" };
        string[] zones = UixCombatOverhaulArmorCompat.ZoneLangKeys.Select((k, i) => L(k, zoneFallbacks[i])).ToArray();
        string[] modeFallbacks = { "Armor protection", "Damage received", "Hit chance", "Average damage" };
        string[] modes = UixCombatOverhaulArmorCompat.Modes.Select((mo, i) => L(UixCombatOverhaulArmorCompat.ModeLangKey(mo), modeFallbacks[i])).ToArray();
        string tierText = L(UixCombatOverhaulArmorCompat.TierLangKey, "Attack tier");
        string bodyParts = L(UixCombatOverhaulArmorCompat.LegendLeftLangKey, "Body parts");
        IReadOnlyList<string> damage = UixCombatOverhaulArmorCompat.SplitDamageLegend(L(UixCombatOverhaulArmorCompat.LegendRightLangKey,
            "Piercing  Slashing  Blunt"));
        var measures = new UixCombatOverhaulArmorMeasures((float)UixLabel.Measure(tierText, UixTextSize.Sm, null, 0, theme).Width,
            modes.Max(mo => (float)UixButton.MeasureWidth(mo, null, UixButtonSize.Sm, theme)),
            zones.Append(bodyParts).Max(z => (float)UixLabel.Measure(z, UixTextSize.Sm, null, 0, theme).Width));
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.InViewport(g, measures);
        UixRect v = UixCharacterDialogLayout.Viewport(g);
        UixRect W(UixRect r) => r with { X = r.X + v.X, Y = r.Y + v.Y };
        bool Shown(UixRect r) => r.Y + r.Height <= v.Height;

        DummyInventory armor = Inventory(context.Capi, 4, new Sample(0, "game:armor-head-chain-copper", false, 1),
            new Sample(1, "game:armor-body-chain-copper", false, 1), new Sample(2, "game:clothes-upperbody-tailor-shirt-linen", false, 1));
        var placed = new Dictionary<(int Zone, int Column), ItemSlot> { [(0, 0)] = armor[0], [(3, 0)] = armor[1], [(3, 2)] = armor[2] };
        UixRect panel = W(t.Panel);
        var parts = new List<PreviewPart> { new InsetPart(panel with { Height = v.Bottom - panel.Y }) };
        for (int zone = 0; zone < UixCombatOverhaulArmorCompat.Zones; zone++)
        {
            for (int column = 0; column < UixCombatOverhaulArmorCompat.Layers; column++)
            {
                if (Shown(t.Slot(zone, column)))
                {
                    parts.Add(new SlotPart(W(t.Slot(zone, column)), placed.GetValueOrDefault((zone, column)),
                        Name: $"Slot {UixCombatOverhaulArmorCompat.SlotId(zone, column)}"));
                }
            }
        }
        float content = UixCombatOverhaulArmorTabLayout.ScrollContentHeight(g, t);
        parts.Add(new ScrollbarPart(new UixRect(v.Right - UixCharacterDialogLayout.ScrollbarOverhang, v.Y, UixCharacterDialogLayout.ScrollbarOverhang,
            v.Height), v.Height / content));
        (double x, double y) = row.Place("Combat Overhaul: native Armor tab (ReplaceCombatOverhaulArmorTab)", g.Width, height);
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, g.Width, height),
            "Tyron - Commoner", g.Width, height, parts, context.ReportClick));
        string[] tabNames = { L("charactertab-character", "Character"), L("charactertab-traits", "Traits"),
            L(UixCombatOverhaulArmorCompat.TabLangKey, "Armor") };
        composer.AddUixTabs(tabNames.Select(n => new UixTabItem(n)).ToArray(), 2,
            i => context.ReportClick($"Combat Overhaul armor tab: tab {tabNames[i]} (preview only)"), At(x, y, g.Tabs), UixTabsVariant.Underline,
            tabHeight: UixCharacterDialogLayout.TabHeight);

        void Text(string text, UixRect r, string cls, EnumTextOrientation orientation)
        {
            if (Shown(r))
            {
                composer.AddInteractiveElement(new UixStaticText(context.Capi, text, At(x, y, W(r)), UixTextSize.Sm, styleClass: cls, wrap: false)
                {
                    Orientation = orientation,
                });
            }
        }
        Text(tierText, t.TierLabel, UixFormStyles.LabelClass, EnumTextOrientation.Left);
        composer.AddUixSlider(UixCombatOverhaulArmorCompat.MinTier, UixCombatOverhaulArmorCompat.MaxTier, UixCombatOverhaulArmorCompat.DefaultTier,
            tier => context.ReportClick($"Combat Overhaul armor tab: attack tier {tier:0} (preview only)"), At(x, y, W(t.TierSlider)),
            UixCombatOverhaulArmorCompat.TierStep, "{v}", UixSliderTooltip.Auto, UixCombatOverhaulArmorTabLayout.TierValueWidth);
        int mode = 0;
        UixButton? button = null;
        button = new UixButton(context.Capi, modes[0], () =>
        {
            mode = (mode + 1) % modes.Length;
            button!.Text = modes[mode];
            return true;
        }, At(x, y, W(t.ModeButton)), UixButtonVariant.Secondary, UixButtonSize.Sm);
        composer.AddInteractiveElement(button);
        Text(bodyParts, t.BodyPartsLegend, UixFormStyles.LabelMutedClass, EnumTextOrientation.Center);
        Text(L(UixCombatOverhaulArmorCompat.LegendMiddleLangKey, "Layers"), t.LayersLegend, UixFormStyles.LabelMutedClass, EnumTextOrientation.Center);
        for (int i = 0; i < damage.Count; i++)
        {
            Text(damage[i], damage.Count == UixCombatOverhaulArmorCompat.StatColumns ? t.DamageLegends[i] : t.DamageLegendSpan,
                UixFormStyles.LabelMutedClass, EnumTextOrientation.Center);
        }
        // Sample raw factors (their GetDamageReductionFactor per piercing / slashing / blunt), shown as "Armor protection".
        float[][] factors =
        {
            new[] { 0.38f, 0.42f, 0.59f }, new[] { 1f, 1f, 1f }, new[] { 1f, 1f, 1f }, new[] { 0.26f, 0.30f, 0.48f },
            new[] { 0.88f, 0.88f, 0.92f }, new[] { 1f, 1f, 1f }, new[] { 0.88f, 0.88f, 0.92f }, new[] { 1f, 1f, 1f },
        };
        for (int zone = 0; zone < UixCombatOverhaulArmorCompat.Zones; zone++)
        {
            Text(zones[zone], t.ZoneLabels[zone], UixFormStyles.LabelClass, EnumTextOrientation.Right);
            string[] stats = UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.OnlyArmor, factors[zone][0], factors[zone][1],
                factors[zone][2]);
            for (int column = 0; column < stats.Length; column++)
            {
                Text(stats[column], t.Stat(zone, column), UixFormStyles.LabelClass, EnumTextOrientation.Center);
            }
        }
        ComposeEnvironmentStrip(composer, theme, env, envLines, x, y);
    }

    /// <summary>An invisible hover area (a tooltip target over a preview slot); leaves presses unhandled.</summary>
    private sealed class ShowcaseHoverArea : BetterUIX.Controls.Core.UixPassiveElement
    {
        public ShowcaseHoverArea(ICoreClientAPI capi, ElementBounds bounds)
            : base(capi, bounds)
        {
        }

        public override void ComposeElements(Cairo.Context ctxStatic, Cairo.ImageSurface surface) => Bounds.CalcWorldBounds();
    }

    /// <summary>Vanilla's environment text (lang <c>character-envtext</c>) with sample values.</summary>
    private static string SampleEnvironmentText()
    {
        string rain = L("freq-common", "Common");
        return Lang.HasTranslation("character-envtext")
            ? Lang.Get("character-envtext", "15. May, Year 1, 08:20", "18°C", rain)
            : "Date: 15. May, Year 1, 08:20\nOutside Temperature: 18°C\nRainfall in this Area: " + rain;
    }

    /// <summary>The environment strip like <c>UixCharacterEnvironment</c> composes it (panel, heading, label / value rows).</summary>
    private static void ComposeEnvironmentStrip(GuiComposer composer, UixTheme theme, UixCharacterEnvironmentGeometry env,
        UixEnvironmentLine[] lines, double x, double y)
    {
        float lineHeight = (float)UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        float textOffset = MathF.Max(0f, MathF.Floor((UixCharacterEnvironmentLayout.RowHeight - lineHeight) / 2f));
        composer.AddUixPanel(At(x, y, env.Panel));
        composer.AddUixLabel(L("Environment", "Environment"), ElementBounds.Fixed(x + env.Header.X, y + env.Header.Y + textOffset, env.Header.Width, 0),
            UixTextSize.Sm, theme.Typography.ButtonWeight);
        for (int i = 0; i < lines.Length; i++)
        {
            UixEnvironmentRow r = env.Rows[i];
            if (!lines[i].IsNote)
            {
                composer.AddUixLabel(lines[i].Label, ElementBounds.Fixed(x + r.Label.X, y + r.Label.Y + textOffset, r.Label.Width, 0), UixTextSize.Sm,
                    null, UixLabelTone.Muted);
            }
            composer.AddUixLabel(lines[i].Value, ElementBounds.Fixed(x + r.Value.X, y + r.Value.Y + textOffset, r.Value.Width, 0), UixTextSize.Sm);
        }
    }

    /// <summary>The preview drawer's rows (labels and sample values like a fresh survival character; bars: value / 1500).</summary>
    private static readonly (UixStatsDrawerRowKind Kind, string LangKey, string Fallback, string Value)[] DrawerRows =
    {
        (UixStatsDrawerRowKind.Header, "playerinfo-nutrition", "Nutrition", ""),
        (UixStatsDrawerRowKind.Bar, "playerinfo-nutrition-Freeza", "Fruit", "900"),
        (UixStatsDrawerRowKind.Bar, "playerinfo-nutrition-Vegita", "Vegetables", "420"),
        (UixStatsDrawerRowKind.Bar, "playerinfo-nutrition-Krillin", "Grain", "1250"),
        (UixStatsDrawerRowKind.Bar, "playerinfo-nutrition-Cell", "Protein", "260"),
        (UixStatsDrawerRowKind.Bar, "playerinfo-nutrition-Dairy", "Dairy", "0"),
        (UixStatsDrawerRowKind.Header, "Physical", "Physical", ""),
        (UixStatsDrawerRowKind.Value, "Health Points", "Health Points", "12.5 / 15"),
        (UixStatsDrawerRowKind.Value, "Satiety", "Satiety", "1120 / 1500"),
        (UixStatsDrawerRowKind.Value, "Body Temperature", "Body Temperature", "37°C"),
        (UixStatsDrawerRowKind.Value, "Walk speed", "Walk speed", "100%"),
        (UixStatsDrawerRowKind.Value, "Healing effectivness", "Healing effectiveness", "100%"),
        (UixStatsDrawerRowKind.Value, "Hunger rate", "Hunger rate", "100%"),
        (UixStatsDrawerRowKind.Value, "Ranged Accuracy", "Ranged Accuracy", "100%"),
        (UixStatsDrawerRowKind.Value, "Ranged Charge Speed", "Ranged Charge Speed", "100%"),
    };

    /// <summary>Max of the preview's nutrition bars (vanilla: max saturation, ticks every max / 10).</summary>
    private const float DrawerBarMax = 1500f;

    /// <summary>The stats drawer at (x, y) like <c>UixCharacterStatsDrawer</c> composes it (real UixStatbars and the real toggle tab).</summary>
    private static void ComposeStatsDrawer(GuiComposer composer, ShowcaseViewContext context, UixCharacterStatsDrawerGeometry d, double x, double y,
        Action toggle)
    {
        UixTheme theme = context.Theme;
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, d.Width, d.Height), null, d.Width, d.Height,
            Array.Empty<PreviewPart>(), context.ReportClick));
        float lineHeight = (float)UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        float textOffset = UixCharacterStatsDrawerLayout.LabelTextOffset(UixCharacterStatsDrawerLayout.RowHeight, lineHeight);
        double cx = x + d.Viewport.X;
        double cy = y + d.Viewport.Y;
        var bars = new List<(UixStatbar Bar, float Value)>();
        for (int i = 0; i < DrawerRows.Length && i < d.Rows.Count; i++)
        {
            (UixStatsDrawerRowKind kind, string langKey, string fallback, string value) = DrawerRows[i];
            UixStatsDrawerRow r = d.Rows[i];
            string label = L(langKey, fallback);
            // The drawer's labels: vanilla static texts (UixStaticText) in one-row label boxes.
            UixRect box = UixCharacterStatsDrawerLayout.LabelBox(r);
            composer.AddUixStaticText(label, ElementBounds.Fixed(cx + box.X, cy + box.Y, box.Width, box.Height), UixTextSize.Sm,
                kind == UixStatsDrawerRowKind.Header ? theme.Typography.ButtonWeight : null,
                kind == UixStatsDrawerRowKind.Bar || kind == UixStatsDrawerRowKind.Value ? UixFormStyles.LabelMutedClass : UixFormStyles.LabelClass);
            if (kind == UixStatsDrawerRowKind.Bar)
            {
                var bar = new UixStatbar(context.Capi, ElementBounds.Fixed(cx + r.Value.X, cy + r.Value.Y, r.Value.Width, r.Value.Height), GuiStyle.FoodBarColor);
                composer.AddInteractiveElement(bar);
                bars.Add((bar, float.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));
            }
            else if (kind == UixStatsDrawerRowKind.Value)
            {
                composer.AddUixLabel(value, ElementBounds.Fixed(cx + r.Value.X, cy + r.Value.Y + textOffset, r.Value.Width, 0), UixTextSize.Sm);
            }
        }
        composer.AddInteractiveElement(new ShowcaseStatbarValues(context.Capi, bars, DrawerBarMax));
        composer.AddInteractiveElement(new UixDrawerToggle(context.Capi, At(x, y, d.Toggle), expanded: true, toggle));
    }

    private static void AddColumn(List<PreviewPart> parts, UixRect column, DummyInventory inventory, int[] slotIds)
    {
        for (int i = 0; i < slotIds.Length; i++)
        {
            parts.Add(new SlotPart(new UixRect(column.X, column.Y + i * UixSlotGridDialogLayout.Pitch, UixSlotGridDialogLayout.Pitch,
                UixSlotGridDialogLayout.Pitch), inventory[slotIds[i]]));
        }
    }

    /// <summary>The death screen card (3 lives left, multiplayer: Respawn + Rage Quit) centred on a backdrop standing in for the screen.</summary>
    private static void ComposeDeathScreen(GuiComposer composer, ShowcaseViewContext context, Flow row, double width)
    {
        UixTheme theme = context.Theme;
        const int lives = 3;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        double areaWidth = Math.Min(width, 480);
        string title = Lang.Get(UixDeathScreenLayout.TitleLangKey(UixDeathScreenLayout.TitleKind(lives)), lives);
        float cardWidth = UixDeathScreenLayout.Width((float)areaWidth);
        float titleHeight = (float)Math.Ceiling(UixLabel.Measure(title, UixTextSize.Lg, theme.Typography.HeadingWeight,
            UixDeathScreenLayout.ContentWidth(cardWidth), theme).Height);
        float lineHeight = (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, null, theme));
        UixDeathScreenGeometry g = UixDeathScreenLayout.Compute(UixDeathScreenLayout.Actions(lives, singleplayer: false), titleHeight, lineHeight,
            UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height, (float)areaWidth * scale, (float)DeathBackdropHeight * scale, scale);

        (double x, double y) = row.Place("Death screen (3 lives left)", areaWidth, DeathBackdropHeight);
        composer.AddInteractiveElement(new ShowcaseBackdrop(context.Capi, ElementBounds.Fixed(x, y, areaWidth, DeathBackdropHeight)));
        double cx = x + Math.Floor((areaWidth - g.Width) / 2);
        double cy = y + Math.Floor((DeathBackdropHeight - g.Height) / 2 + g.OffsetY);
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(cx, cy, g.Width, g.Height), null, g.Width, g.Height,
            Array.Empty<PreviewPart>(), context.ReportClick));
        AddCentredLabel(composer, theme, title, cx, cy, g.Title, UixTextSize.Lg, UixLabelTone.Default, theme.Typography.HeadingWeight);
        AddCentredLabel(composer, theme, Lang.Get("ingame-minutes-left-for-player-revival", 42), cx, cy, g.Countdown, UixTextSize.Sm, UixLabelTone.Muted);
        foreach (UixDeathScreenButton button in g.Buttons)
        {
            bool respawn = button.Action == UixDeathScreenAction.Respawn;
            string label = Lang.Get(respawn ? UixDeathScreenLayout.RespawnLangKey(false) : "Rage Quit");
            AddReportButton(composer, context, label, $"Death screen: {label} (preview only)", cx + button.Rect.X, cy + button.Rect.Y, button.Rect.Width,
                button.Rect.Height, respawn ? UixButtonVariant.Primary : UixButtonVariant.Outline);
        }
    }

    /// <summary>A label centred (horizontally, wrapped to the rect's width) in a layout rect at (x, y).</summary>
    private static void AddCentredLabel(GuiComposer composer, UixTheme theme, string text, double x, double y, UixRect r, UixTextSize size,
        UixLabelTone tone, UixFontWeight? weight = null)
    {
        (double w, _) = UixLabel.Measure(text, size, weight, r.Width, theme);
        double width = Math.Min(r.Width, Math.Ceiling(w) + 2);
        composer.AddUixLabel(text, ElementBounds.Fixed(x + r.X + Math.Max(0, (r.Width - width) / 2), y + r.Y, width, 0), size, weight, tone);
    }

    // ---------- Restyled vanilla elements ----------

    /// <summary>Vanilla defaults of the restyled elements (not BetterUIX constants): switch square, slot padding, scrollbar width.</summary>
    private const double VanillaSwitchSize = 30;
    private const double VanillaSwitchPadding = 4;
    private const double CompactScrollbarWidth = 10;
    private const double LegacyHeight = 130;
    private const double ShadePadding = 8;
    private const double LegacyInsetWidth = 180;
    private const double LegacyBarGap = 4;
    private const double LegacySwitchGap = 12;
    private const double LegacyButtonGap = 12;
    private const double LegacyButtonWidth = 140;
    private const double LegacyButtonHeight = 40;
    private const double LegacySmallButtonWidth = 110;
    private const double LegacySmallButtonHeight = 30;
    private const double LegacySliderWidth = 200;
    private const double LegacySliderHeight = 20;
    private const double LegacySliderGap = 24;

    /// <summary>Width of the dev tool tabs demo (vanilla's editors use 300; the tabs are right-aligned in it).</summary>
    private const double DevToolTabsWidth = 220;

    /// <summary>The Transform Editor's first four tab names (vanilla lang keys).</summary>
    private static readonly string[] DevToolTabLangKeys =
    {
        "transform-guiTransform", "transform-tpHandTransform", "transform-tpOffHandTransform", "transform-groundTransform",
    };

    private const double LegacyFieldWidth = 160;
    private const double LegacyFieldHeight = 30;
    private const double LegacyToggleWidth = 90;
    private const double LegacyTextAreaHeight = 60;

    /// <summary>The demo dropdown options (values = names).</summary>
    private static readonly string[] LegacyDropOptions = { "Granite", "Andesite", "Basalt", "Peridotite" };

    /// <summary>Slot background colours of real vanilla slots (ItemSlot.HexBackgroundColor); null = plain slot.</summary>
    private static readonly string?[] LegacySlotColors = { null, "#c2ffe8", "#74ffca", "#b3975b", "#5fbed4" };

    /// <summary>The demo switches: initial state, enabled, and the name used in the click report.</summary>
    private static readonly (bool On, bool Enabled, string Name)[] LegacySwitches =
    {
        (false, true, "1 (starts off)"), (true, true, "2 (starts on)"), (false, false, "3 (disabled off)"), (true, false, "4 (disabled on)"),
    };

    private static void ComposeLegacyElements(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        ICoreClientAPI capi = context.Capi;

        // Dialog backgrounds (static: hosted so they scroll with the view). Details (stroke 5, alpha 0.75) are in the hint.
        (double x, double y) = row.Place("AddShadedDialogBG", 200, LegacyHeight);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, y, 200, LegacyHeight), ShadePadding,
            b => new GuiElementDialogBackground(capi, b, withTitlebar: false, strokeWidth: 5, alpha: 0.75f)));
        (x, y) = row.Place("AddDialogBG (no shade)", 200, LegacyHeight);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, y, 200, LegacyHeight), ShadePadding,
            b => new GuiElementDialogBackground(capi, b, withTitlebar: false, strokeWidth: 0, alpha: 1f) { Shade = false }));

        // Inset + vertical scrollbar, inset + compact scrollbar: each scrollbar right next to its inset.
        var scrollbars = new List<(GuiElementScrollbar, float, float)>();
        double full = GuiElementScrollbar.DefaultScrollbarWidth;
        (x, y) = row.Place("AddInset 0.85 + scrollbar", LegacyInsetWidth + LegacyBarGap + full, LegacyHeight);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, y, LegacyInsetWidth, LegacyHeight), 0,
            b => new GuiElementInset(capi, b, 4, 0.85f)));
        composer.AddVerticalScrollbar(_ => { }, ElementBounds.Fixed(x + LegacyInsetWidth + LegacyBarGap, y, full, LegacyHeight), "legacy-scrollbar");
        scrollbars.Add((composer.GetScrollbar("legacy-scrollbar"), (float)LegacyHeight, (float)LegacyHeight * 3f));
        (x, y) = row.Place("AddInset 0.5 + compact bar", LegacyInsetWidth + LegacyBarGap + CompactScrollbarWidth, LegacyHeight);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, y, LegacyInsetWidth, LegacyHeight), 0,
            b => new GuiElementInset(capi, b, 3, 0.5f)));
        composer.AddCompactVerticalScrollbar(_ => { }, ElementBounds.Fixed(x + LegacyInsetWidth + LegacyBarGap, y, CompactScrollbarWidth, LegacyHeight),
            "legacy-compact-scrollbar");
        scrollbars.Add((composer.GetCompactScrollbar("legacy-compact-scrollbar"), (float)LegacyHeight, (float)LegacyHeight * 2f));
        composer.AddInteractiveElement(new ShowcaseScrollbarFeeder(capi, scrollbars));

        // Switches: off, on, disabled off, disabled on (vanilla square 30, padding 4). The restyle reads GuiElementSwitch.On
        // every frame; a click (or Enter / Space while the switch has focus) toggles the enabled ones, as in vanilla.
        (x, y) = row.Place("AddSwitch (4 states)", LegacySwitches.Length * (VanillaSwitchSize + LegacySwitchGap) - LegacySwitchGap, VanillaSwitchSize);
        for (int i = 0; i < LegacySwitches.Length; i++)
        {
            (bool on, bool enabled, string name) = LegacySwitches[i];
            string key = "legacy-switch-" + i;
            composer.AddSwitch(value => context.ReportClick($"Vanilla switch {name}: {(value ? "on" : "off")}"),
                ElementBounds.Fixed(x + i * (VanillaSwitchSize + LegacySwitchGap), y, VanillaSwitchSize, VanillaSwitchSize), key, VanillaSwitchSize,
                VanillaSwitchPadding);
            GuiElementSwitch sw = composer.GetSwitch(key);
            sw.SetValue(on);
            sw.Enabled = enabled;
        }

        // Text buttons (RestyleTextButtons): AddButton, AddSmallButton, SetActive(true) and disabled small buttons, all vanilla
        // GuiElementTextButton (vanilla's fonts, text placement and bounds; only the body and the text colour are the button.secondary look).
        (string Label, bool Small, bool Active, bool Enabled)[] buttons =
        {
            ("AddButton", false, false, true), ("Small", true, false, true), ("Active", true, true, true), ("Disabled", true, false, false),
        };
        double buttonsWidth = LegacyButtonWidth + (buttons.Length - 1) * (LegacySmallButtonWidth + LegacyButtonGap);
        (x, y) = row.Place("AddButton / AddSmallButton (4 states)", buttonsWidth, LegacyButtonHeight);
        double bx = x;
        for (int i = 0; i < buttons.Length; i++)
        {
            (string label, bool small, bool active, bool enabled) = buttons[i];
            string key = "legacy-button-" + i;
            string report = "Vanilla button " + label;
            ActionConsumable onClick = () => { context.ReportClick(report); return true; };
            if (small)
            {
                composer.AddSmallButton(label, onClick, ElementBounds.Fixed(bx, y + (LegacyButtonHeight - LegacySmallButtonHeight) / 2,
                    LegacySmallButtonWidth, LegacySmallButtonHeight), EnumButtonStyle.Normal, key);
                bx += LegacySmallButtonWidth + LegacyButtonGap;
            }
            else
            {
                composer.AddButton(label, onClick, ElementBounds.Fixed(bx, y, LegacyButtonWidth, LegacyButtonHeight), EnumButtonStyle.Normal, key);
                bx += LegacyButtonWidth + LegacyButtonGap;
            }
            GuiElementTextButton button = composer.GetButton(key);
            button.SetActive(active);
            button.Enabled = enabled;
        }

        // The same vanilla buttons in a window whose buttons BetterUIX knows (LegacyTextButtonPatch.SetClass): BetterMods' license, open
        // mod page and performance dialogs (BetterModsDialogs) have one primary button and outline ones.
        (string Label, UixButtonVariant Variant, bool Enabled)[] known =
        {
            ("Cancel", UixButtonVariant.Outline, true), ("Open", UixButtonVariant.Primary, true), ("Accept", UixButtonVariant.Primary, false),
        };
        (x, y) = row.Place("AddSmallButton in BetterMods' dialogs", known.Length * (LegacySmallButtonWidth + LegacyButtonGap) - LegacyButtonGap, LegacyButtonHeight);
        for (int i = 0; i < known.Length; i++)
        {
            (string label, UixButtonVariant variant, bool enabled) = known[i];
            string key = "legacy-known-button-" + i;
            composer.AddSmallButton(label, () => { context.ReportClick("Vanilla button " + label); return true; },
                ElementBounds.Fixed(x + i * (LegacySmallButtonWidth + LegacyButtonGap), y + (LegacyButtonHeight - LegacySmallButtonHeight) / 2,
                    LegacySmallButtonWidth, LegacySmallButtonHeight), EnumButtonStyle.Normal, key);
            GuiElementTextButton button = composer.GetButton(key);
            button.Enabled = enabled;
            LegacyTextButtonPatch.SetClass(button, UixButtonStyles.ClassName(variant));
        }

        // Sliders (RestyleSliders): plain (unit %), alarm above 80, disabled; vanilla GuiElementSlider (height 20).
        (int Value, int? Alarm, bool Enabled, string Name)[] sliders = { (40, null, true, "plain"), (60, 80, true, "alarm 80"), (30, null, false, "disabled") };
        (x, y) = row.Place("AddSlider (plain, alarm, disabled)", sliders.Length * (LegacySliderWidth + LegacySliderGap) - LegacySliderGap, LegacySliderHeight);
        for (int i = 0; i < sliders.Length; i++)
        {
            (int value, int? alarm, bool enabled, string name) = sliders[i];
            string key = "legacy-slider-" + i;
            composer.AddSlider(v => { context.ReportClick($"Vanilla slider {name}: {v}%"); return true; },
                ElementBounds.Fixed(x + i * (LegacySliderWidth + LegacySliderGap), y, LegacySliderWidth, LegacySliderHeight), key);
            GuiElementSlider slider = composer.GetSlider(key);
            slider.SetValues(value, 0, 100, 1, "%");
            if (alarm is { } a)
            {
                slider.SetAlarmValue(a);
            }
            slider.Enabled = enabled;
        }

        // The same switch and slider in the rows of BetterMods' config editor (LegacySwitchPatch.SetLarge, LegacySliderPatch.SetTall): as
        // large as their box, the slider's value on its bar.
        const double rowControl = UixBetterModsEditorLayout.RowHeight;
        (x, y) = row.Place("Rows of BetterMods' config editor", 2 * (rowControl + LegacySwitchGap) + LegacySliderWidth, rowControl);
        for (int i = 0; i < 2; i++)
        {
            string key = "legacy-large-switch-" + i;
            composer.AddSwitch(value => context.ReportClick("Large switch: " + (value ? "on" : "off")),
                ElementBounds.Fixed(x + i * (rowControl + LegacySwitchGap), y, rowControl, rowControl), key, rowControl, VanillaSwitchPadding);
            composer.GetSwitch(key).SetValue(i == 1);
            LegacySwitchPatch.SetLarge(composer.GetSwitch(key));
        }
        composer.AddSlider(v => { context.ReportClick($"Tall slider: {v}%"); return true; },
            ElementBounds.Fixed(x + 2 * (rowControl + LegacySwitchGap), y, LegacySliderWidth, rowControl), "legacy-tall-slider");
        GuiElementSlider tall = composer.GetSlider("legacy-tall-slider");
        LegacySliderPatch.SetTall(tall);
        tall.SetValues(65, 0, 100, 1, "%");

        // What BetterUIX paints into BetterMods' Mod Profiles window: viewed profile, toggle-all box, version menu.
        (x, y) = row.Place("BetterMods' Mod Profiles (parts)", ShowcaseModProfileParts.Width, ShowcaseModProfileParts.Height);
        composer.AddInteractiveElement(new ShowcaseStaticHost(capi, ElementBounds.Fixed(x, y, ShowcaseModProfileParts.Width, ShowcaseModProfileParts.Height), 0,
            b => new ShowcaseModProfileParts(capi, b)));

        // Form elements (TODO-0208): real vanilla dropdowns, toggle / icon buttons and text fields, drawn by RestyleDropDowns /
        // RestyleToggleButtons / RestyleTextInputs (the UixDropDown / UixToggleButton / UixNumberEditor looks; behaviour vanilla's).
        ComposeLegacyFormElements(composer, context, row);

        // Vanilla slot grid with hex-tinted slots (empty, display only). Vanilla only renders the slots that lie inside the grid's
        // PARENT bounds (GuiElementItemSlotGridBase.RenderInteractiveElements: SlotBounds.PartiallyInside(Bounds.ParentBounds));
        // the scroll view's content bounds are one viewport high, so the grid gets its own parent bounds of exactly its size.
        int count = LegacySlotColors.Length;
        double slot = GuiElementPassiveItemSlot.unscaledSlotSize;
        double pitch = slot + GuiElementItemSlotGridBase.unscaledSlotPadding;
        double gridWidth = count * pitch - GuiElementItemSlotGridBase.unscaledSlotPadding;
        var inventory = new DummyInventory(capi, count);
        for (int i = 0; i < count; i++)
        {
            inventory[i].HexBackgroundColor = LegacySlotColors[i];
        }
        (x, y) = row.Place("AddItemSlotGrid, hex tints", gridWidth, slot);
        composer.BeginChildElements(ElementBounds.Fixed(x, y, gridWidth, slot))
            .AddItemSlotGrid(inventory, _ => { }, count, ElementBounds.Fixed(0, 0, gridWidth, slot), "legacy-slotgrid")
            .EndChildElements();
        GuiElementItemSlotGrid grid = composer.GetSlotGrid("legacy-slotgrid");
        grid.CanClickSlot = _ => false;
        grid.KeyboardControlEnabled = false;
        GuiElementItemSlotGridBase.UpdateLastSlotGridFlag(composer);

        // Dev tool dialog tabs (RestyleDevToolDialogs, run 2 item d1): the REAL element the Transform / Block Hitbox editors get, with the
        // Transform Editor's first four tab names; right-aligned in its bounds like vanilla (whose bounds end at the window's left edge).
        // The rail panel reaches PanelPadding above, below and left of the tabs, so the bounds start that far inside the slot.
        double pad = UixDevToolTabsLayout.PanelPadding;
        GuiTab[] devTabs = DevToolTabLangKeys.Select((langKey, i) => new GuiTab { DataInt = i, Name = Lang.Get(langKey) }).ToArray();
        double tabsHeight = devTabs.Length * (UixDevToolTabsLayout.TabHeight + UixDevToolTabsLayout.TabSpacing);
        (x, y) = row.Place("AddVerticalTabs (dev tool dialogs)", DevToolTabsWidth, tabsHeight + 2 * pad);
        composer.AddInteractiveElement(new UixDevToolTabs(capi, devTabs, ElementBounds.Fixed(x, y + pad, DevToolTabsWidth, tabsHeight),
            (_, tab) => context.ReportClick($"Dev tool tab: {tab.Name}")), "legacy-devtool-tabs");
    }

    private static void ComposeLegacyFormElements(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        double gap = LegacySwitchGap;
        (double x, double y) = row.Place("AddDropDown, AddMultiSelectDropDown", 2 * LegacyFieldWidth + gap, LegacyFieldHeight);
        composer.AddDropDown(LegacyDropOptions, LegacyDropOptions, 1, (value, _) => context.ReportClick($"Vanilla dropdown: {value}"),
            ElementBounds.Fixed(x, y, LegacyFieldWidth, LegacyFieldHeight), "legacy-dropdown");
        composer.AddMultiSelectDropDown(LegacyDropOptions, LegacyDropOptions, 0,
            (value, on) => context.ReportClick($"Vanilla multi-select dropdown: {value} {(on ? "on" : "off")}"),
            ElementBounds.Fixed(x + LegacyFieldWidth + gap, y, LegacyFieldWidth, LegacyFieldHeight), "legacy-multidropdown");

        // Toggleable text button, momentary text button, icon button, disabled toggle.
        (x, y) = row.Place("AddToggleButton, AddIconButton", 3 * LegacyToggleWidth + LegacyFieldHeight + 3 * gap, LegacyFieldHeight);
        CairoFont font = CairoFont.ButtonText();
        composer.AddToggleButton("Snap", font, on => context.ReportClick($"Vanilla toggle button: Snap {(on ? "on" : "off")}"),
            ElementBounds.Fixed(x, y, LegacyToggleWidth, LegacyFieldHeight), "legacy-toggle");
        composer.GetToggleButton("legacy-toggle").Toggleable = true;
        composer.AddToggleButton("Apply", font, _ => context.ReportClick("Vanilla toggle button: Apply (momentary)"),
            ElementBounds.Fixed(x + LegacyToggleWidth + gap, y, LegacyToggleWidth, LegacyFieldHeight), "legacy-momentary");
        composer.AddIconButton("plus", _ => context.ReportClick("Vanilla icon button: plus"),
            ElementBounds.Fixed(x + 2 * (LegacyToggleWidth + gap), y, LegacyFieldHeight, LegacyFieldHeight), "legacy-iconbutton");
        composer.AddToggleButton("Locked", font, _ => { }, ElementBounds.Fixed(x + 2 * (LegacyToggleWidth + gap) + LegacyFieldHeight + gap, y,
            LegacyToggleWidth, LegacyFieldHeight), "legacy-toggle-disabled");
        GuiElementToggleButton locked = composer.GetToggleButton("legacy-toggle-disabled");
        locked.Toggleable = true;
        locked.SetValue(true);
        locked.Enabled = false;

        // Text input with placeholder, number input, disabled text input, text area.
        (x, y) = row.Place("AddTextInput, AddNumberInput (+ disabled)", 3 * LegacyFieldWidth + 2 * gap, LegacyFieldHeight);
        composer.AddTextInput(ElementBounds.Fixed(x, y, LegacyFieldWidth, LegacyFieldHeight), _ => { }, CairoFont.TextInput(), "legacy-textinput");
        composer.GetTextInput("legacy-textinput").SetPlaceHolderText("Waypoint name");
        composer.AddNumberInput(ElementBounds.Fixed(x + LegacyFieldWidth + gap, y, LegacyFieldWidth, LegacyFieldHeight), _ => { }, CairoFont.TextInput(),
            "legacy-numberinput");
        composer.AddTextInput(ElementBounds.Fixed(x + 2 * (LegacyFieldWidth + gap), y, LegacyFieldWidth, LegacyFieldHeight), _ => { },
            CairoFont.TextInput(), "legacy-textinput-disabled");
        (x, y) = row.Place("AddTextArea", 2 * LegacyFieldWidth + gap, LegacyTextAreaHeight);
        composer.AddTextArea(ElementBounds.Fixed(x, y, 2 * LegacyFieldWidth + gap, LegacyTextAreaHeight), _ => { }, CairoFont.TextInput(), "legacy-textarea");
        bool initialised = false;
        composer.OnComposed += () =>
        {
            if (initialised)
            {
                return;
            }
            initialised = true;
            InitLegacyFormElements(composer);
        };
    }

    /// <summary>Sets the demo values of the restyled vanilla text fields (vanilla needs them composed first).</summary>
    private static void InitLegacyFormElements(GuiComposer composer)
    {
        composer.GetNumberInput("legacy-numberinput")?.SetValue("42");
        GuiElementTextInput disabled = composer.GetTextInput("legacy-textinput-disabled");
        disabled?.SetValue("Read only");
        if (disabled is not null)
        {
            disabled.Enabled = false;
        }
        composer.GetTextArea("legacy-textarea")?.SetValue("A vanilla text area: the field, focus ring and caret are themed.");
    }

    // ---------- Windows ----------

    private static void ComposeSlotGridWindow(GuiComposer composer, ShowcaseViewContext context, Flow row, string caption, string title,
        DummyInventory inventory, UixGridSize start, float reservedWidth)
    {
        (double x, double y) = row.Place(caption, reservedWidth, ReservedHeight);
        composer.AddInteractiveElement(new ShowcaseSlotGridWindow(context.Capi, ElementBounds.Fixed(x, y, reservedWidth, ReservedHeight), title,
            inventory, start, reservedWidth, ReservedHeight, context.ReportClick));
    }

    private static void ComposeQuern(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixQuernLayout l = UixMachineDialogLayout.Quern();
        DummyInventory inv = Inventory(context.Capi, 2, new Sample(0, "game:grain-spelt", false, 16), new Sample(1, "game:flour-spelt", false, 3));
        (double x, double y) = row.Place("Quern", l.Width, l.Height);
        var parts = new PreviewPart[]
        {
            new GaugePart(l.Progress, UixMachineGaugeKind.ProgressArrow, t => t % 4f / 4f),
            new SlotPart(l.InputSlot, inv[0]),
            new SlotPart(l.OutputSlot, inv[1]),
        };
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, l.Width, l.Height), L("Quern", "Quern"),
            l.Width, l.Height, parts, context.ReportClick));
    }

    private static void ComposeBarrel(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        // Seal grown to its label at the drawn font, like the real dialog (UixRowFit).
        UixBarrelLayout l = UixMachineDialogLayout.Barrel((float)UixButton.MeasureWidth(L("barrel-seal", "Seal"), null, UixButtonSize.Sm, context.Theme));
        DummyInventory inv = Inventory(context.Capi, 2, new Sample(0, "game:redmeat-raw", false, 4));
        (double x, double y) = row.Place("Barrel", l.Width, l.Height);
        // 10 of 50 litres (vanilla formula: stack / items per litre / capacity).
        float level = UixMachineGauges.LiquidFraction(1000, 100f, UixMachineGauges.LiquidCapacity(50, null));
        var parts = new PreviewPart[]
        {
            new SlotPart(l.InputSlot, inv[0]),
            new LiquidPart(l.Meter, level, UixColor.FromHex(WaterHex)),
            new InsetPart(l.ContentPanel),
        };
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, l.Width, l.Height), L("Barrel", "Barrel"),
            l.Width, l.Height, parts, context.ReportClick));
        composer.AddUixButton(L("barrel-seal", "Seal"), () =>
        {
            context.ReportClick("Barrel: Seal (preview only)");
            return true;
        }, At(x, y, l.SealButton), UixButtonVariant.Secondary, UixButtonSize.Sm);
        double line = Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, null, context.Theme));
        composer.AddUixLabel("Contents:", At(x, y, l.ContentText, line), UixTextSize.Sm);
        composer.AddUixLabel("10 litres of Water", ElementBounds.Fixed(x + l.ContentText.X, y + l.ContentText.Y + line, l.ContentText.Width, 0),
            UixTextSize.Sm);
        composer.AddUixLabel("Contents will seal into a recipe after the curing time.",
            ElementBounds.Fixed(x + l.ContentText.X, y + l.ContentText.Y + 3 * line, l.ContentText.Width, 0), UixTextSize.Sm, tone: UixLabelTone.Muted);
    }

    /// <summary>Sample recipe texts of the mixing bowl preview, as A Culinary Artillery writes them (cycled every <see cref="MixingBowlCycleMs"/>).</summary>
    private static readonly string[] MixingBowlSamples =
    {
        "Will create 4 servings of honey bread dough",
        "(Locked) Will create 4 servings of honey bread dough",
        "The item ratios are wrong for honey bread dough",
        "",
    };

    private const long MixingBowlCycleMs = 3000;

    /// <summary>
    /// A Culinary Artillery's mixing bowl as BetterUIX converts it: the real <see cref="UixRecipePreview"/> (fed sample texts through the same
    /// parser as in game) and real display-only slot grids, the pot grid with its <see cref="UixSlotHint"/>.
    /// </summary>
    private static void ComposeMixingBowl(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixMixingBowlGeometry l = UixMixingBowlLayout.Compute();
        ICoreClientAPI capi = context.Capi;
        (double x, double y) = row.Place("Mixing bowl", l.Width, l.Height);
        var parts = new PreviewPart[]
        {
            new GaugePart(l.Progress, UixMachineGaugeKind.ProgressArrow, t => t % 4f / 4f),
        };
        composer.AddInteractiveElement(new ShowcaseWindowPreview(capi, ElementBounds.Fixed(x, y, l.Width, l.Height), L("aculinaryartillery:mixingbowl-dialogtitle", "Mixing bowl"),
            l.Width, l.Height, parts, context.ReportClick));
        string lockedPrefix = UixLang.Template(UixMixingBowlCompat.LockedLangKey, "(Locked) ");
        string errorTemplate = UixLang.Template(UixMixingBowlCompat.RecipeErrorLangKey, UixMixingBowlCompat.RecipeErrorFallback);
        composer.AddInteractiveElement(new UixRecipePreview(capi, At(x, y, l.Preview),
            () => MixingBowlSamples[(int)(capi.ElapsedMilliseconds / MixingBowlCycleMs % MixingBowlSamples.Length)],
            raw => UixMixingBowlCompat.ParsePreview(raw, lockedPrefix, errorTemplate),
            L(UixMixingBowlDialog.EmptyLangKey, "Add ingredients"), L(UixMixingBowlDialog.LockedLangKey, "Locked")));
        DummyInventory ingredients = Inventory(capi, UixMixingBowlCompat.IngredientSlotCount, new Sample(0, "game:flour-spelt", false, 8),
            new Sample(1, "game:honeyportion", false, 2), new Sample(2, "game:waterportion", false, 4));
        composer.AddInteractiveElement(new ShowcaseSlotGrid(capi, ingredients, UixMixingBowlLayout.IngredientColumns, At(x, y, l.IngredientSlots),
            () => context.IsShowing(composer)));
        composer.AddInteractiveElement(new ShowcaseSlotGrid(capi, Inventory(capi, 1), 1, At(x, y, l.PotSlot), () => context.IsShowing(composer))
        {
            EmptySlotHint = new UixSlotHint(UixIcon.CookingPot, L(UixMixingBowlDialog.PotHintLangKey, "Cooking container")),
        });
        composer.AddInteractiveElement(new ShowcaseSlotGrid(capi, Inventory(capi, 1), 1, At(x, y, l.OutputSlot), () => context.IsShowing(composer)));
        GuiElementItemSlotGridBase.UpdateLastSlotGridFlag(composer);
    }

    private static void ComposeFirepit(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixFirepitLayout l = UixMachineDialogLayout.Firepit(4, true);
        DummyInventory inv = Inventory(context.Capi, 7,
            new Sample(0, "game:firewood", false, 6), new Sample(1, "game:claypot-burned", true, 1),
            new Sample(3, "game:redmeat-raw", false, 1), new Sample(4, "game:vegetable-carrot", false, 1), new Sample(5, "game:vegetable-carrot", false, 1));
        (double x, double y) = row.Place("Firepit (with a cooking pot)", l.Width, l.Height);
        var parts = new List<PreviewPart>
        {
            new GaugePart(l.Flame, UixMachineGaugeKind.Flame, t => 1f - t % 12f / 12f),
            new GaugePart(l.Progress, UixMachineGaugeKind.ProgressArrow, t => t % 6f / 6f),
        };
        for (int i = 0; i < 4; i++)
        {
            parts.Add(new SlotPart(new UixRect(l.CookingSlots.X + i % l.CookingColumns * UixMachineDialogLayout.Pitch,
                l.CookingSlots.Y + i / l.CookingColumns * UixMachineDialogLayout.Pitch, UixMachineDialogLayout.Pitch, UixMachineDialogLayout.Pitch), inv[3 + i]));
        }
        parts.Add(new SlotPart(l.FuelSlot, inv[0]));
        parts.Add(new SlotPart(l.OreSlot, inv[1]));
        parts.Add(new SlotPart(l.OutputSlot, inv[2]));
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, l.Width, l.Height), L("Firepit", "Firepit"),
            l.Width, l.Height, parts, context.ReportClick));
        composer.AddUixLabel("Contents: 3 ingredients. Will create 1 serving of Meat stew.", At(x, y, l.OutputText, 0),
            UixTextSize.Sm);
        AddCentred(composer, context.Theme, "612°C", x, y, l.OreTemperature);
        composer.AddUixLabel("740°C", At(x, y, l.FuelTemperature), UixTextSize.Sm, tone: UixLabelTone.Muted);
    }

    private static void ComposeToolMode(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        CairoFont nameFont = UixSelectorDialogs.NameFont(context.Theme);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float maxName = ToolModes.SelectMany(line => line).Max(m => (float)(nameFont.GetTextExtents(m.Name).Width / scale));
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(ToolModes.Select(line => line.Length).ToArray(), maxName);
        var parts = new List<PreviewPart>();
        for (int k = 0; k < ToolModes.Length; k++)
        {
            UixRect line = l.Line(k, ToolModes[k].Length);
            for (int n = 0; n < ToolModes[k].Length; n++)
            {
                parts.Add(new SlotPart(new UixRect(line.X + n * UixSelectorDialogLayout.Pitch, line.Y, UixSelectorDialogLayout.Pitch, UixSelectorDialogLayout.Pitch),
                    Glyph: ToolModes[k][n].Glyph, Name: ToolModes[k][n].Name));
            }
        }
        parts.Add(new HoverNamePart(l.Name, ToolModes[0][0].Name, Centered: true));
        (double x, double y) = row.Place("Tool mode", l.Width, l.Height);
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, l.Width, l.Height), null, l.Width, l.Height,
            parts, context.ReportClick));
    }

    private static void ComposeRecipeSelector(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(Recipes.Length);
        DummyInventory inv = Inventory(context.Capi, Recipes.Length, Recipes.Select((r, i) => new Sample(i, r.Code, false, 1)).ToArray());
        var parts = new List<PreviewPart> { new InsetPart(l.Inset) };
        for (int i = 0; i < Recipes.Length; i++)
        {
            parts.Add(new SlotPart(new UixRect(l.Grid.X + i % l.Columns * UixSelectorDialogLayout.Pitch, l.Grid.Y + i / l.Columns * UixSelectorDialogLayout.Pitch,
                UixSelectorDialogLayout.Pitch, UixSelectorDialogLayout.Pitch), inv[i], Name: Recipes[i].Name));
        }
        parts.Add(new HoverNamePart(l.Name, Recipes[0].Name));
        (double x, double y) = row.Place("Recipe selector", l.Width, l.Height);
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, l.Width, l.Height), L("Select Recipe", "Select Recipe"),
            l.Width, l.Height, parts, context.ReportClick));
        composer.AddUixLabel("Knap a flint stone into the outlined shape.", At(x, y, l.Description, 0), UixTextSize.Sm,
            tone: UixLabelTone.Muted);
        composer.AddUixLabel("Requires 1 x Flint", At(x, y, l.Ingredient, 0), UixTextSize.Sm);
    }

    /// <summary>The waypoint add / edit dialog with the same controls and rows as <c>UixWaypointDialogs.Build</c>.</summary>
    private static void ComposeWaypoint(GuiComposer composer, ShowcaseViewContext context, Flow row, bool edit)
    {
        ICoreClientAPI capi = context.Capi;
        UixTheme theme = context.Theme;
        string[] icons = AvailableIcons(capi);
        int iconCount = Math.Max(1, icons.Length);
        const double pad = UixWaypointDialogLayout.Padding;
        const double contentWidth = UixWaypointDialogLayout.ContentWidth;
        double width = UixWaypointDialogLayout.DialogWidth;
        double line = UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        double inputHeight = UixFormMetrics.Input(UixInputSize.Md, theme).Height;
        double buttonHeight = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        double switchRow = Math.Max(UixFormMetrics.SwitchHeight, line);
        float colorHeight = UixChoiceGrid.MeasureHeight((float)contentWidth, WaypointColors.Length, UixWaypointDialogLayout.ColorCell, UixWaypointDialogLayout.ColorGap);
        float iconHeight = UixChoiceGrid.MeasureHeight((float)contentWidth, iconCount, UixWaypointDialogLayout.IconCell, UixWaypointDialogLayout.IconGap);

        double ly = UixWaypointDialogLayout.ContentTop;
        double nameY = ly;
        ly += inputHeight + UixWaypointDialogLayout.RowGap;
        double switchY = ly;
        ly += switchRow + UixWaypointDialogLayout.RowGap;
        double colorLabelY = ly;
        ly += line + UixWaypointDialogLayout.LabelGap;
        double colorY = ly;
        ly += colorHeight + UixWaypointDialogLayout.RowGap + UixChoiceGrid.RingOffset + 2;
        double iconLabelY = ly;
        ly += line + UixWaypointDialogLayout.LabelGap;
        double iconY = ly;
        ly += iconHeight + UixWaypointDialogLayout.RowGap + 4;
        double buttonY = ly;
        double height = buttonY + buttonHeight + pad;

        string title = edit ? L("Modify waypoint", "Modify waypoint") : L("Add waypoint", "Add waypoint");
        (double x, double y) = row.Place(edit ? "Edit waypoint" : "Add waypoint", width, height);
        string Report(string what) => $"{(edit ? "Edit" : "Add")} waypoint: {what} (preview only)";

        composer.AddUixCard(ElementBounds.Fixed(x, y, width, height), elevation: 4f);
        composer.AddUixButton("", () =>
        {
            context.ReportClick(Report("close"));
            return true;
        }, ElementBounds.Fixed(x + width - UixWaypointDialogLayout.CloseRightInset - UixWaypointDialogLayout.CloseSize,
            y + (UixWaypointDialogLayout.TitleBarHeight - 1 - UixWaypointDialogLayout.CloseSize) / 2, UixWaypointDialogLayout.CloseSize,
            UixWaypointDialogLayout.CloseSize), UixButtonVariant.Ghost, UixButtonSize.Sm, icon: UixIcon.Close);
        composer.AddInteractiveElement(new UixTitleBar(capi, ElementBounds.Fixed(x, y, width, UixWaypointDialogLayout.TitleBarHeight), title,
            divider: true, draggable: false));

        composer.AddUixLabel(L("Name", "Name"), ElementBounds.Fixed(x + pad, y + nameY + (inputHeight - line) / 2, UixWaypointDialogLayout.LabelWidth, line),
            UixTextSize.Sm);
        composer.AddUixTextInput(ElementBounds.Fixed(x + pad + UixWaypointDialogLayout.LabelWidth, y + nameY, contentWidth - UixWaypointDialogLayout.LabelWidth,
            inputHeight), edit ? "Copper deposit" : "Home");
        composer.AddUixSwitch(L("Pinned", "Pinned"), edit, null, ElementBounds.Fixed(x + pad, y + switchY, 0, 0));
        if (!edit)
        {
            composer.AddUixSwitch(L("Suggest saved", "Suggest saved"), true, null, ElementBounds.Fixed(x + pad + contentWidth / 2, y + switchY, 0, 0));
        }

        composer.AddUixLabel(L("waypoint-color", "Colour"), ElementBounds.Fixed(x + pad, y + colorLabelY, contentWidth, line), UixTextSize.Sm);
        UixColor[] swatches = WaypointColors.Select(h => UixColor.FromHex(h)).ToArray();
        composer.AddUixChoiceGrid(ElementBounds.Fixed(x + pad, y + colorY, contentWidth, colorHeight), swatches.Length, UixWaypointDialogLayout.ColorCell,
            UixWaypointDialogLayout.ColorGap, swatches, selectedIndex: edit ? 1 : 6, onSelected: i => context.ReportClick(Report($"colour {WaypointColors[i]}")));

        composer.AddUixLabel(L("Icon", "Icon"), ElementBounds.Fixed(x + pad, y + iconLabelY, contentWidth, line), UixTextSize.Sm);
        if (icons.Length > 0)
        {
            var white = new double[] { 1, 1, 1, 1 };
            composer.AddUixChoiceGrid(ElementBounds.Fixed(x + pad, y + iconY, contentWidth, iconHeight), icons.Length, UixWaypointDialogLayout.IconCell,
                UixWaypointDialogLayout.IconGap, drawGlyph: (i, ctx, gx, gy, size) => capi.Gui.Icons.DrawIcon(ctx, IconKey(icons[i]), gx, gy, size, size, white),
                selectedIndex: Math.Min(edit ? 3 : 1, icons.Length - 1), onSelected: i => context.ReportClick(Report($"icon {icons[i]}")));
        }
        else
        {
            composer.AddUixLabel("No waypoint icons registered.", ElementBounds.Fixed(x + pad, y + iconY, contentWidth, line), UixTextSize.Sm,
                tone: UixLabelTone.Muted);
        }

        // As the real dialog: design width 100 as a minimum, grown to each label at the drawn font and fitted into the row (UixRowFit).
        string cancelText = L("Cancel", "Cancel");
        string deleteText = L("Delete", "Delete");
        string saveText = L("Save", "Save");
        float bw = (float)UixWaypointDialogLayout.ButtonWidth;
        float Measure(string label) => (float)UixButton.MeasureWidth(label, null, UixButtonSize.Md, theme);
        float[] design = edit ? new[] { bw, bw, bw } : new[] { bw, bw };
        float[] required = edit
            ? new[] { Measure(cancelText), Measure(deleteText), Measure(saveText) }
            : new[] { Measure(cancelText), Measure(saveText) };
        UixRect[] buttons = UixRowFit.Row(design, required, 1, 1, (float)(x + pad), (float)(y + buttonY), (float)contentWidth, (float)buttonHeight,
            UixGapRoles.ButtonRow);
        AddReportButton(composer, context, cancelText, Report("Cancel"), buttons[0].X, buttons[0].Y, buttons[0].Width, buttons[0].Height,
            UixButtonVariant.Outline);
        if (edit)
        {
            AddReportButton(composer, context, deleteText, Report("Delete"), buttons[1].X, buttons[1].Y, buttons[1].Width, buttons[1].Height,
                UixButtonVariant.Danger);
        }
        AddReportButton(composer, context, saveText, Report("Save"), buttons[^1].X, buttons[^1].Y, buttons[^1].Width, buttons[^1].Height,
            UixButtonVariant.Primary);
    }

    /// <summary>The world map window: frame chrome around a mock map, the layer sidebar and the real ore filter select.</summary>
    private static void ComposeWorldMap(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        int mapWidth = (int)Math.Min(560, context.Width - UixWorldMapSizing.ChromeWidth);
        var mapSize = new UixMapSize(mapWidth, 300);
        (double dialogWidth, double dialogHeight) = UixWorldMapSizing.DialogSize(mapSize);
        var map = new UixRect((float)UixWorldMapSizing.VanillaPadding, (float)(UixWorldMapSizing.VanillaMapTop + UixWorldMapSizing.VanillaPadding),
            mapSize.Width, mapSize.Height);

        var rows = new List<MapLayerRow>
        {
            new("Players", true), new("Creatures", false), new(L("maplayer-waypoints", "Waypoints"), true),
            new(L("maplayer-prospecting", "Prospecting"), true, hasExtras: true), new("Translocators", false),
        };
        string header = L("betteruix:maplayers-title", "Map layers");
        string extrasTitle = L("maplayer-prospecting", "Prospecting");
        CairoFont labelFont = UixMapLayerSidebar.LabelFont(theme);
        double widest = rows.Max(r => UixTextTexture.Measure(r.Name, labelFont).Width / (double)scale);
        double headerWidth = UixTextTexture.Measure(header, UixMapLayerSidebar.SectionFont(theme)).Width / (double)scale;
        float panelWidth = (float)UixMapSidebarLayout.Width(widest, headerWidth);
        double titleHeight = UixMapLayerSidebar.MeasureSectionTitle(extrasTitle, theme);
        double controlHeight = UixFormMetrics.Input(UixInputSize.Md, theme).Height;
        double extrasHeight = UixMapSidebarLayout.ExtrasHeight(titleHeight, controlHeight);

        (double x, double y) = row.Place("World map", dialogWidth, dialogHeight);
        var window = new ShowcaseMapWindow(context.Capi, ElementBounds.Fixed(x, y, dialogWidth, dialogHeight), L("World Map", "World Map"),
            (float)dialogWidth, (float)dialogHeight, map, panelWidth, rows, header, extrasTitle, extrasHeight, OreMarkers, context.ReportClick);
        composer.AddInteractiveElement(window);

        // The ore filter (vanilla OreMapLayer dropdown entries: "everything" + one entry per ore of the readings).
        UixOreFilterOptions options = UixOreFilterOptions.Build(new[] { new[] { "nativecopper", "cassiterite" }, new[] { "galena", "nativecopper" } },
            code => OreNames[Array.IndexOf(new[] { "nativecopper", "cassiterite", "galena" }, code)], L("worldmap-ores-everything", "Everything"), null);
        double sx = x + map.X + UixMapSidebarLayout.Inset + UixMapSidebarLayout.Padding;
        double sy = y + map.Y + UixMapSidebarLayout.Inset + UixMapSidebarLayout.RowsHeight(rows.Count, false) + UixMapSidebarLayout.ExtrasControlTop(titleHeight);
        composer.AddUixSelect(ElementBounds.Fixed(sx, sy, Math.Max(1, panelWidth - 2 * UixMapSidebarLayout.Padding), controlHeight),
            options.Labels.Select(l => new UixSelectOption(l)).ToArray(), options.SelectedIndex, index =>
            {
                window.OreFilterIndex = index;
                context.ReportClick($"Ore filter: {options.Labels[index]}");
            }, key: "iface-orefilter");
        window.OreFilter = composer.GetUixSelect("iface-orefilter");
    }

    // ---------- Helpers ----------

    /// <summary>Places captioned items left to right, wrapping to a new row when the width is used up.</summary>
    private sealed class Flow
    {
        private readonly GuiComposer composer;
        private readonly ShowcaseText text;
        private readonly double width;
        private readonly double top;
        private double x;
        private double y;
        private double rowHeight;

        public Flow(GuiComposer composer, ShowcaseText text, double width, double top)
        {
            this.composer = composer;
            this.text = text;
            this.width = width;
            this.top = top;
            y = top;
        }

        /// <summary>Adds the caption and returns where the item (below it) goes.</summary>
        public (double X, double Y) Place(string caption, double itemWidth, double itemHeight)
        {
            if (x > 0 && x + itemWidth > width)
            {
                y += rowHeight + ItemGap;
                x = 0;
                rowHeight = 0;
            }
            double itemY = text.Label(composer, caption, x, y, Math.Max(itemWidth, 120));
            double placedX = x;
            rowHeight = Math.Max(rowHeight, itemY - y + itemHeight);
            x += itemWidth + ItemGap;
            return (placedX, itemY);
        }

        public double End() => y == top && rowHeight == 0 ? top : y + rowHeight;
    }

    private static ElementBounds At(double x, double y, UixRect r) => ElementBounds.Fixed(x + r.X, y + r.Y, r.Width, r.Height);

    /// <summary>A layout rect at (x, y) with another height (0 = sized from the content).</summary>
    private static ElementBounds At(double x, double y, UixRect r, double height) => ElementBounds.Fixed(x + r.X, y + r.Y, r.Width, height);

    /// <summary>The game's translation of <paramref name="key"/> (unformatted, <see cref="UixLang"/>), or <paramref name="fallback"/> when the key is unknown.</summary>
    private static string L(string key, string fallback) => UixLang.Template(key, fallback);

    private static void AddCentred(GuiComposer composer, UixTheme theme, string text, double x, double y, UixRect r)
    {
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        double w = UixTextTexture.Measure(text, UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight)).Width / (double)scale;
        composer.AddUixLabel(text, ElementBounds.Fixed(x + r.X + Math.Max(0, (r.Width - w) / 2), y + r.Y, Math.Ceiling(w) + 2, r.Height), UixTextSize.Sm,
            tone: UixLabelTone.Muted);
    }

    private static void AddReportButton(GuiComposer composer, ShowcaseViewContext context, string label, string report, double x, double y, double w,
        double h, UixButtonVariant variant)
        => composer.AddUixButton(label, () =>
        {
            context.ReportClick(report);
            return true;
        }, ElementBounds.Fixed(x, y, w, h), variant, UixButtonSize.Md);

    private static DummyInventory Inventory(ICoreClientAPI capi, int size, params Sample[] samples)
    {
        var inventory = new DummyInventory(capi, size);
        foreach (Sample sample in samples)
        {
            if (sample.Slot >= 0 && sample.Slot < size && InventoryView.Stack(capi, sample) is { } stack)
            {
                inventory[sample.Slot].Itemstack = stack;
            }
        }
        return inventory;
    }

    private static DummyInventory ContainerInventory(ICoreClientAPI capi) => Inventory(capi, ContainerSlots,
        new Sample(0, "game:stick", false, 24), new Sample(1, "game:flint", false, 7), new Sample(2, "game:pickaxe-copper", false, 1, 0.6f),
        new Sample(3, "game:ingot-copper", false, 5), new Sample(4, "game:cobblestone-granite", true, 32), new Sample(5, "game:grain-spelt", false, 12),
        new Sample(6, "game:firewood", false, 8), new Sample(7, "game:charcoal", false, 10), new Sample(8, "game:knife-generic-flint", false, 1, 0.3f),
        new Sample(9, "game:bone", false, 3), new Sample(10, "game:drygrass", false, 20), new Sample(11, "game:redmeat-raw", false, 4),
        new Sample(12, "game:vegetable-carrot", false, 6), new Sample(13, "game:fruit-blueberry", false, 9),
        new Sample(14, "game:nugget-nativecopper", false, 14), new Sample(16, "game:flour-spelt", false, 4));

    private static DummyInventory CreatureInventory(ICoreClientAPI capi) => Inventory(capi, CreatureSlots,
        new Sample(0, "game:drygrass", false, 32), new Sample(1, "game:stick", false, 16), new Sample(2, "game:firewood", false, 12),
        new Sample(5, "game:flint", false, 4));

    private static string IconKey(string icon) => "wp" + icon.UcFirst();

    private static string[] AvailableIcons(ICoreClientAPI capi)
    {
        var custom = capi.Gui.Icons?.CustomIcons;
        return custom is null ? Array.Empty<string>() : WaypointIcons.Where(i => custom.ContainsKey(IconKey(i))).ToArray();
    }
}
