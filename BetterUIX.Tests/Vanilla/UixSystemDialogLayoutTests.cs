using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixSystemDialogLayoutTests
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 3)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    /// <summary>Every rect inside the padded content box (<paramref name="top"/> = first content y: title bar or padding).</summary>
    private static void AssertInside(float width, float height, float top, IEnumerable<UixRect> rects)
    {
        var content = new UixRect(P, P, width - 2 * P, height - 2 * P);
        foreach (UixRect r in rects)
        {
            Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height), r.ToString());
            Assert.True(r.Width >= 0f && r.Height >= 0f, r.ToString());
            Assert.True(r.X >= content.X - 1e-3f && r.Right <= content.Right + 1e-3f, $"{r} outside {content}");
            Assert.True(r.Y >= top - 1e-3f && r.Bottom <= content.Bottom + 1e-3f, $"{r} outside {content}");
        }
    }

    private static void AssertNoOverlaps(params UixRect[] rects)
    {
        UixRect[] present = rects.Where(r => r.Width > 0f && r.Height > 0f).ToArray();
        for (int i = 0; i < present.Length; i++)
        {
            for (int j = i + 1; j < present.Length; j++)
            {
                Assert.False(present[i].Intersects(present[j]), $"{present[i]} overlaps {present[j]}");
            }
        }
    }

    // ---------- First launch ----------

    [Fact]
    public void FirstLaunch_ExactNumbers()
    {
        UixFirstLaunchGeometry g = UixSystemDialogLayout.FirstLaunch(100f, 36f, 230f, 100f);
        AssertRect(new UixRect(10, 10, 400, 100), g.Text);
        AssertRect(new UixRect(10, 120, 230, 36), g.Never);
        AssertRect(new UixRect(310, 120, 100, 36), g.Close);
        Assert.Equal(420f, g.Width);
        Assert.Equal(166f, g.Height);
    }

    [Fact]
    public void FirstLaunch_WideButtons_ContentGrows()
    {
        UixFirstLaunchGeometry g = UixSystemDialogLayout.FirstLaunch(100f, 36f, 350f, 150f);
        Assert.Equal(508f, g.Text.Width);
        Assert.Equal(528f, g.Width);
        Assert.Equal(368f, g.Close.X);
    }

    [Fact]
    public void FirstLaunch_NaN_CountsAsZero()
    {
        UixFirstLaunchGeometry g = UixSystemDialogLayout.FirstLaunch(float.NaN, -1f, float.NaN, -5f);
        Assert.Equal(0f, g.Text.Height);
        Assert.Equal(0f, g.Never.Width);
        Assert.Equal(0f, g.Close.Height);
        Assert.Equal(420f, g.Width);
        Assert.Equal(30f, g.Height);
    }

    [Theory]
    [InlineData(100f, 230f, 100f)]
    [InlineData(300f, 350f, 150f)]
    public void FirstLaunch_Invariants(float textHeight, float neverWidth, float closeWidth)
    {
        UixFirstLaunchGeometry g = UixSystemDialogLayout.FirstLaunch(textHeight, 36f, neverWidth, closeWidth);
        AssertInside(g.Width, g.Height, P, new[] { g.Text, g.Never, g.Close });
        AssertNoOverlaps(g.Text, g.Never, g.Close);
    }

    // ---------- Story generation failed ----------

    [Fact]
    public void StoryGenFailed_ExactNumbers()
    {
        UixStoryGenFailedGeometry g = UixSystemDialogLayout.StoryGenFailed();
        AssertRect(new UixRect(10, 32, 608, 508), g.Well);
        AssertRect(new UixRect(18, 36, 592, 500), g.Text);
        AssertRect(new UixRect(622, 32, 14, 508), g.Scrollbar);
        Assert.Equal(646f, g.Width);
        Assert.Equal(550f, g.Height);
        Assert.True(g.Well.Contains(g.Text));
        AssertInside(g.Width, g.Height, Top, new[] { g.Well, g.Text, g.Scrollbar });
        AssertNoOverlaps(g.Well, g.Scrollbar);
    }

    // ---------- Confirm remapping ----------

    [Fact]
    public void ConfirmRemapping_ExactNumbers()
    {
        UixConfirmRemappingGeometry g = UixSystemDialogLayout.ConfirmRemapping(80f, 20f, 36f, 140f, 110f, 130f);
        AssertRect(new UixRect(10, 32, 500, 80), g.Text);
        AssertRect(new UixRect(10, 122, 25, 25), g.Switch);
        AssertRect(new UixRect(43, 124, 467, 20), g.SwitchLabel); // R9: 122 + floor((25 - 20) / 2)
        AssertRect(new UixRect(10, 163, 140, 36), g.Remind);
        AssertRect(new UixRect(262, 163, 110, 36), g.Ignore);
        AssertRect(new UixRect(380, 163, 130, 36), g.Apply);
        Assert.Equal(520f, g.Width);
        Assert.Equal(209f, g.Height);
    }

    [Fact]
    public void ConfirmRemapping_TallLabel_SwitchCentred()
    {
        UixConfirmRemappingGeometry g = UixSystemDialogLayout.ConfirmRemapping(80f, 40f, 36f, 140f, 110f, 130f);
        Assert.Equal(129f, g.Switch.Y, 3); // R9: 122 + floor((40 - 25) / 2)
        Assert.Equal(122f, g.SwitchLabel.Y, 3);
        Assert.Equal(178f, g.Remind.Y);
        Assert.Equal(178f, g.Ignore.Y);
        Assert.Equal(178f, g.Apply.Y);
        // Floor centring (R9, UixPixel.CenterUnscaled): the odd leftover unit goes below the switch, so its centre sits 0.5 above
        // the label's.
        Assert.Equal(g.SwitchLabel.CenterY - 0.5f, g.Switch.CenterY, 3);
    }

    [Fact]
    public void ConfirmRemapping_WideButtons_ContentGrows()
    {
        UixConfirmRemappingGeometry g = UixSystemDialogLayout.ConfirmRemapping(80f, 20f, 36f, 200f, 200f, 200f);
        Assert.Equal(616f, g.Text.Width);
        Assert.Equal(636f, g.Width);
        Assert.Equal(g.Remind.Right + UixSystemDialogLayout.ButtonGap, g.Ignore.X, 3);
        Assert.Equal(g.Ignore.Right + UixSystemDialogLayout.ButtonGap, g.Apply.X, 3);
    }

    [Theory]
    [InlineData(80f, 20f, 140f, 110f, 130f)]
    [InlineData(80f, 40f, 140f, 110f, 130f)]
    [InlineData(10f, 60f, 200f, 200f, 200f)]
    public void ConfirmRemapping_Invariants(float textHeight, float labelHeight, float rw, float iw, float aw)
    {
        UixConfirmRemappingGeometry g = UixSystemDialogLayout.ConfirmRemapping(textHeight, labelHeight, 36f, rw, iw, aw);
        AssertInside(g.Width, g.Height, Top, new[] { g.Text, g.Switch, g.SwitchLabel, g.Remind, g.Ignore, g.Apply });
        AssertNoOverlaps(g.Text, g.Switch, g.SwitchLabel, g.Remind, g.Ignore, g.Apply);
    }

    // ---------- Log viewer ----------

    [Fact]
    public void LogViewer_ExactNumbers()
    {
        UixLogViewerGeometry g = UixSystemDialogLayout.LogViewer(20f, 36f, 100f);
        AssertRect(new UixRect(10, 32, 908, 20), g.Heading);
        AssertRect(new UixRect(10, 58, 908, 300), g.Well);
        AssertRect(new UixRect(18, 62, 892, 292), g.Text);
        AssertRect(new UixRect(922, 58, 14, 300), g.Scrollbar);
        AssertRect(new UixRect(836, 374, 100, 36), g.Close);
        Assert.Equal(946f, g.Width);
        Assert.Equal(420f, g.Height);
        Assert.True(g.Well.Contains(g.Text));
        AssertInside(g.Width, g.Height, Top, new[] { g.Heading, g.Well, g.Text, g.Scrollbar, g.Close });
        AssertNoOverlaps(g.Heading, g.Well, g.Scrollbar, g.Close);
    }

    [Fact]
    public void LogViewerFitted_Narrowed_ExactNumbers()
    {
        UixLogViewerGeometry g = UixSystemDialogLayout.LogViewerFitted(20f, 36f, 100f, 700f);
        Assert.Equal(700f, g.Width);
        Assert.Equal(662f, g.Well.Width);
        Assert.Equal(662f, g.Heading.Width);
        AssertRect(new UixRect(676, 58, 14, 300), g.Scrollbar);
        AssertRect(new UixRect(590, 374, 100, 36), g.Close);
        Assert.Equal(420f, g.Height);
        Assert.True(g.Well.Contains(g.Text));
        AssertInside(g.Width, g.Height, Top, new[] { g.Heading, g.Well, g.Text, g.Scrollbar, g.Close });
        AssertNoOverlaps(g.Heading, g.Well, g.Scrollbar, g.Close);
    }

    [Fact]
    public void LogViewerFitted_TooNarrow_WellAtMinimum()
    {
        UixLogViewerGeometry g = UixSystemDialogLayout.LogViewerFitted(20f, 36f, 100f, 100f);
        Assert.Equal(308f, g.Well.Width);
        Assert.Equal(292f, g.Text.Width);
        Assert.Equal(346f, g.Width);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(5000f)]
    public void LogViewerFitted_NotFiniteOrWide_EqualsFullLogViewer(float maxWidth)
    {
        UixLogViewerGeometry g = UixSystemDialogLayout.LogViewerFitted(20f, 36f, 100f, maxWidth);
        Assert.Equal(UixSystemDialogLayout.LogViewer(20f, 36f, 100f), g);
        Assert.Equal(946f, g.Width);
    }

    // ---------- Host not responding ----------

    [Fact]
    public void Disconnected_ExactNumbers()
    {
        UixDisconnectedGeometry g = UixSystemDialogLayout.Disconnected(40f, 20f);
        AssertRect(new UixRect(10, 10, 310, 40), g.Text);
        AssertRect(new UixRect(337, 10, 25, 25), g.Signal); // R9: 330 + floor((40 - 25) / 2)
        AssertRect(new UixRect(330, 39, 40, 20), g.Counter);
        Assert.Equal(380f, g.Width);
        Assert.Equal(69f, g.Height);
        Assert.Equal(310f, UixSystemDialogLayout.DisconnectedTextWidth);
    }

    [Fact]
    public void Disconnected_TallText_HeightFollowsText()
    {
        Assert.Equal(80f, UixSystemDialogLayout.Disconnected(60f, 20f).Height);
    }

    [Theory]
    [InlineData(40f, 20f)]
    [InlineData(60f, 20f)]
    [InlineData(float.NaN, float.NaN)]
    public void Disconnected_Invariants(float textHeight, float lineHeight)
    {
        UixDisconnectedGeometry g = UixSystemDialogLayout.Disconnected(textHeight, lineHeight);
        AssertInside(g.Width, g.Height, P, new[] { g.Text, g.Signal, g.Counter });
        AssertNoOverlaps(g.Text, g.Signal, g.Counter);
        // Floor centring (R9): the signal's left margin in the counter column is floor((40 - 25) / 2); the odd unit goes right.
        Assert.Equal(g.Counter.X + UixPixel.CenterUnscaled(g.Counter.Width, g.Signal.Width), g.Signal.X, 3);
        Assert.InRange(g.Counter.CenterX - g.Signal.CenterX, 0f, 0.5f);
    }

    // ---------- Signal bars ----------

    [Fact]
    public void SignalBars_ExactNumbers()
    {
        UixRect[] bars = UixSystemDialogLayout.SignalBars(new UixRect(0, 0, 25, 25));
        Assert.Equal(4, bars.Length);
        AssertRect(new UixRect(1, 18, 4, 6), bars[0]);
        AssertRect(new UixRect(7, 13, 4, 11), bars[1]);
        AssertRect(new UixRect(13, 8, 4, 16), bars[2]);
        AssertRect(new UixRect(19, 3, 4, 21), bars[3]);
        Assert.All(bars, b => Assert.Equal(24f, b.Bottom, 3));
    }

    [Fact]
    public void SignalBars_DoubleBox_AllDoubled()
    {
        UixRect[] small = UixSystemDialogLayout.SignalBars(new UixRect(0, 0, 25, 25));
        UixRect[] big = UixSystemDialogLayout.SignalBars(new UixRect(0, 0, 50, 50));
        for (int i = 0; i < small.Length; i++)
        {
            AssertRect(new UixRect(small[i].X * 2, small[i].Y * 2, small[i].Width * 2, small[i].Height * 2), big[i]);
        }
    }

    [Fact]
    public void SignalBars_OffsetBox_Translated()
    {
        // The Disconnected dialog's signal box (337, 10 after R9 floor centring).
        UixRect[] bars = UixSystemDialogLayout.SignalBars(new UixRect(337f, 10, 25, 25));
        AssertRect(new UixRect(338f, 28, 4, 6), bars[0]);
        AssertRect(new UixRect(356f, 13, 4, 21), bars[3]);
        var box = new UixRect(337f, 10, 25, 25);
        Assert.All(bars, b => Assert.True(box.Contains(b), $"{b} outside {box}"));
    }

    // ---------- ButtonWidth ----------

    [Theory]
    [InlineData(80.2, 100f)]
    [InlineData(120.2, 121f)]
    [InlineData(100.0, 100f)]
    [InlineData(double.NaN, 100f)]
    [InlineData(double.PositiveInfinity, 100f)]
    [InlineData(-50.0, 100f)]
    public void ButtonWidth_ExactValues(double measured, float expected)
    {
        Assert.Equal(expected, UixSystemDialogLayout.ButtonWidth(measured));
    }
}
