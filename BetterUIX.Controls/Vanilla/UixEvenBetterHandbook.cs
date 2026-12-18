using System;
using System.Collections.Generic;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Vanilla;

/// <summary>What the EvenBetterHandbook skin does with EvenBetterHandbook's presenter slot right now (<see cref="UixEvenBetterHandbook.PresenterStep"/>).</summary>
public enum UixEbhPresenterStep
{
    /// <summary>Nothing to do: the skin is off / failed, or BetterUIX already presents.</summary>
    None,

    /// <summary>The slot is empty (never registered, or EvenBetterHandbook cleared it): register BetterUIX's window.</summary>
    Register,

    /// <summary>Another mod presents the handbook: leave it (the newest registration wins; never fight over the slot).</summary>
    Yield,
}

/// <summary>
/// How far EvenBetterHandbook's handbook build is (<see cref="UixEvenBetterHandbook.BuildState"/>), from <c>HandbookApi.IsReady</c> and
/// <c>HandbookApi.GetStatus().Phase</c>.
/// </summary>
public enum UixEbhBuildState
{
    /// <summary>Nothing is listable yet: no world handbook (<c>IsReady</c> false) or phase <c>loading</c>.</summary>
    Loading,

    /// <summary>
    /// The build runs and pages are listable meanwhile (phases <c>names</c>, <c>recipes</c>, <c>pages</c>, <c>modpages</c>,
    /// <c>components</c>, <c>cached</c>): search results exist (possibly stand-in rows) but may still grow.
    /// </summary>
    Building,

    /// <summary>The build settled (<c>ready</c>, <c>incomplete</c>, <c>failed</c>, or a phase this BetterUIX does not know).</summary>
    Settled,
}

/// <summary>
/// One row of the grouped EvenBetterHandbook result list (<see cref="UixEvenBetterHandbook.ListRows"/>): page <see cref="Page"/> of group
/// <see cref="Group"/>, or the group's header row (<see cref="Page"/> -1).
/// </summary>
public readonly record struct UixEbhListRow(int Group, int Page)
{
    /// <summary>A non-clickable group header row (no page).</summary>
    public bool IsHeader => Page < 0;
}

/// <summary>
/// Pure constants and rules of BetterUIX's skin for the mod EvenBetterHandbook (mod id <see cref="ModId"/>), which replaces the vanilla
/// survival handbook and exposes the static reflection API <see cref="ApiTypeName"/> (contract <see cref="ApiVersion"/>). BetterUIX has
/// no compile dependency on it; config switch <see cref="UixVanillaUiConfig.SkinEvenBetterHandbook"/>.
/// </summary>
public static class UixEvenBetterHandbook
{
    /// <summary>EvenBetterHandbook's mod id.</summary>
    public const string ModId = "evenbetterhandbook";

    /// <summary>The full name of EvenBetterHandbook's public API type.</summary>
    public const string ApiTypeName = "EvenBetterHandbook.Api.HandbookApi";

    /// <summary>The simple name of EvenBetterHandbook's assembly.</summary>
    public const string ApiAssemblyName = "EvenBetterHandbook";

    /// <summary>
    /// The base API contract version BetterUIX needs (<c>HandbookApi.Version</c>): this one and every later version binds
    /// (<see cref="IsSupportedVersion"/>; EvenBetterHandbook keeps every earlier member's signature in later contracts, its docs/API.md).
    /// </summary>
    public const int ApiVersion = 1;

    /// <summary>
    /// The newest API contract version BetterUIX knows the additions of (v2: categories, search scopes and grouped search; v3: the
    /// <c>RegisterPresenter</c> overload with <c>openSearch</c>, <see cref="OpenSearchApiVersion"/>, and custom categories / scopes). Newer
    /// versions still bind (forward compatible): their additions are simply not used.
    /// </summary>
    public const int MaxApiVersion = 3;

    /// <summary>
    /// The contract version that adds the <c>RegisterPresenter</c> overload with <c>openSearch</c> (search links with state,
    /// <c>OpenSearch</c>); bound only from it on, optionally.
    /// </summary>
    public const int OpenSearchApiVersion = 3;

