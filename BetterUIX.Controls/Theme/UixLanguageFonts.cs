using System;
using System.Collections.Generic;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// A language whose script Alegreya Sans does not have and BetterUIX ships its own font for (<c>assets/betteruix/fonts-lang/&lt;Language&gt;/</c>).
/// </summary>
/// <param name="Language">The game's language code (<c>assets/game/lang/languages.json</c>), also the font folder's name.</param>
/// <param name="Family">The shipped family (name ID 1): Regular and, except Korean, Bold; there is no Medium cut.</param>
/// <param name="VanillaStandard">The base font vanilla sets for this language on Windows (<c>GuiCompositeSettings.onLanguageChanged</c>).</param>
/// <param name="VanillaDecorative">The decorative font vanilla sets for it.</param>
/// <param name="Sample">Common characters of the script; a font that draws them all has the script.</param>
public sealed record UixLanguageFont(string Language, string Family, string VanillaStandard, string VanillaDecorative, string Sample);

/// <summary>Where the UI font of a <see cref="UixLanguageFontPlan"/> comes from.</summary>
public enum UixLanguageFontSource
{
    /// <summary>The theme's own fonts (Alegreya Sans): the font weight picker applies.</summary>
    Theme,

    /// <summary>A font the player (or another mod, through GuiStyle) set.</summary>
    Player,

    /// <summary>BetterUIX's shipped font for the language.</summary>
    Bundled,

    /// <summary>The font vanilla uses for the language, or the system's <c>sans-serif</c> (Arabic, and when no font for the language is there).</summary>
    VanillaLanguage,

    /// <summary>The font the game started with (what BetterUIX did before it shipped language fonts).</summary>
    VanillaStartup,
}

/// <summary>What the font decision depends on besides which fonts are available (<see cref="UixLanguageFonts.Decide"/>).</summary>
public sealed record UixLanguageFontInputs
{
    /// <summary>The language of the text actually loaded (<c>Lang.CurrentLocale</c>), never the configured one.</summary>
    public string? Language { get; init; }

    /// <summary><c>ClientSettings.DefaultFontName</c> now.</summary>
    public string? ConfiguredStandard { get; init; }

    /// <summary><c>ClientSettings.DecorativeFontName</c> now.</summary>
    public string? ConfiguredDecorative { get; init; }

    /// <summary>
    /// <c>GuiStyle.StandardFontName</c> before BetterUIX wrote it: vanilla reads the setting once at process start, so it goes stale when
    /// the language changes without a restart.
    /// </summary>
    public string? StartupStandard { get; init; }

    /// <summary><c>GuiStyle.DecorativeFontName</c> before BetterUIX wrote it.</summary>
    public string? StartupDecorative { get; init; }

    /// <summary>The <c>LanguageFonts</c> switch; false: the behaviour before language fonts existed.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>True for the main menu's theme host (only the switched-off behaviour differs: the menu then keeps the theme's fonts).</summary>
    public bool MainMenu { get; init; }
}

/// <summary>What the font of one text depends on (<see cref="UixLanguageFonts.ForText"/>): text that may not be in the loaded language.</summary>
public sealed record UixTextFontInputs
{
    /// <summary>The language the text is in (a game language code).</summary>
    public string? Language { get; init; }

    /// <summary>The text itself: a font counts only when it has every visible character of it.</summary>
    public string? Text { get; init; }

    /// <summary>The base family of the UI around the text (what it is drawn in otherwise).</summary>
    public string? UiFont { get; init; }

    /// <summary>The base font the player (or another mod) set, or null; see <see cref="UixLanguageFonts.IsAutomaticFontName"/>.</summary>
    public string? PlayerFont { get; init; }

    /// <summary>The <c>LanguageFonts</c> switch; false: never a shipped font.</summary>
    public bool Enabled { get; init; } = true;
}

/// <summary>
/// The decided UI font.
/// </summary>
/// <param name="Source">Where the font comes from; anything but <see cref="UixLanguageFontSource.Theme"/> turns the weight picker off.</param>
/// <param name="Standard">The base family; null keeps the theme's.</param>
/// <param name="Decorative">The decorative family; null keeps the theme's.</param>
/// <param name="Reason">For the log: why this font.</param>
public sealed record UixLanguageFontPlan(UixLanguageFontSource Source, string? Standard, string? Decorative, string Reason)
{
    /// <summary>Whether the theme's own font gives way (no Alegreya Sans, no font weight).</summary>
    public bool ReplacesThemeFont => Source != UixLanguageFontSource.Theme;

