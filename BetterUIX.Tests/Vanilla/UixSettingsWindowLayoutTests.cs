using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixSettingsWindowLayoutTests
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

    // ---------- Constants ----------

    /// <summary>A slider's value text ("100 light sources" in another language) widens its column instead of running over the track.</summary>
    [Theory]
    [InlineData(0f, 92f)]
    [InlineData(92f, 92f)]
    [InlineData(120.4f, 121f)]
    [InlineData(500f, 170f)]
    [InlineData(float.NaN, 92f)]
    public void ValueColumn_GrowsToItsText(float widest, float expected)
        => Assert.Equal(expected, UixSettingsWindowLayout.ValueColumn(widest));

    [Fact]
    public void Constants()
    {
        Assert.Equal(880f, UixSettingsWindowLayout.DefaultWidth);
        Assert.Equal(600f, UixSettingsWindowLayout.DefaultHeight);
        Assert.Equal(640f, UixSettingsWindowLayout.MinWidth);
        Assert.Equal(400f, UixSettingsWindowLayout.MinHeight);
        Assert.Equal(20f, UixSettingsWindowLayout.ScreenMargin);
        Assert.Equal(184f, UixSettingsWindowLayout.NavWidth);
        Assert.Equal(14f, UixSettingsWindowLayout.ColumnGap);
        Assert.Equal(36f, UixSettingsWindowLayout.SearchHeight);
        Assert.Equal(10f, UixSettingsWindowLayout.NavGap);
        Assert.Equal(36f, UixSettingsWindowLayout.BackHeight);
        Assert.Equal(10f, UixSettingsWindowLayout.BannerGap);
        Assert.Equal(26f, UixSettingsWindowLayout.SectionHeaderHeight);
        Assert.Equal(14f, UixSettingsWindowLayout.SectionGap);
        Assert.Equal(7f, UixSettingsWindowLayout.RowPaddingY);
        Assert.Equal(2f, UixSettingsWindowLayout.RowGap);
        Assert.Equal(272f, UixSettingsWindowLayout.ControlWidth);
        Assert.Equal(16f, UixSettingsWindowLayout.LabelGap);
        Assert.Equal(2f, UixSettingsWindowLayout.DescriptionGap);
        Assert.Equal(92f, UixSettingsWindowLayout.ValueLabelWidth);
        Assert.Equal(220f, UixSettingsWindowLayout.FieldWidth);
    }

    // ---------- Size ----------

    [Theory]
    [InlineData(1280f, 720f, 880f, 600f)]
    [InlineData(1920f, 1080f, 880f, 600f)]
    [InlineData(640f, 480f, 640f, 440f)]
    [InlineData(900.6f, 600.6f, 860f, 560f)] // floored
    [InlineData(100f, 100f, 640f, 400f)]     // tiny screen -> minimum size
    [InlineData(0f, 0f, 640f, 400f)]
    [InlineData(-500f, -500f, 640f, 400f)]
    [InlineData(float.NaN, float.NaN, 880f, 600f)]
    [InlineData(float.PositiveInfinity, float.NegativeInfinity, 880f, 600f)]
    [InlineData(float.NaN, 500f, 880f, 460f)]
    public void Size(float screenW, float screenH, float expectedW, float expectedH)
    {
        (float w, float h) = UixSettingsWindowLayout.Size(screenW, screenH);
        Near(expectedW, w);
        Near(expectedH, h);
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_1280x720()
    {
        UixSettingsWindowGeometry g = UixSettingsWindowLayout.Compute(1280f, 720f);
        Near(880f, g.Width);
        Near(600f, g.Height);
        NearRect(new UixRect(10f, 32f, 184f, 36f), g.Search);
        NearRect(new UixRect(10f, 78f, 184f, 466f), g.Nav);
        NearRect(new UixRect(10f, 554f, 184f, 36f), g.Back);
        NearRect(new UixRect(208f, 32f, 662f, 558f), g.Content);
    }

    // ---------- NavWidthFor / measured left column (TODO-0428) ----------

    [Fact]
    public void NavConstants()
    {
        Assert.Equal(248f, UixSettingsWindowLayout.NavMaxWidth);
        Assert.Equal(0.3f, UixSettingsWindowLayout.NavMaxRatio);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-10f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void NavWidthFor_NotMeasured_DesignWidth(float preferred)
    {
        Near(184f, UixSettingsWindowLayout.NavWidthFor(880f, preferred));
    }

    [Theory]
    [InlineData(880f, 100f, 184f)]    // below the design width: the design width is a minimum
    [InlineData(880f, 184f, 184f)]
    [InlineData(880f, 200.2f, 201f)]  // rounded up
    [InlineData(880f, 248f, 248f)]
    [InlineData(880f, 400f, 248f)]    // NavMaxWidth (0.3 x 880 = 264 would allow more)
    [InlineData(640f, 400f, 192f)]    // 0.3 x 640 = 192 < NavMaxWidth
    [InlineData(640f, 190.5f, 191f)]
    [InlineData(500f, 400f, 184f)]    // 0.3 x 500 = 150: never below the design width
    [InlineData(float.NaN, 400f, 184f)] // a non-finite window: no room to grow
    [InlineData(float.PositiveInfinity, 400f, 184f)]
    [InlineData(-880f, 400f, 184f)]
    public void NavWidthFor_ClampedToDesignAndMaxima(float window, float preferred, float expected)
    {
        Near(expected, UixSettingsWindowLayout.NavWidthFor(window, preferred));
    }

    [Fact]
    public void NavWidthFor_RatioRoundsHalfUp()
    {
        // 0.3 x 645 = 193.5 -> 194.
        Near(194f, UixSettingsWindowLayout.NavWidthFor(645f, 400f));
    }

    [Fact]
    public void ComputeForSize_NavPreferred_WidensSearchNavAndBack_ContentShrinks()
    {
        UixSettingsWindowGeometry g = UixSettingsWindowLayout.ComputeForSize(880f, 600f, 230f);
        NearRect(new UixRect(10f, 32f, 230f, 36f), g.Search);
        NearRect(new UixRect(10f, 78f, 230f, 466f), g.Nav);
        NearRect(new UixRect(10f, 554f, 230f, 36f), g.Back);
        NearRect(new UixRect(254f, 32f, 616f, 558f), g.Content);
        Near(880f, g.Width);
        Near(600f, g.Height);
        Near(g.Content.Right, g.Width - UixDialogShellLayout.Padding);
    }

    [Fact]
    public void ComputeForSize_NoPreference_Unchanged()
    {
        UixSettingsWindowGeometry plain = UixSettingsWindowLayout.ComputeForSize(880f, 600f);
        Assert.Equal(plain, UixSettingsWindowLayout.ComputeForSize(880f, 600f, 0f));
        Assert.Equal(plain, UixSettingsWindowLayout.ComputeForSize(880f, 600f, 150f)); // narrower than the design width
        Assert.Equal(plain, UixSettingsWindowLayout.ComputeForSize(880f, 600f, float.NaN));
        Near(184f, plain.Nav.Width);
        Near(208f, plain.Content.X);
    }

    [Fact]
    public void Compute_NavPreferred_UsesTheScreenSizedWindow()
    {
        // 1280 x 720 -> 880 x 600; a 400 wide list capped at 248.
        UixSettingsWindowGeometry g = UixSettingsWindowLayout.Compute(1280f, 720f, 400f);
        Near(248f, g.Nav.Width);
        NearRect(new UixRect(272f, 32f, 598f, 558f), g.Content);
        Assert.Equal(UixSettingsWindowLayout.Compute(1280f, 720f), UixSettingsWindowLayout.Compute(1280f, 720f, 0f));
    }

    [Fact]
    public void Compute_MinimumSize()
    {
        UixSettingsWindowGeometry g = UixSettingsWindowLayout.Compute(float.NaN, 0f);
        Near(880f, g.Width);
        Near(400f, g.Height);
        // bottom 390, back 354, nav 78 .. 344
        NearRect(new UixRect(10f, 354f, 184f, 36f), g.Back);
        NearRect(new UixRect(10f, 78f, 184f, 266f), g.Nav);
        NearRect(new UixRect(208f, 32f, 662f, 358f), g.Content);
    }

    [Fact]
    public void Compute_AllRectsInsideWindow()
    {
        foreach ((float w, float h) in new[] { (1280f, 720f), (640f, 480f), (0f, 0f), (float.NaN, float.NaN), (5000f, 3000f) })
        {
            UixSettingsWindowGeometry g = UixSettingsWindowLayout.Compute(w, h);
            foreach (UixRect r in new[] { g.Search, g.Nav, g.Back, g.Content })
            {
                Assert.True(r.X >= 0f && r.Y >= 0f && r.Width >= 0f && r.Height >= 0f);
                Assert.True(r.Right <= g.Width + Eps && r.Bottom <= g.Height + Eps);
            }
        }
    }

    // ---------- Viewport ----------

    private static readonly UixRect Content = new(208f, 32f, 662f, 558f);

    [Theory]
    [InlineData(0f)]
    [InlineData(-10f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    public void Viewport_NoBanner_Content(float banner)
    {
        Assert.Equal(Content, UixSettingsWindowLayout.Viewport(Content, banner));
    }

    [Fact]
    public void Viewport_Banner_BelowWithGap()
    {
        NearRect(new UixRect(208f, 102f, 662f, 488f), UixSettingsWindowLayout.Viewport(Content, 60f));
    }

    [Theory]
    [InlineData(600f)]
    [InlineData(548f)] // 548 + 10 = 558 exactly
    [InlineData(float.PositiveInfinity)]
    public void Viewport_BannerTallerThanContent_ZeroHeight(float banner)
    {
        NearRect(new UixRect(208f, 590f, 662f, 0f), UixSettingsWindowLayout.Viewport(Content, banner));
    }

    // ---------- TextWidth ----------

    [Theory]
    [InlineData(662f, 374f)]
    [InlineData(288f, 0f)]
    [InlineData(300f, 12f)]
    [InlineData(100f, 0f)]
    [InlineData(0f, 0f)]
    [InlineData(-50f, 0f)]
    public void TextWidth(float rowWidth, float expected)
    {
        Near(expected, UixSettingsWindowLayout.TextWidth(rowWidth));
    }

    // ---------- LayoutRows ----------

    [Fact]
    public void LayoutRows_Empty()
    {
        UixSettingsRowsLayout l = UixSettingsWindowLayout.LayoutRows(Array.Empty<UixSettingsLayoutItem>(), 662f);
        Assert.Empty(l.Items);
        Assert.Equal(0f, l.Height);
    }

    [Fact]
    public void LayoutRows_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixSettingsWindowLayout.LayoutRows(null!, 662f));
    }

    [Fact]
    public void LayoutRows_HeadersRowsAndNote()
    {
        var items = new[]
        {
            UixSettingsLayoutItem.Header(),
            UixSettingsLayoutItem.Row(40f, 32f),
            UixSettingsLayoutItem.Row(20f, 36f, 100f),
            UixSettingsLayoutItem.Header(),
            UixSettingsLayoutItem.Note(30f),
        };
        UixSettingsRowsLayout l = UixSettingsWindowLayout.LayoutRows(items, 662f);
        Assert.Equal(5, l.Items.Count);

        // First header: no gap above.
        NearRect(new UixRect(0f, 0f, 662f, 26f), l.Items[0].Row);
        NearRect(l.Items[0].Row, l.Items[0].Text);
        Assert.Equal(default(UixRect), l.Items[0].Control);

        // Row: text taller than control; control right-aligned, centred.
        NearRect(new UixRect(0f, 26f, 662f, 54f), l.Items[1].Row);
        NearRect(new UixRect(0f, 33f, 374f, 40f), l.Items[1].Text);
        NearRect(new UixRect(390f, 37f, 272f, 32f), l.Items[1].Control);

        // Next row: row gap 2; control taller than text; custom control width.
        NearRect(new UixRect(0f, 82f, 662f, 50f), l.Items[2].Row);
        NearRect(new UixRect(0f, 97f, 374f, 20f), l.Items[2].Text);
        NearRect(new UixRect(562f, 89f, 100f, 36f), l.Items[2].Control);

        // Header after rows: section gap 14 above.
        NearRect(new UixRect(0f, 146f, 662f, 26f), l.Items[3].Row);

        // Note right after a header: no row gap, full-width text, no control.
        NearRect(new UixRect(0f, 172f, 662f, 44f), l.Items[4].Row);
        NearRect(new UixRect(0f, 179f, 662f, 30f), l.Items[4].Text);
        Assert.Equal(default(UixRect), l.Items[4].Control);

        Near(216f, l.Height);
    }

    [Fact]
    public void LayoutRows_ConsecutiveHeaders_EachGetsGap()
    {
        UixSettingsRowsLayout l = UixSettingsWindowLayout.LayoutRows(
            new[] { UixSettingsLayoutItem.Header(), UixSettingsLayoutItem.Header() }, 500f);
        Near(40f, l.Items[1].Row.Y); // 26 + 14
        Near(66f, l.Height);
    }

    [Theory]
    [InlineData(0f, 272f)]
    [InlineData(-10f, 272f)]
    [InlineData(float.NaN, 272f)]
    [InlineData(500f, 272f)]
    [InlineData(272f, 272f)]
    [InlineData(50f, 50f)]
    public void LayoutRows_ControlWidth_DefaultAndClamp(float controlWidth, float expected)
    {
        UixSettingsRowsLayout l = UixSettingsWindowLayout.LayoutRows(new[] { UixSettingsLayoutItem.Row(20f, 20f, controlWidth) }, 662f);
        Near(expected, l.Items[0].Control.Width);
        Near(662f - expected, l.Items[0].Control.X);
    }

    [Fact]
    public void LayoutRows_NegativeHeights_TreatedAsZero()
    {
        UixSettingsRowsLayout l = UixSettingsWindowLayout.LayoutRows(new[] { UixSettingsLayoutItem.Row(-10f, -5f) }, 662f);
        NearRect(new UixRect(0f, 0f, 662f, 14f), l.Items[0].Row);
        Near(0f, l.Items[0].Text.Height);
        Near(0f, l.Items[0].Control.Height);
        Near(14f, l.Height);
    }

    [Fact]
    public void LayoutRows_NaNHeights_TreatedAsZero()
    {
        UixSettingsRowsLayout l = UixSettingsWindowLayout.LayoutRows(
            new[] { UixSettingsLayoutItem.Row(float.NaN, float.NaN), UixSettingsLayoutItem.Note(float.NaN) }, 662f);
        Assert.All(l.Items, i => Assert.True(float.IsFinite(i.Row.Height) && float.IsFinite(i.Text.Y)));
        Near(30f, l.Height); // 14 + 2 + 14
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-100f)]
    [InlineData(float.PositiveInfinity)]
    public void LayoutRows_InvalidWidth_Zero(float width)
    {
        UixSettingsRowsLayout l = UixSettingsWindowLayout.LayoutRows(
            new[] { UixSettingsLayoutItem.Header(), UixSettingsLayoutItem.Row(20f, 20f) }, width);
        Near(0f, l.Items[0].Row.Width);
        Near(0f, l.Items[1].Row.Width);
        Near(0f, l.Items[1].Text.Width);
        Near(60f, l.Height);
    }

    [Fact]
    public void LayoutRows_NoteIgnoresControlHeight()
    {
        var note = new UixSettingsLayoutItem(false, 20f, 100f, 50f, FullWidth: true);
        UixSettingsRowsLayout l = UixSettingsWindowLayout.LayoutRows(new[] { note }, 662f);
        Near(34f, l.Items[0].Row.Height);
        Assert.Equal(default(UixRect), l.Items[0].Control);
    }

    [Fact]
    public void LayoutItem_Factories()
    {
        Assert.Equal(new UixSettingsLayoutItem(true, 0f, 0f), UixSettingsLayoutItem.Header());
        Assert.Equal(new UixSettingsLayoutItem(false, 1f, 2f, 3f), UixSettingsLayoutItem.Row(1f, 2f, 3f));
        Assert.Equal(new UixSettingsLayoutItem(false, 5f, 0f, 0f, true), UixSettingsLayoutItem.Note(5f));
    }

    // ---------- KeepPosition ----------

    [Fact]
    public void KeepPosition_UnscalesByGuiScale()
    {
        Assert.Equal((100, 50), UixSettingsWindowLayout.KeepPosition(200, 100, 2, 400, 300, 1280, 720));
    }

    [Fact]
    public void KeepPosition_ScaleOne_Unchanged()
    {
        Assert.Equal((300, 200), UixSettingsWindowLayout.KeepPosition(300, 200, 1, 400, 300, 1280, 720));
    }

    [Fact]
    public void KeepPosition_ClampsRightAndBottom_WithMargin()
    {
        // max x = 1280 - 20 - 400 = 860, max y = 720 - 20 - 300 = 400
        Assert.Equal((860, 400), UixSettingsWindowLayout.KeepPosition(2000, 1000, 1, 400, 300, 1280, 720));
        Assert.Equal((860, 400), UixSettingsWindowLayout.KeepPosition(4000, 2000, 2, 400, 300, 1280, 720));
    }

    [Fact]
    public void KeepPosition_ClampsLeftAndTop_ToMargin()
    {
        Assert.Equal((20, 20), UixSettingsWindowLayout.KeepPosition(-50, 5, 1, 400, 300, 1280, 720));
    }

    [Fact]
    public void KeepPosition_ExactlyAtMaximum_Kept()
    {
        Assert.Equal((860, 400), UixSettingsWindowLayout.KeepPosition(860, 400, 1, 400, 300, 1280, 720));
    }

    [Fact]
    public void KeepPosition_WindowLargerThanScreen_AtMargin()
    {
        Assert.Equal((20, 20), UixSettingsWindowLayout.KeepPosition(500, 300, 1, 2000, 1000, 1280, 720));
        // Only one axis too large.
        Assert.Equal((20, 200), UixSettingsWindowLayout.KeepPosition(500, 200, 1, 1260, 300, 1280, 720));
    }

    [Theory]
    [InlineData(double.NaN, 100)]
    [InlineData(100, double.NaN)]
    [InlineData(double.PositiveInfinity, 100)]
    [InlineData(100, double.NegativeInfinity)]
    public void KeepPosition_NonFiniteAbs_Null(double absX, double absY)
    {
        Assert.Null(UixSettingsWindowLayout.KeepPosition(absX, absY, 1, 400, 300, 1280, 720));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void KeepPosition_InvalidScale_TreatedAsOne(double scale)
    {
        Assert.Equal((200, 100), UixSettingsWindowLayout.KeepPosition(200, 100, scale, 400, 300, 1280, 720));
    }

    [Fact]
    public void KeepPosition_RoundsToWholePixels()
    {
        // 201.2 / 2 = 100.6 -> 101; 100.8 / 2 = 50.4 -> 50
        Assert.Equal((101, 50), UixSettingsWindowLayout.KeepPosition(201.2, 100.8, 2, 400, 300, 1280, 720));
        // 1.5 scale: 150 / 1.5 = 100, 100 / 1.5 = 66.67 -> 67
        Assert.Equal((100, 67), UixSettingsWindowLayout.KeepPosition(150, 100, 1.5, 400, 300, 1280, 720));
    }

    [Fact]
    public void KeepPosition_DefaultWindowOn1280x720_HasRoomToMove()
    {
        (float w, float h) = UixSettingsWindowLayout.Size(1280f, 720f);
        // max x = 1280 - 20 - 880 = 380, max y = 720 - 20 - 600 = 100
        Assert.Equal((380, 100), UixSettingsWindowLayout.KeepPosition(10000, 10000, 1, w, h, 1280, 720));
        Assert.Equal((200, 60), UixSettingsWindowLayout.KeepPosition(200, 60, 1, w, h, 1280, 720));
    }
}
