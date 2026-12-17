using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Search;
using Xunit;

namespace BetterUIX.Tests.Search;

/// <summary>
/// <see cref="UixHandbookQuery.Matches"/> (category, kinds, creative tab, duplicates) and its agreement with the Lucene-side
/// filter the index applies to candidates: a text every page matches must return exactly the pages <c>Matches</c> accepts.
/// </summary>
public sealed class UixHandbookQueryTests
{
    private static readonly UixHandbookEntry[] Entries = BuildEntries();

    private static UixHandbookEntry[] BuildEntries()
    {
        string?[] categories = { "stack", "guide", "tutorial", "mod-extra", "", null, "Stack" };
        string?[][] tabs =
        {
            Array.Empty<string?>(), new string?[] { "tools" }, new string?[] { "tools", "tools" }, new string?[] { "", "flora" },
            new string?[] { null, "decorative" }, new string?[] { "Tools" },
        };
        var list = new List<UixHandbookEntry>();
        int i = 0;
        foreach (string? category in categories)
        {
            foreach (string?[] tab in tabs)
            {
                foreach (bool duplicate in new[] { false, true })
                {
                    list.Add(new UixHandbookEntry
                    {
                        Key = "p" + i.ToString("D3"),
                        Title = "zq page " + i,
                        Body = "zq body",
                        CategoryCode = category,
                        Kind = UixHandbookKinds.FromCategoryCode(category),
                        CreativeTabs = tab!,
                        IsDuplicate = duplicate,
                        Order = i,
                    });
                    i++;
                }
            }
        }
        return list.ToArray();
    }

    public static IEnumerable<object[]> FilterNames() => Filters().Select(f => new object[] { f.Key });

    private static Dictionary<string, UixHandbookQuery> Filters() => new()
    {
        ["default"] = new UixHandbookQuery(),
        ["dups"] = new UixHandbookQuery { IncludeDuplicates = true },
        ["cat=stack"] = new UixHandbookQuery { CategoryCode = "stack" },
        ["cat=Stack"] = new UixHandbookQuery { CategoryCode = "Stack", IncludeDuplicates = true },
        ["cat=empty"] = new UixHandbookQuery { CategoryCode = "" },
        ["cat=missing"] = new UixHandbookQuery { CategoryCode = "nope" },
        ["kinds=null"] = new UixHandbookQuery { IncludeKinds = null },
        ["kinds=empty"] = new UixHandbookQuery { IncludeKinds = new HashSet<UixHandbookKind>() },
        ["kinds=other"] = new UixHandbookQuery { IncludeKinds = new HashSet<UixHandbookKind> { UixHandbookKind.Other } },
        ["kinds=tutorial,guide"] = new UixHandbookQuery { IncludeKinds = new HashSet<UixHandbookKind> { UixHandbookKind.Tutorial, UixHandbookKind.Guide } },
        ["kinds=all"] = new UixHandbookQuery { IncludeKinds = Enum.GetValues<UixHandbookKind>().ToHashSet() },
        ["tab=tools"] = new UixHandbookQuery { CreativeTab = "tools" },
        ["tab=Tools"] = new UixHandbookQuery { CreativeTab = "Tools" },
        ["tab=empty"] = new UixHandbookQuery { CreativeTab = "" },
        ["tab=decorative"] = new UixHandbookQuery { CreativeTab = "decorative", IncludeDuplicates = true },
        ["combo"] = new UixHandbookQuery
        {
            CategoryCode = "stack", IncludeKinds = new HashSet<UixHandbookKind> { UixHandbookKind.Stack }, CreativeTab = "tools", IncludeDuplicates = true,
        },
        ["contradiction"] = new UixHandbookQuery { CategoryCode = "stack", IncludeKinds = new HashSet<UixHandbookKind> { UixHandbookKind.Guide } },
    };

