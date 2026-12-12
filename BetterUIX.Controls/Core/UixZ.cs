namespace BetterUIX.Controls.Core;

/// <summary>
/// Named ortho depths of the STYLE-GUIDE section 11 bands (audit LZ-01 / LZ-02): draw calls take their z from here, from
/// <c>composer.zDepth</c> / an element's <c>ZDepth</c> plus a named offset, or from a private named constant listed in section 11 -
/// never a literal. The GUI draws with depth test LEQUAL: a larger z is in front.
/// </summary>
public static class UixZ
{
    /// <summary>Modal scrim (<c>UixModal</c> backdrop, main-menu settings confirm scrim): behind the dialog content band.</summary>
    public const float ModalScrim = 40f;

    /// <summary>
    /// HUD / menu base and the default dialog content depth (vanilla's GUI z 50): machine gauge parts, Mods screen / mod manager
    /// draws, HUD panels, the default of <c>UixElement.ZDepth</c> and of the shape / text / icon draw calls.
    /// </summary>
    public const float Base = 50f;

    /// <summary>HUD overlays: the discovery banner rules (<c>HudReplacementPatch</c>).</summary>
    public const float Discovery = 59f;

    /// <summary>
    /// HUD overlays: the cinematic title cards (<c>UixTitleCardHud</c>; drawn without depth writes from a HUD dialog whose draw order puts
    /// it after the other HUDs), just under the error toast.
    /// </summary>
    public const float TitleCard = 95f;

    /// <summary>HUD overlays: the in-game error toast (<c>HudReplacementPatch</c>), the top of the 59-99 band.</summary>
    public const float ErrorToast = 99f;

    /// <summary>
    /// Slot tags above their grid (<c>UixSlotGridRenderer</c>): owner z + 200, so a grid at the base depth 50 keeps vanilla's
    /// "unavailable" cross depth 250.
    /// </summary>
    public const float SlotTagOffset = 200f;

    /// <summary>Popup layer: owner z + 250 (<c>UixPopupElement</c> panels, the slider value bubble).</summary>
    public const float PopupOffset = 250f;

    /// <summary>Screen tooltips of menu screens and the hotbar (Worlds / world edit <c>TipZ</c>, <c>UixHotbarHud.TooltipZ</c>).</summary>
    public const float ScreenTooltip = 300f;

    /// <summary>Top HUD tooltips: the themed item tooltip card (<c>LegacyHudRestylePatch</c>).</summary>
    public const float TopHudTooltip = 1000f;

    /// <summary>Layer step inside a top HUD tooltip: the item preview well over its card (1000.5).</summary>
    public const float TopHudTooltipInner = TopHudTooltip + 0.5f;

    /// <summary>Slot tags and the "unavailable" cross of a grid drawn at <paramref name="ownerZ"/>: owner + <see cref="SlotTagOffset"/>.</summary>
    public static float Tag(float ownerZ) => ownerZ + SlotTagOffset;

    /// <summary>The popup layer of an element drawn at <paramref name="ownerZ"/>: owner + <see cref="PopupOffset"/>.</summary>
    public static float Popup(float ownerZ) => ownerZ + PopupOffset;
}
