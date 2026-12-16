using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Tests.Vanilla;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <see cref="UixTextOutline"/>: a text class's outline read from its border fields (<see cref="UixVisual.BorderColor"/> /
/// <see cref="UixVisual.BorderWidth"/>), the width rounded per GUI scale (<c>UixPixel.Line</c>, R3), <see cref="UixTextOutline.None"/>
/// for a zero / non-finite width or a transparent colour, the visual's opacity NOT applied.
/// </summary>
public class UixTextOutlineTests
{
    private static readonly UixColor Black = new(0f, 0f, 0f, 1f);

    private static UixVisual Text(UixColor border, float width, float opacity = 1f)
        => new() { TextColor = UixColor.White, BorderColor = border, BorderWidth = width, Opacity = opacity };

    [Theory]
    [InlineData(1.5f, 1f, 2f)]   // R3 round half up
    [InlineData(1.5f, 2f, 3f)]
    [InlineData(1.5f, 1.5f, 2f)] // 2.25 -> 2
    [InlineData(1f, 1f, 1f)]
    [InlineData(1f, 3f, 3f)]
    [InlineData(0.2f, 1f, 1f)]   // positive but below 1 px: the minimum line width
    [InlineData(3f, 1f, 3f)]
    public void Of_RoundsWidthPerScale(float unscaled, float scale, float expected)
    {
        UixTextOutline o = UixTextOutline.Of(Text(Black, unscaled), scale);
        Assert.Equal(new UixTextOutline(Black, expected), o);
        Assert.True(o.IsVisible);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    public void Of_InvalidScale_CountsAsOne(float scale)
    {
        Assert.Equal(UixTextOutline.Of(Text(Black, 1.5f), 1f), UixTextOutline.Of(Text(Black, 1.5f), scale));
        Assert.Equal(2f, UixTextOutline.Of(Text(Black, 1.5f), scale).Width);
    }

    [Fact]
    public void Of_PositiveInfinityScale_CountsAsOne()
    {
        Assert.Equal(2f, UixTextOutline.Of(Text(Black, 1.5f), float.PositiveInfinity).Width);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1.5f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void Of_ZeroNegativeOrNonFiniteWidth_None(float width)
    {
        UixTextOutline o = UixTextOutline.Of(Text(Black, width), 1f);
        Assert.Equal(UixTextOutline.None, o);
        Assert.False(o.IsVisible);
        Assert.Equal(0, o.Padding);
    }

    [Fact]
    public void Of_TransparentColour_None()
    {
        Assert.Equal(UixTextOutline.None, UixTextOutline.Of(Text(new UixColor(0f, 0f, 0f, 0f), 1.5f), 1f));
        Assert.Equal(UixTextOutline.None, UixTextOutline.Of(Text(UixColor.White.WithAlpha(0f), 3f), 2f));
    }

    [Fact]
    public void Of_DefaultVisual_None()
    {
        Assert.Equal(UixTextOutline.None, UixTextOutline.Of(new UixVisual(), 1f));
        Assert.Equal(UixTextOutline.None, UixTextOutline.Of(new UixVisual { TextColor = UixColor.White }, 2f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.25f)]
    [InlineData(0.5f)]
    [InlineData(1f)]
    public void Of_IgnoresOpacity(float opacity)
    {
        // Callers that fade the whole text fade the outline with it; Of never multiplies the colour by Opacity.
        UixTextOutline o = UixTextOutline.Of(Text(Black, 1.5f, opacity), 1f);
        Assert.Equal(new UixTextOutline(Black, 2f), o);
        Assert.Equal(1f, o.Color.A);
    }

    [Fact]
    public void Of_KeepsTheStraightAlphaColour()
    {
        var red = new UixColor(1f, 0f, 0f, 0.5f);
        Assert.Equal(red, UixTextOutline.Of(Text(red, 2f), 1f).Color);
    }

    [Fact]
    public void None_IsDefault_NotVisible_NoPadding()
    {
        Assert.Equal(default, UixTextOutline.None);
        Assert.False(UixTextOutline.None.IsVisible);
        Assert.Equal(0, UixTextOutline.None.Padding);
    }

    [Theory]
    [InlineData(1f, 1)]
    [InlineData(1.5f, 2)]
    [InlineData(2f, 2)]
    [InlineData(2.01f, 3)]
    [InlineData(3f, 3)]
    public void Padding_IsCeilWidth(float width, int expected)
    {
        Assert.Equal(expected, new UixTextOutline(Black, width).Padding);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void IsVisible_FalseForNonPositiveOrNonFiniteWidth_PaddingZero(float width)
    {
        var o = new UixTextOutline(Black, width);
        Assert.False(o.IsVisible);
        Assert.Equal(0, o.Padding);
    }

    [Fact]
    public void IsVisible_FalseForTransparentColour()
    {
        var o = new UixTextOutline(new UixColor(0f, 0f, 0f, 0f), 2f);
        Assert.False(o.IsVisible);
        Assert.Equal(0, o.Padding);
    }

    [Fact]
    public void ApplyTo_NullFont_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new UixTextOutline(Black, 2f).ApplyTo(null!));
        Assert.Throws<ArgumentNullException>(() => UixTextOutline.None.ApplyTo(null!));
    }
}

/// <summary>
/// <see cref="UixTextOutline.ApplyTo"/> on a real <see cref="CairoFont"/>: its type initializer needs the game's native libcairo-2
/// (<see cref="CrashReproHost.EnsureNativeCairo"/>), so these tests skip without the game installed. Loading native Cairo is process-wide
/// state (tests that observe a compose failing without it run in parallel), hence the non-parallel collection like the other Cairo users.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixTextOutlineApplyToTests
{
    [GameInstalledFact]
    public void ApplyTo_Visible_SetsStrokeColourAndWidth_ReturnsSameFont()
    {
        CrashReproHost.EnsureNativeCairo();
        var font = new CairoFont();
        var outline = new UixTextOutline(new UixColor(0.1f, 0.2f, 0.3f, 0.5f), 2f);
        Assert.Same(font, outline.ApplyTo(font));
        Assert.Equal(2.0, font.StrokeWidth, 6);
        Assert.NotNull(font.StrokeColor);
        Assert.Equal(new[] { 0.1, 0.2, 0.3, 0.5 }, font.StrokeColor, new ToleranceComparer(1e-6));
    }

    [GameInstalledFact]
    public void ApplyTo_None_LeavesFontUnchanged()
    {
        CrashReproHost.EnsureNativeCairo();
        var font = new CairoFont();
        double width = font.StrokeWidth;
        double[] color = font.StrokeColor;
        Assert.Same(font, UixTextOutline.None.ApplyTo(font));
        Assert.Same(font, new UixTextOutline(new UixColor(0f, 0f, 0f, 0f), 2f).ApplyTo(font));
        Assert.Same(font, new UixTextOutline(new UixColor(0f, 0f, 0f, 1f), 0f).ApplyTo(font));
        Assert.Equal(width, font.StrokeWidth);
        Assert.Same(color, font.StrokeColor);
    }

    private sealed class ToleranceComparer(double tolerance) : System.Collections.Generic.IEqualityComparer<double>
    {
        public bool Equals(double x, double y) => Math.Abs(x - y) <= tolerance;

        public int GetHashCode(double obj) => 0;
    }
}
