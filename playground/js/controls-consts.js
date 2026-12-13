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
// controls.css still writes these values as tokens / px (the shipped C# wins on disagreement, playground/README.md); a view that
// computes control geometry in JS reads it from here.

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
