using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A surface container: rounded rect with hairline border and elevation shadow, optional header
/// (title), body and footer text with token-based padding, and an optional hover-lift.
/// <para>
/// Like every Uix element it renders in the interactive pass, i.e. AFTER the composer's static
/// texture. Add cards before the elements that sit on top of them (equal draw order keeps add order),
/// and use the card's own header/body/footer text instead of static text elements underneath it.
/// </para>
/// <para>
/// Height: leave the bounds' fixed height at 0 for a content-driven height (padding + title + body +
/// <see cref="ContentHeight"/> + footer, see <see cref="UixCardLayout"/>), computed once when the
/// composer composes. To lay out siblings before composing, use <see cref="MeasureHeight"/> and
/// <see cref="MeasureContentTop"/>, which use exactly the same fonts and wrapping.
/// </para>
/// </summary>
public class UixCard : UixElement
{
    private readonly UixTextTexture titleText;
    private readonly UixTextTexture bodyText;
    private readonly UixTextTexture footerText;
    private string? title;
    private string? body;
    private string? footer;
    private float elevation;
    private bool hoverLift;
    private float? padding;
    private double contentHeight;
    private bool composed;

    public UixCard(
        ICoreClientAPI capi,
        ElementBounds bounds,
        string? title = null,
        string? body = null,
        string? footer = null,
        float elevation = 1f,
        bool hoverLift = false,
        bool raised = false,
        double contentHeight = 0)
        : base(capi, bounds, raised ? UixCardStyles.RaisedClass : UixCardStyles.DefaultClass)
    {
        this.title = title;
        this.body = body;
        this.footer = footer;
        this.elevation = elevation;
        this.hoverLift = hoverLift;
        this.contentHeight = Math.Max(0, contentHeight);
        titleText = new UixTextTexture(capi);
        bodyText = new UixTextTexture(capi);
        footerText = new UixTextTexture(capi);
    }

    /// <summary>Cards draw before default-ordered elements so content added later sits on top.</summary>
    public override double DrawOrder => -0.1;

    public string? Title
    {
        get => title;
        set
        {
            title = value;
            RegenerateIfComposed();
        }
    }

    public string? Body
    {
        get => body;
        set
        {
            body = value;
            RegenerateIfComposed();
        }
    }

    public string? Footer
    {
        get => footer;
        set
        {
            footer = value;
            RegenerateIfComposed();
        }
    }

    /// <summary>
    /// Colour of the body and footer text; null uses the muted text token. Set it for cards whose fill
    /// is not the surface (e.g. a gradient), where muted text loses contrast: the text colour with reduced
    /// alpha reads well on any tinted fill.
    /// </summary>
    public UixColor? SecondaryTextColor { get; set; }

    /// <summary>Elevation level 0..4.</summary>
    public float Elevation
    {
        get => elevation;
        set
        {
            elevation = value;
            InvalidateStyles();
        }
    }

    /// <summary>Lift and deepen the shadow while hovered.</summary>
    public bool HoverLift
    {
        get => hoverLift;
        set
        {
            hoverLift = value;
            InvalidateStyles();
        }
    }

    /// <summary>Inner padding in unscaled pixels; null uses the spacing token (step 5 = 20px by default).</summary>
    public float? Padding
    {
        get => padding;
        set
        {
            padding = value;
            RegenerateIfComposed();
        }
    }

    /// <summary>
    /// Unscaled height reserved below the body for child elements placed on the card (e.g. a button
    /// grid). Only affects an auto-height card; must be set before the composer composes.
    /// </summary>
    public double ContentHeight
    {
        get => contentHeight;
        set => contentHeight = Math.Max(0, value);
    }

    /// <summary>Gap between header, body, content and footer in unscaled pixels (spacing step 1.5).</summary>
    public float SectionGap => GapFor(CurrentTheme);

    /// <summary>Effective padding in unscaled pixels.</summary>
    public float EffectivePadding => padding ?? DefaultPadding(CurrentTheme);

    private static float GapFor(UixTheme theme) => theme.Spacing.Get(1.5f);

    private static float DefaultPadding(UixTheme theme) => theme.Spacing.Get(5);

    /// <summary>
    /// Unscaled distance from the card's top edge to below its header and body text: a convenient
    /// y offset for placing child elements under the text. Valid after the dialog is composed.
    /// </summary>
    public double ContentTop
    {
        get
        {
            float scale = GuiScale;
            return UixCardLayout.ContentTop(
                EffectivePadding, SectionGap, titleText.Height / scale, bodyText.Height / scale);
        }
    }

    protected override bool TracksHover => hoverLift;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    protected override UixStateStyles BuildStyles(UixTheme theme)
        => UixCardStyles.WithElevation(base.BuildStyles(theme), elevation, hoverLift);

