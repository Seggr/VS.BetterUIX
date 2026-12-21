using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using Newtonsoft.Json;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>Reads the shipped credits data file and the vanilla TSV export (repo files, no game install needed).</summary>
internal static class CreditsFiles
{
    public static string DataPath()
        => Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX",
            UixCreditsData.RelativePath.Replace('/', Path.DirectorySeparatorChar));

    public static string TsvPath()
        => Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "playground", "dev", "vanilla-credits-1.22.7.tsv");

    public static UixCreditsData Data()
    {
        string path = DataPath();
        Assert.True(File.Exists(path), $"Missing credits data file at '{path}'.");
        UixCreditsData? data = UixCreditsData.Parse(File.ReadAllText(path));
        Assert.NotNull(data);
        return data!;
    }
}

/// <summary>
/// The curated data file (<c>BetterUIX/assets/betteruix/config/mainmenu-credits.json</c>) against the game's credits screen
/// (<c>playground/dev/vanilla-credits-1.22.7.tsv</c>): a C# port of <c>playground/dev/credits-check.mjs</c>. Every vanilla
/// (section, name) appears exactly once under a section drawn from that vanilla section, or is omitted with a reason; translators
/// sit under their language; rows from the role sections keep a role; no name is invented; an exact duplicate TSV row counts once.
/// </summary>
public class UixCreditsDataDriftTests
{
    private const string LanguageSection = "Major Translators";
    private static readonly string[] RoleSections = { "Active Team Members", "Former Contributors" };

    private sealed record VanillaRow(string Section, string Name, string Role);

    private sealed class Vanilla
    {
        public int Rows;
        public readonly List<string> Duplicates = new();
        public readonly Dictionary<string, VanillaRow> Expected = new(StringComparer.Ordinal);
    }

    private static string? Language(string section, string role)
        => section == LanguageSection ? Regex.Replace(role.Trim(), @"^\((.*)\)$", "$1").Trim() : null;

    private static string Key(string from, string name, string? lang) => lang is null ? $"{from} | {name}" : $"{from} | {lang} | {name}";

    private static Vanilla ReadVanilla()
    {
        string path = CreditsFiles.TsvPath();
        Assert.True(File.Exists(path), $"Missing vanilla credits TSV at '{path}'.");
        string[] lines = File.ReadAllText(path).TrimStart('﻿').Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0).ToArray();
        Assert.Equal("section\tname\trole", lines[0]);
        var vanilla = new Vanilla();
        foreach (string line in lines.Skip(1))
        {
            string[] cells = line.Split('\t');
            string section = cells[0];
            string name = cells.Length > 1 ? cells[1] : string.Empty;
            string role = cells.Length > 2 ? cells[2] : string.Empty;
            vanilla.Rows++;
            string key = Key(section, name, Language(section, role));
            if (!vanilla.Expected.TryAdd(key, new VanillaRow(section, name, role)))
            {
                vanilla.Duplicates.Add(key);
            }
        }
        return vanilla;
    }

    /// <summary>"Name (handle)" counts as vanilla "Name" when the game prints that handle before the role ("(handle) (role)").</summary>
    private static string VanillaName(Vanilla v, string from, string name, string? lang)
    {
        if (v.Expected.ContainsKey(Key(from, name, lang)))
        {
            return name;
        }
        Match m = Regex.Match(name, @"^(.*) \(([^()]+)\)$");
        if (!m.Success)
        {
            return name;
        }
        return v.Expected.TryGetValue(Key(from, m.Groups[1].Value, lang), out VanillaRow? row)
            && row.Role.Trim().StartsWith($"({m.Groups[2].Value}) (", StringComparison.Ordinal)
            ? m.Groups[1].Value
            : name;
    }

    private sealed class Placement
    {
        public int Placed;
        public readonly Dictionary<string, string> Actual = new(StringComparer.Ordinal);
        public readonly List<string> Errors = new();
    }

    private static Placement Place(Vanilla v, UixCreditsData data)
    {
        var p = new Placement();
        void Put(string from, string name, string? lang, string where)
        {
            p.Placed++;
            string key = Key(from, VanillaName(v, from, name, lang), lang);
            if (!p.Actual.TryAdd(key, where))
            {
                p.Errors.Add($"{where}: '{name}' listed twice for {from}{(lang is null ? "" : $" ({lang})")} (first at {p.Actual[key]}).");
            }
        }
        void Rows(IReadOnlyList<UixCreditsRow> rows, string from, string? lang, string where)
        {
            for (int r = 0; r < rows.Count; r++)
            {
                string at = $"{where} row {r + 1}";
                UixCreditsRow row = rows[r];
                if (RoleSections.Contains(from) && string.IsNullOrWhiteSpace(row.Role))
                {
                    p.Errors.Add($"{at}: names from '{from}' keep a role.");
                }
                if (lang is not null && row.Role.Length > 0)
                {
                    p.Errors.Add($"{at}: translator rows carry no role.");
                }
                if (row.Names.Count == 0)
                {
                    p.Errors.Add($"{at}: no names.");
                }
                foreach (string name in row.Names)
                {
                    if (name.Length == 0 || name != name.Trim())
                    {
                        p.Errors.Add($"{at}: name '{name}' must be a non-empty trimmed string.");
                        continue;
                    }
                    Put(from, name, lang, at);
                }
            }
        }

        for (int s = 0; s < data.Sections.Count; s++)
        {
            UixCreditsSection section = data.Sections[s];
            string where = $"sections[{s}] '{section.Heading}'";
            if (section.Heading.Length == 0 || section.From.Length == 0)
            {
                p.Errors.Add($"{where}: heading and from must be non-empty.");
            }
            if ((section.Rows.Count > 0) == (section.Groups.Count > 0))
            {
                p.Errors.Add($"{where}: give exactly one of rows or groups.");
            }
            bool translators = section.From == LanguageSection;
            if (translators && section.Groups.Count == 0)
            {
                p.Errors.Add($"{where}: translators sit in groups (one sub-heading per language).");
            }
            Rows(section.Rows, section.From, translators ? string.Empty : null, where);
            for (int g = 0; g < section.Groups.Count; g++)
            {
                UixCreditsGroup group = section.Groups[g];
                if (group.Subheading.Length == 0)
                {
                    p.Errors.Add($"{where} group {g + 1}: empty sub-heading.");
                }
                Rows(group.Rows, section.From, translators ? group.Subheading : null, $"{where} group {g + 1} '{group.Subheading}'");
            }
        }
        for (int i = 0; i < data.Omitted.Count; i++)
        {
            UixCreditsOmission o = data.Omitted[i];
            if (o.Name.Length == 0 || o.From.Length == 0 || o.Reason.Trim().Length == 0)
            {
                p.Errors.Add($"omitted[{i}]: name, from and reason must be non-empty.");
                continue;
            }
            VanillaRow[] matches = v.Expected.Values.Where(r => r.Section == o.From && r.Name == o.Name).ToArray();
            if (matches.Length == 0)
            {
                p.Errors.Add($"omitted[{i}]: '{o.Name}' is not in vanilla '{o.From}'.");
            }
            foreach (VanillaRow r in matches)
            {
                Put(o.From, o.Name, Language(r.Section, r.Role), $"omitted[{i}]");
            }
        }
        return p;
    }

    [Fact]
    public void Data_Version1_TitleCard()
    {
        UixCreditsData data = CreditsFiles.Data();
        Assert.Equal(1, data.Version);
        Assert.Equal(UixCreditsData.SupportedVersion, data.Version);
        Assert.True(data.IsSupported);
        Assert.False(string.IsNullOrWhiteSpace(data.Title));
        Assert.Equal(data.Title.Trim(), data.Title);
        Assert.Equal("Vintage Story", data.Title);
        Assert.Equal("1.22.7", data.Game);
    }

    [Fact]
    public void Tsv_ExactDuplicateRowCountsOnce()
    {
        Vanilla v = ReadVanilla();
        Assert.Equal(433, v.Rows);
        Assert.Equal(432, v.Expected.Count);
        Assert.Equal("Major Translators | Ukrainian | Yevhenii Vuksta", Assert.Single(v.Duplicates));
    }

    [Fact]
    public void EveryVanillaName_PlacedOnceOrOmitted_NoneInvented()
    {
        Vanilla v = ReadVanilla();
        UixCreditsData data = CreditsFiles.Data();
        Placement p = Place(v, data);

        string[] missing = v.Expected.Keys.Where(k => !p.Actual.ContainsKey(k)).ToArray();
        string[] invented = p.Actual.Keys.Where(k => !v.Expected.ContainsKey(k)).Select(k => $"{k} at {p.Actual[k]}").ToArray();
        Assert.True(p.Errors.Count == 0, "Data problems:\n" + string.Join("\n", p.Errors));
        Assert.True(missing.Length == 0, "In the game, not in the data:\n" + string.Join("\n", missing));
        Assert.True(invented.Length == 0, "Not in the game's credits (wrong name, section or language):\n" + string.Join("\n", invented));
        Assert.Equal(432, p.Placed);
        Assert.Equal(431, p.Placed - data.Omitted.Count);
    }

    [Fact]
    public void Omitted_HasReason_AndIsAVanillaName()
    {
        UixCreditsData data = CreditsFiles.Data();
        UixCreditsOmission o = Assert.Single(data.Omitted);
        Assert.Equal("FuzzyBot", o.Name);
        Assert.Equal("Wiki Contributors", o.From);
        Assert.False(string.IsNullOrWhiteSpace(o.Reason));
        Assert.Contains(ReadVanilla().Expected.Values, r => r.Section == o.From && r.Name == o.Name);
        // Omitted means omitted: the name is not in the roll.
        Assert.DoesNotContain(UixCreditsMovieLayout.Lines(data), l => l.Text == "FuzzyBot" || l.Name == "FuzzyBot");
    }

    [Fact]
    public void NameWithHandle_CountsAsTheVanillaName()
    {
        Vanilla v = ReadVanilla();
        Assert.True(v.Expected.ContainsKey(Key("Former Contributors", "J. W. Bjerk", null)));
        Assert.Equal("J. W. Bjerk", VanillaName(v, "Former Contributors", "J. W. Bjerk (eleazzaar)", null));
        // A handle the game does not print before the role is not stripped (would be reported as invented).
        Assert.Equal("J. W. Bjerk (someoneelse)", VanillaName(v, "Former Contributors", "J. W. Bjerk (someoneelse)", null));
        UixCreditsData data = CreditsFiles.Data();
        Assert.Contains(data.Sections.Where(s => s.From == "Former Contributors").SelectMany(s => s.Rows).SelectMany(r => r.Names),
            n => n == "J. W. Bjerk (eleazzaar)");
    }

    [Fact]
    public void Translators_SitUnderTheirLanguageSubheading()
    {
        Vanilla v = ReadVanilla();
        UixCreditsData data = CreditsFiles.Data();
        UixCreditsSection translators = Assert.Single(data.Sections, s => s.From == LanguageSection);
        Assert.Empty(translators.Rows);
        Assert.Equal(37, translators.Groups.Count);
        foreach (UixCreditsGroup group in translators.Groups)
        {
            foreach (UixCreditsRow row in group.Rows)
            {
                Assert.Equal(string.Empty, row.Role);
                foreach (string name in row.Names)
                {
                    string key = Key(LanguageSection, VanillaName(v, LanguageSection, name, group.Subheading), group.Subheading);
                    Assert.True(v.Expected.ContainsKey(key), $"'{name}' under '{group.Subheading}' is not a {group.Subheading} translator in game.");
                }
            }
        }
    }

    [Fact]
    public void RoleSections_EveryRowKeepsARole()
    {
        UixCreditsData data = CreditsFiles.Data();
        UixCreditsSection[] sections = data.Sections.Where(s => RoleSections.Contains(s.From)).ToArray();
        Assert.NotEmpty(sections);
        foreach (UixCreditsSection s in sections)
        {
            Assert.Empty(s.Groups);
            Assert.All(s.Rows, r => Assert.False(string.IsNullOrWhiteSpace(r.Role), $"'{s.Heading}': row [{string.Join(", ", r.Names)}] has no role"));
        }
    }

    [Fact]
    public void Place_DetectsInventedDuplicatedAndMisplacedNames()
    {
        // The checker itself: a data file with an invented name, a duplicate and a translator under the wrong language fails.
        Vanilla v = ReadVanilla();
        var bad = new UixCreditsData(1, "1.22.7", "T", "S", new[]
        {
            new UixCreditsSection("Leads", "Active Team Members", new[] { new UixCreditsRow("Lead", new[] { "Tyron", "Tyron", "Nobody" }) },
                Array.Empty<UixCreditsGroup>()),
            new UixCreditsSection("Translators", LanguageSection, Array.Empty<UixCreditsRow>(),
                new[] { new UixCreditsGroup("Arabic", new[] { new UixCreditsRow("", new[] { "catzdutz" }) }) }),
        }, Array.Empty<UixCreditsOmission>());
        Placement p = Place(v, bad);
        Assert.Contains(p.Errors, e => e.Contains("listed twice", StringComparison.Ordinal));
        Assert.Contains(p.Actual.Keys, k => k == "Active Team Members | Nobody" && !v.Expected.ContainsKey(k));
        Assert.Contains(p.Actual.Keys, k => k == "Major Translators | Arabic | catzdutz" && !v.Expected.ContainsKey(k));
    }
}

