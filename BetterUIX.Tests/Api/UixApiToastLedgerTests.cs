using System;
using System.Linq;
using BetterUIX.Api;
using Xunit;

namespace BetterUIX.Tests.Api;

/// <summary>Bookkeeping of API toasts (<see cref="UixApiToastLedger"/>): ids, ownership, groups, pruning.</summary>
public class UixApiToastLedgerTests
{
    [Fact]
    public void Reserve_NoGroup_AlwaysNewIds_StartingAtOne()
    {
        var l = new UixApiToastLedger();
        int a = l.Reserve("mod", null, out bool ea);
        int b = l.Reserve("mod", null, out bool eb);
        Assert.Equal(1, a);
        Assert.Equal(2, b);
        Assert.False(ea);
        Assert.False(eb);
        Assert.Equal(2, l.Count);
        Assert.Equal(new UixApiToastRecord(1, "mod", null, 0), l.Get(1));
    }

    [Fact]
    public void Reserve_SameModAndGroup_SameIdAndExisting()
    {
        var l = new UixApiToastLedger();
        int first = l.Reserve("mod", "save", out bool e1);
        int again = l.Reserve("mod", "save", out bool e2);
        Assert.Equal(first, again);
        Assert.False(e1);
        Assert.True(e2);
        Assert.Equal(1, l.Count);
    }

    [Fact]
    public void Reserve_GroupsSeparatePerModAndCaseSensitive()
    {
        var l = new UixApiToastLedger();
        int a = l.Reserve("moda", "save", out _);
        int b = l.Reserve("modb", "save", out bool eb);
        int c = l.Reserve("moda", "Save", out bool ec);
        int d = l.Reserve("moda", "load", out bool ed);
        Assert.Equal(4, new[] { a, b, c, d }.Distinct().Count());
        Assert.False(eb);
        Assert.False(ec);
        Assert.False(ed);
    }

    [Fact]
    public void Reserve_UngroupedDoesNotMatchGroupedAndViceVersa()
    {
        var l = new UixApiToastLedger();
        int plain = l.Reserve("mod", null, out _);
        int grouped = l.Reserve("mod", "g", out bool e);
        Assert.NotEqual(plain, grouped);
        Assert.False(e);
    }

