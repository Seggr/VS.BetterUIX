using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

// HydrateOrDiedrate's nutrition-deficit bar as a strip of the satiety bar (TODO-0471, config RestyleHydrateOrDiedrateDeficitBar): pure
// geometry, flash pulse, paint and the names of HydrateOrDiedrate's members. Harmony-free; the mod draws with these
// (BetterUIX/Vanilla/HydrateOrDiedrateDeficitStrip.cs) and the playground mirrors the constants (playground/js/interfaces.js,
// HUD_SATIETY_SPLIT / HOD_DEFICIT_CLASS / HOD_DEFICIT_OWN_COLOR).

/// <summary>
/// HydrateOrDiedrate's nutrition-deficit HUD (checked against <see cref="CheckedVersion"/>, mod id <see cref="ModId"/>):
/// <c>HudElementNutritionDeficitBar</c> composes one <c>GuiElementCustomStatbar</c> (a <c>GuiElementTextBase</c>, not a stat bar) at the
/// satiety bar's place (RightTop, 348.5 x 10, offset (-2, 5)) and feeds it every second with value = min(deficit, current saturation),
/// min 0, max = max saturation (<c>SetCustomValues</c>). Its <c>ComposeCustomValueOverlay</c> bakes one texture: an orange fill of
/// <c>value / (max - min)</c> of the width from the right edge (drawn only above 1 %) plus 0.5-black ticks every 100 units, which duplicate
/// the satiety bar's own ticks; <c>RenderInteractiveElements</c> draws it at z 50 and the hover value at z 2000. Every 2.5 s it toggles the
/// public <c>CustomShouldFlash</c> while min(deficit, saturation) is over 20 % of the current saturation (its own render never reads it).
/// BetterUIX draws that value instead in the top third of the satiety bar's fill area, as one bar with it (<see cref="UixSatietySplitLayout"/>), with the same
/// value semantics (<see cref="Fraction"/>) and a flash pulse per toggle (<see cref="UixDeficitFlash"/>).
/// </summary>
public static class UixHydrateOrDiedrateDeficit
{
    /// <summary>HydrateOrDiedrate's modinfo id.</summary>
    public const string ModId = UixHydrateOrDiedrateStats.ModId;

    /// <summary>The HydrateOrDiedrate version the member names below were read from (decompiled).</summary>
    public const string CheckedVersion = "2.5.12";

    /// <summary>Full name of the deficit bar element type (<c>GuiElementTextBase</c> subclass).</summary>
    public const string ElementTypeName = "HydrateOrDiedrate.HUD.GuiElementCustomStatbar";

    /// <summary>Full name of the HUD that composes it.</summary>
    public const string HudTypeName = "HydrateOrDiedrate.HUD.HudElementNutritionDeficitBar";

    /// <summary>The element's private fields read by the strip: value, minimum, maximum, fill direction, hover value texture.</summary>
    public const string ValueField = "customValue";

    /// <inheritdoc cref="ValueField"/>
    public const string MinField = "customMinValue";

    /// <inheritdoc cref="ValueField"/>
    public const string MaxField = "customMaxValue";

    /// <inheritdoc cref="ValueField"/>
    public const string RightToLeftField = "customRightToLeft";

    /// <inheritdoc cref="ValueField"/>
    public const string ValueTextureField = "customValueTexture";

    /// <summary>The element's public flash flag (toggled by the HUD every 2.5 s while the deficit is severe).</summary>
    public const string ShouldFlashField = "CustomShouldFlash";

    /// <summary>The element's public "show the value on hover" flag.</summary>
    public const string ShowValueOnHoverField = "CustomShowValueOnHover";

    /// <summary>The element's private hover test, a callee its render body calls (skipped with it).</summary>
    public const string MouseOverMethod = "IsMouseOverColoredPart";

    /// <summary>
    /// The deficit fill fraction exactly as HydrateOrDiedrate computes it: <c>value / (max - min)</c> (min not subtracted from the value),
    /// clamped to 0..1, 0 for an empty or non-finite range (<see cref="UixStatbarLayout.Fraction"/>, which has the same formula). The fill
    /// is drawn only above <see cref="UixStatbarLayout.MinFraction"/> (HoD: <c>num &gt; 0.01</c>).
    /// </summary>
    public static float Fraction(float value, float min, float max) => UixStatbarLayout.Fraction(value, min, max);
}

