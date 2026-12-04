using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixScrollLogicTests
{
    [Fact]
    public void Constants()
    {
        Assert.Equal(48f, UixScrollLogic.WheelStep);
        Assert.Equal(24f, UixScrollLogic.MinThumb);
        Assert.Equal(0.9f, UixScrollLogic.PageFraction);
    }

    [Theory]
    [InlineData(300f, 100f, 200f)]
    [InlineData(100f, 100f, 0f)]      // exactly fits
    [InlineData(50f, 100f, 0f)]       // content fits
    [InlineData(300f, -20f, 300f)]    // negative viewport = 0
    [InlineData(float.NaN, 100f, 0f)]
    [InlineData(300f, float.NaN, 300f)]
    [InlineData(-50f, 100f, 0f)]
    public void MaxOffset(float content, float viewport, float expected)
    {
        Assert.Equal(expected, UixScrollLogic.MaxOffset(content, viewport));
    }

    [Theory]
    [InlineData(300f, 100f, true)]
    [InlineData(100.4f, 100f, false)]  // half-pixel tolerance
    [InlineData(100.6f, 100f, true)]
    [InlineData(80f, 100f, false)]
    [InlineData(float.NaN, 100f, false)]
    public void CanScroll(float content, float viewport, bool expected)
    {
        Assert.Equal(expected, UixScrollLogic.CanScroll(content, viewport));
    }

    [Theory]
    [InlineData(50f, 50f)]
    [InlineData(-10f, 0f)]
    [InlineData(500f, 200f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 200f)]
    [InlineData(float.NegativeInfinity, 0f)]
    public void Clamp(float offset, float expected)
    {
        Assert.Equal(expected, UixScrollLogic.Clamp(offset, 300f, 100f));
    }

    [Fact]
    public void Clamp_ContentFits_AlwaysZero()
    {
        Assert.Equal(0f, UixScrollLogic.Clamp(40f, 80f, 100f));
    }

    [Theory]
    [InlineData(100f, 400f, 100f, 25f)]   // proportional
    [InlineData(100f, 1000f, 100f, 24f)]  // 10 -> min thumb
    [InlineData(100f, 50f, 80f, 80f)]     // content fits -> whole track
    [InlineData(100f, 100f, 80f, 80f)]
    [InlineData(100f, 0f, 80f, 80f)]
    [InlineData(100f, 1000f, 0f, 0f)]     // zero track
    [InlineData(100f, 1000f, -5f, 0f)]
    [InlineData(100f, 1000f, 10f, 10f)]   // min thumb longer than track -> track
    [InlineData(100f, 1000f, float.NaN, 0f)]
    [InlineData(float.NaN, 1000f, 100f, 24f)] // NaN viewport = 0 -> min thumb
    [InlineData(100f, float.NaN, 80f, 80f)]   // NaN content = 0 -> fits
    public void ThumbLength(float viewport, float content, float track, float expected)
    {
        Assert.Equal(expected, UixScrollLogic.ThumbLength(viewport, content, track));
    }

    [Fact]
    public void ThumbLength_CustomAndNegativeMinThumb()
    {
        Assert.Equal(40f, UixScrollLogic.ThumbLength(100f, 1000f, 100f, minThumb: 40f));
        Assert.Equal(10f, UixScrollLogic.ThumbLength(100f, 1000f, 100f, minThumb: -5f));
    }

    [Fact]
    public void ThumbStart_ProportionalToOffset()
    {
        // content 300, viewport 100 -> max 200; track 100, thumb 20 -> range 80.
        Assert.Equal(0f, UixScrollLogic.ThumbStart(0f, 300f, 100f, 100f, 20f));
        Assert.Equal(40f, UixScrollLogic.ThumbStart(100f, 300f, 100f, 100f, 20f));
        Assert.Equal(80f, UixScrollLogic.ThumbStart(200f, 300f, 100f, 100f, 20f));
        Assert.Equal(80f, UixScrollLogic.ThumbStart(999f, 300f, 100f, 100f, 20f));   // clamped
        Assert.Equal(0f, UixScrollLogic.ThumbStart(-50f, 300f, 100f, 100f, 20f));
        Assert.Equal(0f, UixScrollLogic.ThumbStart(float.NaN, 300f, 100f, 100f, 20f));
    }

    [Fact]
    public void ThumbStart_ContentFitsOrNoRange_IsZero()
    {
        Assert.Equal(0f, UixScrollLogic.ThumbStart(10f, 80f, 100f, 100f, 100f));
        Assert.Equal(0f, UixScrollLogic.ThumbStart(100f, 300f, 100f, 20f, 20f));  // thumb fills the track
        Assert.Equal(0f, UixScrollLogic.ThumbStart(100f, 300f, 100f, 0f, 0f));    // zero track
        Assert.Equal(0f, UixScrollLogic.ThumbStart(100f, 300f, 100f, 10f, 24f));  // thumb longer than track
    }

    [Fact]
    public void OffsetForThumb_InverseAndClamped()
    {
        Assert.Equal(100f, UixScrollLogic.OffsetForThumb(40f, 300f, 100f, 100f, 20f));
        Assert.Equal(0f, UixScrollLogic.OffsetForThumb(-30f, 300f, 100f, 100f, 20f));
        Assert.Equal(200f, UixScrollLogic.OffsetForThumb(500f, 300f, 100f, 100f, 20f));
        Assert.Equal(0f, UixScrollLogic.OffsetForThumb(float.NaN, 300f, 100f, 100f, 20f));
        Assert.Equal(0f, UixScrollLogic.OffsetForThumb(40f, 80f, 100f, 100f, 100f)); // fits
        Assert.Equal(0f, UixScrollLogic.OffsetForThumb(40f, 300f, 100f, 0f, 0f));    // zero track
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(1f)]
    [InlineData(37.5f)]
    [InlineData(123.25f)]
    [InlineData(1900f)]
    public void ThumbStart_OffsetForThumb_RoundTrip(float offset)
    {
        const float content = 2000f, viewport = 100f, track = 96f;
        float thumb = UixScrollLogic.ThumbLength(viewport, content, track);
        float start = UixScrollLogic.ThumbStart(offset, content, viewport, track, thumb);
        Assert.Equal(offset, UixScrollLogic.OffsetForThumb(start, content, viewport, track, thumb), 2);
        // And the other direction.
        float back = UixScrollLogic.ThumbStart(UixScrollLogic.OffsetForThumb(start, content, viewport, track, thumb), content, viewport, track, thumb);
        Assert.Equal(start, back, 3);
    }

    [Fact]
    public void Wheel_PositiveNotchesScrollTowardsTop()
    {
        Assert.Equal(52f, UixScrollLogic.Wheel(100f, 1f, 300f, 100f));
        Assert.Equal(148f, UixScrollLogic.Wheel(100f, -1f, 300f, 100f));
        Assert.Equal(76f, UixScrollLogic.Wheel(100f, 0.5f, 300f, 100f));
    }

    [Fact]
    public void Wheel_ClampsAndIgnoresNaN()
    {
        Assert.Equal(0f, UixScrollLogic.Wheel(10f, 3f, 300f, 100f));
        Assert.Equal(200f, UixScrollLogic.Wheel(190f, -3f, 300f, 100f));
        Assert.Equal(100f, UixScrollLogic.Wheel(100f, float.NaN, 300f, 100f));
        Assert.Equal(0f, UixScrollLogic.Wheel(0f, -5f, 80f, 100f)); // content fits
        Assert.Equal(90f, UixScrollLogic.Wheel(100f, 1f, 300f, 100f, step: 10f));
    }

    [Theory]
    [InlineData(100f, 1, 190f)]
    [InlineData(100f, -1, 10f)]
    [InlineData(100f, 0, 100f)]
    [InlineData(100f, 7, 190f)]   // only the sign counts
    [InlineData(0f, -1, 0f)]
    [InlineData(150f, 1, 200f)]
    public void Page(float offset, int direction, float expected)
    {
        Assert.Equal(expected, UixScrollLogic.Page(offset, direction, 300f, 100f), 3);
    }

    [Theory]
    [InlineData(5f, -1)]
    [InlineData(10f, 0)]     // thumb start
    [InlineData(29.9f, 0)]
    [InlineData(30f, 1)]     // thumb end (exclusive)
    [InlineData(80f, 1)]
    public void TrackPageDirection(float pointer, int expected)
    {
        Assert.Equal(expected, UixScrollLogic.TrackPageDirection(pointer, 10f, 20f));
    }

    // EnsureVisible: viewport 100, content 1000, current offset 100 (showing 100..200).
    [Theory]
    [InlineData(120f, 20f, 100f)]   // already visible -> unchanged
    [InlineData(100f, 100f, 100f)]  // exactly fills
    [InlineData(50f, 20f, 50f)]     // above -> align top
    [InlineData(250f, 20f, 170f)]   // below -> align bottom
    [InlineData(190f, 20f, 110f)]   // partly below
    [InlineData(90f, 20f, 90f)]     // partly above
    [InlineData(300f, 150f, 300f)]  // taller than the viewport -> top
    [InlineData(150f, 150f, 150f)]  // taller, starts inside -> top
    [InlineData(990f, 40f, 900f)]   // clamped to max offset
    public void EnsureVisible(float itemTop, float itemHeight, float expected)
    {
        Assert.Equal(expected, UixScrollLogic.EnsureVisible(100f, itemTop, itemHeight, 100f, 1000f));
    }

    [Fact]
    public void EnsureVisible_NaNAndNegatives()
    {
        Assert.Equal(0f, UixScrollLogic.EnsureVisible(float.NaN, 20f, 20f, 100f, 1000f));
        Assert.Equal(0f, UixScrollLogic.EnsureVisible(100f, float.NaN, 20f, 100f, 1000f));   // top NaN -> 0 -> above
        Assert.Equal(100f, UixScrollLogic.EnsureVisible(100f, 150f, -10f, 100f, 1000f));   // negative height = 0
        Assert.Equal(0f, UixScrollLogic.EnsureVisible(100f, 150f, 20f, 100f, 80f));        // content fits
    }
}

