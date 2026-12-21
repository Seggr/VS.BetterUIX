using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Worlds window sub-screens (Modify World, Customize Playstyle, Create New World; main menu decision 12): the pure geometry of
/// <see cref="UixWorldEditLayout"/>.
/// </summary>
public class UixWorldEditLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Assert.True(
            Math.Abs(expected.X - actual.X) <= Eps && Math.Abs(expected.Y - actual.Y) <= Eps
            && Math.Abs(expected.Width - actual.Width) <= Eps && Math.Abs(expected.Height - actual.Height) <= Eps,
            $"expected {expected}, got {actual}");
    }

    // ---------- Shell ----------

    [Theory]
    [InlineData(0f, 400f, 118f)]
    [InlineData(110f, 400f, 118f)]
    [InlineData(140.3f, 400f, 149f)]
    [InlineData(500f, 400f, 200f)]
    [InlineData(500f, 100f, 118f)]
    [InlineData(float.NaN, float.NaN, 118f)]
    public void FactsLabelColumn_GrowsToTheWidestLabel_UpToHalfTheCell(float widest, float cell, float expected)
        => Assert.Equal(expected, UixWorldEditLayout.FactsLabelColumn(widest, cell));

    [Theory]
    [InlineData(609f, 460f)]
    [InlineData(900f, 680f)]
    public void Shell_HeaderIsTheWorldsTabStrip_TitleBarContentFooterShared(float w, float h)
    {
        UixWorldsShell worlds = UixWorldsWindowLayout.Shell(w, h);
        UixWorldEditShell s = UixWorldEditLayout.Shell(w, h);
        NearRect(worlds.Tabs, s.Header);
        NearRect(worlds.TitleBar, s.TitleBar);
        NearRect(worlds.Content, s.Content);
        NearRect(worlds.Footer, s.Footer);
        Near(UixWorldEditLayout.HeaderHeight, s.Header.Height);
    }

    [Theory]
    [InlineData(609f, 460f)]
    [InlineData(900f, 680f)]
    public void Shell_BackTitleContext_LeftToRightWithGaps(float w, float h)
    {
        UixWorldEditShell s = UixWorldEditLayout.Shell(w, h);
        UixRect hd = s.Header;
        Near(Math.Min(140f, hd.Width / 3f), s.Back.Width);
        Near(hd.X, s.Back.X);
        Near(s.Back.Right + UixWorldEditLayout.HeaderGap, s.Title.X);
        Near(s.Context.X - UixWorldEditLayout.HeaderGap, s.Title.Right);
        Near(hd.Right, s.Context.Right);
        Assert.True(s.Context.Width <= UixWorldEditLayout.ContextMaxWidth + Eps, $"context {s.Context.Width}");
        Assert.True(s.Context.Width <= (hd.Right - s.Title.X) / 2f + Eps, $"context {s.Context.Width} > half of the rest");
        foreach (UixRect r in new[] { s.Back, s.Title, s.Context })
        {
            Near(hd.Y, r.Y);
            Near(hd.Height, r.Height);
        }
    }

    [Fact]
    public void Shell_900Wide_BackIs140_ContextCappedAt260()
    {
        UixWorldEditShell s = UixWorldEditLayout.Shell(900f, 680f);
        Near(140f, s.Back.Width);
        Near(260f, s.Context.Width);
    }

    [Fact]
    public void Shell_Narrow_BackIsAThird_TitleNeverNegative()
    {
        UixWorldEditShell s = UixWorldEditLayout.Shell(200f, 300f);
        Near(s.Header.Width / 3f, s.Back.Width);
        Assert.True(s.Title.Width >= 0f);
        Assert.True(s.Context.Width >= 0f);
    }

    // ---------- Customize ----------

    [Theory]
    [InlineData(589f, 153f)] // 0.26 x 589 = 153.14
    [InlineData(560f, 150f)] // 145.6 -> min
    [InlineData(400f, 150f)]
    [InlineData(625f, 163f)] // 162.5 -> half up
    [InlineData(880f, 184f)] // 228.8 -> max
    public void Customize_NavWidth_RatioRoundedHalfUp_Clamped(float width, float expected)
    {
        UixCustomizeGeometry g = UixWorldEditLayout.Customize(new UixRect(10f, 20f, width, 400f), note: false);
        Near(expected, g.Search.Width);
        Near(expected, g.Nav.Width);
    }

    [Fact]
    public void Customize_589_SearchNavRows_ControlAndTextColumns()
    {
        var content = new UixRect(10f, 20f, 589f, 400f);
        UixCustomizeGeometry g = UixWorldEditLayout.Customize(content, note: false);
        NearRect(new UixRect(10f, 20f, 153f, 34f), g.Search);
        NearRect(new UixRect(10f, 62f, 153f, 358f), g.Nav);
        float rx = 10f + 153f + 14f;
        float rw = 599f - rx; // 422
        NearRect(new UixRect(rx, 20f, rw, 400f), g.Rows);
        Near(0f, g.Note.Height);
        Near(197f, g.ControlWidth); // round(0.48 x 410 = 196.8)
        Near(rw - 12f - g.ControlWidth - 16f, g.TextWidth);
    }

    [Fact]
    public void Customize_NoteOn_MovesRowsDownBy50()
    {
        var content = new UixRect(0f, 0f, 700f, 500f);
        UixCustomizeGeometry off = UixWorldEditLayout.Customize(content, note: false);
        UixCustomizeGeometry on = UixWorldEditLayout.Customize(content, note: true);
        Near(off.Rows.Y + 50f, on.Rows.Y);
        Near(off.Rows.Height - 50f, on.Rows.Height);
        NearRect(new UixRect(off.Rows.X, 0f, off.Rows.Width, UixWorldEditLayout.NoteHeight), on.Note);
        Near(off.ControlWidth, on.ControlWidth);
        Near(off.TextWidth, on.TextWidth);
        NearRect(off.Nav, on.Nav);
    }

    [Fact]
    public void Customize_880_ControlCappedAt272()
    {
        UixCustomizeGeometry g = UixWorldEditLayout.Customize(new UixRect(0f, 0f, 880f, 500f), note: false);
        float rw = 880f - 184f - 14f;
        Near(rw, g.Rows.Width);
        Near(272f, g.ControlWidth);
        Near(rw - 12f - 272f - 16f, g.TextWidth);
    }

    [Fact]
    public void Customize_Tiny_TextWidthNotNegative_ControlAtMin()
    {
        UixCustomizeGeometry g = UixWorldEditLayout.Customize(new UixRect(0f, 0f, 200f, 50f), note: true);
        Near(150f, g.Nav.Width);
        Near(190f, g.ControlWidth);
        Near(0f, g.TextWidth);
        Assert.True(g.Rows.Height >= 0f);
        Near(8f, g.Nav.Height); // 50 - 34 - 8
    }

    [Theory]
    [InlineData(410f, 197f)]
    [InlineData(500f, 240f)]
    [InlineData(100f, 190f)]
    [InlineData(2000f, 272f)]
    [InlineData(-50f, 190f)]
    [InlineData(float.NaN, 190f)]
    [InlineData(float.PositiveInfinity, 190f)]
    public void ControlWidth_RatioClamped_NonFiniteOrNegativeIsMin(float rowWidth, float expected)
        => Near(expected, UixWorldEditLayout.ControlWidth(rowWidth));

    // ---------- FactsColumns ----------

    [Theory]
    [InlineData(500f, 2)]
    [InlineData(800f, 2)]
    [InlineData(499.9f, 1)]
    [InlineData(0f, 1)]
    [InlineData(-600f, 1)]
    [InlineData(float.NaN, 1)]
    public void FactsColumns_TwoFromTwiceTheMinWidth(float width, int expected)
        => Assert.Equal(expected, UixWorldEditLayout.FactsColumns(width));

    // ---------- PlaystyleGrid ----------

    [Theory]
    [InlineData(577f, 2)]
    [InlineData(868f, 3)]
    [InlineData(508f, 2)]
    [InlineData(507f, 1)]
    [InlineData(250f, 1)]
    [InlineData(100f, 1)]
    public void PlaystyleGrid_Columns(float width, int expected)
        => Assert.Equal(expected, UixWorldEditLayout.PlaystyleGrid(3, width).Columns);

    [Fact]
    public void PlaystyleGrid_577_CardXHalfUp_WidthFloored_8CardsHeight()
    {
        UixPlaystyleGrid g = UixWorldEditLayout.PlaystyleGrid(8, 577f);
        Assert.Equal(8, g.Cards.Length);
        // card width (577 - 8) / 2 = 284.5: x of column 1 = round(292.5) = 293, width floor = 284.
        NearRect(new UixRect(0f, 0f, 284f, 88f), g.Cards[0]);
        NearRect(new UixRect(293f, 0f, 284f, 88f), g.Cards[1]);
        NearRect(new UixRect(0f, 96f, 284f, 88f), g.Cards[2]);
        NearRect(new UixRect(293f, 3f * 96f, 284f, 88f), g.Cards[7]);
        Near(4f * 88f + 3f * 8f, g.Height);
    }

    [Fact]
    public void PlaystyleGrid_868_ThreeColumns_PartialLastRow()
    {
        UixPlaystyleGrid g = UixWorldEditLayout.PlaystyleGrid(4, 868f);
        Assert.Equal(3, g.Columns);
        Assert.Equal(new[] { 0f, 292f, 584f, 0f }, g.Cards.Select(c => c.X).ToArray());
        Assert.All(g.Cards, c => Near(284f, c.Width));
        Near(96f, g.Cards[3].Y);
        Near(2f * 88f + 8f, g.Height);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void PlaystyleGrid_NoCards_HeightZero(int count)
    {
        UixPlaystyleGrid g = UixWorldEditLayout.PlaystyleGrid(count, 600f);
        Assert.Empty(g.Cards);
        Near(0f, g.Height);
    }

    [Theory]
    [InlineData(-100f)]
    [InlineData(float.NaN)]
    public void PlaystyleGrid_NegativeOrNaNWidth_OneColumnZeroWidthCards(float width)
    {
        UixPlaystyleGrid g = UixWorldEditLayout.PlaystyleGrid(2, width);
        Assert.Equal(1, g.Columns);
        Assert.All(g.Cards, c => Near(0f, c.Width));
        Near(2f * 88f + 8f, g.Height);
    }

    // ---------- Rows ----------

    [Fact]
    public void Rows_HeadersAndRows_Stacked()
    {
        var items = new[]
        {
            UixWorldEditRowItem.Section(),
            UixWorldEditRowItem.Row(20f, 32f),
            UixWorldEditRowItem.Section(),
            UixWorldEditRowItem.Row(40f, 30f),
        };
        UixWorldEditRows r = UixWorldEditLayout.Rows(items, 400f, 200f, 150f);

        // first header: no gap above
        NearRect(new UixRect(0f, 0f, 400f, 26f), r.Rows[0]);
        NearRect(new UixRect(6f, 0f, 388f, 26f), r.Texts[0]);
        Near(0f, r.Controls[0].Width);

        // row: max(20, 32) + 2 x 7 = 46 high; text centred (+6), control right-aligned at 400 - 6 - 150
        NearRect(new UixRect(0f, 28f, 400f, 46f), r.Rows[1]);
        NearRect(new UixRect(6f, 41f, 200f, 20f), r.Texts[1]);
        NearRect(new UixRect(244f, 35f, 150f, 32f), r.Controls[1]);

        // later header: + section gap 14 above
        NearRect(new UixRect(0f, 90f, 400f, 26f), r.Rows[2]);

        // text taller than control: control centred (+5)
        NearRect(new UixRect(0f, 118f, 400f, 54f), r.Rows[3]);
        NearRect(new UixRect(6f, 125f, 200f, 40f), r.Texts[3]);
        NearRect(new UixRect(244f, 130f, 150f, 30f), r.Controls[3]);

        // total without the trailing row gap
        Near(172f, r.Height);
    }

    [Fact]
    public void Rows_Empty_HeightZero()
    {
        UixWorldEditRows r = UixWorldEditLayout.Rows(Array.Empty<UixWorldEditRowItem>(), 400f, 200f, 150f);
        Assert.Empty(r.Rows);
        Assert.Empty(r.Texts);
        Assert.Empty(r.Controls);
        Near(0f, r.Height);
    }

    [Fact]
    public void Rows_TextWidthClampedToTheSpaceLeftOfTheControl()
    {
        UixWorldEditRows r = UixWorldEditLayout.Rows(new[] { UixWorldEditRowItem.Row(10f, 10f) }, 400f, 1000f, 150f);
        Near(400f - 150f - 12f, r.Texts[0].Width);
    }

    [Fact]
    public void Rows_ControlWiderThanList_ClampedToList_TextZero()
    {
        UixWorldEditRows r = UixWorldEditLayout.Rows(new[] { UixWorldEditRowItem.Row(10f, 10f) }, 100f, 50f, 300f);
        Near(100f, r.Controls[0].Width);
        Near(0f, r.Controls[0].X);
        Near(0f, r.Texts[0].Width);
    }

    [Fact]
    public void Rows_SingleRow_HeightIsTheRowWithoutGap()
    {
        UixWorldEditRows r = UixWorldEditLayout.Rows(new[] { UixWorldEditRowItem.Row(18f, 34f) }, 300f, 100f, 100f);
        Near(34f + 14f, r.Height);
    }

    [Fact]
    public void Rows_NullItems_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixWorldEditLayout.Rows(null!, 100f, 10f, 10f));

    [Fact]
    public void RowItem_Factories()
    {
        Assert.Equal(new UixWorldEditRowItem(true, 0f, 0f), UixWorldEditRowItem.Section());
        Assert.Equal(new UixWorldEditRowItem(false, 12f, 34f), UixWorldEditRowItem.Row(12f, 34f));
    }

    // ---------- Customize with a content-fitted nav width ----------

    [Theory]
    [InlineData(0f, false)]
    [InlineData(-1f, true)]
    [InlineData(-245f, false)]
    [InlineData(float.NaN, true)]
    [InlineData(float.PositiveInfinity, false)]
    [InlineData(float.NegativeInfinity, true)]
    public void Customize_NavWidthZeroNegativeOrInvalid_MatchesTwoArgumentOverload(float navWidth, bool note)
    {
        foreach (float width in new[] { 200f, 400f, 589f, 625f, 768f, 880f })
        {
            var content = new UixRect(10f, 20f, width, 400f);
            Assert.Equal(UixWorldEditLayout.Customize(content, note), UixWorldEditLayout.Customize(content, note, navWidth));
        }
    }

    [Theory]
    [InlineData(768f, 245f, 245f)]
    [InlineData(500f, 245f, 180f)] // 0.36 x 500
    [InlineData(768f, 100f, 150f)] // NavMinWidth
    [InlineData(768f, 400f, 248f)] // NavFitMaxWidth
    public void Customize_NavWidthPositive_UsesDialogNavWidth(float width, float navWidth, float expected)
    {
        var content = new UixRect(66f, 113f, width, 480f);
        UixCustomizeGeometry g = UixWorldEditLayout.Customize(content, false, navWidth);
        Near(expected, UixCustomizeDialogLayout.NavWidth(width, navWidth));
        Near(expected, g.Search.Width);
        Near(expected, g.Nav.Width);
        Near(66f + expected + 14f, g.Rows.X);
        Near(content.Right - g.Rows.X, g.Rows.Width);
    }
}

