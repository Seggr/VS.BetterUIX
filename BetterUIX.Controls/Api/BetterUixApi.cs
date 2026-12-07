using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Api;

/// <summary>
/// The BetterUIX modder API (v<see cref="ApiVersion"/>) for mods that reference <c>BetterUIX.dll</c>: themed toasts, modals, the
/// active theme and style classes. Mods without a reference use the same features through the event bus (<see cref="BetterUixEvents"/>).
/// <para>
/// Every call is safe from any thread (work is marshalled to the main thread; toast ids are reserved up front) and never throws for
/// bad input: it returns 0 / false / null and logs a warning once. Toasts and modals need a running in-game client session
/// (<see cref="IsReady"/>); outside one (main menu, server side) the calls do nothing. Each mod is identified by its mod id and can only
/// dismiss its own toasts. Toasts are rate limited to <see cref="ToastsPerWindow"/> per <see cref="ToastWindowSeconds"/> s per mod and
/// can be switched off by the player (<c>AllowModToasts</c> in <c>ModConfig/betteruix-vanilla.json</c>).
/// </para>
/// </summary>
public static class BetterUixApi
{
    /// <summary>Bumped only for breaking changes; additions keep the version. Event bus replies carry it as <c>apiVersion</c>.</summary>
    public const int ApiVersion = 1;

    /// <summary>BetterUIX's mod id (for <c>api.ModLoader.IsModEnabled</c>).</summary>
    public const string ModId = "betteruix";

    /// <summary>Toasts a mod may show per <see cref="ToastWindowSeconds"/> (rolling window); more are dropped.</summary>
    public const int ToastsPerWindow = 8;

    public const double ToastWindowSeconds = 10;

    /// <summary>Modals a mod may open per <see cref="ModalWindowSeconds"/> (rolling window); more are dropped.</summary>
    public const int ModalsPerWindow = 3;

    public const double ModalWindowSeconds = 10;

    private const string LogPrefix = "[BetterUIX API] ";

    private static readonly UixApiToastLedger Toasts = new();
    private static readonly UixApiRateLimiter ToastLimiter = new(ToastsPerWindow, ToastWindowSeconds);
    private static readonly UixApiRateLimiter ModalLimiter = new(ModalsPerWindow, ModalWindowSeconds);
    private static readonly HashSet<string> Warned = new(StringComparer.Ordinal);
    private static readonly List<UixModalHandle> Modals = new();
    private static readonly object Gate = new();
    private static volatile ICoreClientAPI? capi;
    private static volatile bool allowModToasts = true;
    private static UixRuntime? hookedRuntime;
    private static UixApiEventBus? bus;
    private static int nextModalId;

    /// <summary>True while an in-game client session is running with BetterUIX started (toasts and modals work).</summary>
    public static bool IsReady => capi is not null && UixRuntime.Current is not null;

    /// <summary>Whether the player allows mod toasts (<c>AllowModToasts</c>); false makes <see cref="ShowToast"/> return 0.</summary>
    public static bool ModToastsAllowed => allowModToasts;

    /// <summary>The active theme (the default dark theme outside a session). Read colours from <see cref="UixTheme.Colors"/>.</summary>
    public static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>The active theme's name.</summary>
    public static string CurrentThemeName => CurrentTheme.Name ?? string.Empty;

    /// <summary>
    /// Raised on the main thread after the player switched the theme. Subscribe in <c>StartClientSide</c>; subscriptions are cleared
    /// when the session ends. Handler exceptions are logged.
    /// </summary>
    public static event Action<UixTheme>? ThemeChanged;

    // ---------------------------------------------------------------- Toasts

    /// <summary>
    /// Shows a toast for <paramref name="modId"/> and returns its id (for <see cref="DismissToast"/>), or 0 when it was not shown
    /// (not ready, invalid mod id or request, disabled by the player, rate limited). With a <see cref="UixToastRequest.Group"/> the
    /// mod's toast of that group is replaced in place when still on screen, and the same id is returned.
    /// </summary>
    public static int ShowToast(string modId, UixToastRequest request) => ShowToastCore(modId, request, null, out _);

    /// <summary>Starts the leave animation of the mod's toast <paramref name="id"/>; false for an unknown id or another mod's toast.</summary>
    public static bool DismissToast(string modId, int id)
    {
        if (capi is null || !UixApiValidation.TryNormalizeModId(modId, out string mod) || !Toasts.TryRemove(mod, id, out int stackId))
        {
            return false;
        }
        DismissOnScreen(new[] { stackId });
        return true;
    }

