using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>Colour role of a <see cref="UixIconView"/>.</summary>
public enum UixIconTone
{
    Text,
    Muted,
    Primary,
    Success,
    Warning,
    Danger,
}

/// <summary>A standalone themed icon (title bars, list rows, decorations). Width / height 0 = the icon size.</summary>
public class UixIconView : UixElement
{
    private readonly UixIconTexture texture;
    private readonly float size;
    private readonly bool usesClassColor;
    private UixIcon icon;
    private bool composed;

    /// <param name="styleClass">When set, the icon takes this style class's text colour (e.g. <c>currency</c>) instead of <paramref name="tone"/>.</param>
    public UixIconView(ICoreClientAPI capi, UixIcon icon, ElementBounds bounds, float size = 16f, UixIconTone tone = UixIconTone.Muted,
        string? styleClass = null)
        : base(capi, bounds, styleClass ?? UixSelectionStyles.NavClass)
    {
        usesClassColor = styleClass is not null;
        this.icon = icon;
        this.size = Math.Max(1f, size);
        Tone = tone;
        texture = new UixIconTexture(capi);
    }

    public UixIconTone Tone { get; set; }

    public UixIcon Icon
    {
        get => icon;
        set
        {
            icon = value;
            if (composed)
            {
                texture.Generate(icon, size);
            }
        }
    }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = size;
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = size;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        texture.Generate(icon, size);
        composed = true;
    }

    /// <summary>The colour of an icon tone.</summary>
    public static UixColor ColorOf(UixIconTone tone, UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return tone switch
        {
            UixIconTone.Text => c.Text,
            UixIconTone.Primary => c.Primary,
            UixIconTone.Success => UixFeedbackStyles.ToneIconColor(c, UixFeedbackTone.Success),
            UixIconTone.Warning => UixFeedbackStyles.ToneIconColor(c, UixFeedbackTone.Warning),
            UixIconTone.Danger => UixFeedbackStyles.ToneIconColor(c, UixFeedbackTone.Danger),
            _ => c.TextMuted,
        };
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixRect r = LayoutRect;
        UixColor color = usesClassColor ? visual.TextColor : ColorOf(Tone, runtime.Theme.Colors);
        texture.RenderCentered(r.CenterX, r.CenterY, color.MultiplyAlpha(visual.Opacity), ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        texture.Dispose();
    }
}

/// <summary>
/// A badge (playground <c>.uix-badge</c>): a 22px pill with xs button-weight text, an optional leading
/// 12px icon or 6px status dot. Variants: primary, secondary, outline, tinted info / success / warning /
/// danger (tone 18% fill, 45% border, text mixed towards white) and <see cref="UixBadgeVariant.Count"/>
/// (an 18px neutral count pill, surface-raised with muted text, ringed with the surface, for anchoring on a button's top-right corner:
/// see <see cref="CountPosition"/>). Width / height 0 = content size. Not interactive.
/// </summary>
public class UixBadge : UixElement
{
    private readonly UixTextTexture label;
    private readonly UixIconTexture iconTexture;
    private readonly UixBadgeVariant variant;
    private readonly UixIcon? icon;
    private readonly bool dot;
    private string text;
    private bool composed;

    public UixBadge(ICoreClientAPI capi, string text, ElementBounds bounds, UixBadgeVariant variant = UixBadgeVariant.Primary,
        UixIcon? icon = null, bool dot = false)
        : base(capi, bounds, UixFeedbackStyles.BadgeClass(variant))
    {
        this.text = text ?? "";
        this.variant = variant;
        this.icon = icon;
        this.dot = dot;
        label = new UixTextTexture(capi);
        iconTexture = new UixIconTexture(capi);
    }

    public UixBadgeVariant Variant => variant;

    /// <summary>Badge text; changing it keeps the composed width (size count badges for their widest text).</summary>
    public string Text
    {
        get => text;
        set
        {
            text = value ?? "";
            if (composed)
            {
                label.Generate(text, Font(CurrentTheme));
            }
        }
    }

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>The badge font: xs, button family and weight.</summary>
    public static CairoFont Font(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixFonts.Create(theme.Typography, theme.Typography.Sizes.Xs, theme.Typography.ButtonWeight);
    }

