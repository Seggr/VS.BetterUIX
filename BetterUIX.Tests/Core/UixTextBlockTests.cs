using System;
using System.Linq;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary><see cref="UixTextBlock.Merge"/>: paragraphs in one font and with one wrapping rule become one block.</summary>
public class UixTextBlockTests
{
    private static string Merged(params UixTextBlock[] blocks)
        => string.Join(" | ", UixTextBlock.Merge(blocks).Select(b => $"{b.Text.Replace("\n", "/", StringComparison.Ordinal)} [{b.FontFamily},{b.LineBreak}]"));

    [Fact]
    public void Defaults_TheUisFontAndWrapping()
        => Assert.Equal(new UixTextBlock("a", null, EnumLinebreakBehavior.Default), new UixTextBlock("a"));

    [Fact]
    public void Merge_SameFamilyAndWrapping_JoinedWithALineBreak()
    {
        Assert.Equal("a/b/c [,Default]", Merged(new("a"), new("b"), new("c")));
        Assert.Equal("a/b [JP,AfterCharacter]",
            Merged(new("a", "JP", EnumLinebreakBehavior.AfterCharacter), new("b", "jp", EnumLinebreakBehavior.AfterCharacter)));
    }

    [Fact]
    public void Merge_OtherFamilyOrWrapping_Apart()
    {
        Assert.Equal("a [,Default] | b [JP,Default]", Merged(new("a"), new("b", "JP")));
        Assert.Equal("a [JP,Default] | b [JP,AfterCharacter]", Merged(new("a", "JP"), new("b", "JP", EnumLinebreakBehavior.AfterCharacter)));
    }

    /// <summary>Only neighbours: the same family further on is its own block, in its place.</summary>
    [Fact]
    public void Merge_KeepsTheOrder()
        => Assert.Equal("a [,Default] | b/c [JP,Default] | d [,Default]", Merged(new("a"), new("b", "JP"), new("c", "JP"), new("d")));

    /// <summary>An empty block leaves no blank line and does not part its neighbours.</summary>
    [Fact]
    public void Merge_EmptyBlocks_Dropped()
    {
        Assert.Equal("a/b [,Default]", Merged(new(""), new("a"), new("", "JP"), new(null!), new("b"), new("")));
        Assert.Empty(UixTextBlock.Merge(new UixTextBlock[] { new(""), default }));
        Assert.Empty(UixTextBlock.Merge(Array.Empty<UixTextBlock>()));
    }

    [Fact]
    public void Merge_Null_Throws() => Assert.Throws<ArgumentNullException>(() => UixTextBlock.Merge(null!));
}
