using System;
using System.Linq.Expressions;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A themed slider that IS a vanilla <see cref="GuiElementSlider"/> (batch 7c, gap G13): vanilla code reading it back with <c>GetSlider(key)</c>
/// (a hard cast) keeps working, and all behaviour stays vanilla's (<see cref="GuiElementSlider.SetValues"/>, <see cref="GuiElementSlider.SetValue"/>,
/// <see cref="GuiElementSlider.GetValue"/>, skip / allowed values, alarm value, the handler on drag / wheel / arrow keys, trigger-on-mouse-up,
/// <see cref="GuiElementSlider.OnSliderTooltip"/>). Only the drawing changes: a <see cref="UixVanillaControlStyles.SliderTrackClass"/> track over
/// exactly vanilla's mouse range (<see cref="UixVanillaControlLayout.Slider"/>), the <see cref="UixVanillaControlStyles.SliderFillClass"/> part up
/// to the thumb, the thumb in the <c>slider</c> class at the value vanilla maps the mouse to, and the
/// <see cref="UixVanillaControlStyles.SliderValueClass"/> bubble above it while hovering or dragging (vanilla's tooltip text). The alarm range is the
/// <see cref="UixVanillaControlStyles.SliderAlarmClass"/> wash on the track; the resting text (<see cref="GuiElementSlider.ShowTextWhenResting"/>) is drawn centred in the bounds. Vanilla's
/// private state is read through compiled field getters; without a running <see cref="UixRuntime"/>, when a field is missing, or after a
/// drawing error, vanilla draws. The drawing is shared with the global restyle of plain vanilla sliders (<see cref="DrawThemed"/>, TODO-0127).
/// </summary>
public class UixSliderControl : GuiElementSlider
{
    private static readonly System.Func<GuiElementSlider, int>? MinGetter = FieldGetter<int>("minValue");
    private static readonly System.Func<GuiElementSlider, int>? MaxGetter = FieldGetter<int>("maxValue");
    private static readonly System.Func<GuiElementSlider, int>? AlarmGetter = FieldGetter<int>("alarmValue");
    private static readonly System.Func<GuiElementSlider, string?>? UnitGetter = FieldGetter<string?>("unit");
    private static readonly System.Func<GuiElementSlider, bool>? DownGetter = FieldGetter<bool>("mouseDownOnSlider");
    private static readonly System.Func<GuiElementSlider, bool>? OverGetter = FieldGetter<bool>("mouseOnSlider");
    private static readonly System.Func<GuiElementSlider, double>? PaddingGetter = FieldGetter<double>("padding");
    private static readonly System.Func<GuiElementSlider, double>? HandleWidthGetter = FieldGetter<double>("handleWidth");

    private readonly UixSliderTexts texts;
    private bool themed;
    private bool failed;

    public UixSliderControl(ICoreClientAPI capi, ActionConsumable<int>? onNewSliderValue, ElementBounds bounds)
        : base(capi, onNewSliderValue!, bounds)
    {
        texts = new UixSliderTexts(capi);
    }

    /// <summary>Ortho depth of the themed track and thumb.</summary>
    public float ZDepth { get; set; } = UixZ.Base;

    /// <summary>True when the themed drawing is in use (runtime present at compose, vanilla's fields found, no drawing error since).</summary>
    public bool IsThemed => themed && !failed;

    private static bool FieldsFound => MinGetter is not null && MaxGetter is not null && AlarmGetter is not null && UnitGetter is not null
        && DownGetter is not null && OverGetter is not null && PaddingGetter is not null && HandleWidthGetter is not null;

