using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <see cref="UixTextLineOrder"/>: the visual order of a rich text line made of pieces, and which wrapped lines end at a line break. Every
/// character is 10 wide.
/// </summary>
public class UixTextLineOrderTests
{
    private const string Dar = UixArabicTextTests.Dar;
    private const string DarShown = UixArabicTextTests.DarShown;
    private const string Wad = UixArabicTextTests.Wad;
    private const string WadShown = UixArabicTextTests.WadShown;

    private static List<UixPlacedRun> Arrange(bool rtl, params UixLinePiece[] pieces)
    {
        List<UixPlacedRun> runs = UixTextLineOrder.Arrange(pieces, rtl, (_, text) => UixVisualLineTests.Advance(text));
        Assert.Equal(Enumerable.Range(0, pieces.Length), runs.Select(r => r.Piece).Distinct().Order());
        return runs;
    }

    // ---------- Arrange ----------

    [Fact]
    public void Rtl_TextLinkText_RightToLeft_GapsAndWidthKept()
    {
        // From 5 to 125, gaps 10 and 20.
        Assert.Equal(new UixPlacedRun[]
        {
            new(2, DarShown, 5, 30), new(1, WadShown, 55, 30), new(0, DarShown, 95, 30),
        }, Arrange(true, new UixLinePiece(Dar, 5, 30), new UixLinePiece(Wad, 45, 30), new UixLinePiece(Dar, 95, 30)));
    }

    [Fact]
    public void Ltr_StaysInPlace()
    {
        Assert.Equal(new UixPlacedRun[]
        {
            new(0, "Name:", 5, 50), new(1, DarShown, 65, 30), new(2, "x", 105, 10),
        }, Arrange(false, new UixLinePiece("Name:", 5, 50), new UixLinePiece(Dar, 65, 30), new UixLinePiece("x", 105, 10)));
    }

    [Fact]
    public void Rtl_LatinPhraseOverTwoPieces_KeepsItsOrder()
    {
        Assert.Equal(new UixPlacedRun[]
        {
            new(1, "Vintage", 0, 70), new(2, "Story", 80, 50), new(0, DarShown, 140, 30),
        }, Arrange(true, new UixLinePiece(Dar, 0, 30), new UixLinePiece("Vintage", 40, 70), new UixLinePiece("Story", 120, 50)));
    }

    [Fact]
    public void Rtl_PieceSplitInTwoRuns()
    {
        // "dar ab" and "cd wad" without a gap: the Latin word "abcd" spans both.
        Assert.Equal(new UixPlacedRun[]
        {
            new(1, WadShown, 0, 30), new(0, "ab", 40, 20), new(1, "cd", 60, 20), new(0, DarShown, 90, 30),
        }, Arrange(true, new UixLinePiece(Dar + " ab", 0, 60), new UixLinePiece("cd " + Wad, 60, 60)));
    }

    [Fact]
    public void Object_KeepsItsWidth()
    {
        Assert.Equal(new UixPlacedRun[]
        {
            new(2, WadShown, 0, 30), new(1, "", 40, 24), new(0, DarShown, 74, 30),
        }, Arrange(true, new UixLinePiece(Dar, 0, 30), new UixLinePiece(null, 40, 24), new UixLinePiece(Wad, 74, 30)));
        Assert.Equal(new UixPlacedRun[] { new(0, "", 7, 24) }, Arrange(true, new UixLinePiece(null, 7, 24)));
    }

    [Fact]
    public void Rtl_TrailingSpace_Dropped()
    {
        Assert.Equal(new UixPlacedRun[] { new(0, DarShown, 0, 30) }, Arrange(true, new UixLinePiece(Dar + " ", 0, 30)));
        Assert.Equal(new UixPlacedRun[] { new(1, DarShown, 0, 30), new(0, WadShown, 40, 30) },
            Arrange(true, new UixLinePiece(Wad, 0, 30), new UixLinePiece(Dar + "  ", 40, 30)));
    }

    [Fact]
    public void LettersJoinAcrossPieces()
    {
        // beh in one piece, beh in the next.
        Assert.Equal(new UixPlacedRun[] { new(1, "\uFE90", 0, 10), new(0, "\uFE91", 10, 10) },
            Arrange(true, new UixLinePiece("\u0628", 0, 10), new UixLinePiece("\u0628", 10, 10)));
        // With a gap they do not.
        Assert.Equal(new UixPlacedRun[] { new(1, "\uFE8F", 0, 10), new(0, "\uFE8F", 20, 10) },
            Arrange(true, new UixLinePiece("\u0628", 0, 10), new UixLinePiece("\u0628", 20, 10)));
    }

