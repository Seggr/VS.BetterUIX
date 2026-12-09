using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A sortable data table (playground <c>.uix-table</c>): a raised header strip with sort buttons
/// (chevrons-up-down at 35% when unsorted, a primary arrow when sorted), sm rows with zebra striping, a
/// hover wash, an optional selected row, and text, badge or thin progress-bar cells. End-aligned columns
/// (numbers) align their header and cells right.
/// <para>
/// Sorting: a header click (or Enter / Space on the keyboard header) cycles ascending, descending,
/// unsorted (stable; see <see cref="UixTableSort"/>). Keyboard: Left / Right move between the sortable
/// headers (focus ring), Up / Down / Home / End move the selected row in display order. A click on a row
/// selects it.
/// </para>
/// <para>
/// The table has no scroll of its own: it is as tall as its rows and scrolls with a surrounding
/// <see cref="UixScrollView"/> (nested scrolling is unsupported), so the header is not sticky.
/// Height 0 = the content height.
/// </para>
/// </summary>
public class UixTable : UixElement
{
    private readonly UixTableColumn[] columns;
    private readonly UixTableCell[][] rows;
    private readonly UixTextTexture[] headers;
    private readonly UixTextTexture[][] cellTexts;
    private readonly UixInlineBadge[][] cellBadges;
    private readonly AnimatedValue<float>[] headerHover;
    private readonly AnimatedValue<float>[] rowHover;
    private readonly AnimatedValue<float>[] rowPress;
    private readonly AnimatedValue<float>[] rowSelected;
    private readonly UixIconTexture unsortedIcon;
    private readonly UixIconTexture ascendingIcon;
    private readonly UixIconTexture descendingIcon;
    private readonly UixTextTips textTips;
    private float[] widths = Array.Empty<float>();
    private float[] lefts = Array.Empty<float>();
    private int[] order;
    private int sortColumn = -1;
    private UixSortDirection sortDirection;
    private int selectedRow = -1;
    private int focusColumn = -1;
    private int pressedHeader = -1;
    private int pressedRow = -1;
    private bool pointerRelease;
    private float rowHeight;
    private bool composed;

