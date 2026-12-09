using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>A colour in HSV: hue in degrees [0, 360], saturation and value 0..1.</summary>
public readonly record struct UixHsv(float H, float S, float V);

/// <summary>Pure colour conversions for the colour picker and the token view (HSV, hex, alpha compositing).</summary>
public static class UixColorMath
{
    /// <summary>The hue bar's stops (CSS <c>linear-gradient(90deg, #f00, #ff0, #0f0, #0ff, #00f, #f0f, #f00)</c>).</summary>
    public static IReadOnlyList<UixColor> HueStops { get; } = new[]
    {
        new UixColor(1f, 0f, 0f),
        new UixColor(1f, 1f, 0f),
        new UixColor(0f, 1f, 0f),
        new UixColor(0f, 1f, 1f),
        new UixColor(0f, 0f, 1f),
        new UixColor(1f, 0f, 1f),
        new UixColor(1f, 0f, 0f),
    };

    public static float Clamp01(float v) => float.IsNaN(v) ? 0f : Math.Clamp(v, 0f, 1f);

    /// <summary>
    /// HSV to RGB. <paramref name="h"/> is in degrees and wraps (360 = 0); <paramref name="s"/> and
    /// <paramref name="v"/> are clamped to 0..1.
    /// </summary>
    public static UixColor HsvToRgb(float h, float s, float v, float a = 1f)
    {
        s = Clamp01(s);
        v = Clamp01(v);
        float hue = float.IsFinite(h) ? h % 360f : 0f;
        if (hue < 0f)
        {
            hue += 360f;
        }
        float c = v * s;
        float hp = hue / 60f;
        float x = c * (1f - MathF.Abs(hp % 2f - 1f));
        (float r, float g, float b) = (int)MathF.Floor(hp) switch
        {
            0 => (c, x, 0f),
            1 => (x, c, 0f),
            2 => (0f, c, x),
            3 => (0f, x, c),
            4 => (x, 0f, c),
            _ => (c, 0f, x),
        };
        float m = v - c;
        return new UixColor(r + m, g + m, b + m, Clamp01(a));
    }

    public static UixColor HsvToRgb(UixHsv hsv, float a = 1f) => HsvToRgb(hsv.H, hsv.S, hsv.V, a);

    /// <summary>RGB to HSV (alpha ignored). Greys have hue 0 and saturation 0; black has saturation 0.</summary>
    public static UixHsv RgbToHsv(UixColor c)
    {
        float r = Clamp01(c.R);
        float g = Clamp01(c.G);
        float b = Clamp01(c.B);
        float max = Math.Max(r, Math.Max(g, b));
        float min = Math.Min(r, Math.Min(g, b));
        float d = max - min;
        float h = 0f;
        if (d > 0f)
        {
            if (max == r)
            {
                h = 60f * ((g - b) / d % 6f);
            }
            else if (max == g)
            {
                h = 60f * ((b - r) / d + 2f);
            }
            else
            {
                h = 60f * ((r - g) / d + 4f);
            }
            if (h < 0f)
            {
                h += 360f;
            }
        }
        float s = max <= 0f ? 0f : d / max;
        return new UixHsv(h, s, max);
    }

    /// <summary>The fully saturated, full-value colour of hue <paramref name="h"/> (degrees).</summary>
    public static UixColor Hue(float h) => HsvToRgb(h, 1f, 1f);

    /// <summary>
    /// <paramref name="color"/> composited over the opaque <paramref name="background"/> (translucent
    /// tokens are flattened before contrast maths). The result is opaque.
    /// </summary>
    public static UixColor Flatten(UixColor color, UixColor background)
    {
        float a = Clamp01(color.A);
        return new UixColor(
            color.R * a + background.R * (1f - a),
            color.G * a + background.G * (1f - a),
            color.B * a + background.B * (1f - a),
            1f);
    }

    /// <summary>Alpha snapped to whole bytes (the hex format's resolution).</summary>
    public static float QuantizeAlpha(float a) => MathF.Round(Clamp01(a) * 255f) / 255f;

