using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.LoadingScreens;

// Cairo-drawn elements of the restyled loading screens (LoadingScreensFeature). They run on the main-menu API and, for the
// singleplayer load, while a world's mods start: no UixRuntime / SDF (the menu runtime is suspended when the session starts), only
// Cairo textures drawn with Render2DTexturePremultipliedAlpha (no tint colour) and MouseX / MouseY. Every override contains its own
// exceptions: the first failure is reported once (LoadingScreensFeature.Fail switches the feature off for the session) and the element
// draws like vanilla (or nothing, for the purely decorative ones) from then on.

/// <summary>Shared Cairo helpers of the loading screen elements.</summary>
internal static class LoadingDraw
{
    public static float Scale => MainMenuUi.GuiScale;

    /// <summary>The <see cref="UixStyleRegistry"/> visual of <paramref name="className"/> for the menu theme (normal state).</summary>
    public static UixVisual Visual(string className) => UixStyleRegistry.Resolve(className, MainMenuHost.Theme).Normal;

    /// <summary>
    /// Unscaled fixed bounds for a rect in render pixels (parent: the full-window composer bounds): the loading screens' one
    /// rounded conversion (§9.4, PX-08), edges snapped to whole device px and divided by the scale.
    /// </summary>
    public static ElementBounds Fixed(UixRect rect, float scale)
        => UixFixedBounds.OfScreen(rect with { Width = Math.Max(0f, rect.Width), Height = Math.Max(0f, rect.Height) }, scale);

    /// <summary>
    /// The theme face (<see cref="MainMenuUi.Font"/>, STYLE-GUIDE §6, TY-04) at <paramref name="size"/> (unscaled) in
    /// <paramref name="color"/>; body weight unless <paramref name="weight"/> is given.
    /// </summary>
    public static CairoFont Font(float size, UixColor color, UixFontWeight? weight = null)
        => MainMenuUi.Font(size, weight ?? MainMenuUi.Theme.Typography.BodyWeight, color);

    /// <summary>Sets the font's line height multiplier so one line is <paramref name="lineHeight"/> (unscaled) high.</summary>
    public static CairoFont WithLineHeight(CairoFont font, float lineHeight)
    {
        double height = font.GetFontExtents().Height;
        if (height > 0.0 && lineHeight > 0f)
        {
            font.LineHeightMultiplier = lineHeight * Scale / height;
        }
        return font;
    }

    /// <summary>Draws <paramref name="text"/> with its baseline centred in a line box of <paramref name="lineHeight"/> at the top-left (x, y).</summary>
    public static void TextAt(Context ctx, string text, double x, double y, double lineHeight, UixColor color)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        FontExtents fe = ctx.FontExtents;
        double baseline = y + Math.Max(0.0, (lineHeight - fe.Height) / 2.0) + fe.Ascent;
        ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
        ctx.MoveTo(UixPixel.RoundHalfUp(x), UixPixel.RoundHalfUp(baseline));
        ctx.ShowText(text);
        ctx.NewPath();
    }

    /// <summary>Strokes a 24-unit outline icon (<see cref="UixIconPaths"/>) into the square at (x, y) of <paramref name="size"/> pixels.</summary>
    public static void Icon(Context ctx, UixIcon icon, double x, double y, double size, UixColor color)
    {
        IReadOnlyList<UixPathCommand>? commands = UixIconPaths.Commands(icon);
        if (commands is null || size <= 0.0)
        {
            return;
        }
        ctx.Save();
        ctx.Translate(x, y);
        ctx.Scale(size / 24.0, size / 24.0);
        ctx.LineCap = LineCap.Round;
        ctx.LineJoin = LineJoin.Round;
        ctx.LineWidth = UixIconScale.ViewBoxStroke(2.0, (float)size); // R3 stroke (TY-09)
        ctx.NewPath();
        foreach (UixPathCommand c in commands)
        {
            switch (c.Op)
            {
                case UixPathOp.MoveTo:
                    ctx.MoveTo(c.X, c.Y);
                    break;
                case UixPathOp.LineTo:
                    ctx.LineTo(c.X, c.Y);
                    break;
                case UixPathOp.CubicTo:
                    ctx.CurveTo(c.X1, c.Y1, c.X2, c.Y2, c.X, c.Y);
                    break;
                case UixPathOp.Close:
                    ctx.ClosePath();
                    break;
                case UixPathOp.Circle:
                    ctx.NewSubPath();
                    ctx.Arc(c.X, c.Y, c.X1, 0, 2 * Math.PI);
                    ctx.ClosePath();
                    break;
            }
        }
        ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
        ctx.Stroke();
        ctx.Restore();
    }

    /// <summary>A rounded rect filled with <paramref name="color"/>.</summary>
    public static void FillRounded(Context ctx, double x, double y, double w, double h, double radius, UixColor color)
    {
        if (w <= 0 || h <= 0 || color.A <= 0f)
        {
            return;
        }
        ctx.NewPath();
        UixCairo.RoundedRect(ctx, x, y, w, h, Math.Max(0, Math.Min(radius, Math.Min(w, h) / 2.0)));
        ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
        ctx.Fill();
    }

    /// <summary>Uploads <paramref name="surface"/> into <paramref name="texture"/> (created when null).</summary>
    public static void Upload(ICoreClientAPI api, ImageSurface surface, ref LoadedTexture? texture)
    {
        texture ??= new LoadedTexture(api);
        LoadedTexture t = texture;
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref t);
        texture = t;
    }

    /// <summary>Draws a baked texture at its own size (whole pixels, default depth).</summary>
    public static void Draw(ICoreClientAPI api, LoadedTexture? texture, double x, double y)
    {
        if (texture is { TextureId: not 0 })
        {
            api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, UixPixel.RoundHalfUp(x), UixPixel.RoundHalfUp(y), texture.Width, texture.Height);
        }
    }
}

