using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BetterUIX.Search;
using Xunit;

namespace BetterUIX.Tests.Search;

/// <summary>
/// <see cref="UixHandbookIndex"/> life cycle: upsert by key, generations and <see cref="UixHandbookIndex.DeleteStale"/>, clear,
/// count, browse order, fuzzy suggestions, the Lucene word rules, and the disposed state.
/// </summary>
public sealed class UixHandbookIndexTests
{
    private static UixHandbookEntry Page(string key, string title, string body = "", int order = 0, bool duplicate = false,
        string? category = "stack") => new()
    {
        Key = key,
        Title = title,
        Body = body,
        Order = order,
        IsDuplicate = duplicate,
        CategoryCode = category,
        Kind = UixHandbookKinds.FromCategoryCode(category),
    };

    private static string[] Keys(UixHandbookResults results) => results.Hits.Select(h => h.Key).ToArray();

    private static string[] SearchKeys(UixHandbookIndex index, string text) => Keys(index.Search(new UixHandbookQuery { Text = text }));

    [Fact]
    public void UpsertReplacesByKey()
    {
        using var index = new UixHandbookIndex();
        Assert.Equal(2, index.Upsert(new[] { Page("a", "Iron ingot"), Page("b", "Copper ingot") }));
        Assert.Equal(1, index.Upsert(new[] { Page("a", "Tin plate") }));

        Assert.Equal(2, index.Count);
        Assert.True(index.TryGet("a", out UixHandbookEntry? a));
        Assert.Equal("Tin plate", a!.Title);
        Assert.Equal(new[] { "b" }, SearchKeys(index, "ingot"));
        Assert.Equal(new[] { "a" }, SearchKeys(index, "plate"));
        Assert.Empty(SearchKeys(index, "iron"));
    }

    [Fact]
    public void UpsertSameKeyTwiceInOneBatchKeepsTheLast()
    {
        using var index = new UixHandbookIndex();
        index.Upsert(new[] { Page("a", "first version"), Page("a", "second version") });
        Assert.Equal(1, index.Count);
        Assert.Empty(SearchKeys(index, "first"));
        Assert.Equal(new[] { "a" }, SearchKeys(index, "second"));
    }

