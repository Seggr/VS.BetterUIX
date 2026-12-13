using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// The settings window's native mod-settings pages (one <see cref="UixSettingsWindow"/> each; in game and on the main menu): BetterMods'
/// per-mod config tabs read through <see cref="BetterModsSettingsApi"/> and mapped by <see cref="UixModSettingsTabs"/> to pages under a "Mods"
/// heading. Edits stay pending in BetterMods' session until Save; <see cref="UixModSettingsTabs.Bar"/> drives the Save / Revert bar. The
/// window polls <see cref="Poll"/> every frame: BetterMods' <c>Revision</c> moved by something other than this window's own calls (which are
/// acknowledged right away) rebuilds the window. Switched on by <see cref="UixVanillaUiConfig.SettingsNativeModTabs"/>; without the API (or
/// after it failed) <see cref="Active"/> is false and BetterMods stays on the "Mod settings" hand-off page (<see cref="ModSettingsLink"/>).
/// </summary>
internal sealed class ModSettingsBridge
{
    private readonly UixSettingsWindow window;
    private readonly Dictionary<string, int> fileIndex = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (string Status, UixSettingsStatusKind Kind)> lastSave = new(StringComparer.OrdinalIgnoreCase);
    private readonly UixModSettingsCache cache = new();
    private long seenRevision = long.MinValue;
    private bool builtActive;
    private (string ModId, int File, string Path)? lastTyped;
    private readonly Dictionary<(string ModId, int File), Dictionary<string, (string Text, string? Error)>> rejected = new();
    private readonly HashSet<(string ModId, int File)> edited = new();
    private (string ModId, int File)? shown;
    private string? lastPath;

    public ModSettingsBridge(UixSettingsWindow window)
    {
        this.window = window;
    }

    private IGameSettingsHandler Handler => window.Handler;

    /// <summary>Whether the native pages are switched on for <paramref name="handler"/>'s side (in game: the host's config; main menu: the menu's).</summary>
    public static bool Enabled(IGameSettingsHandler handler) => handler.IsIngame ? EnabledInGame() : EnabledOnMainMenu();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool EnabledInGame() => VanillaUiHost.Current is { Config.SettingsNativeModTabs: true };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool EnabledOnMainMenu() => MainMenuHost.Config.SettingsNativeModTabs;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ILogger? Logger(IGameSettingsHandler handler) => handler.IsIngame ? VanillaUiHost.Current?.Logger : MainMenuHost.Logger;

