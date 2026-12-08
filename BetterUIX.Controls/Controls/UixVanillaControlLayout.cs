using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>The themed slider's parts in render pixels (<see cref="UixVanillaControlLayout.Slider"/>).</summary>
/// <param name="Track">The track, centred vertically over vanilla's mouse range.</param>
/// <param name="Fill">The filled part of the track (left end to the thumb centre).</param>
/// <param name="Thumb">The thumb disc.</param>
/// <param name="ThumbCenterX">The thumb centre: exactly where vanilla maps the mouse to the current value.</param>
/// <param name="Fraction">The value's position in the range, 0..1.</param>
public readonly record struct UixSliderControlGeometry(UixRect Track, UixRect Fill, UixRect Thumb, float ThumbCenterX, float Fraction);

/// <summary>
/// Pure geometry of the castable vanilla control subclasses (batch 7c: <see cref="UixToggleButton"/>, <see cref="UixDropDown"/>,
/// <see cref="UixSliderControl"/>). Every hit area stays vanilla's; these helpers only place the themed drawing inside it, so clicks land where
/// the drawing says. Lengths are unscaled (multiply by the GUI scale times the element's own <c>Scale</c>) unless noted.
/// </summary>
public static class UixVanillaControlLayout
{
    /// <summary>Inset of a toggle / icon button's icon from its edges (vanilla draws the icon 4 px in).</summary>
    public const float ToggleIconInset = 4f;

    /// <summary>Width of the dropdown's arrow column (vanilla: 20 x Scale, also the room its value text leaves free).</summary>
    public const float DropDownArrowWidth = 20f;

    /// <summary>Chevron size in the dropdown's arrow column.</summary>
    public const float DropDownChevronSize = 12f;

    /// <summary>Height of one list row (vanilla <c>GuiElementListMenu.unscaledLineHeight</c>; rows are hit-tested by vanilla at this pitch).</summary>
    public const float ListLineHeight = 30f;

    /// <summary>Left inset of a list row's label (vanilla 5).</summary>
    public const float ListTextInset = 5f;

    /// <summary>Inset of a row highlight inside the list box.</summary>
    public const float ListRowInset = 2f;

    /// <summary>Gap between a multi-select row's check box and its label (vanilla: the box column is the font height + 10).</summary>
    public const float ListCheckGap = 10f;

    /// <summary>Left inset of a multi-select row's check box (vanilla 4).</summary>
    public const float ListCheckInset = 4f;

    /// <summary>Width of vanilla's list scrollbar lane at the right edge (presses there scroll instead of selecting).</summary>
    public const float ListScrollbarWidth = UixScrollbarStyles.CompactLane; // named compact lane (D24)

    /// <summary>Vanilla slider padding (track inset and the start of the mouse range).</summary>
    public const float SliderPadding = 4f;

    /// <summary>Vanilla slider handle width (half of it is cut from the end of the mouse range).</summary>
    public const float SliderHandleWidth = 15f;

    /// <summary>Themed track thickness.</summary>
    public const float SliderTrackHeight = 6f;

    /// <summary>Themed thumb diameter.</summary>
    public const float SliderThumbSize = 16f;

    /// <summary>Gap between the value bubble and the top of the slider (vanilla 20).</summary>
    public const float SliderBubbleGap = 6f;

    /// <summary>Horizontal padding of the value bubble text.</summary>
    public const float SliderBubblePaddingX = 7f;

    /// <summary>Vertical padding of the value bubble text.</summary>
    public const float SliderBubblePaddingY = 3f;

    /// <summary>
    /// The icon area of a toggle / icon button with <paramref name="bounds"/> (render pixels) at <paramref name="unit"/> render pixels per
    /// unscaled pixel: vanilla's box, <see cref="ToggleIconInset"/> in from the left and top and twice that narrower and lower (never negative).
    /// </summary>
    public static UixRect ToggleIconRect(UixRect bounds, float unit)
    {
        float inset = ToggleIconInset * Safe(unit, 1f);
        return new UixRect(bounds.X + inset, bounds.Y + inset, Math.Max(0f, bounds.Width - 2f * inset), Math.Max(0f, bounds.Height - 2f * inset));
    }

    /// <summary>
    /// The arrow column of a dropdown with <paramref name="bounds"/> (render pixels): the right <see cref="DropDownArrowWidth"/> x
    /// <paramref name="unit"/> pixels (at most the whole width), full height.
    /// </summary>
    public static UixRect DropDownArrowRect(UixRect bounds, float unit)
    {
        float w = Math.Min(Math.Max(0f, bounds.Width), DropDownArrowWidth * Safe(unit, 1f));
        return new UixRect(bounds.Right - w, bounds.Y, w, bounds.Height);
    }

