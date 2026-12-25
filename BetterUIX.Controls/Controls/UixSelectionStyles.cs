using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>Fixed and token-derived geometry of menus, popups and chips (playground controls.css), unscaled pixels. Pure.</summary>
public static class UixMenuMetrics
{
    /// <summary>Popup / menu border (inside the box).</summary>
    public const float Border = 1f;

    /// <summary>Gap between menu rows (flex gap 1px).</summary>
    public const float RowGap = 1f;

    public const float IconSize = 16f;

    /// <summary>Popup min / max width (.uix-popover).</summary>
    public const float MinWidth = 180f;

    public const float MaxWidth = 340f;

    /// <summary>Popup list max height (.uix-listbox max-height); taller lists scroll.</summary>
    public const float PopupMaxHeight = 280f;

    /// <summary>Width of a scrolling list's scrollbar thumb (compact set, STYLE-GUIDE 10.4).</summary>
    public const float ScrollbarWidth = 4f;

    /// <summary>Gap between the thumb and the popup's inner border edge (was a literal 2; same as <c>UixScrollView.EdgeInset</c>).</summary>
    public const float ScrollbarInset = 2f;

    /// <summary>Static list menu width (.uix-menu--static).</summary>
    public const float StaticWidth = 260f;

    /// <summary>Multi-select chip: height 22, padding 0 4 0 8, remove button 16 with a 12px x.</summary>
    public const float ChipHeight = 22f;

    public const float ChipPaddingLeft = 8f;
    public const float ChipPaddingRight = 4f;
    public const float ChipGap = 4f;
    public const float ChipRemoveSize = 16f;
    public const float ChipRemoveIconSize = 12f;

    /// <summary>Stroke of the chip remove "x" (playground <c>stroke: 2.5</c>).</summary>
    public const double ChipRemoveStroke = 2.5;

    /// <summary>Multi-select field padding: 3px 8px 3px 4px.</summary>
    public const float MultiPaddingLeft = 4f;

    public const float MultiPaddingRight = 8f;

    /// <summary>Padding inside the box border (space-1).</summary>
    public static float Padding(UixTheme theme) => S(theme).Get(1);

    /// <summary>Border plus padding: where rows start.</summary>
    public static float Inset(UixTheme theme) => Border + Padding(theme);

    /// <summary>Item row min height (8 x base).</summary>
    public static float ItemHeight(UixTheme theme) => S(theme).Get(8);

    public static float ItemPaddingX(UixTheme theme) => S(theme).Get(2);

    /// <summary>Gap between icon, label, shortcut and check (space-2).</summary>
    public static float ItemGap(UixTheme theme) => S(theme).Get(2);

    /// <summary>Extra left padding of a shortcut / hint (space-4).</summary>
    public static float ShortcutPadding(UixTheme theme) => S(theme).Get(4);

    /// <summary>Vertical margin around a separator line (space-1).</summary>
    public static float SeparatorMargin(UixTheme theme) => S(theme).Get(1);

    public static float SeparatorHeight(UixTheme theme) => 1f + 2f * SeparatorMargin(theme);

    public static float HeaderPaddingTop(UixTheme theme) => S(theme).Get(1.5f);

    public static float HeaderPaddingBottom(UixTheme theme) => S(theme).Get(1);

    private static UixSpacing S(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Spacing;
    }
}

/// <summary>
/// Pure colours and visuals of the selection controls: popups / menus (raised-card gradient, elevation
/// 3, radius md), menu rows, chips and the generic "nav" element class.
/// </summary>
public static class UixSelectionStyles
{
    /// <summary>Generic class of the navigation / selection controls: text colour, disabled fades to 50%.</summary>
    public const string NavClass = "nav";

    /// <summary>Popup list / dropdown / context menu box (<see cref="Popover"/>), audit CL-01.</summary>
    public const string PopoverClass = "popover";

