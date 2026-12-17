using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Vanilla;

/// <summary>Where a dialog sits on the screen: vanilla alignment plus a fixed offset (unscaled).</summary>
public readonly record struct UixDialogPlacement(EnumDialogArea Area, float OffsetX, float OffsetY);

/// <summary>
/// The geometry of the BetterUIX survival "Inventory and Crafting" window (vanilla <c>GuiDialogInventory</c>, survival and
/// guest mode); dialog-relative, unscaled.
/// </summary>
/// <param name="Width">Window width.</param>
/// <param name="Height">Window height.</param>
/// <param name="SlotCount">Backpack slots shown in the grid (bag slots excluded; clamped to 0..<see cref="UixSlotGridDialogLayout.MaxCount"/>).</param>
/// <param name="Rows">Rows needed for <see cref="SlotCount"/> slots in <see cref="UixInventoryDialogLayout.Columns"/> columns (at least 1).</param>
/// <param name="VisibleRows">Rows visible without scrolling (the window keeps this height whatever the bag slots).</param>
/// <param name="IsScrollable">More rows than visible.</param>
/// <param name="Inset">The subtle well around the visible backpack slots.</param>
/// <param name="Grid">The backpack slot grid element bounds (all rows, one pitch per slot).</param>
/// <param name="Clip">The visible window over <see cref="Grid"/>.</param>
/// <param name="Scrollbar">The scrollbar right of the inset (always present: vanilla's <c>"scrollbar"</c> key is kept).</param>
/// <param name="CraftingGrid">The 3 x 3 crafting grid (pitch cells), top-aligned with the first backpack row.</param>
/// <param name="OutputSlot">The crafting output slot (pitch cell), centred under the crafting grid.</param>
/// <param name="CraftingArrow">
/// The static down arrow from the crafting grid to the output slot (<see cref="UixMachineDialogLayout.ArrowHeadSize"/> wide,
/// <see cref="UixInventoryDialogLayout.CraftingArrowLength"/> high), centred in the gap between them; split it with
/// <see cref="UixInventoryDialogLayout.DownArrow"/>.
/// </param>
public readonly record struct UixInventoryDialogGeometry(
    float Width,
    float Height,
    int SlotCount,
    int Rows,
    int VisibleRows,
    bool IsScrollable,
    UixRect Inset,
    UixRect Grid,
    UixRect Clip,
    UixRect Scrollbar,
    UixRect CraftingGrid,
    UixRect OutputSlot,
    UixRect CraftingArrow);

/// <summary>
/// Pure layout of the BetterUIX survival inventory window: the backpack grid (vanilla 6 columns, bag slots 0..3 excluded,
/// 7 visible rows) in an inset well with a scrollbar, the 3 x 3 crafting grid to the right with the output slot under it
/// (a static down arrow between them), in the compact frame of <see cref="UixDialogShellLayout"/>. Slot pitch / scrollbar metrics are those of
/// <see cref="UixSlotGridDialogLayout"/>. All values are unscaled GUI units.
/// </summary>
public static class UixInventoryDialogLayout
{
    /// <summary>Backpack columns (vanilla).</summary>
    public const int Columns = 6;

    /// <summary>Backpack rows visible without scrolling (vanilla's clip is 6 x 7).</summary>
    public const int DefaultVisibleRows = 7;

    /// <summary>The first slots of the backpack inventory hold the bags; vanilla's grid excludes them.</summary>
    public const int BagSlotCount = 4;

    /// <summary>Crafting grid columns (and rows).</summary>
    public const int CraftingColumns = 3;

    /// <summary>Crafting input slots (ids 0..8 of the crafting inventory).</summary>
    public const int CraftingSlotCount = 9;

    /// <summary>The crafting output slot id in the crafting inventory.</summary>
    public const int OutputSlotId = 9;

    /// <summary>Gap between the scrollbar and the crafting grid.</summary>
    public const float CraftingGap = 20f;

    /// <summary>Length of the static crafting arrow (grid → output slot).</summary>
    public const float CraftingArrowLength = 32f;

    /// <summary>Gap between the crafting arrow and the crafting grid's visible bottom / the output slot.</summary>
    public const float CraftingArrowGap = 6f;

    /// <summary>Width of the crafting arrow's shaft (a thin pill; the chevron head's stroke is about 2 wide).</summary>
    public const float CraftingArrowShaftWidth = 3f;

    /// <summary>
    /// Gap between the crafting grid's visible bottom and the output slot: room for the crafting arrow (vanilla 20, no
    /// arrow). The window height is unchanged (the backpack inset is taller).
    /// </summary>
    public const float OutputGap = CraftingArrowLength + 2f * CraftingArrowGap;

    /// <summary>Vanilla's horizontal offset of the centred window (normal mouse mode).</summary>
    public const float CenterOffsetX = 20f;

    /// <summary>Vanilla's horizontal offset of the right-aligned window (immersive mouse mode).</summary>
    public const float ImmersiveOffsetX = -12f;

