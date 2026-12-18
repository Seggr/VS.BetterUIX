using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// UI audit wave 3 (CL-01 / CL-03 / CL-04 / CO-01): the former helper looks registered as named style classes. Every class is
/// registered and, on every theme preset, resolves to the former helper value; a style document override changes what the
/// resolved accessors (<c>Resolved*</c> / <c>*Color</c>) return. Registry state is global, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixHelperStyleClassTests : IDisposable
{
    public UixHelperStyleClassTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    private static UixTheme Preset(string id) => UixThemePresets.Get(id).Theme;

    private static void AssertUniform(UixStateStyles s)
    {
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    private static readonly string[] NewLibraryClasses =
    {
        "button.close", "label.muted", "label.danger", "tooltip", "toast", "progress.track",
        "progress.bar.info", "progress.bar.success", "progress.bar.warning", "progress.bar.danger",
        "skeleton", "skeleton.shimmer", "divider", "popover", "menu", "menu.context", "tabs.track", "tabs.thumb", "tabs.indicator",
        "modal.scrim", "input.action",
    };

    private static readonly string[] NewVanillaClasses =
    {
        "worlds.tab.count", "worlds.modal.error", "mods.card.dim", "bettermods.dropdown.highlight", "bettermods.input.focus",
        "bettermods.highlight", "gauge.flame", "gauge.fuel", "gauge.liquid", "gauge.liquid.rim", "gauge.liquid.level", "gauge.liquid.empty", "window.grip",
        "system.signal", "system.signal.lit", "drawer.toggle", "tutorial.step", "tutorial.step.done", "tutorial.check", "hud.toolmode",
    };

    // ---------- names / registration ----------

    [Fact]
    public void ClassNameConstants()
    {
        Assert.Equal("tooltip", UixFeedbackStyles.TooltipClass);
        Assert.Equal("toast", UixFeedbackStyles.ToastClass);
        Assert.Equal("progress.track", UixFeedbackStyles.ProgressTrackClass);
        Assert.Equal("skeleton", UixFeedbackStyles.SkeletonClass);
        Assert.Equal("skeleton.shimmer", UixFeedbackStyles.ShimmerClass);
        Assert.Equal("divider", UixFeedbackStyles.DividerClass);
        Assert.Equal("popover", UixSelectionStyles.PopoverClass);
        Assert.Equal("menu", UixSelectionStyles.MenuClass);
        Assert.Equal("menu.context", UixSelectionStyles.ContextAreaClass);
        Assert.Equal("tabs.track", UixNavigationStyles.TabsTrackClass);
        Assert.Equal("tabs.thumb", UixNavigationStyles.TabsThumbClass);
        Assert.Equal("tabs.indicator", UixNavigationStyles.TabsIndicatorClass);
        Assert.Equal("modal.scrim", UixModalStyles.ScrimClass);
        Assert.Equal("label.muted", UixFormStyles.LabelMutedClass);
        Assert.Equal("label.danger", UixFormStyles.LabelDangerClass);
    }

    [Theory]
    [InlineData(UixFeedbackTone.Info, "progress.bar.info")]
    [InlineData(UixFeedbackTone.Success, "progress.bar.success")]
    [InlineData(UixFeedbackTone.Warning, "progress.bar.warning")]
    [InlineData(UixFeedbackTone.Danger, "progress.bar.danger")]
    public void ProgressBarClass_PerTone(UixFeedbackTone tone, string expected)
        => Assert.Equal(expected, UixFeedbackStyles.ProgressBarClass(tone));

    [Fact]
    public void ProgressBarClass_CoversEveryTone()
        => Assert.Equal(4, Enum.GetValues<UixFeedbackTone>().Select(UixFeedbackStyles.ProgressBarClass).Distinct().Count());

    [Fact]
    public void HelperClasses_Ten_InRegistrationOrder()
    {
        Assert.Equal(
            new[]
            {
                "tooltip", "toast", "progress.track", "progress.bar.info", "progress.bar.success", "progress.bar.warning",
                "progress.bar.danger", "skeleton", "skeleton.shimmer", "divider",
            },
            UixFeedbackStyles.HelperClasses);
        Assert.Equal(10, UixFeedbackStyles.HelperClasses.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void WindowPartClasses_Ten_InRegistrationOrder()
    {
        Assert.Equal(
            new[]
            {
                "gauge.flame", "gauge.fuel", "gauge.liquid", "gauge.liquid.rim", "gauge.liquid.level", "gauge.liquid.empty", "window.grip", "system.signal",
                "system.signal.lit", "drawer.toggle",
            },
            UixWindowPartStyles.AllClasses);
    }

    [Fact]
    public void EveryNewClass_Registered()
    {
        foreach (string name in NewLibraryClasses.Concat(NewVanillaClasses))
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
        }
    }

    [Fact]
    public void EveryNewClass_SurvivesResetToBuiltIns()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        foreach (string name in NewLibraryClasses.Concat(NewVanillaClasses))
        {
            UixStyleRegistry.Register(name, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        }
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in NewLibraryClasses.Concat(NewVanillaClasses))
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.NotEqual(0.1f, UixStyleRegistry.Resolve(name, theme).Normal.Opacity);
        }
    }

    // ---------- defaults = former helper values (every preset) ----------

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void ButtonClose_ResolvesToTheRecipe(string id)
    {
        UixTheme theme = Preset(id);
        Assert.Equal(UixCloseButtonStyles.Close(theme), UixStyleRegistry.Resolve("button.close", theme));
        Assert.Equal(UixCloseButtonStyles.Close(theme), UixCloseButtonStyles.Resolve(theme));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Tooltip_Toast_Track_Skeleton_EqualFormerHelpers(string id)
    {
        UixTheme theme = Preset(id);
        Assert.Equal(UixStateStyles.Uniform(UixFeedbackStyles.Tooltip(theme)), UixStyleRegistry.Resolve("tooltip", theme));
        Assert.Equal(UixFeedbackStyles.Tooltip(theme), UixFeedbackStyles.ResolvedTooltip(theme));
        Assert.Equal(UixStateStyles.Uniform(UixFeedbackStyles.Toast(theme)), UixStyleRegistry.Resolve("toast", theme));
        Assert.Equal(UixFeedbackStyles.Toast(theme), UixFeedbackStyles.ResolvedToast(theme));
        Assert.Equal(UixStateStyles.Uniform(UixFeedbackStyles.ProgressTrack(theme)), UixStyleRegistry.Resolve("progress.track", theme));
        Assert.Equal(UixFeedbackStyles.ProgressTrack(theme), UixFeedbackStyles.ResolvedProgressTrack(theme));
        Assert.Equal(UixStateStyles.Uniform(UixFeedbackStyles.Skeleton(theme)), UixStyleRegistry.Resolve("skeleton", theme));
        Assert.Equal(UixFeedbackStyles.Skeleton(theme), UixFeedbackStyles.ResolvedSkeleton(theme));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void ProgressBars_EqualFormerHelperPerTone(string id)
    {
        UixTheme theme = Preset(id);
        foreach (UixFeedbackTone tone in Enum.GetValues<UixFeedbackTone>())
        {
            UixStateStyles s = UixStyleRegistry.Resolve(UixFeedbackStyles.ProgressBarClass(tone), theme);
            Assert.Equal(UixStateStyles.Uniform(UixFeedbackStyles.ProgressBar(theme, tone)), s);
            Assert.Equal(UixFeedbackStyles.ProgressBar(theme, tone), UixFeedbackStyles.ResolvedProgressBar(theme, tone));
        }
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Shimmer_TextAt007_Divider_BorderAt07(string id)
    {
        UixTheme theme = Preset(id);
        UixColorTokens c = theme.Colors;
        Assert.Equal(c.Text.MultiplyAlpha(0.07f), UixFeedbackStyles.ShimmerColor(theme));
        Assert.Equal(UixFeedbackStyles.Shimmer(c), UixFeedbackStyles.ShimmerColor(theme));
        Assert.Equal(c.Border.MultiplyAlpha(0.7f), UixFeedbackStyles.DividerColor(theme));
        Assert.Equal(UixFeedbackStyles.Divider(c), UixFeedbackStyles.DividerColor(theme));
        AssertUniform(UixStyleRegistry.Resolve("skeleton.shimmer", theme));
        AssertUniform(UixStyleRegistry.Resolve("divider", theme));
        Assert.Equal(UixFeedbackStyles.ShimmerStyles(theme), UixStyleRegistry.Resolve("skeleton.shimmer", theme));
        Assert.Equal(UixFeedbackStyles.DividerStyles(theme), UixStyleRegistry.Resolve("divider", theme));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Popover_Menu_ContextArea_EqualFormerHelpers(string id)
    {
        UixTheme theme = Preset(id);
        Assert.Equal(UixStateStyles.Uniform(UixSelectionStyles.Popover(theme)), UixStyleRegistry.Resolve("popover", theme));
        Assert.Equal(UixSelectionStyles.Popover(theme), UixSelectionStyles.ResolvedPopover(theme));
        Assert.Equal(UixStateStyles.Uniform(UixSelectionStyles.StaticMenu(theme)), UixStyleRegistry.Resolve("menu", theme));
        Assert.Equal(UixSelectionStyles.StaticMenu(theme), UixSelectionStyles.ResolvedStaticMenu(theme));
        Assert.Equal(UixStateStyles.Uniform(UixSelectionStyles.ContextArea(theme)), UixStyleRegistry.Resolve("menu.context", theme));
        Assert.Equal(UixSelectionStyles.ContextArea(theme), UixSelectionStyles.ResolvedContextArea(theme));
        Assert.Equal(UixFeedbackStyles.Chip(theme, selected: false).Normal, UixSelectionStyles.ResolvedChip(theme));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void TabsTrack_Thumb_Indicator_EqualFormerHelpers(string id)
    {
        UixTheme theme = Preset(id);
        Assert.Equal(UixStateStyles.Uniform(UixNavigationStyles.Track(theme)), UixStyleRegistry.Resolve("tabs.track", theme));
        Assert.Equal(UixNavigationStyles.Track(theme), UixNavigationStyles.ResolvedTrack(theme));
        Assert.Equal(UixStateStyles.Uniform(UixNavigationStyles.Thumb(theme)), UixStyleRegistry.Resolve("tabs.thumb", theme));
        Assert.Equal(UixNavigationStyles.Thumb(theme), UixNavigationStyles.ResolvedThumb(theme));
        Assert.Equal(theme.Colors.Primary, UixNavigationStyles.IndicatorColor(theme));
        Assert.Equal(UixNavigationStyles.IndicatorStyles(theme), UixStyleRegistry.Resolve("tabs.indicator", theme));
        AssertUniform(UixStyleRegistry.Resolve("tabs.indicator", theme));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void ModalScrim_Overlay(string id)
    {
        UixTheme theme = Preset(id);
        Assert.Equal(theme.Colors.Overlay, UixModalStyles.ScrimColor(theme));
        Assert.Equal(UixModalStyles.Scrim(theme), UixStyleRegistry.Resolve("modal.scrim", theme));
        AssertUniform(UixModalStyles.Scrim(theme));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void LabelMuted_TextMuted_DisabledMuted_LabelDanger_ErrorText_DisabledHalf(string id)
    {
        UixTheme theme = Preset(id);
        UixStateStyles muted = UixStyleRegistry.Resolve("label.muted", theme);
        UixStateStyles danger = UixStyleRegistry.Resolve("label.danger", theme);
        Assert.Equal(theme.Colors.TextMuted, muted.Normal.TextColor);
        Assert.Equal(UixFormStyles.ErrorText(theme.Colors), danger.Normal.TextColor);
        Assert.Equal(theme.Colors.TextMuted, UixFormStyles.MutedTextColor(theme));
        foreach (UixStateStyles s in new[] { muted, danger })
        {
            Assert.Equal(s.Normal, s.Hover);
            Assert.Equal(s.Normal, s.Active);
        }
        // CO-04 (STYLE-GUIDE 4.4): muted text fades to .6, danger text keeps the element .5.
        Assert.Equal(muted.Normal with { Opacity = UixFormStyles.DisabledMutedOpacity }, muted.Disabled);
        Assert.Equal(0.6f, muted.Disabled.Opacity);
        Assert.Equal(danger.Normal with { Opacity = UixFormStyles.DisabledOpacity }, danger.Disabled);
        Assert.Equal(0.5f, danger.Disabled.Opacity);
        Assert.Equal(UixFormStyles.LabelMuted(theme), muted);
        Assert.Equal(UixFormStyles.LabelDanger(theme), danger);
    }

    [Theory]
    [InlineData(UixLabelTone.Default, "label")]
    [InlineData(UixLabelTone.Muted, "label.muted")]
    [InlineData(UixLabelTone.Danger, "label.danger")]
    public void LabelClassFor_Tone(UixLabelTone tone, string expected) => Assert.Equal(expected, UixFormStyles.LabelClassFor(tone));

    [Fact]
    public void NewFactories_NullTheme_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.ShimmerStyles(null!));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.DividerStyles(null!));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.FillOf("divider", null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.IndicatorStyles(null!));
        Assert.Throws<ArgumentNullException>(() => UixModalStyles.Scrim(null!));
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.LabelMuted(null!));
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.LabelDanger(null!));
    }

    // ---------- style document overrides reach the resolved accessors ----------

    [Fact]
    public void StyleDocument_OverridesTooltip_ResolvedTooltipChanges()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixVisual before = UixFeedbackStyles.ResolvedTooltip(theme);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "tooltip", "base": "tooltip", "states": { "normal": { "fill": "#203040" } } }
            """));
        UixVisual after = UixFeedbackStyles.ResolvedTooltip(theme);
        Assert.Equal(UixColor.FromHex("#203040"), after.FillFrom);
        Assert.NotEqual(before, after);
        Assert.Equal(before.Radius, after.Radius);
        Assert.Equal(before.BorderColor, after.BorderColor);
    }

    [Fact]
    public void StyleDocument_OverridesDivider_DividerColorChanges()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "divider", "base": "divider", "states": { "normal": { "fill": "#ff0000" } } }
            """));
        Assert.Equal(UixColor.FromHex("#ff0000"), UixFeedbackStyles.DividerColor(theme));
    }

    [Fact]
    public void StyleDocument_DividerOpacity_FoldedIntoTheColour()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "divider", "base": "divider", "states": { "normal": { "fill": "#ff0000", "opacity": 0.5 } } }
            """));
        Assert.Equal(UixColor.FromHex("#ff0000").MultiplyAlpha(0.5f), UixFeedbackStyles.DividerColor(theme));
    }

    [Fact]
    public void StyleDocument_OverridesModalScrim_And_LabelMuted()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "modal.scrim", "base": "modal.scrim", "states": { "normal": { "fill": "#10203080" } } }
            """));
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "label.muted", "base": "label.muted", "states": { "normal": { "text-color": "#123456" } } }
            """));
        Assert.Equal(UixColor.FromHex("#10203080"), UixModalStyles.ScrimColor(theme));
        Assert.Equal(UixColor.FromHex("#123456"), UixFormStyles.MutedTextColor(theme));
    }

    [Fact]
    public void StyleDocument_OverridesButtonClose()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "button.close", "base": "button.close", "states": { "hover": { "fill": "#334455" } } }
            """));
        UixStateStyles s = UixCloseButtonStyles.Resolve(theme);
        Assert.Equal(UixColor.FromHex("#334455"), s.Hover.FillFrom);
        Assert.Equal(theme.Colors.TextMuted, s.Normal.TextColor);
    }
}

