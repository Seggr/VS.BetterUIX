using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BetterUIX.Controls.Core;

namespace BetterUIX.Controls.Vanilla;

// Native mod-settings pages of the BetterUIX settings window (BetterMods' per-mod config tabs through its reflection-only API
// BetterMods.Api.SettingsTabsApi, contract v1): the source interface, the typed model parsed from the API's BCL dictionaries, and the
// mapping to settings pages / rows / the Save / Revert bar. Harmony-free and game-free; the mod binds the source by reflection.

/// <summary>
/// The settings-tabs source (BetterMods' <c>SettingsTabsApi</c> v1 behind a reflection adapter; a fake in tests). Main thread only. Members
/// return the API's raw payloads (BCL dictionaries / lists, see <see cref="UixModSettingsTabs"/> for the parsing); an implementation never
/// throws (failures: false / null).
/// </summary>
public interface IUixModSettingsSource
{
    /// <summary>Goes up on every list rebuild, edit, reset, save or revert (polled; there are no events).</summary>
    long Revision { get; }

    /// <summary>Starts an editing session (drops all unsaved edits).</summary>
    void BeginSession();

    /// <summary>The tabs: a list of dictionaries (<c>modId</c>, <c>title</c>, <c>guessed</c>, <c>guessNote</c>, <c>files</c>), or null.</summary>
    object? GetTabs();

    /// <summary>One config file of a tab (<see cref="UixModSettingsTabs.ParseFile"/>), or null when unknown.</summary>
    object? GetFile(string modId, int fileIndex);

    /// <summary>Sets a pending value (bool / double / int option index / string). False when rejected (the reason is the entry's error).</summary>
    bool SetValue(string modId, int fileIndex, string path, object value);

    /// <summary>Resets a value to its default (pending).</summary>
    bool ResetToDefault(string modId, int fileIndex, string path);

    /// <summary>Saves a file: a dictionary (<c>ok</c>, <c>status</c>, <c>needsConfirm</c>, <c>commentsLost</c>), or null.</summary>
    object? Save(string modId, int fileIndex, bool allowCommentLoss);

    /// <summary>Drops every pending edit of the mod.</summary>
    void Revert(string modId);
}

/// <summary>One mod's tab (<c>GetTabs</c> entry). <see cref="Files"/> is never empty.</summary>
public sealed record UixModSettingsTab(string ModId, string Title, bool Guessed, string? GuessNote, IReadOnlyList<string> Files)
{
    /// <summary>The settings page id of this tab (<see cref="UixModSettingsTabs.PageId"/>).</summary>
    public string PageId => UixModSettingsTabs.PageId(ModId);
}

/// <summary>What a mod setting edits.</summary>
public enum UixModSettingKind
{
    Switch,
    Slider,
    Number,
    Text,
    Dropdown,
    List,
    Json,
}

/// <summary>When a saved config file takes effect.</summary>
public enum UixModSettingsApplies
{
    NextWorldLoad,
    Live,
}

/// <summary>
/// One entry of a config file: a heading (<see cref="IsHeading"/>: <see cref="Title"/>, <see cref="Level"/>) or a setting. The value field
/// that matters depends on <see cref="Kind"/>: <see cref="BoolValue"/> (switch), <see cref="NumberValue"/> (slider, number),
/// <see cref="OptionIndex"/> (dropdown, -1 = none), <see cref="TextValue"/> (text, list, json: the JSON text).
/// </summary>
public sealed record UixModSettingEntry
{
    public bool IsHeading { get; init; }

    public int Level { get; init; } = 1;

    public UixModSettingKind Kind { get; init; }

    public string Path { get; init; } = "";

    public string Title { get; init; } = "";

    public string? Description { get; init; }

    public double? Min { get; init; }

    public double? Max { get; init; }

    public double? Step { get; init; }

    public bool Integer { get; init; }

    public IReadOnlyList<string>? Options { get; init; }

    public bool BoolValue { get; init; }

    public double NumberValue { get; init; }

    public int OptionIndex { get; init; } = -1;

    public string TextValue { get; init; } = "";

    public string? DefaultText { get; init; }

    public bool CanReset { get; init; }

    public bool Changed { get; init; }

    public string? Error { get; init; }
}

/// <summary>One config file of a tab (<c>GetFile</c>).</summary>
public sealed record UixModSettingsFile
{
    public string FileName { get; init; } = "";

    public bool Declared { get; init; }

    public bool ReadOnly { get; init; }

    public UixModSettingsApplies Applies { get; init; }

    public string? Error { get; init; }

    public string? Status { get; init; }

    public UixSettingsStatusKind StatusKind { get; init; }

    public bool HasChanges { get; init; }

    public IReadOnlyList<UixModSettingEntry> Entries { get; init; } = Array.Empty<UixModSettingEntry>();
}

/// <summary>A <c>Save</c> result. <see cref="NeedsConfirm"/>: nothing was written; ask, then save again allowing the comment loss.</summary>
public sealed record UixModSettingsSaveResult(bool Ok, string? Status, bool NeedsConfirm, int CommentsLost);

/// <summary>What to do after a save.</summary>
public enum UixModSettingsSaveOutcome
{
    Saved,
    Failed,

