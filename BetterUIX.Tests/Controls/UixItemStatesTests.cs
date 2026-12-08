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
