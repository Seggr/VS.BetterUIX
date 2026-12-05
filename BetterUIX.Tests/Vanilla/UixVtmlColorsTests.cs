using System;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixVtmlColorsTests
{
    private static readonly UixTheme Theme = new();

    private static void AssertColor(UixColor expected, UixColor? actual, int precision = 4)
    {
        Assert.NotNull(actual);
        Assert.Equal(expected.R, actual!.Value.R, precision);
        Assert.Equal(expected.G, actual.Value.G, precision);
        Assert.Equal(expected.B, actual.Value.B, precision);
        Assert.Equal(expected.A, actual.Value.A, precision);
    }

    [Fact]
    public void Map_PositiveTrait_IsSuccess()
        => AssertColor(Theme.Colors.Success, UixVtmlColors.Map(UixColor.FromHex("#84ff84"), Theme));

    [Fact]
    public void Map_NegativeTrait_IsDanger()
        => AssertColor(Theme.Colors.Danger, UixVtmlColors.Map(UixColor.FromHex("#ff8484"), Theme));

    [Fact]
    public void Map_Flavour_IsTextMixedTowardsFocusRing()
        => AssertColor(Theme.Colors.Text.Mix(Theme.Colors.FocusRing, 0.65f), UixVtmlColors.Map(UixColor.FromHex("#99c9f9"), Theme));

    [Fact]
    public void Map_FollowsCustomTheme()
    {
        var theme = new UixTheme { Colors = new UixColorTokens { Success = UixColor.FromHex("#123456") } };
        AssertColor(UixColor.FromHex("#123456"), UixVtmlColors.Map(UixVtmlColors.PositiveTrait, theme));
    }

    [Fact]
    public void Map_InputAlpha_MultipliesTokenAlpha()
    {
        AssertColor(Theme.Colors.Success.WithAlpha(0.6f), UixVtmlColors.Map(UixVtmlColors.PositiveTrait.WithAlpha(0.6f), Theme));

        var theme = new UixTheme { Colors = new UixColorTokens { Danger = UixColor.FromHex("#ef4444").WithAlpha(0.5f) } };
        UixColor? mapped = UixVtmlColors.Map(UixVtmlColors.NegativeTrait.WithAlpha(0.6f), theme);
        Assert.NotNull(mapped);
        Assert.Equal(0.3f, mapped!.Value.A, 4);
    }

    [Fact]
    public void Map_WithinTolerance_Matches()
    {
        Assert.NotNull(UixVtmlColors.Map(UixColor.FromHex("#86ff84"), Theme));
        Assert.True(UixVtmlColors.Matches(UixColor.FromHex("#86ff84"), UixVtmlColors.PositiveTrait));
    }

    [Fact]
    public void Map_OutsideTolerance_DoesNotMatch()
    {
        Assert.Null(UixVtmlColors.Map(UixColor.FromHex("#87ff84"), Theme));
        Assert.False(UixVtmlColors.Matches(UixColor.FromHex("#87ff84"), UixVtmlColors.PositiveTrait));
    }

    [Fact]
    public void Map_UnrelatedColour_IsNull()
        => Assert.Null(UixVtmlColors.Map(UixColor.FromHex("#ffffff"), Theme));

    [Fact]
    public void Map_Doubles_NullOrShort_IsNull()
    {
        Assert.Null(UixVtmlColors.Map((double[]?)null, Theme));
        Assert.Null(UixVtmlColors.Map(new double[] { 0.5, 1.0 }, Theme));
    }

    [Fact]
    public void Map_Doubles_LengthThree_AlphaOne()
    {
        UixColor v = UixVtmlColors.PositiveTrait;
        double[]? mapped = UixVtmlColors.Map(new double[] { v.R, v.G, v.B }, Theme);
        Assert.NotNull(mapped);
        Assert.Equal(4, mapped!.Length);
        Assert.Equal(Theme.Colors.Success.R, mapped[0], 4);
        Assert.Equal(Theme.Colors.Success.G, mapped[1], 4);
        Assert.Equal(Theme.Colors.Success.B, mapped[2], 4);
        Assert.Equal(1.0, mapped[3], 4);
    }

    [Fact]
    public void Map_Doubles_KeepsAlpha()
    {
        UixColor v = UixVtmlColors.Flavour;
        double[]? mapped = UixVtmlColors.Map(new double[] { v.R, v.G, v.B, 0.6 }, Theme);
        Assert.NotNull(mapped);
        Assert.Equal(0.6, mapped![3], 4);
    }

    [Fact]
    public void Map_Doubles_UnrelatedColour_IsNull()
        => Assert.Null(UixVtmlColors.Map(new double[] { 1, 1, 1, 1 }, Theme));

    [Fact]
    public void Map_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixVtmlColors.Map(UixVtmlColors.PositiveTrait, null!));
        Assert.Throws<ArgumentNullException>(() => UixVtmlColors.Map(new double[] { 1, 1, 1 }, null!));
    }
}