    /// <summary>The contract version that adds <c>GetCategories</c>, <c>GetSearchScopes</c> and <c>SearchGroups</c> (bound only from it on).</summary>
    public const int SearchGroupsApiVersion = 2;

    /// <summary>Search scope code: every field (EvenBetterHandbook's tiers: tutorials, title, components, body).</summary>
    public const string ScopeAll = "all";

    /// <summary>Search scope code: page titles only.</summary>
    public const string ScopeTitle = "title";

    /// <summary>Search scope code: recipe components (ingredients either direction) only.</summary>
    public const string ScopeComponents = "components";

    /// <summary>Search scope code: page text only.</summary>
    public const string ScopeBody = "body";

    /// <summary>The radio group name of the search scope menu items.</summary>
    public const string ScopeMenuGroup = "ebh-scope";

    /// <summary>
    /// The group code of a plain browse (EvenBetterHandbook's <c>HandbookTier.Pages</c>): a list whose only non-empty group is this one
    /// shows no group header (<see cref="ShowHeaders"/>).
    /// </summary>
    public const string PagesGroupCode = "pages";

    /// <summary>The owner id BetterUIX registers its presenter under (<c>HandbookApi.PresenterOwner</c> reads it back).</summary>
    public const string PresenterOwnerId = "betteruix";

    /// <summary>The tab code of EvenBetterHandbook's bookmarks tab (present when its API offers bookmarks).</summary>
    public const string BookmarksTabCode = "bookmarks";

    /// <summary>
    /// The tab code of the Guides tab (vanilla's guide page category <c>"guide"</c>, a custom page category EvenBetterHandbook lists as its
    /// own tab). The item category dropdown applies there too (<see cref="ItemCategoryAppliesTo"/>), with the mod entries only
    /// (<see cref="CategoriesFor"/>); not on Tutorials (<c>"tutorial"</c>).
    /// </summary>
    public const string GuidesTabCode = "guide";

    /// <summary>
    /// The code prefix of EvenBetterHandbook's mod entries in <c>GetCategories</c> (<c>mod:&lt;modid&gt;</c>, ordinal): the only item
    /// categories that mean something on the Guides tab (<see cref="CategoriesFor"/>).
    /// </summary>
    public const string ModCategoryPrefix = "mod:";

    /// <summary>
    /// The code prefix of the custom categories other mods register with EvenBetterHandbook (contract 3, <c>custom:&lt;owner&gt;:&lt;code&gt;</c>,
    /// ordinal): like the mod entries they keep only their own pages of every kind, so they apply on the Guides tab too
    /// (<see cref="CategoriesFor"/>).
    /// </summary>
    public const string CustomCategoryPrefix = "custom:";

    /// <summary>
    /// While the build runs (<see cref="UixEbhBuildState.Loading"/> / <see cref="UixEbhBuildState.Building"/>) the open list is
    /// re-filtered for EvenBetterHandbook's changes at most this often (ms), unless the phase changed (<see cref="ShouldRefilter"/>).
    /// </summary>
    public const long BuildingRefilterIntervalMs = 2000;

    /// <summary>
    /// The build state for <c>HandbookApi.IsReady</c> (<paramref name="isReady"/>) and <c>GetStatus().Phase</c> (<paramref name="phase"/>,
    /// ordinal): <see cref="UixEbhBuildState.Loading"/> when not ready or <c>loading</c>; <see cref="UixEbhBuildState.Building"/> for
    /// <c>names</c>, <c>recipes</c>, <c>pages</c>, <c>modpages</c>, <c>components</c> (contract v2: the recipe components pass after
    /// the pages), <c>cached</c>; else <see cref="UixEbhBuildState.Settled"/> (an unknown
    /// or missing phase counts as settled: the list then behaves as with a finished handbook).
    /// </summary>
    public static UixEbhBuildState BuildState(bool isReady, string? phase)
    {
        if (!isReady || string.Equals(phase, "loading", StringComparison.Ordinal))
        {
            return UixEbhBuildState.Loading;
        }
        return phase switch
        {
            "names" or "recipes" or "pages" or "modpages" or "components" or "cached" => UixEbhBuildState.Building,
            _ => UixEbhBuildState.Settled,
        };
    }