    /// <summary>The slots the backpack grid excludes (the bag slots 0..3).</summary>
    public static int[] BagSlots()
    {
        int[] slots = new int[BagSlotCount];
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = i;
        }
        return slots;
    }

    /// <summary>The crafting grid's slot ids (0..8).</summary>
    public static int[] CraftingSlots()
    {
        int[] slots = new int[CraftingSlotCount];
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = i;
        }
        return slots;
    }

    /// <summary>
    /// Slots an exclusion grid shows: the slots 0..<paramref name="inventoryCount"/>−1 that are not in
    /// <paramref name="excluded"/> (duplicates and out-of-range exclusions are ignored). Negative counts give 0.
    /// </summary>
    public static int VisibleSlotCount(int inventoryCount, IReadOnlyCollection<int>? excluded)
    {
        int count = Math.Max(0, inventoryCount);
        if (excluded is null || excluded.Count == 0)
        {
            return count;
        }
        var seen = new HashSet<int>();
        foreach (int slot in excluded)
        {
            if (slot >= 0 && slot < count)
            {
                seen.Add(slot);
            }
        }
        return count - seen.Count;
    }

    /// <summary>
    /// Vanilla's row count of the backpack, <c>ceil(inventory count / 6)</c> over the WHOLE inventory (bag slots included):
    /// vanilla stores it in its private <c>prevRows</c> and recomposes the window when it changes. Negative → 0.
    /// </summary>
    public static int VanillaRows(int inventoryCount)
    {
        int count = Math.Clamp(inventoryCount, 0, UixSlotGridDialogLayout.MaxCount);
        return (count + Columns - 1) / Columns;
    }

    /// <summary>Where the window sits: vanilla's right-middle (immersive mouse mode) or centre-middle placement.</summary>
    public static UixDialogPlacement Placement(bool immersiveMouseMode) => immersiveMouseMode
        ? new UixDialogPlacement(EnumDialogArea.RightMiddle, ImmersiveOffsetX, 0f)
        : new UixDialogPlacement(EnumDialogArea.CenterMiddle, CenterOffsetX, 0f);

    /// <summary>
    /// The window geometry for <paramref name="slotCount"/> backpack slots (bag slots already excluded) with
    /// <paramref name="visibleRows"/> visible rows (clamped to 1..<see cref="UixSlotGridDialogLayout.MaxCount"/>; the window
    /// keeps this height even when fewer rows are needed, like vanilla).
    /// </summary>
    public static UixInventoryDialogGeometry Compute(int slotCount, int visibleRows = DefaultVisibleRows)
    {
        const float pitch = UixSlotGridDialogLayout.Pitch;
        const float slotPadding = UixSlotGridDialogLayout.SlotPadding;
        const float pad = UixDialogShellLayout.InsetPadding;
        const float p = UixDialogShellLayout.Padding;
        const float top = UixDialogShellLayout.ContentTop;

        int count = Math.Clamp(slotCount, 0, UixSlotGridDialogLayout.MaxCount);
        int rows = UixSlotGridDialogLayout.RowsFor(count, Columns);
        int visible = Math.Clamp(visibleRows, 1, UixSlotGridDialogLayout.MaxCount);
        bool scrolls = rows > visible;

        float visibleWidth = Columns * pitch - slotPadding;
        float visibleHeight = visible * pitch - slotPadding;
        var inset = new UixRect(p, top, visibleWidth + 2f * pad, visibleHeight + 2f * pad);
        var grid = new UixRect(p + pad, top + pad, Columns * pitch, rows * pitch);
        var clip = new UixRect(p + pad, top + pad, Columns * pitch, visibleHeight);
        var scrollbar = new UixRect(inset.Right + UixSlotGridDialogLayout.ScrollbarGap, top, UixSlotGridDialogLayout.ScrollbarWidth, inset.Height);

        float craftX = scrollbar.Right + CraftingGap;
        var crafting = new UixRect(craftX, top + pad, CraftingColumns * pitch, CraftingColumns * pitch);
        float craftingBottom = crafting.Y + crafting.Height - slotPadding;
        var output = new UixRect(craftX + (CraftingColumns - 1) / 2 * pitch, craftingBottom + OutputGap, pitch, pitch);
        float arrowCenterX = output.X + (pitch - slotPadding) / 2f;
        var arrow = new UixRect(arrowCenterX - UixMachineDialogLayout.ArrowHeadSize / 2f, craftingBottom + CraftingArrowGap,
            UixMachineDialogLayout.ArrowHeadSize, CraftingArrowLength);

        float width = craftX + CraftingColumns * pitch - slotPadding + p;
        float height = Math.Max(inset.Bottom, output.Y + pitch - slotPadding) + p;
        return new UixInventoryDialogGeometry(width, height, count, rows, visible, scrolls, inset, grid, clip, scrollbar, crafting, output, arrow);
    }

    /// <summary>
    /// Splits a down-arrow rectangle (the <see cref="UixInventoryDialogGeometry.CraftingArrow"/>) into a shaft and a head,
    /// like <see cref="UixMachineDialogLayout.ProgressArrow"/> turned to point down: the head is a square of
    /// min(width, height, <see cref="UixMachineDialogLayout.ArrowHeadSize"/>) at the bottom, horizontally centred (the
    /// chevron is drawn centred in it); the shaft (<see cref="UixProgressArrowGeometry.Track"/>, width
    /// min(width, <see cref="CraftingArrowShaftWidth"/>), centred) runs from the top to the head's centre, where the
    /// chevron's arms meet it, so the two read as one arrow. Negative / non-finite sizes are treated as 0.
    /// </summary>
    public static UixProgressArrowGeometry DownArrow(UixRect rect)
    {
        static float Finite(float value) => float.IsFinite(value) ? value : 0f;
        float width = Math.Max(0f, Finite(rect.Width));
        float height = Math.Max(0f, Finite(rect.Height));
        float x = Finite(rect.X);
        float y = Finite(rect.Y);
        float head = Math.Min(Math.Min(width, UixMachineDialogLayout.ArrowHeadSize), height);
        float centerX = x + width / 2f;
        var headRect = new UixRect(centerX - head / 2f, y + height - head, head, head);
        float trackWidth = Math.Min(width, CraftingArrowShaftWidth);
        float trackHeight = Math.Max(0f, height - head / 2f);
        var track = new UixRect(centerX - trackWidth / 2f, y, trackWidth, trackHeight);
        return new UixProgressArrowGeometry(track, headRect);
    }
}

/// <summary>The geometry of the BetterUIX character window (vanilla <c>GuiDialogCharacter</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Window width.</param>
/// <param name="Height">Window height.</param>
/// <param name="Tabs">The tab list under the title bar.</param>
/// <param name="Content">The tab content area below the tabs (same size for every tab, so the window does not jump).</param>
/// <param name="ModTabArea">
/// The parent bounds handed to tab handlers that are not the character tab (mods): vanilla handlers place their content at
/// y <see cref="UixCharacterDialogLayout.VanillaTabContentTop"/>, so this area starts that far above <see cref="Content"/>; it
/// is inset by <see cref="UixCharacterDialogLayout.VanillaTabBleed"/> from the content's sides and bottom
/// (<see cref="UixCharacterDialogLayout.ModTabArea"/>).
/// </param>
/// <param name="ShowArmorSlots">Whether the armour column is shown.</param>
/// <param name="ArmorHead">Head armour slot (pitch cell; empty rect without armour slots).</param>
/// <param name="ArmorBody">Body armour slot.</param>
/// <param name="ArmorLegs">Leg armour slot.</param>
/// <param name="LeftSlots">The left gear column (6 pitch cells).</param>
/// <param name="Inset">The well behind the entity preview (vanilla's <c>insetSlotBounds</c>, 190 wide).</param>
/// <param name="RightSlots">The right gear column (6 pitch cells).</param>
public sealed record UixCharacterDialogGeometry(
    float Width,
    float Height,
    UixRect Tabs,
    UixRect Content,
    UixRect ModTabArea,
    bool ShowArmorSlots,
    UixRect ArmorHead,
    UixRect ArmorBody,
    UixRect ArmorLegs,
    UixRect LeftSlots,
    UixRect Inset,
    UixRect RightSlots)
{
    /// <summary>
    /// The horizontal span the environment card under the content follows (<see cref="UixCharacterEnvironmentLayout.Compute"/>): a hosted
    /// Character tab's frame (its outer inset, <see cref="UixHostedTabLayout.Frame"/>; <see cref="UixCharacterDialogLayout.WithColumn"/>), so
    /// the card's left and right edges line up with it. Empty (the default) = <see cref="Content"/>.
    /// </summary>
    public UixRect Column { get; init; }
}

/// <summary>
/// Pure layout and tab mapping of the BetterUIX character window: a compact tab strip (<see cref="TabHeight"/> tabs plus the
/// underline) at the shell's content top right under the compact title bar, then, <see cref="TabsContentGap"/> below the
/// underline, the character tab (armour column, left gear column, the entity preview well, right gear column; vanilla's
/// columns and 10-unit gaps, vanilla's size) centred both ways in a content area of at least <see cref="ContentWidth"/> x
/// <see cref="ContentHeight"/>, roomier than the columns and vanilla's 385 wide traits text need (the tab strip fits more tabs, mod
/// tabs get more room). All values are unscaled GUI units.
/// </summary>
public static class UixCharacterDialogLayout
{
    /// <summary>Gap between the columns (vanilla).</summary>
    public const float ColumnGap = 10f;

