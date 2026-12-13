using System;
using System.Collections.Generic;
using System.Linq;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// One Harmony patch of another owner on a vanilla settings method (<c>GuiCompositeSettings</c>, VS 1.22.7), as read from
/// <c>Harmony.GetPatchInfo</c> by the mod (inner prefixes / postfixes are passed as <see cref="UixPatchKind.Transpiler"/>).
/// </summary>
/// <param name="Owner">The Harmony id of the patch's owner.</param>
/// <param name="Method">The bare vanilla method name, e.g. <c>ComposerHeader</c>, <c>OnGraphicsOptions</c>, <c>OpenSettingsMenu</c>.</param>
/// <param name="Kind">Prefix, postfix, transpiler or finalizer.</param>
/// <param name="ReturnsVoid">
/// For a <see cref="UixPatchKind.Prefix"/>: its patch method returns void, so it cannot skip the original (Harmony runs it whatever
/// the other prefixes decide). False for a bool-returning prefix; ignored for the other kinds.
/// </param>
public readonly record struct UixSettingsHook(string? Owner, string Method, UixPatchKind Kind, bool ReturnsVoid = false);

/// <summary>
/// A mod that adds settings to vanilla's settings window, which BetterUIX's settings window never builds: header tabs (patches on
/// <c>ComposerHeader</c> / <c>updateButtonBounds</c>) and / or rows on vanilla pages (patches on the <c>On*Options</c> page builders).
/// </summary>
/// <param name="Owner">The Harmony id (trimmed, first spelling seen).</param>
/// <param name="AddsTabs">It patches the header builders: it adds (or changes) the window's tab row.</param>
/// <param name="Pages">The vanilla pages it patches, as vanilla tab keys (<see cref="UixForeignSettingsTabs.PageBuilders"/>), in vanilla tab order.</param>
public sealed record UixForeignSettingsSource(string Owner, bool AddsTabs, IReadOnlyList<string> Pages)
{
    /// <summary>It patches at least one vanilla page builder.</summary>
    public bool AddsRows => Pages.Count > 0;
}

/// <summary>One vanilla page builder of <c>GuiCompositeSettings</c> (VS 1.22.7).</summary>
/// <param name="Method">The builder, e.g. <c>OnGraphicsOptions</c> (one bool parameter).</param>
/// <param name="Page">Vanilla's tab key (also the BetterUIX settings page id), e.g. <c>graphics</c>.</param>
/// <param name="HeaderLangKey">The game's lang key of the tab's title, e.g. <c>setting-graphics-header</c>.</param>
public readonly record struct UixSettingsPageBuilder(string Method, string Page, string HeaderLangKey);

/// <summary>
/// Other mods' settings in vanilla's settings window (Harmony-free, testable). VS 1.22.7 has no API for a mod to add a settings tab:
/// <c>GuiCompositeSettings.ComposerHeader(string, string)</c> (private) hard-codes vanilla's seven tab buttons, so mods patch it.
/// Found with BetterMods 1.2.10: a postfix on <c>updateButtonBounds()</c> and on <c>ComposerHeader</c> adds its per-mod config tabs, and
/// a VOID prefix on <c>OpenSettingsMenu()</c> only drops unsaved edits. BetterUIX's settings window replaces <c>OpenSettingsMenu</c> and
/// calls none of those methods, so such tabs and rows would be lost; the window lists the mods on a "Mod settings" page with a hand-off
/// to vanilla's window instead (not a workaround: the other mods do nothing wrong).
/// <list type="bullet">
/// <item><see cref="Sources"/>: which owners add header tabs or page rows;</item>
/// <item><see cref="ForcesYield"/> / <see cref="HonouredOpenHooks"/>: which foreign hooks on <c>OpenSettingsMenu</c> still make the
/// replacement yield, and which are no reason to (a void prefix runs anyway).</item>
/// </list>
/// The generic yield rules (<see cref="UixCompatClassifier"/>) are unchanged; the mod passes <see cref="HonouredOpenHooks"/> to them as
/// honoured hooks while the "Mod settings" page is switched on.
/// </summary>
public static class UixForeignSettingsTabs
{
    /// <summary>The escape menu's Settings button handler (<c>internal bool OpenSettingsMenu()</c>), the method BetterUIX replaces.</summary>
    public const string OpenMethod = "OpenSettingsMenu";

    /// <summary><c>private GuiComposer ComposerHeader(string dialogName, string currentTab)</c>: builds the tab row of every page.</summary>
    public const string HeaderMethod = "ComposerHeader";

    /// <summary><c>private void updateButtonBounds()</c>: lays out the tab row (and in game the Back button).</summary>
    public const string ButtonBoundsMethod = "updateButtonBounds";

    /// <summary>The header builders: a patch on one of them adds or changes the window's tabs.</summary>
    public static IReadOnlyList<string> HeaderMethods { get; } = new[] { HeaderMethod, ButtonBoundsMethod };

