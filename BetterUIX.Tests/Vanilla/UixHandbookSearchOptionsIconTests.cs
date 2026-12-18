using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixHandbookLayout.SearchOptionsIcon"/>: the EvenBetterHandbook skin's search options icon INSIDE the search field: the
/// search slot (full width, nothing moves) offset by the field's trailing action slot 0
/// (<see cref="UixInputLayout.TrailingAction(float, float, float, float, int)"/>), square; non-finite / negative sizes count as 0.
/// </summary>
public class UixHandbookSearchOptionsIconTests
{
    private static float Size(float v) => float.IsFinite(v) && v > 0f ? v : 0f;

    [Fact]
    public void NormalSlot_RightEndOfTheField_VerticallyCentred()
    {
        var search = new UixRect(192f, 40f, UixHandbookLayout.SearchWidth, 36f);
        // 230 wide: left = 230 - 4 - 28 = 198; top = (36 - 28) / 2 = 4.
        Assert.Equal(new UixRect(390f, 44f, 28f, 28f), UixHandbookLayout.SearchOptionsIcon(search, 28f, 4f));
    }

    [Theory]
    [InlineData(192f, 40f, 230f, 36f, 28f, 4f)]
    [InlineData(0f, 0f, 230f, 30f, 24f, 2f)]
    [InlineData(-10f, 5f, 100f, 40f, 32f, 4f)]
    [InlineData(5f, 6f, 300f, 36f, 0f, 0f)]
    public void EqualsSearchSlotOffsetByTrailingActionSlot0(float x, float y, float w, float h, float size, float margin)
    {
        var search = new UixRect(x, y, w, h);
        (float left, float top) = UixInputLayout.TrailingAction(w, h, size, margin, 0);
        Assert.Equal(new UixRect(x + left, y + top, size, size), UixHandbookLayout.SearchOptionsIcon(search, size, margin));
    }

    [Fact]
    public void SearchSlotUnchanged_IconInsideIt()
    {
        UixHandbookGeometry g = UixHandbookLayout.Compute(36f, 500f);
        UixRect icon = UixHandbookLayout.SearchOptionsIcon(g.Search, 28f, 4f);
        Assert.Equal(UixHandbookLayout.SearchWidth, g.Search.Width);
        Assert.True(icon.X >= g.Search.X && icon.Right <= g.Search.Right, $"icon {icon} outside the search slot {g.Search}");
        Assert.True(icon.Y >= g.Search.Y && icon.Bottom <= g.Search.Bottom, $"icon {icon} outside the search slot {g.Search}");
        Assert.Equal(4f, g.Search.Right - icon.Right, 4);
    }

    [Fact]
    public void ThemeMetrics_MatchTheSearchInputsActionSlot()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        float size = UixFormMetrics.ActionSize(theme);
        float margin = UixFormMetrics.ActionMargin(theme);
        var search = new UixRect(192f, 40f, UixHandbookLayout.SearchWidth, 36f);
        UixRect icon = UixHandbookLayout.SearchOptionsIcon(search, size, margin);
        Assert.Equal(size, icon.Width);
        Assert.Equal(size, icon.Height);
        Assert.Equal(search.Right - margin, icon.Right, 4);
        Assert.Equal(search.Y + (search.Height - size) * 0.5f, icon.Y, 4);
    }

    [Theory]
    [InlineData(float.NaN, 4f)]
    [InlineData(-28f, 4f)]
    [InlineData(float.PositiveInfinity, 4f)]
    [InlineData(28f, float.NaN)]
    [InlineData(28f, -4f)]
    [InlineData(28f, float.NegativeInfinity)]
    [InlineData(float.NaN, float.NaN)]
    public void BadActionSizes_CountAsZero(float size, float margin)
    {
        var search = new UixRect(192f, 40f, 230f, 36f);
        UixRect icon = UixHandbookLayout.SearchOptionsIcon(search, size, margin);
        Assert.Equal(UixHandbookLayout.SearchOptionsIcon(search, Size(size), Size(margin)), icon);
        Assert.Equal(Size(size), icon.Width);
        Assert.Equal(Size(size), icon.Height);
        Assert.True(float.IsFinite(icon.X) && float.IsFinite(icon.Y), $"icon {icon}");
    }

    [Theory]
    [InlineData(float.NaN, 36f)]
    [InlineData(-230f, 36f)]
    [InlineData(float.PositiveInfinity, 36f)]
    [InlineData(230f, float.NaN)]
    [InlineData(230f, -36f)]
    public void BadSearchSizes_CountAsZero(float w, float h)
    {
        UixRect icon = UixHandbookLayout.SearchOptionsIcon(new UixRect(192f, 40f, w, h), 28f, 4f);
        (float left, float top) = UixInputLayout.TrailingAction(Size(w), Size(h), 28f, 4f, 0);
        Assert.Equal(new UixRect(192f + left, 40f + top, 28f, 28f), icon);
        Assert.True(float.IsFinite(icon.X) && float.IsFinite(icon.Y), $"icon {icon}");
    }

    [Fact]
    public void ZeroSizes_ZeroSizedIconAtTheSlotEnd()
    {
        var search = new UixRect(10f, 20f, 230f, 36f);
        Assert.Equal(new UixRect(240f, 38f, 0f, 0f), UixHandbookLayout.SearchOptionsIcon(search, 0f, 0f));
        Assert.Equal(new UixRect(240f, 38f, 0f, 0f), UixHandbookLayout.SearchOptionsIcon(search, float.NaN, -1f));
    }
}
