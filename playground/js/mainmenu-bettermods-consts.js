// BetterMods' popups and screens restyled by BetterUIX (main menu round 3; C# in BetterUIX.Controls/Vanilla/UixBetterModsScreens.cs). Every number in
// BM_POPUP / BM_EDITOR / BM_BROWSER is BetterMods 1.2.x's own geometry (read from its source): the restyle is paint-only, so these
// stay BetterMods' and the C# port only uses them to place what BetterUIX paints (and a sync test pins them to BetterMods).
//
// SYNC: each flat `export const` block mirrors one planned C# constant block (keys = the C# names in camelCase):
//   BM_POPUP   -> UixBetterModsPopupLayout   (GuiScreenBetterModsConfirm / TextPrompt / ProfileMismatch)
//   BM_EDITOR  -> UixBetterModsEditorLayout  (GuiScreenConfigEditor + ConfigEditor)
//   BM_BROWSER -> UixBetterModsBrowserLayout (GuiScreenModDbBrowser + ModDbBrowserLayout + GuiElementModRow)
//   BM_WINDOW  -> UixBetterModsWindowLayout  (license, install queue, log, progress: title row and close X)
//   BM_QUEUE   -> UixBetterModsQueueCardLayout (GuiElementQueueCard)
//   BM_TOAST   -> UixBetterModsToastLayout   (BetterModsToast)
//   BM_SLIDER  -> UixTallSliderLayout        (the config editor rows' slider, value on the bar)
//   QUESTION_KINDS -> UixBetterModsQuestions.Kinds
//   BM_STYLE   -> UixBetterModsStyles        (alphas the bettermods.* classes mix with the theme)
//   BM_TEXT    -> UixBetterModsText          (BetterMods strings BetterUIX matches on; verbatim)
// BM_MOCK is playground-only. The functions below are ports for BetterUIX.Controls (public, Harmony-free, unit-testable).

import { safeScale } from './pixel.js';

export const BM_POPUP = {
  titleHeight: 34,
  titleGap: 10,
  buttonGap: 14,
  buttonRowHeight: 40,
  scrollbarGutter: 40,
  minBodyHeight: 60,
  minBodyWidth: 200,
  confirmWidth: 560,
  buttonPadX: 10,
  buttonSpacing: 12,
  dialogPadding: 20,
  windowMargin: 15,
  heightReserve: 120,
  minWindowHeight: 300,
  bodyInset: 3,
  mismatchMinWidth: 400,
  mismatchWidthFactor: 0.5,
  mismatchExtraWidth: 40,
  promptWidth: 480,
  promptMinWidth: 260,
  promptLabelHeight: 24,
  promptInputHeight: 30,
  promptFieldGap: 10,
  promptErrorHeight: 22,
  promptButtonGap: 12,
  titleIconSize: 18,
  titleIconGap: 8,
};

export const BM_EDITOR = {
  titleHeight: 34,
  titleGap: 8,
  preferredWidth: 720,
  minWidth: 360,
  maxContentHeight: 680,
  minContentHeight: 260,
  rowHeight: 26,
  rowGap: 6,
  lineGap: 8,
  statusHeight: 20,
  buttonHeight: 30,
  labelLineHeight: 20,
  maxLabelLines: 2,
  noteHeight: 16,
  scrollbarGutter: 26,
  hoverWidth: 340,
  fileLabelWidth: 44,
  fileDropdownMaxWidth: 360,
  controlWidthFactor: 0.42,
  controlMinWidth: 110,
  controlMaxWidth: 320,
  listPadding: 10,
  /** ConfigEditor.FillRows: least control x, control-Reset gap, least label width, label-control gap (PG-04). */
  controlMinX: 60,
  resetGap: 8,
  labelMinWidth: 40,
  labelGap: 10,
};

export const BM_BROWSER = {
  titleHeight: 30,
  controlsY: 40,
  footerHeight: 30,
  detailHeaderY: 36,
  detailBodyTop: 58,
  rowHeight: 50,
  rowGap: 4,
  rowPad: 5,
  logoBox: 40,
  barRowHeight: 30,
  barRowGap: 8,
  searchWidthFactor: 0.42,
  searchMaxWidth: 300,
  sortWidth: 180,
  minWidth: 760,
  widthFactor: 0.7,
  minHeight: 460,
  heightFactor: 0.72,
  heightReserve: 90,
  minFitWidth: 320,
  tocMinWidth: 120,
  tocMaxWidth: 170,
  tocWidthFactor: 0.22,
  columnGap: 12,
  installButtonWidth: 100,
  installDropdownWidth: 210,
  sidebarWidth: 303,
  sidebarGap: 15,
  windowMargin: 15,
  /** Space after each facet unit in the wrapping top bar (PG-04). */
  facetGap: 14,
};

