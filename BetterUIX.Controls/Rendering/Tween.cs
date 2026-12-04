using System;

namespace BetterUIX.Controls.Rendering;

/// <summary>
/// Time-based progress of one transition. Advance it with the frame delta in seconds; progress
/// depends only on accumulated time, so it is framerate independent.
/// </summary>
public struct Tween
{
    private Func<float, float>? easing;

    public Tween(float durationSeconds, Func<float, float>? easing)
    {
        DurationSeconds = Math.Max(0f, durationSeconds);
        ElapsedSeconds = 0f;
        this.easing = easing;
    }

    public float DurationSeconds { get; private set; }

    public float ElapsedSeconds { get; private set; }

    /// <summary>Un-eased progress 0..1. A zero-length tween is immediately complete.</summary>
    public readonly float LinearProgress =>
        DurationSeconds <= 0f ? 1f : Math.Clamp(ElapsedSeconds / DurationSeconds, 0f, 1f);

    /// <summary>Eased progress (may leave 0..1 for overshooting curves such as ease-out-back).</summary>
    public readonly float Progress
    {
        get
        {
            float p = LinearProgress;
            if (p >= 1f)
            {
                return 1f;
            }
            return easing is null ? p : easing(p);
        }
    }

    public readonly bool IsComplete => LinearProgress >= 1f;

    /// <summary>Adds elapsed time. Negative or NaN deltas are ignored.</summary>
    public void Advance(float deltaSeconds)
    {
        if (deltaSeconds > 0f && !float.IsNaN(deltaSeconds) && !float.IsInfinity(deltaSeconds))
        {
            ElapsedSeconds = Math.Min(DurationSeconds, ElapsedSeconds + deltaSeconds);
        }
        else if (float.IsPositiveInfinity(deltaSeconds))
        {
            ElapsedSeconds = DurationSeconds;
        }
    }

    public void Complete() => ElapsedSeconds = DurationSeconds;
}
