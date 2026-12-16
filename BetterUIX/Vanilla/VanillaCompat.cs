using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>One method a yield-mode feature patches, with what it is to the feature (for <see cref="UixCompatClassifier"/>).</summary>
internal readonly record struct CompatTarget(MethodBase Method, UixTargetRole Role);

/// <summary>
/// Yield mode of the in-game host (<see cref="VanillaUiHost.Compat"/>): per feature (<see cref="UixCompatFeatures"/>), BetterUIX applies
/// its change but forfeits to vanilla + the other mod when another mod changes the same target.
/// <list type="bullet">
/// <item><see cref="Begin"/> (host start): resolves the feature's mode (switch false / <c>CompatModes</c> Off = disabled) and its
/// enabled incompatible mods (Auto: yield without patching); returns whether to patch at all;</item>
/// <item><see cref="AddTargets"/> (the patch's Apply): the methods whose foreign patches decide;</item>
/// <item><see cref="Yields"/> (cached) / <see cref="YieldsOnOpen"/> (re-evaluated for dialog features on each open / compose; render-path
/// features stay cached; <see cref="Refresh"/> re-evaluates one on a patch's own throttle): asked by the patches; the decision comes
/// from <see cref="UixCompatClassifier.Decide"/> over
/// <see cref="Harmony.GetPatchInfo"/> of the targets, excluding <see cref="VanillaUiHost.HarmonyId"/>;</item>
/// <item><see cref="EvaluateAll"/> at world join (every mod has started and patched): re-evaluates everything and logs the report.</item>
/// </list>
/// Features are registered during the host's start only; afterwards the table is only read (render threads included), so lookups
/// take no lock. A decision is one reference write.
/// </summary>
internal sealed class VanillaCompat
{
    private readonly Dictionary<string, Feature> features = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Feature> order = new();
    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private readonly UixVanillaUiConfig config;

    public VanillaCompat(ICoreClientAPI api, ILogger logger, UixVanillaUiConfig config)
    {
        this.api = api;
        this.logger = logger;
        this.config = config;
    }

    private sealed class Feature
    {
        public Feature(string id)
        {
            Id = id;
        }

        public string Id { get; }

        public UixCompatMode Mode;
        public bool RenderPath;

        /// <summary>Decided at start for good: disabled, or yielded to an enabled incompatible mod (nothing was patched).</summary>
        public UixCompatDecision? Fixed;

        public readonly List<CompatTarget> Targets = new();

        /// <summary>Extra foreign hooks that are not Harmony patches (event handlers), asked on every evaluation.</summary>
        public readonly List<Func<IEnumerable<UixForeignPatch>>> HookSources = new();

        /// <summary>Foreign hooks BetterUIX reproduces for this feature (compat bridges), asked on every evaluation: never a yield reason.</summary>
        public readonly List<Func<IEnumerable<UixHonouredHook>>> HonouredSources = new();
        public bool Attempted;
        public bool Patched;
        public string? NoOpReason;

        /// <summary>The last runtime decision (null: not evaluated yet).</summary>
        public volatile UixCompatDecision? Decision;

        /// <summary>Every foreign patch behind the last decision when it yielded to patches (empty otherwise); written before Decision.</summary>
        public volatile IReadOnlyList<UixForeignPatch> Conflicts = Array.Empty<UixForeignPatch>();
    }

    /// <summary>Patch helper: a prefix that runs after every other prefix (<c>Priority.Last</c>), so it sees their <c>__runOriginal</c>.</summary>
    public static HarmonyMethod LastPrefix(Type type, string method) => new(type, method) { priority = Priority.Last };

    /// <summary>
    /// Registers <paramref name="id"/> with its switch (<paramref name="enabled"/>) and decides whether it is patched at all: false when
    /// its mode is Off (disabled) or, in Auto, one of its incompatible mods is enabled (yielded, logged). <paramref name="renderPath"/>:
    /// the feature is asked per element / frame, so its decision is cached (evaluated once, re-evaluated at world join).
    /// </summary>
    public bool Begin(string id, bool enabled, bool renderPath = false)
    {
        Feature feature = GetOrAdd(id);
        feature.RenderPath = renderPath;
        feature.Mode = config.CompatModeOf(id, enabled);
        if (feature.Mode == UixCompatMode.Off)
        {
            feature.Fixed = UixCompatDecision.Disabled;
            return false;
        }
        string? hit = HotbarPatch.FindIncompatibleMod(api, config.IncompatibleModsOf(id));
        UixCompatDecision start = UixCompatClassifier.Decide(feature.Mode, null, config.CompatIgnoreOwners,
            hit is null ? null : new[] { hit });
        if (start.Outcome == UixCompatOutcome.Yielded)
        {
            feature.Fixed = start;
            logger.Notification("[BetterUIX] Compat: {0} (not patched; {1}, or remove the mod from \"{2}\").",
                start.Line(id), UixCompatHints.YieldHint(id, VanillaUiConfig.FileName), UixVanillaUiConfigJson.IncompatibleModsKey);
            return false;
        }
        feature.Fixed = null;
        return true;
    }

