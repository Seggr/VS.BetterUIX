using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

// The main menu's "movie credits" column (FEAT-0057 c6, user decision 2026-12-07; playground approved 2026-12-08): a curated,
// film-style roll read from the mod's data file (assets/betteruix/config/mainmenu-credits.json) with a title card, department
// headings, two-column role / name rows (stacked, role over names, in the narrow column), a sub-heading per translator language and
// a linear fade band at both edges. Pure logic
// only (data model, JSON parsing, line building, word wrap, layout, fade); the mod draws it (BetterUIX/Vanilla/MainMenu).
// Playground mirror: playground/js/mainmenu-credits-consts.js (CREDITS_MOVIE, CREDITS_MOVIE_SIZE, CREDITS_MOVIE_WEIGHT,
// CREDITS_MOVIE_STYLE, MAIN_MENU_CREDITS_STYLE_CLASSES; creditsMovieLines, creditsWrap, creditsMovieLayout, creditsFadeBand,
// creditsBandAlpha, creditsMovieColors), ported 1:1.

/// <summary>One credits row of the data file: an optional role and the names sharing it.</summary>
/// <param name="Role">The role text as written in the file (may be empty: a name-only row).</param>
/// <param name="Names">The names as written in the file (entries that were not strings read as empty).</param>
public sealed record UixCreditsRow(string Role, IReadOnlyList<string> Names);

/// <summary>A sub-group of a section (the translators' languages): a sub-heading and its rows.</summary>
public sealed record UixCreditsGroup(string Subheading, IReadOnlyList<UixCreditsRow> Rows);

/// <summary>A department section: heading, the vanilla section its names come from, rows and / or groups (rows first).</summary>
public sealed record UixCreditsSection(string Heading, string From, IReadOnlyList<UixCreditsRow> Rows, IReadOnlyList<UixCreditsGroup> Groups);

/// <summary>A vanilla name deliberately left out of the roll, with the reason (e.g. a bot account).</summary>
public sealed record UixCreditsOmission(string Name, string From, string Reason);

/// <summary>
/// The curated credits data file (<c>assets/betteruix/config/mainmenu-credits.json</c>, shipped next to the mod dll):
/// <c>{ version, game, about, title: { title, subtitle }, sections: [ { heading, from, rows: [ { role?, names: [] } ] } |
/// { heading, from, groups: [ { subheading, rows: [ { names: [] } ] } ] } ], omitted: [ { name, from, reason } ] }</c>.
/// Parsing is lenient about content (a missing or mistyped field reads as empty) and strict about shape (invalid JSON or a
/// non-object root is no document). Texts are kept as written; <see cref="UixCreditsMovieLayout.Lines"/> trims them.
/// </summary>
public sealed record UixCreditsData(
    int Version,
    string Game,
    string Title,
    string Subtitle,
    IReadOnlyList<UixCreditsSection> Sections,
    IReadOnlyList<UixCreditsOmission> Omitted)
{
    /// <summary>The data file's path relative to the mod folder (the dll's directory), '/' separated.</summary>
    public const string RelativePath = "assets/betteruix/config/mainmenu-credits.json";

    /// <summary>The only <see cref="Version"/> this loader understands; any other is treated as invalid (fallback).</summary>
    public const int SupportedVersion = 1;

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>True when <see cref="Version"/> is <see cref="SupportedVersion"/>.</summary>
    public bool IsSupported => Version == SupportedVersion;

    /// <summary>
    /// Parses <paramref name="json"/>; null for null / blank text, invalid JSON or a root that is not an object. A missing or
    /// non-integer <c>version</c> reads as 0 (unsupported).
    /// </summary>
    public static UixCreditsData? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json, DocumentOptions);
            JsonElement root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }
            int version = root.TryGetProperty("version", out JsonElement v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int n) ? n : 0;
            JsonElement title = Property(root, "title");
            var sections = new List<UixCreditsSection>();
            foreach (JsonElement s in Array(root, "sections"))
            {
                var groups = new List<UixCreditsGroup>();
                foreach (JsonElement g in Array(s, "groups"))
                {
                    groups.Add(new UixCreditsGroup(Text(g, "subheading"), Rows(g)));
                }
                sections.Add(new UixCreditsSection(Text(s, "heading"), Text(s, "from"), Rows(s), groups));
            }
            var omitted = new List<UixCreditsOmission>();
            foreach (JsonElement o in Array(root, "omitted"))
            {
                omitted.Add(new UixCreditsOmission(Text(o, "name"), Text(o, "from"), Text(o, "reason")));
            }
            return new UixCreditsData(version, Text(root, "game"), Text(title, "title"), Text(title, "subtitle"), sections, omitted);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static List<UixCreditsRow> Rows(JsonElement owner)
    {
        var rows = new List<UixCreditsRow>();
        foreach (JsonElement r in Array(owner, "rows"))
        {
            var names = new List<string>();
            foreach (JsonElement name in Array(r, "names"))
            {
                names.Add(name.ValueKind == JsonValueKind.String ? name.GetString() ?? string.Empty : string.Empty);
            }
            rows.Add(new UixCreditsRow(Text(r, "role"), names));
        }
        return rows;
    }

    private static JsonElement Property(JsonElement owner, string name)
        => owner.ValueKind == JsonValueKind.Object && owner.TryGetProperty(name, out JsonElement value) ? value : default;

    private static string Text(JsonElement owner, string name)
    {
        JsonElement value = Property(owner, name);
        return value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
    }

    private static IEnumerable<JsonElement> Array(JsonElement owner, string name)
    {
        JsonElement value = Property(owner, name);
        if (value.ValueKind != JsonValueKind.Array)
        {
            yield break;
        }
        foreach (JsonElement item in value.EnumerateArray())
        {
            yield return item;
        }
    }
}

