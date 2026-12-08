using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;

namespace BetterUIX.Controls.Controls;

/// <summary>Pure layout of a row / column of tabs (unscaled pixels): offsets, totals, hit testing.</summary>
public static class UixTabsLayout
{
    /// <summary>
    /// Width of a horizontal tab: padding on both sides plus the present parts (icon, label, count badge)
    /// with <paramref name="gap"/> between them.
    /// </summary>
    public static float TabWidth(float paddingX, float gap, float iconWidth, float labelWidth, float countWidth)
    {
        float width = 2f * paddingX;
        int parts = 0;
        foreach (float part in new[] { iconWidth, labelWidth, countWidth })
        {
            if (part > 0f)
            {
                width += part;
                parts++;
            }
        }
        return MathF.Ceiling(width + gap * Math.Max(0, parts - 1));
    }

    /// <summary>Start offsets of consecutive tabs of the given sizes, beginning at <paramref name="start"/>.</summary>
    public static float[] Offsets(IReadOnlyList<float> sizes, float start, float gap)
    {
        ArgumentNullException.ThrowIfNull(sizes);
        var offsets = new float[sizes.Count];
        float x = start;
        for (int i = 0; i < offsets.Length; i++)
        {
            offsets[i] = x;
            x += sizes[i] + gap;
        }
        return offsets;
    }

    /// <summary>
    /// Start offsets of consecutive tabs with an extra group gap before some of them (<paramref name="gapsBefore"/>, indexed like
    /// <paramref name="sizes"/>; missing entries, negative, NaN or infinite values count as 0).
    /// </summary>
    public static float[] Offsets(IReadOnlyList<float> sizes, float start, float gap, IReadOnlyList<float>? gapsBefore)
    {
        ArgumentNullException.ThrowIfNull(sizes);
        var offsets = new float[sizes.Count];
        float x = start;
        for (int i = 0; i < offsets.Length; i++)
        {
            x += GapAt(gapsBefore, i);
            offsets[i] = x;
            x += sizes[i] + gap;
        }
        return offsets;
    }

    /// <summary>Total length of the tabs with gaps between them plus the group gaps (no outer insets).</summary>
    public static float Total(IReadOnlyList<float> sizes, float gap, IReadOnlyList<float>? gapsBefore)
    {
        float total = Total(sizes, gap);
        for (int i = 0; i < sizes.Count; i++)
        {
            total += GapAt(gapsBefore, i);
        }
        return total;
    }

    /// <summary>A sanitised group gap: entry <paramref name="index"/> of <paramref name="gapsBefore"/>, 0 when missing or invalid.</summary>
    public static float GapAt(IReadOnlyList<float>? gapsBefore, int index)
    {
        if (gapsBefore is null || index < 0 || index >= gapsBefore.Count)
        {
            return 0f;
        }
        float g = gapsBefore[index];
        return float.IsFinite(g) && g > 0f ? g : 0f;
    }

    /// <summary>Total length of the tabs with gaps between them (no outer insets).</summary>
    public static float Total(IReadOnlyList<float> sizes, float gap)
    {
        ArgumentNullException.ThrowIfNull(sizes);
        float sum = 0f;
        foreach (float s in sizes)
        {
            sum += s;
        }
        return sum + gap * Math.Max(0, sizes.Count - 1);
    }

    /// <summary>The tab at <paramref name="position"/> along the list axis, -1 in a gap or outside.</summary>
    public static int IndexAt(IReadOnlyList<float> offsets, IReadOnlyList<float> sizes, float position)
    {
        ArgumentNullException.ThrowIfNull(offsets);
        ArgumentNullException.ThrowIfNull(sizes);
        int n = Math.Min(offsets.Count, sizes.Count);
        for (int i = 0; i < n; i++)
        {
            if (position >= offsets[i] && position < offsets[i] + sizes[i])
            {
                return i;
            }
        }
        return -1;
    }
}

/// <summary>
/// Where the parts of one vertical navigation item go (unscaled, item-relative x): the icon at <paramref name="IconX"/>, the label
/// from <paramref name="LabelX"/> with at most <paramref name="LabelWidth"/>, the count badge slot (right-aligned in the item,
/// <paramref name="BadgeSlotWidth"/> 0 = no badge) from <paramref name="BadgeSlotX"/>.
/// </summary>
public readonly record struct UixNavItemSlots(float IconX, float LabelX, float LabelWidth, float BadgeSlotX, float BadgeSlotWidth)
{
    /// <summary>Right edge of the badge slot (the item width minus its right padding).</summary>
    public float BadgeSlotRight => BadgeSlotX + BadgeSlotWidth;
}

