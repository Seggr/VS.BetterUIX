using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Upper-casing and small caps for a label in any language. Pure. Scripts without letter case (Arabic, Chinese, Japanese, Korean, Thai) have
/// no capitals: their text is never split or changed, which also keeps joined letters together.
/// </summary>
public static class UixLetterCase
{
    /// <summary>
    /// <paramref name="text"/> in capitals by the rules of <paramref name="language"/> (a game language code): in Turkish i becomes the
    /// dotted capital (U+0130). In every language the dotless i (U+0131) becomes I and the German sharp s (U+00DF) becomes SS, which
    /// <see cref="string.ToUpperInvariant"/> leaves as they are.
    /// </summary>
    public static string Upper(string? text, string? language)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }
        if (string.Equals(language?.Trim(), "tr", StringComparison.OrdinalIgnoreCase))
        {
            text = text.Replace('i', '\u0130');
        }
        return text.ToUpperInvariant().Replace('\u0131', 'I').Replace("\u00DF", "SS", StringComparison.Ordinal);
    }

    /// <summary>
    /// Whether <paramref name="text"/> has a letter of a script without letter case. The raised a and o of Spanish, Portuguese and Italian
    /// (U+00AA, U+00BA) and modifier letters (the Ukrainian apostrophe) do not count.
    /// </summary>
    public static bool HasUncasedLetters(string? text)
    {
        foreach (Rune rune in (text ?? "").EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) == UnicodeCategory.OtherLetter && rune.Value is not (0xAA or 0xBA))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The small-caps runs of a label. In each white-space separated word the first letter is a full-size capital and every following letter a
    /// small one; other characters are full size, a mark has the size of the letter it sits on, and neighbours of one size are one run. A
    /// label with a letter of a script without case is one full-size run exactly as written, also when it is mixed with cased letters: small
    /// capitals next to full-size signs look uneven.
    /// </summary>
    public static IReadOnlyList<(string Text, bool Small)> SmallCaps(string? text, string? language)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<(string, bool)>();
        }
        if (HasUncasedLetters(text))
        {
            return new[] { (text, false) };
        }
        var runs = new List<(string Text, bool Small)>();
        int start = 0;
        int at = 0;
        bool runSmall = false;
        bool inWord = false;
        foreach (Rune rune in text.EnumerateRunes())
        {
            bool small = false;
            if (Rune.IsWhiteSpace(rune))
            {
                inWord = false;
            }
            else if (Rune.IsLetter(rune))
            {
                small = inWord;
                inWord = true;
            }
            else if (IsMark(rune))
            {
                small = runSmall;
            }
            if (at > start && small != runSmall)
            {
                runs.Add((Upper(text[start..at], language), runSmall));
                start = at;
            }
            runSmall = small;
            at += rune.Utf16SequenceLength;
        }
        runs.Add((Upper(text[start..], language), runSmall));
        return runs;
    }

    private static bool IsMark(Rune rune) => Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark
        or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format;
}
