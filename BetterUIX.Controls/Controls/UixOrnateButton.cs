using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// An ornate fantasy menu-bar button (playground <c>.uix-btn--ornate</c>): chamfered two-tone bevelled frame, panel
/// gradient with edge vignette, thin inset line, diamond gems on the top and bottom edge, and an embossed small-caps
/// label (each word's first letter a full capital, the rest smaller capitals; see
/// <see cref="UixOrnateButtonStyles.SmallCapsRuns"/>). Colours come from a fixed <see cref="UixOrnatePalette"/> (not the theme); no icon. Sizes sm / md / lg are
/// taller menu bars (<see cref="UixOrnateButtonStyles.Metrics"/>). Hover / press / disabled / keyboard activation and
/// the (chamfered) focus ring behave like <see cref="UixButton"/>.
/// Leave the bounds' fixed width and/or height at 0 to size from the label and size (minimum width about 5:1).
/// The gems straddle the top and bottom edge, so leave about half a gem of space above and below.
/// </summary>
public class UixOrnateButton : UixElement
{
    private readonly UixTextTexture label;
    private readonly UixShapeStyle[] layers = new UixShapeStyle[UixOrnament.LayerCount];
    private UixOrnatePalette palette;
    private UixButtonSize size;
    private string text;
    private bool composed;
    private UixOrnament? ornament;

    public UixOrnateButton(
        ICoreClientAPI capi,
        string text,
        ActionConsumable? onClick,
        ElementBounds bounds,
        UixOrnatePalette? palette = null,
        UixButtonSize size = UixButtonSize.Md,
        bool enabled = true)
        : base(capi, bounds, UixOrnateButtonStyles.ClassName(palette ?? UixOrnatePalette.Adventure))
    {
        this.text = text ?? "";
        this.palette = palette ?? UixOrnatePalette.Adventure;
        this.size = size;
        OnClick = onClick;
        label = new UixTextTexture(capi);
        // Must be decided before the composer assigns tab indices (AddInteractiveElement reads Focusable).
        Enabled = enabled;
    }

    /// <summary>Click handler; the return value is reported to the composer as "handled".</summary>
    public ActionConsumable? OnClick { get; set; }

    /// <summary>Plays the vanilla button press sound on activation.</summary>
    public bool PlaySound { get; set; } = true;

    /// <summary>The label as given; it is drawn in small caps (<see cref="UixOrnateButtonStyles.SmallCapsRuns"/>).</summary>
    public string Text
    {
        get => text;
        set
        {
            text = value ?? "";
            if (composed)
            {
                GenerateLabel();
            }
        }
    }

    /// <summary>
    /// The palette. Sets <see cref="UixElement.StyleClass"/> to <c>button.ornate.{name}</c> (which always invalidates the
    /// cached styles, so changing it at runtime restyles on the next frame); a palette whose class is not registered (a
    /// custom palette, e.g. from <see cref="UixOrnatePalette.FromColor"/> or <see cref="SetColor"/>) uses
    /// <see cref="UixOrnateButtonStyles.For"/> directly.
    /// </summary>
    public UixOrnatePalette Palette
    {
        get => palette;
        set
        {
            palette = value ?? throw new ArgumentNullException(nameof(value));
            ornament = null;
            StyleClass = UixOrnateButtonStyles.ClassName(palette);
        }
    }

    /// <summary>
    /// Restyles the button in a custom colour: <see cref="Palette"/> becomes
    /// <see cref="UixOrnatePalette.FromColor"/>(<paramref name="panel"/>, <paramref name="frame"/>, <paramref name="ink"/>)
    /// (frame defaults to the built-in gold, ink to dark or gold by the panel's luminance). Takes effect on the next
    /// frame; the label texture is white and tinted per frame, so nothing is re-baked.
    /// </summary>
    public void SetColor(UixColor panel, UixColor? frame = null, UixColor? ink = null)
        => Palette = UixOrnatePalette.FromColor(panel, frame, ink);

    public UixButtonSize Size
    {
        get => size;
        set
        {
            size = value;
            ornament = null;
            InvalidateStyles();
            if (composed)
            {
                GenerateLabel();
            }
        }
    }

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>The full-size label font (capitals, digits, punctuation, spaces).</summary>
    private static CairoFont CreateFont(UixButtonSize size, UixTheme theme)
        => UixFonts.Create(theme.Typography, UixOrnateButtonStyles.Metrics(size).FontSize, UixFontWeight.Bold);

