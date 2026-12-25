using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Showcase.Views;

/// <summary>Something a <see cref="ShowcaseWindowPreview"/> draws inside its window (unscaled, window-relative).</summary>
internal abstract record PreviewPart(UixRect Rect);

/// <summary>The subtle inset well around a slot / recipe grid (the <see cref="UixPanel"/> look).</summary>
internal sealed record InsetPart(UixRect Rect) : PreviewPart(Rect);

/// <summary>
/// One slot / skill cell: the 48 px well at the pitch cell's top-left (<see cref="UixSlotStyles"/>, hover when pointed at),
/// with an optional item (rendered like the game's slot grid) or a glyph stand-in for a skill item icon.
/// <paramref name="Name"/> is shown by a <see cref="HoverNamePart"/> while the cell is hovered.
/// </summary>
internal sealed record SlotPart(UixRect Rect, ItemSlot? Item = null, UixSlotState State = UixSlotState.Normal, UixIcon? Glyph = null,
    string? Name = null) : PreviewPart(Rect);

/// <summary>A machine gauge (progress arrow / flame + fuel bar) whose value is a function of the elapsed seconds (demo loop).</summary>
internal sealed record GaugePart(UixRect Rect, UixMachineGaugeKind Kind, System.Func<float, float> Value) : PreviewPart(Rect);

/// <summary>The barrel's liquid meter: themed well, liquid (a flat colour here; the game draws vanilla's liquid texture), level line, rim.</summary>
internal sealed record LiquidPart(UixRect Rect, float Level, UixColor Color) : PreviewPart(Rect);

/// <summary>A static themed scrollbar (thumb at the top, <paramref name="VisibleFraction"/> of the track long).</summary>
internal sealed record ScrollbarPart(UixRect Rect, float VisibleFraction) : PreviewPart(Rect);

/// <summary>The resize grip's dots in the window's bottom-right corner.</summary>
internal sealed record GripPart(UixRect Rect) : PreviewPart(Rect);

/// <summary>
/// Text showing the hovered <see cref="SlotPart"/>'s name (vanilla's <c>"name"</c> text), else <paramref name="Fallback"/>;
/// <paramref name="Centered"/>: drawn centred in <paramref name="Rect"/> like <c>UixCenteredDynamicText</c>.
/// </summary>
internal sealed record HoverNamePart(UixRect Rect, string Fallback, bool Centered = false) : PreviewPart(Rect);

/// <summary>
/// A display-only preview of a BetterUIX replacement window: the themed card (elevation 4), optionally the compact themed
/// title bar exactly as <see cref="UixThemedDialogTitleBar"/> draws it (divider, title ellipsized by
/// <see cref="UixTitleBarMovableLayout"/> with the full-title tooltip, close icon, inline "Movable" label + compact switch)
/// and the window's <see cref="PreviewPart"/>s, all at the geometry of the real pure layout classes. Nothing talks to the
/// server: the switch toggles locally, the close icon only reports the click. Labels, buttons and other real controls are
/// added by the view on top of it.
/// </summary>
internal class ShowcaseWindowPreview : UixElement
{
    private const float CardElevation = 4f;

    /// <summary><see cref="UixThemedDialogTitleBar"/>'s close icon size.</summary>
    private const float CloseIconSize = 14f;

    private const float GlyphSize = 26f;

    private readonly string? title;
    private readonly float barHeight;
    private readonly Action<string>? report;
    private readonly UixTextTexture titleText;
    private readonly UixTextTexture labelText;
    private readonly UixTextTexture nameText;
    private readonly UixIconTexture closeIcon;
    private readonly UixIconTexture chevron;
    private readonly UixIconTexture downChevron;
    private readonly UixIconTexture flame;
    private readonly Dictionary<UixIcon, UixIconTexture> glyphs = new();
    private readonly TitleBarTitleTooltip titleTooltip;
    private readonly TitleBarStatusText status;
    private readonly AnimatedValue<float> closeHover = AnimatedValue.Float(0f);
    private readonly AnimatedValue<float> switchProgress;
    private readonly AnimatedValue<float> switchHover = AnimatedValue.Float(0f);
    private readonly AnimatedValue<float> gripHover = AnimatedValue.Float(0f);
    private UixTitleBarSwitchLayout switchLayout;
    private UixTheme? bakedTheme;
    private float bakedScale;
    private float bakedWidth = -1f;
    private string? shownName;
    private float elapsed;
    private bool movable;

