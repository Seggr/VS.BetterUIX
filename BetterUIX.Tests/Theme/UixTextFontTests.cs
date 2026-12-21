using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Vanilla;
using Newtonsoft.Json.Linq;
using Xunit;
using Failures = BetterUIX.Tests.Theme.UixLanguageFontsTests.Failures;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// The font of one text in a language that may not be the loaded one (<see cref="UixLanguageFonts.ForText"/>): a language's own name and the
/// restart notice in the language just picked, under every UI language. What a font draws comes from the character maps of the shipped files
/// (<see cref="FontSystem"/>), so a wrong pick is a missing character here as it is in the game.
/// </summary>
public class UixTextFontTests
{
    private const string Arabic = "ar";
    private const string Alegreya = "Alegreya Sans";
    private const string SansSerif = "sans-serif";

    private static readonly string[] Languages = UixLanguageFontsTests.Languages;
    private static readonly Dictionary<string, (string Family, string Standard, string Decorative)> Shipped = UixLanguageFontsTests.Shipped;
    private static readonly bool[] Both = { false, true };

    /// <summary>Texts for a machine without the game: every language's own name as in languages.json, then words with its special letters.</summary>
    private static readonly Dictionary<string, string[]> Samples = new(StringComparer.Ordinal)
    {
        ["en"] = new[] { "English", "Please restart the game for changes to take effect." },
        ["ar"] = new[] { "\u0639\u0631\u0628\u0649", "\u064a\u0631\u062c\u0649 \u0625\u0639\u0627\u062f\u0629 \u062a\u0634\u063a\u064a\u0644 \u0627\u0644\u0644\u0639\u0628\u0629 \u0644\u062a\u0637\u0628\u064a\u0642 \u0627\u0644\u062a\u063a\u064a\u064a\u0631\u0627\u062a." },
        ["be"] = new[] { "\u0411\u0435\u043b\u0430\u0440\u0443\u0441\u043a\u0430\u044f", "\u041f\u0435\u0440\u0430\u0437\u0430\u043f\u0443\u0441\u0446\u0456\u0446\u0435 \u0433\u0443\u043b\u044c\u043d\u044e, \u043a\u0430\u0431 \u0437\u043c\u0435\u043d\u044b \u045e\u0441\u0442\u0443\u043f\u0456\u043b\u0456 \u045e \u0441\u0456\u043b\u0443." },
        ["bg"] = new[] { "\u0431\u044a\u043b\u0433\u0430\u0440\u0441\u043a\u0438", "\u0429\u0430\u0431 \u0441 \u041c\u043e\u0434\u043e\u0432\u0435" },
        ["cs"] = new[] { "\u010cech", "P\u0159\u00edli\u0161 \u017elu\u0165ou\u010dk\u00fd k\u016f\u0148 \u00fap\u011bl \u010f\u00e1belsk\u00e9 \u00f3dy" },
        ["da"] = new[] { "Dansk", "Genstart spillet, s\u00e5 \u00e6ndringerne tr\u00e6der i kraft. \u00d8" },
        ["nl"] = new[] { "Nederlands", "Herstart het spel, \u00e9\u00e9n" },
        ["fi"] = new[] { "Viimeistely", "K\u00e4ynnist\u00e4 peli uudelleen, hyv\u00e4\u00e4 y\u00f6t\u00e4" },
        ["fr"] = new[] { "Fran\u00e7ais", "Veuillez red\u00e9marrer le jeu : \u0153uvre, \u00e7a, o\u00f9, \u00ab oui \u00bb" },
        ["de"] = new[] { "Deutsch", "Bitte starte das Spiel neu, damit die \u00c4nderungen wirksam werden. \u00df" },
        ["hu"] = new[] { "Magyar", "\u00c1rv\u00edzt\u0171r\u0151 t\u00fck\u00f6rf\u00far\u00f3g\u00e9p" },
        ["eo"] = new[] { "Esperanto", "e\u0125o\u015dan\u011do \u0109iu\u0135a\u016dde" },
        ["is"] = new[] { "\u00cdslenska", "K\u00e6mi n\u00fd \u00f6xi h\u00e9r, ykist \u00fej\u00f3fum n\u00fa b\u00e6\u00f0i v\u00edl og \u00e1drepa" },
        ["it"] = new[] { "Italiano", "Riavvia il gioco, perch\u00e9 \u00e8 cos\u00ec" },
        ["ja"] = new[] { "\u65e5\u672c\u8a9e", "\u5909\u66f4\u3092\u6709\u52b9\u306b\u3059\u308b\u306b\u306f\u3001\u30b2\u30fc\u30e0\u3092\u518d\u8d77\u52d5\u3057\u3066\u304f\u3060\u3055\u3044\u3002" },
        ["ko"] = new[] { "\ud55c\uad6d\uc5b4", "\ubcc0\uacbd \uc0ac\ud56d\uc744 \uc801\uc6a9\ud558\ub824\uba74 \uac8c\uc784\uc744 \ub2e4\uc2dc \uc2dc\uc791\ud558\uc138\uc694." },
        ["lt"] = new[] { "Lietuvi\u0173", "\u012elinkdama fechtuotojo \u0161paga sublyk\u010diojusi pragr\u0119\u017e\u0117 apval\u0173 arb\u016bz\u0105" },
        ["no"] = new[] { "Norsk", "Vennligst start spillet p\u00e5 nytt, \u00e6rlig \u00f8l" },
        ["pl"] = new[] { "Polski", "Za\u017c\u00f3\u0142\u0107 g\u0119\u015bl\u0105 ja\u017a\u0144" },
        ["pt-pt"] = new[] { "Portugu\u00eas", "Reinicie o jogo para as altera\u00e7\u00f5es" },
        ["pt-br"] = new[] { "Portugu\u00eas, brasileira", "Por favor, reinicie o jogo, as mudan\u00e7as n\u00e3o t\u00eam efeito" },
        ["ru"] = new[] { "\u0420\u0443\u0441\u0441\u043a\u0438\u0439", "\u041f\u043e\u0436\u0430\u043b\u0443\u0439\u0441\u0442\u0430, \u043f\u0435\u0440\u0435\u0437\u0430\u043f\u0443\u0441\u0442\u0438\u0442\u0435 \u0438\u0433\u0440\u0443, \u0447\u0442\u043e\u0431\u044b \u0438\u0437\u043c\u0435\u043d\u0435\u043d\u0438\u044f \u0432\u0441\u0442\u0443\u043f\u0438\u043b\u0438 \u0432 \u0441\u0438\u043b\u0443." },
        ["sr"] = new[] { "\u0421\u0440\u043f\u0441\u043a\u0438", "\u0409\u0443\u0431\u0430\u0437\u043d\u0438 \u0444\u0435\u045a\u0435\u0440\u045f\u0438\u0458\u0430 \u0447\u0430\u0452\u0430\u0432\u043e\u0433 \u043b\u0438\u0446\u0430 \u0445\u043e\u045b\u0435 \u0434\u0430 \u043c\u0438 \u043f\u043e\u043a\u0430\u0436\u0435 \u0448\u0442\u043e\u0441" },
        ["es-es"] = new[] { "Espa\u00f1ol", "\u00bfReiniciar? \u00a1S\u00ed, ma\u00f1ana!" },
        ["es-419"] = new[] { "Espa\u00f1ol, latinoamerica", "\u00a1Por favor, reinicia el juego!" },
        ["sk"] = new[] { "Slovensky", "K\u0155de\u013e \u0161\u0165astn\u00fdch \u010fat\u013eov u\u010d\u00ed pri \u00fast\u00ed V\u00e1hu m\u013akveho ko\u0148a" },
        ["sv-se"] = new[] { "Svenska", "Starta om spelet f\u00f6r att \u00e4ndringarna ska tr\u00e4da i kraft, p\u00e5" },
        ["th"] = new[] { "\u0e41\u0e1a\u0e1a\u0e44\u0e17\u0e22", "\u0e42\u0e1b\u0e23\u0e14\u0e40\u0e23\u0e34\u0e48\u0e21\u0e40\u0e01\u0e21\u0e43\u0e2b\u0e21\u0e48\u0e40\u0e1e\u0e37\u0e48\u0e2d\u0e43\u0e2b\u0e49\u0e01\u0e32\u0e23\u0e15\u0e31\u0e49\u0e07\u0e04\u0e48\u0e32\u0e17\u0e33\u0e07\u0e32\u0e19" },
        ["tr"] = new[] { "T\u00fcrk\u00e7e", "De\u011fi\u015fikliklerin etkili olmas\u0131 i\u00e7in oyunu yeniden ba\u015flat\u0131n. \u0130" },
        ["uk"] = new[] { "\u0423\u043a\u0440\u0430\u0457\u043d\u0441\u044c\u043a\u0430", "\u0411\u0443\u0434\u044c \u043b\u0430\u0441\u043a\u0430, \u043f\u0435\u0440\u0435\u0437\u0430\u043f\u0443\u0441\u0442\u0456\u0442\u044c \u0433\u0440\u0443, \u0449\u043e\u0431 \u0437\u043c\u0456\u043d\u0438 \u043d\u0430\u0431\u0443\u043b\u0438 \u0447\u0438\u043d\u043d\u043e\u0441\u0442\u0456. \u0490 \u0454" },
        ["vi"] = new[] { "Ti\u1ebfng Vi\u1ec7t", "H\u00e3y kh\u1edfi \u0111\u1ed9ng l\u1ea1i tr\u00f2 ch\u01a1i \u0111\u1ec3 thay \u0111\u1ed5i c\u00f3 hi\u1ec7u l\u1ef1c." },
        ["zh-cn"] = new[] { "Chinese Simplified", "\u8bf7\u91cd\u542f\u6e38\u620f\u4ee5\u4f7f\u66f4\u6539\u751f\u6548\u3002" },
        ["zh-tw"] = new[] { "Chinese Traditional", "\u8acb\u91cd\u555f\u904a\u6232\u4f7f\u8a2d\u5b9a\u8b8a\u66f4\u751f\u6548." },
    };

