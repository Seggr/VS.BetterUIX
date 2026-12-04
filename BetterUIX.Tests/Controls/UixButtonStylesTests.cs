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
    public void For_EveryVariant_DisabledHalfOpacityAndActivePressedDown(UixButtonVariant variant)
    {
        UixStateStyles s = UixButtonStyles.For(variant, Theme);
        Assert.NotNull(s);
        Assert.Equal(0.5f, s.Disabled.Opacity);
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