    /// <summary>Width of the entity preview well (vanilla <c>insetSlotBounds</c>; the preview is drawn relative to it).</summary>
    public const float InsetWidth = 190f;

    /// <summary>Rows of the gear columns.</summary>
    public const int SlotRows = 6;

    /// <summary>Vertical step between the armour slots (vanilla 102: rows 0, 2 and 4 of the gear columns).</summary>
    public const float ArmorRowStep = 102f;

    /// <summary>
    /// Minimum width of the mod tab area (<see cref="UixCharacterDialogGeometry.ModTabArea"/>; vanilla's traits tab puts its rich
    /// text 385 wide at x 0). The content is at least this plus <see cref="VanillaTabBleed"/> on both sides (in practice
    /// <see cref="ContentWidth"/> is wider, so the area is 434).
    /// </summary>
    public const float ModTabContentWidth = 385f;

    /// <summary>The y where vanilla tab handlers start their content inside the padded area (below vanilla's title bar).</summary>
    public const float VanillaTabContentTop = 25f;

    /// <summary>
    /// How far content laid out by vanilla's conventions reaches past the mod tab area's left, right and bottom edge. Vanilla hands
    /// tab handlers its padded area (20 units of dialog padding around it) and mods draw a little into that padding: Gourmand's
    /// clip starts 3 left of x 0 and ends 3 past <c>fixedWidth</c> / <c>fixedHeight</c>, the slot padding vanilla's own character tab
    /// grows its grids by. The area is inset by this much inside the content, so that bleed stays inside the content (not in the
    /// shell padding or the merged environment strip).
    /// </summary>
    public const float VanillaTabBleed = 3f;

    /// <summary>
    /// Height of the compact tabs (the <c>UixTabs</c> tab height override; the theme's 40-high underline tabs left a tall gap
    /// between the title bar and the tab labels).
    /// </summary>
    public const float TabHeight = 28f;

    /// <summary>Height of the whole tab strip: the tabs plus the 1-unit underline (pass it to <see cref="Compute"/>).</summary>
    public const float TabStripHeight = TabHeight + 1f;

    /// <summary>Gap between the tab underline and the tab content.</summary>
    public const float TabsContentGap = 4f;

    /// <summary>
    /// Width of the content area (every tab; the tab strip is as wide). About 12 % wider than the 391 the columns and vanilla's 385 traits
    /// text needed, so the tab strip has room for the vanilla tabs plus a mod tab or two (Gourmand was clipped) and mod tabs get more room;
    /// tabs that still do not fit scroll between the strip's overflow arrows (<see cref="UixTabOverflow"/>). Window 460 wide.
    /// </summary>
    public const float ContentWidth = 440f;

    /// <summary>
    /// Height of the content area (every tab). About 12 % taller than the gear columns (<see cref="ColumnsHeight"/>, 303); the Character
    /// tab's columns and preview well keep their vanilla size and are centred in it vertically (vanilla draws the player model at fixed
    /// offsets from the well's top-left, so the well does not grow). Window 423 high with the compact tab strip.
    /// </summary>
    public const float ContentHeight = 348f;

    /// <summary>
    /// Minimum width of the tab area when a hosted Character tab (another mod's patched <c>ComposeCharacterTab</c>) sizes the window
    /// (<see cref="ComputeForCharacterTab"/>): vanilla's traits text width, so every tab still fits; below the native Character tab's area, so
    /// the window can follow a narrower hosted frame and the environment card lines up with it.
    /// </summary>
    public const float MinCharacterTabAreaWidth = ModTabContentWidth;

    /// <summary>Minimum height of that tab area: vanilla's content top plus the gear columns (25 + 303).</summary>
    public const float MinCharacterTabAreaHeight =
        VanillaTabContentTop + SlotRows * UixSlotGridDialogLayout.Pitch - UixSlotGridDialogLayout.SlotPadding;

    /// <summary>
    /// How far the scrolling viewport of hosted tabs (<see cref="Viewport"/>) reaches right of the content into the shell padding: the
    /// padding minus the scroll view's edge inset, so its thumb (<see cref="UixScrollView.ThumbWidth"/>) sits in the padding, not over the
    /// hosted content (which cannot be laid out narrower).
    /// </summary>
    public const float ScrollbarOverhang = UixDialogShellLayout.Padding - UixScrollView.EdgeInset;

    /// <summary>Character inventory slot ids of the left gear column (vanilla order).</summary>
    public static int[] LeftSlotIds() => new[] { 0, 1, 2, 11, 3, 4 };

    /// <summary>Character inventory slot ids of the right gear column (vanilla order).</summary>
    public static int[] RightSlotIds() => new[] { 6, 7, 8, 10, 5, 9 };

    /// <summary>Character inventory slot ids of the head, body and legs armour slots.</summary>
    public static int[] ArmorSlotIds() => new[] { 12, 13, 14 };

    /// <summary>Width of the character tab's columns (armour column optional).</summary>
    public static float ColumnsWidth(bool showArmorSlots)
    {
        const float slot = UixSlotGridDialogLayout.Pitch - UixSlotGridDialogLayout.SlotPadding;
        float width = slot + ColumnGap + InsetWidth + ColumnGap + slot;
        return showArmorSlots ? width + slot + ColumnGap : width;
    }

    /// <summary>Height of the character tab's columns and preview well: <see cref="SlotRows"/> slots (303, vanilla's).</summary>
    public static float ColumnsHeight() => SlotRows * UixSlotGridDialogLayout.Pitch - UixSlotGridDialogLayout.SlotPadding;

    /// <summary>
    /// The window geometry; <paramref name="tabsHeight"/> is the height of the tab strip (normally <see cref="TabStripHeight"/>;
    /// negative / NaN → 0). The tabs start at <see cref="UixDialogShellLayout.ContentTop"/>, the content
    /// <see cref="TabsContentGap"/> below them. The mod tab area starts <see cref="VanillaTabContentTop"/> above the content, so a
    /// vanilla tab handler's y 25 lands right under the tabs, and is inset by <see cref="VanillaTabBleed"/> from the content's left,
    /// right and bottom edge (at least <see cref="ModTabContentWidth"/> wide), so content that bleeds past <c>fixedWidth</c> /
    /// <c>fixedHeight</c> like in vanilla's padded area stays inside the content. The content is at least <see cref="ContentWidth"/> x
    /// <see cref="ContentHeight"/> (and at least the columns); the Character tab's block is centred in it both ways.
    /// </summary>
    public static UixCharacterDialogGeometry Compute(float tabsHeight, bool showArmorSlots)
    {
        float contentWidth = Math.Max(ContentWidth, Math.Max(ModTabContentWidth + 2f * VanillaTabBleed, ColumnsWidth(showArmorSlots)));
        float contentHeight = Math.Max(ContentHeight, ColumnsHeight());
        return Build(tabsHeight, showArmorSlots, contentWidth, contentHeight);
    }