    /// <summary>Static list menu box (<see cref="StaticMenu"/>), audit CL-01.</summary>
    public const string MenuClass = "menu";

    /// <summary>Context-menu target area (<see cref="ContextArea"/>), audit CL-01.</summary>
    public const string ContextAreaClass = "menu.context";

    /// <summary>Elevation of floating layers (popups, dropdown and context menus).</summary>
    public const float PopoverElevation = 3f;

    /// <summary>Elevation of the static list menu.</summary>
    public const float StaticMenuElevation = 2f;

    public const float DisabledOpacity = 0.5f;

    /// <summary>
    /// How far the hover fill of a popup / drop-down row is mixed from the raised surface toward white (<see cref="ItemHighlight"/>). The
    /// lists lie on <see cref="RaisedSurface"/>, so the plain token would be invisible on them. Playground <c>LIST_ROW.itemHoverLighten</c>.
    /// </summary>
    public const float ItemHoverLighten = 0.15f;

    /// <summary>The "nav" class: uniform text colour, 50% when disabled.</summary>
    public static UixStateStyles Nav(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var normal = new UixVisual { TextColor = theme.Colors.Text };
        return UixStateStyles.Uniform(normal) with { Disabled = normal with { Opacity = DisabledOpacity } };
    }

    /// <summary>The raised-card surface (card-raised gradient, border): popups, menus, tab / segment thumbs.</summary>
    public static UixVisual RaisedSurface(UixTheme theme, float radius, float elevation)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return new UixVisual
        {
            TextColor = c.Text,
            BorderColor = c.Border,
            BorderWidth = UixMenuMetrics.Border,
            Radius = radius,
            Elevation = elevation,
        }.WithGradient(c.SurfaceRaised.Lighten(0.02f), c.SurfaceRaised);
    }

    /// <summary>A popup list / menu box (.uix-popover).</summary>
    public static UixVisual Popover(UixTheme theme) => RaisedSurface(theme, theme?.Radii.Md ?? 0f, PopoverElevation);

    /// <summary>The static list menu box (.uix-menu--static).</summary>
    public static UixVisual StaticMenu(UixTheme theme) => RaisedSurface(theme, theme?.Radii.Md ?? 0f, StaticMenuElevation);

    /// <summary>Style class of a menu / popup list row (<see cref="MenuItem"/>, <c>UixMenuPanel</c>), audit ST-01.</summary>
    public const string MenuItemClass = "menu.item";

    /// <summary>Style class of a danger menu row (<see cref="MenuItem"/> with danger), audit ST-01.</summary>
    public const string MenuItemDangerClass = "menu.item.danger";

    /// <summary>
    /// <c>menu.item</c> / <c>menu.item.danger</c>, a row of a popup list, dropdown or menu (the look <c>UixMenuPanel</c> always drew,
    /// now a class): no wash at rest; Hover (the pointer / keyboard highlight) <see cref="ItemHighlight"/>; pressed that wash darkened
    /// 20 % with the content 1 px down (<see cref="UixItemStates.Pressed"/>; the wash stays in place); label <see cref="ItemText"/>;
    /// radius sm; disabled rows fade to <see cref="DisabledOpacity"/> (label text, STYLE-GUIDE 4.4 OK; the muted shortcut fades only to
    /// <c>label.muted</c>'s Disabled opacity).
    /// </summary>
    public static UixStateStyles MenuItem(UixTheme theme, bool danger)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor wash = ItemHighlight(c, danger);
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = ItemText(c, danger) }.WithFill(wash.WithAlpha(0f));
        UixVisual hovered = normal.WithFill(wash);
        return new UixStateStyles(normal, hovered, UixItemStates.Pressed(hovered), normal with { Opacity = DisabledOpacity });
    }

    /// <summary>
    /// Row highlight (hover / keyboard active) of a row on a raised surface (popup, menu, drop-down list): the raised surface mixed
    /// <see cref="ItemHoverLighten"/> toward white; danger rows use danger at 18%.
    /// </summary>
    public static UixColor ItemHighlight(UixColorTokens c, bool danger)
    {
        ArgumentNullException.ThrowIfNull(c);
        return danger ? c.Danger.WithAlpha(c.Danger.A * 0.18f) : c.SurfaceRaised.Lighten(ItemHoverLighten);
    }

    /// <summary>Row label colour: text; danger rows use danger mixed 15% towards white.</summary>
    public static UixColor ItemText(UixColorTokens c, bool danger)
    {
        ArgumentNullException.ThrowIfNull(c);
        return danger ? c.Danger.Mix(UixColor.White, 0.15f) : c.Text;
    }

    /// <summary>Row icon colour: muted; danger rows inherit the danger text colour.</summary>
    public static UixColor ItemIcon(UixColorTokens c, bool danger)
    {
        ArgumentNullException.ThrowIfNull(c);
        return danger ? ItemText(c, true) : c.TextMuted;
    }

    /// <summary>Chip remove button fill on hover: text at 15%.</summary>
    public static UixColor ChipRemoveHover(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Text.WithAlpha(c.Text.A * 0.15f);
    }

    /// <summary>Chip body: raised surface with a hairline border, fully rounded.</summary>
    public static UixVisual Chip(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new UixVisual
        {
            TextColor = theme.Colors.Text,
            BorderColor = theme.Colors.Border,
            BorderWidth = 1f,
            Radius = theme.Radii.Full,
        }.WithFill(theme.Colors.SurfaceRaised);
    }

    /// <summary>Context-menu target area: dashed in the playground, a faint raised wash with a solid hairline here.</summary>
    public static UixVisual ContextArea(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return new UixVisual
        {
            TextColor = c.TextMuted,
            BorderColor = c.Border,
            BorderWidth = 1f,
            Radius = theme.Radii.Md,
        }.WithFill(c.SurfaceRaised.WithAlpha(c.SurfaceRaised.A * 0.15f));
    }
    /// <summary>The popup box as drawn: <see cref="PopoverClass"/> (Normal; style documents apply).</summary>
    public static UixVisual ResolvedPopover(UixTheme theme) => UixStyleRegistry.Resolve(PopoverClass, theme).Normal;

    /// <summary>The static menu box as drawn: <see cref="MenuClass"/> (Normal).</summary>
    public static UixVisual ResolvedStaticMenu(UixTheme theme) => UixStyleRegistry.Resolve(MenuClass, theme).Normal;

    /// <summary>The context-menu target area as drawn: <see cref="ContextAreaClass"/> (Normal).</summary>
    public static UixVisual ResolvedContextArea(UixTheme theme) => UixStyleRegistry.Resolve(ContextAreaClass, theme).Normal;

    /// <summary>A multi-select chip body as drawn: the registered <c>chip</c> class (Normal), shared with <see cref="UixFeedbackStyles.Chip(UixTheme, bool)"/>.</summary>
    public static UixVisual ResolvedChip(UixTheme theme) => UixStyleRegistry.Resolve(UixFeedbackStyles.ChipClass, theme).Normal;
}

