using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The main menu GC catch-up cap (<see cref="UixMainMenuGcCatchUp"/>, key <c>CapMainMenuGcCatchUp</c>): the per-frame clamp itself, and a
/// frame-by-frame model of vanilla 1.22.7's <c>GuiScreenMainRight.ensureLOHCompacted</c> timer (<see cref="VanillaGcTimer"/>) fed with
/// and without the clamp: one long frame after leaving a world no longer chains the forced collections on consecutive frames, and a
/// normal frame rate times them exactly like vanilla.
/// </summary>
public class UixMainMenuGcCatchUpTests
{
    // ---------- Clamp / IsCapped ----------

    [Fact]
    public void MaxFrameSeconds_IsAQuarterSecond()
        => Assert.Equal(0.25f, UixMainMenuGcCatchUp.MaxFrameSeconds);

    [Theory]
    [InlineData(0f)]
    [InlineData(0.016f)]
    [InlineData(1f / 60f)]
    [InlineData(0.1f)]
    [InlineData(0.25f)]
    [InlineData(-0.5f)]
    [InlineData(-14f)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.Epsilon)]
    public void Clamp_UpToMax_Unchanged_NotCapped(float dt)
    {
        Assert.Equal(dt, UixMainMenuGcCatchUp.Clamp(dt));
        Assert.False(UixMainMenuGcCatchUp.IsCapped(dt));
    }

    [Fact]
    public void Clamp_NegativeZero_KeepsItsSign()
    {
        float r = UixMainMenuGcCatchUp.Clamp(-0f);
        Assert.Equal(0f, r);
        Assert.True(float.IsNegative(r));
        Assert.False(UixMainMenuGcCatchUp.IsCapped(-0f));
    }

    [Theory]
    [InlineData(0.2501f)]
    [InlineData(0.26f)]
    [InlineData(1f)]
    [InlineData(3f)]
    [InlineData(14f)]
    [InlineData(float.MaxValue)]
    [InlineData(float.PositiveInfinity)]
    public void Clamp_AboveMax_CapsToMax_IsCapped(float dt)
    {
        Assert.Equal(UixMainMenuGcCatchUp.MaxFrameSeconds, UixMainMenuGcCatchUp.Clamp(dt));
        Assert.True(UixMainMenuGcCatchUp.IsCapped(dt));
    }

    [Fact]
    public void Clamp_NextFloatAboveMax_IsCapped()
    {
        float above = MathF.BitIncrement(UixMainMenuGcCatchUp.MaxFrameSeconds);
        Assert.Equal(UixMainMenuGcCatchUp.MaxFrameSeconds, UixMainMenuGcCatchUp.Clamp(above));
        Assert.True(UixMainMenuGcCatchUp.IsCapped(above));
    }

    [Fact]
    public void Clamp_NaN_StaysNaN_NotCapped()
    {
        Assert.True(float.IsNaN(UixMainMenuGcCatchUp.Clamp(float.NaN)));
        Assert.False(UixMainMenuGcCatchUp.IsCapped(float.NaN));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(-1f)]
    [InlineData(0f)]
    [InlineData(0.016f)]
    [InlineData(0.25f)]
    [InlineData(0.2501f)]
    [InlineData(14f)]
    [InlineData(float.PositiveInfinity)]
    public void IsCapped_ExactlyWhenClampChangesTheValue(float dt)
    {
        float r = UixMainMenuGcCatchUp.Clamp(dt);
        bool changed = !(float.IsNaN(dt) && float.IsNaN(r)) && !r.Equals(dt);
        Assert.Equal(changed, UixMainMenuGcCatchUp.IsCapped(dt));
        Assert.True(float.IsNaN(r) || r <= UixMainMenuGcCatchUp.MaxFrameSeconds);
    }

    // ---------- Simulation of vanilla's timer ----------

    /// <summary>
    /// Vanilla 1.22.7 <c>GuiScreenMainRight</c> (decompiled, lines 31-36 and 92-111): <c>gcCollectAccum</c> starts at -2 (field
    /// initialiser), <c>OnScreenLoaded</c> sets attempts 0 and accum -5; <c>ensureLOHCompacted(dt)</c> returns at once on the connecting /
    /// exiting screens or once attempts &gt; 6, else reads the heap (MB), adds dt, and when accum &gt; 1 and the heap is over 300 MB it
    /// collects (only with RAM optimisation on), resets accum to 0 and counts an attempt (with or without the collection).
    /// </summary>
    private sealed class VanillaGcTimer
    {
        private const int ThresholdMb = 300;

        public float Accum { get; private set; } = -2f;

        public int Attempts { get; private set; }

        public void OnScreenLoaded()
        {
            Attempts = 0;
            Accum = -5f;
        }

        /// <summary>One <c>ensureLOHCompacted(dt)</c> call; true when it reached the collect branch (an attempt).</summary>
        public bool Ensure(float dt, long heapMb = 400, bool connectingOrExiting = false)
        {
            if (connectingOrExiting || Attempts > 6)
            {
                return false;
            }
            long mb = heapMb;
            Accum += dt;
            if (Accum > 1f && mb > ThresholdMb)
            {
                Accum = 0f;
                Attempts++;
                return true;
            }
            return false;
        }
    }

    /// <summary>The 1-based frame numbers on which the timer collected, for the frame times <paramref name="frames"/>.</summary>
    private static List<int> Collections(IEnumerable<float> frames, bool clamp, long heapMb = 400)
    {
        var timer = new VanillaGcTimer();
        timer.OnScreenLoaded();
        var hits = new List<int>();
        int n = 0;
        foreach (float dt in frames)
        {
            n++;
            if (timer.Ensure(clamp ? UixMainMenuGcCatchUp.Clamp(dt) : dt, heapMb))
            {
                hits.Add(n);
            }
        }
        return hits;
    }

    /// <summary>The exit freeze (14 s) then one 3 s frame per collection, <paramref name="count"/> frames in all.</summary>
    private static IEnumerable<float> ExitFreezeThenLongFrames(int count)
        => new[] { 14f }.Concat(Enumerable.Repeat(3f, count - 1));

    private static bool AnyConsecutive(IReadOnlyList<int> hits) => hits.Zip(hits.Skip(1), (a, b) => b - a).Any(gap => gap <= 1);

    [Fact]
    public void Model_FieldInitialiserAndScreenLoaded_MatchVanilla()
    {
        var timer = new VanillaGcTimer();
        Assert.Equal(-2f, timer.Accum);
        timer.OnScreenLoaded();
        Assert.Equal(-5f, timer.Accum);
        Assert.Equal(0, timer.Attempts);
    }

    [Fact]
    public void Model_HeapThresholdIsStrict_ConnectingScreenSkipsTheAdd()
    {
        var timer = new VanillaGcTimer();
        timer.OnScreenLoaded();
        Assert.False(timer.Ensure(14f, heapMb: 300)); // exactly 300 MB is not over the threshold
        Assert.Equal(9f, timer.Accum);
        Assert.False(timer.Ensure(14f, connectingOrExiting: true));
        Assert.Equal(9f, timer.Accum);
        Assert.True(timer.Ensure(0f, heapMb: 301));
        Assert.Equal(0f, timer.Accum);
    }

    [Fact]
    public void Model_AtMostSevenAttempts()
    {
        List<int> hits = Collections(Enumerable.Repeat(3f, 50), clamp: false);
        Assert.Equal(7, hits.Count);
    }

    [Fact]
    public void WithoutClamp_ExitFreeze_CollectsOnTheFirstFrame_ThenOnConsecutiveFrames()
    {
        List<int> hits = Collections(ExitFreezeThenLongFrames(40), clamp: false);

        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7 }, hits);
        Assert.True(AnyConsecutive(hits));
    }

    [Fact]
    public void WithClamp_ExitFreeze_KeepsTheGrace_NeverConsecutive()
    {
        List<int> hits = Collections(ExitFreezeThenLongFrames(80), clamp: true);

        // -5 s + 0.25 s per frame passes 1 s on frame 25 (frame 24 lands on exactly 1, not over it); then every 5th frame (0 -> 1.25).
        Assert.Equal(new[] { 25, 30, 35, 40, 45, 50, 55 }, hits);
        Assert.False(AnyConsecutive(hits));
        Assert.All(hits.Zip(hits.Skip(1), (a, b) => b - a), gap => Assert.True(gap >= 5, $"gap {gap}"));
    }

    [Fact]
    public void WithClamp_OneLongFrame_CannotSkipTheGrace()
    {
        // A single freeze in the middle of a normal 60 fps menu: vanilla collects on that frame, the clamp does not.
        float[] frames = Enumerable.Repeat(1f / 60f, 30).Append(14f).Concat(Enumerable.Repeat(1f / 60f, 30)).ToArray();

        Assert.Equal(new[] { 31 }, Collections(frames, clamp: false));
        Assert.Empty(Collections(frames, clamp: true));
    }

    [Theory]
    [InlineData(60)]
    [InlineData(144)]
    [InlineData(30)]
    [InlineData(10)]
    [InlineData(4)]
    public void WithClamp_SteadyFrameRate_TimingIdenticalToVanilla(int fps)
    {
        float dt = 1f / fps;
        float[] frames = Enumerable.Repeat(dt, fps * 120).ToArray(); // two minutes

        List<int> vanilla = Collections(frames, clamp: false);
        List<int> capped = Collections(frames, clamp: true);

        Assert.Equal(7, vanilla.Count);
        Assert.Equal(vanilla, capped);
    }

    [Fact]
    public void WithClamp_60Fps_FrameByFrameAccumulatorIdentical()
    {
        var plain = new VanillaGcTimer();
        var capped = new VanillaGcTimer();
        plain.OnScreenLoaded();
        capped.OnScreenLoaded();
        const float dt = 1f / 60f;
        for (int i = 0; i < 60 * 60; i++)
        {
            Assert.Equal(plain.Ensure(dt), capped.Ensure(UixMainMenuGcCatchUp.Clamp(dt)));
            Assert.Equal(plain.Accum, capped.Accum);
            Assert.Equal(plain.Attempts, capped.Attempts);
        }
    }

    [Fact]
    public void WithClamp_UniformlySlowMenu_StillReachesVanillasCompaction()
    {
        // One hitch after another (every frame 3 s): the clamped timer still makes all seven attempts, just paced.
        List<int> hits = Collections(Enumerable.Repeat(3f, 100), clamp: true);
        Assert.Equal(7, hits.Count);
        Assert.False(AnyConsecutive(hits));
    }

    [Fact]
    public void WithClamp_NaNFrame_SameAsVanilla()
    {
        float[] frames = new[] { float.NaN }.Concat(Enumerable.Repeat(1f, 20)).ToArray();
        Assert.Equal(Collections(frames, clamp: false), Collections(frames, clamp: true));
    }
}
