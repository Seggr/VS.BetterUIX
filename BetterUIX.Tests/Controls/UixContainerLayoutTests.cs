using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixPopupLayoutTopTests
{
    private static readonly UixRect Screen = new(0, 0, 800, 600);

    [Fact]
    public void Place_Top_FitsAbove_CentredAbove()
    {
        // 100 - 6 - 50 = 44; x = 100 + 60 - 100 = 60.
        var anchor = new UixRect(100, 100, 120, 30);
        Assert.Equal(new UixPopupPosition(60, 44, true), UixPopupLayout.Place(anchor, 200, 50, Screen, UixPopupPlacement.Top));
    }

    [Fact]
    public void Place_Top_PrefersAboveEvenWhenBelowFits()
    {
        var anchor = new UixRect(100, 300, 120, 30);
        Assert.True(UixPopupLayout.Place(anchor, 200, 50, Screen, UixPopupPlacement.Top).Above);
    }

    [Fact]
    public void Place_Top_FitsAboveExactly()
    {
        // 60 - 6 - 50 = 4 = container top + margin.
        var anchor = new UixRect(100, 60, 120, 30);
        Assert.Equal(new UixPopupPosition(60, 4, true), UixPopupLayout.Place(anchor, 200, 50, Screen, UixPopupPlacement.Top));
    }

    [Fact]
    public void Place_Top_NoRoomAbove_FlipsBelow()
    {
        var anchor = new UixRect(100, 20, 120, 30);
        Assert.Equal(new UixPopupPosition(60, 56, false), UixPopupLayout.Place(anchor, 200, 50, Screen, UixPopupPlacement.Top));
    }

    [Fact]
    public void Place_Top_FitsNeither_StaysAboveAndIsClamped()
    {
        var container = new UixRect(0, 0, 800, 100);
        var anchor = new UixRect(100, 30, 120, 30);
        // Above would start at -56: clamped to the margin (4); stays "above" because it fits below neither.
        Assert.Equal(new UixPopupPosition(60, 4, true), UixPopupLayout.Place(anchor, 200, 80, container, UixPopupPlacement.Top));
    }

    [Fact]
    public void Place_Top_ClampsHorizontally()
    {
        var left = new UixRect(0, 300, 20, 30);
        Assert.Equal(4f, UixPopupLayout.Place(left, 200, 50, Screen, UixPopupPlacement.Top).X);
        var right = new UixRect(780, 300, 20, 30);
        Assert.Equal(596f, UixPopupLayout.Place(right, 200, 50, Screen, UixPopupPlacement.Top).X);
    }

    [Theory]
    [InlineData(true, 60, 70)]
    [InlineData(false, 60, 20)]
    public void Origin_Top_CentreOfFacingEdge(bool above, float x, float y)
    {
        var popup = new UixRect(10, 20, 100, 50);
        Assert.Equal((x, y), UixPopupLayout.Origin(popup, UixPopupPlacement.Top, above));
    }
}

public class UixAlertLayoutTests
{
    [Fact]
    public void Constants()
    {
        Assert.Equal(12f, UixAlertLayout.PaddingY);
        Assert.Equal(16f, UixAlertLayout.PaddingX);
        Assert.Equal(12f, UixAlertLayout.ColumnGap);
        Assert.Equal(2f, UixAlertLayout.RowGap);
        Assert.Equal(8f, UixAlertLayout.ActionsGap);
        Assert.Equal(28f, UixAlertLayout.CloseSize);
        Assert.Equal(4f, UixAlertLayout.CloseOffsetTop);
        Assert.Equal(8f, UixAlertLayout.CloseOffsetRight);
    }

    [Fact]
    public void TextLeft_PaddingIconGap()
    {
        Assert.Equal(46f, UixAlertLayout.TextLeft);
    }

    [Theory]
    [InlineData(400f, false, 338f)]   // 400 - 46 - 16
    [InlineData(400f, true, 306f)]    // minus 12 + 28 - 8
    [InlineData(60f, false, 0f)]
    [InlineData(60f, true, 0f)]
    [InlineData(0f, false, 0f)]
    public void TextWidth(float width, bool dismissible, float expected)
    {
        Assert.Equal(expected, UixAlertLayout.TextWidth(width, dismissible));
    }

    [Theory]
    [InlineData(20f, 0f, 40f)]     // 12 + 20 + 8
    [InlineData(20f, 30f, 72f)]    // 12 + 20 + 2 + 30 + 8
    public void ActionsTop(float title, float body, float expected)
    {
        Assert.Equal(expected, UixAlertLayout.ActionsTop(title, body));
    }

    [Theory]
    [InlineData(20f, 0f, 0f, 44f)]
    [InlineData(10f, 0f, 0f, 42f)]     // icon (18) taller than the text
    [InlineData(0f, 0f, 0f, 42f)]
    [InlineData(20f, 30f, 0f, 76f)]    // 24 + 20 + 2 + 30
    [InlineData(20f, 30f, 28f, 112f)]  // + 8 + 28
    [InlineData(20f, 0f, 28f, 80f)]    // 24 + 20 + 8 + 28
    public void Height(float title, float body, float actions, float expected)
    {
        Assert.Equal(expected, UixAlertLayout.Height(title, body, actions));
    }

    [Fact]
    public void Height_ActionsRowEndsAtBottomPadding()
    {
        float top = UixAlertLayout.ActionsTop(20f, 30f);
        Assert.Equal(UixAlertLayout.Height(20f, 30f, 28f), top + 28f + UixAlertLayout.PaddingY);
    }
}

