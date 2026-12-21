using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Vanilla;

// Pure model of the BetterUIX settings window (vanilla GuiCompositeSettings rebuilt): pages -> sections -> rows, value adapters,
// slider formatters, the global search, restart tracking and the key-controls grouping. Harmony-free and game-free (the mod
// binds the adapters to ClientSettings); unit-testable with plain lambdas.

/// <summary>What a settings row shows on its right.</summary>
public enum UixSettingKind
{
    Switch,
    Slider,
    Select,
    Hotkey,
    Button,

    /// <summary>Text only (notes, notices); no control.</summary>
    Info,

    /// <summary>A number field with - / + steppers (<see cref="UixSettingRow.Number"/>, <see cref="UixSettingRow.NumberSpec"/>).</summary>
    Number,

    /// <summary>A one-line text field (<see cref="UixSettingRow.Text"/>).</summary>
    Text,

    /// <summary>
    /// A multi-line text field (<see cref="UixSettingRow.Text"/>): lists, JSON. Stacked: label and description on top, the field spanning the
    /// row below (<see cref="UixSettingsLayoutItem.Stacked"/>), as tall as the text needs (<see cref="UixSettingsWindowLayout.MultiLineLines"/>).
    /// </summary>
    MultiLine,
}

/// <summary>A value adapter: reads the live value and writes a new one (with the setting's side effects).</summary>
public sealed record UixSettingValue<T>(Func<T> Get, Action<T> Set);

/// <summary>Slider range and formatting (integer steps, like vanilla's <c>GuiElementSlider</c>).</summary>
/// <param name="Format">The value text (tooltip and value label).</param>
/// <param name="CommitOnRelease">Write only when the drag ends (vanilla <c>TriggerOnlyOnMouseUp</c>) for expensive settings.</param>
/// <param name="AlarmValue">Values above are marked in the danger colour (vanilla <c>SetAlarmValue</c>).</param>
public sealed record UixSliderSpec(int Min, int Max, int Step, Func<int, string> Format, bool CommitOnRelease = false, int? AlarmValue = null);

/// <summary>
/// Range, step and formatting of a fractional value (<see cref="UixSettingKind.Slider"/> with <see cref="UixSettingRow.Number"/> instead of
/// <see cref="UixSettingRow.Int"/>, and <see cref="UixSettingKind.Number"/>). Infinite <paramref name="Min"/> / <paramref name="Max"/> = unbounded
/// (number fields only; a slider needs both).
/// </summary>
/// <param name="Integer">Whole numbers only (the value is rounded before it is written).</param>
/// <param name="Format">The value text (slider tooltip and value label); null = <see cref="UixSettingsFormat.Number"/>.</param>
/// <param name="CommitOnRelease">Slider: write only when the drag ends.</param>
public sealed record UixNumberSpec(double Min, double Max, double Step, bool Integer = false, Func<double, string>? Format = null,
    bool CommitOnRelease = false)
{
    /// <summary>Whether both ends are finite and <see cref="Max"/> is above <see cref="Min"/> (a slider can show it).</summary>
    public bool IsBounded => double.IsFinite(Min) && double.IsFinite(Max) && Max > Min;

    /// <summary><paramref name="value"/> clamped to the range and rounded when <see cref="Integer"/>; NaN becomes the lower end (or 0).</summary>
    public double Normalize(double value)
    {
        if (double.IsNaN(value))
        {
            value = double.IsFinite(Min) ? Min : 0d;
        }
        if (Integer)
        {
            value = Math.Round(value, MidpointRounding.AwayFromZero);
        }
        double lo = Math.Min(Min, Max);
        double hi = Math.Max(Min, Max);
        return double.IsNaN(lo) || double.IsNaN(hi) ? value : Math.Clamp(value, lo, hi);
    }

    /// <summary>The value text: <see cref="Format"/>, else <see cref="UixSettingsFormat.Number"/>.</summary>
    public string Text(double value) => Format?.Invoke(value) ?? UixSettingsFormat.Number(value, Integer);
}

/// <summary>One settings row: label + short description on the left, the control on the right.</summary>
public sealed class UixSettingRow
{
    /// <summary>Stable id (vanilla's element key where it had one, e.g. <c>gammaSlider</c>).</summary>
    public string Id { get; init; } = "";

    public UixSettingKind Kind { get; init; }

    public string Label { get; init; } = "";

    /// <summary>Short secondary text under the label (plain text).</summary>
    public string? Description { get; init; }

    /// <summary>Full help text (plain), shown as the label's tooltip when longer than the description.</summary>
    public string? Help { get; init; }

    /// <summary>Extra search terms (vanilla element key, synonyms).</summary>
    public IReadOnlyList<string> Keywords { get; init; } = Array.Empty<string>();

    /// <summary>A change only takes effect after a game restart (raises the restart banner).</summary>
    public bool RequiresRestart { get; init; }

    /// <summary>Hidden on its page unless the page shows advanced rows (the "Advanced Settings" toggle; vanilla "Show all available settings"); search finds it.</summary>
    public bool Advanced { get; init; }

    /// <summary>Whether the control is enabled right now (null = always).</summary>
    public Func<bool>? IsEnabled { get; init; }

    /// <summary>After a write the page is rebuilt (rows appear / disappear, e.g. developer mode, advanced options).</summary>
    public bool RebuildsPage { get; init; }

    /// <summary><see cref="UixSettingKind.Switch"/> value.</summary>
    public UixSettingValue<bool>? Bool { get; init; }

    /// <summary><see cref="UixSettingKind.Slider"/> value, or the selected option index of a <see cref="UixSettingKind.Select"/>.</summary>
    public UixSettingValue<int>? Int { get; init; }

    public UixSliderSpec? Slider { get; init; }

    /// <summary><see cref="UixSettingKind.Select"/> option labels.</summary>
    public IReadOnlyList<string>? Options { get; init; }

    /// <summary>
    /// <see cref="UixSettingKind.Select"/>: the face each option's label is drawn in (its list row and the closed field while selected,
    /// <see cref="Controls.UixSelectOption.LabelFont"/>): called with the option index and a copy of the control's label font, returns the
    /// font to use. Null (the default) = the control's font for every option.
    /// </summary>
    public Func<int, CairoFont, CairoFont>? OptionFont { get; init; }

