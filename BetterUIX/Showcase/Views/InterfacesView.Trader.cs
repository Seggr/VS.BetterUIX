using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The batch 6d section of the Interfaces view: the trader (<see cref="UixTraderLayout"/>: tabs inside, one fixed size, "Local goods" with
/// price tags on the trade slots, the auction list with themed rows and the search row with <see cref="UixNumberEditor"/>s), "Purchase this
/// item?" and "Create Auction", composed by the REAL content builders of <see cref="UixTraderDialogs"/>. Sample goods and auctions (real
/// items where the codes exist); buttons and tabs only report. Mirrors the playground's trader section.
/// </summary>
public sealed partial class InterfacesView
{
    // [code, block, quantity, price, stock]
    private static readonly (string Code, bool Block, int Quantity, int Price)[] TraderSells =
    {
        ("game:flint", false, 16, 2), ("game:stick", false, 32, 1), ("game:ingot-copper", false, 4, 6), ("game:pickaxe-copper", false, 1, 14),
        ("game:axe-felling-copper", false, 1, 12), ("game:cobblestone-granite", true, 32, 3),
    };

    private static readonly (string Code, bool Block, int Quantity, int Price)[] TraderBuys =
    {
        ("game:stick", false, 64, 1), ("game:flint", false, 16, 1), ("game:cobblestone-granite", true, 64, 1), ("game:ingot-copper", false, 2, 5),
    };

    private static readonly (string Code, bool Block, int Quantity, int Price, string Seller, double Days)[] SampleAuctions =
    {
        ("game:ingot-copper", false, 8, 24, "Thorvald", 2.4), ("game:pickaxe-copper", false, 1, 18, "Lisbeth", 0.45),
        ("game:axe-felling-copper", false, 1, 15, "Mareike", 4.1), ("game:flint", false, 32, 6, "Oskar", 1.2),
        ("game:cobblestone-granite", true, 64, 9, "Ewan", 5.5),
    };

    private static double ComposeTraderSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "Trader (UixTraderLayout)", 0, y, width);
        y = t.Hint(composer, "Batch 6d: the tabs move inside the window and every tab keeps one size. Local goods shows a price tag on each trade slot (style classes slot.tag and currency; vanilla shows the price only in the tooltip). The auction tabs use the themed rows (auction.cell, auction.cell.selected, auction.cell.icon) and number fields that stay vanilla number inputs (UixNumberEditor, steppers input.stepper). Purchase and Create Auction sit on the compact shell.", 0, y, width);
        y = t.Hint(composer, "Preview only: sample goods and auctions, tabs and buttons report the click.", 0, y, width) + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        ComposeTraderGoods(composer, context, row);
        ComposeTraderAuctions(composer, context, row);
        ComposeConfirmPurchase(composer, context, row);
        ComposeCreateAuction(composer, context, row);
        return row.End();
    }

    /// <summary>The window frame, the tab strip and the pane origin of a trader preview.</summary>
    private static TraderOrigin TraderFrame(GuiComposer composer, ShowcaseViewContext context, Flow row, string caption, string title, int tab, float paneHeight,
        string suffix)
    {
        UixTheme theme = context.Theme;
        UixTraderShellGeometry shell = UixTraderLayout.Shell(UixTraderDialogs.TabStripHeight(theme), paneHeight);
        (double x, double y) = row.Place($"{caption} ({shell.Width} x {shell.Height})", shell.Width, shell.Height);
        Frame(composer, context, x, y, title, shell.Width, shell.Height);
        string[] names = { L("Local goods", "Local goods"), L("Auction house", "Auction house"), L("Your Auctions", "Your Auctions") };
        composer.AddUixTabs(names.Select(n => new UixTabItem(n)).ToArray(), tab, i => context.ReportClick($"Trader: tab {names[i]} (preview only)"),
            At(x, y, shell.Tabs), UixTabsVariant.Underline, key: UixTraderDialogs.TabsKey + suffix);
        return new TraderOrigin(x + shell.Pane.X, y + shell.Pane.Y, suffix, Clip: false);
    }

    private static ItemStack? TraderStack(ICoreClientAPI capi, string code, bool block, int quantity)
        => InventoryView.Stack(capi, new InventoryView.SampleItem(0, code, block, quantity));

    private static void ComposeTraderGoods(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        ICoreClientAPI capi = context.Capi;
        UixTheme theme = context.Theme;
        const int cols = 4, rows = 4;
        int goods = cols * rows;
        // Same slot layout as InventoryTrader: goods, buying cart, trader's demand, selling cart.
        var inventory = new InventoryGeneric(2 * goods + 2 * cols, "betteruix-showcase-trader", capi, (_, inv) => new ItemSlotTrade(inv));
        void Fill(int start, (string Code, bool Block, int Quantity, int Price)[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (TraderStack(capi, items[i].Code, items[i].Block, items[i].Quantity) is { } stack && inventory[start + i] is ItemSlotTrade slot)
                {
                    slot.SetTradeItem(new ResolvedTradeItem { Stack = stack, Price = items[i].Price, Stock = 3 });
                }
            }
        }
        Fill(0, TraderSells);
        Fill(goods, TraderSells.Take(2).ToArray());
        Fill(goods + cols, TraderBuys);
        Fill(goods + cols + goods, TraderBuys.Take(1).ToArray());

        float paneHeight = UixTraderDialogs.PaneHeight(theme, cols, rows);
        TraderOrigin o = TraderFrame(composer, context, row, "Trader: local goods", "Local goods - Rhona the commodities merchant", 0, paneHeight,
            "-preview-trader-goods");
        var content = new TraderGoodsContent(inventory, _ => { }, cols, rows, L("trader-newgoodsdelivery", "Delivery of new goods in 3 days"), "Rhona",
            UixTraderDialogs.PriceTag, Report(context, "Trader: Goodbye!"), Report(context, "Trader: Buy / Sell"),
            "Total Cost: 20 Gears", "You have 46 Gears", "Total Gain: 1 Gears", "Rhona has 1204 Gears");
        UixTraderDialogs.AddGoodsContent(composer, UixTraderDialogs.GoodsGeometry(theme, cols, rows, paneHeight), o, content, theme);
    }

    private static void ComposeTraderAuctions(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        ICoreClientAPI capi = context.Capi;
        UixTheme theme = context.Theme;
        float paneHeight = UixTraderDialogs.PaneHeight(theme, 4, 4);
        TraderOrigin o = TraderFrame(composer, context, row, "Trader: auction house", L("tradertabtitle-1", "Active Auctions"), 1, paneHeight,
            "-preview-trader-auctions");
        var slotInventory = new InventoryGeneric(1, "betteruix-showcase-auctionslot", capi);
        double now = capi.World.Calendar.TotalHours;
        bool currency = capi.ModLoader.GetModSystem<ModSystemAuction>()?.SingleCurrencyStack is not null;
        var auctions = new List<Auction>();
        if (currency)
        {
            foreach (var a in SampleAuctions)
            {
                if (TraderStack(capi, a.Code, a.Block, a.Quantity) is { } stack)
                {
                    auctions.Add(new Auction
                    {
                        ItemStack = stack, Price = a.Price, SellerName = a.Seller, State = EnumAuctionState.Active, PostedTotalHours = now,
                        ExpireTotalHours = now + a.Days * capi.World.Calendar.HoursPerDay, AuctionId = auctions.Count + 1,
                    });
                }
            }
        }
        Auction? selected = auctions.Skip(1).FirstOrDefault();
        var content = new TraderAuctionContent(false, true, "", _ => { }, _ => { }, _ => { }, Report(context, "Auction search: reset"),
            (auction, bounds) =>
            {
                bounds.fixedPaddingY = 0.0;
                int index = auctions.IndexOf(auction);
                return new UixAuctionCell(capi, slotInventory, bounds, auction, _ => context.ReportClick($"Auction: row {index + 1} (preview only)"))
                {
                    Selected = ReferenceEquals(auction, selected),
                };
            },
            auctions, _ => { }, Report(context, "Trader: Goodbye!"), Report(context, "Auction: Buy (opens Purchase this item?)"), Report(context, "Auction: place"),
            Report(context, "Auction: cancel"), Report(context, "Auction: collect funds"), Report(context, "Auction: retrieve items"), "0", "10000");
        (GuiElementCellList<Auction> list, _) = UixTraderDialogs.AddAuctionContent(composer, capi, UixTraderDialogs.AuctionGeometry(theme, false, true, paneHeight),
            o, content, theme);
        list.UnscaledCellVerPadding = 0;
        list.unscaledCellSpacing = (int)UixTraderLayout.CellSpacing;
    }

    private static void ComposeConfirmPurchase(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        ICoreClientAPI capi = context.Capi;
        UixTheme theme = context.Theme;
        if (TraderStack(capi, "game:pickaxe-copper", false, 1) is not { } stack)
        {
            return;
        }
        ItemStack? currency = capi.ModLoader.GetModSystem<ModSystemAuction>()?.SingleCurrencyStack;
        ConfirmPurchaseContent content = UixTraderDialogs.ConfirmContent(capi, theme, stack, currency, 5, 23,
            on => context.ReportClick($"Purchase: deliver {(on ? "on" : "off")} (preview only)"), Report(context, "Purchase: Cancel"), Report(context, "Purchase: Purchase"));
        UixConfirmPurchaseGeometry g = UixTraderDialogs.ConfirmGeometry(capi, theme, content);
        (double x, double y) = row.Place($"Purchase this item? ({g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, L("Purchase this item?", "Purchase this item?"), g.Width, g.Height);
        UixTraderDialogs.AddConfirmPurchaseContent(composer, g, new TraderOrigin(x, y, "-preview-purchase", Clip: false), content, theme);
    }

    private static void ComposeCreateAuction(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        ICoreClientAPI capi = context.Capi;
        UixTheme theme = context.Theme;
        var slotInventory = new InventoryGeneric(1, "betteruix-showcase-createauction", capi);
        if (TraderStack(capi, "game:pickaxe-copper", false, 1) is { } stack)
        {
            slotInventory[0].Itemstack = stack;
        }
        int[] durations = UixTraderDialogs.Durations(capi.ModLoader.GetModSystem<ModSystemAuction>()?.DurationWeeksMul ?? 1);
        string gear = " <itemstack type='item' code='gear-rusty' rsize='1.5' offy='0'>";
        var content = new CreateAuctionContent(slotInventory, _ => { }, _ => { }, durations.Select(UixTraderDialogs.DurationLabel).ToArray(), 1,
            i => context.ReportClick($"Create auction: duration {UixTraderDialogs.DurationLabel(durations[i])} (preview only)"),
            Lang.Get("Deposit: {0}", 2) + gear, Lang.Get("Trader cut on sale (10%): {0}", 3) + gear, Report(context, "Create auction: Cancel"),
            Report(context, "Create auction: Create Auction"), "28");
        UixCreateAuctionGeometry g = UixTraderDialogs.CreateGeometry(capi, theme, content.DepositVtml);
        (double x, double y) = row.Place($"Create Auction ({g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, L("Create Auction", "Create Auction"), g.Width, g.Height);
        UixTraderDialogs.AddCreateAuctionContent(composer, g, new TraderOrigin(x, y, "-preview-createauction", Clip: false), content, theme);
    }
}
