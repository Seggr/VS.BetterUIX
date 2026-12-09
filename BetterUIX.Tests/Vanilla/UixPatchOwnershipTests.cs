using System;
using System.Collections.Generic;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The Harmony-free bookkeeping behind "each owner removes only its own patches" (TODO-0295): <see cref="UixPatchOwnership.Added{T}"/>
/// is a multiset difference in the order of <c>after</c>, <see cref="UixPatchOwnership.OwnsEvery{T}"/> a counted ownership check and
/// <see cref="UixPatchOwnership.AllPresent{T}"/> a set check.
/// </summary>
public class UixPatchOwnershipTests
{
    /// <summary>Two-field value key shaped like the mod's OwnedPatch (original + patch method).</summary>
    private readonly record struct Key(int Original, string Patch);

    // ---- Added ----

    [Fact]
    public void Added_NewEntry_IsReturned()
    {
        Assert.Equal(new[] { "c" }, UixPatchOwnership.Added(new[] { "a", "b" }, new[] { "a", "b", "c" }));
    }

    [Fact]
    public void Added_DuplicateOfExistingEntry_IsCountedOnce()
    {
        Assert.Equal(new[] { "a" }, UixPatchOwnership.Added(new[] { "a" }, new[] { "a", "a" }));
    }

    [Fact]
    public void Added_RemovedEntries_AreIgnored()
    {
        Assert.Empty(UixPatchOwnership.Added(new[] { "a", "b" }, new[] { "b" }));
    }

    [Fact]
    public void Added_EmptyBefore_ReturnsAfterInOrderWithDuplicates()
    {
        Assert.Equal(new[] { "x", "y", "x" }, UixPatchOwnership.Added(Array.Empty<string>(), new[] { "x", "y", "x" }));
    }

    [Fact]
    public void Added_FewerCopiesAfter_ReturnsNothing()
    {
        Assert.Empty(UixPatchOwnership.Added(new[] { "a", "a" }, new[] { "a" }));
    }

    [Fact]
    public void Added_KeepsOrderOfAfter()
    {
        Assert.Equal(new[] { "z", "y" }, UixPatchOwnership.Added(new[] { "m" }, new[] { "z", "m", "y" }));
    }

    [Fact]
    public void Added_RecordStructKey_UsesValueEquality()
    {
        var before = new List<Key> { new(1, "x") };
        var after = new List<Key> { new(1, "x"), new(1, "y") };
        Assert.Equal(new[] { new Key(1, "y") }, UixPatchOwnership.Added(before, after));
    }

    [Fact]
    public void Added_RecordStructKey_SameOriginalDifferentPatch_AndSamePatchDifferentOriginal_AreDistinct()
    {
        var before = new List<Key> { new(1, "x") };
        var after = new List<Key> { new(1, "x"), new(2, "x"), new(1, "y") };
        Assert.Equal(new[] { new Key(2, "x"), new Key(1, "y") }, UixPatchOwnership.Added(before, after));
    }

    [Fact]
    public void Added_NullBefore_Throws()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => UixPatchOwnership.Added<string>(null!, Array.Empty<string>()));
        Assert.Equal("before", ex.ParamName);
    }

    [Fact]
    public void Added_NullAfter_Throws()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => UixPatchOwnership.Added<string>(Array.Empty<string>(), null!));
        Assert.Equal("after", ex.ParamName);
    }

    // ---- OwnsEvery ----

    [Fact]
    public void OwnsEvery_SameEntriesDifferentOrder_True()
    {
        Assert.True(UixPatchOwnership.OwnsEvery(new[] { "p1", "p2" }, new[] { "p2", "p1" }));
    }

    [Fact]
    public void OwnsEvery_ForeignEntryPresent_False()
    {
        Assert.False(UixPatchOwnership.OwnsEvery(new[] { "p1" }, new[] { "p1", "m1" }));
    }

    [Fact]
    public void OwnsEvery_MoreCopiesPresentThanOwned_False()
    {
        Assert.False(UixPatchOwnership.OwnsEvery(new[] { "p1" }, new[] { "p1", "p1" }));
    }

    [Fact]
    public void OwnsEvery_SameCopiesOwnedAndPresent_True()
    {
        Assert.True(UixPatchOwnership.OwnsEvery(new[] { "p1", "p1" }, new[] { "p1", "p1" }));
    }

    [Fact]
    public void OwnsEvery_NothingPresent_True()
    {
        Assert.True(UixPatchOwnership.OwnsEvery(new[] { "p1" }, Array.Empty<string>()));
    }

    [Fact]
    public void OwnsEvery_NullOwned_Throws()
    {
        // Guarded through Added: the parameter name reported is Added's ("before").
        var ex = Assert.Throws<ArgumentNullException>(() => UixPatchOwnership.OwnsEvery<string>(null!, Array.Empty<string>()));
        Assert.Equal("before", ex.ParamName);
    }

    [Fact]
    public void OwnsEvery_NullPresent_Throws()
    {
        // Guarded through Added: the parameter name reported is Added's ("after").
        var ex = Assert.Throws<ArgumentNullException>(() => UixPatchOwnership.OwnsEvery<string>(Array.Empty<string>(), null!));
        Assert.Equal("after", ex.ParamName);
    }

    // ---- AllPresent ----

    [Fact]
    public void AllPresent_AllOwnedStillThere_True()
    {
        Assert.True(UixPatchOwnership.AllPresent(new[] { "a", "b" }, new[] { "b", "a", "c" }));
    }

    [Fact]
    public void AllPresent_OneOwnedRemoved_False()
    {
        Assert.False(UixPatchOwnership.AllPresent(new[] { "a", "b" }, new[] { "a" }));
    }

    [Fact]
    public void AllPresent_BothEmpty_True()
    {
        Assert.True(UixPatchOwnership.AllPresent(Array.Empty<string>(), Array.Empty<string>()));
    }

    [Fact]
    public void AllPresent_IsASetCheck_DuplicateOwnedNeedsOnlyOneCopy()
    {
        Assert.True(UixPatchOwnership.AllPresent(new[] { "a", "a" }, new[] { "a" }));
    }

    [Fact]
    public void AllPresent_NullOwned_Throws()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => UixPatchOwnership.AllPresent<string>(null!, Array.Empty<string>()));
        Assert.Equal("owned", ex.ParamName);
    }

    [Fact]
    public void AllPresent_NullPresent_Throws()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => UixPatchOwnership.AllPresent<string>(Array.Empty<string>(), null!));
        Assert.Equal("present", ex.ParamName);
    }
}
