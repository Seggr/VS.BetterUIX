// Main-menu message screen (vanilla GuiScreenMessage: title, text, Back; ReplaceMainMenuMessage): the modal surface (card, title bar
// with the close button, muted body, a Primary Back button) centred in the main-menu content area, on top of the home layer.
//
// C# counterparts (sync test pending; this module stays outside js/interfaces.js until it exists):
//   MAIN_MENU_MESSAGE              <- UixMainMenuMessageLayout consts (BetterUIX.Controls/Vanilla/UixMainMenuMessage.cs)
//   mainMenuMessageArea            <- UixMainMenuMessageLayout.Area (= UixMainMenuSettingsLayout.Compute(...).Area)
//   mainMenuMessageMaxBodyHeight   <- UixMainMenuMessageLayout.MaxBodyHeight
//   mainMenuMessageCard            <- UixMainMenuMessageLayout.Card

import { MODAL_LAYOUT } from './controls-consts.js';
import { mainMenuSettingsLayout } from './mainmenu-settings-consts.js';
import { roundHalfUp, safeScale } from './pixel.js';

export const MAIN_MENU_MESSAGE = {
  /** Card width (unscaled): the modal preset M (MODAL_LAYOUT.defaultWidth, App. A D17). */
  width: 480,
  /** The smallest body view (unscaled) kept on a very short area. */
  minBodyHeight: 40,
};

const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);

/** UixMainMenuMessageLayout.Area: the content area (screen px), the same as the main-menu Settings window's. */
export function mainMenuMessageArea(windowWidth, windowHeight, scale, sidebarWidth) {
  return mainMenuSettingsLayout(windowWidth, windowHeight, scale, sidebarWidth).area;
}

/** UixMainMenuMessageLayout.MaxBodyHeight: area minus 16 top and bottom, title bar, body padding x 2, footer; at least minBodyHeight. */
export function mainMenuMessageMaxBodyHeight(areaHeight, titleBarHeight, footerHeight) {
  const chrome = fin(titleBarHeight) + 2 * MODAL_LAYOUT.bodyPadding + fin(footerHeight);
  return Math.max(MAIN_MENU_MESSAGE.minBodyHeight, fin(areaHeight) - 2 * MODAL_LAYOUT.screenMargin - chrome);
}

/** UixMainMenuMessageLayout.Card: the card (screen px) centred in the area with half-up rounded offsets, x / y >= 0. */
export function mainMenuMessageCard(cardWidth, cardHeight, area, scale) {
  const s = safeScale(scale);
  const w = fin(cardWidth) * s;
  const h = fin(cardHeight) * s;
  const x = area.x + roundHalfUp((fin(area.w) - w) / 2);
  const y = area.y + roundHalfUp((fin(area.h) - h) / 2);
  return { x: Math.max(0, x), y: Math.max(0, y), w, h };
}
