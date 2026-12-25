namespace BetterUIX.Controls.Core;

/// <summary>
/// Whether a mouse release is a click on one element: the left button went down on it and comes up on it. Something dragged onto the element
/// and released there, or another button, is no click. The element passes on the presses and releases it is told about. Those are all
/// releases, but not all presses: <c>GuiComposer.OnMouseDown</c> stops at the element that handles one. So a press whose release got lost
/// would wait for the end of a later drag, unless the element calls <see cref="Cancel"/> while the mouse is beside it. Pure.
/// </summary>
public sealed class UixClickLatch
{
    /// <summary>True from a left press on the element until the left button comes up again, wherever that is, or <see cref="Cancel"/>.</summary>
    public bool Pressed { get; private set; }

    /// <summary>A button went down.</summary>
    public void Down(bool left, bool inside)
    {
        if (left)
        {
            Pressed = inside;
        }
    }

    /// <summary>The mouse is beside the element: a press on it no longer counts.</summary>
    public void Cancel() => Pressed = false;

    /// <summary>A button came up; true = that was a click on the element.</summary>
    public bool Up(bool left, bool inside)
    {
        if (!left)
        {
            return false;
        }
        bool click = Pressed && inside;
        Pressed = false;
        return click;
    }
}