export const BM_WINDOW = {
  licenseTitleHeight: 40,
  titleHeight: 34,
  closeSize: 24,
  closeTop: 5,
  closeGap: 8,
};

export const BM_QUEUE = {
  height: 68,
  pad: 5,
  logo: 58,
  textGap: 8,
  titleTop: 5,
  sublineTop: 27,
  statusTop: 45,
  box: 25,
  boxRightPad: 12,
  boxGap: 10,
  dimAlpha: 0.45,
  minTextWidth: 20,
  statusAlpha: 0.8,
  textLeft: 71,
};

export const BM_TOAST = {
  width: 380,
  pad: 10,
  accent: 5,
  close: 14,
  closeInset: 2,
  detailGap: 3,
  minTextWidth: 60,
  /** Device px: BetterMods does not scale it. */
  accentInsetPx: 3,
  accentRadius: 2,
  textLeft: 15,
};

export const BM_SLIDER = {
  padding: 4,
  handleWidth: 15,
  thumb: 22,
  valueStart: 9,
  valueClearance: 8,
  valuePadding: 7,
  valueRoomPx: 10,
};

export const BM_STYLE = {
  scrimAlpha: 0.62,
  dimTextAlpha: 0.6,
  linkUnderlineAlpha: 0.55,
  rowFillAlpha: 0.35,
  rowHoverFillAlpha: 0.6,
  logoWellAlpha: 0.55,
  installedMarkMix: 0.85,
  headerRuleAlpha: 0.7,
  dropDownHighlightAlpha: 0.06,
  inputFocusWashAlpha: 0.06,
  highlightFillAlpha: 0.25,
  highlightTextLighten: 0.3,
  toastErrorFrom: 0.14,
  toastErrorTo: 0.1,
  toastErrorHoverFrom: 0.24,
  toastErrorHoverTo: 0.2,
  toastErrorHoverBorderLighten: 0.3,
  toastAccentAlpha: 0.8,
  errorLighten: 0.3,
  menuHoverLighten: 0.15,
};

export const BM_TEXT = {
  confirmComposer: 'mainmenu-bettermods-confirm',
  promptComposer: 'mainmenu-bettermods-prompt',
  mismatchComposer: 'mainmenu-bettermods-profilemismatch',
  editorComposer: 'mainmenu-bettermods-configeditor',
  browserComposer: 'bettermods-moddbbrowser',
  licenseComposer: 'mainmenu-bettermods-license',
  queueComposer: 'mainmenu-bettermods-installqueue',
  logComposer: 'mainmenu-bettermods-log',
  progressComposer: 'mainmenu-bettermods-progress',
  licenseDialogComposer: 'bettermods-license',
  openPageDialogComposer: 'bettermods-openmodpage',
  performanceDialogComposer: 'bettermods-performance',
  confirmDefault: 'Confirm',
  cancelDefault: 'Cancel',
  titleDefault: 'Please confirm',
  editorTitlePrefix: 'Settings: ',
  listHint: 'Comma-separated',
  undeclaredNote: 'This mod does not describe these settings; every value is shown as found in the file.',
  savedRestart: 'Saved. Changes take effect the next time a world loads.',
  noChanges: 'No changes to save.',
  browserTitle: 'Browse mods online',
  installedMark: '[installed]',
  dramaLink: 'Engage In Mod Drama',
  renameHint: 'Enter saves, Esc cancels',
  renameBlank: 'Name cannot be empty',
  renameArmed: 'Click again to delete',
};

/** Playground-only (no C#): the mock stage. */
export const BM_MOCK = {
  screenWidth: 1280,
  screenHeight: 720,
  barHeight: 32,
  ghostRows: 6,
  fitWidth: 1180,
};

// ---------- popups (confirm, text prompt, profile mismatch) ----------

