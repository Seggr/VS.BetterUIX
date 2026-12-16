using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Harmony prefix ordering (Harmony-free): <see cref="UixPatchOrder.RunsAfter"/> (explicit before / after, then priority, then index)
/// and <see cref="UixPatchOrder.EarlierPrefixOwners"/> (foreign owners whose every prefix runs before ours, as honoured hooks).
/// </summary>
public class UixPatchOrderTests
{
    private const string Own = "betteruix.vanilla";
    private const string Target = "GuiElementItemSlotGridBase.RenderInteractiveElements";

    private static UixPrefixSlot Slot(string? owner, int priority = 400, int index = 0, string[]? before = null, string[]? after = null)
        => new(owner, priority, index, before, after);

    private static readonly UixPrefixSlot Ours = Slot(Own, 400, 5);

    // ---------- RunsAfter: priority and index ----------

    [Fact]
    public void RunsAfter_LowerPriority_RunsAfter()
    {
        Assert.True(UixPatchOrder.RunsAfter(Slot("other", 399, 0), Ours));
        Assert.True(UixPatchOrder.RunsAfter(Slot("other", 0, 0), Ours));
    }

    [Fact]
    public void RunsAfter_HigherPriority_RunsBefore()
    {
        Assert.False(UixPatchOrder.RunsAfter(Slot("other", 401, 99), Ours));
        Assert.False(UixPatchOrder.RunsAfter(Slot("other", 800, 99), Ours));
    }

    [Fact]
    public void RunsAfter_EqualPriority_HigherIndexAfter_LowerIndexBefore_EqualIndexAfter()
    {
        Assert.True(UixPatchOrder.RunsAfter(Slot("other", 400, 6), Ours));
        Assert.False(UixPatchOrder.RunsAfter(Slot("other", 400, 4), Ours));
        Assert.True(UixPatchOrder.RunsAfter(Slot("other", 400, 5), Ours)); // conservative: equal counts as after
    }