    /// <summary><see cref="UixSettingKind.Hotkey"/>: the hotkey code (<c>HotkeyManager.HotKeys</c> key).</summary>
    public string? HotkeyCode { get; init; }

    /// <summary><see cref="UixSettingKind.Hotkey"/>: the bound combination text (<c>KeyCombination.ToString()</c>, "?" = unbound).</summary>
    public Func<string?>? HotkeyText { get; init; }

    /// <summary><see cref="UixSettingKind.Hotkey"/>: the conflict note (null = none).</summary>
    public string? Conflict { get; init; }

    /// <summary><see cref="UixSettingKind.Hotkey"/>: writes a captured combination.</summary>
    public Action<KeyCombination>? OnHotkeyCaptured { get; init; }

    /// <summary><see cref="UixSettingKind.Button"/> caption.</summary>
    public string? ButtonText { get; init; }

    /// <summary><see cref="UixSettingKind.Button"/>: a destructive action (danger button).</summary>
    public bool Danger { get; init; }

    public Action? OnClick { get; init; }

    /// <summary>A fractional value: <see cref="UixSettingKind.Slider"/> (when <see cref="Int"/> is null) and <see cref="UixSettingKind.Number"/>.</summary>
    public UixSettingValue<double>? Number { get; init; }

    /// <summary>Range and step of <see cref="Number"/>.</summary>
    public UixNumberSpec? NumberSpec { get; init; }

    /// <summary><see cref="UixSettingKind.Text"/> / <see cref="UixSettingKind.MultiLine"/> value.</summary>
    public UixSettingValue<string>? Text { get; init; }

    /// <summary><see cref="UixSettingKind.MultiLine"/>: a fixed field height (unscaled; 0 or less = sized from the text, <see cref="UixSettingsWindowLayout.MultiLineLines"/>).</summary>
    public float MultiLineHeight { get; init; }

    /// <summary>
    /// The description is an error: drawn in the danger tone and the field is marked invalid. On an <see cref="UixSettingKind.Info"/> row the
    /// whole text is drawn in the danger tone.
    /// </summary>
    public bool DescriptionIsError { get; init; }

    /// <summary>A small reset button at the left of the control column (null = none), e.g. "back to the default value".</summary>
    public Action? OnReset { get; init; }

    /// <summary>Tooltip of the reset button.</summary>
    public string? ResetTooltip { get; init; }

    /// <summary>The element key of the row's control in a composer.</summary>
    public string ControlKey => UixSettingsKeys.Control(Id);
}

/// <summary>A titled group of rows.</summary>
public sealed class UixSettingSection
{
    public UixSettingSection(string title, IReadOnlyList<UixSettingRow> rows)
    {
        Title = title ?? "";
        Rows = rows ?? Array.Empty<UixSettingRow>();
    }

    public string Title { get; }

    public IReadOnlyList<UixSettingRow> Rows { get; }
}

/// <summary>A settings page (vanilla header toggle button).</summary>
public sealed class UixSettingPage
{
    /// <param name="id">Vanilla's header key (graphics, mouse, controls, accessibility, sounds, interface, developer).</param>
    /// <param name="dialogName">Vanilla's composer base name, e.g. <c>gamesettings-graphics</c> (+ <c>ingame</c> in game).</param>
    public UixSettingPage(string id, string title, UixIcon icon, string dialogName, IReadOnlyList<UixSettingSection> sections)
    {
        Id = id ?? "";
        Title = title ?? "";
        Icon = icon;
        DialogName = dialogName ?? "";
        Sections = sections ?? Array.Empty<UixSettingSection>();
    }

    public string Id { get; }

    public string Title { get; }

    public UixIcon Icon { get; }

    public string DialogName { get; }

    public IReadOnlyList<UixSettingSection> Sections { get; }

    /// <summary>
    /// A non-clickable heading in the page list (e.g. "Mods" before the mods' pages): no rows, never selected, skipped by the keyboard and
    /// found by no search.
    /// </summary>
    public bool IsHeading { get; init; }

    /// <summary>The page's Save / Revert bar under the rows (null = none: values apply at once).</summary>
    public UixSettingsActionBar? ActionBar { get; init; }

    /// <summary>Every row of the page in order.</summary>
    public IEnumerable<UixSettingRow> AllRows => Sections.SelectMany(s => s.Rows);

    /// <summary>The page's sections with advanced rows removed unless <paramref name="showAdvanced"/>; empty sections dropped.</summary>
    public IReadOnlyList<UixSettingSection> VisibleSections(bool showAdvanced)
    {
        var result = new List<UixSettingSection>();
        foreach (UixSettingSection section in Sections)
        {
            UixSettingRow[] rows = section.Rows.Where(r => showAdvanced || !r.Advanced).ToArray();
            if (rows.Length > 0)
            {
                result.Add(rows.Length == section.Rows.Count ? section : new UixSettingSection(section.Title, rows));
            }
        }
        return result;
    }
}

/// <summary>
/// Composer names of the settings windows (vanilla's pages <c>gamesettings-&lt;page&gt;</c>, BetterMods' tab <c>bettermods-modsettings</c>, the
/// BetterUIX window's pages; each + the host suffix <c>ingame</c> / <c>main</c>). Vanilla leaves earlier pages registered and the classic
/// hand-off leaves vanilla's / BetterMods' composers behind: the BetterUIX window disposes every such name but its own when it builds.
/// </summary>
public static class UixSettingsComposerNames
{
    /// <summary>Name prefixes of settings composers.</summary>
    public static IReadOnlyList<string> Prefixes { get; } = new[] { "gamesettings-", "bettermods-modsettings" };

    /// <summary>
    /// Whether <paramref name="name"/> is a settings composer of the host with <paramref name="suffix"/> other than <paramref name="ours"/>
    /// (ordinal; a blank suffix matches nothing).
    /// </summary>
    public static bool IsStale(string? name, string? suffix, string? ours)
        => !string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(suffix) && !string.Equals(name, ours, StringComparison.Ordinal)
            && name.EndsWith(suffix, StringComparison.Ordinal) && Prefixes.Any(p => name.StartsWith(p, StringComparison.Ordinal));
}

/// <summary>Element keys used by the settings window.</summary>
public static class UixSettingsKeys
{
    public const string Prefix = "betteruix-setting-";

    public static string Control(string rowId) => Prefix + rowId;
}

