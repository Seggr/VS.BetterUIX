using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Style classes of the main menu Worlds window (main menu round 2, FEAT-0061, <see cref="UixVanillaUiConfig.ReplaceMainMenuWorlds"/>):
/// <c>worlds.list</c> (list well), <c>worlds.row</c> / <c>worlds.row.selected</c> / <c>worlds.row.error</c> (the one row of every list;
/// the text colour tints the icon glyph), <c>worlds.row.icon</c> (playstyle glyph / server monogram well), <c>worlds.tooltip</c> (the
/// singleplayer hover text panel), <c>worlds.empty</c> (empty-state icon circle; muted text) and <c>worlds.scrim</c> (modal backdrop).
/// Alphas are the playground's <c>WORLDS_STYLE</c> block (theme tokens mixed toward transparent). Registered by
/// <see cref="UixStyleRegistry"/> through <see cref="RegisterBuiltIns"/>, so a <c>betteruix-styles</c> document can restyle them.
/// </summary>
public static class UixWorldsStyles
{
    public const string ListClass = "worlds.list";
    public const string RowClass = "worlds.row";
    public const string RowSelectedClass = "worlds.row.selected";
    public const string RowErrorClass = "worlds.row.error";
    public const string RowIconClass = "worlds.row.icon";
    public const string TooltipClass = "worlds.tooltip";
    public const string EmptyClass = "worlds.empty";
    public const string ScrimClass = "worlds.scrim";

    /// <summary>Count pill on the Worlds window's Singleplayer / Multiplayer tabs (audit CL-03, wave 3).</summary>
    public const string TabCountClass = "worlds.tab.count";

    /// <summary>Error line of a Worlds modal (text colour; the x-circle glyph takes it too), audit CL-03, wave 3.</summary>
    public const string ModalErrorClass = "worlds.modal.error";

    /// <summary>Raised surface alpha of the tab count pill.</summary>
    public const float TabCountFillAlpha = 0.8f;

    /// <summary>White mixed into danger for the modal error text (playground <c>color-mix(danger 85%, white)</c>).</summary>
    public const float ModalErrorLighten = 0.15f;

    /// <summary>Raised surface alpha of the list well.</summary>
    public const float ListFillAlpha = 0.55f;

    /// <summary>Border alpha of the list well (also the detail panel's hairline in the mock).</summary>
    public const float ListBorderAlpha = 0.7f;

    /// <summary>Raised surface alpha of a row at rest / hovered / pressed.</summary>
    public const float RowFillAlpha = 0.3f;

    public const float RowHoverFillAlpha = 0.6f;
    public const float RowPressedFillAlpha = 0.85f;

    /// <summary>Primary alpha of the selected row's fill and border.</summary>
    public const float SelectedFillAlpha = 0.18f;

    public const float SelectedBorderAlpha = 0.5f;

    /// <summary>Danger alpha of an error row's fill and border.</summary>
    public const float ErrorFillAlpha = 0.1f;

    public const float ErrorBorderAlpha = 0.4f;

    /// <summary>Alpha of the icon well (raised surface mixed <see cref="IconPrimaryMix"/> toward the primary) and the empty-state circle.</summary>
    public const float IconFillAlpha = 0.6f;

    public const float IconPrimaryMix = 0.25f;

    /// <summary>Raised surface alpha of the hover text panel.</summary>
    public const float TooltipFillAlpha = 0.97f;

    /// <summary>Alpha of dimmed text (vanilla's <c>&lt;font opacity="0.6"&gt;</c> labels, the file line).</summary>
    public const float DimTextAlpha = 0.6f;

    /// <summary>Background alpha of the modal scrim.</summary>
    public const float ScrimAlpha = 0.55f;

