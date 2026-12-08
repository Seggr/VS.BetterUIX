using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// A themed flat list (gap G2) that IS a vanilla <see cref="GuiElementFlatList"/> (VSSurvivalMod, so it lives in the mod
/// project): <c>GetFlatList(key)</c>, <see cref="GuiElementFlatList.insideBounds"/> scrolling, <see cref="GuiElementFlatList.CalcTotalHeight"/>,
/// the click handling and the <see cref="IFlatListItemInteractable"/> forwarding stay vanilla's. Only the drawing changes: instead
/// of vanilla's flat white hover overlay texture, the hovered row gets a themed rounded highlight (raised surface + hairline
/// border, fading with the theme's motion), drawn with SDF shapes at exactly vanilla's row band (<see cref="UixFlatListLayout"/>),
/// and every row's content is still drawn by the item itself (<see cref="IFlatListItem.RenderListEntryTo"/>, e.g. handbook pages
/// from mods). Without a running <see cref="UixRuntime"/> it draws like vanilla.
/// </summary>
internal sealed class UixFlatList : GuiElementFlatList
{
    private readonly AnimatedValue<float> hover = AnimatedValue.Float(0f);
    private int highlightIndex = -1;
    private int lastVisibleCount = -1;
    private bool themed;

    public UixFlatList(ICoreClientAPI capi, ElementBounds bounds, Action<int>? onLeftClick, List<IFlatListItem>? elements)
        : base(capi, bounds, onLeftClick, elements)
    {
    }

    /// <summary>Raised from the render loop when the number of visible rows changed (result counts).</summary>
    public Action<int>? VisibleCountChanged { get; set; }

    /// <summary>Ortho depth of the row highlight (row contents are drawn by the items).</summary>
    public float ZDepth { get; set; } = 50f;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        themed = UixRuntime.Current is not null;
        if (!themed)
        {
            base.ComposeElements(ctxStatic, surfaceStatic);
            return;
        }
        // Vanilla's compose without the hover overlay texture.
        insideBounds = new ElementBounds().WithFixedPadding(unscaledCellSpacing).WithEmptyParent();
        insideBounds.CalcWorldBounds();
        CalcTotalHeight();
        Bounds.CalcWorldBounds();
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null || !themed)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        int mouseX = api.Input.MouseX;
        int mouseY = api.Input.MouseY;
        // A BetterUIX popup over the list (the handbook's item category dropdown) owns the pointer there.
        bool inside = Bounds.ParentBounds.PointInside(mouseX, mouseY) && !UixPopups.IsBlocked(this, mouseX, mouseY);
        double offset = insideBounds.absY;
        double step = UixFlatListLayout.RowStep(unscaledCellHeight, unscaledCellSpacing, scale);
        double cellHeight = GuiElement.scaled(unscaledCellHeight);
        float highlightAlpha = Math.Clamp(hover.Value, 0f, 1f);
        int hovered = -1;
        int visible = 0;

        for (int i = 0; i < Elements.Count; i++)
        {
            IFlatListItem element = Elements[i];
            if (!element.Visible)
            {
                continue;
            }
            visible++;
            float rowY = UixFlatListLayout.RowY(Bounds.absY, offset);
            UixRect band = UixFlatListLayout.RowBand(Bounds.absX, rowY, Bounds.InnerWidth, unscaledCellHeight, unscalledYPad, scale);
            if (inside && UixFlatListLayout.IsOverRow(mouseX, mouseY, band))
            {
                hovered = i;
            }
            if (UixFlatListLayout.IsDrawn(offset, Bounds.OuterHeight))
            {
                if (i == highlightIndex && highlightAlpha > 0.001f)
                {
                    DrawHighlight(runtime, theme, band, scale, highlightAlpha);
                }
                element.RenderListEntryTo(api, deltaTime, Bounds.absX, rowY, Bounds.InnerWidth, cellHeight);
            }
            offset += step;
        }

        UixMotion motion = theme.Motion;
        if (hovered >= 0 && hovered != highlightIndex)
        {
            highlightIndex = hovered;
            hover.SnapTo(0f);
        }
        hover.AnimateTo(hovered >= 0 ? 1f : 0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        hover.Update(deltaTime);

        if (visible != lastVisibleCount)
        {
            lastVisibleCount = visible;
            VisibleCountChanged?.Invoke(visible);
        }
    }

    public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
        if (!UixPopups.IsBlocked(this, args.X, args.Y))
        {
            base.OnMouseDownOnElement(api, args);
        }
    }

    public override void OnMouseUpOnElement(ICoreClientAPI api, MouseEvent args)
    {
        if (!UixPopups.IsBlocked(this, args.X, args.Y))
        {
            base.OnMouseUpOnElement(api, args);
        }
    }

    private void DrawHighlight(UixRuntime runtime, UixTheme theme, UixRect band, float scale, float alpha)
    {
        UixRect rect = UixFlatListLayout.Highlight(band, UixFlatListStyles.HighlightInsetX, scale);
        runtime.Shapes.Draw(UixShapeStyle.Solid(rect, UixFlatListStyles.HoverFill(theme), theme.Radii.Sm * scale) with
        {
            BorderColor = UixFlatListStyles.HoverBorder(theme),
            BorderWidth = UixPixel.Line(1f, scale),
            Opacity = alpha,
        }, ZDepth);
    }
}
