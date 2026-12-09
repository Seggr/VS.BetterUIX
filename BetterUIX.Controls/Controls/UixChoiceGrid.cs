using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Draws the glyph of cell <paramref name="index"/> in white into a square of <paramref name="size"/> render pixels at
/// (<paramref name="x"/>, <paramref name="y"/>) (Cairo, once per compose; the grid tints it when rendering).
/// </summary>
public delegate void UixCellGlyphDrawer(int index, Context ctx, double x, double y, double size);

/// <summary>
/// A single-choice grid of fixed-size cells: colour swatches and/or Cairo-drawn glyphs (e.g. the vanilla waypoint icons),
/// wrapping to the bounds' width. Hover gives the raised wash (glyphs) or a slight grow (swatches); the selection a
/// primary tint and border (glyphs) or a ring (swatches). Arrow keys move, Home / End jump, Enter / Space choose; the
/// keyboard cell shows the focus ring. Replaces vanilla's one-element-per-cell <c>AddColorListPicker</c> /
/// <c>AddIconListPicker</c> with one themed element.
/// </summary>
public class UixChoiceGrid : UixElement
{
    /// <summary>Unscaled inset of a glyph inside its cell.</summary>
    public const float GlyphInset = 3f;

    /// <summary>Unscaled gap between a swatch and its selection ring.</summary>
    public const float RingOffset = 2f;

    /// <summary>Unscaled width of a swatch's selection ring.</summary>
    public const float RingWidth = 2f;

    /// <summary>Swatch growth at full hover.</summary>
    public const float SwatchHoverGrow = 0.08f;

    private readonly int count;
    private readonly UixColor[]? swatches;
    private readonly UixCellGlyphDrawer? drawGlyph;
    private readonly LoadedTexture?[] glyphs;
    private readonly AnimatedValue<float>[] hover;
    private readonly AnimatedValue<float>[] press;
    private readonly AnimatedValue<float>[] selectedness;
    private int selected;
    private int focusIndex;
    private int pressedIndex = -1;
    private int releasedIndex = -1;
    private int hoveredIndex = -1;
    private bool pointerRelease;
    private int columns = 1;
    private bool composed;