/// <summary>The full-width bottom bar (static, <c>mainmenu.bar</c>: fill and top hairline). Vanilla draws the version over it.</summary>
internal sealed class LoadingBarElement : GuiElement
{
    public LoadingBarElement(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds)
    {
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        if (LoadingScreensFeature.Failed)
        {
            return;
        }
        try
        {
            UixVisual visual = LoadingDraw.Visual(UixMainMenuStyles.BarClass);
            double x = Bounds.drawX, y = Bounds.drawY, w = Bounds.OuterWidth, h = Bounds.OuterHeight;
            if (w <= 0 || h <= 0)
            {
                return;
            }
            double opacity = Math.Clamp(visual.Opacity, 0f, 1f);
            using (var gradient = new LinearGradient(x, y, x, y + h))
            {
                gradient.AddColorStop(0, new Color(visual.FillFrom.R, visual.FillFrom.G, visual.FillFrom.B, visual.FillFrom.A * opacity));
                gradient.AddColorStop(1, new Color(visual.FillTo.R, visual.FillTo.G, visual.FillTo.B, visual.FillTo.A * opacity));
                ctxStatic.NewPath();
                ctxStatic.Rectangle(x, y, w, h);
                ctxStatic.SetSource(gradient);
                ctxStatic.Fill();
            }
            if (visual.BorderWidth > 0f && visual.BorderColor.A > 0f)
            {
                double line = Math.Max(1.0, UixPixel.RoundHalfUp(visual.BorderWidth * LoadingDraw.Scale));
                ctxStatic.NewPath();
                ctxStatic.Rectangle(x, y, w, line);
                ctxStatic.SetSourceRGBA(visual.BorderColor.R, visual.BorderColor.G, visual.BorderColor.B, visual.BorderColor.A * opacity);
                ctxStatic.Fill();
            }
            ctxStatic.NewPath();
        }
        catch (Exception ex)
        {
            LoadingScreensFeature.Fail("drawing the bottom bar", ex);
        }
    }
}

/// <summary>
/// The developer log screen's static frame (<see cref="UixDevLogLayout"/>), baked into the composer's static texture once per compose:
/// the full-window backdrop (<c>loading.backdrop</c>), the log viewer window (<c>card</c>), its title bar divider (<c>divider</c>, inset
/// like the tier C title bar's) with vanilla's title line (theme sm, the card's text colour, cut with an ellipsis when too long), and the
/// log well (<c>panel</c>). The bar, the log, the scrollbar and the buttons are their own elements on top.
/// </summary>
internal sealed class LoadingDevLogFrame : GuiElement
{
    private readonly UixRect window;
    private readonly UixDevLogRects rects;
    private readonly string title;

