// In-game pause (escape) menu in the BetterUIX welcome-screen look (approved 2026-12-06 with recommendations, built in C#:
// BetterUIX/Vanilla/PauseMenuPatch.cs, key RestylePauseMenu; mock in
// js/views/ingame-pause.js, styles in css/ingame-pause.css). Vanilla: Vintagestory.Client.NoObf.GuiDialogEscapeMenu
// (internal, VintagestoryLib), composer "escapemenu" (EscapeMenuHome) and "escapemenu-confirm" (RequireConfirm).
// The proposal repaints vanilla's composer in place: a scrim over the world and HUD, a translucent greeting-box panel (no logo,
// user decision 2026-12-06), the heading, the hosting status lines and ornate buttons in vanilla's order and groups.
//
// SYNC: each flat `export const` block mirrors one C# constant block in BetterUIX.Controls/Vanilla/UixPauseMenu.cs (keys = the C# names in
// camelCase):
//   PAUSE_MENU    -> UixPauseMenuLayout     (home: panel, heading, status lines, button rows and groups)
//   PAUSE_CONFIRM -> UixPauseConfirmLayout  (the open-to-LAN / internet confirm in the same panel)
//   PAUSE_STYLE   -> UixPauseMenuStyles     (alphas the pause.* classes mix with the theme)
//   PAUSE_TEXT    -> vanilla's English strings (game lang en.json 1.22.7), for the mock only; C# keeps vanilla's Lang.Get
// PAUSE_MOCK is playground-only. Function ports (BetterUIX.Controls, public, Harmony-free, unit-testable):
//   pauseButtonGroups -> UixPauseMenuLayout.GroupBreaks, pauseMenuLayout -> UixPauseMenuLayout.Compute,
//   pauseConfirmLayout -> UixPauseConfirmLayout.Compute, pauseColors -> UixPauseMenuStyles defaults.
// vanillaPauseRows is a playground-only port of EscapeMenuHome's button visibility (C# reads vanilla's composed buttons).

import * as C from './color.js';
import { roundHalfUp, safeScale } from './pixel.js';

/** The home screen (GUI units): a centred panel holding heading, status lines and the button column (no logo). */
export const PAUSE_MENU = {
  margin: 24,
  contentWidth: 340,
  panelPaddingX: 24,
  panelPaddingY: 20,
  headingHeight: 36,
  headingFontSize: 24,
  headingGap: 12,
  statusHeight: 28,
  statusFontSize: 15,
  statusGap: 6,
  statusButtonsGap: 14,
  buttonHeight: 44,
  buttonGap: 10,
  groupGap: 14,
  minButtonGap: 4,
  groupBreakStep: 56,
};

/** The open-to-LAN / internet confirm (vanilla: 500 wide text, advertise switch key "switch", Cancel left, Confirm right). */
export const PAUSE_CONFIRM = {
  contentWidth: 500,
  titleHeight: 32,
  titleFontSize: 20,
  titleGap: 10,
  bodyFontSize: 16,
  bodyLineHeight: 22,
  bodyHeight: 154,
  switchRowHeight: 32,
  switchGap: 12,
  buttonsGap: 20,
  buttonWidth: 240,
};

/** Alphas (UixPauseMenuStyles defaults): scrim = theme overlay x scrimAlpha; panel = the greeting-box recipe (MAIN_MENU_STYLE). */
export const PAUSE_STYLE = {
  scrimAlpha: 0.75,
  panelFillAlpha: 0.6,
  panelBorderAlpha: 0.7,
  statusFillAlpha: 0.16,
  headingShadowAlpha: 0.9,
};

