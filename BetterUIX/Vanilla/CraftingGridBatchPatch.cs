using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// VS 1.22.7 client-side backport of VS 1.23.0-pre.1's crafting grid multi-update batching
/// (<see cref="UixVanillaUiConfig.CoalesceCraftingGridMatching"/>, feature <see cref="UixCompatFeatures.CoalesceCraftingGridMatching"/>;
/// pure rules <see cref="UixCraftingMatchBatch"/>). VS 1.23 fixes this natively (<c>InventoryBase.BeginMultiUpdate</c> /
/// <c>EndMultiUpdate</c> around <c>RedistributeStacks</c>): the patch is not applied when the game has that API, and can be dropped with
/// 1.22 support.
/// <list type="bullet">
/// <item>Prefix + finalizer on the private <c>GuiElementItemSlotGridBase.RedistributeStacks(int)</c> (left-drag even split, client GUI
/// thread): opens a batch for an element showing an <see cref="InventoryCraftingGrid"/>; the finalizer closes it and, on the outermost
/// close, runs vanilla's <c>InventoryCraftingGrid.OnItemSlotModified</c> once per grid that deferred (with its last changed input slot),
/// even when the split threw.</item>
/// <item>Skip-original prefix (<see cref="Priority.Last"/>) on <c>InventoryCraftingGrid.OnItemSlotModified(ItemSlot)</c>: while a batch
/// is open on this thread, on the client, for an input slot and while the grid is not crafting, records the change and skips vanilla's
/// body (<c>DropSlotIfHot</c> + <c>FindMatchingRecipe</c>). Everything else runs vanilla. The batch state is <c>[ThreadStatic]</c>: the
/// singleplayer server thread runs the same patched methods and never defers.</item>
/// </list>
/// Decompiled VS 1.22.7 (VintagestoryLib): <c>OnItemSlotModified</c> does only <c>if (!isCrafting &amp;&amp; slot is not
/// ItemSlotCraftingOutput) { DropSlotIfHot(slot, Player); FindMatchingRecipe(); }</c>; <c>DropSlotIfHot</c> does nothing on the client;
/// <c>FindMatchingRecipe</c> rebuilds <c>MatchingRecipe</c> and the output slot from the whole grid, so one call after the batch gives the
/// same result as one per change. No vanilla code subscribes to the crafting grid's <c>SlotModified</c> event, and the output slot's stack
/// is drawn every frame, so the deferred preview needs no extra notification. Foreign hooks on the deferred callees are logged once per
/// owner per session (<see cref="ReportCoalescedHooks"/>). Any failure is logged once and the session falls back to vanilla matching.
/// </summary>
internal static class CraftingGridBatchPatch
{
    public const string Name = "crafting grid batching";

    private const string Feature = UixCompatFeatures.CoalesceCraftingGridMatching;

    private static readonly UixBypassedHookLog CoalesceLog = new();

    /// <summary>The client GUI thread's batch (null on every other thread until it opens one; the server thread never does).</summary>
    [ThreadStatic]
    private static UixCraftingMatchBatch<InventoryCraftingGrid, ItemSlot>? batch;

