using System;
using System.Globalization;
using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixNumberMathTests
{
    [Fact]
    public void Step_RoundsToStepDecimals()
    {
        Assert.Equal(1.3, UixNumberMath.Step(1.2, 1, 0.1, 0, 10));
        Assert.Equal(1.2, UixNumberMath.Step(1.3, -1, 0.1, 0, 10));
        Assert.Equal(0.3, UixNumberMath.Step(0.1 + 0.2, 0, 0.1, 0, 1));
        Assert.Equal(0.35, UixNumberMath.Step(0.3, 1, 0.05, 0, 1));
    }

    [Fact]
    public void Step_RepeatedPressesDoNotDrift()
    {
        double v = 0;
        for (int i = 0; i < 30; i++)
        {
            v = UixNumberMath.Step(v, 1, 0.1, 0, 10);
        }
        Assert.Equal(3.0, v);
    }

    [Theory]
    [InlineData(9.95, 1, 0.1, 0.0, 10.0, 10.0)]
    [InlineData(0.05, -1, 0.1, 0.0, 10.0, 0.0)]
    [InlineData(10.0, 1, 1.0, 0.0, 10.0, 10.0)]
    [InlineData(5.0, 1, 1.0, 10.0, 0.0, 6.0)]   // swapped bounds
    [InlineData(1.0, 5, 1.0, 0.0, 10.0, 2.0)]   // only the sign of direction counts
    [InlineData(1.0, -7, 1.0, 0.0, 10.0, 0.0)]
    [InlineData(4.0, 0, 1.0, 0.0, 10.0, 4.0)]
    public void Step_ClampsAndUsesDirectionSign(double value, int direction, double step, double min, double max, double expected)
    {
        Assert.Equal(expected, UixNumberMath.Step(value, direction, step, min, max));
    }

    [Fact]
    public void Step_TinyStepDoesNotThrow()
    {
        // Decimals(1e-16) is 16, beyond Math.Round's 15-digit limit (Snap caps at 15; Step should too).
        double result = UixNumberMath.Step(0.5, 1, 1e-16, 0, 1);
        Assert.InRange(result, 0.5, 0.5 + 1e-15);
    }

    [Fact]
    public void Step_ResultRoundingToZero_IsPositiveZero()
    {
        // 0.1 - 0.1 = 0 (or a tiny negative); the stepper must never yield -0.
        double result = UixNumberMath.Step(0.1, -1, 0.1, -1, 1);
        Assert.Equal(0d, result);
        Assert.Equal(0L, BitConverter.DoubleToInt64Bits(result));
    }

    [Fact]
    public void Format_TinyStepDoesNotThrow()
    {
        // Decimals(1e-16) is 16, beyond Math.Round's 15-digit limit.
        string text = UixNumberMath.Format(-1e-20, 1e-16);
        Assert.Equal("0", text);
    }

    [Theory]
    [InlineData(1.50, 0.01, "1.5")]
    [InlineData(2.0, 0.1, "2")]
    [InlineData(3.14159, 0.01, "3.14")]
    [InlineData(7.0, 1.0, "7")]
    [InlineData(7.6, 1.0, "8")]
    [InlineData(-0.5, 0.1, "-0.5")]
    [InlineData(1234.5, 0.1, "1234.5")]
    [InlineData(0.1 + 0.2, 0.1, "0.3")]
    public void Format_DropsTrailingZeros(double value, double step, string expected)
    {
        Assert.Equal(expected, UixNumberMath.Format(value, step));
    }

    [Fact]
    public void Format_NegativeValueRoundingToZero_IsPlainZero()
    {
        // JS String(+(-0.04).toFixed(1)) is "0".
        Assert.Equal("0", UixNumberMath.Format(-0.04, 0.1));
    }

    [Fact]
    public void Format_IsCultureInvariant()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("1.5", UixNumberMath.Format(1.5, 0.1));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData("1.5", 1.5)]
    [InlineData("1,5", 1.5)]
    [InlineData(" 2 ", 2.0)]
    [InlineData("-3e2", -300.0)]
    [InlineData("0", 0.0)]
    [InlineData("-0,25", -0.25)]
    public void TryParse_Valid(string text, double expected)
    {
        Assert.True(UixNumberMath.TryParse(text, out double value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    [InlineData("1e400")]
    [InlineData("1.2.3")]
    public void TryParse_Invalid(string? text)
    {
        Assert.False(UixNumberMath.TryParse(text, out _));
    }

    [Fact]
    public void TryParse_IsCultureInvariant()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.True(UixNumberMath.TryParse("1.5", out double v));
            Assert.Equal(1.5, v);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Theory]
    [InlineData("5", 0.0, 10.0, true)]
    [InlineData("0", 0.0, 10.0, true)]
    [InlineData("10", 0.0, 10.0, true)]
    [InlineData("11", 0.0, 10.0, false)]
    [InlineData("-1", 0.0, 10.0, false)]
    [InlineData("abc", 0.0, 10.0, false)]
    [InlineData("", 0.0, 10.0, false)]
    [InlineData("5", 10.0, 0.0, true)]  // swapped bounds
    [InlineData("2,5", 0.0, 10.0, true)]
    public void IsValid(string text, double min, double max, bool expected)
    {
        Assert.Equal(expected, UixNumberMath.IsValid(text, min, max));
    }

    [Theory]
    [InlineData(5.0, 0.0, 10.0, 5.0)]
    [InlineData(15.0, 0.0, 10.0, 10.0)]
    [InlineData(-1.0, 0.0, 10.0, 0.0)]
    [InlineData(5.0, 10.0, 0.0, 5.0)]
    [InlineData(15.0, 10.0, 0.0, 10.0)]
    [InlineData(-1.0, 10.0, 0.0, 0.0)]
    [InlineData(double.NaN, 10.0, 0.0, 0.0)]
    public void Clamp_SwappedBoundsAndNaN(double value, double min, double max, double expected)
    {
        Assert.Equal(expected, UixNumberMath.Clamp(value, min, max));
    }

    [Theory]
    [InlineData(0.4f, 0.32f)]
    [InlineData(0.1f, 0.08f)]
    [InlineData(0.05f, 0.04f)]
    [InlineData(0.04f, 0.04f)]
    [InlineData(0.01f, 0.04f)]
    public void NextRepeatDelay_ShrinksToFloor(float delay, float expected)
    {
        Assert.Equal(expected, UixNumberMath.NextRepeatDelay(delay), 5);
    }

    [Fact]
    public void NextRepeatDelay_FromInitialConvergesToMinimum()
    {
        float d = UixNumberMath.InitialRepeatDelay;
        float previous = float.MaxValue;
        for (int i = 0; i < 50; i++)
        {
            d = UixNumberMath.NextRepeatDelay(d);
            Assert.True(d <= previous);
            Assert.True(d >= UixNumberMath.MinRepeatDelay);
            previous = d;
        }
        Assert.Equal(UixNumberMath.MinRepeatDelay, d);
    }

    [Theory]
    [InlineData(5.0, 0.0, true)]
    [InlineData(0.0, 0.0, false)]
    [InlineData(-1.0, 0.0, false)]
    public void CanDecrement(double value, double min, bool expected)
    {
        Assert.Equal(expected, UixNumberMath.CanDecrement(value, min));
    }

    [Theory]
    [InlineData(9.0, 10.0, true)]
    [InlineData(10.0, 10.0, false)]
    [InlineData(11.0, 10.0, false)]
    public void CanIncrement(double value, double max, bool expected)
    {
        Assert.Equal(expected, UixNumberMath.CanIncrement(value, max));
    }
}