/// <summary>
/// Pure layout of a vertical navigation item (<see cref="UixNavList"/>, vertical <see cref="UixTabs"/>), unscaled pixels. The count
/// badge sits in a fixed slot at the item's right edge (as wide as the list's widest badge, so the badges line up); the label gets
/// what is left between the icon and the badge slot and is truncated with an ellipsis when it is wider, so an item can never draw
/// past the list's own width (2026-12-06: a long label pushed its badge out of the Customize Playstyle page list).
/// </summary>
public static class UixNavItemLayout
{
    /// <summary>The badge slot width of a list: its widest badge (0 when no item has one). Invalid widths count as 0.</summary>
    public static float BadgeSlotWidth(IReadOnlyList<float> badgeWidths)
    {
        ArgumentNullException.ThrowIfNull(badgeWidths);
        float widest = 0f;
        foreach (float w in badgeWidths)
        {
            if (float.IsFinite(w) && w > widest)
            {
                widest = w;
            }
        }
        return widest;
    }

    /// <summary>
    /// The slots of an item <paramref name="itemWidth"/> wide with <paramref name="paddingX"/> on both sides, <paramref name="gap"/>
    /// between the parts, an icon of <paramref name="iconSize"/> (0 = none) and a badge slot of <paramref name="badgeSlotWidth"/>
    /// (0 = this item has no badge; the label then reaches the right padding). The badge slot never starts left of the label
    /// start; the label width is never negative.
    /// </summary>
    public static UixNavItemSlots Slots(float itemWidth, float paddingX, float gap, float iconSize, float badgeSlotWidth)
    {
        float w = Sane(itemWidth);
        float pad = Sane(paddingX);
        float g = Sane(gap);
        float icon = Sane(iconSize);
        float badge = Sane(badgeSlotWidth);
        float left = Math.Min(pad, w);
        float right = Math.Max(left, w - pad);
        float labelX = Math.Min(right, icon > 0f ? left + icon + g : left);
        if (badge <= 0f)
        {
            return new UixNavItemSlots(left, labelX, Math.Max(0f, right - labelX), right, 0f);
        }
        float slotX = Math.Max(labelX, right - badge);
        float labelRight = Math.Max(labelX, slotX - g);
        return new UixNavItemSlots(left, labelX, labelRight - labelX, slotX, right - slotX);
    }

    /// <summary>Left edge of a badge <paramref name="badgeWidth"/> wide, right-aligned in the item's badge slot.</summary>
    public static float BadgeX(UixNavItemSlots slots, float badgeWidth) => slots.BadgeSlotRight - Sane(badgeWidth);

    /// <summary>
    /// The item width that shows a label of <paramref name="labelWidth"/> untruncated: both paddings, the icon (0 = none) and the badge
    /// slot (0 = none), each with <paramref name="gap"/> before the next part (rounded up).
    /// </summary>
    public static float ItemWidthFor(float labelWidth, float paddingX, float gap, float iconSize, float badgeSlotWidth)
    {
        float icon = Sane(iconSize);
        float badge = Sane(badgeSlotWidth);
        float g = Sane(gap);
        float width = 2f * Sane(paddingX) + Sane(labelWidth);
        if (icon > 0f)
        {
            width += icon + g;
        }
        if (badge > 0f)
        {
            width += badge + g;
        }
        return MathF.Ceiling(width);
    }

    /// <summary>
    /// The width a list needs so none of its labels (<paramref name="labelWidths"/>; an item's badge counts when its
    /// <paramref name="hasBadge"/> entry is true) is truncated, plus <paramref name="railReserve"/> (the vertical list's right padding
    /// and hairline). Missing <paramref name="hasBadge"/> entries count as no badge.
    /// </summary>
    public static float ListWidthFor(IReadOnlyList<float> labelWidths, IReadOnlyList<bool>? hasBadge, float paddingX, float gap, float iconSize,
        float badgeSlotWidth, float railReserve)
    {
        ArgumentNullException.ThrowIfNull(labelWidths);
        float widest = 0f;
        for (int i = 0; i < labelWidths.Count; i++)
        {
            bool badge = hasBadge is not null && i < hasBadge.Count && hasBadge[i];
            widest = Math.Max(widest, ItemWidthFor(labelWidths[i], paddingX, gap, iconSize, badge ? badgeSlotWidth : 0f));
        }
        return MathF.Ceiling(widest + Sane(railReserve));
    }

    /// <summary>
    /// The label as drawn in <paramref name="labelWidth"/>: unchanged when it fits, else truncated with an ellipsis
    /// (<see cref="UixTextFit.Truncate"/>); <paramref name="truncated"/> tells whether the full text needs a tooltip.
    /// </summary>
    public static string FitLabel(string? label, float labelWidth, Func<string, float> measure, out bool truncated)
    {
        ArgumentNullException.ThrowIfNull(measure);
        string text = label ?? "";
        string shown = UixTextFit.Truncate(text, Sane(labelWidth), measure);
        truncated = !string.Equals(shown, text, StringComparison.Ordinal);
        return shown;
    }