    private static System.Func<GuiElementSlider, T>? FieldGetter<T>(string name)
    {
        FieldInfo? info = typeof(GuiElementSlider).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (info is null || !typeof(T).IsAssignableFrom(info.FieldType))
        {
            return null;
        }
        ParameterExpression slider = Expression.Parameter(typeof(GuiElementSlider), "slider");
        Expression body = Expression.Field(slider, info);
        if (body.Type != typeof(T))
        {
            body = Expression.Convert(body, typeof(T));
        }
        return Expression.Lambda<System.Func<GuiElementSlider, T>>(body, slider).Compile();
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        themed = UixRuntime.Current is not null && FieldsFound && !failed;
        if (!themed)
        {
            base.ComposeElements(ctxStatic, surfaceStatic);
            return;
        }
        // Vanilla embosses its well into the static texture: draw it into a throwaway surface (vanilla still sets its handle size and padding
        // and builds its textures for the fallback).
        using var scratch = new ImageSurface(Format.Argb32, 1, 1);
        using var scratchCtx = new Context(scratch);
        base.ComposeElements(scratchCtx, scratch);
        texts.Invalidate();
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null || !themed || failed)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        try
        {
            var state = new UixVanillaSliderState(GetValue(), MinGetter!(this), MaxGetter!(this), AlarmGetter!(this), UnitGetter!(this),
                DownGetter!(this), OverGetter!(this), PaddingGetter!(this), HandleWidthGetter!(this));
            DrawThemed(runtime, api, this, state, texts, ZDepth);
        }
        catch (Exception ex)
        {
            failed = true;
            api.Logger.Error("[BetterUIX] The themed slider failed; drawing it like vanilla: {0}", ex);
            base.RenderInteractiveElements(deltaTime);
        }
    }

    /// <summary>
    /// Draws a vanilla slider the themed way at depth <paramref name="z"/> (value bubble in the popup band above it): track, alarm wash,
    /// fill, thumb (drag emphasis and halo while held or hovered), the value bubble while hovered or dragged and the resting text. Shared
    /// by this element and the global restyle of plain vanilla sliders (TODO-0127); <paramref name="state"/> holds vanilla's private
    /// fields, <paramref name="texts"/> the per-slider text textures. Hit testing stays vanilla's (the track spans exactly vanilla's mouse
    /// range).
    /// </summary>
    public static void DrawThemed(UixRuntime runtime, ICoreClientAPI capi, GuiElementSlider slider, in UixVanillaSliderState state,
        UixSliderTexts texts, float z)
        => Draw(runtime, capi, slider, state, texts, z, tall: false);

    /// <summary>
    /// Like <see cref="DrawThemed"/> with a bar as high as the element (<see cref="UixTallSliderLayout"/>) and the resting value on it, or
    /// beside the thumb where it does not fit: for vanilla sliders that show their value in the bar.
    /// </summary>
    public static void DrawThemedTall(UixRuntime runtime, ICoreClientAPI capi, GuiElementSlider slider, in UixVanillaSliderState state,
        UixSliderTexts texts, float z)
        => Draw(runtime, capi, slider, state, texts, z, tall: true);

    private static UixSliderControlGeometry TallGeometry(UixRect bounds, int value, int min, int max, float unit)
    {
        UixTallSliderGeometry g = UixTallSliderLayout.Compute(bounds.Width, bounds.Height, value, min, max, unit);
        UixRect At(UixRect r) => new(bounds.X + r.X, bounds.Y + r.Y, r.Width, r.Height);
        UixRect thumb = At(g.Thumb);
        return new UixSliderControlGeometry(At(g.Track), At(g.Fill), thumb, thumb.CenterX, UixVanillaControlLayout.SliderFraction(value, min, max));
    }

    private static void Draw(UixRuntime runtime, ICoreClientAPI capi, GuiElementSlider slider, in UixVanillaSliderState state,
        UixSliderTexts texts, float z, bool tall)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(capi);
        ArgumentNullException.ThrowIfNull(slider);
        ArgumentNullException.ThrowIfNull(texts);
        UixTheme theme = runtime.Theme;
        float gs = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float unit = (float)(gs * slider.Scale);
        CairoFont font = texts.EnsureFont(theme, slider.Scale, gs);
        int value = state.Value;
        int min = state.Min;
        int max = state.Max;
        bool enabled = slider.Enabled;
        ElementBounds b = slider.Bounds;
        var bounds = new UixRect((float)b.renderX, (float)b.renderY, (float)b.InnerWidth, (float)b.InnerHeight);
        UixSliderControlGeometry g = tall ? TallGeometry(bounds, value, min, max, unit) : UixVanillaControlLayout.Slider(bounds, (float)state.Padding, (float)state.HandleWidth, value, min, max,
            UixVanillaControlLayout.SliderTrackHeight * unit, UixVanillaControlLayout.SliderThumbSize * unit);
        UixInteractionState interaction = enabled ? UixInteractionState.Normal : UixInteractionState.Disabled;

        UixVisual track = UixStyleRegistry.Resolve(UixVanillaControlStyles.SliderTrackClass, theme).Resolve(interaction);
        if (tall)
        {
            track = track with { Radius = theme.Radii.Sm }; // the slim bar of the class is a pill
        }
        runtime.Shapes.Draw(track.ToShapeStyle(g.Track, theme, gs), z);
        int alarm = state.Alarm;
        if (alarm > min && alarm < max)
        {
            // Vanilla's alarm range: from the alarm value to the end of the track.
            float from = g.Track.X + g.Track.Width * UixVanillaControlLayout.SliderFraction(alarm, min, max);
            var wash = new UixRect(from, g.Track.Y, g.Track.Right - from, g.Track.Height);
            UixVisual alarmVisual = UixStyleRegistry.Resolve(UixVanillaControlStyles.SliderAlarmClass, theme).Resolve(interaction);
            runtime.Shapes.Draw(alarmVisual.ToShapeStyle(wash, theme, gs), z);
        }
        if (g.Fill.Width > 0.5f)
        {
            UixVisual fill = UixStyleRegistry.Resolve(UixVanillaControlStyles.SliderFillClass, theme).Resolve(interaction);
            if (tall)
            {
                fill = fill with { Radius = theme.Radii.Sm };
            }
            runtime.Shapes.Draw(fill.ToShapeStyle(g.Fill, theme, gs), z);
        }
        bool down = state.Down;
        bool over = state.Over;
        UixVisual thumb = UixStyleRegistry.Resolve(UixFormStyles.SliderClass, theme).Resolve(interaction);
        // ST-01: pressed / dragged = the library slider's drag emphasis (thumb grown SliderDragScale about its centre, the halo around
        // it), so the press differs from hover (halo only). Static while held (vanilla's state, not animated), so snapped. Hit-testing
        // is vanilla's own and never changes.
        UixRect thumbRect = enabled && down
            ? UixPixel.Snap(UixPopupLayout.ScaleAbout(g.Thumb, g.Thumb.CenterX, g.Thumb.CenterY, UixFormMetrics.SliderDragScale))
            : g.Thumb;
        if (enabled && (down || over))
        {
            UixRect halo = UixPixel.Snap(thumbRect).Inflate(UixPixel.RoundHalfUp(UixFormMetrics.SliderHaloWidth * unit));
            runtime.Shapes.Draw(UixShapeStyle.Solid(halo, UixFormStyles.SliderHalo(theme.Colors), halo.Width / 2f), z);
            thumb = thumb with { Elevation = Math.Max(thumb.Elevation, 2f) };
        }
        runtime.Shapes.Draw(thumb.ToShapeStyle(thumbRect, theme, gs), z);

        if (down || over)
        {
            DrawBubble(runtime, capi, slider, theme, g, state, texts, font, unit, z);
        }
        if (slider.ShowTextWhenResting)
        {
            if (texts.RestingFor is null || texts.RestingValue != value || !ReferenceEquals(texts.RestingUnit, state.Unit))
            {
                // Like vanilla (ComposeRestingTextElement), the text is re-read when the value or unit changes or the slider recomposes.
                string text = slider.OnSliderRestingText?.Invoke(value) ?? slider.OnSliderTooltip?.Invoke(value) ?? value + (state.Unit ?? "");
                if (!string.Equals(text, texts.RestingFor, StringComparison.Ordinal))
                {
                    texts.Resting.Generate(text, font);
                }
                texts.RestingFor = text;
                texts.RestingValue = value;
                texts.RestingUnit = state.Unit;
            }
            UixVisual v = UixStyleRegistry.Resolve(UixVanillaControlStyles.SliderValueClass, theme).Resolve(interaction);
            if (tall)
            {
                double at = UixTallSliderLayout.HandlePosition(bounds.Width, value, min, max, unit);
                bool onBar = UixTallSliderLayout.TextOnBar(at, texts.Resting.Width, unit);
                UixColor ink = onBar ? theme.Colors.OnPrimary : theme.Colors.Text;
                texts.Resting.Render(UixPixel.RoundHalfUp((float)(bounds.X + UixTallSliderLayout.TextX(at, onBar, unit))),
                    UixPixel.RoundHalfUp(bounds.CenterY - texts.Resting.Height / 2f), ink.MultiplyAlpha(v.Opacity), z + 1f);
                return;
            }
            texts.Resting.Render(UixPixel.RoundHalfUp(bounds.CenterX - texts.Resting.Width / 2f), UixPixel.RoundHalfUp(bounds.CenterY - texts.Resting.Height / 2f),
                v.TextColor.MultiplyAlpha(v.Opacity), z + 1f);
        }
    }

    private static void DrawBubble(UixRuntime runtime, ICoreClientAPI capi, GuiElementSlider slider, UixTheme theme, UixSliderControlGeometry g,
        in UixVanillaSliderState state, UixSliderTexts texts, CairoFont font, float unit, float z)
    {
        int value = state.Value;
        if (texts.BubbleFor is null || texts.BubbleValue != value || !ReferenceEquals(texts.BubbleUnit, state.Unit))
        {
            // Like vanilla (ComposeHoverTextElement), the tooltip text is re-read when the value or unit changes or the slider recomposes.
            string text = slider.OnSliderTooltip?.Invoke(value) ?? value + (state.Unit ?? "");
            if (!string.Equals(text, texts.BubbleFor, StringComparison.Ordinal))
            {
                texts.Bubble.Generate(text, font);
            }
            texts.BubbleFor = text;
            texts.BubbleValue = value;
            texts.BubbleUnit = state.Unit;
        }
        UixTextTexture bubbleText = texts.Bubble;
        if (bubbleText.IsEmpty)
        {
            return;
        }
        UixRect bubble = UixVanillaControlLayout.SliderBubble(g.ThumbCenterX, (float)slider.Bounds.renderY, bubbleText.Width, bubbleText.Height, unit);
        UixVisual v = UixStyleRegistry.Resolve(UixVanillaControlStyles.SliderValueClass, theme).Normal;
        // Like vanilla's tooltip: above everything, and outside a clip when the slider sits in one (TooltipExceedClipBounds).
        bool leaveClip = slider.TooltipExceedClipBounds && slider.InsideClipBounds is not null;
        if (leaveClip)
        {
            capi.Render.PopScissor();
        }
        try
        {
            // LZ-01: the popup band (owner + 250; 300 for a slider at the base depth), no longer the absolute screen-tooltip 300.
            float bubbleZ = UixZ.Popup(z);
            runtime.Shapes.Draw(v.ToShapeStyle(bubble, theme, UixPixel.SafeScale(RuntimeEnv.GUIScale)), bubbleZ);
            bubbleText.Render(UixPixel.RoundHalfUp(bubble.CenterX - bubbleText.Width / 2f), UixPixel.RoundHalfUp(bubble.CenterY - bubbleText.Height / 2f),
                v.TextColor.MultiplyAlpha(v.Opacity), bubbleZ + 1f);
        }
        finally
        {
            if (leaveClip)
            {
                capi.Render.PushScissor(slider.InsideClipBounds);
            }
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        texts.Dispose();
    }
}

