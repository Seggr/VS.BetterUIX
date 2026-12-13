using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Cinematic mode, title cards (FEAT-0078, <see cref="UixVanillaUiConfig.CinematicTitleCards"/>): the join welcome and the temporal storm
/// messages show as large fading title text (the title card layer of the shared <see cref="UixCinematicOverlayHud"/>). How they reach the client in VS 1.22.7:
/// <list type="bullet">
/// <item>Welcome: <c>ServerMain.HandleClientLoaded</c> sends <c>ServerConfig.WelcomeMessage</c> (default <c>survive-and-star-trek</c>,
/// "Welcome {0}, may you survive well and prosper", <c>{playername}</c> -> the name) to the joining player as one chat line
/// (Notification, general group, no data) once the client reports itself loaded (right after its own player data arrived). Picked out by
/// <see cref="UixWelcomeWatch"/>, resolved by <see cref="UixWelcomeText"/> (vanilla default -> "Survive and then Prosper, {name}" when
/// <see cref="UixVanillaUiConfig.CinematicWelcomeText"/>; a custom welcome as sent).</item>
/// <item>Storm: survival's <c>SystemTemporalStability</c> runs the storm on the server and broadcasts approaching / imminent / waning as chat
/// lines (Notification, all groups; the first-storm countdown to a player joining a new world); classified by
/// <see cref="UixStormMessages"/>. The storm beginning has no message: a tick listener watches the client's storm data
/// (<c>StormData.nowStormActive</c>, <see cref="UixStormStateWatch"/>) and shows BetterUIX's "has begun" card.</item>
/// </list>
/// Patch: one PREFIX (observing, never skips) on <c>ClientEventManager.TriggerNewServerChatLine</c>, the one dispatch of every server chat
/// line to the client's handlers (chat HUD, <c>Event.ChatMessage</c>, escape menu): classifies the line and queues the card before any
/// handler runs. Nothing is replaced: every line, the welcome and the storm lines included, reaches the chat (the info text) and every
/// other handler unchanged, as the server sent it; the card is shown in addition. Any exception logs once and turns the cards off for the
/// session (vanilla chat only).
/// </summary>
internal static class CinematicTitleCardPatch
{
    public const string Name = "cinematic title cards";

    /// <summary>How often the tick listener checks for the own player and the storm state (ms).</summary>
    private const int TickIntervalMs = 250;

    private static readonly Type[] ChatLineArgs = { typeof(int), typeof(string), typeof(EnumChatType), typeof(string) };

    private static readonly MethodInfo? TriggerMethod =
        AccessTools.DeclaredMethod(typeof(ClientEventManager), nameof(ClientEventManager.TriggerNewServerChatLine), ChatLineArgs);

    private static readonly UixWelcomeWatch Welcome = new();
    private static readonly UixStormStateWatch Storm = new();

    private static ICoreClientAPI? capi;
    private static ILogger? logger;
    private static UixCinematicOverlayHud? hud;
    private static SystemTemporalStability? stability;
    private static bool replaceWelcome;
    private static long tickListenerId;
    private static bool failed;

