// Main-menu Settings screen (FEAT-0062): the in-game BetterUIX settings window (FEAT-0056, UixSettingsWindowLayout) shown on the
// main menu, in the area right of the floating ornate buttons and above the bottom bar.
//
// C# counterparts (sync test pending; this module stays outside js/interfaces.js until it exists):
//   MAIN_MENU_SETTINGS          <- UixMainMenuSettingsLayout consts (BetterUIX.Controls/Vanilla/UixMainMenuSettingsLayout.cs)
//   mainMenuSettingsSize        <- UixMainMenuSettingsLayout.Size
//   mainMenuSettingsLayout      <- UixMainMenuSettingsLayout.Compute
//   settingsWindowLayoutForSize <- UixSettingsWindowLayout.ComputeForSize (BetterUIX.Controls/Vanilla/UixSettingsModel.cs; the measured
//                                  page list column: interfaces.js settingsNavWidth <- NavWidthFor)

import { DIALOG_SHELL, MAIN_MENU_SCREEN, SETTINGS_WINDOW, settingsNavWidth } from './interfaces.js';
import { safeScale } from './pixel.js';

export const MAIN_MENU_SETTINGS = {
  columnGap: 24,
  top: 24,
  right: 24,
  barGap: 24,
  maxWidth: 950,
  maxHeight: 740,
  minWidth: 560,
  minHeight: 400,
};

const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
const clamp = (v, lo, hi) => Math.min(Math.max(v, lo), hi);
const rect = (x, y, w, h) => ({ x, y, w, h });

/** UixMainMenuSettingsLayout.Size: the window size (unscaled) for an area (unscaled), clamped to min .. max (vanilla's 950 x 740). */
export function mainMenuSettingsSize(areaWidth, areaHeight) {
  const M = MAIN_MENU_SETTINGS;
  const w = Number.isFinite(areaWidth) ? areaWidth : M.maxWidth;
  const h = Number.isFinite(areaHeight) ? areaHeight : M.maxHeight;
  return { w: Math.floor(clamp(w, M.minWidth, M.maxWidth)), h: Math.floor(clamp(h, M.minHeight, M.maxHeight)) };
}

/**
 * UixMainMenuSettingsLayout.Compute: the settings area right of the button column (vanilla's sidebar width, scaled) from
 * MAIN_MENU_SETTINGS.top down to MAIN_MENU_SETTINGS.barGap above the bottom bar, and the window in it. Size: the area clamped to
 * min 560 x 400 .. max 950 x 740 (unscaled; the in-game cap stays 880 x 600). Position: centred; a window wider than the area starts
 * at the area's left edge (never in the gap next to the buttons) unless that pushes it off the right screen edge; vertically centred,
 * clamped between the window top and the bar. Returns { area, size: {w, h} unscaled, window: rect (screen px), fits }.
 */
export function mainMenuSettingsLayout(windowWidth, windowHeight, scale, sidebarWidth) {
  const M = MAIN_MENU_SETTINGS;
  const s = safeScale(scale);
  const W = fin(windowWidth);
  const H = fin(windowHeight);
  const side = fin(sidebarWidth);
  const barTop = H - Math.min(H, MAIN_MENU_SCREEN.barHeight * s);
  const ax = side + M.columnGap * s;
  const ay = M.top * s;
  const area = rect(ax, ay, Math.max(0, W - M.right * s - ax), Math.max(0, barTop - M.barGap * s - ay));
  const size = mainMenuSettingsSize(area.w / s, area.h / s);
  const w = size.w * s;
  const h = size.h * s;
  let x = Math.max(area.x, Math.floor(area.x + (area.w - w) / 2));
  x = Math.max(0, Math.min(x, W - w));
  const y = clamp(Math.floor(area.y + (area.h - h) / 2), 0, Math.max(0, barTop - h));
  const window = rect(x, y, w, h);
  const fits = x >= area.x && y >= area.y && x + w <= area.x + area.w + 0.5 && y + h <= area.y + area.h + 0.5;
  return { area, size, window, fits };
}

/**
 * UixSettingsWindowLayout.ComputeForSize: search, page list, Back (left column) and the content area for a given window size. navPreferred:
 * the width the measured page list needs (0 = not measured); the column is settingsNavWidth (navWidth .. navMaxWidth / navMaxRatio).
 */
export function settingsWindowLayoutForSize(width, height, navPreferred = 0) {
  const S = SETTINGS_WINDOW;
  const pad = DIALOG_SHELL.padding;
  const top = DIALOG_SHELL.contentTop;
  const bottom = height - pad;
  const navW = settingsNavWidth(width, navPreferred);
  const search = rect(pad, top, navW, S.searchHeight);
  const back = rect(pad, bottom - S.backHeight, navW, S.backHeight);
  const navTop = search.y + search.h + S.navGap;
  const nav = rect(pad, navTop, navW, Math.max(0, back.y - S.navGap - navTop));
  const contentX = pad + navW + S.columnGap;
  const content = rect(contentX, top, Math.max(0, width - pad - contentX), Math.max(0, bottom - top));
  return { width, height, search, nav, back, content };
}
