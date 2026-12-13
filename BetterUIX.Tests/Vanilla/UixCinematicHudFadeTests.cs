using System;
using System.Collections.Generic;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Cinematic mode, contextual HUD fade and chat fade (pure logic): <see cref="UixCinematicHudSettings"/>, <see cref="UixHudFadeRules"/>
/// (incl. the slide), <see cref="UixHudFadeTrack"/>, the <see cref="UixCinematicHudFade"/> state machine (timing, holds, per-element
/// wakes, drift, hotbar slide) and <see cref="UixChatFade"/>.
/// </summary>
public class UixCinematicHudFadeTests
{
    private const float Eps = 1e-5f;
    private const float Dt = 0.01f;

    /// <summary>The default hotbar slide distance (<see cref="UixCinematicHudFade.HotbarSlide"/> without an argument).</summary>
    private const float Slide = UixCinematicHudSettings.HotbarSlideUnits;

    private static void AssertNear(float expected, float actual, float eps = Eps, string what = "")
        => Assert.True(Math.Abs(expected - actual) <= eps, $"{what}: expected {expected}, got {actual}");

    /// <summary>A healthy sample: health 20/20, satiety 1200/1500, oxygen full, slot 0, contents version 0, no flags.</summary>
    private static UixHudSignals Healthy(
        float health = 20f, float maxHealth = 20f, float satiety = 1200f, float maxSatiety = 1500f, float oxygen = 1f, float maxOxygen = 1f,
        int slot = 0, int version = 0, bool dialog = false, bool peek = false, bool cursor = false)
        => new(new UixHudVitals(health, maxHealth, satiety, maxSatiety, oxygen, maxOxygen), slot, version, dialog, peek, cursor);

    /// <summary>Advances <paramref name="fade"/> by <paramref name="seconds"/> in <see cref="Dt"/> frames.</summary>
    private static void Run(UixCinematicHudFade fade, float seconds, float dt = Dt)
    {
        int steps = (int)Math.Round(seconds / dt);
        for (int i = 0; i < steps; i++)
        {
            fade.Advance(dt);
        }
    }

    /// <summary>A fade observed once with <paramref name="first"/> and then left idle long enough that both tracks are hidden.</summary>
    private static UixCinematicHudFade HiddenAfter(UixHudSignals first, UixCinematicHudSettings? settings = null)
    {
        var fade = new UixCinematicHudFade(settings);
        fade.Observe(first);
        Run(fade, 5f);
        Assert.True(fade.Vitals.IsHidden);
        Assert.True(fade.Hotbar.IsHidden);
        return fade;
    }

    // ---------- Settings ----------

    [Fact]
    public void Settings_Defaults()
    {
        UixCinematicHudSettings d = UixCinematicHudSettings.Default;
        Assert.Equal(4f, d.IdleDelaySeconds);
        Assert.Equal(0.15f, d.FadeInSeconds);
        Assert.Equal(0.6f, d.FadeOutSeconds);
        Assert.Equal(0.30f, d.HealthCriticalFraction);
        Assert.Equal(0.20f, d.SatietyCriticalFraction);
        Assert.Equal(0.01f, d.HealthEpsilonFraction);
        Assert.Equal(0.10f, d.SatietyEpsilonFraction);
        Assert.Equal(0.05f, d.OxygenEpsilonFraction);
        Assert.Equal(d, new UixCinematicHudSettings());
        Assert.Equal(d, d.Sanitized());
    }

    [Fact]
    public void Sanitized_NonFinite_TakeDefaults()
    {
        var bad = new UixCinematicHudSettings
        {
            IdleDelaySeconds = float.NaN, FadeInSeconds = float.PositiveInfinity, FadeOutSeconds = float.NegativeInfinity,
            HealthCriticalFraction = float.NaN, SatietyCriticalFraction = float.PositiveInfinity,
            HealthEpsilonFraction = float.NaN, SatietyEpsilonFraction = float.NegativeInfinity, OxygenEpsilonFraction = float.NaN,
        };
        Assert.Equal(UixCinematicHudSettings.Default, bad.Sanitized());
    }

    [Fact]
    public void Sanitized_OutOfRange_Clamped()
    {
        UixCinematicHudSettings low = new UixCinematicHudSettings
        {
            IdleDelaySeconds = 0.1f, FadeInSeconds = -1f, FadeOutSeconds = -0.5f, HealthCriticalFraction = -1f, SatietyCriticalFraction = -0.1f,
            HealthEpsilonFraction = -1f, SatietyEpsilonFraction = -1f, OxygenEpsilonFraction = -1f,
        }.Sanitized();
        Assert.Equal(UixCinematicHudSettings.MinIdleDelaySeconds, low.IdleDelaySeconds);
        Assert.Equal(0f, low.FadeInSeconds);
        Assert.Equal(0f, low.FadeOutSeconds);
        Assert.Equal(0f, low.HealthCriticalFraction);
        Assert.Equal(0f, low.SatietyCriticalFraction);
        Assert.Equal(0f, low.HealthEpsilonFraction);
        Assert.Equal(0f, low.SatietyEpsilonFraction);
        Assert.Equal(0f, low.OxygenEpsilonFraction);

        UixCinematicHudSettings high = new UixCinematicHudSettings
        {
            IdleDelaySeconds = 1e6f, FadeInSeconds = 11f, FadeOutSeconds = 100f, HealthCriticalFraction = 2f, SatietyCriticalFraction = 1.5f,
            HealthEpsilonFraction = 2f, SatietyEpsilonFraction = 2f, OxygenEpsilonFraction = 2f,
        }.Sanitized();
        Assert.Equal(UixCinematicHudSettings.MaxIdleDelaySeconds, high.IdleDelaySeconds);
        Assert.Equal(UixCinematicHudSettings.MaxFadeSeconds, high.FadeInSeconds);
        Assert.Equal(UixCinematicHudSettings.MaxFadeSeconds, high.FadeOutSeconds);
        Assert.Equal(1f, high.HealthCriticalFraction);
        Assert.Equal(1f, high.SatietyCriticalFraction);
        Assert.Equal(1f, high.HealthEpsilonFraction);
        Assert.Equal(1f, high.SatietyEpsilonFraction);
        Assert.Equal(1f, high.OxygenEpsilonFraction);
    }

    [Fact]
    public void Sanitized_InRange_Unchanged()
    {
        var s = new UixCinematicHudSettings
        {
            IdleDelaySeconds = 12f, FadeInSeconds = 0.3f, FadeOutSeconds = 1.2f, HealthCriticalFraction = 0.5f, SatietyCriticalFraction = 0.1f,
            HealthEpsilonFraction = 0.02f, SatietyEpsilonFraction = 0.1f, OxygenEpsilonFraction = 0.1f,
        };
        Assert.Equal(s, s.Sanitized());
    }

    [Fact]
    public void WithMotion_True_SameInstance_False_ZeroFades_KeepsIdle()
    {
        var s = UixCinematicHudSettings.Default with { IdleDelaySeconds = 7f };
        Assert.Same(s, s.WithMotion(true));
        UixCinematicHudSettings off = s.WithMotion(false);
        Assert.Equal(0f, off.FadeInSeconds);
        Assert.Equal(0f, off.FadeOutSeconds);
        Assert.Equal(7f, off.IdleDelaySeconds);
        Assert.Equal(s with { FadeInSeconds = 0f, FadeOutSeconds = 0f }, off);
        Assert.Same(off, off.WithMotion(false)); // already snapping
    }

    // ---------- Rules ----------

    [Theory]
    [InlineData(5f, 10f, 0.5f)]
    [InlineData(10f, 10f, 1f)]
    [InlineData(15f, 10f, 1f)]
    [InlineData(-1f, 10f, 0f)]
    [InlineData(0f, 10f, 0f)]
    public void Fraction_Clamped(float value, float max, float expected)
    {
        Assert.Equal(expected, UixHudFadeRules.Fraction(value, max));
    }

    [Theory]
    [InlineData(5f, 0f)]
    [InlineData(5f, -1f)]
    [InlineData(float.NaN, 10f)]
    [InlineData(5f, float.NaN)]
    [InlineData(float.PositiveInfinity, 10f)]
    [InlineData(5f, float.PositiveInfinity)]
    public void Fraction_NotPresentOrNonFinite_Null(float value, float max)
    {
        Assert.Null(UixHudFadeRules.Fraction(value, max));
    }

    [Fact]
    public void IsCritical_StrictlyBelow()
    {
        Assert.True(UixHudFadeRules.IsCritical(0.29f, 0.3f));
        Assert.True(UixHudFadeRules.IsCritical(0f, 0.3f));
        Assert.False(UixHudFadeRules.IsCritical(0.3f, 0.3f));
        Assert.False(UixHudFadeRules.IsCritical(0.31f, 0.3f));
        Assert.False(UixHudFadeRules.IsCritical(null, 0.3f));
        Assert.False(UixHudFadeRules.IsCritical(0f, 0f)); // threshold 0 never holds
        Assert.True(UixHudFadeRules.IsCritical(0.99f, 1f));
    }

    [Fact]
    public void ChangedBeyond_ValuesAndNulls()
    {
        Assert.False(UixHudFadeRules.ChangedBeyond(null, null, 0.01f));
        Assert.True(UixHudFadeRules.ChangedBeyond(null, 0.5f, 0.01f));
        Assert.True(UixHudFadeRules.ChangedBeyond(0.5f, null, 0.01f));
        Assert.True(UixHudFadeRules.ChangedBeyond(null, 0f, 1f)); // appearing counts even with a huge epsilon
        Assert.False(UixHudFadeRules.ChangedBeyond(0.5f, 0.5f, 0f));
        Assert.True(UixHudFadeRules.ChangedBeyond(0.5f, 0.52f, 0.01f));
        Assert.True(UixHudFadeRules.ChangedBeyond(0.52f, 0.5f, 0.01f));
        Assert.False(UixHudFadeRules.ChangedBeyond(0.5f, 0.505f, 0.01f));
        Assert.False(UixHudFadeRules.ChangedBeyond(0.505f, 0.5f, 0.01f));
        Assert.True(UixHudFadeRules.ChangedBeyond(0.5f, 0.5001f, 0f));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(1f, 1f)]
    [InlineData(0.5f, 0.5f)]
    [InlineData(0.25f, 0.15625f)]
    [InlineData(0.75f, 0.84375f)]
    [InlineData(-1f, 0f)]
    [InlineData(2f, 1f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 1f)]
    [InlineData(float.NegativeInfinity, 0f)]
    public void Ease_Smoothstep(float progress, float expected)
    {
        AssertNear(expected, UixHudFadeRules.Ease(progress));
    }

