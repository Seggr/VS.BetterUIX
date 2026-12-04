using System;
using System.Collections.Generic;
using System.Globalization;

namespace BetterUIX.Controls.Controls;

/// <summary>Checkbox state including the "some children checked" mixed state.</summary>
public enum UixCheckState
{
    Unchecked,
    Checked,
    Indeterminate,
}

/// <summary>Pure checkbox / radio-group logic (tri-state aggregation, toggling, keyboard navigation).</summary>
public static class UixCheckLogic
{
    /// <summary>
    /// Tri-state "select all" parent state: unchecked when no child is checked, checked when all are,
    /// indeterminate otherwise. A parent without children is unchecked.
    /// </summary>
    public static UixCheckState Aggregate(int checkedCount, int total)
    {
        if (total <= 0 || checkedCount <= 0)
        {
            return UixCheckState.Unchecked;
        }
        return checkedCount >= total ? UixCheckState.Checked : UixCheckState.Indeterminate;
    }

    /// <summary>Tri-state parent state for a list of child checked flags.</summary>
    public static UixCheckState Aggregate(IEnumerable<bool> children)
    {
        ArgumentNullException.ThrowIfNull(children);
        int total = 0;
        int on = 0;
        foreach (bool c in children)
        {
            total++;
            if (c)
            {
                on++;
            }
        }
        return Aggregate(on, total);
    }

    /// <summary>
    /// The checked value after a click (browser semantics): an indeterminate box becomes checked,
    /// otherwise the value flips.
    /// </summary>
    public static bool NextChecked(bool isChecked, bool indeterminate) => indeterminate || !isChecked;

    /// <summary>
    /// The next enabled index from <paramref name="current"/> in <paramref name="direction"/> (+1 / -1),
    /// wrapping around (radio-group arrow keys). Returns <paramref name="current"/> when no other item is
    /// enabled, and -1 for an empty list.
    /// </summary>
    public static int NextEnabled(int current, int direction, IReadOnlyList<bool> enabled)
    {
        ArgumentNullException.ThrowIfNull(enabled);
        int n = enabled.Count;
        if (n == 0)
        {
            return -1;
        }
        int step = direction < 0 ? -1 : 1;
        int start = current < 0 || current >= n ? (step > 0 ? -1 : n) : current;
        for (int i = 1; i <= n; i++)
        {
            int index = ((start + step * i) % n + n) % n;
            if (enabled[index])
            {
                return index;
            }
        }
        return current;
    }
}

/// <summary>Keys a focused slider responds to.</summary>
public enum UixSliderKey
{
    None,
    Decrease,
    Increase,
    PageDecrease,
    PageIncrease,
    Home,
    End,
}

/// <summary>When a slider shows the value tooltip above its thumb(s).</summary>
public enum UixSliderTooltip
{
    /// <summary>No tooltip.</summary>
    Never,

    /// <summary>On hover, keyboard focus and while dragging (the playground default).</summary>
    Auto,

    /// <summary>Always visible.</summary>
    Always,
}

/// <summary>Pure slider maths: snapping, value / position mapping, thumb picking, keyboard steps, formatting.</summary>
public static class UixSliderMath
{
    /// <summary>
    /// Number of decimals of a step (0.1 gives 1, 5 gives 0); used for snapping and formatting. Never throws:
    /// invalid steps and steps too large to carry a fraction (beyond the decimal range) give 0.
    /// </summary>
    public static int Decimals(double step)
    {
        // At or above 2^53 every double is an integer (and 1e30 would overflow the decimal conversion).
        if (step <= 0 || double.IsNaN(step) || double.IsInfinity(step) || step >= 9007199254740992d)
        {
            return 0;
        }
        return CountDecimals((decimal)step);
    }

    /// <summary>
    /// Float overload: converts through <c>decimal</c> at float precision, so 0.1f counts as 0.1 (1 decimal)
    /// rather than its double expansion 0.100000001490116.
    /// </summary>
    public static int Decimals(float step)
    {
        // At or above 2^24 every float is an integer (and float.MaxValue would overflow the decimal conversion).
        if (step <= 0f || float.IsNaN(step) || float.IsInfinity(step) || step >= 16777216f)
        {
            return 0;
        }
        return CountDecimals((decimal)step);
    }

