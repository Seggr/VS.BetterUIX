// Interfaces (DES-0010 / DES-0011): geometry of the BetterUIX replacement windows (container, creature contents, quern,
// barrel, firepit, tool mode, recipe selector, waypoint dialogs, world map frame + layer sidebar).
//
// SYNC: every constant block below mirrors C# constants. C# is the source of truth; a sync test compares them (flat
// `export const NAME = { key: value, ... };` object literals, keys = the C# names in camelCase). Unless noted, a block
// holds EVERY public numeric const of its class.
//   DIALOG_SHELL      <- UixDialogShellLayout            (BetterUIX.Controls.Vanilla)
//   TITLE_BAR         <- UixModalLayout.TitlePaddingLeft, GuiStyle.TitleBarHeight (vanilla; key vanillaTitleBarHeight)  [subset]
//   TITLE_BAR_SWITCH  <- UixTitleBarMovableLayout        (all float consts + the string const Ellipsis)
//   FORM_SWITCH       <- UixFormMetrics                  (SwitchWidth, SwitchHeight, SwitchThumbSize, SwitchThumbInset, SwitchTravel) [subset]
//   SCROLLBAR         <- UixScrollView                   (ThumbWidth, ThumbHoverWidth) [subset]
//   RESIZE_GRIP       <- BetterUIX.Vanilla.UixResizeGrip (private consts DotSize, DotStep)
//   SLOT_GRID_DIALOG  <- UixSlotGridDialogLayout
//   MACHINE_DIALOG    <- UixMachineDialogLayout
//   SELECTOR_DIALOG   <- UixSelectorDialogLayout
//   WAYPOINT_DIALOG   <- UixWaypointDialogLayout         (consts; DialogWidth is a property = contentWidth + 2 * padding)
//   MAP_SIZING        <- UixWorldMapSizing
//   MAP_FRAME         <- UixWorldMapFrameLayout          (float consts InsetOutset, VanillaCloseIconSize)
//   MAP_SIDEBAR       <- UixMapSidebarLayout             (all numeric consts incl. PanelOpacity, HeaderHit, NoHit)
//   LEGACY_SCROLLBAR  <- UixLegacyScrollbarLayout        (global restyle of vanilla scrollbars: compact thumb widths)
//   LEGACY_STYLES     <- UixLegacyStyles                 (global restyle paint: InsetMaxDarkness, DialogShadeAlpha)
//   INVENTORY_DIALOG  <- UixInventoryDialogLayout        (survival inventory: backpack, crafting grid, placement offsets)
//   CHARACTER_DIALOG  <- UixCharacterDialogLayout        (character window: compact tabs, columns, preview well, mod tab area)
//   CHARACTER_STATS_DRAWER <- UixCharacterStatsDrawerLayout (character window's stats drawer + toggle tab; numeric consts)
//   DEATH_SCREEN      <- UixDeathScreenLayout            (death screen card)
//   HUD_PANEL         <- UixHudPanelStyles               (batch 2: restyled AddGameOverlay / UixHudPanel)
//   HUD_STATBAR       <- UixStatbarLayout                (batch 2: restyled GuiElementStatbar geometry + flash timing)
//   HUD_STATBAR_STYLE <- UixStatbarStyles                (batch 2: stat bar paint)
//   ITEM_TOOLTIP      <- UixItemTooltipLayout            (batch 2: restyled GuiElementItemstackInfo well + card elevation)
//   KEY_HINT          <- UixKeyHintLayout                (batch 2: key chips + interaction help pills)
//   INGAME_ERROR      <- UixIngameErrorLayout            (batch 2: in-game error toast)
//   INGAME_DISCOVERY  <- UixIngameDiscoveryLayout        (batch 2: discovery banner)
//   SETTINGS_WINDOW   <- UixSettingsWindowLayout         (in-game settings window: columns, rows, control column)
//   HOTKEY_INPUT      <- UixHotkeyInput                  (key-combination capture field: padding and key caps)
//   CHARACTER_CREATION <- UixCharacterCreationLayout     (batch 6b: character creation window + compact barber)
//   VTML_COLORS       <- UixVtmlColors                   (batch 6b: VTML trait / flavour colours mapped to theme tokens)
// The functions below are ports of the matching C# methods (same formulas and literals); they are not sync-tested.

import * as C from './color.js';
import { SLOT_STYLE } from './inventory.js';

export const DIALOG_SHELL = {
  padding: 10,
  titleBarHeight: 26,
  contentGap: 6,
  contentTop: 32,
  insetPadding: 4,
};

export const TITLE_BAR = {
  titlePaddingLeft: 20,
  vanillaTitleBarHeight: 31,
};

export const TITLE_BAR_SWITCH = {
  gapToClose: 10,
  labelGap: 6,
  verticalPadding: 4,
  minUnit: 0.5,
  maxUnit: 0.7,
  minHitHeight: 22,
  titleGap: 12,
  minTitleWidth: 48,
  hitSlop: 3,
  ellipsis: '…',
};

export const FORM_SWITCH = {
  switchWidth: 36,
  switchHeight: 20,
  switchThumbSize: 16,
  switchThumbInset: 2,
  switchTravel: 16,
};

export const SCROLLBAR = {
  thumbWidth: 6,
  thumbHoverWidth: 8,
};

export const LEGACY_SCROLLBAR = {
  compactThumbWidth: 4,
  compactThumbHoverWidth: 6,
};

export const LEGACY_STYLES = {
  insetMaxDarkness: 1,
  dialogShadeAlpha: 0.45,
};

export const HUD_PANEL = {
  fillAlpha: 0.82,
  lightFillAlpha: 0.72,
  borderAlpha: 0.75,
  elevation: 2,
};

export const HUD_STATBAR = {
  maxTicks: 50,
  minFraction: 0.01,
  tickWidth: 1,
  borderWidth: 1,
  flashRingOutset: 2,
  flashSpeed: 6,
  flashRiseBoost: 3,
  jitterAmplitude: 5,
};

export const HUD_STATBAR_STYLE = {
  trackAlpha: 0.78,
  trackBorderAlpha: 0.75,
  fillHighlight: 0.3,
  fillShade: 0.2,
  foodSuccessMix: 0.3,
  oxygenWhiteMix: 0.45,
  ghostWhiteMix: 0.55,
  ghostOpacity: 0.45,
  futureAlpha: 0.45,
  tickAlpha: 0.5,
  flashRingWhiteMix: 0.2,
  flashRingWidth: 2,
  flashGlowAlpha: 0.7,
  flashGlowBlur: 12,
};

export const ITEM_TOOLTIP = {
  wellExtra: 40,
  cardElevation: 3,
};

export const KEY_HINT = {
  chipBottomBorder: 2,
  chipFillAlpha: 0.9,
  pillPaddingLeft: 6,
  pillPaddingRight: 10,
  pillFillAlpha: 0.62,
  pillExtraHeight: 2,
};

export const INGAME_ERROR = {
  visibleMs: 5000,
  fadeMs: 250,
  paddingX: 12,
  paddingY: 6,
  iconSize: 16,
  iconGap: 6,
  minHeight: 30,
  dangerMix: 0.22,
  surfaceAlpha: 0.88,
  borderAlpha: 0.7,
};

export const INGAME_DISCOVERY = {
  vanillaBoxWidth: 600,
  textBoxWidth: 700,
  ruleWidth: 40,
  ruleGap: 12,
  ruleThickness: 1,
  warningMix: 0.7,
  ruleAlpha: 0.6,
  strokeAlpha: 0.8,
};

export const RESIZE_GRIP = {
  dotSize: 2,
  dotStep: 4,
};

export const SLOT_GRID_DIALOG = {
  pitch: 51,
  slotPadding: 3,
  defaultMaxVisibleRows: 7,
  maxCount: 4096,
  scrollbarGap: 4,
  scrollbarWidth: 14,
  minWidth: 160,
  gripSize: 10,
  gripInset: 3,
  cornerHitSize: 14,
  edgeHitSize: 6,
};

export const MACHINE_DIALOG = {
  padding: 10,
  contentTop: 22,
  pitch: 51,
  insetPadding: 4,
  creatureColumns: 4,
  creatureMargin: 10,
  creatureTop: 32,
  outputSlotX: 153,
  progressLeft: 60,
  progressRight: 141,
  progressHeight: 20,
  firepitContentWidth: 210,
  firepitOutputTextHeight: 45,
  firepitCookingTop: 67,
  firepitCookingGap: 10,
  firepitFuelOffset: 110,
  firepitCookingColumns: 4,
  arrowTrackHeight: 8,
  arrowHeadSize: 16,
  arrowHeadGap: 2,
  flameIconSize: 28,
  flameBarHeight: 6,
  flameGap: 6,
  flameBarInset: 4,
  maxSlotCount: 4096,
};

export const SELECTOR_DIALOG = {
  pitch: 51,
  maxCount: 4096,
  toolModePadding: 10,
  toolModeLineGap: 5,
  toolModeLinePitch: 56,
  toolModeNameGap: 6,
  toolModeNameHeight: 25,
  recipePadding: 10,
  recipeContentTop: 22,
  recipeMaxColumns: 7,
  recipeMinContentWidth: 300,
  recipeInsetPadding: 4,
  recipeNameGap: 6,
  recipeTextGap: 4,
  recipeNameHeight: 24,
  recipeDescriptionHeight: 48,
  recipeIngredientHeight: 20,
};

export const WAYPOINT_DIALOG = {
  contentWidth: 360,
  padding: 10,
  titleBarHeight: 26,
  contentTop: 32,
  closeSize: 20,
  closeRightInset: 4,
  labelWidth: 100,
  rowGap: 10,
  labelGap: 6,
  colorCell: 22,
  colorGap: 6,
  iconCell: 30,
  iconGap: 4,
  buttonWidth: 100,
};

export const MAP_SIZING = {
  vanillaMapTop: 28,
  vanillaPadding: 3,
  vanillaMapWidth: 1200,
  vanillaMapHeight: 800,
  chromeWidth: 7,
  vanillaSpacerHeight: 350,
  chromeHeight: 34,
  vanillaAlignOffsetX: 10,
  defaultScreenMargin: 16,
  minMapWidth: 320,
  minMapHeight: 200,
};

export const MAP_FRAME = {
  insetOutset: 3,
  vanillaCloseIconSize: 15,
};

export const INVENTORY_DIALOG = {
  columns: 6,
  defaultVisibleRows: 7,
  bagSlotCount: 4,
  craftingColumns: 3,
  craftingSlotCount: 9,
  outputSlotId: 9,
  craftingGap: 20,
  craftingArrowLength: 32,
  craftingArrowGap: 6,
  craftingArrowShaftWidth: 3,
  outputGap: 44,
  centerOffsetX: 20,
  immersiveOffsetX: -12,
};

export const CHARACTER_DIALOG = {
  columnGap: 10,
  insetWidth: 190,
  slotRows: 6,
  armorRowStep: 102,
  modTabContentWidth: 385,
  vanillaTabContentTop: 25,
  tabHeight: 28,
  tabStripHeight: 29,
  tabsContentGap: 4,
};

export const CHARACTER_STATS_DRAWER = {
  width: 260,
  padding: 10,
  rowHeight: 20,
  headerHeight: 22,
  sectionGap: 10,
  barLabelWidth: 90,
  barHeight: 8,
  valueLabelWidth: 150,
  columnGap: 8,
  toggleWidth: 14,
  toggleHeight: 48,
};

export const DEATH_SCREEN = {
  cardWidth: 360,
  minCardWidth: 240,
  padding: 20,
  titleGap: 6,
  buttonsGap: 16,
  buttonGap: 8,
  preferredOffsetY: 40,
  screenMargin: 10,
};

