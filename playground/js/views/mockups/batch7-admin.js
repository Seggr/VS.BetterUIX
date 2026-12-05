// Batch 7 - creative / admin / dev (vanilla-windows-inventory.md). Default export: array of window specs (format: see
// batch2-hud.js / the mockups hand-over). Contents follow the decompiled 1.22.7 composers (VSSurvivalMod, VintagestoryLib,
// VSCreativeMod via ilspycmd) and the GuiJsonDialog assets (survival/dialog/tpmanager.json, creative/dialog/worldedit-*);
// strings are the real English lang entries or the hardcoded vanilla literals. Window children use WINDOW coordinates.
// (The creative inventory is mocked up in batch4-core.js.) Skipped by the inventory: transform / selection box editors,
// tick profiler, debug screen, HudNotMinecraft, HudEntityNameTags, HudDropItem.

import * as K from './kit.js';
import { btn, number as numberHtml, search as searchHtml, select as selectHtml } from '../_html.js';

const { rect, esc } = K;
const P = K.SHELL.padding;
const TOP = K.SHELL.contentTop;
const IP = K.SHELL.insetPadding;
const SB_GAP = K.I.SLOT_GRID_DIALOG.scrollbarGap;
const SB_W = K.I.SLOT_GRID_DIALOG.scrollbarWidth;
/** Form rhythm of the converted dialogs (UixWaypointDialogLayout: row gap 10, label gap 6, button width 100). */
const GAP = 10;
const LGAP = 6;
const BTN_MIN = 100;

// New gap element this batch needs (label shown on the card; promote into kit.js GAPS).
K.GAPS.hotkeyinput ??= 'UixHotkeyInput (captures a key combination, HotkeyCapturer)';

export const css = `
.mk-b7-num { align-items: stretch; }
.mk-b7-num > .uix-input-group { flex: 1; min-width: 0; }
.mk-b7-num > .uix-input-group > input { min-width: 0; width: 100%; }
.mk-b7-numfield { text-align: center; font-variant-numeric: tabular-nums; padding: 0 4px; }
.mk-b7-tip { cursor: help; text-decoration: underline dotted color-mix(in srgb, var(--uix-color-text-muted) 70%, transparent); text-underline-offset: 3px; }
.mk-b7-hotkey { display: flex; align-items: center; gap: 4px; cursor: pointer; }
.mk-b7-hotkey .mk-kbd { font-size: var(--uix-text-xs); }
.mk-b7-rows { position: absolute; inset: 0; padding: ${IP}px; overflow: hidden; display: flex; flex-direction: column; gap: 1px; }
.mk-b7-row { flex: none; display: flex; align-items: center; gap: 8px; height: 28px; padding: 0 8px; border-radius: var(--uix-radius-sm); font-size: var(--uix-text-sm); white-space: nowrap; cursor: pointer; }
.mk-b7-row:hover { background: color-mix(in srgb, var(--uix-color-surface-raised) 70%, transparent); }
.mk-b7-row[aria-selected="true"] { background: color-mix(in srgb, var(--uix-color-primary) 16%, transparent); box-shadow: inset 3px 0 0 var(--uix-color-primary); }
.mk-b7-row > b { font-family: var(--uix-font-family-medium); font-weight: normal; overflow: hidden; text-overflow: ellipsis; flex: none; }
.mk-b7-row > span { color: var(--uix-color-text-muted); overflow: hidden; text-overflow: ellipsis; }
.mk-b7-status { display: flex; align-items: center; gap: 6px; padding: 0 8px; font-size: var(--uix-text-sm); color: var(--uix-color-success); }
.mk-b7-status .uix-icon { flex: none; }
.mk-b7-tool { width: 100%; height: 100%; min-width: 0; padding: 0; }
.mk-b7-tool[aria-pressed="true"] { background: color-mix(in srgb, var(--uix-color-primary) 22%, transparent); border-color: var(--uix-color-primary); color: var(--uix-color-text); }
.mk-b7-flip .uix-icon { transform: scaleX(-1); }
.mk-b7-col { display: flex; flex-direction: column; gap: var(--uix-space-4); width: max-content; }
.mk-b7-total { display: flex; align-items: center; justify-content: center; font-size: var(--uix-text-sm); font-variant-numeric: tabular-nums; }
.mk-b7-total.is-over { color: var(--uix-color-warning); }
.mk-b7-toggle[aria-pressed="true"] { background: color-mix(in srgb, var(--uix-color-primary) 22%, transparent); border-color: var(--uix-color-primary); }
.mk-b7-rich { overflow: hidden; }
.mk-b7-rich h5 { margin: 0 0 8px; font-family: var(--uix-font-heading); font-size: var(--uix-text-xl); font-weight: var(--uix-weight-heading); }
.mk-b7-rich p { margin: 0 0 6px; }
.mk-b7-rich code { font-family: var(--uix-font-family-medium); color: var(--uix-color-primary); }
`;

// ---------- local helpers (candidates for the kit) ----------

const ch = () => K.controlHeight();
const lh = () => K.lineHeight('sm');
const place = (r, inner, cls = '') => `<div class="mk-place ${cls}" style="${K.px(r)}">${inner}</div>`;

/** Greedy word wrap with the theme's sm font: number of lines text needs at width w. */
function lineCount(text, w) {
  const words = String(text).split(/\s+/);
  let lines = 1;
  let cur = '';
  for (const word of words) {
    const next = cur ? `${cur} ${word}` : word;
    if (cur && K.measure(next, K.fonts().sm) > w) { lines++; cur = word; } else cur = next;
  }
  return lines;
}

/** Label (UixLabel sm) at (x, y), w wide; wraps (height from lineCount) unless nowrap; tip = hover text (UixTooltip). */
function label(x, y, w, text, { tip = '', muted = false, nowrap = false } = {}) {
  const h = (nowrap ? 1 : lineCount(text, w)) * lh();
  const cls = ['mk-text', muted && 'mk-text--muted', nowrap && 'mk-text--nowrap', tip && 'mk-b7-tip'].filter(Boolean).join(' ');
  return { html: `<p class="${cls}" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px;font-size:var(--uix-text-sm)"${tip ? ` data-tooltip="${esc(tip)}"` : ''}>${esc(text)}</p>`, h };
}

/** Label vertically centred on a control row at y. */
const rowLabel = (x, y, w, text, opts) => label(x, y + Math.round((ch() - lh()) / 2), w, text, { nowrap: true, ...opts }).html;

/** UixNumberInput at r: stepper group when there is room (>= 120), else the bare numeric field. */
function num(r, value, name = 'Number') {
  return r.w >= 120
    ? place(r, numberHtml({ label: name, value }), 'mk-b7-num')
    : `<input class="uix-input mk-abs mk-b7-numfield" style="${K.px(r)}" value="${esc(value)}" inputmode="decimal" aria-label="${esc(name)}">`;
}

/** UixSwitch without a label (vanilla AddSwitch(null, ...)) centred in r. */
const bareSwitch = (r, on, name) => place(r, `<input type="checkbox" role="switch" class="uix-switch" aria-label="${esc(name)}"${on ? ' checked' : ''} style="align-self:center">`);

