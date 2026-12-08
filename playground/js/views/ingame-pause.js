// In-game pause (escape) menu in the BetterUIX welcome-screen look (approved 2026-12-06, built in C#: PauseMenuPatch; mounted from
// views/interfaces.js). Vanilla: GuiDialogEscapeMenu (VintagestoryLib, internal), composer "escapemenu" built by EscapeMenuHome,
// "escapemenu-confirm" by RequireConfirm. The mock dims the world and the HUD with a scrim (pause.scrim) and shows a translucent
// greeting-box panel (pause.panel) centred in the window (no logo, user decision 2026-12-06), the heading (pause.heading), vanilla's
// hosting lines (pause.status / .ok / .warn) and ornate buttons (button.ornate.adventure) in vanilla's order and groups. Geometry and colours:
// js/ingame-pause-consts.js. Sample data; buttons only report what vanilla would do (Open to LAN / Internet open the confirm).

import { esc, icon, section } from './_html.js';
import { applyOrnateCapShift, loadOrnatePalettes, ornateBtn, ornateShadowVars } from '../ornate.js';
import { MM_SIZES } from './interfaces.js';
import { line } from '../pixel.js';
import {
  PAUSE_CONFIRM, PAUSE_MENU, PAUSE_MOCK, PAUSE_TEXT, pauseButtonGroups, pauseColors, pauseConfirmLayout, pauseMenuLayout, vanillaPauseRows,
} from '../ingame-pause-consts.js';

const CSS_HREF = new URL('../../css/ingame-pause.css', import.meta.url).href;
if (typeof document !== 'undefined' && !document.querySelector('link[data-pm-css]')) {
  const link = document.createElement('link');
  link.rel = 'stylesheet';
  link.href = CSS_HREF;
  link.dataset.pmCss = '';
  document.head.append(link);
}

const FIT_WIDTH = 1180;

// ---------- states ----------

const SCREENS = [
  ['sp', 'Singleplayer, survival'],
  ['spc', 'Singleplayer, creative'],
  ['lan', 'Opened to LAN'],
  ['inet', 'Opened to Internet'],
  ['mp', 'Multiplayer'],
  ['clan', 'Confirm: Open to LAN'],
  ['cinet', 'Confirm: Open to Internet'],
];
const INET_VARIANTS = [['searching', 'Searching'], ['ok', 'Advertised'], ['private', 'Private IP (warning)'], ['failed', 'No UPnP device']];
const LAYOUTS = [['panel', 'Panel (recommended)'], ['floating', 'Floating buttons']];
const MOD_BUTTON = [['off', 'Vanilla buttons only'], ['on', "With another mod's button"]];

/** Per screen: vanilla's flags (GuiDialogEscapeMenu reads game.IsSingleplayer / OpenedToLan / OpenedToInternet / game mode). */
const CONTEXT = {
  sp: { singleplayer: true, lan: false, internet: false, mode: 'survival' },
  spc: { singleplayer: true, lan: false, internet: false, mode: 'creative' },
  lan: { singleplayer: true, lan: true, internet: false, mode: 'survival' },
  inet: { singleplayer: true, lan: true, internet: true, mode: 'survival' },
  mp: { singleplayer: false, lan: false, internet: false, mode: 'survival' },
};

const state = { screen: 'sp', inet: 'searching', layout: 'panel', mod: 'off', size: 0, revealLan: false, revealInet: false };
let lastTheme = null;