/** UixTextDialogLayout (batch 5 text dialogs: sign text, sign post, books, journal, confirm). */
export const TEXT_DIALOG = {
  editorExtraWidth: 4,
  editorHeightTrim: 2,
  textInputButtonWidth: 90,
  fontSizeWidth: 80,
  textInputMinContentWidth: 290,
  buttonsGap: 12,
  inkGap: 8,
  inkSwatchSize: 12,
  inkSwatchGap: 6,
  signPostInputWidth: 250,
  signPostLabelGap: 10,
  signPostRowGap: 6,
  signPostButtonsGap: 16,
  signPostButtonWidth: 100,
  signPostMaxLabelWidth: 160,
  bookPageWidth: 400,
  bookPagePaddingX: 12,
  bookPagePaddingY: 8,
  bookTitleGap: 6,
  bookNavGap: 10,
  bookNavButtonWidth: 48,
  bookNavTextGap: 10,
  bookButtonWidth: 90,
  bookWideButtonWidth: 130,
  journalListWidth: 285,
  journalListHeight: 500,
  journalListOffsetX: 5,
  journalWindowGap: 10,
  journalPageWidth: 630,
  journalPageHeight: 450,
  journalNavGap: 12,
  journalNavButtonWidth: 130,
  journalNavTextGap: 10,
  confirmTextWidth: 500,
  confirmButtonsGap: 20,
  confirmButtonWidth: 100,
  maxBox: 4096,
};

export const SETTINGS_WINDOW = {
  defaultWidth: 880,
  defaultHeight: 600,
  minWidth: 640,
  minHeight: 400,
  screenMargin: 20,
  navWidth: 184,
  columnGap: 14,
  searchHeight: 36,
  navGap: 10,
  backHeight: 36,
  bannerGap: 10,
  sectionHeaderHeight: 26,
  sectionGap: 14,
  rowPaddingY: 7,
  rowGap: 2,
  controlWidth: 272,
  labelGap: 16,
  descriptionGap: 2,
  valueLabelWidth: 92,
  fieldWidth: 220,
};

export const HOTKEY_INPUT = {
  defaultHeight: 32,
  paddingX: 8,
  capGap: 4,
  capPaddingX: 6,
  capHeight: 20,
  capEdge: 2,
};

export const MAP_SIDEBAR = {
  inset: 8,
  padding: 6,
  headerHeight: 22,
  rowHeight: 24,
  rowGap: 2,
  checkSize: 14,
  labelGap: 8,
  chevronSize: 14,
  minWidth: 150,
  maxWidth: 240,
  sectionGap: 6,
  extrasLabelGap: 4,
  panelOpacity: 0.88,
  headerHit: -1,
  noHit: -2,
};

// ---------- helpers ----------

const clamp = (v, lo, hi) => Math.min(hi, Math.max(lo, v));
const rect = (x, y, w, h) => ({ x, y, w, h });
const right = (r) => r.x + r.w;
const bottom = (r) => r.y + r.h;
const fin = (v) => (Number.isFinite(v) ? v : 0);

/** Inline CSS placing a rect (unscaled px; the stage applies the GUI scale). */
export const at = (r) => `left:${r.x}px;top:${r.y}px;width:${r.w}px;height:${r.h}px`;

// ---------- title bar (UixWorldMapFrameLayout.CloseIconRect, UixTitleBarMovableLayout.Compute; scale 1) ----------

/** Vanilla close-icon hit rect relative to the bar: (W − 15 − 12, 5, 17, 17). */
export function closeIconRect(barWidth) {
  const icon = MAP_FRAME.vanillaCloseIconSize;
  return rect(barWidth - icon - 12, 5, icon + 2, icon + 2);
}

/** UixTitleBarMovableLayout.SwitchUnit at GUI scale 1. */
export function switchUnit(barHeight) {
  const S = TITLE_BAR_SWITCH;
  if (!Number.isFinite(barHeight) || barHeight <= 0) return S.maxUnit;
  return clamp((barHeight - 2 * S.verticalPadding) / FORM_SWITCH.switchHeight, S.minUnit, S.maxUnit);
}

/** UixTitleBarMovableLayout.Compute at GUI scale 1: { track, label, hit, showLabel, unit, titleMaxWidth }. */
export function titleBarSwitchLayout(barWidth, barHeight, labelWidth, labelHeight, titleLeft = TITLE_BAR.titlePaddingLeft) {
  const S = TITLE_BAR_SWITCH;
  const unit = switchUnit(barHeight);
  const trackW = FORM_SWITCH.switchWidth * unit;
  const trackH = FORM_SWITCH.switchHeight * unit;
  const close = closeIconRect(barWidth);
  let cy = close.y + close.h / 2;
  if (barHeight >= trackH) cy = clamp(cy, trackH / 2, barHeight - trackH / 2);
  const trackRight = close.x - S.gapToClose;
  const track = rect(trackRight - trackW, cy - trackH / 2, trackW, trackH);
  let label = rect(track.x - S.labelGap - labelWidth, cy - labelHeight / 2, labelWidth, labelHeight);
  const showLabel = labelWidth > 0 && label.x - S.titleGap - titleLeft >= S.minTitleWidth;
  if (!showLabel) label = rect(track.x, cy - labelHeight / 2, 0, labelHeight);
  const contentLeft = showLabel ? label.x : track.x;
  const titleMaxWidth = Math.max(0, contentLeft - S.titleGap - titleLeft);
  let top = Math.min(Math.min(track.y, showLabel ? label.y : track.y) - S.hitSlop, cy - S.minHitHeight / 2);
  let bot = Math.max(Math.max(bottom(track), showLabel ? bottom(label) : bottom(track)) + S.hitSlop, cy + S.minHitHeight / 2);
  if (barHeight > 0) {
    top = Math.max(0, top);
    bot = Math.min(barHeight, bot);
  }
  const left = contentLeft - S.hitSlop;
  const hitRight = right(track) + Math.min(S.hitSlop, S.gapToClose / 2);
  return { track, label, hit: rect(left, top, Math.max(0, hitRight - left), Math.max(0, bot - top)), showLabel, unit, titleMaxWidth };
}

/** UixToggleLayout.SwitchThumbX (unscaled form-switch px). */
export const switchThumbX = (progress) => FORM_SWITCH.switchThumbInset + FORM_SWITCH.switchTravel * progress;

// ---------- slot grid window (UixSlotGridDialogLayout) ----------

export function rowsFor(slotCount, columns) {
  const G = SLOT_GRID_DIALOG;
  const n = clamp(slotCount | 0, 0, G.maxCount);
  const c = clamp(columns | 0, 1, G.maxCount);
  return Math.max(1, Math.floor((n + c - 1) / c));
}

export function clampGridSize(slotCount, size) {
  const n = clamp(slotCount | 0, 0, SLOT_GRID_DIALOG.maxCount);
  const columns = clamp(size.columns | 0, 1, Math.max(1, n));
  return { columns, visibleRows: clamp(size.visibleRows | 0, 1, rowsFor(n, columns)) };
}

export function defaultGridSize(slotCount, columns, maxVisibleRows = SLOT_GRID_DIALOG.defaultMaxVisibleRows) {
  const c = clampGridSize(slotCount, { columns, visibleRows: 1 }).columns;
  return clampGridSize(slotCount, { columns: c, visibleRows: Math.min(rowsFor(slotCount, c), Math.max(1, maxVisibleRows)) });
}

/** UixSlotGridDialogLayout.Compute: { width, height, slotCount, columns, rows, visibleRows, scrollable, inset, grid, clip, scrollbar, grip }. */
export function slotGridGeometry(slotCount, size) {
  const G = SLOT_GRID_DIALOG;
  const D = DIALOG_SHELL;
  const count = clamp(slotCount | 0, 0, G.maxCount);
  const s = clampGridSize(count, size);
  const rows = rowsFor(count, s.columns);
  const scrollable = s.visibleRows < rows;
  const pad = D.insetPadding;
  const visibleWidth = s.columns * G.pitch - G.slotPadding;
  const visibleHeight = s.visibleRows * G.pitch - G.slotPadding;
  const scrollPart = scrollable ? G.scrollbarGap + G.scrollbarWidth : 0;
  const insetWidth = Math.max(visibleWidth + 2 * pad, G.minWidth - 2 * D.padding - scrollPart);
  const inset = rect(D.padding, D.contentTop, insetWidth, visibleHeight + 2 * pad);
  const gridX = inset.x + pad + Math.floor((insetWidth - 2 * pad - visibleWidth) / 2);
  const gridY = inset.y + pad;
  const width = right(inset) + scrollPart + D.padding;
  const height = bottom(inset) + D.padding;
  return {
    width,
    height,
    slotCount: count,
    columns: s.columns,
    rows,
    visibleRows: s.visibleRows,
    scrollable,
    inset,
    grid: rect(gridX, gridY, s.columns * G.pitch, rows * G.pitch),
    clip: rect(gridX, gridY, s.columns * G.pitch, visibleHeight),
    scrollbar: rect(right(inset) + (scrollable ? G.scrollbarGap : 0), inset.y, scrollable ? G.scrollbarWidth : 0, inset.h),
    grip: rect(width - G.gripInset - G.gripSize, height - G.gripInset - G.gripSize, G.gripSize, G.gripSize),
  };
}

/** UixResizeHandle as strings: 'none' | 'right' | 'bottom' | 'corner'. */
export function slotGridHitTest(g, x, y) {
  const G = SLOT_GRID_DIALOG;
  if (!Number.isFinite(x) || !Number.isFinite(y) || x < 0 || y < 0 || x >= g.width || y >= g.height || y < DIALOG_SHELL.titleBarHeight) return 'none';
  const r = x >= g.width - G.edgeHitSize;
  const b = y >= g.height - G.edgeHitSize;
  if ((x >= g.width - G.cornerHitSize && y >= g.height - G.cornerHitSize) || (r && b)) return 'corner';
  return r ? 'right' : b ? 'bottom' : 'none';
}

export function naturalWidth(columns, withScrollbar) {
  const G = SLOT_GRID_DIALOG;
  const D = DIALOG_SHELL;
  const c = clamp(columns | 0, 1, G.maxCount);
  return 2 * D.padding + 2 * D.insetPadding + c * G.pitch - G.slotPadding + (withScrollbar ? G.scrollbarGap + G.scrollbarWidth : 0);
}

function wholeSlots(available) {
  if (!Number.isFinite(available)) return 1;
  return clamp(Math.floor(available / SLOT_GRID_DIALOG.pitch + 0.5), 1, SLOT_GRID_DIALOG.maxCount);
}

export function columnsForWidth(width, withScrollbar) {
  const G = SLOT_GRID_DIALOG;
  const D = DIALOG_SHELL;
  return wholeSlots(width - 2 * D.padding - 2 * D.insetPadding - (withScrollbar ? G.scrollbarGap + G.scrollbarWidth : 0) + G.slotPadding);
}

export function visibleRowsForHeight(height) {
  const D = DIALOG_SHELL;
  return wholeSlots(height - D.contentTop - D.padding - 2 * D.insetPadding + SLOT_GRID_DIALOG.slotPadding);
}

export function fitGridInto(slotCount, size, maxWidth, maxHeight) {
  let s = clampGridSize(slotCount, size);
  if (Number.isFinite(maxWidth) && maxWidth > 0) {
    while (s.columns > 1 && slotGridGeometry(slotCount, s).width > maxWidth) s = clampGridSize(slotCount, { ...s, columns: s.columns - 1 });
  }
  if (Number.isFinite(maxHeight) && maxHeight > 0) {
    while (s.visibleRows > 1 && slotGridGeometry(slotCount, s).height > maxHeight) s = clampGridSize(slotCount, { ...s, visibleRows: s.visibleRows - 1 });
  }
  return s;
}

/** UixSlotGridDialogLayout.Snap: the grid size while dragging `handle` by (dx, dy) from `start`. */
export function snapGridSize(slotCount, start, handle, dx, dy, maxWidth = Infinity, maxHeight = Infinity) {
  const from = clampGridSize(slotCount, start);
  if (handle === 'none') return from;
  const g = slotGridGeometry(slotCount, from);
  const horizontal = handle === 'right' || handle === 'corner';
  const vertical = handle === 'bottom' || handle === 'corner';
  const rows = vertical ? visibleRowsForHeight(g.height + fin(dy)) : from.visibleRows;
  let result;
  if (horizontal) {
    const width = naturalWidth(from.columns, g.scrollable) + fin(dx);
    result = clampGridSize(slotCount, { columns: columnsForWidth(width, false), visibleRows: rows });
    if (slotGridGeometry(slotCount, result).scrollable) result = clampGridSize(slotCount, { columns: columnsForWidth(width, true), visibleRows: rows });
  } else {
    result = clampGridSize(slotCount, { columns: from.columns, visibleRows: rows });
  }
  return fitGridInto(slotCount, result, maxWidth, maxHeight);
}

// ---------- machines (UixMachineDialogLayout) ----------

const M = MACHINE_DIALOG;
const slotAt = (x, y) => rect(M.padding + x, M.padding + y, M.pitch, M.pitch);

