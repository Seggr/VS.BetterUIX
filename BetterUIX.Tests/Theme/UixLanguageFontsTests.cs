using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Theme;
using BetterUIX.Tests.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// The per-language UI font decision (<see cref="UixLanguageFonts.Decide"/>) over every language of the game and every change from one to
/// another: with and without a game restart, with the settings rules of Windows and of the other systems, in game and on the main menu. The
/// expected fonts (<see cref="Shipped"/>) and the way the game changes its font settings (<see cref="Settings.Pick"/>) are written down here
/// on their own, not taken from the code under test. Loops collect every wrong case and report them together (<see cref="Failures"/>).
/// </summary>
public class UixLanguageFontsTests
{
    private const string Arabic = "ar";

    /// <summary>The system's font, for Arabic the base and the decorative one.</summary>
    private const string SansSerif = "sans-serif";

    /// <summary>Alef, beh, teh, theh.</summary>
    private const string ArabicLetters = "\u0627\u0628\u062a\u062b";

    /// <summary>The 33 codes of the game's languages.json (1.22.7), checked against the install by <see cref="LanguageCodes_MatchTheGame"/>.</summary>
    internal static readonly string[] Languages =
    {
        "en", "ar", "be", "bg", "cs", "da", "nl", "fi", "fr", "de", "hu", "eo", "is", "it", "ja", "ko", "lt", "no", "pl", "pt-pt", "pt-br",
        "ru", "sr", "es-es", "es-419", "sk", "sv-se", "th", "tr", "uk", "vi", "zh-cn", "zh-tw",
    };

    /// <summary>Language, BetterUIX's family, vanilla's base font and vanilla's decorative font.</summary>
    internal static readonly Dictionary<string, (string Family, string Standard, string Decorative)> Shipped = new(StringComparer.Ordinal)
    {
        ["ja"] = ("BetterUIX Sans JP", "meiryo", "meiryo"),
        ["ko"] = ("BetterUIX Sans KR", "Malgun Gothic", "Malgun Gothic"),
        ["zh-cn"] = ("BetterUIX Sans SC", "Microsoft YaHei Light", "Microsoft YaHei"),
        ["zh-tw"] = ("BetterUIX Sans TC", "Microsoft JhengHei UI Light", "Microsoft JhengHei UI"),
        ["th"] = ("BetterUIX Sans Thai", "Leelawadee UI Semilight", "Leelawadee UI"),
    };

    /// <summary>Base font names the game writes itself (blank: never set).</summary>
    private static readonly string?[] AutomaticNames =
    {
        null, "", "  ", "sans-serif", "meiryo", "Malgun Gothic", "Leelawadee UI Semilight", "Microsoft YaHei Light", "Microsoft JhengHei UI Light",
        "SANS-SERIF", " Meiryo ",
    };

    private static readonly bool[] Both = { false, true };
    private static readonly UixTypography ThemeTypography = new();

    // ---------- Model of the game ----------

    /// <summary>
    /// The game's two font settings and what it read from them at process start. <see cref="Pick"/> is what choosing a language in the
    /// settings does (vanilla onLanguageChanged, UixSettingsPages.OnLanguageChanged).
    /// </summary>
    private sealed record Settings(bool Windows, string StartupLanguage, string? StartupStandard, string? StartupDecorative, string? Standard, string? Decorative)
    {
        /// <summary>The settings of a new install running in <paramref name="language"/>: picked once (from English), then restarted.</summary>
        public static Settings Fresh(string language, bool windows)
        {
            var english = new Settings(windows, "en", "sans-serif", "Lora", "sans-serif", "Lora");
            return language == "en" ? english : english.Pick(language).Restart(language);
        }

        public static Settings Custom(bool windows, string standard, string decorative)
            => new(windows, "en", standard, decorative, standard, decorative);

        public Settings Restart(string language)
            => this with { StartupLanguage = language, StartupStandard = Standard, StartupDecorative = Decorative };

        public Settings Pick(string language)
        {
            if (language == Arabic || Shipped.ContainsKey(language))
            {
                if (!Windows)
                {
                    return language != StartupLanguage && Standard == "sans-serif" ? this with { Decorative = "sans-serif" } : this;
                }
                return language == Arabic
                    ? this with { Decorative = "sans-serif" }
                    : this with { Standard = Shipped[language].Standard, Decorative = Shipped[language].Decorative };
            }
            string? font = Shipped.Values.Any(s => s.Standard == Standard) ? "sans-serif" : Standard;
            return this with { Standard = font, Decorative = font == "sans-serif" ? "Lora" : Decorative };
        }

        public UixLanguageFontInputs Inputs(string? loaded, bool mainMenu, bool enabled = true) => new()
        {
            Language = loaded,
            ConfiguredStandard = Standard,
            ConfiguredDecorative = Decorative,
            StartupStandard = StartupStandard,
            StartupDecorative = StartupDecorative,
            Enabled = enabled,
            MainMenu = mainMenu,
        };
    }

    /// <summary>What the font system answers, and which shipped fonts were asked for.</summary>
    private sealed class FontSystem
    {
        public string? BundledProblem { get; init; }
        public Func<string, bool> Resolves { get; init; } = _ => true;
        public Func<string, string, bool> Draws { get; init; } = (_, _) => false;
        public List<string> BundledAsked { get; } = new();

        public UixLanguageFontPlan Decide(UixLanguageFontInputs inputs) => UixLanguageFonts.Decide(inputs, font =>
        {
            BundledAsked.Add(font.Language);
            return BundledProblem;
        }, Resolves, Draws);
    }

    /// <summary>Wrong cases of a loop, reported together so one run shows the pattern.</summary>
    internal sealed class Failures
    {
        private readonly List<string> messages = new();
        private int checks;

        public void Check(string context, object? expected, object? actual)
        {
            checks++;
            if (!Equals(expected, actual))
            {
                messages.Add($"{context}: expected {expected ?? "null"}, got {actual ?? "null"}");
            }
        }