/** Vanilla's English strings (assets/game/lang/en.json, 1.22.7) the mock shows; C# keeps vanilla's Lang.Get calls. */
export const PAUSE_TEXT = {
  paused: 'Game is now Paused',
  running: 'Game is still running',
  backToGame: 'Back to Game',
  settings: 'Settings',
  openToLan: 'Open to LAN',
  openToInternet: 'Open to Internet',
  survivalGuide: 'Survival Guide',
  commandHandbook: 'Command Handbook',
  saveQuit: 'Save & Leave world',
  disconnect: 'Disconnect',
  hostingLocal: 'Hosting local game (<a href="revealip">click to reveal ip</a>)',
  hostingLocalAt: 'Hosting local game at {0}',
  hostingInet: 'Hosting internet game at (<a href="revealip">click to reveal ip</a>){1}',
  hostingInetAt: 'Hosting internet game at {0}{1}',
  spiderGame: 'If your computer has multiple network cards or VPN software installed, this IP address may be incorrect.',
  searchingUpnp: 'Searching for UPnP devices...',
  inetFailed: 'Internet hosting failed',
  inetFailedTip: 'No UPnP or NAT-PMP device found. Please make sure your router has UPnP enabled.',
  natPrivateTip: 'The port forward was successful, but the router returned a private IP address. This means you have an exotic network or your internet provider is doing weird multi-routing shenanigans, which makes it unlikely that other players can connect.',
  advertiseOkTip: 'Registration at the master server successful and external connections are working!',
  advertiseFailTip: 'Registration at the master server was not successful, external connections probably blocked by firewall',
  pleaseConfirm: 'Please Confirm',
  confirmLan: 'Do you want to allow other players in your local network to connect to your server?\n\nUpon confirmation you will see a local ip address in the escape menu that that you can give to other LAN players to connect to.',
  confirmInternet: 'Do you want to allow other remote players to connect to your server?\n\nUpon confirmation, the server will search for a UPnP enabled device and set up the port forwarding. If sucessful, you will see the external ip address in the escape menu that you can give to other players to connect to.',
  advertise: 'Publicly advertise the server for everyone to join',
  cancel: 'Cancel',
  confirm: 'Confirm',
};

/** Playground only: sample addresses and the stand-in for another mod's escape-menu button. */
export const PAUSE_MOCK = {
  localIp: '192.168.1.24',
  inetIp: '84.17.203.45',
  modButton: 'Mod Settings',
  menuButtonRow: 80,
};

const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
const rect = (x, y, w, h) => ({ x, y, w, h });
const EMPTY = rect(0, 0, 0, 0);

/**
 * Playground only: EscapeMenuHome's buttons (decompiled 1.22.7) with vanilla's fixedY (ElementStdBounds.MenuButton(row) = 80 x row).
 * ctx: { singleplayer, lan, internet, mode: 'survival' | 'creative' | 'spectator', modButton }. Returns [{ key, label, y }].
 */
export function vanillaPauseRows({ singleplayer = true, lan = false, internet = false, mode = 'survival', modButton = false } = {}) {
  const T = PAUSE_TEXT;
  const row = PAUSE_MOCK.menuButtonRow;
  const rows = [{ key: 'back', label: T.backToGame, y: row }];
  let bposy = 1.5;
  rows.push({ key: 'settings', label: T.settings, y: bposy * row });
  bposy += 0.55;
  if (singleplayer && !lan) { bposy += 0.3; rows.push({ key: 'lan', label: T.openToLan, y: bposy * row }); }
  if (singleplayer && lan && !internet) { bposy += 0.35; rows.push({ key: 'internet', label: T.openToInternet, y: bposy * row }); }
  if (mode === 'survival') { bposy += 0.45; rows.push({ key: 'guide', label: T.survivalGuide, y: bposy * row }); }
  if (mode === 'creative') { bposy += 0.45; rows.push({ key: 'handbook', label: T.commandHandbook, y: bposy * row }); }
  // Stand-in for another mod's button (where a mod adds one is up to that mod): tight under the last middle row.
  if (modButton) { bposy += 0.5; rows.push({ key: 'mod', label: PAUSE_MOCK.modButton, y: bposy * row }); }
  rows.push({ key: 'leave', label: singleplayer ? T.saveQuit : T.disconnect, y: (bposy + 1) * row });
  return rows;
}