/// <summary>Tone of a settings status line (class <c>settings.status.{info,ok,warning,error}</c>, <see cref="UixSettingsStyles"/>).</summary>
public enum UixSettingsStatusKind
{
    Info,
    Ok,
    Warning,
    Error,
}

/// <summary>
/// A page's Save / Revert bar (pinned under the rows, class <c>settings.actionbar</c>): the status line on the left, Revert and Save on the
/// right. Edits on such a page stay pending until Save.
/// </summary>
public sealed class UixSettingsActionBar
{
    public bool SaveEnabled { get; init; }

    public bool RevertEnabled { get; init; }

    /// <summary>The status line (null / blank = only <see cref="AppliesText"/>).</summary>
    public string? Status { get; init; }

    public UixSettingsStatusKind StatusKind { get; init; }

    /// <summary>When saved values take effect ("Applies on the next world load", "Applies at once"); shown after the status.</summary>
    public string? AppliesText { get; init; }

    public string SaveText { get; init; } = "Save";

    public string RevertText { get; init; } = "Revert";

    public Action? OnSave { get; init; }

    public Action? OnRevert { get; init; }

    /// <summary>The status line as shown: <see cref="Status"/> and <see cref="AppliesText"/> joined with " · " (blank parts dropped, trimmed).</summary>
    public string Line => string.Join(" · ", new[] { Status, AppliesText }.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t!.Trim()));
}

/// <summary>One group of search results: the rows of one section of one page that match.</summary>
public sealed record UixSettingsSearchGroup(UixSettingPage Page, UixSettingSection Section, IReadOnlyList<UixSettingRow> Rows)
{
    /// <summary>Header text, "Page › Section" (just the page when the section has no title).</summary>
    public string Title => string.IsNullOrEmpty(Section.Title) ? Page.Title : Page.Title + " › " + Section.Title;
}

