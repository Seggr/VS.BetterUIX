using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>How a vertical nav list of equal-height items fits a fixed-height column (<see cref="UixNavColumnLayout.Fit"/>).</summary>
/// <param name="Viewport">The column, unchanged: where the list (or the scroll view holding it) goes.</param>
/// <param name="ListWidth">The list's width: the column's, or the scrollbar gutter narrower when it scrolls (unscaled).</param>
/// <param name="ContentHeight">The items' total height (unscaled; 0 without items).</param>
/// <param name="Scrolls">Whether the items are taller than the column: the list then goes in a scroll view, never past the column.</param>
public readonly record struct UixNavColumnFit(UixRect Viewport, float ListWidth, float ContentHeight, bool Scrolls);

/// <summary>
/// Pure layout of a vertical nav list (<see cref="UixNavList"/>: equal items, a fixed gap between them) in a column of fixed height,
/// for any number of items: when the items fit, the list fills the column as before; when they do not, the list is meant to sit in a
/// <see cref="UixScrollView"/> over the column (scrollbar in the gutter beside the list) and <see cref="Reveal"/> keeps the selected /
/// keyboard-focused item in view. Unscaled pixels; negative, NaN or infinite sizes count as 0.
/// </summary>
public static class UixNavColumnLayout
{
    /// <summary>Total height of <paramref name="count"/> items of <paramref name="itemHeight"/> with <paramref name="gap"/> between them.</summary>
    public static float ContentHeight(int count, float itemHeight, float gap)
    {
        if (count <= 0)
        {
            return 0f;
        }
        return count * Positive(itemHeight) + (count - 1) * Positive(gap);
    }

    /// <summary>Top of item <paramref name="index"/> (negative → 0) from the list's top.</summary>
    public static float ItemTop(int index, float itemHeight, float gap) => Math.Max(0, index) * (Positive(itemHeight) + Positive(gap));

    /// <summary>
    /// Fits <paramref name="count"/> items into <paramref name="column"/>: scrolls when the content is more than half a pixel taller
    /// than the column (<see cref="UixScrollLogic.CanScroll"/>); a scrolling list is <paramref name="gutter"/> narrower (never below 0).
    /// </summary>
    public static UixNavColumnFit Fit(UixRect column, int count, float itemHeight, float gap, float gutter)
    {
        float content = ContentHeight(count, itemHeight, gap);
        bool scrolls = UixScrollLogic.CanScroll(content, Positive(column.Height));
        float width = Positive(column.Width);
        return new UixNavColumnFit(column, scrolls ? Math.Max(0f, width - Positive(gutter)) : width, content, scrolls);
    }

    /// <summary>
    /// The scroll offset closest to <paramref name="offset"/> that shows item <paramref name="index"/> (clamped to the items) completely
    /// (<see cref="UixScrollLogic.EnsureVisible"/>); 0 when the list does not scroll.
    /// </summary>
    public static float Reveal(UixNavColumnFit fit, float offset, int index, float itemHeight, float gap)
    {
        if (!fit.Scrolls)
        {
            return 0f;
        }
        float viewport = Positive(fit.Viewport.Height);
        return UixScrollLogic.EnsureVisible(offset, ItemTop(index, itemHeight, gap), Positive(itemHeight), viewport, fit.ContentHeight);
    }

    private static float Positive(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
