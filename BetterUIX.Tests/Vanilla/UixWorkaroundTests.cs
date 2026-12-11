using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Workarounds for other mods' mistakes (Harmony-free part): <see cref="UixWorkaroundRateLimiter"/> (at most one true per id per
/// window, injected clock, thread-safe) and the <see cref="UixWorkaround"/> descriptor's Notification / Error message text.
/// </summary>
public class UixWorkaroundTests
{
    /// <summary>A settable clock for deterministic limiter tests.</summary>
    private sealed class FakeClock
    {
        public TimeSpan Now { get; set; } = TimeSpan.FromHours(1);

        public TimeSpan Read() => Now;
    }

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(10);

    private static (UixWorkaroundRateLimiter Limiter, FakeClock Clock) NewLimiter(TimeSpan? window = null)
    {
        var clock = new FakeClock();
        return (new UixWorkaroundRateLimiter(clock.Read, window ?? Window), clock);
    }

    private static UixWorkaround Sample(string theirMistake = "updates a GUI texture in place", string ourWorkaround = "re-uploaded the texture")
        => new("komet-inplace-gui-texture-update", "komet", "2.3.1", theirMistake, ourWorkaround);

    // ---------- Rate limiter: window ----------

    [Fact]
    public void TryAcquire_FirstCall_IsTrue()
    {
        var (limiter, _) = NewLimiter();
        Assert.True(limiter.TryAcquire("a"));
    }

    [Fact]
    public void TryAcquire_SecondCallInsideWindow_IsFalse()
    {
        var (limiter, clock) = NewLimiter();
        Assert.True(limiter.TryAcquire("a"));
        Assert.False(limiter.TryAcquire("a"));
        clock.Now += Window - TimeSpan.FromTicks(1);
        Assert.False(limiter.TryAcquire("a"));
    }

    [Fact]
    public void TryAcquire_ExactlyAtWindow_IsTrue()
    {
        var (limiter, clock) = NewLimiter();
        Assert.True(limiter.TryAcquire("a"));
        clock.Now += Window;
        Assert.True(limiter.TryAcquire("a"));
    }

    [Fact]
    public void TryAcquire_AfterWindow_IsTrue_AndRestartsTheWindow()
    {
        var (limiter, clock) = NewLimiter();
        Assert.True(limiter.TryAcquire("a"));
        clock.Now += Window + TimeSpan.FromSeconds(1);
        Assert.True(limiter.TryAcquire("a"));
        // The window now runs from the second true, not the first.
        clock.Now += Window - TimeSpan.FromSeconds(1);
        Assert.False(limiter.TryAcquire("a"));
        clock.Now += TimeSpan.FromSeconds(1);
        Assert.True(limiter.TryAcquire("a"));
    }

    [Fact]
    public void TryAcquire_FalseCallsDoNotExtendTheWindow()
    {
        var (limiter, clock) = NewLimiter();
        Assert.True(limiter.TryAcquire("a"));
        clock.Now += TimeSpan.FromMinutes(9);
        Assert.False(limiter.TryAcquire("a"));
        clock.Now += TimeSpan.FromMinutes(1);
        Assert.True(limiter.TryAcquire("a"));
    }

    [Fact]
    public void TryAcquire_DifferentIds_AreIndependent()
    {
        var (limiter, clock) = NewLimiter();
        Assert.True(limiter.TryAcquire("a"));
        Assert.True(limiter.TryAcquire("b"));
        Assert.False(limiter.TryAcquire("a"));
        Assert.False(limiter.TryAcquire("b"));

        clock.Now += TimeSpan.FromMinutes(5);
        Assert.True(limiter.TryAcquire("c"));
        clock.Now += TimeSpan.FromMinutes(5);
        Assert.True(limiter.TryAcquire("a"));
        Assert.True(limiter.TryAcquire("b"));
        Assert.False(limiter.TryAcquire("c"));
    }

    [Fact]
    public void TryAcquire_IdsAreCaseSensitive()
    {
        var (limiter, _) = NewLimiter();
        Assert.True(limiter.TryAcquire("abc"));
        Assert.True(limiter.TryAcquire("ABC"));
    }

    [Fact]
    public void Reset_ReopensAllIds()
    {
        var (limiter, _) = NewLimiter();
        Assert.True(limiter.TryAcquire("a"));
        Assert.True(limiter.TryAcquire("b"));
        Assert.False(limiter.TryAcquire("a"));
        Assert.False(limiter.TryAcquire("b"));

        limiter.Reset();

        Assert.True(limiter.TryAcquire("a"));
        Assert.True(limiter.TryAcquire("b"));
        Assert.False(limiter.TryAcquire("a"));
    }

    [Fact]
    public void Reset_OnEmptyLimiter_DoesNotThrow()
    {
        var (limiter, _) = NewLimiter();
        limiter.Reset();
        Assert.True(limiter.TryAcquire("a"));
    }

