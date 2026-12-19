// Main-menu Mods window (FEAT-0063: BetterUIX restyle of BetterMods' Mods screen; vanilla GuiScreenMods stays vanilla without
// BetterMods). C# phase: the look below is implemented paint-only in BetterUIX/Vanilla/MainMenu/ModsScreen.
//
// SYNC: each flat `export const` block mirrors one C# constant block (keys = the C# names in camelCase); a sync test compares them
// like js/interfaces.js:
//   MODS_WINDOW -> UixModsScreenLayout (BetterUIX.Controls/Vanilla/UixModsScreenLayout.cs: menu clearance, banners; the detail*
//                                       values belong to the detail pane REMOVED on user request 2026-12-05: kept for the sync
//                                       test until the C# members go, unused by the mock)
//   MODS_CARD   -> UixModCardLayout    (same file: one BetterMods card; every value is BetterMods' ModCellLayout / ModCard constant,
//                                       so the BetterUIX paint lands on BetterMods' hit tests)
//   MODS_STYLE  -> UixModsScreenStyles (BetterUIX.Controls/Vanilla/UixModsScreenStyles.cs: alphas / mixes of the mods.* classes)
//   MODS_TEXT   -> UixModsScreenText   (UixModsScreenLayout.cs: BetterMods' texts shown verbatim)
//   MODS_MANAGER -> UixModManagerLayout (BetterUIX.Controls/Vanilla/UixModManagerLayout.cs: the mod manager layout, mockup mm-c,
//                                         user-approved variant C: title bar, header, profile sidebar, toolbar, chips, list, status bar)
//   MODS_ROW     -> UixModRowLayout     (same file: one 52 px mod row of that layout)
//   STATUS_BAR   -> UixStatusBarStyles  (BetterUIX.Controls/Controls/UixStatusBarStyles.cs: the generic status bar strip, class statusbar)
// Playground-only geometry of the mock window (no C# counterpart: in game the window is BetterMods' dialog) is in MODS_MOCK.
// The pure functions mirror the C# ones named in their comments; the list logic (filter / sort / count / master / header status /
// fitCardButtons) mirrors BetterMods' ModListView / ModUpdateUi (in game BetterUIX reads BetterMods' results, it does not recompute).

import { DIALOG_SHELL } from './interfaces.js';

export const MODS_WINDOW = {
  detailWidth: 292,
  detailGap: 10,
  detailMinListWidth: 470,
  menuColumn: 303,
  sidebarGap: 15,
  screenMargin: 15,
  detailPadding: 10,
  detailIconSize: 52,
  detailHeaderHeight: 56,
  detailRowHeight: 28,
  detailButtonHeight: 26,
  detailRowGap: 6,
  bannerPadding: 4,
};

export const MODS_CARD = {
  iconSize: 88,
  cellPadding: 4,
  iconOffset: 5,
  iconTextGap: 15,
  switchColumn: 40,
  switchBox: 25,
  versionTextGap: 10,
  dimInset: 2,
  versionMaxWidth: 120,
  buttonPadX: 8,
  buttonPadY: 3,
  buttonGap: 6,
  buttonMaxLabel: 160,
  vanillaMinRowHeight: 73,
  switchSquare: 36,
  switchScale: 0.75,
  triggerArrowColumn: 26,
  triggerPadX: 5,
};

export const MODS_STYLE = {
  offContentAlpha: 0.55,
  errorFillMix: 0.12,
  selectedRingAlpha: 0.9,
  hoverFillAlpha: 0.5,
  iconWellAlpha: 0.55, // unused since the icon well is opaque (MODS_MOCK.iconBackground); kept for the sync test
  remoteVersionAlpha: 0.55,
  toneTextLighten: 0.25,
  selectedRingWidth: 2,
};

export const MODS_TEXT = {
  heading: 'Installed mods',
  restartVersion: 'Restart needed - version changed',
  restartTurnedOff: 'Restart needed - mod turned off',
  readOnly: 'Not saving - config unreadable',
  shortcutFailed: 'Add Shortcut failed',
  filterPlaceholder: 'Filter mods',
  apply: 'Apply Profile',
};

export const MODS_MANAGER = {
  titleBarHeight: 26,
  contentGap: 6,
  headerHeight: 28,
  gap: 8,
  sidebarWidth: 184,
  sidebarGap: 12,
  controlHeight: 28,
  chipRowHeight: 26,
  chipGap: 8,
  statusBarHeight: 30,
  filterWidth: 240,
  minFilterWidth: 120,
  scrollbarGap: 3,
  closeButtonSize: 20,
  closeHitSlop: 2,
  profileItemHeight: 30,
  profileItemGap: 2,
  groupLabelHeight: 18,
  sidebarRowGap: 6,
  buttonGap: 6,
  buttonPadX: 12,
  countWidth: 140,
  bulkToggleSize: 25,
  minListHeight: 120,
  minMainWidth: 380,
  minContentWidth: 576,
  fitHintHeight: 32,
};

