using System;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla.EvenBetterHandbook;

/// <summary>
/// BetterUIX's skin for the mod EvenBetterHandbook (config <see cref="UixVanillaUiConfig.SkinEvenBetterHandbook"/>): when
/// EvenBetterHandbook is enabled and its API binds (<see cref="EvenBetterHandbookApi"/>, contract v1, reflection only), registers
/// BetterUIX's handbook window (<see cref="EbhHandbookDialog"/>) as EvenBetterHandbook's presenter. EvenBetterHandbook keeps the hotkeys
/// (H / Shift+H), the <c>handbook://</c> / <c>handbooksearch://</c> links and its vanilla dialog stand-in, and routes them to the
/// callbacks here; BetterUIX registers no hotkey, command or link protocol of its own. No Harmony.
/// <para>
/// Registration (<see cref="UixEvenBetterHandbook.PresenterStep"/>): at start, deliberately before EvenBetterHandbook's <c>IsActive</c>
/// is true (its presenter slot is a static, process-wide slot that accepts a skin before its runtime starts, and its mod system starts
/// after BetterUIX's), so registration is never gated on <c>IsActive</c> (only logged); and again on LevelFinalize and on every
/// <c>Changed</c> when the slot is empty (EvenBetterHandbook cleared it). Another mod's presenter is never displaced (logged once).
/// A callback that throws, or an open that leaves the window closed, is logged once here and re-thrown: EvenBetterHandbook then
/// unregisters the presenter and its own window takes over; BetterUIX does not register again this session.
/// </para>
/// <para>
/// Lifetime: in game only. Started by <see cref="BetterUixModSystem.StartClientSide"/> (a world's client session; never on the main
/// menu) and ended by its Dispose (the static <c>Changed</c> subscription and the registration are removed there). Leaving the world
/// closes and drops the window (EvenBetterHandbook's pages go with the world). Every handler contains its exceptions. Main thread.
/// </para>
/// </summary>
internal static class EbhHandbookSkin
{
    /// <summary>EvenBetterHandbook's hotkeys (vanilla's codes): pressed while opening = the key press must not reach the search box.</summary>
    private static readonly string[] HandbookHotkeys = { "handbook", "selectionhandbook" };

    private static ICoreClientAPI? capi;
    private static ILogger? logger;
    private static EvenBetterHandbookApi? api;
    private static IDisposable? registration;
    private static EbhHandbookDialog? dialog;
    private static Action? changedHandler;
    private static bool failed;
    private static bool registering;
    private static bool yieldLogged;
    private static bool? lastActive;
    private static int mainThreadId = -1;

    /// <summary>Whether BetterUIX's window is EvenBetterHandbook's presenter right now (diagnostics).</summary>
    public static bool IsPresenting => api is { } a && registration is not null && SafeOwner(a) == UixEvenBetterHandbook.PresenterOwnerId;

    public static void Start(ICoreClientAPI clientApi, ILogger log, UixVanillaUiConfig config)
    {
        Dispose();
        if (!config.SkinEvenBetterHandbook)
        {
            return;
        }
        try
        {
            if (!clientApi.ModLoader.IsModEnabled(UixEvenBetterHandbook.ModId))
            {
                return;
            }
            if (EvenBetterHandbookApi.TryBind(log, out bool apiFound) is not { } bound)
            {
                // Found but rejected (unsupported version, missing member): TryBind already logged one Warning with the reason.
                if (!apiFound)
                {
                    log.Notification("[BetterUIX] EvenBetterHandbook skin: EvenBetterHandbook is enabled but its API ({0}) was not found; "
                        + "EvenBetterHandbook keeps its own handbook window.", UixEvenBetterHandbook.ApiTypeName);
                }
                return;
            }
            capi = clientApi;
            mainThreadId = Environment.CurrentManagedThreadId; // StartClientSide runs on the main thread
            logger = log;
            api = bound;
            failed = false;
            changedHandler = OnChanged;
            bound.AddChanged(changedHandler);
            clientApi.Event.LevelFinalize += OnLevelFinalize;
            clientApi.Event.LeftWorld += OnLeftWorld;
            Sync("start");
        }
        catch (Exception ex)
        {
            log.Error("[BetterUIX] EvenBetterHandbook skin could not start; EvenBetterHandbook keeps its own handbook window: {0}", ex);
            Dispose();
        }
    }

    // ---------- registration ----------