/// <summary>What a movie-credits line is (playground <c>kind</c>).</summary>
public enum UixCreditsMovieKind
{
    /// <summary>The title card's title ("Vintage Story"), centred.</summary>
    Title,

    /// <summary>The title card's subtitle ("by Anego Studios"), centred.</summary>
    Subtitle,

    /// <summary>A department heading, centred.</summary>
    Heading,

    /// <summary>A group sub-heading (translator language), centred.</summary>
    Subheading,

    /// <summary>A role / name row: the role right-aligned left of the gutter (first name of a role only), the name left-aligned right of it.</summary>
    Credit,

    /// <summary>A name without a role, centred.</summary>
    Name,
}

/// <summary>
/// The text parts of the column, in style-class order (<see cref="UixMainMenuStyles.CreditsClasses"/>): each has its own style class,
/// text size (<see cref="UixCreditsMovieSize"/>) and weight (<see cref="UixCreditsMovieWeight"/>).
/// </summary>
public enum UixCreditsMoviePart
{
    Title,
    Subtitle,
    Heading,
    Subheading,
    Role,
    Name,
}

/// <summary>
/// One line of the roll. <see cref="UixCreditsMovieKind.Credit"/> lines carry <see cref="Role"/> (empty except on the first name of
/// a role: <see cref="RoleStart"/>) and <see cref="Name"/>; every other kind carries <see cref="Text"/>. <see cref="Language"/>: for a
/// translator's name the game language code of the group, when that language has a script of its own (<see cref="UixCreditsTexts.LanguageCode"/>).
/// </summary>
public readonly record struct UixCreditsMovieLine(UixCreditsMovieKind Kind, string Text, string Role = "", string Name = "", bool RoleStart = false,
    string? Language = null);

/// <summary>
/// Splits one text of a line into the lines it is drawn as, none wider than <paramref name="maxWidth"/> device px where it can be split
/// (<see cref="UixCreditsLineBreak.Wrap"/> with the font of that text).
/// </summary>
public delegate IReadOnlyList<string> UixCreditsWrap(UixCreditsMovieLine line, UixCreditsMoviePart part, string text, float maxWidth);

/// <summary>
/// The credits' fixed texts in the loaded language. The data file and the game's credits are English; a text's lang key is made from that
/// English text (<see cref="Slug"/>), and a text without a key stays as it is. Only the subtitle, headings, roles and translator languages
/// are looked up: never a name, never the title. A translation that differs from the English text in capitals only (one key serves the data
/// file's "Former contributors" and the game's "Former Contributors") leaves the text as its source has it. Pure: the lookup is <see cref="UixLang.Template(string, string)"/> in the mod.
/// </summary>
public static class UixCreditsTexts
{
    public const string SubtitleKey = "betteruix:credits-subtitle";
    public const string HeadingPrefix = "betteruix:credits-heading-";
    public const string RolePrefix = "betteruix:credits-role-";
    public const string LanguagePrefix = "betteruix:credits-language-";

    /// <summary>Lower case; each run of characters other than a-z and 0-9 is one "-", none at the ends.</summary>
    public static string Slug(string? text)
    {
        var slug = new StringBuilder();
        bool gap = false;
        foreach (char raw in text ?? "")
        {
            char c = char.ToLowerInvariant(raw);
            if (c is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
            {
                if (gap && slug.Length > 0)
                {
                    slug.Append('-');
                }
                gap = false;
                slug.Append(c);
            }
            else
            {
                gap = true;
            }
        }
        return slug.ToString();
    }

    /// <summary>The movie lines with their fixed texts from <paramref name="lookup"/>(key, English text).</summary>
    public static IReadOnlyList<UixCreditsMovieLine> Translate(IReadOnlyList<UixCreditsMovieLine> lines, Func<string, string, string?> lookup)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(lookup);
        var result = new UixCreditsMovieLine[lines.Count];
        for (int i = 0; i < result.Length; i++)
        {
            UixCreditsMovieLine line = lines[i];
            result[i] = line.Kind switch
            {
                UixCreditsMovieKind.Subtitle => line with { Text = Ask(lookup, SubtitleKey, line.Text) },
                UixCreditsMovieKind.Heading => line with { Text = AskBySlug(lookup, HeadingPrefix, line.Text) },
                UixCreditsMovieKind.Subheading => line with { Text = AskBySlug(lookup, LanguagePrefix, line.Text) },
                UixCreditsMovieKind.Credit when !string.IsNullOrEmpty(line.Role) => line with { Role = AskBySlug(lookup, RolePrefix, line.Role) },
                _ => line,
            };
        }
        return result;
    }

