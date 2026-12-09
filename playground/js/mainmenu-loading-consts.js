// World loading / connecting screens restyled by BetterUIX (main menu round 2 follow-up; approved 2026-12-05, built in C#:
// BetterUIX.Controls/Vanilla/UixLoadingScreen.cs + BetterUIX/Vanilla/MainMenu/LoadingScreens, key RestyleLoadingScreens).
// Vanilla: GuiScreenConnectingToServer (singleplayer world load AND multiplayer connect; composers "startingspserver" /
// "connectingtoserver"), its subclass GuiScreenExitingServer ("exitingspserver") and GuiScreenDisconnected ("mainmenu-disconnected").
// The look follows the BetterUIX welcome screen: no logo (user decision 2026-12-06; vanilla's green wordmark is blanked too), the
// translucent greeting-box panel, the BetterUIX scrollbar, an ornate button and the full-width bottom bar with the version on the right.
//
// SYNC: each flat `export const` block mirrors one C# constant block (keys = the C# names
// in camelCase):
//   LOADING_SCREEN       -> UixLoadingScreenLayout       (stack geometry: status line, panel, button, logs link, bar)
//   LOADING_DISCONNECTED -> UixDisconnectedLayout        (panel content; FitPanelHeight fits the panel to the reason)
//   LOADING_STYLE        -> UixLoadingScreenStyles       (alphas the loading.* classes mix with the theme)
//   LOADING_TEXT         -> vanilla's English strings (game lang en.json), for the mock only; C# keeps Lang.Get
// LOADING_MOCK is playground-only. The functions below are ports for BetterUIX.Controls (public, Harmony-free, unit-testable):
//   loadingScreenLayout -> UixLoadingScreenLayout.Compute, splitLogLine -> UixLoadingLog.Split, dotsLine -> UixLoadingLog.Dots,
//   loadingColors -> UixLoadingScreenStyles defaults.

import { MAIN_MENU_SCREEN } from './interfaces.js';
import * as C from './color.js';
import { safeScale } from './pixel.js';

/** The loading stack (GUI units): status line, panel, button, logs link; centred between the top and the bar (no logo). */
export const LOADING_SCREEN = {
  top: 24,
  margin: 24,
  statusHeight: 28,
  statusPanelGap: 4,
  statusFontSize: 20,
  panelWidth: 920,
  logPanelHeight: 317,
  messagePanelHeight: 220,
  panelMinHeight: 120,
  panelPaddingX: 16,
  panelPaddingY: 12,
  scrollbarGutter: 12,
  logFontSize: 16,
  logLineHeight: 24,
  messageFontSize: 20,
  messageLineHeight: 28,
  panelButtonGap: 20,
  buttonWidth: 240,
  buttonHeight: 44,
  linkGap: 4,
  linkWidth: 180,
  linkHeight: 26,
  buttonsBarGap: 16,
  /** Error log line tint inset (device px, top and bottom) and the error icon-to-message gap (em of the message font). */
  errorLineInset: 1,
  messageIconGapEm: 0.6,
  /** Log lines inset each side in the content box (the error fill spans it); the multiplayer error icon; the logs link's label (PG-02). */
  logPaddingX: 6,
  messageIconSize: 24,
  linkFontSize: 14,
};

/** GuiScreenDisconnected in the same family: vanilla's 710 wide box, title (rich text, key centertext) + reason (centertextreason). */
export const LOADING_DISCONNECTED = {
  width: 710,
  panelHeight: 150,
  panelMaxHeight: 330,
  titleHeight: 34,
  titleFontSize: 20,
  titleGap: 8,
  reasonFontSize: 16,
  reasonLineHeight: 22,
  reasonMaxHeight: 450,
  /** The reason's text box is this many device px taller than measured. */
  reasonSlackPx: 1,
  /** The error icon before the title and its gap (PG-02). */
  titleIconSize: 20,
  titleIconGap: 8,
};

