using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Core;

/// <summary>
/// A text outline (stroke drawn under the glyph fill, Cairo <c>TextPath</c> + <c>StrokePreserve</c> + <c>Fill</c>, vanilla's
/// <see cref="CairoFont.StrokeWidth"/> / <see cref="CairoFont.StrokeColor"/>): the colour and the width in device px (0 = none).
/// <para>
/// A TEXT style class carries its outline in the border fields: <see cref="UixVisual.BorderColor"/> = outline colour,
/// <see cref="UixVisual.BorderWidth"/> = unscaled outline width (rounded per GUI scale, <see cref="UixPixel.Line"/>, R3), so a
/// <c>betteruix-styles</c> document restyles it like any other class (the playground exports <c>-webkit-text-stroke</c> of a classed text
/// element to these fields). First used by the main-menu credits (<c>mainmenu.credits.*</c>); the boss bar label
/// (<c>bossbar.label</c>) follows the same convention.
/// </para>
/// </summary>
/// <param name="Color">Outline colour (straight alpha).</param>
/// <param name="Width">Outline width in device px; 0 for no outline.</param>
public readonly record struct UixTextOutline(UixColor Color, float Width)
{
    /// <summary>No outline.</summary>
    public static UixTextOutline None => default;

    /// <summary>Whether anything is drawn: a positive, finite width and a visible colour.</summary>
    public bool IsVisible => Width > 0f && float.IsFinite(Width) && Color.A > 0f;

    /// <summary>
    /// Device px a text texture needs on every side so the outline is not clipped (half the stroke lies outside the glyphs; rounded
    /// up to whole px like vanilla's <c>GenOrUpdateTextTexture</c> does for a stroked font): ceil(<see cref="Width"/>), 0 when not visible.
    /// </summary>
    public int Padding => IsVisible ? (int)MathF.Ceiling(Width) : 0;

    /// <summary>
    /// The outline of a text class's <paramref name="visual"/> at GUI scale <paramref name="scale"/>: <see cref="UixVisual.BorderColor"/>,
    /// <see cref="UixVisual.BorderWidth"/> rounded per scale (<see cref="UixPixel.Line"/>; a non-positive or non-finite scale counts as 1).
    /// <see cref="None"/> when the width or the colour's alpha is 0 (or the width is not finite). The visual's
    /// <see cref="UixVisual.Opacity"/> is NOT applied: callers that fade the whole text (a draw tint) fade the outline with it.
    /// </summary>
    public static UixTextOutline Of(in UixVisual visual, float scale)
    {
        float unscaled = visual.BorderWidth;
        if (!(unscaled > 0f) || !float.IsFinite(unscaled) || !(visual.BorderColor.A > 0f))
        {
            return None;
        }
        float width = UixPixel.Line(unscaled, UixPixel.SafeScale(scale));
        return width > 0f ? new UixTextOutline(visual.BorderColor, width) : None;
    }

    /// <summary>
    /// <paramref name="font"/> with this outline (<see cref="CairoFont.WithStroke"/>; vanilla's text drawing and text textures stroke
    /// then fill); unchanged when <see cref="IsVisible"/> is false. Mutates and returns <paramref name="font"/>.
    /// </summary>
    public CairoFont ApplyTo(CairoFont font)
    {
        ArgumentNullException.ThrowIfNull(font);
        return IsVisible ? font.WithStroke(Color.ToDoubles(), Width) : font;
    }
}