export const MODS_ROW = {
  rowHeight: 52,
  rowGap: 4,
  iconSize: 40,
  padLeft: 6,
  columnGap: 10,
  menuSize: 28,
  versionWidth: 64,
  versionHeight: 22,
  versionPadX: 6,
  versionChevronColumn: 14,
  switchColumn: 40,
  lineOffset: 9,
  badgeHeight: 16,
  badgePadX: 6,
  badgeGap: 6,
  iconButtonGap: 6,
};

export const STATUS_BAR = {
  ruleAlpha: 0.7,
  ruleWidth: 1,
  paddingTop: 2,
  textInset: 2,
};

/** Playground-only: the mock window's rows (in game the rows are BetterMods' dialog; GUI scale 1 units). */
export const MODS_MOCK = {
  defaultWidth: 920,
  defaultHeight: 640,
  minWidth: 600,
  minHeight: 420,
  headerHeight: 30,
  tabsHeight: 32,
  bannerHeight: 46,
  toolbarHeight: 32,
  rowGap: 8,
  footerHeight: 32,
  footerGap: 10,
  listPadding: 4,
  scrollGutter: 12,
  filterWidth: 220,
  sortWidth: 150,
  cardGap: 4,
  cellPadX: 7,
  buttonHeight: 22,
  // Mirror of the C# string UixModsScreenStyles.VanillaIconBackground (the sync test reads numbers only): vanilla's dialog brown
  // (#403529 + soil.png at 64/255 = #483A2C) under the list inset (15 % black) = what vanilla's Mods screen shows under an icon.
  iconBackground: '#3D3125',
};

// ---------- pure logic (ports of BetterUIX.Controls) ----------

const rect = (x, y, w, h) => ({ x, y, w: Math.max(0, w), h: Math.max(0, h) });

/** UixModsScreenLayout.AvailableWidthPx: the widest a dialog may be right of the menu column (BetterMods' MenuLayout). */
export function modsAvailableWidth(windowW, scale = 1, sidebarShown = true) {
  const M = MODS_WINDOW;
  const left = sidebarShown ? (M.menuColumn + M.sidebarGap) * scale : M.screenMargin * scale;
  return Math.max(0, windowW - left - M.screenMargin * scale);
}

/** UixModsScreenLayout.FitsDetail (pane removed 2026-12-05; kept with the C# member for the sync test). */
export function modsFitsDetail(dialogW, availableW, listW, scale = 1) {
  const M = MODS_WINDOW;
  return listW >= M.detailMinListWidth && dialogW + (M.detailGap + M.detailWidth) * scale <= availableW;
}

/** UixModsScreenLayout.Detail (pane removed 2026-12-05; kept with the C# member for the sync test). */
export function modsDetailLayout(width, height, buttons, versionRow) {
  const M = MODS_WINDOW;
  const p = M.detailPadding;
  const w = Math.max(0, width - 2 * p);
  let y = p;
  const header = rect(p, y, w, M.detailHeaderHeight);
  y += M.detailHeaderHeight + M.detailRowGap;
  const toggle = rect(p, y, w, M.detailRowHeight);
  y += M.detailRowHeight + M.detailRowGap;
  let version = rect(0, 0, 0, 0);
  if (versionRow) {
    version = rect(p, y, w, M.detailRowHeight);
    y += M.detailRowHeight + M.detailRowGap;
  }
  const n = Math.max(0, buttons);
  const buttonsHeight = n === 0 ? 0 : n * M.detailButtonHeight + (n - 1) * M.detailRowGap;
  const buttonsTop = Math.max(y, height - p - buttonsHeight);
  const buttonRects = Array.from({ length: n }, (_, i) => rect(p, buttonsTop + i * (M.detailButtonHeight + M.detailRowGap), w, M.detailButtonHeight));
  const bodyBottom = n === 0 ? height - p : buttonsTop - M.detailRowGap;
  return { header, toggle, version, body: rect(p, y, w, bodyBottom - y), buttons: buttonRects };
}

/** UixModsScreenText.NoticeTone: BetterMods' read-only and failed-shortcut notices are errors, the rest warnings. */
export function noticeTone(text) {
  return text === MODS_TEXT.readOnly || text === MODS_TEXT.shortcutFailed ? 'danger' : 'warning';
}

