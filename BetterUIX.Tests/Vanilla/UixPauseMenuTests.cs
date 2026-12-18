using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// In-game pause menu home screen (<see cref="UixPauseMenuLayout"/>, playground <c>PAUSE_MENU</c> / <c>pauseMenuLayout</c>). Reference
/// values are the playground JS port's output (2 dp); vanilla's singleplayer groups [0, 0, 1, 1, 2].
/// </summary>
public class UixPauseMenuLayoutTests
{
    private const float Eps = 0.006f; // JS reference values are rounded to 2 dp
    private static readonly int[] Groups5 = { 0, 0, 1, 1, 2 };

    private static void Near(float expected, float actual, string what) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"{what}: expected {expected}, got {actual}");

    private static void NearRect(float x, float y, float w, float h, UixRect actual, string what)
    {
        Near(x, actual.X, $"{what} x");
        Near(y, actual.Y, $"{what} y");
        Near(w, actual.Width, $"{what} width");
        Near(h, actual.Height, $"{what} height");
    }

    private static UixPauseMenuRects Compute(float w, float h, float s, int rows,
        UixPauseMenuMode mode = UixPauseMenuMode.Panel, int[]? groups = null)
        => UixPauseMenuLayout.Compute(w, h, s, mode, rows, groups ?? Groups5);

    [Fact]
    public void Constants()
    {
        Assert.Equal(24f, UixPauseMenuLayout.Margin);
        Assert.Equal(340f, UixPauseMenuLayout.ContentWidth);
        Assert.Equal(24f, UixPauseMenuLayout.PanelPaddingX);
        Assert.Equal(20f, UixPauseMenuLayout.PanelPaddingY);
        Assert.Equal(36f, UixPauseMenuLayout.HeadingHeight);
        Assert.Equal(12f, UixPauseMenuLayout.HeadingGap);
        Assert.Equal(28f, UixPauseMenuLayout.StatusHeight);
        Assert.Equal(6f, UixPauseMenuLayout.StatusGap);
        Assert.Equal(14f, UixPauseMenuLayout.StatusButtonsGap);
        Assert.Equal(44f, UixPauseMenuLayout.ButtonHeight);
        Assert.Equal(10f, UixPauseMenuLayout.ButtonGap);
        Assert.Equal(14f, UixPauseMenuLayout.GroupGap);
        Assert.Equal(4f, UixPauseMenuLayout.MinButtonGap);
        Assert.Equal(56f, UixPauseMenuLayout.GroupBreakStep);
    }

    [Fact]
    public void ButtonHeight_IsOrnateMdHeight()
    {
        Assert.Equal(BetterUIX.Controls.Controls.UixOrnateButtonStyles.MdHeight, UixPauseMenuLayout.ButtonHeight);
    }

    [Fact]
    public void Rects_HaveNoLogo() => Assert.Null(typeof(UixPauseMenuRects).GetProperty("Logo"));

    // ---------- GroupBreaks ----------

    [Fact]
    public void GroupBreaks_Singleplayer_ThreeGroups()
        => Assert.Equal(new[] { 0, 0, 1, 1, 2 }, UixPauseMenuLayout.GroupBreaks(new float[] { 80, 120, 188, 224, 304 }));

    [Fact]
    public void GroupBreaks_LanAndInternetOpen_BackSettings_Guide_Leave()
        => Assert.Equal(new[] { 0, 0, 1, 2 }, UixPauseMenuLayout.GroupBreaks(new float[] { 80, 120, 200, 280 }));

    [Fact]
    public void GroupBreaks_Empty_Empty() => Assert.Empty(UixPauseMenuLayout.GroupBreaks(Array.Empty<float>()));

    [Fact]
    public void GroupBreaks_EqualYs_OneGroup()
        => Assert.Equal(new[] { 0, 0, 0 }, UixPauseMenuLayout.GroupBreaks(new float[] { 100, 100, 100 }));

    [Fact]
    public void GroupBreaks_StepExactly56_SameGroup_Above_NewGroup()
    {
        Assert.Equal(new[] { 0, 0 }, UixPauseMenuLayout.GroupBreaks(new float[] { 100, 156 }));
        Assert.Equal(new[] { 0, 1 }, UixPauseMenuLayout.GroupBreaks(new float[] { 100, 156.5f }));
    }

    [Fact]
    public void GroupBreaks_Null_Throws() => Assert.Throws<ArgumentNullException>(() => UixPauseMenuLayout.GroupBreaks(null!));

    // ---------- Compute: JS reference layouts ----------

    [Fact]
    public void Compute_1280x720_Scale1_NoStatus()
    {
        UixPauseMenuRects r = Compute(1280f, 720f, 1f, 0);
        NearRect(446f, 172f, 388f, 376f, r.Panel, "panel");
        NearRect(470f, 192f, 340f, 36f, r.Heading, "heading");
        Assert.Empty(r.Status);
        float[] ys = { 240f, 294f, 362f, 416f, 484f };
        Assert.Equal(5, r.Buttons.Length);
        for (int i = 0; i < 5; i++)
        {
            NearRect(470f, ys[i], 340f, 44f, r.Buttons[i], $"button {i}");
        }
        NearRect(0f, 0f, 1280f, 720f, r.Scrim, "scrim");
        Assert.False(r.Floating);
    }

    [Fact]
    public void Compute_1920x1080_Scale2_TwoStatusRows()
    {
        UixPauseMenuRects r = Compute(1920f, 1080f, 2f, 2);
        NearRect(572f, 88f, 776f, 904f, r.Panel, "panel");
        NearRect(620f, 128f, 680f, 72f, r.Heading, "heading");
        Assert.Equal(2, r.Status.Length);
        NearRect(620f, 224f, 680f, 56f, r.Status[0], "status 0");
        NearRect(620f, 292f, 680f, 56f, r.Status[1], "status 1");
        float[] ys = { 376f, 484f, 620f, 728f, 864f };
        for (int i = 0; i < 5; i++)
        {
            NearRect(620f, ys[i], 680f, 88f, r.Buttons[i], $"button {i}");
        }
    }

    [Fact]
    public void Compute_1920x1080_Scale1_TwoStatusRows()
    {
        UixPauseMenuRects r = Compute(1920f, 1080f, 1f, 2);
        NearRect(766f, 314f, 388f, 452f, r.Panel, "panel");
        NearRect(790f, 334f, 340f, 36f, r.Heading, "heading");
        NearRect(790f, 382f, 340f, 28f, r.Status[0], "status 0");
        NearRect(790f, 416f, 340f, 28f, r.Status[1], "status 1");
        float[] ys = { 458f, 512f, 580f, 634f, 702f };
        for (int i = 0; i < 5; i++)
        {
            NearRect(790f, ys[i], 340f, 44f, r.Buttons[i], $"button {i}");
        }
    }

    [Fact]
    public void Compute_400x300_Scale1_GapsAtMinimum_PanelTallerThanWindow()
    {
        UixPauseMenuRects r = Compute(400f, 300f, 1f, 0);
        NearRect(24f, 24f, 352f, 324f, r.Panel, "panel");
        NearRect(48f, 44f, 304f, 36f, r.Heading, "heading");
        float[] ys = { 92f, 140f, 188f, 236f, 284f };
        for (int i = 0; i < 5; i++)
        {
            NearRect(48f, ys[i], 304f, 44f, r.Buttons[i], $"button {i}");
        }
        // The 4 px minimum gap is kept; no group gap.
        for (int i = 1; i < 5; i++)
        {
            Near(4f, r.Buttons[i].Y - r.Buttons[i - 1].Bottom, $"gap {i}");
        }
        Assert.True(r.Panel.Bottom > 300f, "panel taller than the window, as in the JS port");
    }

    // ---------- Compute: R13 stacked pitch on whole device px ----------

    private static readonly int[] Groups6 = { 0, 0, 1, 1, 1, 2 };

    /// <summary>
    /// 1920 x 1080, groups [0, 0, 1, 1, 1, 2]: button height, row gap and group gap are each rounded first (R13), then accumulated.
    /// 1 -> 44 / 10 / 14; 1.125 -> R(49.5) = 50 / R(11.25) = 11 / R(15.75) = 16; 1.25 -> 55 / R(12.5) = 13 / R(17.5) = 18;
    /// 1.375 -> R(60.5) = 61 / R(13.75) = 14 / R(19.25) = 19.
    /// </summary>
    [Theory]
    [InlineData(1f, 0, 44f, 10f, 14f)]
    [InlineData(1.125f, 0, 50f, 11f, 16f)]
    [InlineData(1.25f, 0, 55f, 13f, 18f)]
    [InlineData(1.375f, 0, 61f, 14f, 19f)]
    [InlineData(1.125f, 2, 50f, 11f, 16f)]
    [InlineData(1.375f, 1, 61f, 14f, 19f)]
    public void Compute_1920x1080_FractionalScale_EvenPitchWholePixels(float scale, int rows, float bh, float rowGap, float groupGap)
    {
        UixPauseMenuRects r = UixPauseMenuLayout.Compute(1920f, 1080f, scale, UixPauseMenuMode.Panel, rows, Groups6);
        UixRect[] b = r.Buttons;
        Assert.Equal(6, b.Length);
        foreach (UixRect button in b)
        {
            Assert.Equal(bh, button.Height);
            Assert.Equal(MathF.Floor(button.Y), button.Y);
            Assert.Equal(b[0].X, button.X);
            Assert.Equal(b[0].Width, button.Width);
        }
        // Within a group: the same whole-pixel pitch (height + row gap) everywhere.
        Assert.Equal(bh + rowGap, b[1].Y - b[0].Y);
        Assert.Equal(bh + rowGap, b[3].Y - b[2].Y);
        Assert.Equal(bh + rowGap, b[4].Y - b[3].Y);
        // Across a group break: the pitch plus one constant group gap.
        Assert.Equal(bh + rowGap + groupGap, b[2].Y - b[1].Y);
        Assert.Equal(bh + rowGap + groupGap, b[5].Y - b[4].Y);
        // The column stays inside the panel.
        Assert.True(b[0].Y >= r.Heading.Bottom, $"first button {b[0]} overlaps the heading {r.Heading}");
        Assert.True(b[5].Bottom <= r.Panel.Bottom, $"last button {b[5]} below the panel {r.Panel}");
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.125f)]
    [InlineData(1.25f)]
    [InlineData(1.375f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void Compute_ShortWindow_CompressedGaps_StillEvenPitch(float scale)
    {
        // Short enough (avail 440 * s - 48 * s) that the group gaps collapse and the row gap is shrunk (floored) to fit.
        UixPauseMenuRects r = UixPauseMenuLayout.Compute(1280f, 440f * scale, scale, UixPauseMenuMode.Panel, 0, Groups6);
        UixRect[] b = r.Buttons;
        float pitch = b[1].Y - b[0].Y;
        float groupStep = b[2].Y - b[1].Y;
        Assert.Equal(MathF.Floor(pitch), pitch);
        Assert.Equal(pitch, b[3].Y - b[2].Y);
        Assert.Equal(pitch, b[4].Y - b[3].Y);
        Assert.Equal(groupStep, b[5].Y - b[4].Y);
        Assert.True(groupStep >= pitch);
        Assert.All(b, x => Assert.Equal(b[0].Height, x.Height));
        Assert.All(b, x => Assert.Equal(MathF.Floor(x.Y), x.Y));
        Assert.Equal(UixPixel.RoundHalfUp(UixPauseMenuLayout.PanelPaddingY * scale), r.Panel.Bottom - b[5].Bottom);
    }

    /// <summary>
    /// Exact R13 column at 1920 x 1080, groups [0, 0, 1, 1, 1, 2], no status. Every vertical metric rounded first
    /// (pad / heading / heading gap / button / row gap / group gap): 1 -> 20/36/12/44/10/14, 1.125 -> 23/41/14/50/11/16,
    /// 1.25 -> 25/45/15/55/13/18, 1.375 -> 28/50/17/61/14/19; panelH = 2 pad + heading + gap + 6 bh + 5 row + 2 group;
    /// top = R((1080 - panelH) / 2); first button = top + pad + heading + gap.
    /// </summary>
    [Theory]
    [InlineData(1f, 325f, 430f, 44f, new[] { 393f, 447f, 515f, 569f, 623f, 691f })]
    [InlineData(1.125f, 296f, 488f, 50f, new[] { 374f, 435f, 512f, 573f, 634f, 711f })]
    [InlineData(1.25f, 270f, 541f, 55f, new[] { 355f, 423f, 509f, 577f, 645f, 731f })]   // top R(269.5)
    [InlineData(1.375f, 242f, 597f, 61f, new[] { 337f, 412f, 506f, 581f, 656f, 750f })]  // top R(241.5)
    public void Compute_1920x1080_NoStatus_ExactColumn(float scale, float panelY, float panelH, float bh, float[] tops)
    {
        UixPauseMenuRects r = UixPauseMenuLayout.Compute(1920f, 1080f, scale, UixPauseMenuMode.Panel, 0, Groups6);
        Assert.Equal(panelY, r.Panel.Y);
        Assert.Equal(panelH, r.Panel.Height);
        Assert.Equal(tops, r.Buttons.Select(b => b.Y).ToArray());
        Assert.All(r.Buttons, b => Assert.Equal(bh, b.Height));
    }

    /// <summary>
    /// 1.125, two status rows (row R(31.5) = 32, gap R(6.75) = 7, to buttons R(15.75) = 16): panelH 488 + 87 = 575,
    /// top R(252.5) = 253, status at 253 + 23 + 41 + 14 = 331 and 370, buttons from 370 + 32 + 16 = 418.
    /// </summary>
    [Fact]
    public void Compute_1920x1080_Scale1125_TwoStatus_ExactColumn()
    {
        UixPauseMenuRects r = UixPauseMenuLayout.Compute(1920f, 1080f, 1.125f, UixPauseMenuMode.Panel, 2, Groups6);
        Assert.Equal(253f, r.Panel.Y);
        Assert.Equal(575f, r.Panel.Height);
        Assert.Equal(new[] { 331f, 370f }, r.Status.Select(s => s.Y).ToArray());
        Assert.All(r.Status, s => Assert.Equal(32f, s.Height));
        Assert.Equal(new[] { 418f, 479f, 556f, 617f, 678f, 755f }, r.Buttons.Select(b => b.Y).ToArray());
    }

    /// <summary>
    /// Invariants at every scale and status count: panel top, heading, status rows and buttons on whole pixels; the column ends
    /// exactly one rounded padding R(20 * s) above the panel's bottom edge; equal gaps within a group, one constant group step.
    /// </summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(1.125f)]
    [InlineData(1.25f)]
    [InlineData(1.375f)]
    [InlineData(1.5f)]
    [InlineData(1.75f)]
    [InlineData(2f)]
    public void Compute_ColumnEndsOnePaddingAboveThePanelBottom(float scale)
    {
        foreach ((float w, float h) in new[] { (1920f, 1080f), (1280f, 720f), (2560f, 1440f), (1366f, 768f) })
        {
            for (int rows = 0; rows <= 2; rows++)
            {
                UixPauseMenuRects r = UixPauseMenuLayout.Compute(w, h, scale, UixPauseMenuMode.Panel, rows, Groups6);
                UixRect[] b = r.Buttons;
                string what = $"{w}x{h} s{scale} rows {rows}";
                Assert.True(r.Panel.Bottom - b[^1].Bottom == UixPixel.RoundHalfUp(UixPauseMenuLayout.PanelPaddingY * scale),
                    $"{what}: panel bottom {r.Panel.Bottom} - last button bottom {b[^1].Bottom} != R(20 * s)");
                foreach (UixRect e in new[] { r.Panel, r.Heading }.Concat(r.Status).Concat(b))
                {
                    Assert.True(e.Y == MathF.Floor(e.Y) && e.Height == MathF.Floor(e.Height), $"{what}: {e} not on whole pixels");
                }
                Assert.Equal(b[1].Y - b[0].Y, b[3].Y - b[2].Y);
                Assert.Equal(b[3].Y - b[2].Y, b[4].Y - b[3].Y);
                Assert.Equal(b[2].Y - b[1].Y, b[5].Y - b[4].Y);
                Assert.Equal(r.Panel.Y + UixPixel.RoundHalfUp(UixPauseMenuLayout.PanelPaddingY * scale), r.Heading.Y);
            }
        }
    }

    // ---------- Compute: guards ----------

    [Theory]
    [InlineData(float.NaN, float.NaN)]
    [InlineData(-1280f, -720f)]
    [InlineData(float.PositiveInfinity, float.NegativeInfinity)]
    public void Compute_InvalidWindow_TreatedAsZero_Finite(float w, float h)
    {
        UixPauseMenuRects r = Compute(w, h, 1f, 1);
        Assert.Equal(new UixRect(0f, 0f, 0f, 0f), r.Scrim);
        foreach (UixRect rect in new[] { r.Panel, r.Heading }.Concat(r.Status).Concat(r.Buttons))
        {
            Assert.True(float.IsFinite(rect.X) && float.IsFinite(rect.Y) && float.IsFinite(rect.Width) && float.IsFinite(rect.Height), $"{rect}");
        }
        Assert.All(r.Buttons, b => Assert.Equal(0f, b.Width));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidScale_TreatedAsOne(float scale)
    {
        UixPauseMenuRects r = Compute(1280f, 720f, scale, 1);
        UixPauseMenuRects one = Compute(1280f, 720f, 1f, 1);
        Assert.Equal(one.Panel, r.Panel);
        Assert.Equal(one.Heading, r.Heading);
        Assert.Equal(one.Status, r.Status);
        Assert.Equal(one.Buttons, r.Buttons);
    }

    [Theory]
    [InlineData(1280f, 720f, 1f, 0)]
    [InlineData(1920f, 1080f, 1f, 2)]
    [InlineData(1920f, 1080f, 2f, 2)]
    [InlineData(2560f, 1440f, 1.5f, 1)]
    [InlineData(400f, 300f, 1f, 0)]
    public void Compute_PanelCentred_ClampedToMargin(float w, float h, float s, int rows)
    {
        UixPauseMenuRects r = Compute(w, h, s, rows);
        // The panel top is on a whole pixel (R13): R(max(margin, (h - panelH) / 2)).
        Near(UixPixel.RoundHalfUp(Math.Max(UixPauseMenuLayout.Margin * s, (h - r.Panel.Height) / 2f)), r.Panel.Y, "panel y");
    }

    [Fact]
    public void Compute_NegativeRows_TreatedAsZero()
    {
        UixPauseMenuRects neg = Compute(1280f, 720f, 1f, -3);
        UixPauseMenuRects zero = Compute(1280f, 720f, 1f, 0);
        Assert.Empty(neg.Status);
        Assert.Equal(zero.Panel, neg.Panel);
        Assert.Equal(zero.Buttons, neg.Buttons);
    }

    [Theory]
    [InlineData(UixPauseMenuMode.Panel, false)]
    [InlineData(UixPauseMenuMode.Floating, true)]
    public void Compute_FloatingFlag_FollowsMode(UixPauseMenuMode mode, bool floating)
    {
        UixPauseMenuRects r = Compute(1280f, 720f, 1f, 0, mode: mode);
        Assert.Equal(floating, r.Floating);
        // The panel rect is returned in both modes.
        Assert.Equal(Compute(1280f, 720f, 1f, 0).Panel, r.Panel);
    }

    [Theory]
    [InlineData(1280f, 720f, 1.5f)]
    [InlineData(3840f, 2160f, 2f)]
    [InlineData(800f, 600f, 1f)]
    public void Compute_Scrim_WholeWindow(float w, float h, float s)
        => Assert.Equal(new UixRect(0f, 0f, w, h), Compute(w, h, s, 2).Scrim);

    [Fact]
    public void Compute_NoButtons_EmptyArray()
    {
        UixPauseMenuRects r = Compute(1280f, 720f, 1f, 0, groups: Array.Empty<int>());
        Assert.Empty(r.Buttons);
        Assert.True(r.Panel.Height > 0f);
    }

    [Fact]
    public void Compute_NullGroups_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixPauseMenuLayout.Compute(1280f, 720f, 1f, UixPauseMenuMode.Panel, 0, null!));

    // ---------- SpanRows / StatusRowsFor ----------

    [Fact]
    public void SpanRows_BothRows_SpansFromFirstTopToLastBottom()
    {
        UixRect[] rows = Compute(1920f, 1080f, 1f, 2).Status;
        UixRect span = UixPauseMenuLayout.SpanRows(rows, 0, 2);
        Assert.Equal(new UixRect(rows[0].X, rows[0].Y, rows[0].Width, rows[1].Bottom - rows[0].Y), span);
        Assert.Equal(rows[1], UixPauseMenuLayout.SpanRows(rows, 1, 1));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 3)]
    [InlineData(-1, 1)]
    [InlineData(2, 1)]
    [InlineData(1, 2)]
    [InlineData(0, -1)]
    public void SpanRows_OutOfRangeOrCountZero_Default(int first, int count)
    {
        UixRect[] rows = Compute(1920f, 1080f, 1f, 2).Status;
        Assert.Equal(default, UixPauseMenuLayout.SpanRows(rows, first, count));
    }

    [Fact]
    public void SpanRows_Null_Throws() => Assert.Throws<ArgumentNullException>(() => UixPauseMenuLayout.SpanRows(null!, 0, 1));

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(5, 2)]
    public void StatusRowsFor_OneOrTwo(int lines, int rows) => Assert.Equal(rows, UixPauseMenuLayout.StatusRowsFor(lines));

    // ---------- PlainText / IsGeneratedKey / InternetTone ----------

    [Theory]
    [InlineData("Hosting local game (<a href=\"revealip\">click to reveal ip</a>)", "Hosting local game (click to reveal ip)")]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("&lt;b&gt;", "<b>")]
    [InlineData("a &amp; b", "a & b")]
    [InlineData("a&nbsp;b", "a b")]
    [InlineData("<font color=\"#ff0\">Searching</font> for UPnP devices...", "Searching for UPnP devices...")]
    [InlineData("&amp;lt;", "&lt;")] // decoded once
    [InlineData("plain", "plain")]
    public void PlainText_TagsRemoved_EntitiesDecoded(string? vtml, string expected)
        => Assert.Equal(expected, UixPauseMenuLayout.PlainText(vtml));

    [Theory]
    [InlineData("element-1", true)]
    [InlineData("element-42", true)]
    [InlineData("element-0", true)]
    [InlineData("element-", false)]
    [InlineData("element-x", false)]
    [InlineData("element-1a", false)]
    [InlineData("hosttext", false)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("Element-1", false)]
    [InlineData("myelement-1", false)]
    public void IsGeneratedKey(string? key, bool expected) => Assert.Equal(expected, UixPauseMenuLayout.IsGeneratedKey(key));

    [Theory]
    [InlineData(false, "ok", UixPauseStatusTone.Ok)]
    [InlineData(true, "ok", UixPauseStatusTone.Ok)]
    [InlineData(true, null, UixPauseStatusTone.Warn)]
    [InlineData(false, "fail", UixPauseStatusTone.Warn)]
    [InlineData(true, "fail", UixPauseStatusTone.Warn)]
    [InlineData(false, null, UixPauseStatusTone.Neutral)]
    [InlineData(false, "", UixPauseStatusTone.Neutral)]
    public void InternetTone(bool warn, string? status, UixPauseStatusTone expected)
        => Assert.Equal(expected, UixPauseMenuLayout.InternetTone(warn, status));
}