        public void AssertNone()
        {
            Assert.True(checks > 0, "The loop checked nothing.");
            Assert.True(messages.Count == 0,
                $"{messages.Count} of {checks} checks failed:{Environment.NewLine}{string.Join(Environment.NewLine, messages.Take(25))}");
        }
    }

    private static string Fonts(UixTypography t) => Fonts(t.FontFamily, t.DecorativeFontFamily, t.MediumFontFamily);

    private static string Fonts(string? standard, string? decorative, string? medium = "") => $"[{standard} | {decorative} | {medium}]";

    private static string Describe(Settings s, string loaded, bool mainMenu)
        => $"loaded '{loaded}', {(s.Windows ? "Windows" : "other OS")}, {(mainMenu ? "main menu" : "in game")}, "
            + $"start-up {Fonts(s.StartupStandard, s.StartupDecorative)}, configured {Fonts(s.Standard, s.Decorative)}";

    /// <summary>
    /// <see cref="UixLanguageFontPlan.KeepsTypography"/> is <paramref name="expected"/>, and Apply returns the theme's own typography instance
    /// exactly then.
    /// </summary>
    private static void CheckKeepsTypography(Failures failures, string context, bool expected, UixLanguageFontPlan plan)
    {
        failures.Check(context + " keeps the typography", expected, plan.KeepsTypography);
        failures.Check(context + " same typography instance", expected, ReferenceEquals(ThemeTypography, plan.Apply(ThemeTypography)));
    }

    /// <summary>The expected UI font with every shipped font usable and no font of the player's.</summary>
    private static void CheckAutomatic(Failures failures, string steps, Settings s, string loaded)
    {
        foreach (bool mainMenu in Both)
        {
            var system = new FontSystem();
            UixLanguageFontPlan plan = system.Decide(s.Inputs(loaded, mainMenu));
            UixTypography applied = plan.Apply(ThemeTypography);
            string context = $"{steps}: {Describe(s, loaded, mainMenu)}";
            if (Shipped.TryGetValue(loaded, out (string Family, string Standard, string Decorative) shipped))
            {
                failures.Check(context, Fonts(shipped.Family, shipped.Family), Fonts(applied));
                failures.Check(context + " source", UixLanguageFontSource.Bundled, plan.Source);
                failures.Check(context + " shipped fonts asked for", loaded, string.Join(",", system.BundledAsked.Distinct()));
            }
            else
            {
                bool arabic = loaded == Arabic;
                failures.Check(context, arabic ? Fonts(SansSerif, SansSerif) : Fonts(ThemeTypography), Fonts(applied));
                failures.Check(context + " source", arabic ? UixLanguageFontSource.VanillaLanguage : UixLanguageFontSource.Theme, plan.Source);
                failures.Check(context + " shipped fonts asked for", "", string.Join(",", system.BundledAsked));
            }
            bool replaces = loaded == Arabic || Shipped.ContainsKey(loaded);
            failures.Check(context + " replaces the theme font", replaces, plan.ReplacesThemeFont);
            CheckKeepsTypography(failures, context, !replaces, plan);
        }
    }

    /// <summary>Every (from, to) on both kinds of system, with the settings of a new install in from.</summary>
    private static IEnumerable<(string From, string To, Settings Fresh)> Pairs()
        => from windows in Both from a in Languages from b in Languages select (a, b, Settings.Fresh(a, windows));

    // ---------- The language list and the model ----------

