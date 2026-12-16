// Core control metrics (PG-03): flat mirrors of the public numeric consts of the BetterUIX.Controls metric classes, so a C# change
// shows up as a failing sync row instead of silent drift between the game and controls.css.
//
// SYNC: each flat `export const` block mirrors one C# class (keys = the C# names in camelCase); a sync test compares them like
// js/interfaces.js (and fails on an exported block without a row):
//   BUTTON_METRICS     <- UixButtonStyles      (size ramp in spacing steps, icon / font ratio; controls.css .uix-btn--{sm,md,lg})
//   MENU_METRICS       <- UixMenuMetrics       (menus, popovers, multi-select chips; .uix-menu, .uix-select, .uix-multi)
//   NAVIGATION_METRICS <- UixNavigationStyles  (tabs indicator, segmented track, count pills, steps; .uix-tabs, .uix-steps)
//   FEEDBACK_METRICS   <- UixFeedbackStyles    (badges, chips, alerts, progress, skeleton, tooltip, toast; .uix-badge ... .uix-toast)
//   DATA_METRICS       <- UixDataMetrics       (lists, tables, colour / icon pickers, swatches; .uix-list, .uix-table, .uix-picker)
//   FORM_METRICS       <- UixFormMetrics       (checkbox, radio, slider, field icons; the switch values are interfaces.js FORM_SWITCH)
//   ALERT_LAYOUT       <- UixAlertLayout       (alert padding, columns, close button; .uix-alert)
//   TOAST_METRICS      <- UixToastMetrics      (toast padding, close, stack; .uix-toast)
//   MODAL_LAYOUT       <- UixModalLayout       (modal width, title bar, body, footer; .uix-modal)
//   TOOLTIP_PRESENTER  <- UixTooltipPresenter  (tooltip depth, padding, key gap; .uix-tooltip)
//   TAB_OVERFLOW       <- UixTabOverflow       (horizontal tab strip overflow arrows: class tabs.scroll; .uix-tabs--overflow)
// controls.css still writes these values as tokens / px (the shipped C# wins on disagreement, playground/README.md); a view that
// computes control geometry in JS reads it from here.
// Functions: rowGrow / rowFit / rowTotal / rowPlace = UixRowFit.Grow / .Fit / .Total / .Row (a button / tab row sized from labels
// measured at the drawn font: a design width is a minimum; a row that does not fit gives back spare room first, the labels' own width
// only as a last resort; rowPlace also places a dialog row: left group, centred middle, right group).

export const BUTTON_METRICS = {
  smHeightStep: 7,
  smPaddingStep: 3,
  mdHeightStep: 9,
  mdPaddingStep: 4,
  lgHeightStep: 11,
  lgPaddingStep: 6,
  iconFontRatio: 0.95,
};

export const MENU_METRICS = {
  border: 1,
  rowGap: 1,
  iconSize: 16,
  minWidth: 180,
  maxWidth: 340,
  popupMaxHeight: 280,
  scrollbarWidth: 4,
  scrollbarInset: 2,
  staticWidth: 260,
  chipHeight: 22,
  chipPaddingLeft: 8,
  chipPaddingRight: 4,
  chipGap: 4,
  chipRemoveSize: 16,
  chipRemoveIconSize: 12,
  chipRemoveStroke: 2.5,
  multiPaddingLeft: 4,
  multiPaddingRight: 8,
};

export const NAVIGATION_METRICS = {
  indicatorThickness: 2,
  trackPadding: 3,
  trackBorder: 1,
  trackInset: 4,
  countMinWidth: 20,
  countPaddingX: 6,
  countHeight: 18,
  iconSize: 16,
  stepDotSize: 30,
  stepDotBorder: 2,
  stepHalo: 4,
  stepConnector: 2,
  stepConnectorInset: 22,
  stepSubPull: 6,
  headingBottomInset: 4,
};

