using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>The size of a resizable slot grid window in whole slots.</summary>
/// <param name="Columns">Slot columns (the slots flow into them in inventory order).</param>
/// <param name="VisibleRows">Rows visible without scrolling (more rows scroll).</param>
public readonly record struct UixGridSize(int Columns, int VisibleRows);

/// <summary>Which part of a resizable window the pointer is over.</summary>
public enum UixResizeHandle
{
    None,

    /// <summary>The right edge: changes the columns.</summary>
    Right,

    /// <summary>The bottom edge: changes the visible rows.</summary>
    Bottom,

    /// <summary>The bottom-right corner (the drawn grip): changes both.</summary>
    Corner,
}

/// <summary>
/// The size rules of a resizable window measured in whole slots (the strategy a resize grip drives): clamping, snapping a drag
/// to whole slots (fitted to the screen) and the window size of a grid size. Implemented by
/// <see cref="UixSlotGridResizeLayout"/> (container / creature windows) and <see cref="UixCreativeInventoryResizeLayout"/>.
/// All values are unscaled GUI units.
/// </summary>
public interface IUixGridResizeLayout
{
    /// <summary>Clamps a grid size to what the window allows.</summary>
    UixGridSize Clamp(UixGridSize size);

    /// <summary>
    /// The grid size while dragging <paramref name="handle"/> by (<paramref name="dx"/>, <paramref name="dy"/>) from
    /// <paramref name="start"/>, snapped to whole slots and shrunk to fit <paramref name="maxWidth"/> x <paramref name="maxHeight"/>
    /// (non-finite or non-positive = no limit).
    /// </summary>
    UixGridSize Snap(UixGridSize start, UixResizeHandle handle, float dx, float dy, float maxWidth, float maxHeight);

    /// <summary>The window size (width, height) of <paramref name="size"/> (clamped first).</summary>
    (float Width, float Height) WindowSize(UixGridSize size);
}

/// <summary>The resize rules of a <see cref="UixSlotGridDialogLayout"/> window with a fixed slot count.</summary>
public sealed class UixSlotGridResizeLayout : IUixGridResizeLayout
{
    public UixSlotGridResizeLayout(int slotCount)
    {
        SlotCount = Math.Clamp(slotCount, 0, UixSlotGridDialogLayout.MaxCount);
    }

    public int SlotCount { get; }

    public UixGridSize Clamp(UixGridSize size) => UixSlotGridDialogLayout.Clamp(SlotCount, size);

    public UixGridSize Snap(UixGridSize start, UixResizeHandle handle, float dx, float dy, float maxWidth, float maxHeight)
        => UixSlotGridDialogLayout.Snap(SlotCount, start, handle, dx, dy, maxWidth, maxHeight);

    public (float Width, float Height) WindowSize(UixGridSize size)
    {
        UixSlotGridDialogGeometry g = UixSlotGridDialogLayout.Compute(SlotCount, size);
        return (g.Width, g.Height);
    }
}

/// <summary>
/// The geometry of a slot grid window (BetterUIX container / creature contents dialog) for one <see cref="UixGridSize"/>;
/// dialog-relative, unscaled.
/// </summary>
/// <param name="Width">Window width.</param>
/// <param name="Height">Window height.</param>
/// <param name="SlotCount">Slots in the inventory (clamped to 0..<see cref="UixSlotGridDialogLayout.MaxCount"/>).</param>
/// <param name="Columns">Columns after clamping.</param>
/// <param name="Rows">Rows needed for all slots in <see cref="Columns"/> columns (at least 1).</param>
/// <param name="VisibleRows">Visible rows after clamping (1..<see cref="Rows"/>).</param>
/// <param name="IsScrollable">More rows than visible: a scrollbar is shown.</param>
/// <param name="Inset">The subtle well around the visible slots (<see cref="UixDialogShellLayout.InsetPadding"/> to the visible slots).</param>
/// <param name="Grid">The slot grid element bounds: all rows, one <see cref="UixSlotGridDialogLayout.Pitch"/> per slot (the last
/// pitch of a row / column includes vanilla's trailing slot padding, which draws nothing).</param>
/// <param name="Clip">The visible window over <see cref="Grid"/> when scrolling (vanilla: visible rows × pitch − slot padding).</param>
/// <param name="Scrollbar">The scrollbar right of the inset (zero width when not scrollable).</param>
/// <param name="Grip">The drawn resize grip in the bottom-right corner.</param>
public readonly record struct UixSlotGridDialogGeometry(
    float Width,
    float Height,
    int SlotCount,
    int Columns,
    int Rows,
    int VisibleRows,
    bool IsScrollable,
    UixRect Inset,
    UixRect Grid,
    UixRect Clip,
    UixRect Scrollbar,
    UixRect Grip)
{
    /// <summary>The clamped grid size this geometry was computed for.</summary>
    public UixGridSize Size => new(Columns, VisibleRows);
}

