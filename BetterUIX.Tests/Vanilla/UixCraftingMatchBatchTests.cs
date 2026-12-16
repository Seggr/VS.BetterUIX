using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The Harmony-free part of the VS 1.22.7 crafting grid batching backport (<c>CoalesceCraftingGridMatching</c>):
/// <see cref="UixCraftingMatchBatch.ShouldDefer"/>, <see cref="UixCraftingMatchBatch.NativeBatchingMethod"/> and the per-thread batch
/// state <see cref="UixCraftingMatchBatch{TGrid,TSlot}"/> (depth, deferred grids by reference in first-deferred order, flush on the
/// outermost end). Grids are plain objects, slots strings.
/// </summary>
public class UixCraftingMatchBatchTests
{
    private static UixCraftingMatchBatch<object, string> NewBatch() => new();

    /// <summary>Defers <paramref name="slot"/> of <paramref name="grid"/> as a client input slot change (the deferring case).</summary>
    private static bool Defer(UixCraftingMatchBatch<object, string> batch, object grid, string slot)
        => batch.TryDefer(grid, slot, isClient: true, isInputSlot: true);

    // ---------- ShouldDefer ----------

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(int.MaxValue)]
    public void ShouldDefer_ClientInputSlotOpenBatchNotCrafting_IsTrue(int depth)
    {
        Assert.True(UixCraftingMatchBatch.ShouldDefer(true, true, depth));
        Assert.True(UixCraftingMatchBatch.ShouldDefer(true, true, depth, false));
    }

    [Theory]
    [InlineData(false, true, 1, false)] // server (the singleplayer server thread runs the same patched methods)
    [InlineData(true, false, 1, false)] // output slot
    [InlineData(true, true, 0, false)] // no batch open
    [InlineData(true, true, -1, false)] // negative depth
    [InlineData(true, true, int.MinValue, false)]
    [InlineData(true, true, 1, true)] // grid is crafting (vanilla ignores the change then)
    [InlineData(false, false, 0, true)]
    [InlineData(false, true, 0, false)]
    [InlineData(true, false, 0, false)]
    public void ShouldDefer_AnyConditionUnmet_IsFalse(bool isClient, bool isInputSlot, int depth, bool isCrafting)
    {
        Assert.False(UixCraftingMatchBatch.ShouldDefer(isClient, isInputSlot, depth, isCrafting));
    }

    [Fact]
    public void ShouldDefer_IsCrafting_DefaultsToFalse()
    {
        Assert.Equal(UixCraftingMatchBatch.ShouldDefer(true, true, 1, false), UixCraftingMatchBatch.ShouldDefer(true, true, 1));
    }

    [Fact]
    public void NativeBatchingMethod_IsBeginMultiUpdate()
    {
        Assert.Equal("BeginMultiUpdate", UixCraftingMatchBatch.NativeBatchingMethod);
    }

    // ---------- Begin / Depth / IsBatching ----------

    [Fact]
    public void New_IsIdle()
    {
        var batch = NewBatch();

        Assert.Equal(0, batch.Depth);
        Assert.False(batch.IsBatching);
        Assert.Equal(0, batch.PendingCount);
    }

    [Fact]
    public void Begin_TrueOnlyForOutermostLevel_DepthAndIsBatchingTrack()
    {
        var batch = NewBatch();

        Assert.True(batch.Begin());
        Assert.Equal(1, batch.Depth);
        Assert.True(batch.IsBatching);

        Assert.False(batch.Begin());
        Assert.Equal(2, batch.Depth);
        Assert.True(batch.IsBatching);

        Assert.False(batch.Begin());
        Assert.Equal(3, batch.Depth);
    }

    // ---------- TryDefer ----------

    [Fact]
    public void TryDefer_NoBatchOpen_FalseAndRecordsNothing()
    {
        var batch = NewBatch();

        Assert.False(Defer(batch, new object(), "s0"));
        Assert.Equal(0, batch.PendingCount);
    }

    [Theory]
    [InlineData(false, true, false)] // server
    [InlineData(true, false, false)] // output slot
    [InlineData(true, true, true)] // crafting
    public void TryDefer_InsideBatch_NotDeferrable_FalseAndRecordsNothing(bool isClient, bool isInputSlot, bool isCrafting)
    {
        var batch = NewBatch();
        batch.Begin();

        Assert.False(batch.TryDefer(new object(), "s0", isClient, isInputSlot, isCrafting));
        Assert.Equal(0, batch.PendingCount);
        Assert.False(batch.End(out IReadOnlyList<UixCraftingMatchFlush<object, string>> flush));
        Assert.Empty(flush);
    }

    [Fact]
    public void TryDefer_InsideBatch_ClientInputSlot_TrueAndRecorded()
    {
        var batch = NewBatch();
        var grid = new object();
        batch.Begin();

        Assert.True(Defer(batch, grid, "s0"));
        Assert.Equal(1, batch.PendingCount);
    }

    [Fact]
    public void TryDefer_SameGridTwice_OneEntry_LastSlotKept()
    {
        var batch = NewBatch();
        var grid = new object();
        batch.Begin();

        Assert.True(Defer(batch, grid, "s0"));
        Assert.True(Defer(batch, grid, "s4"));
        Assert.True(Defer(batch, grid, "s8"));
        Assert.Equal(1, batch.PendingCount);

        Assert.True(batch.End(out IReadOnlyList<UixCraftingMatchFlush<object, string>> flush));
        UixCraftingMatchFlush<object, string> only = Assert.Single(flush);
        Assert.Same(grid, only.Grid);
        Assert.Equal("s8", only.Slot);
    }

    [Fact]
    public void TryDefer_TwoGrids_KeptInFirstDeferredOrder_EachWithItsLastSlot()
    {
        var batch = NewBatch();
        var first = new object();
        var second = new object();
        batch.Begin();

        Defer(batch, first, "a1");
        Defer(batch, second, "b1");
        Defer(batch, first, "a2"); // a later change of the first grid keeps its place
        Defer(batch, second, "b2");
        Assert.Equal(2, batch.PendingCount);

        Assert.True(batch.End(out IReadOnlyList<UixCraftingMatchFlush<object, string>> flush));
        Assert.Equal(2, flush.Count);
        Assert.Same(first, flush[0].Grid);
        Assert.Equal("a2", flush[0].Slot);
        Assert.Same(second, flush[1].Grid);
        Assert.Equal("b2", flush[1].Slot);
    }

    [Fact]
    public void TryDefer_GridsComparedByReference_NotByValue()
    {
        var batch = new UixCraftingMatchBatch<string, string>();
        // Two equal but distinct string instances (string.Equals true, ReferenceEquals false).
        string gridA = new string('g', 3);
        string gridB = new string('g', 3);
        Assert.Equal(gridA, gridB);
        Assert.False(ReferenceEquals(gridA, gridB));
        batch.Begin();

        Assert.True(batch.TryDefer(gridA, "s0", true, true));
        Assert.True(batch.TryDefer(gridB, "s1", true, true));
        Assert.Equal(2, batch.PendingCount);

        Assert.True(batch.End(out IReadOnlyList<UixCraftingMatchFlush<string, string>> flush));
        Assert.True(ReferenceEquals(gridA, flush[0].Grid));
        Assert.True(ReferenceEquals(gridB, flush[1].Grid));
    }

    [Fact]
    public void TryDefer_NullGrid_Throws_EvenWithoutBatch()
    {
        var batch = NewBatch();

        Assert.Throws<ArgumentNullException>(() => batch.TryDefer(null!, "s0", true, true));
        batch.Begin();
        Assert.Throws<ArgumentNullException>(() => batch.TryDefer(null!, "s0", true, true));
        Assert.Throws<ArgumentNullException>(() => batch.TryDefer(null!, "s0", false, false, true));
        Assert.Equal(0, batch.PendingCount);
    }

    [Fact]
    public void TryDefer_NullSlot_IsRecorded()
    {
        var batch = NewBatch();
        var grid = new object();
        batch.Begin();

        Assert.True(batch.TryDefer(grid, null!, true, true));
        Assert.True(batch.End(out IReadOnlyList<UixCraftingMatchFlush<object, string>> flush));
        Assert.Null(Assert.Single(flush).Slot);
    }

    // ---------- End ----------

    [Fact]
    public void End_InnerLevel_FalseEmptyFlush_KeepsPending()
    {
        var batch = NewBatch();
        var grid = new object();
        batch.Begin();
        batch.Begin();
        Defer(batch, grid, "s0");

        Assert.False(batch.End(out IReadOnlyList<UixCraftingMatchFlush<object, string>> flush));
        Assert.Empty(flush);
        Assert.Equal(1, batch.Depth);
        Assert.True(batch.IsBatching);
        Assert.Equal(1, batch.PendingCount);

        // Still batching: further changes keep deferring into the same entry.
        Assert.True(Defer(batch, grid, "s1"));
        Assert.Equal(1, batch.PendingCount);
    }

    [Fact]
    public void End_Outermost_WithPending_TrueFlushes_ThenIdle()
    {
        var batch = NewBatch();
        var grid = new object();
        batch.Begin();
        batch.Begin();
        Defer(batch, grid, "s0");
        batch.End(out _);

        Assert.True(batch.End(out IReadOnlyList<UixCraftingMatchFlush<object, string>> flush));
        UixCraftingMatchFlush<object, string> only = Assert.Single(flush);
        Assert.Same(grid, only.Grid);
        Assert.Equal("s0", only.Slot);
        Assert.Equal(0, batch.Depth);
        Assert.False(batch.IsBatching);
        Assert.Equal(0, batch.PendingCount);

        // After the flush the caller's vanilla calls run at depth 0: nothing is deferred any more.
        Assert.False(Defer(batch, grid, "s1"));
        Assert.Equal(0, batch.PendingCount);
    }

    [Fact]
    public void End_FlushList_IsASnapshot_NotClearedOrChangedByLaterBatches()
    {
        var batch = NewBatch();
        var grid = new object();
        batch.Begin();
        Defer(batch, grid, "s0");
        batch.End(out IReadOnlyList<UixCraftingMatchFlush<object, string>> flush);

        batch.Begin();
        Defer(batch, new object(), "other");
        batch.Reset();

        UixCraftingMatchFlush<object, string> only = Assert.Single(flush);
        Assert.Same(grid, only.Grid);
        Assert.Equal("s0", only.Slot);
    }

    [Fact]
    public void End_Outermost_NothingPending_FalseEmptyFlush()
    {
        var batch = NewBatch();
        batch.Begin();

        Assert.False(batch.End(out IReadOnlyList<UixCraftingMatchFlush<object, string>> flush));
        Assert.NotNull(flush);
        Assert.Empty(flush);
        Assert.Equal(0, batch.Depth);
        Assert.False(batch.IsBatching);
    }

    [Fact]
    public void End_WithoutOpenLevel_FalseEmptyFlush_DepthStaysZero()
    {
        var batch = NewBatch();

        Assert.False(batch.End(out IReadOnlyList<UixCraftingMatchFlush<object, string>> flush));
        Assert.NotNull(flush);
        Assert.Empty(flush);
        Assert.Equal(0, batch.Depth);

        // An unbalanced End does not make a later Begin an inner level.
        Assert.False(batch.End(out _));
        Assert.True(batch.Begin());
        Assert.Equal(1, batch.Depth);
    }

    [Fact]
    public void BeginEnd_Reusable_AcrossBatches()
    {
        var batch = NewBatch();
        var grid = new object();
        for (int round = 0; round < 3; round++)
        {
            Assert.True(batch.Begin());
            Defer(batch, grid, $"s{round}");
            Assert.True(batch.End(out IReadOnlyList<UixCraftingMatchFlush<object, string>> flush));
            Assert.Equal($"s{round}", Assert.Single(flush).Slot);
        }
    }

    // ---------- Reset ----------

    [Fact]
    public void Reset_ClearsDepthAndPending_WithoutFlushing()
    {
        var batch = NewBatch();
        batch.Begin();
        batch.Begin();
        Defer(batch, new object(), "s0");
        Defer(batch, new object(), "s1");

        batch.Reset();

        Assert.Equal(0, batch.Depth);
        Assert.False(batch.IsBatching);
        Assert.Equal(0, batch.PendingCount);
        Assert.False(batch.End(out IReadOnlyList<UixCraftingMatchFlush<object, string>> flush));
        Assert.Empty(flush);
        Assert.True(batch.Begin()); // the next batch starts at the outermost level again
    }

    [Fact]
    public void Reset_OnIdleBatch_IsNoOp()
    {
        var batch = NewBatch();

        batch.Reset();

        Assert.Equal(0, batch.Depth);
        Assert.Equal(0, batch.PendingCount);
    }

    // ---------- UixCraftingMatchFlush ----------

    [Fact]
    public void Flush_RecordStruct_HoldsGridAndSlot_ValueEquality()
    {
        var grid = new object();
        var a = new UixCraftingMatchFlush<object, string>(grid, "s0");
        var b = new UixCraftingMatchFlush<object, string>(grid, "s0");

        Assert.Same(grid, a.Grid);
        Assert.Equal("s0", a.Slot);
        Assert.Equal(a, b);
        Assert.NotEqual(a, new UixCraftingMatchFlush<object, string>(new object(), "s0"));
        Assert.NotEqual(a, new UixCraftingMatchFlush<object, string>(grid, "s1"));
        Assert.Single(new[] { a, b }.Distinct());
    }
}