public class UixDragLogicTests
{
    [Fact]
    public void Constants()
    {
        Assert.Equal(80f, UixDragLogic.KeepVisibleX);
        Assert.Equal(48f, UixDragLogic.KeepVisibleY);
    }

    [Fact]
    public void Clamp_InsideIsUnchanged()
    {
        Assert.Equal((100f, 200f), UixDragLogic.Clamp(100f, 200f, 400f, 1000f, 800f));
    }

    [Fact]
    public void Clamp_KeepsEightyPixelsHorizontally()
    {
        // width 400 -> minX = -400 + 80; maxX = 1000 - 80.
        Assert.Equal(-320f, UixDragLogic.Clamp(-1000f, 0f, 400f, 1000f, 800f).X);
        Assert.Equal(920f, UixDragLogic.Clamp(2000f, 0f, 400f, 1000f, 800f).X);
    }

    [Fact]
    public void Clamp_TopNeverLeavesAndTitleBarKeepsFortyEight()
    {
        Assert.Equal(0f, UixDragLogic.Clamp(0f, -50f, 400f, 1000f, 800f).Y);
        Assert.Equal(752f, UixDragLogic.Clamp(0f, 5000f, 400f, 1000f, 800f).Y);
    }

    [Fact]
    public void Clamp_NaNBecomesZero()
    {
        Assert.Equal((0f, 0f), UixDragLogic.Clamp(float.NaN, float.NaN, 400f, 1000f, 800f));
    }

