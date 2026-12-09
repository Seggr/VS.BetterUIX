using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The geometry of the BetterUIX creative inventory (batch 7a) for one grid size; dialog-relative, unscaled.
/// </summary>
/// <param name="Width">Window width.</param>
/// <param name="Height">Window height.</param>
/// <param name="Columns">Slot columns after clamping (vanilla's private <c>cols</c>).</param>
/// <param name="VisibleRows">Visible slot rows after clamping (more rows scroll).</param>
/// <param name="NavWidth">The category nav column's width after clamping.</param>
/// <param name="Nav">The category nav column (left, full content height).</param>
/// <param name="Search">The search field (vanilla key <c>searchbox</c>).</param>
/// <param name="ResultCount">The "N results" text right of the search field (vanilla key <c>searchResults</c>); zero width when no room.</param>
/// <param name="Inset">The well around the visible slots.</param>
/// <param name="Clip">The visible window over the slot grid (vanilla's private <c>creativeClippingBounds</c>; a click inside it that no slot
/// takes deletes the held stack, like vanilla): <see cref="Columns"/> x pitch wide, the visible rows minus the trailing slot padding high.</param>
/// <param name="Scrollbar">The grid's scrollbar right of the inset (always present; inert when everything fits).</param>
/// <param name="Grip">The drawn resize grip in the bottom-right corner.</param>
public readonly record struct UixCreativeInventoryGeometry(
    float Width,
    float Height,
    int Columns,
    int VisibleRows,
    float NavWidth,
    UixRect Nav,
    UixRect Search,
    UixRect ResultCount,
    UixRect Inset,
    UixRect Clip,
    UixRect Scrollbar,
    UixRect Grip)
{
    /// <summary>The clamped grid size this geometry was computed for.</summary>
    public UixGridSize Size => new(Columns, VisibleRows);
}

/// <summary>
/// The category nav of the creative inventory: the tab height in use, the nav content height and whether it scrolls (more tabs
/// than fit the column even at <see cref="UixCreativeInventoryLayout.MinNavTabHeight"/>, e.g. mods adding tabs).
/// </summary>
public readonly record struct UixCreativeNavGeometry(float TabHeight, float ContentHeight, bool Scrolls);