    /// <summary>The plain list (<see cref="UixCreditsText.Parse"/>) with its headings from <paramref name="lookup"/>(key, English text).</summary>
    public static IReadOnlyList<UixCreditLine> Translate(IReadOnlyList<UixCreditLine> lines, Func<string, string, string?> lookup)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(lookup);
        var result = new UixCreditLine[lines.Count];
        for (int i = 0; i < result.Length; i++)
        {
            UixCreditLine line = lines[i];
            result[i] = line.Kind == UixCreditLineKind.Heading ? line with { Text = AskBySlug(lookup, HeadingPrefix, line.Text) } : line;
        }
        return result;
    }

    /// <summary>The game language code behind a translator group's English sub-heading, or null for a language without a script of its own.</summary>
    public static string? LanguageCode(string? subheading) => Slug(subheading) switch
    {
        "arabic" => "ar",
        "chinese-simplified" => "zh-cn",
        "chinese-traditional" => "zh-tw",
        "japanese" => "ja",
        "korean" => "ko",
        "thai" => "th",
        _ => null,
    };

    private static string AskBySlug(Func<string, string, string?> lookup, string prefix, string english)
        => Slug(english) is { Length: > 0 } slug ? Ask(lookup, prefix + slug, english) : english;

    private static string Ask(Func<string, string, string?> lookup, string key, string english)
        => lookup(key, english) is { } text && !string.IsNullOrWhiteSpace(text) && !string.Equals(text, english, StringComparison.OrdinalIgnoreCase)
            ? text : english;
}

/// <summary>
/// Lines read once and shown in the loaded language: translated again only when the language changed (the menu lives on across a world join,
/// which loads the configured language). The same list instance until then, so a renderer lays out again when it gets another one.
/// </summary>
public sealed class UixCreditsTranslation<T>
{
    private readonly Func<IReadOnlyList<T>, IReadOnlyList<T>> translate;
    private IReadOnlyList<T>? shown;
    private string? shownLanguage;

    /// <param name="source">The English lines.</param>
    /// <param name="translate">The lines in the language loaded at that moment.</param>
    public UixCreditsTranslation(IReadOnlyList<T> source, Func<IReadOnlyList<T>, IReadOnlyList<T>> translate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(translate);
        Source = source;
        this.translate = translate;
    }

    /// <summary>The English lines.</summary>
    public IReadOnlyList<T> Source { get; }

    /// <summary>The lines while <paramref name="language"/> is the loaded one.</summary>
    public IReadOnlyList<T> For(string? language)
    {
        if (shown is null || language != shownLanguage)
        {
            shown = Source.Count == 0 ? Source : translate(Source);
            shownLanguage = language;
        }
        return shown;
    }
}

/// <summary>
/// A laid-out line (device px, whole px, relative to the content top). Centred kinds: <see cref="Text"/> (wrapped lines,
/// <see cref="LineHeight"/> apart). <see cref="UixCreditsMovieKind.Credit"/>: <see cref="Role"/> right-aligned in
/// <c>[0, column RoleRight]</c> starting <see cref="RoleTop"/> down (<see cref="RoleLineHeight"/> apart) and <see cref="Name"/>
/// left-aligned in <c>[column NameLeft, width]</c> starting <see cref="NameTop"/> down (<see cref="NameLineHeight"/> apart); the
/// others are empty / 0. In a stacked column (<see cref="UixCreditsMovieColumn.Stacked"/>) both are centred across the whole width:
/// the role from the line top (<see cref="RoleTop"/> 0), the name <see cref="NameTop"/> below (under the role and
/// <see cref="UixCreditsMovieLayout.StackedRoleGap"/>; 0 without a role).
/// </summary>
public sealed record UixCreditsMovieLaidLine(
    UixCreditsMovieLine Line,
    float Top,
    float Height,
    IReadOnlyList<string> Text,
    float LineHeight,
    IReadOnlyList<string> Role,
    IReadOnlyList<string> Name,
    float RoleTop,
    float RoleLineHeight,
    float NameLineHeight,
    float NameTop = 0f);

/// <summary>
/// The laid-out column: the lines (tops ascending), the content <see cref="Height"/>, the column <see cref="Width"/>, the role
/// column's right edge, the name column's left edge and the gutter between them (device px). <see cref="Stacked"/>: roles stacked
/// over names, both centred (narrow column; <see cref="RoleRight"/> = <see cref="Width"/>, <see cref="NameLeft"/> and
/// <see cref="Gutter"/> 0).
/// </summary>
public sealed record UixCreditsMovieColumn(IReadOnlyList<UixCreditsMovieLaidLine> Lines, float Height, float Width, float RoleRight,
    float NameLeft, float Gutter, bool Stacked = false);