/** Button width for a label (theme base font + padding), at least BTN_MIN. */
const bw = (text, min = BTN_MIN) => Math.max(min, Math.ceil(K.measure(text, K.fonts().base)) + 36);
/** Small button width (sm font + padding), for the dense dev button rows. */
const bwSm = (text) => Math.ceil(K.measure(text, K.fonts().sm)) + 26;
/** Width of a UixSwitch row (36 switch + gap + base-size label). */
const swW = (text) => Math.ceil(K.measure(text, K.fonts().base)) + 60;

/**
 * Footer button row at y over the content width: left buttons from x0, right buttons ending at x0 + w, centre buttons
 * centred. Items: [label, variant, report].
 */
function footer(x0, y, w, { left = [], center = [], right = [] } = {}) {
  let html = '';
  let x = x0;
  for (const [t, v = 'outline', rep] of left) { const bwid = bw(t); html += K.button(rect(x, y, bwid, ch()), t, { variant: v, report: rep ?? t }); x += bwid + 8; }
  x = x0 + w;
  for (const [t, v = 'primary', rep] of [...right].reverse()) { const bwid = bw(t); x -= bwid; html += K.button(rect(x, y, bwid, ch()), t, { variant: v, report: rep ?? t }); x -= 8; }
  const cw = center.reduce((s, [t]) => s + bw(t) + 8, -8);
  x = x0 + Math.round((w - cw) / 2);
  for (const [t, v = 'outline', rep] of center) { const bwid = bw(t); html += K.button(rect(x, y, bwid, ch()), t, { variant: v, report: rep ?? t }); x += bwid + 8; }
  return html;
}

/** UixTextArea (commands, vanilla 16 px TextInput font) with the vertical scrollbar lane right of it. */
const commandArea = (x, y, w, h, value, { fraction = 1, name = 'Commands' } = {}) =>
  K.textarea(rect(x, y, w - SB_GAP - SB_W, h), value, { label: name }) + K.scrollbar(rect(x + w - SB_W, y, SB_W, h), fraction);

/** Scrolling list in a UixPanel inset (w includes the scrollbar lane); rows = HTML of .mk-b7-row items. */
const listInset = (x, y, w, h, rows, { fraction = 1, position = 0 } = {}) =>
  K.inset(rect(x, y, w - SB_GAP - SB_W, h), `<div class="mk-b7-rows" role="listbox">${rows}</div>`) + K.scrollbar(rect(x + w - SB_W, y, SB_W, h), fraction, position);

/** Two-column cell row (ActivityCellEntry: title column + detail column). */
const cellRow = (title, detail, { selected = false, titleWidth = 150 } = {}) =>
  `<div class="mk-b7-row" role="option" aria-selected="${selected}" data-report="${esc(title)}"><b style="width:${titleWidth}px">${esc(title)}</b><span>${esc(detail)}</span></div>`;

/** Window at its own position (for HUD screens: a positioned wrapper in screen coordinates). */
const at = (x, y, html) => `<div class="mk-abs" style="left:${x}px;top:${y}px">${html}</div>`;

/** Select options from [value, label] pairs. */
const opts = (pairs) => pairs.map(([value, lab]) => ({ value: String(value), label: lab }));

/**
 * GuiJsonDialog row layout (ComposeDialog / ComposeElement): per element an optional inline label (measured text + 1,
 * then 8 gap) and the control in the rest of the element width; elements advance by width + 20 (+ paddingLeft); rows
 * stack at the control height (+ 8). Element: { type, width, label, tip, value, options, text, icon, variant, on }.
 * Returns { html, w, h } in content coordinates (x0, y0 = top-left of the content).
 */
function jsonRows(rows, x0, y0) {
  const c = ch();
  let y = y0;
  let maxX = x0;
  let html = '';
  for (const row of rows) {
    let x = x0;
    for (const el of row) {
      x += el.paddingLeft ?? 0;
      let lw = 0;
      if (el.label) {
        lw = Math.ceil(K.measure(el.label, K.fonts().sm)) + 1;
        html += rowLabel(x, y, lw + 4, el.label, { tip: el.tip });
        lw += 8;
      }
      const w = Math.max(el.width - lw, el.icon ? c : 0, el.type === 'switch' ? K.I.FORM_SWITCH.switchWidth + 4 : 0);
      const r = rect(x + lw, y, w, c);
      const name = el.label ?? el.text ?? el.tip ?? el.type;
      if (el.type === 'input') html += K.input(r, el.value ?? '', { label: name });
      else if (el.type === 'numberinput') html += num(r, el.value ?? '', name);
      else if (el.type === 'select') html += K.dropdown(r, name, el.options, el.value);
      else if (el.type === 'switch') html += bareSwitch(r, el.on, name);
      else if (el.type === 'button') {
        html += el.icon
          ? place(r, btn('', { variant: 'outline', iconName: el.icon, cls: `mk-b7-tool${el.flip ? ' mk-b7-flip' : ''}`, attrs: `aria-label="${esc(el.tip)}" data-tooltip="${esc(el.tip)}" data-report="${esc(el.tip)}"` }))
          : K.button(r, el.text, { variant: el.variant ?? 'secondary', report: el.text });
      }
      x += lw + w + 20;
      maxX = Math.max(maxX, x - 20);
    }
    y += c + 8;
  }
  return { html, w: maxX - x0, h: y - 8 - y0 };
}

// ---------- GuiDialogMacroEditor ----------

const MACROS = [
  { name: 'Morning setup', icon: 'sun', keys: ['Ctrl', 'M'], commands: '/time set morning\n/weather setprecip 0\n/gamemode survival\n/heal' },
  { name: 'Clear weather', icon: 'droplet', keys: ['Ctrl', 'W'], commands: '/weather set clear\n/weather setprecip 0' },
  { name: 'Build mode', icon: 'hammer', keys: ['Ctrl', 'B'], commands: '/gamemode creative\n/time stop\n/we on' },
  { name: 'Home', icon: 'home', keys: [], commands: '/tp 512000 120 512000' },
  { name: 'Starter kit', icon: 'folder', keys: ['Alt', 'K'], commands: '/giveitem pickaxe-copper 1\n/giveitem axe-copper 1\n/giveblock torch-basic-lit-up 16' },
];

function hotkeyBox(r, keys) {
  const caps = keys.length ? keys.map((k) => K.kbd(k)).join('<span class="mk-plus">+</span>') : '<span class="mk-text--muted">Click to set</span>';
  return `<div class="uix-input mk-abs mk-b7-hotkey" style="${K.px(r)}" tabindex="0" role="button" aria-label="Hotkey" data-tooltip="Click, then press the key combination">${caps}</div>`;
}

