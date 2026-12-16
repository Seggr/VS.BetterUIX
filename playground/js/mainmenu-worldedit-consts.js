// Worlds sub-screens (main menu, decision 12): Modify World, Customize Playstyle and Create New World in the Worlds window shell
// (js/mainmenu-worlds-consts.js). Built in C# (BetterUIX.Controls/Vanilla/UixWorldEdit.cs + UixWorldEditStyles.cs; the mod's
// WorldEdit*View classes in BetterUIX/Vanilla/MainMenu/WorldsWindow).
//
// Every constant lives in a flat `export const NAME = { key: value };` block (keys = the C# names in camelCase), plus JS ports of
// the pure C# logic (layout, vanilla rules). C# homes (sync tests):
//   WORLDEDIT_LAYOUT  <- UixWorldEditLayout    (header row, form rows, facts grid, customize nav / control column, cards)
//   WORLDEDIT_BUTTONS <- UixWorldEditButtonWidths (footer button widths; utilities collapse to icons like the Worlds footer)
//   WORLDEDIT_STYLE   <- UixWorldEditStyles    (alphas of the worldedit.* style classes; the class names are not mirrored)
//   WORLD_HEIGHT      <- UixWorldHeightRules   (vanilla GuiScreenWorldCustomize.updateWorldHeightSlider + NewWorld.OnCreate)
//   CUSTOMIZE_DIALOG  <- UixCustomizeDialogLayout (Customize Playstyle as a modal dialog over the frozen parent window, config key
//                        CustomizePlaystyleAsDialog; the content-fitted page list width)
// The window rect, shell and footer are the Worlds window's own (worldsWindowRect / worldsShellLayout / worldsFooterLayout):
// the sub-screens swap only the 34 px tab strip for a header row and the pane for their content.

import { worldsShellLayout, worldsFooterLayout, worldsWindowRect, WORLDS_WINDOW } from './mainmenu-worlds-consts.js';
import { DIALOG_SHELL } from './interfaces.js';
import { rowGrow } from './controls-consts.js';

/** Geometry of the three sub-screens inside the Worlds window (GUI units). */
export const WORLDEDIT_LAYOUT = {
  /** Header row in the slot of the Singleplayer | Multiplayer tabs (same height, same hairline). */
  headerHeight: 34,
  backButtonWidth: 140,
  headerGap: 12,
  contextMaxWidth: 260,
  /** Section headers and rows: the in-game settings window values (UixSettingsWindowLayout). */
  sectionHeaderHeight: 26,
  sectionGap: 14,
  rowPaddingY: 7,
  rowGap: 2,
  labelGap: 16,
  /** Form rows (label | field) of Modify / New World: the Worlds modal's form values. */
  formLabelWidth: 150,
  fieldHeight: 34,
  fieldMaxWidth: 440,
  iconButtonSize: 34,
  /** Read-only facts of Modify World: a 2-column grid that falls back to 1 column below 2 x factsColumnMinWidth. */
  factsColumnMinWidth: 250,
  factsRowHeight: 28,
  factsPadding: 10,
  /** Customize: page list (search on top) left of the rows, like the settings window, sized to the window. */
  navMinWidth: 150,
  navMaxWidth: 184,
  navRatio: 0.26,
  columnGap: 14,
  searchHeight: 34,
  navGap: 8,
  controlMinWidth: 190,
  controlMaxWidth: 272,
  controlRatio: 0.48,
  controlHeight: 32,
  noteHeight: 40,
  noteGap: 10,
  /** Create New World: playstyle cards. */
  cardMinWidth: 250,
  cardHeight: 88,
  cardGap: 8,
  cardPadding: 10,
  cardIconSize: 36,
  scrollGutter: 12,
  /** Vertical padding of a form row (34 high fields give 42 high rows) and the inset of form rows / section headers. */
  formRowPaddingY: 4,
  formPaddingX: 6,
  /** Height of a form row's hint line (Modify World's file name hint / warning). */
  hintHeight: 16,
  /** Label column of the facts well. */
  factsLabelWidth: 118,
  /**
   * Create New World's "Select A Playstyle" row: vanilla's 30 high label 3 above the playstyle well. BetterMods puts its Save /
   * Delete playstyle buttons on exactly that row (well top - 33), so the label row keeps vanilla's geometry (decision 8).
   */
  playstyleLabelHeight: 30,
  playstyleLabelGap: 3,
  /** Lock glyph (size, centre from its lead), the lead a locked row keeps, the header context's lock step, the lock line's min height. */
  lockGlyphSize: 12,
  lockGlyphCenterX: 6,
  lockLead: 18,
  contextLockLead: 16,
  lockMinLineHeight: 14,
  /** Text element: text-to-aside gap, aside end margin, bottom-aligned text inset. */
  asideGap: 10,
  asideEndMargin: 2,
  textBottomInset: 4,
  /** Facts well: column gap, label-to-value room, value-to-copy gap, leading glyph size and column. */
  factsColumnGap: 20,
  factsLabelGap: 8,
  factsCopyGap: 6,
  factsGlyphSize: 14,
  factsGlyphWidth: 20,
  /** Playstyle card: icon-to-text gap, min text width, glyph size, title-to-description gap, description bottom inset. */
  cardTextGap: 12,
  cardMinTextWidth: 10,
  cardGlyphSize: 18,
  cardTitleGap: 4,
  cardDescriptionBottomInset: 6,
  /** Modify World: gap below the notice; the maintenance control column's extra width over the row action button. */
  noticeGap: 8,
  rowActionColumnExtra: 30,
  /** Modify World of a corrupt save: the centred icon / title / body stack. */
  corruptTextMaxWidth: 420,
  corruptSideMargin: 20,
  corruptMinTop: 10,
  corruptLift: 70,
  corruptGlyphSize: 22,
  corruptIconGap: 12,
  corruptTitleGap: 6,
  /** Form rows: min field width; field-to-icon-button gap. */
  fieldMinWidth: 60,
  fieldButtonGap: 8,
  /** Create New World: the playstyle hover text's gap to the card and its clearance from the screen edges. */
  tipGap: 8,
  tipEdgeMargin: 4,
};

