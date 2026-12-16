using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// One vanilla method a BetterUIX replacing prefix skips: <paramref name="BodyOnly"/> true for the replaced method itself (with our prefix
/// sorting last, only its transpilers and inner patches are bypassed: Harmony still runs the other prefixes, postfixes and finalizers), false
/// for a callee the skipped body would have called (every patch kind on it is bypassed).
/// </summary>
internal readonly record struct VanillaSkippedMethod(MethodBase? Method, bool BodyOnly = false);

/// <summary>
/// The CLAUDE.md replacing-prefix rule as a helper: reads <see cref="Harmony.GetPatchInfo"/> of the methods a replacement skips and logs
/// one Notification per foreign Harmony owner per session (<see cref="UixBypassedHooks.Message"/>, gate <see cref="UixBypassedHookLog"/>).
/// Not a yield and not a workaround (the other mod did nothing wrong). Logging only: never throws; a failing check is logged once as a
/// Warning per log and not retried.
/// </summary>
internal static class VanillaBypassedHooks
{
    /// <summary>Marks a log whose check failed (the failure Warning is logged once per log).</summary>
    private const string FailedKey = "\0failed";

    /// <summary>
    /// Reports the foreign patches on <paramref name="skipped"/> (see <see cref="VanillaSkippedMethod"/>) through <paramref name="log"/>.
    /// <paramref name="replacement"/> names the BetterUIX code that skips them ("BetterUIX's character window"), <paramref name="restore"/>
    /// (optional) how to get vanilla back.
    /// </summary>
    public static void Report(ILogger? logger, UixBypassedHookLog log, string replacement, string? restore, IEnumerable<VanillaSkippedMethod> skipped)
    {
        if (logger is null)
        {
            return;
        }
        try
        {
            var hooks = new List<UixBypassedHook>();
            foreach (VanillaSkippedMethod method in skipped)
            {
                Collect(hooks, method.Method, method.BodyOnly);
            }
            foreach (UixBypassedHookGroup group in UixBypassedHooks.ByForeignOwner(hooks))
            {
                if (log.TryReport(group.Owner))
                {
                    logger.Notification("{0}", UixBypassedHooks.Message(replacement, group, restore));
                }
            }
        }
        catch (Exception ex)
        {
            if (log.TryReport(FailedKey))
            {
                logger.Warning("[BetterUIX] {0}: checking other mods' hooks on the skipped vanilla methods failed: {1}", replacement, ex.Message);
            }
        }
    }

    /// <summary>The foreign-or-own patches of <paramref name="method"/> as hooks named <c>Type.Method</c> (own ids are filtered later).</summary>
    internal static void Collect(List<UixBypassedHook> into, MethodBase? method, bool bodyOnly)
    {
        if (method is null || Harmony.GetPatchInfo(method) is not { } info)
        {
            return;
        }
        string name = method.DeclaringType?.Name + "." + method.Name;
        void Add(IEnumerable<Patch>? patches)
        {
            if (patches is null)
            {
                return;
            }
            foreach (Patch patch in patches)
            {
                into.Add(new UixBypassedHook(patch.owner, name));
            }
        }
        Add(info.Transpilers);
        Add(info.InnerPrefixes);
        Add(info.InnerPostfixes);
        if (!bodyOnly)
        {
            Add(info.Prefixes);
            Add(info.Postfixes);
            Add(info.Finalizers);
        }
    }
}
