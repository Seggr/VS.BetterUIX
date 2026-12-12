using System;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Cinematic title cards (FEAT-0078), the motion: <see cref="UixTitleCardTiming"/> (defaults, sanitizing, motion gate),
/// <see cref="UixTitleCardRules"/> (alpha and rise curves) and the <see cref="UixTitleCardQueue"/> timeline (phase order, delta carry,
/// zero-length phases, the gap, de-duplication, the queue cap, clear).
/// </summary>
public class UixTitleCardQueueTests
{
    private const float Eps = 1e-4f;

    /// <summary>Binary-exact durations so phase boundaries can be hit exactly: fade in 0.5, hold 1, fade out 0.5, gap 0.25, rise 8.</summary>
    private static readonly UixTitleCardTiming Exact = new()
    {
        FadeInSeconds = 0.5f, HoldSeconds = 1f, FadeOutSeconds = 0.5f, GapSeconds = 0.25f, RiseUnits = 8f,
    };

    private static void AssertNear(float expected, float actual, float eps = Eps, string what = "")
        => Assert.True(Math.Abs(expected - actual) <= eps, $"{what}: expected {expected}, got {actual}");

    private static UixTitleCard Card(string title, string? subtitle = null, UixTitleCardKind kind = UixTitleCardKind.Custom)
        => new(title, subtitle, kind);

    // ---------- Timing ----------

    [Fact]
    public void Timing_Defaults()
    {
        Assert.Equal(1.2f, UixTitleCardTiming.DefaultFadeInSeconds);
        Assert.Equal(5f, UixTitleCardTiming.DefaultHoldSeconds);
        Assert.Equal(2.5f, UixTitleCardTiming.DefaultFadeOutSeconds);
        Assert.Equal(0.4f, UixTitleCardTiming.DefaultGapSeconds);
        Assert.Equal(10f, UixTitleCardTiming.DefaultRiseUnits);
        Assert.Equal(30f, UixTitleCardTiming.MaxPhaseSeconds);
        Assert.Equal(100f, UixTitleCardTiming.MaxRiseUnits);
        Assert.Equal(5, UixTitleCardTiming.MaxQueued);

        foreach (UixTitleCardTiming t in new[] { UixTitleCardTiming.Default, new UixTitleCardTiming() })
        {
            Assert.Equal(1.2f, t.FadeInSeconds);
            Assert.Equal(5f, t.HoldSeconds);
            Assert.Equal(2.5f, t.FadeOutSeconds);
            Assert.Equal(0.4f, t.GapSeconds);
            Assert.Equal(10f, t.RiseUnits);
        }
        Assert.Equal(new UixTitleCardTiming(), UixTitleCardTiming.Default);
        AssertNear(8.7f, UixTitleCardTiming.Default.VisibleSeconds, what: "VisibleSeconds");
    }

    [Fact]
    public void Timing_DurationOf_EachPhase()
    {
        UixTitleCardTiming t = UixTitleCardTiming.Default;
        Assert.Equal(0f, t.DurationOf(UixTitleCardPhase.Idle));
        Assert.Equal(1.2f, t.DurationOf(UixTitleCardPhase.FadeIn));
        Assert.Equal(5f, t.DurationOf(UixTitleCardPhase.Hold));
        Assert.Equal(2.5f, t.DurationOf(UixTitleCardPhase.FadeOut));
        Assert.Equal(0.4f, t.DurationOf(UixTitleCardPhase.Gap));
        Assert.Equal(0f, t.DurationOf((UixTitleCardPhase)42));
    }

    [Fact]
    public void Timing_Sanitized_NonFiniteTakeTheirDefault()
    {
        UixTitleCardTiming s = new UixTitleCardTiming
        {
            FadeInSeconds = float.NaN, HoldSeconds = float.PositiveInfinity, FadeOutSeconds = float.NegativeInfinity, GapSeconds = float.NaN,
            RiseUnits = float.PositiveInfinity,
        }.Sanitized();
        Assert.Equal(UixTitleCardTiming.Default, s);
    }