    /// <param name="bounds">Where the window sits (its size = the window, or a larger reserved area for resizable windows).</param>
    /// <param name="title">The title (null = no title bar, like the tool mode dialog).</param>
    /// <param name="width">Window width (unscaled).</param>
    /// <param name="height">Window height (unscaled).</param>
    /// <param name="report">Shows clicks in the showcase footer.</param>
    /// <param name="barHeight">Title bar height (the compact 26; the world map keeps vanilla's 31).</param>
    public ShowcaseWindowPreview(ICoreClientAPI capi, ElementBounds bounds, string? title, float width, float height,
        IReadOnlyList<PreviewPart> parts, Action<string>? report = null, bool movable = false,
        float barHeight = UixDialogShellLayout.TitleBarHeight)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.title = title;
        this.barHeight = barHeight;
        this.report = report;
        this.movable = movable;
        WindowWidth = width;
        WindowHeight = height;
        Parts = parts ?? throw new ArgumentNullException(nameof(parts));
        titleText = new UixTextTexture(capi);
        labelText = new UixTextTexture(capi);
        nameText = new UixTextTexture(capi);
        closeIcon = new UixIconTexture(capi);
        chevron = new UixIconTexture(capi);
        downChevron = new UixIconTexture(capi);
        flame = new UixIconTexture(capi);
        titleTooltip = new TitleBarTitleTooltip(capi);
        status = new TitleBarStatusText(capi);
        switchProgress = AnimatedValue.Float(movable ? 1f : 0f);
    }

    /// <summary>The title bar's status line (<see cref="UixThemedDialogTitleBar.StatusText"/>; null = none).</summary>
    public string? StatusText
    {
        get => status.Text;
        set => status.Text = value;
    }

    /// <summary>Window width (unscaled); a resizable window changes it.</summary>
    protected float WindowWidth { get; set; }

    /// <summary>Window height (unscaled).</summary>
    protected float WindowHeight { get; set; }

    /// <summary>What is drawn inside the window, in order.</summary>
    protected IReadOnlyList<PreviewPart> Parts { get; set; }

    /// <summary>Whether the grip is hovered / dragged (resizable windows).</summary>
    protected virtual bool GripActive => false;

    /// <summary>Hover effects are off while something is dragged.</summary>
    protected virtual bool SuppressHover => false;

    protected Action<string>? Report => report;

    /// <summary>Render px per unscaled px.</summary>
    protected static float UnitScale => GuiScale;

    /// <summary>Converts an absolute mouse position to window-relative unscaled coordinates.</summary>
    protected (float X, float Y) ToLocal(int x, int y)
        => ((float)((x - Bounds.absX) / UnitScale), (float)((y - Bounds.absY) / UnitScale));

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Handled || args.Button != EnumMouseButton.Left)
        {
            return;
        }
        if (title is not null && bakedTheme is not null)
        {
            float rx = (float)(args.X - Bounds.absX);
            float ry = (float)(args.Y - Bounds.absY);
            if (UixTitleBarMovableLayout.HitTest(switchLayout, rx, ry))
            {
                movable = !movable;
                capi.Gui.PlaySound("toggleswitch");
                report?.Invoke($"{title}: {(movable ? "Movable" : "Fixed")} (preview only)");
                args.Handled = true;
                return;
            }
            if (Contains(UixWorldMapFrameLayout.CloseIconRect(WindowWidth * UnitScale, UnitScale), rx, ry))
            {
                report?.Invoke($"{title}: close (preview only, nothing closes)");
                args.Handled = true;
                return;
            }
        }
        if (OnPress(args.X, args.Y))
        {
            args.Handled = true;
        }
    }

    /// <summary>A left press inside the element that the title bar did not take; true = handled.</summary>
    protected virtual bool OnPress(int x, int y) => false;

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        elapsed += deltaTime;
        UixTheme theme = runtime.Theme;
        float s = UnitScale;
        float x = (float)Bounds.renderX;
        float y = (float)Bounds.renderY;
        float z = ZDepth;
        if (!ReferenceEquals(theme, bakedTheme) || s != bakedScale || WindowWidth != bakedWidth)
        {
            Bake(theme, s);
        }

        UixVisual card = UixCardStyles.WithElevation(UixStyleRegistry.Resolve(UixCardStyles.DefaultClass, theme), CardElevation, false).Normal;
        card = card with { Opacity = card.Opacity * visual.Opacity };
        runtime.Shapes.Draw(card.ToShapeStyle(new UixRect(x, y, WindowWidth * s, WindowHeight * s), theme, s), z);

        if (title is not null)
        {
            RenderTitleBar(runtime, theme, x, y, s, z, deltaTime);
        }
        foreach (PreviewPart part in Parts)
        {
            RenderPart(runtime, theme, part, x, y, s, z, deltaTime);
        }
    }

    /// <summary>Regenerates the textures and the title-bar layout for the theme, GUI scale and window width.</summary>
    private void Bake(UixTheme theme, float s)
    {
        bakedTheme = theme;
        bakedScale = s;
        bakedWidth = WindowWidth;
        shownName = null;
        closeIcon.Generate(UixIcon.Close, CloseIconSize);
        chevron.Generate(UixIcon.ChevronRight, UixMachineDialogLayout.ArrowHeadSize, 3.0);
        downChevron.Generate(UixIcon.ChevronDown, UixMachineDialogLayout.ArrowHeadSize, 3.0);
        flame.Generate(UixIcon.Flame, UixMachineDialogLayout.FlameIconSize);
        foreach (PreviewPart part in Parts)
        {
            if (part is SlotPart { Glyph: { } glyph } && !glyphs.ContainsKey(glyph))
            {
                glyphs[glyph] = new UixIconTexture(api);
            }
        }
        foreach ((UixIcon icon, UixIconTexture texture) in glyphs)
        {
            texture.Generate(icon, GlyphSize);
        }
        if (title is null)
        {
            return;
        }
        // Same layout as UixThemedDialogTitleBar.ComposeTextElements (bar = full window width, render px).
        labelText.Generate(Lang.Get("Movable"), TitleBarMovableSwitch.LabelFont(theme));
        float barW = WindowWidth * s;
        float barH = barHeight * s;
        float titleLeft = UixModalLayout.TitlePaddingLeft * s;
        switchLayout = UixTitleBarMovableLayout.Compute(barW, barH, UixWorldMapFrameLayout.CloseIconRect(barW, s), labelText.Width,
            labelText.Height, titleLeft, s);
        CairoFont titleFont = UixTitleBar.TitleFont(theme);
        string shown = UixTitleBarMovableLayout.Ellipsize(title, switchLayout.TitleMaxWidth, t => UixTextTexture.Measure(t, titleFont).Width);
        titleText.Generate(shown, titleFont);
        titleTooltip.Update(title, shown, titleLeft, titleText.Width, barH);
        status.Layout(titleLeft, titleText.Width, switchLayout.TitleMaxWidth, barH, s);
    }

    private void RenderTitleBar(UixRuntime runtime, UixTheme theme, float x, float y, float s, float z, float deltaTime)
    {
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        System.Func<float, float> easing = UixEasing.Resolve(motion.EasingStandard);
        float width = WindowWidth * s;
        float height = barHeight * s;

        // UixThemedDialogTitleBar.RenderThemed: divider, title, close button, tooltip, switch.
        float thickness = UixPixel.Line(1f, s);
        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(x + s, y + height - thickness, width - 2f * s, thickness),
            UixFeedbackStyles.DividerColor(theme), 0f), z);
        if (!titleText.IsEmpty)
        {
            titleText.Render(x + UixModalLayout.TitlePaddingLeft * s, y + (height - thickness - titleText.Height) * 0.5f, c.Text, z);
        }
        status.Render(theme, x, y, height, thickness, z);

        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        float rx = (float)(mx - Bounds.absX);
        float ry = (float)(my - Bounds.absY);
        bool pointer = !SuppressHover && IsPointerOver(mx, my);
        UixRect closeLocal = UixWorldMapFrameLayout.CloseIconRect(width, s);
        closeHover.AnimateTo(pointer && Contains(UixThemedDialogTitleBar.CloseHit(closeLocal, s), rx, ry) ? 1f : 0f, motion.Seconds(UixDuration.Fast), easing);
        closeHover.Update(deltaTime);
        // The shared compact close recipe (button.close, CO-01 / ST-03), as the real title bar draws it.
        UixThemedDialogTitleBar.DrawCloseButton(runtime, closeIcon, closeLocal.Offset(x, y), closeHover.Value, 0f, 1f, theme, s, z);

        titleTooltip.Render(runtime, this, deltaTime);

        switchProgress.AnimateTo(movable ? 1f : 0f, motion.Seconds(UixDuration.Normal), easing);
        switchProgress.Update(deltaTime);
        switchHover.AnimateTo(pointer && UixTitleBarMovableLayout.HitTest(switchLayout, rx, ry) ? 1f : 0f, motion.Seconds(UixDuration.Fast), easing);
        switchHover.Update(deltaTime);
        TitleBarMovableSwitch.Draw(runtime, switchLayout, x, y, Math.Clamp(switchProgress.Value, 0f, 1f), Math.Clamp(switchHover.Value, 0f, 1f),
            labelText, z);
    }

    private void RenderPart(UixRuntime runtime, UixTheme theme, PreviewPart part, float x, float y, float s, float z, float deltaTime)
    {
        UixColorTokens c = theme.Colors;
        UixRect Place(UixRect r) => new(x + r.X * s, y + r.Y * s, r.Width * s, r.Height * s);
        switch (part)
        {
            case InsetPart inset:
                UixVisual panel = UixStyleRegistry.Resolve(UixFeedbackStyles.PanelClass, theme).Normal;
                runtime.Shapes.Draw(panel.ToShapeStyle(Place(inset.Rect), theme, s), z);
                break;

            case SlotPart slot:
            {
                var well = new UixRect(slot.Rect.X, slot.Rect.Y, (float)UixSlotGridLayout.SlotSize, (float)UixSlotGridLayout.SlotSize);
                bool hovered = IsHovered(well);
                UixSlotState state = slot.State == UixSlotState.Normal && hovered ? UixSlotState.Hover : slot.State;
                UixRect r = Place(well);
                runtime.Shapes.Draw(UixSlotStyles.ToShape(UixSlotStyles.Resolve(theme, state), r, s), z);
                if (slot.Item is { Itemstack: not null } item)
                {
                    api.Render.RenderItemstackToGui(item, r.CenterX, r.CenterY, z + 40f, (float)UixSlotGridLayout.ItemSize * s, -1, deltaTime);
                }
                else if (slot.Glyph is { } glyph && glyphs.TryGetValue(glyph, out UixIconTexture? texture))
                {
                    texture.RenderCentered(r.CenterX, r.CenterY, hovered ? c.Text : c.TextMuted, z);
                }
                break;
            }

            case GaugePart gauge:
            {
                float value = Math.Clamp(gauge.Value(elapsed), 0f, 1f);
                if (gauge.Kind == UixMachineGaugeKind.Flame)
                {
                    UixMachineSymbols.RenderFlame(runtime, theme, flame, gauge.Rect, value, x, y, s, z);
                }
                else if (gauge.Kind == UixMachineGaugeKind.CraftingArrow)
                {
                    UixMachineSymbols.RenderCraftingArrow(runtime, theme, downChevron, gauge.Rect, x, y, s, z);
                }
                else
                {
                    UixMachineSymbols.RenderArrow(runtime, theme, chevron, gauge.Rect, value, x, y, s, z);
                }
                break;
            }

            case LiquidPart liquid:
                RenderLiquid(runtime, theme, Place(liquid.Rect), liquid.Level, liquid.Color, s, z);
                break;

            case ScrollbarPart scrollbar:
            {
                // UixScrollbar's look (thumb at the top: the preview is not scrolled).
                UixRect r = Place(scrollbar.Rect);
                float w = UixScrollView.ThumbWidth * s;
                var track = new UixRect(r.X + (r.Width - w) * 0.5f, r.Y, w, r.Height);
                runtime.Shapes.Draw(UixShapeStyle.Solid(track, c.Border.MultiplyAlpha(0.25f), w * 0.5f), z);
                float fraction = Math.Clamp(scrollbar.VisibleFraction, 0.05f, 1f);
                runtime.Shapes.Draw(UixShapeStyle.Solid(track with { Height = track.Height * fraction }, c.Border, w * 0.5f), z);
                break;
            }

            case GripPart grip:
            {
                gripHover.AnimateTo(GripActive ? 1f : 0f, theme.Motion.Seconds(UixDuration.Fast), UixEasing.Resolve(theme.Motion.EasingStandard));
                gripHover.Update(deltaTime);
                UixColor color = UixColor.Lerp(c.TextMuted.MultiplyAlpha(0.55f), c.Text, Math.Clamp(gripHover.Value, 0f, 1f));
                UixRect r = Place(grip.Rect);
                UixResizeGrip.DrawDots(runtime, r.Right, r.Bottom, s, color, z);
                break;
            }

            case HoverNamePart name:
            {
                string text = HoveredName() ?? name.Fallback;
                if (!string.Equals(text, shownName, StringComparison.Ordinal))
                {
                    shownName = text;
                    nameText.Generate(text, UixSelectorDialogs.NameFont(theme));
                }
                if (!nameText.IsEmpty)
                {
                    UixRect r = Place(name.Rect);
                    float offset = name.Centered ? UixSelectorDialogLayout.CaptionOffset(r.Width, nameText.Width) : 0f;
                    nameText.Render(r.X + offset, r.Y, c.Text, z);
                }
                break;
            }
        }
    }

    /// <summary>UixLiquidMeter's look: themed well, liquid from the level down (flat colour), faint level line, rim.</summary>
    private static void RenderLiquid(UixRuntime runtime, UixTheme theme, UixRect rect, float level, UixColor color, float s, float z)
    {
        float radius = UixLiquidMeter.Radius(theme);
        UixVisual well = UixFeedbackStyles.Panel(theme).Normal with { Radius = radius };
        runtime.Shapes.Draw(well.ToShapeStyle(rect, theme, s), z);
        float f = Math.Clamp(level, 0f, 1f);
        float top = UixMachineGauges.FillTop(f, rect.Height);
        if (f > 0.005f)
        {
            float r = radius * s;
            var fill = new UixRect(rect.X, rect.Y + top, rect.Width, rect.Height - top);
            runtime.Shapes.Draw(UixShapeStyle.Solid(fill, color, r) with { Radii = new UixCornerRadii(0f, 0f, r, r) }, z);
        }
        if (f > 0.005f && f < 0.995f)
        {
            float lineHeight = UixPixel.Line(1.5f, s);
            float inset = UixPixel.RoundHalfUp(2f * s);
            UixRect box = UixPixel.Snap(rect);
            var line = new UixRect(box.X + inset, UixPixel.Center(rect.Y + top, lineHeight), Math.Max(0f, box.Width - 2 * inset), lineHeight);
            runtime.Shapes.Draw(UixShapeStyle.Solid(line, theme.Colors.Text.MultiplyAlpha(0.35f), lineHeight / 2f), z);
        }
        UixVisual rim = new UixVisual
        {
            Radius = radius,
            BorderWidth = 1f,
            BorderColor = theme.Colors.Border,
        }.WithFill(UixColor.Transparent);
        runtime.Shapes.Draw(rim.ToShapeStyle(rect, theme, s), z);
    }

    /// <summary>Whether the pointer is over a window-relative unscaled rect (and nothing covers it).</summary>
    protected bool IsHovered(UixRect local)
    {
        if (SuppressHover)
        {
            return false;
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        (float lx, float ly) = ToLocal(mx, my);
        return Contains(local, lx, ly) && IsPointerOver(mx, my);
    }

    private string? HoveredName()
    {
        foreach (PreviewPart part in Parts)
        {
            if (part is SlotPart { Name: { } name } slot
                && IsHovered(new UixRect(slot.Rect.X, slot.Rect.Y, (float)UixSlotGridLayout.SlotSize, (float)UixSlotGridLayout.SlotSize)))
            {
                return name;
            }
        }
        return null;
    }

    protected static bool Contains(UixRect r, float px, float py) => px >= r.X && px < r.Right && py >= r.Y && py < r.Bottom;

    public override void Dispose()
    {
        base.Dispose();
        titleText.Dispose();
        labelText.Dispose();
        nameText.Dispose();
        closeIcon.Dispose();
        chevron.Dispose();
        downChevron.Dispose();
        flame.Dispose();
        foreach (UixIconTexture texture in glyphs.Values)
        {
            texture.Dispose();
        }
        titleTooltip.Dispose();
        status.Dispose();
    }
}

