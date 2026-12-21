using System;
using System.Linq;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// <see cref="UixGlyphCheck.AllDrawn"/>: a character counts as drawn when its picture is neither empty nor a placeholder;
/// <see cref="UixGlyphCheck.VisibleCharacters"/>: which characters of a text have to be drawn.
/// </summary>
public class UixGlyphCheckTests
{
    private static readonly byte[] Empty = { 0, 0, 0, 0 };
    private static readonly byte[] Box = { 9, 9, 9, 9 };
    private static readonly byte[] OtherBox = { 8, 8, 8, 8 };
    private static readonly byte[] GlyphA = { 0, 1, 0, 0 };
    private static readonly byte[] GlyphB = { 0, 0, 0, 2 };

    [Fact]
    public void AllDrawn_EveryCharacterDistinctFromPlaceholders_True()
    {
        Assert.True(UixGlyphCheck.AllDrawn(new[] { GlyphA, GlyphB }, new[] { Box, OtherBox }));
        // Two characters may look the same.
        Assert.True(UixGlyphCheck.AllDrawn(new[] { GlyphA, GlyphA }, new[] { Box }));
        // A font whose placeholder is invisible, and no placeholder at all.
        Assert.True(UixGlyphCheck.AllDrawn(new[] { GlyphA }, new[] { Empty }));
        Assert.True(UixGlyphCheck.AllDrawn(new[] { GlyphA }, Array.Empty<byte[]>()));
    }

    [Fact]
    public void AllDrawn_OneMissing_False_WhateverThePosition()
    {
        foreach (byte[] missing in new[] { Empty, Box, OtherBox, Array.Empty<byte>() })
        {
            Assert.False(UixGlyphCheck.AllDrawn(new[] { missing, GlyphA, GlyphB }, new[] { Box, OtherBox }));
            Assert.False(UixGlyphCheck.AllDrawn(new[] { GlyphA, missing, GlyphB }, new[] { Box, OtherBox }));
            Assert.False(UixGlyphCheck.AllDrawn(new[] { GlyphA, GlyphB, missing }, new[] { Box, OtherBox }));
        }
    }

    [Fact]
    public void AllDrawn_ComparesContent_NotInstances()
    {
        Assert.False(UixGlyphCheck.AllDrawn(new[] { (byte[])Box.Clone() }, new[] { Box }));
    }

    [Fact]
    public void AllDrawn_NoCharacters_False()
    {
        Assert.False(UixGlyphCheck.AllDrawn(Array.Empty<byte[]>(), new[] { Box }));
    }

    [Fact]
    public void AllDrawn_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixGlyphCheck.AllDrawn(null!, new[] { Box }));
        Assert.Throws<ArgumentNullException>(() => UixGlyphCheck.AllDrawn(new[] { GlyphA }, null!));
    }

    // ---------- VisibleCharacters ----------

    private static string Visible(string? text) => string.Join(" ", UixGlyphCheck.VisibleCharacters(text).Select(r => r.Value.ToString("X4")));

    [Fact]
    public void VisibleCharacters_NothingToSee_Empty()
    {
        foreach (string? text in new[]
        {
            null, "",
            " \t\r\n\u00a0\u2009\u3000", // blanks: no-break, thin and ideographic space too
            "\u200b\u200c\u200d\ufeff", // zero-width space, non-joiner, joiner, no-break space
            "\u200e\u200f\u202a\u202b\u202c\u2066\u2067\u2069\u061c", // direction marks, embeddings, isolates, the Arabic letter mark
            "\ufe00\ufe0e\ufe0f", // variation selectors
            "\u0000\u0007\u007f", // control characters
        })
        {
            Assert.Equal("", Visible(text));
        }
    }

    [Fact]
    public void VisibleCharacters_SkipsTheInvisibleBetweenTheVisible()
        => Assert.Equal("0061 0062 2764 0063", Visible("a\u200bb\u00a0\u2764\ufe0f \u200ec"));

    [Fact]
    public void VisibleCharacters_NeighboursOfTheVariationSelectors_Kept()
        => Assert.Equal("FDFC FE10", Visible("\ufdfc\ufe10"));

    [Fact]
    public void VisibleCharacters_DistinctInOrderOfAppearance()
        => Assert.Equal("0062 0061 0042 006E", Visible("baabBanana"));

    /// <summary>Thai vowels and tone marks above and below the letter are characters a font must have.</summary>
    [Fact]
    public void VisibleCharacters_ThaiCombiningMarks_Kept()
        => Assert.Equal("0E17 0E35 0E48 0E19 0E39 0E49", Visible("\u0e17\u0e35\u0e48\u0e19\u0e39\u0e49"));

    [Fact]
    public void VisibleCharacters_SurrogatePair_IsOneCharacter()
        => Assert.Equal("2B695 0061 1F600", Visible("\U0002b695a\U0001f600\U0002b695"));
}
