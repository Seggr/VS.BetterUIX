using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>Main menu Worlds window (FEAT-0061) layout: <see cref="UixWorldsWindowLayout"/> and <see cref="UixWorldsListLayout"/>.</summary>
public class UixWorldsWindowLayoutTests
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

    // ---------- WindowRect ----------

    [Fact]
    public void WindowRect_1280x720_Scale1_900x640()
    {
        NearRect(new UixRect(341.5f, 24f, 900f, 640f), UixWorldsWindowLayout.WindowRect(1280f, 720f, 1f, 303f, 32f));
    }

    [Fact]
    public void WindowRect_1920x1080_Scale1_900x680()
    {
        UixRect r = UixWorldsWindowLayout.WindowRect(1920f, 1080f, 1f, 303f, 32f);
        NearRect(new UixRect(303f + (1617f - 900f) / 2f, (1048f - 680f) / 2f, 900f, 680f), r);
    }

    [Fact]
    public void WindowRect_1920x1080_Scale2_609x460_AtX327()
    {
        NearRect(new UixRect(327f, 24f, 609f, 460f), UixWorldsWindowLayout.WindowRect(1920f, 1080f, 2f, 606f, 64f));
    }

    [Fact]
    public void WindowRect_2560x1440_Scale2_900x640()
    {
        UixRect r = UixWorldsWindowLayout.WindowRect(2560f, 1440f, 2f, 606f, 64f);
        Near(900f, r.Width);
        Near(640f, r.Height);
        Near(303f + (977f - 900f) / 2f, r.X);
        Near(24f, r.Y);
    }

    [Fact]
    public void WindowRect_SmallArea_MarginEatenBeforeTheMinimum()
    {
        // Area 580 x 430: minus the margins 532 x 382 is below the minimum, so the window is the minimum and the margin shrinks.
        UixRect r = UixWorldsWindowLayout.WindowRect(303f + 580f, 430f + 32f, 1f, 303f, 32f);
        NearRect(new UixRect(313f, 15f, UixWorldsWindowLayout.MinWidth, UixWorldsWindowLayout.MinHeight), r);
    }

    [Fact]
    public void WindowRect_TinyArea_WindowIsTheArea()
    {
        UixRect r = UixWorldsWindowLayout.WindowRect(400f, 300f, 1f, 303f, 32f);
        NearRect(new UixRect(303f, 0f, 97f, 268f), r);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.PositiveInfinity)]
    public void WindowRect_InvalidScale_TreatedAsOne(float scale)
    {
        Assert.Equal(UixWorldsWindowLayout.WindowRect(1280f, 720f, 1f, 303f, 32f), UixWorldsWindowLayout.WindowRect(1280f, 720f, scale, 303f, 32f));
    }

    [Fact]
    public void WindowRect_NaNOrNegativeInputs_CountAsZero()
    {
        NearRect(new UixRect(0f, 0f, 0f, 0f), UixWorldsWindowLayout.WindowRect(float.NaN, float.NaN, float.NaN, float.NaN, float.NaN));
        Assert.Equal(UixWorldsWindowLayout.WindowRect(1280f, 720f, 1f, 0f, 0f), UixWorldsWindowLayout.WindowRect(1280f, 720f, 1f, -50f, float.NaN));
        NearRect(new UixRect(0f, 0f, 0f, 0f), UixWorldsWindowLayout.WindowRect(-1280f, -720f, 1f, 0f, 0f));
    }

    [Fact]
    public void WindowRect_NeverLeavesTheArea()
    {
        foreach ((float w, float h, float s) in new[] { (800f, 600f, 1f), (1024f, 768f, 1f), (1366f, 768f, 1.5f), (3840f, 2160f, 3f), (1000f, 600f, 2f) })
        {
            float side = 303f * s;
            float bar = 32f * s;
            UixRect r = UixWorldsWindowLayout.WindowRect(w, h, s, side, bar);
            Assert.True(r.X >= side / s - Eps && r.Y >= -Eps, $"{w}x{h}@{s}: {r}");
            Assert.True(r.Right <= w / s + Eps && r.Bottom <= (h - bar) / s + Eps, $"{w}x{h}@{s}: {r}");
            Assert.True(r.Width <= UixWorldsWindowLayout.MaxWidth && r.Height <= UixWorldsWindowLayout.MaxHeight);
        }
    }

    // ---------- Shell / Pane ----------

    [Fact]
    public void Shell_900x640()
    {
        UixWorldsShell s = UixWorldsWindowLayout.Shell(900f, 640f);
        NearRect(new UixRect(0f, 0f, 900f, 26f), s.TitleBar);
        NearRect(new UixRect(10f, 32f, 880f, 34f), s.Tabs);
        NearRect(new UixRect(10f, 76f, 880f, 510f), s.Content);
        NearRect(new UixRect(10f, 596f, 880f, 34f), s.Footer);
    }

    [Fact]
    public void Shell_Degenerate_NoNegativeSizes()
    {
        UixWorldsShell s = UixWorldsWindowLayout.Shell(0f, 0f);
        Assert.True(s.Tabs.Width >= 0f && s.Content.Width >= 0f && s.Content.Height >= 0f);
    }

    [Fact]
    public void Pane_NoExtra_NoDetail()
    {
        UixWorldsPane p = UixWorldsWindowLayout.Pane(900f, 640f);
        NearRect(new UixRect(10f, 76f, 880f, 34f), p.Toolbar);
        Near(0f, p.Extra.Height);
        NearRect(new UixRect(10f, 118f, 880f, 468f), p.List);
        Near(0f, p.Detail.Width);
        Near(p.List.Right, p.Detail.X);
    }

    [Fact]
    public void Pane_ExtraRow_PushesTheListDown()
    {
        UixWorldsPane p = UixWorldsWindowLayout.Pane(900f, 640f, extraHeight: UixWorldsWindowLayout.AlertHeight);
        NearRect(new UixRect(10f, 118f, 880f, 40f), p.Extra);
        NearRect(new UixRect(10f, 166f, 880f, 420f), p.List);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    public void Pane_InvalidExtra_NoExtraRow(float extra)
    {
        Assert.Equal(UixWorldsWindowLayout.Pane(900f, 640f), UixWorldsWindowLayout.Pane(900f, 640f, extra));
    }

    [Fact]
    public void Pane_Detail_ClampedToMax()
    {
        // 880 * 0.42 = 369.6 -> 370 -> clamped to 320.
        UixWorldsPane p = UixWorldsWindowLayout.Pane(900f, 640f, detail: true);
        NearRect(new UixRect(10f, 118f, 550f, 468f), p.List);
        NearRect(new UixRect(570f, 118f, 320f, 468f), p.Detail);
    }

    [Fact]
    public void Pane_Detail_ClampedToMin()
    {
        // 540 * 0.42 = 226.8 -> 227 -> clamped to 240.
        UixWorldsPane p = UixWorldsWindowLayout.Pane(560f, 400f, detail: true);
        Near(240f, p.Detail.Width);
        Near(290f, p.List.Width);
        Near(310f, p.Detail.X);
    }

    [Fact]
    public void Pane_Detail_RatioBetweenTheClamps()
    {
        // Content 700: 700 * 0.42 = 294.
        UixWorldsPane p = UixWorldsWindowLayout.Pane(720f, 500f, detail: true);
        Near(294f, p.Detail.Width);
        Near(700f - 294f - UixWorldsPublicLayout.DetailGap, p.List.Width);
        Near(p.List.Right + UixWorldsPublicLayout.DetailGap, p.Detail.X);
    }

    // ---------- Toolbar ----------

    [Fact]
    public void Toolbar_Default_SearchCountSort()
    {
        UixWorldsToolbar t = UixWorldsWindowLayout.Toolbar(new UixRect(10f, 76f, 880f, 34f));
        Near(0f, t.Lead.Width);
        NearRect(new UixRect(10f, 76f, 260f, 34f), t.Search);
        NearRect(new UixRect(282f, 76f, 416f, 34f), t.Count);
        NearRect(new UixRect(710f, 76f, 180f, 34f), t.Trailing);
    }

    [Fact]
    public void Toolbar_LeadButton_ShiftsSearch()
    {
        UixWorldsToolbar t = UixWorldsWindowLayout.Toolbar(new UixRect(10f, 76f, 880f, 34f), leadWidth: 124f);
        NearRect(new UixRect(10f, 76f, 124f, 34f), t.Lead);
        Near(142f, t.Search.X);
        Near(260f, t.Search.Width);
        Near(414f, t.Count.X);
    }

    [Fact]
    public void Toolbar_Narrow_TrailingAtMostAThird_SearchAtMostHalf()
    {
        UixWorldsToolbar t = UixWorldsWindowLayout.Toolbar(new UixRect(10f, 0f, 300f, 34f));
        NearRect(new UixRect(210f, 0f, 100f, 34f), t.Trailing);
        NearRect(new UixRect(10f, 0f, 100f, 34f), t.Search);
        Assert.True(t.Count.Width >= 0f);
    }

    [Fact]
    public void Toolbar_ZeroTrailing_SearchUsesDefault()
    {
        UixWorldsToolbar t = UixWorldsWindowLayout.Toolbar(new UixRect(0f, 0f, 880f, 34f), trailingWidth: 0f);
        Near(0f, t.Trailing.Width);
        Near(880f, t.Trailing.X);
        Near(UixWorldsWindowLayout.SearchWidth, t.Search.Width);
    }

    // ---------- Footer ----------

    private static readonly float[] MpLeft = { 150f, 140f, 34f };
    private static readonly float[] MpRight = { 130f, 132f };

    [Fact]
    public void Footer_Compact_At589()
    {
        UixWorldsFooter f = UixWorldsWindowLayout.Footer(new UixRect(10f, 0f, 589f, 34f), MpLeft, MpRight);
        Assert.True(f.Compact);
        Assert.All(f.Left, r => Near(UixWorldsWindowLayout.IconButtonSize, r.Width));
        Near(10f, f.Left[0].X);
        Near(54f, f.Left[1].X);
        Near(98f, f.Left[2].X);
        // Right buttons keep their widths; the primary (last) is rightmost, flush with the footer.
        NearRect(new UixRect(327f, 0f, 130f, 34f), f.Right[0]);
        NearRect(new UixRect(467f, 0f, 132f, 34f), f.Right[1]);
        Near(599f, f.Right[^1].Right);
    }

    [Fact]
    public void Footer_NotCompact_At653()
    {
        UixWorldsFooter f = UixWorldsWindowLayout.Footer(new UixRect(10f, 0f, 653f, 34f), MpLeft, MpRight);
        Assert.False(f.Compact);
        Assert.Equal(MpLeft, f.Left.Select(r => r.Width).ToArray());
        Near(170f, f.Left[1].X);
        Near(663f, f.Right[^1].Right);
        Assert.True(f.Left[^1].Right + UixWorldsWindowLayout.FooterButtonGap <= f.Right[0].X + Eps);
    }

    [Fact]
    public void Footer_ExactFit_NotCompact()
    {
        // 150 + 140 + 34 + 2 gaps + gap + 130 + 132 + gap = 626.
        Assert.False(UixWorldsWindowLayout.Footer(new UixRect(0f, 0f, 626f, 34f), MpLeft, MpRight).Compact);
        Assert.True(UixWorldsWindowLayout.Footer(new UixRect(0f, 0f, 625.9f, 34f), MpLeft, MpRight).Compact);
    }

    [Fact]
    public void Footer_OneSideEmpty_NoBetweenGap()
    {
        UixWorldsFooter f = UixWorldsWindowLayout.Footer(new UixRect(0f, 0f, 272f, 34f), Array.Empty<float>(), MpRight);
        Assert.False(f.Compact);
        Assert.Empty(f.Left);
        Near(0f, f.Right[0].X);
    }

    [Fact]
    public void Footer_NullLists_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixWorldsWindowLayout.Footer(default, null!, MpRight));
        Assert.Throws<ArgumentNullException>(() => UixWorldsWindowLayout.Footer(default, MpLeft, null!));
    }

    // ---------- Rows / Row / HitTest / RowAt / ScrollToRow ----------

    [Fact]
    public void Rows_Fitting_NoGutter()
    {
        UixWorldsRows r = UixWorldsListLayout.Rows(3, 500f, 400f);
        Assert.False(r.Scrolls);
        Near(3f * 56f + 2f * 4f + 8f, r.ContentHeight);
        Assert.Equal(3, r.Rows.Length);
        NearRect(new UixRect(4f, 64f, 492f, 56f), r.Rows[1]);
    }

    [Fact]
    public void Rows_Overflowing_GutterReserved()
    {
        UixWorldsRows r = UixWorldsListLayout.Rows(10, 500f, 400f);
        Assert.True(r.Scrolls);
        Near(604f, r.ContentHeight);
        Assert.All(r.Rows, row => Near(480f, row.Width));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Rows_NoItems_Empty(int count)
    {
        UixWorldsRows r = UixWorldsListLayout.Rows(count, 500f, 400f);
        Assert.Empty(r.Rows);
        Near(0f, r.ContentHeight);
        Assert.False(r.Scrolls);
    }

    [Fact]
    public void Row_Editable_PenInEditZone_PlayLeftOfIt()
    {
        UixWorldsRow r = UixWorldsListLayout.Row(480f);
        NearRect(new UixRect(10f, 10f, 36f, 36f), r.Icon);
        NearRect(new UixRect(440f, 0f, 40f, 56f), r.EditZone);
        NearRect(new UixRect(445f, 13f, 30f, 30f), r.Edit);
        NearRect(new UixRect(411f, 13f, 30f, 30f), r.Play);
        NearRect(new UixRect(58f, 0f, 347f, 56f), r.Text);
    }

    [Fact]
    public void Row_NotEditable_JoinWhereThePenWouldBe()
    {
        UixWorldsRow r = UixWorldsListLayout.Row(480f, editable: false);
        NearRect(new UixRect(445f, 13f, 30f, 30f), r.Play);
        Assert.Equal(default, r.Edit);
        Assert.Equal(default, r.EditZone);
        Near(381f, r.Text.Width);
    }

    [Fact]
    public void Row_Tiny_TextWidthNeverNegative()
    {
        Assert.True(UixWorldsListLayout.Row(20f).Text.Width >= 0f);
        Assert.True(UixWorldsListLayout.Row(float.NaN).Text.Width >= 0f);
    }

    [Theory]
    [InlineData(441f, 30f, true, UixWorldsRowPart.Edit)]
    [InlineData(479f, 2f, true, UixWorldsRowPart.Edit)]
    [InlineData(440f, 20f, true, UixWorldsRowPart.Play)] // the edit boundary itself is not the edit zone (x > w - 40)
    [InlineData(411f, 13f, true, UixWorldsRowPart.Play)]
    [InlineData(410.9f, 20f, true, UixWorldsRowPart.Row)]
    [InlineData(420f, 43f, true, UixWorldsRowPart.Row)] // play rect bottom is exclusive
    [InlineData(420f, 5f, true, UixWorldsRowPart.Row)]
    [InlineData(100f, 28f, true, UixWorldsRowPart.Row)]
    [InlineData(460f, 20f, false, UixWorldsRowPart.Play)]
    [InlineData(478f, 20f, false, UixWorldsRowPart.Row)]
    [InlineData(420f, 20f, false, UixWorldsRowPart.Row)]
    public void HitTest(float x, float y, bool editable, UixWorldsRowPart expected)
    {
        Assert.Equal(expected, UixWorldsListLayout.HitTest(480f, x, y, editable));
    }

    [Theory]
    [InlineData(3.9f, 5, -1)]
    [InlineData(4f, 5, 0)]
    [InlineData(59.9f, 5, 0)]
    [InlineData(60f, 5, -1)] // gap
    [InlineData(63.9f, 5, -1)] // gap
    [InlineData(64f, 5, 1)]
    [InlineData(124f, 2, -1)] // past the last row
    [InlineData(10f, 0, -1)]
    [InlineData(float.NaN, 5, -1)]
    [InlineData(-10f, 5, -1)]
    public void RowAt(float y, int count, int expected)
    {
        Assert.Equal(expected, UixWorldsListLayout.RowAt(y, count));
    }

    [Theory]
    [InlineData(0, 100f, 0f)] // above the view: scroll up
    [InlineData(5, 0f, 164f)] // below the view: scroll down just enough
    [InlineData(9, 0f, 404f)] // last row: clamped to the max
    [InlineData(2, 100f, 100f)] // already visible: unchanged
    [InlineData(-1, 500f, 404f)] // no row: current offset clamped
    [InlineData(-1, float.NaN, 0f)]
    public void ScrollToRow(int index, float current, float expected)
    {
        Near(expected, UixWorldsListLayout.ScrollToRow(index, current, 200f, 604f));
    }

    [Fact]
    public void ScrollToRow_ContentFits_AlwaysZero()
    {
        Near(0f, UixWorldsListLayout.ScrollToRow(2, 50f, 400f, 184f));
    }
}

