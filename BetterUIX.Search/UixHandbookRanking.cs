using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace BetterUIX.Search;

/// <summary>Vanilla's per-page match counts for one search text (regex <c>Matches().Count</c>).</summary>
/// <param name="TitleMatches">Matches of the alternation in the title.</param>
/// <param name="StrictTitleMatches">Matches of the <c>\b</c>-wrapped alternation in the title.</param>
/// <param name="TextMatches">Matches of the alternation in the body.</param>
public readonly record struct UixHandbookMatch(int TitleMatches, int StrictTitleMatches, int TextMatches)
{
    /// <summary>Vanilla's inclusion rule: a title or a body match.</summary>
    public bool IsMatch => TitleMatches > 0 || TextMatches > 0;
}

/// <summary>One page of a search or browse result.</summary>
/// <param name="Entry">The page.</param>
/// <param name="Match">Its match counts (all zero for a browse).</param>
public sealed record UixHandbookHit(UixHandbookEntry Entry, UixHandbookMatch Match)
{
    /// <summary>The page key (<see cref="UixHandbookEntry.Key"/>).</summary>
    public string Key => Entry.Key;
}

/// <summary>
/// Vanilla-equivalent matching and ordering (VS 1.22.7 <c>GuiDialogHandbook.FilterItems</c>), pure and stateless apart from the
/// compiled regexes of one search text. Used by both the Lucene path (to re-rank its candidates) and the linear path.
/// </summary>
public sealed class UixHandbookRanking
{
    private readonly Regex regex;
    private readonly Regex strictRegex;

    /// <summary>Builds vanilla's two regexes for <paramref name="text"/>.</summary>
    public UixHandbookRanking(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Text = text;
        regex = UixHandbookSearchText.CreateRegex(text, strict: false);
        strictRegex = UixHandbookSearchText.CreateRegex(text, strict: true);
        matchesEverywhere = regex.ToString() == EmptyPattern;
        strictMatchesEverywhere = strictRegex.ToString() == EmptyPattern;
    }

    // Whitespace-only text (and e.g. "(") gives vanilla's pattern "()": an empty match at every position, i.e. Length + 1 matches.
    // Counted analytically - running it over every body took over a second at 20k pages.
    private const string EmptyPattern = "()";
    private readonly bool matchesEverywhere;
    private readonly bool strictMatchesEverywhere;

    private static int Count(Regex pattern, bool everywhere, string text) => everywhere ? text.Length + 1 : pattern.Matches(text).Count;

    /// <summary>The search text this ranking was built for.</summary>
    public string Text { get; }

    /// <summary>Vanilla sorts only when the text is non-empty (whitespace-only text IS sorted, with the match-everything regex).</summary>
    public bool Sorts => Text.Length > 0;

    /// <summary>Vanilla's counts for <paramref name="entry"/>.</summary>
    public UixHandbookMatch Match(UixHandbookEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        string title = entry.Title ?? "";
        return new UixHandbookMatch(
            Count(regex, matchesEverywhere, title),
            Count(strictRegex, strictMatchesEverywhere, title),
            Count(regex, matchesEverywhere, entry.Body ?? ""));
    }

    /// <summary>
    /// Vanilla's comparator: StrictTitleMatches desc, TitleMatches desc, SearchWeight desc, title length asc, TextMatches desc;
    /// then <see cref="UixHandbookEntry.Order"/> asc and key (ordinal) so the order is total and stable (vanilla's List.Sort is not).
    /// </summary>
    public static int Compare(UixHandbookHit a, UixHandbookHit b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        int c = b.Match.StrictTitleMatches - a.Match.StrictTitleMatches;
        if (c != 0) return c;
        c = b.Match.TitleMatches - a.Match.TitleMatches;
        if (c != 0) return c;
        c = b.Entry.SearchWeight.CompareTo(a.Entry.SearchWeight);
        if (c != 0) return c;
        c = (a.Entry.Title?.Length ?? 0) - (b.Entry.Title?.Length ?? 0);
        if (c != 0) return c;
        c = b.Match.TextMatches - a.Match.TextMatches;
        if (c != 0) return c;
        return CompareByOrder(a, b);
    }

