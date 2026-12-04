using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Rendering;

public class UixRectTests
{
    private static readonly UixRect A = new(10f, 20f, 100f, 50f);   // 10..110 x 20..70

    [Fact]
    public void Edges()
    {
        Assert.Equal(110f, A.Right);
        Assert.Equal(70f, A.Bottom);
        Assert.Equal(60f, A.CenterX);
        Assert.Equal(45f, A.CenterY);
    }

    [Theory]
    [InlineData(50f, 30f, 10f, 10f, true)]      // inside
    [InlineData(0f, 0f, 20f, 30f, true)]        // overlaps top-left corner
    [InlineData(100f, 60f, 50f, 50f, true)]     // overlaps bottom-right corner
    [InlineData(0f, 0f, 500f, 500f, true)]      // covers
    [InlineData(110f, 20f, 10f, 10f, false)]    // touches right edge
    [InlineData(0f, 20f, 10f, 10f, false)]      // touches left edge
    [InlineData(10f, 70f, 10f, 10f, false)]     // touches bottom edge
    [InlineData(10f, 10f, 10f, 10f, false)]     // touches top edge
    [InlineData(200f, 200f, 10f, 10f, false)]   // far away
    public void Intersects(float x, float y, float w, float h, bool expected)
    {
        var other = new UixRect(x, y, w, h);
        Assert.Equal(expected, A.Intersects(other));
        Assert.Equal(expected, other.Intersects(A));   // symmetric
    }

    [Theory]
    [InlineData(10f, 20f, 100f, 50f, true)]     // itself (edges included)
    [InlineData(20f, 30f, 10f, 10f, true)]
    [InlineData(10f, 20f, 0f, 0f, true)]        // empty at the corner
    [InlineData(100f, 60f, 10f, 10f, true)]     // flush with right / bottom
    [InlineData(100f, 60f, 11f, 10f, false)]    // one pixel out on the right
    [InlineData(9f, 20f, 10f, 10f, false)]
    [InlineData(0f, 0f, 500f, 500f, false)]     // bigger
    public void Contains(float x, float y, float w, float h, bool expected)
    {
        Assert.Equal(expected, A.Contains(new UixRect(x, y, w, h)));
    }

    [Fact]
    public void Intersect_Overlap()
    {
        Assert.Equal(new UixRect(100f, 60f, 10f, 10f), A.Intersect(new UixRect(100f, 60f, 50f, 50f)));
        Assert.Equal(new UixRect(10f, 20f, 10f, 10f), A.Intersect(new UixRect(0f, 0f, 20f, 30f)));
    }

    [Fact]
    public void Intersect_IsSymmetric()
    {
        var b = new UixRect(50f, 0f, 200f, 40f);
        Assert.Equal(A.Intersect(b), b.Intersect(A));
        Assert.Equal(new UixRect(50f, 20f, 60f, 20f), A.Intersect(b));
    }

    [Fact]
    public void Intersect_ContainedReturnsInner()
    {
        var inner = new UixRect(20f, 30f, 10f, 10f);
        Assert.Equal(inner, A.Intersect(inner));
        Assert.Equal(A, A.Intersect(new UixRect(-100f, -100f, 1000f, 1000f)));
    }

    [Fact]
    public void Intersect_DisjointHasZeroSize()
    {
        UixRect r = A.Intersect(new UixRect(200f, 300f, 10f, 10f));
        Assert.Equal(0f, r.Width);
        Assert.Equal(0f, r.Height);
        UixRect touching = A.Intersect(new UixRect(110f, 20f, 10f, 10f));
        Assert.Equal(0f, touching.Width);
        Assert.Equal(10f, touching.Height);
        Assert.False(A.Intersects(new UixRect(110f, 20f, 10f, 10f)));
    }

    [Fact]
    public void InflateAndOffset()
    {
        Assert.Equal(new UixRect(8f, 18f, 104f, 54f), A.Inflate(2f));
        Assert.Equal(new UixRect(15f, 17f, 100f, 50f), A.Offset(5f, -3f));
    }
}
