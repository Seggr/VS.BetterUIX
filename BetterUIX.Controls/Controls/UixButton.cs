using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A themed push button: variants primary / secondary / outline / ghost / danger, sizes sm / md / lg,
/// animated hover/press transitions, disabled state, keyboard activation (Enter on key down, Space on
/// key up) when focused, and a focus ring when focused via keyboard.
/// Leave the bounds' fixed width and/or height at 0 to size the button from its label and size token.
/// An optional leading <see cref="Icon"/> (0.95 x the font size, spacing step 2 before the label) is
/// supported; with an empty label the button is a square icon button (playground <c>.uix-btn--icon</c>).
/// </summary>
public class UixButton : UixElement
{
    private readonly UixTextTexture label;
    private readonly UixIconTexture iconTexture;
    private readonly UixTextTips textTips;
    private UixIcon? icon;
    private string text;
    private UixButtonVariant variant;
    private UixButtonSize size;
    private bool composed;

    public UixButton(
        ICoreClientAPI capi,
        string text,
        ActionConsumable? onClick,
        ElementBounds bounds,
        UixButtonVariant variant = UixButtonVariant.Primary,
        UixButtonSize size = UixButtonSize.Md,
        bool enabled = true)
        : base(capi, bounds, UixButtonStyles.ClassName(variant))
    {
        this.text = text ?? "";
        this.variant = variant;
        this.size = size;
        OnClick = onClick;
        label = new UixTextTexture(capi);
        iconTexture = new UixIconTexture(capi);
        textTips = new UixTextTips(capi);
        // Must be decided before the composer assigns tab indices (AddInteractiveElement reads Focusable).
        Enabled = enabled;
    }

    /// <summary>Click handler; the return value is reported to the composer as "handled".</summary>
    public ActionConsumable? OnClick { get; set; }

    /// <summary>Plays the vanilla button press sound on activation.</summary>
    public bool PlaySound { get; set; } = true;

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

    /// <summary>Leading icon (null for none). Set before composing to have it included in an auto width.</summary>
    public UixIcon? Icon
    {
        get => icon;
        set
        {
            icon = value;
            if (composed)
            {
                GenerateLabel();
            }
        }
    }

    /// <summary>
    /// Icon edge in unscaled pixels for a button size: 0.95 x the font size snapped to the §10.3 icon scale
    /// (<see cref="UixIconScale.Snap"/>; Sm 14, Md 16, Lg 20 with the default tokens, App. A D19).
    /// </summary>
    public static float IconSize(UixButtonSize size, UixTheme theme)
        => UixIconScale.Snap(UixButtonStyles.Metrics(size, theme).FontSize * UixButtonStyles.IconFontRatio);

    /// <summary>Unscaled auto width of a button with this label, icon and size. Main thread (Cairo).</summary>
    public static double MeasureWidth(string? text, UixIcon? icon, UixButtonSize size = UixButtonSize.Md, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        UixButtonMetrics metrics = UixButtonStyles.Metrics(size, theme);
        if (string.IsNullOrEmpty(text))
        {
            return icon.HasValue ? metrics.Height : UixButtonStyles.AutoWidth(0f, metrics, metrics.Height);
        }
        CairoFont font = UixFonts.Create(theme.Typography, metrics.FontSize, theme.Typography.ButtonWeight);
        float textWidth = (float)(font.GetTextExtents(text).Width / UixPixel.SafeScale(RuntimeEnv.GUIScale));
        float iconPart = icon.HasValue ? IconSize(size, theme) + theme.Spacing.Get(2) : 0f;
        return UixButtonStyles.AutoWidth(textWidth + iconPart, metrics, metrics.Height);
    }

    public UixButtonVariant Variant
    {
        get => variant;
        set
        {
            variant = value;
            StyleClass = UixButtonStyles.ClassName(value);
        }
    }