    [Fact]
    public void Ease_MonotonicAndSymmetric()
    {
        float previous = -1f;
        for (int i = 0; i <= 100; i++)
        {
            float p = i / 100f;
            float e = UixHudFadeRules.Ease(p);
            Assert.True(e >= previous, $"not monotonic at {p}");
            AssertNear(1f, e + UixHudFadeRules.Ease(1f - p), 1e-5f, $"symmetry at {p}");
            previous = e;
        }
    }

    [Fact]
    public void Step_MovesLinearlyAndClamps()
    {
        AssertNear(0.5f, UixHudFadeRules.Step(0f, true, 0.075f, 0.15f, 0.6f));
        AssertNear(1f, UixHudFadeRules.Step(0.9f, true, 1f, 0.15f, 0.6f));
        AssertNear(0.5f, UixHudFadeRules.Step(1f, false, 0.3f, 0.15f, 0.6f));
        AssertNear(0f, UixHudFadeRules.Step(0.1f, false, 1f, 0.15f, 0.6f));
        AssertNear(1f, UixHudFadeRules.Step(5f, true, 0f, 0.15f, 0.6f)); // out-of-range progress clamped
        AssertNear(0f, UixHudFadeRules.Step(-5f, false, 0f, 0.15f, 0.6f));
        AssertNear(0.5f, UixHudFadeRules.Step(float.NaN, true, 0.075f, 0.15f, 0.6f)); // NaN progress = 0
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void Step_NonPositiveDuration_Snaps(float duration)
    {
        Assert.Equal(1f, UixHudFadeRules.Step(0f, true, 0f, duration, 0.6f));
        Assert.Equal(1f, UixHudFadeRules.Step(0.2f, true, float.NaN, duration, 0.6f));
        Assert.Equal(0f, UixHudFadeRules.Step(1f, false, 0f, 0.15f, duration));
        Assert.Equal(0f, UixHudFadeRules.Step(0.7f, false, -1f, 0.15f, duration));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-0.1f)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void Step_BadDelta_DoesNotMove(float dt)
    {
        Assert.Equal(0.4f, UixHudFadeRules.Step(0.4f, true, dt, 0.15f, 0.6f));
        Assert.Equal(0.4f, UixHudFadeRules.Step(0.4f, false, dt, 0.15f, 0.6f));
    }

    // ---------- Track ----------

    [Fact]
    public void Track_StartState_AndReset()
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Hotbar);
        Assert.Equal(UixHudFadeElement.Hotbar, t.Element);
        Assert.Equal(1f, t.Progress);
        Assert.Equal(1f, t.Alpha);
        Assert.Equal(0f, t.IdleSeconds);
        Assert.Equal(UixHudFadeHold.None, t.HeldBy);
        Assert.False(t.IsHeld);
        Assert.True(t.IsShown);
        Assert.False(t.IsHidden);