    /// <summary>Ask the user (comments would be lost), then call <c>Save</c> again with <c>allowCommentLoss</c>.</summary>
    Confirm,
}

/// <summary>Localised texts of the mod pages (defaults = English).</summary>
public sealed record UixModSettingsTexts
{
    public string Heading { get; init; } = "Mods";

    public string FileLabel { get; init; } = "File";

    public string FileDescription { get; init; } = "This mod has more than one config file.";

    /// <summary>The "(?)" hint of a guessed tab; {0} = the guess note (or empty).</summary>
    public string GuessedHint { get; init; } = "(?) BetterMods guessed which mod these settings belong to. {0}";

    public string ReadOnly { get; init; } = "This file is read-only here (for example a server's config in multiplayer).";

    public string NoFile { get; init; } = "This config file could not be read.";

    public string AppliesNextWorldLoad { get; init; } = "Applies on the next world load";

    public string AppliesLive { get; init; } = "Applies at once";

    public string Save { get; init; } = "Save";

    public string Revert { get; init; } = "Revert";

    public string Reset { get; init; } = "Reset to the default";

    /// <summary>Reset tooltip with the default value; {0} = the default text.</summary>
    public string ResetTo { get; init; } = "Reset to the default ({0})";

    /// <summary>Appended to a changed (unsaved) setting's label.</summary>
    public string ChangedMarker { get; init; } = " •";

    public string Saved { get; init; } = "Saved.";

    public string SaveFailed { get; init; } = "Saving failed.";

    /// <summary>Status line while a setting has an error (Save disabled).</summary>
    public string FixErrors { get; init; } = "Fix the errors to save";

    /// <summary>The error of a rejected typed value when BetterMods gives none.</summary>
    public string Rejected { get; init; } = "This value was not accepted.";

    /// <summary>Revert on a mod with several files: title, body ({0} = the mod), confirm button.</summary>
    public string RevertAllTitle { get; init; } = "Discard changes?";

    public string RevertAllBody { get; init; } = "Discard unsaved changes in all files of {0}?";

    public string Discard { get; init; } = "Discard";

    /// <summary>Back / the classic hand-off with unsaved mod settings: title and body.</summary>
    public string LeaveTitle { get; init; } = "Unsaved mod settings";

    public string LeaveBody { get; init; } = "You have unsaved mod settings. Discard them?";
}

/// <summary>What the mod pages' controls call back into (the window binds them to the source and rebuilds).</summary>
public sealed record UixModSettingsActions
{
    /// <summary>The File dropdown: (mod id, file index).</summary>
    public Action<string, int>? SelectFile { get; init; }

    /// <summary>A value edit: (mod id, file index, path, value).</summary>
    public Action<string, int, string, object>? SetValue { get; init; }

    /// <summary>A reset button: (mod id, file index, path).</summary>
    public Action<string, int, string>? Reset { get; init; }

    /// <summary>Save: (mod id, file index).</summary>
    public Action<string, int>? Save { get; init; }

    /// <summary>Revert: (mod id).</summary>
    public Action<string>? Revert { get; init; }
}

/// <summary>
/// Parsing and mapping of the native mod-settings pages. Parsing is lenient: a missing or wrong-typed field takes its default, a bad entry
/// (no mod id, no files, no path, unknown kind, missing value) is skipped; nothing throws. Numbers may come as any numeric type.
/// </summary>
public static class UixModSettingsTabs
{
    /// <summary>Page id prefix of a mod page: <c>mod:&lt;modId&gt;</c>.</summary>
    public const string PagePrefix = "mod:";

    /// <summary>The page id of the "Mods" nav heading.</summary>
    public const string HeadingPageId = "mods-heading";

    /// <summary>Composer base name of a mod page (gets the host's suffix); not one the escape menu treats as a vanilla page.</summary>
    public const string DialogName = "gamesettings-betteruix-mod";

    /// <summary>The API version this mapping understands (<c>SettingsTabsApi.Version</c>).</summary>
    public const int ApiVersion = 1;

    public static string PageId(string modId) => PagePrefix + (modId ?? "");

    /// <summary>Whether <paramref name="pageId"/> is a mod page, with its mod id.</summary>
    public static bool IsModPage(string? pageId, out string modId)
    {
        if (pageId is not null && pageId.StartsWith(PagePrefix, StringComparison.Ordinal) && pageId.Length > PagePrefix.Length)
        {
            modId = pageId[PagePrefix.Length..];
            return true;
        }
        modId = "";
        return false;
    }

    // ---------- Parsing ----------

    /// <summary>
    /// The tabs of a <c>GetTabs</c> payload in the given order: entries without a mod id or without any file name are skipped, a repeated
    /// mod id (case-insensitive) keeps the first; a blank title falls back to the mod id; blank file names are dropped.
    /// </summary>
    public static IReadOnlyList<UixModSettingsTab> ParseTabs(object? payload)
    {
        var tabs = new List<UixModSettingsTab>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (object? item in Items(payload))
        {
            if (Dict(item) is not { } d || Str(d, "modId") is not { } modId || string.IsNullOrWhiteSpace(modId))
            {
                continue;
            }
            modId = modId.Trim();
            string[] files = Strings(d, "files")?.Where(f => !string.IsNullOrWhiteSpace(f)).ToArray() ?? Array.Empty<string>();
            if (files.Length == 0 || !seen.Add(modId))
            {
                continue;
            }
            string title = Str(d, "title") is { } t && !string.IsNullOrWhiteSpace(t) ? t.Trim() : modId;
            string? note = Str(d, "guessNote") is { } n && !string.IsNullOrWhiteSpace(n) ? n.Trim() : null;
            tabs.Add(new UixModSettingsTab(modId, title, Bool(d, "guessed"), note, files));
        }
        return tabs;
    }