    /// <summary>Adds the methods whose foreign patches decide <paramref name="id"/> (called by the feature's Apply). Nulls are skipped.</summary>
    public void AddTargets(string id, UixTargetRole role, params MethodBase?[] methods)
    {
        Feature feature = GetOrAdd(id);
        foreach (MethodBase? method in methods)
        {
            if (method is not null && !feature.Targets.Contains(new CompatTarget(method, role)))
            {
                feature.Targets.Add(new CompatTarget(method, role));
            }
        }
        feature.Decision = null;
    }

    /// <summary>
    /// Adds a source of foreign hooks that are not Harmony patches (e.g. other mods' handlers on a vanilla event that works on the
    /// composer the feature replaces, <see cref="UixEventSubscribers.ForeignHandlers"/>); it is asked on every evaluation, like the
    /// targets' patch tables, and its entries go through the same <see cref="UixCompatClassifier.Decide"/> (mode, ignored owners).
    /// </summary>
    public void AddHookSource(string id, Func<IEnumerable<UixForeignPatch>> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Feature feature = GetOrAdd(id);
        feature.HookSources.Add(source);
        feature.Decision = null;
    }

    /// <summary>
    /// Adds a source of foreign hooks the feature reproduces itself (a compat bridge, e.g. the stats drawer calling HydrateOrDiedrate's
    /// row builder that its transpiler on <c>ComposeStatsGui</c> would call): asked on every evaluation and passed to
    /// <see cref="UixCompatClassifier.Decide"/> as honoured hooks, so they are no yield reason. The source must not throw (an evaluation
    /// failure keeps the feature applied).
    /// </summary>
    public void AddHonouredSource(string id, Func<IEnumerable<UixHonouredHook>> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Feature feature = GetOrAdd(id);
        feature.HonouredSources.Add(source);
        feature.Decision = null;
    }

    /// <summary>
    /// Drops <paramref name="id"/>'s cached runtime decision (e.g. a compat bridge failed and its honoured hooks are gone): the next ask, the
    /// report and the world-join evaluation re-evaluate it. Unknown ids are ignored.
    /// </summary>
    public void Invalidate(string id)
    {
        if (features.TryGetValue(id, out Feature? feature))
        {
            feature.Decision = null;
        }
    }

    /// <summary>Records one apply step of <paramref name="id"/> (the host's TryPatch): any applied step makes the feature patched.</summary>
    public void RecordPatch(string id, bool applied)
    {
        Feature feature = GetOrAdd(id);
        feature.Attempted = true;
        feature.Patched |= applied;
    }

    /// <summary>The feature's patch is in place but does nothing (e.g. a transpiler found no matching IL): reported as no-op.</summary>
    public void MarkNoOp(string id, string reason)
    {
        Feature feature = GetOrAdd(id);
        feature.NoOpReason ??= reason;
    }

    /// <summary>Whether <paramref name="id"/> must behave like vanilla now (cached; evaluated on first use). Unknown ids never yield.</summary>
    public bool Yields(string id)
    {
        if (!features.TryGetValue(id, out Feature? feature))
        {
            return false;
        }
        if (feature.Fixed is { } fixedDecision)
        {
            return fixedDecision.KeepsVanilla;
        }
        return (feature.Decision ?? Evaluate(feature)).KeepsVanilla;
    }

    /// <summary>
    /// Like <see cref="Yields"/>, but a dialog feature is re-evaluated now (call it once per dialog open / compose); a render-path
    /// feature keeps its cached decision.
    /// </summary>
    public bool YieldsOnOpen(string id)
    {
        if (!features.TryGetValue(id, out Feature? feature))
        {
            return false;
        }
        if (feature.Fixed is { } fixedDecision)
        {
            return fixedDecision.KeepsVanilla;
        }
        if (feature.RenderPath && feature.Decision is { } cached)
        {
            return cached.KeepsVanilla;
        }
        return Evaluate(feature).KeepsVanilla;
    }

    /// <summary>
    /// Like <see cref="Yields"/>, but re-evaluated now whatever the feature's kind: for a render-path feature that re-checks itself on
    /// its own throttle (other mods may patch after world join). Unknown ids never yield.
    /// </summary>
    public bool Refresh(string id)
    {
        if (!features.TryGetValue(id, out Feature? feature))
        {
            return false;
        }
        if (feature.Fixed is { } fixedDecision)
        {
            return fixedDecision.KeepsVanilla;
        }
        return Evaluate(feature).KeepsVanilla;
    }

    /// <summary>
    /// The foreign patches behind <paramref name="id"/>'s last decision when it yielded to patches (every conflicting one, not only the
    /// owner the decision names; see <see cref="UixCompatClassifier.ConflictingPatches"/>); empty when applied, disabled, yielded to an
    /// incompatible mod, not evaluated yet or unknown.
    /// </summary>
    public IReadOnlyList<UixForeignPatch> Conflicts(string id)
        => features.TryGetValue(id, out Feature? feature) && feature.Fixed is null ? feature.Conflicts : Array.Empty<UixForeignPatch>();