/// <summary>The global settings search (all pages, advanced rows included).</summary>
public static class UixSettingsSearch
{
    /// <summary>Lower case, diacritics removed, whitespace collapsed, trimmed (vanilla <c>ToSearchFriendly().ToLowerInvariant()</c>-like).</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }
        string decomposed = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        bool space = false;
        foreach (char ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }
            if (char.IsWhiteSpace(ch))
            {
                space = sb.Length > 0;
                continue;
            }
            if (space)
            {
                sb.Append(' ');
                space = false;
            }
            sb.Append(char.ToLowerInvariant(ch));
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>The query's normalized words (empty for a blank query).</summary>
    public static string[] Tokens(string? query)
    {
        string n = Normalize(query);
        return n.Length == 0 ? Array.Empty<string>() : n.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>
    /// Whether every word of <paramref name="query"/> occurs in the row's label, description, keywords, hotkey binding, or the
    /// section / page title. A blank query matches everything.
    /// </summary>
    public static bool Matches(UixSettingRow row, string? query, string? sectionTitle = null, string? pageTitle = null)
    {
        ArgumentNullException.ThrowIfNull(row);
        string[] tokens = Tokens(query);
        if (tokens.Length == 0)
        {
            return true;
        }
        var hay = new StringBuilder();
        hay.Append(Normalize(row.Label)).Append('\n').Append(Normalize(row.Description)).Append('\n')
            .Append(Normalize(sectionTitle)).Append('\n').Append(Normalize(pageTitle));
        foreach (string keyword in row.Keywords)
        {
            hay.Append('\n').Append(Normalize(keyword));
        }
        if (row.Kind == UixSettingKind.Hotkey && row.HotkeyText?.Invoke() is { } bound)
        {
            hay.Append('\n').Append(Normalize(bound));
        }
        string text = hay.ToString();
        return tokens.All(t => text.Contains(t, StringComparison.Ordinal));
    }

    /// <summary>Matching rows of all pages grouped by page and section, in page / section / row order (advanced rows included).</summary>
    public static IReadOnlyList<UixSettingsSearchGroup> Filter(IReadOnlyList<UixSettingPage> pages, string? query)
    {
        ArgumentNullException.ThrowIfNull(pages);
        var groups = new List<UixSettingsSearchGroup>();
        if (Tokens(query).Length == 0)
        {
            return groups;
        }
        foreach (UixSettingPage page in pages)
        {
            foreach (UixSettingSection section in page.Sections)
            {
                UixSettingRow[] rows = section.Rows.Where(r => Matches(r, query, section.Title, page.Title)).ToArray();
                if (rows.Length > 0)
                {
                    groups.Add(new UixSettingsSearchGroup(page, section, rows));
                }
            }
        }
        return groups;
    }

    /// <summary>Number of rows in <paramref name="groups"/>.</summary>
    public static int Count(IReadOnlyList<UixSettingsSearchGroup> groups) => groups?.Sum(g => g.Rows.Count) ?? 0;
}

/// <summary>Slider value texts (vanilla's slider units and tooltips), culture-invariant.</summary>
public static class UixSettingsFormat
{
    public static string Plain(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>A fractional value: whole numbers without decimals, others with up to 3 (culture-invariant, trailing zeros dropped).</summary>
    public static string Number(double value, bool integer = false)
    {
        if (!double.IsFinite(value))
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
        // Round first, then + 0.0: a tiny negative (or -0.4 as an integer) would print "-0".
        double rounded = integer ? Math.Round(value, MidpointRounding.AwayFromZero) : Math.Round(value, 3, MidpointRounding.AwayFromZero);
        if (rounded == 0d)
        {
            rounded = 0d;
        }
        return rounded.ToString(integer ? "0" : "0.###", CultureInfo.InvariantCulture);
    }

    public static string Percent(int value) => value.ToString(CultureInfo.InvariantCulture) + "%";

    /// <summary>The value followed by <paramref name="suffix"/> (vanilla's unit argument, e.g. " blocks", "°").</summary>
    public static Func<int, string> Suffix(string suffix) => v => v.ToString(CultureInfo.InvariantCulture) + (suffix ?? "");

    /// <summary>Named steps (vanilla tooltips such as Off / Medium quality / High quality); out-of-range values clamp.</summary>
    public static Func<int, string> Named(IReadOnlyList<string> names, int min = 0)
    {
        ArgumentNullException.ThrowIfNull(names);
        return v => names.Count == 0 ? Plain(v) : names[Math.Clamp(v - min, 0, names.Count - 1)];
    }

    /// <summary>Max FPS: the number, <paramref name="unlimited"/> at <paramref name="max"/> (vanilla 241).</summary>
    public static Func<int, string> MaxFps(string unlimited, int max = 241) => v => v >= max ? unlimited : Plain(v);

    /// <summary>Dynamic lights: "N unit", <paramref name="disabled"/> at 0.</summary>
    public static Func<int, string> Count(string unit, string disabled) => v => v == 0 ? disabled : Plain(v) + " " + unit;

    /// <summary>A value divided by <paramref name="divisor"/> with an "x" (mouse wheel sensitivity / 10, wireframe thickness / 2).</summary>
    public static Func<int, string> Multiplier(float divisor) => v => (v / divisor).ToString("0.##", CultureInfo.InvariantCulture) + "x";

    /// <summary>Render scale (resolution, far LOD bias): <c>v/100</c> "x (" area percent ")" like vanilla's tooltip.</summary>
    public static string Scale(int value)
    {
        float f = value / 100f;
        return f.ToString("0.##", CultureInfo.InvariantCulture) + "x (" + ((int)(f * f * 100f)).ToString(CultureInfo.InvariantCulture) + "%)";
    }

    /// <summary>GUI scale slider (vanilla stores 8 x GUIScale): as a percent of scale 1 (8 = 100%).</summary>
    public static string GuiScale(int value) => (value * 12.5f).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    /// <summary>View distance: "N blocks" (the template of vanilla's <c>createworld-worldheight</c>, "{0} blocks").</summary>
    public static Func<int, string> Template(string template)
        => v => string.Format(CultureInfo.InvariantCulture, string.IsNullOrEmpty(template) ? "{0}" : template, v);
}

/// <summary>Text helpers for vanilla's setting help texts (VTML).</summary>
public static class UixSettingsText
{
    private static readonly Regex HotkeyTag = new(@"<hk>\s*(?<code>[^<]*?)\s*</hk>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex BreakTag = new(@"<br\s*/?>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex AnyTag = new(@"<[^>]*>", RegexOptions.CultureInvariant);
    private static readonly Regex Spaces = new(@"[ \t]+", RegexOptions.CultureInvariant);
    private static readonly Regex Blank = new(@"\n{3,}", RegexOptions.CultureInvariant);

    /// <summary>
    /// Plain text from VTML: <c>&lt;br&gt;</c> becomes a line break, <c>&lt;hk&gt;code&lt;/hk&gt;</c> becomes
    /// <paramref name="hotkey"/>(code) (or the code when null / unknown), other tags are dropped, the common entities decoded,
    /// CR removed, runs of spaces collapsed, at most one empty line kept, trimmed.
    /// </summary>
    public static string StripVtml(string? vtml, Func<string, string?>? hotkey = null)
    {
        if (string.IsNullOrEmpty(vtml))
        {
            return "";
        }
        string s = vtml.Replace("\r", "", StringComparison.Ordinal);
        s = HotkeyTag.Replace(s, m =>
        {
            string code = m.Groups["code"].Value;
            return hotkey?.Invoke(code) ?? code;
        });
        s = BreakTag.Replace(s, "\n");
        s = AnyTag.Replace(s, "");
        s = s.Replace("&nbsp;", " ", StringComparison.Ordinal).Replace("&lt;", "<", StringComparison.Ordinal)
            .Replace("&gt;", ">", StringComparison.Ordinal).Replace("&quot;", "\"", StringComparison.Ordinal)
            .Replace("&amp;", "&", StringComparison.Ordinal);
        s = Spaces.Replace(s, " ");
        s = string.Join("\n", s.Split('\n').Select(l => l.Trim()));
        s = Blank.Replace(s, "\n\n");
        return s.Trim();
    }

    /// <summary>
    /// A one-line description from a plain help text: the first line, cut after its first sentence ('. ', '! ', '? ') when that
    /// leaves at least <paramref name="minLength"/> characters, then shortened to <paramref name="maxLength"/> with an ellipsis
    /// at a word boundary. Empty for null / blank.
    /// </summary>
    public static string ShortDescription(string? plain, int maxLength = 110, int minLength = 12)
    {
        if (string.IsNullOrWhiteSpace(plain))
        {
            return "";
        }
        string s = plain.Trim();
        int newline = s.IndexOf('\n');
        if (newline >= 0)
        {
            s = s[..newline].Trim();
        }
        for (int i = 0; i < s.Length - 1; i++)
        {
            if ((s[i] == '.' || s[i] == '!' || s[i] == '?') && s[i + 1] == ' ' && i + 1 >= minLength)
            {
                s = s[..(i + 1)];
                break;
            }
        }
        if (maxLength > 1 && s.Length > maxLength)
        {
            int cut = s.LastIndexOf(' ', maxLength - 1);
            s = (cut >= minLength ? s[..cut] : s[..(maxLength - 1)]).TrimEnd(' ', ',', ';', ':') + "…";
        }
        return s;
    }

    /// <summary>Whether <paramref name="help"/> says more than <paramref name="description"/> (then it is worth a tooltip).</summary>
    public static bool HasMoreThan(string? help, string? description)
        => !string.IsNullOrWhiteSpace(help) && !string.Equals(help.Trim(), (description ?? "").Trim(), StringComparison.Ordinal);
}

/// <summary>
/// Tracks settings that need a restart: each is pending while its current value differs from the value the game started with.
/// </summary>
public sealed class UixSettingsRestartTracker
{
    private readonly Dictionary<string, (string Label, string Baseline, string Current)> entries = new(StringComparer.Ordinal);

    /// <summary>Records the start value of <paramref name="id"/> (only the first call per id counts).</summary>
    public void Baseline(string id, string label, string? value)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (!entries.ContainsKey(id))
        {
            entries[id] = (label ?? id, value ?? "", value ?? "");
        }
    }

    /// <summary>Records a new value (an unknown id uses it as its baseline, so it is not pending).</summary>
    public void Changed(string id, string label, string? value)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (!entries.TryGetValue(id, out var e))
        {
            Baseline(id, label, value);
            return;
        }
        entries[id] = (label ?? e.Label, e.Baseline, value ?? "");
    }

    public bool IsPending(string id) => entries.TryGetValue(id, out var e) && e.Current != e.Baseline;

    public bool AnyPending => entries.Values.Any(e => e.Current != e.Baseline);