    /// <summary>Unscaled content size of a badge. Main thread (Cairo).</summary>
    public static (double Width, double Height) Measure(string? text, UixBadgeVariant variant = UixBadgeVariant.Primary,
        bool hasIcon = false, bool dot = false, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        bool count = variant == UixBadgeVariant.Count;
        float height = count ? UixFeedbackStyles.CountBadgeHeight : UixFeedbackStyles.BadgeHeight;
        float padX = count ? UixFeedbackStyles.CountBadgePaddingX : theme.Spacing.Get(2);
        double textWidth = string.IsNullOrEmpty(text) ? 0 : UixTextTexture.Measure(text, Font(theme)).Width / (double)UixPixel.SafeScale(RuntimeEnv.GUIScale);
        double lead = (hasIcon ? UixFeedbackStyles.BadgeIconSize : 0) + (dot ? UixFeedbackStyles.BadgeDotSize : 0);
        double content = textWidth + lead + (lead > 0 && textWidth > 0 ? UixFeedbackStyles.BadgeGap : 0);
        double width = Math.Ceiling(2 * padX + content);
        return (count ? Math.Max(UixFeedbackStyles.CountBadgeMinWidth, width) : width, height);
    }

    /// <summary>
    /// Top-left of a count badge of <paramref name="badgeWidth"/> anchored on the top-right corner of
    /// <paramref name="anchor"/> (fixed x, y, width; unscaled): 7px up and out, like the playground's
    /// <c>.uix-badge-anchor</c>.
    /// </summary>
    public static (double X, double Y) CountPosition(double anchorX, double anchorY, double anchorWidth, double badgeWidth)
        => (anchorX + anchorWidth + UixFeedbackStyles.CountBadgeOffset - badgeWidth, anchorY - UixFeedbackStyles.CountBadgeOffset);

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedWidth > 0 && Bounds.fixedHeight > 0)
        {
            return;
        }
        (double w, double h) = Measure(text, variant, icon.HasValue, dot);
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = w;
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = h;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        label.Generate(text, Font(CurrentTheme));
        if (icon.HasValue)
        {
            iconTexture.Generate(icon.Value, UixFeedbackStyles.BadgeIconSize);
        }
        composed = true;
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        if (variant == UixBadgeVariant.Count)
        {
            float ring = UixFeedbackStyles.CountBadgeRing * scale;
            // The ring cuts the pill out of its anchor: the surface colour (CO-06: the neutral pill itself is surface-raised).
            runtime.Shapes.Draw(
                UixShapeStyle.Solid(rect.Inflate(ring), runtime.Theme.Colors.Surface, rect.Height * 0.5f + ring) with { Opacity = visual.Opacity },
                ZDepth);
        }
        DrawShape(runtime, visual);

        UixColor color = visual.TextColor.MultiplyAlpha(visual.Opacity);
        float gap = UixFeedbackStyles.BadgeGap * scale;
        float lead = 0f;
        if (icon.HasValue)
        {
            lead += UixFeedbackStyles.BadgeIconSize * scale;
        }
        if (dot)
        {
            lead += UixFeedbackStyles.BadgeDotSize * scale;
        }
        float content = lead + label.Width + (lead > 0f && !label.IsEmpty ? gap : 0f);
        float x = UixPixel.RoundHalfUp(rect.CenterX - content * 0.5f);
        float cy = rect.CenterY;
        if (dot)
        {
            float d = UixFeedbackStyles.BadgeDotSize * scale;
            runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(x, cy - d * 0.5f, d, d), color, d * 0.5f), ZDepth);
            x += d;
        }
        if (icon.HasValue)
        {
            float s = UixFeedbackStyles.BadgeIconSize * scale;
            iconTexture.RenderCentered(x + s * 0.5f, cy, color, ZDepth);
            x += s;
        }
        if (!label.IsEmpty)
        {
            label.Render(x + (lead > 0f ? gap : 0f), cy - label.Height * 0.5f, color, ZDepth);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        label.Dispose();
        iconTexture.Dispose();
    }
}