    /// <summary>
    /// Unscaled heights of the title, body and footer texts of a card of <paramref name="width"/> unscaled
    /// pixels (0 for absent text), using the same fonts and wrap width as a composed card.
    /// Main thread only (uses Cairo).
    /// </summary>
    public static UixCardTextHeights MeasureTexts(
        double width, string? title, string? body, string? footer = null, float? padding = null, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        float pad = padding ?? DefaultPadding(theme);
        int wrap = UixTextLayout.WrapWidthPx(GuiElement.scaled(width), pad, RuntimeEnv.GUIScale);
        return new UixCardTextHeights(
            MeasureUnscaled(title, TitleFont(theme), wrap),
            MeasureUnscaled(body, BodyFont(theme), wrap),
            MeasureUnscaled(footer, FooterFont(theme), wrap));
    }

    /// <summary>
    /// Content-driven height in unscaled pixels for a card of <paramref name="width"/> unscaled pixels:
    /// what an auto-height card (fixed height 0) becomes when composed. Main thread only (uses Cairo).
    /// </summary>
    public static double MeasureHeight(
        double width,
        string? title,
        string? body,
        string? footer = null,
        double contentHeight = 0,
        float? padding = null,
        UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        UixCardTextHeights h = MeasureTexts(width, title, body, footer, padding, theme);
        return UixCardLayout.AutoHeight(
            padding ?? DefaultPadding(theme), GapFor(theme), h.Title, h.Body, contentHeight, h.Footer);
    }

    /// <summary>
    /// Unscaled distance from the top of a card of <paramref name="width"/> unscaled pixels to below its
    /// title and body: where child content starts. Main thread only (uses Cairo).
    /// </summary>
    public static double MeasureContentTop(
        double width, string? title, string? body, float? padding = null, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        UixCardTextHeights h = MeasureTexts(width, title, body, null, padding, theme);
        return UixCardLayout.ContentTop(padding ?? DefaultPadding(theme), GapFor(theme), h.Title, h.Body);
    }

    private static double MeasureUnscaled(string? text, CairoFont font, int wrapWidthPx)
        => UixTextTexture.Measure(text, font, wrapWidthPx).Height / (double)UixPixel.SafeScale(RuntimeEnv.GUIScale);

    // CairoFonts are deliberately not disposed (see UixFonts.Create).
    private static CairoFont TitleFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Lg, theme.Typography.HeadingWeight);

    private static CairoFont BodyFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.BodyWeight);

    private static CairoFont FooterFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0 && Bounds.fixedWidth > 0)
        {
            Bounds.fixedHeight = MeasureHeight(Bounds.fixedWidth, title, body, footer, contentHeight, padding);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        GenerateTexts();
        composed = true;
    }

    private void RegenerateIfComposed()
    {
        if (composed)
        {
            GenerateTexts();
        }
    }

    private void GenerateTexts()
    {
        UixTheme theme = CurrentTheme;
        // Same width source as MeasureHeight (scaled fixed width) so measured and baked wrapping agree.
        double boxWidthPx = Bounds.fixedWidth > 0 ? GuiElement.scaled(Bounds.fixedWidth) : Bounds.OuterWidth;
        int wrapWidth = UixTextLayout.WrapWidthPx(boxWidthPx, EffectivePadding, GuiScale);

        titleText.Generate(title ?? "", TitleFont(theme), wrapWidth);
        bodyText.Generate(body ?? "", BodyFont(theme), wrapWidth);
        footerText.Generate(footer ?? "", FooterFont(theme), wrapWidth);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        DrawShape(runtime, visual);

        UixColorTokens colors = runtime.Theme.Colors;
        float scale = GuiScale;
        float pad = EffectivePadding * scale;
        float gap = SectionGap * scale;
        UixRect rect = visual.Translate(LayoutRect, scale);
        float x = rect.X + pad;
        float y = rect.Y + pad;

        if (!titleText.IsEmpty)
        {
            titleText.Render(x, y, visual.TextColor.MultiplyAlpha(visual.Opacity), ZDepth);
            y += titleText.Height + gap;
        }
        UixColor secondary = (SecondaryTextColor ?? colors.TextMuted).MultiplyAlpha(visual.Opacity);
        if (!bodyText.IsEmpty)
        {
            bodyText.Render(x, y, secondary, ZDepth);
        }
        if (!footerText.IsEmpty)
        {
            float fy = rect.Bottom - pad - footerText.Height;
            footerText.Render(x, fy, secondary, ZDepth);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        titleText.Dispose();
        bodyText.Dispose();
        footerText.Dispose();
    }
}

/// <summary>Unscaled heights of a card's text sections (0 when a section has no text).</summary>
public readonly record struct UixCardTextHeights(double Title, double Body, double Footer);