/// <summary>Main menu Worlds window (FEAT-0061) list logic: <see cref="UixWorldListFormat"/>.</summary>
public class UixWorldListFormatTests
{
    // ---------- PrettyTime / FormatSize / FormatLastPlayed ----------

    [Theory]
    [InlineData(-5, "0 seconds")]
    [InlineData(0, "0 seconds")]
    [InlineData(59, "59 seconds")]
    [InlineData(60, "1 minutes, 0 seconds")]
    [InlineData(3599, "59 minutes, 59 seconds")]
    [InlineData(3600, "1 hours, 0 minutes")]
    [InlineData(7322, "2 hours, 2 minutes")]
    public void PrettyTime(int seconds, string expected)
    {
        Assert.Equal(expected, UixWorldListFormat.PrettyTime(seconds));
    }

    private const long Mb = 1024L * 1024L;

    [Theory]
    [InlineData(0L, "0.0 MB")]
    [InlineData(-5L, "0.0 MB")]
    [InlineData(Mb * 11 / 2, "5.5 MB")]
    [InlineData(Mb * 10, "10 MB")]
    [InlineData(Mb * 21 / 2, "11 MB")]
    [InlineData(Mb * 1023, "1023 MB")]
    [InlineData(Mb * 1024, "1.0 GB")]
    [InlineData(Mb * 1536, "1.5 GB")]
    [InlineData(Mb * 1024 * 12, "12 GB")]
    public void FormatSize(long bytes, string expected)
    {
        Assert.Equal(expected, UixWorldListFormat.FormatSize(bytes));
    }

