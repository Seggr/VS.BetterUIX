using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The resolved paint of a boss bar name label (<see cref="UixBossBarLabelStyles.Paint"/>): the text colour, the stroke drawn
/// under the glyphs (Cairo stroke, then fill) and its width in device px (0 = no stroke), the unscaled font size and weight.
/// </summary>
/// <param name="TextColor">Glyph fill colour.</param>
/// <param name="StrokeColor">Outline colour, drawn under the fill.</param>
/// <param name="StrokeWidth">Outline width in device px (<see cref="UixPixel.Line"/>, R3); 0 when the class has no outline.</param>
/// <param name="FontSize">Unscaled font size (the theme's <c>Sm</c> text size).</param>
/// <param name="Weight">Font weight (<see cref="UixBossBarLabelStyles.Weight"/>).</param>
public readonly record struct UixBossBarLabelPaint(UixColor TextColor, UixColor StrokeColor, float StrokeWidth, float FontSize, UixFontWeight Weight)
{
    /// <summary>The outline as a <see cref="UixTextOutline"/> (apply it to the label font with <see cref="UixTextOutline.ApplyTo"/>).</summary>
    public UixTextOutline Outline => new(StrokeColor, StrokeWidth);
}

/// <summary>
/// The boss health bar name label restyle (<c>HudBosshealthBars</c>, TODO-0140, key <c>RestyleBossBarLabel</c>). Vanilla bakes the
/// boss name (<c>EntityBehaviorBoss.BossName</c>) as a static text (<c>CairoFont.WhiteSmallText</c>, 200 x 20 at the top left of
/// its 850 wide box) above the stat bar (restyled by <c>RestyleStatbars</c>). The restyle keeps the element, its text and its
/// bounds and only swaps the font: the theme's medium face at the theme's <c>Sm</c> size, in the class's text colour, with a thin
/// outline in the class's border colour so the name stays legible over bright sky (the label has no backdrop).
/// <para>Style class <see cref="LabelClass"/> <c>bossbar.label</c>: TextColor = glyph colour; BorderColor / BorderWidth = the outline
/// (colour, unscaled width rounded per scale); Opacity fades both. Playground mirror: <c>BOSS_BAR_LABEL</c> in
/// <c>playground/js/interfaces.js</c>.</para>
/// </summary>
public static class UixBossBarLabelStyles
{
    public const string LabelClass = "bossbar.label";

    /// <summary>Alpha multiplier of the theme shadow colour for the outline (the playground mockup's <c>rgb(0 0 0 / .7)</c>).</summary>
    public const float StrokeAlpha = 0.7f;

    /// <summary>Unscaled outline width (rounded per scale, R3: 2 device px at scale 1, like the interaction help lines' 1.5).</summary>
    public const float StrokeWidth = 1.5f;

    /// <summary>The label's font weight: the theme's medium face (playground mockup <c>--uix-font-family-medium</c>).</summary>
    public static UixFontWeight Weight => UixFontWeight.Medium;

    /// <summary>The label's text size token (vanilla <c>WhiteSmallText</c> is 16; the theme <c>Sm</c> size is 15 by default).</summary>
    public static UixTextSize Size => UixTextSize.Sm;

    /// <summary>Registers this feature's built-in class (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns() => UixStyleRegistry.Register(LabelClass, Label);

    /// <summary><c>bossbar.label</c> default: theme text, outline = theme shadow x <see cref="StrokeAlpha"/>, <see cref="StrokeWidth"/> wide.</summary>
    public static UixStateStyles Label(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return UixStateStyles.Uniform(new UixVisual
        {
            TextColor = c.Text,
            BorderColor = c.Shadow.MultiplyAlpha(StrokeAlpha),
            BorderWidth = StrokeWidth,
        });
    }

    /// <summary>
    /// The paint of the label at GUI scale <paramref name="scale"/>, resolved through the registry (<see cref="LabelClass"/>, so style
    /// documents apply): the visual's Opacity multiplies both colours' alpha; the outline is the text-class convention
    /// (<see cref="UixTextOutline.Of"/>: <see cref="UixPixel.Line"/> of the border width), its width 0 when the border width or the faded
    /// colour's alpha is 0.
    /// </summary>
    public static UixBossBarLabelPaint Paint(UixTheme theme, float scale)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual v = UixStyleRegistry.Resolve(LabelClass, theme).Normal;
        float opacity = float.IsFinite(v.Opacity) ? Math.Clamp(v.Opacity, 0f, 1f) : 1f;
        UixColor text = v.TextColor.MultiplyAlpha(opacity);
        UixColor stroke = v.BorderColor.MultiplyAlpha(opacity);
        // Of() does not apply Opacity: fade the colour here, so a fully faded label has no outline (width 0) like its text.
        UixTextOutline outline = UixTextOutline.Of(v, scale) with { Color = stroke };
        float width = outline.IsVisible ? outline.Width : 0f;
        return new UixBossBarLabelPaint(text, stroke, width, theme.Typography.Sizes.Get(Size), Weight);
    }
}
