using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;
using static BetterUIX.Controls.Vanilla.UixBetterModsRowElement;

namespace BetterUIX.Tests.Vanilla;

/// <summary>Geometry of BetterMods' remaining windows, and telling their parts apart by structure (UixBetterModsWindows.cs).</summary>
public class UixBetterModsWindowsTests
{
    // ---------- header ----------

    [Fact]
    public void Header_CloseFlushRight_TitleStopsBeforeIt()
    {
        Assert.Equal(676, UixBetterModsWindowLayout.CloseX(700));
        Assert.Equal(0, UixBetterModsWindowLayout.CloseX(10));

        double icon = UixBetterModsPopupLayout.TitleIconSize + UixBetterModsPopupLayout.TitleIconGap;
        Assert.Equal(700, UixBetterModsWindowLayout.TitleTextWidth(700, icon: false, close: false));
        Assert.Equal(700 - icon, UixBetterModsWindowLayout.TitleTextWidth(700, icon: true, close: false));
        Assert.Equal(700 - icon - 32, UixBetterModsWindowLayout.TitleTextWidth(700, icon: true, close: true));
        Assert.Equal(0, UixBetterModsWindowLayout.TitleTextWidth(20, icon: true, close: true));
        Assert.Equal(UixBetterModsWindowLayout.CloseX(700) - UixBetterModsWindowLayout.CloseGap,
            icon + UixBetterModsWindowLayout.TitleTextWidth(700, icon: true, close: true));
    }

    [Theory]
    [InlineData(40, 24, 8)]
    [InlineData(34, 34, 0)]
    [InlineData(20, 30, 0)]
    public void Header_CentreOffset(double row, double line, double expected)
        => Assert.Equal(expected, UixBetterModsWindowLayout.CentreOffset(row, line));

    [Theory]
    [InlineData(UixBetterModsWindowLayout.TitleHeight)]
    [InlineData(UixBetterModsWindowLayout.LicenseTitleHeight)]
    public void Header_CloseFitsInTheTitleRow(double row)
        => Assert.True(UixBetterModsWindowLayout.CloseTop + UixBetterModsWindowLayout.CloseSize <= row);

    // ---------- queue card ----------

    [Fact]
    public void QueueCard_LogoFillsTheHeight_TextLeavesRoomForTheBox()
    {
        Assert.Equal(UixBetterModsQueueCardLayout.Height, UixBetterModsQueueCardLayout.Logo + 2 * UixBetterModsQueueCardLayout.Pad);
        Assert.Equal(71, UixBetterModsQueueCardLayout.TextLeft);
        Assert.Equal(563, UixBetterModsQueueCardLayout.BoxLeft(600));
        Assert.Equal(563 - 10 - 71, UixBetterModsQueueCardLayout.TextWidth(600, checkbox: true));
        Assert.Equal(600 - 5 - 71, UixBetterModsQueueCardLayout.TextWidth(600, checkbox: false));
        Assert.Equal(20, UixBetterModsQueueCardLayout.TextWidth(100, checkbox: true));
    }

    // ---------- notifications ----------