/// <summary>
/// The private state of a vanilla <see cref="GuiElementSlider"/> that <see cref="UixSliderControl.DrawThemed"/> reads (vanilla's
/// <c>currentValue</c>, <c>minValue</c>, <c>maxValue</c>, <c>alarmValue</c>, <c>unit</c>, <c>mouseDownOnSlider</c>, <c>mouseOnSlider</c>,
/// <c>padding</c> and <c>handleWidth</c>; the last two are render pixels set at compose).
/// </summary>
public readonly record struct UixVanillaSliderState(int Value, int Min, int Max, int Alarm, string? Unit, bool Down, bool Over, double Padding,
    double HandleWidth);

/// <summary>
/// Per-slider text textures of <see cref="UixSliderControl.DrawThemed"/> (value bubble, resting text) and their theme font. The font
/// follows the theme, the slider's <see cref="GuiElement.Scale"/> and the GUI scale (a change drops the cached texts); the texts are
/// regenerated when the value or unit changes or after <see cref="Invalidate"/> (recompose).
/// </summary>
public sealed class UixSliderTexts : IDisposable
{
    private CairoFont? font;
    private UixTheme? fontTheme;
    private double fontScale;
    private float fontGuiScale;

    public UixSliderTexts(ICoreClientAPI capi)
    {
        Bubble = new UixTextTexture(capi);
        Resting = new UixTextTexture(capi);
    }

