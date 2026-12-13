using System;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Cinematic transitions (FEAT-0077) meet the cinematic HUD fade: <see cref="UixCinematicHudFade.ForceHidden"/> (the letterbox hides the
/// HUD inside its idle delay, the holds still win, releasing it wakes every track, <c>Reset</c> clears it) and the force-hide overloads
/// <see cref="UixHudFadeTrack.WantsVisible(float, bool)"/> and <see cref="UixHudFadeTrack.Advance(float, UixCinematicHudSettings, bool)"/>.
/// </summary>
public class UixCinematicHudForceHiddenTests
{
    private const float Dt = 0.01f;

    private static UixHudSignals Healthy(float health = 20f, int slot = 0, bool dialog = false, bool peek = false, bool cursor = false)
        => new(new UixHudVitals(health, 20f, 1200f, 1500f, 1f, 1f), slot, 0, dialog, peek, cursor);

    private static void Run(UixCinematicHudFade fade, float seconds, float dt = Dt)
    {
        int steps = (int)Math.Round(seconds / dt);
        for (int i = 0; i < steps; i++)
        {
            fade.Advance(dt);
        }
    }

    private static UixCinematicHudFade HiddenAfterIdle()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Run(fade, 5f);
        Assert.True(fade.Vitals.IsHidden);
        Assert.True(fade.Hotbar.IsHidden);
        return fade;
    }

    // ---------- Track overloads ----------

    [Fact]
    public void Track_WantsVisible_ForceHidden_HoldsWin()
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Vitals);
        Assert.True(t.WantsVisible(4f));
        Assert.True(t.WantsVisible(4f, forceHidden: false));
        Assert.False(t.WantsVisible(4f, forceHidden: true));
        Assert.False(t.WantsVisible(0f, forceHidden: false));
        Assert.False(t.WantsVisible(0f, forceHidden: true));

        t.SetHolds(UixHudFadeHold.Dialog);
        Assert.True(t.WantsVisible(4f, forceHidden: true));
        Assert.True(t.WantsVisible(0f, forceHidden: true));
        Assert.True(t.WantsVisible(0f));
    }

    [Fact]
    public void Track_Advance_ForceHidden_FadesOutInsideTheIdleDelay()
    {
        var forced = new UixHudFadeTrack(UixHudFadeElement.Hotbar);
        var normal = new UixHudFadeTrack(UixHudFadeElement.Hotbar);
        for (int i = 0; i < 65; i++)
        {
            forced.Advance(Dt, UixCinematicHudSettings.Default, forceHidden: true);
            normal.Advance(Dt, UixCinematicHudSettings.Default, forceHidden: false);
        }
        Assert.True(forced.IsHidden);
        Assert.True(forced.IdleSeconds < UixCinematicHudSettings.DefaultIdleDelaySeconds);
        Assert.True(normal.IsShown);
        Assert.Equal(forced.IdleSeconds, normal.IdleSeconds); // the idle timer runs the same either way
    }

    [Fact]
    public void Track_Advance_TwoArgOverload_EqualsForceHiddenFalse()
    {
        var a = new UixHudFadeTrack(UixHudFadeElement.Vitals);
        var b = new UixHudFadeTrack(UixHudFadeElement.Vitals);
        for (int i = 0; i < 500; i++)
        {
            a.Advance(Dt, UixCinematicHudSettings.Default);
            b.Advance(Dt, UixCinematicHudSettings.Default, false);
            Assert.Equal(a.Progress, b.Progress);
            Assert.Equal(a.IdleSeconds, b.IdleSeconds);
        }
        Assert.True(a.IsHidden);
    }

    [Fact]
    public void Track_Advance_ForceHidden_HeldStaysShown()
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Vitals);
        t.SetHolds(UixHudFadeHold.HealthCritical);
        for (int i = 0; i < 200; i++)
        {
            t.Advance(Dt, UixCinematicHudSettings.Default, forceHidden: true);
        }
        Assert.True(t.IsShown);
        Assert.Equal(0f, t.IdleSeconds);
    }

    [Fact]
    public void Track_Advance_ForceHidden_NullSettingsThrows()
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Vitals);
        Assert.Throws<ArgumentNullException>(() => t.Advance(Dt, null!, true));
        Assert.Throws<ArgumentNullException>(() => t.Advance(Dt, null!, false));
    }

    // ---------- UixCinematicHudFade.ForceHidden ----------

    [Fact]
    public void ForceHidden_FalseByDefault()
    {
        Assert.False(new UixCinematicHudFade().ForceHidden);
    }

    [Fact]
    public void ForceHidden_HidesBothTracksInsideTheIdleDelay()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        fade.ForceHidden = true;
        Assert.True(fade.ForceHidden);
        Run(fade, 0.3f);
        Assert.InRange(fade.AlphaOf(UixHudFadeElement.Vitals), 0.1f, 0.9f);
        Run(fade, 0.35f); // 0.65 s: past the 0.6 s fade out, far inside the 4 s idle delay
        Assert.True(fade.Vitals.IsHidden);
        Assert.True(fade.Hotbar.IsHidden);
        Assert.True(fade.Vitals.IdleSeconds < 1f);
    }

    [Theory]
    [InlineData(true, false, false)] // dialog
    [InlineData(false, true, false)] // peek
    [InlineData(false, false, true)] // cursor
    public void ForceHidden_DialogPeekCursorHolds_Win(bool dialog, bool peek, bool cursor)
    {
        var fade = new UixCinematicHudFade();
        fade.ForceHidden = true;
        for (int i = 0; i < 10; i++)
        {
            fade.Observe(Healthy(dialog: dialog, peek: peek, cursor: cursor));
            Run(fade, 0.5f);
        }
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Hotbar));
    }

    [Fact]
    public void ForceHidden_CriticalHealth_KeepsOnlyTheVitals()
    {
        var fade = new UixCinematicHudFade();
        fade.ForceHidden = true;
        for (int i = 0; i < 10; i++)
        {
            fade.Observe(Healthy(health: 2f));
            Run(fade, 0.5f);
        }
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.True(fade.Hotbar.IsHidden);
    }

    [Fact]
    public void ForceHidden_Release_WakesEveryTrack()
    {
        UixCinematicHudFade fade = HiddenAfterIdle();
        fade.ForceHidden = true;
        Run(fade, 1f);
        fade.ForceHidden = false;
        Assert.False(fade.ForceHidden);
        Assert.Equal(0f, fade.Vitals.IdleSeconds);
        Assert.Equal(0f, fade.Hotbar.IdleSeconds);
        Run(fade, 0.2f);
        Assert.True(fade.Vitals.IsShown);
        Assert.True(fade.Hotbar.IsShown);

        // And it fades out again after the idle delay.
        Run(fade, 3.7f);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Hotbar));
        Run(fade, 1f);
        Assert.True(fade.Vitals.IsHidden);
        Assert.True(fade.Hotbar.IsHidden);
    }

    [Fact]
    public void ForceHidden_FalseToFalse_DoesNotWake()
    {
        UixCinematicHudFade fade = HiddenAfterIdle();
        float vitalsIdle = fade.Vitals.IdleSeconds;
        float hotbarIdle = fade.Hotbar.IdleSeconds;
        fade.ForceHidden = false;
        Assert.Equal(vitalsIdle, fade.Vitals.IdleSeconds);
        Assert.Equal(hotbarIdle, fade.Hotbar.IdleSeconds);
        Run(fade, 0.2f);
        Assert.True(fade.Vitals.IsHidden);
        Assert.True(fade.Hotbar.IsHidden);
    }

    [Fact]
    public void ForceHidden_TrueToTrue_DoesNotWake()
    {
        UixCinematicHudFade fade = HiddenAfterIdle();
        fade.ForceHidden = true;
        float idle = fade.Vitals.IdleSeconds;
        fade.ForceHidden = true;
        Assert.Equal(idle, fade.Vitals.IdleSeconds);
        Assert.True(fade.Vitals.IsHidden);
    }

    [Fact]
    public void ForceHidden_TriggersStillRestartTheIdleTimers_TracksStayHidden()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        fade.ForceHidden = true;
        Run(fade, 1f);
        Assert.Equal(UixHudFadeTrigger.HotbarSlot, fade.Observe(Healthy(slot: 3)));
        Assert.Equal(0f, fade.Vitals.IdleSeconds);
        Assert.Equal(0f, fade.Hotbar.IdleSeconds);
        fade.WakeAll();
        Run(fade, 0.2f);
        Assert.True(fade.Vitals.IsHidden);
        Assert.True(fade.Hotbar.IsHidden);
    }

    [Fact]
    public void ForceHidden_MotionOff_SnapsOut()
    {
        var fade = new UixCinematicHudFade(UixCinematicHudSettings.Default.WithMotion(false));
        fade.Observe(Healthy());
        fade.ForceHidden = true;
        fade.Advance(Dt);
        Assert.Equal(0f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(0f, fade.AlphaOf(UixHudFadeElement.Hotbar));
        fade.ForceHidden = false;
        fade.Advance(Dt);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Hotbar));
    }

    [Fact]
    public void Reset_ClearsForceHidden_TracksShown()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        fade.ForceHidden = true;
        Run(fade, 1f);
        fade.Reset();
        Assert.False(fade.ForceHidden);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Hotbar));
        fade.Observe(Healthy());
        Run(fade, 1f);
        Assert.True(fade.Vitals.IsShown); // no longer forced: the idle delay applies again
    }
}
