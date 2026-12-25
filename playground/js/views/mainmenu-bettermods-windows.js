// BetterMods' license, install queue, log and progress windows and its notifications on the main menu, its license, open mod page and
// performance dialogs in a world, the config editor's row controls and the questions without a popup id, as BetterUIX paints them
// (C#: BetterModsWindows.cs, BetterModsToasts.cs, BetterModsRowPaint.cs, BetterModsDialogs.cs, UixBetterModsQuestions.cs). Approved
// 2026-12-24 (docs/concepts/bettermods-windows). PAINT ONLY: every position, size, text and element order is BetterMods'.
// The numbers C# paints with come from ../mainmenu-bettermods-consts.js (synced); BMW holds the rest of BetterMods' own layout, which
// only this page needs. Each entry is one sheet (data-bm-sheet) of labelled states. Texts: mainmenu-bettermods-windows-text.js.

import { esc, icon, section } from './_html.js';
import { themeToCssVars } from '../theme.js';
import {
  BM_POPUP, BM_QUEUE, BM_SLIDER, BM_STYLE, BM_TOAST, BM_WINDOW, QUESTION_KINDS, confirmDialogWidth, editorColumns, popupBodyMaxHeight, popupBodyWidth,
  queueBoxLeft, queueTextWidth, sliderValueOnBar, toastCloseBox, toastTextWidth, windowCloseX,
} from '../mainmenu-bettermods-consts.js';
import { modsWindowRect } from '../mainmenu-mods-consts.js';
import { styleVars, vtml } from './mainmenu-bettermods.js';
import * as D from './mainmenu-bettermods-windows-text.js';
import * as K from './mockups/kit.js';

const { I } = K;

/** The rest of BetterMods' numbers (unscaled): LicensePromptLayout, GuiScreenModInstallQueue, GuiScreenBetterModsLog / Progress, BetterModsToast. */
const BMW = {
  padding: 20,
  gap: 10,
  licenseWidth: 700,
  licenseMinWidth: 320,
  licenseHeading: 24,
  licenseRow: 34,
  licenseBody: 460,
  licenseMinBody: 80,
  licenseSmallestBody: 40,
  licenseOutside: 130,
  buttonGap: 12,
  inset: 3,
  gutter: 40,
  buttonRow: 40,
  statusGap: 6,
  statusHeight: 20,
  heightReserve: 120,
  queueWidth: 640,
  queueCardGap: 4,
  queueEmpty: 60,
  queueNoteGap: 8,
  logWidth: 820,
  progressWidth: 560,
  progressStatus: 90,
  toastMinHeight: 36,
  toastGap: 8,
  toastMarginX: 15,
  toastMarginY: 32,
  titleBar: 31,
  menuBar: 32,
};

/** Line heights (px) the mock-up assumes for the game's text: font extents x BetterMods' line height factor. */
const LINE = { 13: 16, 14: 17, 15: 18, 16: 20, 17: 21 };
const BODY_LINE = 22;
const LOG_LINE = 19;
const TABLE_LINE = 18;
/** Outer heights of BetterMods' text buttons: small (16 px font, padding 4 or 2) and large (24 px Lora Bold, padding 2). */
const SMALL_H = 28;
const LARGE_H = 35;
/** Ink widths of the large button labels in the game's Lora Bold 24 (measured from the game's font file). */
const LORA = { Back: 55, Clear: 62, Close: 63, 'Open log file': 143, 'Copy error': 127, Cancel: 77, 'Play anyway': 140, 'Download and play': 215, Purge: 68 };
const loraWidth = (label) => LORA[label] ?? (label.startsWith('Install selected') ? 208 : label.length * 10.5);
const MONO = 'Consolas, monospace';

// ---------- text measuring and wrapping ----------

const LATIN = () => themeToCssVars(K.theme())['--uix-font-body'];
const FAMILY = { 'zh-cn': '"Microsoft YaHei", "Microsoft YaHei Light"', ar: 'sans-serif' };
const familyOf = (lang) => FAMILY[lang] ?? LATIN();
const ZWNJ = '‌';
const isArabic = (s) => /[؀-ۿ]/.test(s);
/** Arabic as the game draws it: every letter in its isolated form, in memory order from left to right. */
const unjoined = (s) => [...s].join(ZWNJ);
const ink = (s, size, { family = LATIN(), weight = 400 } = {}) => K.measure(isArabic(s) ? unjoined(s) : s, `${weight} ${size}px ${family}`);

function wrap(text, width, size, opts = {}) {
  const out = [];
  for (const para of String(text).split('\n')) {
    // Chinese breaks between any two characters, everything else at spaces.
    const parts = /[一-鿿]/.test(para) ? para.match(/[A-Za-z0-9.]+|./gu) ?? [''] : para.split(/(?<= )/);
    let line = '';
    for (const p of parts) {
      if (line && ink((line + p).trimEnd(), size, opts) > width) {
        out.push(line.trimEnd());
        line = p;
      } else line += p;
    }
    out.push(line.trimEnd());
  }
  return out;
}

const drawn = (s, shaped = false) => {
  if (!isArabic(s)) return esc(s);
  return shaped ? `<bdi dir="rtl">${esc(s)}</bdi>` : `<bdo dir="ltr">${esc(unjoined(s))}</bdo>`;
};

/** Lines of text at (x, y): one absolutely placed row per line, so nothing depends on the browser's own wrapping. */
function lines(x, y, w, rows, { size = 16, lh = LINE[size], family = '', weight = '', color = '', align = 'left', style = '', shaped = false } = {}) {
  return rows.map((r, i) => {
    const t = typeof r === 'string' ? { text: r } : r;
    return `<span class="mk-bm-line" style="left:${x}px;top:${y + i * lh}px;width:${w}px;height:${lh}px;line-height:${lh}px;font-size:${size}px;text-align:${align};`
      + `${family ? `font-family:${esc(family)};` : ''}${t.weight || weight ? `font-weight:${t.weight || weight};` : ''}${t.color || color ? `color:${t.color || color};` : ''}${style}"`
      + `${t.cls ? ` data-uix-style="${t.cls}"` : ''}>${t.html ?? drawn(t.text, shaped)}</span>`;
  }).join('');
}

const COLOR = {
  muted: 'var(--uix-color-text-muted)',
  warning: 'color-mix(in srgb, var(--uix-color-warning) 80%, white)',
  /** UixBetterModsStyles.ErrorText: the lines are 14 px high, so the danger colour is lightened to at least 4.5 : 1. */
  danger: `color-mix(in srgb, white ${BM_STYLE.errorLighten * 100}%, var(--uix-color-danger))`,
  text: 'var(--uix-color-text)',
};
/** The log's own line colours: BetterMods writes the game's error and warning colour into the text (GuiStyle, main menu). */
const LOG_COLOR = { ERROR: '#ff8080', WARN: '#f2c983' };

// ---------- parts ----------

/** A BetterMods text button repainted: its own bounds, BetterUIX's look. state: hover | pressed | focus | disabled. */
function button(x, y, w, h, label, { variant = 'outline', state = '', size = 15, family = '', shaped = false } = {}) {
  const cls = { hover: 'is-hover', pressed: 'is-active', focus: 'mk-bm-focus' }[state] ?? '';
  return `<button type="button" class="uix-btn uix-btn--${variant} uix-btn--sm mk-bm-btn ${cls}" data-uix-style="button.${variant}"${state === 'disabled' ? ' disabled' : ''} `
    + `style="left:${x}px;top:${y}px;width:${w}px;height:${h}px;--_h:${h}px;--_px:0px;--_fs:${size}px;${family ? `font-family:${esc(family)};` : ''}"><span>${drawn(label, shaped)}</span></button>`;
}
const smallWidth = (label, family, padX = 10) => Math.ceil(ink(label, 16, { family: family ?? 'Arial, sans-serif', weight: 700 })) + 1 + 2 * padX;
const largeWidth = (label) => Math.ceil(loraWidth(label)) + 1 + 2 * 10;

/** BetterMods' inset + scrollbar lane (vanilla: 3 right of the inset, 20 + 2 x 2 wide): BetterUIX's thin bar centred in it. */
function well(x, y, bodyW, bodyH, inner, { contentH = bodyH, scroll = 0 } = {}) {
  const w = bodyW + 2 * BMW.inset;
  const h = bodyH + 2 * BMW.inset;
  const visible = bodyH / Math.max(contentH, bodyH);
  const track = { x: x + w + 3 + 9, y: y + 2, w: I.SCROLLBAR.thumbWidth, h: h - 4 };
  const thumbH = Math.max(24, Math.round(track.h * visible));
  const at = Math.round((track.h - thumbH) * scroll);
  return `<div class="uix-iface-inset mk-abs mk-bm-well" data-uix-style="bettermods.body" style="${K.px(K.rect(x, y, w, h))}">`
    + `<div class="mk-abs" style="left:${BMW.inset - 1}px;top:${BMW.inset - 1}px;width:${bodyW}px;height:${bodyH}px;overflow:hidden"><div class="mk-abs" style="left:0;top:${-Math.round((contentH - bodyH) * scroll)}px;width:${bodyW}px;height:${contentH}px">${inner}</div></div></div>`
    + `<i class="uix-iface-scrollbar__track mk-abs" data-uix-style="scrollbar.track" style="${K.px(track)}"></i>`
    + (visible < 1 ? `<i class="uix-iface-scrollbar__thumb mk-abs" data-uix-style="scrollbar.thumb" style="${K.px({ ...track, y: track.y + at, h: thumbH })}"></i>` : '');
}

