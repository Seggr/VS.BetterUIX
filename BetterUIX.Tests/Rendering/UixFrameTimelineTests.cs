using System;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Rendering;

/// <summary>
/// The animated-image clock (FEAT-0071): browser-style short-delay normalisation, Skia repetition count to play count, and
/// elapsed time to frame index (boundaries, looping, negative time, held last frame once finished).
/// </summary>
public class UixFrameTimelineTests
{
    // Frames of 100, 200 and 300 ms: slots [0,100) [100,300) [300,600); one play = 600 ms.
    private static readonly int[] Delays = { 100, 200, 300 };

    // ---------- NormalizeDelay ----------

    [Theory]
    [InlineData(0, 100)]
    [InlineData(1, 100)]
    [InlineData(10, 100)]       // at the limit: replaced
    [InlineData(-5, 100)]       // nonsense negative: replaced
    [InlineData(int.MinValue, 100)]
    [InlineData(11, 11)]        // just above the limit: kept
    [InlineData(20, 20)]
    [InlineData(100, 100)]
    [InlineData(1500, 1500)]
    public void NormalizeDelay(int raw, int expected)
    {
        Assert.Equal(expected, UixFrameTimeline.NormalizeDelay(raw));
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(10, UixFrameTimeline.ShortDelayLimitMs);
        Assert.Equal(100, UixFrameTimeline.ShortDelayReplacementMs);
        Assert.Equal(-1, UixFrameTimeline.RepeatForever);
    }

    // ---------- PlayCountFor ----------

    [Theory]
    [InlineData(-1, 0)]                 // Skia infinite
    [InlineData(-2, 0)]                 // any negative: forever
    [InlineData(int.MinValue, 0)]
    [InlineData(int.MaxValue, 0)]       // saturating: forever
    [InlineData(0, 1)]                  // no loop extension: plays once
    [InlineData(1, 2)]
    [InlineData(5, 6)]
    [InlineData(int.MaxValue - 1, int.MaxValue)]
    public void PlayCountFor(int repetitionCount, int expected)
    {
        Assert.Equal(expected, UixFrameTimeline.PlayCountFor(repetitionCount));
    }

    // ---------- Construction ----------

    [Fact]
    public void Ctor_EmptyDelays_Throws()
    {
        var ex = Assert.Throws<ArgumentException>(() => new UixFrameTimeline(Array.Empty<int>(), UixFrameTimeline.RepeatForever));
        Assert.Equal("delaysMs", ex.ParamName);
    }

