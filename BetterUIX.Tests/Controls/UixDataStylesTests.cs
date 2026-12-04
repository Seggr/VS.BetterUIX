using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixDataStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    // A token set where every role is translucent, so the alpha factor is visible as a product.
    private static readonly UixColorTokens Translucent = new()
    {
        Background = new UixColor(0.1f, 0.2f, 0.3f, 0.8f),
        SurfaceRaised = new UixColor(0.3f, 0.3f, 0.35f, 0.5f),
        Primary = new UixColor(0.4f, 0.4f, 0.95f, 0.9f),
        Border = new UixColor(0.25f, 0.25f, 0.3f, 0.6f),
        Text = new UixColor(0.98f, 0.98f, 0.98f, 1f),
        TextMuted = new UixColor(0.6f, 0.6f, 0.65f, 0.7f),
    };

    private static void AssertFaded(UixColor token, float factor, UixColor actual)
    {
        Assert.Equal(token.R, actual.R, 5);
        Assert.Equal(token.G, actual.G, 5);
        Assert.Equal(token.B, actual.B, 5);
        Assert.Equal(Math.Clamp(token.A * factor, 0f, 1f), actual.A, 5);
    }

    public static IEnumerable<object[]> Tokens() => new[] { new object[] { false }, new object[] { true } };

    private static UixColorTokens Pick(bool translucent) => translucent ? Translucent : C;

    // ---- alpha factors ------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Tokens))]
    public void SolidHelpers_AlphaFactors(bool translucent)
    {
        UixColorTokens c = Pick(translucent);
        AssertFaded(c.SurfaceRaised, 0.7f, UixDataStyles.ItemHover(c));
        AssertFaded(c.Primary, 0.16f, UixDataStyles.ItemSelected(c));
        AssertFaded(c.SurfaceRaised, 0.35f, UixDataStyles.ConfigRowHover(c));
        AssertFaded(c.Border, 0.55f, UixDataStyles.ConfigDivider(c));
        AssertFaded(c.SurfaceRaised, 0.22f, UixDataStyles.Zebra(c));
        AssertFaded(c.SurfaceRaised, 0.6f, UixDataStyles.RowHover(c));
        AssertFaded(c.Border, 0.45f, UixDataStyles.RowDivider(c));
        Assert.Equal(c.SurfaceRaised, UixDataStyles.HeaderFill(c));
    }

    [Fact]
    public void Well_BackgroundAt45_BorderTextRadius()
    {
        UixVisual v = UixDataStyles.Well(Theme);
        AssertFaded(C.Background, 0.45f, v.FillFrom);
        Assert.Equal(v.FillFrom, v.FillTo);
        Assert.Equal(C.Text, v.TextColor);
        Assert.Equal(C.Border, v.BorderColor);
        Assert.Equal(1f, v.BorderWidth);
        Assert.Equal(Theme.Radii.Md, v.Radius);
        Assert.Equal(1f, v.Opacity);
    }

    [Fact]
    public void Well_TranslucentBackground_MultipliesAlpha()
    {
        UixTheme t = Theme with { Colors = Translucent };
        AssertFaded(Translucent.Background, 0.45f, UixDataStyles.Well(t).FillFrom);
    }

    [Fact]
    public void Avatar_RaisedSurfaceMutedIcon()
    {
        UixVisual v = UixDataStyles.Avatar(Theme);
        Assert.Equal(C.SurfaceRaised, v.FillFrom);
        Assert.Equal(C.SurfaceRaised, v.FillTo);
        Assert.Equal(C.TextMuted, v.TextColor);
        Assert.Equal(C.Border, v.BorderColor);
        Assert.Equal(1f, v.BorderWidth);
        Assert.Equal(Theme.Radii.Md, v.Radius);
    }

    [Fact]
    public void Visuals_FollowThemeRadius()
    {
        UixTheme t = Theme with { Radii = new UixRadii { Md = 11f } };
        Assert.Equal(11f, UixDataStyles.Well(t).Radius);
        Assert.Equal(11f, UixDataStyles.Avatar(t).Radius);
    }

    // ---- header / sort icon -------------------------------------------------------------------------

    [Fact]
    public void HeaderText_BlendsMutedToText()
    {
        Assert.Equal(C.TextMuted, UixDataStyles.HeaderText(C, 0f));
        Assert.Equal(C.Text, UixDataStyles.HeaderText(C, 1f));
        Assert.Equal(UixColor.Lerp(C.TextMuted, C.Text, 0.5f), UixDataStyles.HeaderText(C, 0.5f));
        Assert.Equal(C.TextMuted, UixDataStyles.HeaderText(C, -3f));
        Assert.Equal(C.Text, UixDataStyles.HeaderText(C, 3f));
    }

    [Theory]
    [MemberData(nameof(Tokens))]
    public void SortIcon_SortedIsPrimary_UnsortedIsHeaderTextAt35(bool translucent)
    {
        UixColorTokens c = Pick(translucent);
        Assert.Equal(c.Primary, UixDataStyles.SortIcon(c, sorted: true, headerEmphasis: 0f));
        Assert.Equal(c.Primary, UixDataStyles.SortIcon(c, sorted: true, headerEmphasis: 1f));
        AssertFaded(c.TextMuted, 0.35f, UixDataStyles.SortIcon(c, sorted: false, headerEmphasis: 0f));
        AssertFaded(c.Text, 0.35f, UixDataStyles.SortIcon(c, sorted: false, headerEmphasis: 1f));
        AssertFaded(UixDataStyles.HeaderText(c, 0.4f), 0.35f, UixDataStyles.SortIcon(c, sorted: false, headerEmphasis: 0.4f));
    }

    // ---- icon picker items --------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Tokens))]
    public void IconItemFill_HoverAndSelected(bool translucent)
    {
        UixColorTokens c = Pick(translucent);
        AssertFaded(c.SurfaceRaised, 0f, UixDataStyles.IconItemFill(c, 0f, 0f));
        AssertFaded(c.SurfaceRaised, 1f, UixDataStyles.IconItemFill(c, 1f, 0f));
        AssertFaded(c.SurfaceRaised, 0.5f, UixDataStyles.IconItemFill(c, 0.5f, 0f));
        AssertFaded(c.Primary, 0.2f, UixDataStyles.IconItemFill(c, 0f, 1f));
        AssertFaded(c.Primary, 0.2f, UixDataStyles.IconItemFill(c, 1f, 1f));
        Assert.Equal(
            UixColor.Lerp(UixFeedbackStyles.Fade(c.SurfaceRaised, 1f), UixFeedbackStyles.Fade(c.Primary, 0.2f), 0.5f),
            UixDataStyles.IconItemFill(c, 1f, 0.5f));
    }

    [Theory]
    [MemberData(nameof(Tokens))]
    public void IconItemBorder_PrimaryAt65TimesSelected(bool translucent)
    {
        UixColorTokens c = Pick(translucent);
        AssertFaded(c.Primary, 0.65f, UixDataStyles.IconItemBorder(c, 1f));
        AssertFaded(c.Primary, 0f, UixDataStyles.IconItemBorder(c, 0f));
        AssertFaded(c.Primary, 0.325f, UixDataStyles.IconItemBorder(c, 0.5f));
    }

    [Fact]
    public void IconItemColor_BlendsMutedToText()
    {
        Assert.Equal(C.TextMuted, UixDataStyles.IconItemColor(C, 0f));
        Assert.Equal(C.Text, UixDataStyles.IconItemColor(C, 1f));
        Assert.Equal(UixColor.Lerp(C.TextMuted, C.Text, 0.25f), UixDataStyles.IconItemColor(C, 0.25f));
    }

    [Fact]
    public void ConstantColours()
    {
        Assert.Equal(new UixColor(1f, 1f, 1f, 0.15f), UixDataStyles.SwatchBorder);
        Assert.Equal(UixColor.White, UixDataStyles.CheckerLight);
        Assert.Equal("#c8c8c8", UixDataStyles.CheckerDark.ToHex());
        Assert.Equal(new UixColor(0f, 0f, 0f, 0.5f), UixDataStyles.HandleRing);
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.Well(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.Avatar(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.ItemHover(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.ItemSelected(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.ConfigRowHover(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.ConfigDivider(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.HeaderFill(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.Zebra(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.RowHover(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.RowDivider(null!));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.HeaderText(null!, 0f));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.SortIcon(null!, false, 0f));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.IconItemFill(null!, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.IconItemBorder(null!, 0f));
        Assert.Throws<ArgumentNullException>(() => UixDataStyles.IconItemColor(null!, 0f));
    }
}

public class UixDataMetricsTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    [Fact]
    public void SpacingDerived_DefaultBase()
    {
        Assert.Equal(4f, UixDataMetrics.ListPadding(Theme));
        Assert.Equal(8f, UixDataMetrics.ItemPaddingY(Theme));
        Assert.Equal(12f, UixDataMetrics.ItemPaddingX(Theme));
        Assert.Equal(12f, UixDataMetrics.ItemGap(Theme));
        Assert.Equal((12f, 4f), UixDataMetrics.SectionPadding(Theme));
        Assert.Equal(12f, UixDataMetrics.RowPaddingY(Theme));
        Assert.Equal(16f, UixDataMetrics.RowPaddingX(Theme));
        Assert.Equal(16f, UixDataMetrics.RowGap(Theme));
        Assert.Equal(8f, UixDataMetrics.CellPaddingY(Theme));
        Assert.Equal(12f, UixDataMetrics.CellPaddingX(Theme));
        Assert.Equal(12f, UixDataMetrics.PickerGap(Theme));
        Assert.Equal(4f, UixDataMetrics.IconGridPadding(Theme));
        Assert.Equal(4f, UixDataMetrics.IconGridGap(Theme));
        Assert.Equal(12f, UixDataMetrics.IconPickerGap(Theme));
    }

    [Fact]
    public void SpacingDerived_ScaleWithBase()
    {
        UixTheme t = Theme with { Spacing = new UixSpacing { Base = 5f } };
        Assert.Equal(5f, UixDataMetrics.ListPadding(t));
        Assert.Equal((15f, 5f), UixDataMetrics.SectionPadding(t));
        Assert.Equal(20f, UixDataMetrics.RowGap(t));
        Assert.Throws<ArgumentNullException>(() => UixDataMetrics.PickerGap(null!));
    }

    [Fact]
    public void PickerConstants_MatchLayoutExpectations()
    {
        Assert.Equal(260f, UixDataMetrics.PickerWidth);
        Assert.Equal(160f, UixDataMetrics.PickerAreaHeight);
        Assert.Equal(14f, UixDataMetrics.PickerBarHeight);
        Assert.Equal(36f, UixDataMetrics.PickerPreviewSize);
        Assert.Equal(22f, UixDataMetrics.SwatchSize);
        Assert.Equal(6f, UixDataMetrics.SwatchGap);
        Assert.Equal(180f, UixDataMetrics.ControlColumnMin);
        Assert.Equal(240f, UixDataMetrics.ControlColumnMax);
        Assert.Equal(200f, UixDataMetrics.LabelColumnMin);
    }
}

public class UixColorSwatchesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    private static readonly string[] ThemeOrder =
    {
        "background", "surface", "surface-raised", "primary", "on-primary", "secondary", "on-secondary",
        "danger", "on-danger", "success", "warning", "border", "text", "text-muted", "focus-ring",
    };

    [Fact]
    public void FromTheme_FifteenRolesInOrder_NoShadowOrOverlay()
    {
        IReadOnlyList<UixColorSwatch> s = UixColorSwatches.FromTheme(Theme);
        Assert.Equal(15, s.Count);
        Assert.Equal(ThemeOrder, s.Select(x => x.Name));
        Assert.DoesNotContain(s, x => x.Name is "shadow" or "overlay");
    }

    [Fact]
    public void FromTheme_ColoursMatchTokens()
    {
        UixColorTokens c = Theme.Colors;
        var map = UixColorSwatches.FromTheme(Theme).ToDictionary(x => x.Name, x => x.Color);
        Assert.Equal(c.Background, map["background"]);
        Assert.Equal(c.Surface, map["surface"]);
        Assert.Equal(c.SurfaceRaised, map["surface-raised"]);
        Assert.Equal(c.Primary, map["primary"]);
        Assert.Equal(c.OnPrimary, map["on-primary"]);
        Assert.Equal(c.Secondary, map["secondary"]);
        Assert.Equal(c.OnSecondary, map["on-secondary"]);
        Assert.Equal(c.Danger, map["danger"]);
        Assert.Equal(c.OnDanger, map["on-danger"]);
        Assert.Equal(c.Success, map["success"]);
        Assert.Equal(c.Warning, map["warning"]);
        Assert.Equal(c.Border, map["border"]);
        Assert.Equal(c.Text, map["text"]);
        Assert.Equal(c.TextMuted, map["text-muted"]);
        Assert.Equal(c.FocusRing, map["focus-ring"]);
    }

    [Fact]
    public void FromTheme_FollowsCustomTheme()
    {
        var pink = UixColor.FromHex("#ff00aa");
        UixTheme t = Theme with { Colors = Theme.Colors with { Primary = pink } };
        Assert.Equal(pink, UixColorSwatches.FromTheme(t).Single(x => x.Name == "primary").Color);
    }

    [Fact]
    public void AllRoles_SeventeenWithOverlayAfterFocusRingAndShadowLast()
    {
        IReadOnlyList<UixColorSwatch> s = UixColorSwatches.AllRoles(Theme);
        Assert.Equal(17, s.Count);
        Assert.Equal(ThemeOrder.Concat(new[] { "overlay", "shadow" }), s.Select(x => x.Name));
        Assert.Equal(Theme.Colors.Overlay, s[15].Color);
        Assert.Equal(Theme.Colors.Shadow, s[16].Color);
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixColorSwatches.FromTheme(null!));
        Assert.Throws<ArgumentNullException>(() => UixColorSwatches.AllRoles(null!));
    }
}

public class UixTableCellTests
{
    [Fact]
    public void Defaults()
    {
        var c = new UixTableCell("x");
        Assert.Equal(UixTableCellKind.Text, c.Kind);
        Assert.Equal(UixBadgeVariant.Outline, c.BadgeVariant);
        Assert.Equal(UixFeedbackTone.Info, c.Tone);
        Assert.Equal(0f, c.Progress);
        Assert.Null(c.SortValue);
    }

    [Fact]
    public void Empty_IsEmptyTextWithoutSortValue()
    {
        Assert.Equal("", UixTableCell.Empty.Text);
        Assert.Null(UixTableCell.Empty.SortValue);
        Assert.Equal(UixTableCellKind.Text, UixTableCell.Empty.Kind);
    }

    [Fact]
    public void Of_TextOnly_NullBecomesEmpty()
    {
        UixTableCell c = UixTableCell.Of("Iron");
        Assert.Equal("Iron", c.Text);
        Assert.Null(c.SortValue);
        Assert.Equal(UixTableCellKind.Text, c.Kind);
        Assert.Equal("", UixTableCell.Of(null!).Text);
    }

    [Fact]
    public void Number_DefaultTextIsInvariant_SortValueIsValue()
    {
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            UixTableCell c = UixTableCell.Number(3.5);
            Assert.Equal("3.5", c.Text);
            Assert.Equal(3.5, c.SortValue);
            Assert.Equal(UixTableCellKind.Text, c.Kind);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Number_CustomText()
    {
        UixTableCell c = UixTableCell.Number(1234.5, "1,234.5 g");
        Assert.Equal("1,234.5 g", c.Text);
        Assert.Equal(1234.5, c.SortValue);
    }

    [Fact]
    public void BadgeOf_KindVariantNoSortValue()
    {
        UixTableCell c = UixTableCell.BadgeOf("rare", UixBadgeVariant.Warning);
        Assert.Equal("rare", c.Text);
        Assert.Equal(UixTableCellKind.Badge, c.Kind);
        Assert.Equal(UixBadgeVariant.Warning, c.BadgeVariant);
        Assert.Null(c.SortValue);
        Assert.Equal(UixBadgeVariant.Outline, UixTableCell.BadgeOf("x").BadgeVariant);
        Assert.Equal("", UixTableCell.BadgeOf(null!).Text);
    }

    [Theory]
    [InlineData(42f, 42f, "42")]
    [InlineData(42.6f, 42.6f, "43")]
    [InlineData(0f, 0f, "0")]
    [InlineData(100f, 100f, "100")]
    [InlineData(150f, 100f, "150")]
    [InlineData(-5f, 0f, "-5")]
    public void ProgressOf_ClampsBarKeepsRawSortValueAndText(float value, float bar, string text)
    {
        UixTableCell c = UixTableCell.ProgressOf(value, UixFeedbackTone.Success);
        Assert.Equal(UixTableCellKind.Progress, c.Kind);
        Assert.Equal(bar, c.Progress, 4);
        Assert.Equal(value, c.SortValue!.Value, 4);
        Assert.Equal(text, c.Text);
        Assert.Equal(UixFeedbackTone.Success, c.Tone);
    }

    [Fact]
    public void ProgressOf_SortsByValue()
    {
        Assert.True(UixTableSort.Compare(UixTableCell.ProgressOf(9f, UixFeedbackTone.Info), UixTableCell.ProgressOf(10f, UixFeedbackTone.Info)) < 0);
    }

    [Fact]
    public void Column_Defaults()
    {
        var col = new UixTableColumn("Name");
        Assert.Equal(0f, col.Width);
        Assert.Equal(1f, col.Flex);
        Assert.Equal(0f, col.MinWidth);
        Assert.Equal(UixTableAlign.Start, col.Align);
        Assert.True(col.Sortable);
    }

    [Fact]
    public void ConfigEntry_Factories()
    {
        UixConfigEntry s = UixConfigEntry.Section("General");
        Assert.True(s.IsSection);
        Assert.Equal("General", s.Label);
        Assert.Null(s.Description);
        UixConfigEntry r = UixConfigEntry.Row("Volume", "Master volume", 28f);
        Assert.False(r.IsSection);
        Assert.Equal("Master volume", r.Description);
        Assert.Equal(28f, r.ControlHeight);
    }

    [Fact]
    public void ListItem_Defaults()
    {
        var item = new UixListItem("Title");
        Assert.True(item.Enabled);
        Assert.Null(item.Subtitle);
        Assert.Null(item.Icon);
        Assert.Null(item.Meta);
        Assert.Null(item.Badge);
        Assert.Equal(UixBadgeVariant.Outline, item.BadgeVariant);
    }
}