/// <summary>Tier C window part classes (<see cref="UixWindowPartStyles"/>): defaults equal the former inline maths on every preset.</summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixWindowPartStylesTests : IDisposable
{
    public UixWindowPartStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    private static void NearColor(UixColor expected, UixColor actual)
    {
        Assert.True(Math.Abs(expected.R - actual.R) <= 1e-5f && Math.Abs(expected.G - actual.G) <= 1e-5f
                && Math.Abs(expected.B - actual.B) <= 1e-5f && Math.Abs(expected.A - actual.A) <= 1e-5f,
            $"expected {expected}, got {actual}");
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(0.35f, UixWindowPartStyles.FlameLowDangerMix);
        Assert.Equal(0.45f, UixWindowPartStyles.FlameOutAlpha);
        Assert.Equal(0.35f, UixWindowPartStyles.LiquidLevelAlpha);
        Assert.Equal(0.5f, UixWindowPartStyles.LiquidEmptyAlpha);
        Assert.Equal(0.55f, UixWindowPartStyles.GripRestAlpha);
        Assert.Equal(0.35f, UixWindowPartStyles.SignalOffAlpha);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Flame_FormerLerp(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixColorTokens c = theme.Colors;
        UixColor low = c.Warning.Mix(c.Danger, 0.35f);
        // Former UixMachineGaugeElements: value > 0.001 ? Lerp(low, warning, value) : muted x 0.45.
        Assert.Equal(c.TextMuted.MultiplyAlpha(0.45f), UixWindowPartStyles.FlameColor(theme, 0f));
        Assert.Equal(c.TextMuted.MultiplyAlpha(0.45f), UixWindowPartStyles.FlameColor(theme, 0.001f));
        Assert.Equal(c.TextMuted.MultiplyAlpha(0.45f), UixWindowPartStyles.FlameColor(theme, float.NaN));
        foreach (float v in new[] { 0.01f, 0.25f, 0.5f, 1f })
        {
            NearColor(UixColor.Lerp(low, c.Warning, v), UixWindowPartStyles.FlameColor(theme, v));
        }
        NearColor(c.Warning, UixWindowPartStyles.FlameColor(theme, 2f));
        UixStateStyles s = UixStyleRegistry.Resolve("gauge.flame", theme);
        Assert.Equal(UixWindowPartStyles.Flame(theme), s);
        Assert.Equal(low, s.Normal.TextColor);
        Assert.Equal(c.Warning, s.Active.TextColor);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Fuel_WarningToDanger_90deg_Round(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixVisual expected = new UixVisual { Radius = theme.Radii.Full }.WithGradient(theme.Colors.Warning, theme.Colors.Danger, 90f);
        UixStateStyles s = UixStyleRegistry.Resolve("gauge.fuel", theme);
        Assert.Equal(expected, s.Normal);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Liquid_IsThePanelLook_Rim_BorderLine(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixVisual panel = UixFeedbackStyles.Panel(theme).Normal;
        UixStateStyles well = UixStyleRegistry.Resolve("gauge.liquid", theme);
        Assert.Equal(UixStateStyles.Uniform(panel), well);
        Assert.Equal(UixWindowPartStyles.Liquid(theme), well);
        Assert.Equal(theme.Colors.Border.MultiplyAlpha(0.7f), well.Normal.BorderColor);
        Assert.Equal(1f, well.Normal.BorderWidth);
        Assert.Equal(theme.Radii.Md, well.Normal.Radius);

        Assert.Equal("gauge.liquid.rim", UixWindowPartStyles.LiquidRimClass);
        UixStateStyles rim = UixStyleRegistry.Resolve("gauge.liquid.rim", theme);
        Assert.Equal(UixWindowPartStyles.LiquidRim(theme), rim);
        // Former inline rim: { Radius md, BorderWidth 1, BorderColor border }, transparent fill.
        Assert.Equal(new UixVisual { Radius = theme.Radii.Md, BorderWidth = 1f, BorderColor = theme.Colors.Border }.WithFill(UixColor.Transparent),
            rim.Normal);
        Assert.Equal(rim.Normal, rim.Disabled);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void LevelLines_Grip_Signals_FormerColours(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixColorTokens c = theme.Colors;
        Assert.Equal(c.Text.MultiplyAlpha(0.35f), UixWindowPartStyles.ColorOf("gauge.liquid.level", theme));
        Assert.Equal(c.TextMuted.MultiplyAlpha(0.5f), UixWindowPartStyles.ColorOf("gauge.liquid.empty", theme));
        Assert.Equal(c.TextMuted.MultiplyAlpha(0.35f), UixWindowPartStyles.ColorOf("system.signal", theme));
        Assert.Equal(c.Danger, UixWindowPartStyles.ColorOf("system.signal.lit", theme));
        // Former SlotGridWindow: Lerp(muted x 0.55, text, h).
        foreach (float h in new[] { 0f, 0.3f, 1f })
        {
            NearColor(UixColor.Lerp(c.TextMuted.MultiplyAlpha(0.55f), c.Text, h), UixWindowPartStyles.GripColor(theme, h));
        }
        Assert.Equal(c.TextMuted.MultiplyAlpha(0.55f), UixWindowPartStyles.GripColor(theme, float.NaN));
        Assert.Equal(UixWindowPartStyles.Grip(theme), UixStyleRegistry.Resolve("window.grip", theme));
    }

    [Fact]
    public void Factories_NullTheme_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixWindowPartStyles.Flame(null!));
        Assert.Throws<ArgumentNullException>(() => UixWindowPartStyles.Fuel(null!));
        Assert.Throws<ArgumentNullException>(() => UixWindowPartStyles.Liquid(null!));
        Assert.Throws<ArgumentNullException>(() => UixWindowPartStyles.LiquidRim(null!));
        Assert.Throws<ArgumentNullException>(() => UixWindowPartStyles.Grip(null!));
        Assert.Throws<ArgumentNullException>(() => UixWindowPartStyles.DrawerToggle(null!));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void DrawerToggle_FormerLook_PressedDarkenedDown(string id)
    {
        // Audit ST-01: the stats-drawer toggle tab's look, now the drawer.toggle class.
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixColorTokens c = theme.Colors;
        Assert.Equal("drawer.toggle", UixWindowPartStyles.DrawerToggleClass);
        UixStateStyles s = UixStyleRegistry.Resolve("drawer.toggle", theme);
        Assert.Equal(UixWindowPartStyles.DrawerToggle(theme), s);

        Assert.Equal(c.Surface, s.Normal.FillFrom);
        Assert.Equal(c.Surface, s.Normal.FillTo);
        Assert.Equal(c.Border, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(c.TextMuted, s.Normal.TextColor);
        Assert.Equal(theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(0f, s.Normal.OffsetY);

        Assert.Equal(s.Normal.WithFill(c.SurfaceRaised) with { TextColor = c.Text }, s.Hover);
        Assert.Equal(c.SurfaceRaised, s.Hover.FillFrom);
        Assert.Equal(c.Text, s.Hover.TextColor);
        Assert.Equal(1f, s.Hover.BorderWidth);

        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);
        Assert.Equal(c.SurfaceRaised.Darken(0.2f), s.Active.FillFrom);
        Assert.Equal(c.SurfaceRaised.Darken(0.2f), s.Active.FillTo);
        Assert.Equal(c.Text, s.Active.TextColor);
        Assert.Equal(1f, s.Active.OffsetY);
        Assert.Equal(0f, s.Active.Elevation);
        Assert.NotEqual(s.Hover, s.Active);

        Assert.Equal(s.Normal with { Opacity = 0.5f }, s.Disabled);
    }

    [Fact]
    public void StyleDocument_OverridesDrawerToggle()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "drawer.toggle", "base": "drawer.toggle", "states": { "normal": { "fill": "#00ff00" } } }
            """));
        Assert.Equal(UixColor.FromHex("#00ff00"), UixStyleRegistry.Resolve("drawer.toggle", theme).Normal.FillFrom);
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(theme.Colors.Surface, UixStyleRegistry.Resolve("drawer.toggle", theme).Normal.FillFrom);
    }

    [Fact]
    public void StyleDocument_OverridesSignalLit()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "system.signal.lit", "base": "system.signal.lit", "states": { "normal": { "fill": "#00ff00" } } }
            """));
        Assert.Equal(UixColor.FromHex("#00ff00"), UixWindowPartStyles.ColorOf("system.signal.lit", theme));
    }
}

