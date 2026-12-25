using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixMenuMetricsTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    [Fact]
    public void SpacingDerived_DefaultTheme()
    {
        Assert.Equal(4f, UixMenuMetrics.Padding(Theme));
        Assert.Equal(5f, UixMenuMetrics.Inset(Theme));
        Assert.Equal(32f, UixMenuMetrics.ItemHeight(Theme));
        Assert.Equal(8f, UixMenuMetrics.ItemPaddingX(Theme));
        Assert.Equal(8f, UixMenuMetrics.ItemGap(Theme));
        Assert.Equal(16f, UixMenuMetrics.ShortcutPadding(Theme));
        Assert.Equal(4f, UixMenuMetrics.SeparatorMargin(Theme));
        Assert.Equal(9f, UixMenuMetrics.SeparatorHeight(Theme));
        Assert.Equal(6f, UixMenuMetrics.HeaderPaddingTop(Theme));
        Assert.Equal(4f, UixMenuMetrics.HeaderPaddingBottom(Theme));
    }

    [Fact]
    public void SpacingDerived_FollowsBase()
    {
        UixTheme t = Theme with { Spacing = new UixSpacing { Base = 5f } };
        Assert.Equal(6f, UixMenuMetrics.Inset(t));
        Assert.Equal(40f, UixMenuMetrics.ItemHeight(t));
        Assert.Equal(11f, UixMenuMetrics.SeparatorHeight(t));
        Assert.Equal(7.5f, UixMenuMetrics.HeaderPaddingTop(t));
    }

    [Fact]
    public void FixedMetrics()
    {
        Assert.Equal(1f, UixMenuMetrics.Border);
        Assert.Equal(180f, UixMenuMetrics.MinWidth);
        Assert.Equal(340f, UixMenuMetrics.MaxWidth);
        Assert.Equal(22f, UixMenuMetrics.ChipHeight);
    }

    [Fact]
    public void NullThemeThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixMenuMetrics.Padding(null!));
        Assert.Throws<ArgumentNullException>(() => UixMenuMetrics.ItemHeight(null!));
        Assert.Throws<ArgumentNullException>(() => UixMenuMetrics.SeparatorHeight(null!));
    }
}