    private static readonly DateTime Now = new(2026, 12, 5, 15, 0, 0);

    [Fact]
    public void FormatLastPlayed_Today_Yesterday_Days_Date()
    {
        Assert.Equal("today 09:07", UixWorldListFormat.FormatLastPlayed(new DateTime(2026, 12, 5, 9, 7, 0), Now));
        Assert.Equal("today 23:30", UixWorldListFormat.FormatLastPlayed(new DateTime(2026, 12, 5, 23, 30, 0), Now)); // later today
        Assert.Equal("today 08:00", UixWorldListFormat.FormatLastPlayed(new DateTime(2026, 12, 7, 8, 0, 0), Now)); // future: today
        Assert.Equal("yesterday", UixWorldListFormat.FormatLastPlayed(new DateTime(2026, 12, 4, 23, 59, 0), Now));
        Assert.Equal("3 days ago", UixWorldListFormat.FormatLastPlayed(new DateTime(2026, 12, 2, 1, 0, 0), Now));
        Assert.Equal("6 days ago", UixWorldListFormat.FormatLastPlayed(new DateTime(2026, 11, 29), Now));
        Assert.Equal("28 Nov 2026", UixWorldListFormat.FormatLastPlayed(new DateTime(2026, 11, 28, 22, 0, 0), Now));
        Assert.Equal("1 Jan 2020", UixWorldListFormat.FormatLastPlayed(new DateTime(2020, 1, 1), Now));
    }

