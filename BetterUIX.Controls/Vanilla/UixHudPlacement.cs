using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// What <see cref="UixHudPlacement.PlaceBlockInfo"/> needs, in render pixels (origin top-left, y down) except the tunables, which
/// are unscaled units like every BetterUIX length (multiplied by <see cref="Scale"/>).
/// </summary>
/// <param name="ScreenHeight">Frame height in render pixels.</param>
/// <param name="Scale">GUI scale (<c>RuntimeEnv.GUIScale</c>); unusable values fall back like <see cref="UixPixel.SafeScale(float)"/>.</param>
/// <param name="CrosshairY">Crosshair centre y (vanilla: frame height / 2).</param>
/// <param name="ToolModeIcon">The tool-mode icon at the crosshair while it is shown (<see cref="UixHudPlacement.ToolModeIconRect"/>), else null.</param>
/// <param name="GearTop">Top of the visible temporal gear disc (<see cref="UixHudPlacement.VanillaGearTop"/>), null when no gear is drawn.</param>
/// <param name="BarsTop">Top of the highest visible status bar above the hotbar, null when none is shown.</param>
/// <param name="ContentHeight">The panel's natural (uncapped) outer height.</param>
/// <param name="LineHeight">Height of one detail line, for <see cref="UixBlockInfoPlacement.ClippedLines"/> (0 = not counted).</param>
/// <param name="Gap">Distance kept above the limit (min(gear top, highest bar)), unscaled.</param>
/// <param name="LiftFactor">The panel bottom sits this many name-only panel heights (<see cref="UixHudPlacement.NameOnlyPanelHeight"/>) above the limit.</param>
/// <param name="Clearance">Distance kept below the crosshair / tool-mode icon, unscaled.</param>
/// <param name="HeightCap">Maximum panel height, unscaled.</param>
public readonly record struct UixHudPlacementInput(
    float ScreenHeight,
    float Scale,
    float CrosshairY,
    UixRect? ToolModeIcon,
    float? GearTop,
    float? BarsTop,
    float ContentHeight,
    float LineHeight = 0f,
    float Gap = UixHudPlacement.Gap,
    float LiftFactor = UixHudPlacement.LiftFactor,
    float Clearance = UixHudPlacement.CrosshairClearance,
    float HeightCap = UixHudPlacement.HeightCap);

/// <summary>
/// Where the block / entity info panel goes (render pixels). <see cref="Fits"/> false: not even the name line fits between the
/// clearance line and the panel bottom, so the panel stays at vanilla's top centre (<see cref="Top"/> = vanilla's 10 px padding,
/// <see cref="Height"/> = the content, nothing clipped); the limit values are still reported.
/// </summary>
/// <param name="Fits">Whether the panel is placed above the gear (true) or falls back to vanilla's top centre (false).</param>
/// <param name="Limit">min(gear top, highest bar top) - gap, rounded.</param>
/// <param name="Lift">The lift above the limit (lift factor x name-only panel height), rounded.</param>
/// <param name="Bottom">The panel bottom: <see cref="Limit"/> - <see cref="Lift"/>. The panel grows upward from here.</param>
/// <param name="ClearanceLine">The highest y the panel may reach: crosshair / tool-mode icon bottom + clearance, rounded.</param>
/// <param name="EffectiveCap">min(height cap, <see cref="Bottom"/> - <see cref="ClearanceLine"/>).</param>
/// <param name="Top">The panel top (the composer's y).</param>
/// <param name="Height">The panel's drawn height: min(content, <see cref="EffectiveCap"/>) when it fits.</param>
/// <param name="ClippedHeight">How much of the content is cut off at the bottom (0 when nothing is).</param>
/// <param name="ClippedLines">Detail lines hidden by the cap (ceil of <see cref="ClippedHeight"/> / line height; 0 without a line height).</param>
public readonly record struct UixBlockInfoPlacement(
    bool Fits,
    float Limit,
    float Lift,
    float Bottom,
    float ClearanceLine,
    float EffectiveCap,
    float Top,
    float Height,
    float ClippedHeight,
    int ClippedLines);