    /// <summary>Vanilla's page builders in vanilla tab order (VS 1.22.7; <c>OnControlOptions</c> included).</summary>
    public static IReadOnlyList<UixSettingsPageBuilder> PageBuilders { get; } = new UixSettingsPageBuilder[]
    {
        new("OnGraphicsOptions", "graphics", "setting-graphics-header"),
        new("OnMouseOptions", "mouse", "setting-mouse-header"),
        new("OnControlOptions", "controls", "setting-controls-header"),
        new("OnAccessibilityOptions", "accessibility", "setting-accessibility-header"),
        new("OnSoundOptions", "sounds", "setting-sound-header"),
        new("OnInterfaceOptions", "interface", "setting-interface-header"),
        new("OnDeveloperOptions", "developer", "setting-dev-header"),
    };

    /// <summary>The vanilla tab key built by <paramref name="method"/> (exact, ordinal), or null when it is no page builder.</summary>
    public static string? PageOf(string? method)
    {
        foreach (UixSettingsPageBuilder builder in PageBuilders)
        {
            if (string.Equals(builder.Method, method, StringComparison.Ordinal))
            {
                return builder.Page;
            }
        }
        return null;
    }

    /// <summary>The game's lang key of vanilla tab <paramref name="page"/> (ordinal), or null for an unknown page.</summary>
    public static string? HeaderLangKeyOf(string? page)
    {
        foreach (UixSettingsPageBuilder builder in PageBuilders)
        {
            if (string.Equals(builder.Page, page, StringComparison.Ordinal))
            {
                return builder.HeaderLangKey;
            }
        }
        return null;
    }

    /// <summary>True for <c>ComposerHeader</c> and <c>updateButtonBounds</c> (ordinal).</summary>
    public static bool IsHeaderMethod(string? method)
        => method is not null && HeaderMethods.Contains(method, StringComparer.Ordinal);