    [Fact]
    public void FormatLastPlayed_Templates()
    {
        DateTime today = new(2026, 12, 5, 9, 7, 0);
        Assert.Equal("Heute 09:07", UixWorldListFormat.FormatLastPlayed(today, Now, "Heute {0}", "Gestern", "vor {0} Tagen"));
        Assert.Equal("Gestern", UixWorldListFormat.FormatLastPlayed(Now.AddDays(-1), Now, "Heute {0}", "Gestern", "vor {0} Tagen"));
        Assert.Equal("vor 4 Tagen", UixWorldListFormat.FormatLastPlayed(Now.AddDays(-4), Now, "Heute {0}", "Gestern", "vor {0} Tagen"));
        Assert.Equal("09:07", UixWorldListFormat.FormatLastPlayed(today, Now, null!, null!, null!));
        Assert.Equal("", UixWorldListFormat.FormatLastPlayed(Now.AddDays(-1), Now, null!, null!, null!));
        Assert.Equal("2", UixWorldListFormat.FormatLastPlayed(Now.AddDays(-2), Now, null!, null!, null!));
    }

    // ---------- Worlds: filter / sort / actions ----------

    private static readonly UixWorldInfo[] Worlds =
    {
        new("Alpha", "alpha.vcdbs", UixWorldState.Ok, "Survival", 300, new DateTime(2026, 12, 1), 5 * Mb),
        new("beta", "b.vcdbs", UixWorldState.Ok, "Creative", 9000, new DateTime(2026, 12, 4), 50 * Mb),
        new("Gamma", "my-alpha2.vcdbs", UixWorldState.Corrupt, null, null, new DateTime(2026, 12, 3), 0),
        new("alpha", "a0.vcdbs", UixWorldState.Ok, "Survival", 300, new DateTime(2026, 12, 4), 5 * Mb),
    };

    [Theory]
    [InlineData("alpha", new[] { 0, 2, 3 })]
    [InlineData("CREATIVE", new[] { 1 })]
    [InlineData("  beta ", new[] { 1 })]
    [InlineData("zzz", new int[0])]
    [InlineData("", new[] { 0, 1, 2, 3 })]
    [InlineData(null, new[] { 0, 1, 2, 3 })]
    public void FilterWorlds_NameFileOrPlaystyle_IgnoringCase(string? query, int[] expected)
    {
        Assert.Equal(expected, UixWorldListFormat.FilterWorlds(Worlds, query));
    }

