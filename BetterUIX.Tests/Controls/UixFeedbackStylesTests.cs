using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixFeedbackStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    private static void AssertRgb(UixColor expected, UixColor actual)
    {
        Assert.Equal(expected.R, actual.R, 5);
        Assert.Equal(expected.G, actual.G, 5);
        Assert.Equal(expected.B, actual.B, 5);
    }

    // ---- class names -------------------------------------------------------------------------------

    [Theory]
    [InlineData(UixBadgeVariant.Primary, "badge.primary")]
    [InlineData(UixBadgeVariant.Secondary, "badge.secondary")]
    [InlineData(UixBadgeVariant.Outline, "badge.outline")]
    [InlineData(UixBadgeVariant.Info, "badge.info")]
    [InlineData(UixBadgeVariant.Success, "badge.success")]
    [InlineData(UixBadgeVariant.Warning, "badge.warning")]
    [InlineData(UixBadgeVariant.Danger, "badge.danger")]
    [InlineData(UixBadgeVariant.Count, "badge.count")]
    public void BadgeClass(UixBadgeVariant variant, string expected)
    {
        Assert.Equal(expected, UixFeedbackStyles.BadgeClass(variant));
    }

    [Theory]
    [InlineData(UixFeedbackTone.Info, false, "alert.info")]
    [InlineData(UixFeedbackTone.Success, false, "alert.success")]
    [InlineData(UixFeedbackTone.Warning, false, "alert.warning")]
    [InlineData(UixFeedbackTone.Danger, false, "alert.danger")]
    [InlineData(UixFeedbackTone.Info, true, "callout.info")]
    [InlineData(UixFeedbackTone.Danger, true, "callout.danger")]
    public void AlertClass(UixFeedbackTone tone, bool callout, string expected)
    {
        Assert.Equal(expected, UixFeedbackStyles.AlertClass(tone, callout));
    }

    [Fact]
    public void ClassConstants()
    {
        Assert.Equal("chip", UixFeedbackStyles.ChipClass);
        Assert.Equal("chip.selected", UixFeedbackStyles.ChipSelectedClass);
        Assert.Equal("panel", UixFeedbackStyles.PanelClass);
    }

    // ---- tone helpers ------------------------------------------------------------------------------

    [Fact]
    public void ToneColor_InfoUsesPrimary()
    {
        Assert.Equal(C.Primary, UixFeedbackStyles.ToneColor(C, UixFeedbackTone.Info));
        Assert.Equal(C.Success, UixFeedbackStyles.ToneColor(C, UixFeedbackTone.Success));
        Assert.Equal(C.Warning, UixFeedbackStyles.ToneColor(C, UixFeedbackTone.Warning));
        Assert.Equal(C.Danger, UixFeedbackStyles.ToneColor(C, UixFeedbackTone.Danger));
    }

    [Theory]
    [InlineData(UixFeedbackTone.Info, UixIcon.Info)]
    [InlineData(UixFeedbackTone.Success, UixIcon.CheckCircle)]
    [InlineData(UixFeedbackTone.Warning, UixIcon.AlertTriangle)]
    [InlineData(UixFeedbackTone.Danger, UixIcon.XCircle)]
    public void ToneIcon(UixFeedbackTone tone, UixIcon expected)
    {
        Assert.Equal(expected, UixFeedbackStyles.ToneIcon(tone));
    }

    [Fact]
    public void ToneIconAndTextColours_MixedTowardsWhite()
    {
        foreach (UixFeedbackTone tone in Enum.GetValues<UixFeedbackTone>())
        {
            UixColor t = UixFeedbackStyles.ToneColor(C, tone);
            Assert.Equal(t.Lighten(0.25f), UixFeedbackStyles.ToneIconColor(C, tone));
            Assert.Equal(t.Lighten(0.35f), UixFeedbackStyles.ToneTextColor(C, tone));
            Assert.Equal(t.R + (1f - t.R) * 0.25f, UixFeedbackStyles.ToneIconColor(C, tone).R, 4);
        }
    }

    [Fact]
    public void Fade_MultipliesAlphaClamped()
    {
        var c = new UixColor(0.2f, 0.4f, 0.6f, 0.8f);
        Assert.Equal(c with { A = 0.4f }, UixFeedbackStyles.Fade(c, 0.5f));
        Assert.Equal(c, UixFeedbackStyles.Fade(c, 2f));
        Assert.Equal(c with { A = 0f }, UixFeedbackStyles.Fade(c, -1f));
    }

    [Theory]
    [InlineData(UixChipSize.Md, 26f)]
    [InlineData(UixChipSize.Sm, 22f)]
    public void ChipHeight(UixChipSize size, float expected)
    {
        Assert.Equal(expected, UixFeedbackStyles.ChipHeight(size));
    }

    [Fact]
    public void ChipPadding()
    {
        Assert.Equal((10f, 10f), UixFeedbackStyles.ChipPadding(UixChipSize.Md, Theme));   // space 2.5 at base 4
        Assert.Equal((8f, 4f), UixFeedbackStyles.ChipPadding(UixChipSize.Sm, Theme));
        UixTheme t = Theme with { Spacing = new UixSpacing { Base = 6f } };
        Assert.Equal((15f, 15f), UixFeedbackStyles.ChipPadding(UixChipSize.Md, t));
    }

    // ---- badge -------------------------------------------------------------------------------------

    public static IEnumerable<object[]> TintedBadges() => new[]
    {
        new object[] { UixBadgeVariant.Info, UixFeedbackTone.Info },
        new object[] { UixBadgeVariant.Success, UixFeedbackTone.Success },
        new object[] { UixBadgeVariant.Warning, UixFeedbackTone.Warning },
        new object[] { UixBadgeVariant.Danger, UixFeedbackTone.Danger },
    };

    [Theory]
    [MemberData(nameof(TintedBadges))]
    public void Badge_Tinted_Fill18PercentBorder45Percent(UixBadgeVariant variant, UixFeedbackTone tone)
    {
        UixColor t = UixFeedbackStyles.ToneColor(C, tone);
        UixVisual v = UixFeedbackStyles.Badge(variant, Theme).Normal;
        AssertRgb(t, v.FillFrom);
        Assert.Equal(t.A * 0.18f, v.FillFrom.A, 5);
        Assert.Equal(v.FillFrom, v.FillTo);
        AssertRgb(t, v.BorderColor);
        Assert.Equal(t.A * 0.45f, v.BorderColor.A, 5);
        Assert.Equal(1f, v.BorderWidth);
        Assert.Equal(UixFeedbackStyles.ToneTextColor(C, tone), v.TextColor);
        Assert.Equal(Theme.Radii.Full, v.Radius);
    }

    [Fact]
    public void Badge_Primary()
    {
        UixVisual v = UixFeedbackStyles.Badge(UixBadgeVariant.Primary, Theme).Normal;
        Assert.Equal(C.Primary, v.FillFrom);
        Assert.Equal(C.Primary, v.FillTo);
        Assert.Equal(C.OnPrimary, v.TextColor);
        Assert.Equal(UixColor.Transparent, v.BorderColor);
        Assert.Equal(Theme.Radii.Full, v.Radius);
    }

    [Fact]
    public void Badge_Secondary()
    {
        UixVisual v = UixFeedbackStyles.Badge(UixBadgeVariant.Secondary, Theme).Normal;
        Assert.Equal(C.Secondary, v.FillFrom);
        Assert.Equal(C.OnSecondary, v.TextColor);
        Assert.Equal(C.Border.MultiplyAlpha(0.6f), v.BorderColor);
        Assert.Equal(1f, v.BorderWidth);
    }

    [Fact]
    public void Badge_Outline()
    {
        UixVisual v = UixFeedbackStyles.Badge(UixBadgeVariant.Outline, Theme).Normal;
        Assert.Equal(UixColor.Transparent, v.FillFrom);
        Assert.Equal(C.Text, v.TextColor);
        Assert.Equal(C.Border, v.BorderColor);
        Assert.Equal(1f, v.BorderWidth);
    }

    [Fact]
    public void Badge_Count_NeutralPillNoBorder()
    {
        // CO-06 (STYLE-GUIDE 4.1 / 10.1): the count badge is the neutral count pill, danger is reserved.
        UixVisual v = UixFeedbackStyles.Badge(UixBadgeVariant.Count, Theme).Normal;
        Assert.Equal(C.SurfaceRaised, v.FillFrom);
        Assert.Equal(C.SurfaceRaised, v.FillTo);
        Assert.Equal(C.TextMuted, v.TextColor);
        Assert.Equal(0f, v.BorderWidth);
    }

    [Fact]
    public void CountBadge_Metrics_MatchNavigationCountPill()
    {
        Assert.Equal(18f, UixFeedbackStyles.CountBadgeHeight);
        Assert.Equal(6f, UixFeedbackStyles.CountBadgePaddingX);
        Assert.Equal(20f, UixFeedbackStyles.CountBadgeMinWidth);
        Assert.Equal(UixNavigationStyles.CountHeight, UixFeedbackStyles.CountBadgeHeight);
        Assert.Equal(UixNavigationStyles.CountPaddingX, UixFeedbackStyles.CountBadgePaddingX);
        Assert.Equal(UixNavigationStyles.CountMinWidth, UixFeedbackStyles.CountBadgeMinWidth);
    }

    [Theory]
    [MemberData(nameof(AllBadgeVariants))]
    public void Badge_UniformExceptDisabledHalfOpacity(UixBadgeVariant variant)
    {
        UixStateStyles s = UixFeedbackStyles.Badge(variant, Theme);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal with { Opacity = UixSelectionStyles.DisabledOpacity }, s.Disabled);
        Assert.Equal(0.5f, s.Disabled.Opacity);
    }

    public static IEnumerable<object[]> AllBadgeVariants()
        => Enum.GetValues<UixBadgeVariant>().Select(v => new object[] { v });

    // ---- chip --------------------------------------------------------------------------------------

    [Fact]
    public void Chip_Normal_IsSelectionChipWithLightenedHoverBorder()
    {
        UixStateStyles s = UixFeedbackStyles.Chip(Theme, selected: false);
        UixVisual baseChip = UixSelectionStyles.Chip(Theme);
        Assert.Equal(baseChip, s.Normal);
        Assert.Equal(baseChip with { BorderColor = UixColor.Lerp(baseChip.BorderColor, UixColor.White, 0.3f) }, s.Hover);
        Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active); // ST-01
        Assert.Equal(s.Normal with { Opacity = 0.5f }, s.Disabled);
    }

    [Fact]
    public void Chip_Selected_PrimaryTinted()
    {
        UixStateStyles s = UixFeedbackStyles.Chip(Theme, selected: true);
        UixColor fill = UixColor.Lerp(C.SurfaceRaised, C.Primary, 0.22f);
        UixColor border = UixColor.Lerp(C.Border, C.Primary, 0.6f);
        Assert.Equal(fill, s.Normal.FillFrom);
        Assert.Equal(fill, s.Normal.FillTo);
        Assert.Equal(border, s.Normal.BorderColor);
        Assert.Equal(UixColor.Lerp(border, UixColor.White, 0.3f), s.Hover.BorderColor);
        Assert.Equal(fill, s.Hover.FillFrom);
        Assert.Equal(Theme.Radii.Full, s.Normal.Radius);
        Assert.Equal(0.5f, s.Disabled.Opacity);
        Assert.Equal(fill, s.Disabled.FillFrom);
    }

    [Fact]
    public void Chip_SelectedDiffersFromNormal()
    {
        Assert.NotEqual(UixFeedbackStyles.Chip(Theme, false).Normal, UixFeedbackStyles.Chip(Theme, true).Normal);
    }

    // ---- alert / callout ---------------------------------------------------------------------------

    [Theory]
    [InlineData(UixFeedbackTone.Info)]
    [InlineData(UixFeedbackTone.Success)]
    [InlineData(UixFeedbackTone.Warning)]
    [InlineData(UixFeedbackTone.Danger)]
    public void Alert_TintedBoxWithBorder(UixFeedbackTone tone)
    {
        UixColor t = UixFeedbackStyles.ToneColor(C, tone);
        UixStateStyles s = UixFeedbackStyles.Alert(tone, callout: false, Theme);
        UixVisual v = s.Normal;
        Assert.Equal(UixColor.Lerp(C.Surface, t, 0.11f), v.FillFrom);
        Assert.Equal(v.FillFrom, v.FillTo);
        Assert.Equal(1f, v.BorderWidth);
        AssertRgb(t, v.BorderColor);
        Assert.Equal(t.A * 0.45f, v.BorderColor.A, 5);
        Assert.Equal(C.Text, v.TextColor);
        Assert.Equal(Theme.Radii.Md, v.Radius);
        Assert.Equal(UixStateStyles.Uniform(v), s);
    }

    [Theory]
    [InlineData(UixFeedbackTone.Info)]
    [InlineData(UixFeedbackTone.Success)]
    [InlineData(UixFeedbackTone.Warning)]
    [InlineData(UixFeedbackTone.Danger)]
    public void Callout_WashWithoutBorder(UixFeedbackTone tone)
    {
        UixColor t = UixFeedbackStyles.ToneColor(C, tone);
        UixStateStyles s = UixFeedbackStyles.Alert(tone, callout: true, Theme);
        UixVisual v = s.Normal;
        AssertRgb(t, v.FillFrom);
        Assert.Equal(t.A * 0.07f, v.FillFrom.A, 5);
        Assert.Equal(0f, v.BorderWidth);
        Assert.Equal(C.Text, v.TextColor);
        Assert.Equal(Theme.Radii.Md, v.Radius);
        Assert.Equal(UixStateStyles.Uniform(v), s);
        Assert.NotEqual(UixFeedbackStyles.Alert(tone, false, Theme).Normal, v);
    }

    // ---- panel and misc visuals --------------------------------------------------------------------

    [Fact]
    public void Panel_FlatRaisedSurface55Border70()
    {
        UixStateStyles s = UixFeedbackStyles.Panel(Theme);
        UixVisual v = s.Normal;
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(0.55f), v.FillFrom);
        Assert.Equal(v.FillFrom, v.FillTo);
        Assert.Equal(C.Border.MultiplyAlpha(0.7f), v.BorderColor);
        Assert.Equal(1f, v.BorderWidth);
        Assert.Equal(Theme.Radii.Md, v.Radius);
        Assert.Equal(C.Text, v.TextColor);
        Assert.Equal(0f, v.Elevation);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(0.5f, s.Disabled.Opacity);
    }

    [Fact]
    public void ProgressTrackAndBar()
    {
        UixVisual track = UixFeedbackStyles.ProgressTrack(Theme);
        Assert.Equal(C.SurfaceRaised, track.FillFrom);
        Assert.Equal(Theme.Radii.Full, track.Radius);
        UixVisual bar = UixFeedbackStyles.ProgressBar(Theme, UixFeedbackTone.Success);
        Assert.Equal(C.Success.Lighten(0.10f), bar.FillFrom);
        Assert.Equal(C.Success.Darken(0.06f), bar.FillTo);
        Assert.Equal(Theme.Radii.Full, bar.Radius);
    }

    [Fact]
    public void SkeletonShimmerTooltipToastDivider()
    {
        UixVisual sk = UixFeedbackStyles.Skeleton(Theme);
        Assert.Equal(C.SurfaceRaised, sk.FillFrom);
        Assert.Equal(Theme.Radii.Sm, sk.Radius);
        Assert.Equal(C.Text.MultiplyAlpha(0.07f), UixFeedbackStyles.Shimmer(C));
        UixVisual tip = UixFeedbackStyles.Tooltip(Theme);
        Assert.Equal(2f, tip.Elevation);
        Assert.Equal(Theme.Radii.Sm, tip.Radius);
        Assert.Equal(C.Border, tip.BorderColor);
        Assert.Equal(C.SurfaceRaised, tip.FillFrom);
        Assert.Equal(UixSelectionStyles.RaisedSurface(Theme, Theme.Radii.Lg, 3f), UixFeedbackStyles.Toast(Theme));
        Assert.Equal(C.Border.MultiplyAlpha(0.7f), UixFeedbackStyles.Divider(C));
    }

    [Fact]
    public void NullArgumentsThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.Badge(UixBadgeVariant.Primary, null!));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.Chip(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.Alert(UixFeedbackTone.Info, false, null!));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.Panel(null!));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.ToneColor(null!, UixFeedbackTone.Info));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.ChipPadding(UixChipSize.Md, null!));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.ProgressTrack(null!));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.ProgressBar(null!, UixFeedbackTone.Info));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.Skeleton(null!));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.Shimmer(null!));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.Tooltip(null!));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.Toast(null!));
        Assert.Throws<ArgumentNullException>(() => UixFeedbackStyles.Divider(null!));
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixFeedbackStyleRegistryTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public UixFeedbackStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> BadgeVariants()
        => Enum.GetValues<UixBadgeVariant>().Select(v => new object[] { v });

    public static IEnumerable<object[]> AlertClasses()
        => Enum.GetValues<UixFeedbackTone>().SelectMany(t => new[] { new object[] { t, false }, new object[] { t, true } });

    [Theory]
    [MemberData(nameof(BadgeVariants))]
    public void Badge_ResolvesToFactory(UixBadgeVariant variant)
    {
        string name = UixFeedbackStyles.BadgeClass(variant);
        Assert.True(UixStyleRegistry.TryGet(name, out _));
        Assert.Equal(UixFeedbackStyles.Badge(variant, Theme), UixStyleRegistry.Resolve(name, Theme));
    }

    [Theory]
    [MemberData(nameof(AlertClasses))]
    public void AlertAndCallout_ResolveToFactory(UixFeedbackTone tone, bool callout)
    {
        string name = UixFeedbackStyles.AlertClass(tone, callout);
        Assert.True(UixStyleRegistry.TryGet(name, out _));
        Assert.Equal(UixFeedbackStyles.Alert(tone, callout, Theme), UixStyleRegistry.Resolve(name, Theme));
    }

    [Fact]
    public void ChipAndPanel_ResolveToFactory()
    {
        Assert.Equal(UixFeedbackStyles.Chip(Theme, selected: false), UixStyleRegistry.Resolve("chip", Theme));
        Assert.Equal(UixFeedbackStyles.Chip(Theme, selected: true), UixStyleRegistry.Resolve("chip.selected", Theme));
        Assert.Equal(UixFeedbackStyles.Panel(Theme), UixStyleRegistry.Resolve("panel", Theme));
    }

    [Theory]
    [InlineData("BADGE.Info")]
    [InlineData("Alert.Warning")]
    [InlineData("CALLOUT.danger")]
    [InlineData("Chip.Selected")]
    [InlineData("PANEL")]
    public void NewClasses_CaseInsensitive(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out _));
    }

    [Fact]
    public void NewClasses_SurviveResetToBuiltIns()
    {
        UixStyleRegistry.Register("panel", _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(UixFeedbackStyles.Panel(Theme), UixStyleRegistry.Resolve("panel", Theme));
    }
}
