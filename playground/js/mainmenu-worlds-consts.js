// Merged Worlds window (main menu round 2, FEAT-0061; approved 2026-12-05, C# in BetterUIX.Controls/Vanilla/UixWorldsWindow.cs):
// Singleplayer + Multiplayer in ONE window.
//
// Every constant of the mock lives here in flat `export const NAME = { key: value };` blocks (keys = the C# names in camelCase),
// plus JS ports of the pure logic in BetterUIX.Controls (layout, sort, filter, formatting, server entries). Each block mirrors
// one C# class (sync tests: see worlds-csharp-handover.md in the session notes):
//   WORLDS_WINDOW  <- UixWorldsWindowLayout  (window rect on the main menu; shell: title bar, mode tabs, toolbar, footer)
//   WORLDS_LIST    <- UixWorldsListLayout    (list well and the one shared row layout of every list)
//   WORLDS_BADGE   <- UixWorldsBadgeLayout   (the compact badge of list rows and the world edit rows / facts / cards)
//   WORLDS_BUTTONS <- UixWorldsButtonWidths  (footer button widths; utility buttons collapse to icons when they do not fit)
//   WORLDS_PUBLIC  <- UixWorldsPublicLayout  (public server browser: filters row, detail panel, vanilla's mod list limits)
//   WORLDS_MODAL   <- UixWorldsModalLayout   (modal layer: server form, confirmations)
//   WORLDS_TOOLTIP <- UixWorldsTooltipLayout (singleplayer hover text; vanilla AddHoverText width 320)
//   WORLDS_STYLE   <- UixWorldsStyles        (alphas of the worlds.* style classes)
//   WORLDS_SORT    <- UixWorldSort, WORLDS_SERVER_SORT <- UixServerSort, WORLDS_MODE <- UixWorldsMode (sort keys, remembered mode)
// Logic ports: layout -> UixWorldsWindowLayout / UixWorldsListLayout; lists, formatting, servers -> UixWorldListFormat.

import { DIALOG_SHELL, MAIN_MENU } from './interfaces.js';
import { rowFit, rowGrow, rowTotal } from './controls-consts.js';
import { safeScale, roundHalfUp, centerUnscaled, stack, stackStart, stackTotal } from './pixel.js';

/** The window on the main menu (GUI units) and its shell: one size policy for both modes. */
export const WORLDS_WINDOW = {
  maxWidth: 900,
  maxHeight: 680,
  minWidth: 560,
  minHeight: 400,
  screenMargin: 24,
  tabsHeight: 34,
  tabsGap: 10,
  toolbarHeight: 34,
  toolbarGap: 8,
  searchWidth: 260,
  sortWidth: 180,
  countGap: 12,
  iconButtonSize: 34,
  alertHeight: 40,
  footerHeight: 34,
  footerGap: 10,
  footerButtonGap: 10,
  /** The mode tab's glyph size and the gap between its glyph, label and count. */
  tabGlyphSize: 16,
  tabInnerGap: 8,
  /** A tab's count pill is its count text plus this much (both sides together; .uix-tab__count). */
  tabCountPadding: 8,
};

/** The list well and the shared row (worlds, saved servers and public servers use the same row geometry). */
export const WORLDS_LIST = {
  listPadding: 4,
  scrollGutter: 12,
  rowHeight: 56,
  rowGap: 4,
  rowPaddingX: 10,
  iconSize: 36,
  iconGap: 12,
  /** Vanilla GuiElementMainMenuCell.unscaledRightBoxWidth: the right zone of a world / server row opens its edit screen. */
  editZoneWidth: 40,
  rowButtonSize: 30,
  rowButtonGap: 4,
  badgeGap: 6,
  emptyIconSize: 44,
  /** Empty state (worlds.empty): text block width (max, min), side margin, min top, stack gap, actions / hint gaps, button gap. */
  emptyMaxBodyWidth: 380,
  emptyMinBodyWidth: 40,
  emptySideMargin: 20,
  emptyMinTop: 8,
  emptyStackGap: 8,
  emptyActionsTopGap: 6,
  emptyHintGap: 12,
  emptyButtonGap: 8,
  /** Two presses on the same row within this many ms are a double-click (the game counts them itself). */
  doubleClickMs: 400,
  /** One wheel notch (the game's list; the mock scrolls natively). */
  wheelStep: 40,
  /** Row detail line: gap between parts, glyph size, glyph-text gap; gap between the name line and the detail line. */
  detailGap: 14,
  detailGlyphSize: 12,
  detailGlyphGap: 4,
  lineGap: 4,
};