    /// <summary>Registers BetterUIX's window when the presenter slot is empty (see the class remarks). Contained.</summary>
    private static void Sync(string reason)
    {
        if (api is not { } a || logger is not { } log || registering)
        {
            return;
        }
        try
        {
            bool? active = SafeIsActive(a);
            if (lastActive != active)
            {
                lastActive = active;
                log.VerboseDebug("[BetterUIX] EvenBetterHandbook skin: EvenBetterHandbook active = {0} ({1}).",
                    active?.ToString() ?? "unknown", reason);
            }
            string? owner = a.PresenterOwner();
            switch (UixEvenBetterHandbook.PresenterStep(enabled: true, failed, owner))
            {
                case UixEbhPresenterStep.Register:
                    Register(a, log, reason);
                    break;
                case UixEbhPresenterStep.Yield:
                    if (!yieldLogged)
                    {
                        yieldLogged = true;
                        log.Notification("[BetterUIX] EvenBetterHandbook skin: {0} presents the handbook; BetterUIX's handbook window stays unused.", owner);
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            Fail("registering the handbook window", ex);
        }
    }

    private static void Register(EvenBetterHandbookApi a, ILogger log, string reason)
    {
        // A stale handle (EvenBetterHandbook cleared its slot): dispose it first, it no longer unregisters anything of ours.
        DisposeRegistration();
        registering = true;
        try
        {
            // Contract 3: the overload with openSearch gets OpenSearch / search links with state (tab, category, scope) in full.
            registration = a.RegisterPresenterWithSearch is { } withSearch
                ? withSearch(UixEvenBetterHandbook.PresenterOwnerId, PresenterIsOpened, PresenterOpen, PresenterOpenPage, PresenterSelectTab,
                    PresenterClose, PresenterOpenSearch)
                : a.RegisterPresenter(UixEvenBetterHandbook.PresenterOwnerId, PresenterIsOpened, PresenterOpen, PresenterOpenPage,
                    PresenterSelectTab, PresenterClose);
        }
        finally
        {
            registering = false;
        }
        yieldLogged = false;
        log.Notification("[BetterUIX] EvenBetterHandbook skin: BetterUIX's handbook window presents EvenBetterHandbook's handbook ({0}).", reason);
    }

    private static void DisposeRegistration()
    {
        IDisposable? old = registration;
        registration = null;
        try
        {
            old?.Dispose();
        }
        catch (Exception ex)
        {
            logger?.VerboseDebug("[BetterUIX] EvenBetterHandbook skin: unregistering failed: {0}", ex.Message);
        }
    }

    /// <summary>EvenBetterHandbook's <c>IsActive</c> for the diagnostics log; null when it lacks the member or the read failed.</summary>
    private static bool? SafeIsActive(EvenBetterHandbookApi a)
    {
        try
        {
            return a.IsActive?.Invoke();
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string? SafeOwner(EvenBetterHandbookApi a)
    {
        try
        {
            return a.PresenterOwner();
        }
        catch (Exception)
        {
            return null;
        }
    }

    // ---------- presenter callbacks (called by EvenBetterHandbook; a throw makes it fall back to its own window) ----------

    private static bool PresenterIsOpened() => Guard("isOpened", () => dialog?.IsOpened() ?? false);

    private static void PresenterOpen(string? searchText)
        => Guard("open", () =>
        {
            EbhHandbookDialog d = EnsureOpen();
            if (searchText is not null)
            {
                d.Search(searchText);
            }
            return true;
        });

    private static bool PresenterOpenPage(string pageCode) => Guard("openPage", () => EnsureOpen().OpenDetailPageFor(pageCode));

    /// <summary>Contract 3 <c>openSearch(query, tabCode, category, scope)</c>: null keeps a value, <c>""</c> resets it, unknown codes are ignored.</summary>
    private static void PresenterOpenSearch(string? query, string? tabCode, string? category, string? scope)
        => Guard("openSearch", () =>
        {
            EnsureOpen().OpenSearch(query, tabCode, category, scope);
            return true;
        });

    private static void PresenterSelectTab(string tabCode)
        => Guard("selectTab", () =>
        {
            EnsureOpen().SelectTabFromLink(tabCode);
            return true;
        });

    private static void PresenterClose()
        => Guard("close", () =>
        {
            if (dialog is { } d && d.IsOpened())
            {
                d.TryClose();
            }
            return true;
        });

    /// <summary>
    /// The window, opened if needed. Opened while a handbook hotkey is held (EvenBetterHandbook's hotkey handler calls <c>open</c>), the
    /// key press that follows must not type into the search box (vanilla <c>ignoreNextKeyPress</c>, EvenBetterHandbook's presenter rule).
    /// </summary>
    private static EbhHandbookDialog EnsureOpen()
    {
        if (capi is not { } clientApi || api is not { } a || logger is not { } log)
        {
            throw new InvalidOperationException("the EvenBetterHandbook skin is not running");
        }
        dialog ??= new EbhHandbookDialog(clientApi, a, log);
        if (!dialog.IsOpened())
        {
            dialog.TryOpen();
            if (!dialog.IsOpened())
            {
                // Thrown into Guard: logged once there, then EvenBetterHandbook unregisters us and opens its own window.
                throw new InvalidOperationException("BetterUIX's handbook window did not open");
            }
            if (HotkeyHeld(clientApi))
            {
                dialog.ignoreNextKeyPress = true;
            }
        }
        return dialog;
    }

    /// <summary>
    /// Runs a presenter callback. An exception is logged once (BetterUIX side), the window closed and the skin switched off for the
    /// session, then re-thrown so EvenBetterHandbook unregisters the presenter and its own window takes over.
    /// </summary>
    private static T Guard<T>(string what, Func<T> call)
    {
        try
        {
            return call();
        }
        catch (Exception ex)
        {
            Fail("the presenter callback " + what, ex);
            throw;
        }
    }

    private static void Fail(string what, Exception ex)
    {
        if (!failed)
        {
            failed = true;
            logger?.Error("[BetterUIX] EvenBetterHandbook skin: {0} failed; BetterUIX's handbook window is off for this session and "
                + "EvenBetterHandbook's own window takes over: {1}", what, ex);
        }
        else
        {
            logger?.VerboseDebug("[BetterUIX] EvenBetterHandbook skin: {0} failed again: {1}", what, ex.Message);
        }
        try
        {
            if (dialog is { } d && d.IsOpened())
            {
                d.TryClose();
            }
        }
        catch (Exception)
        {
            // Closing is best effort; the window is dropped with the world.
        }
    }

    /// <summary>Whether the current mapping of a handbook hotkey (key, optional second key, modifiers) is held.</summary>
    private static bool HotkeyHeld(ICoreClientAPI clientApi)
    {
        try
        {
            bool[]? keys = clientApi.Input.KeyboardKeyStateRaw;
            if (keys is null)
            {
                return false;
            }
            foreach (string code in HandbookHotkeys)
            {
                if (clientApi.Input.GetHotKeyByCode(code)?.CurrentMapping is { } mapping
                    && UixEvenBetterHandbook.MappingHeld(keys, mapping.KeyCode, mapping.SecondKeyCode, mapping.Ctrl, mapping.Alt, mapping.Shift))
                {
                    return true;
                }
            }
        }
        catch (Exception)
        {
            // Unknown key state: do not swallow a key press.
        }
        return false;
    }

    // ---------- events ----------

    /// <summary>
    /// EvenBetterHandbook's static <c>Changed</c> event: its raising thread is not guaranteed (index builds run off-thread), so the
    /// handling (registration sync, which may close a window, and the dialog's dirty flag) is marshalled to the main thread.
    /// </summary>
    private static void OnChanged()
    {
        try
        {
            if (Environment.CurrentManagedThreadId == mainThreadId)
            {
                HandleChanged();
            }
            else if (capi is { } clientApi)
            {
                clientApi.Event.EnqueueMainThreadTask(HandleChanged, "betteruix-ebh-changed");
            }
        }
        catch (Exception ex)
        {
            logger?.VerboseDebug("[BetterUIX] EvenBetterHandbook skin: handling Changed failed: {0}", ex.Message);
        }
    }

    private static void HandleChanged()
    {
        try
        {
            Sync("changed");
            dialog?.MarkDirty();
        }
        catch (Exception ex)
        {
            logger?.VerboseDebug("[BetterUIX] EvenBetterHandbook skin: handling Changed failed: {0}", ex.Message);
        }
    }

    private static void OnLevelFinalize() => Sync("level finalize");

    private static void OnLeftWorld()
    {
        try
        {
            DropDialog();
        }
        catch (Exception ex)
        {
            logger?.Warning("[BetterUIX] EvenBetterHandbook skin: closing the handbook window on world leave failed: {0}", ex.Message);
        }
    }

    private static void DropDialog()
    {
        EbhHandbookDialog? d = dialog;
        dialog = null;
        if (d is null)
        {
            return;
        }
        if (d.IsOpened())
        {
            d.TryClose();
        }
        d.Dispose();
    }

    /// <summary>Unregisters, unsubscribes (EvenBetterHandbook's static <c>Changed</c> included) and drops the window. Safe to call repeatedly.</summary>
    public static void Dispose()
    {
        if (api is { } a && changedHandler is { } handler)
        {
            try
            {
                a.RemoveChanged(handler);
            }
            catch (Exception ex)
            {
                logger?.VerboseDebug("[BetterUIX] EvenBetterHandbook skin: unsubscribing from Changed failed: {0}", ex.Message);
            }
        }
        changedHandler = null;
        if (capi is { } clientApi)
        {
            try
            {
                clientApi.Event.LevelFinalize -= OnLevelFinalize;
                clientApi.Event.LeftWorld -= OnLeftWorld;
            }
            catch (Exception)
            {
                // The session's event bus may already be gone.
            }
        }
        DisposeRegistration();
        try
        {
            DropDialog();
        }
        catch (Exception ex)
        {
            logger?.VerboseDebug("[BetterUIX] EvenBetterHandbook skin: disposing the handbook window failed: {0}", ex.Message);
        }
        api = null;
        capi = null;
        logger = null;
        failed = false;
        registering = false;
        yieldLogged = false;
        lastActive = null;
    }
}
