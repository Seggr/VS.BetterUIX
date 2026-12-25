using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>BetterMods popups / screens restyle style classes (<see cref="UixBetterModsStyles"/>): names, alphas, factories, tones.</summary>
public class UixBetterModsStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    internal static readonly string[] Names =
    {
        "bettermods.scrim", "bettermods.body", "bettermods.link", "bettermods.header", "bettermods.status", "bettermods.popup",
        "bettermods.browse.row", "bettermods.browse.logo", "bettermods.dropdown.highlight", "bettermods.input.focus", "bettermods.highlight",
        "bettermods.toast", "bettermods.toast.error", "bettermods.toast.accent", "bettermods.toast.error.accent",
        "bettermods.menu.entry",
    };

    internal static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        UixBetterModsStyles.ScrimClass => UixBetterModsStyles.Scrim(theme),
        UixBetterModsStyles.BodyClass => UixBetterModsStyles.Body(theme),
        UixBetterModsStyles.LinkClass => UixBetterModsStyles.Link(theme),
        UixBetterModsStyles.HeaderClass => UixBetterModsStyles.Header(theme),
        UixBetterModsStyles.StatusClass => UixBetterModsStyles.Status(theme),
        UixBetterModsStyles.PopupClass => UixBetterModsStyles.Popup(theme),
        UixBetterModsStyles.BrowseRowClass => UixBetterModsStyles.BrowseRow(theme),
        UixBetterModsStyles.BrowseLogoClass => UixBetterModsStyles.BrowseLogo(theme),
        UixBetterModsStyles.DropDownHighlightClass => UixBetterModsStyles.DropDownHighlight(theme),
        UixBetterModsStyles.InputFocusClass => UixBetterModsStyles.InputFocus(theme),
        UixBetterModsStyles.HighlightClass => UixBetterModsStyles.Highlight(theme),
        UixBetterModsStyles.ToastClass => UixBetterModsStyles.Toast(theme),
        UixBetterModsStyles.ToastErrorClass => UixBetterModsStyles.ToastError(theme),
        UixBetterModsStyles.ToastAccentClass => UixBetterModsStyles.ToastAccent(theme),
        UixBetterModsStyles.ToastErrorAccentClass => UixBetterModsStyles.ToastErrorAccent(theme),
        UixBetterModsStyles.MenuEntryClass => UixBetterModsStyles.MenuEntry(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    [Fact]
    public void AllClasses_SixteenDistinct_InRegistrationOrder()
    {
        Assert.Equal(Names, UixBetterModsStyles.AllClasses);
        Assert.Equal(16, UixBetterModsStyles.AllClasses.Distinct(StringComparer.Ordinal).Count());
        Assert.All(UixBetterModsStyles.AllClasses, n => Assert.StartsWith("bettermods.", n, StringComparison.Ordinal));
    }

    [Fact]
    public void AlphaConstants()
    {
        Assert.Equal(0.62f, UixBetterModsStyles.ScrimAlpha);
        Assert.Equal(0.6f, UixBetterModsStyles.DimTextAlpha);
        Assert.Equal(0.55f, UixBetterModsStyles.LinkUnderlineAlpha);
        Assert.Equal(0.35f, UixBetterModsStyles.RowFillAlpha);
        Assert.Equal(0.6f, UixBetterModsStyles.RowHoverFillAlpha);
        Assert.Equal(0.55f, UixBetterModsStyles.LogoWellAlpha);
        Assert.Equal(0.85f, UixBetterModsStyles.InstalledMarkMix);
        Assert.Equal(0.7f, UixBetterModsStyles.HeaderRuleAlpha);
        Assert.Equal(0.06f, UixBetterModsStyles.DropDownHighlightAlpha);
        Assert.Equal(0.06f, UixBetterModsStyles.InputFocusWashAlpha);
        Assert.Equal(0.25f, UixBetterModsStyles.HighlightFillAlpha);
        Assert.Equal(0.3f, UixBetterModsStyles.HighlightTextLighten);
        Assert.Equal(0.14f, UixBetterModsStyles.ToastErrorFrom);
        Assert.Equal(0.1f, UixBetterModsStyles.ToastErrorTo);
        Assert.Equal(0.24f, UixBetterModsStyles.ToastErrorHoverFrom);
        Assert.Equal(0.2f, UixBetterModsStyles.ToastErrorHoverTo);
        Assert.Equal(0.3f, UixBetterModsStyles.ToastErrorHoverBorderLighten);
        Assert.Equal(0.8f, UixBetterModsStyles.ToastAccentAlpha);
        Assert.Equal(0.3f, UixBetterModsStyles.ErrorLighten);
    }

    // ---------- notifications ----------

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Toast_RaisedSurface_CardBorder_NoShadow(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixBetterModsStyles.Toast(theme);
        Assert.Equal(theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(1f, s.Normal.FillFrom.A);
        Assert.Equal(0f, s.Normal.Elevation); // BetterMods' texture ends at the notification's edge
        Assert.Equal(theme.Colors.Text, s.Normal.TextColor);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void ToastError_DangerMixedIn_MoreOfItUnderTheMouse(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColorTokens c = theme.Colors;
        UixStateStyles s = UixBetterModsStyles.ToastError(theme);
        Assert.Equal(c.SurfaceRaised.Mix(c.Danger, 0.14f), s.Normal.FillFrom);
        Assert.Equal(c.SurfaceRaised.Mix(c.Danger, 0.1f), s.Normal.FillTo);
        Assert.Equal(UixBetterModsStyles.Toast(theme).Normal.BorderColor, s.Normal.BorderColor);
        Assert.Equal(c.SurfaceRaised.Mix(c.Danger, 0.24f), s.Hover.FillFrom);
        Assert.Equal(c.SurfaceRaised.Mix(c.Danger, 0.2f), s.Hover.FillTo);
        Assert.Equal(c.Danger.Lighten(0.3f), s.Hover.BorderColor);
        Assert.Equal(s.Hover, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void ToastAccents_MutedAt08_AndDanger_RadiusOfTheLayout()
    {
        UixVisual info = UixBetterModsStyles.ToastAccent(Theme).Normal;
        UixVisual error = UixBetterModsStyles.ToastErrorAccent(Theme).Normal;
        Assert.Equal(C.TextMuted.MultiplyAlpha(0.8f), info.FillFrom);
        Assert.Equal(C.Danger, error.FillFrom);
        Assert.Equal(UixBetterModsToastLayout.AccentRadius, info.Radius);
        Assert.Equal(UixBetterModsToastLayout.AccentRadius, error.Radius);
    }

    // ---------- audit CL-02 (wave 3): former inline looks as classes ----------

    [Fact]
    public void ClassNames_Wave3()
    {
        Assert.Equal("bettermods.dropdown.highlight", UixBetterModsStyles.DropDownHighlightClass);
        Assert.Equal("bettermods.input.focus", UixBetterModsStyles.InputFocusClass);
        Assert.Equal("bettermods.highlight", UixBetterModsStyles.HighlightClass);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void DropDownHighlight_WhiteAt006_FormerLiteral(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixBetterModsStyles.DropDownHighlight(theme);
        // Former BetterModsControls: ctx.SetSourceRGBA(1, 1, 1, 0.06).
        Assert.Equal(new UixColor(1f, 1f, 1f, 0.06f), s.Normal.FillFrom);
        Assert.Equal(s.Normal.FillFrom, s.Normal.FillTo);
        Assert.Equal(1f, s.Normal.Opacity);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void InputFocus_FocusRingBorder_PrimaryWash_RadiusMd(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixBetterModsStyles.InputFocus(theme);
        Assert.Equal(theme.Colors.FocusRing, s.Normal.BorderColor);
        // The ring width is the shared focus ring (2); the former inline ring was 1.5.
        Assert.Equal(UixFocusRing.Width, s.Normal.BorderWidth);
        Assert.Equal(theme.Colors.Primary.MultiplyAlpha(0.06f), s.Normal.FillFrom);
        Assert.Equal(theme.Radii.Md, s.Normal.Radius);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Highlight_PrimaryAt025_TextPrimaryLightened03_FormerGuiStyleValues(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixBetterModsStyles.Highlight(theme);
        // Former BetterModsBrowser: DialogHighlightColor = primary x 0.25, ActiveButtonTextColor = primary lightened 0.3.
        Assert.Equal(theme.Colors.Primary.MultiplyAlpha(0.25f), s.Normal.FillFrom);
        Assert.Equal(theme.Colors.Primary.Lighten(0.3f), s.Normal.TextColor);
        UixWorldsStylesTests.AssertUniform(s);
    }

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Fact]
    public void Scrim_BackgroundAt062_Square_Uniform()
    {
        UixStateStyles s = UixBetterModsStyles.Scrim(Theme);
        Assert.Equal(C.Background.MultiplyAlpha(0.62f), s.Normal.FillFrom);
        Assert.Equal(s.Normal.FillFrom, s.Normal.FillTo);
        Assert.Equal(0f, s.Normal.Radius);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void Body_LegacyInsetAt085_TextColour()
    {
        UixStateStyles s = UixBetterModsStyles.Body(Theme);
        Assert.Equal(UixLegacyStyles.Inset(Theme, 0.85f) with { TextColor = C.Text }, s.Normal);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void Link_LightPrimary_UnderlineBorder_HoverText_DisabledDimmed()
    {
        UixStateStyles s = UixBetterModsStyles.Link(Theme);
        Assert.Equal(C.Primary.Lighten(0.3f), s.Normal.TextColor);
        Assert.Equal(C.Primary.MultiplyAlpha(UixBetterModsStyles.LinkUnderlineAlpha), s.Normal.BorderColor);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        Assert.Equal(C.Text, s.Hover.TextColor);
        Assert.Equal(C.Text, s.Hover.BorderColor);
        Assert.Equal(s.Hover, s.Active);
        Assert.Equal(0.6f, s.Disabled.Opacity);
    }

    [Fact]
    public void Header_TextColour_Hairline_NoFill()
    {
        UixStateStyles s = UixBetterModsStyles.Header(Theme);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(C.Border.MultiplyAlpha(UixBetterModsStyles.HeaderRuleAlpha), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void Status_MutedText()
    {
        UixStateStyles s = UixBetterModsStyles.Status(Theme);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void Popup_DialogSurface_RadiusMd()
    {
        UixStateStyles s = UixBetterModsStyles.Popup(Theme);
        UixVisual surface = UixLegacyStyles.DialogBackground(Theme, shade: false, alpha: 1f, strokeWidth: 0f).Surface;
        Assert.Equal(surface.FillFrom, s.Normal.FillFrom);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Fact]
    public void BrowseRow_RaisedFill_HoverStronger_DisabledDimmed()
    {
        UixStateStyles s = UixBetterModsStyles.BrowseRow(Theme);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixBetterModsStyles.RowFillAlpha), s.Normal.FillFrom);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixBetterModsStyles.RowHoverFillAlpha), s.Hover.FillFrom);
        Assert.Equal(C.Border.MultiplyAlpha(0.5f), s.Normal.BorderColor);
        Assert.Equal(C.Border, s.Hover.BorderColor);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(0.6f, s.Disabled.Opacity);
    }

    [Fact]
    public void BrowseLogo_BackgroundWell_RadiusSm()
    {
        UixStateStyles s = UixBetterModsStyles.BrowseLogo(Theme);
        Assert.Equal(C.Background.MultiplyAlpha(UixBetterModsStyles.LogoWellAlpha), s.Normal.FillFrom);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        UixWorldsStylesTests.AssertUniform(s);
    }

    [Theory]
    [InlineData(UixBetterModsTone.Neutral)]
    [InlineData(UixBetterModsTone.Info)]
    [InlineData(UixBetterModsTone.Warning)]
    [InlineData(UixBetterModsTone.Danger)]
    public void ToneColor_PerTone(UixBetterModsTone tone)
    {
        UixColor expected = tone switch
        {
            UixBetterModsTone.Info => C.Primary.Lighten(0.2f),
            UixBetterModsTone.Warning => C.Warning.Lighten(0.2f),
            UixBetterModsTone.Danger => C.Danger.Lighten(0.2f),
            _ => C.Text,
        };
        Assert.Equal(expected, UixBetterModsStyles.ToneColor(Theme, tone));
    }

    [Fact]
    public void ToneColor_UnknownTone_Text()
        => Assert.Equal(C.Text, UixBetterModsStyles.ToneColor(Theme, (UixBetterModsTone)99));

    [Fact]
    public void ErrorText_DangerLightened()
        => Assert.Equal(C.Danger.Lighten(0.3f), UixBetterModsStyles.ErrorText(Theme));

    /// <summary>Error lines are 14 px high, so they need 4.5 : 1 on every surface they are written on.</summary>
    [Theory]
    [MemberData(nameof(PresetIds))]
    public void ErrorText_ReadableOnEverySurface(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColor text = UixBetterModsStyles.ErrorText(theme);
        foreach (UixColor surface in new[] { theme.Colors.Background, theme.Colors.Surface, theme.Colors.SurfaceRaised })
        {
            float contrast = UixColor.ContrastRatio(text, surface);
            Assert.True(contrast >= 4.5f, $"{presetId}: {contrast:0.00} on {surface}");
        }
    }

    [Fact]
    public void Factories_NullTheme_Throw()
    {
        foreach (string name in Names)
        {
            Assert.Throws<ArgumentNullException>(() => Factory(name, null!));
        }
        Assert.Throws<ArgumentNullException>(() => UixBetterModsStyles.ToneColor(null!, UixBetterModsTone.Info));
        Assert.Throws<ArgumentNullException>(() => UixBetterModsStyles.ErrorText(null!));
    }
}

/// <summary>Registry side of the BetterMods popups / screens style classes (global registry state).</summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixBetterModsStyleRegistryTests : IDisposable
{
    public UixBetterModsStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> ByPreset()
        => UixThemePresets.Ids.SelectMany(id => UixBetterModsStyles.AllClasses.Select(n => new object[] { n, id }));

    [Theory]
    [MemberData(nameof(ByPreset))]
    public void Registered_ResolvesToFactory(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet(name, out _), name);
        Assert.Equal(UixBetterModsStylesTests.Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
    }

    [Fact]
    public void ResetToBuiltIns_KeepsEveryClass()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixBetterModsStyles.ScrimClass, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in UixBetterModsStyles.AllClasses)
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.Equal(UixBetterModsStylesTests.Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        }
    }

    [Fact]
    public void StyleDocument_OverridesBrowseRow()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "bettermods.browse.row", "base": "bettermods.browse.row", "states": { "normal": { "fill": "#203040" } } }
            """));
        UixStateStyles s = UixStyleRegistry.Resolve(UixBetterModsStyles.BrowseRowClass, theme);
        Assert.Equal(UixColor.FromHex("#203040"), s.Normal.FillFrom);
        Assert.Equal(theme.Radii.Md, s.Normal.Radius);
    }

    [Fact]
    public void StyleDocument_OverridesInputFocusAndHighlight()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "bettermods.input.focus", "base": "bettermods.input.focus", "states": { "normal": { "border-width": 3 } } }
            """));
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "bettermods.highlight", "base": "bettermods.highlight", "states": { "normal": { "fill": "#102030" } } }
            """));
        Assert.Equal(3f, UixStyleRegistry.Resolve(UixBetterModsStyles.InputFocusClass, theme).Normal.BorderWidth);
        Assert.Equal(UixColor.FromHex("#102030"), UixStyleRegistry.Resolve(UixBetterModsStyles.HighlightClass, theme).Normal.FillFrom);
    }
}
