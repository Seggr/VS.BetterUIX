using System;
using System.Linq;
using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixToastStackTests
{
    [Fact]
    public void Defaults()
    {
        var s = new UixToastStack();
        Assert.Equal(4, s.MaxVisible);
        Assert.Equal(0.16f, s.LeaveSeconds);
        Assert.Empty(s.Entries);
        Assert.Equal(0, s.LiveCount);
        Assert.Equal(5f, UixToastStack.DefaultLifeSeconds);
    }

    [Fact]
    public void Constructor_SanitizesArguments()
    {
        var s = new UixToastStack(maxVisible: 0, leaveSeconds: -1f);
        Assert.Equal(1, s.MaxVisible);
        Assert.Equal(0f, s.LeaveSeconds);
    }

    [Fact]
    public void Add_ReturnsIncreasingIdsAndKeepsOrder()
    {
        var s = new UixToastStack();
        int a = s.Add(UixFeedbackTone.Info, "a");
        int b = s.Add(UixFeedbackTone.Success, "b", "body");
        int c = s.Add(UixFeedbackTone.Danger, "c");
        Assert.True(a < b && b < c);
        Assert.Equal(new[] { a, b, c }, s.Entries.Select(e => e.Id));
        UixToastEntry e = s.Find(b)!;
        Assert.Equal(UixFeedbackTone.Success, e.Tone);
        Assert.Equal("b", e.Title);
        Assert.Equal("body", e.Body);
        Assert.Equal(UixToastPhase.Live, e.Phase);
        Assert.Equal(5f, e.LifeSeconds);
    }

    [Fact]
    public void Add_NullTextsBecomeEmpty_NaNLifeBecomesZero()
    {
        var s = new UixToastStack();
        int id = s.Add(UixFeedbackTone.Warning, null, null, float.NaN);
        UixToastEntry e = s.Find(id)!;
        Assert.Equal("", e.Title);
        Assert.Equal("", e.Body);
        Assert.Equal(0f, e.LifeSeconds);
    }

    [Fact]
    public void Add_FifthLiveToastMakesOldestLeave()
    {
        var s = new UixToastStack();
        int first = s.Add(UixFeedbackTone.Info, "1");
        for (int i = 2; i <= 4; i++)
        {
            s.Add(UixFeedbackTone.Info, i.ToString());
        }
        Assert.Equal(4, s.LiveCount);
        Assert.Equal(UixToastPhase.Live, s.Find(first)!.Phase);

        s.Add(UixFeedbackTone.Info, "5");
        Assert.Equal(5, s.Entries.Count);
        Assert.Equal(4, s.LiveCount);
        Assert.Equal(UixToastPhase.Leaving, s.Find(first)!.Phase);
        Assert.All(s.Entries.Skip(1), e => Assert.Equal(UixToastPhase.Live, e.Phase));
    }

    [Fact]
    public void Add_LeavingToastsDoNotCountTowardsMax()
    {
        var s = new UixToastStack();
        int first = s.Add(UixFeedbackTone.Info, "1");
        int second = s.Add(UixFeedbackTone.Info, "2");
        s.Add(UixFeedbackTone.Info, "3");
        s.Add(UixFeedbackTone.Info, "4");
        Assert.True(s.Dismiss(first));
        s.Add(UixFeedbackTone.Info, "5");
        Assert.Equal(4, s.LiveCount);
        Assert.Equal(UixToastPhase.Live, s.Find(second)!.Phase);
    }

    [Fact]
    public void Add_WithMaxOne_OnlyNewestLive()
    {
        var s = new UixToastStack(maxVisible: 1);
        int a = s.Add(UixFeedbackTone.Info, "a");
        int b = s.Add(UixFeedbackTone.Info, "b");
        Assert.Equal(UixToastPhase.Leaving, s.Find(a)!.Phase);
        Assert.Equal(UixToastPhase.Live, s.Find(b)!.Phase);
        Assert.Equal(1, s.LiveCount);
    }

    [Fact]
    public void Dismiss_UnknownOrAlreadyLeaving_ReturnsFalse()
    {
        var s = new UixToastStack();
        int id = s.Add(UixFeedbackTone.Info, "a");
        Assert.False(s.Dismiss(9999));
        Assert.False(s.Dismiss(-1));
        Assert.True(s.Dismiss(id));
        Assert.Equal(UixToastPhase.Leaving, s.Find(id)!.Phase);
        Assert.Equal(0f, s.Find(id)!.LeaveElapsed);
        Assert.False(s.Dismiss(id));
    }

    [Fact]
    public void Find_Unknown_ReturnsNull()
    {
        Assert.Null(new UixToastStack().Find(1));
    }

    [Fact]
    public void Advance_ExpiresAfterLifeAndRemovesAfterLeaveSeconds()
    {
        var s = new UixToastStack(leaveSeconds: 0.2f);
        int id = s.Add(UixFeedbackTone.Info, "a", lifeSeconds: 1f);
        s.Advance(0.5f);
        Assert.Equal(UixToastPhase.Live, s.Find(id)!.Phase);
        Assert.Equal(0.5f, s.Find(id)!.Elapsed);
        Assert.Equal(0.5f, s.Find(id)!.Age);

        s.Advance(0.5f);   // reaches the life time -> starts leaving, still present
        Assert.Equal(UixToastPhase.Leaving, s.Find(id)!.Phase);
        Assert.Single(s.Entries);

        s.Advance(0.1f);   // leaving 0.1 of 0.2
        Assert.NotNull(s.Find(id));
        Assert.Equal(0.1f, s.Find(id)!.LeaveElapsed, 5);

        s.Advance(0.1f);   // leave finished -> removed
        Assert.Null(s.Find(id));
        Assert.Empty(s.Entries);
    }

    [Fact]
    public void Advance_HugeDeltaExpiresButRemovalWaitsForNextTick()
    {
        var s = new UixToastStack();
        int id = s.Add(UixFeedbackTone.Info, "a", lifeSeconds: 1f);
        s.Advance(100f);
        Assert.Equal(UixToastPhase.Leaving, s.Find(id)!.Phase);
        s.Advance(0.16f);
        Assert.Null(s.Find(id));
    }

    [Fact]
    public void Advance_ZeroLeaveSeconds_RemovesOnNextAdvance()
    {
        var s = new UixToastStack(leaveSeconds: 0f);
        int id = s.Add(UixFeedbackTone.Info, "a");
        s.Dismiss(id);
        s.Advance(0f);
        Assert.Empty(s.Entries);
    }

    [Fact]
    public void Advance_HoveredTimerPauses_AgeStillAdvances()
    {
        var s = new UixToastStack();
        int a = s.Add(UixFeedbackTone.Info, "a", lifeSeconds: 1f);
        int b = s.Add(UixFeedbackTone.Info, "b", lifeSeconds: 1f);
        s.Advance(0.6f, hoveredId: a);
        Assert.Equal(0f, s.Find(a)!.Elapsed);
        Assert.Equal(0.6f, s.Find(a)!.Age);
        Assert.Equal(0.6f, s.Find(b)!.Elapsed);

        s.Advance(0.6f, hoveredId: a);
        Assert.Equal(UixToastPhase.Live, s.Find(a)!.Phase);
        Assert.Equal(UixToastPhase.Leaving, s.Find(b)!.Phase);

        // Hover ends: a's timer resumes from 0.
        s.Advance(0.9f);
        Assert.Equal(UixToastPhase.Live, s.Find(a)!.Phase);
        s.Advance(0.2f);
        Assert.Equal(UixToastPhase.Leaving, s.Find(a)!.Phase);
    }

    [Fact]
    public void Advance_HoverDoesNotPauseLeaving()
    {
        var s = new UixToastStack(leaveSeconds: 0.1f);
        int a = s.Add(UixFeedbackTone.Info, "a");
        s.Dismiss(a);
        s.Advance(0.2f, hoveredId: a);
        Assert.Null(s.Find(a));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    public void Advance_LifeZeroOrLess_NeverExpires(float life)
    {
        var s = new UixToastStack();
        int id = s.Add(UixFeedbackTone.Info, "a", lifeSeconds: life);
        s.Advance(1000f);
        s.Advance(1000f);
        UixToastEntry e = s.Find(id)!;
        Assert.Equal(UixToastPhase.Live, e.Phase);
        Assert.Equal(0f, e.Elapsed);
        Assert.Equal(1f, e.TimerFraction);
        Assert.Equal(2000f, e.Age);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    public void Advance_NegativeOrNaNDelta_IsIgnored(float delta)
    {
        var s = new UixToastStack();
        int id = s.Add(UixFeedbackTone.Info, "a", lifeSeconds: 1f);
        s.Advance(0.25f);
        s.Advance(delta);
        UixToastEntry e = s.Find(id)!;
        Assert.Equal(0.25f, e.Elapsed);
        Assert.Equal(0.25f, e.Age);
        Assert.Equal(UixToastPhase.Live, e.Phase);
    }

    [Fact]
    public void TimerFraction_CountsDownToZero()
    {
        var s = new UixToastStack();
        int id = s.Add(UixFeedbackTone.Info, "a", lifeSeconds: 2f);
        UixToastEntry e = s.Find(id)!;
        Assert.Equal(1f, e.TimerFraction);
        s.Advance(0.5f);
        Assert.Equal(0.75f, e.TimerFraction);
        s.Advance(1f);
        Assert.Equal(0.25f, e.TimerFraction);
        s.Advance(5f);
        Assert.Equal(0f, e.TimerFraction);   // clamped at 0 once expired
    }

    [Fact]
    public void LiveCount_ExcludesLeaving()
    {
        var s = new UixToastStack();
        int a = s.Add(UixFeedbackTone.Info, "a");
        s.Add(UixFeedbackTone.Info, "b");
        s.Add(UixFeedbackTone.Info, "c");
        Assert.Equal(3, s.LiveCount);
        s.Dismiss(a);
        Assert.Equal(2, s.LiveCount);
        Assert.Equal(3, s.Entries.Count);
    }

    [Fact]
    public void DismissAll_StartsLeavingForEveryLiveToast()
    {
        var s = new UixToastStack();
        s.Add(UixFeedbackTone.Info, "a");
        s.Add(UixFeedbackTone.Info, "b");
        s.DismissAll();
        Assert.Equal(0, s.LiveCount);
        Assert.Equal(2, s.Entries.Count);
        Assert.All(s.Entries, e => Assert.Equal(UixToastPhase.Leaving, e.Phase));
        s.Advance(0.16f);
        Assert.Empty(s.Entries);
    }

    [Fact]
    public void DismissAll_DoesNotRestartLeavingToasts()
    {
        var s = new UixToastStack(leaveSeconds: 0.2f);
        int a = s.Add(UixFeedbackTone.Info, "a");
        s.Dismiss(a);
        s.Advance(0.15f);
        s.DismissAll();
        Assert.Equal(0.15f, s.Find(a)!.LeaveElapsed);
    }

    [Fact]
    public void Clear_RemovesImmediately_IdsKeepIncreasing()
    {
        var s = new UixToastStack();
        s.Add(UixFeedbackTone.Info, "a");
        int b = s.Add(UixFeedbackTone.Info, "b");
        s.Clear();
        Assert.Empty(s.Entries);
        Assert.Equal(0, s.LiveCount);
        Assert.False(s.Dismiss(b));
        Assert.True(s.Add(UixFeedbackTone.Info, "c") > b);
    }
}

/// <summary>Modder API additions to <see cref="UixToastStack"/>: icon / click on add, in-place <see cref="UixToastStack.Replace"/>, IsLive.</summary>
public class UixToastStackReplaceTests
{
    [Fact]
    public void Add_IconAndOnClick_Stored_DefaultsNull()
    {
        var s = new UixToastStack();
        Action click = () => { };
        int a = s.Add(UixFeedbackTone.Success, "t", "b", 3f, BetterUIX.Controls.Core.UixIcon.Bell, click);
        int b = s.Add(UixFeedbackTone.Info, "plain");

        UixToastEntry ea = s.Find(a)!;
        Assert.Equal(BetterUIX.Controls.Core.UixIcon.Bell, ea.Icon);
        Assert.Same(click, ea.OnClick);
        Assert.Equal(0, ea.Revision);
        Assert.Null(s.Find(b)!.Icon);
        Assert.Null(s.Find(b)!.OnClick);
    }

    [Fact]
    public void Replace_UpdatesContent_BumpsRevision_ResetsElapsed_KeepsIdAndPosition()
    {
        var s = new UixToastStack();
        int first = s.Add(UixFeedbackTone.Info, "first");
        int id = s.Add(UixFeedbackTone.Info, "old", "old body", 5f);
        s.Add(UixFeedbackTone.Info, "third");
        s.Advance(3f);
        UixToastEntry e = s.Find(id)!;
        Assert.Equal(3f, e.Elapsed);
        float age = e.Age;

        Action click = () => { };
        Assert.True(s.Replace(id, UixFeedbackTone.Danger, "new", "new body", 8f, BetterUIX.Controls.Core.UixIcon.Star, click));

        Assert.Same(e, s.Find(id));
        Assert.Equal(1, s.Entries.ToList().IndexOf(e));
        Assert.Equal(UixFeedbackTone.Danger, e.Tone);
        Assert.Equal("new", e.Title);
        Assert.Equal("new body", e.Body);
        Assert.Equal(8f, e.LifeSeconds);
        Assert.Equal(BetterUIX.Controls.Core.UixIcon.Star, e.Icon);
        Assert.Same(click, e.OnClick);
        Assert.Equal(0f, e.Elapsed);
        Assert.Equal(age, e.Age); // enter animation is not replayed
        Assert.Equal(1, e.Revision);
        Assert.Equal(UixToastPhase.Live, e.Phase);
        Assert.Equal(3, s.LiveCount);
        Assert.True(s.IsLive(first));

        Assert.True(s.Replace(id, UixFeedbackTone.Info, null));
        Assert.Equal(2, e.Revision);
        Assert.Equal("", e.Title);
        Assert.Equal("", e.Body);
        Assert.Null(e.Icon);
        Assert.Null(e.OnClick);
        Assert.Equal(UixToastStack.DefaultLifeSeconds, e.LifeSeconds);
    }

    [Fact]
    public void Replace_RestartsTimer_SoToastOutlivesOriginalLife()
    {
        var s = new UixToastStack();
        int id = s.Add(UixFeedbackTone.Info, "t", lifeSeconds: 2f);
        s.Advance(1.5f);
        Assert.True(s.Replace(id, UixFeedbackTone.Info, "t", lifeSeconds: 2f));
        s.Advance(1.5f);
        Assert.True(s.IsLive(id));
        s.Advance(0.6f);
        Assert.False(s.IsLive(id));
    }

    [Fact]
    public void Replace_NaNLife_Sticky()
    {
        var s = new UixToastStack();
        int id = s.Add(UixFeedbackTone.Info, "t");
        Assert.True(s.Replace(id, UixFeedbackTone.Info, "t", lifeSeconds: float.NaN));
        Assert.Equal(0f, s.Find(id)!.LifeSeconds);
        s.Advance(1000f);
        Assert.True(s.IsLive(id));
    }

    [Fact]
    public void Replace_LeavingOrUnknown_Refused()
    {
        var s = new UixToastStack();
        int id = s.Add(UixFeedbackTone.Info, "t");
        Assert.True(s.Dismiss(id));
        Assert.False(s.Replace(id, UixFeedbackTone.Danger, "x"));
        UixToastEntry e = s.Find(id)!;
        Assert.Equal("t", e.Title);
        Assert.Equal(0, e.Revision);
        Assert.Equal(UixToastPhase.Leaving, e.Phase);

        Assert.False(s.Replace(999, UixFeedbackTone.Info, "x"));
    }

    [Fact]
    public void Replace_AfterRemoval_Refused()
    {
        var s = new UixToastStack(leaveSeconds: 0.1f);
        int id = s.Add(UixFeedbackTone.Info, "t", lifeSeconds: 1f);
        s.Advance(1f);
        s.Advance(0.2f);
        Assert.Null(s.Find(id));
        Assert.False(s.Replace(id, UixFeedbackTone.Info, "x"));
    }

    [Fact]
    public void IsLive_TracksPhase()
    {
        var s = new UixToastStack();
        Assert.False(s.IsLive(1));
        int id = s.Add(UixFeedbackTone.Info, "t");
        Assert.True(s.IsLive(id));
        s.Dismiss(id);
        Assert.False(s.IsLive(id)); // leaving counts as not live
        Assert.NotNull(s.Find(id));
    }
}

public class UixToastLayoutTests
{
    [Fact]
    public void BottomOffsets_OldestAtBottomStackingUp()
    {
        Assert.Equal(new[] { 0f, 48f, 116f }, UixToastLayout.BottomOffsets(new[] { 40f, 60f, 50f }, 8f));
    }

    [Fact]
    public void BottomOffsets_EmptyAndNegativeHeights()
    {
        Assert.Empty(UixToastLayout.BottomOffsets(Array.Empty<float>(), 8f));
        Assert.Equal(new[] { 0f, 8f, 48f }, UixToastLayout.BottomOffsets(new[] { -20f, 32f, 10f }, 8f));
    }

    [Fact]
    public void BottomOffsets_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixToastLayout.BottomOffsets(null!, 8f));
    }

    [Theory]
    [InlineData(0f, 0f, 16f, 0.97f)]
    [InlineData(1f, 1f, 0f, 1f)]
    [InlineData(0.5f, 0.5f, 8f, 0.985f)]
    [InlineData(-1f, 0f, 16f, 0.97f)]
    [InlineData(2f, 1f, 0f, 1f)]
    public void Enter(float t, float opacity, float offsetY, float scale)
    {
        (float o, float y, float s) = UixToastLayout.Enter(t);
        Assert.Equal(opacity, o, 5);
        Assert.Equal(offsetY, y, 5);
        Assert.Equal(scale, s, 5);
    }

    [Theory]
    [InlineData(0f, 340f, 1f, 0f)]
    [InlineData(1f, 340f, 0f, 374f)]
    [InlineData(0.5f, 200f, 0.5f, 110f)]
    [InlineData(-1f, 200f, 1f, 0f)]
    [InlineData(3f, 200f, 0f, 220f)]
    public void Leave(float t, float width, float opacity, float offsetX)
    {
        (float o, float x) = UixToastLayout.Leave(t, width);
        Assert.Equal(opacity, o, 5);
        Assert.Equal(offsetX, x, 3);
    }
}

