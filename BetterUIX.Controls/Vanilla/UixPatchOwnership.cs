using System;
using System.Collections.Generic;
using System.Linq;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The bookkeeping behind "each owner removes only its own patches" (TODO-0295) as Harmony-free, testable logic. Several owners share
/// the one Harmony id <c>betteruix.vanilla</c> (the in-game host, the main-menu host, the Mods screen's self-managed shared patches, the
/// focus overlay), so an owner must not remove its patches by id: <c>Unpatch(original, HarmonyPatchType.All, id)</c> takes EVERY owner's
/// patches of that id off the method. Instead an owner records the exact patch entries (original + patch method) its apply step added:
/// the id's entries on the patched methods after the step minus the id's entries before it (<see cref="Added{T}"/>, a multiset
/// difference, because Harmony does not de-duplicate), and removes exactly those. <see cref="OwnsEvery{T}"/> tells when the cheaper
/// by-id removal of one method is still exact (every entry of the id there is the owner's).
/// <para>
/// Limit (Harmony's, not this class's): <c>Unpatch(original, patchMethod)</c> removes every copy of that patch method on the method,
/// whoever applied it. Two owners therefore never apply the SAME patch method to the same original; each owner patches with its own
/// methods.
/// </para>
/// </summary>
public static class UixPatchOwnership
{
    /// <summary>
    /// The entries of <paramref name="after"/> not matched by an entry of <paramref name="before"/>, in <paramref name="after"/>'s order:
    /// a multiset difference (an entry present once before and twice after is added once). Entries of <paramref name="before"/> missing
    /// from <paramref name="after"/> (removed by the step) are ignored.
    /// </summary>
    public static List<T> Added<T>(IEnumerable<T> before, IEnumerable<T> after)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        var remaining = new Dictionary<T, int>();
        foreach (T entry in before)
        {
            remaining[entry] = remaining.TryGetValue(entry, out int count) ? count + 1 : 1;
        }
        var added = new List<T>();
        foreach (T entry in after)
        {
            if (remaining.TryGetValue(entry, out int count) && count > 0)
            {
                remaining[entry] = count - 1;
            }
            else
            {
                added.Add(entry);
            }
        }
        return added;
    }

    /// <summary>
    /// True when every entry of <paramref name="present"/> (counted) is one of <paramref name="owned"/>: removing all of
    /// <paramref name="present"/> at once then takes nothing of another owner. True for an empty <paramref name="present"/>.
    /// </summary>
    public static bool OwnsEvery<T>(IEnumerable<T> owned, IEnumerable<T> present)
        where T : notnull
        => Added(owned, present).Count == 0;

    /// <summary>True when every distinct entry of <paramref name="owned"/> is still in <paramref name="present"/> (nobody removed one).</summary>
    public static bool AllPresent<T>(IEnumerable<T> owned, IEnumerable<T> present)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(owned);
        ArgumentNullException.ThrowIfNull(present);
        var set = new HashSet<T>(present);
        return owned.All(set.Contains);
    }
}