/** Widest a BetterMods popup's content may be (unscaled): the window minus dialogBase's padding and BetterMods' margins. */
export function popupMaxWidth(windowW, scale = 1) {
  const P = BM_POPUP;
  const s = safeScale(scale);
  return windowW / s - 2 * P.dialogPadding - 2 * P.windowMargin;
}

/** A BetterMods button's outer width (GuiElementTextButton: ink width + 1 + padding both sides). */
export function popupButtonWidth(inkWidth) {
  return inkWidth + 1 + 2 * BM_POPUP.buttonPadX;
}

/** GuiScreenBetterModsConfirm's content width: 560 preferred, widened for the button row, capped by the window. */
export function confirmDialogWidth(windowW, scale, buttonRowWidth) {
  const P = BM_POPUP;
  const minW = P.minBodyWidth + P.scrollbarGutter;
  return Math.max(minW, Math.min(Math.max(P.confirmWidth, buttonRowWidth), popupMaxWidth(windowW, scale)));
}

/** GuiScreenProfileMismatch's content width: half the window (at least 400) + 40, capped by the window. */
export function mismatchDialogWidth(windowW, scale = 1) {
  const P = BM_POPUP;
  const s = safeScale(scale);
  const minW = P.minBodyWidth + P.scrollbarGutter;
  return Math.max(minW, Math.min(Math.max(P.mismatchMinWidth, windowW * P.mismatchWidthFactor) / s + P.mismatchExtraWidth, popupMaxWidth(windowW, scale)));
}

/** GuiScreenBetterModsTextPrompt's content width. */
export function promptDialogWidth(windowW, scale = 1) {
  return Math.max(BM_POPUP.promptMinWidth, Math.min(BM_POPUP.promptWidth, popupMaxWidth(windowW, scale)));
}

/** The body well's text width (the scrollbar gutter is beside it). */
export function popupBodyWidth(dialogW) {
  return Math.max(BM_POPUP.minBodyWidth, dialogW - BM_POPUP.scrollbarGutter);
}

/** Tallest the scrolling body may get before it scrolls (confirm and mismatch share it). */
export function popupBodyMaxHeight(windowH, scale = 1) {
  const P = BM_POPUP;
  const s = safeScale(scale);
  const maxContent = Math.max(P.minWindowHeight, windowH) / s - P.heightReserve;
  return Math.max(P.minBodyHeight, maxContent - (P.titleHeight + P.titleGap + P.buttonGap + P.buttonRowHeight));
}

/** The body's height: the measured text + 10, capped (it scrolls past the cap). */
export function popupBodyHeight(textHeight, windowH, scale = 1) {
  return Math.min(textHeight + 10, popupBodyMaxHeight(windowH, scale));
}

/**
 * What BetterUIX paints a BetterMods popup as, decided from its title and confirm label only (both are on the composer: the
 * title static text and the confirm button's text). icon + tone colour the title; confirm = the variant of the confirm button.
 * Unknown titles: neutral (no icon), confirm primary. Pure; the same table goes to C# as UixBetterModsPopupKinds.
 * C# reads BetterMods' language-free PopupKind id first (titles are translated); this table is its fallback.
 */
export const POPUP_KINDS = [
  { match: /^Delete /, icon: 'trash', tone: 'danger', confirm: 'danger' },
  { match: /^(Cannot|Could not|Nothing to|Profile not copied)/, icon: 'x-circle', tone: 'danger', confirm: 'primary' },
  { match: /^(Install a release made for|Install an untagged|Install a release for another|Install releases made for)/, icon: 'alert-triangle', tone: 'warning', confirm: 'primary' },
  { match: /^Restart the game/, icon: 'refresh', tone: 'warning', confirm: 'primary' },
  { match: /^Please wait/, icon: 'clock', tone: 'info', confirm: 'primary' },
  { match: /^Open mod page/, icon: 'external-link', tone: 'info', confirm: 'primary' },
  { match: /^(Import|Migrate) profile/, icon: 'download', tone: 'info', confirm: 'primary' },
  { match: /^Choose a profile/, icon: 'layers', tone: 'info', confirm: 'primary' },
  { match: /^Install queued/, icon: 'download', tone: 'info', confirm: 'primary' },
  { match: /^(Some mods were not installed|Releases for )/, icon: 'alert-triangle', tone: 'warning', confirm: 'primary' },
  { match: /^Replace playstyle/, icon: 'alert-triangle', tone: 'warning', confirm: 'primary' },
  { match: /^Remove comments/, icon: 'alert-triangle', tone: 'warning', confirm: 'primary' },
  { match: /^Save playstyle/, icon: 'bookmark', tone: 'info', confirm: 'primary' },
  { match: /(mod|mods) this world used|profile matches this world|profile is for|mods set now are for|Mod Profile Mismatch/, icon: 'layers', tone: 'warning', confirm: 'primary' },
];