/** The window's title as BetterMods places it (left, its own box). lead: BetterUIX's title icon, with the line under the row (rule). */
function title(text, w, h, { family = '', lead = '', rule = false, shaped = false } = {}) {
  return `<div class="mk-bm-title${rule ? ' is-ruled' : ''}" data-uix-style="${rule ? 'bettermods.header' : 'label'}" style="left:0;top:0;width:${w}px;height:${h}px;${family ? `font-family:${esc(family)};` : ''}">${lead ? icon(lead, { size: BM_POPUP.titleIconSize }) : ''}<b>${drawn(text, shaped)}</b></div>`;
}

const closeX = (w) => `<button type="button" class="uix-iface-titlebar__close mk-abs" data-uix-style="button.close" style="left:${windowCloseX(w)}px;top:${BM_WINDOW.closeTop}px;width:${BM_WINDOW.closeSize}px;height:${BM_WINDOW.closeSize}px" aria-label="Close">${icon('x', { size: 14 })}</button>`;

/** The dialog card of a main-menu window around its content (BetterMods' dialog padding). */
const card = (w, h, inner) => ({ w: w + 2 * BMW.padding, h: h + 2 * BMW.padding,
  html: `<div class="uix-bmp-dialog mk-bm-card" data-uix-style="bettermods.popup"><div class="mk-abs" style="left:${BMW.padding - 1}px;top:${BMW.padding - 1}px;width:${w}px;height:${h}px">${inner}</div></div>` });

/** The same content in a world: vanilla's title bar on top, content below it (GuiStyle.TitleBarHeight inside the padding). */
function dialog(name, w, h, inner) {
  const P = BMW.padding;
  const W = w + 2 * P;
  const H = h + BMW.titleBar + 2 * P;
  return { w: W, h: H, html: K.win({ w: W, h: H, title: name, barHeight: BMW.titleBar, body: `<div class="mk-abs" style="left:${P - 1}px;top:${P + BMW.titleBar - 1}px;width:${w}px;height:${h}px">${inner}</div>` }) };
}

// ---------- stages ----------

/** The frozen Mods window behind the scrim (the skeleton of the approved popups, any window size). */
function ghost(name, W, H) {
  const r = modsWindowRect(W, H, BMW.menuBar);
  const rows = Array.from({ length: Math.ceil(r.h / 70) }, (_, i) => `<div class="uix-bmp-ghost__row" style="top:${132 + i * 70}px"><i></i><span style="width:${38 + ((i * 17) % 30)}%"></span><span style="width:${22 + ((i * 29) % 40)}%"></span></div>`).join('');
  return `<div class="uix-iface-window uix-bmp-ghost" aria-hidden="true" style="${K.px(r)}">`
    + `<div class="uix-iface-titlebar" style="width:${r.w}px;height:26px"><span class="uix-iface-titlebar__title" style="left:${I.TITLE_BAR.titlePaddingLeft}px;line-height:25px">${esc(name)}</span></div>`
    + `<div class="uix-bmp-ghost__bar" style="left:10px;top:40px;width:${r.w - 20}px"></div><div class="uix-bmp-ghost__bar is-short" style="left:10px;top:80px;width:${(r.w - 20) * 0.6}px"></div>`
    + `<div class="uix-iface-inset uix-bmp-ghost__list" style="left:10px;top:120px;width:${r.w - 20}px;height:${r.h - 175}px">${rows}</div>`
    + `<div class="uix-bmp-ghost__bar is-foot" style="left:10px;top:${r.h - 42}px;width:${r.w - 20}px"></div></div>`;
}

const even = (v) => Math.round(v / 2) * 2;

/** The game window (W x H px at a GUI scale), or a crop of it around the centred window. scene: menu | world. */
function stage(win, { W = 1280, H = 720, scale = 1, scene = 'menu', parent = 'Mods', crop = null } = {}) {
  const uw = W / scale;
  const uh = H / scale;
  const x = Math.round((uw - win.w) / 2);
  const y = Math.round((uh - win.h) / 2);
  const box = `<div class="mk-abs" style="left:${x}px;top:${y}px;width:${win.w}px;height:${win.h}px">${win.html}</div>`;
  const back = scene === 'menu'
    ? `${ghost(crop === null ? parent : '', uw, uh)}<div class="uix-bmp-scrim" data-uix-style="bettermods.scrim" style="left:0;top:0;width:${uw}px;height:${uh}px"></div>`
    : `<div class="mk-hud__scene"></div>${K.hotbar({ screen: { w: uw, h: uh }, entries: [['torch', 4], ['bread', 2], null, ['pot']] })}`;
  const v = crop === null ? { x: 0, y: 0, w: uw, h: uh }
    : { x: Math.max(0, x - crop), y: Math.max(0, y - crop), w: even(Math.min(uw, win.w + 2 * crop)), h: even(Math.min(uh, win.h + 2 * crop)) };
  return `<div class="mk-bm-frame" style="width:${v.w * scale}px;height:${v.h * scale}px"><div class="${scene === 'menu' ? 'uix-mainmenu uix-bmp-stage' : 'mk-bm-world'}" style="left:${-v.x}px;top:${-v.y}px;width:${uw}px;height:${uh}px;zoom:${scale};${styleVars()}">${back}${box}</div></div>`;
}

const cell = (label, html, note = '') => `<figure class="mk-bm-cell"><figcaption><b>${esc(label)}</b>${note ? ` <span>${esc(note)}</span>` : ''}</figcaption>${html}</figure>`;
const sheet = (name, cells, { cols = 1, note = '' } = {}) => `<div class="mk-bm-sheet" data-bm-sheet><h5>${esc(name)}</h5>${note ? `<p>${esc(note)}</p>` : ''}<div class="mk-bm-grid" style="grid-template-columns:repeat(${cols}, max-content)">${cells.join('')}</div></div>`;

// ---------- 1-5: license ----------

const fill = (s, ...a) => s.replace(/\{(\d)\}/g, (_, i) => a[Number(i)]);

/**
 * LicensePromptView + LicensePromptLayout.Fit. o: lang, W / H (game window px), scale, world (title bar), two (license + agreement),
 * changed, decline (text key), number (title "1 of 3"), page [n, of], doc 'license' | 'agreement' | 'details', opened (all texts were
 * on screen), body (paragraphs), scroll 0..1, close (label key), states { button: state }, shaped.
 */
