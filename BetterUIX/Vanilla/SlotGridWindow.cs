using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// The resize state of one resizable slot grid window (container dialog, creature contents, creative inventory): the current
/// <see cref="UixGridSize"/> (restored from <see cref="DialogSizeStore"/> under the window's composer key), the drag in
/// progress and the "keep the top-left corner" correction for Fixed (auto-placed) windows. It outlives the composers:
/// every snap step recomposes the window (queued to the main thread, outside the composer's mouse loop) and the new
/// composer's <see cref="UixResizeGrip"/> continues the same drag. Snapping / clamping: the window's
/// <see cref="IUixGridResizeLayout"/> (<see cref="UixSlotGridResizeLayout"/> for a fixed slot count, by default).
/// <para>
/// Size persistence: per composer key in both modes. Position: Movable windows keep their saved top-left (vanilla);
/// Fixed windows are re-placed by vanilla's auto placement on every open (with the saved size) and, while open, keep
/// their top-left corner during and after a resize through a session-only alignment offset.
/// </para>
/// </summary>
internal sealed class SlotGridResizer
{
    private readonly ICoreClientAPI capi;
    private readonly Action<UixGridSize> apply;
    private UixGridSize dragStart;
    private int dragMouseX;
    private int dragMouseY;
    private UixGridSize pending;
    private bool queued;
    private double anchorX;
    private double anchorY;
    private bool keepCorner;
    private double keepAbsX;
    private double keepAbsY;

    /// <param name="key">The composer key (vanilla's saved-position key) the size is remembered under.</param>
    /// <param name="slotCount">Slots in the inventory.</param>
    /// <param name="defaultSize">The size when none was saved.</param>
    /// <param name="apply">Recomposes the window for a new size (main thread, outside any composer loop).</param>
    public SlotGridResizer(ICoreClientAPI capi, string key, int slotCount, UixGridSize defaultSize, Action<UixGridSize> apply)
        : this(capi, key, new UixSlotGridResizeLayout(slotCount), defaultSize, apply)
    {
        SlotCount = Math.Max(0, slotCount);
    }

