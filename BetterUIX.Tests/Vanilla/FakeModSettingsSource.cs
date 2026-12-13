using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using BetterUIX.Controls.Vanilla;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// An in-memory <see cref="IUixModSettingsSource"/> that behaves like BetterMods' <c>SettingsTabsApi</c> v1 (contract 2026-12-12), with
/// call counters for the cache tests. Encoded API behaviour:
/// <list type="bullet">
/// <item>payloads are BCL types only (<c>IReadOnlyList</c> of <c>IReadOnlyDictionary&lt;string, object&gt;</c>); <c>GetFile</c> is unpaged
/// (every entry); null for an unknown mod / file index;</item>
/// <item>a read-only file carries the error "Server setting: edit it on the server" and rejects every edit and save;</item>
/// <item>rejected switch / slider / dropdown values are not stored (no error); a slider value out of range is rejected (the UI clamps);</item>
/// <item>rejected number / text / list / json values are stored as the entry's <c>error</c> and <c>SetValue</c> returns false; a number
/// accepts a string;</item>
/// <item>a dropdown whose value matches no option gets an extra last label "&lt;value&gt; (not a listed choice)" and value -1;</item>
/// <item><c>Save</c> without changes: <c>ok</c> false, status "No changes to save."; comments at risk without <c>allowCommentLoss</c>:
/// <c>needsConfirm</c> true with the question as status and nothing written;</item>
/// <item><c>Revision</c> goes up on every session start, edit, reset, save or revert.</item>
/// </list>
/// </summary>
internal sealed class FakeModSettingsSource : IUixModSettingsSource
{
    public const string NoChanges = "No changes to save.";
    public const string ServerSetting = "Server setting: edit it on the server";
    public const string NotListed = " (not a listed choice)";
    public const string SavedText = "Saved.";
    public const string FixFirst = "Fix the marked values first.";
    public const string InvalidJson = "Not valid JSON.";
    public const string InvalidNumber = "Not a number in range.";

    public static string ConfirmQuestion(int comments)
        => $"Saving rewrites the file and loses {comments} comment(s). Save anyway?";

    public sealed class Setting
    {
        public string Kind { get; init; } = "switch";
        public string Path { get; init; } = "";
        public string Title { get; init; } = "";
        public string? Description { get; init; }
        public double? Min { get; init; }
        public double? Max { get; init; }
        public double? Step { get; init; }
        public bool Integer { get; init; }
        public string[]? Options { get; init; }

        /// <summary>The saved value: bool (switch), double (slider, number), string (dropdown label, text, list, json).</summary>
        public object Saved { get; set; } = false;

        public object? Default { get; init; }

        public object? Pending { get; set; }

        public string? Error { get; set; }

        public object Current => Pending ?? Saved;
    }

    public sealed record HeadingItem(string Title, int Level = 1);

    public sealed class FileState
    {
        public string Name { get; init; } = "config.json";
        public bool ReadOnly { get; init; }
        public string Applies { get; init; } = "nextWorldLoad";

        /// <summary>Comments a save would drop (needs the comment-loss confirmation while above 0).</summary>
        public int CommentsAtRisk { get; set; }

        public List<object> Items { get; } = new();

        public IEnumerable<Setting> Settings => Items.OfType<Setting>();

        public bool HasChanges => Settings.Any(s => s.Pending is not null);
    }

    public sealed class Mod
    {
        public string Id { get; init; } = "";
        public string Title { get; init; } = "";
        public bool Guessed { get; init; }
        public string? GuessNote { get; init; }
        public List<FileState> Files { get; } = new();
    }

    public List<Mod> Mods { get; } = new();

    public long Revision { get; private set; } = 1;

    public int BeginSessionCalls { get; private set; }

    public int GetTabsCalls { get; private set; }

    public List<(string ModId, int File)> FileReads { get; } = new();