/// <summary>
/// A chip (playground <c>.uix-chip</c>, TODO-0033): a pill with an optional leading icon and sm text.
/// Static by default; <see cref="Selectable"/> makes it a filter chip (click / Enter / Space toggles,
/// primary-tinted when selected, aria-pressed) and <see cref="Removable"/> adds a trailing remove button
/// (click it, or Delete / Backspace while the chip has focus) that hides the chip and raises
/// <see cref="OnRemoved"/>. Sizes md (26px) and sm (22px), both sm text. Width / height 0 = content size.
/// </summary>
public class UixChip : UixElement
{
    private readonly UixTextTexture label;
    private readonly UixIconTexture iconTexture;
    private readonly UixIconTexture removeIcon;
    private readonly AnimatedValue<float> removeHover = AnimatedValue.Float(0f);
    private string text;
    private readonly UixIcon? icon;
    private readonly UixChipSize size;
    private readonly bool selectable;
    private readonly bool removable;
    private bool selected;
    private bool removePressed;
    private bool labelComposed;
    private string? labelTipText;
    private UixTooltipPresenter? labelTip;

    public UixChip(ICoreClientAPI capi, string text, ElementBounds bounds, UixIcon? icon = null, UixChipSize size = UixChipSize.Md,
        bool selectable = false, bool selected = false, bool removable = false, bool enabled = true)
        : base(capi, bounds, selectable && selected ? UixFeedbackStyles.ChipSelectedClass : UixFeedbackStyles.ChipClass)
    {
        this.text = text ?? "";
        this.icon = icon;
        this.size = size;
        this.selectable = selectable;
        this.selected = selectable && selected;
        this.removable = removable;
        label = new UixTextTexture(capi);
        iconTexture = new UixIconTexture(capi);
        removeIcon = new UixIconTexture(capi);
        // Before the composer assigns tab indices (Focusable reads IsClickable and Enabled).
        Enabled = enabled;
    }

    public bool Selectable => selectable;

    public bool Removable => removable;

    /// <summary>Selected state of a filter chip (setting it does not raise <see cref="OnToggled"/>).</summary>
    public bool Selected
    {
        get => selected;
        set
        {
            if (!selectable || value == selected)
            {
                return;
            }
            selected = value;
            StyleClass = selected ? UixFeedbackStyles.ChipSelectedClass : UixFeedbackStyles.ChipClass;
        }
    }

    /// <summary>The chip's text.</summary>
    public string Text => text;

    /// <summary>
    /// Changes the text (e.g. a count on a filter chip). The label is re-baked at once when the chip is composed (main thread); the
    /// bounds stay, so size the chip for the widest text it will show.
    /// </summary>
    public void SetText(string? value)
    {
        string next = value ?? "";
        if (next == text)
        {
            return;
        }
        text = next;
        if (labelComposed)
        {
            GenerateLabel(CurrentTheme);
        }
    }

    /// <summary>
    /// Unscaled room for the label inside a chip of fixed width <paramref name="width"/> (padding, icon and remove button taken off);
    /// infinity when the width is not set (content size).
    /// </summary>
    private float LabelRoom(UixTheme theme, double width)
    {
        if (!(width > 0))
        {
            return float.PositiveInfinity;
        }
        (float left, float right) = UixFeedbackStyles.ChipPadding(size, theme);
        double room = width - left - right;
        if (icon.HasValue)
        {
            room -= UixFeedbackStyles.ChipIconSize + UixFeedbackStyles.ChipGap;
        }
        if (removable)
        {
            room -= UixFeedbackStyles.ChipGap + RemoveSize(size) - (size == UixChipSize.Md ? 4 : 0);
        }
        return (float)Math.Max(0, room);
    }

    /// <summary>
    /// Bakes the label. A chip given a fixed width narrower than its content (e.g. a filter row sharing its width) ellipsizes the label
    /// and shows the full text in a tooltip on hover (STYLE-GUIDE §6 text fit, <see cref="UixTextFit.Label"/>, TY-06).
    /// </summary>
    private void GenerateLabel(UixTheme theme)
    {
        CairoFont font = Font(theme, size);
        float room = LabelRoom(theme, Bounds.fixedWidth);
        UixFittedText fit = float.IsFinite(room)
            // + 0.5 device px: content-sized chips round their width up (Measure), so float noise never cuts a label that fits.
            ? UixTextFit.Label(text, room * GuiScale + 0.5f, theme.Typography.Sizes.Sm, s => UixTextTexture.Measure(s, font).Width)
            : new UixFittedText(text, theme.Typography.Sizes.Sm, false, null);
        label.Generate(fit.Text, font);
        if (!string.Equals(labelTipText, fit.Tooltip, StringComparison.Ordinal))
        {
            labelTip?.Dispose();
            labelTip = fit.Tooltip is null ? null : new UixTooltipPresenter(api, fit.Tooltip);
            labelTipText = fit.Tooltip;
        }
    }

