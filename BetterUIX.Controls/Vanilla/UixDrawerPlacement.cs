using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>The window edge a side drawer (and its edge tab) is attached to.</summary>
public enum UixDrawerSide
{
    /// <summary>Flush with the window's right edge; the tab sticks out of the drawer's right edge.</summary>
    Right,

    /// <summary>Flush with the window's left edge; the tab sticks out of the drawer's left edge.</summary>
    Left,
}

/// <summary>Where a side drawer and its edge tab go (screen coordinates, the units of the inputs).</summary>
/// <param name="Side">The side the drawer opens on (and the side both tabs sit on).</param>
/// <param name="Drawer">The open drawer, kept inside the screen.</param>
/// <param name="Tab">The tab of the OPEN drawer: just outside its outer edge (right of it on <see cref="UixDrawerSide.Right"/>,
/// left of it on <see cref="UixDrawerSide.Left"/>), vertically centred on the drawer (floored).</param>
/// <param name="CollapsedTab">The tab of the CLOSED drawer: just outside the window's edge on <see cref="Side"/>, vertically centred on
/// the window (floored); it is attached to the window and not clamped.</param>
public readonly record struct UixDrawerPlacementResult(UixDrawerSide Side, UixRect Drawer, UixRect Tab, UixRect CollapsedTab);

/// <summary>
/// Pure placement of a side drawer attached to a window (the character window's stats drawer): which side it opens on and where
/// the drawer and its edge tab go so they stay on screen. Rule (<see cref="Compute"/>):
/// <list type="number">
/// <item>Right when the drawer plus its tab fit right of the window (window right + drawer width + tab width &lt;= screen width);</item>
/// <item>else Left when they fit left of it (window x - drawer width - tab width &gt;= 0);</item>
/// <item>else the side with more room (room right = screen width - window right, room left = window x; a tie picks Right).</item>
/// </list>
/// The drawer is placed flush with the window's edge on that side (top aligned with the window), then the drawer-plus-tab group is
/// clamped inside the screen horizontally and the drawer vertically (always; a no-op when it already fits). Allocation-free:
/// safe to call every frame.
/// </summary>
public static class UixDrawerPlacement
{
    /// <summary>
    /// Places a drawer <paramref name="drawerWidth"/> x <paramref name="drawerHeight"/> with an edge tab
    /// <paramref name="tabWidth"/> x <paramref name="tabHeight"/> next to <paramref name="window"/> on a screen
    /// <paramref name="screenWidth"/> x <paramref name="screenHeight"/> (all in the same units, e.g. scaled pixels, origin top-left).
    /// Negative / non-finite sizes count as 0; non-finite window coordinates count as 0.
    /// <para>
    /// Clamping: the group (drawer + tab; the tab is on the outer side) starts at
    /// <c>clamp(groupX, 0, max(0, screenWidth - drawerWidth - tabWidth))</c>, so neither leaves the screen when the group fits the
    /// screen, and x is never negative (a group wider than the screen starts at 0 and overflows on the right). The drawer's y is
    /// <c>clamp(window.Y, 0, max(0, screenHeight - drawerHeight))</c>.
    /// </para>
    /// </summary>
    public static UixDrawerPlacementResult Compute(UixRect window, float drawerWidth, float drawerHeight, float tabWidth, float tabHeight,
        float screenWidth, float screenHeight)
    {
        float wx = Coord(window.X);
        float wy = Coord(window.Y);
        float ww = Size(window.Width);
        float wh = Size(window.Height);
        float dw = Size(drawerWidth);
        float dh = Size(drawerHeight);
        float tw = Size(tabWidth);
        float th = Size(tabHeight);
        float sw = Size(screenWidth);
        float sh = Size(screenHeight);
        UixDrawerSide side = ChooseSide(wx, ww, dw + tw, sw);

        float group = dw + tw;
        float groupX = side == UixDrawerSide.Right ? wx + ww : wx - group;
        groupX = Math.Clamp(groupX, 0f, Math.Max(0f, sw - group));
        float drawerX = side == UixDrawerSide.Right ? groupX : groupX + tw;
        float drawerY = Math.Clamp(wy, 0f, Math.Max(0f, sh - dh));

        var drawer = new UixRect(drawerX, drawerY, dw, dh);
        var tab = new UixRect(side == UixDrawerSide.Right ? drawer.Right : drawerX - tw, drawerY + MathF.Floor((dh - th) / 2f), tw, th);
        var collapsed = new UixRect(side == UixDrawerSide.Right ? wx + ww : wx - tw, wy + MathF.Floor((wh - th) / 2f), tw, th);
        return new UixDrawerPlacementResult(side, drawer, tab, collapsed);
    }

    /// <summary>
    /// The side rule alone (see the class summary): <paramref name="needed"/> is the drawer width plus the tab width.
    /// </summary>
    public static UixDrawerSide ChooseSide(float windowX, float windowWidth, float needed, float screenWidth)
    {
        float roomRight = screenWidth - (windowX + windowWidth);
        float roomLeft = windowX;
        if (roomRight >= needed)
        {
            return UixDrawerSide.Right;
        }
        if (roomLeft >= needed)
        {
            return UixDrawerSide.Left;
        }
        return roomLeft > roomRight ? UixDrawerSide.Left : UixDrawerSide.Right;
    }

    private static float Size(float value) => float.IsFinite(value) ? Math.Max(0f, value) : 0f;

    private static float Coord(float value) => float.IsFinite(value) ? value : 0f;
}