    /// <summary>
    /// True for BetterUIX's own Harmony ids: <see cref="UixCompatClassifier.OwnHarmonyId"/> and any other <c>betteruix.*</c> id
    /// (case-insensitive, trimmed). Only BetterUIX: every other mod, BetterMods included, is foreign here.
    /// </summary>
    public static bool IsOwnOwner(string? owner)
    {
        if (string.IsNullOrWhiteSpace(owner))
        {
            return false;
        }
        string id = owner.Trim();
        return string.Equals(id, UixCompatClassifier.OwnHarmonyId, StringComparison.OrdinalIgnoreCase)
            || id.StartsWith("betteruix.", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The foreign settings sources among <paramref name="hooks"/>: every owner with a patch (any kind) on a header builder
    /// (<see cref="UixForeignSettingsSource.AddsTabs"/>) or a page builder (<see cref="UixForeignSettingsSource.Pages"/>). Hooks on any
    /// other method (<c>OpenSettingsMenu</c> included) make no source. Left out: blank owners, BetterUIX's own ids
    /// (<see cref="IsOwnOwner"/>) and owners of a mod in <paramref name="dedicatedPageMods"/> (a mod with its own BetterUIX page, e.g.
    /// <c>komet</c>; matched like <see cref="UixBypassedHooks.IsOwnedBy"/>: the id or a <c>modId.*</c> sub-id).
    /// One source per owner (trimmed, case-insensitive; the first spelling is kept), sorted by owner (case-insensitive, then ordinal);
    /// pages distinct in vanilla tab order. Null input: empty.
    /// </summary>
    public static IReadOnlyList<UixForeignSettingsSource> Sources(IEnumerable<UixSettingsHook>? hooks,
        IEnumerable<string>? dedicatedPageMods = null)
    {
        List<string> dedicated = (dedicatedPageMods ?? Enumerable.Empty<string>())
            .Where(m => !string.IsNullOrWhiteSpace(m)).Select(m => m.Trim()).ToList();
        var owners = new Dictionary<string, (string Owner, bool Tabs, HashSet<string> Pages)>(StringComparer.OrdinalIgnoreCase);
        foreach (UixSettingsHook hook in hooks ?? Enumerable.Empty<UixSettingsHook>())
        {
            if (string.IsNullOrWhiteSpace(hook.Owner) || IsOwnOwner(hook.Owner))
            {
                continue;
            }
            string owner = hook.Owner.Trim();
            if (dedicated.Any(m => UixBypassedHooks.IsOwnedBy(owner, m)))
            {
                continue;
            }
            bool header = IsHeaderMethod(hook.Method);
            string? page = PageOf(hook.Method);
            if (!header && page is null)
            {
                continue;
            }
            if (!owners.TryGetValue(owner, out var entry))
            {
                entry = (owner, false, new HashSet<string>(StringComparer.Ordinal));
            }
            if (page is not null)
            {
                entry.Pages.Add(page);
            }
            owners[owner] = (entry.Owner, entry.Tabs || header, entry.Pages);
        }
        return owners.Values
            .OrderBy(e => e.Owner, StringComparer.OrdinalIgnoreCase)
            .ThenBy(e => e.Owner, StringComparer.Ordinal)
            .Select(e => new UixForeignSettingsSource(e.Owner, e.Tabs,
                PageBuilders.Select(b => b.Page).Where(e.Pages.Contains).ToArray()))
            .ToArray();
    }

    /// <summary>
    /// Whether a foreign hook on <c>OpenSettingsMenu</c> must still make BetterUIX's replacement yield (ownership not considered):
    /// <list type="bullet">
    /// <item>a bool-returning prefix: yes (it could skip vanilla or open its own window); a void prefix: no (it cannot skip the original
    /// and Harmony runs it before BetterUIX's <c>Priority.Last</c> prefix anyway);</item>
    /// <item>a transpiler (inner prefixes / postfixes included): yes (it rewrites the body BetterUIX skips);</item>
    /// <item>a postfix: yes. It runs after BetterUIX's window opened, and patch info cannot tell whether it works on vanilla's composer
    /// (which BetterUIX never builds), so it is kept a yield reason;</item>
    /// <item>a finalizer: no (it coexists); an event handler: yes (it expects vanilla's result).</item>
    /// </list>
    /// </summary>
    public static bool ForcesYield(UixSettingsHook hook) => hook.Kind switch
    {
        UixPatchKind.Prefix => !hook.ReturnsVoid,
        UixPatchKind.Finalizer => false,
        _ => true,
    };

    /// <summary>
    /// The foreign hooks on <c>OpenSettingsMenu</c> that are no reason to yield, as honoured hooks for <see cref="UixCompatClassifier.Decide"/>
    /// (target <paramref name="target"/>, the classifier's <c>Type.Method</c> display name, e.g. <c>GuiCompositeSettings.OpenSettingsMenu</c>).
    /// One <see cref="UixPatchKind.Prefix"/> hook per BRIDGED foreign owner (one <see cref="Sources"/> lists, so its tabs / rows are
    /// reachable through the "Mod settings" page's hand-off to vanilla's window) whose prefixes on <c>OpenSettingsMenu</c> all return void.
    /// <para>
    /// Why a bridged void prefix is safe: it cannot skip vanilla, and Harmony runs it before BetterUIX's <c>Priority.Last</c> prefix,
    /// against the same <c>GuiCompositeSettings</c> state vanilla's own open would see (BetterMods 1.2.10 only drops unsaved tab edits
    /// there); what it prepares for its tabs is used when the hand-off opens vanilla's window. An owner with ONLY such a prefix (no
    /// header / page hooks) is not listed, has no hand-off and is not reported, so it is not honoured: it still makes the window yield.
    /// </para>
    /// An owner with any bool-returning prefix there gets none (the classifier matches owner + kind + target, so honouring it would hide
    /// that prefix too). Postfixes, transpilers and hooks on other methods are never honoured. Blank owners and BetterUIX's own ids are
    /// left out; owners trimmed, one per owner (case-insensitive, first spelling kept), sorted like <see cref="Sources"/>. Bridged is
    /// decided without dedicated pages (a mod with its own BetterUIX page, e.g. Komet, is bridged by that page). Null input: empty.
    /// </summary>
    public static IReadOnlyList<UixHonouredHook> HonouredOpenHooks(IEnumerable<UixSettingsHook>? hooks, string target)
    {
        List<UixSettingsHook> all = (hooks ?? Enumerable.Empty<UixSettingsHook>()).ToList();
        var bridged = new HashSet<string>(Sources(all).Select(s => s.Owner), StringComparer.OrdinalIgnoreCase);
        var voidOnly = new Dictionary<string, (string Owner, bool AllVoid)>(StringComparer.OrdinalIgnoreCase);
        foreach (UixSettingsHook hook in all)
        {
            if (hook.Kind != UixPatchKind.Prefix || !string.Equals(hook.Method, OpenMethod, StringComparison.Ordinal)
                || string.IsNullOrWhiteSpace(hook.Owner) || IsOwnOwner(hook.Owner))
            {
                continue;
            }
            string owner = hook.Owner.Trim();
            if (!bridged.Contains(owner))
            {
                continue;
            }
            bool allVoid = !ForcesYield(hook);
            voidOnly[owner] = voidOnly.TryGetValue(owner, out var entry) ? (entry.Owner, entry.AllVoid && allVoid) : (owner, allVoid);
        }
        return voidOnly.Values
            .Where(e => e.AllVoid)
            .OrderBy(e => e.Owner, StringComparer.OrdinalIgnoreCase)
            .ThenBy(e => e.Owner, StringComparer.Ordinal)
            .Select(e => new UixHonouredHook(e.Owner, UixPatchKind.Prefix, target ?? ""))
            .ToArray();
    }

    /// <summary>
    /// The mod ids a Harmony id may belong to, most specific first: the id itself (trimmed) and, for a dotted id, its first segment
    /// (<c>komet.shaders</c> -> <c>komet.shaders</c>, <c>komet</c>). Blank: empty. Used to find the owner's mod name in the mod loader.
    /// </summary>
    public static IReadOnlyList<string> ModIdCandidates(string? owner)
    {
        if (string.IsNullOrWhiteSpace(owner))
        {
            return Array.Empty<string>();
        }
        string id = owner.Trim();
        int dot = id.IndexOf('.');
        return dot > 0 ? new[] { id, id.Substring(0, dot) } : new[] { id };
    }
}