    /// <summary>
    /// Whether EvenBetterHandbook's <c>HandbookApi.Version</c> <paramref name="version"/> binds: <see cref="ApiVersion"/> or later. Forward
    /// compatible on purpose (EvenBetterHandbook's rule: accept <c>Version &gt;=</c> the lowest one needed; later contracts keep every
    /// earlier signature and only add members). Capping it at the newest known version made contract 3 fall back to EvenBetterHandbook's
    /// own window.
    /// </summary>
    public static bool IsSupportedVersion(int version) => version >= ApiVersion;

    /// <summary>Whether a bound contract <paramref name="version"/> offers the v2 members (<see cref="SearchGroupsApiVersion"/>).</summary>
    public static bool OffersSearchGroups(int version) => version >= SearchGroupsApiVersion;

    /// <summary>
    /// Whether a bound contract <paramref name="version"/> offers the <c>RegisterPresenter</c> overload with <c>openSearch</c>
    /// (<see cref="OpenSearchApiVersion"/>).
    /// </summary>
    public static bool OffersOpenSearch(int version) => version >= OpenSearchApiVersion;

    /// <summary>
    /// One value of EvenBetterHandbook's <c>OpenSearch(query, tabCode, category, scope)</c> / presenter <c>openSearch</c> (contract 3)
    /// applied to the window's <paramref name="current"/> value: null keeps it, <c>""</c> resets it to <paramref name="reset"/>, a code
    /// among <paramref name="known"/> (ordinal) is taken, an unknown code is ignored (keeps <paramref name="current"/>).
    /// </summary>
    public static string? OpenSearchValue(string? requested, string? current, IEnumerable<string?> known, string? reset)
    {
        ArgumentNullException.ThrowIfNull(known);
        if (requested is null)
        {
            return current;
        }
        if (requested.Length == 0)
        {
            return reset;
        }
        foreach (string? code in known)
        {
            if (string.Equals(code, requested, StringComparison.Ordinal))
            {
                return requested;
            }
        }
        return current;
    }

    /// <summary>
    /// The search scope to use among the offered scope codes <paramref name="codes"/> (ordinal; null / empty codes ignored):
    /// <paramref name="saved"/> when offered, else <see cref="ScopeAll"/> when offered, else the first code; <see cref="ScopeAll"/> when
    /// nothing is offered.
    /// </summary>
    public static string ResolveScope(IReadOnlyList<string?> codes, string? saved)
    {
        ArgumentNullException.ThrowIfNull(codes);
        string? first = null;
        bool hasAll = false;
        foreach (string? code in codes)
        {
            if (string.IsNullOrEmpty(code))
            {
                continue;
            }
            if (string.Equals(code, saved, StringComparison.Ordinal))
            {
                return code;
            }
            first ??= code;
            hasAll |= string.Equals(code, ScopeAll, StringComparison.Ordinal);
        }
        return hasAll ? ScopeAll : first ?? ScopeAll;
    }

    /// <summary>
    /// Whether the item category filter (EvenBetterHandbook's <c>GetCategories</c>: item categories and its <c>mod:&lt;modid&gt;</c> mod
    /// entries, passed through unchanged) applies on the nav tab <paramref name="tabCode"/>: Everything (null), Blocks and Items
    /// (<see cref="UixHandbookCategoryFilter.StackCategoryCode"/>), Bookmarks (<see cref="BookmarksTabCode"/>) and Guides
    /// (<see cref="GuidesTabCode"/>). Not on Tutorials or other custom page tabs: there the dropdown is disabled.
    /// </summary>
    public static bool ItemCategoryAppliesTo(string? tabCode)
        => tabCode is null
            || string.Equals(tabCode, UixHandbookCategoryFilter.StackCategoryCode, StringComparison.Ordinal)
            || string.Equals(tabCode, BookmarksTabCode, StringComparison.Ordinal)
            || string.Equals(tabCode, GuidesTabCode, StringComparison.Ordinal);

