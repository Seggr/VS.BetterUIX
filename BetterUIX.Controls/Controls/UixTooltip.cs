using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>Which side of its target a tooltip prefers (it flips when there is no room).</summary>
public enum UixTooltipSide
{
    Top,
    Bottom,
}

/// <summary>
/// A tooltip (playground <c>.uix-tooltip</c>) for one target element: shows after 450 ms of hover or
/// immediately on keyboard focus (<see cref="UixElement.IsFocusVisible"/>), hides when the pointer leaves
/// and focus goes, and stays hidden after a press until the pointer has left (<see cref="UixTooltipTimer"/>).
/// Placed above (or below) the target with <see cref="UixPopupLayout"/> (8px offset, flipped and clamped
/// to the screen), max 260px wide, sm text with an optional muted xs key hint ("Esc"). Pops in with
/// motion-fast (fade, scale 0.96 to 1) and disappears at once, like the playground. Timing and drawing are
/// <see cref="UixTooltipPresenter"/>'s (also usable without an element, e.g. for a title bar's text).
/// <para>
/// A bounds-less element with a high draw order (above popup layers), so it renders on top of the
/// composer's content and outside any scroll view's clip; it never takes the pointer. Add it after its
/// target (<c>AddUixTooltip</c>).
/// </para>
/// </summary>
public class UixTooltip : GuiElement
{
    /// <summary>Draw order of tooltips (popup layers are 10).</summary>
    public const double TooltipDrawOrder = 11;

    private readonly UixTooltipPresenter presenter;
    private readonly GuiComposer? composer;
    private readonly string? targetKey;
    private GuiElement? target;
    private bool composed;

