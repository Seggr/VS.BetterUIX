using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixNpcDialogueLayoutTests
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 3)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    private static void AssertNear(double expected, double actual, double tolerance = 1e-3)
        => Assert.True(Math.Abs(expected - actual) <= tolerance, $"expected {expected}, actual {actual}");

    private static void AssertInside(float width, float height, IEnumerable<UixRect> rects)
    {
        var content = new UixRect(P, P, width - 2 * P, height - 2 * P);
        foreach (UixRect r in rects)
        {
            Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height), r.ToString());
            Assert.True(r.Width >= 0f && r.Height >= 0f, r.ToString());
            Assert.True(r.X >= content.X - 1e-3f && r.Right <= content.Right + 1e-3f, $"{r} outside {content}");
            Assert.True(r.Y >= Top - 1e-3f && r.Bottom <= content.Bottom + 1e-3f, $"{r} outside {content}");
        }
    }

    private static void AssertNoOverlaps(IEnumerable<UixRect> rects)
    {
        UixRect[] present = rects.Where(r => r.Width > 0f && r.Height > 0f).ToArray();
        for (int i = 0; i < present.Length; i++)
        {
            for (int j = i + 1; j < present.Length; j++)
            {
                Assert.False(present[i].Intersects(present[j]), $"{present[i]} overlaps {present[j]}");
            }
        }
    }

    private static IEnumerable<UixRect> TopLevelRects(UixNpcDialogueGeometry g)
        => new[] { g.Portrait, g.Name, g.Profession, g.Transcript, g.Scrollbar, g.Goodbye }.Concat(g.Answers);

    // ---------- Compute ----------

    [Fact]
    public void Compute_SixAnswers_ExactNumbers()
    {
        UixNpcDialogueGeometry g = UixNpcDialogueLayout.Compute(new float[] { 22, 22, 22, 22, 22, 44 }, 36f, 24f, 17f);
        Assert.Equal(810f, g.Width);
        Assert.Equal(578f, g.Height);
        AssertRect(new UixRect(10, 32, 160, 200), g.Portrait);
        AssertRect(new UixRect(10, 240, 160, 24), g.Name);
        AssertRect(new UixRect(10, 266, 160, 17), g.Profession);
        AssertRect(new UixRect(182, 32, 600, 292), g.Transcript);
        AssertRect(new UixRect(192, 40, 580, 276), g.Text);
        AssertRect(new UixRect(786, 32, 14, 292), g.Scrollbar);
        Assert.Equal(6, g.Answers.Count);
        float[] ys = { 334, 370, 406, 442, 478 };
        for (int i = 0; i < ys.Length; i++)
        {
            AssertRect(new UixRect(182, ys[i], 618, 32), g.Answers[i]);
        }
        AssertRect(new UixRect(182, 514, 618, 54), g.Answers[5]);
        AssertRect(new UixRect(10, 532, 160, 36), g.Goodbye);
    }

    [Fact]
    public void Compute_NoAnswersNoName_TranscriptFillsBody()
    {
        UixNpcDialogueGeometry g = UixNpcDialogueLayout.Compute(Array.Empty<float>(), 36f, 0f, 0f);
        Assert.Equal(810f, g.Width);
        Assert.Equal(578f, g.Height);
        Assert.Empty(g.Answers);
        Assert.Equal(536f, g.Transcript.Height);
        Assert.Equal(536f, g.Scrollbar.Height);
        Assert.Equal(0f, g.Name.Width);
        Assert.Equal(0f, g.Name.Height);
        Assert.Equal(0f, g.Profession.Width);
        Assert.Equal(0f, g.Profession.Height);
        AssertRect(new UixRect(10, 532, 160, 36), g.Goodbye);
    }

    [Fact]
    public void Compute_TwelveAnswers_WindowGrowsTranscriptAtMinimum()
    {
        float[] heights = Enumerable.Repeat(22f, 12).ToArray();
        UixNpcDialogueGeometry g = UixNpcDialogueLayout.Compute(heights, 36f, 24f, 17f);
        Assert.Equal(600f, g.Height);
        Assert.Equal(UixNpcDialogueLayout.MinTranscriptHeight, g.Transcript.Height);
        Assert.Equal(12, g.Answers.Count);
        Assert.Equal(g.Height - P, g.Answers[^1].Bottom, 3);
        AssertRect(new UixRect(10, 32 + 558 - 36, 160, 36), g.Goodbye);
    }

    [Fact]
    public void Compute_NaNAndNegativeHeights_CountAsZero()
    {
        UixNpcDialogueGeometry g = UixNpcDialogueLayout.Compute(new[] { float.NaN, -5f, float.PositiveInfinity }, float.NaN, -1f, float.NaN);
        Assert.Equal(0f, g.Name.Height);
        Assert.Equal(0f, g.Profession.Height);
        Assert.Equal(0f, g.Goodbye.Height);
        Assert.Equal(3, g.Answers.Count);
        // Answers fall back to one key cap line plus padding.
        Assert.All(g.Answers, a => Assert.Equal(32f, a.Height));
        Assert.Equal(578f, g.Height);
    }

    [Fact]
    public void Compute_NullList_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixNpcDialogueLayout.Compute(null!, 36f, 24f, 17f));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(6)]
    [InlineData(12)]
    public void Compute_Invariants(int count)
    {
        float[] heights = Enumerable.Range(0, count).Select(i => i % 3 == 2 ? 44f : 22f).ToArray();
        UixNpcDialogueGeometry g = UixNpcDialogueLayout.Compute(heights, 36f, 24f, 17f);
        AssertInside(g.Width, g.Height, TopLevelRects(g).Append(g.Text));
        AssertNoOverlaps(TopLevelRects(g));
        Assert.True(g.Transcript.Contains(g.Text));
        Assert.True(g.Transcript.Height >= UixNpcDialogueLayout.MinTranscriptHeight);
        for (int i = 1; i < g.Answers.Count; i++)
        {
            Assert.Equal(UixNpcDialogueLayout.AnswerGap, g.Answers[i].Y - g.Answers[i - 1].Bottom, 3);
        }
    }

    // ---------- PortraitColumnWidth / measured Goodbye (TODO-0430) ----------

    [Fact]
    public void PortraitMaxWidth_Is220()
    {
        Assert.Equal(220f, UixNpcDialogueLayout.PortraitMaxWidth);
    }

    [Theory]
    [InlineData(0f, 160f)]
    [InlineData(-20f, 160f)]
    [InlineData(float.NaN, 160f)]
    [InlineData(float.PositiveInfinity, 160f)]
    [InlineData(120f, 160f)]   // the design width is a minimum
    [InlineData(160f, 160f)]
    [InlineData(171.3f, 172f)] // rounded up
    [InlineData(220f, 220f)]
    [InlineData(400f, 220f)]   // capped: the label is ellipsized
    public void PortraitColumnWidth_GrownRoundedUpCapped(float goodbyeRequired, float expected)
    {
        Assert.Equal(expected, UixNpcDialogueLayout.PortraitColumnWidth(goodbyeRequired));
    }

    [Fact]
    public void Compute_GoodbyeRequired180_ColumnWidens_RightSideShiftsBy20()
    {
        float[] answers = { 22, 22, 22, 22, 22, 44 };
        UixNpcDialogueGeometry d = UixNpcDialogueLayout.Compute(answers, 36f, 24f, 17f);
        UixNpcDialogueGeometry g = UixNpcDialogueLayout.Compute(answers, 36f, 24f, 17f, goodbyeRequired: 180f);

        AssertRect(new UixRect(10, 32, 180, 200), g.Portrait);
        AssertRect(new UixRect(10, 240, 180, 24), g.Name);
        AssertRect(new UixRect(10, 266, 180, 17), g.Profession);
        AssertRect(new UixRect(10, 532, 180, 36), g.Goodbye);
        Assert.Equal(830f, g.Width);
        Assert.Equal(d.Height, g.Height);
        AssertRect(new UixRect(202, 32, 600, 292), g.Transcript);
        UixRect[] before = new[] { d.Transcript, d.Text, d.Scrollbar }.Concat(d.Answers).ToArray();
        UixRect[] after = new[] { g.Transcript, g.Text, g.Scrollbar }.Concat(g.Answers).ToArray();
        Assert.Equal(before.Length, after.Length);
        for (int i = 0; i < before.Length; i++)
        {
            AssertRect(new UixRect(before[i].X + 20f, before[i].Y, before[i].Width, before[i].Height), after[i]);
        }
        AssertInside(g.Width, g.Height, TopLevelRects(g).Append(g.Text));
        AssertNoOverlaps(TopLevelRects(g));
    }

    [Fact]
    public void Compute_GoodbyeRequired_NoNameOrProfession_EmptyRectsStayEmpty()
    {
        UixNpcDialogueGeometry g = UixNpcDialogueLayout.Compute(Array.Empty<float>(), 36f, 0f, 0f, goodbyeRequired: 200f);
        Assert.Equal(0f, g.Name.Width);
        Assert.Equal(0f, g.Profession.Width);
        Assert.Equal(200f, g.Portrait.Width);
        Assert.Equal(200f, g.Goodbye.Width);
        Assert.Equal(850f, g.Width);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(150f)]
    [InlineData(float.NaN)]
    public void Compute_GoodbyeRequiredAtOrBelowDesign_SameAsUnmeasured(float goodbyeRequired)
    {
        float[] answers = { 22, 44 };
        UixNpcDialogueGeometry d = UixNpcDialogueLayout.Compute(answers, 36f, 24f, 17f);
        UixNpcDialogueGeometry g = UixNpcDialogueLayout.Compute(answers, 36f, 24f, 17f, goodbyeRequired);
        Assert.Equal(d.Width, g.Width);
        Assert.Equal(d.Height, g.Height);
        Assert.Equal(TopLevelRects(d).ToArray(), TopLevelRects(g).ToArray());
    }

    // ---------- Answer sizes / parts ----------

    [Theory]
    [InlineData(0f, 36f, 32f)]
    [InlineData(float.NaN, 36f, 32f)]
    [InlineData(22f, 0f, 32f)]
    [InlineData(100f, 36f, 110f)]
    public void AnswerHeight_ExactNumbers(float textHeight, float controlHeight, float expected)
    {
        Assert.Equal(expected, UixNpcDialogueLayout.AnswerHeight(textHeight, controlHeight));
    }

    [Fact]
    public void AnswerWidths_ExactNumbers()
    {
        Assert.Equal(618f, UixNpcDialogueLayout.AnswerWidth);
        Assert.Equal(570f, UixNpcDialogueLayout.AnswerTextWidth);
    }

    [Fact]
    public void AnswerParts_ExactNumbers()
    {
        (UixRect cap, UixRect text) = UixNpcDialogueLayout.AnswerParts(new UixRect(182, 334, 618, 32), 20f);
        AssertRect(new UixRect(190, 339, 24, 22), cap);
        AssertRect(new UixRect(222, 340, 570, 21), text);
    }

    // ---------- Portrait ----------

    [Fact]
    public void Portrait_ExactNumbers()
    {
        var box = new UixRect(10, 32, 160, 200);
        UixEntityPortrait p = UixNpcDialogueLayout.Portrait(box, 1.85f);
        double size = 188.0 / 1.11;
        AssertNear(size, p.Size);
        AssertNear(90 - size, p.PosX);
        AssertNear(357.3333333 - 2 * size, p.PosY);
        AssertNear(18.5946, p.PosY);
    }

    [Theory]
    [InlineData(1.85f)]
    [InlineData(0.9f)]
    [InlineData(3.2f)]
    public void Portrait_Invariants(float entityHeight)
    {
        var box = new UixRect(10, 32, 160, 200);
        UixEntityPortrait p = UixNpcDialogueLayout.Portrait(box, entityHeight);
        AssertNear(box.CenterX, p.PosX + p.Size);
        float feet = p.PosY + 2f * p.Size;
        // Head top sits a 6 % margin (12) below the box top.
        AssertNear(44.0, feet - entityHeight * p.Size);
        // The visible 60 % reaches the box bottom.
        AssertNear(box.Bottom, feet - entityHeight * (1f - UixNpcDialogueLayout.PortraitVisibleFraction) * p.Size);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.PositiveInfinity)]
    public void Portrait_InvalidHeight_UsesDefault(float entityHeight)
    {
        var box = new UixRect(10, 32, 160, 200);
        Assert.Equal(UixNpcDialogueLayout.Portrait(box, UixNpcDialogueLayout.DefaultEntityHeight), UixNpcDialogueLayout.Portrait(box, entityHeight));
    }

    [Fact]
    public void Portrait_EmptyBox_SizeZero()
    {
        Assert.Equal(0f, UixNpcDialogueLayout.Portrait(new UixRect(10, 32, 0, 200), 1.85f).Size);
        Assert.Equal(0f, UixNpcDialogueLayout.Portrait(new UixRect(10, 32, 160, 0), 1.85f).Size);
        Assert.Equal(0f, UixNpcDialogueLayout.Portrait(new UixRect(10, 32, float.NaN, -5), 1.85f).Size);
    }

    // ---------- Keys ----------

    [Theory]
    [InlineData(0, "1")]
    [InlineData(7, "8")]
    [InlineData(8, "")]
    [InlineData(-1, "")]
    public void KeyCapText_ExactValues(int index, string expected)
    {
        Assert.Equal(expected, UixNpcDialogueLayout.KeyCapText(index));
    }

    [Theory]
    [InlineData(110, 0)]
    [InlineData(117, 7)]
    [InlineData(118, -1)]
    [InlineData(109, -1)]
    public void AnswerIndexOfKey_ExactValues(int keyCode, int expected)
    {
        Assert.Equal(expected, UixNpcDialogueLayout.AnswerIndexOfKey(keyCode));
    }

    [Fact]
    public void KeyCapText_RoundTripsWithAnswerIndexOfKey()
    {
        for (int i = 0; i < UixNpcDialogueLayout.MaxNumberedAnswers; i++)
        {
            Assert.Equal((i + 1).ToString(), UixNpcDialogueLayout.KeyCapText(UixNpcDialogueLayout.AnswerIndexOfKey(110 + i)));
        }
    }
}

