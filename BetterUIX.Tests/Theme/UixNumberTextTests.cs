using System;
using System.Collections.Generic;
using System.Globalization;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

public class UixNumberTextTests
{
    [Theory]
    [InlineData(0.00001f, "0.00001")]
    [InlineData(0.08f, "0.08")]
    [InlineData(1f, "1")]
    [InlineData(-0.5f, "-0.5")]
    [InlineData(0f, "0")]
    [InlineData(1e-7f, "0.0000001")]
    [InlineData(1e20f, "100000000000000000000")]
    [InlineData(123456789f, "123456790")]
    [InlineData(12.5f, "12.5")]
    [InlineData(-1e-5f, "-0.00001")]
    [InlineData(-1e20f, "-100000000000000000000")]
    [InlineData(1.5e-5f, "0.000015")]
    [InlineData(100f, "100")]
    [InlineData(0.1f, "0.1")]
    public void Format_IsPlainShortestDecimal(float value, string expected)
    {
        Assert.Equal(expected, UixNumberText.Format(value));
    }

    [Fact]
    public void Format_NegativeZero_IsZero()
    {
        Assert.Equal("0", UixNumberText.Format(-0f));
        Assert.Equal("0", UixNumberText.Format(BitConverter.Int32BitsToSingle(unchecked((int)0x80000000))));
    }

    [Fact]
    public void Format_Epsilon_IsFullPlainDecimal()
    {
        Assert.Equal("0." + new string('0', 44) + "1", UixNumberText.Format(float.Epsilon));
        Assert.Equal("-0." + new string('0', 44) + "1", UixNumberText.Format(-float.Epsilon));
    }

    [Fact]
    public void Format_MaxValue_IsFullPlainInteger()
    {
        string expected = "340282350000000000000000000000000000000";
        Assert.Equal("34028235" + new string('0', 31), expected);
        Assert.Equal(expected, UixNumberText.Format(float.MaxValue));
        Assert.Equal("-" + expected, UixNumberText.Format(float.MinValue));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void Format_NonFinite_Throws(float value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixNumberText.Format(value));
    }

    [Fact]
    public void Format_IgnoresCurrentCulture()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("-0.5", UixNumberText.Format(-0.5f));
            Assert.Equal("0.00001", UixNumberText.Format(1e-5f));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Format_Sweep_NeverExponent_AndRoundTripsBitwise()
    {
        foreach (float value in Sweep())
        {
            string text = UixNumberText.Format(value);
            Assert.DoesNotContain("E", text);
            Assert.DoesNotContain("e", text);
            Assert.DoesNotContain(",", text);
            Assert.False(text.Contains('.') && (text.EndsWith('0') || text.EndsWith('.')), $"trailing zero/dot in '{text}'");
            Assert.False(text.StartsWith('+'), text);

            float parsed = float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
            if (value == 0f)
            {
                Assert.Equal("0", text);
                continue; // -0 canonicalises to 0
            }
            Assert.True(
                BitConverter.SingleToInt32Bits(value) == BitConverter.SingleToInt32Bits(parsed),
                $"{value:R} -> '{text}' -> {parsed:R}");
        }
    }

    private static IEnumerable<float> Sweep()
    {
        float[] specials =
        {
            0f, -0f, float.Epsilon, -float.Epsilon, float.MaxValue, float.MinValue,
            BitConverter.Int32BitsToSingle(0x007FFFFF), // largest subnormal
            BitConverter.Int32BitsToSingle(0x00800000), // smallest normal
            0.1f, 0.2f, 0.3f, 1f / 3f, 2f / 3f, 0.08f, 0.06f, 0.16f, 3.3f, 7.5f, 123456789f, 16777217f,
        };
        foreach (float s in specials)
        {
            yield return s;
            yield return -s;
        }
        // Every power of ten (and neighbours) across the float range.
        for (int exp = -45; exp <= 38; exp++)
        {
            float p = (float)Math.Pow(10, exp);
            if (float.IsFinite(p) && p != 0f)
            {
                yield return p;
                yield return -p;
                yield return MathF.BitIncrement(p);
                yield return MathF.BitDecrement(p);
                yield return 1.5f * p;
            }
        }
        // Subnormals: a spread of mantissa bit patterns.
        for (int bits = 1; bits < 0x00800000; bits += 0x1357)
        {
            yield return BitConverter.Int32BitsToSingle(bits);
        }
        // Random finite bit patterns (fixed seed for reproducibility).
        var rng = new Random(12345);
        int produced = 0;
        while (produced < 20000)
        {
            float f = BitConverter.Int32BitsToSingle(rng.Next(int.MinValue, int.MaxValue));
            if (float.IsFinite(f))
            {
                produced++;
                yield return f;
            }
        }
    }
}
