using System;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Deps;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla.LuceneHandbook;

/// <summary>
/// Entry point of the handbook search preview (DES-0018, config <see cref="UixVanillaUiConfig.EnableLuceneHandbook"/>): registers the
/// hotkey (<see cref="HotkeyCode"/>, Ctrl+H by default; Ctrl+Shift+H belongs to InfinitumCollections, H / Shift+H to vanilla) and the
/// <c>.uixhandbook [search]</c> chat command, and creates the world's <see cref="LuceneHandbookSession"/> in BetterUIX's
/// LevelFinalize handler once the embedded Lucene.NET dependencies loaded (<see cref="EmbeddedDependencies.TryEnable"/>). This class
/// never touches a Lucene-facing type itself: the session is created in a separate, non-inlined method, so a failed dependency load
/// only switches the feature off (the hotkey then says so in chat). No Harmony.
/// <para>
/// Lifetime: in game only. Started by <see cref="BetterUixModSystem.StartClientSide"/> (a world's client session; never on the main
/// menu) and ended by its Dispose; the session is also ended when the player leaves the world (<c>LeftWorld</c>) and replaced (the
/// old one disposed first) if LevelFinalize fires again. Every handler (hotkey, command, events) contains its exceptions.
/// </para>
/// </summary>
internal static class LuceneHandbookFeature
{
    public const string HotkeyCode = "betteruix-handbook2";
    public const string CommandName = "uixhandbook";

    private static ICoreClientAPI? capi;
    private static ILogger? logger;
    private static LuceneHandbookSession? session;
    private static bool unavailable;

    /// <summary>Whether a session is running (the index exists).</summary>
    public static bool IsRunning => session is not null;

    public static void Start(ICoreClientAPI api, ILogger log, UixVanillaUiConfig config)
    {
        Dispose();
        if (!config.EnableLuceneHandbook)
        {
            return;
        }
        capi = api;
        logger = log;
        unavailable = false;
        try
        {
            api.Input.RegisterHotKey(HotkeyCode, L("handbook2-hotkey", "BetterUIX: Handbook (search preview)"), GlKeys.H,
                HotkeyType.HelpAndOverlays, ctrlPressed: true);
            api.Input.SetHotKeyHandler(HotkeyCode, OnHotkey);
            RegisterCommand(api, log);
            api.Event.LevelFinalize += OnLevelFinalize;
            api.Event.LeftWorld += OnLeftWorld;
        }
        catch (Exception ex)
        {
            log.Error("[BetterUIX] handbook search: registering the hotkey / command failed; the search preview is off: {0}", ex);
            unavailable = true;
        }
    }

    private static void OnLevelFinalize()
    {
        try
        {
            if (capi is not { } api || logger is not { } log || unavailable)
            {
                return;
            }
            // A second LevelFinalize must not leave the first session's thread, renderer, event and link wrappers behind.
            EndSession();
            if (LuceneHandbookVanilla.MissingMember() is { } missing)
            {
                log.Warning("[BetterUIX] handbook search: {0} was not found; the search preview is off.", missing);
                unavailable = true;
                return;
            }
            if (!EmbeddedDependencies.TryEnable())
            {
                // EmbeddedDependencies logged the reason once.
                unavailable = true;
                return;
            }
            session = CreateSession(api, log);
        }
        catch (Exception ex)
        {
            logger?.Error("[BetterUIX] handbook search: the search index could not be created; the search preview is off: {0}", ex);
            session = null;
            unavailable = true;
        }
    }

    private static void OnLeftWorld()
    {
        try
        {
            EndSession();
        }
        catch (Exception ex)
        {
            logger?.Warning("[BetterUIX] handbook search: ending the session on world leave failed: {0}", ex.Message);
        }
    }

    /// <summary>Separate and never inlined: the only place that JIT-compiles against the Lucene-backed types.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static LuceneHandbookSession CreateSession(ICoreClientAPI api, ILogger log) => new(api, log);

    private static bool OnHotkey(KeyCombination key)
    {
        try
        {
            if (session is not { } running)
            {
                ReportUnavailable();
                return true;
            }
            return running.OnHotkey(key);
        }
        catch (Exception ex)
        {
            logger?.Error("[BetterUIX] handbook search: opening the search preview failed: {0}", ex);
            return true;
        }
    }

    private static string UnavailableText()
        => UixVtml.Escape(L("handbook2-unavailable", "BetterUIX: the handbook search index is unavailable this session (see client-main.log)."));

    private static void ReportUnavailable() => capi?.ShowChatMessage(UnavailableText());

    private static void RegisterCommand(ICoreClientAPI api, ILogger log)
    {
        // In game only (StartClientSide), but read through UixSafeApi like every ChatCommands access.
        if (UixSafeApi.ChatCommands(api) is not { } commands)
        {
            log.Warning("[BetterUIX] handbook search: no chat command API; .{0} is not available.", CommandName);
            return;
        }
        commands.Create(CommandName)
            .WithDescription(L("command-uixhandbook-desc", "Opens or closes the BetterUIX handbook (search preview)"))
            .WithArgs(commands.Parsers.OptionalAll("search"))
            .HandleWith(args =>
            {
                try
                {
                    string? text = (args.Parsers[0].GetValue() as string)?.Trim();
                    if (session is null)
                    {
                        return TextCommandResult.Error(UnavailableText());
                    }
                    // Next tick: outside the chat dialog's input handling (the chat closes after the command).
                    api.Event.EnqueueMainThreadTask(() =>
                    {
                        try
                        {
                            session?.OnCommand(text);
                        }
                        catch (Exception ex)
                        {
                            logger?.Error("[BetterUIX] handbook search: .{0} failed: {1}", CommandName, ex);
                        }
                    }, "betteruix-command-handbook2");
                    return TextCommandResult.Success();
                }
                catch (Exception ex)
                {
                    logger?.Error("[BetterUIX] handbook search: .{0} failed: {1}", CommandName, ex);
                    return TextCommandResult.Error(UnavailableText());
                }
            });
    }

    private static string L(string key, string fallback) => UixSettingsPages.L(key, fallback);

    private static void EndSession()
    {
        if (session is { } running)
        {
            session = null;
            try
            {
                running.Dispose();
            }
            catch (Exception ex)
            {
                logger?.Warning("[BetterUIX] handbook search: disposing the session failed: {0}", ex.Message);
            }
        }
    }

    /// <summary>Ends the world's session (index thread, renderer, link protocols, dialog) and unhooks the events. Safe to call repeatedly.</summary>
    public static void Dispose()
    {
        if (capi is { } api)
        {
            try
            {
                api.Event.LevelFinalize -= OnLevelFinalize;
                api.Event.LeftWorld -= OnLeftWorld;
            }
            catch (Exception)
            {
                // The session's event bus may already be gone.
            }
        }
        EndSession();
        capi = null;
        logger = null;
    }
}