    [Theory]
    [InlineData(0.5)]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(2)]
    public void Toast_TextAndCloseScale_AndDoNotMeet(double scale)
    {
        double width = Math.Ceiling(UixBetterModsToastLayout.Width * scale);
        double text = UixBetterModsToastLayout.TextWidth(width, scale, closable: true);
        UixRect close = UixBetterModsToastLayout.CloseBox(width, scale);
        Assert.Equal(width - 25 * scale, UixBetterModsToastLayout.TextWidth(width, scale, closable: false), 6);
        Assert.Equal(width - 44 * scale, text, 6);
        Assert.Equal(14 * scale, close.Width, 3);
        Assert.Equal(close.Width, close.Height);
        Assert.Equal(7 * scale, close.Y, 3);
        Assert.Equal(width - 21 * scale, close.X, 3);
        Assert.True(UixBetterModsToastLayout.TextLeft * scale + text <= close.X);
    }

    [Fact]
    public void Toast_TextWidth_NeverUnderTheLeastWidth()
        => Assert.Equal(120, UixBetterModsToastLayout.TextWidth(50, 2, closable: true));

    // ---------- tall slider ----------

    [Theory]
    [InlineData(0.5)]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(2)]
    public void TallSlider_EndsAndMiddle(double scale)
    {
        double w = 235 * scale, h = 26 * scale;
        double range = (235 - 8 - 7.5) * scale;
        UixTallSliderGeometry low = UixTallSliderLayout.Compute(w, h, 10, 10, 100, scale);
        UixTallSliderGeometry mid = UixTallSliderLayout.Compute(w, h, 55, 10, 100, scale);
        UixTallSliderGeometry high = UixTallSliderLayout.Compute(w, h, 100, 10, 100, scale);

        Assert.Equal(new[] { 0, range / 2, range }, new[] { low, mid, high }.Select(g => Math.Round((double)g.Fill.Width, 3)),
            (a, b) => Math.Abs(a - b) < 0.01);
        foreach (UixTallSliderGeometry g in new[] { low, mid, high })
        {
            Assert.Equal(4 * scale, g.Track.X, 3);
            Assert.Equal(w - 8 * scale, g.Track.Width, 3);
            Assert.Equal(18 * scale, g.Track.Height, 3);
            Assert.Equal((g.Track.X, g.Track.Y, g.Track.Height), (g.Fill.X, g.Fill.Y, g.Fill.Height));
            Assert.Equal(22 * scale, g.Thumb.Width, 3);
            Assert.Equal(g.Fill.X + g.Fill.Width, g.Thumb.X + g.Thumb.Width / 2, 2);
            Assert.Equal(h / 2, g.Thumb.Y + g.Thumb.Height / 2, 2);
            Assert.True(g.Fill.Width <= g.Track.Width);
        }
    }

    [Theory]
    [InlineData(5, 10, 100, 0)] // below the least value
    [InlineData(500, 10, 100, 1)] // above the greatest
    [InlineData(7, 7, 7, 0)] // an empty range
    [InlineData(7, 9, 3, 0)]
    public void TallSlider_OutOfRange(double value, double min, double max, double share)
        => Assert.Equal(share * (235 - 15.5), UixTallSliderLayout.HandlePosition(235, value, min, max, 1), 6);

    [Fact]
    public void TallSlider_TinyBounds_NeverNegative()
    {
        UixTallSliderGeometry g = UixTallSliderLayout.Compute(4, 4, 50, 0, 100, 1);
        Assert.Equal((0f, 0f, 0f), (g.Track.Width, g.Track.Height, g.Fill.Width));
    }

    /// <summary>The value is on the bar only once the handle is past its box; left of that it stands where vanilla puts it.</summary>
    [Fact]
    public void TallSlider_ValuePlace()
    {
        Assert.False(UixTallSliderLayout.ValueOnBar(59.9, 50));
        Assert.True(UixTallSliderLayout.ValueOnBar(60, 50));
        Assert.Equal(-2, UixTallSliderLayout.ValueShift(onBar: true));
        Assert.Equal(-4, UixTallSliderLayout.ValueShift(onBar: false));
    }

    // ---------- config editor rows ----------

    [Fact]
    public void InvalidFields_TheFieldBeforeEachError()
    {
        Assert.Equal(new[] { 1 }, Invalid(Other, Field, Other, Other, Error));
        Assert.Equal(new[] { 1, 4 }, Invalid(Other, Field, Error, Other, Field, Other, Error));
        Assert.Equal(new[] { 1 }, Invalid(Field, Field, Error)); // the nearer one
        Assert.Equal(new[] { 0 }, Invalid(Field, Error, Error)); // one row, two lines
        Assert.Empty(Invalid(Field, Other, Control, Other, Error)); // the error belongs to a switch
        Assert.Empty(Invalid(Error, Field));
        Assert.Empty(Invalid());
        Assert.Throws<ArgumentNullException>(() => UixBetterModsEditorRows.InvalidFields(null!));
    }

    private static IReadOnlyList<int> Invalid(params UixBetterModsRowElement[] elements) => UixBetterModsEditorRows.InvalidFields(elements);

    // ---------- buttons without a key ----------

    private static UixBetterModsButtonPlace Left(string key, double y) => new(key, false, y, 0);

    private static UixBetterModsButtonPlace Right(string key, double y, double offset = 0) => new(key, true, y, offset);

    [Fact]
    public void IsLicense_AcceptRight_DeclineLeft_InTheLastRow()
    {
        Assert.True(UixBetterModsButtons.IsLicense(new[] { Left("d", 500), Right("accept", 500) }, "accept"));
        Assert.True(UixBetterModsButtons.IsLicense(
            new[] { Left("t1", 100), Left("t2", 100), Left("prev", 400), Right("next", 400), Left("d", 500.2), Right("close", 500, -80), Right("accept", 500) }, "accept"));

        Assert.False(UixBetterModsButtons.IsLicense(Array.Empty<UixBetterModsButtonPlace>(), "accept"));
        Assert.False(UixBetterModsButtons.IsLicense(new[] { Left("d", 500), Right("other", 500) }, "accept")); // no Accept
        Assert.False(UixBetterModsButtons.IsLicense(new[] { Right("d", 500, -90), Left("accept", 500) }, "accept")); // sides swapped
        Assert.False(UixBetterModsButtons.IsLicense(new[] { Left("d", 400), Right("accept", 500) }, "accept")); // Decline elsewhere
        Assert.False(UixBetterModsButtons.IsLicense(new[] { Left("d", 500), Right("accept", 500), Left("new", 540) }, "accept")); // a row below
        Assert.Throws<ArgumentNullException>(() => UixBetterModsButtons.IsLicense(null!, "accept"));
    }

    /// <summary>
    /// BetterMods after 1.2.18 gives the other buttons keys too. Which button is which is still told by where it is, so neither those names
    /// nor the older "element-7" ones matter.
    /// </summary>
    [Fact]
    public void IsLicense_WithBetterModsNewerKeys()
    {
        const string accept = "bettermods-license-accept", decline = "bettermods-license-decline", close = "bettermods-license-close",
            prev = "bettermods-license-prev", next = "bettermods-license-next", license = "bettermods-license-showlicense",
            agreement = "bettermods-license-showagreement";
        UixBetterModsButtonPlace[] all =
        {
            Left(license, 100), Left(agreement, 100), Left(prev, 420), Right(next, 420), Left(decline, 500), Left(close, 500), Right(accept, 500),
        };
        Assert.True(UixBetterModsButtons.IsLicense(all, accept));
        Assert.True(UixBetterModsButtons.IsLicense(all.Reverse().ToArray(), accept));
        Assert.True(UixBetterModsButtons.IsLicense(new[] { Left(decline, 500), Right(accept, 500) }, accept));
        Assert.True(UixBetterModsButtons.IsLicense(all.Select((b, i) => b.Key == accept ? b : b with { Key = "element-" + i }).ToArray(), accept));
        Assert.False(UixBetterModsButtons.IsLicense(all.Where(b => b.Key != accept).ToArray(), accept));
        Assert.False(UixBetterModsButtons.IsLicense(all.Where(b => b.Key != decline && b.Key != close).ToArray(), accept));
    }

    [Fact]
    public void OpenPage_TheRightmostOfTheRow()
    {
        Assert.Equal("open", UixBetterModsButtons.OpenPage(new[] { Left("cancel", 90), Right("trust", 90, -70), Right("open", 90) }));
        Assert.Equal("open", UixBetterModsButtons.OpenPage(new[] { Right("open", 90), Left("cancel", 90), Right("trust", 90, -70) }));

        Assert.Null(UixBetterModsButtons.OpenPage(new[] { Left("cancel", 90), Right("open", 90) }));
        Assert.Null(UixBetterModsButtons.OpenPage(new[] { Left("cancel", 90), Right("a", 90), Right("b", 90) }));
        Assert.Null(UixBetterModsButtons.OpenPage(new[] { Left("a", 90), Left("b", 90), Right("open", 90) }));
        Assert.Null(UixBetterModsButtons.OpenPage(new[] { Left("cancel", 120), Right("trust", 90, -70), Right("open", 90) }));
        Assert.Null(UixBetterModsButtons.OpenPage(new[] { Left("a", 90), Right("trust", 90, -70), Right("open", 90), Left("b", 90) }));
        Assert.Throws<ArgumentNullException>(() => UixBetterModsButtons.OpenPage(null!));
    }
}