/// <summary>
/// Pure layout of the BetterUIX creative inventory (batch 7a, <c>ReplaceCreativeInventory</c>; mirrored in the playground's
/// <c>CREATIVE_INVENTORY</c> block): the compact shell (<see cref="UixDialogShellLayout"/>), the category tabs INSIDE the window as a
/// nav column (vanilla hangs them outside the left edge and spills tabs 17+ into a second column on the right), the search field
/// with the result count, and the slot grid in a well with its scrollbar. The window is resizable in whole slots (columns and
/// visible rows; vanilla: 15 x 9). The nav shrinks its tabs (never below <see cref="MinNavTabHeight"/>) and scrolls beyond that.
/// All values are unscaled GUI units.
/// </summary>
public static class UixCreativeInventoryLayout
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;
    private const float Inset = UixDialogShellLayout.InsetPadding;
    private const float Pitch = UixSlotGridDialogLayout.Pitch;
    private const float SlotPadding = UixSlotGridDialogLayout.SlotPadding;

    /// <summary>Vanilla's column count (private <c>cols</c> = 15).</summary>
    public const int DefaultColumns = 15;

    /// <summary>Vanilla's visible rows (9).</summary>
    public const int DefaultVisibleRows = 9;

    /// <summary>Fewest columns (keeps the search field and the result count on one row).</summary>
    public const int MinColumns = 8;

    public const int MaxColumns = 40;

    public const int MinVisibleRows = 3;

    public const int MaxVisibleRows = 40;

    /// <summary>Vanilla's tabs per column: tab 17 and later go into a second column on the right (not used here, nav scrolls).</summary>
    public const int VanillaTabsPerColumn = 16;

    /// <summary>Narrowest nav column (vanilla's tab column is 130 wide, wider for long tab names).</summary>
    public const float MinNavWidth = 130f;

    /// <summary>Widest nav column (longer tab names are cut by the nav's clip when it scrolls).</summary>
    public const float MaxNavWidth = 240f;

    /// <summary>Gap between the nav column and the search / grid column.</summary>
    public const float NavGap = 10f;

    /// <summary>Search field width (vanilla 250; narrower when the grid is narrower).</summary>
    public const float SearchWidth = 250f;

    /// <summary>Gap between the search row and the grid well.</summary>
    public const float SearchGap = 10f;

    /// <summary>Gap between the search field and the result count.</summary>
    public const float ResultGap = 10f;

    public const float ScrollbarGap = UixGapRoles.ScrollbarGutter;

    public const float ScrollbarWidth = UixScrollbarStyles.FullLane; // named full lane (D24)

    /// <summary>Smallest nav tab height before the nav scrolls instead of shrinking further.</summary>
    public const float MinNavTabHeight = 24f;

    /// <summary>The default grid size (vanilla's 15 x 9).</summary>
    public static UixGridSize DefaultSize { get; } = new(DefaultColumns, DefaultVisibleRows);

    /// <summary>Clamps a grid size to <see cref="MinColumns"/>..<see cref="MaxColumns"/> x <see cref="MinVisibleRows"/>..<see cref="MaxVisibleRows"/>.</summary>
    public static UixGridSize Clamp(UixGridSize size)
        => new(Math.Clamp(size.Columns, MinColumns, MaxColumns), Math.Clamp(size.VisibleRows, MinVisibleRows, MaxVisibleRows));

    /// <summary>The nav width (clamped to <see cref="MinNavWidth"/>..<see cref="MaxNavWidth"/>; NaN → min).</summary>
    public static float ClampNavWidth(float navWidth)
        => float.IsNaN(navWidth) ? MinNavWidth : Math.Clamp(navWidth, MinNavWidth, MaxNavWidth);

    /// <summary>
    /// The nav width that fits the widest tab label (<paramref name="maxLabelWidth"/>, unscaled): label + the tab's horizontal padding
    /// on both sides + the nav's right padding + its 1 px rail, rounded up, clamped (<see cref="ClampNavWidth"/>).
    /// </summary>
    public static float NavWidthFor(float maxLabelWidth, float tabPaddingX, float railPadding)
    {
        float label = float.IsFinite(maxLabelWidth) && maxLabelWidth > 0f ? maxLabelWidth : 0f;
        float width = MathF.Ceiling(label + 2f * Size(tabPaddingX) + Size(railPadding) + 1f);
        return ClampNavWidth(width);
    }

    /// <summary>The window geometry for <paramref name="size"/> (clamped first) with a nav column and controls of the given size.</summary>
    public static UixCreativeInventoryGeometry Compute(UixGridSize size, float navWidth, float controlHeight)
    {
        UixGridSize s = Clamp(size);
        float nav = ClampNavWidth(navWidth);
        float ch = Size(controlHeight);
        float mainX = P + nav + NavGap;
        float visibleWidth = s.Columns * Pitch - SlotPadding;
        float visibleHeight = s.VisibleRows * Pitch - SlotPadding;
        float insetY = Top + ch + SearchGap;
        var inset = new UixRect(mainX, insetY, visibleWidth + 2f * Inset, visibleHeight + 2f * Inset);
        var clip = new UixRect(mainX + Inset, insetY + Inset, s.Columns * Pitch, visibleHeight);
        var scrollbar = new UixRect(inset.Right + ScrollbarGap, insetY, ScrollbarWidth, inset.Height);
        float right = scrollbar.Right;
        var search = new UixRect(mainX, Top, Math.Min(SearchWidth, inset.Width), ch);
        float countX = search.Right + ResultGap;
        var count = new UixRect(countX, Top, Math.Max(0f, right - countX), ch);
        float width = right + P;
        float height = inset.Bottom + P;
        var navRect = new UixRect(P, Top, nav, height - P - Top);
        return new UixCreativeInventoryGeometry(width, height, s.Columns, s.VisibleRows, nav, navRect, search, count, inset, clip, scrollbar,
            UixSlotGridDialogLayout.GripRect(width, height));
    }

    /// <summary>
    /// The columns whose window is closest to <paramref name="width"/> (nearest whole slot) for a nav of <paramref name="navWidth"/>;
    /// clamped to <see cref="MinColumns"/>..<see cref="MaxColumns"/>; non-finite → <see cref="MinColumns"/>.
    /// </summary>
    public static int ColumnsForWidth(float width, float navWidth)
    {
        float fixedPart = 2f * P + ClampNavWidth(navWidth) + NavGap + 2f * Inset + ScrollbarGap + ScrollbarWidth;
        return WholeSlots(width - fixedPart + SlotPadding, MinColumns, MaxColumns);
    }

    /// <summary>
    /// The visible rows whose window is closest to <paramref name="height"/> (nearest whole slot) with controls of
    /// <paramref name="controlHeight"/>; clamped to <see cref="MinVisibleRows"/>..<see cref="MaxVisibleRows"/>; non-finite → min.
    /// </summary>
    public static int VisibleRowsForHeight(float height, float controlHeight)
    {
        float fixedPart = Top + Size(controlHeight) + SearchGap + 2f * Inset + P;
        return WholeSlots(height - fixedPart + SlotPadding, MinVisibleRows, MaxVisibleRows);
    }

    /// <summary>
    /// The grid size while dragging <paramref name="handle"/> by (<paramref name="dx"/>, <paramref name="dy"/>) (unscaled) from
    /// <paramref name="start"/>: the dragged edge snaps to the nearest whole slot, the other dimension keeps the start value; then
    /// <see cref="FitInto"/> the screen. <see cref="UixResizeHandle.None"/> returns the clamped start. Non-finite deltas count as 0.
    /// </summary>
    public static UixGridSize Snap(UixGridSize start, UixResizeHandle handle, float dx, float dy, float navWidth, float controlHeight,
        float maxWidth = float.PositiveInfinity, float maxHeight = float.PositiveInfinity)
    {
        UixGridSize from = Clamp(start);
        if (handle == UixResizeHandle.None)
        {
            return from;
        }
        UixCreativeInventoryGeometry g = Compute(from, navWidth, controlHeight);
        bool horizontal = handle is UixResizeHandle.Right or UixResizeHandle.Corner;
        bool vertical = handle is UixResizeHandle.Bottom or UixResizeHandle.Corner;
        int cols = horizontal ? ColumnsForWidth(g.Width + Finite(dx), navWidth) : from.Columns;
        int rows = vertical ? VisibleRowsForHeight(g.Height + Finite(dy), controlHeight) : from.VisibleRows;
        return FitInto(new UixGridSize(cols, rows), navWidth, controlHeight, maxWidth, maxHeight);
    }

    /// <summary>
    /// Shrinks <paramref name="size"/> (columns for the width, then visible rows for the height) until its window fits
    /// <paramref name="maxWidth"/> x <paramref name="maxHeight"/>; never below the minimum size. A non-finite or non-positive limit
    /// is ignored.
    /// </summary>
    public static UixGridSize FitInto(UixGridSize size, float navWidth, float controlHeight, float maxWidth, float maxHeight)
    {
        UixGridSize s = Clamp(size);
        if (float.IsFinite(maxWidth) && maxWidth > 0f)
        {
            while (s.Columns > MinColumns && Compute(s, navWidth, controlHeight).Width > maxWidth)
            {
                s = s with { Columns = s.Columns - 1 };
            }
        }
        if (float.IsFinite(maxHeight) && maxHeight > 0f)
        {
            while (s.VisibleRows > MinVisibleRows && Compute(s, navWidth, controlHeight).Height > maxHeight)
            {
                s = s with { VisibleRows = s.VisibleRows - 1 };
            }
        }
        return s;
    }

    /// <summary>
    /// The category nav for <paramref name="count"/> tabs with <paramref name="groupGaps"/> of group spacing in a column
    /// <paramref name="navHeight"/> high: the theme's tab height, shrunk to fit (never below <see cref="MinNavTabHeight"/>, never
    /// above the theme's), the resulting content height, and whether that still overflows the column (then the nav scrolls).
    /// </summary>
    public static UixCreativeNavGeometry Nav(int count, float groupGaps, float navHeight, float themeTabHeight, float tabGap)
    {
        int n = Math.Max(0, count);
        float theme = Size(themeTabHeight);
        float gap = Size(tabGap);
        float groups = Size(groupGaps);
        float available = Size(navHeight);
        float tab = theme;
        if (n > 0)
        {
            float fit = MathF.Floor((available - groups - gap * (n - 1)) / n);
            tab = Math.Min(theme, Math.Max(fit, MinNavTabHeight));
        }
        float content = n == 0 ? 0f : n * tab + gap * (n - 1) + groups;
        return new UixCreativeNavGeometry(tab, content, content > available + 0.001f);
    }

    /// <summary>
    /// The nav scroll offset that shows tab <paramref name="selected"/> centred in a <paramref name="viewport"/> high column (clamped to
    /// 0..content − viewport): <paramref name="offsets"/> are the tabs' top offsets, <paramref name="tabHeight"/> their height. 0 for
    /// an index out of range or a nav that fits.
    /// </summary>
    public static float NavScrollFor(IReadOnlyList<float> offsets, int selected, float tabHeight, float viewport, float contentHeight)
    {
        ArgumentNullException.ThrowIfNull(offsets);
        float max = Math.Max(0f, Size(contentHeight) - Size(viewport));
        if (selected < 0 || selected >= offsets.Count || max <= 0f || !float.IsFinite(offsets[selected]))
        {
            return 0f;
        }
        float centred = offsets[selected] + Size(tabHeight) * 0.5f - Size(viewport) * 0.5f;
        return Math.Clamp(centred, 0f, max);
    }

    /// <summary>
    /// Vanilla's tab order (<c>ComposeCreativeInvDialog</c>): the tabs are inserted one by one in their given order, each before the
    /// first already-placed tab whose <c>ListOrder</c> is not smaller than its own, so equal list orders end up in REVERSE given order
    /// (tabs missing from creativetabs.json get list order 1). Returns the given indices in display order.
    /// </summary>
    public static int[] TabOrder(IReadOnlyList<double> listOrders)
    {
        ArgumentNullException.ThrowIfNull(listOrders);
        var ordered = new List<int>(listOrders.Count);
        for (int i = 0; i < listOrders.Count; i++)
        {
            double order = listOrders[i];
            int at = 0;
            while (at < ordered.Count && listOrders[ordered[at]] < order)
            {
                at++;
            }
            ordered.Insert(at, i);
        }
        return ordered.ToArray();
    }

    /// <summary>The scroll math of the grid for <paramref name="renderedCount"/> slots (vanilla's scroll range, see <see cref="UixSlotGridLayout"/>).</summary>
    public static UixSlotGridLayout ScrollLayout(int renderedCount, UixGridSize size)
    {
        UixGridSize s = Clamp(size);
        return new UixSlotGridLayout(renderedCount, s.Columns, s.VisibleRows);
    }

    private static int WholeSlots(float available, int min, int max)
    {
        if (!float.IsFinite(available))
        {
            return min;
        }
        double slots = Math.Floor(available / Pitch + 0.5);
        return (int)Math.Clamp(slots, min, max);
    }

    private static float Size(float value) => float.IsFinite(value) && value > 0f ? value : 0f;

    private static float Finite(float value) => float.IsFinite(value) ? value : 0f;
}

/// <summary>The resize rules of the creative inventory window (<see cref="UixCreativeInventoryLayout"/>) for one nav width and control height.</summary>
public sealed class UixCreativeInventoryResizeLayout : IUixGridResizeLayout
{
    public UixCreativeInventoryResizeLayout(float navWidth, float controlHeight)
    {
        NavWidth = UixCreativeInventoryLayout.ClampNavWidth(navWidth);
        ControlHeight = float.IsFinite(controlHeight) && controlHeight > 0f ? controlHeight : 0f;
    }

    public float NavWidth { get; }

    public float ControlHeight { get; }

    public UixGridSize Clamp(UixGridSize size) => UixCreativeInventoryLayout.Clamp(size);

    public UixGridSize Snap(UixGridSize start, UixResizeHandle handle, float dx, float dy, float maxWidth, float maxHeight)
        => UixCreativeInventoryLayout.Snap(start, handle, dx, dy, NavWidth, ControlHeight, maxWidth, maxHeight);

    public (float Width, float Height) WindowSize(UixGridSize size)
    {
        UixCreativeInventoryGeometry g = UixCreativeInventoryLayout.Compute(size, NavWidth, ControlHeight);
        return (g.Width, g.Height);
    }
}