/** Footer button widths. Left = utilities (collapse to icon buttons when they do not fit); right = secondary + primary. */
export const WORLDEDIT_BUTTONS = {
  saveWidth: 110,
  customizeWidth: 130,
  deleteWidth: 110,
  createWidth: 150,
  applyWidth: 110,
  cancelWidth: 100,
  savePlaystyleWidth: 150,
  deletePlaystyleWidth: 160,
  copySettingsWidth: 140,
  pasteSettingsWidth: 140,
  rowActionWidth: 150,
};

/** Alphas of the worldedit.* style classes (theme tokens mixed toward transparent), like WORLDS_STYLE. */
export const WORLDEDIT_STYLE = {
  rowHoverAlpha: 0.35,
  disabledTextAlpha: 0.5,
  factsFillAlpha: 0.55,
  factsBorderAlpha: 0.7,
  cardFillAlpha: 0.3,
  cardHoverAlpha: 0.6,
  cardSelectedFillAlpha: 0.18,
  cardSelectedBorderAlpha: 0.5,
  cardDisabledAlpha: 0.45,
  headerHairlineAlpha: 1,
  modLabelMix: 1,
};

/**
 * Vanilla world height rules. Customize: slider 128..512 step 64 (alarm 384) for survival playstyles, 128..2048 (alarm 1024)
 * for creativebuilding. Create World asks first above the alarm, and for survival below 256 (recommended height).
 */
export const WORLD_HEIGHT = {
  min: 128,
  step: 64,
  survivalMax: 512,
  survivalAlarm: 384,
  survivalRecommended: 256,
  creativeMax: 2048,
  creativeAlarm: 1024,
  defaultHeight: 256,
  /** The playstyle code vanilla treats as creative (wider height range, other warnings, other random names). */
  creativeCode: 'creativebuilding',
};

/**
 * Customize Playstyle as a modal dialog (config key CustomizePlaystyleAsDialog, default on): a card of preferredWidth x
 * preferredHeight centred in the Worlds window below its title bar, at least margin from the window edges, padding inside; the
 * page list fits its longest label up to navFitMaxWidth and navFitMaxRatio of the content width.
 */
export const CUSTOMIZE_DIALOG = {
  preferredWidth: 800,
  preferredHeight: 600,
  /** Clearance from the window edges (the title bar counts as an edge). */
  margin: 20,
  padding: 16,
  /** The ghost close (X) button at the right end of the header row. */
  closeSize: 28,
  navFitMaxWidth: 248,
  navFitMaxRatio: 0.36,
};

// ---------- helpers ----------

const rect = (x, y, w, h) => ({ x, y, w, h });
const clamp = (v, lo, hi) => Math.min(Math.max(v, lo), hi);

