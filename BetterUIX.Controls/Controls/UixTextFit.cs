using System;
using System.Collections.Generic;
using System.Globalization;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A single-line text fitted to a width (<see cref="UixTextFit"/>): what to draw, the font size to draw it at (unscaled; the
/// requested size unless a display label shrank), whether anything was cut, and the full text for a tooltip (null when nothing was
/// cut or the full text is blank).
/// </summary>
public readonly record struct UixFittedText(string Text, float FontSize, bool Truncated, string? Tooltip);

/// <summary>
/// The one text-fit policy (STYLE-GUIDE §6, App. A D6, TY-06), pure with the measurement injected: body text wraps (the caller's
/// wrap width); single-line labels ellipsize with <see cref="Ellipsis"/> (U+2026) and show the full text in a tooltip
/// (<see cref="Label"/>); display labels (ornate buttons, titles, menu headings) MAY first shrink by at most <see cref="MaxShrink"/>
/// and never below their role's floor, then ellipsize (<see cref="DisplayLabel"/>). Nothing is truncated or dropped silently.
/// </summary>
public static class UixTextFit
{
    /// <summary>The ellipsis appended to a cut label (U+2026, never ASCII "...").</summary>
    public const string Ellipsis = "…";

    /// <summary>The most a display label may shrink to fit (15 %, App. A D6).</summary>
    public const float MaxShrink = 0.15f;

    /// <summary>
    /// <paramref name="text"/> when it fits <paramref name="maxWidth"/>, else the longest prefix of whole text elements (grapheme
    /// clusters: a surrogate pair or a base + combining marks is never split; trailing white space trimmed) followed by
    /// <paramref name="ellipsis"/> that fits; just the ellipsis when no element fits; "" when not even the ellipsis fits (or the width
    /// is NaN). <paramref name="measure"/> returns a string's width in the same unit.
    /// </summary>
    public static string Truncate(string? text, float maxWidth, Func<string, float> measure, string ellipsis = Ellipsis)
    {
        ArgumentNullException.ThrowIfNull(measure);
        text ??= "";
        ellipsis ??= "";
        if (text.Length == 0 || measure(text) <= maxWidth)
        {
            return text;
        }
        if (!(measure(ellipsis) <= maxWidth))
        {
            return "";
        }
        // Start index of every text element; a prefix of k elements is text[..starts[k]] (k = 0 .. count - 1).
        var starts = new List<int>(text.Length);
        TextElementEnumerator elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            starts.Add(elements.ElementIndex);
        }
        int lo = 0;
        int hi = starts.Count - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (measure(text[..starts[mid]].TrimEnd() + ellipsis) <= maxWidth)
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return text[..starts[lo]].TrimEnd() + ellipsis;
    }

    /// <summary>The tooltip for a label shown as <paramref name="shown"/>: the full text when it was cut and is not blank, else null.</summary>
    public static string? TooltipFor(string? full, string? shown)
        => string.IsNullOrWhiteSpace(full) || string.Equals(full, shown, StringComparison.Ordinal) ? null : full;

    /// <summary>
    /// A single-line label in <paramref name="maxWidth"/> at <paramref name="fontSize"/>: unchanged when it fits, else truncated with
    /// the ellipsis on text-element boundaries (<see cref="Truncate"/>) and flagged for a tooltip; "" (still flagged, the full text in
    /// the tooltip unless blank) when not even the ellipsis fits. A non-finite or negative width counts as 0.
    /// </summary>
    public static UixFittedText Label(string? text, float maxWidth, float fontSize, Func<string, float> measure)
    {
        ArgumentNullException.ThrowIfNull(measure);
        string full = text ?? "";
        string shown = Truncate(full, Sane(maxWidth), measure);
        bool cut = !string.Equals(shown, full, StringComparison.Ordinal);
        return new UixFittedText(shown, fontSize, cut, cut ? TooltipFor(full, shown) : null);
    }

    /// <summary>
    /// The smallest size a display label of <paramref name="fontSize"/> may shrink to: <c>fontSize * (1 - MaxShrink)</c>, but never
    /// below <paramref name="floorSize"/> (the role's floor, e.g. 15 for essential text) and never above the font size itself.
    /// </summary>
    public static float MinDisplaySize(float fontSize, float floorSize)
    {
        float size = Sane(fontSize);
        return Math.Min(size, Math.Max(size * (1f - MaxShrink), Sane(floorSize)));
    }

    /// <summary>
    /// A display label in <paramref name="maxWidth"/>: unchanged when it fits at <paramref name="fontSize"/>; else shrunk in proportion
    /// to the overflow down to <see cref="MinDisplaySize"/> (retried at that floor when the proportional size still overflows), and
    /// when it does not fit even at the floor, truncated with the ellipsis at the floor size (flagged for a tooltip). <paramref name="measure"/> returns a string's width at a font size (same unit as the width).
    /// </summary>
    public static UixFittedText DisplayLabel(string? text, float maxWidth, float fontSize, float floorSize, Func<string, float, float> measure)
    {
        ArgumentNullException.ThrowIfNull(measure);
        string full = text ?? "";
        float max = Sane(maxWidth);
        float width = full.Length == 0 ? 0f : measure(full, fontSize);
        if (full.Length == 0 || width <= max)
        {
            return new UixFittedText(full, fontSize, false, null);
        }
        float min = MinDisplaySize(fontSize, floorSize);
        float size = float.IsFinite(width) && width > 0f ? Math.Clamp(fontSize * max / width, min, fontSize) : min;
        if (measure(full, size) <= max)
        {
            return new UixFittedText(full, size, false, null);
        }
        // Real glyph metrics do not scale exactly linearly: retry at the floor before cutting.
        if (size > min && measure(full, min) <= max)
        {
            return new UixFittedText(full, min, false, null);
        }
        return Label(full, max, min, s => measure(s, min));
    }

    private static float Sane(float value) => float.IsFinite(value) && value > 0f ? value : 0f;
}
