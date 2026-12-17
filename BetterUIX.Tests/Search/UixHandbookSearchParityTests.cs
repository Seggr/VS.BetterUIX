using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Search;
using Xunit;

namespace BetterUIX.Tests.Search;

/// <summary>The shared parity corpus: ~3000 generated pages, some re-upserted with new text, indexed once per test class.</summary>
public sealed class ParityCorpusFixture : IDisposable
{
    public ParityCorpusFixture()
    {
        List<UixHandbookEntry> generated = HandbookCorpus.Generate(3000);
        Index = HandbookCorpus.BuildIndex(generated);

        // Replace 150 pages (new title/body/filters): the index must search the replacement, never the first version.
        var rng = new Random(7);
        var replaced = new Dictionary<string, UixHandbookEntry>(StringComparer.Ordinal);
        foreach (UixHandbookEntry entry in generated.Where(e => !e.Key.StartsWith("special-", StringComparison.Ordinal)).OrderBy(_ => rng.Next()).Take(150))
        {
            replaced[entry.Key] = entry with
            {
                Title = "Replaced " + entry.Title.ToUpperInvariant(),
                Body = "rewritten body mentions core samples and saw-blade " + entry.Body,
                CategoryCode = entry.CategoryCode == "stack" ? "guide" : "stack",
                Kind = entry.CategoryCode == "stack" ? UixHandbookKind.Guide : UixHandbookKind.Stack,
                IsDuplicate = !entry.IsDuplicate,
                CreativeTabs = new[] { "tools", "tools" },
            };
        }
        Index.Upsert(replaced.Values, generation: 2);
        Entries = generated.Select(e => replaced.TryGetValue(e.Key, out UixHandbookEntry? r) ? r : e).ToList();
    }

    public UixHandbookIndex Index { get; }

    /// <summary>The final entries (the reference for the linear search).</summary>
    public List<UixHandbookEntry> Entries { get; }

    public void Dispose() => Index.Dispose();
}

/// <summary>
/// The core guarantee of the Lucene handbook search: <see cref="UixHandbookIndex.Search"/> (Lucene candidates + vanilla re-rank),
/// <c>Search(forceLinear: true)</c> and <see cref="UixHandbookLinearSearch.Search"/> return the same keys in the same order with
/// the same match counts, for awkward texts and every filter combination.
/// </summary>
public sealed class UixHandbookSearchParityTests : IClassFixture<ParityCorpusFixture>
{
    private readonly ParityCorpusFixture corpus;

    public UixHandbookSearchParityTests(ParityCorpusFixture corpus) => this.corpus = corpus;

    public static IEnumerable<object[]> Texts()
    {
        string[] texts =
        {
            "(", "a(b", " ", "\\", "*", "?", "x*y", "a?b", "épée", "EPEE", "epee", "naïve", "NAIVE", "saw-blade", "saw", "blade",
            "-", "--", "ore", "core", "Ore cOrE", "iron ingot", "IRON INGOT", "iron   ingot\tcopper\nplate", "copper (ingot)",
            "«quote»", "\"word\"", HandbookCorpus.LongRun, HandbookCorpus.LongRun.Substring(40, 260), new string('k', 230),
            "", "   ", "\t\n", "smørrebrød", "smorrebrod", "STRASSE", "Straße", "æther", "aether", "c:\\mods", "50%", "#tag",
            "x-ray", "half-timbered", "right-click", "e", "zzzznotfound", "iron iron iron", "pre-heat well-known co-op",
            "Replaced", "rewritten", ".", "[", "^", "$", "|", "+", "{", "a.b",
            string.Join(" ", Enumerable.Range(0, 300).Select(i => "w" + i)), // more than MaxLuceneWords: linear path
        };
        return texts.Select(t => new object[] { t });
    }

    public static IEnumerable<(string Name, UixHandbookQuery Query)> Filters(string text)
    {
        yield return ("default", new UixHandbookQuery { Text = text });
        yield return ("cat=stack", new UixHandbookQuery { Text = text, CategoryCode = "stack" });
        yield return ("cat=guide", new UixHandbookQuery { Text = text, CategoryCode = "guide" });
        yield return ("cat=empty", new UixHandbookQuery { Text = text, CategoryCode = "" });
        yield return ("cat=missing", new UixHandbookQuery { Text = text, CategoryCode = "nope" });
        yield return ("kinds=stack,guide", new UixHandbookQuery { Text = text, IncludeKinds = new HashSet<UixHandbookKind> { UixHandbookKind.Stack, UixHandbookKind.Guide } });
        yield return ("kinds=other", new UixHandbookQuery { Text = text, IncludeKinds = new HashSet<UixHandbookKind> { UixHandbookKind.Other } });
        yield return ("kinds=empty", new UixHandbookQuery { Text = text, IncludeKinds = new HashSet<UixHandbookKind>() });
        yield return ("tab=tools", new UixHandbookQuery { Text = text, CreativeTab = "tools" });
        yield return ("tab=empty", new UixHandbookQuery { Text = text, CreativeTab = "" });
        yield return ("dups", new UixHandbookQuery { Text = text, IncludeDuplicates = true });
        yield return ("combo", new UixHandbookQuery
        {
            Text = text,
            CategoryCode = "stack",
            IncludeKinds = new HashSet<UixHandbookKind> { UixHandbookKind.Stack },
            CreativeTab = "tools",
            IncludeDuplicates = true,
        });
    }

