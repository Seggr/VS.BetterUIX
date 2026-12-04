using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Rendering;

public class TweenTests
{
    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    public void ZeroOrNegativeDuration_IsImmediatelyComplete(float duration)
    {
        var tween = new Tween(duration, t => t * t);
        Assert.Equal(0f, tween.DurationSeconds);
        Assert.True(tween.IsComplete);
        Assert.Equal(1f, tween.LinearProgress);
        Assert.Equal(1f, tween.Progress);
    }

    [Fact]
    public void Advance_AccumulatesAndAppliesEasing()
    {
        var tween = new Tween(2f, t => t * t);
        tween.Advance(1f);
        Assert.Equal(1f, tween.ElapsedSeconds);
        Assert.Equal(0.5f, tween.LinearProgress);
        Assert.Equal(0.25f, tween.Progress);
        Assert.False(tween.IsComplete);
    }

    [Fact]
    public void Advance_WithoutEasingIsLinear()
    {
        var tween = new Tween(4f, null);
        tween.Advance(1f);
        Assert.Equal(0.25f, tween.Progress);
    }

    [Fact]
    public void Advance_ClampsAtDuration()
    {
        var tween = new Tween(1f, null);
        tween.Advance(5f);
        Assert.Equal(1f, tween.ElapsedSeconds);
        Assert.True(tween.IsComplete);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-0.5f)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(0f)]
    public void Advance_IgnoresNaNNegativeAndZeroDeltas(float delta)
    {
        var tween = new Tween(1f, null);
        tween.Advance(0.25f);
        tween.Advance(delta);
        Assert.Equal(0.25f, tween.ElapsedSeconds);
        Assert.Equal(0.25f, tween.Progress);
    }

    [Fact]
    public void Advance_PositiveInfinityCompletes()
    {
        var tween = new Tween(1f, null);
        tween.Advance(float.PositiveInfinity);
        Assert.Equal(1f, tween.ElapsedSeconds);
        Assert.True(tween.IsComplete);
        Assert.Equal(1f, tween.Progress);
    }

    [Fact]
    public void Progress_IsExactlyOneWhenComplete_EvenWithOvershootingEasing()
    {
        var tween = new Tween(1f, t => t * 3f);
        tween.Advance(0.5f);
        Assert.Equal(1.5f, tween.Progress);
        tween.Advance(0.5f);
        Assert.Equal(1f, tween.Progress);
    }

    [Fact]
    public void Complete_JumpsToEnd()
    {
        var tween = new Tween(3f, null);
        tween.Complete();
        Assert.True(tween.IsComplete);
        Assert.Equal(3f, tween.ElapsedSeconds);
    }
}
