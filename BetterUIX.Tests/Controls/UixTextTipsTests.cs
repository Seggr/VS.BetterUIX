using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixTextTips"/> records cut texts and hit-tests them without a client (the presenter is only made on the first hover,
/// so the recording / <see cref="UixTextTips.Find"/> contract runs with a null client API); <see cref="UixTextTipHost"/> is tested
/// only in the states that need no presenter.
/// </summary>
public class UixTextTipsTests
{
    private static UixTextTips NewTips() => new(null!);

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public void Add_BlankText_Ignored(string? text)
    {
        UixTextTips tips = NewTips();
        tips.Add(10, 20, 30, 10, text);
        Assert.Equal(0, tips.Count);
    }

    [Theory]
    [InlineData(0f, 10f)]
    [InlineData(30f, 0f)]
    public void Add_EmptyRect_Ignored(float width, float height)
    {
        UixTextTips tips = NewTips();
        tips.Add(10, 20, width, height, "Full");
        tips.Add(new UixRect(10, 20, width, height), "Full");
        Assert.Equal(0, tips.Count);
    }

    [Fact]
    public void Find_TopLeftCorner_ReturnsTextAndRect()
    {
        UixTextTips tips = NewTips();
        tips.Add(10, 20, 30, 10, "Full");
        Assert.Equal(1, tips.Count);
        Assert.Equal("Full", tips.Find(10, 20, out UixRect rect));
        Assert.Equal(new UixRect(10, 20, 30, 10), rect);
    }

    [Fact]
    public void Find_JustInsideRightBottom_Hits()
    {
        UixTextTips tips = NewTips();
        tips.Add(10, 20, 30, 10, "Full");
        Assert.Equal("Full", tips.Find(39.9f, 29.9f, out _));
    }

    [Theory]
    [InlineData(40f, 20f)]  // right edge is outside (half-open)
    [InlineData(10f, 30f)]  // bottom edge is outside
    [InlineData(9.9f, 20f)] // left of the rect
    public void Find_OutsideOrOnFarEdge_Null(float x, float y)
    {
        UixTextTips tips = NewTips();
        tips.Add(10, 20, 30, 10, "Full");
        Assert.Null(tips.Find(x, y, out UixRect rect));
        Assert.Equal(default, rect);
    }

    [Fact]
    public void Find_Origin_OffsetsRect()
    {
        UixTextTips tips = NewTips();
        tips.Add(0, 0, 10, 10, "A");
        Assert.Equal("A", tips.Find(105, 205, out UixRect rect, 100, 200));
        Assert.Equal(new UixRect(100, 200, 10, 10), rect);
    }

    [Fact]
    public void Find_Overlap_FirstRecordedWins()
    {
        UixTextTips tips = NewTips();
        tips.Add(0, 0, 10, 10, "A");
        tips.Add(0, 0, 20, 20, "B");
        Assert.Equal("A", tips.Find(5, 5, out _));
        Assert.Equal("B", tips.Find(15, 15, out _));
    }

    [Fact]
    public void Clear_ForgetsEverything()
    {
        UixTextTips tips = NewTips();
        tips.Add(0, 0, 10, 10, "A");
        tips.Clear();
        Assert.Equal(0, tips.Count);
        Assert.Null(tips.Find(5, 5, out _));
    }

    [Fact]
    public void Host_WithoutPresenter_ReleaseResetSafe_NotShowing()
    {
        using UixTextTipHost host = new();
        Assert.False(host.IsShowing);
        host.Release(new object());
        host.Reset();
        Assert.False(host.IsShowing);
    }

    [Fact]
    public void Add_WithFont_FoundLikeAnyOther()
    {
        UixTextTips tips = NewTips();
        tips.Add(new UixRect(0, 0, 10, 10), "A", font => font);
        tips.Add(new UixRect(20, 0, 10, 10), "B");
        tips.Add(new UixRect(0, 0, 10, 10), " ", font => font);
        tips.Add(new UixRect(0, 0, 0, 10), "Empty", font => font);
        Assert.Equal(2, tips.Count);
        Assert.Equal("A", tips.Find(105, 5, out UixRect rect, 100));
        Assert.Equal(new UixRect(100, 0, 10, 10), rect);
        Assert.Equal("B", tips.Find(25, 5, out _));
    }

    /// <summary>Baking a texture needs Cairo, so only one with nothing baked can be tried here.</summary>
    [Fact]
    public void AddCut_EmptyTexture_IgnoredWithAndWithoutFont()
    {
        UixTextTips tips = NewTips();
        using var texture = new UixTextTexture(FakeClientApi.Create());
        tips.AddCut(texture, 0, 0, "Full", font => font);
        tips.AddCut(texture, 0, 0, "Full");
        Assert.Equal(0, tips.Count);
        Assert.Throws<System.ArgumentNullException>(() => tips.AddCut(null!, 0, 0, "Full", font => font));
    }
}