/// <summary>Customize Playstyle as a modal dialog over the Worlds window (<see cref="UixCustomizeDialogLayout"/>).</summary>
public class UixCustomizeDialogLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    [Fact]
    public void Dialog_900x680_PreferredCard_Centred_BelowTitleBar()
    {
        UixWorldEditDialog d = UixCustomizeDialogLayout.Dialog(900f, 680f);
        NearRect(new UixRect(50f, 53f, 800f, 600f), d.Card);
        NearRect(new UixRect(66f, 113f, 768f, 480f), d.Shell.Content);
        Near(603f, d.Shell.Footer.Y);
        NearRect(new UixRect(66f, 603f, 768f, 34f), d.Shell.Footer);
        NearRect(new UixRect(806f, 72f, 28f, 28f), d.Close);
        NearRect(new UixRect(66f, 69f, 768f, 34f), d.Shell.Header);
    }

    [Fact]
    public void Dialog_629x449_ShrinksToMargins()
    {
        UixWorldEditDialog d = UixCustomizeDialogLayout.Dialog(629f, 449f);
        NearRect(new UixRect(20f, 46f, 589f, 383f), d.Card);
    }

    [Fact]
    public void Dialog_Header_NoBackButton_TitleLeftOfContext_ContextLeftOfClose()
    {
        UixWorldEditDialog d = UixCustomizeDialogLayout.Dialog(900f, 680f);
        UixWorldEditShell s = d.Shell;
        Near(0f, s.Back.Width);
        Near(s.Header.X, s.Title.X);
        Assert.True(s.Title.Right <= s.Context.X + Eps);
        Assert.True(s.Context.Right <= d.Close.X + Eps);
        Assert.True(s.Context.Width <= UixWorldEditLayout.ContextMaxWidth + Eps);
        Near(d.Close.X - UixWorldEditLayout.HeaderGap, s.Context.Right);
    }

    [Theory]
    [InlineData(900f, 680f)]
    [InlineData(629f, 449f)]
    [InlineData(1920f, 1080f)]
    [InlineData(200f, 150f)]
    [InlineData(40f, 30f)]
    [InlineData(0f, 0f)]
    [InlineData(-10f, float.NaN)]
    public void Dialog_AnySize_CardInsideWindow_NoNegativeSizes(float w, float h)
    {
        UixWorldEditDialog d = UixCustomizeDialogLayout.Dialog(w, h);
        float ww = float.IsFinite(w) && w > 0f ? w : 0f;
        float wh = float.IsFinite(h) && h > 0f ? h : 0f;
        UixRect[] rects = { d.Card, d.Close, d.Shell.TitleBar, d.Shell.Header, d.Shell.Back, d.Shell.Title, d.Shell.Context, d.Shell.Content, d.Shell.Footer };
        foreach (UixRect r in rects)
        {
            Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y), $"{r} not finite");
            Assert.True(r.Width >= 0f && r.Height >= 0f, $"{r} has a negative size");
        }
        Assert.True(d.Card.X >= -Eps && d.Card.Right <= ww + Eps, $"card {d.Card} outside window width {ww}");
        Assert.True(d.Card.Bottom <= wh + Eps, $"card {d.Card} outside window height {wh}");
        Assert.True(d.Card.Width <= UixCustomizeDialogLayout.PreferredWidth && d.Card.Height <= UixCustomizeDialogLayout.PreferredHeight);
    }

    [Theory]
    [InlineData(768f, 245f, 245f)]
    [InlineData(500f, 245f, 180f)]
    [InlineData(768f, 100f, 150f)]
    [InlineData(768f, 300f, 248f)] // capped at NavFitMaxWidth
    [InlineData(768f, 200.2f, 201f)] // rounded up
    [InlineData(300f, 245f, 150f)] // the ratio cap (108) never undercuts NavMinWidth
    [InlineData(768f, 0f, 150f)]
    [InlineData(768f, float.NaN, 150f)]
    [InlineData(0f, 245f, 150f)]
    public void NavWidth_FitsLabel_ClampedByMinMaxAndRatio(float contentWidth, float preferred, float expected)
        => Near(expected, UixCustomizeDialogLayout.NavWidth(contentWidth, preferred));
}

