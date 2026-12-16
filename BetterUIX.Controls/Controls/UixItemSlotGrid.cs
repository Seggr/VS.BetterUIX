using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A themed item slot grid: a <see cref="GuiElementItemSlotGrid"/> (so <c>GetSlotGrid</c>, mods that look for the
/// vanilla type and all mouse / keyboard / drag-distribute / dirty-slot logic keep working) whose slot frames are
/// drawn as SDF wells from theme tokens (<see cref="UixSlotStyles"/>) instead of the vanilla Cairo textures.
/// <para>
/// Composing is the vanilla one (slot bounds, scissor bounds, durability overlays); only
/// <see cref="RenderInteractiveElements"/> is replaced. Items are drawn exactly like vanilla (same position, size,
/// z and scissor), then the vanilla durability bar and "unavailable" cross. Slot background icons and background
/// colours are reproduced (icon texture cached per icon, colour tints the well). The drag-distribute highlight is
/// read from the base class's private state when available; the "slot notified" shake is not reproduced.
/// Without a running <see cref="UixRuntime"/> the vanilla rendering is used. The drawing is shared with
/// <see cref="UixItemSlotGridExcl"/> (<see cref="UixSlotGridRenderer"/>).
/// </para>
/// </summary>
public class UixItemSlotGrid : GuiElementItemSlotGrid
{
    /// <summary>Alpha of slot background icons (vanilla draws them black at 0.2 on its light slot).</summary>
    public const float BackgroundIconAlpha = 0.35f;

    private readonly UixSlotGridRenderer renderer;

    public UixItemSlotGrid(ICoreClientAPI capi, IInventory inventory, Action<object> sendPacket, int columns, int[]? visibleSlots,
        ElementBounds bounds)
        : base(capi, inventory, sendPacket, columns, visibleSlots!, bounds)
    {
        renderer = new UixSlotGridRenderer(capi);
    }

    /// <summary>The slot that is drawn as <see cref="UixSlotState.Selected"/> (e.g. a bar's active slot); -1 for none.</summary>
    public int SelectedSlotId { get; set; } = -1;

    /// <summary>
    /// The grid's ortho depth (default <see cref="UixZ.Base"/> 50, the dialog content band): wells draw at it, slot tags and the
    /// "unavailable" cross at it + <see cref="UixZ.SlotTagOffset"/> (STYLE-GUIDE 11, audit LZ-02). Set it to the composer's
    /// <c>zDepth</c> for a dialog drawn at another depth.
    /// </summary>
    public float ZDepth { get; set; } = UixZ.Base;

    /// <summary>
    /// Optional tag drawn over a slot's top-left corner (batch 6d G8, e.g. the trader's price tags): called per drawn slot that holds
    /// a stack; null or empty = no tag. Drawn with the <c>slot.tag</c> style class (<see cref="UixSlotTagLayout"/> geometry).
    /// </summary>
    public System.Func<ItemSlot, string?>? SlotTag { get; set; }

    /// <summary>Icon after the tag text (e.g. <see cref="UixIcon.Settings"/> as the currency gear, coloured by the <c>currency</c> class); null = none.</summary>
    public UixIcon? SlotTagIcon { get; set; }

    /// <summary>The grid's layout (slot count = rendered slots).</summary>
    public UixSlotGridLayout Layout => new(renderedSlots.Count, cols);

    /// <summary>
    /// Optional hint for EMPTY slots of this grid (e.g. a pot icon and "Cooking container" on a slot that only takes cooking
    /// containers): a faint icon in the well (style class <c>slot.hint</c>) and a tooltip while the empty slot is hovered. Slots with a
    /// vanilla <c>BackgroundIcon</c> keep that icon instead. Null = none. Drawn only on the themed path.
    /// </summary>
    public UixSlotHint? EmptySlotHint
    {
        get => emptySlotHint;
        set
        {
            emptySlotHint = value;
            hintTooltip?.Dispose();
            hintTooltip = null;
        }
    }

    private UixSlotHint? emptySlotHint;
    private UixIconTexture? hintIcon;
    private UixIcon? hintIconKind;
    private int hintScaleKey;
    private UixTooltipPresenter? hintTooltip;
    private UixTheme? hintTheme;
    private int hintTooltipScaleKey;

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (!renderer.Render(this, scissorBounds, SelectedSlotId, deltaTime, SlotTag, SlotTagIcon, cols, ZDepth))
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        if (emptySlotHint is { } hint && UixRuntime.Current is { } runtime)
        {
            RenderEmptySlotHint(runtime, hint, deltaTime);
        }
    }

    /// <summary>The hint icon in every drawn empty slot (above the well) and the hint tooltip over a hovered empty slot.</summary>
    private void RenderEmptySlotHint(UixRuntime runtime, UixSlotHint hint, float deltaTime)
    {
        ElementBounds[]? slotBounds = SlotBounds;
        if (slotBounds is null)
        {
            return;
        }
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        int scaleKey = (int)Math.Round(scale * 100f);
        hintIcon ??= new UixIconTexture(api);
        if (hintIconKind != hint.Icon || hintScaleKey != scaleKey || hintIcon.IsEmpty)
        {
            hintIcon.Generate(hint.Icon, UixSlotHint.IconSize);
            hintIconKind = hint.Icon;
            hintScaleKey = scaleKey;
        }
        UixTheme theme = runtime.Theme;
        ElementBounds clip = Bounds.ParentBounds;
        int count = Math.Min(renderedSlots.Count, slotBounds.Length);
        UixRect? hoveredEmpty = null;
        for (int index = 0; index < count; index++)
        {
            ElementBounds bounds = slotBounds[index];
            ItemSlot slot = renderedSlots.GetValueAtIndex(index);
            if (!UixSlotHint.ShowsIn(slot.Itemstack is null, slot.BackgroundIcon) || !bounds.PartiallyInside(clip))
            {
                continue;
            }
            bool hovered = hoverSlotId == renderedSlots.GetKeyAtIndex(index);
            var rect = new UixRect((float)bounds.renderX, (float)bounds.renderY, (float)bounds.OuterWidth, (float)bounds.OuterHeight);
            hintIcon.RenderCentered(rect.CenterX, rect.CenterY, UixSlotHintStyles.IconColor(theme, hovered), ZDepth + 1f);
            if (hovered && hint.ShowsTooltip(true, slot.BackgroundIcon))
            {
                hoveredEmpty = rect;
            }
        }
        if (string.IsNullOrEmpty(hint.Tooltip))
        {
            return;
        }
        if (hintTooltip is null || !ReferenceEquals(hintTheme, theme) || hintTooltipScaleKey != scaleKey)
        {
            // Fonts are baked at Generate at the GUI scale: a new theme, scale (or a new hint) regenerates the tooltip.
            hintTooltip?.Dispose();
            hintTooltip = new UixTooltipPresenter(api, hint.Tooltip);
            hintTooltip.Generate();
            hintTheme = theme;
            hintTooltipScaleKey = scaleKey;
        }
        bool show = hoveredEmpty.HasValue && !UixOverlays.IsPointerCovered;
        hintTooltip.Render(runtime, hoveredEmpty ?? default, show, false, UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    /// <summary>
    /// Also called by the base class when it recomposes (inventory size change), so the caches are only emptied:
    /// they rebuild lazily on the next frame.
    /// </summary>
    public override void Dispose()
    {
        base.Dispose();
        renderer?.Dispose();
        hintIcon?.Dispose();
        hintIcon = null;
        hintIconKind = null;
        hintTooltip?.Dispose();
        hintTooltip = null;
        hintTheme = null;
    }
}
