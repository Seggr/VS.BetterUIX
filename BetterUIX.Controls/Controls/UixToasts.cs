using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Toast notifications (playground <c>toast()</c>): <see cref="Show"/> stacks a toast at the bottom-right of
/// the screen (max 4; the oldest leaves when a fifth arrives), tone icon, heading-weight title, muted sm
/// body, a ghost close button and a 2px timer line. Toasts auto-dismiss after their life time (5 s), the
/// timer pauses while the pointer is over a toast, they enter with motion-slow + emphasized easing (rise
/// 16px, fade, scale 0.97 to 1) and leave with motion-normal (fade, slide right). The rest of the stack
/// slides into place (the playground jumps).
/// <para>
/// Drawn by one HUD dialog per client session, created on first use; call <see cref="Reset"/> when the
/// session ends. State lives in a pure <see cref="UixToastStack"/>.
/// </para>
/// </summary>
public static class UixToasts
{
    private static UixToastHost? host;

    /// <summary>Shows a toast and returns its id (for <see cref="Dismiss"/>). <paramref name="lifeSeconds"/> 0 or less = until dismissed.</summary>
    public static int Show(ICoreClientAPI capi, UixFeedbackTone tone, string title, string? body = null,
        float lifeSeconds = UixToastStack.DefaultLifeSeconds)
        => Show(capi, tone, title, body, lifeSeconds, null, null);

    /// <summary>
    /// Shows a toast with an optional <paramref name="icon"/> (null = the tone icon) and <paramref name="onClick"/> (called when
    /// the body is clicked; the toast then leaves). Returns its id. Main thread only.
    /// </summary>
    public static int Show(ICoreClientAPI capi, UixFeedbackTone tone, string title, string? body, float lifeSeconds, UixIcon? icon,
        Action? onClick)
    {
        ArgumentNullException.ThrowIfNull(capi);
        if (host is null || !ReferenceEquals(host.Api, capi))
        {
            host?.Shutdown();
            host = new UixToastHost(capi);
        }
        return host.Add(tone, title, body, lifeSeconds, icon, onClick);
    }

    /// <summary>Replaces the content of live toast <paramref name="id"/> in place (timer restarts). False when it is gone or leaving.</summary>
    public static bool Update(int id, UixFeedbackTone tone, string title, string? body, float lifeSeconds, UixIcon? icon = null,
        Action? onClick = null)
        => host?.Stack.Replace(id, tone, title, body, lifeSeconds, icon, onClick) ?? false;

    /// <summary>Whether toast <paramref name="id"/> is on screen and not leaving.</summary>
    public static bool IsLive(int id) => host?.Stack.IsLive(id) ?? false;

    /// <summary>Starts the leave animation of toast <paramref name="id"/>.</summary>
    public static bool Dismiss(int id) => host?.Stack.Dismiss(id) ?? false;

    /// <summary>Starts the leave animation of every toast.</summary>
    public static void DismissAll() => host?.Stack.DismissAll();

    /// <summary>Number of toasts on screen (leaving ones included).</summary>
    public static int Count => host?.Stack.Entries.Count ?? 0;

    /// <summary>Closes the host and frees its textures (session end).</summary>
    public static void Reset()
    {
        host?.Shutdown();
        host = null;
    }
}

/// <summary>Pure geometry of one toast (unscaled): padding 12 12 12 16, icon column 18 + gap 12, close button 28.</summary>
public static class UixToastMetrics
{
    public const float PaddingY = 12f;
    public const float PaddingLeft = 16f;
    public const float PaddingRight = 12f;
    public const float ColumnGap = 12f;
    public const float RowGap = 2f;
    public const float CloseSize = 28f;
    public const float CloseOffset = 4f;
    public const float StackGap = 8f;
    public const float ScreenMargin = 20f;

    /// <summary>The icon sits this far below the top padding (CSS <c>.uix-toast &gt; .uix-icon { margin-top: 2px }</c>).</summary>
    public const float IconOffsetY = 2f;

    /// <summary>x of the text column.</summary>
    public static float TextLeft => PaddingLeft + UixFeedbackStyles.ToastIconSize + ColumnGap;

    /// <summary>Width of the text column of a toast of <paramref name="width"/>.</summary>
    public static float TextWidth(float width) => Math.Max(0f, width - TextLeft - PaddingRight - ColumnGap - (CloseSize - CloseOffset));

