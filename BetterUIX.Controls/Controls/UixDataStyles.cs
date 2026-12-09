using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>Unscaled sizes of the data controls (playground <c>.uix-list</c>, <c>.uix-config</c>, <c>.uix-table</c>, pickers).</summary>
public static class UixDataMetrics
{
    /// <summary>Container border (lists, config list, table, icon grid).</summary>
    public const float Border = 1f;

    // List (.uix-list)
    public const float AvatarSize = 36f;
    public const float AvatarIconSize = 18f;

    /// <summary>Selected row accent (CSS <c>box-shadow: inset 3px 0 0 primary</c>).</summary>
    public const float SelectedBarWidth = 3f;

    // Config list (.uix-config)
    public const float ControlColumnMin = 180f;
    public const float ControlColumnMax = 240f;

    /// <summary>Minimum label column kept before the control column shrinks (layout choice; CSS uses 1fr).</summary>
    public const float LabelColumnMin = 200f;

    // Table (.uix-table)
    public const float HeaderHeight = 36f;
    public const float SortIconSize = 14f;
    public const float SortIconGap = 4f;
    public const float ProgressCellHeight = 6f;
    public const float ProgressCellMinWidth = 90f;

    // Colour picker (.uix-colorpicker)
    public const float PickerWidth = 260f;
    public const float PickerAreaHeight = 160f;
    public const float PickerBarHeight = 14f;
    public const float PickerHandleSize = 16f;
    public const float PickerHandleBorder = 2f;

    /// <summary>Dark ring just outside a picker handle's white border.</summary>
    public const float PickerHandleRing = 1f;
    public const float PickerPreviewSize = 36f;

    /// <summary>Gap between the preview and the hex input (spacing step 2 at the default base).</summary>
    public const float PickerRowGap = 8f;

    public const float SwatchSize = 22f;
    public const float SwatchGap = 6f;
    public const float SwatchHoverScale = 1.12f;

    /// <summary>The pressed swatch (aria-pressed): a text-coloured outline <see cref="SwatchPressedWidth"/> wide, this far outside the swatch.</summary>
    public const float SwatchPressedGap = 1f;

    public const float SwatchPressedWidth = 2f;

    /// <summary>Checkerboard cell behind translucent colours (CSS 10px pattern = 5px cells).</summary>
    public const float CheckerCell = 5f;

    // Icon picker (.uix-iconpick)
    public const float IconCellMin = 44f;
    public const float IconSize = 20f;
    public const float IconPickerMaxWidth = 420f;
    public const float SelectedIconSize = 18f;

    private static UixSpacing S(UixTheme theme) => (theme ?? throw new ArgumentNullException(nameof(theme))).Spacing;

    /// <summary>List container padding (spacing 1).</summary>
    public static float ListPadding(UixTheme theme) => S(theme).Get(1);

    /// <summary>List row padding: spacing 2 vertical, spacing 3 horizontal; spacing 3 between the parts.</summary>
    public static float ItemPaddingY(UixTheme theme) => S(theme).Get(2);

    public static float ItemPaddingX(UixTheme theme) => S(theme).Get(3);

    public static float ItemGap(UixTheme theme) => S(theme).Get(3);

    /// <summary>Config section header padding: spacing 3 top, spacing 1 bottom, spacing 4 horizontal.</summary>
    public static (float Top, float Bottom) SectionPadding(UixTheme theme) => (S(theme).Get(3), S(theme).Get(1));

    /// <summary>Config row padding: spacing 3 vertical, spacing 4 horizontal; spacing 4 between label and control.</summary>
    public static float RowPaddingY(UixTheme theme) => S(theme).Get(3);

    public static float RowPaddingX(UixTheme theme) => S(theme).Get(4);

    public static float RowGap(UixTheme theme) => S(theme).Get(4);

    /// <summary>Table cell padding: spacing 2 vertical, spacing 3 horizontal.</summary>
    public static float CellPaddingY(UixTheme theme) => S(theme).Get(2);

    public static float CellPaddingX(UixTheme theme) => S(theme).Get(3);

    /// <summary>Gap between the colour picker's parts (spacing 3).</summary>
    public static float PickerGap(UixTheme theme) => S(theme).Get(3);

    /// <summary>Icon grid padding and gap (spacing 1); spacing 3 between the picker's parts.</summary>
    public static float IconGridPadding(UixTheme theme) => S(theme).Get(1);

    public static float IconGridGap(UixTheme theme) => S(theme).Get(1);

    public static float IconPickerGap(UixTheme theme) => S(theme).Get(3);
}

/// <summary>Colours and visuals of the data controls, derived from theme tokens.</summary>
public static class UixDataStyles
{
    private static UixColor Fade(UixColor c, float amount) => UixFeedbackStyles.Fade(c, amount);

    /// <summary>List / config / icon grid well: background at 45%, hairline border, radius md.</summary>
    public static UixVisual Well(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return new UixVisual
        {
            TextColor = c.Text,
            BorderColor = c.Border,
            BorderWidth = UixDataMetrics.Border,
            Radius = theme.Radii.Md,
        }.WithFill(Fade(c.Background, 0.45f));
    }