    public UixButtonSize Size
    {
        get => size;
        set
        {
            size = value;
            InvalidateStyles();
            if (composed)
            {
                GenerateLabel();
            }
        }
    }

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    private CairoFont CreateFont(UixTheme theme)
    {
        UixButtonMetrics metrics = UixButtonStyles.Metrics(size, theme);
        return UixFonts.Create(theme.Typography, metrics.FontSize, theme.Typography.ButtonWeight);
    }

    public override void BeforeCalcBounds()
    {
        UixTheme theme = CurrentTheme;
        UixButtonMetrics metrics = UixButtonStyles.Metrics(size, theme);
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = MeasureWidth(text, icon, size, theme);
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

    /// <summary>
    /// Bakes the label. A button given a fixed width narrower than its content ellipsizes the label and shows the full text in a
    /// tooltip on hover (STYLE-GUIDE §6 text fit, <see cref="UixTextFit.Label"/>, TY-06); "" when not even the ellipsis fits.
    /// </summary>
    private void GenerateLabel()
    {
        // Not disposed: see UixFonts.Create.
        UixTheme theme = CurrentTheme;
        CairoFont font = CreateFont(theme);
        UixButtonMetrics metrics = UixButtonStyles.Metrics(size, theme);
        string shown = text;
        if (Bounds.fixedWidth > 0 && text.Length > 0)
        {
            double room = Bounds.fixedWidth - 2f * metrics.PaddingX - (icon.HasValue ? IconSize(size, theme) + theme.Spacing.Get(2) : 0f);
            // + 0.5 device px: auto-sized buttons round their width up (MeasureWidth), so float noise never cuts a label that fits.
            shown = UixTextFit.Label(text, (float)Math.Max(0, room) * GuiScale + 0.5f, metrics.FontSize,
                s => (float)font.GetTextExtents(s).Width).Text;
        }
        label.Generate(shown, font);
        if (icon.HasValue)
        {
            iconTexture.Generate(icon.Value, IconSize(size, theme));
        }
    }

    protected override UixStateStyles BuildStyles(UixTheme theme)
        => UixButtonStyles.WithSizeRadius(base.BuildStyles(theme), size, theme);

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        DrawShape(runtime, visual);

        UixRect rest = LayoutRect;
        UixRect rect = visual.Translate(rest, GuiScale);
        UixColor color = visual.TextColor.MultiplyAlpha(visual.Opacity);
        bool hasIcon = icon.HasValue && !iconTexture.IsEmpty;
        textTips.Clear();
        if (label.IsEmpty)
        {
            if (hasIcon)
            {
                iconTexture.RenderCentered(rect.CenterX, rect.CenterY, color, ZDepth);
            }
            if (composed)
            {
                // A label cut to nothing (not even the ellipsis fits): the button still names itself on hover.
                textTips.Add(rest, text);
            }
            RenderTextTips(runtime, deltaTime);
            return;
        }
        float iconPart = hasIcon ? iconTexture.Size + runtime.Theme.Spacing.Get(2) * GuiScale : 0f;
        float x = UixPixel.RoundHalfUp(rect.X + (rect.Width - label.Width - iconPart) * 0.5f);
        float y = rect.Y + (rect.Height - label.Height) * 0.5f;
        if (hasIcon)
        {
            iconTexture.RenderCentered(x + iconTexture.Size * 0.5f, rect.CenterY, color, ZDepth);
        }
        label.Render(x + iconPart, y, color, ZDepth);
        // TY-06: an ellipsized label shows its full text on hover; the hit rect is the drawn label at rest (a press offset never moves it).
        textTips.AddCut(label, x + iconPart - (rect.X - rest.X), y - (rect.Y - rest.Y), text);
        RenderTextTips(runtime, deltaTime);
    }

    private void RenderTextTips(UixRuntime runtime, float deltaTime)
    {
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        textTips.Render(runtime, mx, my, IsPointerOver(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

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
        iconTexture.Dispose();
        textTips.Dispose();
    }
}