    /// <summary>
    /// The window geometry sized for a hosted tab (another mod's tab, or the dialog's own patched <c>ComposeCharacterTab</c> hosted in the
    /// tab area): <see cref="UixCharacterDialogGeometry.ModTabArea"/> is <paramref name="areaWidth"/> x <paramref name="areaHeight"/> (the
    /// measured extent of the tab's content, <see cref="UixHostedTabLayout.Extent"/>), rounded up to whole units, at least the
    /// <see cref="Compute"/> area (the Character tab's size, so small tabs keep today's window) and at most what keeps the whole window
    /// within <paramref name="maxWindowWidth"/> x <paramref name="maxWindowHeight"/> (the screen, unscaled; when even the minimum does not
    /// fit, the minimum wins). The content grows by the same amount (the area keeps its vanilla offsets: <see cref="VanillaTabContentTop"/>
    /// above the content, <see cref="VanillaTabBleed"/> inside its sides and bottom); everything else follows <see cref="Compute"/>. Non-finite
    /// or negative sizes count as 0 (the minimum); non-finite or non-positive maxima as no limit.
    /// </summary>
    public static UixCharacterDialogGeometry ComputeForTabArea(float tabsHeight, bool showArmorSlots, float areaWidth, float areaHeight,
        float maxWindowWidth = float.PositiveInfinity, float maxWindowHeight = float.PositiveInfinity)
    {
        UixCharacterDialogGeometry min = Compute(tabsHeight, showArmorSlots);
        return ForArea(min, tabsHeight, showArmorSlots, areaWidth, areaHeight, maxWindowWidth, maxWindowHeight, min.ModTabArea.Width,
            min.ModTabArea.Height);
    }

    /// <summary>
    /// The fixed window geometry when the Character tab is hosted (another mod's patched <c>ComposeCharacterTab</c>): like
    /// <see cref="ComputeForTabArea"/> for the Character tab's measured area, but with the smaller minimum
    /// <see cref="MinCharacterTabAreaWidth"/> x <see cref="MinCharacterTabAreaHeight"/> (the window follows the hosted tab, also when it is
    /// narrower than BetterUIX's own Character tab), then <see cref="WithColumn"/> for <paramref name="frame"/> (the hosted tab's outer
    /// inset, area-relative; null = none). Every tab of the window uses this size; taller tabs scroll (<see cref="Viewport"/>).
    /// </summary>
    public static UixCharacterDialogGeometry ComputeForCharacterTab(float tabsHeight, bool showArmorSlots, float areaWidth, float areaHeight,
        float maxWindowWidth = float.PositiveInfinity, float maxWindowHeight = float.PositiveInfinity, UixRect? frame = null)
    {
        UixCharacterDialogGeometry min = Compute(tabsHeight, showArmorSlots);
        UixCharacterDialogGeometry g = ForArea(min, tabsHeight, showArmorSlots, areaWidth, areaHeight, maxWindowWidth, maxWindowHeight,
            MinCharacterTabAreaWidth, MinCharacterTabAreaHeight);
        return WithColumn(g, frame);
    }

    /// <summary>
    /// The window geometry for a native Character tab of its own size (BetterUIX's version of another mod's Character tab,
    /// <see cref="UixCombatOverhaulTabLayout.Window"/>): the content is exactly <paramref name="contentWidth"/> x <paramref name="contentHeight"/>
    /// (whole units up; non-finite or negative → 0), everything else as <see cref="Compute"/> (tab strip, mod tab area from the content; the
    /// vanilla Character block is laid out but unused). The caller keeps the content at least vanilla's mod tab width plus the bleed.
    /// </summary>
    public static UixCharacterDialogGeometry ComputeForContent(float tabsHeight, bool showArmorSlots, float contentWidth, float contentHeight)
        => Build(tabsHeight, showArmorSlots, WholeUp(contentWidth), WholeUp(contentHeight));

    /// <summary>
    /// <paramref name="g"/> with <see cref="UixCharacterDialogGeometry.Column"/> set to <paramref name="frame"/> (area-relative, e.g. a
    /// hosted Character tab's outer inset) moved into the window and clipped to the content horizontally (y and height: the content's).
    /// Null, a non-finite frame or one that leaves nothing inside the content: <paramref name="g"/> unchanged (the card follows the content).
    /// </summary>
    public static UixCharacterDialogGeometry WithColumn(UixCharacterDialogGeometry g, UixRect? frame)
    {
        ArgumentNullException.ThrowIfNull(g);
        if (frame is not { } f || !float.IsFinite(f.X) || !float.IsFinite(f.Width) || f.Width <= 0f)
        {
            return g;
        }
        float left = Math.Max(g.Content.X, g.ModTabArea.X + f.X);
        float right = Math.Min(g.Content.Right, g.ModTabArea.X + f.Right);
        return right - left <= 0f ? g : g with { Column = new UixRect(left, g.Content.Y, right - left, g.Content.Height) };
    }

    /// <summary>
    /// The clip of a hosted tab's scroll view (dialog-relative): the content, reaching <see cref="VanillaTabBleed"/> above it (vanilla
    /// tab content may start 3 above y 25, e.g. a frame at y 22; the tab strip ends <see cref="TabsContentGap"/> above the content) and
    /// <see cref="ScrollbarOverhang"/> right of it into the shell padding (the scroll thumb). Everything a hosted tab draws outside it is
    /// clipped and gets no pointer.
    /// </summary>
    public static UixRect Viewport(UixCharacterDialogGeometry g)
    {
        ArgumentNullException.ThrowIfNull(g);
        UixRect c = g.Content;
        return new UixRect(c.X, c.Y - VanillaTabBleed, c.Width + ScrollbarOverhang, c.Height + VanillaTabBleed);
    }

    /// <summary>The mod tab area (<see cref="UixCharacterDialogGeometry.ModTabArea"/>) relative to <see cref="Viewport"/>'s top-left (the scrolled content's origin).</summary>
    public static UixRect AreaInViewport(UixCharacterDialogGeometry g)
    {
        UixRect v = Viewport(g);
        UixRect a = g.ModTabArea;
        return new UixRect(a.X - v.X, a.Y - v.Y, a.Width, a.Height);
    }

    /// <summary>
    /// The scrolled content height of a hosted tab whose measured content reaches <paramref name="extentHeight"/> below the area's top
    /// (<see cref="UixHostedTabLayout.Extent"/>): from the viewport top to that bottom, at least the viewport's height (no scrolling when it
    /// fits). Non-finite or negative → the viewport's height.
    /// </summary>
    public static float ScrollContentHeight(UixCharacterDialogGeometry g, float extentHeight)
    {
        UixRect v = Viewport(g);
        float bottom = AreaInViewport(g).Y + (float.IsFinite(extentHeight) ? Math.Max(0f, extentHeight) : 0f);
        return Math.Max(v.Height, bottom);
    }

    /// <summary>
    /// The scrolled content width of a hosted tab whose measured content reaches <paramref name="extentWidth"/> right of the area's left
    /// (<see cref="UixHostedTabLayout.Extent"/>; TODO-0436): from the viewport's left to that right edge plus <see cref="ScrollbarOverhang"/>
    /// (the strip right of the content where the vertical thumb sits, so at full horizontal scroll the content's right edge lands on the
    /// content's right, clear of the thumb), at least the viewport's width. It scrolls (<see cref="UixScrollAxes.Bars"/>, with no extra
    /// vertical bar space: the overhang already holds that bar) only when the content reaches past the content's right edge. Non-finite or
    /// negative → the viewport's width.
    /// </summary>
    public static float ScrollContentWidth(UixCharacterDialogGeometry g, float extentWidth)
    {
        UixRect v = Viewport(g);
        float right = AreaInViewport(g).X + (float.IsFinite(extentWidth) ? Math.Max(0f, extentWidth) : 0f);
        return Math.Max(v.Width, right + ScrollbarOverhang);
    }