/** The window: the Worlds window rect (one size policy for the whole window, sub-screens included). */
export const worldEditWindowRect = worldsWindowRect;

/**
 * The shell (window coordinates): the Worlds shell with the tab strip slot used as the header row. Header: back button
 * (lead), the screen title, and a muted context text right-aligned (the world / playstyle). backRequired: the back button measured
 * (0 = not measured): backButtonWidth is a minimum grown to it, at most a third of the header.
 */
export function worldEditShellLayout(w, h, backRequired = 0) {
  const s = worldsShellLayout(w, h);
  const L = WORLDEDIT_LAYOUT;
  const hd = s.tabs;
  const back = rect(hd.x, hd.y, Math.min(rowGrow(L.backButtonWidth, backRequired), hd.w / 3), hd.h);
  const titleX = back.x + back.w + L.headerGap;
  const ctxW = Math.min(L.contextMaxWidth, Math.max(0, (hd.x + hd.w - titleX) / 2));
  const context = rect(hd.x + hd.w - ctxW, hd.y, ctxW, hd.h);
  const title = rect(titleX, hd.y, Math.max(0, context.x - L.headerGap - titleX), hd.h);
  return { titleBar: s.titleBar, header: hd, back, title, context, content: s.content, footer: s.footer };
}

/** The footer: the Worlds footer (utilities left, collapsing to icons; secondary + primary right). */
export const worldEditFooterLayout = worldsFooterLayout;

/**
 * Customize: page list column (search on top, then the pages) left, the rows right (an optional note banner above them).
 * The nav and the control column shrink with the window so the label keeps room at 609 wide (1920 x 1080, GUI scale 2).
 */
export function customizeLayout(content, { note = false, navWidth = 0 } = {}) {
  const L = WORLDEDIT_LAYOUT;
  const c = content;
  const navW = Number.isFinite(navWidth) && navWidth > 0
    ? customizeNavWidth(c.w, navWidth)
    : clamp(Math.round(c.w * L.navRatio), L.navMinWidth, L.navMaxWidth);
  const search = rect(c.x, c.y, navW, L.searchHeight);
  const nav = rect(c.x, search.y + search.h + L.navGap, navW, Math.max(0, c.y + c.h - search.y - search.h - L.navGap));
  const rx = c.x + navW + L.columnGap;
  const rw = Math.max(0, c.x + c.w - rx);
  const noteR = rect(rx, c.y, rw, note ? L.noteHeight : 0);
  const rowsY = note ? c.y + L.noteHeight + L.noteGap : c.y;
  const rows = rect(rx, rowsY, rw, Math.max(0, c.y + c.h - rowsY));
  const controlWidth = customizeControlWidth(rw - L.scrollGutter);
  return { search, nav, note: noteR, rows, controlWidth, textWidth: Math.max(0, rw - L.scrollGutter - controlWidth - L.labelGap) };
}

/**
 * Port of UixCustomizeDialogLayout.NavWidth: the page list width for a list that needs `preferred` to show every label in full
 * (rounded up), at least navMinWidth, at most navFitMaxWidth and navFitMaxRatio of the content width.
 */
export function customizeNavWidth(contentWidth, preferred) {
  const L = WORLDEDIT_LAYOUT;
  const D = CUSTOMIZE_DIALOG;
  const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
  const max = Math.max(L.navMinWidth, Math.min(D.navFitMaxWidth, Math.round(fin(contentWidth) * D.navFitMaxRatio)));
  return clamp(Math.ceil(fin(preferred)), L.navMinWidth, max);
}

/**
 * Port of UixCustomizeDialogLayout.Dialog (window coordinates): the card, its close (X) button and the world edit shell inside the
 * card (header = title + context + badge, back empty, content, footer).
 */
