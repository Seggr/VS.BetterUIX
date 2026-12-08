using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Per-item interaction states of composite controls (tabs, segments, accordion headers, list / table rows; audit ST-01): one
/// element draws many items, so the element's own state machine cannot pick an item's look. Each item resolves its style class's
/// states instead: Normal blended toward Hover by the item's hover animation, then toward Active (pressed: STYLE-GUIDE 10.1, darken
/// + <c>OffsetY</c> +1, elevation 0) by its press animation. Pure.
/// </summary>
public static class UixItemStates
{
    /// <summary>How far a neutral item wash darkens while pressed (the <c>button.ghost</c> / stepper recipe: darken 20 %).</summary>
    public const float PressDarken = 0.2f;

    /// <summary>Vertical shift of a pressed item (STYLE-GUIDE 10.1: <c>OffsetY</c> +1).</summary>
    public const float PressOffsetY = 1f;

    /// <summary>
    /// The item look for hover <paramref name="hover"/> and press <paramref name="pressed"/> (both 0..1, clamped):
    /// <c>Lerp(Lerp(Normal, Hover, hover), Active, pressed)</c>.
    /// </summary>
    public static UixVisual Blend(UixStateStyles styles, float hover, float pressed)
    {
        ArgumentNullException.ThrowIfNull(styles);
        UixVisual rest = UixVisual.Lerp(styles.Normal, styles.Hover, Math.Clamp(hover, 0f, 1f));
        return UixVisual.Lerp(rest, styles.Active, Math.Clamp(pressed, 0f, 1f));
    }

    /// <summary>
    /// Target of an item's press animation: 1 while the pointer pressed item <paramref name="index"/> and is still over it (like the
    /// element's Active state, which also needs the pointer inside), else 0.
    /// </summary>
    public static float PressTarget(int index, int pressedIndex, int hoveredIndex)
        => index >= 0 && index == pressedIndex && index == hoveredIndex ? 1f : 0f;

    /// <summary>The pressed version of a neutral item wash: <paramref name="wash"/> darkened by <see cref="PressDarken"/>, alpha kept.</summary>
    public static UixColor PressedWash(UixColor wash) => wash.Darken(PressDarken);

    /// <summary>
    /// The standard pressed state for an item class whose hover is a neutral wash: the hover look with the wash darkened
    /// (<see cref="PressedWash"/>), moved down <see cref="PressOffsetY"/>, elevation 0.
    /// </summary>
    public static UixVisual Pressed(UixVisual hover)
        => hover.WithGradient(PressedWash(hover.FillFrom), PressedWash(hover.FillTo), hover.GradientAngle) with
        {
            OffsetY = PressOffsetY,
            Elevation = 0f,
        };
}