public class UixSelectionStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    [Fact]
    public void Nav_TextColourAndHalfOpacityWhenDisabled()
    {
        UixStateStyles s = UixSelectionStyles.Nav(Theme);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(1f, s.Normal.Opacity);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(0.5f, s.Disabled.Opacity);
        Assert.Equal(C.Text, s.Disabled.TextColor);
    }

    [Fact]
    public void Popover_RaisedGradientElevation3RadiusMd()
    {
        UixVisual v = UixSelectionStyles.Popover(Theme);
        Assert.Equal(3f, v.Elevation);
        Assert.Equal(Theme.Radii.Md, v.Radius);
        Assert.Equal(1f, v.BorderWidth);
        Assert.Equal(C.Border, v.BorderColor);
        Assert.Equal(C.Text, v.TextColor);
        Assert.Equal(C.SurfaceRaised.Lighten(0.02f), v.FillFrom);
        Assert.Equal(C.SurfaceRaised, v.FillTo);
    }

    [Fact]
    public void StaticMenu_Elevation2()
    {
        UixVisual v = UixSelectionStyles.StaticMenu(Theme);
        Assert.Equal(2f, v.Elevation);
        Assert.Equal(Theme.Radii.Md, v.Radius);
    }

    [Fact]
    public void ItemHighlight_PlainIsLightenedRaisedSurface_DangerIs18Percent()
    {
        Assert.Equal(0.15f, UixSelectionStyles.ItemHoverLighten);
        Assert.Equal(C.SurfaceRaised.Mix(UixColor.White, 0.15f), UixSelectionStyles.ItemHighlight(C, danger: false));
        UixColor d = UixSelectionStyles.ItemHighlight(C, danger: true);
        Assert.Equal(C.Danger.R, d.R);
        Assert.Equal(C.Danger.G, d.G);
        Assert.Equal(C.Danger.B, d.B);
        Assert.Equal(0.18f, d.A, 5);
    }

    [Fact]
    public void ItemText_DangerMixed15PercentToWhite()
    {
        Assert.Equal(C.Text, UixSelectionStyles.ItemText(C, danger: false));
        UixColor t = UixSelectionStyles.ItemText(C, danger: true);
        Assert.Equal(C.Danger.R + (1f - C.Danger.R) * 0.15f, t.R, 5);
        Assert.Equal(C.Danger.G + (1f - C.Danger.G) * 0.15f, t.G, 5);
        Assert.Equal(C.Danger.A, t.A);
    }

    [Fact]
    public void ItemIcon_MutedOrDangerText()
    {
        Assert.Equal(C.TextMuted, UixSelectionStyles.ItemIcon(C, danger: false));
        Assert.Equal(UixSelectionStyles.ItemText(C, danger: true), UixSelectionStyles.ItemIcon(C, danger: true));
    }

    [Fact]
    public void ChipRemoveHover_Text15Percent()
    {
        UixColor c = UixSelectionStyles.ChipRemoveHover(C);
        Assert.Equal(C.Text with { A = 0 }, c with { A = 0 });
        Assert.Equal(0.15f, c.A, 5);
    }

    [Fact]
    public void Chip_SolidRaisedFullyRounded()
    {
        UixVisual v = UixSelectionStyles.Chip(Theme);
        Assert.Equal(Theme.Radii.Full, v.Radius);
        Assert.Equal(C.SurfaceRaised, v.FillFrom);
        Assert.Equal(C.SurfaceRaised, v.FillTo);
        Assert.Equal(1f, v.BorderWidth);
    }

    [Fact]
    public void ContextArea_FaintWash()
    {
        UixVisual v = UixSelectionStyles.ContextArea(Theme);
        Assert.Equal(0.15f, v.FillFrom.A, 5);
        Assert.Equal(C.TextMuted, v.TextColor);
        Assert.Equal(Theme.Radii.Md, v.Radius);
    }

    [Fact]
    public void NullArgumentsThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UixSelectionStyles.Nav(null!));
        Assert.Throws<ArgumentNullException>(() => UixSelectionStyles.Popover(null!));
        Assert.Throws<ArgumentNullException>(() => UixSelectionStyles.ItemHighlight(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixSelectionStyles.ItemText(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixSelectionStyles.Chip(null!));
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixNavStyleRegistryTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public UixNavStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    [Fact]
    public void NavBuiltInResolvesViaRegistry()
    {
        Assert.Equal("nav", UixSelectionStyles.NavClass);
        Assert.True(UixStyleRegistry.TryGet("nav", out _));
        Assert.Equal(UixSelectionStyles.Nav(Theme), UixStyleRegistry.Resolve("nav", Theme));
        Assert.Equal(UixSelectionStyles.Nav(Theme), UixStyleRegistry.Resolve("NAV", Theme));
    }

    [Fact]
    public void NavSurvivesReset()
    {
        UixStyleRegistry.Register("nav", _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(UixSelectionStyles.Nav(Theme), UixStyleRegistry.Resolve("nav", Theme));
    }
}

public class UixNavigationStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    [Theory]
    [InlineData(UixTabsVariant.Underline, 40f, 4f, 4f)]
    [InlineData(UixTabsVariant.Pill, 32f, 0f, 6f)]
    [InlineData(UixTabsVariant.Vertical, 36f, 2f, 6f)]
    public void TabMetrics(UixTabsVariant variant, float height, float gap, float radius)
    {
        Assert.Equal(height, UixNavigationStyles.TabHeight(variant, Theme));
        Assert.Equal(gap, UixNavigationStyles.TabGap(variant, Theme));
        Assert.Equal(radius, UixNavigationStyles.TabRadius(variant, Theme));
    }

    [Fact]
    public void SpacingDerived_DefaultTheme()
    {
        Assert.Equal(12f, UixNavigationStyles.TabPaddingX(Theme));
        Assert.Equal(8f, UixNavigationStyles.TabContentGap(Theme));
        Assert.Equal(8f, UixNavigationStyles.VerticalListPaddingRight(Theme));
        Assert.Equal(28f, UixNavigationStyles.SegmentHeight(Theme));
        Assert.Equal(12f, UixNavigationStyles.SegmentPaddingX(Theme));
        Assert.Equal(12f, UixNavigationStyles.AccordionPaddingY(Theme));
        Assert.Equal(16f, UixNavigationStyles.AccordionPaddingX(Theme));
        Assert.Equal(28f, UixNavigationStyles.PageButtonSize(Theme));
        Assert.Equal(36f, UixNavigationStyles.PageEllipsisWidth(Theme));
        Assert.Equal(4f, UixNavigationStyles.PageGap(Theme));
        Assert.Equal(8f, UixNavigationStyles.StepGap(Theme));
    }

    [Fact]
    public void SpacingDerived_FollowsBase()
    {
        UixTheme t = Theme with { Spacing = new UixSpacing { Base = 5f } };
        Assert.Equal(50f, UixNavigationStyles.TabHeight(UixTabsVariant.Underline, t));
        Assert.Equal(5f, UixNavigationStyles.TabGap(UixTabsVariant.Underline, t));
        Assert.Equal(2f, UixNavigationStyles.TabGap(UixTabsVariant.Vertical, t)); // fixed 2px
        Assert.Equal(35f, UixNavigationStyles.SegmentHeight(t));
        Assert.Equal(45f, UixNavigationStyles.PageEllipsisWidth(t));
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(4f, UixNavigationStyles.TrackInset);
        Assert.Equal(2f, UixNavigationStyles.IndicatorThickness);
        Assert.Equal(30f, UixNavigationStyles.StepDotSize);
    }

    [Fact]
    public void HoverFill_RaisedSurfaceAtHalf()
    {
        UixColor c = UixNavigationStyles.HoverFill(C);
        Assert.Equal(C.SurfaceRaised with { A = 0 }, c with { A = 0 });
        Assert.Equal(0.5f, c.A, 5);
    }

    [Fact]
    public void TrackFillAndBorder_At70Percent()
    {
        UixColor fill = UixNavigationStyles.TrackFill(C);
        Assert.Equal(C.Background with { A = 0 }, fill with { A = 0 });
        Assert.Equal(C.Background.A * 0.7f, fill.A, 5);
        UixColor border = UixNavigationStyles.TrackBorderColor(C);
        Assert.Equal(C.Border with { A = 0 }, border with { A = 0 });
        Assert.Equal(C.Border.A * 0.7f, border.A, 5);
    }

    [Fact]
    public void Track_ConcentricRadiusAndSolidFill()
    {
        Assert.Equal(9f, UixNavigationStyles.TrackRadius(Theme));
        UixVisual v = UixNavigationStyles.Track(Theme);
        Assert.Equal(9f, v.Radius);
        Assert.Equal(1f, v.BorderWidth);
        Assert.Equal(UixNavigationStyles.TrackFill(C), v.FillFrom);
        Assert.Equal(UixNavigationStyles.TrackFill(C), v.FillTo);
        Assert.Equal(UixNavigationStyles.TrackBorderColor(C), v.BorderColor);
    }

    [Fact]
    public void Thumb_RaisedSurfaceElevation1()
    {
        UixVisual v = UixNavigationStyles.Thumb(Theme);
        Assert.Equal(1f, v.Elevation);
        Assert.Equal(Theme.Radii.Md, v.Radius);
        Assert.Equal(UixSelectionStyles.RaisedSurface(Theme, Theme.Radii.Md, 1f), v);
    }

    [Fact]
    public void CurrentPage_FocusRingBorderAndPrimaryWash()
    {
        UixStateStyles outline = UixButtonStyles.For(UixButtonVariant.Outline, Theme);
        UixStateStyles s = UixNavigationStyles.CurrentPage(Theme);
        Assert.Equal(C.FocusRing, s.Normal.BorderColor);
        Assert.Equal(C.FocusRing, s.Hover.BorderColor);
        Assert.Equal(C.Primary with { A = 0 }, s.Normal.FillFrom with { A = 0 });
        Assert.Equal(0.14f, s.Normal.FillFrom.A, 5);
        Assert.Equal(s.Normal.FillFrom, s.Normal.FillTo);
        Assert.Equal(outline.Active, s.Active);
        Assert.Equal(outline.Disabled, s.Disabled);
    }

    [Fact]
    public void StepHalo_PrimaryAt25Percent()
    {
        UixColor c = UixNavigationStyles.StepHaloColor(C);
        Assert.Equal(C.Primary with { A = 0 }, c with { A = 0 });
        Assert.Equal(0.25f, c.A, 5);
    }

    [Fact]
    public void NullArgumentsThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.TabHeight(UixTabsVariant.Pill, null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.TabRadius(UixTabsVariant.Pill, null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.HoverFill(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.TrackFill(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.Track(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.Thumb(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.CurrentPage(null!));
        Assert.Throws<ArgumentNullException>(() => UixNavigationStyles.StepHaloColor(null!));
    }
}

public class UixSelectionModelsTests
{
    [Fact]
    public void Action_Defaults()
    {
        UixMenuItem i = UixMenuItem.Action("Cut");
        Assert.Equal(UixMenuItemKind.Action, i.Kind);
        Assert.Equal("Cut", i.Label);
        Assert.True(i.Enabled);
        Assert.False(i.Danger);
        Assert.False(i.Checked);
        Assert.Null(i.Icon);
        Assert.Null(i.Shortcut);
        Assert.Null(i.Group);
    }

    [Fact]
    public void Action_AllArguments()
    {
        UixMenuItem i = UixMenuItem.Action("Delete", UixIcon.Trash, "Del", enabled: false, danger: true);
        Assert.Equal(UixIcon.Trash, i.Icon);
        Assert.Equal("Del", i.Shortcut);
        Assert.False(i.Enabled);
        Assert.True(i.Danger);
    }

    [Fact]
    public void Checkbox_Radio_Separator_Header()
    {
        UixMenuItem c = UixMenuItem.Checkbox("Wrap", true, shortcut: "Alt+Z");
        Assert.Equal(UixMenuItemKind.Checkbox, c.Kind);
        Assert.True(c.Checked);
        Assert.Equal("Alt+Z", c.Shortcut);

        UixMenuItem r = UixMenuItem.Radio("Small", "size", isChecked: true, enabled: false);
        Assert.Equal(UixMenuItemKind.Radio, r.Kind);
        Assert.Equal("size", r.Group);
        Assert.True(r.Checked);
        Assert.False(r.Enabled);

        UixMenuItem s = UixMenuItem.Separator();
        Assert.Equal(UixMenuItemKind.Separator, s.Kind);
        Assert.Equal("", s.Label);

        UixMenuItem h = UixMenuItem.Header("Edit");
        Assert.Equal(UixMenuItemKind.Header, h.Kind);
        Assert.Equal("Edit", h.Label);
    }

    [Fact]
    public void Factories_NullLabelBecomesEmpty()
    {
        Assert.Equal("", UixMenuItem.Action(null!).Label);
        Assert.Equal("", UixMenuItem.Checkbox(null!, false).Label);
        Assert.Equal("", UixMenuItem.Radio(null!, "g").Label);
        Assert.Equal("", UixMenuItem.Header(null!).Label);
    }

    [Fact]
    public void SelectOption_From()
    {
        UixSelectOption[] options = UixSelectOption.From("Iron", "Copper");
        Assert.Equal(2, options.Length);
        Assert.Equal(new UixSelectOption("Iron"), options[0]);
        Assert.Equal("Copper", options[1].Label);
        Assert.True(options[1].Enabled);
        Assert.Null(options[1].Icon);
        Assert.Null(options[1].Hint);
        Assert.Empty(UixSelectOption.From());
        Assert.Throws<ArgumentNullException>(() => UixSelectOption.From(null!));
    }

    [Fact]
    public void SelectOption_ToMenuItem()
    {
        UixMenuItem i = new UixSelectOption("Gold", UixIcon.Coin, "×24", Enabled: false).ToMenuItem();
        Assert.Equal(UixMenuItemKind.Action, i.Kind);
        Assert.Equal("Gold", i.Label);
        Assert.Equal(UixIcon.Coin, i.Icon);
        Assert.Equal("×24", i.Shortcut);
        Assert.False(i.Enabled);
        Assert.False(i.Danger);
    }
}