const px = (r) => `left:${r.x}px;top:${r.y}px;width:${r.w}px;height:${r.h}px`;
const pill = (key, label, on, attr) => `<button type="button" class="uix-tab" role="tab" aria-selected="${on}" ${attr}="${key}">${esc(label)}</button>`;
const pills = (items, current, attr, cls = '') => `<div class="uix-tabs uix-tabs--pill uix-pm-pills ${cls}"><div class="uix-tabs__list" role="tablist">${items.map(([k, l]) => pill(k, l, k === current, attr)).join('')}</div></div>`;
const fmt = (s, ...args) => args.reduce((t, a, i) => t.replaceAll(`{${i}}`, a), s);
/** Vanilla's VTML link (<a href="revealip">) as a mock link that reveals the address. */
const vtml = (s, which) => s.replace(/<a href="revealip">(.*?)<\/a>/, `<a role="link" tabindex="0" data-pm-reveal="${which}">$1</a>`);

const isConfirm = () => state.screen === 'clan' || state.screen === 'cinet';
const homeOf = (screen) => (screen === 'clan' ? 'sp' : screen === 'cinet' ? 'lan' : screen);

// ---------- hosting lines (vanilla rich texts "hosttext" / "internethosttext" + their hover texts) ----------

/** [{ html, tone: '' | 'ok' | 'warn', tip }] for the current screen. */
function statusLines() {
  const ctx = CONTEXT[state.screen];
  if (!ctx?.lan) return [];
  const T = PAUSE_TEXT;
  const lines = [{
    html: state.revealLan ? esc(fmt(T.hostingLocalAt, PAUSE_MOCK.localIp)) : vtml(T.hostingLocal, 'lan'),
    tone: '', tip: T.spiderGame, key: 'hosttext',
  }];
  if (ctx.internet) {
    const v = state.inet;
    const suffix = v === 'private' ? '...?' : '';
    const hosting = state.revealInet ? esc(fmt(T.hostingInetAt, PAUSE_MOCK.inetIp, suffix)) : vtml(fmt(T.hostingInet, '', suffix), 'inet');
    const line = {
      searching: { html: esc(T.searchingUpnp), tone: '', tip: '' },
      ok: { html: hosting, tone: 'ok', tip: T.advertiseOkTip },
      private: { html: hosting, tone: 'warn', tip: T.natPrivateTip },
      failed: { html: esc(T.inetFailed), tone: 'warn', tip: T.inetFailedTip },
    }[v];
    lines.push({ ...line, key: 'internethosttext' });
  }
  return lines;
}

function statusHtml(r, line, s, colors) {
  const cls = line.tone ? `pause.status.${line.tone}` : 'pause.status';
  const fill = line.tone === 'ok' ? colors.okFill : line.tone === 'warn' ? colors.warnFill : 'transparent';
  const lead = line.tone === 'ok' ? `<span class="uix-pm-status__icon" style="color:${colors.okIcon}">${icon('check-circle', { size: 16 * s })}</span>`
    : line.tone === 'warn' ? `<span class="uix-pm-status__icon" style="color:${colors.warnIcon}">${icon('alert-triangle', { size: 16 * s })}</span>` : '';
  const tip = line.tip ? `<span class="uix-pm-status__tip" title="${esc(line.tip)}" style="color:${colors.muted}">${icon('info', { size: 14 * s })}</span>` : '';
  return `<div class="uix-pm-status${line.tone ? ` is-${line.tone}` : ''}" data-uix-style="${cls}" data-pm-key="${line.key}" title="${esc(line.tip || '')}" `
    + `style="${px(r)};font-size:${PAUSE_MENU.statusFontSize * s}px;color:${colors.text};background:${fill};gap:${6 * s}px;padding:0 ${8 * s}px">`
    + `${lead}<span class="uix-pm-status__text">${line.html}</span>${tip}</div>`;
}

// ---------- the stage ----------

