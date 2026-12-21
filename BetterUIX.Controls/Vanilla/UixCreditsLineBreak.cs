using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Where a translated heading, role or name of the credits breaks. Text whose words all fit and that has no Japanese, Chinese or Thai wraps at
/// its spaces (<see cref="UixCreditsMovieLayout.Wrap"/>). Those scripts write whole phrases without a space, so for them, and for a single word
/// wider than its column, the best breaks are looked for:
/// <list type="bullet">
/// <item>after a separator (、 ， ・ , / or a space) rather than inside a word, for at most one line more than the text needs;</item>
/// <item>not at the space between two Latin words ("MOD API") while there is another place;</item>
/// <item>never before ー, small kana, a combining mark or closing punctuation, nor after an opening bracket or a Thai leading vowel;</item>
/// <item>no line with a single visible character, except next to a Latin word, which is not cut for that.</item>
/// </list>
/// Pure: the caller measures.
/// </summary>
public static class UixCreditsLineBreak
{
    private const int Never = int.MaxValue / 4;

    /// <summary>A space next to a Latin word in one of the scripts without spaces: mostly typography, not a pause.</summary>
    private const int LooseSpaceCost = 10;

    /// <summary>One line more than the text needs: less than a break inside a word.</summary>
    private const int ExtraLineCost = 20;
    private const int InsideWordCost = 100;

    /// <summary>The space between two Latin words in such a script (a name).</summary>
    private const int LatinPairCost = 120;
    private const int LoneCharacterCost = 500;
    private const int InsideLatinWordCost = 1000;

    private const string Separators = "、，・,/";

    // Closing punctuation, prolonged sound and iteration marks, small kana (full and half width).
    private const string NoLineStart = "、。，．・：；？！）］｝」』】〉》〕〗〟’”…‥゛゜,.:;!?)]}%/"
        + "ーｰ々〻ゝゞヽヾぁぃぅぇぉっゃゅょゎゕゖァィゥェォッャュョヮヵヶㇰㇱㇲㇳㇴㇵㇶㇷㇸㇹㇺㇻㇼㇽㇾㇿ｡｣､･ｧｨｩｪｫｬｭｮｯﾞﾟ"
        // Thai vowels and signs that follow their consonant without being combining marks.
        + "ะาำๅๆฯ";

    // Opening brackets and quotes, and the Thai vowels written before their consonant.
    private const string NoLineEnd = "（［｛「『【〈《〔〖〝‘“([{｢เแโใไ";