/** Alphas (UixLoadingScreenStyles defaults; the panel uses the greeting box recipe of MAIN_MENU_STYLE). */
export const LOADING_STYLE = {
  panelFillAlpha: 0.6,
  panelBorderAlpha: 0.7,
  errorLineFillAlpha: 0.18,
  metaTextAlpha: 1,
};

/** Vanilla's English strings (assets/game/lang/en.json, 1.22.7) the mock shows; C# keeps vanilla's Lang.Get calls. */
export const LOADING_TEXT = {
  loading: 'Loading...',
  cancel: 'Cancel',
  openLogs: 'Open Logs folder',
  backToMainMenu: 'Back to main menu',
  mpConnecting: 'Connecting to multiplayer server...',
  mpQueue: 'Server is currently full.\nYou are in the connection queue.\n Your position in the queue is: {0}',
  mpDownloading: 'Connected to server, downloading data...',
  mpKilobytes: '{0} kilobyte received',
  mpLaunching: 'Data received, launching client instance...',
  mpError: 'Unable to connect to server.\n\n{0}',
  serverDisconnected: 'You were disconnected from this server',
  serverUnableConnect: 'Unable to connect to this server',
  singleplayerDisconnected: 'Unable to join singleplayer world',
  dots: '...',
};

/** Playground only: sample timing and the proposed (new, BetterUIX lang) exit status. */
export const LOADING_MOCK = {
  logIntervalMs: 400,
  dotsIntervalMs: 500,
  kilobytesPerTick: 137,
  savingStatus: 'Saving the world...',
};

const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
const clamp = (v, lo, hi) => Math.min(hi, Math.max(lo, v));
const rect = (x, y, w, h) => ({ x, y, w, h });
const EMPTY = rect(0, 0, 0, 0);

/**
 * UixLoadingScreenLayout.Compute: the stack centred above the full-width bar (window px, scale = GUI scale).
 * kind 'log' (singleplayer load / exit: status line + log panel with scrollbar), 'message' (multiplayer: one centred message, no
 * status line), 'disconnected' (title + reason panel, LOADING_DISCONNECTED.width wide). No logo. Height policy: the panel takes its
 * preferred height and shrinks (to panelMinHeight) when the window is short. Placement: the whole stack is centred vertically between
 * `top` and the bar (less buttonsBarGap); when it does not fit it starts at `top`.
 */
export function loadingScreenLayout(windowWidth, windowHeight, scale, {
  kind = 'log', status = kind === 'log', button = true, logsLink = kind === 'log', panelHeight = 0,
} = {}) {
  const L = LOADING_SCREEN;
  const s = safeScale(scale);
  const W = fin(windowWidth);
  const H = fin(windowHeight);

  const barH = Math.min(H, MAIN_MENU_SCREEN.barHeight * s);
  const barTop = H - barH;
  const bar = rect(0, barTop, W, barH);

  const top = L.top * s;
  const bottom = Math.max(top, barTop - L.buttonsBarGap * s);
  const sideRoom = Math.max(0, W - 2 * L.margin * s);
  const baseWidth = kind === 'disconnected' ? LOADING_DISCONNECTED.width : L.panelWidth;
  const pw = Math.min(baseWidth * s, sideRoom);
  const basePanel = fin(panelHeight) || (kind === 'log' ? L.logPanelHeight : kind === 'disconnected' ? LOADING_DISCONNECTED.panelHeight : L.messagePanelHeight);
  const prefPanel = basePanel * s;
  const minPanel = Math.min(prefPanel, L.panelMinHeight * s);

  const statusH = status ? (L.statusHeight + L.statusPanelGap) * s : 0;
  const buttonH = button ? (L.panelButtonGap + L.buttonHeight) * s : 0;
  const linkGap = (button ? L.linkGap : L.panelButtonGap) * s; // without a button the link keeps the panel-button gap
  const linkH = logsLink ? linkGap + L.linkHeight * s : 0;
  const fixed = statusH + buttonH + linkH;
  const avail = Math.max(0, bottom - top - fixed);
  const panelH = clamp(avail, minPanel, prefPanel);

  // The whole stack (status, panel, button, link) is centred between the top and the bar; it starts at the top when it does not fit.
  const total = fixed + panelH;
  let y = top + Math.max(0, (bottom - top - total) / 2);
  let statusRect = EMPTY;
  if (status) {
    statusRect = rect((W - pw) / 2, y, pw, L.statusHeight * s);
    y += statusH;
  }
  const panel = rect((W - pw) / 2, y, pw, panelH);
  y += panelH;
  const padX = L.panelPaddingX * s;
  const padY = L.panelPaddingY * s;
  const gutter = L.scrollbarGutter * s;
  const content = rect(panel.x + padX, panel.y + padY, Math.max(0, panel.w - padX - gutter), Math.max(0, panel.h - 2 * padY));
  const scrollbar = rect(panel.x + panel.w - gutter, panel.y + padY, gutter, Math.max(0, panel.h - 2 * padY));
  let buttonRect = EMPTY;
  if (button) {
    const bw = Math.min(L.buttonWidth * s, pw);
    buttonRect = rect((W - bw) / 2, y + L.panelButtonGap * s, bw, L.buttonHeight * s);
    y += buttonH;
  }
  let link = EMPTY;
  if (logsLink) {
    const lw = Math.min(L.linkWidth * s, pw);
    link = rect((W - lw) / 2, y + linkGap, lw, L.linkHeight * s);
  }
  return { bar, status: statusRect, panel, content, scrollbar, button: buttonRect, link };
}

