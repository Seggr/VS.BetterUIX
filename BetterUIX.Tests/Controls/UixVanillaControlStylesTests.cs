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
        Assert.Equal(option.Hover.WithFill(hover), s.Hover);
        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);
        Assert.Equal(option.Active with { Opacity = UixFormStyles.DisabledOpacity }, s.Disabled);
    }

    [Fact]
    public void DropDownOptionSelected_KeepsTheHoverBorderOfTheOption()
    {
        UixStateStyles option = UixVanillaControlStyles.DropDownOption(Theme);
        option = option with { Hover = option.Hover with { BorderColor = C.Danger, BorderWidth = 2f } };
        UixStateStyles s = UixVanillaControlStyles.DropDownOptionSelected(Theme, option);
        Assert.Equal(C.Danger, s.Hover.BorderColor);
        Assert.Equal(2f, s.Hover.BorderWidth);
        Assert.Equal(option.Active.BorderColor, s.Normal.BorderColor);
    }

    /// <summary>The mix is weighted by alpha (CSS color-mix); <paramref name="onTheList"/> is what a white hover fill shows on the list.</summary>
    [Theory]
    [InlineData(0f, "#393a66")]
    [InlineData(0.06f, "#42436f")]
    [InlineData(0.2f, "#575884")]
    public void DropDownOptionSelected_TintsATranslucentHover(float alpha, string onTheList)
    {
        UixStateStyles option = UixVanillaControlStyles.DropDownOption(Theme);
        UixColor from = UixColor.White.WithAlpha(alpha);
        UixColor to = C.Danger.WithAlpha(alpha);
        option = option with { Hover = option.Hover.WithGradient(from, to, 90f) };
        UixVisual hover = UixVanillaControlStyles.DropDownOptionSelected(Theme, option).Hover;
        Assert.Equal(90f, hover.GradientAngle);
        float a = alpha * 0.7f + 0.3f;
        foreach ((UixColor fill, UixColor mixed) in new[] { (from, hover.FillFrom), (to, hover.FillTo) })
        {
            Assert.Equal(a, mixed.A, 4);
            Assert.Equal((fill.R * alpha * 0.7f + C.Primary.R * 0.3f) / a, mixed.R, 4);
            Assert.Equal((fill.G * alpha * 0.7f + C.Primary.G * 0.3f) / a, mixed.G, 4);
            Assert.Equal((fill.B * alpha * 0.7f + C.Primary.B * 0.3f) / a, mixed.B, 4);
        }
        Assert.Equal("#27272a", C.SurfaceRaised.ToHex());
        Assert.Equal(onTheList, On(hover.FillFrom, C.SurfaceRaised).ToHex());
    }

    [Theory]
    [InlineData(false, false, false, "option.normal")]
    [InlineData(false, false, true, "option.hover")]
    [InlineData(false, true, false, "option.normal")]
    [InlineData(false, true, true, "option.hover")]
    [InlineData(true, false, false, "selected.normal")]
    [InlineData(true, false, true, "selected.hover")]
    [InlineData(true, true, false, "option.normal")]
    [InlineData(true, true, true, "option.hover")]
    public void ListRow_PicksTheLook(bool selected, bool multiSelect, bool hovered, string expected)
    {
        static UixVisual Look(float radius) => new() { Radius = radius };
        var option = new UixStateStyles(Look(1f), Look(2f), Look(3f), Look(4f));
        var selectedOption = new UixStateStyles(Look(5f), Look(6f), Look(7f), Look(8f));
        UixVisual look = expected switch
        {
            "option.normal" => option.Normal,
            "option.hover" => option.Hover,
            "selected.normal" => selectedOption.Normal,
            _ => selectedOption.Hover,
        };
        Assert.Equal(look, UixVanillaControlStyles.ListRow(option, selectedOption, selected, multiSelect, hovered));
    }

    [Fact]
    public void ListRow_NullStyles_Throw()
    {
        UixStateStyles option = UixVanillaControlStyles.DropDownOption(Theme);
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.ListRow(null!, option, false, false, false));
        Assert.Throws<ArgumentNullException>(() => UixVanillaControlStyles.ListRow(option, null!, false, false, false));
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

    private static readonly UixColor Red = UixColor.FromHex("#ff0000");
    private static readonly UixColor Green = UixColor.FromHex("#00ff00");
    private static readonly UixColor Blue = UixColor.FromHex("#0000ff");

    private const string OptionDocument = """
        { "name": "dropdown.option", "base": "dropdown.option", "states": { "hover": { "fill": "#00ff00" }, "active": { "fill": "#ff0000" } } }
        """;

    private const string SelectedDocument = """
        { "name": "dropdown.option.selected", "base": "dropdown.option.selected", "states": { "hover": { "fill": "#0000ff" } } }
        """;

    private static void Load(string json) => UixStyleRegistry.Register(UixVisualJson.Parse(json));

    private static UixStateStyles Option() => UixStyleRegistry.Resolve("dropdown.option", UixDefaultTheme.Dark);

    private static UixStateStyles Selected() => UixStyleRegistry.Resolve("dropdown.option.selected", UixDefaultTheme.Dark);

    /// <summary>A style document written before <c>dropdown.option.selected</c> existed still restyles the selected row.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OptionDocument_RestylesTheSelectedRow(bool resolvedBefore)
    {
        UixTheme theme = UixDefaultTheme.Dark;
        if (resolvedBefore)
        {
            Assert.Equal(Factory("dropdown.option.selected", theme), Selected());
        }

        Load(OptionDocument);

        UixStateStyles selected = Selected();
        Assert.Equal(Red, selected.Normal.FillFrom);
        Assert.Equal(Red, selected.Normal.FillTo);
        UixColor hover = UixColor.Lerp(Green, theme.Colors.Primary, 0.3f);
        Assert.Equal(hover, selected.Hover.FillFrom);
        Assert.Equal(hover, selected.Hover.FillTo);
        Assert.Equal(UixVanillaControlStyles.DropDownOptionSelected(theme, Option()), selected);

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(Factory("dropdown.option", theme), Option());
        Assert.Equal(Factory("dropdown.option.selected", theme), Selected());
    }

    /// <summary>The second document replaces the first one's option look, and the selected row follows again.</summary>
    [Fact]
    public void OptionRegisteredTwice_SelectedRowFollowsTheLastOne()
    {
        Load(OptionDocument);
        Assert.Equal(Red, Selected().Normal.FillFrom);
        Load("""{ "name": "DropDown.Option", "base": "dropdown.option", "states": { "active": { "fill": "#0000ff" } } }""");
        Assert.Equal(Blue, Selected().Normal.FillFrom);
        Assert.Equal(UixVanillaControlStyles.DropDownOptionSelected(UixDefaultTheme.Dark, Option()), Selected());
    }

    /// <summary>The order in which <c>dropdown.option.json</c> and <c>dropdown.option.selected.json</c> load.</summary>
    [Fact]
    public void SelectedDocument_AfterTheOptionDocument_KeepsTheOptionLook_AndWins()
    {
        Load(OptionDocument);
        Load(SelectedDocument);
        Assert.Equal(Red, Selected().Normal.FillFrom);
        Assert.Equal(Blue, Selected().Hover.FillFrom);
        Assert.Equal(Green, Option().Hover.FillFrom);
    }

    /// <summary>The other order: the base is captured when a document loads, so the option document comes too late for the selected row.</summary>
    [Fact]
    public void SelectedDocument_BeforeTheOptionDocument_Wins_AndDoesNotFollowIt()
    {
        UixStateStyles defaults = Factory("dropdown.option.selected", UixDefaultTheme.Dark);
        Load(SelectedDocument);
        Load(OptionDocument);
        Assert.Equal(defaults.Normal, Selected().Normal);
        Assert.Equal(Blue, Selected().Hover.FillFrom);
        Assert.Equal(Red, Option().Active.FillFrom);

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(defaults, Selected());
        Load(OptionDocument);
        Assert.Equal(Red, Selected().Normal.FillFrom);
    }

    /// <summary>A document may base the option on the class derived from it; whichever class is resolved first, the result is the same.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OptionBasedOnSelected_IsDefined_InBothResolveOrders(bool optionFirst)
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles builtIn = Factory("dropdown.option.selected", theme);
        Load("""{ "name": "dropdown.option", "base": "dropdown.option.selected", "states": { "active": { "fill": "#ff0000" } } }""");

        UixStateStyles first = optionFirst ? Option() : Selected();
        UixStateStyles second = optionFirst ? Selected() : Option();
        (UixStateStyles option, UixStateStyles selected) = optionFirst ? (first, second) : (second, first);

        Assert.Equal(builtIn.Normal, option.Normal);
        Assert.Equal(builtIn.Hover, option.Hover);
        Assert.Equal(builtIn.Active.WithFill(Red), option.Active);
        Assert.Equal(builtIn.Active.WithFill(Red), selected.Normal);
        Assert.Equal(UixColor.Lerp(builtIn.Hover.FillFrom, theme.Colors.Primary, 0.3f), selected.Hover.FillFrom);
        Assert.Equal(UixVanillaControlStyles.DropDownOptionSelected(theme, option), selected);
    }

    /// <summary>Retained (modder API) registrations go through the same path, now and after a reset.</summary>
    [Fact]
    public void RetainedOption_SelectedRowFollows_AlsoAfterReset()
    {
        const string owner = "uixoptiontest";
        UixTheme theme = UixDefaultTheme.Dark;
        try
        {
            UixStyleRegistry.RegisterRetained(owner, "dropdown.option",
                t => UixVanillaControlStyles.DropDownOption(t) with { Active = new UixVisual().WithFill(Red) });
            Assert.Equal(Red, Selected().Normal.FillFrom);
            UixStyleRegistry.ResetToBuiltIns();
            Assert.Equal(Red, Selected().Normal.FillFrom);
        }
        finally
        {
            UixStyleRegistry.RemoveRetained(owner);
        }
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(Factory("dropdown.option.selected", theme), Selected());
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