/// <summary>
/// Sets preview stat bars' values once their bounds are calculated (added after the bars, so it composes after them): value
/// out of <c>max</c>, ticks every max / 10 like the character stats drawer's nutrition bars. Draws nothing.
/// </summary>
internal sealed class ShowcaseStatbarValues : UixPassiveElement
{
    private readonly IReadOnlyList<(UixStatbar Bar, float Value)> bars;
    private readonly float max;

    public ShowcaseStatbarValues(ICoreClientAPI capi, IReadOnlyList<(UixStatbar Bar, float Value)> bars, float max)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        this.bars = bars ?? throw new ArgumentNullException(nameof(bars));
        this.max = max;
    }

    public override void ComposeElements(Cairo.Context ctxStatic, Cairo.ImageSurface surface)
    {
        Bounds.CalcWorldBounds();
        foreach ((UixStatbar bar, float value) in bars)
        {
            bar.Bounds.CalcWorldBounds();
            bar.SetLineInterval(max / 10f);
            bar.SetValues(value, 0f, max);
        }
    }
}

/// <summary>
/// The death screen's backdrop as a preview: the theme's overlay colour (what <c>UixScreenBackdrop</c> draws over the whole
/// screen in game) in a rounded rect standing in for the screen. Undimmed (square corners) it is the screen under a screen that
/// brings its own scrim: the pause menu demo, whose real <c>pause.scrim</c> draws over it.
/// </summary>
internal sealed class ShowcaseBackdrop : UixElement
{
    private readonly double drawOrder;
    private readonly bool dimmed;