    /// <summary>Dismisses the mod's toasts of <paramref name="group"/>.</summary>
    public static void DismissGroup(string modId, string group) => DismissGroupCore(modId, group);

    /// <summary>Dismisses every toast of the mod.</summary>
    public static void DismissAllFrom(string modId) => DismissAllCore(modId);

    // ---------------------------------------------------------------- Modals

    /// <summary>
    /// Opens a themed modal for <paramref name="modId"/> (see <see cref="UixModalOptions"/>; title and body are cut to the API limits,
    /// at most <see cref="UixApiValidation.MaxModalActions"/> actions, callback exceptions are logged). Returns a handle, or null when
    /// not ready, invalid or rate limited (<see cref="ModalsPerWindow"/> per <see cref="ModalWindowSeconds"/> s per mod).
    /// </summary>
    public static UixModalHandle? OpenModal(string modId, UixModalOptions options)
    {
        if (!Admit(modId, ModalLimiter, "modals", out string mod, out _))
        {
            return null;
        }
        if (options is null)
        {
            WarnOnce("modal-null:" + mod, "Mod '{0}' called OpenModal without options; ignored.", mod);
            return null;
        }
        UixModalHandle handle = NewModalHandle(mod);
        UixModalOptions safe = Sanitize(options, mod, handle);
        Open(handle, safe);
        return handle;
    }

    // ---------------------------------------------------------------- Styles

    /// <summary>
    /// The API class name <c>{modId}:{name}</c> (mod id normalised to lower case). Returns <see cref="string.Empty"/> (never throws)
    /// when <paramref name="modId"/> is not a valid mod id (<see cref="UixApiValidation.TryNormalizeModId"/>) or the resulting name is
    /// not a valid API class name (<see cref="UixApiValidation.IsValidClassName"/>).
    /// </summary>
    public static string StyleClassName(string modId, string name)
    {
        if (!UixApiValidation.TryNormalizeModId(modId, out string mod) || string.IsNullOrEmpty(name))
        {
            return string.Empty;
        }
        string className = UixApiValidation.ClassName(mod, name);
        return UixApiValidation.IsValidClassName(mod, className) ? className : string.Empty;
    }

    /// <summary>
    /// Registers style class <paramref name="className"/> for <paramref name="modId"/>. The name must be <c>{modId}:{name}</c>
    /// (name of a-z, 0-9, <c>.</c>, <c>-</c>, <c>_</c>; see <see cref="UixApiValidation.IsValidClassName"/>), so a mod can never replace
    /// a built-in class or another mod's. Registering again replaces the mod's class. API classes survive
    /// <see cref="UixStyleRegistry.ResetToBuiltIns"/>. Works anytime (no session needed). Returns false for invalid input.
    /// </summary>
    public static bool RegisterStyle(string modId, string className, Func<UixTheme, UixStateStyles> build)
    {
        if (!TryStyleArgs(modId, className, out string mod))
        {
            return false;
        }
        if (build is null)
        {
            WarnOnce("style-null:" + mod + className, "Mod '{0}' registered style '{1}' without a build function; ignored.", mod, className);
            return false;
        }
        string name = className;
        UixStyleRegistry.RegisterRetained(mod, name, theme =>
        {
            try
            {
                return build(theme);
            }
            catch (Exception ex)
            {
                WarnOnce("style-fail:" + name, "Style '{0}' failed to build ({1}); drawing the card style instead.", name, ex.Message);
                return UixCardStyles.Card(theme, raised: false);
            }
        });
        return true;
    }

    /// <summary>
    /// Registers a data-defined class (<see cref="UixStyleDocument"/>, e.g. parsed with <c>UixVisualJson</c>) for <paramref name="modId"/>;
    /// <see cref="UixStyleDocument.Name"/> follows the same <c>{modId}:{name}</c> rule. A base class, when named, must already be
    /// registered (it is captured now). Returns false for invalid input.
    /// </summary>
    public static bool RegisterStyle(string modId, UixStyleDocument document)
    {
        if (document is null)
        {
            return false;
        }
        if (!TryStyleArgs(modId, document.Name, out string mod))
        {
            return false;
        }
        UixVariant? baseVariant = null;
        if (document.Base is { } baseName && !UixStyleRegistry.TryGet(baseName, out baseVariant))
        {
            WarnOnce("style-base:" + document.Name, "Style '{0}' of mod '{1}' names unknown base class '{2}'; ignored.", document.Name, mod, baseName);
            return false;
        }
        return RegisterStyle(mod, document.Name, theme => document.Resolve(theme, baseVariant?.Resolve(theme)));
    }