    public List<(string ModId, int File, string Path, object Value)> SetValueCalls { get; } = new();

    public List<(string ModId, int File, bool AllowCommentLoss)> SaveCalls { get; } = new();

    public List<string> RevertCalls { get; } = new();

    public Mod Add(string id, string title, params FileState[] files)
    {
        var mod = new Mod { Id = id, Title = title };
        mod.Files.AddRange(files);
        Mods.Add(mod);
        return mod;
    }

    /// <summary>Simulates an outside change (e.g. a list rebuild) without an edit.</summary>
    public void Bump() => Revision++;

    private Mod? FindMod(string modId) => Mods.FirstOrDefault(m => string.Equals(m.Id, modId, StringComparison.OrdinalIgnoreCase));

    private FileState? FindFile(string modId, int fileIndex)
        => FindMod(modId) is { } mod && fileIndex >= 0 && fileIndex < mod.Files.Count ? mod.Files[fileIndex] : null;

    public void BeginSession()
    {
        BeginSessionCalls++;
        foreach (Setting s in Mods.SelectMany(m => m.Files).SelectMany(f => f.Settings))
        {
            s.Pending = null;
            s.Error = null;
        }
        Revision++;
    }

    public object? GetTabs()
    {
        GetTabsCalls++;
        return Mods
            .Where(m => m.Files.Count > 0)
            .OrderBy(m => m.Title, StringComparer.OrdinalIgnoreCase).ThenBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
            .Select(m => (IReadOnlyDictionary<string, object>)new Dictionary<string, object>
            {
                ["modId"] = m.Id,
                ["title"] = m.Title,
                ["guessed"] = m.Guessed,
                ["guessNote"] = m.GuessNote!,
                ["files"] = m.Files.Select(f => f.Name).ToArray(),
            })
            .ToList();
    }

    public object? GetFile(string modId, int fileIndex)
    {
        FileReads.Add((modId, fileIndex));
        if (FindFile(modId, fileIndex) is not { } file)
        {
            return null;
        }
        var entries = new List<object>();
        foreach (object item in file.Items)
        {
            if (item is HeadingItem h)
            {
                entries.Add(new Dictionary<string, object> { ["kind"] = "heading", ["title"] = h.Title, ["level"] = h.Level });
                continue;
            }
            var s = (Setting)item;
            var d = new Dictionary<string, object?>
            {
                ["kind"] = s.Kind,
                ["path"] = s.Path,
                ["title"] = s.Title,
                ["description"] = s.Description,
                ["min"] = s.Min,
                ["max"] = s.Max,
                ["step"] = s.Step,
                ["integer"] = s.Integer,
                ["options"] = s.Options,
                ["defaultText"] = s.Default is null ? null : Convert.ToString(s.Default, CultureInfo.InvariantCulture),
                ["canReset"] = s.Default is not null && !Equals(s.Default, s.Current),
                ["changed"] = s.Pending is not null,
                ["error"] = s.Error,
            };
            if (s.Kind == "dropdown")
            {
                string label = (string)s.Current;
                int index = Array.IndexOf(s.Options!, label);
                d["options"] = index >= 0 ? s.Options : s.Options!.Append(label + NotListed).ToArray();
                d["value"] = index;
            }
            else
            {
                d["value"] = s.Current;
            }
            entries.Add(d);
        }
        return new Dictionary<string, object?>
        {
            ["fileName"] = file.Name,
            ["declared"] = true,
            ["readOnly"] = file.ReadOnly,
            ["applies"] = file.Applies,
            ["error"] = file.ReadOnly ? ServerSetting : null,
            ["status"] = null,
            ["statusKind"] = "info",
            ["hasChanges"] = file.HasChanges,
            ["entries"] = entries.ToArray(),
        };
    }