/// <summary>
/// Pure layout, hit testing and snapping of a resizable slot grid window: title bar, the slots in an inset well
/// (<see cref="UixDialogShellLayout"/> spacing), a scrollbar when fewer rows are visible than needed, and a resize grip.
/// Resizing snaps to whole slots: the columns (1..slot count) and visible rows (1..rows needed) follow the dragged edge,
/// the slots flow into the new column count in inventory order. All values are unscaled GUI units.
/// </summary>
public static class UixSlotGridDialogLayout
{
    /// <summary>Slot pitch (vanilla slot size 48 + padding 3).</summary>
    public const float Pitch = 51f;

    /// <summary>Vanilla's padding after every slot (part of the pitch; nothing is drawn there).</summary>
    public const float SlotPadding = 3f;

    /// <summary>Vanilla: at most 7 rows are visible by default (more scroll).</summary>
    public const int DefaultMaxVisibleRows = 7;

    /// <summary>Slot / column / row counts above this are clamped (no overflow for absurd inputs).</summary>
    public const int MaxCount = 4096;

    /// <summary>Gap between the inset and the scrollbar.</summary>
    public const float ScrollbarGap = UixGapRoles.ScrollbarGutter;

    /// <summary>Width of the scrollbar (thin themed pill inside, wider hit area).</summary>
    public const float ScrollbarWidth = UixScrollbarStyles.FullLane; // named full lane (D24)

    /// <summary>Minimum window width (keeps room for the title bar's title, switch and close icon); the grid is centred in the inset.</summary>
    public const float MinWidth = 160f;

    /// <summary>Edge length of the drawn resize grip.</summary>
    public const float GripSize = 10f;

    /// <summary>Distance of the drawn grip from the window's right and bottom edges.</summary>
    public const float GripInset = 3f;

    /// <summary>The bottom-right square that resizes in both directions (stays clear of the visible slots).</summary>
    public const float CornerHitSize = 14f;

    /// <summary>Width of the right / bottom edge strips that resize in one direction (inside the window padding).</summary>
    public const float EdgeHitSize = 6f;

    /// <summary>Rows needed for <paramref name="slotCount"/> slots in <paramref name="columns"/> columns (at least 1; inputs clamped).</summary>
    public static int RowsFor(int slotCount, int columns)
    {
        int count = Math.Clamp(slotCount, 0, MaxCount);
        int cols = Math.Clamp(columns, 1, MaxCount);
        return Math.Max(1, (count + cols - 1) / cols);
    }

    /// <summary>
    /// Clamps a grid size: columns to 1..max(1, slot count), visible rows to 1..rows needed for those columns. Slot counts
    /// are clamped to 0..<see cref="MaxCount"/>.
    /// </summary>
    public static UixGridSize Clamp(int slotCount, UixGridSize size)
    {
        int count = Math.Clamp(slotCount, 0, MaxCount);
        int cols = Math.Clamp(size.Columns, 1, Math.Max(1, count));
        int visible = Math.Clamp(size.VisibleRows, 1, RowsFor(count, cols));
        return new UixGridSize(cols, visible);
    }

    /// <summary>
    /// The size a window opens with when none was saved: <paramref name="columns"/> (vanilla's column count) and up to
    /// <paramref name="maxVisibleRows"/> visible rows (vanilla 7; pass <see cref="int.MaxValue"/> for "all rows").
    /// </summary>
    public static UixGridSize DefaultSize(int slotCount, int columns, int maxVisibleRows = DefaultMaxVisibleRows)
    {
        int cols = Clamp(slotCount, new UixGridSize(columns, 1)).Columns;
        return Clamp(slotCount, new UixGridSize(cols, Math.Min(RowsFor(slotCount, cols), Math.Max(1, maxVisibleRows))));
    }

