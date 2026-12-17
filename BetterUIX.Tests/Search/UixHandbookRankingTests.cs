using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Search;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Search;

/// <summary>
/// <see cref="UixHandbookRanking"/>: vanilla's comparator key by key (StrictTitleMatches desc, TitleMatches desc, SearchWeight
/// desc, title length asc, TextMatches desc), the Order / Key tie-breaks, <see cref="UixHandbookRanking.Sorts"/>, and the analytic
/// <c>Length + 1</c> count of the empty-alternation pattern.
/// </summary>
public sealed class UixHandbookRankingTests
{
    private static UixHandbookHit Hit(
        int strict = 0, int title = 0, int text = 0, float weight = 1f, string titleText = "abc", int order = 0, string key = "k") =>
        new(new UixHandbookEntry { Key = key, Title = titleText, SearchWeight = weight, Order = order }, new UixHandbookMatch(title, strict, text));

    private static void AssertFirst(UixHandbookHit better, UixHandbookHit worse)
    {
        Assert.True(UixHandbookRanking.Compare(better, worse) < 0, "expected the first hit to sort first");
        Assert.True(UixHandbookRanking.Compare(worse, better) > 0, "expected the comparison to be antisymmetric");
    }

    [Fact]
    public void StrictTitleMatchesDescendingComesFirst()
    {
        // Beats every later key.
        AssertFirst(Hit(strict: 2, title: 0, weight: 0.5f, titleText: "longer title", text: 0, order: 9, key: "z"),
            Hit(strict: 1, title: 9, weight: 3f, titleText: "a", text: 9, order: 0, key: "a"));
    }

    [Fact]
    public void TitleMatchesDescendingIsSecond()
    {
        AssertFirst(Hit(strict: 1, title: 3, weight: 0.5f, titleText: "longer title", text: 0, order: 9, key: "z"),
            Hit(strict: 1, title: 2, weight: 3f, titleText: "a", text: 9, order: 0, key: "a"));
    }

    [Fact]
    public void SearchWeightDescendingIsThird()
    {
        AssertFirst(Hit(strict: 1, title: 1, weight: 2f, titleText: "longer title", text: 0, order: 9, key: "z"),
            Hit(strict: 1, title: 1, weight: 1.5f, titleText: "a", text: 9, order: 0, key: "a"));
    }

    [Fact]
    public void TitleLengthAscendingIsFourth()
    {
        AssertFirst(Hit(weight: 1f, titleText: "ab", text: 0, order: 9, key: "z"),
            Hit(weight: 1f, titleText: "abc", text: 9, order: 0, key: "a"));
    }

    [Fact]
    public void TextMatchesDescendingIsFifth()
    {
        AssertFirst(Hit(titleText: "abc", text: 5, order: 9, key: "z"), Hit(titleText: "xyz", text: 4, order: 0, key: "a"));
    }

    [Fact]
    public void OrderAscendingBreaksTies()
    {
        AssertFirst(Hit(order: 1, key: "z"), Hit(order: 2, key: "a"));
        Assert.True(UixHandbookRanking.CompareByOrder(Hit(order: 1, key: "z"), Hit(order: 2, key: "a")) < 0);
    }

    [Fact]
    public void KeyOrdinalIsTheFinalTieBreak()
    {
        // Ordinal: 'B' (66) before 'a' (97), unlike a culture comparison.
        AssertFirst(Hit(key: "B"), Hit(key: "a"));
        Assert.True(UixHandbookRanking.CompareByOrder(Hit(key: "B"), Hit(key: "a")) < 0);
        Assert.Equal(0, UixHandbookRanking.Compare(Hit(key: "same"), Hit(key: "same")));
    }

    [Fact]
    public void NullTitleCountsAsZeroLength()
    {
        var nullTitle = new UixHandbookHit(new UixHandbookEntry { Key = "n", Title = null! }, default);
        AssertFirst(nullTitle, Hit(titleText: "a", key: "a"));
    }

    [Fact]
    public void SortsOnlyForNonEmptyTextIncludingWhitespace()
    {
        Assert.False(new UixHandbookRanking("").Sorts);
        Assert.True(new UixHandbookRanking(" ").Sorts);
        Assert.True(new UixHandbookRanking("\t").Sorts);
        Assert.True(new UixHandbookRanking("iron").Sorts);
        Assert.Equal(" ", new UixHandbookRanking(" ").Text);
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("")]
    public void EmptyAlternationCountsLengthPlusOneEverywhere(string text)
    {
        var entry = new UixHandbookEntry { Key = "k", Title = "abc", Body = "hello world" };
        UixHandbookMatch match = new UixHandbookRanking(text).Match(entry);
        Assert.Equal(new UixHandbookMatch(4, 4, 12), match);

        // Same as running vanilla's regex.
        Regex regex = GuiDialog.RegexFromSearchText(text);
        Assert.Equal(regex.Matches("abc").Count, match.TitleMatches);
        Assert.Equal(regex.Matches("hello world").Count, match.TextMatches);
    }