/** The compact badge (list rows; world edit rows, facts and cards): height, side padding, optional glyph and its gap. */
export const WORLDS_BADGE = {
  height: 18,
  paddingX: 6,
  glyphSize: 12,
  glyphGap: 3,
};

/** Footer button widths (GUI units). Left = utilities (collapse to icon buttons when the row is too narrow); right = create + primary. */
export const WORLDS_BUTTONS = {
  primaryWidth: 132,
  createWidth: 170,
  openFolderWidth: 170,
  addServerWidth: 130,
  publicServersWidth: 150,
  directConnectWidth: 140,
  saveServerWidth: 170,
  backWidth: 124,
};

/** Public server browser (vanilla GuiScreenPublicServers + GuiScreenPublicServerView merged into one list | detail view). */
export const WORLDS_PUBLIC = {
  filtersHeight: 30,
  searchWidth: 220,
  detailMinWidth: 240,
  detailMaxWidth: 320,
  detailRatio: 0.42,
  detailGap: 10,
  /** Width of the "Show" label in front of the filter chips. */
  filterLabelWidth: 60,
  /** Vanilla GuiScreenPublicServerView: more than modListThreshold mods -> the first maxListedMods ids, then "and N more". */
  maxListedMods: 21,
  modListThreshold: 25,
  loadingRows: 6,
  /** The detail panel: padding (every side), gap between its blocks, gap between the password label and its field. */
  detailPanelPadding: 12,
  detailPanelGap: 10,
  detailPanelLabelGap: 4,
};

/**
 * Modal layer over the tabs and the pane (worlds.scrim + a dialog card): server form, confirmations, messages. Widths are the modal
 * presets (STYLE-GUIDE App. A D17, audit SP-05): forms / wide questions M 480, confirmations S 360; the card is clamped to the scrim
 * minus 16 per side on both axes (CSS max-width / max-height), and a footer that does not fit one row stacks (is-stacked).
 */
export const WORLDS_MODAL = {
  formWidth: 480,
  confirmWidth: 360,
  labelWidth: 150,
  fieldHeight: 34,
  rowGap: 12,
  padding: 20,
  copyButtonSize: 34,
  /** A field's inline icon button gap (UixGapRoles.ButtonRow); the form's reserved error line; extra space above a confirmation's footer. */
  buttonGap: 8,
  errorHeight: 20,
  footerGap: 4,
};

/** Hover text of a world row: vanilla's AddHoverText (320 wide, WhiteDetailText) + BetterMods' appended block. */
export const WORLDS_TOOLTIP = {
  width: 320,
  pointerOffset: 16,
  showDelayMs: 350,
  /** BetterMods SavegameHoverText.MaxListedMods: mods named before "+N more". */
  maxListedMods: 15,
  /** Text padding inside the box (also the world edit screen's hover text). */
  paddingX: 10,
  paddingY: 8,
};

/** Alphas of the worlds.* style classes (theme tokens mixed toward transparent). */
export const WORLDS_STYLE = {
  listFillAlpha: 0.55,
  listBorderAlpha: 0.7,
  rowFillAlpha: 0.3,
  rowHoverFillAlpha: 0.6,
  rowPressedFillAlpha: 0.85,
  selectedFillAlpha: 0.18,
  selectedBorderAlpha: 0.5,
  errorFillAlpha: 0.1,
  errorBorderAlpha: 0.4,
  iconFillAlpha: 0.6,
  iconPrimaryMix: 0.25,
  tooltipFillAlpha: 0.97,
  dimTextAlpha: 0.6,
  scrimAlpha: 0.55,
  tabCountFillAlpha: 0.8,
  modalErrorLighten: 0.15,
};

/** Sort orders of the world list. lastPlayed (newest first) is vanilla's LoadSaveGames order and the default. */
export const WORLDS_SORT = {
  lastPlayed: 0,
  name: 1,
  timePlayed: 2,
  size: 3,
};

/** Sort orders of the saved-server list. savedOrder (ClientSettings multiplayerservers order) is vanilla's and the default. */
export const WORLDS_SERVER_SORT = {
  savedOrder: 0,
  name: 1,
};

