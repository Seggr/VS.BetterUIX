using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Animated look of a clickable part inside a field (number stepper, search clear button): fill and icon
/// colour ease between rest, hover and pressed (pressed uses motion-fast).
/// </summary>
internal sealed class UixFieldPart
{
    private readonly AnimatedValue<UixColor> fill = AnimatedValue.Color(UixColor.Transparent);
    private readonly AnimatedValue<UixColor> icon = AnimatedValue.Color(UixColor.Transparent);
    private bool initialised;

    public UixColor Fill => fill.Value;

    public UixColor IconColor => icon.Value;

    public void Update(float deltaTime, UixTheme theme, bool hovered, bool pressed, bool transparentAtRest)
    {
        UixColorTokens c = theme.Colors;
        UixColor targetFill = UixFormStyles.PartFill(c, hovered, pressed, transparentAtRest);
        UixColor targetIcon = hovered || pressed ? c.Text : c.TextMuted;
        if (!initialised)
        {
            fill.SnapTo(targetFill);
            icon.SnapTo(targetIcon);
            initialised = true;
        }
        UixMotion motion = theme.Motion;
        float seconds = motion.Seconds(pressed ? UixDuration.Fast : UixDuration.Normal);
        Func<float, float> easing = UixEasing.Resolve(motion.EasingStandard);
        fill.AnimateTo(targetFill, seconds, easing);
        icon.AnimateTo(targetIcon, seconds, easing);
        fill.Update(deltaTime);
        icon.Update(deltaTime);
    }

    /// <summary>
    /// The same animation driven by a style class's states (<paramref name="styles"/>, e.g. <see cref="UixFormStyles.InputActionClass"/>):
    /// Active while <paramref name="pressed"/>, Hover while <paramref name="hovered"/>, else Normal (fill = <see cref="UixVisual.FillFrom"/>,
    /// icon = <see cref="UixVisual.TextColor"/>). Returns the target visual (its radius / opacity for drawing).
    /// </summary>
    public UixVisual Update(float deltaTime, UixTheme theme, UixStateStyles styles, bool hovered, bool pressed)
    {
        UixVisual target = pressed ? styles.Active : hovered ? styles.Hover : styles.Normal;
        if (!initialised)
        {
            fill.SnapTo(target.FillFrom);
            icon.SnapTo(target.TextColor);
            initialised = true;
        }
        UixMotion motion = theme.Motion;
        float seconds = motion.Seconds(pressed ? UixDuration.Fast : UixDuration.Normal);
        Func<float, float> easing = UixEasing.Resolve(motion.EasingStandard);
        fill.AnimateTo(target.FillFrom, seconds, easing);
        icon.AnimateTo(target.TextColor, seconds, easing);
        fill.Update(deltaTime);
        icon.Update(deltaTime);
        return target;
    }
}

/// <summary>
/// Search field: leading search icon, placeholder, and a trailing clear button that appears while the
/// field has text. Escape clears a non-empty field (and keeps focus). Optionally a trailing action icon
/// (<see cref="ActionIcon"/>, e.g. <see cref="UixIcon.Sliders"/> for search options) sits at the field's right end with the clear button
/// left of it: a press raises <see cref="OnAction"/> (a menu attaches with <c>AddUixFieldActionMenu</c>, <see cref="UixFieldActionMenu"/>).
/// Both actions resolve the <see cref="UixFormStyles.InputActionClass"/> style class; the text never runs under them
/// (<see cref="UixInputLayout.Search(float, float, float, float, float, float, int)"/>). Keys in the editor (<see cref="UixSearchKeys"/>):
/// Down / Alt+Down raise <see cref="OnAction"/> when there is an action; while the action is active (<see cref="ActionActive"/>, its
/// menu open) the menu's keys go to <see cref="ActionKeyHandler"/>, Alt+Up / Alt+Down raise <see cref="OnAction"/> again (toggle closed)
/// and Escape raises <see cref="OnActionDismiss"/>; else Escape clears. The editor keeps the focus throughout (a press on the action
/// refocuses it). A press anywhere else in the field while the action is active raises <see cref="OnActionDismiss"/>.
/// </summary>
public class UixSearchInput : UixTextFieldBase
{
    private readonly UixTextEditor editor;
    private readonly UixIconTexture searchIcon;
    private readonly UixIconTexture clearIcon;
    private readonly UixIconTexture actionIcon;
    private readonly UixFieldPart clearPart = new();
    private readonly UixFieldPart actionPart = new();
    private bool clearPressed;
    private bool actionPressed;