/// <summary><see cref="UixCreditsData.Parse"/>: lenient about content, strict about shape.</summary>
public class UixCreditsDataParseTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ not json")]
    [InlineData("[]")]
    [InlineData("\"text\"")]
    public void InvalidShape_Null(string? json) => Assert.Null(UixCreditsData.Parse(json));

    [Fact]
    public void MissingVersion_Zero_Unsupported_FieldsEmpty()
    {
        UixCreditsData? d = UixCreditsData.Parse("{ }");
        Assert.NotNull(d);
        Assert.Equal(0, d!.Version);
        Assert.False(d.IsSupported);
        Assert.Equal(string.Empty, d.Title);
        Assert.Empty(d.Sections);
        Assert.Empty(d.Omitted);
    }

    [Fact]
    public void Lenient_MistypedFieldsReadEmpty_CommentsAndTrailingCommas()
    {
        UixCreditsData? d = UixCreditsData.Parse("""
            // header
            { "version": 1, "title": { "title": 5, "subtitle": " by X " },
              "sections": [ { "heading": "H", "from": "F", "rows": [ { "role": 3, "names": [ "A", 7, null ] } ], } ], }
            """);
        Assert.NotNull(d);
        Assert.True(d!.IsSupported);
        Assert.Equal(string.Empty, d.Title);
        Assert.Equal(" by X ", d.Subtitle); // kept as written; Lines trims
        UixCreditsRow row = Assert.Single(Assert.Single(d.Sections).Rows);
        Assert.Equal(string.Empty, row.Role);
        Assert.Equal(new[] { "A", "", "" }, row.Names);
    }
}

/// <summary><see cref="UixCreditsMovieLayout.Lines"/> / <see cref="UixCreditsMovieLayout.FromVanilla"/> (playground creditsMovieLines).</summary>
public class UixCreditsMovieLinesTests
{
    private static UixCreditsData Doc(string title, string subtitle, params UixCreditsSection[] sections)
        => new(1, "", title, subtitle, sections, Array.Empty<UixCreditsOmission>());

    private static UixCreditsSection Section(string heading, UixCreditsRow[] rows, params UixCreditsGroup[] groups)
        => new(heading, "From", rows, groups);

    private static UixCreditsRow Row(string role, params string[] names) => new(role, names);

    [Fact]
    public void RealData_481Lines_ByKind()
    {
        IReadOnlyList<UixCreditsMovieLine> lines = UixCreditsMovieLayout.Lines(CreditsFiles.Data());
        Assert.Equal(481, lines.Count);
        Dictionary<UixCreditsMovieKind, int> byKind = lines.GroupBy(l => l.Kind).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal(1, byKind[UixCreditsMovieKind.Title]);
        Assert.Equal(1, byKind[UixCreditsMovieKind.Subtitle]);
        Assert.Equal(11, byKind[UixCreditsMovieKind.Heading]);
        Assert.Equal(63, byKind[UixCreditsMovieKind.Credit]);
        Assert.Equal(368, byKind[UixCreditsMovieKind.Name]);
        Assert.Equal(37, byKind[UixCreditsMovieKind.Subheading]);
        Assert.Equal(UixCreditsMovieKind.Title, lines[0].Kind);
        Assert.Equal("Vintage Story", lines[0].Text);
        Assert.Equal(UixCreditsMovieKind.Subtitle, lines[1].Kind);
        Assert.Equal(UixCreditsMovieKind.Heading, lines[2].Kind);
    }

    [Fact]
    public void RealData_EveryCreditRoleOnlyOnRoleStart()
    {
        foreach (UixCreditsMovieLine l in UixCreditsMovieLayout.Lines(CreditsFiles.Data()).Where(l => l.Kind == UixCreditsMovieKind.Credit))
        {
            Assert.Equal(l.RoleStart, l.Role.Length > 0);
            Assert.NotEqual(string.Empty, l.Name);
        }
    }

    [Fact]
    public void Null_NoLines() => Assert.Empty(UixCreditsMovieLayout.Lines(null));