    [Fact]
    public void FilterWorlds_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixWorldListFormat.FilterWorlds(null!, "x"));
    }

    private static readonly int[] All = { 0, 1, 2, 3 };

    [Fact]
    public void SortWorlds_LastPlayed_NewestFirst_StableTies()
    {
        // beta and alpha share 2026-12-04: source order kept.
        Assert.Equal(new[] { 1, 3, 2, 0 }, UixWorldListFormat.SortWorlds(Worlds, All, UixWorldSort.LastPlayed));
    }

    [Fact]
    public void SortWorlds_UnknownSort_IsLastPlayed()
    {
        Assert.Equal(UixWorldListFormat.SortWorlds(Worlds, All, UixWorldSort.LastPlayed), UixWorldListFormat.SortWorlds(Worlds, All, 99));
    }

    [Fact]
    public void SortWorlds_Name_IgnoringCase_ThenFile()
    {
        // "Alpha" (alpha.vcdbs) and "alpha" (a0.vcdbs) tie by name: file "a0" < "alpha".
        Assert.Equal(new[] { 3, 0, 1, 2 }, UixWorldListFormat.SortWorlds(Worlds, All, UixWorldSort.Name));
    }

    [Fact]
    public void SortWorlds_TimePlayed_LargestFirst_NoSecondsLast()
    {
        Assert.Equal(new[] { 1, 0, 3, 2 }, UixWorldListFormat.SortWorlds(Worlds, All, UixWorldSort.TimePlayed));
    }

    [Fact]
    public void SortWorlds_Size_LargestFirst_Stable()
    {
        Assert.Equal(new[] { 1, 0, 3, 2 }, UixWorldListFormat.SortWorlds(Worlds, All, UixWorldSort.Size));
    }

    [Fact]
    public void SortWorlds_SubsetAndOutOfRangeIndices()
    {
        Assert.Equal(new[] { 3, 0 }, UixWorldListFormat.SortWorlds(Worlds, new[] { 0, 9, -1, 3 }, UixWorldSort.Name));
        Assert.Empty(UixWorldListFormat.SortWorlds(Worlds, Array.Empty<int>(), UixWorldSort.Name));
        Assert.Throws<ArgumentNullException>(() => UixWorldListFormat.SortWorlds(Worlds, null!, 0));
    }

    private static UixWorldInfo W(UixWorldState state, bool db = false, bool ro = false) => new("w", "w.vcdbs", state, DbUpgrade: db, ReadOnly: ro);

    [Fact]
    public void WorldPrimaryAction_VanillaOrder()
    {
        Assert.Equal(UixWorldAction.None, UixWorldListFormat.WorldPrimaryAction(null));
        Assert.Equal(UixWorldAction.ReadOnly, UixWorldListFormat.WorldPrimaryAction(W(UixWorldState.InUse)));
        Assert.Equal(UixWorldAction.Repair, UixWorldListFormat.WorldPrimaryAction(W(UixWorldState.Corrupt)));
        Assert.Equal(UixWorldAction.Repair, UixWorldListFormat.WorldPrimaryAction(W(UixWorldState.Corrupt, db: true, ro: true)));
        Assert.Equal(UixWorldAction.None, UixWorldListFormat.WorldPrimaryAction(W(UixWorldState.ChunkVersion)));
        Assert.Equal(UixWorldAction.None, UixWorldListFormat.WorldPrimaryAction(W(UixWorldState.ChunkVersion, db: true)));
        Assert.Equal(UixWorldAction.Upgrade, UixWorldListFormat.WorldPrimaryAction(W(UixWorldState.Ok, db: true)));
        Assert.Equal(UixWorldAction.Upgrade, UixWorldListFormat.WorldPrimaryAction(W(UixWorldState.Ok, db: true, ro: true)));
        Assert.Equal(UixWorldAction.ReadOnly, UixWorldListFormat.WorldPrimaryAction(W(UixWorldState.Ok, ro: true)));
        Assert.Equal(UixWorldAction.Play, UixWorldListFormat.WorldPrimaryAction(W(UixWorldState.Ok)));
    }

    [Fact]
    public void WorldEditAction_ReadOnlyOrInUse_Message_ElseModify()
    {
        Assert.Equal(UixWorldAction.None, UixWorldListFormat.WorldEditAction(null));
        Assert.Equal(UixWorldAction.ReadOnly, UixWorldListFormat.WorldEditAction(W(UixWorldState.Ok, ro: true)));
        Assert.Equal(UixWorldAction.ReadOnly, UixWorldListFormat.WorldEditAction(W(UixWorldState.InUse)));
        Assert.Equal(UixWorldAction.Modify, UixWorldListFormat.WorldEditAction(W(UixWorldState.Corrupt)));
        Assert.Equal(UixWorldAction.Modify, UixWorldListFormat.WorldEditAction(W(UixWorldState.Ok, db: true)));
        Assert.Equal(UixWorldAction.Modify, UixWorldListFormat.WorldEditAction(W(UixWorldState.Ok)));
    }

    // ---------- Saved servers ----------

    [Theory]
    [InlineData("My server,play.example.com:42420,secret", "My server", "play.example.com:42420", "secret")]
    [InlineData("Name only", "Name only", "", "")]
    [InlineData("a,b", "a", "b", "")]
    [InlineData("a,b,c,d", "a", "b", "c")]
    [InlineData("a,b,p&comma;q", "a", "b", "p&comma;q")]
    [InlineData(",,", "", "", "")]
    [InlineData("", "", "", "")]
    [InlineData(null, "", "", "")]
    public void ParseServerEntry(string? line, string name, string host, string password)
    {
        Assert.Equal(new UixSavedServer(name, host, password), UixWorldListFormat.ParseServerEntry(line));
    }

    [Theory]
    [InlineData("my,server", "host,1", "pa,ss", "my server,host 1,pa&comma;ss")]
    [InlineData("a", "b", "c", "a,b,c")]
    [InlineData(null, null, null, ",,")]
    [InlineData("a", "b", "", "a,b,")]
    public void SerializeServerEntry(string? name, string? host, string? password, string expected)
    {
        Assert.Equal(expected, UixWorldListFormat.SerializeServerEntry(name, host, password));
    }

    [Fact]
    public void ServerEntry_RoundTrip_WithoutCommas()
    {
        string line = UixWorldListFormat.SerializeServerEntry("Home", "192.168.1.5:42420", "pw");
        Assert.Equal(new UixSavedServer("Home", "192.168.1.5:42420", "pw"), UixWorldListFormat.ParseServerEntry(line));
    }

    private static readonly UixSavedServer[] Servers =
    {
        new("Zeta", "zeta.example.com", ""),
        new("alpha", "10.0.0.2", ""),
        new("Beta", "beta.example.com", "x"),
        new("Alpha", "alpha.net", ""),
    };

    [Theory]
    [InlineData("alpha", new[] { 1, 3 })]
    [InlineData("EXAMPLE", new[] { 0, 2 })]
    [InlineData("10.0", new[] { 1 })]
    [InlineData(" ", new[] { 0, 1, 2, 3 })]
    [InlineData(null, new[] { 0, 1, 2, 3 })]
    [InlineData("nope", new int[0])]
    public void FilterServers_NameOrHost(string? query, int[] expected)
    {
        Assert.Equal(expected, UixWorldListFormat.FilterServers(Servers, query));
    }

    [Fact]
    public void SortServers_SavedOrder_KeepsIndices()
    {
        Assert.Equal(new[] { 2, 0, 3 }, UixWorldListFormat.SortServers(Servers, new[] { 2, 0, 7, 3 }, UixServerSort.SavedOrder));
    }

    [Fact]
    public void SortServers_Name_IgnoringCase_Stable()
    {
        Assert.Equal(new[] { 1, 3, 2, 0 }, UixWorldListFormat.SortServers(Servers, new[] { 0, 1, 2, 3 }, UixServerSort.Name));
        Assert.Equal(new[] { 3, 1, 2, 0 }, UixWorldListFormat.SortServers(Servers, new[] { 3, 2, 1, 0 }, UixServerSort.Name));
    }

    [Theory]
    [InlineData("Hello", "play.example.com", "H")]
    [InlineData("  42 server", "x.org", "4")]
    [InlineData("éclair", "x.org", "C")]
    [InlineData("", "x.org", "?")]
    [InlineData("!!!", "x.org", "?")]
    [InlineData(null, null, "?")]
    [InlineData("LAN", "192.168.1.5", "")]
    [InlineData("Dev", "10.0.0.1:42420", "")]
    [InlineData("Dev", "127.0.0.1", "")]
    [InlineData("Dev", "localhost:42420", "")]
    [InlineData("Dev", "LOCALHOST", "")]
    [InlineData("Dev", "  localhost", "")]
    [InlineData("Dev", "[::1]:42420", "")]
    [InlineData("Dev", "100.0.0.1", "D")]
    public void ServerMonogram(string? name, string? host, string expected)
    {
        Assert.Equal(expected, UixWorldListFormat.ServerMonogram(name, host));
    }

    [Theory]
    [InlineData("", "No host / ip address supplied")]
    [InlineData("   ", "No host / ip address supplied")]
    [InlineData(null, "No host / ip address supplied")]
    [InlineData("host", "")]
    [InlineData("host:42420", "")]
    [InlineData("host:1", "")]
    [InlineData("host:65535", "")]
    [InlineData("host:0", "Invalid port 0 (must be 1 - 65535).")]
    [InlineData("host:65536", "Invalid port 65536 (must be 1 - 65535).")]
    [InlineData("host:99999999999999999999", "Invalid port 99999999999999999999 (must be 1 - 65535).")]
    [InlineData("[::1]", "")]
    [InlineData("[2001:db8::1]:42420", "")]
    [InlineData("[::1]:0", "Invalid port 0 (must be 1 - 65535).")]
    public void ServerHostError(string? host, string expected)
    {
        Assert.Equal(expected, UixWorldListFormat.ServerHostError(host));
    }

    // ---------- Public servers ----------

    private static UixPublicServerInfo P(string name, int players, bool pw = false, bool wl = false, int mods = 0, int max = 16)
        => new(name, players, max, pw, wl, mods);

    [Fact]
    public void PublicServerOrder_PlayersDescending_DefaultNamedEmptyLast_Stable()
    {
        UixPublicServerInfo[] list =
        {
            P("A", 3), P(UixWorldListFormat.DefaultServerName, 0), P("B", 0), P("C", 5), P("D", 3),
        };
        Assert.Equal(new[] { 3, 0, 4, 2, 1 }, UixWorldListFormat.PublicServerOrder(list));
        Assert.Equal("Vintage Story Server", UixWorldListFormat.DefaultServerName);
    }

    [Fact]
    public void PublicServerOrder_DefaultNamedWithPlayers_NotDemoted()
    {
        UixPublicServerInfo[] list = { P("A", 1), P(UixWorldListFormat.DefaultServerName, 1) };
        Assert.Equal(new[] { 0, 1 }, UixWorldListFormat.PublicServerOrder(list));
    }

    [Fact]
    public void PublicServerVisible_EachFilter()
    {
        UixPublicFilters all = UixPublicFilters.All;
        Assert.Equal(new UixPublicFilters(true, true, true, true), all);
        Assert.True(UixWorldListFormat.PublicServerVisible(P("open", 1), all, ""));

        Assert.False(UixWorldListFormat.PublicServerVisible(P("pw", 1, pw: true), all with { Password = false }, null));
        Assert.False(UixWorldListFormat.PublicServerVisible(P("wl", 1, wl: true), all with { Whitelisted = false }, null));
        Assert.False(UixWorldListFormat.PublicServerVisible(P("mod", 1, mods: 3), all with { Modded = false }, null));
        Assert.False(UixWorldListFormat.PublicServerVisible(P("open", 1), all with { OpenForAll = false }, null));
        // "open for all" covers only servers with neither password nor whitelist.
        Assert.True(UixWorldListFormat.PublicServerVisible(P("pw", 1, pw: true), all with { OpenForAll = false }, null));
        Assert.True(UixWorldListFormat.PublicServerVisible(P("wl", 1, wl: true), all with { OpenForAll = false }, null));
        // A modded open server is hidden by either switch.
        Assert.False(UixWorldListFormat.PublicServerVisible(P("mod", 1, mods: 1), all with { OpenForAll = false }, null));
        Assert.True(UixWorldListFormat.PublicServerVisible(P("mod", 1, mods: 1), all with { Password = false, Whitelisted = false }, null));
    }

    [Fact]
    public void PublicServerVisible_SearchByNameIgnoringCase()
    {
        UixPublicFilters all = UixPublicFilters.All;
        Assert.True(UixWorldListFormat.PublicServerVisible(P("Tops Survival", 1), all, "survival"));
        Assert.True(UixWorldListFormat.PublicServerVisible(P("Tops Survival", 1), all, "  TOPS "));
        Assert.False(UixWorldListFormat.PublicServerVisible(P("Tops Survival", 1), all, "creative"));
        Assert.False(UixWorldListFormat.PublicServerVisible(P("Tops", 1, pw: true), all with { Password = false }, "tops"));
        Assert.Throws<ArgumentNullException>(() => UixWorldListFormat.PublicServerVisible(null!, all, ""));
    }

    [Fact]
    public void PublicServerDetail()
    {
        Assert.Equal("0/16 players online", UixWorldListFormat.PublicServerDetail(P("a", 0)));
        Assert.Equal("3/10 players online, password protected, modded, whitelisted",
            UixWorldListFormat.PublicServerDetail(P("a", 3, pw: true, wl: true, mods: 2, max: 10)));
        Assert.Equal("1/16 players online, whitelisted", UixWorldListFormat.PublicServerDetail(P("a", 1, wl: true)));
    }

    [Theory]
    [InlineData(-3, 0)]
    [InlineData(0, 0)]
    [InlineData(5, 5)]
    [InlineData(25, 25)]
    [InlineData(26, 21)]
    [InlineData(100, 21)]
    public void PublicModsShown(int count, int expected)
    {
        Assert.Equal(expected, UixWorldListFormat.PublicModsShown(count));
    }

    [Fact]
    public void PublicModsLine()
    {
        Assert.Equal("Vanilla", UixWorldListFormat.PublicModsLine(Array.Empty<string>()));
        Assert.Equal("a, b, c", UixWorldListFormat.PublicModsLine(new[] { "a", "b", "c" }));
        string[] ids25 = Enumerable.Range(1, 25).Select(i => "m" + i).ToArray();
        Assert.Equal(string.Join(", ", ids25), UixWorldListFormat.PublicModsLine(ids25));
        string[] ids26 = Enumerable.Range(1, 26).Select(i => "m" + i).ToArray();
        Assert.Equal(string.Join(", ", ids26.Take(21)) + " and 5 more", UixWorldListFormat.PublicModsLine(ids26));
        Assert.Throws<ArgumentNullException>(() => UixWorldListFormat.PublicModsLine(null!));
    }

    // ---------- Selection / double-click ----------

    [Theory]
    [InlineData(0, 0, 1, 0, -1)] // empty list
    [InlineData(2, 5, 1, -1, 0)] // Home
    [InlineData(2, 5, -1, 1, 4)] // End
    [InlineData(-1, 5, 1, 0, 0)] // no selection starts at the first row
    [InlineData(7, 5, 1, 0, 0)] // stale selection starts at the first row
    [InlineData(1, 3, 1, 0, 2)]
    [InlineData(1, 3, 5, 0, 2)]
    [InlineData(1, 3, -5, 0, 0)]
    [InlineData(2, 3, 1, 0, 2)]
    public void MoveSelection(int current, int count, int delta, int toEnd, int expected)
    {
        Assert.Equal(expected, UixWorldListFormat.MoveSelection(current, count, delta, toEnd));
    }

    [Theory]
    [InlineData(1000L, 1400L, 2, 2, true)]
    [InlineData(1000L, 1000L, 2, 2, true)]
    [InlineData(1000L, 1401L, 2, 2, false)]
    [InlineData(1000L, 1200L, 1, 2, false)]
    [InlineData(1000L, 1200L, -1, -1, false)]
    [InlineData(1000L, 900L, 2, 2, false)]
    public void IsDoubleClick(long last, long now, int lastRow, int row, bool expected)
    {
        Assert.Equal(expected, UixWorldListFormat.IsDoubleClick(last, now, lastRow, row));
    }
}