    /// <param name="bounds">Full-window bounds (the frame paints the whole window).</param>
    /// <param name="window">The window rect in render pixels (the frame's origin).</param>
    /// <param name="rects">The screen's layout in render pixels.</param>
    /// <param name="title">Vanilla's title line.</param>
    public LoadingDevLogFrame(ICoreClientAPI capi, ElementBounds bounds, UixRect window, UixDevLogRects rects, string title)
        : base(capi, bounds)
    {
        this.window = window;
        this.rects = rects;
        this.title = title ?? "";
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        if (LoadingScreensFeature.Failed)
        {
            return;
        }
        try
        {
            UixTheme theme = MainMenuHost.Theme;
            float scale = LoadingDraw.Scale;
            // Render rect -> static surface coordinates (the composer's static texture origin).
            double ox = Bounds.drawX - Bounds.renderX;
            double oy = Bounds.drawY - Bounds.renderY;

            UixVisual backdrop = LoadingDraw.Visual(UixLoadingScreenStyles.BackdropClass);
            UixCairo.FillVisual(ctxStatic, backdrop, window.X + ox, window.Y + oy, window.Width, window.Height, scale);

            UixVisual card = LoadingDraw.Visual(UixCardStyles.DefaultClass);
            UixRect c = rects.Card;
            UixCairo.FillVisual(ctxStatic, card, c.X + ox, c.Y + oy, c.Width, c.Height, scale);

            // Title bar divider: all four edges on whole device px (R2, PX-11), inset a rounded unit from the snapped bar's sides.
            UixRect bar = UixPixel.Snap(rects.TitleBar);
            float thickness = UixPixel.Line(1f, scale);
            float inset = UixPixel.RoundHalfUp(UixDevLogLayout.TitleDividerInset * scale);
            UixColor divider = UixFeedbackStyles.DividerColor(theme);
            if (divider.A > 0f && bar.Width > 2f * inset)
            {
                ctxStatic.NewPath();
                ctxStatic.Rectangle(bar.X + inset + ox, bar.Bottom - thickness + oy, bar.Width - 2f * inset, thickness);
                ctxStatic.SetSourceRGBA(divider.R, divider.G, divider.B, divider.A);
                ctxStatic.Fill();
            }

            UixRect t = rects.Title;
            if (title.Length > 0 && t.Width > 0f)
            {
                UixColor color = card.TextColor.MultiplyAlpha(Math.Clamp(card.Opacity, 0f, 1f));
                CairoFont font = LoadingDraw.Font(theme.Typography.Sizes.Sm, color);
                font.SetupContext(ctxStatic);
                string shown = UixTextFit.Truncate(title, t.Width, text => (float)ctxStatic.TextExtents(text).XAdvance);
                LoadingDraw.TextAt(ctxStatic, shown, t.X + ox, t.Y + oy, t.Height - thickness, color);
            }

            UixVisual well = LoadingDraw.Visual(UixFeedbackStyles.PanelClass);
            UixRect w = rects.Well;
            UixCairo.FillVisual(ctxStatic, well, w.X + ox, w.Y + oy, w.Width, w.Height, scale);
            ctxStatic.NewPath();
        }
        catch (Exception ex)
        {
            LoadingScreensFeature.Fail("drawing the developer log window", ex);
        }
    }
}

/// <summary>
/// The screen's window watcher (draws nothing; these screens have no logo): every frame a window or GUI scale change asks
/// <see cref="LoadingScreensFeature"/> to rebuild the screen (on the next main-thread tick, never inside this render).
/// </summary>
internal sealed class LoadingWindowWatcher : UixPassiveElement
{
    private readonly WeakReference<GuiScreen> screen;

    public LoadingWindowWatcher(ICoreClientAPI capi, GuiScreen screen)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        this.screen = new WeakReference<GuiScreen>(screen);
    }

    public override bool Focusable => false;

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (LoadingScreensFeature.Failed)
        {
            return;
        }
        try
        {
            if (screen.TryGetTarget(out GuiScreen? owner))
            {
                LoadingScreensFeature.WatchWindow(owner);
            }
        }
        catch (Exception ex)
        {
            LoadingScreensFeature.Fail("watching the window size", ex);
        }
    }
}

/// <summary>
/// The panel (<c>loading.panel</c>, or <c>loading.panel.error</c> while <see cref="isError"/> says so), baked once per compose; the
/// error texture can carry an icon (the disconnected title's x-circle, in the error border colour) at <see cref="errorIcon"/>.
/// Passive: it is added before the log, scrollbar and rich text it frames, which must get the presses (scrollbar thumb, VTML links).
/// </summary>
internal sealed class LoadingPanelElement : UixPassiveElement
{
    private readonly Func<bool>? isError;
    private readonly UixRect? errorIcon;
    private LoadedTexture? normal;
    private LoadedTexture? error;