    [Fact]
    public void Timing_Sanitized_ClampsTheRest()
    {
        UixTitleCardTiming s = new UixTitleCardTiming
        {
            FadeInSeconds = -1f, HoldSeconds = 31f, FadeOutSeconds = 1e9f, GapSeconds = -0.001f, RiseUnits = 500f,
        }.Sanitized();
        Assert.Equal(0f, s.FadeInSeconds);
        Assert.Equal(UixTitleCardTiming.MaxPhaseSeconds, s.HoldSeconds);
        Assert.Equal(UixTitleCardTiming.MaxPhaseSeconds, s.FadeOutSeconds);
        Assert.Equal(0f, s.GapSeconds);
        Assert.Equal(UixTitleCardTiming.MaxRiseUnits, s.RiseUnits);
        Assert.Equal(0f, new UixTitleCardTiming { RiseUnits = -5f }.Sanitized().RiseUnits);

        // In-range values pass unchanged, boundaries included.
        UixTitleCardTiming ok = new() { FadeInSeconds = 0f, HoldSeconds = 30f, FadeOutSeconds = 2f, GapSeconds = 0.1f, RiseUnits = 100f };
        Assert.Equal(ok, ok.Sanitized());
        Assert.Equal(Exact, Exact.Sanitized());
    }

    [Fact]
    public void Timing_WithMotion_True_Unchanged()
    {
        Assert.Same(Exact, Exact.WithMotion(true));
        Assert.Equal(UixTitleCardTiming.Default, UixTitleCardTiming.Default.WithMotion(true));
    }

    [Fact]
    public void Timing_WithMotion_False_ZeroesFadesAndRise_KeepsHoldAndGap()
    {
        UixTitleCardTiming t = UixTitleCardTiming.Default.WithMotion(false);
        Assert.Equal(0f, t.FadeInSeconds);
        Assert.Equal(0f, t.FadeOutSeconds);
        Assert.Equal(0f, t.RiseUnits);
        Assert.Equal(UixTitleCardTiming.DefaultHoldSeconds, t.HoldSeconds);
        Assert.Equal(UixTitleCardTiming.DefaultGapSeconds, t.GapSeconds);
        Assert.Equal(UixTitleCardTiming.DefaultHoldSeconds, t.VisibleSeconds);

        UixTitleCardTiming e = Exact.WithMotion(false);
        Assert.Equal(1f, e.HoldSeconds);
        Assert.Equal(0.25f, e.GapSeconds);
        Assert.Equal(0f, e.FadeInSeconds + e.FadeOutSeconds + e.RiseUnits);
    }

    // ---------- Rules ----------

    [Fact]
    public void Rules_Alpha_FadeInFromZero_HoldOne_FadeOutToZero()
    {
        Assert.Equal(0f, UixTitleCardRules.Alpha(UixTitleCardPhase.FadeIn, 0f));
        AssertNear(0.5f, UixTitleCardRules.Alpha(UixTitleCardPhase.FadeIn, 0.5f), what: "fade in mid (smoothstep)");
        Assert.Equal(1f, UixTitleCardRules.Alpha(UixTitleCardPhase.FadeIn, 1f));
        foreach (float p in new[] { 0f, 0.3f, 1f })
        {
            Assert.Equal(1f, UixTitleCardRules.Alpha(UixTitleCardPhase.Hold, p));
        }
        Assert.Equal(1f, UixTitleCardRules.Alpha(UixTitleCardPhase.FadeOut, 0f));
        AssertNear(0.5f, UixTitleCardRules.Alpha(UixTitleCardPhase.FadeOut, 0.5f), what: "fade out mid");
        Assert.Equal(0f, UixTitleCardRules.Alpha(UixTitleCardPhase.FadeOut, 1f));
        Assert.Equal(0f, UixTitleCardRules.Alpha(UixTitleCardPhase.Gap, 0.5f));
        Assert.Equal(0f, UixTitleCardRules.Alpha(UixTitleCardPhase.Idle, 0.5f));

        // Smoothstep: slow at the ends.
        Assert.True(UixTitleCardRules.Alpha(UixTitleCardPhase.FadeIn, 0.1f) < 0.1f);
        Assert.True(UixTitleCardRules.Alpha(UixTitleCardPhase.FadeOut, 0.9f) < 0.1f);
    }