    [Fact]
    public void Ctor_NullDelays_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new UixFrameTimeline(null!, 0));
    }

    [Fact]
    public void Ctor_NormalisesDurationsAndTotals()
    {
        var t = new UixFrameTimeline(new[] { 0, 10, 11, 250 }, UixFrameTimeline.RepeatForever);
        Assert.Equal(4, t.FrameCount);
        Assert.Equal(100, t.DurationOf(0));
        Assert.Equal(100, t.DurationOf(1));
        Assert.Equal(11, t.DurationOf(2));
        Assert.Equal(250, t.DurationOf(3));
        Assert.Equal(461L, t.TotalDurationMs);
    }

    [Theory]
    [InlineData(-1, 0, true)]
    [InlineData(int.MaxValue, 0, true)]
    [InlineData(0, 1, false)]
    [InlineData(2, 3, false)]
    public void Ctor_PlayCountAndLoopsForever(int repetitionCount, int plays, bool forever)
    {
        var t = new UixFrameTimeline(Delays, repetitionCount);
        Assert.Equal(plays, t.PlayCount);
        Assert.Equal(forever, t.LoopsForever);
    }

    // ---------- FrameAt ----------

    [Theory]
    [InlineData(0L, 0)]
    [InlineData(1L, 0)]
    [InlineData(99L, 0)]
    [InlineData(100L, 1)]   // boundary: next frame starts exactly at the end of the previous
    [InlineData(101L, 1)]
    [InlineData(299L, 1)]
    [InlineData(300L, 2)]
    [InlineData(599L, 2)]
    public void FrameAt_FirstPlay_Boundaries(long elapsed, int expected)
    {
        var t = new UixFrameTimeline(Delays, UixFrameTimeline.RepeatForever);
        Assert.Equal(expected, t.FrameAt(elapsed));
    }

    [Theory]
    [InlineData(600L, 0)]       // wraps to frame 0 at the loop point
    [InlineData(699L, 0)]
    [InlineData(700L, 1)]
    [InlineData(1199L, 2)]
    [InlineData(1200L, 0)]
    [InlineData(6_000_000_350L, 2)]   // far into the run: 350 ms into a play
    public void FrameAt_LoopsForever_Wraps(long elapsed, int expected)
    {
        var t = new UixFrameTimeline(Delays, UixFrameTimeline.RepeatForever);
        Assert.Equal(expected, t.FrameAt(elapsed));
        Assert.False(t.IsFinished(elapsed));
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(-600L)]
    [InlineData(-650L)]
    [InlineData(long.MinValue)]
    public void FrameAt_NegativeTime_FrameZero(long elapsed)
    {
        Assert.Equal(0, new UixFrameTimeline(Delays, UixFrameTimeline.RepeatForever).FrameAt(elapsed));
        Assert.Equal(0, new UixFrameTimeline(Delays, 0).FrameAt(elapsed));
    }

    [Theory]
    [InlineData(599L, 2)]
    [InlineData(600L, 2)]       // finished: holds the last frame instead of wrapping
    [InlineData(650L, 2)]
    [InlineData(10_000L, 2)]
    [InlineData(long.MaxValue, 2)]
    public void FrameAt_PlaysOnce_HoldsLastFrame(long elapsed, int expected)
    {
        var t = new UixFrameTimeline(Delays, 0);
        Assert.Equal(expected, t.FrameAt(elapsed));
    }

    [Theory]
    [InlineData(600L, 0)]       // second play starts
    [InlineData(700L, 1)]
    [InlineData(1199L, 2)]
    [InlineData(1200L, 2)]      // two plays over: hold last
    [InlineData(1300L, 2)]
    public void FrameAt_RepeatOnce_TwoPlaysThenHolds(long elapsed, int expected)
    {
        var t = new UixFrameTimeline(Delays, 1);
        Assert.Equal(expected, t.FrameAt(elapsed));
    }

    [Theory]
    [InlineData(-5L)]
    [InlineData(0L)]
    [InlineData(50L)]
    [InlineData(100L)]
    [InlineData(123_456L)]
    public void FrameAt_SingleFrame_AlwaysZero(long elapsed)
    {
        Assert.Equal(0, new UixFrameTimeline(new[] { 100 }, UixFrameTimeline.RepeatForever).FrameAt(elapsed));
        Assert.Equal(0, new UixFrameTimeline(new[] { 100 }, 0).FrameAt(elapsed));
    }

    [Fact]
    public void FrameAt_UsesNormalisedDelays()
    {
        // 0 ms and 10 ms play as 100 ms each: slots [0,100) [100,200) [200,250).
        var t = new UixFrameTimeline(new[] { 0, 10, 50 }, UixFrameTimeline.RepeatForever);
        Assert.Equal(0, t.FrameAt(99));
        Assert.Equal(1, t.FrameAt(100));
        Assert.Equal(1, t.FrameAt(199));
        Assert.Equal(2, t.FrameAt(200));
        Assert.Equal(2, t.FrameAt(249));
        Assert.Equal(0, t.FrameAt(250));
    }

    [Fact]
    public void FrameAt_ManyFrames_MatchesLinearScan()
    {
        int[] delays = { 20, 0, 70, 33, 150, 5, 90, 41, 60 };
        var t = new UixFrameTimeline(delays, UixFrameTimeline.RepeatForever);
        for (long ms = 0; ms < t.TotalDurationMs * 2; ms++)
        {
            long within = ms % t.TotalDurationMs;
            int expected = 0;
            long end = t.DurationOf(0);
            while (within >= end)
            {
                expected++;
                end += t.DurationOf(expected);
            }
            Assert.Equal(expected, t.FrameAt(ms));
        }
    }

    // ---------- IsFinished ----------

    [Theory]
    [InlineData(0, -1L, false)]
    [InlineData(0, 0L, false)]
    [InlineData(0, 599L, false)]
    [InlineData(0, 600L, true)]     // exactly one play: finished
    [InlineData(0, 601L, true)]
    [InlineData(2, 1799L, false)]   // three plays = 1800 ms
    [InlineData(2, 1800L, true)]
    public void IsFinished_FinitePlays(int repetitionCount, long elapsed, bool expected)
    {
        Assert.Equal(expected, new UixFrameTimeline(Delays, repetitionCount).IsFinished(elapsed));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(600L)]
    [InlineData(long.MaxValue)]
    public void IsFinished_Forever_Never(long elapsed)
    {
        Assert.False(new UixFrameTimeline(Delays, UixFrameTimeline.RepeatForever).IsFinished(elapsed));
        Assert.False(new UixFrameTimeline(Delays, int.MaxValue).IsFinished(elapsed));
    }

    // ---------- NextFrame ----------

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 0)]      // wraps after the last
    public void NextFrame_Wraps(int frame, int expected)
    {
        Assert.Equal(expected, new UixFrameTimeline(Delays, 0).NextFrame(frame));
    }

    [Fact]
    public void NextFrame_SingleFrame_StaysZero()
    {
        Assert.Equal(0, new UixFrameTimeline(new[] { 50 }, 0).NextFrame(0));
    }
}