    [Fact]
    public void EveryPiece_HasARun()
    {
        // Empty, only spaces at the end, and an alef drawn with the lam of the piece before.
        Assert.Equal(new UixPlacedRun[] { new(0, DarShown, 3, 30), new(1, "", 3, 0), new(2, "", 3, 0) },
            Arrange(true, new UixLinePiece(Dar, 3, 30), new UixLinePiece("", 33, 0), new UixLinePiece("  ", 33, 0)));
        Assert.Equal(new UixPlacedRun[] { new(0, "\uFEFB", 0, 10), new(1, "", 0, 0) },
            Arrange(true, new UixLinePiece("\u0644", 0, 10), new UixLinePiece("\u0627", 10, 10)));
        Assert.Equal(new UixPlacedRun[] { new(0, "", 4, 0) }, Arrange(true, new UixLinePiece(" ", 4, 10)));
    }

    [Fact]
    public void MissingGlyphs_LettersStayBase()
    {
        List<UixPlacedRun> runs = UixTextLineOrder.Arrange(new[] { new UixLinePiece("\u0628\u062F", 0, 20) }, true,
            (_, text) => UixVisualLineTests.Advance(text), _ => false);
        Assert.Equal(new UixPlacedRun(0, "\u062F\u0628", 0, 20), Assert.Single(runs));
    }

    [Fact]
    public void NoPieces_Empty()
    {
        Assert.Empty(Arrange(true));
        Assert.Empty(Arrange(false));
    }

    [Fact]
    public void Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixTextLineOrder.Arrange(null!, true, (_, _) => 0));
        Assert.Throws<ArgumentNullException>(() => UixTextLineOrder.Arrange(Array.Empty<UixLinePiece>(), true, null!));
        Assert.Throws<ArgumentNullException>(() => UixTextLineOrder.EndsWithBreak(null!, Array.Empty<string>()));
        Assert.Throws<ArgumentNullException>(() => UixTextLineOrder.EndsWithBreak("", null!));
    }

    // ---------- EndsWithBreak ----------

    public static TheoryData<string, string[], bool[]> WrappedTexts() => new()
    {
        { "", Array.Empty<string>(), Array.Empty<bool>() },
        { "one", new[] { "one" }, new[] { false } },
        { "one\ntwo", new[] { "one", "two" }, new[] { true, false } },
        { "one\r\ntwo", new[] { "one", "two" }, new[] { true, false } },
        { "one\rtwo", new[] { "one", "two" }, new[] { true, false } },
        { "one\n", new[] { "one", "" }, new[] { true, false } },
        // Blank lines.
        { "one\n\n\ntwo", new[] { "one", "", "", "two" }, new[] { true, true, true, false } },
        { "\r\n\r\none", new[] { "", "", "one" }, new[] { true, true, false } },
        { "one\n  \ntwo", new[] { "one", "  ", "two" }, new[] { true, true, false } },
        // A tab is shown as two spaces.
        { "a\tb\n\tc", new[] { "a  b", "  c" }, new[] { true, false } },
        // Wrapped, with the space at the wrap and without it.
        { "one two three\nfour", new[] { "one two ", "three", "four" }, new[] { false, true, false } },
        { "one two three\nfour", new[] { "one two", "three", "four" }, new[] { false, true, false } },
        { "one two \nthree", new[] { "one", "two", "three" }, new[] { false, true, false } },
        // A long word cut in the middle, the "d" lost.
        { "abcdef\ng", new[] { "abc", "ef", "g" }, new[] { false, true, false } },
        // A character the text does not have: never past the break.
        { "ab\ncd", new[] { "abx", "cd" }, new[] { true, false } },
        // Arabic, wrapped.
        { "\u062F\u0627\u0631 \u0648\n\u0628", new[] { "\u062F\u0627\u0631", "\u0648", "\u0628" }, new[] { false, true, false } },
    };

    [Theory]
    [MemberData(nameof(WrappedTexts))]
    public void EndsWithBreak(string text, string[] lines, bool[] expected)
        => Assert.Equal(expected, UixTextLineOrder.EndsWithBreak(text, lines));
}