    /// <summary>Browse order: <see cref="UixHandbookEntry.Order"/> asc, then key (ordinal).</summary>
    public static int CompareByOrder(UixHandbookHit a, UixHandbookHit b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        int c = a.Entry.Order.CompareTo(b.Entry.Order);
        return c != 0 ? c : string.CompareOrdinal(a.Entry.Key, b.Entry.Key);
    }

    /// <summary>
    /// Matches every candidate, keeps vanilla's inclusion rule, sorts with <see cref="Compare"/> (or by order when the text is
    /// empty). Candidates must already pass the query filters.
    /// </summary>
    public List<UixHandbookHit> Rank(IEnumerable<UixHandbookEntry> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        var hits = new List<UixHandbookHit>();
        foreach (UixHandbookEntry entry in candidates)
        {
            UixHandbookMatch match = Match(entry);
            if (match.IsMatch)
            {
                hits.Add(new UixHandbookHit(entry, match));
            }
        }
        hits.Sort(Sorts ? Compare : CompareByOrder);
        return hits;
    }
}

/// <summary>How a result was produced.</summary>
public enum UixHandbookSearchPath
{
    /// <summary>Empty text: every filtered page in order.</summary>
    Browse,

    /// <summary>Lucene candidates, re-ranked with <see cref="UixHandbookRanking"/>.</summary>
    Lucene,

    /// <summary>A linear vanilla-equivalent scan of every page (<see cref="UixHandbookLinearSearch"/>).</summary>
    Linear,
}

/// <summary>A search or browse result.</summary>
/// <param name="Hits">The pages, best first, at most the requested maximum.</param>
/// <param name="TotalHits">How many pages matched before the maximum was applied.</param>
/// <param name="Path">How the result was produced.</param>
public sealed record UixHandbookResults(IReadOnlyList<UixHandbookHit> Hits, int TotalHits, UixHandbookSearchPath Path)
{
    /// <summary>No hits.</summary>
    public static UixHandbookResults Empty { get; } = new(Array.Empty<UixHandbookHit>(), 0, UixHandbookSearchPath.Browse);

    internal static UixHandbookResults From(List<UixHandbookHit> sorted, int max, UixHandbookSearchPath path)
    {
        int total = sorted.Count;
        if (max < 0)
        {
            max = 0;
        }
        if (sorted.Count > max)
        {
            sorted.RemoveRange(max, sorted.Count - max);
        }
        return new UixHandbookResults(sorted, total, path);
    }
}

/// <summary>
/// The vanilla search algorithm as a plain linear scan (no Lucene): filter, regex-count every page, keep matches, sort. The reference
/// the Lucene path must agree with, and the fallback when a search text cannot be expressed as Lucene candidates.
/// </summary>
public static class UixHandbookLinearSearch
{
    /// <summary>Searches <paramref name="entries"/> (any order) exactly like vanilla; empty text lists every filtered page in order.</summary>
    public static UixHandbookResults Search(IEnumerable<UixHandbookEntry> entries, UixHandbookQuery query, int max = int.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(query);
        string text = query.Text ?? "";
        if (text.Length == 0)
        {
            return Browse(entries, query, max);
        }
        var ranking = new UixHandbookRanking(text);
        var filtered = new List<UixHandbookEntry>();
        foreach (UixHandbookEntry entry in entries)
        {
            if (query.Matches(entry))
            {
                filtered.Add(entry);
            }
        }
        return UixHandbookResults.From(ranking.Rank(filtered), max, UixHandbookSearchPath.Linear);
    }

    /// <summary>Every page passing the query filters (the text is ignored), in <see cref="UixHandbookEntry.Order"/>.</summary>
    public static UixHandbookResults Browse(IEnumerable<UixHandbookEntry> entries, UixHandbookQuery query, int max = int.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(query);
        var hits = new List<UixHandbookHit>();
        foreach (UixHandbookEntry entry in entries)
        {
            if (query.Matches(entry))
            {
                hits.Add(new UixHandbookHit(entry, default));
            }
        }
        hits.Sort(UixHandbookRanking.CompareByOrder);
        return UixHandbookResults.From(hits, max, UixHandbookSearchPath.Browse);
    }
}