/**
 * The window's mode, remembered with both sorts in ModConfig/betteruix-worlds.json (decisions 2 + 4; vanilla stores neither).
 * The public browser's filters stay in vanilla's ClientSettings.Show*Servers.
 */
export const WORLDS_MODE = {
  singleplayer: 0,
  multiplayer: 1,
};

// ---------- layout ports (planned UixWorldsWindowLayout) ----------

const rect = (x, y, w, h) => ({ x, y, w, h });
const clamp = (v, lo, hi) => Math.max(lo, Math.min(hi, v));
const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);

/**
 * The window rect on the main menu in GUI units (multiply by `scale` for pixels). The free area is right of the button column
 * (vanilla's sidebar width, BetterMods' 303 px maths) and above the bottom bar. The window takes that area minus screenMargin
 * on every side, clamped to min..max, centred. When the area minus the margins is below the minimum, the margin is eaten
 * first; the window only gets smaller than the minimum when the whole area is (it never leaves the area).
 * 1280x720 s1 -> 900x640; 1920x1080 s1 -> 900x680; 1920x1080 s2 -> 609x460; 2560x1440 s2 -> 900x640.
 */
export function worldsWindowRect(screenW, screenH, scale, sidebarW, barH) {
  const s = safeScale(scale);
  const W = WORLDS_WINDOW;
  const left = fin(sidebarW) / s;
  const areaW = Math.max(0, fin(screenW) / s - left);
  const areaH = Math.max(0, (fin(screenH) - fin(barH)) / s);
  const w = Math.min(areaW, clamp(areaW - 2 * W.screenMargin, W.minWidth, W.maxWidth));
  const h = Math.min(areaH, clamp(areaH - 2 * W.screenMargin, W.minHeight, W.maxHeight));
  // Whole GUI units for fixed* bounds (R9, PX-08): floor centring, edges snapped (C# UixWorldsWindowLayout.WindowRect).
  const x = roundHalfUp(left + centerUnscaled(areaW, w));
  const y = roundHalfUp(centerUnscaled(areaH, h));
  return rect(x, y, roundHalfUp(left + centerUnscaled(areaW, w) + w) - x, roundHalfUp(centerUnscaled(areaH, h) + h) - y);
}

/** The shell (window coordinates): title bar, mode tab strip, content between the tabs and the footer, footer row. */
export function worldsShellLayout(w, h) {
  const D = DIALOG_SHELL;
  const W = WORLDS_WINDOW;
  const tabs = rect(D.padding, D.contentTop, Math.max(0, w - 2 * D.padding), W.tabsHeight);
  const footer = rect(D.padding, h - D.padding - W.footerHeight, tabs.w, W.footerHeight);
  const top = tabs.y + tabs.h + W.tabsGap;
  return {
    titleBar: rect(0, 0, w, D.titleBarHeight),
    tabs,
    content: rect(D.padding, top, tabs.w, Math.max(0, footer.y - W.footerGap - top)),
    footer,
  };
}

/**
 * One pane (window coordinates), the same for every mode / view: toolbar, an optional extra row (offline alert, public
 * filters; extraHeight 0 = none), the list well, and for the public browser a detail panel right of the list.
 */
export function worldsPaneLayout(w, h, { extraHeight = 0, detail = false } = {}) {
  const W = WORLDS_WINDOW;
  const P = WORLDS_PUBLIC;
  const shell = worldsShellLayout(w, h);
  const c = shell.content;
  const toolbar = rect(c.x, c.y, c.w, W.toolbarHeight);
  const extraTop = toolbar.y + toolbar.h + W.toolbarGap;
  const extra = rect(c.x, extraTop, c.w, extraHeight > 0 ? extraHeight : 0);
  const bodyTop = extraHeight > 0 ? extra.y + extra.h + W.toolbarGap : extraTop;
  const body = rect(c.x, bodyTop, c.w, Math.max(0, c.y + c.h - bodyTop));
  if (!detail) return { ...shell, toolbar, extra, list: body, detail: rect(body.x + body.w, body.y, 0, body.h) };
  const dw = clamp(Math.round(body.w * P.detailRatio), P.detailMinWidth, P.detailMaxWidth);
  const list = rect(body.x, body.y, Math.max(0, body.w - dw - P.detailGap), body.h);
  return { ...shell, toolbar, extra, list, detail: rect(list.x + list.w + P.detailGap, body.y, dw, body.h) };
}

