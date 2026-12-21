using System;
using System.Reflection;
using BetterUIX.Controls.Rendering;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The rich text of the main menu's greeting box and the height it needs: its line count depends on the language, the font and the GUI
/// scale, so the box is made from it (<see cref="UixMainMenuScreenLayout.FitGreeting"/>). Cairo only, no GL; main thread.
/// </summary>
public static class UixGreetingText
{
    /// <summary><c>RichTextComponent.linebreak</c>: protected, taken from the loaded language in the constructor.</summary>
    private static readonly FieldInfo? LineBreak = typeof(RichTextComponent).GetField("linebreak", BindingFlags.Instance | BindingFlags.NonPublic) is { } field
        && field.FieldType == typeof(EnumLinebreakBehavior) ? field : null;

    /// <summary>
    /// The components of <paramref name="vtml"/> for a box <paramref name="width"/> wide (unscaled), and the unscaled bottom of the last line
    /// that shows something (the game's text ends with a line break). A text with a word wider than the box (Chinese: no spaces, and the
    /// game wraps at spaces) wraps after any character instead: the game lets such a word run out of the box or loses a character of it.
    /// </summary>
    public static (RichTextComponentBase[] Components, float Height) Create(ICoreClientAPI api, string vtml, CairoFont font, double width)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(vtml);
        ArgumentNullException.ThrowIfNull(font);
        RichTextComponentBase[] components = VtmlUtil.Richtextify(api, vtml, font);
        ElementBounds bounds = ElementBounds.Fixed(0.0, 0.0, width, 10.0);
        bounds.ParentBounds = ElementBounds.Empty;
        var text = new GuiElementRichtext(api, components, bounds);
        text.CalcHeightAndPositions();
        if (WrapWideWords(components, width * UixPixel.SafeScale(RuntimeEnv.GUIScale)))
        {
            text.CalcHeightAndPositions();
        }
        text.richtTextTexture?.Dispose();
        return (components, (float)(Bottom(components) / UixPixel.SafeScale(RuntimeEnv.GUIScale)));
    }

    private static bool WrapWideWords(RichTextComponentBase[] components, double widthPx)
    {
        bool changed = false;
        foreach (RichTextComponentBase component in components)
        {
            if (LineBreak is not null && component is RichTextComponent text && LineBreak.GetValue(text) is EnumLinebreakBehavior.AfterWord
                && (Array.Exists(text.Lines, l => l.Bounds.X + l.Bounds.Width > widthPx + 1)
                    || VisibleLength(string.Concat(Array.ConvertAll(text.Lines, l => l.Text))) < VisibleLength(text.DisplayText)))
            {
                LineBreak.SetValue(text, EnumLinebreakBehavior.AfterCharacter);
                changed = true;
            }
        }
        return changed;
    }

    private static int VisibleLength(string? text)
    {
        int length = 0;
        foreach (char c in text ?? "")
        {
            length += char.IsWhiteSpace(c) ? 0 : 1;
        }
        return length;
    }

    private static double Bottom(RichTextComponentBase[] components)
    {
        double bottom = 0;
        foreach (RichTextComponentBase component in components)
        {
            string?[]? texts = component is RichTextComponent text ? Array.ConvertAll(text.Lines, l => l.Text) : null;
            for (int i = 0; i < component.BoundsPerLine?.Length; i++)
            {
                if (texts is null || i >= texts.Length || !string.IsNullOrWhiteSpace(texts[i]))
                {
                    bottom = Math.Max(bottom, component.BoundsPerLine[i].Y + component.BoundsPerLine[i].Height);
                }
            }
        }
        return bottom;
    }
}
