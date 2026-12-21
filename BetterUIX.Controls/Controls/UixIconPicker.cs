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
/// An icon list picker (playground <c>.uix-iconpick</c>): a grid of <see cref="UixIcon"/>s in a well (cells
/// of at least 44px stretched to fill the row), filtered by <see cref="Filter"/> (the composer extension
/// wires a search input to it), with the chosen icon and its name shown below. Hover gives the raised
/// wash, the selection a primary tint and border (motion-fast). Arrow keys move in two dimensions,
/// Home / End jump, Enter / Space choose; the keyboard cell shows the inset focus ring.
/// <para>
/// The grid box keeps the height of the unfiltered set (the playground's 220px max-height scroll is not
/// reproduced: nested scrolling is unsupported), so filtering never moves the controls below.
/// </para>
/// </summary>
public class UixIconPicker : UixElement
{
    private readonly UixIcon[] icons;
    private readonly Dictionary<UixIcon, UixIconTexture> textures = new();
    private readonly Dictionary<UixIcon, AnimatedValue<float>> hover = new();
    private readonly Dictionary<UixIcon, AnimatedValue<float>> press = new();
    private readonly Dictionary<UixIcon, AnimatedValue<float>> selectedness = new();
    private readonly UixTextTexture emptyText;
    private readonly UixTextTexture selectedName;
    private readonly UixIconTexture selectedIcon;
    private List<UixIcon> visible;
    private string filter = "";
    private UixIcon? selected;
    private int focusIndex;
    private int pressedIndex = -1;
    private int releasedIndex = -1;
    private bool pointerRelease;
    private int columns = 1;
    private float cell;
    private bool composed;

