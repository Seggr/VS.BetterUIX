using Cairo;
using Xunit;

namespace BetterUIX.Tests.Vanilla.CrashRepro;

/// <summary>
/// Suspect B, library half: does cairo-sharp's <c>ImageSurface.BlurPartial(range, edge, x1, y1, x2, y2)</c> clamp a rectangle that
/// reaches past the surface? No - <c>GaussianBlur</c> walks <c>row * width + column</c> over raw pointers.) Runs on a
/// guarded buffer (<see cref="GuardedSurface"/>) so an overrun is counted, not suffered. Only the one-column overshoot is here: the
/// managed scratch copy inside GaussianBlur (<c>new int[w * h]</c>) is overrun by the same single int, which on x64 lands in the
/// next object's header padding (harmless). The row overshoot overruns that managed copy by a whole row and lives in
/// <see cref="CairoSharpBlurPartialRowOverrunCrashTests"/> (opt-in, expected to crash the host).
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class CrashReproBlurPartialClampTests
{
    private const double Range = 9.0; // GuiElement.scaled(9) at GUI scale 1
    private const int Edge = 19;      // (int)(2 * range + 1)

    [GameInstalledTheory]
    [InlineData(300, 180)]
    [InlineData(392, 103)]
    [InlineData(312, 421)]
    public void BlurPartial_ExactSurfaceRect_StaysInside(int width, int height)
    {
        CrashReproHost.EnsureNativeCairo();
        using var guarded = new GuardedSurface(width, height);
        Paint(guarded.Surface);
        guarded.Surface.BlurPartial(Range, Edge, 0, 31, width, height);
        Assert.Equal(0, guarded.CorruptedGuardInts());
    }

    /// <summary>
    /// Characterisation of the GAME library (not fixable here): x2 = surface width + 1 - the exact rectangle the shipped restyle
    /// passes for a fractional width >= .5 - is NOT clamped; exactly one int lands past the pixel buffer. Callers of BlurPartial
    /// must clamp the rectangle to the surface themselves.
    /// </summary>
    [GameInstalledTheory]
    [InlineData(300, 180)]
    [InlineData(392, 103)]
    [InlineData(312, 421)]
    public void BlurPartial_OneColumnTooWide_WritesOneIntPastBuffer(int width, int height)
    {
        CrashReproHost.EnsureNativeCairo();
        using var guarded = new GuardedSurface(width, height);
        Paint(guarded.Surface);
        guarded.Surface.BlurPartial(Range, Edge, 0, 31, width + 1, height);
        Assert.Equal(1, guarded.CorruptedGuardInts());
    }

    internal static void Paint(ImageSurface surface)
    {
        using var ctx = new Context(surface);
        ctx.SetSourceRGBA(0.1, 0.2, 0.3, 1);
        ctx.Paint();
        ctx.SetSourceRGBA(0.9, 0.6, 0.2, 1);
        ctx.LineWidth = 10;
        ctx.Rectangle(5, 5, surface.Width - 10, surface.Height - 10);
        ctx.Stroke();
        surface.Flush();
    }
}

/// <summary>
/// Documents cairo-sharp (the GAME's library), not BetterUIX: calls <c>ImageSurface.BlurPartial</c> DIRECTLY with an oversized,
/// unclamped rectangle (y2 = surface height + 1, alone and with x2 = width + 1) - exactly what <c>UixBlurRect.TryClamp</c> exists
/// to prevent; BetterUIX never passes such a rectangle. cairo-sharp does not clamp: the guarded pixel buffer absorbs the native
/// overrun, but GaussianBlur's managed scratch array (<c>new int[w * h]</c>) is written a whole row past its end - managed heap
/// corruption. This test is EXPECTED TO CRASH the test host at the next GC (observed: "Internal CLR error 0x80131506" in
/// GC.Collect); a host crash or a pass both confirm the library behaviour, neither is a BetterUIX failure. Opt-in only
/// (<see cref="HostCrashReproTheoryAttribute"/>, skipped in a normal run), one class at a time:
/// <c>$env:BETTERUIX_CRASH_REPRO = '1'; .\test.ps1 -Target CairoSharpBlurPartialRowOverrunCrashTests</c>.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class CairoSharpBlurPartialRowOverrunCrashTests
{
    [HostCrashReproTheory]
    [InlineData(300, 180, 0, 1)]
    [InlineData(300, 180, 1, 1)]
    public void CairoSharp_UnclampedRowOvershoot_OverrunsBuffers_ExpectedHostCrash(int width, int height, int extraX, int extraY)
    {
        CrashReproHost.EnsureNativeCairo();
        int corrupted;
        using (var guarded = new GuardedSurface(width, height))
        {
            CrashReproBlurPartialClampTests.Paint(guarded.Surface);
            guarded.Surface.BlurPartial(9.0, 19, 0, 31, width + extraX, height + extraY);
            corrupted = guarded.CorruptedGuardInts();
        }
        CrashReproHost.ChurnHeaps(); // the managed scratch-array overrun surfaces here (observed: host dies in GC.Collect)
        Assert.True(corrupted > 0, "expected the unclamped row overshoot to write past the guarded pixel buffer");
    }
}