function license(o = {}) {
  const lang = o.lang ?? 'en';
  const L = D.LICENSE_TEXT[lang];
  const family = familyOf(lang);
  const own = FAMILY[lang] ? family : '';
  const font = { family };
  const states = o.states ?? {};
  const uw = (o.W ?? 1280) / (o.scale ?? 1);
  const uh = (o.H ?? 720) / (o.scale ?? 1);
  const B = BMW;
  const w = Math.max(B.licenseMinWidth, Math.min(B.licenseWidth, uw - 80));
  const bodyW = w - B.gutter;
  const files = ['LICENSE.txt', 'EULA.txt'];
  const headings = [fill(L.license, files[0]), fill(L.agreement, files[1])];
  const row = (text, weight = 400) => wrap(text, w, 16, { family, weight }).map((t) => ({ text: t, weight }));
  const name = row(o.name ?? 'Hearth & Kiln 1.4.0', 700);
  const details = [fill(L.type, o.type ?? 'Custom'), o.changed ? L.changed : null, o.two ? fill(L.two, ...files) : null, L[o.decline ?? 'notInstalled'],
    o.dependents ? `Declining also switches off these mods, which need it: ${o.dependents}` : null].filter(Boolean);
  const whole = [...name, ...details.flatMap((t) => row(t))];
  const heightOf = (n) => n * LINE[16] + 6;
  const blockedRows = (list) => wrap(fill(L.blocked, list.join(', ')), w, 16, font);

  const smallFamily = o.world ? LATIN() : 'Arial, sans-serif';
  const bw = (label) => smallWidth(label, own || smallFamily);
  const open = [bw(L.showLicense), bw(L.showAgreement)];
  const stacked = open[0] + B.buttonGap + open[1] > w;
  const openH = o.two ? (stacked ? 2 : 1) * B.licenseRow : 0;
  const fit = (headerH, nameH, blockedH) => {
    const around = B.gap + openH + B.licenseHeading + B.gap + 6 + B.gap + B.licenseRow + blockedH + B.licenseRow;
    const room = uh - B.licenseOutside - around;
    const scrolls = room - headerH < B.licenseMinBody;
    const header = scrolls ? nameH : headerH;
    const body = Math.max(B.licenseSmallestBody, Math.min(B.licenseBody, room - header));
    return { scrolls, header, body, height: around + header + body };
  };
  let blocked = o.two ? blockedRows([headings[1]]) : [];
  let blockedH = o.two ? heightOf(blocked.length) + B.gap : 0;
  let lay = fit(heightOf(whole.length), heightOf(name.length), blockedH);
  if (lay.scrolls) {
    blocked = blockedRows(o.two ? headings : headings.slice(0, 1));
    blockedH = heightOf(blocked.length) + B.gap;
    lay = fit(heightOf(whole.length), heightOf(name.length), blockedH);
  }

  const doc = lay.scrolls && o.doc === undefined ? 'details' : o.doc ?? 'license';
  const [page, pages] = o.page ?? [1, 1];
  const mainRows = doc === 'details' ? details.flatMap((t) => wrap(t, bodyW - 4, 15, font)) : (o.body ?? [`${(o.name ?? 'Hearth & Kiln').replace(/ [0-9.]+$/, '').toUpperCase()} - MOD LICENSE`, ...D.LICENSE_BODY.slice(1)]).flatMap((t) => wrap(t, bodyW - 4, 15, { family: LATIN() }));
  const contentH = Math.max(lay.body, mainRows.length * BODY_LINE + 6);

  let y = o.world ? 0 : BM_WINDOW.licenseTitleHeight;
  const parts = [];
  if (!o.world) parts.push(title(o.number ? fill(L.titleN, ...o.number) : L.title, w, BM_WINDOW.licenseTitleHeight, { family: own, lead: 'file', rule: true, shaped: o.shaped }) + closeX(w));
  parts.push(lines(0, y, w, lay.scrolls ? name : whole, { family: own, shaped: o.shaped }));
  y += lay.header + B.gap;
  if (o.two) {
    parts.push(button(0, y, open[0], SMALL_H, L.showLicense, { state: states.showLicense, family: own, shaped: o.shaped }));
    parts.push(button(stacked ? 0 : open[0] + B.buttonGap, stacked ? y + B.licenseRow : y, open[1], SMALL_H, L.showAgreement, { state: states.showAgreement, family: own, shaped: o.shaped }));
  }
  y += openH;
  parts.push(lines(0, y, w, [{ text: doc === 'details' ? L.title : headings[doc === 'agreement' ? 1 : 0], weight: 700 }], { family: own, shaped: o.shaped }));
  y += B.licenseHeading + B.gap;
  parts.push(well(0, y, bodyW, lay.body, lines(2, 0, bodyW - 4, mainRows, { size: 15, lh: BODY_LINE, family: doc === 'details' ? own : '', shaped: o.shaped }), { contentH, scroll: o.scroll ?? 0 }));
  y += lay.body + 6 + B.gap;
  if (pages > 1) {
    if (page > 1) parts.push(button(0, y, bw(L.prev), SMALL_H, L.prev, { state: states.prev, family: own, shaped: o.shaped }));
    parts.push(lines(0, y + 6, w, [{ text: fill(L.page, page, pages), cls: 'label.muted' }], { size: 14, align: 'center', color: COLOR.muted, family: own, shaped: o.shaped }));
    if (page < pages) parts.push(button(w - bw(L.next), y, bw(L.next), SMALL_H, L.next, { state: states.next, family: own, shaped: o.shaped }));
  }
  y += B.licenseRow;
  const canAccept = o.opened ?? !(o.two || lay.scrolls);
  if (!canAccept) parts.push(lines(0, y + B.gap, w, blocked.map((text) => ({ text, cls: 'bettermods.status' })), { family: own, color: COLOR.warning, shaped: o.shaped }));
  y += blockedH;
  parts.push(button(0, y, bw(L.decline), SMALL_H, L.decline, { state: states.decline, family: own, shaped: o.shaped }));
  if (o.close) parts.push(button(bw(L.decline) + B.buttonGap, y, bw(L[o.close]), SMALL_H, L[o.close], { state: states.close, family: own, shaped: o.shaped }));
  parts.push(button(w - bw(L.accept), y, bw(L.accept), SMALL_H, L.accept, { variant: 'primary', state: canAccept ? states.accept : 'disabled', family: own, shaped: o.shaped }));
  y += B.licenseRow;
  return o.world ? dialog(L.title, w, y, parts.join('')) : card(w, y, parts.join(''));
}

/** The state of the user's screenshot: two texts, changed license, first text on screen, Accept still off. */
const FIRST = { two: true, changed: true, page: [1, 2] };

// ---------- 6: install queue ----------

function queueCard(q, i, w) {
  const Q = BM_QUEUE;
  const y = i * (Q.height + BMW.queueCardGap);
  const text = (top, lh, size, value, style) => `<span class="mk-bm-line is-cut" style="left:${Q.textLeft}px;top:${top}px;width:${queueTextWidth(w, q.box !== null)}px;height:${lh}px;line-height:${lh}px;font-size:${size}px;${style}">${esc(value)}</span>`;
  const dim = q.box === false ? `opacity:${Q.dimAlpha}` : '';
  return `<div class="mk-abs" style="left:0;top:${y}px;width:${w}px;height:${Q.height}px"><div class="uix-bmp-row mk-bm-qcard mk-abs" data-uix-style="bettermods.browse.row" style="inset:0;${dim}">`
    + `<span class="uix-bmp-row__logo mk-abs" data-uix-style="bettermods.browse.logo" style="left:${Q.pad - 1}px;top:${Q.pad - 1}px;width:${Q.logo}px;height:${Q.logo}px;--_hue:${q.hue}">${icon(q.icon, { size: 26 })}</span></div>`
    + `<div class="mk-abs" style="inset:0;${dim}">${text(Q.titleTop - 1, 24, 19, q.name, 'font-weight:700')}${text(Q.sublineTop, 17, 14, q.sub, `color:${COLOR.muted}`)}${text(Q.statusTop, 17, 14, q.status, `color:${q.error ? COLOR.danger : `color-mix(in srgb, var(--uix-color-text) ${Q.statusAlpha * 100}%, transparent)`}`)}</div>`
    + (q.box === null ? '' : `<input type="checkbox" class="uix-checkbox mk-abs mk-bm-check" data-uix-style="${q.box ? 'checkbox.checked' : 'checkbox'}" style="left:${queueBoxLeft(w)}px;top:${(Q.height - Q.box) / 2}px;width:${Q.box}px;height:${Q.box}px"${q.box ? ' checked' : ''} aria-label="${esc(q.name)}">`)
    + '</div>';
}

/** GuiScreenModInstallQueue. o: items, status [text, tone], busy, scroll, states, H. */
function queue(o) {
  const B = BMW;
  const w = B.queueWidth;
  const bodyW = w - B.gutter;
  const selected = o.items.filter((q) => q.box).length;
  const n = o.items.length;
  const note = n ? wrap(D.QUEUE_NOTE, bodyW, 14) : [];
  const noteH = n ? note.length * LINE[14] + 2 : 0;
  const listH = n ? n * (BM_QUEUE.height + B.queueCardGap) - B.queueCardGap : B.queueEmpty;
  const fixed = BM_WINDOW.titleHeight + B.gap + 2 * B.inset + (n ? B.queueNoteGap + noteH : 0) + B.statusGap + B.statusHeight + B.gap + B.buttonRow;
  const viewH = Math.min(listH, (o.H ?? 720) - B.heightReserve - fixed);
  const inner = n ? o.items.map((q, i) => queueCard(q, i, bodyW)).join('')
    : lines(8, 8, bodyW - 16, wrap(D.QUEUE_EMPTY, bodyW - 16, 14), { size: 14, color: COLOR.muted });
  let y = BM_WINDOW.titleHeight + B.gap;
  const parts = [title(`Mod install queue (${o.count ?? n})`, w, BM_WINDOW.titleHeight, { lead: 'download', rule: true }) + closeX(w), well(0, y, bodyW, viewH, inner, { contentH: listH, scroll: o.scroll ?? 0 })];
  y += viewH + 2 * B.inset;
  if (n) {
    parts.push(lines(0, y + B.queueNoteGap, bodyW, note.map((text) => ({ text, cls: 'label.muted' })), { size: 14, color: COLOR.muted }));
    y += B.queueNoteGap + noteH;
  }
  y += B.statusGap;
  parts.push(status(0, y, bodyW, ...(o.status ?? ['', ''])));
  y += B.statusHeight + B.gap;
  const install = `Install selected (${selected})`;
  const iw = largeWidth(install);
  const s = o.states ?? {};
  parts.push(button(0, y, largeWidth('Back'), LARGE_H, 'Back', { size: 17, state: s.back }));
  parts.push(button(w - iw - B.buttonGap - largeWidth('Clear'), y, largeWidth('Clear'), LARGE_H, 'Clear', { size: 17, state: o.busy || !n ? 'disabled' : s.clear }));
  parts.push(button(w - iw, y, iw, LARGE_H, install, { size: 17, variant: 'primary', state: o.busy || !selected ? 'disabled' : s.install }));
  return card(w, y + B.buttonRow, parts.join(''));
}