/// <summary>Main menu Worlds window (FEAT-0061) preferences: <see cref="UixWorldsPrefs"/> (ModConfig/betteruix-worlds.json).</summary>
public class UixWorldsPrefsTests
{
    [Fact]
    public void Default_SingleplayerLastPlayedSavedOrder()
    {
        Assert.Equal(new UixWorldsPrefs(UixWorldsMode.Singleplayer, UixWorldSort.LastPlayed, UixServerSort.SavedOrder), UixWorldsPrefs.Default);
        Assert.Equal("betteruix-worlds.json", UixWorldsPrefs.FileName);
    }

    [Fact]
    public void ModeAndSortConstants()
    {
        Assert.Equal(0, UixWorldsMode.Singleplayer);
        Assert.Equal(1, UixWorldsMode.Multiplayer);
        Assert.Equal(new[] { 0, 1, 2, 3 }, new[] { UixWorldSort.LastPlayed, UixWorldSort.Name, UixWorldSort.TimePlayed, UixWorldSort.Size });
        Assert.Equal(new[] { 0, 1 }, new[] { UixServerSort.SavedOrder, UixServerSort.Name });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("garbage")]
    [InlineData("{ \"mode\": ")]
    [InlineData("[1, 2, 3]")]
    [InlineData("42")]
    [InlineData("{}")]
    public void Parse_NothingUsable_Default(string? json)
    {
        Assert.Equal(UixWorldsPrefs.Default, UixWorldsPrefs.Parse(json));
    }

