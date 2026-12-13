using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Cinematic transitions (FEAT-0077), the world-entry intro (<see cref="UixCinematicDirector.IsIntroActive"/>): active from construction;
/// with fades it ends only once the entry fade is clear; the welcome card (<see cref="UixCinematicSignals.WelcomeCard"/> /
/// <see cref="UixCinematicSignals.WelcomeInProgress"/>) keeps it running; an expected welcome (<see cref="UixCinematicSignals.WelcomeExpected"/>)
/// holds it at most <see cref="UixCinematicDirector.IntroWelcomeWaitSeconds"/>; joining dead holds it until the respawn fade is clear; it
/// never restarts; with fades off and no welcome it ends on the first observation after entry.
/// </summary>
public class UixCinematicDirectorIntroTests
{
    /// <summary>A binary-exact frame delta below <see cref="UixCinematicTransitionTiming.MaxStepSeconds"/> (16 frames = 1 s).</summary>
    private const float Dt = 0.0625f;

    private static UixCinematicSignals S(
        bool present = true, bool ready = true, bool alive = true, bool deathScreen = false, bool welcome = false, bool inProgress = false,
        bool expected = false, bool dialog = false)
        => new(present, ready, alive, deathScreen, false, welcome, dialog, inProgress, expected);

    private static void Frames(UixCinematicDirector d, UixCinematicSignals signals, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            d.Observe(signals);
            d.Advance(Dt);
        }
    }

    /// <summary>
    /// Runs frames of <paramref name="signals"/> until the intro ends (at most <paramref name="maxFrames"/>), asserting after every
    /// observation that the intro runs exactly while the fade is not clear; returns the frame it ended on.
    /// </summary>
    private static int RunUntilIntroEnds(UixCinematicDirector d, UixCinematicSignals signals, int maxFrames = 160)
    {
        for (int i = 0; i < maxFrames; i++)
        {
            d.Observe(signals);
            Assert.True(d.IsIntroActive == !d.Fade.IsClear, $"frame {i}: intro {d.IsIntroActive}, fade {d.Fade.Phase} / {d.Fade.Progress}");
            if (!d.IsIntroActive)
            {
                return i;
            }
            d.Advance(Dt);
        }
        Assert.Fail($"intro still active after {maxFrames} frames");
        return -1;
    }

    [Fact]
    public void Signals_NewFlagsDefaultFalse()
    {
        var s = new UixCinematicSignals(true, true, true, false, false, false);
        Assert.False(s.WelcomeInProgress);
        Assert.False(s.WelcomeExpected);
        Assert.Equal(3f, UixCinematicDirector.IntroWelcomeWaitSeconds);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BeforeEntry_Active(bool fades)
    {
        var d = new UixCinematicDirector(fades, true);
        Assert.True(d.IsIntroActive);
        Frames(d, S(present: false), 200);
        Assert.False(d.HasEntered);
        Assert.True(d.IsIntroActive);
    }

    [Fact]
    public void FadesOn_EndsOnlyOnceTheEntryFadeIsClear()
    {
        var d = new UixCinematicDirector(true, true);
        int ended = RunUntilIntroEnds(d, S());
        // 0.25 s delay + 1.5 s fade = 28 frames (allow float rounding of the fade).
        Assert.InRange(ended, 28, 30);
        Assert.True(d.Fade.IsClear);
    }

    [Fact]
    public void FadesOn_WaitingForTheWorld_KeepsItRunning()
    {
        var d = new UixCinematicDirector(true, true);
        Frames(d, S(ready: false), 48); // 3 s of the 5 s max world wait
        Assert.True(d.IsAwaitingWorld);
        Assert.True(d.IsIntroActive);
        RunUntilIntroEnds(d, S());
    }

    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void WelcomeCardOrInProgress_KeepsItRunning(bool fades, bool welcomeCard, bool inProgress)
    {
        var d = new UixCinematicDirector(fades, true);
        Frames(d, S(welcome: welcomeCard, inProgress: inProgress), 160); // 10 s, far beyond the fade and the welcome wait
        Assert.True(d.Fade.IsClear);
        Assert.True(d.IsIntroActive);

        d.Observe(S());
        Assert.False(d.IsIntroActive);
    }

    [Fact]
    public void WelcomeFadingOut_InProgressOnly_StillRuns()
    {
        var d = new UixCinematicDirector(true, true);
        Frames(d, S(welcome: true, inProgress: true), 64); // shown / held
        Frames(d, S(inProgress: true), 48); // fading out: no longer WelcomeCard (the letterbox eases out)
        Assert.False(d.Letterbox.Has(UixLetterboxMoment.Welcome));
        Assert.True(d.IsIntroActive);
        d.Observe(S());
        Assert.False(d.IsIntroActive);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WelcomeExpected_HoldsAtMost3s_CountedFromEntry(bool fades)
    {
        var d = new UixCinematicDirector(fades, true);
        Frames(d, S(present: false, expected: true), 100); // before entry: does not count

        Frames(d, S(expected: true), 48); // observations at 0 .. 2.9375 s after entry
        Assert.True(d.IsIntroActive);
        d.Observe(S(expected: true)); // 3 s
        Assert.False(d.IsIntroActive);
    }

    [Fact]
    public void WelcomeExpected_ArrivingWelcome_TakesOverBeyond3s()
    {
        var d = new UixCinematicDirector(false, true);
        Frames(d, S(expected: true), 16);
        Frames(d, S(welcome: true, inProgress: true), 160);
        Assert.True(d.IsIntroActive);
        d.Observe(S());
        Assert.False(d.IsIntroActive);
    }

    [Fact]
    public void WelcomeExpected_NoLongerExpected_EndsBefore3s()
    {
        var d = new UixCinematicDirector(false, true);
        Frames(d, S(expected: true), 8);
        Assert.True(d.IsIntroActive);
        d.Observe(S());
        Assert.False(d.IsIntroActive);
    }

    [Fact]
    public void JoinDead_HoldsUntilTheRespawnFadeIsClear()
    {
        var d = new UixCinematicDirector(true, true);
        Frames(d, S(alive: false, deathScreen: true), 160);
        Assert.True(d.HasEntered);
        Assert.True(d.Fade.IsBlack);
        Assert.True(d.IsIntroActive);

        int ended = RunUntilIntroEnds(d, S()); // respawn: 0.25 s delay + 1.2 s fade
        Assert.InRange(ended, 23, 25);
    }

    [Fact]
    public void NeverRestarts()
    {
        var d = new UixCinematicDirector(true, true);
        RunUntilIntroEnds(d, S());

        Frames(d, S(welcome: true, inProgress: true, expected: true), 32);
        Assert.False(d.IsIntroActive);
        Frames(d, S(alive: false, deathScreen: true), 48); // death: back to black
        Assert.True(d.Fade.IsBlack);
        Assert.False(d.IsIntroActive);
        Frames(d, S(), 48); // respawn
        Assert.False(d.IsIntroActive);
        Assert.True(d.ShowcaseFade());
        Frames(d, S(present: false), 16);
        Assert.False(d.IsIntroActive);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FadesOff_NoWelcome_EndsOnFirstObserveAfterEntry(bool worldReady)
    {
        var d = new UixCinematicDirector(false, true);
        d.Observe(S(present: false));
        Assert.True(d.IsIntroActive);
        d.Observe(S(ready: worldReady));
        Assert.True(d.HasEntered);
        Assert.False(d.IsIntroActive);
    }
}
