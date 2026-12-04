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
/// motion-fast (fade, scale 0.96 to 1) and disappears at once, like the playground.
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

    private const float ZOffset = 300f;
    private const float PaddingX = 8f;
    private const float PaddingY = 4f;
    private const float KeyGap = 8f;

    private readonly UixTooltipTimer timer = new();
    private readonly AnimatedValue<float> openness = AnimatedValue.Float(0f);
    private readonly UixTextTexture textTexture;
    private readonly UixTextTexture keyTexture;
    private readonly GuiComposer? composer;
    private readonly string? targetKey;
    private GuiElement? target;
    private string text;
    private bool composed;

    /// <param name="target">The element the tooltip describes.</param>
    public UixTooltip(ICoreClientAPI capi, GuiElement target, string text, string? keyHint = null, UixTooltipSide side = UixTooltipSide.Top)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        this.target = target ?? throw new ArgumentNullException(nameof(target));
        this.text = text ?? "";
        KeyHint = keyHint;
        Side = side;
        textTexture = new UixTextTexture(capi);
        keyTexture = new UixTextTexture(capi);
    }

    /// <param name="composer">The composer holding the target; the target is looked up by <paramref name="targetKey"/> when composing.</param>
    public UixTooltip(ICoreClientAPI capi, GuiComposer composer, string targetKey, string text, string? keyHint = null, UixTooltipSide side = UixTooltipSide.Top)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        this.composer = composer ?? throw new ArgumentNullException(nameof(composer));
        this.targetKey = targetKey ?? throw new ArgumentNullException(nameof(targetKey));
        this.text = text ?? "";
        KeyHint = keyHint;
        Side = side;
        textTexture = new UixTextTexture(capi);
        keyTexture = new UixTextTexture(capi);
    }

    public UixTooltipSide Side { get; set; }

    /// <summary>Keyboard shortcut shown after the text (muted, xs), or null.</summary>
    public string? KeyHint { get; }

    public GuiElement? Target => target;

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

    /// <summary>Whether the tooltip is showing.</summary>
    public bool IsShowing => timer.IsVisible;

    public override double DrawOrder => TooltipDrawOrder;

    public override bool Focusable => false;

    public override bool IsPositionInside(int posX, int posY) => false;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        if (target is null && composer is not null && targetKey is not null)
        {
            target = composer.GetElement(targetKey);
        }
        Generate();
        composed = true;
    }

    private void Generate()
    {
        UixTheme theme = CurrentTheme;
        UixTypography t = theme.Typography;
        float scale = RuntimeEnv.GUIScale;
        keyTexture.Generate(KeyHint ?? "", UixFonts.Create(t, t.Sizes.Xs, t.BodyWeight));
        float keyPart = keyTexture.IsEmpty ? 0f : keyTexture.Width + KeyGap * scale;
        int wrap = Math.Max(1, (int)Math.Floor((UixFeedbackStyles.TooltipMaxWidth - 2f * PaddingX) * scale - keyPart));
        textTexture.Generate(text, UixFonts.Create(t, t.Sizes.Sm, t.BodyWeight), wrap);
    }

    /// <summary>Hides the tooltip until the pointer leaves the target and focus goes.</summary>
    public void Dismiss() => timer.Dismiss();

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
        bool show = timer.Update(hovered, focus, api.Input.MouseButton.Left, deltaTime);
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

        float scale = RuntimeEnv.GUIScale;
        float keyPart = keyTexture.IsEmpty ? 0f : keyTexture.Width + KeyGap * scale;
        float w = MathF.Ceiling(textTexture.Width + keyPart + 2f * PaddingX * scale);
        float h = MathF.Ceiling(Math.Max(textTexture.Height, keyTexture.Height) + 2f * PaddingY * scale);
        var anchor = new UixRect((float)t.Bounds.renderX, (float)t.Bounds.renderY, (float)t.Bounds.OuterWidth, (float)t.Bounds.OuterHeight);
        var screen = new UixRect(0f, 0f, api.Render.FrameWidth, api.Render.FrameHeight);
        UixPopupPlacement placement = Side == UixTooltipSide.Top ? UixPopupPlacement.Top : UixPopupPlacement.Bottom;
        UixPopupPosition pos = UixPopupLayout.Place(anchor, w, h, screen, placement,
            UixFeedbackStyles.TooltipOffset * scale, UixPopupLayout.Margin * scale);
        var rest = new UixRect(MathF.Round(pos.X), MathF.Round(pos.Y), w, h);
        float animScale = 0.96f + 0.04f * p;
        (float ox, float oy) = UixPopupLayout.Origin(rest, placement, pos.Above);
        UixRect rect = UixPopupLayout.ScaleAbout(rest, ox, oy, animScale);
        float z = 50f + ZOffset;
        float unit = scale * animScale;

        runtime.Shapes.Draw((UixFeedbackStyles.Tooltip(theme) with { Opacity = p }).ToShapeStyle(rect, theme, unit), z);
        float x = rect.X + PaddingX * unit;
        float cy = rect.CenterY;
        textTexture.RenderScaled(x, cy - textTexture.Height * animScale * 0.5f, theme.Colors.Text.MultiplyAlpha(p), z, animScale);
        if (!keyTexture.IsEmpty)
        {
            keyTexture.RenderScaled(rect.Right - (PaddingX * scale + keyTexture.Width) * animScale, cy - keyTexture.Height * animScale * 0.5f,
                theme.Colors.TextMuted.MultiplyAlpha(p), z, animScale);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        textTexture.Dispose();
        keyTexture.Dispose();
    }
}