public class UixDialogueAnswersTests
{
    private const UixDialoguePiece O = UixDialoguePiece.Other;
    private const UixDialoguePiece B = UixDialoguePiece.LineBreak;
    private const UixDialoguePiece L = UixDialoguePiece.Link;
    private const UixDialoguePiece C = UixDialoguePiece.ClickableLink;

    private static void AssertSplit(UixDialoguePiece[] pieces, int[] answers, int[] removed)
    {
        UixDialogueAnswerSplit split = UixDialogueAnswers.Split(pieces);
        Assert.Equal(answers, split.Answers);
        Assert.Equal(removed, split.Removed);
    }

    private static UixDialoguePiece[] Kept(UixDialoguePiece[] pieces)
    {
        UixDialogueAnswerSplit split = UixDialogueAnswers.Split(pieces);
        return pieces.Where((_, i) => !split.Removed.Contains(i)).ToArray();
    }

    // ---------- Split (hand-over cases) ----------

    [Fact]
    public void Split_TextThenAnswers_AnswersAndBreaksRemoved()
        => AssertSplit(new[] { O, B, C, B, C, B }, new[] { 2, 4 }, new[] { 1, 2, 3, 4, 5 });

    [Fact]
    public void Split_LeadingBreakAnswers_AllRemoved()
        => AssertSplit(new[] { B, C, B, C, B }, new[] { 1, 3 }, new[] { 0, 1, 2, 3, 4 });

