using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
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

/// <summary>Where shared trader content is placed (dialog: origin 0, vanilla keys, clipped list; showcase: offset, key suffix, no clip).</summary>
internal readonly record struct TraderOrigin(double X, double Y, string Suffix, bool Clip)
{
    public static TraderOrigin Dialog { get; } = new(0, 0, "", true);

    public ElementBounds Bounds(UixRect rect) => UixFixedBounds.Of(X, Y, rect); // whole units (R9)

    public string Key(string key) => key + Suffix;

    /// <summary>The same origin moved by (<paramref name="dx"/>, <paramref name="dy"/>) (pane content inside the window).</summary>
    public TraderOrigin Offset(float dx, float dy) => this with { X = X + dx, Y = Y + dy };
}

/// <summary>What the "Local goods" builder shows.</summary>
internal sealed record TraderGoodsContent(IInventory Inventory, Action<object> SendPacket, int Columns, int Rows, string Notice, string TraderName,
    System.Func<ItemSlot, string?> PriceTag, ActionConsumable OnGoodbye, ActionConsumable OnBuySell, string CostText = "", string PlayerMoneyText = "",
    string GainText = "", string TraderMoneyText = "");

/// <summary>What the auction tab builder shows.</summary>
internal sealed record TraderAuctionContent(bool Own, bool HasSearch, string SearchText, Action<string> OnSearch, Action<string> OnMinPrice,
    Action<string> OnMaxPrice, ActionConsumable OnClear, OnRequireCell<Auction> CreateCell, List<Auction> Auctions, Action<float> OnScroll,
    ActionConsumable OnGoodbye, ActionConsumable OnBuy, ActionConsumable OnPlace, ActionConsumable OnCancel, ActionConsumable OnCollect,
    ActionConsumable OnRetrieve, string? MinPriceText = null, string? MaxPriceText = null);

/// <summary>What the "Purchase this item?" builder shows.</summary>
internal sealed record ConfirmPurchaseContent(RichTextComponentBase[] Item, RichTextComponentBase[] DeliveryCost, RichTextComponentBase[] TotalCost,
    Action<bool> OnDelivery, ActionConsumable OnCancel, ActionConsumable OnPurchase);

/// <summary>What the "Create Auction" builder shows.</summary>
internal sealed record CreateAuctionContent(IInventory SlotInventory, Action<object> SendPacket, Action<string> OnPrice, IReadOnlyList<string> Durations,
    int DurationIndex, Action<int> OnDuration, string DepositVtml, string CutVtml, ActionConsumable OnCancel, ActionConsumable OnCreate,
    string? PriceText = null);

/// <summary>
/// Composes the BetterUIX trader windows (batch 6d, <see cref="UixTraderLayout"/>) for <see cref="TraderDialogPatch"/>:
/// <list type="bullet">
/// <item>the trader (<c>traderdialog-&lt;entityId&gt;</c>, RightMiddle like vanilla): tabs inside the window, one fixed size for every tab.
/// "Local goods" = four <see cref="UixItemSlotGrid"/>s under vanilla's keys with price tags on the trade slots (G8), vanilla dynamic texts
/// <c>costText</c> / <c>gainText</c> / <c>playerMoneyText</c> / <c>traderMoneyText</c> (vanilla shakes them through their bounds), Buy / Sell =
/// <see cref="UixTextButton"/> <c>buysellButton</c>. The auction tabs = optional search row (<c>searchField</c> = a <see cref="UixTextEditor"/>,
/// <c>priceMin</c> / <c>priceMax</c> = <see cref="UixNumberEditor"/>s (G3), <c>clearBtn</c> + vanilla hover text <c>clearBtnHover</c>), vanilla's
/// <see cref="GuiElementCellList{T}"/> <c>stacklist</c> of <see cref="UixAuctionCell"/>s (G9) in a clip, <see cref="UixScrollbar"/> <c>scrollbar</c>,
/// the action buttons as <see cref="UixTextButton"/>s under vanilla's keys. The private <c>listElem</c>, <c>clipBounds</c>, <c>selectedElem</c>,
/// <c>auctions</c> are set as vanilla does; everything else (filters, selection, buttons, packets) is vanilla's own code.</item>
/// <item>"Purchase this item?" and "Create Auction" (composed in their constructors): built under vanilla's composer name and installed into
/// <c>Composers[...]</c> + the private <c>dialogBounds</c> (mouse capture) by the patch's set-aside fallback.</item>
/// </list>
/// Rich text keeps vanilla's rendering, re-coloured with the theme (white -> text colour, VTML colours mapped). Exceptions propagate to the patch.
/// </summary>
internal static class UixTraderDialogs
{
    // Vanilla keys (read back by vanilla).
    public const string TraderSellingKey = "traderSellingSlots";
    public const string PlayerBuyingKey = "playerBuyingSlots";
    public const string TraderBuyingKey = "traderBuyingSlots";
    public const string PlayerSellingKey = "playerSellingSlots";
    public const string CostKey = "costText";
    public const string GainKey = "gainText";
    public const string PlayerMoneyKey = "playerMoneyText";
    public const string TraderMoneyKey = "traderMoneyText";
    public const string BuySellKey = "buysellButton";
    public const string SearchKey = "searchField";
    public const string PriceMinKey = "priceMin";
    public const string PriceMaxKey = "priceMax";
    public const string ClearKey = "clearBtn";
    public const string ClearHoverKey = "clearBtnHover";
    public const string ListKey = "stacklist";
    public const string ScrollbarKey = "scrollbar";
    public const string BuyAuctionKey = "buyauction";
    public const string PlaceAuctionKey = "placeAuction";
    public const string CancelAuctionKey = "cancelAuction";
    public const string CollectFundsKey = "collectFunds";
    public const string RetrieveItemsKey = "retrieveItems";
    public const string ItemKey = "itemstack";
    public const string DeliveryKey = "delivery";
    public const string DeliveryCostKey = "deliveryCost";
    public const string TotalCostKey = "totalCost";
    public const string PriceKey = "price";
    public const string DepositKey = "depositText";
    public const string CutKey = "cutText";

    // Vanilla composer keys of the two small dialogs.
    public const string ConfirmComposerKey = "confirmauctionpurchase";
    public const string CreateComposerKey = "tradercreateauction";