    [Fact]
    public void UpsertSkipsNullEntries()
    {
        using var index = new UixHandbookIndex();
        Assert.Equal(1, index.Upsert(new UixHandbookEntry[] { null!, Page("a", "Iron") }));
        Assert.Equal(1, index.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void UpsertWithEmptyKeyThrows(string? key)
    {
        using var index = new UixHandbookIndex();
        Assert.Throws<ArgumentException>(() => index.Upsert(new[] { new UixHandbookEntry { Key = key!, Title = "x" } }));
        Assert.Throws<ArgumentNullException>(() => index.Upsert(null!));
    }

    [Fact]
    public void DeleteStaleRemovesOlderGenerationsOnly()
    {
        using var index = new UixHandbookIndex();
        index.Upsert(new[] { Page("a", "iron one"), Page("b", "iron two"), Page("c", "iron three") }, generation: 1);
        index.Upsert(new[] { Page("b", "iron two again") }, generation: 2);
        index.Upsert(new[] { Page("d", "iron four") }, generation: 3);

        Assert.Equal(2, index.DeleteStale(2));
        Assert.Equal(2, index.Count);
        Assert.False(index.TryGet("a", out _));
        Assert.False(index.TryGet("c", out _));
        Assert.Equal(new[] { "b", "d" }, SearchKeys(index, "iron").OrderBy(k => k, StringComparer.Ordinal));
        Assert.Equal(new[] { "b", "d" }, Keys(index.Search(new UixHandbookQuery { Text = "iron" }, forceLinear: true)).OrderBy(k => k, StringComparer.Ordinal));

        Assert.Equal(0, index.DeleteStale(2));
        Assert.Equal(1, index.DeleteStale(3));
        Assert.Equal(new[] { "d" }, SearchKeys(index, "iron"));
    }

    [Fact]
    public void DeleteStaleRemovesLongRunPagesFromTheAlwaysCandidates()
    {
        using var index = new UixHandbookIndex();
        string run = new string('r', 300);
        index.Upsert(new[] { Page("long", "Long", run) }, generation: 1);
        index.Upsert(new[] { Page("short", "Short", "rrr") }, generation: 2);
        Assert.Equal(new[] { "long", "short" }, SearchKeys(index, "rrr").OrderBy(k => k, StringComparer.Ordinal));
        index.DeleteStale(2);
        Assert.Equal(new[] { "short" }, SearchKeys(index, "rrr"));
    }

    [Fact]
    public void ClearRemovesEverything()
    {
        using var index = new UixHandbookIndex();
        index.Upsert(new[] { Page("a", "Iron"), Page("b", "Iron " + new string('x', 300)) });
        index.Clear();
        Assert.Equal(0, index.Count);
        Assert.Empty(SearchKeys(index, "iron"));
        Assert.Empty(index.Browse(new UixHandbookQuery()).Hits);
        Assert.Empty(index.GetEntries());

        index.Upsert(new[] { Page("c", "Iron") });
        Assert.Equal(new[] { "c" }, SearchKeys(index, "iron"));
    }

    [Fact]
    public void CountIncludesEntriesNotYetRefreshed()
    {
        using var index = new UixHandbookIndex();
        index.Upsert(new[] { Page("a", "Iron") }, refresh: false);
        Assert.Equal(1, index.Count);
        // Lucene has not seen it yet (documented): only the linear path finds it before a refresh.
        Assert.Empty(SearchKeys(index, "iron"));
        Assert.Equal(new[] { "a" }, Keys(index.Search(new UixHandbookQuery { Text = "iron" }, forceLinear: true)));
        index.Refresh();
        Assert.Equal(new[] { "a" }, SearchKeys(index, "iron"));
    }

    [Fact]
    public void BrowseIsOrderThenKeyAndSkipsDuplicates()
    {
        using var index = new UixHandbookIndex();
        index.Upsert(new[]
        {
            Page("c", "C", order: 2), Page("b", "B", order: 1), Page("a", "A", order: 1), Page("B", "upper B", order: 1),
            Page("dup", "D", order: 0, duplicate: true), Page("z", "Z", order: 0),
        });
        Assert.Equal(new[] { "z", "B", "a", "b", "c" }, Keys(index.Browse(new UixHandbookQuery())));
        Assert.Equal(new[] { "dup", "z", "B", "a", "b", "c" }, Keys(index.Browse(new UixHandbookQuery { IncludeDuplicates = true })));
        Assert.Equal(UixHandbookSearchPath.Browse, index.Browse(new UixHandbookQuery()).Path);
        // Empty search text browses too (ignoring the regex), whitespace-only text does not.
        Assert.Equal(new[] { "z", "B", "a", "b", "c" }, SearchKeys(index, ""));
        Assert.Equal(3, index.Browse(new UixHandbookQuery(), max: 3).Hits.Count);
        Assert.Equal(5, index.Browse(new UixHandbookQuery(), max: 3).TotalHits);
    }

    [Fact]
    public void SuggestFindsATitleDespiteATypo()
    {
        using var index = new UixHandbookIndex();
        index.Upsert(new[]
        {
            Page("pick", "Iron pickaxe", order: 0), Page("anvil", "Bronze anvil", order: 1), Page("ingot", "Copper ingot", order: 2),
            Page("dup", "Iron pickaxe", order: 3, duplicate: true),
        });

        Assert.Empty(SearchKeys(index, "pickaxw"));
        Assert.Equal(new[] { "pick" }, Keys(index.Suggest(new UixHandbookQuery { Text = "pickaxw" })));
        Assert.Equal(new[] { "anvil" }, Keys(index.Suggest(new UixHandbookQuery { Text = "ANVLI" })));   // 5 chars, 1 edit: a transposition counts as one
        Assert.Equal(new[] { "ingot" }, Keys(index.Suggest(new UixHandbookQuery { Text = "ingit" })));
        Assert.Contains("dup", Keys(index.Suggest(new UixHandbookQuery { Text = "pickaxw", IncludeDuplicates = true })));
        Assert.All(index.Suggest(new UixHandbookQuery { Text = "pickaxw" }).Hits, h => Assert.Equal(default, h.Match));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ir")]
    [InlineData("pi ck")]
    [InlineData("(")]
    public void SuggestIsEmptyWithoutAWordOfThreeCharacters(string text)
    {
        using var index = new UixHandbookIndex();
        index.Upsert(new[] { Page("pick", "Iron pickaxe"), Page("ck", "ck") });
        UixHandbookResults result = index.Suggest(new UixHandbookQuery { Text = text });
        Assert.Empty(result.Hits);
        Assert.Equal(0, result.TotalHits);
    }

    [Fact]
    public void SuggestKeepsTheFirstCharacterFixed()
    {
        using var index = new UixHandbookIndex();
        index.Upsert(new[] { Page("anvil", "Anvil") });
        Assert.Empty(index.Suggest(new UixHandbookQuery { Text = "bnvil" }).Hits);
    }

    [Fact]
    public void SuggestRespectsTheFilters()
    {
        using var index = new UixHandbookIndex();
        index.Upsert(new[] { Page("a", "Pickaxe", category: "stack"), Page("b", "Pickaxe", category: "guide", order: 1) });
        Assert.Equal(new[] { "b" }, Keys(index.Suggest(new UixHandbookQuery { Text = "pickaxr", CategoryCode = "guide" })));
        Assert.Equal(new[] { "a", "b" }, Keys(index.Suggest(new UixHandbookQuery { Text = "pickaxr" })));
        Assert.Single(index.Suggest(new UixHandbookQuery { Text = "pickaxr" }, max: 1).Hits);
    }

    [Theory]
    [InlineData("(")]
    [InlineData("a(b")]
    [InlineData(" ")]
    [InlineData("")]
    [InlineData("iron (")]
    public void LuceneWordsIsNullForTextsLuceneCannotExpress(string text)
    {
        using var index = new UixHandbookIndex();
        Assert.Null(index.LuceneWords(text));
    }

    [Fact]
    public void LuceneWordsAreLowerCasedFoldedAndDistinct()
    {
        using var index = new UixHandbookIndex();
        Assert.Equal(new[] { "epee", "iron" }, index.LuceneWords("ÉPÉE epee Iron IRON"));
        Assert.Equal(new[] { "smorrebrod", "strasse", "aether" }, index.LuceneWords("smørrebrød Straße Æther"));
        Assert.Equal(new[] { "x*y", "\\", "-" }, index.LuceneWords("x*y \\ -"));
        Assert.NotNull(index.LuceneWords(string.Join(" ", Enumerable.Range(0, UixHandbookIndex.MaxLuceneWords).Select(i => "w" + i))));
        Assert.Null(index.LuceneWords(string.Join(" ", Enumerable.Range(0, UixHandbookIndex.MaxLuceneWords + 1).Select(i => "w" + i))));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("short", false)]
    [InlineData(200, false)]
    [InlineData(201, true)]
    [InlineData(-201, false)] // 100 + space + 101: no run above 200
    public void HasLongRunCountsWhitespaceFreeRuns(object? input, bool expected)
    {
        string? text = input switch
        {
            int n when n > 0 => new string('a', n),
            int n => new string('a', 100) + " " + new string('a', -n - 100),
            _ => (string?)input,
        };
        Assert.Equal(expected, UixHandbookIndex.HasLongRun(text));
    }

    [Fact]
    public void GetEntriesAndTryGetReturnTheStoredEntries()
    {
        using var index = new UixHandbookIndex();
        UixHandbookEntry a = Page("a", "Iron");
        index.Upsert(new[] { a });
        Assert.Same(a, index.GetEntries().Single());
        Assert.True(index.TryGet("a", out UixHandbookEntry? found));
        Assert.Same(a, found);
        Assert.False(index.TryGet("missing", out UixHandbookEntry? none));
        Assert.Null(none);
    }

    [Fact]
    public void AfterDisposeReadsAreEmptyAndWritesThrow()
    {
        var index = new UixHandbookIndex();
        index.Upsert(new[] { Page("a", "Iron ingot") });
        index.Dispose();
        index.Dispose(); // idempotent

        Assert.Equal(0, index.Count);
        Assert.False(index.TryGet("a", out _));
        Assert.Empty(index.GetEntries());
        Assert.Empty(index.Search(new UixHandbookQuery { Text = "iron" }).Hits);
        Assert.Empty(index.Search(new UixHandbookQuery { Text = "iron" }, forceLinear: true).Hits);
        Assert.Empty(index.Search(new UixHandbookQuery()).Hits);
        Assert.Empty(index.Browse(new UixHandbookQuery()).Hits);
        Assert.Empty(index.Suggest(new UixHandbookQuery { Text = "ingit" }).Hits);

        Assert.Throws<ObjectDisposedException>(() => index.Upsert(new[] { Page("b", "x") }));
        Assert.Throws<ObjectDisposedException>(() => index.DeleteStale(1));
        Assert.Throws<ObjectDisposedException>(() => index.Clear());
        Assert.Throws<ObjectDisposedException>(() => index.Refresh());
    }

    [Fact]
    public async Task DisposeWaitsForAWriteInProgressThenCloses()
    {
        // The indexer's background cleanup disposes the index while the worker may still be in a batch: Dispose waits (bounded by
        // DisposeTimeout) for it, the batch completes normally, and only then is the index closed.
        List<UixHandbookEntry> pages = HandbookCorpus.Generate(20_000, seed: 17);
        var index = new UixHandbookIndex();
        Task<int> write = Task.Run(() => index.Upsert(pages, generation: 1));
        Assert.True(HandbookCorpus.WaitUntil(() => index.Count > 0, TimeSpan.FromSeconds(30)), "the write never started");

        index.Dispose();

        // Had Dispose not waited, the write would have failed on the closed writer or kept adding entries after they were cleared.
        Assert.Equal(pages.Count, await write);
        Assert.Equal(0, index.Count);
        Assert.Empty(index.Search(new UixHandbookQuery { Text = "iron" }).Hits);
        Assert.Throws<ObjectDisposedException>(() => index.Upsert(new[] { Page("b", "x") }));
    }
}