    /// <summary>
    /// The item category passed to <c>SearchGroups</c>: <paramref name="itemCategory"/> (null when empty; any code EvenBetterHandbook
    /// offers, e.g. a creative tab code or <c>mod:&lt;modid&gt;</c>, unchanged) on the nav tabs the item category filter applies to
    /// (<see cref="ItemCategoryAppliesTo"/>: Everything, Blocks and Items, Bookmarks, Guides), else null (no category filter; the dropdown
    /// is disabled there). On Guides only a mod or custom entry (<see cref="AppliesOnGuides"/>) applies: a remembered creative item category counts as
    /// "All categories" there (EvenBetterHandbook's rule: item categories do nothing on Guides) and stays remembered for the other tabs.
    /// </summary>
    public static string? ItemCategoryFor(string? tabCode, string? itemCategory)
    {
        if (!ItemCategoryAppliesTo(tabCode) || string.IsNullOrEmpty(itemCategory))
        {
            return null;
        }
        return string.Equals(tabCode, GuidesTabCode, StringComparison.Ordinal) && !AppliesOnGuides(itemCategory) ? null : itemCategory;
    }

    /// <summary>Whether <paramref name="code"/> is one of EvenBetterHandbook's mod entries (starts with <see cref="ModCategoryPrefix"/>, ordinal).</summary>
    public static bool IsModCategory(string? code) => code is not null && code.StartsWith(ModCategoryPrefix, StringComparison.Ordinal);

    /// <summary>
    /// Whether <paramref name="code"/> is a custom category (contract 3): longer than <see cref="CustomCategoryPrefix"/> and starting with it
    /// (ordinal), EvenBetterHandbook's <c>HandbookCustomCodes.IsCustom</c>.
    /// </summary>
    public static bool IsCustomCategory(string? code)
        => code is not null && code.Length > CustomCategoryPrefix.Length && code.StartsWith(CustomCategoryPrefix, StringComparison.Ordinal);

    /// <summary>
    /// Whether the category entry <paramref name="code"/> means something on the Guides tab: a mod entry (<see cref="IsModCategory"/>) or a
    /// custom category (<see cref="IsCustomCategory"/>); a creative item category keeps every guide there (EvenBetterHandbook's
    /// <c>HandbookItemCategories.ShowsOn</c>).
    /// </summary>
    public static bool AppliesOnGuides(string? code) => IsModCategory(code) || IsCustomCategory(code);

    /// <summary>
    /// The item category dropdown's entries on the nav tab <paramref name="tabCode"/> (EvenBetterHandbook's rule; "All categories" is the
    /// caller's first option and not part of the result): on Guides (<see cref="GuidesTabCode"/>, ordinal) only the mod and custom entries
    /// of <paramref name="entries"/> (<see cref="AppliesOnGuides"/>; creative item categories do nothing there), on every other tab all of them.
    /// Order and entries unchanged; returns <paramref name="entries"/> itself when nothing is left out.
    /// </summary>
    public static IReadOnlyList<(string Code, string Label)> CategoriesFor(string? tabCode, IReadOnlyList<(string Code, string Label)> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (!string.Equals(tabCode, GuidesTabCode, StringComparison.Ordinal))
        {
            return entries;
        }
        var mods = new List<(string Code, string Label)>(entries.Count);
        foreach ((string Code, string Label) entry in entries)
        {
            if (AppliesOnGuides(entry.Code))
            {
                mods.Add(entry);
            }
        }
        return mods.Count == entries.Count ? entries : mods;
    }

