using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace BetterUIX.Api;

/// <summary>
/// The event bus side of the modder API (<see cref="BetterUixEvents"/>): listens to the request events for one client session and
/// answers by writing into the pushed tree. The game has no way to unregister a bus listener, so <see cref="Dispose"/> makes the
/// listeners inert instead (the session's event manager drops them with the world). Created by <see cref="BetterUixApi.Start"/>.
/// </summary>
internal sealed class UixApiEventBus : IDisposable
{
    private readonly ICoreClientAPI capi;
    private volatile bool active = true;

    public UixApiEventBus(ICoreClientAPI capi)
    {
        this.capi = capi;
        IEventAPI events = capi.Event;
        events.RegisterEventBusListener(OnToast, 0.5, BetterUixEvents.Toast);
        events.RegisterEventBusListener(OnDismiss, 0.5, BetterUixEvents.ToastDismiss);
        events.RegisterEventBusListener(OnModal, 0.5, BetterUixEvents.Modal);
        events.RegisterEventBusListener(OnTheme, 0.5, BetterUixEvents.Theme);
    }

    public void Dispose() => active = false;

    private void OnToast(string eventName, ref EnumHandling handling, IAttribute data)
    {
        if (!active || data is not ITreeAttribute tree)
        {
            return;
        }
        try
        {
            UixApiToastMessage message = UixApiEventCodec.ReadToast(tree);
            int id = BetterUixApi.ShowToastCore(message.ModId, message.Request, message.ClickEvent, out string? error);
            UixApiEventCodec.WriteResult(tree, id, error);
        }
        catch (Exception ex)
        {
            capi.Logger.Error("[BetterUIX API] Handling event '{0}' failed: {1}", eventName, ex);
        }
    }

    private void OnDismiss(string eventName, ref EnumHandling handling, IAttribute data)
    {
        if (!active || data is not ITreeAttribute tree)
        {
            return;
        }
        try
        {
            UixApiDismissMessage message = UixApiEventCodec.ReadDismiss(tree);
            bool dismissed;
            string? error = null;
            if (!UixApiValidation.TryNormalizeModId(message.ModId, out string mod))
            {
                dismissed = false;
                error = BetterUixEvents.ErrorInvalidModId;
            }
            else if (message.All)
            {
                dismissed = BetterUixApi.DismissAllCore(mod) > 0;
            }
            else if (message.Group is not null)
            {
                dismissed = BetterUixApi.DismissGroupCore(mod, message.Group) > 0;
            }
            else if (message.Id != 0)
            {
                dismissed = BetterUixApi.DismissToast(mod, message.Id);
            }
            else
            {
                dismissed = false;
                error = BetterUixEvents.ErrorInvalidRequest;
            }
            UixApiEventCodec.WriteResult(tree, null, error);
            tree.SetBool(BetterUixEvents.KeyDismissed, dismissed);
        }
        catch (Exception ex)
        {
            capi.Logger.Error("[BetterUIX API] Handling event '{0}' failed: {1}", eventName, ex);
        }
    }

    private void OnModal(string eventName, ref EnumHandling handling, IAttribute data)
    {
        if (!active || data is not ITreeAttribute tree)
        {
            return;
        }
        try
        {
            UixApiModalMessage message = UixApiEventCodec.ReadModal(tree);
            int id = BetterUixApi.OpenModalFromBus(message, out string? error);
            UixApiEventCodec.WriteResult(tree, id, error);
        }
        catch (Exception ex)
        {
            capi.Logger.Error("[BetterUIX API] Handling event '{0}' failed: {1}", eventName, ex);
        }
    }

    private void OnTheme(string eventName, ref EnumHandling handling, IAttribute data)
    {
        if (!active || data is not ITreeAttribute tree)
        {
            return;
        }
        try
        {
            UixApiEventCodec.WriteTheme(tree, BetterUixApi.CurrentTheme);
        }
        catch (Exception ex)
        {
            capi.Logger.Error("[BetterUIX API] Handling event '{0}' failed: {1}", eventName, ex);
        }
    }
}
