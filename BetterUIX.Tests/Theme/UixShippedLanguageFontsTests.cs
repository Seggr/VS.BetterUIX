using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Theme;
using BetterUIX.Tests.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// The font files in <c>BetterUIX/assets/betteruix/fonts-lang</c>: the expected cuts, the family name <see cref="UixLanguageFonts"/> and the
/// playground ask for, and the characters of the language. The files are read with a small OpenType reader (<see cref="FontFile"/>).
/// Japanese, Korean and Thai must be there. Chinese is not shipped (docs/ADDING-CHINESE-FONTS.md); once a Chinese folder is there, every
/// check here applies to it too, so it needs its licence, notices, playground rules and the <see cref="UixLanguageFont.Shipped"/> flag.
/// </summary>
public class UixShippedLanguageFontsTests
{
    /// <summary>Folder and file names; Korean has no bold cut. Written down here, not taken from the code under test.</summary>
    private static readonly Dictionary<string, string[]> Files = new(StringComparer.Ordinal)
    {
        ["ja"] = new[] { "BetterUIXSansJP-Bold.ttf", "BetterUIXSansJP-Regular.ttf" },
        ["ko"] = new[] { "BetterUIXSansKR-Regular.ttf" },
        ["zh-cn"] = new[] { "BetterUIXSansSC-Bold.ttf", "BetterUIXSansSC-Regular.ttf" },
        ["zh-tw"] = new[] { "BetterUIXSansTC-Bold.ttf", "BetterUIXSansTC-Regular.ttf" },
        ["th"] = new[] { "BetterUIXSansThai-Bold.ttf", "BetterUIXSansThai-Regular.ttf" },
    };

    /// <summary>The languages whose font must be there.</summary>
    private static readonly string[] Required = { "ja", "ko", "th" };

    private static string RepoRoot => MainMenuPlaygroundJsSyncTests.FindRepoRoot();

    private static string FontsLang => Path.Combine(RepoRoot, "BetterUIX", "assets", "betteruix", "fonts-lang");

    /// <summary>The required languages, and the others whose folder is there.</summary>
    public static TheoryData<string> Languages()
        => Data(Files.Keys.Where(IsThere));

    public static TheoryData<string> AllLanguages() => Data(Files.Keys);

    private static bool IsThere(string language) => Required.Contains(language) || Directory.Exists(Path.Combine(FontsLang, language));

    private static TheoryData<string> Data(IEnumerable<string> languages)
    {
        var data = new TheoryData<string>();
        foreach (string language in languages)
        {
            data.Add(language);
        }
        return data;
    }

    private static UixLanguageFont Font(string language) => UixLanguageFonts.For(language) ?? throw new InvalidOperationException("No font for " + language);

    private static IEnumerable<(string File, FontFile Font)> Fonts(string language)
        => Files[language].Select(file => (file, new FontFile(File.ReadAllBytes(Path.Combine(FontsLang, language, file)))));

    private static string Hex(IEnumerable<int> characters) => string.Join(" ", characters.Order().Select(c => $"U+{c:X4}"));

    // ---------- Files ----------

