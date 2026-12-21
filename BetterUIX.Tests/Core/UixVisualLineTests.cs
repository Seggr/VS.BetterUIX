using System;
using System.Globalization;
using System.Linq;
using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <see cref="UixVisualLine"/>: caret places, selected stretches and hit tests of a line, with a font whose characters are all 10 wide and
/// whose marks have no width.
/// </summary>
public class UixVisualLineTests
{
    private const string Dar = UixArabicTextTests.Dar;

    internal static double Advance(string visual) => 10.0 * visual.Count(c => !char.IsLowSurrogate(c) && c is not (>= '\uFC5E' and <= '\uFC63')
        && CharUnicodeInfo.GetUnicodeCategory(c) is not (UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark));

    private static UixVisualLine Rtl(string line) => UixArabicText.Map(line, rtl: true);

    private static double[] Carets(UixVisualLine line) => Enumerable.Range(0, line.Logical.Length + 1).Select(p => line.CaretX(p, Advance)).ToArray();

    // ---------- Map ----------

    [Fact]
    public void Map_CellsPointBack()
    {
        // lam alef, space, "ab".
        UixVisualLine line = Rtl("\u0644\u0627 ab");
        Assert.Equal("ab \uFEFB", line.Text);
        Assert.Equal("\u0644\u0627 ab", line.Logical);
        Assert.True(line.IsRtl);
        Assert.Equal(new UixVisualCell[]
        {
            new(0, 1, 3, 1, false), new(1, 1, 4, 1, false), new(2, 1, 2, 1, true), new(3, 1, 0, 2, true),
        }, line.Cells);
    }

    [Fact]
    public void Map_SurrogatePair_OneCell()
        => Assert.Equal(new UixVisualCell[] { new(0, 2, 1, 2, true), new(2, 1, 0, 1, true) }, Rtl("\u0628\uD83D\uDE00").Cells);

    // ---------- Caret ----------

    [Fact]
    public void CaretX_ArabicLine_FromTheRightEdgeToZero()
        => Assert.Equal(new[] { 30.0, 20.0, 10.0, 0.0 }, Carets(Rtl("\u0628\u0628\u0628")));

    [Fact]
    public void CaretX_InsideLamAlef_Half()
    {
        Assert.Equal(new[] { 10.0, 5.0, 0.0 }, Carets(Rtl("\u0644\u0627")));
        Assert.Equal(new[] { 20.0, 10.0, 5.0, 0.0 }, Carets(Rtl("\u0628\u0644\u0627")));
    }

    [Fact]
    public void CaretX_MixedLine()
        // Drawn: a b space reh alef dal. After the space the caret is at its left end, after "b" at the Latin word's right end.
        => Assert.Equal(new[] { 60.0, 50.0, 40.0, 30.0, 20.0, 10.0, 20.0 }, Carets(Rtl(Dar + " ab")));

    [Fact]
    public void CaretX_LeftToRightLine()
        // Drawn: a space alef dal.
        => Assert.Equal(new[] { 0.0, 10.0, 20.0, 30.0, 20.0 }, Carets(UixArabicText.Map("a \u062F\u0627", rtl: false)));

    [Fact]
    public void CaretX_SpaceTypedAtTheEnd_GoesOnToTheLeft()
    {
        UixVisualLine line = Rtl(Dar + " ");
        Assert.Equal(" " + UixArabicTextTests.DarShown, line.Text);
        Assert.Equal(new[] { 40.0, 30.0, 20.0, 10.0, 0.0 }, Carets(line));
        Assert.Equal(new[] { 10.0, 20.0, 30.0, 0.0 }, Carets(Rtl("ab ")));
    }

    [Fact]
    public void CaretX_MarksHaveNoWidth()
        // beh fatha beh.
        => Assert.Equal(new[] { 20.0, 10.0, 10.0, 0.0 }, Carets(Rtl("\u0628\u064E\u0628")));

    [Fact]
    public void CaretX_FormatCharacter_AtTheDrawnOneBeforeIt()
        // beh ZWNJ beh.
        => Assert.Equal(new[] { 20.0, 10.0, 10.0, 0.0 }, Carets(Rtl("\u0628\u200C\u0628")));

    // ---------- Hit test ----------

    [Theory]
    [InlineData("\u0628")]
    [InlineData("\u0628\u0628\u0628")]
    [InlineData("\u0645\u0631\u062D\u0628\u0627")]
    [InlineData("\u0628\u0644\u0627\u0645")]
    [InlineData("\u0644\u0627 \u0644\u0623")]
    [InlineData("\u062F\u0627\u0631 \u0648\u0627\u062F ")]
    public void PositionAt_IsTheInverseOfCaretX(string logical)
    {
        UixVisualLine line = Rtl(logical);
        for (int p = 0; p <= logical.Length; p++)
        {
            Assert.Equal(p, line.PositionAt(line.CaretX(p, Advance), Advance));
        }
    }