    /// <summary>
    /// True when <see cref="Apply"/> changes nothing: the theme's font, and the main menu with the language fonts switched off (which turns
    /// the weight picker off but keeps drawing the theme's font).
    /// </summary>
    public bool KeepsTypography { get; init; } = Source == UixLanguageFontSource.Theme;

    /// <summary>Whether <paramref name="other"/> gives the same UI font, whatever the reason.</summary>
    public bool HasSameFonts(UixLanguageFontPlan other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Source == other.Source && Standard == other.Standard && Decorative == other.Decorative && KeepsTypography == other.KeepsTypography;
    }

    /// <summary><paramref name="typography"/> with this plan's families and no separate medium family; the same instance when nothing changes.</summary>
    public UixTypography Apply(UixTypography typography)
    {
        ArgumentNullException.ThrowIfNull(typography);
        return KeepsTypography ? typography : UixUiFontWeights.WithVanillaFonts(typography, Standard, Decorative);
    }
}

/// <summary>
/// Pure, engine-free choice of the UI font per language: Alegreya Sans has no Chinese, Japanese, Korean, Thai or Arabic glyphs. Arabic has
/// no shipped font: Cairo's toy text API neither joins nor reorders Arabic letters, whatever the font; it uses the system's sans-serif.
/// </summary>
public static class UixLanguageFonts
{
    /// <summary>The game's script language without a shipped font.</summary>
    private const string ArabicLanguage = "ar";

    /// <summary>Common Arabic letters; a font that draws them all has the script (<see cref="UixLanguageFont.Sample"/>).</summary>
    public const string ArabicSample = "ابتث";

    /// <summary>Every language with a shipped font.</summary>
    public static IReadOnlyList<UixLanguageFont> All { get; } = Array.AsReadOnly(new[]
    {
        new UixLanguageFont("ja", "BetterUIX Sans JP", "meiryo", "meiryo", "あア日本語"),
        new UixLanguageFont("ko", "BetterUIX Sans KR", "Malgun Gothic", "Malgun Gothic", "한국어가"),
        new UixLanguageFont("zh-cn", "BetterUIX Sans SC", "Microsoft YaHei Light", "Microsoft YaHei", "简体中文"),
        new UixLanguageFont("zh-tw", "BetterUIX Sans TC", "Microsoft JhengHei UI Light", "Microsoft JhengHei UI", "繁體中文"),
        new UixLanguageFont("th", "BetterUIX Sans Thai", "Leelawadee UI Semilight", "Leelawadee UI", "กขคท"),
    });

    /// <summary>The shipped font of <paramref name="language"/> (case-insensitive, surrounding blanks ignored), or null.</summary>
    public static UixLanguageFont? For(string? language)
    {
        string code = language?.Trim() ?? "";
        foreach (UixLanguageFont font in All)
        {
            if (string.Equals(font.Language, code, StringComparison.OrdinalIgnoreCase))
            {
                return font;
            }
        }
        return null;
    }

