using System;
using System.Collections.Generic;
using System.Text;

namespace BetterUIX.Controls.Core;

/// <summary>One piece of a laid-out line, in logical order: a text, or an object (icon, item, key cap) when <paramref name="Text"/> is null.</summary>
/// <param name="Text">The piece's text in logical order; null for an object.</param>
/// <param name="X">Where the left-to-right layout put its left edge.</param>
/// <param name="Width">Its width.</param>
public readonly record struct UixLinePiece(string? Text, double X, double Width);

/// <summary>A stretch of a <see cref="UixLinePiece"/> at its place in the drawn line.</summary>
/// <param name="Piece">The index of the piece.</param>
/// <param name="Text">What to draw from left to right (<see cref="UixArabicText"/>); empty for an object.</param>
/// <param name="X">Its left edge.</param>
/// <param name="Width">Its width.</param>
public readonly record struct UixPlacedRun(int Piece, string Text, double X, double Width);

/// <summary>
/// Pure, engine-free: the visual order of a line made of several pieces (rich text: links, bold words, icons), and where wrapped lines end
/// their paragraph.
/// </summary>
public static class UixTextLineOrder
{
    private const char ObjectCharacter = '\uFFFC';

    /// <summary>
    /// Puts the pieces of one line into visual order as if they were one text (letters join across pieces, a Latin phrase that spans two
    /// pieces keeps its order), starting at the first piece's left edge. A piece whose text is not in one stretch any more gives several
    /// runs; every piece gives at least one. Gaps between pieces (spaces the layout turned into padding) keep their width; white space at
    /// the end of the line is dropped (it would push a right-to-left line to the right).
    /// </summary>
    /// <param name="pieces">The line in logical order.</param>
    /// <param name="rtl">The paragraph direction.</param>
    /// <param name="measure">The width of a stretch: piece index and text as drawn.</param>
    /// <param name="hasGlyph">See <see cref="UixArabicText.ToVisual"/>.</param>
    public static List<UixPlacedRun> Arrange(IReadOnlyList<UixLinePiece> pieces, bool rtl, Func<int, string, double> measure,
        Func<char, bool>? hasGlyph = null)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentNullException.ThrowIfNull(measure);
        var placed = new List<UixPlacedRun>(pieces.Count);
        if (pieces.Count == 0)
        {
            return placed;
        }
        var owner = new List<int>();
        var gaps = new List<double>();
        UixVisualLine line = UixArabicText.Map(Join(pieces, owner, gaps), rtl, hasGlyph);

        List<(int Owner, string Text)> runs = RunsOf(line, owner);
        var runCount = new int[pieces.Count];
        foreach ((int o, _) in runs)
        {
            if (o >= 0)
            {
                runCount[o]++;
            }
        }
        double x = pieces[0].X;
        foreach ((int o, string shown) in runs)
        {
            if (o < 0)
            {
                x += gaps[~o];
                continue;
            }
            UixLinePiece piece = pieces[o];
            if (piece.Text is null)
            {
                placed.Add(new UixPlacedRun(o, "", x, piece.Width));
                x += piece.Width;
                continue;
            }
            // Spaces at the ends of a stretch become a gap: widths are ink widths, so the drawn text has to start with a visible glyph.
            string ink = shown.Trim(' ');
            int before = ink.Length == 0 ? shown.Length : shown.Length - shown.TrimStart(' ').Length;
            int after = shown.Length - before - ink.Length;
            double space = before + after > 0 ? Math.Max(0, measure(o, "a b") - measure(o, "ab")) : 0;
            x += before * space;
            double width = ink.Length == 0 ? 0 : runCount[o] == 1 && before + after == 0 ? piece.Width : measure(o, ink);
            placed.Add(new UixPlacedRun(o, ink, x, width));
            x += width + after * space;
        }
        for (int i = 0; i < pieces.Count; i++)
        {
            if (runCount[i] == 0)
            {
                // Empty, or drawn as part of a ligature that starts in the piece before.
                placed.Add(new UixPlacedRun(i, "", pieces[0].X, 0));
            }
        }
        return placed;
    }

    /// <summary>
    /// For lines <c>TextDrawUtil.Lineize</c> made from <paramref name="text"/>: whether each one ends at a line break of the text (true) or
    /// was wrapped (false). False for the last line when the text ends with it: more can follow in the same line.
    /// </summary>
    public static bool[] EndsWithBreak(string text, IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(lines);
        var ends = new bool[lines.Count];
        int at = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            // Only visible characters are matched: a tab becomes two spaces and a space at a wrap can be missing. A character that is not in
            // the text's order (vanilla can drop one of a word it cuts) is looked for up to the next break, never past it.
            foreach (char c in lines[i])
            {
                if (char.IsWhiteSpace(c))
                {
                    continue;
                }
                while (at < text.Length && !IsBreak(text[at]) && text[at] != c)
                {
                    at++;
                }
                if (at == text.Length || IsBreak(text[at]))
                {
                    break;
                }
                at++;
            }
            while (at < text.Length && !IsBreak(text[at]) && char.IsWhiteSpace(text[at]))
            {
                at++;
            }
            if (at < text.Length && IsBreak(text[at]))
            {
                ends[i] = true;
                at += text[at] == '\r' && at + 1 < text.Length && text[at + 1] == '\n' ? 2 : 1;
            }
        }
        return ends;
    }

    private static bool IsBreak(char c) => c is '\r' or '\n';

    /// <summary>The line as one text. <paramref name="owner"/>: the piece of every character, or ~index into <paramref name="gaps"/>.</summary>
    private static string Join(IReadOnlyList<UixLinePiece> pieces, List<int> owner, List<double> gaps)
    {
        var text = new StringBuilder();
        double pen = pieces[0].X;
        for (int i = 0; i < pieces.Count; i++)
        {
            UixLinePiece piece = pieces[i];
            double gap = piece.X - pen;
            if (gap > 0.5)
            {
                text.Append(' ');
                owner.Add(~gaps.Count);
                gaps.Add(gap);
            }
            pen = piece.X + piece.Width;
            string shown = piece.Text ?? ObjectCharacter.ToString();
            text.Append(shown);
            for (int c = 0; c < shown.Length; c++)
            {
                owner.Add(i);
            }
        }
        while (text.Length > 0 && char.IsWhiteSpace(text[^1]))
        {
            text.Length--;
        }
        return text.ToString();
    }

    /// <summary>The drawn line cut where the piece changes.</summary>
    private static List<(int Owner, string Text)> RunsOf(UixVisualLine line, List<int> owner)
    {
        var runs = new List<(int Owner, string Text)>();
        int from = 0;
        for (int v = 1; v <= line.Cells.Count; v++)
        {
            int current = owner[line.Cells[from].LogicalStart];
            if (v < line.Cells.Count && owner[line.Cells[v].LogicalStart] == current)
            {
                continue;
            }
            int start = line.Cells[from].VisualStart;
            int end = v == line.Cells.Count ? line.Text.Length : line.Cells[v].VisualStart;
            runs.Add((current, line.Text.Substring(start, end - start)));
            from = v;
        }
        return runs;
    }
}