    public UixTable(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<UixTableColumn> columns,
        IReadOnlyList<IReadOnlyList<UixTableCell>> rows)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        this.columns = columns.ToArray();
        this.rows = rows.Select(r => Enumerable.Range(0, this.columns.Length)
            .Select(i => r is not null && i < r.Count ? r[i] ?? UixTableCell.Empty : UixTableCell.Empty).ToArray()).ToArray();
        headers = this.columns.Select(_ => new UixTextTexture(capi)).ToArray();
        cellTexts = this.rows.Select(r => r.Select(_ => new UixTextTexture(capi)).ToArray()).ToArray();
        cellBadges = this.rows.Select(r => r.Select(_ => new UixInlineBadge(capi)).ToArray()).ToArray();
        headerHover = this.columns.Select(_ => AnimatedValue.Float(0f)).ToArray();
        rowHover = this.rows.Select(_ => AnimatedValue.Float(0f)).ToArray();
        rowPress = this.rows.Select(_ => AnimatedValue.Float(0f)).ToArray();
        rowSelected = this.rows.Select(_ => AnimatedValue.Float(0f)).ToArray();
        unsortedIcon = new UixIconTexture(capi);
        ascendingIcon = new UixIconTexture(capi);
        descendingIcon = new UixIconTexture(capi);
        textTips = new UixTextTips(capi);
        order = UixTableSort.Order(this.rows, -1, UixSortDirection.None);
    }

    /// <summary>Raised with (column, direction) after the user changes the sort (column -1 = unsorted).</summary>
    public Action<int, UixSortDirection>? OnSortChanged { get; set; }

    /// <summary>Raised with the data row index when the user selects a row.</summary>
    public Action<int>? OnRowSelected { get; set; }

    /// <summary>Whether rows can be selected (click, Up / Down). Default true.</summary>
    public bool SelectableRows { get; set; } = true;

    /// <summary>Zebra striping of every second displayed row. Default true.</summary>
    public bool Zebra { get; set; } = true;

    public IReadOnlyList<UixTableColumn> Columns => columns;

    public int RowCount => rows.Length;

    public int SortColumn => sortColumn;

    public UixSortDirection SortDirection => sortDirection;

    /// <summary>The data row indices in display order.</summary>
    public IReadOnlyList<int> DisplayOrder => order;

    /// <summary>The selected data row, -1 for none. Setting it does not raise <see cref="OnRowSelected"/>.</summary>
    public int SelectedRow
    {
        get => selectedRow;
        set => selectedRow = value >= 0 && value < rows.Length ? value : -1;
    }

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>Sorts by <paramref name="column"/> (-1 / None = data order) without raising <see cref="OnSortChanged"/>.</summary>
    public void Sort(int column, UixSortDirection direction)
    {
        if (column < 0 || column >= columns.Length || direction == UixSortDirection.None)
        {
            column = -1;
            direction = UixSortDirection.None;
        }
        sortColumn = column;
        sortDirection = direction;
        order = UixTableSort.Order(rows, column, direction);
    }

    private static CairoFont CellFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    private static CairoFont HeaderFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.ButtonWeight);

    /// <summary>Unscaled row height: cell padding around the taller of a text line and a badge.</summary>
    public static float RowHeight(UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        float line = UixTextTexture.Measure("Ag", CellFont(theme)).Height / GuiScale;
        return MathF.Ceiling(2f * UixDataMetrics.CellPaddingY(theme) + Math.Max(line, UixFeedbackStyles.BadgeHeight));
    }

    /// <summary>Unscaled height of a table with <paramref name="rowCount"/> rows. Main thread (Cairo).</summary>
    public static float MeasureHeight(int rowCount, UixTheme? theme = null)
        => UixTableLayout.Height(UixDataMetrics.HeaderHeight, RowHeight(theme), rowCount, UixDataMetrics.Border);

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = MeasureHeight(rows.Length);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        rowHeight = RowHeight(theme);
        widths = UixTableLayout.ColumnWidths(columns, (float)Bounds.fixedWidth - 2f * UixDataMetrics.Border);
        lefts = UixTableLayout.Lefts(widths);
        float padX = UixDataMetrics.CellPaddingX(theme);
        CairoFont headerFont = HeaderFont(theme);
        CairoFont cellFont = CellFont(theme);
        float sortSlot = UixDataMetrics.SortIconSize + UixDataMetrics.SortIconGap;
        for (int i = 0; i < columns.Length; i++)
        {
            float room = widths[i] - 2f * padX - (columns[i].Sortable ? sortSlot : 0f);
            headers[i].Generate(Fit(columns[i].Header, headerFont, room), headerFont);
        }
        for (int r = 0; r < rows.Length; r++)
        {
            for (int i = 0; i < columns.Length; i++)
            {
                UixTableCell cell = rows[r][i];
                switch (cell.Kind)
                {
                    case UixTableCellKind.Badge:
                        cellBadges[r][i].Generate(cell.Text, cell.BadgeVariant, theme);
                        break;
                    case UixTableCellKind.Text:
                        cellTexts[r][i].Generate(Fit(cell.Text, cellFont, widths[i] - 2f * padX), cellFont);
                        break;
                }
            }
        }
        unsortedIcon.Generate(UixIcon.ChevronsUpDown, UixDataMetrics.SortIconSize);
        ascendingIcon.Generate(UixIcon.ArrowUp, UixDataMetrics.SortIconSize);
        descendingIcon.Generate(UixIcon.ArrowDown, UixDataMetrics.SortIconSize);
        composed = true;
    }

    /// <summary>A header / text cell cut to its room with the ellipsis; the full text shows on hover (TY-06, see RenderElement).</summary>
    private static string Fit(string text, CairoFont font, float maxWidth)
        => UixTextFit.Truncate(text, Math.Max(0f, maxWidth), s => UixTextTexture.Measure(s, font).Width / GuiScale);

    private float ContentX(UixRect rect) => rect.X + UixDataMetrics.Border * GuiScale;

    private float ContentY(UixRect rect) => rect.Y + UixDataMetrics.Border * GuiScale;

    /// <summary>(header column, display row) under (x, y) render pixels; -1 where none.</summary>
    private (int Header, int Row) HitTest(int x, int y)
    {
        if (!composed)
        {
            return (-1, -1);
        }
        UixRect rect = LayoutRect;
        float scale = GuiScale;
        float rx = (x - ContentX(rect)) / scale;
        float ry = (y - ContentY(rect)) / scale;
        int column = UixTableLayout.ColumnAt(rx, widths);
        if (column < 0)
        {
            return (-1, -1);
        }
        if (UixTableLayout.InHeader(ry, UixDataMetrics.HeaderHeight))
        {
            return (columns[column].Sortable ? column : -1, -1);
        }
        return (-1, UixTableLayout.RowAt(ry, UixDataMetrics.HeaderHeight, rowHeight, rows.Length));
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Left)
        {
            (pressedHeader, pressedRow) = HitTest(args.X, args.Y);
        }
        base.OnMouseDownOnElement(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (pressedHeader >= 0 || pressedRow >= 0)
        {
            (int header, int row) = HitTest(args.X, args.Y);
            if (Enabled && pressedHeader >= 0 && header == pressedHeader)
            {
                focusColumn = header;
                ClickHeader(header);
            }
            else if (Enabled && pressedRow >= 0 && row == pressedRow)
            {
                SelectDisplayRow(row);
            }
            pressedHeader = -1;
            pressedRow = -1;
        }
        pointerRelease = true;
        base.OnMouseUp(capi, args);
        pointerRelease = false;
    }

    private void ClickHeader(int column)
    {
        (int next, UixSortDirection direction) = UixTableSort.Next(sortColumn, sortDirection, column);
        Sort(next, direction);
        api.Gui.PlaySound("tick");
        OnSortChanged?.Invoke(sortColumn, sortDirection);
    }

    private void SelectDisplayRow(int displayRow)
    {
        if (!SelectableRows || displayRow < 0 || displayRow >= order.Length)
        {
            return;
        }
        int data = order[displayRow];
        if (data == selectedRow)
        {
            return;
        }
        selectedRow = data;
        OnRowSelected?.Invoke(data);
    }

    private bool[] SortableFlags => columns.Select(c => c.Sortable).ToArray();

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (hasFocus && Enabled)
        {
            int displayRow = selectedRow >= 0 ? Array.IndexOf(order, selectedRow) : -1;
            switch (args.KeyCode)
            {
                case (int)GlKeys.Left:
                case (int)GlKeys.Right:
                {
                    int next = UixListLogic.Step(focusColumn, args.KeyCode == (int)GlKeys.Right ? 1 : -1, SortableFlags);
                    if (next >= 0)
                    {
                        focusColumn = next;
                    }
                    args.Handled = true;
                    return;
                }
                case (int)GlKeys.Up when SelectableRows && rows.Length > 0:
                    SelectDisplayRow(displayRow < 0 ? rows.Length - 1 : Math.Max(0, displayRow - 1));
                    args.Handled = true;
                    return;
                case (int)GlKeys.Down when SelectableRows && rows.Length > 0:
                    SelectDisplayRow(displayRow < 0 ? 0 : Math.Min(rows.Length - 1, displayRow + 1));
                    args.Handled = true;
                    return;
                case (int)GlKeys.Home when SelectableRows && rows.Length > 0:
                    SelectDisplayRow(0);
                    args.Handled = true;
                    return;
                case (int)GlKeys.End when SelectableRows && rows.Length > 0:
                    SelectDisplayRow(rows.Length - 1);
                    args.Handled = true;
                    return;
            }
        }
        base.OnKeyDown(capi, args);
    }

    public override void OnFocusGained()
    {
        base.OnFocusGained();
        if (focusColumn < 0 || focusColumn >= columns.Length || !columns[focusColumn].Sortable)
        {
            focusColumn = UixListNavigation.Initial(sortColumn, SortableFlags);
        }
    }

    /// <summary>Keyboard activation (Enter / Space) sorts by the focused header; pointer clicks are handled in OnMouseUp.</summary>
    protected override void OnActivated()
    {
        if (!pointerRelease && focusColumn >= 0 && focusColumn < columns.Length && columns[focusColumn].Sortable)
        {
            ClickHeader(focusColumn);
        }
    }

    private UixRect HeaderCellRect(int column)
    {
        UixRect rect = LayoutRect;
        float scale = GuiScale;
        return new UixRect(ContentX(rect) + lefts[column] * scale, ContentY(rect), widths[column] * scale, UixDataMetrics.HeaderHeight * scale);
    }

    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
    {
        if (!composed || focusColumn < 0 || focusColumn >= columns.Length)
        {
            return base.FocusRingShape(current);
        }
        // CSS outline-offset -2px on the header button.
        UixRect cell = HeaderCellRect(focusColumn);
        float d = 2f * UixFocusRing.Offset * GuiScale;
        return (new UixRect(cell.X + d, cell.Y + d, cell.Width - 2f * d, cell.Height - 2f * d), 0f);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        float scale = GuiScale;
        float opacity = visual.Opacity;
        UixRect rect = LayoutRect;

        // Frame: hairline border, radius md, no fill (the playground table sits on the card).
        var frame = new UixVisual { BorderColor = c.Border, BorderWidth = UixDataMetrics.Border, Radius = theme.Radii.Md, Opacity = opacity }
            .WithFill(UixColor.Transparent);
        if (!composed)
        {
            DrawShape(runtime, frame);
            return;
        }

        float x0 = ContentX(rect);
        float y0 = ContentY(rect);
        float innerWidth = rect.Width - 2f * UixDataMetrics.Border * scale;
        float innerRadius = Math.Max(0f, theme.Radii.Md - UixDataMetrics.Border) * scale;
        float headerH = UixDataMetrics.HeaderHeight * scale;
        float rowH = rowHeight * scale;
        float padX = UixDataMetrics.CellPaddingX(theme) * scale;
        float line = UixPixel.Line(1f, scale);

        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        textTips.Clear();
        (int hoverHeader, int hoverRow) = Enabled && Interaction.IsHovered ? HitTest(mx, my) : (-1, -1);

        // Rows (drawn before the header strip so nothing overlaps it).
        UixStateStyles rowStyles = UixStyleRegistry.Resolve(UixDataStyles.TableRowClass, theme);
        for (int d = 0; d < order.Length; d++)
        {
            int r = order[d];
            rowHover[r].AnimateTo(d == hoverRow ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            rowHover[r].Update(deltaTime);
            rowPress[r].AnimateTo(UixItemStates.PressTarget(d, pressedRow, hoverRow), motion.Seconds(UixDuration.Fast), standard);
            rowPress[r].Update(deltaTime);
            rowSelected[r].AnimateTo(r == selectedRow ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            rowSelected[r].Update(deltaTime);
            float top = y0 + headerH + d * rowH;
            bool lastRow = d == order.Length - 1;
            var rowRect = new UixRect(x0, top, innerWidth, rowH);
            UixCornerRadii radii = lastRow ? new UixCornerRadii(0f, 0f, innerRadius, innerRadius) : UixCornerRadii.All(0f);
            UixColor fill = Zebra && d % 2 == 1 ? UixDataStyles.Zebra(c) : UixColor.Transparent;
            // ST-01: table.row (hover wash over the zebra, then the selection, then the pressed wash; the cells move 1 px down).
            UixColor hoverWash = rowStyles.Hover.FillFrom;
            float h = rowHover[r].Value;
            if (h > 0.001f)
            {
                fill = UixColor.Lerp(fill.A > 0f ? fill : hoverWash.WithAlpha(0f), hoverWash, h);
            }
            float s = rowSelected[r].Value;
            if (s > 0.001f)
            {
                fill = UixColor.Lerp(fill.A > 0f ? fill : UixDataStyles.ItemSelected(c).WithAlpha(0f), UixDataStyles.ItemSelected(c), s);
            }
            float p = Math.Clamp(rowPress[r].Value, 0f, 1f);
            if (p > 0.001f)
            {
                UixColor pressedWash = rowStyles.Active.FillFrom;
                fill = UixColor.Lerp(fill.A > 0f ? fill : pressedWash.WithAlpha(0f), pressedWash, p);
            }
            if (fill.A > 0.001f)
            {
                runtime.Shapes.Draw(new UixShapeStyle { Rect = UixPixel.Snap(rowRect), Radii = radii, FillFrom = fill, FillTo = fill, Opacity = opacity }, ZDepth);
            }
            if (!lastRow)
            {
                runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(x0, top + rowH - line, innerWidth, line), UixDataStyles.RowDivider(c), 0f)
                    with { Opacity = opacity }, ZDepth);
            }

            float restCy = top + rowH * 0.5f;
            float cy = restCy + UixPixel.RoundHalfUp(rowStyles.Active.OffsetY * p * scale);
            for (int i = 0; i < columns.Length; i++)
            {
                RenderCell(runtime, rows[r][i], r, i, x0 + lefts[i] * scale, widths[i] * scale, cy, restCy, padX, opacity);
            }
        }

        // Header strip: raised surface with the frame's top corners and a bottom hairline.
        UixColor headerFill = UixDataStyles.HeaderFill(c);
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = UixPixel.Snap(new UixRect(x0, y0, innerWidth, headerH)),
            Radii = new UixCornerRadii(innerRadius, innerRadius, 0f, 0f),
            FillFrom = headerFill,
            FillTo = headerFill,
            Opacity = opacity,
        }, ZDepth);
        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(x0, y0 + headerH - line, innerWidth, line), c.Border, 0f) with { Opacity = opacity }, ZDepth);
        float iconSize = UixDataMetrics.SortIconSize * scale;
        float iconGap = UixDataMetrics.SortIconGap * scale;
        for (int i = 0; i < columns.Length; i++)
        {
            bool sorted = i == sortColumn && sortDirection != UixSortDirection.None;
            headerHover[i].AnimateTo(i == hoverHeader || sorted ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            headerHover[i].Update(deltaTime);
            float e = headerHover[i].Value;
            UixRect cell = HeaderCellRect(i);
            float content = headers[i].Width + (columns[i].Sortable ? iconGap + iconSize : 0f);
            float x = columns[i].Align == UixTableAlign.End ? cell.Right - padX - content : cell.X + padX;
            float cy = cell.CenterY;
            headers[i].Render(x, cy - headers[i].Height * 0.5f, UixDataStyles.HeaderText(c, e).MultiplyAlpha(opacity), ZDepth);
            textTips.AddCut(headers[i], x, cy - headers[i].Height * 0.5f, columns[i].Header);
            if (columns[i].Sortable)
            {
                UixIconTexture icon = !sorted ? unsortedIcon : sortDirection == UixSortDirection.Ascending ? ascendingIcon : descendingIcon;
                icon.RenderCentered(x + headers[i].Width + iconGap + iconSize * 0.5f, cy,
                    UixDataStyles.SortIcon(c, sorted, e).MultiplyAlpha(opacity), ZDepth);
            }
        }

        DrawShape(runtime, frame);
        // TY-06: an ellipsized header / cell shows its full text on hover (hit rect = the drawn text at the row's rest position).
        textTips.Render(runtime, mx, my, IsPointerOver(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    private void RenderCell(UixRuntime runtime, UixTableCell cell, int row, int column, float left, float width, float cy, float restCy, float padX,
        float opacity)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        bool end = columns[column].Align == UixTableAlign.End;
        switch (cell.Kind)
        {
            case UixTableCellKind.Badge:
            {
                UixInlineBadge badge = cellBadges[row][column];
                float w = badge.Width(theme, scale);
                badge.Render(runtime, end ? left + width - padX - w : left + padX, cy, opacity, ZDepth);
                break;
            }
            case UixTableCellKind.Progress:
            {
                float barH = UixDataMetrics.ProgressCellHeight * scale;
                float w = Math.Max(Math.Min(UixDataMetrics.ProgressCellMinWidth * scale, width - 2f * padX), width - 2f * padX);
                var track = new UixRect(left + padX, UixPixel.RoundHalfUp(cy - barH * 0.5f), Math.Max(0f, w), barH);
                runtime.Shapes.Draw(UixFeedbackStyles.ResolvedProgressTrack(theme).ToShapeStyle(track, theme, scale) with { Opacity = opacity }, ZDepth);
                float fill = track.Width * Math.Clamp(cell.Progress / 100f, 0f, 1f);
                if (fill > 0.5f)
                {
                    UixVisual bar = UixFeedbackStyles.ResolvedProgressBar(theme, cell.Tone);
                    runtime.Shapes.Draw(bar.ToShapeStyle(track with { Width = fill }, theme, scale) with { Opacity = opacity }, ZDepth);
                }
                break;
            }
            default:
            {
                UixTextTexture text = cellTexts[row][column];
                float x = end ? left + width - padX - text.Width : left + padX;
                text.Render(x, cy - text.Height * 0.5f, theme.Colors.Text.MultiplyAlpha(opacity), ZDepth);
                textTips.AddCut(text, x, restCy - text.Height * 0.5f, cell.Text);
                break;
            }
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixTextTexture t in headers.Concat(cellTexts.SelectMany(r => r)))
        {
            t.Dispose();
        }
        foreach (UixInlineBadge b in cellBadges.SelectMany(r => r))
        {
            b.Dispose();
        }
        unsortedIcon.Dispose();
        ascendingIcon.Dispose();
        descendingIcon.Dispose();
        textTips.Dispose();
    }
}