    [Fact]
    public void Split_LinkMidSentence_StaysInText()
        => AssertSplit(new[] { O, C, O }, Array.Empty<int>(), Array.Empty<int>());

    [Fact]
    public void Split_SingleLink_IsAnswer()
        => AssertSplit(new[] { C }, new[] { 0 }, new[] { 0 });

    [Fact]
    public void Split_LinkFollowedByText_NotAnAnswer()
        => AssertSplit(new[] { C, O }, Array.Empty<int>(), Array.Empty<int>());

    [Fact]
    public void Split_AnswerNotAtTail_LeadingBreakKept()
        => AssertSplit(new[] { B, C, B, O }, new[] { 1 }, new[] { 1, 2 });

    [Fact]
    public void Split_NonClickableLink_NotAnAnswer()
        => AssertSplit(new[] { B, L, B }, Array.Empty<int>(), Array.Empty<int>());

    [Fact]
    public void Split_Empty_None()
        => AssertSplit(Array.Empty<UixDialoguePiece>(), Array.Empty<int>(), Array.Empty<int>());

    [Fact]
    public void Split_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixDialogueAnswers.Split(null!));
    }

    // ---------- Split (edge cases) ----------

    [Fact]
    public void Split_LinkMidSentenceThenAnswerLine_OnlyWholeLineLinkIsAnswer()
        => AssertSplit(new[] { O, C, O, B, C }, new[] { 4 }, new[] { 3, 4 });

    [Fact]
    public void Split_LinkAtLineStartFollowedByText_StaysInText()
        => AssertSplit(new[] { O, B, C, O, B }, Array.Empty<int>(), Array.Empty<int>());

    [Fact]
    public void Split_TextThenLinkAtLineEnd_StaysInText()
        => AssertSplit(new[] { B, O, C, B }, Array.Empty<int>(), Array.Empty<int>());

    [Fact]
    public void Split_TwoLinksOnOneLine_NeitherIsAnswer()
        => AssertSplit(new[] { B, C, C, B }, Array.Empty<int>(), Array.Empty<int>());

    [Fact]
    public void Split_TwoLinksWithTextBetweenOnOneLine_NeitherIsAnswer()
        => AssertSplit(new[] { B, C, O, C, B }, Array.Empty<int>(), Array.Empty<int>());

    [Fact]
    public void Split_LinksOnSameLineThenAnswerLine_OnlyAnswerLineExtracted()
        => AssertSplit(new[] { O, B, C, C, B, C, B }, new[] { 5 }, new[] { 4, 5, 6 });

    [Fact]
    public void Split_NoLinks_NothingRemoved()
        => AssertSplit(new[] { O, B, O, B, O }, Array.Empty<int>(), Array.Empty<int>());

    [Fact]
    public void Split_OnlyBreaks_NothingRemoved()
        => AssertSplit(new[] { B, B, B }, Array.Empty<int>(), Array.Empty<int>());

    [Fact]
    public void Split_ConsecutiveBreaksBeforeAnswers_OnlyLastBreakRemoved()
        => AssertSplit(new[] { O, B, B, C, B }, new[] { 3 }, new[] { 2, 3, 4 });

    [Fact]
    public void Split_AnswerWithoutTrailingBreakAtEnd_PrecedingBreakRemoved()
        => AssertSplit(new[] { O, B, C, B, C }, new[] { 2, 4 }, new[] { 1, 2, 3, 4 });

    [Fact]
    public void Split_NonLinkComponents_PreservedInOrder_AnswersAtTail()
    {
        UixDialoguePiece[] pieces = { O, B, O, B, C, B, C, B };
        AssertSplit(pieces, new[] { 4, 6 }, new[] { 3, 4, 5, 6, 7 });
        Assert.Equal(new[] { O, B, O }, Kept(pieces));
    }

    [Fact]
    public void Split_NonLinkComponents_PreservedInOrder_AnswersInMiddle()
    {
        UixDialoguePiece[] pieces = { O, B, C, B, O, L, O };
        AssertSplit(pieces, new[] { 2 }, new[] { 2, 3 });
        Assert.Equal(new[] { O, B, O, L, O }, Kept(pieces));
    }

    [Fact]
    public void Split_DisabledLinkLineKept_ClickableAnswersExtracted()
    {
        UixDialoguePiece[] pieces = { B, L, B, C, B };
        AssertSplit(pieces, new[] { 3 }, new[] { 2, 3, 4 });
        Assert.Equal(new[] { B, L }, Kept(pieces));
    }

    [Fact]
    public void Split_RemovedAscendingAndAnswersSubset()
    {
        UixDialoguePiece[] pieces = { O, B, C, B, O, B, C, B, C };
        UixDialogueAnswerSplit split = UixDialogueAnswers.Split(pieces);
        Assert.Equal(new[] { 2, 6, 8 }, split.Answers);
        Assert.Equal(split.Removed.OrderBy(i => i), split.Removed);
        Assert.Equal(split.Removed.Distinct().Count(), split.Removed.Count);
        Assert.All(split.Answers, a => Assert.Contains(a, split.Removed));
        Assert.All(split.Answers, a => Assert.Equal(C, pieces[a]));
    }

    // ---------- Label ----------

    [Theory]
    [InlineData("1. What's your name?", "What's your name?")]
    [InlineData("12.  x", "x")]
    [InlineData(" 3.Foo ", "Foo")]
    [InlineData("No number", "No number")]
    [InlineData("Answer 1. here", "Answer 1. here")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Label_StripsNumberPrefix(string? linkText, string expected)
    {
        Assert.Equal(expected, UixDialogueAnswers.Label(linkText));
    }
}
