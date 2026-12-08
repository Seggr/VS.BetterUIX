using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixSlotTagLayoutTests
{
    private static readonly UixRect Slot = new(0, 0, 48, 48);

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 3)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    [Fact]
    public void Compute_WithIcon_Scale1_ExactNumbers()
    {
        UixSlotTagGeometry g = UixSlotTagLayout.Compute(Slot, 12f, true, 1f);
        AssertRect(new UixRect(2, 1, 31, 14), g.Tag);
        Assert.Equal(5f, g.TextX);
        Assert.Equal(24f, g.IconCenterX);
        Assert.Equal(8f, g.CenterY);
    }

    [Fact]
    public void Compute_Scale2_WidthClampedToSlot()
    {
        UixSlotTagGeometry g = UixSlotTagLayout.Compute(Slot, 12f, true, 2f);
        AssertRect(new UixRect(4, 2, 40, 28), g.Tag);
        Assert.Equal(10f, g.TextX);
        Assert.Equal(26f, g.IconCenterX);
        Assert.Equal(16f, g.CenterY);
    }

    [Fact]
    public void Compute_LongText_ClampedIconStaysInside()
    {
        UixSlotTagGeometry g = UixSlotTagLayout.Compute(Slot, 60f, true, 1f);
        Assert.Equal(44f, g.Tag.Width);
        Assert.Equal(37f, g.IconCenterX);
        Assert.True(g.IconCenterX + UixSlotTagLayout.IconSize / 2f <= g.Tag.Right);
    }

    [Fact]
    public void Compute_NoIcon()
    {
        UixSlotTagGeometry g = UixSlotTagLayout.Compute(Slot, 12f, false, 1f);
        Assert.Equal(18f, g.Tag.Width);
        Assert.Equal(0f, g.IconCenterX);
        Assert.Equal(5f, g.TextX);
    }

    [Fact]
    public void Compute_NaNText_WithIcon_IconOnly()
    {
        UixSlotTagGeometry g = UixSlotTagLayout.Compute(Slot, float.NaN, true, 1f);
        Assert.Equal(18f, g.Tag.Width);
        Assert.Equal(11f, g.IconCenterX);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(0f)]
    [InlineData(-2f)]
    public void Compute_InvalidScale_UsesOne(float scale)
    {
        Assert.Equal(UixSlotTagLayout.Compute(Slot, 12f, true, 1f), UixSlotTagLayout.Compute(Slot, 12f, true, scale));
    }

    [Fact]
    public void Compute_OffsetSlot_TranslatesTag()
    {
        UixSlotTagGeometry g = UixSlotTagLayout.Compute(new UixRect(100, 200, 48, 48), 12f, true, 1f);
        AssertRect(new UixRect(102, 201, 31, 14), g.Tag);
        Assert.Equal(105f, g.TextX);
        Assert.Equal(124f, g.IconCenterX);
        Assert.Equal(208f, g.CenterY);
    }

    /// <summary>The tag text is 12 (TY-01 floor; was 10) and, centred on CenterY, fits inside the 14 px tag at any scale.</summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(2f)]
    public void FontSize_Is12_FitsTagHeight(float scale)
    {
        Assert.Equal(12f, UixSlotTagLayout.FontSize);
        Assert.Equal(14f, UixSlotTagLayout.Height);
        UixSlotTagGeometry g = UixSlotTagLayout.Compute(Slot, 12f, true, scale);
        float half = UixSlotTagLayout.FontSize * scale / 2f;
        Assert.True(g.CenterY - half >= g.Tag.Y, $"text top {g.CenterY - half} above tag top {g.Tag.Y}");
        Assert.True(g.CenterY + half <= g.Tag.Y + g.Tag.Height, $"text bottom {g.CenterY + half} below tag bottom {g.Tag.Y + g.Tag.Height}");
    }
}
