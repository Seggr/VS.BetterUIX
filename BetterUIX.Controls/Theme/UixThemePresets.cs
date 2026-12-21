using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// A built-in, complete theme that a theme config file selects with <c>"preset"</c> and then overrides.
/// <see cref="Json"/> is the preset's canonical theme JSON (the same schema and byte format as
/// <c>playground/theme.default.json</c>); <see cref="Theme"/> is that JSON parsed, built on first use.
/// </summary>
public sealed class UixThemePreset
{
    private readonly Lazy<string> json;
    private readonly Lazy<UixTheme> theme;

    internal UixThemePreset(string id, string label, Func<string> json, Func<string, UixTheme> parse)
    {
        Id = id;
        Label = label;
        this.json = new Lazy<string>(json);
        theme = new Lazy<UixTheme>(() => parse(this.json.Value));
    }

    /// <summary>Stable kebab-case id, as written in the config file (<c>"preset": "ember-ash"</c>).</summary>
    public string Id { get; }

    /// <summary>Human-readable name (the playground preset picker's label).</summary>
    public string Label { get; }

    public string Json => json.Value;

    public UixTheme Theme => theme.Value;

    public override string ToString() => Id;
}

/// <summary>
/// Registry of the built-in theme presets. <c>default</c> is <see cref="UixDefaultTheme.Dark"/>; every other
/// preset is a playground preset file (<c>playground/themes/&lt;id&gt;.json</c>) embedded into this assembly
/// unchanged (see BetterUIX.Controls.csproj), so the playground file is the single source of truth.
/// To add one: embed the file with LogicalName <c>BetterUIX.Controls.Theme.Presets.&lt;id&gt;.json</c> and list it in
/// <see cref="All"/>.
/// </summary>
public static class UixThemePresets
{
    public const string DefaultId = "default";
    public const string EmberAshId = "ember-ash";
    public const string AshBloodId = "ash-blood";

    internal const string ResourcePrefix = "BetterUIX.Controls.Theme.Presets.";

    public static UixThemePreset Default { get; } = new(
        DefaultId, "Default (dark)", () => UixThemeJson.Serialize(UixDefaultTheme.Dark), _ => UixDefaultTheme.Dark);

    public static UixThemePreset EmberAsh { get; } = Embedded(EmberAshId, "Ember & Ash");

    public static UixThemePreset AshBlood { get; } = Embedded(AshBloodId, "Ash & Blood");

    /// <summary>All presets in display order.</summary>
    public static IReadOnlyList<UixThemePreset> All { get; } = new[] { Default, EmberAsh, AshBlood };

    /// <summary>Looks a preset up by id (trimmed, case-insensitive).</summary>
    public static bool TryGet(string? id, out UixThemePreset preset)
    {
        string key = id?.Trim() ?? string.Empty;
        foreach (UixThemePreset candidate in All)
        {
            if (string.Equals(candidate.Id, key, StringComparison.OrdinalIgnoreCase))
            {
                preset = candidate;
                return true;
            }
        }
        preset = Default;
        return false;
    }

    /// <summary>Looks a preset up by id; throws <see cref="ArgumentException"/> for an unknown id.</summary>
    public static UixThemePreset Get(string id)
        => TryGet(id, out UixThemePreset preset)
            ? preset
            : throw new ArgumentException($"Unknown theme preset '{id}'. Known presets: {string.Join(", ", Ids)}.", nameof(id));

    /// <summary>Index of the preset with <paramref name="id"/> (trimmed, case-insensitive) in <see cref="All"/>; -1 when unknown.</summary>
    public static int IndexOf(string? id)
    {
        if (!TryGet(id, out UixThemePreset preset))
        {
            return -1;
        }
        for (int i = 0; i < All.Count; i++)
        {
            if (ReferenceEquals(All[i], preset))
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// Looks a preset up by what a player types: its id or its display label (both trimmed, case-insensitive; id first),
    /// e.g. <c>ash-blood</c> or <c>Ash &amp; Blood</c>.
    /// </summary>
    public static bool TryFind(string? idOrLabel, out UixThemePreset preset)
    {
        if (TryGet(idOrLabel, out preset))
        {
            return true;
        }
        string key = idOrLabel?.Trim() ?? string.Empty;
        foreach (UixThemePreset candidate in All)
        {
            if (string.Equals(candidate.Label, key, StringComparison.OrdinalIgnoreCase))
            {
                preset = candidate;
                return true;
            }
        }
        preset = Default;
        return false;
    }

    /// <summary>The display labels, in display order (the in-game theme selector's options).</summary>
    public static IReadOnlyList<string> Labels
    {
        get
        {
            var labels = new string[All.Count];
            for (int i = 0; i < All.Count; i++)
            {
                labels[i] = All[i].Label;
            }
            return labels;
        }
    }

    /// <summary>
    /// One line per preset for the <c>.uixtheme</c> command's list: <c>"ash-blood - Ash &amp; Blood"</c>, with
    /// <c>" (active)"</c> appended to the preset whose id is <paramref name="activeId"/>. <paramref name="label"/> gives the shown name
    /// (null: <see cref="UixThemePreset.Label"/>), <paramref name="active"/> the template of the active line (<c>{0}</c> = the line).
    /// </summary>
    public static IReadOnlyList<string> ListLines(string? activeId, Func<UixThemePreset, string>? label = null, string active = "{0} (active)")
    {
        int current = IndexOf(activeId);
        var lines = new string[All.Count];
        for (int i = 0; i < All.Count; i++)
        {
            string line = $"{All[i].Id} - {label?.Invoke(All[i]) ?? All[i].Label}";
            lines[i] = i == current ? active.Replace("{0}", line) : line;
        }
        return lines;
    }

    /// <summary>The preset ids, in display order.</summary>
    public static IEnumerable<string> Ids
    {
        get
        {
            foreach (UixThemePreset preset in All)
            {
                yield return preset.Id;
            }
        }
    }

    private static UixThemePreset Embedded(string id, string label)
        => new(id, label, () => ReadResource(ResourcePrefix + id + ".json"), UixThemeJson.Deserialize);

    private static string ReadResource(string name)
    {
        Assembly assembly = typeof(UixThemePresets).Assembly;
        using Stream stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded theme preset '{name}' is missing from {assembly.GetName().Name}.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
