using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixTraderLayoutTests
{
    private static void AssertRect(UixRect expected, UixRect actual, int precision = 3)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    private static void AssertNoOverlaps(params UixRect[] rects)
    {
        UixRect[] present = rects.Where(r => r.Width > 0f && r.Height > 0f).ToArray();
        for (int i = 0; i < present.Length; i++)
        {
            for (int j = i + 1; j < present.Length; j++)
            {
                Assert.False(present[i].Intersects(present[j]), $"{present[i]} overlaps {present[j]}");
            }
        }
    }

    // ---------- Helpers ----------

    [Fact]
    public void PaneWidth_Is778()
    {
        Assert.Equal(778f, UixTraderLayout.PaneWidth);
    }

    [Theory]
    [InlineData(449f, 452f)]
    [InlineData(500f, 500f)]
    [InlineData(float.NaN, 452f)]
    [InlineData(-10f, 452f)]
    [InlineData(float.PositiveInfinity, 452f)]
    public void PaneHeight_AtLeastMin(float content, float expected)
    {
        Assert.Equal(expected, UixTraderLayout.PaneHeight(content));
    }

    [Theory]
    [InlineData(4, 4, 209f, 209f)]
    [InlineData(4, 1, 209f, 56f)]
    [InlineData(1, 1, 56f, 56f)]
    public void GridWell_ExactNumbers(int columns, int rows, float w, float h)
    {
        (float width, float height) = UixTraderLayout.GridWell(columns, rows);
        Assert.Equal(w, width);
        Assert.Equal(h, height);
    }

    [Theory]
    [InlineData(0, 0f)]
    [InlineData(-3, 0f)]
    [InlineData(1, 48f)]
    [InlineData(4, 201f)]
    public void GridExtent_ExactNumbers(int count, float expected)
    {
        Assert.Equal(expected, UixTraderLayout.GridExtent(count));
    }

    // ---------- Shell ----------

    [Fact]
    public void Shell_WithTabs_ExactNumbers()
    {
        UixTraderShellGeometry g = UixTraderLayout.Shell(41f, 452f);
        Assert.Equal(798f, g.Width);
        Assert.Equal(545f, g.Height);
        AssertRect(new UixRect(10, 32, 778, 41), g.Tabs);
        AssertRect(new UixRect(10, 83, 778, 452), g.Pane);
    }

    [Fact]
    public void Shell_NoTabs_PaneUnderTitleBar()
    {
        UixTraderShellGeometry g = UixTraderLayout.Shell(0f, 452f);
        Assert.Equal(798f, g.Width);
        Assert.Equal(494f, g.Height);
        Assert.Equal(0f, g.Tabs.Height);
        AssertRect(new UixRect(10, 32, 778, 452), g.Pane);
    }

    [Fact]
    public void Shell_NaN_TreatedAsZero()
    {
        UixTraderShellGeometry g = UixTraderLayout.Shell(float.NaN, float.NaN);
        Assert.Equal(0f, g.Tabs.Height);
        AssertRect(new UixRect(10, 32, 778, 0), g.Pane);
        Assert.Equal(42f, g.Height);
    }

    // ---------- Local goods ----------

    [Fact]
    public void Goods_ExactNumbers()
    {
        UixTraderGoodsGeometry g = UixTraderLayout.Goods(4, 4, 36f, 20f, 16f, 100f, 110f, 452f);
        AssertRect(new UixRect(0, 0, 778, 16), g.Notice);

        AssertRect(new UixRect(85, 26, 294, 20), g.Buy.Heading);
        AssertRect(new UixRect(85, 50, 209, 209), g.Buy.GridWell);
        AssertRect(new UixRect(89, 54, 201, 201), g.Buy.Grid);
        AssertRect(new UixRect(85, 269, 294, 20), g.Buy.CartHeading);
        AssertRect(new UixRect(85, 293, 209, 56), g.Buy.CartWell);
        AssertRect(new UixRect(89, 297, 201, 48), g.Buy.Cart);
        AssertRect(new UixRect(85, 359, 294, 20), g.Buy.Total);
        AssertRect(new UixRect(85, 383, 294, 20), g.Buy.Money);

        AssertRect(new UixRect(484, 26, 294, 20), g.Sell.Heading);
        AssertRect(new UixRect(484, 50, 209, 209), g.Sell.GridWell);
        AssertRect(new UixRect(488, 54, 201, 201), g.Sell.Grid);
        AssertRect(new UixRect(484, 269, 294, 20), g.Sell.CartHeading);
        AssertRect(new UixRect(484, 293, 209, 56), g.Sell.CartWell);
        AssertRect(new UixRect(488, 297, 201, 48), g.Sell.Cart);
        AssertRect(new UixRect(484, 359, 294, 20), g.Sell.Total);
        AssertRect(new UixRect(484, 383, 294, 20), g.Sell.Money);

        AssertRect(new UixRect(389, 26, 1, 377), g.Divider);
        AssertRect(new UixRect(0, 416, 100, 36), g.Goodbye);
        AssertRect(new UixRect(668, 416, 110, 36), g.BuySell);
        Assert.Equal(449f, g.ContentHeight);
    }

    [Fact]
    public void Goods_ContentHeight_FitsMinPane()
    {
        UixTraderGoodsGeometry g = UixTraderLayout.Goods(4, 4, 36f, 20f, 16f, 100f, 110f, 452f);
        Assert.Equal(452f, UixTraderLayout.PaneHeight(g.ContentHeight));
    }

    [Fact]
    public void Goods_PaneHeightZero_ButtonsAtContentBottom()
    {
        UixTraderGoodsGeometry g = UixTraderLayout.Goods(4, 4, 36f, 20f, 16f, 100f, 110f, 0f);
        Assert.Equal(413f, g.Goodbye.Y);
        Assert.Equal(413f, g.BuySell.Y);
        Assert.Equal(449f, g.ContentHeight);
    }

    [Fact]
    public void Goods_ZeroColumnsRows_TreatedAsOne()
    {
        UixTraderGoodsGeometry zero = UixTraderLayout.Goods(0, 0, 36f, 20f, 16f, 100f, 110f, 452f);
        UixTraderGoodsGeometry one = UixTraderLayout.Goods(1, 1, 36f, 20f, 16f, 100f, 110f, 452f);
        Assert.Equal(one, zero);
        Assert.Equal(56f, one.Buy.GridWell.Width);
        Assert.Equal(56f, one.Buy.GridWell.Height);
    }

    [Fact]
    public void Goods_NoOverlaps_DividerBetweenColumns()
    {
        UixTraderGoodsGeometry g = UixTraderLayout.Goods(4, 4, 36f, 20f, 16f, 100f, 110f, 452f);
        AssertNoOverlaps(g.Notice, g.Buy.Heading, g.Buy.GridWell, g.Buy.CartHeading, g.Buy.CartWell, g.Buy.Total, g.Buy.Money,
            g.Sell.Heading, g.Sell.GridWell, g.Sell.CartHeading, g.Sell.CartWell, g.Sell.Total, g.Sell.Money, g.Divider, g.Goodbye, g.BuySell);
        Assert.True(g.Divider.X >= g.Buy.Heading.Right && g.Divider.Right <= g.Sell.Heading.X);
        Assert.True(g.Buy.GridWell.Contains(g.Buy.Grid));
        Assert.True(g.Sell.CartWell.Contains(g.Sell.Cart));
    }

    // ---------- Auctions ----------

    [Fact]
    public void Auctions_WithSearch_ExactNumbers()
    {
        UixAuctionTabGeometry g = UixTraderLayout.Auctions(true, 452f, 36f, 70f, 72f, 100f, 80f, 130f);
        Assert.True(g.HasSearch);
        AssertRect(new UixRect(0, 0, 272, 36), g.Search);
        AssertRect(new UixRect(284, 0, 70, 36), g.MinLabel);
        AssertRect(new UixRect(360, 0, 120, 36), g.MinInput);
        AssertRect(new UixRect(484, 10, 16, 16), g.MinCurrency);
        AssertRect(new UixRect(512, 0, 72, 36), g.MaxLabel);
        AssertRect(new UixRect(590, 0, 120, 36), g.MaxInput);
        AssertRect(new UixRect(714, 10, 16, 16), g.MaxCurrency);
        AssertRect(new UixRect(742, 0, 36, 36), g.Reset);
        AssertRect(new UixRect(0, 44, 760, 362), g.ListWell);
        AssertRect(new UixRect(4, 48, 752, 354), g.List);
        AssertRect(new UixRect(764, 44, 14, 362), g.Scrollbar);
        AssertRect(new UixRect(0, 416, 100, 36), g.Goodbye);
        AssertRect(new UixRect(698, 416, 80, 36), g.Primary);
        AssertRect(new UixRect(560, 416, 130, 36), g.Secondary);
        AssertNoOverlaps(g.Search, g.MinLabel, g.MinInput, g.MinCurrency, g.MaxLabel, g.MaxInput, g.MaxCurrency, g.Reset, g.ListWell,
            g.Scrollbar, g.Goodbye, g.Primary, g.Secondary);
    }

    [Fact]
    public void Auctions_NoSearch_ExactNumbers()
    {
        UixAuctionTabGeometry g = UixTraderLayout.Auctions(false, 452f, 36f, 70f, 72f, 100f, 80f, 0f);
        Assert.False(g.HasSearch);
        Assert.Equal(default, g.Search);
        Assert.Equal(default, g.MinLabel);
        Assert.Equal(default, g.MinInput);
        Assert.Equal(default, g.MinCurrency);
        Assert.Equal(default, g.MaxLabel);
        Assert.Equal(default, g.MaxInput);
        Assert.Equal(default, g.MaxCurrency);
        Assert.Equal(default, g.Reset);
        AssertRect(new UixRect(0, 0, 760, 406), g.ListWell);
        AssertRect(new UixRect(4, 4, 752, 398), g.List);
        AssertRect(new UixRect(764, 0, 14, 406), g.Scrollbar);
        AssertRect(new UixRect(690, 416, 0, 36), g.Secondary);
    }

    [Fact]
    public void Auctions_PaneHeightZero_NoNegatives()
    {
        UixAuctionTabGeometry g = UixTraderLayout.Auctions(false, 0f, 36f, 70f, 72f, 100f, 80f, 130f);
        Assert.Equal(0f, g.ListWell.Height);
        Assert.Equal(0f, g.List.Height);
        Assert.Equal(0f, g.Scrollbar.Height);
        Assert.Equal(0f, g.Goodbye.Y);
        Assert.Equal(0f, g.Primary.Y);
        Assert.Equal(0f, g.Secondary.Y);
    }

    // ---------- Purchase / Create auction ----------

    [Fact]
    public void ConfirmPurchase_ExactNumbers()
    {
        UixConfirmPurchaseGeometry g = UixTraderLayout.ConfirmPurchase(90f, 20f, 24f, 36f, 90f, 100f);
        Assert.Equal(320f, g.Width);
        Assert.Equal(285f, g.Height);
        AssertRect(new UixRect(10, 32, 300, 90), g.Item);
        AssertRect(new UixRect(10, 132, 25, 25), g.Switch);
        AssertRect(new UixRect(43, 134.5f, 267, 20), g.SwitchLabel);
        AssertRect(new UixRect(10, 167, 300, 24), g.DeliveryCost);
        AssertRect(new UixRect(10, 195, 300, 24), g.TotalCost);
        AssertRect(new UixRect(10, 239, 90, 36), g.Cancel);
        AssertRect(new UixRect(210, 239, 100, 36), g.Purchase);
        AssertNoOverlaps(g.Item, g.Switch, g.SwitchLabel, g.DeliveryCost, g.TotalCost, g.Cancel, g.Purchase);
    }

    [Fact]
    public void ConfirmPurchase_SmallItem_UsesMinHeight()
    {
        UixConfirmPurchaseGeometry g = UixTraderLayout.ConfirmPurchase(30f, 20f, 24f, 36f, 90f, 100f);
        Assert.Equal(60f, g.Item.Height);
    }

    [Fact]
    public void CreateAuction_ExactNumbers()
    {
        UixCreateAuctionGeometry g = UixTraderLayout.CreateAuction(20f, 24f, 36f, 90f, 140f);
        Assert.Equal(320f, g.Width);
        Assert.Equal(356f, g.Height);
        AssertRect(new UixRect(10, 32, 56, 56), g.SlotWell);
        AssertRect(new UixRect(14, 36, 48, 48), g.Slot);
        AssertRect(new UixRect(10, 98, 300, 20), g.PriceLabel);
        AssertRect(new UixRect(10, 122, 150, 36), g.Price);
        AssertRect(new UixRect(10, 168, 300, 20), g.DurationLabel);
        AssertRect(new UixRect(10, 192, 200, 36), g.Duration);
        AssertRect(new UixRect(10, 238, 300, 24), g.Deposit);
        AssertRect(new UixRect(10, 266, 300, 24), g.Cut);
        AssertRect(new UixRect(10, 310, 90, 36), g.Cancel);
        AssertRect(new UixRect(170, 310, 140, 36), g.Create);
        AssertNoOverlaps(g.SlotWell, g.PriceLabel, g.Price, g.DurationLabel, g.Duration, g.Deposit, g.Cut, g.Cancel, g.Create);
    }

    // ---------- Auction cell icon well ----------

    [Fact]
    public void CellIconWell_Scaled_ClampedToCellHeight()
    {
        AssertRect(new UixRect(10, 20, 70, 35), UixTraderLayout.CellIconWell(new UixRect(10, 20, 752, 35), 2f));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(0f)]
    [InlineData(-1f)]
    public void CellIconWell_InvalidScale_UsesOne(float scale)
    {
        AssertRect(new UixRect(10, 20, 35, 35), UixTraderLayout.CellIconWell(new UixRect(10, 20, 752, 35), scale));
    }

    [Fact]
    public void CellIconWell_EmptyCell_IsEmpty()
    {
        AssertRect(new UixRect(5, 6, 0, 0), UixTraderLayout.CellIconWell(new UixRect(5, 6, 0, 0), 1f));
    }
}