    /// <param name="isError">Null: always the normal look.</param>
    /// <param name="errorIcon">Icon square relative to the panel's top-left (render pixels), drawn into the error texture.</param>
    public LoadingPanelElement(ICoreClientAPI capi, ElementBounds bounds, Func<bool>? isError, UixRect? errorIcon = null)
        : base(capi, bounds)
    {
        this.isError = isError;
        this.errorIcon = errorIcon;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        DisposeTextures();
        if (LoadingScreensFeature.Failed)
        {
            return;
        }
        try
        {
            normal = Bake(UixLoadingScreenStyles.PanelClass, null);
            if (isError is not null)
            {
                error = Bake(UixLoadingScreenStyles.PanelErrorClass, errorIcon);
            }
        }
        catch (Exception ex)
        {
            LoadingScreensFeature.Fail("drawing the panel", ex);
        }
    }

    private LoadedTexture? Bake(string className, UixRect? icon)
    {
        int w = (int)UixPixel.RoundHalfUp(Bounds.OuterWidth);
        int h = (int)UixPixel.RoundHalfUp(Bounds.OuterHeight);
        if (w <= 0 || h <= 0)
        {
            return null;
        }
        UixVisual visual = LoadingDraw.Visual(className);
        LoadedTexture? texture = null;
        using (var surface = new ImageSurface(Format.Argb32, w, h))
        {
            using (var ctx = new Context(surface))
            {
                UixCairo.FillVisual(ctx, visual, 0, 0, w, h, LoadingDraw.Scale);
                if (icon is { } r)
                {
                    LoadingDraw.Icon(ctx, UixIcon.XCircle, r.X, r.Y, r.Width, visual.BorderColor);
                }
            }
            LoadingDraw.Upload(api, surface, ref texture);
        }
        return texture;
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (LoadingScreensFeature.Failed)
        {
            return;
        }
        try
        {
            LoadedTexture? texture = error is not null && isError?.Invoke() == true ? error : normal;
            LoadingDraw.Draw(api, texture, Bounds.renderX, Bounds.renderY);
        }
        catch (Exception ex)
        {
            LoadingScreensFeature.Fail("drawing the panel", ex);
        }
    }

    private void DisposeTextures()
    {
        normal?.Dispose();
        error?.Dispose();
        normal = error = null;
    }

    public override void Dispose()
    {
        base.Dispose();
        DisposeTextures();
    }
}

/// <summary>How <see cref="LoadingText"/> draws.</summary>
internal enum LoadingTextMode
{
    /// <summary>Left-aligned log lines: dimmed timestamp + [type], faint danger fill behind [Error] / [Fatal] lines.</summary>
    Log,

    /// <summary>The multiplayer message: centred lines, centred vertically, the x-circle icon above an error message.</summary>
    Message,
}

/// <summary>
/// Vanilla's <c>centertext</c> as a <see cref="GuiElementDynamicText"/> subclass, so <c>GetDynamicText("centertext")</c> still casts and
/// vanilla's <c>SetNewText</c> / <c>GetText</c> / <c>Bounds.fixedY</c> scrolling and auto height work unchanged. Only the drawing
/// differs: the text is split into lines (<see cref="UixLoadingLog.Split"/>) and baked with the <c>loading.*</c> classes whenever it
/// changed. In <see cref="LoadingTextMode.Log"/> mode it also keeps its height in step with the text (vanilla never auto-sizes the
/// "..." tail it appends once the world data is in) and moves the linked <see cref="Scrollbar"/> to the bottom like vanilla.
/// </summary>
internal sealed class LoadingText : GuiElementDynamicText
{
    /// <summary>Horizontal inset of the log lines inside the content box (room for the error fill; unscaled; <c>LOADING_SCREEN.logPaddingX</c>).</summary>
    private const float LogPadX = UixLoadingScreenLayout.LogPaddingX;

    /// <summary>Size of the error icon above an error message (unscaled; <c>LOADING_SCREEN.messageIconSize</c>).</summary>
    private const float MessageIconSize = UixLoadingScreenLayout.MessageIconSize; // icon scale (TY-09; was 26)

    private readonly LoadingTextMode mode;
    private readonly System.Func<string, bool>? isError;
    private LoadedTexture? texture;
    private string? bakedText;
    private int bakedWidth, bakedHeight;
    private bool vanilla;
    private UixColor textColor, metaColor, errorFill, iconColor;
    private float errorRadius;