/** UixModCardLayout.MiddleLine: authors, " - ", the description's first line. */
export function cardMiddleLine(authors, description) {
  const first = (t) => String(t ?? '').split(/\r|\n/)[0].trim();
  const by = (authors ?? []).map(first).filter(Boolean).join(', ');
  const desc = first(description);
  if (!by) return desc;
  return desc ? `${by} - ${desc}` : by;
}

/**
 * The mock window's size and position on a screenW x screenH main menu (GUI scale 1 units): the free area right of the menu column
 * above the bottom bar, minus the margins; default size clamped to it, centred in it.
 */
export function modsWindowRect(screenW, screenH, barHeight) {
  const M = MODS_WINDOW;
  const K = MODS_MOCK;
  const left = M.menuColumn + M.sidebarGap;
  const areaW = Math.max(0, screenW - left - M.screenMargin);
  const areaH = Math.max(0, screenH - barHeight - 2 * M.screenMargin);
  const w = Math.max(Math.min(K.defaultWidth, areaW), Math.min(K.minWidth, areaW));
  const h = Math.max(Math.min(K.defaultHeight, areaH), Math.min(K.minHeight, areaH));
  return rect(left + (areaW - w) / 2, M.screenMargin + (areaH - h) / 2, w, h);
}

/**
 * The mock window's rows (window coordinates, border included), top to bottom: header (heading, update status, header buttons),
 * profile tabs, 0..n banners, toolbar (filter, sort, count, master checkbox over the cards' switch column), body (the card list,
 * full width: no detail pane since 2026-12-05), footer (Export / Import left, Apply Profile centred, Reload / Open Mods Folder right).
 */
export function modsWindowLayout(w, h, { padding = DIALOG_SHELL.padding, contentTop = DIALOG_SHELL.contentTop, banners = 0 } = {}) {
  const M = MODS_WINDOW;
  const K = MODS_MOCK;
  const x = padding;
  const cw = w - 2 * padding;
  let y = contentTop;
  const header = rect(x, y, cw, K.headerHeight);
  y += K.headerHeight + K.rowGap;
  const tabs = rect(x, y, cw, K.tabsHeight);
  y += K.tabsHeight + K.rowGap;
  const bannerRects = [];
  for (let i = 0; i < banners; i++) {
    bannerRects.push(rect(x, y, cw, K.bannerHeight));
    y += K.bannerHeight + K.rowGap;
  }
  const toolbar = rect(x, y, cw, K.toolbarHeight);
  y += K.toolbarHeight + K.rowGap;
  const footer = rect(x, h - padding - K.footerHeight, cw, K.footerHeight);
  const bodyH = footer.y - K.footerGap - y;
  const list = rect(x, y, cw, bodyH);
  const cardWidth = cw - 2 * K.listPadding - K.scrollGutter;
  // The master checkbox sits over the cards' switch column (BetterMods' ModListToolbar.CardBoxX).
  const masterX = x + K.listPadding + cardWidth - MODS_CARD.switchColumn;
  return { header, tabs, banners: bannerRects, toolbar, list, footer, cardWidth, masterX };
}

/** UixModCardLayout.MinRowHeight: BetterMods' fixed card height (padding on top), max(73, 88 - 4 + 10 / scale). */
export function modCardMinRowHeight(scale = 1) {
  const C = MODS_CARD;
  return Math.max(C.vanillaMinRowHeight, C.iconSize - C.cellPadding + 10 / scale);
}

/**
 * UixModCardLayout at GUI scale 1 for a card of outer width w (card coordinates, origin at the cell's outer corner; BetterMods'
 * zones): icon, text indent, content right edge, the on/off column, the top line, the button row and the middle line.
 */
export function modCardLayout(w) {
  const C = MODS_CARD;
  const K = MODS_MOCK;
  const padX = K.cellPadX;
  const padY = C.cellPadding;
  const height = modCardMinRowHeight(1) + 2 * padY;
  const innerW = w - 2 * padX;
  const icon = rect(padX + C.iconOffset, padY + C.iconOffset, C.iconSize, C.iconSize);
  const textX = padX + C.iconSize + C.iconTextGap;
  const clickSplit = innerW - C.switchColumn;
  const textRight = Math.min(padX + innerW - C.switchColumn - C.versionTextGap, clickSplit);
  const switchCol = rect(clickSplit, 0, w - clickSplit, height);
  const topLineCentre = 2 * padY + C.switchBox / 2;
  const topLineBottom = topLineCentre + C.switchBox / 2;
  const rowBottom = Math.min(padY + C.iconOffset + C.iconSize, height - C.iconOffset);
  const buttonRow = rect(textX, rowBottom - K.buttonHeight, textRight - textX, K.buttonHeight);
  const topLine = rect(textX, topLineCentre - 11, textRight - textX, 22);
  const middleCentre = (topLineBottom + buttonRow.y) / 2;
  const middle = rect(textX, middleCentre - 10, textRight - textX, 20);
  // UixModCardLayout.Switch: switchScale of the base square, right-aligned to the base square centred on vanilla's on/off box.
  const boxCentreX = padX + innerW - C.switchBox - 4 + C.switchBox / 2;
  const side = C.switchSquare * C.switchScale;
  const switchSquare = rect(boxCentreX + C.switchSquare / 2 - side, topLineCentre - side / 2, side, side);
  return { height, icon, textX, textRight, clickSplit, switchCol, switchSquare, buttonRow, topLine, topLineCentre, middle };
}

