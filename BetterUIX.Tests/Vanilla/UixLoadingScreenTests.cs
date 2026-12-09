using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// World loading screens pure logic (<see cref="UixLoadingScreenLayout"/>, <see cref="UixDisconnectedLayout"/>,
/// <see cref="UixLoadingLog"/>). Expected layout values come from the playground port (js/mainmenu-loading-consts.js
/// <c>loadingScreenLayout</c>), rounded to 2 decimals.
/// </summary>
public class UixLoadingScreenLayoutTests
{
    private const float Tol = 0.01f;

    private static void Near(float x, float y, float w, float h, UixRect r, string what)
    {
        Assert.True(Math.Abs(r.X - x) <= Tol && Math.Abs(r.Y - y) <= Tol && Math.Abs(r.Width - w) <= Tol && Math.Abs(r.Height - h) <= Tol,
            $"{what}: expected ({x}, {y}, {w}, {h}), got ({r.X}, {r.Y}, {r.Width}, {r.Height}).");
    }

    private static void Empty(UixRect r, string what) => Assert.True(r.Width == 0f, $"{what}: expected empty, got {r}.");

    private static UixLoadingScreenRects Log(float w, float h, float s)
        => UixLoadingScreenLayout.Compute(w, h, s, UixLoadingScreenKind.Log);

    [Fact]
    public void Log_1280x720_Scale1()
    {
        UixLoadingScreenRects r = Log(1280, 720, 1);
        Near(0, 688, 1280, 32, r.Bar, "bar");
        Near(180, 126.5f, 920, 28, r.Status, "status");
        Near(180, 158.5f, 920, 317, r.Panel, "panel");
        Near(196, 170.5f, 892, 293, r.Content, "content");
        Near(1088, 170.5f, 12, 293, r.Scrollbar, "scrollbar");
        Near(520, 495.5f, 240, 44, r.Button, "button");
        Near(550, 543.5f, 180, 26, r.Link, "link");
    }

    [Fact]
    public void Log_1920x1080_Scale1()
    {
        UixLoadingScreenRects r = Log(1920, 1080, 1);
        Near(0, 1048, 1920, 32, r.Bar, "bar");
        Near(500, 306.5f, 920, 28, r.Status, "status");
        Near(500, 338.5f, 920, 317, r.Panel, "panel");
        Near(516, 350.5f, 892, 293, r.Content, "content");
        Near(1408, 350.5f, 12, 293, r.Scrollbar, "scrollbar");
        Near(840, 675.5f, 240, 44, r.Button, "button");
        Near(870, 723.5f, 180, 26, r.Link, "link");
    }

    [Fact]
    public void Log_1920x1080_Scale2()
    {
        UixLoadingScreenRects r = Log(1920, 1080, 2);
        Near(0, 1016, 1920, 64, r.Bar, "bar");
        Near(48, 73, 1824, 56, r.Status, "status");
        Near(48, 137, 1824, 634, r.Panel, "panel");
        Near(80, 161, 1768, 586, r.Content, "content");
        Near(1848, 161, 24, 586, r.Scrollbar, "scrollbar");
        Near(720, 811, 480, 88, r.Button, "button");
        Near(780, 907, 360, 52, r.Link, "link");
    }

    [Fact]
    public void Exit_LogWithoutButton_1280x720()
    {
        UixLoadingScreenRects r = UixLoadingScreenLayout.Compute(1280, 720, 1, UixLoadingScreenKind.Log, true, false, true);
        Near(180, 150.5f, 920, 28, r.Status, "status");
        Near(180, 182.5f, 920, 317, r.Panel, "panel");
        Near(196, 194.5f, 892, 293, r.Content, "content");
        Empty(r.Button, "button");
        Near(550, 519.5f, 180, 26, r.Link, "link");
    }

    [Fact]
    public void Message_1280x720_DefaultParts()
    {
        UixLoadingScreenRects r = UixLoadingScreenLayout.Compute(1280, 720, 1, UixLoadingScreenKind.Message);
        Empty(r.Status, "status");
        Near(180, 206, 920, 220, r.Panel, "panel");
        Near(196, 218, 892, 196, r.Content, "content");
        Near(520, 446, 240, 44, r.Button, "button");
        Empty(r.Link, "link");
    }