export function customizeDialogLayout(windowW, windowH) {
  const L = WORLDEDIT_LAYOUT;
  const D = CUSTOMIZE_DIALOG;
  const W = WORLDS_WINDOW;
  const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
  const w = fin(windowW);
  const h = fin(windowH);
  const top = Math.min(h, DIALOG_SHELL.titleBarHeight);
  const areaH = Math.max(0, h - top);
  const cardW = Math.max(0, Math.min(D.preferredWidth, w - 2 * D.margin));
  const cardH = Math.max(0, Math.min(D.preferredHeight, areaH - 2 * D.margin));
  const card = rect(Math.round((w - cardW) / 2), Math.round(top + (areaH - cardH) / 2), cardW, cardH);
  const innerW = Math.max(0, cardW - 2 * D.padding);
  const header = rect(card.x + D.padding, card.y + D.padding, innerW, Math.min(L.headerHeight, Math.max(0, cardH - 2 * D.padding)));
  const closeSize = Math.min(D.closeSize, header.h);
  const close = rect(header.x + header.w - closeSize, header.y + (header.h - closeSize) / 2, closeSize, closeSize);
  const textRight = Math.max(header.x, close.x - L.headerGap);
  const ctxW = Math.min(L.contextMaxWidth, Math.max(0, (textRight - header.x) / 2));
  const context = rect(textRight - ctxW, header.y, ctxW, header.h);
  const title = rect(header.x, header.y, Math.max(0, context.x - L.headerGap - header.x), header.h);
  const back = rect(header.x, header.y, 0, header.h);
  const footer = rect(card.x + D.padding, Math.max(header.y + header.h, card.y + card.h - D.padding - W.footerHeight), innerW, W.footerHeight);
  const contentTop = header.y + header.h + W.tabsGap;
  const content = rect(card.x + D.padding, contentTop, innerW, Math.max(0, footer.y - W.footerGap - contentTop));
  const titleBar = rect(card.x, card.y, cardW, Math.max(0, header.y + header.h - card.y));
  return { card, close, shell: { titleBar, header, back, title, context, content, footer } };
}

/** Width of the control column for a row width: ratio of the row, clamped (272 = the settings window's column). */
export function customizeControlWidth(rowWidth) {
  const L = WORLDEDIT_LAYOUT;
  return clamp(Math.round(Math.max(0, rowWidth) * L.controlRatio), L.controlMinWidth, L.controlMaxWidth);
}

/** Modify World facts grid: 2 columns when both get factsColumnMinWidth, else 1. */
export function factsColumns(width) {
  return width >= 2 * WORLDEDIT_LAYOUT.factsColumnMinWidth ? 2 : 1;
}

/** Create New World playstyle cards (well coordinates): as many columns of at least cardMinWidth as fit. */
export function playstyleGridLayout(count, width) {
  const L = WORLDEDIT_LAYOUT;
  const w = Math.max(0, width);
  const cols = Math.max(1, Math.floor((w + L.cardGap) / (L.cardMinWidth + L.cardGap)));
  const cw = (w - (cols - 1) * L.cardGap) / cols;
  const cards = [];
  for (let i = 0; i < count; i++) {
    const col = i % cols;
    const row = Math.floor(i / cols);
    cards.push(rect(Math.round(col * (cw + L.cardGap)), row * (L.cardHeight + L.cardGap), Math.floor(cw), L.cardHeight));
  }
  const rows = Math.ceil(count / cols);
  return { columns: cols, cards, height: rows > 0 ? rows * L.cardHeight + (rows - 1) * L.cardGap : 0 };
}

// ---------- vanilla rules (ports) ----------

/** GuiScreenWorldCustomize.updateWorldHeightSlider: the slider range for a playstyle code. */
export function worldHeightRange(playstyleCode) {
  const H = WORLD_HEIGHT;
  const creative = playstyleCode === 'creativebuilding';
  return { min: H.min, max: creative ? H.creativeMax : H.survivalMax, step: H.step, alarm: creative ? H.creativeAlarm : H.survivalAlarm };
}

/**
 * GuiScreenSingleplayerNewWorld.OnCreate: which confirmation Create World asks first, or null.
 * 'creative-large' (creativebuilding above 1024), 'survival-large' (above 384), 'survival-small' (below 256).
 */
export function createWorldWarning(playstyleCode, mapsizeY) {
  const H = WORLD_HEIGHT;
  if (playstyleCode === 'creativebuilding') return mapsizeY > H.creativeAlarm ? 'creative-large' : null;
  if (mapsizeY > H.survivalAlarm) return 'survival-large';
  if (mapsizeY < H.survivalRecommended) return 'survival-small';
  return null;
}

/**
 * GuiScreenSingleplayerNewWorld.CreateWorld: the save file for a world name. Lower case, characters outside
 * [\w\d0-9_\- ] removed, then "-2", "-3", ... while the file exists. exists(name) tells whether "<name>.vcdbs" exists.
 */