/** A stand-in of the running game: world, hotbar and bars (vanilla keeps rendering the HUD under the escape menu). */
function worldHud(size) {
  const s = size.scale;
  const slot = 46 * s;
  const n = 10;
  const w = n * slot + (n - 1) * 2 * s;
  const x = (size.w - w) / 2;
  const y = size.h - slot - 12 * s;
  const slots = Array.from({ length: n }, (_, i) => `<i class="uix-pm-hud__slot${i === 2 ? ' is-active' : ''}" style="left:${x + i * (slot + 2 * s)}px;top:${y}px;width:${slot}px;height:${slot}px"></i>`).join('');
  const barW = (w - 12 * s) / 2;
  const bars = `<i class="uix-pm-hud__bar is-health" style="left:${x}px;top:${y - 14 * s}px;width:${barW}px;height:${8 * s}px"></i>`
    + `<i class="uix-pm-hud__bar is-hunger" style="left:${x + w - barW}px;top:${y - 14 * s}px;width:${barW}px;height:${8 * s}px"></i>`;
  const cross = `<i class="uix-pm-hud__cross" style="left:${size.w / 2 - 6 * s}px;top:${size.h / 2 - 6 * s}px;width:${12 * s}px;height:${12 * s}px"></i>`;
  return `<div class="uix-pm-world" aria-hidden="true" style="left:0;top:0;width:${size.w}px;height:${size.h}px"></div>${cross}${slots}${bars}`;
}

function ornateAt(r, s, label, report, extra = '') {
  return `<div class="uix-mainmenu__btn" style="${px(r)};--mm-s:${s}">`
    + ornateBtn(label, { palette: 'adventure', size: 'md', attrs: `data-uix-style="button.ornate.adventure" ${extra} data-pm-report="${esc(report)}"` }) + '</div>';
}

const REPORTS = {
  back: 'Back to Game: closes the menu, the game resumes (OnBackToGame)',
  settings: 'Settings: the BetterUIX settings window (ReplaceSettingsWindow) loads into this dialog; its Back returns here (LeaveSettingsMenu -> EscapeMenuHome)',
  guide: 'Survival Guide: closes the menu and opens the handbook at the starter guide (singleplayer stays paused unless noHandbookPause)',
  handbook: 'Command Handbook: closes the menu and opens the command handbook (singleplayer stays paused unless noHandbookPause)',
  leave: 'Save & Leave world: saves and leaves (GuiScreenExitingServer: the restyled "Saving the world..." screen, then the main menu)',
  disconnect: 'Disconnect: leaves the server, back to the main menu (SendLeave, DestroyGameSession)',
  mod: "Another mod's button: drawn in the same look at the place its own bounds give it; its click handler is unchanged",
};

function homeInner(size, colors) {
  const s = size.scale;
  const ctx = { ...CONTEXT[state.screen], modButton: state.mod === 'on' };
  const rows = vanillaPauseRows(ctx);
  const groups = pauseButtonGroups(rows.map((r) => r.y));
  const lines = statusLines();
  const lay = pauseMenuLayout(size.w, size.h, s, { mode: state.layout, statusLines: lines.length, groups });
  let html = `<div class="uix-pm-scrim" data-uix-style="pause.scrim" style="${px(lay.scrim)};background:${colors.scrim}"></div>`;
  if (!lay.floating) {
    html += `<div class="uix-pm-panel" data-uix-style="pause.panel" style="${px(lay.panel)};border-width:${line(1, s)}px;border-color:${colors.panelBorder};background:${colors.panelFill}"></div>`;
  }
  const heading = ctx.singleplayer && !ctx.lan ? PAUSE_TEXT.paused : PAUSE_TEXT.running;
  html += `<div class="uix-pm-heading${lay.floating ? ' is-floating' : ''}" data-uix-style="pause.heading" style="${px(lay.heading)};font-size:${PAUSE_MENU.headingFontSize * s}px;color:${colors.heading};--pm-shadow:${colors.headingShadow};--pm-s:${s}">${esc(heading)}</div>`;
  lines.forEach((line, i) => { html += statusHtml(lay.status[i], line, s, colors); });
  rows.forEach((row, i) => {
    const key = row.key === 'leave' && !ctx.singleplayer ? 'disconnect' : row.key;
    const nav = key === 'lan' ? 'data-pm-go="clan"' : key === 'internet' ? 'data-pm-go="cinet"' : '';
    const report = key === 'lan' || key === 'internet' ? `${row.label}: asks first (RequireConfirm, composer escapemenu-confirm)` : REPORTS[key];
    html += ornateAt(lay.buttons[i], s, row.label, report, nav);
  });
  return html;
}