    private static AccessTools.FieldRef<GuiElementItemSlotGridBase, IInventory>? inventoryField;
    private static AccessTools.FieldRef<InventoryCraftingGrid, bool>? isCraftingField;
    private static MethodBase? slotModifiedMethod;
    private static MethodBase? dropSlotIfHotMethod;
    private static MethodBase? findMatchingRecipeMethod;
    private static volatile bool failed;
    private static volatile bool reportFailed;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        if (typeof(InventoryBase).GetMethod(UixCraftingMatchBatch.NativeBatchingMethod, BindingFlags.Public | BindingFlags.Instance,
                Type.EmptyTypes) is not null)
        {
            // VS 1.23+: the game batches the split itself.
            const string reason = "the game batches crafting grid updates itself (InventoryBase.BeginMultiUpdate, VS 1.23+)";
            VanillaUiHost.MarkCompatNoOp(Feature, reason);
            logger.Notification("[BetterUIX] {0}: not patched; {1}.", Name, reason);
            return null;
        }
        MethodInfo redistribute = AccessTools.DeclaredMethod(typeof(GuiElementItemSlotGridBase), "RedistributeStacks", new[] { typeof(int) })
            ?? throw new MissingMethodException(nameof(GuiElementItemSlotGridBase), "RedistributeStacks");
        MethodInfo modified = AccessTools.DeclaredMethod(typeof(InventoryCraftingGrid), nameof(InventoryCraftingGrid.OnItemSlotModified),
                new[] { typeof(ItemSlot) })
            ?? throw new MissingMethodException(nameof(InventoryCraftingGrid), nameof(InventoryCraftingGrid.OnItemSlotModified));
        inventoryField = AccessTools.FieldRefAccess<GuiElementItemSlotGridBase, IInventory>("inventory");
        isCraftingField = AccessTools.FieldRefAccess<InventoryCraftingGrid, bool>("isCrafting");
        slotModifiedMethod = modified;
        // The skipped body's callees (only looked at for the coalesced-hook log; a missing one is just not checked).
        dropSlotIfHotMethod = AccessTools.Method(typeof(InventoryBase), nameof(InventoryBase.DropSlotIfHot), new[] { typeof(ItemSlot), typeof(IPlayer) });
        findMatchingRecipeMethod = AccessTools.DeclaredMethod(typeof(InventoryCraftingGrid), "FindMatchingRecipe", Type.EmptyTypes);

        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Other, redistribute, modified);
        harmony.Patch(redistribute, prefix: new HarmonyMethod(typeof(CraftingGridBatchPatch), nameof(RedistributePrefix)),
            finalizer: new HarmonyMethod(typeof(CraftingGridBatchPatch), nameof(RedistributeFinalizer)));
        try
        {
            harmony.Patch(modified, prefix: VanillaCompat.LastPrefix(typeof(CraftingGridBatchPatch), nameof(SlotModifiedPrefix)));
        }
        catch
        {
            // Only this class's own patches: never every patch of the shared id (TODO-0295).
            VanillaUiPatching.RollBack(harmony, new MethodBase[] { redistribute, modified }, typeof(CraftingGridBatchPatch));
            throw;
        }
        return new MethodBase[] { redistribute, modified };
    }

    /// <summary>Opens a batch for a crafting grid element (unless yielded / failed). <paramref name="__state"/>: whether it did.</summary>
    private static void RedistributePrefix(GuiElementItemSlotGridBase __instance, bool __runOriginal, out bool __state)
    {
        __state = false;
        if (!__runOriginal || failed || inventoryField is null)
        {
            return;
        }
        try
        {
            if (inventoryField(__instance) is not InventoryCraftingGrid || VanillaUiHost.ShouldYield(Feature))
            {
                return;
            }
            (batch ??= new UixCraftingMatchBatch<InventoryCraftingGrid, ItemSlot>()).Begin();
            __state = true;
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    /// <summary>
    /// Closes the batch the prefix opened (also when the split threw; the exception is kept) and, on the outermost close, runs vanilla's
    /// matching once per deferred grid.
    /// </summary>
    private static void RedistributeFinalizer(bool __state)
    {
        if (!__state || batch is not { } open)
        {
            return;
        }
        if (!open.End(out IReadOnlyList<UixCraftingMatchFlush<InventoryCraftingGrid, ItemSlot>> flush))
        {
            return;
        }
        ReportCoalescedHooks();
        foreach (UixCraftingMatchFlush<InventoryCraftingGrid, ItemSlot> item in flush)
        {
            try
            {
                // Depth is 0 again: SlotModifiedPrefix lets this call through to vanilla (DropSlotIfHot + FindMatchingRecipe), and other
                // mods' prefixes / postfixes / transpilers on OnItemSlotModified run as for any vanilla call.
                item.Grid.OnItemSlotModified(item.Slot);
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }
    }

    /// <summary>Runs last among the prefixes: defers the grid's recipe match while a batch is open on this (client) thread.</summary>
    [HarmonyPriority(Priority.Last)]
    private static bool SlotModifiedPrefix(InventoryCraftingGrid __instance, ItemSlot slot, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        // Fast path for every call outside a split, and always on the server thread (its thread-static batch stays null).
        if (batch is not { IsBatching: true } open || failed)
        {
            return true;
        }
        try
        {
            if (VanillaUiHost.ShouldYield(Feature) || isCraftingField is null)
            {
                return true;
            }
            bool isClient = __instance.Api?.Side == EnumAppSide.Client;
            bool isInput = slot is not null and not ItemSlotCraftingOutput;
            if (slot is null || !open.TryDefer(__instance, slot, isClient, isInput, isCraftingField(__instance)))
            {
                return true;
            }
            return false;
        }
        catch (Exception ex)
        {
            Fail(ex);
            return true;
        }
    }

    /// <summary>
    /// About to run a deferred match: one Notification per foreign Harmony owner per session whose hooks the deferral coalesces (CLAUDE.md
    /// replacing-prefix rule). Deferred calls skip <c>OnItemSlotModified</c>'s body, so its transpilers and the callees
    /// <c>InventoryBase.DropSlotIfHot</c> (every kind) and <c>InventoryCraftingGrid.FindMatchingRecipe</c> (every kind) run once per split
    /// step, for the last changed slot, instead of once per change; nothing is bypassed for good (the flush runs the original). Prefixes and
    /// postfixes on <c>OnItemSlotModified</c> itself still run on every call (ours sorts last), so they are not listed. Logging only;
    /// never throws.
    /// </summary>
    private static void ReportCoalescedHooks()
    {
        ILogger? logger = VanillaUiHost.Current?.Logger;
        if (logger is null || reportFailed)
        {
            return;
        }
        try
        {
            var hooks = new List<UixBypassedHook>();
            Collect(hooks, slotModifiedMethod, bodyOnly: true);
            Collect(hooks, dropSlotIfHotMethod, bodyOnly: false);
            Collect(hooks, findMatchingRecipeMethod, bodyOnly: false);
            foreach (UixBypassedHookGroup group in UixBypassedHooks.ByForeignOwner(hooks))
            {
                if (CoalesceLog.TryReport(group.Owner))
                {
                    logger.Notification("{0}", UixBypassedHooks.CoalescedMessage("BetterUIX's crafting grid batching (left-drag split)", group,
                        $"Set \"{UixVanillaUiConfigJson.CoalesceCraftingGridMatchingKey}\": false in {VanillaUiConfig.FileName} for vanilla's "
                        + "per-change matching"));
                }
            }
        }
        catch (Exception ex)
        {
            reportFailed = true;
            logger.Warning("[BetterUIX] {0}: checking other mods' hooks failed: {1}", Name, ex.Message);
        }
    }

    private static void Collect(List<UixBypassedHook> into, MethodBase? method, bool bodyOnly)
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

    /// <summary>Logs a failure once; crafting grid matching stays vanilla for the rest of the session.</summary>
    private static void Fail(Exception ex)
    {
        if (failed)
        {
            return;
        }
        failed = true;
        VanillaUiHost.Current?.Logger.Error("[BetterUIX] The crafting grid batching failed; using vanilla matching for this session: {0}", ex);
    }

    /// <summary>Session end (host disposal, client main thread): drops this thread's batch and the per-session state.</summary>
    public static void Reset()
    {
        batch?.Reset();
        batch = null;
        failed = false;
        reportFailed = false;
        CoalesceLog.Reset();
        inventoryField = null;
        isCraftingField = null;
        slotModifiedMethod = null;
        dropSlotIfHotMethod = null;
        findMatchingRecipeMethod = null;
    }
}