/**
 * UixPauseMenuLayout.GroupBreaks: group index per button from vanilla's row tops (any order of composition; sorted by y).
 * A step larger than groupBreakStep (vanilla's tight step is 40, its group steps 68..80) starts a new group, so other mods'
 * buttons keep the place their own bounds give them.
 */
export function pauseButtonGroups(ys) {
  const groups = [];
  let g = 0;
  ys.forEach((y, i) => {
    if (i > 0 && y - ys[i - 1] > PAUSE_MENU.groupBreakStep) g++;
    groups.push(g);
  });
  return groups;
}

/**
 * UixPauseMenuLayout.Compute (window px, scale = GUI scale). mode 'panel' (translucent panel) or 'floating' (no panel, same
 * column). statusLines: 0..2 hosting lines. groups: group index per button (pauseButtonGroups). Height policy: group gaps shrink
 * to the row gap, then row gaps to minButtonGap. Placement: the panel is centred vertically in the window (like the confirm);
 * when it does not fit it starts at the margin. No logo. Returns { scrim, panel, heading, status[], buttons[] }.
 */
export function pauseMenuLayout(windowWidth, windowHeight, scale, { mode = 'panel', statusLines = 0, groups = [] } = {}) {
  const P = PAUSE_MENU;
  const s = safeScale(scale);
  const W = fin(windowWidth);
  const H = fin(windowHeight);
  const n = groups.length;
  const breaks = groups.filter((g, i) => i > 0 && g !== groups[i - 1]).length;

  const sideRoom = Math.max(0, W - 2 * P.margin * s);
  const cw = Math.min(P.contentWidth * s, Math.max(0, sideRoom - 2 * P.panelPaddingX * s));
  const padX = P.panelPaddingX * s;

  // The column in whole device px (R13, C# UixPauseMenuLayout.Compute): every vertical size and gap rounded first, the fit
  // check on those, the column ends exactly one padding above the panel's bottom edge.
  const R = roundHalfUp;
  const padY = R(P.panelPaddingY * s);
  const headingH = R(P.headingHeight * s);
  const headingGap = R(P.headingGap * s);
  const statusRowH = R(P.statusHeight * s);
  const statusGap = R(P.statusGap * s);
  const statusButtonsGap = R(P.statusButtonsGap * s);
  const bh = R(P.buttonHeight * s);
  const avail = Math.floor(Math.max(0, H - 2 * P.margin * s));

  const statusH = statusLines > 0 ? statusLines * statusRowH + (statusLines - 1) * statusGap + statusButtonsGap : 0;
  const fixed = 2 * padY + headingH + headingGap + statusH + n * bh;
  let rowGap = R(P.buttonGap * s);
  let groupGap = R(P.groupGap * s);
  const gaps = () => Math.max(0, n - 1) * rowGap + breaks * groupGap;
  if (fixed + gaps() > avail) groupGap = Math.floor(Math.max(0, avail - fixed - Math.max(0, n - 1) * rowGap) / Math.max(1, breaks));
  if (fixed + gaps() > avail) { groupGap = 0; rowGap = Math.max(R(P.minButtonGap * s), Math.floor((avail - fixed) / Math.max(1, n - 1))); }
  const panelH = fixed + gaps();

  // The panel is centred vertically in the window (top on a whole pixel); it starts at the margin when it does not fit.
  const y = R(Math.max(P.margin * s, (H - panelH) / 2));
  const pw = cw + 2 * padX;
  const panel = rect((W - pw) / 2, y, pw, panelH);
  const x = panel.x + padX;
  let cy = panel.y + padY;
  const heading = rect(x, cy, cw, headingH);
  cy += headingH + headingGap;
  const status = [];
  for (let i = 0; i < statusLines; i++) {
    status.push(rect(x, cy, cw, statusRowH));
    cy += statusRowH + (i < statusLines - 1 ? statusGap : statusButtonsGap);
  }
  let groupBreaks = 0;
  const buttons = groups.map((g, i) => {
    if (i > 0 && g !== groups[i - 1]) groupBreaks++;
    return rect(x, cy + i * (bh + rowGap) + groupBreaks * groupGap, cw, bh);
  });
  // 'floating' keeps the same column; the panel rect is still returned (the caller draws no panel then).
  return { scrim: rect(0, 0, W, H), panel, heading, status, buttons, floating: mode !== 'panel' };
}

