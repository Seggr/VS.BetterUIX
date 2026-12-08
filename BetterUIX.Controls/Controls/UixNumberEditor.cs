using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A themed number field that IS a vanilla <see cref="GuiElementNumberInput"/> (batch 6d G3): vanilla code reading it back with
/// <c>GetNumberInput(key)</c> (a hard cast) keeps working, and all number behaviour stays vanilla's (<see cref="GuiElementNumberInput.IntMode"/>,
/// <see cref="GuiElementNumberInput.Interval"/>, wheel / Up / Down stepping with the Ctrl / Shift multipliers, text validation, empty = 0
/// on focus loss, the step buttons in the right <see cref="StepperWidth"/> px: upper half +, lower half -). Only the drawing changes:
/// the field chrome resolves the <c>input</c> style class (focus ring when focused), the two step halves resolve
/// <see cref="StepperClass"/> (normal / hover / pressed / disabled) with chevron icons, the text uses the theme's body font and a
/// themed caret. Without a running <see cref="UixRuntime"/> (main menu) the vanilla drawing is used.
/// </summary>
public class UixNumberEditor : GuiElementNumberInput, IUixFocusRingOwner
{
    /// <summary>Hides vanilla's focus overlay while the themed field draws its own ring (<see cref="IUixFocusRingOwner"/>).</summary>
    public bool DrawsOwnFocusRing => themed && UixRuntime.Current is not null;

    /// <summary>Style class of the step halves (registered in <see cref="UixStyleRegistry"/>).</summary>
    public const string StepperClass = "input.stepper";

    /// <summary>Width of the step column (vanilla's hit area, <c>rightSpacing</c> 17).</summary>
    public const float StepperWidth = 17f;

    /// <summary>Chevron size in the step halves (icon scale xs 12, TY-09; was 10).</summary>
    public const float StepperIconSize = UixIconScale.Xs;

    private readonly UixCaret caret = new();
    private readonly UixIconTexture upIcon;
    private readonly UixIconTexture downIcon;
    private AnimatedValue<UixVisual>? field;
    private AnimatedValue<UixVisual>? up;
    private AnimatedValue<UixVisual>? down;
    private int pressedHalf;
    private bool themed;

    public UixNumberEditor(ICoreClientAPI capi, ElementBounds bounds, Action<string>? onTextChanged, CairoFont? font = null)
        : base(capi, bounds, onTextChanged!, font ?? EditorFont())
    {
        disabledAlpha = enabledAlpha * UixFormStyles.DisabledOpacity;
        OnCaretPositionChanged = (_, _) => caret.Restart();
        upIcon = new UixIconTexture(capi);
        downIcon = new UixIconTexture(capi);
    }

    /// <summary>Text set once the editor is composed (a value before vanilla code sets one, e.g. in previews); null = none.</summary>
    public string? InitialText { get; set; }

