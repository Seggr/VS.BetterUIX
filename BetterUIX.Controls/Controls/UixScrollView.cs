using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A scrolling viewport (TODO-0016), vertical, optionally also horizontal (<see cref="HorizontalScroll"/>, TODO-0436). Add it with
/// <see cref="UixComposerExtensions.BeginUixScroll"/> / <see cref="UixComposerExtensions.EndUixScroll"/>:
/// every element added in between is laid out relative to <see cref="ContentBounds"/>, which moves up (and left) as
/// the view scrolls, and is clipped to the viewport.
/// <para>
/// Clipping: the extension wraps the children in the vanilla <c>BeginClip</c> / <c>EndClip</c>, which gives
/// every child the viewport as its <see cref="GuiElement.InsideClipBounds"/> (vanilla hit-testing then
/// ignores the parts outside) and pushes a scissor for children of the default draw order. Uix elements
/// clip themselves to their InsideClipBounds whatever their draw order (cards, field chrome), and the Uix
/// text editors clip the vanilla editor's own raw scissor to the viewport. Popup layers draw after the clip
/// ends (draw order 10), so select lists and menus opened from inside render above and outside the view;
/// they close when the view scrolls.
/// </para>
/// <para>
/// Input: the wheel over the viewport scrolls (smoothly, motion-fast), the thin scrollbar at the right edge
/// can be dragged and a press on its track pages towards the press. Moving the keyboard focus to a child
/// scrolls it into view. Static (baked) composer elements are not scrolled: use Uix elements inside.
/// Nested scroll views in one composer are not supported.
/// </para>
/// <para>
/// Horizontal (opt-in, <see cref="HorizontalScroll"/>): content wider than the viewport gets a second thin bar along the bottom edge
/// (same style classes, same drag / page behaviour); shift + wheel scrolls it (the plain wheel too while only that axis can scroll); keyboard
/// focus follow covers both axes. Each bar takes room from the other axis while it shows (<see cref="VerticalBarSpace"/>,
/// <see cref="HorizontalBarSpace"/>; <see cref="UixScrollAxes.Bars"/>), the tracks stop short of the corner where they meet, and a press
/// there belongs to neither bar. Off (default), the view behaves exactly like the vertical-only view.
/// </para>
/// The content height (and width) is measured from the children's bounds every frame (hidden elements included);
/// set <see cref="ContentHeight"/> / <see cref="ContentWidth"/> to override it.
/// </summary>
public class UixScrollView : UixElement
{
    /// <summary>Unscaled width reserved at the right edge for the scrollbar; lay content out this much narrower.</summary>
    public const float Gutter = 12f;

    /// <summary>Thumb width at rest and while hovered / dragged.</summary>
    public const float ThumbWidth = 6f;

    public const float ThumbHoverWidth = 8f;

    /// <summary>Distance of the thumb from the viewport's right, top and bottom edges.</summary>
    public const float EdgeInset = 2f;

    /// <summary>Extra space kept around a focused child scrolled into view.</summary>
    private const float FocusMargin = 8f;

    private readonly AnimatedValue<float> offset = AnimatedValue.Float(0f);
    private readonly AnimatedValue<float> offsetX = AnimatedValue.Float(0f);
    private readonly AnimatedValue<float> thumbHover = AnimatedValue.Float(0f);
    private readonly AnimatedValue<float> thumbHoverX = AnimatedValue.Float(0f);
    private readonly GuiComposer? composer;
    private float target;
    private float targetX;
    private float appliedOffset = float.NaN;
    private float appliedOffsetX;
    private double contentHeight;
    private double contentWidth;
    private float lastContent;
    private float lastViewport;
    private float lastContentWidth;
    private float lastViewportWidth;
    private UixScrollBars lastBars;
    private UixScrollAxis dragAxis;
    private float dragPointerStart;
    private float dragThumbStart;
    private GuiElement? lastFocused;
    private readonly List<(ElementBounds Area, GuiElement Target)> wheelHandOffs = new();

