using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Pure geometry of the restyled vertical tabs of the developer tool dialogs (run 2 item d1, switch
/// <see cref="UixVanillaUiConfig.RestyleDevToolDialogs"/>): vanilla <c>GuiDialogTransformEditor</c> (<c>.tfedit</c>) and
/// <c>GuiDialogSelboxEditor</c> (<c>.bsedit</c>), both composed as <see cref="ComposerName"/>, hang a
/// <c>GuiElementVerticalTabs</c> left of the window (bounds 300 wide, ending at the window's left edge).
/// <para>
/// The tabs keep vanilla's geometry: right-aligned in their bounds, vanilla's 25-unit rows with 5-unit spacing and each tab's
/// <c>PaddingTop</c> (device px, as vanilla passes it). The click area is vanilla's (<see cref="HitSlopLeft"/> px left slop; the spacing
/// below a tab belongs to it) and hover uses the same function. Only the tab width may grow, outward to the left, when the theme
/// label needs more room than vanilla's width (<see cref="TabWidth"/>). The themed look: a rail panel (<see cref="PanelRect"/>,
/// square right corners so it reads as attached to the window, <see cref="PanelRadii"/>) and one item per tab inset by
/// <see cref="PanelPadding"/> (<see cref="ItemRect"/>). Lengths are device px unless named unscaled.
/// </para>
/// </summary>
public static class UixDevToolTabsLayout
{
    /// <summary>Composer name of both vanilla dev tool editors (<c>CreateCompo("transformeditor", …)</c>).</summary>
    public const string ComposerName = "transformeditor";

    /// <summary>Vanilla tab row height, unscaled (<c>GuiElementVerticalTabs.unscaledTabHeight</c>).</summary>
    public const double TabHeight = 25.0;

    /// <summary>Vanilla spacing between tab rows, unscaled (<c>GuiElementVerticalTabs.unscaledTabSpacing</c>).</summary>
    public const double TabSpacing = 5.0;

    /// <summary>Vanilla's left click slop of a tab, device px (an unscaled literal in vanilla's hit test).</summary>
    public const double HitSlopLeft = 3.0;

    /// <summary>Padding of the rail panel around the tab items, unscaled (the shell inset padding).</summary>
    public const double PanelPadding = UixDialogShellLayout.InsetPadding;

    /// <summary>No tab under the point.</summary>
    public const int NoHit = -1;

    /// <summary>Whether <paramref name="composerName"/> is the dev tool editors' composer (ordinal).</summary>
    public static bool IsDevToolComposer(string? composerName) => string.Equals(composerName, ComposerName, StringComparison.Ordinal);

    /// <summary>
    /// The (uniform) themed tab width: vanilla's width, or the widest label plus its horizontal padding on both sides plus the panel
    /// padding on the window side when that is wider; never wider than <paramref name="maxWidth"/> (the tab bounds' inner width).
    /// Non-finite or negative inputs count as 0.
    /// </summary>
    public static double TabWidth(double vanillaWidth, double widestLabel, double labelPaddingX, double panelPadding, double maxWidth)
    {
        double wanted = Math.Max(Safe(vanillaWidth), Safe(widestLabel) + 2.0 * Safe(labelPaddingX) + Safe(panelPadding));
        return Math.Min(wanted, Safe(maxWidth));
    }

    /// <summary>Room for a label inside a tab of <paramref name="tabWidth"/> (never negative).</summary>
    public static double LabelRoom(double tabWidth, double labelPaddingX, double panelPadding)
        => Math.Max(0.0, Safe(tabWidth) - 2.0 * Safe(labelPaddingX) - Safe(panelPadding));

    /// <summary>
    /// Top of tab <paramref name="index"/> relative to the bounds top, like vanilla: each tab adds its own padding-top, then the
    /// row height and spacing of the tabs before it.
    /// </summary>
    public static double TabTop(IReadOnlyList<double> paddingTops, int index, double tabHeight, double spacing)
    {
        ArgumentNullException.ThrowIfNull(paddingTops);
        double top = 0.0;
        int last = Math.Min(index, paddingTops.Count - 1);
        for (int i = 0; i <= last; i++)
        {
            top += Safe(paddingTops[i]);
            if (i < index)
            {
                top += tabHeight + spacing;
            }
        }
        return top;
    }

    /// <summary>
    /// Vanilla's tab hit test with the themed width: (<paramref name="x"/>, <paramref name="y"/>) relative to the bounds' top-left,
    /// <paramref name="right"/> the column's right edge (the bounds' inner width). A tab is hit when
    /// <c>right - width - HitSlopLeft &lt; x &lt; right</c> and <c>top &lt; y &lt; top + tabHeight + spacing</c> (exclusive, like vanilla).
    /// Used for both hover and click.
    /// </summary>
    public static int HitTest(double x, double y, double right, double tabWidth, IReadOnlyList<double> paddingTops, double tabHeight, double spacing)
    {
        ArgumentNullException.ThrowIfNull(paddingTops);
        if (!(x > right - tabWidth - HitSlopLeft && x < right))
        {
            return NoHit;
        }
        double top = 0.0;
        for (int i = 0; i < paddingTops.Count; i++)
        {
            top += Safe(paddingTops[i]);
            if (y > top && y < top + tabHeight + spacing)
            {
                return i;
            }
            top += tabHeight + spacing;
        }
        return NoHit;
    }

    /// <summary>
    /// The rail panel behind the tabs: from <paramref name="panelPadding"/> left of the widest tab to the column's right edge (the
    /// window edge), from <paramref name="panelPadding"/> above the first tab to <paramref name="panelPadding"/> below the last.
    /// </summary>
    public static UixRect PanelRect(float right, float tabWidth, float firstTop, float lastBottom, float panelPadding)
        => new(right - tabWidth - panelPadding, firstTop - panelPadding, tabWidth + panelPadding,
            Math.Max(0f, lastBottom - firstTop) + 2f * panelPadding);

    /// <summary>A tab item: the tab's hit width minus the panel padding on the window side, one row high.</summary>
    public static UixRect ItemRect(float right, float tabWidth, float top, float tabHeight, float panelPadding)
        => new(right - tabWidth, top, Math.Max(0f, tabWidth - panelPadding), tabHeight);

    /// <summary>Panel corners: rounded on the left, square on the right (attached to the window's left edge).</summary>
    public static UixCornerRadii PanelRadii(float radius)
    {
        float r = float.IsFinite(radius) ? Math.Max(0f, radius) : 0f;
        return new UixCornerRadii(r, 0f, 0f, r);
    }

    private static double Safe(double v) => double.IsFinite(v) && v > 0.0 ? v : 0.0;
}
