using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>Pure keyboard navigation over a list where some entries cannot be focused (disabled, separators).</summary>
public static class UixListNavigation
{
    /// <summary>
    /// The next selectable index from <paramref name="current"/> in <paramref name="direction"/> (+1 / -1),
    /// wrapping (arrow keys in menus, tabs, segmented controls). From -1 (nothing active) Down goes to the
    /// first and Up to the last selectable entry. Returns -1 when nothing is selectable.
    /// </summary>
    public static int Move(int current, int direction, IReadOnlyList<bool> selectable)
    {
        ArgumentNullException.ThrowIfNull(selectable);
        if (First(selectable) < 0)
        {
            return -1;
        }
        int next = UixCheckLogic.NextEnabled(current, direction, selectable);
        return next >= 0 && next < selectable.Count && selectable[next] ? next : First(selectable);
    }

    /// <summary>The first selectable index (Home), -1 when none.</summary>
    public static int First(IReadOnlyList<bool> selectable)
    {
        ArgumentNullException.ThrowIfNull(selectable);
        for (int i = 0; i < selectable.Count; i++)
        {
            if (selectable[i])
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>The last selectable index (End), -1 when none.</summary>
    public static int Last(IReadOnlyList<bool> selectable)
    {
        ArgumentNullException.ThrowIfNull(selectable);
        for (int i = selectable.Count - 1; i >= 0; i--)
        {
            if (selectable[i])
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// The entry a list opens on: <paramref name="preferred"/> (e.g. the selected option) when it is
    /// selectable, else the first selectable entry (-1 when none).
    /// </summary>
    public static int Initial(int preferred, IReadOnlyList<bool> selectable)
    {
        ArgumentNullException.ThrowIfNull(selectable);
        return preferred >= 0 && preferred < selectable.Count && selectable[preferred] ? preferred : First(selectable);
    }
}

/// <summary>
/// Type-to-jump buffer of an open list (playground <c>rover</c>): keys typed within
/// <see cref="TimeoutMs"/> of each other extend the search prefix, a pause starts a new one. Time is
/// passed in, so the class is pure.
/// </summary>
public sealed class UixTypeAhead
{
    /// <summary>Pause after which typing starts a new prefix.</summary>
    public const double TimeoutMs = 700;

    private double lastMs = double.NegativeInfinity;

    /// <summary>The current (lower-case) prefix.</summary>
    public string Buffer { get; private set; } = "";

    /// <summary>
    /// Adds a typed character at <paramref name="nowMs"/> and returns the prefix to search for. Whitespace
    /// and control characters are ignored (Space activates instead) and leave the buffer unchanged.
    /// </summary>
    public string Push(char c, double nowMs)
    {
        if (char.IsWhiteSpace(c) || char.IsControl(c))
        {
            return Buffer;
        }
        string key = char.ToLowerInvariant(c).ToString();
        Buffer = nowMs - lastMs > TimeoutMs ? key : Buffer + key;
        lastMs = nowMs;
        return Buffer;
    }

    public void Reset()
    {
        Buffer = "";
        lastMs = double.NegativeInfinity;
    }

    /// <summary>
    /// The first selectable entry whose trimmed label starts with <paramref name="prefix"/> (case-insensitive),
    /// or -1. An empty prefix matches nothing.
    /// </summary>
    public static int Find(string prefix, IReadOnlyList<string> labels, IReadOnlyList<bool> selectable)
    {
        ArgumentNullException.ThrowIfNull(labels);
        ArgumentNullException.ThrowIfNull(selectable);
        if (string.IsNullOrEmpty(prefix))
        {
            return -1;
        }
        int n = Math.Min(labels.Count, selectable.Count);
        for (int i = 0; i < n; i++)
        {
            if (selectable[i] && (labels[i] ?? "").Trim().StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }
}

/// <summary>Where a popup opens relative to its anchor (playground <c>place()</c> placements).</summary>
public enum UixPopupPlacement
{
    /// <summary>Below, left edges aligned (selects, dropdown menus).</summary>
    BottomStart,

    /// <summary>Below, right edges aligned (the "more" menu).</summary>
    BottomEnd,

    /// <summary>Below, centred.</summary>
    Bottom,

    /// <summary>At a point (context menus): to the right and below, flipped to stay on screen.</summary>
    Point,

    /// <summary>Above, centred (tooltips); flipped below when there is no room above.</summary>
    Top,
}

/// <summary>Result of <see cref="UixPopupLayout.Place"/>: the popup's top-left and whether it flipped above the anchor.</summary>
public readonly record struct UixPopupPosition(float X, float Y, bool Above);

/// <summary>Pure popup positioning (port of the playground's <c>place()</c>), in any consistent unit.</summary>
public static class UixPopupLayout
{
    /// <summary>Gap between anchor and popup (6px).</summary>
    public const float Offset = 6f;

    /// <summary>Minimum distance from the container edges (4px).</summary>
    public const float Margin = 4f;

    /// <summary>
    /// Places a <paramref name="width"/> x <paramref name="height"/> popup next to <paramref name="anchor"/>
    /// inside <paramref name="container"/>: below by default, flipped above when it does not fit below but
    /// fits above (<see cref="UixPopupPlacement.Top"/>: above, flipped below when it only fits there); point placement opens right/down and flips left/up at the edges. The result is clamped
    /// to stay <paramref name="margin"/> inside the container.
    /// </summary>
    public static UixPopupPosition Place(
        UixRect anchor, float width, float height, UixRect container, UixPopupPlacement placement, float offset = Offset, float margin = Margin)
    {
        float x;
        float y;
        bool above = false;
        if (placement == UixPopupPlacement.Point)
        {
            x = anchor.X;
            y = anchor.Y;
            if (x + width > container.Right - margin)
            {
                x = anchor.X - width;
            }
            if (y + height > container.Bottom - margin)
            {
                y = anchor.Y - height;
                above = true;
            }
        }
        else
        {
            bool fitsBelow = anchor.Bottom + offset + height <= container.Bottom - margin;
            bool fitsAbove = anchor.Y - offset - height >= container.Y + margin;
            above = placement == UixPopupPlacement.Top ? fitsAbove || !fitsBelow : !fitsBelow && fitsAbove;
            y = above ? anchor.Y - offset - height : anchor.Bottom + offset;
            x = placement switch
            {
                UixPopupPlacement.BottomEnd => anchor.Right - width,
                UixPopupPlacement.Bottom or UixPopupPlacement.Top => anchor.X + anchor.Width * 0.5f - width * 0.5f,
                _ => anchor.X,
            };
        }
        x = Math.Min(Math.Max(x, container.X + margin), container.Right - width - margin);
        y = Math.Min(Math.Max(y, container.Y + margin), container.Bottom - height - margin);
        return new UixPopupPosition(x, y, above);
    }

    /// <summary>
    /// The point a popup scales from while it opens (CSS transform-origin): the edge facing the anchor,
    /// at the aligned side.
    /// </summary>
    public static (float X, float Y) Origin(UixRect popup, UixPopupPlacement placement, bool above)
    {
        float x = placement switch
        {
            UixPopupPlacement.BottomEnd => popup.Right,
            UixPopupPlacement.Bottom or UixPopupPlacement.Top => popup.CenterX,
            _ => popup.X,
        };
        return (x, above ? popup.Bottom : popup.Y);
    }

    /// <summary>Scales <paramref name="rect"/> by <paramref name="scale"/> around (ox, oy).</summary>
    public static UixRect ScaleAbout(UixRect rect, float ox, float oy, float scale)
        => new(ox + (rect.X - ox) * scale, oy + (rect.Y - oy) * scale, rect.Width * scale, rect.Height * scale);
}

/// <summary>What a menu does after an item was activated.</summary>
public enum UixMenuActivationResult
{
    /// <summary>The item cannot be activated (disabled, separator, header).</summary>
    None,

    /// <summary>A command or radio item: the popup closes.</summary>
    Close,

    /// <summary>A checkbox item toggled: the popup stays open.</summary>
    StayOpen,
}

/// <summary>Pure menu rules: which items are selectable and what activating one does to the checked states.</summary>
public static class UixMenuLogic
{
    public static bool IsSelectable(UixMenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.Enabled && item.Kind is UixMenuItemKind.Action or UixMenuItemKind.Checkbox or UixMenuItemKind.Radio
            or UixMenuItemKind.Switch;
    }

    public static bool[] Selectable(IReadOnlyList<UixMenuItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var result = new bool[items.Count];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = IsSelectable(items[i]);
        }
        return result;
    }

    /// <summary>The items' initial checked states.</summary>
    public static bool[] InitialChecked(IReadOnlyList<UixMenuItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var result = new bool[items.Count];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = items[i].Checked;
        }
        return result;
    }

    /// <summary>
    /// Activates item <paramref name="index"/>, updating <paramref name="checkedStates"/> in place: a checkbox
    /// or switch flips (menu stays open), a radio becomes the only checked item of its group (menu closes), a command
    /// just closes the menu.
    /// </summary>
    public static UixMenuActivationResult Activate(IReadOnlyList<UixMenuItem> items, bool[] checkedStates, int index)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(checkedStates);
        if (index < 0 || index >= items.Count || index >= checkedStates.Length || !IsSelectable(items[index]))
        {
            return UixMenuActivationResult.None;
        }
        UixMenuItem item = items[index];
        switch (item.Kind)
        {
            case UixMenuItemKind.Checkbox:
            case UixMenuItemKind.Switch:
                checkedStates[index] = !checkedStates[index];
                return UixMenuActivationResult.StayOpen;
            case UixMenuItemKind.Radio:
                for (int i = 0; i < items.Count && i < checkedStates.Length; i++)
                {
                    if (items[i].Kind == UixMenuItemKind.Radio && string.Equals(items[i].Group, item.Group, StringComparison.Ordinal))
                    {
                        checkedStates[i] = i == index;
                    }
                }
                return UixMenuActivationResult.Close;
            default:
                return UixMenuActivationResult.Close;
        }
    }
}

/// <summary>Pure vertical menu layout (unscaled pixels): row heights, tops and hit testing.</summary>
public static class UixMenuLayout
{
    /// <summary>Height of an item of <paramref name="kind"/>: separators and headers have their own heights.</summary>
    public static float ItemHeight(UixMenuItemKind kind, float itemHeight, float separatorHeight, float headerHeight) => kind switch
    {
        UixMenuItemKind.Separator => separatorHeight,
        UixMenuItemKind.Header => headerHeight,
        _ => itemHeight,
    };

    /// <summary>Row tops: the first at <paramref name="inset"/>, then each after the previous plus <paramref name="gap"/>.</summary>
    public static float[] Tops(IReadOnlyList<float> heights, float inset, float gap)
    {
        ArgumentNullException.ThrowIfNull(heights);
        var tops = new float[heights.Count];
        float y = inset;
        for (int i = 0; i < tops.Length; i++)
        {
            tops[i] = y;
            y += heights[i] + gap;
        }
        return tops;
    }

    /// <summary>Panel height: insets on both sides, the rows and the gaps between them.</summary>
    public static float TotalHeight(IReadOnlyList<float> heights, float inset, float gap)
    {
        ArgumentNullException.ThrowIfNull(heights);
        float sum = 0f;
        foreach (float h in heights)
        {
            sum += h;
        }
        return 2f * inset + sum + gap * Math.Max(0, heights.Count - 1);
    }

    /// <summary>The row containing <paramref name="y"/> (panel-relative), -1 in a gap, an inset or outside.</summary>
    public static int IndexAt(IReadOnlyList<float> tops, IReadOnlyList<float> heights, float y)
    {
        ArgumentNullException.ThrowIfNull(tops);
        ArgumentNullException.ThrowIfNull(heights);
        int n = Math.Min(tops.Count, heights.Count);
        for (int i = 0; i < n; i++)
        {
            if (y >= tops[i] && y < tops[i] + heights[i])
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>
    /// Width of one item row (flex row with <paramref name="gap"/> between the present parts): padding,
    /// optional leading icon slot, the label, an optional shortcut (with its extra left padding) and an
    /// optional trailing check slot.
    /// </summary>
    public static float RowWidth(
        float paddingX, float gap, float leadWidth, float labelWidth, float shortcutWidth, float shortcutPadding, float trailWidth)
    {
        float width = 2f * paddingX;
        int parts = 0;
        foreach (float part in new[] { leadWidth, labelWidth, shortcutWidth, trailWidth })
        {
            if (part > 0f)
            {
                width += part;
                parts++;
            }
        }
        if (shortcutWidth > 0f)
        {
            width += shortcutPadding;
        }
        return width + gap * Math.Max(0, parts - 1);
    }

    /// <summary>Panel width for the widest row: insets added, clamped to [min, max] (min wins over max).</summary>
    public static float PanelWidth(float widestRow, float inset, float minWidth, float maxWidth)
        => Math.Max(minWidth, Math.Min(maxWidth, widestRow + 2f * inset));
}

/// <summary>Pure layout of chips on one line (the multi-select field).</summary>
public static class UixChipLayout
{
    /// <summary>
    /// How many chips (from the start) fit in <paramref name="available"/> width with <paramref name="gap"/>
    /// between them. When not all fit, room is kept for an overflow chip ("+N") of
    /// <paramref name="overflowWidth"/>(hidden count) after the shown chips.
    /// </summary>
    public static int FitCount(IReadOnlyList<float> widths, float available, float gap, Func<int, float> overflowWidth)
    {
        ArgumentNullException.ThrowIfNull(widths);
        ArgumentNullException.ThrowIfNull(overflowWidth);
        int n = widths.Count;
        float all = 0f;
        for (int i = 0; i < n; i++)
        {
            all += widths[i] + (i > 0 ? gap : 0f);
        }
        if (all <= available)
        {
            return n;
        }
        for (int k = n - 1; k >= 0; k--)
        {
            float used = 0f;
            for (int i = 0; i < k; i++)
            {
                used += widths[i] + gap;
            }
            if (used + overflowWidth(n - k) <= available)
            {
                return k;
            }
        }
        return 0;
    }

    /// <summary>
    /// Widths that put every chip of a row in <paramref name="available"/> with <paramref name="gap"/> between them, so none is dropped
    /// (STYLE-GUIDE §6 text fit, TY-06): all widths unchanged when they fit; else the widest chips are capped at one common width (as
    /// large as fits, never below <paramref name="minWidth"/> unless even that does not fit, then the room split evenly). The callers
    /// ellipsize the labels of capped chips and show the full label in a tooltip. Invalid widths count as 0; never negative.
    /// </summary>
    public static float[] ShareWidths(IReadOnlyList<float> widths, float available, float gap, float minWidth)
    {
        ArgumentNullException.ThrowIfNull(widths);
        int n = widths.Count;
        var result = new float[n];
        if (n == 0)
        {
            return result;
        }
        float room = Math.Max(0f, (float.IsFinite(available) ? available : 0f) - Math.Max(0f, float.IsFinite(gap) ? gap : 0f) * (n - 1));
        float total = 0f;
        for (int i = 0; i < n; i++)
        {
            result[i] = float.IsFinite(widths[i]) && widths[i] > 0f ? widths[i] : 0f;
            total += result[i];
        }
        if (total <= room)
        {
            return result;
        }
        // Water-fill: the largest cap c with sum(min(w, c)) <= room.
        float[] sorted = (float[])result.Clone();
        Array.Sort(sorted);
        float below = 0f;
        float cap = room / n;
        for (int i = 0; i < n; i++)
        {
            float c = (room - below) / (n - i);
            if (c <= sorted[i])
            {
                cap = c;
                break;
            }
            below += sorted[i];
        }
        float min = float.IsFinite(minWidth) && minWidth > 0f ? minWidth : 0f;
        float floorCap = min * n <= room ? min : room / n;
        cap = Math.Max(cap, floorCap);
        for (int i = 0; i < n; i++)
        {
            result[i] = Math.Min(result[i], cap);
        }
        return result;
    }

    /// <summary>Left edges of chips laid out from 0 with <paramref name="gap"/> between them.</summary>
    public static float[] Lefts(IReadOnlyList<float> widths, float gap)
    {
        ArgumentNullException.ThrowIfNull(widths);
        var lefts = new float[widths.Count];
        float x = 0f;
        for (int i = 0; i < lefts.Length; i++)
        {
            lefts[i] = x;
            x += widths[i] + gap;
        }
        return lefts;
    }
}