    /// <summary>Removes every style class the mod registered through the API; returns how many.</summary>
    public static int UnregisterStyles(string modId)
        => UixApiValidation.TryNormalizeModId(modId, out string mod) ? UixStyleRegistry.RemoveRetained(mod) : 0;

    /// <summary>The style class names the mod registered through the API.</summary>
    public static IReadOnlyList<string> RegisteredStyles(string modId)
        => UixApiValidation.TryNormalizeModId(modId, out string mod) ? UixStyleRegistry.RetainedNames(mod) : Array.Empty<string>();

    // ---------------------------------------------------------------- Lifecycle (BetterUIX only)

    /// <summary>Starts the API for a client session (BetterUixModSystem.StartClientSide, after the runtime started).</summary>
    internal static void Start(ICoreClientAPI api, bool modToastsAllowed)
    {
        ArgumentNullException.ThrowIfNull(api);
        Stop();
        allowModToasts = modToastsAllowed;
        hookedRuntime = UixRuntime.Current;
        if (hookedRuntime is not null)
        {
            hookedRuntime.ThemeChanged += OnRuntimeThemeChanged;
        }
        capi = api;
        bus = new UixApiEventBus(api);
    }

    /// <summary>Ends the session: the event bus goes inert, records and subscriptions are dropped (style classes stay).</summary>
    internal static void Stop()
    {
        bus?.Dispose();
        bus = null;
        if (hookedRuntime is not null)
        {
            hookedRuntime.ThemeChanged -= OnRuntimeThemeChanged;
            hookedRuntime = null;
        }
        capi = null;
        Toasts.Clear();
        ToastLimiter.Reset();
        ModalLimiter.Reset();
        lock (Gate)
        {
            foreach (UixModalHandle handle in Modals)
            {
                handle.MarkFinished();
            }
            Modals.Clear();
            Warned.Clear();
        }
        ThemeChanged = null;
    }

    /// <summary>Runs <paramref name="action"/> now on the main thread, else queues it there (dropped when the session ends first).</summary>
    internal static void RunOnMainThread(Action action, string code)
    {
        ICoreClientAPI? api = capi;
        if (api is null)
        {
            return;
        }
        if (Environment.CurrentManagedThreadId == RuntimeEnv.MainThreadId)
        {
            Guard(api, action, code);
            return;
        }
        api.Event.EnqueueMainThreadTask(() =>
        {
            if (ReferenceEquals(capi, api))
            {
                Guard(api, action, code);
            }
        }, code);
    }

    // ---------------------------------------------------------------- Cores shared with the event bus