    /// <summary>Re-evaluates every feature (world join: all mods have started and patched).</summary>
    public void EvaluateAll()
    {
        foreach (Feature feature in order)
        {
            if (feature.Fixed is null)
            {
                Evaluate(feature);
            }
        }
    }

    /// <summary>One report line per feature, in registration order (see <see cref="UixCompatDecision.Describe"/>).</summary>
    public List<string> ReportLines()
    {
        var lines = new List<string>(order.Count);
        foreach (Feature feature in order)
        {
            lines.Add(Status(feature).Line(feature.Id));
        }
        return lines;
    }

    private UixCompatDecision Status(Feature feature)
    {
        if (feature.Fixed is { } fixedDecision)
        {
            return fixedDecision;
        }
        if (feature.NoOpReason is { } reason)
        {
            return UixCompatDecision.NoOp(reason);
        }
        if (feature.Attempted && !feature.Patched)
        {
            return UixCompatDecision.NoOp("nothing was patched (target not found, IL did not match or the patch failed; see the log)");
        }
        return feature.Decision ?? Evaluate(feature);
    }

    private UixCompatDecision Evaluate(Feature feature)
    {
        UixCompatDecision decision;
        IReadOnlyList<UixForeignPatch> conflicts = Array.Empty<UixForeignPatch>();
        try
        {
            List<UixForeignPatch> foreign = ForeignPatches(feature);
            List<UixHonouredHook>? honoured = Honoured(feature);
            decision = UixCompatClassifier.Decide(feature.Mode, foreign, config.CompatIgnoreOwners, null, honoured);
            if (decision.Outcome == UixCompatOutcome.Yielded)
            {
                conflicts = UixCompatClassifier.ConflictingPatches(foreign, config.CompatIgnoreOwners, honoured);
            }
        }
        catch (Exception ex)
        {
            // Never break a dialog for the policy: an unreadable patch table keeps BetterUIX applied (the old behaviour).
            logger.Warning("[BetterUIX] Compat: evaluating {0} failed; keeping it applied: {1}", feature.Id, ex.Message);
            decision = UixCompatDecision.Applied;
        }
        UixCompatDecision? previous = feature.Decision;
        feature.Conflicts = conflicts;
        feature.Decision = decision;
        if (previous is null ? decision.KeepsVanilla : !Equals(previous, decision))
        {
            if (decision.Outcome == UixCompatOutcome.Yielded)
            {
                logger.Notification("[BetterUIX] Compat: {0} ({1}).", decision.Line(feature.Id),
                    UixCompatHints.YieldHint(feature.Id, VanillaUiConfig.FileName));
            }
            else
            {
                logger.Notification("[BetterUIX] Compat: {0}", decision.Line(feature.Id));
            }
        }
        return decision;
    }

    private static List<UixForeignPatch> ForeignPatches(Feature feature)
    {
        var foreign = new List<UixForeignPatch>();
        foreach (CompatTarget target in feature.Targets)
        {
            Patches? info = Harmony.GetPatchInfo(target.Method);
            if (info is null)
            {
                continue;
            }
            string name = target.Method.DeclaringType?.Name + "." + target.Method.Name;
            Collect(foreign, info.Prefixes, UixPatchKind.Prefix, target.Role, name);
            Collect(foreign, info.Transpilers, UixPatchKind.Transpiler, target.Role, name);
            Collect(foreign, info.Postfixes, UixPatchKind.Postfix, target.Role, name);
            Collect(foreign, info.Finalizers, UixPatchKind.Finalizer, target.Role, name);
            // Inner prefixes / postfixes rewrite calls inside the body: treated like a transpiler.
            Collect(foreign, info.InnerPrefixes, UixPatchKind.Transpiler, target.Role, name);
            Collect(foreign, info.InnerPostfixes, UixPatchKind.Transpiler, target.Role, name);
        }
        foreach (Func<IEnumerable<UixForeignPatch>> source in feature.HookSources)
        {
            foreign.AddRange(source());
        }
        return foreign;
    }

    private static List<UixHonouredHook>? Honoured(Feature feature)
    {
        if (feature.HonouredSources.Count == 0)
        {
            return null;
        }
        var honoured = new List<UixHonouredHook>();
        foreach (Func<IEnumerable<UixHonouredHook>> source in feature.HonouredSources)
        {
            honoured.AddRange(source());
        }
        return honoured;
    }

    private static void Collect(List<UixForeignPatch> into, IEnumerable<Patch>? patches, UixPatchKind kind, UixTargetRole role, string target)
    {
        if (patches is null)
        {
            return;
        }
        foreach (Patch patch in patches)
        {
            if (!string.Equals(patch.owner, VanillaUiHost.HarmonyId, StringComparison.Ordinal))
            {
                into.Add(new UixForeignPatch(patch.owner, kind, role, target));
            }
        }
    }

    private Feature GetOrAdd(string id)
    {
        if (!features.TryGetValue(id, out Feature? feature))
        {
            feature = new Feature(id);
            features[id] = feature;
            order.Add(feature);
        }
        return feature;
    }
}