function progressBetween(rowTop) {
  const cy = M.padding + rowTop + (M.pitch - 3) / 2;
  return rect(M.padding + M.progressLeft, cy - M.progressHeight / 2, M.progressRight - M.progressLeft, M.progressHeight);
}

export function quernLayout() {
  return {
    width: M.outputSlotX + M.pitch + 2 * M.padding,
    height: M.contentTop + M.pitch + 2 * M.padding,
    inputSlot: slotAt(0, M.contentTop),
    outputSlot: slotAt(M.outputSlotX, M.contentTop),
    progress: progressBetween(M.contentTop),
  };
}

export function barrelLayout() {
  const input = slotAt(0, M.contentTop);
  const seal = rect(M.padding, bottom(input) + 8, 84, 28);
  const meter = rect(M.padding + 100, M.padding + M.contentTop, 40, 200);
  const panel = rect(M.padding + 160, M.padding + M.contentTop, 160, 200);
  const ti = 8;
  const contentWidth = right(panel) - M.padding;
  const contentHeight = Math.max(bottom(meter), bottom(panel)) - M.padding;
  return {
    width: contentWidth + 2 * M.padding,
    height: contentHeight + 2 * M.padding,
    inputSlot: input,
    sealButton: seal,
    meter,
    contentPanel: panel,
    contentText: rect(panel.x + ti, panel.y + ti, panel.w - 2 * ti, panel.h - 2 * ti),
  };
}

export function firepitLayout(cookingSlotCount, haveCookingContainer) {
  const count = clamp(cookingSlotCount | 0, 0, M.maxSlotCount);
  const spacingRows = Math.floor(count / M.firepitCookingColumns);
  const rows = Math.floor((count + M.firepitCookingColumns - 1) / M.firepitCookingColumns);
  const rowsTop = M.firepitCookingTop + spacingRows * M.pitch + M.firepitCookingGap;
  const ore = slotAt(0, rowsTop);
  const fuel = slotAt(0, rowsTop + M.firepitFuelOffset);
  const progress = progressBetween(rowsTop);
  const flame = rect(M.padding, ore.y + 52, 48, 52);
  return {
    width: M.firepitContentWidth + 2 * M.padding,
    height: bottom(fuel) - M.padding + 2 * M.padding,
    hasCookingSlots: haveCookingContainer && count > 0,
    cookingColumns: M.firepitCookingColumns,
    cookingRows: rows,
    cookingSlots: rect(M.padding, M.padding + M.firepitCookingTop, M.firepitCookingColumns * M.pitch, rows * M.pitch),
    oreSlot: ore,
    fuelSlot: fuel,
    outputSlot: slotAt(M.outputSlotX, rowsTop),
    outputText: rect(M.padding, M.padding + M.contentTop, M.firepitContentWidth, M.firepitOutputTextHeight),
    oreTemperature: rect(progress.x, bottom(progress) + 2, progress.w, 20),
    fuelTemperature: rect(M.padding + M.progressLeft, fuel.y + (M.pitch - 3) / 2 - 10, 90, 20),
    flame,
    progress,
  };
}

/** UixMachineDialogLayout.ProgressArrow: { track, head }. */
export function progressArrow(r) {
  const w = Math.max(0, fin(r.w));
  const h = Math.max(0, fin(r.h));
  const head = Math.min(Math.min(h, M.arrowHeadSize), w);
  const cy = fin(r.y) + h / 2;
  const trackH = Math.min(h, M.arrowTrackHeight);
  return {
    track: rect(fin(r.x), cy - trackH / 2, Math.max(0, w - head - M.arrowHeadGap), trackH),
    head: rect(fin(r.x) + w - head, cy - head / 2, head, head),
  };
}

/** UixMachineDialogLayout.FlameGauge: { iconCenterX, iconCenterY, iconSize, bar }. */
export function flameGauge(r) {
  const w = Math.max(0, fin(r.w));
  const h = Math.max(0, fin(r.h));
  const icon = Math.max(0, Math.min(Math.min(w, h - M.flameBarHeight - M.flameGap), M.flameIconSize));
  const gap = icon > 0 ? M.flameGap : 0;
  const barH = Math.min(M.flameBarHeight, h);
  const top = fin(r.y) + Math.max(0, (h - (icon + gap + barH)) / 2);
  const barW = Math.max(0, w - 2 * M.flameBarInset);
  return {
    iconCenterX: fin(r.x) + w / 2,
    iconCenterY: top + icon / 2,
    iconSize: icon,
    bar: rect(fin(r.x) + (w - barW) / 2, top + icon + gap, barW, barH),
  };
}

// ---------- selectors (UixSelectorDialogLayout) ----------

const SD = SELECTOR_DIALOG;

/** UixSelectorDialogLayout.ToolMode: { width, height, columns, lines, name, line(k, n) }. */
export function toolModeLayout(lineItemCounts, maxNameWidth) {
  const counts = lineItemCounts ?? [];
  let columns = 1;
  for (const c of counts) columns = Math.max(columns, clamp(c | 0, 0, SD.maxCount));
  const lines = Math.max(1, counts.length);
  const nameWidth = Number.isFinite(maxNameWidth) ? Math.max(0, maxNameWidth) : 0;
  const contentWidth = Math.max(columns * SD.pitch, nameWidth + 1);
  const linesHeight = lines * SD.pitch + (lines - 1) * SD.toolModeLineGap;
  const name = rect(SD.toolModePadding, SD.toolModePadding + linesHeight + SD.toolModeNameGap, contentWidth, SD.toolModeNameHeight);
  return {
    width: contentWidth + 2 * SD.toolModePadding,
    height: bottom(name) + SD.toolModePadding,
    columns,
    lines,
    name,
    line: (k, n) => rect(SD.toolModePadding, SD.toolModePadding + Math.max(0, k) * SD.toolModeLinePitch, Math.max(0, n) * SD.pitch, SD.pitch),
  };
}

/** UixSelectorDialogLayout.RecipeSelector. */
export function recipeSelectorLayout(recipeCount) {
  const count = clamp(recipeCount | 0, 1, SD.maxCount);
  const columns = Math.min(count, SD.recipeMaxColumns);
  const rows = Math.floor((count + columns - 1) / columns);
  const gridWidth = columns * SD.pitch;
  const gridHeight = rows * SD.pitch;
  const contentWidth = Math.max(SD.recipeMinContentWidth, gridWidth + 2 * SD.recipeInsetPadding);
  const inset = rect(SD.recipePadding, SD.recipePadding + SD.recipeContentTop, contentWidth, gridHeight + 2 * SD.recipeInsetPadding);
  const visibleWidth = gridWidth - (SD.pitch - 48);
  const grid = rect(inset.x + (contentWidth - visibleWidth) / 2, inset.y + SD.recipeInsetPadding, gridWidth, gridHeight);
  const name = rect(SD.recipePadding, bottom(inset) + SD.recipeNameGap, contentWidth, SD.recipeNameHeight);
  const description = rect(SD.recipePadding, bottom(name) + SD.recipeTextGap, contentWidth, SD.recipeDescriptionHeight);
  const ingredient = rect(SD.recipePadding, bottom(description) + SD.recipeTextGap, contentWidth, SD.recipeIngredientHeight);
  return { width: contentWidth + 2 * SD.recipePadding, height: bottom(ingredient) + SD.recipePadding, columns, rows, inset, grid, name, description, ingredient };
}

// ---------- world map (UixWorldMapSizing, UixMapSidebarLayout) ----------

/** UixWorldMapSizing.DialogSize with the BetterUIX spacer: (map + chrome). */
export const mapDialogSize = (map) => ({ w: map.w + MAP_SIZING.chromeWidth, h: map.h + MAP_SIZING.chromeHeight });

const SB = MAP_SIDEBAR;

export function sidebarWidth(widestLabel, headerTitleWidth) {
  const label = Number.isFinite(widestLabel) && widestLabel > 0 ? widestLabel : 0;
  const title = Number.isFinite(headerTitleWidth) && headerTitleWidth > 0 ? headerTitleWidth : 0;
  const row = 2 * SB.padding + SB.checkSize + SB.labelGap + label;
  const header = 2 * SB.padding + title + SB.labelGap + SB.chevronSize;
  return clamp(Math.ceil(Math.max(row, header)), SB.minWidth, SB.maxWidth);
}

export const sidebarRowTop = (i) => SB.padding + SB.headerHeight + SB.rowGap + Math.max(0, i) * (SB.rowHeight + SB.rowGap);

export function sidebarRowsHeight(count, collapsed) {
  const n = collapsed ? 0 : Math.max(0, count);
  return n === 0 ? 2 * SB.padding + SB.headerHeight : sidebarRowTop(n - 1) + SB.rowHeight + SB.padding;
}

export const sidebarExtrasHeight = (titleHeight, controlHeight) => SB.sectionGap + titleHeight + SB.extrasLabelGap + controlHeight + SB.padding;

export const sidebarExtrasControlTop = (titleHeight) => SB.sectionGap + titleHeight + SB.extrasLabelGap;

// ---------- Global restyle of legacy vanilla elements (tier B: UixLegacyScrollbarLayout, UixLegacySwitchLayout,
// UixLegacyStyles, UixSlotStyles.VanillaSlotTint) ----------

/** UixLegacyScrollbarLayout.ThumbWidth: unscaled thumb width for hover 0..1. */
export function legacyThumbWidth(compact, hover) {
  const h = clamp(fin(hover), 0, 1);
  const rest = compact ? LEGACY_SCROLLBAR.compactThumbWidth : SCROLLBAR.thumbWidth;
  const wide = compact ? LEGACY_SCROLLBAR.compactThumbHoverWidth : SCROLLBAR.thumbHoverWidth;
  return rest + (wide - rest) * h;
}

/** UixLegacyScrollbarLayout.Compute (scale 1): track + thumb inside vanilla's inner scrollbar rect. */
export function legacyScrollbarGeometry(inner, handlePosition, handleHeight, hover, compact) {
  const innerW = Math.max(0, inner.w);
  const innerH = Math.max(0, inner.h);
  const width = Math.min(innerW, legacyThumbWidth(compact, hover));
  const x = inner.x + (innerW - width) / 2;
  const height = clamp(fin(handleHeight), 0, innerH);
  const top = clamp(fin(handlePosition), 0, Math.max(0, innerH - height));
  return {
    track: rect(x, inner.y, width, innerH),
    thumb: rect(x, inner.y + top, width, height),
    width,
    canScroll: innerH > fin(handleHeight) + 0.001,
  };
}

/** Vanilla GuiElementScrollbar.SetNewTotalHeight: handle height (min 10) for a visible / total ratio. */
export const vanillaHandleHeight = (innerHeight, visible, total) => Math.max(10, clamp(visible / total, 0, 1) * innerHeight);

/** UixLegacySwitchLayout.Compute: the compact switch track inside vanilla's switch square, and its unit. */
export function legacySwitchGeometry(x, y, size, padding) {
  const edge = Math.max(0, size);
  const pad = clamp(padding, 0, edge / 2);
  const inner = edge - 2 * pad;
  const unit = inner / FORM_SWITCH.switchWidth;
  const height = FORM_SWITCH.switchHeight * unit;
  return { track: rect(x + pad, y + (edge - height) / 2, inner, height), unit };
}

/** UixLegacySwitchLayout.Thumb. */
export function legacySwitchThumb(g, progress) {
  const size = FORM_SWITCH.switchThumbSize * g.unit;
  return rect(g.track.x + switchThumbX(clamp(progress, 0, 1)) * g.unit, g.track.y + FORM_SWITCH.switchThumbInset * g.unit, size, size);
}

/** UixLegacyStyles.InsetDarkness: vanilla paints black at 1 - brightness. */
export const insetDarkness = (brightness) => (Number.isFinite(brightness) ? clamp(1 - brightness, 0, 1) * LEGACY_STYLES.insetMaxDarkness : 0.15);

/** UixLegacyStyles.Inset fill (panel fill pulled toward the background and the well alpha), as a hex colour. */
export function legacyInsetFill(theme, brightness) {
  const fill = C.multiplyAlpha(C.parseHex(theme.colors['surface-raised']), 0.55);
  const d = insetDarkness(brightness);
  const dark = C.mix(fill, C.parseHex(theme.colors.background), d);
  return C.toHex(C.withAlpha(dark, fill.a + (Math.max(fill.a, SLOT_STYLE.wellAlpha) - fill.a) * d));
}

