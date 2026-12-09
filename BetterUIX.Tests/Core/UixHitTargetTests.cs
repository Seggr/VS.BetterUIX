using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <see cref="UixHitTarget"/> (ST-03 / PX-10, D27): the hit is the snapped draw rect (RoundHalfUp edges and size, at least 1),
/// tested half-open so a rect W px wide covers exactly W device px; an empty rect never matches.
/// </summary>
public class UixHitTargetTests
{
    [Fact]
    public void Snapped_RoundsHalfUp()
        => Assert.Equal(new UixRect(10f, 21f, 101f, 30f), UixHitTarget.Snapped(10.4, 20.5, 100.5, 30.49));

    [Fact]
    public void Snapped_NegativeHalves_RoundUpTowardPositive()
        => Assert.Equal(new UixRect(-2f, 0f, 10f, 10f), UixHitTarget.Snapped(-2.5, -0.5, 10, 10));

    [Fact]
    public void Snapped_TinyOrNaNSize_IsAtLeastOne()
        => Assert.Equal(new UixRect(0f, 0f, 1f, 1f), UixHitTarget.Snapped(0, 0, 0.2, double.NaN));

    [Theory]
    [InlineData(10d, 21d, true)]    // top-left inclusive
    [InlineData(110d, 50d, true)]   // last px inside
    [InlineData(111d, 21d, false)]  // right exclusive
    [InlineData(10d, 51d, false)]   // bottom exclusive
    [InlineData(9.99d, 30d, false)] // left of the rect
    public void Contains_HalfOpen(double x, double y, bool expected)
        => Assert.Equal(expected, UixHitTarget.Contains(new UixRect(10f, 21f, 101f, 30f), x, y));

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0f, 10f)]
    [InlineData(10f, 0f)]
    [InlineData(-5f, 10f)]
    public void Contains_EmptyRect_NeverMatches(float w, float h)
    {
        var r = new UixRect(10f, 10f, w, h);
        Assert.False(UixHitTarget.Contains(r, 10, 10));
        Assert.False(UixHitTarget.Contains(r, 9, 9));
        Assert.False(UixHitTarget.Contains(r, 5, 15));
    }

    [Theory]
    [InlineData(double.NaN, 30d)]
    [InlineData(20d, double.NaN)]
    [InlineData(double.NaN, double.NaN)]
    public void Contains_NaNPoint_False(double x, double y)
        => Assert.False(UixHitTarget.Contains(new UixRect(10f, 21f, 101f, 30f), x, y));
}
