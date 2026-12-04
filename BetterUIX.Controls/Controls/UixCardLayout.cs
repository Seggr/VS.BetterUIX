using System;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// GL- and Cairo-free vertical layout of a <see cref="UixCard"/>, in unscaled pixels. A card stacks, top
/// to bottom: padding, title, body, child content (space reserved for elements placed on the card),
/// footer, padding. Empty sections (height 0 or less) take no space and add no gap.
/// </summary>
public static class UixCardLayout
{
    /// <summary>
    /// Distance from the card's top edge to where child content starts: below the title and body plus a
    /// section gap after each of them that is present.
    /// </summary>
    public static double ContentTop(double padding, double sectionGap, double titleHeight, double bodyHeight)
    {
        double y = Math.Max(0, padding);
        if (titleHeight > 0)
        {
            y += titleHeight + sectionGap;
        }
        if (bodyHeight > 0)
        {
            y += bodyHeight + sectionGap;
        }
        return y;
    }

    /// <summary>
    /// Content-driven card height: both paddings plus every present section, with one
    /// <paramref name="sectionGap"/> between consecutive present sections.
    /// </summary>
    public static double AutoHeight(
        double padding,
        double sectionGap,
        double titleHeight,
        double bodyHeight,
        double contentHeight,
        double footerHeight)
    {
        double total = 2 * Math.Max(0, padding);
        int present = 0;
        foreach (double h in new[] { titleHeight, bodyHeight, contentHeight, footerHeight })
        {
            if (h > 0)
            {
                total += h;
                present++;
            }
        }
        if (present > 1)
        {
            total += (present - 1) * sectionGap;
        }
        return total;
    }

    /// <summary>
    /// Footer top, measured from the card's top edge: anchored to the bottom padding, so an auto-height
    /// card places it right after the content and a taller fixed-height card keeps it at the bottom.
    /// </summary>
    public static double FooterTop(double cardHeight, double padding, double footerHeight)
        => cardHeight - Math.Max(0, padding) - Math.Max(0, footerHeight);
}
