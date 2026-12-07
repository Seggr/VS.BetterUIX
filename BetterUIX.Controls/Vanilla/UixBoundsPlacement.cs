using System;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Moves existing (vanilla or other-mod) <see cref="ElementBounds"/> to a fixed rect inside their parent, for layouts that re-place
/// elements another party already composed (the BetterMods mod manager layout).
/// <para>
/// Vanilla quirk this exists for: <c>ElementBounds.CalcWorldBounds</c> derives <see cref="ElementBounds.absMarginX"/> /
/// <see cref="ElementBounds.absMarginY"/> from <see cref="ElementBounds.Alignment"/>, but the <see cref="EnumDialogArea.None"/> case
/// writes nothing, so switching a bounds that was already calculated with an alignment (CenterFixed, RightFixed, ...) to None keeps the
/// old margin for good. The element then draws and takes clicks that stale margin away from its fixed position (Apply Profile was
/// centred over the mod list; the right-aligned header and footer buttons were pushed out of the window). Every re-placement
/// therefore clears the margins along with the alignment.
/// </para>
/// </summary>
public static class UixBoundsPlacement
{
    /// <summary>
    /// Puts <paramref name="bounds"/> at the unscaled rect (<paramref name="x"/>, <paramref name="y"/>, <paramref name="width"/>,
    /// <paramref name="height"/>) relative to its parent's content origin: fixed sizing, no alignment (and no margin left over from
    /// one), no alignment offsets, no padding, no left-of reference. Scaling stays vanilla's (<c>CalcWorldBounds</c> scales the fixed
    /// values by the GUI scale). Parent and children are not touched.
    /// </summary>
    public static void PlaceFixed(ElementBounds bounds, double x, double y, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        ClearAlignment(bounds);
        bounds.horizontalSizing = ElementSizing.Fixed;
        bounds.verticalSizing = ElementSizing.Fixed;
        bounds.LeftOfBounds = null;
        bounds.fixedOffsetX = 0;
        bounds.fixedOffsetY = 0;
        bounds.fixedPaddingX = 0;
        bounds.fixedPaddingY = 0;
        bounds.fixedX = x;
        bounds.fixedY = y;
        bounds.fixedWidth = width;
        bounds.fixedHeight = height;
    }

    /// <summary>
    /// Sets <see cref="EnumDialogArea.None"/> and clears the margins a previous alignment left in
    /// <see cref="ElementBounds.absMarginX"/> / <see cref="ElementBounds.absMarginY"/> (see the class summary).
    /// </summary>
    public static void ClearAlignment(ElementBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        bounds.Alignment = EnumDialogArea.None;
        bounds.absMarginX = 0;
        bounds.absMarginY = 0;
    }
}