export function popupKind(title) {
  const t = String(title ?? '');
  return POPUP_KINDS.find((k) => k.match.test(t)) ?? { icon: '', tone: 'neutral', confirm: 'primary' };
}

/**
 * The questions BetterMods gives no popup id up to 1.2.18. C# recognises them by the title BetterMods itself writes for them, in any
 * language (UixBetterModsQuestions.Recognise), or by the id later versions give them; this is only what each looks like. purge has two
 * titles: "Purge unused versions of ...?" and "Uninstall ...?".
 */
export const QUESTION_KINDS = {
  purge: { id: 'purge-versions', icon: 'trash', tone: 'danger', confirm: 'danger' },
  restore: { id: 'missing-world-mods', icon: 'layers', tone: 'warning', confirm: 'primary' },
  restoreFailed: { id: 'restore-incomplete', icon: 'alert-triangle', tone: 'warning', confirm: 'primary' },
  restart: { id: 'restart-optional', icon: 'refresh', tone: 'warning', confirm: 'primary' },
};

/**
 * The confirm screen's buttons left to right as BetterMods places them: Cancel LeftFixed, the extra RightFixed shifted left by
 * the confirm button + 12, the confirm RightFixed. variant = what BetterUIX paints (Cancel outline, extra outline, confirm by kind).
 */
export function confirmButtons({ title, confirmLabel, extraLabel, cancelLabel, onlyCancel = false }) {
  const kind = popupKind(title);
  const b = [{ key: 'bettermods-confirm-cancel', label: cancelLabel || BM_TEXT.cancelDefault, align: 'left', variant: onlyCancel ? 'primary' : 'outline' }];
  if (!onlyCancel) {
    if (extraLabel) b.push({ key: 'bettermods-confirm-extra', label: extraLabel, align: 'right', variant: 'outline' });
    b.push({ key: 'bettermods-confirm-ok', label: confirmLabel || BM_TEXT.confirmDefault, align: 'right', variant: kind.confirm });
  }
  return b;
}

/** Profile mismatch: the headline, worst condition first (GuiScreenProfileMismatch.Headline). */
export function mismatchHeadline(p) {
  const missing = p.missing?.length ?? 0;
  if (missing === 1) return '1 mod this world used is not enabled';
  if (missing > 1) return `${missing} mods this world used are not enabled`;
  if (p.suggestedIsExact) return 'A profile matches this world exactly';
  if (p.otherVersionBoundName) return `This world's profile is for ${p.otherVersionBoundLabel}`;
  if (p.appliedOtherVersionName) return `The mods set now are for ${p.appliedOtherVersionLabel}`;
  return 'Mod Profile Mismatch';
}

const plural = (n, noun) => `${n} ${noun}${n === 1 ? '' : 's'}`;
function bullets(items, limit) {
  const shown = items.slice(0, limit).map((s) => `  - ${s}`);
  if (items.length > limit) shown.push(`  ... and ${items.length - limit} more`);
  return shown.join('\n') + '\n';
}