    /// <summary>Labels of the pending settings, in first-recorded order.</summary>
    public IReadOnlyList<string> PendingLabels => entries.Values.Where(e => e.Current != e.Baseline).Select(e => e.Label).ToArray();
}

/// <summary>One hotkey for the key-controls list (<c>HotkeyManager.HotKeys</c> entry).</summary>
/// <param name="Combination">The binding's text (<c>KeyCombination.ToString()</c>; "?" or empty = unbound).</param>
public sealed record UixHotkeyEntry(string Code, string Name, HotkeyType Type, string Combination);

/// <summary>A hotkey in a group with the names of the hotkeys bound to the same combination.</summary>
public sealed record UixHotkeyListItem(UixHotkeyEntry Entry, IReadOnlyList<string> ConflictsWith)
{
    public bool HasConflict => ConflictsWith.Count > 0;
}

/// <summary>A titled group of the key controls list (vanilla <c>LoadKeyCombinations</c>).</summary>
public sealed record UixHotkeyGroup(int Order, string Title, IReadOnlyList<UixHotkeyListItem> Items);

/// <summary>Grouping and conflict marking of the key controls (vanilla GuiCompositeSettings sortOrder / titles).</summary>
public static class UixHotkeyGrouping
{
    /// <summary>Vanilla's group order (index = order).</summary>
    public static IReadOnlyList<HotkeyType> SortOrder { get; } = new[]
    {
        HotkeyType.MovementControls, HotkeyType.MouseModifiers, HotkeyType.CharacterControls, HotkeyType.HelpAndOverlays,
        HotkeyType.GUIOrOtherControls, HotkeyType.InventoryHotkeys, HotkeyType.CreativeOrSpectatorTool, HotkeyType.CreativeTool,
        HotkeyType.DevTool, HotkeyType.MouseControls,
    };

    /// <summary>Vanilla's title language keys per order 0..8 (order 7 shares "Creative mode" with 6 and is merged into it).</summary>
    public static IReadOnlyList<string> TitleLangKeys { get; } = new[]
    {
        "Movement controls", "Mouse click modifiers", "Actions", "In-game Help and Overlays", "User interface & More", "Inventory hotkeys",
        "Creative mode", "Creative mode", "Debug and Macros",
    };

    public const int MouseModifiersOrder = 1;
    public const int CreativeToolOrder = 7;
    public const int CreativeOrSpectatorOrder = 6;
    public const int MouseControlsOrder = 9;

    /// <summary>The group order of a hotkey type (unknown types go to "User interface").</summary>
    public static int OrderOf(HotkeyType type)
    {
        for (int i = 0; i < SortOrder.Count; i++)
        {
            if (SortOrder[i] == type)
            {
                return i;
            }
        }
        return 4;
    }

    /// <summary>Whether a binding text means "unbound".</summary>
    public static bool IsUnbound(string? combination) => string.IsNullOrWhiteSpace(combination) || combination.Trim() == "?";

    /// <summary>
    /// The key-controls page groups: every type except mouse controls (they are on the mouse page) and, while the mouse click
    /// modifiers are locked to Sneak / Sprint (<paramref name="separateCtrl"/> false), the mouse modifiers. Creative tool keys
    /// join the "Creative mode" group. Conflicts are marked across all shown groups (unbound keys never conflict; in the mouse
    /// modifiers group a binding equal to Sneak / Sprint is not a conflict). <paramref name="title"/> maps a title language key to
    /// its text. Empty groups are dropped; hotkeys keep their registration order.
    /// </summary>
    public static IReadOnlyList<UixHotkeyGroup> KeyGroups(IReadOnlyList<UixHotkeyEntry> entries, bool separateCtrl, Func<string, string>? title = null)
    {
        ArgumentNullException.ThrowIfNull(entries);
        title ??= k => k;
        var buckets = new List<UixHotkeyEntry>[SortOrder.Count];
        for (int i = 0; i < buckets.Length; i++)
        {
            buckets[i] = new List<UixHotkeyEntry>();
        }
        foreach (UixHotkeyEntry e in entries)
        {
            int order = OrderOf(e.Type);
            if (order == MouseControlsOrder || (order == MouseModifiersOrder && !separateCtrl))
            {
                continue;
            }
            buckets[order == CreativeToolOrder ? CreativeOrSpectatorOrder : order].Add(e);
        }
        var shown = buckets.SelectMany(b => b).ToList();
        var groups = new List<UixHotkeyGroup>();
        for (int i = 0; i < buckets.Length; i++)
        {
            if (buckets[i].Count == 0)
            {
                continue;
            }
            groups.Add(new UixHotkeyGroup(i, title(TitleLangKeys[Math.Min(i, TitleLangKeys.Count - 1)]),
                buckets[i].Select(e => new UixHotkeyListItem(e, ConflictsOf(e, shown))).ToArray()));
        }
        return groups;
    }

    /// <summary>The mouse-controls hotkeys (primary / secondary / middle button) with conflicts among themselves.</summary>
    public static IReadOnlyList<UixHotkeyListItem> MouseControls(IReadOnlyList<UixHotkeyEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        UixHotkeyEntry[] mouse = entries.Where(e => OrderOf(e.Type) == MouseControlsOrder).ToArray();
        return mouse.Select(e => new UixHotkeyListItem(e, ConflictsOf(e, mouse))).ToArray();
    }

    /// <summary>Names of the other hotkeys in <paramref name="pool"/> bound to the same combination as <paramref name="entry"/>.</summary>
    public static IReadOnlyList<string> ConflictsOf(UixHotkeyEntry entry, IEnumerable<UixHotkeyEntry> pool)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(pool);
        if (IsUnbound(entry.Combination))
        {
            return Array.Empty<string>();
        }
        var names = new List<string>();
        foreach (UixHotkeyEntry other in pool)
        {
            if (ReferenceEquals(other, entry) || other.Code == entry.Code || !string.Equals(other.Combination, entry.Combination, StringComparison.Ordinal))
            {
                continue;
            }
            if (IsModifierMirror(entry, other) || IsModifierMirror(other, entry))
            {
                continue;
            }
            names.Add(other.Name);
        }
        return names;
    }

    /// <summary>Vanilla's exception: a mouse modifier (Shift-click / Ctrl-click) bound like Sneak / Sprint is intended.</summary>
    private static bool IsModifierMirror(UixHotkeyEntry modifier, UixHotkeyEntry other)
        => OrderOf(modifier.Type) == MouseModifiersOrder && (other.Code == "sneak" || other.Code == "sprint");
}

