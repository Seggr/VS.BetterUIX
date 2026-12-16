using System;
using System.Collections.Generic;
using System.Linq;

namespace BetterUIX.Controls.Vanilla;

/// <summary>One Harmony patch (any kind) by <paramref name="Owner"/> on a vanilla method that a BetterUIX replacing prefix skips.</summary>
/// <param name="Owner">The Harmony id that owns the patch.</param>
/// <param name="Method">The patched vanilla method, e.g. <c>GuiCompositeSettings.OnGraphicsOptions</c>.</param>
public sealed record UixBypassedHook(string? Owner, string Method);

/// <summary>Every skipped vanilla method one foreign owner patches (in first-seen order, no duplicates).</summary>
public sealed record UixBypassedHookGroup(string Owner, IReadOnlyList<string> Methods);

/// <summary>
/// A BetterUIX replacing prefix that skips a vanilla body also skips the vanilla methods that body would have called, and so every
/// other mod's patch on them. Not a yield (nothing changes behaviour) and not a workaround (the other mod does nothing wrong): it is
/// only made visible in the log. Pure: groups the foreign patches per owner and formats the Notification line.
/// </summary>
public static class UixBypassedHooks
{
    /// <summary>Shown for a patch whose owner is blank.</summary>
    public const string UnknownOwner = "(unknown owner)";

    /// <summary>
    /// Harmony ids never reported: BetterUIX's own. BetterMods is a separate mod and is reported like any other (it was left out while
    /// it was believed to add no settings hooks; BetterMods 1.2.10 patches the settings window's header, VS 1.22.7).
    /// </summary>
    public static IReadOnlyList<string> OwnOwners { get; } = new[] { "betteruix.vanilla" };

