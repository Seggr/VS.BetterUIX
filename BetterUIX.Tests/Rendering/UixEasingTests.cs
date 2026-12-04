using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Rendering;

public class UixEasingTests
{
    public static IEnumerable<object[]> NamedCurves() => new[]
    {
        new object[] { "linear" },
        new object[] { "ease" },
        new object[] { "ease-in" },
        new object[] { "ease-out" },
        new object[] { "ease-in-out" },
        new object[] { "ease-in-quad" },
        new object[] { "ease-out-quad" },
        new object[] { "ease-in-out-quad" },
        new object[] { "ease-in-cubic" },
        new object[] { "ease-out-cubic" },
        new object[] { "ease-in-out-cubic" },
        new object[] { "ease-out-back" },
        new object[] { "cubic-bezier(0.2, 0, 0, 1)" },
    };

    [Theory]
    [MemberData(nameof(NamedCurves))]
    public void Endpoints_AreZeroAndOne(string name)
    {
        Assert.True(UixEasing.TryResolve(name, out Func<float, float> easing));
        Assert.Equal(0f, easing(0f), 5);
        Assert.Equal(1f, easing(1f), 5);
    }

    [Fact]
    public void Ease_AtHalf_MatchesCss()
    {
        Assert.Equal(0.8024f, UixEasing.Ease(0.5f), 3);
    }

    [Fact]
    public void Linear_IsIdentityAndClamps()
    {
        Assert.Equal(0.3f, UixEasing.Linear(0.3f));
        Assert.Equal(0f, UixEasing.Linear(-1f));
        Assert.Equal(1f, UixEasing.Linear(2f));
    }

    [Fact]
    public void CubicBezier_OutsideUnitIntervalClampsToEndpoints()
    {
        Assert.Equal(0f, UixEasing.Ease(-0.5f));
        Assert.Equal(1f, UixEasing.Ease(1.5f));
    }

    [Fact]
    public void EaseInOut_IsSymmetricAtHalf()
    {
        Assert.Equal(0.5f, UixEasing.EaseInOut(0.5f), 4);
    }

    [Fact]
    public void EaseOutBack_Overshoots()
    {
        Assert.True(UixEasing.EaseOutBack(0.7f) > 1f);
    }

    [Theory]
    [InlineData("cubic-bezier(0.25, 0.1, 0.25, 1)")]
    [InlineData("cubic-bezier(0.25,0.1,0.25,1)")]
    [InlineData("  CUBIC-BEZIER( 0.25 , 0.1 , 0.25 , 1 )  ")]
    public void CubicBezierString_ParsesLikeEase(string name)
    {
        Assert.True(UixEasing.TryResolve(name, out Func<float, float> easing));
        foreach (float t in new[] { 0.1f, 0.25f, 0.5f, 0.75f, 0.9f })
        {
            Assert.Equal(UixEasing.Ease(t), easing(t), 5);
        }
    }

    [Fact]
    public void CubicBezierString_AllowsYOutsideUnitInterval()
    {
        Assert.True(UixEasing.TryResolve("cubic-bezier(0.5, -0.5, 0.5, 1.5)", out _));
    }

    [Theory]
    [InlineData("cubic-bezier()")]
    [InlineData("cubic-bezier(0.1, 0.2, 0.3)")]
    [InlineData("cubic-bezier(0.1, 0.2, 0.3, 0.4, 0.5)")]
    [InlineData("cubic-bezier(1.5, 0, 0.5, 1)")]
    [InlineData("cubic-bezier(-0.1, 0, 0.5, 1)")]
    [InlineData("cubic-bezier(0.5, 0, 1.01, 1)")]
    [InlineData("cubic-bezier(0.5, 0, -1, 1)")]
    [InlineData("cubic-bezier(a, b, c, d)")]
    [InlineData("cubic-bezier(0.1, 0.2, 0.3, 0.4")]
    [InlineData("cubic-bezier 0.1, 0.2, 0.3, 0.4")]
    public void CubicBezierString_BadInputIsRejected(string name)
    {
        Assert.False(UixEasing.TryResolve(name, out Func<float, float> easing));
        Assert.Same(UixEasing.EaseOut, easing);
    }

    // Non-finite control points are not valid CSS numbers and make the curve output non-finite.
    [Theory]
    [InlineData("cubic-bezier(NaN, 0, 0.5, 1)")]
    [InlineData("cubic-bezier(0.5, 0, NaN, 1)")]
    [InlineData("cubic-bezier(0.5, Infinity, 0.5, 1)")]
    public void CubicBezierString_NonFiniteNumbersAreRejected(string name)
    {
        Assert.False(UixEasing.TryResolve(name, out _));
    }

    [Theory]
    [InlineData("bogus")]
    [InlineData("ease-out-elastic")]
    [InlineData("cubic-bezier(2, 0, 0, 1)")]
    public void Resolve_UnknownFallsBackToEaseOut(string name)
    {
        Assert.False(UixEasing.TryResolve(name, out _));
        Assert.Same(UixEasing.EaseOut, UixEasing.Resolve(name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Resolve_EmptyFallsBackToEaseOut(string? name)
    {
        Assert.Same(UixEasing.EaseOut, UixEasing.Resolve(name));
        Assert.False(UixEasing.TryResolve(name, out Func<float, float> easing));
        Assert.Same(UixEasing.EaseOut, easing);
    }

    [Fact]
    public void Resolve_NamedKeywordsReturnTheStaticCurves()
    {
        Assert.Same(UixEasing.Linear, UixEasing.Resolve("linear"));
        Assert.Same(UixEasing.Ease, UixEasing.Resolve("ease"));
        Assert.Same(UixEasing.EaseIn, UixEasing.Resolve("Ease-In"));
        Assert.Same(UixEasing.EaseInOut, UixEasing.Resolve(" ease-in-out "));
        Assert.Same(UixEasing.EaseInOutCubic, UixEasing.Resolve("ease-in-out-cubic"));
        Assert.Same(UixEasing.EaseOutBack, UixEasing.Resolve("ease-out-back"));
    }

    [Fact]
    public void Resolve_CachesParsedCurves()
    {
        const string name = "cubic-bezier(0.1, 0.7, 1.0, 0.1)";
        Func<float, float> first = UixEasing.Resolve(name);
        Func<float, float> second = UixEasing.Resolve(name);
        Assert.Same(first, second);
        Assert.NotSame(UixEasing.EaseOut, first);
    }
}
