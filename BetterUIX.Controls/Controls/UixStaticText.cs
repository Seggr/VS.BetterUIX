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
/// A themed label that IS a vanilla <see cref="GuiElementStaticText"/>: for converted windows whose vanilla contract includes static
/// texts other mods look up (e.g. reflection over the composer's static elements, matching <see cref="GuiElementTextBase.Text"/>
/// against a lang entry, reading <see cref="GuiElement.Bounds"/> and <see cref="GuiElementTextBase.Font"/>). Add it with
/// <c>AddInteractiveElement</c> (<see cref="UixComposerExtensions.AddUixStaticText"/>): the composer then keeps it among its static
/// elements too, and it draws per frame in the interactive pass (on top of Uix cards, unlike a baked static text) through its style
/// class (<see cref="StyleClass"/>, default <see cref="UixFormStyles.LabelClass"/>; the class's Normal text colour and opacity; an
/// unknown class falls back to <c>label</c>), in the theme font of <see cref="TextSize"/> / <see cref="Weight"/>.
/// <para>
/// Text fit: with <see cref="Wrap"/> (default, like vanilla's static text and <see cref="UixLabel"/>) a long text wraps at the box width
/// and its further lines run below the box, the first line where a one-line text sits; without it, one line ellipsized to the box
/// width with the full text on hover (TY-06). The first line is centred vertically in a one-line box, top-aligned in a box two lines
/// high or more (<see cref="UixCharacterStatsDrawerLayout.LabelTextOffset"/>). Hover is clip-aware through
/// <see cref="GuiElement.IsPositionInside"/> (vanilla's base checks <see cref="GuiElement.InsideClipBounds"/>).
/// </para>
/// <para>
/// With a BetterUIX runtime, vanilla's <c>ComposeElements</c> (the static bake) is skipped: the text is drawn in the theme font, so
/// changes a mod makes to <see cref="GuiElementTextBase.Font"/> (colour, size, <c>AutoFontSize</c>) do not show. Vanilla's write-back of
/// the drawn text height into the bounds' inner height is mirrored (measured with the theme font). <c>AutoBoxSize</c> still resizes the
/// bounds from <see cref="GuiElementTextBase.Font"/>. <see cref="GuiElementTextBase.Font"/> is this label's own theme font instance in the
/// class's text colour (never disposed by vanilla or by this class), so a mod that copies it for its own static text gets the theme face.
/// Setting <see cref="GuiElementTextBase.Text"/> (or <see cref="GuiElementStaticText.SetValue"/>) shows at the next frame. Without a
/// runtime it bakes like vanilla.
/// </para>
/// </summary>
public class UixStaticText : GuiElementStaticText
{
    private readonly UixStaticTextPainter painter = new();
    private bool composedVanilla;
    private string styleClass;
    private EnumTextOrientation orientation = EnumTextOrientation.Left;

    /// <param name="capi">The client API.</param>
    /// <param name="text">The text (vanilla lang text where mods compare it).</param>
    /// <param name="bounds">The label box (fixed width and height).</param>
    /// <param name="size">Theme text size.</param>
    /// <param name="weight">Font weight; null = the theme's body weight.</param>
    /// <param name="styleClass">Style class; null / blank = <see cref="UixFormStyles.LabelClass"/>.</param>
    /// <param name="wrap">Wrap long text at the box width (else ellipsize, see the class summary).</param>
    public UixStaticText(ICoreClientAPI capi, string text, ElementBounds bounds, UixTextSize size = UixTextSize.Sm, UixFontWeight? weight = null,
        string? styleClass = null, bool wrap = true)
        : base(capi, text ?? "", EnumTextOrientation.Left, bounds, ThemeFont(size, weight, ClassOrDefault(styleClass)))
    {
        TextSize = size;
        Weight = weight;
        Wrap = wrap;
        this.styleClass = ClassOrDefault(styleClass);
    }

    /// <summary>Theme text size.</summary>
    public UixTextSize TextSize { get; }