    /// <param name="drawOrder">Below the scrim's draw order when a scrim draws over it (the pause menu scrim: -0.3).</param>
    /// <param name="dimmed">Draw the theme overlay over the "screen" (false: the caller's scrim dims it).</param>
    public ShowcaseBackdrop(ICoreClientAPI capi, ElementBounds bounds, double drawOrder = 0, bool dimmed = true)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.drawOrder = drawOrder;
        this.dimmed = dimmed;
    }

    public override double DrawOrder => drawOrder;

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float s = GuiScale;
        var rect = new UixRect((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
        // A faint "screen" behind the overlay so the dimming reads in the light themes too.
        float radius = dimmed ? 6f * s : 0f;
        runtime.Shapes.Draw(UixShapeStyle.Solid(rect, theme.Colors.SurfaceRaised, radius), ZDepth);
        if (dimmed)
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(rect, theme.Colors.Overlay, radius), ZDepth);
        }
    }
}

/// <summary>
/// The resizable slot grid window (BetterUIX container / creature contents dialog) as a preview: the geometry comes from
/// <see cref="UixSlotGridDialogLayout"/> for the current <see cref="UixGridSize"/>; dragging the right edge, the bottom edge
/// or the corner grip snaps to whole slots exactly like the game (<see cref="UixSlotGridDialogLayout.Snap"/>, limited to
/// the reserved area). The slots show the first rows of a client-only inventory (not scrolled).
/// </summary>
internal sealed class ShowcaseSlotGridWindow : ShowcaseWindowPreview
{
    private readonly IInventory inventory;
    private readonly int slotCount;
    private readonly float maxWidth;
    private readonly float maxHeight;
    private UixGridSize size;
    private UixResizeHandle dragHandle = UixResizeHandle.None;
    private UixGridSize dragStart;
    private int dragX;
    private int dragY;