    private static int CountDecimals(decimal d)
    {
        string s = d.ToString(CultureInfo.InvariantCulture);
        int dot = s.IndexOf('.');
        return dot < 0 ? 0 : s.TrimEnd('0').Length - dot - 1;
    }

    /// <summary>
    /// Snaps <paramref name="value"/> to the step grid anchored at <paramref name="min"/> and clamps it to
    /// the range. A non-positive step only clamps. Grid ties round up like JavaScript <c>Math.round</c>
    /// (the playground's snap), not to even. The result is rounded to the step's decimals so float error
    /// does not accumulate (0.1 + 0.2 stays 0.3), and a negative zero becomes +0.
    /// </summary>
    public static float Snap(float value, float min, float max, float step)
    {
        if (max < min)
        {
            (min, max) = (max, min);
        }
        if (float.IsNaN(value))
        {
            return PositiveZero(min);
        }
        if (step <= 0f)
        {
            return PositiveZero(Math.Clamp(value, min, max));
        }
        double snapped = JsRound((value - (double)min) / step) * step + min;
        snapped = Math.Round(snapped, Math.Min(15, Decimals(step) + DecimalsOfAnchor(min)), MidpointRounding.AwayFromZero);
        return PositiveZero(Math.Clamp((float)snapped, min, max));
    }

    /// <summary>JavaScript <c>Math.round</c>: nearest integer, exact halves towards +infinity (-2.5 gives -2).</summary>
    internal static double JsRound(double x)
    {
        double floor = Math.Floor(x);
        return x - floor >= 0.5 ? floor + 1d : floor;
    }

    private static float PositiveZero(float v) => v == 0f ? 0f : v;

    /// <summary>Drops the minus sign of a formatted number that is all zeros ("-0.0" becomes "0.0").</summary>
    internal static string StripNegativeZero(string number)
        => number.Length > 1 && number[0] == '-' && number.AsSpan(1).IndexOfAnyExcept('0', '.') < 0
            ? number.Substring(1)
            : number;

    private static int DecimalsOfAnchor(float min) => Decimals(MathF.Abs(min) - MathF.Floor(MathF.Abs(min)));

    /// <summary>Position of <paramref name="value"/> in the range as 0..1 (0 for an empty range).</summary>
    public static float Fraction(float value, float min, float max)
        => max <= min ? 0f : Math.Clamp((value - min) / (max - min), 0f, 1f);

    /// <summary>Value at fraction 0..1 of the range (unsnapped).</summary>
    public static float ValueAt(float fraction, float min, float max)
        => min + Math.Clamp(fraction, 0f, 1f) * (max - min);

    /// <summary>
    /// X centre of a thumb at <paramref name="fraction"/>: the thumb travels inside the track so it never
    /// overhangs the slider bounds (thumb centres span [left + size/2, left + width - size/2]).
    /// </summary>
    public static float ThumbCenter(float fraction, float left, float width, float thumbSize)
    {
        float travel = Math.Max(0f, width - thumbSize);
        return left + thumbSize * 0.5f + Math.Clamp(fraction, 0f, 1f) * travel;
    }

    /// <summary>Inverse of <see cref="ThumbCenter"/>: the fraction 0..1 for a pointer at <paramref name="x"/>.</summary>
    public static float FractionAt(float x, float left, float width, float thumbSize)
    {
        float travel = width - thumbSize;
        if (travel <= 0f)
        {
            return 0f;
        }
        return Math.Clamp((x - left - thumbSize * 0.5f) / travel, 0f, 1f);
    }

    /// <summary>
    /// Index of the range thumb a press at <paramref name="value"/> moves: the nearer one; on a tie the
    /// upper thumb when the press is above it (so stacked thumbs can still be pulled apart upwards).
    /// </summary>
    public static int NearestThumb(float value, float lower, float upper)
    {
        float d0 = Math.Abs(value - lower);
        float d1 = Math.Abs(value - upper);
        return d1 < d0 || (d1 == d0 && value > upper) ? 1 : 0;
    }

    /// <summary>Keeps range thumbs from crossing: the lower thumb stays at or below the upper and vice versa.</summary>
    public static float ConstrainThumb(int thumb, float value, float lower, float upper)
        => thumb == 0 ? Math.Min(value, upper) : Math.Max(value, lower);

