using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Pure layout of an item slot grid, matching vanilla (<c>ElementStdBounds.SlotGrid</c>,
/// <c>GuiElementItemSlotGridBase</c>): square slots of <see cref="SlotSize"/> unscaled pixels laid out row by row
/// with a pitch of <see cref="Pitch"/> (slot plus <see cref="SlotPadding"/>), at most <see cref="MaxVisibleRows"/>
/// rows visible before the grid scrolls. Lengths are unscaled pixels unless a method takes a scale.
/// <para>
/// Inputs are sanitised instead of rejected (the column count comes from a server packet): a negative slot count
/// becomes 0, fewer than one column becomes 1 and fewer than one visible row becomes 1.
/// </para>
/// </summary>
public readonly struct UixSlotGridLayout : IEquatable<UixSlotGridLayout>
{
    /// <summary>Vanilla <c>GuiElementPassiveItemSlot.unscaledSlotSize</c>.</summary>
    public const double SlotSize = 48.0;

    /// <summary>Vanilla <c>GuiElementItemSlotGridBase.unscaledSlotPadding</c>.</summary>
    public const double SlotPadding = 3.0;

    /// <summary>Distance between the origins of neighbouring slots.</summary>
    public const double Pitch = SlotSize + SlotPadding;

    /// <summary>Vanilla <c>GuiElementPassiveItemSlot.unscaledItemSize</c>: the item's render size inside a slot.</summary>
    public const double ItemSize = 25.6;

    /// <summary>Vanilla block-entity inventories show at most 7 rows and scroll the rest.</summary>
    public const int DefaultMaxVisibleRows = 7;

    private readonly int columns;
    private readonly int maxVisibleRows;

    public UixSlotGridLayout(int slotCount, int columns, int maxVisibleRows = DefaultMaxVisibleRows)
    {
        SlotCount = Math.Max(0, slotCount);
        this.columns = Math.Max(1, columns);
        this.maxVisibleRows = Math.Max(1, maxVisibleRows);
    }

    public int SlotCount { get; }

    /// <summary>Column count (at least 1, also for <c>default</c>).</summary>
    public int Columns => Math.Max(1, columns);

    /// <summary>Visible row cap (at least 1, also for <c>default</c>).</summary>
    public int MaxVisibleRows => Math.Max(1, maxVisibleRows);

    /// <summary>Rows needed for all slots (the last one may be partly filled).</summary>
    public int Rows => (SlotCount + Columns - 1) / Columns;

    /// <summary>Rows shown at once: <see cref="Rows"/> capped at <see cref="MaxVisibleRows"/>.</summary>
    public int VisibleRows => Math.Min(Rows, MaxVisibleRows);

    /// <summary>Whether some rows are hidden, i.e. the grid needs a scrollbar.</summary>
    public bool IsScrollable => Rows > VisibleRows;

    /// <summary>Grid width: <c>Columns * Pitch</c> (vanilla includes the trailing padding).</summary>
    public double Width => Columns * Pitch;

    /// <summary>Height of all rows: <c>Rows * Pitch</c>.</summary>
    public double ContentHeight => Rows * Pitch;

    /// <summary>Height of the visible rows: <c>VisibleRows * Pitch</c>.</summary>
    public double VisibleHeight => VisibleRows * Pitch;

    /// <summary>
    /// The scroll range vanilla uses: the scrollbar's total height is the content plus one padding
    /// (<c>SetHeights(visible, full + unscaledSlotPadding)</c>), so the last row clears the clip edge. 0 when nothing scrolls.
    /// </summary>
    public double MaxScroll => IsScrollable ? Math.Max(0.0, ContentHeight + SlotPadding - VisibleHeight) : 0.0;

    /// <summary>Clamps a scroll offset to 0..<see cref="MaxScroll"/> (NaN becomes 0).</summary>
    public double ClampScroll(double offset) => double.IsNaN(offset) ? 0.0 : Math.Clamp(offset, 0.0, MaxScroll);

    /// <summary>Row of the slot at <paramref name="index"/> (render order); -1 when out of range.</summary>
    public int RowOf(int index) => IsValidIndex(index) ? index / Columns : -1;

    /// <summary>Column of the slot at <paramref name="index"/> (render order); -1 when out of range.</summary>
    public int ColumnOf(int index) => IsValidIndex(index) ? index % Columns : -1;

    public bool IsValidIndex(int index) => index >= 0 && index < SlotCount;

    /// <summary>
    /// Top-left of the slot at <paramref name="index"/> relative to the grid origin (unscaled), like vanilla's
    /// <c>ElementBounds.Fixed(col * (48 + 3), row * (48 + 3), 48, 48)</c>. Throws for an index outside the grid.
    /// </summary>
    public (double X, double Y) SlotOrigin(int index)
    {
        if (!IsValidIndex(index))
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"Slot index must be in 0..{SlotCount - 1}.");
        }
        return (index % Columns * Pitch, index / Columns * Pitch);
    }

    /// <summary>
    /// The slot's rectangle in render pixels for a grid whose origin is at (<paramref name="originX"/>,
    /// <paramref name="originY"/>) render pixels, scrolled by <paramref name="scroll"/> unscaled pixels.
    /// </summary>
    public UixRect SlotRect(int index, float originX, float originY, float scale, double scroll = 0.0)
    {
        (double x, double y) = SlotOrigin(index);
        float size = (float)(SlotSize * scale);
        return new UixRect(originX + (float)(x * scale), originY + (float)((y - scroll) * scale), size, size);
    }

    /// <summary>
    /// Index of the slot under (<paramref name="x"/>, <paramref name="y"/>), unscaled and relative to the grid
    /// origin of the content (add the scroll offset to a viewport y first). -1 in the padding between slots, outside
    /// the grid or past the last slot of a partly filled row. Slot edges are inclusive at the top-left, exclusive
    /// at the bottom-right.
    /// </summary>
    public int HitTest(double x, double y)
    {
        if (double.IsNaN(x) || double.IsNaN(y) || x < 0 || y < 0)
        {
            return -1;
        }
        int col = (int)Math.Floor(x / Pitch);
        int row = (int)Math.Floor(y / Pitch);
        if (col >= Columns || row >= Rows)
        {
            return -1;
        }
        if (x - col * Pitch >= SlotSize || y - row * Pitch >= SlotSize)
        {
            return -1;
        }
        int index = row * Columns + col;
        return index < SlotCount ? index : -1;
    }

    /// <summary>First row (partly) inside a viewport of <see cref="VisibleHeight"/> scrolled by <paramref name="scroll"/>.</summary>
    public int FirstVisibleRow(double scroll)
    {
        if (Rows == 0)
        {
            return 0;
        }
        double s = ClampScroll(scroll);
        return Math.Clamp((int)Math.Floor((s - SlotSize) / Pitch) + 1, 0, Rows - 1);
    }

    /// <summary>Last row (partly) inside a viewport of <see cref="VisibleHeight"/> scrolled by <paramref name="scroll"/>.</summary>
    public int LastVisibleRow(double scroll)
    {
        if (Rows == 0)
        {
            return -1;
        }
        double s = ClampScroll(scroll);
        double bottom = s + VisibleHeight;
        int row = (int)Math.Ceiling(bottom / Pitch) - 1;
        return Math.Clamp(row, 0, Rows - 1);
    }

    /// <summary>
    /// The first slot index worth drawing in a grid scrolled up behind a clip (any one unit, e.g. render pixels): slots are laid out
    /// row by row, <paramref name="columns"/> per row, <paramref name="pitch"/> apart from the grid's first row top
    /// <paramref name="gridTop"/>, each <paramref name="slotSize"/> high. Rows whose bottom lies above <paramref name="clipTop"/> are
    /// skipped (a bottom exactly at the clip top still counts as visible). Returns the first index of the first such row, at most
    /// <paramref name="count"/> (nothing visible); 0 for a grid that starts inside the clip, non-finite inputs, fewer than one column,
    /// a pitch not above 0 or an empty grid. O(1): renderers loop from here instead of from slot 0 (thousands of creative slots).
    /// </summary>
    public static int FirstVisibleIndex(double gridTop, double clipTop, double pitch, double slotSize, int columns, int count)
    {
        if (count <= 0 || columns < 1 || !(pitch > 0) || !double.IsFinite(pitch) || !double.IsFinite(gridTop) || !double.IsFinite(clipTop)
            || !double.IsFinite(slotSize))
        {
            return 0;
        }
        double above = clipTop - gridTop;
        if (above <= 0)
        {
            return 0;
        }
        // Row r is visible when gridTop + r * pitch + slotSize >= clipTop.
        double row = Math.Ceiling((above - slotSize) / pitch);
        if (row <= 0)
        {
            return 0;
        }
        double index = row * columns;
        return index >= count ? count : (int)index;
    }

    public bool Equals(UixSlotGridLayout other)
        => SlotCount == other.SlotCount && Columns == other.Columns && MaxVisibleRows == other.MaxVisibleRows;

    public override bool Equals(object? obj) => obj is UixSlotGridLayout other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(SlotCount, Columns, MaxVisibleRows);

    public static bool operator ==(UixSlotGridLayout left, UixSlotGridLayout right) => left.Equals(right);

    public static bool operator !=(UixSlotGridLayout left, UixSlotGridLayout right) => !left.Equals(right);

    public override string ToString() => $"UixSlotGridLayout({SlotCount} slots, {Columns} cols, {VisibleRows}/{Rows} rows)";
}
