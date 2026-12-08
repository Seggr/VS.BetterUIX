using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Style classes of the BetterMods popups / screens restyle (main menu round 3, gated by
/// <see cref="UixVanillaUiConfig.RestyleBetterModsScreen"/>; playground: <c>js/views/mainmenu-bettermods.js</c>, constants <c>BM_STYLE</c>
/// in <c>js/mainmenu-bettermods-consts.js</c>). Every look is derived from the theme tokens; a playground Style export
/// (<c>ModConfig/betteruix-styles/*.json</c>) can override any class by name.
/// <para>
/// Drawn in game (question screens): <see cref="ScrimClass"/> (frozen parent backdrop), <see cref="BodyClass"/> (the body well),
/// <see cref="LinkClass"/> (VTML links in the body: text colour). Registered for the config editor / mod DB browser / Mods-screen
/// popups (next steps): <see cref="HeaderClass"/>, <see cref="StatusClass"/>, <see cref="PopupClass"/>, <see cref="BrowseRowClass"/>,
/// <see cref="BrowseLogoClass"/>.
/// </para>
/// </summary>
public static class UixBetterModsStyles
{
    public const string ScrimClass = "bettermods.scrim";
    public const string BodyClass = "bettermods.body";
    public const string LinkClass = "bettermods.link";
    public const string HeaderClass = "bettermods.header";
    public const string StatusClass = "bettermods.status";
    public const string PopupClass = "bettermods.popup";
    public const string BrowseRowClass = "bettermods.browse.row";
    public const string BrowseLogoClass = "bettermods.browse.logo";

    /// <summary>Hover highlight of a BetterMods dropdown's value area (fill), audit CL-02 (was a literal white 6 %).</summary>
    public const string DropDownHighlightClass = "bettermods.dropdown.highlight";

    /// <summary>
    /// Focus look of a BetterMods text field (baked over the field): border = focus ring (<see cref="UixFocusRing.Width"/>), fill = a
    /// faint primary wash, audit CL-02 (was an inline 1.5 px ring).
    /// </summary>
    public const string InputFocusClass = "bettermods.input.focus";

    /// <summary>
    /// Selection highlight BetterMods' own controls read from <c>GuiStyle</c> while the browser composes: fill =
    /// <c>DialogHighlightColor</c>, text = <c>ActiveButtonTextColor</c>, audit CL-02.
    /// </summary>
    public const string HighlightClass = "bettermods.highlight";

    /// <summary>White alpha of the dropdown hover highlight (vanilla's highlight strength).</summary>
    public const float DropDownHighlightAlpha = 0.06f;

    /// <summary>Primary alpha of the focused field's wash.</summary>
    public const float InputFocusWashAlpha = 0.06f;

    /// <summary>Primary alpha of the selection highlight; its text is primary lightened <see cref="HighlightTextLighten"/>.</summary>
    public const float HighlightFillAlpha = 0.25f;

    public const float HighlightTextLighten = 0.3f;

    /// <summary>Every class of this feature, in registration order (playground <c>BETTERMODS_STYLE_CLASSES</c>).</summary>
    public static readonly string[] AllClasses =
    {
        ScrimClass, BodyClass, LinkClass, HeaderClass, StatusClass, PopupClass, BrowseRowClass, BrowseLogoClass,
        DropDownHighlightClass, InputFocusClass, HighlightClass,
    };

    // ---------- BM_STYLE (playground mirror) ----------

    /// <summary>Alpha of the theme background laid over the frozen parent screen.</summary>
    public const float ScrimAlpha = 0.62f;

    /// <summary>Opacity BetterMods uses for its dim VTML text (<c>&lt;font opacity="0.6"&gt;</c>); kept as BetterMods sets it.</summary>
    public const float DimTextAlpha = 0.6f;

    /// <summary>Alpha of the primary colour for a link's underline.</summary>
    public const float LinkUnderlineAlpha = 0.55f;

    /// <summary>Alpha multiplier of the raised surface for a mod DB browser row.</summary>
    public const float RowFillAlpha = 0.35f;

    /// <summary>Alpha multiplier of the raised surface for a hovered mod DB browser row.</summary>
    public const float RowHoverFillAlpha = 0.6f;

    /// <summary>Alpha of the theme background for the logo well of a browser row.</summary>
    public const float LogoWellAlpha = 0.55f;

    /// <summary>How far the success colour is mixed into the "[installed]" mark.</summary>
    public const float InstalledMarkMix = 0.85f;

    /// <summary>Alpha of the border colour for the header's hairline.</summary>
    public const float HeaderRuleAlpha = 0.7f;

    /// <summary>How far a tone colour (title icon, status) is lightened toward white for the dark surfaces (not mirrored).</summary>
    private const float ToneLighten = 0.2f;

    /// <summary>How far the danger colour is lightened for error text (prompt error line; not mirrored).</summary>
    private const float ErrorLighten = 0.15f;

    /// <summary>How far the primary colour is lightened for link text (playground: primary 70 % + white; not mirrored).</summary>
    private const float LinkLighten = 0.3f;

    /// <summary>Registers this feature's built-in classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(ScrimClass, Scrim);
        UixStyleRegistry.Register(BodyClass, Body);
        UixStyleRegistry.Register(LinkClass, Link);
        UixStyleRegistry.Register(HeaderClass, Header);
        UixStyleRegistry.Register(StatusClass, Status);
        UixStyleRegistry.Register(PopupClass, Popup);
        UixStyleRegistry.Register(BrowseRowClass, BrowseRow);
        UixStyleRegistry.Register(BrowseLogoClass, BrowseLogo);
        UixStyleRegistry.Register(DropDownHighlightClass, DropDownHighlight);
        UixStyleRegistry.Register(InputFocusClass, InputFocus);
        UixStyleRegistry.Register(HighlightClass, Highlight);
    }

    /// <summary>The frozen parent's backdrop: the theme background at <see cref="ScrimAlpha"/>, square, full window.</summary>
    public static UixStateStyles Scrim(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual v = new UixVisual { Radius = 0f, TextColor = theme.Colors.Text }.WithFill(theme.Colors.Background.MultiplyAlpha(ScrimAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>The scrolling body well of a question (BetterMods' inset): the legacy inset look at vanilla's brightness 0.85.</summary>
    public static UixStateStyles Body(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixLegacyStyles.Inset(theme, 0.85f) with { TextColor = theme.Colors.Text });
    }

    /// <summary>A VTML link: primary lightened (text), underline = border colour (primary at <see cref="LinkUnderlineAlpha"/>); hover = text.</summary>
    public static UixStateStyles Link(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual
        {
            TextColor = c.Primary.Lighten(LinkLighten),
            BorderColor = c.Primary.MultiplyAlpha(LinkUnderlineAlpha),
            BorderWidth = 1f,
        }.WithFill(UixColor.Transparent);
        UixVisual hover = normal with { TextColor = c.Text, BorderColor = c.Text };
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = 0.6f });
    }

    /// <summary>The header row of the big screens: heading text colour, hairline (border at <see cref="HeaderRuleAlpha"/>), no fill.</summary>
    public static UixStateStyles Header(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { TextColor = c.Text, BorderColor = c.Border.MultiplyAlpha(HeaderRuleAlpha), BorderWidth = 1f }
            .WithFill(UixColor.Transparent);
        return UixStateStyles.Uniform(v);
    }

    /// <summary>A status line (neutral tone = muted text); <see cref="ToneColor"/> gives the success / warning / danger tones.</summary>
    public static UixStateStyles Status(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual v = new UixVisual { TextColor = theme.Colors.TextMuted }.WithFill(UixColor.Transparent);
        return UixStateStyles.Uniform(v);
    }

    /// <summary>A small popup card (rename panel): the converted dialogs' card surface, radius md.</summary>
    public static UixStateStyles Popup(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual surface = UixLegacyStyles.DialogBackground(theme, shade: false, alpha: 1f, strokeWidth: 0f).Surface;
        return UixStateStyles.Uniform(surface with { Radius = theme.Radii.Md, TextColor = theme.Colors.Text });
    }

    /// <summary>A mod DB browser row: raised surface at <see cref="RowFillAlpha"/> (hover <see cref="RowHoverFillAlpha"/>), radius md.</summary>
    public static UixStateStyles BrowseRow(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Md, TextColor = c.Text, BorderColor = c.Border.MultiplyAlpha(0.5f), BorderWidth = 1f }
            .WithFill(c.SurfaceRaised.MultiplyAlpha(RowFillAlpha));
        UixVisual hover = normal.WithFill(c.SurfaceRaised.MultiplyAlpha(RowHoverFillAlpha)) with { BorderColor = c.Border };
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = 0.6f });
    }

    /// <summary>The logo well of a browser row: the background at <see cref="LogoWellAlpha"/>, radius sm.</summary>
    public static UixStateStyles BrowseLogo(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = theme.Colors.TextMuted }
            .WithFill(theme.Colors.Background.MultiplyAlpha(LogoWellAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>The colour of a tone on the dark surfaces (title icons, status lines): info = primary, neutral = text.</summary>
    public static UixColor ToneColor(UixTheme theme, UixBetterModsTone tone)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return tone switch
        {
            UixBetterModsTone.Info => c.Primary.Lighten(ToneLighten),
            UixBetterModsTone.Warning => c.Warning.Lighten(ToneLighten),
            UixBetterModsTone.Danger => c.Danger.Lighten(ToneLighten),
            _ => c.Text,
        };
    }

    /// <summary>Error text (the prompt's validation line): danger lightened for the dark card.</summary>
    public static UixColor ErrorText(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Colors.Danger.Lighten(ErrorLighten);
    }

    /// <summary>Dropdown hover highlight: white at <see cref="DropDownHighlightAlpha"/>.</summary>
    public static UixStateStyles DropDownHighlight(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual().WithFill(UixColor.White.WithAlpha(DropDownHighlightAlpha)));
    }

    /// <summary>Focused field: focus-ring border <see cref="UixFocusRing.Width"/>, primary wash at <see cref="InputFocusWashAlpha"/>, radius md.</summary>
    public static UixStateStyles InputFocus(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return UixStateStyles.Uniform(new UixVisual { Radius = theme.Radii.Md, BorderColor = c.FocusRing, BorderWidth = UixFocusRing.Width }
            .WithFill(c.Primary.MultiplyAlpha(InputFocusWashAlpha)));
    }

    /// <summary>Selection highlight: primary at <see cref="HighlightFillAlpha"/>, text primary lightened <see cref="HighlightTextLighten"/>.</summary>
    public static UixStateStyles Highlight(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return UixStateStyles.Uniform(new UixVisual { TextColor = c.Primary.Lighten(HighlightTextLighten) }.WithFill(c.Primary.MultiplyAlpha(HighlightFillAlpha)));
    }
}
