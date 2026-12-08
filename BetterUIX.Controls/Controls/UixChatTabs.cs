using System;
using System.Linq.Expressions;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The chat's group tabs (gap G5) that ARE a vanilla <see cref="GuiElementHorizontalTabs"/>: <c>GetHorizontalTabs("tabs")</c> (a hard cast),
/// <see cref="GuiElementHorizontalTabs.TabHasAlarm"/>, <see cref="GuiElementHorizontalTabs.SetValue"/>, <c>activeElement</c>, <c>tabs</c>,
/// keyboard / wheel / click handling, scrolling and the arrow buttons stay vanilla's (vanilla's compose still runs and fills its private
/// widths and offsets, with the themed font and <see cref="UixChatLayout.TabPadding"/> / <see cref="UixChatLayout.TabSpacing"/>). Only the
/// drawing changes: each tab is a <see cref="UixChatStyles.TabClass"/> / <see cref="UixChatStyles.TabActiveClass"/> shape with a themed label,
/// and a tab whose <see cref="GuiElementHorizontalTabs.TabHasAlarm"/> is set shows the <see cref="UixChatStyles.UnreadClass"/> dot, read live
/// every frame. Everything follows <see cref="AlphaSource"/> (the chat composer's fade, gap G7). Without a running <see cref="UixRuntime"/>
/// or when vanilla's private fields are missing, vanilla draws.
/// </summary>
public class UixChatTabs : GuiElementHorizontalTabs
{
    private static readonly Func<GuiElementHorizontalTabs, int[]?>? WidthsGetter = FieldGetter<int[]?>("tabWidths");
    private static readonly Func<GuiElementHorizontalTabs, double>? ScrollGetter = FieldGetter<double>("currentScrollOffset");

    private UixTextTexture[] labels = Array.Empty<UixTextTexture>();
    private UixTextTexture? leftArrow;
    private UixTextTexture? rightArrow;
    private float[] widthBuffer = Array.Empty<float>();
    private bool themed;

    /// <param name="capi">The client API.</param>
    /// <param name="tabs">The tabs (vanilla: one per own player group, <c>DataInt</c> = group id).</param>
    /// <param name="bounds">The strip bounds.</param>
    /// <param name="onTabClicked">Vanilla's handler (receives the tab's <c>DataInt</c>).</param>
    /// <param name="font">The label font (white: labels are tinted per state); also measures the tab widths.</param>
    public UixChatTabs(ICoreClientAPI capi, GuiTab[] tabs, ElementBounds bounds, Action<int> onTabClicked, CairoFont font)
        : base(capi, tabs, font, font, bounds, onTabClicked)
    {
        unscaledTabSpacing = UixChatLayout.TabSpacing;
        unscaledTabPadding = UixChatLayout.TabPadding;
    }

    /// <summary>The fade factor (0..1) applied to every shape and label (the chat composer's alpha); null = opaque.</summary>
    public Func<float>? AlphaSource { get; set; }

    /// <summary>Ortho depth of the themed drawing.</summary>
    public float ZDepth { get; set; } = 50f;

    /// <summary>True when the themed drawing is in use (runtime present at compose and vanilla's private fields found).</summary>
    public bool IsThemed => themed;

