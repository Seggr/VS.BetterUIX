using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// An HSV + alpha colour picker (playground <c>.uix-colorpicker</c>): a saturation / value area (two layered
/// gradients: white to the hue, then transparent to black), a hue bar (six gradient segments), an alpha bar
/// over a checkerboard, a preview swatch, a hex input (a separate <see cref="UixTextInput"/> placed by
/// <see cref="UixComposerExtensions.AddUixColorPicker"/>, see <see cref="HexField"/>) and a row of theme
/// swatches.
/// <para>
/// Pointer: press and drag in the area or on a bar; click a swatch. Keyboard: the picker is one tab stop
/// with four parts (area, hue, alpha, swatches); Tab / Shift+Tab move between them before leaving. Arrows
/// move 1% (Shift: 10%) of the part's range; on the swatches Left / Right move and Enter / Space apply.
/// Invalid hex text marks the input invalid; leaving the input restores the current value.
/// </para>
/// The value is reported in <see cref="UixColor.ToHex"/> format through <see cref="OnColorChanged"/>.
/// </summary>
public class UixColorPicker : UixElement
{
    private const int NoPart = -1;

    private readonly UixColorSwatch[] swatches;
    private readonly AnimatedValue<float>[] swatchHover;
    private readonly UixCheckerTexture alphaChecker;
    private readonly UixCheckerTexture previewChecker;
    private UixColorPickerState state;
    private UixColorPickerLayout? layout;
    private UixColorPickerPart activePart = UixColorPickerPart.Area;
    private int focusSwatch;
    private int pressedSwatch = -1;
    private int dragPart = NoPart;
    private bool pointerRelease;
    private bool hexWasFocused;