    [Fact]
    public void RoleOnFirstNonEmptyName_RoleStart_OthersCarryNoRole()
    {
        IReadOnlyList<UixCreditsMovieLine> lines = UixCreditsMovieLayout.Lines(Doc("", "",
            Section("Art", new[] { Row(" Textures ", "", "  ", " A ", "B") })));
        Assert.Equal(new[]
        {
            new UixCreditsMovieLine(UixCreditsMovieKind.Heading, "Art"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "Textures", "A", true),
            new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "", "B", false),
        }, lines);
    }

    [Fact]
    public void RowWithoutRole_CentredNameLines()
    {
        IReadOnlyList<UixCreditsMovieLine> lines = UixCreditsMovieLayout.Lines(Doc("", "", Section("Mods", new[] { Row("  ", "X", "Y") })));
        Assert.Equal(new[]
        {
            new UixCreditsMovieLine(UixCreditsMovieKind.Heading, "Mods"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Name, "X"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Name, "Y"),
        }, lines);
    }

    [Fact]
    public void EmptySectionsAndGroups_DroppedWithTheirHeading()
    {
        IReadOnlyList<UixCreditsMovieLine> lines = UixCreditsMovieLayout.Lines(Doc("T", "",
            Section("Empty rows", new[] { Row("Role", "", " ") }),
            Section("Empty group", Array.Empty<UixCreditsRow>(), new UixCreditsGroup("Lang", new[] { Row("", " ") })),
            Section("Kept", Array.Empty<UixCreditsRow>(),
                new UixCreditsGroup("Gone", Array.Empty<UixCreditsRow>()),
                new UixCreditsGroup("Here", new[] { Row("", "N") }))));
        Assert.Equal(new[]
        {
            new UixCreditsMovieLine(UixCreditsMovieKind.Title, "T"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Heading, "Kept"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Subheading, "Here"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Name, "N"),
        }, lines);
    }

    [Fact]
    public void GroupLines_FollowTheSectionRows()
    {
        IReadOnlyList<UixCreditsMovieLine> lines = UixCreditsMovieLayout.Lines(Doc("", "",
            Section("S", new[] { Row("", "Row name") }, new UixCreditsGroup("G", new[] { Row("", "Group name") }))));
        Assert.Equal(new[] { UixCreditsMovieKind.Heading, UixCreditsMovieKind.Name, UixCreditsMovieKind.Subheading, UixCreditsMovieKind.Name },
            lines.Select(l => l.Kind));
        Assert.Equal("Row name", lines[1].Text);
        Assert.Equal("Group name", lines[3].Text);
    }

    [Fact]
    public void TextsTrimmed_EmptyHeadingOrSubheadingSkipped_BodyKept()
    {
        IReadOnlyList<UixCreditsMovieLine> lines = UixCreditsMovieLayout.Lines(Doc("  Title  ", " Sub ",
            Section("  ", new[] { Row("", " A ") }, new UixCreditsGroup("   ", new[] { Row("", "B") }))));
        Assert.Equal(new[]
        {
            new UixCreditsMovieLine(UixCreditsMovieKind.Title, "Title"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Subtitle, "Sub"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Name, "A"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Name, "B"),
        }, lines);
    }

    [Fact]
    public void FromVanilla_HeadingAndNameKinds_EmptySkipped_NoTitleCard()
    {
        var vanilla = new[]
        {
            new UixCreditLine(UixCreditLineKind.Heading, " Team "),
            new UixCreditLine(UixCreditLineKind.Name, "  Tyron "),
            new UixCreditLine(UixCreditLineKind.Name, ""),
            new UixCreditLine(UixCreditLineKind.Name, "   "),
            new UixCreditLine(UixCreditLineKind.Heading, "Mods"),
            new UixCreditLine(UixCreditLineKind.Name, "X"),
        };
        Assert.Equal(new[]
        {
            new UixCreditsMovieLine(UixCreditsMovieKind.Heading, "Team"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Name, "Tyron"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Heading, "Mods"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Name, "X"),
        }, UixCreditsMovieLayout.FromVanilla(vanilla));
        Assert.Empty(UixCreditsMovieLayout.FromVanilla(Array.Empty<UixCreditLine>()));
        Assert.Throws<ArgumentNullException>(() => UixCreditsMovieLayout.FromVanilla(null!));
    }

    [Fact]
    public void PartOf_MapsKinds_CreditUsesNamePart()
    {
        Assert.Equal(UixCreditsMoviePart.Title, UixCreditsMovieLayout.PartOf(UixCreditsMovieKind.Title));
        Assert.Equal(UixCreditsMoviePart.Subtitle, UixCreditsMovieLayout.PartOf(UixCreditsMovieKind.Subtitle));
        Assert.Equal(UixCreditsMoviePart.Heading, UixCreditsMovieLayout.PartOf(UixCreditsMovieKind.Heading));
        Assert.Equal(UixCreditsMoviePart.Subheading, UixCreditsMovieLayout.PartOf(UixCreditsMovieKind.Subheading));
        Assert.Equal(UixCreditsMoviePart.Name, UixCreditsMovieLayout.PartOf(UixCreditsMovieKind.Credit));
        Assert.Equal(UixCreditsMoviePart.Name, UixCreditsMovieLayout.PartOf(UixCreditsMovieKind.Name));
    }

    /// <summary>A translator's name carries the code of a group whose language has a script of its own; every other line carries none.</summary>
    [Fact]
    public void RealData_Language_OnlyOnTheNamesOfGroupsWithTheirOwnScript()
    {
        var codes = new Dictionary<string, string>
        {
            ["Arabic"] = "ar", ["Chinese Simplified"] = "zh-cn", ["Chinese Traditional"] = "zh-tw", ["Japanese"] = "ja", ["Korean"] = "ko", ["Thai"] = "th",
        };
        var seen = new HashSet<string>();
        string group = "";
        foreach (UixCreditsMovieLine l in UixCreditsMovieLayout.Lines(CreditsFiles.Data()))
        {
            group = l.Kind switch { UixCreditsMovieKind.Heading => "", UixCreditsMovieKind.Subheading => l.Text, _ => group };
            string? expected = l.Kind == UixCreditsMovieKind.Name ? codes.GetValueOrDefault(group) : null;
            Assert.True(expected == l.Language, $"{group}, {l}: expected {expected ?? "null"}");
            if (expected is not null)
            {
                seen.Add(group);
            }
        }
        Assert.Equal(codes.Keys.Order(), seen.Order());
    }

    [Fact]
    public void Language_AlsoOnRoleRowsOfAGroup_NotOnTheSectionsOwnRows()
    {
        IReadOnlyList<UixCreditsMovieLine> lines = UixCreditsMovieLayout.Lines(Doc("", "",
            Section("S", new[] { Row("", "A"), Row("Role", "B") }, new UixCreditsGroup(" Thai ", new[] { Row("Role", "C", "D"), Row("", "E") }))));
        Assert.Equal(new[] { null, null, null, null, "th", "th", "th" }, lines.Select(l => l.Language));
    }
}

/// <summary>
/// The credits in the loaded language (<see cref="UixCreditsTexts"/>, <see cref="UixCreditsTranslation{T}"/>): which texts are looked up,
/// the shipped keys, and the change of language.
/// </summary>
public class UixCreditsTextsTests
{
    internal static string LangFolder
        => Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "assets", "betteruix", "lang");

    /// <summary>The game's own list as <see cref="UixCreditsText.Parse"/> gives it: each section's heading, then its names.</summary>
    private static UixCreditLine[] GameLines()
        => File.ReadAllLines(CreditsFiles.TsvPath()).Skip(1).Select(l => l.Split('\t')).GroupBy(c => c[0]).SelectMany(s =>
            s.Select(c => new UixCreditLine(UixCreditLineKind.Name, c[1])).Prepend(new UixCreditLine(UixCreditLineKind.Heading, s.Key))).ToArray();

    /// <summary><see cref="UixLang.Template(string, string)"/> as on the main menu, with the shipped files.</summary>
    private static Func<string, string, string?> Shipped(UixLangFiles files, Func<string> language)
        => (key, english) => UixLang.Find(key, null, english, new UixLangSources(_ => null, k => files.Get(language(), k), null, k => files.Get("en", k)));

    private static string[] Headings(IReadOnlyList<UixCreditsMovieLine> lines)
        => lines.Where(l => l.Kind == UixCreditsMovieKind.Heading).Select(l => l.Text).ToArray();

    [Theory]
    [InlineData("Founder, lead programmer", "founder-lead-programmer")]
    [InlineData("Building/level design", "building-level-design")]
    [InlineData("  (Mod API)  & docs 2! ", "mod-api-docs-2")]
    [InlineData("a - _ b", "a-b")]
    [InlineData("Caf\u00e9 X", "caf-x")]
    [InlineData("---", "")]
    [InlineData("\u7ffb\u8a33\u8005", "")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Slug_LowerCase_OneDashPerRun_Trimmed(string? text, string expected) => Assert.Equal(expected, UixCreditsTexts.Slug(text));

    [Fact]
    public void ShippedEnglish_HasEveryFixedText_WithTheSameText_AndNoUnusedKey()
    {
        UixCreditsData data = CreditsFiles.Data();
        var expected = new Dictionary<string, string> { ["credits-subtitle"] = data.Subtitle };
        foreach (UixCreditsSection s in data.Sections)
        {
            expected["credits-heading-" + UixCreditsTexts.Slug(s.Heading)] = s.Heading;
            foreach (UixCreditsRow r in s.Rows.Concat(s.Groups.SelectMany(g => g.Rows)).Where(r => r.Role.Length > 0))
            {
                expected["credits-role-" + UixCreditsTexts.Slug(r.Role)] = r.Role;
            }
            foreach (UixCreditsGroup g in s.Groups)
            {
                expected["credits-language-" + UixCreditsTexts.Slug(g.Subheading)] = g.Subheading;
            }
        }
        // The game's headings: two differ from ours in capitals only ("Former Contributors", "Wiki Contributors") and share the key
        // (each keeps its own capitals: CapitalsOnly_KeepTheSourceText).
        string[] game = GameLines().Where(l => l.Kind == UixCreditLineKind.Heading).Select(l => l.Text).ToArray();
        Assert.Equal(new[] { "Active Team Members", "Former Contributors", "Major Translators", "Moderators", "Wiki Contributors" }, game.Order(StringComparer.Ordinal));
        foreach (string heading in game)
        {
            string key = "credits-heading-" + UixCreditsTexts.Slug(heading);
            expected.TryAdd(key, heading);
            Assert.Equal(heading, expected[key], ignoreCase: true);
        }

        Dictionary<string, string> english = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(Path.Combine(LangFolder, "en.json")))!;
        Assert.Equal(expected.OrderBy(p => p.Key, StringComparer.Ordinal),
            english.Where(p => p.Key.StartsWith("credits-", StringComparison.Ordinal)).OrderBy(p => p.Key, StringComparer.Ordinal));

        // The same keys are what the credits ask for.
        var asked = new HashSet<string>();
        string? Record(string key, string text)
        {
            asked.Add(key);
            return text;
        }
        UixCreditsTexts.Translate(UixCreditsMovieLayout.Lines(data), Record);
        UixCreditsTexts.Translate(GameLines(), Record);
        Assert.Equal(expected.Keys.Select(k => "betteruix:" + k).Order(StringComparer.Ordinal), asked.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t")]
    public void NoText_KeepsTheEnglish(string? answer)
    {
        IReadOnlyList<UixCreditsMovieLine> movie = UixCreditsMovieLayout.Lines(CreditsFiles.Data());
        Assert.Equal(movie, UixCreditsTexts.Translate(movie, (_, _) => answer));
        Assert.Equal(GameLines(), UixCreditsTexts.Translate(GameLines(), (_, _) => answer));
    }

    [Fact]
    public void UnknownTexts_KeepTheEnglish_WithTheShippedFiles()
    {
        var movie = new[]
        {
            new UixCreditsMovieLine(UixCreditsMovieKind.Heading, "Catering"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Subheading, "Klingon"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "Tea maker", "N", true),
            new UixCreditsMovieLine(UixCreditsMovieKind.Heading, "\u7ffb\u8a33"), // no slug
        };
        var plain = new[] { new UixCreditLine(UixCreditLineKind.Heading, "Catering"), new UixCreditLine(UixCreditLineKind.Heading, "\u7ffb\u8a33") };
        Func<string, string, string?> lookup = Shipped(new UixLangFiles("betteruix", LangFolder, _ => { }), () => "de");
        Assert.Equal(movie, UixCreditsTexts.Translate(movie, lookup));
        Assert.Equal(plain, UixCreditsTexts.Translate(plain, lookup));
    }

    /// <summary>One key serves "Former contributors" (ours) and "Former Contributors" (the game's): a text that differs in capitals only is no translation.</summary>
    [Fact]
    public void CapitalsOnly_KeepTheSourceText()
    {
        IReadOnlyList<UixCreditsMovieLine> movie = UixCreditsMovieLayout.Lines(CreditsFiles.Data());
        Assert.Equal(movie, UixCreditsTexts.Translate(movie, (_, english) => english.ToUpperInvariant()));
        Assert.Equal(GameLines(), UixCreditsTexts.Translate(GameLines(), (_, english) => english.ToLowerInvariant()));

        // The shipped English: the plain list as the game writes it, the movie lines as the data file does.
        string language = "en";
        Func<string, string, string?> lookup = Shipped(new UixLangFiles("betteruix", LangFolder, _ => { }), () => language);
        IReadOnlyList<UixCreditLine> plain = UixCreditsTexts.Translate(GameLines(), lookup);
        Assert.Equal(GameLines(), plain);
        Assert.Contains(new UixCreditLine(UixCreditLineKind.Heading, "Former Contributors"), plain);
        Assert.Contains(new UixCreditLine(UixCreditLineKind.Heading, "Wiki Contributors"), plain);
        string[] headings = Headings(UixCreditsTexts.Translate(movie, lookup));
        Assert.Contains("Former contributors", headings);
        Assert.Contains("Wiki contributors", headings);

        // A real translation reaches both.
        language = "de";
        Assert.Contains(new UixCreditLine(UixCreditLineKind.Heading, "Ehemalige Mitwirkende"), UixCreditsTexts.Translate(GameLines(), lookup));
        Assert.Contains("Ehemalige Mitwirkende", Headings(UixCreditsTexts.Translate(movie, lookup)));
    }

    /// <summary>People may be called like a role, a heading or a language: names, the title and omitted entries are never looked up.</summary>
    [Fact]
    public void Movie_AsksOnlyForSubtitleHeadingsRolesAndLanguages()
    {
        var data = new UixCreditsData(1, "", "Vintage Story", "by Anego Studios", new[]
        {
            new UixCreditsSection("Art", "F", new[] { new UixCreditsRow("Textures", new[] { "Textures", "Art" }), new UixCreditsRow("", new[] { "Writing" }) },
                new[] { new UixCreditsGroup("Thai", new[] { new UixCreditsRow("", new[] { "Japanese", "Vintage Story" }) }) }),
        }, new[] { new UixCreditsOmission("Moderators", "Audio", "Programming") });
        var asked = new List<string>();
        IReadOnlyList<UixCreditsMovieLine> lines = UixCreditsTexts.Translate(UixCreditsMovieLayout.Lines(data), (key, english) =>
        {
            asked.Add(key + "=" + english);
            return "*" + english;
        });
        Assert.Equal(new[]
        {
            "betteruix:credits-subtitle=by Anego Studios", "betteruix:credits-heading-art=Art", "betteruix:credits-role-textures=Textures",
            "betteruix:credits-language-thai=Thai",
        }, asked);
        Assert.Equal(new[]
        {
            new UixCreditsMovieLine(UixCreditsMovieKind.Title, "Vintage Story"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Subtitle, "*by Anego Studios"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Heading, "*Art"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "*Textures", "Textures", true),
            new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "", "Art"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Name, "Writing"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Subheading, "*Thai"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Name, "Japanese", Language: "th"),
            new UixCreditsMovieLine(UixCreditsMovieKind.Name, "Vintage Story", Language: "th"),
        }, lines);
    }

    [Fact]
    public void PlainList_AndItsMovieFallback_AskOnlyForHeadings()
    {
        var game = new[]
        {
            new UixCreditLine(UixCreditLineKind.Heading, "Moderators"), new UixCreditLine(UixCreditLineKind.Name, "Moderators"),
            new UixCreditLine(UixCreditLineKind.Name, "Textures"),
        };
        var asked = new List<string>();
        string? Ask(string key, string english)
        {
            asked.Add(key);
            return "*" + english;
        }
        string[] expected = { "*Moderators", "Moderators", "Textures" };
        Assert.Equal(expected, UixCreditsTexts.Translate(game, Ask).Select(l => l.Text));
        Assert.Equal(expected, UixCreditsTexts.Translate(UixCreditsMovieLayout.FromVanilla(game), Ask).Select(l => l.Text));
        Assert.Equal(new[] { "betteruix:credits-heading-moderators", "betteruix:credits-heading-moderators" }, asked);
    }

    [Fact]
    public void Translation_OncePerChange_SameInstanceMeanwhile()
    {
        string? language = null;
        int calls = 0;
        var source = new[] { "x" };
        var texts = new UixCreditsTranslation<string>(source, lines =>
        {
            calls++;
            return lines.Select(l => $"{l} {language ?? "none"}").ToArray();
        });
        Assert.Same(source, texts.Source);
        Assert.Equal(0, calls);
        string?[] order = { null, "en", "ja", "en", null };
        for (int i = 0; i < order.Length; i++)
        {
            language = order[i];
            IReadOnlyList<string> shown = texts.For(language);
            Assert.Equal($"x {language ?? "none"}", Assert.Single(shown));
            Assert.Same(shown, texts.For(language));
            Assert.Same(shown, texts.For(language));
            Assert.Equal(i + 1, calls);
        }
    }

    [Fact]
    public void Translation_ShippedFiles_FollowTheLanguage()
    {
        var warnings = new List<string>();
        var files = new UixLangFiles("betteruix", LangFolder, warnings.Add);
        string language = "en";
        IReadOnlyList<UixCreditsMovieLine> source = UixCreditsMovieLayout.Lines(CreditsFiles.Data());
        var movie = new UixCreditsTranslation<UixCreditsMovieLine>(source, l => UixCreditsTexts.Translate(l, Shipped(files, () => language)));
        string[] english = Headings(source);

        string[] SameAsEnglish(string code)
        {
            language = code;
            return Headings(movie.For(code)).Zip(english).Where(p => p.First == p.Second).Select(p => p.First).ToArray();
        }

        Assert.Equal(english, SameAsEnglish("en"));
        Assert.Empty(SameAsEnglish("ja"));
        Assert.Equal(new[] { "Audio" }, SameAsEnglish("de")); // the German word too
        Assert.Equal(english, SameAsEnglish("en"));
        Assert.Equal(source, movie.For("en"));
        Assert.Empty(warnings);
    }
}

