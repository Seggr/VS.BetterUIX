namespace BetterUIX.Controls.Core;

/// <summary>The visual interaction state, in CSS pseudo-class terms.</summary>
public enum UixInteractionState
{
    Normal,
    Hover,
    /// <summary>Pressed (CSS :active).</summary>
    Active,
    Focused,
    Disabled,
}

/// <summary>Keys that can activate a focused control.</summary>
public enum UixActivationKey
{
    Other,
    Enter,
    Space,
}

public enum UixKeyResult
{
    /// <summary>The key was not for this control; leave the event unhandled.</summary>
    Ignored,
    /// <summary>The key was consumed (e.g. Space pressed down) but did not activate yet.</summary>
    Consumed,
    /// <summary>The control was activated (clicked).</summary>
    Activated,
}

/// <summary>
/// Pure interaction state machine shared by all Uix elements: tracks hover, press, focus and disabled
/// flags and derives the single visual <see cref="State"/> with the priority
/// Disabled &gt; Active &gt; Hover &gt; Focused &gt; Normal. Also decides when a click/keypress activates.
/// Browser semantics: a click activates only when the press started on the element and is released
/// over it; Enter activates on key down, Space on key up.
/// </summary>
public sealed class UixInteractionStateMachine
{
    private bool keyboardPressed;

    public bool IsHovered { get; private set; }

    /// <summary>Pressed by pointer or by a held Space key.</summary>
    public bool IsPressed { get; private set; }

    public bool IsFocused { get; private set; }

    /// <summary>CSS :focus-visible: focused by keyboard (Tab) rather than by clicking.</summary>
    public bool IsFocusVisible { get; private set; }

    public bool IsDisabled { get; private set; }

    public UixInteractionState State
    {
        get
        {
            if (IsDisabled)
            {
                return UixInteractionState.Disabled;
            }
            if (IsPressed)
            {
                return UixInteractionState.Active;
            }
            if (IsHovered)
            {
                return UixInteractionState.Hover;
            }
            return IsFocused ? UixInteractionState.Focused : UixInteractionState.Normal;
        }
    }

    public void SetHovered(bool hovered) => IsHovered = hovered;

    public void SetDisabled(bool disabled)
    {
        IsDisabled = disabled;
        if (disabled)
        {
            IsPressed = false;
            keyboardPressed = false;
            Blur();
        }
    }

    /// <summary>Pointer pressed on the element. Returns false (and stays unpressed) when disabled.</summary>
    public bool PointerDown()
    {
        if (IsDisabled)
        {
            return false;
        }
        IsPressed = true;
        keyboardPressed = false;
        return true;
    }

    /// <summary>Pointer released anywhere. Returns true when this completes a click.</summary>
    public bool PointerUp(bool releasedInside)
    {
        bool activated = IsPressed && !keyboardPressed && releasedInside && !IsDisabled;
        if (!keyboardPressed)
        {
            IsPressed = false;
        }
        return activated;
    }

    /// <summary>Focus gained. <paramref name="viaPointer"/> suppresses the visible focus ring.</summary>
    public void Focus(bool viaPointer)
    {
        if (IsDisabled)
        {
            return;
        }
        IsFocused = true;
        IsFocusVisible = !viaPointer;
    }

    public void Blur()
    {
        IsFocused = false;
        IsFocusVisible = false;
        if (keyboardPressed)
        {
            keyboardPressed = false;
            IsPressed = false;
        }
    }

    public UixKeyResult KeyDown(UixActivationKey key)
    {
        if (IsDisabled || !IsFocused)
        {
            return UixKeyResult.Ignored;
        }
        switch (key)
        {
            case UixActivationKey.Enter:
                IsFocusVisible = true;
                return UixKeyResult.Activated;
            case UixActivationKey.Space:
                IsFocusVisible = true;
                IsPressed = true;
                keyboardPressed = true;
                return UixKeyResult.Consumed;
            default:
                return UixKeyResult.Ignored;
        }
    }

    public UixKeyResult KeyUp(UixActivationKey key)
    {
        if (key != UixActivationKey.Space || !keyboardPressed)
        {
            return UixKeyResult.Ignored;
        }
        keyboardPressed = false;
        IsPressed = false;
        return IsDisabled || !IsFocused ? UixKeyResult.Consumed : UixKeyResult.Activated;
    }
}