    public UixSearchInput(
        ICoreClientAPI capi,
        ElementBounds bounds,
        string? text = null,
        string? placeholder = null,
        Action<string>? onChanged = null,
        bool enabled = true,
        UixIcon? actionIcon = null)
        : base(capi, bounds, placeholder, text, UixFormMetrics.Input(UixInputSize.Md, CurrentTheme).FontSize)
    {
        UixTheme theme = CurrentTheme;
        UixInputMetrics m = UixFormMetrics.Input(UixInputSize.Md, theme);
        EnsureHeight(bounds, m.Height);
        ActionIcon = actionIcon;
        UixInsets insets = UixInputLayout.Search(
            m.PaddingX, UixFormMetrics.FieldIconSize, UixFormMetrics.ToggleGap(theme),
            UixFormMetrics.ActionSize(theme), UixFormMetrics.ActionMargin(theme), TextInset, actionIcon.HasValue ? 2 : 1);
        editor = new UixTextEditor(capi, EditorBounds(bounds, insets), EditorFont(m.FontSize));
        editor.KeyFilter = OnEditorKey;
        editor.PressedHandler = DismissAction;
        searchIcon = new UixIconTexture(capi);
        clearIcon = new UixIconTexture(capi);
        this.actionIcon = new UixIconTexture(capi);
        AttachEditor();
        OnTextChanged = onChanged;
        Enabled = enabled;
    }

    /// <summary>Raised after the user cleared the field (clear button or Escape).</summary>
    public Action? OnCleared { get; set; }

    /// <summary>The trailing action icon at the field's right end (null = none; fixed at construction: it reserves editor room).</summary>
    public UixIcon? ActionIcon { get; }

    /// <summary>Raised when the trailing action (<see cref="ActionIcon"/>) is pressed (enabled field only).</summary>
    public Action? OnAction { get; set; }

    /// <summary>Draws the trailing action in its pressed look while true (e.g. while the action's menu is open).</summary>
    public bool ActionActive { get; set; }

    /// <summary>
    /// While <see cref="ActionActive"/>: sees the editor's navigation keys first (<see cref="UixSearchKeyAction.Menu"/>; the action's menu
    /// sets it, <see cref="UixFieldActionMenu.HandleFieldKey"/>); return true when handled.
    /// </summary>
    public Func<KeyEvent, bool>? ActionKeyHandler { get; set; }

    /// <summary>
    /// Raised while <see cref="ActionActive"/> when a press lands elsewhere in the field (text, padding, clear button) or Escape is pressed:
    /// the action's menu closes (<see cref="UixFieldActionMenu"/> sets it). The composer stops at the element that handles a press, so a
    /// menu added after the field never sees presses on the field itself.
    /// </summary>
    public Action? OnActionDismiss { get; set; }

    public override GuiElementEditableTextBase Editor => editor;

    public UixTextEditor TextEditor => editor;

    private bool ClearVisible => Enabled && Editor.GetText().Length > 0;

    protected override void SetEditorEnabled(bool value) => editor.SetEnabledState(value);

    protected override void OnCompose()
    {
        searchIcon.Generate(UixIcon.Search, UixFormMetrics.FieldIconSize);
        clearIcon.Generate(UixIcon.Close, UixFormMetrics.ActionIconSize);
        if (ActionIcon.HasValue)
        {
            actionIcon.Generate(ActionIcon.Value, UixFormMetrics.FieldIconSize);
        }
    }

    private bool OnEditorKey(KeyEvent args)
    {
        bool hasAction = ActionIcon.HasValue && OnAction is not null;
        switch (UixSearchKeys.Decide(args.KeyCode, args.AltPressed, hasAction, ActionActive, Editor.GetText().Length > 0))
        {
            case UixSearchKeyAction.ToggleAction:
                OnAction?.Invoke();
                return true;
            case UixSearchKeyAction.Menu:
                return ActionKeyHandler?.Invoke(args) == true;
            case UixSearchKeyAction.CloseAction:
                OnActionDismiss?.Invoke();
                return true;
            case UixSearchKeyAction.Clear:
                Clear();
                return true;
            default:
                return false;
        }
    }

