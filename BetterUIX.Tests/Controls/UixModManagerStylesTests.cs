using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// Generic style classes added with the mod manager layout: the status bar strip (<see cref="UixStatusBarStyles"/>, class
/// <c>statusbar</c>) and the vertical nav list items (<see cref="UixNavigationStyles.ItemClass"/> / <see cref="UixNavigationStyles.ItemSelectedClass"/>).
/// </summary>
public class UixModManagerGenericStylesTests
{
    public static IEnumerable<object[]> Presets() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Fact]
    public void ClassNamesAndConstants()
    {
        Assert.Equal("statusbar", UixStatusBarStyles.StatusBarClass);
        Assert.Equal("nav.item", UixNavigationStyles.ItemClass);
        Assert.Equal("nav.item.selected", UixNavigationStyles.ItemSelectedClass);
        Assert.Equal(0.7f, UixStatusBarStyles.RuleAlpha);
        Assert.Equal(1f, UixStatusBarStyles.RuleWidth);
        Assert.Equal(2f, UixStatusBarStyles.PaddingTop);
        Assert.Equal(2f, UixStatusBarStyles.TextInset);
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void StatusBar_NoFill_BorderRuleAtRuleAlpha_MutedText_Uniform(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixStatusBarStyles.StatusBar(theme);
        UixWorldsStylesTests.AssertUniform(s);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(0f, s.Normal.FillTo.A);
        Assert.Equal(theme.Colors.Border.MultiplyAlpha(UixStatusBarStyles.RuleAlpha), s.Normal.BorderColor);
        Assert.Equal(UixStatusBarStyles.RuleWidth, s.Normal.BorderWidth);
        Assert.Equal(theme.Colors.TextMuted, s.Normal.TextColor);
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void NavItem_RestMutedTransparent_HoverFillsAndBrightens(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColorTokens c = theme.Colors;
        UixStateStyles s = UixNavigationStyles.Item(theme);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(c.TextMuted, s.Normal.TextColor);
        Assert.Equal(theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(UixNavigationStyles.HoverFill(c), s.Hover.FillFrom);
        Assert.Equal(c.Text, s.Hover.TextColor);
        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active); // ST-01: pressed wash, 1 px down
        Assert.Equal(UixFormStyles.DisabledMutedOpacity, s.Disabled.Opacity); // CO-04: muted text at .6
        Assert.Equal(0.6f, s.Disabled.Opacity);
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void NavItemSelected_RaisedSurface_TextColour_HoverKeepsIt(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColorTokens c = theme.Colors;
        UixStateStyles s = UixNavigationStyles.ItemSelected(theme);
        Assert.Equal(c.SurfaceRaised, s.Normal.FillFrom);
        Assert.Equal(c.Text, s.Normal.TextColor);
        Assert.Equal(theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(UixItemStates.Pressed(s.Normal), s.Active); // ST-01
        Assert.Equal(UixSelectionStyles.DisabledOpacity, s.Disabled.Opacity);
        Assert.NotEqual(UixNavigationStyles.Item(theme).Normal, s.Normal);
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixStatusBarStyles.StatusBar(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.Item(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.ItemSelected(null!));
    }
}

/// <summary>Registry side of <c>nav.item</c>, <c>nav.item.selected</c>, <c>statusbar</c> and <c>mods.note</c> (global registry state).</summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixModManagerStyleRegistryTests : IDisposable
{
    public UixModManagerStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static readonly string[] Names =
    {
        UixNavigationStyles.ItemClass, UixNavigationStyles.ItemSelectedClass, UixStatusBarStyles.StatusBarClass, UixModsScreenStyles.NoteClass,
    };

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        UixNavigationStyles.ItemClass => UixNavigationStyles.Item(theme),
        UixNavigationStyles.ItemSelectedClass => UixNavigationStyles.ItemSelected(theme),
        UixStatusBarStyles.StatusBarClass => UixStatusBarStyles.StatusBar(theme),
        UixModsScreenStyles.NoteClass => UixModsScreenStyles.Note(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    public static IEnumerable<object[]> ByPreset() => UixThemePresets.Ids.SelectMany(id => Names.Select(n => new object[] { n, id }));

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
        UixTheme theme = UixDefaultTheme.Dark;
        foreach (string name in Names)
        {
            UixStyleRegistry.Register(name, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        }
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in Names)
        {
            Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        }
    }

    [Fact]
    public void StyleDocument_OverridesStatusBar_OnTopOfItself()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles builtIn = UixStyleRegistry.Resolve(UixStatusBarStyles.StatusBarClass, theme);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "statusbar", "base": "statusbar", "states": { "normal": { "border-width": 2 } } }
            """));
        UixStateStyles s = UixStyleRegistry.Resolve(UixStatusBarStyles.StatusBarClass, theme);
        Assert.Equal(2f, s.Normal.BorderWidth);
        Assert.Equal(builtIn.Normal.TextColor, s.Normal.TextColor);
        Assert.Equal(builtIn.Normal.BorderColor, s.Normal.BorderColor);
    }

    [Fact]
    public void StyleDocument_OverridesNavItemSelected_TokenFillFollowsTheTheme()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "nav.item.selected", "states": { "normal": { "fill": "primary" } } }
            """));
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            Assert.Equal(theme.Colors.Primary, UixStyleRegistry.Resolve(UixNavigationStyles.ItemSelectedClass, theme).Normal.FillFrom);
        }
    }
}

