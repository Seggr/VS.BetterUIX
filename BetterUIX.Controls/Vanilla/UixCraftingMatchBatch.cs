using System;
using System.Collections.Generic;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Client-side backport of VS 1.23's crafting-grid multi-update batching for VS 1.22.7 (<c>CoalesceCraftingGridMatching</c>).
/// <para>
/// The bug (VS 1.22.7): a left-drag even split of a held stack across the crafting grid calls the private
/// <c>GuiElementItemSlotGridBase.RedistributeStacks(int)</c> on entering each new slot; it moves items out of every earlier slot of the
/// drag (<c>InventoryManager.TryTransferTo</c>), and each move modifies two grid slots, so <c>InventoryCraftingGrid.OnItemSlotModified</c>
/// runs a full <c>FindMatchingRecipe</c> scan twice per move: about 72 scans for a 9-slot sweep. VS 1.23.0-pre.1 wraps
/// <c>RedistributeStacks</c> in <c>InventoryBase.BeginMultiUpdate()</c> / <c>EndMultiUpdate()</c>, so the grid matches once afterwards;
/// the BetterUIX patch self-disables when the game has <see cref="NativeBatchingMethod"/> and can be dropped once 1.22 support ends.
/// </para>
/// <para>
/// Here: the patch raises <see cref="UixCraftingMatchBatch{TGrid,TSlot}.Depth"/> around <c>RedistributeStacks</c>; while it is raised, a
/// grid input slot change on the client is recorded instead of matched (<see cref="ShouldDefer"/>); on the outermost end every grid
/// that deferred runs vanilla's <c>OnItemSlotModified</c> once, with its last deferred slot. Never on the server (the singleplayer
/// server thread runs the same patched methods), never for the output slot, never while the grid is crafting (vanilla does nothing
/// then).
/// </para>
/// </summary>
public static class UixCraftingMatchBatch
{
    /// <summary>The <c>InventoryBase</c> method VS 1.23+ batches with; when the game has it, the backport is not applied.</summary>
    public const string NativeBatchingMethod = "BeginMultiUpdate";

    /// <summary>
    /// Whether one crafting grid slot change is deferred: only on the client (<paramref name="isClient"/>), for an input slot
    /// (<paramref name="isInputSlot"/>: never the output slot), while a batch is open (<paramref name="depth"/> &gt; 0) and while the
    /// grid is not crafting (<paramref name="isCrafting"/>: vanilla ignores the change then, so there is nothing to defer).
    /// </summary>
    public static bool ShouldDefer(bool isClient, bool isInputSlot, int depth, bool isCrafting = false)
        => isClient && isInputSlot && !isCrafting && depth > 0;
}

/// <summary>One grid whose matching was deferred, with the last input slot that changed in it (passed to the flush call).</summary>
public readonly record struct UixCraftingMatchFlush<TGrid, TSlot>(TGrid Grid, TSlot Slot)
    where TGrid : class;

/// <summary>
/// The per-thread batch state of <see cref="UixCraftingMatchBatch"/>: nesting depth and the grids that deferred (by reference, in
/// first-deferred order, each with its last deferred slot). Not thread-safe: the caller keeps one instance per thread
/// (<c>[ThreadStatic]</c>), so the singleplayer server thread never sees the client's batch.
/// </summary>
/// <typeparam name="TGrid">The crafting grid inventory type (compared by reference).</typeparam>
/// <typeparam name="TSlot">The slot type.</typeparam>
public sealed class UixCraftingMatchBatch<TGrid, TSlot>
    where TGrid : class
{
    private readonly List<UixCraftingMatchFlush<TGrid, TSlot>> pending = new();

    /// <summary>Open batch levels (0 = no batch).</summary>
    public int Depth { get; private set; }

    /// <summary>Whether a batch is open (<see cref="Depth"/> &gt; 0).</summary>
    public bool IsBatching => Depth > 0;

    /// <summary>How many distinct grids deferred their matching in the open batch.</summary>
    public int PendingCount => pending.Count;

    /// <summary>Opens one batch level. Returns true for the outermost level (depth was 0).</summary>
    public bool Begin()
    {
        Depth++;
        return Depth == 1;
    }

    /// <summary>
    /// Records <paramref name="slot"/>'s change in <paramref name="grid"/> when <see cref="UixCraftingMatchBatch.ShouldDefer"/> says so
    /// (at the current <see cref="Depth"/>) and returns true: the caller skips vanilla's matching. A grid already pending keeps its place
    /// and gets <paramref name="slot"/> as its last slot. False (nothing recorded): the caller runs vanilla.
    /// </summary>
    public bool TryDefer(TGrid grid, TSlot slot, bool isClient, bool isInputSlot, bool isCrafting = false)
    {
        ArgumentNullException.ThrowIfNull(grid);
        if (!UixCraftingMatchBatch.ShouldDefer(isClient, isInputSlot, Depth, isCrafting))
        {
            return false;
        }
        for (int i = 0; i < pending.Count; i++)
        {
            if (ReferenceEquals(pending[i].Grid, grid))
            {
                pending[i] = new UixCraftingMatchFlush<TGrid, TSlot>(grid, slot);
                return true;
            }
        }
        pending.Add(new UixCraftingMatchFlush<TGrid, TSlot>(grid, slot));
        return true;
    }

    /// <summary>
    /// Closes one batch level. Returns true when this was the outermost level and grids deferred: <paramref name="flush"/> then holds
    /// them (first-deferred order) and the batch is empty, so the caller's flush calls run vanilla (depth 0). Otherwise false and an
    /// empty <paramref name="flush"/>. An <see cref="End"/> without an open level does nothing (returns false).
    /// </summary>
    public bool End(out IReadOnlyList<UixCraftingMatchFlush<TGrid, TSlot>> flush)
    {
        flush = Array.Empty<UixCraftingMatchFlush<TGrid, TSlot>>();
        if (Depth == 0)
        {
            return false;
        }
        Depth--;
        if (Depth > 0 || pending.Count == 0)
        {
            return false;
        }
        flush = pending.ToArray();
        pending.Clear();
        return true;
    }

    /// <summary>Drops the open levels and the pending grids without flushing (session end).</summary>
    public void Reset()
    {
        Depth = 0;
        pending.Clear();
    }
}