    /// <summary>A press elsewhere in the field while the action is active: <see cref="OnActionDismiss"/>.</summary>
    private void DismissAction()
    {
        if (ActionActive)
        {
            OnActionDismiss?.Invoke();
        }
    }

    /// <summary>Empties the field (raising the change callbacks) and focuses it.</summary>
    public void Clear()
    {
        SetEditorText("", notify: true);
        FocusEditor();
        OnCleared?.Invoke();
    }

    /// <summary>
    /// The unscaled rect of action slot <paramref name="slot"/> (0 = the right end) relative to the field's top-left corner
    /// (<see cref="UixInputLayout.TrailingAction(float, float, float, float, int)"/>).
    /// </summary>
    private static UixRect SlotRect(double fieldWidth, double fieldHeight, int slot)
    {
        UixTheme theme = CurrentTheme;
        float size = UixFormMetrics.ActionSize(theme);
        (float left, float top) = UixInputLayout.TrailingAction((float)fieldWidth, (float)fieldHeight, size, UixFormMetrics.ActionMargin(theme), slot);
        return new UixRect(left, top, size, size);
    }

    /// <summary>An action slot in absolute (mouse) pixels.</summary>
    private UixRect SlotAbs(int slot)
    {
        float scale = GuiScale;
        UixRect r = SlotRect(Bounds.fixedWidth, Bounds.fixedHeight, slot);
        return new UixRect((float)Bounds.absX + r.X * scale, (float)Bounds.absY + r.Y * scale, r.Width * scale, r.Height * scale);
    }

    /// <summary>To the field's right padding (the clear button is hidden while the field is empty), or to the trailing action icon.</summary>
    protected override float? PlaceholderRoom
    {
        get
        {
            float scale = GuiScale;
            float right = ActionIcon.HasValue ? SlotRect(Bounds.fixedWidth, Bounds.fixedHeight, 0).X
                : (float)Bounds.OuterWidth / scale - UixFormMetrics.Input(UixInputSize.Md, CurrentTheme).PaddingX;
            return right * scale - (float)(editor.Bounds.absX - Bounds.absX) - UixInputLayout.EditorTextInsetPx;
        }
    }

    /// <summary>The clear button: the right end, or left of the trailing action icon.</summary>
    private UixRect ClearRect => SlotAbs(ActionIcon.HasValue ? 1 : 0);

    /// <summary>The trailing action icon's area in absolute (mouse) pixels (empty without <see cref="ActionIcon"/>).</summary>
    public UixRect ActionRect => ActionIcon.HasValue ? SlotAbs(0) : default;

    /// <summary>
    /// Fixed bounds of the trailing action icon (unscaled, relative to the same parent as this field's bounds), for an element that
    /// belongs to the action (its menu, <see cref="UixFieldActionMenu"/>; a tooltip target). Zero-sized without <see cref="ActionIcon"/>.
    /// </summary>
    public ElementBounds ActionBounds()
    {
        UixRect r = ActionIcon.HasValue ? SlotRect(Bounds.fixedWidth, Bounds.fixedHeight, 0) : default;
        return ElementBounds.Fixed(Bounds.fixedX + r.X, Bounds.fixedY + r.Y, r.Width, r.Height);
    }

    private static bool Contains(UixRect r, int x, int y) => x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom;

    private bool OverClear(int x, int y) => ClearVisible && Contains(ClearRect, x, y);

    private bool OverAction(int x, int y) => ActionIcon.HasValue && Enabled && Contains(ActionRect, x, y);

    protected override bool IsOverPart(int mouseX, int mouseY) => OverClear(mouseX, mouseY) || OverAction(mouseX, mouseY);

