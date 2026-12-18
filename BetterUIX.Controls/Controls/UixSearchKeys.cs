using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>What a key in a search field's editor does (<see cref="UixSearchKeys.Decide"/>).</summary>
public enum UixSearchKeyAction
{
    /// <summary>Not the field's: the editor handles it (typing, caret keys, Space).</summary>
    None,

    /// <summary>Raise the trailing action (<see cref="UixSearchInput.OnAction"/>: open or close its menu).</summary>
    ToggleAction,

    /// <summary>A navigation key for the open action menu (<see cref="UixSearchInput.ActionKeyHandler"/>).</summary>
    Menu,

    /// <summary>Close the open action menu (<see cref="UixSearchInput.OnActionDismiss"/>).</summary>
    CloseAction,

    /// <summary>Clear the field (<see cref="UixSearchInput.Clear"/>).</summary>
    Clear,
}

/// <summary>
/// Pure keyboard rule of <see cref="UixSearchInput"/> with a trailing action (its menu takes no focus: the editor keeps it and routes the
/// keys). While the action is active (its menu open): Alt+Up / Alt+Down toggle it closed, Escape closes it, Up / Down / Home / End /
/// PageUp / PageDown / Enter / keypad Enter / Tab go to the menu (it handles Tab by closing and letting the focus move on); every other key
/// stays with the editor. Otherwise Down (with or without Alt) raises the action when there is one, and Escape clears a non-empty field.
/// </summary>
public static class UixSearchKeys
{
    /// <summary>
    /// The action for key <paramref name="keyCode"/> (a <see cref="GlKeys"/> value) with Alt held (<paramref name="alt"/>), in a field that
    /// has a trailing action with a handler (<paramref name="hasAction"/>), whose action is active (<paramref name="actionActive"/>, its menu
    /// open) and that has text (<paramref name="hasText"/>).
    /// </summary>
    public static UixSearchKeyAction Decide(int keyCode, bool alt, bool hasAction, bool actionActive, bool hasText)
    {
        if (actionActive)
        {
            if (alt && keyCode is (int)GlKeys.Up or (int)GlKeys.Down)
            {
                return UixSearchKeyAction.ToggleAction;
            }
            return keyCode switch
            {
                (int)GlKeys.Escape => UixSearchKeyAction.CloseAction,
                (int)GlKeys.Up or (int)GlKeys.Down or (int)GlKeys.Home or (int)GlKeys.End or (int)GlKeys.PageUp or (int)GlKeys.PageDown
                    or (int)GlKeys.Enter or (int)GlKeys.KeypadEnter or (int)GlKeys.Tab => UixSearchKeyAction.Menu,
                _ => UixSearchKeyAction.None,
            };
        }
        if (hasAction && keyCode == (int)GlKeys.Down)
        {
            return UixSearchKeyAction.ToggleAction;
        }
        return keyCode == (int)GlKeys.Escape && hasText ? UixSearchKeyAction.Clear : UixSearchKeyAction.None;
    }
}
