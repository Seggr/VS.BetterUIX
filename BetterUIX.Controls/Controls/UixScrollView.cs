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
/// A vertical scrolling viewport (TODO-0016). Add it with
/// <see cref="UixComposerExtensions.BeginUixScroll"/> / <see cref="UixComposerExtensions.EndUixScroll"/>:
/// every element added in between is laid out relative to <see cref="ContentBounds"/>, which moves up as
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
/// The content height is measured from the children's bounds every frame (hidden elements included);
/// set <see cref="ContentHeight"/> to override it.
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
    private readonly AnimatedValue<float> thumbHover = AnimatedValue.Float(0f);
    private readonly GuiComposer? composer;
    private float target;
    private float appliedOffset = float.NaN;
    private double contentHeight;
    private float lastContent;
    private float lastViewport;
    private bool dragging;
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

    /// <summary>The scroll position being shown (unscaled; mid-animation values included).</summary>
    public float ScrollOffset => offset.Value;

    /// <summary>Where the view is scrolling to (unscaled).</summary>
    public float TargetOffset => target;

    /// <summary>Whether the content is taller than the viewport (as of the last frame).</summary>
    public bool CanScroll => UixScrollLogic.CanScroll(lastContent, lastViewport);

    /// <summary>
    /// Whether moving the composer's keyboard focus to a child scrolls the child into view (default true). Turn it off when the child
    /// reveals its own parts instead (a nav list taller than the view: the whole list cannot be shown, its focused item can).
    /// </summary>
    public bool FollowsFocus { get; set; } = true;

    /// <summary>Raised when the target offset changes (unscaled).</summary>
    public Action<float>? OnScrolled { get; set; }

    /// <summary>Scrolls to <paramref name="value"/> (clamped on the next frame), animated or at once.</summary>
    public void ScrollTo(float value, bool animate = true)
    {
        SetTarget(value);
        if (!animate)
        {
            offset.SnapTo(target);
        }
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

    /// <summary>Moves the content bounds (whole render pixels keep the text crisp).</summary>
    private void Apply(float value)
    {
        float scale = GuiScale;
        float rounded = UixPixel.RoundHalfUp(value * scale) / scale;
        if (rounded == appliedOffset)
        {
            return;
        }
        appliedOffset = rounded;
        ContentBounds.fixedY = -rounded;
        ContentBounds.CalcWorldBounds();
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixMotion motion = theme.Motion;
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        lastViewport = rect.Height / scale;
        lastContent = MeasureContent();

        float clamped = UixScrollLogic.Clamp(target, lastContent, lastViewport);
        if (clamped != target)
        {
            target = clamped;
            offset.SnapTo(Math.Min(offset.Value, target));
        }
        FollowFocus();
        if (dragging)
        {
            offset.SnapTo(target);
        }
        else
        {
            offset.AnimateTo(target, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        }
        offset.Update(deltaTime);
        Apply(UixScrollLogic.Clamp(offset.Value, lastContent, lastViewport));

        if (!CanScroll)
        {
            return;
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        bool hot = dragging || (InScrollbar(mx, my) && IsPointerOver(mx, my));
        thumbHover.AnimateTo(hot ? 1f : 0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        thumbHover.Update(deltaTime);
        float h = thumbHover.Value;

        (float start, float length) = Thumb();
        float width = (ThumbWidth + (ThumbHoverWidth - ThumbWidth) * h) * scale;
        float right = rect.Right - EdgeInset * scale;
        // CL-10: one scrollbar set, resolved through scrollbar.track / scrollbar.thumb (style documents apply). The scroll view's track
        // is the class's resting colour faded in by the hover (default border 25 % x hover, the previous look); the thumb follows the
        // class's rest -> hover blend.
        if (h > 0.001f)
        {
            var track = new UixRect(right - width, rect.Y + EdgeInset * scale, width, (lastViewport - 2f * EdgeInset) * scale);
            UixColor trackColor = UixScrollbarStyles.TrackColor(theme, 0f).MultiplyAlpha(h);
            runtime.Shapes.Draw(UixShapeStyle.Solid(track, trackColor, width * 0.5f) with { Opacity = visual.Opacity }, ZDepth);
        }
        var thumb = new UixRect(right - width, rect.Y + (EdgeInset + start) * scale, width, length * scale);
        UixColor color = UixScrollbarStyles.ThumbColor(theme, h);
        runtime.Shapes.Draw(UixShapeStyle.Solid(thumb, color, width * 0.5f) with { Opacity = visual.Opacity }, ZDepth);
    }

    /// <summary>Thumb start and length along the track (unscaled), for the current offset.</summary>
    private (float Start, float Length) Thumb()
    {
        float track = Math.Max(0f, lastViewport - 2f * EdgeInset);
        float length = UixScrollLogic.ThumbLength(lastViewport, lastContent, track);
        float start = UixScrollLogic.ThumbStart(offset.Value, lastContent, lastViewport, track, length);
        return (start, length);
    }

    /// <summary>When the composer's focus moves to one of this view's children, scrolls it into view.</summary>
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
        SetTarget(UixScrollLogic.EnsureVisible(target, top - FocusMargin, height + 2f * FocusMargin, lastViewport, lastContent));
    }

    private bool InScrollbar(int x, int y)
    {
        UixRect rect = LayoutRect;
        return x >= rect.Right - Gutter * GuiScale && x < rect.Right && y >= rect.Y && y < rect.Bottom;
    }

    public override void OnMouseDown(ICoreClientAPI capi, MouseEvent args)
    {
        // Only presses on the scrollbar are ours; everything else reaches the content.
        if (!Visible || args.Button != EnumMouseButton.Left || !CanScroll || !InScrollbar(args.X, args.Y)
            || UixPopups.IsBlocked(this, args.X, args.Y))
        {
            return;
        }
        (float start, float length) = Thumb();
        float pointer = (args.Y - LayoutRect.Y) / GuiScale - EdgeInset;
        int direction = UixScrollLogic.TrackPageDirection(pointer, start, length);
        if (direction == 0)
        {
            dragging = true;
            dragPointerStart = args.Y;
            dragThumbStart = start;
        }
        else
        {
            SetTarget(UixScrollLogic.Page(target, direction, lastContent, lastViewport));
        }
        args.Handled = true;
    }

    public override void OnMouseMove(ICoreClientAPI capi, MouseEvent args)
    {
        if (!dragging)
        {
            return;
        }
        float track = Math.Max(0f, lastViewport - 2f * EdgeInset);
        float length = UixScrollLogic.ThumbLength(lastViewport, lastContent, track);
        float thumbStart = dragThumbStart + (args.Y - dragPointerStart) / GuiScale;
        SetTarget(UixScrollLogic.OffsetForThumb(thumbStart, lastContent, lastViewport, track, length));
        offset.SnapTo(target);
        Apply(target);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (dragging)
        {
            dragging = false;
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
        if (!CanScroll)
        {
            return;
        }
        SetTarget(UixScrollLogic.Wheel(target, args.deltaPrecise, lastContent, lastViewport));
        args.SetHandled(true);
    }

    protected override void OnHidden() => dragging = false;
}
