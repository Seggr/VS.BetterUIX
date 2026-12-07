using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Where the BetterUIX settings window sits on the main menu (main menu round 2, <see cref="UixVanillaUiConfig.ReplaceMainMenuSettings"/>).
/// </summary>
/// <param name="Area">The settings area (screen pixels): right of the button column, from <see cref="UixMainMenuSettingsLayout.Top"/> down to
/// <see cref="UixMainMenuSettingsLayout.BarGap"/> above the bottom bar.</param>
/// <param name="Width">Window width, unscaled (feed <see cref="UixSettingsWindowLayout.ComputeForSize"/>).</param>
/// <param name="Height">Window height, unscaled.</param>
/// <param name="Window">The window rectangle (screen pixels, whole pixels).</param>
/// <param name="Fits">True when the window lies inside the area.</param>
public readonly record struct UixMainMenuSettingsPlacement(UixRect Area, float Width, float Height, UixRect Window, bool Fits);

/// <summary>
/// Placement of the in-game settings window (<see cref="UixSettingsWindowLayout"/>) on the main menu (pure; playground mirror
/// <c>MAIN_MENU_SETTINGS</c> / <c>mainMenuSettingsLayout</c> in <c>playground/js/mainmenu-settings-consts.js</c>):
/// <list type="bullet">
/// <item>Area: from <see cref="ColumnGap"/> right of the sidebar (vanilla's 303 px column, scaled) to <see cref="Right"/> from the right
/// edge; from <see cref="Top"/> below the window top to <see cref="BarGap"/> above the bottom bar
/// (<see cref="UixMainMenuScreenLayout.BarHeight"/>). All gaps are unscaled (times the GUI scale).</item>
/// <item>Size (unscaled): the area, clamped to <see cref="MinWidth"/> x <see cref="MinHeight"/> .. <see cref="MaxWidth"/> x
/// <see cref="MaxHeight"/> (vanilla's main-menu dialog size; the in-game cap stays 880 x 600). The menu minimum is below the in-game
/// 640 so the window shrinks into the area at 1920 x 1080, GUI scale 2.</item>
/// <item>Position: centred in the area; a window wider than the area starts at the area's left edge (never in the gap next to the
/// buttons) unless that pushes it off the right screen edge, then it moves left just enough (screen edge 0 at most). Vertically
/// centred, clamped between the window top and the bar.</item>
/// </list>
/// </summary>
public static class UixMainMenuSettingsLayout
{
    /// <summary>Gap between the button column (sidebar width) and the area.</summary>
    public const float ColumnGap = 24f;

    /// <summary>Space above the area (from the window top).</summary>
    public const float Top = 24f;

    /// <summary>Space right of the area (to the window's right edge).</summary>
    public const float Right = 24f;

    /// <summary>Space between the area and the bottom bar.</summary>
    public const float BarGap = 24f;

    /// <summary>Largest window on the menu (vanilla's main-menu settings dialog is 950 x 740).</summary>
    public const float MaxWidth = 950f;

    public const float MaxHeight = 740f;

    /// <summary>Smallest window on the menu (it may then exceed a tiny area).</summary>
    public const float MinWidth = 560f;

    public const float MinHeight = 400f;

    /// <summary>The window size (unscaled) for an area of <paramref name="areaWidth"/> x <paramref name="areaHeight"/> (unscaled).</summary>
    public static (float Width, float Height) Size(float areaWidth, float areaHeight)
    {
        float w = float.IsFinite(areaWidth) ? areaWidth : MaxWidth;
        float h = float.IsFinite(areaHeight) ? areaHeight : MaxHeight;
        return (MathF.Floor(Math.Clamp(w, MinWidth, MaxWidth)), MathF.Floor(Math.Clamp(h, MinHeight, MaxHeight)));
    }

    /// <summary>
    /// The area and the window for a game window of <paramref name="windowWidth"/> x <paramref name="windowHeight"/> screen pixels at GUI
    /// scale <paramref name="scale"/> (&lt;= 0 / NaN → 1) with the sidebar <paramref name="sidebarWidth"/> screen pixels wide
    /// (non-finite / negative → 0).
    /// </summary>
    public static UixMainMenuSettingsPlacement Compute(float windowWidth, float windowHeight, float scale, float sidebarWidth)
    {
        float s = float.IsFinite(scale) && scale > 0f ? scale : 1f;
        float screenW = Positive(windowWidth);
        float screenH = Positive(windowHeight);
        float side = Positive(sidebarWidth);
        float barTop = screenH - Math.Min(screenH, UixMainMenuScreenLayout.BarHeight * s);
        float ax = side + ColumnGap * s;
        float ay = Top * s;
        var area = new UixRect(ax, ay, Math.Max(0f, screenW - Right * s - ax), Math.Max(0f, barTop - BarGap * s - ay));

        (float width, float height) = Size(area.Width / s, area.Height / s);
        float w = width * s;
        float h = height * s;
        float x = Math.Max(area.X, MathF.Floor(area.X + (area.Width - w) / 2f));
        x = Math.Max(0f, Math.Min(x, screenW - w));
        float y = Math.Clamp(MathF.Floor(area.Y + (area.Height - h) / 2f), 0f, Math.Max(0f, barTop - h));
        var window = new UixRect(x, y, w, h);
        bool fits = window.X >= area.X && window.Y >= area.Y && window.Right <= area.Right + 0.5f && window.Bottom <= area.Bottom + 0.5f;
        return new UixMainMenuSettingsPlacement(area, width, height, window, fits);
    }

    private static float Positive(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