/// <summary>Open-to-LAN / internet confirm (<see cref="UixPauseConfirmLayout"/>, playground <c>PAUSE_CONFIRM</c> / <c>pauseConfirmLayout</c>).</summary>
public class UixPauseConfirmLayoutTests
{
    private const float Eps = 0.006f;

    private static void NearRect(float x, float y, float w, float h, UixRect a, string what)
    {
        Assert.True(Math.Abs(x - a.X) <= Eps && Math.Abs(y - a.Y) <= Eps && Math.Abs(w - a.Width) <= Eps && Math.Abs(h - a.Height) <= Eps,
            $"{what}: expected ({x}, {y}, {w}, {h}), got {a}");
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(500f, UixPauseConfirmLayout.ContentWidth);
        Assert.Equal(32f, UixPauseConfirmLayout.TitleHeight);
        Assert.Equal(10f, UixPauseConfirmLayout.TitleGap);
        Assert.Equal(154f, UixPauseConfirmLayout.BodyHeight);
        Assert.Equal(32f, UixPauseConfirmLayout.SwitchRowHeight);
        Assert.Equal(12f, UixPauseConfirmLayout.SwitchGap);
        Assert.Equal(20f, UixPauseConfirmLayout.ButtonsGap);
        Assert.Equal(240f, UixPauseConfirmLayout.ButtonWidth);
    }