    /// <param name="bounds">The reserved area (<paramref name="maxWidth"/> x <paramref name="maxHeight"/>): the window never grows past it.</param>
    public ShowcaseSlotGridWindow(ICoreClientAPI capi, ElementBounds bounds, string title, IInventory inventory, UixGridSize start,
        float maxWidth, float maxHeight, Action<string> report)
        : base(capi, bounds, title, 0f, 0f, Array.Empty<PreviewPart>(), report)
    {
        this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        slotCount = inventory.Count;
        this.maxWidth = maxWidth;
        this.maxHeight = maxHeight;
        Apply(UixSlotGridDialogLayout.FitInto(slotCount, start, maxWidth, maxHeight));
    }

    protected override bool GripActive => dragHandle != UixResizeHandle.None || HandleAtMouse() != UixResizeHandle.None;

    protected override bool SuppressHover => dragHandle != UixResizeHandle.None;

    public override string MouseOverCursor => GripActive ? "move" : base.MouseOverCursor;

    private UixSlotGridDialogGeometry Geometry => UixSlotGridDialogLayout.Compute(slotCount, size);

    private void Apply(UixGridSize next)
    {
        size = next;
        UixSlotGridDialogGeometry g = Geometry;
        WindowWidth = g.Width;
        WindowHeight = g.Height;
        var parts = new List<PreviewPart> { new InsetPart(g.Inset) };
        int visible = Math.Min(g.SlotCount, g.Columns * g.VisibleRows);
        for (int i = 0; i < visible; i++)
        {
            var cell = new UixRect(g.Grid.X + i % g.Columns * UixSlotGridDialogLayout.Pitch, g.Grid.Y + i / g.Columns * UixSlotGridDialogLayout.Pitch,
                UixSlotGridDialogLayout.Pitch, UixSlotGridDialogLayout.Pitch);
            parts.Add(new SlotPart(cell, inventory[i]));
        }
        if (g.IsScrollable)
        {
            parts.Add(new ScrollbarPart(g.Scrollbar, g.VisibleRows / (float)g.Rows));
        }
        parts.Add(new GripPart(g.Grip));
        Parts = parts;
    }

    private UixResizeHandle HandleAt(int x, int y)
    {
        (float lx, float ly) = ToLocal(x, y);
        return UixSlotGridDialogLayout.HitTest(Geometry, lx, ly);
    }