    private static float Sane(float value) => float.IsFinite(value) && value > 0f ? value : 0f;
}

/// <summary>Pure segmented-control geometry (equal segments, sliding thumb).</summary>
public static class UixSegmentedLayout
{
    /// <summary>Width of one segment: the inner width (inside border and padding) split evenly.</summary>
    public static float SegmentWidth(float innerWidth, int count) => count > 0 ? Math.Max(0f, innerWidth) / count : 0f;

    /// <summary>Content-driven width: every segment as wide as the widest label plus padding, plus the insets.</summary>
    public static float AutoWidth(float widestLabel, float paddingX, int count, float inset)
        => MathF.Ceiling(Math.Max(0, count) * (widestLabel + 2f * paddingX) + 2f * inset);

    /// <summary>Thumb left edge for a (possibly fractional, mid-animation) segment position.</summary>
    public static float ThumbX(float position, float segmentWidth, float inset) => inset + position * segmentWidth;

    /// <summary>The segment at <paramref name="x"/> (element-relative), -1 outside the segments.</summary>
    public static int IndexAt(float x, float inset, float segmentWidth, int count)
    {
        if (segmentWidth <= 0f || x < inset)
        {
            return -1;
        }
        int i = (int)MathF.Floor((x - inset) / segmentWidth);
        return i >= 0 && i < count ? i : -1;
    }
}

/// <summary>Pure accordion state and layout (unscaled pixels).</summary>
public static class UixAccordionLogic
{
    /// <summary>
    /// Expanded flags after toggling <paramref name="index"/>: in single mode opening a section closes
    /// all others; closing never affects the others.
    /// </summary>
    public static bool[] Toggle(IReadOnlyList<bool> expanded, int index, bool multiple)
    {
        ArgumentNullException.ThrowIfNull(expanded);
        var result = new bool[expanded.Count];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = expanded[i];
        }
        if (index < 0 || index >= result.Length)
        {
            return result;
        }
        bool open = !result[index];
        if (open && !multiple)
        {
            Array.Clear(result);
        }
        result[index] = open;
        return result;
    }

    /// <summary>
    /// Item tops inside the accordion box: each item is its header plus its content region scaled by the
    /// open progress 0..1; items after the first start with a <paramref name="separator"/> line.
    /// The box border adds <paramref name="border"/> at the top.
    /// </summary>
    public static float[] ItemTops(
        IReadOnlyList<float> headerHeights, IReadOnlyList<float> contentHeights, IReadOnlyList<float> progress, float separator, float border)
    {
        ArgumentNullException.ThrowIfNull(headerHeights);
        ArgumentNullException.ThrowIfNull(contentHeights);
        ArgumentNullException.ThrowIfNull(progress);
        var tops = new float[headerHeights.Count];
        float y = border;
        for (int i = 0; i < tops.Length; i++)
        {
            if (i > 0)
            {
                y += separator;
            }
            tops[i] = y;
            y += headerHeights[i] + RegionHeight(contentHeights, progress, i);
        }
        return tops;
    }

    /// <summary>Current outer height: borders, separators, headers and the (partially) open regions.</summary>
    public static float TotalHeight(
        IReadOnlyList<float> headerHeights, IReadOnlyList<float> contentHeights, IReadOnlyList<float> progress, float separator, float border)
    {
        ArgumentNullException.ThrowIfNull(headerHeights);
        ArgumentNullException.ThrowIfNull(contentHeights);
        ArgumentNullException.ThrowIfNull(progress);
        float total = 2f * border + separator * Math.Max(0, headerHeights.Count - 1);
        for (int i = 0; i < headerHeights.Count; i++)
        {
            total += headerHeights[i] + RegionHeight(contentHeights, progress, i);
        }
        return total;
    }

    /// <summary>
    /// Largest possible height (layout reservation): every region open in multiple mode, only the tallest
    /// in single mode.
    /// </summary>
    public static float MaxHeight(IReadOnlyList<float> headerHeights, IReadOnlyList<float> contentHeights, float separator, float border, bool multiple)
    {
        ArgumentNullException.ThrowIfNull(headerHeights);
        ArgumentNullException.ThrowIfNull(contentHeights);
        float total = 2f * border + separator * Math.Max(0, headerHeights.Count - 1);
        float tallest = 0f;
        float sum = 0f;
        for (int i = 0; i < headerHeights.Count; i++)
        {
            total += headerHeights[i];
            float c = i < contentHeights.Count ? contentHeights[i] : 0f;
            tallest = Math.Max(tallest, c);
            sum += c;
        }
        return total + (multiple ? sum : tallest);
    }

    /// <summary>The header at <paramref name="y"/> (box-relative), -1 when <paramref name="y"/> is not on a header.</summary>
    public static int HeaderAt(IReadOnlyList<float> tops, IReadOnlyList<float> headerHeights, float y)
    {
        ArgumentNullException.ThrowIfNull(tops);
        ArgumentNullException.ThrowIfNull(headerHeights);
        int n = Math.Min(tops.Count, headerHeights.Count);
        for (int i = 0; i < n; i++)
        {
            if (y >= tops[i] && y < tops[i] + headerHeights[i])
            {
                return i;
            }
        }
        return -1;
    }

    private static float RegionHeight(IReadOnlyList<float> contentHeights, IReadOnlyList<float> progress, int i)
    {
        float c = i < contentHeights.Count ? contentHeights[i] : 0f;
        float p = i < progress.Count ? Math.Clamp(progress[i], 0f, 1f) : 0f;
        return c * p;
    }
}