/// <summary><see cref="UixCreditsMovieLayout.Wrap"/> (playground creditsWrap): greedy, joins while the line fits.</summary>
public class UixCreditsMovieWrapTests
{
    private static float Len(string t) => t.Length;

    [Fact]
    public void Greedy_JoinsWhileWidthAtMostMax_Boundary()
    {
        Assert.Equal(new[] { "aa bb", "cc" }, UixCreditsMovieLayout.Wrap("aa bb cc", 5f, Len)); // "aa bb" = 5 <= 5
        Assert.Equal(new[] { "aa", "bb", "cc" }, UixCreditsMovieLayout.Wrap("aa bb cc", 4.99f, Len));
        Assert.Equal(new[] { "aa bb cc" }, UixCreditsMovieLayout.Wrap("aa bb cc", 8f, Len));
    }

    [Fact]
    public void OverlongWord_KeepsItsOwnLine()
    {
        Assert.Equal(new[] { "a", "verylongword", "b" }, UixCreditsMovieLayout.Wrap("a verylongword b", 5f, Len));
        Assert.Equal(new[] { "verylongword" }, UixCreditsMovieLayout.Wrap("verylongword", 1f, Len));
    }

    [Fact]
    public void Whitespace_Collapsed_Trimmed()
        => Assert.Equal(new[] { "aa bb cc" }, UixCreditsMovieLayout.Wrap("  aa \t\n  bb  cc  ", 100f, Len));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Empty_NoLines(string? value) => Assert.Empty(UixCreditsMovieLayout.Wrap(value, 100f, Len));

    [Fact]
    public void NullMeasure_Throws() => Assert.Throws<ArgumentNullException>(() => UixCreditsMovieLayout.Wrap("a", 10f, null!));
}

/// <summary><see cref="UixCreditsMovieLayout.GapBefore"/>: every branch of the gap table.</summary>
public class UixCreditsMovieGapTests
{
    private static UixCreditsMovieLine L(UixCreditsMovieKind kind) => new(kind, "x");
    private static UixCreditsMovieLine Credit(bool roleStart) => new(UixCreditsMovieKind.Credit, "", roleStart ? "Role" : "", "N", roleStart);

    private static float Gap(UixCreditsMovieLine? prev, UixCreditsMovieLine line) => UixCreditsMovieLayout.GapBefore(prev, line);

    [Fact]
    public void FirstLine_Zero()
    {
        Assert.Equal(0f, Gap(null, L(UixCreditsMovieKind.Title)));
        Assert.Equal(0f, Gap(null, L(UixCreditsMovieKind.Heading)));
        Assert.Equal(0f, Gap(null, Credit(true)));
    }

    [Fact]
    public void Heading_AfterTitleCard_TitleGap_ElseSectionGap()
    {
        Assert.Equal(UixCreditsMovieLayout.TitleGap, Gap(L(UixCreditsMovieKind.Title), L(UixCreditsMovieKind.Heading)));
        Assert.Equal(UixCreditsMovieLayout.TitleGap, Gap(L(UixCreditsMovieKind.Subtitle), L(UixCreditsMovieKind.Heading)));
        Assert.Equal(UixCreditsMovieLayout.SectionGap, Gap(L(UixCreditsMovieKind.Name), L(UixCreditsMovieKind.Heading)));
        Assert.Equal(UixCreditsMovieLayout.SectionGap, Gap(Credit(false), L(UixCreditsMovieKind.Heading)));
        Assert.Equal(UixCreditsMovieLayout.SectionGap, Gap(L(UixCreditsMovieKind.Subheading), L(UixCreditsMovieKind.Heading)));
        Assert.Equal(UixCreditsMovieLayout.SectionGap, Gap(L(UixCreditsMovieKind.Heading), L(UixCreditsMovieKind.Heading)));
        Assert.Equal(56f, UixCreditsMovieLayout.TitleGap);
        Assert.Equal(48f, UixCreditsMovieLayout.SectionGap);
    }

    [Fact]
    public void AfterHeading_HeadingGap_BeforeOtherRules()
    {
        Assert.Equal(UixCreditsMovieLayout.HeadingGap, Gap(L(UixCreditsMovieKind.Heading), L(UixCreditsMovieKind.Name)));
        Assert.Equal(UixCreditsMovieLayout.HeadingGap, Gap(L(UixCreditsMovieKind.Heading), Credit(true)));
        Assert.Equal(UixCreditsMovieLayout.HeadingGap, Gap(L(UixCreditsMovieKind.Heading), L(UixCreditsMovieKind.Subheading)));
        Assert.Equal(10f, UixCreditsMovieLayout.HeadingGap);
    }

    [Fact]
    public void Subheading_GroupGap_LineAfterIt_SubheadingGap()
    {
        Assert.Equal(UixCreditsMovieLayout.GroupGap, Gap(L(UixCreditsMovieKind.Name), L(UixCreditsMovieKind.Subheading)));
        Assert.Equal(UixCreditsMovieLayout.GroupGap, Gap(Credit(false), L(UixCreditsMovieKind.Subheading)));
        Assert.Equal(UixCreditsMovieLayout.SubheadingGap, Gap(L(UixCreditsMovieKind.Subheading), L(UixCreditsMovieKind.Name)));
        Assert.Equal(UixCreditsMovieLayout.SubheadingGap, Gap(L(UixCreditsMovieKind.Subheading), Credit(true)));
        Assert.Equal(16f, UixCreditsMovieLayout.GroupGap);
        Assert.Equal(2f, UixCreditsMovieLayout.SubheadingGap);
    }