function macroEditor() {
  const panel = K.slotPanel(P, TOP, 8, 2, MACROS.map((m) => [{ name: m.name, icon: m.icon }]), { selected: 0 });
  const cw = panel.w;
  const half = Math.floor((cw - GAP) / 2);
  const hx = P + cw - half;
  const m = MACROS[0];
  let y = TOP + panel.h + GAP;
  let body = panel.html + label(P, y, half, 'Name', { nowrap: true }).html + label(hx, y, half, 'Hotkey', { nowrap: true }).html;
  y += lh() + LGAP;
  body += K.input(rect(P, y, half, ch()), m.name, { label: 'Name' }) + hotkeyBox(rect(hx, y, half, ch()), m.keys);
  y += ch() + GAP;
  body += label(P, y, cw, 'Commands', { nowrap: true }).html;
  y += lh() + LGAP;
  body += commandArea(P, y, cw, 120, m.commands);
  y += 120 + GAP;
  body += footer(P, y, cw, { left: [['Delete', 'outline', 'Macro: Delete']], right: [['Save', 'primary', 'Macro: Save']] });
  const s = K.shellSize(cw, y + ch() - TOP);
  return `<div class="mk-b7-macro">${K.win({ w: s.w, h: s.h, title: 'Macro Editor', body })}</div>`;
}

function mountMacroEditor(card, report) {
  const slots = [...card.querySelectorAll('.mk-b7-macro .uix-slot')];
  const nameEl = card.querySelector('.mk-b7-macro input.uix-input');
  const area = card.querySelector('.mk-b7-macro textarea');
  slots.forEach((el, i) => el.addEventListener('click', () => {
    slots.forEach((s) => s.classList.toggle('is-selected', s === el));
    const m = MACROS[i];
    nameEl.value = m?.name ?? '';
    area.value = m?.commands ?? '';
    const hk = card.querySelector('.mk-b7-hotkey');
    hk.outerHTML = hotkeyBox({ x: hk.offsetLeft, y: hk.offsetTop, w: hk.offsetWidth, h: hk.offsetHeight }, m?.keys ?? []);
    report(`Macro slot ${i + 1}${m ? `: ${m.name}` : ' (empty)'}`);
  }));
}

// ---------- GuiDialogCommandHandbook (GuiDialogHandbook overview / detail) ----------

const CMD_TABS = ['All', 'Server Commands', 'Client Commands'];
const COMMANDS = ['/announce', '/ban', '/clearinv', '/debug', '/emote', '/entity', '/gamemode', '/gamerule', '/giveblock', '/giveitem', '/help', '/kick', '/land', '/list', '/me', '/op', '/player', '/time', '/tp', '/weather', '/wgen', '/whitelist',
  '.cfgload', '.clientconfig', '.debug', '.errorreporter', '.reload', '.zfar'];
const NAV_W = 160;
const LIST_W = 500;
/** GuiDialogHandbook.listHeight. */
const LIST_H = 500;

function handbookFrame(body, footerHtml, { tab = 0 } = {}) {
  const mainX = P + NAV_W + GAP;
  const mainW = LIST_W + 2 * IP + SB_GAP + SB_W;
  const cw = NAV_W + GAP + mainW;
  const listY = TOP + ch() + GAP;
  const footY = listY + LIST_H + GAP;
  const nav = K.tabs(rect(P, TOP, NAV_W, LIST_H + ch() + GAP), CMD_TABS, { active: tab, vertical: true });
  const s = K.shellSize(cw, footY + ch() - TOP);
  return K.win({ w: s.w, h: s.h, title: 'Commands Handbook', body: nav + body({ mainX, mainW, listY }) + footerHtml({ mainX, mainW, footY }) });
}

const pauseToggle = (r) => place(r, btn('Pause game', { variant: 'outline', size: 'sm', cls: 'mk-b7-toggle', attrs: 'aria-pressed="false" data-toggle-pressed data-report="Pause game" style="width:100%;height:100%"' }));

function commandHandbook() {
  return handbookFrame(({ mainX, mainW, listY }) => {
    const pw = bw('Pause game', 110);
    const rows = COMMANDS.map((c, i) => `<div class="mk-b7-row" role="option" aria-selected="${i === 6}" data-report="Open ${c}">${esc(c)}</div>`).join('');
    return place(rect(mainX, TOP, 300, ch()), searchHtml({ placeholder: 'Search...' }))
      + pauseToggle(rect(mainX + mainW - pw, TOP + 4, pw, ch() - 8))
      + listInset(mainX, listY, mainW, LIST_H, rows, { fraction: 17 / COMMANDS.length });
  }, ({ mainX, mainW, footY }) => footer(mainX, footY, mainW, { left: [['Back', 'outline', 'Handbook: Back']], right: [['Close Handbook', 'primary']] }));
}

function commandHandbookDetail() {
  const subs = [
    ['/time stop', 'Stop passage of time and time affected processes'],
    ['/time resume', 'Resume passage of time and time affected processes'],
    ['/time speed [speed]', 'Get/Set speed of time passage. Not recommended for normal gameplay! If you want longer days, use /time calendarspeedmul'],
    ['/time set &lt;24 hour format or word&gt;', 'Fast forward to a time of day. Word: lunch, day, night, latenight, morning, latemorning, sunrise, sunset, afternoon, midnight, witchinghour'],
    ['/time setmonth &lt;month&gt;', 'Fast forward to a given month (jan - dec)'],
    ['/time add &lt;amount&gt; [span]', 'Fast forward by given time span (minutes, hours, days, months, years)'],
    ['/time calendarspeedmul [value]', 'Alias csm. Determines the relationship between in-game time and real-world time.'],
    ['/time hoursperday [value]', 'Determines how many hours a day has.'],
  ];
  const text = `<h5>/time</h5><p>Get or set world time or time speed</p><p><strong>Subcommands:</strong></p>${subs.map(([c, d]) => `<p><code>${c}</code><br><span class="mk-text--muted">${d}</span></p>`).join('')}`;
  return handbookFrame(({ mainX, mainW, listY }) => place(rect(mainX, TOP, 300, ch()), searchHtml({ placeholder: 'Search...', value: 'time' }))
    + K.inset(rect(mainX, listY, mainW - SB_GAP - SB_W, LIST_H), K.richText(rect(IP + 6, IP + 4, LIST_W - 12, LIST_H - 2 * IP - 8), text).replace('mk-rich ', 'mk-rich mk-b7-rich '))
    + K.scrollbar(rect(mainX + mainW - SB_W, listY, SB_W, LIST_H), 0.8),
  ({ mainX, mainW, footY }) => footer(mainX, footY, mainW, { left: [['Back', 'outline', 'Handbook: Back']], center: [['Overview', 'outline', 'Handbook: Overview']], right: [['Close', 'primary', 'Handbook: Close']] }), { tab: 1 });
}

// ---------- Command block editors (GuiDialogBlockEntityCommand / Conditional / Ticker) ----------