    /// <summary>Font weight; null = the theme's body weight.</summary>
    public UixFontWeight? Weight { get; }

    /// <summary>Wrap long text at the box width (default); false = one ellipsized line with the full text on hover.</summary>
    public bool Wrap { get; }

    /// <summary>The style class the text colour comes from (null / blank = <see cref="UixFormStyles.LabelClass"/>).</summary>
    public string StyleClass
    {
        get => styleClass;
        set => styleClass = ClassOrDefault(value);
    }

    /// <summary>
    /// Horizontal alignment of the text in its box (default <see cref="EnumTextOrientation.Left"/>; <see cref="EnumTextOrientation.Center"/> and
    /// <see cref="EnumTextOrientation.Right"/> as in vanilla; anything else draws left-aligned). Also set on <see cref="GuiElementTextBase.Font"/>
    /// for the vanilla bake without a runtime.
    /// </summary>
    public EnumTextOrientation Orientation
    {
        get => orientation;
        set
        {
            orientation = value;
            if (Font is not null)
            {
                Font.Orientation = value;
            }
        }
    }

    private static string ClassOrDefault(string? cls) => string.IsNullOrWhiteSpace(cls) ? UixFormStyles.LabelClass : cls;

    private static CairoFont ThemeFont(UixTextSize size, UixFontWeight? weight, string styleClass)
    {
        UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;
        UixColor color = UixStaticTextPainter.ResolveNormal(styleClass, theme, theme.Colors.Text).TextColor;
        return UixFonts.Create(theme.Typography, theme.Typography.Sizes.Get(size), weight ?? theme.Typography.BodyWeight, color);
    }

    public override void ComposeElements(Context ctx, ImageSurface surface)
    {
        if (UixRuntime.Current is not { } runtime)
        {
            composedVanilla = true;
            base.ComposeElements(ctx, surface);
            return;
        }
        composedVanilla = false;
        Bounds.CalcWorldBounds();
        painter.Invalidate();
        // Vanilla's ComposeTextElements writes the drawn text height into absInnerHeight; mirror it with the font we draw in.
        int wrapPx = Wrap ? Math.Max(0, (int)Math.Floor(Bounds.InnerWidth)) : 0;
        UixTextMeasurement m = UixTextTexture.Measure(Text, UixLabel.Font(runtime.Theme, TextSize, Weight), wrapPx);
        if (m.Height > 0)
        {
            Bounds.absInnerHeight = m.Height;
        }
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (composedVanilla || UixRuntime.Current is not { } runtime)
        {
            return;
        }
        painter.Render(api, runtime, this, Bounds, Text, StyleClass, TextSize, Weight, Wrap, orientation, offsetX, offsetY, deltaTime);
    }

    /// <summary>Draw-only: presses go on to later elements (DES-0012 c46).</summary>
    public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
    }

    public override void Dispose()
    {
        base.Dispose();
        painter.Dispose();
    }
}

/// <summary>
/// Draws ANOTHER element's vanilla <see cref="GuiElementStaticText"/> (typically one a mod appended to a converted composer through
/// the vanilla contract) the way <see cref="UixStaticText"/> draws itself: per frame, on top of Uix surfaces, in a style class and
/// theme font, at the source's live bounds, offsets and font orientation, reading the source's current text every frame; wraps long
/// text like vanilla unless <see cref="Wrap"/> is off. The source stays in its composer untouched (same instance, key and bounds; mods
/// keep reading and changing it); the composer of a converted window does not render its baked static texture (<c>OnlyDynamic</c>), so
/// only this copy shows. Its own bounds are a zero box parented to the source's, so code that shifts elements by <c>fixedY</c> never
/// moves it twice; hover therefore tests the source's box inside this element's (else the source's) clip. Draw-only (presses pass on).
/// </summary>
public sealed class UixAdoptedStaticText : GuiElement
{
    private readonly UixStaticTextPainter painter = new();