/// <summary>
/// Geometry, gaps and fade of the movie-credits column (playground <c>CREDITS_MOVIE</c>) and its pure functions. Lengths are unscaled
/// px (times the GUI scale). Line heights are the pitch of one text line of that part (wrapped text stacks at it); gaps sit between
/// parts. In the narrow column (<see cref="NarrowColumnWidth"/>, <see cref="UixMainMenuCreditsMode.Narrow"/>) a credit row stacks
/// its role over its names (<see cref="StackedRoleGap"/> between them). The fade band is <see cref="FadeBandRows"/> name lines tall at each edge (capped at half the column) and runs linearly from
/// fully opaque on its inner side to <see cref="FadeEdgeAlpha"/> at the edge. The scroll speed and loop stay
/// <see cref="UixCreditsRoll.ScrollSpeed"/> / <see cref="UixCreditsRoll.ContentTop"/>.
/// </summary>
public static class UixCreditsMovieLayout
{
    /// <summary>The column width (= <see cref="UixMainMenuScreenLayout.CreditsWidth"/>, the source; mirrored here for the playground block).</summary>
    public const float ColumnWidth = UixMainMenuScreenLayout.CreditsWidth;

    /// <summary>The narrow column width (= <see cref="UixMainMenuScreenLayout.CreditsNarrowWidth"/>, the source; mirrored here for the
    /// playground block): too narrow for role and name side by side, so credit rows stack (<see cref="Layout"/> with <c>stacked</c>).</summary>
    public const float NarrowColumnWidth = UixMainMenuScreenLayout.CreditsNarrowWidth;

    /// <summary>Space between the role column and the name column, centred in the column.</summary>
    public const float Gutter = 24f;

    public const float TitleLineHeight = 40f;
    public const float SubtitleLineHeight = 24f;
    public const float HeadingLineHeight = 32f;
    public const float SubheadingLineHeight = 24f;
    public const float NameLineHeight = 24f;
    public const float RoleLineHeight = 20f;

    /// <summary>Space between the title card and the first heading.</summary>
    public const float TitleGap = 56f;

    /// <summary>Space above every other heading.</summary>
    public const float SectionGap = 48f;

    /// <summary>Space under a heading.</summary>
    public const float HeadingGap = 10f;

    /// <summary>Space above a sub-heading.</summary>
    public const float GroupGap = 16f;

    /// <summary>Space under a sub-heading.</summary>
    public const float SubheadingGap = 2f;

    /// <summary>Space above the first name of a role (and above a name-only line after a role row).</summary>
    public const float RoleGap = 8f;

    /// <summary>Stacked (narrow) column only: space between a role and the first name under it.</summary>
    public const float StackedRoleGap = 2f;

    /// <summary>Height of each fade band in name lines (<see cref="NameLineHeight"/>).</summary>
    public const float FadeBandRows = 9f;

    /// <summary>Opacity at the very edge of the column.</summary>
    public const float FadeEdgeAlpha = 0.1f;

    /// <summary>The style-class part a line kind draws its <see cref="UixCreditsMovieLine.Text"/> with (Credit: its name part).</summary>
    public static UixCreditsMoviePart PartOf(UixCreditsMovieKind kind) => kind switch
    {
        UixCreditsMovieKind.Title => UixCreditsMoviePart.Title,
        UixCreditsMovieKind.Subtitle => UixCreditsMoviePart.Subtitle,
        UixCreditsMovieKind.Heading => UixCreditsMoviePart.Heading,
        UixCreditsMovieKind.Subheading => UixCreditsMoviePart.Subheading,
        _ => UixCreditsMoviePart.Name,
    };

    /// <summary>
    /// The data file as lines in roll order (playground <c>creditsMovieLines</c>): the title card, then per section its heading and
    /// body. A row with a role becomes one <see cref="UixCreditsMovieKind.Credit"/> line per name (the role on the first only,
    /// <see cref="UixCreditsMovieLine.RoleStart"/>); a row without one becomes centred <see cref="UixCreditsMovieKind.Name"/> lines. Groups
    /// follow the section's rows, each under its sub-heading. Texts are trimmed; empty texts are skipped; a section or group without
    /// names is dropped (with its heading). Null: no lines.
    /// </summary>
    public static IReadOnlyList<UixCreditsMovieLine> Lines(UixCreditsData? data)
    {
        var lines = new List<UixCreditsMovieLine>();
        if (data is null)
        {
            return lines;
        }
        string title = Trim(data.Title);
        string subtitle = Trim(data.Subtitle);
        if (title.Length > 0)
        {
            lines.Add(new UixCreditsMovieLine(UixCreditsMovieKind.Title, title));
        }
        if (subtitle.Length > 0)
        {
            lines.Add(new UixCreditsMovieLine(UixCreditsMovieKind.Subtitle, subtitle));
        }
        foreach (UixCreditsSection? section in data.Sections ?? System.Array.Empty<UixCreditsSection>())
        {
            if (section is null)
            {
                continue;
            }
            var body = new List<UixCreditsMovieLine>();
            AddRows(body, section.Rows);
            foreach (UixCreditsGroup? group in section.Groups ?? System.Array.Empty<UixCreditsGroup>())
            {
                if (group is null)
                {
                    continue;
                }
                var groupLines = new List<UixCreditsMovieLine>();
                string sub = Trim(group.Subheading);
                AddRows(groupLines, group.Rows, UixCreditsTexts.LanguageCode(sub));
                if (groupLines.Count > 0)
                {
                    if (sub.Length > 0)
                    {
                        body.Add(new UixCreditsMovieLine(UixCreditsMovieKind.Subheading, sub));
                    }
                    body.AddRange(groupLines);
                }
            }
            string heading = Trim(section.Heading);
            if (body.Count > 0)
            {
                if (heading.Length > 0)
                {
                    lines.Add(new UixCreditsMovieLine(UixCreditsMovieKind.Heading, heading));
                }
                lines.AddRange(body);
            }
        }
        return lines;
    }