    public UixChoiceGrid(ICoreClientAPI capi, ElementBounds bounds, int count, float cellSize, float gap,
        IReadOnlyList<UixColor>? swatches = null, UixCellGlyphDrawer? drawGlyph = null, int selectedIndex = -1, Action<int>? onSelected = null)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }
        if (swatches is not null && swatches.Count < count)
        {
            throw new ArgumentException("One swatch colour per cell is required.", nameof(swatches));
        }
        this.count = count;
        CellSize = cellSize > 0f ? cellSize : 1f;
        Gap = SanitizeGap(gap);
        this.swatches = swatches?.Take(count).ToArray();
        this.drawGlyph = drawGlyph;
        glyphs = new LoadedTexture?[count];
        hover = new AnimatedValue<float>[count];
        press = new AnimatedValue<float>[count];
        selectedness = new AnimatedValue<float>[count];
        selected = selectedIndex >= 0 && selectedIndex < count ? selectedIndex : -1;
        for (int i = 0; i < count; i++)
        {
            hover[i] = AnimatedValue.Float(0f);
            press[i] = AnimatedValue.Float(0f);
            selectedness[i] = AnimatedValue.Float(i == selected ? 1f : 0f);
        }
        focusIndex = Math.Max(0, selected);
        OnSelected = onSelected;
    }

    /// <summary>Raised with the index the user chose (not when <see cref="SelectedIndex"/> is set).</summary>
    public Action<int>? OnSelected { get; set; }

    /// <summary>Raised when the cell under the pointer changes (−1 = none).</summary>
    public Action<int>? OnHoverChanged { get; set; }

    public int Count => count;

    /// <summary>Unscaled cell edge.</summary>
    public float CellSize { get; }

    /// <summary>Unscaled gap between cells.</summary>
    public float Gap { get; }

    /// <summary>Cells per row (from the composed width).</summary>
    public int Columns => columns;

    /// <summary>The cell under the pointer, or −1.</summary>
    public int HoveredIndex => hoveredIndex;

    /// <summary>The chosen cell (−1 = none). Setting it does not raise <see cref="OnSelected"/>.</summary>
    public int SelectedIndex
    {
        get => selected;
        set
        {
            selected = value >= 0 && value < count ? value : -1;
            if (selected >= 0)
            {
                focusIndex = selected;
            }
        }
    }

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>Cells per row for <paramref name="width"/> unscaled pixels (at least 1).</summary>
    public static int ColumnsFor(double width, float cell, float gap)
    {
        if (!(cell > 0f) || !(width > 0))
        {
            return 1;
        }
        gap = SanitizeGap(gap);
        return Math.Max(1, (int)Math.Floor((width + gap) / (cell + gap)));
    }

    /// <summary>Unscaled height of <paramref name="count"/> cells at <paramref name="width"/>.</summary>
    public static float MeasureHeight(double width, int count, float cell, float gap)
        => UixGridLayout.Height(UixGridLayout.Rows(count, ColumnsFor(width, cell, gap)), cell, SanitizeGap(gap));

    /// <summary>A usable gap: negative, NaN and infinite gaps become 0 (<c>Math.Max(0f, NaN)</c> is NaN).</summary>
    private static float SanitizeGap(float gap) => float.IsFinite(gap) && gap > 0f ? gap : 0f;

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = Math.Max(1, count) * CellSize + Math.Max(0, count - 1) * Gap;
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = MeasureHeight(Bounds.fixedWidth, count, CellSize, Gap);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        columns = ColumnsFor(Bounds.fixedWidth, CellSize, Gap);
        if (drawGlyph is not null)
        {
            GenerateGlyphs();
        }
        composed = true;
    }

    private void GenerateGlyphs()
    {
        int px = Math.Max(1, (int)Math.Ceiling(GuiElement.scaled(Math.Max(1f, CellSize - 2f * GlyphInset))));
        for (int i = 0; i < count; i++)
        {
            var surface = new ImageSurface(Format.Argb32, px, px);
            var ctx = new Context(surface);
            try
            {
                ctx.Antialias = Antialias.Best;
                drawGlyph!(i, ctx, 0, 0, px);
                LoadedTexture texture = glyphs[i] ?? new LoadedTexture(api);
                api.Gui.LoadOrUpdateCairoTexture(surface, linearMag: true, ref texture);
                glyphs[i] = texture;
            }
            finally
            {
                ctx.Dispose();
                surface.Dispose();
            }
        }
    }

    private int IndexAt(int x, int y)
    {
        if (!composed)
        {
            return -1;
        }
        UixRect rect = LayoutRect;
        float scale = GuiScale;
        return UixGridLayout.IndexAt((x - rect.X) / scale, (y - rect.Y) / scale, columns, CellSize, Gap, count);
    }

    private UixRect CellRect(int index)
    {
        UixRect rect = LayoutRect;
        float scale = GuiScale;
        float step = (CellSize + Gap) * scale;
        return new UixRect(rect.X + index % columns * step, rect.Y + index / columns * step, CellSize * scale, CellSize * scale);
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Left)
        {
            pressedIndex = IndexAt(args.X, args.Y);
        }
        base.OnMouseDownOnElement(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        int index = IndexAt(args.X, args.Y);
        releasedIndex = pressedIndex >= 0 && index == pressedIndex ? index : -1;
        pressedIndex = -1;
        pointerRelease = true;
        base.OnMouseUp(capi, args);
        pointerRelease = false;
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (hasFocus && Enabled && count > 0)
        {
            int next = args.KeyCode switch
            {
                (int)GlKeys.Right => UixGridLayout.Move(focusIndex, 1, 0, columns, count),
                (int)GlKeys.Left => UixGridLayout.Move(focusIndex, -1, 0, columns, count),
                (int)GlKeys.Down => UixGridLayout.Move(focusIndex, 0, 1, columns, count),
                (int)GlKeys.Up => UixGridLayout.Move(focusIndex, 0, -1, columns, count),
                (int)GlKeys.Home => 0,
                (int)GlKeys.End => count - 1,
                _ => int.MinValue,
            };
            if (next != int.MinValue)
            {
                focusIndex = next;
                args.Handled = true;
                return;
            }
        }
        base.OnKeyDown(capi, args);
    }

    public override void OnFocusGained()
    {
        bool pointer = Interaction.IsPressed;
        base.OnFocusGained();
        if (pointer && pressedIndex >= 0)
        {
            focusIndex = pressedIndex;
        }
        else if (focusIndex < 0 || focusIndex >= count)
        {
            focusIndex = Math.Max(0, selected);
        }
    }

    protected override void OnActivated()
    {
        int index = pointerRelease ? releasedIndex : focusIndex;
        if (index < 0 || index >= count)
        {
            return;
        }
        focusIndex = index;
        if (selected == index)
        {
            return;
        }
        selected = index;
        api.Gui.PlaySound("tick");
        OnSelected?.Invoke(index);
    }

    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
    {
        if (!composed || focusIndex < 0 || focusIndex >= count)
        {
            return base.FocusRingShape(current);
        }
        UixTheme theme = CurrentTheme;
        return (CellRect(focusIndex), theme.Radii.Sm);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        if (!composed)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        float scale = GuiScale;
        float opacity = visual.Opacity;

        int hovered = Enabled && Interaction.IsHovered ? IndexAt(api.Input.MouseX, api.Input.MouseY) : -1;
        if (hovered != hoveredIndex)
        {
            hoveredIndex = hovered;
            OnHoverChanged?.Invoke(hovered);
        }

        float radius = theme.Radii.Sm * scale;
        // ST-01: picker.cell (glyph cells): hover wash, pressed = that wash darkened 20 % in place with the glyph 1 px down; a pressed
        // swatch drops its hover grow and moves 1 px down inside its (unmoved) ring. Hit-testing (IndexAt) never moves.
        UixStateStyles cellStyles = UixStyleRegistry.Resolve(UixDataStyles.PickerCellClass, theme);
        for (int i = 0; i < count; i++)
        {
            AnimatedValue<float> h = hover[i];
            AnimatedValue<float> s = selectedness[i];
            h.AnimateTo(i == hovered ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            h.Update(deltaTime);
            press[i].AnimateTo(UixItemStates.PressTarget(i, pressedIndex, hovered), motion.Seconds(UixDuration.Fast), standard);
            press[i].Update(deltaTime);
            s.AnimateTo(i == selected ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            s.Update(deltaTime);
            UixRect r = CellRect(i);
            float p = Math.Clamp(press[i].Value, 0f, 1f);
            float dy = UixPixel.RoundHalfUp(cellStyles.Active.OffsetY * p * scale);

            if (swatches is not null)
            {
                RenderSwatch(runtime, c, r, radius, scale, h.Value * (1f - p), s.Value, swatches[i], opacity, dy);
            }
            else if (h.Value > 0.001f || s.Value > 0.001f || p > 0.001f)
            {
                UixColor fill = UixDataStyles.PickerCellFill(cellStyles, c, h.Value, s.Value, p);
                runtime.Shapes.Draw(new UixShapeStyle
                {
                    Rect = UixPixel.Snap(r),
                    Radii = UixCornerRadii.All(radius),
                    FillFrom = fill,
                    FillTo = fill,
                    BorderColor = UixDataStyles.IconItemBorder(c, s.Value),
                    BorderWidth = UixPixel.Line(1f, scale),
                    Opacity = opacity,
                }, ZDepth);
            }

            LoadedTexture? glyph = glyphs[i];
            if (glyph is not null && glyph.TextureId != 0)
            {
                UixColor tint = UixDataStyles.PickerCellText(cellStyles, h.Value, s.Value, p).MultiplyAlpha(opacity).Premultiplied();
                float w = glyph.Width;
                float gh = glyph.Height;
                api.Render.Render2DTexturePremultipliedAlpha(glyph.TextureId,
                    r.CenterX - w * 0.5f, r.CenterY - gh * 0.5f + dy, w, gh, ZDepth, new Vec4f(tint.R, tint.G, tint.B, tint.A));
            }
        }
    }

    private void RenderSwatch(UixRuntime runtime, UixColorTokens c, UixRect r, float radius, float scale, float hovered, float chosen,
        UixColor color, float opacity, float dy)
    {
        if (chosen > 0.001f)
        {
            float d = UixPixel.RoundHalfUp(RingOffset * scale) + UixPixel.Line(RingWidth, scale);
            var ring = UixPixel.Snap(r).Inflate(d);
            runtime.Shapes.Draw(new UixShapeStyle
            {
                Rect = ring,
                Radii = UixCornerRadii.All(radius + d),
                FillFrom = UixColor.Transparent,
                FillTo = UixColor.Transparent,
                BorderColor = c.Text.MultiplyAlpha(chosen),
                BorderWidth = UixPixel.Line(RingWidth, scale),
                Opacity = opacity,
            }, ZDepth);
        }
        float grow = 1f + SwatchHoverGrow * hovered;
        float w = r.Width * grow;
        float h = r.Height * grow;
        var cell = new UixRect(r.CenterX - w * 0.5f, r.CenterY - h * 0.5f + dy, w, h);
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = UixPixel.Snap(cell, grow), // hover grow is a scale animation: snapped only at rest (R7)
            Radii = UixCornerRadii.All(radius * grow),
            FillFrom = color,
            FillTo = color,
            BorderColor = UixDataStyles.SwatchBorder,
            BorderWidth = UixPixel.Line(1f, scale),
            Opacity = opacity,
        }, ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        for (int i = 0; i < glyphs.Length; i++)
        {
            glyphs[i]?.Dispose();
            glyphs[i] = null;
        }
    }
}