public class UixPanelLayoutTests
{
    [Theory]
    [InlineData(20f, 0f, 20f)]
    [InlineData(0f, 16f, 16f)]
    [InlineData(20f, 16f, 38f)]    // + 2 gap
    [InlineData(0f, 0f, 0f)]
    [InlineData(-5f, -5f, 0f)]
    [InlineData(-5f, 16f, 16f)]
    public void HeaderHeight(float title, float description, float expected)
    {
        Assert.Equal(expected, UixPanelLayout.HeaderHeight(title, description));
    }

    [Theory]
    [InlineData(16f, 20f, 16f, 79f)]   // 16 + 38 + 24 + 1
    [InlineData(16f, 20f, 0f, 61f)]
    [InlineData(16f, 0f, 0f, 16f)]     // no header, no divider
    [InlineData(-5f, 0f, 0f, 0f)]
    [InlineData(0f, 20f, 0f, 45f)]
    public void ContentTop(float padding, float title, float description, float expected)
    {
        Assert.Equal(expected, UixPanelLayout.ContentTop(padding, title, description));
    }

    [Fact]
    public void DividerY_BetweenHeaderAndBody()
    {
        Assert.Equal(66f, UixPanelLayout.DividerY(16f, 20f, 16f));
        // body = divider + 1px line + gap.
        Assert.Equal(UixPanelLayout.ContentTop(16f, 20f, 16f), UixPanelLayout.DividerY(16f, 20f, 16f) + 1f + UixPanelLayout.HeaderGap);
    }

    [Theory]
    [InlineData(16f, 20f, 16f, 100f, 195f)]
    [InlineData(16f, 0f, 0f, 100f, 132f)]
    [InlineData(16f, 0f, 0f, -50f, 32f)]
    [InlineData(-4f, 0f, 0f, 10f, 10f)]
    public void AutoHeight(float padding, float title, float description, float content, float expected)
    {
        Assert.Equal(expected, UixPanelLayout.AutoHeight(padding, title, description, content));
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(2f, UixPanelLayout.TitleGap);
        Assert.Equal(12f, UixPanelLayout.HeaderGap);
    }
}

public class UixModalLayoutTests
{
    [Theory]
    [InlineData(20f, 53f)]   // 24 + max(28, 18, 20) + 1
    [InlineData(0f, 53f)]
    [InlineData(40f, 65f)]
    public void TitleBarHeight(float titleLine, float expected)
    {
        Assert.Equal(expected, UixModalLayout.TitleBarHeight(titleLine));
    }

    [Theory]
    [InlineData(480f, 1920f, 480f)]
    [InlineData(480f, 400f, 368f)]   // 400 - 32
    [InlineData(480f, 512f, 480f)]
    [InlineData(480f, 20f, 0f)]
    [InlineData(-10f, 1920f, 0f)]
    public void Width(float requested, float screen, float expected)
    {
        Assert.Equal(expected, UixModalLayout.Width(requested, screen));
    }

    [Theory]
    [InlineData(300f, 400f, 300f)]
    [InlineData(500f, 400f, 368f)]   // 400 - 2 * 16
    [InlineData(100f, 20f, 0f)]      // screen smaller than the margins: never negative
    [InlineData(-5f, 400f, 0f)]
    public void ClampHeight(float requested, float screen, float expected)
    {
        Assert.Equal(expected, UixModalLayout.ClampHeight(requested, screen));
    }

    [Theory]
    [InlineData(32f, true, 52f)]
    [InlineData(32f, false, 0f)]
    public void FooterHeight(float button, bool hasActions, float expected)
    {
        Assert.Equal(expected, UixModalLayout.FooterHeight(button, hasActions));
    }

    [Theory]
    [InlineData(53f, 100f, 52f, 245f)]   // 53 + 40 + 100 + 52
    [InlineData(53f, 100f, 0f, 193f)]
    [InlineData(53f, -20f, 0f, 93f)]
    public void Height(float titleBar, float body, float footer, float expected)
    {
        Assert.Equal(expected, UixModalLayout.Height(titleBar, body, footer));
    }

    [Fact]
    public void FooterLefts_RightAlignedWithGaps()
    {
        // right edge 480 - 20 = 460: [272..352] gap [360..460].
        Assert.Equal(new[] { 272f, 360f }, UixModalLayout.FooterLefts(new[] { 80f, 100f }, 480f));
        Assert.Equal(new[] { 380f }, UixModalLayout.FooterLefts(new[] { 80f }, 480f));
        Assert.Equal(new[] { 270f, 360f }, UixModalLayout.FooterLefts(new[] { 80f, 100f }, 480f, gap: 10f));
    }

    [Fact]
    public void FooterLefts_EmptyAndNull()
    {
        Assert.Empty(UixModalLayout.FooterLefts(Array.Empty<float>(), 480f));
        Assert.Throws<ArgumentNullException>(() => UixModalLayout.FooterLefts(null!, 480f));
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(360f, UixModalLayout.SmallWidth);
        Assert.Equal(480f, UixModalLayout.DefaultWidth);
        Assert.Equal(640f, UixModalLayout.LargeWidth);
        Assert.Equal(20f, UixModalLayout.BodyPadding);
        Assert.Equal(8f, UixModalLayout.FooterGap);
        Assert.Equal(16f, UixModalLayout.ScreenMargin);
    }
}

public class UixBadgeLayoutTests
{
    [Fact]
    public void CountPosition_SevenPixelsUpAndOutOfTopRight()
    {
        // right edge 140 + 7 - 18 = 129; top 50 - 7 = 43.
        Assert.Equal((129d, 43d), UixBadge.CountPosition(100d, 50d, 40d, 18d));
        Assert.Equal((115d, -7d), UixBadge.CountPosition(0d, 0d, 140d, 32d));
    }
}
