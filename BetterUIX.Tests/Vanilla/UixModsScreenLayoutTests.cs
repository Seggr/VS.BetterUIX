using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// BetterMods Mods screen restyle (FEAT-0063) pure logic: <see cref="UixModsScreenLayout"/> (detail pane), <see cref="UixModCardLayout"/>
/// (BetterMods' card geometry), <see cref="UixModsScreenText"/> and <see cref="UixModsScreenContract"/>.
/// </summary>
public class UixModsScreenLayoutTests
{
    private const double Eps = 1e-6;

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Assert.True(
            Math.Abs(expected.X - actual.X) <= 1e-3f && Math.Abs(expected.Y - actual.Y) <= 1e-3f
            && Math.Abs(expected.Width - actual.Width) <= 1e-3f && Math.Abs(expected.Height - actual.Height) <= 1e-3f,
            $"expected {expected}, got {actual}");
    }

    [Fact]
    public void PaneExtent_IsGapPlusWidth()
    {
        Assert.Equal(UixModsScreenLayout.DetailGap + UixModsScreenLayout.DetailWidth, UixModsScreenLayout.PaneExtent);
        Assert.Equal(302d, UixModsScreenLayout.PaneExtent);
    }

    // ---------- AvailableWidthPx ----------

    [Theory]
    [InlineData(1280d, 1d, true, 947d)] // 1280 - (303 + 15) - 15
    [InlineData(1280d, 1d, false, 1250d)] // 1280 - 15 - 15
    [InlineData(1280d, 2d, true, 614d)] // 1280 - 636 - 30
    [InlineData(1280d, 2d, false, 1220d)]
    [InlineData(300d, 1d, true, 0d)] // clamped at 0
    [InlineData(1280d, double.NaN, true, 947d)]
    [InlineData(1280d, 0d, true, 947d)]
    [InlineData(1280d, -2d, true, 947d)]
    public void AvailableWidthPx(double window, double scale, bool sidebar, double expected)
    {
        Assert.Equal(expected, UixModsScreenLayout.AvailableWidthPx(window, scale, sidebar), 6);
    }

    // ---------- FitsDetail ----------

    [Theory]
    [InlineData(600d, 1000d, 469d, 1d, false)] // list too narrow
    [InlineData(600d, 1000d, 470d, 1d, true)]
    [InlineData(645d, 947d, 600d, 1d, true)] // exact fit: 645 + 302 = 947
    [InlineData(646d, 947d, 600d, 1d, false)]
    [InlineData(400d, 1004d, 600d, 2d, true)] // pane extent scaled: 400 + 604
    [InlineData(401d, 1004d, 600d, 2d, false)]
    [InlineData(double.NaN, 1000d, 600d, 1d, false)]
    [InlineData(600d, double.NaN, 600d, 1d, false)]
    [InlineData(600d, 1000d, double.NaN, 1d, false)]
    [InlineData(600d, double.PositiveInfinity, 600d, 1d, false)]
    public void FitsDetail(double dialog, double available, double list, double scale, bool expected)
    {
        Assert.Equal(expected, UixModsScreenLayout.FitsDetail(dialog, available, list, scale));
    }

    // ---------- DetailPlacement ----------

    [Fact]
    public void DetailPlacement_GrowZeroOrPositive()
    {
        Assert.Equal((610d, 2d), UixModsScreenLayout.DetailPlacement(600d, 900d));
        Assert.Equal((610d, 0d), UixModsScreenLayout.DetailPlacement(600d, 1000d));
        Assert.Equal((610d, 0d), UixModsScreenLayout.DetailPlacement(600d, 902d));
    }

    // ---------- Detail ----------

    [Fact]
    public void Detail_NoButtons_NoVersionRow()
    {
        UixModsDetailLayout d = UixModsScreenLayout.Detail(292d, 500d, 0, versionRow: false);
        NearRect(new UixRect(10f, 10f, 272f, 56f), d.Header);
        NearRect(new UixRect(10f, 72f, 272f, 28f), d.Toggle);
        Assert.Equal(default, d.Version);
        NearRect(new UixRect(10f, 106f, 272f, 384f), d.Body);
        Assert.Empty(d.Buttons);
    }

    [Fact]
    public void Detail_ThreeButtons_WithVersionRow_ButtonsAtTheBottom()
    {
        UixModsDetailLayout d = UixModsScreenLayout.Detail(292d, 500d, 3, versionRow: true);
        NearRect(new UixRect(10f, 106f, 272f, 28f), d.Version);
        Assert.Equal(3, d.Buttons.Count);
        NearRect(new UixRect(10f, 400f, 272f, 26f), d.Buttons[0]);
        NearRect(new UixRect(10f, 432f, 272f, 26f), d.Buttons[1]);
        NearRect(new UixRect(10f, 464f, 272f, 26f), d.Buttons[2]);
        NearRect(new UixRect(10f, 140f, 272f, 254f), d.Body);
    }

    [Fact]
    public void Detail_ShortPane_BodyZero_ButtonsStay()
    {
        UixModsDetailLayout d = UixModsScreenLayout.Detail(292d, 200d, 3, versionRow: true);
        Assert.Equal(0f, d.Body.Height);
        Assert.Equal(3, d.Buttons.Count);
        Assert.Equal(140f, d.Buttons[0].Y);
        Assert.Equal(204f, d.Buttons[2].Y);
    }

    [Fact]
    public void Detail_NegativeButtonsOrNarrow_Safe()
    {
        UixModsDetailLayout d = UixModsScreenLayout.Detail(10d, 500d, -2, versionRow: false);
        Assert.Empty(d.Buttons);
        Assert.Equal(0f, d.Header.Width);
    }

    // ---------- ClampScroll ----------

    [Theory]
    [InlineData(50d, 100d, 80d, 20d)]
    [InlineData(10d, 100d, 80d, 10d)]
    [InlineData(-5d, 100d, 80d, 0d)]
    [InlineData(double.NaN, 100d, 80d, 0d)]
    [InlineData(30d, 50d, 80d, 0d)] // content fits
    public void ClampScroll(double offset, double content, double viewport, double expected)
    {
        Assert.Equal(expected, UixModsScreenLayout.ClampScroll(offset, content, viewport), 6);
    }
}

