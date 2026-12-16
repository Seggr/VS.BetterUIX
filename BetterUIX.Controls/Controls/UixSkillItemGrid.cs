using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A themed skill item grid (tool modes, recipe selector): a <see cref="GuiElementSkillItemGrid"/> (so
/// <c>GetSkillItemGrid(key)</c>, <see cref="GuiElementSkillItemGrid.OnSlotClick"/>,
/// <see cref="GuiElementSkillItemGrid.OnSlotOver"/>, <see cref="GuiElementSkillItemGrid.selectedIndex"/> and vanilla's
/// click handling keep working) whose cells are drawn as SDF slot wells from theme tokens (<see cref="UixSlotStyles"/>:
/// normal, hover, selected) instead of vanilla's Cairo slots and white hover overlay.
/// <para>
/// The skill items are drawn exactly like vanilla: <see cref="SkillItem.Texture"/> (premultiplied or not) and
/// <see cref="SkillItem.RenderHandler"/> at the cell origin + 1 px, clipped to the cell minus 1 px on each side. The hover
/// test and the moment <see cref="GuiElementSkillItemGrid.OnSlotOver"/> fires (every frame a cell, padding included, is
/// under the mouse) are vanilla's (<see cref="UixSkillItemGridLayout.HoverIndex"/>). Without a running
/// <see cref="UixRuntime"/> at compose time the vanilla rendering is used for the element's life.
/// </para>
/// <para>
/// Inside a clip (<c>BeginClip</c>, <see cref="GuiElement.InsideClipBounds"/>; the scrolling recipe selector moves the grid's bounds
/// under it) only the rows in the clip are drawn (<see cref="UixSkillItemGridLayout.RowsInView"/>) and a cell counts as hovered only
/// while the mouse is inside the clip too, so a row scrolled out of view is neither drawn nor reported to
/// <see cref="GuiElementSkillItemGrid.OnSlotOver"/>. Clicks need nothing extra: vanilla only delivers them inside the clip
/// (<see cref="GuiElement.IsPositionInside"/>) and computes the cell from the moved bounds.
/// </para>
/// </summary>
public class UixSkillItemGrid : GuiElementSkillItemGrid
{
    private readonly List<SkillItem> items;
    private readonly UixVisual[] visuals = new UixVisual[4];
    private UixTheme? visualsTheme;
    private bool vanillaLook;

    public UixSkillItemGrid(ICoreClientAPI capi, List<SkillItem> skillItems, int columns, int rows, Action<int> onSlotClick, ElementBounds bounds)
        : base(capi, skillItems ?? throw new ArgumentNullException(nameof(skillItems)), columns, rows, onSlotClick, bounds)
    {
        items = skillItems;
        Layout = new UixSkillItemGridLayout(columns, rows);
    }

    /// <summary>The grid's cell layout.</summary>
    public UixSkillItemGridLayout Layout { get; }

    /// <summary>The cell under the mouse during the last rendered frame; -1 for none.</summary>
    public int HoveredIndex { get; private set; } = -1;

    public override void ComposeElements(Context ctx, ImageSurface surface)
    {
        vanillaLook = UixRuntime.Current is null;
        if (vanillaLook)
        {
            base.ComposeElements(ctx, surface);
            return;
        }
        // The slots are drawn per frame (SDF); nothing goes onto the static surface.
        Bounds.CalcWorldBounds();
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (vanillaLook || runtime is null)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }

        EnsureVisuals(runtime.Theme);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        double slotPx = scaled(UixSkillItemGridLayout.SlotSize);
        double pitchPx = scaled(UixSkillItemGridLayout.Pitch);
        IRenderAPI render = api.Render;
        UixSkillItemGridLayout layout = Layout;

        int mouseX = api.Input.MouseX - (int)Bounds.absX;
        int mouseY = api.Input.MouseY - (int)Bounds.absY;
        ElementBounds? clipBounds = InsideClipBounds;
        bool mouseInClip = clipBounds is null || clipBounds.PointInside(api.Input.MouseX, api.Input.MouseY);
        int hover = mouseInClip ? layout.HoverIndex(mouseX, mouseY, scale) : -1;
        HoveredIndex = hover;

        // In a clip: only the rows that show (a long scrolled grid draws a handful of rows, not every cell).
        (int firstRow, int endRow) = clipBounds is null
            ? (0, layout.Rows)
            : layout.RowsInView(clipBounds.renderY - Bounds.renderY, clipBounds.OuterHeight, scale);
        int cells = Math.Min(layout.CellCount, endRow * layout.Columns);
        for (int i = firstRow * layout.Columns; i < cells; i++)
        {
            double offsetX = i % layout.Columns * pitchPx;
            double offsetY = i / layout.Columns * pitchPx;
            double x = Bounds.renderX + offsetX;
            double y = Bounds.renderY + offsetY;

            UixSlotState state = UixSlotStyles.StateFor(i == hover, highlighted: false, i == selectedIndex);
            var rect = new UixRect((float)x, (float)y, (float)slotPx, (float)slotPx);
            runtime.Shapes.Draw(UixSlotStyles.ToShape(visuals[(int)state], rect, scale));
            if (i == hover)
            {
                OnSlotOver?.Invoke(i);
            }

            if (i >= items.Count || items[i] is not { } item)
            {
                continue;
            }
            // Vanilla: a scissor of the cell minus 1 px, the texture / handler at the cell origin + 1 px.
            ElementBounds clip = ElementBounds.Fixed((x + 1.0) / scale, (y + 1.0) / scale,
                    UixSkillItemGridLayout.SlotSize - 2.0, UixSkillItemGridLayout.SlotSize - 2.0)
                .WithParent(api.Gui.WindowBounds);
            clip.CalcWorldBounds();
            render.PushScissor(clip, stacking: true);
            try
            {
                if (item.Texture is { } texture)
                {
                    if (item.TexturePremultipliedAlpha)
                    {
                        render.Render2DTexturePremultipliedAlpha(texture.TextureId, x + 1.0, y + 1.0, slotPx, slotPx);
                    }
                    else
                    {
                        render.Render2DTexture(texture.TextureId, (float)(x + 1.0), (float)(y + 1.0), (float)slotPx, (float)slotPx);
                    }
                }
                item.RenderHandler?.Invoke(item.Code, deltaTime, x + 1.0, y + 1.0);
            }
            finally
            {
                render.PopScissor();
            }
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
    }
}
