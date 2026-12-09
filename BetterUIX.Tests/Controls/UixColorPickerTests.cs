using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

internal static class ColorAssert
{
    public static void Rgba(UixColor expected, UixColor actual, int precision = 4)
    {
        Assert.Equal(expected.R, actual.R, precision);
        Assert.Equal(expected.G, actual.G, precision);
        Assert.Equal(expected.B, actual.B, precision);
        Assert.Equal(expected.A, actual.A, precision);
    }

    public static void Hsv(float h, float s, float v, UixHsv actual, int precision = 3)
    {
        Assert.Equal(h, actual.H, precision);
        Assert.Equal(s, actual.S, precision);
        Assert.Equal(v, actual.V, precision);
    }
}

public class UixColorMathTests
{
    // ---- HSV -> RGB ---------------------------------------------------------------------------------

    [Theory]
    [InlineData(0f, 1f, 0f, 0f)]
    [InlineData(60f, 1f, 1f, 0f)]
    [InlineData(120f, 0f, 1f, 0f)]
    [InlineData(180f, 0f, 1f, 1f)]
    [InlineData(240f, 0f, 0f, 1f)]
    [InlineData(300f, 1f, 0f, 1f)]
    [InlineData(360f, 1f, 0f, 0f)]
    [InlineData(720f, 1f, 0f, 0f)]
    [InlineData(-60f, 1f, 0f, 1f)]
    [InlineData(-120f, 0f, 0f, 1f)]
    [InlineData(-360f, 1f, 0f, 0f)]
    [InlineData(-420f, 1f, 0f, 1f)]
    public void HsvToRgb_PrimariesAndHueWrap(float h, float r, float g, float b)
    {
        ColorAssert.Rgba(new UixColor(r, g, b, 1f), UixColorMath.HsvToRgb(h, 1f, 1f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.25f)]
    [InlineData(0.5f)]
    [InlineData(1f)]
    public void HsvToRgb_ZeroSaturation_IsGreyOfValue_ForAnyHue(float v)
    {
        foreach (float h in new[] { 0f, 77f, 200f, 359f })
        {
            ColorAssert.Rgba(new UixColor(v, v, v, 1f), UixColorMath.HsvToRgb(h, 0f, v));
        }
    }

    [Fact]
    public void HsvToRgb_ZeroValue_IsBlack()
    {
        ColorAssert.Rgba(UixColor.Black, UixColorMath.HsvToRgb(123f, 1f, 0f));
    }

    [Fact]
    public void HsvToRgb_ClampsSaturationValueAndAlpha()
    {
        ColorAssert.Rgba(new UixColor(1f, 0f, 0f, 1f), UixColorMath.HsvToRgb(0f, 2f, 5f, 3f));
        ColorAssert.Rgba(new UixColor(0.5f, 0.5f, 0.5f, 0f), UixColorMath.HsvToRgb(0f, -1f, 0.5f, -2f));
        ColorAssert.Rgba(new UixColor(0f, 0f, 0f, 1f), UixColorMath.HsvToRgb(0f, 1f, -1f));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void HsvToRgb_NonFiniteHue_TreatedAsZero(float h)
    {
        ColorAssert.Rgba(new UixColor(1f, 0f, 0f, 1f), UixColorMath.HsvToRgb(h, 1f, 1f));
    }

    [Fact]
    public void HsvToRgb_NaNSaturationAndValue_TreatedAsZero()
    {
        ColorAssert.Rgba(UixColor.Black, UixColorMath.HsvToRgb(0f, float.NaN, float.NaN));
    }

    [Fact]
    public void HsvToRgb_PassesAlphaAndStructOverloadMatches()
    {
        Assert.Equal(0.4f, UixColorMath.HsvToRgb(30f, 0.5f, 0.5f, 0.4f).A, 5);
        Assert.Equal(UixColorMath.HsvToRgb(30f, 0.5f, 0.6f, 0.4f), UixColorMath.HsvToRgb(new UixHsv(30f, 0.5f, 0.6f), 0.4f));
        Assert.Equal(1f, UixColorMath.HsvToRgb(new UixHsv(30f, 0.5f, 0.6f)).A);
    }

    // ---- RGB -> HSV ---------------------------------------------------------------------------------

    [Theory]
    [InlineData(1f, 0f, 0f, 0f)]
    [InlineData(1f, 1f, 0f, 60f)]
    [InlineData(0f, 1f, 0f, 120f)]
    [InlineData(0f, 1f, 1f, 180f)]
    [InlineData(0f, 0f, 1f, 240f)]
    [InlineData(1f, 0f, 1f, 300f)]
    public void RgbToHsv_Primaries(float r, float g, float b, float h)
    {
        ColorAssert.Hsv(h, 1f, 1f, UixColorMath.RgbToHsv(new UixColor(r, g, b)));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    [InlineData(1f)]
    public void RgbToHsv_Greys_HueZeroSaturationZero(float v)
    {
        ColorAssert.Hsv(0f, 0f, v, UixColorMath.RgbToHsv(new UixColor(v, v, v)));
    }

    [Fact]
    public void RgbToHsv_Black_SaturationZero()
    {
        UixHsv hsv = UixColorMath.RgbToHsv(UixColor.Black);
        Assert.Equal(0f, hsv.H);
        Assert.Equal(0f, hsv.S);
        Assert.Equal(0f, hsv.V);
    }

    [Fact]
    public void RgbToHsv_ClampsChannelsAndIgnoresAlpha()
    {
        ColorAssert.Hsv(0f, 1f, 1f, UixColorMath.RgbToHsv(new UixColor(2f, -1f, -0.5f, 0.1f)));
        Assert.Equal(UixColorMath.RgbToHsv(new UixColor(0.2f, 0.4f, 0.6f, 1f)), UixColorMath.RgbToHsv(new UixColor(0.2f, 0.4f, 0.6f, 0f)));
    }

    [Fact]
    public void RgbToHsv_HueAlwaysInRange()
    {
        // Red-max with b > g gives a negative intermediate hue that must wrap.
        UixHsv hsv = UixColorMath.RgbToHsv(new UixColor(1f, 0f, 0.5f));
        Assert.InRange(hsv.H, 0f, 360f);
        Assert.Equal(330f, hsv.H, 3);
    }

    [Theory]
    [InlineData(0f, 1f, 1f)]
    [InlineData(15f, 0.3f, 0.9f)]
    [InlineData(95f, 0.75f, 0.4f)]
    [InlineData(200f, 0.5f, 0.5f)]
    [InlineData(239f, 0.62f, 0.95f)]
    [InlineData(330f, 1f, 0.2f)]
    [InlineData(359f, 0.9f, 0.9f)]
    public void HsvRgb_RoundTrip(float h, float s, float v)
    {
        ColorAssert.Hsv(h, s, v, UixColorMath.RgbToHsv(UixColorMath.HsvToRgb(h, s, v)), 2);
    }

    [Theory]
    [InlineData("#6366f1")]
    [InlineData("#09090b")]
    [InlineData("#fafafa")]
    [InlineData("#22c55e")]
    [InlineData("#f59e0b")]
    [InlineData("#808080")]
    [InlineData("#000000")]
    public void RgbHsv_RoundTrip_PreservesHex(string hex)
    {
        UixHsv hsv = UixColorMath.RgbToHsv(UixColor.FromHex(hex));
        Assert.Equal(hex, UixColorMath.HsvToRgb(hsv).ToHex());
    }

    // ---- Hue / Flatten / QuantizeAlpha --------------------------------------------------------------

    [Theory]
    [InlineData(0f, 1f, 0f, 0f)]
    [InlineData(60f, 1f, 1f, 0f)]
    [InlineData(120f, 0f, 1f, 0f)]
    [InlineData(240f, 0f, 0f, 1f)]
    [InlineData(360f, 1f, 0f, 0f)]
    [InlineData(30f, 1f, 0.5f, 0f)]
    public void Hue_IsFullySaturatedFullValue(float h, float r, float g, float b)
    {
        ColorAssert.Rgba(new UixColor(r, g, b, 1f), UixColorMath.Hue(h));
    }

    [Fact]
    public void HueStops_AreTheCssGradient()
    {
        Assert.Equal(7, UixColorMath.HueStops.Count);
        Assert.Equal(new UixColor(1f, 0f, 0f), UixColorMath.HueStops[0]);
        Assert.Equal(new UixColor(1f, 0f, 0f), UixColorMath.HueStops[6]);
        for (int i = 0; i < 6; i++)
        {
            ColorAssert.Rgba(UixColorMath.Hue(i * 60f), UixColorMath.HueStops[i]);
        }
    }

    [Fact]
    public void Flatten_AlphaZero_IsBackground()
    {
        var bg = new UixColor(0.1f, 0.2f, 0.3f, 1f);
        ColorAssert.Rgba(bg, UixColorMath.Flatten(new UixColor(1f, 1f, 1f, 0f), bg));
    }

    [Fact]
    public void Flatten_AlphaOne_IsColourOpaque()
    {
        var bg = new UixColor(0.1f, 0.2f, 0.3f, 1f);
        ColorAssert.Rgba(new UixColor(0.9f, 0.8f, 0.7f, 1f), UixColorMath.Flatten(new UixColor(0.9f, 0.8f, 0.7f, 1f), bg));
    }

    [Fact]
    public void Flatten_AlphaHalf_IsMidpointAndOpaque()
    {
        UixColor flat = UixColorMath.Flatten(new UixColor(1f, 0f, 0f, 0.5f), new UixColor(0f, 0f, 1f, 1f));
        ColorAssert.Rgba(new UixColor(0.5f, 0f, 0.5f, 1f), flat);
    }

    [Fact]
    public void Flatten_ClampsAlpha()
    {
        var bg = new UixColor(0f, 0f, 0f, 1f);
        ColorAssert.Rgba(new UixColor(1f, 1f, 1f, 1f), UixColorMath.Flatten(new UixColor(1f, 1f, 1f, 2f), bg));
        ColorAssert.Rgba(bg, UixColorMath.Flatten(new UixColor(1f, 1f, 1f, -1f), bg));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(1f, 255f)]
    [InlineData(0.2f, 51f)]
    [InlineData(0.4999f, 127f)]
    [InlineData(-1f, 0f)]
    [InlineData(2f, 255f)]
    [InlineData(float.NaN, 0f)]
    public void QuantizeAlpha_SnapsToWholeBytes(float a, float bytes)
    {
        Assert.Equal(bytes / 255f, UixColorMath.QuantizeAlpha(a), 6);
    }

    [Fact]
    public void QuantizeAlpha_ResultIsWholeByteAndIdempotent()
    {
        for (float a = 0f; a <= 1f; a += 0.037f)
        {
            float q = UixColorMath.QuantizeAlpha(a);
            float bytes = q * 255f;
            Assert.Equal(MathF.Round(bytes), bytes, 3);
            Assert.Equal(q, UixColorMath.QuantizeAlpha(q));
        }
    }

    // ---- pointer mapping ----------------------------------------------------------------------------

    [Theory]
    [InlineData(5f, 10f, 0.5f)]
    [InlineData(0f, 10f, 0f)]
    [InlineData(10f, 10f, 1f)]
    [InlineData(-5f, 10f, 0f)]
    [InlineData(15f, 10f, 1f)]
    [InlineData(5f, 0f, 0f)]
    [InlineData(5f, -3f, 0f)]
    [InlineData(0f, 0f, 0f)]
    public void FractionAt_ClampsAndZeroLengthIsZero(float pos, float length, float expected)
    {
        Assert.Equal(expected, UixColorMath.FractionAt(pos, length), 6);
    }

    [Theory]
    [InlineData(0f, 0f, 0f, 1f)]   // top-left: s0 / v1
    [InlineData(100f, 0f, 1f, 1f)] // top-right
    [InlineData(0f, 50f, 0f, 0f)]  // bottom-left
    [InlineData(100f, 50f, 1f, 0f)] // bottom-right
    [InlineData(25f, 10f, 0.25f, 0.8f)]
    [InlineData(-10f, -10f, 0f, 1f)]
    [InlineData(500f, 500f, 1f, 0f)]
    public void AreaAt_SaturationRightValueUp(float x, float y, float s, float v)
    {
        (float S, float V) r = UixColorMath.AreaAt(x, y, 100f, 50f);
        Assert.Equal(s, r.S, 5);
        Assert.Equal(v, r.V, 5);
    }

    [Fact]
    public void AreaAt_ZeroSize_IsTopLeft()
    {
        Assert.Equal((0f, 1f), UixColorMath.AreaAt(10f, 10f, 0f, 0f));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(100f, 180f)]
    [InlineData(200f, 360f)]
    [InlineData(50f, 90f)]
    [InlineData(-5f, 0f)]
    [InlineData(300f, 360f)]
    public void HueAt_MapsBarToDegrees(float x, float h)
    {
        Assert.Equal(h, UixColorMath.HueAt(x, 200f), 4);
    }

    [Fact]
    public void HueAt_ZeroWidth_IsZero()
    {
        Assert.Equal(0f, UixColorMath.HueAt(50f, 0f));
    }

    [Theory]
    [InlineData(0.5f, 0.5f)]
    [InlineData(-1f, 0f)]
    [InlineData(2f, 1f)]
    [InlineData(float.NaN, 0f)]
    public void Clamp01(float v, float expected)
    {
        Assert.Equal(expected, UixColorMath.Clamp01(v));
    }
}

public class UixColorPickerStateTests
{
    [Fact]
    public void FromColor_Indigo_RoundTripsHex()
    {
        UixColorPickerState s = UixColorPickerState.FromColor(UixColor.FromHex("#6366f1"));
        Assert.Equal("#6366f1", s.Hex);
        Assert.Equal(1f, s.A);
        ColorAssert.Rgba(UixColor.FromHex("#6366f1"), s.Color);
        Assert.InRange(s.H, 238f, 240f);
    }

    [Theory]
    [InlineData("#6366f180")]
    [InlineData("#ef444400")]
    [InlineData("#00000099")]
    [InlineData("#18181bf2")]
    [InlineData("#ffffff01")]
    public void FromColor_Translucent_RoundTripsRrggbbaa(string hex)
    {
        UixColorPickerState s = UixColorPickerState.FromColor(UixColor.FromHex(hex));
        Assert.Equal(hex, s.Hex);
    }

    [Fact]
    public void FromColor_ClampsAlpha()
    {
        Assert.Equal(1f, UixColorPickerState.FromColor(new UixColor(1f, 0f, 0f, 3f)).A);
        Assert.Equal(0f, UixColorPickerState.FromColor(new UixColor(1f, 0f, 0f, -3f)).A);
    }

    [Fact]
    public void Color_KeepsHueThroughGrey()
    {
        var s = new UixColorPickerState(200f, 0f, 0.5f, 1f);
        Assert.Equal("#808080", s.Hex);
        Assert.Equal(200f, s.H);
    }

    [Fact]
    public void WithArea_SetsSaturationAndValue_KeepsHueAndAlpha()
    {
        var s = new UixColorPickerState(120f, 0.1f, 0.1f, 0.6f);
        UixColorPickerState r = s.WithArea(25f, 10f, 100f, 50f);
        Assert.Equal(0.25f, r.S, 5);
        Assert.Equal(0.8f, r.V, 5);
        Assert.Equal(120f, r.H);
        Assert.Equal(0.6f, r.A);
        Assert.Equal((0f, 1f), (s.WithArea(0f, 0f, 100f, 50f).S, s.WithArea(0f, 0f, 100f, 50f).V));
        Assert.Equal((1f, 0f), (s.WithArea(999f, 999f, 100f, 50f).S, s.WithArea(999f, 999f, 100f, 50f).V));
    }

    [Fact]
    public void WithHueAt_SetsHueOnly()
    {
        var s = new UixColorPickerState(0f, 0.3f, 0.4f, 0.5f);
        UixColorPickerState r = s.WithHueAt(50f, 200f);
        Assert.Equal(new UixColorPickerState(90f, 0.3f, 0.4f, 0.5f), r);
        Assert.Equal(360f, s.WithHueAt(999f, 200f).H);
        Assert.Equal(0f, s.WithHueAt(-9f, 200f).H);
    }

    [Theory]
    [InlineData(50f, 100f, 128f)]  // 127.5 rounds to even (128)
    [InlineData(1f, 3f, 85f)]
    [InlineData(20f, 100f, 51f)]
    [InlineData(0f, 100f, 0f)]
    [InlineData(150f, 100f, 255f)]
    [InlineData(-3f, 100f, 0f)]
    public void WithAlphaAt_QuantisedToWholeBytes(float x, float width, float bytes)
    {
        var s = new UixColorPickerState(10f, 0.5f, 0.5f, 1f);
        UixColorPickerState r = s.WithAlphaAt(x, width);
        Assert.Equal(bytes / 255f, r.A, 6);
        Assert.Equal(s with { A = r.A }, r);
    }

    [Fact]
    public void WithAlphaAt_ThirdIsExactByte()
    {
        float a = new UixColorPickerState(0f, 0f, 0f, 1f).WithAlphaAt(1f, 3f).A;
        Assert.Equal(a, UixColorMath.QuantizeAlpha(a));
    }

    // ---- Nudge --------------------------------------------------------------------------------------

    private static readonly UixColorPickerState Mid = new(180f, 0.5f, 0.5f, 0.5f);

    [Theory]
    [InlineData(1, 0, false, 0.51f, 0.5f)]
    [InlineData(-1, 0, false, 0.49f, 0.5f)]
    [InlineData(0, 1, false, 0.5f, 0.51f)]
    [InlineData(0, -1, false, 0.5f, 0.49f)]
    [InlineData(1, 1, true, 0.6f, 0.6f)]
    [InlineData(-1, -1, true, 0.4f, 0.4f)]
    [InlineData(0, 0, true, 0.5f, 0.5f)]
    public void Nudge_Area_MovesSaturationAndValue(int dx, int dy, bool shift, float s, float v)
    {
        UixColorPickerState r = Mid.Nudge(UixColorPickerPart.Area, dx, dy, shift);
        Assert.Equal(s, r.S, 5);
        Assert.Equal(v, r.V, 5);
        Assert.Equal(Mid.H, r.H);
        Assert.Equal(Mid.A, r.A);
    }

    [Fact]
    public void Nudge_Area_Clamps()
    {
        var edge = new UixColorPickerState(0f, 0.95f, 0.05f, 1f);
        UixColorPickerState r = edge.Nudge(UixColorPickerPart.Area, 1, -1, shift: true);
        Assert.Equal(1f, r.S);
        Assert.Equal(0f, r.V);
    }

    [Theory]
    [InlineData(1, 0, false, 183.6f)]
    [InlineData(-1, 0, false, 176.4f)]
    [InlineData(0, 1, false, 183.6f)]
    [InlineData(1, 1, false, 187.2f)]
    [InlineData(1, -1, false, 180f)]
    [InlineData(1, 0, true, 216f)]
    [InlineData(-1, -1, true, 108f)]
    public void Nudge_Hue_StepsByFractionOf360(int dx, int dy, bool shift, float h)
    {
        UixColorPickerState r = Mid.Nudge(UixColorPickerPart.Hue, dx, dy, shift);
        Assert.Equal(h, r.H, 3);
        Assert.Equal(Mid with { H = r.H }, r);
    }

    [Theory]
    [InlineData(359f, 1, true, 360f)]
    [InlineData(358f, 1, false, 360f)]
    [InlineData(1f, -1, true, 0f)]
    [InlineData(2f, -1, false, 0f)]
    [InlineData(360f, 1, false, 360f)]
    [InlineData(0f, -1, false, 0f)]
    public void Nudge_Hue_StaysWithin0To360(float start, int dx, bool shift, float h)
    {
        UixColorPickerState r = (Mid with { H = start }).Nudge(UixColorPickerPart.Hue, dx, 0, shift);
        Assert.Equal(h, r.H, 3);
        Assert.InRange(r.H, 0f, 360f);
    }

    [Theory]
    [InlineData(0.5f, 1, 0, false, 0.51f)]
    [InlineData(0.5f, 0, -1, false, 0.49f)]
    [InlineData(0.5f, 1, 1, true, 0.7f)]
    [InlineData(0.95f, 1, 0, true, 1f)]
    [InlineData(0.05f, -1, 0, true, 0f)]
    public void Nudge_Alpha_SumsAndClamps(float a, int dx, int dy, bool shift, float expected)
    {
        UixColorPickerState r = (Mid with { A = a }).Nudge(UixColorPickerPart.Alpha, dx, dy, shift);
        Assert.Equal(expected, r.A, 5);
        Assert.Equal(Mid.H, r.H);
        Assert.Equal(Mid.S, r.S);
        Assert.Equal(Mid.V, r.V);
    }

    [Theory]
    [InlineData(1, 0, false)]
    [InlineData(-1, 1, true)]
    public void Nudge_Swatches_IsNoOp(int dx, int dy, bool shift)
    {
        Assert.Equal(Mid, Mid.Nudge(UixColorPickerPart.Swatches, dx, dy, shift));
    }

    [Fact]
    public void StepConstants()
    {
        Assert.Equal(0.01f, UixColorPickerState.Step);
        Assert.Equal(0.1f, UixColorPickerState.ShiftStep);
    }

    // ---- TryParse -----------------------------------------------------------------------------------

    [Theory]
    [InlineData("#6366f1", "#6366f1")]
    [InlineData("6366f1", "#6366f1")]
    [InlineData("#6366F1", "#6366f1")]
    [InlineData("  #6366f1  ", "#6366f1")]
    [InlineData("#fff", "#ffffff")]
    [InlineData("#f008", "#ff000088")]
    [InlineData("#6366f180", "#6366f180")]
    [InlineData("#000000ff", "#000000")]
    public void TryParse_Valid(string input, string hex)
    {
        UixColorPickerState? s = UixColorPickerState.TryParse(input);
        Assert.NotNull(s);
        Assert.Equal(hex, s!.Value.Hex);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#")]
    [InlineData("#12")]
    [InlineData("#12345")]
    [InlineData("#1234567")]
    [InlineData("#123456789")]
    [InlineData("#ggg")]
    [InlineData("#zz66f1")]
    [InlineData("red")]
    public void TryParse_Invalid_IsNull(string? input)
    {
        Assert.Null(UixColorPickerState.TryParse(input));
    }
}

public class UixColorPickerLayoutTests
{
    private static UixColorPickerLayout Default(int swatches = 15) => UixColorPickerLayout.Create(260f, 12f, 28f, swatches);

    [Fact]
    public void Create_StacksPartsWithGaps()
    {
        UixColorPickerLayout l = Default();
        Assert.Equal(260f, l.Width);
        Assert.Equal(new UixLayoutRect(0f, 0f, 260f, 160f), l.Area);
        Assert.Equal(new UixLayoutRect(0f, 172f, 260f, 14f), l.Hue);
        Assert.Equal(new UixLayoutRect(0f, 198f, 260f, 14f), l.Alpha);
        // Row of 36 (preview taller than the 28 input): input centred, preview at top.
        Assert.Equal(new UixLayoutRect(0f, 224f, 36f, 36f), l.Preview);
        Assert.Equal(new UixLayoutRect(44f, 228f, 216f, 28f), l.Hex);
    }

    [Fact]
    public void Create_TallerInput_CentresPreview()
    {
        UixColorPickerLayout l = UixColorPickerLayout.Create(260f, 12f, 40f, 0);
        Assert.Equal(new UixLayoutRect(0f, 226f, 36f, 36f), l.Preview);
        Assert.Equal(new UixLayoutRect(44f, 224f, 216f, 40f), l.Hex);
        Assert.Equal(264f, l.Height);
    }

    [Fact]
    public void Create_FifteenSwatches_NinePerRowTwoRows()
    {
        UixColorPickerLayout l = Default();
        Assert.Equal(15, l.SwatchCount);
        Assert.Equal(9, l.SwatchesPerRow);
        Assert.Equal(new UixLayoutRect(0f, 272f, 22f, 22f), l.Swatch(0));
        Assert.Equal(new UixLayoutRect(28f, 272f, 22f, 22f), l.Swatch(1));
        Assert.Equal(new UixLayoutRect(224f, 272f, 22f, 22f), l.Swatch(8));
        Assert.Equal(new UixLayoutRect(0f, 300f, 22f, 22f), l.Swatch(9));
        Assert.Equal(new UixLayoutRect(140f, 300f, 22f, 22f), l.Swatch(14));
        // 260 (row) + 12 (gap) + 2 rows of 22 + one 6 gap.
        Assert.Equal(322f, l.Height);
        Assert.True(l.Swatch(8).Right <= l.Width);
    }

    [Fact]
    public void Create_ZeroSwatches_EndsAtInputRow()
    {
        UixColorPickerLayout l = Default(0);
        Assert.Equal(0, l.SwatchCount);
        Assert.Equal(260f, l.Height);
        Assert.Null(l.HitTest(5f, 265f));
    }

    [Fact]
    public void Create_NegativeSwatchCount_IsZero()
    {
        UixColorPickerLayout l = Default(-4);
        Assert.Equal(0, l.SwatchCount);
        Assert.Equal(260f, l.Height);
    }

    [Fact]
    public void Create_ExactlyOneRow()
    {
        UixColorPickerLayout l = Default(9);
        Assert.Equal(260f + 12f + 22f, l.Height);
    }

    [Fact]
    public void Create_ClampsNegativeInputsAndKeepsAtLeastOneSwatchPerRow()
    {
        UixColorPickerLayout l = UixColorPickerLayout.Create(-10f, -5f, -3f, 2);
        Assert.Equal(0f, l.Width);
        Assert.Equal(1, l.SwatchesPerRow);
        Assert.Equal(0f, l.Hex.Width);
        Assert.Equal(new UixLayoutRect(0f, 160f, 0f, 14f), l.Hue);
        Assert.Equal(0f, l.Swatch(0).X);
        Assert.Equal(l.Swatch(0).Y + 28f, l.Swatch(1).Y);
    }

    [Theory]
    [InlineData(0f, 0f, UixColorPickerPart.Area, -1)]
    [InlineData(259.9f, 159.9f, UixColorPickerPart.Area, -1)]
    [InlineData(10f, 172f, UixColorPickerPart.Hue, -1)]
    [InlineData(10f, 185.9f, UixColorPickerPart.Hue, -1)]
    [InlineData(10f, 198f, UixColorPickerPart.Alpha, -1)]
    [InlineData(10f, 211.9f, UixColorPickerPart.Alpha, -1)]
    [InlineData(5f, 275f, UixColorPickerPart.Swatches, 0)]
    [InlineData(30f, 275f, UixColorPickerPart.Swatches, 1)]
    [InlineData(230f, 290f, UixColorPickerPart.Swatches, 8)]
    [InlineData(1f, 301f, UixColorPickerPart.Swatches, 9)]
    [InlineData(150f, 310f, UixColorPickerPart.Swatches, 14)]
    [InlineData(23f, 275f, UixColorPickerPart.Swatches, 0)]  // gap between swatches 0 and 1: swatch 0's half (ST-03 slop)
    [InlineData(5f, 296f, UixColorPickerPart.Swatches, 0)]   // gap between swatch rows: row 0's half (ST-03 slop)
    public void HitTest_Parts(float x, float y, UixColorPickerPart part, int swatch)
    {
        Assert.Equal((part, swatch), Default().HitTest(x, y));
    }

    [Theory]
    [InlineData(10f, 160f)]   // gap below area (right / bottom edges exclusive)
    [InlineData(10f, 171.9f)] // gap below area
    [InlineData(10f, 186f)]   // gap below hue
    [InlineData(10f, 212f)]   // gap below alpha
    [InlineData(10f, 240f)]   // preview (not a hit part)
    [InlineData(100f, 240f)]  // hex input (not a hit part)
    [InlineData(10f, 266f)]   // gap above swatches
    [InlineData(170f, 305f)]  // where a 16th swatch would be
    [InlineData(260f, 10f)]   // right of area
    [InlineData(-1f, 10f)]
    [InlineData(10f, -1f)]
    [InlineData(10f, 400f)]
    public void HitTest_GapsAndNonInteractive_AreNull(float x, float y)
    {
        Assert.Null(Default().HitTest(x, y));
    }

    // ---------- SwatchHit (ST-03 / D27: half-gap slop, clipped to the picker) ----------

    [Theory]
    [InlineData(0, 0f, 269f, 25f, 28f)]    // left edge clipped at 0, grows up 3 and down to mid-gap
    [InlineData(1, 25f, 269f, 28f, 28f)]   // inner swatch: 22 + 3 on every side
    [InlineData(8, 221f, 269f, 28f, 28f)]  // last in row: 249 is inside the 260 picker
    [InlineData(9, 0f, 297f, 25f, 25f)]    // second row: bottom clipped at the picker's 322
    [InlineData(14, 137f, 297f, 28f, 25f)]
    public void SwatchHit_DefaultLayout(int index, float x, float y, float w, float h)
    {
        Assert.Equal(new UixLayoutRect(x, y, w, h), Default().SwatchHit(index));
    }

    [Fact]
    public void SwatchHit_SingleSwatch_ClippedToPickerBottom()
    {
        Assert.Equal(new UixLayoutRect(0f, 269f, 25f, 25f), Default(1).SwatchHit(0));
    }

    [Fact]
    public void SwatchHit_NarrowPicker_ClippedToPickerRight()
    {
        UixColorPickerLayout l = UixColorPickerLayout.Create(50f, 12f, 28f, 2);
        Assert.Equal(2, l.SwatchesPerRow);
        Assert.Equal(new UixLayoutRect(25f, 269f, 25f, 25f), l.SwatchHit(1));
    }

    [Fact]
    public void SwatchHit_NeighboursMeetMidGap()
    {
        UixColorPickerLayout l = Default();
        Assert.Equal(25f, l.SwatchHit(0).Right);
        Assert.Equal(l.SwatchHit(0).Right, l.SwatchHit(1).X);
        Assert.Equal(297f, l.SwatchHit(0).Bottom);
        Assert.Equal(l.SwatchHit(0).Bottom, l.SwatchHit(9).Y);
    }

    [Theory]
    [InlineData(24.9f, 275f, 0)]
    [InlineData(25f, 275f, 1)]
    [InlineData(5f, 296.9f, 0)]
    [InlineData(5f, 297f, 9)]
    [InlineData(5f, 269f, 0)]
    [InlineData(164.9f, 305f, 14)]
    public void HitTest_SwatchSlopBoundaries_Hit(float x, float y, int swatch)
    {
        Assert.Equal((UixColorPickerPart.Swatches, swatch), Default().HitTest(x, y));
    }

    [Theory]
    [InlineData(5f, 268.9f)]  // above the first row's 3 slop
    [InlineData(165f, 305f)]  // right of the last swatch's slop (right edge exclusive)
    [InlineData(-0.1f, 275f)] // left of the picker
    public void HitTest_SwatchSlopBoundaries_Miss(float x, float y)
    {
        Assert.Null(Default().HitTest(x, y));
    }

    [Theory]
    [InlineData(260f, 12f, 28f, 15)]
    [InlineData(260f, 12f, 28f, 1)]
    [InlineData(260f, 12f, 28f, 9)]
    [InlineData(260f, 12f, 28f, 30)]
    [InlineData(50f, 12f, 28f, 2)]
    [InlineData(50f, 12f, 28f, 5)]
    [InlineData(22f, 12f, 28f, 3)]
    [InlineData(200f, 4f, 28f, 12)]
    [InlineData(200f, 0f, 28f, 12)]
    [InlineData(311f, 6f, 40f, 17)]
    public void SwatchHit_NeverOverlapsAndStaysInsidePicker(float width, float gap, float input, int count)
    {
        UixColorPickerLayout l = UixColorPickerLayout.Create(width, gap, input, count);
        var picker = new UixLayoutRect(0f, 0f, l.Width, l.Height);
        for (int i = 0; i < l.SwatchCount; i++)
        {
            UixLayoutRect a = l.SwatchHit(i);
            UixLayoutRect s = l.Swatch(i);
            Assert.True(a.X >= 0f && a.Right <= picker.Right + 1e-3f && a.Bottom <= picker.Bottom + 1e-3f, $"hit {i} {a} leaves picker {picker}");
            Assert.True(a.Y >= l.Hex.Bottom - 1e-3f, $"hit {i} {a} reaches the input row (bottom {l.Hex.Bottom})");
            Assert.True(a.X <= s.X && a.Y <= s.Y && a.Right >= s.Right && a.Bottom >= s.Bottom, $"hit {i} {a} smaller than drawn {s}");
            for (int j = i + 1; j < l.SwatchCount; j++)
            {
                UixLayoutRect b = l.SwatchHit(j);
                bool overlap = a.X < b.Right && b.X < a.Right && a.Y < b.Bottom && b.Y < a.Bottom;
                Assert.False(overlap, $"hits {i} {a} and {j} {b} overlap");
            }
        }
    }

    [Fact]
    public void LayoutRect_EdgesAndContains()
    {
        var r = new UixLayoutRect(10f, 20f, 30f, 40f);
        Assert.Equal(40f, r.Right);
        Assert.Equal(60f, r.Bottom);
        Assert.True(r.Contains(10f, 20f));
        Assert.True(r.Contains(39.9f, 59.9f));
        Assert.False(r.Contains(40f, 30f));
        Assert.False(r.Contains(20f, 60f));
        Assert.False(r.Contains(9.9f, 30f));
    }
}

public class UixContrastTests
{
    [Theory]
    [InlineData(21f, UixContrastRating.Aaa)]
    [InlineData(7f, UixContrastRating.Aaa)]
    [InlineData(6.999f, UixContrastRating.Aa)]
    [InlineData(4.5f, UixContrastRating.Aa)]
    [InlineData(4.499f, UixContrastRating.AaLarge)]
    [InlineData(3f, UixContrastRating.AaLarge)]
    [InlineData(2.999f, UixContrastRating.Fail)]
    [InlineData(1f, UixContrastRating.Fail)]
    [InlineData(0f, UixContrastRating.Fail)]
    [InlineData(float.NaN, UixContrastRating.Fail)]
    public void Rate_Thresholds(float ratio, UixContrastRating expected)
    {
        Assert.Equal(expected, UixContrast.Rate(ratio));
    }

    [Theory]
    [InlineData(UixContrastRating.Aaa, "AAA")]
    [InlineData(UixContrastRating.Aa, "AA")]
    [InlineData(UixContrastRating.AaLarge, "AA large")]
    [InlineData(UixContrastRating.Fail, "fail")]
    public void Label(UixContrastRating rating, string expected)
    {
        Assert.Equal(expected, UixContrast.Label(rating));
    }

    [Theory]
    [InlineData(4.52f, "4.52 AA")]
    [InlineData(21f, "21.00 AAA")]
    [InlineData(7f, "7.00 AAA")]
    [InlineData(3.1f, "3.10 AA large")]
    [InlineData(1f, "1.00 fail")]
    [InlineData(4.5f, "4.50 AA")]
    public void Describe_TwoDecimalsInvariantPlusLabel(float ratio, string expected)
    {
        Assert.Equal(expected, UixContrast.Describe(ratio));
    }

    [Theory]
    [InlineData(2.999f, "2.99 fail")]
    [InlineData(4.499f, "4.49 AA large")]
    [InlineData(6.999f, "6.99 AA")]
    [InlineData(4.5f, "4.50 AA")]
    [InlineData(4.52f, "4.52 AA")]
    [InlineData(7f, "7.00 AAA")]
    public void Describe_TruncatesAndAgreesWithRating(float ratio, string expected)
    {
        Assert.Equal(expected, UixContrast.Describe(ratio));
    }

    [Fact]
    public void Describe_JustBelowThreshold_NeverShowsTheThreshold()
    {
        // 4.4999995f converts to decimal as 4.500000; the display must still read below 4.50.
        Assert.Equal("4.49 AA large", UixContrast.Describe(MathF.BitDecrement(4.5f)));
    }

    [Fact]
    public void Describe_Truncation_IgnoresCurrentCulture()
    {
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            Assert.Equal("2.99 fail", UixContrast.Describe(2.999f));
            Assert.Equal("4.49 AA large", UixContrast.Describe(4.499f));
            Assert.Equal("6.99 AA", UixContrast.Describe(6.999f));
            Assert.Equal("4.50 AA", UixContrast.Describe(4.5f));
            Assert.Equal("7.00 AAA", UixContrast.Describe(7f));
            Assert.Equal("4.49 AA large", UixContrast.Describe(MathF.BitDecrement(4.5f)));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Describe_NonFinite_DoesNotThrow()
    {
        string nan = UixContrast.Describe(float.NaN);
        string inf = UixContrast.Describe(float.PositiveInfinity);
        string negInf = UixContrast.Describe(float.NegativeInfinity);
        string huge = UixContrast.Describe(float.MaxValue);
        Assert.EndsWith(" fail", nan);
        Assert.EndsWith(" AAA", inf);
        Assert.EndsWith(" fail", negInf);
        Assert.EndsWith(" AAA", huge);
    }

    [Fact]
    public void Describe_IgnoresCurrentCulture()
    {
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            Assert.Equal("4.52 AA", UixContrast.Describe(4.52f));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Against_OpaqueColour_IsPlainContrastRatio()
    {
        Assert.Equal(21f, UixContrast.Against(UixColor.White, UixColor.Black), 3);
        var c = UixColor.FromHex("#6366f1");
        var bg = UixColor.FromHex("#09090b");
        Assert.Equal(UixColor.ContrastRatio(c, bg), UixContrast.Against(c, bg), 5);
    }

    [Fact]
    public void Against_FullyTransparent_IsOne()
    {
        Assert.Equal(1f, UixContrast.Against(new UixColor(1f, 1f, 1f, 0f), UixColor.Black), 5);
    }

    [Fact]
    public void Against_Translucent_FlattensFirst()
    {
        var token = new UixColor(1f, 1f, 1f, 0.5f);
        float flattened = UixContrast.Against(token, UixColor.Black);
        Assert.Equal(UixColor.ContrastRatio(new UixColor(0.5f, 0.5f, 0.5f, 1f), UixColor.Black), flattened, 4);
        // The raw ratio ignores alpha (21); flattening must lower it.
        Assert.True(flattened < UixColor.ContrastRatio(token, UixColor.Black) - 1f);
    }

    [Fact]
    public void Against_OverlayToken_OnBackground()
    {
        UixColorTokens c = UixDefaultTheme.Dark.Colors;
        float r = UixContrast.Against(c.Overlay, c.Background);
        Assert.Equal(UixColor.ContrastRatio(UixColorMath.Flatten(c.Overlay, c.Background), c.Background), r, 5);
        Assert.InRange(r, 1f, 1.2f);
    }
}