    public LoadingText(ICoreClientAPI capi, string text, CairoFont font, ElementBounds bounds, LoadingTextMode mode,
        System.Func<string, bool>? isError = null)
        : base(capi, text ?? "", font, bounds)
    {
        this.mode = mode;
        this.isError = isError;
        if (mode == LoadingTextMode.Log)
        {
            RightPadding = (float)(2.0 * LogPadX * LoadingDraw.Scale);
        }
    }

    /// <summary>The log's scrollbar (log mode): moved to the bottom when the height follows the text.</summary>
    public GuiElementScrollbar? Scrollbar { get; set; }

    /// <summary>Whether the current message is an error (message mode; the panel switches to <c>loading.panel.error</c>).</summary>
    public bool IsError { get; private set; }

    public override void ComposeTextElements(Context ctx, ImageSurface surface)
    {
        base.ComposeTextElements(ctx, surface);
        if (vanilla || LoadingScreensFeature.Failed)
        {
            return;
        }
        try
        {
            textColor = LoadingDraw.Visual(mode == LoadingTextMode.Log ? UixLoadingScreenStyles.LogLineClass : UixLoadingScreenStyles.MessageClass).TextColor;
            metaColor = LoadingDraw.Visual(UixLoadingScreenStyles.LogLineMetaClass).TextColor;
            UixVisual errorLine = LoadingDraw.Visual(UixLoadingScreenStyles.LogLineErrorClass);
            errorFill = errorLine.FillFrom.MultiplyAlpha(Math.Clamp(errorLine.Opacity, 0f, 1f));
            errorRadius = errorLine.Radius * LoadingDraw.Scale;
            iconColor = LoadingDraw.Visual(UixLoadingScreenStyles.PanelErrorClass).BorderColor;
            bakedText = null;
        }
        catch (Exception ex)
        {
            GoVanilla("resolving the loading text colours", ex);
        }
    }