    // Our keys.
    public const string TabsKey = "betteruix-tabs";
    public const string NoticeKey = "betteruix-notice";
    public const string DividerKey = "betteruix-divider";
    public const string GoodbyeKey = "betteruix-goodbye";
    public const string SearchChromeKey = "betteruix-search";
    public const string ListWellKey = "betteruix-listwell";
    public const string CancelKey = "betteruix-cancel";
    public const string DurationKey = "betteruix-duration";
    public const string SwitchLabelKey = "betteruix-switch-label";

    private static readonly Type T = typeof(GuiDialogTrader);
    private static readonly FieldInfo? InventoryField = AccessTools.Field(T, "traderInventory");
    private static readonly FieldInfo? OwnerField = AccessTools.Field(T, "owningEntity");
    private static readonly FieldInfo? RowsField = AccessTools.Field(T, "rows");
    private static readonly FieldInfo? ColsField = AccessTools.Field(T, "cols");
    private static readonly FieldInfo? CurTabField = AccessTools.Field(T, "curTab");
    private static readonly FieldInfo? SearchTextField = AccessTools.Field(T, "currentSearchText");
    private static readonly FieldInfo? PriceMinField = AccessTools.Field(T, "currentPriceMin");
    private static readonly FieldInfo? PriceMaxField = AccessTools.Field(T, "currentPriceMax");
    private static readonly FieldInfo? AuctionSysField = AccessTools.Field(T, "auctionSys");
    private static readonly FieldInfo? SlotInvField = AccessTools.Field(T, "auctionSlotInv");
    private static readonly FieldInfo? ListElemField = AccessTools.Field(T, "listElem");
    private static readonly FieldInfo? AuctionsField = AccessTools.Field(T, "auctions");
    private static readonly FieldInfo? ClipBoundsField = AccessTools.Field(T, "clipBounds");
    private static readonly FieldInfo? SelectedField = AccessTools.Field(T, "selectedElem");
    private static readonly PropertyInfo? AuctionHouseProperty = AccessTools.Property(T, "auctionHouseEnabled");
    private static readonly MethodInfo? TabClickedMethod = Method(T, "OnTabClicked", typeof(int));
    private static readonly MethodInfo? SendMethod = Method(T, "DoSendPacket", typeof(object));
    private static readonly MethodInfo? ByeMethod = Method(T, "OnByeClicked");
    private static readonly MethodInfo? BuySellMethod = Method(T, "OnBuySellClicked");
    private static readonly MethodInfo? AssetsMethod = Method(T, "CalcAndUpdateAssetsDisplay");
    private static readonly MethodInfo? SearchMethod = Method(T, "OnSearchTextChanged", typeof(string));
    private static readonly MethodInfo? MinMethod = Method(T, "OnPriceMinChange", typeof(string));
    private static readonly MethodInfo? MaxMethod = Method(T, "OnPriceMaxChange", typeof(string));
    private static readonly MethodInfo? ClearMethod = Method(T, "OnClear");
    private static readonly MethodInfo? ClickCellMethod = Method(T, "didClickAuctionElem", typeof(int));
    private static readonly MethodInfo? ScrollMethod = Method(T, "OnNewScrollbarValue", typeof(float));
    private static readonly MethodInfo? BuyAuctionMethod = Method(T, "OnBuyAuctionClicked");
    private static readonly MethodInfo? CreateAuctionMethod = Method(T, "OnCreateAuction");
    private static readonly MethodInfo? CancelAuctionMethod = Method(T, "OnCancelAuction");
    private static readonly MethodInfo? CollectMethod = Method(T, "OnCollectFunds");
    private static readonly MethodInfo? RetrieveMethod = Method(T, "OnRetrieveItems");
    private static readonly MethodInfo? UpdateScrollMethod = Method(T, "updateScrollbarBounds");
    private static readonly MethodInfo? FiltersMethod = Method(T, "ApplySearchFilters");
    private static readonly MethodInfo? ClearButtonMethod = Method(T, "UpdateClearButton");

    private static readonly Type Cp = typeof(GuiDialogConfirmPurchase);
    private static readonly FieldInfo? CpAuctionSysField = AccessTools.Field(Cp, "auctionSys");
    private static readonly FieldInfo? CpTraderField = AccessTools.Field(Cp, "traderEntity");
    private static readonly FieldInfo? CpAuctionField = AccessTools.Field(Cp, "auction");
    private static readonly FieldInfo? CpBoundsField = AccessTools.Field(Cp, "dialogBounds");
    private static readonly MethodInfo? CpDeliveryMethod = Method(Cp, "onDeliveryModeChanged", typeof(bool));
    private static readonly MethodInfo? CpCancelMethod = Method(Cp, "OnCancel");
    private static readonly MethodInfo? CpPurchaseMethod = Method(Cp, "OnPurchase");

    private static readonly Type Ca = typeof(GuiDialogCreateAuction);
    private static readonly FieldInfo? CaLastPriceField = AccessTools.Field(Ca, "lastPrice");
    private static readonly FieldInfo? CaAuctionSysField = AccessTools.Field(Ca, "auctionSys");
    private static readonly FieldInfo? CaOwnerField = AccessTools.Field(Ca, "owningEntity");
    private static readonly FieldInfo? CaSlotInvField = AccessTools.Field(Ca, "auctionSlotInv");
    private static readonly FieldInfo? CaGearField = AccessTools.Field(Ca, "gearIcon");
    private static readonly FieldInfo? CaBoundsField = AccessTools.Field(Ca, "dialogBounds");
    private static readonly MethodInfo? CaPriceMethod = Method(Ca, "onPriceChanged", typeof(string));
    private static readonly MethodInfo? CaDurationMethod = Method(Ca, "onDurationChanged", typeof(string), typeof(bool));
    private static readonly MethodInfo? CaCancelMethod = Method(Ca, "OnCancelAuctionClose");
    private static readonly MethodInfo? CaCloseMethod = Method(Ca, "OnCreateAuctionClose");

    /// <summary>Patched: the trader's composer build (REPLACING prefix).</summary>
    public static readonly MethodInfo? TraderComposeMethod = AccessTools.DeclaredMethod(T, nameof(GuiDialogTrader.Compose), Type.EmptyTypes);

    /// <summary>Patched: the purchase confirmation's constructor-time compose (postfix + set-aside).</summary>
    public static readonly MethodInfo? ConfirmInitMethod = AccessTools.DeclaredMethod(Cp, nameof(GuiDialogConfirmPurchase.Init), Type.EmptyTypes);