    private UixResizeHandle HandleAtMouse()
    {
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        return IsPointerOver(mx, my) ? HandleAt(mx, my) : UixResizeHandle.None;
    }

    protected override bool OnPress(int x, int y)
    {
        UixResizeHandle handle = HandleAt(x, y);
        if (handle == UixResizeHandle.None)
        {
            return false;
        }
        dragHandle = handle;
        dragStart = size;
        dragX = x;
        dragY = y;
        return true;
    }

    public override void OnMouseMove(ICoreClientAPI capi, MouseEvent args)
    {
        base.OnMouseMove(capi, args);
        if (dragHandle == UixResizeHandle.None)
        {
            return;
        }
        float s = UnitScale;
        UixGridSize next = UixSlotGridDialogLayout.Snap(slotCount, dragStart, dragHandle, (args.X - dragX) / s, (args.Y - dragY) / s,
            maxWidth, maxHeight);
        if (next != size)
        {
            Apply(next);
        }
        args.Handled = true;
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (dragHandle != UixResizeHandle.None)
        {
            EndDrag();
        }
        base.OnMouseUp(capi, args);
    }

    private void EndDrag()
    {
        dragHandle = UixResizeHandle.None;
        Report?.Invoke($"Window size: {size.Columns} x {size.VisibleRows} slots (preview only, not saved)");
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        if (dragHandle != UixResizeHandle.None && !UixSafeApi.IsLeftMouseDown(api))
        {
            // The release went elsewhere: end the drag here (like UixResizeGrip).
            EndDrag();
        }
        base.RenderElement(deltaTime, visual, runtime);
    }
}

/// <summary>One world map layer row of the sidebar preview.</summary>
internal sealed class MapLayerRow
{
    public MapLayerRow(string name, bool active, bool hasExtras = false)
    {
        Name = name;
        Active = active;
        HasExtras = hasExtras;
    }

    public string Name { get; }

    public bool Active { get; set; }

    /// <summary>The layer shows the extras section (the prospecting ore filter) while active.</summary>
    public bool HasExtras { get; }
}

/// <summary>
/// The world map window as a preview: the map frame (vanilla title bar height, <see cref="UixWorldMapSizing"/> chrome, the
/// themed well <see cref="UixWorldMapFrameLayout.InsetOutset"/> around the map), a mock map, and the in-map layer sidebar
/// drawn like <c>UixMapLayerSidebar</c> at <see cref="UixMapSidebarLayout"/> geometry. Rows and the header toggle locally;
/// the extras section (title + the view's real <see cref="UixSelect"/> ore filter) shows while the prospecting row is on
/// and the panel is expanded. Ore markers follow the filter.
/// </summary>
internal sealed class ShowcaseMapWindow : ShowcaseWindowPreview
{
    private readonly UixRect map;
    private readonly UixRect panelOrigin;
    private readonly float panelWidth;
    private readonly IReadOnlyList<MapLayerRow> rows;
    private readonly string headerTitle;
    private readonly string extrasTitle;
    private readonly double extrasHeight;
    private readonly IReadOnlyList<(float X, float Y, int Ore)> markers;
    private readonly UixTextTexture headerText;
    private readonly UixTextTexture extrasTitleText;
    private readonly UixTextTexture[] rowTexts;
    private readonly UixIconTexture checkIcon;
    private readonly UixIconTexture chevronUp;
    private readonly UixIconTexture chevronDown;
    private readonly AnimatedValue<float> headerHover = AnimatedValue.Float(0f);
    private readonly AnimatedValue<float>[] rowHover;
    private UixTheme? texturesTheme;
    private float texturesScale;
    private bool collapsed;

    /// <param name="map">The map rect (window-relative, unscaled).</param>
    /// <param name="panelWidth">Sidebar width (<see cref="UixMapSidebarLayout.Width"/> of the measured labels).</param>
    /// <param name="extrasHeight">Height of the extras section (<see cref="UixMapSidebarLayout.ExtrasHeight"/>).</param>
    /// <param name="markers">Ore markers (map-relative unscaled position, ore index into the filter: 1.. ; 0 = everything).</param>
    public ShowcaseMapWindow(ICoreClientAPI capi, ElementBounds bounds, string title, float width, float height, UixRect map, float panelWidth,
        IReadOnlyList<MapLayerRow> rows, string headerTitle, string extrasTitle, double extrasHeight,
        IReadOnlyList<(float X, float Y, int Ore)> markers, Action<string> report)
        : base(capi, bounds, title, width, height, Array.Empty<PreviewPart>(), report, movable: false, barHeight: (float)GuiStyle.TitleBarHeight)
    {
        this.map = map;
        this.panelWidth = panelWidth;
        this.rows = rows;
        this.headerTitle = headerTitle;
        this.extrasTitle = extrasTitle;
        this.extrasHeight = extrasHeight;
        this.markers = markers;
        panelOrigin = new UixRect(map.X + (float)UixMapSidebarLayout.Inset, map.Y + (float)UixMapSidebarLayout.Inset, panelWidth, 0f);
        headerText = new UixTextTexture(capi);
        extrasTitleText = new UixTextTexture(capi);
        rowTexts = new UixTextTexture[rows.Count];
        rowHover = new AnimatedValue<float>[rows.Count];
        for (int i = 0; i < rows.Count; i++)
        {
            rowTexts[i] = new UixTextTexture(capi);
            rowHover[i] = AnimatedValue.Float(0f);
        }
        checkIcon = new UixIconTexture(capi);
        chevronUp = new UixIconTexture(capi);
        chevronDown = new UixIconTexture(capi);
    }