const status = (x, y, w, text, tone = '') => `<span class="mk-bm-line is-cut" data-uix-style="bettermods.status" style="left:${x}px;top:${y}px;width:${w}px;height:${BMW.statusHeight}px;line-height:${BMW.statusHeight}px;font-size:14px;color:${COLOR[tone] ?? COLOR.muted}">${esc(text)}</span>`;

// ---------- 7: log ----------

/** GuiScreenBetterModsLog: problems start with ">>" and keep their colour per line. */
function log(o) {
  const B = BMW;
  const w = B.logWidth;
  const bodyW = w - B.gutter;
  const rows = o.lines.flatMap(([time, level, text]) => {
    const color = LOG_COLOR[level] ?? '';
    return wrap(`${level ? '>>' : '  '} ${time} ${level.padEnd(5)} ${text}`.replace(/ {2,}/g, (m) => ' '.repeat(m.length)), bodyW - 4, 14, { family: MONO }).map((t) => ({ text: t, color }));
  });
  if (o.dropped) rows.unshift({ text: `(${o.dropped} earlier lines not kept - the log file has everything)`, color: COLOR.muted });
  const contentH = rows.length * LOG_LINE + 10;
  const fixed = BM_WINDOW.titleHeight + B.gap + 2 * B.inset + B.statusGap + B.statusHeight + B.gap + B.buttonRow;
  const viewH = Math.max(80, Math.min(contentH, (o.H ?? 720) - B.heightReserve - fixed));
  let y = BM_WINDOW.titleHeight + B.gap;
  const parts = [title(o.title, w, BM_WINDOW.titleHeight, { lead: 'list', rule: true }) + closeX(w),
    well(0, y, bodyW, viewH, lines(2, 0, bodyW - 4, rows, { size: 14, lh: LOG_LINE, family: MONO, style: 'white-space:pre;' }), { contentH: Math.max(viewH, contentH), scroll: o.scroll ?? 0 })];
  y += viewH + 2 * B.inset + B.statusGap;
  parts.push(status(0, y, bodyW, ...o.status));
  y += B.statusHeight + B.gap;
  const cw = largeWidth('Copy error');
  const ow = largeWidth('Open log file');
  parts.push(button(0, y, largeWidth('Close'), LARGE_H, 'Close', { size: 17 }));
  parts.push(button(w - cw - B.buttonGap - ow, y, ow, LARGE_H, 'Open log file', { size: 17 }));
  parts.push(button(w - cw, y, cw, LARGE_H, 'Copy error', { size: 17, variant: 'primary' }));
  return card(w, y + B.buttonRow, parts.join(''));
}

// ---------- 8: progress ----------

function progress({ name, text, cancel = false, states = {} }) {
  const B = BMW;
  const w = B.progressWidth;
  const top = BM_WINDOW.titleHeight + B.gap;
  const cw = smallWidth('Cancel');
  const h = top + B.progressStatus + (cancel ? B.licenseRow : 0);
  return card(w, h, title(name, w, BM_WINDOW.titleHeight) + lines(0, top, w, wrap(text, w, 17), { size: 17, lh: LINE[17] })
    + (cancel ? button(0, top + B.progressStatus, cw, SMALL_H, 'Cancel', { state: states.cancel }) : ''));
}

// ---------- 9: toast ----------

function toast({ text, detail = '', error = false, hover = false }) {
  const T = BM_TOAST;
  const tw = toastTextWidth(error);
  const t = wrap(text, tw, 16, { weight: 700 });
  const d = detail ? wrap(detail, tw, 14) : [];
  const h = Math.max(BMW.toastMinHeight, T.pad + t.length * LINE[16] + (d.length ? T.detailGap + d.length * LINE[14] : 0) + T.pad);
  const x = toastCloseBox();
  const cls = error ? 'bettermods.toast.error' : 'bettermods.toast';
  // Positions are inside the 1 px border.
  return { h, html: `<div class="mk-bm-toast${hover ? ' is-hover' : ''}" data-uix-style="${cls}" data-tone="${error ? 'danger' : 'info'}" style="width:${T.width}px;height:${h}px"><i class="mk-bm-toast__accent" data-uix-style="${cls}.accent" style="left:${T.accentInsetPx - 1}px;top:${T.accentInsetPx - 1}px;width:${T.accent}px;height:${h - 2 * T.accentInsetPx}px;border-radius:${T.accentRadius}px"></i>`
    + lines(T.textLeft - 1, T.pad - 1, tw, t, { size: 16, weight: 700 })
    + lines(T.textLeft - 1, T.pad + t.length * LINE[16] + T.detailGap - 1, tw, d, { size: 14, color: COLOR.muted })
    + (error ? `<span class="mk-bm-toast__close" data-uix-style="button.close" style="left:${x.x - 1}px;top:${x.y - 1}px;width:${x.w}px;height:${x.h}px">${icon('x', { size: 14 })}</span>` : '') + '</div>' };
}

/** The main menu's bottom right corner with toasts stacked as BetterMods does: the newest at the bottom, 8 apart. */
function toastCorner(list, { w = 640, h = 330 } = {}) {
  const [W, H] = [1280, 720];
  const sc = I.mainMenuScreenColors(K.theme());
  let bottom = H - BMW.toastMarginY;
  const html = [...list].reverse().map((t) => {
    const top = bottom - t.h;
    bottom = top - BMW.toastGap;
    return `<div class="mk-abs" style="left:${W - BMW.toastMarginX - BM_TOAST.width}px;top:${top}px">${t.html}</div>`;
  }).join('');
  return `<div class="mk-bm-frame" style="width:${w}px;height:${h}px"><div class="uix-mainmenu uix-bmp-stage" style="left:${w - W}px;top:${h - H}px;width:${W}px;height:${H}px;${styleVars()}">${ghost('Mods', W, H)}`
    + `<div class="uix-mainmenu__bar" data-uix-style="mainmenu.bar" style="left:0;top:${H - BMW.menuBar}px;width:${W}px;height:${BMW.menuBar}px;${I.mainMenuBarStyle(1, sc)}"><span class="uix-mainmenu__quote"></span><span class="uix-mainmenu__version">v1.22.8</span></div>${html}</div></div>`;
}
const toastAlone = (t) => `<div class="mk-bm-frame mk-bm-pad" style="width:${BM_TOAST.width + 40}px;height:${t.h + 40}px"><div class="mk-abs" style="left:20px;top:20px">${t.html}</div></div>`;

// ---------- 10: in-game dialogs ----------

function openPage() {
  const w = 500;
  const host = 'mods.vintagestory.at';
  const rows = wrap(`Open this mod page in your browser?\n\nhttps://${host}/riverfolk\n\nAlways trust ${host} opens mod pages on ${host} without asking from now on. To undo it, open Settings on the BetterMods card.`, w, 16);
  const y = rows.length * LINE[16] + 20;
  const [cancel, trust, open] = ['Cancel', `Always trust ${host}`, 'Open'];
  const bw = (l) => smallWidth(l, LATIN(), 6);
  const h = 32;
  return dialog('Open mod page', w, y + h, lines(0, 0, w, rows)
    + button(0, y, bw(cancel), h, cancel) + button(w - bw(open) - BMW.buttonGap - bw(trust), y, bw(trust), h, trust) + button(w - bw(open), y, bw(open), h, open, { variant: 'primary' }));
}

function performance() {
  const w = 860;
  const bodyW = w - 26;
  const bodyH = 420;
  const cols = [7, 9, 7, 7];
  const chars = Math.floor((bodyW - 8) / ink('0'.repeat(100), 14, { family: MONO }) * 100);
  const label = chars - 72;
  const side = (v) => ' | ' + v.map((c, i) => c.padStart(cols[i])).join(' ');
  const head = ['ms/s', 'total ms', 'calls', 'max ms'];
  const rows = [{ text: ''.padEnd(label) + ' | Client'.padEnd(36) + ' | Server' }, { text: 'Tick listeners'.padEnd(label) + side(head) + side(head) }, { text: '-'.repeat(chars) },
    ...D.TICKS.map(([m, ...v]) => ({ text: m.padEnd(label) + side(v.slice(0, 4)) + side(v.slice(4)) })),
    { text: '' }, { text: 'Delayed callbacks'.padEnd(label) + side(head) + side(head) }, { text: '-'.repeat(chars) },
    { text: 'nightmarket: Closing bell'.padEnd(label) + side(['0.01', '0.44', '3', '0.21']) + side(['0.02', '1.12', '3', '0.48']) },
    { text: 'riverfolk: Mooring check'.padEnd(label) + side(['-', '-', '-', '-']) + side(['0.01', '0.61', '12', '0.09']) }, { text: '' }, { text: '(41 more not shown)' }, ...Array(9).fill({ text: '' })];
  const toggles = [['Ticks', true], ['Startup', false], ['Systems', false]].map(([l, on], i) => `<button type="button" class="uix-iface-vtoggle" data-uix-style="${on ? 'toggle.on' : 'toggle'}" aria-pressed="${on}" style="left:${i * 106}px;top:4px;width:100px;height:28px">${l}</button>`).join('');
  const bw = (l, pad) => smallWidth(l, LATIN(), pad);
  let y = 4 + 28 + 8;
  const parts = [toggles, button(w - bw('Reset ticks', 6), 4, bw('Reset ticks', 6), SMALL_H, 'Reset ticks'),
    status(0, y, w, 'Timing tick listeners and delayed callbacks for 60 s; ms/s is the average over the last 5 s.', 'text')];
  y += 24;
  parts.push(well(0, y, bodyW, bodyH, lines(0, 0, bodyW, rows, { size: 14, lh: TABLE_LINE, family: MONO, style: 'white-space:pre;' }), { contentH: rows.length * TABLE_LINE, scroll: 0 }));
  y += bodyH + 2 * BMW.inset + 8;
  const note = wrap('Time spent inside another mod\'s Harmony patch is counted under the method it patches. Delayed callbacks are timed only when registered while this window is open.', w, 14);
  parts.push(lines(0, y, w, note, { size: 14 }));
  y += note.length * LINE[14] + 8;
  parts.push(button(0, y, bw('Open report', 10), 24, 'Open report') + button(w - bw('Close', 10), y, bw('Close', 10), 24, 'Close'));
  return dialog('Mod Performance', w, y + 24, parts.join(''));
}