    /// <summary>
    /// The window for a tab area of <paramref name="areaWidth"/> x <paramref name="areaHeight"/> (whole units up), at least
    /// <paramref name="minW"/> x <paramref name="minH"/>, at most what fits <paramref name="maxWindowWidth"/> x <paramref name="maxWindowHeight"/>;
    /// <paramref name="min"/> itself when that is exactly its area.
    /// </summary>
    private static UixCharacterDialogGeometry ForArea(UixCharacterDialogGeometry min, float tabsHeight, bool showArmorSlots, float areaWidth,
        float areaHeight, float maxWindowWidth, float maxWindowHeight, float minW, float minH)
    {
        // Window chrome around the area (shell padding, bleed, tab strip and the y 25 overlap): the same for every area size.
        float maxW = Limit(maxWindowWidth, min.Width - min.ModTabArea.Width, minW);
        float maxH = Limit(maxWindowHeight, min.Height - min.ModTabArea.Height, minH);
        float w = Math.Clamp(WholeUp(areaWidth), minW, maxW);
        float h = Math.Clamp(WholeUp(areaHeight), minH, maxH);
        if (w == min.ModTabArea.Width && h == min.ModTabArea.Height)
        {
            return min;
        }
        // Inverse of ModTabArea: the area is the content minus the bleed on both sides, and reaches from VanillaTabContentTop above the
        // content to the bleed above the content's bottom.
        return Build(tabsHeight, showArmorSlots, w + 2f * VanillaTabBleed, h - VanillaTabContentTop + VanillaTabBleed);
    }

    /// <summary>The largest area size that keeps the window within <paramref name="maxWindow"/> (chrome subtracted), never below <paramref name="min"/>.</summary>
    private static float Limit(float maxWindow, float chrome, float min)
        => float.IsFinite(maxWindow) && maxWindow > 0f ? Math.Max(min, MathF.Floor(maxWindow - chrome)) : float.PositiveInfinity;

    /// <summary>Rounded up to a whole unit (R9); non-finite or negative → 0.</summary>
    private static float WholeUp(float value) => float.IsFinite(value) && value > 0f ? MathF.Ceiling(value) : 0f;

    private static UixCharacterDialogGeometry Build(float tabsHeight, bool showArmorSlots, float contentWidth, float contentHeight)
    {
        const float pitch = UixSlotGridDialogLayout.Pitch;
        const float slot = pitch - UixSlotGridDialogLayout.SlotPadding;
        const float p = UixDialogShellLayout.Padding;
        float tabsH = float.IsFinite(tabsHeight) ? Math.Max(0f, tabsHeight) : 0f;

        float columns = ColumnsWidth(showArmorSlots);
        var tabs = new UixRect(p, UixDialogShellLayout.ContentTop, contentWidth, tabsH);
        var content = new UixRect(p, tabs.Bottom + TabsContentGap, contentWidth, contentHeight);
        var modArea = ModTabArea(content);

        // The Character tab's block (armour, gear columns, preview well) keeps its vanilla size, centred in the content both ways.
        float columnsHeight = ColumnsHeight();
        float x = content.X + MathF.Floor((contentWidth - columns) / 2f);
        float y = content.Y + Math.Max(0f, MathF.Floor((contentHeight - columnsHeight) / 2f));
        UixRect head = default;
        UixRect body = default;
        UixRect legs = default;
        if (showArmorSlots)
        {
            head = new UixRect(x, y, pitch, pitch);
            body = new UixRect(x, y + ArmorRowStep, pitch, pitch);
            legs = new UixRect(x, y + 2f * ArmorRowStep, pitch, pitch);
            x += slot + ColumnGap;
        }
        var left = new UixRect(x, y, pitch, SlotRows * pitch);
        var inset = new UixRect(x + slot + ColumnGap, y, InsetWidth, columnsHeight);
        var right = new UixRect(inset.Right + ColumnGap, y, pitch, SlotRows * pitch);
        return new UixCharacterDialogGeometry(contentWidth + 2f * p, content.Bottom + p, tabs, content, modArea, showArmorSlots,
            head, body, legs, left, inset, right);
    }

    /// <summary>
    /// The parent area handed to mod tab handlers for <paramref name="content"/> (dialog-relative, unscaled): x inset by
    /// <see cref="VanillaTabBleed"/>, y <see cref="VanillaTabContentTop"/> above the content, width the content's minus the bleed on
    /// both sides, bottom the bleed above the content's bottom (sizes never negative): content width − 6 by content height + 22
    /// (434 x 370 in the window, armour slots or not). Vanilla's 1.22.7 equivalent is the padded area of
    /// <c>GuiDialogCharacter.ComposeGuis</c>: fixed sizing, <c>fixedWidth</c> / <c>fixedHeight</c> = the character tab's inner size
    /// (373 x 326 with armour slots, 312 x 326 without), 20 units of padding around it. The size differs; what is kept is vanilla's
    /// convention: content from y 25, laid out from <c>fixedWidth</c> / <c>fixedHeight</c>, with room for a small bleed past them.
    /// </summary>
    public static UixRect ModTabArea(UixRect content)
    {
        float top = content.Y - VanillaTabContentTop;
        return new UixRect(content.X + VanillaTabBleed, top, Math.Max(0f, content.Width - 2f * VanillaTabBleed),
            Math.Max(0f, content.Bottom - VanillaTabBleed - top));
    }