    [Fact]
    public void Reserve_NullMod_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new UixApiToastLedger().Reserve(null!, null, out _));
    }

    [Fact]
    public void Get_Unknown_Null()
    {
        Assert.Null(new UixApiToastLedger().Get(42));
    }

    [Fact]
    public void Bind_SetsStackId_FalseWhenGone()
    {
        var l = new UixApiToastLedger();
        int id = l.Reserve("mod", null, out _);
        Assert.True(l.Bind(id, 7));
        Assert.Equal(7, l.Get(id)!.StackId);
        Assert.True(l.TryRemove("mod", id, out _));
        Assert.False(l.Bind(id, 8));
        Assert.Null(l.Get(id));
        Assert.False(l.Bind(999, 1));
    }

    [Fact]
    public void TryRemove_OtherModsId_RefusedAndKept()
    {
        var l = new UixApiToastLedger();
        int id = l.Reserve("owner", null, out _);
        l.Bind(id, 3);
        Assert.False(l.TryRemove("thief", id, out int stack));
        Assert.Equal(0, stack);
        Assert.NotNull(l.Get(id));

        Assert.True(l.TryRemove("owner", id, out stack));
        Assert.Equal(3, stack);
        Assert.Null(l.Get(id));
        Assert.False(l.TryRemove("owner", id, out _)); // already gone
    }

    [Fact]
    public void TryRemove_Queued_ReturnsZeroStackId()
    {
        var l = new UixApiToastLedger();
        int id = l.Reserve("mod", null, out _);
        Assert.True(l.TryRemove("mod", id, out int stack));
        Assert.Equal(0, stack);
    }

    [Fact]
    public void TryRemove_ModIdComparedOrdinally()
    {
        var l = new UixApiToastLedger();
        int id = l.Reserve("mod", null, out _);
        Assert.False(l.TryRemove("MOD", id, out _));
    }

    [Fact]
    public void RemoveGroup_OnlyThatModsGroup_ReturnsStackIds()
    {
        var l = new UixApiToastLedger();
        int g = l.Reserve("mod", "g", out _);
        int other = l.Reserve("mod", "h", out _);
        int foreign = l.Reserve("else", "g", out _);
        l.Bind(g, 11);

        Assert.Equal(new[] { 11 }, l.RemoveGroup("mod", "g"));
        Assert.Null(l.Get(g));
        Assert.NotNull(l.Get(other));
        Assert.NotNull(l.Get(foreign));
        Assert.Empty(l.RemoveGroup("mod", "g"));
    }

    [Fact]
    public void RemoveGroup_Queued_ReturnsZero()
    {
        var l = new UixApiToastLedger();
        l.Reserve("mod", "g", out _);
        Assert.Equal(new[] { 0 }, l.RemoveGroup("mod", "g"));
        Assert.Equal(0, l.Count);
    }

    [Fact]
    public void RemoveMod_AllOfThatMod_BoundAndQueued()
    {
        var l = new UixApiToastLedger();
        int a = l.Reserve("mod", null, out _);
        int b = l.Reserve("mod", "g", out _);
        l.Reserve("mod", null, out _); // queued
        int foreign = l.Reserve("else", null, out _);
        l.Bind(a, 5);
        l.Bind(b, 6);
        l.Bind(foreign, 9);

        Assert.Equal(new[] { 0, 5, 6 }, l.RemoveMod("mod").OrderBy(x => x));
        Assert.Equal(1, l.Count);
        Assert.NotNull(l.Get(foreign));
        Assert.Empty(l.RemoveMod("mod"));
    }

    [Fact]
    public void Reserve_AfterGroupRemoved_NewId()
    {
        var l = new UixApiToastLedger();
        int first = l.Reserve("mod", "g", out _);
        l.RemoveGroup("mod", "g");
        int second = l.Reserve("mod", "g", out bool existing);
        Assert.NotEqual(first, second);
        Assert.False(existing);
    }

    [Fact]
    public void Prune_DropsDeadBound_KeepsQueuedAliveAndKeepId()
    {
        var l = new UixApiToastLedger();
        int queued = l.Reserve("mod", null, out _);
        int alive = l.Reserve("mod", null, out _);
        int dead = l.Reserve("mod", null, out _);
        int keep = l.Reserve("mod", null, out _);
        l.Bind(alive, 1);
        l.Bind(dead, 2);
        l.Bind(keep, 3);

        int dropped = l.Prune(stackId => stackId == 1, keepApiId: keep);

        Assert.Equal(1, dropped);
        Assert.NotNull(l.Get(queued));
        Assert.NotNull(l.Get(alive));
        Assert.Null(l.Get(dead));
        Assert.NotNull(l.Get(keep));
    }

    [Fact]
    public void Prune_NeverAsksAboutQueued()
    {
        var l = new UixApiToastLedger();
        l.Reserve("mod", null, out _);
        int calls = 0;
        Assert.Equal(0, l.Prune(_ => { calls++; return false; }));
        Assert.Equal(0, calls);
        Assert.Throws<ArgumentNullException>(() => l.Prune(null!));
    }

    [Fact]
    public void Clear_ForgetsRecords_IdsKeepCounting()
    {
        var l = new UixApiToastLedger();
        l.Reserve("mod", null, out _);
        int second = l.Reserve("mod", "g", out _);
        l.Clear();
        Assert.Equal(0, l.Count);
        int next = l.Reserve("mod", "g", out bool existing);
        Assert.False(existing);
        Assert.True(next > second);
    }
}
