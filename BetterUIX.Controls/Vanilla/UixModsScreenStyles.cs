using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Style classes of BetterMods' Mods screen restyle (main menu round 2, FEAT-0063, <see cref="UixVanillaUiConfig.RestyleBetterModsScreen"/>;
/// playground: <c>js/views/mainmenu-mods.js</c>, constants <c>MODS_STYLE</c> in <c>js/mainmenu-mods-consts.js</c>). Every look is derived
/// from the theme tokens; a playground Style export (<c>ModConfig/betteruix-styles/*.json</c>) can override any class by name.
/// <para>
/// Drawn in game: <see cref="CardClass"/>, <see cref="CardOffClass"/>, <see cref="CardErrorClass"/>, <see cref="CardIconClass"/>,
/// <see cref="CardVersionClass"/>, <see cref="CardButtonClass"/>, <see cref="CardButtonWarningClass"/>, <see cref="CardButtonDisabledClass"/>,
/// <see cref="ProfileTabAppliedClass"/>, <see cref="UpdateStatusClass"/> (tones), <see cref="NoteClass"/> (mod manager layout notes),
/// <see cref="CardButtonIconClass"/>, <see cref="CardButtonIconOffClass"/>, <see cref="CardButtonIconSlashClass"/> (BetterMods' icon card
/// buttons, <see cref="UixVanillaUiConfig.RestyleBetterModsIconButtons"/>), <see cref="ProfileAccentClass"/> (viewed profile in a profile
/// list), <see cref="BulkMixedClass"/> (toggle-all box), and in BetterMods' in-game window
/// (<see cref="UixVanillaUiConfig.RestyleBetterModsProfilesDialog"/>) also <see cref="ProfileTabClass"/>,
/// <see cref="ProfileTabViewedClass"/>, <see cref="VersionRemoteClass"/> and <see cref="EmptyClass"/>. No longer drawn since the detail pane and card selection were removed
/// (2026-12-05; kept registered so existing style documents still resolve): <see cref="CardSelectedClass"/>, <see cref="DetailClass"/>.
/// </para>
/// </summary>
public static class UixModsScreenStyles
{
    public const string CardClass = "mods.card";
    public const string CardSelectedClass = "mods.card.selected";
    public const string CardOffClass = "mods.card.off";
    public const string CardErrorClass = "mods.card.error";
    public const string CardIconClass = "mods.card.icon";
    public const string CardVersionClass = "mods.card.version";
    public const string CardButtonClass = "mods.cardbutton";
    public const string CardButtonWarningClass = "mods.cardbutton.warning";
    public const string CardButtonDisabledClass = "mods.cardbutton.disabled";
    public const string ProfileTabClass = "mods.profiletab";
    public const string ProfileTabViewedClass = "mods.profiletab.viewed";
    public const string ProfileTabAppliedClass = "mods.profiletab.applied";
    public const string DetailClass = "mods.detail";
    public const string EmptyClass = "mods.empty";
    public const string VersionRemoteClass = "mods.version.remote";
    public const string UpdateStatusClass = "mods.updatestatus";
    public const string NoteClass = "mods.note";

    /// <summary>Dim veil over a switched-off card's content half (audit CL-03, wave 3; was <c>mods.card.off</c> fill at a literal alpha).</summary>
    public const string CardDimClass = "mods.card.dim";

    /// <summary>
    /// A square icon card button (BetterMods' <c>ModCardButton.Icon</c>, e.g. its diagnostics toggle, <see cref="UixModCardIconButtons"/>;
    /// also the mod manager row's "more" button, so the two match): the framed <see cref="CardButtonClass"/> look (raised fill, border,
    /// radius sm, also at rest) with the glyph in the text colour.
    /// </summary>
    public const string CardButtonIconClass = "mods.cardbutton.icon";

    /// <summary>An icon card button in its "off" state (diagnostics off): the framed look with a muted glyph (text colour on hover).</summary>
    public const string CardButtonIconOffClass = "mods.cardbutton.icon.off";

    /// <summary>
    /// The diagonal slash over an "off" icon (Lucide <c>M2 2l20 20</c>): the danger tone (lightened like <see cref="ToneText"/>) as its
    /// text colour, drawn over a halo in its border colour (the background) <c>BorderWidth</c> wider on each side.
    /// </summary>
    public const string CardButtonIconSlashClass = "mods.cardbutton.icon.slash";