    [Fact]
    public void Disconnected_1280x720_NoStatusNoLink()
    {
        UixLoadingScreenRects r = UixLoadingScreenLayout.Compute(1280, 720, 1, UixLoadingScreenKind.Disconnected, false, true, false);
        Near(285, 241, 710, 150, r.Panel, "panel");
        Near(301, 253, 682, 126, r.Content, "content");
        Near(520, 411, 240, 44, r.Button, "button");
        Empty(r.Status, "status");
        Empty(r.Link, "link");
    }

    [Fact]
    public void Disconnected_1280x720_PanelHeight330()
    {
        UixLoadingScreenRects r = UixLoadingScreenLayout.Compute(1280, 720, 1, UixLoadingScreenKind.Disconnected, false, true, false, 330f);
        Near(285, 151, 710, 330, r.Panel, "panel");
        Near(301, 163, 682, 306, r.Content, "content");
        Near(520, 501, 240, 44, r.Button, "button");
    }

    [Fact]
    public void Tiny_400x300_StackFromTop()
    {
        UixLoadingScreenRects r = Log(400, 300, 1);
        Near(0, 268, 400, 32, r.Bar, "bar");
        Near(24, 24, 352, 28, r.Status, "status");
        Near(24, 56, 352, 120, r.Panel, "panel");
        Near(40, 68, 324, 96, r.Content, "content");
        Near(364, 68, 12, 96, r.Scrollbar, "scrollbar");
        Near(80, 196, 240, 44, r.Button, "button");
        Near(110, 244, 180, 26, r.Link, "link");
    }

    [Fact]
    public void Rects_HaveNoLogo()
        => Assert.Null(typeof(UixLoadingScreenRects).GetProperty("Logo"));

    [Theory]
    [InlineData(float.NaN, 720f)]
    [InlineData(1280f, float.NaN)]
    [InlineData(-1280f, -720f)]
    [InlineData(float.PositiveInfinity, float.NegativeInfinity)]
    public void Guard_BadWindow_FiniteNonNegativeRects(float w, float h)
    {
        UixLoadingScreenRects r = UixLoadingScreenLayout.Compute(w, h, 1, UixLoadingScreenKind.Log);
        foreach (UixRect rect in new[] { r.Bar, r.Status, r.Panel, r.Content, r.Scrollbar, r.Button, r.Link })
        {
            Assert.True(float.IsFinite(rect.X) && float.IsFinite(rect.Y) && float.IsFinite(rect.Width) && float.IsFinite(rect.Height), rect.ToString());
            Assert.True(rect.Width >= 0f && rect.Height >= 0f, rect.ToString());
        }
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    public void Guard_BadScale_CountsAsOne(float scale)
        => Assert.Equal(Log(1280, 720, 1), Log(1280, 720, scale));

    [Theory]
    [InlineData(UixLoadingScreenKind.Log, UixLoadingScreenLayout.LogPanelHeight)]
    [InlineData(UixLoadingScreenKind.Message, UixLoadingScreenLayout.MessagePanelHeight)]
    [InlineData(UixLoadingScreenKind.Disconnected, UixDisconnectedLayout.PanelHeight)]
    public void PanelHeightZeroOrBad_UsesKindDefault(UixLoadingScreenKind kind, float expected)
    {
        UixLoadingScreenRects explicitDefault = UixLoadingScreenLayout.Compute(1920, 1080, 1, kind, false, true, false, expected);
        Assert.Equal(explicitDefault, UixLoadingScreenLayout.Compute(1920, 1080, 1, kind, false, true, false, 0f));
        Assert.Equal(explicitDefault, UixLoadingScreenLayout.Compute(1920, 1080, 1, kind, false, true, false, float.NaN));
        Assert.Equal(explicitDefault, UixLoadingScreenLayout.Compute(1920, 1080, 1, kind, false, true, false, -5f));
        Assert.Equal(expected, explicitDefault.Panel.Height);
    }

    [Fact]
    public void PanelHeightGiven_Used()
    {
        UixLoadingScreenRects r = UixLoadingScreenLayout.Compute(1920, 1080, 1, UixLoadingScreenKind.Disconnected, false, true, false,
            UixDisconnectedLayout.FitPanelHeight(100f));
        Assert.Equal(166f, r.Panel.Height);
        Assert.Equal(UixDisconnectedLayout.Width, r.Panel.Width);
    }

    [Fact]
    public void ButtonHeight_IsOrnateMdHeight()
    {
        Assert.Equal(44f, UixLoadingScreenLayout.ButtonHeight);
        Assert.Equal(BetterUIX.Controls.Controls.UixOrnateButtonStyles.MdHeight, UixLoadingScreenLayout.ButtonHeight);
    }

    [Theory]
    [InlineData(UixLoadingScreenKind.Log, true, true)]
    [InlineData(UixLoadingScreenKind.Message, false, false)]
    [InlineData(UixLoadingScreenKind.Disconnected, false, false)]
    public void DefaultPartsOverload_EqualsExplicit(UixLoadingScreenKind kind, bool status, bool link)
    {
        foreach ((float w, float h, float s) in new[] { (1280f, 720f, 1f), (1920f, 1080f, 2f), (400f, 300f, 1f) })
        {
            Assert.Equal(UixLoadingScreenLayout.Compute(w, h, s, kind, status, true, link),
                UixLoadingScreenLayout.Compute(w, h, s, kind));
        }
    }
}

public class UixDisconnectedLayoutTests
{
    [Theory]
    [InlineData(0f, 150f)]
    [InlineData(100f, 166f)]
    [InlineData(1000f, 330f)]
    [InlineData(float.NaN, 150f)]
    [InlineData(-50f, 150f)]
    [InlineData(float.PositiveInfinity, 150f)]
    public void FitPanelHeight(float reason, float expected) => Assert.Equal(expected, UixDisconnectedLayout.FitPanelHeight(reason));