    // ---------- Model of the font system ----------

    /// <summary>
    /// Alegreya Sans and the shipped language fonts with the characters of their files (only those every cut has), the latter only once
    /// loaded; vanilla's Windows fonts, when installed, with the characters of ours for the same language; every other name, like an unknown
    /// family in Cairo, draws as <c>sans-serif</c>: Latin, Cyrillic, Vietnamese and Arabic, no Chinese, Japanese, Korean or Thai. Chinese is
    /// not shipped: without its files it has the characters of the Windows code page (<see cref="CodePage"/>).
    /// </summary>
    private sealed class FontSystem
    {
        private static readonly string Assets = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "assets", "betteruix");
        private static readonly Lazy<IReadOnlySet<int>> Theme = new(() => Common(Path.Combine(Assets, "fonts")));

        private static readonly Dictionary<string, Lazy<IReadOnlySet<int>>> ByLanguage = Shipped.Keys.ToDictionary(
            language => language, language => new Lazy<IReadOnlySet<int>>(() => language is not ("zh-cn" or "zh-tw")
                || Directory.Exists(Path.Combine(Assets, "fonts-lang", language))
                ? Common(Path.Combine(Assets, "fonts-lang", language)) : CodePage(language == "zh-cn" ? 936 : 950)));

        private readonly HashSet<string> loaded = new(StringComparer.Ordinal);

