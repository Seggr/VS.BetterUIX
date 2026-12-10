using System;
using System.Collections.Generic;
using System.IO;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Pure rules of the main menu's animated background (<see cref="UixVanillaUiConfig.AnimatedMainMenuBackground"/>, user decision
/// 2026-12-09): which file to play, how it fills the window, how big it may be, and which earlier frame a sequential decoder can hand
/// the codec. The mod side (<c>BetterUIX/Vanilla/MainMenu/MainMenuBackgroundFeature</c>) decodes with SkiaSharp and draws; nothing
/// here touches Skia, GL or the game.
/// </summary>
public static class UixMainMenuBackground
{
    /// <summary>The override folder inside <c>ModConfig</c> (<see cref="UixVanillaUiConfig.MainMenuBackgroundFile"/> names a file in it).</summary>
    public const string OverrideFolderName = "betteruix-backgrounds";

    /// <summary>
    /// The bundled default, relative to the mod folder, tried in this order (the first that exists plays). No art ships yet: when
    /// none exists and no override is configured, the menu keeps vanilla's background.
    /// </summary>
    public static IReadOnlyList<string> BundledRelativePaths { get; } = new[]
    {
        "assets/betteruix/textures/gui/backgrounds/mainmenu-animated.webp",
        "assets/betteruix/textures/gui/backgrounds/mainmenu-animated.gif",
    };

    /// <summary>
    /// Largest canvas (width x height pixels) that is played: 4096 x 2160 (DCI 4K). One decode buffer and one GL texture of 4 bytes
    /// per pixel each (about 35 MB apiece at this size); a larger file is refused (logged) and the menu keeps vanilla's background.
    /// </summary>
    public const long MaxPixels = 4096L * 2160L;

    /// <summary>Vanilla's background draw depth (<c>GuiCompositeMainMenuLeft.Render</c> draws <c>bgtex</c> at z 10).</summary>
    public const float VanillaBackgroundZ = 10f;

    private const string ForbiddenFileNameChars = "/\\:*?\"<>|";