    /// <summary>
    /// The fallback roll from the game's own credits (<see cref="UixCreditsText.Parse"/>, used when the data file is missing or
    /// invalid): every vanilla heading as a <see cref="UixCreditsMovieKind.Heading"/>, every name as a centred
    /// <see cref="UixCreditsMovieKind.Name"/> line (no title card, no roles).
    /// </summary>
    public static IReadOnlyList<UixCreditsMovieLine> FromVanilla(IReadOnlyList<UixCreditLine> vanilla)
    {
        ArgumentNullException.ThrowIfNull(vanilla);
        var lines = new List<UixCreditsMovieLine>(vanilla.Count);
        foreach (UixCreditLine line in vanilla)
        {
            string text = Trim(line.Text);
            if (text.Length > 0)
            {
                lines.Add(new UixCreditsMovieLine(line.Kind == UixCreditLineKind.Heading ? UixCreditsMovieKind.Heading : UixCreditsMovieKind.Name, text));
            }
        }
        return lines;
    }

    /// <summary>
    /// Greedy word wrap of <paramref name="value"/> (trimmed, split at white space) to <paramref name="maxWidth"/> device px with
    /// <paramref name="measure"/>(text) -> width (playground <c>creditsWrap</c>): words join while the line still fits (&lt;=); a word
    /// wider than the line keeps its own line. Empty / white-space text: no lines. Translated texts wrap by
    /// <see cref="UixCreditsLineBreak"/>, which also breaks inside such a word.
    /// </summary>
    public static IReadOnlyList<string> Wrap(string? value, float maxWidth, Func<string, float> measure)
    {
        ArgumentNullException.ThrowIfNull(measure);
        string[] words = Trim(value).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var result = new List<string>();
        if (words.Length == 0)
        {
            return result;
        }
        string line = words[0];
        for (int i = 1; i < words.Length; i++)
        {
            string next = line + " " + words[i];
            if (measure(next) <= maxWidth)
            {
                line = next;
            }
            else
            {
                result.Add(line);
                line = words[i];
            }
        }
        result.Add(line);
        return result;
    }

    /// <summary>
    /// The gap (unscaled) above <paramref name="line"/> after <paramref name="prev"/> (null: the first line, 0): a heading gets
    /// <see cref="TitleGap"/> after the title card, else <see cref="SectionGap"/>; the line after a heading <see cref="HeadingGap"/>;
    /// a sub-heading <see cref="GroupGap"/>; the line after a sub-heading <see cref="SubheadingGap"/>; the first name of a role, and a
    /// name-only line after a role row, <see cref="RoleGap"/>; anything else 0.
    /// </summary>
    public static float GapBefore(UixCreditsMovieLine? prev, UixCreditsMovieLine line)
    {
        if (prev is not { } p)
        {
            return 0f;
        }
        if (line.Kind == UixCreditsMovieKind.Heading)
        {
            return p.Kind is UixCreditsMovieKind.Title or UixCreditsMovieKind.Subtitle ? TitleGap : SectionGap;
        }
        if (p.Kind == UixCreditsMovieKind.Heading)
        {
            return HeadingGap;
        }
        if (line.Kind == UixCreditsMovieKind.Subheading)
        {
            return GroupGap;
        }
        if (p.Kind == UixCreditsMovieKind.Subheading)
        {
            return SubheadingGap;
        }
        if (line.Kind == UixCreditsMovieKind.Credit && line.RoleStart)
        {
            return RoleGap;
        }
        if (line.Kind == UixCreditsMovieKind.Name && p.Kind == UixCreditsMovieKind.Credit)
        {
            return RoleGap;
        }
        return 0f;
    }

