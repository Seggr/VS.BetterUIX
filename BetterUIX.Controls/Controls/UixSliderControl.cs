using System;
using System.Linq.Expressions;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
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
/// drawing error, vanilla draws.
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

    private readonly UixTextTexture bubbleText;
    private readonly UixTextTexture restingText;
    private string? bubbleFor;
    private string? restingFor;
    private CairoFont? font;
    private bool themed;
    private bool failed;

    public UixSliderControl(ICoreClientAPI capi, ActionConsumable<int>? onNewSliderValue, ElementBounds bounds)
        : base(capi, onNewSliderValue!, bounds)
    {
        bubbleText = new UixTextTexture(capi);
        restingText = new UixTextTexture(capi);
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
        UixTheme theme = UixRuntime.Current!.Theme;
        font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm * (float)Scale, theme.Typography.BodyWeight);
        bubbleFor = null;
        restingFor = null;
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
            RenderThemed(runtime);
        }
        catch (Exception ex)
        {
            failed = true;
            api.Logger.Error("[BetterUIX] The themed slider failed; drawing it like vanilla: {0}", ex);
            base.RenderInteractiveElements(deltaTime);
        }
    }

    private void RenderThemed(UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float gs = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float unit = (float)(gs * Scale);
        int value = GetValue();
        int min = MinGetter!(this);
        int max = MaxGetter!(this);
        var bounds = new UixRect((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.InnerWidth, (float)Bounds.InnerHeight);
        UixSliderControlGeometry g = UixVanillaControlLayout.Slider(bounds, (float)PaddingGetter!(this), (float)HandleWidthGetter!(this), value, min, max,
            UixVanillaControlLayout.SliderTrackHeight * unit, UixVanillaControlLayout.SliderThumbSize * unit);
        UixInteractionState state = enabled ? UixInteractionState.Normal : UixInteractionState.Disabled;

        UixVisual track = UixStyleRegistry.Resolve(UixVanillaControlStyles.SliderTrackClass, theme).Resolve(state);
        runtime.Shapes.Draw(track.ToShapeStyle(g.Track, theme, gs), ZDepth);
        int alarm = AlarmGetter!(this);
        if (alarm > min && alarm < max)
        {
            // Vanilla's alarm range: from the alarm value to the end of the track.
            float from = g.Track.X + g.Track.Width * UixVanillaControlLayout.SliderFraction(alarm, min, max);
            var wash = new UixRect(from, g.Track.Y, g.Track.Right - from, g.Track.Height);
            UixVisual alarmVisual = UixStyleRegistry.Resolve(UixVanillaControlStyles.SliderAlarmClass, theme).Resolve(state);
            runtime.Shapes.Draw(alarmVisual.ToShapeStyle(wash, theme, gs), ZDepth);
        }
        if (g.Fill.Width > 0.5f)
        {
            UixVisual fill = UixStyleRegistry.Resolve(UixVanillaControlStyles.SliderFillClass, theme).Resolve(state);
            runtime.Shapes.Draw(fill.ToShapeStyle(g.Fill, theme, gs), ZDepth);
        }
        bool down = DownGetter!(this);
        bool over = OverGetter!(this);
        UixVisual thumb = UixStyleRegistry.Resolve(UixFormStyles.SliderClass, theme).Resolve(state);
        // ST-01: pressed / dragged = the library slider's drag emphasis (thumb grown SliderDragScale about its centre, the halo around
        // it), so the press differs from hover (halo only). Static while held (vanilla's state, not animated), so snapped. Hit-testing
        // is vanilla's own and never changes.
        UixRect thumbRect = enabled && down
            ? UixPixel.Snap(UixPopupLayout.ScaleAbout(g.Thumb, g.Thumb.CenterX, g.Thumb.CenterY, UixFormMetrics.SliderDragScale))
            : g.Thumb;
        if (enabled && (down || over))
        {
            UixRect halo = UixPixel.Snap(thumbRect).Inflate(UixPixel.RoundHalfUp(UixFormMetrics.SliderHaloWidth * unit));
            runtime.Shapes.Draw(UixShapeStyle.Solid(halo, UixFormStyles.SliderHalo(theme.Colors), halo.Width / 2f), ZDepth);
            thumb = thumb with { Elevation = Math.Max(thumb.Elevation, 2f) };
        }
        runtime.Shapes.Draw(thumb.ToShapeStyle(thumbRect, theme, gs), ZDepth);

        if (down || over)
        {
            DrawBubble(runtime, theme, g, value, unit);
        }
        if (ShowTextWhenResting)
        {
            string text = OnSliderRestingText?.Invoke(value) ?? OnSliderTooltip?.Invoke(value) ?? value + (UnitGetter!(this) ?? "");
            if (!string.Equals(text, restingFor, StringComparison.Ordinal))
            {
                restingText.Generate(text, font!);
                restingFor = text;
            }
            UixVisual v = UixStyleRegistry.Resolve(UixVanillaControlStyles.SliderValueClass, theme).Resolve(state);
            restingText.Render(UixPixel.RoundHalfUp(bounds.CenterX - restingText.Width / 2f), UixPixel.RoundHalfUp(bounds.CenterY - restingText.Height / 2f),
                v.TextColor.MultiplyAlpha(v.Opacity), ZDepth + 1f);
        }
    }

    private void DrawBubble(UixRuntime runtime, UixTheme theme, UixSliderControlGeometry g, int value, float unit)
    {
        string text = OnSliderTooltip?.Invoke(value) ?? value + (UnitGetter!(this) ?? "");
        if (!string.Equals(text, bubbleFor, StringComparison.Ordinal))
        {
            bubbleText.Generate(text, font!);
            bubbleFor = text;
        }
        if (bubbleText.IsEmpty)
        {
            return;
        }
        UixRect bubble = UixVanillaControlLayout.SliderBubble(g.ThumbCenterX, (float)Bounds.renderY, bubbleText.Width, bubbleText.Height, unit);
        UixVisual v = UixStyleRegistry.Resolve(UixVanillaControlStyles.SliderValueClass, theme).Normal;
        // Like vanilla's tooltip: above everything, and outside a clip when the slider sits in one (TooltipExceedClipBounds).
        bool leaveClip = TooltipExceedClipBounds && InsideClipBounds is not null;
        if (leaveClip)
        {
            api.Render.PopScissor();
        }
        try
        {
            // LZ-01: the popup band (owner + 250; 300 for a slider at the base depth), no longer the absolute screen-tooltip 300.
            float bubbleZ = UixZ.Popup(ZDepth);
            runtime.Shapes.Draw(v.ToShapeStyle(bubble, theme, UixPixel.SafeScale(RuntimeEnv.GUIScale)), bubbleZ);
            bubbleText.Render(UixPixel.RoundHalfUp(bubble.CenterX - bubbleText.Width / 2f), UixPixel.RoundHalfUp(bubble.CenterY - bubbleText.Height / 2f),
                v.TextColor.MultiplyAlpha(v.Opacity), bubbleZ + 1f);
        }
        finally
        {
            if (leaveClip)
            {
                api.Render.PushScissor(InsideClipBounds);
            }
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        bubbleText.Dispose();
        restingText.Dispose();
    }
}
