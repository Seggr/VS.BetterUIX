using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixHandbookLayout.SplitSearch"/>: the search slot split for the EvenBetterHandbook skin's search options button (a square
/// button at the slot's right end, <see cref="UixHandbookLayout.SearchOptionsGap"/> left of it, the field in the rest).
/// </summary>
public class UixHandbookSearchSplitTests
{
    [Fact]
    public void SearchOptionsGap_IsTheButtonRowGap()
    {
        Assert.Equal(UixGapRoles.ButtonRow, UixHandbookLayout.SearchOptionsGap);
        Assert.Equal(8f, UixHandbookLayout.SearchOptionsGap);
    }

    [Theory]
    [InlineData(36f)]
    [InlineData(30f)]
    [InlineData(40f)]
    public void NormalSlot_FieldShrinksByGapAndSquareButton(float h)
    {
        var slot = new UixRect(192f, 40f, UixHandbookLayout.SearchWidth, h);
        (UixRect field, UixRect options) = UixHandbookLayout.SplitSearch(slot);
        Assert.Equal(new UixRect(192f, 40f, 230f - 8f - h, h), field);
        Assert.Equal(new UixRect(192f + 230f - h, 40f, h, h), options);
        Assert.Equal(UixHandbookLayout.SearchOptionsGap, options.X - field.Right, 4);
        Assert.Equal(slot.Right, options.Right, 4);
    }

    [Fact]
    public void ComputedSearchSlot_SplitStaysInsideIt()
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f);
        (UixRect field, UixRect options) = UixHandbookLayout.SplitSearch(g.Search);
        Assert.Equal(g.Search.X, field.X);
        Assert.Equal(g.Search.Y, field.Y);
        Assert.Equal(g.Search.Height, field.Height);
        Assert.Equal(186f, field.Width);
        Assert.Equal(g.Search.Right, options.Right, 4);
        Assert.Equal(g.Search.Y, options.Y);
        Assert.True(options.Right <= g.CategoryFilter.X, "The options button must not reach the item category filter.");
    }

    [Fact]
    public void SlotNarrowerThanItsHeight_ButtonFillsTheSlot_NoField()
    {
        (UixRect field, UixRect options) = UixHandbookLayout.SplitSearch(new UixRect(10f, 20f, 30f, 36f));
        Assert.Equal(new UixRect(10f, 20f, 0f, 36f), field);
        Assert.Equal(new UixRect(10f, 20f, 30f, 30f), options);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-10f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void ZeroOrInvalidWidth_EverythingEmpty(float w)
    {
        (UixRect field, UixRect options) = UixHandbookLayout.SplitSearch(new UixRect(5f, 6f, w, 36f));
        Assert.Equal(0f, field.Width);
        Assert.Equal(5f, field.X);
        Assert.Equal(new UixRect(5f, 6f, 0f, 0f), options);
    }

    [Theory]
    [InlineData(36f, 0f, 0f)] // exactly square: no room for a gap
    [InlineData(40f, 4f, 0f)] // gap shrinks to the 4 px left
    [InlineData(43f, 7f, 0f)]
    [InlineData(44f, 8f, 0f)] // full gap, field still empty
    [InlineData(45f, 8f, 1f)] // first pixel of field
    public void GapShrinksWithoutRoom_FieldNeverNegative(float w, float expectedGap, float expectedField)
    {
        (UixRect field, UixRect options) = UixHandbookLayout.SplitSearch(new UixRect(0f, 0f, w, 36f));
        Assert.Equal(expectedField, field.Width);
        Assert.Equal(new UixRect(w - 36f, 0f, 36f, 36f), options);
        Assert.Equal(expectedGap, options.X - field.Width, 4);
        Assert.True(field.Width >= 0f);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    public void ZeroOrInvalidHeight_NoButton_FieldKeepsAllButTheGap(float h)
    {
        (UixRect field, UixRect options) = UixHandbookLayout.SplitSearch(new UixRect(1f, 2f, 230f, h));
        Assert.Equal(222f, field.Width);
        Assert.Equal(new UixRect(231f, 2f, 0f, 0f), options);
    }
}
