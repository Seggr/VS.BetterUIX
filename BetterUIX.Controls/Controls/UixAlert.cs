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
/// Pure vertical layout of an alert (playground <c>.uix-alert</c> grid), unscaled pixels: padding 12 / 16,
/// an 18px icon column and a 12px column gap, title then body (2px row gap), an optional row of sm action
/// buttons (8px above), and a ghost sm close button in the top-right corner (margin -4 -8 0 0).
/// </summary>
public static class UixAlertLayout
{
    public const float PaddingY = 12f;
    public const float PaddingX = 16f;
    public const float ColumnGap = 12f;
    public const float RowGap = 2f;
    public const float ActionsGap = 8f;
    public const float CloseSize = 28f;

    /// <summary>Close button offset outwards from the top / right padding (margin -4px -8px 0 0).</summary>
    public const float CloseOffsetTop = 4f;

    public const float CloseOffsetRight = 8f;

    /// <summary>
    /// The icon sits this far below the top padding (CSS <c>.uix-alert &gt; .uix-icon { margin-top: 3px }</c>). Odd: a known deviation
    /// from the grid rule (STYLE-GUIDE 7.1); the toast's matching nudge is <see cref="UixToastMetrics.IconOffsetY"/> (2).
    /// </summary>
    public const float IconOffsetY = 3f;

    /// <summary>x of the text column from the alert's left edge.</summary>
    public static float TextLeft => PaddingX + UixFeedbackStyles.AlertIconSize + ColumnGap;

    /// <summary>Width of the text column of an alert of <paramref name="width"/>.</summary>
    public static float TextWidth(float width, bool dismissible)
        => Math.Max(0f, width - TextLeft - PaddingX - (dismissible ? ColumnGap + CloseSize - CloseOffsetRight : 0f));

    /// <summary>y of the actions row from the top (below the title and body).</summary>
    public static float ActionsTop(float titleHeight, float bodyHeight)
        => PaddingY + titleHeight + (bodyHeight > 0f ? RowGap + bodyHeight : 0f) + ActionsGap;

    /// <summary>Total height: padding, the taller of icon and text (title, body, actions), padding.</summary>
    public static float Height(float titleHeight, float bodyHeight, float actionsHeight)
    {
        float text = titleHeight + (bodyHeight > 0f ? RowGap + bodyHeight : 0f) + (actionsHeight > 0f ? ActionsGap + actionsHeight : 0f);
        return 2f * PaddingY + Math.Max(UixFeedbackStyles.AlertIconSize, text);
    }
}

/// <summary>
/// An alert / callout (playground <c>.uix-alert</c>, <c>.uix-alert--callout</c>): tone (info uses primary,
/// success, warning, danger), icon (default per tone), title (heading weight) and a muted sm body. The
/// alert box is tinted (tone 11% over the surface, 45% border); the callout variant drops the border for a
/// 3px tone accent bar on the left and a 7% wash. A dismissible alert shows a close button (click it, or
/// Enter / Space while the alert has focus) that hides the alert and its <see cref="Attached"/> elements
/// (the action buttons added by <c>AddUixAlert</c>) and raises <see cref="OnDismissed"/>.
/// Height 0 = content-driven (fixed width required). The title and each body paragraph can name their own font family
/// (<see cref="UixTextBlock"/>), for text in another language than the UI's.
/// </summary>
public class UixAlert : UixElement
{
    private readonly UixTextTexture titleText;
    private readonly UixTextTexture[] bodyTexts;
    private readonly UixIconTexture iconTexture;
    private readonly UixIconTexture closeIcon;
    private readonly AnimatedValue<float> closeHover = AnimatedValue.Float(0f);
    private readonly UixFeedbackTone tone;
    private readonly bool callout;
    private readonly bool dismissible;
    private readonly UixIcon icon;
    private readonly UixTextBlock title;
    private readonly IReadOnlyList<UixTextBlock> body;
    private readonly float actionsHeight;

    public UixAlert(ICoreClientAPI capi, ElementBounds bounds, UixFeedbackTone tone, string title, string? body = null,
        bool callout = false, bool dismissible = false, UixIcon? icon = null, float actionsHeight = 0f)
        : this(capi, bounds, tone, new UixTextBlock(title), Blocks(body), callout, dismissible, icon, actionsHeight)
    {
    }

