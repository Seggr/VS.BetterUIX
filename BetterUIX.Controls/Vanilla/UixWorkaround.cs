using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// One workaround for ANOTHER mod's mistake (not a yield: yielding to a mod that replaces the same UI is <see cref="UixCompatClassifier"/>'s
/// job). The mod side (<c>BetterUIX.Compat.ModCompat</c>) gates the workaround on <see cref="OffendingModId"/> being loaded (without it:
/// vanilla behaviour) and logs every actual use through <see cref="UsedMessage"/> + <see cref="MistakeMessage"/>, rate-limited per
/// <see cref="Id"/> (<see cref="UixWorkaroundRateLimiter"/>). Pure; the messages are plain text (log them as a <c>{0}</c> argument).
/// </summary>
/// <param name="Id">Stable workaround id (the rate-limit key), e.g. <c>komet-inplace-gui-texture-update</c>.</param>
/// <param name="OffendingModId">The modinfo id of the mod whose mistake this works around.</param>
/// <param name="FoundInVersion">The offending mod's version the mistake was found in.</param>
/// <param name="TheirMistake">Precisely what the other mod does wrong (one sentence, no trailing period needed).</param>
/// <param name="OurWorkaround">What BetterUIX does instead while the mod is loaded.</param>
public sealed record UixWorkaround(string Id, string OffendingModId, string FoundInVersion, string TheirMistake, string OurWorkaround)
{
    /// <summary>Shown for a version that could not be read.</summary>
    public const string UnknownVersion = "(version unknown)";

    /// <summary>The Notification line: which workaround ran, for which mod and version, and what BetterUIX did.</summary>
    public string UsedMessage(string? modVersion, TimeSpan window) =>
        $"[BetterUIX] Compat workaround '{Id}' used for {OffendingModId} {Version(modVersion)}: {Trim(OurWorkaround)}. "
        + $"(Logged at most once per {Minutes(window)} per workaround.)";

    /// <summary>The Error line: names the mod and version and says what IT is doing wrong.</summary>
    public string MistakeMessage(string? modVersion) =>
        $"[BetterUIX] {OffendingModId} {Version(modVersion)} bug (found in {OffendingModId} {FoundInVersion}; BetterUIX works around it, "
        + $"workaround '{Id}'): {Trim(TheirMistake)}.";

    private static string Version(string? version) => string.IsNullOrWhiteSpace(version) ? UnknownVersion : version.Trim();

    private static string Trim(string? text) => (text ?? string.Empty).Trim().TrimEnd('.');

    private static string Minutes(TimeSpan window)
    {
        double minutes = window.TotalMinutes;
        return minutes == Math.Floor(minutes) ? $"{minutes:0} min" : $"{window.TotalSeconds:0.###} s";
    }
}

/// <summary>
/// Pure, thread-safe "at most once per window" gate keyed by workaround id: <see cref="TryAcquire"/> is true for the first call of an id
/// and then again only once <see cref="Window"/> has passed since the last true. The clock is injected (any monotonic time source as a
/// <see cref="TimeSpan"/>), so tests are deterministic; a clock that goes backwards keeps the id closed until it has advanced a full
/// window past the last true.
/// </summary>
public sealed class UixWorkaroundRateLimiter
{
    /// <summary>Ten minutes: the per-workaround log window.</summary>
    public static TimeSpan DefaultWindow { get; } = TimeSpan.FromMinutes(10);

    private readonly Func<TimeSpan> clock;
    private readonly Dictionary<string, TimeSpan> lastAllowed = new(StringComparer.Ordinal);
    private readonly object gate = new();

    /// <summary>A limiter on the process's monotonic clock with <see cref="DefaultWindow"/>.</summary>
    public UixWorkaroundRateLimiter()
        : this(MonotonicNow, DefaultWindow)
    {
    }

    /// <param name="clock">Current time on any monotonic clock.</param>
    /// <param name="window">Minimum time between two true results per id (zero or less gives <see cref="DefaultWindow"/>).</param>
    public UixWorkaroundRateLimiter(Func<TimeSpan> clock, TimeSpan window)
    {
        ArgumentNullException.ThrowIfNull(clock);
        this.clock = clock;
        Window = window > TimeSpan.Zero ? window : DefaultWindow;
    }

    public TimeSpan Window { get; }

    /// <summary>True when <paramref name="id"/> may log now (and starts its window); false while its window is still open.</summary>
    public bool TryAcquire(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        lock (gate)
        {
            TimeSpan now = clock();
            if (lastAllowed.TryGetValue(id, out TimeSpan last) && now - last < Window)
            {
                return false;
            }
            lastAllowed[id] = now;
            return true;
        }
    }

    /// <summary>Forgets every id (each may log again at once).</summary>
    public void Reset()
    {
        lock (gate)
        {
            lastAllowed.Clear();
        }
    }

    private static TimeSpan MonotonicNow() => Stopwatch.GetElapsedTime(0);
}
