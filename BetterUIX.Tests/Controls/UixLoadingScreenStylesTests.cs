using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>World loading screens style classes (<see cref="UixLoadingScreenStyles"/>): names, alphas, colours, factories.</summary>
public class UixLoadingScreenStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    internal static readonly string[] Names =
    {
        "loading.panel", "loading.panel.error", "loading.status", "loading.logline", "loading.logline.meta", "loading.logline.error",
        "loading.message", "loading.title", "loading.reason", "loading.backdrop",
    };

    internal static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        UixLoadingScreenStyles.PanelClass => UixLoadingScreenStyles.Panel(theme),
        UixLoadingScreenStyles.PanelErrorClass => UixLoadingScreenStyles.PanelError(theme),
        UixLoadingScreenStyles.StatusClass => UixLoadingScreenStyles.Status(theme),
        UixLoadingScreenStyles.LogLineClass => UixLoadingScreenStyles.LogLine(theme),
        UixLoadingScreenStyles.LogLineMetaClass => UixLoadingScreenStyles.LogLineMeta(theme),
        UixLoadingScreenStyles.LogLineErrorClass => UixLoadingScreenStyles.LogLineError(theme),
        UixLoadingScreenStyles.MessageClass => UixLoadingScreenStyles.Message(theme),
        UixLoadingScreenStyles.TitleClass => UixLoadingScreenStyles.Title(theme),
        UixLoadingScreenStyles.ReasonClass => UixLoadingScreenStyles.Reason(theme),
        UixLoadingScreenStyles.BackdropClass => UixLoadingScreenStyles.Backdrop(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    [Fact]
    public void AllClasses_TenDistinct_InRegistrationOrder()
    {
        Assert.Equal(Names, UixLoadingScreenStyles.AllClasses);
        Assert.Equal(10, UixLoadingScreenStyles.AllClasses.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void AlphaConstants()
    {
        Assert.Equal(0.6f, UixLoadingScreenStyles.PanelFillAlpha);
        Assert.Equal(0.7f, UixLoadingScreenStyles.PanelBorderAlpha);
        Assert.Equal(0.18f, UixLoadingScreenStyles.ErrorLineFillAlpha);
        Assert.Equal(1f, UixLoadingScreenStyles.MetaTextAlpha);
    }

    /// <summary>Expected hex values from the playground port (<c>loadingColors</c> in js/mainmenu-loading-consts.js) per C# preset (rustbound / grave-moss are playground-only presets).</summary>
    [Theory]
    [InlineData("default", "#18181b91", "#3f3f46b2", "#ef4444", "#ef44442e", "#fafafa", "#a1a1aa", "#a1a1aa")]
    [InlineData("ember-ash", "#1d161191", "#4a392bb2", "#c8402f", "#c8402f2e", "#eedfc4", "#ad9a80", "#ad9a80")]
    [InlineData("ash-blood", "#211c1991", "#4e433ab2", "#a94e47", "#a94e472e", "#e8ddcc", "#ab9c89", "#ab9c89")]
    public void Colors_MatchPlaygroundPort(string presetId, string panelFill, string panelBorder, string errorBorder, string errorLineFill,
        string text, string meta, string status)
    {
        UixLoadingColors k = UixLoadingScreenStyles.Colors(UixThemePresets.Get(presetId).Theme);
        Assert.Equal(panelFill, k.PanelFill.ToHex());
        Assert.Equal(panelBorder, k.PanelBorder.ToHex());
        Assert.Equal(errorBorder, k.ErrorBorder.ToHex());
        Assert.Equal(errorLineFill, k.ErrorLineFill.ToHex());
        Assert.Equal(text, k.Text.ToHex());
        Assert.Equal(meta, k.Meta.ToHex());
        Assert.Equal(status, k.Status.ToHex());
    }

    [Fact]
    public void Panel_SurfaceFill_BorderHairline_RadiusMd()
    {
        UixStateStyles s = UixLoadingScreenStyles.Panel(Theme);
        Assert.Equal(C.Surface.MultiplyAlpha(0.6f), s.Normal.FillFrom);
        Assert.Equal(s.Normal.FillFrom, s.Normal.FillTo);
        Assert.Equal(C.Border.MultiplyAlpha(0.7f), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void PanelError_PanelWithDangerBorder()
    {
        UixStateStyles s = UixLoadingScreenStyles.PanelError(Theme);
        Assert.Equal(UixLoadingScreenStyles.Panel(Theme).Normal with { BorderColor = C.Danger }, s.Normal);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void LogLineError_DangerFill_RadiusSm_TextColour()
    {
        UixStateStyles s = UixLoadingScreenStyles.LogLineError(Theme);
        Assert.Equal(C.Danger.MultiplyAlpha(0.18f), s.Normal.FillFrom);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Theory]
    [InlineData(UixLoadingScreenStyles.StatusClass, true)]
    [InlineData(UixLoadingScreenStyles.LogLineMetaClass, true)]
    [InlineData(UixLoadingScreenStyles.LogLineClass, false)]
    [InlineData(UixLoadingScreenStyles.MessageClass, false)]
    [InlineData(UixLoadingScreenStyles.TitleClass, false)]
    [InlineData(UixLoadingScreenStyles.ReasonClass, false)]
    public void TextOnly_Classes(string name, bool muted)
    {
        UixStateStyles s = Factory(name, Theme);
        Assert.Equal(muted ? C.TextMuted : C.Text, s.Normal.TextColor);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void Backdrop_ClassName()
    {
        Assert.Equal("loading.backdrop", UixLoadingScreenStyles.BackdropClass);
        Assert.Equal(UixLoadingScreenStyles.BackdropClass, UixLoadingScreenStyles.AllClasses[^1]);
    }

    /// <summary>The developer log screen's backdrop: the theme background as-is (opaque on every preset), the text colour, uniform.</summary>
    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Backdrop_ThemeBackground_Opaque_EveryPreset(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixLoadingScreenStyles.Backdrop(theme);
        Assert.Equal(theme.Colors.Background, s.Normal.FillFrom);
        Assert.Equal(s.Normal.FillFrom, s.Normal.FillTo);
        Assert.Equal(1f, s.Normal.FillFrom.A);
        Assert.Equal(theme.Colors.Text, s.Normal.TextColor);
        UixWorldsStylesTests.AssertUniform(s);
    }

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Fact]
    public void Factories_NullTheme_Throw()
    {
        foreach (string name in Names)
        {
            Assert.Throws<ArgumentNullException>(() => Factory(name, null!));
        }
        Assert.Throws<ArgumentNullException>(() => UixLoadingScreenStyles.Colors(null!));
    }
}

/// <summary>Registry side of the loading screens style classes (global registry state).</summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixLoadingScreenStyleRegistryTests : IDisposable
{
    public UixLoadingScreenStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> ByPreset()
        => UixThemePresets.Ids.SelectMany(id => UixLoadingScreenStyles.AllClasses.Select(n => new object[] { n, id }));

    [Theory]
    [MemberData(nameof(ByPreset))]
    public void Registered_ResolvesToFactory(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet(name, out _), name);
        Assert.Equal(UixLoadingScreenStylesTests.Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
    }

    [Fact]
    public void ResetToBuiltIns_KeepsTheTenClasses()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixLoadingScreenStyles.PanelClass, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in UixLoadingScreenStyles.AllClasses)
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.Equal(UixLoadingScreenStylesTests.Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        }
    }

    [Fact]
    public void StyleDocument_OverridesPanel()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "loading.panel", "base": "loading.panel", "states": { "normal": { "fill": "#203040" } } }
            """));
        UixStateStyles s = UixStyleRegistry.Resolve(UixLoadingScreenStyles.PanelClass, theme);
        Assert.Equal(UixColor.FromHex("#203040"), s.Normal.FillFrom);
        Assert.Equal(theme.Radii.Md, s.Normal.Radius);
    }
}