    [Fact]
    public void Rules_Alpha_ClampsAndNaN()
    {
        Assert.Equal(0f, UixTitleCardRules.Alpha(UixTitleCardPhase.FadeIn, float.NaN));
        Assert.Equal(1f, UixTitleCardRules.Alpha(UixTitleCardPhase.FadeOut, float.NaN));
        Assert.Equal(0f, UixTitleCardRules.Alpha(UixTitleCardPhase.FadeIn, -3f));
        Assert.Equal(1f, UixTitleCardRules.Alpha(UixTitleCardPhase.FadeIn, 7f));
        Assert.Equal(0f, UixTitleCardRules.Alpha(UixTitleCardPhase.FadeOut, 7f));
    }

    [Fact]
    public void Rules_Rise_EaseOutCubic_DownToZero()
    {
        Assert.Equal(10f, UixTitleCardRules.Rise(UixTitleCardPhase.FadeIn, 0f, 10f));
        AssertNear(1.25f, UixTitleCardRules.Rise(UixTitleCardPhase.FadeIn, 0.5f, 10f), what: "(1 - 0.5)^3 * 10");
        Assert.Equal(0f, UixTitleCardRules.Rise(UixTitleCardPhase.FadeIn, 1f, 10f));
        float previous = float.MaxValue;
        for (int i = 0; i <= 20; i++)
        {
            float r = UixTitleCardRules.Rise(UixTitleCardPhase.FadeIn, i / 20f, 10f);
            Assert.True(r <= previous && r >= 0f, $"rise at {i / 20f} = {r} after {previous}");
            previous = r;
        }
    }

    [Theory]
    [InlineData(UixTitleCardPhase.Idle)]
    [InlineData(UixTitleCardPhase.Hold)]
    [InlineData(UixTitleCardPhase.FadeOut)]
    [InlineData(UixTitleCardPhase.Gap)]
    public void Rules_Rise_ZeroOutsideFadeIn(UixTitleCardPhase phase)
    {
        Assert.Equal(0f, UixTitleCardRules.Rise(phase, 0f, 10f));
    }

    [Fact]
    public void Rules_Rise_ZeroForUnusableDistance_NaNProgressIsStart()
    {
        Assert.Equal(0f, UixTitleCardRules.Rise(UixTitleCardPhase.FadeIn, 0f, 0f));
        Assert.Equal(0f, UixTitleCardRules.Rise(UixTitleCardPhase.FadeIn, 0f, -4f));
        Assert.Equal(0f, UixTitleCardRules.Rise(UixTitleCardPhase.FadeIn, 0f, float.NaN));
        Assert.Equal(0f, UixTitleCardRules.Rise(UixTitleCardPhase.FadeIn, 0f, float.PositiveInfinity));
        Assert.Equal(10f, UixTitleCardRules.Rise(UixTitleCardPhase.FadeIn, float.NaN, 10f));
    }

    // ---------- Queue: timeline ----------

    [Fact]
    public void Queue_New_IsIdle_EmptyFrame()
    {
        var q = new UixTitleCardQueue();
        Assert.True(q.IsIdle);
        Assert.Null(q.Current);
        Assert.Equal(UixTitleCardPhase.Idle, q.Phase);
        Assert.Equal(0, q.PendingCount);
        Assert.Equal(0f, q.Alpha);
        Assert.Equal(0f, q.Rise);
        Assert.True(q.Frame.IsEmpty);
        Assert.Equal(UixTitleCardTiming.Default, q.Timing);
        q.Advance(1f);
        Assert.True(q.IsIdle);
    }

