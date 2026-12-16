using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// Global restyle (tier B) of vanilla and mod item slot grids (<see cref="GuiElementItemSlotGrid"/>, <see cref="GuiElementItemSlotGridExcl"/>
/// and every other <see cref="GuiElementItemSlotGridBase"/> subclass that keeps vanilla's slot drawing), behind
/// <see cref="UixVanillaUiConfig.RestyleSlotGrids"/>: a replacing PREFIX on <c>GuiElementItemSlotGridBase.RenderInteractiveElements</c> draws
/// the grid through BetterUIX's slot renderer (<see cref="UixSlotGridRenderer"/>, the look of <see cref="UixItemSlotGrid"/>: style classes
/// <c>slot</c> / <c>slot.selected</c>, a slot's own <c>HexBackgroundColor</c> through <c>slot.tinted</c>, so per-slot highlights other mods set
/// still show). Only drawing changes: vanilla composes the grid (slot and scissor bounds, durability overlays, the unavailable cross) and
/// handles every click, packet, key, tooltip and dirty slot; items render exactly like vanilla. Skipped (vanilla draws): no runtime, the
/// switch off, yield mode, BetterUIX's own grids (they draw themselves), a subclass that overrides <c>RenderInteractiveElements</c> (a mod's
/// own drawing), a grid not composed yet. A POSTFIX on <c>Dispose</c> empties the per-grid renderer's textures. Not reproduced: vanilla's
/// "slot notified" shake (as in <see cref="UixItemSlotGrid"/>).
/// <para>
/// STEPS ASIDE for other mods' slot drawing hooks (yield feature <see cref="UixCompatFeatures.RestyleSlotGrids"/>, Auto mode): every grid
/// draws like vanilla while a foreign Harmony patch sits on what the replacement skips - a transpiler (or inner patch) on
/// <c>RenderInteractiveElements</c>, a foreign prefix on it that runs AFTER ours (<see cref="UixPatchOrder"/>; prefixes before ours still
/// run and their <c>__runOriginal</c> is honoured, so they are no reason), or any patch on a skipped callee (<see cref="SkippedCallees"/>:
/// <c>DrawSlotBackgrounds</c>). Foreign postfixes and finalizers on <c>RenderInteractiveElements</c> are no reason: they run after our draw
/// either way, on the same vanilla-composed slot bounds. Each foreign owner gets one Notification per session
/// (<see cref="UixBypassedHooks.SteppedAsideMessage"/>). Checked lazily: on the first draw of a session, then at most every
/// <see cref="RecheckMs"/> while grids draw (mods may patch after world join), besides the host's world-join evaluation. Force mode or
/// <c>CompatIgnoreOwners</c> keeps the restyle: the hooks it then skips are reported once per owner (<see cref="VanillaBypassedHooks"/>).
/// </para>
/// </summary>
internal static class LegacySlotGridPatch
{
    public const string Name = "global slot grid restyle";

    private const string Feature = UixCompatFeatures.RestyleSlotGrids;

    /// <summary>How often (ms, while grids draw) other mods' hooks on the skipped code are re-checked: one patch-table read, never per frame.</summary>
    private const long RecheckMs = 5000;

