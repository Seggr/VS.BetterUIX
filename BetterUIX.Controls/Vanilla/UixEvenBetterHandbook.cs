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
    /// <c>cached</c>): search results exist (possibly stand-in rows) but may still grow.
    /// </summary>
    Building,

    /// <summary>The build settled (<c>ready</c>, <c>incomplete</c>, <c>failed</c>, or a phase this BetterUIX does not know).</summary>
    Settled,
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

    /// <summary>The API contract version BetterUIX understands (<c>HandbookApi.Version</c>).</summary>
    public const int ApiVersion = 1;

    /// <summary>The owner id BetterUIX registers its presenter under (<c>HandbookApi.PresenterOwner</c> reads it back).</summary>
    public const string PresenterOwnerId = "betteruix";

    /// <summary>The tab code of EvenBetterHandbook's bookmarks tab (present when its API offers bookmarks).</summary>
    public const string BookmarksTabCode = "bookmarks";

    /// <summary>
    /// While the build runs (<see cref="UixEbhBuildState.Loading"/> / <see cref="UixEbhBuildState.Building"/>) the open list is
    /// re-filtered for EvenBetterHandbook's changes at most this often (ms), unless the phase changed (<see cref="ShouldRefilter"/>).
    /// </summary>
    public const long BuildingRefilterIntervalMs = 2000;

    /// <summary>
    /// The build state for <c>HandbookApi.IsReady</c> (<paramref name="isReady"/>) and <c>GetStatus().Phase</c> (<paramref name="phase"/>,
    /// ordinal): <see cref="UixEbhBuildState.Loading"/> when not ready or <c>loading</c>; <see cref="UixEbhBuildState.Building"/> for
    /// <c>names</c>, <c>recipes</c>, <c>pages</c>, <c>modpages</c>, <c>cached</c>; else <see cref="UixEbhBuildState.Settled"/> (an unknown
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
            "names" or "recipes" or "pages" or "modpages" or "cached" => UixEbhBuildState.Building,
            _ => UixEbhBuildState.Settled,
        };
    }

    /// <summary>
    /// The result count text when the list shows no rows: null = the usual "0 results" (the build settled); while it runs the status
    /// line <paramref name="statusLine"/> (the empty list may only mean the index has nothing yet), or <paramref name="loadingText"/>
    /// when the status line is empty.
    /// </summary>
    public static string? EmptyCountText(UixEbhBuildState state, string? statusLine, string loadingText)
    {
        if (state == UixEbhBuildState.Settled)
        {
            return null;
        }
        return string.IsNullOrEmpty(statusLine) ? loadingText : statusLine;
    }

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
