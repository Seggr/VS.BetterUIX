using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// BetterUIX's own per-group chat log (<see cref="UixChatLog"/>, chat copy's "Copy all"): the newest <see cref="UixChatLog.Capacity"/>
/// lines of each group (clamped to [30, 5000]), lowering the capacity trims every group, <see cref="UixChatLog.Seed"/> fills only an empty
/// group, <see cref="UixChatLog.KeepNewest"/> drops old lines, <see cref="UixChatLog.Lines"/> returns a copy, unknown groups read empty.
/// </summary>
public class UixChatLogTests
{
    private static string[] Numbered(int from, int count) => Enumerable.Range(from, count).Select(i => i.ToString()).ToArray();

    private static UixChatLog Filled(int capacity, int groupId, int count)
    {
        var log = new UixChatLog(capacity);
        foreach (string line in Numbered(0, count))
        {
            log.Add(groupId, line);
        }
        return log;
    }

    // ---------- Capacity ----------

    [Fact]
    public void DefaultCapacity_Is500()
    {
        Assert.Equal(UixChatCopy.DefaultHistoryMax, new UixChatLog().Capacity);
        Assert.Equal(500, new UixChatLog().Capacity);
    }

    [Theory]
    [InlineData(int.MinValue, 30)]
    [InlineData(0, 30)]
    [InlineData(10, 30)]
    [InlineData(30, 30)]
    [InlineData(123, 123)]
    [InlineData(5000, 5000)]
    [InlineData(9999, 5000)]
    public void Constructor_CapacityClamped(int capacity, int expected)
        => Assert.Equal(expected, new UixChatLog(capacity).Capacity);

    [Theory]
    [InlineData(-1, 30)]
    [InlineData(10, 30)]
    [InlineData(77, 77)]
    [InlineData(6000, 5000)]
    public void SetCapacity_Clamped(int capacity, int expected)
    {
        var log = new UixChatLog { Capacity = capacity };
        Assert.Equal(expected, log.Capacity);
    }

    // ---------- Add ----------

    [Fact]
    public void Add_AppendsOldestFirst()
    {
        var log = new UixChatLog();
        log.Add(0, "a");
        log.Add(0, "b");
        log.Add(0, "c");
        Assert.Equal(3, log.Count(0));
        Assert.Equal(new[] { "a", "b", "c" }, log.Lines(0));
    }

    [Fact]
    public void Add_PastCap_DropsOldest()
    {
        UixChatLog log = Filled(30, 0, 35);
        Assert.Equal(30, log.Count(0));
        Assert.Equal(Numbered(5, 30), log.Lines(0));
    }

    [Fact]
    public void Add_AtExactlyCap_KeepsAll()
    {
        UixChatLog log = Filled(30, 0, 30);
        Assert.Equal(Numbered(0, 30), log.Lines(0));
    }

    [Fact]
    public void Add_Null_StoredAsEmpty()
    {
        var log = new UixChatLog();
        log.Add(4, null);
        Assert.Equal(new[] { "" }, log.Lines(4));
    }

    [Fact]
    public void Add_GroupsIndependent_CapPerGroup()
    {
        var log = new UixChatLog(30);
        foreach (string line in Numbered(0, 40))
        {
            log.Add(0, line);
        }
        log.Add(-1, "server");
        Assert.Equal(30, log.Count(0));
        Assert.Equal(new[] { "server" }, log.Lines(-1));
        Assert.Equal(new[] { 0, -1 }, log.Groups.OrderByDescending(g => g));
    }

    // ---------- Lowering Capacity ----------

    [Fact]
    public void LoweringCapacity_TrimsEveryGroup_KeepsNewest()
    {
        var log = new UixChatLog(100);
        foreach (string line in Numbered(0, 40))
        {
            log.Add(0, line);
            log.Add(7, "g" + line);
        }
        log.Add(9, "short");

        log.Capacity = 30;

        Assert.Equal(30, log.Capacity);
        Assert.Equal(Numbered(10, 30), log.Lines(0));
        Assert.Equal(Numbered(10, 30).Select(s => "g" + s), log.Lines(7));
        Assert.Equal(new[] { "short" }, log.Lines(9));
    }

    [Fact]
    public void LoweringCapacityBelowMin_ClampedThenTrimmed()
    {
        var log = new UixChatLog(100);
        foreach (string line in Numbered(0, 50))
        {
            log.Add(0, line);
        }

        log.Capacity = 5;

        Assert.Equal(30, log.Capacity);
        Assert.Equal(Numbered(20, 30), log.Lines(0));
    }

    [Fact]
    public void RaisingCapacity_KeepsLines_LaterAddsKeepMore()
    {
        UixChatLog log = Filled(30, 0, 40);
        log.Capacity = 50;
        Assert.Equal(Numbered(10, 30), log.Lines(0));

        foreach (string line in Numbered(40, 20))
        {
            log.Add(0, line);
        }
        Assert.Equal(Numbered(10, 50), log.Lines(0));
    }

    // ---------- Seed ----------