function commandBlock() {
  const cw = 700; // vanilla content width
  let y = TOP;
  let body = label(P, y, cw, 'Commands', { nowrap: true }).html;
  y += lh() + LGAP;
  body += commandArea(P, y, cw, 200, '/time set day\n/weather set clear\n/announce The arena opens in 5 minutes!\n/tp p[name=Lisbeth] 512040 121 511960\n/giveitem gear-temporal 1 p[name=Lisbeth]', { fraction: 1 });
  y += 200 + GAP;
  const sw = swW('Execute silently');
  body += K.switchRow(rect(P, y, sw, ch()), 'Execute silently', true);
  const cp = bw('Copy to clipboard');
  body += K.button(rect(P + cw - cp, y, cp, ch()), 'Copy to clipboard', { variant: 'ghost', iconName: 'copy', report: 'Command: Copy to clipboard' });
  y += ch() + GAP + 6;
  body += K.divider(P, y - GAP / 2 - 3, cw) + footer(P, y, cw, { left: [['Cancel', 'outline', 'Command: Cancel']], right: [['Save', 'primary', 'Command: Save']] });
  const s = K.shellSize(cw, y + ch() - TOP);
  return K.win({ w: s.w, h: s.h, title: 'Command editor', body });
}

const LATCH_TIP = 'If latching is enabled, a repeatedly ticked Conditional Block only activates neibouring Command Block once, each time the condition changes';

function conditional() {
  const cw = 600;
  let y = TOP;
  let body = label(P, y, cw, 'Condition (e.g. e[type=gazelle,range=10])', { nowrap: true }).html;
  y += lh() + LGAP;
  body += commandArea(P, y, cw, 80, 'e[type=wolf-eurasian*,range=16,alive=true]');
  y += 80 + GAP;
  body += label(P, y, cw, 'Condition syntax status', { nowrap: true }).html;
  y += lh() + LGAP;
  body += K.inset(rect(P, y, cw, 30), `<div class="mk-b7-status mk-abs" style="inset:0">${K.icon('check-circle', { size: 14 })}<span>Ok</span></div>`);
  y += 30 + GAP;
  const sw = swW('Latching');
  body += K.switchRow(rect(P, y, sw, ch()), 'Latching', false)
    + `<span class="mk-abs mk-text--muted" style="left:${P + sw + 4}px;top:${y + (ch() - 16) / 2}px;width:16px;height:16px;display:grid;cursor:help" data-tooltip="${esc(LATCH_TIP)}">${K.icon('info', { size: 16 })}</span>`;
  const cp = bw('Copy to clipboard');
  body += K.button(rect(P + cw - cp, y, cp, ch()), 'Copy to clipboard', { variant: 'ghost', iconName: 'copy', report: 'Conditional: Copy to clipboard' });
  y += ch() + GAP + 6;
  body += K.divider(P, y - GAP / 2 - 3, cw) + footer(P, y, cw, { left: [['Cancel', 'outline', 'Conditional: Cancel']], right: [['Save', 'primary', 'Conditional: Save']] });
  const s = K.shellSize(cw, y + ch() - TOP);
  return K.win({ w: s.w, h: s.h, title: 'Conditional editor', body });
}

function ticker() {
  const cw = 400;
  const y = TOP;
  const lw = Math.ceil(K.measure('Timer (ms)', K.fonts().sm)) + 12;
  const sw = swW('Active');
  const body = rowLabel(P, y, lw, 'Timer (ms)') + num(rect(P + lw, y, 130, ch()), 2000, 'Timer (ms)')
    + K.switchRow(rect(P + cw - sw, y, sw, ch()), 'Active', true)
    + footer(P, y + ch() + GAP + 6, cw, { left: [['Cancel', 'outline', 'Ticker: Cancel']], right: [['Save', 'primary', 'Ticker: Save']] });
  const s = K.shellSize(cw, 2 * ch() + GAP + 6);
  return K.win({ w: s.w, h: s.h, title: 'Ticker Block', body });
}

// ---------- GuiDialogSpawner ----------

const CREATURES = opts([['wolf-eurasian-adult-male', 'Wolf (male)'], ['wolf-eurasian-adult-female', 'Wolf (female)'], ['fox-red-adult-male', 'Fox (male)'], ['fox-red-adult-female', 'Fox (female)'],
  ['sheep-mouflon-adult-male', 'Mouflon ram'], ['sheep-mouflon-adult-female', 'Mouflon ewe'], ['chicken-rooster', 'Rooster'], ['drifter-normal', 'Drifter']]);
const RANGE_MODES = opts([[0, 'Ignore player'], [1, 'Spawn only when player is within minum range'], [2, 'Spawn only when player is outside maximum range'], [3, 'Spawn only when player is outside minimum range but within maximum range']]);
const CLIMATE_MODES = opts([[0, 'Ignore climate conditions'], [1, 'Season affected climate conditions'], [2, 'Worldgen climate values']]);

/** Row of short-labelled number inputs ("X1 [ ] Y1 [ ] Z1 [ ]") over w. */
function numRow(x, y, w, cells) {
  const gap = 12;
  const cell = (w - gap * (cells.length - 1)) / cells.length;
  return cells.map(([name, value], i) => {
    const cx = Math.round(x + i * (cell + gap));
    const lw = Math.ceil(K.measure(name, K.fonts().sm)) + 6;
    return rowLabel(cx, y, lw, name) + num(rect(cx + lw, y, Math.floor(cell - lw), ch()), value, name);
  }).join('');
}

/** Stacked field: label (wrapping) above the control; returns { html, y } with y below the row gap. */
function field(x, y, w, text, control, { cw = w } = {}) {
  const l = label(x, y, w, text);
  return { html: l.html + control(rect(x, y + l.h + LGAP, cw, ch())), y: y + l.h + LGAP + ch() + GAP };
}

/** Two stacked fields side by side (label pairs share the row). */
function fieldPair(x, y, w, a, b) {
  const half = (w - 20) / 2;
  const fa = field(x, y, half, a[0], a[1]);
  const fb = field(x + half + 20, y, half, b[0], b[1]);
  return { html: fa.html + fb.html, y: Math.max(fa.y, fb.y) };
}

