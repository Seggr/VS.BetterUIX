using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>A scroll axis of a <see cref="UixScrollView"/>.</summary>
public enum UixScrollAxis
{
    /// <summary>Neither axis (nothing scrolls).</summary>
    None,

    Vertical,

    Horizontal,
}

/// <summary>The part of a scroll view's viewport a pointer is over (<see cref="UixScrollAxes.HitTest"/>).</summary>
public enum UixScrollPart
{
    /// <summary>The content (no scrollbar).</summary>
    None,

    /// <summary>The vertical scrollbar's strip along the right edge.</summary>
    Vertical,

    /// <summary>The horizontal scrollbar's strip along the bottom edge.</summary>
    Horizontal,

    /// <summary>The square where both strips meet (both bars shown): belongs to neither bar.</summary>
    Corner,
}

/// <summary>
/// Which scrollbars a two-axis scroll view shows and the scroll extents that follow (<see cref="UixScrollAxes.Bars"/>), unscaled.
/// <see cref="ExtentWidth"/> / <see cref="ExtentHeight"/> are the content sizes the offsets are clamped against: the content plus the room the
/// other axis's bar takes while it is shown.
/// </summary>
public readonly record struct UixScrollBars(bool Vertical, bool Horizontal, float ExtentWidth, float ExtentHeight);

/// <summary>
/// Pure two-axis scrolling of <see cref="UixScrollView"/> (TODO-0436), unscaled unless noted. Each axis uses the one-axis maths of
/// <see cref="UixScrollLogic"/> (offsets, thumb, wheel, page, ensure-visible); this class decides which bars show, the room they take from
/// the other axis, the track lengths, the hit areas and which axis a wheel notch scrolls. The horizontal axis is opt-in: with it off every
/// result equals the vertical-only view's.
/// </summary>
public static class UixScrollAxes
{
    /// <summary>
    /// The bars shown for content of <paramref name="contentWidth"/> x <paramref name="contentHeight"/> in a viewport of
    /// <paramref name="viewportWidth"/> x <paramref name="viewportHeight"/>, like CSS <c>overflow: auto</c>: an axis scrolls when its content
    /// (plus the room the other bar takes while that one shows: <paramref name="verticalBarSpace"/> to the right of the content,
    /// <paramref name="horizontalBarSpace"/> below it) exceeds the viewport by more than half a pixel (<see cref="UixScrollLogic.CanScroll"/>).
    /// Settled in two rounds (a bar can only add room, so the result is stable). <paramref name="horizontal"/> false: the vertical-only view
    /// (no horizontal bar, the extents are the content). NaN counts as 0; negative spaces as 0.
    /// </summary>
    public static UixScrollBars Bars(float contentWidth, float contentHeight, float viewportWidth, float viewportHeight, bool horizontal,
        float verticalBarSpace = UixScrollView.Gutter, float horizontalBarSpace = UixScrollView.Gutter)
    {
        float cw = Sanitize(contentWidth);
        float ch = Sanitize(contentHeight);
        if (!horizontal)
        {
            return new UixScrollBars(UixScrollLogic.CanScroll(ch, viewportHeight), false, cw, ch);
        }
        float vs = Math.Max(0f, Sanitize(verticalBarSpace));
        float hs = Math.Max(0f, Sanitize(horizontalBarSpace));
        bool v = UixScrollLogic.CanScroll(ch, viewportHeight);
        bool h = UixScrollLogic.CanScroll(cw + (v ? vs : 0f), viewportWidth);
        v = UixScrollLogic.CanScroll(ch + (h ? hs : 0f), viewportHeight);
        h = UixScrollLogic.CanScroll(cw + (v ? vs : 0f), viewportWidth);
        return new UixScrollBars(v, h, cw + (v ? vs : 0f), ch + (h ? hs : 0f));
    }