    [Fact]
    public void Clamp_CustomKeep()
    {
        Assert.Equal((-390f, 790f), UixDragLogic.Clamp(-5000f, 5000f, 400f, 1000f, 800f, keepX: 10f, keepY: 10f));
        Assert.Equal(990f, UixDragLogic.Clamp(5000f, 0f, 400f, 1000f, 800f, keepX: 10f, keepY: 10f).X);
    }

    [Fact]
    public void Clamp_NarrowContainer_DoesNotThrowAndMinWins()
    {
        // Container narrower than keepX: range is minX (-400 + 80 = -320) .. containerWidth - keepX (50 - 80 = -30).
        Assert.Equal(-30f, UixDragLogic.Clamp(500f, 0f, 400f, 50f, 30f).X);
        Assert.Equal(-320f, UixDragLogic.Clamp(-5000f, 0f, 400f, 50f, 30f).X);
        // A box narrower than keepX in a narrow container: minX (70) > containerWidth - keepX (-30) -> pinned at minX.
        Assert.Equal(70f, UixDragLogic.Clamp(500f, 0f, 10f, 50f, 30f).X);
        Assert.Equal(70f, UixDragLogic.Clamp(-500f, 0f, 10f, 50f, 30f).X);
        // Container shorter than keepY: maxY clamps at 0, top stays at 0.
        Assert.Equal(0f, UixDragLogic.Clamp(0f, 100f, 400f, 50f, 30f).Y);
    }

    [Fact]
    public void Center_CentredAndSlightlyAbove()
    {
        // free space x: 600 / 2 = 300; y: 480 / 2.4 = 200.
        (float x, float y) = UixDragLogic.Center(400f, 320f, 1000f, 800f);
        Assert.Equal(300f, x);
        Assert.Equal(200f, y, 3);
    }

    [Fact]
    public void Center_AtLeastMargin()
    {
        Assert.Equal((8f, 8f), UixDragLogic.Center(1200f, 900f, 1000f, 800f));
        Assert.Equal((20f, 20f), UixDragLogic.Center(1000f, 800f, 1000f, 800f, margin: 20f));
        Assert.Equal((0f, 0f), UixDragLogic.Center(1000f, 800f, 1000f, 800f, margin: 0f));
    }
}