    /// <summary>Ortho depth of the themed drawing.</summary>
    public float ZDepth { get; set; } = 50f;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>The editor font: the theme's body face at the small size in the text colour, natural line spacing.</summary>
    public static CairoFont EditorFont()
    {
        UixTheme theme = CurrentTheme;
        CairoFont font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight, theme.Colors.Text);
        font.LineHeightMultiplier = 1.0;
        return font;
    }

    /// <summary>Step halves: raised surface at 55 % (hover full, pressed darker), muted chevron (text colour when hovered / pressed).</summary>
    public static UixStateStyles StepperStyles(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { TextColor = c.TextMuted, BorderColor = UixColor.Transparent }
            .WithFill(c.SurfaceRaised.WithAlpha(c.SurfaceRaised.A * 0.55f));
        UixVisual hover = normal.WithFill(c.SurfaceRaised) with { TextColor = c.Text };
        UixVisual active = normal.WithFill(c.SurfaceRaised.Darken(0.2f)) with { TextColor = c.Text };
        return new UixStateStyles(normal, hover, active, normal with { Opacity = UixFormStyles.DisabledPartOpacity });
    }

    /// <summary>
    /// The step half under (x, y) (absolute pixels): +1 upper (increment), -1 lower (decrement), 0 elsewhere. Same areas as vanilla's
    /// <c>OnMouseDownOnElement</c>.
    /// </summary>
    public int StepperHalfAt(int x, int y)
    {
        if (!Bounds.PointInside(x, y))
        {
            return 0;
        }
        double sw = scaled(StepperWidth);
        if (x < Bounds.absX + Bounds.OuterWidth - sw)
        {
            return 0;
        }
        double half = Bounds.OuterHeight / 2.0 - 1.0;
        return y > Bounds.absY + half + 1.0 ? -1 : 1;
    }

    public override void ComposeTextElements(Context ctx, ImageSurface surface)
    {
        themed = UixRuntime.Current is not null;
        if (!themed)
        {
            base.ComposeTextElements(ctx, surface);
            ApplyInitialText();
            return;
        }
        // Vanilla embosses its well and step buttons into the composer's static texture: draw them into a throwaway surface
        // instead (it also builds its highlight textures and the text texture). Keep our disabled text alpha.
        using var scratch = new ImageSurface(Format.Argb32, 1, 1);
        using var scratchCtx = new Context(scratch);
        bool wasEnabled = enabled;
        enabled = true;
        try
        {
            base.ComposeTextElements(scratchCtx, scratch);
        }
        finally
        {
            enabled = wasEnabled;
        }
        upIcon.Generate(UixIcon.ChevronUp, StepperIconSize);
        downIcon.Generate(UixIcon.ChevronDown, StepperIconSize);
        ApplyInitialText();
    }

    private void ApplyInitialText()
    {
        if (InitialText is { } text)
        {
            InitialText = null;
            SetValue(text);
        }
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (themed && (!enabled || args.Button != EnumMouseButton.Left))
        {
            return;
        }
        pressedHalf = StepperHalfAt(args.X, args.Y);
        base.OnMouseDownOnElement(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        pressedHalf = 0;
        base.OnMouseUp(capi, args);
    }

    public override void OnFocusGained()
    {
        base.OnFocusGained();
        caret.Restart();
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null || !themed)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        int mouseX = api.Input.MouseX;
        int mouseY = api.Input.MouseY;
        bool focused = hasFocus;
        bool isEnabled = enabled;
        var rect = new UixRect((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);

        UixInteractionState state = !isEnabled ? UixInteractionState.Disabled
            : focused ? UixInteractionState.Active
            : Bounds.PointInside(mouseX, mouseY) ? UixInteractionState.Hover : UixInteractionState.Normal;
        UixVisual v = Animate(ref field, UixStyleRegistry.Resolve(UixFormStyles.InputClass, theme).Resolve(state), state, theme, deltaTime);
        runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, scale), ZDepth);
        DrawSteppers(runtime, theme, rect, v, scale, mouseX, mouseY, deltaTime);
        if (focused && isEnabled)
        {
            runtime.Shapes.Draw(UixFocusRing.Build(rect, v.Radius, theme.Colors.FocusRing, scale, 1f), ZDepth);
        }

        // Vanilla text (and selection) without its focus highlight, caret and white step-button highlight.
        hasFocus = false;
        enabled = false;
        try
        {
            base.RenderInteractiveElements(deltaTime);
        }
        finally
        {
            hasFocus = focused;
            enabled = isEnabled;
        }
        MouseOverCursor = !isEnabled || StepperHalfAt(mouseX, mouseY) != 0 ? null! : "textselect";
        if (focused && caret.Advance(deltaTime))
        {
            DrawCaret();
        }
    }

    private void DrawSteppers(UixRuntime runtime, UixTheme theme, UixRect rect, UixVisual fieldVisual, float scale, int mouseX, int mouseY, float deltaTime)
    {
        UixStateStyles styles = UixStyleRegistry.Resolve(StepperClass, theme);
        int hovered = enabled ? StepperHalfAt(mouseX, mouseY) : 0;
        float border = fieldVisual.BorderWidth * scale;
        float sw = (float)scaled(StepperWidth);
        float top = rect.Y + border;
        float innerHeight = Math.Max(0f, rect.Height - 2f * border);
        float upHeight = UixPixel.RoundHalfUp(innerHeight / 2f);
        float x = rect.Right - sw;
        float width = Math.Max(0f, sw - border);
        float radius = Math.Max(0f, fieldVisual.Radius * scale - border);
        var upRect = new UixRect(x, top, width, upHeight);
        var downRect = new UixRect(x, top + upHeight, width, innerHeight - upHeight);
        UixVisual u = Animate(ref up, styles.Resolve(StepState(1, hovered)), StepState(1, hovered), theme, deltaTime);
        UixVisual d = Animate(ref down, styles.Resolve(StepState(-1, hovered)), StepState(-1, hovered), theme, deltaTime);
        float opacity = fieldVisual.Opacity;
        DrawHalf(runtime, upRect, new UixCornerRadii(0f, radius, 0f, 0f), u, opacity, upIcon);
        DrawHalf(runtime, downRect, new UixCornerRadii(0f, 0f, radius, 0f), d, opacity, downIcon);
        UixColor line = fieldVisual.BorderColor;
        float hair = UixPixel.Line(1f, scale);
        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(x, top, hair, innerHeight), line, 0f) with { Opacity = opacity }, ZDepth);
        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(x, top + upHeight, width, hair), line, 0f) with { Opacity = opacity }, ZDepth);
    }

    private UixInteractionState StepState(int half, int hovered)
    {
        if (!enabled)
        {
            return UixInteractionState.Disabled;
        }
        if (pressedHalf == half && hovered == half)
        {
            return UixInteractionState.Active;
        }
        return hovered == half ? UixInteractionState.Hover : UixInteractionState.Normal;
    }

    private void DrawHalf(UixRuntime runtime, UixRect rect, UixCornerRadii radii, UixVisual v, float fieldOpacity, UixIconTexture icon)
    {
        float opacity = v.Opacity * fieldOpacity;
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = UixPixel.Snap(rect),
            Radii = radii,
            FillFrom = v.FillFrom,
            FillTo = v.FillTo,
            Opacity = opacity,
        }, ZDepth);
        icon.RenderCentered(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f, v.TextColor.MultiplyAlpha(opacity), ZDepth);
    }

    private static UixVisual Animate(ref AnimatedValue<UixVisual>? value, UixVisual target, UixInteractionState state, UixTheme theme, float deltaTime)
    {
        if (value is null)
        {
            value = new AnimatedValue<UixVisual>(target, UixVisual.Lerp);
        }
        else
        {
            UixMotion motion = theme.Motion;
            UixDuration duration = state == UixInteractionState.Active ? UixDuration.Fast : UixDuration.Normal;
            value.AnimateTo(target, motion.Seconds(duration), UixEasing.Resolve(motion.EasingStandard));
        }
        value.Update(deltaTime);
        return value.Value;
    }

    private void DrawCaret()
    {
        // Vanilla's caret geometry (SetCaretPos: renderLeftOffset = caretX - InnerWidth + rightSpacing).
        string line = lines.Count > 0 ? lines[0] : "";
        int pos = Math.Clamp(CaretPosInLine, 0, line.Length);
        double caretX = Font.GetTextExtents(line.Substring(0, pos)).XAdvance;
        double leftOffset = Math.Max(0.0, caretX - Bounds.InnerWidth + scaled(StepperWidth));
        if (caretX - leftOffset >= Bounds.InnerWidth + 1)
        {
            return;
        }
        double fontHeight = Font.GetFontExtents().Height;
        double top = Math.Max(0.0, Bounds.OuterHeight - fontHeight) / 2.0;
        (float offset, float height) = UixCaret.Shorten(fontHeight);
        UixCaret.Draw(
            (float)(Bounds.renderX + caretX + scaled(1.5) - leftOffset),
            (float)(Bounds.renderY + top) + offset,
            height, 1f, ZDepth + 0.5f);
    }

    public override void Dispose()
    {
        base.Dispose();
        upIcon.Dispose();
        downIcon.Dispose();
    }
}