function spawner() {
  const colW = 400; // vanilla content width
  const lx = P;
  const rx = P + colW + 20;
  let html = '';
  let f;
  // Left column: what and where.
  let ly = TOP;
  f = field(lx, ly, colW, 'Entities to spawn', (r) => place(r, selectHtml({ label: 'Entities to spawn', options: CREATURES, value: 'wolf-eurasian-adult-male,wolf-eurasian-adult-female', multiple: true })));
  html += f.html; ly = f.y;
  html += label(lx, ly, colW, 'Spawn area dimensions', { nowrap: true }).html;
  ly += lh() + LGAP;
  html += numRow(lx, ly, colW, [['X1', -8], ['Y1', 0], ['Z1', -8]]);
  ly += ch() + 8;
  html += numRow(lx, ly, colW, [['X2', 8], ['Y2', 3], ['Z2', 8]]);
  ly += ch() + GAP;
  f = field(lx, ly, colW, 'Player range mode', (r) => K.dropdown(r, 'Player range mode', RANGE_MODES, '3'));
  html += f.html; ly = f.y;
  f = fieldPair(lx, ly, colW, ['Minimum player range', (r) => num(r, 24, 'Minimum player range')], ['Maximum player range', (r) => num(r, 96, 'Maximum player range')]);
  html += f.html; ly = f.y;
  f = field(lx, ly, colW, 'Climate conditions', (r) => K.dropdown(r, 'Climate conditions', CLIMATE_MODES, '2'));
  html += f.html; ly = f.y;
  html += numRow(lx, ly, colW, [['MinRain', 0.2], ['MaxRain', 1]]);
  ly += ch() + 8;
  html += numRow(lx, ly, colW, [['MinTemp', -10], ['MaxTemp', 20]]);
  ly += ch();
  // Right column: when and how many.
  let ry = TOP;
  f = field(rx, ry, colW, 'Spawn Interval (ingame hours)', (r) => num(r, 24, 'Spawn Interval'), { cw: 140 });
  html += f.html; ry = f.y;
  f = field(rx, ry, colW, 'Max concurrent entities to spawn', (r) => num(r, 3, 'Max concurrent entities'), { cw: 140 });
  html += f.html; ry = f.y;
  f = field(rx, ry, colW, "Spawn 'x' entities, then remove block. Also used when worldgen climate is not suitable. Put 0 for infinite", (r) => num(r, 0, 'Spawn count'), { cw: 140 });
  html += f.html; ry = f.y;
  html += K.switchRow(rect(rx, ry, colW, 24), 'Begin spawning only after being imported', true);
  ry += 24 + GAP;
  html += K.switchRow(rect(rx, ry, colW, 24), 'Slowly recharge before spawning more entities', true);
  ry += 24 + GAP;
  f = fieldPair(rx, ry, colW, ['Max charge', (r) => num(r, 6, 'Max charge')], ['Recharge rate per hour', (r) => num(r, 0.25, 'Recharge rate per hour')]);
  html += f.html; ry = f.y - GAP;
  const cw = 2 * colW + 20;
  const fy = Math.max(ly, ry) + GAP + 6;
  html += K.divider(P, fy - GAP / 2 - 3, cw) + footer(P, fy, cw, { left: [['Close', 'outline', 'Spawner: Close']], right: [['Save', 'primary', 'Spawner: Save']] });
  const s = K.shellSize(cw, fy + ch() - TOP);
  return K.win({ w: s.w, h: s.h, title: 'Spawner config', body: html });
}

// ---------- GuiDialogItemLootRandomizer / GuiDialogItemStackRandomizer ----------

const LOOT = [[['ingot', 3], 30], [['nugget', 8], 25], [['gear', 1], 5], [['bread', 2], 15], [['torch', 6], 10], [['flint', 4], 7], [['bone', 2], 0], null, null, null];

function lootRandomizer() {
  const panel = K.slotPanel(P, TOP, 10, 1, LOOT.map((e) => (e ? e[0] : null)));
  const cw = panel.w;
  const y = TOP + panel.h + LGAP;
  let body = panel.html;
  LOOT.forEach((e, i) => { body += K.input(rect(P + IP + i * K.PITCH, y, K.SLOT, ch()), e ? String(e[1]) : '', { label: `Chance ${i + 1}` }).replace('uix-input mk-abs', 'uix-input mk-abs mk-b7-numfield'); });
  const total = LOOT.reduce((s, e) => s + (e ? e[1] : 0), 0);
  const fy = y + ch() + GAP + 6;
  const tw = 160;
  body += K.divider(P, fy - GAP / 2 - 3, cw)
    + footer(P, fy, cw, { left: [['Close', 'outline', 'Loot randomizer: Close']], right: [['Save', 'primary', 'Loot randomizer: Save']] })
    + `<p class="mk-text mk-b7-total${total > 100 ? ' is-over' : ''}" style="left:${P + (cw - tw) / 2}px;top:${fy}px;width:${tw}px;height:${ch()}px" data-total>Total chance: ${total}%</p>`;
  const s = K.shellSize(cw, fy + ch() - TOP);
  return `<div class="mk-b7-loot">${K.win({ w: s.w, h: s.h, title: 'Item Loot Randomizer', body })}</div>`;
}

function mountLoot(card) {
  const inputs = [...card.querySelectorAll('.mk-b7-loot input')];
  const out = card.querySelector('[data-total]');
  inputs.forEach((el) => el.addEventListener('input', () => {
    const t = inputs.reduce((s, i) => s + (parseFloat(i.value) || 0), 0);
    out.textContent = `Total chance: ${Math.round(t)}%`;
    out.classList.toggle('is-over', t > 100);
  }));
}

function stackRandomizer() {
  const cw = 340;
  const text = 'Chance for any loot to appear:';
  const lw = Math.ceil(K.measure(text, K.fonts().sm)) + 12;
  const body = rowLabel(P, TOP, lw, text) + num(rect(P + lw, TOP, Math.min(110, cw - lw), ch()), 35, 'Chance')
    + footer(P, TOP + ch() + GAP + 6, cw, { left: [['Close', 'outline', 'Stack randomizer: Close']], right: [['Save', 'primary', 'Stack randomizer: Save']] });
  const s = K.shellSize(cw, 2 * ch() + GAP + 6);
  return K.win({ w: s.w, h: s.h, title: 'Item Stack Randomizer', body });
}

// ---------- GuiDialogTiledDungeon ----------

function tiledDungeon() {
  const cw = 500;
  const lw = 100;
  let y = TOP;
  let body = rowLabel(P, y, lw, 'Name') + K.input(rect(P + lw, y, 350, ch()), 'corridor-north', { label: 'Name' });
  y += ch() + GAP;
  body += rowLabel(P, y, lw, 'Target') + K.input(rect(P + lw, y, 350, ch()), 'room-south', { label: 'Target' });
  y += ch() + GAP;
  const help = label(P, y, cw, 'Empty target means it only accepts connections but does not actively connect to anything. The opposite happens when name field is empty.', { muted: true });
  body += help.html;
  y += help.h + GAP + 6;
  body += footer(P, y, cw, { left: [['Close', 'outline', 'Tile constraint: Close']], right: [['Save', 'primary', 'Tile constraint: Save']] });
  const s = K.shellSize(cw, y + ch() - TOP);
  return K.win({ w: s.w, h: s.h, title: 'Dungeon Tile Constraint', body });
}

// ---------- Teleporter manager (GuiJsonDialog, survival/dialog/tpmanager.json) ----------

function tpManager() {
  const locations = opts([['home', 'Home base'], ['mine', 'Copper mine'], ['market', 'Village market'], ['spawn', 'Spawn'], ['farm', 'Flax farm']]);
  const c = K.content(1000, 1000, { title: false });
  const g = jsonRows([
    [{ type: 'input', width: 300, label: 'Name', tip: 'Name of this Location', value: 'Riverside outpost' }],
    [{ type: 'select', width: 300, label: 'Target Location', tip: 'Name of the target location', options: locations, value: 'mine' }],
    [{ type: 'button', width: 200, text: 'Cancel', variant: 'outline' }, { type: 'button', width: 200, text: 'Save', variant: 'primary' }],
  ], c.x, c.y);
  const s = K.shellSize(g.w, g.h, { title: false });
  return K.win({ w: s.w, h: s.h, title: null, body: g.html });
}

// ---------- NPC activity editor (GuiDialogActivityCollections / GuiDialogActivity, dev) ----------

const COLLECTIONS = [['Blacksmith - workday', 6], ['Tavern keeper', 4], ['Guard - west gate', 3], ['Farmer - harvest', 5], ['Fisherman', 2], ['Villager idle', 3], ['Trader - market day', 4]];