public class UixModCardLayoutTests
{
    /// <summary>
    /// SC-03: the switched-off card's dim inset is <see cref="UixModCardLayout.DimInset"/> (2 units) in whole device px,
    /// R(2 * s): 1 -> 2, 1.125 -> R(2.25) = 2, 1.25 -> R(2.5) = 3, 1.375 -> R(2.75) = 3, 1.5 -> 3, 2 -> 4; an unusable scale is 1.
    /// </summary>
    [Theory]
    [InlineData(1d, 2f)]
    [InlineData(1.125d, 2f)]
    [InlineData(1.25d, 3f)]
    [InlineData(1.375d, 3f)]
    [InlineData(1.5d, 3f)]
    [InlineData(2d, 4f)]
    [InlineData(0d, 2f)]
    [InlineData(-1d, 2f)]
    [InlineData(double.NaN, 2f)]
    public void DimInsetPx_RoundedPerScale(double scale, float expectedPx)
    {
        Assert.Equal(2d, UixModCardLayout.DimInset);
        Assert.Equal(expectedPx, UixModCardLayout.DimInsetPx(scale));
    }

    /// <summary>
    /// DimRect(100, 50, 300, 73, split 260): card (100, 50, 300, 73); inset 2 at 1 / 1.125 gives (102, 52, 360 - 102, 73 - 4),
    /// inset 3 at 1.25 / 1.375 gives (103, 53, 360 - 103, 73 - 6).
    /// </summary>
    [Theory]
    [InlineData(1d, 102f, 52f, 258f, 69f)]
    [InlineData(1.125d, 102f, 52f, 258f, 69f)]
    [InlineData(1.25d, 103f, 53f, 257f, 67f)]
    [InlineData(1.375d, 103f, 53f, 257f, 67f)]
    public void DimRect_ExactPerScale(double scale, float x, float y, float w, float h)
    {
        Assert.Equal(new UixRect(x, y, w, h), UixModCardLayout.DimRect(100f, 50f, 300f, 73f, 260f, scale));
    }

    [Fact]
    public void DimRect_FractionalCard_EdgesSnappedSplitRounded()
    {
        // Card (100.4, 50.6, 300.2, 72.7) snaps to left 100, top 51, bottom R(123.3) = 123 (height 72); split right R(359.9) = 360;
        // inset 3 at 1.25: (103, 54, 360 - 103, 72 - 6).
        Assert.Equal(new UixRect(103f, 54f, 257f, 66f), UixModCardLayout.DimRect(100.4f, 50.6f, 300.2f, 72.7f, 259.5f, 1.25));
    }