// ---------- 11: config editor rows ----------

const EDITOR = [
  { heading: 'Carrying' },
  { t: 'Allow picking up chests', c: 'switch', v: true, d: true },
  { t: 'Drop the load when hit', c: 'switch', v: false, d: true },
  { t: 'Walk speed while carrying', c: 'slider', v: 75, d: 80, min: 10, max: 100, unit: '%', note: '10 - 100' },
  { t: 'Back slot count', c: 'number', v: '1', d: '1', note: '0 - 4' },
  { t: 'Pick-up mode', c: 'dropdown', v: 'Sneak + right click', d: 'Sneak + right click' },
  { t: 'Drop sound', c: 'text', v: 'game:sounds/block/plank', d: 'game:sounds/block/plank' },
  { t: 'Blocks that can always be carried', c: 'text', v: 'chest-east, basket, barrel', d: '', note: 'Comma-separated' },
  { t: 'Interact range', c: 'number', v: '7.5', d: '4.5', note: '1 - 6', error: 'Must be at most 6' },
];
const EDITOR_READONLY = [
  { t: 'Keep inventory on death', c: 'switch', v: true, off: true },
  { t: 'Hunger rate', c: 'slider', v: 60, min: 0, max: 100, unit: '%', off: true, note: '0 - 100' },
  { t: 'Largest group size', c: 'number', v: '8', off: true },
  { t: 'Difficulty', c: 'dropdown', v: 'Homesteading', off: true },
  { t: 'Welcome message', c: 'text', v: 'Welcome to Riverbend', off: true },
];

/** The row controls as they are today on the main menu: vanilla's brown wells, water fill and wooden handle (stand-in colours). */
function vanillaControl(it, x, y, w, h) {
  const off = it.off ? ' is-off' : '';
  const at = `left:${x}px;top:${y}px;width:${w}px;height:${h}px`;
  if (it.c === 'switch') return `<span class="mk-bm-v mk-bm-v__well${off}" style="left:${x}px;top:${y}px;width:26px;height:26px">${it.v ? '<i class="mk-bm-v__water" style="inset:4px"></i>' : ''}</span>`;
  if (it.c === 'slider') {
    const pos = Math.round((w - 8 - 7.5) * ((it.v - it.min) / (it.max - it.min)));
    return `<span class="mk-bm-v mk-bm-v__well${off}" style="${at}"><i class="mk-bm-v__water" style="left:4px;top:4px;width:${pos + 5}px;height:${h - 8}px"></i><i class="mk-bm-v__handle" style="left:${pos}px;top:-4px"></i><b class="mk-bm-v__value">${it.v}${it.unit}</b></span>`;
  }
  const end = it.c === 'number' ? '<i class="mk-bm-v__spin"></i>' : it.c === 'dropdown' ? '<i class="mk-bm-v__arrow"></i>' : '';
  return `<span class="mk-bm-v mk-bm-v__well${off}" style="${at}"><b>${esc(it.v)}</b>${end}</span>`;
}

/** The same bounds with BetterUIX's looks: the switch fills its square, the slider is a bar as high as the game's with the value on it
 * (or right of the thumb while the bar is too short, as the game does). */
function themedControl(it, x, y, w, h) {
  if (it.c === 'switch') {
    const g = I.legacySwitchGeometry(x, y, 26, 0);
    return `<button type="button" role="switch" class="uix-iface-switch mk-abs${it.off ? ' mk-bm-off' : ''}" data-uix-style="${it.v ? 'switch.checked' : 'switch'}" aria-checked="${it.v}" aria-label="${esc(it.t)}" style="${K.px(g.track)};--_u:${g.unit}"></button>`;
  }
  if (it.c === 'slider') {
    const S = BM_SLIDER;
    const g = I.sliderControlGeometry({ x: 0, y: 0, w, h }, S.padding, S.handleWidth, it.v, it.min, it.max, h - 2 * S.padding, S.thumb);
    const label = `${it.v}${it.unit}`;
    const onBar = sliderValueOnBar(g.fill.w, ink(label, 16) + 2 * S.valuePadding);
    const value = `<b class="mk-bm-slidervalue" style="${onBar ? `left:${S.valueStart}px;color:var(--uix-color-on-primary)` : `left:${g.fill.w + S.handleWidth + S.valuePadding}px`}">${label}</b>`;
    return `<div class="uix-iface-vslider${it.off ? ' is-disabled' : ''} is-tall mk-bm-slider" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px"><span class="uix-iface-vslider__track" data-uix-style="slider.track" style="${K.px(g.track)}"></span><span class="uix-iface-vslider__fill" data-uix-style="slider.fill" style="${K.px(g.fill)}"></span><span class="uix-iface-vslider__thumb" data-uix-style="slider" style="${K.px(g.thumb)}"></span>${value}</div>`;
  }
  const cls = it.c === 'dropdown' ? 'dropdown' : it.error ? 'input.invalid' : 'input';
  const end = it.c === 'dropdown' ? `<i class="mk-bm-field__chev">${icon('chevron-down', { size: 12 })}</i>`
    : it.c === 'number' ? `<i class="mk-bm-field__step" data-uix-style="input.stepper">${icon('chevron-up', { size: 10 })}${icon('chevron-down', { size: 10 })}</i>` : '';
  return `<span class="mk-bm-field${it.error ? ' is-invalid' : ''}${it.off ? ' mk-bm-off' : ''}" data-uix-style="${cls}" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px"><b>${esc(it.v)}</b>${end}</span>`;
}

/** The rows of ConfigEditor.FillRows inside the editor's list well (content width innerW). */
function editorRows(items, innerW, after) {
  const hasReset = items.some((i) => i.d !== undefined);
  const rw = hasReset ? smallWidth('Reset', undefined, 6) : 0;
  const cols = editorColumns(innerW, rw);
  let y = 0;
  let html = '';
  for (const it of items) {
    if (it.heading) {
      html += `<span class="mk-bm-line mk-bm-head" style="left:0;top:${y}px;width:${innerW}px;height:28px;line-height:28px">${esc(it.heading)}</span>`;
      y += 28 + 6;
      continue;
    }
    const label = wrap(it.t, cols.labelWidth, 16);
    html += lines(0, y + 4, cols.labelWidth, label, { size: 16 });
    let h = Math.max(26, 4 + label.length * 20);
    html += (after ? themedControl(it, cols.controlX, y, cols.controlWidth, 26) : vanillaControl(it, cols.controlX, y, cols.controlWidth, 26));
    if (it.d !== undefined) {
      const changed = String(it.d) !== String(it.v);
      html += after ? button(innerW - rw, y + 1, rw, 24, 'Reset', { variant: 'outline', state: changed ? '' : 'disabled', size: 15 })
        : `<span class="mk-bm-v mk-bm-v__btn${changed ? '' : ' is-off'}" style="left:${innerW - rw}px;top:${y + 1}px;width:${rw}px;height:24px">Reset</span>`;
    }
    if (it.note) {
      html += lines(0, y + 4 + label.length * 20, cols.labelWidth, [{ text: it.note, cls: 'label.muted' }], { size: 13, color: COLOR.muted });
      h = 4 + label.length * 20 + 16;
    }
    y += h;
    if (it.error) {
      html += lines(0, y, innerW, [{ text: `${it.t}: ${it.error}`, cls: 'bettermods.status' }], { size: 14, lh: 18, color: COLOR.danger });
      y += 18;
    }
    y += 6;
  }
  return { html, h: y };
}

const editorWell = (items, after, opts = {}) => {
  const innerW = 560;
  const r = editorRows(items, innerW, after);
  return `<div class="mk-bm-frame mk-bm-editorstage" style="width:${innerW + 60}px;height:${r.h + 54 + (opts.note ? 24 : 0)}px">${opts.note ? lines(20, 14, innerW, [{ text: opts.note, cls: 'bettermods.status' }], { size: 14, color: COLOR.warning }) : ''}`
    + `<div class="uix-iface-inset mk-abs" data-uix-style="bettermods.body" style="left:20px;top:${opts.note ? 40 : 20}px;width:${innerW + 20}px;height:${r.h + 14}px"><div class="mk-abs" style="left:9px;top:9px;width:${innerW}px;height:${r.h}px">${r.html}</div></div></div>`;
};