/** UixSlotStyles.VanillaSlotBack: the bridged GuiStyle.DialogSlotBackColor (middle of the well gradient). */
export function vanillaSlotBack(theme) {
  const bg = C.parseHex(theme.colors.background);
  const raised = C.parseHex(theme.colors['surface-raised']);
  return C.withAlpha(C.mix(bg, raised, SLOT_STYLE.wellTopMix * 0.5), SLOT_STYLE.wellAlpha);
}

/** UixSlotStyles.VanillaSlotTint: the restyled fill of a vanilla slot with HexBackgroundColor (null hex = plain slot). */
export function vanillaSlotTint(theme, hex) {
  const back = vanillaSlotBack(theme);
  const color = hex ? C.tryParseHex(hex) : null;
  return C.toHex(color ? C.withAlpha(C.mix(back, color, SLOT_STYLE.backgroundTintAmount), SLOT_STYLE.wellAlpha) : back);
}

// ---------- HUD (batch 2: UixHudPanelStyles, UixStatbarLayout / UixStatbarStyles, UixItemTooltipLayout, UixKeyHintLayout,
// UixIngameErrorLayout, UixIngameDiscoveryLayout); scale 1 ----------

const tok = (theme, key) => C.parseHex(theme.colors[key]);

/** UixHudPanelStyles.Panel fill for kind 'default' | 'light' (hex). */
export const hudPanelFill = (theme, kind = 'default') =>
  C.toHex(C.multiplyAlpha(tok(theme, 'surface'), kind === 'light' ? HUD_PANEL.lightFillAlpha : HUD_PANEL.fillAlpha));

/** UixHudPanelStyles.Panel border (hex). */
export const hudPanelBorder = (theme) => C.toHex(C.multiplyAlpha(tok(theme, 'border'), HUD_PANEL.borderAlpha));

/** UixStatbarLayout.Fraction: vanilla value / (max - min), clamped. */
export function statbarFraction(value, min, max) {
  const range = max - min;
  if (!Number.isFinite(value) || !Number.isFinite(range) || range <= 0) return 0;
  return clamp(value / range, 0, 1);
}

/** UixStatbarLayout.TickCount: min(50, (int)((max - min) / interval)) segments. */
export function statbarTickCount(min, max, interval) {
  const range = max - min;
  if (!Number.isFinite(range) || !Number.isFinite(interval) || range <= 0 || interval <= 0) return 0;
  const n = range / interval;
  return !Number.isFinite(n) || n >= HUD_STATBAR.maxTicks ? HUD_STATBAR.maxTicks : Math.max(0, Math.trunc(n));
}

/** UixStatbarLayout.TickRects (scale 1): one line at inner.w * i / count for i = 1 .. count - 1. */
export function statbarTickRects(inner, count) {
  if (count < 2 || !(inner.w > 0) || !(inner.h > 0)) return [];
  const w = Math.max(1, Math.round(HUD_STATBAR.tickWidth));
  return Array.from({ length: count - 1 }, (_, k) => rect(Math.round(inner.x + (inner.w * (k + 1)) / count - w / 2), inner.y, w, inner.h));
}

/** UixStatbarLayout.GhostFraction. */
export function statbarGhostFraction(valueFraction, previousFraction, previousSize) {
  const v = clamp(fin(valueFraction), 0, 1);
  const p = clamp(fin(previousFraction), 0, 1);
  return p <= v ? v : v + (p - v) * clamp(fin(previousSize), 0, 1);
}

/** UixStatbarLayout.Compute (scale 1): { track, inner, fill, ghost, future } (null = not drawn). */
export function statbarGeometry(bar, valueFraction, ghostFraction, futureDelta, rightToLeft) {
  const b = HUD_STATBAR.borderWidth;
  const iw = Math.max(0, bar.w - 2 * b);
  const ih = Math.max(0, bar.h - 2 * b);
  const inner = rect(bar.x + b, bar.y + b, iw, ih);
  const v = clamp(fin(valueFraction), 0, 1);
  const seg = (from, to) => {
    const a = clamp(from, 0, 1);
    const c = clamp(to, 0, 1);
    return c <= a ? null : rect(rightToLeft ? right(inner) - c * iw : inner.x + a * iw, inner.y, (c - a) * iw, ih);
  };
  const m = HUD_STATBAR.minFraction;
  return {
    track: bar,
    inner,
    fill: v > m ? seg(0, v) : null,
    ghost: ghostFraction != null && ghostFraction > m ? seg(v, ghostFraction) : null,
    future: futureDelta != null && Number.isFinite(futureDelta) && futureDelta > m ? seg(v, v + futureDelta) : null,
  };
}

/** UixStatbarLayout.AdvanceFlash: { shouldFlash, flashTime, alpha }. */
export function statbarFlash(shouldFlash, flashTime, dt) {
  if (!shouldFlash) return { shouldFlash: false, flashTime, alpha: 0 };
  let time = fin(flashTime) + HUD_STATBAR.flashSpeed * Math.max(0, fin(dt));
  let a = Math.sin(time);
  let flash = true;
  if (a < 0) {
    flash = false;
    time = 0;
  }
  if (time < Math.PI / 2) a = Math.min(1, a * HUD_STATBAR.flashRiseBoost);
  return { shouldFlash: flash, flashTime: time, alpha: clamp(a, 0, 1) };
}

/** UixStatbarStyles.BarColor for tone 'health' | 'food' | 'oxygen' | 'xp', or a custom hex kept as is (hex). */
export function statbarColor(theme, tone) {
  const S = HUD_STATBAR_STYLE;
  switch (tone) {
    case 'health': return C.toHex(C.withAlpha(tok(theme, 'danger'), 1));
    case 'food': return C.toHex(C.withAlpha(C.mix(tok(theme, 'warning'), tok(theme, 'success'), S.foodSuccessMix), 1));
    case 'oxygen': return C.toHex(C.withAlpha(C.mix(tok(theme, 'focus-ring'), C.WHITE, S.oxygenWhiteMix), 1));
    case 'xp': return C.toHex(C.withAlpha(tok(theme, 'warning'), 1));
    default: return tone;
  }
}

/** UixStatbarStyles paint for a bar colour (hex in): track, border, fill gradient, ghost, future, tick, flash ring + glow (hex). */
export function statbarPaint(theme, barHex) {
  const S = HUD_STATBAR_STYLE;
  const bar = C.parseHex(barHex);
  return {
    track: C.toHex(C.multiplyAlpha(tok(theme, 'background'), S.trackAlpha)),
    trackBorder: C.toHex(C.multiplyAlpha(tok(theme, 'shadow'), S.trackBorderAlpha)),
    fillFrom: C.toHex(C.lighten(bar, S.fillHighlight)),
    fillTo: C.toHex(C.darken(bar, S.fillShade)),
    ghost: C.toHex(C.mix(bar, C.WHITE, S.ghostWhiteMix)),
    future: C.toHex(C.multiplyAlpha(tok(theme, 'success'), S.futureAlpha)),
    tick: C.toHex(C.multiplyAlpha(tok(theme, 'shadow'), S.tickAlpha)),
    ring: C.toHex(C.withAlpha(C.mix(bar, C.WHITE, S.flashRingWhiteMix), 1)),
    glow: C.toHex(C.withAlpha(bar, S.flashGlowAlpha)),
  };
}

/** UixItemTooltipLayout.Well (scale 1): the preview well at the content origin, marginTop below it. */
export function itemTooltipWell(contentX, contentY, marginTop = 24, itemStackSize = 64) {
  const size = Math.floor(Math.max(0, itemStackSize) + ITEM_TOOLTIP.wellExtra);
  return rect(contentX, contentY + marginTop, size, size);
}

/** UixKeyHintLayout.Chip (scale 1): vanilla HotkeyComponent.DrawHotkey geometry and advance. */
export function keyChip(x, y, textWidth, lineHeight, textHeight, plusWidth, symbolSpacing, leftRightPadding) {
  const plus = x > 0;
  const plusX = x + symbolSpacing;
  const plusY = y + (lineHeight - textHeight) / 2 + 2;
  if (plus) x += plusWidth + 2 * symbolSpacing;
  return {
    hasPlus: plus,
    plusX,
    plusY,
    chip: rect(x + 1, y + 1, Math.trunc(textWidth + leftRightPadding * 2), lineHeight),
    textX: Math.trunc(x + 1 + leftRightPadding),
    textY: Math.trunc(y + (lineHeight - textHeight) / 2 + 1),
    advance: Math.trunc(x + symbolSpacing + textWidth + leftRightPadding * 2),
  };
}

/** UixKeyHintLayout.HelpContentStart / HelpPill (scale 1). */
export const helpContentStart = (hasItemWell) => (hasItemWell ? 0 : KEY_HINT.pillPaddingLeft);
export const helpPill = (contentEnd, drawY, lineHeight) =>
  rect(0, drawY, Math.max(0, contentEnd) + KEY_HINT.pillPaddingRight, lineHeight + KEY_HINT.pillExtraHeight);

/** UixKeyHintStyles: chip fill + border, "+" colour, pill fill (hex). */
export const keyHintPaint = (theme) => ({
  chip: C.toHex(C.multiplyAlpha(tok(theme, 'surface-raised'), KEY_HINT.chipFillAlpha)),
  chipBorder: theme.colors.border,
  plus: theme.colors['text-muted'],
  pill: C.toHex(C.multiplyAlpha(tok(theme, 'surface'), KEY_HINT.pillFillAlpha)),
});

/** UixIngameErrorLayout.Alpha. */
export function ingameErrorAlpha(elapsedMs) {
  const E = INGAME_ERROR;
  if (elapsedMs < 0 || elapsedMs >= E.visibleMs) return 0;
  const left = E.visibleMs - elapsedMs;
  return left >= E.fadeMs ? 1 : left / E.fadeMs;
}

/** UixIngameErrorLayout.Compute (scale 1): { toast, iconCenterX, iconCenterY, textX, textY }. */
export function ingameErrorGeometry(lane, textWidth, textHeight) {
  const E = INGAME_ERROR;
  const tw = Math.max(0, fin(textWidth));
  const th = Math.max(0, fin(textHeight));
  const width = Math.min(Math.max(0, lane.w), tw + 2 * E.paddingX + E.iconSize + E.iconGap);
  const height = Math.max(E.minHeight, th + 2 * E.paddingY);
  const toast = rect(Math.round(lane.x + (lane.w - width) / 2), Math.round(lane.y + (lane.h - height) / 2), Math.round(width), Math.round(height));
  const cy = toast.y + toast.h / 2;
  return {
    toast,
    iconCenterX: toast.x + E.paddingX + E.iconSize / 2,
    iconCenterY: cy,
    textX: Math.round(toast.x + E.paddingX + E.iconSize + E.iconGap),
    textY: Math.round(cy - th / 2),
  };
}

/** UixIngameErrorLayout.Toast paint: fill + border (hex). */
export const ingameErrorPaint = (theme) => ({
  fill: C.toHex(C.mix(C.multiplyAlpha(tok(theme, 'surface'), INGAME_ERROR.surfaceAlpha), tok(theme, 'danger'), INGAME_ERROR.dangerMix)),
  border: C.toHex(C.multiplyAlpha(tok(theme, 'danger'), INGAME_ERROR.borderAlpha)),
});

/** UixIngameDiscoveryLayout.CenteredTextX: (600 - 700) / 2. */
export const discoveryCenteredX = () => (INGAME_DISCOVERY.vanillaBoxWidth - INGAME_DISCOVERY.textBoxWidth) / 2;

/** UixIngameDiscoveryLayout.Rules (scale 1): the two rules flanking a line centred on (centerX, centerY). */
export function discoveryRules(centerX, centerY, textWidth) {
  const D = INGAME_DISCOVERY;
  const half = Math.max(0, fin(textWidth)) / 2;
  const h = Math.max(1, Math.round(D.ruleThickness));
  const y = Math.round(centerY - h / 2);
  return {
    left: rect(Math.round(centerX - half - D.ruleGap - D.ruleWidth), y, D.ruleWidth, h),
    right: rect(Math.round(centerX + half + D.ruleGap), y, D.ruleWidth, h),
  };
}

