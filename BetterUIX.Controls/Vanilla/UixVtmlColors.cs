using System;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Maps the hardcoded VTML font colours of vanilla text (approved DES-0012 decision "VTML colours map to theme tokens") to the
/// theme: positive trait green <c>#84ff84</c> to <see cref="UixColorTokens.Success"/>, negative trait red <c>#ff8484</c> to
/// <see cref="UixColorTokens.Danger"/>, and the light blue flavour text <c>#99c9f9</c> (class quotes, lore) to the focus ring
/// mixed into the text colour. Applied to the parsed rich text components (their font colours), so the VTML itself and its
/// links stay vanilla. Colours that are not one of these stay as they are.
/// </summary>
public static class UixVtmlColors
{
    /// <summary>Vanilla's positive trait colour (lang <c>trait-*</c> entries).</summary>
    public static readonly UixColor PositiveTrait = UixColor.FromHex("#84ff84");

    /// <summary>Vanilla's negative trait colour (lang <c>trait-*</c> entries).</summary>
    public static readonly UixColor NegativeTrait = UixColor.FromHex("#ff8484");

    /// <summary>Vanilla's flavour text colour (class quotes in <c>characterdesc-*</c>, lore).</summary>
    public static readonly UixColor Flavour = UixColor.FromHex("#99c9f9");

    /// <summary>How far the flavour colour moves from the text colour towards the focus ring.</summary>
    public const float FlavourFocusMix = 0.65f;

    /// <summary>Largest per-channel difference (0 - 255) that still counts as the vanilla colour (Cairo round trips).</summary>
    public const int MatchTolerance = 2;

    /// <summary>
    /// The theme colour for a vanilla VTML colour, or null when <paramref name="color"/> is none of them. The result keeps
    /// <paramref name="color"/>'s alpha (VTML <c>opacity</c>) multiplied by the token's.
    /// </summary>
    public static UixColor? Map(UixColor color, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor? token = Matches(color, PositiveTrait) ? c.Success
            : Matches(color, NegativeTrait) ? c.Danger
            : Matches(color, Flavour) ? c.Text.Mix(c.FocusRing, FlavourFocusMix)
            : null;
        return token is { } t ? t.WithAlpha(t.A * Clamp01(color.A)) : null;
    }

    /// <summary>
    /// <see cref="Map(UixColor, UixTheme)"/> for a Cairo colour array (r, g, b[, a] in 0..1, as <c>CairoFont.Color</c>); null when
    /// the array is null, shorter than 3 or not a vanilla VTML colour.
    /// </summary>
    public static double[]? Map(double[]? rgba, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        if (rgba is null || rgba.Length < 3)
        {
            return null;
        }
        var color = new UixColor((float)rgba[0], (float)rgba[1], (float)rgba[2], rgba.Length > 3 ? (float)rgba[3] : 1f);
        return Map(color, theme)?.ToDoubles();
    }

    /// <summary>Whether the RGB channels of <paramref name="color"/> are within <see cref="MatchTolerance"/> of <paramref name="vanilla"/>.</summary>
    public static bool Matches(UixColor color, UixColor vanilla)
        => Near(color.R, vanilla.R) && Near(color.G, vanilla.G) && Near(color.B, vanilla.B);

    private static bool Near(float a, float b) => float.IsFinite(a) && MathF.Abs(a - b) * 255f <= MatchTolerance + 1e-3f;

    private static float Clamp01(float v) => float.IsFinite(v) ? Math.Clamp(v, 0f, 1f) : 1f;
}
