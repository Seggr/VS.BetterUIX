using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>The batch 7b style factories: <see cref="UixToolDialogStyles"/>.</summary>
public class UixToolDialogStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    [Fact]
    public void ClassConstants()
    {
        Assert.Equal("hint.info", UixToolDialogStyles.InfoClass);
        Assert.Equal("hotkey.well", UixToolDialogStyles.HotkeyWellClass);
        Assert.Equal("status.ok", UixToolDialogStyles.StatusOkClass);
        Assert.Equal("status.error", UixToolDialogStyles.StatusErrorClass);
    }

    [Fact]
    public void Info_MutedAtRest_TextOnHover_NothingDrawn()
    {
        UixStateStyles s = UixToolDialogStyles.Info(Theme);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        Assert.Equal(UixColor.Transparent, s.Normal.FillTo);
        Assert.Equal(UixColor.Transparent, s.Normal.BorderColor);
        Assert.Equal(C.Text, s.Hover.TextColor);
        Assert.Equal(C.Text, s.Active.TextColor);
        Assert.Equal(s.Hover, s.Active);
        Assert.Equal(s.Normal with { TextColor = C.Text }, s.Hover);
        Assert.Equal(C.TextMuted, s.Disabled.TextColor);
        Assert.Equal(UixFormStyles.DisabledOpacity, s.Disabled.Opacity);
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledOpacity }, s.Disabled);
    }

    [Fact]
    public void HotkeyWell_InputWell_HoverBorder()
    {
        UixStateStyles s = UixToolDialogStyles.HotkeyWell(Theme);
        Assert.Equal(UixFormStyles.WellFill(C), s.Normal.FillFrom);
        Assert.Equal(UixFormStyles.WellFill(C), s.Normal.FillTo);
        Assert.Equal(C.Border, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(UixFormStyles.HoverBorder(C), s.Hover.BorderColor);
        Assert.Equal(s.Normal with { BorderColor = UixFormStyles.HoverBorder(C) }, s.Hover);
        Assert.Equal(s.Hover, s.Active);
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledOpacity }, s.Disabled);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Status_ToneWell_Uniform(bool error)
    {
        UixFeedbackTone tone = error ? UixFeedbackTone.Danger : UixFeedbackTone.Success;
        UixColor t = UixFeedbackStyles.ToneColor(C, tone);
        UixStateStyles s = UixToolDialogStyles.Status(Theme, error);
        Assert.Equal(UixFeedbackStyles.ToneIconColor(C, tone), s.Normal.TextColor);
        Assert.Equal(UixFeedbackStyles.Fade(t, 0.45f), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(UixColor.Lerp(C.Surface, t, 0.11f), s.Normal.FillFrom);
        Assert.Equal(UixColor.Lerp(C.Surface, t, 0.11f), s.Normal.FillTo);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void Status_OkAndError_Differ()
    {
        Assert.NotEqual(UixToolDialogStyles.Status(Theme, error: false), UixToolDialogStyles.Status(Theme, error: true));
        Assert.Equal(UixFeedbackStyles.ToneIconColor(C, UixFeedbackTone.Success), UixToolDialogStyles.Status(Theme, false).Normal.TextColor);
        Assert.Equal(UixFeedbackStyles.ToneIconColor(C, UixFeedbackTone.Danger), UixToolDialogStyles.Status(Theme, true).Normal.TextColor);
    }

    [Theory]
    [InlineData(UixConditionStatus.None, "panel")]
    [InlineData(UixConditionStatus.Ok, "status.ok")]
    [InlineData(UixConditionStatus.Error, "status.error")]
    public void StatusClass_PerStatus(UixConditionStatus status, string expected)
    {
        Assert.Equal(expected, UixToolDialogStyles.StatusClass(status));
    }

    [Fact]
    public void StatusClass_None_IsFeedbackPanelClass()
    {
        Assert.Equal(UixFeedbackStyles.PanelClass, UixToolDialogStyles.StatusClass(UixConditionStatus.None));
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixToolDialogStyles.Info(null!));
        Assert.Throws<ArgumentNullException>(() => UixToolDialogStyles.HotkeyWell(null!));
        Assert.Throws<ArgumentNullException>(() => UixToolDialogStyles.Status(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixToolDialogStyles.Status(null!, true));
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixToolDialogStyleRegistryTests : IDisposable
{
    public UixToolDialogStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        "hint.info" => UixToolDialogStyles.Info(theme),
        "hotkey.well" => UixToolDialogStyles.HotkeyWell(theme),
        "status.ok" => UixToolDialogStyles.Status(theme, error: false),
        "status.error" => UixToolDialogStyles.Status(theme, error: true),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static readonly string[] Names = { "hint.info", "hotkey.well", "status.ok", "status.error" };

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

    [Theory]
    [InlineData("HINT.INFO")]
    [InlineData("Hotkey.Well")]
    [InlineData("Status.OK")]
    [InlineData("STATUS.error")]
    public void CaseInsensitive(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out _));
    }

    [Fact]
    public void SurviveResetToBuiltIns()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        foreach (string name in Names)
        {
            UixStyleRegistry.Register(name, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        }
        Assert.NotEqual(Factory("status.ok", theme), UixStyleRegistry.Resolve("status.ok", theme));
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in Names)
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        }
    }
}