    [Theory]
    [MemberData(nameof(Texts))]
    public void LuceneForcedLinearAndLinearSearchAgree(string text)
    {
        foreach ((string name, UixHandbookQuery query) in Filters(text))
        {
            string context = $"text '{Describe(text)}' / {name}";
            UixHandbookResults reference = UixHandbookLinearSearch.Search(corpus.Entries, query);
            UixHandbookResults lucene = corpus.Index.Search(query);
            UixHandbookResults forced = corpus.Index.Search(query, forceLinear: true);

            HandbookCorpus.AssertSameResults(reference, lucene, context + " (Search)");
            HandbookCorpus.AssertSameResults(reference, forced, context + " (forceLinear)");

            UixHandbookSearchPath expectedPath = text.Length == 0
                ? UixHandbookSearchPath.Browse
                : corpus.Index.LuceneWords(text) is null ? UixHandbookSearchPath.Linear : UixHandbookSearchPath.Lucene;
            Assert.Equal(expectedPath, lucene.Path);
            Assert.Equal(text.Length == 0 ? UixHandbookSearchPath.Browse : UixHandbookSearchPath.Linear, forced.Path);
        }
    }

    [Theory]
    [InlineData("iron", 10)]
    [InlineData("ore", 1)]
    [InlineData("(", 25)]
    [InlineData("", 7)]
    [InlineData("saw-blade", 0)]
    public void MaxTruncatesTheSameOrderAndKeepsTheTotal(string text, int max)
    {
        var query = new UixHandbookQuery { Text = text };
        UixHandbookResults full = UixHandbookLinearSearch.Search(corpus.Entries, query);
        UixHandbookResults lucene = corpus.Index.Search(query, max);
        Assert.Equal(full.TotalHits, lucene.TotalHits);
        Assert.Equal(full.Hits.Take(max).Select(h => h.Key), lucene.Hits.Select(h => h.Key));
    }

    [Fact]
    public void NegativeMaxReturnsNoHitsButTheTotal()
    {
        UixHandbookResults result = corpus.Index.Search(new UixHandbookQuery { Text = "iron" }, max: -5);
        Assert.Empty(result.Hits);
        Assert.True(result.TotalHits > 0);
    }

    [Fact]
    public void ExpectedPathsForAwkwardTexts()
    {
        Assert.Equal(UixHandbookSearchPath.Linear, corpus.Index.Search(new UixHandbookQuery { Text = "(" }).Path);
        Assert.Equal(UixHandbookSearchPath.Linear, corpus.Index.Search(new UixHandbookQuery { Text = "a(b" }).Path);
        Assert.Equal(UixHandbookSearchPath.Linear, corpus.Index.Search(new UixHandbookQuery { Text = " " }).Path);
        Assert.Equal(UixHandbookSearchPath.Browse, corpus.Index.Search(new UixHandbookQuery { Text = "" }).Path);
        Assert.Equal(UixHandbookSearchPath.Lucene, corpus.Index.Search(new UixHandbookQuery { Text = "\\" }).Path);
        Assert.Equal(UixHandbookSearchPath.Lucene, corpus.Index.Search(new UixHandbookQuery { Text = "x*y" }).Path);
        Assert.Equal(UixHandbookSearchPath.Lucene, corpus.Index.Search(new UixHandbookQuery { Text = HandbookCorpus.LongRun }).Path);
    }

