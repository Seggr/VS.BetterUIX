using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// The cinematic overlay (FEAT-0077 / FEAT-0078): ONE HUD dialog with no composers that draws, in its own <see cref="OnRenderGUI"/> and in
/// this order, the fade-through-black layer (<see cref="UixCinematicFade"/>, z <see cref="UixZ.CinematicFade"/>), the letterbox bars
/// (<see cref="UixLetterbox"/>, z <see cref="UixZ.CinematicLetterbox"/>) and the title card of a <see cref="UixTitleCardQueue"/> (z
/// <see cref="UixZ.TitleCard"/>), so title cards are always above the bars and the bars above the fade. One shared instance per session
/// (<see cref="Shared"/>), used by <see cref="CinematicTitleCardPatch"/> (cards, <see cref="EnableTitleCards"/>) and
/// <see cref="CinematicTransitionPatch"/> (fade and letterbox, <see cref="AttachDirector"/>; it advances the director, this only draws).
/// <para>
/// Never takes input or focus: not focusable, receives no keyboard or mouse events, ignores Escape (HUD), and leaves the mouse grabbed. Its
/// draw order (<see cref="OverlayDrawOrder"/>) puts it after every default-order HUD and dialog (0.1) so it is drawn above the HUD, below the
/// inventory (0.2), the escape menu (0.89) and the held-item cursor (0.9). Everything is drawn with depth writes off, so the full-screen
/// layers never hide a later dialog.
/// </para>
/// <para>
/// The death screen (<c>GuiDialogDead</c>, draw order 0.1) is drawn BEFORE this dialog, so a fade drawn here would cover it. While it is up,
/// <see cref="CinematicTransitionPatch"/> draws the fade from a prefix on the death dialog's own render, below its composers
/// (<see cref="DrawBelowDeathScreen"/>, z <see cref="UixZ.CinematicFadeUnderDialog"/>), and this dialog skips its fade for that frame; the
/// letterbox is still drawn here, above the death screen, but each bar stops short of the death card (its keep-clear rect), so every button
/// stays visible, and nothing here takes a click. Look: <see cref="UixCinematicStyles"/> / <see cref="UixTitleCardStyles"/>; motion:
/// <see cref="UixCinematicTransitionTiming"/> / <see cref="UixTitleCardTiming"/> (snapped by the theme's <c>motion.enabled</c>, states kept).
/// Each layer that throws logs once and stops drawing for the session; the other layers go on.
/// </para>
/// </summary>
internal sealed class UixCinematicOverlayHud : HudElement
{
    /// <summary>Above every default-order (0.1) HUD and dialog, below the inventory (0.2).</summary>
    public const double OverlayDrawOrder = 0.11;

    private const string Ellipsis = "…";

    private static UixCinematicOverlayHud? shared;

    // Title cards (null until EnableTitleCards).
    private UixTitleCardQueue? queue;
    private UixTitleCardTiming baseTiming = UixTitleCardTiming.Default;
    private readonly List<UixTextTexture> titleLines = new();
    private UixTextTexture? subtitle;
    private bool? motionApplied;
    private bool cardsFailed;

    // What the textures were baked for.
    private UixTitleCard? bakedCard;
    private UixTheme? bakedTheme;
    private float bakedScale;
    private int bakedWrapWidth;

    // Transitions (null until AttachDirector).
    private UixCinematicDirector? director;
    private bool transitionsFailed;
    private bool fadeDrawnBelow;
    private UixRect? keepClear;

    private UixCinematicOverlayHud(ICoreClientAPI capi)
        : base(capi)
    {
    }

    /// <summary>The session's overlay, created on first use (main thread).</summary>
    public static UixCinematicOverlayHud Shared(ICoreClientAPI capi) => shared ??= new UixCinematicOverlayHud(capi);

    /// <summary>The session's overlay, or null when no cinematic feature created it.</summary>
    public static UixCinematicOverlayHud? Current => shared;

    /// <summary>Closes and disposes the shared overlay (host disposal, after both cinematic patches reset).</summary>
    public static void ResetShared()
    {
        if (shared is null)
        {
            return;
        }
        try
        {
            shared.TryClose();
            shared.Dispose();
        }
        catch (Exception)
        {
            // The GUI may already be torn down with the session.
        }
        shared = null;
    }