    [Fact]
    public void RoleStart_And_NameAfterCredit_RoleGap()
    {
        Assert.Equal(UixCreditsMovieLayout.RoleGap, Gap(L(UixCreditsMovieKind.Name), Credit(true)));
        Assert.Equal(UixCreditsMovieLayout.RoleGap, Gap(Credit(false), Credit(true)));
        Assert.Equal(UixCreditsMovieLayout.RoleGap, Gap(Credit(true), L(UixCreditsMovieKind.Name)));
        Assert.Equal(8f, UixCreditsMovieLayout.RoleGap);
    }

    [Fact]
    public void Otherwise_Zero()
    {
        Assert.Equal(0f, Gap(Credit(true), Credit(false)));
        Assert.Equal(0f, Gap(L(UixCreditsMovieKind.Name), L(UixCreditsMovieKind.Name)));
        Assert.Equal(0f, Gap(L(UixCreditsMovieKind.Title), L(UixCreditsMovieKind.Subtitle)));
        Assert.Equal(0f, Gap(L(UixCreditsMovieKind.Name), Credit(false)));
    }
}

/// <summary><see cref="UixCreditsMovieLayout.Layout"/> (playground creditsMovieLayout): reference values from the JS on the real data.</summary>
public class UixCreditsMovieLayoutTests
{
    private static bool Whole(float v) => float.IsFinite(v) && v == MathF.Floor(v);

    private static UixCreditsMovieColumn Real(float charWidth, float width, float scale)
        => UixCreditsMovieLayout.Layout(UixCreditsMovieLayout.Lines(CreditsFiles.Data()), width, scale, (t, _) => t.Length * charWidth);

    [Fact]
    public void RealData_Len8_Width400_Scale1_MatchesPlayground()
    {
        UixCreditsMovieColumn c = Real(8f, 400f, 1f);
        Assert.Equal(13444f, c.Height);
        Assert.Equal(400f, c.Width);
        Assert.Equal(188f, c.RoleRight);
        Assert.Equal(212f, c.NameLeft);
        Assert.Equal(24f, c.Gutter);
        Assert.Equal(481, c.Lines.Count);
    }

    [Fact]
    public void RealData_Len10_Width500_Scale125_MatchesPlayground()
    {
        UixCreditsMovieColumn c = Real(10f, 500f, 1.25f);
        Assert.Equal(16834f, c.Height);
        Assert.Equal(500f, c.Width);
        Assert.Equal(235f, c.RoleRight);
        Assert.Equal(265f, c.NameLeft);
        Assert.Equal(30f, c.Gutter);
    }

    [Theory]
    [InlineData(8f, 400f, 1f)]
    [InlineData(10f, 500f, 1.25f)]
    [InlineData(9f, 400f, 1.5f)]
    public void RealData_WholePixels_TopsAscend_CreditHeightIsTheTallerColumn(float charWidth, float width, float scale)
    {
        UixCreditsMovieColumn c = Real(charWidth, width, scale);
        Assert.True(Whole(c.Height) && Whole(c.Width) && Whole(c.RoleRight) && Whole(c.NameLeft) && Whole(c.Gutter));
        float bottom = 0f;
        foreach (UixCreditsMovieLaidLine l in c.Lines)
        {
            Assert.True(Whole(l.Top) && Whole(l.Height) && Whole(l.LineHeight) && Whole(l.RoleTop) && Whole(l.RoleLineHeight) && Whole(l.NameLineHeight),
                $"{l.Line}: top {l.Top}, height {l.Height}");
            Assert.True(l.Top >= bottom, $"{l.Line}: top {l.Top} above the previous bottom {bottom}");
            Assert.True(l.Height > 0f, $"{l.Line}: empty");
            bottom = l.Top + l.Height;
            if (l.Line.Kind == UixCreditsMovieKind.Credit)
            {
                float expected = Math.Max(l.Name.Count * l.NameLineHeight, l.Role.Count > 0 ? l.RoleTop + l.Role.Count * l.RoleLineHeight : 0f);
                Assert.Equal(expected, l.Height);
                Assert.Empty(l.Text);
                Assert.Equal(l.Line.RoleStart, l.Role.Count > 0);
            }
            else
            {
                Assert.Equal(l.Text.Count * l.LineHeight, l.Height);
                Assert.Empty(l.Role);
                Assert.Empty(l.Name);
            }
        }
        Assert.Equal(bottom, c.Height);
    }

    [Fact]
    public void Scale1_Pitches_RoleTop2()
    {
        UixCreditsMovieColumn c = Real(8f, 400f, 1f);
        UixCreditsMovieLaidLine credit = c.Lines.First(l => l.Line.Kind == UixCreditsMovieKind.Credit);
        Assert.Equal(2f, credit.RoleTop);
        Assert.Equal(20f, credit.RoleLineHeight);
        Assert.Equal(24f, credit.NameLineHeight);
        Assert.Equal(40f, c.Lines.First(l => l.Line.Kind == UixCreditsMovieKind.Title).LineHeight);
        Assert.Equal(24f, c.Lines.First(l => l.Line.Kind == UixCreditsMovieKind.Subtitle).LineHeight);
        Assert.Equal(32f, c.Lines.First(l => l.Line.Kind == UixCreditsMovieKind.Heading).LineHeight);
        Assert.Equal(24f, c.Lines.First(l => l.Line.Kind == UixCreditsMovieKind.Subheading).LineHeight);
        // The title card: title at 0, subtitle under it, the first heading TitleGap below.
        Assert.Equal(0f, c.Lines[0].Top);
        Assert.Equal(40f, c.Lines[1].Top);
        Assert.Equal(40f + 24f + 56f, c.Lines[2].Top);
    }

    private static float Words(string t, UixCreditsMoviePart _) => t.Split(' ').Length * 100f;

    [Fact]
    public void Credit_RoleWrapsInRoleColumn_HeightIsRoleWhenTaller()
    {
        // Width 400 at scale 1: role column [0, 188], name column [212, 400] (188 wide); one 100 px word per line.
        var line = new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "a b c", "x", true);
        UixCreditsMovieLaidLine l = Assert.Single(UixCreditsMovieLayout.Layout(new[] { line }, 400f, 1f, Words).Lines);
        Assert.Equal(new[] { "a", "b", "c" }, l.Role);
        Assert.Equal(new[] { "x" }, l.Name);
        Assert.Equal(2f + 3f * 20f, l.Height);
    }

    [Fact]
    public void Credit_NameWrapsInNameColumn_HeightIsNameWhenTaller()
    {
        var line = new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "r", "x y z", true);
        UixCreditsMovieLaidLine l = Assert.Single(UixCreditsMovieLayout.Layout(new[] { line }, 400f, 1f, Words).Lines);
        Assert.Equal(new[] { "r" }, l.Role);
        Assert.Equal(new[] { "x", "y", "z" }, l.Name);
        Assert.Equal(72f, l.Height);
    }

    [Fact]
    public void Credit_WithoutRole_NameHeightOnly()
    {
        var line = new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "", "x", false);
        UixCreditsMovieLaidLine l = Assert.Single(UixCreditsMovieLayout.Layout(new[] { line }, 400f, 1f, Words).Lines);
        Assert.Empty(l.Role);
        Assert.Equal(24f, l.Height);
    }

    [Fact]
    public void CentredKinds_WrapAcrossTheWholeWidth()
    {
        var line = new UixCreditsMovieLine(UixCreditsMovieKind.Heading, "a b c d e");
        UixCreditsMovieLaidLine l = Assert.Single(UixCreditsMovieLayout.Layout(new[] { line }, 400f, 1f, Words).Lines);
        Assert.Equal(new[] { "a b c d", "e" }, l.Text); // "a b c d" = 400 <= 400
        Assert.Equal(32f, l.LineHeight);
        Assert.Equal(64f, l.Height);
    }

    [Fact]
    public void MeasureGetsThePart()
    {
        var seen = new HashSet<UixCreditsMoviePart>();
        UixCreditsMovieLayout.Layout(UixCreditsMovieLayout.Lines(CreditsFiles.Data()), 400f, 1f, (t, p) => { seen.Add(p); return t.Length * 8f; });
        Assert.Equal(Enum.GetValues<UixCreditsMoviePart>().OrderBy(p => p), seen.OrderBy(p => p));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(-5f)]
    [InlineData(0f)]
    public void EmptyOrInvalidWidth_Zero(float width)
    {
        UixCreditsMovieColumn c = UixCreditsMovieLayout.Layout(new[] { new UixCreditsMovieLine(UixCreditsMovieKind.Name, "x") }, width, 1f,
            (t, _) => t.Length);
        Assert.Equal(0f, c.Width);
        Assert.Equal(0f, c.RoleRight);
        Assert.Equal(0f, c.NameLeft);
    }

    [Fact]
    public void NoLines_ZeroHeight()
    {
        UixCreditsMovieColumn c = UixCreditsMovieLayout.Layout(Array.Empty<UixCreditsMovieLine>(), 400f, 1f, (t, _) => t.Length);
        Assert.Empty(c.Lines);
        Assert.Equal(0f, c.Height);
        Assert.Equal(400f, c.Width);
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixCreditsMovieLayout.Layout(null!, 400f, 1f, (t, _) => t.Length));
        Assert.Throws<ArgumentNullException>(() => UixCreditsMovieLayout.Layout(Array.Empty<UixCreditsMovieLine>(), 400f, 1f, null!));
    }

    [Fact]
    public void ColumnWidth_IsTheScreenCreditsWidth()
    {
        Assert.Equal(UixMainMenuScreenLayout.CreditsWidth, UixCreditsMovieLayout.ColumnWidth);
        Assert.Equal(400f, UixCreditsMovieLayout.ColumnWidth);
    }

    [Theory]
    [InlineData(400f, false, 188f)]
    [InlineData(240f, true, 240f)]
    public void LayoutWith_WrapGetsLinePartTextAndColumnWidth(float width, bool stacked, float creditWidth)
    {
        var heading = new UixCreditsMovieLine(UixCreditsMovieKind.Heading, "H");
        var first = new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "R", "N", true, "ja");
        var second = new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "", "M", false, "ja");
        var name = new UixCreditsMovieLine(UixCreditsMovieKind.Name, "X", Language: "th");
        var calls = new List<(UixCreditsMovieLine, UixCreditsMoviePart, string, float)>();
        UixCreditsMovieLayout.LayoutWith(new[] { heading, first, second, name }, width, 1f, (line, part, text, max) =>
        {
            calls.Add((line, part, text, max));
            return new[] { text };
        }, stacked);
        Assert.Equal(new[]
        {
            (heading, UixCreditsMoviePart.Heading, "H", width),
            (first, UixCreditsMoviePart.Role, "R", creditWidth),
            (first, UixCreditsMoviePart.Name, "N", creditWidth),
            (second, UixCreditsMoviePart.Name, "M", creditWidth),
            (name, UixCreditsMoviePart.Name, "X", width),
        }, calls);
    }

    [Theory]
    [InlineData(400f, 1f, false)]
    [InlineData(240f, 1.5f, true)]
    public void LayoutWith_TheSameRule_IsLayout(float width, float scale, bool stacked)
    {
        static float Measure(string t, UixCreditsMoviePart part) => t.Length * (8f + (int)part);
        IReadOnlyList<UixCreditsMovieLine> lines = UixCreditsMovieLayout.Lines(CreditsFiles.Data());
        Assert.Equal(JsonConvert.SerializeObject(UixCreditsMovieLayout.Layout(lines, width, scale, Measure, stacked)),
            JsonConvert.SerializeObject(UixCreditsMovieLayout.LayoutWith(lines, width, scale,
                (_, part, text, max) => UixCreditsMovieLayout.Wrap(text, max, t => Measure(t, part)), stacked)));
        Assert.Throws<ArgumentNullException>(() => UixCreditsMovieLayout.LayoutWith(lines, width, scale, null!, stacked));
    }
}