// ---------- 12: confirm questions ----------

/** GuiScreenBetterModsConfirm as BetterUIX paints it; kind = its row of QUESTION_KINDS, null = without one. */
function question(q, kind) {
  const after = kind !== null;
  const w = confirmDialogWidth(1280, 1, largeWidth(q.confirm) + largeWidth(q.cancel ?? 'Cancel') + (q.extra ? largeWidth(q.extra) + 12 : 0) + 12);
  const bw = largeWidth(q.confirm);
  const buttons = button(0, 0, largeWidth(q.cancel ?? 'Cancel'), LARGE_H, q.cancel ?? 'Cancel', { size: 17 })
    + (q.extra ? button(w - bw - 12 - largeWidth(q.extra), 0, largeWidth(q.extra), LARGE_H, q.extra, { size: 17 }) : '')
    + button(w - bw, 0, bw, LARGE_H, q.confirm, { size: 17, variant: after ? kind.confirm : 'primary' });
  return `<div class="mk-bm-frame mk-bm-qstage" style="width:${w + 80}px"><div class="uix-bmp-scrim mk-abs" style="inset:0"></div><div class="uix-bmp-dialog mk-bm-question" data-uix-style="bettermods.popup" style="width:${w + 40}px;padding:${BMW.padding - 1}px;${styleVars()}">`
    + `<div class="uix-bmp-title" data-tone="${after ? kind.tone : 'neutral'}" style="height:${BM_POPUP.titleHeight}px">${after ? icon(kind.icon, { size: BM_POPUP.titleIconSize }) : ''}<b>${esc(q.title)}</b></div>`
    + `<div class="mk-bm-qbody" style="margin-top:${BM_POPUP.titleGap}px"><div class="uix-iface-inset" data-uix-style="bettermods.body" style="width:${popupBodyWidth(w) + 6}px;max-height:${popupBodyMaxHeight(720)}px"><div class="uix-bmp-body__text">${vtml(q.body)}</div></div><i class="uix-iface-scrollbar__track" data-uix-style="scrollbar.track"></i></div>`
    + `<div style="position:relative;margin-top:${BM_POPUP.buttonGap}px;height:${BM_POPUP.buttonRowHeight}px">${buttons}</div></div></div>`;
}

// ---------- specs ----------

const USES = ['bettermods.popup', 'bettermods.scrim', 'bettermods.body', 'scrollbar.track', 'scrollbar.thumb'];
const SCALE_TEXT = (s, W, H) => `GUI scale ${s}, window ${W} x ${H}`;
const scaleSpec = (id, scale, W, H, note) => ({
  id, title: `License window at GUI scale ${scale}`, vanilla: 'GuiScreenLicensePrompt', controls: USES,
  render: () => sheet(`License window, ${SCALE_TEXT(scale, W, H)}`, [stage(license({ ...FIRST, W, H, scale }), { W, H, scale })], { note }),
});

