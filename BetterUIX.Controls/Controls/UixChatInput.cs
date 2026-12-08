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
/// The chat input (gap G6) that IS a vanilla <see cref="GuiElementChatInput"/>: <c>GetChatInput("chatinput")</c> (a hard cast), text editing,
/// selection, clipboard, <c>SetValue</c> / <c>SetCaretPos</c> / <c>GetText</c>, the chat's own key handling (history up / down, Enter, the
/// <c>chatkeydownpre</c> / <c>chatkeydownpost</c> event bus) and tab order (add it first so <c>FocusElement(0)</c> still finds it) stay vanilla's.
/// Only the drawing changes: the element's bounds are the editable text area; the <see cref="UixChatStyles.InputClass"/> chrome is drawn around
/// it (<see cref="ChromeInsets"/>; focused = active state), the <see cref="UixChatStyles.InputGroupClass"/> chip shows the target group
/// (<see cref="GroupLabel"/>) in the lane right of the text, and the caret is the themed one. Vanilla's two static lines and white focus
/// highlight are not drawn. Chrome, chip and caret follow <see cref="AlphaSource"/> (the chat composer's fade, gap G7); the typed text is not
/// faded (vanilla does not fade it either). Without a running <see cref="UixRuntime"/> at compose time vanilla draws.
/// </summary>
public class UixChatInput : GuiElementChatInput
{
    private readonly UixCaret caret = new();
    private readonly UixTextTexture chipLabel;
    private string? chipText;
    private UixTheme? chipTheme;
    private float chipScale;
    private bool themed;

    /// <param name="capi">The client API.</param>
    /// <param name="bounds">The editable text area (<see cref="UixChatLayout.InputText"/>).</param>
    /// <param name="onTextChanged">Vanilla's text changed handler.</param>
    /// <param name="font">The text font (its colour is the typed text's: <see cref="UixChatStyles.InputClass"/> text colour).</param>
    public UixChatInput(ICoreClientAPI capi, ElementBounds bounds, Action<string> onTextChanged, CairoFont font)
        : base(capi, bounds, onTextChanged)
    {
        Font = font ?? throw new ArgumentNullException(nameof(font));
        chipLabel = new UixTextTexture(capi);
        OnCaretPositionChanged = (_, _) => caret.Restart();
    }

    /// <summary>The chrome around the text area in unscaled pixels (left, top, right, bottom).</summary>
    public (float Left, float Top, float Right, float Bottom) ChromeInsets { get; set; }

    /// <summary>Width (unscaled) of the target group chip lane right of the text; 0 = no chip.</summary>
    public float ChipLane { get; set; }

    /// <summary>The target group shown in the chip (read every frame; null / empty = no chip).</summary>
    public Func<string?>? GroupLabel { get; set; }

    /// <summary>The chip label font (white: tinted with the chip's text colour).</summary>
    public CairoFont? ChipFont { get; set; }

    /// <summary>The fade factor (0..1) applied to the chrome, chip and caret (the chat composer's alpha); null = opaque.</summary>
    public Func<float>? AlphaSource { get; set; }

    /// <summary>Ortho depth of the themed drawing.</summary>
    public float ZDepth { get; set; } = 50f;

    /// <summary>True when the themed drawing is in use.</summary>
    public bool IsThemed => themed;

    public override void ComposeTextElements(Context ctx, ImageSurface surface)
    {
        themed = UixRuntime.Current is not null;
        if (!themed)
        {
            base.ComposeTextElements(ctx, surface);
            return;
        }
        // Vanilla strokes two lines into the composer's static texture; let it draw into a throwaway surface instead (it also builds the
        // highlight texture and the text texture).
        using var scratch = new ImageSurface(Format.Argb32, 1, 1);
        using var scratchCtx = new Context(scratch);
        base.ComposeTextElements(scratchCtx, scratch);
    }

    public override void OnFocusGained()
    {
        base.OnFocusGained();
        caret.Restart();
    }

    /// <summary>The chrome rectangle in render pixels.</summary>
    public UixRect ChromeRect()
    {
        float s = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        (float l, float t, float r, float b) = ChromeInsets;
        return new UixRect(
            (float)Bounds.renderX - l * s,
            (float)Bounds.renderY - t * s,
            (float)Bounds.OuterWidth + (l + r) * s,
            (float)Bounds.OuterHeight + (t + b) * s);
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null || !themed)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        bool focused = hasFocus;
        float caretOpacity;
        try
        {
            UixTheme theme = runtime.Theme;
            float alpha = AlphaSource is { } source ? Math.Clamp(source(), 0f, 1f) : 1f;
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            UixInteractionState state = !enabled ? UixInteractionState.Disabled : focused ? UixInteractionState.Active : UixInteractionState.Normal;
            UixVisual chrome = UixChatStyles.Fade(UixStyleRegistry.Resolve(UixChatStyles.InputClass, theme).Resolve(state), alpha);
            UixRect chromeRect = ChromeRect();
            runtime.Shapes.Draw(chrome.ToShapeStyle(chromeRect, theme, scale), ZDepth);
            DrawChip(runtime, theme, chromeRect, alpha, scale);
            caretOpacity = chrome.Opacity;
        }
        catch (Exception ex)
        {
            ThemedDrawingFailed(ex);
            base.RenderInteractiveElements(deltaTime);
            return;
        }