/**
 * The toolbar row: an optional lead button (public view: back to your servers), the search field, the count / summary text,
 * and a trailing control (sort dropdown, or an icon button). Widths 0 leave the slot out.
 */
export function worldsToolbarLayout(toolbar, { leadWidth = 0, searchWidth = WORLDS_WINDOW.searchWidth, trailingWidth = WORLDS_WINDOW.sortWidth } = {}) {
  const W = WORLDS_WINDOW;
  const t = toolbar;
  const lead = rect(t.x, t.y, leadWidth, t.h);
  const sx = leadWidth > 0 ? lead.x + lead.w + W.toolbarGap : t.x;
  const trailW = Math.min(trailingWidth, t.w / 3);
  const trailing = rect(t.x + t.w - trailW, t.y, trailW, t.h);
  const search = rect(sx, t.y, Math.max(0, Math.min(searchWidth, (trailing.x - sx) / 2)), t.h);
  const countX = search.x + search.w + W.countGap;
  return { lead, search, count: rect(countX, t.y, Math.max(0, trailing.x - W.countGap - countX), t.h), trailing };
}

/**
 * The footer row: utility buttons from the left, create + primary from the right (the primary is the rightmost). When
 * everything does not fit, the utility buttons collapse to icon buttons (iconButtonSize square; their label moves to the
 * tooltip). Returns { compact, left: rects, right: rects (in the given order, left to right) }.
 */
export function worldsFooterLayout(footer, leftWidths, rightWidths, rightRequired = null) {
  const W = WORLDS_WINDOW;
  const g = W.footerButtonGap;
  const sum = (a) => a.reduce((n, x) => n + x, 0) + Math.max(0, a.length - 1) * g;
  const between = leftWidths.length && rightWidths.length ? g : 0;
  const compact = sum(leftWidths) + between + sum(rightWidths) > footer.w;
  const lw = compact ? leftWidths.map(() => W.iconButtonSize) : leftWidths;
  const fr = footer.x + footer.w;
  // UixWorldsWindowLayout.InFooter: clipped to the footer's right edge (zero width past it).
  const inFooter = (x, w) => { const cx = Math.min(x, fr); return rect(cx, footer.y, Math.max(0, Math.min(w, fr - cx)), footer.h); };
  const left = [];
  let x = footer.x;
  for (const w of lw) { left.push(inFooter(x, w)); x += w + g; }
  // UixWorldsWindowLayout.Footer: the right group fits the room right of the (collapsed) utilities (UixRowFit.Fit).
  const leftEnd = left.length ? left[left.length - 1].x + left[left.length - 1].w + g : footer.x;
  const rw = rowFit(rightWidths, rightRequired ?? rightWidths, Math.max(0, fr - leftEnd), g);
  const right = [];
  // Right-aligned, but never starting left of leftEnd (zero widths: the gaps alone would reach back over the utilities).
  x = Math.max(fr - rowTotal(rw, g), leftEnd);
  for (const w of rw) { right.push(inFooter(x, w)); x += w + g; }
  return { compact, left, right };
}

/**
 * UixWorldsWindowLayout.TabContentWidth: side padding both sides, glyph, gap, label (measured at the drawn font) and, with a count,
 * another gap and the count pill (count text + tabCountPadding). Unscaled.
 */
export function worldsTabContentWidth(sidePadding, labelWidth, countTextWidth) {
  const W = WORLDS_WINDOW;
  const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
  const count = fin(countTextWidth);
  return 2 * fin(sidePadding) + W.tabGlyphSize + W.tabInnerGap + fin(labelWidth) + (count > 0 ? W.tabInnerGap + count + W.tabCountPadding : 0);
}

/**
 * UixWorldsWindowLayout.Tabs: the mode tabs on the strip, worldTabSpacing apart, each worldTabWidth grown to its content width,
 * squeezed into the strip only when they do not fit it (UixRowFit).
 */