const specs = [
  {
    id: 'bm-01-license', title: 'License window: first text on screen', vanilla: 'GuiScreenLicensePrompt', controls: [...USES, 'button.outline', 'button.primary', 'bettermods.status', 'label.muted'],
    render: () => sheet('License window on the main menu: two texts, changed license, Accept not available yet', [stage(license({ ...FIRST, W: 1920, H: 1080 }), { W: 1920, H: 1080, crop: 160 })],
      { note: 'Game window 1920 x 1080 at GUI scale 1 (the edges are cut off here). The frozen Mods window is behind the scrim, as with the approved popups.' }),
  },
  {
    id: 'bm-02-license-states', title: 'License window: states', vanilla: 'GuiScreenLicensePrompt', controls: [...USES, 'button.outline', 'button.primary'],
    render: () => sheet('License window: states (game window 1280 x 720, GUI scale 1)', [
      cell('Both texts opened, Accept available', stage(license({ ...FIRST, page: [2, 2], doc: 'agreement', opened: true, body: D.AGREEMENT_BODY }), { crop: 24 }), 'the notice is gone, its space stays'),
      cell('One text at start-up', stage(license({ number: [1, 3], name: 'Night Market 1.2.0', type: 'All rights reserved', decline: 'switchedOff', close: 'later' }), { crop: 24 }), '"Not now", no page row, counted title'),
      cell('Long text, middle page', stage(license({ name: 'Old World Maps 1.0.3', type: 'Custom', decline: 'staysOff', page: [2, 4], body: D.LONG_BODY, scroll: 0.35 }), { crop: 24 }), 'scrollbar in use, both page buttons'),
      cell('Button states', stage(license({ ...FIRST, page: [2, 3], opened: true, scroll: 0, states: { showLicense: 'hover', showAgreement: 'pressed', prev: 'focus', next: 'hover', decline: 'focus', accept: 'hover' } }), { crop: 24 }),
        'Show license + Next page + Accept: hover; Show agreement: pressed; Previous page + Decline: keyboard focus'),
    ], { cols: 2 }),
  },
  {
    id: 'bm-03-license-low', title: 'License window: low window', vanilla: 'GuiScreenLicensePrompt', controls: USES,
    render: () => sheet('License window in a low game window: only the name stays on top, the details are page 1', [
      cell('Details page', stage(license({ ...FIRST, page: [1, 3], W: 1280, H: 720, scale: 1.5, dependents: 'Lantern Roads, Herb Garden' }), { W: 1280, H: 720, scale: 1.5 }), 'game window 1280 x 720 at GUI scale 1.5, so 853 x 480 units'),
    ]),
  },
  {
    id: 'bm-04-license-languages', title: 'License window: languages', vanilla: 'GuiScreenLicensePrompt', controls: USES,
    render: () => sheet('License window: languages (game window 1280 x 720, GUI scale 1; the license text is English here; BetterMods shows a translated text when the mod has one)', [
      cell('German', stage(license({ ...FIRST, lang: 'de' }), { crop: 24 })),
      cell('Russian', stage(license({ ...FIRST, lang: 'ru' }), { crop: 24 }), 'long labels still fit side by side at this width'),
      cell('Chinese (zh-cn)', stage(license({ ...FIRST, lang: 'zh-cn' }), { crop: 24 })),
      cell('Arabic', stage(license({ ...FIRST, lang: 'ar' }), { crop: 24 }), 'as the game draws it by itself: unjoined, left to right'),
    ], { cols: 2 }),
  },
  {
    id: 'bm-05-license-stacked', title: 'License window: stacked buttons', vanilla: 'GuiScreenLicensePrompt', controls: USES,
    render: () => sheet('License window: open buttons stacked when they are too wide', [
      cell('Russian, narrow game window', stage(license({ ...FIRST, lang: 'ru', W: 420, H: 720 }), { W: 420, H: 720 }), 'only below 457 units; page number under the button: BetterMods\' own layout'),
      cell('Arabic with BetterUIX "Arabic text" on (its default)', stage(license({ ...FIRST, lang: 'ar', shaped: true }), { crop: 24 }), 'letters joined, words right to left; positions unchanged'),
    ], { cols: 2 }),
  },
  {
    id: 'bm-06-license-ingame', title: 'License window in a world', vanilla: 'GuiDialogLicensePrompt', controls: ['title bar', 'button.*', 'bettermods.body', 'scrollbar.*'],
    render: () => sheet('License window in a world: the same content under the game\'s title bar', [stage(license({ ...FIRST, decline: 'staysOff', world: true }), { scene: 'world' })], { note: 'Game window 1280 x 720 at GUI scale 1.' }),
  },
  {
    id: 'bm-07-queue', title: 'Install queue', vanilla: 'GuiScreenModInstallQueue', controls: [...USES, 'bettermods.browse.row', 'bettermods.browse.logo', 'checkbox', 'checkbox.checked', 'bettermods.status', 'button.*'],
    render: () => sheet('Install queue: running, every card state, buttons disabled', [
      cell('Running', stage(queue({ items: D.QUEUE, busy: true, H: 1080, status: ['Installing Riverfolk 0.9.2 (2/4)...', ''] }), { W: 1920, H: 1080, crop: 24 }), 'installed, installing, looking up, waiting, unticked (45 %), skipped, license declined, failed; finished cards have no box'),
      cell('Finished with an error', stage(queue({ items: [D.QUEUE[0], D.QUEUE[7]], status: ['Queue: 1 mod installed, 1 failed.', 'danger'] }), { crop: 24 }), 'nothing left to install: Install disabled, Clear available'),
    ], { cols: 2 }),
  },
  {
    id: 'bm-08-queue-list', title: 'Install queue: long and empty', vanilla: 'GuiScreenModInstallQueue', controls: USES,
    render: () => sheet('Install queue: long list and empty list (game window 1280 x 720)', [
      cell('Long list, scrolled', stage(queue({ items: [...D.QUEUE_LONG, ...D.QUEUE_LONG.slice(0, 4)], scroll: 0.3 }), { crop: 24 }), 'a long name is cut with an ellipsis'),
      cell('Empty', stage(queue({ items: [] }), { crop: 24 }), 'Clear and Install disabled'),
    ], { cols: 2 }),
  },
  {
    id: 'bm-09-log', title: 'Log window', vanilla: 'GuiScreenBetterModsLog', controls: [...USES, 'bettermods.status', 'button.*'],
    render: () => sheet('Log window (game window 1280 x 720)', [
      cell('Short log', stage(log({ title: 'Restoring mods for a world', lines: D.LOG_SHORT, status: ['2 errors, 1 warning - started 21:14:05', ''] }), { crop: 24 }), 'errors and warnings keep their colour and ">>" mark'),
      cell('Long log, status line with an error', stage(log({ title: 'Purge unused versions of Stone Quarry', lines: D.LOG_LONG, dropped: 212, scroll: 0, status: ['Could not open the log file: access denied', 'danger'] }), { crop: 24 }), 'scrollbar in use'),
    ]),
  },
  {
    id: 'bm-10-progress', title: 'Progress window', vanilla: 'GuiScreenBetterModsProgress', controls: ['bettermods.popup', 'bettermods.scrim', 'button.outline'],
    render: () => sheet('Progress window', [
      cell('Without a button', stage(progress({ name: 'Restoring mods for a world', text: 'Looking up the mods on the mod DB...' }), { crop: 40 }), 'a restore cannot be cancelled'),
      cell('With Cancel', stage(progress({ name: 'Joining the server', text: 'Looking up the server\'s address...', cancel: true }), { crop: 40 }), 'only while the server address is looked up'),
    ], { cols: 2 }),
  },
  {
    id: 'bm-11-toast', title: 'Notifications', vanilla: 'BetterModsToast', controls: ['bettermods.toast', 'bettermods.toast.accent', 'bettermods.toast.error', 'bettermods.toast.error.accent', 'button.close'],
    render: () => {
      const info = toast({ text: 'Restored 3 mods for this world', detail: 'Riverbend' });
      const error = { text: 'Purge: 1 of 3 copies could not be removed', detail: 'Click for details', error: true };
      const long = toast({ text: 'Could not switch off Night Market: the settings file is read-only. You declined the license, so switch it off on the Mods screen.', error: true });
      return sheet('Notifications (toasts) of the main menu', [
        cell('Three at once, bottom right', toastCorner([info, toast(error), toast({ text: 'Switched off, because you declined the license: Lantern Roads' })]), 'newest at the bottom, just above the bottom bar'),
        cell('Info', toastAlone(info)), cell('Error', toastAlone(toast(error))),
        cell('Error, mouse over', toastAlone(toast({ ...error, hover: true })), 'BetterMods itself only stops the countdown'),
        cell('Long text', toastAlone(long)),
      ], { cols: 2 }).replace('<figure class="mk-bm-cell">', '<figure class="mk-bm-cell is-wide">');
    },
  },
  {
    id: 'bm-12-openpage', title: 'Open mod page (in a world)', vanilla: 'GuiDialogOpenModPage', controls: ['title bar', 'button.outline', 'button.primary'],
    render: () => sheet('Open mod page, in a world', [stage(openPage(), { scene: 'world' })], { note: 'Game window 1280 x 720 at GUI scale 1.' }),
  },
  {
    id: 'bm-13-performance', title: 'Mod Performance (in a world)', vanilla: 'GuiDialogModPerformance', controls: ['title bar', 'toggle', 'toggle.on', 'button.outline', 'bettermods.body', 'bettermods.status'],
    render: () => sheet('Mod Performance, in a world', [stage(performance(), { scene: 'world' })], { note: 'Game window 1280 x 720 at GUI scale 1. Numbers are invented.' }),
  },
  {
    id: 'bm-14-config-rows', title: 'Config editor rows', vanilla: 'GuiScreenConfigEditor (Clipped* controls)', controls: ['switch', 'switch.checked', 'slider.track', 'slider.fill', 'slider', 'input', 'input.invalid', 'input.stepper', 'dropdown', 'button.outline'],
    render: () => sheet('Config editor rows on the main menu: before and after', [
      cell('Before (today)', editorWell(EDITOR, false), 'the game\'s own brown controls inside the themed window; colours are a stand-in'),
      cell('After', editorWell(EDITOR, true), 'same places and sizes; the invalid number has a red border'),
      cell('Before, file that cannot be edited', editorWell(EDITOR_READONLY, false, { note: 'Server setting: edit it on the server' })),
      cell('After, file that cannot be edited', editorWell(EDITOR_READONLY, true, { note: 'Server setting: edit it on the server' }), 'every control disabled, no Reset'),
      cell('Slider: low values', editorWell([{ ...EDITOR[3], v: EDITOR[3].min }, { ...EDITOR[3], v: EDITOR[3].min + (EDITOR[3].max - EDITOR[3].min) / 10 }], true), 'the value is right of the thumb while the bar is too short for it, as in the game'),
    ], { cols: 2 }),
  },
  {
    id: 'bm-15-questions', title: 'Questions without a popup id', vanilla: 'GuiScreenBetterModsConfirm', controls: [...USES, 'button.danger', 'button.primary', 'button.outline'],
    render: () => sheet('The questions BetterMods gives no id (up to 1.2.18): without and with BetterUIX\'s icon and tone', [['purge', 'purge'], ['uninstall', 'purge'], ['restore', 'restore'], ['failed', 'restoreFailed'], ['restart', 'restart']].flatMap(([k, kind]) => [
      cell('Before', question(D.QUESTIONS[k], null), 'no icon, normal button'),
      cell('After', question(D.QUESTIONS[k], QUESTION_KINDS[kind]), { purge: 'red bin, red Purge button (it deletes files)', uninstall: 'the same when no copy of the mod would be left', restore: 'yellow layers: mods missing', failed: 'yellow warning sign', restart: 'yellow restart arrow' }[k])]), { cols: 2 }),
  },
  scaleSpec('bm-17-scale-050', 0.5, 1280, 720, 'The smallest GUI scale of the style guide\'s test list.'),
  scaleSpec('bm-18-scale-125', 1.25, 1280, 720, ''),
  scaleSpec('bm-19-scale-200', 2, 1920, 1080, 'The largest GUI scale; the window has 960 x 540 units.'),
];

let current = specs[0].id;
let lastTheme = null;

const sheetHtml = () => {
  const spec = specs.find((s) => s.id === current);
  return `<figcaption>${esc(spec.title)} <code>${esc(spec.vanilla)}</code></figcaption>${spec.render()}`;
};

/** One sheet at a time (some hold several 1280 x 720 game windows); the pills choose it. */
export function betterModsWindowsSection(theme) {
  lastTheme = theme;
  K.setup(theme);
  return section('BetterMods windows, notifications and row controls (UixBetterModsWindowLayout / UixBetterModsQueueCardLayout / UixBetterModsToastLayout / UixTallSliderLayout)',
    'BetterMods\' license, install queue, log and progress windows and its notifications on the main menu, its three dialogs in a world, the config editor\'s row controls and the questions without a popup id. Paint only: BetterMods\' places, sizes, texts, order and behaviour stay. License, queue and log get the header of the config editor (icon, line, X = Escape); each window has its own key in ModConfig/betteruix-vanilla.json.',
    `<style>${css}</style><div class="uix-tabs uix-tabs--pill uix-bmp-pills"><div class="uix-tabs__list" role="tablist">${specs.map((s) => `<button type="button" class="uix-tab" role="tab" aria-selected="${s.id === current}" data-bmw-sheet="${s.id}">${esc(s.title)}</button>`).join('')}</div></div>`
    + `<div class="uix-iface-row"><figure class="uix-iface-item" data-bmw-root style="overflow:auto;max-width:100%">${sheetHtml()}</figure></div>`);
}

export function wireBetterModsWindows(root, report) {
  const host = () => root.querySelector('[data-bmw-root]');
  const redraw = () => {
    if (!host()) return;
    K.setup(lastTheme);
    host().innerHTML = sheetHtml();
    K.layoutTitleBars(host());
    host().dataset.bmReady = current;
  };
  // Text is measured, so the sheet is drawn again once the theme fonts are there.
  Promise.all(['400 15px', '500 15px', '700 16px'].map((f) => document.fonts.load(`${f} ${LATIN()}`, 'A\u044f'))).then(() => { if (root.isConnected) redraw(); });
  root.addEventListener('click', (e) => {
    const tab = e.target.closest('[data-bmw-sheet]');
    if (tab) {
      current = tab.dataset.bmwSheet;
      root.querySelectorAll('[data-bmw-sheet]').forEach((b) => b.setAttribute('aria-selected', String(b === tab)));
      redraw();
      return;
    }
    const button = e.target.closest('[data-bmw-root] button');
    if (button) report(`BetterMods window: ${button.getAttribute('aria-label') || button.textContent.trim()} (preview only)`);
  });
}

