using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A horizontal tab strip split for overflow (<see cref="UixTabOverflow.Layout"/>): the back (left) arrow, the viewport the tabs scroll
/// in (the clip) and the forward (right) arrow. <see cref="Scrolls"/> false: everything fits, no arrows, <see cref="Viewport"/> = the
/// whole strip (empty arrow rects).
/// </summary>
public readonly record struct UixTabOverflowLayout(UixRect Back, UixRect Viewport, UixRect Forward, bool Scrolls);

/// <summary>
/// Pure logic of a horizontal tab strip's overflow arrows (<see cref="UixTabs"/>, class <c>tabs.scroll</c>,
/// <see cref="UixNavigationStyles.TabScrollArrow"/>): shown only when the tabs are wider than the strip, one at each end; the tabs scroll
/// horizontally between them. An arrow click scrolls by one tab and snaps so a whole tab is aligned at that edge
/// (<see cref="Step"/>); an arrow is disabled at its end (<see cref="CanScrollBack"/> / <see cref="CanScrollForward"/>); the mouse wheel
/// scrolls freely (<see cref="Wheel"/>); a selected or keyboard-focused tab is scrolled fully into view (<see cref="ScrollIntoView"/>).
/// Offsets are in content units (the same unit as the tab starts and sizes; unscaled in <see cref="UixTabs"/>): 0 shows the first tab,
/// <see cref="MaxOffset"/> the last. Tab starts are measured from the content's left edge, which may hold a leading inset (pill tracks):
/// the first tab scrolls to 0 and the last to <see cref="MaxOffset"/>, so those insets stay visible at the ends. Vertical lists use
/// <see cref="UixNavOverflow"/> instead. Playground mirror: <c>TAB_OVERFLOW</c> in <c>js/controls-consts.js</c>.
/// </summary>
public static class UixTabOverflow
{
    /// <summary>Width of an arrow (unscaled; the 24 minimum hit target, STYLE-GUIDE 7.4). Its height is the strip's.</summary>
    public const float ArrowWidth = 24f;

    /// <summary>Gap between an arrow and the tab viewport.</summary>
    public const float ArrowGap = 4f;

    /// <summary>Chevron size in an arrow (unscaled).</summary>
    public const float IconSize = 16f;

    /// <summary>Offsets and edges within this of each other count as equal (float noise from animated scrolling, measured widths).</summary>
    public const float EndTolerance = 0.5f;

    /// <summary>Whether tabs <paramref name="contentWidth"/> wide overflow a strip <paramref name="stripWidth"/> wide (by more than <see cref="EndTolerance"/>).</summary>
    public static bool Overflows(float contentWidth, float stripWidth) => Positive(contentWidth) > Positive(stripWidth) + EndTolerance;

    /// <summary>
    /// Splits <paramref name="strip"/> for tabs <paramref name="contentWidth"/> wide: when they overflow (<see cref="Overflows"/>), an
    /// <see cref="ArrowWidth"/> arrow at the left and the right end (the strip's height, each <see cref="ArrowGap"/> from the viewport) and
    /// the viewport between; otherwise no arrows and the whole strip. A strip too narrow for both arrows keeps the viewport at 0 width
    /// (never negative).
    /// </summary>
    public static UixTabOverflowLayout Layout(UixRect strip, float contentWidth)
    {
        float width = Positive(strip.Width);
        if (!Overflows(contentWidth, width))
        {
            return new UixTabOverflowLayout(default, strip, default, false);
        }
        float arrow = Math.Min(ArrowWidth, width / 2f);
        var back = new UixRect(strip.X, strip.Y, arrow, strip.Height);
        var forward = new UixRect(strip.X + width - arrow, strip.Y, arrow, strip.Height);
        float left = back.Right + ArrowGap;
        float viewportWidth = Math.Max(0f, forward.X - ArrowGap - left);
        return new UixTabOverflowLayout(back, new UixRect(left, strip.Y, viewportWidth, strip.Height), forward, true);
    }

    /// <summary>The largest offset: how much wider the tabs are than the viewport (0 when they fit).</summary>
    public static float MaxOffset(float contentWidth, float viewportWidth) => UixScrollLogic.MaxOffset(contentWidth, viewportWidth);

    /// <summary><paramref name="offset"/> clamped to 0 .. <see cref="MaxOffset"/> (NaN / infinite → 0).</summary>
    public static float Clamp(float offset, float contentWidth, float viewportWidth)
        => float.IsFinite(offset) ? Math.Clamp(offset, 0f, MaxOffset(contentWidth, viewportWidth)) : 0f;

    /// <summary>Whether the back (left) arrow is enabled: the strip is not scrolled to its start.</summary>
    public static bool CanScrollBack(float offset) => float.IsFinite(offset) && offset > EndTolerance;

    /// <summary>Whether the forward (right) arrow is enabled: the strip is not scrolled to its end.</summary>
    public static bool CanScrollForward(float offset, float viewportWidth, float contentWidth)
        => float.IsFinite(offset) && offset < MaxOffset(contentWidth, viewportWidth) - EndTolerance;