    [Fact]
    public void RunsAfter_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixPatchOrder.RunsAfter(null!, Ours));
        Assert.Throws<ArgumentNullException>(() => UixPatchOrder.RunsAfter(Ours, null!));
    }

    // ---------- RunsAfter: explicit before / after ----------

    [Fact]
    public void RunsAfter_OtherBeforeNamesUs_RunsBefore_EvenWithLowerPriority()
    {
        Assert.False(UixPatchOrder.RunsAfter(Slot("other", 0, 99, before: new[] { Own }), Ours));
    }

    [Fact]
    public void RunsAfter_OtherAfterNamesUs_RunsAfter_EvenWithHigherPriority()
    {
        Assert.True(UixPatchOrder.RunsAfter(Slot("other", 800, 0, after: new[] { Own }), Ours));
    }

    [Fact]
    public void RunsAfter_OursAfterNamesOther_OtherRunsBefore_EvenWithLowerPriority()
    {
        UixPrefixSlot ours = Slot(Own, 400, 5, after: new[] { "other" });
        Assert.False(UixPatchOrder.RunsAfter(Slot("other", 0, 99), ours));
    }

    [Fact]
    public void RunsAfter_OursBeforeNamesOther_OtherRunsAfter_EvenWithHigherPriority()
    {
        UixPrefixSlot ours = Slot(Own, 400, 5, before: new[] { "other" });
        Assert.True(UixPatchOrder.RunsAfter(Slot("other", 800, 0), ours));
    }

    [Fact]
    public void RunsAfter_BeforeAfterIds_AreTrimmed()
    {
        Assert.False(UixPatchOrder.RunsAfter(Slot("other", 0, 99, before: new[] { "  betteruix.vanilla\t" }), Ours));
        Assert.True(UixPatchOrder.RunsAfter(Slot("other", 800, 0, after: new[] { " betteruix.vanilla " }), Ours));
        // The owner side is trimmed too.
        Assert.False(UixPatchOrder.RunsAfter(Slot("other", 0, 99, before: new[] { Own }), Slot("  betteruix.vanilla ", 400, 5)));
        Assert.True(UixPatchOrder.RunsAfter(Slot(" other ", 800, 0), Slot(Own, 400, 5, before: new[] { "other" })));
    }

    [Fact]
    public void RunsAfter_BeforeAfterIds_AreComparedOrdinally()
    {
        // A case-different id does not name us: priority decides.
        Assert.True(UixPatchOrder.RunsAfter(Slot("other", 0, 99, before: new[] { "BetterUIX.Vanilla" }), Ours));
        Assert.False(UixPatchOrder.RunsAfter(Slot("other", 800, 0, after: new[] { "BETTERUIX.VANILLA" }), Ours));
        Assert.True(UixPatchOrder.RunsAfter(Slot("Other", 0, 99), Slot(Own, 400, 5, after: new[] { "other" })));
        Assert.False(UixPatchOrder.RunsAfter(Slot("Other", 800, 0), Slot(Own, 400, 5, before: new[] { "other" })));
    }

    [Fact]
    public void RunsAfter_BlankOrUnrelatedIds_AreIgnored()
    {
        Assert.True(UixPatchOrder.RunsAfter(Slot("other", 0, 0, before: new[] { "", "  ", null!, "third.mod" }), Ours));
        Assert.False(UixPatchOrder.RunsAfter(Slot("other", 800, 0, after: new[] { "", "third.mod" }), Ours));
    }

    // ---------- EarlierPrefixOwners ----------

    [Fact]
    public void EarlierPrefixOwners_OwnerWhosePrefixesAllRunBefore_IsHonoured()
    {
        UixPrefixSlot?[] prefixes = { Slot("early.mod", 800, 0), Slot("early.mod", 400, 1) };
        UixHonouredHook hook = Assert.Single(UixPatchOrder.EarlierPrefixOwners(prefixes, Ours, Target));
        Assert.Equal(new UixHonouredHook("early.mod", UixPatchKind.Prefix, Target), hook);
    }

    [Fact]
    public void EarlierPrefixOwners_OwnerWithOneBeforeAndOneAfter_IsNotHonoured()
    {
        UixPrefixSlot?[] prefixes = { Slot("mixed.mod", 800, 0), Slot("mixed.mod", 0, 1) };
        Assert.Empty(UixPatchOrder.EarlierPrefixOwners(prefixes, Ours, Target));
        // Order of the two prefixes does not matter.
        Assert.Empty(UixPatchOrder.EarlierPrefixOwners(Enumerable.Reverse(prefixes).ToArray(), Ours, Target));
    }

    [Fact]
    public void EarlierPrefixOwners_OwnerRunningAfter_IsNotHonoured()
    {
        Assert.Empty(UixPatchOrder.EarlierPrefixOwners(new UixPrefixSlot?[] { Slot("late.mod", 0, 0) }, Ours, Target));
    }

    [Theory]
    [InlineData("betteruix.vanilla")]
    [InlineData("BetterUIX.Vanilla")]
    [InlineData("betteruix.other")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EarlierPrefixOwners_OwnAndBlankOwners_AreSkipped(string? owner)
    {
        UixPrefixSlot?[] prefixes = { Slot(owner, 800, 0), Slot("early.mod", 800, 1) };
        Assert.Equal(new[] { "early.mod" }, UixPatchOrder.EarlierPrefixOwners(prefixes, Ours, Target).Select(h => h.Owner));
    }

    [Fact]
    public void EarlierPrefixOwners_DistinctCaseInsensitive_FirstSeenOrder_Trimmed()
    {
        UixPrefixSlot?[] prefixes =
        {
            Slot("  Zeta.Mod ", 800, 0),
            Slot("alpha.mod", 800, 1),
            Slot("ZETA.MOD", 700, 2),
            Slot("Alpha.Mod", 600, 3),
            Slot("mid.mod", 500, 4),
        };
        IReadOnlyList<UixHonouredHook> hooks = UixPatchOrder.EarlierPrefixOwners(prefixes, Ours, Target);
        Assert.Equal(new[] { "Zeta.Mod", "alpha.mod", "mid.mod" }, hooks.Select(h => h.Owner));
    }

    [Fact]
    public void EarlierPrefixOwners_CaseDifferentSpellings_ShareOneVerdict()
    {
        // One spelling runs before, another after: the owner (case-insensitive) is not honoured.
        UixPrefixSlot?[] prefixes = { Slot("Mixed.Mod", 800, 0), Slot("mixed.mod", 0, 1) };
        Assert.Empty(UixPatchOrder.EarlierPrefixOwners(prefixes, Ours, Target));
    }

    [Fact]
    public void EarlierPrefixOwners_NullPrefixesOrOurs_IsEmpty()
    {
        Assert.Empty(UixPatchOrder.EarlierPrefixOwners(null, Ours, Target));
        Assert.Empty(UixPatchOrder.EarlierPrefixOwners(new UixPrefixSlot?[] { Slot("early.mod", 800, 0) }, null, Target));
        Assert.Empty(UixPatchOrder.EarlierPrefixOwners(Array.Empty<UixPrefixSlot?>(), Ours, Target));
    }

    [Fact]
    public void EarlierPrefixOwners_NullEntriesAndOursItself_AreSkipped()
    {
        UixPrefixSlot?[] prefixes = { null, Ours, Slot("early.mod", 800, 0), null };
        Assert.Equal(new[] { "early.mod" }, UixPatchOrder.EarlierPrefixOwners(prefixes, Ours, Target).Select(h => h.Owner));
    }

    [Fact]
    public void EarlierPrefixOwners_KindIsPrefix_TargetPassedThrough()
    {
        UixPrefixSlot?[] prefixes = { Slot("a.mod", 800, 0), Slot("b.mod", 400, 1, before: new[] { Own }) };
        IReadOnlyList<UixHonouredHook> hooks = UixPatchOrder.EarlierPrefixOwners(prefixes, Ours, "Some.Method");
        Assert.Equal(2, hooks.Count);
        Assert.All(hooks, h => Assert.Equal(UixPatchKind.Prefix, h.Kind));
        Assert.All(hooks, h => Assert.Equal("Some.Method", h.Target));
    }

    [Fact]
    public void EarlierPrefixOwners_Result_HonouredByDecide_LaterOwnerStillYields()
    {
        UixPrefixSlot?[] prefixes = { Slot("early.mod", 800, 0), Slot("late.mod", 0, 1) };
        IReadOnlyList<UixHonouredHook> honoured = UixPatchOrder.EarlierPrefixOwners(prefixes, Ours, Target);
        UixForeignPatch[] patches =
        {
            new("early.mod", UixPatchKind.Prefix, UixTargetRole.Render, Target),
            new("late.mod", UixPatchKind.Prefix, UixTargetRole.Render, Target),
        };
        UixCompatDecision d = UixCompatClassifier.Decide(UixCompatMode.Auto, patches, null, null, honoured);
        Assert.Equal(UixCompatOutcome.Yielded, d.Outcome);
        Assert.Equal("late.mod", d.Owner);
        Assert.Same(UixCompatDecision.Applied, UixCompatClassifier.Decide(UixCompatMode.Auto, patches.Take(1), null, null, honoured));
    }
}