    /// <summary>Raised with the new state after the user toggled a filter chip.</summary>
    public Action<bool>? OnToggled { get; set; }

    /// <summary>Raised after the user removed the chip (it is hidden first).</summary>
    public Action? OnRemoved { get; set; }

    protected override bool IsClickable => selectable || removable;

    /// <summary>The pressed chip moves 1 px (ST-01), the hit area stays on the rest rect.</summary>
    protected override bool HitFollowsOffset => false;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    private static CairoFont Font(UixTheme theme, UixChipSize size)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight); // both sizes sm: chip labels are essential (TY-03, D5)

    private static float RemoveSize(UixChipSize size) => size == UixChipSize.Sm ? UixFeedbackStyles.ChipRemoveSizeSm : UixFeedbackStyles.ChipRemoveSize;

    /// <summary>Unscaled size of a chip. Main thread (Cairo).</summary>
    public static (double Width, double Height) Measure(string? text, bool hasIcon = false, bool removable = false,
        UixChipSize size = UixChipSize.Md, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        (float left, float right) = UixFeedbackStyles.ChipPadding(size, theme);
        double textWidth = string.IsNullOrEmpty(text) ? 0 : UixTextTexture.Measure(text, Font(theme, size)).Width / (double)UixPixel.SafeScale(RuntimeEnv.GUIScale);
        double w = left + right + textWidth;
        if (hasIcon)
        {
            w += UixFeedbackStyles.ChipIconSize + UixFeedbackStyles.ChipGap;
        }
        if (removable)
        {
            // md: the remove button sits in a -4px right margin.
            w += UixFeedbackStyles.ChipGap + RemoveSize(size) - (size == UixChipSize.Md ? 4 : 0);
        }
        return (Math.Ceiling(w), UixFeedbackStyles.ChipHeight(size));
    }

    protected override UixStateStyles BuildStyles(UixTheme theme)
    {
        UixStateStyles s = base.BuildStyles(theme);
        // Hover lightens the border of interactive (button) chips only.
        return selectable ? s : s with { Hover = s.Normal, Active = s.Normal };
    }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedWidth > 0 && Bounds.fixedHeight > 0)
        {
            return;
        }
        (double w, double h) = Measure(text, icon.HasValue, removable, size);
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = w;
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = h;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        GenerateLabel(theme);
        labelComposed = true;
        if (icon.HasValue)
        {
            iconTexture.Generate(icon.Value, UixFeedbackStyles.ChipIconSize);
        }
        if (removable)
        {
            removeIcon.Generate(UixIcon.Close, UixMenuMetrics.ChipRemoveIconSize, UixMenuMetrics.ChipRemoveStroke);
        }
    }

    /// <summary>The remove button's rectangle (render pixels).</summary>
    private UixRect RemoveRect()
    {
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        float s = RemoveSize(size) * scale;
        float right = rect.Right - ((size == UixChipSize.Sm ? UixFeedbackStyles.ChipSmPaddingRight : CurrentTheme.Spacing.Get(2.5f) - 4f) * scale);
        return new UixRect(right - s, rect.CenterY - s * 0.5f, s, s);
    }

    private bool InRemove(int x, int y)
    {
        if (!removable)
        {
            return false;
        }
        UixRect r = RemoveRect();
        return x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom;
    }

    public override string MouseOverCursor
        => Enabled && (selectable || InRemove(api.Input.MouseX, api.Input.MouseY)) ? "linkselect" : null!;

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (Enabled && args.Button == EnumMouseButton.Left && InRemove(args.X, args.Y))
        {
            removePressed = true;
            args.Handled = true;
            return;
        }
        if (!selectable)
        {
            return;
        }
        base.OnMouseDownOnElement(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (removePressed)
        {
            removePressed = false;
            args.Handled = true;
            if (InRemove(args.X, args.Y))
            {
                Remove();
            }
            return;
        }
        base.OnMouseUp(capi, args);
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (hasFocus && Enabled && removable && args.KeyCode is (int)GlKeys.Delete or (int)GlKeys.BackSpace)
        {
            args.Handled = true;
            Remove();
            return;
        }
        if (!selectable)
        {
            return;
        }
        base.OnKeyDown(capi, args);
    }

    public override void OnKeyUp(ICoreClientAPI capi, KeyEvent args)
    {
        if (selectable)
        {
            base.OnKeyUp(capi, args);
        }
    }

    /// <summary>
    /// Single-select mode of a filter chip group (radio semantics): activating the selected chip keeps it selected and raises nothing;
    /// the caller deselects the group's other chips in <see cref="OnToggled"/>.
    /// </summary>
    public bool Exclusive { get; set; }

    protected override void OnActivated()
    {
        if (!Enabled || !selectable || (Exclusive && selected))
        {
            return;
        }
        api.Gui.PlaySound("menubutton_press");
        Selected = !selected;
        OnToggled?.Invoke(selected);
    }

    /// <summary>Hides the chip and raises <see cref="OnRemoved"/> (as if the user removed it).</summary>
    public void Remove()
    {
        if (!Visible)
        {
            return;
        }
        api.Gui.PlaySound("menubutton_press");
        Visible = false;
        OnRemoved?.Invoke();
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        DrawShape(runtime, visual);
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        float scale = GuiScale;
        UixRect rest = LayoutRect;
        // ST-01: the content follows the pressed body (OffsetY +1, whole px); hit-testing keeps the rest rect.
        float dy = visual.OffsetPx(scale);
        UixRect rect = rest.Offset(0f, dy);
        UixColor color = visual.TextColor.MultiplyAlpha(visual.Opacity);
        float x = rect.X + UixFeedbackStyles.ChipPadding(size, theme).Left * scale;
        if (icon.HasValue)
        {
            float s = UixFeedbackStyles.ChipIconSize * scale;
            iconTexture.RenderCentered(x + s * 0.5f, rect.CenterY, color, ZDepth);
            x += s + UixFeedbackStyles.ChipGap * scale;
        }
        label.Render(x, rect.CenterY - label.Height * 0.5f, color, ZDepth);
        // A cut label shows its full text on hover (the chip's own hit rect, the same one clicks use).
        labelTip?.Render(runtime, rest, IsPointerOver(api.Input.MouseX, api.Input.MouseY), false, UixSafeApi.IsLeftMouseDown(api), deltaTime);

        if (!removable)
        {
            return;
        }
        UixMotion motion = theme.Motion;
        bool hot = Enabled && IsPointerOver(api.Input.MouseX, api.Input.MouseY) && InRemove(api.Input.MouseX, api.Input.MouseY);
        removeHover.AnimateTo(hot ? 1f : 0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        removeHover.Update(deltaTime);
        UixRect r = RemoveRect().Offset(0f, dy);
        float h = removeHover.Value;
        if (h > 0.001f)
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(r, UixSelectionStyles.ChipRemoveHover(c).MultiplyAlpha(h), r.Width * 0.5f) with { Opacity = visual.Opacity }, ZDepth);
        }
        // CO-04 (STYLE-GUIDE 4.4): disabled, the chip fades to .5 (its text label passes) but the muted remove mark only to
        // label.muted's Disabled opacity (.6), rescaled from the chip's fade so it animates with it.
        float removeOpacity = Enabled
            ? visual.Opacity
            : UixFormStyles.DisabledMutedFade(visual.Opacity, ResolveStyles(theme).Disabled.Opacity,
                UixStyleRegistry.Resolve(UixFormStyles.LabelMutedClass, theme).Disabled.Opacity);
        removeIcon.RenderCentered(r.CenterX, r.CenterY, UixColor.Lerp(c.TextMuted, c.Text, h).MultiplyAlpha(removeOpacity), ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        label.Dispose();
        iconTexture.Dispose();
        removeIcon.Dispose();
        labelTip?.Dispose();
        labelTip = null;
    }
}
