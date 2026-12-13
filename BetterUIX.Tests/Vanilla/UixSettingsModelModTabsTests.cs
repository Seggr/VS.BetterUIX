using System;
using System.Globalization;
using System.Threading;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The settings-model additions for pages with pending edits (native mod-settings pages): <see cref="UixNumberSpec"/>,
/// <see cref="UixSettingsActionBar.Line"/>, <see cref="UixSettingsWindowLayout.ViewportWithBar"/>, the multi-line field sizing and stacked
/// rows, <see cref="UixSettingsComposerNames.IsStale"/> and <see cref="UixSettingsFormat.Number"/>.
/// </summary>
public class UixSettingsModelModTabsTests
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
    public void Constants()
    {
        Assert.Equal(48f, UixSettingsWindowLayout.ActionBarHeight);
        Assert.Equal(8f, UixSettingsWindowLayout.ActionBarGap);
        Assert.Equal(12f, UixSettingsWindowLayout.ActionBarPaddingX);
        Assert.Equal(6f, UixSettingsWindowLayout.StackedGap);
        Assert.Equal(4, UixSettingsWindowLayout.MultiLineMinLines);
        Assert.Equal(16, UixSettingsWindowLayout.MultiLineMaxLines);
        Assert.Equal(3, UixSettingsWindowLayout.MultiLineHeadroomLines);
        Assert.Equal(28f, UixSettingsWindowLayout.ResetSize);
        Assert.Equal(36f, UixSettingsWindowLayout.ResetSlot);
    }

    // ---------- UixNumberSpec ----------

    [Theory]
    [InlineData(0.0, 1.0, true)]
    [InlineData(-5.0, 5.0, true)]
    [InlineData(1.0, 1.0, false)]
    [InlineData(2.0, 1.0, false)]
    [InlineData(double.NegativeInfinity, 1.0, false)]
    [InlineData(0.0, double.PositiveInfinity, false)]
    [InlineData(double.NaN, 1.0, false)]
    public void NumberSpec_IsBounded(double min, double max, bool expected)
    {
        Assert.Equal(expected, new UixNumberSpec(min, max, 1).IsBounded);
    }

    [Fact]
    public void NumberSpec_Defaults()
    {
        var spec = new UixNumberSpec(0, 1, 0.1);
        Assert.False(spec.Integer);
        Assert.Null(spec.Format);
        Assert.False(spec.CommitOnRelease);
    }

    [Theory]
    [InlineData(0.5, 0.5)]
    [InlineData(-3.0, 0.0)]
    [InlineData(12.0, 10.0)]
    [InlineData(double.NaN, 0.0)]
    [InlineData(double.PositiveInfinity, 10.0)]
    [InlineData(double.NegativeInfinity, 0.0)]
    public void NumberSpec_Normalize_Clamps_NaNIsTheLowerEnd(double value, double expected)
    {
        Assert.Equal(expected, new UixNumberSpec(0, 10, 0.5).Normalize(value));
    }

    [Theory]
    [InlineData(2.5, 3.0)]
    [InlineData(-2.5, -3.0)] // away from zero
    [InlineData(2.4, 2.0)]
    [InlineData(-0.4, 0.0)]
    public void NumberSpec_Normalize_Integer_RoundsAwayFromZero(double value, double expected)
    {
        Assert.Equal(expected, new UixNumberSpec(-10, 10, 1, Integer: true).Normalize(value)); // -0.0 equals 0.0
    }

    [Fact]
    public void NumberSpec_Normalize_Integer_RoundsBeforeClamping()
    {
        Assert.Equal(5d, new UixNumberSpec(0, 5, 1, Integer: true).Normalize(5.4));
        Assert.Equal(5d, new UixNumberSpec(0, 5, 1, Integer: true).Normalize(5.6));
        Assert.Equal(-5d, new UixNumberSpec(-5, 5, 1, Integer: true).Normalize(-7.5));
    }

    [Fact]
    public void NumberSpec_Normalize_Unbounded_NoClamp_NaNBecomesZero()
    {
        var spec = new UixNumberSpec(double.NegativeInfinity, double.PositiveInfinity, 0.1);
        Assert.Equal(-1e300, spec.Normalize(-1e300));
        Assert.Equal(1e300, spec.Normalize(1e300));
        Assert.Equal(0d, spec.Normalize(double.NaN));
    }

    [Fact]
    public void NumberSpec_Normalize_HalfOpen()
    {
        var spec = new UixNumberSpec(1, double.PositiveInfinity, 1);
        Assert.Equal(1d, spec.Normalize(-5));
        Assert.Equal(1e9, spec.Normalize(1e9));
        Assert.Equal(1d, spec.Normalize(double.NaN));
    }

    [Fact]
    public void NumberSpec_Normalize_SwappedBounds_StillClamps()
    {
        var spec = new UixNumberSpec(10, 0, 1);
        Assert.Equal(10d, spec.Normalize(50));
        Assert.Equal(0d, spec.Normalize(-50));
        Assert.Equal(4d, spec.Normalize(4));
    }

    [Fact]
    public void NumberSpec_Normalize_NaNBound_ValueKept()
    {
        Assert.Equal(42d, new UixNumberSpec(double.NaN, 10, 1).Normalize(42));
    }

    [Fact]
    public void NumberSpec_Text_FormatOrDefault()
    {
        Assert.Equal("1.25", new UixNumberSpec(0, 2, 0.25).Text(1.25));
        Assert.Equal("1", new UixNumberSpec(0, 2, 1, Integer: true).Text(1.25));
        Assert.Equal("125%", new UixNumberSpec(0, 2, 0.25, Format: v => (v * 100).ToString(CultureInfo.InvariantCulture) + "%").Text(1.25));
    }

    // ---------- UixSettingsFormat.Number ----------

    [Theory]
    [InlineData(0.0, false, "0")]
    [InlineData(1.0, false, "1")]
    [InlineData(1.5, false, "1.5")]
    [InlineData(1.10, false, "1.1")]
    [InlineData(0.125, false, "0.125")]
    [InlineData(0.12345, false, "0.123")]
    [InlineData(-2.25, false, "-2.25")]
    [InlineData(1234567.0, false, "1234567")]
    [InlineData(2.5, true, "3")]
    [InlineData(-2.5, true, "-3")]
    [InlineData(2.4, true, "2")]
    [InlineData(7.0, true, "7")]
    public void Format_Number(double value, bool integer, string expected)
    {
        Assert.Equal(expected, UixSettingsFormat.Number(value, integer));
    }

    [Fact]
    public void Format_Number_NonFinite_Invariant()
    {
        Assert.Equal(double.NaN.ToString(CultureInfo.InvariantCulture), UixSettingsFormat.Number(double.NaN));
        Assert.Equal(double.PositiveInfinity.ToString(CultureInfo.InvariantCulture), UixSettingsFormat.Number(double.PositiveInfinity, integer: true));
    }

    [Fact]
    public void Format_Number_CultureInvariant()
    {
        CultureInfo previous = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal("1.5", UixSettingsFormat.Number(1.5));
            Assert.Equal("1234.5", UixSettingsFormat.Number(1234.5));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = previous;
        }
    }

    // ---------- UixSettingsActionBar ----------

    [Fact]
    public void ActionBar_Defaults()
    {
        var bar = new UixSettingsActionBar();
        Assert.False(bar.SaveEnabled);
        Assert.False(bar.RevertEnabled);
        Assert.Null(bar.Status);
        Assert.Equal(UixSettingsStatusKind.Info, bar.StatusKind);
        Assert.Null(bar.AppliesText);
        Assert.Equal("Save", bar.SaveText);
        Assert.Equal("Revert", bar.RevertText);
        Assert.Null(bar.OnSave);
        Assert.Null(bar.OnRevert);
        Assert.Equal("", bar.Line);
    }

    [Theory]
    [InlineData("Saved.", "Applies at once", "Saved. · Applies at once")]
    [InlineData("Saved.", null, "Saved.")]
    [InlineData(null, "Applies at once", "Applies at once")]
    [InlineData("  ", "Applies at once", "Applies at once")]
    [InlineData("  Saved.  ", "  Applies at once ", "Saved. · Applies at once")]
    [InlineData("", "", "")]
    [InlineData(null, null, "")]
    public void ActionBar_Line_JoinsNonBlankParts(string? status, string? applies, string expected)
    {
        Assert.Equal(expected, new UixSettingsActionBar { Status = status, AppliesText = applies }.Line);
    }

    // ---------- ViewportWithBar ----------

    [Fact]
    public void ViewportWithBar_NoBar_SameAsViewport()
    {
        var content = new UixRect(208f, 32f, 662f, 558f);

        foreach (float bar in new[] { 0f, -10f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
        {
            (UixRect viewport, UixRect barRect) = UixSettingsWindowLayout.ViewportWithBar(content, 40f, bar);
            NearRect(UixSettingsWindowLayout.Viewport(content, 40f), viewport);
            Assert.Equal(default, barRect);
        }
    }

    [Fact]
    public void ViewportWithBar_BarPinnedToTheBottom_RowsAboveWithTheGap()
    {
        var content = new UixRect(208f, 32f, 662f, 558f);

        (UixRect viewport, UixRect bar) = UixSettingsWindowLayout.ViewportWithBar(content, 0f, UixSettingsWindowLayout.ActionBarHeight);

        NearRect(new UixRect(208f, 32f, 662f, 558f - 48f - 8f), viewport);
        NearRect(new UixRect(208f, 32f + 558f - 48f, 662f, 48f), bar);
        Near(bar.Y - UixSettingsWindowLayout.ActionBarGap, viewport.Bottom);
    }

    [Fact]
    public void ViewportWithBar_BelowABanner()
    {
        var content = new UixRect(0f, 0f, 600f, 500f);

        (UixRect viewport, UixRect bar) = UixSettingsWindowLayout.ViewportWithBar(content, 40f, 48f);

        // Banner 40 + gap 10 -> rows start at 50; bar at the bottom (452); rows end 8 above it.
        NearRect(new UixRect(0f, 50f, 600f, 450f - 48f - 8f), viewport);
        NearRect(new UixRect(0f, 452f, 600f, 48f), bar);
    }

    [Fact]
    public void ViewportWithBar_BarTallerThanTheSpace_FillsIt_RowsZero()
    {
        (UixRect viewport, UixRect bar) = UixSettingsWindowLayout.ViewportWithBar(new UixRect(0f, 0f, 300f, 30f), 0f, 48f);

        Near(0f, viewport.Height);
        NearRect(new UixRect(0f, 0f, 300f, 30f), bar);
    }

    [Fact]
    public void ViewportWithBar_RowsNeverNegative()
    {
        (UixRect viewport, UixRect bar) = UixSettingsWindowLayout.ViewportWithBar(new UixRect(0f, 0f, 300f, 52f), 0f, 48f);

        Near(0f, viewport.Height);
        Near(48f, bar.Height);
    }

    // ---------- MultiLineLines / MultiLineFieldHeight ----------

    [Theory]
    [InlineData(null, 4)]                 // 1 line + 3 headroom
    [InlineData("", 4)]
    [InlineData("[1, 2]", 4)]
    [InlineData("a\nb", 5)]
    [InlineData("a\r\nb\r\nc", 6)]        // \r\n counts once
    [InlineData("a\rb\rc\rd", 7)]         // lone \r counts
    [InlineData("a\n", 5)]                // a trailing newline starts a line
    public void MultiLineLines_LinesPlusHeadroom(string? text, int expected)
    {
        Assert.Equal(expected, UixSettingsWindowLayout.MultiLineLines(text));
    }

    [Fact]
    public void MultiLineLines_CappedAtMax_UntilTheTextItselfIsLonger()
    {
        Assert.Equal(16, UixSettingsWindowLayout.MultiLineLines(string.Join("\n", new string[13]))); // 13 + 3
        Assert.Equal(16, UixSettingsWindowLayout.MultiLineLines(string.Join("\n", new string[15]))); // 18 capped
        Assert.Equal(17, UixSettingsWindowLayout.MultiLineLines(string.Join("\n", new string[16]))); // every line + 1
        Assert.Equal(41, UixSettingsWindowLayout.MultiLineLines(string.Join("\n", new string[40])));
    }

    [Theory]
    [InlineData(4, 18f, 12f, 84f)]
    [InlineData(4, 17f, 12f, 80f)]
    [InlineData(3, 17f, 12f, 64f)]     // 63 -> even 64
    [InlineData(4, 16.3f, 10f, 76f)]   // 75.2 -> 76
    [InlineData(4, 16.6f, 10f, 78f)]   // 76.4 -> 77 -> 78
    [InlineData(0, 18f, 12f, 12f)]
    [InlineData(-3, 18f, 12f, 12f)]
    [InlineData(4, float.NaN, 12f, 12f)]
    [InlineData(4, -5f, float.PositiveInfinity, 0f)]
    public void MultiLineFieldHeight_RoundedUpToEven(int lines, float lineHeight, float insets, float expected)
    {
        Near(expected, UixSettingsWindowLayout.MultiLineFieldHeight(lines, lineHeight, insets));
    }

    // ---------- Stacked rows ----------

    [Fact]
    public void StackedRow_Factory()
    {
        UixSettingsLayoutItem item = UixSettingsLayoutItem.StackedRow(30f, 96f, 36f);
        Assert.False(item.IsHeader);
        Assert.True(item.Stacked);
        Assert.Equal(30f, item.TextHeight);
        Assert.Equal(96f, item.ControlHeight);
        Assert.Equal(36f, item.TextReserve);
        Assert.False(item.FullWidth);
        Assert.False(UixSettingsLayoutItem.Row(30f, 20f).Stacked);
    }

    [Fact]
    public void LayoutRows_Stacked_TextOnTop_FieldAcrossBelow()
    {
        UixSettingsRowsLayout l = UixSettingsWindowLayout.LayoutRows(new[]
        {
            UixSettingsLayoutItem.Row(20f, 28f),
            UixSettingsLayoutItem.StackedRow(30f, 96f, 36f),
            UixSettingsLayoutItem.Row(20f, 28f),
        }, 600f);

        // Row 0: 28 + 2 x 7 = 42. Gap 2. Stacked row at 44: 30 + 6 + 96 + 14 = 146.
        UixSettingsRowGeometry stacked = l.Items[1];
        NearRect(new UixRect(0f, 44f, 600f, 146f), stacked.Row);
        NearRect(new UixRect(0f, 51f, 564f, 30f), stacked.Text);
        NearRect(new UixRect(0f, 87f, 600f, 96f), stacked.Control);
        Near(44f + 146f + 2f, l.Items[2].Row.Y);
        Near(44f + 146f + 2f + 42f, l.Height);
    }

    [Fact]
    public void LayoutRows_Stacked_BadInputsClamped()
    {
        UixSettingsRowsLayout l = UixSettingsWindowLayout.LayoutRows(new[]
        {
            UixSettingsLayoutItem.StackedRow(float.NaN, -5f, 9999f),
        }, 300f);

        UixSettingsRowGeometry g = l.Items[0];
        Near(6f + 14f, g.Row.Height);
        Near(0f, g.Text.Width); // reserve clamped to the width
        Near(0f, g.Control.Height);
        Near(300f, g.Control.Width);
    }

    // ---------- UixSettingsComposerNames.IsStale ----------

    [Fact]
    public void ComposerNames_Prefixes()
    {
        Assert.Equal(new[] { "gamesettings-", "bettermods-modsettings" }, UixSettingsComposerNames.Prefixes);
    }

    [Theory]
    [InlineData("gamesettings-graphicsingame", "ingame", "gamesettings-betteruix-modingame", true)]
    [InlineData("gamesettings-graphicsmainingame", "ingame", "gamesettings-betteruixingame", true)]
    [InlineData("bettermods-modsettingsmain", "main", "gamesettings-betteruixmain", true)]
    [InlineData("bettermods-modsettingsingame", "ingame", "gamesettings-betteruixingame", true)]
    [InlineData("gamesettings-betteruix-modingame", "ingame", "gamesettings-betteruix-modingame", false)] // ours
    [InlineData("gamesettings-graphicsmain", "ingame", "x", false)]   // the other host
    [InlineData("escapemenuingame", "ingame", "x", false)]           // not a settings composer
    [InlineData("GameSettings-graphicsingame", "ingame", "x", false)] // ordinal
    [InlineData("gamesettings-graphicsINGAME", "ingame", "x", false)]
    [InlineData("gamesettings-graphicsingame", "", "x", false)]       // a blank suffix matches nothing
    [InlineData("gamesettings-graphicsingame", null, "x", false)]
    [InlineData("", "ingame", "x", false)]
    [InlineData(null, "ingame", "x", false)]
    [InlineData("gamesettings-graphicsingame", "ingame", null, true)]
    public void ComposerNames_IsStale(string? name, string? suffix, string? ours, bool expected)
    {
        Assert.Equal(expected, UixSettingsComposerNames.IsStale(name, suffix, ours));
    }

    [Fact]
    public void ComposerNames_ModPageDialogName_IsASettingsComposer_SoItsOwnLeftoversAreDisposedToo()
    {
        string ours = "gamesettings-graphicsingame";
        Assert.True(UixSettingsComposerNames.IsStale(UixModSettingsTabs.DialogName + "ingame", "ingame", ours));
    }
}
