using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>A badge of a row: text and / or glyph on a <c>badge.{variant}</c> class.</summary>
internal sealed record WorldsBadgeSpec(string? Text, UixBadgeVariant Variant, WorldsGlyph? Glyph = null);

/// <summary>A segment of a row's detail line (optional glyph, text; danger = vanilla's red error text).</summary>
internal sealed record WorldsDetailSpec(WorldsGlyph? Glyph, string Text, bool Danger = false);

/// <summary>One row of a Worlds list (world, saved server or public server), in visible order.</summary>
internal sealed class WorldsRowModel
{
    public required string Name { get; init; }

    /// <summary>The icon well's glyph; null shows <see cref="Monogram"/>.</summary>
    public WorldsGlyph? Glyph { get; init; }

    public string? Monogram { get; init; }

    public bool Error { get; init; }

    /// <summary>Has vanilla's right box (the pen).</summary>
    public bool Editable { get; init; }

    /// <summary>Shows the row's play / join button (on hover and when selected).</summary>
    public bool HasPlay { get; init; } = true;

    public IReadOnlyList<WorldsBadgeSpec> Badges { get; init; } = Array.Empty<WorldsBadgeSpec>();

    public IReadOnlyList<WorldsDetailSpec> Details { get; init; } = Array.Empty<WorldsDetailSpec>();
}

/// <summary>The empty state of a list (<c>worlds.empty</c>): icon circle, title, text, the actions (real buttons added by the screen) and a hint.</summary>
internal sealed record WorldsEmptyState(WorldsGlyph Icon, string Title, string Body, int ActionCount, string? Hint = null);

/// <summary>Geometry of an empty state in list-well coordinates (unscaled): icon circle, the text tops and the actions row.</summary>
internal readonly record struct WorldsEmptyLayout(UixRect Icon, float TitleTop, float BodyTop, float ActionsTop, float HintTop, float BodyWidth);

/// <summary>
/// The list well of the Worlds window (<c>worlds.list</c>) with the one row design of every list (<c>worlds.row</c> / <c>.selected</c> /
/// <c>.error</c>, icon well <c>worlds.row.icon</c>, name + badges, detail line, the play / join button and the pen in vanilla's right box,
/// <see cref="UixWorldsListLayout"/>), its own scrolling (wheel, draggable thumb; the gutter only while the rows overflow) and the
/// empty state (<c>worlds.empty</c>). A press on the body reports <see cref="OnRowClick"/> (the screen selects, a double-click acts),
/// the row button acts (<see cref="OnPrimary"/>), the right box edits (<see cref="OnEdit"/>). Row textures are made lazily for the rows on screen, so a long
/// public server list stays cheap. Draws only with the BetterUIX runtime (the window is never composed without it).
/// </summary>
internal sealed class WorldsListElement : UixElement
{
    private const float WheelStep = UixWorldsListLayout.WheelStep;
    private const float DetailGap = UixWorldsListLayout.DetailGap;
    private const float DetailGlyphSize = UixWorldsListLayout.DetailGlyphSize;
    private const float DetailGlyphGap = UixWorldsListLayout.DetailGlyphGap;
    private const float LineGap = UixWorldsListLayout.LineGap;

    private readonly WorldsGlyphCache glyphs;
    private readonly Dictionary<int, RowTextures> textures = new();
    private readonly UixTextTexture emptyTitle;
    private readonly UixTextTexture emptyBody;
    private readonly UixTextTexture emptyHint;
    private readonly UixTextTips textTips;
    private IReadOnlyList<WorldsRowModel> rows = Array.Empty<WorldsRowModel>();
    private WorldsEmptyState? empty;
    private float offset;
    private int pressedRow = -1;
    private UixWorldsRowPart pressedPart;
    private bool draggingThumb;
    private float dragStartY;
    private float dragStartOffset;
    private int lastHoverRow = -2;
    private UixWorldsRowPart lastHoverPart;
    private UixTheme? generatedTheme;
    private float generatedScale;

    public WorldsListElement(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds, UixWorldsStyles.ListClass)
    {
        glyphs = new WorldsGlyphCache(capi);
        emptyTitle = new UixTextTexture(capi);
        emptyBody = new UixTextTexture(capi);
        emptyHint = new UixTextTexture(capi);
        textTips = new UixTextTips(capi);
    }