/// <summary>Geometry of the settings window (unscaled). Mirrored by the playground's <c>SETTINGS_WINDOW</c> block.</summary>
public static class UixSettingsWindowLayout
{
    /// <summary>Preferred window size (fits 1280 x 720 at GUI scale 1).</summary>
    public const float DefaultWidth = 880f;

    public const float DefaultHeight = 600f;

    /// <summary>The window never gets smaller than this (it may then exceed a tiny screen).</summary>
    public const float MinWidth = 640f;

    public const float MinHeight = 400f;

    /// <summary>Space kept free around the window on the screen.</summary>
    public const float ScreenMargin = 20f;

    /// <summary>Left column (search + page list + Back): the design width, the minimum of a measured column (<see cref="NavWidthFor"/>).</summary>
    public const float NavWidth = 184f;

    /// <summary>A measured left column never gets wider than this (a longer page title is ellipsized by the list itself).</summary>
    public const float NavMaxWidth = 248f;

    /// <summary>... nor wider than this share of the window width, so the rows keep their room in a narrow window.</summary>
    public const float NavMaxRatio = 0.3f;

    /// <summary>Gap between the left column and the content.</summary>
    public const float ColumnGap = 14f;

    public const float SearchHeight = 36f;

    /// <summary>Gap between the search box and the page list, and between the page list and Back.</summary>
    public const float NavGap = 10f;

    public const float BackHeight = 36f;

    /// <summary>Gap between the restart banner and the rows.</summary>
    public const float BannerGap = 10f;

    /// <summary>Section header line height and the gap above a section (not above the first).</summary>
    public const float SectionHeaderHeight = 26f;

    public const float SectionGap = 14f;

    /// <summary>Vertical padding inside a row, and the gap between rows.</summary>
    public const float RowPaddingY = 7f;

    public const float RowGap = 2f;

    /// <summary>Right-aligned control column, and the gap between the text and the control.</summary>
    public const float ControlWidth = 272f;

    public const float LabelGap = 16f;

    /// <summary>Gap between a row's label and its description.</summary>
    public const float DescriptionGap = 2f;

    /// <summary>Slider value label column inside the control column.</summary>
    public const float ValueLabelWidth = 92f;

    /// <summary>The widest a slider's value column grows to for a long unit text (<see cref="ValueColumn"/>); the track keeps the rest.</summary>
    public const float ValueLabelMaxWidth = 170f;

    /// <summary>Select / hotkey field width (right-aligned in the control column).</summary>
    public const float FieldWidth = 220f;

    /// <summary>A section header's label sits this far below its text rect's top (the header line's text baseline nudge).</summary>
    public const float HeaderTextOffsetY = 4f;

    /// <summary>The "no settings match" note sits this far below the top of the rows area.</summary>
    public const float NoResultsTop = 8f;

    /// <summary>A Save / Revert bar's height (Md buttons 36 + 6 above and below) and its gap above (to the rows).</summary>
    public const float ActionBarHeight = 48f;

    public const float ActionBarGap = 8f;

    /// <summary>The bar's inner horizontal padding (status text and buttons).</summary>
    public const float ActionBarPaddingX = 12f;

    /// <summary>Gap between a stacked row's text block and its full-width field (<see cref="UixSettingsLayoutItem.Stacked"/>).</summary>
    public const float StackedGap = 6f;

    /// <summary>
    /// Visible lines of a multi-line field: the text's lines plus <see cref="MultiLineHeadroomLines"/> (room to type and for wrapped lines),
    /// at least <see cref="MultiLineMinLines"/>, at most <see cref="MultiLineMaxLines"/> unless the text itself is longer.
    /// </summary>
    public const int MultiLineMinLines = 4;

    public const int MultiLineMaxLines = 16;

    public const int MultiLineHeadroomLines = 3;

    /// <summary>The reset button's size (square: a ghost Sm icon button, 28 like a close button) and the room it takes at the left of the control column (+ 8 gap).</summary>
    public const float ResetSize = 28f;

    public const float ResetSlot = 36f;

    /// <summary>The window size for a screen of <paramref name="screenWidth"/> x <paramref name="screenHeight"/> (unscaled).</summary>
    public static (float Width, float Height) Size(float screenWidth, float screenHeight)
    {
        float w = float.IsFinite(screenWidth) ? screenWidth - 2f * ScreenMargin : DefaultWidth;
        float h = float.IsFinite(screenHeight) ? screenHeight - 2f * ScreenMargin : DefaultHeight;
        return (MathF.Floor(Math.Clamp(w, MinWidth, DefaultWidth)), MathF.Floor(Math.Clamp(h, MinHeight, DefaultHeight)));
    }

    /// <summary>
    /// The saved dialog position (vanilla <c>SetDialogPosition</c>: unscaled top-left, whole pixels) that keeps a dragged
    /// (Movable) window where it is across a rebuild: the current absolute top-left (<paramref name="absX"/>,
    /// <paramref name="absY"/>, scaled pixels) unscaled by <paramref name="guiScale"/> (&lt;= 0 / NaN → 1), then clamped so
    /// the whole <paramref name="width"/> x <paramref name="height"/> window (unscaled, the NEW size) stays on the unscaled
    /// screen with <see cref="ScreenMargin"/> (<see cref="UixWorldMapSizing.ClampPosition"/>; a window larger than the
    /// screen sits at the margin). Non-finite input → <c>null</c> (let the window centre itself).
    /// </summary>
    public static (int X, int Y)? KeepPosition(double absX, double absY, double guiScale, double width, double height,
        double screenWidth, double screenHeight)
    {
        if (!double.IsFinite(absX) || !double.IsFinite(absY))
        {
            return null;
        }
        double scale = UixPixel.SafeScale(guiScale);
        (double x, double y) = UixWorldMapSizing.ClampPosition(absX / scale, absY / scale, width, height, screenWidth, screenHeight,
            ScreenMargin);
        if (!double.IsFinite(x) || !double.IsFinite(y))
        {
            return null;
        }
        return ((int)UixPixel.RoundHalfUp(x), (int)UixPixel.RoundHalfUp(y));
    }

