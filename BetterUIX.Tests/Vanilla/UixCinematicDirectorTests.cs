using System;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Cinematic transitions (FEAT-0077), the director: <see cref="UixCinematicSignals"/> into <see cref="UixCinematicDirector"/> fade requests
/// and letterbox moments. World entry starts black and reveals once the world is ready (or after the max wait); a player who joins dead
/// stays black; death fades to black and cancels a waiting reveal; respawn reveals like world entry; welcome and sleep bars step aside for
/// an open dialog, the death bars do not; the switches; <see cref="UixCinematicDirector.HudForceHidden"/>; the showcase triggers; the
/// timing setter.
/// </summary>
public class UixCinematicDirectorTests
{
    private const float Eps = 1e-4f;

    /// <summary>A binary-exact frame delta below <see cref="UixCinematicTransitionTiming.MaxStepSeconds"/>.</summary>
    private const float Dt = 0.0625f;

    private static void AssertNear(float expected, float actual, float eps = Eps, string what = "")
        => Assert.True(Math.Abs(expected - actual) <= eps, $"{what}: expected {expected}, got {actual}");

    private static UixCinematicSignals S(
        bool present = true, bool ready = true, bool alive = true, bool deathScreen = false, bool sleeping = false, bool welcome = false,
        bool dialog = false)
        => new(present, ready, alive, deathScreen, sleeping, welcome, dialog);