    [Fact]
    public void Queue_Timing_IsSanitized_InCtorAndSetter()
    {
        var q = new UixTitleCardQueue(new UixTitleCardTiming { HoldSeconds = float.NaN, GapSeconds = -1f });
        Assert.Equal(UixTitleCardTiming.DefaultHoldSeconds, q.Timing.HoldSeconds);
        Assert.Equal(0f, q.Timing.GapSeconds);
        q.Timing = new UixTitleCardTiming { RiseUnits = 1000f };
        Assert.Equal(UixTitleCardTiming.MaxRiseUnits, q.Timing.RiseUnits);
        q.Timing = null!;
        Assert.Equal(UixTitleCardTiming.Default, q.Timing);
    }

    [Fact]
    public void Queue_PhasesRunInOrder_ExactBoundaries()
    {
        var q = new UixTitleCardQueue(Exact);
        UixTitleCard a = Card("A");
        Assert.True(q.Enqueue(a));
        Assert.Equal(1, q.PendingCount);
        Assert.False(q.IsIdle);

        q.Advance(0f); // an idle queue with a waiting card starts it at once
        Assert.Same(a, q.Current);
        Assert.Equal(UixTitleCardPhase.FadeIn, q.Phase);
        Assert.Equal(0, q.PendingCount);

        q.Advance(0.5f);
        Assert.Equal(UixTitleCardPhase.Hold, q.Phase);
        Assert.Equal(0f, q.PhaseElapsed);

        q.Advance(1f);
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        Assert.Same(a, q.Current);

        q.Advance(0.5f);
        Assert.Equal(UixTitleCardPhase.Gap, q.Phase);
        Assert.Null(q.Current);
        Assert.True(q.Frame.IsEmpty);
        Assert.False(q.IsIdle);

        q.Advance(0.25f);
        Assert.Equal(UixTitleCardPhase.Idle, q.Phase);
        Assert.True(q.IsIdle);
    }

    [Fact]
    public void Queue_DeltaCarriesAcrossPhases()
    {
        var q = new UixTitleCardQueue(Exact);
        q.Enqueue(Card("A"));
        q.Advance(0.75f); // 0.5 fade in + 0.25 into the hold
        Assert.Equal(UixTitleCardPhase.Hold, q.Phase);
        Assert.Equal(0.25f, q.PhaseElapsed);

        q.Advance(1.125f); // 0.75 rest of the hold + 0.375 into the fade out
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        Assert.Equal(0.375f, q.PhaseElapsed);

        q.Advance(0.25f); // 0.125 rest of the fade out + 0.125 into the gap
        Assert.Equal(UixTitleCardPhase.Gap, q.Phase);
        Assert.Equal(0.125f, q.PhaseElapsed);

        q.Advance(10f); // the gap ends, nothing waiting
        Assert.True(q.IsIdle);
    }

    [Fact]
    public void Queue_OneBigDelta_CarriesThroughToTheNextCard()
    {
        var q = new UixTitleCardQueue(Exact);
        UixTitleCard b = Card("B");
        q.Enqueue(Card("A"));
        q.Enqueue(b);
        q.Advance(2.25f + 0.125f); // A's whole visible time + gap, then 0.125 into B's fade in
        Assert.Same(b, q.Current);
        Assert.Equal(UixTitleCardPhase.FadeIn, q.Phase);
        Assert.Equal(0.125f, q.PhaseElapsed);
        Assert.Equal(0, q.PendingCount);
    }