    /// <summary>
    /// Whether an ellipsized row name / detail shows its full text on hover (TY-06; hit rect = the drawn text). Off where the screen
    /// shows its own row hover text with the full name (the worlds list), so two tooltips never show at once.
    /// </summary>
    public bool TextTips { get; set; } = true;

    /// <summary>The selected row (visible index), -1 for none.</summary>
    public int Selected { get; set; } = -1;

    /// <summary>A row body was clicked (the screen selects it and detects double-clicks, which survive a recompose).</summary>
    public Action<int>? OnRowClick { get; set; }

    /// <summary>The row's play / join button (select and act).</summary>
    public Action<int>? OnPrimary { get; set; }

    /// <summary>The right box (pen) of an editable row.</summary>
    public Action<int>? OnEdit { get; set; }

    /// <summary>The pointer is over row body (index, mouse x, y in screen pixels); -1 when over nothing / a row button.</summary>
    public Action<int, int, int>? OnHover { get; set; }

    /// <summary>Scroll offset (unscaled), kept by the screen across recomposes.</summary>
    public float ScrollOffset
    {
        get => offset;
        set => offset = Math.Max(0f, float.IsFinite(value) ? value : 0f);
    }

    public int Count => rows.Count;

    /// <summary>Replaces the rows (visible order) and the empty state; textures are made again lazily.</summary>
    public void SetRows(IReadOnlyList<WorldsRowModel> value, WorldsEmptyState? emptyState, int selected)
    {
        ReleaseRows();
        rows = value ?? Array.Empty<WorldsRowModel>();
        empty = emptyState;
        Selected = selected;
        generatedTheme = null;
        ClampOffset();
        lastHoverRow = -2;
    }

    /// <summary>Scrolls the selected row fully into view.</summary>
    public void ScrollToSelected()
    {
        offset = UixWorldsListLayout.ScrollToRow(Selected, offset, ViewHeight, rows.Count, GuiScale);
    }

    /// <summary>
    /// Scroll range content height (unscaled) of the drawn rows: their device-px R13 stack / scale
    /// (<see cref="UixWorldsListLayout.ContentHeight"/>), so the last row ends exactly at the bottom when scrolled down.
    /// </summary>
    private float ContentHeight => UixWorldsListLayout.ContentHeight(rows.Count, GuiScale);

    /// <summary>The scroll offset in whole device px (R6: scroll offsets are rounded to device px).</summary>
    private float OffsetPx(float scale) => UixPixel.RoundHalfUp(offset * scale);

    private float ViewHeight => (float)Bounds.fixedHeight;

    private UixWorldsRows Layout() => UixWorldsListLayout.Rows(rows.Count, (float)Bounds.fixedWidth, ViewHeight, GuiScale);

    /// <summary>
    /// Left edge (screen pixels) of the rows' button column (row play / join button and pen), where the hover text must not reach so
    /// the hovered and the selected row keep their play button visible; +infinity without rows.
    /// </summary>
    public float ActionColumnLeft()
    {
        if (rows.Count == 0)
        {
            return float.PositiveInfinity;
        }
        UixRect r = Layout().Rows[0];
        UixWorldsRow part = UixWorldsListLayout.Row(r.Width, rows[0].Editable);
        return LayoutRect.X + (r.X + part.Play.X) * GuiScale;
    }

    private void ClampOffset()
    {
        float max = Math.Max(0f, ContentHeight - ViewHeight);
        offset = Math.Clamp(offset, 0f, max);
    }

