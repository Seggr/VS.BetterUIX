using System;
using System.IO;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Pure rules of the animated main menu background (FEAT-0071): override file-name sanitising, source candidates, pixel budget,
/// cover fit, the codec prior frame and the per-frame draw plan.
/// </summary>
public class UixMainMenuBackgroundTests
{
    // ---------- Constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal("betteruix-backgrounds", UixMainMenuBackground.OverrideFolderName);
        Assert.Equal(4096L * 2160L, UixMainMenuBackground.MaxPixels);
        Assert.Equal(10f, UixMainMenuBackground.VanillaBackgroundZ);
    }

    [Fact]
    public void BundledRelativePaths_WebpBeforeGif_ForwardSlashes()
    {
        Assert.Equal(
            new[]
            {
                "assets/betteruix/textures/gui/backgrounds/mainmenu-animated.webp",
                "assets/betteruix/textures/gui/backgrounds/mainmenu-animated.gif",
            },
            UixMainMenuBackground.BundledRelativePaths);
        foreach (string path in UixMainMenuBackground.BundledRelativePaths)
        {
            Assert.DoesNotContain('\\', path);
            Assert.False(Path.IsPathRooted(path), path);
        }
    }

    // ---------- SanitizeFileName ----------

    [Theory]
    [InlineData("forest.gif", "forest.gif")]
    [InlineData("forest.webp", "forest.webp")]
    [InlineData("Forest Night.WEBP", "Forest Night.WEBP")]
    [InlineData("  forest.webp  ", "forest.webp")]   // trimmed
    [InlineData("my..file.gif", "my..file.gif")]     // dots inside a name are fine
    [InlineData(".hidden.gif", ".hidden.gif")]
    public void SanitizeFileName_BareName_Accepted(string raw, string expected)
    {
        Assert.Equal(expected, UixMainMenuBackground.SanitizeFileName(raw));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void SanitizeFileName_Blank_Null(string? raw)
    {
        Assert.Null(UixMainMenuBackground.SanitizeFileName(raw));
    }

    [Theory]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData(" .. ")]
    [InlineData("../forest.gif")]
    [InlineData("..\\forest.gif")]
    [InlineData("sub/forest.gif")]
    [InlineData("sub\\forest.gif")]
    [InlineData("/forest.gif")]             // rooted (unix)
    [InlineData("\\forest.gif")]            // rooted (current drive)
    [InlineData("C:\\art\\forest.gif")]     // rooted (drive)
    [InlineData("C:forest.gif")]            // drive-relative
    [InlineData("\\\\server\\share\\a.gif")] // UNC
    [InlineData("forest*.gif")]
    [InlineData("forest?.gif")]
    [InlineData("for\"est.gif")]
    [InlineData("for<est.gif")]
    [InlineData("for>est.gif")]
    [InlineData("for|est.gif")]
    [InlineData("for\u0001est.gif")]        // control character
    [InlineData("for\test.gif")]            // tab inside the name
    public void SanitizeFileName_PathLikeOrReserved_Null(string raw)
    {
        Assert.Null(UixMainMenuBackground.SanitizeFileName(raw));
    }

    // ---------- SourceCandidates ----------

    private static readonly string ConfigDir = Path.Combine("cfgroot", "ModConfig");
    private static readonly string ModDir = Path.Combine("mods", "betteruix");

    private static string Bundled(int i)
        => Path.Combine(ModDir, UixMainMenuBackground.BundledRelativePaths[i].Replace('/', Path.DirectorySeparatorChar));

    [Fact]
    public void SourceCandidates_Override_ThenBundledWebp_ThenBundledGif()
    {
        var paths = UixMainMenuBackground.SourceCandidates("forest.webp", ConfigDir, ModDir);
        Assert.Equal(
            new[] { Path.Combine(ConfigDir, "betteruix-backgrounds", "forest.webp"), Bundled(0), Bundled(1) },
            paths);
        Assert.EndsWith(".webp", paths[1]);
        Assert.EndsWith(".gif", paths[2]);
    }

    [Fact]
    public void SourceCandidates_Override_TrimmedAndOnlyCandidateWithoutModDir()
    {
        var paths = UixMainMenuBackground.SourceCandidates("  forest.gif ", ConfigDir, null);
        Assert.Equal(Path.Combine(ConfigDir, "betteruix-backgrounds", "forest.gif"), Assert.Single(paths));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("../escape.gif")]   // invalid override reads as none
    [InlineData("C:\\x.gif")]
    public void SourceCandidates_NoValidOverride_BundledInOrder(string? configured)
    {
        var paths = UixMainMenuBackground.SourceCandidates(configured, ConfigDir, ModDir);
        Assert.Equal(UixMainMenuBackground.BundledRelativePaths.Count, paths.Count);
        for (int i = 0; i < paths.Count; i++)
        {
            string expected = Path.Combine(ModDir,
                UixMainMenuBackground.BundledRelativePaths[i].Replace('/', Path.DirectorySeparatorChar));
            Assert.Equal(expected, paths[i]);
            Assert.DoesNotContain(UixMainMenuBackground.OverrideFolderName, paths[i]);
        }
        Assert.EndsWith(".webp", paths[0]);
        Assert.EndsWith(".gif", paths[1]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void SourceCandidates_Override_NoModDir_OverrideOnly(string? modDir)
    {
        var paths = UixMainMenuBackground.SourceCandidates("forest.gif", ConfigDir, modDir);
        Assert.Equal(Path.Combine(ConfigDir, "betteruix-backgrounds", "forest.gif"), Assert.Single(paths));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("../escape.gif", null)]     // invalid override and no mod folder: nothing to try
    [InlineData("sub/x.webp", "")]
    public void SourceCandidates_NoValidOverride_NoModDir_Empty(string? configured, string? modDir)
    {
        Assert.Empty(UixMainMenuBackground.SourceCandidates(configured, ConfigDir, modDir));
    }

    [Fact]
    public void SourceCandidates_NullConfigDir_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixMainMenuBackground.SourceCandidates("a.gif", null!, ModDir));
    }

    // ---------- WithinPixelBudget ----------

    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(1920, 1080, true)]
    [InlineData(3840, 2160, true)]
    [InlineData(4096, 2160, true)]      // exactly the budget
    [InlineData(8640, 1024, true)]      // same pixel count, other shape
    [InlineData(4097, 2160, false)]
    [InlineData(4096, 2161, false)]
    [InlineData(7680, 4320, false)]
    [InlineData(int.MaxValue, int.MaxValue, false)]   // no int overflow
    [InlineData(65536, 65536, false)]                 // 2^32 wraps to 0 in int maths
    [InlineData(0, 100, false)]
    [InlineData(100, 0, false)]
    [InlineData(-1, 100, false)]
    [InlineData(100, -1, false)]
    [InlineData(-100, -100, false)]
    public void WithinPixelBudget(int width, int height, bool expected)
    {
        Assert.Equal(expected, UixMainMenuBackground.WithinPixelBudget(width, height));
    }

    // ---------- CoverFit ----------

    private static void AssertRect(UixRect expected, UixRect actual)
    {
        Assert.Equal(expected.X, actual.X, 3);
        Assert.Equal(expected.Y, actual.Y, 3);
        Assert.Equal(expected.Width, actual.Width, 3);
        Assert.Equal(expected.Height, actual.Height, 3);
    }

    [Fact]
    public void CoverFit_SameAspect_FillsExactly()
    {
        AssertRect(new UixRect(0f, 0f, 1920f, 1080f), UixMainMenuBackground.CoverFit(1920f, 1080f, 1920, 1080));
        AssertRect(new UixRect(0f, 0f, 1920f, 1080f), UixMainMenuBackground.CoverFit(1920f, 1080f, 640, 360));  // upscales
        AssertRect(new UixRect(0f, 0f, 1280f, 720f), UixMainMenuBackground.CoverFit(1280f, 720f, 3840, 2160));  // downscales
    }

    [Fact]
    public void CoverFit_ImageWider_CropsSides()
    {
        // 4000x1000 into 1920x1080: k = max(0.48, 1.08) = 1.08 -> 4320x1080, x = (1920-4320)/2.
        AssertRect(new UixRect(-1200f, 0f, 4320f, 1080f), UixMainMenuBackground.CoverFit(1920f, 1080f, 4000, 1000));
    }

    [Fact]
    public void CoverFit_ImageTaller_CropsTopAndBottom()
    {
        // 1000x1000 into 1920x1080: k = 1.92 -> 1920x1920, y = (1080-1920)/2.
        AssertRect(new UixRect(0f, -420f, 1920f, 1920f), UixMainMenuBackground.CoverFit(1920f, 1080f, 1000, 1000));
    }

    [Theory]
    [InlineData(1920f, 1080f, 1920, 1080)]
    [InlineData(1920f, 1080f, 4000, 1000)]
    [InlineData(1920f, 1080f, 500, 1500)]
    [InlineData(800f, 1200f, 1920, 1080)]
    [InlineData(2560f, 1080f, 1024, 768)]
    [InlineData(1366f, 768f, 7, 3)]
    [InlineData(333.5f, 777.25f, 1001, 999)]
    public void CoverFit_CoversCentredKeepsAspect(float vw, float vh, int iw, int ih)
    {
        UixRect r = UixMainMenuBackground.CoverFit(vw, vh, iw, ih);
        const float eps = 0.01f;
        Assert.True(r.X <= eps && r.Y <= eps, $"{r}");
        Assert.True(r.Right >= vw - eps && r.Bottom >= vh - eps, $"{r}");
        Assert.Equal(vw / 2f, r.CenterX, 2);
        Assert.Equal(vh / 2f, r.CenterY, 2);
        Assert.Equal((double)iw / ih, (double)r.Width / r.Height, 3);
        // Minimal cover: one dimension matches the view exactly.
        Assert.True(Math.Abs(r.Width - vw) < eps || Math.Abs(r.Height - vh) < eps, $"{r}");
    }

    [Theory]
    [InlineData(1920f, 1080f, 0, 1080)]
    [InlineData(1920f, 1080f, 1920, 0)]
    [InlineData(1920f, 1080f, -5, 100)]
    public void CoverFit_DegenerateImage_WholeView(float vw, float vh, int iw, int ih)
    {
        Assert.Equal(new UixRect(0f, 0f, vw, vh), UixMainMenuBackground.CoverFit(vw, vh, iw, ih));
    }

    [Theory]
    [InlineData(0f, 1080f, 0f, 1080f)]
    [InlineData(1920f, 0f, 1920f, 0f)]
    [InlineData(-10f, 1080f, 0f, 1080f)]    // negative view clamped to 0
    [InlineData(-10f, -10f, 0f, 0f)]
    public void CoverFit_DegenerateView_ClampedView(float vw, float vh, float ew, float eh)
    {
        Assert.Equal(new UixRect(0f, 0f, ew, eh), UixMainMenuBackground.CoverFit(vw, vh, 1920, 1080));
    }

    // ---------- PriorFrameFor ----------

    [Theory]
    [InlineData(5, -1, 4, false, -1)]   // independent frame
    [InlineData(5, 3, -1, false, -1)]   // nothing decoded yet
    [InlineData(5, 3, 3, false, 3)]     // buffer holds the required frame
    [InlineData(5, 3, 4, false, 4)]     // buffer holds a later frame before this one
    [InlineData(5, 4, 4, false, 4)]
    [InlineData(5, 3, 2, false, -1)]    // buffer older than the required frame
    [InlineData(5, 3, 5, false, -1)]    // buffer already this frame
    [InlineData(5, 3, 6, false, -1)]    // buffer ahead (after a wrap)
    [InlineData(5, 3, 4, true, -1)]     // restore-previous frame: Skia refuses it as prior
    [InlineData(5, 3, 3, true, -1)]
    [InlineData(1, 0, 0, false, 0)]
    [InlineData(0, -1, -1, false, -1)]
    public void PriorFrameFor(int frame, int required, int buffer, bool restoresPrevious, int expected)
    {
        Assert.Equal(expected, UixMainMenuBackground.PriorFrameFor(frame, required, buffer, restoresPrevious));
    }

    // ---------- Plan ----------

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Plan_NotShowing_AllVanilla(bool motion, bool particles)
    {
        Assert.Equal(new UixMainMenuBackgroundFrame(UixMainMenuBackgroundDraw.Vanilla, SuppressParticles: false),
            UixMainMenuBackground.Plan(animationShowing: false, motion, particles));
    }

    [Theory]
    [InlineData(true, true, UixMainMenuBackgroundDraw.VanillaMotion, false)]
    [InlineData(true, false, UixMainMenuBackgroundDraw.VanillaMotion, true)]
    [InlineData(false, true, UixMainMenuBackgroundDraw.StaticCover, false)]
    [InlineData(false, false, UixMainMenuBackgroundDraw.StaticCover, true)]   // the defaults
    public void Plan_Showing(bool motion, bool particles, UixMainMenuBackgroundDraw draw, bool suppress)
    {
        UixMainMenuBackgroundFrame plan = UixMainMenuBackground.Plan(animationShowing: true, motion, particles);
        Assert.Equal(draw, plan.Draw);
        Assert.Equal(suppress, plan.SuppressParticles);
    }
}
