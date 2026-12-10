using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>One patch method of a Harmony id on one original method: the unit an owner of the shared id records and removes.</summary>
internal readonly record struct OwnedPatch(MethodBase Original, MethodInfo Patch);

/// <summary>
/// The log-and-fall-back step shared by every vanilla UI patch, usable without a game API: the in-game <see cref="VanillaUiHost"/>
/// and the process-lifetime main menu host (<see cref="MainMenu.MainMenuHost"/>, which runs before any world, without
/// <c>ICoreAPI</c>) both apply their patches through <see cref="TryPatch"/>. Deliberately references no VSSurvivalMod /
/// VSEssentials type, so the main menu's early-load path does not make the JIT load those dlls.
/// <para>
/// Both hosts (and the Mods screen's shared patches, and <see cref="FocusOverlayPatch"/>) use the one id
/// <see cref="VanillaUiHost.HarmonyId"/>, and some vanilla methods are patched by more than one of them (TODO-0295: the dialog
/// background, inset, text button and scrollbar draws are patched by the in-game restyle and the Mods screen). So a host never removes
/// its patches by id: <see cref="TryPatch"/> records the exact patch entries each apply step added (<see cref="UixPatchOwnership.Added{T}"/>)
/// and <see cref="Unpatch"/> removes exactly those.
/// </para>
/// </summary>
internal static class VanillaUiPatching
{
    /// <summary>
    /// Runs <paramref name="apply"/>, which patches and returns the patched methods (it must undo its own partial patches before
    /// throwing), or null / empty when it decided not to patch (it logs why). Logs the outcome; any exception is logged as a
    /// warning and that piece of UI stays vanilla. Returns the patched methods, or null. With <paramref name="owned"/>, the patch entries
    /// of the harmony's id that the step added to the returned methods are appended to it (for <see cref="Unpatch"/>); patches the step
    /// applied to methods it does not return (self-managed shared patches) are not recorded.
    /// </summary>
    public static IReadOnlyList<MethodBase>? TryPatch(Harmony harmony, ILogger logger, string name,
        System.Func<Harmony, ILogger, IReadOnlyList<MethodBase>?> apply, List<OwnedPatch>? owned = null)
    {
        ArgumentNullException.ThrowIfNull(harmony);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(apply);
        try
        {
            List<OwnedPatch>? before = owned is null ? null : PatchesOf(harmony.Id, Harmony.GetAllPatchedMethods());
            IReadOnlyList<MethodBase>? originals = apply(harmony, logger);
            if (originals is null || originals.Count == 0)
            {
                return null;
            }
            if (owned is not null)
            {
                owned.AddRange(UixPatchOwnership.Added(before!, PatchesOf(harmony.Id, originals)));
            }
            logger.Notification("[BetterUIX] Vanilla UI patch '{0}' applied ({1}).", name,
                string.Join(", ", originals.Select(m => m.DeclaringType?.Name + "." + m.Name)));
            return originals;
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Vanilla UI patch '{0}' failed; keeping the vanilla UI: {1}", name, ex);
            return null;
        }
    }

    /// <summary>
    /// Removes exactly the <paramref name="owned"/> patch entries, never another owner's patches of the same id. Per method: when every
    /// patch of the id still on it is owned, one <c>Unpatch(original, All, id)</c>; else <c>Unpatch(original, patchMethod)</c> per owned
    /// patch method still present. Entries someone else already removed are skipped. Logs failures (naming <paramref name="what"/>);
    /// never throws.
    /// </summary>
    public static void Unpatch(Harmony harmony, ILogger logger, IReadOnlyList<OwnedPatch> owned, string what)
    {
        ArgumentNullException.ThrowIfNull(harmony);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(owned);
        foreach (IGrouping<MethodBase, OwnedPatch> group in owned.GroupBy(p => p.Original))
        {
            MethodBase original = group.Key;
            try
            {
                List<OwnedPatch> present = PatchesOf(harmony.Id, new[] { original });
                if (present.Count == 0)
                {
                    continue;
                }
                if (UixPatchOwnership.OwnsEvery(group, present))
                {
                    harmony.Unpatch(original, HarmonyPatchType.All, harmony.Id);
                    continue;
                }
                foreach (MethodInfo patch in group.Select(p => p.Patch).Distinct())
                {
                    if (present.Any(p => p.Patch == patch))
                    {
                        harmony.Unpatch(original, patch);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.Warning("[BetterUIX] Could not remove the {0} patch of {1}.{2}: {3}",
                    what, original.DeclaringType?.Name, original.Name, ex.Message);
            }
        }
    }

    /// <summary>
    /// Rollback of a partly applied step: removes from <paramref name="originals"/> every patch of the harmony's id whose patch method is
    /// declared by <paramref name="patchClass"/> (the step's own class), leaving the other owners' patches of the id on the same methods.
    /// Best effort per method; never throws.
    /// </summary>
    public static void RollBack(Harmony harmony, IEnumerable<MethodBase> originals, Type patchClass)
    {
        ArgumentNullException.ThrowIfNull(patchClass);
        RollBack(harmony, originals, new[] { patchClass });
    }

    /// <summary>
    /// <see cref="RollBack(Harmony, IEnumerable{MethodBase}, Type)"/> for a step whose patch methods live in several classes: removes from
    /// <paramref name="originals"/> every patch of the harmony's id declared by one of <paramref name="patchClasses"/>. Best effort; never throws.
    /// </summary>
    public static void RollBack(Harmony harmony, IEnumerable<MethodBase> originals, IReadOnlyCollection<Type> patchClasses)
    {
        ArgumentNullException.ThrowIfNull(harmony);
        ArgumentNullException.ThrowIfNull(originals);
        ArgumentNullException.ThrowIfNull(patchClasses);
        foreach (MethodBase original in originals.Distinct().ToArray())
        {
            try
            {
                foreach (MethodInfo patch in PatchesOf(harmony.Id, new[] { original })
                    .Where(p => p.Patch.DeclaringType is { } owner && patchClasses.Contains(owner)).Select(p => p.Patch).Distinct())
                {
                    harmony.Unpatch(original, patch);
                }
            }
            catch (Exception)
            {
                // Best effort: the caller rethrows its own failure, which is what gets logged.
            }
        }
    }

    /// <summary>Every patch entry of <paramref name="harmonyId"/> on <paramref name="originals"/> (each original once), all patch kinds.</summary>
    public static List<OwnedPatch> PatchesOf(string harmonyId, IEnumerable<MethodBase> originals)
    {
        var entries = new List<OwnedPatch>();
        foreach (MethodBase original in originals.Distinct())
        {
            Patches? info = Harmony.GetPatchInfo(original);
            if (info is null)
            {
                continue;
            }
            Collect(entries, original, info.Prefixes, harmonyId);
            Collect(entries, original, info.Postfixes, harmonyId);
            Collect(entries, original, info.Transpilers, harmonyId);
            Collect(entries, original, info.Finalizers, harmonyId);
            Collect(entries, original, info.InnerPrefixes, harmonyId);
            Collect(entries, original, info.InnerPostfixes, harmonyId);
        }
        return entries;
    }

    private static void Collect(List<OwnedPatch> entries, MethodBase original, IEnumerable<Patch>? patches, string harmonyId)
    {
        if (patches is null)
        {
            return;
        }
        foreach (Patch patch in patches)
        {
            if (patch.owner == harmonyId && patch.PatchMethod is { } method)
            {
                entries.Add(new OwnedPatch(original, method));
            }
        }
    }
}