export function worldsTabsLayout(strip, contentWidths) {
  const grown = rowGrow(contentWidths.map(() => MAIN_MENU.worldTabWidth), contentWidths);
  const widths = rowFit(grown, contentWidths, strip.w, MAIN_MENU.worldTabSpacing);
  let x = strip.x;
  return widths.map((w) => {
    const r = rect(x, strip.y, w, strip.h);
    x += w + MAIN_MENU.worldTabSpacing;
    return r;
  });
}

/**
 * Port of UixWorldsModalLayout.Footer (SP-05): the left button (leftWidth, 0 = none) at the left padding, the right buttons
 * right-aligned, footer gap 8 apart, on one row while they fit the card's inner width (at least one gap between the left button and
 * the right group); otherwise every button gets a full-width row (primary on top, the left button last). Card-relative x,
 * footer-relative y.
 */
export function worldsModalFooterLayout(cardWidth, leftWidth, rightWidths, buttonHeight) {
  const M = WORLDS_MODAL;
  const gap = 8; // UixModalLayout.FooterGap
  const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
  const bh = fin(buttonHeight);
  const inner = Math.max(0, fin(cardWidth) - 2 * M.padding);
  const lw = fin(leftWidth);
  const hasLeft = lw > 0;
  const n = rightWidths.length;
  const need = rightWidths.reduce((a, w) => a + fin(w), 0) + Math.max(0, n - 1) * gap + (hasLeft ? lw + (n > 0 ? gap : 0) : 0);
  const rows = n + (hasLeft ? 1 : 0);
  const right = new Array(n);
  if (need <= inner) {
    let x = M.padding + inner;
    for (let i = n - 1; i >= 0; i--) { const w = fin(rightWidths[i]); x -= w; right[i] = rect(x, 0, w, bh); x -= gap; }
    return { left: rect(M.padding, 0, lw, hasLeft ? bh : 0), right, height: rows > 0 ? bh : 0, stacked: false };
  }
  let y = 0;
  for (let i = n - 1; i >= 0; i--) { right[i] = rect(M.padding, y, inner, bh); y += bh + gap; }
  return { left: rect(M.padding, y, hasLeft ? inner : 0, hasLeft ? bh : 0), right, height: rows * bh + Math.max(0, rows - 1) * gap, stacked: true };
}

/**
 * Playground only: marks a rendered modal footer row (.uix-wd-modal__buttons / .uix-we-modal__buttons) is-stacked when its buttons
 * do not fit one row by worldsModalFooterLayout's rule (buttons before the spacer = the left button). Measured in the row's own
 * units, so the GUI-scale zoom cancels out.
 */
export function stackModalButtons(row) {
  if (!row) return;
  row.classList.remove('is-stacked');
  const inner = row.clientWidth;
  const z = inner > 0 ? row.getBoundingClientRect().width / inner : 0;
  if (!(z > 0)) return;
  const kids = [...row.children];
  const spacer = kids.findIndex((k) => !k.classList.contains('uix-btn'));
  const width = (el) => el.getBoundingClientRect().width / z;
  const left = spacer > 0 ? kids.slice(0, spacer).filter((k) => k.classList.contains('uix-btn')) : [];
  const right = kids.slice(spacer < 0 ? 0 : spacer + 1).filter((k) => k.classList.contains('uix-btn'));
  const g = worldsModalFooterLayout(inner + 2 * WORLDS_MODAL.padding, left.length ? width(left[0]) : 0, right.map(width), 1);
  row.classList.toggle('is-stacked', g.stacked);
}

/**
 * Rows of a list (well coordinates); the gutter is reserved only when the rows overflow (UixScrollView). Content height and the
 * scroll gate are the drawn rows' (worldsContentHeight at `scale`, the R13 device-px stack / scale), like C# Rows(..., scale).
 */
export function worldsRowsLayout(count, listW, listH, scale = 1) {
  const L = WORLDS_LIST;
  const content = worldsContentHeight(Math.max(0, count), scale);
  const scrolls = content > listH;
  const rowW = Math.max(0, listW - 2 * L.listPadding - (scrolls ? L.scrollGutter : 0));
  const rows = [];
  for (let i = 0; i < count; i++) rows.push(rect(L.listPadding, L.listPadding + i * (L.rowHeight + L.rowGap), rowW, L.rowHeight));
  return { rows, contentHeight: content, scrolls };
}

/**
 * One row (row coordinates), shared by every list: icon well, text column (line 1 name + badges, line 2 details), the
 * row's play / join button and, when the row is editable, the pen in vanilla's right box. A row without an edit box
 * (public servers) puts its join button where the pen would be.
 */
