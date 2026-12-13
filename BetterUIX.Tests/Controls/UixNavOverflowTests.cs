using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// The nav list's overflow arrows (<see cref="UixNavOverflow"/>, class <c>nav.scroll</c>): shown only when the list does not fit, disabled
/// at their end, one entry per click aligned to entry tops, clamped; plus heading items (<see cref="UixTabItem.Heading"/>) never selectable.
/// </summary>
public class UixNavOverflowTests
{
    private const float Eps = 1e-3f;

    // Settings nav: 32 px items, 2 px gap -> 34 px pitch; 10 entries = 338 px in a 100 px viewport -> max offset 238.
    private const float Item = 32f;
    private const float Gap = 2f;
    private const float Viewport = 100f;
    private const float Content = 338f;
    private const float Max = Content - Viewport;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static float Step(float offset, int direction) => UixNavOverflow.Step(offset, direction, Item, Gap, Viewport, Content);

    // ---------- Constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(24f, UixNavOverflow.ArrowHeight);
        Assert.Equal(4f, UixNavOverflow.ArrowGap);
        Assert.Equal(16f, UixNavOverflow.IconSize);
        Assert.Equal(0.5f, UixNavOverflow.EndTolerance);
    }

    // ---------- Layout ----------

    [Theory]
    [InlineData(300f)]
    [InlineData(400f)]
    [InlineData(400.5f)] // within half a pixel still fits
    [InlineData(0f)]
    [InlineData(-50f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Layout_Fits_NoArrows_ViewportIsTheColumn(float content)
    {
        var column = new UixRect(10f, 20f, 184f, 400f);

        UixNavOverflowLayout l = UixNavOverflow.Layout(column, content);

        Assert.False(l.Scrolls);
        Assert.Equal(column, l.Viewport);
        Assert.Equal(default, l.Up);
        Assert.Equal(default, l.Down);
    }

    [Fact]
    public void Layout_Overflows_ArrowsAtTheEnds_ViewportBetween()
    {
        var column = new UixRect(10f, 20f, 184f, 400f);

        UixNavOverflowLayout l = UixNavOverflow.Layout(column, 401f);

        Assert.True(l.Scrolls);
        Assert.Equal(new UixRect(10f, 20f, 184f, 24f), l.Up);
        Assert.Equal(new UixRect(10f, 396f, 184f, 24f), l.Down);
        Assert.Equal(new UixRect(10f, 48f, 184f, 344f), l.Viewport); // 20 + 24 + 4 .. 396 - 4
    }

    [Fact]
    public void Layout_ShortColumn_ArrowsHalveIt_ViewportNeverNegative()
    {
        UixNavOverflowLayout l = UixNavOverflow.Layout(new UixRect(0f, 0f, 100f, 30f), 500f);

        Assert.True(l.Scrolls);
        Near(15f, l.Up.Height);
        Near(15f, l.Down.Height);
        Near(15f, l.Down.Y);
        Near(0f, l.Viewport.Height);
    }

    [Fact]
    public void Layout_ZeroHeightColumn_ZeroSizedParts()
    {
        UixNavOverflowLayout l = UixNavOverflow.Layout(new UixRect(0f, 0f, 100f, 0f), 50f);

        Assert.True(l.Scrolls);
        Near(0f, l.Up.Height);
        Near(0f, l.Down.Height);
        Assert.True(l.Viewport.Height >= 0f);
    }

    // ---------- CanStepUp / CanStepDown ----------

    [Theory]
    [InlineData(0f, false)]
    [InlineData(0.5f, false)] // within the end tolerance
    [InlineData(0.6f, true)]
    [InlineData(34f, true)]
    [InlineData(-10f, false)]
    [InlineData(float.NaN, false)]
    [InlineData(float.PositiveInfinity, false)]
    public void CanStepUp_DisabledAtTheTop(float offset, bool expected)
    {
        Assert.Equal(expected, UixNavOverflow.CanStepUp(offset));
    }

    [Theory]
    [InlineData(0f, true)]
    [InlineData(200f, true)]
    [InlineData(237.4f, true)]
    [InlineData(237.6f, false)] // within the end tolerance
    [InlineData(238f, false)]
    [InlineData(500f, false)]
    [InlineData(float.NaN, false)]
    [InlineData(float.NegativeInfinity, false)]
    public void CanStepDown_DisabledAtTheBottom(float offset, bool expected)
    {
        Assert.Equal(expected, UixNavOverflow.CanStepDown(offset, Viewport, Content));
    }

    [Fact]
    public void CanStep_ContentFits_NeitherArrowEnabled()
    {
        Assert.False(UixNavOverflow.CanStepUp(0f));
        Assert.False(UixNavOverflow.CanStepDown(0f, 400f, 300f));
        Assert.False(UixNavOverflow.CanStepDown(0f, 400f, float.NaN));
    }

    // ---------- Step ----------

    [Theory]
    [InlineData(0f, 34f)]
    [InlineData(34f, 68f)]
    [InlineData(68f, 102f)]
    [InlineData(50f, 68f)]    // mid-entry: to the next entry's top
    [InlineData(33.8f, 68f)]  // float noise just above an entry top counts as that entry
    [InlineData(34.3f, 68f)]
    [InlineData(220f, 238f)]  // clamped to the bottom
    [InlineData(238f, 238f)]
    public void Step_Down_ByOneEntry(float offset, float expected)
    {
        Near(expected, Step(offset, +1));
    }

    [Theory]
    [InlineData(34f, 0f)]
    [InlineData(68f, 34f)]
    [InlineData(50f, 34f)]    // mid-entry: first aligns to that entry's top
    [InlineData(34.3f, 0f)]   // float noise just below/above an entry top counts as that entry
    [InlineData(33.8f, 0f)]
    [InlineData(10f, 0f)]
    [InlineData(0f, 0f)]      // clamped to the top
    public void Step_Up_ByOneEntry(float offset, float expected)
    {
        Near(expected, Step(offset, -1));
    }

    [Fact]
    public void Step_FromTheBottom_UpAlignsToTheLastEntryTop()
    {
        // 238 = 7 x 34: the bottom is an entry top here, so one click goes up a whole entry.
        Near(204f, Step(Max, -1));
    }

    [Fact]
    public void Step_LargeDirection_StillOneEntry()
    {
        Near(34f, Step(0f, 5));
        Near(34f, Step(68f, -9));
    }

    [Fact]
    public void Step_RepeatedDown_ReachesTheBottomAndStays()
    {
        float offset = 0f;
        int clicks = 0;
        while (UixNavOverflow.CanStepDown(offset, Viewport, Content))
        {
            offset = Step(offset, +1);
            clicks++;
            Assert.True(clicks < 50);
        }
        Near(Max, offset);
        Assert.Equal(7, clicks);
        Near(Max, Step(offset, +1));
    }

    [Fact]
    public void Step_RepeatedUp_ReachesTheTop()
    {
        float offset = Max;
        int clicks = 0;
        while (UixNavOverflow.CanStepUp(offset))
        {
            offset = Step(offset, -1);
            clicks++;
            Assert.True(clicks < 50);
        }
        Near(0f, offset);
        Assert.Equal(7, clicks);
    }

    [Theory]
    [InlineData(-20f, 0f)]
    [InlineData(500f, 238f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f)]
    public void Step_NoDirection_ClampedOffsetUnchanged(float offset, float expected)
    {
        Near(expected, Step(offset, 0));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(-5f, 0f)]
    [InlineData(float.NaN, float.NaN)]
    public void Step_NoPitch_ClampedOffsetUnchanged(float item, float gap)
    {
        Near(50f, UixNavOverflow.Step(50f, +1, item, gap, Viewport, Content));
        Near(50f, UixNavOverflow.Step(50f, -1, item, gap, Viewport, Content));
    }

    [Fact]
    public void Step_ContentFits_StaysAtZero()
    {
        Near(0f, UixNavOverflow.Step(0f, +1, Item, Gap, 400f, 300f));
        Near(0f, UixNavOverflow.Step(0f, -1, Item, Gap, 400f, 300f));
    }

    [Fact]
    public void Step_OffsetPastTheEnd_ClampedFirst()
    {
        Near(Max, Step(1000f, +1));
        Near(0f, Step(-1000f, -1));
    }

    // ---------- Heading items ----------

    [Fact]
    public void TabItem_Defaults_Selectable_NotHeading()
    {
        var item = new UixTabItem("Graphics");
        Assert.False(item.Heading);
        Assert.True(item.Selectable);
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]  // a heading is never selectable
    [InlineData(false, true, false)]
    public void TabItem_Selectable_EnabledAndNotHeading(bool enabled, bool heading, bool expected)
    {
        Assert.Equal(expected, new UixTabItem("Mods", Enabled: enabled, Heading: heading).Selectable);
    }

    [Fact]
    public void TabItem_HeadingIsPartOfEquality()
    {
        Assert.NotEqual(new UixTabItem("Mods"), new UixTabItem("Mods", Heading: true));
        Assert.Equal(new UixTabItem("Mods", Heading: true), new UixTabItem("Mods", Heading: true));
    }
}