    /// <param name="key">The composer key (vanilla's saved-position key) the size is remembered under.</param>
    /// <param name="layout">The window's resize rules (clamp, snap, window size).</param>
    /// <param name="defaultSize">The size when none was saved.</param>
    /// <param name="apply">Recomposes the window for a new size (main thread, outside any composer loop).</param>
    public SlotGridResizer(ICoreClientAPI capi, string key, IUixGridResizeLayout layout, UixGridSize defaultSize, Action<UixGridSize> apply)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
        this.apply = apply ?? throw new ArgumentNullException(nameof(apply));
        this.layout = layout ?? throw new ArgumentNullException(nameof(layout));
        Key = key ?? "";
        Size = layout.Clamp(DialogSizeStore.TryGet(Key, out UixGridSize saved) ? saved : defaultSize);
    }

    private IUixGridResizeLayout layout;

    public string Key { get; }

    /// <summary>Slots in the inventory (slot-count resizers only; 0 for other layouts).</summary>
    public int SlotCount { get; }

    /// <summary>
    /// The window's resize rules. Settable for windows whose fixed parts change between composes (the creative inventory's nav width
    /// and control height follow the tabs and the theme); setting it re-clamps <see cref="Size"/>.
    /// </summary>
    public IUixGridResizeLayout Layout
    {
        get => layout;
        set
        {
            layout = value ?? throw new ArgumentNullException(nameof(value));
            Size = layout.Clamp(Size);
        }
    }

    /// <summary>The window size (unscaled) of <see cref="Size"/>.</summary>
    public (float Width, float Height) WindowSize => layout.WindowSize(Size);

    /// <summary>
    /// Shrinks <see cref="Size"/> to the screen for this compose only (not remembered; a saved size larger than the screen comes back
    /// on a bigger screen / smaller GUI scale).
    /// </summary>
    public UixGridSize FittedSize
    {
        get
        {
            float s = Scale;
            return layout.Snap(Size, UixResizeHandle.Corner, 0f, 0f, capi.Render.FrameWidth / s, capi.Render.FrameHeight / s);
        }
    }

    /// <summary>The current (clamped) size the window is composed with.</summary>
    public UixGridSize Size { get; private set; }

    /// <summary>The handle being dragged, or <see cref="UixResizeHandle.None"/>.</summary>
    public UixResizeHandle ActiveHandle { get; private set; }

    public bool IsResizing => ActiveHandle != UixResizeHandle.None;

    /// <summary>The geometry of <see cref="Size"/>.</summary>
    public UixSlotGridDialogGeometry Geometry => UixSlotGridDialogLayout.Compute(SlotCount, Size);

    private bool Immersive => capi.Settings.Bool["immersiveMouseMode"];

    private static float Scale => UixPixel.SafeScale(RuntimeEnv.GUIScale);

    /// <summary>Starts dragging <paramref name="handle"/> at the given (absolute) mouse position.</summary>
    public void Begin(UixResizeHandle handle, int mouseX, int mouseY)
    {
        ActiveHandle = handle;
        // The size on screen (a saved size larger than the screen is shown fitted).
        dragStart = FittedSize;
        dragMouseX = mouseX;
        dragMouseY = mouseY;
    }

    /// <summary>Snaps the dragged size to the mouse position; queues a recompose when it changes.</summary>
    public void Move(int mouseX, int mouseY)
    {
        if (!IsResizing)
        {
            return;
        }
        float s = Scale;
        UixGridSize target = layout.Snap(dragStart, ActiveHandle,
            (mouseX - dragMouseX) / s, (mouseY - dragMouseY) / s, capi.Render.FrameWidth / s, capi.Render.FrameHeight / s);
        if (target == (queued ? pending : Size))
        {
            return;
        }
        pending = target;
        if (queued)
        {
            return;
        }
        queued = true;
        capi.Event.EnqueueMainThreadTask(ApplyPending, "betteruix-resize");
    }

    /// <summary>Ends the drag and remembers the final size.</summary>
    public void End()
    {
        if (!IsResizing)
        {
            return;
        }
        ActiveHandle = UixResizeHandle.None;
        DialogSizeStore.Set(Key, queued ? pending : Size);
    }

    private void ApplyPending()
    {
        queued = false;
        if (pending == Size)
        {
            return;
        }
        Size = pending;
        apply(Size);
    }

    /// <summary>Remembers the window's current top-left corner (absolute) so <see cref="AfterCompose"/> can keep it.</summary>
    public void CaptureCorner(GuiComposer? current)
    {
        keepCorner = current is not null;
        if (current is not null)
        {
            keepAbsX = current.Bounds.absX;
            keepAbsY = current.Bounds.absY;
        }
    }

    /// <summary>
    /// After a compose: for a Fixed (not movable), non-immersive window, re-applies the session corner correction and, when
    /// <see cref="CaptureCorner"/> ran, moves the window so its top-left corner stays where it was (then keeps it on screen).
    /// Movable windows keep vanilla's saved position; immersive (floaty) windows are placed by vanilla every frame.
    /// </summary>
    public void AfterCompose(GuiComposer composer, GuiElementDialogTitleBar? bar)
    {
        bool keep = keepCorner;
        keepCorner = false;
        if (Immersive || bar is null || bar.Movable)
        {
            return;
        }
        ElementBounds b = composer.Bounds;
        double dx = anchorX;
        double dy = anchorY;
        if (dx != 0 || dy != 0)
        {
            Shift(b, dx, dy);
        }
        float s = Scale;
        double moveX = keep ? (keepAbsX - b.absX) / s : 0;
        double moveY = keep ? (keepAbsY - b.absY) / s : 0;
        // Stay on screen (the size is already limited to the screen).
        double right = b.absX / s + moveX + b.OuterWidth / s;
        double bottom = b.absY / s + moveY + b.OuterHeight / s;
        moveX -= Math.Max(0, right - capi.Render.FrameWidth / (double)s);
        moveY -= Math.Max(0, bottom - capi.Render.FrameHeight / (double)s);
        if (Math.Abs(moveX) >= 0.01 || Math.Abs(moveY) >= 0.01)
        {
            anchorX += moveX;
            anchorY += moveY;
            Shift(b, moveX, moveY);
        }
    }

    private static void Shift(ElementBounds b, double dx, double dy)
    {
        b.fixedOffsetX += dx;
        b.fixedOffsetY += dy;
        b.MarkDirtyRecursive();
        b.CalcWorldBounds();
    }
}

