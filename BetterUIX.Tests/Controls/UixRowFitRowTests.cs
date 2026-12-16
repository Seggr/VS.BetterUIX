using System;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixRowFit.Row"/> (TODO-0421): a dialog button row grown to measured widths, fitted, then placed (left group packed from the
/// left, right group against the right edge, the middle centred with floor and kept a gap from both). Null required = the old fixed layout.
/// </summary>
public class UixRowFitRowTests
{
    private static readonly float[] Three = { 100f, 100f, 100f };

    private static void AssertRect(float x, float y, float w, float h, UixRect r)
    {
        Assert.Equal(x, r.X);
        Assert.Equal(y, r.Y);
        Assert.Equal(w, r.Width);
        Assert.Equal(h, r.Height);
    }

    [Fact]
    public void Row_NullRequired_IsTheOldFixedLayout()
    {
        UixRect[] r = UixRowFit.Row(Three, null, 1, 1, 10f, 5f, 400f, 30f, 8f);
        Assert.Equal(3, r.Length);
        AssertRect(10f, 5f, 100f, 30f, r[0]);
        AssertRect(10f + UixPixel.CenterUnscaled(400f, 100f), 5f, 100f, 30f, r[1]);
        AssertRect(10f + 400f - 100f, 5f, 100f, 30f, r[2]);
    }

    [Fact]
    public void Row_ZeroSmallOrEmptyRequired_EqualsNullRequired()
    {
        UixRect[] expected = UixRowFit.Row(Three, null, 1, 1, 10f, 5f, 400f, 30f, 8f);
        Assert.Equal(expected, UixRowFit.Row(Three, new[] { 0f, 0f, 0f }, 1, 1, 10f, 5f, 400f, 30f, 8f));
        Assert.Equal(expected, UixRowFit.Row(Three, new[] { 99.5f, 12f, 1f }, 1, 1, 10f, 5f, 400f, 30f, 8f));
        Assert.Equal(expected, UixRowFit.Row(Three, Array.Empty<float>(), 1, 1, 10f, 5f, 400f, 30f, 8f));
    }

    [Fact]
    public void Row_OddLeftover_CentresWithFloor()
    {
        Assert.Equal(149f, UixRowFit.Row(new[] { 101f }, null, 0, 0, 0f, 0f, 400f, 20f, 8f)[0].X); // floor(299 / 2)
    }

    [Fact]
    public void Row_LeftGroupPackedFromLeft_RightGroupAgainstRightEdge()
    {
        UixRect[] r = UixRowFit.Row(new[] { 120f, 140f, 140f }, null, 2, 1, 10f, 0f, 500f, 36f, 8f);
        Assert.Equal(10f, r[0].X);
        Assert.Equal(10f + 120f + 8f, r[1].X);
        Assert.Equal(510f - 140f, r[2].X);
        UixRect[] right = UixRowFit.Row(new[] { 50f, 60f }, null, 0, 2, 0f, 0f, 300f, 20f, 8f);
        Assert.Equal(300f - 60f, right[1].X);
        Assert.Equal(300f - 60f - 8f - 50f, right[0].X);
    }

    [Fact]
    public void Row_RequiredGrowsItems_Ceiled()
    {
        UixRect[] r = UixRowFit.Row(Three, new[] { 150.2f, 0f, 120f }, 1, 1, 10f, 0f, 400f, 30f, 8f);
        Assert.Equal(new[] { 151f, 100f, 120f }, r.Select(x => x.Width).ToArray());
        Assert.Equal(10f, r[0].X);
        Assert.Equal(410f - 120f, r[2].X);
    }

    [Fact]
    public void Row_MiddlePushedRight_KeepsGapFromLeftGroup()
    {
        // Centred would be 160; the left group ends at 10 + 151 + 8 = 169.
        UixRect[] r = UixRowFit.Row(Three, new[] { 151f, 0f, 0f }, 1, 1, 10f, 0f, 400f, 30f, 8f);
        Assert.Equal(169f, r[1].X);
        Assert.Equal(8f, r[1].X - r[0].Right);
    }

    [Fact]
    public void Row_MiddlePushedLeft_KeepsGapFromRightGroup()
    {
        // Right item 180 wide at 230; centred 160 would end at 260: pushed to 230 - 8 - 100 = 122.
        UixRect[] r = UixRowFit.Row(Three, new[] { 0f, 0f, 180f }, 1, 1, 10f, 0f, 400f, 30f, 8f);
        Assert.Equal(230f, r[2].X);
        Assert.Equal(122f, r[1].X);
        Assert.Equal(8f, r[2].X - r[1].Right);
    }

    [Fact]
    public void Row_MiddleGroupOfSeveral_CentredAsAGroup()
    {
        UixRect[] r = UixRowFit.Row(new[] { 50f, 60f, 70f, 50f }, null, 1, 1, 0f, 0f, 400f, 20f, 10f);
        Assert.Equal(MathF.Floor((400f - (60f + 10f + 70f)) / 2f), r[1].X);
        Assert.Equal(r[1].Right + 10f, r[2].X);
    }

    [Fact]
    public void Row_TooNarrow_SpareRoomSqueezedFirst_GapsKept()
    {
        UixRect[] r = UixRowFit.Row(Three, null, 1, 1, 10f, 0f, 200f, 30f, 8f);
        Assert.All(r, x => Assert.Equal(61f, x.Width)); // floor(100 - 116 / 3)
        Assert.Equal(10f, r[0].X);
        Assert.Equal(210f - 61f, r[2].X);
        Assert.True(r[1].X - r[0].Right >= 8f);
        Assert.True(r[2].X - r[1].Right >= 8f);
    }