/// <summary>
/// The satiety bar split for the deficit strip (render pixels in and out), drawn as ONE bar: one track and border around the whole bar
/// (<see cref="UixSatietySplit.Track"/>), and its fill area (<see cref="UixSatietySplit.Inner"/>: the track minus its border, as
/// <see cref="UixStatbarLayout.Inner"/>) divided with no border or divider between the parts: the top 1 / <see cref="StripParts"/> of
/// the fill height (the top third) is the strip, the rest the satiety fill. The strip is a whole number of pixels tall (rounded half up),
/// the satiety part keeps the remainder (a fractional fill height stays in it), and both are at least <see cref="MinPartHeight"/>; a bar
/// too short for both is not split. At the HUD's 10-unit bar and GUI scale 1: an 8 px fill area, strip 3 px, satiety 5 px. The ticks of the
/// satiety bar run through the whole fill area (both parts share max saturation, so they line up).
/// </summary>
public static class UixSatietySplitLayout
{
    /// <summary>The fill area's height is divided into this many parts; the strip takes the top one (the top third).</summary>
    public const int StripParts = 3;

    /// <summary>Smallest fill height of either part, unscaled (x GUI scale, rounded half up).</summary>
    public const float MinPartUnits = 2f;

    /// <summary>Smallest fill height of either part in render pixels, at any GUI scale.</summary>
    public const float MinPartPixels = 2f;

    /// <summary>
    /// The smallest fill height of either part at <paramref name="guiScale"/>: max(<see cref="MinPartPixels"/>, round half up(
    /// <see cref="MinPartUnits"/> x scale)). An invalid scale counts as 1 (2 px).
    /// </summary>
    public static float MinPartHeight(float guiScale)
        => Math.Max(MinPartPixels, UixPixel.RoundHalfUp(MinPartUnits * UixPixel.SafeScale(guiScale)));

    /// <summary>
    /// Splits <paramref name="bar"/>: Track = the bar, Inner = its fill area (<see cref="UixStatbarLayout.Inner"/>), strip height =
    /// max(<see cref="MinPartHeight"/>, round half up(inner height / <see cref="StripParts"/>)) at the top of Inner, the satiety part
    /// below it gets the rest of Inner. Not split (Strip empty, Bar = Inner) when the rest would be under <see cref="MinPartHeight"/>
    /// or the fill area has no width; an empty or non-finite bar is not split either (Track = the bar, the rest empty).
    /// </summary>
    public static UixSatietySplit Compute(UixRect bar, float guiScale)
    {
        if (!float.IsFinite(bar.X) || !float.IsFinite(bar.Y) || !float.IsFinite(bar.Width) || !float.IsFinite(bar.Height)
            || !(bar.Width > 0f) || !(bar.Height > 0f))
        {
            return new UixSatietySplit(bar, default, default, default, false);
        }
        UixRect inner = UixStatbarLayout.Inner(bar, guiScale);
        float min = MinPartHeight(guiScale);
        float strip = Math.Max(min, UixPixel.RoundHalfUp(inner.Height / StripParts));
        float rest = inner.Height - strip;
        if (rest < min || !(inner.Width > 0f))
        {
            return new UixSatietySplit(bar, inner, default, inner, false);
        }
        return new UixSatietySplit(bar, inner, new UixRect(inner.X, inner.Y, inner.Width, strip),
            new UixRect(inner.X, inner.Y + strip, inner.Width, rest), true);
    }

    /// <summary>
    /// Whether the point (<paramref name="x"/>, <paramref name="y"/>) hovers the strip of a split: across the whole track, from the
    /// track's top edge (its border included) down to the strip's bottom, where the satiety part starts (left / top edges in, right /
    /// bottom out). Below that line the bar hovers as satiety.
    /// </summary>
    public static bool IsOnStrip(in UixSatietySplit split, float x, float y)
        => split.IsSplit && x >= split.Track.X && x < split.Track.Right && y >= split.Track.Y && y < split.Strip.Bottom;

    /// <summary>
    /// Corner radii of the strip's segments:<paramref name="radius"/> on the top corners (the track's rounded top),
    /// square at the bottom where the satiety part meets it, so the two read as one bar.
    /// </summary>
    public static UixCornerRadii StripRadii(float radius) => new(radius, radius, 0f, 0f);

    /// <summary>Corner radii of the satiety part's segments: square at the top (meets the strip), <paramref name="radius"/> at the bottom.</summary>
    public static UixCornerRadii BarRadii(float radius) => new(0f, 0f, radius, radius);
}

