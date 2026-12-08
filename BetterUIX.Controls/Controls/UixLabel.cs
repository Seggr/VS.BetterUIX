using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>Colour role of a <see cref="UixLabel"/>.</summary>
public enum UixLabelTone
{
    /// <summary>The text colour token.</summary>
    Default,

    /// <summary>The muted text colour (hints, secondary text).</summary>
    Muted,

    /// <summary>The error text colour (danger mixed towards white).</summary>
    Danger,
}

/// <summary>
/// Themed text drawn in the interactive pass, so it can sit on top of Uix cards (static text elements are
/// baked underneath every Uix element). Field labels, hints and captions. Wraps at the bounds' fixed width
/// when <see cref="Wrap"/> is set; leave the fixed width / height at 0 to size from the text.
/// Disabling a label fades it like a disabled field label (50%).
/// </summary>
public class UixLabel : UixElement
{
    private readonly UixTextTexture texture;
    private string text;
    private UixLabelTone tone;
    private bool composed;

    public UixLabel(
        ICoreClientAPI capi,
        string text,
        ElementBounds bounds,
        UixTextSize size = UixTextSize.Base,
        UixFontWeight? weight = null,
        UixLabelTone tone = UixLabelTone.Default,
        bool wrap = true)
        : base(capi, bounds, UixFormStyles.LabelClassFor(tone))
    {
        this.text = text ?? "";
        this.tone = tone;
        TextSize = size;
        Weight = weight;
        Wrap = wrap;
        texture = new UixTextTexture(capi);
    }

    public UixTextSize TextSize { get; }

    /// <summary>Font weight; null uses the theme's body weight.</summary>
    public UixFontWeight? Weight { get; }

    public bool Wrap { get; }

    public string Text
    {
        get => text;
        set
        {
            text = value ?? "";
            if (composed)
            {
                Generate();
            }
        }
    }

    /// <summary>Text tone; switches the built-in class (<c>label</c> / <c>label.muted</c> / <c>label.danger</c>) unless a custom class is set.</summary>
    public UixLabelTone Tone
    {
        get => tone;
        set
        {
            if (StyleClass == UixFormStyles.LabelClassFor(tone))
            {
                StyleClass = UixFormStyles.LabelClassFor(value);
            }
            tone = value;
        }
    }

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>The font a label of this size / weight uses (not to be disposed, see UixFonts.Create).</summary>
    public static CairoFont Font(UixTheme theme, UixTextSize size, UixFontWeight? weight)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixFonts.Create(theme.Typography, theme.Typography.Sizes.Get(size), weight ?? theme.Typography.BodyWeight);
    }

    /// <summary>
    /// Unscaled size of <paramref name="text"/> in a label, wrapped at <paramref name="width"/> unscaled
    /// pixels when positive. Main thread only (uses Cairo).
    /// </summary>
    public static (double Width, double Height) Measure(
        string? text, UixTextSize size = UixTextSize.Base, UixFontWeight? weight = null, double width = 0, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        int wrap = width > 0 ? Math.Max(1, (int)Math.Floor(GuiElement.scaled(width))) : 0;
        UixTextMeasurement m = UixTextTexture.Measure(text, Font(theme, size, weight), wrap);
        double scale = GuiScale;
        return (m.Width / scale, m.Height / scale);
    }

    /// <summary>Unscaled height of one line of label text (also the height of an empty label slot).</summary>
    public static double LineHeight(UixTextSize size = UixTextSize.Base, UixFontWeight? weight = null, UixTheme? theme = null)
        => Measure("Ag", size, weight, 0, theme).Height;

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedWidth > 0 && Bounds.fixedHeight > 0)
        {
            return;
        }
        UixTheme theme = CurrentTheme;
        (double w, double h) = Measure(text, TextSize, Weight, Wrap ? Bounds.fixedWidth : 0, theme);
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = Math.Ceiling(w);
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = Math.Ceiling(h > 0 ? h : LineHeight(TextSize, Weight, theme));
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        Generate();
        composed = true;
    }

    private void Generate()
    {
        int wrap = Wrap && Bounds.fixedWidth > 0 ? Math.Max(1, (int)Math.Floor(GuiElement.scaled(Bounds.fixedWidth))) : 0;
        texture.Generate(text, Font(CurrentTheme, TextSize, Weight), wrap);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        if (texture.IsEmpty)
        {
            return;
        }
        // CL-04: the tone is the class (label / label.muted / label.danger), so exported text colours apply.
        UixRect rect = LayoutRect;
        texture.Render(rect.X, rect.Y, visual.TextColor.MultiplyAlpha(visual.Opacity), ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        texture.Dispose();
    }
}