    /// <summary>Toast height for the measured title and body heights.</summary>
    public static float Height(float titleHeight, float bodyHeight)
        => 2f * PaddingY + Math.Max(UixFeedbackStyles.ToastIconSize, titleHeight + (bodyHeight > 0f ? RowGap + bodyHeight : 0f));
}

/// <summary>The HUD dialog drawing the toast stack. Internal: use <see cref="UixToasts"/>.</summary>
internal sealed class UixToastHost : GuiDialog
{
    private readonly Dictionary<int, ToastView> views = new();
    private readonly List<int> stale = new();
    private int hoveredId = -1;
    private bool hoveredClose;

    public UixToastHost(ICoreClientAPI capi)
        : base(capi)
    {
        Stack = new UixToastStack();
    }

    public ICoreClientAPI Api => capi;

    public UixToastStack Stack { get; }

    public override string? ToggleKeyCombinationCode => null;

    public override EnumDialogType DialogType => EnumDialogType.HUD;

    public override bool Focusable => false;

    public override bool PrefersUngrabbedMouse => false;

    public int Add(UixFeedbackTone tone, string title, string? body, float lifeSeconds, UixIcon? icon = null, Action? onClick = null)
    {
        int id = Stack.Add(tone, title, body, lifeSeconds, icon, onClick);
        if (!IsOpened())
        {
            TryOpen(false);
        }
        return id;
    }

    /// <summary>HUD toasts never close on Escape.</summary>
    public override bool OnEscapePressed() => false;

    /// <summary>Only while the pointer is over a toast (so clicks elsewhere pass through).</summary>
    public override bool ShouldReceiveMouseEvents() => IsOpened() && hoveredId >= 0;

    public override void OnMouseDown(MouseEvent args)
    {
        if (hoveredId < 0)
        {
            return;
        }
        if (args.Button == EnumMouseButton.Left && hoveredClose)
        {
            capi.Gui.PlaySound("menubutton_press");
            Stack.Dismiss(hoveredId);
        }
        else if (args.Button == EnumMouseButton.Left && Stack.Find(hoveredId) is { OnClick: { } onClick })
        {
            capi.Gui.PlaySound("menubutton_press");
            Stack.Dismiss(hoveredId);
            try
            {
                onClick();
            }
            catch (Exception ex)
            {
                // A click handler (possibly another mod's, via the modder API) must never break the HUD.
                capi.Logger.Error("[BetterUIX] Toast click handler failed: {0}", ex);
            }
        }
        args.Handled = true;
    }

    public override void OnMouseUp(MouseEvent args)
    {
        if (hoveredId >= 0)
        {
            args.Handled = true;
        }
    }

    public override void OnRenderGUI(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        UixMotion motion = theme.Motion;
        Stack.LeaveSeconds = motion.Seconds(UixDuration.Normal);
        Stack.Advance(deltaTime, hoveredId);
        SyncViews(theme);
        IReadOnlyList<UixToastEntry> entries = Stack.Entries;
        if (entries.Count == 0)
        {
            // Stay open (closing here would modify the GUI manager's dialog list while it renders).
            hoveredId = -1;
            return;
        }

        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float screenW = capi.Render.FrameWidth;
        float screenH = capi.Render.FrameHeight;
        float margin = UixToastMetrics.ScreenMargin * scale;
        var heights = new float[entries.Count];
        for (int i = 0; i < entries.Count; i++)
        {
            heights[i] = views[entries[i].Id].Height;
        }
        float[] bottoms = UixToastLayout.BottomOffsets(heights, UixToastMetrics.StackGap);
        float width = Math.Min(UixFeedbackStyles.ToastWidth, screenW / scale - 2f * UixToastMetrics.ScreenMargin);

        int mx = capi.Input.MouseX;
        int my = capi.Input.MouseY;
        int nextHover = -1;
        bool nextHoverClose = false;
        Func<float, float> emphasized = UixEasing.Resolve(motion.EasingEmphasized);
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        float slow = Math.Max(0.001f, motion.Seconds(UixDuration.Slow));
        float leave = Math.Max(0.001f, Stack.LeaveSeconds);

        for (int i = 0; i < entries.Count; i++)
        {
            UixToastEntry e = entries[i];
            ToastView v = views[e.Id];
            float targetBottom = bottoms[i];
            if (!v.Placed)
            {
                v.Bottom.SnapTo(targetBottom);
                v.Placed = true;
            }
            v.Bottom.AnimateTo(targetBottom, motion.Seconds(UixDuration.Normal), emphasized);
            v.Bottom.Update(deltaTime);

            var rest = new UixRect(
                screenW - margin - width * scale,
                screenH - margin - (v.Bottom.Value + v.Height) * scale,
                width * scale,
                v.Height * scale);
            float opacity;
            float dx = 0f;
            float dy = 0f;
            float s = 1f;
            if (e.Phase == UixToastPhase.Leaving)
            {
                (opacity, float ox) = UixToastLayout.Leave(standard(Math.Clamp(e.LeaveElapsed / leave, 0f, 1f)), rest.Width);
                dx = ox;
            }
            else
            {
                (opacity, float oy, float sc) = UixToastLayout.Enter(emphasized(Math.Clamp(e.Age / slow, 0f, 1f)));
                dy = oy * scale;
                s = sc;
            }
            if (e.Phase == UixToastPhase.Live && mx >= rest.X && mx < rest.Right && my >= rest.Y && my < rest.Bottom)
            {
                nextHover = e.Id;
                nextHoverClose = CloseRect(rest, scale) is var cr && mx >= cr.X && mx < cr.Right && my >= cr.Y && my < cr.Bottom;
            }
            DrawToast(runtime, e, v, rest, dx, dy, s, opacity, e.Id == hoveredId && hoveredClose, deltaTime);
        }
        hoveredId = nextHover;
        hoveredClose = nextHoverClose;
    }

