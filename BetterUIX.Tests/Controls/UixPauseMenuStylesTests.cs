using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>In-game pause menu style classes (<see cref="UixPauseMenuStyles"/>, playground <c>pauseColors</c> / <c>PAUSE_STYLE</c>).</summary>
public class UixPauseMenuStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    private static void AssertUniform(UixStateStyles s)
    {
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void ClassConstants_AndAllClassesInOrder()
    {
        Assert.Equal("pause.scrim", UixPauseMenuStyles.ScrimClass);
        Assert.Equal("pause.panel", UixPauseMenuStyles.PanelClass);
        Assert.Equal("pause.heading", UixPauseMenuStyles.HeadingClass);
        Assert.Equal("pause.status", UixPauseMenuStyles.StatusClass);
        Assert.Equal("pause.status.ok", UixPauseMenuStyles.StatusOkClass);
        Assert.Equal("pause.status.warn", UixPauseMenuStyles.StatusWarnClass);
        Assert.Equal("pause.body", UixPauseMenuStyles.BodyClass);
        Assert.Equal(
            new[] { "pause.scrim", "pause.panel", "pause.heading", "pause.status", "pause.status.ok", "pause.status.warn", "pause.body" },
            UixPauseMenuStyles.AllClasses);
    }

    [Fact]
    public void AlphaConstants()
    {
        Assert.Equal(0.75f, UixPauseMenuStyles.ScrimAlpha);
        Assert.Equal(0.6f, UixPauseMenuStyles.PanelFillAlpha);
        Assert.Equal(0.7f, UixPauseMenuStyles.PanelBorderAlpha);
        Assert.Equal(0.16f, UixPauseMenuStyles.StatusFillAlpha);
        Assert.Equal(0.9f, UixPauseMenuStyles.HeadingShadowAlpha);
    }

    /// <summary>Port of the playground's <c>pauseColors(theme)</c>, compared as hex like the JS returns them.</summary>
    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Colors_MatchPlaygroundPauseColors(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColorTokens c = theme.Colors;
        UixPauseMenuColors k = UixPauseMenuStyles.Colors(theme);
        Assert.Equal(c.Overlay.MultiplyAlpha(0.75f).ToHex(), k.Scrim.ToHex());
        Assert.Equal(c.Surface.MultiplyAlpha(0.6f).ToHex(), k.PanelFill.ToHex());
        Assert.Equal(c.Border.MultiplyAlpha(0.7f).ToHex(), k.PanelBorder.ToHex());
        Assert.Equal(c.Text.ToHex(), k.Heading.ToHex());
        Assert.Equal(c.Shadow.MultiplyAlpha(0.9f).ToHex(), k.HeadingShadow.ToHex());
        Assert.Equal(c.Text.ToHex(), k.Text.ToHex());
        Assert.Equal(c.TextMuted.ToHex(), k.Muted.ToHex());
        Assert.Equal(c.Success.ToHex(), k.OkIcon.ToHex());
        Assert.Equal(c.Success.MultiplyAlpha(0.16f).ToHex(), k.OkFill.ToHex());
        Assert.Equal(c.Warning.ToHex(), k.WarnIcon.ToHex());
        Assert.Equal(c.Warning.MultiplyAlpha(0.16f).ToHex(), k.WarnFill.ToHex());
        // The status fills are faint, the scrim translucent.
        Assert.True(k.OkFill.A < c.Success.A || c.Success.A == 0f, presetId);
        Assert.True(k.Scrim.A <= c.Overlay.A, presetId);
    }

    [Fact]
    public void Scrim_OverlayThreeQuarters_NoRadius_Uniform()
    {
        UixStateStyles s = UixPauseMenuStyles.Scrim(Theme);
        Assert.Equal(C.Overlay.MultiplyAlpha(0.75f), s.Normal.FillFrom);
        Assert.Equal(C.Overlay.MultiplyAlpha(0.75f), s.Normal.FillTo);
        Assert.Equal(0f, s.Normal.Radius);
        Assert.Equal(0f, s.Normal.BorderWidth);
        AssertUniform(s);
    }

    [Fact]
    public void Panel_SurfaceFill_BorderHairline_RadiusMd_Uniform()
    {
        UixStateStyles s = UixPauseMenuStyles.Panel(Theme);
        Assert.Equal(C.Surface.MultiplyAlpha(0.6f), s.Normal.FillFrom);
        Assert.Equal(C.Surface.MultiplyAlpha(0.6f), s.Normal.FillTo);
        Assert.Equal(C.Border.MultiplyAlpha(0.7f), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        AssertUniform(s);
    }

    [Fact]
    public void Panel_IsTheGreetingBoxRecipe()
    {
        // Approved mock: the pause panel reuses the main menu greeting box look.
        Assert.Equal(UixMainMenuStyles.Greeting(Theme), UixPauseMenuStyles.Panel(Theme));
    }

    [Fact]
    public void HeadingAndBody_TextOnly_Uniform()
    {
        foreach (UixStateStyles s in new[] { UixPauseMenuStyles.Heading(Theme), UixPauseMenuStyles.Body(Theme) })
        {
            Assert.Equal(C.Text, s.Normal.TextColor);
            Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
            Assert.Equal(UixColor.Transparent, s.Normal.FillTo);
            Assert.Equal(0f, s.Normal.BorderWidth);
            AssertUniform(s);
        }
    }

    [Fact]
    public void Status_TextColour_MutedIconBorder_NoFill_RadiusSm()
    {
        UixStateStyles s = UixPauseMenuStyles.Status(Theme);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(C.TextMuted, s.Normal.BorderColor);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        AssertUniform(s);
    }

    [Fact]
    public void StatusOk_SuccessFaintFill_SuccessIcon_TextColour()
    {
        UixStateStyles s = UixPauseMenuStyles.StatusOk(Theme);
        Assert.Equal(C.Success.MultiplyAlpha(0.16f), s.Normal.FillFrom);
        Assert.Equal(C.Success.MultiplyAlpha(0.16f), s.Normal.FillTo);
        Assert.Equal(C.Success, s.Normal.BorderColor);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        AssertUniform(s);
    }

    [Fact]
    public void StatusWarn_WarningFaintFill_WarningIcon_TextColour()
    {
        UixStateStyles s = UixPauseMenuStyles.StatusWarn(Theme);
        Assert.Equal(C.Warning.MultiplyAlpha(0.16f), s.Normal.FillFrom);
        Assert.Equal(C.Warning.MultiplyAlpha(0.16f), s.Normal.FillTo);
        Assert.Equal(C.Warning, s.Normal.BorderColor);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        AssertUniform(s);
    }

    [Theory]
    [InlineData(UixPauseStatusTone.Neutral, "pause.status")]
    [InlineData(UixPauseStatusTone.Ok, "pause.status.ok")]
    [InlineData(UixPauseStatusTone.Warn, "pause.status.warn")]
    [InlineData((UixPauseStatusTone)99, "pause.status")]
    public void StatusClassFor(UixPauseStatusTone tone, string expected)
        => Assert.Equal(expected, UixPauseMenuStyles.StatusClassFor(tone));

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixPauseMenuStyles.Colors(null!));
        Assert.Throws<ArgumentNullException>(() => UixPauseMenuStyles.Scrim(null!));
        Assert.Throws<ArgumentNullException>(() => UixPauseMenuStyles.Panel(null!));
        Assert.Throws<ArgumentNullException>(() => UixPauseMenuStyles.Heading(null!));
        Assert.Throws<ArgumentNullException>(() => UixPauseMenuStyles.Status(null!));
        Assert.Throws<ArgumentNullException>(() => UixPauseMenuStyles.StatusOk(null!));
        Assert.Throws<ArgumentNullException>(() => UixPauseMenuStyles.StatusWarn(null!));
        Assert.Throws<ArgumentNullException>(() => UixPauseMenuStyles.Body(null!));
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixPauseMenuStyleRegistryTests : IDisposable
{
    public UixPauseMenuStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        "pause.scrim" => UixPauseMenuStyles.Scrim(theme),
        "pause.panel" => UixPauseMenuStyles.Panel(theme),
        "pause.heading" => UixPauseMenuStyles.Heading(theme),
        "pause.status" => UixPauseMenuStyles.Status(theme),
        "pause.status.ok" => UixPauseMenuStyles.StatusOk(theme),
        "pause.status.warn" => UixPauseMenuStyles.StatusWarn(theme),
        "pause.body" => UixPauseMenuStyles.Body(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    public static IEnumerable<object[]> NamesByPreset()
        => UixThemePresets.Ids.SelectMany(id => UixPauseMenuStyles.AllClasses.Select(n => new object[] { n, id }));

    [Theory]
    [MemberData(nameof(NamesByPreset))]
    public void Registered_ResolvesToFactory_ForEveryPreset(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet(name, out _), name);
        Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
    }

    [Theory]
    [InlineData("Pause.Scrim")]
    [InlineData("PAUSE.STATUS.OK")]
    [InlineData("pause.Status.Warn")]
    public void CaseInsensitive(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out _));
        Assert.Equal(Factory(name.ToLowerInvariant(), UixDefaultTheme.Dark), UixStyleRegistry.Resolve(name, UixDefaultTheme.Dark));
    }

    [Fact]
    public void StyleDocument_OverridesOneClass_OthersUntouched()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "pause.status.warn", "base": "pause.status.warn", "states": { "normal": { "fill": "#ff000040", "text-color": "#ffee00" } } }
            """));
        UixStateStyles warn = UixStyleRegistry.Resolve("pause.status.warn", theme);
        Assert.Equal(UixColor.FromHex("#ff000040"), warn.Normal.FillFrom);
        Assert.Equal(UixColor.FromHex("#ffee00"), warn.Normal.TextColor);
        // Untouched properties keep the built-in (base) look: the icon colour.
        Assert.Equal(UixPauseMenuStyles.StatusWarn(theme).Normal.BorderColor, warn.Normal.BorderColor);
        Assert.Equal(UixPauseMenuStyles.StatusOk(theme), UixStyleRegistry.Resolve("pause.status.ok", theme));
        Assert.Equal(UixPauseMenuStyles.Panel(theme), UixStyleRegistry.Resolve("pause.panel", theme));
    }

    [Fact]
    public void SurviveResetToBuiltIns()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        foreach (string name in UixPauseMenuStyles.AllClasses)
        {
            UixStyleRegistry.Register(name, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        }
        Assert.NotEqual(Factory("pause.scrim", theme), UixStyleRegistry.Resolve("pause.scrim", theme));
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in UixPauseMenuStyles.AllClasses)
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        }
    }
}
