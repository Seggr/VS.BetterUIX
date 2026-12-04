using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Rendering;

public class AnimatedValueTests
{
    [Fact]
    public void Initial_IsSettled()
    {
        AnimatedValue<float> v = AnimatedValue.Float(3f);
        Assert.Equal(3f, v.Value);
        Assert.Equal(3f, v.Target);
        Assert.False(v.IsAnimating);
    }

    [Fact]
    public void AnimateTo_InterpolatesOverTime()
    {
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        v.AnimateTo(10f, 1f, null);
        Assert.True(v.IsAnimating);
        Assert.Equal(0f, v.Value);

        v.Update(0.5f);
        Assert.Equal(5f, v.Value, 4);
        v.Update(0.5f);
        Assert.Equal(10f, v.Value);
        Assert.False(v.IsAnimating);
    }

    [Fact]
    public void AnimateTo_SameTarget_DoesNotRestart()
    {
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        v.AnimateTo(10f, 1f, null);
        v.Update(0.5f);

        v.AnimateTo(10f, 1f, null);
        v.Update(0.25f);

        // Continuing: elapsed 0.75 of 0..10 = 7.5. A restart from 5 would give 6.25.
        Assert.Equal(7.5f, v.Value, 4);
    }

    [Fact]
    public void AnimateTo_Retarget_StartsFromCurrentValueWithoutJump()
    {
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        v.AnimateTo(10f, 1f, null);
        v.Update(0.5f);

        v.AnimateTo(20f, 1f, null);
        Assert.Equal(5f, v.Value, 4);
        Assert.Equal(20f, v.Target);

        v.Update(0.5f);
        Assert.Equal(12.5f, v.Value, 4);
        v.Update(0.5f);
        Assert.Equal(20f, v.Value);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    public void AnimateTo_NonPositiveDuration_Snaps(float duration)
    {
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        v.AnimateTo(10f, 1f, null);
        v.Update(0.3f);

        v.AnimateTo(42f, duration, null);
        Assert.Equal(42f, v.Value);
        Assert.Equal(42f, v.Target);
        Assert.False(v.IsAnimating);
    }

    [Fact]
    public void SnapTo_StopsTransition()
    {
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        v.AnimateTo(10f, 1f, null);
        v.Update(0.2f);
        v.SnapTo(-3f);
        Assert.Equal(-3f, v.Value);
        Assert.Equal(-3f, v.Target);
        Assert.False(v.IsAnimating);
        v.Update(1f);
        Assert.Equal(-3f, v.Value);
    }

    [Fact]
    public void FramerateIndependent_OneBigStepEqualsTenSmallSteps()
    {
        AnimatedValue<float> big = AnimatedValue.Float(0f);
        AnimatedValue<float> small = AnimatedValue.Float(0f);
        big.AnimateTo(100f, 2f, UixEasing.EaseInOut);
        small.AnimateTo(100f, 2f, UixEasing.EaseInOut);

        big.Update(1.0f);
        for (int i = 0; i < 10; i++)
        {
            small.Update(0.1f);
        }

        Assert.Equal(big.Value, small.Value, 1e-3f);
        Assert.Equal(50f, big.Value, 1e-2f);
    }

    [Fact]
    public void Easing_IsApplied()
    {
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        v.AnimateTo(100f, 1f, t => t * t);
        v.Update(0.5f);
        Assert.Equal(25f, v.Value, 4);
    }

    [Fact]
    public void Color_InterpolatesAndClampsOvershoot()
    {
        AnimatedValue<UixColor> c = AnimatedValue.Color(UixColor.Black);
        c.AnimateTo(UixColor.White, 1f, null);
        c.Update(0.5f);
        Assert.Equal(0.5f, c.Value.R, 4);

        AnimatedValue<UixColor> back = AnimatedValue.Color(UixColor.Black);
        back.AnimateTo(UixColor.White, 1f, UixEasing.EaseOutBack);
        back.Update(0.7f);
        Assert.True(back.Value.R <= 1f);
    }

    [Fact]
    public void CustomComparer_IsUsedForSameTargetCheck()
    {
        var comparer = new RoundedComparer();
        var v = new AnimatedValue<float>(0f, (a, b, t) => a + (b - a) * t, comparer);
        v.AnimateTo(10f, 1f, null);
        v.Update(0.5f);
        v.AnimateTo(10.2f, 1f, null); // equal under the comparer: ignored
        Assert.Equal(10f, v.Target);
    }

    [Fact]
    public void NullLerp_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new AnimatedValue<float>(0f, null!));
    }

    private sealed class RoundedComparer : IEqualityComparer<float>
    {
        public bool Equals(float x, float y) => MathF.Round(x) == MathF.Round(y);

        public int GetHashCode(float obj) => MathF.Round(obj).GetHashCode();
    }
}
