using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A slider with one thumb (single value) or two thumbs (range; the thumbs cannot cross). Values snap to
/// <see cref="Step"/> within [<see cref="Min"/>, <see cref="Max"/>]. Pressing the track moves the nearest
/// thumb there and starts a drag; arrow keys move one step (shift: ten), PageUp / PageDown a tenth of the
/// range, Home / End to the ends. In a range slider Tab moves between the two thumbs before leaving.
/// <para>
/// Optional value tooltip above the thumb (<see cref="UixSliderTooltip"/>; fades with motion-fast and
/// slides with the emphasized easing) and an optional value label at the right
/// (<see cref="ValueLabelWidth"/>, unscaled). Values are formatted with <see cref="Format"/> where
/// <c>{v}</c> is the value. The tooltip draws above the bounds; leave room for it.
/// </para>
/// </summary>
public class UixSlider : UixElement
{
    private const int NoThumb = -1;

    private readonly float[] values;
    private readonly AnimatedValue<float>[] emphasis;
    private readonly AnimatedValue<float>[] dragScale;
    private readonly AnimatedValue<float>[] tipVisibility;
    private readonly UixTextTexture[] tips;
    private readonly UixTextTexture valueLabel;
    private float min;
    private float max;
    private float step;
    private string? format;
    private int activeThumb;
    private int dragThumb = NoThumb;
    private float dragStartValue;
    private bool composed;
    private Func<float, string>? valueFormatter;
    private float? alarmValue;

    public UixSlider(
        ICoreClientAPI capi,
        ElementBounds bounds,
        float min,
        float max,
        float value,
        float step = 1f,
        float? upperValue = null,
        string? format = null,
        UixSliderTooltip tooltip = UixSliderTooltip.Auto,
        float valueLabelWidth = 0f,
        bool enabled = true)
        : base(capi, bounds, UixFormStyles.SliderClass)
    {
        if (max < min)
        {
            (min, max) = (max, min);
        }
        this.min = min;
        this.max = max;
        this.step = step;
        this.format = format;
        Tooltip = tooltip;
        ValueLabelWidth = Math.Max(0f, valueLabelWidth);

        int count = upperValue.HasValue ? 2 : 1;
        values = new float[count];
        emphasis = new AnimatedValue<float>[count];
        dragScale = new AnimatedValue<float>[count];
        tipVisibility = new AnimatedValue<float>[count];
        tips = new UixTextTexture[count];
        for (int i = 0; i < count; i++)
        {
            emphasis[i] = AnimatedValue.Float(0f);
            dragScale[i] = AnimatedValue.Float(1f);
            tipVisibility[i] = AnimatedValue.Float(tooltip == UixSliderTooltip.Always ? 1f : 0f);
            tips[i] = new UixTextTexture(capi);
        }
        values[0] = UixSliderMath.Snap(value, min, max, step);
        if (upperValue.HasValue)
        {
            values[1] = Math.Max(values[0], UixSliderMath.Snap(upperValue.Value, min, max, step));
        }
        valueLabel = new UixTextTexture(capi);
        Enabled = enabled;
    }

    /// <summary>Single slider: raised with the new value when the user changes it.</summary>
    public Action<float>? OnValueChanged { get; set; }

    /// <summary>Range slider: raised with (lower, upper) when the user moves a thumb.</summary>
    public Action<float, float>? OnRangeChanged { get; set; }

    /// <summary>
    /// Single slider: raised with the value when a user change is complete (vanilla <c>TriggerOnlyOnMouseUp</c>): at the end
    /// of a pointer drag / track press when the value differs from where the drag started, and at once for keyboard steps.
    /// Use it for settings that are expensive to apply; <see cref="OnValueChanged"/> still follows every step.
    /// </summary>
    public Action<float>? OnValueCommitted { get; set; }

    /// <summary>
    /// Formats a value for the tooltip and the value label instead of <see cref="Format"/> (named steps such as
    /// "Off" / "High quality", "unlimited" at the maximum). Null uses <see cref="Format"/>.
    /// </summary>
    public Func<float, string>? ValueFormatter
    {
        get => valueFormatter;
        set
        {
            valueFormatter = value;
            RegenerateTexts();
        }
    }

