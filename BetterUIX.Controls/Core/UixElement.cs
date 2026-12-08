using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Base class for BetterUIX elements. Everything is drawn in <see cref="RenderInteractiveElements"/>
/// (the composer bakes static elements into one texture, which cannot animate), so Uix elements must
/// be added with <c>AddInteractiveElement</c>. The base class owns:
/// <list type="bullet">
/// <item>the interaction state machine (normal / hover / active / focused / disabled),</item>
/// <item>style resolution from a style class (<see cref="StyleClass"/>) plus an optional inline override,</item>
/// <item>time-based transitions between state visuals using the theme's motion tokens,</item>
/// <item>pointer, keyboard-activation, focus-ring and cursor handling for clickable elements,</item>
/// <item>clipping to <see cref="GuiElement.InsideClipBounds"/> (scroll views): the element pushes its own
/// scissor, so it is clipped whatever its draw order, and is skipped when it lies completely outside.</item>
/// </list>
/// </summary>
public abstract class UixElement : GuiElement, IUixFocusRingOwner
{
    private const string ClickableCursor = "linkselect";

    /// <summary>Unscaled margin around the layout rect kept when culling against a clip (shadows, rings).</summary>
    private const float CullMargin = 32f;

    [ThreadStatic]
    private static bool inRender;

    private AnimatedValue<UixVisual>? visual;
    private readonly AnimatedValue<float> focusRing = AnimatedValue.Float(0f);
    private string styleClass;
    private Func<UixStateStyles, UixStateStyles>? styleOverride;
    private UixTheme? cachedTheme;
    private UixStateStyles? cachedStyles;
    private int styleVersion;
    private int cachedRegistryGeneration = -1;
    private int cachedStyleVersion = -1;
    private bool visible = true;
    private float opacityMultiplier = 1f;

    protected UixElement(ICoreClientAPI capi, ElementBounds bounds, string styleClass)
        : base(capi, bounds)
    {
        this.styleClass = styleClass ?? throw new ArgumentNullException(nameof(styleClass));
    }

    /// <summary>Interaction flags and derived state. Pure logic; see <see cref="UixInteractionStateMachine"/>.</summary>
    protected UixInteractionStateMachine Interaction { get; } = new();

    /// <summary>The style class, like a CSS class name (see <see cref="UixStyleRegistry"/>).</summary>
    public string StyleClass
    {
        get => styleClass;
        set
        {
            styleClass = value ?? throw new ArgumentNullException(nameof(value));
            InvalidateStyles();
        }
    }

    /// <summary>
    /// Unscaled hit slop on every side (STYLE-GUIDE 7.4, App. A D27): the effective hit area is the bounds grown by this margin,
    /// never smaller than drawn. 0 (default) = hit = bounds. The slop must not overlap a neighbour's hit area.
    /// </summary>
    public float HitSlop { get; set; }

    /// <summary>Inline style override applied after the class (like a style attribute).</summary>
    public Func<UixStateStyles, UixStateStyles>? StyleOverride
    {
        get => styleOverride;
        set
        {
            styleOverride = value;
            InvalidateStyles();
        }
    }

    /// <summary>Ortho depth for this element's draws (vanilla GUI uses 50).</summary>
    public float ZDepth { get; set; } = UixZ.Base;

    public UixInteractionState State => Interaction.State;

    /// <summary>The visual currently on screen (mid-transition values included).</summary>
    public UixVisual CurrentVisual => visual?.Value ?? default;

    public virtual bool Enabled
    {
        get => !Interaction.IsDisabled;
        set
        {
            if (value == Enabled)
            {
                return;
            }
            Interaction.SetDisabled(!value);
            if (!value && hasFocus)
            {
                OnFocusLost();
            }
        }
    }

    /// <summary>
    /// Hidden elements neither render nor react to the pointer or keyboard (tab panels, collapsed
    /// regions). A hidden element keeps its tab index (the composer assigns indices once), but refuses
    /// focus: Tab onto it leaves nothing focused, and the next Tab starts again at the first element.
    /// Hiding a focused element blurs it.
    /// </summary>
    public bool Visible
    {
        get => visible;
        set
        {
            if (value == visible)
            {
                return;
            }
            visible = value;
            if (!value)
            {
                Interaction.SetHovered(false);
                Interaction.PointerUp(false);
                if (hasFocus)
                {
                    OnFocusLost();
                }
                OnHidden();
            }
        }
    }

