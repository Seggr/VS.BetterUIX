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
/// The cinematic title card overlay (FEAT-0078, <see cref="UixVanillaUiConfig.CinematicTitleCards"/>): a HUD dialog with no composers that
/// draws the card of a <see cref="UixTitleCardQueue"/> (advanced by the frame delta) in its own <see cref="OnRenderGUI"/>. Never takes input
/// or focus: not focusable, receives no keyboard or mouse events, ignores Escape (HUD), and leaves the mouse grabbed. Its draw order
/// (<see cref="TitleCardDrawOrder"/>) puts it after every default-order HUD and dialog (0.1) so it is drawn above the HUD, below the
/// inventory (0.2), the escape menu (0.89) and the held-item cursor (0.9). Everything is drawn with depth writes off, so the full-width scrim
/// never hides a later dialog. Look: <see cref="UixTitleCardStyles"/>; geometry: <see cref="UixTitleCardLayout"/>; motion:
/// <see cref="UixTitleCardTiming"/> (snapped by the theme's <c>motion.enabled</c>, hold kept). Any exception logs once and stops drawing.
/// </summary>
internal sealed class UixTitleCardHud : HudElement
{
    /// <summary>Above every default-order (0.1) HUD and dialog, below the inventory (0.2).</summary>
    public const double TitleCardDrawOrder = 0.11;

    private const string Ellipsis = "…";

    private readonly UixTitleCardQueue queue;
    private readonly UixTitleCardTiming baseTiming;
    private readonly List<UixTextTexture> titleLines = new();
    private UixTextTexture? subtitle;
    private bool? motionApplied;
    private bool failed;

    // What the textures were baked for.
    private UixTitleCard? bakedCard;
    private UixTheme? bakedTheme;
    private float bakedScale;
    private int bakedWrapWidth;

    public UixTitleCardHud(ICoreClientAPI capi, UixTitleCardTiming timing)
        : base(capi)
    {
        baseTiming = (timing ?? UixTitleCardTiming.Default).Sanitized();
        queue = new UixTitleCardQueue(baseTiming);
    }

    public override double DrawOrder => TitleCardDrawOrder;

    public override double InputOrder => 1.0;

    public override bool Focusable => false;

    public override bool ShouldReceiveKeyboardEvents() => false;

    public override bool ShouldReceiveMouseEvents() => false;

    /// <summary>The queue (for diagnostics; the caller enqueues through <see cref="Enqueue"/>).</summary>
    public UixTitleCardQueue Queue => queue;

    /// <summary>Queues <paramref name="card"/> (see <see cref="UixTitleCardQueue.Enqueue"/>) and opens the overlay without focus. Main thread.</summary>
    public bool Enqueue(UixTitleCard card)
    {
        if (failed || !queue.Enqueue(card))
        {
            return false;
        }
        if (!IsOpened())
        {
            TryOpen(withFocus: false);
        }
        return true;
    }

    public override void OnRenderGUI(float deltaTime)
    {
        // No composers and no base call: the HUD's -150 z translate is not needed (depth writes are off for everything drawn here).
        if (failed)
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
            UixTitleCardFrame frame = queue.Frame;
            if (frame.IsEmpty || frame.Card is not { } card || UixRuntime.Current is not { } runtime)
            {
                return;
            }
            Draw(runtime, card, frame);
        }
        catch (Exception ex)
        {
            failed = true;
            queue.Clear();
            capi.Logger.Error("[BetterUIX] The cinematic title cards failed and are off for this session: {0}", ex);
        }
    }

    private void Draw(UixRuntime runtime, UixTitleCard card, UixTitleCardFrame frame)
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

        capi.Render.GLDepthMask(false);
        try
        {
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
        finally
        {
            capi.Render.GLDepthMask(true);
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
        queue.Clear();
        ReleaseTextures();
        base.Dispose();
    }
}