    /// <summary>Registers this feature's built-in classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(ListClass, List);
        UixStyleRegistry.Register(RowClass, Row);
        UixStyleRegistry.Register(RowSelectedClass, RowSelected);
        UixStyleRegistry.Register(RowErrorClass, RowError);
        UixStyleRegistry.Register(RowIconClass, RowIcon);
        UixStyleRegistry.Register(TooltipClass, Tooltip);
        UixStyleRegistry.Register(EmptyClass, Empty);
        UixStyleRegistry.Register(ScrimClass, Scrim);
        UixStyleRegistry.Register(TabCountClass, TabCount);
        UixStyleRegistry.Register(ModalErrorClass, ModalError);
        // The window's sub-screens (Modify World, Customize Playstyle, Create New World): worldedit.*.
        UixWorldEditStyles.RegisterBuiltIns();
    }

    /// <summary>List well: raised surface at <see cref="ListFillAlpha"/>, hairline border at <see cref="ListBorderAlpha"/>, radius md.</summary>
    public static UixStateStyles List(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Md, TextColor = c.Text, BorderColor = c.Border.MultiplyAlpha(ListBorderAlpha), BorderWidth = 1f }
            .WithFill(c.SurfaceRaised.MultiplyAlpha(ListFillAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>
    /// Row: raised surface at <see cref="RowFillAlpha"/> (hover <see cref="RowHoverFillAlpha"/>, pressed <see cref="RowPressedFillAlpha"/>),
    /// a transparent 1 px border, radius sm; the text colour is the muted icon glyph colour.
    /// </summary>
    public static UixStateStyles Row(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted, BorderColor = UixColor.Transparent, BorderWidth = 1f }
            .WithFill(c.SurfaceRaised.MultiplyAlpha(RowFillAlpha));
        return new UixStateStyles(
            normal,
            normal.WithFill(c.SurfaceRaised.MultiplyAlpha(RowHoverFillAlpha)),
            normal.WithFill(c.SurfaceRaised.MultiplyAlpha(RowPressedFillAlpha)),
            normal with { Opacity = 0.5f });
    }

    /// <summary>Selected row: primary at <see cref="SelectedFillAlpha"/> with a primary border at <see cref="SelectedBorderAlpha"/>; primary glyph.</summary>
    public static UixStateStyles RowSelected(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Primary, BorderColor = c.Primary.MultiplyAlpha(SelectedBorderAlpha), BorderWidth = 1f }
            .WithFill(c.Primary.MultiplyAlpha(SelectedFillAlpha));
        UixVisual hover = normal.WithFill(c.Primary.MultiplyAlpha(Math.Min(1f, SelectedFillAlpha * 1.4f)));
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = 0.5f });
    }

    /// <summary>Error row (corrupt / in use / incompatible save, master server down): danger at <see cref="ErrorFillAlpha"/> / <see cref="ErrorBorderAlpha"/>; danger glyph.</summary>
    public static UixStateStyles RowError(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Danger, BorderColor = c.Danger.MultiplyAlpha(ErrorBorderAlpha), BorderWidth = 1f }
            .WithFill(c.Danger.MultiplyAlpha(ErrorFillAlpha));
        UixVisual hover = normal.WithFill(c.Danger.MultiplyAlpha(Math.Min(1f, ErrorFillAlpha * 1.6f)));
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = 0.5f });
    }

    /// <summary>Icon well: the raised surface mixed <see cref="IconPrimaryMix"/> toward the primary, at <see cref="IconFillAlpha"/>, radius sm; heading-weight monogram in the muted text colour.</summary>
    public static UixStateStyles RowIcon(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted }
            .WithFill(c.SurfaceRaised.Mix(c.Primary, IconPrimaryMix).MultiplyAlpha(IconFillAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>Hover text panel: raised surface at <see cref="TooltipFillAlpha"/>, border, radius sm, elevation 3, the text colour.</summary>
    public static UixStateStyles Tooltip(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.Text, BorderColor = c.Border, BorderWidth = 1f, Elevation = 3f }
            .WithFill(c.SurfaceRaised.MultiplyAlpha(TooltipFillAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>Empty state: the icon circle (raised surface at <see cref="IconFillAlpha"/>, round) and the muted body text colour.</summary>
    public static UixStateStyles Empty(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = UixWorldsListLayout.EmptyIconSize * 0.5f, TextColor = c.TextMuted }
            .WithFill(c.SurfaceRaised.MultiplyAlpha(IconFillAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>Modal scrim: the theme background at <see cref="ScrimAlpha"/> over the window below its title bar (bottom corners radius lg).</summary>
    public static UixStateStyles Scrim(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual v = new UixVisual { Radius = 0f, TextColor = theme.Colors.Text }.WithFill(theme.Colors.Background.MultiplyAlpha(ScrimAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>Tab count pill: raised surface at <see cref="TabCountFillAlpha"/>, fully round, muted text.</summary>
    public static UixStateStyles TabCount(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { Radius = theme.Radii.Full, TextColor = c.TextMuted }.WithFill(c.SurfaceRaised.MultiplyAlpha(TabCountFillAlpha));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>Modal error line: no fill, text = danger mixed <see cref="ModalErrorLighten"/> toward white.</summary>
    public static UixStateStyles ModalError(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual { TextColor = theme.Colors.Danger.Mix(UixColor.White, ModalErrorLighten) });
    }
}
