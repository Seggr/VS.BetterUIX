using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Pure layout of a skill item grid (tool modes, recipe selector), matching vanilla <c>GuiElementSkillItemGrid</c>:
/// <see cref="Columns"/> x <see cref="Rows"/> cells of <see cref="SlotSize"/> with a pitch of <see cref="Pitch"/>,
/// the element <see cref="Width"/> / <see cref="Height"/> including the trailing padding. Unlike an item slot grid
/// every cell counts (vanilla draws a slot for each, filled or not) and the hover area of a cell is the whole pitch
/// square, padding included (vanilla's hover test).
/// <para>
/// Inputs are sanitised instead of rejected: negative counts become 0 and counts above <see cref="MaxCount"/> are
/// clamped (a row of zero items is a valid vanilla grid: no cells).
/// </para>
/// </summary>
public readonly record struct UixSkillItemGridLayout
{
    /// <summary>Vanilla <c>GuiElementPassiveItemSlot.unscaledSlotSize</c>.</summary>
    public const double SlotSize = UixSlotGridLayout.SlotSize;

    /// <summary>Vanilla <c>GuiElementItemSlotGridBase.unscaledSlotPadding</c>.</summary>
    public const double SlotPadding = UixSlotGridLayout.SlotPadding;

    /// <summary>Distance between the origins of neighbouring cells.</summary>
    public const double Pitch = UixSlotGridLayout.Pitch;

    /// <summary>Column / row counts above this are clamped (keeps <see cref="CellCount"/> from overflowing).</summary>
    public const int MaxCount = 4096;

    public UixSkillItemGridLayout(int columns, int rows)
    {
        Columns = Math.Clamp(columns, 0, MaxCount);
        Rows = Math.Clamp(rows, 0, MaxCount);
    }

    public int Columns { get; }

    public int Rows { get; }

    /// <summary>Number of cells (<see cref="Columns"/> x <see cref="Rows"/>); vanilla draws a slot for each.</summary>
    public int CellCount => Columns * Rows;

    /// <summary>Element width, vanilla <c>columns * (padding + slotSize)</c>.</summary>
    public double Width => Columns * Pitch;

    /// <summary>Element height, vanilla <c>rows * (padding + slotSize)</c>.</summary>
    public double Height => Rows * Pitch;

    public bool IsValidIndex(int index) => index >= 0 && index < CellCount;

    /// <summary>Top-left of cell <paramref name="index"/> relative to the grid origin (unscaled). Throws outside the grid.</summary>
    public (double X, double Y) CellOrigin(int index)
    {
        if (!IsValidIndex(index))
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"Cell index must be in 0..{CellCount - 1}.");
        }
        return (index % Columns * Pitch, index / Columns * Pitch);
    }

    /// <summary>
    /// The rows at least partly inside a viewport (a clip, e.g. a scrolling recipe selector) that spans <paramref name="top"/> ..
    /// <paramref name="top"/> + <paramref name="height"/> — render pixels relative to the grid origin at GUI scale
    /// <paramref name="scale"/> (a non-positive or non-finite scale counts as 1): the first such row and the row after the last
    /// (exclusive end), clamped to 0..<see cref="Rows"/>. A row counts by its whole pitch square. (0, 0) for an empty viewport, NaN
    /// or a viewport outside the grid.
    /// </summary>
    public (int First, int End) RowsInView(double top, double height, double scale = 1.0)
    {
        if (double.IsNaN(top) || double.IsNaN(height) || !(height > 0) || Rows == 0)
        {
            return (0, 0);
        }
        double pitch = Pitch * UixPixel.SafeScale(scale);
        double firstD = Math.Floor(top / pitch);
        double endD = Math.Ceiling((top + height) / pitch);
        int first = (int)Math.Clamp(firstD, 0, Rows);
        int end = (int)Math.Clamp(endD, 0, Rows);
        return end > first ? (first, end) : (0, 0);
    }

    /// <summary>
    /// The cell under (<paramref name="x"/>, <paramref name="y"/>) — render pixels relative to the grid origin at GUI
    /// scale <paramref name="scale"/> (a non-positive or non-finite scale counts as 1) — using vanilla's hover test: the
    /// whole pitch square (slot plus padding), left / top edges inclusive, right / bottom exclusive. -1 outside the grid
    /// or for NaN.
    /// </summary>
    public int HoverIndex(double x, double y, double scale = 1.0)
    {
        double s = UixPixel.SafeScale(scale);
        if (double.IsNaN(x) || double.IsNaN(y) || x < 0 || y < 0 || Columns == 0 || Rows == 0)
        {
            return -1;
        }
        double pitch = Pitch * s;
        double colD = Math.Floor(x / pitch);
        double rowD = Math.Floor(y / pitch);
        if (colD >= Columns || rowD >= Rows)
        {
            return -1;
        }
        return (int)rowD * Columns + (int)colD;
    }
}
