using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Pure, engine-free Arabic text for a drawing API that shows one glyph per character from left to right (Cairo's toy text API): joins the
/// letters by replacing them with their Unicode presentation forms (initial, medial, final, isolated, lam-alef ligatures) and puts ONE line
/// into visual order (<see cref="UixBidi"/>). Also Persian, Urdu and other letters that have presentation forms.
/// <para>
/// Only for what is drawn or measured: never store, send, compare or line-break the result. Give it whole lines; a line cut into pieces
/// gets each piece ordered alone (<see cref="UixVisualLine"/> maps the pieces of a line).
/// </para>
/// </summary>
public static class UixArabicText
{
    private const char Tatweel = '\u0640';
    private const char Lam = '\u0644';
    private const char Shadda = '\u0651';
    private const char ZeroWidthNonJoiner = '\u200C';
    private const char ZeroWidthJoiner = '\u200D';

    /// <summary>
    /// Letters with presentation forms: letter, first form, number of forms. Form order in Unicode: isolated, final, initial, medial (two forms:
    /// isolated, final).
    /// </summary>
    private static readonly (char Letter, char First, int Count)[] Letters =
    {
        ('\u0621', '\uFE80', 1), ('\u0622', '\uFE81', 2), ('\u0623', '\uFE83', 2), ('\u0624', '\uFE85', 2), ('\u0625', '\uFE87', 2),
        ('\u0626', '\uFE89', 4), ('\u0627', '\uFE8D', 2), ('\u0628', '\uFE8F', 4), ('\u0629', '\uFE93', 2), ('\u062A', '\uFE95', 4),
        ('\u062B', '\uFE99', 4), ('\u062C', '\uFE9D', 4), ('\u062D', '\uFEA1', 4), ('\u062E', '\uFEA5', 4), ('\u062F', '\uFEA9', 2),
        ('\u0630', '\uFEAB', 2), ('\u0631', '\uFEAD', 2), ('\u0632', '\uFEAF', 2), ('\u0633', '\uFEB1', 4), ('\u0634', '\uFEB5', 4),
        ('\u0635', '\uFEB9', 4), ('\u0636', '\uFEBD', 4), ('\u0637', '\uFEC1', 4), ('\u0638', '\uFEC5', 4), ('\u0639', '\uFEC9', 4),
        ('\u063A', '\uFECD', 4), ('\u0641', '\uFED1', 4), ('\u0642', '\uFED5', 4), ('\u0643', '\uFED9', 4), ('\u0644', '\uFEDD', 4),
        ('\u0645', '\uFEE1', 4), ('\u0646', '\uFEE5', 4), ('\u0647', '\uFEE9', 4), ('\u0648', '\uFEED', 2), ('\u0649', '\uFEEF', 2),
        ('\u064A', '\uFEF1', 4),
        // Persian, Urdu, Sindhi, Kurdish, Uyghur.
        ('\u0671', '\uFB50', 2), ('\u067B', '\uFB52', 4), ('\u067E', '\uFB56', 4), ('\u0680', '\uFB5A', 4), ('\u067A', '\uFB5E', 4),
        ('\u067F', '\uFB62', 4), ('\u0679', '\uFB66', 4), ('\u06A4', '\uFB6A', 4), ('\u06A6', '\uFB6E', 4), ('\u0684', '\uFB72', 4),
        ('\u0683', '\uFB76', 4), ('\u0686', '\uFB7A', 4), ('\u0687', '\uFB7E', 4), ('\u068D', '\uFB82', 2), ('\u068C', '\uFB84', 2),
        ('\u068E', '\uFB86', 2), ('\u0688', '\uFB88', 2), ('\u0698', '\uFB8A', 2), ('\u0691', '\uFB8C', 2), ('\u06A9', '\uFB8E', 4),
        ('\u06AF', '\uFB92', 4), ('\u06B3', '\uFB96', 4), ('\u06B1', '\uFB9A', 4), ('\u06BA', '\uFB9E', 2), ('\u06BB', '\uFBA0', 4),
        ('\u06C0', '\uFBA4', 2), ('\u06C1', '\uFBA6', 4), ('\u06BE', '\uFBAA', 4), ('\u06D2', '\uFBAE', 2), ('\u06D3', '\uFBB0', 2),
        ('\u06AD', '\uFBD3', 4), ('\u06C7', '\uFBD7', 2), ('\u06C6', '\uFBD9', 2), ('\u06C8', '\uFBDB', 2), ('\u06CB', '\uFBDE', 2),
        ('\u06C5', '\uFBE0', 2), ('\u06C9', '\uFBE2', 2), ('\u06D0', '\uFBE4', 4), ('\u06CC', '\uFBFC', 4),
    };

    /// <summary>Alef variants after lam and the isolated form of their ligature (the final form is the next character).</summary>
    private static readonly (char Alef, char Isolated)[] LamAlef =
    {
        ('\u0622', '\uFEF5'), ('\u0623', '\uFEF7'), ('\u0625', '\uFEF9'), ('\u0627', '\uFEFB'),
    };

    /// <summary>A mark next to a shadda and the one glyph for both (drawn separately they would lie on top of each other).</summary>
    private static readonly (char Mark, char Both)[] ShaddaMarks =
    {
        ('\u064C', '\uFC5E'), ('\u064D', '\uFC5F'), ('\u064E', '\uFC60'), ('\u064F', '\uFC61'), ('\u0650', '\uFC62'), ('\u0670', '\uFC63'),
    };

    private static readonly Dictionary<char, (char First, int Count)> FormsOf = BuildForms();

    /// <summary>Every presentation form this class can put into a string.</summary>
    public static IReadOnlyList<char> PresentationForms { get; } = BuildPresentationForms();

    /// <summary>
    /// Whether <paramref name="text"/> has a character of the Arabic script (U+0600 to U+08FF, which also holds the few other right-to-left
    /// scripts between its blocks). Vectorised, no allocation: the only cost for text in other languages.
    /// </summary>
    public static bool Contains(string? text) => text is not null && text.AsSpan().IndexOfAnyInRange('\u0600', '\u08FF') >= 0;

    /// <summary>
    /// Whether <paramref name="text"/> already has joined presentation forms: someone shaped (and normally ordered) it, so it is drawn as
    /// it is. The Quran ligatures and ornate brackets (U+FD3E, U+FD3F, U+FDF0 to U+FDFF) are ordinary text and do not count.
    /// </summary>
    public static bool IsShaped(string? text)
    {
        if (text is null || text.AsSpan().IndexOfAnyInRange('\uFB50', '\uFEFC') < 0)
        {
            return false;
        }
        foreach (char c in text)
        {
            if (c is (>= '\uFB50' and <= '\uFD3D') or (>= '\uFE70' and <= '\uFEFC'))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// <paramref name="text"/> as it has to be drawn from left to right. The same instance when it has no Arabic or is already shaped.
    /// White space at both ends stays on its side (it is a gap to a neighbour in a layout that is not mirrored), so does a leading
    /// <c>": "</c> (the vanilla key hints draw <c>": action"</c> to the right of the key). Line breaks separate lines that are ordered on
    /// their own. Never throws for any input.
    /// </summary>
    /// <param name="text">One line (or several) in logical order.</param>
    /// <param name="rtl">The paragraph direction; null: from the first strong character of each line.</param>
    /// <param name="hasGlyph">
    /// Whether the font has a presentation form; null: it has all. A letter whose forms are not all there is drawn as the base letter and
    /// does not join, so its neighbours do not reach out to it.
    /// </param>
    public static string ToVisual(string text, bool? rtl = null, Func<char, bool>? hasGlyph = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!Contains(text) || IsShaped(text))
        {
            return text;
        }
        var result = new StringBuilder(text.Length);
        int start = 0;
        while (start < text.Length)
        {
            int length = text.AsSpan(start).IndexOfAny('\n', '\r');
            int end = length < 0 ? text.Length : start + length;
            AppendLine(result, text, start, end, rtl, hasGlyph);
            if (end < text.Length)
            {
                result.Append(text[end]);
            }
            start = end + 1;
        }
        return result.ToString();
    }

    /// <summary>
    /// The line in visual order with where every character came from. Unlike <see cref="ToVisual"/> it orders the line whatever it contains
    /// (a Latin line of a right-to-left paragraph moves its full stop) and treats white space like UAX #9 does.
    /// </summary>
    /// <param name="line">One line in logical order, without line breaks.</param>
    /// <param name="rtl">The paragraph direction.</param>
    /// <param name="hasGlyph">See <see cref="ToVisual"/>.</param>
    public static UixVisualLine Map(string line, bool rtl, Func<char, bool>? hasGlyph = null)
    {
        ArgumentNullException.ThrowIfNull(line);
        byte[] levels = UixBidi.Levels(line, rtl);
        List<Cluster> clusters = Shape(line, hasGlyph);
        var clusterLevels = new byte[clusters.Count];
        for (int i = 0; i < clusters.Count; i++)
        {
            clusterLevels[i] = levels[clusters[i].Start];
        }
        int[] order = UixBidi.VisualOrder(clusterLevels);
        var text = new StringBuilder(line.Length);
        var cells = new UixVisualCell[clusters.Count];
        for (int v = 0; v < order.Length; v++)
        {
            Cluster cluster = clusters[order[v]];
            bool rightToLeft = (clusterLevels[order[v]] & 1) == 1;
            int start = text.Length;
            if (cluster.Low != '\0')
            {
                text.Append(cluster.Shown).Append(cluster.Low);
            }
            else
            {
                text.Append(rightToLeft ? UixBidi.Mirror(cluster.Shown) : cluster.Shown);
            }
            cells[v] = new UixVisualCell(start, text.Length - start, cluster.Start, cluster.Length, rightToLeft);
        }
        return new UixVisualLine(line, text.ToString(), rtl, cells);
    }

    private static void AppendLine(StringBuilder result, string text, int start, int end, bool? rtl, Func<char, bool>? hasGlyph)
    {
        int first = start;
        if (end - first > 2 && text[first] == ':' && text[first + 1] == ' ')
        {
            first += 2;
        }
        while (first < end && char.IsWhiteSpace(text[first]))
        {
            first++;
        }
        int last = end;
        while (last > first && char.IsWhiteSpace(text[last - 1]))
        {
            last--;
        }
        result.Append(text, start, first - start);
        if (last > first)
        {
            string line = text.Substring(first, last - first);
            // Without Arabic (one line of several): as it is, like a string without Arabic.
            result.Append(Contains(line) ? Map(line, rtl ?? UixBidi.FirstStrongIsRtl(line), hasGlyph).Text : line);
        }
        result.Append(text, last, end - last);
    }

    /// <summary>One drawn character (or surrogate pair) and the characters of the line it stands for, in logical order.</summary>
    private readonly record struct Cluster(char Shown, char Low, int Start, int Length);

    private static List<Cluster> Shape(string line, Func<char, bool>? hasGlyph)
    {
        var clusters = new List<Cluster>(line.Length);
        bool joinsBefore = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (char.IsHighSurrogate(c) && i + 1 < line.Length && char.IsLowSurrogate(line[i + 1]))
            {
                clusters.Add(new Cluster(c, line[i + 1], i, 2));
                joinsBefore = false;
                i++;
                continue;
            }
            if (IsInvisible(c))
            {
                // ZWNJ ends a join, ZWJ makes one; the other format characters are transparent. None is drawn.
                joinsBefore = c == ZeroWidthJoiner || (c != ZeroWidthNonJoiner && joinsBefore);
                continue;
            }
            if (IsTransparent(c))
            {
                i += AddMark(clusters, line, i, hasGlyph) - 1;
                continue;
            }
            if (c == Tatweel)
            {
                clusters.Add(new Cluster(c, '\0', i, 1));
                joinsBefore = true;
                continue;
            }
            if (!TryForms(c, hasGlyph, out char forms, out int count))
            {
                clusters.Add(new Cluster(c, '\0', i, 1));
                joinsBefore = false;
                continue;
            }
            if (c == Lam && AlefAfter(line, i, hasGlyph, out int alef, out char ligature))
            {
                clusters.Add(new Cluster(joinsBefore ? (char)(ligature + 1) : ligature, '\0', i, alef - i + 1));
                // Marks between the two stay, drawn on the ligature; the alef is part of it.
                int mark = i + 1;
                while (mark < alef)
                {
                    mark += IsInvisible(line[mark]) ? 1 : AddMark(clusters, line, mark, hasGlyph);
                }
                joinsBefore = false;
                i = alef;
                continue;
            }
            bool joinsAfter = count == 4 && JoinsToNext(line, i, hasGlyph);
            bool final = joinsBefore && count >= 2;
            int form = joinsAfter ? (final ? 3 : 2) : final ? 1 : 0;
            clusters.Add(new Cluster((char)(forms + form), '\0', i, 1));
            joinsBefore = count == 4;
        }
        return clusters;
    }

    /// <summary>Adds the mark at <paramref name="i"/>, with the next one where one glyph shows both; how many characters it took.</summary>
    private static int AddMark(List<Cluster> clusters, string line, int i, Func<char, bool>? hasGlyph)
    {
        char both = i + 1 < line.Length ? ShaddaWith(line[i], line[i + 1]) : '\0';
        bool together = both != '\0' && Has(both, hasGlyph);
        clusters.Add(together ? new Cluster(both, '\0', i, 2) : new Cluster(line[i], '\0', i, 1));
        return together ? 2 : 1;
    }

    /// <summary>Whether what follows the letter at <paramref name="i"/> joins to its right side.</summary>
    private static bool JoinsToNext(string line, int i, Func<char, bool>? hasGlyph)
    {
        for (int n = i + 1; n < line.Length; n++)
        {
            char c = line[n];
            if (c == ZeroWidthNonJoiner)
            {
                return false;
            }
            if (c is Tatweel or ZeroWidthJoiner)
            {
                return true;
            }
            if (IsInvisible(c) || IsTransparent(c))
            {
                continue;
            }
            return TryForms(c, hasGlyph, out _, out int count) && count >= 2;
        }
        return false;
    }

    private static bool AlefAfter(string line, int lam, Func<char, bool>? hasGlyph, out int alef, out char ligature)
    {
        ligature = '\0';
        alef = lam + 1;
        while (alef < line.Length && line[alef] != ZeroWidthNonJoiner && line[alef] != ZeroWidthJoiner
            && (IsTransparent(line[alef]) || IsInvisible(line[alef])))
        {
            alef++;
        }
        if (alef == line.Length)
        {
            return false;
        }
        foreach ((char letter, char isolated) in LamAlef)
        {
            if (line[alef] == letter)
            {
                ligature = isolated;
                return Has(isolated, hasGlyph) && Has((char)(isolated + 1), hasGlyph);
            }
        }
        return false;
    }

    private static char ShaddaWith(char first, char second)
    {
        char mark = first == Shadda ? second : second == Shadda ? first : '\0';
        if (mark != '\0')
        {
            foreach ((char other, char both) in ShaddaMarks)
            {
                if (other == mark)
                {
                    return both;
                }
            }
        }
        return '\0';
    }

    /// <summary>The forms of a letter the font has completely; false: not a joining letter, or one the font cannot join.</summary>
    private static bool TryForms(char letter, Func<char, bool>? hasGlyph, out char first, out int count)
    {
        count = 0;
        if (!FormsOf.TryGetValue(letter, out (char First, int Count) forms))
        {
            first = letter;
            return false;
        }
        first = forms.First;
        for (int i = 0; i < forms.Count; i++)
        {
            if (!Has((char)(forms.First + i), hasGlyph))
            {
                return false;
            }
        }
        count = forms.Count;
        return true;
    }

    private static bool Has(char form, Func<char, bool>? hasGlyph) => hasGlyph is null || hasGlyph(form);

    /// <summary>Marks above and below letters: letters join across them.</summary>
    private static bool IsTransparent(char c)
        => c >= '\u0300' && char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark;

    /// <summary>Format characters that only control joining and direction; a drawn glyph for them would be wrong.</summary>
    private static bool IsInvisible(char c)
        => c is '\u061C' or '\uFEFF' or (>= '\u200B' and <= '\u200F') or (>= '\u202A' and <= '\u202E') or (>= '\u2060' and <= '\u206F');

    private static Dictionary<char, (char First, int Count)> BuildForms()
    {
        var map = new Dictionary<char, (char First, int Count)>(Letters.Length);
        foreach ((char letter, char first, int count) in Letters)
        {
            map.Add(letter, (first, count));
        }
        return map;
    }

    private static IReadOnlyList<char> BuildPresentationForms()
    {
        var all = new List<char>();
        foreach ((_, char first, int count) in Letters)
        {
            for (int i = 0; i < count; i++)
            {
                all.Add((char)(first + i));
            }
        }
        foreach ((_, char isolated) in LamAlef)
        {
            all.Add(isolated);
            all.Add((char)(isolated + 1));
        }
        foreach ((_, char both) in ShaddaMarks)
        {
            all.Add(both);
        }
        return all.AsReadOnly();
    }
}

/// <summary>One drawn character of a <see cref="UixVisualLine"/>.</summary>
/// <param name="VisualStart">Its place in <see cref="UixVisualLine.Text"/>.</param>
/// <param name="VisualLength">1, or 2 for a surrogate pair.</param>
/// <param name="LogicalStart">The first character of the logical line it stands for.</param>
/// <param name="LogicalLength">How many characters it stands for (2 or more for a ligature).</param>
/// <param name="RightToLeft">Whether it belongs to a right-to-left run: its logical start is its right edge.</param>
public readonly record struct UixVisualCell(int VisualStart, int VisualLength, int LogicalStart, int LogicalLength, bool RightToLeft);

/// <summary>
/// A line as drawn (<see cref="UixArabicText.Map"/>) and the way back to the logical text: caret places, selected stretches and hit tests of
/// a text field. All x values are pen positions from the line's left end, from an <c>advance</c> function that measures a visual string
/// (Cairo's XAdvance of an already ordered string).
/// </summary>
public sealed class UixVisualLine
{
    internal UixVisualLine(string logical, string text, bool rtl, IReadOnlyList<UixVisualCell> cells)
    {
        Logical = logical;
        Text = text;
        IsRtl = rtl;
        Cells = cells;
    }

    /// <summary>The line in logical order.</summary>
    public string Logical { get; }

    /// <summary>The line as drawn from left to right.</summary>
    public string Text { get; }

    /// <summary>The paragraph direction.</summary>
    public bool IsRtl { get; }

    /// <summary>The drawn characters from left to right.</summary>
    public IReadOnlyList<UixVisualCell> Cells { get; }

    /// <summary>
    /// The caret's x for a caret before logical character <paramref name="position"/>: at the end of the character before it (where typed
    /// text of the same direction goes on), at the start of the line's first character for 0.
    /// </summary>
    public double CaretX(int position, Func<string, double> advance)
    {
        ArgumentNullException.ThrowIfNull(advance);
        int at = Math.Clamp(position, 0, Logical.Length);
        // Characters that are not drawn (format characters) have no place: the drawn one before them counts.
        for (int before = at - 1; before >= 0; before--)
        {
            if (CellOf(before) is { } cell)
            {
                return EdgeX(cell, Math.Min(at - cell.LogicalStart, cell.LogicalLength), advance);
            }
        }
        for (int after = at; after < Logical.Length; after++)
        {
            if (CellOf(after) is { } cell)
            {
                return EdgeX(cell, 0, advance);
            }
        }
        return 0;
    }

    /// <summary>The caret position (0 to the logical length) whose place is nearest to <paramref name="x"/>.</summary>
    public int PositionAt(double x, Func<string, double> advance)
    {
        ArgumentNullException.ThrowIfNull(advance);
        double left = 0;
        for (int v = 0; v < Cells.Count; v++)
        {
            UixVisualCell cell = Cells[v];
            double right = advance(Text.Substring(0, cell.VisualStart + cell.VisualLength));
            // A mark has no width of its own: the letter it stands on takes the hit.
            if (right > left && (x < right || v == Cells.Count - 1))
            {
                double part = Math.Clamp((x - left) / (right - left), 0.0, 1.0);
                int passed = (int)Math.Round((cell.RightToLeft ? 1.0 - part : part) * cell.LogicalLength, MidpointRounding.AwayFromZero);
                return AfterMarks(cell.LogicalStart + passed, passed);
            }
            left = Math.Max(left, right);
        }
        return Logical.Length;
    }

    /// <summary>
    /// The stretches of the drawn line that show the logical characters from <paramref name="start"/> to before <paramref name="end"/>, from
    /// left to right. More than one when the selection crosses a direction change.
    /// </summary>
    public IReadOnlyList<(double Left, double Right)> Spans(int start, int end, Func<string, double> advance)
    {
        ArgumentNullException.ThrowIfNull(advance);
        var spans = new List<(double Left, double Right)>();
        foreach (UixVisualCell cell in Cells)
        {
            int from = Math.Max(start, cell.LogicalStart) - cell.LogicalStart;
            int to = Math.Min(end, cell.LogicalStart + cell.LogicalLength) - cell.LogicalStart;
            if (to <= from)
            {
                continue;
            }
            double a = EdgeX(cell, from, advance);
            double b = EdgeX(cell, to, advance);
            (double left, double right) = a <= b ? (a, b) : (b, a);
            if (right <= left)
            {
                continue;
            }
            if (spans.Count > 0 && left - spans[^1].Right < 0.5)
            {
                spans[^1] = (spans[^1].Left, Math.Max(right, spans[^1].Right));
            }
            else
            {
                spans.Add((left, right));
            }
        }
        return spans;
    }

    private UixVisualCell? CellOf(int logical)
    {
        UixVisualCell? found = null;
        foreach (UixVisualCell cell in Cells)
        {
            // Marks inside a lam-alef have their own cell within the ligature's range: the innermost one counts.
            if (logical >= cell.LogicalStart && logical < cell.LogicalStart + cell.LogicalLength
                && (found is not { } other || cell.LogicalLength < other.LogicalLength))
            {
                found = cell;
            }
        }
        return found;
    }

    /// <summary>The x after <paramref name="passed"/> of the cell's characters, in reading direction (a ligature is divided evenly).</summary>
    private double EdgeX(UixVisualCell cell, int passed, Func<string, double> advance)
    {
        double left = cell.VisualStart == 0 ? 0 : advance(Text.Substring(0, cell.VisualStart));
        double right = advance(Text.Substring(0, cell.VisualStart + cell.VisualLength));
        double part = (double)passed / cell.LogicalLength;
        return cell.RightToLeft ? right - part * (right - left) : left + part * (right - left);
    }

    /// <summary>A caret put after a letter goes after its marks too.</summary>
    private int AfterMarks(int position, int passed)
    {
        int at = Math.Clamp(position, 0, Logical.Length);
        while (passed > 0 && at < Logical.Length
            && char.GetUnicodeCategory(Logical[at]) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark && passed > 0)
        {
            at++;
        }
        return at;
    }
}