    /// <param name="composer">The hosting composer, used to follow its keyboard focus (optional).</param>
    public UixScrollView(ICoreClientAPI capi, ElementBounds viewport, double contentHeight = 0, GuiComposer? composer = null)
        : base(capi, viewport, UixSelectionStyles.NavClass)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        this.contentHeight = Math.Max(0, contentHeight);
        this.composer = composer;
        ContentBounds = ElementBounds.Fixed(0, 0, Math.Max(0, viewport.fixedWidth), Math.Max(viewport.fixedHeight, this.contentHeight));
    }

    /// <summary>The scrolled content's bounds (a child of the viewport); parent the scrolled elements to it.</summary>
    public ElementBounds ContentBounds { get; }

    /// <summary>Above the content (scrollbar on top), below popup layers.</summary>
    public override double DrawOrder => 5;

    /// <summary>Unscaled content height; 0 measures it from the children every frame.</summary>
    public double ContentHeight
    {
        get => contentHeight;
        set => contentHeight = Math.Max(0, value);
    }

    /// <summary>
    /// Unscaled content width for the horizontal axis (<see cref="HorizontalScroll"/>); 0 measures it from the children every frame (the
    /// rightmost child edge). <see cref="VerticalBarSpace"/> is added while the vertical bar shows.
    /// </summary>
    public double ContentWidth
    {
        get => contentWidth;
        set => contentWidth = Math.Max(0, value);
    }

    /// <summary>
    /// Whether content wider than the viewport scrolls horizontally (default false: vertical only, exactly as before). Set it before the
    /// first frame (after <see cref="UixComposerExtensions.BeginUixScroll"/>: <c>composer.GetUixScrollView(key)</c>).
    /// </summary>
    public bool HorizontalScroll { get; set; }

    /// <summary>
    /// Unscaled room the content needs right of its width while the vertical bar shows (horizontal axis only; default <see cref="Gutter"/>,
    /// the column the bar covers). 0 when the bar sits outside the content (a viewport that already reaches past it, like the character
    /// window's).
    /// </summary>
    public float VerticalBarSpace { get; set; } = Gutter;

    /// <summary>Unscaled room the content needs below its height while the horizontal bar shows (default <see cref="Gutter"/>).</summary>
    public float HorizontalBarSpace { get; set; } = Gutter;

    /// <summary>The scroll position being shown (unscaled; mid-animation values included).</summary>
    public float ScrollOffset => offset.Value;

    /// <summary>Where the view is scrolling to (unscaled).</summary>
    public float TargetOffset => target;

    /// <summary>The horizontal scroll position being shown (unscaled; 0 unless <see cref="HorizontalScroll"/>).</summary>
    public float HorizontalScrollOffset => offsetX.Value;

    /// <summary>Where the view is scrolling to horizontally (unscaled).</summary>
    public float HorizontalTargetOffset => targetX;

    /// <summary>Whether the content is taller than the viewport (as of the last frame).</summary>
    public bool CanScroll => lastBars.Vertical;

    /// <summary>Whether the content is wider than the viewport and <see cref="HorizontalScroll"/> is on (as of the last frame).</summary>
    public bool CanScrollHorizontally => lastBars.Horizontal;

    /// <summary>
    /// Whether moving the composer's keyboard focus to a child scrolls the child into view (default true). Turn it off when the child
    /// reveals its own parts instead (a nav list taller than the view: the whole list cannot be shown, its focused item can).
    /// </summary>
    public bool FollowsFocus { get; set; } = true;

    /// <summary>Raised when the target offset changes (unscaled).</summary>
    public Action<float>? OnScrolled { get; set; }

    /// <summary>Raised when the horizontal target offset changes (unscaled).</summary>
    public Action<float>? OnScrolledHorizontally { get; set; }

    /// <summary>Scrolls to <paramref name="value"/> (clamped on the next frame), animated or at once.</summary>
    public void ScrollTo(float value, bool animate = true)
    {
        SetTarget(value);
        if (!animate)
        {
            offset.SnapTo(target);
        }
    }

    /// <summary>Scrolls horizontally to <paramref name="value"/> (clamped on the next frame; 0 unless <see cref="HorizontalScroll"/>), animated or at once.</summary>
    public void ScrollHorizontallyTo(float value, bool animate = true)
    {
        SetTargetX(value);
        if (!animate)
        {
            offsetX.SnapTo(targetX);
        }
    }

    /// <summary>
    /// Whether (<paramref name="x"/>, <paramref name="y"/>) (render pixels) is over a scrollbar that shows (as of the last frame), or over the
    /// corner between two shown bars (<see cref="UixScrollAxes.HitTest"/>). Hosts that hide the pointer from clipped content use it to keep the
    /// content under the bars from hovering.
    /// </summary>
    public bool IsOverScrollbar(int x, int y)
    {
        if (!Visible)
        {
            return false;
        }
        return UixScrollAxes.HitTest(x, y, LayoutRect, lastBars, Gutter * GuiScale) switch
        {
            UixScrollPart.Vertical => lastBars.Vertical,
            UixScrollPart.Horizontal or UixScrollPart.Corner => true,
            _ => false,
        };
    }

    /// <summary>
    /// Offers the wheel over <paramref name="area"/> (bounds of a child, moving with the content) to <paramref name="target"/> before this
    /// view scrolls: an inner element that scrolls on its own (a clipped grid with its own scrollbar, as in a replacement window preview)
    /// gets the notches while the pointer is over its area. The composer offers the wheel to this view first (it is added before its
    /// children), so without this an inner scrollbar never sees it. What the target leaves unhandled scrolls the view. A target that is a
    /// <see cref="UixElement"/> with <see cref="UixElement.Visible"/> false is skipped. Nested Uix scroll views stay unsupported.
    /// </summary>
    public void HandOffWheel(ElementBounds area, GuiElement target)
    {
        ArgumentNullException.ThrowIfNull(area);
        ArgumentNullException.ThrowIfNull(target);
        wheelHandOffs.Add((area, target));
    }

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        appliedOffset = float.NaN;
        if (HorizontalScroll)
        {
            appliedOffsetX = float.NaN;
        }
    }

    /// <summary>Unscaled height of the content: the override, or the lowest child bottom below the content top.</summary>
    private float MeasureContent()
    {
        if (contentHeight > 0)
        {
            return (float)contentHeight;
        }
        double top = ContentBounds.renderY;
        double max = 0;
        foreach (ElementBounds child in ContentBounds.ChildBounds)
        {
            max = Math.Max(max, child.renderY + child.OuterHeight - top);
        }
        return (float)(max / GuiScale);
    }

    /// <summary>Unscaled width of the content: the override, or the rightmost child edge right of the content's left.</summary>
    private float MeasureContentWidth()
    {
        if (contentWidth > 0)
        {
            return (float)contentWidth;
        }
        double left = ContentBounds.renderX;
        double max = 0;
        foreach (ElementBounds child in ContentBounds.ChildBounds)
        {
            max = Math.Max(max, child.renderX + child.OuterWidth - left);
        }
        return (float)(max / GuiScale);
    }

    private void SetTarget(float value)
    {
        float clamped = lastViewport > 0f ? UixScrollLogic.Clamp(value, lastContent, lastViewport) : Math.Max(0f, value);
        if (MathF.Abs(clamped - target) < 0.001f)
        {
            return;
        }
        target = clamped;
        // Popups are positioned once, when they open: close them when their anchor moves.
        UixPopups.CloseAll();
        OnScrolled?.Invoke(target);
    }

    private void SetTargetX(float value)
    {
        float clamped = !HorizontalScroll ? 0f
            : lastViewportWidth > 0f ? UixScrollLogic.Clamp(value, lastContentWidth, lastViewportWidth) : Math.Max(0f, value);
        if (MathF.Abs(clamped - targetX) < 0.001f)
        {
            return;
        }
        targetX = clamped;
        UixPopups.CloseAll();
        OnScrolledHorizontally?.Invoke(targetX);
    }

    /// <summary>
    /// Moves the content bounds (whole render pixels keep the text crisp). The horizontal offset is only written while horizontal scrolling
    /// is (or was) in use, so a vertical-only view never touches <c>fixedX</c>.
    /// </summary>
    private void Apply(float value, float valueX)
    {
        float scale = GuiScale;
        float rounded = UixPixel.RoundHalfUp(value * scale) / scale;
        float roundedX = HorizontalScroll ? UixPixel.RoundHalfUp(valueX * scale) / scale : 0f;
        bool changed = rounded != appliedOffset;
        bool changedX = roundedX != appliedOffsetX;
        if (!changed && !changedX)
        {
            return;
        }
        if (changed)
        {
            appliedOffset = rounded;
            ContentBounds.fixedY = -rounded;
        }
        if (changedX)
        {
            appliedOffsetX = roundedX;
            ContentBounds.fixedX = -roundedX;
        }
        ContentBounds.CalcWorldBounds();
    }

    private float ShownOffsetX => HorizontalScroll ? UixScrollLogic.Clamp(offsetX.Value, lastContentWidth, lastViewportWidth) : 0f;

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixMotion motion = theme.Motion;
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        lastViewport = rect.Height / scale;
        lastViewportWidth = rect.Width / scale;
        lastBars = UixScrollAxes.Bars(HorizontalScroll ? MeasureContentWidth() : 0f, MeasureContent(), lastViewportWidth, lastViewport,
            HorizontalScroll, VerticalBarSpace, HorizontalBarSpace);
        lastContent = lastBars.ExtentHeight;
        lastContentWidth = lastBars.ExtentWidth;

        float clamped = UixScrollLogic.Clamp(target, lastContent, lastViewport);
        if (clamped != target)
        {
            target = clamped;
            offset.SnapTo(Math.Min(offset.Value, target));
        }
        float clampedX = HorizontalScroll ? UixScrollLogic.Clamp(targetX, lastContentWidth, lastViewportWidth) : 0f;
        if (clampedX != targetX)
        {
            targetX = clampedX;
            offsetX.SnapTo(Math.Min(offsetX.Value, targetX));
        }
        FollowFocus();
        if (dragAxis == UixScrollAxis.Vertical)
        {
            offset.SnapTo(target);
        }
        else
        {
            offset.AnimateTo(target, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        }
        offset.Update(deltaTime);
        if (HorizontalScroll)
        {
            if (dragAxis == UixScrollAxis.Horizontal)
            {
                offsetX.SnapTo(targetX);
            }
            else
            {
                offsetX.AnimateTo(targetX, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
            }
            offsetX.Update(deltaTime);
        }
        Apply(UixScrollLogic.Clamp(offset.Value, lastContent, lastViewport), ShownOffsetX);

        if (!lastBars.Vertical && !lastBars.Horizontal)
        {
            return;
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        UixScrollPart part = UixScrollAxes.HitTest(mx, my, rect, lastBars, Gutter * scale);
        // CL-10: one scrollbar set, resolved through scrollbar.track / scrollbar.thumb (style documents apply). The scroll view's track
        // is the class's resting colour faded in by the hover (default border 25 % x hover, the previous look); the thumb follows the
        // class's rest -> hover blend. The horizontal bar reuses both classes.
        if (lastBars.Vertical)
        {
            bool hot = dragAxis == UixScrollAxis.Vertical || (part == UixScrollPart.Vertical && IsPointerOver(mx, my));
            thumbHover.AnimateTo(hot ? 1f : 0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
            thumbHover.Update(deltaTime);
            float h = thumbHover.Value;

            (float start, float length) = Thumb();
            float width = (ThumbWidth + (ThumbHoverWidth - ThumbWidth) * h) * scale;
            float right = rect.Right - EdgeInset * scale;
            if (h > 0.001f)
            {
                var track = new UixRect(right - width, rect.Y + EdgeInset * scale, width, VerticalTrackLength() * scale);
                UixColor trackColor = UixScrollbarStyles.TrackColor(theme, 0f).MultiplyAlpha(h);
                runtime.Shapes.Draw(UixShapeStyle.Solid(track, trackColor, width * 0.5f) with { Opacity = visual.Opacity }, ZDepth);
            }
            var thumb = new UixRect(right - width, rect.Y + (EdgeInset + start) * scale, width, length * scale);
            UixColor color = UixScrollbarStyles.ThumbColor(theme, h);
            runtime.Shapes.Draw(UixShapeStyle.Solid(thumb, color, width * 0.5f) with { Opacity = visual.Opacity }, ZDepth);
        }
        if (lastBars.Horizontal)
        {
            bool hot = dragAxis == UixScrollAxis.Horizontal || (part == UixScrollPart.Horizontal && IsPointerOver(mx, my));
            thumbHoverX.AnimateTo(hot ? 1f : 0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
            thumbHoverX.Update(deltaTime);
            float h = thumbHoverX.Value;

            (float start, float length) = ThumbX();
            float thickness = (ThumbWidth + (ThumbHoverWidth - ThumbWidth) * h) * scale;
            float bottom = rect.Bottom - EdgeInset * scale;
            if (h > 0.001f)
            {
                var track = new UixRect(rect.X + EdgeInset * scale, bottom - thickness, HorizontalTrackLength() * scale, thickness);
                UixColor trackColor = UixScrollbarStyles.TrackColor(theme, 0f).MultiplyAlpha(h);
                runtime.Shapes.Draw(UixShapeStyle.Solid(track, trackColor, thickness * 0.5f) with { Opacity = visual.Opacity }, ZDepth);
            }
            var thumb = new UixRect(rect.X + (EdgeInset + start) * scale, bottom - thickness, length * scale, thickness);
            UixColor color = UixScrollbarStyles.ThumbColor(theme, h);
            runtime.Shapes.Draw(UixShapeStyle.Solid(thumb, color, thickness * 0.5f) with { Opacity = visual.Opacity }, ZDepth);
        }
    }

    private float VerticalTrackLength() => UixScrollAxes.VerticalTrack(lastViewport, lastBars.Horizontal);

    private float HorizontalTrackLength() => UixScrollAxes.HorizontalTrack(lastViewportWidth, lastBars.Vertical);

    /// <summary>Thumb start and length along the vertical track (unscaled), for the current offset.</summary>
    private (float Start, float Length) Thumb()
    {
        float track = VerticalTrackLength();
        float length = UixScrollLogic.ThumbLength(lastViewport, lastContent, track);
        float start = UixScrollLogic.ThumbStart(offset.Value, lastContent, lastViewport, track, length);
        return (start, length);
    }

    /// <summary>Thumb start and length along the horizontal track (unscaled), for the current offset.</summary>
    private (float Start, float Length) ThumbX()
    {
        float track = HorizontalTrackLength();
        float length = UixScrollLogic.ThumbLength(lastViewportWidth, lastContentWidth, track);
        float start = UixScrollLogic.ThumbStart(offsetX.Value, lastContentWidth, lastViewportWidth, track, length);
        return (start, length);
    }

    /// <summary>When the composer's focus moves to one of this view's children, scrolls it into view (both axes when horizontal is on).</summary>
    private void FollowFocus()
    {
        GuiElement? focused = FollowsFocus ? composer?.CurrentTabIndexElement : null;
        if (ReferenceEquals(focused, lastFocused))
        {
            return;
        }
        lastFocused = focused;
        if (focused is null || !ReferenceEquals(focused.InsideClipBounds, Bounds))
        {
            return;
        }
        float scale = GuiScale;
        float top = (float)((focused.Bounds.renderY - ContentBounds.renderY) / scale);
        float height = (float)(focused.Bounds.OuterHeight / scale);
        float visible = UixScrollAxes.VisibleLength(lastViewport, lastBars.Horizontal, HorizontalBarSpace);
        SetTarget(UixScrollLogic.EnsureVisible(target, top - FocusMargin, height + 2f * FocusMargin, visible, lastContent));
        if (HorizontalScroll)
        {
            float left = (float)((focused.Bounds.renderX - ContentBounds.renderX) / scale);
            float width = (float)(focused.Bounds.OuterWidth / scale);
            float visibleX = UixScrollAxes.VisibleLength(lastViewportWidth, lastBars.Vertical, VerticalBarSpace);
            SetTargetX(UixScrollLogic.EnsureVisible(targetX, left - FocusMargin, width + 2f * FocusMargin, visibleX, lastContentWidth));
        }
    }

    public override void OnMouseDown(ICoreClientAPI capi, MouseEvent args)
    {
        // Only presses on a shown scrollbar (or the corner between two) are ours; everything else reaches the content.
        if (!Visible || args.Button != EnumMouseButton.Left)
        {
            return;
        }
        UixScrollPart part = UixScrollAxes.HitTest(args.X, args.Y, LayoutRect, lastBars, Gutter * GuiScale);
        bool ours = part switch
        {
            UixScrollPart.Vertical => lastBars.Vertical,
            UixScrollPart.Horizontal or UixScrollPart.Corner => true,
            _ => false,
        };
        if (!ours || UixPopups.IsBlocked(this, args.X, args.Y))
        {
            return;
        }
        if (part == UixScrollPart.Vertical)
        {
            (float start, float length) = Thumb();
            float pointer = (args.Y - LayoutRect.Y) / GuiScale - EdgeInset;
            int direction = UixScrollLogic.TrackPageDirection(pointer, start, length);
            if (direction == 0)
            {
                dragAxis = UixScrollAxis.Vertical;
                dragPointerStart = args.Y;
                dragThumbStart = start;
            }
            else
            {
                SetTarget(UixScrollLogic.Page(target, direction, lastContent, lastViewport));
            }
        }
        else if (part == UixScrollPart.Horizontal)
        {
            (float start, float length) = ThumbX();
            float pointer = (args.X - LayoutRect.X) / GuiScale - EdgeInset;
            int direction = UixScrollLogic.TrackPageDirection(pointer, start, length);
            if (direction == 0)
            {
                dragAxis = UixScrollAxis.Horizontal;
                dragPointerStart = args.X;
                dragThumbStart = start;
            }
            else
            {
                SetTargetX(UixScrollLogic.Page(targetX, direction, lastContentWidth, lastViewportWidth));
            }
        }
        // The corner: taken (it belongs to neither bar), so the content under it is not pressed either.
        args.Handled = true;
    }

    public override void OnMouseMove(ICoreClientAPI capi, MouseEvent args)
    {
        if (dragAxis == UixScrollAxis.Vertical)
        {
            float track = VerticalTrackLength();
            float length = UixScrollLogic.ThumbLength(lastViewport, lastContent, track);
            float thumbStart = dragThumbStart + (args.Y - dragPointerStart) / GuiScale;
            SetTarget(UixScrollLogic.OffsetForThumb(thumbStart, lastContent, lastViewport, track, length));
            offset.SnapTo(target);
            Apply(target, ShownOffsetX);
        }
        else if (dragAxis == UixScrollAxis.Horizontal)
        {
            float track = HorizontalTrackLength();
            float length = UixScrollLogic.ThumbLength(lastViewportWidth, lastContentWidth, track);
            float thumbStart = dragThumbStart + (args.X - dragPointerStart) / GuiScale;
            SetTargetX(UixScrollLogic.OffsetForThumb(thumbStart, lastContentWidth, lastViewportWidth, track, length));
            offsetX.SnapTo(targetX);
            Apply(UixScrollLogic.Clamp(offset.Value, lastContent, lastViewport), targetX);
        }
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (dragAxis != UixScrollAxis.None)
        {
            dragAxis = UixScrollAxis.None;
            args.Handled = true;
        }
    }

    public override void OnMouseWheel(ICoreClientAPI capi, MouseWheelEventArgs args)
    {
        if (!Visible)
        {
            return;
        }
        int mx = capi.Input.MouseX;
        int my = capi.Input.MouseY;
        if (!IsPositionInside(mx, my) || UixPopups.IsBlocked(this, mx, my))
        {
            return;
        }
        foreach ((ElementBounds area, GuiElement target) in wheelHandOffs)
        {
            if (target is UixElement { Visible: false })
            {
                continue;
            }
            if (area.PointInside(mx, my))
            {
                target.OnMouseWheel(capi, args);
                if (args.IsHandled)
                {
                    return;
                }
            }
        }
        // Key state through the safe wrapper (never throws; read only when the horizontal axis is on).
        bool shift = HorizontalScroll && (UixSafeApi.IsKeyDown(capi.Input, (int)GlKeys.ShiftLeft) || UixSafeApi.IsKeyDown(capi.Input, (int)GlKeys.ShiftRight));
        switch (UixScrollAxes.WheelAxis(shift, HorizontalScroll, lastBars))
        {
            case UixScrollAxis.Vertical:
                SetTarget(UixScrollLogic.Wheel(target, args.deltaPrecise, lastContent, lastViewport));
                args.SetHandled(true);
                break;
            case UixScrollAxis.Horizontal:
                SetTargetX(UixScrollLogic.Wheel(targetX, args.deltaPrecise, lastContentWidth, lastViewportWidth));
                args.SetHandled(true);
                break;
        }
    }

    protected override void OnHidden() => dragAxis = UixScrollAxis.None;
}
