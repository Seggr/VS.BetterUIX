namespace BetterUIX.Controls.Core;

/// <summary>
/// Whether a mouse release is a click on one element: the left button went down on it and comes up on it. Something dragged onto the element
/// and released there, or another button, is no click. The element passes on every press and release it is told about, also those beside
/// it. Pure.
/// </summary>
public sealed class UixClickLatch
{
    /// <summary>True from a left press on the element until the left button comes up again, wherever that is.</summary>
    public bool Pressed { get; private set; }

    /// <summary>A button went down.</summary>
    public void Down(bool left, bool inside)
    {
        if (left)
        {
            Pressed = inside;
        }
    }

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
