using System;
using System.Collections.Generic;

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