    public UixColorPicker(ICoreClientAPI capi, ElementBounds bounds, UixColor value, IReadOnlyList<UixColorSwatch>? swatches = null,
        Action<UixColor>? onChanged = null)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.swatches = (swatches ?? UixColorSwatches.FromTheme(CurrentTheme)).ToArray();
        swatchHover = this.swatches.Select(_ => AnimatedValue.Float(0f)).ToArray();
        state = UixColorPickerState.FromColor(value);
        OnColorChanged = onChanged;
        alphaChecker = new UixCheckerTexture(capi);
        previewChecker = new UixCheckerTexture(capi);
    }

    /// <summary>Raised with the new colour when the user changes it (area, bars, swatches, hex input).</summary>
    public Action<UixColor>? OnColorChanged { get; set; }

    /// <summary>The hex input kept in step with the picker (set by the composer extension).</summary>
    public UixTextFieldBase? HexField { get; set; }

    public IReadOnlyList<UixColorSwatch> Swatches => swatches;

    /// <summary>The current colour (straight alpha).</summary>
    public UixColor Color => state.Color;

    /// <summary>The current colour as #rrggbb / #rrggbbaa.</summary>
    public string Hex => state.Hex;

    /// <summary>The value as HSV + alpha.</summary>
    public UixColorPickerState Value => state;

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>Sets the colour without raising <see cref="OnColorChanged"/> (updates the hex input).</summary>
    public void SetColor(UixColor color) => Apply(UixColorPickerState.FromColor(color), notify: false, fromInput: false);

    /// <summary>
    /// Takes text typed into the hex input: a valid colour becomes the value (the input keeps the text), an
    /// invalid one marks the input invalid.
    /// </summary>
    public void SetHexFromInput(string text)
    {
        UixColorPickerState? parsed = UixColorPickerState.TryParse(text);
        if (HexField is not null)
        {
            HexField.Invalid = parsed is null;
        }
        if (parsed is not null)
        {
            Apply(parsed.Value, notify: true, fromInput: true);
        }
    }

    private void Apply(UixColorPickerState next, bool notify, bool fromInput)
    {
        string before = state.Hex;
        state = next;
        if (!fromInput && HexField is not null)
        {
            HexField.Text = state.Hex;
            HexField.Invalid = false;
        }
        if (notify && before != state.Hex)
        {
            OnColorChanged?.Invoke(state.Color);
        }
    }

    /// <summary>The picker layout for <paramref name="width"/> (unscaled) and <paramref name="swatchCount"/> swatches.</summary>
    public static UixColorPickerLayout MeasureLayout(float width, int swatchCount, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        return UixColorPickerLayout.Create(width, UixDataMetrics.PickerGap(theme),
            UixFormMetrics.Input(UixInputSize.Sm, theme).Height, swatchCount);
    }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = UixDataMetrics.PickerWidth;
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = MeasureLayout((float)Bounds.fixedWidth, swatches.Length).Height;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        layout = MeasureLayout((float)Bounds.fixedWidth, swatches.Length, theme);
        alphaChecker.Generate(layout.Alpha.Width, layout.Alpha.Height, layout.Alpha.Height * 0.5f);
        previewChecker.Generate(layout.Preview.Width, layout.Preview.Height, theme.Radii.Md);
        if (HexField is not null)
        {
            HexField.Text = state.Hex;
        }
    }

    private UixRect ToRender(UixLayoutRect r)
    {
        UixRect rect = LayoutRect;
        float s = GuiScale;
        return new UixRect(rect.X + r.X * s, rect.Y + r.Y * s, r.Width * s, r.Height * s);
    }

    /// <summary>The pointer relative to the element's top-left, unscaled.</summary>
    private (float X, float Y) Local(int x, int y)
    {
        UixRect rect = LayoutRect;
        return ((x - rect.X) / GuiScale, (y - rect.Y) / GuiScale);
    }

    private void DragTo(int part, int x, int y)
    {
        if (layout is null)
        {
            return;
        }
        (float lx, float ly) = Local(x, y);
        UixColorPickerState next = (UixColorPickerPart)part switch
        {
            UixColorPickerPart.Area => state.WithArea(lx - layout.Area.X, ly - layout.Area.Y, layout.Area.Width, layout.Area.Height),
            UixColorPickerPart.Hue => state.WithHueAt(lx - layout.Hue.X, layout.Hue.Width),
            UixColorPickerPart.Alpha => state.WithAlphaAt(lx - layout.Alpha.X, layout.Alpha.Width),
            _ => state,
        };
        Apply(next, notify: true, fromInput: false);
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (!Enabled || args.Button != EnumMouseButton.Left || layout is null)
        {
            return;
        }
        (float lx, float ly) = Local(args.X, args.Y);
        (UixColorPickerPart Part, int Swatch)? hit = layout.HitTest(lx, ly);
        if (hit is null)
        {
            return;
        }
        base.OnMouseDownOnElement(capi, args);
        activePart = hit.Value.Part;
        if (hit.Value.Part == UixColorPickerPart.Swatches)
        {
            focusSwatch = hit.Value.Swatch;
            ApplySwatch(hit.Value.Swatch);
            return;
        }
        dragPart = (int)hit.Value.Part;
        DragTo(dragPart, args.X, args.Y);
    }

    public override void OnMouseMove(ICoreClientAPI capi, MouseEvent args)
    {
        if (dragPart != NoPart && Enabled)
        {
            DragTo(dragPart, args.X, args.Y);
        }
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (dragPart != NoPart && args.Button == EnumMouseButton.Left)
        {
            dragPart = NoPart;
        }
        pointerRelease = true;
        base.OnMouseUp(capi, args);
        pointerRelease = false;
    }

    private void ApplySwatch(int index)
    {
        if (index < 0 || index >= swatches.Length)
        {
            return;
        }
        pressedSwatch = index;
        Apply(UixColorPickerState.FromColor(swatches[index].Color), notify: true, fromInput: false);
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (!hasFocus || !Enabled)
        {
            return;
        }
        if (args.KeyCode == (int)GlKeys.Tab)
        {
            int next = (int)activePart + (args.ShiftPressed ? -1 : 1);
            int last = swatches.Length > 0 ? (int)UixColorPickerPart.Swatches : (int)UixColorPickerPart.Alpha;
            if (next >= 0 && next <= last)
            {
                activePart = (UixColorPickerPart)next;
                args.Handled = true;
            }
            return;
        }
        (int dx, int dy) = args.KeyCode switch
        {
            (int)GlKeys.Left => (-1, 0),
            (int)GlKeys.Right => (1, 0),
            (int)GlKeys.Up => (0, 1),
            (int)GlKeys.Down => (0, -1),
            _ => (0, 0),
        };
        if (dx == 0 && dy == 0)
        {
            base.OnKeyDown(capi, args);
            return;
        }
        args.Handled = true;
        if (activePart == UixColorPickerPart.Swatches)
        {
            if (swatches.Length > 0)
            {
                focusSwatch = Math.Clamp(focusSwatch + dx - dy * (layout?.SwatchesPerRow ?? 1), 0, swatches.Length - 1);
            }
            return;
        }
        Apply(state.Nudge(activePart, dx, dy, args.ShiftPressed), notify: true, fromInput: false);
    }

    public override void OnFocusGained()
    {
        bool pointer = Interaction.IsPressed;
        base.OnFocusGained();
        if (!pointer)
        {
            // Shift+Tab into the picker lands on its last part.
            bool shift = api.Input.KeyboardKeyState[(int)GlKeys.ShiftLeft] || api.Input.KeyboardKeyState[(int)GlKeys.ShiftRight];
            activePart = shift && swatches.Length > 0 ? UixColorPickerPart.Swatches : shift ? UixColorPickerPart.Alpha : UixColorPickerPart.Area;
        }
    }

    public override void OnFocusLost()
    {
        base.OnFocusLost();
        dragPart = NoPart;
    }

    /// <summary>Enter / Space on the swatches applies the focused swatch.</summary>
    protected override void OnActivated()
    {
        if (!pointerRelease && activePart == UixColorPickerPart.Swatches)
        {
            ApplySwatch(focusSwatch);
        }
    }

    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
    {
        if (layout is null)
        {
            return base.FocusRingShape(current);
        }
        UixTheme theme = CurrentTheme;
        return activePart switch
        {
            UixColorPickerPart.Area => (ToRender(layout.Area), theme.Radii.Md),
            UixColorPickerPart.Hue => (ToRender(layout.Hue), layout.Hue.Height * 0.5f),
            UixColorPickerPart.Alpha => (ToRender(layout.Alpha), layout.Alpha.Height * 0.5f),
            _ when swatches.Length > 0 => (ToRender(layout.Swatch(Math.Clamp(focusSwatch, 0, swatches.Length - 1))), theme.Radii.Sm),
            _ => base.FocusRingShape(current),
        };
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        SyncHexField();
        if (layout is null)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        float scale = GuiScale;
        float opacity = visual.Opacity;
        UixColor color = state.Color;
        UixColor opaque = color.WithAlpha(1f);

        // Saturation / value area: white -> hue (left to right), then transparent -> black (top to bottom).
        UixRect area = ToRender(layout.Area);
        float areaRadius = theme.Radii.Md * scale;
        UixColor hue = UixColorMath.Hue(state.H);
        runtime.Shapes.Draw(Gradient(area, UixCornerRadii.All(areaRadius), UixColor.White, hue, 90f, opacity), ZDepth);
        runtime.Shapes.Draw(Gradient(area, UixCornerRadii.All(areaRadius), UixColor.Black.WithAlpha(0f), UixColor.Black, 180f, opacity), ZDepth);

        // Hue bar: one gradient per pair of stops (overlapping 1px so no seam shows).
        UixRect hueBar = ToRender(layout.Hue);
        IReadOnlyList<UixColor> stops = UixColorMath.HueStops;
        int segments = stops.Count - 1;
        float segment = hueBar.Width / segments;
        float pill = hueBar.Height * 0.5f;
        for (int i = 0; i < segments; i++)
        {
            float left = hueBar.X + i * segment - (i > 0 ? 1f : 0f);
            float right = hueBar.X + (i + 1) * segment + (i < segments - 1 ? 1f : 0f);
            var radii = new UixCornerRadii(i == 0 ? pill : 0f, i == segments - 1 ? pill : 0f, i == segments - 1 ? pill : 0f, i == 0 ? pill : 0f);
            runtime.Shapes.Draw(Gradient(new UixRect(left, hueBar.Y, right - left, hueBar.Height), radii, stops[i], stops[i + 1], 90f, opacity), ZDepth);
        }

        // Alpha bar: checkerboard, then transparent -> the opaque colour.
        UixRect alphaBar = ToRender(layout.Alpha);
        alphaChecker.Render(alphaBar.X, alphaBar.Y, opacity, ZDepth);
        runtime.Shapes.Draw(Gradient(alphaBar, UixCornerRadii.All(pill), opaque.WithAlpha(0f), opaque, 90f, opacity), ZDepth);

        // Handles.
        DrawHandle(runtime, area.X + state.S * area.Width, area.Y + (1f - state.V) * area.Height, opaque, opacity);
        DrawHandle(runtime, hueBar.X + state.H / 360f * hueBar.Width, hueBar.CenterY, hue, opacity);
        DrawHandle(runtime, alphaBar.X + state.A * alphaBar.Width, alphaBar.CenterY, null, opacity);

        // Preview: checkerboard + colour + hairline border.
        UixRect preview = ToRender(layout.Preview);
        previewChecker.Render(preview.X, preview.Y, opacity, ZDepth);
        runtime.Shapes.Draw((new UixVisual { BorderColor = c.Border, BorderWidth = 1f, Radius = theme.Radii.Md, Opacity = opacity }
            .WithFill(color)).ToShapeStyle(preview, theme, scale), ZDepth);

        RenderSwatches(runtime, deltaTime, opacity);
    }

    private void RenderSwatches(UixRuntime runtime, float deltaTime, float opacity)
    {
        UixTheme theme = runtime.Theme;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        float scale = GuiScale;
        int hovered = -1;
        if (Enabled && Interaction.IsHovered && layout is not null)
        {
            (float lx, float ly) = Local(api.Input.MouseX, api.Input.MouseY);
            (UixColorPickerPart Part, int Swatch)? hit = layout.HitTest(lx, ly);
            hovered = hit?.Part == UixColorPickerPart.Swatches ? hit.Value.Swatch : -1;
        }
        for (int i = 0; i < swatches.Length; i++)
        {
            swatchHover[i].AnimateTo(i == hovered ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            swatchHover[i].Update(deltaTime);
            UixRect r = ToRender(layout!.Swatch(i));
            float grow = 1f + (UixDataMetrics.SwatchHoverScale - 1f) * swatchHover[i].Value;
            var scaled = UixPopupLayout.ScaleAbout(r, r.CenterX, r.CenterY, grow);
            float radius = theme.Radii.Sm * scale * grow;
            if (i == pressedSwatch)
            {
                // aria-pressed: a text-coloured outline (SwatchPressedWidth) SwatchPressedGap outside.
                float o = UixPixel.RoundHalfUp(UixDataMetrics.SwatchPressedGap * scale) + UixPixel.Line(UixDataMetrics.SwatchPressedWidth, scale);
                runtime.Shapes.Draw(new UixShapeStyle
                {
                    Rect = UixPixel.Snap(scaled, grow).Inflate(o),
                    Radii = UixCornerRadii.All(radius + o),
                    FillFrom = UixColor.Transparent,
                    FillTo = UixColor.Transparent,
                    BorderColor = theme.Colors.Text,
                    BorderWidth = UixPixel.Line(UixDataMetrics.SwatchPressedWidth, scale),
                    Opacity = opacity,
                }, ZDepth);
            }
            runtime.Shapes.Draw(new UixShapeStyle
            {
                Rect = UixPixel.Snap(scaled, grow), // hover grow is a scale animation: snapped only at rest (R7)
                Radii = UixCornerRadii.All(radius),
                FillFrom = swatches[i].Color,
                FillTo = swatches[i].Color,
                BorderColor = UixDataStyles.SwatchBorder,
                BorderWidth = UixPixel.Line(1f, scale),
                Opacity = opacity,
            }, ZDepth);
        }
    }

    /// <summary>Keeps the hex input in step: leaving it restores the current value (CSS: on blur).</summary>
    private void SyncHexField()
    {
        if (HexField is null)
        {
            return;
        }
        bool focused = HexField.Editor.HasFocus;
        if (hexWasFocused && !focused)
        {
            HexField.Text = state.Hex;
            HexField.Invalid = false;
        }
        hexWasFocused = focused;
    }

    private static UixShapeStyle Gradient(UixRect rect, UixCornerRadii radii, UixColor from, UixColor to, float angle, float opacity) => new()
    {
        Rect = UixPixel.Snap(rect),
        Radii = radii,
        FillFrom = from,
        FillTo = to,
        GradientAngleDegrees = angle,
        Opacity = opacity,
    };

    /// <summary>
    /// A 16px round handle: 2px white border, a 1px dark ring outside it and, when filled with
    /// <paramref name="fill"/>, elevation 1 (a hollow handle has no shadow, which would show through).
    /// </summary>
    private void DrawHandle(UixRuntime runtime, float cx, float cy, UixColor? fill, float opacity)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        float size = UixDataMetrics.PickerHandleSize * scale;
        float hair = UixPixel.Line(UixDataMetrics.PickerHandleRing, scale);
        var inner = new UixRect(cx - size * 0.5f, cy - size * 0.5f, size, size);
        UixRect ring = UixPixel.Snap(inner).Inflate(hair);
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = ring,
            Radii = UixCornerRadii.All(ring.Width * 0.5f),
            FillFrom = UixColor.Transparent,
            FillTo = UixColor.Transparent,
            BorderColor = UixDataStyles.HandleRing,
            BorderWidth = hair,
            Opacity = opacity,
        }, ZDepth);
        var handle = new UixVisual
        {
            Radius = UixDataMetrics.PickerHandleSize * 0.5f,
            BorderColor = UixColor.White,
            BorderWidth = UixDataMetrics.PickerHandleBorder,
            Elevation = fill.HasValue ? 1f : 0f,
            Opacity = opacity,
        }.WithFill(fill ?? UixColor.Transparent);
        runtime.Shapes.Draw(handle.ToShapeStyle(inner, theme, scale), ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        alphaChecker.Dispose();
        previewChecker.Dispose();
    }
}
