namespace BetterUIX.Controls.Core;

/// <summary>Where one Escape key press goes (<see cref="UixEscapeRouting"/>).</summary>
public enum UixEscapeRoute
{
    /// <summary>Vanilla: the GUI manager asks every open dialog to close (<c>GuiDialog.OnEscapePressed</c>).</summary>
    Dialogs,

    /// <summary>The topmost open BetterUIX popup (select list, menu) closes; no dialog sees the key.</summary>
    Popup,
}

/// <summary>
/// Escape routing for converted vanilla dialogs (TODO-0150). Vanilla's GUI manager handles Escape before any dialog sees the key and
/// calls <c>OnEscapePressed</c> on EVERY open dialog, so a vanilla dialog hosting a BetterUIX popup (the handbook's category dropdown,
/// a text dialog's font-size dropdown, any future converted dialog) would close instead of the popup. The mod therefore asks this
/// router once per key press, before the dialogs: while a popup is open the press closes the topmost popup and nothing else (the
/// next press closes dialogs as usual). BetterUIX's own dialogs (showcase, modals) already close popups first; the result is the
/// same for them.
/// </summary>
public static class UixEscapeRouting
{
    /// <summary>The route of one Escape press: <paramref name="active"/> (a BetterUIX runtime and the routing hook are live) and a popup open.</summary>
    public static UixEscapeRoute Route(bool active, bool popupOpen)
        => active && popupOpen ? UixEscapeRoute.Popup : UixEscapeRoute.Dialogs;

    /// <summary>
    /// For the GUI manager's Escape (one call per key press, before the dialogs): closes the topmost open popup when
    /// <see cref="Route"/> says so. Returns true when the press was consumed (the dialogs must not see it).
    /// </summary>
    public static bool HandleGlobalEscape(bool active)
        => Route(active, active && UixPopups.AnyOpen) == UixEscapeRoute.Popup && UixPopups.HandleEscape();
}
