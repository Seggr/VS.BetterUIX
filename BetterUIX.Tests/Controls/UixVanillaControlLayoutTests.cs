using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>Batch 7c castable vanilla control geometry (<see cref="UixVanillaControlLayout"/>), exact numbers.</summary>
public class UixVanillaControlLayoutTests
{
    private static void AssertRect(UixRect expected, UixRect actual, int precision = 4)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    private static readonly UixRect SliderBounds = new(100, 50, 200, 30);

    [Fact]
    public void Constants()
    {
        Assert.Equal(4f, UixVanillaControlLayout.ToggleIconInset);
        Assert.Equal(20f, UixVanillaControlLayout.DropDownArrowWidth);
        Assert.Equal(12f, UixVanillaControlLayout.DropDownChevronSize);
        Assert.Equal(30f, UixVanillaControlLayout.ListLineHeight);
        Assert.Equal(5f, UixVanillaControlLayout.ListTextInset);
        Assert.Equal(2f, UixVanillaControlLayout.ListRowInset);
        Assert.Equal(10f, UixVanillaControlLayout.ListCheckGap);
        Assert.Equal(4f, UixVanillaControlLayout.ListCheckInset);
        Assert.Equal(10f, UixVanillaControlLayout.ListScrollbarWidth);
        Assert.Equal(4f, UixVanillaControlLayout.SliderPadding);
        Assert.Equal(15f, UixVanillaControlLayout.SliderHandleWidth);
        Assert.Equal(6f, UixVanillaControlLayout.SliderTrackHeight);
        Assert.Equal(16f, UixVanillaControlLayout.SliderThumbSize);
        Assert.Equal(6f, UixVanillaControlLayout.SliderBubbleGap);
        Assert.Equal(7f, UixVanillaControlLayout.SliderBubblePaddingX);
        Assert.Equal(3f, UixVanillaControlLayout.SliderBubblePaddingY);
    }

    // ---------- Slider ----------

    [Fact]
    public void Slider_Midpoint_ExactNumbers()
    {
        UixSliderControlGeometry g = UixVanillaControlLayout.Slider(SliderBounds, 4, 15, 12, 0, 24, 6, 16);
        AssertRect(new UixRect(104, 62, 184.5f, 6), g.Track);
        AssertRect(new UixRect(104, 62, 92.25f, 6), g.Fill);
        AssertRect(new UixRect(188.25f, 57, 16, 16), g.Thumb);
        Assert.Equal(196.25f, g.ThumbCenterX, 4);
        Assert.Equal(0.5f, g.Fraction, 4);
    }

    [Fact]
    public void Slider_ValueAboveMax_ClampsToEnd()
    {
        UixSliderControlGeometry g = UixVanillaControlLayout.Slider(SliderBounds, 4, 15, 30, 0, 24, 6, 16);
        Assert.Equal(1f, g.Fraction);
        Assert.Equal(184.5f, g.Fill.Width, 4);
        Assert.Equal(288.5f, g.ThumbCenterX, 4);
    }

    [Fact]
    public void Slider_ValueBelowMin_ClampsToStart()
    {
        UixSliderControlGeometry g = UixVanillaControlLayout.Slider(SliderBounds, 4, 15, -5, 0, 24, 6, 16);
        Assert.Equal(0f, g.Fraction);
        Assert.Equal(0f, g.Fill.Width);
        Assert.Equal(104f, g.ThumbCenterX, 4);
        AssertRect(new UixRect(96, 57, 16, 16), g.Thumb);
    }

    [Fact]
    public void Slider_EmptyRange_FractionZero()
    {
        UixSliderControlGeometry g = UixVanillaControlLayout.Slider(SliderBounds, 4, 15, 12, 24, 24, 6, 16);
        Assert.Equal(0f, g.Fraction);
        Assert.Equal(0f, g.Fill.Width);
        Assert.Equal(0f, UixVanillaControlLayout.Slider(SliderBounds, 4, 15, 12, 30, 10, 6, 16).Fraction);
    }

    [Fact]
    public void Slider_TrackTallerThanBounds_ClampedToBoundsHeight()
    {
        UixSliderControlGeometry g = UixVanillaControlLayout.Slider(SliderBounds, 4, 15, 12, 0, 24, 50, 16);
        AssertRect(new UixRect(104, 50, 184.5f, 30), g.Track);
    }

    [Fact]
    public void Slider_NonFiniteOrNegativeInputs_Sanitised()
    {
        UixSliderControlGeometry g = UixVanillaControlLayout.Slider(SliderBounds, float.NaN, -15, 12, 0, 24, float.NaN, -16);
        AssertRect(new UixRect(100, 65, 200, 0), g.Track);
        AssertRect(new UixRect(200, 65, 0, 0), g.Thumb);
        Assert.Equal(200f, g.ThumbCenterX, 4);
        UixSliderControlGeometry narrow = UixVanillaControlLayout.Slider(new UixRect(0, 0, 5, 10), 4, 15, 12, 0, 24, 6, 16);
        Assert.Equal(0f, narrow.Track.Width);
    }