/// <summary>
/// <see cref="UixCreditsMovieLayout.Layout"/> with <c>stacked</c> (the narrow column, <see cref="UixMainMenuCreditsMode.Narrow"/>;
/// playground creditsMovieLayout stacked): reference values from the JS on the real data, plus the wide layout left unchanged.
/// </summary>
public class UixCreditsMovieStackedLayoutTests
{
    private static bool Whole(float v) => float.IsFinite(v) && v == MathF.Floor(v);

    private static UixCreditsMovieColumn Real(float width, float scale, bool stacked)
        => UixCreditsMovieLayout.Layout(UixCreditsMovieLayout.Lines(CreditsFiles.Data()), width, scale, (t, _) => t.Length * 8f, stacked);

    private static float Words(string t, UixCreditsMoviePart _) => t.Split(' ').Length * 100f;

    private static UixCreditsMovieLaidLine One(UixCreditsMovieLine line, float width, float scale, bool stacked)
        => Assert.Single(UixCreditsMovieLayout.Layout(new[] { line }, width, scale, Words, stacked).Lines);

    // ---------- 1. Reference on the real data (len * 8, width 240, scale 1) ----------

    [Fact]
    public void RealData_Width240_Scale1_Column_MatchesPlayground()
    {
        UixCreditsMovieColumn c = Real(240f, 1f, true);
        Assert.Equal(14664f, c.Height);
        Assert.Equal(481, c.Lines.Count);
        Assert.Equal(240f, c.Width);
        Assert.Equal(240f, c.RoleRight);
        Assert.Equal(0f, c.NameLeft);
        Assert.Equal(0f, c.Gutter);
        Assert.True(c.Stacked);
    }

    [Fact]
    public void RealData_Width240_Scale1_ReferenceLines()
    {
        IReadOnlyList<UixCreditsMovieLaidLine> lines = Real(240f, 1f, true).Lines;

        UixCreditsMovieLaidLine tyron = lines[3];
        Assert.Equal(UixCreditsMovieKind.Credit, tyron.Line.Kind);
        Assert.Equal(162f, tyron.Top);
        Assert.Equal(46f, tyron.Height);
        Assert.Equal(new[] { "Founder, lead programmer" }, tyron.Role);
        Assert.Equal(new[] { "Tyron" }, tyron.Name);
        Assert.Equal(0f, tyron.RoleTop);
        Assert.Equal(22f, tyron.NameTop);

        UixCreditsMovieLaidLine saraty = lines[4];
        Assert.Equal(216f, saraty.Top);
        Assert.Equal(46f, saraty.Height);
        Assert.Equal(new[] { "Co-founder, lead artist" }, saraty.Role);
        Assert.Equal(new[] { "Saraty" }, saraty.Name);

        UixCreditsMovieLaidLine manuel = lines[8];
        Assert.Equal(460f, manuel.Top);
        Assert.Equal(66f, manuel.Height);
        Assert.Equal(new[] { "Web and gameplay programming,", "systems" }, manuel.Role);
        Assert.Equal(new[] { "Manuel Dielacher" }, manuel.Name);
        Assert.Equal(42f, manuel.NameTop);

        UixCreditsMovieLaidLine maltiez = lines[15];
        Assert.Equal(UixCreditsMovieKind.Credit, maltiez.Line.Kind);
        Assert.False(maltiez.Line.RoleStart);
        Assert.Equal(878f, maltiez.Top);
        Assert.Equal(24f, maltiez.Height);
        Assert.Empty(maltiez.Role);
        Assert.Equal(new[] { "Maltiez" }, maltiez.Name);
        Assert.Equal(0f, maltiez.NameTop);

        UixCreditsMovieLaidLine last = lines[480];
        Assert.Equal(UixCreditsMovieKind.Name, last.Line.Kind);
        Assert.Equal(14640f, last.Top);
        Assert.Equal(24f, last.Height);
    }