    /// <summary>
    /// Lays <paramref name="lines"/> out in a column <paramref name="columnWidth"/> device px wide at GUI scale
    /// <paramref name="scale"/> (playground <c>creditsMovieLayout</c>). Every value is whole device px (R13: each pitch and gap rounded
    /// first, then stacked): the width rounded; the gutter rounded and centred (role column <c>[0, RoleRight]</c>, name column
    /// <c>[NameLeft, Width]</c>); centred kinds wrap across the whole width; a credit wraps its role into the role column and its name
    /// into the name column, the first role line centred on the first name line (<c>RoleTop</c>), its height the taller of the two.
    /// <paramref name="stacked"/> (the narrow column, <see cref="UixMainMenuCreditsMode.Narrow"/>): no gutter (<c>RoleRight</c> =
    /// width, <c>NameLeft</c> 0); a credit wraps its role and its name across the whole width, the role from the line top and the
    /// name <c>NameTop</c> = role lines times the role pitch plus the rounded <see cref="StackedRoleGap"/> below it (0 without a
    /// role), its height <c>NameTop</c> plus the name lines; the other kinds and every gap are as in the two-column layout.
    /// <paramref name="measure"/>(text, part) -> width in device px at that part's scaled font.
    /// </summary>
    public static UixCreditsMovieColumn Layout(IReadOnlyList<UixCreditsMovieLine> lines, float columnWidth, float scale,
        Func<string, UixCreditsMoviePart, float> measure, bool stacked = false)
    {
        ArgumentNullException.ThrowIfNull(measure);
        return LayoutWith(lines, columnWidth, scale, (_, part, text, width) => Wrap(text, width, t => measure(t, part)), stacked);
    }

    /// <summary>
    /// <see cref="Layout"/> with
    /// <paramref name="wrap"/> splitting each text, for texts that do not all have the font of their part.
    /// </summary>
    public static UixCreditsMovieColumn LayoutWith(IReadOnlyList<UixCreditsMovieLine> lines, float columnWidth, float scale, UixCreditsWrap wrap,
        bool stacked = false)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(wrap);
        float s = UixPixel.SafeScale(scale);
        float w = float.IsFinite(columnWidth) ? Math.Max(0f, UixPixel.RoundHalfUp(columnWidth)) : 0f;
        float gutter = stacked ? 0f : UixPixel.RoundHalfUp(Gutter * s);
        float roleRight = stacked ? w : Math.Max(0f, UixPixel.RoundHalfUp((w - gutter) / 2f));
        float nameLeft = stacked ? 0f : Math.Min(w, roleRight + gutter);
        float stackGap = UixPixel.RoundHalfUp(StackedRoleGap * s);
        float title = Pitch(TitleLineHeight, s);
        float subtitle = Pitch(SubtitleLineHeight, s);
        float heading = Pitch(HeadingLineHeight, s);
        float subheading = Pitch(SubheadingLineHeight, s);
        float name = Pitch(NameLineHeight, s);
        float role = Pitch(RoleLineHeight, s);
        float roleTop = Math.Max(0f, UixPixel.RoundHalfUp((name - role) / 2f));
        IReadOnlyList<string> none = System.Array.Empty<string>();

