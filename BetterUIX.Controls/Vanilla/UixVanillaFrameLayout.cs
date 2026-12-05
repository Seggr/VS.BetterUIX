using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>Unscaled geometry of the BetterUIX waypoint dialogs (pure; the mod composes from it).</summary>
public static class UixWaypointDialogLayout
{
    /// <summary>Width of the content column (vanilla's button row is 360 wide).</summary>
    public const double ContentWidth = 360;

    /// <summary>Padding between the card edge and the content (<see cref="UixDialogShellLayout.Padding"/>).</summary>
    public const double Padding = UixDialogShellLayout.Padding;

    /// <summary>Title bar height (<see cref="UixDialogShellLayout.TitleBarHeight"/>).</summary>
    public const double TitleBarHeight = UixDialogShellLayout.TitleBarHeight;

    /// <summary>The first row starts here, just under the title bar (<see cref="UixDialogShellLayout.ContentTop"/>).</summary>
    public const double ContentTop = UixDialogShellLayout.ContentTop;

    public const double CloseSize = 20;

    public const double CloseRightInset = 4;

    /// <summary>Width of the left label column in the Name row.</summary>
    public const double LabelWidth = 100;

    /// <summary>Vertical gap between rows.</summary>
    public const double RowGap = 10;

    /// <summary>Gap between a section label and its picker.</summary>
    public const double LabelGap = 6;

    /// <summary>Colour swatch size (vanilla 22).</summary>
    public const float ColorCell = 22f;

    public const float ColorGap = 6f;

    /// <summary>Icon cell size (vanilla 27).</summary>
    public const float IconCell = 30f;

    public const float IconGap = 4f;

    /// <summary>Footer button width (vanilla 100).</summary>
    public const double ButtonWidth = 100;

    /// <summary>Dialog width: content plus padding on both sides.</summary>
    public static double DialogWidth => ContentWidth + 2 * Padding;
}

/// <summary>
/// Pure geometry and gating of the BetterUIX world map frame (dialog mode of vanilla <c>GuiDialogWorldMap</c>).
/// </summary>
public static class UixWorldMapFrameLayout
{
    /// <summary>The composer key of the world map in dialog mode (vanilla <c>"worldmap" + EnumDialogType.Dialog</c>).</summary>
    public const string DialogComposerKey = "worldmapDialog";

    /// <summary>The minimap composer key — never restyled.</summary>
    public const string HudComposerKey = "worldmapHUD";

    /// <summary>Unscaled distance the map well is drawn outside the map bounds (the map covers its own bounds).</summary>
    public const float InsetOutset = 3f;

    /// <summary>Vanilla <c>GuiElementDialogTitleBar.unscaledCloseIconSize</c>.</summary>
    public const float VanillaCloseIconSize = 15f;

    /// <summary>Whether a composer with this name gets the BetterUIX frame (ordinal, exact).</summary>
    public static bool IsWorldMapDialog(string? dialogName)
        => string.Equals(dialogName, DialogComposerKey, StringComparison.Ordinal);

    /// <summary>
    /// The close-icon hit rect of vanilla's title bar, relative to the bar (render px): vanilla
    /// <c>closeIconRect = (W − s(15) − s(12), s(5), s(17), s(17))</c>.
    /// </summary>
    public static UixRect CloseIconRect(double outerWidth, float scale)
    {
        float s = SanitizeScale(scale);
        float icon = VanillaCloseIconSize * s;
        float box = (VanillaCloseIconSize + 2f) * s;
        return new UixRect((float)outerWidth - icon - 12f * s, 5f * s, box, box);
    }

    /// <summary>
    /// The menu-icon hit rect of vanilla's title bar, relative to the bar (render px): vanilla
    /// <c>menuIconRect = (W − s(15) − s(17) − s(20), s(6), s(15), s(15))</c>.
    /// </summary>
    public static UixRect MenuIconRect(double outerWidth, float scale)
    {
        float s = SanitizeScale(scale);
        float icon = VanillaCloseIconSize * s;
        float box = (VanillaCloseIconSize + 2f) * s;
        return new UixRect((float)outerWidth - icon - box - 20f * s, 6f * s, icon, icon);
    }

    /// <summary>Vanilla title-bar list menu value for "Fixed" (<c>GuiElementDialogTitleBar</c> menu index 0).</summary>
    public const string FixedMenuValue = "auto";

    /// <summary>Vanilla title-bar list menu value for "Movable" (menu index 1).</summary>
    public const string MovableMenuValue = "manual";

    /// <summary>The vanilla menu value that selecting Fixed / Movable passes to the title bar's selection handler.</summary>
    public static string MenuValueFor(bool movable) => movable ? MovableMenuValue : FixedMenuValue;

    /// <summary>The vanilla list menu index of Fixed (0) / Movable (1).</summary>
    public static int MenuIndexFor(bool movable) => movable ? 1 : 0;

    private static float SanitizeScale(float scale) => float.IsFinite(scale) && scale > 0f ? scale : 1f;
}