public class UixToastMetricsTests
{
    [Fact]
    public void TextLeft()
    {
        Assert.Equal(46f, UixToastMetrics.TextLeft);   // 16 + 18 + 12
    }

    [Theory]
    [InlineData(340f, 246f)]   // 340 - 46 - 12 - 12 - 24
    [InlineData(100f, 6f)]
    [InlineData(50f, 0f)]
    [InlineData(0f, 0f)]
    public void TextWidth(float width, float expected)
    {
        Assert.Equal(expected, UixToastMetrics.TextWidth(width));
    }

    [Theory]
    [InlineData(20f, 0f, 44f)]
    [InlineData(10f, 0f, 42f)]    // icon (18) is taller
    [InlineData(20f, 30f, 76f)]   // 24 + 20 + 2 + 30
    [InlineData(0f, 0f, 42f)]
    [InlineData(20f, -5f, 44f)]   // no body
    public void Height(float title, float body, float expected)
    {
        Assert.Equal(expected, UixToastMetrics.Height(title, body));
    }
}

public class UixTooltipTimerTests
{
    [Fact]
    public void Defaults()
    {
        var t = new UixTooltipTimer();
        Assert.Equal(0.45f, t.Delay);
        Assert.False(t.IsVisible);
        Assert.Equal(0f, new UixTooltipTimer(-1f).Delay);
    }

