using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>The main menu welcome screen style factories: <see cref="UixMainMenuStyles"/> (layout rework 2026-12-05).</summary>
public class UixMainMenuStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    [Fact]
    public void ClassConstants()
    {
        Assert.Equal("mainmenu.credits.name", UixMainMenuStyles.CreditsNameClass);
        Assert.Equal("mainmenu.credits.heading", UixMainMenuStyles.CreditsHeadingClass);
        Assert.Equal("mainmenu.footer", UixMainMenuStyles.FooterClass);
        Assert.Equal("mainmenu.greeting", UixMainMenuStyles.GreetingClass);
        Assert.Equal("mainmenu.greeting.close", UixMainMenuStyles.GreetingCloseClass);
        Assert.Equal("mainmenu.bar", UixMainMenuStyles.BarClass);
        Assert.Equal("mainmenu.worldtabs", UixMainMenuStyles.WorldTabsClass);
        Assert.Equal("mainmenu.worldtab", UixMainMenuStyles.WorldTabClass);
        Assert.Equal("mainmenu.worldtab.active", UixMainMenuStyles.WorldTabActiveClass);
        Assert.Equal("mainmenu.home.scrim", UixMainMenuStyles.HomeScrimClass);
        Assert.Equal("mainmenu.login.background", UixMainMenuStyles.LoginBackgroundClass);
        Assert.Equal("#2f2824", UixMainMenuStyles.LoginBackgroundHex);
        Assert.Equal("button.ornate.adventure", UixMainMenuStyles.ButtonClass);
    }

    [Fact]
    public void AlphaConstants()
    {
        // Main menu round 2: credits are white (names opaque, headings lightened all the way to white).
        Assert.Equal(1f, UixMainMenuStyles.NameAlpha);
        Assert.Equal(1f, UixMainMenuStyles.HeadingTextMix);
        Assert.Equal(0.7f, UixMainMenuStyles.TabFillAlpha);
        Assert.Equal(0.5f, UixMainMenuStyles.TabHoverFillAlpha);
        Assert.Equal(0.7f, UixMainMenuStyles.TabBorderAlpha);
        Assert.Equal(0.6f, UixMainMenuStyles.GreetingFillAlpha);
        Assert.Equal(0.7f, UixMainMenuStyles.GreetingBorderAlpha);
        Assert.Equal(0.6f, UixMainMenuStyles.BarFillAlpha);
        Assert.Equal(0.5f, UixMainMenuStyles.BarBorderAlpha);
        Assert.Equal(0.75f, UixMainMenuStyles.HomeScrimAlpha);
    }

    [Fact]
    public void Button_OrnateAdventure_Md_FitsTheColumn()
    {
        Assert.Same(UixOrnatePalette.Adventure, UixMainMenuStyles.ButtonPalette);
        Assert.Equal(UixMainMenuStyles.ButtonClass, UixOrnateButtonStyles.ClassName(UixMainMenuStyles.ButtonPalette));
        Assert.Equal(UixButtonSize.Md, UixMainMenuStyles.ButtonSize);
        UixOrnateButtonMetrics m = UixOrnateButtonStyles.Metrics(UixMainMenuStyles.ButtonSize);
        Assert.Equal(44f, m.Height);
        // Vanilla's 303 px sidebar minus the column padding on both sides.
        Assert.True(m.MinWidth <= 303f - 2f * UixMainMenuScreenLayout.Padding, $"min width {m.MinWidth}");
    }

    private static void AssertUniform(UixStateStyles s)
    {
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void CreditsName_WhiteAtNameAlpha_BlackOutline_NothingElseDrawn_Uniform()
    {
        UixStateStyles s = UixMainMenuStyles.CreditsName(Theme);
        Assert.Equal(UixColor.White, s.Normal.TextColor);
        Assert.Equal(1f, s.Normal.TextColor.A);
        // The border fields carry the text outline (UixTextOutline): opaque black, 1.5 unscaled (user request 2026-12-15).
        Assert.Equal(new UixVisual
        {
            TextColor = UixColor.White.WithAlpha(UixMainMenuStyles.NameAlpha),
            BorderColor = new UixColor(0f, 0f, 0f, 1f),
            BorderWidth = 1.5f,
        }, s.Normal);
        Assert.Equal(1.5f, s.Normal.BorderWidth);
        Assert.Equal(1f, s.Normal.Opacity);
        AssertUniform(s);
    }

    [Fact]
    public void CreditsHeading_PrimaryLightenedToWhite_Opaque_Uniform()
    {
        UixStateStyles s = UixMainMenuStyles.CreditsHeading(Theme);
        Assert.Equal(C.Primary.Lighten(UixMainMenuStyles.HeadingTextMix).WithAlpha(1f), s.Normal.TextColor);
        AssertWhite(s.Normal.TextColor);
        Assert.Equal(1f, s.Normal.TextColor.A);
        AssertUniform(s);
    }

    [Fact]
    public void Credits_WhiteForEveryPreset()
    {
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            Assert.Equal(UixColor.White, UixMainMenuStyles.CreditsName(theme).Normal.TextColor);
            UixColor heading = UixMainMenuStyles.CreditsHeading(theme).Normal.TextColor;
            AssertWhite(heading);
            Assert.Equal(1f, heading.A);
            AssertUniform(UixMainMenuStyles.CreditsName(theme));
            AssertUniform(UixMainMenuStyles.CreditsHeading(theme));
        }
    }

    private static void AssertWhite(UixColor c)
    {
        Assert.InRange(c.R, 1f - 1e-5f, 1f + 1e-5f);
        Assert.InRange(c.G, 1f - 1e-5f, 1f + 1e-5f);
        Assert.InRange(c.B, 1f - 1e-5f, 1f + 1e-5f);
    }

    [Fact]
    public void Footer_MutedText_NothingElseDrawn_Uniform()
    {
        UixStateStyles s = UixMainMenuStyles.Footer(Theme);
        Assert.Equal(new UixVisual { TextColor = C.TextMuted }, s.Normal);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(1f, s.Normal.Opacity);
        AssertUniform(s);
    }

    [Fact]
    public void Greeting_TranslucentSurface_BorderHairline_RadiusMd_TextColour_Uniform()
    {
        UixStateStyles s = UixMainMenuStyles.Greeting(Theme);
        UixColor fill = C.Surface.MultiplyAlpha(0.6f);
        Assert.Equal(fill, s.Normal.FillFrom);
        Assert.Equal(fill, s.Normal.FillTo);
        Assert.Equal(C.Border.MultiplyAlpha(0.7f), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(1f, s.Normal.Opacity);
        AssertUniform(s);
    }

    [Fact]
    public void Greeting_FillIsTranslucent_EveryPreset()
    {
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            UixVisual v = UixMainMenuStyles.Greeting(theme).Normal;
            // The logo shows through: the fill never ends up more opaque than the surface at the fill alpha.
            Assert.True(v.FillFrom.A <= theme.Colors.Surface.A * UixMainMenuStyles.GreetingFillAlpha + 1e-4f, id);
            Assert.True(v.FillFrom.A < 1f, id);
            Assert.True(v.TextColor.A > 0f, id);
        }
    }

    [Fact]
    public void GreetingClose_IsTheSharedCloseRecipe_NeutralHover_PressedDarker_RadiusMd()
    {
        // CO-01 (D8): the greeting close is button.close (UixCloseButtonStyles.Close); hover is neutral, never danger.
        UixStateStyles s = UixMainMenuStyles.GreetingClose(Theme);
        Assert.Equal(UixCloseButtonStyles.Close(Theme), s);
        Assert.Equal(C.SurfaceRaised.WithAlpha(0f), s.Normal.FillFrom);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(1f, s.Normal.Opacity);

        Assert.Equal(C.SurfaceRaised, s.Hover.FillFrom);
        Assert.Equal(C.SurfaceRaised, s.Hover.FillTo);
        Assert.Equal(C.Text, s.Hover.TextColor);
        Assert.Equal(Theme.Radii.Md, s.Hover.Radius);

        Assert.Equal(C.SurfaceRaised.Darken(0.2f), s.Active.FillFrom);
        Assert.Equal(C.Text, s.Active.TextColor);
        Assert.Equal(1f, s.Active.OffsetY);

        Assert.Equal(s.Normal with { Opacity = 0.6f }, s.Disabled); // CO-04: muted icon at DisabledMutedOpacity
        Assert.NotEqual(s.Normal, s.Hover);
        Assert.NotEqual(s.Hover, s.Active);
    }

    [Fact]
    public void GreetingClose_EveryPreset_NeutralHover_NeverDanger_DistinctFromTheBox()
    {
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            UixStateStyles s = UixMainMenuStyles.GreetingClose(theme);
            Assert.Equal(theme.Colors.TextMuted, s.Normal.TextColor);
            Assert.Equal(theme.Colors.Text, s.Hover.TextColor);
            Assert.NotEqual(theme.Colors.Danger, s.Hover.TextColor);
            Assert.Equal(theme.Radii.Md, s.Normal.Radius);
            Assert.NotEqual(UixMainMenuStyles.Greeting(theme), s);
        }
    }

    [Fact]
    public void Bar_TranslucentBackground_TopHairline_NoRadius_MutedText_Uniform()
    {
        UixStateStyles s = UixMainMenuStyles.Bar(Theme);
        UixColor fill = C.Background.MultiplyAlpha(0.6f);
        Assert.Equal(fill, s.Normal.FillFrom);
        Assert.Equal(fill, s.Normal.FillTo);
        Assert.Equal(C.Border.MultiplyAlpha(0.5f), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(0f, s.Normal.Radius);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(1f, s.Normal.Opacity);
        AssertUniform(s);
    }

    [Fact]
    public void GreetingAndBar_AreDistinctLooks()
    {
        Assert.NotEqual(UixMainMenuStyles.Greeting(Theme), UixMainMenuStyles.Bar(Theme));
        Assert.NotEqual(UixMainMenuStyles.Bar(Theme), UixMainMenuStyles.Footer(Theme));
    }

    [Fact]
    public void WorldTabs_BackgroundFill_BorderHairline_RadiusMd_Uniform()
    {
        UixStateStyles s = UixMainMenuStyles.WorldTabs(Theme);
        UixColor fill = C.Background.MultiplyAlpha(0.7f);
        Assert.Equal(fill, s.Normal.FillFrom);
        Assert.Equal(fill, s.Normal.FillTo);
        Assert.Equal(C.Border.MultiplyAlpha(0.7f), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(1f, s.Normal.Opacity);
        AssertUniform(s);
    }

    [Fact]
    public void WorldTab_Normal_NoFill_MutedText_NoBorder_RadiusSm()
    {
        UixVisual n = UixMainMenuStyles.WorldTab(Theme).Normal;
        Assert.Equal(UixColor.Transparent, n.FillFrom);
        Assert.Equal(UixColor.Transparent, n.FillTo);
        Assert.Equal(C.TextMuted, n.TextColor);
        Assert.Equal(0f, n.BorderWidth);
        Assert.Equal(Theme.Radii.Sm, n.Radius);
        Assert.Equal(1f, n.Opacity);
    }

    [Fact]
    public void WorldTab_HoverRaisedHalf_PressedDarkenedDown_DisabledHalfOpacity()
    {
        UixStateStyles s = UixMainMenuStyles.WorldTab(Theme);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(0.5f), s.Hover.FillFrom);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(0.5f), s.Hover.FillTo);
        Assert.Equal(C.Text, s.Hover.TextColor);
        Assert.Equal(s.Normal.Radius, s.Hover.Radius);
        Assert.Equal(0f, s.Hover.BorderWidth);

        // Audit ST-01: pressed is the tabs.item recipe (hover fill darkened 20 %, alpha kept, label 1 px down, flat).
        UixColor pressed = UixItemStates.PressedWash(C.SurfaceRaised.MultiplyAlpha(0.5f));
        Assert.Equal(pressed, s.Active.FillFrom);
        Assert.Equal(pressed, s.Active.FillTo);
        Assert.Equal(C.SurfaceRaised.A * 0.5f, s.Active.FillFrom.A, 5);
        Assert.Equal(C.Text, s.Active.TextColor);
        Assert.Equal(1f, s.Active.OffsetY);
        Assert.Equal(0f, s.Active.Elevation);
        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);

        Assert.Equal(s.Normal with { Opacity = 0.5f }, s.Disabled);
        Assert.NotEqual(s.Normal, s.Hover);
        Assert.NotEqual(s.Hover, s.Active);
    }

    [Fact]
    public void WorldTabActive_NoFill_TextColour_PrimaryUnderline_DisabledHalfOpacity()
    {
        UixStateStyles s = UixMainMenuStyles.WorldTabActive(Theme);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        Assert.Equal(UixColor.Transparent, s.Normal.FillTo);
        Assert.Equal(C.Primary, s.Normal.BorderColor);
        Assert.Equal(UixNavigationStyles.IndicatorThickness, s.Normal.BorderWidth);
        Assert.Equal(2f, s.Normal.BorderWidth);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal with { Opacity = 0.5f }, s.Disabled);
    }

    [Fact]
    public void ActiveAndInactiveTabs_Distinguishable_EveryPreset()
    {
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            UixVisual tab = UixMainMenuStyles.WorldTab(theme).Normal;
            UixVisual active = UixMainMenuStyles.WorldTabActive(theme).Normal;
            // Only the active tab draws the underline (and in an opaque-ish primary).
            Assert.Equal(0f, tab.BorderWidth);
            Assert.True(active.BorderWidth > 0f, id);
            Assert.True(active.BorderColor.A > 0f, id);
            Assert.NotEqual(tab, active);
            Assert.True(UixMainMenuStyles.CreditsName(theme).Normal.TextColor.A > 0f, id);
            Assert.Equal(1f, UixMainMenuStyles.CreditsHeading(theme).Normal.TextColor.A);
            Assert.True(UixMainMenuStyles.Footer(theme).Normal.TextColor.A > 0f, id);
        }
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.CreditsName(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.CreditsHeading(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.Footer(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.Greeting(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.GreetingClose(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.Bar(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.WorldTabs(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.WorldTab(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.WorldTabActive(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.HomeScrim(null!));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuStyles.LoginBackground(null!));
    }

    // ---------- mainmenu.home.scrim (main menu continuity, user decision 2026-12-08) ----------

    [Fact]
    public void HomeScrim_DefaultTheme_OverlayAtHomeScrimAlpha_NoRadiusNoBorder_Uniform()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles s = UixMainMenuStyles.HomeScrim(theme);
        UixColor expected = theme.Colors.Overlay.MultiplyAlpha(0.75f);
        Assert.Equal(expected, s.Normal.FillFrom);
        Assert.Equal(expected, s.Normal.FillTo);
        Assert.Equal(0f, s.Normal.Radius);
        Assert.Equal(0f, s.Normal.BorderWidth);
        AssertUniform(s);
        // The default overlay (black at 60 %) dimmed to 45 %: the home layer shows at 55 % brightness.
        Assert.Equal(0.6f * 0.75f, s.Normal.FillFrom.A, 3);
        Assert.True(s.Normal.FillFrom.A < theme.Colors.Overlay.A);
    }

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void HomeScrim_EveryPreset_OverlayAtHomeScrimAlpha_NoRadiusNoBorder_Uniform(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixMainMenuStyles.HomeScrim(theme);
        UixColor expected = theme.Colors.Overlay.MultiplyAlpha(UixMainMenuStyles.HomeScrimAlpha);
        Assert.Equal(expected, s.Normal.FillFrom);
        Assert.Equal(expected, s.Normal.FillTo);
        Assert.Equal(0f, s.Normal.Radius);
        Assert.Equal(0f, s.Normal.BorderWidth);
        AssertUniform(s);
    }

    [Fact]
    public void HomeScrim_DistinctFromGreetingAndBar()
    {
        UixStateStyles scrim = UixMainMenuStyles.HomeScrim(Theme);
        Assert.NotEqual(UixMainMenuStyles.Greeting(Theme), scrim);
        Assert.NotEqual(UixMainMenuStyles.Bar(Theme), scrim);
    }

    // ---------- mainmenu.login.background (login art at the home logo scale, user decision 2026-12-09) ----------

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void LoginBackground_EveryPreset_OpaqueArtEdgeColour_NoRadiusNoBorder_Uniform(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixMainMenuStyles.LoginBackground(theme);
        UixColor expected = UixColor.FromHex("#2f2824");
        Assert.Equal(expected, s.Normal.FillFrom);
        Assert.Equal(expected, s.Normal.FillTo);
        Assert.Equal(1f, s.Normal.FillFrom.A);
        Assert.Equal(0f, s.Normal.Radius);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(1f, s.Normal.Opacity);
        AssertUniform(s);
    }

    [Fact]
    public void LoginBackground_ThemeIndependentFill_DistinctFromTheScrim()
    {
        UixColor fill = UixMainMenuStyles.LoginBackground(Theme).Normal.FillFrom;
        Assert.InRange(fill.R, 0x2f / 255f - 1e-4f, 0x2f / 255f + 1e-4f);
        Assert.InRange(fill.G, 0x28 / 255f - 1e-4f, 0x28 / 255f + 1e-4f);
        Assert.InRange(fill.B, 0x24 / 255f - 1e-4f, 0x24 / 255f + 1e-4f);
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            Assert.Equal(fill, UixMainMenuStyles.LoginBackground(theme).Normal.FillFrom);
        }
        Assert.NotEqual(UixMainMenuStyles.HomeScrim(Theme), UixMainMenuStyles.LoginBackground(Theme));
    }
}


[Collection(GlobalStateCollection.Name)]
public sealed class UixMainMenuStyleRegistryTests : IDisposable
{
    public UixMainMenuStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        "mainmenu.credits.name" => UixMainMenuStyles.CreditsName(theme),
        "mainmenu.credits.heading" => UixMainMenuStyles.CreditsHeading(theme),
        "mainmenu.footer" => UixMainMenuStyles.Footer(theme),
        "mainmenu.greeting" => UixMainMenuStyles.Greeting(theme),
        "mainmenu.greeting.close" => UixMainMenuStyles.GreetingClose(theme),
        "mainmenu.bar" => UixMainMenuStyles.Bar(theme),
        "mainmenu.worldtabs" => UixMainMenuStyles.WorldTabs(theme),
        "mainmenu.worldtab" => UixMainMenuStyles.WorldTab(theme),
        "mainmenu.worldtab.active" => UixMainMenuStyles.WorldTabActive(theme),
        "mainmenu.home.scrim" => UixMainMenuStyles.HomeScrim(theme),
        "mainmenu.login.background" => UixMainMenuStyles.LoginBackground(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static readonly string[] Names =
    {
        "mainmenu.credits.name", "mainmenu.credits.heading", "mainmenu.footer", "mainmenu.greeting", "mainmenu.greeting.close",
        "mainmenu.bar", "mainmenu.worldtabs", "mainmenu.worldtab", "mainmenu.worldtab.active", "mainmenu.home.scrim",
        "mainmenu.login.background",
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
    [InlineData("MainMenu.Credits.Name")]
    [InlineData("mainmenu.CREDITS.heading")]
    [InlineData("MainMenu.Footer")]
    [InlineData("MainMenu.Greeting")]
    [InlineData("MainMenu.Greeting.Close")]
    [InlineData("MAINMENU.BAR")]
    [InlineData("MAINMENU.WORLDTABS")]
    [InlineData("MainMenu.WorldTab")]
    [InlineData("MAINMENU.WORLDTAB.ACTIVE")]
    [InlineData("MainMenu.Home.Scrim")]
    [InlineData("MainMenu.Login.Background")]
    public void CaseInsensitive(string name)
    {
        UixTheme theme = UixDefaultTheme.Dark;
        Assert.True(UixStyleRegistry.TryGet(name, out _));
        Assert.Equal(Factory(name.ToLowerInvariant(), theme), UixStyleRegistry.Resolve(name, theme));
    }

    [Fact]
    public void WorldTabsStripTabAndActive_AreDistinctClasses()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles strip = UixStyleRegistry.Resolve("mainmenu.worldtabs", theme);
        UixStateStyles tab = UixStyleRegistry.Resolve("mainmenu.worldtab", theme);
        UixStateStyles active = UixStyleRegistry.Resolve("mainmenu.worldtab.active", theme);
        Assert.NotEqual(tab, active);
        Assert.NotEqual(strip, tab);
        Assert.NotEqual(strip, active);
    }

    [Fact]
    public void LegacyNavClass_NoLongerRegistered()
    {
        Assert.False(UixStyleRegistry.TryGet("mainmenu.nav", out _));
    }

    [Fact]
    public void StyleDocument_OverridesGreetingAndBar()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mainmenu.greeting", "base": "mainmenu.greeting", "states": { "normal": { "fill": "#102030" } } }
            """));
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mainmenu.bar", "states": { "normal": { "text-color": "#00ff00", "border-width": 0 } } }
            """));
        UixStateStyles greeting = UixStyleRegistry.Resolve("mainmenu.greeting", theme);
        Assert.Equal(UixColor.FromHex("#102030"), greeting.Normal.FillFrom);
        Assert.Equal(UixMainMenuStyles.Greeting(theme).Normal.BorderWidth, greeting.Normal.BorderWidth);
        UixStateStyles bar = UixStyleRegistry.Resolve("mainmenu.bar", theme);
        Assert.Equal(UixColor.FromHex("#00ff00"), bar.Normal.TextColor);
        Assert.Equal(0f, bar.Normal.BorderWidth);
    }

    [Fact]
    public void StyleDocument_OverridesGreetingClose_OtherStatesKeepBuiltIn()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles builtIn = UixStyleRegistry.Resolve("mainmenu.greeting.close", theme);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mainmenu.greeting.close", "base": "mainmenu.greeting.close",
              "states": { "hover": { "text-color": "#ff8800" } } }
            """));
        UixStateStyles s = UixStyleRegistry.Resolve("mainmenu.greeting.close", theme);
        Assert.Equal(UixColor.FromHex("#ff8800"), s.Hover.TextColor);
        Assert.Equal(builtIn.Hover.FillFrom, s.Hover.FillFrom);
        Assert.Equal(builtIn.Normal, s.Normal);
        Assert.NotEqual(builtIn, s);
        // The box itself is untouched.
        Assert.Equal(UixMainMenuStyles.Greeting(theme), UixStyleRegistry.Resolve("mainmenu.greeting", theme));
    }

    [Fact]
    public void ButtonClass_IsRegistered_AsTheOrnateAdventureButton()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        Assert.True(UixStyleRegistry.TryGet(UixMainMenuStyles.ButtonClass, out _));
        Assert.Equal(UixOrnateButtonStyles.For(UixMainMenuStyles.ButtonPalette), UixStyleRegistry.Resolve(UixMainMenuStyles.ButtonClass, theme));
    }

    [Fact]
    public void StyleDocument_OverridesClass_OnTopOfItself()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles builtIn = UixStyleRegistry.Resolve("mainmenu.credits.name", theme);

        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mainmenu.credits.name", "base": "mainmenu.credits.name",
              "states": { "normal": { "text-color": "#ff0000", "opacity": 0.5 } } }
            """));

        UixStateStyles s = UixStyleRegistry.Resolve("mainmenu.credits.name", theme);
        Assert.Equal(UixColor.FromHex("#ff0000"), s.Normal.TextColor);
        Assert.Equal(0.5f, s.Normal.Opacity);
        Assert.Equal(builtIn.Normal.BorderWidth, s.Normal.BorderWidth);
        Assert.NotEqual(builtIn, s);
    }

    [Fact]
    public void StyleDocument_OverridesWorldTabsStrip_TokenColoursFollowTheTheme()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mainmenu.worldtabs", "states": { "normal": { "fill": "primary", "radius": "lg", "border-width": 0 } } }
            """));

        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            UixStateStyles s = UixStyleRegistry.Resolve("mainmenu.worldtabs", theme);
            Assert.Equal(theme.Colors.Primary, s.Normal.FillFrom);
            Assert.Equal(theme.Radii.Lg, s.Normal.Radius);
            Assert.Equal(0f, s.Normal.BorderWidth);
        }
    }

    [Fact]
    public void StyleDocument_OverridesFooter_TextColour()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mainmenu.footer", "states": { "normal": { "text-color": "#00ff00" } } }
            """));
        Assert.Equal(UixColor.FromHex("#00ff00"), UixStyleRegistry.Resolve("mainmenu.footer", theme).Normal.TextColor);
    }

    [Fact]
    public void HomeScrim_RegisteredUnderItsClass_ResolvesToFactory()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        Assert.True(UixStyleRegistry.TryGet(UixMainMenuStyles.HomeScrimClass, out _));
        Assert.Equal(UixMainMenuStyles.HomeScrim(theme), UixStyleRegistry.Resolve(UixMainMenuStyles.HomeScrimClass, theme));
    }

    [Fact]
    public void StyleDocument_OverridesHomeScrim_OtherClassesUntouched()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mainmenu.home.scrim", "base": "mainmenu.home.scrim", "states": { "normal": { "fill": "#10203080" } } }
            """));
        UixStateStyles s = UixStyleRegistry.Resolve(UixMainMenuStyles.HomeScrimClass, theme);
        Assert.Equal(UixColor.FromHex("#10203080"), s.Normal.FillFrom);
        Assert.NotEqual(UixMainMenuStyles.HomeScrim(theme), s);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(UixMainMenuStyles.Greeting(theme), UixStyleRegistry.Resolve(UixMainMenuStyles.GreetingClass, theme));

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(UixMainMenuStyles.HomeScrim(theme), UixStyleRegistry.Resolve(UixMainMenuStyles.HomeScrimClass, theme));
    }

    [Fact]
    public void LoginBackground_RegisteredUnderItsClass_ResolvesToFactory()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        Assert.True(UixStyleRegistry.TryGet(UixMainMenuStyles.LoginBackgroundClass, out _));
        Assert.Equal(UixMainMenuStyles.LoginBackground(theme), UixStyleRegistry.Resolve(UixMainMenuStyles.LoginBackgroundClass, theme));
    }

    [Fact]
    public void StyleDocument_OverridesLoginBackground_OtherClassesUntouched()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mainmenu.login.background", "base": "mainmenu.login.background", "states": { "normal": { "fill": "#123456" } } }
            """));
        UixStateStyles s = UixStyleRegistry.Resolve(UixMainMenuStyles.LoginBackgroundClass, theme);
        Assert.Equal(UixColor.FromHex("#123456"), s.Normal.FillFrom);
        Assert.NotEqual(UixMainMenuStyles.LoginBackground(theme), s);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(UixMainMenuStyles.HomeScrim(theme), UixStyleRegistry.Resolve(UixMainMenuStyles.HomeScrimClass, theme));

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(UixMainMenuStyles.LoginBackground(theme), UixStyleRegistry.Resolve(UixMainMenuStyles.LoginBackgroundClass, theme));
    }

    [Fact]
    public void SurviveResetToBuiltIns()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        foreach (string name in Names)
        {
            UixStyleRegistry.Register(name, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        }
        Assert.NotEqual(Factory("mainmenu.footer", theme), UixStyleRegistry.Resolve("mainmenu.footer", theme));
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in Names)
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        }
    }
}
