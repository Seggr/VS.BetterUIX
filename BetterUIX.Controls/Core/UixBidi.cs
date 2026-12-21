using System;
using System.Collections.Generic;
using System.Globalization;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Pure, engine-free: the parts of the Unicode Bidirectional Algorithm (UAX #9) one line of game text needs. The line is one paragraph
/// without embeddings: strong left-to-right and right-to-left runs, European and Arabic numbers, separators, combining marks, paired
/// brackets (N0), neutrals (N1, N2) and mirrored characters. Explicit embeddings, overrides and isolates are ignored.
/// <para>
/// One deliberate difference: a sign written right before a Western number, and a percent, per mille or degree sign right after it, belong
/// to that number. UAX #9 alone turns <c>-5</c> and <c>50%</c> after Arabic text into <c>5-</c> and <c>%50</c>; the Unicode locale data (CLDR)
/// prevents that for Arabic with direction marks around both signs, which translated game strings do not have.
/// </para>
/// </summary>
public static class UixBidi
{
    /// <summary>The deepest bracket nesting N0 looks at (UAX #9, BD16).</summary>
    private const int MaxBracketDepth = 63;

    /// <summary>Mirrored characters: each pair is swapped in right-to-left runs (L4).</summary>
    private const string MirrorPairs = "()[]{}\u2045\u2046\u207D\u207E\u208D\u208E\u2308\u2309\u230A\u230B\u27E6\u27E7\u27E8\u27E9\u27EA\u27EB"
        + "\u3008\u3009\u300A\u300B\u300C\u300D\u300E\u300F\u3010\u3011\uFF08\uFF09\uFF3B\uFF3D\uFF5B\uFF5D"
        + "<>\u00AB\u00BB\u2039\u203A\u2264\u2265\u226A\u226B\uFF1C\uFF1E";

    /// <summary>The start of <see cref="MirrorPairs"/> that are brackets for N0 (Bidi_Paired_Bracket); the rest is only mirrored.</summary>
    private static readonly int BracketCount = MirrorPairs.IndexOf('<');

    private enum Kind : byte
    {
        L, R, AL, EN, AN, ES, ET, CS, NSM, BN, WS, ON,
    }

    /// <summary>
    /// Whether the first strong character of <paramref name="line"/> is right-to-left (P2, P3): the paragraph direction when nothing else
    /// says what it is. False without a strong character.
    /// </summary>
    public static bool FirstStrongIsRtl(ReadOnlySpan<char> line)
    {
        for (int i = 0; i < line.Length; i++)
        {
            switch (KindAt(line, i))
            {
                case Kind.L:
                    return false;
                case Kind.R or Kind.AL:
                    return true;
            }
        }
        return false;
    }

    /// <summary>The mirrored form of <paramref name="c"/> in a right-to-left run, or <paramref name="c"/>.</summary>
    public static char Mirror(char c)
    {
        int i = MirrorPairs.IndexOf(c);
        return i < 0 ? c : MirrorPairs[i ^ 1];
    }

    /// <summary>
    /// The embedding level of every character of <paramref name="line"/> (even: left to right, odd: right to left) in a paragraph of the
    /// given direction. White space at the end of the line gets the paragraph's level (L1).
    /// </summary>
    public static byte[] Levels(ReadOnlySpan<char> line, bool rtl)
    {
        var levels = new byte[line.Length];
        var kinds = new Kind[line.Length];
        var index = new int[line.Length];
        int count = 0;
        for (int i = 0; i < line.Length; i++)
        {
            kinds[i] = KindAt(line, i);
        }
        AttachSigns(line, kinds);
        for (int i = 0; i < line.Length; i++)
        {
            // X9: format characters take no part; the rules run on the rest.
            if (kinds[i] != Kind.BN)
            {
                index[count++] = i;
            }
        }
        var k = new Kind[count];
        for (int i = 0; i < count; i++)
        {
            k[i] = kinds[index[i]];
        }
        Kind edge = rtl ? Kind.R : Kind.L;
        ResolveWeak(k, edge);
        ResolveBrackets(line, index, k, kinds, edge);
        ResolveNeutrals(k, edge);

        byte paragraph = rtl ? (byte)1 : (byte)0;
        levels.AsSpan().Fill(paragraph);
        for (int i = 0; i < count; i++)
        {
            levels[index[i]] = k[i] switch
            {
                Kind.L => rtl ? (byte)2 : (byte)0,
                Kind.R => 1,
                _ => 2, // EN, AN
            };
        }
        for (int i = 1; i < line.Length; i++)
        {
            // A format character goes with the character before it, so it never splits a run.
            if (kinds[i] == Kind.BN)
            {
                levels[i] = levels[i - 1];
            }
        }
        for (int i = line.Length - 1; i >= 0 && kinds[i] is Kind.BN or Kind.WS; i--)
        {
            levels[i] = paragraph;
        }
        return levels;
    }

    /// <summary>
    /// The visual order (L2): <c>order[v]</c> is the element shown at place v from the left, for elements in logical order with
    /// <paramref name="levels"/>.
    /// </summary>
    public static int[] VisualOrder(ReadOnlySpan<byte> levels)
    {
        var order = new int[levels.Length];
        int highest = 0;
        for (int i = 0; i < order.Length; i++)
        {
            order[i] = i;
            highest = Math.Max(highest, levels[i]);
        }
        for (int level = highest; level >= 1; level--)
        {
            int start = 0;
            while (start < order.Length)
            {
                if (levels[order[start]] < level)
                {
                    start++;
                    continue;
                }
                int end = start;
                while (end < order.Length && levels[order[end]] >= level)
                {
                    end++;
                }
                Array.Reverse(order, start, end - start);
                start = end;
            }
        }
        return order;
    }

    /// <summary>Makes <c>-5</c>, <c>+3</c>, <c>50%</c> and <c>20°</c> one number (class remarks), and <c>5 °C</c> one quantity.</summary>
    private static void AttachSigns(ReadOnlySpan<char> line, Kind[] kinds)
    {
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c is '+' or '-' or '\u2212' or '\u00B1')
            {
                if (i + 1 < line.Length && char.IsAsciiDigit(line[i + 1]) && (i == 0 || StartsNumber(line[i - 1])))
                {
                    kinds[i] = Kind.EN;
                }
            }
            else if (c is '%' or '\u2030' or '\u00B0' && i > 0 && char.IsAsciiDigit(line[i - 1]))
            {
                kinds[i] = Kind.EN;
            }
            else if (c == '\u00B0' && i + 1 < line.Length && char.IsAsciiLetter(line[i + 1]))
            {
                kinds[i] = Kind.L;
                if (i > 1 && line[i - 1] is ' ' or '\u00A0' or '\u202F' && char.IsAsciiDigit(line[i - 2]))
                {
                    kinds[i - 1] = Kind.L;
                }
            }
        }
    }

    /// <summary>Whether a sign after <paramref name="before"/> starts a number (in <c>5-10</c> and <c>v1.2-3</c> it does not).</summary>
    private static bool StartsNumber(char before) => char.IsWhiteSpace(before) || "([{:=~/'\"\u200E\u200F\u061C".Contains(before);

    /// <summary>W1 to W7.</summary>
    private static void ResolveWeak(Kind[] k, Kind edge)
    {
        for (int i = 0; i < k.Length; i++)
        {
            if (k[i] == Kind.NSM)
            {
                k[i] = i == 0 ? edge : k[i - 1];
            }
        }
        Kind strong = edge;
        for (int i = 0; i < k.Length; i++)
        {
            if (k[i] is Kind.L or Kind.R or Kind.AL)
            {
                strong = k[i];
            }
            else if (k[i] == Kind.EN && strong == Kind.AL)
            {
                k[i] = Kind.AN;
            }
        }
        for (int i = 0; i < k.Length; i++)
        {
            if (k[i] == Kind.AL)
            {
                k[i] = Kind.R;
            }
        }
        for (int i = 1; i < k.Length - 1; i++)
        {
            Kind before = k[i - 1];
            if (before == k[i + 1] && ((before == Kind.EN && k[i] is Kind.ES or Kind.CS) || (before == Kind.AN && k[i] == Kind.CS)))
            {
                k[i] = before;
            }
        }
        for (int i = 0; i < k.Length; i++)
        {
            int end = i;
            while (end < k.Length && k[end] == Kind.ET)
            {
                end++;
            }
            if (end > i && ((i > 0 && k[i - 1] == Kind.EN) || (end < k.Length && k[end] == Kind.EN)))
            {
                Array.Fill(k, Kind.EN, i, end - i);
            }
            i = Math.Max(i, end - 1);
        }
        strong = edge;
        for (int i = 0; i < k.Length; i++)
        {
            switch (k[i])
            {
                case Kind.ES or Kind.ET or Kind.CS:
                    k[i] = Kind.ON;
                    break;
                case Kind.L or Kind.R:
                    strong = k[i];
                    break;
                case Kind.EN when strong == Kind.L:
                    k[i] = Kind.L;
                    break;
            }
        }
    }

    /// <summary>N0: both brackets of a pair get one direction.</summary>
    private static void ResolveBrackets(ReadOnlySpan<char> line, int[] index, Kind[] k, Kind[] original, Kind edge)
    {
        List<(int Open, int Close)>? pairs = null;
        Span<int> openAt = stackalloc int[MaxBracketDepth];
        Span<char> closer = stackalloc char[MaxBracketDepth];
        int depth = 0;
        for (int i = 0; i < k.Length; i++)
        {
            int at = k[i] == Kind.ON ? MirrorPairs.IndexOf(line[index[i]]) : -1;
            if (at < 0 || at >= BracketCount)
            {
                continue;
            }
            if ((at & 1) == 0)
            {
                if (depth == MaxBracketDepth)
                {
                    break;
                }
                openAt[depth] = i;
                closer[depth++] = MirrorPairs[at + 1];
                continue;
            }
            for (int d = depth - 1; d >= 0; d--)
            {
                if (closer[d] == line[index[i]])
                {
                    (pairs ??= new List<(int, int)>()).Add((openAt[d], i));
                    depth = d;
                    break;
                }
            }
        }
        if (pairs is null)
        {
            return;
        }
        pairs.Sort((a, b) => a.Open.CompareTo(b.Open));
        foreach ((int open, int close) in pairs)
        {
            bool same = false;
            bool opposite = false;
            for (int i = open + 1; i < close; i++)
            {
                if (IsStrong(k[i]))
                {
                    bool matches = StrongOf(k[i]) == edge;
                    same |= matches;
                    opposite |= !matches;
                }
            }
            if (!same && !opposite)
            {
                continue;
            }
            Kind direction = edge;
            if (!same)
            {
                int before = open - 1;
                while (before >= 0 && !IsStrong(k[before]))
                {
                    before--;
                }
                direction = before >= 0 ? StrongOf(k[before]) : edge;
            }
            SetBracket(k, index, original, open, direction);
            SetBracket(k, index, original, close, direction);
        }
    }

    /// <summary>A bracket's direction, also for the combining marks on it (N0, last note).</summary>
    private static void SetBracket(Kind[] k, int[] index, Kind[] original, int at, Kind direction)
    {
        k[at] = direction;
        for (int i = at + 1; i < k.Length && original[index[i]] == Kind.NSM; i++)
        {
            k[i] = direction;
        }
    }

    /// <summary>N1 and N2.</summary>
    private static void ResolveNeutrals(Kind[] k, Kind edge)
    {
        int i = 0;
        while (i < k.Length)
        {
            int end = i;
            while (end < k.Length && !IsStrong(k[end]))
            {
                end++;
            }
            if (end > i)
            {
                Kind before = i == 0 ? edge : StrongOf(k[i - 1]);
                Kind after = end == k.Length ? edge : StrongOf(k[end]);
                Array.Fill(k, before == after ? before : edge, i, end - i);
            }
            i = end + 1;
        }
    }

    private static bool IsStrong(Kind kind) => kind is Kind.L or Kind.R or Kind.EN or Kind.AN;

    /// <summary>Numbers count as right-to-left for brackets and neutrals.</summary>
    private static Kind StrongOf(Kind kind) => kind == Kind.L ? Kind.L : Kind.R;

    private static Kind KindAt(ReadOnlySpan<char> line, int i)
    {
        char c = line[i];
        if (!char.IsSurrogate(c))
        {
            return KindOf(c);
        }
        int start = char.IsLowSurrogate(c) ? i - 1 : i;
        if (start < 0 || start + 1 >= line.Length || !char.IsSurrogatePair(line[start], line[start + 1]))
        {
            return Kind.ON;
        }
        return CharUnicodeInfo.GetUnicodeCategory(char.ConvertToUtf32(line[start], line[start + 1])) <= UnicodeCategory.OtherLetter
            ? Kind.L
            : Kind.ON;
    }

    private static Kind KindOf(char c)
    {
        if (c < '\u0590')
        {
            return LatinKindOf(c);
        }
        if (c <= '\u08FF')
        {
            return RtlKindOf(c);
        }
        switch (c)
        {
            case '\u200E':
                return Kind.L;
            case '\u200F':
                return Kind.R;
            case '\u202F' or '\u2044':
                return Kind.CS;
            case '\u207A' or '\u207B' or '\u208A' or '\u208B' or '\u2212' or '\uFF0B' or '\uFF0D':
                return Kind.ES;
            case '\u2070' or (>= '\u2074' and <= '\u2079') or (>= '\u2080' and <= '\u2089') or (>= '\uFF10' and <= '\uFF19'):
                return Kind.EN;
            case (>= '\u2030' and <= '\u2034') or (>= '\u20A0' and <= '\u20CF') or '\u212E' or '\u2213':
                return Kind.ET;
            case >= '\uFB1D' and <= '\uFB4F':
                return Kind.R;
            case '\uFD3E' or '\uFD3F' or '\uFDFD':
                return Kind.ON;
            case (>= '\uFB50' and <= '\uFDFF') or (>= '\uFE70' and <= '\uFEFE'):
                return Kind.AL;
        }
        return ByCategory(c);
    }

    private static Kind LatinKindOf(char c)
    {
        switch (c)
        {
            case (>= '0' and <= '9') or '\u00B2' or '\u00B3' or '\u00B9':
                return Kind.EN;
            case '+' or '-':
                return Kind.ES;
            case '#' or '$' or '%' or (>= '\u00A2' and <= '\u00A5') or '\u00B0' or '\u00B1' or '\u058F':
                return Kind.ET;
            case ',' or '.' or '/' or ':' or '\u00A0':
                return Kind.CS;
            case ' ' or (>= '\t' and <= '\r') or '\u0085':
                return Kind.WS;
        }
        return ByCategory(c);
    }

    private static Kind RtlKindOf(char c)
    {
        switch (c)
        {
            case (>= '\u0600' and <= '\u0605') or (>= '\u0660' and <= '\u0669') or '\u066B' or '\u066C' or '\u06DD' or '\u08E2':
                return Kind.AN;
            case '\u0606' or '\u0607' or '\u060E' or '\u060F' or '\u06DE' or '\u06E9':
                return Kind.ON;
            case '\u0609' or '\u060A' or '\u066A':
                return Kind.ET;
            case '\u060C':
                return Kind.CS;
            case >= '\u06F0' and <= '\u06F9':
                return Kind.EN;
        }
        if (char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark)
        {
            return Kind.NSM;
        }
        return c is < '\u0600' or (>= '\u07C0' and <= '\u085F') ? Kind.R : Kind.AL;
    }

    private static Kind ByCategory(char c) => char.GetUnicodeCategory(c) switch
    {
        UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.LetterNumber or UnicodeCategory.PrivateUse => Kind.L,
        UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark => Kind.NSM,
        UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator => Kind.WS,
        UnicodeCategory.Control or UnicodeCategory.Format => Kind.BN,
        _ => Kind.ON,
    };
}