/** Profile mismatch: the VTML body (GuiScreenProfileMismatch.BuildText, same order and wording). */
export function mismatchBody(p) {
  const canSwitch = !!p.suggestedProfileName;
  const canMigrate = !canSwitch && !!p.canMigrateBound && !!p.otherVersionBoundName;
  const worldRef = p.worldName ? `The world <strong>${p.worldName}</strong>` : 'This world';
  let s = p.recordedModCount >= 0 ? `${worldRef} last loaded with ${plural(p.recordedModCount, 'mod')}.` : `${worldRef} has no recorded mod list yet.`;
  s += ` The profile about to be used is <strong>${p.activeProfileName}</strong>.\n`;
  if (p.missing?.length) s += `\nNot enabled by <strong>${p.activeProfileName}</strong>:\n${bullets(p.missing, 8)}`;
  if (p.differences?.length) s += `\nInstalled at a different version (usually fine):\n${bullets(p.differences.map((d) => `${d.modId}: ${d.world || '--'} to ${d.profile || '--'}`), 4)}`;
  if (canSwitch) {
    s += '\n';
    if (p.suggestedIsExact) {
      s += `The profile <strong>${p.suggestedProfileName}</strong> enables exactly the mods this world last loaded with.`;
      if (p.exactMatchCount > 1) s += ` ${plural(p.exactMatchCount, 'profile')} match; this is ${p.suggestedIsBound ? 'the one the world is bound to.' : 'the first one you created.'}`;
      else if (p.suggestedIsBound) s += ' It is also the profile the world is bound to.';
    } else {
      s += `This world is bound to the profile <strong>${p.suggestedProfileName}</strong>.`;
    }
    s += '\n';
  }
  if (p.boundProfileName) s += `\nThe world is bound to <strong>${p.boundProfileName}</strong>.\n`;
  if (p.otherVersionBoundName) s += `\nThe world is bound to <strong>${p.otherVersionBoundName}</strong>, a profile made for ${p.otherVersionBoundLabel}. It is not used on ${p.runningLabel}.\n`;
  if (p.appliedOtherVersionName) s += `\nThe mods set right now come from <strong>${p.appliedOtherVersionName}</strong>, a profile for ${p.appliedOtherVersionLabel}.\n`;
  s += '\n';
  if (canSwitch) s += `Switching applies ${p.suggestedProfileName} and then starts the world.\n`;
  if (canMigrate) s += `Copying makes a profile for ${p.runningLabel} from ${p.otherVersionBoundName} (the original is not changed), applies the copy, starts the world and binds it to the copy.\n`;
  s += p.appliedOtherVersionName
    ? `Playing applies ${p.activeProfileName}, starts the world and binds it to ${p.activeProfileName}, so you will not be asked again.`
    : `Playing starts the world as it is and binds it to ${p.activeProfileName}, so you will not be asked again.`;
  return s;
}

/** Button labels elide past 18 characters (GuiScreenProfileMismatch.Elide). */
export const elideName = (name, limit = 18) => (name.length <= limit ? name : `${name.slice(0, limit - 3)}...`);

/** Profile mismatch buttons: Cancel left, Play centre (right when alone), Switch or Copy right. */
export function mismatchButtons(p) {
  const canSwitch = !!p.suggestedProfileName;
  const canMigrate = !canSwitch && !!p.canMigrateBound && !!p.otherVersionBoundName;
  const b = [{ key: 'bettermods-mismatch-cancel', label: 'Cancel', align: 'left', variant: 'outline' }];
  b.push({ key: 'bettermods-mismatch-play', label: `Play with ${elideName(p.activeProfileName)}`, align: canSwitch || canMigrate ? 'center' : 'right', variant: canSwitch || canMigrate ? 'outline' : 'primary' });
  if (canSwitch) b.push({ key: 'bettermods-mismatch-switch', label: `Switch to ${elideName(p.suggestedProfileName)}`, align: 'right', variant: 'primary' });
  else if (canMigrate) b.push({ key: 'bettermods-mismatch-migrate', label: p.runningTag ? `Copy for ${p.runningTag}` : 'Copy and play', align: 'right', variant: 'primary' });
  return b;
}

// ---------- license, install queue, log and progress windows, notifications ----------

/** UixBetterModsWindowLayout.CloseX: left edge of the close X in a content of this width. */
export const windowCloseX = (contentWidth) => contentWidth - BM_WINDOW.closeSize;

/** UixBetterModsQueueCardLayout.BoxLeft / TextWidth. */
export const queueBoxLeft = (width) => width - BM_QUEUE.boxRightPad - BM_QUEUE.box;
export const queueTextWidth = (width, checkbox) => Math.max(BM_QUEUE.minTextWidth,
  (checkbox ? queueBoxLeft(width) - BM_QUEUE.boxGap : width - BM_QUEUE.pad) - BM_QUEUE.textLeft);

/** UixBetterModsToastLayout.TextWidth / CloseBox at GUI scale 1. */
export const toastTextWidth = (closable) => Math.max(BM_TOAST.minTextWidth,
  BM_TOAST.width - (BM_TOAST.textLeft + BM_TOAST.pad) - (closable ? BM_TOAST.close + BM_TOAST.pad / 2 : 0));