    [Fact]
    public void RealData_Width240_Scale1_TitleCardAsInTheWideLayout()
    {
        IReadOnlyList<UixCreditsMovieLaidLine> stacked = Real(240f, 1f, true).Lines;
        IReadOnlyList<UixCreditsMovieLaidLine> wide = Real(240f, 1f, false).Lines;
        (UixCreditsMovieKind Kind, float Top, float Height)[] expected =
        {
            (UixCreditsMovieKind.Title, 0f, 40f), (UixCreditsMovieKind.Subtitle, 40f, 24f), (UixCreditsMovieKind.Heading, 120f, 32f),
        };
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].Kind, stacked[i].Line.Kind);
            Assert.Equal(expected[i].Top, stacked[i].Top);
            Assert.Equal(expected[i].Height, stacked[i].Height);
            Assert.Equal(wide[i].Top, stacked[i].Top);
            Assert.Equal(wide[i].Height, stacked[i].Height);
            Assert.Equal(wide[i].Text, stacked[i].Text);
        }
    }

    [Fact]
    public void RealData_Width240_Scale1_CreditCounts()
    {
        UixCreditsMovieLaidLine[] credits = Real(240f, 1f, true).Lines.Where(l => l.Line.Kind == UixCreditsMovieKind.Credit).ToArray();
        Assert.Equal(63, credits.Length);
        Assert.Equal(48, credits.Count(l => l.Role.Count > 0));
        Assert.Equal(6, credits.Count(l => l.Role.Count > 1));
        Assert.Equal(0, credits.Count(l => l.Name.Count > 1));
    }

    [Theory]
    [InlineData(240f, 1f)]
    [InlineData(240f, 2f)]
    [InlineData(400f, 1f)]
    [InlineData(360f, 1.5f)]
    public void RealData_Stacked_WholePixels_TopsAscend_CreditHeightIsRolePlusGapPlusName(float width, float scale)
    {
        UixCreditsMovieColumn c = Real(width, scale, true);
        float gap = MathF.Floor(UixCreditsMovieLayout.StackedRoleGap * scale + 0.5f);
        float bottom = 0f;
        foreach (UixCreditsMovieLaidLine l in c.Lines)
        {
            Assert.True(Whole(l.Top) && Whole(l.Height) && Whole(l.NameTop) && Whole(l.RoleLineHeight) && Whole(l.NameLineHeight),
                $"{l.Line}: top {l.Top}, height {l.Height}, nameTop {l.NameTop}");
            Assert.True(l.Top >= bottom, $"{l.Line}: top {l.Top} above the previous bottom {bottom}");
            Assert.True(l.Height > 0f, $"{l.Line}: empty");
            bottom = l.Top + l.Height;
            if (l.Line.Kind == UixCreditsMovieKind.Credit)
            {
                Assert.Equal(0f, l.RoleTop);
                Assert.Equal(l.Role.Count > 0 ? l.Role.Count * l.RoleLineHeight + gap : 0f, l.NameTop);
                Assert.Equal(l.NameTop + l.Name.Count * l.NameLineHeight, l.Height);
                Assert.Equal(l.Line.RoleStart, l.Role.Count > 0);
                Assert.Empty(l.Text);
            }
            else
            {
                Assert.Equal(0f, l.NameTop);
            }
        }
        Assert.Equal(bottom, c.Height);
    }

    // ---------- 2. Heights: stacked vs wide ----------

    [Theory]
    [InlineData(240f, 1f, true, 14664f)]
    [InlineData(240f, 2f, true, 29328f)]
    [InlineData(400f, 1f, true, 14320f)]
    [InlineData(240f, 1f, false, 14604f)]
    [InlineData(240f, 2f, false, 29492f)]
    [InlineData(400f, 1f, false, 13444f)]
    public void RealData_Heights_MatchPlayground(float width, float scale, bool stacked, float expected)
        => Assert.Equal(expected, Real(width, scale, stacked).Height);

    // ---------- 3. The wide layout is unchanged ----------

    [Theory]
    [InlineData(400f, 1f)]
    [InlineData(240f, 2f)]
    [InlineData(500f, 1.25f)]
    public void Wide_StackedFalse_SameAsFourArgumentCall_NameTopZero_NotStacked(float width, float scale)
    {
        IReadOnlyList<UixCreditsMovieLine> lines = UixCreditsMovieLayout.Lines(CreditsFiles.Data());
        Func<string, UixCreditsMoviePart, float> measure = (t, _) => t.Length * 8f;
        UixCreditsMovieColumn four = UixCreditsMovieLayout.Layout(lines, width, scale, measure);
        UixCreditsMovieColumn wide = UixCreditsMovieLayout.Layout(lines, width, scale, measure, stacked: false);
        Assert.False(four.Stacked);
        Assert.False(wide.Stacked);
        Assert.Equal(four.Height, wide.Height);
        Assert.Equal(four.Width, wide.Width);
        Assert.Equal(four.RoleRight, wide.RoleRight);
        Assert.Equal(four.NameLeft, wide.NameLeft);
        Assert.Equal(four.Gutter, wide.Gutter);
        Assert.Equal(four.Lines.Count, wide.Lines.Count);
        for (int i = 0; i < four.Lines.Count; i++)
        {
            UixCreditsMovieLaidLine a = four.Lines[i], b = wide.Lines[i];
            Assert.Equal(a.Line, b.Line);
            Assert.Equal(a.Top, b.Top);
            Assert.Equal(a.Height, b.Height);
            Assert.Equal(a.Text, b.Text);
            Assert.Equal(a.LineHeight, b.LineHeight);
            Assert.Equal(a.Role, b.Role);
            Assert.Equal(a.Name, b.Name);
            Assert.Equal(a.RoleTop, b.RoleTop);
            Assert.Equal(a.RoleLineHeight, b.RoleLineHeight);
            Assert.Equal(a.NameLineHeight, b.NameLineHeight);
            Assert.Equal(0f, a.NameTop);
            Assert.Equal(0f, b.NameTop);
        }
    }

    // ---------- 4. Single-line units ----------

    [Fact]
    public void Stacked_Column_NoGutter_RoleRightIsWidth_NameLeftZero()
    {
        UixCreditsMovieColumn c = UixCreditsMovieLayout.Layout(Array.Empty<UixCreditsMovieLine>(), 240f, 1.5f, Words, stacked: true);
        Assert.True(c.Stacked);
        Assert.Equal(240f, c.Width);
        Assert.Equal(240f, c.RoleRight);
        Assert.Equal(0f, c.NameLeft);
        Assert.Equal(0f, c.Gutter);
    }

    [Theory]
    [InlineData(1f, 20f, 24f, 2f)]
    [InlineData(1.5f, 30f, 36f, 3f)]
    [InlineData(2f, 40f, 48f, 4f)]
    public void Stacked_RoleAndName_NameTopIsRolePitchPlusRoundedGap(float scale, float rolePitch, float namePitch, float gap)
    {
        var line = new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "r", "x", true);
        UixCreditsMovieLaidLine l = One(line, 240f, scale, true);
        Assert.Equal(new[] { "r" }, l.Role);
        Assert.Equal(new[] { "x" }, l.Name);
        Assert.Equal(0f, l.RoleTop);
        Assert.Equal(rolePitch, l.RoleLineHeight);
        Assert.Equal(namePitch, l.NameLineHeight);
        Assert.Equal(rolePitch + gap, l.NameTop);
        Assert.Equal(rolePitch + gap + namePitch, l.Height);
    }

    [Theory]
    [InlineData(1f, 24f)]
    [InlineData(1.5f, 36f)]
    public void Stacked_WithoutRole_NameTopZero_HeightIsTheNames(float scale, float namePitch)
    {
        var line = new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "", "x y z", false);
        UixCreditsMovieLaidLine l = One(line, 240f, scale, true);
        Assert.Empty(l.Role);
        Assert.Equal(new[] { "x y", "z" }, l.Name);
        Assert.Equal(0f, l.NameTop);
        Assert.Equal(2f * namePitch, l.Height);
    }

    [Fact]
    public void Stacked_RoleAndNameWrapAtTheFullWidth_NotHalf()
    {
        // Width 240, one 100 px word per word: stacked wraps at 240 ("a b" = 200 fits); the wide layout's role column is
        // (240 - 24) / 2 = 108 and its name column 240 - 132 = 108 (one word per line).
        var line = new UixCreditsMovieLine(UixCreditsMovieKind.Credit, "", "a b c", "x y z", true);
        UixCreditsMovieLaidLine stacked = One(line, 240f, 1f, true);
        Assert.Equal(new[] { "a b", "c" }, stacked.Role);
        Assert.Equal(new[] { "x y", "z" }, stacked.Name);
        Assert.Equal(2f * 20f + 2f, stacked.NameTop);
        Assert.Equal(2f * 20f + 2f + 2f * 24f, stacked.Height);

        UixCreditsMovieLaidLine wide = One(line, 240f, 1f, false);
        Assert.Equal(new[] { "a", "b", "c" }, wide.Role);
        Assert.Equal(new[] { "x", "y", "z" }, wide.Name);
        Assert.Equal(0f, wide.NameTop);
    }

    [Theory]
    [InlineData(UixCreditsMovieKind.Title)]
    [InlineData(UixCreditsMovieKind.Subtitle)]
    [InlineData(UixCreditsMovieKind.Heading)]
    [InlineData(UixCreditsMovieKind.Subheading)]
    [InlineData(UixCreditsMovieKind.Name)]
    public void Stacked_CentredKinds_AsInTheWideLayout(UixCreditsMovieKind kind)
    {
        var line = new UixCreditsMovieLine(kind, "a b c d e");
        UixCreditsMovieLaidLine stacked = One(line, 240f, 1.5f, true);
        UixCreditsMovieLaidLine wide = One(line, 240f, 1.5f, false);
        Assert.Equal(wide.Text, stacked.Text);
        Assert.Equal(wide.Height, stacked.Height);
        Assert.Equal(wide.LineHeight, stacked.LineHeight);
        Assert.Equal(0f, stacked.NameTop);
        Assert.Empty(stacked.Role);
        Assert.Empty(stacked.Name);
    }

    [Fact]
    public void NarrowColumnWidth_IsTheScreenCreditsNarrowWidth_StackedRoleGap2()
    {
        Assert.Equal(240f, UixCreditsMovieLayout.NarrowColumnWidth);
        Assert.Equal(UixMainMenuScreenLayout.CreditsNarrowWidth, UixCreditsMovieLayout.NarrowColumnWidth);
        Assert.Equal(2f, UixCreditsMovieLayout.StackedRoleGap);
    }
}

/// <summary>Fade band (<see cref="UixCreditsMovieLayout.FadeBand"/>, <see cref="UixCreditsMovieLayout.BandAlpha"/>) and <see cref="UixCreditsMovieLayout.VisibleRange"/>.</summary>
public class UixCreditsMovieFadeTests
{
    private const float Eps = 1e-5f;