    /// <summary>A <c>GetFile</c> payload, or null when it is not a dictionary.</summary>
    public static UixModSettingsFile? ParseFile(object? payload)
    {
        if (Dict(payload) is not { } d)
        {
            return null;
        }
        var entries = new List<UixModSettingEntry>();
        foreach (object? item in Items(Get(d, "entries")))
        {
            if (ParseEntry(item) is { } entry)
            {
                entries.Add(entry);
            }
        }
        return new UixModSettingsFile
        {
            FileName = Str(d, "fileName") ?? "",
            Declared = Bool(d, "declared"),
            ReadOnly = Bool(d, "readOnly"),
            Applies = string.Equals(Str(d, "applies"), "live", StringComparison.OrdinalIgnoreCase) ? UixModSettingsApplies.Live : UixModSettingsApplies.NextWorldLoad,
            Error = Blank(Str(d, "error")),
            Status = Blank(Str(d, "status")),
            StatusKind = ParseStatusKind(Str(d, "statusKind")),
            HasChanges = Bool(d, "hasChanges"),
            Entries = entries,
        };
    }

    /// <summary>One <c>entries</c> item, or null when it is not usable (see the class remarks).</summary>
    public static UixModSettingEntry? ParseEntry(object? item)
    {
        if (Dict(item) is not { } d || Str(d, "kind") is not { } kind)
        {
            return null;
        }
        if (string.Equals(kind.Trim(), "heading", StringComparison.OrdinalIgnoreCase))
        {
            string? title = Blank(Str(d, "title"));
            return title is null ? null : new UixModSettingEntry { IsHeading = true, Title = title, Level = Math.Max(1, Int(d, "level") ?? 1) };
        }
        if (!TryKind(kind, out UixModSettingKind k) || Blank(Str(d, "path")) is not { } path)
        {
            return null;
        }
        var entry = new UixModSettingEntry
        {
            Kind = k,
            Path = path,
            Title = Blank(Str(d, "title")) ?? path,
            Description = Blank(Str(d, "description")),
            Min = Num(d, "min"),
            Max = Num(d, "max"),
            Step = Num(d, "step") is { } step && step > 0 ? step : null,
            Integer = Bool(d, "integer"),
            DefaultText = Str(d, "defaultText"),
            CanReset = Bool(d, "canReset"),
            Changed = Bool(d, "changed"),
            Error = Blank(Str(d, "error")),
        };
        object? value = Get(d, "value");
        switch (k)
        {
            case UixModSettingKind.Switch:
                return value is bool b ? entry with { BoolValue = b } : null;
            case UixModSettingKind.Slider:
            case UixModSettingKind.Number:
                if (Number(value) is not { } number)
                {
                    return null;
                }
                // A slider needs a finite range; without one it is a number field.
                bool range = entry.Min is { } min && entry.Max is { } max && max > min;
                return entry with { Kind = k == UixModSettingKind.Slider && !range ? UixModSettingKind.Number : k, NumberValue = number };
            case UixModSettingKind.Dropdown:
                IReadOnlyList<string>? options = Strings(d, "options", keepBlank: true);
                if (options is null || options.Count == 0 || Number(value) is not { } index || index != Math.Floor(index))
                {
                    return null;
                }
                return entry with { Options = options, OptionIndex = OptionIndexFor(index, options) };
            default:
                return value is null || value is string ? entry with { TextValue = value as string ?? "" } : null;
        }
    }

    /// <summary>The label suffix BetterMods appends to the extra last option when the file's value is none of the listed choices.</summary>
    public const string NotListedSuffix = "(not a listed choice)";

    /// <summary>
    /// The option to select for the API's <paramref name="index"/>: in range = that option; -1 (or out of range) = the extra last option when
    /// BetterMods appended one (its label ends with <see cref="NotListedSuffix"/>, case-insensitive), else -1 (none).
    /// </summary>
    public static int OptionIndexFor(double index, IReadOnlyList<string> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (index >= 0 && index < options.Count)
        {
            return (int)index;
        }
        return options.Count > 0 && options[^1].TrimEnd().EndsWith(NotListedSuffix, StringComparison.OrdinalIgnoreCase) ? options.Count - 1 : -1;
    }

    /// <summary>
    /// <paramref name="template"/> formatted with <paramref name="arg"/>; a translation with a broken placeholder (<see cref="FormatException"/>)
    /// falls back to the English <paramref name="fallback"/> (and to the bare argument if even that fails). Never throws.
    /// </summary>
    public static string FormatSafe(string? template, string fallback, object? arg)
    {
        foreach (string? t in new[] { template, fallback })
        {
            if (t is null)
            {
                continue;
            }
            try
            {
                return string.Format(CultureInfo.InvariantCulture, t, arg ?? "");
            }
            catch (FormatException)
            {
                // Next candidate.
            }
        }
        return arg?.ToString() ?? "";
    }

