using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>The batch 6e chat geometry helpers (<see cref="UixChatLayout"/>); exact numbers from the hand-over.</summary>
public class UixChatLayoutTests
{
    private static readonly float[] TwoTabs = { 50f, 60f };

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 3)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_700x200_ExactNumbers()
    {
        UixChatGeometry g = UixChatLayout.Compute(700f, 200f);
        Assert.Equal(725f, g.Width);
        Assert.Equal(264f, g.Height);
        AssertRect(new UixRect(0, 0, 725, 24), g.Tabs);
        AssertRect(new UixRect(0, 24, 725, 240), g.Panel);
        AssertRect(new UixRect(6, 28, 700, 200), g.History);
        AssertRect(new UixRect(709, 28, 10, 200), g.Scrollbar);
        AssertRect(new UixRect(6, 232, 713, 28), g.Input);
        Assert.Equal(136f, g.HistoryBottomOffset);
    }

    [Fact]
    public void Compute_460x120_ExactNumbers()
    {
        UixChatGeometry g = UixChatLayout.Compute(460f, 120f);
        Assert.Equal(485f, g.Width);
        Assert.Equal(184f, g.Height);
        AssertRect(new UixRect(6, 152, 473, 28), g.Input);
        Assert.Equal(136f, g.HistoryBottomOffset);
    }

    [Fact]
    public void Compute_NaNAndNegative_ClampToZero()
    {
        UixChatGeometry g = UixChatLayout.Compute(float.NaN, -5f);
        Assert.Equal(25f, g.Width);
        Assert.Equal(64f, g.Height);
        AssertRect(new UixRect(6, 28, 0, 0), g.History);
        AssertRect(new UixRect(9, 28, 10, 0), g.Scrollbar);
        AssertRect(new UixRect(6, 32, 13, 28), g.Input);
        AssertRect(new UixRect(0, 24, 25, 40), g.Panel);
        Assert.Equal(136f, g.HistoryBottomOffset);
    }

    // ---------- Chip lane / input text / chip ----------

    [Theory]
    [InlineData(60f, 713f, 72f)]
    [InlineData(0f, 713f, 0f)]
    [InlineData(float.NaN, 713f, 0f)]
    [InlineData(400f, 713f, 249.55f)]
    [InlineData(60f, float.NaN, 0f)]
    public void ChipLane_ExactNumbers(float label, float inputWidth, float expected)
    {
        Assert.Equal(expected, UixChatLayout.ChipLane(label, inputWidth), 3);
    }

    [Fact]
    public void InputText_WithLane()
    {
        AssertRect(new UixRect(12, 232, 623, 28), UixChatLayout.InputText(new UixRect(6, 232, 713, 28), 72f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(float.NaN)]
    public void InputText_NoLane_FullWidth(float lane)
    {
        AssertRect(new UixRect(12, 232, 701, 28), UixChatLayout.InputText(new UixRect(6, 232, 713, 28), lane));
    }

    [Fact]
    public void InputText_TooNarrow_WidthZero()
    {
        Assert.Equal(0f, UixChatLayout.InputText(new UixRect(6, 232, 10, 28), 72f).Width);
    }

    [Fact]
    public void Chip_Scale1_LabelFits()
    {
        AssertRect(new UixRect(661, 237, 52, 18), UixChatLayout.Chip(new UixRect(6, 232, 713, 28), 40f, 72f, 1f));
    }

    [Fact]
    public void Chip_LabelWiderThanLane_ClampedToLane()
    {
        AssertRect(new UixRect(641, 237, 72, 18), UixChatLayout.Chip(new UixRect(6, 232, 713, 28), 100f, 72f, 1f));
    }

    [Fact]
    public void Chip_NoLabel_Empty()
    {
        AssertRect(new UixRect(713, 237, 0, 18), UixChatLayout.Chip(new UixRect(6, 232, 713, 28), 0f, 72f, 1f));
    }

    [Fact]
    public void Chip_Scale2()
    {
        AssertRect(new UixRect(124, 2, 64, 36), UixChatLayout.Chip(new UixRect(0, 0, 200, 40), 40f, 72f, 2f));
    }

    [Fact]
    public void Chip_ScaleNaN_IsScale1()
    {
        UixRect chrome = new(6, 232, 713, 28);
        AssertRect(UixChatLayout.Chip(chrome, 40f, 72f, 1f), UixChatLayout.Chip(chrome, 40f, 72f, float.NaN));
    }

    [Fact]
    public void Chip_ShortChrome_HeightClampedToChrome()
    {
        UixRect r = UixChatLayout.Chip(new UixRect(6, 232, 713, 10), 40f, 72f, 1f);
        Assert.Equal(10f, r.Height);
        Assert.Equal(232f, r.Y);
    }

    // ---------- Tab strip ----------

    [Fact]
    public void TabsTotalWidth_ExactNumber()
    {
        Assert.Equal(118f, UixChatLayout.TabsTotalWidth(TwoTabs, 4f));
    }

    [Theory]
    [InlineData(118f, 100f, 4f, 22f)]
    [InlineData(118f, 200f, 4f, 0f)]
    public void TabsMaxScroll_ExactNumbers(float total, float inner, float spacing, float expected)
    {
        Assert.Equal(expected, UixChatLayout.TabsMaxScroll(total, inner, spacing));
    }

    [Theory]
    [InlineData(5f, true)]
    [InlineData(4f, false)]
    public void ShowLeftArrow(float scroll, bool expected)
    {
        Assert.Equal(expected, UixChatLayout.ShowLeftArrow(scroll, 4f));
    }

    [Theory]
    [InlineData(17f, true)]
    [InlineData(18f, false)]
    public void ShowRightArrow(float scroll, bool expected)
    {
        Assert.Equal(expected, UixChatLayout.ShowRightArrow(scroll, 22f, 4f));
    }

    [Theory]
    [InlineData(24f, 11f)]
    [InlineData(3f, 0f)]
    [InlineData(1f, 0f)]
    [InlineData(float.NaN, 0f)]
    public void ArrowWidth_ExactNumbers(float innerHeight, float expected)
    {
        Assert.Equal(expected, UixChatLayout.ArrowWidth(innerHeight));
    }

    [Theory]
    [InlineData(0, 0f, 4f)]
    [InlineData(1, 0f, 58f)]
    [InlineData(2, 0f, 122f)]
    [InlineData(5, 0f, 122f)]
    [InlineData(-1, 0f, 4f)]
    [InlineData(1, 10f, 48f)]
    public void TabX_ExactNumbers(int index, float scroll, float expected)
    {
        Assert.Equal(expected, UixChatLayout.TabX(TwoTabs, index, 4f, scroll));
    }

    [Theory]
    [InlineData(10f, 5f, 0)]
    [InlineData(56f, 5f, -1)]
    [InlineData(60f, 5f, 1)]
    [InlineData(10f, 0f, -1)]
    [InlineData(200f, 5f, -1)]
    public void HitTab_NoScroll(float x, float y, int expected)
    {
        Assert.Equal(expected, UixChatLayout.HitTab(TwoTabs, 4f, 0f, 200f, 24f, x, y));
    }

    [Theory]
    [InlineData(5f, 5f, -1)]
    [InlineData(20f, 5f, 0)]
    public void HitTab_Scrolled_LeftArrowBlocks(float x, float y, int expected)
    {
        Assert.Equal(expected, UixChatLayout.HitTab(TwoTabs, 4f, 30f, 100f, 24f, x, y));
    }

    [Fact]
    public void TabHelpers_NullList_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixChatLayout.TabsTotalWidth(null!, 4f));
        Assert.Throws<ArgumentNullException>(() => UixChatLayout.TabX(null!, 0, 4f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixChatLayout.HitTab(null!, 4f, 0f, 200f, 24f, 10f, 5f));
    }

    // ---------- Unread dot ----------

    [Fact]
    public void UnreadDot_Scale1()
    {
        AssertRect(new UixRect(41, 3, 6, 6), UixChatLayout.UnreadDot(new UixRect(0, 0, 50, 24), 1f));
    }

    [Fact]
    public void UnreadDot_Scale2()
    {
        AssertRect(new UixRect(82, 6, 12, 12), UixChatLayout.UnreadDot(new UixRect(0, 0, 100, 48), 2f));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(0f)]
    public void UnreadDot_InvalidScale_IsScale1(float scale)
    {
        AssertRect(new UixRect(41, 3, 6, 6), UixChatLayout.UnreadDot(new UixRect(0, 0, 50, 24), scale));
    }
}