    /// <summary>An alert whose title and body paragraphs (top to bottom) name their font families.</summary>
    public UixAlert(ICoreClientAPI capi, ElementBounds bounds, UixFeedbackTone tone, UixTextBlock title, IReadOnlyList<UixTextBlock> body,
        bool callout = false, bool dismissible = false, UixIcon? icon = null, float actionsHeight = 0f)
        : base(capi, bounds, UixFeedbackStyles.AlertClass(tone, callout))
    {
        this.tone = tone;
        this.callout = callout;
        this.dismissible = dismissible;
        this.icon = icon ?? UixFeedbackStyles.ToneIcon(tone);
        this.title = title;
        this.body = UixTextBlock.Merge(body);
        this.actionsHeight = Math.Max(0f, actionsHeight);
        titleText = new UixTextTexture(capi);
        bodyTexts = new UixTextTexture[this.body.Count];
        for (int i = 0; i < bodyTexts.Length; i++)
        {
            bodyTexts[i] = new UixTextTexture(capi);
        }
        iconTexture = new UixIconTexture(capi);
        closeIcon = new UixIconTexture(capi);
    }

    public UixFeedbackTone Tone => tone;

    /// <summary>Elements hidden and shown together with the alert (its action buttons).</summary>
    public List<UixElement> Attached { get; } = new();

    /// <summary>Raised after the user dismissed the alert.</summary>
    public Action? OnDismissed { get; set; }

    protected override bool IsClickable => dismissible;

    protected override bool TracksHover => dismissible;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    private static CairoFont TitleFont(UixTheme theme, string? family)
        => UixFonts.Create(UixLanguageFonts.WithTextFont(theme.Typography, family), theme.Typography.Sizes.Base, theme.Typography.HeadingWeight);

    private static CairoFont BodyFont(UixTheme theme, string? family)
        => UixFonts.Create(UixLanguageFonts.WithTextFont(theme.Typography, family), theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    private static UixTextBlock[] Blocks(string? body)
        => string.IsNullOrEmpty(body) ? Array.Empty<UixTextBlock>() : new[] { new UixTextBlock(body) };

    /// <summary>Unscaled title and body heights in an alert of <paramref name="width"/>. Main thread (Cairo).</summary>
    public static (float Title, float Body) MeasureTexts(double width, string? title, string? body, bool dismissible, UixTheme? theme = null)
        => MeasureTexts(width, new UixTextBlock(title ?? ""), Blocks(body), dismissible, theme);

    /// <summary>The same with every text measured in the font it is drawn in.</summary>
    public static (float Title, float Body) MeasureTexts(double width, UixTextBlock title, IReadOnlyList<UixTextBlock> body, bool dismissible,
        UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        float scale = GuiScale;
        int wrap = Math.Max(1, (int)Math.Floor(UixAlertLayout.TextWidth((float)width, dismissible) * scale));
        float t = UixTextTexture.Measure(title.Text, TitleFont(theme, title.FontFamily), wrap, title.LineBreak).Height / scale;
        int b = 0;
        foreach (UixTextBlock block in UixTextBlock.Merge(body))
        {
            b += UixTextTexture.Measure(block.Text, BodyFont(theme, block.FontFamily), wrap, block.LineBreak).Height;
        }
        return (t, b / scale);
    }

    /// <summary>Unscaled content-driven height of an alert. Main thread (Cairo).</summary>
    public static double MeasureHeight(double width, string? title, string? body, bool dismissible = false, float actionsHeight = 0f, UixTheme? theme = null)
        => MeasureHeight(width, new UixTextBlock(title ?? ""), Blocks(body), dismissible, actionsHeight, theme);

    /// <summary>The same with every text measured in the font it is drawn in.</summary>
    public static double MeasureHeight(double width, UixTextBlock title, IReadOnlyList<UixTextBlock> body, bool dismissible = false,
        float actionsHeight = 0f, UixTheme? theme = null)
    {
        (float t, float b) = MeasureTexts(width, title, body, dismissible, theme);
        return Math.Ceiling(UixAlertLayout.Height(t, b, actionsHeight));
    }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0 && Bounds.fixedWidth > 0)
        {
            Bounds.fixedHeight = MeasureHeight(Bounds.fixedWidth, title, body, dismissible, actionsHeight);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        double width = Bounds.fixedWidth > 0 ? Bounds.fixedWidth : Bounds.OuterWidth / GuiScale;
        int wrap = Math.Max(1, (int)Math.Floor(UixAlertLayout.TextWidth((float)width, dismissible) * GuiScale));
        titleText.Generate(title.Text, TitleFont(theme, title.FontFamily), wrap, title.LineBreak);
        for (int i = 0; i < bodyTexts.Length; i++)
        {
            bodyTexts[i].Generate(body[i].Text, BodyFont(theme, body[i].FontFamily), wrap, body[i].LineBreak);
        }
        iconTexture.Generate(icon, UixFeedbackStyles.AlertIconSize);
        if (dismissible)
        {
            closeIcon.Generate(UixIcon.Close, UixButton.IconSize(UixButtonSize.Sm, theme));
        }
    }