/// <summary>
/// <see cref="UixLabel"/> tone classes (CL-04) and <see cref="UixElement.HitSlop"/> (D27) on real elements without rendering (fake
/// client API). Mutates the global GUI scale, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixLabelToneAndHitSlopTests : IDisposable
{
    private readonly ICoreClientAPI capi = FakeClientApi.Create();
    private readonly float savedScale;

    public UixLabelToneAndHitSlopTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    private UixLabel NewLabel(UixLabelTone tone = UixLabelTone.Default, double x = 100, double y = 100, double w = 20, double h = 20)
    {
        ElementBounds bounds = ElementBounds.Fixed(x, y, w, h);
        var label = new UixLabel(capi, "x", bounds, tone: tone);
        bounds.ParentBounds = ElementBounds.Empty;
        bounds.CalcWorldBounds();
        return label;
    }

    // ---------- label tone ----------

    [Theory]
    [InlineData(UixLabelTone.Default, "label")]
    [InlineData(UixLabelTone.Muted, "label.muted")]
    [InlineData(UixLabelTone.Danger, "label.danger")]
    public void Constructor_ToneSelectsTheClass(UixLabelTone tone, string expected)
    {
        UixLabel label = NewLabel(tone);
        Assert.Equal(expected, label.StyleClass);
        Assert.Equal(tone, label.Tone);
    }

    [Fact]
    public void SettingTone_SwitchesBuiltInClass()
    {
        UixLabel label = NewLabel();
        label.Tone = UixLabelTone.Muted;
        Assert.Equal("label.muted", label.StyleClass);
        label.Tone = UixLabelTone.Danger;
        Assert.Equal("label.danger", label.StyleClass);
        label.Tone = UixLabelTone.Default;
        Assert.Equal("label", label.StyleClass);
    }

    [Fact]
    public void SettingTone_KeepsACustomClass()
    {
        UixLabel label = NewLabel();
        label.StyleClass = "my.label";
        label.Tone = UixLabelTone.Muted;
        Assert.Equal("my.label", label.StyleClass);
        Assert.Equal(UixLabelTone.Muted, label.Tone);
        label.Tone = UixLabelTone.Default;
        Assert.Equal("my.label", label.StyleClass);
    }

    [Fact]
    public void SettingTone_CustomClassOnMutedLabel_Kept()
    {
        UixLabel label = NewLabel(UixLabelTone.Muted);
        label.StyleClass = "my.label";
        label.Tone = UixLabelTone.Danger;
        Assert.Equal("my.label", label.StyleClass);
    }

    // ---------- HitSlop ----------

    [Fact]
    public void HitSlop_DefaultZero_HitIsBounds()
    {
        UixLabel e = NewLabel();
        Assert.Equal(0f, e.HitSlop);
        int x = (int)e.Bounds.absX, y = (int)e.Bounds.absY, w = (int)e.Bounds.OuterWidth, h = (int)e.Bounds.OuterHeight;
        Assert.True(e.IsPositionInside(x + w / 2, y + h / 2));
        Assert.False(e.IsPositionInside(x - 2, y + h / 2));
        Assert.False(e.IsPositionInside(x + w / 2, y - 2));
        Assert.False(e.IsPositionInside(x + w + 2, y + h / 2));
    }

    [Fact]
    public void HitSlop_GrowsTheHitOnEverySide_Scale1()
    {
        UixLabel e = NewLabel();
        e.HitSlop = 2f;
        int x = (int)e.Bounds.absX, y = (int)e.Bounds.absY, w = (int)e.Bounds.OuterWidth, h = (int)e.Bounds.OuterHeight;
        Assert.True(e.IsPositionInside(x - 2, y - 2));
        Assert.True(e.IsPositionInside(x + w + 1, y + h + 1));
        Assert.True(e.IsPositionInside(x - 2, y + h / 2));
        Assert.False(e.IsPositionInside(x - 3, y + h / 2));
        Assert.False(e.IsPositionInside(x + w / 2, y - 3));
        Assert.False(e.IsPositionInside(x + w + 2, y + h / 2));
        Assert.False(e.IsPositionInside(x + w / 2, y + h + 2));
    }

    [Fact]
    public void HitSlop_ScalesWithGuiScale()
    {
        RuntimeEnv.GUIScale = 2f;
        UixLabel e = NewLabel();
        e.HitSlop = 2f;
        int x = (int)e.Bounds.absX, y = (int)e.Bounds.absY, h = (int)e.Bounds.OuterHeight;
        Assert.True(e.IsPositionInside(x - 4, y + h / 2));
        Assert.False(e.IsPositionInside(x - 5, y + h / 2));
    }

    [Fact]
    public void HitSlop_HiddenElement_NoHit()
    {
        UixLabel e = NewLabel();
        e.HitSlop = 5f;
        e.Visible = false;
        int x = (int)e.Bounds.absX, y = (int)e.Bounds.absY, w = (int)e.Bounds.OuterWidth, h = (int)e.Bounds.OuterHeight;
        Assert.False(e.IsPositionInside(x + w / 2, y + h / 2));
        Assert.False(e.IsPositionInside(x - 3, y + h / 2));
    }

    [Fact]
    public void HitSlop_NegativeIgnored()
    {
        UixLabel e = NewLabel();
        e.HitSlop = -3f;
        int x = (int)e.Bounds.absX, y = (int)e.Bounds.absY, w = (int)e.Bounds.OuterWidth, h = (int)e.Bounds.OuterHeight;
        Assert.True(e.IsPositionInside(x + w / 2, y + h / 2));
        Assert.False(e.IsPositionInside(x - 2, y + h / 2));
    }
}