    /// <summary>The empty state's geometry for a well of <paramref name="listW"/> x <paramref name="listH"/> (unscaled, well coordinates).</summary>
    public static WorldsEmptyLayout EmptyLayout(WorldsEmptyState state, float listW, float listH, UixTheme theme)
    {
        float scale = GuiScale;
        float bodyW = Math.Max(UixWorldsListLayout.EmptyMinBodyWidth,
            Math.Min(UixWorldsListLayout.EmptyMaxBodyWidth, listW - 2f * UixWorldsListLayout.EmptySideMargin));
        float titleH = UixTextTexture.Measure(state.Title, WorldsFonts.Title(theme), (int)(bodyW * scale)).Height / scale;
        float bodyH = string.IsNullOrEmpty(state.Body) ? 0f : UixTextTexture.Measure(state.Body, WorldsFonts.Body(theme), (int)(bodyW * scale)).Height / scale;
        float hintH = string.IsNullOrEmpty(state.Hint) ? 0f : UixTextTexture.Measure(state.Hint, WorldsFonts.Small(theme), (int)(bodyW * scale)).Height / scale;
        float buttonH = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float icon = UixWorldsListLayout.EmptyIconSize;
        float stackGap = UixWorldsListLayout.EmptyStackGap;
        float total = icon + stackGap + titleH + stackGap + bodyH + (state.ActionCount > 0 ? UixWorldsListLayout.EmptyActionsTopGap + buttonH : 0f)
            + (hintH > 0f ? UixWorldsListLayout.EmptyHintGap + hintH : 0f);
        float top = Math.Max(UixWorldsListLayout.EmptyMinTop, (listH - total) / 2f);
        var iconRect = new UixRect((listW - icon) / 2f, top, icon, icon);
        float titleTop = iconRect.Bottom + stackGap;
        float bodyTop = titleTop + titleH + stackGap;
        float actionsTop = bodyTop + bodyH + UixWorldsListLayout.EmptyActionsTopGap;
        float hintTop = actionsTop + (state.ActionCount > 0 ? buttonH + UixWorldsListLayout.EmptyHintGap : 0f);
        return new WorldsEmptyLayout(iconRect, titleTop, bodyTop, actionsTop, hintTop, bodyW);
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        ClampOffset();
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button != EnumMouseButton.Left || !Enabled)
        {
            return;
        }
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        if (ThumbRect(rect, scale) is { } thumb && args.X >= thumb.X - 4f * scale && args.X < rect.Right && args.Y >= rect.Y && args.Y < rect.Bottom)
        {
            args.Handled = true;
            if (args.Y >= thumb.Y && args.Y < thumb.Bottom)
            {
                draggingThumb = true;
                dragStartY = args.Y;
                dragStartOffset = offset;
            }
            else
            {
                // Page toward the press.
                offset += (args.Y < thumb.Y ? -1f : 1f) * ViewHeight * 0.9f;
                ClampOffset();
            }
            return;
        }
        // Not marked handled: buttons laid over the well (empty-state actions, Retry) must still get the press; the row acts on
        // mouse up, which every element receives.
        (int row, UixWorldsRowPart part) = Hit(args.X, args.Y);
        pressedRow = row;
        pressedPart = part;
    }

    public override void OnMouseMove(ICoreClientAPI capi, MouseEvent args)
    {
        if (draggingThumb)
        {
            UixRect rect = LayoutRect;
            float track = rect.Height - 2f * UixScrollView.EdgeInset * GuiScale;
            float thumbH = ThumbHeight(rect, ContentHeight);
            float range = Math.Max(1f, track - thumbH);
            float maxOffset = Math.Max(0f, ContentHeight - ViewHeight);
            offset = dragStartOffset + (args.Y - dragStartY) / range * maxOffset;
            ClampOffset();
            args.Handled = true;
        }
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (draggingThumb)
        {
            draggingThumb = false;
            args.Handled = true;
            return;
        }
        int pressed = pressedRow;
        UixWorldsRowPart part = pressedPart;
        pressedRow = -1;
        if (pressed < 0 || args.Button != EnumMouseButton.Left)
        {
            return;
        }
        (int row, UixWorldsRowPart now) = Hit(args.X, args.Y);
        if (row != pressed || now != part)
        {
            return;
        }
        args.Handled = true;
        WorldsRowModel model = rows[row];
        switch (part)
        {
            case UixWorldsRowPart.Edit when model.Editable:
                api.Gui.PlaySound("menubutton_press");
                OnEdit?.Invoke(row);
                break;
            case UixWorldsRowPart.Play when model.HasPlay:
                api.Gui.PlaySound("menubutton_press");
                OnPrimary?.Invoke(row);
                break;
            default:
                OnRowClick?.Invoke(row);
                break;
        }
    }

    public override void OnMouseWheel(ICoreClientAPI capi, MouseWheelEventArgs args)
    {
        if (!IsPositionInside(capi.Input.MouseX, capi.Input.MouseY) || ContentHeight <= ViewHeight)
        {
            return;
        }
        offset -= args.deltaPrecise * WheelStep;
        ClampOffset();
        args.SetHandled(true);
    }

    /// <summary>The row and part under (x, y) screen pixels; (-1, Row) when none.</summary>
    private (int Row, UixWorldsRowPart Part) Hit(int x, int y)
    {
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        if (rows.Count == 0 || x < rect.X || x >= rect.Right || y < rect.Y || y >= rect.Bottom)
        {
            return (-1, UixWorldsRowPart.Row);
        }
        // The drawn rows' device-px stack (R13), the same geometry RenderElement draws.
        float contentYPx = y - UixPixel.RoundHalfUp(rect.Y) + OffsetPx(scale);
        int row = UixWorldsListLayout.RowAtPx(contentYPx, rows.Count, scale);
        if (row < 0)
        {
            return (-1, UixWorldsRowPart.Row);
        }
        UixWorldsRows layout = Layout();
        UixRect r = layout.Rows[row];
        float rx = (x - rect.X) / scale - r.X;
        if (rx < 0f || rx >= r.Width)
        {
            return (-1, UixWorldsRowPart.Row);
        }
        WorldsRowModel model = rows[row];
        float ry = (contentYPx - UixWorldsListLayout.RowStack(scale).Start(row)) / scale;
        UixWorldsRowPart part = UixWorldsListLayout.HitTest(r.Width, rx, ry, model.Editable);
        if (part == UixWorldsRowPart.Play && !model.HasPlay)
        {
            part = UixWorldsRowPart.Row;
        }
        return (row, part);
    }

    private static float ThumbHeight(UixRect rect, float contentHeight)
    {
        float scale = GuiScale;
        float track = rect.Height - 2f * UixScrollView.EdgeInset * scale;
        return Math.Max(24f * scale, track * Math.Min(1f, rect.Height / Math.Max(1f, contentHeight * scale)));
    }

    /// <summary>The scrollbar thumb in screen pixels, or null when the rows fit.</summary>
    private UixRect? ThumbRect(UixRect rect, float scale)
    {
        UixWorldsRows layout = Layout();
        if (!layout.Scrolls)
        {
            return null;
        }
        float inset = UixScrollView.EdgeInset * scale;
        float track = rect.Height - 2f * inset;
        float thumbH = ThumbHeight(rect, ContentHeight);
        float maxOffset = Math.Max(1f, ContentHeight - ViewHeight);
        float y = rect.Y + inset + (track - thumbH) * Math.Clamp(offset / maxOffset, 0f, 1f);
        float w = UixScrollView.ThumbHoverWidth * scale;
        return new UixRect(rect.Right - inset - w, y, w, thumbH);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        if (!ReferenceEquals(theme, generatedTheme) || scale != generatedScale)
        {
            ReleaseRows();
            generatedTheme = theme;
            generatedScale = scale;
        }
        DrawShape(runtime, visual);
        UixRect rect = LayoutRect;
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        bool pointer = IsPointerOver(mx, my) && !draggingThumb;
        (int hoverRow, UixWorldsRowPart hoverPart) = pointer ? Hit(mx, my) : (-1, UixWorldsRowPart.Row);
        textTips.Clear();

        if (rows.Count == 0)
        {
            DrawEmpty(runtime, rect, visual.Opacity);
            ReportHover(-1, UixWorldsRowPart.Row, mx, my);
            textTips.Render(runtime, mx, my, false, UixSafeApi.IsLeftMouseDown(api), deltaTime);
            return;
        }

        UixWorldsRows layout = Layout();
        UixScissor.Push(api, rect.Inflate(-1f));
        try
        {
            // R13: rows on the device-px stack (height and gap rounded each, pitch accumulated), scrolled by whole pixels.
            UixPixelStack stack = UixWorldsListLayout.RowStack(scale);
            float listTop = UixPixel.RoundHalfUp(rect.Y) - OffsetPx(scale);
            for (int i = 0; i < rows.Count; i++)
            {
                UixRect r = layout.Rows[i];
                float top = listTop + stack.Start(i);
                if (top + stack.Size < rect.Y || top > rect.Bottom)
                {
                    continue;
                }
                var screen = new UixRect(rect.X + r.X * scale, top, r.Width * scale, stack.Size);
                DrawRow(runtime, i, screen, r.Width, hoverRow == i ? hoverPart : (UixWorldsRowPart?)null, visual.Opacity);
            }
        }
        finally
        {
            UixScissor.Pop(api);
        }

        if (ThumbRect(rect, scale) is { } thumb)
        {
            bool overThumb = pointer && mx >= thumb.X - 4f * scale && mx < rect.Right;
            float w = (overThumb || draggingThumb ? UixScrollView.ThumbHoverWidth : UixScrollView.ThumbWidth) * scale;
            var t = new UixRect(thumb.Right - w, thumb.Y, w, thumb.Height);
            runtime.Shapes.Draw(UixShapeStyle.Solid(t, UixScrollbarStyles.ThumbColor(theme, overThumb || draggingThumb ? 1f : 0f), w * 0.5f)
                with { Opacity = visual.Opacity }, ZDepth);
        }
        ReportHover(hoverRow, hoverPart, mx, my);
        // Only over a row body (not its play / pen buttons), inside the list's clip.
        bool tipPointer = TextTips && pointer && hoverPart == UixWorldsRowPart.Row && my >= rect.Y && my < rect.Bottom;
        textTips.Render(runtime, mx, my, tipPointer, UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    private void ReportHover(int row, UixWorldsRowPart part, int mx, int my)
    {
        int reported = part == UixWorldsRowPart.Row ? row : -1;
        if (reported != lastHoverRow || part != lastHoverPart || reported >= 0)
        {
            lastHoverRow = reported;
            lastHoverPart = part;
            OnHover?.Invoke(reported, mx, my);
        }
    }

    private void DrawRow(UixRuntime runtime, int index, UixRect screen, float rowW, UixWorldsRowPart? hover, float opacity)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        float scale = GuiScale;
        WorldsRowModel model = rows[index];
        bool selected = index == Selected;
        string cls = model.Error ? UixWorldsStyles.RowErrorClass : selected ? UixWorldsStyles.RowSelectedClass : UixWorldsStyles.RowClass;
        UixStateStyles styles = UixStyleRegistry.Resolve(cls, theme);
        bool pressed = pressedRow == index && hover is not null;
        UixVisual v = pressed ? styles.Active : hover is not null ? styles.Hover : styles.Normal;
        runtime.Shapes.Draw(v.ToShapeStyle(screen, theme, scale) with { Opacity = v.Opacity * opacity }, ZDepth);
        if (model.Error && selected)
        {
            // Selected error row: the selection border on top (playground: inset primary ring).
            UixVisual sel = UixStyleRegistry.Resolve(UixWorldsStyles.RowSelectedClass, theme).Normal;
            runtime.Shapes.Draw(new UixShapeStyle
            {
                Rect = UixPixel.Snap(screen),
                Radii = UixCornerRadii.All(sel.Radius * scale),
                FillFrom = UixColor.Transparent,
                FillTo = UixColor.Transparent,
                BorderColor = sel.BorderColor,
                BorderWidth = UixPixel.Line(1f, scale),
                Opacity = opacity,
            }, ZDepth);
        }

        RowTextures tex = Textures(index, model, rowW, theme);
        UixWorldsRow part = UixWorldsListLayout.Row(rowW, model.Editable);
        UixColor glyphColor = v.TextColor.MultiplyAlpha(opacity);

        // Icon well.
        UixVisual well = UixStyleRegistry.Resolve(UixWorldsStyles.RowIconClass, theme).Normal;
        var iconRect = new UixRect(screen.X + part.Icon.X * scale, screen.Y + part.Icon.Y * scale, part.Icon.Width * scale, part.Icon.Height * scale);
        runtime.Shapes.Draw(well.ToShapeStyle(iconRect, theme, scale) with { Opacity = well.Opacity * opacity }, ZDepth);
        if (model.Glyph is { } g)
        {
            glyphs.Draw(g, 20f, iconRect.CenterX, iconRect.CenterY, glyphColor, ZDepth);
        }
        else if (tex.Monogram is { IsEmpty: false } mono)
        {
            mono.Render(UixPixel.RoundHalfUp(iconRect.CenterX - mono.Width * 0.5f), UixPixel.RoundHalfUp(iconRect.CenterY - mono.Height * 0.5f), glyphColor, ZDepth);
        }

        // Name + badges, detail line.
        float textX = screen.X + part.Text.X * scale;
        float textW = part.Text.Width * scale;
        float detailH = tex.DetailHeight;
        float blockH = tex.Name.Height + (detailH > 0f ? LineGap * scale + detailH : 0f);
        float top = UixPixel.RoundHalfUp(screen.CenterY - blockH * 0.5f);
        tex.Name.Render(textX, top, c.Text.MultiplyAlpha(opacity), ZDepth);
        textTips.AddCut(tex.Name, textX, top, model.Name);
        float bx = textX + tex.Name.Width + UixWorldsListLayout.BadgeGap * scale;
        float nameMid = top + tex.Name.Height * 0.5f;
        foreach (WorldsBadge badge in tex.Badges)
        {
            float w = badge.Width(scale);
            if (bx + w > textX + textW)
            {
                break;
            }
            badge.Draw(runtime, glyphs, bx, nameMid, opacity, ZDepth);
            bx += w + UixWorldsListLayout.BadgeGap * scale;
        }
        float dx = textX;
        float dy = top + tex.Name.Height + LineGap * scale;
        for (int i = 0; i < tex.Details.Length; i++)
        {
            WorldsDetailSpec spec = model.Details[i];
            UixColor color = (spec.Danger ? c.Danger : c.TextMuted).MultiplyAlpha(opacity);
            if (spec.Glyph is { } dg)
            {
                if (dx + DetailGlyphSize * scale > textX + textW)
                {
                    break;
                }
                glyphs.Draw(dg, DetailGlyphSize, dx + DetailGlyphSize * scale * 0.5f, dy + detailH * 0.5f, color.MultiplyAlpha(0.8f), ZDepth);
                dx += (DetailGlyphSize + DetailGlyphGap) * scale;
            }
            UixTextTexture t = tex.Details[i];
            if (t.IsEmpty || dx >= textX + textW)
            {
                break;
            }
            t.Render(dx, dy, color, ZDepth);
            textTips.AddCut(t, dx, dy, spec.Text);
            dx += t.Width + DetailGap * scale;
        }

        // Row play / join button: on hover and on the selected row.
        if (model.HasPlay && (hover is not null || selected))
        {
            var play = new UixRect(screen.X + part.Play.X * scale, screen.Y + part.Play.Y * scale, part.Play.Width * scale, part.Play.Height * scale);
            DrawRowButton(runtime, play, hover == UixWorldsRowPart.Play, opacity);
            glyphs.Draw(WorldsGlyphs.Play, 16f, play.CenterX, play.CenterY, c.Primary.MultiplyAlpha(opacity), ZDepth);
        }
        if (model.Editable)
        {
            var edit = new UixRect(screen.X + part.Edit.X * scale, screen.Y + part.Edit.Y * scale, part.Edit.Width * scale, part.Edit.Height * scale);
            bool over = hover == UixWorldsRowPart.Edit;
            DrawRowButton(runtime, edit, over, opacity);
            glyphs.Draw(WorldsGlyph.Of(UixIcon.Edit), 16f, edit.CenterX, edit.CenterY, (over ? c.Text : c.TextMuted).MultiplyAlpha(opacity), ZDepth);
        }
    }

    private void DrawRowButton(UixRuntime runtime, UixRect rect, bool hovered, float opacity)
    {
        if (!hovered)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        UixVisual ghost = UixStyleRegistry.Resolve(UixButtonStyles.ClassName(UixButtonVariant.Ghost), theme).Hover;
        runtime.Shapes.Draw(ghost.ToShapeStyle(rect, theme, GuiScale) with { Opacity = ghost.Opacity * opacity }, ZDepth);
    }

    private void DrawEmpty(UixRuntime runtime, UixRect rect, float opacity)
    {
        if (empty is null)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        WorldsEmptyLayout layout = EmptyLayout(empty, (float)Bounds.fixedWidth, ViewHeight, theme);
        if (emptyTitle.IsEmpty || emptyTitle.Text != empty.Title)
        {
            int wrap = (int)(layout.BodyWidth * scale);
            emptyTitle.Generate(empty.Title, WorldsFonts.Title(theme), wrap);
            if (!string.IsNullOrEmpty(empty.Body))
            {
                emptyBody.Generate(empty.Body, WorldsFonts.Body(theme), wrap);
            }
            if (!string.IsNullOrEmpty(empty.Hint))
            {
                emptyHint.Generate(empty.Hint, WorldsFonts.Small(theme), wrap);
            }
        }
        UixVisual circle = UixStyleRegistry.Resolve(UixWorldsStyles.EmptyClass, theme).Normal;
        var icon = new UixRect(rect.X + layout.Icon.X * scale, rect.Y + layout.Icon.Y * scale, layout.Icon.Width * scale, layout.Icon.Height * scale);
        runtime.Shapes.Draw(circle.ToShapeStyle(icon, theme, scale) with { Opacity = circle.Opacity * opacity }, ZDepth);
        glyphs.Draw(empty.Icon, 24f, icon.CenterX, icon.CenterY, circle.TextColor.MultiplyAlpha(opacity), ZDepth);
        float cx = rect.X + rect.Width * 0.5f;
        emptyTitle.Render(UixPixel.RoundHalfUp(cx - emptyTitle.Width * 0.5f), rect.Y + layout.TitleTop * scale, theme.Colors.Text.MultiplyAlpha(opacity), ZDepth);
        if (!emptyBody.IsEmpty && !string.IsNullOrEmpty(empty.Body))
        {
            emptyBody.Render(UixPixel.RoundHalfUp(cx - emptyBody.Width * 0.5f), rect.Y + layout.BodyTop * scale, circle.TextColor.MultiplyAlpha(opacity), ZDepth);
        }
        if (!emptyHint.IsEmpty && !string.IsNullOrEmpty(empty.Hint))
        {
            emptyHint.Render(UixPixel.RoundHalfUp(cx - emptyHint.Width * 0.5f), rect.Y + layout.HintTop * scale, circle.TextColor.MultiplyAlpha(opacity * 0.85f), ZDepth);
        }
    }

    private RowTextures Textures(int index, WorldsRowModel model, float rowW, UixTheme theme)
    {
        if (textures.TryGetValue(index, out RowTextures? cached))
        {
            return cached;
        }
        float scale = GuiScale;
        UixWorldsRow part = UixWorldsListLayout.Row(rowW, model.Editable);
        float textW = part.Text.Width * scale;
        var tex = new RowTextures(api);
        var badges = new List<WorldsBadge>();
        float badgesW = 0f;
        foreach (WorldsBadgeSpec spec in model.Badges)
        {
            var badge = new WorldsBadge(api, spec.Text, spec.Variant, spec.Glyph);
            badge.Generate(theme);
            badges.Add(badge);
            badgesW += badge.Width(scale) + UixWorldsListLayout.BadgeGap * scale;
        }
        tex.Badges = badges.ToArray();
        CairoFont nameFont = WorldsFonts.Name(theme);
        float nameMax = Math.Max(textW * 0.45f, textW - badgesW);
        tex.Name.Generate(WorldsFonts.Fit(model.Name, nameFont, nameMax), nameFont);
        if (model.Glyph is null && !string.IsNullOrEmpty(model.Monogram))
        {
            tex.Monogram = new UixTextTexture(api);
            tex.Monogram.Generate(model.Monogram, WorldsFonts.Title(theme));
        }
        CairoFont small = WorldsFonts.Body(theme);
        tex.Details = new UixTextTexture[model.Details.Count];
        float used = 0f;
        for (int i = 0; i < model.Details.Count; i++)
        {
            WorldsDetailSpec spec = model.Details[i];
            float glyphW = spec.Glyph is null ? 0f : (DetailGlyphSize + DetailGlyphGap) * scale;
            float room = textW - used - glyphW;
            var t = new UixTextTexture(api);
            if (room > 8f * scale)
            {
                t.Generate(WorldsFonts.Fit(spec.Text, small, room), small);
                tex.DetailHeight = Math.Max(tex.DetailHeight, t.Height);
            }
            tex.Details[i] = t;
            used += glyphW + t.Width + DetailGap * scale;
        }
        textures[index] = tex;
        return tex;
    }

    private void ReleaseRows()
    {
        foreach (RowTextures t in textures.Values)
        {
            t.Dispose();
        }
        textures.Clear();
        emptyTitle.Dispose();
        emptyBody.Dispose();
        emptyHint.Dispose();
    }

    public override void Dispose()
    {
        base.Dispose();
        ReleaseRows();
        glyphs.Dispose();
        textTips.Dispose();
    }

    private sealed class RowTextures : IDisposable
    {
        public RowTextures(ICoreClientAPI capi)
        {
            Name = new UixTextTexture(capi);
        }

        public UixTextTexture Name { get; }
        public UixTextTexture? Monogram { get; set; }
        public WorldsBadge[] Badges { get; set; } = Array.Empty<WorldsBadge>();
        public UixTextTexture[] Details { get; set; } = Array.Empty<UixTextTexture>();
        public float DetailHeight { get; set; }

        public void Dispose()
        {
            Name.Dispose();
            Monogram?.Dispose();
            foreach (WorldsBadge b in Badges)
            {
                b.Dispose();
            }
            foreach (UixTextTexture t in Details)
            {
                t.Dispose();
            }
        }
    }
}
