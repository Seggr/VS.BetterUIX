using System;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Cinematic HUD fade at world entry (FEAT-0077): <see cref="UixCinematicHudFade.StartHidden"/> (start hidden and fully slid, the first
/// observation wakes nothing, <c>Reset</c> returns to hidden) and <see cref="UixCinematicHudFade.Intro"/> (triggers, wakes and a force-hide
/// release wake nothing; only <see cref="UixCinematicHudFade.IntroHolds"/> keep a track visible; nothing seen during the intro wakes a track
/// afterwards; ending the intro wakes nothing).
/// </summary>
public class UixCinematicHudIntroTests
{
    private const float Dt = 0.01f;

    private static UixHudSignals Healthy(
        float health = 20f, float satiety = 1200f, int slot = 0, int version = 0, bool dialog = false, bool peek = false, bool cursor = false)
        => new(new UixHudVitals(health, 20f, satiety, 1500f, 1f, 1f), slot, version, dialog, peek, cursor);

    private static void Run(UixCinematicHudFade fade, float seconds, float dt = Dt)
    {
        int steps = (int)Math.Round(seconds / dt);
        for (int i = 0; i < steps; i++)
        {
            fade.Advance(dt);
        }
    }

    private static void AssertBothHidden(UixCinematicHudFade fade, string what = "")
    {
        Assert.True(fade.Vitals.IsHidden, $"{what}: vitals progress {fade.Vitals.Progress}");
        Assert.True(fade.Hotbar.IsHidden, $"{what}: hotbar progress {fade.Hotbar.Progress}");
        Assert.Equal(0f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(0f, fade.AlphaOf(UixHudFadeElement.Hotbar));
        Assert.Equal(UixCinematicHudSettings.HotbarSlideUnits, fade.HotbarSlide());
    }

    private static void AssertBothShown(UixCinematicHudFade fade, string what = "")
    {
        Assert.True(fade.Vitals.IsShown, $"{what}: vitals progress {fade.Vitals.Progress}");
        Assert.True(fade.Hotbar.IsShown, $"{what}: hotbar progress {fade.Hotbar.Progress}");
        Assert.Equal(0f, fade.HotbarSlide());
    }

    private static void AssertNotWoken(UixCinematicHudFade fade)
    {
        Assert.Equal(UixHudFadeTrack.MaxIdleSeconds, fade.Vitals.IdleSeconds);
        Assert.Equal(UixHudFadeTrack.MaxIdleSeconds, fade.Hotbar.IdleSeconds);
    }

    /// <summary>The mod's world-entry state: start hidden, intro running, first sample taken (healthy, no holds).</summary>
    private static UixCinematicHudFade IntroFade(UixHudSignals? first = null)
    {
        var fade = new UixCinematicHudFade(startHidden: true) { Intro = true };
        Assert.Equal(UixHudFadeTrigger.FirstObservation, fade.Observe(first ?? Healthy()));
        return fade;
    }

    // ---------- Track.ExpireIdle ----------

    [Fact]
    public void Track_ExpireIdle_PinsIdleAtMax_KeepsProgress_ShownTrackFadesOutNormally()
    {
        UixCinematicHudSettings settings = UixCinematicHudSettings.Default;
        var track = new UixHudFadeTrack(UixHudFadeElement.Hotbar);
        track.Advance(1f, settings);
        Assert.Equal(1f, track.IdleSeconds);

        track.ExpireIdle();
        Assert.Equal(UixHudFadeTrack.MaxIdleSeconds, track.IdleSeconds);
        Assert.Equal(1f, track.Progress); // progress untouched
        Assert.True(track.IsShown);
        Assert.False(track.WantsVisible(settings.IdleDelaySeconds));

        // Fades out over the normal 0.6 s fade-out (no snap): half way after 0.3 s, hidden after 0.6 s.
        track.Advance(0.3f, settings);
        Assert.InRange(track.Progress, 0.5f - 1e-4f, 0.5f + 1e-4f);
        Assert.Equal(UixHudFadeTrack.MaxIdleSeconds, track.IdleSeconds);
        track.Advance(0.3f, settings);
        Assert.True(track.IsHidden);

        // A wake brings it back as usual.
        track.Wake();
        track.Advance(0.2f, settings);
        Assert.True(track.IsShown);

        // Mid-fade: progress is left where it is.
        track.Advance(3.7f, settings); // idle 3.9 s: still shown
        Assert.True(track.IsShown);
        track.Advance(0.4f, settings); // idle 4.3 s: one third of the way out
        float mid = track.Progress;
        Assert.InRange(mid, 0.01f, 0.99f);
        track.ExpireIdle();
        Assert.Equal(mid, track.Progress);
    }

    // ---------- StartHidden ----------

    [Fact]
    public void StartHidden_AlphaZero_FullSlide()
    {
        var fade = new UixCinematicHudFade(startHidden: true);
        Assert.True(fade.StartHidden);
        Assert.False(fade.Intro);
        Assert.False(fade.ForceHidden);
        AssertBothHidden(fade);
        Assert.Equal(UixCinematicHudSettings.HotbarSlideUnits, fade.HotbarSlide(UixCinematicHudSettings.HotbarSlideUnits));
        AssertNotWoken(fade);

        var shown = new UixCinematicHudFade();
        Assert.False(shown.StartHidden);
        Assert.Equal(1f, shown.Vitals.Alpha);
        Assert.Equal(1f, shown.Hotbar.Alpha);
        Assert.Equal(0f, shown.HotbarSlide());
    }

    [Fact]
    public void StartHidden_FirstObservationDoesNotWake_LaterSlotSwitchDoes()
    {
        var fade = new UixCinematicHudFade(startHidden: true);
        Assert.Equal(UixHudFadeTrigger.FirstObservation, fade.Observe(Healthy()));
        Run(fade, 1f);
        AssertBothHidden(fade, "after the first observation");
        AssertNotWoken(fade);

        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy()));
        Run(fade, 1f);
        AssertBothHidden(fade, "unchanged sample");

        Assert.Equal(UixHudFadeTrigger.HotbarSlot, fade.Observe(Healthy(slot: 1)));
        Run(fade, 0.2f);
        AssertBothShown(fade, "after the slot switch");

        Run(fade, 5f);
        AssertBothHidden(fade, "idle again");
    }

    [Fact]
    public void StartHidden_Reset_BackToHidden()
    {
        var fade = new UixCinematicHudFade(startHidden: true);
        fade.Observe(Healthy());
        fade.Observe(Healthy(slot: 1));
        Run(fade, 0.2f);
        AssertBothShown(fade);
        fade.ForceHidden = true;
        fade.Intro = true;

        fade.Reset();
        Assert.False(fade.Intro);
        Assert.False(fade.ForceHidden);
        Assert.Equal(UixHudFadeTrigger.None, fade.LastTriggers);
        AssertBothHidden(fade, "after Reset");
        AssertNotWoken(fade);

        // The next sample is a first observation again and still wakes nothing.
        Assert.Equal(UixHudFadeTrigger.FirstObservation, fade.Observe(Healthy(slot: 5)));
        Run(fade, 1f);
        AssertBothHidden(fade, "first observation after Reset");
    }

    // ---------- Intro: nothing wakes ----------

    [Fact]
    public void Intro_Triggers_WakeNothing()
    {
        UixCinematicHudFade fade = IntroFade();
        UixHudFadeTrigger fired = fade.Observe(Healthy(health: 15f, satiety: 1000f, slot: 1, version: 1));
        Assert.Equal(
            UixHudFadeTrigger.Health | UixHudFadeTrigger.Satiety | UixHudFadeTrigger.HotbarSlot | UixHudFadeTrigger.HotbarContents, fired);
        Run(fade, 1f);
        AssertBothHidden(fade);
        AssertNotWoken(fade);
    }

    [Fact]
    public void Intro_ExplicitWakes_WakeNothing()
    {
        UixCinematicHudFade fade = IntroFade();
        fade.Wake(UixHudFadeElement.Vitals);
        fade.Wake(UixHudFadeElement.Hotbar);
        fade.WakeHotbar();
        fade.WakeAll();
        AssertNotWoken(fade);
        Run(fade, 1f);
        AssertBothHidden(fade);
    }

    [Fact]
    public void Intro_ForceHiddenRelease_WakesNothing()
    {
        UixCinematicHudFade fade = IntroFade();
        fade.ForceHidden = true;
        Run(fade, 0.5f);
        fade.ForceHidden = false;
        Assert.False(fade.ForceHidden);
        AssertNotWoken(fade);
        Run(fade, 1f);
        AssertBothHidden(fade);
    }

    [Fact]
    public void Intro_HidesShownTracks_InsideTheIdleDelay()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Assert.True(fade.Hotbar.IsShown);
        fade.Intro = true;
        Run(fade, 1f); // well inside the 4 s idle delay; the 0.6 s fade-out has finished
        AssertBothHidden(fade);
    }

    // ---------- Intro: holds ----------

    [Fact]
    public void Intro_CriticalHealth_HoldsVitalsOnly()
    {
        UixCinematicHudFade fade = IntroFade(Healthy(health: 5f)); // joins with 25 % health
        Assert.Equal(UixHudFadeHold.HealthCritical, fade.Vitals.HeldBy);
        Assert.Equal(UixHudFadeHold.None, fade.Hotbar.HeldBy);
        Run(fade, 0.2f);
        Assert.True(fade.Vitals.IsShown);
        Assert.True(fade.Hotbar.IsHidden);
    }

    [Fact]
    public void Intro_CriticalSatiety_HoldsVitalsOnly()
    {
        UixCinematicHudFade fade = IntroFade();
        fade.Observe(Healthy(satiety: 200f)); // 13 % < 20 %
        Assert.Equal(UixHudFadeHold.SatietyCritical, fade.Vitals.HeldBy);
        Assert.Equal(UixHudFadeHold.None, fade.Hotbar.HeldBy);
        Run(fade, 0.2f);
        Assert.True(fade.Vitals.IsShown);
        Assert.True(fade.Hotbar.IsHidden);
    }

    [Fact]
    public void Intro_DialogHold_ShowsBoth_UntilClosed()
    {
        UixCinematicHudFade fade = IntroFade();
        fade.Observe(Healthy(dialog: true));
        Assert.Equal(UixHudFadeHold.Dialog, fade.Vitals.HeldBy);
        Assert.Equal(UixHudFadeHold.Dialog, fade.Hotbar.HeldBy);
        Run(fade, 0.2f);
        AssertBothShown(fade);

        fade.Observe(Healthy());
        Run(fade, 1f);
        AssertBothHidden(fade, "dialog closed during the intro");
    }

    [Fact]
    public void Intro_CursorAndPeekHolds_ShowNothing()
    {
        Assert.Equal(
            UixHudFadeHold.HealthCritical | UixHudFadeHold.SatietyCritical | UixHudFadeHold.Dialog, UixCinematicHudFade.IntroHolds);

        UixCinematicHudFade fade = IntroFade(Healthy(cursor: true, peek: true));
        Assert.Equal(UixHudFadeHold.None, fade.Vitals.HeldBy);
        Assert.Equal(UixHudFadeHold.None, fade.Hotbar.HeldBy);
        Run(fade, 1f);
        AssertBothHidden(fade);

        // After the intro the masked holds apply again (the holds always win).
        fade.Intro = false;
        Assert.Equal(UixHudFadeHold.Cursor | UixHudFadeHold.Peek, fade.Vitals.HeldBy);
        Assert.Equal(UixHudFadeHold.Cursor | UixHudFadeHold.Peek, fade.Hotbar.HeldBy);
    }

    // ---------- Intro end ----------

    [Fact]
    public void Intro_TriggerSeenDuringIntro_DoesNotWakeAfterIt()
    {
        UixCinematicHudFade fade = IntroFade();
        fade.Observe(Healthy(health: 15f, slot: 1, version: 1));
        Run(fade, 0.5f);

        fade.Intro = false;
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(health: 15f, slot: 1, version: 1)));
        Run(fade, 1f);
        AssertBothHidden(fade, "after the intro");
        AssertNotWoken(fade);

        // A new trigger after the intro wakes as usual.
        Assert.Equal(UixHudFadeTrigger.HotbarSlot, fade.Observe(Healthy(health: 15f, slot: 2, version: 1)));
        Run(fade, 0.2f);
        AssertBothShown(fade, "slot switch after the intro");
    }

    [Fact]
    public void Intro_End_WakesNothing()
    {
        UixCinematicHudFade fade = IntroFade();
        Run(fade, 2f);
        fade.Intro = false;
        AssertNotWoken(fade);
        Run(fade, 5f);
        AssertBothHidden(fade);
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy()));
        Run(fade, 1f);
        AssertBothHidden(fade);
    }

    [Fact]
    public void Intro_HoldReleasedDuringIntro_EndingIntroDoesNotBringTheHudBack()
    {
        // A dialog held both tracks visible during the intro (allowed hold) and closed before the intro ended: the intro hid them again;
        // its end must not bring them back without a trigger.
        UixCinematicHudFade fade = IntroFade();
        fade.Observe(Healthy(dialog: true));
        Run(fade, 1f);
        AssertBothShown(fade, "dialog open");
        fade.Observe(Healthy());
        Run(fade, 1f);
        AssertBothHidden(fade, "dialog closed during the intro");

        fade.Intro = false;
        Run(fade, 0.5f);
        Assert.True(fade.Hotbar.IsHidden, $"hotbar came back at the intro end: progress {fade.Hotbar.Progress}");
        Assert.True(fade.Vitals.IsHidden, $"vitals came back at the intro end: progress {fade.Vitals.Progress}");
    }
}
