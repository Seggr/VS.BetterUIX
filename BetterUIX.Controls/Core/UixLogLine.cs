using System;
using System.Linq;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Builds the text of one BetterUIX log line, pure (the mod's <c>ModLog</c> hands it to the raw logger as the single argument of a
/// <c>"{0}"</c> format, so nothing in it is parsed again). Adds the one <see cref="Prefix"/> (<c>Mod.Logger</c> would add
/// <c>[betteruix] </c> in front of it as well, so the mod never logs through <c>Mod.Logger</c>), formats the message, and never drops it:
/// a message without arguments is taken literally (a stray <c>{</c> or <c>}</c> in a pre-built line stays text), and a malformed
/// format with arguments keeps the format text and lists the arguments instead of throwing.
/// </summary>
public static class UixLogLine
{
    /// <summary>The one prefix of every BetterUIX log line (the modinfo name).</summary>
    public const string Prefix = "[BetterUIX] ";

    /// <summary>
    /// <see cref="Prefix"/> + the formatted message. A message that already starts with <see cref="Prefix"/> is not prefixed twice.
    /// Never throws.
    /// </summary>
    public static string Render(string? format, params object?[]? args)
    {
        string message = Format(format ?? string.Empty, args);
        return message.StartsWith(Prefix, StringComparison.Ordinal) ? message : Prefix + message;
    }

    private static string Format(string format, object?[]? args)
    {
        if (args is null || args.Length == 0)
        {
            return format;
        }
        try
        {
            return string.Format(format, args);
        }
        catch (Exception)
        {
            // A malformed format (FormatException) or an argument whose ToString throws.
            return format + " (args: " + string.Join(", ", args.Select(Describe)) + ")";
        }
    }

    private static string Describe(object? arg)
    {
        try
        {
            return arg?.ToString() ?? "null";
        }
        catch (Exception ex)
        {
            return "<" + arg!.GetType().Name + ".ToString() threw " + ex.GetType().Name + ">";
        }
    }
}