    [Fact]
    public void Row_LastResort_BelowContent_StaysInsideRow()
    {
        UixRect[] r = UixRowFit.Row(Three, new[] { 150f, 150f, 150f }, 1, 1, 10f, 0f, 200f, 30f, 8f);
        Assert.All(r, x => Assert.True(x.Width < 150f && x.Width >= 0f, x.ToString()));
        Assert.All(r, x => Assert.True(x.X >= 10f && x.Right <= 210f, x.ToString()));
        Assert.True(r[1].X >= r[0].Right + 8f);
        Assert.True(r[2].X >= r[1].Right + 8f);
    }

    [Fact]
    public void Row_MiddleClampedBetweenGroups()
    {
        UixRect[] r = UixRowFit.Row(Three, new[] { 100f, 100f, 100f }, 1, 1, 0f, 0f, 250f, 20f, 8f);
        Assert.True(r[1].X >= r[0].Right + 8f - 1e-3f, $"{r[0]} / {r[1]}");
        Assert.True(r[1].Right + 8f <= r[2].X + 1e-3f, $"{r[1]} / {r[2]}");
    }

    [Theory]
    [InlineData(5, 5, new[] { 10f, 118f, 226f })]   // left clamped to 3, right to 0: all packed from the left
    [InlineData(-1, -3, new[] { 52f, 160f, 268f })] // both 0: the whole row centred
    [InlineData(0, 9, new[] { 94f, 202f, 310f })]   // right clamped to 3: all against the right edge
    [InlineData(2, 5, new[] { 10f, 118f, 310f })]   // right clamped to n - left = 1
    public void Row_CountsClamped_LeftFirst(int left, int right, float[] xs)
    {
        UixRect[] r = UixRowFit.Row(Three, null, left, right, 10f, 0f, 400f, 30f, 8f);
        Assert.Equal(xs, r.Select(x => x.X).ToArray());
    }

    [Fact]
    public void Row_NonFiniteInputs_Sanitised()
    {
        UixRect[] nanX = UixRowFit.Row(Three, null, 1, 1, float.NaN, 0f, 400f, 30f, 8f);
        Assert.Equal(0f, nanX[0].X);
        Assert.Equal(300f, nanX[2].X);

        foreach (float width in new[] { float.NaN, float.PositiveInfinity, -50f, 0f })
        {
            UixRect[] r = UixRowFit.Row(Three, null, 1, 1, 10f, 0f, width, 30f, 8f);
            Assert.All(r, x => Assert.Equal(0f, x.Width));
            Assert.All(r, x => Assert.True(float.IsFinite(x.X), x.ToString()));
        }

        Assert.All(UixRowFit.Row(Three, null, 1, 1, 10f, 0f, 400f, float.NaN, 8f), x => Assert.Equal(0f, x.Height));
        Assert.All(UixRowFit.Row(Three, null, 1, 1, 10f, 0f, 400f, -5f, 8f), x => Assert.Equal(0f, x.Height));

        UixRect[] nanGap = UixRowFit.Row(Three, null, 2, 0, 10f, 0f, 400f, 30f, float.NaN);
        Assert.Equal(new[] { 10f, 110f }, nanGap.Take(2).Select(x => x.X).ToArray()); // gap 0

        Assert.Equal(UixRowFit.Row(Three, null, 1, 1, 10f, 0f, 400f, 30f, 8f),
            UixRowFit.Row(Three, new[] { float.NaN, float.PositiveInfinity, -4f }, 1, 1, 10f, 0f, 400f, 30f, 8f));

        UixRect[] nanPref = UixRowFit.Row(new[] { float.NaN, 100f }, null, 1, 1, 0f, 0f, 400f, 30f, 8f);
        Assert.Equal(0f, nanPref[0].Width);
        Assert.Equal(300f, nanPref[1].X);
    }

    [Fact]
    public void Row_Empty_And_NullPreferred()
    {
        Assert.Empty(UixRowFit.Row(Array.Empty<float>(), null, 1, 1, 0f, 0f, 100f, 20f, 8f));
        Assert.Throws<ArgumentNullException>(() => UixRowFit.Row(null!, null, 1, 1, 0f, 0f, 100f, 20f, 8f));
    }

    [Fact]
    public void Row_YPassedThrough_OneRectPerItem()
    {
        UixRect[] r = UixRowFit.Row(new[] { 10f, 20f, 30f, 40f, 50f }, null, 2, 2, 0f, 42.5f, 400f, 30f, 4f);
        Assert.Equal(5, r.Length);
        Assert.All(r, x => Assert.Equal(42.5f, x.Y));
        Assert.Equal(new[] { 10f, 20f, 30f, 40f, 50f }, r.Select(x => x.Width).ToArray());
    }

    [Theory]
    [InlineData(300f, 0f, 0f)]
    [InlineData(0f, 300f, 0f)]
    [InlineData(0f, 0f, 300f)]
    [InlineData(500f, 500f, 500f)]
    [InlineData(130.7f, 99.1f, 211.9f)]
    [InlineData(1e9f, 0f, 1e9f)]
    public void Row_AnyRequired_InsideRow_GapsKept_WholeUnits(float a, float b, float c)
    {
        UixRect[] r = UixRowFit.Row(Three, new[] { a, b, c }, 1, 1, 10f, 0f, 360f, 30f, 8f);
        Assert.All(r, x => Assert.True(x.X >= 10f - 1e-3f && x.Right <= 370f + 1e-3f, x.ToString()));
        Assert.True(r[1].X - r[0].Right >= 8f - 1e-3f, $"{r[0]} / {r[1]}");
        Assert.True(r[2].X - r[1].Right >= 8f - 1e-3f, $"{r[1]} / {r[2]}");
        Assert.All(r, x => Assert.Equal(MathF.Floor(x.Width), x.Width));
    }
}
