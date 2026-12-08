using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>The icon size scale (<see cref="UixIconScale"/>): snapping to the steps and the device-pixel stroke rule.</summary>
public class UixIconScaleTests
{
    [Fact]
    public void Steps_Ascending()
    {
        Assert.Equal(new[] { 12f, 14f, 16f, 18f, 20f, 24f }, UixIconScale.Steps);
        Assert.Equal(24f, UixIconScale.ViewBox);
    }

    [Theory]
    [InlineData(19f, 20f)]
    [InlineData(15f, 16f)]
    [InlineData(14.25f, 14f)]
    [InlineData(16.15f, 16f)]
    [InlineData(10f, 12f)]
    [InlineData(11f, 12f)]
    [InlineData(13f, 14f)]
    [InlineData(17f, 18f)]
    [InlineData(21f, 20f)]
    [InlineData(22f, 24f)]
    [InlineData(26f, 24f)]
    [InlineData(28f, 24f)]
    [InlineData(0f, 16f)]
    [InlineData(float.NaN, 16f)]
    [InlineData(-1f, 16f)]
    public void Snap(float size, float expected)
        => Assert.Equal(expected, UixIconScale.Snap(size));

    [Theory]
    [InlineData(2f, 16f, 1f)]
    [InlineData(2f, 24f, 2f)]
    [InlineData(2f, 18f, 2f)]
    [InlineData(2f, 20f, 2f)]
    [InlineData(2f, 12f, 1f)]
    [InlineData(3f, 16f, 2f)]
    [InlineData(2.5f, 12f, 1f)]
    [InlineData(2f, 36f, 3f)]
    [InlineData(2f, 0f, 0f)]
    [InlineData(2f, float.NaN, 0f)]
    [InlineData(0f, 16f, 0f)]
    public void StrokePx(float viewBoxStroke, float devicePx, float expected)
        => Assert.Equal(expected, UixIconScale.StrokePx(viewBoxStroke, devicePx));

    [Theory]
    [InlineData(2.0, 16f, 1.5)]
    [InlineData(2.0, 24f, 2.0)]
    [InlineData(2.0, 18f, 2.6667)]
    [InlineData(3.0, 16f, 3.0)]
    [InlineData(2.0, 0f, 2.0)]
    public void ViewBoxStroke(double viewBoxStroke, float devicePx, double expected)
        => Assert.Equal(expected, UixIconScale.ViewBoxStroke(viewBoxStroke, devicePx), 4);

    [Theory]
    [InlineData(UixButtonSize.Sm, 14f)]
    [InlineData(UixButtonSize.Md, 16f)]
    [InlineData(UixButtonSize.Lg, 20f)]
    public void ButtonIconSize_DarkTheme_OnTheScale(UixButtonSize size, float expected)
        => Assert.Equal(expected, UixButton.IconSize(size, UixDefaultTheme.Dark));
}