/// <summary>Wave 3 layout constants: named scrollbar lanes, loading gutter, drawer toggle slop, menu scrollbar inset, mod manager close.</summary>
public class UixWave3LayoutConstantTests
{
    [Fact]
    public void ScrollbarLanes()
    {
        Assert.Equal(14f, UixScrollbarStyles.FullLane);
        Assert.Equal(10f, UixScrollbarStyles.CompactLane);
    }

    [Fact]
    public void FullLaneLayouts_UseTheNamedLane()
    {
        Assert.Equal(UixScrollbarStyles.FullLane, UixCreativeInventoryLayout.ScrollbarWidth);
        Assert.Equal(UixScrollbarStyles.FullLane, UixCreativeToolDialogLayout.ScrollbarWidth);
        Assert.Equal(UixScrollbarStyles.FullLane, UixHandbookLayout.ScrollbarWidth);
        Assert.Equal(UixScrollbarStyles.FullLane, UixNpcDialogueLayout.ScrollbarWidth);
        Assert.Equal(UixScrollbarStyles.FullLane, UixSlotGridDialogLayout.ScrollbarWidth);
        Assert.Equal(UixScrollbarStyles.FullLane, UixSystemDialogLayout.ScrollbarWidth);
        Assert.Equal(UixScrollbarStyles.FullLane, UixTraderLayout.ScrollbarWidth);
    }