    [Theory]
    [MemberData(nameof(FilterNames))]
    public void LuceneFilteringAgreesWithMatches(string filterName)
    {
        UixHandbookQuery filter = Filters()[filterName];
        using UixHandbookIndex index = HandbookCorpus.BuildIndex(Entries, batchSize: 13);
        string[] expected = Entries.Where(filter.Matches).Select(e => e.Key).OrderBy(k => k, StringComparer.Ordinal).ToArray();

        UixHandbookResults lucene = index.Search(filter with { Text = "zq" });
        Assert.Equal(UixHandbookSearchPath.Lucene, lucene.Path);
        Assert.Equal(expected, lucene.Hits.Select(h => h.Key).OrderBy(k => k, StringComparer.Ordinal));

        UixHandbookResults browse = index.Browse(filter);
        Assert.Equal(expected, browse.Hits.Select(h => h.Key).OrderBy(k => k, StringComparer.Ordinal));
        HandbookCorpus.AssertSameResults(UixHandbookLinearSearch.Search(Entries, filter with { Text = "zq" }), lucene, filterName);
    }

    [Fact]
    public void DefaultQueryExcludesOnlyDuplicates()
    {
        var query = new UixHandbookQuery();
        Assert.True(query.Matches(new UixHandbookEntry { Key = "a", Title = "t" }));
        Assert.False(query.Matches(new UixHandbookEntry { Key = "a", Title = "t", IsDuplicate = true }));
        Assert.True(new UixHandbookQuery { IncludeDuplicates = true }.Matches(new UixHandbookEntry { Key = "a", Title = "t", IsDuplicate = true }));
        Assert.Equal("", query.Text);
    }

    [Fact]
    public void CategoryIsOrdinalAndCaseSensitive()
    {
        var query = new UixHandbookQuery { CategoryCode = "stack" };
        Assert.True(query.Matches(new UixHandbookEntry { Key = "a", Title = "t", CategoryCode = "stack" }));
        Assert.False(query.Matches(new UixHandbookEntry { Key = "a", Title = "t", CategoryCode = "Stack" }));
        Assert.False(query.Matches(new UixHandbookEntry { Key = "a", Title = "t", CategoryCode = null }));
        Assert.False(new UixHandbookQuery { CategoryCode = "" }.Matches(new UixHandbookEntry { Key = "a", Title = "t", CategoryCode = null }));
    }

    [Fact]
    public void EmptyKindSetMatchesNothingAndNullMatchesEverything()
    {
        var entry = new UixHandbookEntry { Key = "a", Title = "t", Kind = UixHandbookKind.Stack };
        Assert.False(new UixHandbookQuery { IncludeKinds = new HashSet<UixHandbookKind>() }.Matches(entry));
        Assert.True(new UixHandbookQuery { IncludeKinds = null }.Matches(entry));
        Assert.True(new UixHandbookQuery { IncludeKinds = new HashSet<UixHandbookKind> { UixHandbookKind.Stack } }.Matches(entry));
    }

    [Fact]
    public void CreativeTabMustBeListedOrdinal()
    {
        var entry = new UixHandbookEntry { Key = "a", Title = "t", CreativeTabs = new[] { "tools", "flora" } };
        Assert.True(new UixHandbookQuery { CreativeTab = "flora" }.Matches(entry));
        Assert.False(new UixHandbookQuery { CreativeTab = "Flora" }.Matches(entry));
        Assert.False(new UixHandbookQuery { CreativeTab = "" }.Matches(entry));
        Assert.False(new UixHandbookQuery { CreativeTab = "tools" }.Matches(new UixHandbookEntry { Key = "b", Title = "t" }));
    }

    [Fact]
    public void MatchesNullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => new UixHandbookQuery().Matches(null!));
    }

    [Theory]
    [InlineData("tutorial", UixHandbookKind.Tutorial)]
    [InlineData("guide", UixHandbookKind.Guide)]
    [InlineData("stack", UixHandbookKind.Stack)]
    [InlineData("Stack", UixHandbookKind.Other)]
    [InlineData("", UixHandbookKind.Other)]
    [InlineData(null, UixHandbookKind.Other)]
    [InlineData("mod-extra", UixHandbookKind.Other)]
    public void KindFromCategoryCodeIsOrdinal(string? code, UixHandbookKind expected)
    {
        Assert.Equal(expected, UixHandbookKinds.FromCategoryCode(code));
    }
}
