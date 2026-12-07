using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla;

/// <summary>
/// A shape drawn from a <c>pause.*</c> style class (<see cref="UixPauseMenuStyles"/>): the scrim, the panel and the background of a
/// hosting status line. A status line also draws its leading tone icon (the class's border colour, border width 0) and the info icon
/// of its tooltip (<c>pause.status</c>'s border colour, muted). Not clickable: presses go through to the elements on top. Any drawing
/// failure turns the pause menu restyle off (<see cref="PauseMenuPatch.RenderFailed"/>) and the element draws nothing from then on.
/// </summary>
internal sealed class PauseBox : UixElement
{
    private readonly double drawOrder;
    private readonly UixIcon? leadIcon;
    private readonly float leadCenterX;
    private readonly bool infoIcon;
    private readonly float infoCenterX;
    private readonly float iconSize;
    private UixIconTexture? lead;
    private UixIconTexture? info;
    private bool broken;

    /// <param name="leadCenterX">Unscaled x of the lead icon's centre from the box's left edge.</param>
    /// <param name="infoCenterX">Unscaled x of the info icon's centre from the box's left edge.</param>
    public PauseBox(ICoreClientAPI capi, ElementBounds bounds, string styleClass, double drawOrder, UixIcon? leadIcon = null,
        float leadCenterX = 0f, bool infoIcon = false, float infoCenterX = 0f, float iconSize = 15f)
        : base(capi, bounds, styleClass)
    {
        this.drawOrder = drawOrder;
        this.leadIcon = leadIcon;
        this.leadCenterX = leadCenterX;
        this.infoIcon = infoIcon;
        this.infoCenterX = infoCenterX;
        this.iconSize = iconSize;
    }

    public override double DrawOrder => drawOrder;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        if (leadIcon is { } icon)
        {
            lead ??= new UixIconTexture(api);
            lead.Generate(icon, iconSize);
        }
        if (infoIcon)
        {
            info ??= new UixIconTexture(api);
            info.Generate(UixIcon.Info, iconSize - 1f);
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        if (broken)
        {
            return;
        }
        try
        {
            DrawShape(runtime, visual);
            UixRect r = LayoutRect;
            float scale = GuiScale;
            if (lead is { IsEmpty: false })
            {
                lead.RenderCentered(r.X + leadCenterX * scale, r.CenterY, visual.BorderColor.MultiplyAlpha(visual.Opacity), ZDepth);
            }
            if (info is { IsEmpty: false })
            {
                UixColor muted = UixStyleRegistry.Resolve(UixPauseMenuStyles.StatusClass, runtime.Theme).Normal.BorderColor;
                info.RenderCentered(r.X + infoCenterX * scale, r.CenterY, muted.MultiplyAlpha(visual.Opacity), ZDepth);
            }
        }
        catch (Exception ex)
        {
            broken = true;
            PauseMenuPatch.RenderFailed(ex);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        lead?.Dispose();
        info?.Dispose();
    }
}

/// <summary>
/// One block of text in a <c>pause.*</c> class colour (the heading, the confirm's title / text, the advertise switch label), baked
/// once with the theme font (white glyphs, tinted per frame). Single-line texts shrink to fit the width (down to 60 %) instead of
/// overflowing the panel; wrapped texts wrap at the bounds' width and start at the top.
/// </summary>
internal sealed class PauseText : UixElement
{
    private const float MinFitScale = 0.6f;

    private readonly UixTextTexture texture;
    private readonly string text;
    private readonly float fontSize;
    private readonly bool bold;
    private readonly bool center;
    private readonly bool wrap;
    private bool broken;

