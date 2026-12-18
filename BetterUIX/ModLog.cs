using System;
using BetterUIX.Controls.Core;
using Vintagestory.API.Common;
using Vintagestory.Client;

namespace BetterUIX;

/// <summary>
/// The mod's log helper (VintageStoryModding style/logging.md rules 1 and 4): every line gets exactly one <c>[BetterUIX] </c> prefix
/// (<see cref="UixLogLine"/>). It wraps the RAW logger - the session's <c>api.Logger</c> once <see cref="Bind"/> ran, else the platform
/// logger (<c>ScreenManager.Platform.Logger</c>: main menu, before or after a world), else the console - never <c>Mod.Logger</c>, which
/// prepends <c>[betteruix] </c> itself. Messages are constant format strings with <c>{n}</c> arguments; a pre-built line passed without
/// arguments is logged literally (stray braces cannot drop it). Null-safe; never throws.
/// </summary>
internal static class ModLog
{
    private static volatile ILogger? session;

    /// <summary>
    /// Binds the session's raw logger (<paramref name="api"/>.Logger) and returns it. Code that still takes an <see cref="ILogger"/> and
    /// writes its own <c>[BetterUIX] </c> prefix gets this logger, so its lines carry one prefix too.
    /// </summary>
    public static ILogger Bind(ICoreAPI api)
    {
        ILogger raw = api.Logger;
        session = raw;
        return raw;
    }

    /// <summary>Forgets the session logger (world exit); later lines go to the platform logger.</summary>
    public static void Unbind() => session = null;

    /// <summary>The raw logger lines go to, or null when no logger exists yet (then lines go to the console).</summary>
    public static ILogger? Raw
    {
        get
        {
            if (session is { } bound)
            {
                return bound;
            }
            try
            {
                return ScreenManager.Platform?.Logger;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    public static void Notification(string format, params object?[] args) => Write(EnumLogType.Notification, format, args);

    public static void Warning(string format, params object?[] args) => Write(EnumLogType.Warning, format, args);

    public static void Error(string format, params object?[] args) => Write(EnumLogType.Error, format, args);

    public static void Debug(string format, params object?[] args) => Write(EnumLogType.Debug, format, args);

    public static void VerboseDebug(string format, params object?[] args) => Write(EnumLogType.VerboseDebug, format, args);

    private static void Write(EnumLogType level, string format, object?[]? args)
    {
        string line;
        try
        {
            line = UixLogLine.Render(format, args);
        }
        catch (Exception)
        {
            line = UixLogLine.Prefix + format;
        }
        try
        {
            if (Raw is { } raw)
            {
                // The finished line is the only argument: the engine's string.Format cannot trip over braces in it.
                raw.Log(level, "{0}", line);
                return;
            }
            Console.WriteLine("[" + level + "] " + line);
        }
        catch (Exception)
        {
            // Logging must never break the caller.
        }
    }
}