/// <summary>The <c>CustomizePlaystyleAsDialog</c> switch of <c>betteruix-vanilla.json</c> (default on, appended after RestylePauseMenu).</summary>
public class UixVanillaUiConfigCustomizeDialogKeyTests
{
    [Fact]
    public void Default_On_KeyConstant()
    {
        Assert.True(UixVanillaUiConfig.Default.CustomizePlaystyleAsDialog);
        Assert.True(new UixVanillaUiConfig().CustomizePlaystyleAsDialog);
        Assert.Equal("CustomizePlaystyleAsDialog", UixVanillaUiConfigJson.CustomizePlaystyleAsDialogKey);
    }

    [Fact]
    public void Keys_Appended_AfterRestylePauseMenu_NotInOtherGroups()
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.Keys;
        // Merge-stable: the keys appended from RestylePauseMenu on, in order (neighbours, not distances from the end).
        string[] chain =
        {
            "RestylePauseMenu", "CustomizePlaystyleAsDialog", "ShowMovieCredits", "ReplaceMainMenuWorldEdit", "QuickReturnHome",
            "ShowHomeLayerBehindScreens", "ReplaceMainMenuConfirm", "ReplaceMainMenuMessage", "ReplaceMainMenuModDownloads",
            "ReplaceMainMenuLoginUpdate", "ReplaceMainMenuServerDashboard", "RestyleMainMenuDevLog", "SkinEvenBetterHandbook",
        };
        Assert.Equal(chain, keys.SkipWhile(k => k != chain[0]).Take(chain.Length));
        Assert.Single(keys, k => string.Equals(k, "CustomizePlaystyleAsDialog", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("CustomizePlaystyleAsDialog", UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain("CustomizePlaystyleAsDialog", UixVanillaUiConfigJson.HudKeys);
    }

    [Theory]
    [InlineData("CustomizePlaystyleAsDialog")]
    [InlineData("customizeplaystyleasdialog")]
    [InlineData("CUSTOMIZEPLAYSTYLEASDIALOG")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Fact]
    public void IsKnownKey_Typo_False() => Assert.False(UixVanillaUiConfigJson.IsKnownKey("CustomizePlaystyleAsDialogs"));

    [Fact]
    public void Parse_Off_OnlyThatSwitch()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "CustomizePlaystyleAsDialog": false }""");
        Assert.Equal(new UixVanillaUiConfig { CustomizePlaystyleAsDialog = false }, r.Config);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_FileWithoutTheKey_DefaultOn_NeedsRewrite()
    {
        string json = "{ " + string.Join(", ", UixVanillaUiConfigJson.Keys.Where(k => k != "CustomizePlaystyleAsDialog").Select(k => $"\"{k}\": false")) + " }";
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.Config.CustomizePlaystyleAsDialog);
        Assert.False(r.Config.RestylePauseMenu);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_InvalidValue_DefaultOnWithError()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "CustomizePlaystyleAsDialog": "maybe" }""");
        Assert.True(r.Config.CustomizePlaystyleAsDialog);
        Assert.Contains("CustomizePlaystyleAsDialog", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Serialize_Parse_RoundTrip(bool value)
    {
        var config = new UixVanillaUiConfig { CustomizePlaystyleAsDialog = value, RestylePauseMenu = !value };
        string json = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains("\"CustomizePlaystyleAsDialog\"", json, StringComparison.Ordinal);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, r.Config.CustomizePlaystyleAsDialog);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void EqualsAndHashCode_IncludeTheSwitch()
    {
        UixVanillaUiConfig on = UixVanillaUiConfig.Default;
        UixVanillaUiConfig off = on with { CustomizePlaystyleAsDialog = false };
        Assert.NotEqual(on, off);
        Assert.NotEqual(on.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, new UixVanillaUiConfig { CustomizePlaystyleAsDialog = false });
        Assert.Equal(off.GetHashCode(), new UixVanillaUiConfig { CustomizePlaystyleAsDialog = false }.GetHashCode());
    }
}

/// <summary>Vanilla's world height rules (<see cref="UixWorldHeightRules"/>).</summary>
public class UixWorldHeightRulesTests
{
    [Fact]
    public void Range_SurvivalAndNull_128To512Step64Alarm384()
    {
        var survival = new UixWorldHeightRange(128, 512, 64, 384);
        Assert.Equal(survival, UixWorldHeightRules.Range("surviveandbuild"));
        Assert.Equal(survival, UixWorldHeightRules.Range(null));
        Assert.Equal(survival, UixWorldHeightRules.Range("CreativeBuilding")); // ordinal, like vanilla
    }