/** UixIngameDiscoveryLayout.TextColor / RuleColor (hex). */
export const discoveryTextColor = (theme) => C.toHex(C.withAlpha(C.mix(tok(theme, 'text'), tok(theme, 'warning'), INGAME_DISCOVERY.warningMix), 1));
export const discoveryRuleColor = (theme) => C.toHex(C.multiplyAlpha(tok(theme, 'warning'), INGAME_DISCOVERY.ruleAlpha));

// ---------- core windows (UixInventoryDialogLayout / UixCharacterDialogLayout / UixDeathScreenLayout) ----------

/**
 * UixInventoryDialogLayout.Compute: { width, height, slotCount, rows, visibleRows, scrollable, inset, grid, clip, scrollbar,
 * craftingGrid, outputSlot } for backpack slots WITHOUT the bag slots.
 */
export function inventoryDialogLayout(slotCount, visibleRows = INVENTORY_DIALOG.defaultVisibleRows) {
  const G = SLOT_GRID_DIALOG;
  const D = DIALOG_SHELL;
  const V = INVENTORY_DIALOG;
  const pad = D.insetPadding;
  const count = clamp(slotCount | 0, 0, G.maxCount);
  const rows = rowsFor(count, V.columns);
  const visible = clamp(visibleRows | 0, 1, G.maxCount);
  const visibleWidth = V.columns * G.pitch - G.slotPadding;
  const visibleHeight = visible * G.pitch - G.slotPadding;
  const inset = rect(D.padding, D.contentTop, visibleWidth + 2 * pad, visibleHeight + 2 * pad);
  const scrollbar = rect(right(inset) + G.scrollbarGap, D.contentTop, G.scrollbarWidth, inset.h);
  const craftX = right(scrollbar) + V.craftingGap;
  const craftingGrid = rect(craftX, D.contentTop + pad, V.craftingColumns * G.pitch, V.craftingColumns * G.pitch);
  const craftingBottom = craftingGrid.y + craftingGrid.h - G.slotPadding;
  const outputSlot = rect(craftX + Math.floor((V.craftingColumns - 1) / 2) * G.pitch, craftingBottom + V.outputGap, G.pitch, G.pitch);
  const arrowCenterX = outputSlot.x + (G.pitch - G.slotPadding) / 2;
  const craftingArrow = rect(arrowCenterX - M.arrowHeadSize / 2, craftingBottom + V.craftingArrowGap, M.arrowHeadSize, V.craftingArrowLength);
  return {
    width: craftX + V.craftingColumns * G.pitch - G.slotPadding + D.padding,
    height: Math.max(bottom(inset), outputSlot.y + G.pitch - G.slotPadding) + D.padding,
    slotCount: count,
    rows,
    visibleRows: visible,
    scrollable: rows > visible,
    inset,
    grid: rect(D.padding + pad, D.contentTop + pad, V.columns * G.pitch, rows * G.pitch),
    clip: rect(D.padding + pad, D.contentTop + pad, V.columns * G.pitch, visibleHeight),
    scrollbar,
    craftingGrid,
    outputSlot,
    craftingArrow,
  };
}

/** UixInventoryDialogLayout.DownArrow: { track (shaft, top to the head centre), head (square at the bottom) }. */
export function downArrow(r) {
  const w = Math.max(0, fin(r.w));
  const h = Math.max(0, fin(r.h));
  const head = Math.min(Math.min(w, M.arrowHeadSize), h);
  const cx = fin(r.x) + w / 2;
  const trackW = Math.min(w, INVENTORY_DIALOG.craftingArrowShaftWidth);
  return {
    track: rect(cx - trackW / 2, fin(r.y), trackW, Math.max(0, h - head / 2)),
    head: rect(cx - head / 2, fin(r.y) + h - head, head, head),
  };
}

/** UixCharacterDialogLayout.ColumnsWidth: armour column (optional), left column, preview well, right column. */
export function characterColumnsWidth(showArmorSlots) {
  const C2 = CHARACTER_DIALOG;
  const slot = SLOT_GRID_DIALOG.pitch - SLOT_GRID_DIALOG.slotPadding;
  const width = slot + C2.columnGap + C2.insetWidth + C2.columnGap + slot;
  return showArmorSlots ? width + slot + C2.columnGap : width;
}

/** UixCharacterDialogLayout.Compute: { width, height, tabs, content, modTabArea, showArmorSlots, armorHead/Body/Legs, leftSlots, inset, rightSlots }. */
export function characterDialogLayout(tabsHeight, showArmorSlots) {
  const G = SLOT_GRID_DIALOG;
  const D = DIALOG_SHELL;
  const C2 = CHARACTER_DIALOG;
  const slot = G.pitch - G.slotPadding;
  const tabsH = Number.isFinite(tabsHeight) ? Math.max(0, tabsHeight) : 0;
  const columns = characterColumnsWidth(showArmorSlots);
  const contentWidth = Math.max(C2.modTabContentWidth, columns);
  const contentHeight = C2.slotRows * G.pitch - G.slotPadding;
  const tabs = rect(D.padding, D.contentTop, contentWidth, tabsH);
  const content = rect(D.padding, bottom(tabs) + C2.tabsContentGap, contentWidth, contentHeight);
  let x = content.x + Math.floor((contentWidth - columns) / 2);
  const y = content.y;
  const empty = rect(0, 0, 0, 0);
  let armorHead = empty;
  let armorBody = empty;
  let armorLegs = empty;
  if (showArmorSlots) {
    armorHead = rect(x, y, G.pitch, G.pitch);
    armorBody = rect(x, y + C2.armorRowStep, G.pitch, G.pitch);
    armorLegs = rect(x, y + 2 * C2.armorRowStep, G.pitch, G.pitch);
    x += slot + C2.columnGap;
  }
  const inset = rect(x + slot + C2.columnGap, y, C2.insetWidth, contentHeight);
  return {
    width: contentWidth + 2 * D.padding,
    height: bottom(content) + D.padding,
    tabs,
    content,
    modTabArea: rect(D.padding, content.y - C2.vanillaTabContentTop, contentWidth, contentHeight + C2.vanillaTabContentTop),
    showArmorSlots,
    armorHead,
    armorBody,
    armorLegs,
    leftSlots: rect(x, y, G.pitch, C2.slotRows * G.pitch),
    inset,
    rightSlots: rect(right(inset) + C2.columnGap, y, G.pitch, C2.slotRows * G.pitch),
  };
}

/** UixCharacterStatsDrawerLayout.ToggleRect: the toggle tab just outside the host's right edge, vertically centred (floored). */
export function statsDrawerToggleRect(hostWidth, hostHeight) {
  const S = CHARACTER_STATS_DRAWER;
  const fin0 = (v) => (Number.isFinite(v) ? Math.max(0, v) : 0);
  return rect(fin0(hostWidth), Math.floor((fin0(hostHeight) - S.toggleHeight) / 2), S.toggleWidth, S.toggleHeight);
}

/**
 * UixCharacterStatsDrawerLayout.Compute: { width, height, viewport, contentHeight, scrollable, scrollbar, rows: [{ kind, row, label, value }], toggle }
 * for kinds 'header' | 'bar' | 'value' | 'note' (row rects in content coordinates, i.e. relative to the viewport at scroll 0).
 */
export function statsDrawerLayout(windowHeight, kinds) {
  const S = CHARACTER_STATS_DRAWER;
  const G = SLOT_GRID_DIALOG;
  const p = S.padding;
  const height = Math.max(Number.isFinite(windowHeight) ? Math.max(0, windowHeight) : 0, 2 * p);
  const viewportHeight = height - 2 * p;
  const list = kinds ?? [];
  let contentHeight = 0;
  list.forEach((k, i) => { contentHeight += (k === 'header' ? S.headerHeight : S.rowHeight) + (k === 'header' && i > 0 ? S.sectionGap : 0); });
  const scrollable = contentHeight > viewportHeight;
  const fullWidth = S.width - 2 * p;
  const contentWidth = scrollable ? fullWidth - G.scrollbarWidth - G.scrollbarGap : fullWidth;
  let y = 0;
  const rows = list.map((kind, i) => {
    if (kind === 'header' && i > 0) y += S.sectionGap;
    const h = kind === 'header' ? S.headerHeight : S.rowHeight;
    const row = rect(0, y, contentWidth, h);
    let out;
    if (kind === 'bar') out = { kind, row, label: { ...row, w: S.barLabelWidth }, value: rect(S.barLabelWidth + S.columnGap, y + (h - S.barHeight) / 2, Math.max(0, contentWidth - S.barLabelWidth - S.columnGap), S.barHeight) };
    else if (kind === 'value') out = { kind, row, label: { ...row, w: S.valueLabelWidth }, value: rect(S.valueLabelWidth + S.columnGap, y, Math.max(0, contentWidth - S.valueLabelWidth - S.columnGap), h) };
    else out = { kind, row, label: row, value: rect(0, 0, 0, 0) };
    y += h;
    return out;
  });
  return {
    width: S.width,
    height,
    viewport: rect(p, p, contentWidth, viewportHeight),
    contentHeight,
    scrollable,
    scrollbar: scrollable ? rect(S.width - p - G.scrollbarWidth, p, G.scrollbarWidth, viewportHeight) : rect(0, 0, 0, 0),
    rows,
    toggle: statsDrawerToggleRect(S.width, height),
  };
}

/** UixDeathScreenLayout.Actions: 'respawn' (lives left or unlimited), 'deleteWorld' (no lives, single player), 'rageQuit'. */
export function deathScreenActions(livesLeft, singleplayer) {
  const actions = [];
  if (livesLeft !== 0) actions.push('respawn');
  if (livesLeft === 0 && singleplayer) actions.push('deleteWorld');
  actions.push('rageQuit');
  return actions;
}

/** UixDeathScreenLayout.Width / OffsetY. */
export const deathCardWidth = (availableWidth) => (Number.isFinite(availableWidth)
  ? clamp(availableWidth - 2 * DEATH_SCREEN.screenMargin, DEATH_SCREEN.minCardWidth, DEATH_SCREEN.cardWidth) : DEATH_SCREEN.cardWidth);

export const deathOffsetY = (availableHeight, cardHeight) => (Number.isFinite(availableHeight) && Number.isFinite(cardHeight)
  ? clamp((availableHeight - cardHeight) / 2 - DEATH_SCREEN.screenMargin, 0, DEATH_SCREEN.preferredOffsetY) : DEATH_SCREEN.preferredOffsetY);

/** UixDeathScreenLayout.Compute: { width, height, offsetY, title, countdown, buttons: [{ action, rect }] } (frame in render px). */
export function deathScreenLayout(actions, titleHeight, countdownHeight, buttonHeight, frameWidth, frameHeight, guiScale = 1) {
  const S = DEATH_SCREEN;
  const scale = Number.isFinite(guiScale) && guiScale > 0 ? guiScale : 1;
  const cleanH = (v) => (Number.isFinite(v) ? Math.max(0, v) : 0);
  const width = deathCardWidth(frameWidth / scale);
  const content = Math.max(0, width - 2 * S.padding);
  const title = rect(S.padding, S.padding, content, cleanH(titleHeight));
  const countdown = rect(S.padding, bottom(title) + S.titleGap, content, cleanH(countdownHeight));
  const buttons = [];
  let y = bottom(countdown) + S.buttonsGap;
  actions.forEach((action, i) => {
    if (i > 0) y += S.buttonGap;
    buttons.push({ action, rect: rect(S.padding, y, content, cleanH(buttonHeight)) });
    y += cleanH(buttonHeight);
  });
  const height = (actions.length > 0 ? y : bottom(countdown)) + S.padding;
  return { width, height, offsetY: deathOffsetY(frameHeight / scale, height), title, countdown, buttons };
}

// ---------- Settings window (UixSettingsWindowLayout) ----------

/** UixSettingsWindowLayout.Size: the window size for an unscaled screen, clamped to [min, default]. */
export function settingsWindowSize(screenWidth, screenHeight) {
  const S = SETTINGS_WINDOW;
  const w = Number.isFinite(screenWidth) ? screenWidth - 2 * S.screenMargin : S.defaultWidth;
  const h = Number.isFinite(screenHeight) ? screenHeight - 2 * S.screenMargin : S.defaultHeight;
  const clamp = (v, lo, hi) => Math.min(Math.max(v, lo), hi);
  return { w: Math.floor(clamp(w, S.minWidth, S.defaultWidth)), h: Math.floor(clamp(h, S.minHeight, S.defaultHeight)) };
}