    /// <summary>
    /// The tone of a save result's status: saved = ok; asked to confirm = info; failed with nothing pending (<paramref name="hadChanges"/>
    /// false, e.g. "No changes to save.") = info; any other failure = error.
    /// </summary>
    public static UixSettingsStatusKind SaveStatusKind(UixModSettingsSaveResult result, bool hadChanges)
    {
        ArgumentNullException.ThrowIfNull(result);
        return Outcome(result) switch
        {
            UixModSettingsSaveOutcome.Saved => UixSettingsStatusKind.Ok,
            UixModSettingsSaveOutcome.Confirm => UixSettingsStatusKind.Info,
            _ => hadChanges ? UixSettingsStatusKind.Error : UixSettingsStatusKind.Info,
        };
    }

    /// <summary>Whether any of <paramref name="files"/> (null = unreadable, ignored) has pending changes.</summary>
    public static bool AnyPending(IEnumerable<UixModSettingsFile?> files)
        => files?.Any(f => f is { HasChanges: true }) ?? false;

    /// <summary>Whether a file has a setting with an error (Save is then disabled: "Fix the errors to save").</summary>
    public static bool HasErrors(UixModSettingsFile? file) => file?.Entries.Any(e => !e.IsHeading && e.Error is not null) ?? false;

    /// <summary>
    /// <paramref name="file"/> with the setting at <paramref name="path"/> showing <paramref name="value"/> (this window's own accepted write,
    /// before the debounced re-read): bool = switch, double / float / int on a slider or number = number, int on a dropdown = option, string =
    /// text; marked changed, its error cleared, the file marked as having changes. An unknown path or a value of the wrong type: unchanged.
    /// </summary>
    public static UixModSettingsFile WithValue(UixModSettingsFile file, string path, object? value)
    {
        ArgumentNullException.ThrowIfNull(file);
        bool hit = false;
        UixModSettingEntry[] entries = file.Entries.Select(e =>
        {
            if (e.IsHeading || e.Path != path)
            {
                return e;
            }
            UixModSettingEntry? patched = e.Kind switch
            {
                UixModSettingKind.Switch when value is bool b => e with { BoolValue = b },
                UixModSettingKind.Slider or UixModSettingKind.Number when Number(value) is { } n => e with { NumberValue = n },
                UixModSettingKind.Dropdown when value is int i => e with { OptionIndex = i },
                UixModSettingKind.Text or UixModSettingKind.List or UixModSettingKind.Json when value is string s => e with { TextValue = s },
                _ => null,
            };
            if (patched is null)
            {
                return e;
            }
            hit = true;
            return patched with { Changed = true, Error = null };
        }).ToArray();
        return hit ? file with { Entries = entries, HasChanges = true, Status = null } : file;
    }

