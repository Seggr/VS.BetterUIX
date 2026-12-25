// BetterMods' Mod Profiles window in a world as BetterUIX paints it (C# in BetterUIX.Controls/Vanilla/UixBetterModsIngame.cs). The
// restyle is paint-only: these are BetterMods' own numbers, and BetterUIX only places what it paints with them.
//
// SYNC: each flat `export const` block mirrors one C# constant block (keys = the C# names in camelCase):
//   BM_INGAME -> UixBetterModsIngameLayout (profile list and tabs, chips, classic cards, version menu, rename panel, empty list)
//   BM_ACCENT -> UixProfileAccent          (bar of the viewed profile, class mods.profile.accent; also on the main menu)
// The functions below are ports of the C# ones.

import { safeScale } from './pixel.js';

export const BM_INGAME = {
  profileItem: 30,
  profileGap: 2,
  profileLabelX: 14,
  dot: 7,
  dotRight: 10,
  dotGap: 6,
  tabPadX: 9,
  tabUnderline: 2,
  badgeSize: 11,
  cardTitleSize: 18,
  updateMarker: 16,
  updateMarkerGap: 6,
  cardTitleGap: 10,
  versionNoteGap: 5,
  chipGap: 8,
  chipCountGap: 5,
  chipFitPad: 6,
  menuHintGap: 4,
  menuPad: 5,
  menuEntryX: 10,
  menuMarker: 14,
  menuMarkerGap: 7,
  renamePad: 6,
  renameStatusGap: 12,
  emptyIcon: 30,
  emptyIconY: -31,
  emptyLineY: 5,
  emptyHintY: 32,
  emptyLineSize: 16,
  emptyHintSize: 13,
  menuTextX: 36,
};

export const BM_ACCENT = {
  x: 3,
  insetY: 6,
  width: 3,
  radius: 1.5,
};

/** UixProfileAccent.Rect: the bar in an item's rectangle; no size when there is no room for it. */
export function profileAccent(item, scale) {
  const s = safeScale(scale);
  const h = item.h - 2 * BM_ACCENT.insetY * s;
  return h <= 0 || item.w < (BM_ACCENT.x + BM_ACCENT.width) * s
    ? { x: item.x, y: item.y, w: 0, h: 0 }
    : { x: item.x + BM_ACCENT.x * s, y: item.y + BM_ACCENT.insetY * s, w: BM_ACCENT.width * s, h };
}

/** UixBetterModsIngameLayout.ProfileTextRight: right end of a profile's name in an item `width` px wide; applied: it carries the dot. */
export function profileTextRight(width, applied, scale) {
  return width - (BM_INGAME.dotRight + (applied ? BM_INGAME.dot + BM_INGAME.dotGap : 0)) * scale;
}

/** UixBetterModsIngameLayout.EmptyPlaces: a list `height` high too low for the icon has only the two lines, around its middle. */
export function emptyPlaces(height) {
  const G = BM_INGAME;
  return height >= 2 * (G.emptyIcon / 2 - G.emptyIconY)
    ? { icon: true, lineY: G.emptyLineY, hintY: G.emptyHintY }
    : { icon: false, lineY: (G.emptyLineY - G.emptyHintY) / 2, hintY: (G.emptyHintY - G.emptyLineY) / 2 };
}