    protected override bool OnPartPressed(int mouseX, int mouseY)
    {
        if (OverAction(mouseX, mouseY))
        {
            actionPressed = true;
            OnAction?.Invoke();
            // The composer took the focus off the editor (it was not the element pressed): give it back, so the menu's keys
            // (ActionKeyHandler) and typing keep working.
            FocusEditor();
            return true;
        }
        // The padding (focuses the editor) or the clear button: the composer stops here, a menu added after the field never sees it.
        DismissAction();
        if (!OverClear(mouseX, mouseY))
        {
            return false;
        }
        clearPressed = true;
        api.Gui.PlaySound("tick");
        Clear();
        return true;
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Left)
        {
            clearPressed = false;
            actionPressed = false;
        }
        base.OnMouseUp(capi, args);
    }

    protected override void RenderParts(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        editor.CaretOpacity = visual.Opacity;
        // A release outside this composer (another dialog, outside the window) never reaches OnMouseUp: drop the pressed look once the
        // left button is up.
        if ((clearPressed || actionPressed) && !UixSafeApi.IsLeftMouseDown(api))
        {
            clearPressed = false;
            actionPressed = false;
        }
        float scale = GuiScale;
        UixRect field = LayoutRect;
        UixInputMetrics m = UixFormMetrics.Input(UixInputSize.Md, theme);
        float iconCx = field.X + (m.PaddingX + UixFormMetrics.FieldIconSize * 0.5f) * scale;
        searchIcon.RenderCentered(iconCx, field.CenterY, theme.Colors.TextMuted.MultiplyAlpha(visual.Opacity), ZDepth);

        UixStateStyles styles = UixStyleRegistry.Resolve(UixFormStyles.InputActionClass, theme);
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        // The action rects are in absolute (mouse) coordinates; shift them to render coordinates.
        float dx = (float)(Bounds.renderX - Bounds.absX);
        float dy = (float)(Bounds.renderY - Bounds.absY);
        if (ActionIcon.HasValue)
        {
            bool hovered = OverAction(mx, my);
            UixVisual target = actionPart.Update(deltaTime, theme, styles, hovered, ActionActive || (hovered && actionPressed));
            // A disabled field fades as a whole (visual.Opacity); its action shows the class's Disabled opacity on top.
            float opacity = visual.Opacity * (Enabled ? target.Opacity : styles.Disabled.Opacity);
            DrawPart(runtime, ActionRect.Offset(dx, dy), actionPart, actionIcon, target.Radius * scale, opacity);
        }

        bool visible = ClearVisible;
        bool clearHovered = visible && OverClear(mx, my);
        UixVisual clearTarget = clearPart.Update(deltaTime, theme, styles, clearHovered, clearHovered && clearPressed);
        if (!visible)
        {
            return;
        }
        DrawPart(runtime, ClearRect.Offset(dx, dy), clearPart, clearIcon, clearTarget.Radius * scale, visual.Opacity * clearTarget.Opacity);
    }

    private void DrawPart(UixRuntime runtime, UixRect r, UixFieldPart part, UixIconTexture icon, float radius, float opacity)
    {
        runtime.Shapes.Draw(UixShapeStyle.Solid(r, part.Fill, radius) with { Opacity = opacity }, ZDepth);
        icon.RenderCentered(r.CenterX, r.CenterY, part.IconColor.MultiplyAlpha(opacity), ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        searchIcon.Dispose();
        clearIcon.Dispose();
        actionIcon.Dispose();
    }
}

/// <summary>
/// Number input: [ - ][ value ][ + ] in one bordered group. The steppers step by <see cref="Step"/>,
/// clamp to [<see cref="Min"/>, <see cref="Max"/>], disable themselves at the limits and repeat while
/// held (400 ms, then 20% faster each time down to 40 ms). Up / Down step while typing. Typed text is
/// validated live (invalid look while it does not parse or is out of range) and normalised (clamped,
/// formatted) when the field loses focus or Enter is pressed.
/// </summary>
public class UixNumberInput : UixTextFieldBase
{
    private readonly UixTextEditor editor;
    private readonly UixIconTexture minusIcon;
    private readonly UixIconTexture plusIcon;
    private readonly UixFieldPart decPart = new();
    private readonly UixFieldPart incPart = new();
    private double value;
    private int pressedStep;
    private float repeatTimer;
    private float repeatDelay;

    public UixNumberInput(
        ICoreClientAPI capi,
        ElementBounds bounds,
        double value,
        double min = double.NegativeInfinity,
        double max = double.PositiveInfinity,
        double step = 1,
        Action<double>? onChanged = null,
        bool enabled = true)
        : base(capi, bounds, null, null, UixFormMetrics.Input(UixInputSize.Md, CurrentTheme).FontSize)
    {
        if (max < min)
        {
            (min, max) = (max, min);
        }
        Min = min;
        Max = max;
        Step = step > 0 ? step : 1;
        this.value = UixNumberMath.Clamp(value, min, max);
        Text = UixNumberMath.Format(this.value, Step);

        UixTheme theme = CurrentTheme;
        UixInputMetrics m = UixFormMetrics.Input(UixInputSize.Md, theme);
        EnsureHeight(bounds, m.Height);
        float stepper = UixFormMetrics.StepperWidth(theme);
        editor = new UixTextEditor(capi, EditorBounds(bounds, UixInsets.Horizontal(stepper, stepper)), EditorFont(m.FontSize));
        editor.KeyFilter = OnEditorKey;
        editor.FocusLostHandler = Commit;
        minusIcon = new UixIconTexture(capi);
        plusIcon = new UixIconTexture(capi);
        AttachEditor();
        OnValueChanged = onChanged;
        Enabled = enabled;
    }