    /// <summary>
    /// <paramref name="file"/> with rejected typed values kept visible: each path in <paramref name="rejected"/> (text, list, json) shows the
    /// typed text with the file's error for it, else the rejection's error, else <paramref name="fallbackError"/>; marked changed.
    /// </summary>
    public static UixModSettingsFile WithRejected(UixModSettingsFile file, IReadOnlyDictionary<string, (string Text, string? Error)> rejected,
        string fallbackError)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (rejected is null || rejected.Count == 0)
        {
            return file;
        }
        UixModSettingEntry[] entries = file.Entries.Select(e =>
            !e.IsHeading && rejected.TryGetValue(e.Path, out var r)
                && e.Kind is UixModSettingKind.Text or UixModSettingKind.List or UixModSettingKind.Json
                ? e with { TextValue = r.Text, Error = e.Error ?? r.Error ?? fallbackError, Changed = true }
                : e).ToArray();
        return file with { Entries = entries };
    }

    /// <summary>The row id of a mod setting (its control key is <see cref="UixSettingsKeys.Control"/> of it).</summary>
    public static string RowId(string modId, int fileIndex, string path)
        => "mod-" + modId + "-" + fileIndex.ToString(CultureInfo.InvariantCulture) + "-" + path;

    /// <summary>A <c>Save</c> payload; null or not a dictionary = a failed save with no status.</summary>
    public static UixModSettingsSaveResult ParseSaveResult(object? payload)
    {
        if (Dict(payload) is not { } d)
        {
            return new UixModSettingsSaveResult(false, null, false, 0);
        }
        return new UixModSettingsSaveResult(Bool(d, "ok"), Blank(Str(d, "status")), Bool(d, "needsConfirm"), Math.Max(0, Int(d, "commentsLost") ?? 0));
    }

    /// <summary>Confirm when asked (even if <c>ok</c> is set: nothing was written), else saved / failed by <c>ok</c>.</summary>
    public static UixModSettingsSaveOutcome Outcome(UixModSettingsSaveResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.NeedsConfirm ? UixModSettingsSaveOutcome.Confirm : result.Ok ? UixModSettingsSaveOutcome.Saved : UixModSettingsSaveOutcome.Failed;
    }

    /// <summary><c>info</c> / <c>ok</c> / <c>warning</c> / <c>error</c> (case-insensitive); anything else = info.</summary>
    public static UixSettingsStatusKind ParseStatusKind(string? kind) => kind?.Trim().ToLowerInvariant() switch
    {
        "ok" => UixSettingsStatusKind.Ok,
        "warning" => UixSettingsStatusKind.Warning,
        "error" => UixSettingsStatusKind.Error,
        _ => UixSettingsStatusKind.Info,
    };

    /// <summary>The kind named <paramref name="kind"/> (case-insensitive: switch, slider, number, text, dropdown, list, json).</summary>
    public static bool TryKind(string? kind, out UixModSettingKind result)
    {
        switch (kind?.Trim().ToLowerInvariant())
        {
            case "switch": result = UixModSettingKind.Switch; return true;
            case "slider": result = UixModSettingKind.Slider; return true;
            case "number": result = UixModSettingKind.Number; return true;
            case "text": result = UixModSettingKind.Text; return true;
            case "dropdown": result = UixModSettingKind.Dropdown; return true;
            case "list": result = UixModSettingKind.List; return true;
            case "json": result = UixModSettingKind.Json; return true;
            default: result = default; return false;
        }
    }

    // ---------- Mapping ----------

    /// <summary>
    /// The page list: <paramref name="basePages"/>, then (when there are <paramref name="modPages"/> or a <paramref name="handOff"/> page) the
    /// non-clickable "Mods" heading, the mod pages in order and the hand-off page last.
    /// </summary>
    public static IReadOnlyList<UixSettingPage> NavPages(IReadOnlyList<UixSettingPage> basePages, IReadOnlyList<UixSettingPage> modPages,
        UixSettingPage? handOff, string headingTitle)
    {
        ArgumentNullException.ThrowIfNull(basePages);
        var pages = new List<UixSettingPage>(basePages);
        modPages ??= Array.Empty<UixSettingPage>();
        if (modPages.Count == 0 && handOff is null)
        {
            return pages;
        }
        pages.Add(Heading(headingTitle));
        pages.AddRange(modPages);
        if (handOff is not null)
        {
            pages.Add(handOff);
        }
        return pages;
    }

    /// <summary>The "Mods" heading page (<see cref="UixSettingPage.IsHeading"/>).</summary>
    public static UixSettingPage Heading(string title)
        => new(HeadingPageId, string.IsNullOrWhiteSpace(title) ? "Mods" : title, UixIcon.Layers, DialogName, Array.Empty<UixSettingSection>())
        {
            IsHeading = true,
        };

    /// <summary>
    /// A mod's nav-only page (every tab but the one shown): title and id only, no rows and no bar, so building the page list never reads a
    /// config file. Selecting it rebuilds the window with the full <see cref="Page"/>.
    /// </summary>
    public static UixSettingPage NavPage(UixModSettingsTab tab)
    {
        ArgumentNullException.ThrowIfNull(tab);
        return new UixSettingPage(tab.PageId, tab.Title, UixIcon.Settings, DialogName, Array.Empty<UixSettingSection>());
    }

    /// <summary>The file index to show: <paramref name="wanted"/> clamped to the tab's files (0 when out of range).</summary>
    public static int FileIndex(UixModSettingsTab tab, int wanted)
    {
        ArgumentNullException.ThrowIfNull(tab);
        return wanted >= 0 && wanted < tab.Files.Count ? wanted : 0;
    }

    /// <summary>
    /// A mod's page: a first untitled section with the File dropdown (more than one file), the "(?)" hint (guessed tab), the read-only note
    /// and the file error; then the file's settings, a new section at every heading. A missing file shows the "could not be read" note. The
    /// Save / Revert bar: <see cref="Bar"/>.
    /// </summary>
    public static UixSettingPage Page(UixModSettingsTab tab, int fileIndex, UixModSettingsFile? file, UixModSettingsTexts? texts = null,
        UixModSettingsActions? actions = null)
    {
        ArgumentNullException.ThrowIfNull(tab);
        texts ??= new UixModSettingsTexts();
        actions ??= new UixModSettingsActions();
        fileIndex = FileIndex(tab, fileIndex);
        string modId = tab.ModId;
        string idBase = "mod-" + modId + "-" + fileIndex.ToString(CultureInfo.InvariantCulture) + "-";
        var top = new List<UixSettingRow>();
        if (tab.Files.Count > 1)
        {
            int chosen = fileIndex;
            top.Add(new UixSettingRow
            {
                Id = idBase + "file",
                Kind = UixSettingKind.Select,
                Label = texts.FileLabel,
                Description = texts.FileDescription,
                Options = tab.Files,
                Int = new UixSettingValue<int>(() => chosen, i => actions.SelectFile?.Invoke(modId, i)),
                RebuildsPage = true,
                Keywords = new[] { "file", "config" },
            });
        }
        if (tab.Guessed)
        {
            top.Add(Note(idBase + "guessed", FormatSafe(texts.GuessedHint, new UixModSettingsTexts().GuessedHint, tab.GuessNote).Trim(), false));
        }
        if (file is null)
        {
            top.Add(Note(idBase + "nofile", texts.NoFile, true));
        }
        else
        {
            if (file.ReadOnly)
            {
                top.Add(Note(idBase + "readonly", texts.ReadOnly, false));
            }
            if (file.Error is { } error)
            {
                top.Add(Note(idBase + "error", error, true));
            }
        }

        var sections = new List<UixSettingSection>();
        if (top.Count > 0)
        {
            sections.Add(new UixSettingSection("", top));
        }
        if (file is not null)
        {
            string sectionTitle = "";
            var rows = new List<UixSettingRow>();
            foreach (UixModSettingEntry entry in file.Entries)
            {
                if (entry.IsHeading)
                {
                    if (rows.Count > 0)
                    {
                        sections.Add(new UixSettingSection(sectionTitle, rows));
                    }
                    sectionTitle = entry.Title;
                    rows = new List<UixSettingRow>();
                    continue;
                }
                rows.Add(Row(modId, fileIndex, idBase, entry, file.ReadOnly, texts, actions));
            }
            if (rows.Count > 0)
            {
                sections.Add(new UixSettingSection(sectionTitle, rows));
            }
        }
        return new UixSettingPage(tab.PageId, tab.Title, UixIcon.Settings, DialogName, sections)
        {
            ActionBar = Bar(file, texts, () => actions.Save?.Invoke(modId, fileIndex), () => actions.Revert?.Invoke(modId)),
        };
    }

    /// <summary>
    /// The Save / Revert bar of a file: Save and Revert enabled only with pending changes on a writable file; the status line = the file's
    /// status (else its error, as an error), then when saved values apply. No file: both disabled, the "could not be read" status.
    /// </summary>
    public static UixSettingsActionBar Bar(UixModSettingsFile? file, UixModSettingsTexts? texts = null, Action? onSave = null, Action? onRevert = null)
    {
        texts ??= new UixModSettingsTexts();
        if (file is null)
        {
            return new UixSettingsActionBar
            {
                Status = texts.NoFile, StatusKind = UixSettingsStatusKind.Error, SaveText = texts.Save, RevertText = texts.Revert,
                OnSave = onSave, OnRevert = onRevert,
            };
        }
        // A setting with an error (a rejected typed value): Save would write the last accepted value, so it waits until the errors are fixed.
        bool errors = HasErrors(file);
        bool pending = (file.HasChanges || errors) && !file.ReadOnly;
        (string? status, UixSettingsStatusKind kind) = errors && !file.ReadOnly ? (texts.FixErrors, UixSettingsStatusKind.Error)
            : file.Status is not null ? (file.Status, file.StatusKind)
            : file.Error is not null ? (file.Error, UixSettingsStatusKind.Error) : ((string?)null, UixSettingsStatusKind.Info);
        return new UixSettingsActionBar
        {
            SaveEnabled = pending && !errors,
            RevertEnabled = pending,
            Status = status,
            StatusKind = kind,
            AppliesText = file.Applies == UixModSettingsApplies.Live ? texts.AppliesLive : texts.AppliesNextWorldLoad,
            SaveText = texts.Save,
            RevertText = texts.Revert,
            OnSave = onSave,
            OnRevert = onRevert,
        };
    }

    /// <summary>
    /// A setting's row: switch → switch, slider → fractional slider (written when the drag ends), number → number field, text → text field,
    /// dropdown → select, list / json → multi-line field. The error replaces the description (danger tone); a changed value gets
    /// <see cref="UixModSettingsTexts.ChangedMarker"/>; <see cref="UixModSettingEntry.CanReset"/> adds the reset button; a read-only file
    /// disables every control. Switch, slider, dropdown and reset rebuild the page; typed values do not (the field keeps its focus).
    /// </summary>
    public static UixSettingRow Row(string modId, int fileIndex, string idBase, UixModSettingEntry entry, bool readOnly, UixModSettingsTexts? texts = null,
        UixModSettingsActions? actions = null)
    {
        ArgumentNullException.ThrowIfNull(entry);
        texts ??= new UixModSettingsTexts();
        actions ??= new UixModSettingsActions();
        string path = entry.Path;
        void Set(object value) => actions.SetValue?.Invoke(modId, fileIndex, path, value);

        UixSettingRow Make(UixSettingKind kind, bool rebuilds, UixSettingValue<bool>? b = null, UixSettingValue<int>? i = null,
            UixSettingValue<double>? n = null, UixNumberSpec? spec = null, UixSettingValue<string>? t = null, IReadOnlyList<string>? options = null)
            => new()
            {
                Id = idBase + path,
                Kind = kind,
                Label = entry.Title + (entry.Changed ? texts.ChangedMarker : ""),
                Description = entry.Error ?? entry.Description,
                DescriptionIsError = entry.Error is not null,
                Keywords = new[] { path, modId },
                IsEnabled = readOnly ? () => false : null,
                RebuildsPage = rebuilds,
                OnReset = entry.CanReset && !readOnly ? () => actions.Reset?.Invoke(modId, fileIndex, path) : null,
                ResetTooltip = string.IsNullOrEmpty(entry.DefaultText) ? texts.Reset
                    : FormatSafe(texts.ResetTo, new UixModSettingsTexts().ResetTo, entry.DefaultText),
                Bool = b,
                Int = i,
                Number = n,
                NumberSpec = spec,
                Text = t,
                Options = options,
            };

        switch (entry.Kind)
        {
            case UixModSettingKind.Switch:
            {
                bool on = entry.BoolValue;
                return Make(UixSettingKind.Switch, true, b: new UixSettingValue<bool>(() => on, v => Set(v)));
            }
            case UixModSettingKind.Slider:
            {
                double min = entry.Min ?? 0d;
                double max = entry.Max ?? 1d;
                double step = entry.Step ?? (entry.Integer ? 1d : (max - min) / 100d);
                var spec = new UixNumberSpec(min, max, step, entry.Integer, CommitOnRelease: true);
                double value = spec.Normalize(entry.NumberValue);
                return Make(UixSettingKind.Slider, true, n: new UixSettingValue<double>(() => value, v => Set(spec.Normalize(v))), spec: spec);
            }
            case UixModSettingKind.Number:
            {
                var spec = new UixNumberSpec(entry.Min ?? double.NegativeInfinity, entry.Max ?? double.PositiveInfinity,
                    entry.Step ?? (entry.Integer ? 1d : 0.1d), entry.Integer);
                // Typed values do not rebuild: the getter follows the last write, so a later Sync never puts back the value from the build.
                double value = entry.NumberValue;
                return Make(UixSettingKind.Number, false, n: new UixSettingValue<double>(() => value, v =>
                {
                    value = spec.Normalize(v);
                    Set(value);
                }), spec: spec);
            }
            case UixModSettingKind.Dropdown:
            {
                int index = entry.OptionIndex;
                return Make(UixSettingKind.Select, true, i: new UixSettingValue<int>(() => index, v => Set(v)),
                    options: entry.Options ?? Array.Empty<string>());
            }
            case UixModSettingKind.List:
            case UixModSettingKind.Json:
            {
                string text = entry.TextValue;
                return Make(UixSettingKind.MultiLine, false, t: new UixSettingValue<string>(() => text, v =>
                {
                    text = v ?? "";
                    Set(text);
                }));
            }
            default:
            {
                string text = entry.TextValue;
                return Make(UixSettingKind.Text, false, t: new UixSettingValue<string>(() => text, v =>
                {
                    text = v ?? "";
                    Set(text);
                }));
            }
        }
    }

    private static UixSettingRow Note(string id, string text, bool error) => new()
    {
        Id = id,
        Kind = UixSettingKind.Info,
        Label = text,
        DescriptionIsError = error,
    };

    // ---------- Lenient readers ----------

    private static object? Get(IReadOnlyDictionary<string, object?> d, string key) => d.TryGetValue(key, out object? v) ? v : null;

    private static string? Str(IReadOnlyDictionary<string, object?> d, string key) => Get(d, key) as string;

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static bool Bool(IReadOnlyDictionary<string, object?> d, string key) => Get(d, key) is true;

    private static double? Num(IReadOnlyDictionary<string, object?> d, string key) => Number(Get(d, key));

    private static int? Int(IReadOnlyDictionary<string, object?> d, string key)
        => Number(Get(d, key)) is { } n && n == Math.Floor(n) && n >= int.MinValue && n <= int.MaxValue ? (int)n : null;

    /// <summary>A finite number from any numeric type (not bool / string), else null.</summary>
    public static double? Number(object? value)
    {
        double? n = value switch
        {
            double v => v,
            float v => v,
            int v => v,
            long v => v,
            short v => v,
            byte v => v,
            sbyte v => v,
            ushort v => v,
            uint v => v,
            ulong v => v,
            decimal v => (double)v,
            _ => null,
        };
        return n is { } x && double.IsFinite(x) ? x : null;
    }

    /// <summary>The items of a list payload (any non-string enumerable), else none.</summary>
    private static IEnumerable<object?> Items(object? payload)
    {
        if (payload is null || payload is string || payload is not IEnumerable list)
        {
            yield break;
        }
        foreach (object? item in list)
        {
            yield return item;
        }
    }

    /// <summary>A string list (string[] / any enumerable of strings; non-strings skipped, or kept as "" with <paramref name="keepBlank"/>).</summary>
    private static IReadOnlyList<string>? Strings(IReadOnlyDictionary<string, object?> d, string key, bool keepBlank = false)
    {
        object? value = Get(d, key);
        if (value is null || value is string || value is not IEnumerable)
        {
            return null;
        }
        var list = new List<string>();
        foreach (object? item in Items(value))
        {
            if (item is string s)
            {
                list.Add(s);
            }
            else if (keepBlank)
            {
                list.Add("");
            }
        }
        return list;
    }

    /// <summary>A string-keyed dictionary view of <paramref name="value"/> (generic read-only / mutable or non-generic), else null.</summary>
    private static IReadOnlyDictionary<string, object?>? Dict(object? value)
    {
        switch (value)
        {
            case IReadOnlyDictionary<string, object?> ro:
                return ro;
            case IDictionary<string, object?> rw:
                return new Dictionary<string, object?>(rw, StringComparer.Ordinal);
            case IDictionary plain:
                var copy = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (DictionaryEntry e in plain)
                {
                    if (e.Key is string k)
                    {
                        copy[k] = e.Value;
                    }
                }
                return copy;
            default:
                return null;
        }
    }
}

