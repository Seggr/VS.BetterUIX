using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>The HUD nutrition bar style factories: <see cref="UixNutritionBarStyles"/>.</summary>
public class UixNutritionBarStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    /// <summary>Hex quantisation (0.5 / 255) plus float slack.</summary>
    private const float HexTolerance = 1.5f / 255f;

    private static readonly UixNutritionCategory[] Categories = Enum.GetValues<UixNutritionCategory>();

    [Fact]
    public void ClassConstants()
    {
        Assert.Equal("nutrition.fruit", UixNutritionBarStyles.FruitClass);
        Assert.Equal("nutrition.vegetable", UixNutritionBarStyles.VegetableClass);
        Assert.Equal("nutrition.grain", UixNutritionBarStyles.GrainClass);
        Assert.Equal("nutrition.protein", UixNutritionBarStyles.ProteinClass);
        Assert.Equal("nutrition.dairy", UixNutritionBarStyles.DairyClass);
        Assert.Equal("nutrition.track", UixNutritionBarStyles.TrackClass);
        Assert.Equal("nutrition.tooltip", UixNutritionBarStyles.TooltipClass);
    }

    [Fact]
    public void MixConstants()
    {
        Assert.Equal(0.35f, UixNutritionBarStyles.FruitPrimaryMix);
        Assert.Equal(0.35f, UixNutritionBarStyles.GrainLighten);
        Assert.Equal(0.3f, UixNutritionBarStyles.ProteinWarningMix);
        Assert.Equal(0.25f, UixNutritionBarStyles.ProteinDarken);
        Assert.Equal(0.6f, UixNutritionBarStyles.DairyLighten);
        Assert.Equal(2f, UixNutritionBarStyles.TooltipElevation);
        Assert.Equal(UixStatbarStyles.TrackAlpha, UixNutritionBarStyles.TrackAlpha);
    }

    [Theory]
    [InlineData(UixNutritionCategory.Fruit, "nutrition.fruit")]
    [InlineData(UixNutritionCategory.Vegetable, "nutrition.vegetable")]
    [InlineData(UixNutritionCategory.Grain, "nutrition.grain")]
    [InlineData(UixNutritionCategory.Protein, "nutrition.protein")]
    [InlineData(UixNutritionCategory.Dairy, "nutrition.dairy")]
    public void ClassName_PerCategory(UixNutritionCategory category, string expected)
    {
        Assert.Equal(expected, UixNutritionBarStyles.ClassName(category));
    }

    [Fact]
    public void ClassName_OutOfRange_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixNutritionBarStyles.ClassName((UixNutritionCategory)99));
        Assert.Throws<ArgumentOutOfRangeException>(() => UixNutritionBarStyles.ClassName((UixNutritionCategory)(-1)));
    }

    [Fact]
    public void SegmentColor_OutOfRange_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixNutritionBarStyles.SegmentColor(Theme, (UixNutritionCategory)99));
    }

    [Theory]
    [InlineData(UixNutritionCategory.Fruit, "#be5081")]
    [InlineData(UixNutritionCategory.Vegetable, "#22c55e")]
    [InlineData(UixNutritionCategory.Grain, "#f9c060")]
    [InlineData(UixNutritionCategory.Protein, "#b54726")]
    [InlineData(UixNutritionCategory.Dairy, "#cdd1fc")]
    public void SegmentColor_DefaultTheme_MatchesPlaygroundPort(UixNutritionCategory category, string hex)
    {
        UixColor expected = UixColor.FromHex(hex);
        UixColor actual = UixNutritionBarStyles.SegmentColor(Theme, category);
        Assert.True(Math.Abs(expected.R - actual.R) <= HexTolerance, $"R {actual} vs {hex}");
        Assert.True(Math.Abs(expected.G - actual.G) <= HexTolerance, $"G {actual} vs {hex}");
        Assert.True(Math.Abs(expected.B - actual.B) <= HexTolerance, $"B {actual} vs {hex}");
        Assert.Equal(1f, actual.A);
    }

    [Fact]
    public void SegmentColor_DerivedFromTokens()
    {
        Assert.Equal(C.Danger.Mix(C.Primary, 0.35f).WithAlpha(1f), UixNutritionBarStyles.SegmentColor(Theme, UixNutritionCategory.Fruit));
        Assert.Equal(C.Success.WithAlpha(1f), UixNutritionBarStyles.SegmentColor(Theme, UixNutritionCategory.Vegetable));
        Assert.Equal(C.Warning.Lighten(0.35f).WithAlpha(1f), UixNutritionBarStyles.SegmentColor(Theme, UixNutritionCategory.Grain));
        Assert.Equal(C.Danger.Mix(C.Warning, 0.3f).Darken(0.25f).WithAlpha(1f), UixNutritionBarStyles.SegmentColor(Theme, UixNutritionCategory.Protein));
        Assert.Equal(C.FocusRing.Lighten(0.6f).WithAlpha(1f), UixNutritionBarStyles.SegmentColor(Theme, UixNutritionCategory.Dairy));
    }

    [Fact]
    public void SegmentColors_AllOpaque_AllDistinct_EveryPreset()
    {
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            UixColor[] colors = Categories.Select(c => UixNutritionBarStyles.SegmentColor(theme, c)).ToArray();
            Assert.All(colors, color => Assert.Equal(1f, color.A));
            Assert.Equal(5, colors.Distinct().Count());
        }
    }

    [Theory]
    [InlineData(UixNutritionCategory.Fruit)]
    [InlineData(UixNutritionCategory.Vegetable)]
    [InlineData(UixNutritionCategory.Grain)]
    [InlineData(UixNutritionCategory.Protein)]
    [InlineData(UixNutritionCategory.Dairy)]
    public void Segment_SolidSquareBorderless_Uniform(UixNutritionCategory category)
    {
        UixColor color = UixNutritionBarStyles.SegmentColor(Theme, category);
        UixStateStyles s = UixNutritionBarStyles.Segment(Theme, category);
        Assert.Equal(color, s.Normal.FillFrom);
        Assert.Equal(color, s.Normal.FillTo);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(0f, s.Normal.Radius);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void Track_BackgroundAtTrackAlpha_Uniform()
    {
        UixStateStyles s = UixNutritionBarStyles.Track(Theme);
        UixColor track = C.Background.MultiplyAlpha(0.78f);
        Assert.Equal(track, s.Normal.FillFrom);
        Assert.Equal(track, s.Normal.FillTo);
        Assert.Equal(C.Background.MultiplyAlpha(UixStatbarStyles.TrackAlpha), s.Normal.FillFrom);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(0f, s.Normal.Radius);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void Tooltip_RaisedSurface_SmRadius_Elevation2_Uniform()
    {
        UixStateStyles s = UixNutritionBarStyles.Tooltip(Theme);
        Assert.Equal(UixSelectionStyles.RaisedSurface(Theme, Theme.Radii.Sm, 2f), s.Normal);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(2f, s.Normal.Elevation);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixNutritionBarStyles.SegmentColor(null!, UixNutritionCategory.Fruit));
        Assert.Throws<ArgumentNullException>(() => UixNutritionBarStyles.Segment(null!, UixNutritionCategory.Dairy));
        Assert.Throws<ArgumentNullException>(() => UixNutritionBarStyles.Track(null!));
        Assert.Throws<ArgumentNullException>(() => UixNutritionBarStyles.Tooltip(null!));
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixNutritionBarStyleRegistryTests : IDisposable
{
    public UixNutritionBarStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        "nutrition.fruit" => UixNutritionBarStyles.Segment(theme, UixNutritionCategory.Fruit),
        "nutrition.vegetable" => UixNutritionBarStyles.Segment(theme, UixNutritionCategory.Vegetable),
        "nutrition.grain" => UixNutritionBarStyles.Segment(theme, UixNutritionCategory.Grain),
        "nutrition.protein" => UixNutritionBarStyles.Segment(theme, UixNutritionCategory.Protein),
        "nutrition.dairy" => UixNutritionBarStyles.Segment(theme, UixNutritionCategory.Dairy),
        "nutrition.track" => UixNutritionBarStyles.Track(theme),
        "nutrition.tooltip" => UixNutritionBarStyles.Tooltip(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static readonly string[] Names =
    {
        "nutrition.fruit", "nutrition.vegetable", "nutrition.grain", "nutrition.protein", "nutrition.dairy", "nutrition.track",
        "nutrition.tooltip",
    };

    public static IEnumerable<object[]> NamesByPreset()
        => UixThemePresets.Ids.SelectMany(id => Names.Select(n => new object[] { n, id }));

    [Theory]
    [MemberData(nameof(NamesByPreset))]
    public void Registered_ResolvesToFactory_ForEveryPreset(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet(name, out _));
        Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
    }

    [Fact]
    public void ClassName_ResolvesToSegmentFactory()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        foreach (UixNutritionCategory category in Enum.GetValues<UixNutritionCategory>())
        {
            Assert.Equal(UixNutritionBarStyles.Segment(theme, category), UixStyleRegistry.Resolve(UixNutritionBarStyles.ClassName(category), theme));
        }
    }

    [Theory]
    [InlineData("NUTRITION.FRUIT")]
    [InlineData("Nutrition.Vegetable")]
    [InlineData("nutrition.GRAIN")]
    [InlineData("Nutrition.Protein")]
    [InlineData("NUTRITION.dairy")]
    [InlineData("Nutrition.Track")]
    [InlineData("NUTRITION.TOOLTIP")]
    public void CaseInsensitive(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out _));
        UixTheme theme = UixDefaultTheme.Dark;
        Assert.Equal(Factory(name.ToLowerInvariant(), theme), UixStyleRegistry.Resolve(name, theme));
    }

    [Fact]
    public void SurviveResetToBuiltIns()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        foreach (string name in Names)
        {
            UixStyleRegistry.Register(name, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        }
        Assert.NotEqual(Factory("nutrition.fruit", theme), UixStyleRegistry.Resolve("nutrition.fruit", theme));
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in Names)
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        }
    }
}