function activityCollections() {
  const listW = 270 + 2 * IP + SB_GAP + SB_W;
  const cw = listW;
  const listH = 360;
  let y = TOP;
  let body = listInset(P, y, cw, listH, COLLECTIONS.map(([n, c], i) => cellRow(n, `${c} activities`, { selected: i === 0, titleWidth: 160 })).join(''));
  y += listH + GAP;
  body += K.button(rect(P, y, bw('Modify'), ch()), 'Modify', { variant: 'secondary', report: 'Collections: Modify' });
  y += ch() + GAP;
  const aw = bw('Apply to entity');
  body += K.input(rect(P, y, cw - aw - 8, ch()), '4127', { placeholder: 'Entity id', label: 'Entity id' }) + K.button(rect(P + cw - aw, y, aw, ch()), 'Apply to entity', { report: 'Collections: Apply to entity' });
  y += ch() + GAP;
  body += K.switchRow(rect(P, y, cw, 24), 'Autoapply modifications', true);
  y += 24 + GAP + 6;
  const closeW = bw('Close', 72);
  const iconBtn = place(rect(P + closeW + 6, y, ch(), ch()), btn('', { variant: 'ghost', iconName: 'x-circle', cls: 'mk-b7-tool', attrs: 'aria-label="Clear visualization" data-tooltip="Clear visualization" data-report="Collections: Clear visualization" style="color:var(--uix-color-danger)"' }));
  body += K.divider(P, y - GAP / 2 - 3, cw) + K.button(rect(P, y, closeW, ch()), 'Close', { variant: 'outline', report: 'Collections: Close' })
    + footer(P, y, cw, { right: [['Create collection', 'primary', 'Collections: Create collection']] }) + iconBtn;
  const s = K.shellSize(cw, y + ch() - TOP);
  return K.win({ w: s.w, h: s.h, title: 'Activity collections', body });
}

function activityEditor() {
  const listW = 500 + 2 * IP + SB_GAP + SB_W;
  const cw = listW;
  let y = TOP;
  const cols = [['Activity Name', 158, (r) => K.input(r, 'Morning: open forge', { label: 'Activity Name' })], ['Activity Code', 110, (r) => K.input(r, 'openforge', { label: 'Activity Code' })],
    ['Priority', 70, (r) => num(r, 2, 'Priority')], ['Slot', 60, (r) => num(r, 0, 'Slot')], ['Conditions OP', cw - 158 - 110 - 70 - 60 - 4 * 8, (r) => K.dropdown(r, 'Conditions OP', ['OR', 'AND'], 'and')]];
  let x = P;
  let body = '';
  for (const [t, w, ctl] of cols) { body += label(x, y, w, t, { nowrap: true }).html + ctl(rect(x, y + lh() + LGAP, w, ch())); x += w + 8; }
  y += lh() + LGAP + ch() + GAP;
  body += label(P, y, cw, 'Actions', { nowrap: true }).html;
  y += lh() + LGAP;
  const actions = [['goto', 'Goto 512310 / 118 / 511984, walk speed 0.02, anim walk'], ['turn', 'Turn to yaw 90°'], ['playanimation', "Play animation 'hammerforge' 4 times"], ['wait', 'Wait 5 sec'],
    ['talk', "Talk 'Good morning!'"], ['activateblock', 'Activate block at 512312 / 118 / 511986'], ['standardai', 'Standard AI for 30 sec']];
  const aH = 220;
  body += listInset(P, y, cw, aH, actions.map(([t, d], i) => cellRow(`${i}. ${t}`, d, { selected: i === 2 })).join(''), { fraction: 0.85 });
  y += aH + GAP;
  const actBtns = ['Delete Action', 'Modify Action', 'Add Action', 'M. Up', 'M. Down'];
  x = P;
  for (const t of actBtns) { const w = bwSm(t); body += K.button(rect(x, y, w, ch()), t, { variant: t === 'Delete Action' ? 'ghost' : 'secondary', size: 'sm', report: `Activity: ${t}` }); x += w + 6; }
  y += ch() + GAP;
  body += label(P, y, cw, 'Conditions', { nowrap: true }).html;
  y += lh() + LGAP;
  const cH = 100;
  body += listInset(P, y, cw, cH, [['timeofday', 'Time of day between 6 and 10 hours'], ['temporalstorm', 'Not during a temporal storm']].map(([t, d]) => cellRow(t, d)).join(''));
  y += cH + GAP;
  x = P;
  for (const t of ['Delete condition', 'Modify condition', 'Add condition']) { const w = bwSm(t); body += K.button(rect(x, y, w, ch()), t, { variant: t.startsWith('Delete') ? 'ghost' : 'secondary', size: 'sm', report: `Activity: ${t}` }); x += w + 6; }
  body += place(rect(P + cw - ch(), y, ch(), ch()), btn('', { variant: 'outline', iconName: 'eye', cls: 'mk-b7-tool', attrs: 'aria-label="Visualize" data-tooltip="Visualize the path" data-report="Activity: Visualize"' }));
  y += ch() + GAP + 6;
  body += K.divider(P, y - GAP / 2 - 3, cw) + footer(P, y, cw, { left: [['Close', 'outline', 'Activity: Close']], right: [['Save', 'primary', 'Activity: Save']] });
  const s = K.shellSize(cw, y + ch() - TOP);
  return K.win({ w: s.w, h: s.h, title: 'Create/Modify Activity', body });
}

const activity = () => `<div class="mk-row">${activityCollections()}${activityEditor()}</div>`;

// ---------- WorldEdit (VSCreativeMod: GuiJsonDialog worldedit-toolbar / -controls / -tooloptions-*) ----------

const WE_TOOLS = [['None', 'x'], ['Move', 'grip'], ['Repeat/Mirror', 'copy'], ['Select', 'mouse-pointer'], ['Paint brush', 'palette'], ['Air brush', 'droplet'], ['Line', 'minus'], ['Eraser', 'trash'],
  ['Flood Fill', 'layers'], ['Raise/Lower', 'chevrons-up-down'], ['Grow/Shrink', 'plus'], ['Erode', 'sliders'], ['Import', 'download'], ['Tree', 'leaf'], ['Chisel Brush', 'hammer']];
const WE_ACTIVE = 4;
const WE_TIP = 'Paint brush<br><br>Requires a block in hands.<br><br>Brush for placing many blocks in various shapes<br><br>Left click: No effect<br>Right click: Places blocks in given shape of currently selected block in your hotbar';

/** worldedit-toolbar: one AddIconToggleButtons column (30 wide, 518 high in vanilla = 15 buttons). */
function weToolbar() {
  const size = 30;
  const step = size + 4;
  const buttons = WE_TOOLS.map(([name, ic], i) => place(rect(P, P + i * step, size, size),
    btn('', { variant: 'ghost', iconName: ic, cls: 'mk-b7-tool', attrs: `aria-pressed="${i === WE_ACTIVE}" aria-label="${esc(name)}" data-we-tool="${i}" data-report="WorldEdit tool: ${esc(name)}"` }))).join('');
  const s = K.shellSize(size, WE_TOOLS.length * step - 4, { title: false });
  return { html: K.win({ w: s.w, h: s.h, title: null, body: buttons, cls: 'mk-b7-wetoolbar' }), ...s };
}