    /// <summary>
    /// The fraction 0..1 of <paramref name="position"/> along a span of <paramref name="length"/> starting
    /// at 0 (pointer mapping of the picker's bars and area), clamped. A zero length gives 0.
    /// </summary>
    public static float FractionAt(float position, float length)
        => length <= 0f ? 0f : Clamp01(position / length);

    /// <summary>
    /// Saturation / value under a pointer at (<paramref name="x"/>, <paramref name="y"/>) relative to the
    /// area's top-left: saturation grows to the right, value grows upwards.
    /// </summary>
    public static (float S, float V) AreaAt(float x, float y, float width, float height)
        => (FractionAt(x, width), 1f - FractionAt(y, height));

    /// <summary>Hue in degrees under a pointer at <paramref name="x"/> along a bar of <paramref name="width"/>.</summary>
    public static float HueAt(float x, float width) => FractionAt(x, width) * 360f;
}

/// <summary>The parts of a colour picker that take keyboard focus, in Tab order.</summary>
public enum UixColorPickerPart
{
    Area,
    Hue,
    Alpha,
    Swatches,
}

/// <summary>
/// The colour picker's value as HSV + alpha (kept in HSV so the hue survives greys, like the
/// playground's picker). Pure: pointer and keyboard changes return new states.
/// </summary>
public readonly record struct UixColorPickerState(float H, float S, float V, float A)
{
    /// <summary>Keyboard step (fraction of the range), and with Shift.</summary>
    public const float Step = 0.01f;

    public const float ShiftStep = 0.1f;

    public static UixColorPickerState FromColor(UixColor color)
    {
        UixHsv hsv = UixColorMath.RgbToHsv(color);
        return new UixColorPickerState(hsv.H, hsv.S, hsv.V, UixColorMath.Clamp01(color.A));
    }

    /// <summary>The colour (straight alpha).</summary>
    public UixColor Color => UixColorMath.HsvToRgb(H, S, V, A);

    /// <summary>The colour in <see cref="UixColor.ToHex"/> format (#rrggbb, or #rrggbbaa when translucent).</summary>
    public string Hex => Color.ToHex();

    /// <summary>Pointer in the saturation / value area (relative to its top-left).</summary>
    public UixColorPickerState WithArea(float x, float y, float width, float height)
    {
        (float s, float v) = UixColorMath.AreaAt(x, y, width, height);
        return this with { S = s, V = v };
    }

    /// <summary>Pointer on the hue bar.</summary>
    public UixColorPickerState WithHueAt(float x, float width) => this with { H = UixColorMath.HueAt(x, width) };

    /// <summary>Pointer on the alpha bar (snapped to whole bytes).</summary>
    public UixColorPickerState WithAlphaAt(float x, float width)
        => this with { A = UixColorMath.QuantizeAlpha(UixColorMath.FractionAt(x, width)) };

    /// <summary>
    /// Arrow keys on a part: <paramref name="dx"/> / <paramref name="dy"/> are -1, 0 or +1 (right / up
    /// positive), one <see cref="Step"/> each (<see cref="ShiftStep"/> with Shift). The area moves
    /// saturation (x) and value (y); the bars move hue (0..360) or alpha by the sum of both.
    /// </summary>
    public UixColorPickerState Nudge(UixColorPickerPart part, int dx, int dy, bool shift)
    {
        float step = shift ? ShiftStep : Step;
        float fx = dx * step;
        float fy = dy * step;
        return part switch
        {
            UixColorPickerPart.Area => this with { S = UixColorMath.Clamp01(S + fx), V = UixColorMath.Clamp01(V + fy) },
            UixColorPickerPart.Hue => this with { H = Math.Clamp(H + (fx + fy) * 360f, 0f, 360f) },
            UixColorPickerPart.Alpha => this with { A = UixColorMath.Clamp01(A + fx + fy) },
            _ => this,
        };
    }

    /// <summary>Parses a hex colour (#RGB, #RGBA, #RRGGBB, #RRGGBBAA); null when invalid.</summary>
    public static UixColorPickerState? TryParse(string? hex)
        => UixColor.TryFromHex(hex, out UixColor color) ? FromColor(color) : null;
}