    /// <summary>Patched: the create auction dialog's constructor-time compose (postfix + set-aside).</summary>
    public static readonly MethodInfo? CreateInitMethod = AccessTools.DeclaredMethod(Ca, nameof(GuiDialogCreateAuction.Init), Type.EmptyTypes);

    /// <summary>Patched: Create Auction (prefix: reads the duration from our select; vanilla reads a GuiElementDropDown).</summary>
    public static readonly MethodInfo? CreateConfirmMethod = Method(Ca, "OnCreateAuctionConfirm");

    private static MethodInfo? Method(Type type, string name, params Type[] parameters) => AccessTools.DeclaredMethod(type, name, parameters);

    /// <summary>The first vanilla member the trader conversion needs that was not found (another game version), or null.</summary>
    public static string? MissingTraderMember()
    {
        (string Name, MemberInfo? Member)[] members =
        {
            ("traderInventory", InventoryField), ("owningEntity", OwnerField), ("rows", RowsField), ("cols", ColsField), ("curTab", CurTabField),
            ("currentSearchText", SearchTextField), ("currentPriceMin", PriceMinField), ("currentPriceMax", PriceMaxField),
            ("auctionSys", AuctionSysField), ("auctionSlotInv", SlotInvField), ("listElem", ListElemField), ("auctions", AuctionsField),
            ("clipBounds", ClipBoundsField), ("selectedElem", SelectedField), ("auctionHouseEnabled", AuctionHouseProperty),
            ("OnTabClicked", TabClickedMethod), ("DoSendPacket", SendMethod), ("OnByeClicked", ByeMethod), ("OnBuySellClicked", BuySellMethod),
            ("CalcAndUpdateAssetsDisplay", AssetsMethod), ("OnSearchTextChanged", SearchMethod), ("OnPriceMinChange", MinMethod),
            ("OnPriceMaxChange", MaxMethod), ("OnClear", ClearMethod), ("didClickAuctionElem", ClickCellMethod), ("OnNewScrollbarValue", ScrollMethod),
            ("OnBuyAuctionClicked", BuyAuctionMethod), ("OnCreateAuction", CreateAuctionMethod), ("OnCancelAuction", CancelAuctionMethod),
            ("OnCollectFunds", CollectMethod), ("OnRetrieveItems", RetrieveMethod), ("updateScrollbarBounds", UpdateScrollMethod),
            ("ApplySearchFilters", FiltersMethod), ("UpdateClearButton", ClearButtonMethod), ("Compose", TraderComposeMethod),
        };
        return First("GuiDialogTrader.", members) ?? UixAuctionCell.MissingMember();
    }

    /// <summary>The first vanilla member the purchase confirmation needs that was not found, or null.</summary>
    public static string? MissingConfirmMember() => First("GuiDialogConfirmPurchase.", new (string, MemberInfo?)[]
    {
        ("auctionSys", CpAuctionSysField), ("traderEntity", CpTraderField), ("auction", CpAuctionField), ("dialogBounds", CpBoundsField),
        ("onDeliveryModeChanged", CpDeliveryMethod), ("OnCancel", CpCancelMethod), ("OnPurchase", CpPurchaseMethod), ("Init", ConfirmInitMethod),
    });

    /// <summary>The first vanilla member the create auction dialog needs that was not found, or null.</summary>
    public static string? MissingCreateMember() => First("GuiDialogCreateAuction.", new (string, MemberInfo?)[]
    {
        ("lastPrice", CaLastPriceField), ("auctionSys", CaAuctionSysField), ("owningEntity", CaOwnerField), ("auctionSlotInv", CaSlotInvField),
        ("gearIcon", CaGearField), ("dialogBounds", CaBoundsField), ("onPriceChanged", CaPriceMethod), ("onDurationChanged", CaDurationMethod),
        ("OnCancelAuctionClose", CaCancelMethod), ("OnCreateAuctionClose", CaCloseMethod), ("Init", CreateInitMethod),
        ("OnCreateAuctionConfirm", CreateConfirmMethod),
    });

    private static string? First(string prefix, (string Name, MemberInfo? Member)[] members)
        => members.FirstOrDefault(m => m.Member is null).Name is { } name ? prefix + name : null;

    private static T2 Get<T2>(FieldInfo field, object target) => (T2)field.GetValue(target)!;

    private static ActionConsumable Bind(object target, MethodInfo method) => UixMachineDialogs.Bind<ActionConsumable>(target, method);

    // ---------- shared metrics ----------

    private static float ControlHeight(UixTheme theme) => UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;

    private static float LineHeight(UixTextSize size, UixTheme theme) => (float)Math.Ceiling(UixLabel.LineHeight(size, null, theme));

    private static float ButtonWidth(string text, UixTheme theme) => (float)Math.Ceiling(UixButton.MeasureWidth(text, null, UixButtonSize.Md, theme));

    /// <summary>The trader's tab strip height (underline tabs, as the character creation).</summary>
    public static float TabStripHeight(UixTheme theme) => UixCharacterCreationDialog.TabStripHeight(theme);

    /// <summary>The pane height of the trader for this theme and grid size (from the "Local goods" content; the same for every tab).</summary>
    public static float PaneHeight(UixTheme theme, int columns, int rows)
        => UixTraderLayout.PaneHeight(GoodsGeometry(theme, columns, rows, 0f).ContentHeight);

    public static UixTraderGoodsGeometry GoodsGeometry(UixTheme theme, int columns, int rows, float paneHeight)
        => UixTraderLayout.Goods(columns, rows, ControlHeight(theme), LineHeight(UixTextSize.Sm, theme), LineHeight(UixTextSize.Sm, theme),
            ButtonWidth(Lang.Get("Goodbye!"), theme), ButtonWidth(Lang.Get("Buy / Sell"), theme), paneHeight);

    public static UixAuctionTabGeometry AuctionGeometry(UixTheme theme, bool own, bool hasSearch, float paneHeight)
    {
        float secondary = new[] { "Cancel Auction", "Collect Funds", "Retrieve Items" }.Max(t => ButtonWidth(Lang.Get(t), theme));
        return UixTraderLayout.Auctions(hasSearch, paneHeight, ControlHeight(theme),
            (float)Math.Ceiling(UixLabel.Measure(Lang.Get("auction-search-pricemin"), UixTextSize.Sm, null, 0f, theme).Width),
            (float)Math.Ceiling(UixLabel.Measure(Lang.Get("auction-search-pricemax"), UixTextSize.Sm, null, 0f, theme).Width),
            ButtonWidth(Lang.Get("Goodbye!"), theme), ButtonWidth(Lang.Get(own ? "Place Auction" : "Buy"), theme), own ? secondary : 0f);
    }