    /// <summary>Hides the alert and its attached elements and raises <see cref="OnDismissed"/>.</summary>
    public void Dismiss()
    {
        if (!Visible)
        {
            return;
        }
        SetShown(false);
        OnDismissed?.Invoke();
    }

    /// <summary>Shows the alert (and its attached elements) again after a dismissal.</summary>
    public void Show() => SetShown(true);

    private void SetShown(bool shown)
    {
        Visible = shown;
        foreach (UixElement e in Attached)
        {
            e.Visible = shown;
        }
    }

    private UixRect CloseRect()
    {
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        float s = UixAlertLayout.CloseSize * scale;
        float right = rect.Right - (UixAlertLayout.PaddingX - UixAlertLayout.CloseOffsetRight) * scale;
        float top = rect.Y + (UixAlertLayout.PaddingY - UixAlertLayout.CloseOffsetTop) * scale;
        return new UixRect(right - s, top, s, s);
    }

    private bool InClose(int x, int y)
    {
        if (!dismissible)
        {
            return false;
        }
        UixRect r = CloseRect();
        return x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom;
    }

    public override string MouseOverCursor => Enabled && InClose(api.Input.MouseX, api.Input.MouseY) ? "linkselect" : null!;

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        // Only the close button is a button; presses elsewhere on the alert are not handled.
        if (args.Button == EnumMouseButton.Left && InClose(args.X, args.Y))
        {
            base.OnMouseDownOnElement(capi, args);
        }
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (!dismissible)
        {
            return;
        }
        if (Interaction.PointerUp(InClose(args.X, args.Y) && IsPositionInside(args.X, args.Y)))
        {
            args.Handled = true;
            OnActivated();
        }
    }

    protected override void OnActivated()
    {
        if (Enabled && dismissible)
        {
            api.Gui.PlaySound("menubutton_press");
            Dismiss();
        }
    }

    /// <summary>The focus ring surrounds the close button.</summary>
    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
        => (CloseRect(), CurrentTheme.Radii.Md);

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        UixShapeStyle box = visual.ToShapeStyle(rect, theme, scale);
        if (callout)
        {
            float r = visual.Radius * scale;
            float accent = UixFeedbackStyles.CalloutAccentWidth * scale;
            UixColor toneColor = UixFeedbackStyles.ToneColor(c, tone);
            runtime.Shapes.Draw(box with { Rect = new UixRect(rect.X + accent, rect.Y, rect.Width - accent, rect.Height), Radii = new UixCornerRadii(0f, r, r, 0f) }, ZDepth);
            runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(rect.X, rect.Y, accent, rect.Height), toneColor, 0f) with { Opacity = visual.Opacity }, ZDepth);
        }
        else
        {
            runtime.Shapes.Draw(box, ZDepth);
        }

        float x = rect.X + UixAlertLayout.TextLeft * scale;
        float y = rect.Y + UixAlertLayout.PaddingY * scale;
        float iconSize = UixFeedbackStyles.AlertIconSize * scale;
        // Icon: first column, margin-top IconOffsetY.
        iconTexture.RenderCentered(rect.X + UixAlertLayout.PaddingX * scale + iconSize * 0.5f, y + UixAlertLayout.IconOffsetY * scale + iconSize * 0.5f,
            UixFeedbackStyles.ToneIconColor(c, tone).MultiplyAlpha(visual.Opacity), ZDepth);
        // CL-04: title = the alert class's text colour, body = label.muted (style documents apply).
        titleText.Render(x, y, visual.TextColor.MultiplyAlpha(visual.Opacity), ZDepth);
        float bodyY = y + titleText.Height + UixAlertLayout.RowGap * scale;
        foreach (UixTextTexture bodyText in bodyTexts)
        {
            bodyText.Render(x, bodyY, UixFormStyles.MutedTextColor(runtime.Theme).MultiplyAlpha(visual.Opacity), ZDepth);
            bodyY += bodyText.Height;
        }

        if (!dismissible)
        {
            return;
        }
        UixMotion motion = theme.Motion;
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        bool hot = Enabled && IsPointerOver(mx, my) && InClose(mx, my);
        closeHover.AnimateTo(hot ? 1f : 0f, motion.Seconds(UixDuration.Normal), UixEasing.Resolve(motion.EasingStandard));
        closeHover.Update(deltaTime);
        UixRect cr = CloseRect();
        // The shared close recipe (button.close, CO-01): neutral hover, muted icon at rest.
        UixStateStyles closeStyles = UixCloseButtonStyles.Resolve(theme);
        float h = closeHover.Value;
        if (h > 0.001f)
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(cr, UixCloseButtonStyles.FillColor(closeStyles, h), closeStyles.Hover.Radius * scale)
                with { Opacity = visual.Opacity }, ZDepth);
        }
        closeIcon.RenderCentered(cr.CenterX, cr.CenterY, UixCloseButtonStyles.IconColor(closeStyles, h).MultiplyAlpha(visual.Opacity), ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        titleText.Dispose();
        foreach (UixTextTexture bodyText in bodyTexts)
        {
            bodyText.Dispose();
        }
        iconTexture.Dispose();
        closeIcon.Dispose();
    }
}