    /// <summary>The real ore filter control (hidden while the extras section is not shown).</summary>
    public UixSelect? OreFilter { get; set; }

    /// <summary>The selected ore filter index (0 = everything).</summary>
    public int OreFilterIndex { get; set; }

    private bool ExtrasShown
    {
        get
        {
            if (collapsed)
            {
                return false;
            }
            foreach (MapLayerRow row in rows)
            {
                if (row.HasExtras && row.Active)
                {
                    return true;
                }
            }
            return false;
        }
    }

    private int HitAt(int x, int y)
    {
        (float lx, float ly) = ToLocal(x, y);
        return UixMapSidebarLayout.HitTest(lx - panelOrigin.X, ly - panelOrigin.Y, panelWidth, rows.Count, collapsed);
    }

    protected override bool OnPress(int x, int y)
    {
        int hit = HitAt(x, y);
        if (hit == UixMapSidebarLayout.HeaderHit)
        {
            collapsed = !collapsed;
            api.Gui.PlaySound("menubutton_press");
            Report?.Invoke($"Map layers: {(collapsed ? "collapsed" : "expanded")}");
            return true;
        }
        if (hit >= 0 && hit < rows.Count)
        {
            rows[hit].Active = !rows[hit].Active;
            api.Gui.PlaySound("menubutton_press");
            Report?.Invoke($"Map layer {rows[hit].Name}: {(rows[hit].Active ? "on" : "off")}");
            return true;
        }
        return false;
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        base.RenderElement(deltaTime, visual, runtime);
        if (OreFilter is { } filter)
        {
            filter.Visible = ExtrasShown;
        }
        UixTheme theme = runtime.Theme;
        float s = UnitScale;
        float x0 = (float)Bounds.renderX;
        float y0 = (float)Bounds.renderY;
        RenderMap(runtime, theme, x0, y0, s);
        RenderSidebar(runtime, theme, x0 + panelOrigin.X * s, y0 + panelOrigin.Y * s, s, deltaTime);
    }

    /// <summary>The themed map well (UixMapWell: <see cref="UixDataStyles.Well"/> 3 px outside) and a mock terrain with ore markers.</summary>
    private void RenderMap(UixRuntime runtime, UixTheme theme, float x0, float y0, float s)
    {
        UixColorTokens c = theme.Colors;
        float z = ZDepth;
        UixRect Place(UixRect r) => new(x0 + r.X * s, y0 + r.Y * s, r.Width * s, r.Height * s);
        runtime.Shapes.Draw(UixDataStyles.Well(theme).ToShapeStyle(Place(map.Inflate(UixWorldMapFrameLayout.InsetOutset)), theme, s), z);

        UixColor land = c.Success.Mix(c.Background, 0.72f);
        runtime.Shapes.Draw(UixShapeStyle.Solid(Place(map), land, 0f), z);
        UixColor hills = c.Warning.Mix(c.Background, 0.75f);
        UixColor water = UixColor.FromHex("#3a6ea5").Mix(c.Background, 0.35f);
        var hill = new UixRect(map.X + map.Width * 0.55f, map.Y + map.Height * 0.12f, map.Width * 0.32f, map.Height * 0.38f);
        runtime.Shapes.Draw(UixShapeStyle.Solid(Place(hill), hills, hill.Height * 0.45f * s), z);
        var lake = new UixRect(map.X + map.Width * 0.38f, map.Y + map.Height * 0.58f, map.Width * 0.3f, map.Height * 0.28f);
        runtime.Shapes.Draw(UixShapeStyle.Solid(Place(lake), water, lake.Height * 0.5f * s), z);
        var river = new UixRect(map.X + map.Width * 0.62f, map.Y + map.Height * 0.48f, map.Width * 0.035f, map.Height * 0.2f);
        runtime.Shapes.Draw(UixShapeStyle.Solid(Place(river), water, river.Width * 0.5f * s), z);

        bool prospecting = false;
        foreach (MapLayerRow row in rows)
        {
            prospecting |= row.HasExtras && row.Active;
        }
        if (!prospecting)
        {
            return;
        }
        UixColor[] ore = { c.Warning, c.TextMuted, c.Danger.Mix(c.Warning, 0.4f) };
        foreach ((float mx, float my, int kind) in markers)
        {
            if (OreFilterIndex != 0 && OreFilterIndex != kind)
            {
                continue;
            }
            const float size = 9f;
            var dot = new UixRect(map.X + mx - size / 2f, map.Y + my - size / 2f, size, size);
            UixVisual marker = new UixVisual { Radius = size / 2f, BorderWidth = 1f, BorderColor = c.Background }
                .WithFill(ore[Math.Clamp(kind - 1, 0, ore.Length - 1)]);
            runtime.Shapes.Draw(marker.ToShapeStyle(Place(dot), theme, s), z);
        }
    }