    /// <summary>
    /// Values above this are marked on the track in the danger colour (vanilla <c>SetAlarmValue</c>: the view distance a
    /// multiplayer server does not provide). Null = no mark.
    /// </summary>
    public float? AlarmValue
    {
        get => alarmValue;
        set => alarmValue = value;
    }

    public bool IsRange => values.Length == 2;

    public float Min => min;

    public float Max => max;

    public float Step => step;

    /// <summary>The value (the lower value of a range slider). Setting it does not raise the callbacks.</summary>
    public float Value
    {
        get => values[0];
        set => SetValue(0, value, notify: false);
    }

    /// <summary>The upper value of a range slider (equals <see cref="Value"/> for a single slider).</summary>
    public float UpperValue
    {
        get => values[^1];
        set => SetValue(values.Length - 1, value, notify: false);
    }

    public UixSliderTooltip Tooltip { get; set; }

    /// <summary>Unscaled width reserved at the right for the value label (0 = no label).</summary>
    public float ValueLabelWidth { get; }

    /// <summary>Value template, <c>{v}</c> = the value formatted with the step's decimals.</summary>
    public string? Format
    {
        get => format;
        set
        {
            format = value;
            RegenerateTexts();
        }
    }

    /// <summary>The formatted value (or "lo – hi" range) as shown in the value label.</summary>
    public string ValueText => IsRange
        ? (valueFormatter is not null ? valueFormatter(values[0]) + " – " + valueFormatter(values[1]) : UixSliderMath.FormatRange(values[0], values[1], step, format))
        : FormatValue(values[0]);

    private string FormatValue(float value) => valueFormatter?.Invoke(value) ?? UixSliderMath.Format(value, step, format);

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>Gap between the track and the value label (spacing step 3).</summary>
    private static float LabelGap(UixTheme theme) => theme.Spacing.Get(3);

