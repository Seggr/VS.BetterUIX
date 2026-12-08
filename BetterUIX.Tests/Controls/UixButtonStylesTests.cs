using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixButtonStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public static IEnumerable<object[]> AllVariants() =>
        Enum.GetValues<UixButtonVariant>().Select(v => new object[] { v });

    [Theory]
    [InlineData(UixButtonSize.Sm, 28f, 12f, 15f, 6f)]
    [InlineData(UixButtonSize.Md, 36f, 16f, 17f, 6f)]
    [InlineData(UixButtonSize.Lg, 44f, 24f, 20f, 10f)]
    public void Metrics_DefaultTheme(UixButtonSize size, float height, float padX, float font, float radius)
    {
        Assert.Equal(new UixButtonMetrics(height, padX, font, radius), UixButtonStyles.Metrics(size, Theme));
    }

    [Fact]
    public void Metrics_FollowThemeTokens()
    {
        UixTheme t = Theme with
        {
            Spacing = new UixSpacing { Base = 5f },
            Radii = Theme.Radii with { Md = 3f },
            Typography = Theme.Typography with { Sizes = Theme.Typography.Sizes with { Base = 19f } },
        };
        Assert.Equal(new UixButtonMetrics(45f, 20f, 19f, 3f), UixButtonStyles.Metrics(UixButtonSize.Md, t));
    }

    [Fact]
    public void Metrics_InvalidSizeAndNullThemeThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixButtonStyles.Metrics((UixButtonSize)99, Theme));
        Assert.Throws<ArgumentNullException>(() => UixButtonStyles.Metrics(UixButtonSize.Md, null!));
    }

    [Theory]
    [InlineData(UixButtonSize.Sm)]
    [InlineData(UixButtonSize.Md)]
    [InlineData(UixButtonSize.Lg)]
    public void WithSizeRadius_DefaultTheme_UsesMetricsRadius(UixButtonSize size)
    {
        float expected = size == UixButtonSize.Lg ? Theme.Radii.Lg : Theme.Radii.Md;
        Assert.Equal(expected, UixButtonStyles.Metrics(size, Theme).Radius);
        UixStateStyles s = UixButtonStyles.WithSizeRadius(UixButtonStyles.For(UixButtonVariant.Ghost, Theme), size, Theme);
        Assert.Equal(expected, s.Normal.Radius);
        Assert.Equal(expected, s.Hover.Radius);
        Assert.Equal(expected, s.Active.Radius);
        Assert.Equal(expected, s.Disabled.Radius);
    }

    [Theory]
    [MemberData(nameof(AllVariants))]
    public void WithSizeRadius_ChangesOnlyTheRadius(UixButtonVariant variant)
    {
        UixStateStyles input = UixButtonStyles.For(variant, Theme);
        UixStateStyles s = UixButtonStyles.WithSizeRadius(input, UixButtonSize.Lg, Theme);
        float r = Theme.Radii.Lg;
        Assert.Equal(input.Normal with { Radius = r }, s.Normal);
        Assert.Equal(input.Hover with { Radius = r }, s.Hover);
        Assert.Equal(input.Active with { Radius = r }, s.Active);
        Assert.Equal(input.Disabled with { Radius = r }, s.Disabled);
    }

    [Fact]
    public void WithSizeRadius_FollowsThemeTokens()
    {
        UixTheme t = Theme with { Radii = Theme.Radii with { Md = 3f, Lg = 9f } };
        UixStateStyles ghost = UixButtonStyles.For(UixButtonVariant.Ghost, t);
        Assert.Equal(3f, UixButtonStyles.WithSizeRadius(ghost, UixButtonSize.Sm, t).Hover.Radius);
        Assert.Equal(9f, UixButtonStyles.WithSizeRadius(ghost, UixButtonSize.Lg, t).Active.Radius);
    }

    [Fact]
    public void WithSizeRadius_NullArgumentsAndInvalidSizeThrow()
    {
        UixStateStyles ghost = UixButtonStyles.For(UixButtonVariant.Ghost, Theme);
        Assert.Throws<ArgumentNullException>(() => UixButtonStyles.WithSizeRadius(null!, UixButtonSize.Md, Theme));
        Assert.Throws<ArgumentNullException>(() => UixButtonStyles.WithSizeRadius(ghost, UixButtonSize.Md, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => UixButtonStyles.WithSizeRadius(ghost, (UixButtonSize)99, Theme));
    }

    [Theory]
    [InlineData(50.2f, 0f, 83f)]
    [InlineData(50f, 0f, 82f)]
    [InlineData(10f, 100f, 100f)]
    [InlineData(0f, 0f, 32f)]
    public void AutoWidth_TextPlusPaddingCeiledAndMin(float textWidth, float minWidth, float expected)
    {
        UixButtonMetrics md = UixButtonStyles.Metrics(UixButtonSize.Md, Theme);
        Assert.Equal(expected, UixButtonStyles.AutoWidth(textWidth, md, minWidth));
    }

    [Theory]
    [MemberData(nameof(AllVariants))]
    public void For_EveryVariant_DisabledRecipeAndActivePressedDown(UixButtonVariant variant)
    {
        UixStateStyles s = UixButtonStyles.For(variant, Theme);
        Assert.NotNull(s);
        // STYLE-GUIDE 4.4 (CO-04, D7): filled variants use the neutral disabled recipe (no fade), ghost fades its muted text to .6,
        // secondary / outline keep the element .5.
        float expectedDisabled = variant switch
        {
            UixButtonVariant.Primary or UixButtonVariant.Danger => 1f,
            UixButtonVariant.Ghost => UixFormStyles.DisabledMutedOpacity,
            _ => 0.5f,
        };
        Assert.Equal(expectedDisabled, s.Disabled.Opacity);
        Assert.Equal(1f, s.Active.OffsetY);
        Assert.Equal(1f, s.Normal.Opacity);
        Assert.Equal(0f, s.Normal.OffsetY);
        Assert.Equal(1f, s.Hover.Opacity);
        Assert.Equal(1f, s.Active.Opacity);
        Assert.NotEqual(s.Normal, s.Hover);
        Assert.NotEqual(s.Normal, s.Active);
    }

    [Theory]
    [InlineData(UixButtonVariant.Primary)]
    [InlineData(UixButtonVariant.Danger)]
    public void For_Filled_TextColourAndElevation(UixButtonVariant variant)
    {
        UixStateStyles s = UixButtonStyles.For(variant, Theme);
        UixColor onFill = variant == UixButtonVariant.Primary ? Theme.Colors.OnPrimary : Theme.Colors.OnDanger;
        UixColor fill = variant == UixButtonVariant.Primary ? Theme.Colors.Primary : Theme.Colors.Danger;

        Assert.Equal(onFill, s.Normal.TextColor);
        Assert.Equal(fill.Lighten(0.08f), s.Normal.FillFrom);
        Assert.Equal(fill.Darken(0.06f), s.Normal.FillTo);
        Assert.Equal(1f, s.Normal.Elevation);
        Assert.Equal(2f, s.Hover.Elevation);
        Assert.Equal(0f, s.Active.Elevation);
        Assert.Equal(0f, s.Disabled.Elevation);
    }

    // ---------- Hover direction (HoverDarkens) ----------

    [Theory]
    [InlineData("#6366f1", "#ffffff", true)]   // default primary, white text
    [InlineData("#ef4444", "#ffffff", true)]   // default danger, white text
    [InlineData("#c8402f", "#fff3e8", true)]   // ember-ash danger, light text
    [InlineData("#d9712a", "#1a0c04", false)]  // ember-ash primary, dark text
    [InlineData("#a94e47", "#fff1ea", true)]   // ash-blood danger, light text
    [InlineData("#b07a43", "#140f0c", false)]  // ash-blood primary, dark text
    [InlineData("#fafafa", "#000000", false)]  // light fill, black text
    [InlineData("#000000", "#ffffff", true)]
    [InlineData("#ffffff", "#000000", false)]
    public void HoverDarkens_LightTextDarkens_DarkTextLightens(string fill, string text, bool expected)
    {
        Assert.Equal(expected, UixButtonStyles.HoverDarkens(UixColor.FromHex(fill), UixColor.FromHex(text)));
    }

    [Theory]
    [InlineData("#808080")]
    [InlineData("#ef4444")]
    public void HoverDarkens_EqualLuminance_Lightens(string hex)
    {
        UixColor c = UixColor.FromHex(hex);
        Assert.False(UixButtonStyles.HoverDarkens(c, c));
    }

    [Fact]
    public void HoverDarkens_IgnoresAlpha()
    {
        UixColor fill = UixColor.FromHex("#6366f1");
        Assert.Equal(
            UixButtonStyles.HoverDarkens(fill, UixColor.FromHex("#ffffff")),
            UixButtonStyles.HoverDarkens(fill.WithAlpha(0.2f), UixColor.FromHex("#ffffff00")));
    }

    public static IEnumerable<object[]> PresetFilledVariants()
    {
        // preset id, variant, expected hover darkens
        yield return new object[] { UixThemePresets.DefaultId, UixButtonVariant.Primary, true };
        yield return new object[] { UixThemePresets.DefaultId, UixButtonVariant.Danger, true };
        yield return new object[] { UixThemePresets.EmberAshId, UixButtonVariant.Primary, false };
        yield return new object[] { UixThemePresets.EmberAshId, UixButtonVariant.Danger, true };
        yield return new object[] { UixThemePresets.AshBloodId, UixButtonVariant.Primary, false };
        yield return new object[] { UixThemePresets.AshBloodId, UixButtonVariant.Danger, true };
    }

    [Theory]
    [MemberData(nameof(PresetFilledVariants))]
    public void For_Filled_HoverGradientPerPreset(string presetId, UixButtonVariant variant, bool darkens)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColor fill = variant == UixButtonVariant.Primary ? theme.Colors.Primary : theme.Colors.Danger;
        UixColor text = variant == UixButtonVariant.Primary ? theme.Colors.OnPrimary : theme.Colors.OnDanger;
        UixStateStyles s = UixButtonStyles.For(variant, theme);

        Assert.Equal(darkens, UixButtonStyles.HoverDarkens(fill, text));
        if (darkens)
        {
            // Mirror image of the lighten sheen: lighter top edge (2%) to darker bottom (16%).
            Assert.Equal(fill.Darken(0.02f), s.Hover.FillFrom);
            Assert.Equal(fill.Darken(0.16f), s.Hover.FillTo);
        }
        else
        {
            Assert.Equal(fill.Lighten(0.16f), s.Hover.FillFrom);
            Assert.Equal(fill.Lighten(0.02f), s.Hover.FillTo);
        }
        Assert.Equal(text, s.Hover.TextColor);
        Assert.Equal(2f, s.Hover.Elevation);
        Assert.Equal(s.Normal.GradientAngle, s.Hover.GradientAngle);
        // Top stop is always the lighter one, in both directions.
        Assert.True(s.Hover.FillFrom.RelativeLuminance() >= s.Hover.FillTo.RelativeLuminance());
    }

    [Theory]
    [MemberData(nameof(PresetFilledVariants))]
    public void For_Filled_HoverMovesFillAwayFromText(string presetId, UixButtonVariant variant, bool darkens)
    {
        _ = darkens;
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColor fill = variant == UixButtonVariant.Primary ? theme.Colors.Primary : theme.Colors.Danger;
        UixColor text = variant == UixButtonVariant.Primary ? theme.Colors.OnPrimary : theme.Colors.OnDanger;
        UixStateStyles s = UixButtonStyles.For(variant, theme);

        float baseline = UixColor.ContrastRatio(fill, text);
        Assert.True(UixColor.ContrastRatio(s.Hover.FillFrom, text) >= baseline,
            $"{presetId} {variant}: hover top {s.Hover.FillFrom} reduces contrast vs fill {fill} with text {text}.");
        Assert.True(UixColor.ContrastRatio(s.Hover.FillTo, text) >= baseline,
            $"{presetId} {variant}: hover bottom {s.Hover.FillTo} reduces contrast vs fill {fill} with text {text}.");
    }

    [Fact]
    public void For_Filled_DarkTextOnCustomTheme_LightensHover()
    {
        UixTheme t = Theme with
        {
            Colors = Theme.Colors with { Primary = UixColor.FromHex("#fbbf24"), OnPrimary = UixColor.FromHex("#111111") },
        };
        UixStateStyles s = UixButtonStyles.For(UixButtonVariant.Primary, t);
        Assert.Equal(t.Colors.Primary.Lighten(0.16f), s.Hover.FillFrom);
        Assert.Equal(t.Colors.Primary.Lighten(0.02f), s.Hover.FillTo);
    }

    [Fact]
    public void EmberAsh_DangerHover_MeetsAaContrastAtBothStops()
    {
        UixTheme ember = UixThemePresets.EmberAsh.Theme;
        UixStateStyles s = UixButtonStyles.For(UixButtonVariant.Danger, ember);
        UixColor text = ember.Colors.OnDanger;

        float top = UixColor.ContrastRatio(s.Hover.FillFrom, text);
        float bottom = UixColor.ContrastRatio(s.Hover.FillTo, text);

        Assert.True(top >= 4.5f, $"ember-ash danger hover top {s.Hover.FillFrom} vs {text}: {top:0.###} < 4.5");
        Assert.True(bottom >= 4.5f, $"ember-ash danger hover bottom {s.Hover.FillTo} vs {text}: {bottom:0.###} < 4.5");
        Assert.True(UixContrast.Rate(top) >= UixContrastRating.Aa);
        Assert.True(UixContrast.Rate(bottom) >= UixContrastRating.Aa);
    }

    [Theory]
    [InlineData(UixButtonVariant.Primary)]
    [InlineData(UixButtonVariant.Danger)]
    public void AshBlood_FilledBaseColours_MeetAaContrast(UixButtonVariant variant)
    {
        UixTheme theme = UixThemePresets.AshBlood.Theme;
        UixColor fill = variant == UixButtonVariant.Primary ? theme.Colors.Primary : theme.Colors.Danger;
        UixColor text = variant == UixButtonVariant.Primary ? theme.Colors.OnPrimary : theme.Colors.OnDanger;

        float ratio = UixColor.ContrastRatio(fill, text);
        Assert.True(ratio >= 4.5f, $"ash-blood {variant} {fill} vs {text}: {ratio:0.###} < 4.5");
    }

    [Theory]
    [InlineData(UixButtonVariant.Primary)]
    [InlineData(UixButtonVariant.Danger)]
    public void AshBlood_FilledHover_MeetsAaContrastAtBothStops(UixButtonVariant variant)
    {
        UixTheme theme = UixThemePresets.AshBlood.Theme;
        UixStateStyles s = UixButtonStyles.For(variant, theme);
        UixColor text = variant == UixButtonVariant.Primary ? theme.Colors.OnPrimary : theme.Colors.OnDanger;

        float top = UixColor.ContrastRatio(s.Hover.FillFrom, text);
        float bottom = UixColor.ContrastRatio(s.Hover.FillTo, text);

        Assert.True(top >= 4.5f, $"ash-blood {variant} hover top {s.Hover.FillFrom} vs {text}: {top:0.###} < 4.5");
        Assert.True(bottom >= 4.5f, $"ash-blood {variant} hover bottom {s.Hover.FillTo} vs {text}: {bottom:0.###} < 4.5");
        Assert.True(UixContrast.Rate(top) >= UixContrastRating.Aa);
        Assert.True(UixContrast.Rate(bottom) >= UixContrastRating.Aa);
    }

    [Fact]
    public void For_Secondary()
    {
        UixStateStyles s = UixButtonStyles.For(UixButtonVariant.Secondary, Theme);
        Assert.Equal(Theme.Colors.OnSecondary, s.Normal.TextColor);
        Assert.Equal(Theme.Colors.Secondary, s.Normal.FillFrom);
        Assert.Equal(Theme.Colors.Secondary, s.Normal.FillTo);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Colors.Border.A * 0.6f, s.Normal.BorderColor.A, 5);
    }

    [Fact]
    public void For_Outline()
    {
        UixStateStyles s = UixButtonStyles.For(UixButtonVariant.Outline, Theme);
        Assert.Equal(Theme.Colors.Text, s.Normal.TextColor);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(Theme.Colors.Border, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Colors.SurfaceRaised, s.Hover.FillFrom);
    }

    [Fact]
    public void For_Ghost()
    {
        UixStateStyles s = UixButtonStyles.For(UixButtonVariant.Ghost, Theme);
        Assert.Equal(Theme.Colors.Text, s.Normal.TextColor);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Colors.SurfaceRaised, s.Hover.FillFrom);
        Assert.Equal(Theme.Colors.TextMuted, s.Disabled.TextColor);
    }

    [Fact]
    public void For_Ghost_Disabled_MutedTextAtMutedDisabledOpacity()
    {
        // CO-04 (STYLE-GUIDE 4.4): text-muted at .5 measured 2.59:1 on Ash & Blood; .6 keeps 3:1.
        UixStateStyles s = UixButtonStyles.For(UixButtonVariant.Ghost, Theme);
        Assert.Equal(s.Normal with { TextColor = Theme.Colors.TextMuted, Opacity = 0.6f }, s.Disabled);
        Assert.Equal(UixFormStyles.DisabledMutedOpacity, s.Disabled.Opacity);
    }

    [Fact]
    public void NeutralDisabled_Dark_SurfaceRaisedFill_TextMuted_Flat_NoFade()
    {
        UixVisual v = UixButtonStyles.NeutralDisabled(Theme.Colors);
        Assert.Equal("#27272a", v.FillFrom.ToHex());
        Assert.Equal("#27272a", v.FillTo.ToHex());
        Assert.Equal(Theme.Colors.SurfaceRaised, v.FillFrom);
        Assert.Equal(Theme.Colors.SurfaceRaised, v.FillTo);
        Assert.Equal("#a1a1aa", v.TextColor.ToHex());
        Assert.Equal(Theme.Colors.TextMuted, v.TextColor);
        Assert.Equal(0f, v.Elevation);
        Assert.Equal(1f, v.Opacity);
        Assert.Equal(0f, v.OffsetY);
        Assert.Throws<ArgumentNullException>(() => UixButtonStyles.NeutralDisabled(null!));
    }

    public static IEnumerable<object[]> PresetsByFilledVariant()
        => UixThemePresets.All.SelectMany(p => new[] { UixButtonVariant.Primary, UixButtonVariant.Danger }
            .Select(v => new object[] { p.Id, v }));

    [Theory]
    [MemberData(nameof(PresetsByFilledVariant))]
    public void For_Filled_DisabledIsNeutralRecipe_MeetsDisabledFloor(string presetId, UixButtonVariant variant)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixButtonStyles.For(variant, theme);
        Assert.Equal(UixButtonStyles.NeutralDisabled(theme.Colors), s.Disabled);
        // STYLE-GUIDE 4.4: no fade, so the label contrast is the plain text-muted on surface-raised ratio (>= 3:1).
        float ratio = UixColor.ContrastRatio(s.Disabled.FillFrom, s.Disabled.TextColor);
        Assert.True(ratio >= 3f, $"{presetId} {variant} disabled {s.Disabled.TextColor} on {s.Disabled.FillFrom}: {ratio:0.###} < 3");
    }

    [Fact]
    public void For_InvalidVariantAndNullThemeThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixButtonStyles.For((UixButtonVariant)99, Theme));
        Assert.Throws<ArgumentNullException>(() => UixButtonStyles.For(UixButtonVariant.Primary, null!));
    }

    [Theory]
    [InlineData(UixButtonVariant.Primary, "button.primary")]
    [InlineData(UixButtonVariant.Secondary, "button.secondary")]
    [InlineData(UixButtonVariant.Outline, "button.outline")]
    [InlineData(UixButtonVariant.Ghost, "button.ghost")]
    [InlineData(UixButtonVariant.Danger, "button.danger")]
    public void ClassName(UixButtonVariant variant, string expected)
    {
        Assert.Equal(expected, UixButtonStyles.ClassName(variant));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Card_BaseStyles(bool raised)
    {
        UixStateStyles s = UixCardStyles.Card(Theme, raised);
        Assert.Equal(raised ? Theme.Colors.SurfaceRaised : Theme.Colors.Surface, s.Normal.FillTo);
        Assert.Equal(Theme.Radii.Lg, s.Normal.Radius);
        Assert.Equal(1f, s.Normal.Elevation);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(2f, s.Hover.Elevation);
        Assert.Equal(-2f, s.Hover.OffsetY);
        Assert.Equal(0.6f, s.Disabled.Opacity);
        if (raised)
        {
            Assert.Equal(Theme.Colors.Border, s.Normal.BorderColor);
        }
    }

    [Fact]
    public void Card_WithElevation_HoverLift()
    {
        UixStateStyles card = UixCardStyles.Card(Theme, raised: false);
        UixStateStyles s = UixCardStyles.WithElevation(card, 2f, hoverLift: true);

        Assert.Equal(2f, s.Normal.Elevation);
        Assert.Equal(3f, s.Hover.Elevation);
        Assert.Equal(-2f, s.Hover.OffsetY);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(2f, s.Disabled.Elevation);
        Assert.Equal(0.6f, s.Disabled.Opacity);
        Assert.Equal(card.Normal with { Elevation = 2f }, s.Normal);
    }

    [Fact]
    public void Card_WithElevation_NoHoverLift_HoverEqualsNormal()
    {
        UixStateStyles s = UixCardStyles.WithElevation(UixCardStyles.Card(Theme, false), 3f, hoverLift: false);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(3f, s.Hover.Elevation);
        Assert.Equal(0f, s.Hover.OffsetY);
    }

    [Theory]
    [InlineData(10f, 4f, 4f)]
    [InlineData(3.5f, 3.5f, 4f)]
    [InlineData(-3f, 0f, 1f)]
    public void Card_WithElevation_ClampsLevels(float elevation, float expectedNormal, float expectedHover)
    {
        UixStateStyles s = UixCardStyles.WithElevation(UixCardStyles.Card(Theme, false), elevation, hoverLift: true);
        Assert.Equal(expectedNormal, s.Normal.Elevation);
        Assert.Equal(expectedHover, s.Hover.Elevation);
        Assert.Equal(expectedNormal, s.Disabled.Elevation);
    }

    [Fact]
    public void Card_NullArgumentsThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UixCardStyles.Card(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixCardStyles.WithElevation(null!, 1f, false));
    }
}
