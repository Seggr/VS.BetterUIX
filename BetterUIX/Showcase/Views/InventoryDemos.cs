using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// A display-only <see cref="UixItemSlotGrid"/> over a client-only sample inventory: clicks (<c>CanClickSlot</c>),
/// <see cref="SlotClick"/>, Ctrl/Shift+wheel and the keyboard are disabled, so nothing is ever moved or sent to the server.
/// Hover still works (frame + the vanilla item tooltip). Slots scrolled out of the showcase viewport do not take hover, and
/// the hovered slot is left (tooltip hidden) when the view stops showing or the grid is disposed.
/// </summary>
internal sealed class ShowcaseSlotGrid : UixItemSlotGrid
{
    private const int HoverPollMs = 250;

    private readonly Func<bool> isShowing;
    private bool polling;

    public ShowcaseSlotGrid(ICoreClientAPI capi, IInventory inventory, int columns, ElementBounds bounds, Func<bool> isShowing)
        : base(capi, inventory, _ => { }, columns, null, bounds)
    {
        this.isShowing = isShowing ?? throw new ArgumentNullException(nameof(isShowing));
        CanClickSlot = _ => false;
        KeyboardControlEnabled = false;
    }

    public override void SlotClick(ICoreClientAPI capi, int slotId, EnumMouseButton mouseButton, bool shiftPressed, bool ctrlPressed,
        bool altPressed)
    {
        // Display only.
    }

    public override void OnMouseMove(ICoreClientAPI capi, MouseEvent args)
    {
        if (InsideClipBounds is { } clip && !clip.PointInside(args.X, args.Y))
        {
            LeaveHover();
            return;
        }
        base.OnMouseMove(capi, args);
        if (hoverSlotId != -1 && !polling)
        {
            polling = true;
            api.Event.RegisterCallback(_ => PollHover(), HoverPollMs, true);
        }
    }

    /// <summary>Hides the item tooltip once the showcase is closed or the view switched while a slot is hovered.</summary>
    private void PollHover()
    {
        if (hoverSlotId == -1)
        {
            polling = false;
            return;
        }
        if (!isShowing())
        {
            polling = false;
            LeaveHover();
            return;
        }
        api.Event.RegisterCallback(_ => PollHover(), HoverPollMs, true);
    }

    private void LeaveHover()
    {
        if (hoverSlotId != -1)
        {
            int id = hoverSlotId;
            hoverSlotId = -1;
            if (id >= 0 && id < inventory.Count && inventory[id] is { } slot)
            {
                api.Input.TriggerOnMouseLeaveSlot(slot);
            }
        }
    }

    public override void Dispose()
    {
        LeaveHover();
        base.Dispose();
    }
}

/// <summary>
/// The four slot frame states side by side (<see cref="UixSlotStyles.Resolve"/>: normal, hover, highlighted, selected), one
/// per <see cref="ColumnWidth"/> column, frames left-aligned in their column (the view puts the captions below).
/// </summary>
internal sealed class ShowcaseSlotStates : UixElement
{
    /// <summary>Unscaled width of one state column (frame + room for its caption).</summary>
    public const double ColumnWidth = 100;

    public static readonly UixSlotState[] States = { UixSlotState.Normal, UixSlotState.Hover, UixSlotState.Highlighted, UixSlotState.Selected };

    public ShowcaseSlotStates(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
    }

    public static double Width => ColumnWidth * (States.Length - 1) + UixSlotGridLayout.SlotSize;

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        float size = (float)UixSlotGridLayout.SlotSize * scale;
        for (int i = 0; i < States.Length; i++)
        {
            UixVisual frame = UixSlotStyles.Resolve(runtime.Theme, States[i]);
            frame = frame with { Opacity = frame.Opacity * visual.Opacity };
            var r = new UixRect(rect.X + (float)(i * ColumnWidth) * scale, rect.Y, size, size);
            runtime.Shapes.Draw(UixSlotStyles.ToShape(frame, r, scale), ZDepth);
        }
    }
}

