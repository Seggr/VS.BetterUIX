using System;
using System.Collections.Concurrent;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Common;

namespace BetterUIX.Compat;

/// <summary>
/// Workarounds for OTHER mods' mistakes (descriptor: <see cref="UixWorkaround"/>). Not the yield mode (<c>VanillaCompat</c>): stepping
/// aside for a mod that replaces the same UI is not a workaround and logs no error. Rules, for every workaround:
/// <list type="bullet">
/// <item>gate it on <see cref="IsActive"/> (the offending mod is loaded); without that mod BetterUIX behaves as vanilla, never
/// adopting the other mod's bug-avoidance as its default;</item>
/// <item>call <see cref="Used"/> each time the workaround actually changes what happens: per workaround id at most once per
/// <see cref="UixWorkaroundRateLimiter.DefaultWindow"/>, one Notification (what we did) and one Error (what THEY do wrong), both
/// naming the mod id and version;</item>
/// <item>the workaround's code comment names the mod version it was found in (also <see cref="UixWorkaround.FoundInVersion"/>).</item>
/// </list>
/// <see cref="Init"/> at each session start (before any workaround asks). Thread-safe; nothing here throws.
/// </summary>
internal static class ModCompat
{
    private static readonly UixWorkaroundRateLimiter Limiter = new();
    private static readonly ConcurrentDictionary<string, ModState> Mods = new(StringComparer.OrdinalIgnoreCase);
    private static volatile ICoreAPI? api;
    private static volatile ILogger? logger;

    /// <summary>Binds the session's API and logger and forgets the previous session's mod lookups. The rate-limit windows persist.</summary>
    public static void Init(ICoreAPI coreApi, ILogger sessionLogger)
    {
        api = coreApi;
        logger = sessionLogger;
        Mods.Clear();
    }

    /// <summary>Whether <paramref name="modId"/> is loaded and enabled this session (cached per session; a failed lookup is false).</summary>
    public static bool IsActive(string modId) => State(modId).Loaded;

    /// <summary>The loaded version of <paramref name="modId"/> (modinfo), or null when it is not loaded or unknown (cached like <see cref="IsActive"/>).</summary>
    public static string? VersionOf(string modId) => State(modId).Version;

    /// <summary>
    /// Logs one use of <paramref name="workaround"/> (rate-limited per <see cref="UixWorkaround.Id"/>): a Notification with what we
    /// did and an Error with what the offending mod does wrong. <paramref name="logOverride"/>: a logger for paths that run after the
    /// session's mod logger is gone (session end). Never throws.
    /// </summary>
    public static void Used(UixWorkaround workaround, ILogger? logOverride = null)
    {
        try
        {
            ILogger? log = logOverride ?? logger;
            if (workaround is null || log is null || !Limiter.TryAcquire(workaround.Id))
            {
                return;
            }
            string? version = State(workaround.OffendingModId).Version;
            log.Notification("{0}", workaround.UsedMessage(version, Limiter.Window));
            log.Error("{0}", workaround.MistakeMessage(version));
        }
        catch (Exception)
        {
            // Logging a workaround must never break the path it runs on.
        }
    }

    private static ModState State(string modId)
    {
        if (string.IsNullOrWhiteSpace(modId) || api is null)
        {
            // No session bound yet: not cached, so the first lookup after Init is a real one.
            return ModState.Missing;
        }
        try
        {
            return Mods.GetOrAdd(modId, Lookup);
        }
        catch (Exception)
        {
            return ModState.Missing;
        }
    }

    private static ModState Lookup(string modId)
    {
        ICoreAPI? current = api;
        if (current is null)
        {
            return ModState.Missing;
        }
        try
        {
            if (!current.ModLoader.IsModEnabled(modId))
            {
                return ModState.Missing;
            }
            return new ModState(true, current.ModLoader.GetMod(modId)?.Info?.Version);
        }
        catch (Exception)
        {
            // A lookup failure means "not known as loaded": vanilla behaviour.
            return ModState.Missing;
        }
    }

    private sealed record ModState(bool Loaded, string? Version)
    {
        public static ModState Missing { get; } = new(false, null);
    }
}
