using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Rendering;

/// <summary>
/// The pixel-snapping helper <see cref="UixPixel"/> (docs/STYLE-GUIDE.md section 8, rules R1-R13, App. A D1/D2) at the GUI
/// scales the guide requires (1, 1.125, 1.25, 1.375, 1.5, 2).
/// </summary>
public class UixPixelTests
{
    public static IEnumerable<object[]> Scales() =>
        new[] { 1f, 1.125f, 1.25f, 1.375f, 1.5f, 2f }.Select(s => new object[] { s });

    private static bool IsWhole(float v) => float.IsFinite(v) && v == MathF.Floor(v);

    private static void AssertWholeRect(UixRect r)
    {
        Assert.True(IsWhole(r.X) && IsWhole(r.Y) && IsWhole(r.Width) && IsWhole(r.Height), $"rect {r} is not on whole pixels");
    }

    // ---------- Constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(1f, UixPixel.MinLineWidth);
        Assert.Equal(1f, UixPixel.FallbackScale);
        Assert.Equal(0.0005f, UixPixel.RestEpsilon);
        Assert.Equal(0.01f, UixPixel.MinScale);
    }

    // ---------- R1 RoundHalfUp ----------

    [Theory]
    [InlineData(2.5f, 3f)]
    [InlineData(-2.5f, -2f)]
    [InlineData(0.5f, 1f)]
    [InlineData(-0.5f, 0f)]
    [InlineData(-1.5f, -1f)]
    [InlineData(1.5f, 2f)]
    [InlineData(4.5f, 5f)] // banker's MathF.Round gives 4
    [InlineData(1.4999f, 1f)]
    [InlineData(-1.5001f, -2f)]
    [InlineData(3f, 3f)]
    [InlineData(-3f, -3f)]
    [InlineData(0f, 0f)]
    public void RoundHalfUp_HalvesGoUp(float v, float expected)
    {
        Assert.Equal(expected, UixPixel.RoundHalfUp(v));
        Assert.Equal((double)expected, UixPixel.RoundHalfUp((double)v));
    }

    [Fact]
    public void RoundHalfUp_NonFinitePassThrough()
    {
        Assert.True(float.IsNaN(UixPixel.RoundHalfUp(float.NaN)));
        Assert.Equal(float.PositiveInfinity, UixPixel.RoundHalfUp(float.PositiveInfinity));
        Assert.Equal(float.NegativeInfinity, UixPixel.RoundHalfUp(float.NegativeInfinity));
        Assert.True(double.IsNaN(UixPixel.RoundHalfUp(double.NaN)));
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(-0.5f)]
    [InlineData(2.5f)]
    [InlineData(-2.5f)]
    [InlineData(10.25f)]
    [InlineData(10.75f)]
    public void RoundHalfUp_CommutesWithWholePixelShift(float v)
    {
        for (int n = -5; n <= 5; n++)
        {
            Assert.Equal(UixPixel.RoundHalfUp(v) + n, UixPixel.RoundHalfUp(v + n));
            Assert.Equal(UixPixel.RoundHalfUp((double)v) + n, UixPixel.RoundHalfUp((double)v + n));
        }
    }

    [Fact]
    public void RoundHalfUp_JustBelowHalf_RoundsDown()
    {
        // floor(v + 0.5) gets these wrong: the addition rounds up to exactly 1.
        Assert.Equal(1f, 0.49999997f + 0.5f); // proves the input is the floor(v + 0.5) trap
        Assert.Equal(0f, UixPixel.RoundHalfUp(0.49999997f));
        Assert.Equal(1.0, 0.49999999999999994 + 0.5);
        Assert.Equal(0.0, UixPixel.RoundHalfUp(0.49999999999999994));
        Assert.Equal(-1f, UixPixel.RoundHalfUp(-0.50000006f)); // next float below -0.5
        Assert.Equal(-1.0, UixPixel.RoundHalfUp(-0.5000000000000001));
    }

    [Fact]
    public void RoundHalfUp_LargeOddWholeValuesUnchanged()
    {
        // 2^52 + 1 (double) and 2^23 + 1 (float): v + 0.5 is not representable and rounds to the next even value.
        Assert.Equal(4503599627370497.0, UixPixel.RoundHalfUp(4503599627370497.0));
        Assert.Equal(-4503599627370497.0, UixPixel.RoundHalfUp(-4503599627370497.0));
        Assert.Equal(8388609f, UixPixel.RoundHalfUp(8388609f));
        Assert.Equal(-8388609f, UixPixel.RoundHalfUp(-8388609f));
    }

    [Theory]
    [InlineData(-0f)]
    [InlineData(-0.3f)]
    [InlineData(-0.5f)]
    [InlineData(-0.49999997f)]
    [InlineData(0.3f)]
    public void RoundHalfUp_ZeroResultIsPositiveZero(float v)
    {
        float f = UixPixel.RoundHalfUp(v);
        Assert.Equal(0, BitConverter.SingleToInt32Bits(f));
        Assert.True(1f / f > 0f, $"RoundHalfUp({v}f) gave -0");

        double d = UixPixel.RoundHalfUp((double)v);
        Assert.Equal(0L, BitConverter.DoubleToInt64Bits(d));
        Assert.True(1.0 / d > 0.0, $"RoundHalfUp({v}d) gave -0");
    }

    [Fact]
    public void RoundHalfUp_NegativeZeroAndJustBelowHalf_GivePositiveZero()
    {
        float negZero = -0f;
        Assert.Equal(int.MinValue, BitConverter.SingleToInt32Bits(negZero)); // the input really is -0
        Assert.Equal(0, BitConverter.SingleToInt32Bits(UixPixel.RoundHalfUp(negZero)));
        Assert.Equal(0, BitConverter.SingleToInt32Bits(UixPixel.RoundHalfUp(0f)));
        Assert.Equal(0, BitConverter.SingleToInt32Bits(UixPixel.RoundHalfUp(0.49999997f)));
        Assert.Equal(0L, BitConverter.DoubleToInt64Bits(UixPixel.RoundHalfUp(-0.0)));
        Assert.Equal(0L, BitConverter.DoubleToInt64Bits(UixPixel.RoundHalfUp(-0.49999999999999994)));
        Assert.Equal(0L, BitConverter.DoubleToInt64Bits(UixPixel.RoundHalfUp(0.49999999999999994)));
    }

    [Fact]
    public void RoundHalfUp_Double_InfinitiesPassThrough()
    {
        Assert.Equal(double.PositiveInfinity, UixPixel.RoundHalfUp(double.PositiveInfinity));
        Assert.Equal(double.NegativeInfinity, UixPixel.RoundHalfUp(double.NegativeInfinity));
    }

    [Theory]
    [InlineData(0.125)]
    [InlineData(-0.625)]
    [InlineData(7.5)]
    [InlineData(-7.5)]
    [InlineData(1000000.5)]
    [InlineData(-0.25)]
    public void RoundHalfUp_CommutesWithWholePixelShift_MoreValues(double v)
    {
        foreach (int n in new[] { -100, -3, -1, 1, 2, 17, 1000 })
        {
            Assert.Equal(UixPixel.RoundHalfUp(v) + n, UixPixel.RoundHalfUp(v + n));
            float fv = (float)v;
            Assert.Equal(UixPixel.RoundHalfUp(fv) + n, UixPixel.RoundHalfUp(fv + n));
        }
    }

    [Fact]
    public void RoundHalfUp_DiffersFromBankersWhereBankersDoesNotCommute()
    {
        // Banker's: R(0.5) = 0 but R(1.5) = 2, so a 1 px shift moves the result by 2; half-up moves it by exactly 1.
        Assert.NotEqual(MathF.Round(0.5f) + 1f, MathF.Round(1.5f));
        Assert.Equal(UixPixel.RoundHalfUp(0.5f) + 1f, UixPixel.RoundHalfUp(1.5f));
    }

    // ---------- R2 Snap ----------

    [Fact]
    public void Snap_SnapsEdgesNotCentre()
    {
        Assert.Equal(new UixRect(1f, 2f, 10f, 10f), UixPixel.Snap(new UixRect(0.5f, 1.5f, 10f, 10f)));
        // left R(0.4) = 0, right R(10.6) = 11 -> width 11 (a centre snap would keep width 10)
        Assert.Equal(new UixRect(0f, 1f, 11f, 10f), UixPixel.Snap(new UixRect(0.4f, 0.6f, 10.2f, 10f)));
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void Snap_WholeRectsUnchanged(float scale)
    {
        var r = new UixRect(MathF.Floor(37f * scale), MathF.Floor(11f * scale), MathF.Floor(100f * scale), MathF.Floor(44f * scale));
        Assert.Equal(r, UixPixel.Snap(r));
        Assert.Equal(new UixRect(-3f, -7f, 20f, 5f), UixPixel.Snap(new UixRect(-3f, -7f, 20f, 5f)));
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void Snap_ScaledRect_WholePixelsAndEdgesWithinHalfPixel(float scale)
    {
        var raw = new UixRect(13.3f * scale, 7.7f * scale, 101.45f * scale, 33.3f * scale);
        UixRect s = UixPixel.Snap(raw);
        AssertWholeRect(s);
        Assert.True(MathF.Abs(s.X - raw.X) <= 0.5f && MathF.Abs(s.Right - raw.Right) <= 0.5f);
        Assert.True(MathF.Abs(s.Y - raw.Y) <= 0.5f && MathF.Abs(s.Bottom - raw.Bottom) <= 0.5f);
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void Snap_NeighboursSharingAnEdgeStaySeamless(float scale)
    {
        // A row of cells with fractional scaled widths: snapped neighbours touch exactly (no gap, no overlap).
        float x = 3.3f * scale;
        UixRect? prev = null;
        for (int i = 0; i < 8; i++)
        {
            float w = (17.7f + i * 0.35f) * scale;
            var raw = new UixRect(x, 5.5f * scale, w, 20f * scale);
            UixRect s = UixPixel.Snap(raw);
            AssertWholeRect(s);
            if (prev is UixRect p)
            {
                Assert.Equal(p.Right, s.X);
            }
            prev = s;
            x = raw.Right;
        }
    }

    [Fact]
    public void Snap_AnimScale_NoSnapWhileAnimating()
    {
        var r = new UixRect(10.4f, 20.6f, 30.3f, 40.5f);
        Assert.Equal(r, UixPixel.Snap(r, 0.96f));
        Assert.Equal(r, UixPixel.Snap(r, 1.08f));
        Assert.Equal(UixPixel.Snap(r), UixPixel.Snap(r, 1f));
        Assert.Equal(UixPixel.Snap(r), UixPixel.Snap(r, 1.0004f));
        AssertWholeRect(UixPixel.Snap(r, 1.0004f));
    }

    // ---------- R3 Line (D2) ----------

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(-0.5f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    public void Line_NoLine_IsZero(float unscaled)
    {
        foreach (float s in new[] { 1f, 1.125f, 1.25f, 1.375f, 1.5f, 2f })
        {
            Assert.Equal(0f, UixPixel.Line(unscaled, s));
        }
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void Line_VisibleLineNeverBelowOnePixel_AndWhole(float scale)
    {
        foreach (float lw in new[] { 0.01f, 0.25f, 0.4f, 0.5f, 1f, 1.25f, 2.25f, 3f })
        {
            float px = UixPixel.Line(lw, scale);
            Assert.True(px >= 1f, $"Line({lw}, {scale}) = {px} < 1");
            Assert.True(IsWhole(px), $"Line({lw}, {scale}) = {px} is not whole");
            Assert.Equal(Math.Max(1f, UixPixel.RoundHalfUp(lw * scale)), px);
        }
    }

    [Theory]
    // D2: max(1, R(lw * s))
    [InlineData(1f, 1f, 1f)]
    [InlineData(1f, 1.125f, 1f)]
    [InlineData(1f, 1.25f, 1f)]
    [InlineData(1f, 1.375f, 1f)]
    [InlineData(1f, 1.5f, 2f)] // R(1.5) = 2
    [InlineData(1f, 2f, 2f)]
    [InlineData(2f, 1.125f, 2f)] // R(2.25)
    [InlineData(2f, 1.25f, 3f)] // R(2.5) half up
    [InlineData(2f, 1.375f, 3f)] // R(2.75)
    [InlineData(2f, 1.5f, 3f)]
    [InlineData(2f, 2f, 4f)]
    [InlineData(1.25f, 1f, 1f)] // ornate line
    [InlineData(1.25f, 1.125f, 1f)] // R(1.40625)
    [InlineData(1.25f, 1.25f, 2f)] // R(1.5625)
    [InlineData(1.25f, 1.375f, 2f)] // R(1.71875)
    [InlineData(1.25f, 1.5f, 2f)] // R(1.875)
    [InlineData(1.25f, 2f, 3f)] // R(2.5) half up
    [InlineData(0.25f, 1f, 1f)] // R(0.25) = 0 -> 1 px minimum
    public void Line_D2Values(float unscaled, float scale, float expected)
    {
        Assert.Equal(expected, UixPixel.Line(unscaled, scale));
    }

    [Fact]
    public void Line_NonFiniteProduct_IsMinimum()
    {
        Assert.Equal(1f, UixPixel.Line(1f, float.NaN));
        Assert.Equal(1f, UixPixel.Line(1f, float.PositiveInfinity));
        Assert.Equal(1f, UixPixel.Line(float.PositiveInfinity, 1f));
    }

    // ---------- R5 StrokeInset ----------

    [Theory]
    [InlineData(1f, 0.5f)]
    [InlineData(2f, 1f)]
    [InlineData(3f, 1.5f)]
    [InlineData(0f, 0f)]
    [InlineData(-2f, 0f)]
    [InlineData(float.NaN, 0f)]
    public void StrokeInset_IsHalfTheWidth(float lw, float expected)
    {
        Assert.Equal(expected, UixPixel.StrokeInset(lw));
        Assert.Equal((double)expected, UixPixel.StrokeInset((double)lw));
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void StrokeInset_OddLinesLandOnHalfPixel(float scale)
    {
        float lw = UixPixel.Line(1f, scale);
        float path = 10f + UixPixel.StrokeInset(lw); // stroke path inside a snapped edge at x = 10
        Assert.Equal(10f, path - lw / 2f);
        Assert.Equal(lw % 2f == 1f ? 0.5f : 0f, path - MathF.Floor(path));
    }

    // ---------- R6 / R7 Position, Center, IsAtRest ----------

    [Theory]
    [InlineData(1f, true)]
    [InlineData(1.0004f, true)]
    [InlineData(0.9996f, true)]
    [InlineData(0.96f, false)]
    [InlineData(1.0006f, false)]
    [InlineData(1.08f, false)]
    [InlineData(0f, false)]
    [InlineData(float.NaN, false)]
    public void IsAtRest(float animScale, bool expected)
    {
        Assert.Equal(expected, UixPixel.IsAtRest(animScale));
    }

    [Fact]
    public void Position_RoundsAtRest_RawWhileAnimating()
    {
        Assert.Equal(11f, UixPixel.Position(10.5f));
        Assert.Equal(11f, UixPixel.Position(10.5f, 1f));
        Assert.Equal(11f, UixPixel.Position(10.5f, 1.0004f));
        Assert.Equal(10.5f, UixPixel.Position(10.5f, 0.96f));
        Assert.Equal(-2f, UixPixel.Position(-2.5f));
        Assert.Equal(-2.5f, UixPixel.Position(-2.5f, 0.96f));
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void Center_RoundsTopLeftAtRest_RawWhileAnimating(float scale)
    {
        float centre = 200.3f * scale;
        float size = UixPixel.RoundHalfUp(31f * scale);
        float atRest = UixPixel.Center(centre, size);
        Assert.Equal(UixPixel.RoundHalfUp(centre - size / 2f), atRest);
        Assert.True(IsWhole(atRest));
        Assert.Equal(atRest, UixPixel.Center(centre, size, 1.0004f));
        Assert.Equal(centre - size * 0.5f, UixPixel.Center(centre, size, 0.96f));
    }

    [Fact]
    public void Center_HalfLeftoverGoesUp()
    {
        Assert.Equal(85f, UixPixel.Center(100f, 31f)); // R(84.5)
        Assert.Equal(84.5f, UixPixel.Center(100f, 31f, 0.96f));
    }

    // ---------- R9 CenterUnscaled ----------

    [Theory]
    [InlineData(100f, 31f, 34f)] // odd leftover 69: 34 before, 35 after
    [InlineData(100f, 30f, 35f)]
    [InlineData(101f, 30f, 35f)]
    [InlineData(30f, 41f, -6f)] // larger than the container: floor(-5.5)
    [InlineData(40f, 40f, 0f)]
    public void CenterUnscaled_FloorsTheHalfLeftover(float container, float size, float expected)
    {
        Assert.Equal(expected, UixPixel.CenterUnscaled(container, size));
        Assert.Equal((double)expected, UixPixel.CenterUnscaled((double)container, (double)size));
    }

    [Fact]
    public void CenterUnscaled_OddLeftover_ExtraUnitAfterTheElement()
    {
        float offset = UixPixel.CenterUnscaled(100f, 31f);
        float after = 100f - offset - 31f;
        Assert.Equal(offset + 1f, after);
    }

    // ---------- SafeScale ----------

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(-1.5f)]
    public void SafeScale_InvalidFallsBackToOne(float raw)
    {
        Assert.Equal(UixPixel.FallbackScale, UixPixel.SafeScale(raw));
        Assert.Equal(1f, UixPixel.SafeScale(raw));
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void SafeScale_ValidPassesThrough(float scale)
    {
        Assert.Equal(scale, UixPixel.SafeScale(scale));
    }

    [Fact]
    public void SafeScale_TinyPositiveFallsBackToOne()
    {
        // Below MinScale (0.01) a scale would blow up x / scale divisions: treated as unusable.
        Assert.Equal(1f, UixPixel.SafeScale(float.Epsilon));
        Assert.Equal(1d, UixPixel.SafeScale(double.Epsilon));
        Assert.Equal(1d, UixPixel.SafeScale((double)float.Epsilon));
    }

    [Theory]
    [InlineData(0.005f)]
    [InlineData(0.01f)]
    [InlineData(0.009999f)]
    [InlineData(-0f)]
    [InlineData(-0.005f)]
    [InlineData(-0.011f)]
    [InlineData(float.MinValue)]
    public void SafeScale_AtOrBelowMinScale_FallsBackToOne(float raw)
    {
        Assert.Equal(1f, UixPixel.SafeScale(raw));
    }

    [Theory]
    [InlineData(0.005)]
    [InlineData(0.01)]
    [InlineData(0.009999999999999998)] // next double below 0.01
    [InlineData(-0.0)]
    [InlineData(-0.005)]
    [InlineData(-0.011)]
    [InlineData(double.MinValue)]
    public void SafeScale_Double_AtOrBelowMinScale_FallsBackToOne(double raw)
    {
        Assert.Equal(1d, UixPixel.SafeScale(raw));
    }

    [Fact]
    public void SafeScale_Double_ExactHundredth_FallsBack_WidenedFloatConstWouldNot()
    {
        // The widened float const is 0.0099999998, so 'raw > (double)MinScale' would let a double 0.01 through.
        Assert.True(0.01 > (double)UixPixel.MinScale);
        Assert.Equal(1d, UixPixel.SafeScale(0.01));
        Assert.Equal(1d, UixPixel.SafeScale((double)UixPixel.MinScale));
    }

    [Theory]
    [InlineData(0.011f)]
    [InlineData(0.0100001f)]
    [InlineData(0.05f)]
    [InlineData(0.5f)]
    public void SafeScale_AboveMinScale_PassesThrough(float raw)
    {
        Assert.Equal(raw, UixPixel.SafeScale(raw));
        Assert.Equal((double)raw, UixPixel.SafeScale((double)raw));
    }

    [Theory]
    [InlineData(0.011)]
    [InlineData(0.0100001)]
    [InlineData(0.010000000000000002)] // next double above 0.01
    public void SafeScale_Double_AboveMinScale_PassesThrough(double raw)
    {
        Assert.Equal(raw, UixPixel.SafeScale(raw));
    }

    [Fact]
    public void SafeScale_NextFloatAboveMinScale_PassesThroughBothOverloads()
    {
        float next = MathF.BitIncrement(UixPixel.MinScale);
        Assert.True(next > 0.01f);
        Assert.Equal(next, UixPixel.SafeScale(next));
        Assert.Equal((double)next, UixPixel.SafeScale((double)next));
        Assert.Equal(1f, UixPixel.SafeScale(MathF.BitDecrement(UixPixel.MinScale)));
        Assert.Equal(1d, UixPixel.SafeScale((double)MathF.BitDecrement(UixPixel.MinScale)));
    }

    [Fact]
    public void SafeScale_FloatAndDoubleOverloadsAgreeOnFloatsAroundMinScale()
    {
        // Every float within 64 ulps of 0.01f: both overloads make the same pass / fall-back decision and value.
        float f = UixPixel.MinScale;
        for (int i = 0; i < 64; i++)
        {
            f = MathF.BitDecrement(f);
        }
        for (int i = 0; i <= 128; i++, f = MathF.BitIncrement(f))
        {
            Assert.True((double)UixPixel.SafeScale(f) == UixPixel.SafeScale((double)f),
                $"SafeScale overloads disagree at {f:R} (float {UixPixel.SafeScale(f):R}, double {UixPixel.SafeScale((double)f):R})");
        }
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(0.005f)]
    [InlineData(0.01f)]
    [InlineData(0.011f)]
    [InlineData(1.25f)]
    public void SafeScale_FloatAndDoubleOverloadsAgree(float raw)
    {
        Assert.Equal((double)UixPixel.SafeScale(raw), UixPixel.SafeScale((double)raw));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(0d)]
    [InlineData(-1d)]
    public void SafeScale_Double_InvalidFallsBackToOne(double raw)
    {
        double safe = UixPixel.SafeScale(raw);
        Assert.Equal(1d, safe);
        Assert.Equal((double)UixPixel.FallbackScale, safe);
    }

    [Theory]
    [InlineData(1d)]
    [InlineData(1.125d)]
    [InlineData(1.1d)] // not exactly representable as a float: proves the double overload keeps full precision
    [InlineData(2.5d)]
    [InlineData(1e300d)]
    public void SafeScale_Double_ValidPassesThroughExactly(double raw)
    {
        Assert.Equal(raw, UixPixel.SafeScale(raw));
    }

    // ---------- R13 Stack ----------

    [Theory]
    [MemberData(nameof(Scales))]
    public void Stack_EvenGapsAtEveryScale(float scale)
    {
        UixPixelStack st = UixPixel.Stack(100.3f, 44f, 10f, scale);
        Assert.Equal(100f, st.Origin);
        Assert.Equal(UixPixel.RoundHalfUp(44f * scale), st.Size);
        Assert.Equal(UixPixel.RoundHalfUp(10f * scale), st.Gap);
        Assert.Equal(st.Size + st.Gap, st.Pitch);

        for (int i = 0; i < 7; i++)
        {
            float top = st.Start(i);
            Assert.True(IsWhole(top), $"Start({i}) = {top} at scale {scale}");
            Assert.Equal(st.Gap, st.Start(i + 1) - (top + st.Size));
        }
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void Stack_StartAndTotal(float scale)
    {
        UixPixelStack st = UixPixel.Stack(12f, 30f, 6f, scale);
        Assert.Equal(st.Origin, st.Start(0));
        Assert.Equal(st.Origin + 3f * st.Pitch, st.Start(3));
        Assert.Equal(0f, st.Total(0));
        Assert.Equal(0f, st.Total(-2));
        Assert.Equal(st.Size, st.Total(1));
        Assert.Equal(5f * st.Size + 4f * st.Gap, st.Total(5));
        // The total is the extent from the first start to the last end.
        Assert.Equal(st.Start(4) + st.Size - st.Start(0), st.Total(5));
    }

    [Fact]
    public void Stack_ExactValues()
    {
        // scale 1.125: size R(49.5) = 50, gap R(11.25) = 11, pitch 61; origin R(100.25) = 100.
        UixPixelStack st = UixPixel.Stack(100.25f, 44f, 10f, 1.125f);
        Assert.Equal(new UixPixelStack(100f, 50f, 11f), st);
        Assert.Equal(61f, st.Pitch);
        Assert.Equal(new[] { 100f, 161f, 222f, 283f, 344f, 405f }, Enumerable.Range(0, 6).Select(st.Start).ToArray());
        Assert.Equal(6f * 50f + 5f * 11f, st.Total(6));
    }

    [Fact]
    public void Stack_R13Example_PerEdgeSnappingIsUneven_StackGapsAreEqual()
    {
        // The guide's example (main-menu buttons, Md 44 high, gap 10) at scale 1.125: snapping each button's edges
        // independently (R2 alone) gives gaps 11/11/12/11/11; the R13 stack gives equal gaps.
        const float scale = 1.125f;
        const float origin = 100.25f;
        const int count = 6; // 6 buttons -> 5 gaps
        float pitch = (44f + 10f) * scale;

        var perEdge = new UixRect[count];
        for (int i = 0; i < count; i++)
        {
            perEdge[i] = UixPixel.Snap(new UixRect(0f, origin + i * pitch, 240f * scale, 44f * scale));
        }
        float[] perEdgeGaps = Enumerable.Range(0, count - 1).Select(i => perEdge[i + 1].Y - perEdge[i].Bottom).ToArray();
        Assert.Equal(new[] { 11f, 11f, 12f, 11f, 11f }, perEdgeGaps);

        UixPixelStack st = UixPixel.Stack(origin, 44f, 10f, scale);
        float[] stackGaps = Enumerable.Range(0, count - 1).Select(i => st.Start(i + 1) - (st.Start(i) + st.Size)).ToArray();
        Assert.Single(stackGaps.Distinct());
        Assert.Equal(11f, stackGaps[0]);
    }
}