const css = `
.mk-bm-sheet { width: max-content; box-sizing: border-box; padding: 20px; background: var(--uix-color-background); color: var(--uix-color-text); font-family: var(--uix-font-body); }
.mk-bm-sheet > h5 { margin: 0 0 4px; font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); font-size: 20px; line-height: 26px; }
.mk-bm-sheet > p { margin: 0 0 4px; font-size: 15px; line-height: 20px; color: var(--uix-color-text-muted); }
.mk-bm-grid { display: grid; gap: 20px; margin-top: 12px; align-items: start; }
.mk-bm-cell { margin: 0; display: grid; gap: 6px; }
.mk-bm-cell.is-wide { grid-column: 1 / -1; }
.mk-bm-cell > figcaption { height: 20px; font-size: 16px; line-height: 20px; white-space: nowrap; }
.mk-bm-cell > figcaption > span { color: var(--uix-color-text-muted); font-size: 15px; line-height: 1; }
.mk-bm-frame { position: relative; overflow: hidden; border-radius: var(--uix-radius-sm); outline: 1px solid color-mix(in srgb, var(--uix-color-border) 60%, transparent); }
.mk-bm-pad { background: radial-gradient(120% 90% at 70% 40%, #6f7f6a 0%, #3f4a3c 55%, #1e231c 100%); }
.mk-bm-world { position: absolute; overflow: hidden; color: var(--uix-color-text); font-family: var(--uix-font-body); }
.mk-bm-world > * { position: absolute; box-sizing: border-box; margin: 0; }
.mk-bm-card.uix-bmp-dialog { position: absolute; inset: 0; display: block; translate: none; max-height: none; }
.mk-bm-line { position: absolute; display: block; white-space: nowrap; box-sizing: border-box; }
.mk-bm-line.is-cut { overflow: hidden; text-overflow: ellipsis; }
.mk-bm-title { position: absolute; display: flex; align-items: center; gap: 8px; box-sizing: border-box; font-family: var(--uix-font-heading); font-size: 20px; }
.mk-bm-title > b { font-weight: var(--uix-weight-heading); white-space: nowrap; }
.mk-bm-title > .uix-icon { flex: none; color: color-mix(in srgb, var(--uix-color-primary) 80%, white); }
.mk-bm-title.is-ruled { box-shadow: inset 0 -1px 0 color-mix(in srgb, var(--uix-color-border) var(--bmp-rule), transparent); }
.uix-btn.mk-bm-btn { position: absolute; min-width: 0; padding: 0; white-space: nowrap; line-height: 1; }
.uix-btn.mk-bm-focus { outline: 2px solid var(--uix-color-focus-ring); outline-offset: 2px; }
.mk-bm-well { overflow: hidden; }
.uix-bmp-row.mk-bm-qcard { cursor: default; display: block; padding: 0; }
.uix-checkbox.mk-bm-check { margin: 0; }
.mk-bm-toast { position: relative; box-sizing: border-box; border-radius: var(--uix-radius-md); border: 1px solid var(--uix-card-border); 
  --_c: color-mix(in srgb, var(--uix-color-text-muted) ${BM_STYLE.toastAccentAlpha * 100}%, transparent);
  background: linear-gradient(180deg, color-mix(in srgb, var(--uix-color-surface-raised) 98%, white), var(--uix-color-surface-raised)); }
.mk-bm-toast[data-tone="danger"] { --_c: var(--uix-color-danger);
  background: linear-gradient(180deg, color-mix(in srgb, var(--uix-color-danger) ${BM_STYLE.toastErrorFrom * 100}%, var(--uix-color-surface-raised)), color-mix(in srgb, var(--uix-color-danger) ${BM_STYLE.toastErrorTo * 100}%, var(--uix-color-surface-raised))); }
.mk-bm-toast[data-tone="danger"].is-hover { border-color: color-mix(in srgb, white ${BM_STYLE.toastErrorHoverBorderLighten * 100}%, var(--uix-color-danger));
  background: linear-gradient(180deg, color-mix(in srgb, var(--uix-color-danger) ${BM_STYLE.toastErrorHoverFrom * 100}%, var(--uix-color-surface-raised)), color-mix(in srgb, var(--uix-color-danger) ${BM_STYLE.toastErrorHoverTo * 100}%, var(--uix-color-surface-raised))); }
.mk-bm-toast__accent { position: absolute; background: var(--_c); }
.mk-bm-toast__close { position: absolute; display: grid; place-items: center; color: var(--uix-color-text-muted); }
.mk-bm-toast.is-hover .mk-bm-toast__close { color: var(--uix-color-text); }
.mk-bm-editorstage { background: linear-gradient(180deg, var(--uix-card-from), var(--uix-card-to)); }
.mk-bm-head { font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); font-size: 17px; box-shadow: inset 0 -1px 0 color-mix(in srgb, var(--uix-color-border) 50%, transparent); }
.mk-bm-field { position: absolute; box-sizing: border-box; display: flex; align-items: center; overflow: hidden; padding-left: 6px; border-radius: var(--uix-radius-md); border: 1px solid var(--uix-color-border); background: color-mix(in srgb, var(--uix-color-background) 60%, transparent); font-size: 15px; }
.mk-bm-field.is-invalid { border-color: var(--uix-color-danger); }
.mk-bm-field > b, .mk-bm-v > b { flex: 1; min-width: 0; font-weight: 400; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.mk-bm-field__chev { flex: none; width: 20px; display: grid; place-items: center; }
.mk-bm-field__step { flex: none; align-self: stretch; width: 17px; display: grid; grid-template-rows: 1fr 1fr; place-items: center; border-left: 1px solid var(--uix-color-border); color: var(--uix-color-text-muted); }
.mk-bm-off { opacity: .5; }
.mk-bm-slidervalue { position: absolute; top: 0; height: 26px; line-height: 26px; font-size: 15px; font-weight: 400; }
.mk-bm-slider.is-tall > .uix-iface-vslider__track, .mk-bm-slider.is-tall > .uix-iface-vslider__fill { border-radius: var(--uix-radius-sm); }
.mk-bm-v > b.mk-bm-v__value { position: absolute; left: 7px; color: #000; }
/* The kit measures the Movable label at the xs size. */
.mk-bm-sheet .uix-iface-titlebar__label { font-size: var(--uix-text-xs); }
.mk-bm-qstage { padding: 20px; box-sizing: border-box; background: radial-gradient(120% 90% at 70% 40%, #6f7f6a 0%, #3f4a3c 55%, #1e231c 100%); }
.mk-bm-question.uix-bmp-dialog { position: relative; translate: none; max-height: none; }
.mk-bm-qbody { position: relative; }
.mk-bm-qbody .uix-bmp-body__text { padding: 5px 2px; }
.mk-bm-qbody > .uix-iface-scrollbar__track { position: absolute; top: 2px; bottom: 2px; right: 10px; width: 6px; }
/* "Before": stand-ins for the game's own look (brown wells, water fill, wooden handle). */
.mk-bm-v { position: absolute; box-sizing: border-box; display: flex; align-items: center; font: 400 15px sans-serif; color: #e9ddce; }
.mk-bm-v__well { padding-left: 6px; border-radius: 1px; background: rgb(0 0 0 / .2); box-shadow: inset 1px 1px 0 rgb(0 0 0 / .55), inset -1px -1px 0 rgb(255 255 255 / .14); }
.mk-bm-v__water { position: absolute; border-radius: 1px; background: repeating-linear-gradient(115deg, rgb(255 255 255 / .09) 0 3px, transparent 3px 9px), linear-gradient(180deg, #4b6f86, #35566c); }
.mk-bm-v__handle { position: absolute; width: 17px; height: 34px; box-sizing: border-box; border-radius: 1px; border: 2px solid #2b2118; background: repeating-linear-gradient(90deg, #6d5136 0 3px, #5d442c 3px 6px); }
.mk-bm-v__spin, .mk-bm-v__arrow { position: absolute; right: 0; top: 0; bottom: 0; width: 18px; background: linear-gradient(180deg, transparent calc(50% - 1px), #2b2118 calc(50% - 1px) 50%, transparent 50%), #6b563f; box-shadow: inset 1px 1px 0 rgb(255 255 255 / .2), inset -1px -1px 0 rgb(0 0 0 / .4); }
.mk-bm-v__arrow { background: #6b563f; }
.mk-bm-v__spin::before, .mk-bm-v__spin::after, .mk-bm-v__arrow::after { content: ""; position: absolute; left: 4px; border: 5px solid transparent; }
.mk-bm-v__spin::before { top: -1px; border-bottom-color: #e9ddce; }
.mk-bm-v__spin::after { bottom: -1px; border-top-color: #e9ddce; }
.mk-bm-v__arrow::after { top: 9px; border-top: 9px solid #e9ddce; }
.mk-bm-v__btn { justify-content: center; font-weight: 700; background: #45342480; background: rgb(69 52 36 / .8); box-shadow: inset 1px 1px 0 rgb(255 255 255 / .22), inset -1px -1px 0 rgb(0 0 0 / .5); }
.mk-bm-v.is-off { opacity: .5; }
`;
