using System;
using BetterUIX.Controls.Controls;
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

    /// <summary>
    /// An entry of a BetterMods popup menu (version menu, "..." menu) on <see cref="PopupClass"/>: Hover = the pointer's entry. The chosen
    /// entry is <c>dropdown.option.selected</c>; its check mark has the text colour of <see cref="HighlightClass"/>.
    /// </summary>
    public const string MenuEntryClass = "bettermods.menu.entry";

    /// <summary>A notification of BetterMods on the main menu (<c>BetterModsToast</c>): fill, border, radius, text colour.</summary>
    public const string ToastClass = "bettermods.toast";

    /// <summary>An error notification; Hover is its look under the mouse (it takes clicks).</summary>
    public const string ToastErrorClass = "bettermods.toast.error";

    /// <summary>The bar down a notification's left edge (fill, radius).</summary>
    public const string ToastAccentClass = "bettermods.toast.accent";

    /// <summary>The bar down an error notification's left edge (fill, radius).</summary>
    public const string ToastErrorAccentClass = "bettermods.toast.error.accent";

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
        ToastClass, ToastErrorClass, ToastAccentClass, ToastErrorAccentClass,
        MenuEntryClass,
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

    /// <summary>How much white is mixed into the raised surface under a hovered popup menu entry.</summary>
    public const float MenuHoverLighten = UixSelectionStyles.ItemHoverLighten;

    /// <summary>Alpha of the theme background for the logo well of a browser row.</summary>
    public const float LogoWellAlpha = 0.55f;

    /// <summary>How far the success colour is mixed into the "[installed]" mark.</summary>
    public const float InstalledMarkMix = 0.85f;

    /// <summary>Alpha of the border colour for the header's hairline.</summary>
    public const float HeaderRuleAlpha = 0.7f;

    /// <summary>How far danger is mixed into an error notification's surface at the top, and at the bottom.</summary>
    public const float ToastErrorFrom = 0.14f;

    public const float ToastErrorTo = 0.1f;

    /// <summary>The same under the mouse.</summary>
    public const float ToastErrorHoverFrom = 0.24f;

    public const float ToastErrorHoverTo = 0.2f;

    /// <summary>How far the border of an error notification under the mouse is lightened from danger.</summary>
    public const float ToastErrorHoverBorderLighten = 0.3f;

    /// <summary>Alpha of the muted text colour in a notification's accent bar.</summary>
    public const float ToastAccentAlpha = 0.8f;

    /// <summary>
    /// How far the danger colour is lightened for error text (prompt error line, status lines, log). These lines are 14 px high; 70 %
    /// danger keeps them at 4.5 : 1 on the card and in the wells (15 % lightening reached only about 4 : 1).
    /// </summary>
    public const float ErrorLighten = 0.3f;

    /// <summary>How far a tone colour (title icon, status) is lightened toward white for the dark surfaces (not mirrored).</summary>
    private const float ToneLighten = 0.2f;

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
        UixStyleRegistry.Register(ToastClass, Toast);
        UixStyleRegistry.Register(ToastErrorClass, ToastError);
        UixStyleRegistry.Register(ToastAccentClass, ToastAccent);
        UixStyleRegistry.Register(ToastErrorAccentClass, ToastErrorAccent);
        UixStyleRegistry.Register(MenuEntryClass, MenuEntry);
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

    /// <summary>
    /// A notification: the raised surface with the card's hairline border, radius md. No elevation: BetterMods' texture ends at the
    /// notification's edge, so a drop shadow has no room.
    /// </summary>
    public static UixStateStyles Toast(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixSelectionStyles.RaisedSurface(theme, theme.Radii.Md, 0f) with
        {
            BorderColor = UixCardStyles.Card(theme, raised: false).Normal.BorderColor,
        });
    }

    /// <summary>
    /// An error notification: danger mixed into the raised surface (<see cref="ToastErrorFrom"/> to <see cref="ToastErrorTo"/>); under
    /// the mouse more of it and a danger border.
    /// </summary>
    public static UixStateStyles ToastError(UixTheme theme)
    {
        UixVisual plain = Toast(theme).Normal;
        UixColorTokens c = theme.Colors;
        UixVisual normal = plain.WithGradient(c.SurfaceRaised.Mix(c.Danger, ToastErrorFrom), c.SurfaceRaised.Mix(c.Danger, ToastErrorTo));
        UixVisual hover = plain.WithGradient(c.SurfaceRaised.Mix(c.Danger, ToastErrorHoverFrom), c.SurfaceRaised.Mix(c.Danger, ToastErrorHoverTo)) with
        {
            BorderColor = c.Danger.Lighten(ToastErrorHoverBorderLighten),
        };
        return new UixStateStyles(normal, hover, hover, normal);
    }

    /// <summary>A notification's accent bar: muted text colour at <see cref="ToastAccentAlpha"/>.</summary>
    public static UixStateStyles ToastAccent(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(Accent(theme.Colors.TextMuted.MultiplyAlpha(ToastAccentAlpha)));
    }

    /// <summary>An error notification's accent bar: danger.</summary>
    public static UixStateStyles ToastErrorAccent(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(Accent(theme.Colors.Danger));
    }

    private static UixVisual Accent(UixColor color) => new UixVisual { Radius = UixBetterModsToastLayout.AccentRadius }.WithFill(color);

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

    /// <summary>Error text (validation and status lines): danger lightened by <see cref="ErrorLighten"/>.</summary>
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

    /// <summary>A popup menu entry: no fill; under the pointer the highlight of every row on a raised surface (<see cref="UixSelectionStyles.ItemHighlight"/>).</summary>
    public static UixStateStyles MenuEntry(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = theme.Colors.Text }.WithFill(UixColor.Transparent);
        UixVisual hover = normal.WithFill(UixSelectionStyles.ItemHighlight(theme.Colors, false));
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = 0.5f });
    }

    /// <summary>Selection highlight: primary at <see cref="HighlightFillAlpha"/>, text primary lightened <see cref="HighlightTextLighten"/>.</summary>
    public static UixStateStyles Highlight(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return UixStateStyles.Uniform(new UixVisual { TextColor = c.Primary.Lighten(HighlightTextLighten) }.WithFill(c.Primary.MultiplyAlpha(HighlightFillAlpha)));
    }
}