    public override double DrawOrder => OverlayDrawOrder;

    public override double InputOrder => 1.0;

    public override bool Focusable => false;

    public override bool ShouldReceiveKeyboardEvents() => false;

    public override bool ShouldReceiveMouseEvents() => false;

    /// <summary>The title card queue (for diagnostics), or null without title cards.</summary>
    public UixTitleCardQueue? Queue => queue;

    /// <summary>Whether title cards can be shown (enabled and not failed).</summary>
    public bool TitleCardsActive => queue is not null && !cardsFailed;

    /// <summary>Whether the welcome card is on screen (not yet fading out) or queued: the welcome letterbox moment.</summary>
    public bool ShowsOrAwaitsWelcome => queue is not null && !cardsFailed && queue.ShowsOrAwaits(UixTitleCardKind.Welcome);

    /// <summary>Whether the welcome card has not finished (queued, or on screen in any phase): keeps the world-entry intro running.</summary>
    public bool WelcomeInProgress => queue is not null && !cardsFailed && queue.Contains(UixTitleCardKind.Welcome);

    /// <summary>Turns the title card layer on with <paramref name="timing"/> (idempotent: a second call keeps the queue).</summary>
    public void EnableTitleCards(UixTitleCardTiming timing)
    {
        baseTiming = (timing ?? UixTitleCardTiming.Default).Sanitized();
        if (queue is null)
        {
            queue = new UixTitleCardQueue(baseTiming);
            motionApplied = null;
        }
    }

    /// <summary>Gives the fade and letterbox layers their state (advanced by <see cref="CinematicTransitionPatch"/>, drawn here).</summary>
    public void AttachDirector(UixCinematicDirector cinematicDirector)
    {
        director = cinematicDirector ?? throw new ArgumentNullException(nameof(cinematicDirector));
        transitionsFailed = false;
    }

    /// <summary>Opens the overlay without focus when it is not open yet. Main thread.</summary>
    public void EnsureOpen()
    {
        if (!IsOpened())
        {
            TryOpen(withFocus: false);
        }
    }

    /// <summary>Queues <paramref name="card"/> (see <see cref="UixTitleCardQueue.Enqueue"/>) and opens the overlay without focus. Main thread.</summary>
    public bool Enqueue(UixTitleCard card)
    {
        if (queue is null || cardsFailed || !queue.Enqueue(card))
        {
            return false;
        }
        EnsureOpen();
        return true;
    }

    /// <summary>
    /// Called from the death screen's render prefix, before its composers: draws the fade layer at <see cref="UixZ.CinematicFadeUnderDialog"/>
    /// (depth writes off) so it lies under the death screen, and marks the fade as drawn for this frame (this dialog then skips its own).
    /// <paramref name="menuBounds"/> (render px) is the death card the letterbox keeps clear of this frame.
    /// </summary>
    public void DrawBelowDeathScreen(UixRect? menuBounds)
    {
        keepClear = menuBounds;
        if (director is not { FadesEnabled: true } d || transitionsFailed || UixRuntime.Current is not { } runtime)
        {
            return;
        }
        fadeDrawnBelow = true;
        if (d.Fade.IsClear)
        {
            return;
        }
        capi.Render.GLDepthMask(false);
        try
        {
            DrawFade(runtime, d.Fade.Alpha, UixZ.CinematicFadeUnderDialog);
        }
        catch (Exception ex)
        {
            FailTransitions(ex);
        }
        finally
        {
            capi.Render.GLDepthMask(true);
        }
    }