        /// <summary>Why no shipped font can be loaded, or null.</summary>
        public string? ShippedProblem { get; init; }

        public bool VanillaInstalled { get; init; }

        /// <summary>Whether BetterUIX's Chinese fonts are there; they are not shipped.</summary>
        public bool ChineseThere { get; init; }

        /// <summary>The languages whose shipped font was asked for, in order.</summary>
        public List<string> Asked { get; } = new();

        public string? Problem(UixLanguageFont font)
        {
            Asked.Add(font.Language);
            string? problem = ShippedProblem ?? (IsChinese(font.Language) && !ChineseThere ? UixLanguageFonts.NoFiles : null);
            if (problem is null)
            {
                loaded.Add(font.Language);
            }
            return problem;
        }

        public bool Resolves(string family) => family == Alegreya || LanguageOf(family) is not null;

        /// <summary>Written on its own, not with UixGlyphCheck.VisibleCharacters.</summary>
        public bool Draws(string family, string text) => Missing(family, text).Length == 0;

        public string Missing(string family, string text)
            => string.Join(" ", text.EnumerateRunes().Where(r => !Rune.IsWhiteSpace(r) && !Has(family, r.Value)).Select(r => $"U+{r.Value:X4}"));

        public string? ForText(UixTextFontInputs inputs) => UixLanguageFonts.ForText(inputs, Problem, Resolves, Draws);

        private bool Has(string family, int character)
            => family == Alegreya ? Theme.Value.Contains(character)
                : LanguageOf(family) is { } language ? ByLanguage[language].Value.Contains(character)
                : character is (>= 0x20 and <= 0x24F) or (>= 0x300 and <= 0x36F) or (>= 0x400 and <= 0x52F) or (>= 0x600 and <= 0x6FF)
                    or (>= 0x1E00 and <= 0x1EFF) or (>= 0x2010 and <= 0x203A);