    /// <summary>
    /// The tab list index of the tab whose <c>DataInt</c> is <paramref name="currentTab"/> (vanilla stores the clicked tab's
    /// DataInt as the current tab), or −1 when none matches (or the list is null).
    /// </summary>
    public static int TabIndexForData(IReadOnlyList<int>? dataInts, int currentTab)
    {
        if (dataInts is null)
        {
            return -1;
        }
        for (int i = 0; i < dataInts.Count; i++)
        {
            if (dataInts[i] == currentTab)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// The render handler index for the current tab (vanilla: <c>rendertabhandlers[curTab]</c>): <paramref name="currentTab"/>
    /// when it is a valid index, else 0 (the character tab), or −1 when there are no handlers.
    /// </summary>
    public static int HandlerIndex(int currentTab, int handlerCount)
    {
        if (handlerCount <= 0)
        {
            return -1;
        }
        return currentTab >= 0 && currentTab < handlerCount ? currentTab : 0;
    }
}

/// <summary>The kind of a row of the character window's stats drawer (vanilla <c>CharacterExtraDialogs.ComposeStatsGui</c>).</summary>
public enum UixStatsDrawerRowKind
{
    /// <summary>A section heading (Nutrition, Physical).</summary>
    Header,

    /// <summary>A label with a stat bar (the five nutrition levels).</summary>
    Bar,

    /// <summary>A label with a value text (health, satiety, body temperature, walk speed, ...).</summary>
    Value,

    /// <summary>A full-width line without a value (vanilla's wetness text).</summary>
    Note,
}

/// <summary>
/// One laid-out stats drawer row, in content coordinates (relative to the top-left of the scrolling content, i.e. of
/// <see cref="UixCharacterStatsDrawerGeometry.Viewport"/> at scroll 0).
/// </summary>
/// <param name="Kind">The row kind.</param>
/// <param name="Row">The whole row.</param>
/// <param name="Label">The label (headers and notes: the whole row).</param>
/// <param name="Value">The bar (vertically centred, <see cref="UixCharacterStatsDrawerLayout.BarHeight"/> high) or the value text
/// rect; empty for headers and notes.</param>
public readonly record struct UixStatsDrawerRow(UixStatsDrawerRowKind Kind, UixRect Row, UixRect Label, UixRect Value);

/// <summary>The geometry of the character window's stats drawer; drawer-relative (its top-left = the window's top-right), unscaled.</summary>
/// <param name="Width">Drawer width (<see cref="UixCharacterStatsDrawerLayout.Width"/>).</param>
/// <param name="Height">Drawer height (the character window's height).</param>
/// <param name="Viewport">The visible content area (the clip when it scrolls).</param>
/// <param name="ContentHeight">Height of all rows.</param>
/// <param name="IsScrollable">The rows are taller than the viewport (a scrollbar is shown, the rows get narrower).</param>
/// <param name="Scrollbar">The scrollbar (empty when not scrollable).</param>
/// <param name="Rows">The rows, in the order asked for.</param>
/// <param name="Toggle">The collapse tab sticking out of the drawer's right edge.</param>
public sealed record UixCharacterStatsDrawerGeometry(
    float Width,
    float Height,
    UixRect Viewport,
    float ContentHeight,
    bool IsScrollable,
    UixRect Scrollbar,
    IReadOnlyList<UixStatsDrawerRow> Rows,
    UixRect Toggle);

/// <summary>
/// Pure layout of the character window's stats drawer: vanilla's separate "Stats" window (nutrition bars and physical stats)
/// turned into a panel attached to the right edge of the BetterUIX character window, as tall as the window, without its own
/// title bar. A small toggle tab (<see cref="ToggleRect"/>) on the right edge of the window (collapsed) or of the drawer
/// (expanded) opens / closes it; the state is remembered (<see cref="Encode"/> / <see cref="IsExpanded"/>). Rows scroll when
/// they do not fit. All values are unscaled GUI units.
/// </summary>
public static class UixCharacterStatsDrawerLayout
{
    /// <summary>Drawer width (vanilla's stats panel content is 235 wide inside 20-unit padding).</summary>
    public const float Width = 260f;

    /// <summary>Padding between the drawer edge and its rows (the compact shell padding).</summary>
    public const float Padding = UixDialogShellLayout.Padding;

    /// <summary>Height of a bar / value / note row.</summary>
    public const float RowHeight = 20f;

    /// <summary>Height of a section heading row.</summary>
    public const float HeaderHeight = 22f;

    /// <summary>Gap above every heading but the first.</summary>
    public const float SectionGap = UixGapRoles.CompactSection;

    /// <summary>Label column width of the nutrition bar rows (vanilla 90).</summary>
    public const float BarLabelWidth = 90f;

    /// <summary>Height of a nutrition bar (vanilla 8).</summary>
    public const float BarHeight = 8f;

    /// <summary>Label column width of the value rows (vanilla 140; room for "Healing effectiveness").</summary>
    public const float ValueLabelWidth = 150f;

    /// <summary>Gap between a label column and its bar / value.</summary>
    public const float ColumnGap = 8f;

    /// <summary>Width of the toggle tab sticking out of the right edge.</summary>
    public const float ToggleWidth = 14f;

    /// <summary>
    /// Outward-only hit slop of the toggle tab: 24 - <see cref="ToggleWidth"/>, added on the side away from the host (never over the
    /// host's content), so the 14 wide tab hits 24 wide (ST-03, D27). The tab is 48 tall, so no vertical slop.
    /// </summary>
    public const float ToggleHitSlop = 10f;

    /// <summary>
    /// The toggle tab's hit rect (render px): <paramref name="tab"/> widened by <see cref="ToggleHitSlop"/> x scale on its outer side only
    /// (<paramref name="outwardRight"/> = the tab sits outside the host's right edge, so the slop goes right; else left).
    /// </summary>
    public static UixRect ToggleHitRect(UixRect tab, bool outwardRight, float scale)
    {
        float slop = ToggleHitSlop * UixPixel.SafeScale(scale);
        return outwardRight
            ? new UixRect(tab.X, tab.Y, tab.Width + slop, tab.Height)
            : new UixRect(tab.X - slop, tab.Y, tab.Width + slop, tab.Height);
    }

    /// <summary>Height of the toggle tab (vertically centred on the edge).</summary>
    public const float ToggleHeight = 48f;

    /// <summary>Expanded unless the user collapsed it (vanilla always shows its stats window).</summary>
    public const bool DefaultExpanded = true;

    /// <summary>The key the expanded state is remembered under in the dialog size store (not a composer key).</summary>
    public const string StoreKey = "betteruix-character-stats-drawer";

    /// <summary>
    /// The toggle tab of a host <paramref name="hostWidth"/> x <paramref name="hostHeight"/> (the character window when collapsed,
    /// the drawer when expanded), host-relative: just outside the right edge, vertically centred (floored). Negative /
    /// non-finite sizes are treated as 0.
    /// </summary>
    public static UixRect ToggleRect(float hostWidth, float hostHeight)
    {
        float w = Finite(hostWidth);
        float h = Finite(hostHeight);
        return new UixRect(w, MathF.Floor((h - ToggleHeight) / 2f), ToggleWidth, ToggleHeight);
    }

    /// <summary>The drawer's top-left for a window at (<paramref name="windowX"/>, <paramref name="windowY"/>): flush with its right edge.</summary>
    public static (float X, float Y) Origin(float windowX, float windowY, float windowWidth)
        => (windowX + Math.Max(0f, windowWidth), windowY);

    /// <summary>
    /// The stored form of the expanded state for the dialog size store (columns 2 = expanded, 1 = collapsed; one row).
    /// </summary>
    public static UixGridSize Encode(bool expanded) => new(expanded ? 2 : 1, 1);

    /// <summary>The expanded state from a stored size (<see cref="Encode"/>); nothing stored → <see cref="DefaultExpanded"/>.</summary>
    public static bool IsExpanded(UixGridSize? stored) => stored is { } size ? size.Columns >= 2 : DefaultExpanded;

    /// <summary>
    /// How far off-screen (unscaled, to the left of the screen's origin) the collapsed drawer's hidden composer sits: collapsed, the
    /// <c>"playerstats"</c> composer still exists for mods (vanilla contract) but is disabled and moved out of reach, because a dialog
    /// counts a press inside any of its composers' bounds as handled, disabled or not.
    /// </summary>
    public const float HiddenOffset = 10000f;

    /// <summary>
    /// The drawer geometry for a character window <paramref name="windowHeight"/> high (negative / non-finite → 0; the drawer is
    /// at least 2 x <see cref="Padding"/> high) with the given rows (null → none). A heading gets <see cref="SectionGap"/> above
    /// it unless it is the first row. When the rows are taller than the viewport the drawer scrolls: the scrollbar
    /// (<see cref="UixSlotGridDialogLayout.ScrollbarWidth"/>) sits at the right padding edge and the rows get narrower.
    /// <paramref name="extraContentHeight"/> (negative / non-finite → 0) is room below the rows for rows other mods add through the
    /// vanilla contract (<see cref="ExtraContentHeight"/> of the last compose): it counts for the content height and the scroll
    /// decision, the rows themselves do not move.
    /// </summary>
    public static UixCharacterStatsDrawerGeometry Compute(float windowHeight, IReadOnlyList<UixStatsDrawerRowKind>? rows,
        float extraContentHeight = 0f)
    {
        const float p = Padding;
        float height = Math.Max(Finite(windowHeight), 2f * p);
        float viewportHeight = height - 2f * p;
        IReadOnlyList<UixStatsDrawerRowKind> kinds = rows ?? Array.Empty<UixStatsDrawerRowKind>();
        float contentHeight = ContentHeight(kinds) + Finite(extraContentHeight);
        bool scrolls = Scrolls(viewportHeight, contentHeight);
        float fullWidth = Width - 2f * p;
        float contentWidth = scrolls ? fullWidth - UixSlotGridDialogLayout.ScrollbarWidth - UixSlotGridDialogLayout.ScrollbarGap : fullWidth;
        UixRect scrollbar = scrolls
            ? new UixRect(Width - p - UixSlotGridDialogLayout.ScrollbarWidth, p, UixSlotGridDialogLayout.ScrollbarWidth, viewportHeight)
            : default;

        var laid = new UixStatsDrawerRow[kinds.Count];
        float y = 0f;
        for (int i = 0; i < kinds.Count; i++)
        {
            UixStatsDrawerRowKind kind = kinds[i];
            if (kind == UixStatsDrawerRowKind.Header && i > 0)
            {
                y += SectionGap;
            }
            float rowHeight = kind == UixStatsDrawerRowKind.Header ? HeaderHeight : RowHeight;
            var row = new UixRect(0f, y, contentWidth, rowHeight);
            laid[i] = kind switch
            {
                UixStatsDrawerRowKind.Bar => new UixStatsDrawerRow(kind, row, row with { Width = BarLabelWidth },
                    new UixRect(BarLabelWidth + ColumnGap, y + (rowHeight - BarHeight) / 2f, Math.Max(0f, contentWidth - BarLabelWidth - ColumnGap), BarHeight)),
                UixStatsDrawerRowKind.Value => new UixStatsDrawerRow(kind, row, row with { Width = ValueLabelWidth },
                    new UixRect(ValueLabelWidth + ColumnGap, y, Math.Max(0f, contentWidth - ValueLabelWidth - ColumnGap), rowHeight)),
                _ => new UixStatsDrawerRow(kind, row, row, default),
            };
            y += rowHeight;
        }
        return new UixCharacterStatsDrawerGeometry(Width, height, new UixRect(p, p, contentWidth, viewportHeight), contentHeight, scrolls,
            scrollbar, laid, ToggleRect(Width, height));
    }

    /// <summary>Height of the rows (headings after the first get <see cref="SectionGap"/> above them).</summary>
    public static float ContentHeight(IReadOnlyList<UixStatsDrawerRowKind>? rows)
    {
        if (rows is null)
        {
            return 0f;
        }
        float height = 0f;
        for (int i = 0; i < rows.Count; i++)
        {
            bool header = rows[i] == UixStatsDrawerRowKind.Header;
            height += (header ? HeaderHeight : RowHeight) + (header && i > 0 ? SectionGap : 0f);
        }
        return height;
    }

    /// <summary>The scroll range of a geometry: content height minus viewport height, at least 0.</summary>
    public static float MaxScroll(UixCharacterStatsDrawerGeometry geometry)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        return MaxScroll(geometry.Viewport.Height, geometry.ContentHeight);
    }

    /// <summary>The scroll range for a content height in a viewport: their difference, at least 0 (non-finite → 0).</summary>
    public static float MaxScroll(float viewportHeight, float contentHeight) => Math.Max(0f, Finite(contentHeight) - Finite(viewportHeight));

    /// <summary>Whether content <paramref name="contentHeight"/> high scrolls in a viewport <paramref name="viewportHeight"/> high (strictly taller; non-finite → 0).</summary>
    public static bool Scrolls(float viewportHeight, float contentHeight) => Finite(contentHeight) > Finite(viewportHeight);

    /// <summary>
    /// The label box of a row, content coordinates: the label column at the row's top, <see cref="RowHeight"/> high; a heading's box
    /// is the bottom <see cref="RowHeight"/> of its taller row. Every label box is one row pitch high, like vanilla's 20-unit label
    /// bounds, so a mod that lays out from them (<c>BelowCopy</c>, <c>CopyOffsetedSibling</c>, shifting <c>fixedY</c> by the bar
    /// spacing) lands on the next row.
    /// </summary>
    public static UixRect LabelBox(UixStatsDrawerRow row)
    {
        UixRect label = row.Label;
        float top = row.Kind == UixStatsDrawerRowKind.Header ? label.Y + Math.Max(0f, label.Height - RowHeight) : label.Y;
        return new UixRect(label.X, top, label.Width, RowHeight);
    }

    /// <summary>
    /// The vertical offset (unscaled, floored) of a text line <paramref name="lineHeight"/> high inside a label box
    /// <paramref name="boxHeight"/> high: centred in a one-line box, top-aligned (0) when the box holds two lines or more, never
    /// negative. Non-finite values → 0.
    /// </summary>
    public static float LabelTextOffset(float boxHeight, float lineHeight)
    {
        float box = Finite(boxHeight);
        float line = Finite(lineHeight);
        if (line <= 0f || box >= 2f * line)
        {
            return 0f;
        }
        return Math.Max(0f, MathF.Floor((box - line) / 2f));
    }

    /// <summary>
    /// The content height below the drawer's own rows (<paramref name="rowsHeight"/>) that other mods' elements need: the lowest
    /// bottom (top + height, content coordinates, unscaled) of <paramref name="boxes"/> minus the rows' height, rounded up to whole
    /// units, at least 0. Non-finite boxes are skipped; null / empty → 0.
    /// </summary>
    public static float ExtraContentHeight(float rowsHeight, IEnumerable<(float Top, float Height)>? boxes)
    {
        float rows = Finite(rowsHeight);
        float bottom = rows;
        if (boxes is not null)
        {
            foreach ((float top, float h) in boxes)
            {
                if (float.IsFinite(top) && float.IsFinite(h))
                {
                    bottom = Math.Max(bottom, top + Math.Max(0f, h));
                }
            }
        }
        // 0.01 tolerance: a bottom that is a whole unit plus float noise must not round up a whole extra unit.
        return Math.Max(0f, MathF.Ceiling(bottom - rows - 0.01f));
    }

    private static float Finite(float value) => float.IsFinite(value) ? Math.Max(0f, value) : 0f;
}

/// <summary>The death screen's title variant (vanilla <c>GuiDialogDead</c>).</summary>
public enum UixDeathTitleKind
{
    /// <summary>"Congratulations, you died!" (unlimited lives).</summary>
    Default,