    internal UixTextTexture Bubble { get; }

    internal UixTextTexture Resting { get; }

    internal string? BubbleFor { get; set; }

    internal int BubbleValue { get; set; }

    internal string? BubbleUnit { get; set; }

    internal string? RestingFor { get; set; }

    internal int RestingValue { get; set; }

    internal string? RestingUnit { get; set; }

    /// <summary>Drops the font and the cached texts (the slider recomposed).</summary>
    public void Invalidate()
    {
        font = null;
        fontTheme = null;
        BubbleFor = null;
        RestingFor = null;
    }

    /// <summary>The theme font of the texts (body weight, Sm size times the slider scale), rebuilt when an input changed.</summary>
    internal CairoFont EnsureFont(UixTheme theme, double elementScale, float guiScale)
    {
        if (font is null || !ReferenceEquals(theme, fontTheme) || fontScale != elementScale || fontGuiScale != guiScale)
        {
            // Not disposed: see UixFonts.Create.
            font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm * (float)elementScale, theme.Typography.BodyWeight);
            fontTheme = theme;
            fontScale = elementScale;
            fontGuiScale = guiScale;
            BubbleFor = null;
            RestingFor = null;
        }
        return font;
    }

    public void Dispose()
    {
        Bubble.Dispose();
        Resting.Dispose();
    }
}