    [Fact]
    public void SubstringQueryFindsWordInsideAnotherWord()
    {
        // "ore" is a substring of "core", "explore", "boreal": vanilla's regex finds those, so must the Lucene path.
        UixHandbookResults result = corpus.Index.Search(new UixHandbookQuery { Text = "ore" });
        Assert.Equal(UixHandbookSearchPath.Lucene, result.Path);
        Assert.Contains(result.Hits, h => h.Entry.Title.Contains("core", StringComparison.OrdinalIgnoreCase)
            && !h.Entry.Title.Replace("core", "", StringComparison.OrdinalIgnoreCase).Contains("ore", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void LongRunQueriesFindTheLongRunPages()
    {
        // The 300-char run exceeds Lucene's 255-char token limit; such pages are always candidates.
        string[] keys = corpus.Index.Search(new UixHandbookQuery { Text = HandbookCorpus.LongRun }).Hits.Select(h => h.Key).ToArray();
        Assert.Contains("special-longrun-alone", keys);
        Assert.Contains("special-longrun-inside", keys);

        string[] straddling = corpus.Index.Search(new UixHandbookQuery { Text = HandbookCorpus.LongRun.Substring(40, 260) })
            .Hits.Select(h => h.Key).ToArray();
        Assert.Contains("special-longrun-inside", straddling);

        string[] title = corpus.Index.Search(new UixHandbookQuery { Text = new string('k', 230) + "ore" }).Hits.Select(h => h.Key).ToArray();
        Assert.Contains("special-longrun-title", title);
    }

    [Fact]
    public void ReplacedPagesAreSearchedInTheirNewVersionOnly()
    {
        UixHandbookResults result = corpus.Index.Search(new UixHandbookQuery { Text = "Replaced", IncludeDuplicates = true });
        Assert.Equal(150, result.TotalHits);
        Assert.Equal(corpus.Entries.Count, corpus.Index.Count);
    }

    [Fact]
    public void DiacriticsInTheQueryAreFoldedLikeVanilla()
    {
        // "épée" → "epee" (vanilla's ToSearchFriendly); the body "épée" itself is NOT friendly text, so vanilla does not match it.
        string[] accented = corpus.Index.Search(new UixHandbookQuery { Text = "épée" }).Hits.Select(h => h.Key).ToArray();
        string[] upper = corpus.Index.Search(new UixHandbookQuery { Text = "EPEE" }).Hits.Select(h => h.Key).ToArray();
        Assert.NotEmpty(accented);
        Assert.Equal(upper, accented);
        Assert.DoesNotContain("special-body-only", accented);
    }

    private static string Describe(string text) => text.Length > 40 ? text.Substring(0, 37) + "...(" + text.Length + ")" : text.Replace("\n", "\\n").Replace("\t", "\\t");
}

/// <summary>
/// Parity on tiny corpora for characters whose case-insensitive regex equivalence may differ from Lucene's LowerCase + ASCIIFolding
/// (Greek sigma forms, micro sign, Kelvin / Angstrom signs, long s, Turkish i, sharp s). The Lucene path must never miss a page
/// vanilla's regex matches.
/// </summary>
public sealed class UixHandbookUnicodeCaseParityTests
{
    public static IEnumerable<object[]> Cases() => new[]
    {
        new object[] { "ΟΔΟΣ", "οδος" },
        new object[] { "οδος", "ΟΔΟΣ" },
        new object[] { "οδοσ", "οδος" },
        new object[] { "οδος", "οδοσ" },
        new object[] { "\u00B5m", "\u03BCm" },     // micro sign vs Greek mu
        new object[] { "\u03BCm", "\u00B5m" },
        new object[] { "\u039Cm", "\u00B5m" },
        new object[] { "\u212Aelvin", "kelvin" },  // Kelvin sign
        new object[] { "kelvin", "\u212Aelvin" },
        new object[] { "\u212Bngstrom", "\u00E5ngstrom" }, // Angstrom sign
        new object[] { "\u00C5ngstrom", "\u212Bngstrom" },
        new object[] { "\u017Fword", "sword" },     // long s
        new object[] { "sword", "\u017Fword" },
        new object[] { "\u0130stanbul", "istanbul" },
        new object[] { "istanbul", "\u0130STANBUL" },
        new object[] { "\u0131", "I" },
        new object[] { "STRA\u1E9EE", "stra\u00DFe" },  // capital sharp s
        new object[] { "\u0434\u043E\u043C", "\u0414\u041E\u041C" },
        new object[] { "\u01C5", "\u01C6" },       // titlecase digraph Dž vs dž
        new object[] { "\u01C4", "\u01C5" },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void LuceneCandidatesNeverMissARegexMatch(string pageWord, string queryWord)
    {
        var entries = new List<UixHandbookEntry>
        {
            new() { Key = "title", Title = "The " + pageWord + " page", Order = 0 },
            new() { Key = "body", Title = "Body page", Body = "mentions " + pageWord + " here", Order = 1 },
            new() { Key = "none", Title = "Nothing", Body = "unrelated", Order = 2 },
        };
        using UixHandbookIndex index = HandbookCorpus.BuildIndex(entries);
        var query = new UixHandbookQuery { Text = queryWord };
        HandbookCorpus.AssertSameResults(UixHandbookLinearSearch.Search(entries, query), index.Search(query),
            $"page word '{pageWord}' (U+{(int)pageWord[0]:X4}) / query '{queryWord}' (U+{(int)queryWord[0]:X4})");
    }
}