/// <summary>
/// HUD placement of the block / entity info panel, the tool-mode icon and the held-item name (approved playground mockup
/// <c>playground/js/views/mockups/hud-layout.js</c>, layout "Proposed", anchor "Bottom fixed", held name "beside the gear"; keys
/// <see cref="UixVanillaUiConfig.MoveBlockInfoHud"/>, <see cref="UixVanillaUiConfig.MoveToolModeIcon"/>,
/// <see cref="UixVanillaUiConfig.MoveHeldItemName"/>):
/// <list type="bullet">
/// <item>the info panel's bottom sits at limit - lift, limit = min(gear top, highest status bar top) - gap, lift = lift factor x
/// the name-only panel height; it grows upward, capped at min(height cap, bottom - clearance line) where the clearance line is the
/// crosshair (or the tool-mode icon) bottom + clearance; extra content is clipped at the bottom (with a fade). When even the name line
/// does not fit, the panel falls back to vanilla's top centre;</item>
/// <item>the tool-mode icon floats at crosshair + (<see cref="ToolModeIconOffsetX"/>, <see cref="ToolModeIconOffsetY"/>),
/// <see cref="ToolModeIconSize"/> square (vanilla: 38 square at centre + 200, y 8);</item>
/// <item>the held-item name sits left of the widest info panel (<see cref="InfoPanelHalfMaxWidth"/>), above the highest status bar;</item>
/// <item>the held-item interaction help is lifted above the moved info panel when they would overlap (<see cref="InteractionHelpTop"/>,
/// part of <see cref="UixVanillaUiConfig.MoveBlockInfoHud"/>).</item>
/// </list>
/// Lengths in the consts are unscaled units; inputs and results are render pixels. Pure and Harmony-free; the mod reads the real
/// gear / bar positions at runtime. Playground mirror: <c>HUD_PLACEMENT</c> in <c>playground/js/interfaces.js</c>.
/// </summary>
public static class UixHudPlacement
{
    /// <summary>Gap kept above the limit (min(gear top, highest status bar top)).</summary>
    public const float Gap = 6f;

    /// <summary>Default lift of the panel bottom above the limit, in name-only panel heights.</summary>
    public const float LiftFactor = 0.5f;

    /// <summary>Height of the smallest useful panel, the name line alone: 24 title row + 2 x 6 padding + 2 x 1 border (mockup MIN_PANEL).</summary>
    public const float NameOnlyPanelHeight = 38f;

    /// <summary>Distance kept between the crosshair (or the tool-mode icon) and the panel top.</summary>
    public const float CrosshairClearance = 24f;

    /// <summary>Default maximum panel height; taller content is clipped at the bottom with a fade.</summary>
    public const float HeightCap = 160f;

    /// <summary>Height of the fade over the last visible detail rows of a clipped panel.</summary>
    public const float ClipFadeHeight = 18f;

    /// <summary>Half the crosshair's size (the mockup's crosshair is 14 square).</summary>
    public const float CrosshairHalf = 7f;

    /// <summary>Tool-mode icon: left edge right of the crosshair centre.</summary>
    public const float ToolModeIconOffsetX = 10f;

    /// <summary>Tool-mode icon: top edge below the crosshair centre.</summary>
    public const float ToolModeIconOffsetY = 4f;

    /// <summary>Tool-mode icon box size (square).</summary>
    public const float ToolModeIconSize = 24f;

    /// <summary>Inset of the mode glyph inside the icon box (keeps the box border visible).</summary>
    public const float ToolModeGlyphInset = 2f;

    /// <summary>Gap between the moved held-item name and the widest info panel / the highest status bar.</summary>
    public const float HeldNameGap = 6f;

    /// <summary>Gap kept between the bottom of the held-item interaction help and the top of the info panel it is lifted above.</summary>
    public const float InteractionHelpGap = 6f;

    /// <summary>Half of the widest info panel (vanilla's 500 wide text + 2 x 5 padding + 2 x 1 border, rounded up: mockup 516 / 2).</summary>
    public const float InfoPanelHalfMaxWidth = 258f;

    /// <summary>Vanilla <c>GuiStyle.DialogToScreenPadding</c>: the info panel's top offset at the top centre (fallback position).</summary>
    public const float VanillaTopPadding = 10f;

    /// <summary>Vanilla gear disc size (<c>HudHotbar.genGearTexture</c>: ceil(85 x GUI scale), drawn into a texture 10 px larger).</summary>
    public const float VanillaGearSize = 85f;

