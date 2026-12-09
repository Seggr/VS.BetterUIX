using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Style classes of the Worlds window's sub-screens (Modify World, Customize Playstyle, Create New World; main menu round 2,
/// decision 12, <see cref="UixVanillaUiConfig.ReplaceMainMenuWorldEdit"/>): <c>worldedit.header</c> (the header row in the tab strip
/// slot: title text colour, hairline), <c>worldedit.section</c> (section header text), <c>worldedit.row</c> /
/// <c>worldedit.row.disabled</c> / <c>worldedit.row.mod</c> (settings-style form rows: hover fill, the label colour; dimmed for rows
/// locked in an existing world, the warning colour for rows a non-core mod added), <c>worldedit.facts</c> (Modify World's read-only
/// details well; the text colour is the label colour) and <c>worldedit.playstyle</c> / <c>.selected</c> / <c>.disabled</c> (Create New
/// World's playstyle cards). Alphas are the playground's <c>WORLDEDIT_STYLE</c> block. Registered through
/// <see cref="UixWorldsStyles.RegisterBuiltIns"/>, so a <c>betteruix-styles</c> document can restyle them.
/// </summary>
public static class UixWorldEditStyles
{
    public const string HeaderClass = "worldedit.header";
    public const string SectionClass = "worldedit.section";
    public const string RowClass = "worldedit.row";
    public const string RowDisabledClass = "worldedit.row.disabled";
    public const string RowModClass = "worldedit.row.mod";
    public const string FactsClass = "worldedit.facts";
    public const string PlaystyleClass = "worldedit.playstyle";
    public const string PlaystyleSelectedClass = "worldedit.playstyle.selected";
    public const string PlaystyleDisabledClass = "worldedit.playstyle.disabled";

    /// <summary>Raised surface alpha of a settings row's hover fill.</summary>
    public const float RowHoverAlpha = 0.35f;

    /// <summary>Alpha of a locked row's text (vanilla dims the label to 0.5).</summary>
    public const float DisabledTextAlpha = 0.5f;

    /// <summary>Raised surface alpha and border alpha of the facts well.</summary>
    public const float FactsFillAlpha = 0.55f;

    public const float FactsBorderAlpha = 0.7f;

    /// <summary>Raised surface alpha of a playstyle card at rest / hovered.</summary>
    public const float CardFillAlpha = 0.3f;

    public const float CardHoverAlpha = 0.6f;

    /// <summary>Primary alpha of the selected card's fill and border.</summary>
    public const float CardSelectedFillAlpha = 0.18f;

    public const float CardSelectedBorderAlpha = 0.5f;

    /// <summary>Opacity of an unusable card's content (BetterMods' "Unavailable" presets).</summary>
    public const float CardDisabledAlpha = 0.45f;

    /// <summary>Border alpha of the header row's hairline.</summary>
    public const float HeaderHairlineAlpha = 1f;

    /// <summary>How far a mod row's label moves from the text colour toward the warning colour (vanilla: WarningTextColor).</summary>
    public const float ModLabelMix = 1f;

