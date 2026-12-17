using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixScrollAxes"/> (TODO-0436): which bars a two-axis scroll view shows (horizontal off = the vertical-only view, unchanged),
/// the bar tracks with / without the corner, the hit areas, the wheel axis and the visible length.
/// </summary>
public class UixScrollAxesTests
{
    private const float G = UixScrollView.Gutter;

    // ---------- Bars: horizontal off (the vertical-only view) ----------

    [Theory]
    [InlineData(500f, 300f, 200f, 100f)]
    [InlineData(50f, 80f, 200f, 100f)]
    [InlineData(500f, 50f, 200f, 100f)]   // wider than the viewport: still no horizontal bar
    [InlineData(10f, 100.4f, 200f, 100f)] // inside the half-pixel tolerance
    [InlineData(10f, 100.6f, 200f, 100f)]
    [InlineData(0f, 0f, 0f, 0f)]
    [InlineData(10f, 300f, -20f, -20f)]
    public void Bars_HorizontalOff_EqualsVerticalOnlyCanScroll_ExtentsUnchanged(float cw, float ch, float vw, float vh)
    {
        UixScrollBars bars = UixScrollAxes.Bars(cw, ch, vw, vh, horizontal: false);
        Assert.Equal(new UixScrollBars(UixScrollLogic.CanScroll(ch, vh), false, cw, ch), bars);
    }

    [Fact]
    public void Bars_HorizontalOff_IgnoresBarSpaces()
    {
        Assert.Equal(new UixScrollBars(true, false, 500f, 300f), UixScrollAxes.Bars(500f, 300f, 200f, 100f, false, 40f, 40f));
        Assert.Equal(new UixScrollBars(false, false, 0f, 0f), UixScrollAxes.Bars(float.NaN, float.NaN, 200f, 100f, false));
    }

    // ---------- Bars: horizontal on ----------

    [Fact]
    public void Bars_Fits_NoBars_ContentExtents()
    {
        Assert.Equal(new UixScrollBars(false, false, 150f, 80f), UixScrollAxes.Bars(150f, 80f, 200f, 100f, true));
    }

    [Fact]
    public void Bars_HorizontalOnly_HorizontalBarSpaceAddedBelow()
    {
        Assert.Equal(new UixScrollBars(false, true, 300f, 50f + G), UixScrollAxes.Bars(300f, 50f, 200f, 100f, true));
    }

    [Fact]
    public void Bars_VerticalOnly_VerticalBarSpaceAddedRight()
    {
        Assert.Equal(new UixScrollBars(true, false, 150f + G, 300f), UixScrollAxes.Bars(150f, 300f, 200f, 100f, true));
    }

    [Fact]
    public void Bars_Both()
    {
        Assert.Equal(new UixScrollBars(true, true, 300f + G, 300f + G), UixScrollAxes.Bars(300f, 300f, 200f, 100f, true));
    }

    [Fact]
    public void Bars_VerticalBarRoom_TipsHorizontalIntoScrolling()
    {
        // 195 fits 200 alone; the vertical bar's 12 make it 207.
        Assert.Equal(new UixScrollBars(false, false, 195f, 50f), UixScrollAxes.Bars(195f, 50f, 200f, 100f, true));
        Assert.Equal(new UixScrollBars(true, true, 195f + G, 300f + G), UixScrollAxes.Bars(195f, 300f, 200f, 100f, true));
    }

    [Fact]
    public void Bars_HorizontalBarRoom_TipsVerticalIntoScrolling()
    {
        // 95 fits 100 alone; the horizontal bar's 12 make it 107.
        Assert.Equal(new UixScrollBars(false, false, 150f, 95f), UixScrollAxes.Bars(150f, 95f, 200f, 100f, true));
        Assert.Equal(new UixScrollBars(true, true, 300f + G, 95f + G), UixScrollAxes.Bars(300f, 95f, 200f, 100f, true));
    }

    [Fact]
    public void Bars_BothJustFit_NoBarTipsTheOther()
    {
        // Neither overflows on its own: no bar shows, so no bar room is added (stable, like CSS overflow: auto).
        Assert.Equal(new UixScrollBars(false, false, 195f, 95f), UixScrollAxes.Bars(195f, 95f, 200f, 100f, true));
    }

    [Theory]
    [InlineData(200.4f, false)]
    [InlineData(200.6f, true)]
    public void Bars_HorizontalHalfPixelThreshold(float cw, bool expected)
    {
        Assert.Equal(expected, UixScrollAxes.Bars(cw, 50f, 200f, 100f, true).Horizontal);
    }

    [Theory]
    [InlineData(100.4f, false)]
    [InlineData(100.6f, true)]
    public void Bars_VerticalHalfPixelThreshold(float ch, bool expected)
    {
        Assert.Equal(expected, UixScrollAxes.Bars(50f, ch, 200f, 100f, true).Vertical);
    }