    [Fact]
    public void CompactLaneLayouts_UseTheNamedLane()
    {
        Assert.Equal(UixScrollbarStyles.CompactLane, UixChatLayout.ScrollbarWidth);
        Assert.Equal(UixScrollbarStyles.CompactLane, UixVanillaControlLayout.ListScrollbarWidth);
    }

    [Fact]
    public void LoadingScreen_Gutter12()
        => Assert.Equal(12f, UixLoadingScreenLayout.ScrollbarGutter);

    [Fact]
    public void StatsDrawer_ToggleHitSlop10_OutwardOnly_Makes24WideHit()
    {
        Assert.Equal(10f, UixCharacterStatsDrawerLayout.ToggleHitSlop);
        Assert.Equal(UixCloseButtonStyles.MinHit, UixCharacterStatsDrawerLayout.ToggleWidth + UixCharacterStatsDrawerLayout.ToggleHitSlop);
    }

    [Theory]
    [InlineData(100f, 50f, 14f, 48f, true, 1f, 100f, 50f, 24f, 48f)]
    [InlineData(100f, 50f, 14f, 48f, false, 1f, 90f, 50f, 24f, 48f)]
    [InlineData(200f, 100f, 28f, 96f, true, 2f, 200f, 100f, 48f, 96f)]
    [InlineData(200f, 100f, 28f, 96f, false, 2f, 180f, 100f, 48f, 96f)]
    [InlineData(100f, 50f, 14f, 48f, true, float.NaN, 100f, 50f, 24f, 48f)]
    [InlineData(100f, 50f, 14f, 48f, false, 0f, 90f, 50f, 24f, 48f)]
    public void StatsDrawer_ToggleHitRect_OuterSideOnly(float x, float y, float w, float h, bool outwardRight, float scale,
        float ex, float ey, float ew, float eh)
    {
        var tab = new UixRect(x, y, w, h);
        UixRect hit = UixCharacterStatsDrawerLayout.ToggleHitRect(tab, outwardRight, scale);
        Assert.Equal(new UixRect(ex, ey, ew, eh), hit);
        Assert.True(hit.Contains(tab));
        // Never over the host: the inner edge stays where the tab's inner edge is.
        if (outwardRight)
        {
            Assert.Equal(tab.X, hit.X);
        }
        else
        {
            Assert.Equal(tab.Right, hit.Right);
        }
    }