/// <summary>
/// What the window reads from the source per build (performance): the tab list once per <c>Revision</c>, and ONE config file, the shown
/// page's, again only when the revision, the mod or the file index changed. Every other mod page is nav-only
/// (<see cref="UixModSettingsTabs.NavPage"/>), so a rebuild (search keystroke, theme, own edit) never loads every mod's file. Pure: the
/// source calls are passed in (counted by tests).
/// </summary>
public sealed class UixModSettingsCache
{
    private long? tabsRevision;
    private IReadOnlyList<UixModSettingsTab> tabs = Array.Empty<UixModSettingsTab>();
    private (string ModId, int File, long Revision)? fileKey;
    private UixModSettingsFile? file;

    /// <summary>Whether the tab list must be read again (none cached, or cached for another revision).</summary>
    public static bool NeedsTabs(long? cachedRevision, long revision) => cachedRevision != revision;

    /// <summary>Whether a file must be read again: none cached, or cached for another mod (case-insensitive), file index or revision.</summary>
    public static bool NeedsFile((string ModId, int File, long Revision)? cached, string modId, int fileIndex, long revision)
        => cached is not { } c || c.Revision != revision || c.File != fileIndex || !string.Equals(c.ModId, modId, StringComparison.OrdinalIgnoreCase);