    [Fact]
    public void Seed_EmptyGroup_FillsOldestFirst_ReturnsTrue()
    {
        var log = new UixChatLog();
        Assert.True(log.Seed(0, new[] { "a", null, "c" }));
        Assert.Equal(new[] { "a", "", "c" }, log.Lines(0));
    }

    [Fact]
    public void Seed_MoreThanCapacity_KeepsNewest()
    {
        var log = new UixChatLog(30);
        Assert.True(log.Seed(2, Numbered(0, 45)));
        Assert.Equal(Numbered(15, 30), log.Lines(2));
    }

    [Fact]
    public void Seed_GroupWithLines_ReturnsFalse_Unchanged()
    {
        var log = new UixChatLog();
        log.Add(0, "own");
        Assert.False(log.Seed(0, new[] { "a", "b" }));
        Assert.Equal(new[] { "own" }, log.Lines(0));
    }

    [Fact]
    public void Seed_OnlyTheEmptyGroup_OthersUntouched()
    {
        var log = new UixChatLog();
        log.Add(0, "own");
        Assert.True(log.Seed(1, new[] { "x" }));
        Assert.Equal(new[] { "own" }, log.Lines(0));
        Assert.Equal(new[] { "x" }, log.Lines(1));
    }

    [Fact]
    public void Seed_GroupEmptiedByKeepNewest_SeedsAgain()
    {
        var log = new UixChatLog();
        log.Add(0, "old");
        log.KeepNewest(0, 0);
        Assert.True(log.Seed(0, new[] { "new" }));
        Assert.Equal(new[] { "new" }, log.Lines(0));
    }

    [Fact]
    public void Seed_EmptySequence_True_GroupKnownButEmpty_SecondSeedStillWorks()
    {
        var log = new UixChatLog();
        Assert.True(log.Seed(3, Array.Empty<string?>()));
        Assert.Contains(3, log.Groups);
        Assert.Equal(0, log.Count(3));
        Assert.True(log.Seed(3, new[] { "a" }));
        Assert.Equal(new[] { "a" }, log.Lines(3));
    }

    [Fact]
    public void Seed_NullLines_Throws()
        => Assert.Throws<ArgumentNullException>(() => new UixChatLog().Seed(0, null!));

    // ---------- KeepNewest ----------

    [Fact]
    public void KeepNewest_DropsOldest()
    {
        UixChatLog log = Filled(30, 0, 10);
        log.KeepNewest(0, 3);
        Assert.Equal(new[] { "7", "8", "9" }, log.Lines(0));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(int.MaxValue)]
    public void KeepNewest_AtLeastCount_Unchanged(int keep)
    {
        UixChatLog log = Filled(30, 0, 10);
        log.KeepNewest(0, keep);
        Assert.Equal(Numbered(0, 10), log.Lines(0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void KeepNewest_ZeroOrLess_Empties_GroupStaysKnown(int keep)
    {
        UixChatLog log = Filled(30, 0, 10);
        log.KeepNewest(0, keep);
        Assert.Equal(0, log.Count(0));
        Assert.Empty(log.Lines(0));
        Assert.Contains(0, log.Groups);
    }

    [Fact]
    public void KeepNewest_OnlyThatGroup()
    {
        var log = new UixChatLog();
        log.Seed(0, new[] { "a", "b" });
        log.Seed(1, new[] { "c", "d" });
        log.KeepNewest(0, 1);
        Assert.Equal(new[] { "b" }, log.Lines(0));
        Assert.Equal(new[] { "c", "d" }, log.Lines(1));
    }

    [Fact]
    public void KeepNewest_UnknownGroup_NoOp_NotCreated()
    {
        var log = new UixChatLog();
        log.KeepNewest(42, 5);
        Assert.DoesNotContain(42, log.Groups);
        Assert.Empty(log.Groups);
    }

    // ---------- Lines / unknown groups / Clear ----------

    [Fact]
    public void Lines_ReturnsACopy()
    {
        var log = new UixChatLog();
        log.Add(0, "a");
        log.Add(0, "b");

        IReadOnlyList<string> before = log.Lines(0);
        log.Add(0, "c");
        log.KeepNewest(0, 1);

        Assert.Equal(new[] { "a", "b" }, before);
        Assert.Equal(new[] { "c" }, log.Lines(0));

        if (log.Lines(0) is string[] array)
        {
            array[0] = "mutated";
        }
        Assert.Equal(new[] { "c" }, log.Lines(0));
    }

    [Fact]
    public void UnknownGroup_CountZero_LinesEmpty_NotCreated()
    {
        var log = new UixChatLog();
        log.Add(0, "a");
        Assert.Equal(0, log.Count(99));
        Assert.Empty(log.Lines(99));
        Assert.Equal(new[] { 0 }, log.Groups);
    }

    [Fact]
    public void NewLog_NoGroups()
        => Assert.Empty(new UixChatLog().Groups);

    [Fact]
    public void Clear_ForgetsEveryGroup_SeedWorksAfter()
    {
        var log = new UixChatLog();
        log.Add(0, "a");
        log.Add(1, "b");
        log.Clear();
        Assert.Empty(log.Groups);
        Assert.Equal(0, log.Count(0));
        Assert.True(log.Seed(0, new[] { "x" }));
    }
}