export function worldsRowLayout(rowW, editable = true) {
  const L = WORLDS_LIST;
  const icon = rect(L.rowPaddingX, (L.rowHeight - L.iconSize) / 2, L.iconSize, L.iconSize);
  const editZone = rect(rowW - L.editZoneWidth, 0, L.editZoneWidth, L.rowHeight);
  const b = L.rowButtonSize;
  const boxBtn = rect(editZone.x + (L.editZoneWidth - b) / 2, (L.rowHeight - b) / 2, b, b);
  const play = editable ? rect(boxBtn.x - L.rowButtonGap - b, boxBtn.y, b, b) : boxBtn;
  const textX = icon.x + icon.w + L.iconGap;
  return {
    icon,
    text: rect(textX, 0, Math.max(0, play.x - L.badgeGap - textX), L.rowHeight),
    play,
    edit: editable ? boxBtn : rect(0, 0, 0, 0),
    editZone: editable ? editZone : rect(0, 0, 0, 0),
  };
}

/** Vanilla's split of a row press (GuiElementMainMenuCell.OnMouseUpOnElement): the right box edits, the play button acts, the rest selects. */
export function worldsRowHitTest(rowW, x, y, editable = true) {
  if (editable && x > rowW - WORLDS_LIST.editZoneWidth) return 'edit';
  const p = worldsRowLayout(rowW, editable).play;
  return x >= p.x && x < p.x + p.w && y >= p.y && y < p.y + p.h ? 'play' : 'row';
}

// ---------- R13 device-px row stack (UixWorldsListLayout.RowStack / ContentHeightPx / ContentHeight / RowAtPx) ----------

/** The drawn rows as a device-px stack (R13): origin R(listPadding * s), height and gap rounded each. */
export function worldsRowStack(scale) {
  const s = safeScale(scale);
  return stack(WORLDS_LIST.listPadding * s, WORLDS_LIST.rowHeight, WORLDS_LIST.rowGap, s);
}

/** Device-px height of `count` stacked rows plus the padding above and below; 0 for none. */
export function worldsContentHeightPx(count, scale) {
  if (count <= 0) return 0;
  const st = worldsRowStack(scale);
  return 2 * st.origin + stackTotal(st, count);
}

/** The scroll range's content height in GUI units: worldsContentHeightPx / scale. */
export const worldsContentHeight = (count, scale) => worldsContentHeightPx(count, scale) / safeScale(scale);

/** The row at `contentYPx` device px below the content top (scroll applied); -1 in a gap, the padding or outside. */
export function worldsRowAtPx(contentYPx, count, scale) {
  if (count <= 0 || !Number.isFinite(contentYPx)) return -1;
  const st = worldsRowStack(scale);
  if (contentYPx < st.origin || st.pitch <= 0) return -1;
  const i = Math.floor((contentYPx - st.origin) / st.pitch);
  if (i < 0 || i >= count) return -1;
  return contentYPx - stackStart(st, i) < st.size ? i : -1;
}

/**
 * UixWorldsTooltipLayout.Place: the hover text right of / below the pointer (pointerOffset) while that stays on screen AND left of
 * `actionColumnLeft` (the rows' play / pen column: the box never covers the row buttons); otherwise flipped left of the pointer when
 * that fits, else the right placement clamped. Vertically clamped above the bottom edge (4 px margins).
 */
export function tooltipPlace(pointerX, pointerY, width, height, screenW, screenH, actionColumnLeft = Infinity) {
  const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
  const m = 4;
  const o = WORLDS_TOOLTIP.pointerOffset;
  const [px, py, w, h, sw, sh] = [pointerX, pointerY, width, height, screenW, screenH].map(fin);
  const column = Number.isNaN(actionColumnLeft) ? Infinity : actionColumnLeft;
  const right = px + o;
  let x = right;
  if (right + w > sw - m || right + w > column) {
    const left = px - o - w;
    x = left >= m ? left : Math.max(m, Math.min(right, sw - m - w));
  }
  let y = py + o;
  if (y + h > sh - m) y = Math.max(m, sh - m - h);
  return { x, y };
}

// ---------- singleplayer list logic (planned UixWorldListFormat) ----------