    [Fact]
    public void FitPanelHeight_Formula()
        => Assert.Equal(2f * UixLoadingScreenLayout.PanelPaddingY + UixDisconnectedLayout.TitleHeight + UixDisconnectedLayout.TitleGap + 200f,
            UixDisconnectedLayout.FitPanelHeight(200f));

    private static readonly UixRect Content = new(10f, 20f, 300f, 200f);

    [Fact]
    public void TitleRect_Scale1And2()
    {
        Assert.Equal(new UixRect(10f, 20f, 300f, 34f), UixDisconnectedLayout.TitleRect(Content, 1f));
        Assert.Equal(new UixRect(10f, 20f, 300f, 68f), UixDisconnectedLayout.TitleRect(Content, 2f));
        Assert.Equal(new UixRect(10f, 20f, 300f, 30f), UixDisconnectedLayout.TitleRect(Content with { Height = 30f }, 1f));
        Assert.Equal(UixDisconnectedLayout.TitleRect(Content, 1f), UixDisconnectedLayout.TitleRect(Content, 0f));
    }

    [Fact]
    public void ReasonRect_Scale1And2()
    {
        Assert.Equal(new UixRect(10f, 62f, 300f, 158f), UixDisconnectedLayout.ReasonRect(Content, 1f));
        Assert.Equal(new UixRect(10f, 104f, 300f, 116f), UixDisconnectedLayout.ReasonRect(Content, 2f));
        Assert.Equal(0f, UixDisconnectedLayout.ReasonRect(Content with { Height = 30f }, 1f).Height);
        Assert.Equal(UixDisconnectedLayout.ReasonRect(Content, 1f), UixDisconnectedLayout.ReasonRect(Content, float.NaN));
    }
}

public class UixLoadingLogTests
{
    [Fact]
    public void Split_StoryEvent_TimeTypeText_Normal()
    {
        UixLoadingLogLine l = UixLoadingLog.Split("5.12.2026 22:31:44 [StoryEvent] It begins...");
        Assert.Equal("5.12.2026 22:31:44", l.Time);
        Assert.Equal("StoryEvent", l.Type);
        Assert.Equal("It begins...", l.Text);
        Assert.Equal(UixLoadingLogTone.Normal, l.Tone);
        Assert.True(l.HasMeta);
        Assert.Equal("5.12.2026 22:31:44 [StoryEvent]", l.Meta);
    }