    [Fact]
    public void StatsDrawer_ToggleHitRect_OnTheRealToggleRect_Is24Wide()
    {
        UixRect tab = UixCharacterStatsDrawerLayout.ToggleRect(400f, 300f);
        Assert.Equal(UixCloseButtonStyles.MinHit, UixCharacterStatsDrawerLayout.ToggleHitRect(tab, true, 1f).Width);
    }

    [Fact]
    public void MenuScrollbarInset2_EqualsScrollViewEdgeInset()
    {
        Assert.Equal(2f, UixMenuMetrics.ScrollbarInset);
        Assert.Equal(UixScrollView.EdgeInset, UixMenuMetrics.ScrollbarInset);
        Assert.Equal(4f, UixMenuMetrics.ScrollbarWidth);
    }

    [Fact]
    public void ModManager_CompactClose20_Slop2_Makes24Hit()
    {
        Assert.Equal(20d, UixModManagerLayout.CloseButtonSize);
        Assert.Equal(2f, UixModManagerLayout.CloseHitSlop);
        Assert.Equal((double)UixCloseButtonStyles.CompactSize, UixModManagerLayout.CloseButtonSize);
        Assert.Equal(UixCloseButtonStyles.MinHit, (float)UixModManagerLayout.CloseButtonSize + 2f * UixModManagerLayout.CloseHitSlop);
    }
}