    /// <summary>True for <see cref="OwnOwners"/> and any other <c>betteruix.*</c> id (case-insensitive).</summary>
    public static bool IsOwn(string? owner)
    {
        if (string.IsNullOrWhiteSpace(owner))
        {
            return false;
        }
        string id = owner.Trim();
        return OwnOwners.Any(o => string.Equals(o, id, StringComparison.OrdinalIgnoreCase))
            || id.StartsWith("betteruix.", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// True when Harmony id <paramref name="owner"/> belongs to mod <paramref name="modId"/>: the id itself or a <c>modId.*</c> sub-id
    /// (case-insensitive, surrounding blanks ignored; e.g. <c>komet</c> / <c>komet.shaders</c> for Komet, not <c>kometextra</c>).
    /// False for a blank owner or mod id.
    /// </summary>
    public static bool IsOwnedBy(string? owner, string? modId)
    {
        if (string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(modId))
        {
            return false;
        }
        string id = owner.Trim();
        string mod = modId.Trim();
        return string.Equals(id, mod, StringComparison.OrdinalIgnoreCase) || id.StartsWith(mod + ".", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The foreign patches grouped per owner (owners in first-seen order, ordinal as Harmony compares ids; each owner's methods
    /// distinct in first-seen order). Own owners (<see cref="IsOwn"/>) are left out; a blank owner is <see cref="UnknownOwner"/>.
    /// </summary>
    public static IReadOnlyList<UixBypassedHookGroup> ByForeignOwner(IEnumerable<UixBypassedHook?>? hooks)
    {
        var order = new List<string>();
        var methods = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (UixBypassedHook? hook in hooks ?? Enumerable.Empty<UixBypassedHook?>())
        {
            if (hook is null || string.IsNullOrWhiteSpace(hook.Method) || IsOwn(hook.Owner))
            {
                continue;
            }
            string owner = string.IsNullOrWhiteSpace(hook.Owner) ? UnknownOwner : hook.Owner.Trim();
            if (!methods.TryGetValue(owner, out List<string>? list))
            {
                list = new List<string>();
                methods[owner] = list;
                order.Add(owner);
            }
            if (!list.Contains(hook.Method, StringComparer.Ordinal))
            {
                list.Add(hook.Method);
            }
        }
        return order.Select(o => new UixBypassedHookGroup(o, methods[o])).ToArray();
    }

    /// <summary>
    /// The Notification line for one owner: who patches what, that <paramref name="replacement"/> never calls it, how to get the vanilla
    /// window back (<paramref name="restore"/>, optional) and an owner-specific <paramref name="hint"/> (optional).
    /// </summary>
    public static string Message(string replacement, UixBypassedHookGroup group, string? restore = null, string? hint = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        bool one = group.Methods.Count == 1;
        string text = $"[BetterUIX] '{group.Owner}' patches {string.Join(", ", group.Methods)}; {Trim(replacement)} replaces the vanilla "
            + $"code that calls {(one ? "that method" : "those methods")}, so {(one ? "this hook does" : "these hooks do")} not run while it is used.";
        if (!string.IsNullOrWhiteSpace(restore))
        {
            text += " " + Trim(restore) + ".";
        }
        if (!string.IsNullOrWhiteSpace(hint))
        {
            text += " " + Trim(hint) + ".";
        }
        return text;
    }

    /// <summary>
    /// The Notification line for one owner whose hooks a BetterUIX skip-original prefix DEFERS rather than bypasses: the vanilla code that
    /// calls them is skipped while <paramref name="replacement"/> batches and runs once afterwards, so they run once per batch (for the
    /// last change only) instead of once per change. <paramref name="restore"/> (optional) says how to get vanilla behaviour back.
    /// </summary>
    public static string CoalescedMessage(string replacement, UixBypassedHookGroup group, string? restore = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        bool one = group.Methods.Count == 1;
        string text = $"[BetterUIX] '{group.Owner}' patches {string.Join(", ", group.Methods)}; {Trim(replacement)} defers the vanilla code "
            + $"that calls {(one ? "that method" : "those methods")} and runs it once afterwards, so {(one ? "this hook runs" : "these hooks run")} "
            + "once per batch (for the last change only) instead of once per change.";
        if (!string.IsNullOrWhiteSpace(restore))
        {
            text += " " + Trim(restore) + ".";
        }
        return text;
    }

    /// <summary>
    /// The Notification line for one owner whose hooks made a BetterUIX replacement STEP ASIDE (yield mode: vanilla runs, so the hooks
    /// do too): <c>[BetterUIX] Stepped aside for &lt;owner&gt;'s &lt;hooks&gt; on &lt;methods&gt;: &lt;outcome&gt;, so this hook runs /
    /// these hooks run.</c> plus an optional <paramref name="hint"/> (how to apply BetterUIX anyway). <paramref name="hooks"/> names the
    /// kind ("slot drawing hooks"), <paramref name="outcome"/> what the player sees ("slot grids draw like vanilla").
    /// </summary>
    public static string SteppedAsideMessage(string hooks, UixBypassedHookGroup group, string outcome, string? hint = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        bool one = group.Methods.Count == 1;
        string text = $"[BetterUIX] Stepped aside for {group.Owner}'s {Trim(hooks)} on {string.Join(", ", group.Methods)}: {Trim(outcome)}, "
            + $"so {(one ? "this hook runs" : "these hooks run")}.";
        if (!string.IsNullOrWhiteSpace(hint))
        {
            text += " " + Capitalize(Trim(hint)) + ".";
        }
        return text;
    }

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private static string Trim(string? text) => (text ?? string.Empty).Trim().TrimEnd('.');
}

/// <summary>Pure, thread-safe "once per owner" gate for <see cref="UixBypassedHooks"/> Notifications; <see cref="Reset"/> per session.</summary>
public sealed class UixBypassedHookLog
{
    private readonly HashSet<string> reported = new(StringComparer.Ordinal);
    private readonly object gate = new();

    /// <summary>True the first time <paramref name="owner"/> is seen since the last <see cref="Reset"/>; false after (and for null).</summary>
    public bool TryReport(string? owner)
    {
        if (owner is null)
        {
            return false;
        }
        lock (gate)
        {
            return reported.Add(owner);
        }
    }

    public void Reset()
    {
        lock (gate)
        {
            reported.Clear();
        }
    }
}
