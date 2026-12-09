using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>The trader window frame (vanilla <c>GuiDialogTrader</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width (the same for every tab: approved "trader fixed size").</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Tabs">The tab strip inside the window (height 0 when only one tab is shown).</param>
/// <param name="Pane">The tab content; the tab geometries (<see cref="UixTraderGoodsGeometry"/>, <see cref="UixAuctionTabGeometry"/>)
/// are relative to its top-left.</param>
public readonly record struct UixTraderShellGeometry(float Width, float Height, UixRect Tabs, UixRect Pane);

/// <summary>One column of the "Local goods" tab (pane-relative, unscaled).</summary>
/// <param name="Heading">"You can Buy" / "You can Sell".</param>
/// <param name="GridWell">The well around the trader's goods grid.</param>
/// <param name="Grid">The goods slot grid (vanilla keys <c>traderSellingSlots</c> / <c>traderBuyingSlots</c>).</param>
/// <param name="CartHeading">"Your Selection" / "Your Offer".</param>
/// <param name="CartWell">The well around the one-row cart grid.</param>
/// <param name="Cart">The cart slot grid (vanilla keys <c>playerBuyingSlots</c> / <c>playerSellingSlots</c>).</param>
/// <param name="Total">Total cost / gain (vanilla dynamic texts <c>costText</c> / <c>gainText</c>).</param>
/// <param name="Money">Player / trader money (vanilla dynamic texts <c>playerMoneyText</c> / <c>traderMoneyText</c>).</param>
public readonly record struct UixTraderGoodsColumn(UixRect Heading, UixRect GridWell, UixRect Grid, UixRect CartHeading, UixRect CartWell, UixRect Cart,
    UixRect Total, UixRect Money);

/// <summary>The "Local goods" tab (pane-relative, unscaled).</summary>
/// <param name="Notice">The muted "new goods delivery" line.</param>
/// <param name="Buy">Left column (the trader sells, the player buys).</param>
/// <param name="Sell">Right column (the trader buys, the player sells).</param>
/// <param name="Divider">The hairline between the columns.</param>
/// <param name="Goodbye">Goodbye (left).</param>
/// <param name="BuySell">Buy / Sell (right, vanilla key <c>buysellButton</c>).</param>
/// <param name="ContentHeight">The pane height this content needs (the pane may be taller).</param>
public readonly record struct UixTraderGoodsGeometry(UixRect Notice, UixTraderGoodsColumn Buy, UixTraderGoodsColumn Sell, UixRect Divider, UixRect Goodbye,
    UixRect BuySell, float ContentHeight);

/// <summary>The "Auction house" / "Your Auctions" tabs (pane-relative, unscaled).</summary>
/// <param name="HasSearch">Whether the search row is shown (vanilla: more auctions than the <c>auctionSearchbarThreshold</c> setting).</param>
/// <param name="Search">Search field (vanilla key <c>searchField</c>); empty without the search row, like the other search parts.</param>
/// <param name="MinLabel">"Min Price:".</param>
/// <param name="MinInput">Min price (vanilla key <c>priceMin</c>).</param>
/// <param name="MinCurrency">The currency glyph after the min price.</param>
/// <param name="MaxLabel">"Max Price:".</param>
/// <param name="MaxInput">Max price (vanilla key <c>priceMax</c>).</param>
/// <param name="MaxCurrency">The currency glyph after the max price.</param>
/// <param name="Reset">Reset the search (vanilla keys <c>clearBtn</c> / <c>clearBtnHover</c>).</param>
/// <param name="ListWell">The well around the auction list.</param>
/// <param name="List">The auction cell list (vanilla key <c>stacklist</c>), also the clip it scrolls in.</param>
/// <param name="Scrollbar">The list scrollbar (vanilla key <c>scrollbar</c>).</param>
/// <param name="Goodbye">Goodbye (left).</param>
/// <param name="Primary">Buy / Place Auction (right).</param>
/// <param name="Secondary">Cancel Auction / Collect Funds / Retrieve Items (one slot left of <paramref name="Primary"/>: vanilla shows one at a time).</param>
public readonly record struct UixAuctionTabGeometry(bool HasSearch, UixRect Search, UixRect MinLabel, UixRect MinInput, UixRect MinCurrency, UixRect MaxLabel,
    UixRect MaxInput, UixRect MaxCurrency, UixRect Reset, UixRect ListWell, UixRect List, UixRect Scrollbar, UixRect Goodbye, UixRect Primary, UixRect Secondary);

/// <summary>"Purchase this item?" (vanilla <c>GuiDialogConfirmPurchase</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Item">The item (vanilla rich text <c>itemstack</c>: icon, name, description).</param>
/// <param name="Switch">The delivery switch (vanilla key <c>delivery</c>).</param>
/// <param name="SwitchLabel">"Deliver to current trader".</param>
/// <param name="DeliveryCost">Delivery cost (vanilla rich text <c>deliveryCost</c>).</param>
/// <param name="TotalCost">Total cost (vanilla rich text <c>totalCost</c>).</param>
/// <param name="Cancel">Cancel (left).</param>
/// <param name="Purchase">Purchase (right, vanilla key <c>buysellButton</c>).</param>
public readonly record struct UixConfirmPurchaseGeometry(float Width, float Height, UixRect Item, UixRect Switch, UixRect SwitchLabel, UixRect DeliveryCost,
    UixRect TotalCost, UixRect Cancel, UixRect Purchase);

/// <summary>"Create Auction" (vanilla <c>GuiDialogCreateAuction</c>); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="SlotWell">The well around the auction slot.</param>
/// <param name="Slot">The one-slot grid (vanilla key <c>traderSellingSlots</c>).</param>
/// <param name="PriceLabel">"Price in rusty gears".</param>
/// <param name="Price">The price (vanilla key <c>price</c>, a number input).</param>
/// <param name="DurationLabel">"Duration".</param>
/// <param name="Duration">The duration select.</param>
/// <param name="Deposit">Deposit (vanilla rich text <c>depositText</c>).</param>
/// <param name="Cut">Trader cut (vanilla rich text <c>cutText</c>).</param>
/// <param name="Cancel">Cancel (left).</param>
/// <param name="Create">Create Auction (right, vanilla key <c>buysellButton</c>).</param>
public readonly record struct UixCreateAuctionGeometry(float Width, float Height, UixRect SlotWell, UixRect Slot, UixRect PriceLabel, UixRect Price,
    UixRect DurationLabel, UixRect Duration, UixRect Deposit, UixRect Cut, UixRect Cancel, UixRect Create);

/// <summary>
/// Layout constants and formulas of the trader windows (batch 6d, <c>ReplaceTraderDialogs</c>; mirrored in the playground's
/// <c>TRADER</c> block). Every window sits on the compact shell (<see cref="UixDialogShellLayout"/>); the trader keeps one size for all
/// tabs and shows its tabs inside the window (approved decisions).
/// </summary>
public static class UixTraderLayout
{
    private const float P = UixDialogShellLayout.Padding;
    private const float Top = UixDialogShellLayout.ContentTop;
    private const float Ip = UixDialogShellLayout.InsetPadding;

    /// <summary>Slot pitch (slot 48 + padding 3, vanilla).</summary>
    public const float SlotPitch = 51f;

    /// <summary>Slot padding (vanilla <c>GuiElementItemSlotGridBase.unscaledSlotPadding</c>).</summary>
    public const float SlotPadding = 3f;

    /// <summary>Width of the auction list well (vanilla cell list 770 wide; the cells' columns need 745).</summary>
    public const float ListWidth = 760f;

    /// <summary>Gap between a list well and its scrollbar.</summary>
    public const float ScrollbarGap = UixGapRoles.ScrollbarGutter;

    /// <summary>Scrollbar width.</summary>
    public const float ScrollbarWidth = UixScrollbarStyles.FullLane; // named full lane (D24)

    /// <summary>The smallest tab pane height (the auction list gets the rest).</summary>
    public const float MinPaneHeight = 452f;

    /// <summary>Gap between the tab strip and the pane.</summary>
    public const float PaneGap = 10f;

    /// <summary>Gap between the two "Local goods" columns (the divider sits in its middle).</summary>
    public const float ColumnGap = 20f;

    /// <summary>Gap between sections (heading after a well, total after the cart).</summary>
    public const float SectionGap = UixGapRoles.CompactSection;

    /// <summary>Gap between a heading and the well under it.</summary>
    public const float LabelGap = 4f;

    /// <summary>Gap between two text lines (total and money).</summary>
    public const float LineGap = 4f;

    /// <summary>Gap above the button row.</summary>
    public const float FooterGap = UixGapRoles.CompactFooter;

    /// <summary>Gap between the search row and the auction list.</summary>
    public const float SearchGap = 8f;

    /// <summary>Width of the min / max price inputs.</summary>
    public const float NumberWidth = 120f;

    /// <summary>The currency glyph box after a price input.</summary>
    public const float CurrencySize = 16f;

    /// <summary>Gap between a price input and its currency glyph.</summary>
    public const float CurrencyGap = 4f;

    /// <summary>Gap after a currency glyph (before the next filter, or the reset button).</summary>
    public const float FilterGap = 12f;

    /// <summary>Gap between a filter label and its input.</summary>
    public const float LabelInputGap = 6f;

    /// <summary>Gap between the search field and the min price label.</summary>
    public const float SearchFilterGap = 12f;

    /// <summary>Gap between two buttons in a row.</summary>
    public const float ButtonGap = UixGapRoles.ButtonRow;

    /// <summary>Content width of the purchase / create auction dialogs (vanilla 300).</summary>
    public const float SmallContentWidth = 300f;

    /// <summary>Smallest height of the purchased item block.</summary>
    public const float ItemMinHeight = 60f;

    /// <summary>The delivery switch (vanilla size 25).</summary>
    public const float SwitchSize = 25f;

    /// <summary>Gap between the switch and its label.</summary>
    public const float SwitchLabelGap = UixGapRoles.SwitchLabel; // 8 (D18, was 10)

    /// <summary>Width of the auction price input (vanilla 100).</summary>
    public const float PriceWidth = 150f;

    /// <summary>Width of the duration select (vanilla 150).</summary>
    public const float DurationWidth = 200f;

    /// <summary>Height of an auction cell (vanilla <c>AuctionCellEntry</c>).</summary>
    public const float CellHeight = 35f;

    /// <summary>Vertical spacing between auction cells (vanilla 5).</summary>
    public const float CellSpacing = 5f;

    /// <summary>The item icon box at the left of an auction cell (vanilla 35).</summary>
    public const float CellIconSize = 35f;

    /// <summary>Width of the tab pane (list well, gap, scrollbar).</summary>
    public static float PaneWidth => ListWidth + ScrollbarGap + ScrollbarWidth;

    /// <summary>Outer size of the well around a slot grid of <paramref name="columns"/> x <paramref name="rows"/> (inset padding 4 around).</summary>
    public static (float Width, float Height) GridWell(int columns, int rows)
        => (GridExtent(columns) + 2f * Ip, GridExtent(rows) + 2f * Ip);

    /// <summary>Pitch x count minus the trailing padding (0 for no slots).</summary>
    public static float GridExtent(int count) => count > 0 ? count * SlotPitch - SlotPadding : 0f;

    /// <summary>The pane height for the "Local goods" content height: at least <see cref="MinPaneHeight"/>.</summary>
    public static float PaneHeight(float goodsContentHeight) => Math.Max(MinPaneHeight, Size(goodsContentHeight));

    /// <summary>
    /// The window: tab strip (<paramref name="tabStripHeight"/>, 0 = no tabs) under the title bar, the pane below it (<see cref="PaneGap"/>
    /// apart when there are tabs).
    /// </summary>
    public static UixTraderShellGeometry Shell(float tabStripHeight, float paneHeight)
    {
        float ts = Size(tabStripHeight);
        float ph = Size(paneHeight);
        float w = PaneWidth;
        var tabs = new UixRect(P, Top, w, ts);
        var pane = new UixRect(P, Top + ts + (ts > 0f ? PaneGap : 0f), w, ph);
        return new UixTraderShellGeometry(w + 2f * P, pane.Bottom + P, tabs, pane);
    }

    /// <summary>
    /// "Local goods": the notice line (<paramref name="noticeHeight"/>), then two centred columns of goods grid (<paramref name="columns"/> x
    /// <paramref name="rows"/>), one-row cart, total and money lines (<paramref name="lineHeight"/>); Goodbye / Buy / Sell (control
    /// height <paramref name="controlHeight"/>, measured widths) at the bottom of a pane <paramref name="paneHeight"/> high.
    /// </summary>
    public static UixTraderGoodsGeometry Goods(int columns, int rows, float controlHeight, float lineHeight, float noticeHeight, float goodbyeWidth,
        float buySellWidth, float paneHeight)
    {
        int cols = Math.Max(1, columns);
        int rws = Math.Max(1, rows);
        float ch = Size(controlHeight);
        float lh = Size(lineHeight);
        float nh = Size(noticeHeight);
        float w = PaneWidth;
        float half = (w - ColumnGap) / 2f;
        var notice = new UixRect(0f, 0f, w, nh);
        UixTraderGoodsColumn Column(float columnX)
        {
            (float ww, float wh) = GridWell(cols, rws);
            (float cw, float chh) = GridWell(cols, 1);
            float x = columnX + UixPixel.RoundHalfUp((half - ww) / 2f);
            float textW = columnX + half - x;
            var heading = new UixRect(x, nh + SectionGap, textW, lh);
            var gridWell = new UixRect(x, heading.Bottom + LabelGap, ww, wh);
            var cartHeading = new UixRect(x, gridWell.Bottom + SectionGap, textW, lh);
            var cartWell = new UixRect(x, cartHeading.Bottom + LabelGap, cw, chh);
            var total = new UixRect(x, cartWell.Bottom + SectionGap, textW, lh);
            var money = new UixRect(x, total.Bottom + LineGap, textW, lh);
            return new UixTraderGoodsColumn(heading, gridWell, Inner(gridWell), cartHeading, cartWell, Inner(cartWell), total, money);
        }
        UixTraderGoodsColumn buy = Column(0f);
        UixTraderGoodsColumn sell = Column(half + ColumnGap);
        var divider = new UixRect(MathF.Floor(half + ColumnGap / 2f), buy.Heading.Y, 1f, buy.Money.Bottom - buy.Heading.Y);
        float content = buy.Money.Bottom + FooterGap + ch;
        float ph = Math.Max(Size(paneHeight), content);
        float by = ph - ch;
        var goodbye = new UixRect(0f, by, Size(goodbyeWidth), ch);
        float bw = Size(buySellWidth);
        var buySell = new UixRect(w - bw, by, bw, ch);
        return new UixTraderGoodsGeometry(notice, buy, sell, divider, goodbye, buySell, content);
    }

    /// <summary>
    /// The auction tabs: an optional search row (<paramref name="hasSearch"/>; right to left: reset, max currency, max input, max label,
    /// min currency, min input, min label, the search field takes the rest), the list well with its scrollbar filling the pane down to the
    /// button row (Goodbye left, primary right, the secondary slot left of it).
    /// </summary>
    public static UixAuctionTabGeometry Auctions(bool hasSearch, float paneHeight, float controlHeight, float minLabelWidth, float maxLabelWidth,
        float goodbyeWidth, float primaryWidth, float secondaryWidth)
    {
        float ch = Size(controlHeight);
        float ph = Size(paneHeight);
        float w = PaneWidth;
        UixRect search = default, minLabel = default, minInput = default, minCurrency = default, maxLabel = default, maxInput = default,
            maxCurrency = default, reset = default;
        float listTop = 0f;
        if (hasSearch)
        {
            float cy = UixPixel.RoundHalfUp((ch - CurrencySize) / 2f);
            float x = w - ch;
            reset = new UixRect(x, 0f, ch, ch);
            x -= FilterGap + CurrencySize;
            maxCurrency = new UixRect(x, cy, CurrencySize, CurrencySize);
            x -= CurrencyGap + NumberWidth;
            maxInput = new UixRect(x, 0f, NumberWidth, ch);
            float maxW = Size(maxLabelWidth);
            x -= LabelInputGap + maxW;
            maxLabel = new UixRect(x, 0f, maxW, ch);
            x -= FilterGap + CurrencySize;
            minCurrency = new UixRect(x, cy, CurrencySize, CurrencySize);
            x -= CurrencyGap + NumberWidth;
            minInput = new UixRect(x, 0f, NumberWidth, ch);
            float minW = Size(minLabelWidth);
            x -= LabelInputGap + minW;
            minLabel = new UixRect(x, 0f, minW, ch);
            search = new UixRect(0f, 0f, Math.Max(0f, x - SearchFilterGap), ch);
            listTop = ch + SearchGap;
        }
        float by = Math.Max(listTop, ph - ch);
        float listHeight = Math.Max(0f, by - FooterGap - listTop);
        var well = new UixRect(0f, listTop, ListWidth, listHeight);
        var list = new UixRect(Ip, listTop + Ip, ListWidth - 2f * Ip, Math.Max(0f, listHeight - 2f * Ip));
        var scrollbar = new UixRect(ListWidth + ScrollbarGap, listTop, ScrollbarWidth, listHeight);
        var goodbye = new UixRect(0f, by, Size(goodbyeWidth), ch);
        float pw = Size(primaryWidth);
        var primary = new UixRect(w - pw, by, pw, ch);
        float sw = Size(secondaryWidth);
        var secondary = new UixRect(primary.X - ButtonGap - sw, by, sw, ch);
        return new UixAuctionTabGeometry(hasSearch, search, minLabel, minInput, minCurrency, maxLabel, maxInput, maxCurrency, reset, well, list, scrollbar,
            goodbye, primary, secondary);
    }

    /// <summary>
    /// "Purchase this item?": the item block (<paramref name="itemHeight"/>, at least <see cref="ItemMinHeight"/>), the delivery switch row
    /// (label <paramref name="lineHeight"/>), the delivery and total cost lines (<paramref name="costHeight"/> each), Cancel / Purchase.
    /// </summary>
    public static UixConfirmPurchaseGeometry ConfirmPurchase(float itemHeight, float lineHeight, float costHeight, float controlHeight, float cancelWidth,
        float purchaseWidth)
    {
        float cw = SmallContentWidth;
        float ch = Size(controlHeight);
        float lh = Size(lineHeight);
        float rh = Size(costHeight);
        var item = new UixRect(P, Top, cw, Math.Max(ItemMinHeight, Size(itemHeight)));
        var sw = new UixRect(P, item.Bottom + SectionGap, SwitchSize, SwitchSize);
        var label = new UixRect(sw.Right + SwitchLabelGap, sw.Y + (SwitchSize - lh) / 2f, cw - SwitchSize - SwitchLabelGap, lh);
        float rowBottom = Math.Max(sw.Bottom, label.Bottom);
        var delivery = new UixRect(P, rowBottom + SectionGap, cw, rh);
        var total = new UixRect(P, delivery.Bottom + LineGap, cw, rh);
        float by = total.Bottom + FooterGap + SectionGap;
        var cancel = new UixRect(P, by, Size(cancelWidth), ch);
        float pw = Size(purchaseWidth);
        var purchase = new UixRect(P + cw - pw, by, pw, ch);
        return new UixConfirmPurchaseGeometry(cw + 2f * P, by + ch + P, item, sw, label, delivery, total, cancel, purchase);
    }

    /// <summary>
    /// "Create Auction": the slot well, price label + input, duration label + select (labels <paramref name="lineHeight"/>, controls
    /// <paramref name="controlHeight"/>), deposit and cut lines (<paramref name="costHeight"/> each), Cancel / Create Auction.
    /// </summary>
    public static UixCreateAuctionGeometry CreateAuction(float lineHeight, float costHeight, float controlHeight, float cancelWidth, float createWidth)
    {
        float cw = SmallContentWidth;
        float ch = Size(controlHeight);
        float lh = Size(lineHeight);
        float rh = Size(costHeight);
        (float ww, float wh) = GridWell(1, 1);
        var well = new UixRect(P, Top, ww, wh);
        var priceLabel = new UixRect(P, well.Bottom + SectionGap, cw, lh);
        var price = new UixRect(P, priceLabel.Bottom + LabelGap, PriceWidth, ch);
        var durationLabel = new UixRect(P, price.Bottom + SectionGap, cw, lh);
        var duration = new UixRect(P, durationLabel.Bottom + LabelGap, DurationWidth, ch);
        var deposit = new UixRect(P, duration.Bottom + SectionGap, cw, rh);
        var cut = new UixRect(P, deposit.Bottom + LineGap, cw, rh);
        float by = cut.Bottom + FooterGap + SectionGap;
        var cancel = new UixRect(P, by, Size(cancelWidth), ch);
        float cwBtn = Size(createWidth);
        var create = new UixRect(P + cw - cwBtn, by, cwBtn, ch);
        return new UixCreateAuctionGeometry(cw + 2f * P, by + ch + P, well, Inner(well), priceLabel, price, durationLabel, duration, deposit, cut, cancel, create);
    }

    /// <summary>The item icon box of an auction cell (render pixels): its top-left corner, <see cref="CellIconSize"/> scaled, no taller than the cell.</summary>
    public static UixRect CellIconWell(UixRect cell, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float size = CellIconSize * s;
        return new UixRect(cell.X, cell.Y, Math.Min(size, Math.Max(0f, cell.Width)), Math.Min(size, Math.Max(0f, cell.Height)));
    }

    private static UixRect Inner(UixRect well) => new(well.X + Ip, well.Y + Ip, Math.Max(0f, well.Width - 2f * Ip), Math.Max(0f, well.Height - 2f * Ip));

    private static float Size(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