/// <summary>
/// Pure vertical layout of a <see cref="UixPanel"/>, unscaled pixels: padding, title, description (2px
/// below), a divider with <see cref="HeaderGap"/> above and below it, the body (reserved content height),
/// padding. Without a title and description there is no header and no divider.
/// </summary>
public static class UixPanelLayout
{
    public const float TitleGap = 2f;
    public const float HeaderGap = 12f;

    /// <summary>Distance from the panel top to the body (where child elements start).</summary>
    public static float ContentTop(float padding, float titleHeight, float descriptionHeight)
    {
        float y = Math.Max(0f, padding);
        float header = HeaderHeight(titleHeight, descriptionHeight);
        return header > 0f ? y + header + 2f * HeaderGap + 1f : y;
    }

    /// <summary>Height of the title plus description block (0 without either).</summary>
    public static float HeaderHeight(float titleHeight, float descriptionHeight)
    {
        float t = Math.Max(0f, titleHeight);
        float d = Math.Max(0f, descriptionHeight);
        return t + d + (t > 0f && d > 0f ? TitleGap : 0f);
    }

    /// <summary>y of the divider line (only meaningful with a header).</summary>
    public static float DividerY(float padding, float titleHeight, float descriptionHeight)
        => Math.Max(0f, padding) + HeaderHeight(titleHeight, descriptionHeight) + HeaderGap;

    /// <summary>Content-driven height.</summary>
    public static float AutoHeight(float padding, float titleHeight, float descriptionHeight, float contentHeight)
        => ContentTop(padding, titleHeight, descriptionHeight) + Math.Max(0f, contentHeight) + Math.Max(0f, padding);
}

/// <summary>
/// A panel / section container (playground <c>.uix-panel</c>): a flat grouped region inside a card (raised
/// surface 55%, border 70%, radius md, no shadow, 16px padding) with an optional header (title in heading
/// weight, muted sm description) separated from the body by a divider. Child elements go on top of it
/// (cards' draw order, add the panel first); place them at <see cref="MeasureContentTop"/>. Height 0 =
/// content-driven from the header plus <c>contentHeight</c> (fixed width required).
/// </summary>
public class UixPanel : UixElement
{
    public const float DefaultPadding = 16f;