/** Vanilla GuiScreenSingleplayer.PrettyTime (English lang values). */
export function prettyTime(seconds) {
  const sec = Math.max(0, Math.floor(seconds || 0));
  if (sec < 60) return `${sec} seconds`;
  if (sec < 3600) return `${Math.floor(sec / 60)} minutes, ${sec - Math.floor(sec / 60) * 60} seconds`;
  const h = Math.floor(sec / 3600);
  return `${h} hours, ${Math.floor(sec / 60) - h * 60} minutes`;
}

/** File size on disk (FileInfo.Length): one decimal below 10 units, whole numbers above. */
export function formatSize(bytes) {
  const mb = Math.max(0, bytes || 0) / (1024 * 1024);
  if (mb >= 1024) {
    const gb = mb / 1024;
    return `${gb < 10 ? gb.toFixed(1) : Math.round(gb)} GB`;
  }
  return `${mb < 10 ? mb.toFixed(1) : Math.round(mb)} MB`;
}

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const pad2 = (n) => String(n).padStart(2, '0');

/** Last played (the save file's last write time, vanilla's sort key): today hh:mm, yesterday, n days ago (< 7), else a date. */
export function formatLastPlayed(date, now) {
  const d = new Date(date);
  const n = new Date(now);
  const day = (x) => Date.UTC(x.getFullYear(), x.getMonth(), x.getDate()) / 86400000;
  const days = day(n) - day(d);
  if (days <= 0) return `today ${pad2(d.getHours())}:${pad2(d.getMinutes())}`;
  if (days === 1) return 'yesterday';
  if (days < 7) return `${days} days ago`;
  return `${d.getDate()} ${MONTHS[d.getMonth()]} ${d.getFullYear()}`;
}

/** Case-insensitive match on the world name, the file name and the playstyle name; an empty query keeps everything. */
export function filterWorlds(worlds, query) {
  const q = String(query ?? '').trim().toLowerCase();
  if (!q) return worlds.slice();
  return worlds.filter((w) => [w.name, w.file, w.playstyleName].some((s) => s && s.toLowerCase().includes(q)));
}

/**
 * Sorted copy. lastPlayed: newest first (vanilla). name: A-Z (ignore case, then file). timePlayed / size: largest first.
 * Rows without a savegame (corrupt / in use) have no time played and sort last there. Stable for ties.
 */
export function sortWorlds(worlds, key) {
  const k = typeof key === 'number' ? key : WORLDS_SORT[key] ?? WORLDS_SORT.lastPlayed;
  const byName = (a, b) => a.name.toLowerCase().localeCompare(b.name.toLowerCase()) || a.file.localeCompare(b.file);
  const cmp = {
    [WORLDS_SORT.lastPlayed]: (a, b) => new Date(b.lastPlayed) - new Date(a.lastPlayed),
    [WORLDS_SORT.name]: byName,
    [WORLDS_SORT.timePlayed]: (a, b) => (b.seconds ?? -1) - (a.seconds ?? -1),
    [WORLDS_SORT.size]: (a, b) => b.sizeBytes - a.sizeBytes,
  }[k];
  return worlds.map((w, i) => [w, i]).sort((a, b) => cmp(a[0], b[0]) || a[1] - b[1]).map(([w]) => w);
}

/**
 * What a world's primary action does (vanilla OnClickCellLeft order, decision 9): in use (could not be opened, no write
 * access) -> the "no write access" message only (vanilla offered repair); corrupt (no savegame, writable) -> confirm repair;
 * chunk data too new -> nothing; old DB version -> confirm upgrade; a loaded but read-only save -> the message; else start
 * (ScreenManager.ConnectToSingleplayer, where BetterMods' restart gate and profile check run).
 */
export function worldPrimaryAction(world) {
  if (!world) return 'none';
  if (world.state === 'inuse') return 'readonly';
  if (world.state === 'corrupt') return 'repair';
  if (world.state === 'chunkversion') return 'none';
  if (world.dbUpgrade) return 'upgrade';
  if (world.readOnly) return 'readonly';
  return 'play';
}

/** What a world's edit box does (vanilla OnClickCellRight): read-only -> message, else GuiScreenSingleplayerModify. */
export function worldEditAction(world) {
  if (!world) return 'none';
  return world.readOnly || world.state === 'inuse' ? 'readonly' : 'modify';
}