/// <summary>Pure layout of the colour picker (unscaled, relative to its top-left).</summary>
public sealed class UixColorPickerLayout
{
    private readonly float[] swatchX;
    private readonly float[] swatchY;
    private readonly float partGap;

    private UixColorPickerLayout(float width, float gap, float inputHeight, int swatchCount)
    {
        Width = width;
        partGap = gap;
        float y = 0f;
        Area = new UixLayoutRect(0f, y, width, UixDataMetrics.PickerAreaHeight);
        y += Area.Height + gap;
        Hue = new UixLayoutRect(0f, y, width, UixDataMetrics.PickerBarHeight);
        y += Hue.Height + gap;
        Alpha = new UixLayoutRect(0f, y, width, UixDataMetrics.PickerBarHeight);
        y += Alpha.Height + gap;
        float rowHeight = Math.Max(UixDataMetrics.PickerPreviewSize, inputHeight);
        Preview = new UixLayoutRect(0f, y + (rowHeight - UixDataMetrics.PickerPreviewSize) / 2f,
            UixDataMetrics.PickerPreviewSize, UixDataMetrics.PickerPreviewSize);
        float hexX = UixDataMetrics.PickerPreviewSize + UixDataMetrics.PickerRowGap;
        Hex = new UixLayoutRect(hexX, y + (rowHeight - inputHeight) / 2f, Math.Max(0f, width - hexX), inputHeight);
        y += rowHeight;

        swatchX = new float[Math.Max(0, swatchCount)];
        swatchY = new float[swatchX.Length];
        float s = UixDataMetrics.SwatchSize;
        float sg = UixDataMetrics.SwatchGap;
        int perRow = Math.Max(1, (int)MathF.Floor((width + sg) / (s + sg)));
        if (swatchX.Length > 0)
        {
            y += gap;
            for (int i = 0; i < swatchX.Length; i++)
            {
                swatchX[i] = i % perRow * (s + sg);
                swatchY[i] = y + i / perRow * (s + sg);
            }
            int rows = (swatchX.Length + perRow - 1) / perRow;
            y += rows * s + (rows - 1) * sg;
        }
        SwatchesPerRow = perRow;
        Height = y;
    }

    public float Width { get; }

    public float Height { get; }

    public UixLayoutRect Area { get; }

    public UixLayoutRect Hue { get; }

    public UixLayoutRect Alpha { get; }

    public UixLayoutRect Preview { get; }

    /// <summary>Where the hex input goes (the extension places a text field there).</summary>
    public UixLayoutRect Hex { get; }

    public int SwatchCount => swatchX.Length;

    public int SwatchesPerRow { get; }

    public UixLayoutRect Swatch(int index) => new(swatchX[index], swatchY[index], UixDataMetrics.SwatchSize, UixDataMetrics.SwatchSize);

    /// <summary>
    /// The swatch's hit rect (ST-03, D27: the 22 swatch is exempt only as a drawn part): the swatch grown by half the
    /// <see cref="UixDataMetrics.SwatchGap"/> (3) on every side, so neighbours meet in the middle of the gap and never overlap; at
    /// the picker's edges it stays inside the picker (never past 0, <see cref="Width"/> or <see cref="Height"/>), and the first row
    /// grows up by at most half the part gap, clear of the hex input above. Each hit is at least 25 x 25 (22 + one inner side)
    /// whenever the picker is wide enough for a swatch plus the slop. Hover and click both use it (<see cref="HitTest"/>).
    /// </summary>
    public UixLayoutRect SwatchHit(int index)
    {
        UixLayoutRect r = Swatch(index);
        float slop = UixDataMetrics.SwatchGap * 0.5f;
        float top = r.Y - (index < SwatchesPerRow ? Math.Min(slop, partGap * 0.5f) : slop);
        float left = Math.Max(0f, r.X - slop);
        float right = Math.Max(r.Right, Math.Min(Width, r.Right + slop));
        float bottom = Math.Max(r.Bottom, Math.Min(Height, r.Bottom + slop));
        return new UixLayoutRect(left, top, right - left, bottom - top);
    }

