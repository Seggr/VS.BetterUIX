using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// The movie-credits style classes of <see cref="UixMainMenuStyles"/> (FEAT-0057 c6): <c>mainmenu.credits.title</c>, <c>.subtitle</c>,
/// <c>.subheading</c>, <c>.role</c> (new) plus the reused <c>.heading</c> / <c>.name</c>; colour mixes from <see cref="UixCreditsMovieStyle"/>.
/// </summary>
public class UixMainMenuCreditsStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    /// <summary><paramref name="v"/> with the default credits outline: opaque black, 1.5 unscaled, in the border fields.</summary>
    private static UixVisual Outlined(UixVisual v) => v with { BorderColor = new UixColor(0f, 0f, 0f, 1f), BorderWidth = 1.5f };

    private static void AssertUniform(UixStateStyles s)
    {
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void ClassConstants()
    {
        Assert.Equal("mainmenu.credits.title", UixMainMenuStyles.CreditsTitleClass);
        Assert.Equal("mainmenu.credits.subtitle", UixMainMenuStyles.CreditsSubtitleClass);
        Assert.Equal("mainmenu.credits.subheading", UixMainMenuStyles.CreditsSubheadingClass);
        Assert.Equal("mainmenu.credits.role", UixMainMenuStyles.CreditsRoleClass);
    }

    [Fact]
    public void MixConstants()
    {
        Assert.Equal(0.35f, UixCreditsMovieStyle.TitleTextMix);
        Assert.Equal(0.25f, UixCreditsMovieStyle.SubheadingTextMix);
        Assert.Equal(1f, UixCreditsMovieStyle.SubtitleAlpha);
        Assert.Equal(1f, UixCreditsMovieStyle.RoleAlpha);
    }

    [Fact]
    public void CreditsClasses_InPartOrder()
    {
        Assert.Equal(new[]
        {
            "mainmenu.credits.title", "mainmenu.credits.subtitle", "mainmenu.credits.heading", "mainmenu.credits.subheading",
            "mainmenu.credits.role", "mainmenu.credits.name",
        }, UixMainMenuStyles.CreditsClasses);
        Assert.Equal(Enum.GetValues<UixCreditsMoviePart>().Select(UixMainMenuStyles.CreditsClass), UixMainMenuStyles.CreditsClasses);
    }

    [Theory]
    [InlineData(UixCreditsMoviePart.Title, "mainmenu.credits.title")]
    [InlineData(UixCreditsMoviePart.Subtitle, "mainmenu.credits.subtitle")]
    [InlineData(UixCreditsMoviePart.Heading, "mainmenu.credits.heading")]
    [InlineData(UixCreditsMoviePart.Subheading, "mainmenu.credits.subheading")]
    [InlineData(UixCreditsMoviePart.Role, "mainmenu.credits.role")]
    [InlineData(UixCreditsMoviePart.Name, "mainmenu.credits.name")]
    public void CreditsClass_MapsEachPart(UixCreditsMoviePart part, string expected)
        => Assert.Equal(expected, UixMainMenuStyles.CreditsClass(part));

    [Fact]
    public void Title_PrimaryLightened035_Opaque_Uniform()
    {
        UixStateStyles s = UixMainMenuStyles.CreditsTitle(Theme);
        Assert.Equal(Outlined(new UixVisual { TextColor = Theme.Colors.Primary.Lighten(0.35f).WithAlpha(1f) }), s.Normal);
        AssertUniform(s);
    }

    [Fact]
    public void Subheading_PrimaryLightened025_Opaque_Uniform()
    {
        UixStateStyles s = UixMainMenuStyles.CreditsSubheading(Theme);
        Assert.Equal(Outlined(new UixVisual { TextColor = Theme.Colors.Primary.Lighten(0.25f).WithAlpha(1f) }), s.Normal);
        AssertUniform(s);
    }

    [Fact]
    public void SubtitleAndRole_MutedTextAtFullAlpha_Uniform()
    {
        UixStateStyles subtitle = UixMainMenuStyles.CreditsSubtitle(Theme);
        UixStateStyles role = UixMainMenuStyles.CreditsRole(Theme);
        Assert.Equal(Outlined(new UixVisual { TextColor = Theme.Colors.TextMuted.MultiplyAlpha(1f) }), subtitle.Normal);
        Assert.Equal(Theme.Colors.TextMuted, subtitle.Normal.TextColor);
        Assert.Equal(Outlined(new UixVisual { TextColor = Theme.Colors.TextMuted.MultiplyAlpha(1f) }), role.Normal);
        AssertUniform(subtitle);
        AssertUniform(role);
    }

    [Fact]
    public void EveryPreset_VisibleText_TitleAndSubheadingOpaque_Distinct()
    {
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            Assert.Equal(1f, UixMainMenuStyles.CreditsTitle(theme).Normal.TextColor.A);
            Assert.Equal(1f, UixMainMenuStyles.CreditsSubheading(theme).Normal.TextColor.A);
            Assert.True(UixMainMenuStyles.CreditsSubtitle(theme).Normal.TextColor.A > 0f, id);
            Assert.True(UixMainMenuStyles.CreditsRole(theme).Normal.TextColor.A > 0f, id);
            Assert.Equal(theme.Colors.Primary.Lighten(UixCreditsMovieStyle.TitleTextMix).WithAlpha(1f),
                UixMainMenuStyles.CreditsTitle(theme).Normal.TextColor);
        }
    }

    [Fact]
    public void OutlineConstants()
    {
        Assert.Equal(1.5f, UixCreditsOutline.Width);
        Assert.Equal(1f, UixCreditsOutline.Alpha);
    }

    [Fact]
    public void CreditsOutlineApply_SetsOnlyTheBorderFields()
    {
        var v = new UixVisual { TextColor = UixColor.White, Opacity = 0.5f, BorderColor = UixColor.White, BorderWidth = 7f };
        UixVisual o = UixCreditsOutline.Apply(v);
        Assert.Equal(v with { BorderColor = new UixColor(0f, 0f, 0f, 1f), BorderWidth = 1.5f }, o);
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.CreditsTitle(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.CreditsSubtitle(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.CreditsSubheading(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.CreditsRole(null!));
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixMainMenuCreditsStyleRegistryTests : IDisposable
{
    public UixMainMenuCreditsStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        "mainmenu.credits.title" => UixMainMenuStyles.CreditsTitle(theme),
        "mainmenu.credits.subtitle" => UixMainMenuStyles.CreditsSubtitle(theme),
        "mainmenu.credits.subheading" => UixMainMenuStyles.CreditsSubheading(theme),
        "mainmenu.credits.role" => UixMainMenuStyles.CreditsRole(theme),
        "mainmenu.credits.heading" => UixMainMenuStyles.CreditsHeading(theme),
        "mainmenu.credits.name" => UixMainMenuStyles.CreditsName(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    public static IEnumerable<object[]> NamesByPreset()
        => UixThemePresets.Ids.SelectMany(id => UixMainMenuStyles.CreditsClasses.Select(n => new object[] { n, id }));

    [Theory]
    [MemberData(nameof(NamesByPreset))]
    public void Registered_ResolvesToFactory_ForEveryPreset(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet(name, out _), name);
        Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
    }

    /// <summary>Every <c>mainmenu.credits.*</c> class resolves (via the registry) to the default black 1.5 outline, for every preset.</summary>
    [Theory]
    [MemberData(nameof(NamesByPreset))]
    public void Registered_DefaultBlackOutline_ForEveryPreset(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixStyleRegistry.Resolve(name, theme);
        foreach (UixVisual v in new[] { s.Normal, s.Hover, s.Active, s.Disabled })
        {
            Assert.Equal(new UixColor(0f, 0f, 0f, 1f), v.BorderColor);
            Assert.Equal(1.5f, v.BorderWidth);
        }
        // At GUI scale 1 the outline rounds to 2 device px (R3), at 2 to 3; padding = ceil(width).
        UixTextOutline at1 = UixTextOutline.Of(s.Normal, 1f);
        Assert.True(at1.IsVisible);
        Assert.Equal(new UixTextOutline(new UixColor(0f, 0f, 0f, 1f), 2f), at1);
        Assert.Equal(3f, UixTextOutline.Of(s.Normal, 2f).Width);
        Assert.Equal(2, at1.Padding);
    }

    [Fact]
    public void StyleDocument_BorderWidthZero_RemovesOutline()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mainmenu.credits.name", "base": "mainmenu.credits.name", "states": { "normal": { "border-width": 0 } } }
            """));
        UixStateStyles s = UixStyleRegistry.Resolve("mainmenu.credits.name", theme);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(UixTextOutline.None, UixTextOutline.Of(s.Normal, 1f));
        Assert.Equal(UixMainMenuStyles.CreditsName(theme).Normal.TextColor, s.Normal.TextColor);
    }

    [Fact]
    public void StyleDocument_RecoloursOutline()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mainmenu.credits.heading", "base": "mainmenu.credits.heading", "states": { "normal": { "border-color": "#ff0000", "border-width": 3 } } }
            """));
        UixTextOutline o = UixTextOutline.Of(UixStyleRegistry.Resolve("mainmenu.credits.heading", theme).Normal, 1f);
        Assert.Equal(UixColor.FromHex("#ff0000"), o.Color);
        Assert.Equal(3f, o.Width);
    }

    [Fact]
    public void StyleDocument_OverridesRole_SurvivesReset()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mainmenu.credits.role", "base": "mainmenu.credits.role", "states": { "normal": { "text-color": "#ff8800" } } }
            """));
        Assert.Equal(UixColor.FromHex("#ff8800"), UixStyleRegistry.Resolve("mainmenu.credits.role", theme).Normal.TextColor);
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(UixMainMenuStyles.CreditsRole(theme), UixStyleRegistry.Resolve("mainmenu.credits.role", theme));
    }
}
