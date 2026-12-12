using System;
using System.Collections.Generic;
using Cairo;
using Xunit;

namespace BetterUIX.Tests.Vanilla.CrashRepro;

/// <summary>
/// Suspect B, host-crash half: the SHIPPED restyled dialog background drawn on a REAL Cairo-allocated surface
/// (<c>new ImageSurface(Format.Argb32, w, h)</c>, the pixel buffer malloc'd by libcairo exactly like GuiComposer.Compose's static
/// surface), with fractional composer widths whose blur rectangle is one column too wide. The one-int native overrun only hurts
/// when the allocation has no slack (see <see cref="Cases"/>: the write then lands on the next heap block's header), and the
/// Windows heap only notices when it next validates that block - so each case
/// surrounds the target with same-size neighbour surfaces, frees them in a scrambled order and churns the heaps (Cairo + managed
/// allocations, full blocking GCs, finalizers). A dead test host (e.g. 0xC0000374 STATUS_HEAP_CORRUPTION, no managed exception)
/// is the reproduction; a pass means the overrun stayed silent in this process (see <see cref="CrashReproBlurRectGuardTests"/>
/// for the deterministic proof that it happens). Run alone: <c>.\test.ps1 -Target CrashReproBlurRealSurfaceTests</c>.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class CrashReproBlurRealSurfaceTests
{
    public static IEnumerable<object[]> Cases()
    {
        // scale, composer width, height (device px), all with a width fraction >= .5 (blur rect one column too wide).
        // Buffer = 4 * w * h bytes. x64 NT heap: a block's usable size runs 8 bytes into the next block's header, so a request
        // of 16k + 8 bytes (w * h % 4 == 2) has NO slack and the 4-byte overrun hits the next header's encoded size / flags.
        yield return new object[] { 1.0f, 302.5, 181.0 };   // 302x181 (w*h % 4 == 2, ~216 KB back-end block)
        yield return new object[] { 1.0f, 130.5, 91.0 };    // 130x91  (w*h % 4 == 2, ~46 KB)
        yield return new object[] { 1.0f, 46.5, 81.0 };     // 46x81   (w*h % 4 == 2, ~15 KB LFH block)
        // The real dialogs from CrashReproBlurRectGuardTests (w*h % 4 == 0 or odd: slack after the buffer).
        yield return new object[] { 1.0f, 392.5, 103.0 };   // Prospecting Pick tool mode @1 (text width 372.5): 392x103
        yield return new object[] { 1.5f, 402.75, 154.5 };  // tool mode @1.5: 402x154
        yield return new object[] { 1.25f, 312.5, 421.25 }; // firepit @1.25: 312x421 (~513 KB)
    }

    [HostCrashReproTheory]
    [MemberData(nameof(Cases))]
    public void ShippedRestyle_RealCairoSurface_HostSurvives(float scale, double outerWidth, double outerHeight)
        => DrawManyOnRealSurfaces(scale, outerWidth, outerHeight);

    /// <summary>
    /// 25 rounds of: 3 neighbour surfaces, the target surface, 3 more neighbours (all w x h, Cairo-allocated), the SHIPPED
    /// restyled background drawn on the target, all freed in a scrambled order, then a heap churn.
    /// </summary>
    internal static void DrawManyOnRealSurfaces(float scale, double outerWidth, double outerHeight)
    {
        CrashReproHost.EnsureNativeCairo();
        for (int round = 0; round < 25; round++)
        {
            var game = new FakeGame(realComposerManager: true);
            using (var session = new ModSession(game, scale))
            {
                DialogBackgroundCase c = VanillaDialogBackgrounds.Sized(game, outerWidth, outerHeight, withTitleBar: true);
                (int w, int h) = c.SurfaceSize;
                if (round == 0)
                {
                    Console.Error.WriteLine("[crash-repro] real surface: " + VanillaDialogBackgrounds.DescribeShippedBlurRect(c, (w, h)));
                }
                var neighbours = new List<ImageSurface>();
                for (int i = 0; i < 3; i++)
                {
                    neighbours.Add(new ImageSurface(Format.Argb32, w, h));
                }
                var target = new ImageSurface(Format.Argb32, w, h);
                for (int i = 0; i < 3; i++)
                {
                    neighbours.Add(new ImageSurface(Format.Argb32, w, h));
                }
                VanillaDialogBackgrounds.RunShippedRestyle(session, c, target);
                // Free in a scrambled order so the heap coalesces / validates the block after the target's pixels.
                neighbours[4].Dispose();
                target.Dispose();
                neighbours[3].Dispose();
                neighbours[0].Dispose();
                neighbours[5].Dispose();
                neighbours[1].Dispose();
                neighbours[2].Dispose();
            }
            CrashReproHost.ChurnHeaps(rounds: 12);
        }
        CrashReproHost.ChurnHeaps();
    }
}

/// <summary>
/// Control for <see cref="CrashReproBlurRealSurfaceTests"/>: the identical procedure (same sizes, same shipped restyle, same
/// neighbours and churn) with WHOLE-pixel composer widths, where the shipped blur rectangle equals vanilla's and stays inside the
/// surface. Must pass; if it also kills the host, the harness - not the overshoot - is to blame. Opt-in like the crash class:
/// <c>$env:BETTERUIX_CRASH_REPRO = '1'; .\test.ps1 -Target CrashReproBlurRealSurfaceControlTests</c>.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class CrashReproBlurRealSurfaceControlTests
{
    [HostCrashReproTheory]
    [InlineData(1.0f, 302.0, 181.0)]
    [InlineData(1.0f, 130.0, 91.0)]
    [InlineData(1.0f, 46.0, 81.0)]
    [InlineData(1.0f, 392.0, 103.0)]
    public void ShippedRestyle_WholePixelWidth_RealCairoSurface_HostSurvives(float scale, double outerWidth, double outerHeight)
        => CrashReproBlurRealSurfaceTests.DrawManyOnRealSurfaces(scale, outerWidth, outerHeight);
}
