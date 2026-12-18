using System;
using System.Collections.Generic;
using System.Threading;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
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
/// from mods). Without a running <see cref="UixRuntime"/> it draws like vanilla. Rows that are not results
/// (<see cref="IUixFlatListPassiveRow"/>: group headers) are drawn but not counted, never highlighted and not clickable.
/// </summary>
internal sealed class UixFlatList : GuiElementFlatList
{
    /// <summary>
    /// The name of vanilla's private press flag (<c>GuiElementFlatList.wasMouseDownOnElement</c>, verified against the VS 1.22.7
    /// VSSurvivalMod assembly).
    /// </summary>
    private const string PressFieldName = "wasMouseDownOnElement";

    /// <summary>Vanilla's private press flag (reset when a press on a passive row is swallowed); null when it cannot be found.</summary>
    private static readonly AccessTools.FieldRef<GuiElementFlatList, bool>? PressRef = FindPressRef();

    /// <summary>1 once the missing <see cref="PressFieldName"/> has been logged (one Warning per process).</summary>
    private static int loggedMissingPressField;

    private readonly AnimatedValue<float> hover = AnimatedValue.Float(0f);
    private int highlightIndex = -1;
    private int lastVisibleCount = -1;
    private bool themed;

    public UixFlatList(ICoreClientAPI capi, ElementBounds bounds, Action<int>? onLeftClick, List<IFlatListItem>? elements)
        : base(capi, bounds, onLeftClick, elements)
    {
    }

    /// <summary>
    /// Raised from the render loop when the number of visible result rows changed (result counts; passive rows such as group headers
    /// are not counted).
    /// </summary>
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
            bool passive = element is IUixFlatListPassiveRow;
            if (!passive)
            {
                visible++;
            }
            float rowY = UixFlatListLayout.RowY(Bounds.absY, offset);
            UixRect band = UixFlatListLayout.RowBand(Bounds.absX, rowY, Bounds.InnerWidth, unscaledCellHeight, unscalledYPad, scale);
            if (!passive && inside && UixFlatListLayout.IsOverRow(mouseX, mouseY, band))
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
        if (UixPopups.IsBlocked(this, args.X, args.Y))
        {
            return;
        }
        if (Bounds.ParentBounds.PointInside(args.X, args.Y) && RowAt(api.Input.MouseX, api.Input.MouseY) is IUixFlatListPassiveRow)
        {
            // Not a result: no click sound, no onLeftClick (vanilla would treat it as any row). Vanilla clears its press flag on a
            // click; do the same so a later release over a row does not count as a click.
            if (PressRef is not null)
            {
                PressRef(this) = false;
            }
            else if (Interlocked.Exchange(ref loggedMissingPressField, 1) == 0)
            {
                api.Logger.Warning("[BetterUIX] GuiElementFlatList has no bool field '{0}' in this game version; a press on a list group "
                    + "header is swallowed but vanilla's press flag stays set, so a later release over a row may count as a click.",
                    PressFieldName);
            }
            return;
        }
        base.OnMouseUpOnElement(api, args);
    }

    /// <summary>
    /// The visible row under the pointer with vanilla's exact hit test (<see cref="GuiElementFlatList.OnMouseUpOnElement"/>: running
    /// offset from <c>insideBounds.absY</c>, band <c>[y - scaled(yPad), y + scaled(cellHeight) - scaled(yPad)]</c>), or null.
    /// </summary>
    private IFlatListItem? RowAt(int mouseX, int mouseY)
    {
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        double offset = insideBounds.absY;
        double step = UixFlatListLayout.RowStep(unscaledCellHeight, unscaledCellSpacing, scale);
        foreach (IFlatListItem element in Elements)
        {
            if (!element.Visible)
            {
                continue;
            }
            float rowY = UixFlatListLayout.RowY(Bounds.absY, offset);
            UixRect band = UixFlatListLayout.RowBand(Bounds.absX, rowY, Bounds.InnerWidth, unscaledCellHeight, unscalledYPad, scale);
            if (UixFlatListLayout.IsOverRow(mouseX, mouseY, band))
            {
                return element;
            }
            offset += step;
        }
        return null;
    }

    private static AccessTools.FieldRef<GuiElementFlatList, bool>? FindPressRef()
    {
        try
        {
            return AccessTools.Field(typeof(GuiElementFlatList), PressFieldName)?.FieldType == typeof(bool)
                ? AccessTools.FieldRefAccess<GuiElementFlatList, bool>(PressFieldName)
                : null;
        }
        catch (Exception)
        {
            return null;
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