/// <summary>
/// <see cref="UixStyleRegistry.Generation"/> (bumped by every registry change) and <see cref="UixElement.ResolveStyles"/> rebuilding
/// when it changes, so a live element picks up a class re-registered under the same theme instance. Global state, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixStyleRegistryGenerationTests : IDisposable
{
    private const string Owner = "betteruixtests";
    private const string RetainedName = "betteruixtests:gen";
    private readonly ICoreClientAPI capi = FakeClientApi.Create();

    public UixStyleRegistryGenerationTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose()
    {
        UixStyleRegistry.RemoveRetained(Owner);
        UixStyleRegistry.ResetToBuiltIns();
    }

    private static UixStateStyles Marker(float opacity) => UixStateStyles.Uniform(new UixVisual { Opacity = opacity });

    [Fact]
    public void Register_BumpsGeneration()
    {
        int before = UixStyleRegistry.Generation;
        UixStyleRegistry.Register("betteruixtests.gen", _ => Marker(0.3f));
        Assert.True(UixStyleRegistry.Generation > before);
    }

    [Fact]
    public void RegisterDocument_BumpsGeneration()
    {
        int before = UixStyleRegistry.Generation;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "divider", "base": "divider", "states": { "normal": { "fill": "#ff0000" } } }
            """));
        Assert.True(UixStyleRegistry.Generation > before);
    }

    [Fact]
    public void ResetToBuiltIns_BumpsGeneration()
    {
        int before = UixStyleRegistry.Generation;
        UixStyleRegistry.ResetToBuiltIns();
        Assert.True(UixStyleRegistry.Generation > before);
    }

    [Fact]
    public void RegisterRetained_And_RemoveRetained_BumpGeneration()
    {
        int before = UixStyleRegistry.Generation;
        UixStyleRegistry.RegisterRetained(Owner, RetainedName, _ => Marker(0.2f));
        int afterRegister = UixStyleRegistry.Generation;
        Assert.True(afterRegister > before);
        Assert.Equal(1, UixStyleRegistry.RemoveRetained(Owner));
        Assert.True(UixStyleRegistry.Generation > afterRegister);
        Assert.False(UixStyleRegistry.TryGet(RetainedName, out _));
    }

    [Fact]
    public void RemoveRetained_NothingToRemove_LeavesGeneration()
    {
        int before = UixStyleRegistry.Generation;
        Assert.Equal(0, UixStyleRegistry.RemoveRetained(Owner));
        Assert.Equal(before, UixStyleRegistry.Generation);
    }

    [Fact]
    public void LiveElement_ReRegisteredClass_SameTheme_ReturnsNewStyles()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register("betteruixtests.live", _ => Marker(0.3f));
        var label = new UixLabel(capi, "x", ElementBounds.Fixed(0, 0, 10, 10)) { StyleClass = "betteruixtests.live" };
        Assert.Equal(0.3f, label.ResolveStyles(theme).Normal.Opacity);
        Assert.Same(label.ResolveStyles(theme), label.ResolveStyles(theme));

        UixStyleRegistry.Register("betteruixtests.live", _ => Marker(0.7f));
        Assert.Equal(0.7f, label.ResolveStyles(theme).Normal.Opacity);
    }

    [Fact]
    public void LiveElement_StyleDocumentOverride_ThenReset_Follows()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        var label = new UixLabel(capi, "x", ElementBounds.Fixed(0, 0, 10, 10), tone: UixLabelTone.Muted);
        Assert.Equal(theme.Colors.TextMuted, label.ResolveStyles(theme).Normal.TextColor);

        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "label.muted", "base": "label.muted", "states": { "normal": { "text-color": "#123456" } } }
            """));
        Assert.Equal(UixColor.FromHex("#123456"), label.ResolveStyles(theme).Normal.TextColor);

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(theme.Colors.TextMuted, label.ResolveStyles(theme).Normal.TextColor);
    }
}

