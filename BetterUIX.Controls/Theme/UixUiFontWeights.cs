using System;
using System.Collections.Generic;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// The player's UI font weight (<c>UiFontWeight</c> in <c>ModConfig/betteruix-vanilla.json</c>): one of the seven Alegreya Sans
/// cuts BetterUIX ships. <see cref="Regular"/> is the default and draws exactly like BetterUIX did before the picker existed.
/// </summary>
public enum UixUiFontWeight
{
    Thin,
    Light,
    Regular,
    Medium,
    Bold,
    ExtraBold,
    Black,
}

/// <summary>
/// A face as Cairo's toy font API (<c>Context.SelectFontFace</c>) selects it: a legacy family name (name ID 1), the bold flag and the
/// italic flag. The toy API only knows normal / bold, so cuts outside regular / bold are separate legacy families.
/// </summary>
public readonly record struct UixToyFace(string Family, bool Bold, bool Italic);

/// <summary>
/// Pure, engine-free rules of the UI font weight picker: the weight-to-family table (from the shipped files' name tables), the bold
/// mapping (text the game draws bold uses a heavier real cut instead of Cairo's synthetic bold), the medium role (buttons, labels: one
/// step heavier than the base weight), the remap applied to every Cairo face selection (only for the Alegreya Sans families BetterUIX
/// sets) and the language check that keeps vanilla's CJK / Thai / Arabic font.
/// <para>
/// The theme and GuiStyle keep the two ROLE family names whatever the weight: <see cref="FamilyName"/> (body text,
/// GuiStyle.StandardFontName) and <see cref="MediumFamilyName"/> (the theme's medium font). Only <see cref="Remap"/>, at the moment Cairo
/// selects a face, turns a role into the chosen cut. So a font object created before the choice changed (a vanilla dialog's CairoFont,
/// a baked HUD) draws in the new weight the next time it is drawn, and a role is shifted exactly once.
/// </para>
/// </summary>
public static class UixUiFontWeights
{
    /// <summary>
    /// The typographic family (name ID 16) of every shipped cut, and the legacy family (name ID 1) of the RIBBI cuts Regular, Italic,
    /// Bold and Bold Italic. The theme's default <see cref="UixTypography.FontFamily"/>.
    /// </summary>
    public const string FamilyName = "Alegreya Sans";

    /// <summary>
    /// The legacy family of the Medium cut and the theme's default <see cref="UixTypography.MediumFontFamily"/>: the MEDIUM ROLE (buttons,
    /// labels). <see cref="Remap"/> draws it at <see cref="MediumWeightOf"/> of the base weight.
    /// </summary>
    public const string MediumFamilyName = FamilyName + " Medium";

    /// <summary>Vanilla's <c>ClientSettings.DefaultFontName</c> for every language that needs no special font.</summary>
    public const string VanillaDefaultFontName = "sans-serif";

    /// <summary>The default weight (today's look).</summary>
    public const UixUiFontWeight Default = UixUiFontWeight.Regular;

    /// <summary>Every weight, lightest first (the picker's option order).</summary>
    public static IReadOnlyList<UixUiFontWeight> All { get; } = Array.AsReadOnly(new[]
    {
        UixUiFontWeight.Thin, UixUiFontWeight.Light, UixUiFontWeight.Regular, UixUiFontWeight.Medium, UixUiFontWeight.Bold,
        UixUiFontWeight.ExtraBold, UixUiFontWeight.Black,
    });

    /// <summary>
    /// The legacy family names (name ID 1) of the shipped files: <c>Alegreya Sans</c> (Regular, Italic, Bold, Bold Italic) and one
    /// family per other weight, each holding its Regular and Italic cut.
    /// </summary>
    public static IReadOnlyList<string> LegacyFamilies { get; } = Array.AsReadOnly(new[]
    {
        FamilyName, FamilyName + " Thin", FamilyName + " Light", MediumFamilyName, FamilyName + " ExtraBold", FamilyName + " Black",
    });