        var laid = new List<UixCreditsMovieLaidLine>(lines.Count);
        float y = 0f;
        UixCreditsMovieLine? prev = null;
        foreach (UixCreditsMovieLine line in lines)
        {
            y += UixPixel.RoundHalfUp(GapBefore(prev, line) * s);
            UixCreditsMovieLaidLine item;
            if (line.Kind == UixCreditsMovieKind.Credit && stacked)
            {
                // Stacked: the role centred from the line top, the name centred under it (StackedRoleGap between them).
                IReadOnlyList<string> roleText = string.IsNullOrEmpty(line.Role)
                    ? none
                    : wrap(line, UixCreditsMoviePart.Role, line.Role, w);
                IReadOnlyList<string> nameText = wrap(line, UixCreditsMoviePart.Name, line.Name, w);
                float nameTop = roleText.Count > 0 ? roleText.Count * role + stackGap : 0f;
                item = new UixCreditsMovieLaidLine(line, y, nameTop + nameText.Count * name, none, 0f, roleText, nameText, 0f, role, name,
                    nameTop);
            }
            else if (line.Kind == UixCreditsMovieKind.Credit)
            {
                IReadOnlyList<string> roleText = string.IsNullOrEmpty(line.Role)
                    ? none
                    : wrap(line, UixCreditsMoviePart.Role, line.Role, roleRight);
                IReadOnlyList<string> nameText = wrap(line, UixCreditsMoviePart.Name, line.Name, w - nameLeft);
                float height = Math.Max(nameText.Count * name, roleText.Count > 0 ? roleTop + roleText.Count * role : 0f);
                item = new UixCreditsMovieLaidLine(line, y, height, none, 0f, roleText, nameText, roleTop, role, name);
            }
            else
            {
                UixCreditsMoviePart part = PartOf(line.Kind);
                float pitch = line.Kind switch
                {
                    UixCreditsMovieKind.Title => title,
                    UixCreditsMovieKind.Subtitle => subtitle,
                    UixCreditsMovieKind.Heading => heading,
                    UixCreditsMovieKind.Subheading => subheading,
                    _ => name,
                };
                IReadOnlyList<string> text = wrap(line, part, line.Text, w);
                item = new UixCreditsMovieLaidLine(line, y, text.Count * pitch, text, pitch, none, none, 0f, 0f, 0f);
            }
            laid.Add(item);
            y += item.Height;
            prev = line;
        }
        return new UixCreditsMovieColumn(laid, y, w, roleRight, nameLeft, gutter, stacked);
    }

    /// <summary>
    /// The fade band height (device px) of a column <paramref name="viewportHeight"/> high at GUI scale <paramref name="scale"/>
    /// (playground <c>creditsFadeBand</c>): <paramref name="rows"/> name lines, at most half the column. Non-finite / non-positive
    /// height or rows count as 0.
    /// </summary>
    public static float FadeBand(float viewportHeight, float scale, float rows = FadeBandRows)
    {
        float vh = float.IsFinite(viewportHeight) && viewportHeight > 0f ? viewportHeight : 0f;
        float r = float.IsFinite(rows) && rows > 0f ? rows : 0f;
        return Math.Min(vh / 2f, r * NameLineHeight * UixPixel.SafeScale(scale));
    }

    /// <summary>
    /// Opacity of a line centred at <paramref name="centerY"/> in a column <paramref name="viewportHeight"/> high (playground
    /// <c>creditsBandAlpha</c>): 0 outside the column; 1 at least <paramref name="band"/> from both edges; inside a band linear from 1
    /// (inner side) to <paramref name="edgeAlpha"/> (clamped to 0..1; non-finite = 0) at the edge. <paramref name="band"/> &lt;= 0: 1
    /// everywhere inside (no fade).
    /// </summary>
    public static float BandAlpha(float centerY, float viewportHeight, float band, float edgeAlpha = FadeEdgeAlpha)
    {
        if (!float.IsFinite(centerY) || !(viewportHeight > 0f) || centerY < 0f || centerY > viewportHeight)
        {
            return 0f;
        }
        if (!(band > 0f))
        {
            return 1f;
        }
        float edge = Math.Clamp(float.IsFinite(edgeAlpha) ? edgeAlpha : 0f, 0f, 1f);
        float d = Math.Min(centerY, viewportHeight - centerY);
        float t = Math.Clamp(d / band, 0f, 1f);
        return edge + (1f - edge) * t;
    }

    /// <summary>
    /// The lines (<paramref name="column"/>) at least partly inside a viewport <paramref name="viewportHeight"/> high when the content
    /// top is at <paramref name="contentTop"/>: <c>[First, End)</c>; empty (First == End) when none. Lines are sorted by top.
    /// </summary>
    public static (int First, int End) VisibleRange(UixCreditsMovieColumn column, float contentTop, float viewportHeight)
    {
        ArgumentNullException.ThrowIfNull(column);
        IReadOnlyList<UixCreditsMovieLaidLine> laid = column.Lines;
        if (laid.Count == 0 || !(viewportHeight > 0f) || !float.IsFinite(contentTop))
        {
            return (0, 0);
        }
        // First line whose bottom is below the column top; then every line until one starts at / below the column bottom.
        int lo = 0, hi = laid.Count;
        while (lo < hi)
        {
            int mid = lo + (hi - lo) / 2;
            if (contentTop + laid[mid].Top + laid[mid].Height > 0f)
            {
                hi = mid;
            }
            else
            {
                lo = mid + 1;
            }
        }
        int first = lo;
        int end = first;
        while (end < laid.Count && contentTop + laid[end].Top < viewportHeight)
        {
            end++;
        }
        return (first, end);
    }

    /// <summary>A row with a role: one Credit line per name (role on the first); without one: centred Name lines. Empty names skipped.</summary>
    private static void AddRows(List<UixCreditsMovieLine> output, IReadOnlyList<UixCreditsRow>? rows, string? language = null)
    {
        if (rows is null)
        {
            return;
        }
        foreach (UixCreditsRow? row in rows)
        {
            if (row is null)
            {
                continue;
            }
            string role = Trim(row.Role);
            int index = 0;
            foreach (string? raw in row.Names ?? System.Array.Empty<string>())
            {
                string name = Trim(raw);
                if (name.Length == 0)
                {
                    continue;
                }
                output.Add(role.Length > 0
                    ? new UixCreditsMovieLine(UixCreditsMovieKind.Credit, string.Empty, index == 0 ? role : string.Empty, name, index == 0, language)
                    : new UixCreditsMovieLine(UixCreditsMovieKind.Name, name, Language: language));
                index++;
            }
        }
    }

    private static float Pitch(float unscaled, float scale) => Math.Max(1f, UixPixel.RoundHalfUp(unscaled * scale));

    private static string Trim(string? value) => value?.Trim() ?? string.Empty;
}

/// <summary>
/// Text size token per line part (playground <c>CREDITS_MOVIE_SIZE</c>; STYLE-GUIDE 3.6: 2xl screen title, xl section heading on a
/// full-screen menu, sm the floor). Tokens are the theme's <c>typography.sizes</c> keys (<see cref="UixFontSizes"/>).
/// </summary>
public static class UixCreditsMovieSize
{
    public const string Title = "2xl";
    public const string Subtitle = "base";
    public const string Heading = "xl";
    public const string Subheading = "base";
    public const string Role = "sm";
    public const string Name = "base";

