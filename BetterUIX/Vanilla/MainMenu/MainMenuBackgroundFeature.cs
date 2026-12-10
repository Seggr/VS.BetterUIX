using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// The animated main menu background (<see cref="UixVanillaUiConfig.AnimatedMainMenuBackground"/>, user decision 2026-12-09).
/// Vanilla (VintagestoryLib 1.22.7, decompiled): <c>GuiCompositeMainMenuLeft.Compose</c> loads one still image into the private
/// <c>LoadedTexture bgtex</c> (a mod's <c>Backgrounds</c>, else <c>textures/gui/backgrounds/mainmenu1-6.png</c> by week, xmas /
/// halloween by date); the protected <c>Render(float dt, long ellapsedMs, bool mainMenuVisible, bool onlyBackground)</c> (called by
/// <c>ScreenManager.Render</c> through <c>RenderBg</c> for every screen with <c>RenderBg</c>) draws it cover-fit with a slow pan /
/// zoom and mouse parallax (<c>curdx</c> / <c>curdy</c>, eased in over the first minute from <c>renderStartMs</c>) at z 10, then
/// <c>spawnParticles</c> + <c>ParticleRenderer2D particleSystem.Render</c> (floating specks, same parallax), then the title logo.
/// <para>
/// Patches (each in <see cref="Apply"/>, all or nothing): a PREFIX + FINALIZER on <c>Render</c>: the prefix lazily opens the file
/// (<see cref="MainMenuBackgroundPlayer"/>), advances it, then either hands vanilla the animation's texture as <c>bgtex</c>
/// (<see cref="UixVanillaUiConfig.MainMenuBackgroundMotion"/> on: vanilla's motion applies) or draws the frame itself, full-window,
/// cover-fit, centred and still (<see cref="UixMainMenuBackground.CoverFit"/>, at vanilla's z) and hands vanilla a transparent stand-in
/// with the animation's size; the finalizer puts vanilla's texture back (also when vanilla threw). PREFIXES on
/// <c>spawnParticles</c> and <c>ParticleRenderer2D.Render</c> skip vanilla's particles while the menu background renders with the
/// animation showing and <see cref="UixVanillaUiConfig.MainMenuBackgroundParticles"/> off. A POSTFIX on
/// <c>GuiCompositeMainMenuLeft.Dispose</c> (vanilla's <c>initMainMenu</c> on every full rebuild, and quitting) disposes the player
/// and its texture; the next menu opens the file again.
/// </para>
/// <para>
/// Fallback (user decision 2026-12-09): the candidates play in order, the first that exists and decodes wins: a configured override
/// that is missing or cannot be decoded warns once (naming it) and falls back to the bundled default; when nothing plays (no art
/// ships yet, or every file failed) the menu keeps vanilla's background (one notification). A decode failure while playing logs once
/// and leaves vanilla's background for that menu. Retried at the next full menu rebuild; each message is logged once per
/// activation. Leaving the menu for a world (<see cref="OnSessionStarting"/>) freezes the animation: the decoder thread, codec and
/// buffer are freed, the last frame stays for the loading screens until the menu is rebuilt. The source: the file named by
/// <see cref="UixVanillaUiConfig.MainMenuBackgroundFile"/> in <c>ModConfig/betteruix-backgrounds/</c>, then the bundled default
/// next to the mod dll (<see cref="UixMainMenuBackground.SourceCandidates"/>).
/// </para>
/// </summary>
internal static class MainMenuBackgroundFeature
{
    public const string Name = "main menu animated background";

    private static AccessTools.FieldRef<GuiCompositeMainMenuLeft, ScreenManager>? screenManagerRef;
    private static AccessTools.FieldRef<GuiCompositeMainMenuLeft, LoadedTexture>? bgtexRef;

    private static MainMenuBackgroundPlayer? player;
    private static bool loadAttempted;
    private static LoadedTexture? blank;
    private static bool failed;
    private static readonly HashSet<string> loggedProblems = new(StringComparer.Ordinal);