    [Theory]
    [InlineData("Error", UixLoadingLogTone.Error)]
    [InlineData("Fatal", UixLoadingLogTone.Error)]
    [InlineData("Event", UixLoadingLogTone.Normal)]
    [InlineData("Notification", UixLoadingLogTone.Normal)]
    public void Split_Tone(string type, UixLoadingLogTone tone)
    {
        UixLoadingLogLine l = UixLoadingLog.Split($"5.12.2026 22:31:44 [{type}] x");
        Assert.Equal(type, l.Type);
        Assert.Equal(tone, l.Tone);
    }

    [Fact]
    public void Split_DotTimeSeparator_Matches()
    {
        UixLoadingLogLine l = UixLoadingLog.Split("5.12.2026 22.31.44 [Error] x");
        Assert.Equal("5.12.2026 22.31.44", l.Time);
        Assert.Equal("Error", l.Type);
        Assert.Equal("x", l.Text);
        Assert.Equal(UixLoadingLogTone.Error, l.Tone);
    }

    [Theory]
    [InlineData("...")]
    [InlineData("Couldn't write to log file C:\\logs\\client-main.log")]
    [InlineData("")]
    [InlineData(null)]
    public void Split_NoMeta_PlainText(string? line)
    {
        UixLoadingLogLine l = UixLoadingLog.Split(line);
        Assert.Equal("", l.Time);
        Assert.Equal("", l.Type);
        Assert.Equal(line ?? "", l.Text);
        Assert.Equal(UixLoadingLogTone.Normal, l.Tone);
        Assert.False(l.HasMeta);
        Assert.Equal("", l.Meta);
    }

    [Fact]
    public void Split_MultiLine_KeepsNewlines()
    {
        UixLoadingLogLine l = UixLoadingLog.Split("5.12.2026 22:31:44 [Error] first\nsecond\n  at trace");
        Assert.Equal("first\nsecond\n  at trace", l.Text);
        Assert.Equal(UixLoadingLogTone.Error, l.Tone);
    }

    [Theory]
    [InlineData(0, "...")]
    [InlineData(1, "...")]
    [InlineData(2, "... ...")]
    [InlineData(3, "... ... ...")]
    [InlineData(7, "... ... ...")]
    [InlineData(-1, "...")]
    public void Dots(int count, string expected) => Assert.Equal(expected, UixLoadingLog.Dots(count));

    [Fact]
    public void Dots_CustomString()
    {
        Assert.Equal(".. ..", UixLoadingLog.Dots(2, ".."));
        Assert.Equal("x x x", UixLoadingLog.Dots(5, "x"));
    }

    [Theory]
    [InlineData("Unable to connect to server.\n\nboom", "Unable to connect to server.\n\n{0}", true)]
    [InlineData("Connecting to multiplayer server...", "Unable to connect to server.\n\n{0}", false)]
    [InlineData("Data received, launching client instance...", "Unable to connect to server.\n\n{0}", false)]
    [InlineData("Exactly this", "Exactly this", true)]
    [InlineData("Exactly this and more", "Exactly this", false)]
    [InlineData("boom failed", "{0} failed", false)]
    [InlineData(null, "Unable {0}", false)]
    [InlineData("", "Unable {0}", false)]
    [InlineData("Unable x", null, false)]
    [InlineData("Unable x", "", false)]
    public void StartsWithTemplate(string? text, string? template, bool expected)
        => Assert.Equal(expected, UixLoadingLog.StartsWithTemplate(text, template));

    [Theory]
    [InlineData("server-unableconnect", true)]
    [InlineData("singleplayer-disconnected", true)]
    [InlineData("server-disconnected", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsErrorTitle(string? key, bool expected) => Assert.Equal(expected, UixLoadingLog.IsErrorTitle(key));
}
