using System;
using System.Collections.Generic;
using System.Text;

namespace BetterUIX.Controls.Core;

/// <summary>
/// GL- and Cairo-free text layout maths used by <see cref="UixTextTexture"/>. All values are in render
/// pixels unless a parameter says otherwise.
/// </summary>
public static class UixTextLayout
{
    /// <summary>Extra pixels added to the widest line so antialiased glyph edges are never clipped.</summary>
    public const int WidthSlackPx = 2;

    /// <summary>
    /// Converts a CSS-style line height (a multiple of the font SIZE, e.g. 1.35) into the multiplier
    /// Cairo/vanilla apply to the font's EXTENTS height (ascent + descent, typically 1.2-1.5x the size).
    /// Using the token directly as <c>CairoFont.LineHeightMultiplier</c> double-counts the font's own
    /// leading. Returns 1 (natural spacing) when the inputs are not usable.
    /// </summary>
    public static double LineHeightMultiplier(double cssLineHeight, double fontSizePx, double fontExtentsHeightPx)
    {
        if (cssLineHeight <= 0 || fontSizePx <= 0 || fontExtentsHeightPx <= 0
            || double.IsNaN(cssLineHeight) || double.IsNaN(fontSizePx) || double.IsNaN(fontExtentsHeightPx))
        {
            return 1.0;
        }
        return cssLineHeight * fontSizePx / fontExtentsHeightPx;
    }

    /// <summary>Distance between consecutive baselines: the extents height times the multiplier.</summary>
    public static double LineAdvance(double fontExtentsHeightPx, double lineHeightMultiplier)
        => Math.Max(0, fontExtentsHeightPx) * Math.Max(0, lineHeightMultiplier);

    /// <summary>
    /// Vertical offset of every line's ascent box inside its line slot: half the extra leading when the
    /// advance is larger than the font's extents (CSS half-leading), otherwise 0 so glyphs never clip at
    /// the top of the texture.
    /// </summary>
    public static double LineTopOffset(double lineAdvancePx, double fontExtentsHeightPx)
        => lineAdvancePx > fontExtentsHeightPx ? (lineAdvancePx - fontExtentsHeightPx) / 2.0 : 0.0;

    /// <summary>
    /// Texture height for <paramref name="lineCount"/> lines. With a tight advance (smaller than the font
    /// extents) the last line still needs its full ascent + descent, so it is not cut off.
    /// </summary>
    public static int TextureHeight(int lineCount, double lineAdvancePx, double fontExtentsHeightPx)
    {
        if (lineCount <= 0)
        {
            return 0;
        }
        double advance = Math.Max(0, lineAdvancePx);
        double extents = Math.Max(0, fontExtentsHeightPx);
        double height = advance >= extents
            ? lineCount * advance
            : (lineCount - 1) * advance + extents;
        return Math.Max(1, (int)Math.Ceiling(height));
    }

    /// <summary>
    /// <paramref name="text"/> with a line break instead of the space before every word that alone is at least <paramref name="maxWidthPx"/>
    /// wide. Vanilla's word wrap cuts such a word (Thai and Chinese put no spaces between words) only at the start of a line; after another
    /// word it moves it to the next line whole, wider than the box. The same instance when there is none.
    /// </summary>
    public static string BreakBeforeWideWords(string text, double maxWidthPx, Func<string, double> measure)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measure);
        StringBuilder? result = null;
        for (int space = text.IndexOf(' '); space >= 0; space = text.IndexOf(' ', space + 1))
        {
            int start = space + 1;
            int length = text.AsSpan(start).IndexOfAny(' ', '\n', '\r');
            string word = length < 0 ? text[start..] : text.Substring(start, length);
            if (word.Length > 1 && space > 0 && text[space - 1] is not ('\n' or '\r') && measure(word) >= maxWidthPx)
            {
                result ??= new StringBuilder(text);
                result[space] = '\n';
            }
        }
        return result?.ToString() ?? text;
    }

    /// <summary>
    /// Texture width: the widest line (ink width) rounded up plus <see cref="WidthSlackPx"/>. Unlike
    /// vanilla's <c>GenTextTexture(text, font, maxWidth)</c> the lines are NOT re-broken at this width,
    /// so the slack cannot cause (or prevent) a wrap. 0 when there are no lines.
    /// </summary>
    public static int TextureWidth(IEnumerable<double> lineWidthsPx)
    {
        ArgumentNullException.ThrowIfNull(lineWidthsPx);
        double max = 0;
        bool any = false;
        foreach (double w in lineWidthsPx)
        {
            any = true;
            if (w > max)
            {
                max = w;
            }
        }
        return any ? (int)Math.Ceiling(max) + WidthSlackPx : 0;
    }

    /// <summary>
    /// Wrap width in render pixels for text inside a box of <paramref name="boxWidthPx"/> render pixels
    /// with <paramref name="paddingUnscaled"/> unscaled padding on each side. At least 1.
    /// </summary>
    public static int WrapWidthPx(double boxWidthPx, double paddingUnscaled, double guiScale)
        => Math.Max(1, (int)Math.Floor(boxWidthPx - 2.0 * paddingUnscaled * guiScale));
}