    [Fact]
    public void Range_Creative_128To2048Alarm1024()
        => Assert.Equal(new UixWorldHeightRange(128, 2048, 64, 1024), UixWorldHeightRules.Range("creativebuilding"));

    [Theory]
    [InlineData("creativebuilding", 1024, UixWorldHeightWarning.None)]
    [InlineData("creativebuilding", 1088, UixWorldHeightWarning.CreativeLarge)]
    [InlineData("creativebuilding", 128, UixWorldHeightWarning.None)]
    [InlineData("surviveandbuild", 192, UixWorldHeightWarning.SurvivalSmall)]
    [InlineData("surviveandbuild", 256, UixWorldHeightWarning.None)]
    [InlineData("surviveandbuild", 384, UixWorldHeightWarning.None)]
    [InlineData("surviveandbuild", 448, UixWorldHeightWarning.SurvivalLarge)]
    [InlineData(null, 128, UixWorldHeightWarning.SurvivalSmall)]
    [InlineData(null, 512, UixWorldHeightWarning.SurvivalLarge)]
    public void CreateWarning(string? playstyle, int mapsizeY, UixWorldHeightWarning expected)
        => Assert.Equal(expected, UixWorldHeightRules.CreateWarning(playstyle, mapsizeY));

    [Theory]
    [InlineData("surviveandbuild", 300, 320)]
    [InlineData("surviveandbuild", 288, 320)] // 2.5 steps: away from zero
    [InlineData("surviveandbuild", 280, 256)]
    [InlineData("surviveandbuild", 1000, 512)]
    [InlineData("surviveandbuild", 50, 128)]
    [InlineData("surviveandbuild", 256, 256)]
    [InlineData("creativebuilding", 1000, 1024)]
    [InlineData("creativebuilding", 5000, 2048)]
    public void SliderValue_ClampedAndSnapped(string playstyle, int mapsizeY, int expected)
        => Assert.Equal(expected, UixWorldHeightRules.SliderValue(UixWorldHeightRules.Range(playstyle), mapsizeY));

