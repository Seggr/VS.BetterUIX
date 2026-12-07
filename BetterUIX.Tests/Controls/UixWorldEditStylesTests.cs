using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>Worlds window sub-screens' style classes (<see cref="UixWorldEditStyles"/>): names, alphas, factories.</summary>
public class UixWorldEditStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    internal static readonly string[] Names =
    {
        "worldedit.header", "worldedit.section", "worldedit.row", "worldedit.row.disabled", "worldedit.row.mod", "worldedit.facts",
        "worldedit.playstyle", "worldedit.playstyle.selected", "worldedit.playstyle.disabled",
    };

    internal static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        UixWorldEditStyles.HeaderClass => UixWorldEditStyles.Header(theme),
        UixWorldEditStyles.SectionClass => UixWorldEditStyles.Section(theme),
        UixWorldEditStyles.RowClass => UixWorldEditStyles.Row(theme),
        UixWorldEditStyles.RowDisabledClass => UixWorldEditStyles.RowDisabled(theme),
        UixWorldEditStyles.RowModClass => UixWorldEditStyles.RowMod(theme),
        UixWorldEditStyles.FactsClass => UixWorldEditStyles.Facts(theme),
        UixWorldEditStyles.PlaystyleClass => UixWorldEditStyles.Playstyle(theme),
        UixWorldEditStyles.PlaystyleSelectedClass => UixWorldEditStyles.PlaystyleSelected(theme),
        UixWorldEditStyles.PlaystyleDisabledClass => UixWorldEditStyles.PlaystyleDisabled(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    [Fact]
    public void ClassConstants_NineDistinct()
    {
        string[] consts =
        {
            UixWorldEditStyles.HeaderClass, UixWorldEditStyles.SectionClass, UixWorldEditStyles.RowClass, UixWorldEditStyles.RowDisabledClass,
            UixWorldEditStyles.RowModClass, UixWorldEditStyles.FactsClass, UixWorldEditStyles.PlaystyleClass,
            UixWorldEditStyles.PlaystyleSelectedClass, UixWorldEditStyles.PlaystyleDisabledClass,
        };
        Assert.Equal(Names, consts);
        Assert.Equal(9, consts.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void AlphaConstants()
    {
        Assert.Equal(0.35f, UixWorldEditStyles.RowHoverAlpha);
        Assert.Equal(0.5f, UixWorldEditStyles.DisabledTextAlpha);
        Assert.Equal(0.55f, UixWorldEditStyles.FactsFillAlpha);
        Assert.Equal(0.7f, UixWorldEditStyles.FactsBorderAlpha);
        Assert.Equal(0.3f, UixWorldEditStyles.CardFillAlpha);
        Assert.Equal(0.6f, UixWorldEditStyles.CardHoverAlpha);
        Assert.Equal(0.18f, UixWorldEditStyles.CardSelectedFillAlpha);
        Assert.Equal(0.5f, UixWorldEditStyles.CardSelectedBorderAlpha);
        Assert.Equal(0.45f, UixWorldEditStyles.CardDisabledAlpha);
        Assert.Equal(1f, UixWorldEditStyles.HeaderHairlineAlpha);
        Assert.Equal(1f, UixWorldEditStyles.ModLabelMix);
    }

    [Fact]
    public void Header_TextColour_BorderHairline_NoFill()
    {
        UixStateStyles s = UixWorldEditStyles.Header(Theme);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(C.Border.MultiplyAlpha(UixWorldEditStyles.HeaderHairlineAlpha), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void Section_MutedText_NoFill()
    {
        UixStateStyles s = UixWorldEditStyles.Section(Theme);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void Row_TransparentAtRest_RaisedHover_RadiusSm()
    {
        UixStateStyles s = UixWorldEditStyles.Row(Theme);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixWorldEditStyles.RowHoverAlpha), s.Hover.FillFrom);
        Assert.Equal(s.Hover, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
    }

    [Fact]
    public void RowDisabled_NoHover_HalfAlphaText()
    {
        UixStateStyles s = UixWorldEditStyles.RowDisabled(Theme);
        Assert.Equal(C.Text.MultiplyAlpha(UixWorldEditStyles.DisabledTextAlpha), s.Normal.TextColor);
        UixWorldsStylesTests.AssertUniform(s);
        Assert.Equal(UixColor.Transparent, s.Hover.FillFrom);
    }

    [Fact]
    public void RowMod_WarningLabel_HoverLikeRow()
    {
        UixStateStyles s = UixWorldEditStyles.RowMod(Theme);
        Assert.Equal(C.Text.Mix(C.Warning, UixWorldEditStyles.ModLabelMix), s.Normal.TextColor);
        Assert.Equal(UixWorldEditStyles.Row(Theme).Hover.FillFrom, s.Hover.FillFrom);
    }

    [Fact]
    public void Facts_RaisedWell_Border_RadiusMd()
    {
        UixStateStyles s = UixWorldEditStyles.Facts(Theme);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixWorldEditStyles.FactsFillAlpha), s.Normal.FillFrom);
        Assert.Equal(C.Border.MultiplyAlpha(UixWorldEditStyles.FactsBorderAlpha), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void Playstyle_RestAndHoverFill_TransparentBorder()
    {
        UixStateStyles s = UixWorldEditStyles.Playstyle(Theme);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixWorldEditStyles.CardFillAlpha), s.Normal.FillFrom);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixWorldEditStyles.CardHoverAlpha), s.Hover.FillFrom);
        Assert.Equal(UixColor.Transparent, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(1f, s.Normal.Opacity);
    }

    [Fact]
    public void PlaystyleSelected_PrimaryFillBorderText_HoverStronger()
    {
        UixStateStyles s = UixWorldEditStyles.PlaystyleSelected(Theme);
        Assert.Equal(C.Primary.MultiplyAlpha(UixWorldEditStyles.CardSelectedFillAlpha), s.Normal.FillFrom);
        Assert.Equal(C.Primary.MultiplyAlpha(UixWorldEditStyles.CardSelectedBorderAlpha), s.Normal.BorderColor);
        Assert.Equal(C.Primary, s.Normal.TextColor);
        Assert.True(s.Hover.FillFrom.A > s.Normal.FillFrom.A);
    }

    [Fact]
    public void PlaystyleDisabled_ContentOpacity045_EveryState()
    {
        UixStateStyles s = UixWorldEditStyles.PlaystyleDisabled(Theme);
        Assert.Equal(0.45f, s.Normal.Opacity);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixWorldEditStyles.CardFillAlpha), s.Normal.FillFrom);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void Factories_NullTheme_Throw()
    {
        foreach (string name in Names)
        {
            Assert.Throws<ArgumentNullException>(() => Factory(name, null!));
        }
    }
}