/// <summary>
/// A static preview of the themed hotbar (<see cref="UixHotbarStyles.Panel"/> behind the offhand slot and the 10 hotbar
/// slots, the empty skill-item gap between them, the active slot drawn <see cref="UixSlotState.Selected"/>), using the
/// vanilla geometry of <see cref="UixHotbarLayout.VanillaFallback"/>. The backpack slots are left out (they sit at the far
/// right of the 850 px bar). Scaled down uniformly when the content area is narrower than the bar.
/// </summary>
internal sealed class ShowcaseHotbarPreview : UixElement
{
    private readonly IReadOnlyList<ItemSlot?> items;
    private readonly int activeIndex;
    private readonly float fit;

    /// <param name="items">Item per hotbar slot (index 0..9; missing / null = empty).</param>
    /// <param name="activeIndex">The active hotbar slot (0..9; anything else = none).</param>
    /// <param name="fit">Uniform scale of the preview (≤ 1; from <see cref="Measure"/>).</param>
    public ShowcaseHotbarPreview(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<ItemSlot?> items, int activeIndex, float fit)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.items = items ?? throw new ArgumentNullException(nameof(items));
        this.activeIndex = activeIndex;
        this.fit = float.IsFinite(fit) && fit > 0f ? Math.Min(1f, fit) : 1f;
    }

    /// <summary>
    /// Unscaled local geometry at fit 1: the panel at (0, 0), the offhand slot and the 10 hotbar slots inside it.
    /// </summary>
    public static (UixRect Panel, UixRect Offhand, UixRect[] Hotbar) Geometry()
    {
        UixHotbarSlotRects v = UixHotbarLayout.VanillaFallback(UixHotbarLayout.VanillaBarWidth, 0f, 1f);
        var slots = new List<UixRect> { v.Offhand };
        slots.AddRange(v.Hotbar);
        UixRect panel = UixHotbarLayout.PanelRect(slots, UixHotbarLayout.PanelPadding) ?? default;
        UixRect Local(UixRect r) => new(r.X - panel.X, r.Y - panel.Y, r.Width, r.Height);
        var hotbar = new UixRect[v.Hotbar.Count];
        for (int i = 0; i < hotbar.Length; i++)
        {
            hotbar[i] = Local(v.Hotbar[i]);
        }
        return (new UixRect(0f, 0f, panel.Width, panel.Height), Local(v.Offhand), hotbar);
    }

    /// <summary>Fit factor and unscaled size of the preview for <paramref name="availableWidth"/>.</summary>
    public static (float Fit, double Width, double Height) Measure(double availableWidth)
    {
        UixRect panel = Geometry().Panel;
        float fit = availableWidth > 0 && panel.Width > 0f ? (float)Math.Min(1.0, availableWidth / panel.Width) : 1f;
        return (fit, Math.Ceiling(panel.Width * fit), Math.Ceiling(panel.Height * fit));
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float s = GuiScale * fit;
        UixRect origin = LayoutRect;
        (UixRect panel, UixRect offhand, UixRect[] hotbar) = Geometry();
        UixRect Place(UixRect r) => new(origin.X + r.X * s, origin.Y + r.Y * s, r.Width * s, r.Height * s);

        UixVisual panelVisual = UixHotbarStyles.Panel(theme);
        panelVisual = panelVisual with { Opacity = panelVisual.Opacity * visual.Opacity };
        runtime.Shapes.Draw(panelVisual.ToShapeStyle(Place(panel), theme, s), ZDepth);

        DrawSlot(runtime, theme, Place(offhand), UixSlotState.Normal, s, visual.Opacity);
        for (int i = 0; i < hotbar.Length; i++)
        {
            UixRect r = Place(hotbar[i]);
            DrawSlot(runtime, theme, r, i == activeIndex ? UixSlotState.Selected : UixSlotState.Normal, s, visual.Opacity);
            if (i < items.Count && items[i] is { Itemstack: not null } slot)
            {
                api.Render.RenderItemstackToGui(slot, r.CenterX, r.CenterY, ZDepth + 40f, (float)UixSlotGridLayout.ItemSize * s, -1, deltaTime);
            }
        }
    }

    private void DrawSlot(UixRuntime runtime, UixTheme theme, UixRect rect, UixSlotState state, float scale, float opacity)
    {
        UixVisual frame = UixSlotStyles.Resolve(theme, state);
        frame = frame with { Opacity = frame.Opacity * opacity };
        runtime.Shapes.Draw(UixSlotStyles.ToShape(frame, rect, scale), ZDepth + 1f);
    }
}