    /// <summary>Registers this feature's built-in classes (called from <see cref="UixWorldsStyles.RegisterBuiltIns"/>).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(HeaderClass, Header);
        UixStyleRegistry.Register(SectionClass, Section);
        UixStyleRegistry.Register(RowClass, Row);
        UixStyleRegistry.Register(RowDisabledClass, RowDisabled);
        UixStyleRegistry.Register(RowModClass, RowMod);
        UixStyleRegistry.Register(FactsClass, Facts);
        UixStyleRegistry.Register(PlaystyleClass, Playstyle);
        UixStyleRegistry.Register(PlaystyleSelectedClass, PlaystyleSelected);
        UixStyleRegistry.Register(PlaystyleDisabledClass, PlaystyleDisabled);
    }

    /// <summary>Header row: no fill, the title in the text colour, the hairline in the border colour at <see cref="HeaderHairlineAlpha"/>.</summary>
    public static UixStateStyles Header(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return UixStateStyles.Uniform(new UixVisual { TextColor = c.Text, BorderColor = c.Border.MultiplyAlpha(HeaderHairlineAlpha), BorderWidth = 1f }
            .WithFill(UixColor.Transparent));
    }

    /// <summary>Section header: the muted text colour (heading face, small size), no fill.</summary>
    public static UixStateStyles Section(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual { TextColor = theme.Colors.TextMuted }.WithFill(UixColor.Transparent));
    }

    /// <summary>Settings row: transparent at rest, raised surface at <see cref="RowHoverAlpha"/> hovered, radius sm; the label in the text colour.</summary>
    public static UixStateStyles Row(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return RowStyles(theme, theme.Colors.Text, hover: true);
    }

    /// <summary>Locked row (existing world): no hover fill; the label at <see cref="DisabledTextAlpha"/>.</summary>
    public static UixStateStyles RowDisabled(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return RowStyles(theme, theme.Colors.Text.MultiplyAlpha(DisabledTextAlpha), hover: false);
    }

    /// <summary>Row of a non-core mod's attribute: like <see cref="Row"/>, the label mixed <see cref="ModLabelMix"/> toward the warning colour.</summary>
    public static UixStateStyles RowMod(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return RowStyles(theme, c.Text.Mix(c.Warning, ModLabelMix), hover: true);
    }

    private static UixStateStyles RowStyles(UixTheme theme, UixColor text, bool hover)
    {
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = text }.WithFill(UixColor.Transparent);
        UixVisual hovered = hover ? normal.WithFill(c.SurfaceRaised.MultiplyAlpha(RowHoverAlpha)) : normal;
        return new UixStateStyles(normal, hovered, hovered, normal);
    }

    /// <summary>Facts well: raised surface at <see cref="FactsFillAlpha"/>, border at <see cref="FactsBorderAlpha"/>, radius md; muted label colour.</summary>
    public static UixStateStyles Facts(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Md, TextColor = c.TextMuted, BorderColor = c.Border.MultiplyAlpha(FactsBorderAlpha), BorderWidth = 1f }
            .WithFill(c.SurfaceRaised.MultiplyAlpha(FactsFillAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>Playstyle card: raised surface at <see cref="CardFillAlpha"/> (hover <see cref="CardHoverAlpha"/>), transparent 1 px border, radius sm; muted icon colour.</summary>
    public static UixStateStyles Playstyle(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted, BorderColor = UixColor.Transparent, BorderWidth = 1f }
            .WithFill(c.SurfaceRaised.MultiplyAlpha(CardFillAlpha));
        UixVisual hover = normal.WithFill(c.SurfaceRaised.MultiplyAlpha(CardHoverAlpha));
        return new UixStateStyles(normal, hover, hover, normal);
    }

    /// <summary>Selected card: primary at <see cref="CardSelectedFillAlpha"/>, primary border at <see cref="CardSelectedBorderAlpha"/>; primary icon colour.</summary>
    public static UixStateStyles PlaystyleSelected(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Primary, BorderColor = c.Primary.MultiplyAlpha(CardSelectedBorderAlpha), BorderWidth = 1f }
            .WithFill(c.Primary.MultiplyAlpha(CardSelectedFillAlpha));
        UixVisual hover = normal.WithFill(c.Primary.MultiplyAlpha(Math.Min(1f, CardSelectedFillAlpha * 1.4f)));
        return new UixStateStyles(normal, hover, hover, normal);
    }

    /// <summary>
    /// Unusable card: the card at rest (no hover); <see cref="UixVisual.Opacity"/> = <see cref="CardDisabledAlpha"/> is the alpha of its
    /// CONTENT (icon, title, description; the card element draws the surface itself at full opacity, like the playground's
    /// <c>.is-disabled &gt; *</c>).
    /// </summary>
    public static UixStateStyles PlaystyleDisabled(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted, BorderColor = UixColor.Transparent, BorderWidth = 1f, Opacity = CardDisabledAlpha }
            .WithFill(c.SurfaceRaised.MultiplyAlpha(CardFillAlpha));
        return UixStateStyles.Uniform(v);
    }
}
