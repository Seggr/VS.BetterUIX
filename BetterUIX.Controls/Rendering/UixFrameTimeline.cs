using System;
using System.Collections.Generic;

namespace BetterUIX.Controls.Rendering;

/// <summary>
/// The clock of an animated image (GIF / animated WebP): per-frame durations and the loop count, mapped from the time since the
/// animation started to the frame that should show. Pure and allocation-free after construction (the main-menu animated background
/// asks it once per rendered frame).
/// <para>
/// Delays follow the browsers: a frame delay of <see cref="ShortDelayLimitMs"/> ms or less (GIF files often say 0 or 10 ms, meaning
/// "as fast as possible") plays as <see cref="ShortDelayReplacementMs"/> ms, as Chrome and Firefox do. Loop count follows Skia's
/// <c>SKCodec.RepetitionCount</c>: -1 repeats forever (GIF NETSCAPE loop count 0, WebP loop count 0), 0 plays once (a GIF without a
/// loop extension), n repeats n times after the first play (n + 1 plays in all).
/// </para>
/// </summary>
public sealed class UixFrameTimeline
{
    /// <summary>Delays at or below this many ms are treated as "unspecified" (browser behaviour).</summary>
    public const int ShortDelayLimitMs = 10;

    /// <summary>The delay that replaces a delay of <see cref="ShortDelayLimitMs"/> ms or less.</summary>
    public const int ShortDelayReplacementMs = 100;

    /// <summary>Skia's repetition count for "repeat forever" (<c>SKCodec.kRepetitionCountInfinite</c>).</summary>
    public const int RepeatForever = -1;

    private readonly int[] durations;

    /// <summary>End time (exclusive, ms from the start of one play) of each frame: ends[i] = sum of durations[0..i].</summary>
    private readonly long[] ends;

    /// <param name="delaysMs">The raw frame delays in ms as the file gives them, one per frame (at least one).</param>
    /// <param name="repetitionCount">Skia's repetition count (see the class remarks).</param>
    public UixFrameTimeline(IReadOnlyList<int> delaysMs, int repetitionCount)
    {
        ArgumentNullException.ThrowIfNull(delaysMs);
        if (delaysMs.Count == 0)
        {
            throw new ArgumentException("An animation needs at least one frame.", nameof(delaysMs));
        }
        durations = new int[delaysMs.Count];
        ends = new long[delaysMs.Count];
        long total = 0;
        for (int i = 0; i < durations.Length; i++)
        {
            durations[i] = NormalizeDelay(delaysMs[i]);
            total += durations[i];
            ends[i] = total;
        }
        TotalDurationMs = total;
        PlayCount = PlayCountFor(repetitionCount);
    }

    /// <summary>Number of frames.</summary>
    public int FrameCount => durations.Length;

    /// <summary>Length of one play in ms (normalised delays).</summary>
    public long TotalDurationMs { get; }

    /// <summary>How many times the animation plays; 0 = forever.</summary>
    public int PlayCount { get; }

    /// <summary>True when the animation repeats forever.</summary>
    public bool LoopsForever => PlayCount == 0;

    /// <summary>The frame's normalised duration in ms.</summary>
    public int DurationOf(int frame) => durations[frame];

    /// <summary>A file delay as played: <see cref="ShortDelayReplacementMs"/> for <see cref="ShortDelayLimitMs"/> ms or less, else unchanged.</summary>
    public static int NormalizeDelay(int delayMs) => delayMs <= ShortDelayLimitMs ? ShortDelayReplacementMs : delayMs;

    /// <summary>Plays for a Skia repetition count: negative = 0 (forever), n = n + 1 (saturating; int.MaxValue repeats count as forever).</summary>
    public static int PlayCountFor(int repetitionCount)
        => repetitionCount < 0 || repetitionCount == int.MaxValue ? 0 : repetitionCount + 1;

    /// <summary>True once every play is over (never for an animation that repeats forever).</summary>
    public bool IsFinished(long elapsedMs) => !LoopsForever && elapsedMs >= TotalDurationMs * PlayCount;

    /// <summary>
    /// The frame to show <paramref name="elapsedMs"/> ms after the animation started: frame 0 for a negative time, the last frame
    /// once <see cref="IsFinished"/>, else the frame whose time slot contains the time within the current play.
    /// </summary>
    public int FrameAt(long elapsedMs)
    {
        if (elapsedMs <= 0 || durations.Length == 1)
        {
            return 0;
        }
        if (IsFinished(elapsedMs))
        {
            return durations.Length - 1;
        }
        long t = elapsedMs % TotalDurationMs;
        // First frame whose end lies after t (binary search; ends is strictly increasing, every duration is positive).
        int lo = 0;
        int hi = ends.Length - 1;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (ends[mid] > t)
            {
                hi = mid;
            }
            else
            {
                lo = mid + 1;
            }
        }
        return lo;
    }

    /// <summary>The frame after <paramref name="frame"/> in decode order (wraps to 0 after the last).</summary>
    public int NextFrame(int frame) => frame + 1 >= durations.Length ? 0 : frame + 1;
}