export function worldSaveFileName(worldName, exists = () => false) {
  const base = String(worldName ?? '').toLowerCase().replace(/[^\w\d0-9_\- ]+/g, '');
  let name = base;
  let n = 2;
  while (exists(`${name}.vcdbs`)) { name = `${base}-${n}`; n++; }
  return `${name}.vcdbs`;
}

/** GuiScreenSingleplayerModify.OnDidBackup: "<name>-bkp-yyyy-MM-dd_HH-mm-ss.vcdbs" in the BackupSaves folder. */
export function backupFileName(fileName, date) {
  const d = date instanceof Date ? date : new Date(date);
  const p = (v) => String(v).padStart(2, '0');
  const stamp = `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}_${p(d.getHours())}-${p(d.getMinutes())}-${p(d.getSeconds())}`;
  return `${String(fileName).replace('.vcdbs', '')}-bkp-${stamp}.vcdbs`;
}

/** GuiScreenWorldCustomize: a row is editable for a new world, or when it is not OnlyDuringWorldCreate. */
export const configRowEnabled = (attr, isNewWorld) => isNewWorld || !attr.onlyDuringWorldCreate;

/** New: filename hint. Vanilla renames silently (and a name without .vcdbs drops the world from the list). */
export function fileNameProblem(fileName) {
  const f = String(fileName ?? '').trim();
  if (!f) return 'empty';
  if (/[\\/:*?"<>|]/.test(f)) return 'invalid';
  if (!f.toLowerCase().endsWith('.vcdbs')) return 'extension';
  return null;
}

/**
 * GuiScreenSingleplayerNewWorld.GenRandomSurvivalName / GenRandomCreativeName (rnd() in [0, 1)).
 * Player name + "s" (or "'" after an s) is two of the eleven first words.
 */
export function randomWorldName(playerName, creative, rnd = Math.random) {
  let p = playerName || 'Tyron';
  p = p.endsWith('s') ? `${p}'` : `${p}s`;
  const a = creative
    ? [p, p, 'Vintage', 'Massive', 'Dark', 'Serene', 'Epic', 'Gloomy', 'Peaceful', 'Foggy', 'Sunny']
    : [p, p, 'Vintage', 'Awesome', 'Dark', 'Serene', 'Creepy', 'Gloomy', 'Peaceful', 'Foggy', 'Sunny'];
  const b = creative ? ['Test', 'Superflat', 'Creative', 'Freestyle', 'Doodle'] : ['Adventure', 'Cave', 'Kingdom', 'Village', 'Hermit'];
  const c = creative ? ['Place', 'Lands', 'Story', 'World'] : ['Tales', 'Valley', 'Lands', 'Story', 'World'];
  const pick = (arr) => arr[Math.floor(rnd() * arr.length) % arr.length];
  return `${pick(a)} ${pick(b)} ${pick(c)}`;
}

/**
 * The value of a world config attribute: the custom value, else the playstyle's, else the attribute default (strings,
 * as vanilla's JSON world config stores them).
 */
export function configValue(attr, playstyleConfig, custom) {
  if (custom && Object.prototype.hasOwnProperty.call(custom, attr.code)) return String(custom[attr.code]);
  if (playstyleConfig && Object.prototype.hasOwnProperty.call(playstyleConfig, attr.code)) return String(playstyleConfig[attr.code]);
  return String(attr.default);
}

/** WorldConfigurationAttribute.valueToHumanReadable: the option name for a dropdown value, else the value. */
export function configValueName(attr, value) {
  if (attr.type === 'bool') return value === 'true' ? 'On' : 'Off';
  const i = (attr.values ?? []).indexOf(String(value));
  return i >= 0 && attr.names ? attr.names[i] : String(value);
}

/**
 * WorldConfig.ToRichText: the playstyle's hover text on Create New World. Lines: world height, the seed (or "Random
 * seed"), then every attribute whose value differs from its default ("label: value"). Returns [[dimLabel, value], ...].
 */
export function configSummary(attrs, playstyleConfig, custom, mapsizeY, seed) {
  const lines = [['World height:', String(mapsizeY)], seed ? ['Seed:', String(seed)] : ['Random seed', '']];
  for (const a of attrs) {
    const v = configValue(a, playstyleConfig, custom);
    if (v !== String(a.default)) lines.push([`${a.label}:`, configValueName(a, v)]);
  }
  return lines;
}

/** Search of the customize rows (new; the settings window has the same search): label, description or option names. */
export function filterConfigRows(attrs, query) {
  const q = String(query ?? '').trim().toLowerCase();
  if (!q) return attrs;
  return attrs.filter((a) => [a.label, a.desc ?? '', ...(a.names ?? [])].some((t) => t.toLowerCase().includes(q)));
}

// ---------- ports of the C# additions (UixWorldEditLayout.Rows, UixWorldHeightRules.SliderValue, UixWorldEditRules) ----------

/**
 * UixWorldEditLayout.Rows: settings rows and section headers top to bottom in a list `width` wide. items = [{ header: true } |
 * { textHeight, controlHeight }]. A header is sectionHeaderHeight high (sectionGap above unless first); a row is its taller half +
 * rowPaddingY above and below, rowGap below. Returns { rows, texts, controls, height } (list coordinates).
 */
export function worldEditRowsLayout(items, width, textWidth, controlWidth) {
  const L = WORLDEDIT_LAYOUT;
  const w = Math.max(0, width);
  const cw = Math.min(Math.max(0, controlWidth), w);
  const tw = Math.min(Math.max(0, textWidth), Math.max(0, w - cw - 2 * L.formPaddingX));
  const rows = []; const texts = []; const controls = [];
  let y = 0;
  items.forEach((it, i) => {
    if (it.header) {
      if (i > 0) y += L.sectionGap;
      rows.push(rect(0, y, w, L.sectionHeaderHeight));
      texts.push(rect(L.formPaddingX, y, Math.max(0, w - 2 * L.formPaddingX), L.sectionHeaderHeight));
      controls.push(rect(w, y, 0, 0));
      y += L.sectionHeaderHeight + L.rowGap;
      return;
    }
    const th = Math.max(0, it.textHeight); const ch = Math.max(0, it.controlHeight);
    const inner = Math.max(th, ch);
    const h = inner + 2 * L.rowPaddingY;
    rows.push(rect(0, y, w, h));
    texts.push(rect(L.formPaddingX, y + L.rowPaddingY + (inner - th) / 2, tw, th));
    controls.push(rect(Math.max(0, w - L.formPaddingX - cw), y + L.rowPaddingY + (inner - ch) / 2, cw, ch));
    y += h + L.rowGap;
  });
  return { rows, texts, controls, height: Math.max(0, y - (items.length ? L.rowGap : 0)) };
}

/** UixWorldHeightRules.SliderValue: the height clamped into the range and snapped to its step (vanilla's slider). */
export function worldHeightSliderValue(range, mapsizeY) {
  const v = clamp(mapsizeY, range.min, range.max);
  const step = Math.max(1, range.step);
  return clamp(range.min + Math.round((v - range.min) / step) * step, range.min, range.max);
}

/** UixWorldEditRules.BlocksSave: a blank or invalid file name blocks Save; a missing .vcdbs only warns. */
export const fileNameBlocksSave = (problem) => problem === 'empty' || problem === 'invalid';

/** UixWorldEditRules.SliderStops: min..max by step without the skip values, never empty. */
export function sliderStops(min, max, step, skip = []) {
  if (max < min) [min, max] = [max, min];
  const s = Math.max(1, step);
  const stops = [];
  for (let v = min; v <= max && stops.length < 100000; v += s) if (!skip.includes(v)) stops.push(v);
  return stops.length ? stops : [min];
}

/** UixWorldEditRules.NearestStop: index of the stop nearest to value (ties: the lower stop). */
export function nearestStop(stops, value) {
  let best = 0; let d = Infinity;
  stops.forEach((s, i) => { const x = Math.abs(s - value); if (x < d) { d = x; best = i; } });
  return best;
}

/** UixWorldEditRules.SkipValues: vanilla's skip specs ("v" or "a...b" every step), times the multiplier (DoubleRange). */
export function skipValues(specs, multiplier = 1, step = 1) {
  const out = new Set();
  const scaledStep = Math.max(1, Math.trunc(step * multiplier));
  for (const spec of specs ?? []) {
    const parts = String(spec).split('...').filter((p) => p.length);
    const a = Number(parts[0]);
    if (!parts.length || Number.isNaN(a)) continue;
    const from = Math.trunc(a * multiplier);
    if (parts.length === 1) { out.add(from); continue; }
    const b = Number(parts[1]);
    if (Number.isNaN(b)) continue;
    for (let v = from; v <= Math.trunc(b * multiplier); v += scaledStep) out.add(v);
  }
  return [...out];
}

/** Re-exported for the view (one import). */
export { WORLDS_WINDOW };
