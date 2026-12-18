using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla;

/// <summary>
/// A title bar's status text: one muted line (style class <c>label.muted</c>, <see cref="UixFormStyles.MutedTextColor"/>; the small body
/// font of the "Movable" label) right-aligned between the title and the Movable switch / close icon
/// (<see cref="UixTitleBarMovableLayout.StatusSlot"/>), ellipsized to that room. <see cref="Text"/> can change every frame without a
/// recompose: the texture is regenerated lazily on the next render (only when the text, the theme or the layout changed). Used by
/// <see cref="UixThemedDialogTitleBar.StatusText"/> and the showcase's window previews. Main thread.
/// </summary>
internal sealed class TitleBarStatusText : IDisposable
{
    private readonly UixTextTexture texture;
    private string? text;
    private UixRect slot;
    private UixTheme? generatedFor;
    private bool dirty = true;

    public TitleBarStatusText(ICoreClientAPI capi)
    {
        texture = new UixTextTexture(capi ?? throw new ArgumentNullException(nameof(capi)));
    }

    /// <summary>The status line (null / empty = none).</summary>
    public string? Text
    {
        get => text;
        set
        {
            if (!string.Equals(text, value, StringComparison.Ordinal))
            {
                text = value;
                dirty = true;
            }
        }
    }

    /// <summary>
    /// Lays the status out for the drawn title (call when composing / baking the bar): the title starts at <paramref name="titleLeft"/>,
    /// is <paramref name="titleWidth"/> wide and may take up to <paramref name="titleMaxWidth"/> (render px, relative to the bar).
    /// </summary>
    public void Layout(float titleLeft, float titleWidth, float titleMaxWidth, float barHeight, float scale)
    {
        slot = UixTitleBarMovableLayout.StatusSlot(titleLeft, titleWidth, titleMaxWidth, barHeight, scale);
        dirty = true;
    }

    /// <summary>Draws the status at the bar's render position (<paramref name="barX"/>, <paramref name="barY"/>), centred like the title.</summary>
    public void Render(UixTheme theme, float barX, float barY, float barHeight, float dividerThickness, float z)
    {
        if (string.IsNullOrEmpty(text) || !(slot.Width > 0f))
        {
            return;
        }
        if (dirty || !ReferenceEquals(theme, generatedFor))
        {
            CairoFont font = TitleBarMovableSwitch.LabelFont(theme);
            // Fit with the same width the bake uses (UixTextTexture.Measure -> texture width incl. slack), not the glyph advance.
            texture.Generate(UixTitleBarMovableLayout.Ellipsize(text, slot.Width, s => UixTextTexture.Measure(s, font).Width), font);
            generatedFor = theme;
            dirty = false;
        }
        // Never draw past the slot's right edge (into the Movable label): StatusX only clamps the left edge.
        if (texture.IsEmpty || texture.Width > slot.Width)
        {
            return;
        }
        float x = UixPixel.RoundHalfUp(barX + UixTitleBarMovableLayout.StatusX(slot, texture.Width));
        float y = UixPixel.RoundHalfUp(barY + (barHeight - dividerThickness - texture.Height) * 0.5f);
        texture.Render(x, y, UixFormStyles.MutedTextColor(theme), z);
    }

    public void Dispose() => texture.Dispose();
}