    [Fact]
    public void FadeBand_NineNameRows_CappedAtHalfViewport()
    {
        Assert.Equal(216f, UixCreditsMovieLayout.FadeBand(600f, 1f));
        Assert.Equal(324f, UixCreditsMovieLayout.FadeBand(1000f, 1.5f));
        Assert.Equal(150f, UixCreditsMovieLayout.FadeBand(300f, 1f));
        Assert.Equal(48f, UixCreditsMovieLayout.FadeBand(600f, 1f, 2f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-3f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void FadeBand_InvalidRowsOrHeight_Zero(float bad)
    {
        Assert.Equal(0f, UixCreditsMovieLayout.FadeBand(600f, 1f, bad));
        Assert.Equal(0f, UixCreditsMovieLayout.FadeBand(bad, 1f));
    }

    [Fact]
    public void BandAlpha_LinearInTheBand()
    {
        Assert.InRange(UixCreditsMovieLayout.BandAlpha(50f, 600f, 216f), 0.308333f - Eps, 0.308333f + Eps);
        Assert.InRange(UixCreditsMovieLayout.BandAlpha(550f, 600f, 216f), 0.308333f - Eps, 0.308333f + Eps); // symmetric bottom band
        Assert.InRange(UixCreditsMovieLayout.BandAlpha(0f, 600f, 216f), 0.1f - Eps, 0.1f + Eps);
        Assert.InRange(UixCreditsMovieLayout.BandAlpha(600f, 600f, 216f), 0.1f - Eps, 0.1f + Eps);
        Assert.InRange(UixCreditsMovieLayout.BandAlpha(300f, 600f, 216f), 1f - Eps, 1f + Eps);
        Assert.InRange(UixCreditsMovieLayout.BandAlpha(216f, 600f, 216f), 1f - Eps, 1f + Eps);
        Assert.InRange(UixCreditsMovieLayout.BandAlpha(384f, 600f, 216f), 1f - Eps, 1f + Eps);
        Assert.Equal(0.1f, UixCreditsMovieLayout.FadeEdgeAlpha);
    }

    [Theory]
    [InlineData(-0.01f)]
    [InlineData(600.01f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void BandAlpha_OutsideOrNaN_Zero(float centerY) => Assert.Equal(0f, UixCreditsMovieLayout.BandAlpha(centerY, 600f, 216f));

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void BandAlpha_NoViewport_Zero(float viewport) => Assert.Equal(0f, UixCreditsMovieLayout.BandAlpha(10f, viewport, 216f));

    [Theory]
    [InlineData(0f)]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    public void BandAlpha_NoBand_OneInside(float band)
    {
        Assert.Equal(1f, UixCreditsMovieLayout.BandAlpha(0f, 600f, band));
        Assert.Equal(1f, UixCreditsMovieLayout.BandAlpha(300f, 600f, band));
    }

    [Fact]
    public void BandAlpha_EdgeAlphaClamped_NaNIsZero()
    {
        Assert.Equal(1f, UixCreditsMovieLayout.BandAlpha(0f, 600f, 216f, 2f));
        Assert.Equal(0f, UixCreditsMovieLayout.BandAlpha(0f, 600f, 216f, -1f));
        Assert.Equal(0f, UixCreditsMovieLayout.BandAlpha(0f, 600f, 216f, float.NaN));
        Assert.InRange(UixCreditsMovieLayout.BandAlpha(108f, 600f, 216f, float.NaN), 0.5f - Eps, 0.5f + Eps);
    }

    private static UixCreditsMovieColumn TenNames()
        => UixCreditsMovieLayout.Layout(Enumerable.Range(0, 10).Select(i => new UixCreditsMovieLine(UixCreditsMovieKind.Name, $"n{i}")).ToArray(),
            400f, 1f, (t, _) => t.Length * 8f);

    [Fact]
    public void VisibleRange_Partial()
    {
        UixCreditsMovieColumn c = TenNames();
        Assert.Equal(Enumerable.Range(0, 10).Select(i => i * 24f), c.Lines.Select(l => l.Top));
        // Content top -30 in an 50 px viewport: line 0 ends at -6 (hidden), line 1 ends at 18, line 3 starts at 42, line 4 at 66.
        Assert.Equal((1, 4), UixCreditsMovieLayout.VisibleRange(c, -30f, 50f));
        Assert.Equal((0, 10), UixCreditsMovieLayout.VisibleRange(c, 0f, 1000f));
        Assert.Equal((0, 1), UixCreditsMovieLayout.VisibleRange(c, 0f, 24f));
    }

    [Fact]
    public void VisibleRange_NoneVisible_Empty()
    {
        UixCreditsMovieColumn c = TenNames();
        (int First, int End) below = UixCreditsMovieLayout.VisibleRange(c, 500f, 100f);
        Assert.Equal(below.First, below.End);
        (int First, int End) above = UixCreditsMovieLayout.VisibleRange(c, -240f, 100f);
        Assert.Equal(above.First, above.End);
        Assert.Equal((0, 0), UixCreditsMovieLayout.VisibleRange(c, 0f, 0f));
        Assert.Equal((0, 0), UixCreditsMovieLayout.VisibleRange(c, float.NaN, 100f));
    }

    [Fact]
    public void VisibleRange_EmptyColumn()
    {
        UixCreditsMovieColumn empty = UixCreditsMovieLayout.Layout(Array.Empty<UixCreditsMovieLine>(), 400f, 1f, (t, _) => t.Length);
        Assert.Equal((0, 0), UixCreditsMovieLayout.VisibleRange(empty, 0f, 600f));
        Assert.Throws<ArgumentNullException>(() => UixCreditsMovieLayout.VisibleRange(null!, 0f, 600f));
    }
}

/// <summary>Size tokens and weight roles per line part (<see cref="UixCreditsMovieSize"/>, <see cref="UixCreditsMovieWeight"/>).</summary>
public class UixCreditsMovieTypeTests
{
    [Fact]
    public void Sizes_PerPart()
    {
        var t = new UixTypography();
        Assert.Equal(UixTextSize.Xxl, UixCreditsMovieSize.Of(UixCreditsMoviePart.Title));
        Assert.Equal(UixTextSize.Base, UixCreditsMovieSize.Of(UixCreditsMoviePart.Subtitle));
        Assert.Equal(UixTextSize.Xl, UixCreditsMovieSize.Of(UixCreditsMoviePart.Heading));
        Assert.Equal(UixTextSize.Base, UixCreditsMovieSize.Of(UixCreditsMoviePart.Subheading));
        Assert.Equal(UixTextSize.Sm, UixCreditsMovieSize.Of(UixCreditsMoviePart.Role));
        Assert.Equal(UixTextSize.Base, UixCreditsMovieSize.Of(UixCreditsMoviePart.Name));
        Assert.Equal(t.Sizes.Xxl, UixCreditsMovieSize.FontSize(t, UixCreditsMoviePart.Title));
        Assert.Equal(t.Sizes.Sm, UixCreditsMovieSize.FontSize(t, UixCreditsMoviePart.Role));
        Assert.Throws<ArgumentNullException>(() => UixCreditsMovieSize.FontSize(null!, UixCreditsMoviePart.Name));
    }

    [Theory]
    [InlineData("xs", UixTextSize.Xs)]
    [InlineData(" SM ", UixTextSize.Sm)]
    [InlineData("lg", UixTextSize.Lg)]
    [InlineData("XL", UixTextSize.Xl)]
    [InlineData("2xl", UixTextSize.Xxl)]
    [InlineData("base", UixTextSize.Base)]
    [InlineData("huge", UixTextSize.Base)]
    [InlineData(null, UixTextSize.Base)]
    public void Size_Parse(string? token, UixTextSize expected) => Assert.Equal(expected, UixCreditsMovieSize.Parse(token));

    [Fact]
    public void Weights_PerPart()
    {
        var t = new UixTypography();
        Assert.Equal(t.HeadingWeight, UixCreditsMovieWeight.Of(t, UixCreditsMoviePart.Title));
        Assert.Equal(t.BodyWeight, UixCreditsMovieWeight.Of(t, UixCreditsMoviePart.Subtitle));
        Assert.Equal(t.HeadingWeight, UixCreditsMovieWeight.Of(t, UixCreditsMoviePart.Heading));
        Assert.Equal(t.ButtonWeight, UixCreditsMovieWeight.Of(t, UixCreditsMoviePart.Subheading));
        Assert.Equal(t.BodyWeight, UixCreditsMovieWeight.Of(t, UixCreditsMoviePart.Role));
        Assert.Equal(t.BodyWeight, UixCreditsMovieWeight.Of(t, UixCreditsMoviePart.Name));
        Assert.Throws<ArgumentNullException>(() => UixCreditsMovieWeight.Of(null!, UixCreditsMoviePart.Name));
    }
}

/// <summary>The <c>ShowMovieCredits</c> switch of <c>betteruix-vanilla.json</c> (default on, appended last after CustomizePlaystyleAsDialog).</summary>
public class UixVanillaUiConfigMovieCreditsKeyTests
{
    [Fact]
    public void Default_On_KeyConstant()
    {
        Assert.True(UixVanillaUiConfig.Default.ShowMovieCredits);
        Assert.True(new UixVanillaUiConfig().ShowMovieCredits);
        Assert.Equal("ShowMovieCredits", UixVanillaUiConfigJson.ShowMovieCreditsKey);
    }

    [Fact]
    public void Keys_Appended_AfterCustomizePlaystyleAsDialog_NotInOtherGroups()
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.Keys;
        // ReplaceMainMenuWorldEdit (audit CF-01), then QuickReturnHome and ShowHomeLayerBehindScreens (2026-12-08) and the main-menu
        // run 2 keys are appended after it. Merge-stable: ShowMovieCredits directly follows CustomizePlaystyleAsDialog.
        List<string> list = keys.ToList();
        Assert.True(list.IndexOf("CustomizePlaystyleAsDialog") >= 0, "CustomizePlaystyleAsDialog missing from Keys");
        Assert.Equal(list.IndexOf("CustomizePlaystyleAsDialog") + 1, list.IndexOf("ShowMovieCredits"));
        Assert.Equal(list.IndexOf("ShowMovieCredits") + 1, list.IndexOf("ReplaceMainMenuWorldEdit"));
        Assert.Single(keys, k => string.Equals(k, "ShowMovieCredits", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("ShowMovieCredits", UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain("ShowMovieCredits", UixVanillaUiConfigJson.HudKeys);
    }

    [Theory]
    [InlineData("ShowMovieCredits")]
    [InlineData("showmoviecredits")]
    [InlineData("SHOWMOVIECREDITS")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { ShowMovieCredits = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"ShowMovieCredits\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, r.Config.ShowMovieCredits);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_Off_OnlyThatSwitch()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ShowMovieCredits": false }""");
        Assert.Equal(new UixVanillaUiConfig { ShowMovieCredits = false }, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_MissingKey_DefaultsOn_NeedsRewrite_RewriteAddsIt()
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        string old = Regex.Replace(full, @",?\s*""ShowMovieCredits""\s*:\s*true", string.Empty);
        Assert.DoesNotContain("ShowMovieCredits", old);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(r.Config.ShowMovieCredits);
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains("\"ShowMovieCredits\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
    }

    [Fact]
    public void Parse_InvalidValue_DefaultOnWithOneError()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default).Replace("\"ShowMovieCredits\": true", "\"ShowMovieCredits\": \"film\"");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.True(r.Config.ShowMovieCredits);
        Assert.False(r.NeedsRewrite);
        Assert.Contains("ShowMovieCredits", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void EqualityAndHash_IncludeTheKey()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { ShowMovieCredits = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, new UixVanillaUiConfig { ShowMovieCredits = false });
        Assert.Equal(off.GetHashCode(), new UixVanillaUiConfig { ShowMovieCredits = false }.GetHashCode());
    }

    [Fact]
    public void Playground_VanillaUiSwitches_ListsShowMovieCreditsInKeyOrder_DefaultTrue()
    {
        string path = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "playground", "js", "inventory.js");
        Match m = Regex.Match(File.ReadAllText(path), @"export\s+const\s+VANILLA_UI_SWITCHES\s*=\s*\{(?<body>[^{}]*)\}");
        Assert.True(m.Success, "VANILLA_UI_SWITCHES not found in playground/js/inventory.js.");
        string[] keys = Regex.Matches(m.Groups["body"].Value, @"(?m)^\s*(?<k>[A-Za-z]\w*)\s*:\s*(?<v>true|false)").Select(x => x.Groups["k"].Value + "=" + x.Groups["v"].Value).ToArray();
        // Merge-stable: the switches from showMovieCredits on, in key order (neighbours, not distances from the end).
        string[] chain =
        {
            "showMovieCredits=true", "replaceMainMenuWorldEdit=true", "quickReturnHome=true", "showHomeLayerBehindScreens=true",
            "replaceMainMenuConfirm=true", "replaceMainMenuMessage=true", "replaceMainMenuModDownloads=true",
            "replaceMainMenuLoginUpdate=true", "replaceMainMenuServerDashboard=true", "restyleMainMenuDevLog=true",
        };
        Assert.Equal(chain, keys.SkipWhile(k => k != chain[0]).Take(chain.Length));
    }
}

/// <summary>The screen layout with the 400 px movie-credits column (was 240).</summary>
public class UixMainMenuScreenMovieCreditsTests
{
    private const float Aspect = 2000f / 1022f;

    private static UixMainMenuScreen Compute(float w, float h, float s)
        => UixMainMenuScreenLayout.Compute(w, h, s, 303f * s, 4, 44f, Aspect);

    [Fact]
    public void At1280x720_Scale1_CreditsAt856_GreetingStillFits()
    {
        UixMainMenuScreen m = Compute(1280f, 720f, 1f);
        Assert.Equal(new UixRect(856f, 0f, 400f, 688f), m.Credits);
        Assert.Equal(490f, m.Greeting.Width);
        Assert.True(m.Greeting.X >= 303f + 24f, $"greeting {m.Greeting} clears the button column");
        Assert.True(m.Greeting.Right <= m.Credits.X - 24f, $"greeting {m.Greeting} clears the credits");
        Assert.True(m.GreetingClose.Width > 0f);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void CreditsColumn_400TimesScaleWide(float s)
    {
        UixMainMenuScreen m = Compute(2560f, 1440f, s);
        Assert.Equal(400f * s, m.Credits.Width, 3);
        Assert.Equal(2560f - 24f * s - 400f * s, m.Credits.X, 3);
        Assert.Equal(m.Bar.Y, m.Credits.Bottom, 3);
    }
}