    [Fact]
    public void SliderValue_StepZero_TreatedAsOne()
        => Assert.Equal(7, UixWorldHeightRules.SliderValue(new UixWorldHeightRange(0, 10, 0, 5), 7));

    [Fact]
    public void Constants()
    {
        Assert.Equal(256, UixWorldHeightRules.DefaultHeight);
        Assert.Equal("creativebuilding", UixWorldHeightRules.CreativeCode);
        Assert.Equal(".vcdbs", UixWorldEditRules.SaveExtension);
    }
}

/// <summary>Vanilla's world edit rules and the new checks (<see cref="UixWorldEditRules"/>).</summary>
public class UixWorldEditRulesTests
{
    /// <summary>What BetterMods says about its preset wins; without it, only the English tag marks an unusable one.</summary>
    [Theory]
    [InlineData(true, "Unavailable", false)]
    [InlineData(true, "Nicht verf\u00fcgbar", false)]
    [InlineData(true, null, false)]
    [InlineData(false, "Unavailable", true)]
    [InlineData(false, "Nicht verf\u00fcgbar", true)]
    [InlineData(false, null, true)]
    [InlineData(null, "Unavailable", true)]
    [InlineData(null, "Nicht verf\u00fcgbar", false)]
    [InlineData(null, null, false)]
    public void IsUnusablePreset(bool? usable, string? tag, bool expected)
        => Assert.Equal(expected, UixWorldEditRules.IsUnusablePreset(usable, tag));