    [Theory]
    [InlineData(1f, 73f)]   // split left of the inset: width 0
    [InlineData(260f, 3f)]  // card shorter than both insets: height 0
    public void DimRect_NeverNegative(float split, float outerH)
    {
        UixRect r = UixModCardLayout.DimRect(100f, 50f, 300f, outerH, split, 1d);
        Assert.True(r.Width >= 0f && r.Height >= 0f, $"{r}");
    }

    [Theory]
    [InlineData(1d)]
    [InlineData(1.125d)]
    [InlineData(1.25d)]
    [InlineData(1.375d)]
    [InlineData(1.5d)]
    [InlineData(2d)]
    public void DimRect_WholePixelsInsideTheCard(double scale)
    {
        UixRect r = UixModCardLayout.DimRect(100f, 50f, 300.4f, 73.6f, 259.7f, scale);
        UixRect card = UixPixel.Snap(new UixRect(100f, 50f, 300.4f, 73.6f));
        foreach (float v in new[] { r.X, r.Y, r.Width, r.Height })
        {
            Assert.Equal(MathF.Floor(v), v);
        }
        float inset = UixModCardLayout.DimInsetPx(scale);
        Assert.Equal(card.X + inset, r.X);
        Assert.Equal(card.Y + inset, r.Y);
        Assert.Equal(card.Bottom - inset, r.Bottom);
        Assert.True(r.Right <= card.Right);
    }

    [Fact]
    public void ModsCardPatch_DrawsTheDimOverlayThroughDimRect()
    {
        string root = BetterUIX.Tests.Theme.MainMenuPlaygroundJsSyncTests.FindRepoRoot();
        string path = System.IO.Path.Combine(root, "BetterUIX", "Vanilla", "MainMenu", "ModsScreen", "ModsCardPatch.cs");
        Assert.True(System.IO.File.Exists(path), $"Missing {path}");
        string src = System.Text.RegularExpressions.Regex.Replace(System.IO.File.ReadAllText(path), @"\s+", "");
        Assert.Contains("UixModCardLayout.DimRect(", src);
    }

    [Theory]
    [InlineData(1d, 94d)]
    [InlineData(2d, 89d)]
    [InlineData(0.5d, 104d)]
    [InlineData(double.NaN, 94d)]
    [InlineData(4d, 86.5d)]
    public void MinRowHeight_MatchesBetterMods(double scale, double expected)
    {
        Assert.Equal(expected, UixModCardLayout.MinRowHeight(scale), 6);
        Assert.True(UixModCardLayout.MinRowHeight(scale) >= UixModCardLayout.VanillaMinRowHeight);
    }

    [Fact]
    public void MinRowHeight_LargeScale_ApproachesIconMinusPadding()
    {
        // 88 - 4 + 10 / scale: tends to 84 (always above vanilla's 73).
        Assert.Equal(84.01d, UixModCardLayout.MinRowHeight(1000d), 6);
    }