function confirmInner(size, colors) {
  const s = size.scale;
  const K = PAUSE_CONFIRM;
  const inet = state.screen === 'cinet';
  const lay = pauseConfirmLayout(size.w, size.h, s, { checkbox: inet });
  const T = PAUSE_TEXT;
  let html = `<div class="uix-pm-scrim" data-uix-style="pause.scrim" style="${px(lay.scrim)};background:${colors.scrim}"></div>`
    + `<div class="uix-pm-panel" data-uix-style="pause.panel" style="${px(lay.panel)};border-width:${line(1, s)}px;border-color:${colors.panelBorder};background:${colors.panelFill}"></div>`
    + `<div class="uix-pm-heading is-left" data-uix-style="pause.heading" style="${px(lay.title)};font-size:${K.titleFontSize * s}px;color:${colors.heading}">${esc(T.pleaseConfirm)}</div>`
    + `<div class="uix-pm-body" data-uix-style="pause.body" style="${px(lay.body)};font-size:${K.bodyFontSize * s}px;line-height:${K.bodyLineHeight * s}px;color:${colors.text}">${esc(inet ? T.confirmInternet : T.confirmLan)}</div>`;
  if (inet) {
    html += `<label class="uix-pm-switchrow" style="${px(lay.switchRow)};gap:${12 * s}px;font-size:${K.bodyFontSize * s}px;color:${colors.text}">`
      + `<span class="uix-pm-switch" style="--mm-s:${s}"><input type="checkbox" role="switch" class="uix-switch" data-uix-style="switch.checked" data-pm-key="switch" checked aria-label="${esc(T.advertise)}"></span>`
      + `<span>${esc(T.advertise)}</span></label>`;
  }
  html += ornateAt(lay.cancel, s, T.cancel, 'Cancel: back to the pause menu (OnCancel -> EscapeMenuHome)', `data-pm-go="${homeOf(state.screen)}"`)
    + ornateAt(lay.confirm, s, T.confirm, inet
      ? 'Confirm: /upnp 1 and /serverconfig advertise (switch); the menu shows the internet hosting line'
      : 'Confirm: /allowlan 1, the game keeps running; the menu shows the LAN hosting line', `data-pm-go="${inet ? 'inet' : 'lan'}"`);
  return html;
}

function controls() {
  const sub = state.screen === 'inet' ? pills(INET_VARIANTS, state.inet, 'data-pm-inet', 'is-sub') : '';
  return `${pills(SCREENS, state.screen, 'data-pm-screen')}<div class="uix-pm-subbar">${sub}`
    + `${pills(LAYOUTS, state.layout, 'data-pm-layout', 'is-sub')}${pills(MOD_BUTTON, state.mod, 'data-pm-mod', 'is-sub')}`
    + `${pills(MM_SIZES.map((z, i) => [String(i), z.label]), String(state.size), 'data-pm-size', 'is-sub')}</div>`;
}

