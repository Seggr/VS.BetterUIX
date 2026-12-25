using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// Per-item interaction states (audit ST-01, <see cref="UixItemStates"/>): the hover / press blend, the press target and the pressed
/// recipe (STYLE-GUIDE 10.1: darken 20 %, alpha kept, <c>OffsetY</c> +1, elevation 0). Pure.
/// </summary>
public class UixItemStatesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    private static UixStateStyles Sample()
    {
        UixVisual normal = new UixVisual { TextColor = UixColor.FromHex("#a1a1aa"), Radius = 4f }
            .WithFill(UixColor.FromHex("#3f3f46").WithAlpha(0f));
        UixVisual hover = normal.WithFill(UixColor.FromHex("#3f3f46").WithAlpha(0.7f)) with { TextColor = UixColor.FromHex("#fafafa") };
        return new UixStateStyles(normal, hover, UixItemStates.Pressed(hover), normal with { Opacity = 0.5f });
    }

    internal static void AssertNear(UixVisual expected, UixVisual actual, float eps = 1e-5f)
    {
        static void C(UixColor e, UixColor a, float eps, string f)
        {
            Assert.True(Math.Abs(e.R - a.R) <= eps && Math.Abs(e.G - a.G) <= eps && Math.Abs(e.B - a.B) <= eps
                && Math.Abs(e.A - a.A) <= eps, $"{f}: expected {e} ({e.A}) but got {a} ({a.A})");
        }
        static void F(float e, float a, float eps, string f) => Assert.True(Math.Abs(e - a) <= eps, $"{f}: expected {e} but got {a}");
        C(expected.FillFrom, actual.FillFrom, eps, nameof(UixVisual.FillFrom));
        C(expected.FillTo, actual.FillTo, eps, nameof(UixVisual.FillTo));
        C(expected.BorderColor, actual.BorderColor, eps, nameof(UixVisual.BorderColor));
        C(expected.TextColor, actual.TextColor, eps, nameof(UixVisual.TextColor));
        F(expected.GradientAngle, actual.GradientAngle, eps, nameof(UixVisual.GradientAngle));
        F(expected.BorderWidth, actual.BorderWidth, eps, nameof(UixVisual.BorderWidth));
        F(expected.Radius, actual.Radius, eps, nameof(UixVisual.Radius));
        F(expected.Elevation, actual.Elevation, eps, nameof(UixVisual.Elevation));
        F(expected.OffsetY, actual.OffsetY, eps, nameof(UixVisual.OffsetY));
        F(expected.Opacity, actual.Opacity, eps, nameof(UixVisual.Opacity));
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(0.2f, UixItemStates.PressDarken);
        Assert.Equal(1f, UixItemStates.PressOffsetY);
    }

    [Fact]
    public void Blend_RestIsNormal()
    {
        UixStateStyles s = Sample();
        Assert.Equal(s.Normal, UixItemStates.Blend(s, 0f, 0f));
    }

    [Fact]
    public void Blend_FullHoverIsHover()
    {
        UixStateStyles s = Sample();
        AssertNear(s.Hover, UixItemStates.Blend(s, 1f, 0f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.3f)]
    [InlineData(1f)]
    public void Blend_FullPressIsActive_WhateverTheHover(float hover)
    {
        UixStateStyles s = Sample();
        AssertNear(s.Active, UixItemStates.Blend(s, hover, 1f));
    }

    [Fact]
    public void Blend_ClampsOutOfRangeInputs()
    {
        UixStateStyles s = Sample();
        Assert.Equal(UixItemStates.Blend(s, 0f, 0f), UixItemStates.Blend(s, -2f, -5f));
        AssertNear(UixItemStates.Blend(s, 1f, 1f), UixItemStates.Blend(s, 3f, 9f));
    }

    [Fact]
    public void Blend_HalfHover_IsMidway()
    {
        UixStateStyles s = Sample();
        AssertNear(UixVisual.Lerp(s.Normal, s.Hover, 0.5f), UixItemStates.Blend(s, 0.5f, 0f));
    }

    [Fact]
    public void Blend_NullStyles_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixItemStates.Blend(null!, 0f, 0f));
    }

    [Theory]
    [InlineData(1, 1, 1, 1f)]
    [InlineData(1, 1, 2, 0f)]  // pointer left the pressed item
    [InlineData(1, 2, 1, 0f)]  // another item is pressed
    [InlineData(-1, -1, -1, 0f)] // no item
    [InlineData(0, 0, 0, 1f)]
    [InlineData(0, -1, 0, 0f)]
    public void PressTarget(int index, int pressed, int hovered, float expected)
    {
        Assert.Equal(expected, UixItemStates.PressTarget(index, pressed, hovered));
    }

    [Fact]
    public void PressedWash_Darkens20_KeepsAlpha()
    {
        UixColor wash = new UixColor(0.5f, 0.6f, 0.7f, 0.42f);
        UixColor pressed = UixItemStates.PressedWash(wash);
        Assert.Equal(wash.Darken(0.2f), pressed);
        Assert.Equal(0.42f, pressed.A);
        Assert.Equal(0.4f, pressed.R, 5);
        Assert.Equal(0.48f, pressed.G, 5);
        Assert.Equal(0.56f, pressed.B, 5);
    }

    [Fact]
    public void Pressed_DarkensFill_KeepsAlpha_OffsetDown_ElevationZero()
    {
        UixVisual hover = new UixVisual
        {
            TextColor = Theme.Colors.Text,
            BorderColor = Theme.Colors.Border,
            BorderWidth = 1f,
            Radius = 6f,
            Elevation = 2f,
            Opacity = 0.9f,
        }.WithGradient(Theme.Colors.SurfaceRaised.WithAlpha(0.7f), Theme.Colors.Surface.WithAlpha(0.5f), 90f);

        UixVisual p = UixItemStates.Pressed(hover);

        Assert.Equal(hover.FillFrom.Darken(0.2f), p.FillFrom);
        Assert.Equal(hover.FillTo.Darken(0.2f), p.FillTo);
        Assert.Equal(0.7f, p.FillFrom.A, 5);
        Assert.Equal(0.5f, p.FillTo.A, 5);
        Assert.Equal(90f, p.GradientAngle);
        Assert.Equal(1f, p.OffsetY);
        Assert.Equal(0f, p.Elevation);
        // Everything else is the hover look.
        Assert.Equal(hover with { FillFrom = p.FillFrom, FillTo = p.FillTo, OffsetY = 1f, Elevation = 0f }, p);
    }
}

