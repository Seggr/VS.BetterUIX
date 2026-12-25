using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Style class of the world map's layer sidebar rows (the header and the layer rows), registered in <see cref="UixStyleRegistry"/> so a
/// style document can restyle them. The panel under them is see-through (<see cref="UixMapSidebarLayout.PanelOpacity"/>), so the hover is a
/// white wash and not the opaque fill of the popup rows (<see cref="UixSelectionStyles.ItemHighlight"/>): over a light map the panel gets
/// lighter and an opaque fill would vanish on it. On an opaque panel both give the same colour. The check boxes keep the
/// <c>checkbox</c> / <c>checkbox.checked</c> classes. Playground: <c>.uix-iface-sidebar__header</c> / <c>__row</c>.
/// </summary>
public static class UixMapSidebarStyles
{
    /// <summary>A sidebar row: the header and every layer row.</summary>
    public const string RowClass = "map.sidebar.row";

    /// <summary>Every class of this file, in registration order.</summary>
    public static readonly string[] AllClasses = { RowClass };

    /// <summary>Registers the classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns() => UixStyleRegistry.Register(RowClass, Row);

    /// <summary>
    /// A sidebar row: no fill and muted text at rest, radius sm; Hover = white at <see cref="UixSelectionStyles.ItemHoverLighten"/> alpha
    /// with the text colour. Active = Hover on purpose (documented exception, STYLE-GUIDE 10.1): a press switches the layer at once and
    /// the row's check box shows the pressed look. A style document can give the layer rows an Active look, with two limits: the header has
    /// no pressed state (it is always drawn with press 0), and an Active <c>offset-y</c> moves only the row's fill, not its check box and
    /// text. Disabled fades to <see cref="UixFormStyles.DisabledMutedOpacity"/> (muted text; the
    /// sidebar has no disabled rows).
    /// </summary>
    public static UixStateStyles Row(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor wash = UixColor.White.WithAlpha(UixSelectionStyles.ItemHoverLighten);
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted }.WithFill(wash.WithAlpha(0f));
        UixVisual hover = normal.WithFill(wash) with { TextColor = c.Text };
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = UixFormStyles.DisabledMutedOpacity });
    }

    /// <summary>
    /// The look of one row while its hover and press animations run (<see cref="UixItemStates.Blend"/>; both 0..1, clamped). A layer that
    /// is <paramref name="on"/> starts from <paramref name="onText"/> (the theme's text colour) instead of the class's muted text; the
    /// header and layers that are off start from the class.
    /// </summary>
    public static UixVisual Blend(UixStateStyles row, UixColor onText, bool on, float hover, float pressed)
    {
        UixVisual look = UixItemStates.Blend(row, hover, pressed);
        return on
            ? look with { TextColor = UixColor.Lerp(UixColor.Lerp(onText, row.Hover.TextColor, hover), row.Active.TextColor, pressed) }
            : look;
    }
}
