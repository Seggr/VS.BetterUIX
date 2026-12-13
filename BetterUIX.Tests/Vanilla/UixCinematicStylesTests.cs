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
/// Cinematic transitions (FEAT-0077), the look: <see cref="UixCinematicStyles"/> (classes <c>cinematic.fade</c> and
/// <c>cinematic.letterbox</c>, theme shadow x the class alphas, colour helpers resolved through the registry). Registry state is global,
/// hence the collection and the reset around every test.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixCinematicStylesTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    private static readonly UixColor Magenta = new(1f, 0f, 1f, 1f);

    public UixCinematicStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Fact]
    public void Classes_NamesAndOrder()
    {
        Assert.Equal("cinematic.fade", UixCinematicStyles.FadeClass);
        Assert.Equal("cinematic.letterbox", UixCinematicStyles.LetterboxClass);
        Assert.Equal(new[] { "cinematic.fade", "cinematic.letterbox" }, UixCinematicStyles.Classes);
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(1f, UixCinematicStyles.FadeAlpha);
        Assert.Equal(1f, UixCinematicStyles.LetterboxAlpha);
    }

    [Fact]
    public void EveryClass_RegisteredAsBuiltIn()
    {
        foreach (string cls in UixCinematicStyles.Classes)
        {
            Assert.True(UixStyleRegistry.TryGet(cls, out _), cls);
        }
        Assert.Equal(UixCinematicStyles.Fade(Theme), UixStyleRegistry.Resolve(UixCinematicStyles.FadeClass, Theme));
        Assert.Equal(UixCinematicStyles.Letterbox(Theme), UixStyleRegistry.Resolve(UixCinematicStyles.LetterboxClass, Theme));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Defaults_ThemeShadowTimesTheClassAlpha(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.Equal(theme.Colors.Shadow.MultiplyAlpha(UixCinematicStyles.FadeAlpha), UixCinematicStyles.Fade(theme).Normal.FillFrom);
        Assert.Equal(theme.Colors.Shadow.MultiplyAlpha(UixCinematicStyles.LetterboxAlpha), UixCinematicStyles.Letterbox(theme).Normal.FillFrom);
        Assert.Equal(theme.Colors.Shadow, UixCinematicStyles.FadeColor(theme));
        Assert.Equal(theme.Colors.Shadow, UixCinematicStyles.LetterboxColor(theme));

        foreach (UixStateStyles s in new[] { UixCinematicStyles.Fade(theme), UixCinematicStyles.Letterbox(theme) })
        {
            Assert.Equal(s.Normal, s.Hover);
            Assert.Equal(s.Normal, s.Active);
            Assert.Equal(s.Normal, s.Disabled);
        }
    }

    [Fact]
    public void Colors_ResolveThroughTheRegistry_Independently()
    {
        UixStyleRegistry.Register(UixCinematicStyles.FadeClass, _ => UixStateStyles.Uniform(new UixVisual().WithFill(Magenta)));
        Assert.Equal(Magenta, UixCinematicStyles.FadeColor(Theme));
        Assert.Equal(Theme.Colors.Shadow, UixCinematicStyles.LetterboxColor(Theme));

        UixStyleRegistry.Register(UixCinematicStyles.LetterboxClass,
            _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.5f }.WithFill(Magenta)));
        Assert.Equal(Magenta.MultiplyAlpha(0.5f), UixCinematicStyles.LetterboxColor(Theme)); // class opacity folded in
        Assert.Equal(Magenta, UixCinematicStyles.FadeColor(Theme));
    }

    [Fact]
    public void StyleDocumentOverride_TranslucentFade_AndResetRestores()
    {
        UixColor before = UixCinematicStyles.FadeColor(Theme);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "cinematic.fade", "base": "cinematic.fade", "states": { "normal": { "opacity": 0.5 } } }
            """));
        Assert.Equal(Theme.Colors.Shadow.MultiplyAlpha(0.5f), UixCinematicStyles.FadeColor(Theme));
        Assert.Equal(Theme.Colors.Shadow, UixCinematicStyles.LetterboxColor(Theme));

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(before, UixCinematicStyles.FadeColor(Theme));
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixCinematicStyles.Fade(null!));
        Assert.Throws<ArgumentNullException>(() => UixCinematicStyles.Letterbox(null!));
        Assert.Throws<ArgumentNullException>(() => UixCinematicStyles.FadeColor(null!));
        Assert.Throws<ArgumentNullException>(() => UixCinematicStyles.LetterboxColor(null!));
    }
}
