using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Foreign patches a BetterUIX replacing prefix bypasses (Harmony-free part): <see cref="UixBypassedHooks.IsOwn"/>,
/// <see cref="UixBypassedHooks.ByForeignOwner"/> grouping, the <see cref="UixBypassedHooks.Message"/> and <see cref="UixBypassedHooks.CoalescedMessage"/> / <see cref="UixBypassedHooks.SteppedAsideMessage"/> Notification texts and the
/// once-per-owner <see cref="UixBypassedHookLog"/> gate. The Komet-specific hint is chosen in the mod (KometSettingsLink), not here.
/// </summary>
public class UixBypassedHooksTests
{
    private static UixBypassedHookGroup Group(string owner, params string[] methods) => new(owner, methods);

    // ---------- IsOwn ----------

    [Theory]
    [InlineData("betteruix.vanilla")]
    [InlineData("BetterUIX.Vanilla")]
    [InlineData("betteruix.anything")]
    [InlineData("BetterUix.Something.Deeper")]
    public void IsOwn_OwnIds_AreTrue(string owner)
    {
        Assert.True(UixBypassedHooks.IsOwn(owner));
    }

    [Theory]
    [InlineData("komet")]
    [InlineData("komet.sdk")]
    [InlineData("betteruixfoo")]
    [InlineData("betteruix")]
    [InlineData("bettermods.extra")]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    [InlineData(null)]
    public void IsOwn_ForeignOrBlankIds_AreFalse(string? owner)
    {
        Assert.False(UixBypassedHooks.IsOwn(owner));
    }

    /// <summary>
    /// BetterMods is a separate mod (Harmony id <c>bettermods</c>): since 1.2.10 patches the settings window's header it is reported
    /// like any other foreign owner.
    /// </summary>
    [Theory]
    [InlineData("bettermods")]
    [InlineData("BetterMods")]
    [InlineData("BETTERMODS")]
    [InlineData(" bettermods ")]
    [InlineData("\tBetterMods\n")]
    public void IsOwn_BetterMods_IsForeign(string owner)
    {
        Assert.False(UixBypassedHooks.IsOwn(owner));
    }

    [Theory]
    [InlineData("  betteruix.vanilla  ")]
    [InlineData("\tBetterUIX.Vanilla\n")]
    [InlineData(" betteruix.anything ")]
    public void IsOwn_TrimsSurroundingWhitespace(string owner)
    {
        Assert.True(UixBypassedHooks.IsOwn(owner));
    }

    [Fact]
    public void OwnOwners_ListsOnlyBetterUixVanilla()
    {
        Assert.Equal(new[] { "betteruix.vanilla" }, UixBypassedHooks.OwnOwners);
    }

    // ---------- ByForeignOwner ----------

    [Fact]
    public void ByForeignOwner_NullInput_IsEmpty()
    {
        Assert.Empty(UixBypassedHooks.ByForeignOwner(null));
    }

    [Fact]
    public void ByForeignOwner_EmptyInput_IsEmpty()
    {
        Assert.Empty(UixBypassedHooks.ByForeignOwner(Array.Empty<UixBypassedHook?>()));
    }

    [Fact]
    public void ByForeignOwner_DropsOwnOwners()
    {
        var groups = UixBypassedHooks.ByForeignOwner(new UixBypassedHook?[]
        {
            new("betteruix.vanilla", "A.M"),
            new("betteruix.other", "B.M"),
            new("komet", "C.M"),
        });

        UixBypassedHookGroup only = Assert.Single(groups);
        Assert.Equal("komet", only.Owner);
        Assert.Equal(new[] { "C.M" }, only.Methods);
    }

