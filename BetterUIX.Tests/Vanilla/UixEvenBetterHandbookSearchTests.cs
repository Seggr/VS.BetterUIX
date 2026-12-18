using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The EvenBetterHandbook API v2 search rules of <see cref="UixEvenBetterHandbook"/>: contract version gates
/// (<see cref="UixEvenBetterHandbook.IsSupportedVersion"/>, <see cref="UixEvenBetterHandbook.OffersSearchGroups"/>), the search scope
/// choice (<see cref="UixEvenBetterHandbook.ResolveScope"/>), the tabs the item category filter applies to
/// (<see cref="UixEvenBetterHandbook.ItemCategoryAppliesTo"/>) and the category passed to <c>SearchGroups</c>
/// (<see cref="UixEvenBetterHandbook.ItemCategoryFor"/>), the (code, label) list comparison (<see cref="UixEvenBetterHandbook.SameEntries"/>),
/// the group header rule (<see cref="UixEvenBetterHandbook.ShowHeaders"/>), the grouped rows (<see cref="UixEvenBetterHandbook.ListRows"/>), the re-filter scroll anchor (<see cref="UixEvenBetterHandbook.AnchorScroll"/>)
/// and the result count text (<see cref="UixEvenBetterHandbook.CountText"/>).
/// </summary>
public class UixEvenBetterHandbookSearchTests
{
    private const float Step = 45f;
    private const string Loading = "Loading...";

    // ---------- Constants ----------

    [Fact]
    public void Constants_V2Contract()
    {
        Assert.Equal(1, UixEvenBetterHandbook.ApiVersion);
        Assert.Equal(2, UixEvenBetterHandbook.MaxApiVersion);
        Assert.Equal(2, UixEvenBetterHandbook.SearchGroupsApiVersion);
        Assert.Equal("all", UixEvenBetterHandbook.ScopeAll);
        Assert.Equal("title", UixEvenBetterHandbook.ScopeTitle);
        Assert.Equal("components", UixEvenBetterHandbook.ScopeComponents);
        Assert.Equal("body", UixEvenBetterHandbook.ScopeBody);
        Assert.Equal("ebh-scope", UixEvenBetterHandbook.ScopeMenuGroup);
        Assert.Equal("pages", UixEvenBetterHandbook.PagesGroupCode);
    }

    // ---------- IsSupportedVersion / OffersSearchGroups ----------