    /// <summary>
    /// Patches the chat line dispatch (observing only), turns on the shared overlay's title card layer and starts the tick listener. <paramref name="replaceDefaultWelcome"/> = <see cref="UixVanillaUiConfig.CinematicWelcomeText"/>. Returns the patched
    /// methods, or null (logged, nothing patched) when the dispatch method is missing.
    /// </summary>
    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger log, ICoreClientAPI api, bool replaceDefaultWelcome)
    {
        if (TriggerMethod is null)
        {
            log.Warning("[BetterUIX] {0}: ClientEventManager.TriggerNewServerChatLine was not found; no title cards.", Name);
            return null;
        }
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(TriggerMethod, prefix: new HarmonyMethod(typeof(CinematicTitleCardPatch), nameof(TriggerPrefix)));
            patched.Add(TriggerMethod);
        }
        catch
        {
            VanillaUiPatching.RollBack(harmony, patched, typeof(CinematicTitleCardPatch));
            throw;
        }

        capi = api;
        logger = log;
        replaceWelcome = replaceDefaultWelcome;
        failed = false;
        Welcome.Reset();
        Storm.Reset();
        hud = UixCinematicOverlayHud.Shared(api);
        hud.EnableTitleCards(UixTitleCardTiming.Default);
        tickListenerId = api.Event.RegisterGameTickListener(OnTick, TickIntervalMs);
        return patched;
    }

    /// <summary>
    /// Queues <paramref name="card"/> on the overlay (the showcase's demo). False when the title cards are off, failed or the card was
    /// dropped (duplicate, full queue). Main thread.
    /// </summary>
    public static bool Show(UixTitleCard card) => !failed && hud is { } overlay && overlay.Enqueue(card);

    /// <summary>Whether the title cards run this session.</summary>
    public static bool IsActive => !failed && hud is { TitleCardsActive: true };

    /// <summary>
    /// Whether the join welcome line is still expected (title cards running, the welcome watch not done yet): the world-entry intro waits
    /// for it (<see cref="UixCinematicSignals.WelcomeExpected"/>, capped by <see cref="UixCinematicDirector.IntroWelcomeWaitSeconds"/>).
    /// </summary>
    public static bool AwaitsWelcome => IsActive && Welcome.State != UixWelcomeWatchState.Done;

    /// <summary>
    /// Observes every server chat line before any handler: the welcome and storm lines queue their card. Never skips the original; the line
    /// reaches the chat unchanged.
    /// </summary>
    public static void TriggerPrefix(int groupid, string message, EnumChatType chattype, string data)
    {
        if (failed || hud is null || capi is null)
        {
            return;
        }
        try
        {
            double now = NowSeconds(capi);
            ArmIfSpawned(capi, now);
            if (Welcome.Offer(groupid, chattype, data, now))
            {
                ShowWelcome(capi, message);
                return;
            }
            if (UixStormMessages.Classify(message, chattype, Lang.GetUnformatted) is not null && UixStormMessages.CardFor(message) is { } card)
            {
                hud.Enqueue(card);
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private static void ShowWelcome(ICoreClientAPI api, string message)
    {
        string?[] defaults = { Lang.GetUnformatted(UixWelcomeText.VanillaLangKey), UixWelcomeText.VanillaEnglishTemplate };
        UixWelcomeResolution resolved = UixWelcomeText.Resolve(message, api.World?.Player?.PlayerName, defaults, replaceWelcome,
            UixLang.Template("betteruix:" + UixWelcomeText.ReplacementLangKey, UixWelcomeText.ReplacementFallback));
        if (resolved.Card is { } card)
        {
            hud?.Enqueue(card);
        }
    }

    private static void OnTick(float dt)
    {
        if (failed || hud is null || capi is null)
        {
            return;
        }
        try
        {
            double now = NowSeconds(capi);
            ArmIfSpawned(capi, now);
            stability ??= capi.ModLoader.GetModSystem<SystemTemporalStability>();
            if (stability?.StormData is not { } data)
            {
                return;
            }
            if (Storm.Observe(data.nowStormActive, now))
            {
                var strength = (UixStormStrength)(int)data.nextStormStrength;
                string title = UixLang.Template("betteruix:" + UixStormMessages.ActiveLangKey(strength), UixStormMessages.ActiveFallback(strength));
                hud.Enqueue(new UixTitleCard(title, null, UixTitleCardKind.Storm));
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    /// <summary>Arms the welcome and storm watches once the own player exists (the client reported itself loaded).</summary>
    private static void ArmIfSpawned(ICoreClientAPI api, double now)
    {
        if (api.World?.Player is not null)
        {
            Welcome.Arm(now);
            Storm.Arm(now);
        }
    }

    private static double NowSeconds(ICoreClientAPI api) => api.ElapsedMilliseconds / 1000.0;

    private static void Fail(Exception ex)
    {
        failed = true;
        (logger ?? capi?.Logger)?.Error("[BetterUIX] The cinematic title cards failed and are off for this session (chat only): {0}", ex);
    }

    /// <summary>
    /// Stops the tick listener and forgets the session state (host disposal). The shared overlay is closed and disposed by
    /// <see cref="UixCinematicOverlayHud.ResetShared"/> after every cinematic patch reset.
    /// </summary>
    public static void Reset()
    {
        if (capi is not null && tickListenerId != 0)
        {
            try
            {
                capi.Event.UnregisterGameTickListener(tickListenerId);
            }
            catch (Exception)
            {
                // The session's event bus may already be gone.
            }
        }
        tickListenerId = 0;
        hud = null;
        stability = null;
        capi = null;
        logger = null;
        failed = false;
        Welcome.Reset();
        Storm.Reset();
    }
}