    /// <summary>"Congratulations, you died! {0} lives left." (lives left &gt; 0).</summary>
    LivesLeft,

    /// <summary>"Congratulations, you died! Forever!" (no lives left).</summary>
    Forever,
}

/// <summary>A death screen button.</summary>
public enum UixDeathScreenAction
{
    Respawn,
    DeleteWorld,
    RageQuit,
}

/// <summary>A death screen button and where it goes (card-relative, unscaled).</summary>
public readonly record struct UixDeathScreenButton(UixDeathScreenAction Action, UixRect Rect);

/// <summary>The geometry of the BetterUIX death screen card; card-relative, unscaled.</summary>
/// <param name="Width">Card width.</param>
/// <param name="Height">Card height.</param>
/// <param name="OffsetY">Vertical offset of the centred card (vanilla 40 down, reduced so the card stays on screen).</param>
/// <param name="Title">The title text.</param>
/// <param name="Countdown">The revival countdown text (vanilla <c>"reviveCountdown"</c>).</param>
/// <param name="Buttons">The buttons, top to bottom.</param>
public sealed record UixDeathScreenGeometry(float Width, float Height, float OffsetY, UixRect Title, UixRect Countdown,
    IReadOnlyList<UixDeathScreenButton> Buttons);

/// <summary>
/// Pure logic of the BetterUIX death screen: vanilla's title / button selection (lives, single player) and the centred
/// card layout (title, countdown line, full-width stacked buttons), shrunk to fit small screens at any GUI scale.
/// </summary>
public static class UixDeathScreenLayout
{
    /// <summary>Card width when the screen allows it.</summary>
    public const float CardWidth = 360f;

