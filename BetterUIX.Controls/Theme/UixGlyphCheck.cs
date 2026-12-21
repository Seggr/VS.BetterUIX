using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// Tells from drawn pixels whether a font has some characters. A missing character is not an error in Cairo: the font draws its
/// placeholder (an empty box, or nothing), which can measure like a real character. So every character is drawn on its own and compared
/// with characters no font has.
/// </summary>
public static class UixGlyphCheck
{
    /// <summary>
    /// The characters of <paramref name="text"/> that must show something, each once in order of appearance: no blanks, control or format
    /// characters (zero-width spaces, direction marks) and no variation selectors.
    /// </summary>
    public static IReadOnlyList<Rune> VisibleCharacters(string? text)
    {
        var result = new List<Rune>();
        var seen = new HashSet<Rune>();
        foreach (Rune rune in (text ?? "").EnumerateRunes())
        {
            if (!Rune.IsWhiteSpace(rune) && Rune.GetUnicodeCategory(rune) is not (UnicodeCategory.Control or UnicodeCategory.Format)
                && rune.Value is not (>= 0xFE00 and <= 0xFE0F or >= 0xE0100 and <= 0xE01EF) && seen.Add(rune))
            {
                result.Add(rune);
            }
        }
        return result;
    }

    /// <summary>
    /// True when every picture in <paramref name="characters"/> shows something and differs from every picture in
    /// <paramref name="missing"/> (characters known to be missing). False without any character.
    /// </summary>
    public static bool AllDrawn(IReadOnlyList<byte[]> characters, IReadOnlyList<byte[]> missing)
    {
        ArgumentNullException.ThrowIfNull(characters);
        ArgumentNullException.ThrowIfNull(missing);
        foreach (byte[] character in characters)
        {
            if (!character.AsSpan().ContainsAnyExcept((byte)0))
            {
                return false;
            }
            foreach (byte[] placeholder in missing)
            {
                if (character.AsSpan().SequenceEqual(placeholder))
                {
                    return false;
                }
            }
        }
        return characters.Count > 0;
    }
}