    /// <summary>
    /// Shows a toast (see <see cref="ShowToast"/>); <paramref name="clickEvent"/> (already validated) is pushed on click.
    /// <paramref name="error"/> is a <see cref="BetterUixEvents"/> error code when 0 is returned.
    /// </summary>
    internal static int ShowToastCore(string? modId, UixToastRequest? request, string? clickEvent, out string? error)
    {
        if (capi is null || UixRuntime.Current is null)
        {
            error = BetterUixEvents.ErrorNotReady;
            return 0;
        }
        if (!UixApiValidation.TryNormalizeModId(modId, out string mod))
        {
            WarnOnce("modid:" + modId, "Rejected a toast with invalid mod id '{0}'.", modId ?? "(null)");
            error = BetterUixEvents.ErrorInvalidModId;
            return 0;
        }
        if (request is null || (IsBlank(request.Title) && IsBlank(request.TitleLangKey) && IsBlank(request.Body) && IsBlank(request.BodyLangKey)))
        {
            WarnOnce("toast-empty:" + mod, "Mod '{0}' sent a toast without title or body; ignored.", mod);
            error = BetterUixEvents.ErrorInvalidRequest;
            return 0;
        }
        if (!allowModToasts)
        {
            WarnOnce("toast-off:" + mod, "Toasts of mod '{0}' are suppressed (AllowModToasts is off).", mod);
            error = BetterUixEvents.ErrorDisabled;
            return 0;
        }
        if (!Admit(mod, ToastLimiter, "toasts", out _, out error))
        {
            return 0;
        }

        // Snapshot the request (the caller may reuse its objects).
        UixFeedbackTone tone = Enum.IsDefined(request.Tone) ? request.Tone : UixFeedbackTone.Info;
        string? title = request.Title;
        string? body = request.Body;
        string? titleKey = request.TitleLangKey;
        string? bodyKey = request.BodyLangKey;
        object[]? args = request.Args is null ? null : (object[])request.Args.Clone();
        float life = UixApiValidation.ClampLife(request.LifeSeconds);
        UixIcon? icon = request.Icon is { } i && Enum.IsDefined(i) ? i : null;
        Action? onClick = request.OnClick;
        string? group = UixApiValidation.NormalizeGroup(request.Group);

        int apiId = Toasts.Reserve(mod, group, out _);
        RunOnMainThread(() =>
        {
            ICoreClientAPI? api = capi;
            UixApiToastRecord? record = Toasts.Get(apiId);
            if (api is null || record is null)
            {
                return; // dismissed (or session ended) before it was shown
            }
            Toasts.Prune(UixToasts.IsLive, apiId);
            string shownTitle = UixApiValidation.Truncate(UixApiText.Resolve(title, titleKey, args, LangGet), UixApiValidation.MaxTitleLength);
            string shownBody = UixApiValidation.Truncate(UixApiText.Resolve(body, bodyKey, args, LangGet), UixApiValidation.MaxToastBodyLength);
            Action? click = onClick is null && clickEvent is null ? null : () => OnToastClicked(api, apiId, mod, onClick, clickEvent);
            if (record.StackId != 0 && UixToasts.Update(record.StackId, tone, shownTitle, shownBody, life, icon, click))
            {
                return;
            }
            Toasts.Bind(apiId, UixToasts.Show(api, tone, shownTitle, shownBody, life, icon, click));
        }, "betteruix-api-toast");
        error = null;
        return apiId;
    }

    /// <summary>Dismisses the mod's toasts of <paramref name="group"/>; returns how many records were dropped.</summary>
    internal static int DismissGroupCore(string? modId, string? group)
    {
        string? g = UixApiValidation.NormalizeGroup(group);
        if (capi is null || g is null || !UixApiValidation.TryNormalizeModId(modId, out string mod))
        {
            return 0;
        }
        IReadOnlyList<int> stackIds = Toasts.RemoveGroup(mod, g);
        DismissOnScreen(stackIds);
        return stackIds.Count;
    }

    /// <summary>Dismisses every toast of the mod; returns how many records were dropped.</summary>
    internal static int DismissAllCore(string? modId)
    {
        if (capi is null || !UixApiValidation.TryNormalizeModId(modId, out string mod))
        {
            return 0;
        }
        IReadOnlyList<int> stackIds = Toasts.RemoveMod(mod);
        DismissOnScreen(stackIds);
        return stackIds.Count;
    }

