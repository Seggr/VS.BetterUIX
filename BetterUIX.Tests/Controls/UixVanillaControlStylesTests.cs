using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>The batch 7c style factories of the castable vanilla controls: <see cref="UixVanillaControlStyles"/>.</summary>
public class UixVanillaControlStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    [Fact]
    public void ClassConstants()
    {
        Assert.Equal("toggle", UixVanillaControlStyles.ToggleClass);
        Assert.Equal("toggle.on", UixVanillaControlStyles.ToggleOnClass);
        Assert.Equal("dropdown", UixVanillaControlStyles.DropDownClass);
        Assert.Equal("dropdown.menu", UixVanillaControlStyles.DropDownMenuClass);
        Assert.Equal("dropdown.option", UixVanillaControlStyles.DropDownOptionClass);
        Assert.Equal("slider.track", UixVanillaControlStyles.SliderTrackClass);
        Assert.Equal("slider.fill", UixVanillaControlStyles.SliderFillClass);
        Assert.Equal("slider.value", UixVanillaControlStyles.SliderValueClass);
        Assert.Equal("slider.alarm", UixVanillaControlStyles.SliderAlarmClass);
        Assert.Equal(3f, UixVanillaControlStyles.MenuElevation);
        Assert.Equal(2f, UixVanillaControlStyles.ValueElevation);
    }

    [Fact]
    public void Toggle_Off_PerState()
    {
        UixStateStyles s = UixVanillaControlStyles.Toggle(Theme, on: false);
        UixColor faded = C.SurfaceRaised.WithAlpha(C.SurfaceRaised.A * 0.6f);
        Assert.Equal(faded, s.Normal.FillFrom);
        Assert.Equal(faded, s.Normal.FillTo);
        Assert.Equal(C.Border, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);

        Assert.Equal(C.SurfaceRaised, s.Hover.FillFrom);
        Assert.Equal(C.SurfaceRaised, s.Hover.FillTo);
        Assert.Equal(UixFormStyles.HoverBorder(C), s.Hover.BorderColor);
        Assert.Equal(C.Text, s.Hover.TextColor);

        Assert.Equal(C.SurfaceRaised.Darken(0.15f), s.Active.FillFrom);
        Assert.Equal(C.SurfaceRaised.Darken(0.15f), s.Active.FillTo);
        Assert.Equal(UixFormStyles.HoverBorder(C), s.Active.BorderColor);

        Assert.Equal(0.5f, s.Disabled.Opacity);
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledOpacity }, s.Disabled);
    }

    [Fact]
    public void Toggle_On_PrimaryMixPerState()
    {
        UixStateStyles s = UixVanillaControlStyles.Toggle(Theme, on: true);
        Assert.Equal(UixColor.Lerp(C.Surface, C.Primary, 0.22f), s.Normal.FillFrom);
        Assert.Equal(UixColor.Lerp(C.Surface, C.Primary, 0.22f), s.Normal.FillTo);
        Assert.Equal(UixColor.Lerp(C.Surface, C.Primary, 0.30f), s.Hover.FillFrom);
        Assert.Equal(UixColor.Lerp(C.Surface, C.Primary, 0.36f), s.Active.FillFrom);
        Assert.All(new[] { s.Normal, s.Hover, s.Active, s.Disabled }, v =>
        {
            Assert.Equal(C.Primary, v.BorderColor);
            Assert.Equal(1f, v.BorderWidth);
            Assert.Equal(Theme.Radii.Md, v.Radius);
            Assert.Equal(C.Text, v.TextColor);
        });
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledOpacity }, s.Disabled);
    }

    [Fact]
    public void Toggle_OnAndOff_Differ()
    {
        Assert.NotEqual(UixVanillaControlStyles.Toggle(Theme, false), UixVanillaControlStyles.Toggle(Theme, true));
    }

    [Fact]
    public void DropDown_InputWell_HoverAndOpenBorders()
    {
        UixStateStyles s = UixVanillaControlStyles.DropDown(Theme);
        Assert.Equal(UixFormStyles.WellFill(C), s.Normal.FillFrom);
        Assert.Equal(UixFormStyles.WellFill(C), s.Normal.FillTo);
        Assert.Equal(C.Border, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(s.Normal with { BorderColor = UixFormStyles.HoverBorder(C) }, s.Hover);
        Assert.Equal(s.Normal with { BorderColor = C.Primary }, s.Active);
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledOpacity }, s.Disabled);
    }

    [Fact]
    public void DropDownMenu_RaisedSurface_Uniform()
    {
        UixStateStyles s = UixVanillaControlStyles.DropDownMenu(Theme);
        UixVisual expected = UixSelectionStyles.RaisedSurface(Theme, Theme.Radii.Md, 3f);
        Assert.Equal(expected, s.Normal);
        Assert.Equal(expected, s.Hover);
        Assert.Equal(expected, s.Active);
        Assert.Equal(expected, s.Disabled);
        Assert.Equal(UixStateStyles.Uniform(expected), s);
    }

    [Fact]
    public void DropDownOption_PerState()
    {
        UixStateStyles s = UixVanillaControlStyles.DropDownOption(Theme);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        Assert.Equal(UixColor.Transparent, s.Normal.FillTo);
        Assert.Equal(UixColor.Transparent, s.Normal.BorderColor);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(s.Normal.WithFill(UixSelectionStyles.ItemHighlight(C, false)), s.Hover);
        UixColor selected = C.Primary.WithAlpha(C.Primary.A * 0.16f);
        Assert.Equal(selected, s.Active.FillFrom);
        Assert.Equal(selected, s.Active.FillTo);
        Assert.Equal(C.Primary, s.Active.BorderColor);
        Assert.Equal(C.Text, s.Active.TextColor);
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledOpacity }, s.Disabled);
    }

    [Fact]
    public void SliderTrack_Gradient_FullRadius()
    {
        UixStateStyles s = UixVanillaControlStyles.SliderTrack(Theme);
        (UixColor from, UixColor to) = UixFormStyles.SliderTrack(C);
        Assert.Equal(from, s.Normal.FillFrom);
        Assert.Equal(to, s.Normal.FillTo);
        Assert.Equal(Theme.Radii.Full, s.Normal.Radius);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal with { Opacity = 0.5f }, s.Disabled);
    }

    [Fact]
    public void SliderFill_RangeGradient_FullRadius()
    {
        UixStateStyles s = UixVanillaControlStyles.SliderFill(Theme);
        (UixColor from, UixColor to) = UixFormStyles.SliderRange(C);
        Assert.Equal(from, s.Normal.FillFrom);
        Assert.Equal(to, s.Normal.FillTo);
        Assert.Equal(Theme.Radii.Full, s.Normal.Radius);
        Assert.Equal(C.OnPrimary, s.Normal.TextColor);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal with { Opacity = 0.5f }, s.Disabled);
    }

    [Fact]
    public void SliderValue_RaisedSurfaceSm()
    {
        UixStateStyles s = UixVanillaControlStyles.SliderValue(Theme);
        UixVisual expected = UixSelectionStyles.RaisedSurface(Theme, Theme.Radii.Sm, 2f);
        Assert.Equal(expected, s.Normal);
        Assert.Equal(expected, s.Hover);
        Assert.Equal(expected, s.Active);
        Assert.Equal(expected with { Opacity = UixFormStyles.DisabledOpacity }, s.Disabled);
    }

    [Fact]
    public void SliderAlarm_DangerWash()
    {
        UixStateStyles s = UixVanillaControlStyles.SliderAlarm(Theme);
        UixColor wash = C.Danger.WithAlpha(C.Danger.A * 0.45f);
        Assert.Equal(wash, s.Normal.FillFrom);
        Assert.Equal(wash, s.Normal.FillTo);
        Assert.Equal(C.Danger, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Full, s.Normal.Radius);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(0.55f, s.Disabled.Opacity);
        Assert.Equal(s.Normal with { Opacity = 0.55f }, s.Disabled);
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.Toggle(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.Toggle(null!, true));
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.DropDown(null!));
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.DropDownMenu(null!));
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.DropDownOption(null!));
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.SliderTrack(null!));
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.SliderFill(null!));
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.SliderValue(null!));
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.SliderAlarm(null!));
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixVanillaControlStyleRegistryTests : IDisposable
{
    public UixVanillaControlStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        "toggle" => UixVanillaControlStyles.Toggle(theme, on: false),
        "toggle.on" => UixVanillaControlStyles.Toggle(theme, on: true),
        "dropdown" => UixVanillaControlStyles.DropDown(theme),
        "dropdown.menu" => UixVanillaControlStyles.DropDownMenu(theme),
        "dropdown.option" => UixVanillaControlStyles.DropDownOption(theme),
        "slider.track" => UixVanillaControlStyles.SliderTrack(theme),
        "slider.fill" => UixVanillaControlStyles.SliderFill(theme),
        "slider.value" => UixVanillaControlStyles.SliderValue(theme),
        "slider.alarm" => UixVanillaControlStyles.SliderAlarm(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static readonly string[] Names =
    {
        "toggle", "toggle.on", "dropdown", "dropdown.menu", "dropdown.option", "slider.track", "slider.fill", "slider.value", "slider.alarm",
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

    [Theory]
    [InlineData("TOGGLE")]
    [InlineData("Toggle.On")]
    [InlineData("DropDown")]
    [InlineData("DROPDOWN.MENU")]
    [InlineData("DropDown.Option")]
    [InlineData("Slider.Track")]
    [InlineData("SLIDER.FILL")]
    [InlineData("slider.VALUE")]
    [InlineData("Slider.Alarm")]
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
        Assert.NotEqual(Factory("toggle.on", theme), UixStyleRegistry.Resolve("toggle.on", theme));
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in Names)
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        }
    }
}
