using System;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Core;

/// <summary>
/// The size inputs a composed layout was baked from (docs/STYLE-GUIDE.md §9.3 / §9.4 rebuild rule, audit SC-01 / SC-02): the
/// window (frame) size in device pixels and the GUI scale. A window that bakes geometry from these at compose time stores the
/// key it was built with and rebuilds when <see cref="Matches"/> says the current key differs (window resize, GUI-scale
/// change). Pure value, no game state; the theme and other identity checks stay with the caller.
/// <para>
/// <see langword="default"/> (0 x 0, scale 0) is the "never built" key: it matches no key made by <see cref="Of"/>, whose
/// scale is always <see cref="UixPixel.SafeScale(float)"/>-sanitised (at least <see cref="UixPixel.MinScale"/>).
/// </para>
/// </summary>
public readonly record struct UixRebuildKey(int Width, int Height, float Scale)
{
    /// <summary>
    /// Largest GUI-scale difference still treated as the same scale (float noise from the settings slider); the value the
    /// pause menu's size check already used.
    /// </summary>
    public const float ScaleEpsilon = 0.0001f;

    /// <summary>The key of a window <paramref name="width"/> x <paramref name="height"/> device px at the raw GUI scale <paramref name="rawScale"/>.</summary>
    public static UixRebuildKey Of(int width, int height, float rawScale) => new(width, height, UixPixel.SafeScale(rawScale));

    /// <summary>
    /// Whether <paramref name="current"/> is the same size as this (built) key: equal width and height and a scale within
    /// <see cref="ScaleEpsilon"/>. False means the layout must be rebuilt.
    /// </summary>
    public bool Matches(UixRebuildKey current)
        => Width == current.Width && Height == current.Height && MathF.Abs(Scale - current.Scale) <= ScaleEpsilon;

    /// <summary>
    /// Whether a layout built with <paramref name="built"/> must be rebuilt for <paramref name="current"/> (the negation of
    /// <see cref="Matches"/>; a <see langword="default"/> built key always needs a build).
    /// </summary>
    public static bool NeedsRebuild(UixRebuildKey built, UixRebuildKey current) => !built.Matches(current);
}