    [Fact]
    public void Hover_ShowsAfter450ms()
    {
        var t = new UixTooltipTimer();
        Assert.False(t.Update(true, false, false, 0.2f));
        Assert.False(t.Update(true, false, false, 0.2f));   // 0.4
        Assert.False(t.IsVisible);
        Assert.True(t.Update(true, false, false, 0.1f));    // 0.5
        Assert.True(t.IsVisible);
        Assert.True(t.Update(true, false, false, 0f));      // stays
    }

    [Fact]
    public void Hover_LeavingResetsTheDelay()
    {
        var t = new UixTooltipTimer();
        t.Update(true, false, false, 0.4f);
        Assert.False(t.Update(false, false, false, 0.01f));
        Assert.False(t.Update(true, false, false, 0.4f));
        Assert.True(t.Update(true, false, false, 0.1f));
        Assert.False(t.Update(false, false, false, 0f));   // hides when the pointer leaves
    }

    [Fact]
    public void KeyboardFocus_ShowsImmediately()
    {
        var t = new UixTooltipTimer();
        Assert.True(t.Update(false, true, false, 0f));
        Assert.True(t.IsVisible);
        Assert.True(t.Update(true, true, false, 0f));
        Assert.False(t.Update(false, false, false, 0f));
    }

    [Fact]
    public void Press_SuppressesUntilPointerLeavesAndFocusGoes()
    {
        var t = new UixTooltipTimer();
        Assert.True(t.Update(true, false, false, 1f));
        Assert.False(t.Update(true, false, true, 0f));      // press hides
        Assert.False(t.Update(true, false, false, 5f));     // still hovered: stays hidden
        Assert.False(t.Update(true, true, false, 0f));      // focus-visible does not override suppression
        Assert.False(t.Update(false, true, false, 0f));     // pointer left but focus remains
        Assert.False(t.Update(false, false, false, 0f));    // both gone -> suppression lifted
        Assert.False(t.Update(true, false, false, 0.3f));   // fresh delay
        Assert.True(t.Update(true, false, false, 0.2f));
    }