    /// <summary>The bar at the left edge of the viewed profile in a profile list (fill, radius; <see cref="UixProfileAccent"/>).</summary>
    public const string ProfileAccentClass = "mods.profile.accent";

    /// <summary>
    /// The toggle-all box while only some of the listed mods are on: the box, its dash in the text colour (all on:
    /// <c>checkbox.checked</c>, none: <c>checkbox</c>).
    /// </summary>
    public const string BulkMixedClass = "mods.bulk.mixed";

    /// <summary>Every class of this feature, in registration order (playground <c>MODS_STYLE_CLASSES</c>).</summary>
    public static readonly string[] AllClasses =
    {
        CardClass, CardSelectedClass, CardOffClass, CardErrorClass, CardIconClass, CardVersionClass, CardButtonClass,
        CardButtonWarningClass, CardButtonDisabledClass, ProfileTabClass, ProfileTabViewedClass, ProfileTabAppliedClass, DetailClass,
        EmptyClass, VersionRemoteClass, UpdateStatusClass, NoteClass, CardDimClass, CardButtonIconClass, CardButtonIconOffClass,
        CardButtonIconSlashClass, ProfileAccentClass, BulkMixedClass,
    };

    // ---------- MODS_STYLE (playground mirror) ----------

    /// <summary>Opacity of a switched-off card's content (the switch stays full strength).</summary>
    public const float OffContentAlpha = 0.55f;

    /// <summary>How far the danger colour is mixed into the surface for a card that failed to load or is blocked.</summary>
    public const float ErrorFillMix = 0.12f;

    /// <summary>Alpha of the primary colour for the selected card's ring.</summary>
    public const float SelectedRingAlpha = 0.9f;

    /// <summary>Alpha multiplier of the raised surface for a hovered tab / card button.</summary>
    public const float HoverFillAlpha = 0.5f;

    /// <summary>
    /// Alpha multiplier of the raised surface for the old translucent icon well. Unused since the well is opaque
    /// (<see cref="VanillaIconBackground"/>, 2026-12-05); kept for the <c>MODS_STYLE</c> mirror until its sync test is updated.
    /// </summary>
    public const float IconWellAlpha = 0.55f;

    /// <summary>
    /// Vanilla's dialog background brown: <c>GuiStyle.DialogStrongBgColor</c> #403529 at alpha 1 with <c>gui/backgrounds/soil.png</c>
    /// (mean premultiplied RGB 95.6, 73.8, 51.5, opaque) laid over it at 64 / 255 (<c>GuiElementDialogBackground.ComposeElements</c>),
    /// averaged: #483A2C (1.22.7).
    /// </summary>
    public const string VanillaDialogBrown = "#483A2C";

    /// <summary>
    /// What vanilla's Mods screen actually shows under a mod icon: <see cref="VanillaDialogBrown"/> under the list inset
    /// (<c>AddInset</c> brightness 0.85 = black at 15 %): #3D3125. The opaque icon well of <see cref="CardIconClass"/>, so icons with
    /// transparency look as they do in the vanilla manager.
    /// </summary>
    public const string VanillaIconBackground = "#3D3125";

    /// <summary>Text alpha of a version that is only on the mod DB (not installed) in the version drop-down.</summary>
    public const float RemoteVersionAlpha = 0.55f;

    /// <summary>How far a status tone (success / warning) is lightened toward white for text on the dark surfaces.</summary>
    public const float ToneTextLighten = 0.25f;

    /// <summary>Selected ring width, unscaled.</summary>
    public const float SelectedRingWidth = 2f;