    /// <summary>
    /// A configured override name as a plain file name inside <see cref="OverrideFolderName"/>: trimmed; null when blank or when it
    /// is not a bare file name (path separators, a drive colon, wildcard / reserved characters, control characters, "." or "..").
    /// </summary>
    public static string? SanitizeFileName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }
        string trimmed = name.Trim();
        if (trimmed is "." or "..")
        {
            return null;
        }
        foreach (char c in trimmed)
        {
            if (c < ' ' || ForbiddenFileNameChars.IndexOf(c) >= 0)
            {
                return null;
            }
        }
        return trimmed;
    }

    /// <summary>
    /// The files to try, in order (user decision 2026-12-09): first the configured override (<paramref name="configuredFileName"/>,
    /// sanitised; skipped when blank or not a bare file name) as <c>&lt;modConfigDir&gt;/betteruix-backgrounds/&lt;name&gt;</c>, then
    /// the <see cref="BundledRelativePaths"/> under <paramref name="modDir"/> (left out when the mod folder is unknown). The host plays
    /// the first candidate that exists and decodes; a missing or undecodable override falls back to the bundled default (with one
    /// warning naming the override), and when no candidate plays the menu keeps vanilla's background. Empty when there is neither.
    /// </summary>
    public static IReadOnlyList<string> SourceCandidates(string? configuredFileName, string modConfigDir, string? modDir)
    {
        ArgumentNullException.ThrowIfNull(modConfigDir);
        var paths = new List<string>(BundledRelativePaths.Count + 1);
        string? name = SanitizeFileName(configuredFileName);
        if (name is not null)
        {
            paths.Add(Path.Combine(modConfigDir, OverrideFolderName, name));
        }
        if (!string.IsNullOrEmpty(modDir))
        {
            foreach (string relative in BundledRelativePaths)
            {
                paths.Add(Path.Combine(modDir, relative.Replace('/', Path.DirectorySeparatorChar)));
            }
        }
        return paths;
    }

    /// <summary>True when a <paramref name="width"/> x <paramref name="height"/> canvas may be played (positive, at most <see cref="MaxPixels"/>).</summary>
    public static bool WithinPixelBudget(int width, int height)
        => width > 0 && height > 0 && (long)width * height <= MaxPixels;

    /// <summary>
    /// The image scaled uniformly to COVER the <paramref name="viewWidth"/> x <paramref name="viewHeight"/> window and centred (the
    /// overflow is cropped equally on both sides; user decision 2026-12-09: the background fills the screen, unlike user art in UI
    /// slots, which is contained). Degenerate input gives the whole view.
    /// </summary>
    public static UixRect CoverFit(float viewWidth, float viewHeight, int imageWidth, int imageHeight)
    {
        float vw = Math.Max(0f, viewWidth);
        float vh = Math.Max(0f, viewHeight);
        if (imageWidth <= 0 || imageHeight <= 0 || vw <= 0f || vh <= 0f)
        {
            return new UixRect(0f, 0f, vw, vh);
        }
        float k = Math.Max(vw / imageWidth, vh / imageHeight);
        float w = imageWidth * k;
        float h = imageHeight * k;
        return new UixRect((vw - w) / 2f, (vh - h) / 2f, w, h);
    }

    /// <summary>
    /// The prior frame to pass to the codec (<c>SKCodecOptions.PriorFrame</c>) when frames are decoded in order into ONE kept buffer
    /// that holds <paramref name="bufferFrame"/> (-1: nothing decoded yet). Returns the buffer's frame when the codec may build on it
    /// (the new frame depends on an earlier one, the buffer holds that one or a later one before <paramref name="frameIndex"/>, and the
    /// buffer's frame is not disposed with "restore previous", which Skia refuses as a prior frame), else -1 (the frame is independent,
    /// or the codec decodes the frames it needs into the buffer itself; Skia clears the buffer for an independent frame).
    /// </summary>
    /// <param name="frameIndex">The frame about to be decoded.</param>
    /// <param name="requiredFrame">Its <c>SKCodecFrameInfo.RequiredFrame</c> (-1 = independent).</param>
    /// <param name="bufferFrame">The frame the buffer holds now.</param>
    /// <param name="bufferFrameRestoresPrevious">True when the buffer's frame has the "restore previous" disposal method.</param>
    public static int PriorFrameFor(int frameIndex, int requiredFrame, int bufferFrame, bool bufferFrameRestoresPrevious)
    {
        if (requiredFrame < 0 || bufferFrame < 0 || bufferFrame >= frameIndex || bufferFrame < requiredFrame || bufferFrameRestoresPrevious)
        {
            return -1;
        }
        return bufferFrame;
    }

    /// <summary>
    /// What the vanilla background does this frame. <paramref name="animationShowing"/> false (no file, decode failed, feature off):
    /// everything vanilla. Otherwise vanilla's pan / zoom / parallax only with <paramref name="motion"/> (else the animation is drawn
    /// static, cover-fit, and vanilla draws a transparent stand-in), and vanilla's particles only with <paramref name="particles"/>.
    /// </summary>
    public static UixMainMenuBackgroundFrame Plan(bool animationShowing, bool motion, bool particles)
        => !animationShowing
            ? new UixMainMenuBackgroundFrame(UixMainMenuBackgroundDraw.Vanilla, SuppressParticles: false)
            : new UixMainMenuBackgroundFrame(motion ? UixMainMenuBackgroundDraw.VanillaMotion : UixMainMenuBackgroundDraw.StaticCover,
                SuppressParticles: !particles);
}

/// <summary>Who draws the main menu background (see <see cref="UixMainMenuBackground.Plan"/>).</summary>
public enum UixMainMenuBackgroundDraw
{
    /// <summary>Vanilla's own image (no animation).</summary>
    Vanilla,

    /// <summary>The animation's current frame handed to vanilla as its background texture: vanilla's pan, zoom and parallax apply.</summary>
    VanillaMotion,

    /// <summary>The animation's current frame drawn by BetterUIX full-window, cover-fit, centred and still; vanilla draws nothing visible.</summary>
    StaticCover,
}

/// <summary>One frame's background plan.</summary>
/// <param name="Draw">Who draws the image.</param>
/// <param name="SuppressParticles">True when vanilla's floating particles are skipped.</param>
public readonly record struct UixMainMenuBackgroundFrame(UixMainMenuBackgroundDraw Draw, bool SuppressParticles);