    private static UixRect CloseRect(UixRect toast, float scale)
    {
        float size = UixToastMetrics.CloseSize * scale;
        float right = toast.Right - (UixToastMetrics.PaddingRight - UixToastMetrics.CloseOffset) * scale;
        float top = toast.Y + (UixToastMetrics.PaddingY - UixToastMetrics.CloseOffset) * scale;
        return new UixRect(right - size, top, size, size);
    }

    private void DrawToast(UixRuntime runtime, UixToastEntry e, ToastView v, UixRect rect, float dx, float dy, float animScale,
        float opacity, bool closeHot, float deltaTime)
    {
        if (opacity <= 0.001f)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        IRenderAPI render = capi.Render;
        render.GlPushMatrix();
        try
        {
            render.GlTranslate(rect.CenterX + dx, rect.CenterY + dy, 0f);
            UixSafeApi.GlScale(render, animScale, animScale, 1f);
            render.GlTranslate(-rect.CenterX, -rect.CenterY, 0f);

            const float z = 60f;
            runtime.Shapes.Draw((UixFeedbackStyles.ResolvedToast(theme) with { Opacity = opacity }).ToShapeStyle(rect, theme, scale), z);

            float x = rect.X + UixToastMetrics.TextLeft * scale;
            float y = rect.Y + UixToastMetrics.PaddingY * scale;
            float iconSize = UixFeedbackStyles.ToastIconSize * scale;
            v.Icon.RenderCentered(rect.X + UixToastMetrics.PaddingLeft * scale + iconSize * 0.5f, y + UixToastMetrics.IconOffsetY * scale + iconSize * 0.5f,
                UixFeedbackStyles.ToneIconColor(c, e.Tone).MultiplyAlpha(opacity), z);
            v.Title.Render(x, y, c.Text.MultiplyAlpha(opacity), z);
            if (!v.Body.IsEmpty)
            {
                v.Body.Render(x, y + v.Title.Height + UixToastMetrics.RowGap * scale, c.TextMuted.MultiplyAlpha(opacity), z);
            }

            UixMotion motion = theme.Motion;
            v.CloseHover.AnimateTo(closeHot ? 1f : 0f, motion.Seconds(UixDuration.Normal), UixEasing.Resolve(motion.EasingStandard));
            v.CloseHover.Update(deltaTime);
            UixRect cr = CloseRect(rect, scale);
            // The shared close recipe (button.close, CO-01): neutral hover, muted icon at rest.
            UixStateStyles closeStyles = UixCloseButtonStyles.Resolve(theme);
            float h = v.CloseHover.Value;
            if (h > 0.001f)
            {
                runtime.Shapes.Draw(UixShapeStyle.Solid(cr, UixCloseButtonStyles.FillColor(closeStyles, h), closeStyles.Hover.Radius * scale)
                    with { Opacity = opacity }, z);
            }
            v.Close.RenderCentered(cr.CenterX, cr.CenterY, UixCloseButtonStyles.IconColor(closeStyles, h).MultiplyAlpha(opacity), z);

            if (e.LifeSeconds > 0f)
            {
                // Timer line along the bottom edge, shrinking towards the left; inset so it stays inside the rounded corners.
                UixRect box = UixPixel.Snap(rect);
                float inset = UixPixel.RoundHalfUp(theme.Radii.Lg * 0.5f * scale);
                float lineH = UixPixel.Line(UixFeedbackStyles.ToastTimerHeight, scale);
                float full = box.Width - 2f * inset;
                var line = new UixRect(box.X + inset, box.Bottom - UixPixel.Line(1f, scale) - lineH, full * e.TimerFraction, lineH);
                runtime.Shapes.Draw(UixShapeStyle.Solid(line, UixFeedbackStyles.ToneColor(c, e.Tone), lineH * 0.5f) with { Opacity = opacity }, z);
            }
        }
        finally
        {
            render.GlPopMatrix();
        }
    }

