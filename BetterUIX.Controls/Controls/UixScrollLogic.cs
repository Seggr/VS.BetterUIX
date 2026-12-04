using System;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Pure scrolling maths for scroll views and scrolling popup lists, in one consistent unit (unscaled
/// pixels in the controls). The offset is how far the content is scrolled: 0 shows its top,
/// <see cref="MaxOffset"/> its bottom.
/// </summary>
public static class UixScrollLogic
{
    /// <summary>Content scrolled per wheel notch (about three text lines).</summary>
    public const float WheelStep = 48f;

    /// <summary>Shortest scrollbar thumb.</summary>
    public const float MinThumb = 24f;

    /// <summary>Fraction of the viewport a page step (track click) scrolls; the rest stays visible for context.</summary>
    public const float PageFraction = 0.9f;

    /// <summary>The largest offset: how much taller the content is than the viewport (0 when it fits).</summary>
    public static float MaxOffset(float contentHeight, float viewportHeight)
        => Math.Max(0f, Sanitize(contentHeight) - Math.Max(0f, Sanitize(viewportHeight)));

    /// <summary>Whether the content is taller than the viewport (by more than half a pixel).</summary>
    public static bool CanScroll(float contentHeight, float viewportHeight) => MaxOffset(contentHeight, viewportHeight) > 0.5f;

    /// <summary><paramref name="offset"/> clamped to 0..<see cref="MaxOffset"/> (NaN becomes 0).</summary>
    public static float Clamp(float offset, float contentHeight, float viewportHeight)
        => Math.Clamp(Sanitize(offset), 0f, MaxOffset(contentHeight, viewportHeight));

    /// <summary>
    /// Thumb length for a track of <paramref name="trackLength"/>: proportional to the visible fraction,
    /// at least <paramref name="minThumb"/> (but never longer than the track). The whole track when the
    /// content fits.
    /// </summary>
    public static float ThumbLength(float viewportHeight, float contentHeight, float trackLength, float minThumb = MinThumb)
    {
        float track = Math.Max(0f, Sanitize(trackLength));
        float content = Sanitize(contentHeight);
        float viewport = Math.Max(0f, Sanitize(viewportHeight));
        if (track <= 0f || content <= viewport || content <= 0f)
        {
            return track;
        }
        return Math.Clamp(track * viewport / content, Math.Min(Math.Max(0f, minThumb), track), track);
    }

    /// <summary>Distance of the thumb's start from the track's start for <paramref name="offset"/>.</summary>
    public static float ThumbStart(float offset, float contentHeight, float viewportHeight, float trackLength, float thumbLength)
    {
        float max = MaxOffset(contentHeight, viewportHeight);
        float range = Math.Max(0f, trackLength - thumbLength);
        if (max <= 0f || range <= 0f)
        {
            return 0f;
        }
        return range * Clamp(offset, contentHeight, viewportHeight) / max;
    }

    /// <summary>The offset that puts the thumb's start at <paramref name="thumbStart"/> (thumb dragging); inverse of <see cref="ThumbStart"/>.</summary>
    public static float OffsetForThumb(float thumbStart, float contentHeight, float viewportHeight, float trackLength, float thumbLength)
    {
        float max = MaxOffset(contentHeight, viewportHeight);
        float range = Math.Max(0f, trackLength - thumbLength);
        if (max <= 0f || range <= 0f)
        {
            return 0f;
        }
        return Math.Clamp(Sanitize(thumbStart), 0f, range) / range * max;
    }

    /// <summary>
    /// The offset after turning the wheel by <paramref name="notches"/> (positive = wheel up = towards the
    /// top, as the game reports it), clamped.
    /// </summary>
    public static float Wheel(float offset, float notches, float contentHeight, float viewportHeight, float step = WheelStep)
        => Clamp(offset - Sanitize(notches) * step, contentHeight, viewportHeight);

    /// <summary>The offset one page up (<paramref name="direction"/> &lt; 0) or down (&gt; 0), clamped.</summary>
    public static float Page(float offset, int direction, float contentHeight, float viewportHeight)
        => Clamp(offset + Math.Sign(direction) * Math.Max(0f, viewportHeight) * PageFraction, contentHeight, viewportHeight);

    /// <summary>
    /// Which way a press on the track at <paramref name="pointer"/> pages: -1 above the thumb, +1 below it,
    /// 0 on the thumb (all measured along the track).
    /// </summary>
    public static int TrackPageDirection(float pointer, float thumbStart, float thumbLength)
        => pointer < thumbStart ? -1 : pointer >= thumbStart + thumbLength ? 1 : 0;

    /// <summary>
    /// The smallest change of <paramref name="offset"/> that shows the item spanning
    /// <paramref name="itemTop"/>..<paramref name="itemTop"/>+<paramref name="itemHeight"/> (content
    /// coordinates) completely; an item taller than the viewport aligns its top. Clamped.
    /// </summary>
    public static float EnsureVisible(float offset, float itemTop, float itemHeight, float viewportHeight, float contentHeight)
    {
        float o = Sanitize(offset);
        float top = Sanitize(itemTop);
        float bottom = top + Math.Max(0f, Sanitize(itemHeight));
        float viewport = Math.Max(0f, Sanitize(viewportHeight));
        if (top < o || bottom - top > viewport)
        {
            o = top;
        }
        else if (bottom > o + viewport)
        {
            o = bottom - viewport;
        }
        return Clamp(o, contentHeight, viewportHeight);
    }

    private static float Sanitize(float value) => float.IsNaN(value) ? 0f : value;
}

/// <summary>Pure positioning of draggable boxes (modal dialogs, the showcase window).</summary>
public static class UixDragLogic
{
    /// <summary>Horizontal part of a dragged box that always stays inside the container (playground: 80px).</summary>
    public const float KeepVisibleX = 80f;

    /// <summary>Vertical room kept for the title bar at the container's bottom (playground: 48px).</summary>
    public const float KeepVisibleY = 48f;

    /// <summary>
    /// Clamps the top-left of a dragged box of <paramref name="width"/> inside a container (origin 0, 0)
    /// like the playground modal: at least <paramref name="keepX"/> pixels stay visible horizontally, the top
    /// never leaves the container and the title bar keeps <paramref name="keepY"/> pixels at the bottom.
    /// </summary>
    public static (float X, float Y) Clamp(
        float x, float y, float width, float containerWidth, float containerHeight, float keepX = KeepVisibleX, float keepY = KeepVisibleY)
    {
        float minX = -Math.Max(0f, width) + keepX;
        float maxX = Math.Max(minX, containerWidth - keepX);
        float maxY = Math.Max(0f, containerHeight - keepY);
        return (Math.Clamp(float.IsNaN(x) ? 0f : x, minX, maxX), Math.Clamp(float.IsNaN(y) ? 0f : y, 0f, maxY));
    }

    /// <summary>
    /// Initial top-left of a modal: horizontally centred, vertically a little above centre (free space split
    /// 1 : 1.4, playground <c>/ 2.4</c>), at least <paramref name="margin"/> from the top-left.
    /// </summary>
    public static (float X, float Y) Center(float width, float height, float containerWidth, float containerHeight, float margin = 8f)
        => (Math.Max(margin, (containerWidth - width) / 2f), Math.Max(margin, (containerHeight - height) / 2.4f));
}