// The time separator may also be '.' (vanilla formats with the culture's time separator); same pattern as UixLoadingLog.
const LOG_LINE = /^(\d{1,2}\.\d{1,2}\.\d{4} \d{1,2}[:.]\d{2}[:.]\d{2}) \[(\w+)\] ([\s\S]*)$/;

/**
 * UixLoadingLog.Split: vanilla's log line ("{d.M.yyyy HH:mm:ss} [{type}] {text}", GuiScreenConnectingToServer.LogAdded) into the
 * dimmed meta part and the message. Lines that do not match (vanilla's "Couldn't write to log file" line, the "..." dots) are plain
 * text. tone 'error' for [Error] / [Fatal] (vanilla also logs those to this panel).
 */
export function splitLogLine(line) {
  const m = LOG_LINE.exec(String(line ?? ''));
  if (!m) return { time: '', type: '', text: String(line ?? ''), tone: 'normal' };
  const type = m[2];
  return { time: m[1], type, text: m[3], tone: type === 'Error' || type === 'Fatal' ? 'error' : 'normal' };
}

/** UixLoadingLog.Dots: vanilla's "launching" tail after the log, "..." then " ..." per extra dot step (count 1..3). */
export function dotsLine(count, dots = LOADING_TEXT.dots) {
  const n = clamp(Math.trunc(Number(count) || 1), 1, 3);
  return Array.from({ length: n }, () => dots).join(' ');
}

const tok = (theme, key) => C.parseHex(theme.colors[key]);

/** UixLoadingScreenStyles defaults (hex) for the loading.* classes. */
export function loadingColors(theme) {
  const S = LOADING_STYLE;
  return {
    panelFill: C.toHex(C.multiplyAlpha(tok(theme, 'surface'), S.panelFillAlpha)),
    panelBorder: C.toHex(C.multiplyAlpha(tok(theme, 'border'), S.panelBorderAlpha)),
    errorBorder: C.toHex(tok(theme, 'danger')),
    errorLineFill: C.toHex(C.multiplyAlpha(tok(theme, 'danger'), S.errorLineFillAlpha)),
    text: C.toHex(tok(theme, 'text')),
    meta: C.toHex(C.multiplyAlpha(tok(theme, 'text-muted'), S.metaTextAlpha)),
    status: C.toHex(tok(theme, 'text-muted')),
  };
}