    /// <summary>The price tag of a trade slot: the price of its trade item (vanilla shows it only in the tooltip); null for other slots.</summary>
    public static string? PriceTag(ItemSlot slot)
        => slot is ItemSlotTrade { TradeItem: { } item } && slot.Itemstack is not null ? item.Price.ToString(CultureInfo.InvariantCulture) : null;

    // ---------- trader ----------

    /// <summary>Builds, composes and installs the trader composer for the dialog's current tab (vanilla <c>Compose</c>).</summary>
    public static void ComposeTrader(GuiDialogTrader dialog, ICoreClientAPI capi, Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        var owner = Get<EntityAgent>(OwnerField!, dialog);
        int curTab = Get<int>(CurTabField!, dialog);
        int rows = Get<int>(RowsField!, dialog);
        int cols = Get<int>(ColsField!, dialog);
        bool auctionHouse = (bool)AuctionHouseProperty!.GetValue(dialog)!;
        string displayName = owner.GetBehavior<EntityBehaviorNameTag>()?.DisplayName ?? "";
        string title = curTab > 0 ? Lang.Get("tradertabtitle-" + curTab) : Lang.GetMatching("tradingwindow-" + owner.Code.Path, displayName);

        float paneHeight = PaneHeight(theme, cols, rows);
        UixTraderShellGeometry shell = UixTraderLayout.Shell(auctionHouse ? TabStripHeight(theme) : 0f, paneHeight);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, "traderdialog-" + owner.EntityId,
            UixMachineDialogs.Placement(EnumDialogArea.RightMiddle, -GuiStyle.DialogToScreenPadding, 0), shell.Width, shell.Height, title,
            () => dialog.TryClose(), log);
        if (auctionHouse)
        {
            var tabs = new[] { new UixTabItem(Lang.Get("Local goods")), new UixTabItem(Lang.Get("Auction house")), new UixTabItem(Lang.Get("Your Auctions")) };
            composer.AddUixTabs(tabs, curTab, index => QueueTab(dialog, capi, index), UixMachineDialogs.Bounds(shell.Tabs), UixTabsVariant.Underline,
                key: TabsKey);
        }
        TraderOrigin pane = TraderOrigin.Dialog.Offset(shell.Pane.X, shell.Pane.Y);

        if (curTab == 0)
        {
            var inventory = Get<InventoryTrader>(InventoryField!, dialog);
            string notice = Lang.Get("trader-newgoodsdelivery", (owner as EntityTradingHumanoid)?.NextRefreshTotalDays() ?? 0);
            var content = new TraderGoodsContent(inventory, UixMachineDialogs.Bind<Action<object>>(dialog, SendMethod!), cols, rows, notice, displayName,
                PriceTag, Bind(dialog, ByeMethod!), Bind(dialog, BuySellMethod!));
            AddGoodsContent(composer, GoodsGeometry(theme, cols, rows, paneHeight), pane, content, theme);
            dialog.SingleComposer = composer;
            composer.Compose();
            // As vanilla after its compose.
            composer.GetButton(BuySellKey).Enabled = false;
            AssetsMethod!.Invoke(dialog, null);
            return;
        }

        var auctionSys = Get<ModSystemAuction>(AuctionSysField!, dialog);
        List<Auction> auctions = curTab == 2 ? auctionSys.ownAuctions : auctionSys.activeAuctions;
        AuctionsField!.SetValue(dialog, auctions);
        bool hasSearch = auctions.Count > capi.Settings.Int["auctionSearchbarThreshold"];
        var slotInventory = Get<InventoryGeneric>(SlotInvField!, dialog);
        Action<int> onClick = UixMachineDialogs.Bind<Action<int>>(dialog, ClickCellMethod!);
        var auctionContent = new TraderAuctionContent(curTab == 2, hasSearch, Get<string>(SearchTextField!, dialog) ?? "",
            UixMachineDialogs.Bind<Action<string>>(dialog, SearchMethod!), UixMachineDialogs.Bind<Action<string>>(dialog, MinMethod!),
            UixMachineDialogs.Bind<Action<string>>(dialog, MaxMethod!), Bind(dialog, ClearMethod!),
            (auction, bounds) =>
            {
                bounds.fixedPaddingY = 0.0;
                return new UixAuctionCell(capi, slotInventory, bounds, auction, onClick);
            },
            auctions, UixMachineDialogs.Bind<Action<float>>(dialog, ScrollMethod!), Bind(dialog, ByeMethod!), Bind(dialog, BuyAuctionMethod!),
            Bind(dialog, CreateAuctionMethod!), Bind(dialog, CancelAuctionMethod!), Bind(dialog, CollectMethod!), Bind(dialog, RetrieveMethod!));
        (GuiElementCellList<Auction> list, ElementBounds clip) = AddAuctionContent(composer, capi,
            AuctionGeometry(theme, curTab == 2, hasSearch, paneHeight), pane, auctionContent, theme);