function weControls() {
  const c = K.content(1000, 1000, { title: false });
  const g = jsonRows([
    [{ type: 'button', width: 30, icon: 'refresh', tip: 'Undo', flip: true }, { type: 'button', width: 30, icon: 'refresh', tip: 'Redo' },
      { type: 'switch', width: 60, label: 'RSP:', tip: 'Right Settings Panel visibility.', on: false },
      { type: 'select', width: 120, label: 'SAL:', tip: 'Scroll Axis Lock', options: opts([[0, '-'], [1, 'X'], [2, 'Y'], [3, 'Z'], [4, 'Horizontal']]), value: '0' }],
    [{ type: 'numberinput', width: 120, label: 'Step:', value: 1 }, { type: 'select', width: 150, label: 'Constrain:', tip: 'Constrain worldedit actions to the selection', options: opts([['None', 'Off'], ['Selection', 'On']]), value: 'None' }],
  ], c.x, c.y);
  const s = K.shellSize(g.w, g.h, { title: false });
  return { html: K.win({ w: s.w, h: s.h, title: null, body: g.html }), ...s };
}

function weToolOptions() {
  const c = K.content(2000, 1000, { title: false });
  const g = jsonRows([
    [{ type: 'select', width: 225, label: 'Mode', options: opts([[0, 'Fill'], [1, 'Replace Non-Air'], [2, 'Replace Air'], [3, 'Replace Selected Block']]), value: '0' },
      { type: 'select', width: 180, label: 'Shape', options: opts(['Ball', 'Cuboid', 'Cylinder', 'Half ball up', 'Half ball down', 'Half ball north', 'Half ball east', 'Half ball south', 'Half ball west'].map((n, i) => [i, n])), value: '0' },
      { type: 'numberinput', width: 120, label: 'SizeX', value: 7 }, { type: 'numberinput', width: 120, label: 'SizeY', value: 7 }, { type: 'numberinput', width: 120, label: 'SizeZ', value: 7 }],
    [{ type: 'select', width: 150, label: 'TOM', tip: 'Tool Offset Mode', options: opts([[0, 'Center'], [1, 'Attach']]), value: '1' },
      { type: 'select', width: 225, label: 'Depth Limit', options: opts(['No limit', 'Top layer', 'Top 2 layers', 'Top 3 layers', 'Top 4 layers'].map((n, i) => [i, n])), value: '0' },
      { type: 'numberinput', width: 120, label: 'CutoutX', value: 0 }, { type: 'numberinput', width: 120, label: 'CutoutY', value: 0 }, { type: 'numberinput', width: 120, label: 'CutoutZ', value: 0 },
      { type: 'numberinput', width: 160, label: 'Placement %', tip: 'How many blocks to actually place. E.g. 10% means only every 10th block will be placed.', value: 100 }],
  ], c.x, c.y);
  const s = K.shellSize(g.w, g.h, { title: false });
  return K.win({ w: s.w, h: s.h, title: null, body: g.html });
}

function worldEdit() {
  // Controls: LeftFixed at the top; toolbar: LeftFixed, posY 100 (+ the dialog padding); tooltip of the hovered tool.
  const ctl = weControls();
  const bar = weToolbar();
  const barY = 110;
  const btnY = barY + P + WE_ACTIVE * 34;
  const tipX = K.SCREEN_PADDING + bar.w + 8;
  const body = at(K.SCREEN_PADDING, K.SCREEN_PADDING, ctl.html) + at(K.SCREEN_PADDING, barY, bar.html)
    + K.cursor(K.SCREEN_PADDING + P + 18, btnY + 18) + K.hoverText(tipX, btnY, WE_TIP, { maxWidth: 300 });
  const screen = K.hud({ body, view: rect(0, 0, 640, barY + bar.h + K.SCREEN_PADDING), caption: 'left edge: controls + tool bar (paint brush hovered)' });
  return `<div class="mk-b7-col">${screen}<div><p class="mk-card__note" style="margin:0 0 6px">Tool options (worldedit-tooloptions-paintbrush, FixedTop at x 330):</p>${weToolOptions()}</div></div>`;
}

function mountWorldEdit(card, report) {
  const tools = [...card.querySelectorAll('[data-we-tool]')];
  tools.forEach((b) => b.addEventListener('click', () => {
    tools.forEach((t) => t.setAttribute('aria-pressed', String(t === b)));
    report(`WorldEdit: /we t ${WE_TOOLS[Number(b.dataset.weTool)][0]}`);
  }));
}

/** Toggle buttons (Pause game): flip aria-pressed. */
function mountToggles(card) {
  card.querySelectorAll('[data-toggle-pressed]').forEach((b) => b.addEventListener('click', () => b.setAttribute('aria-pressed', String(b.getAttribute('aria-pressed') !== 'true'))));
}

/** List rows: click selects within the list. */
function mountLists(card) {
  card.querySelectorAll('.mk-b7-rows').forEach((list) => list.addEventListener('click', (e) => {
    const row = e.target.closest('.mk-b7-row');
    if (!row) return;
    list.querySelectorAll('.mk-b7-row').forEach((r) => r.setAttribute('aria-selected', String(r === row)));
  }));
}

// ---------- specs ----------