    [Fact]
    public void Press_WithFocus_LiftsOnlyAfterFocusLost()
    {
        var t = new UixTooltipTimer();
        Assert.True(t.Update(false, true, false, 0f));
        Assert.False(t.Update(false, true, true, 0f));
        Assert.False(t.Update(false, true, false, 0f));
        Assert.False(t.Update(false, false, false, 0f));
        Assert.True(t.Update(false, true, false, 0f));
    }

    [Fact]
    public void Dismiss_HidesUntilPointerLeavesAndFocusGoes()
    {
        var t = new UixTooltipTimer();
        Assert.True(t.Update(true, false, false, 1f));
        t.Dismiss();
        Assert.False(t.IsVisible);
        Assert.False(t.Update(true, false, false, 1f));
        Assert.False(t.Update(false, false, false, 0f));
        Assert.True(t.Update(true, false, false, 1f));
    }

    [Fact]
    public void Update_NaNOrNegativeDeltaDoesNotAdvance()
    {
        var t = new UixTooltipTimer();
        Assert.False(t.Update(true, false, false, float.NaN));
        Assert.False(t.Update(true, false, false, -10f));
        Assert.False(t.Update(true, false, false, 0.44f));
        Assert.True(t.Update(true, false, false, 0.02f));
    }

    [Fact]
    public void ZeroDelay_ShowsOnFirstHoveredUpdate()
    {
        Assert.True(new UixTooltipTimer(0f).Update(true, false, false, 0f));
    }
}