/** UixSettingsWindowLayout.Compute: search, page list, Back (left column) and the content area (window coordinates). */
export function settingsWindowLayout(screenWidth, screenHeight) {
  const S = SETTINGS_WINDOW;
  const D = DIALOG_SHELL;
  const { w: width, h: height } = settingsWindowSize(screenWidth, screenHeight);
  const pad = D.padding;
  const top = D.contentTop;
  const bottom = height - pad;
  const search = rect(pad, top, S.navWidth, S.searchHeight);
  const back = rect(pad, bottom - S.backHeight, S.navWidth, S.backHeight);
  const navTop = search.y + search.h + S.navGap;
  const nav = rect(pad, navTop, S.navWidth, Math.max(0, back.y - S.navGap - navTop));
  const contentX = pad + S.navWidth + S.columnGap;
  const content = rect(contentX, top, Math.max(0, width - pad - contentX), Math.max(0, bottom - top));
  return { width, height, search, nav, back, content };
}

/** UixSettingsWindowLayout.Viewport: the rows' viewport below a restart banner (0 = none). */
export function settingsViewport(content, bannerHeight) {
  if (!(bannerHeight > 0)) return content;
  const offset = Math.min(content.h, bannerHeight + SETTINGS_WINDOW.bannerGap);
  return rect(content.x, content.y + offset, content.w, content.h - offset);
}

/** UixSettingsWindowLayout.TextWidth. */
export const settingsTextWidth = (rowWidth) => Math.max(0, rowWidth - SETTINGS_WINDOW.controlWidth - SETTINGS_WINDOW.labelGap);

/**
 * UixSettingsWindowLayout.LayoutRows: items are { header: true } or { text, control, controlWidth?, full? } (unscaled heights);
 * returns { items: [{ row, text, control }], height }.
 */
export function settingsRowLayout(items, width) {
  const S = SETTINGS_WINDOW;
  width = Number.isFinite(width) ? Math.max(0, width) : 0;
  const textWidth = settingsTextWidth(width);
  const placed = [];
  let y = 0;
  let previousWasRow = false;
  items.forEach((item, i) => {
    if (item.header) {
      if (i > 0) y += S.sectionGap;
      const header = rect(0, y, width, S.sectionHeaderHeight);
      placed.push({ row: header, text: header, control: rect(0, 0, 0, 0) });
      y += S.sectionHeaderHeight;
      previousWasRow = false;
      return;
    }
    if (previousWasRow) y += S.rowGap;
    const text = Math.max(0, item.text ?? 0);
    const control = item.full ? 0 : Math.max(0, item.control ?? 0);
    const inner = Math.max(text, control);
    const row = rect(0, y, width, inner + 2 * S.rowPaddingY);
    const textRect = rect(0, y + S.rowPaddingY + (inner - text) * 0.5, item.full ? width : textWidth, text);
    const cw = Math.min(S.controlWidth, Math.max(0, item.controlWidth > 0 ? item.controlWidth : S.controlWidth));
    const controlRect = item.full ? rect(0, 0, 0, 0) : rect(width - cw, y + S.rowPaddingY + (inner - control) * 0.5, cw, control);
    placed.push({ row, text: textRect, control: controlRect });
    y += row.h;
    previousWasRow = true;
  });
  return { items: placed, height: y };
}

// ---------- Text dialogs (UixTextDialogLayout) ----------

const tdSize = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
const tdClampInt = (v) => Math.min(Math.max(Number.isFinite(v) ? Math.trunc(v) : 0, 0), TEXT_DIALOG.maxBox);
const tdEmpty = () => rect(0, 0, 0, 0);

/** UixTextDialogLayout.TextInput: editor = maxWidth + 4 x maxHeight - 2 in a field (insets {l, t, r, b}); ink row; Cancel / font size / Save. */
export function textInputDialogLayout(maxWidth, maxHeight, insets, controlHeight, inkLineHeight) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const h = tdSize(controlHeight);
  const editorW = Math.max(1, tdClampInt(maxWidth) + T.editorExtraWidth);
  const editorH = Math.max(1, tdClampInt(maxHeight) - T.editorHeightTrim);
  const l = tdSize(insets.l);
  const t = tdSize(insets.t);
  const fieldW = editorW + l + tdSize(insets.r);
  const fieldH = editorH + t + tdSize(insets.b);
  const cw = Math.max(fieldW, T.textInputMinContentWidth);
  const field = rect(P + Math.floor((cw - fieldW) / 2), DIALOG_SHELL.contentTop, fieldW, fieldH);
  const editor = rect(field.x + l, field.y + t, editorW, editorH);
  let y = bottom(field);
  const ink = tdSize(inkLineHeight);
  let inkSwatch = tdEmpty();
  let inkText = tdEmpty();
  if (ink > 0) {
    y += T.inkGap;
    inkSwatch = rect(P, y + Math.floor((ink - T.inkSwatchSize) / 2), T.inkSwatchSize, T.inkSwatchSize);
    inkText = rect(P + T.inkSwatchSize + T.inkSwatchGap, y, cw - T.inkSwatchSize - T.inkSwatchGap, ink);
    y += ink;
  }
  y += T.buttonsGap;
  return {
    width: cw + 2 * P, height: y + h + P, field, editor, hasInk: ink > 0, inkSwatch, inkText,
    cancel: rect(P, y, T.textInputButtonWidth, h),
    fontSize: rect(P + Math.floor((cw - T.fontSizeWidth) / 2), y, T.fontSizeWidth, h),
    save: rect(P + cw - T.textInputButtonWidth, y, T.textInputButtonWidth, h),
  };
}

/** UixTextDialogLayout.SignPost: eight label + input rows, Cancel / Save. */
export function signPostLayout(labelWidth, inputHeight, buttonHeight) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const lw = Math.min(tdSize(labelWidth), T.signPostMaxLabelWidth);
  const ih = tdSize(inputHeight);
  const bh = tdSize(buttonHeight);
  const labels = [];
  const inputs = [];
  let y = DIALOG_SHELL.contentTop;
  for (let i = 0; i < 8; i++) {
    labels.push(rect(P, y, lw, ih));
    inputs.push(rect(P + lw + T.signPostLabelGap, y, T.signPostInputWidth, ih));
    y += ih + (i < 7 ? T.signPostRowGap : 0);
  }
  const cw = lw + T.signPostLabelGap + T.signPostInputWidth;
  y += T.signPostButtonsGap;
  return {
    width: cw + 2 * P, height: y + bh + P, labels, inputs,
    cancel: rect(P, y, T.signPostButtonWidth, bh), save: rect(P + cw - T.signPostButtonWidth, y, T.signPostButtonWidth, bh),
  };
}

/** UixTextDialogLayout.BookTextHeight: (maxLines (+2 for a paged read-only book)) x lineHeight + 1. */
export function bookTextHeight(lineHeight, maxLines, extraLines) {
  return (tdClampInt(maxLines) + (extraLines ? 2 : 0)) * tdSize(lineHeight) + 1;
}

function bookPageRow(y, cw, h, arrows) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const inner = T.bookNavButtonWidth + T.bookNavTextGap;
  return {
    previous: arrows ? rect(P, y, T.bookNavButtonWidth, h) : tdEmpty(),
    pageNumber: rect(P + inner, y, Math.max(0, cw - 2 * inner), h),
    next: arrows ? rect(P + cw - T.bookNavButtonWidth, y, T.bookNavButtonWidth, h) : tdEmpty(),
  };
}

/** UixTextDialogLayout.ReadonlyBook: page well + rich text, page row, Close / Transcribe. */
export function readonlyBookLayout(lineHeight, maxLines, paged, transcribe, buttonHeight) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const h = tdSize(buttonHeight);
  const textH = bookTextHeight(lineHeight, maxLines, paged);
  const cw = T.bookPageWidth + 2 * T.bookPagePaddingX;
  const page = rect(P, DIALOG_SHELL.contentTop, cw, textH + 2 * T.bookPagePaddingY);
  const text = rect(page.x + T.bookPagePaddingX, page.y + T.bookPagePaddingY, T.bookPageWidth, textH);
  let y = bottom(page) + T.bookNavGap;
  const row = bookPageRow(y, cw, h, paged);
  y += h + T.buttonsGap;
  return {
    width: cw + 2 * P, height: y + h + P, page, text, ...row,
    close: rect(P, y, T.bookButtonWidth, h),
    action: transcribe ? rect(P + cw - T.bookWideButtonWidth, y, T.bookWideButtonWidth, h) : tdEmpty(),
  };
}

/** UixTextDialogLayout.EditableBook: title input, text field around the 400-wide editor, page row, Cancel / Sign / Save. */
export function editableBookLayout(lineHeight, maxLines, insets, inputHeight, buttonHeight) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const h = tdSize(buttonHeight);
  const textH = bookTextHeight(lineHeight, maxLines, false);
  const l = tdSize(insets.l);
  const t = tdSize(insets.t);
  const cw = T.bookPageWidth + l + tdSize(insets.r);
  const title = rect(P, DIALOG_SHELL.contentTop, cw, tdSize(inputHeight));
  const page = rect(P, bottom(title) + T.bookTitleGap, cw, textH + t + tdSize(insets.b));
  const text = rect(page.x + l, page.y + t, T.bookPageWidth, textH);
  let y = bottom(page) + T.bookNavGap;
  const row = bookPageRow(y, cw, h, true);
  y += h + T.buttonsGap;
  return {
    width: cw + 2 * P, height: y + h + P, title, page, text, ...row,
    close: rect(P, y, T.bookButtonWidth, h),
    sign: rect(P + Math.floor((cw - T.bookButtonWidth) / 2), y, T.bookButtonWidth, h),
    action: rect(P + cw - T.bookWideButtonWidth, y, T.bookWideButtonWidth, h),
  };
}

/** UixTextDialogLayout.JournalList: a well around the scroll viewport (list + UixScrollView.Gutter). */
export function journalListLayout(gutter) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const inset = DIALOG_SHELL.insetPadding;
  const viewport = rect(P + inset, DIALOG_SHELL.contentTop + inset, T.journalListWidth + gutter, T.journalListHeight);
  const panel = rect(P, DIALOG_SHELL.contentTop, viewport.w + 2 * inset, viewport.h + 2 * inset);
  return { width: panel.w + 2 * P, height: bottom(panel) + P, panel, viewport, listWidth: T.journalListWidth };
}

/** UixTextDialogLayout.JournalReader: page 630 x 450, Previous Page / page number / Next Page; offset right of the list. */
export function journalReaderLayout(buttonHeight, listWidth) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const h = tdSize(buttonHeight);
  const page = rect(P, DIALOG_SHELL.contentTop, T.journalPageWidth, T.journalPageHeight);
  const y = bottom(page) + T.journalNavGap;
  const inner = T.journalNavButtonWidth + T.journalNavTextGap;
  return {
    width: T.journalPageWidth + 2 * P, height: y + h + P, offsetX: T.journalListOffsetX + tdSize(listWidth) + T.journalWindowGap, page,
    previous: rect(P, y, T.journalNavButtonWidth, h),
    pageNumber: rect(P + inner, y, T.journalPageWidth - 2 * inner, h),
    next: rect(P + T.journalPageWidth - T.journalNavButtonWidth, y, T.journalNavButtonWidth, h),
  };
}

/** UixTextDialogLayout.Confirm: the question (500 wide) and Cancel / Confirm. */
export function confirmLayout(textHeight, buttonHeight) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const h = tdSize(buttonHeight);
  const text = rect(P, DIALOG_SHELL.contentTop, T.confirmTextWidth, tdSize(textHeight));
  const y = bottom(text) + T.confirmButtonsGap;
  return {
    width: T.confirmTextWidth + 2 * P, height: y + h + P, text,
    cancel: rect(P, y, T.confirmButtonWidth, h), confirm: rect(P + T.confirmTextWidth - T.confirmButtonWidth, y, T.confirmButtonWidth, h),
  };
}

// ---------- Survival handbook (UixHandbookLayout / UixFlatListLayout; batch 6a) ----------

/** UixHandbookLayout (batch 6a survival handbook: overview and detail page in one frame, category tabs inside). */
export const HANDBOOK = {
  navWidth: 180,
  navGap: 12,
  listWidth: 500,
  defaultListHeight: 500,
  maxListHeight: 4096,
  searchWidth: 300,
  searchGap: 8,
  resultGap: 12,
  scrollbarGap: 4,
  scrollbarWidth: 14,
  buttonRowGap: 10,
  backWidth: 110,
  closeHandbookWidth: 150,
  overviewWidth: 130,
  closeWidth: 110,
  minNavTabHeight: 24,
};