    /// <summary>The bound API when the bridge is switched on and BetterMods publishes it (else null: the hand-off page lists BetterMods). Never throws.</summary>
    public static IUixModSettingsSource? Source(IGameSettingsHandler handler)
    {
        try
        {
            return Enabled(handler) ? BetterModsSettingsApi.Get(Logger(handler)) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Whether BetterMods' tabs are native pages for <paramref name="handler"/> (BetterMods then counts as bridged, not as a hand-off source).</summary>
    public static bool Active(IGameSettingsHandler handler) => Source(handler) is not null;

    /// <summary>The window opened: a new BetterMods session (unsaved edits dropped), files back to the first, statuses cleared.</summary>
    public void Begin()
    {
        fileIndex.Clear();
        lastSave.Clear();
        lastTyped = null;
        lastPath = null;
        shown = null;
        rejected.Clear();
        edited.Clear();
        cache.Clear();
        if (Source(Handler) is { } source)
        {
            source.BeginSession();
            seenRevision = source.Revision;
        }
    }

    /// <summary>
    /// Every frame: true once when the window should rebuild: BetterMods' revision moved without this window's doing, or the bridge
    /// went away (failed / switched off) while its pages were built.
    /// </summary>
    public bool Poll()
    {
        IUixModSettingsSource? source = builtActive ? Source(Handler) : null;
        if (builtActive && source is null)
        {
            builtActive = false;
            return true;
        }
        if (source is null)
        {
            return false;
        }
        long revision = source.Revision;
        if (revision == seenRevision)
        {
            return false;
        }
        seenRevision = revision;
        return true;
    }

    /// <summary>
    /// The mod pages in BetterMods' tab order (empty when the bridge is not active or BetterMods has no tabs). Only
    /// <paramref name="shownPageId"/>'s page reads its config file (cached per revision / mod / file, <see cref="UixModSettingsCache"/>); the
    /// others are nav-only. The tab list is cached per revision.
    /// </summary>
    public IReadOnlyList<UixSettingPage> Pages(string? shownPageId)
    {
        lastTyped = null;
        shown = null;
        IUixModSettingsSource? source = Source(Handler);
        builtActive = source is not null;
        if (source is null)
        {
            return Array.Empty<UixSettingPage>();
        }
        seenRevision = source.Revision;
        UixModSettingsTexts texts = Texts();
        var actions = new UixModSettingsActions
        {
            SelectFile = SelectFile,
            SetValue = SetValue,
            Reset = ResetValue,
            Save = Save,
            Revert = Revert,
        };
        var pages = new List<UixSettingPage>();
        UixModSettingsTabs.IsModPage(shownPageId, out string shownMod);
        foreach (UixModSettingsTab tab in cache.Tabs(seenRevision, source.GetTabs))
        {
            if (!string.Equals(tab.ModId, shownMod, StringComparison.OrdinalIgnoreCase))
            {
                pages.Add(UixModSettingsTabs.NavPage(tab));
                continue;
            }
            int index = UixModSettingsTabs.FileIndex(tab, fileIndex.TryGetValue(tab.ModId, out int i) ? i : 0);
            shown = (tab.ModId, index);
            pages.Add(UixModSettingsTabs.Page(tab, index, File(source, tab.ModId, index), texts, actions));
        }
        return pages;
    }

    /// <summary>
    /// The shown file: cached (per revision; this window's own typed writes re-key it, <see cref="UixModSettingsCache.OwnWrite"/>), with the
    /// rejected typed values kept visible and this window's last save status when BetterMods reports none.
    /// </summary>
    private UixModSettingsFile? File(IUixModSettingsSource source, string modId, int index)
    {
        UixModSettingsFile? file = cache.File(modId, index, source.Revision, () => source.GetFile(modId, index));
        return Decorate(file, modId, index);
    }

    private UixModSettingsFile? Decorate(UixModSettingsFile? file, string modId, int index)
    {
        if (file is null)
        {
            return null;
        }
        if (rejected.TryGetValue((modId, index), out Dictionary<string, (string Text, string? Error)>? typed) && typed.Count > 0)
        {
            file = UixModSettingsTabs.WithRejected(file, typed, Texts().Rejected);
        }
        if (file.Status is null && lastSave.TryGetValue(modId, out var saved))
        {
            file = file with { Status = saved.Status, StatusKind = saved.Kind };
        }
        return file;
    }

    private static string L(string key, string fallback) => UixSettingsPages.L(key, fallback);

    /// <summary>The page texts (assets/betteruix/lang <c>settings-modtabs-*</c>).</summary>
    public static UixModSettingsTexts Texts() => new()
    {
        Heading = L("settings-modtabs-heading", "Mods"),
        FileLabel = L("settings-modtabs-file", "File"),
        FileDescription = L("settings-modtabs-file-description", "This mod has more than one config file."),
        GuessedHint = L("settings-modtabs-guessed", "(?) BetterMods guessed which mod these settings belong to. {0}"),
        ReadOnly = L("settings-modtabs-readonly", "This file is read-only here (for example a server's config in multiplayer)."),
        NoFile = L("settings-modtabs-nofile", "This config file could not be read."),
        AppliesNextWorldLoad = L("settings-modtabs-applies-nextworld", "Applies on the next world load"),
        AppliesLive = L("settings-modtabs-applies-live", "Applies at once"),
        Save = L("settings-modtabs-save", "Save"),
        Revert = L("settings-modtabs-revert", "Revert"),
        Reset = L("settings-modtabs-reset", "Reset to the default"),
        ResetTo = L("settings-modtabs-reset-to", "Reset to the default ({0})"),
        Saved = L("settings-modtabs-saved", "Saved."),
        SaveFailed = L("settings-modtabs-savefailed", "Saving failed."),
        FixErrors = L("settings-modtabs-fixerrors", "Fix the errors to save"),
        Rejected = L("settings-modtabs-rejected", "This value was not accepted."),
        RevertAllTitle = L("settings-modtabs-revertall-title", "Discard changes?"),
        RevertAllBody = L("settings-modtabs-revertall-body", "Discard unsaved changes in all files of {0}?"),
        Discard = L("settings-modtabs-discard", "Discard"),
        LeaveTitle = L("settings-modtabs-leave-title", "Unsaved mod settings"),
        LeaveBody = L("settings-modtabs-leave-body", "You have unsaved mod settings. Discard them?"),
    };

    // ---------- Actions (from the window's guarded write / run) ----------

    private void Acknowledge(IUixModSettingsSource source) => seenRevision = source.Revision;

    private bool IsShown(string modId, int index)
        => shown is { } s && s.File == index && string.Equals(s.ModId, modId, StringComparison.OrdinalIgnoreCase);

    private void SelectFile(string modId, int index)
    {
        fileIndex[modId] = index;
        lastSave.Remove(modId);
    }

    /// <summary>
    /// A value edit. Accepted: the cached file gets the value (no re-read: <see cref="UixModSettingsCache.OwnWrite"/>, re-read debounced). A
    /// rejected typed text (BetterMods keeps the last accepted value): kept here and shown with its error, Save disabled until fixed. A
    /// rejected switch / slider / dropdown value (not stored): the file is read again on the rebuild that follows.
    /// </summary>
    private void SetValue(string modId, int index, string path, object value)
    {
        if (Source(Handler) is not { } source)
        {
            return;
        }
        bool ok = source.SetValue(modId, index, path, value);
        lastSave.Remove(modId);
        edited.Add((modId, index));
        if (value is string text)
        {
            if (!rejected.TryGetValue((modId, index), out Dictionary<string, (string Text, string? Error)>? typed))
            {
                typed = new Dictionary<string, (string Text, string? Error)>(StringComparer.Ordinal);
                rejected[(modId, index)] = typed;
            }
            if (ok)
            {
                typed.Remove(path);
            }
            else
            {
                typed[path] = (text, null);
            }
        }
        long revision = source.Revision;
        seenRevision = revision;
        if (IsShown(modId, index) && (ok || value is string))
        {
            cache.OwnWrite(revision, Environment.TickCount64);
            cache.Patch(f => UixModSettingsTabs.WithValue(f, path, value));
        }
        else
        {
            cache.InvalidateFile();
        }
        lastTyped = (modId, index, path);
    }

    private void ResetValue(string modId, int index, string path)
    {
        if (Source(Handler) is not { } source)
        {
            return;
        }
        source.ResetToDefault(modId, index, path);
        if (rejected.TryGetValue((modId, index), out Dictionary<string, (string Text, string? Error)>? typed))
        {
            typed.Remove(path);
        }
        edited.Add((modId, index));
        lastSave.Remove(modId);
        cache.InvalidateFile();
        Acknowledge(source);
    }

    /// <summary>Revert drops the edits of EVERY file of the mod: with more than one file the window asks first; one file reverts at once.</summary>
    private void Revert(string modId)
    {
        UixModSettingsTab? tab = cache.Tabs(seenRevision, () => Source(Handler)?.GetTabs())
            .FirstOrDefault(t => string.Equals(t.ModId, modId, StringComparison.OrdinalIgnoreCase));
        if (tab is not { Files.Count: > 1 })
        {
            RevertNow(modId);
            return;
        }
        UixModSettingsTexts texts = Texts();
        window.Confirm(texts.RevertAllTitle, UixModSettingsTabs.FormatSafe(texts.RevertAllBody, new UixModSettingsTexts().RevertAllBody, tab.Title),
            texts.Discard, danger: true, () => RevertNow(modId));
    }

    private void RevertNow(string modId)
    {
        if (Source(Handler) is not { } source)
        {
            return;
        }
        source.Revert(modId);
        foreach ((string ModId, int File) key in rejected.Keys.Where(k => string.Equals(k.ModId, modId, StringComparison.OrdinalIgnoreCase)).ToArray())
        {
            rejected.Remove(key);
        }
        edited.RemoveWhere(k => string.Equals(k.ModId, modId, StringComparison.OrdinalIgnoreCase));
        lastSave.Remove(modId);
        cache.InvalidateFile();
        Acknowledge(source);
    }

    /// <summary>
    /// Save; when BetterMods asks (comments would be lost, nothing written yet) the window's confirm shows its question (the result's status)
    /// and Confirm saves again allowing the loss. The result's status is kept for the bar until the next edit. (Save is disabled while a
    /// setting has an error, <see cref="UixModSettingsTabs.Bar"/>.)
    /// </summary>
    private void Save(string modId, int index)
    {
        if (Source(Handler) is not { } source)
        {
            return;
        }
        bool hadChanges = cache.Cached is { HasChanges: true } && IsShown(modId, index);
        UixModSettingsSaveResult result = UixModSettingsTabs.ParseSaveResult(source.Save(modId, index, false));
        cache.InvalidateFile();
        Acknowledge(source);
        if (UixModSettingsTabs.Outcome(result) != UixModSettingsSaveOutcome.Confirm)
        {
            Record(modId, result, hadChanges);
            return;
        }
        string body = result.Status ?? L("settings-modtabs-confirm-body", "Saving rewrites the file and loses comments in it. Save anyway?");
        window.Confirm(L("settings-modtabs-confirm-title", "Save and lose comments?"), body, L("settings-modtabs-confirm", "Save anyway"), danger: true,
            () =>
            {
                if (Source(Handler) is { } again)
                {
                    Record(modId, UixModSettingsTabs.ParseSaveResult(again.Save(modId, index, true)), true);
                    cache.InvalidateFile();
                    Acknowledge(again);
                }
            });
    }

    private void Record(string modId, UixModSettingsSaveResult result, bool hadChanges)
    {
        UixModSettingsTexts texts = Texts();
        bool ok = UixModSettingsTabs.Outcome(result) == UixModSettingsSaveOutcome.Saved;
        lastSave[modId] = (result.Status ?? (ok ? texts.Saved : texts.SaveFailed), UixModSettingsTabs.SaveStatusKind(result, hadChanges));
    }

    /// <summary>
    /// Whether any mod file edited this session still has unsaved changes (or a rejected typed value). Reads only the edited files (the
    /// shown one from the cache), never every mod's. Never throws (false).
    /// </summary>
    public bool HasPendingChanges()
    {
        if (edited.Count == 0 || Source(Handler) is not { } source)
        {
            return false;
        }
        try
        {
            if (rejected.Values.Any(r => r.Count > 0))
            {
                return true;
            }
            var files = new List<UixModSettingsFile?>();
            foreach ((string modId, int index) in edited)
            {
                files.Add(IsShown(modId, index) && cache.Cached is { } cached ? cached
                    : UixModSettingsTabs.ParseFile(source.GetFile(modId, index)));
            }
            return UixModSettingsTabs.AnyPending(files);
        }
        catch (Exception ex)
        {
            Logger(Handler)?.Warning("[BetterUIX] Settings: checking unsaved mod settings failed: {0}", ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Every frame: the debounced re-read after typed writes (<see cref="UixModSettingsCache.ReloadIfDue"/>, one <c>GetFile</c> per pause in
    /// typing), then the in-place refresh of the bar, the status and the typed field. Never throws.
    /// </summary>
    public void Tick(GuiComposer? composer)
    {
        if (composer is null || shown is not { } file || cache.ReloadDueMs is null || Source(Handler) is not { } source)
        {
            return;
        }
        try
        {
            if (cache.ReloadIfDue(Environment.TickCount64, (m, f) => source.GetFile(m, f)))
            {
                Refresh(composer, file.ModId, file.File, lastPath);
            }
        }
        catch (Exception ex)
        {
            Logger(Handler)?.Warning("[BetterUIX] Settings: re-reading a mod setting failed: {0}", ex.Message);
        }
    }

    /// <summary>
    /// After a typed edit (text, number, list, JSON: no rebuild, the field keeps its focus and its text): updates in place, from the cached
    /// file (no re-read), the field's invalid look, the Save / Revert buttons and the status line. Never throws.
    /// </summary>
    public void RefreshTyped(GuiComposer composer, UixSettingRow row)
    {
        if (lastTyped is not { } typed)
        {
            return;
        }
        lastTyped = null;
        lastPath = typed.Path;
        if (IsShown(typed.ModId, typed.File))
        {
            Refresh(composer, typed.ModId, typed.File, typed.Path);
        }
    }

    private void Refresh(GuiComposer composer, string modId, int index, string? path)
    {
        try
        {
            UixModSettingsFile? file = Decorate(cache.Cached, modId, index);
            UixModSettingEntry? entry = path is null ? null : file?.Entries.FirstOrDefault(e => !e.IsHeading && e.Path == path);
            if (entry is not null && composer.GetElement(UixSettingsKeys.Control(UixModSettingsTabs.RowId(modId, index, entry.Path))) is UixTextFieldBase field)
            {
                field.Invalid = entry.Error is not null;
            }
            UixSettingsActionBar bar = UixModSettingsTabs.Bar(file, Texts());
            if (composer.GetElement(UixSettingsPanel.BarSaveKey) is UixButton save)
            {
                save.Enabled = bar.SaveEnabled;
            }
            if (composer.GetElement(UixSettingsPanel.BarRevertKey) is UixButton revert)
            {
                revert.Enabled = bar.RevertEnabled;
            }
            if (composer.GetElement(UixSettingsPanel.BarStatusKey) is UixLabel status)
            {
                bool error = entry?.Error is not null;
                status.StyleClass = UixSettingsStyles.StatusClass(error ? UixSettingsStatusKind.Error : bar.StatusKind);
                status.Text = error ? entry!.Title + ": " + entry.Error : bar.Line;
            }
        }
        catch (Exception ex)
        {
            Logger(Handler)?.Warning("[BetterUIX] Settings: refreshing a mod setting failed: {0}", ex.Message);
        }
    }
}