    [Theory]
    [InlineData(1d, 88)]
    [InlineData(1.5d, 132)]
    [InlineData(2d, 176)]
    [InlineData(0d, 88)]
    [InlineData(double.NaN, 88)]
    [InlineData(1.25d, 110)]
    public void IconPx(double scale, int expected)
    {
        Assert.Equal(expected, UixModCardLayout.IconPx(scale));
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(-1d)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void IconPx_MinRowHeight_InvalidScale_FallBackToScaleOne(double scale)
    {
        Assert.Equal(88, UixModCardLayout.IconPx(scale));
        Assert.Equal(UixModCardLayout.IconPx(1d), UixModCardLayout.IconPx(scale));
        Assert.Equal(94d, UixModCardLayout.MinRowHeight(scale), 6);
        Assert.Equal(UixModCardLayout.MinRowHeight(1d), UixModCardLayout.MinRowHeight(scale));
    }

    [Theory]
    [InlineData(0.005d)]
    [InlineData(0.01d)]
    [InlineData(1e-9d)]
    [InlineData(double.Epsilon)]
    public void IconPx_MinRowHeight_ClickSplit_TinyScale_UseScaleOneValues(double scale)
    {
        // At or below UixPixel.MinScale the GUI scale is unusable (10 / scale would explode the row height).
        Assert.Equal(UixModCardLayout.IconPx(1d), UixModCardLayout.IconPx(scale));
        Assert.Equal(88, UixModCardLayout.IconPx(scale));
        Assert.Equal(UixModCardLayout.MinRowHeight(1d), UixModCardLayout.MinRowHeight(scale));
        Assert.Equal(94d, UixModCardLayout.MinRowHeight(scale), 6);
        Assert.Equal(UixModCardLayout.ClickSplit(500d, 1d), UixModCardLayout.ClickSplit(500d, scale));
        Assert.Equal(460d, UixModCardLayout.ClickSplit(500d, scale), 6);
    }

    [Fact]
    public void MinRowHeight_JustAboveMinScale_IsScaled()
    {
        // 0.011 passes SafeScale: 84 + 10 / 0.011.
        Assert.Equal(84d + 10d / 0.011d, UixModCardLayout.MinRowHeight(0.011d), 6);
        Assert.Equal(500d - 40d * 0.011d, UixModCardLayout.ClickSplit(500d, 0.011d), 6);
    }

    [Fact]
    public void Icon_AtTruncatedPaddingPlusOffset()
    {
        Assert.Equal(new UixRect(9f, 9f, 88f, 88f), UixModCardLayout.Icon(4.6d, 4.2d, 1d));
        Assert.Equal(new UixRect(13f, 13f, 176f, 176f), UixModCardLayout.Icon(8d, 8d, 2d));
    }

    [Fact]
    public void TextIndent_RawGapNotScaled()
    {
        Assert.Equal(107d, UixModCardLayout.TextIndent(4d, true, 1d), 6);
        Assert.Equal(4d, UixModCardLayout.TextIndent(4d, false, 1d), 6);
        Assert.Equal(8d + 176d + 15d, UixModCardLayout.TextIndent(8d, true, 2d), 6);
    }

    [Fact]
    public void ClickSplit_And_ContentRight()
    {
        Assert.Equal(460d, UixModCardLayout.ClickSplit(500d, 1d), 6);
        Assert.Equal(420d, UixModCardLayout.ClickSplit(500d, 2d), 6);
        Assert.Equal(454d, UixModCardLayout.ContentRight(4d, 500d, 1d), 6);
        // Clamped to the click split.
        Assert.Equal(460d, UixModCardLayout.ContentRight(20d, 500d, 1d), 6);
    }

    [Fact]
    public void TopLine()
    {
        Assert.Equal(20.5d, UixModCardLayout.TopLineCentre(4d, 1d), 6);
        Assert.Equal(33d, UixModCardLayout.TopLineBottom(4d, 1d), 6);
        Assert.Equal(8d + 25d, UixModCardLayout.TopLineCentre(4d, 2d), 6);
        Assert.Equal(8d + 50d, UixModCardLayout.TopLineBottom(4d, 2d), 6);
    }

    [Fact]
    public void ButtonRow_AlignedToTheIconBottom()
    {
        (double Top, double Height)? row = UixModCardLayout.ButtonRow(4d, 102d, 20d, 1d);
        Assert.NotNull(row);
        Assert.Equal(71d, row!.Value.Top, 6);
        Assert.Equal(26d, row.Value.Height, 6);
    }

    [Fact]
    public void ButtonRow_ShortCard_BottomEdgeWins()
    {
        (double Top, double Height)? row = UixModCardLayout.ButtonRow(4d, 80d, 10d, 1d);
        Assert.NotNull(row);
        Assert.Equal(75d - 16d, row!.Value.Top, 6);
    }

    [Fact]
    public void ButtonRow_CrossingTheTopLine_Null()
    {
        Assert.Null(UixModCardLayout.ButtonRow(4d, 50d, 20d, 1d));
    }

    [Fact]
    public void MiddleCentre()
    {
        Assert.Equal(52d, UixModCardLayout.MiddleCentre(4d, 102d, 71d, 1d), 6);
        Assert.Equal(65.5d, UixModCardLayout.MiddleCentre(4d, 102d, null, 1d), 6);
        // A button row at or above the top line is ignored.
        Assert.Equal(65.5d, UixModCardLayout.MiddleCentre(4d, 102d, 20d, 1d), 6);
    }

    [Fact]
    public void SwitchScale_Is75Percent()
    {
        Assert.Equal(0.75d, UixModCardLayout.SwitchScale);
        Assert.Equal(36d, UixModCardLayout.SwitchSquare);
    }

    [Theory]
    [InlineData(1d)]
    [InlineData(2d)]
    [InlineData(1.5d)]
    public void Switch_75Percent_RightAlignedToTheOldSquare_CentredOnTheTopLine(double scale)
    {
        UixRect r = UixModCardLayout.Switch(4d, 4d, 500d, scale);
        double box = UixModCardLayout.SwitchBox * scale;
        double cx = 4d + 500d - box - 4d * scale + box / 2d;
        double cy = 8d + box / 2d;
        double oldRight = cx + UixModCardLayout.SwitchSquare * scale / 2d;
        Assert.Equal(UixModCardLayout.SwitchSquare * UixModCardLayout.SwitchScale * scale, r.Width, 3);
        Assert.Equal(r.Width, r.Height, 3);
        Assert.Equal(oldRight, r.X + r.Width, 3);
        Assert.Equal(cy, r.Y + r.Height / 2d, 3);
        Assert.Equal(UixModCardLayout.TopLineCentre(4d, scale), r.Y + r.Height / 2d, 3);
    }

    [Fact]
    public void Switch_Scale1_Exact()
    {
        // Box centre (487.5, 20.5); old 36 px square right edge 505.5; 27 px square right-aligned to it.
        Assert.Equal(new UixRect(478.5f, 7f, 27f, 27f), UixModCardLayout.Switch(4d, 4d, 500d, 1d));
    }

    [Fact]
    public void Switch_Scale2_Exact()
    {
        // Box 50, centre (504 - 58 + 25 = 471, 8 + 25 = 33); old 72 px square right edge 507; 54 px square.
        Assert.Equal(new UixRect(453f, 6f, 54f, 54f), UixModCardLayout.Switch(4d, 4d, 500d, 2d));
    }

    [Fact]
    public void Switch_StaysInsideTheOnOffClickColumn()
    {
        UixRect r = UixModCardLayout.Switch(4d, 4d, 500d, 1d);
        Assert.True(r.X >= 4d + UixModCardLayout.ClickSplit(500d, 1d), $"switch x {r.X} left of the click split");
    }

    [Fact]
    public void Switch_InvalidScale_FallsBackTo1()
    {
        Assert.Equal(UixModCardLayout.Switch(4d, 4d, 500d, 1d), UixModCardLayout.Switch(4d, 4d, 500d, double.NaN));
        Assert.Equal(UixModCardLayout.Switch(4d, 4d, 500d, 1d), UixModCardLayout.Switch(4d, 4d, 500d, 0d));
    }

    [Fact]
    public void MiddleLine_AuthorsAndDescription()
    {
        Assert.Equal("Alice, Bob - Desc line", UixModCardLayout.MiddleLine(new[] { "Alice", "Bob" }, "Desc line\nsecond"));
        Assert.Equal("x", UixModCardLayout.MiddleLine(null, "x"));
        Assert.Equal("", UixModCardLayout.MiddleLine(Array.Empty<string>(), ""));
        Assert.Equal("", UixModCardLayout.MiddleLine(null, null));
        Assert.Equal("A", UixModCardLayout.MiddleLine(new[] { "  A  \nB" }, null));
        Assert.Equal("d", UixModCardLayout.MiddleLine(new[] { "", "  ", "\nhidden" }, "d"));
        Assert.Equal("A, C", UixModCardLayout.MiddleLine(new[] { "A", "", "C" }, "   "));
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("  hi  ", "hi")]
    [InlineData("a\r\nb", "a")]
    [InlineData("first\rsecond", "first")]
    [InlineData("\nsecond", "")]
    public void FirstLine(string? text, string expected)
    {
        Assert.Equal(expected, UixModCardLayout.FirstLine(text));
    }
}

public class UixModsScreenTextTests
{
    [Fact]
    public void Texts()
    {
        Assert.Equal("Installed mods", UixModsScreenText.Heading);
        Assert.Equal("Restart needed - version changed", UixModsScreenText.RestartVersion);
        Assert.Equal("Restart needed - mod turned off", UixModsScreenText.RestartTurnedOff);
        Assert.Equal("Not saving - config unreadable", UixModsScreenText.ReadOnly);
        Assert.Equal("Add Shortcut failed", UixModsScreenText.ShortcutFailed);
        Assert.Equal("Filter mods", UixModsScreenText.FilterPlaceholder);
        Assert.Equal("Apply Profile", UixModsScreenText.Apply);
    }