    /// <param name="capi">The client API.</param>
    /// <param name="source">The foreign static text to draw.</param>
    /// <param name="styleClass">Style class; null / blank = <see cref="UixFormStyles.LabelMutedClass"/>.</param>
    /// <param name="size">Theme text size.</param>
    /// <param name="weight">Font weight; null = the theme's body weight.</param>
    /// <param name="wrap">Wrap long text at the box width (vanilla static text wraps).</param>
    public UixAdoptedStaticText(ICoreClientAPI capi, GuiElementStaticText source, string? styleClass = null, UixTextSize size = UixTextSize.Sm,
        UixFontWeight? weight = null, bool wrap = true)
        : base(capi, ChildOf(source))
    {
        Source = source;
        StyleClass = string.IsNullOrWhiteSpace(styleClass) ? UixFormStyles.LabelMutedClass : styleClass;
        TextSize = size;
        Weight = weight;
        Wrap = wrap;
    }

    /// <summary>The drawn element.</summary>
    public GuiElementStaticText Source { get; }

    public string StyleClass { get; }

    public UixTextSize TextSize { get; }

    public UixFontWeight? Weight { get; }

    public bool Wrap { get; }

    private static ElementBounds ChildOf(GuiElementStaticText source)
    {
        ArgumentNullException.ThrowIfNull(source);
        ElementBounds bounds = ElementBounds.Fixed(0, 0, 0, 0);
        bounds.ParentBounds = source.Bounds;
        return bounds;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        painter.Invalidate();
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (UixRuntime.Current is not { } runtime)
        {
            return;
        }
        EnumTextOrientation orientation = Source.Font?.Orientation ?? EnumTextOrientation.Left;
        painter.Render(api, runtime, this, Source.Bounds, Source.Text, StyleClass, TextSize, Weight, Wrap, orientation, Source.offsetX,
            Source.offsetY, deltaTime);
    }

    /// <summary>Hover (the cut-text tooltip): the source's box, inside this element's clip (else the source's).</summary>
    public override bool IsPositionInside(int posX, int posY)
    {
        if ((InsideClipBounds ?? Source.InsideClipBounds) is { } clip && !clip.PointInside(posX, posY))
        {
            return false;
        }
        return Source.Bounds.PointInside(posX, posY);
    }

    /// <summary>Draw-only: presses go on to later elements (DES-0012 c46).</summary>
    public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
    }

    public override void Dispose()
    {
        base.Dispose();
        painter.Dispose();
    }
}

/// <summary>
/// The per-frame text drawing shared by <see cref="UixStaticText"/> and <see cref="UixAdoptedStaticText"/>: bakes the text when the text,
/// theme, GUI scale, box width, fit mode, size or weight changed, then tints it with the style class's Normal text colour (re-resolved
/// when the theme, the class or the style registry changes; an unknown or failing class falls back to <c>label</c>, so nothing throws per
/// frame) and shows the full text of an ellipsized line on hover.
/// </summary>
internal sealed class UixStaticTextPainter : IDisposable
{
    private UixTextTexture? texture;
    private UixTextTips? tips;
    private string? bakedText;
    private UixTheme? bakedTheme;
    private float bakedScale;
    private int bakedWidth;
    private bool bakedWrap;
    private UixTextSize bakedSize;
    private UixFontWeight? bakedWeight;
    private float lineHeight;
    private UixTheme? styleTheme;
    private string? styleClass;
    private int styleGeneration = -1;
    private UixVisual normal;

    /// <summary>Forces a re-bake at the next frame (compose).</summary>
    public void Invalidate() => bakedText = null;