    /// <summary>Opens a modal from an event bus request; action / close events are pushed back on the bus. Returns the modal id or 0.</summary>
    internal static int OpenModalFromBus(UixApiModalMessage message, out string? error)
    {
        if (capi is null || UixRuntime.Current is null)
        {
            error = BetterUixEvents.ErrorNotReady;
            return 0;
        }
        if (!UixApiValidation.TryNormalizeModId(message.ModId, out string mod))
        {
            WarnOnce("modid:" + message.ModId, "Rejected a modal with invalid mod id '{0}'.", message.ModId ?? "(null)");
            error = BetterUixEvents.ErrorInvalidModId;
            return 0;
        }
        string title = UixApiValidation.Truncate(UixApiText.Resolve(message.Title, message.TitleLangKey, message.Args, LangGet), UixApiValidation.MaxTitleLength);
        string body = UixApiValidation.Truncate(UixApiText.Resolve(message.Body, message.BodyLangKey, message.Args, LangGet), UixApiValidation.MaxModalBodyLength);
        if (title.Length == 0 && body.Length == 0)
        {
            WarnOnce("modal-empty:" + mod, "Mod '{0}' sent a modal without title or body; ignored.", mod);
            error = BetterUixEvents.ErrorInvalidRequest;
            return 0;
        }
        if (!Admit(mod, ModalLimiter, "modals", out _, out error))
        {
            return 0;
        }

        UixModalHandle handle = NewModalHandle(mod);
        var actions = new List<UixModalAction>();
        for (int i = 0; i < message.Actions.Count; i++)
        {
            UixApiModalActionMessage a = message.Actions[i];
            int index = i;
            actions.Add(new UixModalAction(a.Text, a.Variant, a.Icon, () =>
            {
                if (a.Event is not null)
                {
                    Push(a.Event, UixApiEventCodec.ModalActionPayload(handle.Id, mod, index, a.Text));
                }
                return a.Closes;
            }));
        }
        if (actions.Count == 0)
        {
            actions.Add(new UixModalAction(Lang.Get("betteruix:api-modal-ok"), UixButtonVariant.Primary));
        }
        string? closeEvent = message.CloseEvent;
        var options = new UixModalOptions
        {
            Title = title,
            Body = body,
            Icon = message.Icon ?? UixIcon.Layers,
            Actions = actions,
            OnClosed = closeEvent is null ? null : reason => Push(closeEvent, UixApiEventCodec.ModalClosePayload(handle.Id, mod, reason)),
        };
        Open(handle, Sanitize(options, mod, handle));
        return handle.Id;
    }

    // ---------------------------------------------------------------- Helpers

    private static bool Admit(string? modId, UixApiRateLimiter limiter, string what, out string mod, out string? error)
    {
        mod = string.Empty;
        if (capi is null || UixRuntime.Current is null)
        {
            error = BetterUixEvents.ErrorNotReady;
            return false;
        }
        if (!UixApiValidation.TryNormalizeModId(modId, out mod))
        {
            WarnOnce("modid:" + modId, "Rejected a request with invalid mod id '{0}'.", modId ?? "(null)");
            error = BetterUixEvents.ErrorInvalidModId;
            return false;
        }
        if (!limiter.TryAcquire(mod, Now(), out bool report))
        {
            if (report)
            {
                capi?.Logger.Warning(LogPrefix + "Mod '{0}' sent more than {1} {2} in {3} s; the extra ones are dropped.",
                    mod, limiter.MaxPerWindow, what, limiter.WindowSeconds);
            }
            error = BetterUixEvents.ErrorRateLimited;
            return false;
        }
        error = null;
        return true;
    }

    private static bool TryStyleArgs(string? modId, string? className, out string mod)
    {
        if (!UixApiValidation.TryNormalizeModId(modId, out mod))
        {
            WarnOnce("modid:" + modId, "Rejected a style registration with invalid mod id '{0}'.", modId ?? "(null)");
            return false;
        }
        if (!UixApiValidation.IsValidClassName(mod, className))
        {
            WarnOnce("style-name:" + className, "Mod '{0}' style class '{1}' is invalid: API classes are named '{0}:<name>' (a-z, 0-9, '.', '-', '_').",
                mod, className ?? "(null)");
            return false;
        }
        return true;
    }

    private static UixModalHandle NewModalHandle(string mod)
    {
        var handle = new UixModalHandle(Interlocked.Increment(ref nextModalId), mod);
        lock (Gate)
        {
            Modals.Add(handle);
        }
        return handle;
    }

    private static void Open(UixModalHandle handle, UixModalOptions options)
    {
        RunOnMainThread(() =>
        {
            ICoreClientAPI? api = capi;
            if (api is null || handle.CloseRequested)
            {
                Forget(handle);
                return;
            }
            UixModalDialog? dialog = UixModalDialog.Open(api, options);
            handle.Attach(dialog);
            if (dialog is null)
            {
                Forget(handle);
            }
        }, "betteruix-api-modal");
    }

    private static void Forget(UixModalHandle handle)
    {
        handle.MarkFinished();
        lock (Gate)
        {
            Modals.Remove(handle);
        }
    }