/** BetterMods' ModListView.Filter: name or mod id contains the text (case-insensitive); blank = everything. */
export function filterMods(mods, text) {
  const q = (text ?? '').trim().toLowerCase();
  if (!q) return mods.slice();
  return mods.filter((m) => m.name.toLowerCase().includes(q) || m.id.toLowerCase().includes(q));
}

export const SORT_MODES = ['name', 'enabled', 'updates'];
export const SORT_LABELS = { name: 'Sort: Name', enabled: 'Sort: Enabled first', updates: 'Sort: Updates first' };

/** BetterMods' ModListView.Sort (stable): Name; Enabled first; Updates first (each part by name). */
export function sortMods(mods, mode, isOn, hasUpdate) {
  const byName = (a, b) => a.name.localeCompare(b.name, undefined, { sensitivity: 'base' });
  const rows = mods.slice().sort(byName);
  if (mode === 'enabled') return [...rows.filter(isOn), ...rows.filter((m) => !isOn(m))];
  if (mode === 'updates') return [...rows.filter(hasUpdate), ...rows.filter((m) => !hasUpdate(m))];
  return rows;
}

/** BetterMods' ModListView.CountText: "N of M on", prefixed "K shown · " while a filter is active. */
export function modsCountText(on, total, shown, filtering) {
  const count = `${Math.max(0, on)} of ${Math.max(0, total)} on`;
  return filtering ? `${Math.max(0, shown)} shown · ${count}` : count;
}

/** BetterMods' bulk toggle state over the shown, switchable rows: 'all' | 'some' | 'none'. */
export function masterState(shown, switchable, isOn) {
  const rows = shown.filter(switchable);
  const on = rows.filter(isOn).length;
  if (rows.length === 0 || on === 0) return 'none';
  return on === rows.length ? 'all' : 'some';
}

const vparts = (v) => String(v).split(/[.-]/).map((p) => (/^\d+$/.test(p) ? Number(p) : p));
/** Semver-ish compare (numeric parts; enough for the samples). */
export function compareVersions(a, b) {
  const x = vparts(a);
  const y = vparts(b);
  for (let i = 0; i < Math.max(x.length, y.length); i++) {
    const p = x[i] ?? 0;
    const q = y[i] ?? 0;
    if (p === q) continue;
    if (typeof p === 'number' && typeof q === 'number') return p - q;
    return String(p).localeCompare(String(q));
  }
  return 0;
}

/**
 * BetterMods' ModUpdateUi.HeaderStatus (the outcome after a finished check): the status line, its tone and the header button.
 * exact = mods with a release for the running game, older = mods with only an older-game release.
 */
export function headerStatus(exact, older, gameVersion) {
  if (exact > 0) {
    const s = `${exact} update${exact === 1 ? '' : 's'} available`;
    return { text: older > 0 ? `${s} · ${older} only for an older game - confirm on the card` : s, tone: 'success', button: 'Update all' };
  }
  if (older > 0) return { text: `${older} update${older === 1 ? '' : 's'} only for an older game - confirm on the card`, tone: 'warning', button: 'Check again' };
  return { text: `No newer releases for ${gameVersion}`, tone: 'muted', button: 'Check again' };
}

/** ModCard priority drop: optional buttons go first, then normal; essential ones are kept (elided). */
export function fitCardButtons(buttons, width, measure) {
  const C = MODS_CARD;
  // An icon button (BetterMods' ModCardButton.Icon) is a square as tall as the button row.
  const widthOf = (b) => (b.icon ? MODS_MOCK.buttonHeight : Math.min(C.buttonMaxLabel, measure(b.label)) + 2 * C.buttonPadX);
  const total = (list) => list.reduce((s, b) => s + widthOf(b), 0) + Math.max(0, list.length - 1) * C.buttonGap;
  let kept = buttons.slice();
  for (const drop of ['optional', 'normal']) {
    while (total(kept) > width && kept.some((b) => b.priority === drop)) {
      const i = kept.findIndex((b) => b.priority === drop);
      kept.splice(i, 1);
    }
  }
  return kept;
}
