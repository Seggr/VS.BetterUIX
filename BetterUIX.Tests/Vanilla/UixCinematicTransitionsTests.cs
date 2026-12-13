using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Cinematic transitions (FEAT-0077), the pure motion: <see cref="UixCinematicTransitionTiming"/> (defaults, <c>Step</c>, sanitizing,
/// motion gate), the <see cref="UixCinematicFade"/> state machine (phases, smoothstep alpha, partial fades taking their share of the
/// duration, delays, through-black holds, leftover time carrying into the next stage, <c>DropMotion</c>), the <see cref="UixLetterbox"/>
/// controller (moments, ease in / out) and the <see cref="UixLetterboxLayout"/> geometry (bar height, keep-clear rect and margin).
/// </summary>
public class UixCinematicTransitionsTests
{
    private const float Eps = 1e-4f;

    /// <summary>A binary-exact frame delta below <see cref="UixCinematicTransitionTiming.MaxStepSeconds"/>.</summary>
    private const float Dt = 0.0625f;

    private static void AssertNear(float expected, float actual, float eps = Eps, string what = "")
        => Assert.True(Math.Abs(expected - actual) <= eps, $"{what}: expected {expected}, got {actual}");

    private static void Run(UixCinematicFade fade, float seconds, float dt = Dt)
    {
        int steps = (int)Math.Round(seconds / dt);
        for (int i = 0; i < steps; i++)
        {
            fade.Advance(dt);
        }
    }

    private static void Run(UixLetterbox letterbox, float seconds, float dt = Dt)
    {
        int steps = (int)Math.Round(seconds / dt);
        for (int i = 0; i < steps; i++)
        {
            letterbox.Advance(dt);
        }
    }

    // ---------- Timing ----------

    [Fact]
    public void Timing_Constants()
    {
        Assert.Equal(1.5f, UixCinematicTransitionTiming.DefaultWorldEntryFadeSeconds);
        Assert.Equal(0.25f, UixCinematicTransitionTiming.DefaultWorldEntryDelaySeconds);
        Assert.Equal(5f, UixCinematicTransitionTiming.DefaultMaxWorldWaitSeconds);
        Assert.Equal(1.2f, UixCinematicTransitionTiming.DefaultDeathFadeSeconds);
        Assert.Equal(1.2f, UixCinematicTransitionTiming.DefaultRespawnFadeSeconds);
        Assert.Equal(0.25f, UixCinematicTransitionTiming.DefaultRespawnDelaySeconds);
        Assert.Equal(0.8f, UixCinematicTransitionTiming.DefaultLetterboxInSeconds);
        Assert.Equal(0.8f, UixCinematicTransitionTiming.DefaultLetterboxOutSeconds);
        Assert.Equal(0.6f, UixCinematicTransitionTiming.DefaultShowcaseHoldSeconds);
        Assert.Equal(4f, UixCinematicTransitionTiming.DefaultShowcaseLetterboxSeconds);
        Assert.Equal(0.1f, UixCinematicTransitionTiming.MaxStepSeconds);
        Assert.Equal(30f, UixCinematicTransitionTiming.MaxSeconds);
    }

    [Fact]
    public void Timing_Defaults()
    {
        foreach (UixCinematicTransitionTiming t in new[] { UixCinematicTransitionTiming.Default, new UixCinematicTransitionTiming() })
        {
            Assert.Equal(1.5f, t.WorldEntryFadeSeconds);
            Assert.Equal(0.25f, t.WorldEntryDelaySeconds);
            Assert.Equal(5f, t.MaxWorldWaitSeconds);
            Assert.Equal(1.2f, t.DeathFadeSeconds);
            Assert.Equal(1.2f, t.RespawnFadeSeconds);
            Assert.Equal(0.25f, t.RespawnDelaySeconds);
            Assert.Equal(0.8f, t.LetterboxInSeconds);
            Assert.Equal(0.8f, t.LetterboxOutSeconds);
            Assert.Equal(0.6f, t.ShowcaseHoldSeconds);
            Assert.Equal(4f, t.ShowcaseLetterboxSeconds);
        }
        Assert.Equal(new UixCinematicTransitionTiming(), UixCinematicTransitionTiming.Default);
        Assert.Equal(UixCinematicTransitionTiming.Default, UixCinematicTransitionTiming.Default.Sanitized());
    }

    [Theory]
    [InlineData(0.05f, 0.05f)]
    [InlineData(0.1f, 0.1f)]
    [InlineData(0.5f, 0.1f)] // capped: a loading-screen hitch never finishes a fade unseen
    [InlineData(30f, 0.1f)]
    [InlineData(float.MaxValue, 0.1f)]
    [InlineData(0f, 0f)]
    [InlineData(-0.05f, 0f)]
    [InlineData(-1f, 0f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f)]
    [InlineData(float.NegativeInfinity, 0f)]
    public void Timing_Step_CapsAndRejectsBadDeltas(float delta, float expected)
    {
        Assert.Equal(expected, UixCinematicTransitionTiming.Step(delta));
    }

    [Fact]
    public void Timing_Sanitized_NonFiniteTakeTheirDefault()
    {
        UixCinematicTransitionTiming s = new UixCinematicTransitionTiming
        {
            WorldEntryFadeSeconds = float.NaN, WorldEntryDelaySeconds = float.PositiveInfinity, MaxWorldWaitSeconds = float.NegativeInfinity,
            DeathFadeSeconds = float.NaN, RespawnFadeSeconds = float.PositiveInfinity, RespawnDelaySeconds = float.NaN,
            LetterboxInSeconds = float.NegativeInfinity, LetterboxOutSeconds = float.NaN, ShowcaseHoldSeconds = float.PositiveInfinity,
            ShowcaseLetterboxSeconds = float.NaN,
        }.Sanitized();
        Assert.Equal(UixCinematicTransitionTiming.Default, s);
    }

    [Fact]
    public void Timing_Sanitized_ClampsToZeroAndMax()
    {
        UixCinematicTransitionTiming low = new UixCinematicTransitionTiming
        {
            WorldEntryFadeSeconds = -1f, WorldEntryDelaySeconds = -1f, MaxWorldWaitSeconds = -1f, DeathFadeSeconds = -1f,
            RespawnFadeSeconds = -1f, RespawnDelaySeconds = -1f, LetterboxInSeconds = -1f, LetterboxOutSeconds = -1f,
            ShowcaseHoldSeconds = -1f, ShowcaseLetterboxSeconds = -1f,
        }.Sanitized();
        Assert.Equal(new UixCinematicTransitionTiming
        {
            WorldEntryFadeSeconds = 0f, WorldEntryDelaySeconds = 0f, MaxWorldWaitSeconds = 0f, DeathFadeSeconds = 0f, RespawnFadeSeconds = 0f,
            RespawnDelaySeconds = 0f, LetterboxInSeconds = 0f, LetterboxOutSeconds = 0f, ShowcaseHoldSeconds = 0f, ShowcaseLetterboxSeconds = 0f,
        }, low);

        UixCinematicTransitionTiming high = new UixCinematicTransitionTiming
        {
            WorldEntryFadeSeconds = 31f, WorldEntryDelaySeconds = 100f, MaxWorldWaitSeconds = 1e6f, DeathFadeSeconds = 31f,
            RespawnFadeSeconds = 31f, RespawnDelaySeconds = 31f, LetterboxInSeconds = 31f, LetterboxOutSeconds = 31f,
            ShowcaseHoldSeconds = 31f, ShowcaseLetterboxSeconds = float.MaxValue,
        }.Sanitized();
        Assert.Equal(new UixCinematicTransitionTiming
        {
            WorldEntryFadeSeconds = 30f, WorldEntryDelaySeconds = 30f, MaxWorldWaitSeconds = 30f, DeathFadeSeconds = 30f,
            RespawnFadeSeconds = 30f, RespawnDelaySeconds = 30f, LetterboxInSeconds = 30f, LetterboxOutSeconds = 30f,
            ShowcaseHoldSeconds = 30f, ShowcaseLetterboxSeconds = 30f,
        }, high);
    }

    [Fact]
    public void Timing_Sanitized_InRangeUnchanged()
    {
        var t = new UixCinematicTransitionTiming
        {
            WorldEntryFadeSeconds = 2f, WorldEntryDelaySeconds = 0f, MaxWorldWaitSeconds = 30f, DeathFadeSeconds = 0.5f,
            RespawnFadeSeconds = 3f, RespawnDelaySeconds = 1f, LetterboxInSeconds = 0f, LetterboxOutSeconds = 2f,
            ShowcaseHoldSeconds = 1f, ShowcaseLetterboxSeconds = 10f,
        };
        Assert.Equal(t, t.Sanitized());
    }

    [Fact]
    public void Timing_WithMotion_FalseZeroesFadesAndBars_KeepsDelaysHoldsAndWaits()
    {
        UixCinematicTransitionTiming t = UixCinematicTransitionTiming.Default with { WorldEntryDelaySeconds = 0.5f };
        Assert.Same(t, t.WithMotion(true));

        UixCinematicTransitionTiming off = t.WithMotion(false);
        Assert.Equal(0f, off.WorldEntryFadeSeconds);
        Assert.Equal(0f, off.DeathFadeSeconds);
        Assert.Equal(0f, off.RespawnFadeSeconds);
        Assert.Equal(0f, off.LetterboxInSeconds);
        Assert.Equal(0f, off.LetterboxOutSeconds);
        Assert.Equal(0.5f, off.WorldEntryDelaySeconds);
        Assert.Equal(5f, off.MaxWorldWaitSeconds);
        Assert.Equal(0.25f, off.RespawnDelaySeconds);
        Assert.Equal(0.6f, off.ShowcaseHoldSeconds);
        Assert.Equal(4f, off.ShowcaseLetterboxSeconds);
        Assert.Equal(off, off.WithMotion(false));
    }

    // ---------- Fade: states ----------

    [Fact]
    public void Fade_StartsClear()
    {
        var fade = new UixCinematicFade();
        Assert.Equal(0f, fade.Progress);
        Assert.Equal(0f, fade.Alpha);
        Assert.Equal(UixCinematicFadePhase.Clear, fade.Phase);
        Assert.True(fade.IsClear);
        Assert.False(fade.IsBlack);
        Assert.False(fade.IsCovering);
        Assert.Equal(0f, fade.WaitRemaining);
        Run(fade, 1f);
        Assert.True(fade.IsClear);
    }

    [Fact]
    public void Fade_Cover_JumpsToBlack_AndStays()
    {
        var fade = new UixCinematicFade();
        fade.Cover();
        Assert.Equal(1f, fade.Progress);
        Assert.Equal(1f, fade.Alpha);
        Assert.Equal(UixCinematicFadePhase.Black, fade.Phase);
        Assert.True(fade.IsBlack);
        Assert.True(fade.IsCovering);
        Assert.False(fade.IsClear);
        Run(fade, 5f);
        Assert.True(fade.IsBlack);
        Assert.Equal(UixCinematicFadePhase.Black, fade.Phase);
    }

    [Fact]
    public void Fade_Clear_JumpsToClear_DropsPending()
    {
        var fade = new UixCinematicFade();
        fade.Cover();
        fade.FadeFromBlack(1f, 0.5f);
        fade.Clear();
        Assert.True(fade.IsClear);
        Assert.Equal(0f, fade.WaitRemaining);
        Assert.Equal(UixCinematicFadePhase.Clear, fade.Phase);

        fade.FadeThroughBlack(0.5f, 0.5f, 0.5f);
        Run(fade, 0.25f);
        fade.Clear();
        Run(fade, 3f);
        Assert.True(fade.IsClear); // the queued through-black never resumes
    }

    [Fact]
    public void Fade_ToBlack_PhasesAndLinearProgress_SmoothstepAlpha()
    {
        var fade = new UixCinematicFade();
        fade.FadeToBlack(1f);
        Assert.Equal(UixCinematicFadePhase.ToBlack, fade.Phase);
        Assert.True(fade.IsCovering);
        Assert.False(fade.IsClear);

        Run(fade, 0.25f);
        AssertNear(0.25f, fade.Progress, what: "progress");
        AssertNear(0.15625f, fade.Alpha, what: "smoothstep(0.25)");
        Assert.Equal(UixCinematicFadePhase.ToBlack, fade.Phase);

        Run(fade, 0.5f);
        AssertNear(0.75f, fade.Progress, what: "progress");
        AssertNear(0.84375f, fade.Alpha, what: "smoothstep(0.75)");

        Run(fade, 0.25f);
        Assert.Equal(1f, fade.Progress);
        Assert.Equal(1f, fade.Alpha);
        Assert.Equal(UixCinematicFadePhase.Black, fade.Phase);
        Assert.True(fade.IsBlack);
    }

    [Fact]
    public void Fade_FromBlack_PhasesUntilClear()
    {
        var fade = new UixCinematicFade();
        fade.Cover();
        fade.FadeFromBlack(0.5f);
        Assert.Equal(UixCinematicFadePhase.FromBlack, fade.Phase);
        Assert.False(fade.IsCovering);
        Run(fade, 0.25f);
        AssertNear(0.5f, fade.Progress);
        Assert.Equal(UixCinematicFadePhase.FromBlack, fade.Phase);
        Run(fade, 0.25f);
        Assert.Equal(0f, fade.Progress);
        Assert.Equal(UixCinematicFadePhase.Clear, fade.Phase);
        Assert.True(fade.IsClear);
    }

    [Fact]
    public void Fade_AlphaMonotonic_BothWays()
    {
        var fade = new UixCinematicFade();
        fade.FadeToBlack(1.5f);
        float previous = fade.Alpha;
        for (int i = 0; i < 30; i++)
        {
            fade.Advance(Dt);
            Assert.True(fade.Alpha >= previous, $"step {i}: {fade.Alpha} < {previous}");
            previous = fade.Alpha;
        }
        Assert.Equal(1f, previous);
        fade.FadeFromBlack(1.5f);
        for (int i = 0; i < 30; i++)
        {
            fade.Advance(Dt);
            Assert.True(fade.Alpha <= previous, $"step {i}: {fade.Alpha} > {previous}");
            previous = fade.Alpha;
        }
        Assert.Equal(0f, previous);
    }

    // ---------- Fade: partial fades, reversal, delays ----------

    [Fact]
    public void Fade_PartialFade_TakesItsShareOfTheDuration()
    {
        var fade = new UixCinematicFade();
        fade.FadeToBlack(1f);
        Run(fade, 0.5f);
        AssertNear(0.5f, fade.Progress);

        // Reverse half way: the remaining half of a 1 s fade takes 0.5 s, not 1 s.
        fade.FadeFromBlack(1f);
        Run(fade, 0.4375f);
        Assert.False(fade.IsClear);
        AssertNear(0.0625f, fade.Progress);
        Run(fade, 0.0625f);
        Assert.True(fade.IsClear);
    }

    [Fact]
    public void Fade_ReversingMidway_NeverJumps()
    {
        var fade = new UixCinematicFade();
        fade.FadeToBlack(1f);
        Run(fade, 0.5f);
        float before = fade.Alpha;
        fade.FadeFromBlack(1f);
        Assert.Equal(before, fade.Alpha); // the request alone changes nothing
        fade.Advance(Dt);
        Assert.True(fade.Alpha < before && before - fade.Alpha < 0.1f, $"{before} -> {fade.Alpha}");

        float mid = fade.Alpha;
        fade.FadeToBlack(1f);
        fade.Advance(Dt);
        Assert.True(fade.Alpha > mid && fade.Alpha - mid < 0.1f, $"{mid} -> {fade.Alpha}");
    }

    [Fact]
    public void Fade_FromBlack_DelayHoldsProgress_ThenCarriesTheRest()
    {
        var fade = new UixCinematicFade();
        fade.Cover();
        fade.FadeFromBlack(0.5f, 0.25f);
        Assert.Equal(0.25f, fade.WaitRemaining);
        Assert.Equal(UixCinematicFadePhase.FromBlack, fade.Phase); // waiting counts as heading back

        fade.Advance(0.0625f);
        fade.Advance(0.0625f);
        Assert.Equal(0.125f, fade.WaitRemaining);
        Assert.Equal(1f, fade.Progress);
        Assert.True(fade.IsBlack);

        fade.Advance(0.0625f);
        Assert.Equal(0.0625f, fade.WaitRemaining);
        Assert.Equal(1f, fade.Progress);

        // 0.0625 s of wait left, the other 0.03125 s of this 0.09375 s delta moves the fade (1/16 of 0.5 s).
        fade.Advance(0.09375f);
        Assert.Equal(0f, fade.WaitRemaining);
        Assert.Equal(0.9375f, fade.Progress);
    }

    [Fact]
    public void Fade_FadeToBlack_CancelsAWaitingReveal()
    {
        var fade = new UixCinematicFade();
        fade.Cover();
        fade.FadeFromBlack(1f, 2f);
        Run(fade, 0.5f);
        fade.FadeToBlack(1f);
        Assert.Equal(0f, fade.WaitRemaining);
        Assert.Equal(UixCinematicFadePhase.Black, fade.Phase);
        Run(fade, 5f);
        Assert.True(fade.IsBlack);
    }

    [Fact]
    public void Fade_ThroughBlack_OutHoldIn()
    {
        var fade = new UixCinematicFade();
        fade.FadeThroughBlack(0.5f, 0.25f, 0.5f);
        Assert.Equal(UixCinematicFadePhase.ToBlack, fade.Phase);

        Run(fade, 0.5f);
        Assert.True(fade.IsBlack);
        Assert.Equal(0.25f, fade.WaitRemaining); // the hold started with no time left over
        Assert.Equal(UixCinematicFadePhase.FromBlack, fade.Phase);

        Run(fade, 0.25f);
        Assert.Equal(1f, fade.Progress); // held black for the whole hold
        Assert.Equal(0f, fade.WaitRemaining);

        Run(fade, 0.25f);
        AssertNear(0.5f, fade.Progress);
        Run(fade, 0.25f);
        Assert.True(fade.IsClear);
        Run(fade, 2f);
        Assert.True(fade.IsClear); // the follow-up runs once
    }

    [Fact]
    public void Fade_ThroughBlack_LeftoverCarriesThroughEveryStageInOneAdvance()
    {
        var fade = new UixCinematicFade();
        fade.FadeThroughBlack(0.03125f, 0.015625f, 0.0625f);
        // One 0.0625 s step: 0.03125 to black, 0.015625 hold, the last 0.015625 = a quarter of the 0.0625 s fade back.
        fade.Advance(0.0625f);
        Assert.Equal(0.75f, fade.Progress);
        Assert.Equal(0f, fade.WaitRemaining);
        Assert.Equal(UixCinematicFadePhase.FromBlack, fade.Phase);
    }

    [Fact]
    public void Fade_ThroughBlack_ZeroDurations_SnapsBackOnTheSameAdvance()
    {
        var fade = new UixCinematicFade();
        fade.FadeThroughBlack(0f, 0f, 0f);
        fade.Advance(0f);
        Assert.True(fade.IsClear);
    }

    [Fact]
    public void Fade_NewRequest_ReplacesAQueuedFollowUp()
    {
        var fade = new UixCinematicFade();
        fade.FadeThroughBlack(0.5f, 0.25f, 0.5f);
        Run(fade, 0.25f);
        fade.FadeToBlack(0.5f);
        Run(fade, 3f);
        Assert.True(fade.IsBlack); // no hold / fade back any more
        Assert.Equal(UixCinematicFadePhase.Black, fade.Phase);
    }

    // ---------- Fade: deltas, durations, DropMotion ----------

    [Fact]
    public void Fade_Advance_UsesStep_CappedAndBadDeltasIgnored()
    {
        var fade = new UixCinematicFade();
        fade.FadeToBlack(1f);
        fade.Advance(5f);
        AssertNear(0.1f, fade.Progress, what: "capped to MaxStepSeconds");
        foreach (float bad in new[] { float.NaN, -1f, float.PositiveInfinity, float.NegativeInfinity })
        {
            fade.Advance(bad);
            AssertNear(0.1f, fade.Progress, what: $"delta {bad}");
        }
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void Fade_UnusableOrZeroDuration_Snaps(float seconds)
    {
        var fade = new UixCinematicFade();
        fade.FadeToBlack(seconds);
        fade.Advance(0f);
        Assert.True(fade.IsBlack);
        fade.FadeFromBlack(seconds);
        fade.Advance(0f);
        Assert.True(fade.IsClear);
    }

    [Fact]
    public void Fade_Duration_ClampedToMaxSeconds()
    {
        var fade = new UixCinematicFade();
        fade.FadeToBlack(1000f);
        fade.Advance(0.1f);
        AssertNear(0.1f / UixCinematicTransitionTiming.MaxSeconds, fade.Progress, 1e-6f);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void Fade_UnusableDelay_NoWait(float delay)
    {
        var fade = new UixCinematicFade();
        fade.Cover();
        fade.FadeFromBlack(0.5f, delay);
        Assert.Equal(0f, fade.WaitRemaining);
        fade.Advance(0.0625f);
        Assert.Equal(0.875f, fade.Progress);
    }

    [Fact]
    public void Fade_DropMotion_SnapsCurrentFadeOnNextAdvance()
    {
        var fade = new UixCinematicFade();
        fade.FadeToBlack(1f);
        Run(fade, 0.25f);
        fade.DropMotion();
        AssertNear(0.25f, fade.Progress); // nothing moves until the next advance
        fade.Advance(0f);
        Assert.True(fade.IsBlack);
    }

    [Fact]
    public void Fade_DropMotion_KeepsWaitsAndHolds_SnapsQueuedFade()
    {
        var fade = new UixCinematicFade();
        fade.FadeThroughBlack(1f, 0.5f, 1f);
        fade.DropMotion();
        fade.Advance(0f);
        Assert.True(fade.IsBlack);
        Assert.Equal(0.5f, fade.WaitRemaining); // the hold stays

        Run(fade, 0.4375f);
        Assert.True(fade.IsBlack);
        Run(fade, 0.0625f);
        Assert.True(fade.IsClear); // the queued fade back snapped

        var waiting = new UixCinematicFade();
        waiting.Cover();
        waiting.FadeFromBlack(1f, 0.25f);
        waiting.DropMotion();
        Assert.Equal(0.25f, waiting.WaitRemaining);
        Run(waiting, 0.1875f);
        Assert.True(waiting.IsBlack);
        Run(waiting, 0.0625f);
        Assert.True(waiting.IsClear);
    }

    // ---------- Letterbox ----------

    [Fact]
    public void Letterbox_StartState()
    {
        var lb = new UixLetterbox();
        Assert.Equal(UixLetterboxMoment.None, lb.Moments);
        Assert.False(lb.IsWanted);
        Assert.Equal(0f, lb.Progress);
        Assert.Equal(0f, lb.Amount);
        Assert.True(lb.IsHidden);
        Assert.False(lb.IsShown);
        Assert.Equal(UixCinematicTransitionTiming.DefaultLetterboxInSeconds, lb.InSeconds);
        Assert.Equal(UixCinematicTransitionTiming.DefaultLetterboxOutSeconds, lb.OutSeconds);
        Run(lb, 2f);
        Assert.True(lb.IsHidden);
    }

    [Fact]
    public void Moment_Flags()
    {
        Assert.Equal(0, (int)UixLetterboxMoment.None);
        Assert.Equal(1, (int)UixLetterboxMoment.Welcome);
        Assert.Equal(2, (int)UixLetterboxMoment.Death);
        Assert.Equal(4, (int)UixLetterboxMoment.Sleep);
        Assert.Equal(8, (int)UixLetterboxMoment.Showcase);
    }

    [Fact]
    public void Letterbox_SetHas_Combine()
    {
        var lb = new UixLetterbox();
        lb.Set(UixLetterboxMoment.Welcome, true);
        lb.Set(UixLetterboxMoment.Death, true);
        Assert.Equal(UixLetterboxMoment.Welcome | UixLetterboxMoment.Death, lb.Moments);
        Assert.True(lb.Has(UixLetterboxMoment.Welcome));
        Assert.True(lb.Has(UixLetterboxMoment.Death));
        Assert.True(lb.Has(UixLetterboxMoment.Welcome | UixLetterboxMoment.Death));
        Assert.False(lb.Has(UixLetterboxMoment.Welcome | UixLetterboxMoment.Sleep));
        Assert.False(lb.Has(UixLetterboxMoment.Sleep));
        Assert.False(lb.Has(UixLetterboxMoment.None));
        Assert.True(lb.IsWanted);

        lb.Set(UixLetterboxMoment.Welcome, false);
        Assert.True(lb.IsWanted); // death still wants the bars
        lb.Set(UixLetterboxMoment.Welcome, false); // clearing twice is harmless
        Assert.Equal(UixLetterboxMoment.Death, lb.Moments);
        lb.Set(UixLetterboxMoment.Death | UixLetterboxMoment.Sleep, false);
        Assert.False(lb.IsWanted);

        lb.Set(UixLetterboxMoment.Sleep | UixLetterboxMoment.Showcase, true);
        Assert.True(lb.Has(UixLetterboxMoment.Sleep | UixLetterboxMoment.Showcase));
    }

    [Fact]
    public void Letterbox_EasesInAndOut_AtItsDurations()
    {
        var lb = new UixLetterbox { InSeconds = 0.5f, OutSeconds = 1f };
        lb.Set(UixLetterboxMoment.Sleep, true);
        Run(lb, 0.25f);
        AssertNear(0.5f, lb.Progress);
        AssertNear(0.5f, lb.Amount);
        Assert.False(lb.IsHidden);
        Assert.False(lb.IsShown);
        Run(lb, 0.125f);
        AssertNear(0.75f, lb.Progress);
        AssertNear(0.84375f, lb.Amount, what: "smoothstep(0.75)");
        Run(lb, 0.125f);
        Assert.True(lb.IsShown);
        Assert.Equal(1f, lb.Amount);

        lb.Set(UixLetterboxMoment.Sleep, false);
        Run(lb, 0.5f);
        AssertNear(0.5f, lb.Progress);
        Run(lb, 0.5f);
        Assert.True(lb.IsHidden);
        Assert.Equal(0f, lb.Amount);
    }

    [Fact]
    public void Letterbox_DefaultDurations_0_8s()
    {
        var lb = new UixLetterbox();
        lb.Set(UixLetterboxMoment.Welcome, true);
        Run(lb, 0.75f);
        Assert.False(lb.IsShown);
        Run(lb, 0.0625f);
        Assert.True(lb.IsShown);
        lb.Set(UixLetterboxMoment.Welcome, false);
        Run(lb, 0.75f);
        Assert.False(lb.IsHidden);
        Run(lb, 0.0625f);
        Assert.True(lb.IsHidden);
    }

    [Fact]
    public void Letterbox_Advance_UsesStep()
    {
        var lb = new UixLetterbox();
        lb.Set(UixLetterboxMoment.Death, true);
        lb.Advance(10f);
        AssertNear(0.1f / 0.8f, lb.Progress, what: "capped");
        foreach (float bad in new[] { float.NaN, -1f, float.PositiveInfinity })
        {
            lb.Advance(bad);
            AssertNear(0.125f, lb.Progress, what: $"delta {bad}");
        }
    }

    [Theory]
    [InlineData(float.NaN, 0.8f)]
    [InlineData(float.PositiveInfinity, 0.8f)]
    [InlineData(-1f, 0f)]
    [InlineData(100f, 30f)]
    [InlineData(1.5f, 1.5f)]
    public void Letterbox_Durations_Sanitized(float value, float expected)
    {
        var lb = new UixLetterbox { InSeconds = value, OutSeconds = value };
        Assert.Equal(expected, lb.InSeconds);
        Assert.Equal(expected, lb.OutSeconds);
    }

    [Fact]
    public void Letterbox_ZeroDurations_Snap()
    {
        var lb = new UixLetterbox { InSeconds = 0f, OutSeconds = 0f };
        lb.Set(UixLetterboxMoment.Showcase, true);
        lb.Advance(0f);
        Assert.True(lb.IsShown);
        lb.Set(UixLetterboxMoment.Showcase, false);
        lb.Advance(0f);
        Assert.True(lb.IsHidden);
    }

    [Fact]
    public void Letterbox_Reset_ClearsMomentsAndBars()
    {
        var lb = new UixLetterbox { InSeconds = 0f };
        lb.Set(UixLetterboxMoment.Death | UixLetterboxMoment.Welcome, true);
        lb.Advance(0f);
        Assert.True(lb.IsShown);
        lb.Reset();
        Assert.Equal(UixLetterboxMoment.None, lb.Moments);
        Assert.False(lb.IsWanted);
        Assert.Equal(0f, lb.Progress);
        Assert.True(lb.IsHidden);
        Assert.Equal(0f, lb.InSeconds); // durations are kept
    }

    // ---------- Letterbox layout ----------

    [Fact]
    public void Layout_Constants()
    {
        Assert.Equal(0.1f, UixLetterboxLayout.HeightFraction);
        Assert.Equal(8f, UixLetterboxLayout.KeepClearMarginUnits);
    }

    [Theory]
    [InlineData(1080f, 1f, 108f)]
    [InlineData(1080f, 0.5f, 54f)]
    [InlineData(1000f, 0.25f, 25f)]
    [InlineData(1081f, 1f, 108f)] // whole px
    [InlineData(1080f, 0f, 0f)]
    [InlineData(1080f, 2f, 108f)] // amount clamped to 1
    [InlineData(1080f, -1f, 0f)]
    [InlineData(1080f, float.NaN, 0f)]
    [InlineData(1080f, float.PositiveInfinity, 108f)]
    [InlineData(0f, 1f, 0f)]
    [InlineData(-500f, 1f, 0f)]
    [InlineData(float.NaN, 1f, 0f)]
    [InlineData(float.PositiveInfinity, 1f, 0f)]
    public void Layout_BarHeight(float frameHeight, float amount, float expected)
    {
        Assert.Equal(expected, UixLetterboxLayout.BarHeight(frameHeight, amount));
    }

    [Fact]
    public void Layout_Compute_FullBars_SpanTheFrameWidth()
    {
        UixLetterboxGeometry g = UixLetterboxLayout.Compute(1920f, 1080f, 1f);
        Assert.Equal(new UixRect(0f, 0f, 1920f, 108f), g.Top);
        Assert.Equal(new UixRect(0f, 972f, 1920f, 108f), g.Bottom);
        Assert.False(g.IsEmpty);
    }

    [Fact]
    public void Layout_Compute_NotGuiScaled()
    {
        Assert.Equal(UixLetterboxLayout.Compute(1920f, 1080f, 1f), UixLetterboxLayout.Compute(1920f, 1080f, 1f, 2f));
    }

    [Fact]
    public void Layout_Compute_ZeroAmount_Empty()
    {
        UixLetterboxGeometry g = UixLetterboxLayout.Compute(1920f, 1080f, 0f);
        Assert.True(g.IsEmpty);
        Assert.Equal(new UixRect(0f, 0f, 1920f, 0f), g.Top);
        Assert.Equal(new UixRect(0f, 1080f, 1920f, 0f), g.Bottom);
    }

    [Fact]
    public void Layout_Compute_BadFrame_Zero()
    {
        UixLetterboxGeometry g = UixLetterboxLayout.Compute(float.NaN, -10f, 1f);
        Assert.True(g.IsEmpty);
        Assert.Equal(0f, g.Top.Width);
        Assert.Equal(0f, g.Bottom.Y);
    }

    [Fact]
    public void Layout_KeepClear_ShortensBothBars_ByTheMargin()
    {
        // A card from y 100 to 980 in a 1080 px frame: each bar stops 8 px short of it.
        var card = new UixRect(500f, 100f, 400f, 880f);
        UixLetterboxGeometry g = UixLetterboxLayout.Compute(1920f, 1080f, 1f, 1f, card);
        Assert.Equal(new UixRect(0f, 0f, 1920f, 92f), g.Top);
        Assert.Equal(new UixRect(0f, 988f, 1920f, 92f), g.Bottom);
    }

    [Theory]
    [InlineData(2f, 84f)]
    [InlineData(1.5f, 88f)]
    [InlineData(float.NaN, 92f)] // unusable scale = 1
    [InlineData(0f, 92f)]
    public void Layout_KeepClear_MarginTimesScale(float scale, float expected)
    {
        var card = new UixRect(500f, 100f, 400f, 880f);
        UixLetterboxGeometry g = UixLetterboxLayout.Compute(1920f, 1080f, 1f, scale, card);
        Assert.Equal(expected, g.Top.Height);
        Assert.Equal(expected, g.Bottom.Height);
        Assert.Equal(1080f - expected, g.Bottom.Y);
    }

    [Fact]
    public void Layout_KeepClear_FarAway_BarsUnchanged()
    {
        var card = new UixRect(500f, 300f, 400f, 400f);
        Assert.Equal(UixLetterboxLayout.Compute(1920f, 1080f, 1f), UixLetterboxLayout.Compute(1920f, 1080f, 1f, 1f, card));
    }

    [Fact]
    public void Layout_KeepClear_FlooredWholePx_NeverNegative()
    {
        // y 100.7 - 8 = 92.7 floors to 92; the bottom edge 1080 - 1000.2 - 8 = 71.8 floors to 71.
        var card = new UixRect(0f, 100.7f, 10f, 899.5f);
        UixLetterboxGeometry g = UixLetterboxLayout.Compute(1920f, 1080f, 1f, 1f, card);
        Assert.Equal(92f, g.Top.Height);
        Assert.Equal(71f, g.Bottom.Height);

        // A card reaching into the margin at both edges: no bars, never negative.
        UixLetterboxGeometry none = UixLetterboxLayout.Compute(1920f, 1080f, 1f, 1f, new UixRect(0f, 5f, 10f, 1072f));
        Assert.Equal(0f, none.Top.Height);
        Assert.Equal(0f, none.Bottom.Height);
        Assert.Equal(1080f, none.Bottom.Y);
        Assert.True(none.IsEmpty);
    }

    [Fact]
    public void Layout_KeepClear_OnlyShortens_NeverLengthens()
    {
        var card = new UixRect(500f, 100f, 400f, 880f);
        UixLetterboxGeometry g = UixLetterboxLayout.Compute(1920f, 1080f, 0.25f, 1f, card);
        Assert.Equal(27f, g.Top.Height); // 108 x 0.25 = 27 < 92
        Assert.Equal(27f, g.Bottom.Height);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    public void Layout_KeepClear_WithoutHeight_Ignored(float height)
    {
        var card = new UixRect(500f, 100f, 400f, height);
        Assert.Equal(UixLetterboxLayout.Compute(1920f, 1080f, 1f), UixLetterboxLayout.Compute(1920f, 1080f, 1f, 1f, card));
    }

    [Fact]
    public void Layout_KeepClear_NonFiniteY_Ignored()
    {
        var card = new UixRect(500f, float.NaN, 400f, 880f);
        Assert.Equal(UixLetterboxLayout.Compute(1920f, 1080f, 1f), UixLetterboxLayout.Compute(1920f, 1080f, 1f, 1f, card));
        var inf = new UixRect(500f, 100f, 400f, float.PositiveInfinity);
        Assert.Equal(UixLetterboxLayout.Compute(1920f, 1080f, 1f), UixLetterboxLayout.Compute(1920f, 1080f, 1f, 1f, inf));
    }
}