export function toastCloseBox() {
  const inset = BM_TOAST.pad / 2 + BM_TOAST.closeInset;
  return { x: BM_TOAST.width - inset - BM_TOAST.close, y: inset, w: BM_TOAST.close, h: BM_TOAST.close };
}

/** UixTallSliderLayout.ValueOnBar: whether the value (this wide with vanilla's padding) still fits left of the thumb. */
export const sliderValueOnBar = (handlePosition, boxWidth) => handlePosition - BM_SLIDER.valueRoomPx >= boxWidth + BM_SLIDER.valueClearance;

// ---------- config editor ----------

/** GuiScreenConfigEditor's content size (unscaled). */
export function editorSize(windowW, windowH, scale = 1) {
  const E = BM_EDITOR;
  const s = safeScale(scale);
  const maxW = popupMaxWidth(windowW, scale);
  const width = Math.max(Math.min(E.minWidth, maxW), Math.min(E.preferredWidth, maxW));
  const contentHeight = Math.min(E.maxContentHeight, Math.max(E.minContentHeight, Math.max(BM_POPUP.minWindowHeight, windowH) / s - BM_POPUP.heightReserve));
  return { width, contentHeight };
}

/** ConfigEditor.FillRows columns: control 42 % (110..320) right, Reset beside it when any row can reset, label the rest. */
export function editorColumns(innerWidth, resetWidth = 0) {
  const E = BM_EDITOR;
  const anyReset = resetWidth > 0;
  const controlWidth = Math.min(E.controlMaxWidth, Math.max(E.controlMinWidth, innerWidth * E.controlWidthFactor));
  const controlX = Math.max(E.controlMinX, innerWidth - resetWidth - (anyReset ? E.resetGap : 0) - controlWidth);
  const labelWidth = Math.max(E.labelMinWidth, controlX - E.labelGap);
  return { controlWidth, controlX, labelWidth, resetX: innerWidth - resetWidth };
}

/** "Range 1 to 10" / "At least 1" / "At most 10" (ConfigEditor.RangeLine). */
export function rangeLine(min, max) {
  if (min != null && max != null) return `Range ${min} to ${max}`;
  if (min != null) return `At least ${min}`;
  if (max != null) return `At most ${max}`;
  return null;
}

// ---------- mod DB browser ----------

/** GuiScreenModDbBrowser.Rebuild: content size (unscaled) and the screen rect it is centred in right of the sidebar. */
export function browserLayout(windowW, windowH, scale = 1, sidebarShown = true) {
  const B = BM_BROWSER;
  const s = safeScale(scale);
  const sidebar = sidebarShown ? B.sidebarWidth * s : 0;
  const clearLeft = sidebarShown ? sidebar + B.sidebarGap * s : B.windowMargin * s;
  const availPx = windowW - clearLeft - B.windowMargin * s;
  const maxWidth = Math.max(B.minFitWidth, availPx / s - 2 * BM_POPUP.dialogPadding);
  const width = Math.min(maxWidth, Math.max(B.minWidth, B.widthFactor * windowW / s));
  const maxHeight = Math.max(BM_POPUP.minWindowHeight, windowH / s - B.heightReserve);
  const height = Math.min(maxHeight, Math.max(B.minHeight, B.heightFactor * windowH / s));
  const outerW = (width + 2 * BM_POPUP.dialogPadding) * s;
  const outerH = (height + 2 * BM_POPUP.dialogPadding) * s;
  const x = sidebarShown ? Math.max(clearLeft, sidebar + (windowW - sidebar - outerW) / 2) : Math.max(0, (windowW - outerW) / 2);
  return { width, height, outer: { x, y: (windowH - outerH) / 2, w: outerW, h: outerH } };
}

/** ModDbBrowserLayout.PageSize: rows that fit the list area, at least one. */
export function browserPageSize(listArea) {
  const block = BM_BROWSER.rowHeight + BM_BROWSER.rowGap;
  return Math.max(1, Math.floor(Math.max(block, listArea) / block));
}

export const browserPageCount = (count, size) => (size <= 0 || count <= 0 ? 1 : Math.ceil(count / size));
export const browserPageText = (page, count) => `Page ${page + 1} of ${count < 1 ? 1 : count}`;
export const browserCountText = (shown, total, filtering) => (filtering ? `${shown} of ${total}${total === 1 ? ' mod' : ' mods'}` : `${total}${total === 1 ? ' mod' : ' mods'}`);

