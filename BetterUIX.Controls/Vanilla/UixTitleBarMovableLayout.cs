using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Where the inline "Movable" label and switch sit in a dialog title bar (all rects in render pixels, relative to the
/// bar's top-left).
/// </summary>
/// <param name="Track">The switch track (<see cref="UixFormMetrics.SwitchWidth"/> x <see cref="UixFormMetrics.SwitchHeight"/> times <see cref="Unit"/>,
/// i.e. at most <see cref="UixTitleBarMovableLayout.MaxUnit"/> of a form switch).</param>
/// <param name="Label">The label text box (zero width at the track's left edge when <see cref="ShowLabel"/> is false).</param>
/// <param name="Hit">The clickable area: label and switch plus a small slop, at least <see cref="UixTitleBarMovableLayout.MinHitHeight"/>
/// high (bar permitting), never reaching the close icon.</param>
/// <param name="ShowLabel">False when the bar is too narrow to keep <see cref="UixTitleBarMovableLayout.MinTitleWidth"/> for the title.</param>
/// <param name="Unit">Render pixels per unscaled form-switch pixel (GUI scale × <see cref="UixTitleBarMovableLayout.MaxUnit"/>, shrunk for short bars).</param>
/// <param name="TitleMaxWidth">The widest the title may be (render px) without running into the label / switch.</param>
public readonly record struct UixTitleBarSwitchLayout(UixRect Track, UixRect Label, UixRect Hit, bool ShowLabel, float Unit, float TitleMaxWidth);

/// <summary>
/// Pure layout of the inline Fixed / Movable switch that replaces vanilla's title-bar menu icon and its Fixed / Movable
/// list: right-aligned just left of the close icon, "Movable" label first, then a compact <see cref="UixSwitch"/>-look
/// track (<see cref="MaxUnit"/> of a form switch) vertically centred on the close icon, shrunk further for short bars. The
/// hit area stays comfortable (<see cref="MinHitHeight"/>). Also the title truncation that keeps the title text clear of
/// it, and the hover area / text of the full-title tooltip shown for a truncated title.
/// </summary>
public static class UixTitleBarMovableLayout
{
    /// <summary>Unscaled gap between the switch track and the close icon's hit rect.</summary>
    public const float GapToClose = 10f;

    /// <summary>Unscaled gap between the label and the switch track.</summary>
    public const float LabelGap = 6f;

    /// <summary>Unscaled minimum space kept above and below the track (shorter bars shrink the switch).</summary>
    public const float VerticalPadding = 4f;

    /// <summary>Smallest switch size factor (of the unscaled 36 x 20 form switch) for very short bars.</summary>
    public const float MinUnit = 0.5f;

    /// <summary>Largest switch size factor: the title-bar switch is a compact 70% of the 36 x 20 form switch (25.2 x 14).</summary>
    public const float MaxUnit = 0.7f;

    /// <summary>Unscaled minimum height of the hit area (centred on the switch, clamped to the bar) so the small switch stays easy to click.</summary>
    public const float MinHitHeight = 22f;

    /// <summary>Unscaled gap between the end of the title text and the label (or the track without label).</summary>
    public const float TitleGap = 12f;

    /// <summary>Unscaled title width below which the label is dropped (switch only) to leave room for the title.</summary>
    public const float MinTitleWidth = 48f;

    /// <summary>Unscaled extra margin of the hit area around label and track (capped at half <see cref="GapToClose"/> on the right).</summary>
    public const float HitSlop = 3f;

    /// <summary>The ellipsis appended to a truncated title.</summary>
    public const string Ellipsis = "…";

    /// <summary>
    /// Render pixels per unscaled form-switch pixel: the GUI scale, times <c>clamp((barHeight / scale − 2·VerticalPadding) / SwitchHeight,
    /// MinUnit, MaxUnit)</c>. Invalid scale → 1; invalid / non-positive bar height → the largest size (<see cref="MaxUnit"/>).
    /// </summary>
    public static float SwitchUnit(float barHeight, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        if (!float.IsFinite(barHeight) || barHeight <= 0f)
        {
            return s * MaxUnit;
        }
        float fit = (barHeight / s - 2f * VerticalPadding) / UixFormMetrics.SwitchHeight;
        return s * Math.Clamp(fit, MinUnit, MaxUnit);
    }

    /// <summary>
    /// Lays out label and switch in a bar of <paramref name="barWidth"/> x <paramref name="barHeight"/> render pixels.
    /// <paramref name="closeRect"/> is the close icon's hit rect relative to the bar (an empty rect means "no close icon":
    /// the track then ends <see cref="GapToClose"/> from the bar's right edge and is centred on the bar).
    /// <paramref name="labelWidth"/> / <paramref name="labelHeight"/> are the label texture size (0 → no label);
    /// <paramref name="titleLeft"/> is where the title text starts. Non-finite inputs are treated as 0 (scale as 1).
    /// </summary>
    public static UixTitleBarSwitchLayout Compute(float barWidth, float barHeight, UixRect closeRect, float labelWidth, float labelHeight,
        float titleLeft, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        barWidth = Finite(barWidth);
        barHeight = Math.Max(0f, Finite(barHeight));
        labelWidth = Math.Max(0f, Finite(labelWidth));
        labelHeight = Math.Max(0f, Finite(labelHeight));
        titleLeft = Finite(titleLeft);

        float unit = SwitchUnit(barHeight, s);
        float trackW = UixFormMetrics.SwitchWidth * unit;
        float trackH = UixFormMetrics.SwitchHeight * unit;

        bool hasClose = closeRect.Width > 0f && closeRect.Height > 0f && float.IsFinite(closeRect.X) && float.IsFinite(closeRect.Y);
        float cy = hasClose ? closeRect.CenterY : barHeight * 0.5f;
        if (barHeight >= trackH)
        {
            cy = Math.Clamp(cy, trackH * 0.5f, barHeight - trackH * 0.5f);
        }
        float trackRight = (hasClose ? closeRect.X : barWidth) - GapToClose * s;
        var track = new UixRect(trackRight - trackW, cy - trackH * 0.5f, trackW, trackH);

        var label = new UixRect(track.X - LabelGap * s - labelWidth, cy - labelHeight * 0.5f, labelWidth, labelHeight);
        bool showLabel = labelWidth > 0f && label.X - TitleGap * s - titleLeft >= MinTitleWidth * s;
        if (!showLabel)
        {
            label = new UixRect(track.X, cy - labelHeight * 0.5f, 0f, labelHeight);
        }
        float contentLeft = showLabel ? label.X : track.X;
        float titleMax = Math.Max(0f, contentLeft - TitleGap * s - titleLeft);

        float slop = HitSlop * s;
        float top = Math.Min(Math.Min(track.Y, showLabel ? label.Y : track.Y) - slop, cy - MinHitHeight * s * 0.5f);
        float bottom = Math.Max(Math.Max(track.Bottom, showLabel ? label.Bottom : track.Bottom) + slop, cy + MinHitHeight * s * 0.5f);
        if (barHeight > 0f)
        {
            top = Math.Max(0f, top);
            bottom = Math.Min(barHeight, bottom);
        }
        float left = contentLeft - slop;
        float right = track.Right + Math.Min(slop, GapToClose * s * 0.5f);
        var hit = new UixRect(left, top, Math.Max(0f, right - left), Math.Max(0f, bottom - top));

        return new UixTitleBarSwitchLayout(track, label, hit, showLabel, unit, titleMax);
    }

    /// <summary>
    /// How much of a vanilla title bar the inline label + switch occupy at its right end (render px): from the bar's right edge to the
    /// left edge of the label, or of the track when the label is hidden (<see cref="Compute"/> with vanilla's close icon,
    /// <see cref="UixWorldMapFrameLayout.CloseIconRect"/>); the close icon is included, no gap is added on the left. The answer of the
    /// <c>betteruix:title-bar-reserve</c> query. <paramref name="barWidth"/> not positive / not finite: the width is unknown and the
    /// label is assumed to show (the widest layout). Other inputs as in <see cref="Compute"/>. Never negative.
    /// </summary>
    public static float RightReserve(float barWidth, float barHeight, float labelWidth, float labelHeight, float titleLeft, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float width = Finite(barWidth);
        if (!(width > 0f))
        {
            // Unknown bar: wide enough that the label always fits next to the title.
            width = UnknownBarWidth * s;
            titleLeft = 0f;
        }
        UixTitleBarSwitchLayout layout = Compute(width, barHeight, UixWorldMapFrameLayout.CloseIconRect(width, s), labelWidth, labelHeight,
            titleLeft, s);
        float left = layout.ShowLabel ? layout.Label.X : layout.Track.X;
        return Math.Max(0f, width - left);
    }

    /// <summary>The unscaled bar width <see cref="RightReserve"/> assumes when the caller passes none.</summary>
    private const float UnknownBarWidth = 100_000f;

    /// <summary>
    /// The area (relative to the bar, render px) where hovering the title shows the full-title tooltip: the drawn title's
    /// width from <paramref name="titleLeft"/>, the full bar height. Non-finite / negative inputs count as 0.
    /// </summary>
    public static UixRect TitleHoverRect(float titleLeft, float titleWidth, float barHeight)
        => new(Math.Max(0f, Finite(titleLeft)), 0f, Math.Max(0f, Finite(titleWidth)), Math.Max(0f, Finite(barHeight)));

    /// <summary>
    /// The full-title tooltip text: <paramref name="fullTitle"/> when the drawn <paramref name="shownTitle"/> differs from
    /// it (ellipsized), else null (no tooltip for a title that fits, or an empty title).
    /// </summary>
    public static string? TitleTooltip(string? fullTitle, string? shownTitle)
        => string.IsNullOrWhiteSpace(fullTitle) || string.Equals(fullTitle, shownTitle, StringComparison.Ordinal) ? null : fullTitle;

    /// <summary>Whether the point (relative to the bar, render px) is in the layout's hit area (right / bottom edges exclusive; NaN → false).</summary>
    public static bool HitTest(in UixTitleBarSwitchLayout layout, float x, float y)
    {
        UixRect r = layout.Hit;
        return x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom;
    }

    /// <summary>
    /// The title shortened to fit <paramref name="maxWidth"/>: unchanged when <paramref name="measure"/> says it fits,
    /// else the longest prefix (trailing white space trimmed, surrogate pairs kept whole) plus <paramref name="ellipsis"/>
    /// that fits, just the ellipsis when no character fits, or "" when not even the ellipsis fits or
    /// <paramref name="maxWidth"/> is not positive. A NaN measurement counts as "does not fit". Null text → "".
    /// </summary>
    public static string Ellipsize(string? text, float maxWidth, Func<string, double> measure, string ellipsis = Ellipsis)
    {
        ArgumentNullException.ThrowIfNull(measure);
        ellipsis ??= "";
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }
        if (Fits(measure(text), maxWidth))
        {
            return text;
        }
        if (!(maxWidth > 0f) || !Fits(measure(ellipsis), maxWidth))
        {
            return "";
        }
        // Longest prefix length n (0..len-1) whose truncation fits; fits(0) is known true (the bare ellipsis).
        int lo = 0;
        int hi = text.Length - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (Fits(measure(Truncate(text, mid, ellipsis)), maxWidth))
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return Truncate(text, lo, ellipsis);
    }

    /// <summary>
    /// Where a title bar's status text (a single muted line, e.g. the EvenBetterHandbook skin's build status) may go, relative to the bar
    /// (render px): from <see cref="TitleGap"/> right of the drawn title (<paramref name="titleWidth"/> wide from <paramref name="titleLeft"/>;
    /// no gap when no title is drawn) to the end of the title's room (<paramref name="titleLeft"/> + <paramref name="titleMaxWidth"/>, which
    /// already keeps <see cref="TitleGap"/> clear of the Movable label / switch or the close icon), the full bar height. The title wins:
    /// a title using all its room leaves a zero-width slot (no status). Width never negative; non-finite / negative inputs count as 0
    /// (scale as 1).
    /// </summary>
    public static UixRect StatusSlot(float titleLeft, float titleWidth, float titleMaxWidth, float barHeight, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float left0 = Math.Max(0f, Finite(titleLeft));
        float shown = Math.Max(0f, Finite(titleWidth));
        float right = left0 + Math.Max(0f, Finite(titleMaxWidth));
        float left = Math.Min(shown > 0f ? left0 + shown + TitleGap * s : left0, right);
        return new UixRect(left, 0f, right - left, Math.Max(0f, Finite(barHeight)));
    }

    /// <summary>
    /// The left edge of right-aligned status text <paramref name="textWidth"/> wide in <paramref name="slot"/> (<see cref="StatusSlot"/>):
    /// <c>slot.Right - textWidth</c>, never left of the slot (the text is ellipsized to the slot width first). Non-finite or negative
    /// widths count as 0.
    /// </summary>
    public static float StatusX(UixRect slot, float textWidth)
        => slot.Right - Math.Clamp(Finite(textWidth), 0f, Math.Max(0f, Finite(slot.Width)));

    private static string Truncate(string text, int length, string ellipsis)
    {
        if (length > 0 && length < text.Length && char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }
        return text.Substring(0, length).TrimEnd() + ellipsis;
    }

    private static bool Fits(double width, float maxWidth) => width <= maxWidth;

    private static float Finite(float value) => float.IsFinite(value) ? value : 0f;
}