const CAPTIONS = {
  sp: 'Singleplayer survival (heading "Game is now Paused"; vanilla pauses the game while the menu is open). Groups as vanilla spaces them: Back to Game + Settings, then Open to LAN + Survival Guide, then Save &amp; Leave world. Open to LAN asks first.',
  spc: 'Singleplayer creative: Command Handbook instead of Survival Guide (spectator / guest mode shows neither).',
  lan: 'Opened to LAN: the game keeps running ("Game is still running"); vanilla\'s rich text "hosttext" (click to reveal the ip; its hover text warns about several network cards, shown as the info tooltip) sits over the buttons; Open to LAN becomes Open to Internet.',
  inet: 'Opened to Internet: a second line ("internethosttext") follows the UPnP search and the master-server result. Vanilla tints that line yellow or green; the mock keeps the text colour and adds a success / warning icon and a faint fill (pause.status.ok / .warn), with vanilla\'s hover text as the tooltip.',
  mp: 'Multiplayer: "Game is still running", no LAN / Internet button, Disconnect instead of Save &amp; Leave world.',
  clan: 'RequireConfirm (composer "escapemenu-confirm") for Open to LAN, in the same panel family: Please Confirm, vanilla\'s text, Cancel left, Confirm right.',
  cinet: 'RequireConfirm for Open to Internet: the advertise switch (vanilla key "switch", on by default; OnConfirm reads it, so it stays a vanilla GuiElementSwitch, drawn by the RestyleSwitches look).',
};

function demo() {
  const size = MM_SIZES[state.size];
  const fit = Math.min(1, FIT_WIDTH / size.w);
  const colors = pauseColors(lastTheme);
  const inner = worldHud(size) + (isConfirm() ? confirmInner(size, colors) : homeInner(size, colors));
  return `<figure class="uix-iface-item uix-pm-demo" data-pm-demo><figcaption>${CAPTIONS[state.screen]}</figcaption>${controls()}`
    + `<div class="uix-mainmenu-frame" data-pm-frame data-w="${size.w}" data-h="${size.h}" style="width:${size.w * fit}px;height:${size.h * fit}px">`
    + `<div class="uix-mainmenu uix-pm-stage" data-pm-stage tabindex="-1" title="Escape: Back to Game (confirm: Cancel)" style="width:${size.w}px;height:${size.h}px;transform:scale(${fit});${ornateShadowVars(lastTheme)}">`
    + `${inner}</div></div></figure>`;
}

const NOTES = '<ul class="uix-pm-notes">'
  + '<li><b>Repaint in place:</b> vanilla\'s GuiDialogEscapeMenu stays (draw order 0.89, Escape hotkey "escapemenudialog", pause / resume, CaptureAllInputs). Its composer is rebuilt under the same code with vanilla\'s heading, rich texts (keys "hosttext" / "internethosttext", read by revealLocalIp / revealInetIp) and button handlers; buttons come from vanilla\'s composed list, so another mod\'s button appears in the same look at its own place.</li>'
  + '<li><b>Scrim:</b> the theme overlay over the world and the HUD (pause.scrim); vanilla has none. Clicks on it do nothing (vanilla: no click-outside-to-close).</li>'
  + '<li><b>No logo</b> (user decision 2026-12-06): the panel is centred vertically in the window (like the confirm); when it does not fit it starts at the margin.</li>'
  + '<li><b>Buttons:</b> ornate Md (button.ornate.adventure) at the panel\'s content width; vanilla\'s group spacing kept (a step larger than vanilla\'s tight 40 starts a group).</li>'
  + '</ul>';

export function pauseMenuSection(theme) {
  lastTheme = theme;
  return section('In-game pause menu (UixPauseMenuLayout / UixPauseMenuStyles; approved, built)',
    'Approved 2026-12-06 with the recommendations (panel, scrim, vanilla order; config key RestylePauseMenu; logo removed 2026-12-06): the Escape menu in a world (vanilla GuiDialogEscapeMenu) in the welcome-screen family. The world and the HUD are dimmed by a scrim (pause.scrim); a translucent greeting-box panel (pause.panel), centred in the window, holds the heading (pause.heading), vanilla\'s hosting lines (pause.status, .ok, .warn) and the buttons as ornate buttons (button.ornate.adventure) in vanilla\'s order and groups. Every vanilla action is kept; Open to LAN / Internet open the confirm in the same family (pause.body). Pick a state, the layout (panel or floating buttons), another mod\'s button and the window size. Pick any part with the Style exporter.',
    `<div class="uix-iface-row" data-pm-root>${demo()}</div>${NOTES}`);
}