    [Fact]
    public void Parse_AllFields()
    {
        Assert.Equal(new UixWorldsPrefs(1, 3, 1), UixWorldsPrefs.Parse("""{ "mode": 1, "worldSort": 3, "serverSort": 1 }"""));
    }

    [Fact]
    public void Parse_CommentsTrailingCommaAndCaseInsensitiveNames()
    {
        const string json = """
            // remembered by the Worlds window
            {
              "MODE": 1, /* multiplayer */
              "worldsort": 2,
            }
            """;
        Assert.Equal(new UixWorldsPrefs(1, 2, 0), UixWorldsPrefs.Parse(json));
    }

    [Theory]
    [InlineData("""{ "mode": 2, "worldSort": 1, "serverSort": 1 }""", 0, 1, 1)]
    [InlineData("""{ "mode": -1, "worldSort": 4, "serverSort": 1 }""", 0, 0, 1)]
    [InlineData("""{ "mode": 1, "worldSort": 2, "serverSort": 2 }""", 1, 2, 0)]
    [InlineData("""{ "mode": 1.5, "worldSort": "2", "serverSort": null }""", 0, 0, 0)]
    [InlineData("""{ "mode": true, "worldSort": 99999999999, "serverSort": [1] }""", 0, 0, 0)]
    public void Parse_OutOfRangeOrWrongType_DefaultPerField(string json, int mode, int worldSort, int serverSort)
    {
        Assert.Equal(new UixWorldsPrefs(mode, worldSort, serverSort), UixWorldsPrefs.Parse(json));
    }

    public static IEnumerable<object[]> AllPrefs()
        => from m in new[] { 0, 1 }
           from w in new[] { 0, 1, 2, 3 }
           from s in new[] { 0, 1 }
           select new object[] { m, w, s };

    [Theory]
    [MemberData(nameof(AllPrefs))]
    public void Serialize_RoundTrips(int mode, int worldSort, int serverSort)
    {
        var prefs = new UixWorldsPrefs(mode, worldSort, serverSort);
        string text = prefs.Serialize();
        Assert.Contains("\"mode\"", text);
        Assert.Contains("\"worldSort\"", text);
        Assert.Contains("\"serverSort\"", text);
        Assert.Equal(prefs, UixWorldsPrefs.Parse(text));
    }
}

/// <summary>
/// Worlds window hover text placement (<see cref="UixWorldsTooltipLayout.Place"/>): right of / below the pointer, flipped left so the box
/// never covers the rows' play / pen column or leaves the screen, clamped otherwise; non-finite inputs safe.
/// </summary>
public class UixWorldsTooltipLayoutTests
{
    private const float Eps = 1e-3f;
    private const float Margin = 4f;

    private static void Near((float X, float Y) expected, (float X, float Y) actual) =>
        Assert.True(Math.Abs(expected.X - actual.X) <= Eps && Math.Abs(expected.Y - actual.Y) <= Eps, $"expected {expected}, got {actual}");