    // ---------- SaveFileName / BackupFileName ----------

    [Theory]
    [InlineData("Tobias' Kingdom!", "tobias kingdom.vcdbs")]
    [InlineData("My-World_1", "my-world_1.vcdbs")]
    [InlineData("A/B:C*?", "abc.vcdbs")]
    [InlineData("Ünïcode Welt", "ünïcode welt.vcdbs")] // .NET \w is Unicode, like vanilla
    [InlineData(null, ".vcdbs")]
    [InlineData("", ".vcdbs")]
    public void SaveFileName_LowerCase_Stripped(string? name, string expected)
        => Assert.Equal(expected, UixWorldEditRules.SaveFileName(name));

    [Fact]
    public void SaveFileName_Collisions_Dash2Dash3()
    {
        var taken = new HashSet<string> { "a.vcdbs", "a-2.vcdbs" };
        Assert.Equal("a-3.vcdbs", UixWorldEditRules.SaveFileName("A", taken.Contains));
        Assert.Equal("a-2.vcdbs", UixWorldEditRules.SaveFileName("A", new HashSet<string> { "a.vcdbs" }.Contains));
        Assert.Equal("b.vcdbs", UixWorldEditRules.SaveFileName("b", taken.Contains));
    }

    [Fact]
    public void SaveFileName_ExistsNull_NoCollisionCheck()
        => Assert.Equal("a.vcdbs", UixWorldEditRules.SaveFileName("a", null));

    [Fact]
    public void SaveFileName_ExistsAlwaysTrue_Terminates()
    {
        string name = UixWorldEditRules.SaveFileName("x", _ => true);
        Assert.StartsWith("x-", name);
        Assert.EndsWith(".vcdbs", name);
    }

    [Fact]
    public void BackupFileName_StampFormat()
    {
        var when = new DateTime(2026, 12, 5, 9, 8, 7);
        Assert.Equal("world-bkp-2026-12-05_09-08-07.vcdbs", UixWorldEditRules.BackupFileName("world.vcdbs", when));
        Assert.Equal("world-bkp-2026-12-05_09-08-07.vcdbs", UixWorldEditRules.BackupFileName("world", when));
        Assert.Equal("-bkp-2026-12-05_09-08-07.vcdbs", UixWorldEditRules.BackupFileName(null, when));
    }

    [Fact]
    public void BackupFileName_24HourClock_InvariantCulture()
        => Assert.Equal("w-bkp-2026-01-02_23-59-00.vcdbs", UixWorldEditRules.BackupFileName("w.vcdbs", new DateTime(2026, 1, 2, 23, 59, 0)));

    // ---------- FileNameProblem / BlocksSave ----------

    [Theory]
    [InlineData(null, UixFileNameProblem.Empty)]
    [InlineData("", UixFileNameProblem.Empty)]
    [InlineData("   ", UixFileNameProblem.Empty)]
    [InlineData("a/b.vcdbs", UixFileNameProblem.Invalid)]
    [InlineData("a:b", UixFileNameProblem.Invalid)]
    [InlineData("a\\b.vcdbs", UixFileNameProblem.Invalid)]
    [InlineData("what?.vcdbs", UixFileNameProblem.Invalid)]
    [InlineData("a|b.vcdbs", UixFileNameProblem.Invalid)]
    [InlineData("world", UixFileNameProblem.Extension)]
    [InlineData("world.vcdb", UixFileNameProblem.Extension)]
    [InlineData("World.VCDBS", UixFileNameProblem.None)]
    [InlineData("  world.vcdbs  ", UixFileNameProblem.None)]
    public void FileNameProblem(string? name, UixFileNameProblem expected)
        => Assert.Equal(expected, UixWorldEditRules.FileNameProblem(name));