    /// <summary>
    /// Handles a press only when someone set <see cref="GuiElementDynamicText.OnClick"/> (vanilla never does on <c>centertext</c>).
    /// <see cref="GuiElementDynamicText"/> otherwise marks every press on the text handled, and the log's right edge touches the
    /// scrollbar (bounds tests include the edges), so that column of the scrollbar would never get the press (<see cref="UixPassiveElement"/>).
    /// </summary>
    public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
        if (OnClick is not null)
        {
            base.OnMouseDownOnElement(api, args);
        }
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (vanilla || LoadingScreensFeature.Failed)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        try
        {
            string current = text ?? "";
            if (!string.Equals(current, bakedText, StringComparison.Ordinal))
            {
                if (mode == LoadingTextMode.Log)
                {
                    SyncHeight();
                }
                else
                {
                    IsError = isError?.Invoke(current) == true;
                }
            }
            int w = (int)Bounds.InnerWidth;
            int h = (int)Bounds.InnerHeight;
            if (!string.Equals(current, bakedText, StringComparison.Ordinal) || w != bakedWidth || h != bakedHeight)
            {
                Bake(current, w, h);
            }
            LoadingDraw.Draw(api, texture, (int)Bounds.renderX, (int)Bounds.renderY);
        }
        catch (Exception ex)
        {
            GoVanilla("drawing the loading text", ex);
            base.RenderInteractiveElements(deltaTime);
        }
    }

    private void GoVanilla(string where, Exception ex)
    {
        vanilla = true;
        IsError = false;
        LoadingScreensFeature.Fail(where, ex);
    }

    /// <summary>Vanilla's auto height for the current text (also the "..." tail), the scrollbar following like vanilla's updateLogText.</summary>
    private void SyncHeight()
    {
        float scale = LoadingDraw.Scale;
        double height = (text ?? "").Length == 0 ? 0.0 : GetMultilineTextHeight() / scale;
        if (Math.Abs(Bounds.fixedHeight - height) < 0.01)
        {
            return;
        }
        Bounds.fixedHeight = height;
        Bounds.CalcWorldBounds();
        if (Scrollbar is { } bar)
        {
            bar.SetNewTotalHeight((float)(Bounds.OuterHeight / scale));
            if (!bar.mouseDownOnScrollbarHandle)
            {
                bar.ScrollToBottom();
            }
        }
    }

    private void Bake(string current, int w, int h)
    {
        bakedText = current;
        bakedWidth = w;
        bakedHeight = h;
        if (w <= 0 || h <= 0)
        {
            texture?.Dispose();
            texture = null;
            return;
        }
        using var surface = new ImageSurface(Format.Argb32, w, h);
        using (Context ctx = genContext(surface))
        {
            Font.SetupContext(ctx);
            double lineHeight = ctx.FontExtents.Height * Font.LineHeightMultiplier;
            if (mode == LoadingTextMode.Log)
            {
                DrawLog(ctx, current, w, h, lineHeight);
            }
            else
            {
                DrawMessage(ctx, current, w, h, lineHeight);
            }
        }
        LoadingDraw.Upload(api, surface, ref texture);
    }

    private void DrawLog(Context ctx, string current, int w, int h, double lineHeight)
    {
        double pad = LogPadX * LoadingDraw.Scale;
        double width = Math.Max(1.0, w - RightPadding);
        double y = 0.0;
        foreach (string raw in current.Split('\n'))
        {
            if (y >= h)
            {
                break;
            }
            UixLoadingLogLine line = UixLoadingLog.Split(raw);
            TextLine[] parts = raw.Length == 0 ? Array.Empty<TextLine>() : textUtil.Lineize(ctx, raw, width, Font.LineHeightMultiplier);
            int count = Math.Max(1, parts.Length);
            if (line.Tone == UixLoadingLogTone.Error)
            {
                double inset = UixLoadingScreenLayout.ErrorLineInset;
                LoadingDraw.FillRounded(ctx, 0.0, y + inset, w, count * lineHeight - 2.0 * inset, errorRadius, errorFill);
            }
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Text ?? "";
                double x = pad;
                if (i == 0 && line.HasMeta && part.StartsWith(line.Meta, StringComparison.Ordinal))
                {
                    LoadingDraw.TextAt(ctx, line.Meta, x, y, lineHeight, metaColor);
                    x += ctx.TextExtents(line.Meta).XAdvance;
                    part = part[line.Meta.Length..];
                }
                LoadingDraw.TextAt(ctx, part, x, y, lineHeight, textColor);
                y += lineHeight;
            }
            if (parts.Length == 0)
            {
                y += lineHeight;
            }
        }
    }

    private void DrawMessage(Context ctx, string current, int w, int h, double lineHeight)
    {
        TextLine[] lines = current.Length == 0 ? Array.Empty<TextLine>() : textUtil.Lineize(ctx, current, w, Font.LineHeightMultiplier);
        float scale = LoadingDraw.Scale;
        double icon = IsError ? MessageIconSize * scale : 0.0;
        double gap = IsError ? UixLoadingScreenLayout.MessageIconGapEm * Font.UnscaledFontsize * scale : 0.0;
        double total = lines.Length * lineHeight + icon + gap;
        double y = Math.Max(0.0, (h - total) / 2.0);
        if (IsError)
        {
            LoadingDraw.Icon(ctx, UixIcon.XCircle, (w - icon) / 2.0, y, icon, iconColor);
            y += icon + gap;
        }
        foreach (TextLine line in lines)
        {
            string t = line.Text ?? "";
            double tw = ctx.TextExtents(t).XAdvance;
            LoadingDraw.TextAt(ctx, t, (w - tw) / 2.0, y, lineHeight, textColor);
            y += lineHeight;
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        texture?.Dispose();
        texture = null;
    }
}

/// <summary>
/// The themed scrollbar (<c>scrollbar.track</c> / <c>scrollbar.thumb</c>, the <see cref="UixLegacyScrollbarLayout"/> geometry: a thin
/// pill track with the pill thumb, wider while hovered or dragged) as a <see cref="GuiElementScrollbar"/> subclass, so
/// <c>GetScrollbar("scrollbar")</c>, <c>SetHeights</c>, <c>SetNewTotalHeight</c>, <c>ScrollToBottom</c>, <c>mouseDownOnScrollbarHandle</c>
/// and the input stay vanilla's. Cairo pills baked per size and state (no runtime on these screens).
/// </summary>
internal sealed class LoadingScrollbar : GuiElementScrollbar
{
    private readonly Dictionary<(int W, int H, bool Thumb, bool Hot), LoadedTexture> pills = new();
    private UixTheme? pillTheme;
    private bool vanilla;

    public LoadingScrollbar(ICoreClientAPI capi, Action<float> onNewScrollbarValue, ElementBounds bounds)
        : base(capi, onNewScrollbarValue, bounds)
    {
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surface)
    {
        if (vanilla || LoadingScreensFeature.Failed)
        {
            base.ComposeElements(ctxStatic, surface);
            return;
        }
        Bounds.CalcWorldBounds();
        DisposePills();
    }