    /// <summary>The narrowest card (tiny screens / huge GUI scales).</summary>
    public const float MinCardWidth = 240f;

    /// <summary>Padding inside the card.</summary>
    public const float Padding = UixGapRoles.CardPadding; // card family (STYLE-GUIDE 7.2), not the compact shell

    /// <summary>Gap between the title and the countdown line.</summary>
    public const float TitleGap = 6f;

    /// <summary>Gap between the countdown line and the first button.</summary>
    public const float ButtonsGap = UixGapRoles.StandardFooter;

    /// <summary>Gap between two buttons.</summary>
    public const float ButtonGap = UixGapRoles.ButtonRow;

    /// <summary>Vanilla moves the centred menu 40 down.</summary>
    public const float PreferredOffsetY = 40f;

    /// <summary>Minimum distance between the card and the screen edges.</summary>
    public const float ScreenMargin = 10f;

    /// <summary>Vanilla's title choice: lives left &gt; 0, exactly 0 (forever), or unlimited (negative).</summary>
    public static UixDeathTitleKind TitleKind(int livesLeft)
        => livesLeft > 0 ? UixDeathTitleKind.LivesLeft : livesLeft == 0 ? UixDeathTitleKind.Forever : UixDeathTitleKind.Default;

    /// <summary>The vanilla lang key of a title (its English text is the key itself).</summary>
    public static string TitleLangKey(UixDeathTitleKind kind) => kind switch
    {
        UixDeathTitleKind.LivesLeft => "Congratulations, you died! {0} lives left.",
        UixDeathTitleKind.Forever => "Congratulations, you died! Forever!",
        _ => "Congratulations, you died!",
    };

    /// <summary>The vanilla lang key of the respawn button label.</summary>
    public static string RespawnLangKey(bool respawning) => respawning ? "Respawning..." : "Respawn";

    /// <summary>
    /// Vanilla's buttons: Respawn while lives are left (or unlimited), Delete World when no lives are left in single
    /// player, and always Rage Quit — in that order.
    /// </summary>
    public static IReadOnlyList<UixDeathScreenAction> Actions(int livesLeft, bool singleplayer)
    {
        var actions = new List<UixDeathScreenAction>(3);
        if (livesLeft != 0)
        {
            actions.Add(UixDeathScreenAction.Respawn);
        }
        if (livesLeft == 0 && singleplayer)
        {
            actions.Add(UixDeathScreenAction.DeleteWorld);
        }
        actions.Add(UixDeathScreenAction.RageQuit);
        return actions;
    }

    /// <summary>Vanilla shows the revival time on compose only when not respawning and not in a closed single player game.</summary>
    public static bool ShowsRevivalTime(bool respawning, bool singleplayer, bool openedToLan)
        => !respawning && (!singleplayer || openedToLan);

    /// <summary>The card width that fits <paramref name="availableWidth"/> (unscaled screen width; NaN / ∞ → <see cref="CardWidth"/>).</summary>
    public static float Width(float availableWidth)
        => float.IsFinite(availableWidth)
            ? Math.Clamp(availableWidth - 2f * ScreenMargin, MinCardWidth, CardWidth)
            : CardWidth;

    /// <summary>The content width of a card (its width minus the padding).</summary>
    public static float ContentWidth(float cardWidth) => Math.Max(0f, cardWidth - 2f * Padding);

    /// <summary>
    /// The card geometry. Heights are measured by the caller (title wrapped to <see cref="ContentWidth"/>, one countdown
    /// line, the button size); negative / NaN heights count as 0. The frame size is in render pixels and
    /// <paramref name="guiScale"/> converts it to unscaled units (≤ 0 / NaN → 1).
    /// </summary>
    public static UixDeathScreenGeometry Compute(IReadOnlyList<UixDeathScreenAction> actions, float titleHeight, float countdownHeight,
        float buttonHeight, float frameWidth, float frameHeight, float guiScale)
    {
        ArgumentNullException.ThrowIfNull(actions);
        float scale = UixPixel.SafeScale(guiScale);
        float availableWidth = frameWidth / scale;
        float availableHeight = frameHeight / scale;
        float width = Width(availableWidth);
        float content = ContentWidth(width);
        float titleH = Clean(titleHeight);
        float countdownH = Clean(countdownHeight);
        float buttonH = Clean(buttonHeight);

        var title = new UixRect(Padding, Padding, content, titleH);
        var countdown = new UixRect(Padding, title.Bottom + TitleGap, content, countdownH);
        var buttons = new List<UixDeathScreenButton>(actions.Count);
        float y = countdown.Bottom + ButtonsGap;
        for (int i = 0; i < actions.Count; i++)
        {
            if (i > 0)
            {
                y += ButtonGap;
            }
            buttons.Add(new UixDeathScreenButton(actions[i], new UixRect(Padding, y, content, buttonH)));
            y += buttonH;
        }
        float height = (actions.Count > 0 ? y : countdown.Bottom) + Padding;
        return new UixDeathScreenGeometry(width, height, OffsetY(availableHeight, height), title, countdown, buttons);
    }

    /// <summary>
    /// The downward offset of the centred card: vanilla's 40, reduced so the card's bottom keeps
    /// <see cref="ScreenMargin"/> to the screen edge, never negative (NaN / ∞ screen → 40).
    /// </summary>
    public static float OffsetY(float availableHeight, float cardHeight)
    {
        if (!float.IsFinite(availableHeight) || !float.IsFinite(cardHeight))
        {
            return PreferredOffsetY;
        }
        float room = (availableHeight - cardHeight) / 2f - ScreenMargin;
        return Math.Clamp(room, 0f, PreferredOffsetY);
    }

    private static float Clean(float value) => float.IsFinite(value) ? Math.Max(0f, value) : 0f;
}