/// <summary>
/// The resize grip of a <see cref="SlotGridResizer"/> window: a bounds-less-looking element covering the window that
/// takes presses on the right edge, bottom edge and bottom-right corner (<see cref="UixSlotGridDialogLayout.HitTest"/>),
/// drives the resizer while the mouse moves (marking the moves handled) and ends the drag on release. Draws a small
/// themed dot grip in the corner (muted, brighter while hovered / dragged). Add it FIRST (presses are offered in add
/// order), right after the window surface.
/// </summary>
internal sealed class UixResizeGrip : GuiElement
{
    private readonly SlotGridResizer resizer;
    private readonly GuiComposer composer;
    private readonly AnimatedValue<float> hover = AnimatedValue.Float(0f);

    public UixResizeGrip(ICoreClientAPI capi, SlotGridResizer resizer, GuiComposer composer, ElementBounds bounds)
        : base(capi, bounds)
    {
        this.resizer = resizer ?? throw new ArgumentNullException(nameof(resizer));
        this.composer = composer ?? throw new ArgumentNullException(nameof(composer));
    }

    /// <summary>Drawn (and offering its cursor) after the default-ordered elements.</summary>
    public override double DrawOrder => 1;

    public override bool Focusable => false;

    public override string MouseOverCursor => "move";

    private UixResizeHandle HandleAt(int x, int y)
    {
        float s = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        (float w, float h) = WindowSize;
        return UixSlotGridDialogLayout.HitTest(w, h, (float)((x - Bounds.absX) / s), (float)((y - Bounds.absY) / s));
    }

    /// <summary>The composed window's size (unscaled): this grip covers the window; the resizer's size may differ while a recompose is queued.</summary>
    private (float Width, float Height) WindowSize => ((float)Bounds.fixedWidth, (float)Bounds.fixedHeight);

    public override bool IsPositionInside(int posX, int posY) => resizer.IsResizing || HandleAt(posX, posY) != UixResizeHandle.None;

    public override void OnMouseDown(ICoreClientAPI api, MouseEvent args)
    {
        if (args.Handled)
        {
            return;
        }
        UixResizeHandle handle = HandleAt(args.X, args.Y);
        if (handle == UixResizeHandle.None)
        {
            return;
        }
        resizer.Begin(handle, args.X, args.Y);
        args.Handled = true;
    }

    public override void OnMouseMove(ICoreClientAPI api, MouseEvent args)
    {
        if (!resizer.IsResizing)
        {
            return;
        }
        resizer.Move(args.X, args.Y);
        args.Handled = true;
    }

    public override void OnMouseUp(ICoreClientAPI api, MouseEvent args)
    {
        if (resizer.IsResizing)
        {
            resizer.End();
        }
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (resizer.IsResizing && !UixSafeApi.IsLeftMouseDown(api))
        {
            // The release went elsewhere (dialog closed / another dialog took it): end the drag here.
            resizer.End();
        }
        if (UixRuntime.Current is not { } runtime)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        UixMotion motion = theme.Motion;
        bool active = resizer.IsResizing || HandleAt(api.Input.MouseX, api.Input.MouseY) != UixResizeHandle.None;
        hover.AnimateTo(active ? 1f : 0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        hover.Update(deltaTime);
        float h = Math.Clamp(hover.Value, 0f, 1f);
        UixColor color = UixWindowPartStyles.GripColor(theme, h); // window.grip (CL-03)

        float s = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        (float windowWidth, float windowHeight) = WindowSize;
        UixRect grip = UixSlotGridDialogLayout.GripRect(windowWidth, windowHeight);
        DrawDots(runtime, (float)Bounds.renderX + grip.Right * s, (float)Bounds.renderY + grip.Bottom * s, s, color, composer.zDepth);
    }

    /// <summary>
    /// The grip's triangle of 3 + 2 + 1 dots (<see cref="UixResizeGripLayout"/>) ending at (<paramref name="right"/>, <paramref name="bottom"/>) (render px).
    /// Also used by the showcase's window previews.
    /// </summary>
    internal static void DrawDots(UixRuntime runtime, float right, float bottom, float s, UixColor color, float z)
    {
        float dot = UixPixel.Line(UixResizeGripLayout.DotSize, s);
        float step = UixResizeGripLayout.DotStep * s;
        // A triangle of 3 + 2 + 1 dots in the corner.
        for (int a = 0; a < UixResizeGripLayout.DotRows; a++)
        {
            for (int b = 0; a + b < UixResizeGripLayout.DotRows; b++)
            {
                var r = new UixRect(UixPixel.RoundHalfUp(right - dot - a * step), UixPixel.RoundHalfUp(bottom - dot - b * step), dot, dot);
                runtime.Shapes.Draw(UixShapeStyle.Solid(r, color, dot * 0.5f), z);
            }
        }
    }
}

/// <summary>
/// Composes the grid part of a resizable slot grid window into a composer: the inset well, and either the slot grid alone
/// or (when it scrolls) the themed scrollbar plus the clipped grid, at the geometry of <see cref="UixSlotGridDialogLayout"/>.
/// Shared by the container dialog and the creature contents dialog.
/// </summary>
internal static class SlotGridWindow
{
    public const string GripKey = "betteruix-resize";
    public const string InsetKey = "betteruix-inset";