    /// <summary>Padding of the disc inside vanilla's gear texture, in render pixels (not scaled: vanilla draws at 5, 5).</summary>
    public const float VanillaGearTexturePadding = 5f;

    /// <summary>Vanilla hotbar dialog height (<c>HudHotbar</c> <c>dialogBounds</c>, 850 x 80).</summary>
    public const float VanillaHotbarHeight = 80f;

    /// <summary>Vanilla gear shade line below the hotbar dialog top (<c>renderGear</c>: frame height - hotbar height + 15).</summary>
    public const float VanillaHotbarShadeOffset = 15f;

    /// <summary>Fraction of vanilla's gear texture drawn above the shade line (<c>renderGear</c>: y = shade - height + 0.45 x height).</summary>
    public const float VanillaGearAboveShade = 0.55f;

    /// <summary>Vanilla tool-mode icon x offset from the frame centre (<c>HudHotbar.OnRenderGUI</c>).</summary>
    public const float VanillaToolModeOffsetX = 200f;

    /// <summary>Vanilla tool-mode icon top.</summary>
    public const float VanillaToolModeY = 8f;

    /// <summary>Vanilla tool-mode icon size (square, over a half-transparent rounded square).</summary>
    public const float VanillaToolModeSize = 38f;

    /// <summary>
    /// The info panel placement for <paramref name="input"/> (see the class summary): bottom at limit - lift, growing upward, capped at
    /// min(cap, bottom - clearance line), clipped at the bottom; vanilla's top centre when not even <see cref="NameOnlyPanelHeight"/> fits.
    /// Without a gear and a bar the limit is the screen bottom.
    /// </summary>
    public static UixBlockInfoPlacement PlaceBlockInfo(in UixHudPlacementInput input)
    {
        float s = UixPixel.SafeScale(input.Scale);
        float below = input.ScreenHeight;
        if (input.GearTop is { } gear && float.IsFinite(gear))
        {
            below = gear;
        }
        if (input.BarsTop is { } bars && float.IsFinite(bars))
        {
            below = input.GearTop is { } g && float.IsFinite(g) ? Math.Min(g, bars) : bars;
        }
        float limit = UixPixel.RoundHalfUp(below - NonNegative(input.Gap) * s);
        float lift = UixPixel.RoundHalfUp(NonNegative(input.LiftFactor) * NameOnlyPanelHeight * s);
        float bottom = limit - lift;

        float reserved = input.CrosshairY + CrosshairHalf * s;
        if (input.ToolModeIcon is { } icon)
        {
            reserved = Math.Max(reserved, icon.Bottom);
        }
        float clearance = UixPixel.RoundHalfUp(reserved + NonNegative(input.Clearance) * s);
        float room = bottom - clearance;
        float effectiveCap = Math.Min(NonNegative(input.HeightCap) * s, room);
        float content = NonNegative(input.ContentHeight);

        // Fits only when the effective cap (cap and room alike) holds at least the name line.
        if (!(effectiveCap >= NameOnlyPanelHeight * s))
        {
            float vanillaTop = UixPixel.RoundHalfUp(VanillaTopPadding * s);
            return new UixBlockInfoPlacement(false, limit, lift, bottom, clearance, effectiveCap, vanillaTop, content, 0f, 0);
        }
        float height = Math.Min(content, Math.Max(0f, effectiveCap));
        float clipped = content - height;
        return new UixBlockInfoPlacement(true, limit, lift, bottom, clearance, effectiveCap, bottom - height, height, clipped,
            ClippedLines(clipped, input.LineHeight));
    }

    /// <summary>Lines hidden by <paramref name="clippedHeight"/>: ceil(clipped / line height); 0 without either.</summary>
    public static int ClippedLines(float clippedHeight, float lineHeight)
    {
        if (!(clippedHeight > 0f) || !(lineHeight > 0f) || !float.IsFinite(clippedHeight) || !float.IsFinite(lineHeight))
        {
            return 0;
        }
        // A sliver of float error must not count as an extra line.
        return Math.Max(1, (int)MathF.Ceiling(clippedHeight / lineHeight - 1e-4f));
    }

