using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The themed slot drawing shared by <see cref="UixItemSlotGrid"/> and <see cref="UixItemSlotGridExcl"/>: slot frames as
/// SDF wells from theme tokens (<see cref="UixSlotStyles"/>, tinted by a slot's <c>HexBackgroundColor</c>), background
/// icons in the theme's muted colour (texture cached per icon), then items exactly like vanilla (same position, size, z
/// and scissor), the "unavailable" cross and the durability / quantity overlay. The drag-distribute highlight is read from
/// the base class's private state when available. One instance per grid (it owns the icon textures).
/// </summary>
internal sealed class UixSlotGridRenderer : IDisposable
{
    private static readonly FieldInfo? DistributeField = typeof(GuiElementItemSlotGridBase).GetField(
        "distributeStacksPrevStackSizeBySlotId", BindingFlags.Instance | BindingFlags.NonPublic);

    private readonly ICoreClientAPI capi;
    private readonly UixVisual[] visuals = new UixVisual[4];
    private readonly Dictionary<string, LoadedTexture> iconTextures = new(StringComparer.Ordinal);
    private readonly Dictionary<string, UixColor?> backgroundColors = new(StringComparer.Ordinal);
    private UixTheme? visualsTheme;
    private double[]? iconColor;
    private int iconTexturesScaleKey;

