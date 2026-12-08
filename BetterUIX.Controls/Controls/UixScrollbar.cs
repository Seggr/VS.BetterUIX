using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A themed vertical scrollbar that IS a vanilla <see cref="GuiElementScrollbar"/>: same input handling, value
/// callback, <c>SetHeights</c> / <c>CurrentYPosition</c> API and <c>GetScrollbar(key)</c> compatibility, but drawn
/// like the <see cref="UixScrollView"/> thumb (thin pill on a faint track, widening while hovered or dragged) with
/// SDF shapes instead of the static Cairo track and the handle texture. Without a running <see cref="UixRuntime"/>
/// the vanilla drawing is used.
/// </summary>
public class UixScrollbar : GuiElementScrollbar
{
    private readonly AnimatedValue<float> hover = AnimatedValue.Float(0f);

    public UixScrollbar(ICoreClientAPI capi, Action<float> onNewScrollbarValue, ElementBounds bounds)
        : base(capi, onNewScrollbarValue, bounds)
    {
    }

    /// <summary>Whether there is anything to scroll (the handle is shorter than the track).</summary>
    public bool CanScroll => Bounds.InnerHeight > currentHandleHeight + 0.001;

    public override void ComposeElements(Context ctxStatic, ImageSurface surface)
    {
        if (UixRuntime.Current is null)
        {
            base.ComposeElements(ctxStatic, surface);
            return;
        }
        Bounds.CalcWorldBounds();
    }

    public override void RecomposeHandle()
    {
        if (UixRuntime.Current is null)
        {
            base.RecomposeHandle();
            return;
        }
        Bounds.CalcWorldBounds();
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        bool hot = mouseDownOnScrollbarHandle || Bounds.PointInside(api.Input.MouseX, api.Input.MouseY);
        float h = UpdateHover(hover, hot, runtime.Theme, deltaTime);
        DrawThemed(runtime, InnerRect(Bounds), currentHandlePosition, currentHandleHeight, h, 200f + zOffset, compact: false);
    }

    /// <summary>The inner (padding-free) render rect of scrollbar bounds, where vanilla draws its handle.</summary>
    public static UixRect InnerRect(ElementBounds bounds)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        return new UixRect((float)(bounds.renderX + bounds.absPaddingX), (float)(bounds.renderY + bounds.absPaddingY),
            (float)bounds.InnerWidth, (float)bounds.InnerHeight);
    }

    /// <summary>Advances a scrollbar hover animation toward <paramref name="hot"/> (motion-fast) and returns its value 0..1.</summary>
    public static float UpdateHover(AnimatedValue<float> hover, bool hot, UixTheme theme, float deltaTime)
    {
        ArgumentNullException.ThrowIfNull(hover);
        ArgumentNullException.ThrowIfNull(theme);
        UixMotion motion = theme.Motion;
        hover.AnimateTo(hot ? 1f : 0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        hover.Update(deltaTime);
        return Math.Clamp(hover.Value, 0f, 1f);
    }

    /// <summary>
    /// Draws a themed scrollbar (faint pill track + pill thumb, <see cref="UixLegacyScrollbarLayout"/> geometry, colours from the
    /// <c>scrollbar.track</c> / <c>scrollbar.thumb</c> style classes of <see cref="UixScrollbarStyles"/>) with SDF shapes at depth <paramref name="z"/>; honours the active GL scissor.
    /// Shared by this element and the global restyle of vanilla scrollbars (<paramref name="compact"/> = the thinner
    /// <c>GuiElementCompactScrollbar</c> thumb). <paramref name="inner"/> is the inner render rect, the handle values are
    /// vanilla's (render pixels below the inner top).
    /// </summary>
    public static void DrawThemed(UixRuntime runtime, UixRect inner, float handlePosition, float handleHeight, float hover, float z,
        bool compact)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        UixTheme theme = runtime.Theme;
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, handlePosition, handleHeight, hover, compact, UixPixel.SafeScale(RuntimeEnv.GUIScale));
        if (g.Width <= 0f)
        {
            return;
        }
        float radius = g.Width * 0.5f;
        runtime.Shapes.Draw(UixShapeStyle.Solid(g.Track, UixScrollbarStyles.TrackColor(theme, hover), radius), z);
        if (g.CanScroll && g.Thumb.Height > 0f)
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(g.Thumb, UixScrollbarStyles.ThumbColor(theme, hover), radius), z);
        }
    }
}