    [Fact]
    public void Folders_OnePerShippedLanguage()
    {
        string[] folders = Directory.GetDirectories(FontsLang).Select(d => Path.GetFileName(d)!).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(Required, folders.Intersect(Required));
        Assert.Equal(UixLanguageFonts.All.Where(f => f.Shipped).Select(f => f.Language).Order(StringComparer.Ordinal), folders);
        Assert.Equal(Files.Keys.Order(StringComparer.Ordinal), UixLanguageFonts.All.Select(f => f.Language).Order(StringComparer.Ordinal));
        Assert.Empty(Directory.GetFiles(FontsLang));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void Folder_HasTheCutsAndTheLicence(string language)
    {
        string folder = Path.Combine(FontsLang, language);
        Assert.Equal(Files[language].Append("OFL.txt").Order(StringComparer.Ordinal),
            Directory.GetFileSystemEntries(folder).Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal));
        string licence = File.ReadAllText(Path.Combine(folder, "OFL.txt"));
        Assert.Contains("SIL OPEN FONT LICENSE", licence, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Copyright", licence, StringComparison.Ordinal);
    }

    /// <summary>
    /// THIRD-PARTY-NOTICES.md (part of the mod zip) lists exactly the fonts that are there: one table row with the family, the folder and
    /// every copyright line of the folder's OFL.txt.
    /// </summary>
    [Theory]
    [MemberData(nameof(AllLanguages))]
    public void Notices_ListTheFontWithItsOwners(string language)
    {
        List<string> rows = File.ReadAllLines(Path.Combine(RepoRoot, "THIRD-PARTY-NOTICES.md"))
            .Where(line => line.Contains($"**{Font(language).Family}**", StringComparison.Ordinal)
                || line.Contains($"fonts-lang/{language}/", StringComparison.Ordinal)).ToList();
        if (!IsThere(language))
        {
            Assert.Empty(rows);
            return;
        }
        string row = Assert.Single(rows);
        Assert.Contains($"**{Font(language).Family}**", row, StringComparison.Ordinal);
        Assert.Contains($"`assets/betteruix/fonts-lang/{language}/`", row, StringComparison.Ordinal);
        string[] owners = File.ReadAllLines(Path.Combine(FontsLang, language, "OFL.txt")).TakeWhile(line => line.StartsWith("Copyright", StringComparison.Ordinal))
            .ToArray();
        Assert.NotEmpty(owners);
        string plain = row.Replace("<http", "http", StringComparison.Ordinal).Replace(">)", ")", StringComparison.Ordinal);
        Assert.All(owners, owner => Assert.Contains(owner.Trim(), plain, StringComparison.Ordinal));
    }

    // ---------- Names ----------

    /// <summary>
    /// Cairo and GDI find the font by name ID 1, so every record of it must be the family the code asks for; the bold cut must be the same
    /// family's bold member (name ID 2, OS/2 and head flags), not a family of its own.
    /// </summary>
    [Theory]
    [MemberData(nameof(Languages))]
    public void Files_HaveTheFamilyAndStyleTheCodeAsksFor(string language)
    {
        foreach ((string file, FontFile font) in Fonts(language))
        {
            bool bold = file.Contains("-Bold", StringComparison.Ordinal);
            Assert.True(font.Names(1).Count > 0, $"{file}: no family name");
            Assert.All(font.Names(1), name => Assert.Equal(Font(language).Family, name));
            Assert.All(font.Names(2), name => Assert.Equal(bold ? "Bold" : "Regular", name));
            Assert.Equal((file, bold, bold), (file, font.HeadBold, font.Os2Bold));
            // GDI cuts longer names (LF_FACESIZE 32 with the terminator).
            Assert.InRange(Font(language).Family.Length, 1, 31);
        }
    }

    /// <summary>The playground's @font-face rules of the language's family use exactly the shipped files, with their weights; none without files.</summary>
    [Theory]
    [MemberData(nameof(AllLanguages))]
    public void PlaygroundCss_HasTheFamilyWithEveryFile(string language)
    {
        string css = File.ReadAllText(Path.Combine(RepoRoot, "playground", "css", "fonts.css"));
        List<string> rules = Regex.Matches(css, @"@font-face\s*\{(?<body>[^}]*)\}").Select(m => m.Groups["body"].Value)
            .Where(body => body.Contains($"font-family: \"{Font(language).Family}\";", StringComparison.Ordinal)).ToList();
        Assert.Equal((IsThere(language) ? Files[language] : Array.Empty<string>()).Select(file => $"{file} {(file.Contains("-Bold", StringComparison.Ordinal) ? 700 : 400)}").Order(StringComparer.Ordinal),
            rules.Select(rule =>
            {
                string url = Regex.Match(rule, "url\\(\"([^\"]+)\"\\)").Groups[1].Value;
                Assert.Equal($"../../BetterUIX/assets/betteruix/fonts-lang/{language}/{Path.GetFileName(url)}", url);
                return $"{Path.GetFileName(url)} {Regex.Match(rule, @"font-weight:\s*(\d+)").Groups[1].Value}";
            }).Order(StringComparer.Ordinal));
    }

    // ---------- Characters ----------

    [Theory]
    [MemberData(nameof(Languages))]
    public void Files_HaveTheSampleCharacters(string language)
    {
        foreach ((string file, FontFile font) in Fonts(language))
        {
            IReadOnlySet<int> has = font.Characters();
            // A character no font has: the reader must not find everything.
            Assert.False(has.Contains(0xFFFF), file);
            Assert.Equal(file + ": ", $"{file}: {Hex(Font(language).Sample.EnumerateRunes().Select(r => r.Value).Where(c => !has.Contains(c)))}");
        }
    }

    /// <summary>
    /// The game's texts in the language, and the English ones it falls back to. Only the character map: zh-cn's U+2B695 is in the font, but
    /// the game's text path cannot draw beyond U+FFFF with any font (tools/fonts-lang/README.md). Skipped without the game.
    /// </summary>
    [GameLangFilesTheory]
    [MemberData(nameof(Languages))]
    public void Files_HaveEveryCharacterOfTheGamesTexts(string language)
    {
        var wanted = new HashSet<int>();
        foreach (string name in new[] { language, "en" })
        {
            string text = File.ReadAllText(Path.Combine(GameLangFilesTheoryAttribute.Folder, name + ".json"));
            text = Regex.Replace(text, @"\\u([0-9a-fA-F]{4})", m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());
            // Without control characters (line breaks, a byte order mark).
            wanted.UnionWith(text.EnumerateRunes().Where(r => !Rune.IsControl(r) && r.Value != 0xFEFF).Select(r => r.Value));
        }
        Assert.True(wanted.Count > 100, $"Only {wanted.Count} characters in {language}.json and en.json.");
        foreach ((string file, FontFile font) in Fonts(language))
        {
            IReadOnlySet<int> has = font.Characters();
            Assert.Equal(file + ": ", $"{file}: {Hex(wanted.Where(c => !has.Contains(c)))}");
        }
    }

    // ---------- OpenType reader ----------

    /// <summary>Just enough of an OpenType file: the name table, the bold flags and the character map (formats 4 and 12).</summary>
    internal sealed class FontFile
    {
        private readonly byte[] data;
        private readonly Dictionary<string, int> tables = new(StringComparer.Ordinal);

        public FontFile(byte[] data)
        {
            this.data = data;
            int count = U16(4);
            for (int i = 0; i < count; i++)
            {
                int record = 12 + (i * 16);
                tables[Encoding.ASCII.GetString(data, record, 4)] = (int)U32(record + 8);
            }
        }

        /// <summary>head.macStyle, bit 0.</summary>
        public bool HeadBold => (U16(tables["head"] + 44) & 1) != 0;

        /// <summary>OS/2.fsSelection, bit 5.</summary>
        public bool Os2Bold => (U16(tables["OS/2"] + 62) & 0x20) != 0;

        /// <summary>Every record of a name ID, all platforms and languages.</summary>
        public List<string> Names(int id)
        {
            var names = new List<string>();
            int table = tables["name"];
            int count = U16(table + 2);
            int strings = table + U16(table + 4);
            for (int i = 0; i < count; i++)
            {
                int record = table + 6 + (i * 12);
                if (U16(record + 6) == id)
                {
                    // Platform 1 (Macintosh) is single-byte, the others UTF-16.
                    Encoding encoding = U16(record) == 1 ? Encoding.Latin1 : Encoding.BigEndianUnicode;
                    names.Add(encoding.GetString(data, strings + U16(record + 10), U16(record + 8)));
                }
            }
            return names;
        }

        /// <summary>The characters with a glyph (not .notdef), over the Unicode character maps.</summary>
        public IReadOnlySet<int> Characters()
        {
            var characters = new HashSet<int>();
            int table = tables["cmap"];
            int count = U16(table + 2);
            for (int i = 0; i < count; i++)
            {
                int record = table + 4 + (i * 8);
                int platform = U16(record);
                int encoding = U16(record + 2);
                if (platform != 0 && !(platform == 3 && encoding is 1 or 10))
                {
                    continue;
                }
                int map = table + (int)U32(record + 4);
                switch (U16(map))
                {
                    case 4:
                        ReadFormat4(map, characters);
                        break;
                    case 12:
                        ReadFormat12(map, characters);
                        break;
                }
            }
            return characters;
        }

        private void ReadFormat4(int map, HashSet<int> characters)
        {
            int twice = U16(map + 6);
            int ends = map + 14;
            int starts = ends + twice + 2;
            int deltas = starts + twice;
            int offsets = deltas + twice;
            for (int segment = 0; segment < twice; segment += 2)
            {
                int start = U16(starts + segment);
                int end = U16(ends + segment);
                int delta = U16(deltas + segment);
                int offset = U16(offsets + segment);
                for (int c = start; c <= end; c++)
                {
                    int glyph = c;
                    if (offset != 0)
                    {
                        glyph = U16(offsets + segment + offset + ((c - start) * 2));
                        if (glyph == 0)
                        {
                            continue;
                        }
                    }
                    if (((glyph + delta) & 0xFFFF) != 0)
                    {
                        characters.Add(c);
                    }
                }
            }
        }

        private void ReadFormat12(int map, HashSet<int> characters)
        {
            uint groups = U32(map + 12);
            for (int i = 0; i < groups; i++)
            {
                int group = map + 16 + (i * 12);
                uint start = U32(group);
                uint end = U32(group + 4);
                uint glyph = U32(group + 8);
                for (uint c = start; c <= end; c++)
                {
                    if (glyph + (c - start) != 0)
                    {
                        characters.Add((int)c);
                    }
                }
            }
        }

        private int U16(int offset) => BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(offset));

        private uint U32(int offset) => BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
    }
}

/// <summary>
/// A theory that skips with a clear message when the game's language files are not present. Not the same as an installed game: a reference
/// folder to build against has the dlls without the assets.
/// </summary>
public sealed class GameLangFilesTheoryAttribute : TheoryAttribute
{
    public GameLangFilesTheoryAttribute()
    {
        if (!File.Exists(Path.Combine(Folder, "en.json")))
        {
            Skip = $"No Vintage Story language files in {Folder} (set VINTAGE_STORY to the game folder).";
        }
    }

    internal static string Folder => Path.Combine(MainMenuApiGuardTests.GameDir, "assets", "game", "lang");
}

/// <summary>A fact with the same condition as <see cref="GameLangFilesTheoryAttribute"/>.</summary>
public sealed class GameLangFilesFactAttribute : FactAttribute
{
    public GameLangFilesFactAttribute() => Skip = new GameLangFilesTheoryAttribute().Skip;
}