    public override void OnRenderGUI(float deltaTime)
    {
        // No composers and no base call: the HUD's -150 z translate is not needed (depth writes are off for everything drawn here).
        bool drawnBelow = fadeDrawnBelow;
        UixRect? clear = keepClear;
        fadeDrawnBelow = false;
        keepClear = null;
        AdvanceCards(deltaTime);
        if (UixRuntime.Current is not { } runtime)
        {
            return;
        }
        capi.Render.GLDepthMask(false);
        try
        {
            if (director is { } d && !transitionsFailed)
            {
                try
                {
                    if (!drawnBelow && !d.Fade.IsClear)
                    {
                        DrawFade(runtime, d.Fade.Alpha, UixZ.CinematicFade);
                    }
                    if (d.LetterboxEnabled && !d.Letterbox.IsHidden)
                    {
                        DrawLetterbox(runtime, d.Letterbox.Amount, clear);
                    }
                }
                catch (Exception ex)
                {
                    FailTransitions(ex);
                }
            }
            if (queue is not null && !cardsFailed)
            {
                try
                {
                    UixTitleCardFrame frame = queue.Frame;
                    if (!frame.IsEmpty && frame.Card is { } card)
                    {
                        DrawCard(runtime, card, frame);
                    }
                }
                catch (Exception ex)
                {
                    FailCards(ex);
                }
            }
        }
        finally
        {
            capi.Render.GLDepthMask(true);
        }
    }

    private void AdvanceCards(float deltaTime)
    {
        if (queue is null || cardsFailed)
        {
            return;
        }
        try
        {
            bool motion = UixRuntime.Current?.Theme.Motion.Enabled ?? true;
            if (motionApplied != motion)
            {
                motionApplied = motion;
                queue.Timing = baseTiming.WithMotion(motion);
            }
            queue.Advance(deltaTime);
        }
        catch (Exception ex)
        {
            FailCards(ex);
        }
    }

    private void FailCards(Exception ex)
    {
        cardsFailed = true;
        queue?.Clear();
        capi.Logger.Error("[BetterUIX] The cinematic title cards failed and are off for this session: {0}", ex);
    }

    private void FailTransitions(Exception ex)
    {
        transitionsFailed = true;
        capi.Logger.Error("[BetterUIX] The cinematic fade and letterbox failed and are off for this session: {0}", ex);
    }

    private void DrawFade(UixRuntime runtime, float alpha, float z)
    {
        UixColor color = UixCinematicStyles.FadeColor(runtime.Theme);
        float a = Math.Clamp(alpha, 0f, 1f);
        if (a <= 0f || color.A <= 0f)
        {
            return;
        }
        var frame = new UixRect(0f, 0f, capi.Render.FrameWidth, capi.Render.FrameHeight);
        runtime.Shapes.Draw(UixShapeStyle.Solid(frame, color.MultiplyAlpha(a), 0f), z);
    }