    [Fact]
    public void Compute_1280x720_NoCheckbox()
    {
        UixPauseConfirmRects r = UixPauseConfirmLayout.Compute(1280f, 720f, 1f, false);
        NearRect(366f, 210f, 548f, 300f, r.Panel, "panel");
        NearRect(390f, 230f, 500f, 32f, r.Title, "title");
        NearRect(390f, 272f, 500f, 154f, r.Body, "body");
        Assert.Equal(default, r.SwitchRow);
        NearRect(390f, 446f, 240f, 44f, r.Cancel, "cancel");
        NearRect(650f, 446f, 240f, 44f, r.Confirm, "confirm");
        Assert.Equal(new UixRect(0f, 0f, 1280f, 720f), r.Scrim);
    }

    [Fact]
    public void Compute_1280x720_Checkbox()
    {
        UixPauseConfirmRects r = UixPauseConfirmLayout.Compute(1280f, 720f, 1f, true);
        NearRect(366f, 188f, 548f, 344f, r.Panel, "panel");
        NearRect(390f, 250f, 500f, 154f, r.Body, "body");
        NearRect(390f, 416f, 500f, 32f, r.SwitchRow, "switch");
        NearRect(390f, 468f, 240f, 44f, r.Cancel, "cancel");
        NearRect(650f, 468f, 240f, 44f, r.Confirm, "confirm");
    }