    /// <summary>
    /// Lays the picker out at <paramref name="width"/> with <paramref name="gap"/> between the parts (spacing
    /// step 3), an input of <paramref name="inputHeight"/> and <paramref name="swatchCount"/> swatches that
    /// wrap (22px, 6px apart).
    /// </summary>
    public static UixColorPickerLayout Create(float width, float gap, float inputHeight, int swatchCount)
        => new(Math.Max(0f, width), Math.Max(0f, gap), Math.Max(0f, inputHeight), swatchCount);

    /// <summary>The part under (x, y) (relative); the swatch index for swatches, -1 otherwise. Null for none.</summary>
    public (UixColorPickerPart Part, int Swatch)? HitTest(float x, float y)
    {
        if (Area.Contains(x, y))
        {
            return (UixColorPickerPart.Area, -1);
        }
        if (Hue.Contains(x, y))
        {
            return (UixColorPickerPart.Hue, -1);
        }
        if (Alpha.Contains(x, y))
        {
            return (UixColorPickerPart.Alpha, -1);
        }
        for (int i = 0; i < swatchX.Length; i++)
        {
            if (SwatchHit(i).Contains(x, y))
            {
                return (UixColorPickerPart.Swatches, i);
            }
        }
        return null;
    }
}

/// <summary>A layout rectangle in unscaled pixels.</summary>
public readonly record struct UixLayoutRect(float X, float Y, float Width, float Height)
{
    public float Right => X + Width;

    public float Bottom => Y + Height;

    /// <summary>Whether (x, y) lies inside (left / top edges inclusive, right / bottom exclusive).</summary>
    public bool Contains(float x, float y) => x >= X && x < Right && y >= Y && y < Bottom;
}

/// <summary>WCAG contrast rating of a ratio.</summary>
public enum UixContrastRating
{
    Fail,
    AaLarge,
    Aa,
    Aaa,
}

/// <summary>Pure WCAG contrast rating (the token view's badges).</summary>
public static class UixContrast
{
    /// <summary>AAA from 7, AA from 4.5, AA large from 3, otherwise fail.</summary>
    public static UixContrastRating Rate(float ratio) => ratio switch
    {
        >= 7f => UixContrastRating.Aaa,
        >= 4.5f => UixContrastRating.Aa,
        >= 3f => UixContrastRating.AaLarge,
        _ => UixContrastRating.Fail,
    };

    public static string Label(UixContrastRating rating) => rating switch
    {
        UixContrastRating.Aaa => "AAA",
        UixContrastRating.Aa => "AA",
        UixContrastRating.AaLarge => "AA large",
        _ => "fail",
    };

    /// <summary>
    /// "4.52 AA" (two decimals, invariant culture). The value is truncated, not rounded, so it never
    /// overstates the contrast and always agrees with the rating (2.999 shows "2.99 fail", not "3.00 fail").
    /// </summary>
    public static string Describe(float ratio)
    {
        UixContrastRating rating = Rate(ratio);
        if (!float.IsFinite(ratio) || Math.Abs(ratio) > 1e9f)
        {
            return ratio.ToString("0.00", CultureInfo.InvariantCulture) + " " + Label(rating);
        }
        // decimal keeps the float's shortest digits (4.52f stays 4.52, not 4.5199999).
        decimal shown = Math.Floor((decimal)ratio * 100m) / 100m;
        if (Rate((float)shown) != rating)
        {
            // The decimal conversion rounded a value just under a threshold up onto it.
            shown -= 0.01m;
        }
        return shown.ToString("0.00", CultureInfo.InvariantCulture) + " " + Label(rating);
    }

    /// <summary>
    /// Contrast of a (possibly translucent) token against an opaque <paramref name="background"/>: the
    /// token is flattened onto the background first.
    /// </summary>
    public static float Against(UixColor color, UixColor background)
        => UixColor.ContrastRatio(UixColorMath.Flatten(color, background), background);
}

