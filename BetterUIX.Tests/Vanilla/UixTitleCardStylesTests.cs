using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Cinematic title cards (FEAT-0078), the look: <see cref="UixTitleCardStyles"/> (classes <c>titlecard.title</c>, <c>titlecard.title.storm</c>,
/// <c>titlecard.subtitle</c>, <c>titlecard.rule</c>, <c>titlecard.scrim</c>; defaults from the theme; <see cref="UixTitleCardStyles.Paint"/>
/// resolved through the registry; storm cards through the storm class). Registry state is global, hence the collection and the reset around
/// every test.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixTitleCardStylesTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public UixTitleCardStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    private static readonly UixColor Magenta = new(1f, 0f, 1f, 1f);

    [Fact]
    public void Classes_NamesAndOrder()
    {
        Assert.Equal("titlecard.title", UixTitleCardStyles.TitleClass);
        Assert.Equal("titlecard.title.storm", UixTitleCardStyles.StormTitleClass);
        Assert.Equal("titlecard.subtitle", UixTitleCardStyles.SubtitleClass);
        Assert.Equal("titlecard.rule", UixTitleCardStyles.RuleClass);
        Assert.Equal("titlecard.scrim", UixTitleCardStyles.ScrimClass);
        Assert.Equal(
            new[] { "titlecard.title", "titlecard.title.storm", "titlecard.subtitle", "titlecard.rule", "titlecard.scrim" },
            UixTitleCardStyles.Classes);
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(0.8f, UixTitleCardStyles.ShadowAlpha);
        Assert.Equal(2f, UixTitleCardStyles.ShadowOffset);
        Assert.Equal(0.7f, UixTitleCardStyles.RuleAlpha);
        Assert.Equal(0.55f, UixTitleCardStyles.ScrimAlpha);
        Assert.Equal(0.85f, UixTitleCardStyles.SubtitleAlpha);
        Assert.Equal(1.6f, UixTitleCardStyles.TitleSizeFactor);
        Assert.Equal(UixTextSize.Xxl, UixTitleCardStyles.TitleTextSize);
        Assert.Equal(UixTextSize.Lg, UixTitleCardStyles.SubtitleTextSize);
    }

    [Fact]
    public void EveryClass_RegisteredAsBuiltIn()
    {
        foreach (string cls in UixTitleCardStyles.Classes)
        {
            Assert.True(UixStyleRegistry.TryGet(cls, out _), cls);
        }
        Assert.Equal(UixTitleCardStyles.Title(Theme), UixStyleRegistry.Resolve(UixTitleCardStyles.TitleClass, Theme));
        Assert.Equal(UixTitleCardStyles.Title(Theme), UixStyleRegistry.Resolve(UixTitleCardStyles.StormTitleClass, Theme));
        Assert.Equal(UixTitleCardStyles.Subtitle(Theme), UixStyleRegistry.Resolve(UixTitleCardStyles.SubtitleClass, Theme));
        Assert.Equal(UixTitleCardStyles.Rule(Theme), UixStyleRegistry.Resolve(UixTitleCardStyles.RuleClass, Theme));
        Assert.Equal(UixTitleCardStyles.Scrim(Theme), UixStyleRegistry.Resolve(UixTitleCardStyles.ScrimClass, Theme));
    }

    [Theory]
    [InlineData(UixTitleCardKind.Storm, "titlecard.title.storm")]
    [InlineData(UixTitleCardKind.Welcome, "titlecard.title")]
    [InlineData(UixTitleCardKind.Custom, "titlecard.title")]
    [InlineData((UixTitleCardKind)99, "titlecard.title")]
    public void TitleClassOf_StormHasItsOwnClass(UixTitleCardKind kind, string expected)
    {
        Assert.Equal(expected, UixTitleCardStyles.TitleClassOf(kind));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Defaults_FromTheTheme(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixVisual title = UixTitleCardStyles.Title(theme).Normal;
        Assert.Equal(theme.Colors.Text, title.TextColor);
        Assert.Equal(theme.Colors.Shadow.MultiplyAlpha(0.8f), title.BorderColor);
        Assert.Equal(2f, title.BorderWidth);

        UixVisual subtitle = UixTitleCardStyles.Subtitle(theme).Normal;
        Assert.Equal(theme.Colors.Text.MultiplyAlpha(0.85f), subtitle.TextColor);
        Assert.Equal(title.BorderColor, subtitle.BorderColor);
        Assert.Equal(2f, subtitle.BorderWidth);

        Assert.Equal(theme.Colors.TextMuted.MultiplyAlpha(0.7f), UixFeedbackStyles.FillOf(UixTitleCardStyles.RuleClass, theme));
        Assert.Equal(theme.Colors.Shadow.MultiplyAlpha(0.55f), UixFeedbackStyles.FillOf(UixTitleCardStyles.ScrimClass, theme));

        UixStateStyles s = UixTitleCardStyles.Title(theme);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Paint_Default_MatchesTheClasses(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixTitleCardPaint p = UixTitleCardStyles.Paint(theme, 1f);
        Assert.Equal(theme.Colors.Text, p.TitleColor);
        Assert.Equal(theme.Colors.Shadow.MultiplyAlpha(0.8f), p.TitleShadowColor);
        Assert.Equal(theme.Colors.Text.MultiplyAlpha(0.85f), p.SubtitleColor);
        Assert.Equal(theme.Colors.Shadow.MultiplyAlpha(0.8f), p.SubtitleShadowColor);
        Assert.Equal(2f, p.ShadowOffset);
        Assert.Equal(theme.Colors.TextMuted.MultiplyAlpha(0.7f), p.RuleColor);
        Assert.Equal(theme.Colors.Shadow.MultiplyAlpha(0.55f), p.ScrimColor);
        Assert.Equal(UixTitleCardStyles.TitleSize(theme), p.TitleSize);
        Assert.Equal(theme.Typography.HeadingWeight, p.TitleWeight);
        Assert.Equal(theme.Typography.ButtonWeight, p.SubtitleWeight);
    }

    [Fact]
    public void Paint_DefaultTheme_Sizes48And20()
    {
        UixTitleCardPaint p = UixTitleCardStyles.Paint(Theme, 1f);
        Assert.Equal(48f, p.TitleSize, 3);
        Assert.Equal(20f, p.SubtitleSize, 3);
        Assert.Equal(48f, UixTitleCardStyles.TitleSize(Theme), 3);
    }

    [Theory]
    [InlineData(1f, 2f)]
    [InlineData(1.5f, 3f)]
    [InlineData(2f, 4f)]
    [InlineData(1.25f, 3f)] // 2.5 rounds half up
    [InlineData(float.NaN, 2f)] // unusable scale = 1
    public void Paint_ShadowOffset_WholeDevicePx(float scale, float expected)
    {
        Assert.Equal(expected, UixTitleCardStyles.Paint(Theme, scale).ShadowOffset);
    }

    [Fact]
    public void Paint_StormKind_ResolvesTheStormClass_OthersDoNot()
    {
        Assert.Equal(UixTitleCardStyles.Paint(Theme, 1f, UixTitleCardKind.Custom), UixTitleCardStyles.Paint(Theme, 1f, UixTitleCardKind.Storm));

        UixStyleRegistry.Register(UixTitleCardStyles.StormTitleClass,
            _ => UixStateStyles.Uniform(new UixVisual { TextColor = Magenta, BorderColor = Magenta, BorderWidth = 3f }));
        UixTitleCardPaint storm = UixTitleCardStyles.Paint(Theme, 1f, UixTitleCardKind.Storm);
        Assert.Equal(Magenta, storm.TitleColor);
        Assert.Equal(Magenta, storm.TitleShadowColor);
        Assert.Equal(3f, storm.ShadowOffset);

        foreach (UixTitleCardKind kind in new[] { UixTitleCardKind.Custom, UixTitleCardKind.Welcome })
        {
            UixTitleCardPaint p = UixTitleCardStyles.Paint(Theme, 1f, kind);
            Assert.Equal(Theme.Colors.Text, p.TitleColor);
            Assert.Equal(2f, p.ShadowOffset);
        }
        // The subtitle, rule and scrim are shared.
        UixTitleCardPaint custom = UixTitleCardStyles.Paint(Theme, 1f);
        Assert.Equal(custom.SubtitleColor, storm.SubtitleColor);
        Assert.Equal(custom.RuleColor, storm.RuleColor);
        Assert.Equal(custom.ScrimColor, storm.ScrimColor);
    }

    [Fact]
    public void Paint_TitleClassOverride_DoesNotReachStormCards()
    {
        UixStyleRegistry.Register(UixTitleCardStyles.TitleClass, _ => UixStateStyles.Uniform(new UixVisual { TextColor = Magenta }));
        Assert.Equal(Magenta, UixTitleCardStyles.Paint(Theme, 1f).TitleColor);
        Assert.Equal(Theme.Colors.Text, UixTitleCardStyles.Paint(Theme, 1f, UixTitleCardKind.Storm).TitleColor);
    }

    [Fact]
    public void Paint_ClassOpacity_FoldedIntoTheColours()
    {
        UixVisual title = UixTitleCardStyles.Title(Theme).Normal with { Opacity = 0.5f };
        UixStyleRegistry.Register(UixTitleCardStyles.TitleClass, _ => UixStateStyles.Uniform(title));
        UixTitleCardPaint p = UixTitleCardStyles.Paint(Theme, 1f);
        Assert.Equal(Theme.Colors.Text.MultiplyAlpha(0.5f), p.TitleColor);
        Assert.Equal(Theme.Colors.Shadow.MultiplyAlpha(0.8f).MultiplyAlpha(0.5f), p.TitleShadowColor);
        Assert.Equal(Theme.Colors.Text.MultiplyAlpha(0.85f), p.SubtitleColor); // other class untouched
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    public void Paint_NoUsableShadowWidth_NoShadowOffset(float width)
    {
        UixVisual title = UixTitleCardStyles.Title(Theme).Normal with { BorderWidth = width };
        UixStyleRegistry.Register(UixTitleCardStyles.TitleClass, _ => UixStateStyles.Uniform(title));
        Assert.Equal(0f, UixTitleCardStyles.Paint(Theme, 1f).ShadowOffset);
    }

    [Fact]
    public void Paint_RuleAndScrim_ThroughTheirClasses()
    {
        UixStyleRegistry.Register(UixTitleCardStyles.RuleClass, _ => UixStateStyles.Uniform(new UixVisual().WithFill(Magenta)));
        UixStyleRegistry.Register(UixTitleCardStyles.ScrimClass,
            _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.5f }.WithFill(Magenta)));
        UixTitleCardPaint p = UixTitleCardStyles.Paint(Theme, 1f);
        Assert.Equal(Magenta, p.RuleColor);
        Assert.Equal(Magenta.MultiplyAlpha(0.5f), p.ScrimColor);
    }

    [Fact]
    public void Paint_StyleDocumentOverride_Applies_AndResetRestores()
    {
        UixTitleCardPaint before = UixTitleCardStyles.Paint(Theme, 1f, UixTitleCardKind.Storm);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "titlecard.title.storm", "base": "titlecard.title.storm", "states": { "normal": { "border-width": 4 } } }
            """));
        Assert.Equal(4f, UixTitleCardStyles.Paint(Theme, 1f, UixTitleCardKind.Storm).ShadowOffset);
        Assert.Equal(2f, UixTitleCardStyles.Paint(Theme, 1f).ShadowOffset);

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(before, UixTitleCardStyles.Paint(Theme, 1f, UixTitleCardKind.Storm));
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixTitleCardStyles.Title(null!));
        Assert.Throws<ArgumentNullException>(() => UixTitleCardStyles.Subtitle(null!));
        Assert.Throws<ArgumentNullException>(() => UixTitleCardStyles.Rule(null!));
        Assert.Throws<ArgumentNullException>(() => UixTitleCardStyles.Scrim(null!));
        Assert.Throws<ArgumentNullException>(() => UixTitleCardStyles.Paint(null!, 1f));
        Assert.Throws<ArgumentNullException>(() => UixTitleCardStyles.TitleSize(null!));
    }
}
