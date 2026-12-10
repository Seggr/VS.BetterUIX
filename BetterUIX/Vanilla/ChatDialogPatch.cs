using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Converts the chat (batch 6e, tier C, <see cref="UixVanillaUiConfig.ReplaceChatDialog"/>), see <see cref="UixChatDialog"/>:
/// <list type="bullet">
/// <item><c>chat dialog</c>: REPLACING prefix on the private <c>HudDialogChat.ComposeChatGuis</c> (constructor, <c>.chatsize</c>,
/// <c>.debug recomposechat</c>, player group packets). Any exception logs once and runs vanilla's ComposeChatGuis (it starts with
/// ClearComposers: our partial composers go).</item>
/// <item>The chat composes in its constructor while the client systems start, before any mod: once the level is finalized the existing chat
/// is recomposed once (ComposeChatGuis + UpdateText via reflection), and again after every theme change (next tick, typed text kept).</item>
/// </list>
/// Exact type only (a mod's subclass stays vanilla). This is the most mod-exposed window: yield mode (<see cref="UixCompatFeatures.ReplaceChatDialog"/>,
/// re-evaluated per compose) keeps the chat vanilla when another mod patches ComposeChatGuis (any patch), UpdateText / OnKeyDown (a prefix or
/// transpiler) or OnRenderGUI (a prefix or transpiler; postfixes coexist). The compose prefix runs last and does nothing when another prefix
/// already skipped the original. Vanilla's OnKeyDown, the chat event bus
/// (<c>chatkeydownpre</c> / <c>chatkeydownpost</c>), link protocols, OnRenderGUI (fade) and OnFinalizeFrame are never patched.
/// </summary>
internal static class ChatDialogPatch
{
    public const string Name = "chat dialog";

    private const string Feature = UixCompatFeatures.ReplaceChatDialog;

    private static readonly VanillaDialogPatchKit<ChatDialogState> Kit =
        new("chat", ThemeRecomposeTiming.NextTickCoalesced, "betteruix-chat-theme", RecomposeAll);

    private static ICoreClientAPI? levelApi;
    private static Action? levelHandler;

    private sealed class ChatDialogState : VanillaDialogState
    {
        /// <summary>Our composer is installed.</summary>
        public bool Composed;
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        if (UixChatDialog.MissingMember() is { } missing)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla chat.", Name, missing);
            return null;
        }
        // Yield-mode targets: the compose we replace; UpdateText / OnKeyDown run on our composer (vanilla keys and element types);
        // OnRenderGUI fades it.
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Compose, UixChatDialog.ComposeMethod);
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Other, UixChatDialog.UpdateTextMethod, UixChatDialog.KeyDownMethod);
        VanillaUiHost.AddCompatTargets(Feature, UixTargetRole.Render, UixChatDialog.RenderMethod);
        harmony.Patch(UixChatDialog.ComposeMethod!, prefix: VanillaCompat.LastPrefix(typeof(ChatDialogPatch), nameof(ComposePrefix)));
        return new MethodBase[] { UixChatDialog.ComposeMethod! };
    }

    /// <summary>
    /// Converts the chat that already exists (composed before mods started) once the level is finalized: all mods have started then, so the
    /// yield-mode check sees them.
    /// </summary>
    public static void ScheduleDeferredConversion(ICoreClientAPI capi)
    {
        ArgumentNullException.ThrowIfNull(capi);
        Unsubscribe();
        levelApi = capi;
        levelHandler = () =>
        {
            Unsubscribe();
            RecomposeAll(capi, keepText: false);
        };
        capi.Event.LevelFinalize += levelHandler;
    }

    private static void Unsubscribe()
    {
        if (levelApi is not null && levelHandler is not null)
        {
            levelApi.Event.LevelFinalize -= levelHandler;
        }
        levelApi = null;
        levelHandler = null;
    }

    // ---------- gating ----------

    private static bool Enabled(HudDialogChat dialog)
        => VanillaDialogPatchKit.ActiveConfig is { ReplaceChatDialog: true } && VanillaDialogPatchKit.IsExact(dialog, typeof(HudDialogChat));

    /// <summary>Yield mode, re-evaluated now (once per compose): another mod changes the chat, so it stays vanilla.</summary>
    private static bool Yields() => VanillaUiHost.ShouldYieldOnOpen(Feature);

    /// <summary>
    /// Replaces <c>HudDialogChat.ComposeChatGuis</c>; returns true (run vanilla) on any problem. Runs last among the prefixes: when another
    /// prefix already skipped the original, it does nothing.
    /// </summary>
    [HarmonyPriority(Priority.Last)]
    public static bool ComposePrefix(HudDialogChat __instance, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        try
        {
            if (!Enabled(__instance) || Yields() || Kit.StateFor(__instance, true) is not { } state || VanillaUiHost.Current?.Api is not { } capi)
            {
                return true;
            }
            bool composed = UixComposeFallback.TryCompose(() => UixChatDialog.Compose(__instance, capi), ex => Kit.Fail(state, Name, Name, ex));
            state.Composed = composed;
            if (composed)
            {
                Kit.EnsureThemeSubscription();
            }
            return !composed;
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: {1}; using the vanilla chat.", Name, ex.Message);
            return true;
        }
    }

    // ---------- deferred conversion / theme ----------

    private static void RecomposeAll(ICoreClientAPI capi) => RecomposeAll(capi, keepText: true);

    /// <summary>
    /// Recomposes every exact <see cref="HudDialogChat"/> (loaded, open or not: the chat HUD may be hidden). <paramref name="keepText"/>: theme
    /// change (keep what is being typed). The deferred conversion recomposes only a chat that is still vanilla; the theme change only ours.
    /// </summary>
    private static void RecomposeAll(ICoreClientAPI capi, bool keepText)
    {
        if (VanillaDialogPatchKit.ActiveConfig is not { ReplaceChatDialog: true } || (!keepText && Yields()))
        {
            // Disabled, or another mod reshapes the chat: do not even trigger a recompose.
            return;
        }
        foreach (GuiDialog loaded in capi.Gui.LoadedGuis.ToArray())
        {
            if (loaded is not HudDialogChat chat || !VanillaDialogPatchKit.IsExact(chat, typeof(HudDialogChat)))
            {
                continue;
            }
            try
            {
                bool ours = UixChatDialog.IsConverted(chat);
                if (keepText ? !(ours && Kit.TryGetLive(chat, out _)) : ours)
                {
                    continue;
                }
                UixChatDialog.Recompose(chat, keepText);
            }
            catch (Exception ex)
            {
                VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Recomposing the chat ({0}) failed: {1}", keepText ? "theme change" : "conversion",
                    (ex as TargetInvocationException)?.InnerException?.Message ?? ex.Message);
            }
        }
    }

    /// <summary>Unsubscribes from the theme and the level event, forgets dialog states and the once-per-session flags (host disposal).</summary>
    public static void Reset()
    {
        Unsubscribe();
        Kit.Reset();
    }
}