    /// <summary>
    /// Adds the resize grip covering the window (call right after the surface card, before the title bar, so presses on
    /// the edges reach it first).
    /// </summary>
    public static void AddGrip(GuiComposer composer, ICoreClientAPI capi, SlotGridResizer resizer, UixSlotGridDialogGeometry g)
        => composer.AddInteractiveElement(new UixResizeGrip(capi, resizer, composer, ElementBounds.Fixed(0, 0, g.Width, g.Height)), GripKey);

    /// <summary>Adds the inset and the (scrolling) slot grid under the vanilla keys <paramref name="gridKey"/> / <paramref name="scrollbarKey"/>.</summary>
    public static void AddGrid(GuiComposer composer, IInventory inventory, Action<object> send, UixSlotGridDialogGeometry g,
        string gridKey, string scrollbarKey, Action<float> onScroll)
    {
        composer.AddUixPanel(UixMachineDialogs.Bounds(g.Inset), key: InsetKey);
        if (g.IsScrollable)
        {
            composer.AddUixScrollbar(onScroll, UixMachineDialogs.Bounds(g.Scrollbar), scrollbarKey)
                .BeginClip(UixMachineDialogs.Bounds(g.Clip))
                .AddUixItemSlotGrid(inventory, send, g.Columns, ElementBounds.Fixed(0, 0, g.Grid.Width, g.Grid.Height), gridKey)
                .EndClip();
        }
        else
        {
            composer.AddUixItemSlotGrid(inventory, send, g.Columns, UixMachineDialogs.Bounds(g.Grid), gridKey);
        }
    }

    /// <summary>The scroll math of a geometry (vanilla's scroll range).</summary>
    public static UixSlotGridLayout ScrollLayout(UixSlotGridDialogGeometry g) => new(g.SlotCount, g.Columns, g.VisibleRows);

    /// <summary>The current scroll value of the composer's scrollbar (0 when there is none).</summary>
    public static float ScrollOf(GuiComposer? composer, string scrollbarKey)
        => composer?.GetElement(scrollbarKey) is GuiElementScrollbar scrollbar ? scrollbar.CurrentYPosition : 0f;

    /// <summary>After composing: sets the scrollbar's heights and restores <paramref name="scroll"/> (clamped to the new range).</summary>
    public static void InitScroll(GuiComposer composer, UixSlotGridDialogGeometry g, string scrollbarKey, float scroll)
    {
        if (!g.IsScrollable || composer.GetElement(scrollbarKey) is not GuiElementScrollbar scrollbar)
        {
            return;
        }
        UixSlotGridLayout layout = ScrollLayout(g);
        scrollbar.SetHeights((float)layout.VisibleHeight, (float)(layout.ContentHeight + UixSlotGridLayout.SlotPadding));
        float clamped = (float)layout.ClampScroll(scroll);
        if (clamped > 0f)
        {
            scrollbar.CurrentYPosition = clamped;
            scrollbar.TriggerChanged();
        }
    }

    /// <summary>
    /// Scrolls the grid inside its clip: the grid starts at the clip top and its last row ends inside the clip (vanilla's
    /// <c>OnNewScrollbarvalue</c> starts it 7 px low and cuts the last row).
    /// </summary>
    public static void ApplyScroll(GuiComposer? composer, string gridKey, UixSlotGridDialogGeometry g, float value)
    {
        if (composer?.GetElement(gridKey) is not GuiElementItemSlotGridBase grid)
        {
            return;
        }
        grid.Bounds.fixedY = -ScrollLayout(g).ClampScroll(value);
        grid.Bounds.CalcWorldBounds();
    }
}