    /// <summary>
    /// Length of the vertical bar's track: the viewport height minus <paramref name="inset"/> at both ends and, while the horizontal bar shows,
    /// the corner (<paramref name="gutter"/>). Never negative.
    /// </summary>
    public static float VerticalTrack(float viewportHeight, bool horizontalBar, float gutter = UixScrollView.Gutter, float inset = UixScrollView.EdgeInset)
        => Math.Max(0f, Sanitize(viewportHeight) - 2f * inset - (horizontalBar ? Math.Max(0f, gutter) : 0f));

    /// <summary>
    /// Length of the horizontal bar's track: the viewport width minus <paramref name="inset"/> at both ends and, while the vertical bar shows,
    /// the corner (<paramref name="gutter"/>). Never negative.
    /// </summary>
    public static float HorizontalTrack(float viewportWidth, bool verticalBar, float gutter = UixScrollView.Gutter, float inset = UixScrollView.EdgeInset)
        => Math.Max(0f, Sanitize(viewportWidth) - 2f * inset - (verticalBar ? Math.Max(0f, gutter) : 0f));

    /// <summary>
    /// Which part of <paramref name="viewport"/> the point (<paramref name="x"/>, <paramref name="y"/>) is over, all in one unit (the view uses
    /// render pixels, <paramref name="gutter"/> scaled): the vertical strip is the right <paramref name="gutter"/> (whether or not that bar
    /// shows: the view checks that itself, as before), the horizontal strip the bottom <paramref name="gutter"/> while
    /// <paramref name="bars"/>.Horizontal, their overlap the <see cref="UixScrollPart.Corner"/> while both bars show (<paramref name="bars"/>.Vertical
    /// too), otherwise Horizontal. Outside the viewport: None.
    /// </summary>
    public static UixScrollPart HitTest(float x, float y, UixRect viewport, UixScrollBars bars, float gutter)
    {
        float g = Math.Max(0f, gutter);
        if (!(x >= viewport.X && x < viewport.Right && y >= viewport.Y && y < viewport.Bottom))
        {
            return UixScrollPart.None;
        }
        bool inRight = x >= viewport.Right - g;
        bool inBottom = bars.Horizontal && y >= viewport.Bottom - g;
        if (inRight && inBottom)
        {
            return bars.Vertical ? UixScrollPart.Corner : UixScrollPart.Horizontal;
        }
        if (inRight)
        {
            return UixScrollPart.Vertical;
        }
        return inBottom ? UixScrollPart.Horizontal : UixScrollPart.None;
    }

    /// <summary>
    /// The axis a wheel notch scrolls. Horizontal scrolling off (<paramref name="horizontal"/> false): vertical when it can, as before.
    /// On: with <paramref name="shift"/> held the horizontal axis (the vertical one when only it can scroll), otherwise the vertical axis (the
    /// horizontal one when only it can scroll). None when the chosen axes cannot scroll.
    /// </summary>
    public static UixScrollAxis WheelAxis(bool shift, bool horizontal, UixScrollBars bars)
    {
        if (!horizontal)
        {
            return bars.Vertical ? UixScrollAxis.Vertical : UixScrollAxis.None;
        }
        if (shift)
        {
            return bars.Horizontal ? UixScrollAxis.Horizontal : bars.Vertical ? UixScrollAxis.Vertical : UixScrollAxis.None;
        }
        return bars.Vertical ? UixScrollAxis.Vertical : bars.Horizontal ? UixScrollAxis.Horizontal : UixScrollAxis.None;
    }

    /// <summary>
    /// How much of the viewport shows content along one axis: <paramref name="viewport"/> minus the other bar's
    /// <paramref name="otherBarSpace"/> while that bar shows (keyboard focus follow keeps a focused child clear of it). Never negative.
    /// </summary>
    public static float VisibleLength(float viewport, bool otherBar, float otherBarSpace)
        => Math.Max(0f, Sanitize(viewport) - (otherBar ? Math.Max(0f, Sanitize(otherBarSpace)) : 0f));

    private static float Sanitize(float value) => float.IsNaN(value) ? 0f : value;
}