    /// <summary>UixMapLayerSidebar.RenderThemed (panel, header + chevron, check rows, extras divider + title).</summary>
    private void RenderSidebar(UixRuntime runtime, UixTheme theme, float x0, float y0, float scale, float deltaTime)
    {
        if (!ReferenceEquals(theme, texturesTheme) || scale != texturesScale)
        {
            CairoFont labelFont = UixMapLayerSidebar.LabelFont(theme);
            CairoFont sectionFont = UixMapLayerSidebar.SectionFont(theme);
            headerText.Generate(headerTitle, sectionFont);
            for (int i = 0; i < rows.Count; i++)
            {
                rowTexts[i].Generate(rows[i].Name, labelFont);
            }
            extrasTitleText.Generate(extrasTitle, sectionFont);
            checkIcon.Generate(UixIcon.Check, (float)UixMapSidebarLayout.CheckSize - 2f, strokeWidth: 2.0);
            chevronUp.Generate(UixIcon.ChevronUp, (float)UixMapSidebarLayout.ChevronSize);
            chevronDown.Generate(UixIcon.ChevronDown, (float)UixMapSidebarLayout.ChevronSize);
            texturesTheme = theme;
            texturesScale = scale;
        }
        float z = ZDepth;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        System.Func<float, float> easing = UixEasing.Resolve(motion.EasingStandard);
        float fast = motion.Seconds(UixDuration.Fast);
        float width = panelWidth * scale;
        float pad = (float)UixMapSidebarLayout.Padding * scale;
        bool showExtras = ExtrasShown;
        float rowsHeight = (float)(UixMapSidebarLayout.RowsHeight(rows.Count, collapsed) * scale);
        float height = rowsHeight + (showExtras ? (float)(extrasHeight * scale) : 0f);

        UixVisual panel = UixSelectionStyles.RaisedSurface(theme, theme.Radii.Md, 2f);
        panel = panel with { Opacity = panel.Opacity * UixMapSidebarLayout.PanelOpacity };
        runtime.Shapes.Draw(panel.ToShapeStyle(new UixRect(x0, y0, width, height), theme, scale), z);

        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        int hit = IsPointerOver(mx, my) ? HitAt(mx, my) : UixMapSidebarLayout.NoHit;
        // The sidebar keeps its own wash; the popup rows' highlight (UixSelectionStyles.ItemHighlight) is lighter.
        UixColor wash = c.SurfaceRaised;
        float radius = theme.Radii.Sm * scale;

        float headerTop = y0 + pad;
        float headerHeight = (float)UixMapSidebarLayout.HeaderHeight * scale;
        headerHover.AnimateTo(hit == UixMapSidebarLayout.HeaderHit ? 1f : 0f, fast, easing);
        headerHover.Update(deltaTime);
        DrawWash(runtime, new UixRect(x0 + pad * 0.5f, headerTop, width - pad, headerHeight), wash, headerHover.Value, radius, z);
        headerText.Render(x0 + pad, headerTop + (headerHeight - headerText.Height) * 0.5f, c.TextMuted, z);
        (collapsed ? chevronDown : chevronUp).RenderCentered(x0 + width - pad - (float)UixMapSidebarLayout.ChevronSize * scale * 0.5f,
            headerTop + headerHeight * 0.5f, UixColor.Lerp(c.TextMuted, c.Text, headerHover.Value), z);

        if (!collapsed)
        {
            float rowHeight = (float)UixMapSidebarLayout.RowHeight * scale;
            float box = (float)UixMapSidebarLayout.CheckSize * scale;
            for (int i = 0; i < rows.Count; i++)
            {
                float top = y0 + (float)UixMapSidebarLayout.RowTop(i) * scale;
                rowHover[i].AnimateTo(hit == i ? 1f : 0f, fast, easing);
                rowHover[i].Update(deltaTime);
                DrawWash(runtime, new UixRect(x0 + pad * 0.5f, top, width - pad, rowHeight), wash, rowHover[i].Value, radius, z);
                bool active = rows[i].Active;
                float cy = top + rowHeight * 0.5f;
                var boxRect = new UixRect(x0 + pad, cy - box * 0.5f, box, box);
                UixVisual boxVisual = new UixVisual
                {
                    BorderColor = active ? c.Primary : c.Border,
                    BorderWidth = 1f,
                    Radius = theme.Radii.Sm,
                }.WithFill(active ? c.Primary : c.SurfaceRaised);
                runtime.Shapes.Draw(boxVisual.ToShapeStyle(boxRect, theme, scale), z);
                if (active)
                {
                    checkIcon.RenderCentered(boxRect.CenterX, boxRect.CenterY, c.OnPrimary, z);
                }
                UixTextTexture label = rowTexts[i];
                label.Render(boxRect.Right + (float)UixMapSidebarLayout.LabelGap * scale, cy - label.Height * 0.5f, active ? c.Text : c.TextMuted, z);
            }
        }

        if (showExtras)
        {
            float top = y0 + (float)(UixMapSidebarLayout.RowsHeight(rows.Count, false) * scale);
            float line = UixPixel.Line(1f, scale);
            runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(x0 + pad, top, width - 2f * pad, line), UixFeedbackStyles.DividerColor(theme), 0f), z);
            extrasTitleText.Render(x0 + pad, top + (float)UixMapSidebarLayout.SectionGap * scale, c.TextMuted, z);
        }
    }

    private static void DrawWash(UixRuntime runtime, UixRect rect, UixColor color, float strength, float radius, float z)
    {
        if (strength > 0.001f)
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(rect, color, radius) with { Opacity = strength }, z);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        headerText.Dispose();
        extrasTitleText.Dispose();
        foreach (UixTextTexture text in rowTexts)
        {
            text.Dispose();
        }
        checkIcon.Dispose();
        chevronUp.Dispose();
        chevronDown.Dispose();
    }
}