    [Fact]
    public void OpenBracketUsesRealCountsForTheStrictPattern()
    {
        // "(" gives "()" (Length + 1) but the strict "(\b\b)" counts word boundaries only.
        var entry = new UixHandbookEntry { Key = "k", Title = "iron ore", Body = "" };
        UixHandbookMatch match = new UixHandbookRanking("(").Match(entry);
        Assert.Equal(9, match.TitleMatches);
        Assert.Equal(GuiDialog.RegexFromSearchText("(", strict: true).Matches("iron ore").Count, match.StrictTitleMatches);
        Assert.Equal(4, match.StrictTitleMatches);
        Assert.Equal(1, match.TextMatches); // empty body: one empty match
        Assert.True(match.IsMatch);
    }

    [Theory]
    [InlineData("iron", "Iron ingot", "Smelt iron ore into IRON ingots")]
    [InlineData("ore", "Core sample", "ore ore core explore")]
    [InlineData("saw-blade saw", "Saw-blade", "a saw and a saw-blade")]
    [InlineData("épée", "Epee", "epee EPEE épée")]
    [InlineData("a(b", "a b", "a b a(b")]
    [InlineData("x*y \\", "x*y", "x*y \\ \\")]
    public void MatchCountsEqualVanillaRegexCounts(string text, string title, string body)
    {
        UixHandbookMatch match = new UixHandbookRanking(text).Match(new UixHandbookEntry { Key = "k", Title = title, Body = body });
        Assert.Equal(GuiDialog.RegexFromSearchText(text).Matches(title).Count, match.TitleMatches);
        Assert.Equal(GuiDialog.RegexFromSearchText(text, strict: true).Matches(title).Count, match.StrictTitleMatches);
        Assert.Equal(GuiDialog.RegexFromSearchText(text).Matches(body).Count, match.TextMatches);
    }

    [Fact]
    public void RankKeepsOnlyMatchesAndSortsWithCompare()
    {
        var entries = new[]
        {
            new UixHandbookEntry { Key = "body-only", Title = "Something", Body = "iron iron", Order = 0 },
            new UixHandbookEntry { Key = "none", Title = "Nothing", Body = "copper", Order = 1 },
            new UixHandbookEntry { Key = "strict", Title = "Iron", Order = 3 },
            new UixHandbookEntry { Key = "substring", Title = "Ironwood", Order = 2 },
            new UixHandbookEntry { Key = "weighted", Title = "Ironwood", SearchWeight = 2f, Order = 4 },
        };
        List<UixHandbookHit> hits = new UixHandbookRanking("iron").Rank(entries);
        Assert.Equal(new[] { "strict", "weighted", "substring", "body-only" }, hits.Select(h => h.Key));
    }

    [Fact]
    public void RankWithEmptyTextUsesBrowseOrder()
    {
        var entries = new[]
        {
            new UixHandbookEntry { Key = "b", Title = "zz", Order = 1 },
            new UixHandbookEntry { Key = "a", Title = "a much longer title", Order = 1 },
            new UixHandbookEntry { Key = "c", Title = "x", Order = 0 },
        };
        Assert.Equal(new[] { "c", "a", "b" }, new UixHandbookRanking("").Rank(entries).Select(h => h.Key));
        // Whitespace-only text sorts: every title matches Length + 1 times, so the longest title has the most title matches.
        Assert.Equal(new[] { "a", "b", "c" }, new UixHandbookRanking(" ").Rank(entries).Select(h => h.Key));
    }

    [Fact]
    public void MatchIsMatchNeedsTitleOrText()
    {
        Assert.False(new UixHandbookMatch(0, 5, 0).IsMatch);
        Assert.True(new UixHandbookMatch(1, 0, 0).IsMatch);
        Assert.True(new UixHandbookMatch(0, 0, 1).IsMatch);
    }

    [Fact]
    public void NullArgumentsThrow()
    {
        Assert.Throws<ArgumentNullException>(() => new UixHandbookRanking(null!));
        Assert.Throws<ArgumentNullException>(() => UixHandbookRanking.Compare(null!, Hit()));
        Assert.Throws<ArgumentNullException>(() => new UixHandbookRanking("x").Rank(null!));
    }
}