    public UixIconPicker(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<UixIcon>? icons = null, UixIcon? selected = null,
        Action<UixIcon>? onSelected = null)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.icons = (icons ?? UixIconNames.All).Distinct().ToArray();
        this.selected = selected;
        OnIconSelected = onSelected;
        visible = this.icons.ToList();
        foreach (UixIcon icon in this.icons)
        {
            textures[icon] = new UixIconTexture(capi);
            hover[icon] = AnimatedValue.Float(0f);
            press[icon] = AnimatedValue.Float(0f);
            selectedness[icon] = AnimatedValue.Float(icon == selected ? 1f : 0f);
        }
        emptyText = new UixTextTexture(capi);
        selectedName = new UixTextTexture(capi);
        selectedIcon = new UixIconTexture(capi);
        focusIndex = Math.Max(0, selected.HasValue ? visible.IndexOf(selected.Value) : 0);
    }

    /// <summary>Raised with the icon the user chose.</summary>
    public Action<UixIcon>? OnIconSelected { get; set; }

    public IReadOnlyList<UixIcon> Icons => icons;

    /// <summary>The icons matching <see cref="Filter"/>, in order.</summary>
    public IReadOnlyList<UixIcon> VisibleIcons => visible;

    /// <summary>The chosen icon. Setting it does not raise <see cref="OnIconSelected"/>.</summary>
    public UixIcon? SelectedIcon
    {
        get => selected;
        set
        {
            selected = value;
            if (composed)
            {
                GenerateSelected();
            }
        }
    }

    /// <summary>Shows only the icons whose name contains this text (see <see cref="UixIconNames.Filter"/>).</summary>
    public string Filter
    {
        get => filter;
        set
        {
            filter = value ?? "";
            visible = UixIconNames.Filter(icons, filter);
            int sel = selected.HasValue ? visible.IndexOf(selected.Value) : -1;
            focusIndex = sel >= 0 ? sel : 0;
            if (composed)
            {
                GenerateEmpty();
            }
        }
    }

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    private static float Inset(UixTheme theme) => UixDataMetrics.Border + UixDataMetrics.IconGridPadding(theme);

    private static CairoFont TextFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    /// <summary>(columns, cell size, grid box height) for <paramref name="count"/> icons at <paramref name="width"/> (unscaled).</summary>
    public static (int Columns, float Cell, float GridHeight) MeasureGrid(float width, int count, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        float inner = Math.Max(0f, width - 2f * Inset(theme));
        float gap = UixDataMetrics.IconGridGap(theme);
        int cols = UixGridLayout.Columns(inner, UixDataMetrics.IconCellMin, gap);
        float size = UixGridLayout.CellSize(inner, cols, gap);
        float grid = UixGridLayout.Height(UixGridLayout.Rows(count, cols), size, gap);
        return (cols, size, 2f * Inset(theme) + Math.Max(grid, size));
    }

    /// <summary>Unscaled height: the grid box, the gap and the "selected" line. Main thread (Cairo).</summary>
    public static float MeasureHeight(float width, int count, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        float line = Math.Max(UixDataMetrics.SelectedIconSize, UixTextTexture.Measure("Ag", TextFont(theme)).Height / GuiScale);
        return MathF.Ceiling(MeasureGrid(width, count, theme).GridHeight + UixDataMetrics.IconPickerGap(theme) + line);
    }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = UixDataMetrics.IconPickerMaxWidth;
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = MeasureHeight((float)Bounds.fixedWidth, icons.Length);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        (columns, cell, _) = MeasureGrid((float)Bounds.fixedWidth, icons.Length, theme);
        foreach (UixIcon icon in icons)
        {
            textures[icon].Generate(icon, UixDataMetrics.IconSize);
        }
        composed = true;
        GenerateEmpty();
        GenerateSelected();
    }

    private void GenerateEmpty()
    {
        string q = filter.Trim();
        emptyText.Generate(visible.Count == 0 ? UixStrings.Text(UixStrings.IconNoMatchKey, UixStrings.IconNoMatchDefault).Replace("{0}", q) : "", TextFont(CurrentTheme));
    }

    private void GenerateSelected()
    {
        if (selected.HasValue)
        {
            selectedIcon.Generate(selected.Value, UixDataMetrics.SelectedIconSize);
            selectedName.Generate(UixIconNames.Name(selected.Value), TextFont(CurrentTheme));
        }
        else
        {
            selectedName.Generate("", TextFont(CurrentTheme));
        }
    }

    private (float X, float Y) GridOrigin(UixTheme theme)
    {
        UixRect rect = LayoutRect;
        float inset = Inset(theme) * GuiScale;
        return (rect.X + inset, rect.Y + inset);
    }

    private float GridBoxHeight(UixTheme theme) => MeasureGrid((float)Bounds.fixedWidth, icons.Length, theme).GridHeight;

    private int IndexAt(int x, int y)
    {
        if (!composed)
        {
            return -1;
        }
        UixTheme theme = CurrentTheme;
        (float ox, float oy) = GridOrigin(theme);
        float scale = GuiScale;
        return UixGridLayout.IndexAt((x - ox) / scale, (y - oy) / scale, columns, cell, UixDataMetrics.IconGridGap(theme), visible.Count);
    }

    private UixRect CellRect(int index, UixTheme theme)
    {
        (float ox, float oy) = GridOrigin(theme);
        float scale = GuiScale;
        float step = (cell + UixDataMetrics.IconGridGap(theme)) * scale;
        return new UixRect(ox + index % columns * step, oy + index / columns * step, cell * scale, cell * scale);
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
        if (hasFocus && Enabled && visible.Count > 0)
        {
            int next = args.KeyCode switch
            {
                (int)GlKeys.Right => UixGridLayout.Move(focusIndex, 1, 0, columns, visible.Count),
                (int)GlKeys.Left => UixGridLayout.Move(focusIndex, -1, 0, columns, visible.Count),
                (int)GlKeys.Down => UixGridLayout.Move(focusIndex, 0, 1, columns, visible.Count),
                (int)GlKeys.Up => UixGridLayout.Move(focusIndex, 0, -1, columns, visible.Count),
                (int)GlKeys.Home => 0,
                (int)GlKeys.End => visible.Count - 1,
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
        else if (focusIndex < 0 || focusIndex >= visible.Count)
        {
            int sel = selected.HasValue ? visible.IndexOf(selected.Value) : -1;
            focusIndex = Math.Max(0, sel);
        }
    }

    protected override void OnActivated()
    {
        int index = pointerRelease ? releasedIndex : focusIndex;
        if (index < 0 || index >= visible.Count)
        {
            return;
        }
        focusIndex = index;
        UixIcon icon = visible[index];
        if (selected == icon)
        {
            return;
        }
        selected = icon;
        GenerateSelected();
        api.Gui.PlaySound("tick");
        OnIconSelected?.Invoke(icon);
    }

    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
    {
        UixTheme theme = CurrentTheme;
        if (!composed || focusIndex < 0 || focusIndex >= visible.Count)
        {
            return base.FocusRingShape(current);
        }
        UixRect c = CellRect(focusIndex, theme);
        float d = 2f * UixFocusRing.Offset * GuiScale;
        return (new UixRect(c.X + d, c.Y + d, c.Width - 2f * d, c.Height - 2f * d), Math.Max(0f, theme.Radii.Md - 2f * UixFocusRing.Offset));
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
        float boxHeight = GridBoxHeight(theme) * scale;
        var box = new UixRect(rect.X, rect.Y, rect.Width, boxHeight);
        runtime.Shapes.Draw(UixDataStyles.Well(theme).ToShapeStyle(box, theme, scale) with { Opacity = opacity }, ZDepth);
        if (!composed)
        {
            return;
        }

        int hovered = Enabled && Interaction.IsHovered ? IndexAt(api.Input.MouseX, api.Input.MouseY) : -1;
        float radius = theme.Radii.Md * scale;
        // ST-01: picker.cell: hover wash, pressed = that wash darkened 20 % in place with the icon 1 px down (IndexAt never moves).
        UixStateStyles cellStyles = UixStyleRegistry.Resolve(UixDataStyles.PickerCellClass, theme);
        for (int i = 0; i < visible.Count; i++)
        {
            UixIcon icon = visible[i];
            AnimatedValue<float> h = hover[icon];
            AnimatedValue<float> s = selectedness[icon];
            AnimatedValue<float> pr = press[icon];
            h.AnimateTo(i == hovered ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            h.Update(deltaTime);
            pr.AnimateTo(UixItemStates.PressTarget(i, pressedIndex, hovered), motion.Seconds(UixDuration.Fast), standard);
            pr.Update(deltaTime);
            s.AnimateTo(icon == selected ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            s.Update(deltaTime);
            UixRect r = CellRect(i, theme);
            float p = Math.Clamp(pr.Value, 0f, 1f);
            if (h.Value > 0.001f || s.Value > 0.001f || p > 0.001f)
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
            textures[icon].RenderCentered(r.CenterX, r.CenterY + UixPixel.RoundHalfUp(cellStyles.Active.OffsetY * p * scale),
                UixDataStyles.PickerCellText(cellStyles, h.Value, s.Value, p).MultiplyAlpha(opacity), ZDepth);
        }
        if (visible.Count == 0 && !emptyText.IsEmpty)
        {
            float pad = theme.Spacing.Get(4) * scale;
            emptyText.Render(box.CenterX - emptyText.Width * 0.5f, box.Y + Math.Min(pad, (box.Height - emptyText.Height) * 0.5f),
                c.TextMuted.MultiplyAlpha(opacity), ZDepth);
        }

        // The chosen icon and its name (playground: a row under the grid).
        if (selected.HasValue)
        {
            float lineTop = box.Bottom + UixDataMetrics.IconPickerGap(theme) * scale;
            float line = Math.Max(UixDataMetrics.SelectedIconSize * scale, selectedName.Height);
            float cy = lineTop + line * 0.5f;
            float iconSize = UixDataMetrics.SelectedIconSize * scale;
            selectedIcon.RenderCentered(rect.X + iconSize * 0.5f, cy, c.Text.MultiplyAlpha(opacity), ZDepth);
            selectedName.Render(rect.X + iconSize + theme.Spacing.Get(2) * scale, cy - selectedName.Height * 0.5f,
                c.Text.MultiplyAlpha(opacity), ZDepth);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixIconTexture t in textures.Values)
        {
            t.Dispose();
        }
        emptyText.Dispose();
        selectedName.Dispose();
        selectedIcon.Dispose();
    }
}
