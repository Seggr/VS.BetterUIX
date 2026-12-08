using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// The themed auction row (batch 6d G9): an <see cref="AuctionCellEntry"/> (vanilla's search filter, selection and buttons cast the
/// cells to it), so vanilla's columns, expiry updates, links, item hover and clicks are unchanged. Drawing: the row background resolves
/// <c>auction.cell</c> / <c>auction.cell.selected</c> (hover / pressed states), the item well <c>auction.cell.icon</c>; vanilla's dark hover
/// quads are replaced by a transparent texture; the texts take the theme colours (name and price: the row's text colour; expiry and
/// seller: muted; VTML colours mapped by <see cref="UixVtmlColors"/>), also after vanilla re-renders the expiry text. Re-implements
/// <see cref="IGuiElementCell.OnRenderInteractiveElements"/> (vanilla's method is not virtual). Without a runtime: vanilla drawing.
/// </summary>
internal sealed class UixAuctionCell : AuctionCellEntry, IGuiElementCell
{
    private static readonly AccessTools.FieldRef<AuctionCellEntry, GuiElementRichtext>? NameRef = Ref("stackNameTextElem");
    private static readonly AccessTools.FieldRef<AuctionCellEntry, GuiElementRichtext>? PriceRef = Ref("priceTextElem");
    private static readonly AccessTools.FieldRef<AuctionCellEntry, GuiElementRichtext>? ExpireRef = Ref("expireTextElem");
    private static readonly AccessTools.FieldRef<AuctionCellEntry, GuiElementRichtext>? SellerRef = Ref("sellerTextElem");

    private readonly ICoreClientAPI capi;
    private AnimatedValue<UixVisual>? row;
    private UixTheme? themedFor;
    private RichTextComponentBase[]? expireComponents;

    public UixAuctionCell(ICoreClientAPI capi, InventoryBase inventoryAuction, ElementBounds bounds, Auction auction, Action<int> onClick)
        : base(capi, inventoryAuction, bounds, auction, onClick)
    {
        this.capi = capi;
    }

    /// <summary>The first private <see cref="AuctionCellEntry"/> field this cell needs that was not found (another game version), or null.</summary>
    public static string? MissingMember()
        => NameRef is null ? "AuctionCellEntry.stackNameTextElem"
            : PriceRef is null ? "AuctionCellEntry.priceTextElem"
            : ExpireRef is null ? "AuctionCellEntry.expireTextElem"
            : SellerRef is null ? "AuctionCellEntry.sellerTextElem"
            : null;

    private static AccessTools.FieldRef<AuctionCellEntry, GuiElementRichtext>? Ref(string name)
        => AccessTools.Field(typeof(AuctionCellEntry), name) is { } field && field.FieldType == typeof(GuiElementRichtext)
            ? AccessTools.FieldRefAccess<AuctionCellEntry, GuiElementRichtext>(field)
            : null;

    void IGuiElementCell.OnRenderInteractiveElements(ICoreClientAPI api, float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null || MissingMember() is not null)
        {
            base.OnRenderInteractiveElements(api, deltaTime);
            return;
        }
        UixTheme theme = runtime.Theme;
        if (!ReferenceEquals(theme, themedFor))
        {
            Theme(theme);
        }
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        var cell = new UixRect((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
        bool hovered = IsPositionInside(api.Input.MouseX, api.Input.MouseY);
        bool pressed = hovered && UixSafeApi.IsLeftMouseDown(api);
        UixInteractionState state = pressed ? UixInteractionState.Active : hovered ? UixInteractionState.Hover : UixInteractionState.Normal;
        UixVisual target = UixStyleRegistry.Resolve(Selected ? UixTradeStyles.AuctionCellSelectedClass : UixTradeStyles.AuctionCellClass, theme).Resolve(state);
        if (row is null)
        {
            row = new AnimatedValue<UixVisual>(target, UixVisual.Lerp);
        }
        else
        {
            UixMotion motion = theme.Motion;
            row.AnimateTo(target, motion.Seconds(state == UixInteractionState.Active ? UixDuration.Fast : UixDuration.Normal),
                UixEasing.Resolve(motion.EasingStandard));
        }
        row.Update(deltaTime);
        runtime.Shapes.Draw(row.Value.ToShapeStyle(cell, theme, scale));
        UixVisual icon = UixStyleRegistry.Resolve(UixTradeStyles.AuctionIconClass, theme).Normal;
        runtime.Shapes.Draw(icon.ToShapeStyle(UixTraderLayout.CellIconWell(cell, scale), theme, scale));

        // Vanilla: item, (transparent) hover quads, the four texts; it may replace the expiry components with white ones.
        base.OnRenderInteractiveElements(api, deltaTime);
        GuiElementRichtext expire = ExpireRef!(this);
        if (!ReferenceEquals(expire.Components, expireComponents))
        {
            Recolour(expire, theme.Colors.TextMuted, theme);
            expire.RecomposeText();
            expireComponents = expire.Components;
        }
    }

    /// <summary>Composes vanilla's texts in the theme colours (once per theme) and swaps the dark hover texture for a transparent one.</summary>
    private void Theme(UixTheme theme)
    {
        themedFor = theme;
        UixColor text = UixStyleRegistry.Resolve(UixTradeStyles.AuctionCellClass, theme).Normal.TextColor;
        Recolour(NameRef!(this), text, theme);
        Recolour(PriceRef!(this), text, theme);
        Recolour(ExpireRef!(this), theme.Colors.TextMuted, theme);
        Recolour(SellerRef!(this), theme.Colors.TextMuted, theme);
        Recompose();
        expireComponents = ExpireRef!(this).Components;
        ClearHoverTexture();
    }

    /// <summary>Plain (white) text components take <paramref name="color"/>; VTML colours map to the theme; links keep theirs.</summary>
    internal static void Recolour(GuiElementRichtext? element, UixColor color, UixTheme theme)
    {
        if (element?.Components is not { } components)
        {
            return;
        }
        foreach (RichTextComponentBase component in components)
        {
            if (component is not RichTextComponent { Font: { } font } text || component is LinkTextComponent)
            {
                continue;
            }
            if (UixVtmlColors.Map(font.Color, theme) is { } mapped)
            {
                text.Font = font.Clone().WithColor(mapped);
            }
            else if (IsWhite(font.Color))
            {
                CairoFont clone = font.Clone();
                double alpha = font.Color is { Length: > 3 } c ? c[3] : 1.0;
                clone.Color = color.MultiplyAlpha((float)alpha).ToDoubles();
                text.Font = clone;
            }
        }
    }

    private static bool IsWhite(double[]? color)
        => color is { Length: >= 3 } && color[0] > 0.99 && color[1] > 0.99 && color[2] > 0.99;

    private void ClearHoverTexture()
    {
        using var surface = new ImageSurface(Format.Argb32, 2, 2);
        capi.Gui.LoadOrUpdateCairoTexture(surface, false, ref hoverTexture);
    }
}
