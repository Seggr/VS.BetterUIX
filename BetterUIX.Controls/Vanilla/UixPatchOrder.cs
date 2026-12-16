using System;
using System.Collections.Generic;
using System.Linq;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// One Harmony prefix on a method, as Harmony orders it (Harmony-free copy of <c>HarmonyLib.Patch</c>'s ordering fields).
/// </summary>
/// <param name="Owner">The Harmony id that owns the prefix.</param>
/// <param name="Priority">Harmony priority (<c>Priority.Last</c> = 0, <c>Normal</c> = 400, <c>First</c> = 800): higher runs first.</param>
/// <param name="Index">Registration order on that method (Harmony's <c>Patch.index</c>): lower runs first at equal priority.</param>
/// <param name="Before">Harmony ids this prefix must run before (<c>HarmonyBefore</c>); null = none.</param>
/// <param name="After">Harmony ids this prefix must run after (<c>HarmonyAfter</c>); null = none.</param>
public sealed record UixPrefixSlot(string? Owner, int Priority, int Index, IReadOnlyList<string>? Before = null, IReadOnlyList<string>? After = null);

/// <summary>
/// Which foreign prefixes run before or after a BetterUIX replacing prefix (pure, testable). A prefix that runs BEFORE ours still runs
/// and its <c>__runOriginal</c> is honoured by ours, so it is not bypassed; one that runs AFTER ours meets a skipped original (Harmony 2:
/// a later void prefix still runs on a state that expects vanilla, a later bool / <c>__result</c> / ref prefix is skipped).
/// Mirrors Harmony 2's order for the two prefixes in question: an explicit <c>before</c> / <c>after</c> naming the other owner wins,
/// then higher priority first, then lower index first. Transitive ordering through third owners is not modelled.
/// </summary>
public static class UixPatchOrder
{
    /// <summary>
    /// True when <paramref name="other"/> runs after <paramref name="ours"/>. Equal priority and index (should not happen on one
    /// method) count as after: the conservative answer for a replacing prefix.
    /// </summary>
    public static bool RunsAfter(UixPrefixSlot other, UixPrefixSlot ours)
    {
        ArgumentNullException.ThrowIfNull(other);
        ArgumentNullException.ThrowIfNull(ours);
        if (Names(other.Before, ours.Owner) || Names(ours.After, other.Owner))
        {
            return false;
        }
        if (Names(other.After, ours.Owner) || Names(ours.Before, other.Owner))
        {
            return true;
        }
        if (other.Priority != ours.Priority)
        {
            return other.Priority < ours.Priority;
        }
        return other.Index >= ours.Index;
    }

    /// <summary>
    /// The foreign owners on <paramref name="target"/> (<c>Type.Method</c>) whose every prefix in <paramref name="prefixes"/> runs before
    /// <paramref name="ours"/>, as honoured prefix hooks for <see cref="UixCompatClassifier.Decide"/> (they are no yield reason). An
    /// owner with at least one prefix after ours is not honoured (honouring matches by owner, kind and target). BetterUIX's own ids
    /// (<see cref="UixBypassedHooks.IsOwn"/>) and blank owners are left out; owners trimmed, first-seen order, distinct
    /// (case-insensitive). Null <paramref name="prefixes"/> or <paramref name="ours"/>: empty.
    /// </summary>
    public static IReadOnlyList<UixHonouredHook> EarlierPrefixOwners(IEnumerable<UixPrefixSlot?>? prefixes, UixPrefixSlot? ours, string target)
    {
        if (prefixes is null || ours is null)
        {
            return Array.Empty<UixHonouredHook>();
        }
        var order = new List<string>();
        var earlierOnly = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (UixPrefixSlot? prefix in prefixes)
        {
            if (prefix is null || ReferenceEquals(prefix, ours) || string.IsNullOrWhiteSpace(prefix.Owner) || UixBypassedHooks.IsOwn(prefix.Owner))
            {
                continue;
            }
            string owner = prefix.Owner.Trim();
            bool before = !RunsAfter(prefix, ours);
            if (earlierOnly.TryGetValue(owner, out bool soFar))
            {
                earlierOnly[owner] = soFar && before;
            }
            else
            {
                earlierOnly[owner] = before;
                order.Add(owner);
            }
        }
        return order.Where(o => earlierOnly[o]).Select(o => new UixHonouredHook(o, UixPatchKind.Prefix, target)).ToArray();
    }

    private static bool Names(IReadOnlyList<string>? ids, string? owner)
    {
        if (ids is null || string.IsNullOrWhiteSpace(owner))
        {
            return false;
        }
        string id = owner.Trim();
        foreach (string candidate in ids)
        {
            if (!string.IsNullOrWhiteSpace(candidate) && string.Equals(candidate.Trim(), id, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }
}