    /// <summary>
    /// The tool-mode icon box at the crosshair (<paramref name="crosshairX"/>, <paramref name="crosshairY"/>): top-left at the
    /// crosshair + (offset x, offset y), <paramref name="size"/> square, all unscaled and multiplied by <paramref name="scale"/>; rounded.
    /// </summary>
    public static UixRect ToolModeIconRect(float crosshairX, float crosshairY, float scale, float offsetX = ToolModeIconOffsetX,
        float offsetY = ToolModeIconOffsetY, float size = ToolModeIconSize)
    {
        float s = UixPixel.SafeScale(scale);
        float px = UixPixel.RoundHalfUp(NonNegative(size) * s);
        return new UixRect(UixPixel.RoundHalfUp(crosshairX + offsetX * s), UixPixel.RoundHalfUp(crosshairY + offsetY * s), px, px);
    }

    /// <summary>The glyph rect inside a tool-mode icon box: <paramref name="box"/> inset by <see cref="ToolModeGlyphInset"/> x scale.</summary>
    public static UixRect ToolModeGlyphRect(UixRect box, float scale)
    {
        float inset = Math.Min(UixPixel.RoundHalfUp(ToolModeGlyphInset * UixPixel.SafeScale(scale)), Math.Min(box.Width, box.Height) * 0.5f);
        return box.Inflate(-inset);
    }

    /// <summary>
    /// The held-item name box (<paramref name="width"/> x <paramref name="height"/>, render pixels) beside the gear: right edge
    /// <see cref="HeldNameGap"/> left of the widest info panel (crosshair x - <see cref="InfoPanelHalfMaxWidth"/>), bottom
    /// <see cref="HeldNameGap"/> above <paramref name="anchorTop"/> (the highest status bar, else the gear top). Kept on screen (x and y
    /// at least 0); rounded.
    /// </summary>
    public static UixRect HeldItemNameRect(float crosshairX, float anchorTop, float width, float height, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float w = NonNegative(width);
        float h = NonNegative(height);
        float right = crosshairX - (InfoPanelHalfMaxWidth + HeldNameGap) * s;
        float x = Math.Max(0f, UixPixel.RoundHalfUp(right - w));
        float y = Math.Max(0f, UixPixel.RoundHalfUp(anchorTop - HeldNameGap * s - h));
        return new UixRect(x, y, w, h);
    }

    /// <summary>
    /// The top (render pixels, layout coordinates) of the held-item interaction help (<c>HudHotbar</c>'s <c>worldInteractionHelp-heldItem</c>
    /// composer, e.g. "Shift + [mouse]: Place on ground") so it never overlaps the moved block / entity info panel (TODO-0468).
    /// <paramref name="help"/> is the help where vanilla put it (<c>OnRenderGUI</c>: bottom at frame height - 95 x scale, growing upward
    /// with the number of lines), <paramref name="panel"/> the info panel as drawn (null while it is hidden, closed or not moved),
    /// <paramref name="renderOffsetY"/> a translate applied to the help when it is drawn (the cinematic hotbar slide, render pixels).
    /// When the drawn help, grown by the gap, overlaps the panel (both axes), its bottom is lifted to <paramref name="gap"/> x scale above
    /// the panel top, whatever the help's or the panel's height; never lower than vanilla's top, never above the screen top. Without a
    /// panel, or when they do not overlap, vanilla's top is returned unchanged. Rounded.
    /// </summary>
    public static float InteractionHelpTop(UixRect help, UixRect? panel, float scale, float renderOffsetY = 0f, float gap = InteractionHelpGap)
    {
        if (panel is not { } p || !(p.Width > 0f) || !(p.Height > 0f) || !float.IsFinite(p.X) || !float.IsFinite(p.Y)
            || !(help.Height > 0f) || !float.IsFinite(help.Y) || !float.IsFinite(help.X))
        {
            return help.Y;
        }
        float offset = float.IsFinite(renderOffsetY) ? renderOffsetY : 0f;
        float g = UixPixel.RoundHalfUp(NonNegative(gap) * UixPixel.SafeScale(scale));
        float drawnTop = help.Y + offset;
        float drawnBottom = drawnTop + help.Height;
        bool overlapsX = help.X < p.Right && help.Right > p.X;
        bool overlapsY = drawnBottom > p.Y - g && drawnTop < p.Bottom + g;
        if (!overlapsX || !overlapsY)
        {
            return help.Y;
        }
        float lifted = UixPixel.RoundHalfUp(p.Y - g - help.Height - offset);
        // Never pushed above the screen top (an extremely tall help then overlaps instead of vanishing).
        lifted = Math.Max(lifted, -offset);
        return Math.Min(help.Y, lifted);
    }