    /// <summary>Creates textures for new toasts and frees those of removed ones.</summary>
    private void SyncViews(UixTheme theme)
    {
        stale.Clear();
        foreach (int id in views.Keys)
        {
            if (Stack.Find(id) is null)
            {
                stale.Add(id);
            }
        }
        foreach (int id in stale)
        {
            views[id].Dispose();
            views.Remove(id);
        }
        foreach (UixToastEntry e in Stack.Entries)
        {
            if (!views.TryGetValue(e.Id, out ToastView? view))
            {
                views[e.Id] = new ToastView(capi, e, theme);
            }
            else if (view.Revision != e.Revision)
            {
                // Replaced in place (UixToastStack.Replace): new textures, same slot (the stack slides to the new height).
                var fresh = new ToastView(capi, e, theme);
                fresh.Bottom.SnapTo(view.Bottom.Value);
                fresh.Placed = view.Placed;
                view.Dispose();
                views[e.Id] = fresh;
            }
        }
    }

    public void Shutdown()
    {
        if (IsOpened())
        {
            TryClose();
        }
        Stack.Clear();
        foreach (ToastView v in views.Values)
        {
            v.Dispose();
        }
        views.Clear();
    }

    public override void Dispose()
    {
        Shutdown();
        base.Dispose();
    }

    /// <summary>Textures and animation state of one toast.</summary>
    private sealed class ToastView : IDisposable
    {
        public ToastView(ICoreClientAPI capi, UixToastEntry entry, UixTheme theme)
        {
            UixTypography t = theme.Typography;
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            float width = Math.Min(UixFeedbackStyles.ToastWidth, capi.Render.FrameWidth / scale - 2f * UixToastMetrics.ScreenMargin);
            int wrap = Math.Max(1, (int)Math.Floor(UixToastMetrics.TextWidth(width) * scale));
            Title = new UixTextTexture(capi);
            Body = new UixTextTexture(capi);
            Icon = new UixIconTexture(capi);
            Close = new UixIconTexture(capi);
            Title.Generate(entry.Title, UixFonts.Create(t, t.Sizes.Base, t.HeadingWeight), wrap);
            Body.Generate(entry.Body, UixFonts.Create(t, t.Sizes.Sm, t.BodyWeight), wrap);
            Icon.Generate(entry.Icon ?? UixFeedbackStyles.ToneIcon(entry.Tone), UixFeedbackStyles.ToastIconSize);
            Revision = entry.Revision;
            Close.Generate(UixIcon.Close, UixButton.IconSize(UixButtonSize.Sm, theme));
            Height = MathF.Ceiling(UixToastMetrics.Height(Title.Height / scale, Body.Height / scale));
        }

        public UixTextTexture Title { get; }

        public UixTextTexture Body { get; }

        public UixIconTexture Icon { get; }

        public UixIconTexture Close { get; }

        /// <summary>Unscaled toast height.</summary>
        public float Height { get; }

        /// <summary>The entry revision these textures were drawn for.</summary>
        public int Revision { get; }

        public AnimatedValue<float> Bottom { get; } = AnimatedValue.Float(0f);

        public AnimatedValue<float> CloseHover { get; } = AnimatedValue.Float(0f);

        public bool Placed { get; set; }

        public void Dispose()
        {
            Title.Dispose();
            Body.Dispose();
            Icon.Dispose();
            Close.Dispose();
        }
    }
}