    [Theory]
    [InlineData(UixModsScreenText.ReadOnly, UixModsTone.Danger)]
    [InlineData(UixModsScreenText.ShortcutFailed, UixModsTone.Danger)]
    [InlineData(UixModsScreenText.RestartVersion, UixModsTone.Warning)]
    [InlineData(UixModsScreenText.RestartTurnedOff, UixModsTone.Warning)]
    [InlineData("Something else", UixModsTone.Warning)]
    [InlineData("", UixModsTone.Warning)]
    [InlineData(null, UixModsTone.Warning)]
    [InlineData("not saving - config unreadable", UixModsTone.Warning)] // exact match only
    public void NoticeTone(string? notice, UixModsTone expected)
    {
        Assert.Equal(expected, UixModsScreenText.NoticeTone(notice));
    }

    [Theory]
    [InlineData(UixModsScreenText.ReadOnly, false, UixModsTone.Danger)]
    [InlineData(UixModsScreenText.ReadOnly, true, UixModsTone.Danger)]
    [InlineData(UixModsScreenText.ShortcutFailed, false, UixModsTone.Danger)]
    [InlineData(UixModsScreenText.ShortcutFailed, true, UixModsTone.Danger)]
    [InlineData("Kein Speichern: Konfig unlesbar", false, UixModsTone.Warning)]
    [InlineData("Kein Speichern: Konfig unlesbar", true, UixModsTone.Danger)]
    [InlineData(null, false, UixModsTone.Warning)]
    [InlineData(null, true, UixModsTone.Danger)]
    public void NoticeTone_ErrorColourOrEnglishError_IsDanger(string? notice, bool errorColoured, UixModsTone expected)
        => Assert.Equal(expected, UixModsScreenText.NoticeTone(notice, errorColoured));
}

public class UixModsScreenContractTests
{
    [Fact]
    public void Members_30_Distinct_AllBetterModsTypes()
    {
        Assert.Equal(30, UixModsScreenContract.Members.Count);
        Assert.Equal(30, UixModsScreenContract.Members.Distinct().Count());
        Assert.All(UixModsScreenContract.Members, m => Assert.StartsWith("BetterMods.", m.Type));
        Assert.All(UixModsScreenContract.Members, m => Assert.False(string.IsNullOrWhiteSpace(m.Member)));
    }