    [Fact]
    public void PositionAt_NearestPlace_AndOutside()
    {
        UixVisualLine line = Rtl("\u0628\u0628\u0628");
        Assert.Equal(0, line.PositionAt(1000, Advance));
        Assert.Equal(0, line.PositionAt(26, Advance));
        Assert.Equal(1, line.PositionAt(24, Advance));
        Assert.Equal(1, line.PositionAt(16, Advance));
        Assert.Equal(3, line.PositionAt(4, Advance));
        Assert.Equal(3, line.PositionAt(-1000, Advance));
    }

    [Fact]
    public void PositionAt_MixedLine()
    {
        UixVisualLine line = Rtl(Dar + " ab");
        Assert.Equal(4, line.PositionAt(1, Advance));
        Assert.Equal(5, line.PositionAt(9, Advance));
        Assert.Equal(6, line.PositionAt(19, Advance));
        Assert.Equal(4, line.PositionAt(21, Advance));
        Assert.Equal(3, line.PositionAt(29, Advance));
        Assert.Equal(0, line.PositionAt(59, Advance));
    }

    [Fact]
    public void PositionAt_AfterALetter_GoesBehindItsMarks()
    {
        // beh fatha beh, beh shadda fatha: never between a letter and its mark.
        Assert.Equal(2, Rtl("\u0628\u064E\u0628").PositionAt(10, Advance));
        Assert.Equal(3, Rtl("\u0628\u0651\u064E").PositionAt(0, Advance));
        Assert.Equal(0, Rtl("\u0628\u064E").PositionAt(10, Advance));
    }

    // ---------- Selection ----------

    [Fact]
    public void Spans_InsideArabic_One()
    {
        UixVisualLine line = Rtl(Dar + " ab");
        Assert.Equal(new[] { (30.0, 60.0) }, line.Spans(0, 3, Advance));
        Assert.Equal(new[] { (40.0, 50.0) }, line.Spans(1, 2, Advance));
        Assert.Equal(new[] { (0.0, 60.0) }, line.Spans(0, 6, Advance));
        Assert.Equal(new[] { (0.0, 60.0) }, line.Spans(-5, 100, Advance));
    }

    [Fact]
    public void Spans_AcrossTheDirectionChange_Two()
        // reh, space, "a".
        => Assert.Equal(new[] { (0.0, 10.0), (20.0, 40.0) }, Rtl(Dar + " ab").Spans(2, 5, Advance));

    [Fact]
    public void Spans_PartOfLamAlef()
    {
        UixVisualLine line = Rtl("\u0644\u0627");
        Assert.Equal(new[] { (5.0, 10.0) }, line.Spans(0, 1, Advance));
        Assert.Equal(new[] { (0.0, 5.0) }, line.Spans(1, 2, Advance));
    }

    [Fact]
    public void Spans_Nothing_Empty()
    {
        UixVisualLine line = Rtl(Dar);
        Assert.Empty(line.Spans(1, 1, Advance));
        Assert.Empty(line.Spans(2, 1, Advance));
        Assert.Empty(line.Spans(3, 9, Advance));
        // Only a mark.
        Assert.Empty(Rtl("\u0628\u064E").Spans(1, 2, Advance));
    }

    // ---------- Edges ----------

    [Fact]
    public void AnyPosition_NoException()
    {
        foreach (string logical in new[] { Dar, "\u0628\u0644\u064E\u0627 (a).", "\u200F", "\u064E", "\uD800", "ab" })
        {
            foreach (bool rtl in new[] { false, true })
            {
                UixVisualLine line = UixArabicText.Map(logical, rtl);
                double width = Advance(line.Text);
                foreach (int p in new[] { int.MinValue, -1, 0, 1, logical.Length, logical.Length + 1, int.MaxValue })
                {
                    Assert.InRange(line.CaretX(p, Advance), 0, width);
                    Assert.InRange(line.PositionAt(p, Advance), 0, logical.Length);
                    Assert.All(line.Spans(p, int.MaxValue, Advance), s => Assert.InRange(s.Right, s.Left, width));
                }
                Assert.Equal(line.CaretX(0, Advance), line.CaretX(-7, Advance));
                Assert.Equal(line.CaretX(logical.Length, Advance), line.CaretX(99, Advance));
            }
        }
    }

    [Fact]
    public void EmptyLine()
    {
        UixVisualLine line = Rtl("");
        Assert.Equal("", line.Text);
        Assert.Empty(line.Cells);
        Assert.Equal(0, line.CaretX(0, Advance));
        Assert.Equal(0, line.CaretX(5, Advance));
        Assert.Equal(0, line.PositionAt(12, Advance));
        Assert.Empty(line.Spans(0, 5, Advance));
    }

    [Fact]
    public void NullAdvance_Throws()
    {
        UixVisualLine line = Rtl(Dar);
        Assert.Throws<ArgumentNullException>(() => line.CaretX(0, null!));
        Assert.Throws<ArgumentNullException>(() => line.PositionAt(0, null!));
        Assert.Throws<ArgumentNullException>(() => line.Spans(0, 1, null!));
    }
}