/// <summary>Sort direction of a table column.</summary>
public enum UixSortDirection
{
    None,
    Ascending,
    Descending,
}

/// <summary>Pure table sorting: header click cycling and a stable row order.</summary>
public static class UixTableSort
{
    /// <summary>
    /// The sort after clicking column <paramref name="clicked"/> while sorted by <paramref name="column"/>
    /// in <paramref name="direction"/>: a different (or no) column starts ascending, then the same column
    /// goes descending, then back to unsorted (column -1).
    /// </summary>
    public static (int Column, UixSortDirection Direction) Next(int column, UixSortDirection direction, int clicked)
    {
        if (clicked != column || direction == UixSortDirection.None)
        {
            return (clicked, UixSortDirection.Ascending);
        }
        return direction == UixSortDirection.Ascending ? (clicked, UixSortDirection.Descending) : (-1, UixSortDirection.None);
    }

    /// <summary>
    /// Compares two cells: numerically when both have a sort value, numbers before text otherwise, text
    /// case-insensitively (invariant culture).
    /// </summary>
    public static int Compare(UixTableCell a, UixTableCell b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        double? x = a.SortValue;
        double? y = b.SortValue;
        if (x.HasValue && y.HasValue)
        {
            return x.Value.CompareTo(y.Value);
        }
        if (x.HasValue != y.HasValue)
        {
            return x.HasValue ? -1 : 1;
        }
        return string.Compare(a.Text, b.Text, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase);
    }

    /// <summary>
    /// The display order of <paramref name="rows"/> sorted by <paramref name="column"/>: row indices,
    /// stable (equal keys keep their data order, also when descending). Unsorted (None or an invalid
    /// column) gives the data order.
    /// </summary>
    public static int[] Order(IReadOnlyList<IReadOnlyList<UixTableCell>> rows, int column, UixSortDirection direction)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var order = new int[rows.Count];
        for (int i = 0; i < order.Length; i++)
        {
            order[i] = i;
        }
        if (direction == UixSortDirection.None || column < 0)
        {
            return order;
        }
        int sign = direction == UixSortDirection.Descending ? -1 : 1;
        UixTableCell Cell(int row) => column < rows[row].Count ? rows[row][column] : UixTableCell.Empty;
        // Insertion sort: stable and plenty for GUI-sized tables.
        for (int i = 1; i < order.Length; i++)
        {
            int current = order[i];
            int j = i - 1;
            while (j >= 0 && sign * Compare(Cell(order[j]), Cell(current)) > 0)
            {
                order[j + 1] = order[j];
                j--;
            }
            order[j + 1] = current;
        }
        return order;
    }
}

/// <summary>Pure table geometry (unscaled): column widths and hit testing.</summary>
public static class UixTableLayout
{
    /// <summary>
    /// Column widths for <paramref name="available"/> width: columns with a fixed width keep it; the rest
    /// share what is left by their flex weights, but never below their minimum width (a column held at its
    /// minimum drops out of the sharing). When even the minimums do not fit, the columns get their minimums.
    /// </summary>
    public static float[] ColumnWidths(IReadOnlyList<UixTableColumn> columns, float available)
    {
        ArgumentNullException.ThrowIfNull(columns);
        int n = columns.Count;
        var widths = new float[n];
        var pinned = new bool[n];
        float remaining = Math.Max(0f, available);
        for (int i = 0; i < n; i++)
        {
            if (columns[i].Width > 0f)
            {
                widths[i] = columns[i].Width;
                pinned[i] = true;
                remaining -= widths[i];
            }
        }
        // Each pass computes every unpinned column's share from the pass's starting remaining width and
        // flex sum, then pins (at its minimum) every column whose share falls below that minimum. Pinning
        // only after the whole pass keeps later columns from being shared against a stale flex sum. When a
        // pass pins nothing, its shares are final. Every pass but the last pins at least one column, so
        // there are at most n + 1 passes.
        var shares = new float[n];
        for (int pass = 0; pass <= n; pass++)
        {
            float flex = 0f;
            for (int i = 0; i < n; i++)
            {
                if (!pinned[i])
                {
                    flex += Math.Max(0f, columns[i].Flex);
                }
            }
            float pool = Math.Max(0f, remaining);
            bool changed = false;
            for (int i = 0; i < n; i++)
            {
                if (pinned[i])
                {
                    continue;
                }
                shares[i] = flex > 0f ? pool * Math.Max(0f, columns[i].Flex) / flex : 0f;
                if (shares[i] < columns[i].MinWidth)
                {
                    widths[i] = columns[i].MinWidth;
                    pinned[i] = true;
                    remaining -= widths[i];
                    changed = true;
                }
            }
            if (!changed)
            {
                for (int i = 0; i < n; i++)
                {
                    if (!pinned[i])
                    {
                        widths[i] = shares[i];
                    }
                }
                break;
            }
        }
        return widths;
    }