/// <summary>One satiety bar split (<see cref="UixSatietySplitLayout.Compute"/>).</summary>
/// <param name="Track">The whole bar: the one track and border drawn around both parts.</param>
/// <param name="Inner">The track's fill area (inside the border); the ticks span it. Empty for an empty or non-finite bar.</param>
/// <param name="Strip">The deficit strip's fill area (top part of <paramref name="Inner"/>); empty when not split.</param>
/// <param name="Bar">The satiety fill area (bottom part of <paramref name="Inner"/>; all of it when not split).</param>
/// <param name="IsSplit">Whether the bar was split.</param>
public readonly record struct UixSatietySplit(UixRect Track, UixRect Inner, UixRect Strip, UixRect Bar, bool IsSplit);

/// <summary>
/// The strip's flash: HydrateOrDiedrate toggles its <c>CustomShouldFlash</c> every 2.5 s while the deficit is severe (on 2.5 s, off 2.5 s)
/// and never draws it. Each rise of that flag (false to true) starts one vanilla flash pulse (<see cref="UixStatbarLayout.AdvanceFlash"/>:
/// FlashTime from 0, ends when the sine turns negative, about half a second), so a severe deficit pulses every 5 s. The flag is only read,
/// never written back. Ring only (around the whole bar, in the strip's colour), no jitter (the strip moves with the satiety bar).
/// </summary>
/// <param name="OwnerFlag">The owner's flag at the last advance.</param>
/// <param name="Flashing">Whether a pulse is running.</param>
/// <param name="FlashTime">The pulse's flash time (vanilla's FlashTime).</param>
/// <param name="Alpha">The pulse strength this frame (0..1; 0 when not flashing).</param>
public readonly record struct UixDeficitFlash(bool OwnerFlag, bool Flashing, float FlashTime, float Alpha)
{
    /// <summary>Advances <paramref name="previous"/> by <paramref name="deltaTime"/> seconds with the owner's current flag.</summary>
    public static UixDeficitFlash Advance(in UixDeficitFlash previous, bool ownerFlag, float deltaTime)
    {
        bool start = ownerFlag && !previous.OwnerFlag;
        UixStatbarFlash flash = UixStatbarLayout.AdvanceFlash(previous.Flashing || start, start ? 0f : previous.FlashTime, deltaTime);
        return new UixDeficitFlash(ownerFlag, flash.ShouldFlash, flash.FlashTime, flash.Alpha);
    }
}

/// <summary>
/// The deficit strip's fill colour through its style class <see cref="ClassName"/> (the extra HUD bar naming,
/// <see cref="UixExtraStatbarStyles.ClassName"/> of HydrateOrDiedrate's element key): default = HydrateOrDiedrate's orange
/// (<see cref="OwnColor"/>, 1 / 0.5 / 0 at 0.7) made opaque like the built-in fills. The drawn colour is the class's Normal <c>FillFrom</c>,
/// from which the stat bar paint derives the gradient and the flash ring; there is no own track: the strip fills the top of the satiety
/// bar's one track (<see cref="UixStatbarStyles.Track"/>, <see cref="UixSatietySplitLayout"/>). A style document naming the class overrides it.
/// </summary>
public static class UixHydrateOrDiedrateDeficitStyles
{
    /// <summary>HydrateOrDiedrate's element key of the deficit bar.</summary>
    public const string ElementKey = "nutritionDeficitStatbar";

    /// <summary>The strip's class: <c>hud.statbar.hydrateordiedrate.nutritiondeficitstatbar</c>.</summary>
    public const string ClassName = UixExtraStatbarStyles.ClassPrefix + UixHydrateOrDiedrateStats.ModId + ".nutritiondeficitstatbar";

    /// <summary>HydrateOrDiedrate's own colour of the deficit bar (<c>new double[] { 1.0, 0.5, 0.0, 0.7 }</c>).</summary>
    public static readonly UixColor OwnColor = new(1f, 0.5f, 0f, 0.7f);

    /// <summary>The default fill: <see cref="OwnColor"/> at alpha 1.</summary>
    public static UixColor DefaultColor(UixTheme theme) => UixExtraStatbarStyles.DefaultColor(theme, OwnColor);

    /// <summary>The built-in class default: every state the flat <see cref="DefaultColor"/> fill.</summary>
    public static UixStateStyles Defaults(UixTheme theme) => UixExtraStatbarStyles.Defaults(theme, OwnColor);

    /// <summary>The strip colour a resolved class gives: its Normal <c>FillFrom</c>.</summary>
    public static UixColor BarColor(UixStateStyles styles) => UixExtraStatbarStyles.BarColor(styles);

    internal static void RegisterBuiltIns() => UixStyleRegistry.Register(ClassName, Defaults);
}