// ---------- multiplayer logic (planned UixServerListEntryFormat) ----------

/** Saved servers: case-insensitive match on the name and the host; an empty query keeps everything (keeps the indices). */
export function filterServers(servers, query) {
  const q = String(query ?? '').trim().toLowerCase();
  const all = servers.map((s, index) => ({ ...s, index }));
  if (!q) return all;
  return all.filter((s) => [s.name, s.host].some((x) => x && x.toLowerCase().includes(q)));
}

/** Saved servers: savedOrder keeps ClientSettings' order (vanilla); name sorts A-Z ignoring case. Stable. */
export function sortServers(servers, key) {
  const k = typeof key === 'number' ? key : WORLDS_SERVER_SORT[key] ?? WORLDS_SERVER_SORT.savedOrder;
  if (k !== WORLDS_SERVER_SORT.name) return servers.slice();
  return servers.map((s, i) => [s, i]).sort((a, b) => a[0].name.toLowerCase().localeCompare(b[0].name.toLowerCase()) || a[1] - b[1]).map(([s]) => s);
}

/** A server row's icon well: the first letter or digit of the name (upper case), '' for LAN / local addresses (server glyph). */
export function serverMonogram(name, host) {
  if (/^(192\.168\.|10\.|127\.|localhost|\[::1\])/i.test(String(host ?? '').trim())) return '';
  const m = String(name ?? '').match(/[A-Za-z0-9]/);
  return m ? m[0].toUpperCase() : '?';
}

/** Vanilla's public list order (GuiScreenPublicServers.popCells): players descending, empty default-named servers last. */
export function publicServerOrder(entries) {
  const key = (e) => e.players + (e.players === 0 && e.name === 'Vintage Story Server' ? -1 : 0);
  return [...entries].sort((a, b) => key(b) - key(a));
}

/**
 * Vanilla's public filter (GuiScreenPublicServers.updateFilter): each switch hides its kind; "open for all" covers entries
 * with neither password nor whitelist; the search matches the name case-insensitively.
 */
export function publicServerVisible(e, f, search) {
  if (!f.password && e.password) return false;
  if (!f.whitelisted && e.whitelisted) return false;
  if (!f.modded && e.mods > 0) return false;
  if (!f.openForAll && !e.password && !e.whitelisted) return false;
  const q = String(search ?? '').trim().toLowerCase();
  return !q || e.name.toLowerCase().includes(q);
}

/** Vanilla's detail line of a public row: "{p}/{max} players online[, password protected][, modded][, whitelisted]". */
export function publicServerDetail(e) {
  const parts = [`${e.players}/${e.maxPlayers} players online`];
  if (e.password) parts.push('password protected');
  if (e.mods > 0) parts.push('modded');
  if (e.whitelisted) parts.push('whitelisted');
  return parts.join(', ');
}

/** Vanilla GuiScreenPublicServerView's mod line: none = "Vanilla"; more than the threshold = the first ids + " and N more". */
export function publicModsLine(e) {
  const P = WORLDS_PUBLIC;
  if (!e.mods) return 'Vanilla';
  const shown = e.mods > P.modListThreshold ? e.modIds.slice(0, P.maxListedMods) : e.modIds;
  const more = e.mods - shown.length;
  return `${shown.join(', ')}${more > 0 ? ` and ${more} more` : ''}`;
}

/** Vanilla's saved-server string ("name,host,password"; ',' in name / host -> ' ', in the password -> "&comma;"). */
export function serializeServerEntry(name, host, password) {
  return `${String(name).replace(/,/g, ' ')},${String(host).replace(/,/g, ' ')},${String(password ?? '').replace(/,/g, '&comma;')}`;
}

/**
 * The form's error line (vanilla: empty host -> "No host / ip address supplied"; else NetUtil.getUriInfo's error). The mock
 * checks only the port range; the game keeps calling NetUtil.getUriInfo.
 */
export function serverHostError(host) {
  const h = String(host ?? '').trim();
  if (!h) return 'No host / ip address supplied';
  const m = /:(\d+)$/.exec(h.replace(/^\[[^\]]*\]/, ''));
  if (m && (Number(m[1]) < 1 || Number(m[1]) > 65535)) return `Invalid port ${m[1]} (must be 1 - 65535).`;
  return '';
}
