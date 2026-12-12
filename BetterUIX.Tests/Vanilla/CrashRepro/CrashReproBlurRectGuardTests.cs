using System.Collections.Generic;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla.CrashRepro;

/// <summary>
/// Suspect B, deterministic half: the SHIPPED restyled dialog background (<c>LegacyDialogBackgroundPatch.ComposePrefix</c>) blurs
/// its shade with <c>ImageSurface.BlurPartial(range, edge, x1, y1, x2, y2)</c>, passing x2 = <c>RoundHalfUp(bgDrawX + OuterWidth) - x</c>
/// while the static surface is only <c>(int)OuterWidth</c> wide (vanilla passes <c>(int)Bounds.OuterWidth</c>). cairo-sharp's
/// GaussianBlur indexes the pixels as <c>row * width + column</c> with no clamping, so x2 = width + 1 writes one int past the
/// surface buffer (native heap) on the last row. Here the surface lives on a buffer with a sentinel guard zone, so the
/// out-of-bounds write is DETECTED instead of corrupting the heap. A failing test = the overrun reproduces.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class CrashReproBlurRectGuardTests
{
    /// <summary>GUI scales 0.75 .. 2.0 in 1/8 steps (the quern's and firepit's whole-unit widths only go fractional off the quarters).</summary>
    public static IEnumerable<object[]> Scales()
    {
        foreach (float scale in new[] { 0.75f, 0.875f, 1.0f, 1.125f, 1.25f, 1.375f, 1.5f, 1.625f, 1.75f, 1.875f, 2.0f })
        {
            yield return new object[] { scale };
        }
    }

    public static IEnumerable<object[]> FractionalSizes()
    {
        foreach (float scale in new[] { 1.0f, 1.25f, 1.5f, 1.75f })
        {
            foreach (double fraction in new[] { 0.0, 0.3, 0.5, 0.7 })
            {
                yield return new object[] { scale, 300.0 + fraction, 180.0 };
            }
        }
    }

    /// <summary>Synthetic composer sizes: width 300.0 / .3 / .5 / .7 device px at each GUI scale.</summary>
    [GameInstalledTheory]
    [MemberData(nameof(FractionalSizes))]
    public void ShippedRestyle_FractionalWidth_StaysInsideSurface(float scale, double outerWidth, double outerHeight)
    {
        CrashReproHost.EnsureNativeCairo();
        var game = new FakeGame(realComposerManager: true);
        using var session = new ModSession(game, scale);
        DialogBackgroundCase c = VanillaDialogBackgrounds.Sized(game, outerWidth, outerHeight, withTitleBar: true);
        AssertNoOverrun(session, c);
    }

    [GameInstalledTheory]
    [MemberData(nameof(Scales))]
    public void ShippedRestyle_Quern_StaysInsideSurface(float scale)
    {
        CrashReproHost.EnsureNativeCairo();
        var game = new FakeGame(realComposerManager: true);
        using var session = new ModSession(game, scale);
        AssertNoOverrun(session, VanillaDialogBackgrounds.Quern(game));
    }

    [GameInstalledTheory]
    [MemberData(nameof(Scales))]
    public void ShippedRestyle_FirepitWithoutPot_StaysInsideSurface(float scale)
    {
        CrashReproHost.EnsureNativeCairo();
        var game = new FakeGame(realComposerManager: true);
        using var session = new ModSession(game, scale);
        AssertNoOverrun(session, VanillaDialogBackgrounds.Firepit(game, haveCookingContainer: false));
    }

    [GameInstalledTheory]
    [MemberData(nameof(Scales))]
    public void ShippedRestyle_FirepitWithPot_StaysInsideSurface(float scale)
    {
        CrashReproHost.EnsureNativeCairo();
        var game = new FakeGame(realComposerManager: true);
        using var session = new ModSession(game, scale);
        AssertNoOverrun(session, VanillaDialogBackgrounds.Firepit(game, haveCookingContainer: true));
    }

    /// <summary>Prospecting Pick mode names measured with the real CairoFont (the test host's fallback face, not the game's).</summary>
    [GameInstalledTheory]
    [MemberData(nameof(Scales))]
    public void ShippedRestyle_ProspectingPickToolMode_MeasuredNames_StaysInsideSurface(float scale)
    {
        CrashReproHost.EnsureNativeCairo();
        var game = new FakeGame(realComposerManager: true);
        using var session = new ModSession(game, scale);
        AssertNoOverrun(session, VanillaDialogBackgrounds.ToolMode(game, VanillaDialogBackgrounds.ProspectingPickModes));
    }

    public static IEnumerable<object[]> ToolModeTextWidths()
    {
        // The in-game face differs from the test host's, so sweep the measured text width's fraction instead.
        foreach (float scale in new[] { 1.0f, 1.25f, 1.5f, 1.75f })
        {
            foreach (double fraction in new[] { 0.0, 0.25, 0.5, 0.75 })
            {
                yield return new object[] { scale, 371.0 + fraction };
            }
        }
    }

    /// <summary>Tool mode width = textWidth / GUIScale + 1 (text-derived, so fractional): swept over text widths x.0 / .25 / .5 / .75.</summary>
    [GameInstalledTheory]
    [MemberData(nameof(ToolModeTextWidths))]
    public void ShippedRestyle_ToolMode_TextDerivedWidth_StaysInsideSurface(float scale, double textWidth)
    {
        CrashReproHost.EnsureNativeCairo();
        var game = new FakeGame(realComposerManager: true);
        using var session = new ModSession(game, scale);
        string[] names = VanillaDialogBackgrounds.ProspectingPickModes;
        AssertNoOverrun(session, VanillaDialogBackgrounds.ToolMode(game, names, new[] { textWidth, textWidth * 0.8 }));
    }

    private static void AssertNoOverrun(ModSession session, DialogBackgroundCase c)
    {
        (int w, int h) = c.SurfaceSize;
        string rect = VanillaDialogBackgrounds.DescribeShippedBlurRect(c, (w, h));
        using var guarded = new GuardedSurface(w, h);
        VanillaDialogBackgrounds.RunShippedRestyle(session, c, guarded.Surface);
        int corrupted = guarded.CorruptedGuardInts();
        // A Cairo-allocated buffer of 4*w*h bytes has no heap slack on x64 when w*h % 4 == 2 (see CrashReproBlurRealSurfaceTests):
        // there the overrun hits the next heap block's header.
        string heap = (long)w * h % 4 == 2 ? " NO HEAP SLACK (w*h % 4 == 2): heap-corrupting in a real surface." : " (heap slack absorbs it)";
        Assert.True(corrupted == 0, $"OUT-OF-BOUNDS WRITE: {corrupted} int(s) written past the {w}x{h} surface buffer.{heap} {rect}");
    }
}