    [Theory]
    [InlineData(int.MinValue, false)]
    [InlineData(-1, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(int.MaxValue, false)]
    public void IsSupportedVersion_OneAndTwoBind(int version, bool expected)
        => Assert.Equal(expected, UixEvenBetterHandbook.IsSupportedVersion(version));

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    public void OffersSearchGroups_FromVersionTwo(int version, bool expected)
        => Assert.Equal(expected, UixEvenBetterHandbook.OffersSearchGroups(version));

    [Fact]
    public void OffersSearchGroups_EverySupportedVersionAtOrAboveTwo()
    {
        for (int v = UixEvenBetterHandbook.ApiVersion; v <= UixEvenBetterHandbook.MaxApiVersion; v++)
        {
            Assert.True(UixEvenBetterHandbook.IsSupportedVersion(v));
            Assert.Equal(v >= 2, UixEvenBetterHandbook.OffersSearchGroups(v));
        }
    }

    // ---------- ResolveScope ----------

    private static readonly string?[] AllScopes = { "all", "title", "components", "body" };

    [Theory]
    [InlineData("all")]
    [InlineData("title")]
    [InlineData("components")]
    [InlineData("body")]
    public void ResolveScope_SavedOffered_Saved(string saved)
        => Assert.Equal(saved, UixEvenBetterHandbook.ResolveScope(AllScopes, saved));

    [Theory]
    [InlineData("xyz")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Title")] // ordinal
    [InlineData(" title")]
    public void ResolveScope_SavedAbsent_All(string? saved)
        => Assert.Equal("all", UixEvenBetterHandbook.ResolveScope(AllScopes, saved));

    [Fact]
    public void ResolveScope_SavedAbsent_AllOfferedLater_StillAll()
        => Assert.Equal("all", UixEvenBetterHandbook.ResolveScope(new string?[] { "title", "body", "all" }, "gone"));

    [Theory]
    [InlineData("gone")]
    [InlineData(null)]
    public void ResolveScope_AllAbsent_FirstCode(string? saved)
        => Assert.Equal("title", UixEvenBetterHandbook.ResolveScope(new string?[] { "title", "body" }, saved));

    [Fact]
    public void ResolveScope_AllAbsent_SavedOffered_Saved()
        => Assert.Equal("body", UixEvenBetterHandbook.ResolveScope(new string?[] { "title", "body" }, "body"));

    [Fact]
    public void ResolveScope_NullsAndEmptiesIgnored_FirstRealCode()
        => Assert.Equal("body", UixEvenBetterHandbook.ResolveScope(new string?[] { null, "", "body", "title" }, "gone"));

    [Fact]
    public void ResolveScope_NullsAndEmptiesIgnored_AllStillFound()
        => Assert.Equal("all", UixEvenBetterHandbook.ResolveScope(new string?[] { null, "", "title", null, "all" }, "gone"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ResolveScope_NullOrEmptySaved_NeverMatchesANullOrEmptyCode(string? saved)
    {
        Assert.Equal("all", UixEvenBetterHandbook.ResolveScope(new string?[] { null, "" }, saved));
        Assert.Equal("title", UixEvenBetterHandbook.ResolveScope(new string?[] { null, "", "title" }, saved));
    }

    [Fact]
    public void ResolveScope_EmptyList_All()
    {
        Assert.Equal("all", UixEvenBetterHandbook.ResolveScope(Array.Empty<string?>(), null));
        Assert.Equal("all", UixEvenBetterHandbook.ResolveScope(Array.Empty<string?>(), "title"));
    }

    [Fact]
    public void ResolveScope_OnlyNullsAndEmpties_All()
        => Assert.Equal("all", UixEvenBetterHandbook.ResolveScope(new string?[] { null, "", null }, "title"));

    [Fact]
    public void ResolveScope_NullCodes_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixEvenBetterHandbook.ResolveScope(null!, "all"));

    // ---------- ItemCategoryAppliesTo ----------

    [Theory]
    [InlineData(null)] // Everything
    [InlineData("stack")] // Blocks and Items
    [InlineData("bookmarks")]
    public void ItemCategoryAppliesTo_ItemPageTabs_True(string? tab)
        => Assert.True(UixEvenBetterHandbook.ItemCategoryAppliesTo(tab));

    [Theory]
    [InlineData("Bookmarks")] // ordinal
    [InlineData("STACK")]
    [InlineData("")] // empty is not Everything (null)
    [InlineData("tutorial")]
    [InlineData("guide")]
    public void ItemCategoryAppliesTo_OtherTabs_False(string tab)
        => Assert.False(UixEvenBetterHandbook.ItemCategoryAppliesTo(tab));

    [Fact]
    public void ItemCategoryAppliesTo_UsesTheBookmarksTabCode()
        => Assert.True(UixEvenBetterHandbook.ItemCategoryAppliesTo(UixEvenBetterHandbook.BookmarksTabCode));

    // ---------- ItemCategoryFor ----------

    [Theory]
    [InlineData(null)]
    [InlineData("stack")]
    [InlineData("bookmarks")]
    public void ItemCategoryFor_FilterTabs_TheCategory(string? tab)
        => Assert.Equal("ore", UixEvenBetterHandbook.ItemCategoryFor(tab, "ore"));

    [Theory]
    [InlineData("tutorial")]
    [InlineData("guide")]
    [InlineData("blocks")]
    [InlineData("Stack")] // ordinal
    [InlineData("")]
    public void ItemCategoryFor_OtherTabs_Null(string tab)
        => Assert.Null(UixEvenBetterHandbook.ItemCategoryFor(tab, "ore"));

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "")]
    [InlineData("stack", null)]
    [InlineData("stack", "")]
    [InlineData("guide", "")]
    public void ItemCategoryFor_EmptyCategory_Null(string? tab, string? category)
        => Assert.Null(UixEvenBetterHandbook.ItemCategoryFor(tab, category));

    // ---------- SameEntries ----------

    private static List<(string Code, string Label)> Entries(params (string, string)[] e) => e.ToList();

    [Fact]
    public void SameEntries_SameReference_True()
    {
        var a = Entries(("all", "Everything"), ("title", "Title"));
        Assert.True(UixEvenBetterHandbook.SameEntries(a, a));
    }

    [Fact]
    public void SameEntries_EqualContent_True()
        => Assert.True(UixEvenBetterHandbook.SameEntries(Entries(("all", "Everything"), ("title", "Title")),
            Entries(("all", "Everything"), ("title", "Title"))));

    [Fact]
    public void SameEntries_BothNull_True() => Assert.True(UixEvenBetterHandbook.SameEntries(null, null));

    [Fact]
    public void SameEntries_BothEmpty_True() => Assert.True(UixEvenBetterHandbook.SameEntries(Entries(), Entries()));

    [Fact]
    public void SameEntries_OneNull_False()
    {
        var a = Entries(("all", "Everything"));
        Assert.False(UixEvenBetterHandbook.SameEntries(a, null));
        Assert.False(UixEvenBetterHandbook.SameEntries(null, a));
        Assert.False(UixEvenBetterHandbook.SameEntries(Entries(), null));
    }

    [Fact]
    public void SameEntries_CountDiffers_False()
        => Assert.False(UixEvenBetterHandbook.SameEntries(Entries(("all", "Everything")), Entries(("all", "Everything"), ("title", "Title"))));

    [Theory]
    [InlineData("Titles")]
    [InlineData("title")] // ordinal
    [InlineData("")]
    public void SameEntries_LabelChange_False(string label)
        => Assert.False(UixEvenBetterHandbook.SameEntries(Entries(("all", "Everything"), ("title", "Title")),
            Entries(("all", "Everything"), ("title", label))));

    [Fact]
    public void SameEntries_CodeChange_False()
        => Assert.False(UixEvenBetterHandbook.SameEntries(Entries(("all", "Everything")), Entries(("All", "Everything"))));

    [Fact]
    public void SameEntries_OrderDiffers_False()
        => Assert.False(UixEvenBetterHandbook.SameEntries(Entries(("a", "A"), ("b", "B")), Entries(("b", "B"), ("a", "A"))));

    // ---------- ShowHeaders ----------

    private static bool Headers(string?[] codes, params int[] sizes) => UixEvenBetterHandbook.ShowHeaders(codes, sizes);

    [Fact]
    public void ShowHeaders_NoGroups_False() => Assert.False(Headers(Array.Empty<string?>()));

    [Fact]
    public void ShowHeaders_AllEmpty_False()
        => Assert.False(Headers(new string?[] { "title", "body", "components" }, 0, -2, 0));

    [Fact]
    public void ShowHeaders_OnlyPages_False() => Assert.False(Headers(new string?[] { "pages" }, 4));

    [Fact]
    public void ShowHeaders_OnlyPagesNonEmptyAmongEmptyGroups_False()
        => Assert.False(Headers(new string?[] { "title", "pages", "body" }, 0, 3, -1));

    [Fact]
    public void ShowHeaders_EmptyGroupsWithOtherCodesIgnored_OnlyPagesNonEmpty_False()
        => Assert.False(Headers(new string?[] { "title", "components", "body", "tutorials", "pages" }, 0, 0, -5, 0, 1));

    [Theory]
    [InlineData("body")]
    [InlineData("title")]
    [InlineData("components")]
    [InlineData("tutorials")]
    public void ShowHeaders_OnlyOneSearchGroupNonEmpty_True(string code)
    {
        Assert.True(Headers(new string?[] { code }, 2));
        Assert.True(Headers(new string?[] { "pages", code, "title" }, 0, 2, 0));
    }

    [Theory]
    [InlineData("Pages")] // ordinal: not the plain-browse code
    [InlineData("PAGES")]
    [InlineData(" pages")]
    public void ShowHeaders_PagesCodeIsOrdinal_True(string code)
        => Assert.True(Headers(new string?[] { code }, 1));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ShowHeaders_OneNonEmptyGroupWithNullOrEmptyCode_True(string? code)
        => Assert.True(Headers(new string?[] { code }, 3));

    [Fact]
    public void ShowHeaders_TwoNonEmptyGroups_True()
        => Assert.True(Headers(new string?[] { "title", "body" }, 1, 1));

    [Fact]
    public void ShowHeaders_TwoNonEmptyPagesGroups_True()
        => Assert.True(Headers(new string?[] { "pages", "pages" }, 1, 2));

    [Fact]
    public void ShowHeaders_LengthMismatch_Throws()
    {
        Assert.Throws<ArgumentException>(() => UixEvenBetterHandbook.ShowHeaders(new string?[] { "pages" }, new[] { 1, 2 }));
        Assert.Throws<ArgumentException>(() => UixEvenBetterHandbook.ShowHeaders(new string?[] { "pages", "body" }, new[] { 1 }));
        Assert.Throws<ArgumentException>(() => UixEvenBetterHandbook.ShowHeaders(new string?[] { "pages" }, Array.Empty<int>()));
    }

    [Fact]
    public void ShowHeaders_Nulls_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixEvenBetterHandbook.ShowHeaders(null!, new[] { 1 }));
        Assert.Throws<ArgumentNullException>(() => UixEvenBetterHandbook.ShowHeaders(new string?[] { "pages" }, null!));
    }

    // ---------- ListRows ----------

    private static UixEbhListRow H(int g) => new(g, -1);

    private static UixEbhListRow R(int g, int p) => new(g, p);

    /// <summary>One plain-browse group code (<c>pages</c>) per group size: headers then depend on the number of non-empty groups only.</summary>
    private static IReadOnlyList<UixEbhListRow> Rows(params int[] sizes)
        => UixEvenBetterHandbook.ListRows(Enumerable.Repeat<string?>(UixEvenBetterHandbook.PagesGroupCode, sizes.Length).ToArray(), sizes);

    [Fact]
    public void ListRows_NoGroups_Empty() => Assert.Empty(Rows());

    [Fact]
    public void ListRows_AllEmpty_Empty() => Assert.Empty(Rows(0, -3, 0));

    [Fact]
    public void ListRows_OneGroup_NoHeaders()
        => Assert.Equal(new[] { R(0, 0), R(0, 1), R(0, 2) }, Rows(3));

    [Fact]
    public void ListRows_OneNonEmptyGroupAmongEmpties_NoHeaders_KeepsGroupIndex()
        => Assert.Equal(new[] { R(2, 0), R(2, 1) }, Rows(0, -1, 2, 0));

    [Fact]
    public void ListRows_TwoGroups_HeaderBeforeEach()
        => Assert.Equal(new[] { H(0), R(0, 0), R(0, 1), H(1), R(1, 0), R(1, 1), R(1, 2) }, Rows(2, 3));

    [Fact]
    public void ListRows_EmptyAndNegativeGroupsSkipped_NoHeaderForThem()
        => Assert.Equal(new[] { H(0), R(0, 0), R(0, 1), H(3), R(3, 0) }, Rows(2, 0, -4, 1));

    [Fact]
    public void ListRows_FourTiers_CountsAndHeaders()
    {
        IReadOnlyList<UixEbhListRow> rows = Rows(1, 5, 0, 7);
        Assert.Equal(1 + 5 + 7 + 3, rows.Count);
        Assert.Equal(3, rows.Count(r => r.IsHeader));
        Assert.Equal(new[] { 0, 1, 3 }, rows.Where(r => r.IsHeader).Select(r => r.Group));
        Assert.True(rows[0].IsHeader);
        Assert.Equal(13, rows.Count(r => !r.IsHeader));
    }

    [Fact]
    public void ListRows_SingleBodyGroup_HeaderThenItsPages()
        => Assert.Equal(new[] { H(0), R(0, 0), R(0, 1) }, UixEvenBetterHandbook.ListRows(new string?[] { "body" }, new[] { 2 }));

    [Fact]
    public void ListRows_SingleBodyGroupAmongEmpties_HeaderThenItsPages()
        => Assert.Equal(new[] { H(1), R(1, 0) },
            UixEvenBetterHandbook.ListRows(new string?[] { "title", "body", "components" }, new[] { 0, 1, 0 }));

    [Fact]
    public void ListRows_SinglePagesGroupAmongEmptySearchGroups_NoHeader()
        => Assert.Equal(new[] { R(3, 0), R(3, 1), R(3, 2) },
            UixEvenBetterHandbook.ListRows(new string?[] { "title", "components", "body", "pages" }, new[] { 0, 0, -1, 3 }));

    [Fact]
    public void ListRows_LengthMismatch_Throws()
    {
        Assert.Throws<ArgumentException>(() => UixEvenBetterHandbook.ListRows(new string?[] { "pages" }, new[] { 1, 2 }));
        Assert.Throws<ArgumentException>(() => UixEvenBetterHandbook.ListRows(new string?[] { "pages", "body" }, new[] { 1 }));
    }

    [Fact]
    public void ListRows_NullSizes_Throws() =>Assert.Throws<ArgumentNullException>(() => UixEvenBetterHandbook.ListRows(new string?[] { "pages" }, null!));

    [Theory]
    [InlineData(-1, true)]
    [InlineData(-5, true)]
    [InlineData(int.MinValue, true)]
    [InlineData(0, false)]
    [InlineData(3, false)]
    public void ListRow_IsHeader_NegativePage(int page, bool expected) => Assert.Equal(expected, new UixEbhListRow(1, page).IsHeader);

    // ---------- AnchorScroll ----------

    private static string?[] K(params string?[] keys) => keys;

    [Theory]
    [InlineData(0f)]
    [InlineData(-10f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void AnchorScroll_AtTopOrNotFinite_StaysAtTop(float oldScroll)
        => Assert.Equal(0f, UixEvenBetterHandbook.AnchorScroll(K("a", "b", "c"), oldScroll, K(null, "a", null, "b", "c"), Step, 1000f));

    [Fact]
    public void AnchorScroll_HeadersInsertedAboveAnchor_FollowsThePage()
    {
        // old top 100 = row 2 ("c") + 10; "c" moves to row 4 -> 4 * 45 + 10.
        float s = UixEvenBetterHandbook.AnchorScroll(K("a", "b", "c", "d", "e"), 2 * Step + 10f, K(null, "a", "b", null, "c", "d", "e"), Step, 1000f);
        Assert.Equal(4 * Step + 10f, s, 4);
    }

    [Fact]
    public void AnchorScroll_HeadersRemovedAboveAnchor_FollowsThePage()
    {
        float s = UixEvenBetterHandbook.AnchorScroll(K(null, "a", "b", null, "c", "d"), 4 * Step + 5f, K("a", "b", "c", "d"), Step, 1000f);
        Assert.Equal(2 * Step + 5f, s, 4);
    }

    [Fact]
    public void AnchorScroll_SameRows_SamePosition()
    {
        string?[] keys = K(null, "a", "b", null, "c", "d");
        Assert.Equal(137f, UixEvenBetterHandbook.AnchorScroll(keys, 137f, keys, Step, 1000f), 4);
    }

    [Fact]
    public void AnchorScroll_AnchorGone_KeepsOldPosition()
        => Assert.Equal(100f, UixEvenBetterHandbook.AnchorScroll(K("a", "b", "c", "d"), 100f, K("a", "b", "x", "d"), Step, 1000f));

    [Fact]
    public void AnchorScroll_AnchorGone_KeptPositionClamped()
        => Assert.Equal(50f, UixEvenBetterHandbook.AnchorScroll(K("a", "b", "c", "d"), 100f, K("a"), Step, 50f));

    [Fact]
    public void AnchorScroll_ClampedToMax()
        => Assert.Equal(150f, UixEvenBetterHandbook.AnchorScroll(K("a", "b", "c", "d", "e"), 2 * Step + 10f, K(null, "a", "b", null, "c", "d", "e"),
            Step, 150f));

    [Fact]
    public void AnchorScroll_ClampedAtZero_WhenThePageMovesUpPastTheTop()
    {
        // old top 3 * 45 + 20 = 155 sits on a header; the next page "c" (row 4, 25 below the top) moves to row 0 -> -25 -> 0.
        Assert.Equal(0f, UixEvenBetterHandbook.AnchorScroll(K(null, "a", "b", null, "c"), 3 * Step + 20f, K("c", "a"), Step, 1000f));
    }

    [Theory]
    [InlineData(-5f)]
    [InlineData(0f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void AnchorScroll_MaxNegativeOrNotFinite_Zero(float max)
    {
        Assert.Equal(0f, UixEvenBetterHandbook.AnchorScroll(K("a", "b", "c"), 100f, K(null, "a", null, "b", null, "c"), Step, max));
        Assert.Equal(0f, UixEvenBetterHandbook.AnchorScroll(K("a", "b", "c"), 100f, K("x"), Step, max));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-45f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void AnchorScroll_RowStepNotPositive_KeepsOldPosition(float step)
        => Assert.Equal(100f, UixEvenBetterHandbook.AnchorScroll(K("a", "b", "c"), 100f, K(null, "a", null, "b", null, "c"), step, 1000f));

    [Fact]
    public void AnchorScroll_OldTopOnAHeader_AnchorsTheNextPage()
    {
        // old top 155 = row 3 (header) + 20; the next page "c" (row 4) sits 25 below the top. New: "c" at row 2 -> 90 - 25 = 65.
        float s = UixEvenBetterHandbook.AnchorScroll(K(null, "a", "b", null, "c", "d"), 3 * Step + 20f, K("a", "b", "c", "d"), Step, 1000f);
        Assert.Equal(65f, s, 4);
    }

    [Fact]
    public void AnchorScroll_EmptyKeyCountsAsAHeader()
    {
        float s = UixEvenBetterHandbook.AnchorScroll(K("a", "", "b"), Step + 20f, K("b"), Step, 1000f);
        Assert.Equal(0f, s); // anchor "b" (row 2, 25 below the top) -> row 0 -> -25 -> clamped 0
        Assert.Equal(Step - 25f, UixEvenBetterHandbook.AnchorScroll(K("a", "", "b"), Step + 20f, K("x", "b"), Step, 1000f), 4);
    }

    [Fact]
    public void AnchorScroll_NoPageAfterOldTop_KeepsOldPosition()
        => Assert.Equal(2 * Step + 3f, UixEvenBetterHandbook.AnchorScroll(K("a", "b", null), 2 * Step + 3f, K(null, "a", null, "b"), Step, 1000f));

    [Fact]
    public void AnchorScroll_OldTopBeyondTheList_AnchorsTheLastRow()
    {
        // row floor(1000 / 45) = 22 clamps to the last row "b" (row 1); its offset 1000 - 45 = 955 is kept: "b" at row 2 -> 90 + 955.
        Assert.Equal(1045f, UixEvenBetterHandbook.AnchorScroll(K("a", "b"), 1000f, K("x", "y", "b"), Step, 2000f), 4);
    }

    [Fact]
    public void AnchorScroll_EmptyOldKeys_KeepsOldPosition()
        => Assert.Equal(100f, UixEvenBetterHandbook.AnchorScroll(Array.Empty<string?>(), 100f, K("a"), Step, 1000f));

    [Fact]
    public void AnchorScroll_EmptyNewKeys_KeepsOldPosition()
        => Assert.Equal(100f, UixEvenBetterHandbook.AnchorScroll(K("a", "b", "c"), 100f, Array.Empty<string?>(), Step, 1000f));

    [Fact]
    public void AnchorScroll_DuplicateKeyInNewList_FirstWins()
        => Assert.Equal(Step + 10f, UixEvenBetterHandbook.AnchorScroll(K("a", "b"), Step + 10f, K("x", "b", "b"), Step, 1000f), 4);

    [Fact]
    public void AnchorScroll_KeysAreOrdinal()
        => Assert.Equal(100f, UixEvenBetterHandbook.AnchorScroll(K("a", "b", "c"), 100f, K(null, "C"), Step, 1000f));

    [Fact]
    public void AnchorScroll_NullLists_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixEvenBetterHandbook.AnchorScroll(null!, 10f, K("a"), Step, 100f));
        Assert.Throws<ArgumentNullException>(() => UixEvenBetterHandbook.AnchorScroll(K("a"), 10f, null!, Step, 100f));
    }

    // ---------- CountText ----------

    [Theory]
    [InlineData(UixEbhBuildState.Loading, 0)]
    [InlineData(UixEbhBuildState.Loading, 12)]
    [InlineData(UixEbhBuildState.Building, 0)]
    [InlineData(UixEbhBuildState.Building, 12)]
    public void CountText_StatusInCount_Running_StatusLineWhateverTheCount(UixEbhBuildState state, int count)
        => Assert.Equal("Building pages 3/9", UixEvenBetterHandbook.CountText(state, "Building pages 3/9", count, Loading, statusInCount: true));

    [Theory]
    [InlineData(UixEbhBuildState.Loading, null, 0)]
    [InlineData(UixEbhBuildState.Loading, "", 7)]
    [InlineData(UixEbhBuildState.Building, null, 7)]
    [InlineData(UixEbhBuildState.Building, "", 0)]
    public void CountText_StatusInCount_Running_EmptyStatusLine_LoadingText(UixEbhBuildState state, string? status, int count)
        => Assert.Equal(Loading, UixEvenBetterHandbook.CountText(state, status, count, Loading, statusInCount: true));

    [Theory]
    [InlineData(0, "status")]
    [InlineData(5, "status")]
    [InlineData(0, null)]
    [InlineData(5, "")]
    [InlineData(-1, "status")]
    public void CountText_StatusInCount_Settled_UsualCount(int count, string? status)
        => Assert.Null(UixEvenBetterHandbook.CountText(UixEbhBuildState.Settled, status, count, Loading, statusInCount: true));

    [Theory]
    [InlineData(UixEbhBuildState.Loading)]
    [InlineData(UixEbhBuildState.Building)]
    [InlineData(UixEbhBuildState.Settled)]
    public void CountText_NoStatusInCount_Rows_UsualCount(UixEbhBuildState state)
        => Assert.Null(UixEvenBetterHandbook.CountText(state, "status", 4, Loading, statusInCount: false));

    [Theory]
    [InlineData(UixEbhBuildState.Loading, 0)]
    [InlineData(UixEbhBuildState.Building, 0)]
    [InlineData(UixEbhBuildState.Building, -3)]
    public void CountText_NoStatusInCount_Running_Empty_StatusLine(UixEbhBuildState state, int count)
        => Assert.Equal("status", UixEvenBetterHandbook.CountText(state, "status", count, Loading, statusInCount: false));

    [Theory]
    [InlineData(UixEbhBuildState.Loading, null)]
    [InlineData(UixEbhBuildState.Building, "")]
    public void CountText_NoStatusInCount_Running_Empty_NoStatusLine_LoadingText(UixEbhBuildState state, string? status)
        => Assert.Equal(Loading, UixEvenBetterHandbook.CountText(state, status, 0, Loading, statusInCount: false));

    [Fact]
    public void CountText_NoStatusInCount_Settled_Empty_UsualCount()
        => Assert.Null(UixEvenBetterHandbook.CountText(UixEbhBuildState.Settled, "status", 0, Loading, statusInCount: false));

    [Theory]
    [InlineData(UixEbhBuildState.Loading, "status", 0)]
    [InlineData(UixEbhBuildState.Building, null, 0)]
    [InlineData(UixEbhBuildState.Settled, "status", 0)]
    [InlineData(UixEbhBuildState.Loading, "status", 3)]
    [InlineData(UixEbhBuildState.Settled, "status", 3)]
    public void CountText_NoStatusInCount_EqualsEmptyCountTextRule(UixEbhBuildState state, string? status, int count)
    {
        string? expected = count <= 0 ? UixEvenBetterHandbook.EmptyCountText(state, status, Loading) : null;
        Assert.Equal(expected, UixEvenBetterHandbook.CountText(state, status, count, Loading, statusInCount: false));
    }
}