    /// <summary>Whether two (code, label) lists are equal (ordinal, in order): changed categories or search scopes recompose the overview.</summary>
    public static bool SameEntries(IReadOnlyList<(string Code, string Label)>? a, IReadOnlyList<(string Code, string Label)>? b)
    {
        if (ReferenceEquals(a, b))
        {
            return true;
        }
        if (a is null || b is null || a.Count != b.Count)
        {
            return false;
        }
        for (int i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i].Code, b[i].Code, StringComparison.Ordinal) || !string.Equals(a[i].Label, b[i].Label, StringComparison.Ordinal))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Whether a grouped result list shows group header rows, by EvenBetterHandbook's own rule (<c>HandbookTiers.ShowHeaders</c>): yes
    /// when more than one group has pages, or exactly one has and its code (ordinal) is not <see cref="PagesGroupCode"/> (a search group,
    /// e.g. only body matches); a plain browse (only <see cref="PagesGroupCode"/>) and an empty list have none. Group <c>i</c> has code
    /// <paramref name="groupCodes"/>[i] and <paramref name="groupSizes"/>[i] pages (a size &lt;= 0 is an empty group).
    /// </summary>
    /// <exception cref="ArgumentException">The two lists differ in length.</exception>
    public static bool ShowHeaders(IReadOnlyList<string?> groupCodes, IReadOnlyList<int> groupSizes)
    {
        ArgumentNullException.ThrowIfNull(groupCodes);
        ArgumentNullException.ThrowIfNull(groupSizes);
        if (groupCodes.Count != groupSizes.Count)
        {
            throw new ArgumentException("One code per group size is required.", nameof(groupCodes));
        }
        int nonEmpty = 0;
        string? only = null;
        for (int g = 0; g < groupSizes.Count; g++)
        {
            if (groupSizes[g] > 0)
            {
                nonEmpty++;
                only = groupCodes[g];
            }
        }
        return nonEmpty > 1 || (nonEmpty == 1 && !string.Equals(only, PagesGroupCode, StringComparison.Ordinal));
    }

    /// <summary>
    /// The pages of grouped search results without repeats, per group in order: null groups and null pages are left out, and a page that
    /// already appeared (same <paramref name="key"/>, or the same instance when its key is null) in an earlier group or earlier in the same
    /// group is dropped, so it lists once, in its first (highest) tier. EvenBetterHandbook's <c>SearchGroups</c> documents no disjointness
    /// between its tiers. A group whose pages all repeat comes back empty (no header row, <see cref="ListRows"/>).
    /// </summary>
    public static List<T>[] DistinctGroupPages<T>(IReadOnlyList<IReadOnlyList<T?>?> groups, Func<T, string?> key) where T : class
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(key);
        var result = new List<T>[groups.Count];
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);
        var seenUnkeyed = new HashSet<T>(ReferenceEqualityComparer.Instance);
        for (int g = 0; g < groups.Count; g++)
        {
            var pages = new List<T>();
            if (groups[g] is { } source)
            {
                foreach (T? page in source)
                {
                    if (page is not null && (key(page) is { } k ? seenKeys.Add(k) : seenUnkeyed.Add(page)))
                    {
                        pages.Add(page);
                    }
                }
            }
            result[g] = pages;
        }
        return result;
    }

    /// <summary>
    /// The list rows of grouped search results with <paramref name="groupSizes"/> pages per group (in order; a size &lt;= 0 adds nothing)
    /// and the group codes <paramref name="groupCodes"/> (same length): the pages of every non-empty group in order, each group preceded
    /// by its header row (<see cref="UixEbhListRow.IsHeader"/>) when the list shows headers (<see cref="ShowHeaders"/>).
    /// </summary>
    /// <exception cref="ArgumentException">The two lists differ in length.</exception>
    public static IReadOnlyList<UixEbhListRow> ListRows(IReadOnlyList<string?> groupCodes, IReadOnlyList<int> groupSizes)
    {
        bool headers = ShowHeaders(groupCodes, groupSizes);
        int nonEmpty = 0;
        int total = 0;
        foreach (int size in groupSizes)
        {
            if (size > 0)
            {
                nonEmpty++;
                total += size;
            }
        }
        var rows = new List<UixEbhListRow>(total + (headers ? nonEmpty : 0));
        for (int g = 0; g < groupSizes.Count; g++)
        {
            int size = groupSizes[g];
            if (size <= 0)
            {
                continue;
            }
            if (headers)
            {
                rows.Add(new UixEbhListRow(g, -1));
            }
            for (int p = 0; p < size; p++)
            {
                rows.Add(new UixEbhListRow(g, p));
            }
        }
        return rows;
    }

    /// <summary>
    /// The scroll position that keeps the list where it was across a re-filter (group header rows may appear or vanish above it): the
    /// first page row at or below the old top (row <c>floor(oldScroll / rowStep)</c> of <paramref name="oldKeys"/>; header rows have a
    /// null key) is found again by its page code in <paramref name="newKeys"/> and keeps its offset from the top. A list at the top
    /// (<paramref name="oldScroll"/> &lt;= 0 or not finite) stays at the top; when that page is gone, no page row follows the old top or
    /// the step is not positive, the old position is kept. Clamped to 0 .. <paramref name="maxScroll"/> (0 when negative or not finite).
    /// Unscaled units (the scrollbar's value).
    /// </summary>
    public static float AnchorScroll(IReadOnlyList<string?> oldKeys, float oldScroll, IReadOnlyList<string?> newKeys, float rowStep, float maxScroll)
    {
        ArgumentNullException.ThrowIfNull(oldKeys);
        ArgumentNullException.ThrowIfNull(newKeys);
        float max = float.IsFinite(maxScroll) && maxScroll > 0f ? maxScroll : 0f;
        if (!float.IsFinite(oldScroll) || oldScroll <= 0f)
        {
            return 0f;
        }
        float kept = Math.Clamp(oldScroll, 0f, max);
        if (!float.IsFinite(rowStep) || rowStep <= 0f || oldKeys.Count == 0)
        {
            return kept;
        }
        int first = (int)Math.Clamp(MathF.Floor(oldScroll / rowStep), 0f, oldKeys.Count - 1);
        int anchor = -1;
        for (int i = first; i < oldKeys.Count; i++)
        {
            if (!string.IsNullOrEmpty(oldKeys[i]))
            {
                anchor = i;
                break;
            }
        }
        if (anchor < 0)
        {
            return kept;
        }
        string key = oldKeys[anchor]!;
        for (int j = 0; j < newKeys.Count; j++)
        {
            if (string.Equals(newKeys[j], key, StringComparison.Ordinal))
            {
                return Math.Clamp(j * rowStep + (oldScroll - anchor * rowStep), 0f, max);
            }
        }
        return kept;
    }

    /// <summary>
    /// The result count text when the list shows no rows: null = the usual "0 results" (the build settled); while it runs
    /// (<see cref="UixEbhBuildState.Loading"/> / <see cref="UixEbhBuildState.Building"/>) <paramref name="loadingText"/> (the empty list may
    /// only mean the index has nothing yet). The build status line itself is shown in the window's title bar, not in the count slot.
    /// </summary>
    public static string? EmptyCountText(UixEbhBuildState state, string loadingText)
        => state == UixEbhBuildState.Settled ? null : loadingText;

    /// <summary>
    /// Whether the open list re-filters for EvenBetterHandbook's changes now: only when a change is pending (<paramref name="dirty"/>);
    /// then immediately when the build settled or the phase changed (<paramref name="phaseChanged"/>), else (build running) at most every
    /// <see cref="BuildingRefilterIntervalMs"/> since the last filter (<paramref name="msSinceLastFilter"/>; a negative value, a clock
    /// reset, re-filters). Tab, search text and opening re-filter on their own, not through this rule.
    /// </summary>
    public static bool ShouldRefilter(bool dirty, UixEbhBuildState state, bool phaseChanged, long msSinceLastFilter)
    {
        if (!dirty)
        {
            return false;
        }
        if (phaseChanged || state == UixEbhBuildState.Settled)
        {
            return true;
        }
        return msSinceLastFilter < 0 || msSinceLastFilter >= BuildingRefilterIntervalMs;
    }

    /// <summary>
    /// Whether a poll saw a status-only change (contract v2 <c>HandbookApi.StatusRevision</c>): <c>Revision</c> did not move
    /// (<paramref name="revisionMoved"/> false; when it moved the full refresh reads the status anyway) and the status revision
    /// <paramref name="statusRevision"/> differs from the last one read (<paramref name="seenStatusRevision"/>). Null
    /// <paramref name="statusRevision"/> (v1, or the member missing) never: the status then follows <c>Revision</c> only. The window then
    /// refreshes only the status line and the count text, without re-filtering (unless the read shows a phase change).
    /// </summary>
    public static bool StatusOnlyChanged(bool revisionMoved, long? statusRevision, long seenStatusRevision)
        => !revisionMoved && statusRevision is { } s && s != seenStatusRevision;

    /// <summary>
    /// Whether a hotkey mapping is held in the raw key state <paramref name="keys"/> (indexed by key code): its key, its optional second
    /// key (<paramref name="secondKeyCode"/> null or &lt;= 0 = none) and every modifier it requires (<paramref name="ctrl"/>,
    /// <paramref name="alt"/>, <paramref name="shift"/>: the left or the right <see cref="GlKeys"/> key); extra modifiers held do not
    /// matter. A key code outside the array counts as not held. Values of a <c>KeyCombination</c> (<c>KeyCode</c>, <c>SecondKeyCode</c>,
    /// <c>Ctrl</c>, <c>Alt</c>, <c>Shift</c>).
    /// </summary>
    public static bool MappingHeld(IReadOnlyList<bool> keys, int keyCode, int? secondKeyCode, bool ctrl, bool alt, bool shift)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (!IsDown(keys, keyCode))
        {
            return false;
        }
        if (secondKeyCode is int second && second > 0 && !IsDown(keys, second))
        {
            return false;
        }
        return (!ctrl || IsDown(keys, (int)GlKeys.ControlLeft) || IsDown(keys, (int)GlKeys.ControlRight))
            && (!alt || IsDown(keys, (int)GlKeys.AltLeft) || IsDown(keys, (int)GlKeys.AltRight))
            && (!shift || IsDown(keys, (int)GlKeys.ShiftLeft) || IsDown(keys, (int)GlKeys.ShiftRight));
    }

    /// <summary>Whether <paramref name="code"/> is a key code inside <paramref name="keys"/> whose state is down.</summary>
    public static bool IsDown(IReadOnlyList<bool> keys, int code)
    {
        ArgumentNullException.ThrowIfNull(keys);
        return code >= 0 && code < keys.Count && keys[code];
    }

    /// <summary>
    /// The presenter step for the current state: <see cref="UixEbhPresenterStep.Register"/> when the skin is enabled, has not failed
    /// this session and the slot is empty (<paramref name="presenterOwner"/> null or empty); <see cref="UixEbhPresenterStep.Yield"/> when
    /// another owner holds it; else <see cref="UixEbhPresenterStep.None"/> (BetterUIX already presents, or the skin is off).
    /// </summary>
    public static UixEbhPresenterStep PresenterStep(bool enabled, bool failed, string? presenterOwner)
    {
        if (!enabled || failed)
        {
            return UixEbhPresenterStep.None;
        }
        if (string.IsNullOrEmpty(presenterOwner))
        {
            return UixEbhPresenterStep.Register;
        }
        return string.Equals(presenterOwner, PresenterOwnerId, StringComparison.Ordinal) ? UixEbhPresenterStep.None : UixEbhPresenterStep.Yield;
    }

    /// <summary>
    /// The tab to select for <paramref name="code"/> among the tab codes <paramref name="codes"/> (ordinal): its index, else the
    /// "Everything" tab (code null), else 0. -1 only when there are no tabs.
    /// </summary>
    public static int TabIndex(IReadOnlyList<string?> codes, string? code)
    {
        ArgumentNullException.ThrowIfNull(codes);
        if (codes.Count == 0)
        {
            return -1;
        }
        int everything = -1;
        for (int i = 0; i < codes.Count; i++)
        {
            if (string.Equals(codes[i], code, StringComparison.Ordinal))
            {
                return i;
            }
            if (everything < 0 && codes[i] is null)
            {
                everything = i;
            }
        }
        return everything >= 0 ? everything : 0;
    }

    /// <summary>
    /// Whether two tab lists show the same tabs (code, label and gap, in order): a different list means the window's nav must be
    /// recomposed (custom page categories appear while EvenBetterHandbook builds its pages, the bookmarks tab, a language change).
    /// </summary>
    public static bool SameTabs(IReadOnlyList<(string? Code, string Label, float GapBefore)>? a,
        IReadOnlyList<(string? Code, string Label, float GapBefore)>? b)
    {
        if (ReferenceEquals(a, b))
        {
            return true;
        }
        if (a is null || b is null || a.Count != b.Count)
        {
            return false;
        }
        for (int i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i].Code, b[i].Code, StringComparison.Ordinal) || !string.Equals(a[i].Label, b[i].Label, StringComparison.Ordinal)
                || !a[i].GapBefore.Equals(b[i].GapBefore))
            {
                return false;
            }
        }
        return true;
    }
}