    /// <summary>
    /// Whether <paramref name="font"/> is a base font name vanilla writes by itself: blank, <c>sans-serif</c> or the font of one of its
    /// languages. Such a name is not a player's choice; it only says which language was picked last.
    /// </summary>
    public static bool IsAutomaticFontName(string? font)
    {
        if (string.IsNullOrWhiteSpace(font))
        {
            return true;
        }
        string name = font.Trim();
        if (string.Equals(name, UixUiFontWeights.VanillaDefaultFontName, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        foreach (UixLanguageFont known in All)
        {
            if (string.Equals(known.VanillaStandard, name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The UI font for <paramref name="inputs"/>, first match wins:
    /// <list type="number">
    /// <item>switch off: <see cref="UixUiFontWeights.KeepsVanillaFont"/> as before (the main menu then keeps the theme's fonts);</item>
    /// <item>a script code the game does not have (<c>zh</c>, <c>zh-hk</c>): the font the game started with;</item>
    /// <item>a configured font that is not <see cref="IsAutomaticFontName"/>: the player's, in every language;</item>
    /// <item>Arabic: a start-up font that is not automatic and draws <see cref="ArabicSample"/>, else <c>sans-serif</c> for base and
    /// decorative text. Vanilla only changes the decorative setting for Arabic, so the start-up and configured base font can be the previous
    /// language's, and the start-up decorative font can be Lora; neither has Arabic glyphs;</item>
    /// <item>any other language without a shipped font: the start-up font when that one is not automatic (the player's, or another mod's
    /// GuiStyle font), else the theme's;</item>
    /// <item>a language with a shipped font: a start-up font that is not automatic and draws the script, else the shipped font, else
    /// vanilla's font for this language where it resolves, else <c>sans-serif</c> for base and decorative text. Never the start-up font: it is
    /// another language's, or the player's without the script.</item>
    /// </list>
    /// </summary>
    /// <param name="inputs">Language, fonts and switch.</param>
    /// <param name="bundledProblem">
    /// Null when the shipped font can be used, else why not. Only asked when the shipped font is wanted (it registers the files).
    /// </param>
    /// <param name="resolves">Whether the font system knows a family.</param>
    /// <param name="draws">Whether a family (first) has every character of a sample (second).</param>
    public static UixLanguageFontPlan Decide(UixLanguageFontInputs inputs, Func<UixLanguageFont, string?> bundledProblem,
        Func<string, bool> resolves, Func<string, string, bool> draws)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(bundledProblem);
        ArgumentNullException.ThrowIfNull(resolves);
        ArgumentNullException.ThrowIfNull(draws);
        string language = inputs.Language?.Trim() ?? "";
        if (!inputs.Enabled)
        {
            if (!UixUiFontWeights.KeepsVanillaFont(language, inputs.StartupStandard, inputs.ConfiguredStandard))
            {
                return ThemeFont(language);
            }
            return inputs.MainMenu
                ? new UixLanguageFontPlan(UixLanguageFontSource.VanillaStartup, null, null, "language fonts are off; the main menu keeps the theme's fonts")
                {
                    KeepsTypography = true,
                }
                : Startup(inputs, "language fonts are off");
        }
        UixLanguageFont? font = For(language);
        bool arabic = string.Equals(language, ArabicLanguage, StringComparison.OrdinalIgnoreCase);
        if (font is null && !arabic && UixUiFontWeights.IsVanillaScriptLanguage(language))
        {
            return Startup(inputs, $"BetterUIX ships no font for language '{language}'");
        }
        if (!IsAutomaticFontName(inputs.ConfiguredStandard))
        {
            // The same font as at start-up: with its start-up decorative font (vanilla overwrites that setting on some language changes).
            return SameName(inputs.ConfiguredStandard, inputs.StartupStandard)
                ? PlayerFont(inputs.StartupStandard, inputs.StartupDecorative)
                : PlayerFont(inputs.ConfiguredStandard, inputs.ConfiguredDecorative);
        }
        bool startupIsCustom = !IsAutomaticFontName(inputs.StartupStandard);
        if (arabic)
        {
            return startupIsCustom && draws(inputs.StartupStandard!.Trim(), ArabicSample)
                ? PlayerFont(inputs.StartupStandard, inputs.StartupDecorative)
                : SystemFont(language, "BetterUIX ships none");
        }
        if (font is null)
        {
            return startupIsCustom ? PlayerFont(inputs.StartupStandard, inputs.StartupDecorative) : ThemeFont(language);
        }
        if (startupIsCustom && draws(inputs.StartupStandard!.Trim(), font.Sample))
        {
            return PlayerFont(inputs.StartupStandard, inputs.StartupDecorative);
        }
        string? problem = bundledProblem(font);
        if (problem is null)
        {
            return new UixLanguageFontPlan(UixLanguageFontSource.Bundled, font.Family, font.Family, $"BetterUIX's font for language '{font.Language}'");
        }
        if (resolves(font.VanillaStandard))
        {
            string decorative = resolves(font.VanillaDecorative) ? font.VanillaDecorative : font.VanillaStandard;
            return new UixLanguageFontPlan(UixLanguageFontSource.VanillaLanguage, font.VanillaStandard, decorative,
                $"the game's font for language '{font.Language}', because '{font.Family}' is not usable: {problem}");
        }
        return SystemFont(font.Language, $"'{font.Family}' is not usable: {problem}; the game's font '{font.VanillaStandard}' is not installed");
    }

    /// <summary>
    /// The base family for one text that may be in another language than the loaded one (a language's own name, the restart notice in the
    /// language just picked), or null to keep the UI font. Cairo tries no second font, so a character the font lacks is simply not there.
    /// First match wins:
    /// <list type="number">
    /// <item>the UI font, when it has every character of the text;</item>
    /// <item>the player's font, when it has them;</item>
    /// <item>a language with a shipped font: that font (<see cref="UixTextFontInputs.Enabled"/> only), else vanilla's font for the
    /// language where it resolves and has the script, else <c>sans-serif</c>;</item>
    /// <item>Arabic: <c>sans-serif</c>;</item>
    /// <item>any other language (Latin, Cyrillic): Alegreya Sans when it has the characters, else <c>sans-serif</c> when that has them, else
    /// the UI font.</item>
    /// </list>
    /// </summary>
    /// <param name="inputs">The text, its language and the fonts around it.</param>
    /// <param name="bundledProblem">Null when the shipped font can be used, else why not. Only asked when it is wanted (it registers the files).</param>
    /// <param name="resolves">Whether the font system knows a family.</param>
    /// <param name="draws">Whether text drawn with a family (first; an unknown one draws in the system's fallback) shows every visible
    /// character of a text (second).</param>
    public static string? ForText(UixTextFontInputs inputs, Func<UixLanguageFont, string?> bundledProblem, Func<string, bool> resolves,
        Func<string, string, bool> draws)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(bundledProblem);
        ArgumentNullException.ThrowIfNull(resolves);
        ArgumentNullException.ThrowIfNull(draws);
        string text = inputs.Text ?? "";
        string ui = string.IsNullOrWhiteSpace(inputs.UiFont) ? UixUiFontWeights.VanillaDefaultFontName : inputs.UiFont.Trim();
        if (string.IsNullOrWhiteSpace(text) || draws(ui, text))
        {
            return null;
        }
        string family;
        if (!string.IsNullOrWhiteSpace(inputs.PlayerFont) && draws(inputs.PlayerFont.Trim(), text))
        {
            family = inputs.PlayerFont.Trim();
        }
        else if (For(inputs.Language) is { } font)
        {
            family = inputs.Enabled && bundledProblem(font) is null ? font.Family
                : resolves(font.VanillaStandard) && draws(font.VanillaStandard, font.Sample) ? font.VanillaStandard
                : UixUiFontWeights.VanillaDefaultFontName;
        }
        else if (string.Equals(inputs.Language?.Trim(), ArabicLanguage, StringComparison.OrdinalIgnoreCase))
        {
            family = UixUiFontWeights.VanillaDefaultFontName;
        }
        else
        {
            family = draws(UixUiFontWeights.FamilyName, text) ? UixUiFontWeights.FamilyName
                : draws(UixUiFontWeights.VanillaDefaultFontName, text) ? UixUiFontWeights.VanillaDefaultFontName
                : ui;
        }
        return SameName(family, ui) ? null : family;
    }

    /// <summary>
    /// <paramref name="typography"/> with the base family <paramref name="family"/> (<see cref="ForText"/>): the same instance for null or
    /// the family it has. Alegreya Sans brings its medium role along (the weight picker applies to both roles); any other family has none.
    /// </summary>
    public static UixTypography WithTextFont(UixTypography typography, string? family)
    {
        ArgumentNullException.ThrowIfNull(typography);
        if (string.IsNullOrWhiteSpace(family) || SameName(family, typography.FontFamily))
        {
            return typography;
        }
        return SameName(family, UixUiFontWeights.FamilyName)
            ? typography with { FontFamily = UixUiFontWeights.FamilyName, MediumFontFamily = UixUiFontWeights.MediumFamilyName }
            : UixUiFontWeights.WithVanillaFonts(typography, family.Trim(), null);
    }

    private static UixLanguageFontPlan ThemeFont(string language)
        => new(UixLanguageFontSource.Theme, null, null, $"the theme's font for language '{language}'");

    private static UixLanguageFontPlan PlayerFont(string? standard, string? decorative)
        => new(UixLanguageFontSource.Player, standard!.Trim(), string.IsNullOrWhiteSpace(decorative) ? null : decorative,
            "a font set in the game's settings (or by another mod)");

    private static UixLanguageFontPlan SystemFont(string language, string why)
        => new(UixLanguageFontSource.VanillaLanguage, UixUiFontWeights.VanillaDefaultFontName, UixUiFontWeights.VanillaDefaultFontName,
            $"the system's font for language '{language}' ({why})");

    private static UixLanguageFontPlan Startup(UixLanguageFontInputs inputs, string why)
        => new(UixLanguageFontSource.VanillaStartup, inputs.StartupStandard ?? inputs.ConfiguredStandard,
            inputs.StartupDecorative ?? inputs.ConfiguredDecorative, "the font the game started with: " + why);

    private static bool SameName(string? a, string? b) => string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
}
