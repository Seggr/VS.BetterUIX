using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Tests.Vanilla;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixDynamicTextSink"/>: a hidden <see cref="GuiElementDynamicText"/> vanilla can still write into / read back by key, that
/// is never hit and never handles a press (a plain hidden dynamic text marks every press inside its bounds handled, edges included).
/// The constructor's default font (<see cref="CairoFont.WhiteDetailText"/>) runs CairoFont's type initializer, which needs the game's
/// native libcairo-2 (<see cref="CrashReproHost.EnsureNativeCairo"/>), so these tests need the game installed and skip otherwise.
/// <c>SetNewText</c> is not covered: it bakes a texture (Cairo + texture upload), which the fake client API cannot do.
/// Mutates the global GUI scale (bounds calculation), hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)] // RuntimeEnv.GUIScale
public sealed class UixDynamicTextSinkTests : IDisposable
{
    private readonly float savedScale;
    private readonly ICoreClientAPI capi = FakeClientApi.Create();

    public UixDynamicTextSinkTests()
    {
        CrashReproHost.EnsureNativeCairo();
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = 1f;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    private static ElementBounds Calculated(double x, double y, double w, double h)
    {
        ElementBounds b = ElementBounds.Fixed(x, y, w, h);
        b.ParentBounds = ElementBounds.Empty;
        b.CalcWorldBounds();
        return b;
    }

    [GameInstalledTheory]
    [InlineData(0, 0)]
    [InlineData(5, 5)]
    [InlineData(10, 10)]
    public void Press_IsNotHandled_AndIsNeverInside(int x, int y)
    {
        var sink = new UixDynamicTextSink(capi, "text", Calculated(0, 0, 10, 10));

        Assert.False(sink.IsPositionInside(x, y));

        var press = new MouseEvent(x, y);
        sink.OnMouseDown(capi, press);
        Assert.False(press.Handled);

        // Even a caller bypassing IsPositionInside gets the press left unhandled.
        var direct = new MouseEvent(x, y);
        sink.OnMouseDownOnElement(capi, direct);
        Assert.False(direct.Handled);
    }

    [GameInstalledFact]
    public void Press_WithOnClickSet_IsNotHandled_AndOnClickIsNotInvoked()
    {
        int clicks = 0;
        var sink = new UixDynamicTextSink(capi, "text", Calculated(0, 0, 10, 10)) { OnClick = () => clicks++ };

        var press = new MouseEvent(5, 5);
        sink.OnMouseDown(capi, press);
        sink.OnMouseDownOnElement(capi, new MouseEvent(5, 5));

        Assert.False(press.Handled);
        Assert.Equal(0, clicks);
    }

    [GameInstalledFact]
    public void VanillaHiddenDynamicText_SameBounds_HandlesThePressAtOrigin()
    {
        // The contract the sink exists for: vanilla's dynamic text marks a press inside (edges included) handled.
        var vanilla = new GuiElementDynamicText(capi, "text", CairoFont.WhiteDetailText(), Calculated(0, 0, 10, 10));

        Assert.True(vanilla.IsPositionInside(0, 0));
        var press = new MouseEvent(0, 0);
        vanilla.OnMouseDown(capi, press);
        Assert.True(press.Handled);
    }

    [GameInstalledFact]
    public void IsAGuiElementDynamicText()
    {
        GuiElement sink = new UixDynamicTextSink(capi);

        Assert.IsAssignableFrom<GuiElementDynamicText>(sink);
        Assert.True(typeof(UixDynamicTextSink).IsSealed);
    }

    [GameInstalledTheory]
    [InlineData("hello")]
    [InlineData("")]
    [InlineData("two\nlines")]
    public void Text_RoundTripsTheConstructorText(string text)
    {
        var sink = new UixDynamicTextSink(capi, text);

        Assert.Equal(text, sink.Text);
        Assert.Equal(text, sink.GetText());
    }

    [GameInstalledFact]
    public void NullText_BecomesEmpty()
    {
        var sink = new UixDynamicTextSink(capi, null);

        Assert.Equal("", sink.Text);
        Assert.Equal("", sink.GetText());
    }

    [GameInstalledFact]
    public void DefaultText_IsEmpty()
    {
        Assert.Equal("", new UixDynamicTextSink(capi).Text);
    }

    [GameInstalledFact]
    public void DefaultBounds_AreFourByFourAtTheOrigin()
    {
        var sink = new UixDynamicTextSink(capi);

        Assert.NotNull(sink.Bounds);
        Assert.Equal(0, sink.Bounds.fixedX);
        Assert.Equal(0, sink.Bounds.fixedY);
        Assert.Equal(4, sink.Bounds.fixedWidth);
        Assert.Equal(4, sink.Bounds.fixedHeight);
    }

    [GameInstalledFact]
    public void DefaultBounds_AreANewInstancePerSink()
    {
        Assert.NotSame(new UixDynamicTextSink(capi).Bounds, new UixDynamicTextSink(capi).Bounds);
    }

    [GameInstalledFact]
    public void GivenBounds_AreUsed()
    {
        ElementBounds bounds = Calculated(3, 4, 10, 10);

        Assert.Same(bounds, new UixDynamicTextSink(capi, "x", bounds).Bounds);
    }

    [GameInstalledFact]
    public void DefaultFont_IsNotNull_GivenFontIsUsed()
    {
        Assert.NotNull(new UixDynamicTextSink(capi).Font);

        CairoFont font = CairoFont.WhiteSmallText();
        Assert.Same(font, new UixDynamicTextSink(capi, "x", null, font).Font);
    }
}
