using System;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The main menu's world-exit re-check decision (<see cref="UixWorldExitRecheck.Decide"/>): Stop when the menu is off or a new session
/// started, Heal once the world is known to be gone, otherwise Wait (an unknown world state is never taken for "no world") until the
/// bound, then GiveUp.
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
}
