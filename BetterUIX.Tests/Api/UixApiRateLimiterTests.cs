using System;
using BetterUIX.Api;
using Xunit;

namespace BetterUIX.Tests.Api;

/// <summary>Rolling-window, per-key rate limiter of the modder API (<see cref="UixApiRateLimiter"/>).</summary>
public class UixApiRateLimiterTests
{
    [Theory]
    [InlineData(0, 10.0, 1, 10.0)]
    [InlineData(-5, 10.0, 1, 10.0)]
    [InlineData(3, 0.0, 3, 1.0)]
    [InlineData(3, -2.0, 3, 1.0)]
    [InlineData(3, double.NaN, 3, 1.0)]
    [InlineData(8, 2.5, 8, 2.5)]
    public void Constructor_Clamps(int max, double window, int expectedMax, double expectedWindow)
    {
        var l = new UixApiRateLimiter(max, window);
        Assert.Equal(expectedMax, l.MaxPerWindow);
        Assert.Equal(expectedWindow, l.WindowSeconds);
    }

    [Fact]
    public void TryAcquire_AllowsMaxThenDrops()
    {
        var l = new UixApiRateLimiter(3, 10);
        Assert.True(l.TryAcquire("a", 0));
        Assert.True(l.TryAcquire("a", 1));
        Assert.True(l.TryAcquire("a", 2));
        Assert.False(l.TryAcquire("a", 3));
        Assert.Equal(3, l.Used("a", 3));
    }

    [Fact]
    public void Window_RollsOver_SlotFreesExactlyAtWindowEdge()
    {
        var l = new UixApiRateLimiter(2, 10);
        Assert.True(l.TryAcquire("a", 0));
        Assert.True(l.TryAcquire("a", 5));
        Assert.False(l.TryAcquire("a", 9.999));
        // The slot taken at t=0 expires at t=10 (times <= now - window are dropped).
        Assert.True(l.TryAcquire("a", 10));
        Assert.False(l.TryAcquire("a", 14.9));
        Assert.True(l.TryAcquire("a", 15));
        Assert.Equal(2, l.Used("a", 15));
    }

    [Fact]
    public void Keys_AreIsolated_AndCaseSensitive()
    {
        var l = new UixApiRateLimiter(1, 10);
        Assert.True(l.TryAcquire("a", 0));
        Assert.False(l.TryAcquire("a", 0));
        Assert.True(l.TryAcquire("b", 0));
        Assert.True(l.TryAcquire("A", 0)); // ordinal keys: callers normalise mod ids
        Assert.Equal(1, l.Used("a", 0));
        Assert.Equal(1, l.Used("b", 0));
    }

    [Fact]
    public void ReportDrop_FirstDropThenOncePerWindow()
    {
        var l = new UixApiRateLimiter(1, 10);
        Assert.True(l.TryAcquire("a", 0, out bool r0));
        Assert.False(r0);

        Assert.False(l.TryAcquire("a", 1, out bool r1));
        Assert.True(r1);
        Assert.False(l.TryAcquire("a", 2, out bool r2));
        Assert.False(r2);
        Assert.False(l.TryAcquire("a", 9, out bool r3));
        Assert.False(r3);

        // A new slot at t=10 (the t=0 one expired) is allowed without a report.
        Assert.True(l.TryAcquire("a", 10, out bool r4));
        Assert.False(r4);

        // Next drop at t=11: a full window after the last report (t=1) -> reported again.
        Assert.False(l.TryAcquire("a", 11, out bool r5));
        Assert.True(r5);
        Assert.False(l.TryAcquire("a", 12, out bool r6));
        Assert.False(r6);
    }

    [Fact]
    public void ReportDrop_PerKey()
    {
        var l = new UixApiRateLimiter(1, 10);
        l.TryAcquire("a", 0);
        l.TryAcquire("b", 0);
        Assert.False(l.TryAcquire("a", 1, out bool ra));
        Assert.False(l.TryAcquire("b", 1, out bool rb));
        Assert.True(ra);
        Assert.True(rb);
    }

    [Fact]
    public void Used_UnknownKey_Zero_AndCountsOnlyWindow()
    {
        var l = new UixApiRateLimiter(5, 10);
        Assert.Equal(0, l.Used("nobody", 0));
        l.TryAcquire("a", 0);
        l.TryAcquire("a", 4);
        l.TryAcquire("a", 8);
        Assert.Equal(3, l.Used("a", 8));
        Assert.Equal(2, l.Used("a", 10)); // t=0 slot out of the window
        Assert.Equal(1, l.Used("a", 14));
        Assert.Equal(0, l.Used("a", 100));
    }

    [Fact]
    public void Reset_ForgetsEveryKeyAndReportState()
    {
        var l = new UixApiRateLimiter(1, 10);
        l.TryAcquire("a", 0);
        l.TryAcquire("a", 1, out _);
        l.Reset();
        Assert.Equal(0, l.Used("a", 1));
        Assert.True(l.TryAcquire("a", 1));
        Assert.False(l.TryAcquire("a", 2, out bool report));
        Assert.True(report); // report state was forgotten too
    }

    [Fact]
    public void NullKey_Throws()
    {
        var l = new UixApiRateLimiter(1, 1);
        Assert.Throws<ArgumentNullException>(() => l.TryAcquire(null!, 0));
        Assert.Throws<ArgumentNullException>(() => l.Used(null!, 0));
    }
}