    /// <summary>Registers this feature's built-in classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(CardClass, Card);
        UixStyleRegistry.Register(CardSelectedClass, CardSelected);
        UixStyleRegistry.Register(CardOffClass, CardOff);
        UixStyleRegistry.Register(CardErrorClass, CardError);
        UixStyleRegistry.Register(CardIconClass, CardIcon);
        UixStyleRegistry.Register(CardVersionClass, CardVersion);
        UixStyleRegistry.Register(CardButtonClass, theme => CardButton(theme, warning: false));
        UixStyleRegistry.Register(CardButtonWarningClass, theme => CardButton(theme, warning: true));
        UixStyleRegistry.Register(CardButtonDisabledClass, CardButtonDisabled);
        UixStyleRegistry.Register(ProfileTabClass, ProfileTab);
        UixStyleRegistry.Register(ProfileTabViewedClass, ProfileTabViewed);
        UixStyleRegistry.Register(ProfileTabAppliedClass, ProfileTabApplied);
        UixStyleRegistry.Register(DetailClass, Detail);
        UixStyleRegistry.Register(EmptyClass, Empty);
        UixStyleRegistry.Register(VersionRemoteClass, VersionRemote);
        UixStyleRegistry.Register(UpdateStatusClass, UpdateStatus);
        UixStyleRegistry.Register(NoteClass, Note);
        UixStyleRegistry.Register(CardDimClass, CardDim);
        UixStyleRegistry.Register(CardButtonIconClass, theme => CardButtonIcon(theme, off: false));
        UixStyleRegistry.Register(CardButtonIconOffClass, theme => CardButtonIcon(theme, off: true));
        UixStyleRegistry.Register(CardButtonIconSlashClass, CardButtonIconSlash);
        UixStyleRegistry.Register(ProfileAccentClass, ProfileAccent);
        UixStyleRegistry.Register(BulkMixedClass, BulkMixed);
    }

    /// <summary>The viewed profile's bar: the primary colour, rounded ends.</summary>
    public static UixStateStyles ProfileAccent(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual { Radius = UixProfileAccent.Radius }.WithFill(theme.Colors.Primary));
    }

    /// <summary>The toggle-all box for "some on": the checked box, its dash in the colour of a tick on primary.</summary>
    public static UixStateStyles BulkMixed(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixStateStyles box = UixFormStyles.Checkbox(theme, isChecked: true);
        UixColor dash = theme.Colors.OnPrimary;
        return new UixStateStyles(box.Normal with { TextColor = dash }, box.Hover with { TextColor = dash }, box.Active with { TextColor = dash },
            box.Disabled with { TextColor = dash });
    }

    /// <summary>The class of BetterMods' "toggle all" box: checked for all, mixed for some, plain for none.</summary>
    public static string BulkClass(UixTriState state) => state switch
    {
        UixTriState.All => UixFormStyles.CheckboxCheckedClass,
        UixTriState.Some => BulkMixedClass,
        _ => UixFormStyles.CheckboxClass,
    };

    /// <summary>
    /// A square icon card button: the framed card button (<see cref="CardButton"/>, <c>mods.cardbutton</c>: raised fill, border, radius
    /// sm at rest; primary border on hover; lighter fill pressed), so it sits beside the card's framed buttons and the row's "more"
    /// button (which draws through this class too) as a sibling. <paramref name="off"/>: the glyph in the muted text colour at rest (hover
    /// and press show the text colour, like the close recipe).
    /// </summary>
    public static UixStateStyles CardButtonIcon(UixTheme theme, bool off)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixStateStyles framed = CardButton(theme, warning: false);
        if (!off)
        {
            return framed;
        }
        return new UixStateStyles(framed.Normal with { TextColor = theme.Colors.TextMuted }, framed.Hover, framed.Active, framed.Disabled);
    }

    /// <summary>The slash of an "off" icon: danger text (lightened by <see cref="ToneTextLighten"/>), a 1 px halo in the background colour.</summary>
    public static UixStateStyles CardButtonIconSlash(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { TextColor = ToneText(theme, UixModsTone.Danger), BorderColor = c.Background, BorderWidth = 1f }
            .WithFill(UixColor.Transparent);
        return new UixStateStyles(v, v, v, v with { Opacity = UixFormStyles.DisabledMutedOpacity });
    }

    /// <summary>
    /// A mod card: the surface (2 % lighter at the top), border at 55 %, radius md, the text colour; hover lightens the border.
    /// </summary>
    public static UixStateStyles Card(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Md, TextColor = c.Text, BorderColor = c.Border.MultiplyAlpha(0.55f), BorderWidth = 1f }
            .WithGradient(c.Surface.Lighten(0.02f), c.Surface);
        UixVisual hover = normal with { BorderColor = c.Border.Lighten(0.12f) };
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = 0.6f });
    }

    /// <summary>The selected card: the card with a <see cref="SelectedRingWidth"/> primary ring at <see cref="SelectedRingAlpha"/>.</summary>
    public static UixStateStyles CardSelected(UixTheme theme)
    {
        UixStateStyles card = Card(theme);
        UixColor ring = theme.Colors.Primary.MultiplyAlpha(SelectedRingAlpha);
        UixVisual normal = card.Normal with { BorderColor = ring, BorderWidth = SelectedRingWidth };
        UixVisual hover = normal with { BorderColor = theme.Colors.Primary };
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = 0.6f });
    }

    /// <summary>
    /// A switched-off card: the card; its text colour carries <see cref="OffContentAlpha"/>, which is also the strength the content
    /// (icon, texts, buttons) is drawn at (the switch stays full strength).
    /// </summary>
    public static UixStateStyles CardOff(UixTheme theme)
    {
        UixStateStyles card = Card(theme);
        UixColor text = theme.Colors.Text.MultiplyAlpha(OffContentAlpha);
        return new UixStateStyles(card.Normal with { TextColor = text }, card.Hover with { TextColor = text }, card.Active with { TextColor = text },
            card.Disabled with { TextColor = text });
    }

    /// <summary>
    /// The veil drawn over a switched-off card's content half: the off card's lower fill stop at <c>1 - </c><see cref="OffContentAlpha"/>
    /// (0.45), the card radius (a style document restyles the veil by <see cref="CardDimClass"/>).
    /// </summary>
    public static UixStateStyles CardDim(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual card = CardOff(theme).Normal;
        return UixStateStyles.Uniform(new UixVisual { Radius = card.Radius }.WithFill(card.FillTo.WithAlpha(1f - OffContentAlpha)));
    }

    /// <summary>A card that failed to load or is blocked: <see cref="ErrorFillMix"/> danger in the surface, danger border at 45 %.</summary>
    public static UixStateStyles CardError(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor fill = c.Surface.Mix(c.Danger, ErrorFillMix);
        UixVisual normal = new UixVisual { Radius = theme.Radii.Md, TextColor = c.Danger.Lighten(0.3f), BorderColor = c.Danger.MultiplyAlpha(0.45f), BorderWidth = 1f }
            .WithFill(fill);
        UixVisual hover = normal with { BorderColor = c.Danger.MultiplyAlpha(0.7f) };
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = 0.6f });
    }

    /// <summary>
    /// The icon well: OPAQUE <see cref="VanillaIconBackground"/> (the brown vanilla's Mods screen shows under an icon, the same in every
    /// theme, so transparent icon pixels look as in the vanilla manager), border at 60 %, radius sm. A style document can override it.
    /// </summary>
    public static UixStateStyles CardIcon(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted, BorderColor = c.Border.MultiplyAlpha(0.6f), BorderWidth = 1f }
            .WithFill(UixColor.FromHex(VanillaIconBackground));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>The version picker trigger on a card: background at 45 %, border at 70 %, radius sm; hover / open: primary border.</summary>
    public static UixStateStyles CardVersion(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Text, BorderColor = c.Border.MultiplyAlpha(0.7f), BorderWidth = 1f }
            .WithFill(c.Background.MultiplyAlpha(0.45f));
        UixVisual hover = normal with { BorderColor = c.Primary };
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = 0.5f });
    }

    /// <summary>
    /// A card button (BetterMods' small raised button): the raised surface gradient, border, radius sm, text colour (warning: the
    /// warning colour lightened, warning border at 55 %); hover: primary border.
    /// </summary>
    public static UixStateStyles CardButton(UixTheme theme, bool warning)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual
        {
            Radius = theme.Radii.Sm,
            TextColor = warning ? c.Warning.Lighten(0.2f) : c.Text,
            BorderColor = warning ? c.Warning.MultiplyAlpha(0.55f) : c.Border,
            BorderWidth = 1f,
        }.WithGradient(c.SurfaceRaised.Lighten(0.02f), c.SurfaceRaised);
        UixVisual hover = normal with { BorderColor = warning ? c.Warning : c.Primary };
        UixVisual active = hover.WithFill(c.SurfaceRaised.Lighten(0.06f));
        return new UixStateStyles(normal, hover, active, CardButtonDisabled(theme).Normal);
    }

    /// <summary>A card button that cannot be pressed: no fill, muted text, border at 50 %, 70 % opacity (all states).</summary>
    public static UixStateStyles CardButtonDisabled(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted, BorderColor = c.Border.MultiplyAlpha(0.5f), BorderWidth = 1f, Opacity = 0.7f }
            .WithFill(UixColor.Transparent);
        return UixStateStyles.Uniform(v);
    }

    /// <summary>A profile tab (underline tab look): no fill, muted text; hover the raised surface at <see cref="HoverFillAlpha"/>.</summary>
    public static UixStateStyles ProfileTab(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted }.WithFill(UixColor.Transparent);
        UixVisual hover = normal.WithFill(c.SurfaceRaised.MultiplyAlpha(HoverFillAlpha)) with { TextColor = c.Text };
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = 0.5f });
    }

    /// <summary>The viewed profile tab: the text colour, its border colour (primary) draws the 2 px underline.</summary>
    public static UixStateStyles ProfileTabViewed(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Text, BorderColor = c.Primary, BorderWidth = 2f }.WithFill(UixColor.Transparent);
        return new UixStateStyles(v, v, v, v with { Opacity = 0.5f });
    }

    /// <summary>The active-profile dot on a tab: the success colour, a 2 px halo (border) of it at 25 %, fully round.</summary>
    public static UixStateStyles ProfileTabApplied(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Full, TextColor = c.Success, BorderColor = c.Success.MultiplyAlpha(0.25f), BorderWidth = 2f }
            .WithFill(c.Success);
        return UixStateStyles.Uniform(v);
    }

    /// <summary>The detail pane: a well (background at 35 %, border at 60 %, radius md), the text colour.</summary>
    public static UixStateStyles Detail(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Md, TextColor = c.Text, BorderColor = c.Border.MultiplyAlpha(0.6f), BorderWidth = 1f }
            .WithFill(c.Background.MultiplyAlpha(0.35f));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>Empty states (nothing selected, no filter match): muted text, nothing drawn.</summary>
    public static UixStateStyles Empty(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual { TextColor = theme.Colors.TextMuted }.WithFill(UixColor.Transparent));
    }

    /// <summary>A DB-only version row of the version drop-down: text at <see cref="RemoteVersionAlpha"/>, no fill.</summary>
    public static UixStateStyles VersionRemote(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Text.MultiplyAlpha(RemoteVersionAlpha) }.WithFill(UixColor.Transparent);
        return new UixStateStyles(normal, normal.WithFill(c.SurfaceRaised.MultiplyAlpha(HoverFillAlpha)), normal, normal with { Opacity = 0.5f });
    }

    /// <summary>The update status line: muted text (neutral tone); <see cref="ToneText"/> gives the success / warning tones.</summary>
    public static UixStateStyles UpdateStatus(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual { TextColor = theme.Colors.TextMuted }.WithFill(UixColor.Transparent));
    }

    /// <summary>
    /// A note / group label of the mod manager layout (the sidebar's "Profiles" label and the viewed-profile hint; playground
    /// <c>.uix-mods-note</c>): muted text, nothing drawn.
    /// </summary>
    public static UixStateStyles Note(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual { TextColor = theme.Colors.TextMuted }.WithFill(UixColor.Transparent));
    }

    /// <summary>Text colour of a status tone on the dark surfaces: success / warning / danger lightened by <see cref="ToneTextLighten"/>.</summary>
    public static UixColor ToneText(UixTheme theme, UixModsTone tone)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return tone switch
        {
            UixModsTone.Success => c.Success.Lighten(ToneTextLighten),
            UixModsTone.Warning => c.Warning.Lighten(ToneTextLighten),
            UixModsTone.Danger => c.Danger.Lighten(ToneTextLighten),
            _ => c.TextMuted,
        };
    }
}

/// <summary>Tone of a Mods screen text (update status, banners, card labels).</summary>
public enum UixModsTone
{
    Neutral,
    Success,
    Warning,
    Danger,
}
