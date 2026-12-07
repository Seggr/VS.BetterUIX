using System;
using System.Collections.Generic;

namespace BetterUIX.Api;

/// <summary>
/// Pure, thread-safe rolling-window rate limiter keyed by mod id: at most <see cref="MaxPerWindow"/> acquisitions per key within
/// any <see cref="WindowSeconds"/> span. Time is passed in (seconds on any monotonic clock), so it is deterministic.
/// </summary>
public sealed class UixApiRateLimiter
{
    private readonly Dictionary<string, KeyState> keys = new(StringComparer.Ordinal);
    private readonly object gate = new();

    /// <param name="maxPerWindow">Acquisitions allowed per key per window (at least 1).</param>
    /// <param name="windowSeconds">Window length in seconds (positive; NaN or less gives 1).</param>
    public UixApiRateLimiter(int maxPerWindow, double windowSeconds)
    {
        MaxPerWindow = Math.Max(1, maxPerWindow);
        WindowSeconds = double.IsNaN(windowSeconds) || windowSeconds <= 0 ? 1 : windowSeconds;
    }

    public int MaxPerWindow { get; }

    public double WindowSeconds { get; }

    /// <summary>Takes one slot for <paramref name="key"/> at <paramref name="nowSeconds"/>; false when the window is full.</summary>
    public bool TryAcquire(string key, double nowSeconds) => TryAcquire(key, nowSeconds, out _);

    /// <summary>
    /// Takes one slot for <paramref name="key"/> at <paramref name="nowSeconds"/>; false when the window is full (the call is dropped).
    /// <paramref name="reportDrop"/> is true for the first drop of a key and then at most once per <see cref="WindowSeconds"/>, so
    /// the caller can log "dropped" without flooding the log.
    /// </summary>
    public bool TryAcquire(string key, double nowSeconds, out bool reportDrop)
    {
        ArgumentNullException.ThrowIfNull(key);
        reportDrop = false;
        lock (gate)
        {
            if (!keys.TryGetValue(key, out KeyState? state))
            {
                state = new KeyState();
                keys[key] = state;
            }
            double cutoff = nowSeconds - WindowSeconds;
            while (state.Times.Count > 0 && state.Times.Peek() <= cutoff)
            {
                state.Times.Dequeue();
            }
            if (state.Times.Count < MaxPerWindow)
            {
                state.Times.Enqueue(nowSeconds);
                return true;
            }
            if (state.LastReport is not { } last || nowSeconds - last >= WindowSeconds)
            {
                state.LastReport = nowSeconds;
                reportDrop = true;
            }
            return false;
        }
    }

    /// <summary>Slots used by <paramref name="key"/> in the window ending at <paramref name="nowSeconds"/>.</summary>
    public int Used(string key, double nowSeconds)
    {
        ArgumentNullException.ThrowIfNull(key);
        lock (gate)
        {
            if (!keys.TryGetValue(key, out KeyState? state))
            {
                return 0;
            }
            double cutoff = nowSeconds - WindowSeconds;
            int n = 0;
            foreach (double t in state.Times)
            {
                if (t > cutoff)
                {
                    n++;
                }
            }
            return n;
        }
    }

    /// <summary>Forgets every key.</summary>
    public void Reset()
    {
        lock (gate)
        {
            keys.Clear();
        }
    }

    private sealed class KeyState
    {
        public Queue<double> Times { get; } = new();

        public double? LastReport { get; set; }
    }
}