    /// <param name="target">The element the tooltip describes.</param>
    public UixTooltip(ICoreClientAPI capi, GuiElement target, string text, string? keyHint = null, UixTooltipSide side = UixTooltipSide.Top)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        this.target = target ?? throw new ArgumentNullException(nameof(target));
        presenter = new UixTooltipPresenter(capi, text, keyHint, side);
    }

    /// <param name="composer">The composer holding the target; the target is looked up by <paramref name="targetKey"/> when composing.</param>
    public UixTooltip(ICoreClientAPI capi, GuiComposer composer, string targetKey, string text, string? keyHint = null, UixTooltipSide side = UixTooltipSide.Top)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        this.composer = composer ?? throw new ArgumentNullException(nameof(composer));
        this.targetKey = targetKey ?? throw new ArgumentNullException(nameof(targetKey));
        presenter = new UixTooltipPresenter(capi, text, keyHint, side);
    }

    public UixTooltipSide Side
    {
        get => presenter.Side;
        set => presenter.Side = value;
    }

    /// <summary>Keyboard shortcut shown after the text (muted, xs), or null.</summary>
    public string? KeyHint => presenter.KeyHint;

    public GuiElement? Target => target;

    public string Text
    {
        get => presenter.Text;
        set => presenter.Text = value;
    }

    /// <summary>Whether the tooltip is showing.</summary>
    public bool IsShowing => presenter.IsShowing;

    public override double DrawOrder => TooltipDrawOrder;

    public override bool Focusable => false;

    public override bool IsPositionInside(int posX, int posY) => false;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        if (target is null && composer is not null && targetKey is not null)
        {
            target = composer.GetElement(targetKey);
        }
        presenter.Generate();
        composed = true;
    }

    /// <summary>Hides the tooltip until the pointer leaves the target and focus goes.</summary>
    public void Dismiss() => presenter.Dismiss();

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        GuiElement? t = target;
        if (runtime is null || t is null || !composed)
        {
            return;
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        bool targetShown = t is not UixElement { Visible: false };
        bool hovered = targetShown && !UixOverlays.IsPointerCovered && t.IsPositionInside(mx, my) && !UixPopups.IsBlocked(t, mx, my);
        bool focus = targetShown && t is UixElement { IsFocusVisible: true };
        var anchor = new UixRect((float)t.Bounds.renderX, (float)t.Bounds.renderY, (float)t.Bounds.OuterWidth, (float)t.Bounds.OuterHeight);
        presenter.Render(runtime, anchor, hovered, focus, UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    public override void Dispose()
    {
        base.Dispose();
        presenter.Dispose();
    }
}

/// <summary>
/// The timing and drawing of a BetterUIX tooltip without an element: <see cref="UixTooltip"/> uses it for its target;
/// other code (e.g. a dialog title bar showing its full, ellipsized title) calls <see cref="Render"/> every frame with an
/// anchor rectangle and the hover state. Same look and behaviour as <see cref="UixTooltip"/>: 450 ms hover delay
/// (<see cref="UixTooltipTimer"/>), hidden after a press until the pointer leaves, sm text up to 260px wide, optional xs
/// key hint, placed above (or below) the anchor and clamped to the screen, drawn at z 350 (above dialogs).
/// </summary>
public sealed class UixTooltipPresenter : IDisposable
{
    /// <summary>Depth the tooltip is drawn at (dialogs are around 50).</summary>
    public const float ZDepth = 350f;

    /// <summary>Left and right padding (unscaled; playground <c>TOOLTIP_PRESENTER</c>, the <c>.uix-tooltip</c> space-2; PG-02).</summary>
    public const float PaddingX = 8f;

    /// <summary>Top and bottom padding (unscaled; the <c>.uix-tooltip</c> space-1).</summary>
    public const float PaddingY = 4f;

    /// <summary>Space between the text and the key hint (unscaled; the <c>.uix-tooltip kbd</c> margin, space-2).</summary>
    public const float KeyGap = 8f;

    private readonly ICoreClientAPI capi;
    private readonly UixTooltipTimer timer = new();
    private readonly AnimatedValue<float> openness = AnimatedValue.Float(0f);
    private readonly UixTextTexture textTexture;
    private readonly UixTextTexture keyTexture;
    private string text;
    private bool generated;

    public UixTooltipPresenter(ICoreClientAPI capi, string? text, string? keyHint = null, UixTooltipSide side = UixTooltipSide.Top)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
        this.text = text ?? "";
        KeyHint = keyHint;
        Side = side;
        textTexture = new UixTextTexture(capi);
        keyTexture = new UixTextTexture(capi);
    }

    public UixTooltipSide Side { get; set; }

    /// <summary>Keyboard shortcut shown after the text (muted, xs), or null.</summary>
    public string? KeyHint { get; }

    /// <summary>The text; setting it after <see cref="Generate"/> regenerates the textures.</summary>
    public string Text
    {
        get => text;
        set
        {
            text = value ?? "";
            if (generated)
            {
                Generate();
            }
        }
    }

    /// <summary>The text's own face (<see cref="UixFonts.WithOverride"/>), null = the theme's.</summary>
    public Func<CairoFont, CairoFont>? TextFont { get; private set; }

    /// <summary>Sets the text and its face together (one regeneration, none when both are unchanged).</summary>
    public void SetText(string value, Func<CairoFont, CairoFont>? font)
    {
        if (string.Equals(text, value, StringComparison.Ordinal) && Equals(TextFont, font))
        {
            return;
        }
        TextFont = font;
        Text = value;
    }

    /// <summary>Whether the tooltip is showing.</summary>
    public bool IsShowing => timer.IsVisible;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>Bakes the text textures for the current theme and GUI scale (main thread: compose / theme change).</summary>
    public void Generate()
    {
        UixTheme theme = CurrentTheme;
        UixTypography t = theme.Typography;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        keyTexture.Generate(KeyHint ?? "", UixFonts.Create(t, t.Sizes.Xs, t.BodyWeight));
        float keyPart = keyTexture.IsEmpty ? 0f : keyTexture.Width + KeyGap * scale;
        int wrap = Math.Max(1, (int)Math.Floor((UixFeedbackStyles.TooltipMaxWidth - 2f * PaddingX) * scale - keyPart));
        textTexture.Generate(text, UixFonts.WithOverride(UixFonts.Create(t, t.Sizes.Sm, t.BodyWeight), TextFont), wrap);
        generated = true;
    }

    /// <summary>Hides the tooltip until the pointer leaves and focus goes.</summary>
    public void Dismiss() => timer.Dismiss();

    /// <summary>
    /// Advances the hover timer by <paramref name="deltaTime"/> and, while the tooltip shows, draws it next to
    /// <paramref name="anchor"/> (render pixels). Generates the textures on first use.
    /// </summary>
    public void Render(UixRuntime runtime, UixRect anchor, bool hovered, bool focusVisible, bool pointerPressed, float deltaTime)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        if (!generated)
        {
            Generate();
        }
        bool show = timer.Update(hovered, focusVisible, pointerPressed, deltaTime);
        UixTheme theme = runtime.Theme;
        UixMotion motion = theme.Motion;
        if (show)
        {
            openness.AnimateTo(1f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        }
        else
        {
            openness.SnapTo(0f);
        }
        openness.Update(deltaTime);
        float p = Math.Clamp(openness.Value, 0f, 1f) * UixOverlays.RenderOpacity;
        if (p <= 0.001f || textTexture.IsEmpty)
        {
            return;
        }

        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float keyPart = keyTexture.IsEmpty ? 0f : keyTexture.Width + KeyGap * scale;
        float w = MathF.Ceiling(textTexture.Width + keyPart + 2f * PaddingX * scale);
        float h = MathF.Ceiling(Math.Max(textTexture.Height, keyTexture.Height) + 2f * PaddingY * scale);
        var screen = new UixRect(0f, 0f, capi.Render.FrameWidth, capi.Render.FrameHeight);
        UixPopupPlacement placement = Side == UixTooltipSide.Top ? UixPopupPlacement.Top : UixPopupPlacement.Bottom;
        UixPopupPosition pos = UixPopupLayout.Place(anchor, w, h, screen, placement,
            UixFeedbackStyles.TooltipOffset * scale, UixPopupLayout.Margin * scale);
        var rest = new UixRect(UixPixel.RoundHalfUp(pos.X), UixPixel.RoundHalfUp(pos.Y), w, h);
        float animScale = 0.96f + 0.04f * p;
        (float ox, float oy) = UixPopupLayout.Origin(rest, placement, pos.Above);
        UixRect rect = UixPopupLayout.ScaleAbout(rest, ox, oy, animScale);
        float unit = scale * animScale;

        runtime.Shapes.Draw((UixFeedbackStyles.ResolvedTooltip(theme) with { Opacity = p }).ToShapeStyle(rect, theme, unit, animScale), ZDepth);
        float x = rect.X + PaddingX * unit;
        float cy = rect.CenterY;
        textTexture.RenderScaled(x, cy - textTexture.Height * animScale * 0.5f, theme.Colors.Text.MultiplyAlpha(p), ZDepth, animScale);
        if (!keyTexture.IsEmpty)
        {
            keyTexture.RenderScaled(rect.Right - (PaddingX * scale + keyTexture.Width) * animScale, cy - keyTexture.Height * animScale * 0.5f,
                theme.Colors.TextMuted.MultiplyAlpha(p), ZDepth, animScale);
        }
    }

    public void Dispose()
    {
        textTexture.Dispose();
        keyTexture.Dispose();
    }
}
