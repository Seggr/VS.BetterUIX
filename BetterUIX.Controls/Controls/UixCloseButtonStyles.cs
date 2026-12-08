using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The one close-button recipe (audit CO-01 / ST-03, wave 3; STYLE-GUIDE 10.7, App. A D4 / D8 / D27): the <c>button.ghost</c> look
/// with a muted icon at rest, a neutral hover (<c>surface-raised</c> fill, <c>text</c> icon, never <c>danger</c>) and a pressed
/// darken, registered as <see cref="ClassName"/> so a style document restyles every close button at once. Used by the alert, toast
/// and modal close (<see cref="Size"/> 28), the tier C title bar, the Worlds window shell, the main-menu greeting and the mod manager.
/// <para>
/// Compact close (user decision 2026-12-07): where 28 does not fit (the 26 px tier C title bar, the greeting box), the drawn button
/// is <see cref="CompactSize"/> 20 with the same 14 icon, and its invisible hit area is padded to at least <see cref="MinHit"/> 24
/// (<see cref="HitRect"/>, D27 slop); existing layouts do not move.
/// </para>
/// Playground: <c>.uix-iface-titlebar__close</c>, the alert / toast close buttons and the greeting close carry the class.
/// </summary>
public static class UixCloseButtonStyles
{
    public const string ClassName = "button.close";

    /// <summary>Standard close button (alert, toast, modal): button size Sm, 28 x 28, hit 28.</summary>
    public const float Size = 28f;

    /// <summary>Compact close button: drawn 20 x 20 (hover / press square), hit padded to <see cref="MinHit"/>.</summary>
    public const float CompactSize = 20f;

    /// <summary>Close icon (the Sm button icon size, STYLE-GUIDE 10.3 / D26).</summary>
    public const float IconSize = 14f;

    /// <summary>Minimum effective hit of a compact close button (D27: slop, never smaller than drawn).</summary>
    public const float MinHit = 24f;

    /// <summary>
    /// Default <c>button.close</c>: transparent at rest with a <c>text-muted</c> icon (TextColor); hover = <c>surface-raised</c> with a
    /// <c>text</c> icon; pressed = <c>surface-raised</c> darkened 20 %, <c>OffsetY</c> +1; disabled the muted icon at 60 % (CO-04, STYLE-GUIDE 4.4); radius md.
    /// </summary>
    public static UixStateStyles Close(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { TextColor = c.TextMuted, Radius = theme.Radii.Md }.WithFill(c.SurfaceRaised.WithAlpha(0f));
        UixVisual hover = normal.WithFill(c.SurfaceRaised) with { TextColor = c.Text };
        UixVisual active = hover.WithFill(c.SurfaceRaised.Darken(0.2f)) with { OffsetY = 1f };
        return new UixStateStyles(normal, hover, active, normal with { Opacity = UixFormStyles.DisabledMutedOpacity });
    }

    /// <summary>The resolved class (style documents apply).</summary>
    public static UixStateStyles Resolve(UixTheme theme) => UixStyleRegistry.Resolve(ClassName, theme);

    /// <summary>Icon colour at <paramref name="hover"/> 0..1 (Normal to Hover TextColor).</summary>
    public static UixColor IconColor(UixStateStyles styles, float hover)
    {
        ArgumentNullException.ThrowIfNull(styles);
        return UixColor.Lerp(styles.Normal.TextColor, styles.Hover.TextColor, Clamp01(hover));
    }

    /// <summary>
    /// The hover / press square fill at <paramref name="hover"/> 0..1 and <paramref name="press"/> 0..1 (Hover fill, blended toward
    /// Active by the press), with the hover folded into its alpha so the square fades in.
    /// </summary>
    public static UixColor FillColor(UixStateStyles styles, float hover, float press = 0f)
    {
        ArgumentNullException.ThrowIfNull(styles);
        UixColor fill = UixColor.Lerp(styles.Hover.FillFrom, styles.Active.FillFrom, Clamp01(press));
        return fill.MultiplyAlpha(Clamp01(Math.Max(hover, press)));
    }

    /// <summary>
    /// A drawn compact button rect (render px) centred on (<paramref name="centerX"/>, <paramref name="centerY"/>): whole device px
    /// (R2 / R6), <see cref="CompactSize"/> x scale.
    /// </summary>
    public static UixRect CompactRect(float centerX, float centerY, float scale)
    {
        float box = UixPixel.RoundHalfUp(CompactSize * UixPixel.SafeScale(scale));
        return new UixRect(UixPixel.Center(centerX, box), UixPixel.Center(centerY, box), box, box);
    }

    /// <summary>
    /// The effective hit rect of a close button drawn at <paramref name="drawn"/> (render px): the drawn rect grown evenly on each
    /// axis to at least <paramref name="minHit"/> x scale (default <see cref="MinHit"/>), never smaller than drawn (STYLE-GUIDE 7.4).
    /// </summary>
    public static UixRect HitRect(UixRect drawn, float scale, float minHit = MinHit)
    {
        float min = Math.Max(0f, minHit) * UixPixel.SafeScale(scale);
        float w = Math.Max(drawn.Width, min);
        float h = Math.Max(drawn.Height, min);
        return new UixRect(drawn.CenterX - w * 0.5f, drawn.CenterY - h * 0.5f, w, h);
    }

    /// <summary>
    /// Effective hit of a compact close drawn on <paramref name="iconRect"/> (an existing icon / hit rect, render px, e.g. vanilla's title-bar
    /// close icon rect): the union of the padded compact square (<see cref="HitRect"/> of <see cref="CompactRect"/> centred on the icon
    /// rect) and the icon rect itself, so the hit is at least <see cref="MinHit"/> x scale and never smaller than the old rect.
    /// </summary>
    public static UixRect CompactHitRect(UixRect iconRect, float scale)
    {
        UixRect hit = HitRect(CompactRect(iconRect.CenterX, iconRect.CenterY, scale), scale);
        float left = Math.Min(hit.X, iconRect.X);
        float top = Math.Min(hit.Y, iconRect.Y);
        return new UixRect(left, top, Math.Max(hit.Right, iconRect.Right) - left, Math.Max(hit.Bottom, iconRect.Bottom) - top);
    }

    private static float Clamp01(float v) => float.IsFinite(v) ? Math.Clamp(v, 0f, 1f) : 0f;
}