    /// <summary>BetterMods' language-free data is optional: a BetterMods without it must keep the restyle (the English texts decide then).</summary>
    [Fact]
    public void LanguageFreeMembers_AreNotRequired()
    {
        string[] optional =
        {
            UixModsScreenContract.ModCardButtonActionKind, UixModsScreenContract.ModCardButtonBusy, UixModsScreenContract.ModCardButtonUpdateVersion,
            UixModsScreenContract.UpdateButtonInstalls,
        };
        Assert.Equal(new[] { "Kind", "Busy", "UpdateVersion", "UpdateButtonInstalls" }, optional);
        Assert.DoesNotContain(UixModsScreenContract.Members, m => optional.Contains(m.Member));
    }

    [Fact]
    public void Missing_AllPresent_Empty()
    {
        Assert.Empty(UixModsScreenContract.Missing((_, _) => true));
    }

    [Fact]
    public void Missing_AllAbsent_EveryMember_InOrder()
    {
        string[] expected = UixModsScreenContract.Members.Select(m => m.Type + "." + m.Member).ToArray();
        Assert.Equal(expected, UixModsScreenContract.Missing((_, _) => false));
    }

    [Fact]
    public void Missing_OneAbsent_ThatPair()
    {
        IReadOnlyList<string> missing = UixModsScreenContract.Missing((t, m) => !(t == UixModsScreenContract.ModCard && m == "Layout"));
        Assert.Equal(new[] { "BetterMods.Gui.ModCard.Layout" }, missing);
    }

    [Fact]
    public void Missing_ThrowingResolver_CountedMissing_OthersStillChecked()
    {
        IReadOnlyList<string> missing = UixModsScreenContract.Missing((t, m) =>
            t == UixModsScreenContract.PopupClickGate ? throw new InvalidOperationException("boom") : true);
        Assert.Equal(new[] { "BetterMods.Gui.PopupClickGate.ClickConsumed" }, missing);
    }

    [Fact]
    public void Missing_NullResolver_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModsScreenContract.Missing(null!));
    }
}