    /// <summary>
    /// Top of vanilla's visible temporal gear disc (<c>HudHotbar.renderGear</c>, 1.22.7): shade line = <paramref name="screenHeight"/> -
    /// <paramref name="hotbarHeight"/> (the hotbar dialog's outer height, render pixels; null = <see cref="VanillaHotbarHeight"/> x scale)
    /// + <see cref="VanillaHotbarShadeOffset"/> x scale; texture = ceil(<see cref="VanillaGearSize"/> x scale) + 2 x padding; drawn at
    /// shade - <see cref="VanillaGearAboveShade"/> x texture; the disc starts <see cref="VanillaGearTexturePadding"/> below that.
    /// </summary>
    public static float VanillaGearTop(float screenHeight, float scale, float? hotbarHeight = null)
    {
        float s = UixPixel.SafeScale(scale);
        float hotbar = hotbarHeight is { } h && float.IsFinite(h) && h > 0f ? h : VanillaHotbarHeight * s;
        float shade = screenHeight - hotbar + VanillaHotbarShadeOffset * s;
        float texture = MathF.Ceiling(VanillaGearSize * s) + 2f * VanillaGearTexturePadding;
        return shade - VanillaGearAboveShade * texture + VanillaGearTexturePadding;
    }

    /// <summary>
    /// Whether a status bar at <paramref name="bar"/> (render pixels) counts for the limit: it lies in the lower half of the screen
    /// (top at or below the middle, above the bottom edge) and overlaps the hotbar band, crosshair x +/- <see cref="StatusBarBandHalfWidth"/>
    /// x scale. Boss bars (top of the screen) and bars beside the screen edges do not count.
    /// </summary>
    public static bool IsStatusBarCandidate(UixRect bar, float crosshairX, float screenHeight, float scale)
    {
        if (!(bar.Width > 0f) || !(bar.Height > 0f) || !float.IsFinite(bar.X) || !float.IsFinite(bar.Y))
        {
            return false;
        }
        float half = StatusBarBandHalfWidth * UixPixel.SafeScale(scale);
        return bar.Y >= screenHeight * 0.5f && bar.Y < screenHeight && bar.Right > crosshairX - half && bar.X < crosshairX + half;
    }

    /// <summary>Half the width of vanilla's status bar box (<c>HudStatbar</c>, 850 wide like the hotbar): the band bars are looked for in.</summary>
    public const float StatusBarBandHalfWidth = 425f;

    private static float NonNegative(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}

/// <summary>
/// The tool-mode icon box moved to the crosshair (<see cref="UixVanillaUiConfig.MoveToolModeIcon"/>; vanilla draws a 0.5-black
/// rounded square under the mode texture). Style class <see cref="IconClass"/> <c>hud.toolmode</c>: the HUD overlay surface
/// (<see cref="UixHudPanelStyles.Panel"/>, default kind) with the small radius; the mode texture is drawn on top, inset by
/// <see cref="UixHudPlacement.ToolModeGlyphInset"/>. Playground mirror: <c>HUD_TOOL_MODE_CLASS</c> in <c>playground/js/interfaces.js</c>,
/// demo <c>.bil-mode</c> in the HUD layout mockup.
/// </summary>
public static class UixHudToolModeStyles
{
    public const string IconClass = "hud.toolmode";

    /// <summary>Registers this feature's built-in class (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns() => UixStyleRegistry.Register(IconClass, Icon);

    /// <summary><c>hud.toolmode</c> default: the HUD overlay panel (theme surface x 0.82, border x 0.75, elevation 2) at radius sm.</summary>
    public static UixStateStyles Icon(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixHudPanelStyles.Panel(theme, UixHudPanelKind.Default) with { Radius = theme.Radii.Sm });
    }

    /// <summary>The icon box visual as drawn: <see cref="IconClass"/> Normal, resolved through the registry (style documents apply).</summary>
    public static UixVisual Resolve(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStyleRegistry.Resolve(IconClass, theme).Normal;
    }
}