    /// <summary>
    /// <paramref name="value"/> (trimmed, white space collapsed) as lines of at most <paramref name="maxWidth"/> device px with
    /// <paramref name="measure"/>(text) -> width. A full-width comma or stop at a line's end may reach half over the edge: that half is blank.
    /// Empty text: no lines.
    /// </summary>
    public static IReadOnlyList<string> Wrap(string? value, float maxWidth, Func<string, float> measure)
    {
        ArgumentNullException.ThrowIfNull(measure);
        string text = string.Join(' ', (value ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (text.Length == 0)
        {
            return Array.Empty<string>();
        }
        if (measure(text) <= maxWidth)
        {
            return new[] { text };
        }
        bool spaceless = false;
        foreach (Rune rune in text.EnumerateRunes())
        {
            spaceless |= IsSpaceless(rune.Value);
        }
        if (!spaceless)
        {
            IReadOnlyList<string> words = UixCreditsMovieLayout.Wrap(text, maxWidth, measure);
            bool good = true;
            for (int i = 0; i < words.Count; i++)
            {
                string line = words[i];
                good &= VisibleCount(line) >= 2 && (line.Contains(' ') || measure(line) <= maxWidth) && (i == 0 || !NoLineStart.Contains(line[0]));
            }
            if (good)
            {
                return words;
            }
        }
        return new Search(text, spaceless, maxWidth, measure).Lines();
    }

    /// <summary>The characters a reader counts on a line: letters with their marks, digits and symbols, but no punctuation or spaces.</summary>
    public static int VisibleCount(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        int count = 0;
        for (int i = 0; i < text.Length; i += StringInfo.GetNextTextElementLength(text, i))
        {
            count += IsVisible(text, i) ? 1 : 0;
        }
        return count;
    }

    private static bool IsVisible(string text, int index)
    {
        if (NoLineStart.IndexOf(text[index], NoLineStart.IndexOf('ะ')) >= 0)
        {
            // The Thai signs belong to the consonant before them.
            return false;
        }
        Rune rune = Rune.GetRuneAt(text, index);
        return !Rune.IsWhiteSpace(rune) && !Rune.IsPunctuation(rune) && !IsMark(rune);
    }

    private static bool IsMark(Rune rune)
        => Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;

    /// <summary>Thai, kana, bopomofo, Chinese characters and their punctuation: text that breaks between any two characters. Korean has spaces.</summary>
    private static bool IsSpaceless(int c)
        => c is >= 0x0E01 and <= 0x0E7F or >= 0x3001 and <= 0x312F or >= 0x31A0 and <= 0x31BF or >= 0x31F0 and <= 0x31FF
            or >= 0x3400 and <= 0x4DBF or >= 0x4E00 and <= 0x9FFF or >= 0xF900 and <= 0xFAFF or >= 0xFF01 and <= 0xFF9F or >= 0x20000 and <= 0x3FFFF;

    /// <summary>The cheapest breaks of one text. Positions count its text elements (a letter with its marks, a surrogate pair).</summary>
    private sealed class Search
    {
        private readonly string text;
        private readonly bool spaceless;
        private readonly float maxWidth;
        private readonly Func<string, float> measure;

        /// <summary>Where each element starts in <see cref="text"/>, then its length.</summary>
        private readonly List<int> at = new();
        private readonly int count;

        /// <summary>Widths, visible characters: sums of the elements before a position.</summary>
        private readonly float[] width;
        private readonly int[] visible;

        /// <summary>The cost of a break before each element.</summary>
        private readonly int[] cost;

        public Search(string text, bool spaceless, float maxWidth, Func<string, float> measure)
        {
            this.text = text;
            this.spaceless = spaceless;
            this.maxWidth = maxWidth;
            this.measure = measure;
            for (int i = 0; i < text.Length; i += StringInfo.GetNextTextElementLength(text, i))
            {
                at.Add(i);
            }
            count = at.Count;
            at.Add(text.Length);
            width = new float[count + 1];
            visible = new int[count + 1];
            cost = new int[count + 1];
            var widths = new Dictionary<string, float>(StringComparer.Ordinal);
            for (int i = 0; i < count; i++)
            {
                string element = text[at[i]..at[i + 1]];
                if (!widths.TryGetValue(element, out float w))
                {
                    widths[element] = w = Math.Max(0f, measure(element));
                }
                width[i + 1] = width[i] + w;
                visible[i + 1] = visible[i] + (IsVisible(text, at[i]) ? 1 : 0);
            }
            SetCosts();
        }

        private char First(int element) => text[at[element]];

        private void SetCosts()
        {
            Array.Fill(cost, Never);
            for (int start = 0; start < count;)
            {
                int end = start;
                while (end < count && First(end) != ' ')
                {
                    end++;
                }
                // The word [start, end): Latin letters are only separated when they do not fit into a line of their own.
                bool wide = width[end] - width[start] > maxWidth;
                for (int i = start + 1; i < end; i++)
                {
                    cost[i] = InsideCost(i, wide);
                }
                if (end < count)
                {
                    cost[end] = SpaceCost(end);
                }
                start = end + 1;
            }
        }

        private int InsideCost(int i, bool wide)
        {
            char before = First(i - 1);
            char after = First(i);
            if (NoLineStart.Contains(after) || NoLineEnd.Contains(before) || IsMark(Rune.GetRuneAt(text, at[i])))
            {
                return Never;
            }
            bool latin = !IsSpaceless(RuneAt(i - 1)) && !IsSpaceless(RuneAt(i));
            if (Separators.Contains(before) || (wide && before == '-'))
            {
                return latin && !wide ? Never : 0;
            }
            return !latin ? InsideWordCost : wide ? InsideLatinWordCost : Never;
        }

        private int SpaceCost(int space)
        {
            if (NoLineStart.Contains(First(space + 1)) || NoLineEnd.Contains(First(space - 1)))
            {
                return Never;
            }
            if (!spaceless || Separators.Contains(First(space - 1)))
            {
                return 0;
            }
            bool latinBefore = !IsSpaceless(RuneAt(space - 1));
            bool latinAfter = !IsSpaceless(RuneAt(space + 1));
            return latinBefore && latinAfter ? LatinPairCost : latinBefore || latinAfter ? LooseSpaceCost : 0;
        }

        private int RuneAt(int element) => Rune.GetRuneAt(text, at[element]).Value;

        public IReadOnlyList<string> Lines()
        {
            // Elements measured one by one are as wide as the line, unless a font kerns or joins them: then once more with less room.
            IReadOnlyList<string> lines = Array.Empty<string>();
            foreach (float share in new[] { 1f, 0.95f, 0.9f })
            {
                lines = Best(maxWidth * share);
                bool fits = true;
                foreach (string line in lines)
                {
                    fits &= measure(line) - Hanging(line) <= maxWidth;
                }
                if (fits)
                {
                    break;
                }
            }
            return lines;
        }

        private float Hanging(string line) => line[^1] is '、' or '，' or '。' ? measure(line[^1..]) / 2f : 0f;

        private IReadOnlyList<string> Best(float room)
        {
            // best[k][i]: the cheapest way to put the elements from i on into k lines; next[k][i]: where its first line ends.
            var best = new List<int[]> { new int[count + 1] };
            var next = new List<int[]> { new int[count + 1] };
            Array.Fill(best[0], Never);
            best[0][count] = 0;
            int fewest = 0;
            for (int k = 1; k <= count && (fewest == 0 || k <= fewest + 1); k++)
            {
                best.Add(new int[count + 1]);
                next.Add(new int[count + 1]);
                Array.Fill(best[k], Never);
                for (int i = 0; i < count; i++)
                {
                    // Longer first lines win among equals, as words fill a line.
                    for (int end = i + 1; end <= count; end++)
                    {
                        int rest = best[k - 1][end == count || First(end) != ' ' ? end : end + 1];
                        int here = end == count ? 0 : cost[end];
                        if (rest >= Never || here >= Never || !Fits(i, end, room))
                        {
                            continue;
                        }
                        int total = rest + here + (visible[end] - visible[i] < 2 ? LoneCharacterCost : 0);
                        if (total <= best[k][i])
                        {
                            best[k][i] = total;
                            next[k][i] = end;
                        }
                    }
                }
                if (fewest == 0 && best[k][0] < Never)
                {
                    fewest = k;
                }
            }
            if (fewest == 0)
            {
                // Not even two characters that must stay together fit.
                return UixCreditsMovieLayout.Wrap(text, maxWidth, measure);
            }
            int lines = fewest + 1 < best.Count && best[fewest + 1][0] + ExtraLineCost < best[fewest][0] ? fewest + 1 : fewest;
            var result = new List<string>(lines);
            for (int i = 0; lines > 0; lines--)
            {
                int end = next[lines][i];
                result.Add(text[at[i]..at[end]]);
                i = end < count && First(end) == ' ' ? end + 1 : end;
            }
            return result;
        }

        private bool Fits(int start, int end, float room)
        {
            float w = width[end] - width[start];
            if (First(end - 1) is '、' or '，' or '。')
            {
                w -= (width[end] - width[end - 1]) / 2f;
            }
            return w <= room;
        }
    }
}