    [Fact]
    public void Right_WhenItFits()
    {
        Near((116f, 116f), UixWorldsTooltipLayout.Place(100f, 100f, 320f, 100f, 1280f, 720f));
        Near((116f, 116f), UixWorldsTooltipLayout.Place(100f, 100f, 320f, 100f, 1280f, 720f, 800f));
    }

    [Fact]
    public void Right_ExactlyTouchingTheMarginOrTheColumn_NotFlipped()
    {
        // right + w == sw - margin: 940 + 16 + 320 = 1276.
        Near((956f, 116f), UixWorldsTooltipLayout.Place(940f, 100f, 320f, 100f, 1280f, 720f));
        // right + w == column.
        Near((116f, 116f), UixWorldsTooltipLayout.Place(100f, 100f, 320f, 100f, 1280f, 720f, 436f));
    }

    [Fact]
    public void FlipLeft_WhenTheBoxWouldCrossTheActionColumn()
    {
        (float x, float y) = UixWorldsTooltipLayout.Place(600f, 100f, 320f, 100f, 1280f, 720f, 800f);
        Near((264f, 116f), (x, y));
        Assert.True(x + 320f <= 800f);
        // One unit over the column already flips (516 + 320 = 836 > 835).
        Near((164f, 116f), UixWorldsTooltipLayout.Place(500f, 100f, 320f, 100f, 1280f, 720f, 835f));
        Near((516f, 116f), UixWorldsTooltipLayout.Place(500f, 100f, 320f, 100f, 1280f, 720f, 836f));
    }

    [Fact]
    public void FlipLeft_AtTheScreensRightEdge()
    {
        Near((764f, 116f), UixWorldsTooltipLayout.Place(1100f, 100f, 320f, 100f, 1280f, 720f));
        Near((605f, 116f), UixWorldsTooltipLayout.Place(941f, 100f, 320f, 100f, 1280f, 720f));
    }

    [Fact]
    public void LeftDoesNotFit_ClampedRightPlacement()
    {
        // Crosses the column, but left would start at -136: the old clamp (right placement, on screen).
        Near((216f, 116f), UixWorldsTooltipLayout.Place(200f, 100f, 320f, 100f, 1280f, 720f, 500f));
        // Narrow screen: right placement clamped to sw - margin - w.
        Near((76f, 116f), UixWorldsTooltipLayout.Place(200f, 100f, 320f, 100f, 400f, 720f));
        // Wider than the screen: pinned at the left margin.
        Near((Margin, 116f), UixWorldsTooltipLayout.Place(200f, 100f, 500f, 100f, 400f, 720f));
        // Left exactly at the margin is used.
        Near((Margin, 116f), UixWorldsTooltipLayout.Place(340f, 100f, 320f, 100f, 400f, 720f));
    }

    [Fact]
    public void BottomClamp()
    {
        Near((116f, 616f), UixWorldsTooltipLayout.Place(100f, 680f, 320f, 100f, 1280f, 720f));
        Near((116f, 616f), UixWorldsTooltipLayout.Place(100f, 600f, 320f, 100f, 1280f, 720f)); // 616 + 100 = 716: fits exactly
        Near((116f, Margin), UixWorldsTooltipLayout.Place(100f, 680f, 320f, 800f, 1280f, 720f)); // taller than the screen
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(-50f)]
    public void NonFiniteOrNegativePointer_CountsAsZero(float bad)
    {
        Near((16f, 16f), UixWorldsTooltipLayout.Place(bad, bad, 320f, 100f, 1280f, 720f));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(-10f)]
    public void NonFiniteOrNegativeSize_CountsAsZero(float bad)
    {
        Near((116f, 116f), UixWorldsTooltipLayout.Place(100f, 100f, bad, bad, 1280f, 720f));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(-1f)]
    public void NonFiniteOrNegativeScreen_PinnedAtTheMargins(float bad)
    {
        Near((Margin, Margin), UixWorldsTooltipLayout.Place(100f, 100f, 320f, 100f, bad, bad));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Column_NaNOrInfinity_Ignored(float column)
    {
        Assert.Equal(UixWorldsTooltipLayout.Place(700f, 300f, 320f, 100f, 1280f, 720f),
            UixWorldsTooltipLayout.Place(700f, 300f, 320f, 100f, 1280f, 720f, column));
        Near((716f, 316f), UixWorldsTooltipLayout.Place(700f, 300f, 320f, 100f, 1280f, 720f, column));
    }

    [Fact]
    public void Column_NegativeInfinity_AlwaysFlipsWhenLeftFits()
    {
        Near((364f, 316f), UixWorldsTooltipLayout.Place(700f, 300f, 320f, 100f, 1280f, 720f, float.NegativeInfinity));
    }

    [Fact]
    public void Sweep_StaysOnScreen_AndNeverCoversTheColumnWhenAPlacementAvoidsIt()
    {
        const float sw = 1280f, sh = 720f, column = 1000f;
        foreach (float w in new[] { 120f, 320f, 520f })
        {
            foreach (float h in new[] { 40f, 300f })
            {
                for (float px = 0f; px <= column; px += 7f)
                {
                    for (float py = 0f; py <= sh; py += 37f)
                    {
                        (float x, float y) = UixWorldsTooltipLayout.Place(px, py, w, h, sw, sh, column);
                        string at = $"pointer ({px}, {py}) box {w}x{h} -> ({x}, {y})";
                        Assert.True(x >= Margin - Eps && x + w <= sw - Margin + Eps, "off screen horizontally: " + at);
                        Assert.True(y >= Margin - Eps && y + h <= sh - Margin + Eps, "off screen vertically: " + at);
                        bool rightAvoids = px + 16f + w <= column;
                        bool leftFits = px - 16f - w >= Margin;
                        if (rightAvoids || leftFits)
                        {
                            Assert.True(x + w <= column + Eps, "covers the action column: " + at);
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void PublicConsts()
    {
        Assert.Equal(320f, UixWorldsTooltipLayout.Width);
        Assert.Equal(16f, UixWorldsTooltipLayout.PointerOffset);
        Assert.Equal(350f, UixWorldsTooltipLayout.ShowDelayMs);
        Assert.Equal(15, UixWorldsTooltipLayout.MaxListedMods);
    }
}
