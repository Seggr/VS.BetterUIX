using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Run 2 item h1: the block / entity info HUD text (<see cref="UixBlockInfoHudStyles"/>, key RestyleBlockInfoHud). Title and detail
/// colours resolve through the existing label classes, so a style document override changes them; registry state is global, hence
/// the collection and the reset around every test.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixBlockInfoHudStylesTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public UixBlockInfoHudStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    // ---------- Constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal("label", UixBlockInfoHudStyles.TitleClass);
        Assert.Equal("label.muted", UixBlockInfoHudStyles.DetailClass);
        Assert.Equal(UixFormStyles.LabelClass, UixBlockInfoHudStyles.TitleClass);
        Assert.Equal(UixFormStyles.LabelMutedClass, UixBlockInfoHudStyles.DetailClass);
        Assert.Equal(UixFontWeight.Medium, UixBlockInfoHudStyles.TitleWeight);
        Assert.Equal(20f, UixBlockInfoHudStyles.VanillaTitleSize);
        Assert.Equal(14f, UixBlockInfoHudStyles.VanillaDetailSize);
    }

    [Fact]
    public void Classes_AreRegistered()
    {
        Assert.True(UixStyleRegistry.TryGet(UixBlockInfoHudStyles.TitleClass, out _));
        Assert.True(UixStyleRegistry.TryGet(UixBlockInfoHudStyles.DetailClass, out _));
    }

    // ---------- Weights ----------

    [Fact]
    public void DetailWeight_DefaultTheme_Normal()
    {
        Assert.Equal(UixFontWeight.Normal, UixBlockInfoHudStyles.DetailWeight(Theme));
        Assert.Equal(UixFontWeight.Normal, UixBlockInfoHudStyles.DetailWeight(new UixTheme()));
    }

    [Theory]
    [InlineData(UixFontWeight.Normal)]
    [InlineData(UixFontWeight.Medium)]
    [InlineData(UixFontWeight.Bold)]
    public void DetailWeight_FollowsTypographyBodyWeight(UixFontWeight weight)
    {
        UixTheme theme = Theme with { Typography = Theme.Typography with { BodyWeight = weight } };
        Assert.Equal(weight, UixBlockInfoHudStyles.DetailWeight(theme));
    }

    // ---------- Colours ----------

    [Fact]
    public void TitleColor_DefaultTheme_IsText()
    {
        Assert.Equal(Theme.Colors.Text, UixBlockInfoHudStyles.TitleColor(Theme));
    }

    [Fact]
    public void DetailColor_DefaultTheme_IsTextMuted()
    {
        Assert.Equal(Theme.Colors.TextMuted, UixBlockInfoHudStyles.DetailColor(Theme));
        Assert.Equal(UixFormStyles.MutedTextColor(Theme), UixBlockInfoHudStyles.DetailColor(Theme));
    }

    [Fact]
    public void StyleDocument_LabelMutedOverride_ChangesDetailColorOnly()
    {
        UixColor titleBefore = UixBlockInfoHudStyles.TitleColor(Theme);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "label.muted", "base": "label.muted", "states": { "normal": { "text-color": "#123456" } } }
            """));
        Assert.Equal(UixColor.FromHex("#123456"), UixBlockInfoHudStyles.DetailColor(Theme));
        Assert.Equal(titleBefore, UixBlockInfoHudStyles.TitleColor(Theme));

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(Theme.Colors.TextMuted, UixBlockInfoHudStyles.DetailColor(Theme));
    }

    [Fact]
    public void StyleDocument_LabelOverride_ChangesTitleColor()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "label", "base": "label", "states": { "normal": { "text-color": "#abcdef" } } }
            """));
        Assert.Equal(UixColor.FromHex("#abcdef"), UixBlockInfoHudStyles.TitleColor(Theme));
    }

    // ---------- FontSize ----------

    [Theory]
    [InlineData(20.0, 99f, 20f)]
    [InlineData(16.5, 20f, 16.5f)]
    [InlineData(double.NaN, 14f, 14f)]
    [InlineData(0.0, 14f, 14f)]
    [InlineData(-1.0, 14f, 14f)]
    [InlineData(double.PositiveInfinity, 20f, 20f)]
    [InlineData(double.NegativeInfinity, 20f, 20f)]
    [InlineData(1e40, 20f, 20f)] // finite as a double but +inf as a float: rejected
    public void FontSize_UsesLiveWhenFinitePositive_ElseFallback(double live, float fallback, float expected)
    {
        Assert.Equal(expected, UixBlockInfoHudStyles.FontSize(live, fallback));
    }

    [Fact]
    public void FontSize_1e40AsFloat_IsInfinity_SoFallbackApplies()
    {
        Assert.True(float.IsPositiveInfinity((float)1e40));
        Assert.True(float.IsFinite(UixBlockInfoHudStyles.FontSize(1e40, UixBlockInfoHudStyles.VanillaTitleSize)));
        Assert.Equal(UixBlockInfoHudStyles.VanillaTitleSize, UixBlockInfoHudStyles.FontSize(1e40, UixBlockInfoHudStyles.VanillaTitleSize));
    }

    [Fact]
    public void FontSize_FloatMaxValue_Kept()
    {
        Assert.Equal(float.MaxValue, UixBlockInfoHudStyles.FontSize(float.MaxValue, 20f));
    }

    // ---------- Null theme ----------

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixBlockInfoHudStyles.DetailWeight(null!));
        Assert.Throws<ArgumentNullException>(() => UixBlockInfoHudStyles.TitleColor(null!));
        Assert.Throws<ArgumentNullException>(() => UixBlockInfoHudStyles.DetailColor(null!));
    }
}