    /// <summary>Changes one thumb's value (snapped, constrained so range thumbs never cross).</summary>
    public void SetValue(int thumb, float value, bool notify)
    {
        if (thumb < 0 || thumb >= values.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(thumb));
        }
        float v = UixSliderMath.Snap(value, min, max, step);
        if (IsRange)
        {
            v = UixSliderMath.ConstrainThumb(thumb, v, values[0], values[1]);
        }
        if (v == values[thumb])
        {
            return;
        }
        values[thumb] = v;
        RegenerateTexts();
        if (!notify)
        {
            return;
        }
        if (IsRange)
        {
            OnRangeChanged?.Invoke(values[0], values[1]);
        }
        else
        {
            OnValueChanged?.Invoke(values[0]);
        }
    }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = UixFormMetrics.SliderHeight;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        composed = true;
        RegenerateTexts();
    }

    private void RegenerateTexts()
    {
        if (!composed)
        {
            return;
        }
        UixTheme theme = CurrentTheme;
        if (Tooltip != UixSliderTooltip.Never)
        {
            CairoFont tipFont = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight); // value: essential, sm (TY-03)
            for (int i = 0; i < values.Length; i++)
            {
                string text = FormatValue(values[i]);
                if (tips[i].IsEmpty || tips[i].Text != text)
                {
                    tips[i].Generate(text, tipFont);
                }
            }
        }
        if (ValueLabelWidth > 0f)
        {
            string label = ValueText;
            if (valueLabel.IsEmpty || valueLabel.Text != label)
            {
                valueLabel.Generate(label,
                    UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight));
            }
        }
    }

    /// <summary>Track left edge and width in render pixels, relative to the element's left edge.</summary>
    private (float Left, float Width) TrackSpan(UixTheme theme)
    {
        float scale = GuiScale;
        float reserved = ValueLabelWidth > 0f ? (ValueLabelWidth + LabelGap(theme)) * scale : 0f;
        return (0f, Math.Max(0f, (float)Bounds.OuterWidth - reserved));
    }

    private float ThumbCenterX(int thumb, float trackWidth)
    {
        float fraction = UixSliderMath.Fraction(values[thumb], min, max);
        return UixSliderMath.ThumbCenter(fraction, 0f, trackWidth, UixFormMetrics.SliderThumbSize * GuiScale);
    }

    private float ValueAtPointer(int mouseX)
    {
        (float left, float width) = TrackSpan(CurrentTheme);
        float x = (float)(mouseX - Bounds.absX);
        float fraction = UixSliderMath.FractionAt(x, left, width, UixFormMetrics.SliderThumbSize * GuiScale);
        return UixSliderMath.ValueAt(fraction, min, max);
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (!Enabled || args.Button != EnumMouseButton.Left)
        {
            return;
        }
        (_, float trackWidth) = TrackSpan(CurrentTheme);
        if (args.X - Bounds.absX > trackWidth)
        {
            // A press on the value label is not a track press.
            return;
        }
        base.OnMouseDownOnElement(capi, args);
        float v = ValueAtPointer(args.X);
        int thumb = IsRange ? UixSliderMath.NearestThumb(v, values[0], values[1]) : 0;
        activeThumb = thumb;
        dragThumb = thumb;
        dragStartValue = values[thumb];
        SetValue(thumb, v, notify: true);
    }

    public override void OnMouseMove(ICoreClientAPI capi, MouseEvent args)
    {
        if (dragThumb != NoThumb && Enabled)
        {
            SetValue(dragThumb, ValueAtPointer(args.X), notify: true);
        }
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (dragThumb != NoThumb && args.Button == EnumMouseButton.Left)
        {
            int ended = dragThumb;
            dragThumb = NoThumb;
            if (!IsRange && values[ended] != dragStartValue)
            {
                OnValueCommitted?.Invoke(values[ended]);
            }
        }
        base.OnMouseUp(capi, args);
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (!hasFocus || !Enabled)
        {
            return;
        }
        if (IsRange && args.KeyCode == (int)GlKeys.Tab)
        {
            // Two tab stops, like the two focusable thumbs of the playground's range slider.
            int next = activeThumb + (args.ShiftPressed ? -1 : 1);
            if (next is >= 0 and <= 1)
            {
                activeThumb = next;
                args.Handled = true;
            }
            return;
        }
        UixSliderKey key = MapKey(args.KeyCode);
        if (key == UixSliderKey.None)
        {
            return;
        }
        args.Handled = true;
        float target = UixSliderMath.ApplyKey(key, values[activeThumb], min, max, step, args.ShiftPressed);
        float before = values[activeThumb];
        SetValue(activeThumb, target, notify: true);
        if (!IsRange && values[activeThumb] != before)
        {
            OnValueCommitted?.Invoke(values[activeThumb]);
        }
    }

    private static UixSliderKey MapKey(int keyCode) => keyCode switch
    {
        (int)GlKeys.Left or (int)GlKeys.Down => UixSliderKey.Decrease,
        (int)GlKeys.Right or (int)GlKeys.Up => UixSliderKey.Increase,
        (int)GlKeys.PageDown => UixSliderKey.PageDecrease,
        (int)GlKeys.PageUp => UixSliderKey.PageIncrease,
        (int)GlKeys.Home => UixSliderKey.Home,
        (int)GlKeys.End => UixSliderKey.End,
        _ => UixSliderKey.None,
    };

    public override void OnFocusGained()
    {
        bool pointer = Interaction.IsPressed;
        base.OnFocusGained();
        if (!pointer && IsRange)
        {
            // Shift+Tab into a range slider lands on the upper thumb.
            bool shift = api.Input.KeyboardKeyState[(int)GlKeys.ShiftLeft] || api.Input.KeyboardKeyState[(int)GlKeys.ShiftRight];
            activeThumb = shift ? 1 : 0;
        }
    }

    public override void OnFocusLost()
    {
        base.OnFocusLost();
        if (dragThumb != NoThumb && !IsRange && values[dragThumb] != dragStartValue)
        {
            OnValueCommitted?.Invoke(values[dragThumb]);
        }
        dragThumb = NoThumb;
    }

    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
    {
        (_, float trackWidth) = TrackSpan(CurrentTheme);
        float size = UixFormMetrics.SliderThumbSize * GuiScale;
        UixRect rect = LayoutRect;
        float cx = rect.X + ThumbCenterX(activeThumb, trackWidth);
        return (new UixRect(cx - size * 0.5f, rect.CenterY - size * 0.5f, size, size), UixFormMetrics.SliderThumbSize * 0.5f);
    }

    private int HoveredThumb(float trackWidth)
    {
        if (!Enabled || !Interaction.IsHovered)
        {
            return NoThumb;
        }
        float scale = GuiScale;
        float reach = (UixFormMetrics.SliderThumbSize * 0.5f + UixFormMetrics.SliderHaloWidth) * scale;
        float mx = (float)(api.Input.MouseX - Bounds.absX);
        int best = NoThumb;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < values.Length; i++)
        {
            float d = Math.Abs(mx - ThumbCenterX(i, trackWidth));
            if (d <= reach && d < bestDistance)
            {
                best = i;
                bestDistance = d;
            }
        }
        return best;
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        Func<float, float> emphasized = UixEasing.Resolve(motion.EasingEmphasized);
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        (float trackLeft, float trackWidth) = TrackSpan(theme);
        float cy = rect.CenterY;

        // Track and filled range.
        float trackH = UixFormMetrics.SliderTrackHeight * scale;
        var track = new UixRect(rect.X + trackLeft, cy - trackH * 0.5f, trackWidth, trackH);
        (UixColor trackFrom, UixColor trackTo) = UixFormStyles.SliderTrack(c);
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = track,
            Radii = UixCornerRadii.All(trackH * 0.5f),
            FillFrom = trackFrom,
            FillTo = trackTo,
            Opacity = visual.Opacity,
        }.Snapped(), ZDepth);

        float hiX = rect.X + ThumbCenterX(values.Length - 1, trackWidth);
        float loX = IsRange ? rect.X + ThumbCenterX(0, trackWidth) : track.X;
        if (hiX - loX > 0.5f)
        {
            (UixColor rangeFrom, UixColor rangeTo) = UixFormStyles.SliderRange(c);
            runtime.Shapes.Draw(new UixShapeStyle
            {
                Rect = new UixRect(loX, track.Y, hiX - loX, trackH),
                Radii = UixCornerRadii.All(trackH * 0.5f),
                FillFrom = rangeFrom,
                FillTo = rangeTo,
                Opacity = visual.Opacity,
            }.Snapped(), ZDepth);
        }

        // Alarm zone: the part of the track above AlarmValue, in the danger colour.
        if (alarmValue is float alarm && alarm < max)
        {
            float ax = rect.X + UixSliderMath.ThumbCenter(UixSliderMath.Fraction(Math.Max(alarm, min), min, max), 0f, trackWidth,
                UixFormMetrics.SliderThumbSize * scale);
            float right = track.X + track.Width;
            if (right - ax > 0.5f)
            {
                runtime.Shapes.Draw(new UixShapeStyle
                {
                    Rect = new UixRect(ax, track.Y, right - ax, trackH),
                    Radii = UixCornerRadii.All(trackH * 0.5f),
                    FillFrom = c.Danger.MultiplyAlpha(0.6f),
                    FillTo = c.Danger.MultiplyAlpha(0.6f),
                    Opacity = visual.Opacity,
                }.Snapped(), ZDepth);
            }
        }

        // Per-thumb emphasis (hover / drag), drag scale and tooltip visibility.
        int hovered = HoveredThumb(trackWidth);
        for (int i = 0; i < values.Length; i++)
        {
            bool emphasised = Enabled && (i == hovered || i == dragThumb);
            emphasis[i].AnimateTo(emphasised ? 1f : 0f, motion.Seconds(UixDuration.Normal), standard);
            emphasis[i].Update(deltaTime);
            dragScale[i].AnimateTo(i == dragThumb ? UixFormMetrics.SliderDragScale : 1f, motion.Seconds(UixDuration.Normal), standard);
            dragScale[i].Update(deltaTime);
            bool tip = Tooltip switch
            {
                UixSliderTooltip.Always => true,
                UixSliderTooltip.Auto => Enabled && (emphasised || (i == activeThumb && hasFocus && Interaction.IsFocusVisible)),
                _ => false,
            };
            tipVisibility[i].AnimateTo(tip ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            tipVisibility[i].Update(deltaTime);
        }

        // Thumbs: the active thumb last, so it sits on top when range thumbs meet.
        for (int n = 0; n < values.Length; n++)
        {
            int i = values.Length == 2 && n == 0 ? 1 - activeThumb : (values.Length == 2 ? activeThumb : 0);
            float cx = rect.X + ThumbCenterX(i, trackWidth);
            float e = emphasis[i].Value;
            float drag = dragScale[i].Value;
            float size = UixFormMetrics.SliderThumbSize * scale * drag;
            var thumbRect = new UixRect(cx - size * 0.5f, cy - size * 0.5f, size, size);
            if (e > 0.001f)
            {
                // The halo rings the thumb's (snapped at rest) box by a whole-pixel width; unsnapped while the drag scale animates (R7).
                UixRect halo = UixPixel.Snap(thumbRect, drag).Inflate(UixPixel.RoundHalfUp(UixFormMetrics.SliderHaloWidth * scale));
                runtime.Shapes.Draw(
                    UixShapeStyle.Solid(halo, UixFormStyles.SliderHalo(c).MultiplyAlpha(e), halo.Width * 0.5f, drag) with { Opacity = visual.Opacity },
                    ZDepth);
            }
            UixVisual thumb = visual with { Elevation = visual.Elevation + e };
            runtime.Shapes.Draw(thumb.ToShapeStyle(thumbRect, theme, scale, drag), ZDepth);
        }

        // Tooltips: slide up by 4px while fading in.
        for (int i = 0; i < values.Length; i++)
        {
            float t = tipVisibility[i].Value;
            if (t <= 0.001f || tips[i].IsEmpty)
            {
                continue;
            }
            float slide = UixFormMetrics.SliderTooltipSlide * (1f - emphasized(t)) * scale;
            float padX = theme.Spacing.Get(2) * scale;
            float padY = UixFormMetrics.SliderTooltipPaddingY * scale;
            float w = tips[i].Width + 2f * padX;
            float h = tips[i].Height + 2f * padY;
            float cx = rect.X + ThumbCenterX(i, trackWidth);
            float bottom = cy - UixFormMetrics.SliderThumbSize * 0.5f * scale - UixFormMetrics.SliderTooltipGap * scale + slide;
            var box = new UixRect(UixPixel.RoundHalfUp(cx - w * 0.5f), UixPixel.RoundHalfUp(bottom - h), w, h);
            UixVisual tipVisual = new UixVisual
            {
                BorderColor = c.Border,
                BorderWidth = 1f,
                Radius = theme.Radii.Sm,
                Elevation = 2f,
                Opacity = t * visual.Opacity,
            }.WithFill(c.SurfaceRaised);
            runtime.Shapes.Draw(tipVisual.ToShapeStyle(box, theme, scale), ZDepth + 1f);
            tips[i].Render(box.X + padX, box.Y + padY, c.Text.MultiplyAlpha(t * visual.Opacity), ZDepth + 1f);
        }

        // Value label, right-aligned in its reserved column.
        if (ValueLabelWidth > 0f && !valueLabel.IsEmpty)
        {
            float x = rect.Right - valueLabel.Width;
            float y = cy - valueLabel.Height * 0.5f;
            valueLabel.Render(x, y, visual.TextColor.MultiplyAlpha(visual.Opacity), ZDepth);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixTextTexture tip in tips)
        {
            tip.Dispose();
        }
        valueLabel.Dispose();
    }
}