    /// <summary>
    /// The left column width for a page list that needs <paramref name="preferred"/> to show every title in full (the measured list,
    /// <c>UixTabs.PreferredVerticalWidth</c>; rounded up) in a window <paramref name="windowWidth"/> wide: at least <see cref="NavWidth"/>
    /// (the design width is a minimum), at most <see cref="NavMaxWidth"/> and <see cref="NavMaxRatio"/> of the window. Non-finite or
    /// &lt;= 0 <paramref name="preferred"/> = not measured: <see cref="NavWidth"/>.
    /// </summary>
    public static float NavWidthFor(float windowWidth, float preferred)
    {
        if (!float.IsFinite(preferred) || preferred <= 0f)
        {
            return NavWidth;
        }
        float window = float.IsFinite(windowWidth) && windowWidth > 0f ? windowWidth : 0f;
        float max = Math.Max(NavWidth, Math.Min(NavMaxWidth, UixPixel.RoundHalfUp(window * NavMaxRatio)));
        return Math.Clamp(MathF.Ceiling(preferred), NavWidth, max);
    }

    /// <summary>
    /// The window geometry for a screen size (unscaled), relative to the window's top-left. <paramref name="navPreferred"/>: the width
    /// the page list needs (0 = not measured), see <see cref="NavWidthFor"/>.
    /// </summary>
    public static UixSettingsWindowGeometry Compute(float screenWidth, float screenHeight, float navPreferred = 0f)
    {
        (float width, float height) = Size(screenWidth, screenHeight);
        return ComputeForSize(width, height, navPreferred);
    }

    /// <summary>
    /// The window geometry for a window of <paramref name="width"/> x <paramref name="height"/> (unscaled, used as given), relative to
    /// its top-left. <see cref="Compute"/> sizes the window from the screen first; the main menu sizes it with
    /// <see cref="UixMainMenuSettingsLayout"/>. The left column is <see cref="NavWidthFor"/> (<paramref name="navPreferred"/> 0 =
    /// <see cref="NavWidth"/>); the content takes the rest.
    /// </summary>
    public static UixSettingsWindowGeometry ComputeForSize(float width, float height, float navPreferred = 0f)
    {
        float pad = UixDialogShellLayout.Padding;
        float top = UixDialogShellLayout.ContentTop;
        float bottom = height - pad;
        float navW = NavWidthFor(width, navPreferred);
        var search = new UixRect(pad, top, navW, SearchHeight);
        var back = new UixRect(pad, bottom - BackHeight, navW, BackHeight);
        float navTop = search.Bottom + NavGap;
        var nav = new UixRect(pad, navTop, navW, Math.Max(0f, back.Y - NavGap - navTop));
        float contentX = pad + navW + ColumnGap;
        var content = new UixRect(contentX, top, Math.Max(0f, width - pad - contentX), Math.Max(0f, bottom - top));
        return new UixSettingsWindowGeometry(width, height, search, nav, back, content);
    }

    /// <summary>The rows' viewport below a banner of <paramref name="bannerHeight"/> (0 = no banner) in the content area.</summary>
    public static UixRect Viewport(UixRect content, float bannerHeight)
    {
        if (!(bannerHeight > 0f))
        {
            return content;
        }
        float offset = Math.Min(content.Height, bannerHeight + BannerGap);
        return new UixRect(content.X, content.Y + offset, content.Width, content.Height - offset);
    }

    /// <summary>
    /// The rows' viewport and the Save / Revert bar: the bar (<paramref name="barHeight"/>, 0 = none) is pinned to the bottom of
    /// <paramref name="content"/>, the rows fill the rest below the banner with <see cref="ActionBarGap"/> above the bar. No bar: the
    /// viewport of <see cref="Viewport"/> and an empty bar rect.
    /// </summary>
    public static (UixRect Viewport, UixRect Bar) ViewportWithBar(UixRect content, float bannerHeight, float barHeight)
    {
        UixRect viewport = Viewport(content, bannerHeight);
        if (!(barHeight > 0f) || !float.IsFinite(barHeight))
        {
            return (viewport, default(UixRect));
        }
        float bar = Math.Min(barHeight, viewport.Height);
        float rows = Math.Max(0f, viewport.Height - bar - ActionBarGap);
        return (viewport with { Height = rows }, new UixRect(viewport.X, viewport.Y + viewport.Height - bar, viewport.Width, bar));
    }

    /// <summary>
    /// The visible lines of a multi-line field for <paramref name="text"/> (see <see cref="MultiLineMinLines"/>): lines (\n, \r\n, \r) +
    /// headroom, clamped to min .. max. A text longer than the cap keeps every line plus one: the field (vanilla's text area does not scroll
    /// and is limited to the lines it shows) must never cut a value, so such a field grows and the page scrolls instead.
    /// </summary>
    public static int MultiLineLines(string? text) => MultiLineVisibleLines(TextLines(text));

    /// <summary>
    /// The visible lines of a multi-line field whose content takes <paramref name="contentLines"/> lines (as wrapped by the field, or counted
    /// by line breaks): + <see cref="MultiLineHeadroomLines"/>, clamped to <see cref="MultiLineMinLines"/> .. <see cref="MultiLineMaxLines"/>; a
    /// content at or above the cap keeps every line + 1 (never cut).
    /// </summary>
    public static int MultiLineVisibleLines(int contentLines)
    {
        int lines = Math.Max(1, contentLines);
        if (lines >= MultiLineMaxLines)
        {
            return lines + 1;
        }
        return Math.Clamp(lines + MultiLineHeadroomLines, MultiLineMinLines, MultiLineMaxLines);
    }