    private static readonly Type[] VanillaTypes = { typeof(GuiElementItemSlotGridBase) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementItemSlotGridBase.RenderInteractiveElements), new[] { typeof(float) }),
    };

    private static readonly ConditionalWeakTable<GuiElementItemSlotGridBase, UixSlotGridRenderer> Renderers = new();

    private static readonly UixBypassedHookLog BypassLog = new();
    private static readonly UixBypassedHookLog SteppedAsideLog = new();

    private static AccessTools.FieldRef<GuiElementItemSlotGridBase, ElementBounds[]>? scissorRef;
    private static AccessTools.FieldRef<GuiElementItemSlotGridBase, int>? colsRef;
    private static MethodBase? renderMethod;
    private static MethodInfo? prefixMethod;
    private static MethodBase?[] skippedCallees = Array.Empty<MethodBase?>();

    /// <summary><see cref="Environment.TickCount64"/> of the next hook check; 0 = on the next draw.</summary>
    private static long nextHookCheck;

    /// <summary>
    /// The vanilla methods the replaced body of <c>GuiElementItemSlotGridBase.RenderInteractiveElements</c> (VS 1.22.7) calls and
    /// <see cref="UixSlotGridRenderer"/> does not, whose hooks are about slot drawing: only <c>DrawSlotBackgrounds(ItemSlot, double,
    /// double, double)</c>. The body's other callees either run in our renderer too (<c>IRenderAPI.Render2DTexturePremultipliedAlpha</c>
    /// both overloads, <c>PushScissor</c>, <c>PopScissor</c>, <c>RenderItemstackToGui</c>, <c>ICoreClientAPI.Render</c>,
    /// <c>GuiElement.scaled</c>, <c>ElementBounds.PartiallyInside</c> / <c>renderX</c> / <c>renderY</c> / <c>absY</c> / <c>OuterHeight</c>,
    /// <c>ItemSlot.Itemstack</c> / <c>DrawUnavailable</c>, <c>AlwaysRenderIcon</c>, <c>OrderedDictionary.ContainsKey</c>) or are engine-wide
    /// getters and BCL calls no slot hook targets (<c>ElementBounds.OuterWidthInt</c> / <c>OuterHeightInt</c> for the highlight,
    /// <c>GuiElement.InsideClipBounds</c>, <c>ICoreClientAPI.World</c>, <c>IWorldAccessor.Rand</c> / <c>Random.NextDouble</c> for the shake,
    /// <c>OrderedDictionary.GetEnumerator</c>, <c>Dictionary</c> / <c>string.Concat</c>): counting those would step aside for UI-wide mods.
    /// </summary>
    internal static IReadOnlyList<MethodBase?> SkippedCallees => skippedCallees;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? render = AccessTools.DeclaredMethod(typeof(GuiElementItemSlotGridBase), nameof(GuiElementItemSlotGridBase.RenderInteractiveElements),
            new[] { typeof(float) });
        MethodInfo? dispose = AccessTools.DeclaredMethod(typeof(GuiElementItemSlotGridBase), nameof(GuiElementItemSlotGridBase.Dispose), Type.EmptyTypes);
        if (render is null || dispose is null || AccessTools.Field(typeof(GuiElementItemSlotGridBase), "scissorBounds") is null
            || AccessTools.Field(typeof(GuiElementItemSlotGridBase), "cols") is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiElementItemSlotGridBase.RenderInteractiveElements / Dispose / scissorBounds / cols was not found; "
                + "keeping vanilla slot grids.", Name);
            return null;
        }
        scissorRef = AccessTools.FieldRefAccess<GuiElementItemSlotGridBase, ElementBounds[]>("scissorBounds");
        colsRef = AccessTools.FieldRefAccess<GuiElementItemSlotGridBase, int>("cols");
        renderMethod = render;
        MethodInfo? drawBackgrounds = AccessTools.DeclaredMethod(typeof(GuiElementItemSlotGridBase), "DrawSlotBackgrounds",
            new[] { typeof(ItemSlot), typeof(double), typeof(double), typeof(double) });
        if (drawBackgrounds is null)
        {
            // Not a reason to keep vanilla: only other mods' hooks on it go unseen (the body draws slot backgrounds through it).
            logger.Warning("[BetterUIX] {0}: GuiElementItemSlotGridBase.DrawSlotBackgrounds was not found; other mods' hooks on it are not checked.", Name);
        }
        skippedCallees = new MethodBase?[] { drawBackgrounds };
        HarmonyMethod prefix = VanillaCompat.LastPrefix(typeof(LegacySlotGridPatch), nameof(RenderPrefix));
        prefixMethod = prefix.method;
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Render, render);
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Skipped, skippedCallees);
        VanillaUiHost.AddCompatHonouredSource(Feature, EarlierPrefixes);
        harmony.Patch(render, prefix: prefix);
        harmony.Patch(dispose, postfix: new HarmonyMethod(typeof(LegacySlotGridPatch), nameof(DisposePostfix)));
        return new MethodBase[] { render, dispose };
    }

    [HarmonyPriority(Priority.Last)]
    public static bool RenderPrefix(GuiElementItemSlotGridBase __instance, float deltaTime, bool __runOriginal)
    {
        if (!__runOriginal || __instance is UixItemSlotGrid or UixItemSlotGridExcl || scissorRef is null || colsRef is null)
        {
            return __runOriginal;
        }
        if (LegacyRestyle.Runtime(Name, c => c.RestyleSlotGrids) is null)
        {
            return true;
        }
        CheckHooksThrottled();
        if (VanillaUiHost.ShouldYield(Feature) || !LegacyRestyle.DrawsLikeVanilla(__instance.GetType(), VanillaTypes, DrawMethods))
        {
            return true;
        }
        try
        {
            UixSlotGridRenderer renderer = Renderers.GetValue(__instance, grid => new UixSlotGridRenderer(VanillaUiHost.Current!.Api));
            if (!renderer.Render(__instance, scissorRef(__instance), -1, deltaTime, columns: colsRef(__instance), ownerZ: UixZ.Base))
            {
                return true; // not composed yet: vanilla (it copes with that itself)
            }
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }

    public static void DisposePostfix(GuiElementItemSlotGridBase __instance)
    {
        try
        {
            if (Renderers.TryGetValue(__instance, out UixSlotGridRenderer? renderer))
            {
                // Vanilla also calls Dispose when it recomposes the grid (inventory size change): the caches only empty and rebuild lazily.
                renderer.Dispose();
            }
        }
        catch (Exception)
        {
            // Texture cleanup only.
        }
    }

    /// <summary>
    /// At most once per <see cref="RecheckMs"/> (the first draw of a session at once): re-evaluates the yield decision against the
    /// current patch tables (<see cref="VanillaCompat.Refresh"/>; it logs the compat line on a change) and logs once per foreign owner
    /// either that the restyle stepped aside for its hooks, or (Force mode / ignored owners) which of its hooks the restyle skips.
    /// </summary>
    private static void CheckHooksThrottled()
    {
        long now = Environment.TickCount64;
        long due = Interlocked.Read(ref nextHookCheck);
        if (due != 0 && now < due)
        {
            return;
        }
        if (Interlocked.CompareExchange(ref nextHookCheck, now + RecheckMs, due) != due)
        {
            return; // another caller took this check
        }
        if (VanillaUiHost.Current is not { } host)
        {
            return;
        }
        try
        {
            if (host.Compat.Refresh(Feature))
            {
                ReportSteppedAside(host);
            }
            else
            {
                VanillaBypassedHooks.Report(host.Logger, BypassLog, "BetterUIX's slot grid restyle",
                    $"Set \"{UixVanillaUiConfigJson.RestyleSlotGridsKey}\": false in {VanillaUiConfig.FileName} for vanilla slot grids",
                    SkippedMethods());
            }
        }
        catch (Exception ex)
        {
            if (BypassLog.TryReport("\0check-failed"))
            {
                host.Logger.Warning("[BetterUIX] {0}: checking other mods' slot drawing hooks failed: {1}", Name, ex.Message);
            }
        }
    }

    /// <summary>One Notification per foreign owner (per session) whose hooks made the restyle step aside.</summary>
    private static void ReportSteppedAside(VanillaUiHost host)
    {
        IReadOnlyList<UixForeignPatch> conflicts = host.Compat.Conflicts(Feature);
        if (conflicts.Count == 0)
        {
            return; // disabled or yielded to an IncompatibleMods entry: VanillaCompat logged that itself
        }
        IEnumerable<UixBypassedHook> hooks = conflicts.Select(p => new UixBypassedHook(p.Owner, p.Target));
        foreach (UixBypassedHookGroup group in UixBypassedHooks.ByForeignOwner(hooks))
        {
            if (SteppedAsideLog.TryReport(group.Owner))
            {
                host.Logger.Notification("{0}", UixBypassedHooks.SteppedAsideMessage("slot drawing hooks", group,
                    "every slot grid draws like vanilla (BetterUIX's slot grid restyle steps aside)", UixCompatHints.YieldHint(Feature, VanillaUiConfig.FileName)));
            }
        }
    }

    private static IEnumerable<VanillaSkippedMethod> SkippedMethods()
    {
        yield return new VanillaSkippedMethod(renderMethod, BodyOnly: true);
        foreach (MethodBase? callee in skippedCallees)
        {
            yield return new VanillaSkippedMethod(callee);
        }
    }

    /// <summary>
    /// Honoured-hook source of the yield feature: foreign owners whose every prefix on <c>RenderInteractiveElements</c> runs before ours
    /// (they run on vanilla's state and we honour their <c>__runOriginal</c>), so they are no yield reason. Never throws.
    /// </summary>
    private static IEnumerable<UixHonouredHook> EarlierPrefixes()
    {
        try
        {
            if (renderMethod is null || prefixMethod is null || Harmony.GetPatchInfo(renderMethod) is not { } info)
            {
                return Array.Empty<UixHonouredHook>();
            }
            Patch? ours = info.Prefixes.FirstOrDefault(p => string.Equals(p.owner, VanillaUiHost.HarmonyId, StringComparison.Ordinal)
                && Equals(p.PatchMethod, prefixMethod));
            if (ours is null)
            {
                return Array.Empty<UixHonouredHook>();
            }
            return UixPatchOrder.EarlierPrefixOwners(info.Prefixes.Where(p => !ReferenceEquals(p, ours)).Select(Slot), Slot(ours),
                renderMethod.DeclaringType?.Name + "." + renderMethod.Name);
        }
        catch (Exception)
        {
            return Array.Empty<UixHonouredHook>(); // unreadable: every foreign prefix counts (yield), the safe side
        }
    }

    private static UixPrefixSlot Slot(Patch patch) => new(patch.owner, patch.priority, patch.index, patch.before, patch.after);

    /// <summary>Forgets the session state (host disposal): the next session checks other mods' hooks on its first draw.</summary>
    public static void Reset()
    {
        BypassLog.Reset();
        SteppedAsideLog.Reset();
        Interlocked.Exchange(ref nextHookCheck, 0);
        Renderers.Clear();
    }
}
