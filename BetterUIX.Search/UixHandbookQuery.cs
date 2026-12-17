using System;
using System.Collections.Generic;

namespace BetterUIX.Search;

/// <summary>
/// A handbook search or browse request. The default query is vanilla's "all categories" view: every page except duplicates.
/// </summary>
public sealed record UixHandbookQuery
{
    /// <summary>The search box text, as typed. Empty: browse in <see cref="UixHandbookEntry.Order"/> (vanilla does not sort then).</summary>
    public string Text { get; init; } = "";

    /// <summary>Vanilla category filter: only pages whose <see cref="UixHandbookEntry.CategoryCode"/> equals this (ordinal). Null: all.</summary>
    public string? CategoryCode { get; init; }

    /// <summary>Only pages of these kinds. Null: every kind. (BetterUIX extension; vanilla filters by category code only.)</summary>
    public IReadOnlySet<UixHandbookKind>? IncludeKinds { get; init; }

    /// <summary>Only pages listing this creative tab code (ordinal). Null: any. (BetterUIX extension.)</summary>
    public string? CreativeTab { get; init; }

    /// <summary>Include pages marked <see cref="UixHandbookEntry.IsDuplicate"/>. Vanilla never does.</summary>
    public bool IncludeDuplicates { get; init; }

    /// <summary>Whether <paramref name="entry"/> passes the filters of this query (category, kinds, tab, duplicates); ignores the text.</summary>
    public bool Matches(UixHandbookEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (!IncludeDuplicates && entry.IsDuplicate)
        {
            return false;
        }
        if (CategoryCode is not null && !string.Equals(entry.CategoryCode, CategoryCode, StringComparison.Ordinal))
        {
            return false;
        }
        if (IncludeKinds is not null && !IncludeKinds.Contains(entry.Kind))
        {
            return false;
        }
        if (CreativeTab is not null)
        {
            bool found = false;
            foreach (string tab in entry.CreativeTabs)
            {
                if (string.Equals(tab, CreativeTab, StringComparison.Ordinal))
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                return false;
            }
        }
        return true;
    }
}
