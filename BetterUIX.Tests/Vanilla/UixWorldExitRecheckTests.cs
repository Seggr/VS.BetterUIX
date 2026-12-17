using System;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The main menu's world-exit re-check decision (<see cref="UixWorldExitRecheck.Decide"/>): Stop when the menu is off or a new session
/// started, Heal once the world is known to be gone, otherwise Wait (an unknown world state is never taken for "no world") until the
/// bound, then GiveUp. The early heal overload: HealNow while the world is still active / unknown and the menu's patches are already
/// missing, at most <see cref="UixWorldExitRecheck.DefaultMaxEarlyHeals"/> times (order Stop, Heal, HealNow, GiveUp, Wait); the old
/// overload equals it with the patches present.
/// </summary>
public class UixWorldExitRecheckTests
{
    private const int Max = UixWorldExitRecheck.DefaultMaxWaitFrames;

    [Fact]
    public void DefaultMaxWaitFrames_Is1800()
    {
        Assert.Equal(1800, UixWorldExitRecheck.DefaultMaxWaitFrames);
    }

    // ---------- Argument validation ----------

    [Fact]
    public void NegativeFramesWaited_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(true, false, false, -1));
    }

    [Fact]
    public void NegativeMaxWaitFrames_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(true, false, false, 0, -1));
    }

    [Fact]
    public void NegativeArguments_ThrowEvenWhenTheResultWouldBeStop()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(false, true, null, -5));
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(false, true, null, 0, -5));
    }

    // ---------- Stop ----------

    [Theory]
    [InlineData(true, null, 0)]
    [InlineData(true, true, 0)]
    [InlineData(true, false, 0)]
    [InlineData(true, null, Max)]
    [InlineData(true, true, Max + 10)]
    [InlineData(true, false, Max + 10)]
    [InlineData(false, null, 0)]
    [InlineData(false, true, 0)]
    [InlineData(false, false, 0)]
    [InlineData(false, null, Max)]
    [InlineData(false, true, Max + 10)]
    [InlineData(false, false, Max + 10)]
    public void SessionRestarted_Stops_RegardlessOfOtherInputs(bool menuActive, bool? worldActive, int framesWaited)
    {
        Assert.Equal(UixWorldExitRecheckStep.Stop, UixWorldExitRecheck.Decide(menuActive, true, worldActive, framesWaited));
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData(true, 0)]
    [InlineData(false, 0)]
    [InlineData(null, Max)]
    [InlineData(true, Max)]
    [InlineData(false, Max)]
    [InlineData(false, Max + 10)]
    public void MenuInactive_Stops_RegardlessOfOtherInputs(bool? worldActive, int framesWaited)
    {
        Assert.Equal(UixWorldExitRecheckStep.Stop, UixWorldExitRecheck.Decide(false, false, worldActive, framesWaited));
    }

    [Fact]
    public void MenuInactive_WithZeroBound_Stops()
    {
        Assert.Equal(UixWorldExitRecheckStep.Stop, UixWorldExitRecheck.Decide(false, false, true, 0, 0));
        Assert.Equal(UixWorldExitRecheckStep.Stop, UixWorldExitRecheck.Decide(true, true, true, 0, 0));
    }

    // ---------- Heal ----------

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(Max - 1)]
    [InlineData(Max)]
    [InlineData(Max + 500)]
    public void WorldGone_Heals_EvenPastTheBound(int framesWaited)
    {
        Assert.Equal(UixWorldExitRecheckStep.Heal, UixWorldExitRecheck.Decide(true, false, false, framesWaited));
    }

    [Fact]
    public void WorldGone_WithZeroBound_Heals()
    {
        Assert.Equal(UixWorldExitRecheckStep.Heal, UixWorldExitRecheck.Decide(true, false, false, 0, 0));
    }

    // ---------- Wait ----------

    [Theory]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    [InlineData(true, Max - 1)]
    [InlineData(null, 0)]
    [InlineData(null, 1)]
    [InlineData(null, Max - 1)]
    public void WorldActiveOrUnknown_BelowTheBound_Waits(bool? worldActive, int framesWaited)
    {
        Assert.Equal(UixWorldExitRecheckStep.Wait, UixWorldExitRecheck.Decide(true, false, worldActive, framesWaited));
    }

    [Fact]
    public void UnknownWorld_IsNeverTakenForNoWorld()
    {
        Assert.NotEqual(UixWorldExitRecheckStep.Heal, UixWorldExitRecheck.Decide(true, false, null, 0));
        Assert.NotEqual(UixWorldExitRecheckStep.Heal, UixWorldExitRecheck.Decide(true, false, null, Max));
        Assert.NotEqual(UixWorldExitRecheckStep.Heal, UixWorldExitRecheck.Decide(true, false, null, 0, 0));
    }

    [Fact]
    public void CustomBound_LastFrameBeforeTheBound_Waits()
    {
        Assert.Equal(UixWorldExitRecheckStep.Wait, UixWorldExitRecheck.Decide(true, false, true, 9, 10));
        Assert.Equal(UixWorldExitRecheckStep.Wait, UixWorldExitRecheck.Decide(true, false, null, 9, 10));
    }

    // ---------- GiveUp ----------

    [Theory]
    [InlineData(true, Max)]
    [InlineData(true, Max + 1)]
    [InlineData(true, int.MaxValue)]
    [InlineData(null, Max)]
    [InlineData(null, Max + 1)]
    [InlineData(null, int.MaxValue)]
    public void WorldActiveOrUnknown_AtOrPastTheBound_GivesUp(bool? worldActive, int framesWaited)
    {
        Assert.Equal(UixWorldExitRecheckStep.GiveUp, UixWorldExitRecheck.Decide(true, false, worldActive, framesWaited));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public void ZeroBound_GivesUpOnTheFirstFrame(bool? worldActive)
    {
        Assert.Equal(UixWorldExitRecheckStep.GiveUp, UixWorldExitRecheck.Decide(true, false, worldActive, 0, 0));
    }

    [Fact]
    public void CustomBound_AtTheBound_GivesUp()
    {
        Assert.Equal(UixWorldExitRecheckStep.GiveUp, UixWorldExitRecheck.Decide(true, false, true, 10, 10));
        Assert.Equal(UixWorldExitRecheckStep.GiveUp, UixWorldExitRecheck.Decide(true, false, null, 10, 10));
    }

    // ---------- Sequence ----------

    [Fact]
    public void Sequence_WaitsWhileTheWorldIsLeft_ThenHeals()
    {
        Assert.Equal(UixWorldExitRecheckStep.Wait, UixWorldExitRecheck.Decide(true, false, true, 0));
        Assert.Equal(UixWorldExitRecheckStep.Wait, UixWorldExitRecheck.Decide(true, false, null, 1));
        Assert.Equal(UixWorldExitRecheckStep.Wait, UixWorldExitRecheck.Decide(true, false, true, 2));
        Assert.Equal(UixWorldExitRecheckStep.Heal, UixWorldExitRecheck.Decide(true, false, false, 3));
    }

    // ---------- Early heal overload (patchesMissing / earlyHeals / maxEarlyHeals) ----------

    private const int MaxEarly = UixWorldExitRecheck.DefaultMaxEarlyHeals;

    private static UixWorldExitRecheckStep Early(bool menuActive, bool sessionRestarted, bool? worldActive, bool patchesMissing,
        int earlyHeals, int framesWaited)
        => UixWorldExitRecheck.Decide(menuActive, sessionRestarted, worldActive, patchesMissing, earlyHeals, framesWaited);

    [Fact]
    public void DefaultMaxEarlyHeals_Is3()
    {
        Assert.Equal(3, UixWorldExitRecheck.DefaultMaxEarlyHeals);
    }

    [Fact]
    public void HealNow_IsANewStep_DistinctFromTheOthers()
    {
        Assert.True(Enum.IsDefined(UixWorldExitRecheckStep.HealNow));
        Assert.Equal(5, Enum.GetValues<UixWorldExitRecheckStep>().Length);
        // Appended: the earlier steps keep their values.
        Assert.Equal(0, (int)UixWorldExitRecheckStep.Wait);
        Assert.Equal(1, (int)UixWorldExitRecheckStep.Heal);
        Assert.Equal(2, (int)UixWorldExitRecheckStep.Stop);
        Assert.Equal(3, (int)UixWorldExitRecheckStep.GiveUp);
        Assert.Equal(4, (int)UixWorldExitRecheckStep.HealNow);
    }

    [Fact]
    public void Early_NegativeEarlyHeals_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(true, false, true, true, -1, 0));
    }

    [Fact]
    public void Early_NegativeMaxEarlyHeals_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(true, false, true, true, 0, 0, Max, -1));
    }

    [Fact]
    public void Early_NegativeFramesOrBound_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(true, false, true, true, 0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(true, false, true, true, 0, 0, -1));
    }

    [Fact]
    public void Early_NegativeArguments_ThrowEvenWhenTheResultWouldBeStopOrHeal()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(false, true, null, true, -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(false, true, null, true, 0, 0, Max, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(true, false, false, true, -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => UixWorldExitRecheck.Decide(true, false, false, false, 0, 0, Max, -1));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, true, null)]
    [InlineData(true, true, false)]
    [InlineData(false, false, true)]
    [InlineData(false, false, null)]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    public void Early_StopBeatsHealNow(bool menuActive, bool sessionRestarted, bool? worldActive)
    {
        Assert.Equal(UixWorldExitRecheckStep.Stop, Early(menuActive, sessionRestarted, worldActive, true, 0, 0));
        Assert.Equal(UixWorldExitRecheckStep.Stop, Early(menuActive, sessionRestarted, worldActive, true, 0, Max));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 5)]
    [InlineData(MaxEarly, 5)]
    [InlineData(0, Max)]
    [InlineData(0, Max + 10)]
    public void Early_WorldGone_HealBeatsHealNow(int earlyHeals, int framesWaited)
    {
        Assert.Equal(UixWorldExitRecheckStep.Heal, Early(true, false, false, true, earlyHeals, framesWaited));
        Assert.Equal(UixWorldExitRecheckStep.Heal, Early(true, false, false, false, earlyHeals, framesWaited));
    }

    [Theory]
    [InlineData(true, 0, 0)]
    [InlineData(true, 1, 0)]
    [InlineData(true, MaxEarly - 1, 0)]
    [InlineData(true, 0, 1)]
    [InlineData(true, 2, Max - 1)]
    [InlineData(null, 0, 0)]
    [InlineData(null, 1, 7)]
    [InlineData(null, MaxEarly - 1, Max - 1)]
    public void Early_WorldActiveOrUnknown_PatchesMissing_BelowTheEarlyBound_HealsNow(bool? worldActive, int earlyHeals, int framesWaited)
    {
        Assert.Equal(UixWorldExitRecheckStep.HealNow, Early(true, false, worldActive, true, earlyHeals, framesWaited));
    }

    [Theory]
    [InlineData(true, Max)]
    [InlineData(true, Max + 1)]
    [InlineData(true, int.MaxValue)]
    [InlineData(null, Max)]
    [InlineData(null, int.MaxValue)]
    public void Early_HealNowBeatsGiveUp_AtOrPastTheWaitBound(bool? worldActive, int framesWaited)
    {
        Assert.Equal(UixWorldExitRecheckStep.HealNow, Early(true, false, worldActive, true, 0, framesWaited));
        Assert.Equal(UixWorldExitRecheckStep.HealNow, Early(true, false, worldActive, true, MaxEarly - 1, framesWaited));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public void Early_ZeroWaitBound_HealNowFirst_ThenGiveUp(bool? worldActive)
    {
        Assert.Equal(UixWorldExitRecheckStep.HealNow, UixWorldExitRecheck.Decide(true, false, worldActive, true, 0, 0, 0));
        Assert.Equal(UixWorldExitRecheckStep.GiveUp, UixWorldExitRecheck.Decide(true, false, worldActive, true, MaxEarly, 0, 0));
        Assert.Equal(UixWorldExitRecheckStep.GiveUp, UixWorldExitRecheck.Decide(true, false, worldActive, false, 0, 0, 0));
    }

    [Theory]
    [InlineData(true, MaxEarly, 0)]
    [InlineData(true, MaxEarly, Max - 1)]
    [InlineData(true, MaxEarly + 1, 0)]
    [InlineData(true, int.MaxValue, 5)]
    [InlineData(null, MaxEarly, 0)]
    [InlineData(null, MaxEarly + 5, Max - 1)]
    public void Early_EarlyBoundReached_BelowTheWaitBound_Waits(bool? worldActive, int earlyHeals, int framesWaited)
    {
        Assert.Equal(UixWorldExitRecheckStep.Wait, Early(true, false, worldActive, true, earlyHeals, framesWaited));
    }

    [Theory]
    [InlineData(true, MaxEarly, Max)]
    [InlineData(true, MaxEarly + 1, Max + 1)]
    [InlineData(null, MaxEarly, Max)]
    [InlineData(null, int.MaxValue, int.MaxValue)]
    public void Early_EarlyBoundReached_AtTheWaitBound_GivesUp(bool? worldActive, int earlyHeals, int framesWaited)
    {
        Assert.Equal(UixWorldExitRecheckStep.GiveUp, Early(true, false, worldActive, true, earlyHeals, framesWaited));
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(true, Max)]
    [InlineData(null, 0)]
    [InlineData(null, Max)]
    public void Early_PatchesPresent_NeverHealsNow(bool? worldActive, int framesWaited)
    {
        UixWorldExitRecheckStep step = Early(true, false, worldActive, false, 0, framesWaited);
        Assert.NotEqual(UixWorldExitRecheckStep.HealNow, step);
        Assert.Equal(framesWaited >= Max ? UixWorldExitRecheckStep.GiveUp : UixWorldExitRecheckStep.Wait, step);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(true, 9)]
    [InlineData(null, 0)]
    [InlineData(null, 9)]
    public void Early_ZeroEarlyBound_NeverHealsEarly(bool? worldActive, int framesWaited)
    {
        Assert.Equal(UixWorldExitRecheckStep.Wait, UixWorldExitRecheck.Decide(true, false, worldActive, true, 0, framesWaited, 10, 0));
        Assert.Equal(UixWorldExitRecheckStep.GiveUp, UixWorldExitRecheck.Decide(true, false, worldActive, true, 0, 10, 10, 0));
        // The final heal is unaffected.
        Assert.Equal(UixWorldExitRecheckStep.Heal, UixWorldExitRecheck.Decide(true, false, false, true, 0, framesWaited, 10, 0));
    }

    [Fact]
    public void Early_CustomEarlyBound_IsHonoured()
    {
        Assert.Equal(UixWorldExitRecheckStep.HealNow, UixWorldExitRecheck.Decide(true, false, true, true, 4, 0, Max, 5));
        Assert.Equal(UixWorldExitRecheckStep.Wait, UixWorldExitRecheck.Decide(true, false, true, true, 5, 0, Max, 5));
        Assert.Equal(UixWorldExitRecheckStep.HealNow, UixWorldExitRecheck.Decide(true, false, null, true, 0, 0, Max, 1));
        Assert.Equal(UixWorldExitRecheckStep.Wait, UixWorldExitRecheck.Decide(true, false, null, true, 1, 0, Max, 1));
    }

    [Fact]
    public void Early_DefaultParameters_AreTheDefaults()
    {
        // Omitting the optional bounds equals passing the defaults.
        for (int early = 0; early <= MaxEarly + 1; early++)
        {
            foreach (int frames in new[] { 0, Max - 1, Max, Max + 1 })
            {
                Assert.Equal(
                    UixWorldExitRecheck.Decide(true, false, true, true, early, frames, Max, MaxEarly),
                    UixWorldExitRecheck.Decide(true, false, true, true, early, frames));
            }
        }
    }

    /// <summary>The old overload is exactly the new one with patchesMissing false (earlyHeals 0), over a grid of every input.</summary>
    [Fact]
    public void OldOverload_EqualsNewOverload_WithPatchesNotMissing()
    {
        bool?[] worlds = { true, false, null };
        int[] frames = { 0, 1, 9, 10, 11, Max - 1, Max, Max + 1, int.MaxValue };
        int[] bounds = { 0, 1, 10, Max };
        int compared = 0;
        foreach (bool menu in new[] { true, false })
        {
            foreach (bool restarted in new[] { true, false })
            {
                foreach (bool? world in worlds)
                {
                    foreach (int f in frames)
                    {
                        foreach (int b in bounds)
                        {
                            UixWorldExitRecheckStep old = UixWorldExitRecheck.Decide(menu, restarted, world, f, b);
                            Assert.Equal(old, UixWorldExitRecheck.Decide(menu, restarted, world, false, 0, f, b));
                            // With the patches present, neither the early count nor its bound matters.
                            Assert.Equal(old, UixWorldExitRecheck.Decide(menu, restarted, world, false, 2, f, b, 0));
                            Assert.Equal(old, UixWorldExitRecheck.Decide(menu, restarted, world, false, 7, f, b, 3));
                            Assert.NotEqual(UixWorldExitRecheckStep.HealNow, old);
                            compared++;
                        }
                    }
                }
            }
        }
        Assert.Equal(2 * 2 * 3 * 9 * 4, compared);
        // Default bound too.
        Assert.Equal(UixWorldExitRecheck.Decide(true, false, true, Max), UixWorldExitRecheck.Decide(true, false, true, false, 0, Max));
        Assert.Equal(UixWorldExitRecheck.Decide(true, false, null, 3), UixWorldExitRecheck.Decide(true, false, null, false, 0, 3));
    }

    [Fact]
    public void Sequence_PatchesStrippedWhileLeaving_HealsEarlyUpToTheBound_ThenWaits_ThenHeals()
    {
        int early = 0;
        int frame = 0;
        var steps = new System.Collections.Generic.List<UixWorldExitRecheckStep>();
        // Another mod strips the patches on every frame while the world closes.
        for (; frame < 6; frame++)
        {
            UixWorldExitRecheckStep step = Early(true, false, true, true, early, frame);
            steps.Add(step);
            if (step == UixWorldExitRecheckStep.HealNow)
            {
                early++;
            }
        }
        Assert.Equal(new[]
        {
            UixWorldExitRecheckStep.HealNow, UixWorldExitRecheckStep.HealNow, UixWorldExitRecheckStep.HealNow,
            UixWorldExitRecheckStep.Wait, UixWorldExitRecheckStep.Wait, UixWorldExitRecheckStep.Wait,
        }, steps);
        Assert.Equal(MaxEarly, early);
        // World gone: the final heal.
        Assert.Equal(UixWorldExitRecheckStep.Heal, Early(true, false, false, true, early, frame));
    }
}
