using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>Where a slot tag is drawn (render pixels).</summary>
/// <param name="Tag">The tag pill.</param>
/// <param name="TextX">Left edge of the text.</param>
/// <param name="IconCenterX">Centre of the trailing icon (0 when there is none).</param>
/// <param name="CenterY">Vertical centre of the text and the icon.</param>
public readonly record struct UixSlotTagGeometry(UixRect Tag, float TextX, float IconCenterX, float CenterY);

/// <summary>
/// The small tag drawn over a slot's top-left corner (batch 6d G8: the trader's price tags, approved design "price tags on slots"):
/// a pill with a short text and an optional trailing icon (the currency gear). Mirrored in the playground's <c>SLOT_TAG</c> block.
/// </summary>
public static class UixSlotTagLayout
{
    /// <summary>Distance of the tag from the slot's left edge.</summary>
    public const float InsetX = 2f;

    /// <summary>Distance of the tag from the slot's top edge.</summary>
    public const float InsetY = 1f;

    /// <summary>Horizontal padding inside the tag.</summary>
    public const float PaddingX = 3f;

    /// <summary>Tag height.</summary>
    public const float Height = 14f;

    /// <summary>Font size of the tag text (12, the hard floor, D5; was 10. Ink fits the 14 px tag: the line box is centred).</summary>
    public const float FontSize = 12f;

    /// <summary>Size of the trailing icon (icon scale xs 12, TY-09; was 10).</summary>
    public const float IconSize = UixIconScale.Xs;

    /// <summary>Gap between the text and the icon.</summary>
    public const float IconGap = 1f;

    /// <summary>
    /// The tag over <paramref name="slot"/> for a text <paramref name="textWidth"/> wide (render pixels) with or without the trailing
    /// icon, at <paramref name="scale"/> (GUI scale; NaN / 0 / negative = 1). The tag never gets wider than the slot minus both insets.
    /// </summary>
    public static UixSlotTagGeometry Compute(UixRect slot, float textWidth, bool withIcon, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float text = float.IsFinite(textWidth) && textWidth > 0f ? textWidth : 0f;
        float pad = PaddingX * s;
        float icon = withIcon ? IconSize * s : 0f;
        float gap = withIcon && text > 0f ? IconGap * s : 0f;
        float x = slot.X + InsetX * s;
        float y = slot.Y + InsetY * s;
        float width = pad + text + gap + icon + pad;
        float max = Math.Max(0f, slot.Width - 2f * InsetX * s);
        width = Math.Min(width, max);
        float height = Height * s;
        float centerY = y + height / 2f;
        float iconCenterX = withIcon ? Math.Min(x + pad + text + gap + icon / 2f, x + width - pad - icon / 2f) : 0f;
        return new UixSlotTagGeometry(new UixRect(x, y, width, height), x + pad, iconCenterX, centerY);
    }

    /// <summary>
    /// The widest text (render pixels) a tag over a slot <paramref name="slotWidth"/> wide can show without running under its trailing
    /// icon or out of the pill: the slot minus both insets, both paddings and, with the icon, the icon and its gap (never negative). The
    /// tag text is fitted to it with the ellipsis (STYLE-GUIDE §6 text fit, TY-06); <see cref="Compute"/> then never clamps the pill.
    /// </summary>
    public static float TextRoom(float slotWidth, bool withIcon, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float slot = float.IsFinite(slotWidth) && slotWidth > 0f ? slotWidth : 0f;
        float room = slot - 2f * InsetX * s - 2f * PaddingX * s - (withIcon ? (IconSize + IconGap) * s : 0f);
        return Math.Max(0f, room);
    }
}