    /// <summary>Lines of <paramref name="text"/> by its line breaks (\n, \r\n, \r); 1 for null / empty.</summary>
    public static int TextLines(string? text)
    {
        int lines = 1;
        if (!string.IsNullOrEmpty(text))
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\n' || (text[i] == '\r' && (i + 1 >= text.Length || text[i + 1] != '\n')))
                {
                    lines++;
                }
            }
        }
        return lines;
    }

    /// <summary>
    /// A multi-line field's height (unscaled): <paramref name="lines"/> x <paramref name="lineHeight"/> + the editor insets
    /// (<paramref name="insetsY"/>, top + bottom), rounded up to a whole even unit (§7.1). Non-finite / negative inputs count as 0.
    /// </summary>
    public static float MultiLineFieldHeight(int lines, float lineHeight, float insetsY)
    {
        float lh = float.IsFinite(lineHeight) && lineHeight > 0f ? lineHeight : 0f;
        float ins = float.IsFinite(insetsY) && insetsY > 0f ? insetsY : 0f;
        float h = MathF.Ceiling(Math.Max(0, lines) * lh + ins);
        return h % 2f == 0f ? h : h + 1f;
    }

    /// <summary>
    /// The value column of a slider row: <see cref="ValueLabelWidth"/>, widened to its widest text (unscaled) so the text never runs over the
    /// track, up to <see cref="ValueLabelMaxWidth"/>.
    /// </summary>
    public static float ValueColumn(float widestText)
        => float.IsFinite(widestText) ? Math.Clamp(MathF.Ceiling(widestText), ValueLabelWidth, ValueLabelMaxWidth) : ValueLabelWidth;

    /// <summary>Width left for a row's label and description in rows <paramref name="rowWidth"/> wide.</summary>
    public static float TextWidth(float rowWidth) => Math.Max(0f, rowWidth - ControlWidth - LabelGap);

    /// <summary>
    /// Lays out section headers and rows top-down in rows <paramref name="width"/> wide. A header takes
    /// <see cref="SectionHeaderHeight"/> (plus <see cref="SectionGap"/> above unless first); a row is as tall as its text block or
    /// control (whichever is taller) plus <see cref="RowPaddingY"/> above and below, rows <see cref="RowGap"/> apart. Text sits
    /// at the row's left, the control right-aligned in the control column and vertically centred. An <see cref="UixSettingsLayoutItem.FullWidth"/>
    /// item (notes) uses the whole width for its text and has no control.
    /// </summary>
    public static UixSettingsRowsLayout LayoutRows(IReadOnlyList<UixSettingsLayoutItem> items, float width)
    {
        ArgumentNullException.ThrowIfNull(items);
        width = float.IsFinite(width) ? Math.Max(0f, width) : 0f;
        float textWidth = TextWidth(width);
        var placed = new UixSettingsRowGeometry[items.Count];
        float y = 0f;
        bool previousWasRow = false;
        for (int i = 0; i < items.Count; i++)
        {
            UixSettingsLayoutItem item = items[i];
            if (item.IsHeader)
            {
                if (i > 0)
                {
                    y += SectionGap;
                }
                var header = new UixRect(0f, y, width, SectionHeaderHeight);
                placed[i] = new UixSettingsRowGeometry(header, header, default(UixRect));
                y += SectionHeaderHeight;
                previousWasRow = false;
                continue;
            }
            if (previousWasRow)
            {
                y += RowGap;
            }
            // NaN-safe: Math.Max(0, NaN) is NaN, which would poison every following row.
            float text = float.IsFinite(item.TextHeight) ? Math.Max(0f, item.TextHeight) : 0f;
            if (item.Stacked)
            {
                // Text block on top (full width less the reserve on its right), the field spanning the row below it.
                float field = float.IsFinite(item.ControlHeight) ? Math.Max(0f, item.ControlHeight) : 0f;
                float reserve = float.IsFinite(item.TextReserve) ? Math.Clamp(item.TextReserve, 0f, width) : 0f;
                var stackedRow = new UixRect(0f, y, width, text + StackedGap + field + 2f * RowPaddingY);
                var stackedText = new UixRect(0f, y + RowPaddingY, width - reserve, text);
                var stackedField = new UixRect(0f, y + RowPaddingY + text + StackedGap, width, field);
                placed[i] = new UixSettingsRowGeometry(stackedRow, stackedText, stackedField);
                y += stackedRow.Height;
                previousWasRow = true;
                continue;
            }
            float control = item.FullWidth || !float.IsFinite(item.ControlHeight) ? 0f : Math.Max(0f, item.ControlHeight);
            float inner = Math.Max(text, control);
            var row = new UixRect(0f, y, width, inner + 2f * RowPaddingY);
            var textRect = new UixRect(0f, y + RowPaddingY + (inner - text) * 0.5f, item.FullWidth ? width : textWidth, text);
            float controlWidth = Math.Min(ControlWidth, Math.Max(0f, item.ControlWidth > 0f ? item.ControlWidth : ControlWidth));
            UixRect controlRect = item.FullWidth ? default(UixRect)
                : new UixRect(width - controlWidth, y + RowPaddingY + (inner - control) * 0.5f, controlWidth, control);
            placed[i] = new UixSettingsRowGeometry(row, textRect, controlRect);
            y += row.Height;
            previousWasRow = true;
        }
        return new UixSettingsRowsLayout(placed, y);
    }
}

/// <summary>Window geometry (unscaled, window coordinates).</summary>
public readonly record struct UixSettingsWindowGeometry(float Width, float Height, UixRect Search, UixRect Nav, UixRect Back, UixRect Content);

/// <summary>Input of <see cref="UixSettingsWindowLayout.LayoutRows"/>: a section header, or a row with its measured heights.</summary>
/// <param name="ControlWidth">The control's width (right-aligned; 0 = the whole control column).</param>
/// <param name="Stacked">Text block on top, the control spanning the whole row below it (<see cref="UixSettingsWindowLayout.StackedGap"/> between).</param>
/// <param name="TextReserve">Stacked: room kept free right of the text block (e.g. a reset button).</param>
public readonly record struct UixSettingsLayoutItem(bool IsHeader, float TextHeight, float ControlHeight, float ControlWidth = 0f, bool FullWidth = false,
    bool Stacked = false, float TextReserve = 0f)
{
    /// <summary>A stacked row (multi-line fields): text on top, the <paramref name="controlHeight"/> field across the row below.</summary>
    public static UixSettingsLayoutItem StackedRow(float textHeight, float controlHeight, float textReserve = 0f)
        => new(false, textHeight, controlHeight, 0f, false, true, textReserve);

    public static UixSettingsLayoutItem Header() => new(true, 0f, 0f);

    public static UixSettingsLayoutItem Row(float textHeight, float controlHeight, float controlWidth = 0f) => new(false, textHeight, controlHeight, controlWidth);

    public static UixSettingsLayoutItem Note(float textHeight) => new(false, textHeight, 0f, 0f, true);
}

/// <summary>A placed header / row: the whole row, the text block and the control (empty for headers and notes).</summary>
public readonly record struct UixSettingsRowGeometry(UixRect Row, UixRect Text, UixRect Control);

/// <summary>Result of <see cref="UixSettingsWindowLayout.LayoutRows"/>: one geometry per item and the total height.</summary>
public sealed record UixSettingsRowsLayout(IReadOnlyList<UixSettingsRowGeometry> Items, float Height);