/// <summary>
/// The ST-01 item style classes (<c>tabs.item</c>, <c>tabs.segment</c>, <c>accordion.header</c>, <c>list.row</c>, <c>table.row</c>):
/// registered, and on every preset: no wash at rest, the hover wash, Active = <see cref="UixItemStates.Pressed"/> of the hover, the
/// STYLE-GUIDE 4.4 disabled opacity. Registry state is global, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixItemStateClassTests : IDisposable
{
    public UixItemStateClassTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    private static UixTheme Preset(string id) => UixThemePresets.Get(id).Theme;

    [Fact]
    public void ClassNameConstants()
    {
        Assert.Equal("tabs.item", UixNavigationStyles.TabItemClass);
        Assert.Equal("tabs.segment", UixNavigationStyles.SegmentClass);
        Assert.Equal("accordion.header", UixNavigationStyles.AccordionHeaderClass);
        Assert.Equal("list.row", UixDataStyles.ListRowClass);
        Assert.Equal("table.row", UixDataStyles.TableRowClass);
    }

    [Theory]
    [InlineData("tabs.item")]
    [InlineData("tabs.segment")]
    [InlineData("accordion.header")]
    [InlineData("list.row")]
    [InlineData("table.row")]
    public void Registered(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out _), $"'{name}' is not a registered style class.");
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Registry_ResolvesToFactory(string id)
    {
        UixTheme t = Preset(id);
        Assert.Equal(UixNavigationStyles.TabItem(t), UixStyleRegistry.Resolve("tabs.item", t));
        Assert.Equal(UixNavigationStyles.Segment(t), UixStyleRegistry.Resolve("tabs.segment", t));
        Assert.Equal(UixNavigationStyles.AccordionHeader(t), UixStyleRegistry.Resolve("accordion.header", t));
        Assert.Equal(UixDataStyles.ListRow(t), UixStyleRegistry.Resolve("list.row", t));
        Assert.Equal(UixDataStyles.TableRow(t), UixStyleRegistry.Resolve("table.row", t));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void TabItem(string id)
    {
        UixTheme t = Preset(id);
        UixColorTokens c = t.Colors;
        UixStateStyles s = UixStyleRegistry.Resolve("tabs.item", t);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(0f, s.Normal.FillTo.A);
        Assert.Equal(c.TextMuted, s.Normal.TextColor);
        Assert.Equal(UixNavigationStyles.HoverFill(c), s.Hover.FillFrom);
        Assert.Equal(UixNavigationStyles.HoverFill(c), s.Hover.FillTo);
        Assert.Equal(c.Text, s.Hover.TextColor);
        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledMutedOpacity }, s.Disabled);
        Assert.Equal(0.6f, s.Disabled.Opacity);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Segment_TextOnlyHover_PressedAddsWash(string id)
    {
        UixTheme t = Preset(id);
        UixColorTokens c = t.Colors;
        UixStateStyles s = UixStyleRegistry.Resolve("tabs.segment", t);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(c.TextMuted, s.Normal.TextColor);
        Assert.Equal(s.Normal with { TextColor = c.Text }, s.Hover); // text only: the fill stays clear
        Assert.Equal(0f, s.Hover.FillFrom.A);
        Assert.Equal(UixItemStates.Pressed(s.Hover.WithFill(UixNavigationStyles.HoverFill(c))), s.Active);
        Assert.Equal(1f, s.Active.OffsetY);
        Assert.True(s.Active.FillFrom.A > 0f);
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledMutedOpacity }, s.Disabled);
        Assert.Equal(0.6f, s.Disabled.Opacity);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void AccordionHeader(string id)
    {
        UixTheme t = Preset(id);
        UixColorTokens c = t.Colors;
        UixStateStyles s = UixStyleRegistry.Resolve("accordion.header", t);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(UixNavigationStyles.HoverFill(c), s.Hover.FillFrom);
        Assert.Equal(s.Normal.TextColor, s.Hover.TextColor); // fill and offset only (CL-04)
        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);
        Assert.Equal(s.Normal with { Opacity = 0.5f }, s.Disabled);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void ListRow(string id)
    {
        UixTheme t = Preset(id);
        UixColorTokens c = t.Colors;
        UixStateStyles s = UixStyleRegistry.Resolve("list.row", t);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(UixDataStyles.ItemHover(c), s.Hover.FillFrom);
        Assert.Equal(UixDataStyles.ItemHover(c), s.Hover.FillTo);
        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);
        Assert.Equal(s.Normal with { Opacity = UixSelectionStyles.DisabledOpacity }, s.Disabled);
        Assert.Equal(0.5f, s.Disabled.Opacity);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void TableRow(string id)
    {
        UixTheme t = Preset(id);
        UixColorTokens c = t.Colors;
        UixStateStyles s = UixStyleRegistry.Resolve("table.row", t);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(UixDataStyles.RowHover(c), s.Hover.FillFrom);
        Assert.Equal(UixDataStyles.RowHover(c), s.Hover.FillTo);
        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);
        Assert.Equal(s.Normal with { Opacity = UixSelectionStyles.DisabledOpacity }, s.Disabled);
        Assert.Equal(0.5f, s.Disabled.Opacity);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void EveryItemClass_ActiveIsPressedDown_Flat(string id)
    {
        UixTheme t = Preset(id);
        foreach (string name in new[] { "tabs.item", "tabs.segment", "accordion.header", "list.row", "table.row" })
        {
            UixStateStyles s = UixStyleRegistry.Resolve(name, t);
            Assert.Equal(UixItemStates.PressOffsetY, s.Active.OffsetY);
            Assert.Equal(0f, s.Active.Elevation);
            Assert.Equal(0f, s.Normal.OffsetY);
            Assert.Equal(0f, s.Hover.OffsetY);
            Assert.NotEqual(s.Hover, s.Active);
        }
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.TabItem(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.Segment(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.AccordionHeader(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.ListRow(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.TableRow(null!));
    }
}

/// <summary>
/// The ST-01 follow-up item classes <c>menu.item</c>, <c>menu.item.danger</c> (<see cref="UixSelectionStyles.MenuItem"/>, popup / menu
/// rows) and <c>picker.cell</c> (<see cref="UixDataStyles.PickerCell"/>, icon picker / choice grid cells) with the pure
/// <see cref="UixDataStyles.PickerCellFill"/> / <see cref="UixDataStyles.PickerCellText"/> blends: registered, resolve to their factory on
/// every preset, Active = <see cref="UixItemStates.Pressed"/> of the hover, defaults equal the former helper looks. Registry state is
/// global, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixMenuAndPickerItemClassTests : IDisposable
{
    public UixMenuAndPickerItemClassTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    private static UixTheme Preset(string id) => UixThemePresets.Get(id).Theme;

    private static readonly string[] Classes = { "menu.item", "menu.item.danger", "picker.cell" };

    private static void NearColor(UixColor expected, UixColor actual, float eps = 1e-5f)
    {
        Assert.True(Math.Abs(expected.R - actual.R) <= eps && Math.Abs(expected.G - actual.G) <= eps
            && Math.Abs(expected.B - actual.B) <= eps && Math.Abs(expected.A - actual.A) <= eps,
            $"expected {expected} ({expected.A}), got {actual} ({actual.A})");
    }

    [Fact]
    public void ClassNameConstants()
    {
        Assert.Equal("menu.item", UixSelectionStyles.MenuItemClass);
        Assert.Equal("menu.item.danger", UixSelectionStyles.MenuItemDangerClass);
        Assert.Equal("picker.cell", UixDataStyles.PickerCellClass);
    }

    [Theory]
    [InlineData("menu.item")]
    [InlineData("menu.item.danger")]
    [InlineData("picker.cell")]
    public void Registered(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out _), $"'{name}' is not a registered style class.");
    }

    [Fact]
    public void EveryClass_SurvivesResetToBuiltIns()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        foreach (string name in Classes)
        {
            UixStyleRegistry.Register(name, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
            Assert.Equal(0.1f, UixStyleRegistry.Resolve(name, theme).Normal.Opacity);
        }
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in Classes)
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.NotEqual(0.1f, UixStyleRegistry.Resolve(name, theme).Normal.Opacity);
        }
        Assert.Equal(UixSelectionStyles.MenuItem(theme, false), UixStyleRegistry.Resolve("menu.item", theme));
        Assert.Equal(UixSelectionStyles.MenuItem(theme, true), UixStyleRegistry.Resolve("menu.item.danger", theme));
        Assert.Equal(UixDataStyles.PickerCell(theme), UixStyleRegistry.Resolve("picker.cell", theme));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Registry_ResolvesToFactory(string id)
    {
        UixTheme t = Preset(id);
        Assert.Equal(UixSelectionStyles.MenuItem(t, danger: false), UixStyleRegistry.Resolve("menu.item", t));
        Assert.Equal(UixSelectionStyles.MenuItem(t, danger: true), UixStyleRegistry.Resolve("menu.item.danger", t));
        Assert.Equal(UixDataStyles.PickerCell(t), UixStyleRegistry.Resolve("picker.cell", t));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void MenuItem_FormerHighlightLook(string id)
    {
        UixTheme t = Preset(id);
        UixColorTokens c = t.Colors;
        foreach (bool danger in new[] { false, true })
        {
            UixStateStyles s = UixSelectionStyles.MenuItem(t, danger);
            UixColor wash = UixSelectionStyles.ItemHighlight(c, danger);
            // Normal: the highlight wash at alpha 0, radius sm, ItemText label.
            Assert.Equal(wash.WithAlpha(0f), s.Normal.FillFrom);
            Assert.Equal(wash.WithAlpha(0f), s.Normal.FillTo);
            Assert.Equal(t.Radii.Sm, s.Normal.Radius);
            Assert.Equal(UixSelectionStyles.ItemText(c, danger), s.Normal.TextColor);
            Assert.Equal(0f, s.Normal.OffsetY);
            Assert.Equal(1f, s.Normal.Opacity);
            // Hover: ItemHighlight (danger = danger at A x .18), otherwise the Normal look.
            Assert.Equal(s.Normal.WithFill(wash), s.Hover);
            if (danger)
            {
                Assert.Equal(c.Danger.WithAlpha(c.Danger.A * 0.18f), s.Hover.FillFrom);
                Assert.Equal(c.Danger.Mix(UixColor.White, 0.15f), s.Hover.TextColor);
            }
            else
            {
                Assert.Equal(c.SurfaceRaised.Mix(UixColor.White, 0.15f), s.Hover.FillFrom);
                Assert.Equal(c.Text, s.Hover.TextColor);
            }
            // Active: the pressed recipe of the hover.
            Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);
            Assert.Equal(UixItemStates.PressedWash(wash), s.Active.FillFrom);
            Assert.Equal(1f, s.Active.OffsetY);
            Assert.Equal(0f, s.Active.Elevation);
            // Disabled: Normal at .5.
            Assert.Equal(s.Normal with { Opacity = UixSelectionStyles.DisabledOpacity }, s.Disabled);
            Assert.Equal(0.5f, s.Disabled.Opacity);
        }
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void MenuItem_HoverBlend_IsTheFormerFadedHighlight(string id)
    {
        UixTheme t = Preset(id);
        UixColorTokens c = t.Colors;
        foreach (bool danger in new[] { false, true })
        {
            UixStateStyles s = UixSelectionStyles.MenuItem(t, danger);
            foreach (float hl in new[] { 0f, 0.5f, 1f })
            {
                NearColor(UixSelectionStyles.ItemHighlight(c, danger).MultiplyAlpha(hl), UixItemStates.Blend(s, hl, 0f).FillFrom);
            }
        }
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void PickerCell_FormerIconItemLook(string id)
    {
        UixTheme t = Preset(id);
        UixColorTokens c = t.Colors;
        UixStateStyles s = UixStyleRegistry.Resolve("picker.cell", t);
        Assert.Equal(c.SurfaceRaised.WithAlpha(0f), s.Normal.FillFrom);
        Assert.Equal(c.SurfaceRaised.WithAlpha(0f), s.Normal.FillTo);
        Assert.Equal(c.TextMuted, s.Normal.TextColor);
        Assert.Equal(t.Radii.Md, s.Normal.Radius);
        Assert.Equal(0f, s.Normal.OffsetY);
        Assert.Equal(c.SurfaceRaised, s.Hover.FillFrom);
        Assert.Equal(c.SurfaceRaised, s.Hover.FillTo);
        Assert.Equal(c.Text, s.Hover.TextColor);
        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);
        Assert.Equal(c.SurfaceRaised.Darken(0.2f), s.Active.FillFrom);
        Assert.Equal(1f, s.Active.OffsetY);
        Assert.Equal(0f, s.Active.Elevation);
        Assert.Equal(s.Normal with { Opacity = UixSelectionStyles.DisabledOpacity }, s.Disabled);
        Assert.Equal(0.5f, s.Disabled.Opacity);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void PickerCellFill_Unpressed_EqualsIconItemFill_PressedIsActiveWash(string id)
    {
        UixTheme t = Preset(id);
        UixColorTokens c = t.Colors;
        UixStateStyles cell = UixDataStyles.PickerCell(t);
        foreach (float h in new[] { 0f, 0.3f, 1f })
        {
            foreach (float sel in new[] { 0f, 0.4f, 1f })
            {
                NearColor(UixDataStyles.IconItemFill(c, h, sel), UixDataStyles.PickerCellFill(cell, c, h, sel, 0f));
                NearColor(cell.Active.FillFrom, UixDataStyles.PickerCellFill(cell, c, h, sel, 1f));
            }
        }
        // Out-of-range selection / press clamp.
        NearColor(cell.Active.FillFrom, UixDataStyles.PickerCellFill(cell, c, 0f, 0f, 5f));
        NearColor(UixDataStyles.PickerCellFill(cell, c, 0.3f, 0f, 0f), UixDataStyles.PickerCellFill(cell, c, 0.3f, -2f, -1f));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void PickerCellText_Unpressed_EqualsIconItemColor_PressedIsText(string id)
    {
        UixTheme t = Preset(id);
        UixColorTokens c = t.Colors;
        UixStateStyles cell = UixDataStyles.PickerCell(t);
        foreach (float h in new[] { 0f, 0.3f, 1f })
        {
            foreach (float sel in new[] { 0f, 0.6f, 1f })
            {
                NearColor(UixDataStyles.IconItemColor(c, Math.Max(h, sel)), UixDataStyles.PickerCellText(cell, h, sel, 0f));
                NearColor(c.Text, UixDataStyles.PickerCellText(cell, h, sel, 1f));
            }
        }
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void EveryClass_ActiveIsPressedDown_Flat_DistinctFromHover(string id)
    {
        UixTheme t = Preset(id);
        foreach (string name in Classes)
        {
            UixStateStyles s = UixStyleRegistry.Resolve(name, t);
            Assert.Equal(UixItemStates.PressOffsetY, s.Active.OffsetY);
            Assert.Equal(0f, s.Active.Elevation);
            Assert.Equal(0f, s.Normal.OffsetY);
            Assert.Equal(0f, s.Hover.OffsetY);
            Assert.NotEqual(s.Hover, s.Active);
        }
    }

    [Fact]
    public void StyleDocument_OverridesPickerCellHoverWash()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "picker.cell", "base": "picker.cell", "states": { "hover": { "fill": "#00ff00" } } }
            """));
        UixStateStyles cell = UixStyleRegistry.Resolve("picker.cell", theme);
        Assert.Equal(UixColor.FromHex("#00ff00"), cell.Hover.FillFrom);
        NearColor(UixColor.FromHex("#00ff00"), UixDataStyles.PickerCellFill(cell, theme.Colors, 1f, 0f, 0f));
    }

    [Fact]
    public void NullArguments_Throw()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles cell = UixDataStyles.PickerCell(theme);
        Assert.Throws<ArgumentNullException>(() => UixSelectionStyles.MenuItem(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixSelectionStyles.MenuItem(null!, true));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.PickerCell(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.PickerCellFill(null!, theme.Colors, 0f, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.PickerCellFill(cell, null!, 0f, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.PickerCellText(null!, 0f, 0f, 0f));
    }
}