    /// <summary>Hovered list row: raised surface at 70%.</summary>
    public static UixColor ItemHover(UixColorTokens c) => Fade((c ?? throw new ArgumentNullException(nameof(c))).SurfaceRaised, 0.7f);

    /// <summary>Style class of a list row's interaction wash (<see cref="ListRow"/>), audit ST-01.</summary>
    public const string ListRowClass = "list.row";

    /// <summary>Style class of a table body row's interaction wash (<see cref="TableRow"/>), audit ST-01.</summary>
    public const string TableRowClass = "table.row";

    /// <summary>
    /// <c>list.row</c>: no wash at rest, hover <see cref="ItemHover"/>, pressed that wash darkened 20 % with the row 1 px down
    /// (<see cref="UixItemStates.Pressed"/>); radius sm; disabled rows fade to 50 % (title text, STYLE-GUIDE 4.4 OK; the muted subtitle
    /// and meta fade only to <c>label.muted</c>'s Disabled opacity, .6, audit CO-04). The selected
    /// row's primary wash and accent stay on top (<see cref="ItemSelected"/>).
    /// </summary>
    public static UixStateStyles ListRow(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColor hover = ItemHover(theme.Colors);
        UixVisual normal = new UixVisual { Radius = theme.Radii.Sm, TextColor = theme.Colors.Text }.WithFill(hover.WithAlpha(0f));
        UixVisual hovered = normal.WithFill(hover);
        return new UixStateStyles(normal, hovered, UixItemStates.Pressed(hovered), normal with { Opacity = UixSelectionStyles.DisabledOpacity });
    }

    /// <summary>
    /// <c>table.row</c>: no wash at rest (zebra rows keep <see cref="Zebra"/> under it), hover <see cref="RowHover"/>, pressed that
    /// wash darkened 20 % with the cells 1 px down (the row fill stays between its dividers); disabled 50 %.
    /// </summary>
    public static UixStateStyles TableRow(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColor hover = RowHover(theme.Colors);
        UixVisual normal = new UixVisual { TextColor = theme.Colors.Text }.WithFill(hover.WithAlpha(0f));
        UixVisual hovered = normal.WithFill(hover);
        return new UixStateStyles(normal, hovered, UixItemStates.Pressed(hovered), normal with { Opacity = UixSelectionStyles.DisabledOpacity });
    }

    /// <summary>Selected list / table row: primary at 16% (plus the 3px primary accent on lists).</summary>
    public static UixColor ItemSelected(UixColorTokens c) => Fade((c ?? throw new ArgumentNullException(nameof(c))).Primary, 0.16f);

    /// <summary>Avatar box: raised surface, hairline border, radius md; the icon is muted.</summary>
    public static UixVisual Avatar(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return new UixVisual
        {
            TextColor = c.TextMuted,
            BorderColor = c.Border,
            BorderWidth = 1f,
            Radius = theme.Radii.Md,
        }.WithFill(c.SurfaceRaised);
    }

    /// <summary>Hovered config row: raised surface at 35%.</summary>
    public static UixColor ConfigRowHover(UixColorTokens c) => Fade((c ?? throw new ArgumentNullException(nameof(c))).SurfaceRaised, 0.35f);

    /// <summary>Divider between config rows: border at 55%.</summary>
    public static UixColor ConfigDivider(UixColorTokens c) => Fade((c ?? throw new ArgumentNullException(nameof(c))).Border, 0.55f);

    /// <summary>Table header strip: the raised surface.</summary>
    public static UixColor HeaderFill(UixColorTokens c) => (c ?? throw new ArgumentNullException(nameof(c))).SurfaceRaised;

    /// <summary>Even table rows (zebra): raised surface at 22%.</summary>
    public static UixColor Zebra(UixColorTokens c) => Fade((c ?? throw new ArgumentNullException(nameof(c))).SurfaceRaised, 0.22f);

    /// <summary>Hovered table row: raised surface at 60%.</summary>
    public static UixColor RowHover(UixColorTokens c) => Fade((c ?? throw new ArgumentNullException(nameof(c))).SurfaceRaised, 0.6f);

    /// <summary>Divider between table rows: border at 45%.</summary>
    public static UixColor RowDivider(UixColorTokens c) => Fade((c ?? throw new ArgumentNullException(nameof(c))).Border, 0.45f);

    /// <summary>Header label colour: muted at rest, text when hovered or sorted (blend by <paramref name="emphasis"/>).</summary>
    public static UixColor HeaderText(UixColorTokens c, float emphasis)
    {
        ArgumentNullException.ThrowIfNull(c);
        return UixColor.Lerp(c.TextMuted, c.Text, emphasis);
    }