/** ModDbBrowserUi.SortOptions (label, field, direction); Trending is the default (index 2). */
export const BROWSER_SORTS = [
  ['Downloads (most)', 'downloads', -1], ['Follows (most)', 'follows', -1], ['Trending', 'trending', -1],
  ['Updated (newest)', 'updated', -1], ['Comments (most)', 'comments', -1], ['Name A-Z', 'name', 1],
];
export const BROWSER_DEFAULT_SORT = 2;

/** ModBrowseRules.Filter: every search term in name / summary / author / alias / ids / tags, then the facets. */
export function browserFilter(items, search, f = {}, installed = new Set(), updates = new Set()) {
  const terms = String(search ?? '').trim().toLowerCase().split(/\s+/).filter(Boolean);
  return items.filter((m) => {
    const hay = [m.name, m.summary, m.author, m.alias, (m.ids ?? []).join(' '), (m.tags ?? []).join(' ')].join('\n').toLowerCase();
    if (!terms.every((t) => hay.includes(t))) return false;
    if (f.side && m.side !== f.side) return false;
    if (f.type && m.type !== f.type) return false;
    if (f.author && m.author !== f.author) return false;
    if (f.tags?.size && !(m.tags ?? []).some((t) => f.tags.has(t))) return false;
    const id = m.ids?.[0];
    if (f.installed === 'installed' && !installed.has(id)) return false;
    if (f.installed === 'update' && !updates.has(id)) return false;
    if (f.installed === 'notinstalled' && installed.has(id)) return false;
    if (f.compat && !m.compat) return false;
    return true;
  });
}

export function browserSort(items, sortIndex) {
  const [, field, dir] = BROWSER_SORTS[sortIndex] ?? BROWSER_SORTS[BROWSER_DEFAULT_SORT];
  return [...items].sort((a, b) => (field === 'name' ? a.name.localeCompare(b.name) : (a[field] - b[field])) * dir || a.name.localeCompare(b.name));
}

/** The facet row's controls (ModDbBrowserLayout.AddTopBar): label, label width, drop-down width; then Clear filters (110). */
export const BROWSER_FACETS = [['Side', 44, 120], ['Type', 44, 140], ['Tags', 44, 150], ['Show', 48, 150], ['Game', 48, 160]];
export const BROWSER_CLEAR_WIDTH = 110;

/**
 * The facet controls flow left to right and wrap (WrapIfNeeded: a unit that would cross the right edge starts a new row unless it
 * is first). Returns each unit's x / row y (relative to the facet row) and where the list starts (content y).
 */
export function browserFacetLayout(width) {
  const B = BM_BROWSER;
  let x = 0;
  let y = 0;
  const place = (unitW) => {
    if (x > 0 && x + unitW > width) { x = 0; y += B.barRowHeight + B.barRowGap; }
    const at = { x, y };
    x += unitW + B.facetGap;
    return at;
  };
  const facets = BROWSER_FACETS.map(([label, lw, dw]) => ({ label, labelWidth: lw, width: dw, ...place(lw + 4 + dw) }));
  const clear = place(BROWSER_CLEAR_WIDTH);
  const rowTop = B.controlsY + B.barRowHeight + B.barRowGap;
  return { facets, clear, rowTop, listTop: rowTop + y + B.barRowHeight + B.barRowGap };
}

/** The detail view's left column: table of contents width, 0 without headers. */
export const browserTocWidth = (width, headers) => (headers > 0 ? Math.min(BM_BROWSER.tocMaxWidth, Math.max(BM_BROWSER.tocMinWidth, width * BM_BROWSER.tocWidthFactor)) : 0);

/** Install drop-down names: the version plus "(for 1.21)" / "(untested)" when not tagged for the running game. */
export const isTaggedFor = (tags, running) => (tags ?? []).some((t) => String(t).toLowerCase() === String(running).trim().toLowerCase());

export function releaseLabel(version, tags, running) {
  if (isTaggedFor(tags, running)) return version;
  const newest = [...(tags ?? [])].sort().pop();
  return newest ? `${version}  (for ${newest})` : `${version}  (untested)`;
}