    /// <summary><paramref name="frames"/> frames of Observe(<paramref name="signals"/>) then Advance(<see cref="Dt"/>).</summary>
    private static void Frames(UixCinematicDirector d, UixCinematicSignals signals, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            d.Observe(signals);
            d.Advance(Dt);
        }
    }

    private static void Advance(UixCinematicDirector d, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            d.Advance(Dt);
        }
    }

    /// <summary>A director that entered alive with the world ready and has fully revealed the world.</summary>
    private static UixCinematicDirector Revealed(bool fades = true, bool letterbox = true, UixCinematicTransitionTiming? timing = null)
    {
        var d = new UixCinematicDirector(fades, letterbox, timing);
        Frames(d, S(), 48); // 3 s: 0.25 s delay + 1.5 s fade
        Assert.True(d.HasEntered);
        Assert.False(d.IsAwaitingWorld);
        Assert.True(d.Fade.IsClear);
        return d;
    }

    // ---------- Construction ----------

    [Fact]
    public void Signals_DialogOpenDefaultsFalse()
    {
        Assert.False(new UixCinematicSignals(true, true, true, false, false, false).DialogOpen);
    }

    [Fact]
    public void Ctor_FadesEnabled_StartsCovered()
    {
        var d = new UixCinematicDirector(true, true);
        Assert.True(d.FadesEnabled);
        Assert.True(d.LetterboxEnabled);
        Assert.True(d.Fade.IsBlack);
        Assert.Equal(UixCinematicFadePhase.Black, d.Fade.Phase);
        Assert.Equal(1f, d.Fade.Alpha);
        Assert.False(d.HasEntered);
        Assert.False(d.IsAwaitingWorld);
        Assert.Equal(UixLetterboxMoment.None, d.Letterbox.Moments);
        Assert.True(d.Letterbox.IsHidden);
        Assert.False(d.HudForceHidden);
        Assert.Equal(UixCinematicTransitionTiming.Default, d.Timing);
    }

    [Fact]
    public void Ctor_FadesDisabled_StartsClear()
    {
        var d = new UixCinematicDirector(false, true);
        Assert.False(d.FadesEnabled);
        Assert.True(d.Fade.IsClear);
        Assert.Equal(0f, d.Fade.Alpha);
    }

    [Fact]
    public void Ctor_SanitizesTiming_AndAppliesLetterboxDurations()
    {
        var d = new UixCinematicDirector(true, true, new UixCinematicTransitionTiming
        {
            DeathFadeSeconds = float.NaN, RespawnFadeSeconds = -1f, LetterboxInSeconds = 0.5f, LetterboxOutSeconds = 100f,
        });
        Assert.Equal(UixCinematicTransitionTiming.DefaultDeathFadeSeconds, d.Timing.DeathFadeSeconds);
        Assert.Equal(0f, d.Timing.RespawnFadeSeconds);
        Assert.Equal(0.5f, d.Letterbox.InSeconds);
        Assert.Equal(UixCinematicTransitionTiming.MaxSeconds, d.Letterbox.OutSeconds);
    }

    // ---------- World entry ----------

    [Fact]
    public void BeforePlayerPresent_NothingHappens_BlackHolds()
    {
        var d = new UixCinematicDirector(true, true);
        Frames(d, S(present: false, deathScreen: true, sleeping: true, welcome: true), 160); // 10 s on the loading screen
        Assert.False(d.HasEntered);
        Assert.False(d.IsAwaitingWorld);
        Assert.True(d.Fade.IsBlack);
        Assert.Equal(UixLetterboxMoment.None, d.Letterbox.Moments);
        Assert.False(d.HudForceHidden);
    }

    [Fact]
    public void WorldEntry_WaitsForWorldReady_ThenDelay_ThenFade()
    {
        var d = new UixCinematicDirector(true, true);
        Frames(d, S(ready: false), 32); // 2 s, chunk not loaded
        Assert.True(d.HasEntered);
        Assert.True(d.IsAwaitingWorld);
        Assert.True(d.Fade.IsBlack);
        Assert.Equal(0f, d.Fade.WaitRemaining);

        d.Observe(S(ready: true));
        Assert.False(d.IsAwaitingWorld);
        Assert.Equal(UixCinematicFadePhase.FromBlack, d.Fade.Phase);
        Assert.Equal(UixCinematicTransitionTiming.DefaultWorldEntryDelaySeconds, d.Fade.WaitRemaining);

        Advance(d, 4); // the 0.25 s delay: still fully black
        Assert.Equal(1f, d.Fade.Progress);
        Assert.Equal(0f, d.Fade.WaitRemaining);

        Advance(d, 20); // 1.25 s of the 1.5 s fade
        AssertNear(1f - 1.25f / 1.5f, d.Fade.Progress, 1e-3f, "world entry fade progress");
        Advance(d, 5);
        Assert.True(d.Fade.IsClear);
    }

    [Fact]
    public void WorldEntry_WorldReadyOnFirstObservation_RevealsAtOnce()
    {
        var d = new UixCinematicDirector(true, true);
        d.Observe(S());
        Assert.True(d.HasEntered);
        Assert.False(d.IsAwaitingWorld);
        Assert.Equal(UixCinematicFadePhase.FromBlack, d.Fade.Phase);
        Assert.Equal(0.25f, d.Fade.WaitRemaining);
    }

    [Fact]
    public void WorldEntry_MaxWait_RevealsAnyway()
    {
        var d = new UixCinematicDirector(true, true);
        Frames(d, S(ready: false), 80); // the last Observe saw 79 x 0.0625 = 4.9375 s waited
        Assert.True(d.IsAwaitingWorld);
        Assert.True(d.Fade.IsBlack);
        Assert.Equal(0f, d.Fade.WaitRemaining);

        Frames(d, S(ready: false), 1); // this Observe sees 5 s: the reveal starts, then 0.0625 s of its delay runs
        Assert.False(d.IsAwaitingWorld);
        Assert.Equal(UixCinematicFadePhase.FromBlack, d.Fade.Phase);
        Assert.Equal(0.1875f, d.Fade.WaitRemaining);

        Frames(d, S(ready: false), 48);
        Assert.True(d.Fade.IsClear);
    }

    [Fact]
    public void WorldEntry_MaxWaitZero_RevealsOnFirstObservation()
    {
        var d = new UixCinematicDirector(true, true, UixCinematicTransitionTiming.Default with { MaxWorldWaitSeconds = 0f });
        d.Observe(S(ready: false));
        Assert.False(d.IsAwaitingWorld);
        Assert.Equal(UixCinematicFadePhase.FromBlack, d.Fade.Phase);
    }

    [Fact]
    public void WorldEntry_JoinsDead_StaysBlack()
    {
        var d = new UixCinematicDirector(true, true);
        Frames(d, S(alive: false, deathScreen: true), 160); // 10 s, well past the max wait
        Assert.True(d.HasEntered);
        Assert.False(d.IsAwaitingWorld);
        Assert.True(d.Fade.IsBlack);
        Assert.Equal(UixCinematicFadePhase.Black, d.Fade.Phase);
    }

    [Fact]
    public void WorldEntry_JoinsDead_ThenRespawn_Reveals()
    {
        var d = new UixCinematicDirector(true, true);
        Frames(d, S(alive: false, deathScreen: true), 16);
        Frames(d, S(ready: false), 16);
        Assert.True(d.IsAwaitingWorld);
        Assert.True(d.Fade.IsBlack);

        d.Observe(S());
        Assert.False(d.IsAwaitingWorld);
        Assert.Equal(UixCinematicTransitionTiming.DefaultRespawnDelaySeconds, d.Fade.WaitRemaining);
        Advance(d, 4 + 20);
        Assert.True(d.Fade.IsClear);
    }

    [Fact]
    public void WorldEntry_FadesDisabled_StaysClear_RevealStillTracked()
    {
        var d = new UixCinematicDirector(false, true);
        Frames(d, S(ready: false), 16);
        Assert.True(d.IsAwaitingWorld);
        Assert.True(d.Fade.IsClear);
        d.Observe(S());
        Assert.False(d.IsAwaitingWorld);
        Assert.True(d.Fade.IsClear);
    }

    // ---------- Death and respawn ----------

    [Fact]
    public void Death_FadesToBlack_OverTheDeathDuration()
    {
        UixCinematicDirector d = Revealed();
        d.Observe(S(alive: false));
        Assert.Equal(UixCinematicFadePhase.ToBlack, d.Fade.Phase);
        Assert.True(d.Fade.IsCovering);

        Frames(d, S(alive: false), 18); // 1.125 s of 1.2 s
        AssertNear(1.125f / 1.2f, d.Fade.Progress, 1e-3f, "death fade progress");
        Assert.False(d.Fade.IsBlack);
        Frames(d, S(alive: false, deathScreen: true), 2);
        Assert.True(d.Fade.IsBlack);
        Frames(d, S(alive: false, deathScreen: true), 160);
        Assert.True(d.Fade.IsBlack); // stays black while dead
    }

    [Fact]
    public void Death_CancelsAPendingReveal()
    {
        var d = new UixCinematicDirector(true, true);
        Frames(d, S(ready: false), 8);
        Assert.True(d.IsAwaitingWorld);

        d.Observe(S(alive: false, ready: false));
        Assert.False(d.IsAwaitingWorld);
        Assert.Equal(UixCinematicFadePhase.Black, d.Fade.Phase);

        // Neither the world becoming ready nor the max wait revives the dropped reveal.
        Frames(d, S(alive: false, ready: true), 160);
        Assert.False(d.IsAwaitingWorld);
        Assert.True(d.Fade.IsBlack);
    }

    [Fact]
    public void Death_DuringTheRevealDelay_CancelsIt()
    {
        var d = new UixCinematicDirector(true, true);
        d.Observe(S());
        Assert.Equal(0.25f, d.Fade.WaitRemaining);
        d.Advance(Dt);
        d.Observe(S(alive: false));
        Assert.Equal(0f, d.Fade.WaitRemaining);
        Frames(d, S(alive: false), 160);
        Assert.True(d.Fade.IsBlack);
    }

    [Fact]
    public void Death_MidReveal_ReversesFromWhereItIs()
    {
        var d = new UixCinematicDirector(true, true);
        Frames(d, S(), 4 + 12); // delay, then 0.75 s of the 1.5 s fade: half way
        AssertNear(0.5f, d.Fade.Progress, 1e-3f);

        d.Observe(S(alive: false));
        d.Advance(Dt);
        Assert.True(d.Fade.Progress > 0.5f && d.Fade.Progress < 0.6f, $"{d.Fade.Progress}");
        // The remaining half of the 1.2 s death fade takes about 0.6 s.
        Frames(d, S(alive: false), 9);
        Assert.True(d.Fade.IsBlack);
    }

    [Fact]
    public void Death_FadesDisabled_StaysClear()
    {
        UixCinematicDirector d = Revealed(fades: false);
        Frames(d, S(alive: false, deathScreen: true), 40);
        Assert.True(d.Fade.IsClear);
        Frames(d, S(), 40);
        Assert.True(d.Fade.IsClear);
    }

    [Fact]
    public void Respawn_DelayThenFade()
    {
        UixCinematicDirector d = Revealed();
        Frames(d, S(alive: false, deathScreen: true), 32);
        Assert.True(d.Fade.IsBlack);

        d.Observe(S());
        Assert.False(d.IsAwaitingWorld);
        Assert.Equal(UixCinematicFadePhase.FromBlack, d.Fade.Phase);
        Assert.Equal(UixCinematicTransitionTiming.DefaultRespawnDelaySeconds, d.Fade.WaitRemaining);
        Advance(d, 4);
        Assert.Equal(1f, d.Fade.Progress);

        Advance(d, 16); // 1 s of 1.2 s
        AssertNear(1f - 1f / 1.2f, d.Fade.Progress, 1e-3f, "respawn fade progress");
        Advance(d, 4);
        Assert.True(d.Fade.IsClear);
    }

    [Fact]
    public void Respawn_WaitsForTheWorld_AtTheRespawnPoint()
    {
        UixCinematicDirector d = Revealed();
        Frames(d, S(alive: false), 32);
        Frames(d, S(ready: false), 48); // 3 s, below the 5 s max wait
        Assert.True(d.IsAwaitingWorld);
        Assert.True(d.Fade.IsBlack);

        Frames(d, S(), 1);
        Assert.False(d.IsAwaitingWorld);
        Frames(d, S(), 24);
        Assert.True(d.Fade.IsClear);
    }

    [Fact]
    public void Respawn_MaxWait_AppliesAgain()
    {
        UixCinematicDirector d = Revealed();
        Frames(d, S(alive: false), 8);
        Frames(d, S(ready: false), 80);
        Assert.True(d.IsAwaitingWorld);
        Frames(d, S(ready: false), 1);
        Assert.False(d.IsAwaitingWorld);
    }

    [Fact]
    public void RepeatedDeaths_EachFadeToBlack()
    {
        UixCinematicDirector d = Revealed();
        for (int i = 0; i < 3; i++)
        {
            Frames(d, S(alive: false), 24);
            Assert.True(d.Fade.IsBlack, $"death {i}");
            Frames(d, S(), 32);
            Assert.True(d.Fade.IsClear, $"respawn {i}");
        }
    }

    // ---------- Letterbox moments ----------

    [Fact]
    public void Welcome_FollowsTheSignal_GatedByDialogOpen()
    {
        UixCinematicDirector d = Revealed();
        d.Observe(S(welcome: true));
        Assert.Equal(UixLetterboxMoment.Welcome, d.Letterbox.Moments);
        Assert.True(d.HudForceHidden);

        d.Observe(S(welcome: true, dialog: true));
        Assert.False(d.Letterbox.Has(UixLetterboxMoment.Welcome));
        Assert.False(d.HudForceHidden);

        d.Observe(S(welcome: true));
        Assert.True(d.Letterbox.Has(UixLetterboxMoment.Welcome));
        d.Observe(S());
        Assert.Equal(UixLetterboxMoment.None, d.Letterbox.Moments);
    }

    [Fact]
    public void Sleep_FollowsTheSignal_GatedByDialogOpen()
    {
        UixCinematicDirector d = Revealed();
        d.Observe(S(sleeping: true));
        Assert.Equal(UixLetterboxMoment.Sleep, d.Letterbox.Moments);
        d.Observe(S(sleeping: true, dialog: true));
        Assert.Equal(UixLetterboxMoment.None, d.Letterbox.Moments);
        d.Observe(S(sleeping: true));
        Assert.Equal(UixLetterboxMoment.Sleep, d.Letterbox.Moments);
        d.Observe(S());
        Assert.Equal(UixLetterboxMoment.None, d.Letterbox.Moments);
    }

    [Fact]
    public void Death_NotGatedByDialogOpen()
    {
        UixCinematicDirector d = Revealed();
        d.Observe(S(alive: false, deathScreen: true, dialog: true));
        Assert.Equal(UixLetterboxMoment.Death, d.Letterbox.Moments);
        Assert.True(d.HudForceHidden);
        d.Observe(S(alive: false, deathScreen: true, sleeping: true, welcome: true, dialog: true));
        Assert.Equal(UixLetterboxMoment.Death, d.Letterbox.Moments);
        d.Observe(S(alive: false));
        Assert.Equal(UixLetterboxMoment.None, d.Letterbox.Moments);
    }

    [Fact]
    public void Moments_Combine()
    {
        UixCinematicDirector d = Revealed();
        d.Observe(S(alive: false, deathScreen: true, sleeping: true, welcome: true));
        Assert.Equal(UixLetterboxMoment.Welcome | UixLetterboxMoment.Death | UixLetterboxMoment.Sleep, d.Letterbox.Moments);
    }

    [Fact]
    public void Moments_DuringTheWorldEntryBlack_AlreadyFollowTheSignals()
    {
        var d = new UixCinematicDirector(true, true);
        d.Observe(S(ready: false, welcome: true));
        Assert.True(d.Letterbox.Has(UixLetterboxMoment.Welcome));
        Assert.True(d.Fade.IsBlack);
    }

    [Fact]
    public void Letterbox_EasesInAndOut_WithTheDirector()
    {
        UixCinematicDirector d = Revealed();
        Frames(d, S(sleeping: true), 12);
        Assert.False(d.Letterbox.IsShown);
        Frames(d, S(sleeping: true), 1);
        Assert.True(d.Letterbox.IsShown);
        Frames(d, S(), 13);
        Assert.True(d.Letterbox.IsHidden);
    }

    [Fact]
    public void HudForceHidden_FollowsTheWish_NotTheBars()
    {
        UixCinematicDirector d = Revealed();
        d.Observe(S(sleeping: true));
        Assert.True(d.HudForceHidden);
        Assert.True(d.Letterbox.IsHidden); // true before the bars moved
        Frames(d, S(sleeping: true), 16);
        Assert.True(d.Letterbox.IsShown);
        d.Observe(S());
        Assert.False(d.HudForceHidden);
        Assert.True(d.Letterbox.IsShown); // false before the bars moved
    }

    [Fact]
    public void LetterboxDisabled_NoMomentEver_NoForcedHide()
    {
        UixCinematicDirector d = Revealed(letterbox: false);
        Assert.False(d.LetterboxEnabled);
        Frames(d, S(alive: false, deathScreen: true, sleeping: true, welcome: true), 32);
        Assert.Equal(UixLetterboxMoment.None, d.Letterbox.Moments);
        Assert.True(d.Letterbox.IsHidden);
        Assert.False(d.HudForceHidden);
        Assert.True(d.Fade.IsBlack); // the fades are independent

        Assert.False(d.ShowcaseLetterbox());
        Assert.Equal(UixLetterboxMoment.None, d.Letterbox.Moments);
        Advance(d, 16);
        Assert.True(d.Letterbox.IsHidden);
        Assert.False(d.HudForceHidden);
    }

    [Fact]
    public void LetterboxDisabled_FromConstruction()
    {
        var d = new UixCinematicDirector(true, false);
        Frames(d, S(welcome: true, sleeping: true), 64);
        Assert.Equal(UixLetterboxMoment.None, d.Letterbox.Moments);
        Assert.False(d.HudForceHidden);
    }

    // ---------- Showcase ----------

    [Fact]
    public void ShowcaseFade_FadesDisabled_ReturnsFalse_NothingHappens()
    {
        UixCinematicDirector d = Revealed(fades: false);
        Assert.False(d.ShowcaseFade());
        Advance(d, 8);
        Assert.True(d.Fade.IsClear);
    }

    [Fact]
    public void ShowcaseFade_OutHoldIn()
    {
        UixCinematicDirector d = Revealed();
        Assert.True(d.ShowcaseFade());
        Assert.Equal(UixCinematicFadePhase.ToBlack, d.Fade.Phase);

        Advance(d, 20); // 1.25 s: black (1.2 s) and 0.05 s into the 0.6 s hold
        Assert.True(d.Fade.IsBlack);
        Advance(d, 8); // 1.75 s: still holding
        Assert.Equal(1f, d.Fade.Progress);
        Advance(d, 10); // 2.375 s: 0.575 s into the 1.2 s fade back
        AssertNear(1f - 0.575f / 1.2f, d.Fade.Progress, 2e-3f, "showcase fade back");
        Advance(d, 9); // 2.9375 s
        Assert.False(d.Fade.IsClear);
        Advance(d, 2);
        Assert.True(d.Fade.IsClear);
    }

    [Fact]
    public void ShowcaseLetterbox_HoldsTheShowcaseMoment_ForItsSeconds()
    {
        UixCinematicDirector d = Revealed();
        Assert.True(d.ShowcaseLetterbox());
        Assert.True(d.Letterbox.Has(UixLetterboxMoment.Showcase));
        Assert.True(d.HudForceHidden);

        Frames(d, S(), 63); // 3.9375 s; Observe never touches the showcase moment
        Assert.True(d.Letterbox.Has(UixLetterboxMoment.Showcase));
        Assert.True(d.Letterbox.IsShown);
        Advance(d, 1); // 4 s
        Assert.False(d.Letterbox.Has(UixLetterboxMoment.Showcase));
        Assert.False(d.HudForceHidden);
        Advance(d, 13);
        Assert.True(d.Letterbox.IsHidden);
    }

    [Fact]
    public void ShowcaseLetterbox_SecondTrigger_RestartsTheTime()
    {
        UixCinematicDirector d = Revealed();
        d.ShowcaseLetterbox();
        Advance(d, 48); // 3 s
        Assert.True(d.ShowcaseLetterbox());
        Advance(d, 63);
        Assert.True(d.Letterbox.Has(UixLetterboxMoment.Showcase));
        Advance(d, 1);
        Assert.False(d.Letterbox.Has(UixLetterboxMoment.Showcase));
    }

    [Fact]
    public void ShowcaseLetterbox_ZeroSeconds_EndsOnTheNextAdvance()
    {
        UixCinematicDirector d = Revealed(timing: UixCinematicTransitionTiming.Default with { ShowcaseLetterboxSeconds = 0f });
        Assert.True(d.ShowcaseLetterbox());
        Assert.True(d.Letterbox.Has(UixLetterboxMoment.Showcase));
        d.Advance(Dt);
        Assert.False(d.Letterbox.Has(UixLetterboxMoment.Showcase));
    }

    [Fact]
    public void ShowcaseLetterbox_KeepsOtherMoments()
    {
        UixCinematicDirector d = Revealed();
        d.Observe(S(sleeping: true));
        d.ShowcaseLetterbox();
        Advance(d, 64);
        Assert.Equal(UixLetterboxMoment.Sleep, d.Letterbox.Moments);
        Assert.True(d.HudForceHidden);
    }

    // ---------- Timing setter ----------

    [Fact]
    public void Timing_Setter_Sanitizes_NullIsDefault_LetterboxDurationsAtOnce()
    {
        var d = new UixCinematicDirector(true, true);
        d.Timing = new UixCinematicTransitionTiming { LetterboxInSeconds = 0.25f, LetterboxOutSeconds = float.NaN, DeathFadeSeconds = -3f };
        Assert.Equal(0.25f, d.Letterbox.InSeconds);
        Assert.Equal(UixCinematicTransitionTiming.DefaultLetterboxOutSeconds, d.Letterbox.OutSeconds);
        Assert.Equal(0f, d.Timing.DeathFadeSeconds);
        d.Timing = null!;
        Assert.Equal(UixCinematicTransitionTiming.Default, d.Timing);
        Assert.Equal(UixCinematicTransitionTiming.DefaultLetterboxInSeconds, d.Letterbox.InSeconds);
    }

    [Fact]
    public void Timing_Setter_MotionOff_SnapsTheRunningFade_KeepsDelays()
    {
        UixCinematicDirector d = Revealed();
        Frames(d, S(alive: false), 8);
        Assert.False(d.Fade.IsBlack);
        d.Timing = UixCinematicTransitionTiming.Default.WithMotion(false);
        Assert.Equal(0f, d.Letterbox.InSeconds);
        d.Advance(0f);
        Assert.True(d.Fade.IsBlack);

        d.Observe(S());
        Assert.Equal(0.25f, d.Fade.WaitRemaining); // the respawn delay stays
        Advance(d, 3);
        Assert.True(d.Fade.IsBlack);
        Advance(d, 1);
        Assert.True(d.Fade.IsClear); // then it snaps
    }

    [Fact]
    public void Timing_Setter_OneFadeZero_DoesNotSnapTheRunningFade()
    {
        UixCinematicDirector d = Revealed();
        Frames(d, S(alive: false), 8);
        float before = d.Fade.Progress;
        d.Timing = UixCinematicTransitionTiming.Default with { DeathFadeSeconds = 0f };
        d.Advance(0f);
        Assert.Equal(before, d.Fade.Progress);
        Assert.False(d.Fade.IsBlack);
    }

    [Fact]
    public void Advance_BadDeltas_MoveNothing()
    {
        var d = new UixCinematicDirector(true, true);
        d.Observe(S(ready: false, sleeping: true));
        foreach (float bad in new[] { float.NaN, -1f, float.PositiveInfinity, float.NegativeInfinity })
        {
            d.Advance(bad);
        }
        Assert.True(d.Letterbox.IsHidden);
        Assert.True(d.Fade.IsBlack);
        Assert.True(d.IsAwaitingWorld);

        d.Advance(100f); // capped at one 0.1 s step
        AssertNear(0.1f / 0.8f, d.Letterbox.Progress, what: "letterbox");
    }
}