    [Theory]
    [InlineData(500f)]
    [InlineData(420f)]
    [InlineData(560f)]
    public void Compute_NarrowWindow_ButtonsHalveTheContentMinusGap(float w)
    {
        UixPauseConfirmRects r = UixPauseConfirmLayout.Compute(w, 720f, 1f, false);
        float cw = r.Body.Width;
        Assert.True(cw < 500f, $"content {cw}");
        float bw = (cw - 20f) / 2f;
        NearRect(r.Body.X, r.Cancel.Y, bw, 44f, r.Cancel, "cancel");
        NearRect(r.Body.X + cw - bw, r.Cancel.Y, bw, 44f, r.Confirm, "confirm");
        Assert.True(Math.Abs(r.Confirm.X - r.Cancel.Right - 20f) <= Eps, "20 px between the buttons");
    }

    [Fact]
    public void Compute_Scale2_DoublesTheRects()
    {
        UixPauseConfirmRects one = UixPauseConfirmLayout.Compute(1280f, 720f, 1f, true);
        UixPauseConfirmRects two = UixPauseConfirmLayout.Compute(2560f, 1440f, 2f, true);
        foreach ((UixRect a, UixRect b, string what) in new[]
                 {
                     (one.Panel, two.Panel, "panel"), (one.Title, two.Title, "title"), (one.Body, two.Body, "body"),
                     (one.SwitchRow, two.SwitchRow, "switch"), (one.Cancel, two.Cancel, "cancel"), (one.Confirm, two.Confirm, "confirm"),
                 })
        {
            NearRect(a.X * 2f, a.Y * 2f, a.Width * 2f, a.Height * 2f, b, what);
        }
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(float.NaN)]
    [InlineData(-1f)]
    public void Compute_InvalidScale_TreatedAsOne(float s)
        => Assert.Equal(UixPauseConfirmLayout.Compute(1280f, 720f, 1f, true), UixPauseConfirmLayout.Compute(1280f, 720f, s, true));
}