    /// <summary>Sort icon: muted at 35% when unsorted, primary when sorted.</summary>
    public static UixColor SortIcon(UixColorTokens c, bool sorted, float headerEmphasis)
    {
        ArgumentNullException.ThrowIfNull(c);
        return sorted ? c.Primary : Fade(HeaderText(c, headerEmphasis), 0.35f);
    }

    /// <summary>Style class of an icon picker cell and a choice grid glyph cell (<see cref="PickerCell"/>), audit ST-01.</summary>
    public const string PickerCellClass = "picker.cell";

    /// <summary>
    /// <c>picker.cell</c>, a cell of <c>UixIconPicker</c> and a glyph cell of <c>UixChoiceGrid</c> (the look both always drew, now a
    /// class): no wash and a muted glyph at rest; hover the raised surface and the text colour; pressed that wash darkened 20 % with the
    /// glyph 1 px down (<see cref="UixItemStates.Pressed"/>; the wash stays in place, the hit cell never moves); disabled 50 % (the
    /// control fades as a whole). Fill, text colour and offset only: the radius stays the control's (md picker, sm grid), and the
    /// selected tint and border (<see cref="IconItemFill"/>, <see cref="IconItemBorder"/>) blend over the rest look, the press over both.
    /// </summary>
    public static UixStateStyles PickerCell(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Md, TextColor = c.TextMuted }.WithFill(c.SurfaceRaised.WithAlpha(0f));
        UixVisual hovered = normal.WithFill(c.SurfaceRaised) with { TextColor = c.Text };
        return new UixStateStyles(normal, hovered, UixItemStates.Pressed(hovered), normal with { Opacity = UixSelectionStyles.DisabledOpacity });
    }

    /// <summary>
    /// A <c>picker.cell</c>'s wash for hover <paramref name="hover"/>, selection <paramref name="selected"/> and press
    /// <paramref name="pressed"/> (0..1): the class's Normal -> Hover wash, toward the selected primary tint (primary at 20 %), then
    /// toward the class's pressed wash. At rest and unpressed it equals <see cref="IconItemFill"/> with the default class. Pure.
    /// </summary>
    public static UixColor PickerCellFill(UixStateStyles cell, UixColorTokens c, float hover, float selected, float pressed)
    {
        ArgumentNullException.ThrowIfNull(cell);
        ArgumentNullException.ThrowIfNull(c);
        UixColor rest = UixItemStates.Blend(cell, hover, 0f).FillFrom;
        UixColor chosen = UixColor.Lerp(rest, Fade(c.Primary, 0.2f), Math.Clamp(selected, 0f, 1f));
        return UixColor.Lerp(chosen, cell.Active.FillFrom, Math.Clamp(pressed, 0f, 1f));
    }

    /// <summary>
    /// A <c>picker.cell</c>'s glyph colour: Normal -> Hover text by the larger of <paramref name="hover"/> and
    /// <paramref name="selected"/>, then toward the Active text by <paramref name="pressed"/>. Equals <see cref="IconItemColor"/> with
    /// the default class when unpressed. Pure.
    /// </summary>
    public static UixColor PickerCellText(UixStateStyles cell, float hover, float selected, float pressed)
    {
        ArgumentNullException.ThrowIfNull(cell);
        float emphasis = Math.Clamp(Math.Max(hover, selected), 0f, 1f);
        UixColor rest = UixColor.Lerp(cell.Normal.TextColor, cell.Hover.TextColor, emphasis);
        return UixColor.Lerp(rest, cell.Active.TextColor, Math.Clamp(pressed, 0f, 1f));
    }

    /// <summary>Icon picker item fill: raised surface when hovered, primary at 20% when selected.</summary>
    public static UixColor IconItemFill(UixColorTokens c, float hover, float selected)
    {
        ArgumentNullException.ThrowIfNull(c);
        UixColor h = Fade(c.SurfaceRaised, hover);
        return UixColor.Lerp(h, Fade(c.Primary, 0.2f), selected);
    }

    /// <summary>Icon picker selected border: primary at 65%.</summary>
    public static UixColor IconItemBorder(UixColorTokens c, float selected)
    {
        ArgumentNullException.ThrowIfNull(c);
        return Fade(c.Primary, 0.65f * selected);
    }

    /// <summary>Icon colour: muted, text when hovered or selected.</summary>
    public static UixColor IconItemColor(UixColorTokens c, float emphasis)
    {
        ArgumentNullException.ThrowIfNull(c);
        return UixColor.Lerp(c.TextMuted, c.Text, emphasis);
    }

    /// <summary>Swatch border in the colour picker: white at 15%.</summary>
    public static UixColor SwatchBorder => new(1f, 1f, 1f, 0.15f);

    /// <summary>Checkerboard colours behind translucent colours (#fff / #c8c8c8).</summary>
    public static UixColor CheckerLight => UixColor.White;

    public static UixColor CheckerDark => UixColor.FromBytes(0xc8, 0xc8, 0xc8);

    /// <summary>The 1px dark ring around a picker handle (rgb(0 0 0 / 0.5)).</summary>
    public static UixColor HandleRing => new(0f, 0f, 0f, 0.5f);
}
