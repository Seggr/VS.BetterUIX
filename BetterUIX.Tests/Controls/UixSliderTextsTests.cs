using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// The per-slider text cache of <see cref="UixSliderControl.DrawThemed"/> (<see cref="UixSliderTexts"/>, TODO-0127): the font follows
/// the theme instance, the element scale and the GUI scale; a rebuilt font or <see cref="UixSliderTexts.Invalidate"/> drops the cached
/// bubble and resting texts. Only the managed part is tested: <see cref="UixSliderTexts.EnsureFont"/> builds a <see cref="CairoFont"/>,
/// whose type initializer needs native libcairo-2, which the test host does not load (DllNotFoundException).
/// </summary>
public sealed class UixSliderTextsTests : System.IDisposable
{
    private readonly UixSliderTexts texts = new(FakeClientApi.Create());

    public void Dispose() => texts.Dispose();

    private void SetCachedTexts()
    {
        texts.BubbleFor = "50";
        texts.RestingFor = "50%";
    }

    [Fact]
    public void Construct_NoCachedTexts()
    {
        Assert.Null(texts.BubbleFor);
        Assert.Null(texts.RestingFor);
        Assert.NotNull(texts.Bubble);
        Assert.NotNull(texts.Resting);
        Assert.NotSame(texts.Bubble, texts.Resting);
    }

    [Fact]
    public void Invalidate_ResetsCachedTexts()
    {
        SetCachedTexts();
        texts.Invalidate();
        Assert.Null(texts.BubbleFor);
        Assert.Null(texts.RestingFor);
    }
}