/// <summary>The <c>RestylePauseMenu</c> switch of <c>betteruix-vanilla.json</c> (default on, appended to <see cref="UixVanillaUiConfigJson.Keys"/> after
/// RestyleLoadingScreens; CustomizePlaystyleAsDialog follows it).</summary>
public class UixVanillaUiConfigPauseMenuKeyTests
{
    [Fact]
    public void Default_On_KeyConstant()
    {
        Assert.True(UixVanillaUiConfig.Default.RestylePauseMenu);
        Assert.True(new UixVanillaUiConfig().RestylePauseMenu);
        Assert.Equal("RestylePauseMenu", UixVanillaUiConfigJson.RestylePauseMenuKey);
    }

    [Fact]
    public void Keys_Appended_AfterRestyleLoadingScreens_BeforeCustomizePlaystyleAsDialog_NotInOtherGroups()
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.Keys;
        // Merge-stable: the keys appended from RestyleLoadingScreens on, in order (neighbours, not distances from the end).
        string[] chain =
        {
            "RestyleLoadingScreens", "RestylePauseMenu", "CustomizePlaystyleAsDialog", "ShowMovieCredits", "ReplaceMainMenuWorldEdit",
            "QuickReturnHome", "ShowHomeLayerBehindScreens", "ReplaceMainMenuConfirm", "ReplaceMainMenuMessage",
            "ReplaceMainMenuModDownloads", "ReplaceMainMenuLoginUpdate", "ReplaceMainMenuServerDashboard", "RestyleMainMenuDevLog",
            "SkinEvenBetterHandbook",
        };
        Assert.Equal(chain, keys.SkipWhile(k => k != chain[0]).Take(chain.Length));
        Assert.Single(keys, k => string.Equals(k, "RestylePauseMenu", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("RestylePauseMenu", UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain("RestylePauseMenu", UixVanillaUiConfigJson.HudKeys);
    }

    [Theory]
    [InlineData("RestylePauseMenu")]
    [InlineData("restylepausemenu")]
    [InlineData("RESTYLEPAUSEMENU")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Fact]
    public void IsKnownKey_Typo_False() => Assert.False(UixVanillaUiConfigJson.IsKnownKey("RestylePauseMenus"));

    [Fact]
    public void Parse_Off_OnlyThatSwitch()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "RestylePauseMenu": false }""");
        Assert.Equal(new UixVanillaUiConfig { RestylePauseMenu = false }, r.Config);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_FileWithoutTheKey_DefaultOn_NeedsRewrite()
    {
        string json = "{ " + string.Join(", ", UixVanillaUiConfigJson.Keys.Where(k => k != "RestylePauseMenu").Select(k => $"\"{k}\": false")) + " }";
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.Config.RestylePauseMenu);
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_InvalidValue_DefaultOnWithError()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "RestylePauseMenu": "maybe" }""");
        Assert.True(r.Config.RestylePauseMenu);
        Assert.Contains("RestylePauseMenu", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Serialize_Parse_RoundTrip(bool value)
    {
        var config = new UixVanillaUiConfig { RestylePauseMenu = value, ReplaceHotbar = !value };
        string json = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains("\"RestylePauseMenu\"", json, StringComparison.Ordinal);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, r.Config.RestylePauseMenu);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void EqualsAndHashCode_IncludeTheSwitch()
    {
        UixVanillaUiConfig on = UixVanillaUiConfig.Default;
        UixVanillaUiConfig off = on with { RestylePauseMenu = false };
        Assert.NotEqual(on, off);
        Assert.NotEqual(on.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, new UixVanillaUiConfig { RestylePauseMenu = false });
        Assert.Equal(off.GetHashCode(), new UixVanillaUiConfig { RestylePauseMenu = false }.GetHashCode());
    }
}