        // As vanilla: selection cleared, list padding / spacing, compose, scrollbar, the search values, nothing selected.
        SelectedField!.SetValue(dialog, null);
        ListElemField!.SetValue(dialog, list);
        ClipBoundsField!.SetValue(dialog, clip);
        list.BeforeCalcBounds();
        list.UnscaledCellVerPadding = 0;
        list.unscaledCellSpacing = (int)UixTraderLayout.CellSpacing;
        dialog.SingleComposer = composer;
        composer.Compose();
        UpdateScrollMethod!.Invoke(dialog, null);
        if (hasSearch)
        {
            GuiElementNumberInput min = composer.GetNumberInput(PriceMinKey);
            min.IntMode = true;
            min.SetValue(Get<int>(PriceMinField!, dialog));
            GuiElementNumberInput max = composer.GetNumberInput(PriceMaxKey);
            max.IntMode = true;
            max.SetValue(Get<int>(PriceMaxField!, dialog));
            ClearButtonMethod!.Invoke(dialog, null);
            FiltersMethod!.Invoke(dialog, null);
        }
        ClickCellMethod!.Invoke(dialog, new object[] { -1 });
    }

    /// <summary>A tab click: vanilla's <c>OnTabClicked</c> (curTab + Compose), queued: it replaces the composer handling the click.</summary>
    private static void QueueTab(GuiDialogTrader dialog, ICoreClientAPI capi, int index)
    {
        capi.Event.EnqueueMainThreadTask(() =>
        {
            if (dialog.IsOpened() && Get<int>(CurTabField!, dialog) != index)
            {
                TabClickedMethod!.Invoke(dialog, new object[] { index });
            }
        }, "betteruix-trader-tab");
    }

    /// <summary>
    /// "Local goods": notice, the two columns (heading, goods grid in a well, cart heading, cart grid in a well, total, money), the
    /// divider and the buttons. Slot grids, dynamic texts and Buy / Sell under vanilla's keys.
    /// </summary>
    internal static void AddGoodsContent(GuiComposer composer, UixTraderGoodsGeometry g, TraderOrigin o, TraderGoodsContent content, UixTheme theme)
    {
        int cols = Math.Max(1, content.Columns);
        int rows = Math.Max(1, content.Rows);
        int goods = rows * cols;
        composer.AddUixLabel(content.Notice, o.Bounds(g.Notice), UixTextSize.Sm, tone: UixLabelTone.Muted, key: o.Key(NoticeKey)); // sm (TY-03)
        AddColumn(composer, g.Buy, o, content, theme, Lang.Get("You can Buy"), Lang.Get("trader-yourselection"),
            Enumerable.Range(0, goods).ToArray(), Enumerable.Range(goods, cols).ToArray(), TraderSellingKey, PlayerBuyingKey, CostKey, PlayerMoneyKey, "buy",
            content.CostText, content.PlayerMoneyText);
        AddColumn(composer, g.Sell, o, content, theme, Lang.Get("You can Sell"), Lang.Get("trader-youroffer"),
            Enumerable.Range(goods + cols, goods).ToArray(), Enumerable.Range(goods + cols + goods, cols).ToArray(), TraderBuyingKey, PlayerSellingKey,
            GainKey, TraderMoneyKey, "sell", content.GainText, content.TraderMoneyText);
        UixColor line = UixStyleRegistry.Resolve(UixFeedbackStyles.PanelClass, theme).Normal.BorderColor;
        composer.AddStaticCustomDraw(o.Bounds(g.Divider), (ctx, _, bounds) =>
        {
            ctx.SetSourceRGBA(line.R, line.G, line.B, line.A);
            double x = UixPixel.RoundHalfUp(bounds.drawX);
            double y = UixPixel.RoundHalfUp(bounds.drawY);
            ctx.Rectangle(x, y, UixPixel.Line(1f, UixPixel.SafeScale(RuntimeEnv.GUIScale)), UixPixel.RoundHalfUp(bounds.drawY + bounds.InnerHeight) - y);
            ctx.Fill();
        });
        composer.AddUixButton(Lang.Get("Goodbye!"), content.OnGoodbye, o.Bounds(g.Goodbye), UixButtonVariant.Outline, key: o.Key(GoodbyeKey));
        composer.AddUixTextButton(Lang.Get("Buy / Sell"), content.OnBuySell, o.Bounds(g.BuySell), UixButtonVariant.Primary, key: o.Key(BuySellKey));
    }

    private static void AddColumn(GuiComposer composer, UixTraderGoodsColumn c, TraderOrigin o, TraderGoodsContent content, UixTheme theme, string heading,
        string cartHeading, int[] gridSlots, int[] cartSlots, string gridKey, string cartKey, string totalKey, string moneyKey, string side, string totalText,
        string moneyText)
    {
        int cols = Math.Max(1, content.Columns);
        composer.AddUixLabel(heading, o.Bounds(c.Heading), UixTextSize.Sm, UixFontWeight.Medium, key: o.Key("betteruix-heading-" + side));
        composer.AddUixPanel(o.Bounds(c.GridWell), key: o.Key("betteruix-well-" + side));
        AddGrid(composer, content, cols, gridSlots, o.Bounds(c.Grid), o.Key(gridKey));
        composer.AddUixLabel(cartHeading, o.Bounds(c.CartHeading), UixTextSize.Sm, UixFontWeight.Medium, key: o.Key("betteruix-cartheading-" + side));
        composer.AddUixPanel(o.Bounds(c.CartWell), key: o.Key("betteruix-cartwell-" + side));
        AddGrid(composer, content, cols, cartSlots, o.Bounds(c.Cart), o.Key(cartKey));
        composer.AddDynamicText(totalText, UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.Text), o.Bounds(c.Total), o.Key(totalKey));
        composer.AddDynamicText(moneyText, UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.TextMuted), o.Bounds(c.Money),
            o.Key(moneyKey));
    }

    private static void AddGrid(GuiComposer composer, TraderGoodsContent content, int cols, int[] slots, ElementBounds bounds, string key)
    {
        composer.AddUixItemSlotGrid(content.Inventory, content.SendPacket, cols, slots, bounds, key);
        if (composer.GetElement(key) is UixItemSlotGrid grid)
        {
            grid.SlotTag = content.PriceTag;
            grid.SlotTagIcon = UixIcon.Settings;
        }
    }

    /// <summary>
    /// The auction tabs: the optional search row, the list well with vanilla's cell list (clipped when <see cref="TraderOrigin.Clip"/>), its
    /// scrollbar and the buttons. Returns the list and its clip bounds (vanilla's <c>clipBounds</c>: the scrollbar's visible height).
    /// </summary>
    internal static (GuiElementCellList<Auction> List, ElementBounds Clip) AddAuctionContent(GuiComposer composer, ICoreClientAPI capi, UixAuctionTabGeometry g,
        TraderOrigin o, TraderAuctionContent content, UixTheme theme)
    {
        if (content.HasSearch)
        {
            var search = new UixSearchInput(capi, o.Bounds(g.Search), content.SearchText, Lang.Get("auction-search-placeholder"), content.OnSearch);
            composer.AddInteractiveElement(search.Editor, o.Key(SearchKey));
            composer.AddInteractiveElement(search, o.Key(SearchChromeKey));
            float lh = LineHeight(UixTextSize.Sm, theme);
            UixRect Centered(UixRect r) => r with { Y = r.Y + MathF.Floor((r.Height - lh) / 2f), Height = lh };
            composer.AddUixLabel(Lang.Get("auction-search-pricemin"), o.Bounds(Centered(g.MinLabel)), UixTextSize.Sm, key: o.Key("betteruix-minlabel"));
            composer.AddUixNumberEditor(o.Bounds(g.MinInput), content.OnMinPrice, o.Key(PriceMinKey), content.MinPriceText);
            composer.AddUixIcon(UixIcon.Settings, o.Bounds(g.MinCurrency), UixTraderLayout.CurrencySize, key: o.Key("betteruix-mincurrency"),
                styleClass: UixTradeStyles.CurrencyClass);
            composer.AddUixLabel(Lang.Get("auction-search-pricemax"), o.Bounds(Centered(g.MaxLabel)), UixTextSize.Sm, key: o.Key("betteruix-maxlabel"));
            composer.AddUixNumberEditor(o.Bounds(g.MaxInput), content.OnMaxPrice, o.Key(PriceMaxKey), content.MaxPriceText);
            composer.AddUixIcon(UixIcon.Settings, o.Bounds(g.MaxCurrency), UixTraderLayout.CurrencySize, key: o.Key("betteruix-maxcurrency"),
                styleClass: UixTradeStyles.CurrencyClass);
            composer.AddUixTextButton("×", content.OnClear, o.Bounds(g.Reset), UixButtonVariant.Ghost, key: o.Key(ClearKey));
            composer.AddHoverText(Lang.Get("auction-search-reset"), UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.Text), 150,
                o.Bounds(g.Reset), o.Key(ClearHoverKey));
        }

        composer.AddUixPanel(o.Bounds(g.ListWell), key: o.Key(ListWellKey));
        ElementBounds listBounds = o.Bounds(g.List);
        ElementBounds clip = listBounds;
        var list = new GuiElementCellList<Auction>(capi, listBounds, content.CreateCell, content.Auctions);
        if (o.Clip)
        {
            // As vanilla: the clip takes the list's place and size, the list sits at (0, 0) in it and scrolls by its fixedY.
            clip = listBounds.ForkBoundingParent();
            composer.BeginClip(clip);
            composer.AddInteractiveElement(list, o.Key(ListKey));
            composer.EndClip();
        }
        else
        {
            composer.AddInteractiveElement(list, o.Key(ListKey));
        }
        composer.AddUixScrollbar(content.OnScroll, o.Bounds(g.Scrollbar), o.Key(ScrollbarKey));

        composer.AddUixButton(Lang.Get("Goodbye!"), content.OnGoodbye, o.Bounds(g.Goodbye), UixButtonVariant.Outline, key: o.Key(GoodbyeKey));
        if (content.Own)
        {
            composer.AddUixTextButton(Lang.Get("Place Auction"), content.OnPlace, o.Bounds(g.Primary), UixButtonVariant.Primary, key: o.Key(PlaceAuctionKey));
            composer.AddUixTextButton(Lang.Get("Cancel Auction"), content.OnCancel, o.Bounds(g.Secondary), key: o.Key(CancelAuctionKey));
            composer.AddUixTextButton(Lang.Get("Collect Funds"), content.OnCollect, o.Bounds(g.Secondary), key: o.Key(CollectFundsKey));
            composer.AddUixTextButton(Lang.Get("Retrieve Items"), content.OnRetrieve, o.Bounds(g.Secondary), key: o.Key(RetrieveItemsKey));
        }
        else
        {
            composer.AddUixTextButton(Lang.Get("Buy"), content.OnBuy, o.Bounds(g.Primary), UixButtonVariant.Primary, key: o.Key(BuyAuctionKey));
        }
        return (list, clip);
    }

    // ---------- purchase confirmation ----------

    /// <summary>Builds and composes "Purchase this item?" under <paramref name="composerName"/> (the patch installs it).</summary>
    public static GuiComposer BuildConfirmPurchase(GuiDialogConfirmPurchase dialog, ICoreClientAPI capi, string composerName, bool deliveryOn,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        var auctionSys = Get<ModSystemAuction>(CpAuctionSysField!, dialog);
        var trader = Get<EntityAgent>(CpTraderField!, dialog);
        var auction = Get<Auction>(CpAuctionField!, dialog);
        int delivery = auctionSys.DeliveryCostsByDistance(trader.Pos.XYZ, auction.SrcAuctioneerEntityPos);
        ConfirmPurchaseContent content = ConfirmContent(capi, theme, auction.ItemStack, auctionSys.SingleCurrencyStack, delivery,
            auction.Price + (deliveryOn ? delivery : 0), UixMachineDialogs.Bind<Action<bool>>(dialog, CpDeliveryMethod!), Bind(dialog, CpCancelMethod!),
            Bind(dialog, CpPurchaseMethod!));
        UixConfirmPurchaseGeometry g = ConfirmGeometry(capi, theme, content);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, composerName, SmallPlacement(), g.Width, g.Height, Lang.Get("Purchase this item?"),
            () => dialog.TryClose(), log);
        AddConfirmPurchaseContent(composer, g, TraderOrigin.Dialog, content, theme);
        composer.Compose();
        composer.GetSwitch(DeliveryKey).On = deliveryOn;
        return composer;
    }

    /// <summary>Vanilla's placement of the two small dialogs (CenterMiddle, left by the dialog-to-screen padding).</summary>
    public static ElementBounds SmallPlacement() => UixMachineDialogs.Placement(EnumDialogArea.CenterMiddle, -GuiStyle.DialogToScreenPadding, 0);

    /// <summary>The purchase confirmation content: item block (icon, name, description), cost lines (vanilla's components, themed).</summary>
    public static ConfirmPurchaseContent ConfirmContent(ICoreClientAPI capi, UixTheme theme, ItemStack stack, ItemStack? currency, int delivery, int total,
        Action<bool> onDelivery, ActionConsumable onCancel, ActionConsumable onPurchase)
    {
        CairoFont name = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, UixFontWeight.Medium, theme.Colors.Text);
        CairoFont detail = UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.TextMuted); // sm (TY-03)
        var item = new List<RichTextComponentBase>
        {
            new ItemstackTextComponent(capi, stack, 60.0, 10.0),
            new RichTextComponent(capi, stack.GetName() + "\r\n", name),
        };
        RichTextComponentBase[] description = VtmlUtil.Richtextify(capi, stack.GetDescription(capi.World, new DummySlot(stack)), detail);
        UixNpcDialogue.RecolourComponents(description, theme);
        item.AddRange(description);
        return new ConfirmPurchaseContent(item.ToArray(), CostLine(capi, theme, Lang.Get("Delivery: {0}", delivery), currency, false),
            CostLine(capi, theme, Lang.Get("Total Cost: {0}", total), currency, true), onDelivery, onCancel, onPurchase);
    }

    /// <summary>Vanilla's cost line: the text (first component: vanilla rewrites its DisplayText) and the currency item, themed font.</summary>
    public static RichTextComponentBase[] CostLine(ICoreClientAPI capi, UixTheme theme, string text, ItemStack? currency, bool strong)
    {
        CairoFont font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, strong ? UixFontWeight.Medium : theme.Typography.BodyWeight,
            theme.Colors.Text);
        double size = font.UnscaledFontsize;
        var components = new List<RichTextComponentBase>
        {
            new RichTextComponent(capi, text, font) { PaddingRight = 10.0, VerticalAlign = EnumVerticalAlign.Top },
        };
        if (currency is not null)
        {
            components.Add(new ItemstackTextComponent(capi, currency, size * 2.5, 0.0, EnumFloat.Inline)
            {
                VerticalAlign = EnumVerticalAlign.Top,
                offX = -GuiElement.scaled(size * 0.5),
                offY = -GuiElement.scaled(size * 0.75),
            });
        }
        return components.ToArray();
    }

    public static UixConfirmPurchaseGeometry ConfirmGeometry(ICoreClientAPI capi, UixTheme theme, ConfirmPurchaseContent content)
        => UixTraderLayout.ConfirmPurchase(UixSystemDialogs.MeasureRich(capi, content.Item, UixTraderLayout.SmallContentWidth),
            LineHeight(UixTextSize.Sm, theme), UixSystemDialogs.MeasureRich(capi, content.TotalCost, UixTraderLayout.SmallContentWidth), ControlHeight(theme),
            ButtonWidth(Lang.Get("general-cancel"), theme), ButtonWidth(Lang.Get("Purchase"), theme));

    /// <summary>"Purchase this item?": item rich text, the delivery switch (vanilla element, tier B) and label, the cost lines, the buttons.</summary>
    internal static void AddConfirmPurchaseContent(GuiComposer composer, UixConfirmPurchaseGeometry g, TraderOrigin o, ConfirmPurchaseContent content,
        UixTheme theme)
    {
        composer.AddRichtext(content.Item, o.Bounds(g.Item), o.Key(ItemKey));
        composer.AddSwitch(content.OnDelivery, o.Bounds(g.Switch), o.Key(DeliveryKey), UixTraderLayout.SwitchSize);
        composer.AddUixLabel(Lang.Get("Deliver to current trader"), o.Bounds(g.SwitchLabel), UixTextSize.Sm, key: o.Key(SwitchLabelKey));
        composer.AddRichtext(content.DeliveryCost, o.Bounds(g.DeliveryCost), o.Key(DeliveryCostKey));
        composer.AddRichtext(content.TotalCost, o.Bounds(g.TotalCost), o.Key(TotalCostKey));
        composer.AddUixButton(Lang.Get("general-cancel"), content.OnCancel, o.Bounds(g.Cancel), UixButtonVariant.Outline, key: o.Key(CancelKey));
        composer.AddUixTextButton(Lang.Get("Purchase"), content.OnPurchase, o.Bounds(g.Purchase), UixButtonVariant.Primary, key: o.Key(BuySellKey));
    }

    /// <summary>Installs a purchase confirmation composer (ours, or vanilla's on a failure): the composer entry and the mouse-capture bounds.</summary>
    public static void InstallConfirm(GuiDialogConfirmPurchase dialog, GuiComposer composer)
    {
        dialog.Composers[ConfirmComposerKey] = composer;
        CpBoundsField!.SetValue(dialog, composer.Bounds);
    }

    // ---------- create auction ----------

    /// <summary>The auction durations in weeks (vanilla: 1 - 5 times the server's duration multiplier).</summary>
    public static int[] Durations(int weeksMul) => Enumerable.Range(1, 5).Select(i => i * Math.Max(1, weeksMul)).ToArray();

    public static string DurationLabel(int weeks) => weeks == 1 ? Lang.Get("{0} week", weeks) : Lang.Get("{0} weeks", weeks);

    /// <summary>Builds and composes "Create Auction" under <paramref name="composerName"/> (the patch installs it, then calls <see cref="AfterCreateInstalled"/>).</summary>
    public static GuiComposer BuildCreateAuction(GuiDialogCreateAuction dialog, ICoreClientAPI capi, string composerName, int durationIndex,
        Action<int> onDurationIndex, Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        var auctionSys = Get<ModSystemAuction>(CaAuctionSysField!, dialog);
        var slotInventory = Get<InventoryGeneric>(CaSlotInvField!, dialog);
        string gear = Get<string>(CaGearField!, dialog) ?? "";
        int[] durations = Durations(auctionSys.DurationWeeksMul);
        int index = Math.Clamp(durationIndex, 0, durations.Length - 1);
        Action<string> vanillaPrice = UixMachineDialogs.Bind<Action<string>>(dialog, CaPriceMethod!);
        Action<string, bool> vanillaDuration = UixMachineDialogs.Bind<Action<string, bool>>(dialog, CaDurationMethod!);
        var content = new CreateAuctionContent(slotInventory, p => capi.Network.SendPacketClient(p),
            text =>
            {
                vanillaPrice(text);
                RecolourRich(dialog, CutKey, theme);
            },
            durations.Select(DurationLabel).ToArray(), index,
            i =>
            {
                onDurationIndex(i);
                vanillaDuration(durations[i].ToString(CultureInfo.InvariantCulture), true);
                RecolourRich(dialog, DepositKey, theme);
            },
            Lang.Get("Deposit: {0}", durations[index] / Math.Max(1, auctionSys.DurationWeeksMul)) + " " + gear,
            Lang.Get("Trader cut on sale (10%): {0}", 1) + " " + gear,
            Bind(dialog, CaCancelMethod!), UixMachineDialogs.Bind<ActionConsumable>(dialog, CreateConfirmMethod!));
        UixCreateAuctionGeometry g = CreateGeometry(capi, theme, content.DepositVtml);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, composerName, SmallPlacement(), g.Width, g.Height, Lang.Get("Create Auction"),
            () => dialog.TryClose(), log);
        AddCreateAuctionContent(composer, g, TraderOrigin.Dialog, content, theme);
        composer.Compose();
        GuiElementNumberInput price = composer.GetNumberInput(PriceKey);
        price.IntMode = true;
        return composer;
    }

    /// <summary>After our composer is installed: the price as vanilla sets it (fires vanilla's onPriceChanged into our cut text).</summary>
    public static void AfterCreateInstalled(GuiDialogCreateAuction dialog, GuiComposer composer, string? typedPrice)
    {
        GuiElementNumberInput price = composer.GetNumberInput(PriceKey);
        if (!string.IsNullOrEmpty(typedPrice))
        {
            price.SetValue(typedPrice);
        }
        else
        {
            price.SetValue(Get<int>(CaLastPriceField!, dialog));
        }
    }

    public static UixCreateAuctionGeometry CreateGeometry(ICoreClientAPI capi, UixTheme theme, string depositVtml)
        => UixTraderLayout.CreateAuction(LineHeight(UixTextSize.Sm, theme),
            UixSystemDialogs.MeasureRich(capi, VtmlUtil.Richtextify(capi, depositVtml, RichFont(theme)), UixTraderLayout.SmallContentWidth),
            ControlHeight(theme), ButtonWidth(Lang.Get("general-cancel"), theme), ButtonWidth(Lang.Get("Create Auction"), theme));

    /// <summary>"Create Auction": the slot well, price, duration select, deposit / cut lines, the buttons.</summary>
    internal static void AddCreateAuctionContent(GuiComposer composer, UixCreateAuctionGeometry g, TraderOrigin o, CreateAuctionContent content, UixTheme theme)
    {
        composer.AddUixPanel(o.Bounds(g.SlotWell), key: o.Key("betteruix-slotwell"));
        composer.AddUixItemSlotGrid(content.SlotInventory, content.SendPacket, 1, null, o.Bounds(g.Slot), o.Key(TraderSellingKey));
        composer.AddUixLabel(Lang.Get("Price in rusty gears"), o.Bounds(g.PriceLabel), UixTextSize.Sm, key: o.Key("betteruix-pricelabel"));
        composer.AddUixNumberEditor(o.Bounds(g.Price), content.OnPrice, o.Key(PriceKey), content.PriceText);
        composer.AddUixLabel(Lang.Get("Duration"), o.Bounds(g.DurationLabel), UixTextSize.Sm, key: o.Key("betteruix-durationlabel"));
        composer.AddUixSelect(o.Bounds(g.Duration), content.Durations.Select(d => new UixSelectOption(d)).ToArray(), content.DurationIndex,
            content.OnDuration, key: o.Key(DurationKey));
        AddRich(composer, content.DepositVtml, o.Bounds(g.Deposit), o.Key(DepositKey), theme);
        AddRich(composer, content.CutVtml, o.Bounds(g.Cut), o.Key(CutKey), theme);
        composer.AddUixButton(Lang.Get("general-cancel"), content.OnCancel, o.Bounds(g.Cancel), UixButtonVariant.Outline, key: o.Key(CancelKey));
        composer.AddUixTextButton(Lang.Get("Create Auction"), content.OnCreate, o.Bounds(g.Create), UixButtonVariant.Primary, key: o.Key(BuySellKey));
    }

    private static void AddRich(GuiComposer composer, string vtml, ElementBounds bounds, string key, UixTheme theme)
    {
        composer.AddRichtext(vtml, RichFont(theme), bounds, key);
        UixAuctionCell.Recolour(composer.GetRichtext(key), theme.Colors.Text, theme);
    }

    /// <summary>Vanilla's small rich text font in the theme text colour.</summary>
    public static CairoFont RichFont(UixTheme theme) => UixSystemDialogs.RichFont(theme, 1.0);

    /// <summary>Re-colours a rich text of the create auction composer after vanilla rewrote it with its white font.</summary>
    private static void RecolourRich(GuiDialogCreateAuction dialog, string key, UixTheme theme)
    {
        if (dialog.Composers[CreateComposerKey]?.GetRichtext(key) is { } rich)
        {
            UixAuctionCell.Recolour(rich, theme.Colors.Text, theme);
            rich.RecomposeText();
        }
    }

    /// <summary>Installs a create auction composer (ours, or vanilla's on a failure): the composer entry and the mouse-capture bounds.</summary>
    public static void InstallCreate(GuiDialogCreateAuction dialog, GuiComposer composer)
    {
        dialog.Composers[CreateComposerKey] = composer;
        CaBoundsField!.SetValue(dialog, composer.Bounds);
    }

    /// <summary>
    /// Vanilla's <c>OnCreateAuctionConfirm</c> with the duration from our select (vanilla reads a <see cref="GuiElementDropDown"/>): same checks,
    /// same errors, same packet, then closes, remembers the price, empties the slot and rings the bell.
    /// </summary>
    public static void ConfirmCreate(GuiDialogCreateAuction dialog, ICoreClientAPI capi, GuiComposer composer, int durationIndex)
    {
        var auctionSys = Get<ModSystemAuction>(CaAuctionSysField!, dialog);
        var slotInventory = Get<InventoryGeneric>(CaSlotInvField!, dialog);
        var owner = Get<EntityAgent>(CaOwnerField!, dialog);
        int[] durations = Durations(auctionSys.DurationWeeksMul);
        int weeks = durations[Math.Clamp(durationIndex, 0, durations.Length - 1)];
        int playerAssets = InventoryTrader.GetPlayerAssets(capi.World.Player.Entity);
        int price = (int)composer.GetNumberInput(PriceKey).GetValue();
        if (price < 1)
        {
            capi.TriggerIngameError(dialog, "atleast1gear", Lang.Get("Must sell item for at least 1 gear"));
            return;
        }
        if (price > 10000)
        {
            capi.TriggerIngameError(dialog, "lessthan10000gears", UixSettingsPages.L("auction-maxprice", "Cannot sell for more than 10000 gears"));
            return;
        }
        if (playerAssets < auctionSys.GetDepositCost(slotInventory[0]) * weeks / auctionSys.DurationWeeksMul)
        {
            capi.TriggerIngameError(dialog, "notenoughgears", Lang.Get("Not enough gears to pay the deposit"));
            return;
        }
        auctionSys.PlaceAuctionClient(owner, price, weeks);
        CaCloseMethod!.Invoke(dialog, null);
        CaLastPriceField!.SetValue(dialog, price);
        slotInventory[0].Itemstack = null;
        capi.Gui.PlaySound(new AssetLocation("effect/receptionbell.ogg"));
    }
}
