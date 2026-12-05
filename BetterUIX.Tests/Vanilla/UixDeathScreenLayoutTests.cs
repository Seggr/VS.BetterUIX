using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixDeathScreenLayoutTests
{
    private const float Eps = 1e-3f;

    private static readonly UixDeathScreenAction[] RespawnQuit = { UixDeathScreenAction.Respawn, UixDeathScreenAction.RageQuit };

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

    [Fact]
    public void Constants()
    {
        Assert.Equal(360f, UixDeathScreenLayout.CardWidth);
        Assert.Equal(240f, UixDeathScreenLayout.MinCardWidth);
        Assert.Equal(20f, UixDeathScreenLayout.Padding);
        Assert.Equal(6f, UixDeathScreenLayout.TitleGap);
        Assert.Equal(16f, UixDeathScreenLayout.ButtonsGap);
        Assert.Equal(8f, UixDeathScreenLayout.ButtonGap);
        Assert.Equal(40f, UixDeathScreenLayout.PreferredOffsetY);
        Assert.Equal(10f, UixDeathScreenLayout.ScreenMargin);
    }

    // ---------- Title / lang keys ----------

    [Theory]
    [InlineData(3, UixDeathTitleKind.LivesLeft)]
    [InlineData(1, UixDeathTitleKind.LivesLeft)]
    [InlineData(int.MaxValue, UixDeathTitleKind.LivesLeft)]
    [InlineData(0, UixDeathTitleKind.Forever)]
    [InlineData(-1, UixDeathTitleKind.Default)]
    [InlineData(-5, UixDeathTitleKind.Default)]
    [InlineData(int.MinValue, UixDeathTitleKind.Default)]
    public void TitleKind(int lives, UixDeathTitleKind expected)
    {
        Assert.Equal(expected, UixDeathScreenLayout.TitleKind(lives));
    }

    [Fact]
    public void TitleLangKey_VanillaEnglishKeys()
    {
        Assert.Equal("Congratulations, you died!", UixDeathScreenLayout.TitleLangKey(UixDeathTitleKind.Default));
        Assert.Equal("Congratulations, you died! {0} lives left.", UixDeathScreenLayout.TitleLangKey(UixDeathTitleKind.LivesLeft));
        Assert.Equal("Congratulations, you died! Forever!", UixDeathScreenLayout.TitleLangKey(UixDeathTitleKind.Forever));
        Assert.Equal("Congratulations, you died!", UixDeathScreenLayout.TitleLangKey((UixDeathTitleKind)42));
    }

    [Fact]
    public void RespawnLangKey()
    {
        Assert.Equal("Respawn", UixDeathScreenLayout.RespawnLangKey(false));
        Assert.Equal("Respawning...", UixDeathScreenLayout.RespawnLangKey(true));
    }

    // ---------- Actions (lives x single / multi player) ----------

    public static TheoryData<int, bool, UixDeathScreenAction[]> ActionCases() => new()
    {
        { -1, true, new[] { UixDeathScreenAction.Respawn, UixDeathScreenAction.RageQuit } },
        { -1, false, new[] { UixDeathScreenAction.Respawn, UixDeathScreenAction.RageQuit } },
        { int.MinValue, true, new[] { UixDeathScreenAction.Respawn, UixDeathScreenAction.RageQuit } },
        { 3, true, new[] { UixDeathScreenAction.Respawn, UixDeathScreenAction.RageQuit } },
        { 3, false, new[] { UixDeathScreenAction.Respawn, UixDeathScreenAction.RageQuit } },
        { 1, true, new[] { UixDeathScreenAction.Respawn, UixDeathScreenAction.RageQuit } },
        { int.MaxValue, false, new[] { UixDeathScreenAction.Respawn, UixDeathScreenAction.RageQuit } },
        { 0, true, new[] { UixDeathScreenAction.DeleteWorld, UixDeathScreenAction.RageQuit } },
        { 0, false, new[] { UixDeathScreenAction.RageQuit } },
    };

    [Theory]
    [MemberData(nameof(ActionCases))]
    public void Actions(int lives, bool singleplayer, UixDeathScreenAction[] expected)
    {
        Assert.Equal(expected, UixDeathScreenLayout.Actions(lives, singleplayer));
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(0, false)]
    [InlineData(3, true)]
    [InlineData(3, false)]
    public void Actions_AlwaysEndWithRageQuit_NoDuplicates_FreshList(int lives, bool singleplayer)
    {
        IReadOnlyList<UixDeathScreenAction> a = UixDeathScreenLayout.Actions(lives, singleplayer);
        Assert.Equal(UixDeathScreenAction.RageQuit, a[^1]);
        Assert.Equal(a.Count, a.Distinct().Count());
        Assert.NotSame(a, UixDeathScreenLayout.Actions(lives, singleplayer));
        // Respawn and Delete World never together.
        Assert.False(a.Contains(UixDeathScreenAction.Respawn) && a.Contains(UixDeathScreenAction.DeleteWorld));
    }

    // ---------- ShowsRevivalTime ----------

    [Theory]
    [InlineData(true, true, true, false)]
    [InlineData(true, true, false, false)]
    [InlineData(true, false, true, false)]
    [InlineData(true, false, false, false)]
    [InlineData(false, false, false, true)]
    [InlineData(false, false, true, true)]
    [InlineData(false, true, true, true)]
    [InlineData(false, true, false, false)]
    public void ShowsRevivalTime(bool respawning, bool singleplayer, bool openedToLan, bool expected)
    {
        Assert.Equal(expected, UixDeathScreenLayout.ShowsRevivalTime(respawning, singleplayer, openedToLan));
    }

    // ---------- Width / ContentWidth / OffsetY ----------

    [Theory]
    [InlineData(1000f, 360f)]
    [InlineData(380f, 360f)]
    [InlineData(379f, 359f)]
    [InlineData(300f, 280f)]
    [InlineData(260f, 240f)]
    [InlineData(250f, 240f)]
    [InlineData(100f, 240f)]
    [InlineData(0f, 240f)]
    [InlineData(-500f, 240f)]
    [InlineData(float.NaN, 360f)]
    [InlineData(float.PositiveInfinity, 360f)]
    [InlineData(float.NegativeInfinity, 360f)]
    public void Width(float available, float expected)
    {
        Near(expected, UixDeathScreenLayout.Width(available));
    }

    [Theory]
    [InlineData(360f, 320f)]
    [InlineData(240f, 200f)]
    [InlineData(40f, 0f)]
    [InlineData(10f, 0f)]
    [InlineData(-10f, 0f)]
    public void ContentWidth(float card, float expected)
    {
        Near(expected, UixDeathScreenLayout.ContentWidth(card));
    }

    [Theory]
    [InlineData(540f, 186f, 40f)]
    [InlineData(1080f, 186f, 40f)]
    [InlineData(300f, 186f, 40f)] // (300 - 186) / 2 - 10 = 47 -> 40
    [InlineData(286f, 186f, 40f)] // exactly 40
    [InlineData(250f, 186f, 22f)]
    [InlineData(206f, 186f, 0f)] // exactly 0
    [InlineData(150f, 186f, 0f)]
    [InlineData(0f, 186f, 0f)]
    [InlineData(-100f, 186f, 0f)]
    [InlineData(float.NaN, 186f, 40f)]
    [InlineData(float.PositiveInfinity, 186f, 40f)]
    [InlineData(float.NegativeInfinity, 186f, 40f)]
    [InlineData(540f, float.NaN, 40f)]
    [InlineData(540f, float.PositiveInfinity, 40f)]
    public void OffsetY(float available, float card, float expected)
    {
        Near(expected, UixDeathScreenLayout.OffsetY(available, card));
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_RespawnRageQuit_ExactGeometry()
    {
        UixDeathScreenGeometry g = UixDeathScreenLayout.Compute(RespawnQuit, 24f, 20f, 36f, 1920f, 1080f, 1f);

        Near(360f, g.Width);
        Near(186f, g.Height);
        Near(40f, g.OffsetY);
        NearRect(new UixRect(20, 20, 320, 24), g.Title);
        NearRect(new UixRect(20, 50, 320, 20), g.Countdown);
        Assert.Equal(2, g.Buttons.Count);
        Assert.Equal(UixDeathScreenAction.Respawn, g.Buttons[0].Action);
        Assert.Equal(UixDeathScreenAction.RageQuit, g.Buttons[1].Action);
        NearRect(new UixRect(20, 86, 320, 36), g.Buttons[0].Rect);
        NearRect(new UixRect(20, 130, 320, 36), g.Buttons[1].Rect);
    }

    [Theory]
    [InlineData(1920f, 1080f, 1f, 360f, 40f)]
    [InlineData(1920f, 1080f, 1.5f, 360f, 40f)]
    [InlineData(1920f, 1080f, 2f, 360f, 40f)]
    [InlineData(1024f, 600f, 2f, 360f, 40f)]
    [InlineData(800f, 500f, 2f, 360f, 22f)]
    [InlineData(500f, 1080f, 2f, 240f, 40f)]
    [InlineData(600f, 1080f, 2f, 280f, 40f)]
    [InlineData(1280f, 720f, 1.5f, 360f, 40f)]
    [InlineData(640f, 360f, 1.5f, 360f, 17f)] // 426.7 x 240 available: (240 - 186) / 2 - 10 = 17
    public void Compute_GuiScales(float frameW, float frameH, float scale, float expectedWidth, float expectedOffset)
    {
        UixDeathScreenGeometry g = UixDeathScreenLayout.Compute(RespawnQuit, 24f, 20f, 36f, frameW, frameH, scale);
        float availW = frameW / scale;
        float availH = frameH / scale;
        float expectedW = Math.Clamp(availW - 20f, 240f, 360f);
        float expectedOff = Math.Clamp((availH - 186f) / 2f - 10f, 0f, 40f);
        Near(expectedW, g.Width);
        Near(expectedOff, g.OffsetY);
        Near(expectedWidth, g.Width);
        Near(expectedOffset, g.OffsetY);
        Near(186f, g.Height);
        Near(g.Width - 40f, g.Title.Width);
        foreach (UixDeathScreenButton b in g.Buttons)
        {
            Near(g.Width - 40f, b.Rect.Width);
        }
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void Compute_InvalidScale_TreatedAsOne(float scale)
    {
        UixDeathScreenGeometry expected = UixDeathScreenLayout.Compute(RespawnQuit, 24f, 20f, 36f, 800f, 300f, 1f);
        UixDeathScreenGeometry g = UixDeathScreenLayout.Compute(RespawnQuit, 24f, 20f, 36f, 800f, 300f, scale);
        Near(expected.Width, g.Width);
        Near(expected.Height, g.Height);
        Near(expected.OffsetY, g.OffsetY);
        Near(40f, g.OffsetY); // (300 - 186) / 2 - 10 = 47 -> 40
    }

    [Theory]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidHeights_Zero(float h)
    {
        UixDeathScreenGeometry g = UixDeathScreenLayout.Compute(RespawnQuit, h, h, h, 1920f, 1080f, 1f);
        Near(0f, g.Title.Height);
        Near(0f, g.Countdown.Height);
        Near(26f, g.Countdown.Y);
        Near(42f, g.Buttons[0].Rect.Y);
        Near(0f, g.Buttons[0].Rect.Height);
        Near(50f, g.Buttons[1].Rect.Y);
        Near(70f, g.Height);
        Assert.True(float.IsFinite(g.OffsetY));
    }

    [Fact]
    public void Compute_EmptyActions_HeightIsCountdownBottomPlusPadding()
    {
        UixDeathScreenGeometry g = UixDeathScreenLayout.Compute(Array.Empty<UixDeathScreenAction>(), 24f, 20f, 36f, 1920f, 1080f, 1f);
        Assert.Empty(g.Buttons);
        Near(g.Countdown.Bottom + 20f, g.Height);
        Near(90f, g.Height);
    }

    [Fact]
    public void Compute_SingleButton()
    {
        UixDeathScreenGeometry g = UixDeathScreenLayout.Compute(new[] { UixDeathScreenAction.RageQuit }, 24f, 20f, 36f, 1920f, 1080f, 1f);
        UixDeathScreenButton b = Assert.Single(g.Buttons);
        NearRect(new UixRect(20, 86, 320, 36), b.Rect);
        Near(142f, g.Height);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(0, false)]
    [InlineData(3, false)]
    public void Compute_ButtonsFollowActionsOrder_StackedWithoutOverlap(int lives, bool singleplayer)
    {
        IReadOnlyList<UixDeathScreenAction> actions = UixDeathScreenLayout.Actions(lives, singleplayer);
        UixDeathScreenGeometry g = UixDeathScreenLayout.Compute(actions, 48f, 20f, 36f, 1920f, 1080f, 2f);

        Assert.Equal(actions, g.Buttons.Select(b => b.Action));
        var card = new UixRect(0, 0, g.Width, g.Height);
        Assert.True(card.Inflate(-20f).Contains(g.Title));
        Assert.True(card.Inflate(-20f).Contains(g.Countdown));
        Assert.True(g.Countdown.Y >= g.Title.Bottom);
        for (int i = 0; i < g.Buttons.Count; i++)
        {
            Assert.True(card.Inflate(-20f).Contains(g.Buttons[i].Rect));
            Assert.True(g.Buttons[i].Rect.Y >= g.Countdown.Bottom);
            if (i > 0)
            {
                Near(8f, g.Buttons[i].Rect.Y - g.Buttons[i - 1].Rect.Bottom);
            }
        }
        Near(20f, g.Height - g.Buttons[^1].Rect.Bottom);
    }

    [Fact]
    public void Compute_ManyButtons_HeightGrows_OffsetClampedToZero()
    {
        var actions = Enumerable.Repeat(UixDeathScreenAction.RageQuit, 20).ToArray();
        UixDeathScreenGeometry g = UixDeathScreenLayout.Compute(actions, 24f, 20f, 36f, 800f, 500f, 2f);
        Near(86f + 20f * 36f + 19f * 8f + 20f, g.Height);
        Near(0f, g.OffsetY);
    }

    [Fact]
    public void Compute_ZeroOrNaNFrame_MinOrDefaultWidth()
    {
        UixDeathScreenGeometry zero = UixDeathScreenLayout.Compute(RespawnQuit, 24f, 20f, 36f, 0f, 0f, 1f);
        Near(240f, zero.Width);
        Near(0f, zero.OffsetY);

        UixDeathScreenGeometry nan = UixDeathScreenLayout.Compute(RespawnQuit, 24f, 20f, 36f, float.NaN, float.NaN, 1f);
        Near(360f, nan.Width);
        Near(40f, nan.OffsetY);

        UixDeathScreenGeometry negative = UixDeathScreenLayout.Compute(RespawnQuit, 24f, 20f, 36f, -800f, -600f, 2f);
        Near(240f, negative.Width);
        Near(0f, negative.OffsetY);
    }

    [Fact]
    public void Compute_NullActions_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixDeathScreenLayout.Compute(null!, 24f, 20f, 36f, 1920f, 1080f, 1f));
    }
}