    /// <summary>Raised with the new value when the user steps or types a valid value.</summary>
    public Action<double>? OnValueChanged { get; set; }

    public double Min { get; }

    public double Max { get; }

    public double Step { get; }

    /// <summary>The value. Setting it clamps, reformats the text and does not raise the callback.</summary>
    public double Value
    {
        get => value;
        set => SetValueInternal(value, notify: false);
    }

    public override GuiElementEditableTextBase Editor => editor;

    public UixTextEditor TextEditor => editor;

    protected override void SetEditorEnabled(bool value) => editor.SetEnabledState(value);

    protected override void OnCompose()
    {
        minusIcon.Generate(UixIcon.Minus, UixFormMetrics.ActionIconSize);
        plusIcon.Generate(UixIcon.Plus, UixFormMetrics.ActionIconSize);
    }

    private void SetValueInternal(double v, bool notify)
    {
        double next = Math.Round(UixNumberMath.Clamp(v, Min, Max), UixSliderMath.Decimals(Step));
        bool changed = next != value;
        value = next;
        Text = UixNumberMath.Format(value, Step);
        Invalid = false;
        if (changed && notify)
        {
            OnValueChanged?.Invoke(value);
        }
    }

    private bool OnEditorKey(KeyEvent args)
    {
        switch (args.KeyCode)
        {
            case (int)GlKeys.Up:
                Bump(1);
                return true;
            case (int)GlKeys.Down:
                Bump(-1);
                return true;
            case (int)GlKeys.Enter:
            case (int)GlKeys.KeypadEnter:
                Commit();
                return false;
            default:
                return false;
        }
    }

    /// <summary>One stepper press (direction +1 / -1) from the typed value when valid, else the last value.</summary>
    public void Bump(int direction)
    {
        if (!Enabled)
        {
            return;
        }
        double from = UixNumberMath.TryParse(Text, out double typed) ? typed : value;
        double next = UixNumberMath.Step(from, direction, Step, Min, Max);
        if (next == value && Text == UixNumberMath.Format(value, Step))
        {
            return;
        }
        api.Gui.PlaySound("tick");
        SetValueInternal(next, notify: true);
    }

    /// <summary>Normalises the typed text: a valid number is clamped and reformatted, anything else reverts.</summary>
    public void Commit()
    {
        if (UixNumberMath.TryParse(Text, out double typed))
        {
            SetValueInternal(typed, notify: true);
        }
        else
        {
            SetValueInternal(value, notify: false);
        }
    }

    protected override void OnEditorTextChanged(string text, bool byUser)
    {
        Recenter(text);
        if (!byUser)
        {
            return;
        }
        bool valid = UixNumberMath.IsValid(text, Min, Max);
        Invalid = !valid;
        if (valid && UixNumberMath.TryParse(text, out double typed) && typed != value)
        {
            value = typed;
            OnValueChanged?.Invoke(value);
        }
    }

    /// <summary>Moves / resizes the editor so its text is centred between the steppers.</summary>
    private void Recenter(string text)
    {
        if (!editor.IsComposed)
        {
            return;
        }
        float scale = GuiScale;
        float stepper = UixFormMetrics.StepperWidth(CurrentTheme);
        float textWidth = (float)(editor.Font.GetTextExtents(text).XAdvance / scale);
        (float left, float width) = UixInputLayout.CenteredEditor(
            stepper, (float)Bounds.fixedWidth - 2f * stepper, textWidth, TextInset);
        double fixedX = Bounds.fixedX + left;
        if (fixedX == editor.Bounds.fixedX && width == editor.Bounds.fixedWidth)
        {
            return;
        }
        editor.Bounds.fixedX = fixedX;
        editor.Bounds.fixedWidth = width;
        editor.Bounds.CalcWorldBounds();
        // The vanilla scroll offset was computed against the old width; recompute it for the new one.
        editor.SetCaretPos(editor.CaretPosInLine);
    }

