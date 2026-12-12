using BetterUIX.Controls.Rendering;
using BetterUIX.Tests.Vanilla;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Cairo;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Rendering;

/// <summary>
/// <see cref="UixBlurRect"/> against the real cairo-sharp blur on a guarded pixel buffer (<see cref="GuardedSurface"/>: an
/// out-of-bounds write lands in a sentinel zone and is counted instead of corrupting the heap). Every rectangle / surface the
/// guard ACCEPTS must stay inside; the shipped dialog background prefix (<c>LegacyDialogBackgroundPatch.ComposePrefix</c>) must
/// skip the blur where the region below the title bar is smaller than the kernel (62 x 33: two rows) and never overrun.
/// Only accepted rectangles are blurred here - a refused one would overrun GaussianBlur's managed scratch array too and can
/// kill the test host (see <see cref="CairoSharpBlurPartialRowOverrunCrashTests"/>).
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixBlurRectSurfaceTests
{
    private const double Range = 9.0; // GuiElement.scaled(9) at GUI scale 1
    private const int Edge = 19;      // (int)(2 * range + 1), as the shipped prefix passes it

    /// <summary>The reported tiny dialog: 62 x 33 with a 31 px title bar leaves 2 rows to blur - vanilla's own call overruns here.</summary>
    [GameInstalledFact]
    public void ShippedRestyle_TinyDialog62x33WithTitleBar_SkipsBlurAndStaysInside()
    {
        AssertShippedRestyle(62.0, 33.0, expectBlur: false);
    }

    /// <summary>
    /// Around the kernel boundary at GUI scale 1 (title bar 31 px, kernel 19): 49 px tall = 18 rows (skipped), 50 = 19 rows
    /// (blurred). Widths .5 make the prefix's x2 one past the (int)OuterWidth surface - the original crash - which must be clamped.
    /// </summary>
    [GameInstalledTheory]
    [InlineData(62.0, 33.0, false)]
    [InlineData(62.5, 33.0, false)]
    [InlineData(62.0, 40.0, false)]
    [InlineData(62.0, 49.0, false)]
    [InlineData(62.0, 50.0, true)]
    [InlineData(62.5, 50.0, true)]
    [InlineData(62.5, 64.0, true)]
    [InlineData(300.5, 180.0, true)]
    public void ShippedRestyle_SmallDialogWithTitleBar_BlursOnlyWhenTheRegionFitsTheKernel(double outerWidth, double outerHeight, bool expectBlur)
    {
        AssertShippedRestyle(outerWidth, outerHeight, expectBlur);
    }

    /// <summary>Every surface <see cref="UixBlurRect.CanBlurFull"/> accepts - down to 2 x 2, where cairo-sharp's clamped range
    /// gives radius-0 boxes - is blurred by <c>BlurFull</c> without a write past the buffer.</summary>
    [GameInstalledTheory]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    [InlineData(6, 6)]
    [InlineData(2, 40)]
    [InlineData(62, 33)]
    [InlineData(300, 180)]
    public void BlurFull_OnSurfaceCanBlurFullAccepts_StaysInside(int width, int height)
    {
        CrashReproHost.EnsureNativeCairo();
        Assert.True(UixBlurRect.CanBlurFull(width, height, Range));
        using var guarded = new GuardedSurface(width, height);
        Paint(guarded.Surface);
        guarded.Surface.BlurFull(Range);
        Assert.Equal(0, guarded.CorruptedGuardInts());
    }

    /// <summary>
    /// Oversized / off-surface rectangles (the x2 = width + 1 crash, a row overshoot, negative corners) clamped by
    /// <see cref="UixBlurRect.TryClamp"/>, and the smallest accepted rectangle (19 x 19) jammed into the bottom-right corner, all
    /// blur inside the buffer.
    /// </summary>
    [GameInstalledTheory]
    [InlineData(300, 180, 0, 31, 301, 180)]
    [InlineData(300, 180, 0, 31, 301, 181)]
    [InlineData(300, 180, 0, 31, 300, 260)]
    [InlineData(300, 180, -10, -10, 310, 190)]
    [InlineData(392, 103, 0, 31, 393, 103)]
    [InlineData(300, 180, 281, 161, 300, 180)]
    [InlineData(62, 50, 0, 31, 63, 50)]
    [InlineData(19, 19, 0, 0, 20, 20)]
    public void BlurPartial_TryClampedRect_StaysInside(int width, int height, int x1, int y1, int x2, int y2)
    {
        CrashReproHost.EnsureNativeCairo();
        Assert.True(UixBlurRect.TryClamp(width, height, Range, x1, y1, x2, y2, out UixBlurRect rect));
        using var guarded = new GuardedSurface(width, height);
        Paint(guarded.Surface);
        guarded.Surface.BlurPartial(Range, Edge, rect.X1, rect.Y1, rect.X2, rect.Y2);
        Assert.Equal(0, guarded.CorruptedGuardInts());
    }

    private static void AssertShippedRestyle(double outerWidth, double outerHeight, bool expectBlur)
    {
        CrashReproHost.EnsureNativeCairo();
        var game = new FakeGame(realComposerManager: true);
        using var session = new ModSession(game, 1.0f);
        DialogBackgroundCase c = VanillaDialogBackgrounds.Sized(game, outerWidth, outerHeight, withTitleBar: true);
        (int w, int h) = c.SurfaceSize; // also marks the composer bounds as the drawing surface, like Compose

        // The blur rectangle the prefix computes (LegacyStaticRestylePatch.cs, ComposePrefix): does the guard let it through?
        ElementBounds b = c.Background.Bounds;
        b.CalcWorldBounds();
        double x = UixPixel.RoundHalfUp(b.bgDrawX);
        double y = UixPixel.RoundHalfUp(b.bgDrawY + GuiElement.scaled(GuiStyle.TitleBarHeight));
        double x2 = UixPixel.RoundHalfUp(b.bgDrawX + b.OuterWidth) - x;
        bool blurs = UixBlurRect.TryClamp(w, h, GuiElement.scaled(9.0), (int)x, (int)y, (int)x2, (int)b.OuterHeight, out _);
        string rect = VanillaDialogBackgrounds.DescribeShippedBlurRect(c, (w, h));
        Assert.True(blurs == expectBlur, $"expected the blur to be {(expectBlur ? "run" : "skipped")}: {rect}");

        using var guarded = new GuardedSurface(w, h);
        VanillaDialogBackgrounds.RunShippedRestyle(session, c, guarded.Surface);
        int corrupted = guarded.CorruptedGuardInts();
        Assert.True(corrupted == 0, $"OUT-OF-BOUNDS WRITE: {corrupted} int(s) past the {w}x{h} surface buffer. {rect}");
    }

    private static void Paint(ImageSurface surface)
    {
        using var ctx = new Context(surface);
        ctx.SetSourceRGBA(0.1, 0.2, 0.3, 1);
        ctx.Paint();
        ctx.SetSourceRGBA(0.9, 0.6, 0.2, 1);
        ctx.LineWidth = 1;
        ctx.Rectangle(0.5, 0.5, surface.Width - 1, surface.Height - 1);
        ctx.Stroke();
        surface.Flush();
    }
}