    /// <summary>The window geometry for <paramref name="size"/> (clamped first, see <see cref="Clamp"/>).</summary>
    public static UixSlotGridDialogGeometry Compute(int slotCount, UixGridSize size)
    {
        int count = Math.Clamp(slotCount, 0, MaxCount);
        UixGridSize s = Clamp(count, size);
        int rows = RowsFor(count, s.Columns);
        bool scrolls = s.VisibleRows < rows;
        const float pad = UixDialogShellLayout.InsetPadding;
        float visibleWidth = s.Columns * Pitch - SlotPadding;
        float visibleHeight = s.VisibleRows * Pitch - SlotPadding;
        float scrollPart = scrolls ? ScrollbarGap + ScrollbarWidth : 0f;
        float insetWidth = Math.Max(visibleWidth + 2f * pad, MinWidth - 2f * UixDialogShellLayout.Padding - scrollPart);
        var inset = new UixRect(UixDialogShellLayout.Padding, UixDialogShellLayout.ContentTop, insetWidth, visibleHeight + 2f * pad);
        float gridX = inset.X + pad + MathF.Floor((insetWidth - 2f * pad - visibleWidth) / 2f);
        float gridY = inset.Y + pad;
        var grid = new UixRect(gridX, gridY, s.Columns * Pitch, rows * Pitch);
        var clip = new UixRect(gridX, gridY, s.Columns * Pitch, visibleHeight);
        var scrollbar = new UixRect(inset.Right + (scrolls ? ScrollbarGap : 0f), inset.Y, scrolls ? ScrollbarWidth : 0f, inset.Height);
        float width = inset.Right + scrollPart + UixDialogShellLayout.Padding;
        float height = inset.Bottom + UixDialogShellLayout.Padding;
        UixRect grip = GripRect(width, height);
        return new UixSlotGridDialogGeometry(width, height, count, s.Columns, rows, s.VisibleRows, scrolls, inset, grid, clip, scrollbar, grip);
    }

    /// <summary>
    /// The resize handle at (<paramref name="x"/>, <paramref name="y"/>) (dialog-relative, unscaled): the bottom-right
    /// <see cref="CornerHitSize"/> square → <see cref="UixResizeHandle.Corner"/>, else the right / bottom
    /// <see cref="EdgeHitSize"/> strips; never on the title bar, outside the window or for non-finite points.
    /// Right / bottom window edges are exclusive.
    /// </summary>
    public static UixResizeHandle HitTest(in UixSlotGridDialogGeometry geometry, float x, float y)
        => HitTest(geometry.Width, geometry.Height, x, y);

    /// <summary>
    /// <see cref="HitTest(in UixSlotGridDialogGeometry, float, float)"/> for any resizable window of
    /// <paramref name="w"/> x <paramref name="h"/> (unscaled) with the compact title bar (<see cref="UixDialogShellLayout.TitleBarHeight"/>).
    /// </summary>
    public static UixResizeHandle HitTest(float w, float h, float x, float y)
    {
        if (!float.IsFinite(w) || !float.IsFinite(h) || !float.IsFinite(x) || !float.IsFinite(y) || x < 0f || y < 0f || x >= w || y >= h || y < UixDialogShellLayout.TitleBarHeight)
        {
            return UixResizeHandle.None;
        }
        bool right = x >= w - EdgeHitSize;
        bool bottom = y >= h - EdgeHitSize;
        if ((x >= w - CornerHitSize && y >= h - CornerHitSize) || (right && bottom))
        {
            return UixResizeHandle.Corner;
        }
        return right ? UixResizeHandle.Right : bottom ? UixResizeHandle.Bottom : UixResizeHandle.None;
    }

    /// <summary>
    /// The drawn resize grip of a <paramref name="width"/> x <paramref name="height"/> window: <see cref="GripSize"/> square,
    /// <see cref="GripInset"/> from the right and bottom edges.
    /// </summary>
    public static UixRect GripRect(float width, float height)
        => new(width - GripInset - GripSize, height - GripInset - GripSize, GripSize, GripSize);

    /// <summary>
    /// The window width that exactly fits <paramref name="columns"/> (clamped to 1..<see cref="MaxCount"/>) before the
    /// <see cref="MinWidth"/> widening: padding, inset padding, the visible slots and, when <paramref name="withScrollbar"/>,
    /// the scrollbar. <see cref="ColumnsForWidth"/> inverts it.
    /// </summary>
    public static float NaturalWidth(int columns, bool withScrollbar)
    {
        int cols = Math.Clamp(columns, 1, MaxCount);
        float scrollPart = withScrollbar ? ScrollbarGap + ScrollbarWidth : 0f;
        return 2f * UixDialogShellLayout.Padding + 2f * UixDialogShellLayout.InsetPadding + cols * Pitch - SlotPadding + scrollPart;
    }

    /// <summary>
    /// The columns whose window is closest to <paramref name="width"/> (round to the nearest whole slot), assuming a
    /// scrollbar when <paramref name="withScrollbar"/>. Not clamped to the slot count; at least 1, at most
    /// <see cref="MaxCount"/>; non-finite → 1.
    /// </summary>
    public static int ColumnsForWidth(float width, bool withScrollbar)
    {
        float scrollPart = withScrollbar ? ScrollbarGap + ScrollbarWidth : 0f;
        float available = width - 2f * UixDialogShellLayout.Padding - 2f * UixDialogShellLayout.InsetPadding - scrollPart + SlotPadding;
        return WholeSlots(available);
    }