    /// <summary>The tabs for <paramref name="revision"/>: cached, else <paramref name="getTabs"/> parsed (<see cref="UixModSettingsTabs.ParseTabs"/>).</summary>
    public IReadOnlyList<UixModSettingsTab> Tabs(long revision, Func<object?> getTabs)
    {
        ArgumentNullException.ThrowIfNull(getTabs);
        if (NeedsTabs(tabsRevision, revision))
        {
            tabs = UixModSettingsTabs.ParseTabs(getTabs());
            tabsRevision = revision;
        }
        return tabs;
    }

    /// <summary>The file for (mod, index, revision): cached, else <paramref name="getFile"/> parsed (<see cref="UixModSettingsTabs.ParseFile"/>; null cached too).</summary>
    public UixModSettingsFile? File(string modId, int fileIndex, long revision, Func<object?> getFile)
    {
        ArgumentNullException.ThrowIfNull(getFile);
        if (NeedsFile(fileKey, modId ?? "", fileIndex, revision))
        {
            file = UixModSettingsTabs.ParseFile(getFile());
            fileKey = (modId ?? "", fileIndex, revision);
        }
        return file;
    }

    private long? reloadDueMs;

    /// <summary>Default debounce of the re-read after this window's own typed writes (ms).</summary>
    public const long OwnWriteDebounceMs = 250;