/** UixFlatListLayout (vanilla GuiElementFlatList row geometry: 40 px rows, 5 px spacing, hover band 8 px above the row y). */
export const FLAT_LIST = {
  rowTopOffset: 5,
  cullMargin: 50,
  cellHeight: 40,
  cellSpacing: 5,
  yPad: 8,
};

/** UixFlatListStyles (hovered row: raised surface 75 %, border 60 %, inset 2 px). */
export const FLAT_LIST_STYLE = {
  hoverFillAlpha: 0.75,
  hoverBorderAlpha: 0.6,
  highlightInsetX: 2,
};

/** UixHandbookLayout.Compute: nav column + Pause switch left, search / list well (overview) or page well (detail), button row. */
export function handbookLayout(controlHeight, listHeight) {
  const H = HANDBOOK;
  const P = DIALOG_SHELL.padding;
  const top = DIALOG_SHELL.contentTop;
  const ip = DIALOG_SHELL.insetPadding;
  const ch = tdSize(controlHeight);
  const lh = Math.min(tdSize(listHeight), H.maxListHeight);
  const mainX = P + H.navWidth + H.navGap;
  const wellW = H.listWidth + 2 * ip;
  const mainW = wellW + H.scrollbarGap + H.scrollbarWidth;
  const wellH = lh + 2 * ip;
  const mainH = ch + H.searchGap + wellH;
  const wellY = top + ch + H.searchGap;
  const by = top + mainH + H.buttonRowGap;
  const scrollX = mainX + wellW + H.scrollbarGap;
  const right = mainX + mainW;
  return {
    width: right + P, height: by + ch + P,
    nav: rect(P, top, H.navWidth, mainH), pause: rect(P, by, H.navWidth, ch),
    search: rect(mainX, top, H.searchWidth, ch), resultCount: rect(mainX + H.searchWidth + H.resultGap, top, mainW - H.searchWidth - H.resultGap, ch),
    listWell: rect(mainX, wellY, wellW, wellH), list: rect(mainX + ip, wellY + ip, H.listWidth, lh), listScrollbar: rect(scrollX, wellY, H.scrollbarWidth, wellH),
    back: rect(mainX, by, H.backWidth, ch), closeHandbook: rect(right - H.closeHandbookWidth, by, H.closeHandbookWidth, ch),
    pageWell: rect(mainX, top, wellW, mainH), page: rect(mainX + ip, top + ip, H.listWidth, Math.max(0, mainH - 2 * ip)),
    pageScrollbar: rect(scrollX, top, H.scrollbarWidth, mainH),
    overview: rect(mainX + (mainW - H.overviewWidth) / 2, by, H.overviewWidth, ch), close: rect(right - H.closeWidth, by, H.closeWidth, ch),
  };
}

/** UixHandbookLayout.NavTabHeight: the theme's tab height unless the tabs do not fit the column (never below minNavTabHeight). */
export function handbookNavTabHeight(count, groupGaps, available, themeTabHeight, tabGap) {
  const theme = tdSize(themeTabHeight);
  if (count <= 0) return theme;
  const fit = Math.floor((tdSize(available) - tdSize(groupGaps) - tdSize(tabGap) * (count - 1)) / count);
  return Math.min(theme, Math.max(fit, HANDBOOK.minNavTabHeight));
}

/** UixFlatListLayout: render-pixel y of visible row n (vanilla 5 + list y + inside y + n * (cell + spacing)) at GUI scale 1, inside y = 3 + padding 5. */
export function flatListRowY(n, scroll = 0) {
  const F = FLAT_LIST;
  return F.rowTopOffset + (3 - scroll) + F.cellSpacing + n * (F.cellHeight + F.cellSpacing);
}

// ---------- Character creation / barber (UixCharacterCreationLayout / UixVtmlColors; batch 6b) ----------

/** UixCharacterCreationLayout (batch 6b: character creation window with the tabs inside, compact barber). */
export const CHARACTER_CREATION = {
  columnWidth: 220,
  columnGap: 16,
  previewWidth: 265,
  classPreviewWidth: 190,
  paneGap: 10,
  minPaneHeight: 512,
  labelGap: 2,
  swatchCell: 20,
  swatchGap: 4,
  swatchPadding: 4,
  swatchRowGap: 8,
  pickerRowGap: 10,
  pickerArrowGap: 4,
  buttonRowGap: 12,
  toggleWidth: 150,
  toggleHeight: 32,
  toggleGap: 8,
  randomizeWidth: 120,
  lastSelectionWidth: 140,
  buttonGap: 8,
  confirmWidth: 140,
  cancelWidth: 110,
  classNameWidth: 200,
  arrowGap: 8,
  counterGap: 12,
  descriptionGap: 16,
  barberMinBodyHeight: 400,
  costGap: 16,
  noteGap: 2,
};

/** UixVtmlColors (VTML #84ff84 -> success, #ff8484 -> danger, #99c9f9 -> text mixed towards the focus ring). */
export const VTML_COLORS = {
  flavourFocusMix: 0.65,
  matchTolerance: 2,
};

/** UixCharacterCreationLayout.SwatchHeight: swatch grid height in a part column (ring room excluded). */
export function ccSwatchHeight(count) {
  const C2 = CHARACTER_CREATION;
  const cols = Math.max(1, Math.floor((C2.columnWidth + C2.swatchGap) / (C2.swatchCell + C2.swatchGap)));
  const rows = count <= 0 ? 0 : Math.ceil(count / cols);
  return rows <= 0 ? 0 : rows * C2.swatchCell + (rows - 1) * C2.swatchGap;
}

/** UixCharacterCreationLayout.PartHeight / RowGap. part = { swatches: bool, count: number, colBreak: bool }. */
const ccPartHeight = (part, ch, lh) => lh + CHARACTER_CREATION.labelGap
  + (part.swatches ? 2 * CHARACTER_CREATION.swatchPadding + ccSwatchHeight(part.count) : ch);
const ccRowGap = (part) => (part.swatches ? CHARACTER_CREATION.swatchRowGap : CHARACTER_CREATION.pickerRowGap);

function ccStack(parts, columns, columnX, top, ch, lh) {
  const C2 = CHARACTER_CREATION;
  const next = new Map();
  let tallest = 0;
  const slots = parts.map((part, i) => {
    const c = columns[i];
    const y = next.has(c) ? next.get(c) : top;
    const x = columnX(c);
    const label = rect(x, y, C2.columnWidth, lh);
    const controlY = y + lh + C2.labelGap;
    const control = part.swatches
      ? rect(x, controlY + C2.swatchPadding, C2.columnWidth, ccSwatchHeight(part.count))
      : rect(x, controlY, C2.columnWidth, ch);
    const bottom = y + ccPartHeight(part, ch, lh);
    tallest = Math.max(tallest, bottom - top);
    next.set(c, bottom + ccRowGap(part));
    return { column: c, label, control };
  });
  return { slots, tallest };
}

/** UixCharacterCreationLayout.Create: part columns around the 265 preview, Show dressed, button row; class tab in the same pane. */
export function characterCreationLayout(parts, controlHeight, labelHeight, tabStripHeight) {
  const C2 = CHARACTER_CREATION;
  const P = DIALOG_SHELL.padding;
  const top = DIALOG_SHELL.contentTop;
  const ch = tdSize(controlHeight);
  const tabs = tdSize(tabStripHeight);
  const paneTop = tabs > 0 ? top + tabs + C2.paneGap : top;
  const previewX = P + C2.columnWidth + C2.columnGap;
  const right1 = previewX + C2.previewWidth + C2.columnGap;
  let column = 0;
  const columns = parts.map((p) => { const c = column; if (p.colBreak) column++; return c; });
  const used = Math.max(1, ...columns.map((c) => c + 1));
  const columnX = (c) => (c === 0 ? P : right1 + (c - 1) * (C2.columnWidth + C2.columnGap));
  const { slots, tallest } = ccStack(parts, columns, columnX, paneTop, ch, tdSize(labelHeight));
  const contentWidth = C2.columnWidth + C2.columnGap + C2.previewWidth + Math.max(1, used - 1) * (C2.columnGap + C2.columnWidth);
  const right = P + contentWidth;
  const paneHeight = Math.max(C2.minPaneHeight, tallest + C2.buttonRowGap + ch);
  const by = paneTop + paneHeight - ch;
  const preview = rect(previewX, paneTop, C2.previewWidth, Math.max(0, paneHeight - ch - C2.buttonRowGap - C2.toggleHeight - C2.toggleGap));
  const classX = P + C2.classPreviewWidth + C2.columnGap;
  const nameX = classX + ch + C2.arrowGap;
  const nextX = nameX + C2.classNameWidth + C2.arrowGap;
  const counterX = nextX + ch + C2.counterGap;
  const descY = paneTop + ch + C2.descriptionGap;
  return {
    width: right + P, height: paneTop + paneHeight + P, tabs: rect(P, top, contentWidth, tabs), paneTop, paneHeight,
    preview, showDressed: rect(previewX + (C2.previewWidth - C2.toggleWidth) / 2, preview.y + preview.h + C2.toggleGap, C2.toggleWidth, C2.toggleHeight),
    randomize: rect(P, by, C2.randomizeWidth, ch), lastSelection: rect(P + C2.randomizeWidth + C2.buttonGap, by, C2.lastSelectionWidth, ch),
    confirmSkin: rect(right - C2.confirmWidth, by, C2.confirmWidth, ch), parts: slots,
    classPreview: rect(P, paneTop, C2.classPreviewWidth, Math.max(0, paneHeight - ch - C2.buttonRowGap)),
    classPrev: rect(classX, paneTop, ch, ch), className: rect(nameX, paneTop, C2.classNameWidth, ch), classNext: rect(nextX, paneTop, ch, ch),
    classCounter: rect(counterX, paneTop, Math.max(0, right - counterX), ch),
    classDescription: rect(classX, descY, Math.max(0, right - classX), Math.max(0, by - C2.buttonRowGap - descY)),
    confirmClass: rect(right - C2.confirmWidth, by, C2.confirmWidth, ch),
  };
}

/** UixCharacterCreationLayout.Barber: one part column (column breaks ignored), cost line + note, the preview, Cancel / Confirm. */
export function barberLayout(parts, controlHeight, labelHeight, noteHeight) {
  const C2 = CHARACTER_CREATION;
  const P = DIALOG_SHELL.padding;
  const top = DIALOG_SHELL.contentTop;
  const ch = tdSize(controlHeight);
  const lh = tdSize(labelHeight);
  const { slots, tallest } = ccStack(parts, parts.map(() => 0), () => P, top, ch, lh);
  const cost = rect(P, top + tallest + (parts.length > 0 ? C2.costGap : 0), C2.columnWidth, lh);
  const note = rect(P, cost.y + cost.h + C2.noteGap, C2.columnWidth, tdSize(noteHeight));
  const body = Math.max(C2.barberMinBodyHeight, note.y + note.h - top + C2.buttonRowGap);
  const by = top + body;
  const previewX = P + C2.columnWidth + C2.columnGap;
  const right = previewX + C2.previewWidth;
  const preview = rect(previewX, top, C2.previewWidth, Math.max(0, body - C2.buttonRowGap - C2.toggleHeight - C2.toggleGap));
  return {
    width: right + P, height: by + ch + P, parts: slots, costLine: cost, costNote: note, preview,
    showDressed: rect(previewX + (C2.previewWidth - C2.toggleWidth) / 2, preview.y + preview.h + C2.toggleGap, C2.toggleWidth, C2.toggleHeight),
    cancel: rect(P, by, C2.cancelWidth, ch), confirm: rect(right - C2.confirmWidth, by, C2.confirmWidth, ch),
  };
}

/** UixCharacterCreationLayout.PickerParts: previous button, select, next button of an arrow picker row. */
export function ccPickerParts(control, controlHeight) {
  const g = CHARACTER_CREATION.pickerArrowGap;
  const ch = Math.min(tdSize(controlHeight), Math.max(0, (control.w - 2 * g) / 2));
  return {
    prev: rect(control.x, control.y, ch, ch),
    select: rect(control.x + ch + g, control.y, Math.max(0, control.w - 2 * (ch + g)), ch),
    next: rect(control.x + control.w - ch, control.y, ch, ch),
  };
}