    public PauseText(ICoreClientAPI capi, ElementBounds bounds, string styleClass, string text, float fontSize, bool bold, bool center, bool wrap)
        : base(capi, bounds, styleClass)
    {
        this.text = text ?? "";
        this.fontSize = fontSize;
        this.bold = bold;
        this.center = center;
        this.wrap = wrap;
        texture = new UixTextTexture(capi);
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;
        UixFontWeight weight = bold ? UixFontWeight.Bold : theme.Typography.BodyWeight;
        int widthPx = Math.Max(1, (int)Math.Floor(Bounds.OuterWidth));
        if (wrap)
        {
            texture.Generate(text, UixFonts.Create(theme.Typography, fontSize, weight), widthPx);
            return;
        }
        CairoFont font = UixFonts.Create(theme.Typography, fontSize, weight);
        int measured = UixTextTexture.Measure(text, font).Width;
        if (measured > widthPx && measured > 0)
        {
            float size = fontSize * Math.Max(MinFitScale, widthPx / (float)measured);
            font = UixFonts.Create(theme.Typography, size, weight);
        }
        texture.Generate(text, font);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        if (broken || texture.IsEmpty)
        {
            return;
        }
        try
        {
            UixRect r = LayoutRect;
            float x = center ? r.X + (r.Width - texture.Width) * 0.5f : r.X;
            float y = wrap ? r.Y : r.Y + (r.Height - texture.Height) * 0.5f;
            texture.Render(x, y, visual.TextColor.MultiplyAlpha(visual.Opacity), ZDepth);
        }
        catch (Exception ex)
        {
            broken = true;
            PauseMenuPatch.RenderFailed(ex);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        texture.Dispose();
    }
}

/// <summary>
/// Vanilla's hosting rich text (keys <c>hosttext</c> / <c>internethosttext</c>; still a <see cref="GuiElementRichtext"/>, so vanilla's
/// <c>GetRichtext(key).SetNewText</c> in <c>revealLocalIp</c> / <c>revealInetIp</c> and the VTML link handlers keep working). Before
/// each compose the plain text components take the <c>pause.status</c> text colour (instead of vanilla's yellow / green) and every
/// component the status font size (vanilla's reveal passes its own font); links keep their link colour.
/// </summary>
internal sealed class PauseStatusText : GuiElementRichtext
{
    private readonly float fontSize;
    private readonly string styleClass;

    public PauseStatusText(ICoreClientAPI capi, RichTextComponentBase[] components, ElementBounds bounds, float fontSize, string styleClass)
        : base(capi, components, bounds)
    {
        this.fontSize = fontSize;
        this.styleClass = styleClass;
    }

    public override void ComposeFor(ElementBounds bounds, Context ctx, ImageSurface surface)
    {
        try
        {
            Normalize();
        }
        catch (Exception ex)
        {
            // Vanilla's look for this text is still usable: log once, keep composing.
            PauseMenuPatch.Warn("hosting line font", ex);
        }
        base.ComposeFor(bounds, ctx, surface);
    }

    private void Normalize()
    {
        if (Components is null || UixRuntime.Current is not { } runtime)
        {
            return;
        }
        double[] color = UixStyleRegistry.Resolve(styleClass, runtime.Theme).Normal.TextColor.ToDoubles();
        bool resized = false;
        foreach (RichTextComponentBase component in Components)
        {
            if (component is not RichTextComponent text || text.Font is not { } font)
            {
                continue;
            }
            bool sizeOff = Math.Abs(font.UnscaledFontsize - fontSize) > 0.01;
            if (component is LinkTextComponent)
            {
                if (sizeOff)
                {
                    text.Font = font.Clone().WithFontSize(fontSize);
                    resized = true;
                }
                continue;
            }
            if (sizeOff || !SameColor(font.Color, color))
            {
                text.Font = font.Clone().WithFontSize(fontSize).WithColor(color);
                resized |= sizeOff;
            }
        }
        if (resized)
        {
            CalcHeightAndPositions();
        }
    }

    private static bool SameColor(double[]? a, double[] b)
    {
        if (a is null || a.Length < 4)
        {
            return false;
        }
        for (int i = 0; i < 4; i++)
        {
            if (Math.Abs(a[i] - b[i]) > 0.002)
            {
                return false;
            }
        }
        return true;
    }
}