    /// <summary>
    /// The offset after one arrow click. <paramref name="direction"/> &gt; 0 (forward): the first tab whose right edge is past the viewport's
    /// right edge is aligned with that edge (the last tab: <see cref="MaxOffset"/>); &lt; 0 (back): the last tab whose left edge is before the
    /// viewport's left edge is aligned with that edge (the first tab: 0). No such tab: the end in that direction. Clamped to 0 .. max;
    /// 0 direction or no tabs: the clamped offset unchanged. <paramref name="starts"/> / <paramref name="sizes"/>: each tab's left edge and
    /// width in content units, in order (the shorter list's length counts).
    /// </summary>
    public static float Step(float offset, int direction, IReadOnlyList<float> starts, IReadOnlyList<float> sizes, float viewportWidth,
        float contentWidth)
    {
        ArgumentNullException.ThrowIfNull(starts);
        ArgumentNullException.ThrowIfNull(sizes);
        float max = MaxOffset(contentWidth, viewportWidth);
        float current = Clamp(offset, contentWidth, viewportWidth);
        int count = Math.Min(starts.Count, sizes.Count);
        if (direction == 0 || count == 0)
        {
            return current;
        }
        float viewport = Positive(viewportWidth);
        if (direction > 0)
        {
            float viewEnd = current + viewport;
            for (int i = 0; i < count; i++)
            {
                if (End(starts, sizes, i) > viewEnd + EndTolerance)
                {
                    return i == count - 1 ? max : Math.Clamp(End(starts, sizes, i) - viewport, 0f, max);
                }
            }
            return max;
        }
        for (int i = count - 1; i >= 0; i--)
        {
            if (Start(starts, i) < current - EndTolerance)
            {
                return i == 0 ? 0f : Math.Clamp(Start(starts, i), 0f, max);
            }
        }
        return 0f;
    }

    /// <summary>
    /// The smallest change of <paramref name="offset"/> that shows tab <paramref name="index"/> completely (a tab wider than the viewport
    /// aligns its left edge); the first tab counts from 0 and the last to the content's end, so leading / trailing insets come along.
    /// An index out of range: the clamped offset unchanged.
    /// </summary>
    public static float ScrollIntoView(float offset, int index, IReadOnlyList<float> starts, IReadOnlyList<float> sizes, float viewportWidth,
        float contentWidth)
    {
        ArgumentNullException.ThrowIfNull(starts);
        ArgumentNullException.ThrowIfNull(sizes);
        float current = Clamp(offset, contentWidth, viewportWidth);
        int count = Math.Min(starts.Count, sizes.Count);
        if (index < 0 || index >= count)
        {
            return current;
        }
        float start = index == 0 ? 0f : Start(starts, index);
        float end = index == count - 1 ? Math.Max(End(starts, sizes, index), Positive(contentWidth)) : End(starts, sizes, index);
        return UixScrollLogic.EnsureVisible(current, start, end - start, Positive(viewportWidth), Positive(contentWidth));
    }

    /// <summary>
    /// The offset after turning the wheel by <paramref name="notches"/> (positive = wheel up, as the game reports it = towards the first
    /// tab), <see cref="UixScrollLogic.WheelStep"/> per notch, clamped. Free scrolling: the arrows snap again on their next click.
    /// </summary>
    public static float Wheel(float offset, float notches, float viewportWidth, float contentWidth)
        => UixScrollLogic.Wheel(Clamp(offset, contentWidth, viewportWidth), notches, contentWidth, viewportWidth);

    /// <summary>
    /// The tabs at least partly inside the viewport at <paramref name="offset"/>: (first, last) index, or (-1, -1) when none is (no tabs,
    /// an empty viewport). A tab only touching an edge (within <see cref="EndTolerance"/>) does not count.
    /// </summary>
    public static (int First, int Last) VisibleRange(float offset, IReadOnlyList<float> starts, IReadOnlyList<float> sizes, float viewportWidth)
    {
        ArgumentNullException.ThrowIfNull(starts);
        ArgumentNullException.ThrowIfNull(sizes);
        if (!float.IsFinite(viewportWidth) || viewportWidth <= 0f)
        {
            return (-1, -1);
        }
        float o = float.IsFinite(offset) ? offset : 0f;
        float viewEnd = o + Positive(viewportWidth);
        int count = Math.Min(starts.Count, sizes.Count);
        int first = -1;
        int last = -1;
        for (int i = 0; i < count; i++)
        {
            if (End(starts, sizes, i) > o + EndTolerance && Start(starts, i) < viewEnd - EndTolerance)
            {
                if (first < 0)
                {
                    first = i;
                }
                last = i;
            }
        }
        return (first, last);
    }

    /// <summary>Whether tab <paramref name="index"/> is completely inside the viewport at <paramref name="offset"/> (within <see cref="EndTolerance"/>).</summary>
    public static bool IsFullyVisible(float offset, int index, IReadOnlyList<float> starts, IReadOnlyList<float> sizes, float viewportWidth)
    {
        ArgumentNullException.ThrowIfNull(starts);
        ArgumentNullException.ThrowIfNull(sizes);
        if (index < 0 || index >= Math.Min(starts.Count, sizes.Count))
        {
            return false;
        }
        float o = float.IsFinite(offset) ? offset : 0f;
        return Start(starts, index) >= o - EndTolerance && End(starts, sizes, index) <= o + Positive(viewportWidth) + EndTolerance;
    }

    private static float Start(IReadOnlyList<float> starts, int i) => float.IsFinite(starts[i]) ? starts[i] : 0f;

    private static float End(IReadOnlyList<float> starts, IReadOnlyList<float> sizes, int i) => Start(starts, i) + Positive(sizes[i]);

    private static float Positive(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