    [Fact]
    public void Queue_DefaultTiming_DeltaCarry_WithinTolerance()
    {
        var q = new UixTitleCardQueue();
        q.Enqueue(Card("A"));
        q.Advance(0.6f);
        Assert.Equal(UixTitleCardPhase.FadeIn, q.Phase);
        AssertNear(0.5f, q.PhaseProgress, what: "progress");
        q.Advance(0.8f); // 0.6 left in the fade in, 0.2 into the hold
        Assert.Equal(UixTitleCardPhase.Hold, q.Phase);
        AssertNear(0.2f, q.PhaseElapsed, what: "hold elapsed");
        q.Advance(4.9f); // 4.8 rest of the hold, 0.1 into the fade out
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        AssertNear(0.1f, q.PhaseElapsed, what: "fade out elapsed");
        q.Advance(2.6f); // 2.4 rest of the fade out, 0.2 into the gap
        Assert.Equal(UixTitleCardPhase.Gap, q.Phase);
        AssertNear(0.2f, q.PhaseElapsed, what: "gap elapsed");
    }

    [Fact]
    public void Queue_Alpha_ZeroAtFadeInStart_OneThroughHold_ZeroAtFadeOutEnd()
    {
        var q = new UixTitleCardQueue(Exact);
        q.Enqueue(Card("A"));
        q.Advance(0f);
        Assert.Equal(0f, q.Alpha);
        Assert.True(q.Frame.IsEmpty); // a card at alpha 0 draws nothing
        q.Advance(0.25f);
        AssertNear(0.5f, q.Alpha, what: "fade in mid");
        Assert.False(q.Frame.IsEmpty);

        q.Advance(0.25f); // hold start
        Assert.Equal(1f, q.Alpha);
        for (int i = 0; i < 3; i++)
        {
            q.Advance(0.25f);
            Assert.Equal(UixTitleCardPhase.Hold, q.Phase);
            Assert.Equal(1f, q.Alpha);
        }

        q.Advance(0.25f); // fade out start
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        Assert.Equal(1f, q.Alpha);
        q.Advance(0.25f);
        AssertNear(0.5f, q.Alpha, what: "fade out mid");
        q.Advance(0.2490234375f); // just short of the end
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        Assert.InRange(q.Alpha, 0f, 0.001f);
        q.Advance(0.0009765625f); // the end
        Assert.Equal(UixTitleCardPhase.Gap, q.Phase);
        Assert.Equal(0f, q.Alpha);
        Assert.True(q.Frame.IsEmpty);
    }

    [Fact]
    public void Queue_Rise_MovesDownToZero()
    {
        var q = new UixTitleCardQueue(Exact);
        q.Enqueue(Card("A"));
        q.Advance(0f);
        Assert.Equal(8f, q.Rise);
        Assert.Equal(8f, q.Frame.Rise);
        float previous = q.Rise;
        for (int i = 0; i < 7; i++)
        {
            q.Advance(0.0625f);
            Assert.True(q.Rise < previous, $"rise {q.Rise} after {previous}");
            previous = q.Rise;
        }
        q.Advance(0.0625f); // fade in done
        Assert.Equal(UixTitleCardPhase.Hold, q.Phase);
        Assert.Equal(0f, q.Rise);
        q.Advance(1.25f);
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        Assert.Equal(0f, q.Rise);
    }

    [Fact]
    public void Queue_Frame_MirrorsTheQueue()
    {
        var q = new UixTitleCardQueue(Exact);
        UixTitleCard a = Card("A", "sub", UixTitleCardKind.Storm);
        q.Enqueue(a);
        q.Advance(0.125f);
        UixTitleCardFrame f = q.Frame;
        Assert.Same(a, f.Card);
        Assert.Equal(UixTitleCardPhase.FadeIn, f.Phase);
        Assert.Equal(q.Alpha, f.Alpha);
        Assert.Equal(q.Rise, f.Rise);
    }