    public bool SetValue(string modId, int fileIndex, string path, object value)
    {
        SetValueCalls.Add((modId, fileIndex, path, value));
        if (FindFile(modId, fileIndex) is not { ReadOnly: false } file
            || file.Settings.FirstOrDefault(s => s.Path == path) is not { } s)
        {
            return false;
        }
        switch (s.Kind)
        {
            case "switch":
                if (value is not bool b)
                {
                    return false;
                }
                return Accept(s, b);
            case "slider":
                if (UixModSettingsTabs.Number(value) is not { } v || v < s.Min || v > s.Max)
                {
                    return false; // out of range: rejected, not stored (the UI clamps)
                }
                return Accept(s, v);
            case "dropdown":
                if (value is not int i || i < 0 || i >= s.Options!.Length)
                {
                    return false;
                }
                return Accept(s, s.Options[i]);
            case "number":
                double? n = value is string text
                    ? double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ? parsed : null
                    : UixModSettingsTabs.Number(value);
                if (n is not { } num || num < s.Min || num > s.Max || (s.Integer && num != Math.Floor(num)))
                {
                    return Reject(s, null, InvalidNumber);
                }
                return Accept(s, num);
            case "list":
            case "json":
                if (value is not string json || !ValidJson(json, s.Kind == "list"))
                {
                    return Reject(s, value as string, InvalidJson);
                }
                return Accept(s, json);
            default:
                if (value is not string str)
                {
                    return Reject(s, null, "Not text.");
                }
                return Accept(s, str);
        }
    }

    private bool Accept(Setting s, object value)
    {
        s.Pending = Equals(value, s.Saved) ? null : value;
        s.Error = null;
        Revision++;
        return true;
    }

    private bool Reject(Setting s, string? raw, string error)
    {
        if (raw is not null)
        {
            s.Pending = raw;
        }
        s.Error = error;
        Revision++;
        return false;
    }

    private static bool ValidJson(string text, bool array)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(text);
            return !array || doc.RootElement.ValueKind == JsonValueKind.Array;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public bool ResetToDefault(string modId, int fileIndex, string path)
    {
        if (FindFile(modId, fileIndex) is not { ReadOnly: false } file
            || file.Settings.FirstOrDefault(s => s.Path == path) is not { Default: not null } s)
        {
            return false;
        }
        return Accept(s, s.Default!);
    }

    public object? Save(string modId, int fileIndex, bool allowCommentLoss)
    {
        SaveCalls.Add((modId, fileIndex, allowCommentLoss));
        static IReadOnlyDictionary<string, object> Result(bool ok, string status, bool confirm = false, int lost = 0)
            => new Dictionary<string, object> { ["ok"] = ok, ["status"] = status, ["needsConfirm"] = confirm, ["commentsLost"] = lost };

        if (FindFile(modId, fileIndex) is not { } file)
        {
            return Result(false, "Unknown config file.");
        }
        if (file.ReadOnly)
        {
            return Result(false, ServerSetting);
        }
        if (file.Settings.Any(s => s.Error is not null))
        {
            return Result(false, FixFirst);
        }
        if (!file.HasChanges)
        {
            return Result(false, NoChanges);
        }
        if (file.CommentsAtRisk > 0 && !allowCommentLoss)
        {
            return Result(false, ConfirmQuestion(file.CommentsAtRisk), confirm: true, lost: file.CommentsAtRisk);
        }
        int lost = file.CommentsAtRisk;
        foreach (Setting s in file.Settings.Where(s => s.Pending is not null))
        {
            s.Saved = s.Pending!;
            s.Pending = null;
        }
        file.CommentsAtRisk = 0;
        Revision++;
        return Result(true, SavedText, lost: lost);
    }

    public void Revert(string modId)
    {
        RevertCalls.Add(modId);
        if (FindMod(modId) is not { } mod)
        {
            return;
        }
        foreach (Setting s in mod.Files.SelectMany(f => f.Settings))
        {
            s.Pending = null;
            s.Error = null;
        }
        Revision++;
    }
}
