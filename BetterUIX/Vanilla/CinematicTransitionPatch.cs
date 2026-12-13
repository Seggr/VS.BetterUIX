using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Cinematic mode, transitions and letterbox (FEAT-0077 first slice, <see cref="UixVanillaUiConfig.CinematicFadeTransitions"/> /
/// <see cref="UixVanillaUiConfig.CinematicLetterbox"/>). The pure side is <see cref="UixCinematicDirector"/> (fade requests and letterbox
/// moments) with <see cref="UixCinematicFade"/> / <see cref="UixLetterbox"/>; this side samples the game once per frame, advances the
/// director and lets the shared <see cref="UixCinematicOverlayHud"/> draw it. What it reacts to in VS 1.22.7:
/// <list type="bullet">
/// <item>World entry: the loading screen hands rendering over in <c>ClientMain.OnOwnPlayerDataReceived</c> ("maploaded" ->
/// <c>GuiScreenRunningGame.handOverRenderingToRunningGame</c>); render stages only run from then on, so the first
/// <see cref="EnumRenderStage.Before"/> frame of <see cref="Ticker"/> is the first frame the world is on screen. It opens the overlay there
/// (already black), and the fade from black waits for the chunk at the player's position (<c>IBlockAccessor.GetChunkAtBlockPos</c>, at most
/// <see cref="UixCinematicTransitionTiming.MaxWorldWaitSeconds"/>).</item>
/// <item>Death / respawn: the own <c>EntityPlayer.Alive</c> flag, polled per frame (the death packet's <c>IClientEventAPI.PlayerDeath</c>
/// fires for every player and has no respawn twin; the respawn itself is the server answering <c>ClientMain.Respawn</c>'s
/// <c>SpecialKeyRespawn</c> packet with a living entity). Vanilla <c>GuiDialogDead</c> opens 2.5 s after death (250 ms tick) and closes on
/// the first tick that sees the player alive again.</item>
/// <item>Death screen: PREFIX (observing, never skips) on <c>GuiDialog.OnRenderGUI</c>, acting only for the exact type
/// <c>GuiDialogDead</c> (which does not override it): draws the fade layer before the death dialog's composers
/// (<see cref="UixCinematicOverlayHud.DrawBelowDeathScreen"/>), so the black lies under the death screen, which stays fully visible and
/// clickable (BetterUIX's death screen replacement and its passive backdrop untouched, commit 904d44e), and hands the death card's bounds
/// (<c>Composers["menu"]</c>, vanilla and BetterUIX alike) to the letterbox as its keep-clear rect. That it rendered is also the
/// <see cref="UixLetterboxMoment.Death"/> signal (one frame late, no dialog list scan).</item>
/// <item>Sleep: <c>EntityPlayer.MountedOn is BlockEntityBed</c> (vanilla <c>ModSleeping</c>'s own check) raises the letterbox only. Vanilla
/// already darkens the screen while every player sleeps (<c>ModSleeping</c> + <c>EyesOverlayRenderer</c>, an eyes-closing shader overlay at
/// <see cref="EnumRenderStage.Ortho"/> order 0.95, first person, level up to 0.99), so BetterUIX adds no sleep fade.</item>
/// <item>Welcome: the overlay's title card queue (<see cref="UixCinematicOverlayHud.ShowsOrAwaitsWelcome"/>) raises the letterbox while the
/// welcome card is up. Storm cards never raise it. The welcome and sleep bars step aside while a real GUI dialog is open
/// (<see cref="RealDialogOpen"/>: <c>Dialog</c>-type, focusable, never the chat HUD; scanned every <see cref="DialogScanIntervalSeconds"/>;
/// e.g. character creation on a new world), since the overlay draws above default-order dialogs.</item>
/// <item>World-entry intro (<see cref="IsIntroActive"/>, <see cref="UixCinematicDirector.IsIntroActive"/>): from the first world frame until
/// the entry fade is clear and the welcome card has finished (<see cref="UixCinematicOverlayHud.WelcomeInProgress"/>) or none is expected
/// any more (<see cref="CinematicTitleCardPatch.AwaitsWelcome"/>). The director also runs for the intro alone when only the title cards are
/// on (no fade, no bars). Read by <see cref="CinematicHudFadePatch"/> (the HUD stays hidden) and <see cref="CinematicChatFadePatch"/> (join
/// lines do not show the chat).</item>
/// </list>
/// While the letterbox is wanted, <see cref="HudForceHidden"/> is read by <see cref="CinematicHudFadePatch"/>. Nothing here takes input,
/// and no vanilla method is skipped. Any exception logs once and turns the transitions off for the session (fade cleared, no bars, intro
/// over).
/// </summary>
internal static class CinematicTransitionPatch
{
    public const string Name = "cinematic transitions";

    private const string RendererName = "betteruix-cinematic-transitions";

    /// <summary>The death screen's card composer (vanilla <c>GuiDialogDead.ComposeDialog</c>; BetterUIX's replacement keeps the key).</summary>
    private const string DeathMenuComposerKey = "menu";

    private static readonly MethodInfo? DialogRenderMethod =
        AccessTools.DeclaredMethod(typeof(GuiDialog), nameof(GuiDialog.OnRenderGUI), new[] { typeof(float) });

    private static ICoreClientAPI? capi;
    private static ILogger? logger;
    private static UixCinematicDirector? director;
    private static UixCinematicOverlayHud? overlay;
    private static UixCinematicTransitionTiming baseTiming = UixCinematicTransitionTiming.Default;
    private static bool? motionApplied;
    private static Ticker? ticker;
    private static bool deathScreenRendered;
    private static bool dialogOpen;
    private static float dialogScanTimer;
    private static bool failed;

    /// <summary>How often the open GUI dialogs are scanned (seconds; the dialog list snapshot allocates, so not every frame).</summary>
    private const float DialogScanIntervalSeconds = 0.25f;

    /// <summary>
    /// The cinematic HUD fade's force-hide input (<see cref="UixCinematicHudFade.ForceHidden"/>): true while the letterbox is wanted. False
    /// when the transitions are off or failed.
    /// </summary>
    public static bool HudForceHidden => !failed && director is { HudForceHidden: true };

    /// <summary>Whether the transitions run this session.</summary>
    public static bool IsActive => !failed && director is not null;

    /// <summary>
    /// Whether the world-entry intro is running (<see cref="UixCinematicDirector.IsIntroActive"/>). False when there is no intro this session
    /// (fades, letterbox and title cards all off) or the transitions failed.
    /// </summary>
    public static bool IsIntroActive => !failed && director is { IsIntroActive: true };

    /// <summary>
    /// Patches the dialog render (observing prefix for the death screen), attaches a director to the shared overlay and starts the per-frame
    /// ticker. <paramref name="titleCards"/> alone (fades and letterbox off) still runs the director, for the world-entry intro only. Returns
    /// the patched method, or null (logged, nothing patched) when <c>GuiDialog.OnRenderGUI</c> is missing or all three switches are off.
    /// </summary>
    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger log, ICoreClientAPI api, bool fades, bool letterbox, bool titleCards)
    {
        if (!fades && !letterbox && !titleCards)
        {
            return null;
        }
        if (DialogRenderMethod is null)
        {
            log.Warning("[BetterUIX] {0}: GuiDialog.OnRenderGUI was not found; no cinematic fades, letterbox or world-entry intro.", Name);
            return null;
        }
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(DialogRenderMethod, prefix: new HarmonyMethod(typeof(CinematicTransitionPatch), nameof(DialogRenderPrefix)));
            patched.Add(DialogRenderMethod);
        }
        catch
        {
            VanillaUiPatching.RollBack(harmony, patched, typeof(CinematicTransitionPatch));
            throw;
        }

        capi = api;
        logger = log;
        failed = false;
        motionApplied = null;
        deathScreenRendered = false;
        dialogOpen = false;
        dialogScanTimer = DialogScanIntervalSeconds;
        baseTiming = UixCinematicTransitionTiming.Default;
        director = new UixCinematicDirector(fades, letterbox, baseTiming);
        overlay = UixCinematicOverlayHud.Shared(api);
        overlay.AttachDirector(director);
        ticker = new Ticker();
        api.Event.RegisterRenderer(ticker, EnumRenderStage.Before, RendererName);
        return patched;
    }

    /// <summary>The showcase's "Trigger fade" (fade to black, hold, fade back). False when the fades are off or failed. Main thread.</summary>
    public static bool ShowcaseFade() => !failed && director is { } d && d.ShowcaseFade();

    /// <summary>The showcase's "Trigger letterbox" (bars for a few seconds). False when the letterbox is off or failed. Main thread.</summary>
    public static bool ShowcaseLetterbox() => !failed && director is { } d && d.ShowcaseLetterbox();

    /// <summary>
    /// Observes every dialog render; acts only for the exact <c>GuiDialogDead</c>: draws the fade below its composers and records the death
    /// card's bounds. Never skips the original.
    /// </summary>
    public static void DialogRenderPrefix(GuiDialog __instance)
    {
        if (failed || overlay is null || __instance.GetType() != typeof(GuiDialogDead))
        {
            return;
        }
        try
        {
            deathScreenRendered = true;
            overlay.DrawBelowDeathScreen(MenuRect(__instance));
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private static UixRect? MenuRect(GuiDialog dialog)
    {
        if (dialog.Composers[DeathMenuComposerKey]?.Bounds is not { } b || !(b.OuterHeight > 0d))
        {
            return null;
        }
        return new UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight);
    }

    /// <summary>Per frame (main thread, render stage Before): samples, opens the overlay on the first world frame, advances the director.</summary>
    private static void Tick(float deltaSeconds)
    {
        if (director is null || failed || capi is null || overlay is null)
        {
            return;
        }
        try
        {
            bool motion = UixRuntime.Current?.Theme.Motion.Enabled ?? true;
            if (motionApplied != motion)
            {
                motionApplied = motion;
                director.Timing = baseTiming.WithMotion(motion);
            }
            dialogScanTimer += float.IsFinite(deltaSeconds) && deltaSeconds > 0f ? deltaSeconds : 0f;
            if (dialogScanTimer >= DialogScanIntervalSeconds)
            {
                dialogScanTimer = 0f;
                dialogOpen = RealDialogOpen(capi, ignoreDeathScreen: true);
            }
            UixCinematicSignals signals = Sample(capi, director, overlay);
            if (signals.PlayerPresent)
            {
                overlay.EnsureOpen();
            }
            director.Observe(signals);
            director.Advance(deltaSeconds);
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private static UixCinematicSignals Sample(ICoreClientAPI api, UixCinematicDirector d, UixCinematicOverlayHud hud)
    {
        bool deathScreen = deathScreenRendered;
        deathScreenRendered = false;
        EntityPlayer? entity = UixSafeApi.World(api)?.Player?.Entity;
        if (entity is null)
        {
            return new UixCinematicSignals(false, false, true, deathScreen, false, false, dialogOpen);
        }
        bool worldReady = d.IsAwaitingWorld && WorldReadyAt(api, entity);
        return new UixCinematicSignals(true, worldReady, entity.Alive, deathScreen, entity.MountedOn is BlockEntityBed, hud.ShowsOrAwaitsWelcome,
            dialogOpen, hud.WelcomeInProgress, CinematicTitleCardPatch.AwaitsWelcome);
    }

    /// <summary>
    /// Whether a real GUI dialog is open: <c>Dialog</c>-type (not a HUD) and focusable, e.g. character creation on a new world, the inventory
    /// or the escape menu. The chat (<c>HudDialogChat</c>, which reports itself <c>Dialog</c>-type while it has focus) never counts, nor, with
    /// <paramref name="ignoreDeathScreen"/>, the death screen. The welcome and sleep bars step aside for such a dialog (they are drawn above
    /// every default-order dialog); the cinematic HUD fade holds the HUD for it (<see cref="UixHudFadeHold.Dialog"/>).
    /// </summary>
    public static bool RealDialogOpen(ICoreClientAPI api, bool ignoreDeathScreen)
    {
        IReadOnlyList<GuiDialog> opened = UixSafeApi.OpenedGuis(api);
        for (int i = 0; i < opened.Count; i++)
        {
            if (opened[i] is { DialogType: EnumDialogType.Dialog, Focusable: true } dialog && dialog is not HudDialogChat
                && !(ignoreDeathScreen && dialog.GetType() == typeof(GuiDialogDead)))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Whether the chunk at the player's position is loaded (the world can be shown there). Only sampled while a reveal waits.</summary>
    private static bool WorldReadyAt(ICoreClientAPI api, EntityPlayer entity)
    {
        IBlockAccessor? blocks = UixSafeApi.World(api)?.BlockAccessor;
        if (blocks is null)
        {
            return false;
        }
        return blocks.GetChunkAtBlockPos((int)entity.Pos.X, (int)entity.Pos.InternalY, (int)entity.Pos.Z) is not null;
    }

    private static void Fail(Exception ex)
    {
        failed = true;
        director?.Fade.Clear();
        director?.Letterbox.Reset();
        (logger ?? capi?.Logger)?.Error("[BetterUIX] The cinematic fades and letterbox failed and are off for this session: {0}", ex);
    }

    /// <summary>
    /// Stops the ticker and forgets the session state (host disposal). The shared overlay is closed and disposed by
    /// <see cref="UixCinematicOverlayHud.ResetShared"/> after every cinematic patch reset.
    /// </summary>
    public static void Reset()
    {
        if (ticker is not null && capi is not null)
        {
            try
            {
                capi.Event.UnregisterRenderer(ticker, EnumRenderStage.Before);
            }
            catch (Exception)
            {
                // The session's event bus may already be gone.
            }
        }
        ticker = null;
        director = null;
        overlay = null;
        capi = null;
        logger = null;
        failed = false;
        motionApplied = null;
        deathScreenRendered = false;
        dialogOpen = false;
        dialogScanTimer = 0f;
    }

    /// <summary>Per-frame driver (render stage Before).</summary>
    private sealed class Ticker : IRenderer
    {
        public double RenderOrder => 0;

        public int RenderRange => 0;

        public void OnRenderFrame(float deltaTime, EnumRenderStage stage) => Tick(deltaTime);

        public void Dispose()
        {
        }
    }
}
