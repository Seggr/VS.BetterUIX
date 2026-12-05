namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The shared compact spacing of every BetterUIX replacement window (container, creature contents, quern, barrel,
/// firepit, recipe selector, tool mode, waypoint dialogs). Vanilla pads its dialogs by 20, uses a 31-unit title bar and
/// starts the content 50 below the dialog top; BetterUIX windows use a tighter frame so the content (slots, gauges,
/// forms) fills more of the window. All values are unscaled GUI units. The playground mirrors these constants.
/// </summary>
public static class UixDialogShellLayout
{
    /// <summary>Padding between the window edge and its content (vanilla <c>ElementToDialogPadding</c> is 20).</summary>
    public const float Padding = 10f;

    /// <summary>Height of the themed title bar (vanilla <c>GuiStyle.TitleBarHeight</c> is 31).</summary>
    public const float TitleBarHeight = 26f;

    /// <summary>Gap between the bottom of the title bar and the first content row.</summary>
    public const float ContentGap = 6f;

    /// <summary>Dialog-relative y of the first content row (title bar + gap; vanilla 50).</summary>
    public const float ContentTop = TitleBarHeight + ContentGap;

    /// <summary>
    /// Padding of the subtle inset well around a slot / recipe grid, measured to the visible slots (vanilla's bevelled
    /// inset uses 6).
    /// </summary>
    public const float InsetPadding = 4f;
}