export const FEEDBACK_METRICS = {
  badgeHeight: 22,
  countBadgeHeight: 18,
  countBadgePaddingX: 6,
  countBadgeMinWidth: 20,
  badgeIconSize: 12,
  badgeDotSize: 6,
  badgeGap: 4,
  countBadgeOffset: 7,
  countBadgeRing: 2,
  chipIconSize: 14,
  chipRemoveSize: 18,
  chipRemoveSizeSm: 16,
  chipGap: 4,
  chipSmPaddingLeft: 8,
  chipSmPaddingRight: 4,
  alertIconSize: 18,
  calloutAccentWidth: 3,
  progressHeight: 8,
  progressHeightLg: 12,
  skeletonHeight: 14,
  tooltipMaxWidth: 260,
  tooltipOffset: 8,
  toastWidth: 340,
  toastIconSize: 18,
  toastTimerHeight: 2,
};

export const DATA_METRICS = {
  border: 1,
  avatarSize: 36,
  avatarIconSize: 18,
  selectedBarWidth: 3,
  controlColumnMin: 180,
  controlColumnMax: 240,
  labelColumnMin: 200,
  headerHeight: 36,
  sortIconSize: 14,
  sortIconGap: 4,
  progressCellHeight: 6,
  progressCellMinWidth: 90,
  pickerWidth: 260,
  pickerAreaHeight: 160,
  pickerBarHeight: 14,
  pickerHandleSize: 16,
  pickerHandleBorder: 2,
  pickerHandleRing: 1,
  pickerPreviewSize: 36,
  pickerRowGap: 8,
  swatchSize: 22,
  swatchGap: 6,
  swatchHoverScale: 1.12,
  swatchPressedGap: 1,
  swatchPressedWidth: 2,
  checkerCell: 5,
  iconCellMin: 44,
  iconSize: 20,
  iconPickerMaxWidth: 420,
  selectedIconSize: 18,
};

/** UixFormMetrics without the switch (switchWidth / switchHeight / switchThumbSize / switchThumbInset / switchTravel: interfaces.js FORM_SWITCH). */
export const FORM_METRICS = {
  checkSize: 18,
  checkIconSize: 14,
  radioDotInset: 3,
  sliderHeight: 20,
  sliderTrackHeight: 6,
  sliderThumbSize: 18,
  sliderThumbBorder: 2,
  sliderHaloWidth: 5,
  sliderDragScale: 1.08,
  sliderTooltipGap: 8,
  sliderTooltipSlide: 4,
  sliderTooltipPaddingY: 2,
  fieldIconSize: 16,
  actionIconSize: 14,
};

export const ALERT_LAYOUT = {
  paddingY: 12,
  paddingX: 16,
  columnGap: 12,
  rowGap: 2,
  actionsGap: 8,
  closeSize: 28,
  closeOffsetTop: 4,
  closeOffsetRight: 8,
  iconOffsetY: 3,
};

export const TOAST_METRICS = {
  paddingY: 12,
  paddingLeft: 16,
  paddingRight: 12,
  columnGap: 12,
  rowGap: 2,
  closeSize: 28,
  closeOffset: 4,
  stackGap: 8,
  screenMargin: 20,
  iconOffsetY: 2,
};

export const MODAL_LAYOUT = {
  smallWidth: 360,
  defaultWidth: 480,
  largeWidth: 640,
  titlePaddingY: 12,
  titlePaddingLeft: 20,
  titlePaddingRight: 12,
  titleGap: 8,
  iconSize: 18,
  closeSize: 28,
  bodyPadding: 20,
  footerGap: 8,
  screenMargin: 16,
};

export const TOOLTIP_PRESENTER = {
  zDepth: 350,
  paddingX: 8,
  paddingY: 4,
  keyGap: 8,
};

export const TAB_OVERFLOW = {
  arrowWidth: 24,
  arrowGap: 4,
  iconSize: 16,
  endTolerance: 0.5,
};

const rowFin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);

/** UixRowFit.Grow: per item max(preferred, ceil(required)) (a missing required entry counts as 0). One number each: one width. */
export function rowGrow(preferred, required) {
  if (!Array.isArray(preferred)) return Math.max(rowFin(preferred), Math.ceil(rowFin(required)));
  return preferred.map((p, i) => Math.max(rowFin(p), Math.ceil(rowFin(required?.[i] ?? 0))));
}

/** UixRowFit.Total: the widths plus gap between neighbours. */
export function rowTotal(widths, gap) {
  return widths.reduce((n, w) => n + rowFin(w), 0) + Math.max(0, widths.length - 1) * rowFin(gap);
}