public static partial class UixComposerExtensions
{
    /// <summary>
    /// Adds a <see cref="UixChoiceGrid"/>: <paramref name="count"/> cells of <paramref name="cellSize"/> showing
    /// <paramref name="swatches"/> and/or glyphs drawn by <paramref name="drawGlyph"/>. Give a fixed width; a fixed
    /// height of 0 is replaced by the measured grid height. <paramref name="onSelected"/> receives the chosen index.
    /// </summary>
    public static GuiComposer AddUixChoiceGrid(this GuiComposer composer, ElementBounds bounds, int count, float cellSize, float gap,
        IReadOnlyList<UixColor>? swatches = null, UixCellGlyphDrawer? drawGlyph = null, int selectedIndex = -1,
        Action<int>? onSelected = null, string? key = null)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        if (!composer.Composed)
        {
            if (bounds.fixedHeight <= 0 && bounds.fixedWidth > 0)
            {
                bounds.fixedHeight = UixChoiceGrid.MeasureHeight(bounds.fixedWidth, count, cellSize, gap);
            }
            composer.AddInteractiveElement(
                new UixChoiceGrid(composer.Api, bounds, count, cellSize, gap, swatches, drawGlyph, selectedIndex, onSelected), key);
        }
        return composer;
    }

    public static UixChoiceGrid GetUixChoiceGrid(this GuiComposer composer, string key) => (UixChoiceGrid)composer.GetElement(key);
}