    /// <summary>The small-caps font: <see cref="UixOrnateButtonStyles.SmallCapsScale"/> of the label size.</summary>
    private static CairoFont CreateSmallFont(UixButtonSize size, UixTheme theme)
        => UixFonts.Create(
            theme.Typography,
            UixOrnateButtonStyles.Metrics(size).FontSize * UixOrnateButtonStyles.SmallCapsScale,
            UixFontWeight.Bold);

    /// <summary>
    /// Unscaled auto width of an ornate button with this label and size: the small-caps runs' total advance plus
    /// padding (see <see cref="UixTextTexture.MeasureRuns"/>). Main thread (Cairo).
    /// </summary>
    public static double MeasureWidth(string? text, UixButtonSize size = UixButtonSize.Md, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        UixOrnateButtonMetrics metrics = UixOrnateButtonStyles.Metrics(size);
        IReadOnlyList<(string Text, bool Small)> runs = UixOrnateButtonStyles.SmallCapsRuns(text);
        if (runs.Count == 0)
        {
            return UixOrnateButtonStyles.AutoWidth(0f, metrics);
        }
        double widthPx = UixTextTexture.MeasureRuns(runs, CreateFont(size, theme), CreateSmallFont(size, theme));
        return UixOrnateButtonStyles.AutoWidth((float)(widthPx / RuntimeEnv.GUIScale), metrics);
    }

    public override void BeforeCalcBounds()
    {
        UixOrnateButtonMetrics metrics = UixOrnateButtonStyles.Metrics(size);
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = MeasureWidth(text, size, CurrentTheme);
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = metrics.Height;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        // Nothing is baked into the static texture: shapes are drawn by the SDF shader every frame.
        Bounds.CalcWorldBounds();
        GenerateLabel();
        composed = true;
    }

    private void GenerateLabel()
    {
        // One texture for the whole mixed-size label, so the emboss passes and centring treat it as one image.
        // Fonts not disposed: see UixFonts.Create.
        UixTheme theme = CurrentTheme;
        label.GenerateRuns(UixOrnateButtonStyles.SmallCapsRuns(text), CreateFont(size, theme), CreateSmallFont(size, theme));
    }

    protected override UixStateStyles BuildStyles(UixTheme theme)
        => UixStyleRegistry.TryGet(StyleClass, out UixVariant variant)
            ? variant.Resolve(theme)
            : UixOrnateButtonStyles.For(palette);

    private UixOrnament Ornament()
    {
        float scale = GuiScale;
        if (ornament is null || ornament.GuiScale != scale)
        {
            ornament = UixOrnament.Create(palette, UixOrnateButtonStyles.Metrics(size), scale);
        }
        return ornament;
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixShapeStyle body = visual.ToShapeStyle(LayoutRect, runtime.Theme, GuiScale);
        UixOrnament o = Ornament();
        o.BuildLayers(body, layers);
        foreach (UixShapeStyle layer in layers)
        {
            runtime.Shapes.Draw(layer, ZDepth);
        }

        if (label.IsEmpty)
        {
            return;
        }
        UixRect rect = body.Rect;
        // Round half up (not banker's MathF.Round) so the label moves in lockstep with the body on whole-pixel moves.
        float x = UixOrnateButtonStyles.RoundHalfUp(rect.X + (rect.Width - label.Width) * 0.5f);
        // Centre the capitals (cap height), not the line box; fall back to the box if no cap height was measured.
        float y = label.CapHeight > 0f
            ? UixOrnateButtonStyles.LabelTop(rect.Y, rect.Height, label.Baseline, label.CapHeight)
            : UixOrnateButtonStyles.RoundHalfUp(rect.Y + (rect.Height - label.Height) * 0.5f);
        float opacity = visual.Opacity;
        // Emboss: highlight pass above, shadow pass below, then the ink on top.
        label.Render(x, y - o.EmbossHighlightOffset, palette.InkHighlight.MultiplyAlpha(opacity), ZDepth);
        label.Render(x, y + o.EmbossShadowOffset, palette.InkShadow.MultiplyAlpha(opacity), ZDepth);
        label.Render(x, y, visual.TextColor.MultiplyAlpha(opacity), ZDepth);
    }

    /// <summary>The focus ring follows the chamfered outline.</summary>
    protected override float FocusRingCut(UixVisual current) => UixOrnateButtonStyles.Metrics(size).Cut;

    /// <summary>Gold (frame-light) ring, matching the palette instead of the theme's focus colour.</summary>
    protected override UixColor FocusRingColor(UixTheme theme) => palette.FrameLight;

    protected override void OnActivated()
    {
        if (!Enabled)
        {
            return;
        }
        if (PlaySound)
        {
            api.Gui.PlaySound("menubutton_press");
        }
        OnClick?.Invoke();
    }

    public override void Dispose()
    {
        base.Dispose();
        label.Dispose();
    }
}
