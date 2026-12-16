using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// Style classes of the native mod-settings pages: <see cref="UixSettingsStyles"/> (<c>settings.actionbar</c>,
/// <c>settings.status.{info,ok,warning,error}</c>) and the generic nav list additions <c>nav.heading</c> / <c>nav.scroll</c>
/// (<see cref="UixNavigationStyles"/>), plus the tab strip's overflow arrows <c>tabs.scroll</c> (default = the <c>nav.scroll</c> look). Registry state is global, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixSettingsStylesTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    public UixSettingsStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static readonly string[] Names =
    {
        UixSettingsStyles.ActionBarClass, UixSettingsStyles.StatusInfoClass, UixSettingsStyles.StatusOkClass,
        UixSettingsStyles.StatusWarningClass, UixSettingsStyles.StatusErrorClass, UixNavigationStyles.HeadingClass,
        UixNavigationStyles.ScrollArrowClass, UixNavigationStyles.TabScrollArrowClass,
    };

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        UixSettingsStyles.ActionBarClass => UixSettingsStyles.ActionBar(theme),
        UixSettingsStyles.StatusInfoClass => UixSettingsStyles.StatusInfo(theme),
        UixSettingsStyles.StatusOkClass => UixSettingsStyles.StatusOk(theme),
        UixSettingsStyles.StatusWarningClass => UixSettingsStyles.StatusWarning(theme),
        UixSettingsStyles.StatusErrorClass => UixSettingsStyles.StatusError(theme),
        UixNavigationStyles.HeadingClass => UixNavigationStyles.Heading(theme),
        UixNavigationStyles.ScrollArrowClass => UixNavigationStyles.ScrollArrow(theme),
        UixNavigationStyles.TabScrollArrowClass => UixNavigationStyles.TabScrollArrow(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    public static IEnumerable<object[]> ByPreset() => UixThemePresets.Ids.SelectMany(id => Names.Select(n => new object[] { n, id }));

    // ---------- constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal("settings.actionbar", UixSettingsStyles.ActionBarClass);
        Assert.Equal("settings.status.info", UixSettingsStyles.StatusInfoClass);
        Assert.Equal("settings.status.ok", UixSettingsStyles.StatusOkClass);
        Assert.Equal("settings.status.warning", UixSettingsStyles.StatusWarningClass);
        Assert.Equal("settings.status.error", UixSettingsStyles.StatusErrorClass);
        Assert.Equal(0.55f, UixSettingsStyles.ActionBarFillAlpha);
        Assert.Equal("nav.heading", UixNavigationStyles.HeadingClass);
        Assert.Equal("nav.scroll", UixNavigationStyles.ScrollArrowClass);
        Assert.Equal("tabs.scroll", UixNavigationStyles.TabScrollArrowClass);
        Assert.Equal(4f, UixNavigationStyles.HeadingBottomInset);
    }

    [Theory]
    [InlineData(UixSettingsStatusKind.Info, "settings.status.info")]
    [InlineData(UixSettingsStatusKind.Ok, "settings.status.ok")]
    [InlineData(UixSettingsStatusKind.Warning, "settings.status.warning")]
    [InlineData(UixSettingsStatusKind.Error, "settings.status.error")]
    [InlineData((UixSettingsStatusKind)99, "settings.status.info")]
    public void StatusClass_PerKind(UixSettingsStatusKind kind, string expected)
    {
        Assert.Equal(expected, UixSettingsStyles.StatusClass(kind));
    }

    // ---------- registration ----------

    [Theory]
    [MemberData(nameof(ByPreset))]
    public void Registered_ResolvesToDefault(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet(name, out _), name);
        Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
    }

    [Fact]
    public void ResetToBuiltIns_RestoresOverriddenClasses()
    {
        foreach (string name in Names)
        {
            UixStyleRegistry.Register(name, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        }
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in Names)
        {
            Assert.Equal(Factory(name, Theme), UixStyleRegistry.Resolve(name, Theme));
        }
    }

    [Fact]
    public void StyleDocument_OverridesTheActionBar_OnTopOfItself()
    {
        UixStateStyles builtIn = UixStyleRegistry.Resolve(UixSettingsStyles.ActionBarClass, Theme);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "settings.actionbar", "base": "settings.actionbar", "states": { "normal": { "border-width": 2 } } }
            """));

        UixStateStyles s = UixStyleRegistry.Resolve(UixSettingsStyles.ActionBarClass, Theme);

        Assert.Equal(2f, s.Normal.BorderWidth);
        Assert.Equal(builtIn.Normal.FillFrom, s.Normal.FillFrom);
    }

    // ---------- builders ----------

    [Fact]
    public void ActionBar_RaisedSurfaceAtTheFillAlpha_BorderFrame_Uniform()
    {
        UixStateStyles s = UixSettingsStyles.ActionBar(Theme);

        Assert.Equal(C.SurfaceRaised.WithAlpha(C.SurfaceRaised.A * 0.55f), s.Normal.FillFrom);
        Assert.Equal(s.Normal.FillFrom, s.Normal.FillTo);
        Assert.Equal(C.Border, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    public static IEnumerable<object[]> StatusTones() => new[]
    {
        new object[] { UixSettingsStatusKind.Info },
        new object[] { UixSettingsStatusKind.Ok },
        new object[] { UixSettingsStatusKind.Warning },
        new object[] { UixSettingsStatusKind.Error },
    };

    private static UixStateStyles Status(UixSettingsStatusKind kind, UixTheme theme) => kind switch
    {
        UixSettingsStatusKind.Ok => UixSettingsStyles.StatusOk(theme),
        UixSettingsStatusKind.Warning => UixSettingsStyles.StatusWarning(theme),
        UixSettingsStatusKind.Error => UixSettingsStyles.StatusError(theme),
        _ => UixSettingsStyles.StatusInfo(theme),
    };

    private static UixColor ExpectedText(UixSettingsStatusKind kind) => kind switch
    {
        UixSettingsStatusKind.Ok => C.Success,
        UixSettingsStatusKind.Warning => C.Warning,
        UixSettingsStatusKind.Error => UixFormStyles.ErrorText(C),
        _ => C.TextMuted,
    };

    [Theory]
    [MemberData(nameof(StatusTones))]
    public void Status_TextOnly_ToneColour_DisabledMuted(UixSettingsStatusKind kind)
    {
        UixStateStyles s = Status(kind, Theme);

        Assert.Equal(ExpectedText(kind), s.Normal.TextColor);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledMutedOpacity }, s.Disabled);
    }

    [Fact]
    public void Status_TonesDiffer()
    {
        UixColor[] colours = StatusTones().Select(r => Status((UixSettingsStatusKind)r[0], Theme).Normal.TextColor).ToArray();
        Assert.Equal(colours.Length, colours.Distinct().Count());
    }

    [Fact]
    public void Heading_MutedText_NoFill_NeverInteractive()
    {
        UixStateStyles s = UixNavigationStyles.Heading(Theme);

        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(UixFormStyles.DisabledMutedOpacity, s.Disabled.Opacity);
    }

    [Fact]
    public void ScrollArrow_RestNoFill_HoverWash_PressedDarker_DisabledFaded()
    {
        UixStateStyles s = UixNavigationStyles.ScrollArrow(Theme);
        UixColor hover = UixNavigationStyles.HoverFill(C);

        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(hover, s.Hover.FillFrom);
        Assert.Equal(C.Text, s.Hover.TextColor);
        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);
        Assert.Equal(UixSelectionStyles.DisabledOpacity, s.Disabled.Opacity);
        Assert.Equal(C.TextMuted, s.Disabled.TextColor);
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void TabScrollArrow_DefaultEqualsTheNavScrollLook(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.Equal(UixNavigationStyles.ScrollArrow(theme), UixNavigationStyles.TabScrollArrow(theme));
        Assert.Equal(UixStyleRegistry.Resolve(UixNavigationStyles.ScrollArrowClass, theme),
            UixStyleRegistry.Resolve(UixNavigationStyles.TabScrollArrowClass, theme));
    }

    public static IEnumerable<object[]> Presets() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Fact]
    public void TabScrollArrow_OwnClass_OverridingNavScrollLeavesItAlone()
    {
        UixStateStyles tabsBefore = UixStyleRegistry.Resolve(UixNavigationStyles.TabScrollArrowClass, Theme);
        UixStyleRegistry.Register(UixNavigationStyles.ScrollArrowClass, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));

        Assert.Equal(tabsBefore, UixStyleRegistry.Resolve(UixNavigationStyles.TabScrollArrowClass, Theme));
        Assert.NotEqual(UixStyleRegistry.Resolve(UixNavigationStyles.ScrollArrowClass, Theme),
            UixStyleRegistry.Resolve(UixNavigationStyles.TabScrollArrowClass, Theme));
    }

    [Fact]
    public void Builders_NullTheme_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixSettingsStyles.ActionBar(null!));
        Assert.Throws<ArgumentNullException>(() => UixSettingsStyles.StatusInfo(null!));
        Assert.Throws<ArgumentNullException>(() => UixSettingsStyles.StatusOk(null!));
        Assert.Throws<ArgumentNullException>(() => UixSettingsStyles.StatusWarning(null!));
        Assert.Throws<ArgumentNullException>(() => UixSettingsStyles.StatusError(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.Heading(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.ScrollArrow(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.TabScrollArrow(null!));
    }
}