    [Fact]
    public void Queue_ZeroLengthPhasesSkipped_NextCardAfterTheGap()
    {
        var q = new UixTitleCardQueue(Exact.WithMotion(false));
        UixTitleCard a = Card("A");
        UixTitleCard b = Card("B");
        q.Enqueue(a);
        q.Enqueue(b);

        q.Advance(0f); // the zero fade in passes at once
        Assert.Same(a, q.Current);
        Assert.Equal(UixTitleCardPhase.Hold, q.Phase);
        Assert.Equal(1f, q.Alpha);
        Assert.Equal(0f, q.Rise);

        q.Advance(1f); // the hold ends, the zero fade out passes at once
        Assert.Equal(UixTitleCardPhase.Gap, q.Phase);
        Assert.Null(q.Current);
        Assert.Equal(1, q.PendingCount);

        q.Advance(0.125f); // still in the gap
        Assert.Equal(UixTitleCardPhase.Gap, q.Phase);
        Assert.Null(q.Current);
        Assert.Equal(1, q.PendingCount);

        q.Advance(0.125f); // the gap ends: B starts (zero fade in) straight into the hold
        Assert.Same(b, q.Current);
        Assert.Equal(UixTitleCardPhase.Hold, q.Phase);
        Assert.Equal(0, q.PendingCount);
        Assert.Equal(1f, q.Alpha);
    }