    public override void RecomposeHandle()
    {
        if (vanilla || LoadingScreensFeature.Failed)
        {
            base.RecomposeHandle();
            return;
        }
        Bounds.CalcWorldBounds();
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (vanilla || LoadingScreensFeature.Failed)
        {
            RenderVanilla(deltaTime);
            return;
        }
        try
        {
            UixTheme theme = MainMenuHost.Theme;
            if (!ReferenceEquals(theme, pillTheme))
            {
                DisposePills();
                pillTheme = theme;
            }
            bool hot = mouseDownOnScrollbarHandle || Bounds.PointInside(api.Input.MouseX, api.Input.MouseY);
            UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(UixScrollbar.InnerRect(Bounds), currentHandlePosition,
                currentHandleHeight, hot ? 1f : 0f, compact: false, LoadingDraw.Scale);
            if (g.Width <= 0f)
            {
                return;
            }
            LoadingDraw.Draw(api, Pill(g.Track, thumb: false, hot, theme), g.Track.X, g.Track.Y);
            if (g.CanScroll && g.Thumb.Height > 0f)
            {
                LoadingDraw.Draw(api, Pill(g.Thumb, thumb: true, hot, theme), g.Thumb.X, g.Thumb.Y);
            }
        }
        catch (Exception ex)
        {
            vanilla = true;
            LoadingScreensFeature.Fail("drawing the scrollbar", ex);
            RenderVanilla(deltaTime);
        }
    }

    private bool vanillaHandleComposed;

    /// <summary>Vanilla's handle (composed once when the themed drawing was never used for it).</summary>
    private void RenderVanilla(float deltaTime)
    {
        if (!vanillaHandleComposed)
        {
            vanillaHandleComposed = true;
            if (currentHandleHeight >= 1f && Bounds.InnerWidth >= 1.0)
            {
                base.RecomposeHandle();
            }
        }
        base.RenderInteractiveElements(deltaTime);
    }

    private LoadedTexture? Pill(UixRect rect, bool thumb, bool hot, UixTheme theme)
    {
        int w = Math.Max(1, (int)UixPixel.RoundHalfUp(rect.Width));
        int h = Math.Max(1, (int)UixPixel.RoundHalfUp(rect.Height));
        if (pills.TryGetValue((w, h, thumb, hot), out LoadedTexture? cached))
        {
            return cached;
        }
        if (pills.Count > 32)
        {
            DisposePills();
        }
        UixColor color = thumb ? UixScrollbarStyles.ThumbColor(theme, hot ? 1f : 0f) : UixScrollbarStyles.TrackColor(theme, hot ? 1f : 0f);
        LoadedTexture? texture = null;
        using (var surface = new ImageSurface(Format.Argb32, w, h))
        {
            using (var ctx = new Context(surface))
            {
                LoadingDraw.FillRounded(ctx, 0, 0, w, h, w / 2.0, color);
            }
            LoadingDraw.Upload(api, surface, ref texture);
        }
        if (texture is not null)
        {
            pills[(w, h, thumb, hot)] = texture;
        }
        return texture;
    }

    private void DisposePills()
    {
        foreach (LoadedTexture t in pills.Values)
        {
            t.Dispose();
        }
        pills.Clear();
    }

    public override void Dispose()
    {
        base.Dispose();
        DisposePills();
    }
}

/// <summary>
/// A themed text button as a <see cref="GuiElementTextButton"/> subclass (vanilla's <c>logsButton</c> / <c>cancelButton</c> keys,
/// <c>GetButton</c> castable; click, sounds and <c>Enabled</c> stay vanilla's), Cairo textures per state. Without a size: the small
/// "Open Logs folder" link of the loading screens (<c>button.ghost</c>, label <see cref="UixLoadingScreenLayout.LinkFontSize"/>, the
/// class's own radius). With a size (the developer log window's footer): the <c>button.*</c> class of the variant with the size's radius
/// and label (<see cref="UixButtonStyles.Metrics"/>, button weight), like a BetterUIX <see cref="UixButton"/>.
/// </summary>
internal sealed class LoadingButton : GuiElementTextButton
{
    /// <summary>Label font size of the sizeless link (unscaled; the playground's sm ghost button, <c>LOADING_SCREEN.linkFontSize</c>).</summary>
    private const float LinkFontSize = UixLoadingScreenLayout.LinkFontSize;

