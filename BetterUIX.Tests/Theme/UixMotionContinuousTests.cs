using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// The continuous-motion gate (STYLE-GUIDE 12, App. A D15, audit MO-01): <see cref="UixMotion.ContinuousEnabled"/>,
/// <see cref="UixMotion.AdvanceContinuous"/>, <see cref="UixMotion.Gate"/> and the static off-states of the spinner, indeterminate
/// bar and skeleton shimmer (<see cref="UixProgressLogic"/>). Motion is a per-theme token record (no global state).
/// </summary>
public class UixMotionContinuousTests
{
    private static readonly UixMotion On = new();
    private static readonly UixMotion Off = new() { Enabled = false };

    [Fact]
    public void ContinuousEnabled_FollowsEnabled()
    {
        Assert.True(On.ContinuousEnabled());
        Assert.False(Off.ContinuousEnabled());
        Assert.True(UixDefaultTheme.Dark.Motion.ContinuousEnabled());
        Assert.False((UixDefaultTheme.Dark with { Motion = Off }).Motion.ContinuousEnabled());
    }

    [Fact]
    public void ContinuousEnabled_IsNotSerialized()
    {
        string json = UixThemeJson.Serialize(UixDefaultTheme.Dark with { Motion = Off });
        Assert.DoesNotContain("continuous", json, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(1f, 0.5f)]
    [InlineData(0f, 0.016f)]
    [InlineData(7f, float.NaN)]
    [InlineData(7f, -1f)]
    public void AdvanceContinuous_Off_RestsAtZero(float clock, float delta)
    {
        Assert.Equal(0f, Off.AdvanceContinuous(clock, delta));
    }

    [Fact]
    public void AdvanceContinuous_On_Adds()
    {
        Assert.Equal(1.5f, On.AdvanceContinuous(1f, 0.5f));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-0.5f)]
    [InlineData(0f)]
    [InlineData(float.PositiveInfinity)]
    public void AdvanceContinuous_On_InvalidDelta_LeavesClock(float delta)
    {
        Assert.Equal(2.25f, On.AdvanceContinuous(2.25f, delta));
    }

    [Fact]
    public void Gate_PassesSecondsWhileOn_SnapsWhenOff()
    {
        Assert.Equal(0.5f, On.Gate(0.5f));
        Assert.Equal(0f, Off.Gate(0.5f));
        Assert.Equal(0f, On.Gate(-1f));
        Assert.Equal(0f, Off.Gate(-1f));
        Assert.Equal(0f, On.Gate(0f));
        Assert.Equal(0f, On.Gate(float.NaN));
    }

    [Fact]
    public void Seconds_OffIsZero()
    {
        Assert.Equal(0f, Off.Seconds(UixDuration.Normal));
        Assert.Equal(0.16f, On.Seconds(UixDuration.Normal), 5);
    }

    // ---------- UixProgressLogic animate overloads ----------

    [Fact]
    public void SpinnerDegrees_AnimateFlag()
    {
        Assert.Equal(90f, UixProgressLogic.SpinnerDegrees(0.2f, true), 3);
        Assert.Equal(UixProgressLogic.SpinnerDegrees(0.2f), UixProgressLogic.SpinnerDegrees(0.2f, true));
        Assert.Equal(0f, UixProgressLogic.SpinnerDegrees(0.2f, false));
        Assert.Equal(0f, UixProgressLogic.SpinnerDegrees(0.55f, false));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.37f)]
    [InlineData(1.2f)]
    public void IndeterminateSegment_Off_IsStaticBarAtStart(float seconds)
    {
        Assert.Equal((0f, 0.4f), UixProgressLogic.IndeterminateSegment(seconds, false));
        Assert.Equal(UixProgressLogic.IndeterminateStatic, UixProgressLogic.IndeterminateSegment(seconds, false));
        Assert.Equal(UixProgressLogic.IndeterminateSegment(seconds), UixProgressLogic.IndeterminateSegment(seconds, true));
    }

    [Fact]
    public void IndeterminateStatic_IsLengthFromZero()
    {
        Assert.Equal((0f, UixProgressLogic.IndeterminateLength), UixProgressLogic.IndeterminateStatic);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.8f)]
    [InlineData(1.5f)]
    public void ShimmerBand_Off_IsNull_OnMatchesAnimated(float seconds)
    {
        Assert.Null(UixProgressLogic.ShimmerBand(seconds, false));
        (float Start, float End)? on = UixProgressLogic.ShimmerBand(seconds, true);
        Assert.NotNull(on);
        Assert.Equal(UixProgressLogic.ShimmerBand(seconds), on!.Value);
    }
}