    [Fact]
    public void TryAcquire_BackwardsClock_StaysClosedUntilAFullWindowPastLastTrue()
    {
        var (limiter, clock) = NewLimiter();
        TimeSpan lastTrue = clock.Now;
        Assert.True(limiter.TryAcquire("a"));

        clock.Now = lastTrue - TimeSpan.FromMinutes(30);
        Assert.False(limiter.TryAcquire("a"));

        clock.Now = lastTrue - Window;
        Assert.False(limiter.TryAcquire("a"));

        clock.Now = lastTrue + Window - TimeSpan.FromTicks(1);
        Assert.False(limiter.TryAcquire("a"));

        clock.Now = lastTrue + Window;
        Assert.True(limiter.TryAcquire("a"));
    }

    [Fact]
    public void TryAcquire_BackwardsClock_DoesNotAffectANewId()
    {
        var (limiter, clock) = NewLimiter();
        Assert.True(limiter.TryAcquire("a"));
        clock.Now -= TimeSpan.FromMinutes(30);
        Assert.True(limiter.TryAcquire("b"));
    }

    // ---------- Rate limiter: construction ----------

    [Fact]
    public void DefaultWindow_IsTenMinutes()
    {
        Assert.Equal(TimeSpan.FromMinutes(10), UixWorkaroundRateLimiter.DefaultWindow);
    }

    [Fact]
    public void DefaultCtor_UsesDefaultWindow_AndFirstCallIsTrue()
    {
        var limiter = new UixWorkaroundRateLimiter();
        Assert.Equal(UixWorkaroundRateLimiter.DefaultWindow, limiter.Window);
        Assert.True(limiter.TryAcquire("a"));
        Assert.False(limiter.TryAcquire("a"));
    }

    [Fact]
    public void Ctor_PositiveWindow_IsKept()
    {
        var (limiter, _) = NewLimiter(TimeSpan.FromSeconds(30));
        Assert.Equal(TimeSpan.FromSeconds(30), limiter.Window);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(-6_000_000_000L)]
    public void Ctor_ZeroOrNegativeWindow_FallsBackToDefaultWindow(long ticks)
    {
        var (limiter, clock) = NewLimiter(TimeSpan.FromTicks(ticks));
        Assert.Equal(UixWorkaroundRateLimiter.DefaultWindow, limiter.Window);

        // And it actually behaves as a ten-minute window.
        Assert.True(limiter.TryAcquire("a"));
        clock.Now += TimeSpan.FromMinutes(10) - TimeSpan.FromTicks(1);
        Assert.False(limiter.TryAcquire("a"));
        clock.Now += TimeSpan.FromTicks(1);
        Assert.True(limiter.TryAcquire("a"));
    }