/// <summary>
/// <see cref="UixChip.Exclusive"/> and <see cref="UixChip.SetText"/> without composing or rendering (fake client API; the GUI scale is
/// global, hence the global-state collection). Paths that play a sound are not reachable with the fake API and are not covered.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixChipExclusiveTests : IDisposable
{
    private const int Width = 80;
    private const int Height = 26;

    private readonly ICoreClientAPI capi = FakeClientApi.Create();
    private readonly float savedScale;

    public UixChipExclusiveTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    private UixChip NewChip(string text = "All  11", bool selectable = true, bool selected = false)
    {
        ElementBounds bounds = ElementBounds.Fixed(0, 0, Width, Height);
        var chip = new UixChip(capi, text, bounds, selectable: selectable, selected: selected);
        bounds.ParentBounds = ElementBounds.Empty;
        bounds.CalcWorldBounds();
        return chip;
    }

    private static MouseEvent Mouse(int x) => new(x, Height / 2, EnumMouseButton.Left, 0);

    [Fact]
    public void Exclusive_DefaultsOff()
    {
        Assert.False(NewChip().Exclusive);
    }

    [Fact]
    public void Exclusive_ClickOnTheSelectedChip_StaysSelected_RaisesNothing()
    {
        UixChip chip = NewChip(selected: true);
        chip.Exclusive = true;
        int toggles = 0;
        chip.OnToggled = _ => toggles++;
        chip.OnMouseDownOnElement(capi, Mouse(10));
        chip.OnMouseUp(capi, Mouse(10));
        Assert.True(chip.Selected);
        Assert.Equal(0, toggles);
        Assert.Equal(UixFeedbackStyles.ChipSelectedClass, chip.StyleClass);
    }

    [Fact]
    public void Selected_Setter_SwitchesTheStyleClass_WithoutRaisingOnToggled()
    {
        UixChip chip = NewChip();
        chip.Exclusive = true;
        int toggles = 0;
        chip.OnToggled = _ => toggles++;
        Assert.Equal(UixFeedbackStyles.ChipClass, chip.StyleClass);
        chip.Selected = true;
        Assert.True(chip.Selected);
        Assert.Equal(UixFeedbackStyles.ChipSelectedClass, chip.StyleClass);
        chip.Selected = false;
        Assert.False(chip.Selected);
        Assert.Equal(UixFeedbackStyles.ChipClass, chip.StyleClass);
        Assert.Equal(0, toggles);
    }

    [Fact]
    public void Selected_NonSelectableChip_StaysUnselected()
    {
        UixChip chip = NewChip(selectable: false, selected: true);
        Assert.False(chip.Selected);
        chip.Selected = true;
        Assert.False(chip.Selected);
        Assert.Equal(UixFeedbackStyles.ChipClass, chip.StyleClass);
    }

    [Fact]
    public void SetText_BeforeCompose_StoresText_NullBecomesEmpty()
    {
        UixChip chip = NewChip("Enabled  6");
        chip.SetText("Enabled  7");
        Assert.Equal("Enabled  7", chip.Text);
        chip.SetText("Enabled  7");
        Assert.Equal("Enabled  7", chip.Text);
        chip.SetText(null);
        Assert.Equal("", chip.Text);
    }

    [Fact]
    public void Constructor_NullText_IsEmpty()
    {
        Assert.Equal("", NewChip(null!).Text);
    }
}