/// <summary>Tab list look (playground .uix-tabs variants).</summary>
public enum UixTabsVariant
{
    /// <summary>Horizontal tabs on a hairline with a sliding 2px primary underline.</summary>
    Underline,

    /// <summary>Segmented-style track with a sliding raised thumb.</summary>
    Pill,

    /// <summary>A column of tabs, selected one filled, with a sliding 2px rail indicator at the right.</summary>
    Vertical,
}

/// <summary>Pure geometry and colours of tabs, segmented control, accordion, pagination and stepper (unscaled px).</summary>
public static class UixNavigationStyles
{
    /// <summary>Pill tabs / segmented control track box (<see cref="Track"/>), audit CL-01.</summary>
    public const string TabsTrackClass = "tabs.track";

    /// <summary>Pill tabs / segmented control sliding thumb (<see cref="Thumb"/>), audit CL-01.</summary>
    public const string TabsThumbClass = "tabs.thumb";

    /// <summary>Underline tabs' sliding underline and vertical tabs' rail indicator: the class's fill colour (primary), audit CL-01.</summary>
    public const string TabsIndicatorClass = "tabs.indicator";

    /// <summary>Default <c>tabs.indicator</c>: fill primary.</summary>
    public static UixStateStyles IndicatorStyles(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual().WithFill(theme.Colors.Primary));
    }

    /// <summary>The track as drawn: <see cref="TabsTrackClass"/> (Normal; style documents apply).</summary>
    public static UixVisual ResolvedTrack(UixTheme theme) => UixStyleRegistry.Resolve(TabsTrackClass, theme).Normal;

    /// <summary>The thumb as drawn: <see cref="TabsThumbClass"/> (Normal).</summary>
    public static UixVisual ResolvedThumb(UixTheme theme) => UixStyleRegistry.Resolve(TabsThumbClass, theme).Normal;

    /// <summary>The indicator colour as drawn: <see cref="TabsIndicatorClass"/> fill.</summary>
    public static UixColor IndicatorColor(UixTheme theme) => UixFeedbackStyles.FillOf(TabsIndicatorClass, theme);

    /// <summary>Underline / rail indicator thickness.</summary>
    public const float IndicatorThickness = 2f;

    /// <summary>Pill track and segmented control: padding inside the 1px border.</summary>
    public const float TrackPadding = 3f;

    public const float TrackBorder = 1f;

    /// <summary>Where segments / pill tabs start: border plus padding.</summary>
    public const float TrackInset = TrackBorder + TrackPadding;

    /// <summary>Count badge: min width 20, padding 0 6, height 18.</summary>
    public const float CountMinWidth = 20f;

    public const float CountPaddingX = 6f;
    public const float CountHeight = 18f;

    public const float IconSize = 16f;

    /// <summary>Stepper dot (30, border 2), the current step's 4px halo, connector 2px, 22px from the dot centres.</summary>
    public const float StepDotSize = 30f;

    public const float StepDotBorder = 2f;
    public const float StepHalo = 4f;
    public const float StepConnector = 2f;
    public const float StepConnectorInset = 22f;

    /// <summary>The stepper sub-label sits 6px closer to the label (margin-top -6px).</summary>
    public const float StepSubPull = 6f;

    public static float TabHeight(UixTabsVariant variant, UixTheme theme) => variant switch
    {
        UixTabsVariant.Pill => S(theme).Get(8),
        UixTabsVariant.Vertical => S(theme).Get(9),
        _ => S(theme).Get(10),
    };

    public static float TabPaddingX(UixTheme theme) => S(theme).Get(3);

    /// <summary>Gap between tabs: space-1 horizontal, 0 in the pill track, 2px vertical.</summary>
    public static float TabGap(UixTabsVariant variant, UixTheme theme) => variant switch
    {
        UixTabsVariant.Pill => 0f,
        UixTabsVariant.Vertical => 2f,
        _ => S(theme).Get(1),
    };

    /// <summary>Gap between icon, label and count inside a tab (space-2).</summary>
    public static float TabContentGap(UixTheme theme) => S(theme).Get(2);

    /// <summary>Right padding of the vertical list before its border (space-2).</summary>
    public static float VerticalListPaddingRight(UixTheme theme) => S(theme).Get(2);

    /// <summary>Tab corner radius: sm top corners (underline), md otherwise.</summary>
    public static float TabRadius(UixTabsVariant variant, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return variant == UixTabsVariant.Underline ? theme.Radii.Sm : theme.Radii.Md;
    }

    /// <summary>Hovered tab / accordion header fill: raised surface at 50%.</summary>
    public static UixColor HoverFill(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.SurfaceRaised.WithAlpha(c.SurfaceRaised.A * 0.5f);
    }

    /// <summary>
    /// Style class of an item of a vertical tab list / nav list (<see cref="UixNavList"/>, vertical <see cref="UixTabs"/>, the mod
    /// manager's profile list): Normal = at rest, Hover = hovered. Generic, not tied to one window.
    /// </summary>
    public const string ItemClass = "nav.item";

    /// <summary>Style class of the SELECTED item of a vertical tab list / nav list (resolves TODO-0178's vertical tabs entry).</summary>
    public const string ItemSelectedClass = "nav.item.selected";

    /// <summary>
    /// A vertical list item: no fill and muted text at rest; hover fills it with <see cref="HoverFill"/> and brings the text to the
    /// text colour; pressed (ST-01) darkens that fill 20 % and moves 1 px down (<see cref="UixItemStates.Pressed"/>); disabled keeps
    /// the muted text at <see cref="UixFormStyles.DisabledMutedOpacity"/> (CO-04); radius md. (The look vertical <see cref="UixTabs"/>
    /// always drew; now overridable by name.)
    /// </summary>
    public static UixStateStyles Item(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor hover = HoverFill(c);
        UixVisual normal = new UixVisual { Radius = theme.Radii.Md, TextColor = c.TextMuted }.WithFill(hover.WithAlpha(0f));
        UixVisual hovered = normal.WithFill(hover) with { TextColor = c.Text };
        return new UixStateStyles(normal, hovered, UixItemStates.Pressed(hovered), normal with { Opacity = UixFormStyles.DisabledMutedOpacity });
    }

    /// <summary>
    /// The selected vertical list item: the raised surface, the text colour, radius md (hover keeps it; pressed darkens it 20 % and
    /// moves 1 px down, ST-01).
    /// </summary>
    public static UixStateStyles ItemSelected(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Md, TextColor = c.Text }.WithFill(c.SurfaceRaised);
        return new UixStateStyles(normal, normal, UixItemStates.Pressed(normal), normal with { Opacity = UixSelectionStyles.DisabledOpacity });
    }

    /// <summary>
    /// Style class of a group heading in a vertical nav list (<see cref="UixTabItem.Heading"/>, e.g. "Mods" in the settings window's page
    /// list): text only (<see cref="UixVisual.TextColor"/>, <see cref="UixVisual.Opacity"/>), no fill, never interactive.
    /// </summary>
    public const string HeadingClass = "nav.heading";

    /// <summary>
    /// Style class of a nav list's overflow arrows (<see cref="UixNavScrollArrow"/>, above and below a list that does not fit): fill =
    /// the button wash, <see cref="UixVisual.TextColor"/> = the chevron.
    /// </summary>
    public const string ScrollArrowClass = "nav.scroll";

    /// <summary>A heading's text sits this far above the bottom of its slot (unscaled), so it reads as the title of the items below.</summary>
    public const float HeadingBottomInset = 4f;

    /// <summary>
    /// <c>nav.heading</c>: muted text, no fill, uniform (Hover / Active = Normal: it is never interactive); disabled at
    /// <see cref="UixFormStyles.DisabledMutedOpacity"/>.
    /// </summary>
    public static UixStateStyles Heading(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual normal = new UixVisual { TextColor = theme.Colors.TextMuted }.WithFill(UixColor.Transparent);
        return new UixStateStyles(normal, normal, normal, normal with { Opacity = UixFormStyles.DisabledMutedOpacity });
    }

    /// <summary>
    /// <c>nav.scroll</c>: an overflow arrow. No fill and a muted chevron at rest; hover <see cref="HoverFill"/> and the text colour;
    /// pressed that fill darkened 20 % and the chevron 1 px down (<see cref="UixItemStates.Pressed"/>); disabled (at the list's end) the
    /// muted chevron at <see cref="UixSelectionStyles.DisabledOpacity"/>; radius md.
    /// </summary>
    public static UixStateStyles ScrollArrow(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor hover = HoverFill(c);
        UixVisual normal = new UixVisual { Radius = theme.Radii.Md, TextColor = c.TextMuted }.WithFill(hover.WithAlpha(0f));
        UixVisual hovered = normal.WithFill(hover) with { TextColor = c.Text };
        return new UixStateStyles(normal, hovered, UixItemStates.Pressed(hovered), normal with { Opacity = UixSelectionStyles.DisabledOpacity });
    }

    /// <summary>
    /// Style class of a horizontal tab strip's overflow arrows (<see cref="UixTabs"/>: left and right of tabs that do not fit, pure
    /// <see cref="UixTabOverflow"/>): fill = the arrow wash, <see cref="UixVisual.TextColor"/> = the chevron, Disabled = at that end.
    /// </summary>
    public const string TabScrollArrowClass = "tabs.scroll";

    /// <summary>
    /// <c>tabs.scroll</c>: a tab strip overflow arrow, by default the look of <c>nav.scroll</c> (<see cref="ScrollArrow"/>): no fill and a
    /// muted chevron at rest; hover <see cref="HoverFill"/> and the text colour; pressed that fill darkened 20 % and the chevron 1 px down;
    /// disabled (the strip is scrolled to that end) the muted chevron at <see cref="UixSelectionStyles.DisabledOpacity"/>; radius md. Its
    /// own class so a style document can restyle the strip arrows apart from the nav list arrows.
    /// </summary>
    public static UixStateStyles TabScrollArrow(UixTheme theme) => ScrollArrow(theme);

    /// <summary>Style class of an underline tab (<see cref="TabItem"/>), audit ST-01.</summary>
    public const string TabItemClass = "tabs.item";

    /// <summary>Style class of a pill tab / segmented control segment (<see cref="Segment"/>), audit ST-01.</summary>
    public const string SegmentClass = "tabs.segment";

    /// <summary>Style class of an accordion header (<see cref="AccordionHeader"/>), audit ST-01.</summary>
    public const string AccordionHeaderClass = "accordion.header";

    /// <summary>
    /// <c>tabs.item</c>, an underline tab (the look <see cref="UixTabs"/> always drew, now a class): no fill and muted text at rest;
    /// hover <see cref="HoverFill"/> (sm top corners) and the text colour; pressed that fill darkened 20 % and 1 px down; disabled the
    /// muted text at <see cref="UixFormStyles.DisabledMutedOpacity"/>. The selected tab's text blends to the Hover text colour.
    /// </summary>
    public static UixStateStyles TabItem(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor hover = HoverFill(c);
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = c.TextMuted }.WithFill(hover.WithAlpha(0f));
        UixVisual hovered = normal.WithFill(hover) with { TextColor = c.Text };
        return new UixStateStyles(normal, hovered, UixItemStates.Pressed(hovered), normal with { Opacity = UixFormStyles.DisabledMutedOpacity });
    }

    /// <summary>
    /// <c>tabs.segment</c>, a pill tab or segmented control segment over the sliding thumb: no fill, muted text at rest; hover only
    /// brings the text to the text colour (no fill: the thumb marks the selection); pressed adds the pressed wash
    /// (<see cref="HoverFill"/> darkened 20 %) and moves the label 1 px down; disabled the muted text at
    /// <see cref="UixFormStyles.DisabledMutedOpacity"/>; radius md.
    /// </summary>
    public static UixStateStyles Segment(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor wash = HoverFill(c);
        UixVisual normal = new UixVisual { Radius = theme.Radii.Md, TextColor = c.TextMuted }.WithFill(wash.WithAlpha(0f));
        UixVisual hovered = normal with { TextColor = c.Text };
        UixVisual pressed = UixItemStates.Pressed(hovered.WithFill(wash));
        return new UixStateStyles(normal, hovered, pressed, normal with { Opacity = UixFormStyles.DisabledMutedOpacity });
    }

    /// <summary>
    /// <c>accordion.header</c>: no fill at rest, hover <see cref="HoverFill"/>, pressed that fill darkened 20 % with the title and
    /// chevron 1 px down (the fill stays in the box: the box clips its rows); disabled 50 %. Fill and offset only: the titles keep the
    /// element's <c>nav</c> text colour (CL-04).
    /// </summary>
    public static UixStateStyles AccordionHeader(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor hover = HoverFill(c);
        UixVisual normal = new UixVisual { Radius = theme.Radii.Md, TextColor = c.Text }.WithFill(hover.WithAlpha(0f));
        UixVisual hovered = normal.WithFill(hover);
        return new UixStateStyles(normal, hovered, UixItemStates.Pressed(hovered), normal with { Opacity = UixSelectionStyles.DisabledOpacity });
    }

    /// <summary>Pill track / segmented track fill: background at 70%.</summary>
    public static UixColor TrackFill(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Background.WithAlpha(c.Background.A * 0.7f);
    }

    /// <summary>Pill track / segmented track border: border at 70%.</summary>
    public static UixColor TrackBorderColor(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Border.WithAlpha(c.Border.A * 0.7f);
    }

    /// <summary>Track radius: md + the 3px padding, so the thumb's md corners stay concentric.</summary>
    public static float TrackRadius(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Radii.Md + TrackPadding;
    }

    /// <summary>The track box of the pill tabs / segmented control.</summary>
    public static UixVisual Track(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new UixVisual
        {
            BorderColor = TrackBorderColor(theme.Colors),
            BorderWidth = TrackBorder,
            Radius = TrackRadius(theme),
        }.WithFill(TrackFill(theme.Colors));
    }

    /// <summary>The sliding thumb of the pill tabs / segmented control (raised card, elevation 1).</summary>
    public static UixVisual Thumb(UixTheme theme) => UixSelectionStyles.RaisedSurface(theme, theme?.Radii.Md ?? 0f, 1f);

    /// <summary>Segment height (7 x base) and horizontal padding (space-3).</summary>
    public static float SegmentHeight(UixTheme theme) => S(theme).Get(7);

    public static float SegmentPaddingX(UixTheme theme) => S(theme).Get(3);

    /// <summary>Accordion header padding: space-3 vertical, space-4 horizontal; content: 0 space-4 space-4.</summary>
    public static float AccordionPaddingY(UixTheme theme) => S(theme).Get(3);

    public static float AccordionPaddingX(UixTheme theme) => S(theme).Get(4);

    /// <summary>Pagination: sm icon buttons (7 x base), ellipsis slot (9 x base), gap space-1.</summary>
    public static float PageButtonSize(UixTheme theme) => S(theme).Get(7);

    public static float PageEllipsisWidth(UixTheme theme) => S(theme).Get(9);

    public static float PageGap(UixTheme theme) => S(theme).Get(1);

    /// <summary>The current page: outline look with a focus-ring border and a 14% primary wash.</summary>
    public static UixStateStyles CurrentPage(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixStateStyles outline = UixButtonStyles.For(UixButtonVariant.Outline, theme);
        UixColorTokens c = theme.Colors;
        UixColor wash = c.Primary.WithAlpha(c.Primary.A * 0.14f);
        return new UixStateStyles(
            outline.Normal.WithFill(wash) with { BorderColor = c.FocusRing },
            outline.Hover with { BorderColor = c.FocusRing },
            outline.Active,
            outline.Disabled);
    }

    /// <summary>Gap between the stepper dot and its label (space-2).</summary>
    public static float StepGap(UixTheme theme) => S(theme).Get(2);

    /// <summary>Halo around the current step's dot: primary at 25%.</summary>
    public static UixColor StepHaloColor(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Primary.WithAlpha(c.Primary.A * 0.25f);
    }

    private static UixSpacing S(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Spacing;
    }
}
