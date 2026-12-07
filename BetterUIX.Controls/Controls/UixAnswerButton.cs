using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A full-width ghost button for a numbered choice (NPC dialogue answers): a key cap with the number at the top left (empty =
/// no cap) and the label left-aligned beside it, wrapping with a hanging indent under its own left edge. Hover / press / focus
/// as a ghost <see cref="UixButton"/>; <see cref="Muted"/> draws the label in the muted text colour (an answer already given).
/// Geometry: <see cref="UixNpcDialogueLayout.AnswerParts"/>; size the bounds with <see cref="UixNpcDialogueLayout.AnswerHeight"/>
/// and <see cref="MeasureTextHeight"/>.
/// </summary>
public class UixAnswerButton : UixElement
{
    private readonly UixTextTexture label;
    private readonly UixTextTexture number;
    private string text;
    private string keyCap;
    private bool composed;

    public UixAnswerButton(ICoreClientAPI capi, string keyCap, string text, ActionConsumable? onClick, ElementBounds bounds, bool muted = false)
        : base(capi, bounds, UixButtonStyles.ClassName(UixButtonVariant.Ghost))
    {
        this.keyCap = keyCap ?? "";
        this.text = text ?? "";
        OnClick = onClick;
        Muted = muted;
        label = new UixTextTexture(capi);
        number = new UixTextTexture(capi);
    }

    /// <summary>Click handler (pointer, Enter / Space when focused).</summary>
    public ActionConsumable? OnClick { get; set; }

    /// <summary>Plays the vanilla button press sound on activation.</summary>
    public bool PlaySound { get; set; } = true;

    /// <summary>Draws the label in the muted text colour.</summary>
    public bool Muted { get; set; }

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

    /// <summary>The key cap text ("" = no cap; the label keeps its column).</summary>
    public string KeyCap
    {
        get => keyCap;
        set
        {
            keyCap = value ?? "";
            if (composed)
            {
                Generate();
            }
        }
    }

    protected override bool IsClickable => true;

    /// <summary>Button size whose corner radius the answer uses (playground <c>uix-btn--sm</c>).</summary>
    public const UixButtonSize ButtonSize = UixButtonSize.Sm;

    protected override UixStateStyles BuildStyles(UixTheme theme)
        => UixButtonStyles.WithSizeRadius(base.BuildStyles(theme), ButtonSize, theme);

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>The label font (theme sm, body weight).</summary>
    public static CairoFont Font(UixTheme theme) => UixLabel.Font(theme, UixTextSize.Sm, null);

    /// <summary>Unscaled height of <paramref name="text"/> wrapped at <see cref="UixNpcDialogueLayout.AnswerTextWidth"/>. Main thread (Cairo).</summary>
    public static float MeasureTextHeight(string? text, UixTheme? theme = null)
        => (float)Math.Ceiling(UixLabel.Measure(text, UixTextSize.Sm, null, UixNpcDialogueLayout.AnswerTextWidth, theme ?? CurrentTheme).Height);

    /// <summary>Unscaled height of one label line.</summary>
    public static float LineHeight(UixTheme? theme = null) => (float)UixLabel.LineHeight(UixTextSize.Sm, null, theme ?? CurrentTheme);

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = UixNpcDialogueLayout.AnswerHeight(MeasureTextHeight(text), UixButtonStyles.Metrics(UixButtonSize.Md, CurrentTheme).Height);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        // Nothing baked: shapes are drawn by the SDF shader every frame.
        Bounds.CalcWorldBounds();
        Generate();
        composed = true;
    }

    private void Generate()
    {
        UixTheme theme = CurrentTheme;
        CairoFont font = Font(theme);
        (_, UixRect textBox) = UixNpcDialogueLayout.AnswerParts(new UixRect(0f, 0f, (float)Bounds.fixedWidth, (float)Bounds.fixedHeight), LineHeight(theme));
        label.Generate(text, font, Math.Max(1, (int)Math.Floor(GuiElement.scaled(textBox.Width))));
        number.Generate(keyCap, UixLabel.Font(theme, UixTextSize.Xs, theme.Typography.ButtonWeight));
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        DrawShape(runtime, visual);
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        UixRect rect = visual.Translate(LayoutRect, scale);
        (UixRect cap, UixRect textBox) = UixNpcDialogueLayout.AnswerParts(
            new UixRect(rect.X / scale, rect.Y / scale, rect.Width / scale, rect.Height / scale), LineHeight(theme));
        float opacity = visual.Opacity;
        if (keyCap.Length > 0)
        {
            var capRect = new UixRect(cap.X * scale, cap.Y * scale, cap.Width * scale, cap.Height * scale);
            UixVisual chip = UixKeyHintStyles.Chip(theme);
            runtime.Shapes.Draw(chip.ToShapeStyle(capRect, theme, scale), ZDepth);
            if (!number.IsEmpty)
            {
                number.Render(UixPixel.RoundHalfUp(capRect.CenterX - number.Width * 0.5f), UixPixel.RoundHalfUp(capRect.CenterY - number.Height * 0.5f),
                    theme.Colors.Text.MultiplyAlpha(opacity), ZDepth);
            }
        }
        if (!label.IsEmpty)
        {
            UixColor color = (Muted ? theme.Colors.TextMuted : visual.TextColor).MultiplyAlpha(opacity);
            label.Render(UixPixel.RoundHalfUp(textBox.X * scale), UixPixel.RoundHalfUp(textBox.Y * scale), color, ZDepth);
        }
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
        number.Dispose();
    }
}