    /// <summary>Left edges of columns laid out from 0.</summary>
    public static float[] Lefts(IReadOnlyList<float> widths)
    {
        ArgumentNullException.ThrowIfNull(widths);
        var lefts = new float[widths.Count];
        float x = 0f;
        for (int i = 0; i < lefts.Length; i++)
        {
            lefts[i] = x;
            x += widths[i];
        }
        return lefts;
    }

    /// <summary>The column containing <paramref name="x"/> (relative to the first column's left), -1 outside.</summary>
    public static int ColumnAt(float x, IReadOnlyList<float> widths)
    {
        ArgumentNullException.ThrowIfNull(widths);
        float left = 0f;
        for (int i = 0; i < widths.Count; i++)
        {
            if (x >= left && x < left + widths[i])
            {
                return i;
            }
            left += widths[i];
        }
        return -1;
    }

    /// <summary>
    /// The display row containing <paramref name="y"/> (relative to the table's content top, i.e. the header
    /// top): rows follow the header, -1 in the header or outside.
    /// </summary>
    public static int RowAt(float y, float headerHeight, float rowHeight, int rowCount)
    {
        if (rowHeight <= 0f || y < headerHeight)
        {
            return -1;
        }
        int row = (int)MathF.Floor((y - headerHeight) / rowHeight);
        return row >= 0 && row < rowCount ? row : -1;
    }

    /// <summary>Whether <paramref name="y"/> (relative to the header top) lies in the header.</summary>
    public static bool InHeader(float y, float headerHeight) => y >= 0f && y < headerHeight;

    /// <summary>Total table height: borders, header and rows.</summary>
    public static float Height(float headerHeight, float rowHeight, int rowCount, float border)
        => 2f * border + headerHeight + Math.Max(0, rowCount) * rowHeight;
}

/// <summary>Pure list keyboard / selection rules (non-wrapping, like the playground's list).</summary>
public static class UixListLogic
{
    /// <summary>
    /// The next selectable index from <paramref name="current"/> in <paramref name="direction"/> (+1 / -1)
    /// without wrapping: stays on <paramref name="current"/> at the ends. From -1 Down goes to the first and
    /// Up to the last selectable entry; -1 when nothing is selectable.
    /// </summary>
    public static int Step(int current, int direction, IReadOnlyList<bool> selectable)
    {
        ArgumentNullException.ThrowIfNull(selectable);
        if (current < 0 || current >= selectable.Count)
        {
            return direction >= 0 ? UixListNavigation.First(selectable) : UixListNavigation.Last(selectable);
        }
        int step = direction >= 0 ? 1 : -1;
        for (int i = current + step; i >= 0 && i < selectable.Count; i += step)
        {
            if (selectable[i])
            {
                return i;
            }
        }
        return selectable[current] ? current : UixListNavigation.First(selectable);
    }

