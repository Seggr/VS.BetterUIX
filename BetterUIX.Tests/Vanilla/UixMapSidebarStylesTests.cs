using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>The rows of the world map's layer sidebar: <see cref="UixMapSidebarStyles"/>.</summary>
public class UixMapSidebarStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    [Fact]
    public void ClassNames()
    {
        Assert.Equal("map.sidebar.row", UixMapSidebarStyles.RowClass);
        Assert.Equal(new[] { "map.sidebar.row" }, UixMapSidebarStyles.AllClasses);
    }

    [Fact]
    public void Row_PerState()
    {
        UixStateStyles s = UixMapSidebarStyles.Row(Theme);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(0f, s.Normal.FillTo.A);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(0f, s.Normal.Elevation);

        Assert.Equal(UixColor.White.WithAlpha(0.15f), s.Hover.FillFrom);
        Assert.Equal(UixColor.White.WithAlpha(0.15f), s.Hover.FillTo);
        Assert.Equal(C.Text, s.Hover.TextColor);
        Assert.Equal(Theme.Radii.Sm, s.Hover.Radius);

        Assert.Equal(s.Hover, s.Active);
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledMutedOpacity }, s.Disabled);
        Assert.Throws<ArgumentNullException>(() => UixMapSidebarStyles.Row(null!));
    }

    /// <summary>On an opaque raised panel the wash is the hover of the popup rows (<see cref="UixSelectionStyles.ItemHighlight"/>).</summary>
    [Fact]
    public void Wash_OnAnOpaquePanel_IsThePopupRowHover()
    {
        AssertClose(UixSelectionStyles.ItemHighlight(C, danger: false), On(UixMapSidebarStyles.Row(Theme).Hover.FillFrom, C.SurfaceRaised));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Blend_AtRest_Hovered_AndHalfWay(bool on)
    {
        UixStateStyles row = UixMapSidebarStyles.Row(Theme);
        UixColor restText = on ? C.Text : C.TextMuted;

        UixVisual rest = UixMapSidebarStyles.Blend(row, C.Text, on, 0f, 0f);
        Assert.Equal(row.Normal with { TextColor = restText }, rest);

        UixVisual hover = UixMapSidebarStyles.Blend(row, C.Text, on, 1f, 0f);
        AssertClose(row.Hover.FillFrom, hover.FillFrom);
        AssertClose(C.Text, hover.TextColor);
        Assert.Equal(Theme.Radii.Sm, hover.Radius);

        UixVisual half = UixMapSidebarStyles.Blend(row, C.Text, on, 0.5f, 0f);
        AssertClose(UixColor.White.WithAlpha(0.075f), half.FillFrom);
        AssertClose(half.FillFrom, half.FillTo);
        AssertClose(UixColor.Lerp(restText, C.Text, 0.5f), half.TextColor);
        Assert.Equal(1f, half.Opacity);
    }

    /// <summary>The class has no pressed look of its own, but a style document can give it one.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Blend_Pressed_ShowsTheActiveState(bool on)
    {
        UixStateStyles row = UixMapSidebarStyles.Row(Theme);
        AssertClose(row.Hover.FillFrom, UixMapSidebarStyles.Blend(row, C.Text, on, 1f, 1f).FillFrom);
        AssertClose(C.Text, UixMapSidebarStyles.Blend(row, C.Text, on, 1f, 1f).TextColor);

        row = row with { Active = row.Hover.WithFill(C.Danger) with { TextColor = C.Primary } };
        UixVisual pressed = UixMapSidebarStyles.Blend(row, C.Text, on, 1f, 1f);
        AssertClose(C.Danger, pressed.FillFrom);
        AssertClose(C.Primary, pressed.TextColor);
    }

    [Fact]
    public void Blend_ClampsTheAnimationValues()
    {
        UixStateStyles row = UixMapSidebarStyles.Row(Theme);
        Assert.Equal(UixMapSidebarStyles.Blend(row, C.Text, true, 0f, 0f), UixMapSidebarStyles.Blend(row, C.Text, true, -0.2f, -1f));
        Assert.Equal(UixMapSidebarStyles.Blend(row, C.Text, true, 1f, 1f), UixMapSidebarStyles.Blend(row, C.Text, true, 1.3f, 2f));
    }

    /// <summary>Ground colours of the game's map (<c>ChunkMapLayer.hexColorsByCode</c>: glacier, land, ink).</summary>
    public static IEnumerable<object[]> PresetsOverGrounds()
        => UixThemePresets.Ids.SelectMany(id => new[] { "#E0E0C0", "#AC8858", "#483018" }.Select(ground => new object[] { id, ground }));

    /// <summary>The panel lets the map through: the hover has to stay visible and the text readable over light and dark ground.</summary>
    [Theory]
    [MemberData(nameof(PresetsOverGrounds))]
    public void Hover_IsVisibleAndReadable_OverEveryGround(string presetId, string ground)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles row = UixMapSidebarStyles.Row(theme);
        UixVisual surface = UixSelectionStyles.RaisedSurface(theme, theme.Radii.Md, 2f);
        foreach (UixColor stop in new[] { surface.FillFrom, surface.FillTo })
        {
            UixColor panel = On(stop.MultiplyAlpha(UixMapSidebarLayout.PanelOpacity), UixColor.FromHex(ground));
            foreach (bool on in new[] { false, true })
            {
                UixVisual look = UixMapSidebarStyles.Blend(row, theme.Colors.Text, on, 1f, 0f);
                UixColor hover = On(look.FillFrom, panel);
                Assert.True(UixColor.ContrastRatio(hover, panel) >= 1.4f, $"{presetId} over {ground}: hover {hover} on {panel}");
                Assert.True(UixColor.ContrastRatio(look.TextColor, hover) >= 4.5f, $"{presetId} over {ground}: text on {hover}");
            }
        }
    }

    /// <summary>The colour a fill shows on an opaque background.</summary>
    private static UixColor On(UixColor fill, UixColor background) => background.Mix(fill.WithAlpha(1f), fill.A);

    private static void AssertClose(UixColor expected, UixColor actual)
    {
        Assert.Equal(expected.R, actual.R, 4);
        Assert.Equal(expected.G, actual.G, 4);
        Assert.Equal(expected.B, actual.B, 4);
        Assert.Equal(expected.A, actual.A, 4);
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixMapSidebarStyleRegistryTests : IDisposable
{
    public UixMapSidebarStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Registered_ResolvesToTheFactory_ForEveryPreset(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.Equal(UixMapSidebarStyles.Row(theme), UixStyleRegistry.Resolve("map.sidebar.row", theme));
        Assert.Equal(UixMapSidebarStyles.Row(theme), UixStyleRegistry.Resolve("Map.Sidebar.ROW", theme));
    }

    [Fact]
    public void StyleDocument_OverridesTheHover_SurvivesReset()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "map.sidebar.row", "base": "map.sidebar.row", "states": { "hover": { "fill": "#ff8800" } } }
            """));
        UixStateStyles row = UixStyleRegistry.Resolve("map.sidebar.row", theme);
        Assert.Equal(UixColor.FromHex("#ff8800"), row.Hover.FillFrom);
        Assert.Equal(theme.Colors.Text, row.Hover.TextColor);
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(UixMapSidebarStyles.Row(theme), UixStyleRegistry.Resolve("map.sidebar.row", theme));
    }
}