    /// <summary>
    /// The Normal visual of <paramref name="cls"/>; an unknown or failing class falls back to <see cref="UixFormStyles.LabelClass"/>, and
    /// if that fails too, a plain visual in <paramref name="fallbackText"/>. Never throws.
    /// </summary>
    public static UixVisual ResolveNormal(string? cls, UixTheme theme, UixColor fallbackText)
    {
        foreach (string name in new[] { cls ?? "", UixFormStyles.LabelClass })
        {
            try
            {
                if (UixStyleRegistry.TryGet(name, out UixVariant variant))
                {
                    return variant.Resolve(theme).Normal;
                }
            }
            catch (Exception)
            {
                // A broken style document: try the next class.
            }
        }
        return new UixVisual { TextColor = fallbackText, Opacity = 1f };
    }

    public void Render(ICoreClientAPI api, UixRuntime runtime, GuiElement owner, ElementBounds box, string? text, string cls, UixTextSize size,
        UixFontWeight? weight, bool wrapLong, EnumTextOrientation orientation, double offsetX, double offsetY, float deltaTime)
    {
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        string current = text ?? "";
        int width = Math.Max(0, (int)Math.Floor(box.InnerWidth));
        texture ??= new UixTextTexture(api);
        tips ??= new UixTextTips(api);
        if (!ReferenceEquals(theme, bakedTheme) || bakedScale != scale || size != bakedSize || weight != bakedWeight)
        {
            lineHeight = (float)UixLabel.LineHeight(size, weight, theme);
        }
        // The fixed height: a vanilla static text overwrites its inner height with the drawn text height when it composes.
        float boxHeight = box.fixedHeight > 0 ? (float)box.fixedHeight : (float)(box.InnerHeight / scale);
        bool wrap = width > 0 && (wrapLong || boxHeight >= 2f * lineHeight);
        if (!string.Equals(current, bakedText, StringComparison.Ordinal) || !ReferenceEquals(theme, bakedTheme) || bakedScale != scale
            || width != bakedWidth || wrap != bakedWrap || size != bakedSize || weight != bakedWeight)
        {
            CairoFont font = UixLabel.Font(theme, size, weight);
            if (wrap || width <= 0)
            {
                texture.Generate(current, font, wrap ? width : 0);
            }
            else
            {
                // + 0.5 device px like UixLabel: float noise never cuts a label that fits.
                texture.Generate(UixTextFit.Truncate(current, width + 0.5f, s => UixTextTexture.Measure(s, font).Width), font);
            }
            bakedText = current;
            bakedTheme = theme;
            bakedScale = scale;
            bakedWidth = width;
            bakedWrap = wrap;
            bakedSize = size;
            bakedWeight = weight;
        }
        int generation = UixStyleRegistry.Generation;
        if (!ReferenceEquals(theme, styleTheme) || generation != styleGeneration || !string.Equals(cls, styleClass, StringComparison.Ordinal))
        {
            normal = ResolveNormal(cls, theme, theme.Colors.Text);
            styleTheme = theme;
            styleGeneration = generation;
            styleClass = cls;
        }

        tips.Clear();
        if (!texture.IsEmpty)
        {
            float x = (float)(box.renderX + box.absPaddingX + offsetX);
            if (orientation == EnumTextOrientation.Center)
            {
                x += MathF.Max(0f, (width - texture.Width) / 2f);
            }
            else if (orientation == EnumTextOrientation.Right)
            {
                x += MathF.Max(0f, width - texture.Width);
            }
            // The first line sits where a one-line text sits; further wrapped lines run below the box (like vanilla and UixLabel).
            float y = (float)(box.renderY + box.absPaddingY + offsetY)
                + UixCharacterStatsDrawerLayout.LabelTextOffset(boxHeight, lineHeight) * scale;
            UixColor color = normal.TextColor.MultiplyAlpha(normal.Opacity * UixOverlays.RenderOpacity);
            texture.Render(x, y, color, UixZ.Base);
            if (!wrap)
            {
                tips.AddCut(texture, x, y, current);
            }
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        tips.Render(runtime, mx, my, owner.IsPositionInside(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    public void Dispose()
    {
        texture?.Dispose();
        tips?.Dispose();
        texture = null;
        tips = null;
        bakedText = null;
    }
}