    public UixSlotGridRenderer(ICoreClientAPI capi)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
    }

    /// <summary>
    /// Draws the grid's rendered slots themed; false when it cannot (no <see cref="UixRuntime"/>, grid not composed yet):
    /// the caller then draws vanilla. <paramref name="scissorBounds"/> is the grid's protected per-slot scissor array.
    /// </summary>
    public bool Render(GuiElementItemSlotGridBase grid, ElementBounds[]? scissorBounds, int selectedSlotId, float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        ElementBounds[]? slotBounds = grid.SlotBounds;
        LoadedTexture[]? quantities = grid.slotQuantityTextures;
        if (runtime is null || slotBounds is null || scissorBounds is null || quantities is null)
        {
            return false;
        }

        UixTheme theme = runtime.Theme;
        EnsureVisuals(theme);
        float scale = RuntimeEnv.GUIScale;
        double slotPx = GuiElement.scaled(UixSlotGridLayout.SlotSize);
        double padPx = GuiElement.scaled(UixSlotGridLayout.SlotPadding);
        double half = slotPx / 2.0;
        float itemPx = (float)GuiElement.scaled(UixSlotGridLayout.ItemSize);
        IRenderAPI render = capi.Render;
        Vintagestory.API.Datastructures.OrderedDictionary<int, int>? distributing = ReadDistributing(grid);
        Vintagestory.API.Datastructures.OrderedDictionary<int, ItemSlot> rendered = grid.renderedSlots;

        ElementBounds clip = grid.Bounds.ParentBounds;
        double clipTop = clip.absY;
        bool anyDrawn = false;
        int count = Math.Min(rendered.Count, Math.Min(slotBounds.Length, scissorBounds.Length));
        for (int index = 0; index < count; index++)
        {
            ElementBounds bounds = slotBounds[index];
            if (bounds.absY + bounds.absInnerHeight < clipTop)
            {
                continue;
            }
            if (!bounds.PartiallyInside(clip))
            {
                if (anyDrawn)
                {
                    break;
                }
                continue;
            }
            anyDrawn = true;

            int slotId = rendered.GetKeyAtIndex(index);
            ItemSlot slot = rendered.GetValueAtIndex(index);

            bool highlighted = grid.highlightSlotId == slotId || (distributing is not null && distributing.ContainsKey(slotId));
            UixSlotState state = UixSlotStyles.StateFor(grid.hoverSlotId == slotId, highlighted, selectedSlotId == slotId);
            UixVisual visual = visuals[(int)state];
            if (slot.HexBackgroundColor is { } hex && BackgroundColor(hex) is { } tint)
            {
                visual = UixSlotStyles.Tint(visual, tint);
            }
            var rect = new UixRect((float)bounds.renderX, (float)bounds.renderY, (float)bounds.OuterWidth, (float)bounds.OuterHeight);
            runtime.Shapes.Draw(UixSlotStyles.ToShape(visual, rect, scale));

            if ((slot.Itemstack is null || grid.AlwaysRenderIcon) && slot.BackgroundIcon is { } icon)
            {
                int iconTexture = IconTexture(grid.DrawIconHandler, icon, slotPx, padPx);
                if (iconTexture != 0)
                {
                    render.Render2DTexturePremultipliedAlpha(iconTexture, bounds);
                }
            }

            if (slot.Itemstack is null)
            {
                continue;
            }

            render.PushScissor(scissorBounds[index], stacking: true);
            render.RenderItemstackToGui(slot, bounds.renderX + half, bounds.renderY + half, 90.0, itemPx, -1, deltaTime);
            render.PopScissor();

            if (slot.DrawUnavailable && grid.crossedOutTexture is { } crossed)
            {
                render.Render2DTexturePremultipliedAlpha(crossed.TextureId, (int)bounds.renderX, (int)bounds.renderY,
                    crossed.Width, crossed.Height, 250f);
            }
            if (index < quantities.Length && quantities[index] is { TextureId: not 0 } durability)
            {
                render.Render2DTexturePremultipliedAlpha(durability.TextureId, bounds);
            }
        }
        return true;
    }

    private static Vintagestory.API.Datastructures.OrderedDictionary<int, int>? ReadDistributing(GuiElementItemSlotGridBase grid)
    {
        try
        {
            return DistributeField?.GetValue(grid) as Vintagestory.API.Datastructures.OrderedDictionary<int, int>;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private void EnsureVisuals(UixTheme theme)
    {
        if (ReferenceEquals(theme, visualsTheme))
        {
            return;
        }
        visualsTheme = theme;
        for (int i = 0; i < visuals.Length; i++)
        {
            visuals[i] = UixSlotStyles.Resolve(theme, (UixSlotState)i);
        }
        UixColor muted = theme.Colors.TextMuted;
        iconColor = new double[] { muted.R, muted.G, muted.B, UixItemSlotGrid.BackgroundIconAlpha };
        DisposeIconTextures();
    }

    private UixColor? BackgroundColor(string hex)
    {
        if (!backgroundColors.TryGetValue(hex, out UixColor? color))
        {
            color = UixColor.TryFromHex(hex, out UixColor parsed) ? parsed : null;
            backgroundColors[hex] = color;
        }
        return color;
    }

    /// <summary>The cached texture of a slot background icon (drawn like vanilla, in the theme's muted colour).</summary>
    private int IconTexture(DrawIconDelegate? draw, string icon, double slotPx, double padPx)
    {
        int scaleKey = (int)Math.Round(slotPx * 100);
        if (scaleKey != iconTexturesScaleKey)
        {
            DisposeIconTextures();
            iconTexturesScaleKey = scaleKey;
        }
        if (iconTextures.TryGetValue(icon, out LoadedTexture? cached))
        {
            return cached.TextureId;
        }

        var texture = new LoadedTexture(capi);
        iconTextures[icon] = texture;
        int size = Math.Max(1, (int)slotPx);
        if (draw is null)
        {
            return 0;
        }
        try
        {
            using var surface = new ImageSurface(Format.Argb32, size, size);
            using var ctx = new Context(surface);
            int inset = 2 * (int)padPx;
            float inner = (float)(slotPx - 4.0 * padPx);
            draw(ctx, icon, inset, inset, inner, inner, iconColor ?? new double[] { 0, 0, 0, 0.2 });
            capi.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
            iconTextures[icon] = texture;
        }
        catch (Exception ex)
        {
            capi.Logger.Warning("[BetterUIX] Could not draw slot background icon '{0}': {1}", icon, ex.Message);
        }
        return texture.TextureId;
    }

    private void DisposeIconTextures()
    {
        foreach (LoadedTexture texture in iconTextures.Values)
        {
            texture.Dispose();
        }
        iconTextures.Clear();
    }

    /// <summary>Empties the caches (they rebuild lazily on the next frame); safe to call repeatedly.</summary>
    public void Dispose()
    {
        DisposeIconTextures();
        backgroundColors.Clear();
    }
}
