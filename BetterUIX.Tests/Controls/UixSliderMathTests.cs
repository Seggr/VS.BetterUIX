using System;
using System.Globalization;
using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixSliderMathTests
{
    [Theory]
    [InlineData(0.1, 1)]
    [InlineData(5.0, 0)]
    [InlineData(1.0, 0)]
    [InlineData(0.25, 2)]
    [InlineData(0.001, 3)]
    [InlineData(2.5, 1)]
    public void Decimals_Double(double step, int expected)
    {
        Assert.Equal(expected, UixSliderMath.Decimals(step));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Decimals_Double_InvalidStepIsZero(double step)
    {
        Assert.Equal(0, UixSliderMath.Decimals(step));
    }

    [Theory]
    [InlineData(0.1f, 1)]
    [InlineData(0.05f, 2)]
    [InlineData(0.01f, 2)]
    [InlineData(2.5f, 1)]
    [InlineData(5f, 0)]
    [InlineData(0.3f, 1)]
    public void Decimals_Float_UsesFloatPrecision(float step, int expected)
    {
        Assert.Equal(expected, UixSliderMath.Decimals(step));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Decimals_Float_InvalidStepIsZero(float step)
    {
        Assert.Equal(0, UixSliderMath.Decimals(step));
    }

    [Fact]
    public void Decimals_HugeStepDoesNotThrow()
    {
        // Steps beyond decimal's range (~7.9e28) have no fractional part.
        Assert.Equal(0, UixSliderMath.Decimals(1e30));
        Assert.Equal(0, UixSliderMath.Decimals(float.MaxValue));
    }

    [Theory]
    [InlineData(7f, 0f, 100f, 5f, 5f)]
    [InlineData(8f, 0f, 100f, 5f, 10f)]
    [InlineData(3.4f, 0f, 10f, 1f, 3f)]
    [InlineData(3.6f, 0f, 10f, 1f, 4f)]
    [InlineData(5f, 1f, 20f, 3f, 4f)]   // grid anchored at min: 1, 4, 7, ...
    [InlineData(6f, 1f, 20f, 3f, 7f)]
    public void Snap_ToStepGridAnchoredAtMin(float value, float min, float max, float step, float expected)
    {
        Assert.Equal(expected, UixSliderMath.Snap(value, min, max, step));
    }

    [Theory]
    [InlineData(150f, 0f, 100f, 5f, 100f)]
    [InlineData(-10f, 0f, 100f, 5f, 0f)]
    [InlineData(99f, 0f, 98f, 5f, 98f)] // grid point 100 lies beyond max -> clamped
    public void Snap_ClampsToRange(float value, float min, float max, float step, float expected)
    {
        Assert.Equal(expected, UixSliderMath.Snap(value, min, max, step));
    }

    [Fact]
    public void Snap_RoundsToStepDecimals_NoFloatDrift()
    {
        Assert.Equal(0.3f, UixSliderMath.Snap(0.1f + 0.2f, 0f, 1f, 0.1f));
        Assert.Equal(0.7f, UixSliderMath.Snap(0.68f, 0f, 1f, 0.1f));
        Assert.Equal(1.25f, UixSliderMath.Snap(1.26f, 0f, 2f, 0.05f));
    }

    [Theory]
    [InlineData(-7.3f, -10f, 10f, 0.5f, -7.5f)]
    [InlineData(-0.2f, -10f, 10f, 1f, 0f)]
    [InlineData(0.1f, -0.25f, 1f, 0.5f, 0.25f)]  // fractional negative anchor: grid -0.25, 0.25, 0.75
    [InlineData(0.6f, -0.25f, 1f, 0.5f, 0.75f)]
    public void Snap_NegativeMin(float value, float min, float max, float step, float expected)
    {
        Assert.Equal(expected, UixSliderMath.Snap(value, min, max, step));
    }

    [Theory]
    [InlineData(2.5f, 0f, 100f, 5f, 5f)]     // half -> up
    [InlineData(7.5f, 0f, 100f, 5f, 10f)]    // half -> up (not banker's 5)
    [InlineData(-2.5f, -10f, 10f, 5f, 0f)]   // grid -10,-5,0: (-2.5+10)/5 = 1.5 -> 2 -> 0
    public void Snap_HalvesRoundUpLikeJsMathRound(float value, float min, float max, float step, float expected)
    {
        float result = UixSliderMath.Snap(value, min, max, step);
        Assert.Equal(expected, result);
        if (expected == 0f)
        {
            Assert.False(float.IsNegative(result), "expected +0, got -0");
        }
    }

    [Fact]
    public void Snap_SwappedBoundsNaNAndNonPositiveStep()
    {
        Assert.Equal(100f, UixSliderMath.Snap(150f, 100f, 0f, 5f));
        Assert.Equal(2f, UixSliderMath.Snap(float.NaN, 2f, 10f, 1f));
        Assert.Equal(3.33f, UixSliderMath.Snap(3.33f, 0f, 10f, 0f));
        Assert.Equal(10f, UixSliderMath.Snap(12f, 0f, 10f, -1f));
    }

    [Theory]
    [InlineData(25f, 0f, 100f, 0.25f)]
    [InlineData(150f, 0f, 100f, 1f)]
    [InlineData(-5f, 0f, 100f, 0f)]
    [InlineData(0f, -10f, 10f, 0.5f)]
    [InlineData(5f, 5f, 5f, 0f)]
    [InlineData(5f, 10f, 0f, 0f)]
    public void Fraction(float value, float min, float max, float expected)
    {
        Assert.Equal(expected, UixSliderMath.Fraction(value, min, max), 5);
    }

    [Theory]
    [InlineData(0.25f, 0f, 100f, 25f)]
    [InlineData(2f, 0f, 100f, 100f)]
    [InlineData(-1f, 0f, 100f, 0f)]
    [InlineData(0.5f, -10f, 10f, 0f)]
    public void ValueAt(float fraction, float min, float max, float expected)
    {
        Assert.Equal(expected, UixSliderMath.ValueAt(fraction, min, max), 5);
    }

    [Theory]
    [InlineData(0f, 19f)]
    [InlineData(0.5f, 60f)]
    [InlineData(1f, 101f)]
    [InlineData(2f, 101f)]
    [InlineData(-1f, 19f)]
    public void ThumbCenter_StaysInsideTrack(float fraction, float expected)
    {
        // left 10, width 100, thumb 18: centres span [19, 101].
        Assert.Equal(expected, UixSliderMath.ThumbCenter(fraction, 10f, 100f, 18f), 5);
    }

    [Fact]
    public void ThumbCenter_ThumbWiderThanTrack_PinsToStart()
    {
        Assert.Equal(19f, UixSliderMath.ThumbCenter(1f, 10f, 10f, 18f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.1f)]
    [InlineData(0.25f)]
    [InlineData(0.5f)]
    [InlineData(0.9f)]
    [InlineData(1f)]
    public void FractionAt_InvertsThumbCenter(float fraction)
    {
        float x = UixSliderMath.ThumbCenter(fraction, 10f, 100f, 18f);
        Assert.Equal(fraction, UixSliderMath.FractionAt(x, 10f, 100f, 18f), 5);
    }

    [Fact]
    public void FractionAt_ClampsAndHandlesNoTravel()
    {
        Assert.Equal(0f, UixSliderMath.FractionAt(0f, 10f, 100f, 18f));
        Assert.Equal(1f, UixSliderMath.FractionAt(500f, 10f, 100f, 18f));
        Assert.Equal(0f, UixSliderMath.FractionAt(15f, 10f, 18f, 18f));
        Assert.Equal(0f, UixSliderMath.FractionAt(15f, 10f, 10f, 18f));
    }

    [Theory]
    [InlineData(10f, 20f, 80f, 0)]
    [InlineData(70f, 20f, 80f, 1)]
    [InlineData(90f, 20f, 80f, 1)]
    [InlineData(50f, 20f, 80f, 0)]  // tie between the thumbs -> lower
    [InlineData(60f, 50f, 50f, 1)]  // stacked thumbs, press above -> upper
    [InlineData(40f, 50f, 50f, 0)]  // stacked thumbs, press below -> lower
    [InlineData(50f, 50f, 50f, 0)]  // press exactly on stacked thumbs -> lower
    public void NearestThumb_TieRule(float value, float lower, float upper, int expected)
    {
        Assert.Equal(expected, UixSliderMath.NearestThumb(value, lower, upper));
    }

    [Theory]
    [InlineData(0, 90f, 20f, 80f, 80f)]
    [InlineData(0, 10f, 20f, 80f, 10f)]
    [InlineData(1, 10f, 20f, 80f, 20f)]
    [InlineData(1, 90f, 20f, 80f, 90f)]
    public void ConstrainThumb_PreventsCrossing(int thumb, float value, float lower, float upper, float expected)
    {
        Assert.Equal(expected, UixSliderMath.ConstrainThumb(thumb, value, lower, upper));
    }

    [Theory]
    [InlineData(UixSliderKey.Decrease, false, 49f)]
    [InlineData(UixSliderKey.Increase, false, 51f)]
    [InlineData(UixSliderKey.Decrease, true, 40f)]
    [InlineData(UixSliderKey.Increase, true, 60f)]
    [InlineData(UixSliderKey.PageDecrease, false, 40f)]
    [InlineData(UixSliderKey.PageIncrease, false, 60f)]
    [InlineData(UixSliderKey.PageIncrease, true, 150f)] // unsnapped, unclamped
    [InlineData(UixSliderKey.Home, false, 0f)]
    [InlineData(UixSliderKey.End, true, 100f)]
    [InlineData(UixSliderKey.None, false, 50f)]
    public void ApplyKey(UixSliderKey key, bool shift, float expected)
    {
        Assert.Equal(expected, UixSliderMath.ApplyKey(key, 50f, 0f, 100f, 1f, shift), 4);
    }

    [Fact]
    public void ApplyKey_PageIsTenthOfRange()
    {
        Assert.Equal(-6f, UixSliderMath.ApplyKey(UixSliderKey.PageDecrease, -4f, -10f, 10f, 0.5f, false), 4);
        Assert.Equal(1.5f, UixSliderMath.ApplyKey(UixSliderKey.Increase, 1f, 0f, 10f, 0.5f, false), 4);
    }

    [Theory]
    [InlineData(3.14159f, 0.01f, null, "3.14")]
    [InlineData(2f, 0.1f, null, "2.0")]
    [InlineData(2.5f, 0.1f, "", "2.5")]
    [InlineData(5f, 1f, "{v} chunks", "5 chunks")]
    [InlineData(5.6f, 1f, "{v}%", "6%")]
    [InlineData(-1.25f, 0.25f, "x={v}", "x=-1.25")]
    public void Format(float value, float step, string? template, string expected)
    {
        Assert.Equal(expected, UixSliderMath.Format(value, step, template));
    }

    [Fact]
    public void Format_IsCultureInvariant()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("1.5", UixSliderMath.Format(1.5f, 0.1f, null));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Format_SnappedZeroNearFractionalNegativeMin_HasNoMinusSign()
    {
        // Grid anchored at -0.3 with step 0.1 contains 0; float error can make the snap land on -0.
        float zero = UixSliderMath.Snap(0f, -0.3f, 1f, 0.1f);
        Assert.Equal(0f, zero);
        Assert.Equal("0.0", UixSliderMath.Format(zero, 0.1f, null));
    }

    [Fact]
    public void Format_NegativeValueRoundingToZero_HasNoMinusSign()
    {
        Assert.Equal("0.0", UixSliderMath.Format(-0.04f, 0.1f, null));
    }

    [Fact]
    public void FormatRange()
    {
        Assert.Equal("10% – 20%", UixSliderMath.FormatRange(10f, 20f, 1f, "{v}%"));
        Assert.Equal("0.5 – 1.0", UixSliderMath.FormatRange(0.5f, 1f, 0.1f, null));
    }
}