    [Fact]
    public void ByForeignOwner_ReportsBetterMods()
    {
        // BetterMods 1.2.10's footprint on GuiCompositeSettings (VS 1.22.7), next to BetterUIX's own patch.
        var groups = UixBypassedHooks.ByForeignOwner(new UixBypassedHook?[]
        {
            new("betteruix.vanilla", "GuiCompositeSettings.OpenSettingsMenu"),
            new("bettermods", "GuiCompositeSettings.ComposerHeader"),
            new("komet", "GuiCompositeSettings.OnGraphicsOptions"),
            new("bettermods", "GuiCompositeSettings.updateButtonBounds"),
        });

        Assert.Equal(new[] { "bettermods", "komet" }, groups.Select(g => g.Owner));
        Assert.Equal(
            new[] { "GuiCompositeSettings.ComposerHeader", "GuiCompositeSettings.updateButtonBounds" },
            groups[0].Methods);
    }

    [Fact]
    public void ByForeignOwner_DropsNullHooks()
    {
        var groups = UixBypassedHooks.ByForeignOwner(new UixBypassedHook?[] { null, new("komet", "A.M"), null });

        UixBypassedHookGroup only = Assert.Single(groups);
        Assert.Equal("komet", only.Owner);
        Assert.Equal(new[] { "A.M" }, only.Methods);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData(null)]
    public void ByForeignOwner_DropsBlankMethods(string? method)
    {
        var groups = UixBypassedHooks.ByForeignOwner(new UixBypassedHook?[] { new("komet", method!) });

        Assert.Empty(groups);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ByForeignOwner_BlankOwner_IsUnknownOwner(string? owner)
    {
        var groups = UixBypassedHooks.ByForeignOwner(new UixBypassedHook?[] { new(owner, "A.M") });

        UixBypassedHookGroup only = Assert.Single(groups);
        Assert.Equal(UixBypassedHooks.UnknownOwner, only.Owner);
        Assert.Equal(new[] { "A.M" }, only.Methods);
    }

    [Fact]
    public void ByForeignOwner_AllBlankOwners_ShareOneUnknownGroup()
    {
        var groups = UixBypassedHooks.ByForeignOwner(new UixBypassedHook?[]
        {
            new(null, "A.M"),
            new("", "B.M"),
            new("  ", "A.M"),
        });

        UixBypassedHookGroup only = Assert.Single(groups);
        Assert.Equal(UixBypassedHooks.UnknownOwner, only.Owner);
        Assert.Equal(new[] { "A.M", "B.M" }, only.Methods);
    }

    [Fact]
    public void ByForeignOwner_OwnersInFirstSeenOrder()
    {
        var groups = UixBypassedHooks.ByForeignOwner(new UixBypassedHook?[]
        {
            new("zeta", "A.M"),
            new("alpha", "A.M"),
            new("zeta", "B.M"),
            new("mid", "A.M"),
            new("alpha", "C.M"),
        });

        Assert.Equal(new[] { "zeta", "alpha", "mid" }, groups.Select(g => g.Owner));
    }

    [Fact]
    public void ByForeignOwner_MethodsDistinctInFirstSeenOrder()
    {
        var groups = UixBypassedHooks.ByForeignOwner(new UixBypassedHook?[]
        {
            new("komet", "Z.M"),
            new("komet", "A.M"),
            new("komet", "Z.M"),
            new("komet", "M.M"),
            new("komet", "A.M"),
        });

        UixBypassedHookGroup only = Assert.Single(groups);
        Assert.Equal(new[] { "Z.M", "A.M", "M.M" }, only.Methods);
    }

    [Fact]
    public void ByForeignOwner_MethodDedupIsOrdinal()
    {
        var groups = UixBypassedHooks.ByForeignOwner(new UixBypassedHook?[] { new("komet", "A.M"), new("komet", "a.m") });

        Assert.Equal(new[] { "A.M", "a.m" }, Assert.Single(groups).Methods);
    }

    [Fact]
    public void ByForeignOwner_OwnerGroupingIsOrdinal()
    {
        var groups = UixBypassedHooks.ByForeignOwner(new UixBypassedHook?[]
        {
            new("Komet", "A.M"),
            new("komet", "B.M"),
            new("Komet", "C.M"),
        });

        Assert.Equal(2, groups.Count);
        Assert.Equal("Komet", groups[0].Owner);
        Assert.Equal(new[] { "A.M", "C.M" }, groups[0].Methods);
        Assert.Equal("komet", groups[1].Owner);
        Assert.Equal(new[] { "B.M" }, groups[1].Methods);
    }

    [Fact]
    public void ByForeignOwner_TrimsOwnerBeforeGrouping()
    {
        var groups = UixBypassedHooks.ByForeignOwner(new UixBypassedHook?[] { new(" komet ", "A.M"), new("komet", "B.M") });

        UixBypassedHookGroup only = Assert.Single(groups);
        Assert.Equal("komet", only.Owner);
        Assert.Equal(new[] { "A.M", "B.M" }, only.Methods);
    }

    // ---------- Message ----------

    [Fact]
    public void Message_SingleMethod_UsesSingularWording()
    {
        string text = UixBypassedHooks.Message("BetterUIX's settings window", Group("komet", "GuiCompositeSettings.OnGraphicsOptions"));

        Assert.Equal(
            "[BetterUIX] 'komet' patches GuiCompositeSettings.OnGraphicsOptions; BetterUIX's settings window replaces the vanilla code "
            + "that calls that method, so this hook does not run while it is used.",
            text);
    }

    [Fact]
    public void Message_SeveralMethods_UsesPluralWordingAndCommaList()
    {
        string text = UixBypassedHooks.Message("X", Group("komet", "A.M", "B.M", "C.M"));

        Assert.Equal(
            "[BetterUIX] 'komet' patches A.M, B.M, C.M; X replaces the vanilla code that calls those methods, so these hooks do not run "
            + "while it is used.",
            text);
        Assert.DoesNotContain("that method", text);
        Assert.DoesNotContain("this hook does", text);
    }

    [Fact]
    public void Message_NoRestoreNoHint_EndsAfterMainSentence()
    {
        string text = UixBypassedHooks.Message("X", Group("komet", "A.M"));

        Assert.EndsWith("while it is used.", text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Message_BlankRestoreAndHint_AreOmitted(string? blank)
    {
        string plain = UixBypassedHooks.Message("X", Group("komet", "A.M"));

        Assert.Equal(plain, UixBypassedHooks.Message("X", Group("komet", "A.M"), blank, blank));
    }

    [Fact]
    public void Message_RestoreOnly_IsAppendedAsSentence()
    {
        string text = UixBypassedHooks.Message("X", Group("komet", "A.M"), restore: "Turn it off to get the vanilla window back");

        Assert.EndsWith("while it is used. Turn it off to get the vanilla window back.", text);
    }

    [Fact]
    public void Message_HintOnly_IsAppendedAsSentence()
    {
        string text = UixBypassedHooks.Message("X", Group("komet", "A.M"), hint: "Use Komet's own button");

        Assert.EndsWith("while it is used. Use Komet's own button.", text);
    }

    [Fact]
    public void Message_RestoreThenHint_InThatOrder()
    {
        string text = UixBypassedHooks.Message("X", Group("komet", "A.M"), "Restore it", "A hint");

        Assert.EndsWith("while it is used. Restore it. A hint.", text);
    }

    [Theory]
    [InlineData("Restore it.")]
    [InlineData("Restore it...")]
    [InlineData("  Restore it.  ")]
    [InlineData("Restore it")]
    public void Message_Restore_TrailingPeriodsTrimmedAndExactlyOneAdded(string restore)
    {
        string text = UixBypassedHooks.Message("X", Group("komet", "A.M"), restore);

        Assert.EndsWith(" Restore it.", text);
        Assert.DoesNotContain("..", text);
    }

    [Theory]
    [InlineData("A hint.")]
    [InlineData("A hint....")]
    [InlineData("\tA hint.\n")]
    public void Message_Hint_TrailingPeriodsTrimmedAndExactlyOneAdded(string hint)
    {
        string text = UixBypassedHooks.Message("X", Group("komet", "A.M"), hint: hint);

        Assert.EndsWith(" A hint.", text);
        Assert.DoesNotContain("..", text);
    }

    [Fact]
    public void Message_Replacement_IsTrimmedOfWhitespaceAndTrailingPeriods()
    {
        string text = UixBypassedHooks.Message("  The window.. ", Group("komet", "A.M"));

        Assert.Contains("; The window replaces the vanilla", text);
    }

    [Fact]
    public void Message_NullGroup_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixBypassedHooks.Message("X", null!));
    }

    [Fact]
    public void Message_UnknownOwnerGroup_QuotesPlaceholder()
    {
        string text = UixBypassedHooks.Message("X", Group(UixBypassedHooks.UnknownOwner, "A.M"));

        Assert.StartsWith("[BetterUIX] '(unknown owner)' patches A.M;", text);
    }

    // ---------- CoalescedMessage ----------

    [Fact]
    public void CoalescedMessage_SingleMethod_UsesSingularWording()
    {
        string text = UixBypassedHooks.CoalescedMessage("Crafting grid batching",
            Group("itemsyncfixes", "InventoryCraftingGrid.OnItemSlotModified"));

        Assert.Equal(
            "[BetterUIX] 'itemsyncfixes' patches InventoryCraftingGrid.OnItemSlotModified; Crafting grid batching defers the vanilla code "
            + "that calls that method and runs it once afterwards, so this hook runs once per batch (for the last change only) instead of "
            + "once per change.",
            text);
        Assert.DoesNotContain("those methods", text);
        Assert.DoesNotContain("these hooks", text);
    }

    [Fact]
    public void CoalescedMessage_SeveralMethods_UsesPluralWordingAndCommaList()
    {
        string text = UixBypassedHooks.CoalescedMessage("X", Group("other", "A.M", "B.M"));

        Assert.Equal(
            "[BetterUIX] 'other' patches A.M, B.M; X defers the vanilla code that calls those methods and runs it once afterwards, so "
            + "these hooks run once per batch (for the last change only) instead of once per change.",
            text);
        Assert.DoesNotContain("that method", text);
        Assert.DoesNotContain("this hook runs", text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CoalescedMessage_BlankRestore_IsOmitted(string? blank)
    {
        string text = UixBypassedHooks.CoalescedMessage("X", Group("other", "A.M"), blank);

        Assert.Equal(UixBypassedHooks.CoalescedMessage("X", Group("other", "A.M")), text);
        Assert.EndsWith("instead of once per change.", text);
    }

    [Theory]
    [InlineData("Set CoalesceCraftingGridMatching to false")]
    [InlineData("Set CoalesceCraftingGridMatching to false.")]
    [InlineData("Set CoalesceCraftingGridMatching to false...")]
    [InlineData("  Set CoalesceCraftingGridMatching to false.  ")]
    [InlineData("\tSet CoalesceCraftingGridMatching to false\n")]
    public void CoalescedMessage_Restore_TrimmedWithExactlyOneTrailingPeriod(string restore)
    {
        string text = UixBypassedHooks.CoalescedMessage("X", Group("other", "A.M"), restore);

        Assert.EndsWith("instead of once per change. Set CoalesceCraftingGridMatching to false.", text);
        Assert.DoesNotContain("..", text);
        Assert.DoesNotContain("  ", text);
    }

    [Fact]
    public void CoalescedMessage_Replacement_IsTrimmedOfWhitespaceAndTrailingPeriods()
    {
        string text = UixBypassedHooks.CoalescedMessage("  The batching.. ", Group("other", "A.M"));

        Assert.Contains("; The batching defers the vanilla", text);
    }

    [Fact]
    public void CoalescedMessage_NullGroup_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixBypassedHooks.CoalescedMessage("X", null!));
        Assert.Throws<ArgumentNullException>(() => UixBypassedHooks.CoalescedMessage("X", null!, "Restore it"));
    }

    // ---------- SteppedAsideMessage ----------

    [Fact]
    public void SteppedAsideMessage_SingleMethod_UsesSingularWording()
    {
        string text = UixBypassedHooks.SteppedAsideMessage("slot drawing hooks",
            Group("slotmod", "GuiElementItemSlotGridBase.DrawSlotBackgrounds"), "every slot grid draws like vanilla");

        Assert.Equal(
            "[BetterUIX] Stepped aside for slotmod's slot drawing hooks on GuiElementItemSlotGridBase.DrawSlotBackgrounds: "
            + "every slot grid draws like vanilla, so this hook runs.",
            text);
        Assert.DoesNotContain("these hooks", text);
    }

    [Fact]
    public void SteppedAsideMessage_SeveralMethods_UsesPluralWordingAndCommaList()
    {
        string text = UixBypassedHooks.SteppedAsideMessage("slot drawing hooks", Group("other", "A.M", "B.M", "C.M"), "grids draw like vanilla");

        Assert.Equal(
            "[BetterUIX] Stepped aside for other's slot drawing hooks on A.M, B.M, C.M: grids draw like vanilla, so these hooks run.",
            text);
        Assert.DoesNotContain("this hook runs", text);
    }

    [Theory]
    [InlineData("set CompatModes.RestyleSlotGrids to force")]
    [InlineData("set CompatModes.RestyleSlotGrids to force.")]
    [InlineData("  set CompatModes.RestyleSlotGrids to force..  ")]
    [InlineData("Set CompatModes.RestyleSlotGrids to force")]
    public void SteppedAsideMessage_Hint_CapitalisedTrimmedWithOneTrailingPeriod(string hint)
    {
        string text = UixBypassedHooks.SteppedAsideMessage("hooks", Group("other", "A.M"), "vanilla", hint);

        Assert.EndsWith(", so this hook runs. Set CompatModes.RestyleSlotGrids to force.", text);
        Assert.DoesNotContain("..", text);
        Assert.DoesNotContain("  ", text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SteppedAsideMessage_NoHint_NothingAppended(string? hint)
    {
        string text = UixBypassedHooks.SteppedAsideMessage("hooks", Group("other", "A.M"), "vanilla", hint);

        Assert.Equal("[BetterUIX] Stepped aside for other's hooks on A.M: vanilla, so this hook runs.", text);
        Assert.Equal(UixBypassedHooks.SteppedAsideMessage("hooks", Group("other", "A.M"), "vanilla"), text);
    }

    [Fact]
    public void SteppedAsideMessage_HooksAndOutcome_TrimmedOfWhitespaceAndTrailingPeriods()
    {
        string text = UixBypassedHooks.SteppedAsideMessage("  slot hooks. ", Group("other", "A.M"), " grids draw like vanilla.. ");

        Assert.Equal("[BetterUIX] Stepped aside for other's slot hooks on A.M: grids draw like vanilla, so this hook runs.", text);
    }

    [Fact]
    public void SteppedAsideMessage_NullGroup_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixBypassedHooks.SteppedAsideMessage("hooks", null!, "vanilla"));
        Assert.Throws<ArgumentNullException>(() => UixBypassedHooks.SteppedAsideMessage("hooks", null!, "vanilla", "a hint"));
    }

    // ---------- IsOwnedBy ----------

    [Theory]
    [InlineData("komet", "komet")]
    [InlineData("Komet", "komet")]
    [InlineData("KOMET", "Komet")]
    [InlineData("komet.shaders", "komet")]
    [InlineData("Komet.Shaders.Deeper", "KOMET")]
    [InlineData(" komet ", "komet")]
    [InlineData("\tkomet.shaders\n", "komet")]
    [InlineData("komet", " KOMET ")]
    [InlineData("komet.", "komet")]
    public void IsOwnedBy_TheModIdOrASubId_IsTrue(string owner, string modId)
    {
        Assert.True(UixBypassedHooks.IsOwnedBy(owner, modId));
    }

    [Theory]
    [InlineData("kometextra", "komet")]
    [InlineData("komet-x", "komet")]
    [InlineData("komet_x", "komet")]
    [InlineData("xkomet.a", "komet")]
    [InlineData("xkomet", "komet")]
    [InlineData("kome", "komet")]
    [InlineData("komet", "komet.shaders")]
    [InlineData("other.komet", "komet")]
    public void IsOwnedBy_OtherIds_AreFalse(string owner, string modId)
    {
        Assert.False(UixBypassedHooks.IsOwnedBy(owner, modId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void IsOwnedBy_BlankOwner_IsFalse(string? owner)
    {
        Assert.False(UixBypassedHooks.IsOwnedBy(owner, "komet"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void IsOwnedBy_BlankModId_IsFalse(string? modId)
    {
        Assert.False(UixBypassedHooks.IsOwnedBy("komet", modId));
        Assert.False(UixBypassedHooks.IsOwnedBy(".", modId));
    }

    [Fact]
    public void IsOwnedBy_BothBlank_IsFalse()
    {
        Assert.False(UixBypassedHooks.IsOwnedBy(null, null));
        Assert.False(UixBypassedHooks.IsOwnedBy("", ""));
        Assert.False(UixBypassedHooks.IsOwnedBy(" ", " "));
    }

    // ---------- UixBypassedHookLog ----------

    [Fact]
    public void TryReport_FirstTimePerOwner_IsTrue_ThenFalse()
    {
        var log = new UixBypassedHookLog();

        Assert.True(log.TryReport("komet"));
        Assert.False(log.TryReport("komet"));
        Assert.False(log.TryReport("komet"));
        Assert.True(log.TryReport("other"));
        Assert.False(log.TryReport("other"));
    }

    [Fact]
    public void TryReport_IsOrdinal()
    {
        var log = new UixBypassedHookLog();

        Assert.True(log.TryReport("komet"));
        Assert.True(log.TryReport("Komet"));
        Assert.True(log.TryReport("KOMET"));
        Assert.False(log.TryReport("Komet"));
    }

    [Fact]
    public void TryReport_Null_IsAlwaysFalse()
    {
        var log = new UixBypassedHookLog();

        Assert.False(log.TryReport(null));
        Assert.False(log.TryReport(null));
    }

    [Fact]
    public void Reset_ReopensEveryOwner()
    {
        var log = new UixBypassedHookLog();
        Assert.True(log.TryReport("komet"));
        Assert.True(log.TryReport("other"));

        log.Reset();

        Assert.True(log.TryReport("komet"));
        Assert.True(log.TryReport("other"));
        Assert.False(log.TryReport("komet"));
    }

    [Fact]
    public void Logs_AreIndependentInstances()
    {
        var a = new UixBypassedHookLog();
        var b = new UixBypassedHookLog();

        Assert.True(a.TryReport("komet"));
        Assert.True(b.TryReport("komet"));
    }

    [Fact]
    public async Task TryReport_ConcurrentSameOwner_ExactlyOneTrue()
    {
        const int Threads = 32;
        const int Rounds = 50;
        for (int round = 0; round < Rounds; round++)
        {
            var log = new UixBypassedHookLog();
            using var start = new ManualResetEventSlim(false);
            Task<bool>[] tasks = Enumerable.Range(0, Threads)
                .Select(_ => Task.Factory.StartNew(() =>
                {
                    start.Wait();
                    return log.TryReport("komet");
                }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default))
                .ToArray();
            start.Set();
            bool[] results = await Task.WhenAll(tasks);

            Assert.Equal(1, results.Count(r => r));
        }
    }
}
