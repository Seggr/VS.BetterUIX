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
        Assert.Equal("dropdown.option.selected", UixVanillaControlStyles.DropDownOptionSelectedClass);
        Assert.Equal(0.16f, UixVanillaControlStyles.OptionSelectedTint);
        Assert.Equal(0.3f, UixVanillaControlStyles.OptionSelectedHoverTint);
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
    public void DropDownOptionSelected_PerState()
    {
        UixStateStyles option = UixVanillaControlStyles.DropDownOption(Theme);
        UixStateStyles s = UixVanillaControlStyles.DropDownOptionSelected(Theme, option);
        Assert.Equal(option.Active, s.Normal);
        UixColor hover = C.SurfaceRaised.Mix(UixColor.White, 0.15f).Mix(C.Primary, 0.3f);
        Assert.Equal(hover, s.Hover.FillFrom);
        Assert.Equal(hover, s.Hover.FillTo);
        Assert.Equal(C.Text, s.Hover.TextColor);
        Assert.Equal(C.Primary, s.Hover.BorderColor);
        Assert.Equal(0f, s.Hover.BorderWidth);
        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);
        Assert.Equal(option.Active with { Opacity = UixFormStyles.DisabledOpacity }, s.Disabled);
    }

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    /// <summary>The colour a fill shows on an opaque background.</summary>
    private static UixColor On(UixColor fill, UixColor background) => background.Mix(fill.WithAlpha(1f), fill.A);

    private static float MaxChannelDifference(UixColor a, UixColor b)
        => Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));

    /// <summary>A hover fill taken from the token of the list's own surface is invisible: every row fill is measured on the list, per theme.</summary>
    [Theory]
    [MemberData(nameof(PresetIds))]
    public void ListRowFills_AreVisibleAndReadable_OnTheList(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColor text = theme.Colors.Text;
        UixVisual list = UixVanillaControlStyles.DropDownMenu(theme).Normal;
        UixVisual popover = UixSelectionStyles.Popover(theme);
        UixStateStyles option = UixVanillaControlStyles.DropDownOption(theme);
        UixStateStyles selected = UixVanillaControlStyles.DropDownOptionSelected(theme, option);
        UixStateStyles menu = UixSelectionStyles.MenuItem(theme, danger: false);
        foreach (UixColor surface in new[] { list.FillFrom, list.FillTo, popover.FillFrom, popover.FillTo })
        {
            Assert.Equal(1f, surface.A);
            UixColor hover = On(option.Hover.FillFrom, surface);
            UixColor rest = On(selected.Normal.FillFrom, surface);
            UixColor both = On(selected.Hover.FillFrom, surface);

            Assert.True(UixColor.ContrastRatio(hover, surface) >= 1.4f, $"{presetId}: hover {hover} on {surface}");
            Assert.True(UixColor.ContrastRatio(On(menu.Hover.FillFrom, surface), surface) >= 1.4f, $"{presetId}: menu.item hover on {surface}");
            Assert.True(UixColor.ContrastRatio(both, rest) >= 1.4f, $"{presetId}: selected + hover {both} against selected {rest}");
            // Against the plain hover the hue separates them too, so both the ratio and one colour channel (24 of 255) must move.
            Assert.True(UixColor.ContrastRatio(both, hover) >= 1.15f, $"{presetId}: selected + hover {both} against hover {hover}");
            Assert.True(MaxChannelDifference(both, hover) >= 24f / 255f, $"{presetId}: selected + hover {both} against hover {hover}");

            foreach (UixColor fill in new[] { surface, hover, rest, both, On(menu.Hover.FillFrom, surface), On(menu.Active.FillFrom, surface) })
            {
                Assert.True(UixColor.ContrastRatio(text, fill) >= 4.5f, $"{presetId}: text on {fill}");
            }
        }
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
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.DropDownOptionSelected(null!, UixVanillaControlStyles.DropDownOption(Theme)));
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.DropDownOptionSelected(Theme, null!));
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
        "dropdown.option.selected" => UixVanillaControlStyles.DropDownOptionSelected(theme, UixVanillaControlStyles.DropDownOption(theme)),
        "slider.track" => UixVanillaControlStyles.SliderTrack(theme),
        "slider.fill" => UixVanillaControlStyles.SliderFill(theme),
        "slider.value" => UixVanillaControlStyles.SliderValue(theme),
        "slider.alarm" => UixVanillaControlStyles.SliderAlarm(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static readonly string[] Names =
    {
        "toggle", "toggle.on", "dropdown", "dropdown.menu", "dropdown.option", "dropdown.option.selected", "slider.track", "slider.fill", "slider.value", "slider.alarm",
    };

    private const string RedActiveOption = """
        { "name": "dropdown.option", "base": "dropdown.option", "states": { "active": { "fill": "#ff0000" } } }
        """;

    /// <summary>A style document written before <c>dropdown.option.selected</c> existed still restyles the resting selected row.</summary>
    [Fact]
    public void OptionDocument_StillRestylesTheSelectedRow()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixColor red = UixColor.FromHex("#ff0000");
        // Resolved before the document arrives: the derived class must not keep its cached look.
        Assert.NotEqual(red, UixStyleRegistry.Resolve("dropdown.option.selected", theme).Normal.FillFrom);

        UixStyleRegistry.Register(UixVisualJson.Parse(RedActiveOption));

        UixStateStyles selected = UixStyleRegistry.Resolve("dropdown.option.selected", theme);
        Assert.Equal(red, selected.Normal.FillFrom);
        Assert.Equal(red, selected.Normal.FillTo);
        Assert.Equal(UixStyleRegistry.Resolve("dropdown.option", theme).Active, selected.Normal);

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(Factory("dropdown.option.selected", theme), UixStyleRegistry.Resolve("dropdown.option.selected", theme));
    }

    [Fact]
    public void SelectedDocument_OnTopOfItself_KeepsFollowingTheOption()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "dropdown.option.selected", "base": "dropdown.option.selected", "states": { "hover": { "fill": "#00ff00" } } }
            """));
        Assert.Equal(UixColor.FromHex("#00ff00"), UixStyleRegistry.Resolve("dropdown.option.selected", theme).Hover.FillFrom);

        UixStyleRegistry.Register(UixVisualJson.Parse(RedActiveOption));

        UixStateStyles selected = UixStyleRegistry.Resolve("dropdown.option.selected", theme);
        Assert.Equal(UixColor.FromHex("#ff0000"), selected.Normal.FillFrom);
        Assert.Equal(UixColor.FromHex("#00ff00"), selected.Hover.FillFrom);
    }

    /// <summary>A document may base the option on the class derived from it; that must resolve instead of recursing.</summary>
    [Fact]
    public void OptionBasedOnSelected_DoesNotRecurse()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "dropdown.option", "base": "dropdown.option.selected", "states": {} }
            """));
        Assert.NotNull(UixStyleRegistry.Resolve("dropdown.option", theme));
        Assert.NotNull(UixStyleRegistry.Resolve("dropdown.option.selected", theme));
    }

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
