using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A nav column that does not fit (<see cref="UixNavColumnLayout"/>), split into an up arrow, the list's viewport and a down arrow.
/// <see cref="Scrolls"/> false: no arrows, <see cref="Viewport"/> = the whole column (empty arrow rects).
/// </summary>
public readonly record struct UixNavOverflowLayout(UixRect Up, UixRect Viewport, UixRect Down, bool Scrolls);

/// <summary>
/// Pure logic of a vertical nav list's overflow arrows (<see cref="UixNavScrollArrow"/>, class <c>nav.scroll</c>): shown only when the
/// items overflow the column, one above and one below the list; a click scrolls by exactly one entry (to the next entry's top); an arrow
/// is disabled at its end. The mouse wheel keeps scrolling the list's own <see cref="UixScrollView"/>. Items are uniform
/// (<paramref name="itemHeight"/> + <paramref name="gap"/> pitch, <see cref="UixNavColumnLayout.ItemTop"/>). Playground mirror:
/// <c>NAV_OVERFLOW</c> in <c>js/interfaces.js</c>.
/// </summary>
public static class UixNavOverflow
{
    /// <summary>Height of an arrow (unscaled; the minimum hit target, §7.4) and its gap to the list.</summary>
    public const float ArrowHeight = 24f;

    public const float ArrowGap = 4f;

    /// <summary>Chevron size in an arrow (unscaled).</summary>
    public const float IconSize = 16f;

    /// <summary>Offsets within this of an end count as at the end (float noise from animated scrolling).</summary>
    public const float EndTolerance = 0.5f;

    /// <summary>
    /// Splits <paramref name="column"/> for a list <paramref name="contentHeight"/> tall: when it does not fit the column, an
    /// <see cref="ArrowHeight"/> arrow at the top and the bottom (each <see cref="ArrowGap"/> from the list) and the viewport between;
    /// otherwise no arrows. A column too short for both arrows keeps the viewport at 0 height (never negative).
    /// </summary>
    public static UixNavOverflowLayout Layout(UixRect column, float contentHeight)
    {
        float height = Positive(column.Height);
        if (!UixScrollLogic.CanScroll(Positive(contentHeight), height))
        {
            return new UixNavOverflowLayout(default, column, default, false);
        }
        float arrow = Math.Min(ArrowHeight, height / 2f);
        var up = new UixRect(column.X, column.Y, column.Width, arrow);
        var down = new UixRect(column.X, column.Y + height - arrow, column.Width, arrow);
        float top = up.Bottom + ArrowGap;
        float viewportHeight = Math.Max(0f, down.Y - ArrowGap - top);
        return new UixNavOverflowLayout(up, new UixRect(column.X, top, column.Width, viewportHeight), down, true);
    }

    /// <summary>Whether the up arrow can scroll (the list is not at its top).</summary>
    public static bool CanStepUp(float offset) => float.IsFinite(offset) && offset > EndTolerance;

    /// <summary>Whether the down arrow can scroll (the list is not at its bottom).</summary>
    public static bool CanStepDown(float offset, float viewportHeight, float contentHeight)
        => float.IsFinite(offset) && offset < UixScrollLogic.MaxOffset(Positive(contentHeight), Positive(viewportHeight)) - EndTolerance;

    /// <summary>
    /// The offset after one arrow click: <paramref name="direction"/> &gt; 0 scrolls down to the top of the first entry below the current
    /// top, &lt; 0 up to the top of the entry above it (an offset mid-entry first aligns to that entry's top); clamped to 0 .. max.
    /// 0 direction or a non-positive pitch: the clamped offset unchanged.
    /// </summary>
    public static float Step(float offset, int direction, float itemHeight, float gap, float viewportHeight, float contentHeight)
    {
        float max = UixScrollLogic.MaxOffset(Positive(contentHeight), Positive(viewportHeight));
        float current = float.IsFinite(offset) ? Math.Clamp(offset, 0f, max) : 0f;
        float pitch = Positive(itemHeight) + Positive(gap);
        if (direction == 0 || pitch <= 0f)
        {
            return current;
        }
        float index = current / pitch;
        float target = direction > 0
            ? (MathF.Floor(index + EndTolerance / pitch) + 1f) * pitch
            : (MathF.Ceiling(index - EndTolerance / pitch) - 1f) * pitch;
        return Math.Clamp(target, 0f, max);
    }

    private static float Positive(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