    /// <summary>
    /// Chooses row <paramref name="index"/> (click, Enter, Space), updating <paramref name="selected"/> in
    /// place: single selection selects only it, multiple selection toggles it. Returns whether anything
    /// changed (false for an out-of-range index or re-choosing the single selection).
    /// </summary>
    public static bool Choose(bool[] selected, int index, bool multiple)
    {
        ArgumentNullException.ThrowIfNull(selected);
        if (index < 0 || index >= selected.Length)
        {
            return false;
        }
        if (multiple)
        {
            selected[index] = !selected[index];
            return true;
        }
        bool changed = !selected[index];
        for (int i = 0; i < selected.Length; i++)
        {
            changed |= i != index && selected[i];
            selected[i] = i == index;
        }
        return changed;
    }
}

/// <summary>Pure grid layout for the icon picker (CSS <c>repeat(auto-fill, minmax(min, 1fr))</c>).</summary>
public static class UixGridLayout
{
    /// <summary>How many columns of at least <paramref name="minCell"/> fit <paramref name="available"/> with <paramref name="gap"/> between (at least 1).</summary>
    public static int Columns(float available, float minCell, float gap)
    {
        if (minCell + gap <= 0f)
        {
            return 1;
        }
        return Math.Max(1, (int)MathF.Floor((available + gap) / (minCell + gap)));
    }

    /// <summary>The stretched cell size when <paramref name="columns"/> share <paramref name="available"/>.</summary>
    public static float CellSize(float available, int columns, float gap)
        => columns <= 0 ? 0f : Math.Max(0f, (available - gap * (columns - 1)) / columns);

    public static int Rows(int count, int columns) => count <= 0 || columns <= 0 ? 0 : (count + columns - 1) / columns;

    /// <summary>Height of <paramref name="rows"/> rows of square cells.</summary>
    public static float Height(int rows, float cell, float gap) => rows <= 0 ? 0f : rows * cell + (rows - 1) * gap;

    /// <summary>The item at (x, y) relative to the grid's top-left; -1 in a gap, past the last item or outside.</summary>
    public static int IndexAt(float x, float y, int columns, float cell, float gap, int count)
    {
        if (x < 0f || y < 0f || columns <= 0 || cell <= 0f)
        {
            return -1;
        }
        int col = (int)MathF.Floor(x / (cell + gap));
        int row = (int)MathF.Floor(y / (cell + gap));
        if (col >= columns || x - col * (cell + gap) >= cell || y - row * (cell + gap) >= cell)
        {
            return -1;
        }
        int index = row * columns + col;
        return index < count ? index : -1;
    }

    /// <summary>
    /// Arrow-key movement: <paramref name="dx"/> steps one item, <paramref name="dy"/> one row
    /// (<paramref name="columns"/> items), clamped to the items (like the playground's grid). -1 when empty.
    /// </summary>
    public static int Move(int index, int dx, int dy, int columns, int count)
    {
        if (count <= 0)
        {
            return -1;
        }
        if (index < 0 || index >= count)
        {
            return 0;
        }
        int next = index + dx + dy * Math.Max(1, columns);
        return Math.Clamp(next, 0, count - 1);
    }
}