        for (int i = 0; i < 600; i++)
        {
            t.Advance(Dt, UixCinematicHudSettings.Default);
        }
        t.SetHolds(UixHudFadeHold.Peek);
        Assert.True(t.IsHidden);
        t.Reset();
        Assert.Equal(1f, t.Progress);
        Assert.Equal(0f, t.IdleSeconds);
        Assert.False(t.IsHeld);
    }

    [Fact]
    public void Track_Advance_NullSettings_Throws()
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Vitals);
        Assert.Throws<ArgumentNullException>(() => t.Advance(Dt, null!));
    }

    [Fact]
    public void Track_IdleSeconds_CappedAndBadDeltaIgnored()
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Vitals);
        t.Advance(float.NaN, UixCinematicHudSettings.Default);
        t.Advance(-3f, UixCinematicHudSettings.Default);
        Assert.Equal(0f, t.IdleSeconds);
        t.Advance(float.MaxValue, UixCinematicHudSettings.Default);
        t.Advance(float.MaxValue, UixCinematicHudSettings.Default);
        Assert.Equal(UixHudFadeTrack.MaxIdleSeconds, t.IdleSeconds);
        t.Wake();
        Assert.Equal(0f, t.IdleSeconds);
    }

    [Fact]
    public void Track_WantsVisible_HeldOrBelowDelay()
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Vitals);
        Assert.True(t.WantsVisible(4f));
        Assert.False(t.WantsVisible(0f));
        t.SetHolds(UixHudFadeHold.Cursor);
        Assert.True(t.WantsVisible(0f));
    }

    // ---------- Fade timing ----------

    [Fact]
    public void FadeOut_AlphaOneThroughIdleDelay_ThenZeroAfterFadeOut()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());

        Run(fade, 3.9f);
        foreach (UixHudFadeElement e in new[] { UixHudFadeElement.Vitals, UixHudFadeElement.Hotbar })
        {
            Assert.Equal(1f, fade.AlphaOf(e));
            Assert.True(fade.Track(e).IsShown);
        }

        Run(fade, 0.4f); // t = 4.3 s: about halfway through the 0.6 s fade out
        foreach (UixHudFadeElement e in new[] { UixHudFadeElement.Vitals, UixHudFadeElement.Hotbar })
        {
            float a = fade.AlphaOf(e);
            Assert.InRange(a, 0.3f, 0.7f);
        }

        Run(fade, 0.25f); // t = 4.55 s: almost gone, not yet
        Assert.InRange(fade.AlphaOf(UixHudFadeElement.Vitals), 1e-6f, 0.1f);
        Assert.False(fade.Vitals.IsHidden);

        Run(fade, 0.1f); // t = 4.65 s
        Assert.Equal(0f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(0f, fade.AlphaOf(UixHudFadeElement.Hotbar));
        Assert.True(fade.Vitals.IsHidden);
        Assert.True(fade.Hotbar.IsHidden);
    }

    [Fact]
    public void FadeOut_AlphaDecreasesMonotonically()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Run(fade, 3.95f);
        float previous = fade.AlphaOf(UixHudFadeElement.Vitals);
        for (int i = 0; i < 80; i++)
        {
            fade.Advance(Dt);
            float a = fade.AlphaOf(UixHudFadeElement.Vitals);
            Assert.True(a <= previous, $"step {i}: {a} > {previous}");
            previous = a;
        }
        Assert.Equal(0f, previous);
    }

    [Fact]
    public void FadeIn_BackToOneAbout150msAfterWake()
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy());
        fade.Wake(UixHudFadeElement.Vitals);
        Assert.Equal(0f, fade.Vitals.IdleSeconds);

        Run(fade, 0.07f);
        Assert.InRange(fade.AlphaOf(UixHudFadeElement.Vitals), 0.2f, 0.8f);
        Assert.Equal(0f, fade.AlphaOf(UixHudFadeElement.Hotbar)); // Wake(Vitals) wakes the vitals only

        Run(fade, 0.1f); // 0.17 s after the wake
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.True(fade.Vitals.IsShown);
        Assert.True(fade.Hotbar.IsHidden);

        // And it fades out again after another idle delay.
        Run(fade, 3.7f);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Run(fade, 0.95f);
        Assert.True(fade.Vitals.IsHidden);
    }

    [Fact]
    public void WakeAll_FadesBothBackIn()
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy());
        fade.WakeAll();
        Run(fade, 0.2f);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Hotbar));
    }

    [Fact]
    public void WakeDuringFadeOut_ReversesWithoutJump()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Run(fade, 4.3f);
        float before = fade.AlphaOf(UixHudFadeElement.Hotbar);
        Assert.InRange(before, 0.1f, 0.9f);
        fade.Wake(UixHudFadeElement.Hotbar);
        fade.Advance(Dt);
        float after = fade.AlphaOf(UixHudFadeElement.Hotbar);
        Assert.True(after >= before && after - before < 0.15f, $"{before} -> {after}");
        Run(fade, 0.15f);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Hotbar));
    }

    [Fact]
    public void CustomIdleDelay_IsUsed()
    {
        var fade = new UixCinematicHudFade(UixCinematicHudSettings.Default with { IdleDelaySeconds = 1f });
        fade.Observe(Healthy());
        Run(fade, 0.9f);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Run(fade, 0.8f);
        Assert.True(fade.Vitals.IsHidden);
    }

    // ---------- Motion off ----------

    [Fact]
    public void WithMotionFalse_SnapsOutAndIn()
    {
        var fade = new UixCinematicHudFade(UixCinematicHudSettings.Default.WithMotion(false));
        fade.Observe(Healthy());
        Run(fade, 3.9f);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Run(fade, 0.15f); // past 4 s: one frame later it is gone
        Assert.Equal(0f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(0f, fade.AlphaOf(UixHudFadeElement.Hotbar));

        fade.WakeAll();
        fade.Advance(Dt);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Hotbar));
    }

    [Fact]
    public void SettingsSetter_Sanitizes_AndAppliesToRunningFade()
    {
        var fade = new UixCinematicHudFade();
        fade.Settings = new UixCinematicHudSettings { IdleDelaySeconds = float.NaN, FadeOutSeconds = -1f };
        Assert.Equal(UixCinematicHudSettings.DefaultIdleDelaySeconds, fade.Settings.IdleDelaySeconds);
        Assert.Equal(0f, fade.Settings.FadeOutSeconds);
        fade.Settings = null!;
        Assert.Equal(UixCinematicHudSettings.Default, fade.Settings);

        fade.Observe(Healthy());
        Run(fade, 3f);
        fade.Settings = fade.Settings.WithMotion(false);
        Run(fade, 1.05f);
        Assert.True(fade.Vitals.IsHidden);
    }

    [Fact]
    public void Constructor_SanitizesSettings()
    {
        var fade = new UixCinematicHudFade(new UixCinematicHudSettings { IdleDelaySeconds = 0f, HealthCriticalFraction = 5f });
        Assert.Equal(UixCinematicHudSettings.MinIdleDelaySeconds, fade.Settings.IdleDelaySeconds);
        Assert.Equal(1f, fade.Settings.HealthCriticalFraction);
        Assert.Equal(UixCinematicHudSettings.Default, new UixCinematicHudFade().Settings);
    }

    // ---------- First observation and Reset ----------

    [Fact]
    public void FirstObservation_WakesBoth_OnlyThatTrigger()
    {
        var fade = new UixCinematicHudFade();
        Run(fade, 6f); // no observation yet: nothing holds, both fade out
        Assert.True(fade.Vitals.IsHidden);
        Assert.True(fade.Hotbar.IsHidden);

        UixHudFadeTrigger t = fade.Observe(Healthy(health: 3f, slot: 4, version: 9));
        Assert.Equal(UixHudFadeTrigger.FirstObservation, t);
        Assert.Equal(t, fade.LastTriggers);
        Assert.Equal(0f, fade.Vitals.IdleSeconds);
        Assert.Equal(0f, fade.Hotbar.IdleSeconds);
        Run(fade, 0.2f);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Hotbar));

        // The same sample again fires nothing (it became the baseline).
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(health: 3f, slot: 4, version: 9)));
        Assert.Equal(UixHudFadeTrigger.None, fade.LastTriggers);
    }

    [Fact]
    public void Reset_NextObservationIsFirstAgain_TracksShown()
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy());
        fade.Observe(Healthy(slot: 2));
        Assert.Equal(UixHudFadeTrigger.HotbarSlot, fade.LastTriggers);
        fade.Reset();
        Assert.Equal(UixHudFadeTrigger.None, fade.LastTriggers);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Hotbar));
        Assert.False(fade.Vitals.IsHeld);
        Assert.Equal(UixHudFadeTrigger.FirstObservation, fade.Observe(Healthy(slot: 7)));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(slot: 7)));
    }

    [Fact]
    public void Track_ByElement_AndInvalidElementThrows()
    {
        var fade = new UixCinematicHudFade();
        Assert.Same(fade.Vitals, fade.Track(UixHudFadeElement.Vitals));
        Assert.Same(fade.Hotbar, fade.Track(UixHudFadeElement.Hotbar));
        Assert.Equal(UixHudFadeElement.Vitals, fade.Vitals.Element);
        Assert.Equal(UixHudFadeElement.Hotbar, fade.Hotbar.Element);
        Assert.Throws<ArgumentOutOfRangeException>(() => fade.Track((UixHudFadeElement)42));
        Assert.Throws<ArgumentOutOfRangeException>(() => fade.AlphaOf((UixHudFadeElement)42));
        Assert.Throws<ArgumentOutOfRangeException>(() => fade.Wake((UixHudFadeElement)(-1)));
        // The chat is driven by UixChatFade, not by this machine.
        Assert.Throws<ArgumentOutOfRangeException>(() => fade.Track(UixHudFadeElement.Chat));
        Assert.Throws<ArgumentOutOfRangeException>(() => fade.AlphaOf(UixHudFadeElement.Chat));
        Assert.Throws<ArgumentOutOfRangeException>(() => fade.Wake(UixHudFadeElement.Chat));
    }

    // ---------- Holds ----------

    public static IEnumerable<object[]> HoldCases() => new[]
    {
        // signals, hold, holds Vitals, holds Hotbar
        new object[] { Healthy(dialog: true), UixHudFadeHold.Dialog, true, true },
        new object[] { Healthy(peek: true), UixHudFadeHold.Peek, true, true },
        new object[] { Healthy(cursor: true), UixHudFadeHold.Cursor, true, true },
        new object[] { Healthy(health: 5f), UixHudFadeHold.HealthCritical, true, false },
        new object[] { Healthy(satiety: 200f), UixHudFadeHold.SatietyCritical, true, false },
    };

    [Theory]
    [MemberData(nameof(HoldCases))]
    public void Hold_KeepsAlphaOneAndIdleZero_OnlyOnItsElement(UixHudSignals signals, UixHudFadeHold hold, bool vitals, bool hotbar)
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(signals);
        Assert.Equal(vitals ? hold : UixHudFadeHold.None, fade.Vitals.HeldBy);
        Assert.Equal(hotbar ? hold : UixHudFadeHold.None, fade.Hotbar.HeldBy);

        for (int i = 0; i < 20; i++)
        {
            Run(fade, 0.5f);
            fade.Observe(signals); // the caller samples every interval; the holds stay
        }

        Assert.Equal(vitals ? 1f : 0f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(hotbar ? 1f : 0f, fade.AlphaOf(UixHudFadeElement.Hotbar));
        if (vitals)
        {
            Assert.Equal(0f, fade.Vitals.IdleSeconds);
            Assert.True(fade.Vitals.IsHeld);
        }
        if (hotbar)
        {
            Assert.Equal(0f, fade.Hotbar.IdleSeconds);
            Assert.True(fade.Hotbar.IsHeld);
        }
    }

    [Theory]
    [MemberData(nameof(HoldCases))]
    public void Hold_OnHiddenTrack_FadesItIn_ReleaseStartsIdleFromZero(UixHudSignals signals, UixHudFadeHold hold, bool vitals, bool hotbar)
    {
        _ = hold;
        UixCinematicHudFade fade = HiddenAfter(Healthy());
        fade.Observe(signals);
        Run(fade, 0.2f);
        Assert.Equal(vitals ? 1f : 0f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(hotbar ? 1f : 0f, fade.AlphaOf(UixHudFadeElement.Hotbar));

        // Release (back to the healthy sample; the critical value change itself also wakes, which is fine): visible for the idle delay.
        fade.Observe(Healthy());
        Assert.False(fade.Vitals.IsHeld);
        Assert.False(fade.Hotbar.IsHeld);
        Run(fade, 3.9f);
        if (vitals)
        {
            Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        }
        if (hotbar)
        {
            Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Hotbar));
        }
        Run(fade, 0.8f);
        Assert.True(fade.Vitals.IsHidden);
        Assert.True(fade.Hotbar.IsHidden);
    }

    [Fact]
    public void Holds_Combine()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy(health: 2f, satiety: 10f, dialog: true, peek: true, cursor: true));
        Assert.Equal(UixHudFadeHold.Dialog | UixHudFadeHold.Peek | UixHudFadeHold.Cursor | UixHudFadeHold.HealthCritical
            | UixHudFadeHold.SatietyCritical, fade.Vitals.HeldBy);
        Assert.Equal(UixHudFadeHold.Dialog | UixHudFadeHold.Peek | UixHudFadeHold.Cursor, fade.Hotbar.HeldBy);
    }

    [Fact]
    public void Critical_StrictlyBelowThreshold_AndAbsentValuesNeverCritical()
    {
        var fade = new UixCinematicHudFade();
        // Exactly at the thresholds: 6/20 = 0.30, 300/1500 = 0.20.
        fade.Observe(Healthy(health: 6f, satiety: 300f));
        Assert.Equal(UixHudFadeHold.None, fade.Vitals.HeldBy);
        Assert.Equal(UixHudFadeHold.None, fade.Hotbar.HeldBy);

        fade.Observe(Healthy(health: 5.9f, satiety: 299f));
        Assert.Equal(UixHudFadeHold.HealthCritical | UixHudFadeHold.SatietyCritical, fade.Vitals.HeldBy);
        Assert.Equal(UixHudFadeHold.None, fade.Hotbar.HeldBy); // vitals criticals never hold the hotbar

        // No health / hunger tree: never critical.
        fade.Observe(Healthy(health: 0f, maxHealth: 0f, satiety: 0f, maxSatiety: 0f));
        Assert.Equal(UixHudFadeHold.None, fade.Vitals.HeldBy);
        Assert.Equal(UixHudFadeHold.None, fade.Hotbar.HeldBy);
    }

    [Fact]
    public void Critical_UsesConfiguredThresholds()
    {
        var fade = new UixCinematicHudFade(UixCinematicHudSettings.Default with
        {
            HealthCriticalFraction = 0.6f, SatietyCriticalFraction = 0f,
        });
        fade.Observe(Healthy(health: 11f, satiety: 0f));
        Assert.Equal(UixHudFadeHold.HealthCritical, fade.Vitals.HeldBy); // satiety 0 is not below 0
        Assert.Equal(UixHudFadeHold.None, fade.Hotbar.HeldBy);
    }

    [Fact]
    public void Holds_DoNotCountAsTriggers()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(dialog: true, peek: true, cursor: true)));
    }

    // ---------- Per-element triggers ----------

    public static IEnumerable<object[]> TriggerCases() => new[]
    {
        // changed sample, expected trigger, wakes Vitals, wakes Hotbar
        new object[] { Healthy(health: 15f), UixHudFadeTrigger.Health, true, false },
        new object[] { Healthy(health: 19.9f), UixHudFadeTrigger.None, false, false }, // 0.5 % < 1 % epsilon
        new object[] { Healthy(satiety: 1000f), UixHudFadeTrigger.Satiety, true, false },
        new object[] { Healthy(satiety: 1150f), UixHudFadeTrigger.None, false, false }, // same segment (11), 3.3 % < 10 % guard
        new object[] { Healthy(oxygen: 0.5f), UixHudFadeTrigger.Oxygen, true, false },
        new object[] { Healthy(oxygen: 0.97f), UixHudFadeTrigger.None, false, false }, // 3 % < 5 % epsilon
        // A hotbar wake is one-way: it wakes the vitals too (WakeHotbar).
        new object[] { Healthy(slot: 3), UixHudFadeTrigger.HotbarSlot, true, true },
        new object[] { Healthy(version: 1), UixHudFadeTrigger.HotbarContents, true, true },
        new object[] { Healthy(version: -1), UixHudFadeTrigger.HotbarContents, true, true },
        new object[] { Healthy(health: 10f, slot: 1), UixHudFadeTrigger.Health | UixHudFadeTrigger.HotbarSlot, true, true },
    };

    [Theory]
    [MemberData(nameof(TriggerCases))]
    public void Trigger_WakesItsElements(UixHudSignals changed, UixHudFadeTrigger expected, bool vitals, bool hotbar)
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy());
        UixHudFadeTrigger t = fade.Observe(changed);
        Assert.Equal(expected, t);
        Assert.Equal(expected, fade.LastTriggers);
        Run(fade, 0.2f);
        Assert.Equal(vitals ? 1f : 0f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(hotbar ? 1f : 0f, fade.AlphaOf(UixHudFadeElement.Hotbar));
    }

    [Fact]
    public void HealthChange_WakesVitals_NotHotbar_WhileBothVisible()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Run(fade, 3f);
        fade.Observe(Healthy(health: 18f));
        Assert.Equal(0f, fade.Vitals.IdleSeconds);
        AssertNear(3f, fade.Hotbar.IdleSeconds, 0.05f);
        Run(fade, 1.7f); // the hotbar is past its delay, the vitals are not
        Assert.True(fade.Hotbar.IsHidden);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
    }

    [Fact]
    public void SlotSwitch_WakesHotbarAndVitals_WhileBothVisible()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Run(fade, 3f);
        fade.Observe(Healthy(slot: 5));
        Assert.Equal(0f, fade.Hotbar.IdleSeconds);
        Assert.Equal(0f, fade.Vitals.IdleSeconds);
        Run(fade, 1.7f);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Hotbar));
    }

    // ---------- One-way wake: a hotbar wake wakes the vitals, never the reverse ----------

    public static IEnumerable<object[]> HotbarWakeSamples() => new[]
    {
        new object[] { Healthy(slot: 3), UixHudFadeTrigger.HotbarSlot },
        new object[] { Healthy(version: 1), UixHudFadeTrigger.HotbarContents },
        new object[] { Healthy(slot: 2, version: 4), UixHudFadeTrigger.HotbarSlot | UixHudFadeTrigger.HotbarContents },
    };

    [Theory]
    [MemberData(nameof(HotbarWakeSamples))]
    public void HotbarTrigger_ResetsBothIdleTimers_BothHideTogether(UixHudSignals changed, UixHudFadeTrigger expected)
    {
        // Desynchronised idle timers first: the vitals were woken 2 s after the hotbar.
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Run(fade, 2f);
        fade.Observe(Healthy(health: 15f));
        Run(fade, 1f);
        AssertNear(3f, fade.Hotbar.IdleSeconds, 0.05f, "hotbar idle before");
        AssertNear(1f, fade.Vitals.IdleSeconds, 0.05f, "vitals idle before");

        Assert.Equal(expected, fade.Observe(changed with { Vitals = new UixHudVitals(15f, 20f, 1200f, 1500f, 1f, 1f) }));
        Assert.Equal(0f, fade.Hotbar.IdleSeconds);
        Assert.Equal(0f, fade.Vitals.IdleSeconds);

        // No further triggers: in lockstep frame by frame, both hidden on the same frame.
        bool hiddenSeen = false;
        for (int i = 0; i < 500; i++)
        {
            fade.Advance(Dt);
            Assert.Equal(fade.Hotbar.IdleSeconds, fade.Vitals.IdleSeconds);
            Assert.Equal(fade.Hotbar.Progress, fade.Vitals.Progress);
            Assert.Equal(fade.Hotbar.IsHidden, fade.Vitals.IsHidden);
            hiddenSeen |= fade.Hotbar.IsHidden;
        }
        Assert.True(hiddenSeen);
    }

    [Theory]
    [MemberData(nameof(HotbarWakeSamples))]
    public void HotbarTrigger_OnHiddenHud_FadesBothIn(UixHudSignals changed, UixHudFadeTrigger expected)
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy());
        Assert.Equal(expected, fade.Observe(changed));
        Assert.Equal(0f, fade.Hotbar.IdleSeconds);
        Assert.Equal(0f, fade.Vitals.IdleSeconds);
        Run(fade, 0.2f);
        Assert.True(fade.Hotbar.IsShown);
        Assert.True(fade.Vitals.IsShown);
        Run(fade, 4.6f);
        Assert.True(fade.Hotbar.IsHidden);
        Assert.True(fade.Vitals.IsHidden);
    }

    public static IEnumerable<object[]> VitalsOnlySamples() => new[]
    {
        new object[] { Healthy(health: 15f), UixHudFadeTrigger.Health },
        new object[] { Healthy(satiety: 1000f), UixHudFadeTrigger.Satiety },
        new object[] { Healthy(oxygen: 0.5f), UixHudFadeTrigger.Oxygen },
    };

    [Theory]
    [MemberData(nameof(VitalsOnlySamples))]
    public void VitalsTrigger_WakesOnlyVitals_HotbarIdleKeepsRunning(UixHudSignals changed, UixHudFadeTrigger expected)
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Run(fade, 3f);
        Assert.Equal(expected, fade.Observe(changed));
        Assert.Equal(0f, fade.Vitals.IdleSeconds);
        AssertNear(3f, fade.Hotbar.IdleSeconds, 0.05f, "hotbar idle not reset");
        Run(fade, 1f);
        AssertNear(4f, fade.Hotbar.IdleSeconds, 0.05f, "hotbar idle keeps running");
        Run(fade, 0.7f);
        Assert.True(fade.Hotbar.IsHidden);
        Assert.True(fade.Vitals.IsShown);
    }

    [Theory]
    [MemberData(nameof(VitalsOnlySamples))]
    public void VitalsTrigger_HiddenHotbarStaysHidden(UixHudSignals changed, UixHudFadeTrigger expected)
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy());
        float hotbarIdle = fade.Hotbar.IdleSeconds;
        Assert.Equal(expected, fade.Observe(changed));
        Assert.Equal(hotbarIdle, fade.Hotbar.IdleSeconds);
        Run(fade, 0.2f);
        Assert.True(fade.Vitals.IsShown);
        Assert.True(fade.Hotbar.IsHidden);
        Assert.Equal(UixCinematicHudSettings.HotbarSlideUnits, fade.HotbarSlide());
    }

    [Fact]
    public void WakeHotbarElement_And_WakeHotbar_ResetBothTracks()
    {
        foreach (Action<UixCinematicHudFade> wake in new Action<UixCinematicHudFade>[]
            { f => f.Wake(UixHudFadeElement.Hotbar), f => f.WakeHotbar() })
        {
            var fade = new UixCinematicHudFade();
            fade.Observe(Healthy());
            Run(fade, 3f);
            wake(fade);
            Assert.Equal(0f, fade.Hotbar.IdleSeconds);
            Assert.Equal(0f, fade.Vitals.IdleSeconds);

            UixCinematicHudFade hidden = HiddenAfter(Healthy());
            wake(hidden);
            Assert.Equal(0f, hidden.Hotbar.IdleSeconds);
            Assert.Equal(0f, hidden.Vitals.IdleSeconds);
            Run(hidden, 0.2f);
            Assert.True(hidden.Hotbar.IsShown);
            Assert.True(hidden.Vitals.IsShown);
        }
    }

    [Fact]
    public void WakeVitalsElement_ResetsOnlyVitals()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Run(fade, 3f);
        fade.Wake(UixHudFadeElement.Vitals);
        Assert.Equal(0f, fade.Vitals.IdleSeconds);
        AssertNear(3f, fade.Hotbar.IdleSeconds, 0.05f, "hotbar idle not reset");

        UixCinematicHudFade hidden = HiddenAfter(Healthy());
        float hotbarIdle = hidden.Hotbar.IdleSeconds;
        hidden.Wake(UixHudFadeElement.Vitals);
        Assert.Equal(0f, hidden.Vitals.IdleSeconds);
        Assert.Equal(hotbarIdle, hidden.Hotbar.IdleSeconds);
        Run(hidden, 0.2f);
        Assert.True(hidden.Vitals.IsShown);
        Assert.True(hidden.Hotbar.IsHidden);
    }

    [Fact]
    public void HotbarWake_WithCriticalHealth_VitalsStayHeldAndVisible()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy(health: 2f));
        Assert.True(fade.Vitals.HeldBy.HasFlag(UixHudFadeHold.HealthCritical));
        Run(fade, 6f);
        Assert.True(fade.Hotbar.IsHidden);
        Assert.True(fade.Vitals.IsShown);

        // Observed hotbar wake (slot switch) while critical.
        fade.Observe(Healthy(health: 2f, slot: 4));
        Assert.True(fade.Vitals.HeldBy.HasFlag(UixHudFadeHold.HealthCritical));
        Assert.Equal(UixHudFadeHold.None, fade.Hotbar.HeldBy);

        // Manual hotbar wakes too.
        fade.Wake(UixHudFadeElement.Hotbar);
        fade.WakeHotbar();
        Assert.True(fade.Vitals.HeldBy.HasFlag(UixHudFadeHold.HealthCritical));

        // Well past the idle delay: the hotbar fades out again, the held vitals stay fully visible with idle pinned at 0.
        for (int i = 0; i < 20; i++)
        {
            Run(fade, 0.5f);
            fade.Observe(Healthy(health: 2f, slot: 4));
            Assert.True(fade.Vitals.IsHeld);
            Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
            Assert.Equal(0f, fade.Vitals.IdleSeconds);
        }
        Assert.True(fade.Hotbar.IsHidden);
    }

    [Fact]
    public void SlotAndVersion_EachChangeFiresOnce()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Assert.Equal(UixHudFadeTrigger.HotbarSlot, fade.Observe(Healthy(slot: 1)));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(slot: 1)));
        Assert.Equal(UixHudFadeTrigger.HotbarSlot, fade.Observe(Healthy(slot: 0)));
        Assert.Equal(UixHudFadeTrigger.HotbarContents, fade.Observe(Healthy(version: 1)));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(version: 1)));
        Assert.Equal(UixHudFadeTrigger.HotbarContents, fade.Observe(Healthy(version: 2)));
    }

    // ---------- Drift ----------

    [Fact]
    public void HealthDrift_WakesInSteps_AgainstValueAtLastWake()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy(health: 1000f, maxHealth: 1000f));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(health: 995f, maxHealth: 1000f))); // 0.5 %
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(health: 992f, maxHealth: 1000f))); // 0.8 % cumulative
        Assert.Equal(UixHudFadeTrigger.Health, fade.Observe(Healthy(health: 988f, maxHealth: 1000f))); // 1.2 % cumulative
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(health: 984f, maxHealth: 1000f))); // 0.4 % since the wake
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(health: 980f, maxHealth: 1000f))); // 0.8 %
        Assert.Equal(UixHudFadeTrigger.Health, fade.Observe(Healthy(health: 977f, maxHealth: 1000f))); // 1.1 %
    }

    [Fact]
    public void SatietyDrift_SlowDrain_WakesOnlyAtTheSegmentLines()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy(satiety: 1500f));
        var wakesAt = new List<float>();
        for (float s = 1499f; s >= 1200f; s -= 1f)
        {
            if (fade.Observe(Healthy(satiety: s)) == UixHudFadeTrigger.Satiety)
            {
                wakesAt.Add(s);
            }
        }
        // 1-point steps, max 1500, lines every 100: one wake per line reached, the 10 % guard (150) never fires in between.
        Assert.Equal(new[] { 1400f, 1300f, 1200f }, wakesAt);
    }

    // ---------- Satiety segment lines ----------

    [Theory]
    [InlineData(100f, 100f, 0)] // exactly on a line counts as below it
    [InlineData(100.01f, 100f, 1)]
    [InlineData(1f, 100f, 0)]
    [InlineData(0f, 100f, -1)]
    [InlineData(-50f, 100f, -1)]
    [InlineData(-150f, 100f, -1)] // any finite value <= 0 clamps to -1 (never -2)
    [InlineData(-0.001f, 100f, -1)]
    [InlineData(1500f, 100f, 14)]
    [InlineData(1499f, 100f, 14)]
    [InlineData(1401f, 100f, 14)]
    [InlineData(1400f, 100f, 13)]
    [InlineData(1000f, 100f, 9)]
    [InlineData(1050f, 100f, 10)]
    [InlineData(1050f, 0f, 0)] // bad interval
    [InlineData(1050f, -100f, 0)]
    [InlineData(1050f, float.NaN, 0)]
    [InlineData(1050f, float.PositiveInfinity, 0)]
    [InlineData(float.NaN, 100f, 0)] // non-finite value
    [InlineData(float.PositiveInfinity, 100f, 0)]
    [InlineData(float.NegativeInfinity, 100f, 0)]
    public void LineSegment_Boundaries(float value, float interval, int expected)
    {
        Assert.Equal(expected, UixHudFadeRules.LineSegment(value, interval));
    }

    [Fact]
    public void CrossedLine_DirectionsSegmentsNullsAndBadInterval()
    {
        // Down and up across the 1000 line.
        Assert.True(UixHudFadeRules.CrossedLine(1050f, 1000f, 100f));
        Assert.True(UixHudFadeRules.CrossedLine(1000f, 1050f, 100f));
        Assert.True(UixHudFadeRules.CrossedLine(950f, 1010f, 100f));
        Assert.True(UixHudFadeRules.CrossedLine(1500f, 0f, 100f));
        // Staying within one segment (incl. reaching the line from below: still the same segment).
        Assert.False(UixHudFadeRules.CrossedLine(1050f, 1001f, 100f));
        Assert.False(UixHudFadeRules.CrossedLine(1500f, 1401f, 100f));
        Assert.False(UixHudFadeRules.CrossedLine(950f, 1000f, 100f));
        Assert.False(UixHudFadeRules.CrossedLine(1000f, 1000f, 100f));
        // Nulls.
        Assert.False(UixHudFadeRules.CrossedLine(null, null, 100f));
        Assert.True(UixHudFadeRules.CrossedLine(null, 500f, 100f));
        Assert.True(UixHudFadeRules.CrossedLine(500f, null, 100f));
        // A bad interval never crosses.
        foreach (float bad in new[] { 0f, -100f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
        {
            Assert.False(UixHudFadeRules.CrossedLine(1050f, 950f, bad), $"interval {bad}");
            Assert.False(UixHudFadeRules.CrossedLine(1500f, 0f, bad), $"interval {bad}");
        }
        // The bad-interval check comes before the null check: an appearing/disappearing value never crosses a bad interval.
        Assert.False(UixHudFadeRules.CrossedLine(null, 5f, 0f));
        Assert.False(UixHudFadeRules.CrossedLine(5f, null, float.NaN));
        Assert.False(UixHudFadeRules.CrossedLine(null, 5f, -1f));
        // With a valid interval: one side null crosses, both null does not.
        Assert.True(UixHudFadeRules.CrossedLine(null, 5f, 100f));
        Assert.False(UixHudFadeRules.CrossedLine(null, null, 100f));
    }

    [Fact]
    public void Satiety_SlowDrainFrom1050_WakesAt1000_ThenNotUntil900()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy(satiety: 1050f));
        var wakesAt = new List<float>();
        for (float s = 1049f; s >= 900f; s -= 1f)
        {
            UixHudFadeTrigger t = fade.Observe(Healthy(satiety: s));
            if (t != UixHudFadeTrigger.None)
            {
                Assert.Equal(UixHudFadeTrigger.Satiety, t);
                wakesAt.Add(s);
            }
        }
        Assert.Equal(new[] { 1000f, 900f }, wakesAt);
    }

    [Fact]
    public void Satiety_SlowDrainFrom1050_WakesHiddenVitalsAtTheLine()
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy(satiety: 1050f));
        for (float s = 1049f; s > 1000f; s -= 1f)
        {
            Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: s)));
        }
        Run(fade, 0.2f);
        Assert.True(fade.Vitals.IsHidden);
        Assert.Equal(UixHudFadeTrigger.Satiety, fade.Observe(Healthy(satiety: 1000f)));
        Run(fade, 0.2f);
        Assert.True(fade.Vitals.IsShown);
    }

    [Fact]
    public void Satiety_DrainFrom1500To1401_DoesNotWake()
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy(satiety: 1500f));
        for (float s = 1499f; s >= 1401f; s -= 1f)
        {
            Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: s)));
        }
        Run(fade, 0.2f);
        Assert.True(fade.Vitals.IsHidden);
        Assert.Equal(UixHudFadeTrigger.Satiety, fade.Observe(Healthy(satiety: 1400f)));
    }

    [Fact]
    public void Satiety_FirstDrainStepFrom1500_InOneJumpTo1401_DoesNotWake()
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy(satiety: 1500f));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: 1401f)));
    }

    [Fact]
    public void Satiety_EatingUpAcrossALine_Wakes()
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy(satiety: 950f));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: 990f))); // same segment, 2.7 %
        Assert.Equal(UixHudFadeTrigger.Satiety, fade.Observe(Healthy(satiety: 1010f)));
        Run(fade, 0.2f);
        Assert.True(fade.Vitals.IsShown);
        Assert.True(fade.Hotbar.IsHidden);
    }

    [Fact]
    public void Satiety_JumpBeyondGuard_WithoutCrossingALine_Wakes()
    {
        // With vanilla's max 1500 the 10 % guard (150) cannot fire without a line crossing; with max 500 it is 50 < one segment.
        UixCinematicHudFade fade = HiddenAfter(Healthy(satiety: 190f, maxSatiety: 500f));
        Assert.False(UixHudFadeRules.CrossedLine(190f, 130f, UixCinematicHudSettings.SatietyLineInterval));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: 145f, maxSatiety: 500f))); // 9 %
        Assert.Equal(UixHudFadeTrigger.Satiety, fade.Observe(Healthy(satiety: 130f, maxSatiety: 500f))); // 12 %
        Run(fade, 0.2f);
        Assert.True(fade.Vitals.IsShown);
    }

    [Fact]
    public void Satiety_ConfiguredGuardAtMax1500_FiresWithinASegment()
    {
        var fade = new UixCinematicHudFade(UixCinematicHudSettings.Default with { SatietyEpsilonFraction = 0.02f });
        fade.Observe(Healthy(satiety: 1490f));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: 1465f))); // 1.7 %, same segment
        Assert.Equal(UixHudFadeTrigger.Satiety, fade.Observe(Healthy(satiety: 1450f))); // 2.7 %, same segment
    }

    [Fact]
    public void Satiety_ReferenceMovesOnlyOnAWake()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy(satiety: 1050f));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: 1001f)));
        // Back up within the same segment: no wake, and the reference is still 1050 (segment 10), so 1000 crosses.
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: 1099f)));
        Assert.Equal(UixHudFadeTrigger.Satiety, fade.Observe(Healthy(satiety: 1000f)));
        // Now the reference is 1000 (segment 9): 1000 -> 901 stays.
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: 901f)));
    }

    [Fact]
    public void Satiety_RawValueClampedToMax_BeforeTheLines()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy(satiety: 1700f)); // clamps to 1500 (segment 14)
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: 1500f)));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: 1450f)));
        Assert.Equal(UixHudFadeTrigger.Satiety, fade.Observe(Healthy(satiety: 1400f)));
        // And below 0: clamps to 0 (segment -1); -50 is the same as 0.
        fade.Observe(Healthy(satiety: 0f));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: -50f)));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: -500f)));
    }

    [Fact]
    public void Satiety_AfterReset_FirstObservationIsTheNewBaseline()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy(satiety: 1050f));
        fade.Reset();
        Assert.Equal(UixHudFadeTrigger.FirstObservation, fade.Observe(Healthy(satiety: 950f)));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(satiety: 901f))); // same segment as 950, not 1050's
        Assert.Equal(UixHudFadeTrigger.Satiety, fade.Observe(Healthy(satiety: 900f)));
    }

    [Fact]
    public void Satiety_Wake_NeverWakesTheHotbar()
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy(satiety: 1050f));
        float hotbarIdle = fade.Hotbar.IdleSeconds;
        foreach (float s in new[] { 1000f, 900f, 1010f, 500f })
        {
            Assert.Equal(UixHudFadeTrigger.Satiety, fade.Observe(Healthy(satiety: s)));
            Assert.Equal(0f, fade.Vitals.IdleSeconds);
            Assert.True(fade.Hotbar.IdleSeconds >= hotbarIdle);
            hotbarIdle = fade.Hotbar.IdleSeconds;
            Run(fade, 0.2f);
            Assert.True(fade.Vitals.IsShown);
            Assert.True(fade.Hotbar.IsHidden);
            Assert.Equal(Slide, fade.HotbarSlide());
        }
    }

    [Fact]
    public void Drift_OscillationWithinEpsilon_NeverWakes()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy(oxygen: 0.5f));
        for (int i = 0; i < 50; i++)
        {
            Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(oxygen: i % 2 == 0 ? 0.53f : 0.47f)));
        }
    }

    [Fact]
    public void Drift_UntriggeredValueKeepsItsReference_WhenAnotherTriggerFires()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy(oxygen: 0.5f));
        Assert.Equal(UixHudFadeTrigger.HotbarSlot, fade.Observe(Healthy(oxygen: 0.53f, slot: 1)));
        Assert.Equal(UixHudFadeTrigger.Oxygen, fade.Observe(Healthy(oxygen: 0.56f, slot: 1))); // 6 % from 0.5
    }

    // ---------- Null <-> value ----------

    [Fact]
    public void Vitals_MaxAppearsOrDisappears_Trigger()
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy(health: 0f, maxHealth: 0f, oxygen: 0f, maxOxygen: 0f));
        Assert.Equal(UixHudFadeTrigger.Health, fade.Observe(Healthy(oxygen: 0f, maxOxygen: 0f)));
        Assert.Equal(UixHudFadeTrigger.Oxygen, fade.Observe(Healthy()));
        Assert.Equal(UixHudFadeTrigger.Satiety, fade.Observe(Healthy(satiety: 0f, maxSatiety: 0f)));
        Run(fade, 0.2f);
        Assert.Equal(1f, fade.AlphaOf(UixHudFadeElement.Vitals));
        Assert.Equal(0f, fade.AlphaOf(UixHudFadeElement.Hotbar));
    }

    [Fact]
    public void HealthOutOfRange_IsClampedBeforeComparing()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy(health: 20f));
        Assert.Equal(UixHudFadeTrigger.None, fade.Observe(Healthy(health: 30f))); // 1.5 clamps to 1: no change
        Assert.Equal(UixHudFadeHold.None, fade.Vitals.HeldBy);
        fade.Observe(Healthy(health: -3f));
        Assert.Equal(UixHudFadeHold.HealthCritical, fade.Vitals.HeldBy);
    }

    // ---------- Stability removed: never wakes or holds the hotbar ----------

    [Fact]
    public void EnumBitValues_Unchanged()
    {
        Assert.Equal(0, (int)UixHudFadeElement.Vitals);
        Assert.Equal(1, (int)UixHudFadeElement.Hotbar);
        Assert.Equal(2, (int)UixHudFadeElement.Chat);

        Assert.Equal(0, (int)UixHudFadeTrigger.None);
        Assert.Equal(1, (int)UixHudFadeTrigger.FirstObservation);
        Assert.Equal(2, (int)UixHudFadeTrigger.Health);
        Assert.Equal(4, (int)UixHudFadeTrigger.Satiety);
        Assert.Equal(8, (int)UixHudFadeTrigger.Oxygen);
        Assert.Equal(32, (int)UixHudFadeTrigger.HotbarSlot);
        Assert.Equal(64, (int)UixHudFadeTrigger.HotbarContents);

        Assert.Equal(0, (int)UixHudFadeHold.None);
        Assert.Equal(1, (int)UixHudFadeHold.Dialog);
        Assert.Equal(2, (int)UixHudFadeHold.Peek);
        Assert.Equal(4, (int)UixHudFadeHold.Cursor);
        Assert.Equal(8, (int)UixHudFadeHold.HealthCritical);
        Assert.Equal(16, (int)UixHudFadeHold.SatietyCritical);
    }

    [Fact]
    public void Stability_IsNoLongerAnInput_OrATriggerOrHold()
    {
        foreach (Type type in new[] { typeof(UixHudVitals), typeof(UixHudSignals), typeof(UixCinematicHudSettings) })
        {
            Assert.DoesNotContain(type.GetMembers(), m => m.Name.Contains("Stability", StringComparison.OrdinalIgnoreCase));
        }
        Assert.DoesNotContain(Enum.GetNames(typeof(UixHudFadeTrigger)), n => n.Contains("Stability", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(Enum.GetNames(typeof(UixHudFadeHold)), n => n.Contains("Stability", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(6, Assert.Single(typeof(UixHudVitals).GetConstructors(), c => c.GetParameters().Length > 0).GetParameters().Length);
    }

    [Fact]
    public void VitalsChanges_NeverWakeOrHoldTheHotbar()
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy());
        UixHudSignals[] samples =
        {
            Healthy(health: 2f), Healthy(health: 20f), Healthy(satiety: 10f), Healthy(oxygen: 0f), Healthy(oxygen: 1f),
            Healthy(health: 0f, maxHealth: 0f, satiety: 0f, maxSatiety: 0f, oxygen: 0f, maxOxygen: 0f), Healthy(),
        };
        foreach (UixHudSignals sample in samples)
        {
            fade.Observe(sample);
            Assert.Equal(UixHudFadeHold.None, fade.Hotbar.HeldBy);
            Assert.Equal(0, (int)(fade.LastTriggers & (UixHudFadeTrigger.HotbarSlot | UixHudFadeTrigger.HotbarContents)));
            Run(fade, 0.2f);
            Assert.True(fade.Hotbar.IsHidden);
            Assert.Equal(UixCinematicHudSettings.HotbarSlideUnits, fade.HotbarSlide());
        }
        Assert.True(fade.Vitals.IsShown); // the vitals did wake
    }

    // ---------- SlideOffset ----------

    [Theory]
    [InlineData(1f, 80f, 0f)]
    [InlineData(0f, 80f, 80f)]
    [InlineData(0.25f, 80f, 60f)]
    [InlineData(0.5f, 10f, 5f)]
    [InlineData(-1f, 80f, 80f)] // alpha clamped to 0
    [InlineData(2f, 80f, 0f)] // alpha clamped to 1
    [InlineData(float.PositiveInfinity, 80f, 0f)]
    [InlineData(float.NegativeInfinity, 80f, 80f)]
    [InlineData(float.NaN, 80f, 0f)] // NaN counts as shown
    [InlineData(0f, 0f, 0f)]
    [InlineData(0f, -80f, 0f)]
    [InlineData(0.5f, -1f, 0f)]
    [InlineData(0f, float.NaN, 0f)]
    [InlineData(0f, float.PositiveInfinity, 0f)]
    [InlineData(0f, float.NegativeInfinity, 0f)]
    [InlineData(float.NaN, float.NaN, 0f)]
    public void SlideOffset_EdgeCases(float alpha, float distance, float expected)
    {
        AssertNear(expected, UixHudFadeRules.SlideOffset(alpha, distance));
    }

    [Fact]
    public void SlideOffset_MonotonicInAlpha_WithinRange()
    {
        float previous = float.MaxValue;
        for (int i = 0; i <= 100; i++)
        {
            float s = UixHudFadeRules.SlideOffset(i / 100f, 80f);
            Assert.InRange(s, 0f, 80f);
            Assert.True(s <= previous, $"not monotonic at {i}");
            previous = s;
        }
    }

    // ---------- HotbarSlide ----------

    [Fact]
    public void HotbarSlideUnits_IsSlideDistanceAtDefaultPadding()
    {
        Assert.Equal(57f, UixCinematicHudSettings.HotbarSlideUnits);
        Assert.Equal(UixCinematicHudSettings.HotbarSlideUnits,
            UixCinematicHudSettings.HotbarSlideDistance(UixCinematicHudSettings.HotbarSlideBottomPaddingUnits));
        Assert.Equal(UixCinematicHudSettings.HotbarSlideUnits, UixCinematicHudSettings.HotbarSlideDistance(8f));
    }

    [Fact]
    public void SlideGeometry_Constants()
    {
        Assert.Equal(65f, UixCinematicHudSettings.GearCutLineAboveBottomUnits);
        Assert.Equal(UixHudPlacement.VanillaHotbarHeight - UixHudPlacement.VanillaHotbarShadeOffset,
            UixCinematicHudSettings.GearCutLineAboveBottomUnits);
        Assert.Equal(75f, UixCinematicHudSettings.VitalsBottomAboveBottomUnits);
        Assert.Equal(2f, UixCinematicHudSettings.HotbarSlideBottomPaddingStep);
        Assert.Equal(8f, UixCinematicHudSettings.HotbarSlideBottomPaddingUnits);
        Assert.Equal(100f, UixCinematicHudSettings.SatietyLineInterval);
    }

    [Theory]
    [InlineData(8f, 57f)]
    [InlineData(0f, 65f)]
    [InlineData(float.NaN, 57f)] // non-finite takes the default padding 8
    [InlineData(float.PositiveInfinity, 57f)]
    [InlineData(float.NegativeInfinity, 57f)]
    [InlineData(-5f, 65f)] // negative counts as 0
    [InlineData(100f, 0f)] // never below 0
    [InlineData(65f, 0f)]
    [InlineData(64f, 1f)]
    public void HotbarSlideDistance_Cases(float padding, float expected)
    {
        Assert.Equal(expected, UixCinematicHudSettings.HotbarSlideDistance(padding));
    }

    [Fact]
    public void HotbarSlide_FollowsHotbarAlpha_ZeroShown_FullHidden_MonotonicBothWays()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Assert.Equal(0f, fade.HotbarSlide());
        Run(fade, 3.9f);
        Assert.Equal(0f, fade.HotbarSlide());

        float previous = fade.HotbarSlide();
        for (int i = 0; i < 90; i++) // 3.9 s .. 4.8 s: through the whole fade out
        {
            fade.Advance(Dt);
            float slide = fade.HotbarSlide();
            Assert.True(slide >= previous, $"fade out step {i}: {slide} < {previous}");
            AssertNear(UixHudFadeRules.SlideOffset(fade.Hotbar.Alpha, Slide), slide, Eps, $"step {i}");
            AssertNear((1f - fade.Hotbar.Alpha) * Slide, slide, 1e-4f, $"step {i}");
            previous = slide;
        }
        Assert.True(fade.Hotbar.IsHidden);
        Assert.Equal(Slide, fade.HotbarSlide());
        Assert.Equal(40f, fade.HotbarSlide(40f));

        fade.Wake(UixHudFadeElement.Hotbar);
        for (int i = 0; i < 20; i++) // 0.2 s: through the whole fade in
        {
            fade.Advance(Dt);
            float slide = fade.HotbarSlide();
            Assert.True(slide <= previous, $"fade in step {i}: {slide} > {previous}");
            previous = slide;
        }
        Assert.Equal(0f, fade.HotbarSlide());
    }

    [Fact]
    public void HotbarSlide_MidFade_BetweenAndScalesWithDistance()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Run(fade, 4.3f);
        float slide = fade.HotbarSlide();
        Assert.InRange(slide, 0.1f * Slide, 0.9f * Slide);
        AssertNear(slide / 2f, fade.HotbarSlide(Slide / 2f), 1e-4f);
        AssertNear(slide * 3f, fade.HotbarSlide(Slide * 3f), 1e-3f);
        Assert.Equal(0f, fade.HotbarSlide(0f));
        Assert.Equal(0f, fade.HotbarSlide(-5f));
        Assert.Equal(0f, fade.HotbarSlide(float.NaN));
        Assert.Equal(0f, fade.HotbarSlide(float.PositiveInfinity));
    }

    [Fact]
    public void HotbarSlide_IgnoresTheVitalsTrack()
    {
        var fade = new UixCinematicHudFade();
        fade.Observe(Healthy());
        Run(fade, 3f);
        fade.Observe(Healthy(slot: 5)); // hotbar woken (and the vitals with it)
        Run(fade, 1.7f);
        fade.Vitals.HideNow(); // a hotbar wake can no longer leave the vitals hidden: force it
        Assert.True(fade.Vitals.IsHidden);
        Assert.True(fade.Hotbar.IsShown);
        Assert.Equal(0f, fade.HotbarSlide());

        UixCinematicHudFade other = HiddenAfter(Healthy());
        other.Observe(Healthy(health: 10f)); // vitals woken, hotbar not
        Run(other, 0.2f);
        Assert.True(other.Vitals.IsShown);
        Assert.Equal(Slide, other.HotbarSlide());
    }

    [Fact]
    public void HotbarSlide_WithMotionFalse_Snaps()
    {
        var fade = new UixCinematicHudFade(UixCinematicHudSettings.Default.WithMotion(false));
        fade.Observe(Healthy());
        Run(fade, 3.9f);
        Assert.Equal(0f, fade.HotbarSlide());
        Run(fade, 0.15f);
        Assert.Equal(Slide, fade.HotbarSlide());

        fade.Wake(UixHudFadeElement.Hotbar);
        fade.Advance(Dt);
        Assert.Equal(0f, fade.HotbarSlide());
    }

    [Fact]
    public void HotbarSlide_AfterReset_Zero()
    {
        UixCinematicHudFade fade = HiddenAfter(Healthy());
        Assert.Equal(Slide, fade.HotbarSlide());
        fade.Reset();
        Assert.Equal(0f, fade.HotbarSlide());
    }

    // ---------- Track Step / ShowNow / HideNow ----------

    [Fact]
    public void TrackStep_MovesProgressOnly_IgnoresIdleAndHolds()
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Chat);
        Assert.Equal(UixHudFadeElement.Chat, t.Element);
        t.SetHolds(UixHudFadeHold.Dialog);
        t.Step(false, 0.3f, UixCinematicHudSettings.Default); // held, yet Step fades: the caller decides
        AssertNear(0.5f, t.Progress);
        Assert.Equal(0f, t.IdleSeconds);
        Assert.Equal(UixHudFadeHold.Dialog, t.HeldBy);
        t.Step(false, 1f, UixCinematicHudSettings.Default);
        Assert.Equal(0f, t.Progress);
        Assert.True(t.IsHidden);
        t.Step(true, 0.075f, UixCinematicHudSettings.Default);
        AssertNear(0.5f, t.Progress);
        t.Step(true, 1f, UixCinematicHudSettings.Default);
        Assert.Equal(1f, t.Progress);
        Assert.True(t.IsShown);
        Assert.Equal(0f, t.IdleSeconds);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-1f)]
    [InlineData(0f)]
    [InlineData(float.PositiveInfinity)]
    public void TrackStep_BadDelta_DoesNotMove(float dt)
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Vitals);
        t.Step(false, 0.3f, UixCinematicHudSettings.Default);
        float before = t.Progress;
        t.Step(true, dt, UixCinematicHudSettings.Default);
        Assert.Equal(before, t.Progress);
        t.Step(false, dt, UixCinematicHudSettings.Default);
        Assert.Equal(before, t.Progress);
    }

    [Fact]
    public void TrackStep_MotionOff_Snaps_NullSettingsThrows()
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Hotbar);
        UixCinematicHudSettings off = UixCinematicHudSettings.Default.WithMotion(false);
        t.Step(false, 0f, off);
        Assert.Equal(0f, t.Progress);
        t.Step(true, 0f, off);
        Assert.Equal(1f, t.Progress);
        Assert.Throws<ArgumentNullException>(() => t.Step(true, Dt, null!));
    }

    [Fact]
    public void TrackShowNowHideNow_Jump_KeepIdleAndHolds()
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Vitals);
        t.Advance(1f, UixCinematicHudSettings.Default);
        t.SetHolds(UixHudFadeHold.Peek);
        t.HideNow();
        Assert.Equal(0f, t.Progress);
        Assert.Equal(0f, t.Alpha);
        Assert.True(t.IsHidden);
        Assert.Equal(1f, t.IdleSeconds);
        Assert.Equal(UixHudFadeHold.Peek, t.HeldBy);
        t.HideNow();
        Assert.Equal(0f, t.Progress);
        t.ShowNow();
        Assert.Equal(1f, t.Progress);
        Assert.Equal(1f, t.Alpha);
        Assert.True(t.IsShown);
        Assert.Equal(1f, t.IdleSeconds);
        Assert.Equal(UixHudFadeHold.Peek, t.HeldBy);
    }

    [Fact]
    public void TrackHideNow_ThenAdvance_FadesInFromZero()
    {
        var t = new UixHudFadeTrack(UixHudFadeElement.Vitals);
        t.HideNow();
        t.Advance(0.075f, UixCinematicHudSettings.Default); // idle 0.075 < 4 s: wants visible
        AssertNear(0.5f, t.Progress);
        t.Advance(0.1f, UixCinematicHudSettings.Default);
        Assert.Equal(1f, t.Progress);
    }

    // ---------- UixChatFade: static rules ----------

    [Fact]
    public void ChatFade_VanillaHideAfter_Is15s()
    {
        Assert.Equal(15f, UixChatFade.VanillaHideAfterSeconds);
    }

    [Theory]
    [InlineData(15f, 0.6f, 14.4f)]
    [InlineData(15f, 0f, 15f)]
    [InlineData(15f, 15f, 0f)]
    [InlineData(15f, 20f, 0f)] // at least 0
    [InlineData(0.5f, 0.6f, 0f)]
    [InlineData(0f, 0.6f, 0f)]
    [InlineData(-1f, 0.6f, 0f)]
    [InlineData(float.NaN, 0.6f, 0f)]
    [InlineData(float.PositiveInfinity, 0.6f, 0f)]
    [InlineData(float.NegativeInfinity, 0.6f, 0f)]
    [InlineData(15f, -1f, 15f)] // bad fade counts as 0
    [InlineData(15f, float.NaN, 15f)]
    [InlineData(15f, float.PositiveInfinity, 15f)]
    [InlineData(15f, float.NegativeInfinity, 15f)]
    [InlineData(float.NaN, float.NaN, 0f)]
    public void ChatFade_FadeOutStartSeconds(float hide, float fadeOut, float expected)
    {
        AssertNear(expected, UixChatFade.FadeOutStartSeconds(hide, fadeOut));
    }

    [Theory]
    // focused / autoHide off: always visible
    [InlineData(true, true, 100f, 15f, 0.6f, true)]
    [InlineData(true, true, float.PositiveInfinity, 15f, 0.6f, true)]
    [InlineData(false, false, 100f, 15f, 0.6f, true)]
    [InlineData(false, false, float.PositiveInfinity, float.NaN, 0.6f, true)]
    // idle vs the fade-out start (14.4 s), strictly below
    [InlineData(false, true, 0f, 15f, 0.6f, true)]
    [InlineData(false, true, 14.39f, 15f, 0.6f, true)]
    [InlineData(false, true, 14.41f, 15f, 0.6f, false)]
    [InlineData(false, true, 15f, 15f, 0.6f, false)]
    [InlineData(false, true, 1000f, 15f, 0.6f, false)]
    [InlineData(false, true, float.PositiveInfinity, 15f, 0.6f, false)]
    [InlineData(false, true, float.NegativeInfinity, 15f, 0.6f, true)]
    [InlineData(false, true, -1f, 15f, 0.6f, true)]
    [InlineData(false, true, float.NaN, 15f, 0.6f, true)] // NaN idle = visible
    // bad hide-after: start 0, so only negative idle is below it
    [InlineData(false, true, 0f, float.NaN, 0.6f, false)]
    [InlineData(false, true, -0.1f, float.NaN, 0.6f, true)]
    [InlineData(false, true, float.NaN, float.NaN, 0.6f, true)]
    // no fade-out: the start is the timeout itself
    [InlineData(false, true, 14.99f, 15f, 0f, true)]
    [InlineData(false, true, 15f, 15f, 0f, false)]
    public void ChatFade_WantsVisible(bool focused, bool autoHide, float idle, float hide, float fadeOut, bool expected)
    {
        Assert.Equal(expected, UixChatFade.WantsVisible(focused, autoHide, idle, hide, fadeOut));
    }

    [Fact]
    public void ChatFade_WantsVisible_ExactlyAtStart_False()
    {
        float start = UixChatFade.FadeOutStartSeconds(15f, 0.6f);
        Assert.False(UixChatFade.WantsVisible(false, true, start, 15f, 0.6f));
        Assert.True(UixChatFade.WantsVisible(false, true, MathF.BitDecrement(start), 15f, 0.6f));
    }

    // ---------- UixChatFade: instance ----------

    /// <summary>
    /// Advances <paramref name="chat"/> (unfocused) one <see cref="Dt"/> frame per centisecond of vanilla idle time, from
    /// <paramref name="fromCentis"/> to <paramref name="toCentisInclusive"/>; returns the last alpha.
    /// </summary>
    private static float RunChat(UixChatFade chat, int fromCentis, int toCentisInclusive, bool autoHide = true, Action<int, float>? each = null)
    {
        float alpha = chat.Alpha;
        for (int c = fromCentis; c <= toCentisInclusive; c++)
        {
            alpha = chat.Advance(Dt, false, autoHide, c / 100f);
            Assert.Equal(chat.Alpha, alpha);
            each?.Invoke(c, alpha);
        }
        return alpha;
    }

    [Fact]
    public void ChatFade_StartState_Settings()
    {
        var chat = new UixChatFade();
        Assert.Equal(UixCinematicHudSettings.Default, chat.Settings);
        Assert.Equal(UixHudFadeElement.Chat, chat.Track.Element);
        Assert.Equal(1f, chat.Alpha);
        Assert.True(chat.Track.IsShown);

        var sanitized = new UixChatFade(new UixCinematicHudSettings { FadeOutSeconds = float.NaN, FadeInSeconds = -1f });
        Assert.Equal(UixCinematicHudSettings.DefaultFadeOutSeconds, sanitized.Settings.FadeOutSeconds);
        Assert.Equal(0f, sanitized.Settings.FadeInSeconds);
        sanitized.Settings = null!;
        Assert.Equal(UixCinematicHudSettings.Default, sanitized.Settings);
        sanitized.Settings = new UixCinematicHudSettings { FadeOutSeconds = 99f };
        Assert.Equal(UixCinematicHudSettings.MaxFadeSeconds, sanitized.Settings.FadeOutSeconds);
    }

    [Fact]
    public void ChatFade_FullyVisibleUntilFadeOutStart_ReachesZeroAtVanillaTimeout()
    {
        var chat = new UixChatFade();
        // Idle 0 .. 14.39 s: fully visible.
        RunChat(chat, 0, 1439, each: (c, a) => Assert.True(a == 1f, $"idle {c / 100f}: alpha {a}"));

        // Fading over 14.4 .. 15 s, monotonically.
        float previous = 1f;
        RunChat(chat, 1440, 1499, each: (c, a) =>
        {
            Assert.True(a <= previous, $"idle {c / 100f}: {a} > {previous}");
            previous = a;
            if (c == 1490)
            {
                Assert.True(a > 0f && a < 0.1f, $"idle 14.9 s: alpha {a}"); // almost gone, not yet
            }
        });
        Assert.True(chat.Alpha < 0.01f, $"alpha at 14.99 s: {chat.Alpha}");

        // Gone when vanilla closes it.
        RunChat(chat, 1500, 1500);
        Assert.True(chat.Alpha < 1e-4f, $"alpha at 15 s: {chat.Alpha}");
        RunChat(chat, 1501, 1502);
        Assert.Equal(0f, chat.Alpha);
        Assert.True(chat.Track.IsHidden);
    }

    [Fact]
    public void ChatFade_HalfwayThroughFadeOut_AboutHalf()
    {
        var chat = new UixChatFade();
        RunChat(chat, 0, 1470); // 14.4 .. 14.7 s: half the 0.6 s fade
        Assert.InRange(chat.Alpha, 0.3f, 0.7f);
    }

    [Fact]
    public void ChatFade_Opened_StartsHidden_FadesInWithin150ms()
    {
        var chat = new UixChatFade();
        chat.Opened();
        Assert.Equal(0f, chat.Alpha);
        Assert.True(chat.Track.IsHidden);

        float previous = 0f;
        for (int i = 1; i <= 16; i++)
        {
            float a = chat.Advance(Dt, false, true, i / 100f);
            Assert.True(a >= previous, $"frame {i}: {a} < {previous}");
            previous = a;
            if (i == 7)
            {
                Assert.InRange(a, 0.2f, 0.8f);
            }
            if (i == 13)
            {
                Assert.True(a < 1f, $"frame {i}: already {a}");
            }
        }
        Assert.Equal(1f, chat.Alpha); // 0.16 s after opening
        Assert.True(chat.Track.IsShown);
    }

    [Fact]
    public void ChatFade_ActivityResetsVanillaTimer_FadesBackInWithoutJump()
    {
        var chat = new UixChatFade();
        RunChat(chat, 0, 1470);
        float before = chat.Alpha;
        Assert.InRange(before, 0.1f, 0.9f);
        float after = chat.Advance(Dt, false, true, 0f); // new message: vanilla's idle time back to 0
        Assert.True(after >= before && after - before < 0.15f, $"{before} -> {after}");
        RunChat(chat, 1, 16);
        Assert.Equal(1f, chat.Alpha);
    }

    [Fact]
    public void ChatFade_Focused_SnapsToOne()
    {
        var chat = new UixChatFade();
        chat.Opened();
        Assert.Equal(1f, chat.Advance(Dt, true, true, 100f));
        Assert.Equal(1f, chat.Alpha);
        Assert.Equal(1f, chat.Track.Progress);

        // Hidden after a timeout, then focused (typing): straight back to 1 even with a bad delta.
        RunChat(chat, 1600, 1700);
        Assert.True(chat.Track.IsHidden);
        Assert.Equal(1f, chat.Advance(float.NaN, true, true, float.PositiveInfinity));
        Assert.Equal(1f, chat.Alpha);

        // Losing focus with a long idle time fades out over the slow fade-out, not a cut.
        float a = chat.Advance(Dt, false, true, 100f);
        Assert.InRange(a, 0.9f, 1f - 1e-6f);
    }

    [Fact]
    public void ChatFade_AutoHideOff_StaysVisible()
    {
        var chat = new UixChatFade();
        RunChat(chat, 0, 3000, autoHide: false, each: (c, a) => Assert.True(a == 1f, $"idle {c / 100f}: alpha {a}"));
        Assert.Equal(1f, chat.Advance(Dt, false, false, float.PositiveInfinity));

        chat.Opened();
        RunChat(chat, 5000, 5016, autoHide: false);
        Assert.Equal(1f, chat.Alpha); // still fades in when opened
    }

    [Fact]
    public void ChatFade_NaNIdle_Visible()
    {
        var chat = new UixChatFade();
        chat.Opened();
        for (int i = 0; i < 16; i++)
        {
            chat.Advance(Dt, false, true, float.NaN);
        }
        Assert.Equal(1f, chat.Alpha);
    }

    [Fact]
    public void ChatFade_BadDelta_DoesNotMove()
    {
        var chat = new UixChatFade();
        chat.Opened();
        Assert.Equal(0f, chat.Advance(float.NaN, false, true, 0f));
        Assert.Equal(0f, chat.Advance(-1f, false, true, 0f));
        Assert.Equal(0f, chat.Advance(float.PositiveInfinity, false, true, 0f));
    }

    [Fact]
    public void ChatFade_MotionOff_SnapsAtVanillaTimeout()
    {
        var chat = new UixChatFade(UixCinematicHudSettings.Default.WithMotion(false));
        RunChat(chat, 0, 1499, each: (c, a) => Assert.True(a == 1f, $"idle {c / 100f}: alpha {a}"));
        RunChat(chat, 1500, 1500);
        Assert.Equal(0f, chat.Alpha);

        chat.Opened();
        Assert.Equal(1f, chat.Advance(Dt, false, true, 0f));
    }

    [Fact]
    public void ChatFade_CustomFadeOut_StartsEarlier()
    {
        var chat = new UixChatFade(UixCinematicHudSettings.Default with { FadeOutSeconds = 2f });
        RunChat(chat, 0, 1299, each: (c, a) => Assert.True(a == 1f, $"idle {c / 100f}: alpha {a}"));
        RunChat(chat, 1300, 1400);
        Assert.InRange(chat.Alpha, 0.3f, 0.7f);
        RunChat(chat, 1401, 1501);
        Assert.Equal(0f, chat.Alpha);
    }

    [Fact]
    public void ChatFade_Reset_BackToShown()
    {
        var chat = new UixChatFade();
        chat.Opened();
        chat.Reset();
        Assert.Equal(1f, chat.Alpha);
        Assert.True(chat.Track.IsShown);
        Assert.Equal(0f, chat.Track.IdleSeconds);
        Assert.Equal(UixHudFadeHold.None, chat.Track.HeldBy);
    }
}