public class UixProgressLogicTests
{
    [Fact]
    public void Constants()
    {
        Assert.Equal(1.4f, UixProgressLogic.IndeterminatePeriod);
        Assert.Equal(0.4f, UixProgressLogic.IndeterminateLength);
        Assert.Equal(0.8f, UixProgressLogic.SpinnerPeriod);
        Assert.Equal(1.6f, UixProgressLogic.ShimmerPeriod);
        Assert.Equal(0.6f, UixProgressLogic.ShimmerWidth);
    }

    [Theory]
    [InlineData(5f, 0f, 10f, 0.5f)]
    [InlineData(0f, 0f, 10f, 0f)]
    [InlineData(10f, 0f, 10f, 1f)]
    [InlineData(15f, 0f, 10f, 1f)]
    [InlineData(-5f, 0f, 10f, 0f)]
    [InlineData(30f, 20f, 40f, 0.5f)]
    [InlineData(5f, 10f, 10f, 0f)]           // empty range
    [InlineData(5f, 10f, 0f, 0f)]            // inverted range
    [InlineData(float.NaN, 0f, 10f, 0f)]
    [InlineData(5f, float.NaN, 10f, 0f)]
    [InlineData(5f, 0f, float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f, 10f, 1f)]
    public void Fraction(float value, float min, float max, float expected)
    {
        Assert.Equal(expected, UixProgressLogic.Fraction(value, min, max));
    }

