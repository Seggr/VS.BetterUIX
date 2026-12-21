using System;
using System.Collections.Generic;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// Tells from drawn pixels whether a font has some characters. A missing character is not an error in Cairo: the font draws its
/// placeholder (an empty box, or nothing), which can measure like a real character. So every character is drawn on its own and compared
/// with characters no font has.
/// </summary>
public static class UixGlyphCheck
{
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
