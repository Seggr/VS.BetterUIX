using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Layout of vanilla's main-menu message screen (<c>GuiScreenMessage</c>: a title, a text and a Back button, e.g. "Unable to save
/// changes" when Modify World cannot open the save) shown as a themed card (<see cref="UixVanillaUiConfig.ReplaceMainMenuMessage"/>;
/// pure; playground mirror <c>MAIN_MENU_MESSAGE</c> / <c>mainMenuMessageLayout</c> in <c>playground/js/mainmenu-message-consts.js</c>).
/// The card is the modal surface (<c>UixModalContent</c>: title bar with the close button, muted body, footer) drawn on top of the home
/// layer:
/// <list type="bullet">
/// <item>Area: the main-menu content area right of the button column and above the bottom bar, the same one the Settings window uses
/// (<see cref="UixMainMenuSettingsLayout.Compute"/>'s <c>Area</c>, screen pixels).</item>
/// <item>Width: <see cref="Width"/> (modal preset M, App. A D17; vanilla's text column is 500 wide), never wider than the area minus
/// <see cref="UixModalLayout.ScreenMargin"/> per side (<c>UixModalContent</c> clamps it to the max width it is given).</item>
/// <item>Height: from the text; a body taller than <see cref="MaxBodyHeight"/> scrolls inside the card, so the card fits the area minus
/// <see cref="UixModalLayout.ScreenMargin"/> top and bottom (at least <see cref="MinBodyHeight"/> of body on a tiny area).</item>
/// <item>Position: centred in the area (half-up rounded screen-pixel offsets), never above or left of the window origin.</item>
/// </list>
/// </summary>
public static class UixMainMenuMessageLayout
{
    /// <summary>Card width, unscaled: the modal preset M (<see cref="UixModalLayout.DefaultWidth"/>, App. A D17).</summary>
    public const float Width = UixModalLayout.DefaultWidth;

    /// <summary>The smallest body view (unscaled, about two body lines) kept on a very short area; the card may then exceed it.</summary>
    public const float MinBodyHeight = 40f;

    /// <summary>
    /// The content area (screen pixels) for a game window of <paramref name="windowWidth"/> x <paramref name="windowHeight"/> at GUI
    /// scale <paramref name="scale"/> with the sidebar <paramref name="sidebarWidth"/> screen pixels wide: the Settings window's area.
    /// </summary>
    public static UixRect Area(float windowWidth, float windowHeight, float scale, float sidebarWidth)
        => UixMainMenuSettingsLayout.Compute(windowWidth, windowHeight, scale, sidebarWidth).Area;

    /// <summary>
    /// The tallest body view (unscaled) before the body scrolls, for an area <paramref name="areaHeight"/> high (unscaled) and a card
    /// whose title bar and footer are <paramref name="titleBarHeight"/> and <paramref name="footerHeight"/> high (unscaled): the area
    /// minus <see cref="UixModalLayout.ScreenMargin"/> top and bottom, the title bar, the body padding (top and bottom) and the footer;
    /// at least <see cref="MinBodyHeight"/>. Non-finite / negative inputs count as 0.
    /// </summary>
    public static float MaxBodyHeight(float areaHeight, float titleBarHeight, float footerHeight)
    {
        float chrome = Fin(titleBarHeight) + 2f * UixModalLayout.BodyPadding + Fin(footerHeight);
        return Math.Max(MinBodyHeight, Fin(areaHeight) - 2f * UixModalLayout.ScreenMargin - chrome);
    }

    /// <summary>
    /// The card rectangle (screen pixels) for a card of <paramref name="cardWidth"/> x <paramref name="cardHeight"/> (unscaled) at GUI
    /// scale <paramref name="scale"/> (&lt;= 0 / NaN → 1), centred in <paramref name="area"/> (screen pixels) with half-up rounded
    /// offsets, clamped to the window origin (x, y &gt;= 0). Non-finite / negative sizes count as 0.
    /// </summary>
    public static UixRect Card(float cardWidth, float cardHeight, UixRect area, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float w = Fin(cardWidth) * s;
        float h = Fin(cardHeight) * s;
        float x = area.X + UixPixel.RoundHalfUp((Fin(area.Width) - w) / 2f);
        float y = area.Y + UixPixel.RoundHalfUp((Fin(area.Height) - h) / 2f);
        return new UixRect(Math.Max(0f, x), Math.Max(0f, y), w, h);
    }

    private static float Fin(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
