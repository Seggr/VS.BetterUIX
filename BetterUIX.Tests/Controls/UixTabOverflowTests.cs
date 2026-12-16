using System;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using Xunit;
using M = BetterUIX.Tests.Theme.MainMenuPlaygroundJsSyncTests;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// A horizontal tab strip's overflow arrows (<see cref="UixTabOverflow"/>, class <c>tabs.scroll</c>): shown only when the tabs do not
/// fit, disabled at their end, one tab per click snapped to the edge it scrolls towards, free wheel scrolling, a tab scrolled fully into
/// view (first tab to 0, last tab to the end so insets come along), clamped; plus the playground ports in <c>widgets/nav.js</c>.
/// </summary>
public class UixTabOverflowTests
{
    private const float Eps = 1e-3f;

    // Five 100-wide tabs back to back = 500 in a 250 viewport -> max offset 250.
    private static readonly float[] Starts = { 0f, 100f, 200f, 300f, 400f };
    private static readonly float[] Sizes = { 100f, 100f, 100f, 100f, 100f };
    private const float Viewport = 250f;
    private const float Content = 500f;
    private const float Max = Content - Viewport;

    // Pill track: a 4-unit inset before the first and after the last tab (content 508, max 258).
    private static readonly float[] InsetStarts = { 4f, 104f, 204f, 304f, 404f };
    private const float InsetContent = 508f;

    // A middle tab wider than the viewport: tabs 0..100, 100..400, 400..500 in a 150 viewport (max 350).
    private static readonly float[] WideStarts = { 0f, 100f, 400f };
    private static readonly float[] WideSizes = { 100f, 300f, 100f };
    private const float WideViewport = 150f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    private static float Step(float offset, int direction) => UixTabOverflow.Step(offset, direction, Starts, Sizes, Viewport, Content);

    private static float IntoView(float offset, int index) => UixTabOverflow.ScrollIntoView(offset, index, Starts, Sizes, Viewport, Content);

