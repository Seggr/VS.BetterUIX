using System;
using System.Collections.Generic;
using System.Linq;

namespace BetterUIX.Controls.Vanilla;

/// <summary>One item category of the handbook's category filter: a creative inventory tab code and its localized name.</summary>
/// <param name="Code">The creative inventory tab code (<c>CollectibleObject.CreativeInventoryTabs</c>, e.g. <c>"flora"</c>).</param>
/// <param name="Name">The localized tab name (vanilla <c>Lang.Get("tabname-" + code)</c>).</param>
public readonly record struct UixHandbookCategory(string Code, string Name);

/// <summary>
/// Pure rules of the BetterUIX handbook's item category filter (a dropdown next to the overview's search field): which item
/// categories it offers (the creative inventory tabs of the item pages in the handbook, "All categories" first), which nav
/// categories it applies to (Everything and Blocks and Items; guides / tutorials / mod categories have no item pages) and
/// which pages it keeps (pages it cannot classify always stay). It narrows vanilla's own tab + search filter (<c>GuiDialogHandbook.FilterItems</c>), never widens it.
/// </summary>
public static class UixHandbookCategoryFilter
{
    /// <summary>Vanilla's category code of item / block pages (<c>GuiHandbookItemStackPage.CategoryCode</c>).</summary>
    public const string StackCategoryCode = "stack";

    /// <summary>The client setting (<c>capi.Settings.String</c>) that remembers the selected category across sessions.</summary>
    public const string SettingKey = "betteruixHandbookItemCategory";

    /// <summary>
    /// Whether the filter applies while the nav shows <paramref name="navCategoryCode"/>: Everything (null) and the item pages
    /// category (<see cref="StackCategoryCode"/>). On other categories the dropdown is disabled and the list stays vanilla's.
    /// </summary>
    public static bool AppliesTo(string? navCategoryCode) => navCategoryCode is null || navCategoryCode == StackCategoryCode;

    /// <summary>
    /// The dropdown's categories (without the "All categories" entry): the distinct non-empty <paramref name="codes"/> (ordinal),
    /// named by <paramref name="localize"/> (an empty name falls back to the code), sorted by name with
    /// <paramref name="comparer"/> (default: current culture, ignoring case), ties by code. <paramref name="keepCode"/> (the
    /// remembered selection) is added when it is not among the codes, so the dropdown can still show it while the handbook pages
    /// are loading; pass null once the pages are loaded.
    /// </summary>
    public static IReadOnlyList<UixHandbookCategory> Options(IEnumerable<string?>? codes, Func<string, string?> localize, string? keepCode = null,
        IComparer<string>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(localize);
        var distinct = new HashSet<string>(StringComparer.Ordinal);
        if (codes is not null)
        {
            foreach (string? code in codes)
            {
                if (!string.IsNullOrWhiteSpace(code))
                {
                    distinct.Add(code);
                }
            }
        }
        if (!string.IsNullOrWhiteSpace(keepCode))
        {
            distinct.Add(keepCode);
        }
        IComparer<string> byName = comparer ?? StringComparer.CurrentCultureIgnoreCase;
        return distinct
            .Select(code => new UixHandbookCategory(code, localize(code) is { Length: > 0 } name ? name : code))
            .OrderBy(c => c.Name, byName)
            .ThenBy(c => c.Code, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// The dropdown index of <paramref name="code"/>: 0 = "All categories" (null / empty code, or a code not offered), else the
    /// category's position + 1.
    /// </summary>
    public static int IndexOf(IReadOnlyList<UixHandbookCategory> options, string? code)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrEmpty(code))
        {
            return 0;
        }
        for (int i = 0; i < options.Count; i++)
        {
            if (string.Equals(options[i].Code, code, StringComparison.Ordinal))
            {
                return i + 1;
            }
        }
        return 0;
    }

    /// <summary>The category code of dropdown <paramref name="index"/>: null for 0 ("All categories") or an index out of range.</summary>
    public static string? CodeAt(IReadOnlyList<UixHandbookCategory> options, int index)
    {
        ArgumentNullException.ThrowIfNull(options);
        return index >= 1 && index <= options.Count ? options[index - 1].Code : null;
    }

    /// <summary>
    /// The selection to keep after the options were rebuilt: <paramref name="code"/> while the pages are still loading
    /// (<paramref name="pagesLoaded"/> false: nothing to check against yet), else the code when it is offered, otherwise null
    /// (the category vanished, e.g. a mod was removed).
    /// </summary>
    public static string? Resolve(IReadOnlyList<UixHandbookCategory> options, string? code, bool pagesLoaded)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrEmpty(code))
        {
            return null;
        }
        return !pagesLoaded || IndexOf(options, code) > 0 ? code : null;
    }

    /// <summary>Whether a page in the creative tabs <paramref name="pageTabs"/> belongs to <paramref name="code"/> (null = every page).</summary>
    public static bool InCategory(IEnumerable<string?>? pageTabs, string? code)
    {
        if (string.IsNullOrEmpty(code))
        {
            return true;
        }
        if (pageTabs is null)
        {
            return false;
        }
        foreach (string? tab in pageTabs)
        {
            if (string.Equals(tab, code, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Whether a page vanilla's filter already shows stays in the list: always without a selected category
    /// (<paramref name="code"/> null) or on nav categories the filter does not apply to; otherwise a page whose creative tabs are
    /// known (<see cref="UixHandbookPageTabs.Known"/>: item pages, pages exposing their stacks) stays when one of them is the
    /// category, and a page whose tabs are unknown (guides, recipe pages, mod pages without readable stacks) always stays: the
    /// filter cannot tell, and hiding pages it cannot classify made them vanish from Everything.
    /// </summary>
    public static bool Keeps(string? navCategoryCode, string? code, UixHandbookPageTabs page)
    {
        if (string.IsNullOrEmpty(code) || !AppliesTo(navCategoryCode))
        {
            return true;
        }
        return !page.Known || InCategory(page.Tabs, code);
    }

    /// <summary>
    /// <see cref="Keeps(string?, string?, UixHandbookPageTabs)"/> for an item page with <paramref name="pageTabs"/>
    /// (<paramref name="isItemPage"/> true) or a page whose tabs are unknown (false: kept).
    /// </summary>
    public static bool Keeps(string? navCategoryCode, string? code, bool isItemPage, IEnumerable<string?>? pageTabs)
        => Keeps(navCategoryCode, code, isItemPage ? UixHandbookPageTabs.Of(pageTabs) : UixHandbookPageTabs.Unknown);
}

/// <summary>The creative inventory tabs of one handbook page, as far as the category filter can know them.</summary>
/// <param name="Tabs">The tabs of the page's stacks (may repeat; null = none).</param>
/// <param name="Known">Whether the page's stacks could be read at all; false = unknown (the filter keeps the page).</param>
public readonly record struct UixHandbookPageTabs(IEnumerable<string?>? Tabs, bool Known)
{
    /// <summary>A page whose stacks cannot be read (guides, recipe pages, mod pages without a readable stack list).</summary>
    public static UixHandbookPageTabs Unknown => default;

    /// <summary>A page whose stacks were read: <paramref name="tabs"/> are their creative tabs (null / empty = in no category).</summary>
    public static UixHandbookPageTabs Of(IEnumerable<string?>? tabs) => new(tabs, true);
}