    private readonly UixTextTexture titleText;
    private readonly UixTextTexture descriptionText;
    private readonly string? title;
    private readonly string? description;
    private readonly double contentHeight;

    public UixPanel(ICoreClientAPI capi, ElementBounds bounds, string? title = null, string? description = null, double contentHeight = 0)
        : base(capi, bounds, UixFeedbackStyles.PanelClass)
    {
        this.title = title;
        this.description = description;
        this.contentHeight = Math.Max(0, contentHeight);
        titleText = new UixTextTexture(capi);
        descriptionText = new UixTextTexture(capi);
    }

    /// <summary>Panels draw before default-ordered elements, like cards, so their content sits on top.</summary>
    public override double DrawOrder => -0.1;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    private static CairoFont TitleFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.HeadingWeight);

    private static CairoFont DescriptionFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    private static (float Title, float Description) MeasureTexts(double width, string? title, string? description, UixTheme theme)
    {
        float scale = GuiScale;
        int wrap = Math.Max(1, (int)Math.Floor((width - 2 * DefaultPadding) * scale));
        return (UixTextTexture.Measure(title, TitleFont(theme), wrap).Height / scale,
            UixTextTexture.Measure(description, DescriptionFont(theme), wrap).Height / scale);
    }

    /// <summary>Unscaled distance from the panel top to its body. Main thread (Cairo).</summary>
    public static double MeasureContentTop(double width, string? title, string? description, UixTheme? theme = null)
    {
        (float t, float d) = MeasureTexts(width, title, description, theme ?? CurrentTheme);
        return Math.Ceiling(UixPanelLayout.ContentTop(DefaultPadding, t, d));
    }

    /// <summary>Unscaled content-driven height. Main thread (Cairo).</summary>
    public static double MeasureHeight(double width, string? title, string? description, double contentHeight, UixTheme? theme = null)
    {
        (float t, float d) = MeasureTexts(width, title, description, theme ?? CurrentTheme);
        return Math.Ceiling(UixPanelLayout.AutoHeight(DefaultPadding, t, d, (float)contentHeight));
    }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0 && Bounds.fixedWidth > 0)
        {
            Bounds.fixedHeight = MeasureHeight(Bounds.fixedWidth, title, description, contentHeight);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        double width = Bounds.fixedWidth > 0 ? Bounds.fixedWidth : Bounds.OuterWidth / GuiScale;
        int wrap = Math.Max(1, (int)Math.Floor((width - 2 * DefaultPadding) * GuiScale));
        titleText.Generate(title ?? "", TitleFont(theme), wrap);
        descriptionText.Generate(description ?? "", DescriptionFont(theme), wrap);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        DrawShape(runtime, visual);
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        UixColorTokens c = runtime.Theme.Colors;
        float th = titleText.Height / scale;
        float dh = descriptionText.Height / scale;
        if (UixPanelLayout.HeaderHeight(th, dh) <= 0f)
        {
            return;
        }
        float x = rect.X + DefaultPadding * scale;
        float y = rect.Y + DefaultPadding * scale;
        if (!titleText.IsEmpty)
        {
            titleText.Render(x, y, visual.TextColor.MultiplyAlpha(visual.Opacity), ZDepth);
            y += titleText.Height + UixPanelLayout.TitleGap * scale;
        }
        if (!descriptionText.IsEmpty)
        {
            descriptionText.Render(x, y, UixFormStyles.MutedTextColor(runtime.Theme).MultiplyAlpha(visual.Opacity), ZDepth); // label.muted (CL-04)
        }
        float dividerY = rect.Y + UixPanelLayout.DividerY(DefaultPadding, th, dh) * scale;
        var line = new UixRect(rect.X + scale, UixPixel.RoundHalfUp(dividerY), rect.Width - 2f * scale, UixPixel.Line(1f, scale));
        runtime.Shapes.Draw(UixShapeStyle.Solid(line, UixFeedbackStyles.DividerColor(runtime.Theme), 0f) with { Opacity = visual.Opacity }, ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        titleText.Dispose();
        descriptionText.Dispose();
    }
}