/// <summary>Draw-path helpers of wave 3: cached progress bar class names and the scroll view track default.</summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixWave3DrawHelperTests : IDisposable
{
    public UixWave3DrawHelperTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    [Fact]
    public void ProgressBarClass_CachedInstancePerTone()
    {
        foreach (UixFeedbackTone tone in Enum.GetValues<UixFeedbackTone>())
        {
            string first = UixFeedbackStyles.ProgressBarClass(tone);
            Assert.Same(first, UixFeedbackStyles.ProgressBarClass(tone));
            Assert.Equal("progress.bar." + tone.ToString().ToLowerInvariant(), first);
        }
    }

    [Fact]
    public void ProgressBarClass_UnknownTone_FallsBackToTheName()
        => Assert.Equal("progress.bar.99", UixFeedbackStyles.ProgressBarClass((UixFeedbackTone)99));

    public static IEnumerable<object[]> PresetHovers()
        => UixThemePresets.Ids.SelectMany(id => new[] { 0f, 0.5f, 1f }.Select(h => new object[] { id, h }));

    /// <summary>The scroll view's track colour expression (<c>TrackColor(theme, 0f).MultiplyAlpha(h)</c>) is border at 25 % x hover.</summary>
    [Theory]
    [MemberData(nameof(PresetHovers))]
    public void ScrollViewTrack_BorderAt025TimesHover(string id, float h)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixColor actual = UixScrollbarStyles.TrackColor(theme, 0f).MultiplyAlpha(h);
        UixColor expected = theme.Colors.Border.MultiplyAlpha(0.25f * h);
        Assert.Equal(expected.R, actual.R, 5);
        Assert.Equal(expected.G, actual.G, 5);
        Assert.Equal(expected.B, actual.B, 5);
        Assert.Equal(expected.A, actual.A, 5);
    }

    /// <summary>Source guard: UixScrollView draws its track from the resting track colour faded by the hover (not the hover blend).</summary>
    [Fact]
    public void ScrollViewSource_UsesRestingTrackColourTimesHover()
    {
        string path = System.IO.Path.Combine(BetterUIX.Tests.Theme.MainMenuPlaygroundJsSyncTests.FindRepoRoot(),
            "BetterUIX.Controls", "Controls", "UixScrollView.cs");
        string src = System.Text.RegularExpressions.Regex.Replace(System.IO.File.ReadAllText(path), @"\s+", " ");
        Assert.Contains("UixScrollbarStyles.TrackColor(theme, 0f).MultiplyAlpha(h)", src);
        Assert.DoesNotContain("TrackColor(theme, h)", src);
    }
}
