using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixDialogSizeMemoryTests
{
    private static UixGridSize G(int columns, int visibleRows) => new(columns, visibleRows);

    private static string[] Keys(UixDialogSizeMemory memory) => memory.Entries.Select(e => e.Key).ToArray();

    // ---------- Set / TryGet / Remove ----------

    [Fact]
    public void MaxEntries()
    {
        Assert.Equal(256, UixDialogSizeMemory.MaxEntries);
    }

    [Fact]
    public void New_IsEmpty()
    {
        var memory = new UixDialogSizeMemory();
        Assert.Equal(0, memory.Count);
        Assert.Empty(memory.Entries);
        Assert.False(memory.TryGet("a", out UixGridSize size));
        Assert.Equal(default, size);
    }

    [Fact]
    public void Set_ThenTryGet()
    {
        var memory = new UixDialogSizeMemory();
        Assert.True(memory.Set("blockentityinventory1/2/3", G(5, 2)));
        Assert.True(memory.TryGet("blockentityinventory1/2/3", out UixGridSize size));
        Assert.Equal(G(5, 2), size);
        Assert.Equal(1, memory.Count);
    }

    [Fact]
    public void TryGet_IsOrdinal()
    {
        var memory = new UixDialogSizeMemory();
        memory.Set("Chest", G(4, 3));
        Assert.False(memory.TryGet("chest", out _));
        Assert.False(memory.TryGet("Chest ", out _));
        Assert.False(memory.TryGet(null, out _));
        Assert.True(memory.TryGet("Chest", out _));
    }

    [Fact]
    public void Set_SameValue_ReturnsFalse()
    {
        var memory = new UixDialogSizeMemory();
        Assert.True(memory.Set("a", G(4, 3)));
        Assert.False(memory.Set("a", G(4, 3)));
        Assert.True(memory.Set("a", G(4, 2)));
        Assert.True(memory.TryGet("a", out UixGridSize size));
        Assert.Equal(G(4, 2), size);
        Assert.Equal(1, memory.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Set_NullOrEmptyKey_Ignored(string? key)
    {
        var memory = new UixDialogSizeMemory();
        Assert.False(memory.Set(key, G(4, 3)));
        Assert.Equal(0, memory.Count);
    }

    [Fact]
    public void Set_WhitespaceKey_IsAKey()
    {
        var memory = new UixDialogSizeMemory();
        Assert.True(memory.Set(" ", G(4, 3)));
        Assert.True(memory.TryGet(" ", out _));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-5, 3)]
    [InlineData(3, int.MinValue)]
    public void Set_ValuesBelowOne_StoredAsOne(int columns, int rows)
    {
        var memory = new UixDialogSizeMemory();
        memory.Set("a", G(columns, rows));
        Assert.True(memory.TryGet("a", out UixGridSize size));
        Assert.Equal(G(Math.Max(1, columns), Math.Max(1, rows)), size);
        // Storing the normalised value again is no change.
        Assert.False(memory.Set("a", size));
    }

    [Fact]
    public void Set_ExistingKey_MovesToEnd()
    {
        var memory = new UixDialogSizeMemory();
        memory.Set("a", G(1, 1));
        memory.Set("b", G(2, 2));
        memory.Set("c", G(3, 3));
        Assert.False(memory.Set("a", G(1, 1))); // unchanged value, still moved
        Assert.Equal(new[] { "b", "c", "a" }, Keys(memory));
    }

    [Fact]
    public void Set_BeyondMaxEntries_DropsOldest()
    {
        var memory = new UixDialogSizeMemory();
        for (int i = 0; i < UixDialogSizeMemory.MaxEntries; i++)
        {
            memory.Set("k" + i, G(1, 1));
        }
        Assert.Equal(UixDialogSizeMemory.MaxEntries, memory.Count);
        memory.Set("k0", G(2, 2)); // refresh the oldest: k1 becomes the oldest
        memory.Set("new", G(3, 3));
        Assert.Equal(UixDialogSizeMemory.MaxEntries, memory.Count);
        Assert.False(memory.TryGet("k1", out _));
        Assert.True(memory.TryGet("k0", out _));
        Assert.True(memory.TryGet("k2", out _));
        Assert.Equal("new", memory.Entries[^1].Key);
        Assert.Equal("k2", memory.Entries[0].Key);
    }

    [Fact]
    public void Remove()
    {
        var memory = new UixDialogSizeMemory();
        memory.Set("a", G(1, 1));
        memory.Set("b", G(2, 2));
        Assert.True(memory.Remove("a"));
        Assert.False(memory.Remove("a"));
        Assert.False(memory.Remove("B"));
        Assert.False(memory.Remove(null));
        Assert.False(memory.Remove(""));
        Assert.Equal(new[] { "b" }, Keys(memory));
    }

    // ---------- Parse ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n\t")]
    [InlineData("{")]
    [InlineData("{\"a\": [1, 2]")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("[[1, 2]]")]
    [InlineData("42")]
    [InlineData("\"text\"")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("{\"a\": [1, 2]} trailing")]
    public void Parse_InvalidOrNonObject_IsEmpty(string? json)
    {
        UixDialogSizeMemory memory = UixDialogSizeMemory.Parse(json);
        Assert.Equal(0, memory.Count);
    }

    [Fact]
    public void Parse_Valid()
    {
        UixDialogSizeMemory memory = UixDialogSizeMemory.Parse("{ \"a\": [4, 3], \"b\": [1, 12] }");
        Assert.Equal(new[] { "a", "b" }, Keys(memory));
        Assert.True(memory.TryGet("a", out UixGridSize a));
        Assert.Equal(G(4, 3), a);
        Assert.True(memory.TryGet("b", out UixGridSize b));
        Assert.Equal(G(1, 12), b);
    }

    [Fact]
    public void Parse_CommentsAndTrailingCommas()
    {
        const string json = "// saved sizes\n{\n  /* chest */ \"a\": [4, 3,],\n  \"b\": [2, 2], // creature\n}\n";
        UixDialogSizeMemory memory = UixDialogSizeMemory.Parse(json);
        Assert.Equal(new[] { "a", "b" }, Keys(memory));
    }

    [Theory]
    [InlineData("\"x\"")]
    [InlineData("4")]
    [InlineData("{\"c\": 4, \"r\": 3}")]
    [InlineData("[]")]
    [InlineData("[4]")]
    [InlineData("[4, 3, 2]")]
    [InlineData("[1.5, 2]")]
    [InlineData("[4, 2.5]")]
    [InlineData("[0, 3]")]
    [InlineData("[4, 0]")]
    [InlineData("[-1, 3]")]
    [InlineData("[\"4\", \"3\"]")]
    [InlineData("[4, null]")]
    [InlineData("[true, 3]")]
    [InlineData("[[4], [3]]")]
    [InlineData("[4, 3000000000]")]
    [InlineData("null")]
    public void Parse_SkipsInvalidEntries(string value)
    {
        UixDialogSizeMemory memory = UixDialogSizeMemory.Parse("{ \"bad\": " + value + ", \"good\": [2, 3] }");
        Assert.Equal(new[] { "good" }, Keys(memory));
    }

    [Fact]
    public void Parse_DuplicateKey_LastValueWins()
    {
        UixDialogSizeMemory memory = UixDialogSizeMemory.Parse("{ \"a\": [1, 1], \"b\": [2, 2], \"a\": [3, 3] }");
        Assert.True(memory.TryGet("a", out UixGridSize a));
        Assert.Equal(G(3, 3), a);
        Assert.Equal(2, memory.Count);
        Assert.Equal(new[] { "b", "a" }, Keys(memory)); // re-set moves to the end
    }

    [Fact]
    public void Parse_DuplicateKey_InvalidLastValue_KeepsEarlierValue()
    {
        UixDialogSizeMemory memory = UixDialogSizeMemory.Parse("{ \"a\": [1, 1], \"a\": [0, 0] }");
        Assert.True(memory.TryGet("a", out UixGridSize a));
        Assert.Equal(G(1, 1), a);
    }

    [Fact]
    public void Parse_MoreThanMaxEntries_KeepsLast()
    {
        int n = UixDialogSizeMemory.MaxEntries + 10;
        var json = new StringBuilder("{");
        for (int i = 0; i < n; i++)
        {
            json.Append(i == 0 ? "" : ",").Append("\"k").Append(i).Append("\": [").Append(i + 1).Append(", 1]");
        }
        json.Append('}');

        UixDialogSizeMemory memory = UixDialogSizeMemory.Parse(json.ToString());
        Assert.Equal(UixDialogSizeMemory.MaxEntries, memory.Count);
        Assert.Equal("k10", memory.Entries[0].Key);
        Assert.Equal("k" + (n - 1), memory.Entries[^1].Key);
        Assert.False(memory.TryGet("k9", out _));
    }

    [Fact]
    public void Parse_DeeplyNested_DoesNotThrow()
    {
        string nested = new string('[', 200) + new string(']', 200);
        UixDialogSizeMemory memory = UixDialogSizeMemory.Parse("{ \"a\": " + nested + " }");
        Assert.Equal(0, memory.Count);
    }

    // ---------- Serialize ----------

    [Fact]
    public void Serialize_Empty_ParsesBackEmpty()
    {
        string json = new UixDialogSizeMemory().Serialize();
        Assert.Equal(0, UixDialogSizeMemory.Parse(json).Count);
    }

    [Fact]
    public void Serialize_ParseRoundTrip()
    {
        var memory = new UixDialogSizeMemory();
        memory.Set("blockentityinventory512000/110/512000", G(5, 2));
        memory.Set("pack goat 1234", G(4, 2));
        memory.Set("quotes \"and\" \\ back\\slash", G(1, 7));
        memory.Set("ünïcödé ✓", G(12, 1));
        memory.Set("a", G(3, 3));
        memory.Set("blockentityinventory512000/110/512000", G(6, 1)); // moved to the end

        UixDialogSizeMemory back = UixDialogSizeMemory.Parse(memory.Serialize());
        Assert.Equal(memory.Entries.ToArray(), back.Entries.ToArray());
    }

    [Fact]
    public void Serialize_IsJsonObjectOfPairs()
    {
        var memory = new UixDialogSizeMemory();
        memory.Set("a", G(4, 3));
        using var doc = System.Text.Json.JsonDocument.Parse(memory.Serialize());
        System.Text.Json.JsonElement a = doc.RootElement.GetProperty("a");
        Assert.Equal(2, a.GetArrayLength());
        Assert.Equal(4, a[0].GetInt32());
        Assert.Equal(3, a[1].GetInt32());
    }

    [Fact]
    public void Serialize_FullMemory_RoundTrips()
    {
        var memory = new UixDialogSizeMemory();
        var random = new Random(1234);
        for (int i = 0; i < UixDialogSizeMemory.MaxEntries + 40; i++)
        {
            memory.Set("key" + random.Next(400), G(random.Next(1, 20), random.Next(1, 20)));
        }
        UixDialogSizeMemory back = UixDialogSizeMemory.Parse(memory.Serialize());
        Assert.Equal(memory.Entries.ToArray(), back.Entries.ToArray());
    }
}