    /// <summary>Stepper under the pointer: -1 (decrement), +1 (increment) or 0.</summary>
    private int StepperAt(int mouseX, int mouseY)
    {
        if (!IsPositionInside(mouseX, mouseY))
        {
            return 0;
        }
        float w = UixFormMetrics.StepperWidth(CurrentTheme) * GuiScale;
        double x = mouseX - Bounds.absX;
        if (x < w)
        {
            return -1;
        }
        return x >= Bounds.OuterWidth - w ? 1 : 0;
    }

    private bool StepperEnabled(int direction)
        => Enabled && (direction < 0 ? UixNumberMath.CanDecrement(value, Min) : UixNumberMath.CanIncrement(value, Max));

    protected override bool IsOverPart(int mouseX, int mouseY)
    {
        int s = StepperAt(mouseX, mouseY);
        return s != 0 && StepperEnabled(s);
    }

    protected override bool OnPartPressed(int mouseX, int mouseY)
    {
        int s = StepperAt(mouseX, mouseY);
        if (s == 0)
        {
            return false;
        }
        if (StepperEnabled(s))
        {
            Bump(s);
            pressedStep = s;
            repeatDelay = UixNumberMath.InitialRepeatDelay;
            repeatTimer = repeatDelay;
        }
        return true;
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Left)
        {
            pressedStep = 0;
        }
        base.OnMouseUp(capi, args);
    }

    protected override void RenderParts(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        editor.CaretOpacity = visual.Opacity;
        int hoveredStep = StepperAt(api.Input.MouseX, api.Input.MouseY);

        // Press-and-hold repeat (stops when the pointer leaves the stepper, like pointerleave).
        if (pressedStep != 0)
        {
            if (hoveredStep != pressedStep || !StepperEnabled(pressedStep))
            {
                pressedStep = 0;
            }
            else
            {
                repeatTimer -= deltaTime;
                while (repeatTimer <= 0f && pressedStep != 0)
                {
                    Bump(pressedStep);
                    repeatDelay = UixNumberMath.NextRepeatDelay(repeatDelay);
                    repeatTimer += repeatDelay;
                    if (!StepperEnabled(pressedStep))
                    {
                        pressedStep = 0;
                    }
                }
            }
        }

        DrawStepper(-1, decPart, minusIcon, hoveredStep, deltaTime, visual, runtime);
        DrawStepper(1, incPart, plusIcon, hoveredStep, deltaTime, visual, runtime);
    }

    private void DrawStepper(
        int direction, UixFieldPart part, UixIconTexture icon, int hoveredStep, float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        UixRect field = UixPixel.Snap(visual.Translate(LayoutRect, scale)); // the field's own snapped box (ToShapeStyle)
        bool enabled = StepperEnabled(direction);
        bool hovered = enabled && hoveredStep == direction;
        part.Update(deltaTime, theme, hovered, hovered && pressedStep == direction, transparentAtRest: false);

        float border = UixPixel.Line(1f, scale);
        float width = UixPixel.RoundHalfUp(UixFormMetrics.StepperWidth(theme) * scale);
        float radius = Math.Max(0f, visual.Radius * scale - border);
        float opacity = visual.Opacity * (enabled || !Enabled ? 1f : UixFormStyles.DisabledPartOpacity);
        // Inside the field border; outer corners follow the field radius, the separator is a hairline.
        UixRect r = direction < 0
            ? new UixRect(field.X + border, field.Y + border, width - border, field.Height - 2f * border)
            : new UixRect(field.Right - width, field.Y + border, width - border, field.Height - 2f * border);
        UixCornerRadii radii = direction < 0
            ? new UixCornerRadii(radius, 0f, 0f, radius)
            : new UixCornerRadii(0f, radius, radius, 0f);
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = r,
            Radii = radii,
            FillFrom = part.Fill,
            FillTo = part.Fill,
            Opacity = opacity,
        }, ZDepth);
        float sepX = direction < 0 ? r.Right - border : r.X;
        runtime.Shapes.Draw(
            UixShapeStyle.Solid(new UixRect(sepX, r.Y, border, r.Height), visual.BorderColor, 0f) with { Opacity = visual.Opacity },
            ZDepth);
        icon.RenderCentered(r.CenterX, r.CenterY, part.IconColor.MultiplyAlpha(opacity), ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        minusIcon.Dispose();
        plusIcon.Dispose();
    }
}