    [Fact]
    public void Languages_33Distinct()
    {
        Assert.Equal(33, Languages.Length);
        Assert.Equal(33, Languages.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [GameInstalledFact]
    public void LanguageCodes_MatchTheGame()
    {
        // JSON5-like (unquoted keys), so read by pattern.
        string text = File.ReadAllText(Path.Combine(MainMenuApiGuardTests.GameDir, "assets", "game", "lang", "languages.json"));
        List<string> codes = Regex.Matches(text, "\\bcode\"?\\s*:\\s*\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(Languages.OrderBy(c => c, StringComparer.Ordinal), codes.OrderBy(c => c, StringComparer.Ordinal));
    }

    [Fact]
    public void All_TheFiveLanguages()
    {
        Assert.Equal(Shipped.Keys.OrderBy(k => k, StringComparer.Ordinal), UixLanguageFonts.All.Select(f => f.Language).OrderBy(k => k, StringComparer.Ordinal));
        foreach (UixLanguageFont font in UixLanguageFonts.All)
        {
            Assert.Equal(Shipped[font.Language], (font.Family, font.VanillaStandard, font.VanillaDecorative));
            // Chinese is known but not shipped; its folder only exists once it is.
            Assert.True(font.Shipped || font.Language is "zh-cn" or "zh-tw", font.Language);
            Assert.False(string.IsNullOrWhiteSpace(font.Sample), font.Language);
        }
        Assert.Throws<NotSupportedException>(() => ((IList<UixLanguageFont>)UixLanguageFonts.All)[0] = UixLanguageFonts.All[1]);
    }

    [Fact]
    public void SettingsPage_WritesTheFontsThisModelUses()
    {
        string source = File.ReadAllText(Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "Vanilla", "UixSettingsPages.cs"));
        Dictionary<string, (string, string)> written = Regex.Matches(source, "case \"([^\"]+)\":\\s*SetFonts\\(\"([^\"]+)\", \"([^\"]+)\"\\);")
            .ToDictionary(m => m.Groups[1].Value, m => (m.Groups[2].Value, m.Groups[3].Value));
        Assert.Equal(Shipped.Count, written.Count);
        foreach (string language in Shipped.Keys)
        {
            Assert.Equal((Shipped[language].Standard, Shipped[language].Decorative), written[language]);
        }
    }

    [Fact]
    public void For_OnlyTheFiveLanguages_IgnoresCaseAndBlanks()
    {
        foreach (string language in Languages)
        {
            string? expected = Shipped.TryGetValue(language, out var shipped) ? shipped.Family : null;
            Assert.Equal(expected, UixLanguageFonts.For(language)?.Family);
            Assert.Equal(expected, UixLanguageFonts.For(" " + language.ToUpperInvariant() + " ")?.Family);
        }
        foreach (string? other in new[] { null, "", " ", "zh", "zh_cn", "jap", "ja-jp", "zh-hk" })
        {
            Assert.Null(UixLanguageFonts.For(other));
        }
    }

    [Fact]
    public void IsAutomaticFontName_OnlyNamesTheGameWrites()
    {
        foreach (string? name in AutomaticNames)
        {
            Assert.True(UixLanguageFonts.IsAutomaticFontName(name), $"'{name}'");
        }
        foreach (string name in new[] { "Comic Sans MS", "Lora", "Alegreya Sans", "serif", "Meiryo UI", "Malgun Gothic Semilight", "BetterUIX Sans JP" })
        {
            Assert.False(UixLanguageFonts.IsAutomaticFontName(name), $"'{name}'");
        }
    }

    // ---------- Every language change, no font of the player's ----------

    [Fact]
    public void FreshInstall_EveryLanguage()
    {
        var failures = new Failures();
        foreach (bool windows in Both)
        {
            foreach (string language in Languages)
            {
                CheckAutomatic(failures, "fresh " + language, Settings.Fresh(language, windows), language);
            }
        }
        failures.AssertNone();
    }

    [Fact]
    public void EveryPair_WithoutRestart()
    {
        var failures = new Failures();
        foreach ((string from, string to, Settings fresh) in Pairs())
        {
            CheckAutomatic(failures, $"{from} -> {to}", fresh.Pick(to), to);
        }
        failures.AssertNone();
    }

    [Fact]
    public void EveryPair_WithRestart()
    {
        var failures = new Failures();
        foreach ((string from, string to, Settings fresh) in Pairs())
        {
            CheckAutomatic(failures, $"{from} -> {to} (restarted)", fresh.Pick(to).Restart(to), to);
        }
        failures.AssertNone();
    }

    [Fact]
    public void EveryPair_PickedButNotLoaded_KeepsTheLoadedLanguagesFont()
    {
        var failures = new Failures();
        foreach ((string from, string to, Settings fresh) in Pairs())
        {
            CheckAutomatic(failures, $"{from}, {to} picked but not loaded", fresh.Pick(to), from);
        }
        failures.AssertNone();
    }

    [Fact]
    public void EveryPair_ThereAndBack_WithoutRestart()
    {
        var failures = new Failures();
        foreach ((string from, string to, Settings fresh) in Pairs())
        {
            Settings back = fresh.Pick(to).Pick(from);
            CheckAutomatic(failures, $"{from} -> {to} -> {from}", back, from);
            // The same font as before the round trip: nothing to redraw.
            foreach (bool mainMenu in Both)
            {
                failures.Check($"{from} -> {to} -> {from}, same fonts as at the start", true,
                    new FontSystem().Decide(fresh.Inputs(from, mainMenu)).HasSameFonts(new FontSystem().Decide(back.Inputs(from, mainMenu))));
            }
        }
        failures.AssertNone();
    }

    [Fact]
    public void Chain_En_Ja_Ko_En_WithoutRestart()
    {
        var failures = new Failures();
        foreach (bool windows in Both)
        {
            Settings s = Settings.Fresh("en", windows);
            string steps = "en";
            CheckAutomatic(failures, steps, s, "en");
            foreach (string language in new[] { "ja", "ko", "en" })
            {
                s = s.Pick(language);
                steps += " -> " + language;
                CheckAutomatic(failures, steps, s, language);
            }
        }
        failures.AssertNone();
    }

    [Fact]
    public void JapaneseToEnglish_WithoutRestart_ThemeFontNotMeiryo()
    {
        Settings s = Settings.Fresh("ja", windows: true).Pick("en");
        Assert.Equal("meiryo", s.StartupStandard);
        UixLanguageFontPlan plan = new FontSystem().Decide(s.Inputs("en", mainMenu: false));
        Assert.False(plan.ReplacesThemeFont);
        Assert.Same(ThemeTypography, plan.Apply(ThemeTypography));
        Assert.Equal("Alegreya Sans", plan.Apply(ThemeTypography).FontFamily);
    }

    // ---------- The font has the language's script ----------

    /// <summary>
    /// Whether <paramref name="family"/> may draw <paramref name="language"/>: a shipped font or a vanilla language font only its own
    /// language, <c>sans-serif</c> Arabic, the theme's font every language without a script of its own. Lora is in none of them.
    /// </summary>
    private static bool Draws(string family, string language)
    {
        if (Shipped.TryGetValue(language, out var font))
        {
            return family == font.Family || family == font.Standard || family == font.Decorative;
        }
        return family == (language == Arabic ? SansSerif : ThemeTypography.FontFamily);
    }

    /// <summary>
    /// Every (from, to), with and without a restart, starting with the game's own fonts and with a font of the player's that has no other
    /// script, with the shipped font usable and not: base and decorative font both have the loaded language's script, unless they are the
    /// player's. When neither the shipped nor vanilla's font is there, no font is known to have it: then both are the system's sans-serif,
    /// never another script language's font (checked for all 20 ordered pairs of the five languages, with and without a restart).
    /// </summary>
    [Fact]
    public void EveryPair_TheFontDrawsTheLoadedLanguage()
    {
        var failures = new Failures();
        var lastResort = new HashSet<(string From, string To, bool Restart)>();
        var starts = Pairs().Select(p => (p.From, p.To, Start: p.Fresh, Custom: false))
            .Concat(from windows in Both
                    from a in Languages
                    from b in Languages
                    select (From: a, To: b, Start: Settings.Custom(windows, "Comic Sans MS", "Lora").Pick(a).Restart(a), Custom: true));
        foreach ((string from, string to, Settings start, bool custom) in starts)
        {
            foreach (bool restart in Both)
            {
                Settings s = restart ? start.Pick(to).Restart(to) : start.Pick(to);
                foreach (bool mainMenu in Both)
                {
                    foreach ((bool shippedThere, bool vanillaThere) in new[] { (true, true), (true, false), (false, true), (false, false) })
                    {
                        var system = new FontSystem { BundledProblem = shippedThere ? null : "missing", Resolves = _ => vanillaThere, Draws = (_, _) => false };
                        UixLanguageFontPlan plan = system.Decide(s.Inputs(to, mainMenu));
                        UixTypography applied = plan.Apply(ThemeTypography);
                        string context = $"{from} -> {to}{(restart ? " (restarted)" : "")}: {Describe(s, to, mainMenu)}, shipped there: {shippedThere}, "
                            + $"vanilla's there: {vanillaThere}, fonts {Fonts(applied)}";
                        if (plan.Source == UixLanguageFontSource.Player)
                        {
                            failures.Check(context + ": the player's font", (true, "Comic Sans MS"), (custom, applied.FontFamily));
                            continue;
                        }
                        if (Shipped.ContainsKey(to) || to == Arabic)
                        {
                            failures.Check(context + ": Lora as decorative", false, applied.DecorativeFontFamily == "Lora");
                        }
                        if (Shipped.ContainsKey(to) && !shippedThere && !vanillaThere)
                        {
                            failures.Check(context + ": the system's font", Fonts(SansSerif, SansSerif), Fonts(applied));
                            foreach ((string other, (string Family, string Standard, string Decorative) font) in Shipped)
                            {
                                bool used = new[] { font.Family, font.Standard, font.Decorative }
                                    .Any(f => f == applied.FontFamily || f == applied.DecorativeFontFamily);
                                failures.Check(context + $": uses a font of '{other}'", false, used);
                            }
                            if (!custom && from != to && Shipped.ContainsKey(from))
                            {
                                lastResort.Add((from, to, restart));
                            }
                            continue;
                        }
                        failures.Check(context + ": base has the script", true, Draws(applied.FontFamily, to));
                        // The theme's decorative font belongs to the theme (Latin, Greek, Cyrillic), not to this decision.
                        failures.Check(context + ": decorative has the script", true, plan.Source == UixLanguageFontSource.Theme
                            ? applied.DecorativeFontFamily == ThemeTypography.DecorativeFontFamily
                            : Draws(applied.DecorativeFontFamily, to));
                    }
                }
            }
        }
        failures.AssertNone();
        Assert.Equal(20 * 2, lastResort.Count);
    }

    // ---------- A font of the player's ----------

    /// <summary>The player's font wins in every language, Arabic included.</summary>
    [Fact]
    public void ConfiguredCustomFont_Wins_ShippedFontNeverAsked()
    {
        var failures = new Failures();
        foreach (string language in Languages)
        {
            foreach (string? startup in AutomaticNames.Append("Papyrus"))
            {
                foreach (bool mainMenu in Both)
                {
                    foreach (bool draws in Both)
                    {
                        var s = new Settings(true, "en", startup, startup is null ? null : "Lora", "Comic Sans MS", "Georgia");
                        var system = new FontSystem { Draws = (_, _) => draws };
                        UixLanguageFontPlan plan = system.Decide(s.Inputs(language, mainMenu));
                        string context = Describe(s, language, mainMenu);
                        failures.Check(context, Fonts("Comic Sans MS", "Georgia"), Fonts(plan.Apply(ThemeTypography)));
                        failures.Check(context + " source", UixLanguageFontSource.Player, plan.Source);
                        failures.Check(context + " replaces the theme font", true, plan.ReplacesThemeFont);
                        CheckKeepsTypography(failures, context, false, plan);
                        failures.Check(context + " shipped fonts asked for", 0, system.BundledAsked.Count);
                    }
                }
            }
        }
        failures.AssertNone();
    }

    [Fact]
    public void StartupCustomFont_AutomaticSettings_WinsUnlessItLacksTheScript()
    {
        var failures = new Failures();
        foreach (string language in Languages)
        {
            foreach (string? configured in AutomaticNames)
            {
                foreach (bool mainMenu in Both)
                {
                    foreach (bool draws in Both)
                    {
                        var s = new Settings(true, "en", "Comic Sans MS", "Georgia", configured, "Lora");
                        var asked = new List<(string Family, string? Sample)>();
                        var system = new FontSystem
                        {
                            Draws = (family, sample) =>
                            {
                                asked.Add((family, sample));
                                return draws;
                            },
                        };
                        UixLanguageFontPlan plan = system.Decide(s.Inputs(language, mainMenu));
                        bool shipped = Shipped.TryGetValue(language, out var font) && !draws;
                        string context = $"{Describe(s, language, mainMenu)}, custom font draws the script: {draws}";
                        string expected = shipped ? Fonts(font.Family, font.Family)
                            : language == Arabic && !draws ? Fonts(SansSerif, SansSerif)
                            : Fonts("Comic Sans MS", "Georgia");
                        failures.Check(context, expected, Fonts(plan.Apply(ThemeTypography)));
                        failures.Check(context + " shipped fonts asked for", shipped ? language : "", string.Join(",", system.BundledAsked.Distinct()));
                        failures.Check(context + " glyphs checked", Shipped.ContainsKey(language) || language == Arabic, asked.Count > 0);
                        foreach ((string Family, string? Sample) check in asked)
                        {
                            string? sample = language == Arabic ? ArabicLetters : UixLanguageFonts.For(language)?.Sample;
                            failures.Check(context + " glyph check", ("Comic Sans MS", sample), check);
                        }
                    }
                }
            }
        }
        failures.AssertNone();
    }

    /// <summary>
    /// A player with an own font who goes to any language and back to English without a restart ends with that font again: the game
    /// overwrote the settings on the way (Windows: base and decorative; Arabic: the decorative one only).
    /// </summary>
    [Fact]
    public void CustomFont_ToEveryLanguageAndBack_IsKept()
    {
        var failures = new Failures();
        foreach (bool windows in Both)
        {
            foreach (string language in Languages)
            {
                Settings s = Settings.Custom(windows, "Comic Sans MS", "Georgia").Pick(language).Pick("en");
                UixLanguageFontPlan plan = new FontSystem().Decide(s.Inputs("en", mainMenu: false));
                failures.Check($"en -> {language} -> en: {Describe(s, "en", false)}", Fonts("Comic Sans MS", "Georgia"), Fonts(plan.Apply(ThemeTypography)));
            }
        }
        failures.AssertNone();
    }

    // ---------- Shipped font not usable ----------

    /// <summary>Also the everyday case of Chinese, which has no font files (<see cref="UixLanguageFonts.NoFiles"/>).</summary>
    [Theory]
    [InlineData("missing")]
    [InlineData(UixLanguageFonts.NoFiles)]
    public void MissingShippedFont_VanillasFontForTheLoadedLanguage_ElseSansSerif(string problem)
    {
        var failures = new Failures();
        foreach ((string from, string to, Settings fresh) in Pairs())
        {
            bool shipped = Shipped.TryGetValue(to, out var font);
            foreach (bool restart in Both)
            {
                Settings s = restart ? fresh.Pick(to).Restart(to) : fresh.Pick(to);
                foreach (bool mainMenu in Both)
                {
                    foreach (bool standardThere in Both)
                    {
                        foreach (bool decorativeThere in Both)
                        {
                            var system = new FontSystem
                            {
                                BundledProblem = problem,
                                // One name for both fonts: it is there when the base font is. No other language's font is there.
                                Resolves = family => family == font.Standard ? standardThere : family == font.Decorative && decorativeThere,
                            };
                            UixLanguageFontPlan plan = system.Decide(s.Inputs(to, mainMenu));
                            string context = $"{from} -> {to}{(restart ? " (restarted)" : "")}: {Describe(s, to, mainMenu)}, base there: {standardThere}, "
                                + $"decorative there: {decorativeThere}";
                            string expected;
                            if (!shipped)
                            {
                                expected = to == Arabic ? Fonts(SansSerif, SansSerif) : Fonts(ThemeTypography);
                            }
                            else if (!standardThere)
                            {
                                // Not the start-up font: it can be another language's, its decorative one Lora.
                                expected = Fonts(SansSerif, SansSerif);
                            }
                            else
                            {
                                expected = Fonts(font.Standard, decorativeThere ? font.Decorative : font.Standard);
                            }
                            failures.Check(context, expected, Fonts(plan.Apply(ThemeTypography)));
                            failures.Check(context + " replaces the theme font", shipped || to == Arabic, plan.ReplacesThemeFont);
                            CheckKeepsTypography(failures, context, !shipped && to != Arabic, plan);
                        }
                    }
                }
            }
        }
        failures.AssertNone();
    }

    [Fact]
    public void MissingShippedFont_StartupFontUnknown_UsesSansSerif()
    {
        foreach (string language in Shipped.Keys)
        {
            var s = new Settings(true, language, null, null, "Malgun Gothic", "Lora");
            UixLanguageFontPlan plan = new FontSystem { BundledProblem = "missing", Resolves = _ => false }.Decide(s.Inputs(language, mainMenu: false));
            Assert.Equal(UixLanguageFontSource.VanillaLanguage, plan.Source);
            Assert.Equal(Fonts(SansSerif, SansSerif), Fonts(plan.Apply(ThemeTypography)));
        }
    }

    [Fact]
    public void MissingShippedFont_ReasonNamesTheFontAndTheProblem()
    {
        Settings s = Settings.Fresh("ja", windows: true);
        foreach (bool vanillaThere in Both)
        {
            string reason = new FontSystem { BundledProblem = "disk on fire", Resolves = _ => vanillaThere }.Decide(s.Inputs("ja", false)).Reason;
            Assert.Contains("BetterUIX Sans JP", reason, StringComparison.Ordinal);
            Assert.Contains("disk on fire", reason, StringComparison.Ordinal);
            Assert.Equal(!vanillaThere, reason.Contains("the system's font", StringComparison.Ordinal));
            Assert.DoesNotContain("started with", reason, StringComparison.Ordinal);
        }
    }

    // ---------- A font that is not shipped (Chinese) ----------

    private static readonly UixLanguageFont NotShipped = new("xx", "Family", "Standard", "Decorative", "x", Shipped: false);

    /// <summary>
    /// Chinese with its own font there, and without: after every other language, restarted or not, YaHei / JhengHei and never the start-up
    /// font (meiryo, Alegreya Sans, Lora).
    /// </summary>
    [Fact]
    public void Chinese_OwnFontWhenThere_ElseTheGamesChineseFont()
    {
        var failures = new Failures();
        foreach ((string from, string to, Settings fresh) in Pairs().Where(p => p.To is "zh-cn" or "zh-tw"))
        {
            foreach (Settings s in new[] { fresh.Pick(to), fresh.Pick(to).Restart(to) })
            {
                foreach (bool mainMenu in Both)
                {
                    foreach (bool there in Both)
                    {
                        UixLanguageFontPlan plan = new FontSystem { BundledProblem = there ? null : UixLanguageFonts.NoFiles }.Decide(s.Inputs(to, mainMenu));
                        string context = $"{from} -> {to}: {Describe(s, to, mainMenu)}, own font there: {there}";
                        (string family, string standard, string decorative) = Shipped[to];
                        failures.Check(context, there ? Fonts(family, family) : Fonts(standard, decorative), Fonts(plan.Apply(ThemeTypography)));
                        failures.Check(context + " source", there ? UixLanguageFontSource.Bundled : UixLanguageFontSource.VanillaLanguage, plan.Source);
                    }
                }
            }
        }
        failures.AssertNone();
    }

    [Fact]
    public void NoFiles_IsAProblem_OnlyForAShippedFont()
    {
        Assert.False(UixLanguageFonts.IsProblem(NotShipped, UixLanguageFonts.NoFiles));
        Assert.False(UixLanguageFonts.IsProblem(NotShipped, null));
        Assert.True(UixLanguageFonts.IsProblem(NotShipped, "Cairo does not find the family"));
        UixLanguageFont shipped = NotShipped with { Shipped = true };
        Assert.False(UixLanguageFonts.IsProblem(shipped, null));
        Assert.True(UixLanguageFonts.IsProblem(shipped, UixLanguageFonts.NoFiles));
        Assert.Throws<ArgumentNullException>(() => UixLanguageFonts.IsProblem(null!, null));
        foreach (string language in new[] { "ja", "ko", "th" })
        {
            Assert.True(UixLanguageFonts.IsProblem(UixLanguageFonts.For(language)!, UixLanguageFonts.NoFiles), language);
        }
    }

    /// <summary>
    /// A font that is not shipped and not there: a plain reason, no complaint about a family nobody has. With files that do not work, or for
    /// a shipped font, the reason names the family and the problem.
    /// </summary>
    [Fact]
    public void NoFiles_Reason()
    {
        foreach (UixLanguageFont font in UixLanguageFonts.All)
        {
            Settings s = Settings.Fresh(font.Language, windows: true);
            foreach (bool vanillaThere in Both)
            {
                foreach (string problem in new[] { UixLanguageFonts.NoFiles, "broken" })
                {
                    string reason = new FontSystem { BundledProblem = problem, Resolves = _ => vanillaThere }.Decide(s.Inputs(font.Language, false)).Reason;
                    bool fault = font.Shipped || problem == "broken";
                    Assert.Equal(!fault, reason.Contains("no BetterUIX font for this language", StringComparison.Ordinal));
                    Assert.Equal(fault, reason.Contains($"'{font.Family}' is not usable: {problem}", StringComparison.Ordinal));
                    Assert.Equal(!vanillaThere, reason.Contains($"the game's font '{font.VanillaStandard}' is not installed", StringComparison.Ordinal));
                    Assert.DoesNotContain("\n", reason, StringComparison.Ordinal);
                    if (!fault && vanillaThere)
                    {
                        Assert.Equal($"no BetterUIX font for this language; using the game's font '{font.VanillaStandard}'", reason);
                    }
                }
            }
        }
    }

    // ---------- Fonts the system does not know (main menu) ----------

    [Fact]
    public void WithKnownFonts_AllKnown_SameInstance()
    {
        foreach (UixTypography typography in new[] { ThemeTypography, ThemeTypography with { MediumFontFamily = "" } })
        {
            Assert.Same(typography, UixLanguageFonts.WithKnownFonts(typography, "meiryo", "Lora", _ => true));
        }
    }

    /// <summary>sans-serif is what a language without any font of its own ends at; no system "knows" it, and the start-up font must not replace it.</summary>
    [Fact]
    public void WithKnownFonts_SansSerif_NeverTheStartupFont()
    {
        UixTypography system = ThemeTypography with { FontFamily = SansSerif, DecorativeFontFamily = SansSerif, MediumFontFamily = "" };
        Assert.Same(system, UixLanguageFonts.WithKnownFonts(system, "meiryo", "Lora", _ => false));
        foreach (string language in new[] { "zh-cn", "zh-tw", Arabic })
        {
            Settings s = Settings.Fresh("ja", windows: true).Pick(language);
            UixTypography planned = new FontSystem { BundledProblem = UixLanguageFonts.NoFiles, Resolves = _ => false }.Decide(s.Inputs(language, mainMenu: true))
                .Apply(ThemeTypography);
            Assert.Equal(Fonts(SansSerif, SansSerif), Fonts(UixLanguageFonts.WithKnownFonts(planned, s.StartupStandard, s.StartupDecorative, _ => false)));
        }
    }

    [Fact]
    public void WithKnownFonts_Unknown_TheGamesFonts()
    {
        UixTypography theme = ThemeTypography with { FontFamily = "Base", MediumFontFamily = "Medium", DecorativeFontFamily = "Title" };
        UixTypography With(string? standard, string? decorative, params string[] known)
            => UixLanguageFonts.WithKnownFonts(theme, standard, decorative, known.Contains);
        Assert.Equal(Fonts("Game", "Game title", "Game"), Fonts(With("Game", "Game title")));
        Assert.Equal(Fonts("Game", "Game", "Game"), Fonts(With("Game", " ")));
        Assert.Equal(Fonts(SansSerif, SansSerif, SansSerif), Fonts(With(null, null)));
        Assert.Equal(Fonts("Base", "Game title", "Base"), Fonts(With("Game", "Game title", "Base")));
        Assert.Equal(Fonts("Game", "Title", "Medium"), Fonts(With("Game", "Game title", "Medium", "Title")));
        Assert.Equal(theme, With("Game", "Game title", "Base", "Medium", "Title"));
        Assert.Throws<ArgumentNullException>(() => UixLanguageFonts.WithKnownFonts(null!, null, null, _ => true));
        Assert.Throws<ArgumentNullException>(() => UixLanguageFonts.WithKnownFonts(theme, null, null, null!));
    }

    // ---------- Switch off, Arabic ----------

    /// <summary>The rule before language fonts existed.</summary>
    private static (bool Keeps, UixTypography Typography) OldRule(Settings s, string loaded, bool mainMenu)
    {
        bool keeps = UixUiFontWeights.KeepsVanillaFont(loaded, s.StartupStandard, s.Standard);
        return (keeps, keeps && !mainMenu
            ? UixUiFontWeights.WithVanillaFonts(ThemeTypography, s.StartupStandard ?? s.Standard, s.StartupDecorative ?? s.Decorative)
            : ThemeTypography);
    }

    private static UixLanguageFontPlan DecideOff(UixLanguageFontInputs inputs) => UixLanguageFonts.Decide(inputs,
        font => throw new InvalidOperationException("The shipped font was asked for with the switch off: " + font.Language),
        family => throw new InvalidOperationException("The font system was asked with the switch off: " + family),
        (family, _) => throw new InvalidOperationException("The glyphs were checked with the switch off: " + family));

    private static void CheckOff(Failures failures, string steps, Settings s, string loaded)
    {
        foreach (bool mainMenu in Both)
        {
            UixLanguageFontPlan plan = DecideOff(s.Inputs(loaded, mainMenu, enabled: false));
            (bool keeps, UixTypography typography) = OldRule(s, loaded, mainMenu);
            string context = $"{steps}: {Describe(s, loaded, mainMenu)}";
            failures.Check(context, Fonts(typography), Fonts(plan.Apply(ThemeTypography)));
            failures.Check(context + " replaces the theme font", keeps, plan.ReplacesThemeFont);
            CheckKeepsTypography(failures, context, !keeps || mainMenu, plan);
        }
    }

    /// <summary>Start-up and configured fonts of every kind: unknown, blank, automatic, the player's.</summary>
    private static IEnumerable<Settings> AnyFonts()
    {
        (string? Standard, string? Decorative)[] fonts =
        {
            (null, null), ("", ""), ("sans-serif", "Lora"), ("sans-serif", "sans-serif"), ("meiryo", "meiryo"), ("Malgun Gothic", null),
            ("Comic Sans MS", "Georgia"), ("Papyrus", null), (" Papyrus ", " "),
        };
        return from startup in fonts
               from configured in fonts
               select new Settings(true, "en", startup.Standard, startup.Decorative, configured.Standard, configured.Decorative);
    }

    [Fact]
    public void SwitchOff_EveryPair_IsTheOldRule()
    {
        var failures = new Failures();
        foreach ((string from, string to, Settings fresh) in Pairs())
        {
            Settings picked = fresh.Pick(to);
            CheckOff(failures, $"{from} -> {to}", picked, to);
            CheckOff(failures, $"{from}, {to} picked but not loaded", picked, from);
            CheckOff(failures, $"{from} -> {to} (restarted)", picked.Restart(to), to);
        }
        failures.AssertNone();
    }

    [Fact]
    public void SwitchOff_AnyFonts_IsTheOldRule()
    {
        var failures = new Failures();
        foreach (Settings s in AnyFonts())
        {
            foreach (string language in Languages)
            {
                CheckOff(failures, "any fonts", s, language);
            }
        }
        failures.AssertNone();
    }

    /// <summary>
    /// Arabic with fonts of every kind: the player's configured font, else a start-up font of the player's (or another mod's) with Arabic
    /// letters, else the system's sans-serif for base and decorative text; never the font of another language.
    /// </summary>
    [Fact]
    public void Arabic_AnyFonts_ThePlayersElseSansSerif()
    {
        var failures = new Failures();
        foreach (Settings s in AnyFonts())
        {
            string? configured = s.Standard?.Trim();
            string? startup = s.StartupStandard?.Trim();
            bool configuredOwn = configured is "Comic Sans MS" or "Papyrus";
            bool startupOwn = startup is "Comic Sans MS" or "Papyrus";
            foreach (bool mainMenu in Both)
            {
                foreach (bool draws in Both)
                {
                    var asked = new List<(string, string)>();
                    var system = new FontSystem
                    {
                        Draws = (family, sample) =>
                        {
                            asked.Add((family, sample));
                            return draws;
                        },
                    };
                    UixLanguageFontPlan plan = system.Decide(s.Inputs(Arabic, mainMenu));
                    string context = $"{Describe(s, Arabic, mainMenu)}, start-up font has Arabic letters: {draws}";
                    (UixLanguageFontSource source, string? standard, string? decorative) = (UixLanguageFontSource.VanillaLanguage, SansSerif, SansSerif);
                    if (configuredOwn && configured != startup)
                    {
                        (source, standard, decorative) = (UixLanguageFontSource.Player, configured, s.Decorative);
                    }
                    else if (configuredOwn || (startupOwn && draws))
                    {
                        (source, standard, decorative) = (UixLanguageFontSource.Player, startup, s.StartupDecorative);
                    }
                    failures.Check(context, Fonts(UixUiFontWeights.WithVanillaFonts(ThemeTypography, standard, decorative)), Fonts(plan.Apply(ThemeTypography)));
                    failures.Check(context + " source", source, plan.Source);
                    CheckKeepsTypography(failures, context, false, plan);
                    failures.Check(context + " shipped fonts asked for", 0, system.BundledAsked.Count);
                    failures.Check(context + " glyph checks", !configuredOwn && startupOwn ? $"({startup}, {ArabicLetters})" : "", string.Join(",", asked));
                }
            }
        }
        failures.AssertNone();
    }

    /// <summary>Started in Japanese or Chinese, then Arabic: the start-up font meiryo / YaHei has no Arabic letters.</summary>
    [Fact]
    public void Arabic_AfterAnotherScriptLanguage_SansSerifNotItsFont()
    {
        foreach (string from in Shipped.Keys)
        {
            Settings s = Settings.Fresh(from, windows: true).Pick(Arabic);
            Assert.Equal(Shipped[from].Standard, s.StartupStandard);
            foreach (Settings settings in new[] { s, s.Restart(Arabic) })
            {
                UixLanguageFontPlan plan = new FontSystem { BundledProblem = "missing", Resolves = _ => false }.Decide(settings.Inputs(Arabic, mainMenu: false));
                Assert.Equal((UixLanguageFontSource.VanillaLanguage, SansSerif, SansSerif), (plan.Source, plan.Standard, plan.Decorative));
            }
        }
    }

    // ---------- Language code, plan, arguments ----------

    [Fact]
    public void LanguageCode_IgnoresCaseAndBlanks_UnknownIsLatin()
    {
        Settings s = Settings.Fresh("en", windows: true);
        Assert.Equal("BetterUIX Sans SC", new FontSystem().Decide(s.Inputs(" ZH-CN ", false)).Standard);
        Assert.Equal(UixLanguageFontSource.VanillaLanguage, new FontSystem().Decide(s.Inputs(" AR ", false)).Source);
        foreach (string? unknown in new[] { null, "", "xx" })
        {
            Assert.Equal(UixLanguageFontSource.Theme, new FontSystem().Decide(s.Inputs(unknown, false)).Source);
        }
    }

    [Fact]
    public void Plan_HasSameFonts_IgnoresOnlyTheReason()
    {
        var plan = new UixLanguageFontPlan(UixLanguageFontSource.Bundled, "A", "B", "one");
        Assert.True(plan.HasSameFonts(plan with { Reason = "two" }));
        Assert.False(plan.HasSameFonts(plan with { Source = UixLanguageFontSource.Player }));
        Assert.False(plan.HasSameFonts(plan with { Standard = "C" }));
        Assert.False(plan.HasSameFonts(plan with { Decorative = null }));
        Assert.Throws<ArgumentNullException>(() => plan.HasSameFonts(null!));
    }

    /// <summary>
    /// The same source and names, but one plan keeps the theme's typography and the other replaces it: the main menu with the language fonts
    /// switched off against a game that started without font names.
    /// </summary>
    [Fact]
    public void Plan_HasSameFonts_DifferentKeepsTypography_IsFalse()
    {
        var plan = new UixLanguageFontPlan(UixLanguageFontSource.VanillaStartup, null, null, "");
        UixLanguageFontPlan keeps = plan with { KeepsTypography = true };
        Assert.NotEqual(Fonts(plan.Apply(ThemeTypography)), Fonts(keeps.Apply(ThemeTypography)));
        Assert.False(plan.HasSameFonts(keeps));
        Assert.False(keeps.HasSameFonts(plan));
        Assert.True(keeps.HasSameFonts(keeps with { Reason = "other" }));

        var unknown = new Settings(true, "ja", null, null, null, null);
        Assert.False(DecideOff(unknown.Inputs("ja", mainMenu: true, enabled: false)).HasSameFonts(DecideOff(unknown.Inputs("ja", mainMenu: false, enabled: false))));
    }

    [Fact]
    public void Plan_Apply_ChangesOnlyTheFamilies()
    {
        UixTypography applied = new UixLanguageFontPlan(UixLanguageFontSource.Bundled, "A", "B", "").Apply(ThemeTypography);
        Assert.Equal(ThemeTypography with { FontFamily = "A", DecorativeFontFamily = "B", MediumFontFamily = "" }, applied);
        var theme = new UixLanguageFontPlan(UixLanguageFontSource.Theme, null, null, "");
        Assert.Same(ThemeTypography, theme.Apply(ThemeTypography));
        Assert.Throws<ArgumentNullException>(() => theme.Apply(null!));
    }

    [Fact]
    public void Plan_KeepsTypography_DefaultsToTheThemesFontOnly()
    {
        foreach (UixLanguageFontSource source in Enum.GetValues<UixLanguageFontSource>())
        {
            // Without font names: the source decides, not the missing names.
            var plan = new UixLanguageFontPlan(source, null, null, "");
            bool theme = source == UixLanguageFontSource.Theme;
            Assert.Equal(theme, plan.KeepsTypography);
            Assert.Equal(theme, ReferenceEquals(ThemeTypography, plan.Apply(ThemeTypography)));
            Assert.Same(ThemeTypography, (plan with { KeepsTypography = true }).Apply(ThemeTypography));
        }
    }

    [Fact]
    public void Decide_NullArguments_Throw()
    {
        var inputs = new UixLanguageFontInputs();
        Assert.True(inputs.Enabled);
        Assert.False(inputs.MainMenu);
        Assert.Throws<ArgumentNullException>(() => UixLanguageFonts.Decide(null!, _ => null, _ => true, (_, _) => true));
        Assert.Throws<ArgumentNullException>(() => UixLanguageFonts.Decide(inputs, null!, _ => true, (_, _) => true));
        Assert.Throws<ArgumentNullException>(() => UixLanguageFonts.Decide(inputs, _ => null, null!, (_, _) => true));
        Assert.Throws<ArgumentNullException>(() => UixLanguageFonts.Decide(inputs, _ => null, _ => true, null!));
    }

    // ---------- Font weight, shipped folder ----------

    [Fact]
    public void WeightRemap_LeavesTheLanguageFontsAlone()
    {
        var failures = new Failures();
        foreach (string family in Shipped.Values.Select(s => s.Family))
        {
            failures.Check(family + " applies the weight", false, UixUiFontWeights.AppliesTo(new UixTypography { FontFamily = family }));
            foreach (UixUiFontWeight weight in UixUiFontWeights.All)
            {
                foreach (bool baseItalic in Both)
                {
                    foreach (bool bold in Both)
                    {
                        foreach (bool italic in Both)
                        {
                            failures.Check($"{family} bold={bold} italic={italic} weight={weight} baseItalic={baseItalic}", null,
                                UixUiFontWeights.Remap(family, bold, italic, weight, baseItalic));
                        }
                    }
                }
            }
        }
        failures.AssertNone();
    }

    [Fact]
    public void ShippedFolder_NotUnderFonts_OnlyKnownLanguages()
    {
        string assets = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "assets", "betteruix");
        // Everything below fonts/ is registered at each start.
        Assert.Equal("fonts-lang", UixFontFiles.LanguageFolder);
        Assert.Empty(Directory.GetDirectories(Path.Combine(assets, "fonts")));
        string folder = Path.Combine(assets, UixFontFiles.LanguageFolder);
        if (!Directory.Exists(folder))
        {
            return;
        }
        foreach (string directory in Directory.GetDirectories(folder))
        {
            Assert.Contains(Path.GetFileName(directory), UixLanguageFonts.All.Select(f => f.Language));
        }
    }
}
