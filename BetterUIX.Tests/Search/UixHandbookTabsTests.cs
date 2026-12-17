using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Search;
using Xunit;

namespace BetterUIX.Tests.Search;

/// <summary>
/// <see cref="UixHandbookTabs"/> against vanilla VS 1.22.7: <c>GuiDialogHandbook.loadEntries</c> (custom page categories in a
/// HashSet, first-seen order, then <c>hashSet.Add("stack")</c>) and <c>GuiDialogSurvivalHandbook.genTabs</c> (Tutorials, Everything
/// with PaddingTop 20, <c>categoryCodes.Remove("tutorial")</c>, one tab per remaining code; current tab Tutorials for "tutorial",
/// else Everything unless a category tab matches).
/// </summary>
public sealed class UixHandbookTabsTests
{
    private static string?[] Codes(IReadOnlyList<UixHandbookTab> tabs) => tabs.Select(t => t.CategoryCode).ToArray();

    [Fact]
    public void Constants()
    {
        Assert.Equal("tutorial", UixHandbookTabs.Tutorial);
        Assert.Equal("stack", UixHandbookTabs.Stack);
        Assert.Equal(20f, UixHandbookTabs.EverythingGap);
    }

    [Fact]
    public void NoCustomPagesGivesTutorialsEverythingStack()
    {
        IReadOnlyList<UixHandbookTab> tabs = UixHandbookTabs.For(Array.Empty<string?>());
        Assert.Equal(
            new[]
            {
                new UixHandbookTab("tutorial", "handbook-category-tutorials"),
                new UixHandbookTab(null, "handbook-category-everything", 20f),
                new UixHandbookTab("stack", "handbook-category-stack"),
            },
            tabs);
    }

    [Fact]
    public void OnlyTheEverythingTabHasAGap()
    {
        IReadOnlyList<UixHandbookTab> tabs = UixHandbookTabs.For(new[] { "guide", "mod-extra" });
        Assert.Equal(new[] { 0f, 20f, 0f, 0f, 0f }, tabs.Select(t => t.GapBefore).ToArray());
    }

    [Fact]
    public void CustomCategoriesInFirstSeenOrderThenStackOnceLast()
    {
        IReadOnlyList<UixHandbookTab> tabs = UixHandbookTabs.For(new[] { "guide", "mod-extra", "guide", "alpha", "mod-extra" });
        Assert.Equal(new[] { "tutorial", null, "guide", "mod-extra", "alpha", "stack" }, Codes(tabs));
        Assert.Equal(
            new[]
            {
                "handbook-category-tutorials", "handbook-category-everything", "handbook-category-guide", "handbook-category-mod-extra",
                "handbook-category-alpha", "handbook-category-stack",
            },
            tabs.Select(t => t.LangKey).ToArray());
    }

    [Fact]
    public void NotSortedAlphabetically()
    {
        Assert.Equal(new[] { "tutorial", null, "zeta", "alpha", "stack" }, Codes(UixHandbookTabs.For(new[] { "zeta", "alpha" })));
    }

    [Fact]
    public void NullCodesAreSkipped()
    {
        Assert.Equal(new[] { "tutorial", null, "guide", "stack" }, Codes(UixHandbookTabs.For(new[] { null, "guide", null })));
        Assert.Single(UixHandbookTabs.For(new string?[] { null, null }), t => t.CategoryCode is null);
    }

    [Fact]
    public void TutorialIsRemovedFromTheTail()
    {
        IReadOnlyList<UixHandbookTab> tabs = UixHandbookTabs.For(new[] { "tutorial", "guide", "tutorial" });
        Assert.Equal(new[] { "tutorial", null, "guide", "stack" }, Codes(tabs));
        Assert.Single(tabs, t => t.CategoryCode == "tutorial");
        Assert.Equal("handbook-category-tutorials", tabs[0].LangKey); // never handbook-category-tutorial
    }

    [Fact]
    public void StackUsedByACustomPageAppearsOnceAtItsFirstSeenPlace()
    {
        // Vanilla's hashSet.Add("stack") is a no-op when a custom page already used it: the tab keeps its first-seen position.
        IReadOnlyList<UixHandbookTab> tabs = UixHandbookTabs.For(new[] { "guide", "stack", "mod-extra", "stack" });
        Assert.Equal(new[] { "tutorial", null, "guide", "stack", "mod-extra" }, Codes(tabs));
        Assert.Single(tabs, t => t.CategoryCode == "stack");
    }

    [Fact]
    public void CodesAreOrdinal()
    {
        Assert.Equal(new[] { "tutorial", null, "Guide", "guide", "Stack", "stack" },
            Codes(UixHandbookTabs.For(new[] { "Guide", "guide", "Stack" })));
    }

    [Fact]
    public void EnumeratesTheSourceOnce()
    {
        int pulls = 0;
        IEnumerable<string?> Source()
        {
            pulls++;
            yield return "guide";
        }
        UixHandbookTabs.For(Source());
        Assert.Equal(1, pulls);
    }

    [Fact]
    public void ForNullThrows() => Assert.Throws<ArgumentNullException>(() => UixHandbookTabs.For(null!));

    [Fact]
    public void IndexOfFindsTheTabWithThatCode()
    {
        IReadOnlyList<UixHandbookTab> tabs = UixHandbookTabs.For(new[] { "guide", "mod-extra" });
        Assert.Equal(0, UixHandbookTabs.IndexOf(tabs, "tutorial"));
        Assert.Equal(2, UixHandbookTabs.IndexOf(tabs, "guide"));
        Assert.Equal(3, UixHandbookTabs.IndexOf(tabs, "mod-extra"));
        Assert.Equal(4, UixHandbookTabs.IndexOf(tabs, "stack"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("unknown")]
    [InlineData("")]
    [InlineData("Guide")]
    [InlineData("tutorials")]
    public void IndexOfFallsBackToEverything(string? code)
    {
        IReadOnlyList<UixHandbookTab> tabs = UixHandbookTabs.For(new[] { "guide" });
        Assert.Equal(1, UixHandbookTabs.IndexOf(tabs, code));
        Assert.Null(tabs[1].CategoryCode);
    }

    [Fact]
    public void IndexOfOnAnEmptyOrSingleTabListIsZero()
    {
        Assert.Equal(0, UixHandbookTabs.IndexOf(Array.Empty<UixHandbookTab>(), null));
        Assert.Equal(0, UixHandbookTabs.IndexOf(Array.Empty<UixHandbookTab>(), "stack"));
        Assert.Equal(0, UixHandbookTabs.IndexOf(new[] { new UixHandbookTab("tutorial", "handbook-category-tutorials") }, "stack"));
    }

    [Fact]
    public void IndexOfNullListThrows() => Assert.Throws<ArgumentNullException>(() => UixHandbookTabs.IndexOf(null!, "stack"));
}