    [Fact]
    public void Ctor_NullClock_Throws()
    {
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => new UixWorkaroundRateLimiter(null!, Window));
        Assert.Equal("clock", ex.ParamName);
    }

    [Fact]
    public void TryAcquire_NullId_Throws_AndDoesNotReadTheClock()
    {
        int reads = 0;
        var limiter = new UixWorkaroundRateLimiter(() => { reads++; return TimeSpan.Zero; }, Window);
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => limiter.TryAcquire(null!));
        Assert.Equal("id", ex.ParamName);
        Assert.Equal(0, reads);
    }

    [Fact]
    public void TryAcquire_EmptyId_IsAnOrdinaryKey()
    {
        var (limiter, _) = NewLimiter();
        Assert.True(limiter.TryAcquire(string.Empty));
        Assert.False(limiter.TryAcquire(string.Empty));
    }

    // ---------- Rate limiter: threading ----------

    [Fact]
    public async Task TryAcquire_ManyThreadsSameId_ExactlyOneTrue()
    {
        const int threads = 32;
        const int callsPerThread = 200;
        var (limiter, _) = NewLimiter();
        int trues = 0;
        using var start = new Barrier(threads);

        Task[] tasks = Enumerable.Range(0, threads).Select(_ => Task.Factory.StartNew(() =>
        {
            start.SignalAndWait();
            for (int i = 0; i < callsPerThread; i++)
            {
                if (limiter.TryAcquire("shared"))
                {
                    Interlocked.Increment(ref trues);
                }
            }
        }, TaskCreationOptions.LongRunning)).ToArray();

        await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(1, trues);
    }

    [Fact]
    public async Task TryAcquire_ManyThreadsDistinctIds_EachIdTrueOnce()
    {
        const int threads = 16;
        var (limiter, _) = NewLimiter();
        int[] truesPerId = new int[threads];
        using var start = new Barrier(threads);

        Task[] tasks = Enumerable.Range(0, threads).Select(t => Task.Factory.StartNew(() =>
        {
            start.SignalAndWait();
            for (int i = 0; i < threads * 20; i++)
            {
                int id = i % threads;
                if (limiter.TryAcquire("id-" + id))
                {
                    Interlocked.Increment(ref truesPerId[id]);
                }
            }
        }, TaskCreationOptions.LongRunning)).ToArray();

        await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(30));
        Assert.All(truesPerId, n => Assert.Equal(1, n));
    }

    // ---------- UsedMessage ----------

    [Fact]
    public void UsedMessage_ContainsIdModVersionWorkaroundAndWindow()
    {
        UixWorkaround w = Sample();
        string msg = w.UsedMessage("2.4.0", UixWorkaroundRateLimiter.DefaultWindow);

        Assert.Contains("komet-inplace-gui-texture-update", msg);
        Assert.Contains("komet", msg);
        Assert.Contains("2.4.0", msg);
        Assert.Contains("re-uploaded the texture", msg);
        Assert.Contains("10 min", msg);
        Assert.Equal(
            "[BetterUIX] Compat workaround 'komet-inplace-gui-texture-update' used for komet 2.4.0: re-uploaded the texture. "
            + "(Logged at most once per 10 min per workaround.)",
            msg);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void UsedMessage_NullOrBlankVersion_SaysVersionUnknown(string? version)
    {
        string msg = Sample().UsedMessage(version, Window);
        Assert.Contains("komet (version unknown):", msg);
        Assert.Equal("(version unknown)", UixWorkaround.UnknownVersion);
    }

    [Fact]
    public void UsedMessage_VersionIsTrimmed()
    {
        string msg = Sample().UsedMessage("  2.4.0 ", Window);
        Assert.Contains("komet 2.4.0:", msg);
    }

    [Theory]
    [InlineData("re-uploaded the texture.")]
    [InlineData("re-uploaded the texture")]
    [InlineData("  re-uploaded the texture.  ")]
    [InlineData("re-uploaded the texture...")]
    public void UsedMessage_TrailingPeriodNotDoubled(string ourWorkaround)
    {
        string msg = Sample(ourWorkaround: ourWorkaround).UsedMessage("2.4.0", Window);
        Assert.Contains(": re-uploaded the texture. (Logged", msg);
        Assert.DoesNotContain("..", msg);
    }

    [Theory]
    [InlineData(1, "1 min")]
    [InlineData(60, "60 min")]
    public void UsedMessage_WholeMinutesWindow_ShowsMinutes(int minutes, string expected)
    {
        string msg = Sample().UsedMessage("1", TimeSpan.FromMinutes(minutes));
        Assert.Contains($"once per {expected} per workaround", msg);
    }

    [Fact]
    public void UsedMessage_FractionalMinutesWindow_ShowsSeconds()
    {
        string msg = Sample().UsedMessage("1", TimeSpan.FromSeconds(90));
        Assert.Contains("once per 90 s per workaround", msg);
    }

    [Fact]
    public void UsedMessage_NullWorkaroundText_DoesNotThrow()
    {
        var w = new UixWorkaround("id", "mod", "1.0", null!, null!);
        string msg = w.UsedMessage("1.0", Window);
        Assert.Contains("used for mod 1.0: . (Logged", msg);
    }

    // ---------- MistakeMessage ----------

    [Fact]
    public void MistakeMessage_ContainsModVersionFoundInMistakeAndId()
    {
        UixWorkaround w = Sample();
        string msg = w.MistakeMessage("2.4.0");

        Assert.Contains("komet 2.4.0", msg);
        Assert.Contains("found in komet 2.3.1", msg);
        Assert.Contains("updates a GUI texture in place", msg);
        Assert.Contains("'komet-inplace-gui-texture-update'", msg);
        Assert.Equal(
            "[BetterUIX] komet 2.4.0 bug (found in komet 2.3.1; BetterUIX works around it, "
            + "workaround 'komet-inplace-gui-texture-update'): updates a GUI texture in place.",
            msg);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void MistakeMessage_NullOrBlankVersion_SaysVersionUnknown(string? version)
    {
        string msg = Sample().MistakeMessage(version);
        Assert.StartsWith("[BetterUIX] komet (version unknown) bug (found in komet 2.3.1;", msg);
    }

    [Theory]
    [InlineData("updates a GUI texture in place.")]
    [InlineData("updates a GUI texture in place")]
    [InlineData(" updates a GUI texture in place. ")]
    [InlineData("updates a GUI texture in place..")]
    public void MistakeMessage_TrailingPeriodNotDoubled(string theirMistake)
    {
        string msg = Sample(theirMistake: theirMistake).MistakeMessage("2.4.0");
        Assert.EndsWith("): updates a GUI texture in place.", msg);
        Assert.DoesNotContain("..", msg);
    }

    [Fact]
    public void MistakeMessage_KeepsInnerPeriods()
    {
        string msg = Sample(theirMistake: "calls Foo.Bar() on dispose.").MistakeMessage("2.4.0");
        Assert.EndsWith("): calls Foo.Bar() on dispose.", msg);
    }

    // ---------- Record semantics ----------

    [Fact]
    public void Descriptor_IsValueEqual()
    {
        Assert.Equal(Sample(), Sample());
        Assert.NotEqual(Sample(), Sample(theirMistake: "something else"));
    }
}