/**
 * UixPauseConfirmLayout.Compute (window px): the confirm in the same panel family, centred; switch row only for the internet
 * confirm (checkbox). Returns { scrim, panel, title, body, switchRow, cancel, confirm }.
 */
export function pauseConfirmLayout(windowWidth, windowHeight, scale, { checkbox = false } = {}) {
  const P = PAUSE_MENU;
  const K = PAUSE_CONFIRM;
  const s = safeScale(scale);
  const W = fin(windowWidth);
  const H = fin(windowHeight);
  const padX = P.panelPaddingX * s;
  const padY = P.panelPaddingY * s;
  const cw = Math.min(K.contentWidth * s, Math.max(0, W - 2 * P.margin * s - 2 * padX));
  const switchH = checkbox ? K.switchRowHeight * s + K.switchGap * s : 0;
  const ph = 2 * padY + K.titleHeight * s + K.titleGap * s + K.bodyHeight * s + switchH + K.buttonsGap * s + P.buttonHeight * s;
  const pw = cw + 2 * padX;
  const panel = rect((W - pw) / 2, Math.max(P.margin * s, (H - ph) / 2), pw, ph);
  const x = panel.x + padX;
  let y = panel.y + padY;
  const title = rect(x, y, cw, K.titleHeight * s);
  y += K.titleHeight * s + K.titleGap * s;
  const body = rect(x, y, cw, K.bodyHeight * s);
  y += K.bodyHeight * s;
  let switchRow = EMPTY;
  if (checkbox) { y += K.switchGap * s; switchRow = rect(x, y, cw, K.switchRowHeight * s); y += K.switchRowHeight * s; }
  y += K.buttonsGap * s;
  const bw = Math.min(K.buttonWidth * s, (cw - K.buttonsGap * s) / 2);
  return {
    scrim: rect(0, 0, W, H), panel, title, body, switchRow,
    cancel: rect(x, y, bw, P.buttonHeight * s), confirm: rect(x + cw - bw, y, bw, P.buttonHeight * s),
  };
}

const tok = (theme, key) => C.parseHex(theme.colors[key]);

/** UixPauseMenuStyles defaults (hex) for the pause.* classes. */
export function pauseColors(theme) {
  const S = PAUSE_STYLE;
  return {
    scrim: C.toHex(C.multiplyAlpha(tok(theme, 'overlay'), S.scrimAlpha)),
    panelFill: C.toHex(C.multiplyAlpha(tok(theme, 'surface'), S.panelFillAlpha)),
    panelBorder: C.toHex(C.multiplyAlpha(tok(theme, 'border'), S.panelBorderAlpha)),
    heading: C.toHex(tok(theme, 'text')),
    headingShadow: C.toHex(C.multiplyAlpha(tok(theme, 'shadow'), S.headingShadowAlpha)),
    text: C.toHex(tok(theme, 'text')),
    muted: C.toHex(tok(theme, 'text-muted')),
    okIcon: C.toHex(tok(theme, 'success')),
    okFill: C.toHex(C.multiplyAlpha(tok(theme, 'success'), S.statusFillAlpha)),
    warnIcon: C.toHex(tok(theme, 'warning')),
    warnFill: C.toHex(C.multiplyAlpha(tok(theme, 'warning'), S.statusFillAlpha)),
  };
}