    [Theory]
    [InlineData(15, 10, 20, 0.5f)]
    [InlineData(-5, 0, 10, 0f)]
    [InlineData(30, 0, 10, 1f)]
    [InlineData(5, 10, 10, 0f)]
    [InlineData(5, 10, 0, 0f)]
    [InlineData(0, -10, 10, 0.5f)]
    [InlineData(int.MaxValue, int.MinValue, int.MaxValue, 1f)]
    public void SliderFraction_ExactNumbers(int value, int min, int max, float expected)
    {
        Assert.Equal(expected, UixVanillaControlLayout.SliderFraction(value, min, max), 5);
    }

    [Fact]
    public void SliderBubble_CentredAboveSlider_WholePixels()
    {
        AssertRect(new UixRect(174, 20, 44, 24), UixVanillaControlLayout.SliderBubble(196.25f, 50, 30, 18, 1));
        // Unit 2: paddings and gap doubled.
        AssertRect(new UixRect(167, 8, 58, 30), UixVanillaControlLayout.SliderBubble(196.25f, 50, 30, 18, 2));
        // Negative / NaN text sizes count as 0; NaN unit counts as 1.
        AssertRect(new UixRect(89, 38, 14, 6), UixVanillaControlLayout.SliderBubble(96, 50, -5, float.NaN, float.NaN));
    }

    // ---------- Toggle / dropdown / list ----------

    [Fact]
    public void ToggleIconRect_ExactNumbers()
    {
        AssertRect(new UixRect(14, 24, 22, 18), UixVanillaControlLayout.ToggleIconRect(new UixRect(10, 20, 30, 26), 1));
        AssertRect(new UixRect(18, 28, 14, 10), UixVanillaControlLayout.ToggleIconRect(new UixRect(10, 20, 30, 26), 2));
        AssertRect(new UixRect(4, 4, 0, 0), UixVanillaControlLayout.ToggleIconRect(new UixRect(0, 0, 6, 6), 1));
        AssertRect(new UixRect(14, 24, 22, 18), UixVanillaControlLayout.ToggleIconRect(new UixRect(10, 20, 30, 26), float.NaN));
    }

    [Fact]
    public void DropDownArrowRect_ExactNumbers()
    {
        AssertRect(new UixRect(180, 0, 20, 30), UixVanillaControlLayout.DropDownArrowRect(new UixRect(0, 0, 200, 30), 1));
        AssertRect(new UixRect(185, 0, 15, 30), UixVanillaControlLayout.DropDownArrowRect(new UixRect(0, 0, 200, 30), 0.75f));
        AssertRect(new UixRect(0, 0, 10, 30), UixVanillaControlLayout.DropDownArrowRect(new UixRect(0, 0, 10, 30), 1));
        AssertRect(new UixRect(180, 0, 20, 30), UixVanillaControlLayout.DropDownArrowRect(new UixRect(0, 0, 200, 30), float.NaN));
        AssertRect(new UixRect(-5, 0, 0, 30), UixVanillaControlLayout.DropDownArrowRect(new UixRect(0, 0, -5, 30), 1));
    }

    [Fact]
    public void ListRowRect_ExactNumbers()
    {
        AssertRect(new UixRect(12, 102, 196, 26), UixVanillaControlLayout.ListRowRect(10, 40, 200, 2, 1, 0, false));
        AssertRect(new UixRect(12, 102, 186, 26), UixVanillaControlLayout.ListRowRect(10, 40, 200, 2, 1, 0, true));
        AssertRect(new UixRect(12, 87, 196, 26), UixVanillaControlLayout.ListRowRect(10, 40, 200, 2, 1, 15, false));
        AssertRect(new UixRect(11.5f, 86.5f, 197, 19.5f), UixVanillaControlLayout.ListRowRect(10, 40, 200, 2, 0.75f, 0, false));
        AssertRect(new UixRect(12, 42, 196, 26), UixVanillaControlLayout.ListRowRect(10, 40, 200, 0, float.NaN, float.NaN, false));
        AssertRect(new UixRect(12, 42, 0, 26), UixVanillaControlLayout.ListRowRect(10, 40, 3, 0, 1, 0, true));
    }

    [Fact]
    public void ListCheckRect_ExactNumbers()
    {
        AssertRect(new UixRect(16, 108, 14, 14), UixVanillaControlLayout.ListCheckRect(new UixRect(12, 102, 196, 26), 14, 1));
        AssertRect(new UixRect(15, 108, 14, 14), UixVanillaControlLayout.ListCheckRect(new UixRect(12, 102, 196, 26), 14, 0.75f));
        AssertRect(new UixRect(16, 115, 0, 0), UixVanillaControlLayout.ListCheckRect(new UixRect(12, 102, 196, 26), float.NaN, 1));
        AssertRect(new UixRect(16, 115, 0, 0), UixVanillaControlLayout.ListCheckRect(new UixRect(12, 102, 196, 26), -4, 1));
    }

    [Fact]
    public void ListTextX_ExactNumbers()
    {
        Assert.Equal(17f, UixVanillaControlLayout.ListTextX(12, false, 14, 1), 4);
        Assert.Equal(41f, UixVanillaControlLayout.ListTextX(12, true, 14, 1), 4);
        Assert.Equal(37.25f, UixVanillaControlLayout.ListTextX(12, true, 14, 0.75f), 4);
        Assert.Equal(27f, UixVanillaControlLayout.ListTextX(12, true, float.NaN, 1), 4);
        Assert.Equal(17f, UixVanillaControlLayout.ListTextX(12, false, 14, float.NaN), 4);
    }
}