/// <summary>Icon names (kebab-case, like the playground's icon set) and the icon picker's filter.</summary>
public static class UixIconNames
{
    /// <summary>"ChevronsUpDown" becomes "chevrons-up-down".</summary>
    public static string Name(UixIcon icon)
    {
        string pascal = icon.ToString();
        var sb = new StringBuilder(pascal.Length + 4);
        for (int i = 0; i < pascal.Length; i++)
        {
            char c = pascal[i];
            if (char.IsUpper(c))
            {
                if (i > 0)
                {
                    sb.Append('-');
                }
                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    /// <summary>All icons, in declaration order.</summary>
    public static IReadOnlyList<UixIcon> All { get; } = Enum.GetValues<UixIcon>();

    /// <summary>
    /// The icons whose name contains the trimmed <paramref name="query"/> (case-insensitive), in order.
    /// An empty query keeps every icon.
    /// </summary>
    public static List<UixIcon> Filter(IReadOnlyList<UixIcon> icons, string? query)
    {
        ArgumentNullException.ThrowIfNull(icons);
        string q = (query ?? "").Trim();
        var result = new List<UixIcon>(icons.Count);
        foreach (UixIcon icon in icons)
        {
            if (q.Length == 0 || Name(icon).Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(icon);
            }
        }
        return result;
    }
}

/// <summary>Pure layout of a config list: section header and row tops, and where row controls go.</summary>
public sealed class UixConfigListLayout
{
    private readonly float[] tops;
    private readonly float[] heights;

    private UixConfigListLayout(float[] tops, float[] heights, float height, float controlX, float controlWidth, float labelX, float labelWidth)
    {
        this.tops = tops;
        this.heights = heights;
        Height = height;
        ControlX = controlX;
        ControlWidth = controlWidth;
        LabelX = labelX;
        LabelWidth = labelWidth;
    }

    /// <summary>Total height, borders included.</summary>
    public float Height { get; }

    /// <summary>Left edge and width of the control column (relative to the list).</summary>
    public float ControlX { get; }

    public float ControlWidth { get; }

    /// <summary>Left edge and width of the label / description column.</summary>
    public float LabelX { get; }

    public float LabelWidth { get; }

    public int Count => tops.Length;

    public float Top(int index) => tops[index];

    public float RowHeight(int index) => heights[index];

    /// <summary>The entry containing <paramref name="y"/> (relative), -1 outside.</summary>
    public int IndexAt(float y) => UixMenuLayout.IndexAt(tops, heights, y);

    /// <summary>
    /// The control column width for an inner row width (CSS <c>1fr minmax(min, max)</c>): the maximum when
    /// the label keeps at least <paramref name="minLabel"/>, shrinking down to the minimum.
    /// </summary>
    public static float ControlColumnWidth(float innerWidth, float gap, float minLabel, float min, float max)
        => Math.Clamp(innerWidth - gap - minLabel, min, Math.Max(min, max));

    /// <summary>
    /// Lays out entries top to bottom inside a 1px-bordered box of <paramref name="width"/>:
    /// <paramref name="entryHeights"/> are the entries' content heights (section: header line; row: the
    /// taller of its text block and its control), padded by <paramref name="sectionPadding"/> (top, bottom) or
    /// <paramref name="rowPaddingY"/> (both sides).
    /// </summary>
    public static UixConfigListLayout Create(
        float width,
        IReadOnlyList<bool> isSection,
        IReadOnlyList<float> entryHeights,
        float border,
        float rowPaddingX,
        float rowPaddingY,
        (float Top, float Bottom) sectionPadding,
        float gap,
        float minLabel,
        float controlMin,
        float controlMax)
    {
        ArgumentNullException.ThrowIfNull(isSection);
        ArgumentNullException.ThrowIfNull(entryHeights);
        int n = Math.Min(isSection.Count, entryHeights.Count);
        var heights = new float[n];
        for (int i = 0; i < n; i++)
        {
            heights[i] = isSection[i]
                ? sectionPadding.Top + entryHeights[i] + sectionPadding.Bottom
                : 2f * rowPaddingY + entryHeights[i];
        }
        float[] tops = UixMenuLayout.Tops(heights, border, 0f);
        float total = UixMenuLayout.TotalHeight(heights, border, 0f);
        float inner = Math.Max(0f, width - 2f * border - 2f * rowPaddingX);
        float control = ControlColumnWidth(inner, gap, minLabel, controlMin, controlMax);
        float labelX = border + rowPaddingX;
        float labelWidth = Math.Max(0f, inner - gap - control);
        float controlX = labelX + labelWidth + gap;
        return new UixConfigListLayout(tops, heights, total, controlX, control, labelX, labelWidth);
    }

    /// <summary>
    /// Where a control of <paramref name="width"/> x <paramref name="height"/> goes in row
    /// <paramref name="index"/>: right-aligned in the control column (width clamped to it), vertically centred.
    /// Relative to the list's top-left; returns the clamped width too.
    /// </summary>
    public (float X, float Y, float Width) Place(int index, float width, float height)
    {
        float w = Math.Min(Math.Max(0f, width), ControlWidth);
        return (ControlX + ControlWidth - w, tops[index] + (heights[index] - height) / 2f, w);
    }
}