    /// <summary>Whether a debounced re-read is due: one is scheduled and <paramref name="nowMs"/> reached it.</summary>
    public static bool DebounceDue(long? dueMs, long nowMs) => dueMs is { } due && nowMs >= due;

    /// <summary>When the debounced re-read is due (null = none scheduled).</summary>
    public long? ReloadDueMs => reloadDueMs;

    /// <summary>The cached file (null = none or unreadable).</summary>
    public UixModSettingsFile? Cached => file;

    /// <summary>
    /// This window's own write moved the source to <paramref name="revision"/>: the cached tabs and file are re-keyed to it (no re-read: the
    /// write changed only one value, patched in with <see cref="Patch"/>), and a re-read of the file is scheduled <paramref name="debounceMs"/>
    /// after <paramref name="nowMs"/> (each further write pushes it back), so typing reads the file at most once per pause.
    /// </summary>
    public void OwnWrite(long revision, long nowMs, long debounceMs = OwnWriteDebounceMs)
    {
        if (tabsRevision is not null)
        {
            tabsRevision = revision;
        }
        if (fileKey is { } key)
        {
            fileKey = (key.ModId, key.File, revision);
        }
        reloadDueMs = nowMs + Math.Max(0, debounceMs);
    }

    /// <summary>Applies <paramref name="change"/> to the cached file (when there is one).</summary>
    public void Patch(Func<UixModSettingsFile, UixModSettingsFile> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (file is not null)
        {
            file = change(file);
        }
    }

    /// <summary>Drops the cached file (the next <see cref="File"/> reads it) and any scheduled re-read.</summary>
    public void InvalidateFile()
    {
        fileKey = null;
        file = null;
        reloadDueMs = null;
    }

    /// <summary>
    /// The scheduled re-read when it is due at <paramref name="nowMs"/>: <paramref name="getFile"/> parsed for the cached key (true), else
    /// nothing (false). The schedule is cleared either way once due.
    /// </summary>
    public bool ReloadIfDue(long nowMs, Func<string, int, object?> getFile)
    {
        ArgumentNullException.ThrowIfNull(getFile);
        if (!DebounceDue(reloadDueMs, nowMs))
        {
            return false;
        }
        reloadDueMs = null;
        if (fileKey is not { } key)
        {
            return false;
        }
        file = UixModSettingsTabs.ParseFile(getFile(key.ModId, key.File));
        return true;
    }

    /// <summary>Forgets everything (a new session).</summary>
    public void Clear()
    {
        tabsRevision = null;
        tabs = Array.Empty<UixModSettingsTab>();
        fileKey = null;
        file = null;
        reloadDueMs = null;
    }
}
