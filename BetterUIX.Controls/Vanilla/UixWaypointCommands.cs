using System;
using System.Globalization;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The chat commands the vanilla waypoint dialogs send (VSEssentials 1.22.7 <c>GuiDialogAddWayPoint.OnSave</c>,
/// <c>GuiDialogEditWayPoint.onSave</c> / <c>onDelete</c>), reproduced character for character so the BetterUIX
/// dialogs talk to the server exactly like vanilla. Like vanilla nothing is escaped or trimmed: the name is appended
/// as typed (the server takes the rest of the line), <c>null</c> parts format as empty, booleans format as
/// <c>True</c> / <c>False</c>, coordinates with the invariant culture and colours as <c>#RRGGBB</c>.
/// </summary>
public static class UixWaypointCommands
{
    /// <summary>Vanilla's format string for adding a waypoint at a position.</summary>
    public const string AddFormat = "/waypoint addati {0} ={1} ={2} ={3} {4} {5} {6}";

    /// <summary>Vanilla's format string for modifying a waypoint.</summary>
    public const string ModifyFormat = "/waypoint modify {0} {1} {2} {3} {4}";

    /// <summary>
    /// <c>/waypoint addati {icon} ={x} ={y} ={z} {pinned} {color} {name}</c>. Coordinates use
    /// <see cref="CultureInfo.InvariantCulture"/> (vanilla: <c>GlobalConstants.DefaultCultureInfo</c>);
    /// <paramref name="colorHex"/> is passed through (vanilla keeps the selected colour as a hex string).
    /// </summary>
    public static string Add(string? icon, double x, double y, double z, bool pinned, string? colorHex, string? name)
        => string.Format(AddFormat,
            icon,
            x.ToString(CultureInfo.InvariantCulture),
            y.ToString(CultureInfo.InvariantCulture),
            z.ToString(CultureInfo.InvariantCulture),
            pinned,
            colorHex,
            name);

    /// <summary><c>/waypoint modify {index} {#RRGGBB} {icon} {pinned} {title}</c>.</summary>
    public static string Modify(int index, int color, string? icon, bool pinned, string? title)
        => string.Format(ModifyFormat, index, ColorHex(color), icon, pinned, title);

    /// <summary><c>/waypoint remove {index}</c>.</summary>
    public static string Remove(int index) => $"/waypoint remove {index}";

    /// <summary>
    /// <c>#RRGGBB</c> in upper-case hex from the low 24 bits (alpha ignored) — vanilla <c>ColorUtil.Int2Hex</c>.
    /// </summary>
    public static string ColorHex(int color)
        => $"#{(byte)(color >> 16):X2}{(byte)(color >> 8):X2}{(byte)color:X2}";

    /// <summary>Whether the Save button is enabled for <paramref name="name"/>: vanilla <c>name.Trim() != ""</c>.</summary>
    public static bool CanSave(string? name) => name is not null && name.Trim() != "";

    /// <summary>
    /// The key of a remembered name in vanilla's <c>waypoints-names.json</c> (<c>GuiDialogAddWayPoint.GetSavedWaypointKey</c>):
    /// <c>{icon}-{colorHex}</c>.
    /// </summary>
    public static string SavedNameKey(string icon, string colorHex)
    {
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(colorHex);
        return icon + "-" + colorHex;
    }

    /// <summary>The language key vanilla uses to suggest a name: <c>wpSuggestion-{icon}</c> or <c>wpSuggestion-{icon}-{colorHex}</c>.</summary>
    public static string SuggestionKey(string? icon, string? colorHex = null)
        => colorHex is null ? "wpSuggestion-" + icon : "wpSuggestion-" + icon + "-" + colorHex;
}