    [Theory]
    [InlineData(188.4f, false)] // + 12 = 200.4: within half a pixel
    [InlineData(188.6f, true)]  // + 12 = 200.6
    public void Bars_ThresholdIncludesTheOtherBarsRoom(float cw, bool expected)
    {
        Assert.Equal(expected, UixScrollAxes.Bars(cw, 300f, 200f, 100f, true).Horizontal);
    }

    [Fact]
    public void Bars_CustomBarSpaces()
    {
        Assert.Equal(new UixScrollBars(true, true, 300f + 5f, 300f + 7f), UixScrollAxes.Bars(300f, 300f, 200f, 100f, true, 5f, 7f));
        // No vertical bar space: 195 + 0 fits, the vertical bar does not tip the horizontal one.
        Assert.Equal(new UixScrollBars(true, false, 195f, 300f), UixScrollAxes.Bars(195f, 300f, 200f, 100f, true, 0f));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-1f)]
    [InlineData(-50f)]
    public void Bars_NaNOrNegativeBarSpaces_CountAsZero(float space)
    {
        Assert.Equal(new UixScrollBars(true, false, 195f, 300f), UixScrollAxes.Bars(195f, 300f, 200f, 100f, true, space, space));
        Assert.Equal(new UixScrollBars(false, true, 300f, 95f), UixScrollAxes.Bars(300f, 95f, 200f, 100f, true, space, space));
    }

    [Fact]
    public void Bars_NaNContent_CountsAsZero()
    {
        Assert.Equal(new UixScrollBars(false, false, 0f, 0f), UixScrollAxes.Bars(float.NaN, float.NaN, 200f, 100f, true));
        Assert.Equal(new UixScrollBars(true, false, 0f + G, 300f), UixScrollAxes.Bars(float.NaN, 300f, 200f, 100f, true));
        Assert.Equal(new UixScrollBars(false, true, 300f, 0f + G), UixScrollAxes.Bars(300f, float.NaN, 200f, 100f, true));
    }

    // ---------- Tracks ----------

    [Theory]
    [InlineData(100f, false, 96f)]  // minus the insets
    [InlineData(100f, true, 84f)]   // minus the corner too
    [InlineData(10f, true, 0f)]     // never negative
    [InlineData(3f, false, 0f)]
    [InlineData(float.NaN, false, 0f)]
    [InlineData(-40f, true, 0f)]
    public void VerticalTrack(float viewport, bool horizontalBar, float expected)
    {
        Assert.Equal(expected, UixScrollAxes.VerticalTrack(viewport, horizontalBar));
    }

    [Theory]
    [InlineData(200f, false, 196f)]
    [InlineData(200f, true, 184f)]
    [InlineData(10f, true, 0f)]
    [InlineData(3f, false, 0f)]
    [InlineData(float.NaN, true, 0f)]
    [InlineData(-40f, false, 0f)]
    public void HorizontalTrack(float viewport, bool verticalBar, float expected)
    {
        Assert.Equal(expected, UixScrollAxes.HorizontalTrack(viewport, verticalBar));
    }

    [Fact]
    public void Tracks_CustomGutterAndInset_NegativeGutterIgnored()
    {
        Assert.Equal(100f - 6f - 10f, UixScrollAxes.VerticalTrack(100f, true, 10f, 3f));
        Assert.Equal(200f - 6f - 10f, UixScrollAxes.HorizontalTrack(200f, true, 10f, 3f));
        Assert.Equal(96f, UixScrollAxes.VerticalTrack(100f, true, -5f));
        Assert.Equal(196f, UixScrollAxes.HorizontalTrack(200f, true, -5f));
    }

    // ---------- HitTest ----------

    private static readonly UixRect Viewport = new(10f, 20f, 200f, 100f); // right 210, bottom 120
    private static readonly UixScrollBars BothBars = new(true, true, 312f, 312f);
    private static readonly UixScrollBars VerticalBar = new(true, false, 212f, 300f);
    private static readonly UixScrollBars HorizontalBar = new(false, true, 300f, 62f);
    private static readonly UixScrollBars NoBars = new(false, false, 100f, 50f);

    public static IEnumerable<object[]> HitCases()
    {
        // Content.
        yield return new object[] { 100f, 50f, BothBars, UixScrollPart.None };
        yield return new object[] { 197.9f, 50f, BothBars, UixScrollPart.None };
        // Right strip (whether or not the vertical bar shows: the view checks that).
        yield return new object[] { 198f, 50f, BothBars, UixScrollPart.Vertical };
        yield return new object[] { 205f, 50f, VerticalBar, UixScrollPart.Vertical };
        yield return new object[] { 205f, 50f, NoBars, UixScrollPart.Vertical };
        yield return new object[] { 205f, 115f, VerticalBar, UixScrollPart.Vertical }; // no horizontal bar: no bottom strip, no corner
        // Bottom strip only while the horizontal bar shows.
        yield return new object[] { 100f, 108f, BothBars, UixScrollPart.Horizontal };
        yield return new object[] { 100f, 107.9f, BothBars, UixScrollPart.None };
        yield return new object[] { 100f, 115f, HorizontalBar, UixScrollPart.Horizontal };
        yield return new object[] { 100f, 115f, VerticalBar, UixScrollPart.None };
        yield return new object[] { 100f, 115f, NoBars, UixScrollPart.None };
        // Corner: only when both bars show.
        yield return new object[] { 205f, 115f, BothBars, UixScrollPart.Corner };
        yield return new object[] { 198f, 108f, BothBars, UixScrollPart.Corner };
        yield return new object[] { 209.9f, 119.9f, BothBars, UixScrollPart.Corner };
        // Outside the viewport (right / bottom edges exclusive).
        yield return new object[] { 5f, 50f, BothBars, UixScrollPart.None };
        yield return new object[] { 210f, 50f, BothBars, UixScrollPart.None };
        yield return new object[] { 100f, 120f, BothBars, UixScrollPart.None };
        yield return new object[] { 100f, 19f, BothBars, UixScrollPart.None };
        yield return new object[] { 215f, 125f, BothBars, UixScrollPart.None };
    }

    [Theory]
    [MemberData(nameof(HitCases))]
    public void HitTest(float x, float y, UixScrollBars bars, UixScrollPart expected)
    {
        Assert.Equal(expected, UixScrollAxes.HitTest(x, y, Viewport, bars, G));
    }

    /// <summary>
    /// Bottom-right with only the horizontal bar shown: no corner (that needs both bars), the point is on the horizontal bar's strip (its
    /// track runs to the right edge then: <see cref="UixScrollAxes.HorizontalTrack"/> without the corner). Same as the playground's
    /// scrollHitTest.
    /// </summary>
    [Theory]
    [InlineData(205f, 115f)]
    [InlineData(198f, 108f)]
    [InlineData(209.9f, 119.9f)]
    public void HitTest_BottomRight_NoVerticalBar_IsHorizontal(float x, float y)
    {
        Assert.Equal(UixScrollPart.Horizontal, UixScrollAxes.HitTest(x, y, Viewport, HorizontalBar, G));
    }

    [Fact]
    public void HitTest_NegativeGutter_NoStrips()
    {
        Assert.Equal(UixScrollPart.None, UixScrollAxes.HitTest(209f, 119f, Viewport, BothBars, -5f));
    }

    // ---------- WheelAxis ----------

    [Theory]
    // Horizontal off: vertical when it can, whatever shift and the horizontal flag say.
    [InlineData(false, false, false, false, UixScrollAxis.None)]
    [InlineData(false, false, true, false, UixScrollAxis.Vertical)]
    [InlineData(false, false, false, true, UixScrollAxis.None)]
    [InlineData(false, false, true, true, UixScrollAxis.Vertical)]
    [InlineData(true, false, false, false, UixScrollAxis.None)]
    [InlineData(true, false, true, false, UixScrollAxis.Vertical)]
    [InlineData(true, false, false, true, UixScrollAxis.None)]
    [InlineData(true, false, true, true, UixScrollAxis.Vertical)]
    // Horizontal on, plain wheel: vertical, horizontal when only that scrolls.
    [InlineData(false, true, false, false, UixScrollAxis.None)]
    [InlineData(false, true, true, false, UixScrollAxis.Vertical)]
    [InlineData(false, true, false, true, UixScrollAxis.Horizontal)]
    [InlineData(false, true, true, true, UixScrollAxis.Vertical)]
    // Horizontal on, shift: horizontal, vertical when only that scrolls.
    [InlineData(true, true, false, false, UixScrollAxis.None)]
    [InlineData(true, true, true, false, UixScrollAxis.Vertical)]
    [InlineData(true, true, false, true, UixScrollAxis.Horizontal)]
    [InlineData(true, true, true, true, UixScrollAxis.Horizontal)]
    public void WheelAxis(bool shift, bool horizontal, bool vertical, bool horizontalBar, UixScrollAxis expected)
    {
        Assert.Equal(expected, UixScrollAxes.WheelAxis(shift, horizontal, new UixScrollBars(vertical, horizontalBar, 0f, 0f)));
    }

    // ---------- VisibleLength ----------

    [Theory]
    [InlineData(100f, false, 12f, 100f)]
    [InlineData(100f, true, 12f, 88f)]
    [InlineData(5f, true, 12f, 0f)]          // never negative
    [InlineData(float.NaN, false, 12f, 0f)]
    [InlineData(100f, true, float.NaN, 100f)]
    [InlineData(100f, true, -5f, 100f)]
    [InlineData(-10f, false, 0f, 0f)]
    public void VisibleLength(float viewport, bool otherBar, float space, float expected)
    {
        Assert.Equal(expected, UixScrollAxes.VisibleLength(viewport, otherBar, space));
    }
}