    /// <summary>True only between the Render prefix and finalizer when vanilla's particles are to be skipped this frame.</summary>
    private static bool suppressParticles;

    private static bool motion;
    private static bool particles;
    private static string fileName = "";

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Reset();
        Type left = typeof(GuiCompositeMainMenuLeft);
        MethodInfo? render = AccessTools.DeclaredMethod(left, "Render", new[] { typeof(float), typeof(long), typeof(bool), typeof(bool) });
        MethodInfo? spawn = AccessTools.DeclaredMethod(left, "spawnParticles", new[] { typeof(float) });
        MethodInfo? dispose = AccessTools.DeclaredMethod(left, nameof(GuiCompositeMainMenuLeft.Dispose), Type.EmptyTypes);
        MethodInfo? particleRender = AccessTools.DeclaredMethod(typeof(ParticleRenderer2D), nameof(ParticleRenderer2D.Render), new[] { typeof(float) });
        FieldInfo? sm = AccessTools.Field(left, "screenManager");
        FieldInfo? bg = AccessTools.Field(left, "bgtex");
        string? missing = render is null ? "GuiCompositeMainMenuLeft.Render(float, long, bool, bool)"
            : spawn is null ? "GuiCompositeMainMenuLeft.spawnParticles(float)"
            : dispose is null ? "GuiCompositeMainMenuLeft.Dispose()"
            : particleRender is null ? "ParticleRenderer2D.Render(float)"
            : sm?.FieldType != typeof(ScreenManager) ? "GuiCompositeMainMenuLeft.screenManager"
            : bg?.FieldType != typeof(LoadedTexture) ? "GuiCompositeMainMenuLeft.bgtex"
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping vanilla's menu background.", Name, missing);
            return null;
        }

        UixVanillaUiConfig config = MainMenuHost.Config;
        motion = config.MainMenuBackgroundMotion;
        particles = config.MainMenuBackgroundParticles;
        fileName = config.MainMenuBackgroundFile ?? "";
        screenManagerRef = AccessTools.FieldRefAccess<GuiCompositeMainMenuLeft, ScreenManager>(sm!);
        bgtexRef = AccessTools.FieldRefAccess<GuiCompositeMainMenuLeft, LoadedTexture>(bg!);
        EnsureOverrideFolder(logger);

        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(render, prefix: new HarmonyMethod(typeof(MainMenuBackgroundFeature), nameof(RenderPrefix)),
                finalizer: new HarmonyMethod(typeof(MainMenuBackgroundFeature), nameof(RenderFinalizer)));
            patched.Add(render!);
            harmony.Patch(dispose, postfix: new HarmonyMethod(typeof(MainMenuBackgroundFeature), nameof(DisposePostfix)));
            patched.Add(dispose!);
            if (!particles)
            {
                harmony.Patch(spawn, prefix: new HarmonyMethod(typeof(MainMenuBackgroundFeature), nameof(ParticlesPrefix)));
                patched.Add(spawn!);
                harmony.Patch(particleRender, prefix: new HarmonyMethod(typeof(MainMenuBackgroundFeature), nameof(ParticlesPrefix)));
                patched.Add(particleRender!);
            }
        }
        catch
        {
            // Only this feature's own patch methods (the other menu pieces patch Render too, TODO-0295).
            VanillaUiPatching.RollBack(harmony, patched, typeof(MainMenuBackgroundFeature));
            throw;
        }
        return patched;
    }

    /// <summary>Patches removed: the player, its texture and the stand-in freed; the failure switch and the log memory cleared.</summary>
    public static void Reset()
    {
        DropPlayer();
        blank?.Dispose();
        blank = null;
        failed = false;
        loggedProblems.Clear();
        suppressParticles = false;
    }

    /// <summary>A world session starts (BetterUIX's StartClientSide): stop decoding; the last frame stays until the menu is rebuilt.</summary>
    public static void OnSessionStarting()
    {
        try
        {
            player?.Freeze();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: stopping the decoder failed: {1}", Name, ex.Message);
        }
    }

    private static void DropPlayer()
    {
        MainMenuBackgroundPlayer? current = player;
        player = null;
        loadAttempted = false;
        current?.Dispose();
    }

    /// <summary>Creates <c>ModConfig/betteruix-backgrounds/</c> so players find where to drop a file (best effort).</summary>
    private static void EnsureOverrideFolder(ILogger logger)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.Combine(GamePaths.ModConfig, UixMainMenuBackground.OverrideFolderName));
        }
        catch (Exception ex)
        {
            logger.Debug("[BetterUIX] {0}: could not create the backgrounds folder: {1}", Name, ex.Message);
        }
    }

    /// <summary>Logs a problem that ends on vanilla's background, once per activation and message.</summary>
    private static void LogProblem(string message)
    {
        if (loggedProblems.Add(message))
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: {1}; keeping vanilla's menu background.", Name, message);
        }
    }

    /// <summary>Logs a warning once per activation and message (the menu is rebuilt on every full return home).</summary>
    private static void WarnOnce(string message)
    {
        if (loggedProblems.Add(message))
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: {1}.", Name, message);
        }
    }

    /// <summary>The player for this menu, opened on first use (render thread); null = vanilla background.</summary>
    private static MainMenuBackgroundPlayer? EnsurePlayer(ICoreClientAPI api)
    {
        if (player is not null || loadAttempted)
        {
            return player;
        }
        loadAttempted = true;
        string? modDir = null;
        string location = typeof(MainMenuBackgroundFeature).Assembly.Location;
        if (!string.IsNullOrEmpty(location))
        {
            modDir = System.IO.Path.GetDirectoryName(location);
        }
        // Override first (if configured), then the bundled default: the first file that exists AND decodes plays (user decision
        // 2026-12-09). A missing or undecodable override warns once and falls back; a missing bundled file is expected (no art ships).
        IReadOnlyList<string> candidates = UixMainMenuBackground.SourceCandidates(fileName, GamePaths.ModConfig, modDir);
        bool hasOverride = UixMainMenuBackground.SanitizeFileName(fileName) is not null;
        MainMenuBackgroundPlayer? opened = null;
        string? path = null;
        for (int i = 0; i < candidates.Count && opened is null; i++)
        {
            string candidate = candidates[i];
            bool isOverride = hasOverride && i == 0;
            if (!File.Exists(candidate))
            {
                if (isOverride)
                {
                    WarnOnce($"the configured background {candidate} ({UixVanillaUiConfigJson.MainMenuBackgroundFileKey}) was not found; "
                        + "trying the bundled background");
                }
                continue;
            }
            opened = MainMenuBackgroundPlayer.TryOpen(api, candidate, out string? problem);
            if (opened is null)
            {
                WarnOnce(isOverride
                    ? $"the configured background {candidate} ({UixVanillaUiConfigJson.MainMenuBackgroundFileKey}) could not be played: {problem}; "
                        + "trying the bundled background"
                    : $"the background {candidate} could not be played: {problem}");
                continue;
            }
            path = candidate;
        }
        if (opened is null || path is null)
        {
            string looked = candidates.Count > 0 ? string.Join(", ", candidates) : "(the mod folder is unknown)";
            // No art ships yet: ending on vanilla's background is expected, so a notification rather than a warning.
            if (loggedProblems.Add("none:" + looked))
            {
                MainMenuHost.Logger.Notification("[BetterUIX] {0}: no playable animated background ({1}); keeping vanilla's menu background. "
                    + "Drop a GIF / WebP into ModConfig/{2}/ and set {3} in {4}.", Name, looked, UixMainMenuBackground.OverrideFolderName,
                    UixVanillaUiConfigJson.MainMenuBackgroundFileKey, VanillaUiConfig.FileName);
            }
            return null;
        }
        player = opened;
        MainMenuHost.Logger.Notification("[BetterUIX] {0}: playing {1} ({2} x {3}{4}, vanilla motion {5}, particles {6}).", Name, path,
            opened.Width, opened.Height, opened.IsFrozen ? ", still image" : "", motion ? "on" : "off", particles ? "on" : "off");
        return player;
    }

    /// <summary>A fully transparent 2 x 2 texture standing in for vanilla's background while we draw the animation ourselves.</summary>
    private static LoadedTexture Blank(ICoreClientAPI api, int width, int height)
    {
        if (blank is null)
        {
            using var surface = new ImageSurface(Format.Argb32, 2, 2);
            var texture = new LoadedTexture(api);
            api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
            blank = texture;
        }
        // Vanilla sizes its draw (and the particles' pivot) from bgtex.Width / Height: the animation's size keeps them where they
        // would be over the animation. Only the fields change; the GL texture stays 2 x 2 (never re-uploaded).
        blank.Width = width;
        blank.Height = height;
        return blank;
    }

    /// <summary>Before vanilla's background: advance the animation, then hand vanilla its texture or draw it and hand a stand-in.</summary>
    private static void RenderPrefix(GuiCompositeMainMenuLeft __instance, long __1, out LoadedTexture? __state)
    {
        __state = null;
        suppressParticles = false;
        if (failed || bgtexRef is null || screenManagerRef is null)
        {
            return;
        }
        try
        {
            ScreenManager manager = screenManagerRef(__instance);
            if (manager?.api is not ICoreClientAPI api)
            {
                return;
            }
            MainMenuBackgroundPlayer? current = EnsurePlayer(api);
            if (current is not null && !current.Update(__1, out string? problem))
            {
                LogProblem($"{current.FilePath} stopped playing: {problem}");
                DropPlayer();
                // No retry for this menu (the next full rebuild tries again).
                loadAttempted = true;
                current = null;
            }
            UixMainMenuBackgroundFrame plan = UixMainMenuBackground.Plan(current is { Texture.TextureId: > 0 }, motion, particles);
            if (plan.Draw == UixMainMenuBackgroundDraw.Vanilla)
            {
                return;
            }
            ref LoadedTexture background = ref bgtexRef(__instance);
            if (plan.Draw == UixMainMenuBackgroundDraw.VanillaMotion)
            {
                __state = background;
                background = current!.Texture;
            }
            else
            {
                int width = manager.GamePlatform.WindowSize.Width;
                int height = manager.GamePlatform.WindowSize.Height;
                UixRect rect = UixMainMenuBackground.CoverFit(width, height, current!.Width, current.Height);
                // Vanilla's own background draw (straight alpha, same z): the same path vanilla's image takes on the menu.
                api.Render.Render2DTexture(current.Texture.TextureId, rect.X, rect.Y, rect.Width, rect.Height,
                    UixMainMenuBackground.VanillaBackgroundZ);
                LoadedTexture stand = Blank(api, current.Width, current.Height);
                __state = background;
                background = stand;
            }
            suppressParticles = plan.SuppressParticles;
        }
        catch (Exception ex)
        {
            failed = true;
            suppressParticles = false;
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: drawing the animated background failed; vanilla's background from now on: {1}", Name, ex);
        }
    }

    /// <summary>Puts vanilla's background texture back (also when vanilla's Render threw) and ends the particle skip.</summary>
    private static Exception? RenderFinalizer(GuiCompositeMainMenuLeft __instance, LoadedTexture? __state, Exception? __exception)
    {
        suppressParticles = false;
        if (__state is not null && bgtexRef is not null)
        {
            bgtexRef(__instance) = __state;
        }
        return __exception;
    }

    /// <summary>Vanilla's particle spawn and draw run unless the animated background suppresses them this frame.</summary>
    private static bool ParticlesPrefix() => !suppressParticles;

    /// <summary>The menu's background composite was disposed (full rebuild or quit): free the player and its texture.</summary>
    private static void DisposePostfix()
    {
        try
        {
            DropPlayer();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: freeing the animated background failed: {1}", Name, ex.Message);
        }
    }
}