    [Fact]
    public void Queue_AllPhasesZero_DoesNotLoopForever()
    {
        var q = new UixTitleCardQueue(new UixTitleCardTiming
        {
            FadeInSeconds = 0f, HoldSeconds = 0f, FadeOutSeconds = 0f, GapSeconds = 0f, RiseUnits = 0f,
        });
        for (int i = 0; i < 5; i++)
        {
            Assert.True(q.Enqueue(Card("C" + i)));
        }
        q.Advance(0f);
        Assert.True(q.IsIdle);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void Queue_Advance_UnusableDelta_IsZero(float dt)
    {
        var q = new UixTitleCardQueue(Exact);
        q.Enqueue(Card("A"));
        q.Advance(0.125f);
        q.Advance(dt);
        Assert.Equal(UixTitleCardPhase.FadeIn, q.Phase);
        Assert.Equal(0.125f, q.PhaseElapsed);
    }

    // ---------- Queue: Enqueue ----------

    [Fact]
    public void Enqueue_RejectsNullAndBlankTitle()
    {
        var q = new UixTitleCardQueue();
        Assert.False(q.Enqueue(null));
        Assert.False(q.Enqueue(Card("")));
        Assert.False(q.Enqueue(Card("   ")));
        Assert.False(q.Enqueue(Card("\t\n", "subtitle")));
        Assert.False(q.Enqueue(new UixTitleCard(null!)));
        Assert.True(q.IsIdle);
    }

    [Fact]
    public void Enqueue_RejectsDuplicateOfTheCurrentCard_AnyKind()
    {
        var q = new UixTitleCardQueue(Exact);
        Assert.True(q.Enqueue(Card("A", "x")));
        q.Advance(0.125f);
        Assert.False(q.Enqueue(Card("A", "x")));
        Assert.False(q.Enqueue(Card("A", "x", UixTitleCardKind.Storm))); // the kind only picks the look
        Assert.True(q.Enqueue(Card("A", "y"))); // a different subtitle is a different card
        Assert.True(q.Enqueue(Card("a", "x"))); // ordinal

        q.Advance(1.5f); // into the fade out: still the current card
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        Assert.False(q.Enqueue(Card("A", "x")));
    }

    [Fact]
    public void Enqueue_RejectsDuplicateOfAWaitingCard()
    {
        var q = new UixTitleCardQueue();
        Assert.True(q.Enqueue(Card("A")));
        Assert.True(q.Enqueue(Card("B", "sub")));
        Assert.False(q.Enqueue(Card("A")));
        Assert.False(q.Enqueue(Card("B", "sub", UixTitleCardKind.Welcome)));
        Assert.Equal(2, q.PendingCount);
    }

    [Fact]
    public void Enqueue_BlankSubtitleEqualsNone()
    {
        var q = new UixTitleCardQueue();
        Assert.True(q.Enqueue(Card("A")));
        Assert.False(q.Enqueue(Card("A", "")));
        Assert.False(q.Enqueue(Card("A", "  ")));
        Assert.True(Card("A", " ").SameText(Card("A", null)));
        Assert.False(Card("A").SameText(null));
        Assert.True(Card("A", "sub").HasSubtitle);
        Assert.False(Card("A", " ").HasSubtitle);
    }

    [Fact]
    public void Enqueue_DuringTheGap_TheFinishedCardMayComeAgain()
    {
        var q = new UixTitleCardQueue(Exact);
        q.Enqueue(Card("A"));
        q.Advance(2f);
        Assert.Equal(UixTitleCardPhase.Gap, q.Phase);
        Assert.True(q.Enqueue(Card("A")));
    }

    [Fact]
    public void Enqueue_RejectsAnythingPastMaxQueuedWaiting()
    {
        var q = new UixTitleCardQueue(Exact);
        Assert.True(q.Enqueue(Card("current")));
        q.Advance(0f); // on screen, not waiting
        for (int i = 0; i < UixTitleCardTiming.MaxQueued; i++)
        {
            Assert.True(q.Enqueue(Card("W" + i)), $"card {i}");
        }
        Assert.Equal(5, q.PendingCount);
        Assert.False(q.Enqueue(Card("W5")));
        Assert.Equal(5, q.PendingCount);

        q.Advance(2.25f); // the current card and its gap end: W0 starts, one slot frees
        Assert.Equal("W0", q.Current!.Title);
        Assert.Equal(4, q.PendingCount);
        Assert.True(q.Enqueue(Card("W5")));
        Assert.False(q.Enqueue(Card("W6")));
    }

    [Fact]
    public void Enqueue_SixthWaitingCard_Rejected()
    {
        var q = new UixTitleCardQueue(Exact);
        Assert.True(q.Enqueue(Card("current")));
        q.Advance(0f); // on screen, not waiting
        for (int i = 1; i <= 5; i++)
        {
            Assert.True(q.Enqueue(Card("waiting " + i)), $"waiting card {i}");
        }
        Assert.False(q.Enqueue(Card("waiting 6")));
        Assert.Equal(5, q.PendingCount);
        Assert.Equal("current", q.Current!.Title);
    }

    [Fact]
    public void Queue_PlaysCardsInEnqueueOrder()
    {
        var q = new UixTitleCardQueue(Exact.WithMotion(false));
        foreach (string t in new[] { "one", "two", "three" })
        {
            q.Enqueue(Card(t));
        }
        q.Advance(0f);
        Assert.Equal("one", q.Current!.Title);
        q.Advance(1.25f);
        Assert.Equal("two", q.Current!.Title);
        q.Advance(1.25f);
        Assert.Equal("three", q.Current!.Title);
        q.Advance(1.25f);
        Assert.True(q.IsIdle);
    }

    // ---------- Queue: Clear ----------

    [Fact]
    public void Clear_DropsCurrentAndWaiting_Idle()
    {
        var q = new UixTitleCardQueue(Exact);
        q.Enqueue(Card("A"));
        q.Enqueue(Card("B"));
        q.Enqueue(Card("C"));
        q.Advance(0.75f);
        Assert.NotNull(q.Current);

        q.Clear();
        Assert.True(q.IsIdle);
        Assert.Null(q.Current);
        Assert.Equal(UixTitleCardPhase.Idle, q.Phase);
        Assert.Equal(0f, q.PhaseElapsed);
        Assert.Equal(0, q.PendingCount);
        Assert.True(q.Frame.IsEmpty);
        q.Advance(5f);
        Assert.True(q.IsIdle);

        Assert.True(q.Enqueue(Card("A"))); // a cleared card may come again
        q.Advance(0f);
        Assert.Equal("A", q.Current!.Title);
        Assert.Equal(UixTitleCardPhase.FadeIn, q.Phase);
    }
}
