using System;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary><see cref="UixGlyphCheck.AllDrawn"/>: a character counts as drawn when its picture is neither empty nor a placeholder.</summary>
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
}
