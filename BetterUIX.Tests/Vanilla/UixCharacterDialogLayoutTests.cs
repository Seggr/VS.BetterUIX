using System;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixCharacterDialogLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    // ---------- Constants / slot ids ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(10f, UixCharacterDialogLayout.ColumnGap);
        Assert.Equal(190f, UixCharacterDialogLayout.InsetWidth);
        Assert.Equal(6, UixCharacterDialogLayout.SlotRows);
        Assert.Equal(102f, UixCharacterDialogLayout.ArmorRowStep);
        Assert.Equal(385f, UixCharacterDialogLayout.ModTabContentWidth);
        Assert.Equal(25f, UixCharacterDialogLayout.VanillaTabContentTop);
        Assert.Equal(3f, UixCharacterDialogLayout.VanillaTabBleed);
        Assert.Equal(28f, UixCharacterDialogLayout.TabHeight);
        Assert.Equal(29f, UixCharacterDialogLayout.TabStripHeight);
        Assert.Equal(4f, UixCharacterDialogLayout.TabsContentGap);
        Assert.Equal(2f * UixSlotGridDialogLayout.Pitch, UixCharacterDialogLayout.ArmorRowStep);
    }

    [Fact]
    public void SlotIds_VanillaOrder()
    {
        Assert.Equal(new[] { 0, 1, 2, 11, 3, 4 }, UixCharacterDialogLayout.LeftSlotIds());
        Assert.Equal(new[] { 6, 7, 8, 10, 5, 9 }, UixCharacterDialogLayout.RightSlotIds());
        Assert.Equal(new[] { 12, 13, 14 }, UixCharacterDialogLayout.ArmorSlotIds());
    }

    [Fact]
    public void SlotIds_GearColumnsHoldSixRowsEach_AllIdsDistinctAndCoverZeroToFourteen()
    {
        Assert.Equal(UixCharacterDialogLayout.SlotRows, UixCharacterDialogLayout.LeftSlotIds().Length);
        Assert.Equal(UixCharacterDialogLayout.SlotRows, UixCharacterDialogLayout.RightSlotIds().Length);
        int[] all = UixCharacterDialogLayout.LeftSlotIds().Concat(UixCharacterDialogLayout.RightSlotIds())
            .Concat(UixCharacterDialogLayout.ArmorSlotIds()).OrderBy(i => i).ToArray();
        Assert.Equal(Enumerable.Range(0, 15), all);
    }

    [Fact]
    public void SlotIds_FreshArrayEachCall()
    {
        UixCharacterDialogLayout.LeftSlotIds()[0] = 99;
        UixCharacterDialogLayout.RightSlotIds()[0] = 99;
        UixCharacterDialogLayout.ArmorSlotIds()[0] = 99;
        Assert.Equal(0, UixCharacterDialogLayout.LeftSlotIds()[0]);
        Assert.Equal(6, UixCharacterDialogLayout.RightSlotIds()[0]);
        Assert.Equal(12, UixCharacterDialogLayout.ArmorSlotIds()[0]);
    }

    [Theory]
    [InlineData(true, 364f)]
    [InlineData(false, 306f)]
    public void ColumnsWidth(bool armor, float expected)
    {
        Near(expected, UixCharacterDialogLayout.ColumnsWidth(armor));
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_WithArmor_ExactGeometry()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, true);

        // Content 385 + 2 x bleed 3 = 391 wide (6 wider than before the bleed inset); block x = 10 + floor((391 - 364) / 2) = 23.
        Near(411f, g.Width);
        Near(378f, g.Height);
        Assert.True(g.ShowArmorSlots);
        NearRect(new UixRect(10, 32, 391, 29), g.Tabs);
        NearRect(new UixRect(10, 65, 391, 303), g.Content);
        NearRect(new UixRect(13, 40, 385, 325), g.ModTabArea);
        NearRect(new UixRect(23, 65, 51, 51), g.ArmorHead);
        NearRect(new UixRect(23, 167, 51, 51), g.ArmorBody);
        NearRect(new UixRect(23, 269, 51, 51), g.ArmorLegs);
        NearRect(new UixRect(81, 65, 51, 306), g.LeftSlots);
        NearRect(new UixRect(139, 65, 190, 303), g.Inset);
        NearRect(new UixRect(339, 65, 51, 306), g.RightSlots);
    }

    [Fact]
    public void Compute_WithoutArmor_ArmorEmpty_BlockCentred()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, false);

        Assert.False(g.ShowArmorSlots);
        Assert.Equal(default, g.ArmorHead);
        Assert.Equal(default, g.ArmorBody);
        Assert.Equal(default, g.ArmorLegs);
        Near(411f, g.Width);
        Near(378f, g.Height);
        NearRect(new UixRect(10, 65, 391, 303), g.Content);
        NearRect(new UixRect(13, 40, 385, 325), g.ModTabArea);
        // x = 10 + floor((391 - 306) / 2) = 52
        NearRect(new UixRect(52, 65, 51, 306), g.LeftSlots);
        NearRect(new UixRect(110, 65, 190, 303), g.Inset);
        NearRect(new UixRect(310, 65, 51, 306), g.RightSlots);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(-1f)]
    [InlineData(-1000f)]
    [InlineData(0f)]
    public void Compute_TabsHeightNaNNegativeOrInfinite_Zero(float tabsHeight)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(tabsHeight, true);
        Near(0f, g.Tabs.Height);
        Near(32f, g.Tabs.Y);
        Near(36f, g.Content.Y);
        Near(11f, g.ModTabArea.Y);
        Near(349f, g.Height);
        Assert.True(float.IsFinite(g.Width) && float.IsFinite(g.Height));
    }

    [Theory]
    [InlineData(0f, true)]
    [InlineData(41f, true)]
    [InlineData(41f, false)]
    [InlineData(120.5f, true)]
    [InlineData(120.5f, false)]
    public void Compute_Invariants(float tabsHeight, bool armor)
    {
        const float pad = 10f;
        const float slotPadding = UixSlotGridDialogLayout.SlotPadding;
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(tabsHeight, armor);
        var window = new UixRect(pad, pad, g.Width - 2f * pad, g.Height - 2f * pad);

        // Tabs above the content; mod area starts 25 above the content, inset by the bleed on the left, right and bottom.
        const float bleed = UixCharacterDialogLayout.VanillaTabBleed;
        Assert.True(g.Tabs.Bottom <= g.Content.Y);
        Assert.Equal(UixCharacterDialogLayout.ModTabArea(g.Content), g.ModTabArea);
        Near(g.Content.Y - UixCharacterDialogLayout.VanillaTabContentTop, g.ModTabArea.Y);
        Near(g.Content.X + bleed, g.ModTabArea.X);
        Near(g.Content.Right - bleed, g.ModTabArea.Right);
        Near(g.Content.Bottom - bleed, g.ModTabArea.Bottom);
        Near(g.Content.Width - 2f * bleed, g.ModTabArea.Width);
        Assert.True(g.ModTabArea.Width >= UixCharacterDialogLayout.ModTabContentWidth);
        Assert.True(g.Content.Width >= UixCharacterDialogLayout.ModTabContentWidth + 2f * bleed);
        Assert.True(window.Contains(g.Content));
        Assert.True(window.Contains(g.Tabs));

        // Columns (visible extents) inside the content, inset same height as content, no overlaps.
        UixRect Visible(UixRect r) => new(r.X, r.Y, r.Width - slotPadding, r.Height - slotPadding);
        Assert.True(g.Content.Contains(Visible(g.LeftSlots)));
        Assert.True(g.Content.Contains(Visible(g.RightSlots)));
        Assert.True(g.Content.Contains(g.Inset));
        Near(g.Content.Height, g.Inset.Height);
        Assert.False(Visible(g.LeftSlots).Intersects(g.Inset));
        Assert.False(Visible(g.RightSlots).Intersects(g.Inset));
        Near(UixCharacterDialogLayout.ColumnGap, g.Inset.X - Visible(g.LeftSlots).Right);
        Near(UixCharacterDialogLayout.ColumnGap, g.RightSlots.X - g.Inset.Right);

        // Centred block: left margin = floor((content - columns) / 2).
        float first = armor ? g.ArmorHead.X : g.LeftSlots.X;
        Near(g.Content.X + MathF.Floor((g.Content.Width - UixCharacterDialogLayout.ColumnsWidth(armor)) / 2f), first);
        Near(first + UixCharacterDialogLayout.ColumnsWidth(armor), Visible(g.RightSlots).Right);

        if (armor)
        {
            foreach (UixRect r in new[] { g.ArmorHead, g.ArmorBody, g.ArmorLegs })
            {
                Assert.True(g.Content.Contains(Visible(r)));
                Assert.False(Visible(r).Intersects(Visible(g.LeftSlots)));
            }
            Near(g.LeftSlots.Y, g.ArmorHead.Y);
            Near(UixCharacterDialogLayout.ArmorRowStep, g.ArmorBody.Y - g.ArmorHead.Y);
            Near(UixCharacterDialogLayout.ArmorRowStep, g.ArmorLegs.Y - g.ArmorBody.Y);
        }
    }

    // ---------- Mod tab area (vanilla bleed) ----------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Compute_ContentWidth391_ModTabAreaWidth385(bool armor)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, armor);
        Near(391f, g.Content.Width);
        Near(391f, g.Tabs.Width);
        Near(385f, g.ModTabArea.Width);
        Assert.True(g.ModTabArea.Width >= UixCharacterDialogLayout.ModTabContentWidth);
        Near(UixCharacterDialogLayout.ModTabContentWidth + 2f * UixCharacterDialogLayout.VanillaTabBleed, g.Content.Width);
    }

    [Fact]
    public void Compute_WithArmor_ModTabArea_13_40_385_325()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, true);
        NearRect(new UixRect(13, 40, 385, 325), g.ModTabArea);
    }

    /// <summary>
    /// Gourmand's clip in its mod tab: x from -3 to fixedWidth + 3, y from 28 (3 below vanilla's content top 25) to fixedHeight + 3,
    /// relative to the area it is handed (fixedWidth / fixedHeight = the area's size). That bleed must land inside the content.
    /// </summary>
    [Theory]
    [InlineData(29f, true)]
    [InlineData(29f, false)]
    [InlineData(0f, true)]
    [InlineData(41f, false)]
    [InlineData(120.5f, true)]
    public void Compute_GourmandStyleClip_StaysInsideContent(float tabsHeight, bool armor)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(tabsHeight, armor);
        UixRect area = g.ModTabArea;
        const float bleed = 3f;
        const float clipTop = 28f;
        float fixedWidth = area.Width, fixedHeight = area.Height;
        var clip = new UixRect(area.X - bleed, area.Y + clipTop, fixedWidth + 2f * bleed, fixedHeight + bleed - clipTop);

        Near(g.Content.Y - UixCharacterDialogLayout.VanillaTabContentTop, area.Y);
        Assert.True(g.Content.Contains(clip), $"clip {clip} not inside content {g.Content}");
        // The bleed reaches the content's left, right and bottom edge exactly (nothing outside).
        Near(g.Content.X, clip.X);
        Near(g.Content.Right, clip.Right);
        Near(g.Content.Bottom, clip.Bottom);
    }

    [Theory]
    [InlineData(10f, 65f, 391f, 303f)]
    [InlineData(0f, 0f, 100f, 50f)]
    [InlineData(-20f, 7.5f, 6.5f, 1f)]
    [InlineData(12.25f, 30f, 600f, 400f)]
    public void ModTabArea_InsetByBleed_Top25AboveContent(float x, float y, float w, float h)
    {
        var content = new UixRect(x, y, w, h);
        UixRect area = UixCharacterDialogLayout.ModTabArea(content);

        Near(x + UixCharacterDialogLayout.VanillaTabBleed, area.X);
        Near(y - UixCharacterDialogLayout.VanillaTabContentTop, area.Y);
        Near(Math.Max(0f, w - 2f * UixCharacterDialogLayout.VanillaTabBleed), area.Width);
        Near(content.Bottom - UixCharacterDialogLayout.VanillaTabBleed, area.Bottom);
        Near(content.Height + UixCharacterDialogLayout.VanillaTabContentTop - UixCharacterDialogLayout.VanillaTabBleed, area.Height);
    }

    [Fact]
    public void ModTabArea_CharacterContent_Exact()
    {
        NearRect(new UixRect(13, 40, 385, 325), UixCharacterDialogLayout.ModTabArea(new UixRect(10, 65, 391, 303)));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(3f)]
    [InlineData(5.99f)]
    [InlineData(6f)]
    public void ModTabArea_ContentNarrowerThanTwoBleeds_WidthClampsToZero(float width)
    {
        UixRect area = UixCharacterDialogLayout.ModTabArea(new UixRect(10, 65, width, 100));
        Near(0f, area.Width);
        Near(13f, area.X);
    }

    [Fact]
    public void ModTabArea_ZeroContent_WidthZero_AreaStillSpansTheTopBand()
    {
        // Zero-size content: no width; the height is the 25 above the content minus the bottom bleed (bottom = content.Bottom - 3).
        UixRect area = UixCharacterDialogLayout.ModTabArea(new UixRect(10, 65, 0, 0));
        NearRect(new UixRect(13, 40, 0, 22), area);
    }

    [Theory]
    [InlineData(-22f)]
    [InlineData(-30f)]
    [InlineData(-1000f)]
    public void ModTabArea_ContentHeightAtOrBelowMinus22_HeightClampsToZero(float height)
    {
        UixRect area = UixCharacterDialogLayout.ModTabArea(new UixRect(10, 65, 2, height));
        Near(0f, area.Width);
        Near(0f, area.Height);
        Near(40f, area.Y);
    }

    // ---------- TabIndexForData ----------

    [Theory]
    [InlineData(new[] { 0, 1 }, 1, 1)]
    [InlineData(new[] { 0, 1 }, 0, 0)]
    [InlineData(new[] { 0, 1 }, 2, -1)]
    [InlineData(new[] { 0, 1 }, -1, -1)]
    [InlineData(new[] { 0, 1 }, int.MaxValue, -1)]
    [InlineData(new[] { 0, 1 }, int.MinValue, -1)]
    [InlineData(new[] { 5, 3, 3 }, 3, 1)]
    [InlineData(new[] { 7, 7 }, 7, 0)]
    [InlineData(new[] { 10, 20, 30 }, 30, 2)]
    [InlineData(new[] { -1 }, -1, 0)]
    [InlineData(new int[0], 0, -1)]
    public void TabIndexForData(int[] dataInts, int currentTab, int expected)
    {
        Assert.Equal(expected, UixCharacterDialogLayout.TabIndexForData(dataInts, currentTab));
    }

    [Fact]
    public void TabIndexForData_Null_MinusOne()
    {
        Assert.Equal(-1, UixCharacterDialogLayout.TabIndexForData(null, 0));
    }

    // ---------- HandlerIndex ----------

    [Theory]
    [InlineData(1, 2, 1)]
    [InlineData(0, 2, 0)]
    [InlineData(2, 2, 0)]
    [InlineData(5, 2, 0)]
    [InlineData(-1, 2, 0)]
    [InlineData(int.MaxValue, 2, 0)]
    [InlineData(int.MinValue, 2, 0)]
    [InlineData(0, 1, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(0, 0, -1)]
    [InlineData(3, 0, -1)]
    [InlineData(0, -5, -1)]
    [InlineData(0, int.MinValue, -1)]
    public void HandlerIndex(int currentTab, int handlerCount, int expected)
    {
        Assert.Equal(expected, UixCharacterDialogLayout.HandlerIndex(currentTab, handlerCount));
    }
}