    private static readonly AccessTools.FieldRef<GuiElementTextButton, bool>? MouseDownRef = BoolField("currentlyMouseDownOnElement");

    private readonly string label;
    private readonly UixButtonVariant variant;
    private readonly UixButtonSize? size;
    private LoadedTexture? normal, hover, pressed, disabled;
    private bool vanilla;

    public LoadingButton(ICoreClientAPI capi, string text, ActionConsumable onClick, ElementBounds bounds,
        UixButtonVariant variant = UixButtonVariant.Ghost, UixButtonSize? size = null)
        : base(capi, text ?? "", CairoFont.SmallButtonText(), CairoFont.SmallButtonText(), onClick, bounds, EnumButtonStyle.Normal)
    {
        label = text ?? "";
        this.variant = variant;
        this.size = size;
    }

    private static AccessTools.FieldRef<GuiElementTextButton, bool>? BoolField(string name)
    {
        try
        {
            return AccessTools.FieldRefAccess<GuiElementTextButton, bool>(name);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>The bounds are the layout's; vanilla's text auto-size must not change them.</summary>
    public override void BeforeCalcBounds()
    {
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        if (vanilla || LoadingScreensFeature.Failed)
        {
            vanilla = true;
            base.ComposeElements(ctxStatic, surfaceStatic);
            return;
        }
        Bounds.CalcWorldBounds();
        DisposeTextures();
        try
        {
            UixTheme theme = MainMenuHost.Theme;
            UixStateStyles styles = UixStyleRegistry.Resolve(UixButtonStyles.ClassName(variant), theme);
            float fontSize = LinkFontSize;
            UixFontWeight? weight = null;
            if (size is { } sized)
            {
                styles = UixButtonStyles.WithSizeRadius(styles, sized, theme);
                fontSize = UixButtonStyles.Metrics(sized, theme).FontSize;
                weight = theme.Typography.ButtonWeight;
            }
            normal = Bake(styles.Normal, fontSize, weight);
            hover = Bake(styles.Hover, fontSize, weight);
            pressed = Bake(styles.Active, fontSize, weight);
            disabled = Bake(styles.Disabled, fontSize, weight);
        }
        catch (Exception ex)
        {
            vanilla = true;
            DisposeTextures();
            LoadingScreensFeature.Fail("drawing the " + label + " button", ex);
            base.ComposeElements(ctxStatic, surfaceStatic);
        }
    }

    private LoadedTexture? Bake(UixVisual visual, float fontSize, UixFontWeight? weight)
    {
        int w = Math.Max(1, (int)UixPixel.RoundHalfUp(Bounds.OuterWidth));
        int h = Math.Max(1, (int)UixPixel.RoundHalfUp(Bounds.OuterHeight));
        float scale = LoadingDraw.Scale;
        LoadedTexture? texture = null;
        using (var surface = new ImageSurface(Format.Argb32, w, h))
        {
            using (Context ctx = genContext(surface))
            {
                UixCairo.FillVisual(ctx, visual, 0, 0, w, h, scale);
                CairoFont font = LoadingDraw.Font(fontSize, visual.TextColor, weight);
                font.SetupContext(ctx);
                double tw = ctx.TextExtents(label).XAdvance;
                UixColor color = visual.TextColor.MultiplyAlpha(Math.Clamp(visual.Opacity, 0f, 1f));
                LoadingDraw.TextAt(ctx, label, (w - tw) / 2.0, 0.0, h, color);
            }
            LoadingDraw.Upload(api, surface, ref texture);
        }
        return texture;
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (vanilla || normal is null)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        if (!Visible)
        {
            return;
        }
        try
        {
            bool down = MouseDownRef?.Invoke(this) == true;
            bool over = Enabled && Bounds.PointInside(api.Input.MouseX, api.Input.MouseY);
            LoadedTexture? texture = !Enabled ? disabled : down && over ? pressed : over ? hover : normal;
            LoadingDraw.Draw(api, texture, Bounds.renderX, Bounds.renderY);
        }
        catch (Exception ex)
        {
            LoadingScreensFeature.Fail("drawing the " + label + " button", ex);
        }
    }

    private void DisposeTextures()
    {
        normal?.Dispose();
        hover?.Dispose();
        pressed?.Dispose();
        disabled?.Dispose();
        normal = hover = pressed = disabled = null;
    }

    public override void Dispose()
    {
        base.Dispose();
        DisposeTextures();
    }
}