    [Theory]
    [InlineData(UixFileNameProblem.Empty, true)]
    [InlineData(UixFileNameProblem.Invalid, true)]
    [InlineData(UixFileNameProblem.Extension, false)]
    [InlineData(UixFileNameProblem.None, false)]
    public void BlocksSave_EmptyAndInvalidOnly(UixFileNameProblem problem, bool expected)
        => Assert.Equal(expected, UixWorldEditRules.BlocksSave(problem));

    // ---------- RowEnabled ----------

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, true)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    public void RowEnabled(bool isNewWorld, bool onlyDuringWorldCreate, bool expected)
        => Assert.Equal(expected, UixWorldEditRules.RowEnabled(isNewWorld, onlyDuringWorldCreate));

    // ---------- RandomWorldName ----------

    [Fact]
    public void RandomWorldName_FirstWords_PlayerNamePossessive()
    {
        Assert.Equal("Tobias' Adventure Tales", UixWorldEditRules.RandomWorldName("Tobias", false, _ => 0));
        Assert.Equal("Bobs Adventure Tales", UixWorldEditRules.RandomWorldName("Bob", false, _ => 0));
        Assert.Equal("Tyrons Adventure Tales", UixWorldEditRules.RandomWorldName(null, false, _ => 0));
        Assert.Equal("Tyrons Adventure Tales", UixWorldEditRules.RandomWorldName("", false, _ => 0));
    }

    [Fact]
    public void RandomWorldName_Creative_OwnWordLists()
    {
        Assert.Equal("Tyrons Test Place", UixWorldEditRules.RandomWorldName(null, true, _ => 0));
        Assert.Equal("Sunny Doodle World", UixWorldEditRules.RandomWorldName(null, true, n => n - 1));
        Assert.Equal("Sunny Hermit World", UixWorldEditRules.RandomWorldName(null, false, n => n - 1));
        var picks = new Queue<int>(new[] { 3, 1, 1 });
        Assert.Equal("Massive Superflat Lands", UixWorldEditRules.RandomWorldName(null, true, _ => picks.Dequeue()));
        var survivalPicks = new Queue<int>(new[] { 2, 2, 3 });
        Assert.Equal("Vintage Kingdom Story", UixWorldEditRules.RandomWorldName(null, false, _ => survivalPicks.Dequeue()));
    }

    [Fact]
    public void RandomWorldName_NextReceivesListLengths()
    {
        var survival = new List<int>();
        UixWorldEditRules.RandomWorldName("x", false, n => { survival.Add(n); return 0; });
        Assert.Equal(new[] { 11, 5, 5 }, survival);
        var creative = new List<int>();
        UixWorldEditRules.RandomWorldName("x", true, n => { creative.Add(n); return 0; });
        Assert.Equal(new[] { 11, 5, 4 }, creative);
    }

    [Fact]
    public void RandomWorldName_NextOutOfRange_Clamped()
    {
        Assert.Equal("Sunny Hermit World", UixWorldEditRules.RandomWorldName("x", false, _ => 999));
        Assert.Equal("Xs Adventure Tales", UixWorldEditRules.RandomWorldName("X", false, _ => -5));
    }