    [Theory]
    [InlineData(0.5f, 1f, 0.5f)]
    [InlineData(1.5f, 1f, 0.5f)]
    [InlineData(1f, 1f, 0f)]
    [InlineData(-0.25f, 1f, 0.75f)]
    [InlineData(0.7f, 1.4f, 0.5f)]
    [InlineData(5f, 0f, 0f)]
    [InlineData(5f, -1f, 0f)]
    [InlineData(5f, float.NaN, 0f)]
    [InlineData(float.NaN, 1f, 0f)]
    [InlineData(float.PositiveInfinity, 1f, 0f)]
    [InlineData(float.NegativeInfinity, 1f, 0f)]
    public void Phase(float seconds, float period, float expected)
    {
        Assert.Equal(expected, UixProgressLogic.Phase(seconds, period), 4);
    }

    [Fact]
    public void Phase_AlwaysInUnitRange()
    {
        for (float s = -10f; s < 10f; s += 0.037f)
        {
            Assert.InRange(UixProgressLogic.Phase(s, 0.8f), 0f, 1f);
        }
    }

    [Fact]
    public void IndeterminateSegment_StaysWithinTrack()
    {
        for (float s = -3f; s < 6f; s += 0.013f)
        {
            (float start, float end) = UixProgressLogic.IndeterminateSegment(s);
            Assert.InRange(start, 0f, 1f);
            Assert.InRange(end, 0f, 1f);
            Assert.True(end >= start, $"end < start at {s}");
            Assert.True(end - start <= 0.4f + 1e-5f, $"segment longer than 40% at {s}");
        }
    }