    /// <summary>
    /// The visible rows whose window is closest to <paramref name="height"/> (round to the nearest whole slot). Not
    /// clamped to the rows needed; at least 1, at most <see cref="MaxCount"/>; non-finite → 1.
    /// </summary>
    public static int VisibleRowsForHeight(float height)
    {
        float available = height - UixDialogShellLayout.ContentTop - UixDialogShellLayout.Padding - 2f * UixDialogShellLayout.InsetPadding + SlotPadding;
        return WholeSlots(available);
    }

    /// <summary>
    /// The grid size while dragging <paramref name="handle"/> by (<paramref name="dx"/>, <paramref name="dy"/>) (unscaled)
    /// from <paramref name="start"/> (the size when the drag began): the dragged window edge snaps to the nearest whole
    /// slot; the other dimension keeps the start value (re-clamped, e.g. fewer rows are needed with more columns). The
    /// scrollbar's width is taken into account when the result scrolls. The result is then shrunk to fit
    /// <paramref name="maxWidth"/> x <paramref name="maxHeight"/> (the screen; non-finite or non-positive = no limit), never
    /// below 1 x 1. <see cref="UixResizeHandle.None"/> returns the clamped start size. Non-finite deltas count as 0.
    /// </summary>
    public static UixGridSize Snap(int slotCount, UixGridSize start, UixResizeHandle handle, float dx, float dy,
        float maxWidth = float.PositiveInfinity, float maxHeight = float.PositiveInfinity)
    {
        UixGridSize from = Clamp(slotCount, start);
        if (handle == UixResizeHandle.None)
        {
            return from;
        }
        UixSlotGridDialogGeometry g = Compute(slotCount, from);
        bool horizontal = handle is UixResizeHandle.Right or UixResizeHandle.Corner;
        bool vertical = handle is UixResizeHandle.Bottom or UixResizeHandle.Corner;
        int rows = vertical ? VisibleRowsForHeight(g.Height + Finite(dy)) : from.VisibleRows;
        UixGridSize result;
        if (horizontal)
        {
            // From the grid's own width (not the MinWidth-widened window), so a zero drag keeps the columns.
            float width = NaturalWidth(from.Columns, g.IsScrollable) + Finite(dx);
            result = Clamp(slotCount, new UixGridSize(ColumnsForWidth(width, false), rows));
            if (Compute(slotCount, result).IsScrollable)
            {
                result = Clamp(slotCount, new UixGridSize(ColumnsForWidth(width, true), rows));
            }
        }
        else
        {
            result = Clamp(slotCount, new UixGridSize(from.Columns, rows));
        }
        return FitInto(slotCount, result, maxWidth, maxHeight);
    }

    /// <summary>
    /// Shrinks <paramref name="size"/> (columns first for the width, then visible rows for the height) until its window
    /// fits <paramref name="maxWidth"/> x <paramref name="maxHeight"/>; never below 1 x 1. A non-finite or non-positive
    /// limit is ignored.
    /// </summary>
    public static UixGridSize FitInto(int slotCount, UixGridSize size, float maxWidth, float maxHeight)
    {
        UixGridSize s = Clamp(slotCount, size);
        if (float.IsFinite(maxWidth) && maxWidth > 0f)
        {
            while (s.Columns > 1 && Compute(slotCount, s).Width > maxWidth)
            {
                s = Clamp(slotCount, s with { Columns = s.Columns - 1 });
            }
        }
        if (float.IsFinite(maxHeight) && maxHeight > 0f)
        {
            while (s.VisibleRows > 1 && Compute(slotCount, s).Height > maxHeight)
            {
                s = Clamp(slotCount, s with { VisibleRows = s.VisibleRows - 1 });
            }
        }
        return s;
    }

    private static int WholeSlots(float available)
    {
        if (!float.IsFinite(available))
        {
            return 1;
        }
        double slots = Math.Floor(available / Pitch + 0.5);
        return (int)Math.Clamp(slots, 1, MaxCount);
    }

    private static float Finite(float value) => float.IsFinite(value) ? value : 0f;
}

/// <summary>
/// The dots of the resize grip (<c>UixResizeGrip</c> in the mod, playground <c>RESIZE_GRIP</c>): a triangle of
/// <see cref="DotRows"/> + ... + 1 dots, <see cref="DotSize"/> square on a <see cref="DotStep"/> pitch, ending at the bottom-right
/// corner of <see cref="UixSlotGridDialogLayout.GripRect"/>. Unscaled.
/// </summary>
public static class UixResizeGripLayout
{
    public const float DotSize = 2f;

    public const float DotStep = 4f;

    /// <summary>Dots along the triangle's right and bottom edges (3 + 2 + 1 dots).</summary>
    public const int DotRows = 3;
}