        // Hide focus from the vanilla renderer: it would draw the white highlight and its own caret.
        hasFocus = false;
        try
        {
            base.RenderInteractiveElements(deltaTime);
        }
        finally
        {
            hasFocus = focused;
            if (api.Render.ScissorStack.Count > 0)
            {
                // Vanilla switched the scissor test off: restore an enclosing clip (showcase scroll view; the game's chat has none).
                UixScissor.Reapply(api);
            }
        }
        if (focused && caret.Advance(deltaTime))
        {
            try
            {
                DrawCaret(caretOpacity);
            }
            catch (Exception ex)
            {
                ThemedDrawingFailed(ex);
            }
        }
    }

    /// <summary>The themed drawing threw: draw vanilla from now on (log once). The typed text keeps working either way.</summary>
    private void ThemedDrawingFailed(Exception ex)
    {
        themed = false;
        api.Logger.Error("[BetterUIX] The themed chat input failed; drawing it like vanilla: {0}", ex);
    }

    /// <summary>The whole chrome (text area, padding and chip lane) counts as the input: a click there focuses it (vanilla's OnMouseUp).</summary>
    public override bool IsPositionInside(int posX, int posY)
    {
        if (!themed)
        {
            return base.IsPositionInside(posX, posY);
        }
        float s = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        (float l, float t, float r, float b) = ChromeInsets;
        double x = Bounds.absX - l * s;
        double y = Bounds.absY - t * s;
        return posX >= x && posX <= x + Bounds.OuterWidth + (l + r) * s && posY >= y && posY <= y + Bounds.OuterHeight + (t + b) * s;
    }

    private void DrawChip(UixRuntime runtime, UixTheme theme, UixRect chromeRect, float alpha, float scale)
    {
        string? text = GroupLabel?.Invoke();
        if (ChipLane <= 0f || string.IsNullOrEmpty(text) || ChipFont is null)
        {
            return;
        }
        // Keyed on the GUI scale too: the text texture is rasterised at the current scale.
        if (!string.Equals(text, chipText, StringComparison.Ordinal) || !ReferenceEquals(theme, chipTheme) || chipScale != scale)
        {
            chipText = text;
            chipTheme = theme;
            chipScale = scale;
            chipLabel.Generate(text, ChipFont);
        }
        if (chipLabel.IsEmpty)
        {
            return;
        }
        UixRect chip = UixChatLayout.Chip(chromeRect, chipLabel.Width, ChipLane, scale);
        if (chip.Width <= 0f)
        {
            return;
        }
        UixVisual v = UixChatStyles.Fade(UixStyleRegistry.Resolve(UixChatStyles.InputGroupClass, theme).Normal, alpha);
        runtime.Shapes.Draw(v.ToShapeStyle(chip, theme, scale), ZDepth);
        float pad = UixChatLayout.ChipPaddingX * scale;
        UixScissor.Push(api, new UixRect(chip.X + pad * 0.5f, chip.Y, MathF.Max(0f, chip.Width - pad), chip.Height));
        try
        {
            float x = UixPixel.RoundHalfUp(chip.X + MathF.Max(pad, (chip.Width - chipLabel.Width) * 0.5f));
            float y = UixPixel.RoundHalfUp(chip.Y + (chip.Height - chipLabel.Height) * 0.5f);
            chipLabel.Render(x, y, v.TextColor.MultiplyAlpha(v.Opacity), ZDepth);
        }
        finally
        {
            UixScissor.Pop(api);
        }
    }

    private void DrawCaret(float opacity)
    {
        // Same geometry as the vanilla caret (GuiElementEditableTextBase.SetCaretPos / RenderInteractiveElements).
        string line = lines.Count > 0 ? lines[0] : "";
        int pos = Math.Clamp(CaretPosInLine, 0, line.Length);
        double caretX = Font.GetTextExtents(line.Substring(0, pos)).XAdvance;
        double leftOffset = Math.Max(0.0, caretX - Bounds.InnerWidth);
        if (caretX - leftOffset >= Bounds.InnerWidth + 1)
        {
            return;
        }
        double fontHeight = Font.GetFontExtents().Height;
        double top = Math.Max(0.0, Bounds.OuterHeight - fontHeight) / 2.0;
        (float offset, float height) = UixCaret.Shorten(fontHeight);
        UixCaret.Draw(
            (float)(Bounds.renderX + caretX + scaled(1.5) - leftOffset),
            (float)(Bounds.renderY + top) + offset,
            height, opacity, ZDepth + 0.5f);
    }

    public override void Dispose()
    {
        base.Dispose();
        chipLabel.Dispose();
    }
}