/// <summary>
/// Multi-line text area (minimum height spacing step 24, padding 2 / 3 steps). Text is limited to the
/// lines that fit (no scrolling) and optionally to <see cref="MaxLength"/> characters; with
/// <see cref="ShowCounter"/> the helper line shows "n / max".
/// </summary>
public class UixTextArea : UixTextFieldBase
{
    private readonly UixTextAreaEditor editor;

    public UixTextArea(
        ICoreClientAPI capi,
        ElementBounds bounds,
        string? text = null,
        string? placeholder = null,
        Action<string>? onChanged = null,
        int maxLength = 0,
        bool showCounter = false,
        bool enabled = true,
        CairoFont? editorFont = null)
        : base(capi, bounds, placeholder, text, UixFormMetrics.Input(UixInputSize.Md, CurrentTheme).FontSize)
    {
        UixTheme theme = CurrentTheme;
        UixInputMetrics m = UixFormMetrics.Input(UixInputSize.Md, theme);
        EnsureHeight(bounds, UixFormMetrics.TextAreaMinHeight(theme));
        MaxLength = Math.Max(0, maxLength);
        ShowCounter = showCounter && MaxLength > 0;
        FitsLinesToHeight = editorFont is null;
        editor = new UixTextAreaEditor(capi, EditorBounds(bounds, EditorInsets(theme)), editorFont ?? EditorFont(m.FontSize));
        if (MaxLength > 0)
        {
            editor.SetMaxLength(MaxLength);
        }
        AttachEditor();
        OnTextChanged = onChanged;
        Enabled = enabled;
    }

    public int MaxLength { get; }

    public bool ShowCounter { get; }

    /// <summary>
    /// The editor is limited to the lines that fit its height (default). False when the area was given its own editor font
    /// (vanilla text dialogs): the caller sets the editor's line limit itself (e.g. vanilla <c>SetMaxHeight</c>).
    /// </summary>
    public bool FitsLinesToHeight { get; }

    public override GuiElementEditableTextBase Editor => editor;

    public UixTextAreaEditor TextAreaEditor => editor;

    /// <summary>
    /// A line limit to use instead of the lines that fit the height (0 = fit, the default). A field whose host grows it as the text grows
    /// (settings multi-line rows) sets a generous limit, so input and pasted text are never cut to the visible lines.
    /// </summary>
    public int MaxLinesOverride { get; set; }

    /// <summary>The lines of the text as the editor wraps them (0 before compose).</summary>
    public int WrappedLineCount => editor.GetLines()?.Count ?? 0;

    /// <summary>
    /// The editor's insets inside the field (unscaled, at the current GUI scale): a field of a given editor size is the
    /// editor size plus these. Lets callers size the field around an editor of an exact width (vanilla wrap widths).
    /// </summary>
    public static UixInsets EditorInsets(UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        UixInputMetrics m = UixFormMetrics.Input(UixInputSize.Md, theme);
        return UixInputLayout.TextArea(m.PaddingX, UixFormMetrics.TextAreaPaddingY(theme), TextInset);
    }

    protected override void SetEditorEnabled(bool value) => editor.SetEnabledState(value);

    protected override void OnCompose()
    {
        if (MaxLinesOverride > 0)
        {
            editor.SetMaxLines(MaxLinesOverride);
            return;
        }
        if (!FitsLinesToHeight)
        {
            return;
        }
        double lineHeight = editor.Font.GetFontExtents().Height;
        editor.SetMaxLines(UixInputLayout.MaxVisibleLines(editor.Bounds.InnerHeight, lineHeight));
    }

    protected override void OnEditorTextChanged(string text, bool byUser)
    {
        if (ShowCounter)
        {
            HelperText = $"{text.Length} / {MaxLength}";
        }
    }

    protected override (float X, float Y) PlaceholderOrigin(float textureHeight)
    {
        ElementBounds e = Editor.Bounds;
        return ((float)e.renderX + UixInputLayout.EditorTextInsetPx, (float)e.renderY);
    }

    protected override void RenderParts(float deltaTime, UixVisual visual, UixRuntime runtime)
        => editor.CaretOpacity = visual.Opacity;
}