    /// <summary>
    /// The render-pixel rectangle of list row <paramref name="index"/>: rows start at <paramref name="top"/> (the list box top), pitch
    /// <see cref="ListLineHeight"/> x <paramref name="unit"/>, shifted up by <paramref name="scroll"/>; inset by <see cref="ListRowInset"/> inside
    /// the box (<paramref name="left"/>, <paramref name="width"/>) minus the scrollbar lane when <paramref name="scrolls"/>.
    /// </summary>
    public static UixRect ListRowRect(float left, float top, float width, int index, float unit, float scroll, bool scrolls)
    {
        float u = Safe(unit, 1f);
        float pitch = ListLineHeight * u;
        float inset = ListRowInset * u;
        float lane = scrolls ? ListScrollbarWidth * u : 0f;
        return new UixRect(left + inset, top + index * pitch - Safe(scroll, 0f) + inset, Math.Max(0f, width - 2f * inset - lane), Math.Max(0f, pitch - 2f * inset));
    }

    /// <summary>
    /// The check box of a multi-select row <paramref name="row"/> (render pixels): <paramref name="size"/> square (the font height in vanilla),
    /// <see cref="ListCheckInset"/> x <paramref name="unit"/> in from the row's left, vertically centred.
    /// </summary>
    public static UixRect ListCheckRect(UixRect row, float size, float unit)
    {
        float s = Math.Max(0f, Safe(size, 0f));
        return new UixRect(row.X + ListCheckInset * Safe(unit, 1f), row.Y + (row.Height - s) / 2f, s, s);
    }

    /// <summary>
    /// The left edge of a list row's label inside a box starting at <paramref name="left"/>: vanilla's <see cref="ListTextInset"/> plus, for
    /// multi-select lists, the check column (<paramref name="checkSize"/> + <see cref="ListCheckGap"/>), all x <paramref name="unit"/>.
    /// </summary>
    public static float ListTextX(float left, bool multiSelect, float checkSize, float unit)
    {
        float u = Safe(unit, 1f);
        float check = multiSelect ? Math.Max(0f, Safe(checkSize, 0f)) + ListCheckGap * u : 0f;
        return left + ListTextInset * u + check;
    }

    /// <summary>The position of <paramref name="value"/> in [<paramref name="min"/>, <paramref name="max"/>], clamped to 0..1 (0 for an empty range).</summary>
    public static float SliderFraction(int value, int min, int max)
    {
        if (max <= min)
        {
            return 0f;
        }
        return Math.Clamp((float)((value - (double)min) / (max - (double)min)), 0f, 1f);
    }

    /// <summary>
    /// The themed slider inside <paramref name="bounds"/> (render pixels). Vanilla maps the mouse x to a value over
    /// [<c>x + padding</c>, <c>x + padding + range</c>] with <c>range = width - 2 padding - handleWidth / 2</c>; the track spans exactly that range
    /// and the thumb centre sits on the current value, so a click under the thumb keeps the value. <paramref name="padding"/> and
    /// <paramref name="handleWidth"/> are vanilla's render-pixel values; <paramref name="trackHeight"/> / <paramref name="thumbSize"/> are render pixels.
    /// </summary>
    public static UixSliderControlGeometry Slider(UixRect bounds, float padding, float handleWidth, int value, int min, int max, float trackHeight,
        float thumbSize)
    {
        float pad = Math.Max(0f, Safe(padding, 0f));
        float range = Math.Max(0f, bounds.Width - 2f * pad - Math.Max(0f, Safe(handleWidth, 0f)) / 2f);
        float fraction = SliderFraction(value, min, max);
        float left = bounds.X + pad;
        float th = Math.Clamp(Safe(trackHeight, 0f), 0f, Math.Max(0f, bounds.Height));
        float cy = bounds.Y + bounds.Height / 2f;
        var track = new UixRect(left, cy - th / 2f, range, th);
        float thumbX = left + range * fraction;
        float ts = Math.Max(0f, Safe(thumbSize, 0f));
        return new UixSliderControlGeometry(track, track with { Width = range * fraction }, new UixRect(thumbX - ts / 2f, cy - ts / 2f, ts, ts), thumbX,
            fraction);
    }

    /// <summary>
    /// The value bubble above a slider thumb: <paramref name="textWidth"/> x <paramref name="textHeight"/> plus the paddings (x <paramref name="unit"/>),
    /// centred on <paramref name="thumbCenterX"/> and <see cref="SliderBubbleGap"/> x <paramref name="unit"/> above <paramref name="sliderTop"/>
    /// (all render pixels).
    /// </summary>
    public static UixRect SliderBubble(float thumbCenterX, float sliderTop, float textWidth, float textHeight, float unit)
    {
        float u = Safe(unit, 1f);
        float w = Math.Max(0f, Safe(textWidth, 0f)) + 2f * SliderBubblePaddingX * u;
        float h = Math.Max(0f, Safe(textHeight, 0f)) + 2f * SliderBubblePaddingY * u;
        return new UixRect(UixPixel.RoundHalfUp(thumbCenterX - w / 2f), UixPixel.RoundHalfUp(sliderTop - SliderBubbleGap * u - h), w, h);
    }

    private static float Safe(float value, float fallback) => float.IsFinite(value) ? value : fallback;
}