    /// <summary>
    /// Multiplies the element's opacity (0..1). Applied, together with the render layer's
    /// <see cref="UixOverlays.RenderOpacity"/> (a fading modal), to the visual passed to
    /// <see cref="RenderElement"/> and to the focus ring.
    /// </summary>
    public float OpacityMultiplier
    {
        get => opacityMultiplier;
        set => opacityMultiplier = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Whether the element has keyboard focus that should be shown (CSS :focus-visible), e.g. for tooltips.</summary>
    public bool IsFocusVisible => hasFocus && Interaction.IsFocusVisible;

    /// <summary>Called when the element becomes hidden (popups close here).</summary>
    protected virtual void OnHidden()
    {
    }

    /// <summary>Clickable elements get pointer/keyboard activation, focus and the link cursor.</summary>
    protected virtual bool IsClickable => false;

    /// <summary>Whether the element tracks hover (cards with hover-lift, all clickables).</summary>
    protected virtual bool TracksHover => IsClickable;

    public override bool Focusable => IsClickable && Enabled;

    public override string MouseOverCursor => IsClickable && Enabled ? ClickableCursor : null!;

    /// <summary>
    /// Current GUI scale (render pixels per unscaled pixel): the in-game scale accessor of every UixElement subclass
    /// (STYLE-GUIDE §9.1, D10), <c>RuntimeEnv.GUIScale</c> sanitised by <see cref="UixPixel.SafeScale(float)"/>.
    /// </summary>
    protected static float GuiScale => UixPixel.SafeScale(RuntimeEnv.GUIScale);

    protected static UixRuntime? Runtime => UixRuntime.Current;

    /// <summary>The layout rectangle in render pixels (outer bounds, before any OffsetY translation).</summary>
    protected UixRect LayoutRect => new(
        (float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);

    /// <summary>Marks the cached styles stale (call when a property that feeds <see cref="BuildStyles"/> changes).</summary>
    protected void InvalidateStyles() => styleVersion++;

    /// <summary>
    /// Builds this element's per-state styles: the class styles by default. Override to apply element
    /// properties (size, elevation ...); the inline <see cref="StyleOverride"/> is applied afterwards.
    /// </summary>
    protected virtual UixStateStyles BuildStyles(UixTheme theme) => UixStyleRegistry.Resolve(styleClass, theme);

    /// <summary>The resolved per-state styles for a theme (cached per theme, style version and registry generation).</summary>
    public UixStateStyles ResolveStyles(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        // The registry generation: a re-registered class (style document reload, ResetToBuiltIns, modder API) restyles live elements.
        int registryGeneration = UixStyleRegistry.Generation;
        if (cachedStyles is null || !ReferenceEquals(theme, cachedTheme) || cachedStyleVersion != styleVersion
            || cachedRegistryGeneration != registryGeneration)
        {
            UixStateStyles styles = BuildStyles(theme);
            if (styleOverride is not null)
            {
                styles = styleOverride(styles);
            }
            cachedStyles = styles;
            cachedTheme = theme;
            cachedStyleVersion = styleVersion;
            cachedRegistryGeneration = registryGeneration;
        }
        return cachedStyles;
    }

    public sealed override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = Runtime;
        if (runtime is null)
        {
            return;
        }
        if (!visible)
        {
            return;
        }

        ElementBounds? clip = InsideClipBounds;
        bool clipped = false;
        if (clip is not null)
        {
            UixRect clipRect = UixScissor.RectOf(clip);
            if (!LayoutRect.Inflate(CullMargin * GuiScale).Intersects(clipRect))
            {
                return;
            }
            UixScissor.Push(api, clipRect);
            clipped = true;
        }
        inRender = true;
        try
        {
            RenderFrame(deltaTime, runtime);
        }
        finally
        {
            inRender = false;
            if (clipped)
            {
                UixScissor.Pop(api);
            }
        }
    }

    private void RenderFrame(float deltaTime, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;

        if (TracksHover)
        {
            Interaction.SetHovered(IsPointerOver(api.Input.MouseX, api.Input.MouseY));
        }
        SyncInteraction();

        UixInteractionState state = Interaction.State;
        UixVisual target = ResolveStyles(theme).Resolve(state);
        UixMotion motion = theme.Motion;
        if (visual is null)
        {
            visual = new AnimatedValue<UixVisual>(target, UixVisual.Lerp);
        }
        else
        {
            UixDuration duration = state == UixInteractionState.Active ? UixDuration.Fast : UixDuration.Normal;
            visual.AnimateTo(target, motion.Seconds(duration), UixEasing.Resolve(motion.EasingStandard));
        }
        visual.Update(deltaTime);

        focusRing.AnimateTo(ShowFocusRing ? 1f : 0f,
            motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        focusRing.Update(deltaTime);

        UixVisual current = visual.Value;
        float multiplier = opacityMultiplier * UixOverlays.RenderOpacity;
        if (multiplier < 1f)
        {
            current = current with { Opacity = current.Opacity * multiplier };
        }
        RenderElement(deltaTime, current, runtime);

        float ring = focusRing.Value * multiplier;
        if (ring > 0.001f)
        {
            (UixRect shapeRect, float radius) = FocusRingShape(current);
            UixShapeStyle ringStyle = UixFocusRing.Build(shapeRect, radius, FocusRingColor(theme), GuiScale, ring);
            float cut = FocusRingCut(current);
            if (cut > 0f)
            {
                ringStyle = UixFocusRing.Chamfer(ringStyle, cut, GuiScale);
            }
            runtime.Shapes.Draw(ringStyle, ZDepth);
        }
    }

    /// <summary>
    /// Hook that runs every frame after hover tracking and before the state is resolved: composite
    /// controls mirror an inner element's state here (e.g. a text field's chrome follows its editor's focus).
    /// </summary>
    protected virtual void SyncInteraction()
    {
    }

    /// <summary>
    /// Whether the element draws its own ring for its current focus, so vanilla's focus overlay is hidden for it
    /// (<see cref="IUixFocusRingOwner"/>): it renders (a BetterUIX runtime is current, it is visible) and, for keyboard focus
    /// (focus-visible), <see cref="ShowFocusRing"/> is true. A keyboard focus without our ring (e.g. a disabled text field, whose
    /// <see cref="ShowFocusRing"/> is false) keeps vanilla's overlay; a pointer focus shows no ring of ours and still hides it.
    /// </summary>
    public virtual bool DrawsOwnFocusRing => Runtime is not null && visible && (ShowFocusRing || !Interaction.IsFocusVisible);

    /// <summary>Whether the focus ring is shown. Default: CSS :focus-visible on this element.</summary>
    protected virtual bool ShowFocusRing => Interaction.IsFocusVisible && hasFocus;

    /// <summary>
    /// The shape the focus ring surrounds (render pixels, already translated) and its unscaled corner
    /// radius. Default: the whole element. Controls with a smaller visual part (checkbox box, slider
    /// thumb) override this.
    /// </summary>
    protected virtual (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
        => (current.Translate(LayoutRect, GuiScale), current.Radius);

    /// <summary>
    /// Unscaled 45-degree corner cut of the focus-ring shape (chamfered controls such as <c>UixOrnateButton</c>);
    /// the ring then follows the chamfer instead of the radius. Default 0: a rounded ring.
    /// </summary>
    protected virtual float FocusRingCut(UixVisual current) => 0f;

    /// <summary>Focus ring colour. Default: the focus-ring token.</summary>
    protected virtual UixColor FocusRingColor(UixTheme theme) => theme.Colors.FocusRing;

    /// <summary>The focus ring's fade-in strength 0..1 (for controls that draw related effects).</summary>
    protected float FocusRingStrength => focusRing.Value;

    /// <summary>Draws the element for the current (possibly mid-transition) visual.</summary>
    protected abstract void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime);

    /// <summary>Draws this element's background shape for <paramref name="v"/> over the layout rect.</summary>
    protected void DrawShape(UixRuntime runtime, UixVisual v)
        => runtime.Shapes.Draw(v.ToShapeStyle(LayoutRect, runtime.Theme, GuiScale), ZDepth);

    /// <summary>Called when a clickable element is activated by pointer or keyboard.</summary>
    protected virtual void OnActivated()
    {
    }

    /// <summary>
    /// Whether the pointer at (x, y) is over this element and not covered by another element's open
    /// popup (see <see cref="UixPopups"/>) or, while rendering, by a modal opened above this element's
    /// dialog (see <see cref="UixOverlays"/>). Use for hover tracking of parts.
    /// </summary>
    protected bool IsPointerOver(int x, int y)
        => !(inRender && UixOverlays.IsPointerCovered) && IsPositionInside(x, y) && !UixPopups.IsBlocked(this, x, y);

    /// <summary>
    /// Inside the layout bounds, or inside the bounds shifted by the current visual's <see cref="UixVisual.OffsetY"/> (press,
    /// hover lift): the hit area covers what is drawn (audit PX-10) and, as the union with the rest position, never flickers
    /// at an edge while the offset animates.
    /// </summary>
    public override bool IsPositionInside(int posX, int posY)
    {
        if (!visible)
        {
            return false;
        }
        if (base.IsPositionInside(posX, posY))
        {
            return true;
        }
        if (HitSlop > 0f)
        {
            // D27 / STYLE-GUIDE 7.4: an invisible margin around a small control (compact close button); the owner keeps it clear
            // of neighbouring hit areas.
            double slop = HitSlop * GuiScale;
            if (posX >= Bounds.absX - slop && posX < Bounds.absX + Bounds.OuterWidth + slop
                && posY >= Bounds.absY - slop && posY < Bounds.absY + Bounds.OuterHeight + slop)
            {
                return true;
            }
        }
        float dy = visual is null || !HitFollowsOffset ? 0f : visual.Value.OffsetPx(GuiScale);
        return dy != 0f && posX >= Bounds.absX && posX < Bounds.absX + Bounds.OuterWidth
            && posY >= Bounds.absY + dy && posY < Bounds.absY + dy + Bounds.OuterHeight;
    }

    /// <summary>
    /// Whether the hit area also covers the rect shifted by the current visual's <see cref="UixVisual.OffsetY"/> (default true: button
    /// press +1 and card hover lift -2 move what is drawn, audit PX-10). Controls whose pressed look is a small item press (wave 5,
    /// <c>UixItemStates.Pressed</c>: checkbox, radio, switch, chip) return false, so they hit-test on the rest rect
    /// and their hit area never grows or moves while pressed.
    /// </summary>
    protected virtual bool HitFollowsOffset => true;

    /// <summary>Hidden elements and presses inside another element's open popup are ignored.</summary>
    public override void OnMouseDown(ICoreClientAPI capi, MouseEvent args)
    {
        if (!visible || UixPopups.IsBlocked(this, args.X, args.Y))
        {
            return;
        }
        base.OnMouseDown(capi, args);
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        // Non-clickable elements (cards) must NOT mark the event handled, or the composer would stop
        // delivering the press to clickable elements layered on top of them.
        if (!IsClickable || !Enabled || args.Button != EnumMouseButton.Left)
        {
            return;
        }
        if (Interaction.PointerDown())
        {
            args.Handled = true;
        }
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (!IsClickable)
        {
            return;
        }
        bool inside = IsPositionInside(args.X, args.Y);
        if (Interaction.PointerUp(inside))
        {
            args.Handled = true;
            OnActivated();
        }
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (!IsClickable || !hasFocus)
        {
            return;
        }
        Handle(Interaction.KeyDown(MapKey(args.KeyCode)), args);
    }

    public override void OnKeyUp(ICoreClientAPI capi, KeyEvent args)
    {
        if (!IsClickable)
        {
            return;
        }
        Handle(Interaction.KeyUp(MapKey(args.KeyCode)), args);
    }

    private void Handle(UixKeyResult result, KeyEvent args)
    {
        if (result == UixKeyResult.Ignored)
        {
            return;
        }
        args.Handled = true;
        if (result == UixKeyResult.Activated)
        {
            OnActivated();
        }
    }

    private static UixActivationKey MapKey(int keyCode) => keyCode switch
    {
        (int)GlKeys.Enter or (int)GlKeys.KeypadEnter => UixActivationKey.Enter,
        (int)GlKeys.Space => UixActivationKey.Space,
        _ => UixActivationKey.Other,
    };

    public override void OnFocusGained()
    {
        if (!Focusable || !visible)
        {
            return;
        }
        base.OnFocusGained();
        // The composer focuses right after delivering the mouse-down, so a pending press means "clicked".
        Interaction.Focus(viaPointer: Interaction.IsPressed);
    }

    public override void OnFocusLost()
    {
        base.OnFocusLost();
        Interaction.Blur();
    }
}