// ---------- wiring ----------

export function wirePauseMenu(root, report) {
  const host = () => root.querySelector('[data-pm-root]');
  const say = (t) => report(`Pause menu: ${t} (preview only)`);
  const fit = () => {
    const h = host();
    const frame = h?.querySelector('[data-pm-frame]');
    const stage = frame?.querySelector('[data-pm-stage]');
    if (!frame || !stage) return;
    const w = Number(frame.dataset.w);
    const hh = Number(frame.dataset.h);
    const k = Math.min(1, Math.max(0.2, (h.clientWidth - 8) / w));
    frame.style.width = `${w * k}px`;
    frame.style.height = `${hh * k}px`;
    stage.style.transform = `scale(${k})`;
  };
  const rerender = (focusStage = false) => {
    const h = host();
    if (!h || !lastTheme) return;
    h.innerHTML = demo();
    fit();
    applyOrnateCapShift(h);
    if (focusStage) h.querySelector('[data-pm-stage]')?.focus({ preventScroll: true });
  };
  const go = (screen) => {
    state.screen = screen;
    if (screen === 'sp' || screen === 'spc' || screen === 'mp') { state.revealLan = false; state.revealInet = false; }
    if (screen === 'inet') state.revealInet = false;
  };

  const h0 = host();
  if (h0 && typeof ResizeObserver !== 'undefined') new ResizeObserver(fit).observe(h0);
  fit();
  loadOrnatePalettes().then(() => { if (root.isConnected) applyOrnateCapShift(host()); }).catch(() => {});

  root.addEventListener('click', (e) => {
    if (!e.target.closest('[data-pm-demo]')) return;
    const t = (sel) => e.target.closest(sel);
    let el;
    if ((el = t('[data-pm-screen]'))) { go(el.dataset.pmScreen); rerender(); return; }
    if ((el = t('[data-pm-inet]'))) { state.inet = el.dataset.pmInet; state.revealInet = false; rerender(); return; }
    if ((el = t('[data-pm-layout]'))) { state.layout = el.dataset.pmLayout; rerender(); return; }
    if ((el = t('[data-pm-mod]'))) { state.mod = el.dataset.pmMod; rerender(); return; }
    if ((el = t('[data-pm-size]'))) { state.size = Number(el.dataset.pmSize); rerender(); return; }
    if ((el = t('[data-pm-reveal]'))) {
      e.preventDefault();
      if (el.dataset.pmReveal === 'lan') state.revealLan = true; else state.revealInet = true;
      say(`reveal ${el.dataset.pmReveal === 'lan' ? 'local' : 'internet'} ip (vanilla SetNewText on the rich text)`);
      rerender();
      return;
    }
    if ((el = t('[data-pm-report]'))) {
      say(el.dataset.pmReport);
      const target = el.dataset.pmGo;
      if (target) {
        if (target === 'inet') state.inet = 'searching';
        go(target);
        rerender(true);
      }
    }
  });
  root.addEventListener('keydown', (e) => {
    if (e.key !== 'Escape' || !e.target.closest?.('[data-pm-stage]')) return;
    e.preventDefault();
    if (isConfirm()) {
      go(homeOf(state.screen));
      say('Escape on the confirm: Cancel, back to the pause menu (recommended; vanilla closes the whole menu)');
      rerender(true);
    } else {
      say('Escape: Back to Game (vanilla closes the menu)');
    }
  });
}

/** Style classes of UixPauseMenuStyles (registered in UixStyleRegistry; for the exporter). Reused: button.ornate.adventure, switch.checked. */
export const PAUSE_STYLE_CLASSES = ['pause.scrim', 'pause.panel', 'pause.heading', 'pause.status', 'pause.status.ok', 'pause.status.warn', 'pause.body'];