    /// <summary>The config / display name of <paramref name="weight"/> (<c>"Thin"</c> .. <c>"Black"</c>).</summary>
    public static string Name(UixUiFontWeight weight) => weight switch
    {
        UixUiFontWeight.Thin => "Thin",
        UixUiFontWeight.Light => "Light",
        UixUiFontWeight.Regular => "Regular",
        UixUiFontWeight.Medium => "Medium",
        UixUiFontWeight.Bold => "Bold",
        UixUiFontWeight.ExtraBold => "ExtraBold",
        UixUiFontWeight.Black => "Black",
        _ => throw new ArgumentOutOfRangeException(nameof(weight), weight, null),
    };

    /// <summary>
    /// Reads a weight name: case-insensitive, surrounding blanks ignored, and spaces, hyphens and underscores inside ignored
    /// (<c>"extra bold"</c>, <c>"Extra-Bold"</c>). False (and <see cref="Default"/>) for anything else, numbers included.
    /// </summary>
    public static bool TryParse(string? text, out UixUiFontWeight weight)
    {
        weight = Default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        string compact = text.Trim().Replace(" ", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal)
            .Replace("_", "", StringComparison.Ordinal);
        foreach (UixUiFontWeight candidate in All)
        {
            if (string.Equals(Name(candidate), compact, StringComparison.OrdinalIgnoreCase))
            {
                weight = candidate;
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The face of <paramref name="weight"/>: its legacy family, plus Cairo's bold flag for <see cref="UixUiFontWeight.Bold"/> (the Bold
    /// cut is the bold member of the <c>Alegreya Sans</c> family).
    /// </summary>
    public static UixToyFace FaceOf(UixUiFontWeight weight, bool italic) => weight switch
    {
        UixUiFontWeight.Regular => new UixToyFace(FamilyName, false, italic),
        UixUiFontWeight.Bold => new UixToyFace(FamilyName, true, italic),
        _ => new UixToyFace(FamilyName + " " + Name(weight), false, italic),
    };

    /// <summary>
    /// The face the Font weight picker draws <paramref name="weight"/>'s option in: that weight's own cut, upright (<see cref="FaceOf"/>
    /// without italic), whatever the player's choice and italic toggle, a fixed preview. Regular is <c>Alegreya Sans</c> normal, Bold
    /// <c>Alegreya Sans</c> + bold, every other weight its legacy family normal (Medium: <see cref="MediumFamilyName"/>, which only the
    /// remap shifts, so the option font must be exempt from it).
    /// </summary>
    public static UixToyFace PreviewFaceOf(UixUiFontWeight weight) => FaceOf(weight, false);

    /// <summary>The legacy family of <paramref name="weight"/>'s cut: <c>Alegreya Sans</c> for Regular and Bold.</summary>
    public static string FamilyOf(UixUiFontWeight weight) => FaceOf(weight, false).Family;

    /// <summary>
    /// The weight text drawn bold uses when the base weight is <paramref name="baseWeight"/>: Thin -> Regular, Light -> Medium,
    /// Regular -> Bold, Medium -> ExtraBold, Bold / ExtraBold / Black -> Black.
    /// </summary>
    public static UixUiFontWeight BoldWeightOf(UixUiFontWeight baseWeight) => baseWeight switch
    {
        UixUiFontWeight.Thin => UixUiFontWeight.Regular,
        UixUiFontWeight.Light => UixUiFontWeight.Medium,
        UixUiFontWeight.Regular => UixUiFontWeight.Bold,
        UixUiFontWeight.Medium => UixUiFontWeight.ExtraBold,
        UixUiFontWeight.Bold or UixUiFontWeight.ExtraBold or UixUiFontWeight.Black => UixUiFontWeight.Black,
        _ => throw new ArgumentOutOfRangeException(nameof(baseWeight), baseWeight, null),
    };

    /// <summary>The face bold text uses for <paramref name="baseWeight"/> (<see cref="BoldWeightOf"/>), italic cut when <paramref name="italic"/>.</summary>
    public static UixToyFace BoldFaceOf(UixUiFontWeight baseWeight, bool italic) => FaceOf(BoldWeightOf(baseWeight), italic);

    /// <summary>
    /// The weight of the medium role (<see cref="MediumFamilyName"/>: buttons, labels) when the base weight is <paramref name="baseWeight"/>:
    /// one step heavier. Thin -> Light, Light -> Regular, Regular -> Medium (today's look), Medium -> Bold, Bold -> ExtraBold,
    /// ExtraBold / Black -> Black.
    /// </summary>
    public static UixUiFontWeight MediumWeightOf(UixUiFontWeight baseWeight) => baseWeight switch
    {
        UixUiFontWeight.Thin => UixUiFontWeight.Light,
        UixUiFontWeight.Light => UixUiFontWeight.Regular,
        UixUiFontWeight.Regular => UixUiFontWeight.Medium,
        UixUiFontWeight.Medium => UixUiFontWeight.Bold,
        UixUiFontWeight.Bold => UixUiFontWeight.ExtraBold,
        UixUiFontWeight.ExtraBold or UixUiFontWeight.Black => UixUiFontWeight.Black,
        _ => throw new ArgumentOutOfRangeException(nameof(baseWeight), baseWeight, null),
    };

    /// <summary>The face of the medium role for <paramref name="baseWeight"/> (<see cref="MediumWeightOf"/>), italic cut when <paramref name="italic"/>.</summary>
    public static UixToyFace MediumFaceOf(UixUiFontWeight baseWeight, bool italic) => FaceOf(MediumWeightOf(baseWeight), italic);

    /// <summary>
    /// The weight text drawn bold in the medium role uses: the bold mapping applied to the medium role's weight,
    /// <c>BoldWeightOf(MediumWeightOf(baseWeight))</c>. Thin -> Medium, Light -> Bold, Regular -> ExtraBold, Medium .. Black -> Black.
    /// Always a real file, never lighter than the medium role (heavier, except where both are already Black).
    /// </summary>
    public static UixUiFontWeight MediumBoldWeightOf(UixUiFontWeight baseWeight) => BoldWeightOf(MediumWeightOf(baseWeight));

    /// <summary>The face bold text in the medium role uses for <paramref name="baseWeight"/> (<see cref="MediumBoldWeightOf"/>).</summary>
    public static UixToyFace MediumBoldFaceOf(UixUiFontWeight baseWeight, bool italic) => FaceOf(MediumBoldWeightOf(baseWeight), italic);

    /// <summary>
    /// Every legacy family drawing with <paramref name="weight"/> as the base weight needs (body, body bold, medium role, medium bold), each
    /// once, in that order: what the theme host checks Cairo resolves before applying a weight.
    /// </summary>
    public static IReadOnlyList<string> RequiredFamilies(UixUiFontWeight weight)
    {
        var families = new List<string>(4);
        foreach (UixToyFace face in new[] { FaceOf(weight, false), BoldFaceOf(weight, false), MediumFaceOf(weight, false), MediumBoldFaceOf(weight, false) })
        {
            if (!families.Contains(face.Family))
            {
                families.Add(face.Family);
            }
        }
        return families.AsReadOnly();
    }

    /// <summary>Whether <paramref name="family"/> is one of <see cref="LegacyFamilies"/> (case-insensitive, surrounding blanks ignored).</summary>
    public static bool IsBundledFamily(string? family)
    {
        if (string.IsNullOrWhiteSpace(family))
        {
            return false;
        }
        string name = family.Trim();
        foreach (string known in LegacyFamilies)
        {
            if (string.Equals(known, name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// The face to select instead of (<paramref name="family"/>, <paramref name="bold"/>, <paramref name="italic"/>), or null to keep it.
    /// Null for any family outside <see cref="LegacyFamilies"/> (other mods' fonts, Lora, vanilla's CJK fonts) and for the default choice
    /// (Regular, not italic). The two role families are shifted, each exactly once (the input is always the role name, never a shifted
    /// result, so nothing is shifted twice): body text (<see cref="FamilyName"/>): normal -> <see cref="FaceOf"/>, bold ->
    /// <see cref="BoldFaceOf"/>; the medium role (<see cref="MediumFamilyName"/>): normal -> <see cref="MediumFaceOf"/>, bold ->
    /// <see cref="MediumBoldFaceOf"/>. Any other shipped cut asked for by name (Thin, Light, ExtraBold, Black) keeps its weight. Italic is
    /// the requested slant or <paramref name="baseItalic"/>; already italic text stays italic.
    /// </summary>
    public static UixToyFace? Remap(string? family, bool bold, bool italic, UixUiFontWeight baseWeight, bool baseItalic)
    {
        if ((baseWeight == UixUiFontWeight.Regular && !baseItalic) || !IsBundledFamily(family))
        {
            return null;
        }
        string name = family!.Trim();
        bool slant = italic || baseItalic;
        UixToyFace target;
        if (string.Equals(name, FamilyName, StringComparison.OrdinalIgnoreCase))
        {
            target = bold ? BoldFaceOf(baseWeight, slant) : FaceOf(baseWeight, slant);
        }
        else if (string.Equals(name, MediumFamilyName, StringComparison.OrdinalIgnoreCase))
        {
            target = bold ? MediumBoldFaceOf(baseWeight, slant) : MediumFaceOf(baseWeight, slant);
        }
        else
        {
            target = new UixToyFace(name, bold, slant);
        }
        if (string.Equals(target.Family, family, StringComparison.Ordinal) && target.Bold == bold && target.Italic == italic)
        {
            return null;
        }
        return target;
    }

    /// <summary>
    /// Whether the UI font weight applies to <paramref name="typography"/>: its base family is the <see cref="FamilyName"/> role
    /// (case-insensitive, surrounding blanks ignored). The weight is never written into the typography (the families stay role names,
    /// see the class remarks); a theme that sets another base family turns the picker off.
    /// </summary>
    public static bool AppliesTo(UixTypography typography)
    {
        ArgumentNullException.ThrowIfNull(typography);
        return string.Equals(typography.FontFamily?.Trim(), FamilyName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The typography with vanilla's fonts (a CJK / Thai language, <see cref="KeepsVanillaFont"/>): base family
    /// <paramref name="standardFont"/>, decorative family <paramref name="decorativeFont"/> (each kept when blank) and no separate medium
    /// family (medium text then uses the base family, which has the language's glyphs).
    /// </summary>
    public static UixTypography WithVanillaFonts(UixTypography typography, string? standardFont, string? decorativeFont)
    {
        ArgumentNullException.ThrowIfNull(typography);
        string standard = string.IsNullOrWhiteSpace(standardFont) ? typography.FontFamily : standardFont;
        string decorative = string.IsNullOrWhiteSpace(decorativeFont) ? typography.DecorativeFontFamily : decorativeFont;
        if (typography.FontFamily == standard && typography.DecorativeFontFamily == decorative && typography.MediumFontFamily == "")
        {
            return typography;
        }
        return typography with { FontFamily = standard, DecorativeFontFamily = decorative, MediumFontFamily = "" };
    }

    /// <summary>
    /// Languages vanilla gives their own font (vanilla <c>GuiCompositeSettings.onLanguageChanged</c>: <c>zh-*</c>, <c>ja</c>, <c>ko</c>,
    /// <c>th</c>, <c>ar</c>); Alegreya Sans has none of their glyphs. Case-insensitive.
    /// </summary>
    public static bool IsVanillaScriptLanguage(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return false;
        }
        string code = language.Trim();
        return code.StartsWith("zh-", StringComparison.OrdinalIgnoreCase)
            || code.Equals("zh", StringComparison.OrdinalIgnoreCase)
            || code.Equals("ja", StringComparison.OrdinalIgnoreCase)
            || code.Equals("ko", StringComparison.OrdinalIgnoreCase)
            || code.Equals("th", StringComparison.OrdinalIgnoreCase)
            || code.Equals("ar", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Whether BetterUIX must keep vanilla's base font (no Alegreya Sans override, no weight mapping): the active
    /// <paramref name="language"/> is a <see cref="IsVanillaScriptLanguage"/>, or vanilla's font at startup
    /// (<paramref name="vanillaStandardFont"/>, GuiStyle.StandardFontName before BetterUIX wrote it) or the configured one
    /// (<paramref name="defaultFontName"/>, ClientSettings.DefaultFontName) is not <see cref="VanillaDefaultFontName"/>. Blank font names
    /// count as the default.
    /// </summary>
    public static bool KeepsVanillaFont(string? language, string? vanillaStandardFont, string? defaultFontName)
        => IsVanillaScriptLanguage(language) || !IsDefaultFontName(vanillaStandardFont) || !IsDefaultFontName(defaultFontName);

    private static bool IsDefaultFontName(string? font)
        => string.IsNullOrWhiteSpace(font) || string.Equals(font.Trim(), VanillaDefaultFontName, StringComparison.OrdinalIgnoreCase);
}