    private void DrawLetterbox(UixRuntime runtime, float amount, UixRect? clear)
    {
        UixColor color = UixCinematicStyles.LetterboxColor(runtime.Theme);
        if (color.A <= 0f)
        {
            return;
        }
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        UixLetterboxGeometry g = UixLetterboxLayout.Compute(capi.Render.FrameWidth, capi.Render.FrameHeight, amount, scale, clear);
        if (g.Top.Height > 0f)
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(g.Top, color, 0f), UixZ.CinematicLetterbox);
        }
        if (g.Bottom.Height > 0f)
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(g.Bottom, color, 0f), UixZ.CinematicLetterbox);
        }
    }

    private void DrawCard(UixRuntime runtime, UixTitleCard card, UixTitleCardFrame frame)
    {
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float frameWidth = capi.Render.FrameWidth;
        float frameHeight = capi.Render.FrameHeight;
        UixTitleCardPaint paint = UixTitleCardStyles.Paint(theme, scale, card.Kind);
        Bake(card, theme, scale, UixTitleCardLayout.MaxTextWidthPx(frameWidth, scale), paint);

        float titleWidth = 0f;
        float titleHeight = 0f;
        foreach (UixTextTexture line in titleLines)
        {
            titleWidth = Math.Max(titleWidth, line.Width);
            titleHeight += line.Height;
        }
        float subtitleHeight = subtitle is { IsEmpty: false } ? subtitle.Height : 0f;
        UixTitleCardGeometry g = UixTitleCardLayout.Compute(frameWidth, frameHeight, titleWidth, titleHeight, subtitleHeight, scale, frame.Rise);
        float alpha = Math.Clamp(frame.Alpha, 0f, 1f);
        const float z = UixZ.TitleCard;

        SdfShapeRenderer shapes = runtime.Shapes;
        // Scrim: a full-width band, strongest on its centre line, fading out above and below (the rise never moves it).
        UixColor scrim = paint.ScrimColor;
        shapes.Draw(Gradient(g.ScrimTop, scrim.WithAlpha(0f), scrim, 180f, alpha), z);
        shapes.Draw(Gradient(g.ScrimBottom, scrim, scrim.WithAlpha(0f), 180f, alpha), z);

        float y = g.TitleTop;
        foreach (UixTextTexture line in titleLines)
        {
            DrawText(line, g.CenterX, y, paint.TitleColor, paint.TitleShadowColor, paint.ShadowOffset, alpha, z);
            y += line.Height;
        }

        // The ornamental rule, fading out to both ends.
        UixColor rule = paint.RuleColor;
        shapes.Draw(Gradient(g.RuleLeft, rule.WithAlpha(0f), rule, 90f, alpha), z);
        shapes.Draw(Gradient(g.RuleRight, rule, rule.WithAlpha(0f), 90f, alpha), z);

        if (subtitle is { IsEmpty: false })
        {
            DrawText(subtitle, g.CenterX, g.SubtitleTop, paint.SubtitleColor, paint.SubtitleShadowColor, paint.ShadowOffset, alpha, z);
        }
    }

    private static UixShapeStyle Gradient(UixRect rect, UixColor from, UixColor to, float angle, float opacity) => new()
    {
        Rect = rect,
        FillFrom = from,
        FillTo = to,
        GradientAngleDegrees = angle,
        BorderColor = UixColor.Transparent,
        ShadowColor = UixColor.Transparent,
        Opacity = opacity,
    };

    private static void DrawText(UixTextTexture text, float centerX, float top, UixColor color, UixColor shadow, float shadowOffset, float alpha,
        float z)
    {
        float x = centerX - MathF.Floor(text.Width / 2f);
        if (shadowOffset > 0f)
        {
            text.Render(x, top + shadowOffset, shadow.MultiplyAlpha(alpha), z);
        }
        text.Render(x, top, color.MultiplyAlpha(alpha), z);
    }

    /// <summary>(Re)bakes the line textures when the card, theme, GUI scale or wrap width changed.</summary>
    private void Bake(UixTitleCard card, UixTheme theme, float scale, int wrapWidth, UixTitleCardPaint paint)
    {
        if (ReferenceEquals(card, bakedCard) && ReferenceEquals(theme, bakedTheme) && scale == bakedScale && wrapWidth == bakedWrapWidth)
        {
            return;
        }
        ReleaseTextures();
        CairoFont titleFont = UixFonts.Create(theme.Typography, paint.TitleSize, paint.TitleWeight);
        UixTextMeasurement m = UixTextTexture.Measure(card.Title, titleFont, wrapWidth);
        int count = Math.Min(m.Lines.Length, UixTitleCardLayout.MaxTitleLines);
        for (int i = 0; i < count; i++)
        {
            string text = m.Lines[i].Text?.Trim() ?? "";
            if (i == count - 1 && m.Lines.Length > count)
            {
                text = text.TrimEnd('.', ',', ';', ':', ' ') + Ellipsis;
            }
            var line = new UixTextTexture(capi);
            line.Generate(text, titleFont);
            titleLines.Add(line);
        }
        if (card.HasSubtitle)
        {
            CairoFont subtitleFont = UixFonts.Create(theme.Typography, paint.SubtitleSize, paint.SubtitleWeight);
            subtitle = new UixTextTexture(capi);
            subtitle.Generate(UixTitleCardText.Plain(card.Subtitle), subtitleFont, wrapWidth);
        }
        bakedCard = card;
        bakedTheme = theme;
        bakedScale = scale;
        bakedWrapWidth = wrapWidth;
    }

    private void ReleaseTextures()
    {
        foreach (UixTextTexture line in titleLines)
        {
            line.Dispose();
        }
        titleLines.Clear();
        subtitle?.Dispose();
        subtitle = null;
        bakedCard = null;
        bakedTheme = null;
    }

    public override void Dispose()
    {
        queue?.Clear();
        director = null;
        ReleaseTextures();
        base.Dispose();
    }
}