/// <summary>Pure pagination maths (playground <c>pageItems</c>).</summary>
public static class UixPaginationLogic
{
    /// <summary>Marker for an ellipsis slot in <see cref="PageItems"/>.</summary>
    public const int Ellipsis = 0;

    /// <summary>The page clamped to 1..<paramref name="pages"/> (1 when there are no pages).</summary>
    public static int Clamp(int page, int pages) => Math.Clamp(page, 1, Math.Max(1, pages));

    /// <summary>
    /// The page buttons to show, with <see cref="Ellipsis"/> for gaps: every page when there are 7 or fewer,
    /// else always 7 slots: 1 2 3 4 5 … N near the start, 1 … N-4 .. N near the end, 1 … p-1 p p+1 … N
    /// in between.
    /// </summary>
    public static int[] PageItems(int page, int pages)
    {
        if (pages <= 0)
        {
            return Array.Empty<int>();
        }
        page = Clamp(page, pages);
        if (pages <= 7)
        {
            var all = new int[pages];
            for (int i = 0; i < pages; i++)
            {
                all[i] = i + 1;
            }
            return all;
        }
        if (page <= 4)
        {
            return new[] { 1, 2, 3, 4, 5, Ellipsis, pages };
        }
        if (page >= pages - 3)
        {
            return new[] { 1, Ellipsis, pages - 4, pages - 3, pages - 2, pages - 1, pages };
        }
        return new[] { 1, Ellipsis, page - 1, page, page + 1, Ellipsis, pages };
    }

    public static bool CanPrevious(int page) => page > 1;

    public static bool CanNext(int page, int pages) => page < pages;
}

/// <summary>State of a stepper step relative to the current step.</summary>
public enum UixStepState
{
    Complete,
    Current,
    Upcoming,
}

/// <summary>Pure stepper rules (playground <c>initStepper</c>). <c>current == count</c> means all steps are complete.</summary>
public static class UixStepperLogic
{
    public static UixStepState State(int index, int current)
        => index < current ? UixStepState.Complete : index == current ? UixStepState.Current : UixStepState.Upcoming;

    /// <summary>Next: one step on; from before the first step (negative) it goes to step 0, and after the "all complete" state it restarts at 0.</summary>
    public static int Next(int current, int count) => current >= count ? 0 : current < 0 ? 0 : current + 1;

    public static int Back(int current) => Math.Max(0, current - 1);

    public static bool CanGoBack(int current) => current > 0;

    /// <summary>Label of the Next button: "Next", "Finish" on the last step, "Restart" when all are complete.</summary>
    public static string NextLabel(int current, int count)
        => current >= count ? "Restart" : current == count - 1 ? "Finish" : "Next";

    /// <summary>The lang key of <see cref="NextLabel"/> (<see cref="UixStrings"/>; the English text is the default).</summary>
    public static string NextLabelKey(int current, int count)
        => current >= count ? UixStrings.StepRestartKey : current == count - 1 ? UixStrings.StepFinishKey : UixStrings.StepNextKey;

    /// <summary>Fill 0..1 of the connector leading INTO step <paramref name="index"/> (filled once that step is reached).</summary>
    public static float ConnectorFill(int index, int current) => index >= 1 && index <= current ? 1f : 0f;

    /// <summary>Centre of step <paramref name="index"/> when <paramref name="count"/> steps share <paramref name="width"/> equally.</summary>
    public static float CenterX(int index, int count, float width) => count > 0 ? width * (index + 0.5f) / count : 0f;
}