    [Fact]
    public void IndeterminateSegment_KeyFrames()
    {
        // Cycle start: bar at -100% of its length -> entirely left of the track (empty).
        (float s0, float e0) = UixProgressLogic.IndeterminateSegment(0f);
        Assert.Equal(0f, s0);
        Assert.Equal(0f, e0);
        // Half way (symmetric easing -> 0.5): left = 0.4 * (-1 + 1.75) = 0.3.
        (float sm, float em) = UixProgressLogic.IndeterminateSegment(0.7f);
        Assert.Equal(0.3f, sm, 3);
        Assert.Equal(0.7f, em, 3);
        // Periodic.
        (float sa, float ea) = UixProgressLogic.IndeterminateSegment(0.5f);
        (float sb, float eb) = UixProgressLogic.IndeterminateSegment(0.5f + 1.4f * 3f);
        Assert.Equal(sa, sb, 3);
        Assert.Equal(ea, eb, 3);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0.2f, 90f)]
    [InlineData(0.4f, 180f)]
    [InlineData(0.6f, 270f)]
    [InlineData(0.8f, 0f)]
    [InlineData(1.0f, 90f)]
    [InlineData(float.NaN, 0f)]
    public void SpinnerDegrees(float seconds, float expected)
    {
        Assert.Equal(expected, UixProgressLogic.SpinnerDegrees(seconds), 2);
    }

    [Fact]
    public void SpinnerDegrees_InRange()
    {
        for (float s = -5f; s < 5f; s += 0.031f)
        {
            Assert.InRange(UixProgressLogic.SpinnerDegrees(s), 0f, 360f);
        }
    }

    [Fact]
    public void ShimmerBand_KeyFramesAndWidth()
    {
        Assert.Equal((-0.6f, 0f), UixProgressLogic.ShimmerBand(0f));
        (float sm, float em) = UixProgressLogic.ShimmerBand(0.8f);   // half way, ease-in-out(0.5) = 0.5
        Assert.Equal(0.2f, sm, 3);
        Assert.Equal(0.8f, em, 3);
        for (float s = 0f; s < 3.2f; s += 0.05f)
        {
            (float start, float end) = UixProgressLogic.ShimmerBand(s);
            Assert.Equal(0.6f, end - start, 4);
            Assert.InRange(start, -0.6f - 1e-5f, 1f + 1e-5f);
        }
    }
}