    /// <summary>A copy of <paramref name="options"/> with API limits applied and every mod callback guarded.</summary>
    private static UixModalOptions Sanitize(UixModalOptions options, string mod, UixModalHandle handle)
    {
        var actions = new List<UixModalAction>();
        if (options.Actions is not null)
        {
            foreach (UixModalAction a in options.Actions)
            {
                if (actions.Count >= UixApiValidation.MaxModalActions)
                {
                    break;
                }
                if (a is null)
                {
                    continue;
                }
                Func<bool>? click = a.OnClick;
                actions.Add(a with
                {
                    Text = UixApiValidation.Truncate(a.Text, UixApiValidation.MaxActionTextLength),
                    OnClick = click is null ? null : () =>
                    {
                        try
                        {
                            return click();
                        }
                        catch (Exception ex)
                        {
                            capi?.Logger.Error(LogPrefix + "Modal action of mod '{0}' failed: {1}", mod, ex);
                            return true;
                        }
                    },
                });
            }
        }
        Action<UixModalCloseReason>? closed = options.OnClosed;
        return new UixModalOptions
        {
            Title = UixApiValidation.Truncate(options.Title, UixApiValidation.MaxTitleLength),
            Icon = Enum.IsDefined(options.Icon) ? options.Icon : UixIcon.Layers,
            Width = options.Width,
            Body = options.Body is null ? null : UixApiValidation.Truncate(options.Body, UixApiValidation.MaxModalBodyLength),
            ComposeBody = options.ComposeBody,
            BodyHeight = options.BodyHeight,
            MaxBodyHeight = options.MaxBodyHeight,
            Actions = actions,
            FocusKey = options.FocusKey,
            CloseOnBackdrop = options.CloseOnBackdrop,
            Draggable = options.Draggable,
            OnClosed = reason =>
            {
                Forget(handle);
                try
                {
                    closed?.Invoke(reason);
                }
                catch (Exception ex)
                {
                    capi?.Logger.Error(LogPrefix + "Modal close handler of mod '{0}' failed: {1}", mod, ex);
                }
            },
        };
    }

    private static void OnToastClicked(ICoreClientAPI api, int apiId, string mod, Action? onClick, string? clickEvent)
    {
        Toasts.TryRemove(mod, apiId, out _);
        if (onClick is not null)
        {
            try
            {
                onClick();
            }
            catch (Exception ex)
            {
                api.Logger.Error(LogPrefix + "Toast click handler of mod '{0}' failed: {1}", mod, ex);
            }
        }
        if (clickEvent is not null)
        {
            Push(clickEvent, UixApiEventCodec.ClickPayload(apiId, mod));
        }
    }

    private static void DismissOnScreen(IReadOnlyList<int> stackIds)
    {
        bool any = false;
        foreach (int id in stackIds)
        {
            any |= id != 0;
        }
        if (!any)
        {
            return;
        }
        int[] ids = new int[stackIds.Count];
        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = stackIds[i];
        }
        RunOnMainThread(() =>
        {
            foreach (int id in ids)
            {
                if (id != 0)
                {
                    UixToasts.Dismiss(id);
                }
            }
        }, "betteruix-api-toast-dismiss");
    }

    private static void OnRuntimeThemeChanged(UixTheme theme)
    {
        ICoreClientAPI? api = capi;
        if (ThemeChanged is { } handlers)
        {
            foreach (Delegate d in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<UixTheme>)d)(theme);
                }
                catch (Exception ex)
                {
                    api?.Logger.Error(LogPrefix + "A ThemeChanged handler failed: {0}", ex);
                }
            }
        }
        Push(BetterUixEvents.ThemeChanged, UixApiEventCodec.ThemeChangedPayload(theme));
    }

    private static void Push(string eventName, Vintagestory.API.Datastructures.TreeAttribute payload)
    {
        ICoreClientAPI? api = capi;
        if (api is null)
        {
            return;
        }
        try
        {
            api.Event.PushEvent(eventName, payload);
        }
        catch (Exception ex)
        {
            api.Logger.Error(LogPrefix + "A listener of event '{0}' failed: {1}", eventName, ex);
        }
    }

    private static void Guard(ICoreClientAPI api, Action action, string code)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            api.Logger.Error(LogPrefix + "{0} failed: {1}", code, ex);
        }
    }

    private static void WarnOnce(string key, string format, params object?[] args)
    {
        ICoreClientAPI? api = capi;
        lock (Gate)
        {
            if (!Warned.Add(key))
            {
                return;
            }
        }
        api?.Logger.Warning(LogPrefix + format, args!);
    }

    private static string LangGet(string key, object[] args) => Lang.Get(key, args);

    private static bool IsBlank(string? text) => string.IsNullOrWhiteSpace(text);

    private static double Now() => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
}