    /// <summary>The size token of <paramref name="part"/>.</summary>
    public static string TokenOf(UixCreditsMoviePart part) => part switch
    {
        UixCreditsMoviePart.Title => Title,
        UixCreditsMoviePart.Subtitle => Subtitle,
        UixCreditsMoviePart.Heading => Heading,
        UixCreditsMoviePart.Subheading => Subheading,
        UixCreditsMoviePart.Role => Role,
        _ => Name,
    };

    /// <summary>The size of <paramref name="part"/>.</summary>
    public static UixTextSize Of(UixCreditsMoviePart part) => Parse(TokenOf(part));

    /// <summary>A theme size token (<c>xs</c>, <c>sm</c>, <c>base</c>, <c>lg</c>, <c>xl</c>, <c>2xl</c>; case-insensitive) as a size; anything else is <see cref="UixTextSize.Base"/>.</summary>
    public static UixTextSize Parse(string? token) => token?.Trim().ToLowerInvariant() switch
    {
        "xs" => UixTextSize.Xs,
        "sm" => UixTextSize.Sm,
        "lg" => UixTextSize.Lg,
        "xl" => UixTextSize.Xl,
        "2xl" => UixTextSize.Xxl,
        _ => UixTextSize.Base,
    };

    /// <summary>The unscaled font size of <paramref name="part"/> in <paramref name="typography"/>.</summary>
    public static float FontSize(UixTypography typography, UixCreditsMoviePart part)
    {
        ArgumentNullException.ThrowIfNull(typography);
        return typography.Sizes.Get(Of(part));
    }
}

/// <summary>
/// Font weight role per line part (playground <c>CREDITS_MOVIE_WEIGHT</c>; <see cref="UixTypography"/>: <c>heading</c> =
/// <see cref="UixTypography.HeadingWeight"/>, <c>button</c> = <see cref="UixTypography.ButtonWeight"/>, <c>body</c> =
/// <see cref="UixTypography.BodyWeight"/>).
/// </summary>
public static class UixCreditsMovieWeight
{
    public const string Title = "heading";
    public const string Subtitle = "body";
    public const string Heading = "heading";
    public const string Subheading = "button";
    public const string Role = "body";
    public const string Name = "body";

    /// <summary>The weight role of <paramref name="part"/>.</summary>
    public static string RoleOf(UixCreditsMoviePart part) => part switch
    {
        UixCreditsMoviePart.Title => Title,
        UixCreditsMoviePart.Subtitle => Subtitle,
        UixCreditsMoviePart.Heading => Heading,
        UixCreditsMoviePart.Subheading => Subheading,
        UixCreditsMoviePart.Role => Role,
        _ => Name,
    };

    /// <summary>The weight of <paramref name="part"/> in <paramref name="typography"/> (an unknown role reads as body).</summary>
    public static UixFontWeight Of(UixTypography typography, UixCreditsMoviePart part)
    {
        ArgumentNullException.ThrowIfNull(typography);
        return RoleOf(part) switch
        {
            "heading" => typography.HeadingWeight,
            "button" => typography.ButtonWeight,
            _ => typography.BodyWeight,
        };
    }
}

/// <summary>
/// Colour mixes of the movie-credits style classes (playground <c>CREDITS_MOVIE_STYLE</c>; the builders are on
/// <see cref="UixMainMenuStyles"/>): title = primary lightened by <see cref="TitleTextMix"/>, sub-heading = primary lightened by
/// <see cref="SubheadingTextMix"/>, subtitle and role = the muted text colour at <see cref="SubtitleAlpha"/> / <see cref="RoleAlpha"/>.
/// The name and heading keep <see cref="UixMainMenuStyles.NameAlpha"/> / <see cref="UixMainMenuStyles.HeadingTextMix"/>.
/// </summary>
public static class UixCreditsMovieStyle
{
    public const float TitleTextMix = 0.35f;
    public const float SubheadingTextMix = 0.25f;
    public const float SubtitleAlpha = 1f;
    public const float RoleAlpha = 1f;
}

/// <summary>
/// The default text outline of every credits class (<c>mainmenu.credits.*</c>, both the plain list and the movie credits; playground
/// <c>CREDITS_OUTLINE</c>, user request 2026-12-15: the credits must read over the busy logo / background art). Black at
/// <see cref="Alpha"/>, <see cref="Width"/> unscaled (rounded per GUI scale), theme-independent like the white names. Carried in the
/// classes' border fields (<see cref="UixTextOutline"/> convention), so a style document can recolour, thin or remove it
/// (border width 0).
/// </summary>
public static class UixCreditsOutline
{
    /// <summary>Unscaled outline width (2 device px at GUI scale 1, rounded per scale like the boss bar label's 1.5).</summary>
    public const float Width = 1.5f;

    /// <summary>Alpha of the black outline (opaque).</summary>
    public const float Alpha = 1f;

    /// <summary><paramref name="visual"/> with the default credits outline in its border fields.</summary>
    public static UixVisual Apply(UixVisual visual) => visual with { BorderColor = UixColor.Black.WithAlpha(Alpha), BorderWidth = Width };
}
