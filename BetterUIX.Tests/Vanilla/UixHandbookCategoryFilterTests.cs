using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixHandbookCategoryFilterTests
{
    private static readonly Dictionary<string, string> Names = new()
    {
        ["general"] = "General",
        ["flora"] = "Flora",
        ["tools"] = "Tools",
        ["decorative"] = "decorative", // lower case: sorting ignores case
        ["items"] = "Items",
    };

    private static string? Localize(string code) => Names.TryGetValue(code, out string? name) ? name : null;

    private static IReadOnlyList<UixHandbookCategory> Sample()
        => UixHandbookCategoryFilter.Options(new[] { "tools", "flora", "general", "items", "decorative" }, Localize, comparer: StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Constants()
    {
        Assert.Equal("stack", UixHandbookCategoryFilter.StackCategoryCode);
        Assert.Equal("betteruixHandbookItemCategory", UixHandbookCategoryFilter.SettingKey);
    }

    [Theory]
    [InlineData(null, true)] // Everything
    [InlineData("stack", true)] // Blocks and Items
    [InlineData("tutorial", false)]
    [InlineData("guide", false)]
    [InlineData("Stack", false)] // ordinal
    [InlineData("", false)]
    public void AppliesTo(string? nav, bool expected) => Assert.Equal(expected, UixHandbookCategoryFilter.AppliesTo(nav));

    [Fact]
    public void Options_DistinctSortedByNameIgnoringCase()
    {
        IReadOnlyList<UixHandbookCategory> o = UixHandbookCategoryFilter.Options(
            new[] { "tools", "flora", "tools", null, "", "  ", "general", "items", "decorative", "flora" }, Localize,
            comparer: StringComparer.OrdinalIgnoreCase);
        Assert.Equal(new[] { "decorative", "flora", "general", "items", "tools" }, o.Select(c => c.Code));
        Assert.Equal(new[] { "decorative", "Flora", "General", "Items", "Tools" }, o.Select(c => c.Name));
    }

    [Fact]
    public void Options_MissingName_FallsBackToCode_AndTiesSortByCode()
    {
        IReadOnlyList<UixHandbookCategory> o = UixHandbookCategoryFilter.Options(new[] { "zeta", "alpha", "beta" },
            code => code == "beta" ? "" : code == "zeta" ? "Alpha" : null, comparer: StringComparer.OrdinalIgnoreCase);
        Assert.Equal(new[] { new UixHandbookCategory("alpha", "alpha"), new UixHandbookCategory("zeta", "Alpha"), new UixHandbookCategory("beta", "beta") }, o);
    }

    [Fact]
    public void Options_NullOrEmptyCodes_Empty()
    {
        Assert.Empty(UixHandbookCategoryFilter.Options(null, Localize));
        Assert.Empty(UixHandbookCategoryFilter.Options(Array.Empty<string>(), Localize));
    }

    [Fact]
    public void Options_KeepCode_AddedWhenAbsent_NotDuplicated()
    {
        IReadOnlyList<UixHandbookCategory> loading = UixHandbookCategoryFilter.Options(null, Localize, keepCode: "flora");
        Assert.Equal(new[] { new UixHandbookCategory("flora", "Flora") }, loading);
        IReadOnlyList<UixHandbookCategory> present = UixHandbookCategoryFilter.Options(new[] { "flora", "tools" }, Localize, keepCode: "flora",
            comparer: StringComparer.Ordinal);
        Assert.Equal(2, present.Count);
        Assert.Equal(2, UixHandbookCategoryFilter.Options(new[] { "flora", "tools" }, Localize, keepCode: "  ").Count);
    }

    [Fact]
    public void Options_NullLocalize_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixHandbookCategoryFilter.Options(new[] { "a" }, null!));

    [Fact]
    public void IndexOf_And_CodeAt_RoundTrip()
    {
        IReadOnlyList<UixHandbookCategory> o = Sample();
        Assert.Equal(0, UixHandbookCategoryFilter.IndexOf(o, null));
        Assert.Equal(0, UixHandbookCategoryFilter.IndexOf(o, ""));
        Assert.Equal(0, UixHandbookCategoryFilter.IndexOf(o, "unknown"));
        Assert.Equal(0, UixHandbookCategoryFilter.IndexOf(o, "Flora")); // ordinal
        for (int i = 0; i < o.Count; i++)
        {
            Assert.Equal(i + 1, UixHandbookCategoryFilter.IndexOf(o, o[i].Code));
            Assert.Equal(o[i].Code, UixHandbookCategoryFilter.CodeAt(o, i + 1));
        }
        Assert.Null(UixHandbookCategoryFilter.CodeAt(o, 0));
        Assert.Null(UixHandbookCategoryFilter.CodeAt(o, -1));
        Assert.Null(UixHandbookCategoryFilter.CodeAt(o, o.Count + 1));
        Assert.Throws<ArgumentNullException>(() => UixHandbookCategoryFilter.IndexOf(null!, "a"));
        Assert.Throws<ArgumentNullException>(() => UixHandbookCategoryFilter.CodeAt(null!, 1));
    }

    [Fact]
    public void Resolve_KeepsWhileLoading_DropsVanishedOnceLoaded()
    {
        IReadOnlyList<UixHandbookCategory> o = Sample();
        Assert.Equal("flora", UixHandbookCategoryFilter.Resolve(o, "flora", pagesLoaded: true));
        Assert.Null(UixHandbookCategoryFilter.Resolve(o, "removedmod", pagesLoaded: true));
        Assert.Equal("removedmod", UixHandbookCategoryFilter.Resolve(o, "removedmod", pagesLoaded: false));
        Assert.Null(UixHandbookCategoryFilter.Resolve(o, null, pagesLoaded: false));
        Assert.Null(UixHandbookCategoryFilter.Resolve(o, "", pagesLoaded: true));
        Assert.Throws<ArgumentNullException>(() => UixHandbookCategoryFilter.Resolve(null!, "a", true));
    }

    [Fact]
    public void InCategory()
    {
        Assert.True(UixHandbookCategoryFilter.InCategory(null, null));
        Assert.True(UixHandbookCategoryFilter.InCategory(new[] { "x" }, ""));
        Assert.False(UixHandbookCategoryFilter.InCategory(null, "flora"));
        Assert.False(UixHandbookCategoryFilter.InCategory(Array.Empty<string>(), "flora"));
        Assert.True(UixHandbookCategoryFilter.InCategory(new[] { "general", null, "flora" }, "flora"));
        Assert.False(UixHandbookCategoryFilter.InCategory(new[] { "Flora" }, "flora"));
    }

    [Theory]
    // No selection: every page vanilla shows stays.
    [InlineData(null, null, false, null, true)]
    [InlineData("stack", null, true, "tools", true)]
    // Category selected on Everything: item pages only when in it; pages the filter cannot classify (guides) always stay.
    [InlineData(null, "flora", true, "flora", true)]
    [InlineData(null, "flora", true, "tools", false)]
    [InlineData(null, "flora", false, "flora", true)]
    [InlineData(null, "flora", false, null, true)]
    [InlineData(null, "flora", true, null, false)]
    // Blocks and Items.
    [InlineData("stack", "tools", true, "tools", true)]
    [InlineData("stack", "tools", true, "flora", false)]
    [InlineData("stack", "tools", false, null, true)]
    // Other nav categories: the filter does not apply.
    [InlineData("tutorial", "flora", false, null, true)]
    [InlineData("guide", "flora", false, null, true)]
    public void Keeps(string? nav, string? code, bool isItemPage, string? pageTab, bool expected)
    {
        string?[]? tabs = pageTab is null ? null : new[] { "general", pageTab };
        Assert.Equal(expected, UixHandbookCategoryFilter.Keeps(nav, code, isItemPage, tabs));
    }

    [Fact]
    public void Keeps_NarrowsAList_InOrder()
    {
        var pages = new List<(string Name, bool Item, string[] Tabs)>
        {
            ("Flint", true, new[] { "general", "items" }),
            ("Guide: Smithing", false, Array.Empty<string>()),
            ("Rice seeds", true, new[] { "general", "flora" }),
            ("Hammer", true, new[] { "general", "tools" }),
            ("Tall grass", true, new[] { "flora" }),
        };
        string[] kept = pages.Where(p => UixHandbookCategoryFilter.Keeps(null, "flora", p.Item, p.Tabs)).Select(p => p.Name).ToArray();
        // The guide's tabs are unknown: it stays (hiding it made guides vanish from Everything).
        Assert.Equal(new[] { "Guide: Smithing", "Rice seeds", "Tall grass" }, kept);
        Assert.Equal(pages.Count, pages.Count(p => UixHandbookCategoryFilter.Keeps("tutorial", "flora", p.Item, p.Tabs)));
    }

    // ---------- UixHandbookPageTabs + Keeps(nav, code, UixHandbookPageTabs) ----------

    [Fact]
    public void PageTabs_Unknown_And_Of()
    {
        UixHandbookPageTabs unknown = UixHandbookPageTabs.Unknown;
        Assert.False(unknown.Known);
        Assert.Null(unknown.Tabs);
        Assert.Equal(default, unknown);

        string?[] tabs = { "general", "flora" };
        UixHandbookPageTabs known = UixHandbookPageTabs.Of(tabs);
        Assert.True(known.Known);
        Assert.Same(tabs, known.Tabs);
        Assert.True(UixHandbookPageTabs.Of(null).Known);
        Assert.Null(UixHandbookPageTabs.Of(null).Tabs);
    }

    [Theory]
    [InlineData(null)] // Everything
    [InlineData("stack")] // Blocks and Items
    public void KeepsTabs_Unknown_AlwaysKept_WhereTheFilterApplies(string? nav)
    {
        Assert.True(UixHandbookCategoryFilter.Keeps(nav, "flora", UixHandbookPageTabs.Unknown));
        Assert.True(UixHandbookCategoryFilter.Keeps(nav, null, UixHandbookPageTabs.Unknown));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("stack")]
    public void KeepsTabs_Known_InCategory_Kept_Outside_Dropped(string? nav)
    {
        Assert.True(UixHandbookCategoryFilter.Keeps(nav, "flora", UixHandbookPageTabs.Of(new[] { "general", "flora" })));
        Assert.True(UixHandbookCategoryFilter.Keeps(nav, "flora", UixHandbookPageTabs.Of(new[] { null, "flora", "flora" }))); // repeats / nulls
        Assert.False(UixHandbookCategoryFilter.Keeps(nav, "flora", UixHandbookPageTabs.Of(new[] { "general", "tools" })));
        Assert.False(UixHandbookCategoryFilter.Keeps(nav, "flora", UixHandbookPageTabs.Of(new[] { "Flora" }))); // ordinal
    }

    [Theory]
    [InlineData(null)]
    [InlineData("stack")]
    public void KeepsTabs_KnownWithoutTabs_DroppedWhenACategoryIsSet(string? nav)
    {
        Assert.False(UixHandbookCategoryFilter.Keeps(nav, "flora", UixHandbookPageTabs.Of(null)));
        Assert.False(UixHandbookCategoryFilter.Keeps(nav, "flora", UixHandbookPageTabs.Of(Array.Empty<string?>())));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "")]
    [InlineData("stack", null)]
    [InlineData("stack", "")]
    [InlineData("tutorial", "flora")]
    [InlineData("guide", "flora")]
    [InlineData("Stack", "flora")] // ordinal: not the item pages category
    [InlineData("", "flora")]
    public void KeepsTabs_NoCodeOrNavNotApplying_KeepsEverything(string? nav, string? code)
    {
        Assert.True(UixHandbookCategoryFilter.Keeps(nav, code, UixHandbookPageTabs.Unknown));
        Assert.True(UixHandbookCategoryFilter.Keeps(nav, code, UixHandbookPageTabs.Of(null)));
        Assert.True(UixHandbookCategoryFilter.Keeps(nav, code, UixHandbookPageTabs.Of(new[] { "tools" })));
        Assert.True(UixHandbookCategoryFilter.Keeps(nav, code, UixHandbookPageTabs.Of(new[] { "flora" })));
    }

    [Fact]
    public void KeepsTabs_NarrowsAMixedList_InOrder()
    {
        var pages = new List<(string Name, UixHandbookPageTabs Tabs)>
        {
            ("Flint", UixHandbookPageTabs.Of(new[] { "general", "items" })),
            ("Guide: Smithing", UixHandbookPageTabs.Unknown),
            ("Rice seeds", UixHandbookPageTabs.Of(new[] { "general", "flora" })),
            ("Grouped flowers", UixHandbookPageTabs.Of(new[] { "flora", "decorative", "flora" })), // a page exposing several stacks
            ("Grouped weapons", UixHandbookPageTabs.Of(new[] { "tools", "items" })),
            ("Meal recipe", UixHandbookPageTabs.Unknown),
            ("Tabless item", UixHandbookPageTabs.Of(null)),
        };
        string[] kept = pages.Where(p => UixHandbookCategoryFilter.Keeps(null, "flora", p.Tabs)).Select(p => p.Name).ToArray();
        Assert.Equal(new[] { "Guide: Smithing", "Rice seeds", "Grouped flowers", "Meal recipe" }, kept);
        Assert.Equal(pages.Count, pages.Count(p => UixHandbookCategoryFilter.Keeps(null, null, p.Tabs)));
        Assert.Equal(pages.Count, pages.Count(p => UixHandbookCategoryFilter.Keeps("guide", "flora", p.Tabs)));
    }

    [Theory]
    [InlineData(null, "flora", true, "flora")]
    [InlineData(null, "flora", true, "tools")]
    [InlineData(null, "flora", true, null)]
    [InlineData(null, "flora", false, "tools")]
    [InlineData("stack", "tools", true, "tools")]
    [InlineData("tutorial", "flora", true, "tools")]
    [InlineData(null, null, true, "tools")]
    public void KeepsBoolOverload_DelegatesToTabsOverload(string? nav, string? code, bool isItemPage, string? pageTab)
    {
        string?[]? tabs = pageTab is null ? null : new[] { "general", pageTab };
        UixHandbookPageTabs page = isItemPage ? UixHandbookPageTabs.Of(tabs) : UixHandbookPageTabs.Unknown;
        Assert.Equal(UixHandbookCategoryFilter.Keeps(nav, code, page), UixHandbookCategoryFilter.Keeps(nav, code, isItemPage, tabs));
    }
}