    [Fact]
    public void RandomWorldName_NullNext_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixWorldEditRules.RandomWorldName("x", false, null!));

    // ---------- ConfigValue / ConfigValueName ----------

    [Fact]
    public void ConfigValue_CustomOverPlaystyleOverDefault()
    {
        var playstyle = new Dictionary<string, string> { ["a"] = "p", ["b"] = "p" };
        var custom = new Dictionary<string, string> { ["a"] = "c" };
        Assert.Equal("c", UixWorldEditRules.ConfigValue("a", "d", playstyle, custom));
        Assert.Equal("p", UixWorldEditRules.ConfigValue("b", "d", playstyle, custom));
        Assert.Equal("d", UixWorldEditRules.ConfigValue("z", "d", playstyle, custom));
    }

    [Fact]
    public void ConfigValue_Nulls()
    {
        Assert.Equal("", UixWorldEditRules.ConfigValue("a", null, null, null));
        Assert.Equal("d", UixWorldEditRules.ConfigValue("a", "d", null, null));
        var customNull = new Dictionary<string, string> { ["a"] = null! };
        var playstyle = new Dictionary<string, string> { ["a"] = "p" };
        Assert.Equal("p", UixWorldEditRules.ConfigValue("a", "d", playstyle, customNull));
        Assert.Equal("d", UixWorldEditRules.ConfigValue("a", "d", new Dictionary<string, string> { ["a"] = null! }, null));
    }

    [Fact]
    public void ConfigValueName_FoundNotFoundShorterNamesNulls()
    {
        string[] values = { "a", "b", "c" };
        Assert.Equal("Bee", UixWorldEditRules.ConfigValueName(values, new[] { "Ay", "Bee", "Sea" }, "b"));
        Assert.Equal("zz", UixWorldEditRules.ConfigValueName(values, new[] { "Ay", "Bee", "Sea" }, "zz"));
        Assert.Equal("c", UixWorldEditRules.ConfigValueName(values, new[] { "Ay", "Bee" }, "c"));
        Assert.Equal("a", UixWorldEditRules.ConfigValueName(null, new[] { "Ay" }, "a"));
        Assert.Equal("a", UixWorldEditRules.ConfigValueName(values, null, "a"));
    }

    // ---------- MatchesSearch ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MatchesSearch_BlankQuery_MatchesEverything(string? query)
        => Assert.True(UixWorldEditRules.MatchesSearch(query, null, null));

    [Fact]
    public void MatchesSearch_LabelDescriptionOptions_CaseInsensitiveTrimmed()
    {
        Assert.True(UixWorldEditRules.MatchesSearch("storm", "Temporal storms", "x"));
        Assert.True(UixWorldEditRules.MatchesSearch("  TEMPORAL ", "Temporal storms", null));
        Assert.True(UixWorldEditRules.MatchesSearch("rift", "Label", "Rifts appear at night"));
        Assert.True(UixWorldEditRules.MatchesSearch("hardcore", "Death", "Penalty", new[] { "Keep", "Hardcore" }));
        Assert.False(UixWorldEditRules.MatchesSearch("hardcore", "Death", "Penalty", new[] { "Keep", "Drop" }));
        Assert.False(UixWorldEditRules.MatchesSearch("zzz", null, null, null));
        Assert.False(UixWorldEditRules.MatchesSearch("zzz", "a", "b", new string[] { null! }));
    }

    // ---------- SliderStops / NearestStop / SkipValues ----------

    [Fact]
    public void SliderStops_Range_Skips_SwappedBounds()
    {
        Assert.Equal(new[] { 0, 2, 4, 6, 8, 10 }, UixWorldEditRules.SliderStops(0, 10, 2, null));
        Assert.Equal(new[] { 0, 5, 10 }, UixWorldEditRules.SliderStops(10, 0, 5, null));
        Assert.Equal(new[] { 0, 6, 8, 10 }, UixWorldEditRules.SliderStops(0, 10, 2, new HashSet<int> { 2, 4 }));
        Assert.Equal(new[] { 0, 3 }, UixWorldEditRules.SliderStops(0, 4, 3, null));
    }

    [Fact]
    public void SliderStops_AllSkipped_IsMin_StepZeroIsOne()
    {
        Assert.Equal(new[] { 0 }, UixWorldEditRules.SliderStops(0, 4, 2, new HashSet<int> { 0, 2, 4 }));
        Assert.Equal(new[] { 0, 1, 2, 3 }, UixWorldEditRules.SliderStops(0, 3, 0, null));
        Assert.Equal(new[] { 7 }, UixWorldEditRules.SliderStops(7, 7, 1, null));
    }

    [Theory]
    [InlineData(5, 0)] // tie -> lower
    [InlineData(6, 1)]
    [InlineData(15, 1)] // tie -> lower
    [InlineData(100, 2)]
    [InlineData(-50, 0)]
    [InlineData(int.MinValue, 0)]
    [InlineData(int.MaxValue, 2)]
    public void NearestStop_TiesGoToTheLowerStop(int value, int expected)
        => Assert.Equal(expected, UixWorldEditRules.NearestStop(new[] { 0, 10, 20 }, value));

    [Fact]
    public void NearestStop_EmptyIsZero_NullThrows()
    {
        Assert.Equal(0, UixWorldEditRules.NearestStop(Array.Empty<int>(), 5));
        Assert.Throws<ArgumentNullException>(() => UixWorldEditRules.NearestStop(null!, 5));
    }

    [Fact]
    public void SkipValues_SingleAndRange()
    {
        Assert.Equal(new[] { 5 }, UixWorldEditRules.SkipValues(new[] { "5" }, 1m, 1m).OrderBy(v => v));
        Assert.Equal(new[] { 2, 4, 6 }, UixWorldEditRules.SkipValues(new[] { "2...6" }, 1m, 2m).OrderBy(v => v));
        Assert.Equal(new[] { 1, 2, 3, 5 }, UixWorldEditRules.SkipValues(new[] { "1...3", " 5 " }, 1m, 0m).OrderBy(v => v));
    }

    [Fact]
    public void SkipValues_DoubleRange_Multiplier10()
    {
        Assert.Equal(new[] { 5 }, UixWorldEditRules.SkipValues(new[] { "0.5" }, 10m, 0.1m).OrderBy(v => v));
        Assert.Equal(new[] { 5, 10, 15 }, UixWorldEditRules.SkipValues(new[] { "0.5...1.5" }, 10m, 0.5m).OrderBy(v => v));
    }

    [Fact]
    public void SkipValues_JunkIgnored_NullEmpty()
    {
        Assert.Empty(UixWorldEditRules.SkipValues(null, 1m, 1m));
        Assert.Equal(new[] { 7 }, UixWorldEditRules.SkipValues(new[] { "abc", "1...x", "", null!, "7" }, 1m, 1m).OrderBy(v => v));
    }
}