/// <summary>Registry side of the world edit style classes (global registry state).</summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixWorldEditStyleRegistryTests : IDisposable
{
    public UixWorldEditStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> ByPreset()
        => UixThemePresets.Ids.SelectMany(id => UixWorldEditStylesTests.Names.Select(n => new object[] { n, id }));

    [Theory]
    [MemberData(nameof(ByPreset))]
    public void Registered_ResolvesToFactory(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet(name, out _), name);
        Assert.Equal(UixWorldEditStylesTests.Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
    }

    [Fact]
    public void ResetToBuiltIns_RestoresOverriddenRow()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixWorldEditStyles.RowClass, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in UixWorldEditStylesTests.Names)
        {
            Assert.Equal(UixWorldEditStylesTests.Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        }
    }

    [Fact]
    public void StyleDocument_OverridesWorldEditRow_OnTopOfItself()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles builtIn = UixStyleRegistry.Resolve(UixWorldEditStyles.RowClass, theme);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "worldedit.row", "base": "worldedit.row", "states": { "normal": { "fill": "#102030", "border-width": 2 } } }
            """));
        UixStateStyles s = UixStyleRegistry.Resolve(UixWorldEditStyles.RowClass, theme);
        Assert.Equal(UixColor.FromHex("#102030"), s.Normal.FillFrom);
        Assert.Equal(2f, s.Normal.BorderWidth);
        Assert.Equal(builtIn.Normal.Radius, s.Normal.Radius);
        Assert.NotEqual(builtIn, s);
        // the other classes are untouched
        Assert.Equal(UixWorldEditStyles.RowDisabled(theme), UixStyleRegistry.Resolve(UixWorldEditStyles.RowDisabledClass, theme));
    }

    [Fact]
    public void WorldsHook_RegistersTheWorldEditClasses_Idempotent()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixWorldsStyles.RegisterBuiltIns();
        UixWorldsStyles.RegisterBuiltIns();
        Assert.Equal(UixWorldEditStyles.Facts(theme), UixStyleRegistry.Resolve(UixWorldEditStyles.FactsClass, theme));
        Assert.False(UixStyleRegistry.TryGet("worldedit", out _));
    }
}