    private static Func<GuiElementHorizontalTabs, T>? FieldGetter<T>(string name)
    {
        FieldInfo? field = typeof(GuiElementHorizontalTabs).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field is null || !typeof(T).IsAssignableFrom(field.FieldType))
        {
            return null;
        }
        ParameterExpression tabs = Expression.Parameter(typeof(GuiElementHorizontalTabs), "tabs");
        Expression body = Expression.Field(tabs, field);
        if (body.Type != typeof(T))
        {
            body = Expression.Convert(body, typeof(T));
        }
        return Expression.Lambda<Func<GuiElementHorizontalTabs, T>>(body, tabs).Compile();
    }

    public override void ComposeTextElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        // Vanilla's compose measures the tabs (private widths / offsets / total width used by clicks, wheel and SetValue) and bakes its
        // textures; they are only drawn by the vanilla fallback.
        base.ComposeTextElements(ctxStatic, surfaceStatic);
        UixRuntime? runtime = UixRuntime.Current;
        themed = runtime is not null && WidthsGetter is not null && ScrollGetter is not null;
        DisposeLabels();
        if (!themed)
        {
            return;
        }
        labels = new UixTextTexture[tabs.Length];
        for (int i = 0; i < tabs.Length; i++)
        {
            labels[i] = new UixTextTexture(api);
            labels[i].Generate(tabs[i].Name ?? "", Font);
        }
        leftArrow = new UixTextTexture(api);
        leftArrow.Generate("‹", Font);
        rightArrow = new UixTextTexture(api);
        rightArrow.Generate("›", Font);
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        int[]? widths = themed ? WidthsGetter!(this) : null;
        if (runtime is null || widths is null || widths.Length < tabs.Length || labels.Length < tabs.Length)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        try
        {
            RenderThemed(runtime, widths);
        }
        catch (Exception ex)
        {
            // Draw vanilla from now on (log once); clicks, wheel and alarms never depended on the themed drawing.
            themed = false;
            api.Logger.Error("[BetterUIX] The themed chat tabs failed; drawing them like vanilla: {0}", ex);
            base.RenderInteractiveElements(deltaTime);
        }
    }

    private void RenderThemed(UixRuntime runtime, int[] widths)
    {
        UixTheme theme = runtime.Theme;
        float alpha = AlphaSource is { } source ? Math.Clamp(source(), 0f, 1f) : 1f;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        int count = tabs.Length;
        if (widthBuffer.Length != count)
        {
            widthBuffer = new float[count];
        }
        for (int i = 0; i < count; i++)
        {
            widthBuffer[i] = widths[i];
        }
        float spacing = (float)scaled(unscaledTabSpacing);
        float scroll = (float)ScrollGetter!(this);
        float innerWidth = (float)Bounds.InnerWidth;
        float innerHeight = (float)Bounds.InnerHeight;
        int hovered = UixChatLayout.HitTab(widthBuffer, spacing, scroll, innerWidth, innerHeight,
            api.Input.MouseX - (int)Bounds.absX, api.Input.MouseY - (int)Bounds.absY);

        UixStateStyles tabStyles = UixStyleRegistry.Resolve(UixChatStyles.TabClass, theme);
        UixStateStyles activeStyles = UixStyleRegistry.Resolve(UixChatStyles.TabActiveClass, theme);
        UixVisual dot = UixChatStyles.Fade(UixStyleRegistry.Resolve(UixChatStyles.UnreadClass, theme).Normal, alpha);
        bool[] alarms = TabHasAlarm ?? Array.Empty<bool>();

        float left = (float)Bounds.renderX;
        float top = (float)Bounds.renderY;
        api.Render.PushScissor(Bounds, stacking: true);
        try
        {
            for (int i = 0; i < count; i++)
            {
                float x = left + UixChatLayout.TabX(widthBuffer, i, spacing, scroll);
                var rect = new UixRect(UixPixel.RoundHalfUp(x), top, widthBuffer[i], innerHeight);
                if (rect.Right < left || rect.X > left + innerWidth)
                {
                    continue;
                }
                UixStateStyles styles = i == activeElement ? activeStyles : tabStyles;
                UixInteractionState state = !enabled ? UixInteractionState.Disabled
                    : i == hovered ? UixInteractionState.Hover : UixInteractionState.Normal;
                UixVisual v = UixChatStyles.Fade(styles.Resolve(state), alpha);
                runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, scale), ZDepth);
                UixTextTexture label = labels[i];
                if (!label.IsEmpty)
                {
                    float lx = UixPixel.RoundHalfUp(rect.X + (rect.Width - label.Width) * 0.5f);
                    float ly = UixPixel.RoundHalfUp(rect.Y + (rect.Height - label.Height) * 0.5f);
                    label.Render(lx, ly, v.TextColor.MultiplyAlpha(v.Opacity), ZDepth);
                }
                if (i < alarms.Length && alarms[i])
                {
                    runtime.Shapes.Draw(dot.ToShapeStyle(UixChatLayout.UnreadDot(rect, scale), theme, scale), ZDepth);
                }
            }
        }
        finally
        {
            api.Render.PopScissor();
        }

        float maxScroll = UixChatLayout.TabsMaxScroll(UixChatLayout.TabsTotalWidth(widthBuffer, spacing), innerWidth, spacing);
        float arrowWidth = UixChatLayout.ArrowWidth(innerHeight);
        UixVisual arrow = UixChatStyles.Fade(tabStyles.Hover, alpha);
        if (UixChatLayout.ShowLeftArrow(scroll, spacing))
        {
            DrawArrow(runtime, theme, arrow, leftArrow, new UixRect(left, top + 1f, arrowWidth, innerHeight - 2f), scale);
        }
        if (UixChatLayout.ShowRightArrow(scroll, maxScroll, spacing))
        {
            DrawArrow(runtime, theme, arrow, rightArrow, new UixRect(left + innerWidth - arrowWidth, top + 1f, arrowWidth, innerHeight - 2f), scale);
        }
    }

    private void DrawArrow(UixRuntime runtime, UixTheme theme, UixVisual v, UixTextTexture? glyph, UixRect rect, float scale)
    {
        runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, scale), ZDepth + 1f);
        if (glyph is { IsEmpty: false })
        {
            glyph.Render(UixPixel.RoundHalfUp(rect.X + (rect.Width - glyph.Width) * 0.5f), UixPixel.RoundHalfUp(rect.Y + (rect.Height - glyph.Height) * 0.5f),
                v.TextColor.MultiplyAlpha(v.Opacity), ZDepth + 1f);
        }
    }

    private void DisposeLabels()
    {
        foreach (UixTextTexture label in labels)
        {
            label.Dispose();
        }
        labels = Array.Empty<UixTextTexture>();
        leftArrow?.Dispose();
        leftArrow = null;
        rightArrow?.Dispose();
        rightArrow = null;
    }

    public override void Dispose()
    {
        base.Dispose();
        DisposeLabels();
    }
}