    // ---------- Constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(24f, UixTabOverflow.ArrowWidth);
        Assert.Equal(4f, UixTabOverflow.ArrowGap);
        Assert.Equal(16f, UixTabOverflow.IconSize);
        Assert.Equal(0.5f, UixTabOverflow.EndTolerance);
        Assert.Equal(48f, UixScrollLogic.WheelStep);
    }

    // ---------- Overflows ----------

    [Theory]
    [InlineData(500f, 250f, true)]
    [InlineData(250.6f, 250f, true)]
    [InlineData(250.5f, 250f, false)] // within half a unit still fits
    [InlineData(250f, 250f, false)]
    [InlineData(100f, 250f, false)]
    [InlineData(0f, 250f, false)]
    [InlineData(-50f, 250f, false)]
    [InlineData(float.NaN, 250f, false)]
    [InlineData(float.PositiveInfinity, 250f, false)] // non-finite content counts as 0
    [InlineData(500f, float.NaN, true)]                // non-finite / negative strip counts as 0
    [InlineData(500f, -10f, true)]
    [InlineData(0.4f, -10f, false)]
    [InlineData(0.6f, 0f, true)]
    public void Overflows(float content, float strip, bool expected)
    {
        Assert.Equal(expected, UixTabOverflow.Overflows(content, strip));
    }

    // ---------- Layout ----------

    [Theory]
    [InlineData(300f)]
    [InlineData(200f)]
    [InlineData(300.5f)] // within half a unit still fits
    [InlineData(0f)]
    [InlineData(-50f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Layout_Fits_NoArrows_ViewportIsTheStrip(float content)
    {
        var strip = new UixRect(10f, 20f, 300f, 28f);

        UixTabOverflowLayout l = UixTabOverflow.Layout(strip, content);

        Assert.False(l.Scrolls);
        Assert.Equal(strip, l.Viewport);
        Assert.Equal(default, l.Back);
        Assert.Equal(default, l.Forward);
    }

    [Fact]
    public void Layout_Overflows_ArrowAtEachEnd_GapToTheViewport()
    {
        UixTabOverflowLayout l = UixTabOverflow.Layout(new UixRect(10f, 20f, 300f, 28f), 500f);

        Assert.True(l.Scrolls);
        NearRect(new UixRect(10f, 20f, 24f, 28f), l.Back);
        NearRect(new UixRect(286f, 20f, 24f, 28f), l.Forward);
        // 300 - 2 x 24 - 2 x 4 = 244.
        NearRect(new UixRect(38f, 20f, 244f, 28f), l.Viewport);
        Near(UixTabOverflow.ArrowGap, l.Viewport.X - l.Back.Right);
        Near(UixTabOverflow.ArrowGap, l.Forward.X - l.Viewport.Right);
    }

    [Fact]
    public void Layout_JustOverTheTolerance_Scrolls()
    {
        Assert.True(UixTabOverflow.Layout(new UixRect(0f, 0f, 300f, 28f), 300.6f).Scrolls);
    }

    [Theory]
    [InlineData(56f, 24f, 0f)]  // exactly two arrows and two gaps: empty viewport
    [InlineData(57f, 24f, 1f)]
    [InlineData(50f, 24f, 0f)]  // narrower than arrows + gaps: viewport clamps at 0
    [InlineData(40f, 20f, 0f)]  // narrower than two full arrows: each arrow half the strip
    [InlineData(1f, 0.5f, 0f)]
    public void Layout_NarrowStrip_ArrowsShrink_ViewportNeverNegative(float width, float arrow, float viewport)
    {
        var strip = new UixRect(10f, 20f, width, 28f);

        UixTabOverflowLayout l = UixTabOverflow.Layout(strip, 500f);

        Assert.True(l.Scrolls);
        NearRect(new UixRect(10f, 20f, arrow, 28f), l.Back);
        NearRect(new UixRect(10f + width - arrow, 20f, arrow, 28f), l.Forward);
        Near(viewport, l.Viewport.Width);
        Assert.True(l.Viewport.Width >= 0f);
        Near(28f, l.Viewport.Height);
        Assert.True(l.Back.Right <= l.Forward.X + Eps, "arrows overlap");
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-30f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    public void Layout_ZeroOrBrokenStripWidth_ZeroSizedArrows_AllFinite(float width)
    {
        UixTabOverflowLayout l = UixTabOverflow.Layout(new UixRect(10f, 20f, width, 28f), 500f);

        Assert.True(l.Scrolls);
        Near(0f, l.Back.Width);
        Near(0f, l.Forward.Width);
        Near(0f, l.Viewport.Width);
        Near(10f, l.Back.X);
        Near(10f, l.Forward.X);
        foreach (UixRect r in new[] { l.Back, l.Viewport, l.Forward })
        {
            Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Width), $"{r}");
        }
    }

    [Theory]
    [InlineData(300f)]
    [InlineData(120.5f)]
    [InlineData(57f)]
    public void Layout_Invariants_InsideTheStrip_InOrder(float width)
    {
        var strip = new UixRect(-5f, 3f, width, 30f);

        UixTabOverflowLayout l = UixTabOverflow.Layout(strip, width * 3f);

        Assert.True(strip.Contains(l.Back));
        Assert.True(strip.Contains(l.Forward));
        Assert.True(strip.Contains(l.Viewport));
        Assert.True(l.Back.Right + UixTabOverflow.ArrowGap <= l.Viewport.X + Eps);
        Assert.True(l.Viewport.Right + UixTabOverflow.ArrowGap <= l.Forward.X + Eps);
        Near(strip.Right, l.Forward.Right);
    }

    // ---------- MaxOffset / Clamp ----------

    [Theory]
    [InlineData(500f, 250f, 250f)]
    [InlineData(250f, 250f, 0f)]
    [InlineData(200f, 250f, 0f)]
    [InlineData(500f, -10f, 500f)]   // negative viewport counts as 0
    [InlineData(500f, float.NaN, 500f)]
    [InlineData(float.NaN, 250f, 0f)]
    [InlineData(-100f, 250f, 0f)]
    public void MaxOffset(float content, float viewport, float expected)
    {
        Near(expected, UixTabOverflow.MaxOffset(content, viewport));
    }

    [Theory]
    [InlineData(100f, 100f)]
    [InlineData(0f, 0f)]
    [InlineData(-5f, 0f)]
    [InlineData(250f, 250f)]
    [InlineData(300f, 250f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f)]
    [InlineData(float.NegativeInfinity, 0f)]
    public void Clamp(float offset, float expected)
    {
        Near(expected, UixTabOverflow.Clamp(offset, Content, Viewport));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(50f)]
    [InlineData(float.NaN)]
    public void Clamp_Fits_AlwaysZero(float offset)
    {
        Near(0f, UixTabOverflow.Clamp(offset, 200f, Viewport));
    }

    // ---------- CanScrollBack / CanScrollForward ----------

    [Theory]
    [InlineData(0f, false)]
    [InlineData(0.5f, false)] // within the tolerance of the start
    [InlineData(0.6f, true)]
    [InlineData(100f, true)]
    [InlineData(Max, true)]
    [InlineData(-3f, false)]
    [InlineData(float.NaN, false)]
    [InlineData(float.PositiveInfinity, false)]
    [InlineData(float.NegativeInfinity, false)]
    public void CanScrollBack(float offset, bool expected)
    {
        Assert.Equal(expected, UixTabOverflow.CanScrollBack(offset));
    }

    [Theory]
    [InlineData(0f, true)]
    [InlineData(249.4f, true)]
    [InlineData(249.5f, false)] // within the tolerance of the end
    [InlineData(Max, false)]
    [InlineData(300f, false)]
    [InlineData(-10f, true)]
    [InlineData(float.NaN, false)]
    [InlineData(float.PositiveInfinity, false)]
    [InlineData(float.NegativeInfinity, false)]
    public void CanScrollForward(float offset, bool expected)
    {
        Assert.Equal(expected, UixTabOverflow.CanScrollForward(offset, Viewport, Content));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(10f)]
    public void CanScrollForward_Fits_Never(float offset)
    {
        Assert.False(UixTabOverflow.CanScrollForward(offset, Viewport, 200f));
        Assert.False(UixTabOverflow.CanScrollForward(offset, Viewport, 250.5f));
    }

    // ---------- Step ----------

    [Theory]
    [InlineData(0f, 50f)]     // tab 2 (200..300) right-aligned
    [InlineData(50f, 150f)]   // tab 3 right-aligned
    [InlineData(150f, Max)]   // the last tab: the end
    [InlineData(Max, Max)]    // at the end: stays
    [InlineData(49.4f, 50f)]  // tab 2 still cut off (300 > 299.4 + 0.5) -> tab 2
    [InlineData(49.6f, 150f)] // tab 2 counts as shown within the tolerance (300 <= 299.6 + 0.5) -> tab 3
    [InlineData(50.4f, 150f)]
    public void Step_Forward_AlignsTheNextTabsRightEdge(float offset, float expected)
    {
        Near(expected, Step(offset, 1));
    }

    [Theory]
    [InlineData(Max, 200f)]  // tab 2 left-aligned
    [InlineData(200f, 100f)]
    [InlineData(100f, 0f)]   // the first tab: the start
    [InlineData(0f, 0f)]     // at the start: stays
    [InlineData(150f, 100f)] // partly shown tab 1 is aligned
    [InlineData(100.4f, 0f)] // tab 1 counts as aligned within the tolerance -> tab 0
    public void Step_Back_AlignsThePreviousTabsLeftEdge(float offset, float expected)
    {
        Near(expected, Step(offset, -1));
    }

    [Fact]
    public void Step_ForwardThenBack_WalksEveryEdge()
    {
        float o = 0f;
        float[] forward = { 50f, 150f, Max, Max };
        foreach (float expected in forward)
        {
            o = Step(o, 1);
            Near(expected, o);
        }
        float[] back = { 200f, 100f, 0f, 0f };
        foreach (float expected in back)
        {
            o = Step(o, -1);
            Near(expected, o);
        }
    }

    [Theory]
    [InlineData(5, 50f)]
    [InlineData(int.MaxValue, 50f)]
    [InlineData(-7, 0f)]
    [InlineData(int.MinValue, 0f)]
    public void Step_DirectionMagnitudeIgnored_OnlySignCounts(int direction, float expected)
    {
        Near(expected, Step(direction > 0 ? 0f : 100f, direction));
    }

    [Theory]
    [InlineData(100f, 100f)]
    [InlineData(-20f, 0f)]
    [InlineData(999f, Max)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f)]
    public void Step_DirectionZero_ClampedOffsetUnchanged(float offset, float expected)
    {
        Near(expected, Step(offset, 0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Step_NoTabs_ClampedOffsetUnchanged(int direction)
    {
        Near(100f, UixTabOverflow.Step(100f, direction, Array.Empty<float>(), Array.Empty<float>(), Viewport, Content));
        Near(Max, UixTabOverflow.Step(999f, direction, Array.Empty<float>(), Sizes, Viewport, Content));
        Near(0f, UixTabOverflow.Step(float.NaN, direction, Starts, Array.Empty<float>(), Viewport, Content));
    }

    [Theory]
    [InlineData(float.NaN, 1, 50f)]
    [InlineData(float.NaN, -1, 0f)]
    [InlineData(-100f, 1, 50f)]
    [InlineData(1000f, -1, 200f)] // clamped to the end first
    [InlineData(float.PositiveInfinity, -1, 0f)] // infinite -> 0 -> nothing before the start
    public void Step_BrokenOrOutOfRangeOffset_ClampedFirst(float offset, int direction, float expected)
    {
        Near(expected, Step(offset, direction));
    }

    [Fact]
    public void Step_Fits_AlwaysZero()
    {
        Near(0f, UixTabOverflow.Step(0f, 1, new[] { 0f, 100f }, new[] { 100f, 100f }, Viewport, 200f));
        Near(0f, UixTabOverflow.Step(0f, -1, new[] { 0f, 100f }, new[] { 100f, 100f }, Viewport, 200f));
    }

    [Fact]
    public void Step_MismatchedLists_ShorterLengthCounts()
    {
        // Only tabs 0 and 1 count (the second list has two entries): nothing past the view end -> forward goes to the end;
        // back from the end aligns tab 1 (the last counted tab before the view start).
        float[] sizes = { 100f, 100f };
        Near(Max, UixTabOverflow.Step(0f, 1, Starts, sizes, Viewport, Content));
        Near(100f, UixTabOverflow.Step(Max, -1, Starts, sizes, Viewport, Content));
        Assert.Equal((0, 1), UixTabOverflow.VisibleRange(0f, Starts, sizes, Viewport));
        Assert.False(UixTabOverflow.IsFullyVisible(0f, 2, Starts, sizes, Viewport));
    }

    [Fact]
    public void Step_PillInsets_FirstTabGoesTo0_LastTabToMax()
    {
        const float max = InsetContent - Viewport; // 258
        // Forward from 0: tab 2 (204..304) right-aligned -> 54; from 154 (view end 404) tab 3 is shown -> tab 4 is the last: 258.
        Near(54f, UixTabOverflow.Step(0f, 1, InsetStarts, Sizes, Viewport, InsetContent));
        Near(max, UixTabOverflow.Step(154f, 1, InsetStarts, Sizes, Viewport, InsetContent));
        // Back from the end: tab 2 left-aligned at 204; from 104 (tab 1 aligned): the first tab -> 0, not 4 (the inset comes along).
        Near(204f, UixTabOverflow.Step(max, -1, InsetStarts, Sizes, Viewport, InsetContent));
        Near(0f, UixTabOverflow.Step(104f, -1, InsetStarts, Sizes, Viewport, InsetContent));
    }

    [Fact]
    public void Step_TabWiderThanViewport_RightEdgeForward_LeftEdgeBack()
    {
        const float max = 500f - WideViewport; // 350
        Near(250f, UixTabOverflow.Step(0f, 1, WideStarts, WideSizes, WideViewport, 500f));
        Near(max, UixTabOverflow.Step(250f, 1, WideStarts, WideSizes, WideViewport, 500f));
        Near(100f, UixTabOverflow.Step(max, -1, WideStarts, WideSizes, WideViewport, 500f));
        Near(0f, UixTabOverflow.Step(100f, -1, WideStarts, WideSizes, WideViewport, 500f));
    }

    [Fact]
    public void Step_EmptyViewport_StillMovesAndStaysClamped()
    {
        // Strip too narrow for the arrows (viewport 0): max = content; forward aligns the next tab's right edge with the left edge.
        Near(100f, UixTabOverflow.Step(0f, 1, Starts, Sizes, 0f, Content));
        Near(200f, UixTabOverflow.Step(100f, 1, Starts, Sizes, 0f, Content));
        Near(100f, UixTabOverflow.Step(200f, -1, Starts, Sizes, 0f, Content));
    }

    [Fact]
    public void Step_NaNTabEntries_TreatedAsZero_ResultFinite()
    {
        float[] starts = { 0f, float.NaN, 200f };
        float[] sizes = { 100f, float.NaN, 300f };
        float o = UixTabOverflow.Step(0f, 1, starts, sizes, Viewport, Content);
        Assert.True(float.IsFinite(o));
        Near(Max, o); // the last tab (200..500) is the first past the view end -> the end
        Assert.True(float.IsFinite(UixTabOverflow.Step(Max, -1, starts, sizes, Viewport, Content)));
    }

    [Fact]
    public void Step_NullLists_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixTabOverflow.Step(0f, 1, null!, Sizes, Viewport, Content));
        Assert.Throws<ArgumentNullException>(() => UixTabOverflow.Step(0f, 1, Starts, null!, Viewport, Content));
    }

    // ---------- ScrollIntoView ----------

    [Theory]
    [InlineData(200f, 0, 0f)]    // first tab: from 0
    [InlineData(0f, 4, Max)]     // last tab: to the end
    [InlineData(0f, 2, 50f)]     // right edge past the view: right-aligned
    [InlineData(100f, 2, 100f)]  // already fully visible: unchanged
    [InlineData(150f, 1, 100f)]  // left edge before the view: left-aligned
    [InlineData(Max, 3, Max)]    // visible at the end
    [InlineData(50f, 0, 0f)]
    public void ScrollIntoView(float offset, int index, float expected)
    {
        Near(expected, IntoView(offset, index));
    }

    [Theory]
    [InlineData(-1, 100f, 100f)]
    [InlineData(5, 100f, 100f)]
    [InlineData(int.MaxValue, 100f, 100f)]
    [InlineData(int.MinValue, 100f, 100f)]
    [InlineData(-1, 999f, Max)]
    [InlineData(5, float.NaN, 0f)]
    [InlineData(5, -40f, 0f)]
    public void ScrollIntoView_BadIndex_ClampedOffsetUnchanged(int index, float offset, float expected)
    {
        Near(expected, IntoView(offset, index));
    }

    [Theory]
    [InlineData(float.NaN, 2, 50f)]
    [InlineData(float.PositiveInfinity, 1, 0f)]
    [InlineData(-50f, 2, 50f)]
    [InlineData(1000f, 1, 100f)]
    public void ScrollIntoView_BrokenOrOutOfRangeOffset_ClampedFirst(float offset, int index, float expected)
    {
        Near(expected, IntoView(offset, index));
    }

    [Fact]
    public void ScrollIntoView_PillInsets_FirstTabFrom0_LastTabToTheContentEnd()
    {
        const float max = InsetContent - Viewport; // 258
        Near(0f, UixTabOverflow.ScrollIntoView(100f, 0, InsetStarts, Sizes, Viewport, InsetContent));
        Near(max, UixTabOverflow.ScrollIntoView(0f, 4, InsetStarts, Sizes, Viewport, InsetContent));
        // A middle tab keeps its own edges: tab 2 (204..304) right-aligned = 54.
        Near(54f, UixTabOverflow.ScrollIntoView(0f, 2, InsetStarts, Sizes, Viewport, InsetContent));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(300f)]
    [InlineData(200f)]
    public void ScrollIntoView_TabWiderThanViewport_AlignsItsLeftEdge(float offset)
    {
        Near(100f, UixTabOverflow.ScrollIntoView(offset, 1, WideStarts, WideSizes, WideViewport, 500f));
    }

    [Fact]
    public void ScrollIntoView_Fits_AlwaysZero()
    {
        Near(0f, UixTabOverflow.ScrollIntoView(0f, 1, new[] { 0f, 100f }, new[] { 100f, 100f }, Viewport, 200f));
        Near(0f, UixTabOverflow.ScrollIntoView(80f, 1, new[] { 0f, 100f }, new[] { 100f, 100f }, Viewport, 200f));
    }

    [Fact]
    public void ScrollIntoView_ThenFullyVisible()
    {
        for (int i = 0; i < Starts.Length; i++)
        {
            foreach (float from in new[] { 0f, 77f, 150f, Max })
            {
                float o = IntoView(from, i);
                Assert.True(UixTabOverflow.IsFullyVisible(o, i, Starts, Sizes, Viewport), $"tab {i} from {from}: offset {o}");
                Assert.InRange(o, 0f, Max);
            }
        }
    }

    [Fact]
    public void ScrollIntoView_NullLists_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixTabOverflow.ScrollIntoView(0f, 0, null!, Sizes, Viewport, Content));
        Assert.Throws<ArgumentNullException>(() => UixTabOverflow.ScrollIntoView(0f, 0, Starts, null!, Viewport, Content));
    }

    // ---------- Wheel ----------

    [Theory]
    [InlineData(0f, -1f, 48f)]   // wheel down: forward
    [InlineData(100f, 1f, 52f)]  // wheel up: back towards the first tab
    [InlineData(0f, 1f, 0f)]     // clamped at the start
    [InlineData(240f, -1f, Max)] // clamped at the end
    [InlineData(0f, -2.5f, 120f)]
    [InlineData(100f, 0f, 100f)]
    [InlineData(999f, 0f, Max)]
    [InlineData(float.NaN, -1f, 48f)] // a broken offset counts as 0
    [InlineData(float.PositiveInfinity, -1f, 48f)]
    [InlineData(100f, float.NaN, 100f)] // broken notches: no movement
    [InlineData(100f, float.PositiveInfinity, 0f)]
    [InlineData(100f, float.NegativeInfinity, Max)]
    public void Wheel(float offset, float notches, float expected)
    {
        Near(expected, UixTabOverflow.Wheel(offset, notches, Viewport, Content));
    }

    [Fact]
    public void Wheel_Fits_AlwaysZero()
    {
        Near(0f, UixTabOverflow.Wheel(0f, -3f, Viewport, 200f));
        Near(0f, UixTabOverflow.Wheel(30f, 3f, Viewport, 200f));
    }

    // ---------- VisibleRange ----------

    [Theory]
    [InlineData(0f, 0, 2)]
    [InlineData(50f, 0, 2)]
    [InlineData(100f, 1, 3)]
    [InlineData(100.4f, 1, 3)] // tab 0 only touches the left edge (within the tolerance)
    [InlineData(150f, 1, 3)]
    [InlineData(Max, 2, 4)]
    [InlineData(float.NaN, 0, 2)]
    [InlineData(float.PositiveInfinity, 0, 2)]
    public void VisibleRange(float offset, int first, int last)
    {
        Assert.Equal((first, last), UixTabOverflow.VisibleRange(offset, Starts, Sizes, Viewport));
    }

    [Fact]
    public void VisibleRange_TabTouchingTheRightEdgeOnly_NotCounted()
    {
        // Offset 50.3: view 50.3 .. 300.3; tab 3 starts at 300 (inside the right edge by 0.3 < 0.5) -> not visible.
        Assert.Equal((0, 2), UixTabOverflow.VisibleRange(50.3f, Starts, Sizes, Viewport));
    }

    [Fact]
    public void VisibleRange_NoTabs_MinusOne()
    {
        Assert.Equal((-1, -1), UixTabOverflow.VisibleRange(0f, Array.Empty<float>(), Array.Empty<float>(), Viewport));
        Assert.Equal((-1, -1), UixTabOverflow.VisibleRange(0f, Starts, Array.Empty<float>(), Viewport));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(100f, 0f)]
    [InlineData(100f, -10f)]
    [InlineData(200f, float.NaN)]
    public void VisibleRange_EmptyViewport_AtTabBoundary_MinusOne(float offset, float viewport)
    {
        Assert.Equal((-1, -1), UixTabOverflow.VisibleRange(offset, Starts, Sizes, viewport));
    }

    /// <summary>
    /// An empty viewport (width &lt;= 0 or non-finite) shows no tab, even when the offset lies inside a tab (150, inside tab 1):
    /// <see cref="UixTabOverflow.VisibleRange"/> returns (-1, -1) as its doc promises.
    /// </summary>
    [Theory]
    [InlineData(150f, 0f)]
    [InlineData(150f, -10f)]
    [InlineData(150f, float.NaN)]
    [InlineData(150f, float.PositiveInfinity)]
    [InlineData(150f, float.NegativeInfinity)]
    public void VisibleRange_EmptyViewport_InsideATab_MinusOne(float offset, float viewport)
    {
        Assert.Equal((-1, -1), UixTabOverflow.VisibleRange(offset, Starts, Sizes, viewport));
    }

    [Fact]
    public void VisibleRange_ScrolledPastTheContent_MinusOne()
    {
        Assert.Equal((-1, -1), UixTabOverflow.VisibleRange(800f, Starts, Sizes, Viewport));
    }

    [Fact]
    public void VisibleRange_NullLists_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixTabOverflow.VisibleRange(0f, null!, Sizes, Viewport));
        Assert.Throws<ArgumentNullException>(() => UixTabOverflow.VisibleRange(0f, Starts, null!, Viewport));
    }

    // ---------- IsFullyVisible ----------

    [Theory]
    [InlineData(0f, 0, true)]
    [InlineData(0f, 1, true)]
    [InlineData(0f, 2, false)]   // 200..300 past the view end 250
    [InlineData(50f, 2, true)]
    [InlineData(50f, 0, false)]  // 0 before the view start 50
    [InlineData(0.4f, 0, true)]  // within the tolerance
    [InlineData(49.6f, 2, true)] // 300 <= 299.6 + 0.5
    [InlineData(Max, 4, true)]
    [InlineData(float.NaN, 1, true)] // a broken offset counts as 0
    [InlineData(0f, -1, false)]
    [InlineData(0f, 5, false)]
    [InlineData(0f, int.MinValue, false)]
    public void IsFullyVisible(float offset, int index, bool expected)
    {
        Assert.Equal(expected, UixTabOverflow.IsFullyVisible(offset, index, Starts, Sizes, Viewport));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(100f)]
    [InlineData(250f)]
    public void IsFullyVisible_TabWiderThanViewport_Never(float offset)
    {
        Assert.False(UixTabOverflow.IsFullyVisible(offset, 1, WideStarts, WideSizes, WideViewport));
    }

    [Fact]
    public void IsFullyVisible_NullLists_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixTabOverflow.IsFullyVisible(0f, 0, null!, Sizes, Viewport));
        Assert.Throws<ArgumentNullException>(() => UixTabOverflow.IsFullyVisible(0f, 0, Starts, null!, Viewport));
    }

    // ---------- Playground ports (no JS engine: whitespace-normalised source checked) ----------

    private const string NavJs = "widgets/nav.js";

    /// <summary>tabOverflowStep mirrors <see cref="UixTabOverflow.Step"/>: TAB_OVERFLOW tolerance, clamp first, first-past-the-edge tab.</summary>
    [Fact]
    public void JsPort_TabOverflowStep_KeepsTheCSharpRules()
    {
        string body = M.ModuleFunctionBody(NavJs, "tabOverflowStep");
        M.AssertModuleContains(NavJs, "tabOverflowStep", body,
            "const tol = TAB_OVERFLOW.endTolerance;",
            "const max = Math.max(0, contentWidth - Math.max(0, viewportWidth));",
            "const current = Number.isFinite(offset) ? Math.min(Math.max(offset, 0), max) : 0;",
            "const count = Math.min(starts.length, sizes.length);",
            "if (!direction || !count) return current;",
            "if (end > current + viewportWidth + tol) return i === count - 1 ? max : Math.min(Math.max(end - viewportWidth, 0), max);",
            "if (starts[i] < current - tol) return i === 0 ? 0 : Math.min(Math.max(starts[i], 0), max);");
        Assert.Matches(@"(?m)^export\s+function\s+tabOverflowStep\s*\(\s*offset\s*,\s*direction\s*,\s*starts\s*,\s*sizes\s*,\s*viewportWidth\s*,\s*contentWidth\s*\)",
            M.ReadModule(NavJs));
    }

    /// <summary>tabOverflowScrollIntoView mirrors <see cref="UixTabOverflow.ScrollIntoView"/> (first tab from 0, last to the end, wide tab left-aligned).</summary>
    [Fact]
    public void JsPort_TabOverflowScrollIntoView_KeepsTheCSharpRules()
    {
        string body = M.ModuleFunctionBody(NavJs, "tabOverflowScrollIntoView");
        M.AssertModuleContains(NavJs, "tabOverflowScrollIntoView", body,
            "const current = Number.isFinite(offset) ? Math.min(Math.max(offset, 0), max) : 0;",
            "if (i < 0 || i >= count) return current;",
            "const start = i === 0 ? 0 : starts[i];",
            "const end = i === count - 1 ? Math.max(starts[i] + sizes[i], contentWidth) : starts[i] + sizes[i];",
            "if (start < o || end - start > viewportWidth) o = start;",
            "else if (end > o + viewportWidth) o = end - viewportWidth;",
            "return Math.min(Math.max(o, 0), max);");
    }

    [Fact]
    public void JsPort_NavJs_ImportsTabOverflowConsts()
    {
        Assert.Matches(@"import\s*\{[^}]*\bTAB_OVERFLOW\b[^}]*\}\s*from\s*'\.\./controls-consts\.js'", M.ReadModule(NavJs));
    }
    // ---------- TODO-0422: pill strips that overflow (track = the viewport between the arrows) ----------

    private static string Normalised(string file) => System.Text.RegularExpressions.Regex.Replace(M.ReadModule(file), @"\s+", " ");

    /// <summary>initTabOverflow counts the viewport's frame (a pill track's border) in the tabs' extent, like C# TrackInset.</summary>
    [Fact]
    public void JsPort_InitTabOverflow_CountsTheViewportFrame()
    {
        string src = Normalised(NavJs);
        Assert.Contains("const frame = () => viewport.offsetWidth - viewport.clientWidth;", src);
        Assert.Contains("root.classList.toggle('is-overflowing', content() + frame() > strip.clientWidth + tol);", src);
        Assert.DoesNotContain("content() > strip.clientWidth + tol", src);
        Assert.True(src.IndexOf("const frame = () =>", StringComparison.Ordinal) < src.IndexOf("content() + frame()", StringComparison.Ordinal));
    }

    /// <summary>widgets/index.js tags the overflowing pill strip's viewport (not its scrolling list) as tabs.track.</summary>
    [Fact]
    public void JsStyleTags_OverflowPillViewport_IsTabsTrack()
    {
        string src = Normalised("widgets/index.js");
        Assert.Contains(
            "['.uix-tabs--pill:not(.uix-tabs--overflow) .uix-tabs__list, .uix-tabs--pill.uix-tabs--overflow .uix-tabs__viewport', () => 'tabs.track'],",
            src);
        Assert.DoesNotContain("['.uix-tabs--pill .uix-tabs__list', () => 'tabs.track']", src);
    }

    /// <summary>views/navigation.js: overflowTabs takes a class argument and the view renders pill overflow demos.</summary>
    [Fact]
    public void JsView_Navigation_RendersPillOverflowDemo()
    {
        string src = Normalised("views/navigation.js");
        Assert.Contains("const overflowTabs = (items, panels, width, selected = 0, cls = '') =>", src);
        Assert.Contains("<div class=\"uix-tabs${cls ? ` ${cls}` : ''} uix-tabs--overflow\"", src);
        string[] pillLines = M.ReadModule("views/navigation.js").Split('\n')
            .Where(l => l.Contains("${overflowTabs(", StringComparison.Ordinal) && l.TrimEnd().EndsWith("380, 0, 'uix-tabs--pill')}", StringComparison.Ordinal))
            .ToArray();
        Assert.Equal(2, pillLines.Length);
        Assert.Contains(pillLines, l => l.TrimStart().StartsWith("${overflowTabs(characterTabs, characterTabs.map(", StringComparison.Ordinal));
        Assert.Contains(pillLines, l => l.TrimStart().StartsWith("${overflowTabs(characterTabs.slice(0, 3), ", StringComparison.Ordinal));
    }
}