/**
 * UixRowFit.Fit: widths fitted into available (gap between neighbours). Fits: unchanged. Too wide: spare room above required first (in
 * proportion to it), then every item at its content width shrunk in proportion (last resort). Whole units (floored); no room: zeros.
 */
export function rowFit(widths, required, available, gap) {
  const n = widths.length;
  const out = widths.map(rowFin);
  const room = rowFin(available) - Math.max(0, n - 1) * rowFin(gap);
  const sum = out.reduce((a, w) => a + w, 0);
  if (n === 0 || sum <= room) return out;
  if (!(room > 0)) return out.map(() => 0);
  const excess = sum - room;
  const spare = out.map((w, i) => Math.max(0, w - Math.ceil(rowFin(required?.[i] ?? 0))));
  const slack = spare.reduce((a, w) => a + w, 0);
  if (slack >= excess) return out.map((w, i) => Math.floor(w - (excess * spare[i]) / slack));
  const atContent = out.map((w, i) => w - spare[i]);
  const total = atContent.reduce((a, w) => a + w, 0);
  const factor = total > 0 ? room / total : 0;
  return atContent.map((w) => Math.max(0, Math.floor(w * factor)));
}

/**
 * UixRowFit.Row: a dialog button row. Design widths grown to the measured ones (rowGrow), fitted into width with gap (rowFit), then the
 * first leftCount packed from x, the last rightCount against the right edge, the rest centred (floor) and kept gap away from both groups.
 * required null = nothing measured (design widths, fixed-layout positions). One {x, y, w, h} per item.
 */
export function rowPlace(preferred, required, leftCount, rightCount, x, y, width, height, gap) {
  const need = required ?? [];
  const w = rowFit(rowGrow(preferred, need), need, width, gap);
  const n = w.length;
  const left = Math.min(Math.max(leftCount, 0), n);
  const right = Math.min(Math.max(rightCount, 0), n - left);
  const g = rowFin(gap);
  const x0 = Number.isFinite(x) ? x : 0;
  const end = x0 + rowFin(width);
  const xs = new Array(n).fill(0);
  let cursor = x0;
  for (let i = 0; i < left; i++) {
    xs[i] = cursor;
    cursor += w[i] + g;
  }
  const leftEnd = left > 0 ? cursor : x0;
  cursor = end;
  for (let i = n - 1; i >= n - right; i--) {
    cursor -= w[i];
    xs[i] = cursor;
    cursor -= g;
  }
  const rightStart = right > 0 ? cursor + g : end;
  if (n - right > left) {
    const group = w.slice(left, n - right).reduce((a, v) => a + v, 0) + (n - right - left - 1) * g;
    let mx = x0 + Math.floor((rowFin(width) - group) * 0.5);
    mx = Math.max(Math.min(mx, rightStart - (right > 0 ? g : 0) - group), leftEnd);
    for (let i = left; i < n - right; i++) {
      xs[i] = mx;
      mx += w[i] + g;
    }
  }
  const h = rowFin(height);
  return w.map((wi, i) => ({ x: xs[i], y, w: wi, h }));
}

/**
 * UixTabs.PreferredVerticalWidth / UixNavItemLayout.ListWidthFor: the width (unscaled) a vertical nav list needs so no label is
 * truncated. labelWidths = the labels measured at the tab label font (Base, button weight); spacingBase = the theme's spacing step
 * (padding space-3 both sides, content gap space-2); withIcons = the list has an icon column (NAVIGATION_METRICS.iconSize + gap);
 * badgeSlot = the widest count badge (0 = none; + gap); rail = the right padding (space-2) + the 1 px hairline. Rounded up.
 */
export function navListPreferredWidth(labelWidths, spacingBase, { withIcons = true, badgeSlot = 0, rail = true } = {}) {
  const base = rowFin(spacingBase);
  const pad = 3 * base;
  const gap = 2 * base;
  const widest = Math.max(0, ...labelWidths.map(rowFin));
  const badge = rowFin(badgeSlot);
  const item = 2 * pad + widest + (withIcons ? NAVIGATION_METRICS.iconSize + gap : 0) + (badge > 0 ? badge + gap : 0);
  return Math.ceil(item + (rail ? 2 * base + 1 : 0));
}
