using System;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The themed counterpart of vanilla <see cref="GuiElementItemSlotGridExcl"/> (a slot grid showing every slot except the
/// excluded ones, e.g. the survival backpack without its bag slots): it IS a <see cref="GuiElementItemSlotGridExcl"/>, so
/// vanilla's <c>GetSlotGridExcl(key)</c> casts keep working, and the exclusion grid's own behaviour is untouched (it
/// rebuilds its slot lists on compose and whenever the inventory has dirty slots, so a bag swap that keeps the row count
/// still shows the right slots). Only <see cref="RenderInteractiveElements"/> is replaced, with the same themed drawing as
/// <see cref="UixItemSlotGrid"/> (<see cref="UixSlotGridRenderer"/>: SDF wells, <c>HexBackgroundColor</c> tints, background
/// icons, vanilla item rendering). Without a running <see cref="UixRuntime"/> the vanilla rendering is used.
/// </summary>
public class UixItemSlotGridExcl : GuiElementItemSlotGridExcl
{
    private readonly UixSlotGridRenderer renderer;
    private int composedCount = -1;

    public UixItemSlotGridExcl(ICoreClientAPI capi, IInventory inventory, Action<object> sendPacket, int columns, int[]? excludingSlots,
        ElementBounds bounds)
        : base(capi, inventory, sendPacket, columns, excludingSlots!, bounds)
    {
        renderer = new UixSlotGridRenderer(capi);
    }

    /// <summary>The slot that is drawn as <see cref="UixSlotState.Selected"/>; -1 for none.</summary>
    public int SelectedSlotId { get; set; } = -1;

    /// <summary>
    /// The grid's ortho depth (default <see cref="UixZ.Base"/> 50, the dialog content band): wells draw at it, slot tags and the
    /// "unavailable" cross at it + <see cref="UixZ.SlotTagOffset"/> (STYLE-GUIDE 11, audit LZ-02). Set it to the composer's
    /// <c>zDepth</c> for a dialog drawn at another depth.
    /// </summary>
    public float ZDepth { get; set; } = UixZ.Base;

    /// <summary>
    /// Raised (from the base class's compose, i.e. possibly inside the render pass) when a recompose after the first one
    /// changes the number of available slots, e.g. a bag with more slots was equipped. The owner may need a new layout;
    /// it must not recompose its composer from inside the handler (queue it).
    /// </summary>
    public Action<int>? AvailableCountChanged { get; set; }

    public override void ComposeElements(Cairo.Context ctx, Cairo.ImageSurface surface)
    {
        base.ComposeElements(ctx, surface);
        int count = availableSlots.Count;
        int previous = composedCount;
        composedCount = count;
        if (previous >= 0 && previous != count)
        {
            AvailableCountChanged?.Invoke(count);
        }
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (!renderer.Render(this, scissorBounds, SelectedSlotId, deltaTime, columns: cols, ownerZ: ZDepth))
        {
            base.RenderInteractiveElements(deltaTime);
        }
    }

    /// <summary>Also called by the base class when it recomposes: the caches are only emptied (they rebuild lazily).</summary>
    public override void Dispose()
    {
        base.Dispose();
        renderer?.Dispose();
    }
}