    /// <summary>
    /// The unsnapped value after a key press: arrows move one step (ten with shift), page keys a tenth of
    /// the range, Home / End jump to the ends.
    /// </summary>
    public static float ApplyKey(UixSliderKey key, float value, float min, float max, float step, bool shift)
    {
        float big = (max - min) / 10f;
        float mult = shift ? 10f : 1f;
        return key switch
        {
            UixSliderKey.Decrease => value - step * mult,
            UixSliderKey.Increase => value + step * mult,
            UixSliderKey.PageDecrease => value - big * mult,
            UixSliderKey.PageIncrease => value + big * mult,
            UixSliderKey.Home => min,
            UixSliderKey.End => max,
            _ => value,
        };
    }

    /// <summary>
    /// Formats a value with the step's decimals into <paramref name="template"/>, where <c>{v}</c> is the
    /// value (e.g. <c>"{v} chunks"</c>). A null or empty template yields the number alone. A value that
    /// rounds to zero prints without a minus sign ("0.0", never "-0.0").
    /// </summary>
    public static string Format(float value, float step, string? template)
    {
        string number = StripNegativeZero(value.ToString("F" + Decimals(step), CultureInfo.InvariantCulture));
        return string.IsNullOrEmpty(template) ? number : template.Replace("{v}", number, StringComparison.Ordinal);
    }

    /// <summary>Range label "lo – hi" with both values formatted.</summary>
    public static string FormatRange(float lower, float upper, float step, string? template)
        => Format(lower, step, template) + " – " + Format(upper, step, template);
}

/// <summary>Pure number-input maths: stepping, clamping, parsing, formatting and hold-to-repeat timing.</summary>
public static class UixNumberMath
{
    /// <summary>Delay before a held stepper starts repeating, seconds.</summary>
    public const float InitialRepeatDelay = 0.4f;

    /// <summary>Fastest repeat interval, seconds.</summary>
    public const float MinRepeatDelay = 0.04f;

    /// <summary>Each repeat comes 20% sooner than the previous one, down to <see cref="MinRepeatDelay"/>.</summary>
    public static float NextRepeatDelay(float delay) => Math.Max(MinRepeatDelay, delay * 0.8f);

    public static double Clamp(double value, double min, double max)
    {
        if (max < min)
        {
            (min, max) = (max, min);
        }
        return double.IsNaN(value) ? min : Math.Clamp(value, min, max);
    }

    /// <summary>
    /// One stepper press: value + direction * step, clamped and rounded to the step's decimals
    /// (1.2 + 0.1 is exactly 1.3). Halves round away from zero like JavaScript <c>toFixed</c> (the playground's
    /// stepper); decimals are capped at 15 (Math.Round's limit); a negative zero becomes +0.
    /// </summary>
    public static double Step(double value, int direction, double step, double min, double max)
    {
        int dir = Math.Sign(direction);
        double v = Clamp(value + dir * step, min, max);
        double rounded = Math.Round(v, RoundDigits(step), MidpointRounding.AwayFromZero);
        return rounded == 0d ? 0d : rounded;
    }

    /// <summary>
    /// Like JavaScript <c>String(+v.toFixed(decimals))</c>: the step's decimals (capped at 15), trailing zeros
    /// removed, and a value that rounds to zero prints as "0" (never "-0").
    /// </summary>
    public static string Format(double value, double step)
    {
        int decimals = RoundDigits(step);
        double rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        if (rounded == 0d)
        {
            rounded = 0d;
        }
        string pattern = decimals > 0 ? "0." + new string('#', decimals) : "0";
        return rounded.ToString(pattern, CultureInfo.InvariantCulture);
    }

    private static int RoundDigits(double step) => Math.Min(15, UixSliderMath.Decimals(step));

    /// <summary>Parses a typed value (invariant culture; a decimal comma is accepted as well).</summary>
    public static bool TryParse(string? text, out double value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        string s = text.Trim().Replace(',', '.');
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !double.IsNaN(value) && !double.IsInfinity(value);
    }

    /// <summary>True when <paramref name="text"/> parses and lies within [min, max] (the CSS :valid state).</summary>
    public static bool IsValid(string? text, double min, double max)
        => TryParse(text, out double v) && v >= Math.Min(min, max) && v <= Math.Max(min, max);

    public static bool CanDecrement(double value, double min) => value > min;

    public static bool CanIncrement(double value, double max) => value < max;
}