export default [
  {
    id: 'b7-macroeditor', title: 'Macro editor', vanilla: 'GuiDialogMacroEditor', assembly: 'Lib', priority: 'P3', difficulty: 'S-M',
    controls: ['UixSkillItemGrid', 'UixPanel', 'UixTextInput', 'UixTextArea', 'UixScrollbar', 'UixButton'], gaps: ['hotkeyinput'],
    note: 'Composer <code>texteditordialog</code> (RightMiddle): 8 x 2 macro slots (generated rune icons stand in as glyphs), Name / Hotkey side by side, the commands text area (keys <code>macroname</code>, <code>hotkey</code>, <code>commands</code>, <code>scrollbar</code>, <code>skillitemgrid</code>). The hotkey field (vanilla: an inset with dynamic text + HotkeyCapturer) becomes a key-cap field. Click a slot to load it.',
    render: macroEditor,
    mount: (card, report) => { mountMacroEditor(card, report); },
  },
  {
    id: 'b7-cmdhandbook', title: 'Command handbook - overview', vanilla: 'GuiDialogCommandHandbook', assembly: 'Surv', priority: 'P3', difficulty: 'M',
    controls: ['UixTabs (vertical) / UixNavList', 'UixTextInput (search)', 'UixPanel', 'UixScrollbar', 'UixButton'], gaps: ['flatlist', 'togglebutton'],
    note: 'GuiDialogHandbook overview (<code>handbook-overview</code>) with the tabs All / Server Commands / Client Commands. Vanilla hangs the vertical tabs outside the dialog (x -200); here they are a sidebar inside the card. List 500 x 500 (listHeight); command pages render their name only. "Pause game" only in single player.',
    render: commandHandbook,
    mount: (card) => { mountToggles(card); mountLists(card); },
  },
  {
    id: 'b7-cmdhandbook-detail', title: 'Command handbook - detail', vanilla: 'GuiDialogCommandHandbook', assembly: 'Surv', priority: 'P3', difficulty: 'M',
    controls: ['UixTabs (vertical) / UixNavList', 'UixPanel', 'UixScrollbar', 'UixButton'], gaps: ['richtext'],
    note: 'Detail composer <code>handbook-detail</code>: GuiHandbookCommandPage rich text (call syntax at 24 px, then GetFullSyntaxHandbook: description + subcommands). Back / Overview / Close as in vanilla. Real /time subcommand descriptions (CmdTime).',
    render: commandHandbookDetail,
  },
  {
    id: 'b7-commandblock', title: 'Command block', vanilla: 'GuiDialogBlockEntityCommand', assembly: 'Surv', priority: 'P3', difficulty: 'S',
    controls: ['UixTextArea', 'UixScrollbar', 'UixSwitch', 'UixButton'], gaps: [],
    note: 'Composer <code>commandeditordialog</code>, 700 wide, text area 200 high (16 px font, scrolls), keys <code>commands</code>, <code>silentSwitch</code>, <code>scrollbar</code>. "Copy to clipboard" becomes a ghost icon button on the switch row; Cancel / Save in the footer.',
    render: commandBlock,
  },
  {
    id: 'b7-conditional', title: 'Conditional block', vanilla: 'GuiDialogBlockEntityConditional', assembly: 'Surv', priority: 'P3', difficulty: 'S',
    controls: ['UixTextArea', 'UixScrollbar', 'UixPanel', 'UixLabel', 'UixSwitch', 'UixTooltip', 'UixButton'], gaps: [],
    note: '600 wide, condition text area 80 high; the syntax status (key <code>result</code>, "Ok" or the parser error) sits in an inset with a success / danger tone. The Latching hover text moves to an info icon.',
    render: conditional,
  },
  {
    id: 'b7-ticker', title: 'Ticker block', vanilla: 'GuiDialogBlockEntityTicker', assembly: 'Surv', priority: 'P3', difficulty: 'S',
    controls: ['UixNumberInput', 'UixSwitch', 'UixButton'], gaps: [],
    note: '400 wide: Timer (ms) number input (key <code>automs</code>) and the Active switch (<code>onSwitch</code>) on one row; title "Ticker Block" is a hardcoded literal.',
    render: ticker,
  },
  {
    id: 'b7-spawner', title: 'Spawner config', vanilla: 'GuiDialogSpawner', assembly: 'Surv', priority: 'P3', difficulty: 'M',
    controls: ['UixMultiSelect', 'UixNumberInput', 'UixSelect', 'UixSwitch', 'UixButton'], gaps: [],
    note: 'Composer <code>spawnwerconfig</code> (sic), same fields and keys as vanilla. Vanilla is one 400 wide column (taller than a 720 screen with 36 px controls), so the fields split into two 400 wide columns: what / where / player range / climate left, interval / counts / recharge right.',
    render: spawner,
  },
  {
    id: 'b7-lootrandomizer', title: 'Loot / block randomizer', vanilla: 'GuiDialogItemLootRandomizer', assembly: 'Surv', priority: 'P3', difficulty: 'S',
    controls: ['UixItemSlotGrid', 'UixPanel', 'UixNumberInput', 'UixLabel', 'UixButton'], gaps: [],
    note: '10 slot grid (<code>slots</code>) with a chance field under each slot (<code>chance1..10</code>, 48 wide: bare numeric fields), total chance live (warning tone above 100 %). Same dialog as the block randomizer (title "Block randomizer"). Type in a chance to update the total.',
    render: lootRandomizer,
    mount: (card) => mountLoot(card),
  },
  {
    id: 'b7-stackrandomizer', title: 'Stack randomizer', vanilla: 'GuiDialogItemStackRandomizer', assembly: 'Surv', priority: 'P3', difficulty: 'S',
    controls: ['UixNumberInput', 'UixButton'], gaps: [],
    note: 'Composer <code>itemstackrandomizer</code>: one chance field (<code>chance</code>, percent of totalChance).',
    render: stackRandomizer,
  },
  {
    id: 'b7-tiledungeon', title: 'Dungeon tile constraint', vanilla: 'GuiDialogTiledDungeon', assembly: 'Surv', priority: 'P3', difficulty: 'S',
    controls: ['UixTextInput', 'UixLabel', 'UixButton'], gaps: [],
    note: 'Opened by the tile connector block (title "Dungeon Tile Constraint"): Name / Target inputs (keys <code>name</code>, <code>target</code>) with the vanilla 100 px label column; the explanation becomes muted help text.',
    render: tiledDungeon,
  },
  {
    id: 'b7-tpmanager', title: 'Teleporter manager', vanilla: 'GuiJsonDialog (tpmanager.json)', assembly: 'Surv', priority: 'P3', difficulty: 'M',
    controls: ['UixCard', 'UixTextInput', 'UixSelect', 'UixTooltip', 'UixButton'], gaps: [],
    note: 'A generic GuiJsonDialog conversion (shared with WorldEdit): no title bar (vanilla <code>withTitleBar: false</code>), inline labels (measured + 8) inside the element width, elements 20 apart, label tooltips. Target Location is a dynamicselect filled with the known teleporter names.',
    render: tpManager,
  },
  {
    id: 'b7-activity', title: 'NPC activity editor', vanilla: 'GuiDialogActivityCollections / GuiDialogActivity', assembly: 'Surv', priority: 'P3', difficulty: 'L',
    controls: ['UixList (cell list)', 'UixPanel', 'UixScrollbar', 'UixTextInput', 'UixNumberInput', 'UixSelect', 'UixSwitch', 'UixButton'], gaps: [],
    note: 'Dev tool, overview only: collections list (LeftMiddle, cells name + "N activities") and the activity editor (RightMiddle +40: name / code / priority / slot / conditions OP, actions and conditions cell lists with their button rows, visualize). Lists shortened from 400 / 280 / 120 to fit the card. The action and condition editors (GuiDialogEditAction / -condition) follow the same pattern.',
    render: activity,
    mount: (card) => mountLists(card),
  },
  {
    id: 'b7-worldedit', title: 'WorldEdit tool bar + tool options', vanilla: 'GuiJsonDialog (worldedit-*.json)', assembly: 'Creative', priority: 'P3', difficulty: 'M',
    controls: ['UixCard', 'UixButton', 'UixSwitch', 'UixSelect', 'UixNumberInput', 'UixTooltip'], gaps: ['togglebutton'],
    note: 'VSCreativeMod (decompiled with ilspycmd) opens GuiJsonDialogs: worldedit-controls (undo / redo, RSP, SAL, Step, Constrain), worldedit-toolbar (one AddIconToggleButtons column of 15 tools, tooltips we-toolbar-*) and worldedit-tooloptions-&lt;tool&gt;. Tool icons are stand-in glyphs; the toolbar sits 10 lower than posY 100 so the taller controls panel does not touch it. Click a tool to select it.',
    render: worldEdit,
    mount: (card, report) => mountWorldEdit(card, report),
  },
];