        private string? LanguageOf(string family)
        {
            foreach ((string language, (string shipped, string standard, _)) in Shipped)
            {
                if ((family == shipped && loaded.Contains(language)) || (family == standard && VanillaInstalled))
                {
                    return language;
                }
            }
            return null;
        }

        /// <summary>Printable ASCII and every character of a Windows double-byte code page.</summary>
        private static IReadOnlySet<int> CodePage(int page)
        {
            Encoding encoding = CodePagesEncodingProvider.Instance.GetEncoding(page, EncoderFallback.ExceptionFallback, DecoderFallback.ReplacementFallback)!;
            var characters = new HashSet<int>(Enumerable.Range(0x20, 0x5F));
            for (int first = 0x81; first <= 0xFE; first++)
            {
                for (int second = 0x40; second <= 0xFE; second++)
                {
                    string text = encoding.GetString(new[] { (byte)first, (byte)second });
                    if (text.Length == 1 && text[0] != '\uFFFD')
                    {
                        characters.Add(text[0]);
                    }
                }
            }
            Assert.InRange(characters.Count, 13000, 25000);
            return characters;
        }

        private static IReadOnlySet<int> Common(string folder)
        {
            HashSet<int>? common = null;
            foreach (string file in Directory.GetFiles(folder, "*.ttf"))
            {
                IReadOnlySet<int> characters = new UixShippedLanguageFontsTests.FontFile(File.ReadAllBytes(file)).Characters();
                if (common is null)
                {
                    common = new HashSet<int>(characters);
                }
                else
                {
                    common.IntersectWith(characters);
                }
            }
            return common ?? throw new InvalidOperationException("No fonts in " + folder);
        }
    }

    private static bool IsChinese(string language) => language is "zh-cn" or "zh-tw";

    /// <summary>
    /// The font system with BetterUIX's fonts usable, and the family expected for a language's text: Chinese with its fonts there, or as
    /// shipped, without them and with vanilla's.
    /// </summary>
    private static (Func<FontSystem> System, Func<string, string> OwnFont) Fonts(bool chineseThere)
        => (() => new FontSystem { ChineseThere = chineseThere, VanillaInstalled = !chineseThere },
            target => IsChinese(target) && !chineseThere ? Shipped[target].Standard : Shipped[target].Family);

    /// <summary>The typography of the UI running in <paramref name="language"/> after <paramref name="picked"/> was chosen in the settings, not loaded yet.</summary>
    private static UixTypography Ui(FontSystem system, string language, string picked, bool enabled)
    {
        (string Standard, string Decorative) Written(string code)
            => Shipped.TryGetValue(code, out var font) ? (font.Standard, font.Decorative) : (SansSerif, code == Arabic ? SansSerif : "Lora");
        return UixLanguageFonts.Decide(new UixLanguageFontInputs
        {
            Language = language,
            StartupStandard = Written(language).Standard,
            StartupDecorative = Written(language).Decorative,
            ConfiguredStandard = Written(picked).Standard,
            ConfiguredDecorative = Written(picked).Decorative,
            Enabled = enabled,
        }, system.Problem, system.Resolves, system.Draws).Apply(new UixTypography());
    }

    /// <summary>
    /// Every UI language with every text of every target language. <paramref name="ownFont"/> is the expected family for a text of a language
    /// with a shipped font that the UI font cannot draw; <paramref name="everythingDrawn"/> false: that family may lack the script.
    /// </summary>
    private static void CheckEveryPair(Func<string, IEnumerable<string>> texts, Func<FontSystem> newSystem, bool enabled, Func<string, string> ownFont,
        bool everythingDrawn)
    {
        var failures = new Failures();
        int changed = 0;
        foreach (string ui in Languages)
        {
            foreach (string target in Languages)
            {
                foreach (string text in texts(target))
                {
                    FontSystem system = newSystem();
                    UixTypography around = Ui(system, ui, target, enabled);
                    string uiFont = around.FontFamily;
                    system.Asked.Clear();
                    string context = $"UI '{ui}' in {uiFont}, '{target}' text \"{text}\"";
                    bool uiDraws = system.Draws(uiFont, text);
                    string expected = uiDraws ? uiFont
                        : Shipped.ContainsKey(target) ? ownFont(target)
                        : target == Arabic ? SansSerif
                        : system.Draws(Alegreya, text) ? Alegreya : SansSerif;

                    string? family = system.ForText(new UixTextFontInputs { Language = target, Text = text, UiFont = uiFont, Enabled = enabled });

                    failures.Check(context, expected == uiFont ? null : expected, family);
                    failures.Check(context + " shipped fonts asked for", enabled && !uiDraws && Shipped.ContainsKey(target) ? target : "",
                        string.Join(",", system.Asked.Distinct()));
                    failures.Check(context + " typography", expected, UixLanguageFonts.WithTextFont(around, family).FontFamily);
                    if (everythingDrawn || !Shipped.ContainsKey(target))
                    {
                        failures.Check($"{context} missing in {family ?? uiFont}", "", system.Missing(family ?? uiFont, text));
                    }
                    changed += family is null ? 0 : 1;
                }
            }
        }
        failures.AssertNone();
        Assert.True(changed > 100, $"Only {changed} texts got a font of their own.");
    }

    private static IEnumerable<string> SampleTexts(string language) => Samples[language];

    private static readonly Lazy<Dictionary<string, List<string>>> GameTexts = new(ReadGameTexts);

    /// <summary>The language's own name and the two notices as the settings window shows them; English where the language has none (Lang.GetL).</summary>
    private static Dictionary<string, List<string>> ReadGameTexts()
    {
        string folder = GameLangFilesTheoryAttribute.Folder;
        JObject Read(string language) => JObject.Parse(File.ReadAllText(Path.Combine(folder, language + ".json")));
        JObject english = Read("en");
        var texts = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (JToken entry in JArray.Parse(File.ReadAllText(Path.Combine(folder, "languages.json"))))
        {
            string code = (string)entry["code"]!;
            JObject own = Read(code);
            var list = new List<string> { (string)entry["name"]! };
            foreach (string key in new[] { "setting-notice-restart", "setting-notice-lang-communitycreated" })
            {
                list.Add(UixSettingsText.StripVtml((string?)own[key] ?? (string)english[key]!));
            }
            texts[code] = list;
        }
        return texts;
    }

    // ---------- Every language in every language ----------

    /// <summary>The model tells the scripts apart; otherwise the pair tests would prove nothing.</summary>
    [Fact]
    public void Model_FontsDrawTheirOwnScriptOnly()
    {
        Assert.Equal(Languages.Order(StringComparer.Ordinal), Samples.Keys.Order(StringComparer.Ordinal));
        var system = new FontSystem { ChineseThere = true };
        foreach (string language in Languages)
        {
            string text = Samples[language][1];
            bool script = Shipped.ContainsKey(language);
            Assert.True(system.Draws(SansSerif, text) == !script, $"{SansSerif}, {language}: {system.Missing(SansSerif, text)}");
            Assert.True(system.Draws(Alegreya, text) == (!script && language != Arabic), $"{Alegreya}, {language}: {system.Missing(Alegreya, text)}");
        }
        foreach (UixLanguageFont font in UixLanguageFonts.All)
        {
            // Not loaded yet: the name draws in the fallback.
            Assert.False(system.Draws(font.Family, Samples[font.Language][1]), font.Family);
            system.Problem(font);
            Assert.Equal("", system.Missing(font.Family, Samples[font.Language][1]));
            Assert.False(system.Draws(font.Family, Samples[Arabic][1]), font.Family);
        }
        Assert.False(system.Draws("BetterUIX Sans Thai", Samples["ja"][1]));
        Assert.False(system.Draws("BetterUIX Sans JP", Samples["ko"][1]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Samples_EveryPair_FontDrawsTheText(bool chineseThere)
        => CheckEveryPair(SampleTexts, Fonts(chineseThere).System, true, Fonts(chineseThere).OwnFont, true);

    [GameLangFilesTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void GameTexts_EveryPair_FontDrawsTheText(bool chineseThere)
    {
        Assert.Equal(Languages.Order(StringComparer.Ordinal), GameTexts.Value.Keys.Order(StringComparer.Ordinal));
        CheckEveryPair(target => GameTexts.Value[target], Fonts(chineseThere).System, true, Fonts(chineseThere).OwnFont, true);
    }

    /// <summary>As shipped, on a system without vanilla's Chinese fonts: sans-serif, never another language's font.</summary>
    [Fact]
    public void ChineseText_NoFontAnywhere_SansSerif()
    {
        foreach (string ui in Languages.Where(l => !IsChinese(l)))
        {
            foreach (string target in new[] { "zh-cn", "zh-tw" })
            {
                var system = new FontSystem();
                string uiFont = Ui(system, ui, target, true).FontFamily;
                string text = Samples[target][1];
                string? family = system.ForText(new UixTextFontInputs { Language = target, Text = text, UiFont = uiFont });
                Assert.Equal((ui, system.Draws(uiFont, text) || uiFont == SansSerif ? null : SansSerif), (ui, family));
            }
        }
    }

    [Fact]
    public void ShippedFontsUnusable_EveryPair_VanillasFont()
        => CheckEveryPair(SampleTexts, () => new FontSystem { ShippedProblem = "not registered", VanillaInstalled = true }, true,
            target => Shipped[target].Standard, true);

    /// <summary>Nothing on the PC has the script: sans-serif, the best guess of what the system falls back to.</summary>
    [Fact]
    public void ShippedFontsUnusable_NoVanillaFonts_EveryPair_SansSerif()
        => CheckEveryPair(SampleTexts, () => new FontSystem { ShippedProblem = "not registered" }, true, _ => SansSerif, false);

    /// <summary>Switched off, every shipped font would be usable but is never asked for.</summary>
    [Fact]
    public void SwitchOff_EveryPair_VanillasFont_ShippedNeverAsked()
        => CheckEveryPair(SampleTexts, () => new FontSystem { VanillaInstalled = true }, false, target => Shipped[target].Standard, true);

    /// <summary>Known limit: switched off and without vanilla's font (Japanese on a PC without meiryo) the text ends at sans-serif.</summary>
    [Fact]
    public void SwitchOff_NoVanillaFonts_Japanese_KnownLimit_SansSerif()
    {
        var system = new FontSystem();
        string text = Samples["ja"][1];
        Assert.Equal(SansSerif, system.ForText(new UixTextFontInputs { Language = "ja", Text = text, UiFont = Alegreya, Enabled = false }));
        Assert.Empty(system.Asked);
        Assert.False(system.Draws(SansSerif, text));
    }

    /// <summary>The game names both Chinese languages in Latin letters: the language list loads no Chinese font for them.</summary>
    [Fact]
    public void ChineseNames_AreLatin_LoadNothing()
    {
        foreach (string ui in Languages)
        {
            foreach (string target in new[] { "zh-cn", "zh-tw" })
            {
                var system = new FontSystem();
                string uiFont = Ui(system, ui, ui, true).FontFamily;
                system.Asked.Clear();
                Assert.Null(system.ForText(new UixTextFontInputs { Language = target, Text = Samples[target][0], UiFont = uiFont }));
                Assert.Empty(system.Asked);
            }
        }
    }

    // ---------- The rules, one by one ----------

    /// <summary>
    /// ForText with <paramref name="drawing"/> as the only families that draw anything; returns the family and every question asked:
    /// <c>shipped:language</c>, <c>resolves:family</c>, <c>draws:family</c>.
    /// </summary>
    private static (string? Family, List<string> Log) Ask(UixTextFontInputs inputs, string[] drawing, string? problem = null, string[]? installed = null)
    {
        var log = new List<string>();
        string? family = UixLanguageFonts.ForText(inputs,
            font =>
            {
                log.Add("shipped:" + font.Language);
                return problem;
            },
            name =>
            {
                log.Add("resolves:" + name);
                return installed?.Contains(name) == true;
            },
            (name, _) =>
            {
                log.Add("draws:" + name);
                return drawing.Contains(name);
            });
        return (family, log);
    }

    private static UixTextFontInputs Text(string? language, string? player = null, bool enabled = true, string? ui = "UI")
        => new() { Language = language, Text = "text", UiFont = ui, PlayerFont = player, Enabled = enabled };

    [Fact]
    public void UiFontDrawsIt_Null_NothingElseAsked()
    {
        foreach (string language in Languages)
        {
            (string? family, List<string> log) = Ask(Text(language, player: "Player"), new[] { "UI", "Player", Alegreya, SansSerif });
            Assert.Null(family);
            Assert.Equal(new[] { "draws:UI" }, log);
        }
    }

    [Fact]
    public void BlankText_Null_NothingAsked()
    {
        foreach (string? text in new[] { null, "", " ", "\n\t", "\u00a0" })
        {
            (string? family, List<string> log) = Ask(Text("ja") with { Text = text }, Array.Empty<string>());
            Assert.Null(family);
            Assert.Empty(log);
        }
    }

    [Fact]
    public void PlayersFontDrawsIt_Wins_ShippedNeverAsked()
    {
        foreach (string language in Languages)
        {
            foreach (bool enabled in Both)
            {
                (string? family, List<string> log) = Ask(Text(language, player: " Player ", enabled: enabled), new[] { "Player", Alegreya, SansSerif });
                Assert.Equal("Player", family);
                Assert.Equal(new[] { "draws:UI", "draws:Player" }, log);
            }
        }
    }

    [Fact]
    public void PlayersFontLacksIt_NextRule()
    {
        foreach (string language in Languages)
        {
            string expected = Shipped.TryGetValue(language, out var shipped) ? shipped.Family : language == Arabic ? SansSerif : Alegreya;
            foreach (string? player in new[] { "Player", null, "", "  " })
            {
                Assert.Equal(expected, Ask(Text(language, player), new[] { Alegreya, SansSerif }).Family);
            }
        }
    }

    [Fact]
    public void ShippedLanguage_ShippedFont_WithoutAskingForVanillas()
    {
        foreach (string language in Shipped.Keys)
        {
            foreach (string code in new[] { language, " " + language.ToUpperInvariant() + " " })
            {
                (string? family, List<string> log) = Ask(Text(code), Array.Empty<string>(), installed: new[] { Shipped[language].Standard });
                Assert.Equal(Shipped[language].Family, family);
                Assert.Equal(new[] { "draws:UI", "shipped:" + language }, log);
            }
        }
    }

    [Fact]
    public void ShippedLanguage_WithoutShippedFont_VanillasOnlyWhenItResolvesAndDraws()
    {
        foreach (string language in Shipped.Keys)
        {
            string standard = Shipped[language].Standard;
            foreach (bool enabled in Both)
            {
                UixTextFontInputs inputs = Text(language, enabled: enabled);
                string? problem = enabled ? "not registered" : null;
                Assert.Equal(standard, Ask(inputs, new[] { standard, SansSerif }, problem, new[] { standard }).Family);
                // Installed but without the script (another font answers to the name).
                Assert.Equal(SansSerif, Ask(inputs, new[] { SansSerif }, problem, new[] { standard }).Family);
                // Not installed: the name would draw in the fallback, so whether that draws does not matter.
                Assert.Equal(SansSerif, Ask(inputs, new[] { standard }, problem).Family);
                Assert.Equal(enabled, Ask(inputs, Array.Empty<string>(), problem).Log.Contains("shipped:" + language));
            }
        }
    }

    /// <summary>Vanilla's font is judged by the script's sample, not by the one text.</summary>
    [Fact]
    public void ShippedLanguage_VanillasFont_JudgedByTheSample()
    {
        foreach (UixLanguageFont font in UixLanguageFonts.All)
        {
            var asked = new List<string>();
            UixLanguageFonts.ForText(Text(font.Language), _ => "not registered", _ => true, (family, text) =>
            {
                asked.Add(family + ":" + text);
                return false;
            });
            Assert.Equal(new[] { "UI:text", font.VanillaStandard + ":" + font.Sample }, asked);
        }
    }

    [Fact]
    public void Arabic_SansSerif_WhateverItDraws()
    {
        foreach (string code in new[] { "ar", " AR " })
        {
            foreach (bool enabled in Both)
            {
                foreach (string[] drawing in new[] { Array.Empty<string>(), new[] { Alegreya }, new[] { SansSerif } })
                {
                    (string? family, List<string> log) = Ask(Text(code, enabled: enabled), drawing, installed: new[] { "meiryo" });
                    Assert.Equal(SansSerif, family);
                    Assert.DoesNotContain(log, question => question.StartsWith("shipped:", StringComparison.Ordinal));
                }
            }
        }
    }

    [Fact]
    public void OtherLanguages_AlegreyaThenSansSerifThenTheUiFont()
    {
        foreach (string? language in Languages.Where(l => l != Arabic && !Shipped.ContainsKey(l)).Append(null).Append("").Append("xx"))
        {
            foreach (bool enabled in Both)
            {
                UixTextFontInputs inputs = Text(language, enabled: enabled);
                Assert.Equal(Alegreya, Ask(inputs, new[] { Alegreya, SansSerif }).Family);
                Assert.Equal(SansSerif, Ask(inputs, new[] { SansSerif }).Family);
                (string? family, List<string> log) = Ask(inputs, Array.Empty<string>());
                Assert.Null(family);
                Assert.Equal(new[] { "draws:UI", "draws:" + Alegreya, "draws:" + SansSerif }, log);
            }
        }
    }

    [Fact]
    public void SameFontAsTheUi_Null()
    {
        // No font draws the text, and the rule ends at the font the UI has already.
        Assert.Null(Ask(Text("ar", ui: SansSerif), Array.Empty<string>()).Family);
        Assert.Null(Ask(Text("ar", ui: " Sans-Serif "), Array.Empty<string>()).Family);
        Assert.Null(Ask(Text("ja", enabled: false, ui: SansSerif), Array.Empty<string>()).Family);
        foreach (string language in Shipped.Keys)
        {
            Assert.Null(Ask(Text(language, ui: Shipped[language].Family), Array.Empty<string>()).Family);
            Assert.Null(Ask(Text(language, ui: Shipped[language].Family.ToUpperInvariant()), Array.Empty<string>()).Family);
        }
    }

    [Fact]
    public void BlankUiFont_IsSansSerif()
    {
        foreach (string? ui in new[] { null, "", "  " })
        {
            (string? family, List<string> log) = Ask(Text("de", ui: ui), new[] { SansSerif });
            Assert.Null(family);
            Assert.Equal(new[] { "draws:" + SansSerif }, log);
            Assert.Null(Ask(Text("ar", ui: ui), Array.Empty<string>()).Family);
            Assert.Equal(Alegreya, Ask(Text("de", ui: ui), new[] { Alegreya }).Family);
        }
    }

    [Fact]
    public void Inputs_Defaults()
    {
        var inputs = new UixTextFontInputs();
        Assert.True(inputs.Enabled);
        Assert.Equal((null, null, null, null), (inputs.Language, inputs.Text, inputs.UiFont, inputs.PlayerFont));
    }

    [Fact]
    public void ForText_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>("inputs", () => UixLanguageFonts.ForText(null!, _ => null, _ => true, (_, _) => true));
        // Also when the text needs no font.
        foreach (UixTextFontInputs inputs in new[] { Text("ja"), new UixTextFontInputs() })
        {
            Assert.Throws<ArgumentNullException>("bundledProblem", () => UixLanguageFonts.ForText(inputs, null!, _ => true, (_, _) => true));
            Assert.Throws<ArgumentNullException>("resolves", () => UixLanguageFonts.ForText(inputs, _ => null, null!, (_, _) => true));
            Assert.Throws<ArgumentNullException>("draws", () => UixLanguageFonts.ForText(inputs, _ => null, _ => true, null!));
        }
    }

    // ---------- WithTextFont ----------

    [Fact]
    public void WithTextFont_NoFamilyOrTheSame_SameInstance()
    {
        foreach (UixTypography typography in new[] { new UixTypography(), new UixTypography { FontFamily = "BetterUIX Sans JP", MediumFontFamily = "" } })
        {
            foreach (string? family in new[] { null, "", "  ", typography.FontFamily, " " + typography.FontFamily.ToUpperInvariant() + " " })
            {
                Assert.Same(typography, UixLanguageFonts.WithTextFont(typography, family));
            }
        }
    }

    [Fact]
    public void WithTextFont_AlegreyaSans_BringsItsMediumRoleBack()
    {
        var japanese = new UixTypography { FontFamily = "BetterUIX Sans JP", DecorativeFontFamily = "BetterUIX Sans JP", MediumFontFamily = "" };
        foreach (string family in new[] { Alegreya, " alegreya sans " })
        {
            Assert.Equal(japanese with { FontFamily = Alegreya, MediumFontFamily = "Alegreya Sans Medium" }, UixLanguageFonts.WithTextFont(japanese, family));
        }
    }

    [Fact]
    public void WithTextFont_AnyOtherFamily_NoMediumFamily_RestUnchanged()
    {
        var typography = new UixTypography { DecorativeFontFamily = "Some Heading Font" };
        foreach (string family in Shipped.Values.SelectMany(s => new[] { s.Family, s.Standard }).Append(SansSerif).Append("Comic Sans MS"))
        {
            Assert.Equal(typography with { FontFamily = family, MediumFontFamily = "" }, UixLanguageFonts.WithTextFont(typography, " " + family + " "));
        }
    }

    [Fact]
    public void WithTextFont_NullTypography_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixLanguageFonts.WithTextFont(null!, Alegreya));
}