/** UixCharacterCreationLayout.Step: the arrow picker's next index (wraps; none selected -> first / last; empty -> -1). */
export function ccStep(index, delta, count) {
  if (count <= 0) return -1;
  if (index < 0 || index >= count) return delta >= 0 ? 0 : count - 1;
  const next = (index + delta) % count;
  return next < 0 ? next + count : next;
}

// ---------- NPC dialogue (UixNpcDialogueLayout; batch 6c) ----------

/** UixNpcDialogueLayout (GuiDialogueDialog: portrait column, transcript well, numbered answer buttons). */
export const NPC_DIALOGUE = {
  portraitWidth: 160,
  portraitHeight: 200,
  columnGap: 12,
  transcriptWidth: 600,
  scrollbarGap: 4,
  scrollbarWidth: 14,
  textPaddingX: 10,
  textPaddingY: 8,
  nameGap: 8,
  professionGap: 2,
  answersGap: 10,
  answerGap: 4,
  answerHeightReduction: 4,
  answerPaddingX: 8,
  answerPaddingY: 5,
  keyCapWidth: 24,
  keyCapHeight: 22,
  keyCapGap: 8,
  bodyHeight: 536,
  minTranscriptHeight: 120,
  maxNumberedAnswers: 8,
  portraitVisibleFraction: 0.6,
  portraitTopMargin: 0.06,
  defaultEntityHeight: 1.85,
};

/** UixNpcDialogueLayout.AnswerWidth / AnswerTextWidth. */
export const npcAnswerWidth = () => NPC_DIALOGUE.transcriptWidth + NPC_DIALOGUE.scrollbarGap + NPC_DIALOGUE.scrollbarWidth;
export const npcAnswerTextWidth = () => npcAnswerWidth() - 2 * NPC_DIALOGUE.answerPaddingX - NPC_DIALOGUE.keyCapWidth - NPC_DIALOGUE.keyCapGap;

/** UixNpcDialogueLayout.AnswerHeight. */
export function npcAnswerHeight(textHeight, controlHeight) {
  const N = NPC_DIALOGUE;
  return Math.max(tdSize(controlHeight) - N.answerHeightReduction, 2 * N.answerPaddingY + Math.max(N.keyCapHeight, tdSize(textHeight)));
}

/** UixNpcDialogueLayout.Compute: the window for these answer text heights, control height and name / profession lines. */
export function npcDialogueLayout(answerTextHeights, controlHeight, nameHeight, professionHeight) {
  const N = NPC_DIALOGUE;
  const P = DIALOG_SHELL.padding;
  const top = DIALOG_SHELL.contentTop;
  const ch = tdSize(controlHeight);
  const nh = tdSize(nameHeight);
  const ph = tdSize(professionHeight);
  const portrait = rect(P, top, N.portraitWidth, N.portraitHeight);
  const name = nh > 0 ? rect(P, bottom(portrait) + N.nameGap, N.portraitWidth, nh) : rect(P, bottom(portrait), 0, 0);
  const profTop = nh > 0 ? bottom(name) + N.professionGap : bottom(portrait) + N.nameGap;
  const profession = rect(P, profTop, ph > 0 ? N.portraitWidth : 0, ph);
  const columnNeeds = Math.max(bottom(name), bottom(profession)) - top + N.answersGap + ch;
  const heights = answerTextHeights.map((h) => npcAnswerHeight(h, ch));
  const answersTotal = heights.reduce((a, h, i) => a + h + (i > 0 ? N.answerGap : 0), 0);
  const answersBlock = heights.length > 0 ? N.answersGap + answersTotal : 0;
  const body = Math.max(N.bodyHeight, Math.max(N.minTranscriptHeight + answersBlock, columnNeeds));
  const th = body - answersBlock;
  const x = P + N.portraitWidth + N.columnGap;
  const transcript = rect(x, top, N.transcriptWidth, th);
  const answers = [];
  let y = bottom(transcript) + N.answersGap;
  for (const h of heights) {
    answers.push(rect(x, y, npcAnswerWidth(), h));
    y += h + N.answerGap;
  }
  return {
    width: x + npcAnswerWidth() + P, height: top + body + P, portrait, name, profession, transcript,
    text: rect(x + N.textPaddingX, top + N.textPaddingY, N.transcriptWidth - 2 * N.textPaddingX, Math.max(0, th - 2 * N.textPaddingY)),
    scrollbar: rect(x + N.transcriptWidth + N.scrollbarGap, top, N.scrollbarWidth, th),
    answers, goodbye: rect(P, top + body - ch, N.portraitWidth, ch),
  };
}

/** UixNpcDialogueLayout.AnswerParts: key cap (top left) and text box of an answer button. */
export function npcAnswerParts(answer, lineHeight) {
  const N = NPC_DIALOGUE;
  const lh = tdSize(lineHeight);
  const cap = rect(answer.x + N.answerPaddingX, answer.y + N.answerPaddingY, N.keyCapWidth, N.keyCapHeight);
  const textX = cap.x + cap.w + N.keyCapGap;
  const textY = cap.y + (N.keyCapHeight - lh) / 2;
  return { keyCap: cap, text: rect(textX, textY, Math.max(0, answer.x + answer.w - N.answerPaddingX - textX), Math.max(0, answer.y + answer.h - N.answerPaddingY - textY)) };
}

// ---------- Minor system dialogs (UixSystemDialogLayout; batch 6c) ----------

/** UixSystemDialogLayout (first launch info, story generation failed, confirm remapping, log viewer, host not responding). */
export const SYSTEM_DIALOGS = {
  firstLaunchTextWidth: 400,
  storyTextWidth: 600,
  storyTextHeight: 500,
  remapTextWidth: 500,
  switchSize: 25,
  switchLabelGap: 10,
  logTextWidth: 900,
  logTextHeight: 300,
  headingGap: 6,
  sectionGap: 10,
  footerGap: 16,
  buttonGap: 8,
  minButtonWidth: 100,
  textInsetX: 4,
  scrollbarGap: 4,
  scrollbarWidth: 14,
  disconnectedWidth: 380,
  signalColumnWidth: 40,
  signalSize: 25,
  signalCounterGap: 4,
  signalBarCount: 4,
  signalLitBars: 1,
  signalGrid: 25,
  signalBarWidth: 4,
  signalBarStep: 6,
  signalBarBase: 6,
  signalBarRise: 5,
};

/** UixSystemDialogLayout.ButtonWidth: measured auto width, at least minButtonWidth, whole pixels. */
export const systemButtonWidth = (measured) => Math.max(SYSTEM_DIALOGS.minButtonWidth, Number.isFinite(measured) ? Math.ceil(measured) : 0);

/** UixSystemDialogLayout.FirstLaunch (no title bar). */
export function firstLaunchLayout(textHeight, controlHeight, neverWidth, closeWidth) {
  const S = SYSTEM_DIALOGS;
  const P = DIALOG_SHELL.padding;
  const ch = tdSize(controlHeight);
  const nw = tdSize(neverWidth);
  const cw = tdSize(closeWidth);
  const content = Math.max(S.firstLaunchTextWidth, nw + S.buttonGap + cw);
  const text = rect(P, P, content, tdSize(textHeight));
  const y = bottom(text) + S.sectionGap;
  return { width: content + 2 * P, height: y + ch + P, text, never: rect(P, y, nw, ch), close: rect(P + content - cw, y, cw, ch) };
}

/** UixSystemDialogLayout.StoryGenFailed. */
export function storyGenFailedLayout() {
  const S = SYSTEM_DIALOGS;
  const P = DIALOG_SHELL.padding;
  const ip = DIALOG_SHELL.insetPadding;
  const well = rect(P, DIALOG_SHELL.contentTop, S.storyTextWidth + 2 * ip, S.storyTextHeight + 2 * ip);
  const text = rect(well.x + ip + S.textInsetX, well.y + ip, S.storyTextWidth - 2 * S.textInsetX, S.storyTextHeight);
  const scrollbar = rect(well.x + well.w + S.scrollbarGap, DIALOG_SHELL.contentTop, S.scrollbarWidth, well.h);
  return { width: scrollbar.x + scrollbar.w + P, height: bottom(well) + P, well, text, scrollbar };
}

/** UixSystemDialogLayout.ConfirmRemapping. */
export function confirmRemappingLayout(textHeight, labelHeight, controlHeight, remindWidth, ignoreWidth, applyWidth) {
  const S = SYSTEM_DIALOGS;
  const P = DIALOG_SHELL.padding;
  const ch = tdSize(controlHeight);
  const [rw, iw, aw] = [remindWidth, ignoreWidth, applyWidth].map(tdSize);
  const content = Math.max(S.remapTextWidth, rw + S.buttonGap + iw + S.buttonGap + aw);
  const text = rect(P, DIALOG_SHELL.contentTop, content, tdSize(textHeight));
  const rowY = bottom(text) + S.sectionGap;
  const lh = tdSize(labelHeight);
  const row = Math.max(S.switchSize, lh);
  const sw = rect(P, rowY + (row - S.switchSize) / 2, S.switchSize, S.switchSize);
  const labelX = sw.x + sw.w + S.switchLabelGap;
  const y = rowY + row + S.footerGap;
  const apply = rect(P + content - aw, y, aw, ch);
  return {
    width: content + 2 * P, height: y + ch + P, text, switch: sw, switchLabel: rect(labelX, rowY + (row - lh) / 2, P + content - labelX, lh),
    remind: rect(P, y, rw, ch), ignore: rect(apply.x - S.buttonGap - iw, y, iw, ch), apply,
  };
}

/** UixSystemDialogLayout.LogViewer. */
export function logViewerLayout(headingHeight, controlHeight, closeWidth) {
  const S = SYSTEM_DIALOGS;
  const P = DIALOG_SHELL.padding;
  const ip = DIALOG_SHELL.insetPadding;
  const ch = tdSize(controlHeight);
  const cw = tdSize(closeWidth);
  const heading = rect(P, DIALOG_SHELL.contentTop, S.logTextWidth + 2 * ip, tdSize(headingHeight));
  const well = rect(P, bottom(heading) + S.headingGap, S.logTextWidth + 2 * ip, S.logTextHeight);
  const text = rect(well.x + ip + S.textInsetX, well.y + ip, S.logTextWidth - 2 * S.textInsetX, S.logTextHeight - 2 * ip);
  const scrollbar = rect(well.x + well.w + S.scrollbarGap, well.y, S.scrollbarWidth, well.h);
  const y = bottom(well) + S.footerGap;
  return { width: scrollbar.x + scrollbar.w + P, height: y + ch + P, heading, well, text, scrollbar, close: rect(scrollbar.x + scrollbar.w - cw, y, cw, ch) };
}

/** UixSystemDialogLayout.DisconnectedTextWidth. */
export const disconnectedTextWidth = () => SYSTEM_DIALOGS.disconnectedWidth - 2 * DIALOG_SHELL.padding - SYSTEM_DIALOGS.signalColumnWidth - SYSTEM_DIALOGS.sectionGap;

/** UixSystemDialogLayout.Disconnected (no title bar). */
export function disconnectedLayout(textHeight, lineHeight) {
  const S = SYSTEM_DIALOGS;
  const P = DIALOG_SHELL.padding;
  const column = S.disconnectedWidth - P - S.signalColumnWidth;
  const text = rect(P, P, disconnectedTextWidth(), tdSize(textHeight));
  const signal = rect(column + (S.signalColumnWidth - S.signalSize) / 2, P, S.signalSize, S.signalSize);
  const counter = rect(column, bottom(signal) + S.signalCounterGap, S.signalColumnWidth, tdSize(lineHeight));
  return { width: S.disconnectedWidth, height: Math.max(bottom(text), bottom(counter)) + P, text, signal, counter };
}

/** UixSystemDialogLayout.SignalBars: the glyph's rising bars inside box. */
export function signalBars(box) {
  const S = SYSTEM_DIALOGS;
  const s = tdSize(box.w) / S.signalGrid;
  return Array.from({ length: S.signalBarCount }, (_, i) => {
    const h = S.signalBarBase + i * S.signalBarRise;
    return rect(box.x + (1 + i * S.signalBarStep) * s, box.y + (S.signalGrid - 1 - h) * s, S.signalBarWidth * s, h * s);
  });
}
