// BetterMods' three big dialogs in a world as BetterUIX paints them (C#: BetterUIX/Vanilla/BetterModsIngame/*): Mod Profiles
// (GuiDialogModProfiles, native and classic layout), the mod browser (GuiDialogModDbBrowser) and the config editor
// (GuiDialogConfigEditor). Approved 2026-12-24 (docs/concepts/bettermods-windows, pictures 20 to 42; 43 is not approved yet).
// PAINT ONLY: every position, size, text and element order is BetterMods'. The numbers C# paints with come from ../ingame-bettermods-consts.js (synced); BMI holds the
// rest of BetterMods' own layout, which only this page needs. Each entry is one sheet (data-bi-sheet) of labelled states.
// Texts and sample data: ingame-bettermods-text.js.

import { esc, icon, section } from './_html.js';
import { themeToCssVars } from '../theme.js';
import { BM_ACCENT, BM_INGAME, emptyPlaces, profileAccent, profileTextRight } from '../ingame-bettermods-consts.js';
import { editorColumns } from '../mainmenu-bettermods-consts.js';
import { MODS_MOCK, MODS_STYLE, modCardLayout } from '../mainmenu-mods-consts.js';
import { styleVars as popupVars } from './mainmenu-bettermods.js';
import * as D from './ingame-bettermods-text.js';
import * as K from './mockups/kit.js';

const { I } = K;
const G = BM_INGAME;

/** The rest of BetterMods' numbers (unscaled): ModManagerLayoutRules, GuiDialogModProfiles, ModListToolbar, GuiElementVersionMenu / RenamePanel,
 *  ModDbBrowserLayout, GuiElementModRow, ConfigEditor. */
const BMI = {
  padding: 20,
  top: 30,
  titleBar: 31,
  // Mod Profiles, native layout
  nativeWidth: 940,
  nativeHeight: 640,
  nativeMinWidth: 576,
  nativeMinList: 120,
  reserve: 40,
  heightReserve: 60,
  header: 28,
  gap: 8,
  sidebar: 184,
  sidebarGap: 12,
  chipRow: 26,
  chipPadX: 10,
  statusBar: 30,
  statusButton: 26,
  filter: 240,
  filterMin: 120,
  groupLabel: 18,
  sideGap: 6,
  buttonGap: 6,
  buttonPadX: 12,
  count: 140,
  bulk: 25,
  notice: 18,
  scrollLane: 24,
  insetPad: 3,
  listPad: 5,
  cellPadX: 7,
  row: 52,
  rowGap: 4,
  rowIcon: 40,
  rowIconX: 6,
  columnGap: 10,
  rowMenu: 28,
  versionW: 64,
  versionH: 22,
  versionPadX: 6,
  versionChevron: 14,
  switchColumn: 40,
  lineOffset: 9,
  badgeH: 16,
  badgePadX: 6,
  badgeGap: 6,
  // popups
  menuMinWidth: 100,
  menuAnchorGap: 3,
  menuLine: 24,
  renameInput: 28,
  renameGap: 5,
  renameRow: 22,
  renameMin: 230,
  renameMax: 460,
  // Mod Profiles, classic layout
  classicWidth: 700,
  classicMin: 320,
  classicMinList: 92,
  classicAround: 174,
  tabRow: 30,
  tabGap: 4,
  toolbarGap: 6,
  rowShift: 40,
  // mod browser
  browserMinW: 560,
  browserMinH: 360,
  bar: 30,
  dbRow: 50,
  dbGap: 4,
  // config editor
  editorMin: 340,
  editorWidth: 640,
};

/** Line heights (px) of the game's font sizes: font extents x BetterMods' line height factor. */
const LINE = { 11: 13, 13: 16, 14: 17, 15: 18, 16: 20, 19: 24, 20: 24 };
const COLOR = {
  text: 'var(--uix-color-text)',
  muted: 'var(--uix-color-text-muted)',
  success: 'color-mix(in srgb, var(--uix-color-success) 75%, white)',
  warning: 'color-mix(in srgb, var(--uix-color-warning) 80%, white)',
  /** The lighter red the user chose for small error text (70 % danger). */
  danger: 'color-mix(in srgb, var(--uix-color-danger) 70%, white)',
};

const fill = (s, ...a) => s.replace(/\{(\d)\}/g, (_, i) => a[Number(i)]);
const clamp = (v, lo, hi) => Math.max(lo, Math.min(hi, v));
const css$ = (name) => themeToCssVars(K.theme())[name];
const family = (heading) => css$(heading ? '--uix-font-heading' : '--uix-font-body');
const ink = (s, size, { weight = 400, heading = false } = {}) => K.measure(s, `${weight} ${size}px ${family(heading)}`);
const buttonInk = (s, size) => K.measure(s, `${css$('--uix-weight-button')} ${size}px ${css$('--uix-font-button')}`);

/** BetterMods' Elide: the text cut with "..." when it is wider than w. */
function elide(text, w, size, opts) {
  if (ink(text, size, opts) <= w) return text;
  let s = text;
  while (s && ink(`${s}...`, size, opts) > w) s = s.slice(0, -1);
  return `${s.trimEnd()}...`;
}

function wrap(text, w, size) {
  const out = [];
  let line = '';
  for (const p of text.split(/(?<= )/)) {
    if (line && ink((line + p).trimEnd(), size) > w) { out.push(line.trimEnd()); line = p; } else line += p;
  }
  out.push(line.trimEnd());
  return out;
}

/** One line of text in its box, cut like BetterMods cuts it. */
function text(x, y, w, value, { size = 16, h = LINE[size], weight = 400, color = '', align = 'left', cls = '', heading = false, html = '' } = {}) {
  return `<span class="mk-bi-line" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px;line-height:${h}px;font-size:${size}px;text-align:${align};font-weight:${weight};${heading ? 'font-family:var(--uix-font-heading);' : ''}${color ? `color:${color};` : ''}"`
    + `${cls ? ` data-uix-style="${cls}"` : ''}>${html || esc(elide(value, w, size, { weight, heading }))}</span>`;
}

const at = (x, y, w, h) => K.px(K.rect(x, y, w, h));

/** One of the game's / BetterMods' text buttons (already themed in a world today). */
function button(x, y, w, h, label, { variant = 'outline', state = '', size = 15 } = {}) {
  const cls = { hover: 'is-hover', pressed: 'is-active', focus: 'mk-bi-focus' }[state] ?? '';
  return `<button type="button" class="uix-btn uix-btn--${variant} uix-btn--sm mk-bi-btn ${cls}" data-uix-style="button.${variant}"${state === 'disabled' ? ' disabled' : ''} style="${at(x, y, w, h)};--_h:${h}px;--_px:0px;--_fs:${size}px"><span>${esc(label)}</span></button>`;
}
const smallWidth = (label, padX = 10) => Math.ceil(buttonInk(label, 15)) + 2 + 2 * padX;

const scrollbar = (x, y, h, visible, scroll = 0) => {
  const track = K.rect(x + 9, y + 2, I.SCROLLBAR.thumbWidth, h - 4);
  const th = Math.max(24, Math.round(track.h * Math.min(1, visible)));
  return `<i class="uix-iface-scrollbar__track mk-abs" data-uix-style="scrollbar.track" style="${K.px(track)}"></i>`
    + (visible < 1 ? `<i class="uix-iface-scrollbar__thumb mk-abs" data-uix-style="scrollbar.thumb" style="${K.px({ ...track, y: track.y + Math.round((track.h - th) * scroll), h: th })}"></i>` : '');
};

/** Inset + clipped content + scrollbar 3 px right of it (ElementStdBounds.VerticalScrollbar). */
function well(x, y, w, h, inner, { contentH = h, scroll = 0, cls = 'bettermods.body' } = {}) {
  const p = BMI.insetPad;
  const view = h - 2 * p;
  return `<div class="uix-iface-inset mk-abs" data-uix-style="${cls}" style="${at(x, y, w, h)}"></div>`
    + `<div class="mk-abs mk-bi-clip" style="${at(x + p, y + p, w - 2 * p, view)}"><div class="mk-abs" style="left:0;top:${-Math.round(Math.max(0, contentH - view) * scroll)}px;width:${w - 2 * p}px;height:${contentH}px">${inner}</div></div>`
    + scrollbar(x + w + 3, y, h, view / contentH, scroll);
}

/** Text input / drop-down of the game (themed in a world today). */
const field = (x, y, w, h, value, { placeholder = false, dropdown = false, open = false, invalid = false, off = false, focus = false } = {}) =>
  `<span class="mk-bi-field${invalid ? ' is-invalid' : ''}${open ? ' is-open' : ''}${focus ? ' is-focus' : ''}${off ? ' mk-bi-off' : ''}" data-uix-style="${dropdown ? 'dropdown' : invalid ? 'input.invalid' : 'input'}" style="${at(x, y, w, h)}"><b${placeholder ? ` style="color:${COLOR.muted}"` : ''}>${esc(value)}${focus ? '<i class="mk-bi-caret"></i>' : ''}</b>${dropdown ? `<i class="mk-bi-field__chev">${icon(open ? 'chevron-up' : 'chevron-down', { size: 12 })}</i>` : ''}</span>`;

/** The open list of a drop-down (dropdown.menu / dropdown.option). sel: chosen index (or Set with multi), hover: index. */
function dropMenu(x, y, w, options, { sel = -1, hover = -1, multi = false } = {}) {
  const chosen = (i) => (multi ? sel.has(i) : sel === i);
  // The wrapper: the row rules of controls.css look for data-multi on the menu's parent.
  return `<div style="display:contents"${multi ? ' data-multi' : ''}><div class="uix-iface-vdrop__menu mk-bi-menu" data-uix-style="dropdown.menu" style="left:${x}px;top:${y}px;width:${w}px">`
    + options.map((o, i) => `<div class="uix-iface-vdrop__option${i === hover ? ' is-active' : ''}" data-uix-style="${chosen(i) && !multi ? 'dropdown.option.selected' : 'dropdown.option'}" aria-selected="${chosen(i)}">${multi ? `<span class="uix-iface-vdrop__check" data-uix-style="checkbox">${icon('check', { size: 10 })}</span>` : ''}${esc(o)}</div>`).join('') + '</div></div>';
}

/** The game's dialog around BetterMods' content (content coordinates start at the dialog padding). over: popups drawn last, uncut. */
function dialog(name, w, h, inner, over = '', movable = 'Movable') {
  const P = BMI.padding;
  const box = `left:${P - 1}px;top:${P - 1}px;width:${w}px;height:${h}px`;
  const html = K.win({ w: w + 2 * P, h: h + 2 * P, title: name, barHeight: BMI.titleBar, body: `<div class="mk-abs" style="${box}">${inner}</div>` }).replace(/>Movable</, `>${esc(movable)}<`);
  return { w: w + 2 * P, h: h + 2 * P, html: html + (over ? `<div class="mk-abs" style="${box}">${over}</div>` : '') };
}

/** "Nothing found" in the middle of a list h high (UixBetterModsIngameLayout.EmptyPlaces): a low list has no room for the icon. */
function emptyText(filter, h) {
  const p = emptyPlaces(h);
  const line = (y, size, color, weight, value) => `<span class="mk-abs" style="left:0;width:100%;top:calc(50% + ${y - LINE[size] / 2}px);height:${LINE[size]}px;line-height:${LINE[size]}px;text-align:center;white-space:nowrap;font-size:${size}px;color:${color};font-weight:${weight}">${esc(value)}</span>`;
  return `<div class="mk-abs" data-uix-style="mods.empty" style="left:0;top:0;width:100%;height:${h}px;color:${COLOR.muted}">`
    + (p.icon ? `<span class="mk-abs" style="left:calc(50% - ${G.emptyIcon / 2}px);top:calc(50% + ${G.emptyIconY - G.emptyIcon / 2}px);height:${G.emptyIcon}px">${icon('search', { size: G.emptyIcon })}</span>` : '')
    + line(p.lineY, G.emptyLineSize, COLOR.text, 'var(--uix-weight-heading)', `No mods match "${filter}"`)
    + line(p.hintY, G.emptyHintSize, COLOR.muted, 400, 'The filter looks at mod names and mod ids.') + '</div>';
}

const even = (v) => Math.round(v / 2) * 2;
const modVars = () => `--mods-off:${MODS_STYLE.offContentAlpha};--mods-err-mix:${MODS_STYLE.errorFillMix * 100}%;--mods-hover:${MODS_STYLE.hoverFillAlpha * 100}%;--mods-icon-bg:${MODS_MOCK.iconBackground};--mods-remote:${MODS_STYLE.remoteVersionAlpha};${popupVars()}`;

/** The game window (W x H px at a GUI scale) with the dialog centred, or a crop of it. crop: margin around the dialog | rect. */
function stage(win, { W = 1280, H = 720, scale = 1, crop = null } = {}) {
  const uw = W / scale;
  const uh = H / scale;
  const x = Math.round((uw - win.w) / 2);
  const y = Math.round((uh - win.h) / 2);
  const v = crop === null ? K.rect(0, 0, uw, uh)
    : typeof crop === 'number' ? K.rect(Math.max(0, x - crop), Math.max(0, y - crop), even(Math.min(uw, win.w + 2 * crop)), even(Math.min(uh, win.h + 2 * crop)))
      : K.rect(x + crop.x, y + crop.y, crop.w, crop.h);
  return `<div class="mk-bi-frame" style="width:${v.w * scale}px;height:${v.h * scale}px"><div class="mk-bi-world" style="left:${-v.x}px;top:${-v.y}px;width:${uw}px;height:${uh}px;zoom:${scale};${modVars()}"><div class="mk-hud__scene"></div>${K.hotbar({ screen: { w: uw, h: uh }, entries: [['torch', 4], ['bread', 2], null, ['pot']] })}`
    + `<div class="mk-abs" style="${at(x, y, win.w, win.h)}">${win.html}</div></div></div>`;
}

const cell = (label, html, note = '') => `<figure class="mk-bi-cell"><figcaption><b>${esc(label)}</b>${note ? ` <span>${esc(note)}</span>` : ''}</figcaption>${html}</figure>`;
const sheet = (name, cells, { cols = 1, note = '' } = {}) => `<div class="mk-bi-sheet" data-bi-sheet><h5>${esc(name)}</h5>${note ? `<p>${esc(note)}</p>` : ''}<div class="mk-bi-grid" style="grid-template-columns:repeat(${cols}, max-content)">${cells.join('')}</div></div>`;
/** A strip on the dialog's own background (single rows, popups). */
const strip = (w, h, inner) => `<div class="mk-bi-frame mk-bi-strip" style="width:${w}px;height:${h}px;${modVars()}">${inner}</div>`;

// ---------- mod rows (native layout) ----------

const badge = (tone, label, w) => `<span class="uix-badge uix-badge--${tone} mk-bi-badge" data-uix-style="badge.${tone}" style="width:${w}px;height:${BMI.badgeH}px">${esc(label)}</span>`;

/** The notice line while nothing more urgent is up: BetterMods' update hint, else its default sentence. */
function noticeOf(mods, L) {
  const ups = mods.filter((m) => m.update).length;
  return ups ? [fill(ups > 1 ? L.hintMany ?? L.hint : L.hint, ups, mods.filter((m) => m.older).length), 'success'] : [L.notice, ''];
}

/** BetterMods' badges of a row in its order: type, Core, update, retracted. */
function badgesOf(m, L) {
  const out = [];
  if (m.type) out.push(['secondary', L[m.type]]);
  if (m.core) out.push(['info', L.core]);
  if (m.update) out.push(['success', fill(L.update, m.update)]);
  if (m.older) out.push(['warning', fill(L.update, m.older)]);
  if (m.retracted) out.push(['warning', L.retracted]);
  return out;
}

const modIcon = (m, box, size) => `<span class="uix-mods-icon" data-uix-style="mods.card.icon" style="--_hue:${m.hue};width:${box}px;height:${box}px">${icon(m.icon, { size })}</span>`;

/** The on / off control: BetterUIX's switch at 75 %, as on the main menu. */
function modSwitch(cx, cy, on) {
  const side = 27;
  return `<span class="uix-mods-card__switch mk-abs" style="${at(cx - side / 2, cy - side / 2, side, side)}"><input type="checkbox" role="switch" class="uix-switch" data-uix-style="${on ? 'switch.checked' : 'switch'}" aria-label="On"${on ? ' checked' : ''}></span>`;
}

/** One 52 px row, w = cell width. hover: '' | 'row' | 'version' | 'menu'. */
function modRow(m, w, y, { L = D.TEXT.en, hover = '' } = {}) {
  const B = BMI;
  const split = w - 2 * B.cellPadX - B.switchColumn;
  const verX = split - B.columnGap - B.versionW;
  const menuX = verX - B.columnGap - B.rowMenu;
  const tx = B.rowIconX + B.rowIcon + B.columnGap;
  const tw = menuX - B.columnGap - tx;
  const mid = B.row / 2;
  const badges = badgesOf(m, L).map(([tone, label]) => [tone, label, Math.ceil(ink(label, 11, { weight: 700 })) + 2 * B.badgePadX]);
  const room = Math.max(60, tw - badges.reduce((n, b) => n + b[2] + B.badgeGap, 0));
  const shown = elide(m.name, room, 16, { weight: 700, heading: true });
  let bx = tx + ink(shown, 16, { weight: 700, heading: true });
  const badgeHtml = badges.map(([tone, label, bw]) => {
    const x = bx + B.badgeGap;
    bx = x + bw;
    return bx > tx + tw + 1 ? '' : `<span class="mk-abs" style="${at(x, mid - B.lineOffset - B.badgeH / 2, bw, B.badgeH)}">${badge(tone, label, bw)}</span>`;
  }).join('');
  const sub = m.error ? fill(L.error, m.error) : `${m.author} - ${m.desc}`;
  const picker = (m.versions ?? 1) > 1;
  let version = '';
  if (m.version) {
    const v = elide(`v${m.version}`, B.versionW - 2 * B.versionPadX - (picker ? B.versionChevron : 0) + (picker ? 0 : 12), 14);
    const vw = Math.ceil(ink(v, 14)) + (picker ? 2 * B.versionPadX + B.versionChevron : 0);
    const r = at(verX + B.versionW - vw, mid - B.versionH / 2, vw, B.versionH);
    version = !picker ? text(verX + B.versionW - vw - 4, mid - 11, vw + 4, v, { size: 14, h: 22, align: 'right', color: COLOR.muted, cls: 'label.muted' })
      : `<span class="uix-mods-version is-picker mk-abs mk-bi-ver${hover === 'version' ? ' is-hover' : ''}" data-uix-style="mods.card.version" style="${r}">${esc(v)}${icon('chevron-down', { size: 12 })}</span>`;
  }
  const menu = !m.actions ? '' : `<button type="button" class="uix-mods-iconbtn mk-abs${hover === 'menu' ? ' is-hover' : ''}" data-uix-style="mods.cardbutton.icon" aria-label="Actions" style="${at(menuX, mid - 14, 28, 28)}">${icon('more', { size: 14 })}</button>`;
  const state = m.error ? 'error' : m.on ? 'on' : 'off';
  const cls = { error: 'mods.card.error', on: 'mods.card', off: 'mods.card.off' }[state];
  const body = `<span class="mk-abs" style="${at(B.rowIconX, mid - 20, 40, 40)}">${modIcon(m, 40, 22)}</span>`
    + text(tx, mid - B.lineOffset - 10, tw, shown, { size: 16, weight: 700, heading: true }) + badgeHtml
    + text(tx, mid + B.lineOffset - 8.5, tw, sub, { size: 14, color: m.error ? COLOR.danger : COLOR.muted, cls: 'mods.note' }) + menu + version;
  const boxX = w - 2 * B.cellPadX - 16.5 + B.cellPadX;
  return `<div class="mk-abs" style="${at(0, y, w, B.row)}">`
    + (`<div class="uix-mods-card mk-bi-card${hover ? ' is-hover' : ''}" data-uix-style="${cls}" data-state="${state}"></div>`)
    + body
    + (state === 'off' ? (`<span class="uix-mods-card__dim mk-bi-dim" data-uix-style="mods.card.dim" style="${at(2, 2, split - 2, B.row - 4)}"></span>`) : '')
    + modSwitch(boxX, mid, m.on) + '</div>';
}

// ---------- popups of Mod Profiles ----------

/** GuiElementVersionMenu: right edge on the version button's right edge, 3 px under it. mode: list | loading. */
function versionMenu(right, y, { entries = D.VERSIONS, hover = 1, status = '' } = {}) {
  const B = BMI;
  const lead = G.menuEntryX + G.menuMarker + G.menuMarkerGap;
  const widest = Math.max(...entries.map(([t, hint]) => ink(t, 16) + (hint ? 10 + ink(hint, 14) : 0)), status ? ink(status, 14) : 0);
  const w = Math.ceil(Math.max(B.menuMinWidth, 2 * G.menuPad + lead + widest + G.menuEntryX));
  const h = 2 * G.menuPad + (entries.length + (status ? 1 : 0)) * (B.menuLine + 6);
  const rows = entries.map(([t, hint, flags], i) => {
    const f = (k) => flags.split(' ').includes(k);
    const color = f('more') ? 'color-mix(in srgb, var(--uix-color-primary) 70%, white)' : '';
    return `<div class="mk-bi-entry${f('sel') ? ' is-sel' : ''}${i === hover ? ' is-hover' : ''}" data-uix-style="${f('sel') ? 'dropdown.option.selected' : f('db') ? 'mods.version.remote' : 'bettermods.menu.entry'}" style="top:${G.menuPad - 1 + i * (B.menuLine + 6)}px;height:${B.menuLine + 6}px;padding-left:${G.menuEntryX}px">`
      + `<i style="width:${G.menuMarker}px;margin-right:${G.menuMarkerGap}px">${f('sel') ? icon('check', { size: 14 }) : f('db') ? icon('download', { size: 13 }) : ''}</i><span${f('db') ? ' class="is-db"' : ''}${color ? ` style="color:${color}"` : ''}>${esc(t)}</span>${hint ? `<small${f('warn') ? ` style="color:${COLOR.warning}"` : ''}>${esc(hint)}</small>` : ''}</div>`;
  }).join('') + (status ? `<div class="mk-bi-entry" style="top:${G.menuPad - 1 + entries.length * (B.menuLine + 6)}px;height:${B.menuLine + 6}px;padding-left:${lead}px"><small style="margin:0">${esc(status)}</small></div>` : '');
  return `<div class="mk-bi-popup" data-uix-style="bettermods.popup" style="${at(right - w, y, w, h)}">${rows}</div>`;
}

/** GuiElementRenamePanel. mode: rename | blank | confirm. */
function renamePanel(x, y, value, { mode = 'rename', itemW = BMI.sidebar } = {}) {
  const B = BMI;
  const status = { rename: 'Enter saves, Esc cancels', blank: 'Name cannot be empty', confirm: 'Click again to delete' }[mode];
  const bw = Math.ceil(Math.max(buttonInk('Delete', 14), buttonInk('Confirm', 14))) + 20;
  const w = clamp(Math.ceil(12 + bw + 12 + ink('Enter saves, Esc cancels', 14)), Math.max(B.renameMin, itemW), B.renameMax);
  const h = 2 * G.renamePad + B.renameInput + B.renameGap + B.renameRow;
  const rowY = G.renamePad + B.renameInput + B.renameGap;
  const inner = field(G.renamePad, G.renamePad, w - 12, B.renameInput, mode === 'blank' ? '' : value, { invalid: mode === 'blank', focus: mode !== 'confirm' })
    + (button(G.renamePad, rowY, bw, B.renameRow, mode === 'confirm' ? 'Confirm' : 'Delete', { variant: mode === 'confirm' ? 'danger' : 'outline', size: 14 }))
    + text(G.renamePad + bw + 8, rowY, w - 12 - bw - 8, status, { size: 14, h: B.renameRow, align: 'right', color: mode === 'rename' ? COLOR.muted : COLOR.danger, cls: mode === 'rename' ? 'mods.note' : 'bettermods.status' });
  return `<div class="mk-bi-popup" data-uix-style="bettermods.popup" style="${at(x, y, w, h)}"><div class="mk-abs" style="left:-1px;top:-1px">${inner}</div></div>`;
}

// ---------- Mod Profiles, native layout ----------

const CHIP_MATCH = [() => true, (m) => m.on, (m) => !m.on, (m) => m.update || m.older, (m) => m.type === 'Code', (m) => m.type === 'Content'];

/**
 * o: lang, W, H, scale (game window), profiles, viewed, mods, chip, sort, filter, empty, notice [text, tone], scroll,
 * hover { mod id: part }, hoverProfile, menu (mod id with the open version menu), rename (profile index), configs (Other configs).
 */
function native(o = {}) {
  const B = BMI;
  const L = D.TEXT[o.lang ?? 'en'];
  const scale = o.scale ?? 1;
  const uw = (o.W ?? 1280) / scale;
  const uh = (o.H ?? 720) / scale;
  const w = Math.min(B.nativeWidth, uw - 2 * B.padding - B.reserve);
  const h = Math.min(B.nativeHeight, uh - 2 * B.padding - B.top - B.heightReserve);
  const T = B.top;
  const profiles = (o.profiles ?? D.PROFILES).map((p, i) => ({ ...p, name: o.lang && o.lang !== 'en' && i % 2 === 0 && L.names[i / 2] ? L.names[i / 2] : p.name }));
  const viewed = o.viewed ?? Math.max(0, profiles.findIndex((p) => p.applied));
  const applied = profiles.find((p) => p.applied) ?? profiles[0];
  const all = o.mods ?? D.MODS;
  const parts = [];
  const over = [];
  const hbtn = (label) => Math.ceil(buttonInk(label, 15)) + 2 * B.buttonPadX;

  // header row
  const bw = hbtn(L.browse);
  parts.push(button(w - bw, T, bw, B.header, L.browse));
  let headRight = w - bw;
  if (o.configs ?? true) {
    const cw = hbtn(L.configs);
    headRight -= B.buttonGap + cw;
    parts.push(button(headRight, T, cw, B.header, L.configs));
  }
  parts.push(text(0, T, headRight - B.gap, L.heading, { size: 20, h: 28, heading: true, weight: 'var(--uix-weight-heading)', cls: 'label' }));

  // chrome
  const bodyTop = T + B.header + B.gap;
  const barY = T + h - B.statusBar;
  const bodyBottom = barY - B.gap;
  const rule = 'mk-bi-rule';
  parts.push(`<i class="${rule} mk-abs" data-uix-style="separator" style="${at(B.sidebar + B.sidebarGap / 2, bodyTop, 1, bodyBottom - bodyTop)}"></i><i class="${rule} mk-abs" data-uix-style="statusbar" style="${at(0, barY, w, 1)}"></i>`);

  // sidebar
  const hint = wrap(viewed === profiles.indexOf(applied) ? L.viewing : fill(L.viewingOther, profiles[viewed].name), B.sidebar, 14);
  const exportY = bodyBottom - B.header;
  const applyY = exportY - B.sideGap - B.header;
  const hintY = applyY - B.sideGap - hint.length * LINE[14];
  parts.push(text(0, bodyTop, B.sidebar, L.profiles, { size: 14, h: B.groupLabel, color: COLOR.muted, cls: 'mods.note' }));
  const listY = bodyTop + B.groupLabel + B.sideGap;
  const pitch = G.profileItem + G.profileGap;
  const listRoom = hintY - B.sideGap - B.header - B.sideGap - listY;
  const listH = Math.min(profiles.length * pitch - G.profileGap, listRoom);
  const items = profiles.map((p, i) => {
    const on = i === viewed;
    const room = profileTextRight(B.sidebar, p.applied, 1) - G.profileLabelX;
    const bar = on ? `<i class="mk-bi-accent mk-abs" data-uix-style="mods.profile.accent" style="${K.px(profileAccent(K.rect(0, 0, B.sidebar, G.profileItem), 1))};border-radius:${BM_ACCENT.radius}px"></i>` : '';
    const label = text(G.profileLabelX, 0, room, p.name, { size: 16, h: G.profileItem, weight: on ? 700 : 400 });
    const dot = !p.applied ? '' : '<span class="uix-mods-tab__applied mk-bi-dot" data-uix-style="mods.profiletab.applied"></span>';
    const cls = `${on ? ' is-on' : ''}${i === o.hoverProfile ? ' is-hover' : ''}`;
    return `<div class="${'mk-bi-nav'}${cls} mk-abs" data-uix-style="${on ? 'nav.item.selected' : 'nav.item'}" style="${at(0, i * pitch, B.sidebar, G.profileItem)}">${bar}${label}${dot}</div>`;
  }).join('');
  parts.push(`<div class="mk-abs mk-bi-clip" style="${at(0, listY, B.sidebar, listH)}">${items}</div>`);
  parts.push(button(0, listY + listH + B.sideGap, B.sidebar, B.header, L.add));
  parts.push(hint.map((t, i) => text(0, hintY + i * LINE[14], B.sidebar, t, { size: 14, color: COLOR.muted, cls: 'mods.note' })).join(''));
  parts.push(button(0, applyY, B.sidebar, B.header, L.apply, { variant: 'primary'}));
  parts.push(button(0, exportY, B.sidebar, B.header, L.export));

  // toolbar
  const mx = B.sidebar + B.sidebarGap;
  const mw = w - mx;
  const sortW = Math.max(...L.sorts.map((s) => Math.ceil(buttonInk(s, 15)))) + B.buttonPadX + 1;
  const countW = Math.min(B.count, mw / 3);
  const filterW = clamp(mw - B.bulk - sortW - 3 * B.gap - countW, B.filterMin, B.filter);
  const shownMods = o.empty ? [] : all.filter(CHIP_MATCH[o.chip ?? 0]);
  const onCount = all.filter((m) => m.on).length;
  const count = fill(L.count, onCount, all.length);
  parts.push(field(mx, bodyTop, filterW, B.header, o.filter ?? L.filter, { placeholder: !o.filter }));
  parts.push(button(mx + filterW + B.gap, bodyTop, sortW, B.header, L.sorts[o.sort ?? 0]));
  const bulkX = w - B.bulk;
  const countX = mx + filterW + B.gap + sortW + B.gap;
  parts.push(text(countX, bodyTop, bulkX - B.gap - countX, o.filter || o.chip ? `${fill(L.shown, shownMods.length)} · ${count}` : count, { size: 14, h: 28, align: 'right', color: COLOR.muted, cls: 'label.muted' }));
  parts.push(`<input type="checkbox" class="uix-checkbox mk-bi-bulk" data-uix-style="${o.empty ? 'checkbox' : 'mods.bulk.mixed'}"${o.empty ? '' : ' data-bi-mixed'} aria-label="All shown mods" style="${at(bulkX + 3.5, bodyTop + 5, 18, 18)}">`);

  // chips: only those that fit are drawn (ChipsThatFit)
  const chipY = bodyTop + B.header + B.gap;
  let cx = 0;
  L.chips.forEach((label, i) => {
    const cw = Math.ceil(ink(`${label}  00`, 14)) + 2 * B.chipPadX;
    if (cx + cw <= mw) {
      const sel = i === (o.chip ?? 0);
      parts.push(`<button type="button" class="${'uix-chip'} mk-bi-chip${i === o.hoverChip ? ' is-hover' : ''}" aria-pressed="${sel}" data-uix-style="${sel ? 'chip.selected' : 'chip'}" style="${at(mx + cx, chipY, cw, B.chipRow)}">${esc(label)}<span>${all.filter(CHIP_MATCH[i]).length}</span></button>`);
    }
    cx += cw + B.gap;
  });

  // notice, list
  const noticeY = chipY + B.chipRow + B.gap;
  const [note, tone] = o.notice === 'done' ? [fill(L.done, applied.name), 'success'] : o.notice ?? noticeOf(all, L);
  parts.push(text(mx, noticeY, mw, wrap(note, mw, 14)[0], { size: 14, h: B.notice, color: COLOR[tone] ?? COLOR.muted, cls: 'mods.note' }));
  const top = noticeY + B.notice + B.gap;
  const insetW = mw - B.scrollLane - 3;
  const cellW = insetW - 2 * B.insetPad - 2 * B.listPad;
  const rowPitch = B.row + B.rowGap;
  const contentH = shownMods.length * rowPitch - B.rowGap + 2 * B.listPad;
  const rows = shownMods.map((m, i) => modRow(m, cellW, B.listPad + i * rowPitch, { L, hover: m.id === o.menu ? 'version' : o.hover?.[m.id] })).join('');
  const emptyHtml = o.empty ? emptyText(o.filter, bodyBottom - top - 2 * B.insetPad) : '';
  parts.push(well(mx, top, insetW, bodyBottom - top, `<div class="mk-abs" style="left:${B.listPad}px;top:0">${rows}</div>${emptyHtml}`, { contentH: Math.max(bodyBottom - top - 6, contentH), scroll: o.scroll ?? 0 }));

  // status bar
  const closeW = hbtn(L.close);
  const ups = all.filter((m) => m.update || m.older).length;
  parts.push(text(4, barY + 6, w - closeW - 12, [fill(L.on, all.length, onCount), ups ? fill(L.updates[ups === 1 ? 0 : 1], ups) : '', fill(L.applied, applied.name)].filter(Boolean).join(' · '), { size: 14, h: 18, color: COLOR.muted, cls: 'statusbar' }));
  parts.push(button(w - closeW, barY + 3, closeW, B.statusButton, L.close));

  if (o.menu) {
    const i = shownMods.findIndex((m) => m.id === o.menu);
    const verRight = mx + B.insetPad + B.listPad + cellW - 2 * B.cellPadX - B.switchColumn - B.columnGap;
    over.push(versionMenu(verRight, top + B.insetPad + B.listPad + i * rowPitch + B.row / 2 + B.versionH / 2 + B.menuAnchorGap));
  }
  if (o.rename !== undefined) over.push(renamePanel(0, listY + o.rename * pitch + G.profileItem + 3, profiles[o.rename].name, { mode: o.renameMode }));
  return dialog(L.title, w, T + h, parts.join(''), over.join(''), L.movable);
}

// ---------- Mod Profiles, classic layout ----------

/** o: W, H, scale, profiles, viewed, mods, tabScroll 0..1, scroll, filter with empty (no mod matches it). */
function classic(o = {}) {
  const B = BMI;
  const L = D.TEXT.en;
  const uw = (o.W ?? 1280) / (o.scale ?? 1);
  const uh = (o.H ?? 720) / (o.scale ?? 1);
  const w = clamp(uw - 2 * B.padding - B.reserve, B.classicMin, B.classicWidth);
  // BetterMods' DialogHeights.ProfileList: the list gives way until the dialog fits, down to about one card.
  const listH = Math.min(clamp(uh - 260, 200, 520) - B.rowShift, Math.max(uh - B.classicAround - B.rowShift, B.classicMinList));
  const profiles = o.profiles ?? D.PROFILES;
  const viewed = o.viewed ?? 0;
  const mods = o.mods ?? D.MODS;
  const parts = [];
  // tabs
  let x = 0;
  const tabs = [...profiles.map((p) => p.name), '+'].map((name, i) => {
    const tw = Math.ceil(ink(name, 16)) + 2 * G.tabPadX + 1;
    const on = i === viewed;
    const cls = 'uix-mods-tab mk-bi-tab';
    const html = `<span class="${cls}${on ? ' is-on' : ''}${i === o.hoverTab ? ' is-hover' : ''}" aria-selected="${on}" data-uix-style="${on ? 'mods.profiletab.viewed' : 'mods.profiletab'}" style="${at(x, 0, tw, B.tabRow)}">${esc(name)}</span>`;
    x += tw + B.tabGap;
    return html;
  }).join('');
  const tabShift = Math.round(Math.max(0, x - B.tabGap - w) * (o.tabScroll ?? 0));
  parts.push(`<div class="mk-abs mk-bi-clip${' mk-bi-tabs'}" style="${at(0, B.top, w, B.tabRow)}"><div class="mk-abs" style="left:${-tabShift}px;top:0">${tabs}</div></div>`);
  // toolbar
  const barY = B.top + B.tabRow + 4 + B.toolbarGap;
  const cellW = w - 2 * B.insetPad - 2 * B.listPad;
  const card = modCardLayout(cellW);
  const boxX = B.insetPad + B.listPad + cellW - B.cellPadX - 29;
  const sortW = Math.max(...L.sorts.map((s) => Math.ceil(buttonInk(s, 15)))) + B.buttonPadX + 1;
  const filterW = Math.min(220, boxX - sortW - 40 - 3 * B.toolbarGap);
  parts.push(field(0, barY, filterW, B.header, o.filter ?? L.filter, { placeholder: !o.filter }), button(filterW + B.toolbarGap, barY, sortW, B.header, L.sorts[0]));
  const cx = filterW + sortW + 2 * B.toolbarGap;
  parts.push(text(cx, barY, boxX - B.toolbarGap - cx, (o.empty ? `${fill(L.shown, 0)} · ` : '') + fill(L.count, mods.filter((m) => m.on).length, mods.length), { size: 14, h: 28, align: 'right', color: COLOR.muted, cls: 'label.muted' }));
  parts.push(`<input type="checkbox" class="uix-checkbox mk-bi-bulk" data-uix-style="${o.empty ? 'checkbox' : 'mods.bulk.mixed'}"${o.empty ? '' : ' data-bi-mixed'} aria-label="All shown mods" style="${at(boxX + 3.5, barY + 5, 18, 18)}">`);
  // list
  const top = B.top + B.tabRow + 4 + B.rowShift;
  const pitch = card.height + 5;
  const shown = o.empty ? [] : mods;
  const contentH = Math.max(listH - 2 * B.insetPad, shown.length * pitch - 5 + 2 * B.listPad);
  parts.push(well(0, top, w, listH, `${o.empty ? emptyText(o.filter, listH - 2 * B.insetPad) : ''}<div class="mk-abs" style="left:${B.listPad}px;top:0">${shown.map((m, i) => modCard(m, cellW, B.listPad + i * pitch, { L, hover: o.hover === m.id })).join('')}</div>`, { contentH, scroll: o.scroll ?? 0 }));
  // notice, buttons
  const [note, tone] = noticeOf(mods, L);
  parts.push(text(0, top + listH + 8, w, wrap(note, w, 14)[0], { size: 14, h: 22, color: COLOR[tone] ?? COLOR.muted, cls: 'mods.note' }));
  const by = top + listH + 8 + 22 + 6;
  const full = w + 27;
  const bwOf = (label) => Math.max(80, smallWidth(label));
  const browse = 'Browse mods online';
  const centre = Math.round((full - bwOf(browse)) / 2);
  parts.push(button(0, by, bwOf(L.apply), 34, L.apply, { variant: 'primary'}), button(centre, by, bwOf(browse), 34, browse), button(full - bwOf(L.close), by, bwOf(L.close), 34, L.close));
  const ex = bwOf(L.apply) + 6;
  if (ex + bwOf(L.export) < centre - 6) parts.push(button(ex, by, bwOf(L.export), 34, L.export));
  const cfg = full - bwOf(L.close) - 6 - bwOf(L.configs);
  if (cfg > centre + bwOf(browse) + 6) parts.push(button(cfg, by, bwOf(L.configs), 34, L.configs));
  return dialog(L.title, full, by + 34, parts.join(''));
}

/** One card of the classic list: the approved main-menu card (mods.card, UixModCardLayout). */
function modCard(m, w, y, { L, hover }) {
  const C = modCardLayout(w);
  const state = m.error ? 'error' : m.on ? 'on' : 'off';
  const cls = { error: 'mods.card.error', on: 'mods.card', off: 'mods.card.off' }[state];
  const picker = (m.versions ?? 1) > 1;
  const v = m.version ? `v${m.version}` : '';
  const vw = Math.ceil(ink(v, 14)) + (picker ? 26 : 2);
  const vx = C.textRight - vw;
  const t = C.topLine;
  const right = vx - (m.update || m.older ? 24 : 0) - 10;
  const name = m.name;
  const type = m.type ? [['secondary', L[m.type]], ...(m.core ? [['info', L.core]] : [])].map(([tone, label]) => [tone, label, Math.ceil(ink(label, 11, { weight: 700 })) + 12]) : [];
  const shown = elide(name, right - t.x - type.reduce((n, b) => n + b[2] + 6, 0), 18, { heading: true, weight: 600});
  let bx = t.x + ink(shown, 18, { heading: true, weight: 600}) + 6;
  const badges = type.map(([tone, label, bw]) => { const s = `<span class="mk-abs" style="${at(bx, t.y + 3, bw, 16)}">${badge(tone, label, bw)}</span>`; bx += bw + 6; return s; }).join('');
  const offer = m.update ?? m.older;
  let btnX = C.textRight;
  const own = m.id === 'bettermods';
  // right to left: the update label, then the buttons in BetterMods' order
  const labels = [offer ? `${offer} available` : '', m.actions ? 'Open mod page' : '', own || m.id === 'hearth' ? 'Settings' : '', own ? 'Add Shortcut' : '', own ? 'Copy Steam options' : ''].filter(Boolean);
  // a row that is too narrow loses the mod page button first
  if (labels.reduce((n, l) => n + Math.ceil(buttonInk(l, 13)) + 24, -6) > C.textRight - C.textX) labels.splice(labels.indexOf('Open mod page'), 1);
  const actions = labels.map((label, i) => {
    const bw = Math.ceil(buttonInk(label, 13)) + 18;
    btnX -= bw;
    const off = label === 'Add Shortcut';
    const box = at(btnX, C.buttonRow.y, bw, 22);
    let html;
    if (offer && i === 0) html = text(btnX, C.buttonRow.y, bw, label, { size: 14, h: 22, align: 'center', color: m.update ? COLOR.success : COLOR.warning, cls: 'mods.updatestatus' });
    else html = `<button type="button" class="uix-mods-cardbtn mk-abs" data-uix-style="mods.cardbutton${off ? '.disabled' : ''}"${off ? ' data-style="disabled" aria-disabled="true"' : ''} style="${box}">${label}</button>`;
    btnX -= 6;
    return html;
  }).join('');
  // the card shows a load error only; author and description are in BetterMods' tooltip
  const sub = m.error ? fill(L.error, m.error) : '';
  const mark = offer ? (`<span class="uix-mods-umark mk-abs" data-uix-style="mods.updatestatus" style="left:${vx - 22}px;top:${t.y + 3}px">${icon('alert-triangle', { size: 16 })}</span>`) : '';
  const version = !v ? '' : picker ? (`<span class="uix-mods-version is-picker mk-abs mk-bi-ver" data-uix-style="mods.card.version" style="${at(vx, t.y, vw, 22)}">${esc(v)}${icon('chevron-down', { size: 12 })}</span>`)
    : text(vx - 4, t.y, vw + 4, v, { size: 14, h: 22, align: 'right', color: COLOR.muted, cls: 'label.muted' });
  return `<div class="mk-abs" style="${at(0, y, w, C.height)}">`
    + (`<div class="uix-mods-card mk-bi-card${hover ? ' is-hover' : ''}" data-uix-style="${cls}" data-state="${state}"></div>`)
    + `<span class="mk-abs" style="${at(C.icon.x, C.icon.y, C.icon.w, C.icon.h)}">${modIcon(m, 88, 44)}</span>`
    + text(t.x, t.y, Math.max(20, right - t.x), shown, { size: 18, h: 22, heading: true, weight: 600}) + badges + mark + version
    + text(C.middle.x, C.middle.y, C.middle.w, sub, { size: 14, h: 20, color: m.error ? COLOR.danger : COLOR.muted, cls: 'mods.note' }) + actions
    + (state === 'off' ? (`<span class="uix-mods-card__dim mk-bi-dim" data-uix-style="mods.card.dim" style="${at(2, 2, C.clickSplit - 2, C.height - 4)}"></span>`) : '')
    + modSwitch(boxCentre(w), C.topLineCentre, m.on) + '</div>';
}
const boxCentre = (w) => w - BMI.cellPadX - 16.5;

// ---------- mod browser ----------

const browserSize = ({ W = 1280, H = 720, scale = 1 } = {}) => {
  const uw = W / scale;
  const uh = H / scale;
  return { w: Math.max(BMI.browserMinW, Math.min(0.7 * uw, uw - 80)), h: Math.max(BMI.browserMinH, Math.min(0.72 * uh, uh - 120)) };
};
const FACETS = [['Side', 44, 120, 'All sides'], ['Type', 44, 140, 'All types'], ['Tags', 44, 150, ''], ['Show', 48, 150, 'All mods'], ['Game', 48, 160, 'Any game version']];

/** GuiElementModRow: one row of the mod DB list. hover: '' | 'row' | 'author'. */
function dbRow([name, author, summary, downloads, hue, ic, installed], w, y, { hover = '' } = {}) {
  const meta = `${downloads} downloads`;
  const mw = Math.ceil(ink(meta, 14)) + 2;
  const tx = 5 + 40 + 8;
  const tw = w - 5 - tx;
  const by = ink('by ', 14);
  const aw = Math.min(tw - by, ink(author, 14));
  const link = 'color-mix(in srgb, var(--uix-color-primary) 70%, white)';
  return `<div class="mk-abs" style="${at(0, y, w, BMI.dbRow)}">${`<div class="uix-bmp-row mk-bi-card${hover ? ' is-hover' : ''}" data-uix-style="bettermods.browse.row"></div>`}`
    + (`<span class="uix-bmp-row__logo mk-abs" data-uix-style="bettermods.browse.logo" style="${at(5, 5, 40, 40)};--_hue:${hue}">${icon(ic, { size: 22 })}</span>`)
    + text(tx, 3, tw - mw - 10, (installed ? '[installed]  ' : '') + name, { size: 19, weight: 700, heading: true }) + text(w - 5 - mw, 6, mw, meta, { size: 14, align: 'right', color: COLOR.muted, cls: 'label.muted' })
    + text(tx, 26, by + 4, 'by', { size: 14, color: COLOR.muted }) + text(tx + by, 26, aw + 1, author, { size: 14, color: link, cls: 'bettermods.link', html: hover === 'author' ? `<u>${esc(author)}</u>` : '' })
    + text(tx + by + aw, 26, tw - by - aw, ` - ${summary}`, { size: 14, color: COLOR.muted, html: `&nbsp;${esc(elide(`- ${summary}`, tw - by - aw - 6, 14))}` }) + '</div>';
}

/** The list view. o: size, state: '' | loading | error, open: 'sort' | 'side' | 'tags' | 'show', hover (row index), filtering. */
function browserList(o = {}) {
  const B = BMI;
  const { w, h } = browserSize(o);
  const parts = [];
  const over = [];
  parts.push(text(0, 30, w, 'Browse mods online', { size: 20, h: 30, weight: 'var(--uix-weight-heading)', heading: true, cls: 'label' }));
  const y = 66;
  const searchW = Math.min(0.42 * w, 300);
  const sortX = searchW + 12 + 46;
  parts.push(field(0, y, searchW, B.bar, o.search ?? 'Search mods', { placeholder: !o.search }), text(searchW + 12, y + 6, 42, 'Sort'), field(sortX, y, 180, B.bar, 'Trending', { dropdown: true, open: o.open === 'sort' }));
  const counts = { loading: 'Loading mods...', error: 'Could not load' };
  parts.push(text(sortX + 192, y + 6, w - sortX - 192, counts[o.state] ?? (o.filtering ? '38 of 2214 mods' : '2214 mods'), { size: 14, h: 20, align: 'right', color: COLOR.muted, cls: 'label.muted' }));
  let fx = 0;
  let fy = y + 38;
  const place = (unit) => {
    if (fx > 0 && fx + unit > w) { fx = 0; fy += 38; }
    const p = [fx, fy];
    fx += unit + 14;
    return p;
  };
  const spots = {};
  for (const [label, lw, dw, value] of FACETS) {
    const [x, yy] = place(lw + 4 + dw);
    spots[label] = [x + lw + 4, yy, dw];
    const shown = label === 'Tags' && o.filtering ? 'Cooking, Food' : label === 'Side' && o.filtering ? 'Universal' : value;
    parts.push(text(x, yy + 6, lw, label), field(x + lw + 4, yy, dw, B.bar, shown, { dropdown: true, open: o.open === label.toLowerCase() }));
  }
  const [bx, byy] = place(122);
  parts.push(button(bx, byy, 122, B.bar, 'Clear filters'));
  const listY = fy + 38;
  const footY = 30 + h - B.bar;
  const listBottom = footY - 8;
  if (o.state === 'loading') parts.push(text(0, listY, w, 'Loading the mod list from the mod DB...', { size: 14, h: 24, color: COLOR.muted, cls: 'label.muted' }));
  else if (o.state === 'error') parts.push(text(0, listY, w, 'Could not reach the mod DB (the connection timed out). Press Refresh to try again.', { size: 14, h: 24, color: COLOR.danger, cls: 'bettermods.status' }));
  else {
    const n = Math.floor((listBottom - listY) / (B.dbRow + B.dbGap));
    D.DB.slice(0, n).forEach((d, i) => parts.push(dbRow(d, w, listY + i * (B.dbRow + B.dbGap), { hover: o.hover === i ? o.hoverPart ?? 'row' : '' })));
  }
  parts.push(button(0, footY, 76, B.bar, 'Close'), button(92, footY, 86, B.bar, 'Refresh'));
  if (!o.state) parts.push(text((w - 180) / 2, footY + 6, 180, o.filtering ? 'Page 1 of 8' : 'Page 1 of 443', { size: 14, h: 20, align: 'center', color: COLOR.muted, cls: 'label.muted' }));
  parts.push(button(w - 96 - 86, footY, 86, B.bar, '< Prev'), button(w - 86, footY, 86, B.bar, 'Next >'));
  if (o.open === 'sort') over.push(dropMenu(sortX, y + B.bar, 180, D.SORTS, { sel: 2, hover: 3 }));
  if (o.open === 'side') over.push(dropMenu(spots.Side[0], spots.Side[1] + B.bar, spots.Side[2], ['All sides', 'Universal', 'Client', 'Server'], { sel: 0, hover: 1 }));
  if (o.open === 'tags') over.push(dropMenu(spots.Tags[0], spots.Tags[1] + B.bar, spots.Tags[2], D.TAGS, { sel: new Set([0, 3]), hover: 2, multi: true }));
  return dialog('Browse mods online', w, 30 + h, parts.join(''), over.join(''));
}

/** The detail view. o: open 'version', state: '' | empty, status (queued). */
function browserDetail(o = {}) {
  const B = BMI;
  const { w, h } = browserSize(o);
  const link = (s) => `<span class="uix-bmp-link" data-uix-style="bettermods.link">${esc(s)}</span>`;
  const footY = 30 + h - B.bar;
  const installY = footY - 22 - 36;
  const bodyY = 88;
  const bodyH = installY - 10 - bodyY;
  const toc = o.state === 'empty' ? 0 : Math.min(170, Math.max(120, 0.22 * w));
  const parts = [text(0, 30, w, 'Hearth & Kiln', { size: 20, h: 30, weight: 'var(--uix-weight-heading)', heading: true, cls: 'label' }),
    text(0, 66, w, '', { size: 16, h: 20, html: `by ${link('Marla Stone')} &nbsp; 412.6k downloads &nbsp; 9.8k follows &nbsp; &nbsp; &nbsp; ${link('Engage In Mod Drama')}` })];
  if (toc) {
    parts.push(text(0, bodyY, toc, 'Contents', { size: 15, h: 20, weight: 700, cls: 'label' }));
    D.DESC.forEach(([t], i) => parts.push(text(14, bodyY + 24 + i * 22, toc - 14, '', { size: 15, h: 20, html: link(t) })));
  }
  const dx = toc ? toc + 12 : 0;
  const dw = w - dx - 40 + 6;
  let ty = 6;
  const body = o.state === 'empty' ? text(10, 8, dw - 26, 'This mod has no description.', { color: COLOR.muted })
    : D.DESC.map(([t, ps], i) => {
      let s = text(10, ty, dw - 26, t, { size: 19, h: 28, weight: 700, heading: true });
      ty += 30;
      if (i === 0) { s += `<span class="mk-bi-shot mk-abs" style="${at(10, ty, Math.min(420, dw - 26), 110)}">${icon('flame', { size: 40 })}</span>`; ty += 118; }
      for (const p of ps) for (const row of wrap(p, dw - 26, 16)) { s += text(10, ty, dw - 26, row, { size: 16, h: 25 }); ty += 25; }
      ty += 8;
      return s;
    }).join('');
  parts.push(well(dx, bodyY, dw, bodyH, body, { contentH: Math.max(bodyH - 6, ty), scroll: o.scroll ?? 0 }));
  // right-aligned: label, version list, button; the note is on the left below them
  const ddX = w - 136 - 8 - 200;
  parts.push(text(ddX - 56, installY + 5, 52, 'Version'), field(ddX, installY, 200, 28, D.RELEASES[0], { dropdown: true, open: o.open === 'version' }),
    button(w - 136, installY, 136, 28, 'Queue install', { variant: 'primary' }));
  if (!o.status) parts.push(text(0, installY + 32, w, 'Installing happens on the main menu; queued here while a world is open.', { size: 14, h: 18, color: COLOR.muted, cls: 'label.muted' }));
  if (o.status) parts.push(text(0, installY + 36, w, 'Queued Hearth & Kiln 1.5.0 (1 in the queue). It installs from the main-menu mods list.', { size: 14, h: 18, color: COLOR.warning, cls: 'bettermods.status' }));
  parts.push(button(0, footY, 86, B.bar, '< Back'), button(w - 156, footY, 156, B.bar, 'Open mod page'));
  const over = o.open === 'version' ? dropMenu(ddX, installY + 28, 200, D.RELEASES, { sel: 0, hover: 2 }) : '';
  return dialog('Browse mods online', w, 30 + h, parts.join(''), over);
}

// ---------- config editor ----------

function editorControl(it, x, y, w, off) {
  const h = 26;
  const dim = off ? ' mk-bi-off' : '';
  if (it.c === 'switch') {
    const g = I.legacySwitchGeometry(x, y, 26, 0);
    return `<button type="button" role="switch" class="uix-iface-switch mk-abs${dim}" data-uix-style="${it.v ? 'switch.checked' : 'switch'}" aria-checked="${it.v}" aria-label="${esc(it.t)}" style="${K.px(g.track)};--_u:${g.unit}"></button>`;
  }
  if (it.c === 'slider') {
    const V = I.VANILLA_CONTROLS;
    const g = I.sliderControlGeometry({ x: 0, y: 0, w, h }, V.sliderPadding, V.sliderHandleWidth, it.v, it.min, it.max, 18, 22);
    return `<div class="uix-iface-vslider mk-bi-slider${off ? ' is-disabled' : ''}" style="${at(x, y, w, h)}"><span class="uix-iface-vslider__track" data-uix-style="slider.track" style="${K.px(g.track)}"></span><span class="uix-iface-vslider__fill" data-uix-style="slider.fill" style="${K.px(g.fill)}"></span><span class="uix-iface-vslider__thumb" data-uix-style="slider" style="${K.px(g.thumb)}"></span><b>${it.v}${it.unit}</b></div>`;
  }
  const end = it.c === 'number' ? `<i class="mk-bi-field__step" data-uix-style="input.stepper">${icon('chevron-up', { size: 10 })}${icon('chevron-down', { size: 10 })}</i>` : '';
  return field(x, y, w, h, it.v, { dropdown: it.c === 'dropdown', invalid: !!it.error, off, open: it.open }).replace(/<\/span>$/, `${end}</span>`);
}

/** o: size, items, files (several files = drop-down), readOnly, page [name, from, to, of, page, pages], status [text, tone], open 'file' | 'section', scroll. */
function editor(o = {}) {
  const B = BMI;
  const uw = (o.W ?? 1280) / (o.scale ?? 1);
  const uh = (o.H ?? 720) / (o.scale ?? 1);
  const w = clamp(uw - 2 * B.padding - B.reserve, B.editorMin, B.editorWidth);
  const h = clamp(uh - 200, 260, 600);
  const parts = [];
  const over = [];
  let y = B.top;
  if (o.files) {
    parts.push(text(0, y + 3, 44, 'File:', { h: 24 }), field(48, y, 360, 28, o.files[0], { dropdown: true, open: o.open === 'file' }));
    if (o.open === 'file') over.push(dropMenu(48, y + 28, 360, o.files, { sel: 0, hover: 1 }));
    y += 36;
  } else {
    parts.push(text(0, y, w, 'hearthandkiln.json', { size: 14, h: 20, color: COLOR.muted, cls: 'label.muted' }));
    y += 24;
  }
  const note = o.readOnly ? ['Server setting: edit it on the server', COLOR.warning] : o.note ? [o.note, COLOR.muted] : null;
  if (note) { parts.push(text(0, y, w, note[0], { size: 14, h: 20, color: note[1], cls: o.readOnly ? 'bettermods.status' : 'label.muted' })); y += 24; }
  if (o.page) {
    const [name, from, to, of, p, ps] = o.page;
    parts.push(text(0, y + 3, 64, 'Section:', { h: 24 }), field(68, y, 420, 28, name, { dropdown: true, open: o.open === 'section' }));
    if (o.open === 'section') over.push(dropMenu(68, y + 28, 420, ['Warmth', 'Messages', 'Recipes: clay dome oven', 'Recipes: bottle kiln', 'Recipes: tiled stove'], { sel: 0, hover: 2 }));
    y += 32;
    parts.push(text(0, y, w, `Showing settings ${from}-${to} of ${of} (page ${p} of ${ps}). Pick another section above.`, { size: 14, h: 20, color: COLOR.muted, cls: 'label.muted' }));
    y += 24;
  }
  const insetH = Math.max(80, B.top + h - y - 70);
  const insetW = w - 26;
  const inner = insetW - 26;
  const items = o.items ?? D.SETTINGS;
  const hasReset = !o.readOnly && items.some((i) => i.d !== undefined);
  const rw = hasReset ? Math.ceil(buttonInk('Reset', 14)) + 14 : 0;
  const cols = editorColumns(inner, rw);
  let ry = 0;
  let rows = '';
  for (const it of items) {
    if (it.heading || it.sub) {
      if (ry) ry += it.heading ? 10 : 4;
      const hh = it.heading ? 28 : 24;
      rows += it.heading ? `<span class="mk-bi-line${' mk-bi-head'}" data-uix-style="bettermods.header" style="left:0;top:${ry}px;width:${inner}px;height:${hh}px;line-height:${hh}px;font-size:${18}px">${esc(it.heading)}</span>`
        : text(0, ry, inner, it.sub, { h: hh, weight: 700, color: COLOR.muted, heading: true, cls: 'label.muted' });
      ry += hh + 2 + 6;
      continue;
    }
    const label = wrap(it.t, cols.labelWidth, 16).slice(0, 2);
    label.forEach((t, i) => { rows += text(0, ry + 3 + i * 20, cols.labelWidth, t); });
    rows += editorControl(it, cols.controlX, ry, cols.controlWidth, o.readOnly);
    if (hasReset && it.d !== undefined) {
      const changed = String(it.d) !== String(it.v);
      rows += button(inner - rw, ry + 1, rw, 24, 'Reset', { state: changed ? '' : 'disabled', size: 14 });
    }
    let rh = Math.max(26, 4 + label.length * 20);
    if (it.note) { rows += text(0, ry + 3 + label.length * 20, cols.labelWidth, it.note, { size: 13, color: COLOR.muted, cls: 'label.muted' }); rh = 4 + label.length * 20 + 16; }
    ry += rh;
    if (it.error) { rows += text(0, ry, inner, `${it.t}: ${it.error}`, { size: 14, h: 18, color: COLOR.danger, cls: 'bettermods.status' }); ry += 18; }
    ry += 6;
  }
  const contentH = Math.max(insetH - 6, ry + 20);
  parts.push(well(0, y, insetW, insetH, `<div class="mk-abs" style="left:10px;top:10px;width:${inner}px">${rows}</div>`, { contentH, scroll: o.scroll ?? 0 }));
  y += insetH + 8;
  if (o.status) parts.push(text(0, y, w, o.status[0], { size: 14, h: 20, color: COLOR[o.status[1]], cls: 'bettermods.status' }));
  y += 28;
  const cw = Math.max(80, smallWidth('Cancel'));
  parts.push(button(0, y, cw, 34, 'Cancel'));
  if (!o.readOnly) parts.push(button(w - cw, y, cw, 34, 'Save', { variant: 'primary'}));
  return dialog('Settings: Hearth & Kiln', w, y + 34, parts.join(''), over.join(''));
}

// ---------- sheets ----------

const ROW_W = 701;
const M = Object.fromEntries(D.MODS.map((m) => [m.id, m]));
const rowStrip = (m, opts) => strip(ROW_W + 16, 68, modRow(m, ROW_W, 8, opts).replace('left:0px', 'left:8px'));

const S = {
  'bi-profiles': () => sheet('Mod Profiles in a world', [cell('Normal', stage(native({ hover: { carry: 'row' } })), 'the viewed profile is the applied one; the mouse is over Carry Baskets')], { note: 'Game window 1280 x 720 at GUI scale 1. BetterMods\' own layout (native), only painted.' }),
  'bi-rows': () => sheet('Mod Profiles: every state of a mod row', [
    cell('On', rowStrip(M.carry)), cell('Off', rowStrip(M.wool), 'the name side is dimmed, the switch is not'),
    cell('Mouse over the row', rowStrip(M.carry, { hover: 'row' }), 'lighter border'), cell('Mouse over the version', rowStrip(M.carry, { hover: 'version' }), 'accent border'),
    cell('Update for this game version', rowStrip(M.hearth)), cell('Update only for an older game version', rowStrip(M.orchard)),
    cell('Release was retracted', rowStrip(M.river)), cell('Mod could not be loaded', rowStrip(M.prospect)),
    cell('Mod of the game itself', rowStrip(M.survival)), cell('Mouse over the "more" button', rowStrip(M.hearth, { hover: 'menu' })),
  ], { cols: 2, note: 'BetterMods has no selected mod row; what can be selected is a profile on the left and a filter above the list.' }),
  'bi-applied': () => sheet('Mod Profiles: other profile, notice after Apply', [
    cell('Another profile is viewed, filter "Enabled" chosen', stage(native({ viewed: 2, chip: 1, hoverProfile: 1, hoverChip: 3 }), { crop: 10 }), 'mouse over the second profile and over "Updates"'),
    cell('Right after Apply Profile', stage(native({ notice: 'done' }), { crop: K.rect(200, 76, 800, 140) }), 'the line keeps the colour it had: the update hint is in the success tone'),
    cell('No updates', stage(native({ notice: [D.TEXT.en.notice, ''] }), { crop: K.rect(200, 76, 800, 140) }), 'the usual hint'),
    cell('Restart needed', stage(native({ notice: ['Restart the game to use the new version of Hearth & Kiln.', 'warning'] }), { crop: K.rect(200, 76, 800, 140) }), 'the same line in the warning tone'),
    cell('Settings file cannot be written', stage(native({ notice: ['Not saving - config unreadable', 'danger'] }), { crop: K.rect(200, 76, 800, 140) }), 'the same line in the lighter red'),
  ]),
  'bi-long': () => sheet('Mod Profiles: long names, more profiles than fit', [cell('Long profile and mod names', stage(native({ profiles: D.LONG_PROFILES, mods: D.LONG_MODS }), { crop: 10 }), 'BetterMods cuts them with "..."; the profile list scrolls with the mouse wheel')]),
  'bi-version': () => sheet('Mod Profiles: version menu', [
    cell('Menu open on Hearth & Kiln', stage(native({ menu: 'hearth' }), { crop: K.rect(180, 170, 810, 480) }), 'faint = on the mod DB, not installed yet; mouse over 1.5.0'),
    cell('All parts', strip(236, 252, versionMenu(204, 16, { hover: 3 }))),
    cell('While the mod DB is asked', strip(236, 252, versionMenu(204, 16, { entries: D.VERSIONS.slice(2, 5), hover: -1, status: 'Loading versions...' }))),
  ].reduce((a, c, i) => (i === 0 ? [c.replace('mk-bi-cell', 'mk-bi-cell is-wide')] : [...a, c]), []), { cols: 3 }),
  'bi-rename': () => sheet('Mod Profiles: rename panel', [
    cell('Right-click on a profile', stage(native({ rename: 1 }), { crop: K.rect(0, 0, 980, 330) })).replace('mk-bi-cell', 'mk-bi-cell is-wide'),
    cell('Name is empty', strip(262, 90, renamePanel(12, 12, '', { mode: 'blank' }))), cell('Delete pressed once', strip(262, 90, renamePanel(12, 12, 'Hollow Oak server', { mode: 'confirm' }))),
  ], { cols: 3 }),
  'bi-empty': () => sheet('Mod Profiles: the filter finds nothing', [
    cell('Filter without a match', stage(native({ filter: 'windmill', empty: true }), { crop: K.rect(195, 76, 790, 584) }), 'the text of the main menu\'s Mods screen'),
  ]),
  'bi-classic': () => sheet('Mod Profiles, classic layout', [cell('Normal', stage(classic({ hover: 'carry' })), 'BetterMods uses it when the window is too small for the other layout, or when that one is switched off')], { note: 'Game window 1280 x 720 at GUI scale 1.' }),
  'bi-classic-tabs': () => {
    const o = { W: 1280, H: 720, scale: 2 };
    return sheet('Classic layout: many profiles, smallest case', [
      cell('Tabs scrolled to the end', stage(classic({ profiles: D.LONG_PROFILES, viewed: 9, tabScroll: 1, hoverTab: 10 }), { crop: K.rect(0, 0, 768, 330) }), 'mouse over a tab; the strip scrolls with the mouse wheel'),
      cell('GUI scale 2 in a 1280 x 720 window', stage(classic(o), o), 'the native layout does not fit; BetterMods\' classic dialog lowers its list until it fits this window').replace('mk-bi-cell', 'mk-bi-cell is-wide'),
    ], { cols: 2 });
  },
  'bi-classic-low': () => {
    const o = { W: 1024, H: 600, scale: 2, filter: 'windmill', empty: true };
    return sheet('Mod Profiles in a low window: the filter finds nothing', [
      cell('GUI scale 2 in a 1024 x 600 window', stage(classic(o), o), 'one card high, the lowest list BetterMods makes: no icon, the two lines in its middle'),
      cell('GUI scale 1 in a 1280 x 720 window, for comparison', stage(classic({ ...o, W: 1280, H: 720, scale: 1 }), { crop: 10 }), 'a list with room for the icon'),
    ], { note: 'Classic layout, the only one that gets so low. The icon needs 92 units inside the list\'s frame.' });
  },
  'bi-browser': () => sheet('Mod browser in a world: list', [cell('Mod list', stage(browserList({ hover: 1 })), 'mouse over the second row')], { note: 'Game window 1280 x 720 at GUI scale 1.' }),
  'bi-browser-states': () => sheet('Mod browser: loading, error, open drop-downs', [
    cell('Loading', stage(browserList({ state: 'loading' }), { crop: K.rect(0, 0, 936, 260) })), cell('Mod DB not reachable', stage(browserList({ state: 'error' }), { crop: K.rect(0, 0, 936, 260) })),
    cell('Sort open', stage(browserList({ open: 'sort' }), { crop: K.rect(0, 0, 936, 360) })), cell('Tags open, filters set', stage(browserList({ open: 'tags', filtering: true }), { crop: K.rect(0, 0, 936, 360) }), 'several tags can be chosen'),
  ], { cols: 2 }),
  'bi-browser-detail': () => sheet('Mod browser in a world: one mod', [cell('Description, contents, version, Queue install', stage(browserDetail()))], { note: 'Game window 1280 x 720 at GUI scale 1.' }),
  'bi-browser-detail-states': () => {
    const low = { crop: K.rect(0, 380, 936, 208) };
    return sheet('Mod browser: one mod, more states', [
      cell('Version list open', stage(browserDetail({ open: 'version' }), { crop: K.rect(0, 380, 936, 270) }), 'opens over the footer'), cell('Mod without a description', stage(browserDetail({ state: 'empty' }), { crop: K.rect(0, 0, 936, 260) })),
      cell('After Queue install', stage(browserDetail({ status: true }), low), 'BetterMods up to 1.2.18 draws this line over the note; drawn here without the note'),
    ], { cols: 2 });
  },
  'bi-editor': () => sheet('Config editor in a world', [cell('Every kind of control', stage(editor({ status: null })), 'switch, slider, number, drop-down, text, list, raw JSON')], { note: 'Game window 1280 x 720 at GUI scale 1. Switch, slider and the red of errors as decided in the last round.' }),
  'bi-editor-states': () => {
    const bad = D.SETTINGS.map((i) => (i.c === 'number' ? { ...i, v: '40', error: 'must be between 0.1 and 10' } : i));
    const files = ['hearthandkiln.json', 'hearthandkiln-recipes.json', 'hearthandkiln-client.json'];
    const page = ['Warmth', 1, 60, 184, 1, 5];
    const c = { crop: 10 };
    return sheet('Config editor: read-only, invalid value, open lists', [
      cell('Server setting, cannot be edited', stage(editor({ readOnly: true }), c), 'all controls faded, no Reset, no Save'), cell('Invalid value, Save pressed', stage(editor({ items: bad, status: ['1 value needs fixing; nothing was saved.', 'danger'] }), c)),
      cell('File list open', stage(editor({ files, page, open: 'file' }), c)), cell('Section list open', stage(editor({ files, page, open: 'section', status: ['Saved. Changes take effect the next time a world loads.', 'success'] }), c), 'with the line after a save'),
    ], { cols: 2 });
  },
  'bi-german': () => sheet('Mod Profiles in German', [cell('Deutsch', stage(native({ lang: 'de' }), { crop: 10 }))], { note: 'BetterMods\' own German texts; "Installierte Mods", "Alle", "Schließen" and "Beweglich" come from the game.' }),
  'bi-russian': () => sheet('Mod Profiles in Russian', [cell('Русский', stage(native({ lang: 'ru' }), { crop: 10 }))], { note: 'BetterMods\' own Russian texts; mod names and descriptions are samples and stay English.' }),
  'bi-scale-125': () => { const o = { scale: 1.25 }; return sheet('Mod Profiles at GUI scale 1.25', [cell('1280 x 720 window', stage(native(o), o))]); },
  'bi-scale-200': () => { const o = { W: 1920, H: 1080, scale: 2 }; return sheet('Mod Profiles at GUI scale 2', [cell('1920 x 1080 window', stage(native(o), o), 'at 1280 x 720 BetterMods switches to the classic layout')]); },
  'bi-smallest': () => {
    const o = { W: 656, H: 420 };
    return sheet('Mod Profiles: smallest window for the native layout', [cell('656 x 420 at GUI scale 1', stage(native(o), o), 'any smaller, and the classic layout appears; the hint line has no room for its end'), cell('German', stage(native({ ...o, lang: 'de' }), o)), cell('Russian', stage(native({ ...o, lang: 'ru' }), o), 'filters that do not fit are left out by BetterMods')], { cols: 2 });
  },
};

const PROFILE_CLASSES = ['UixThemedDialogTitleBar (31 px)', 'button.outline / button.primary', 'nav.item / nav.item.selected', 'mods.profile.accent', 'mods.profiletab.applied', 'mods.note', 'chip / chip.selected', 'input', 'label.muted', 'mods.bulk.mixed', 'mods.card / .off / .dim / .error', 'mods.card.icon', 'badge.secondary / info / success / warning', 'mods.card.version', 'mods.cardbutton.icon / .off / .slash', 'switch / switch.checked', 'bettermods.body', 'scrollbar.track / thumb', 'separator', 'statusbar'];
const BROWSER_CLASSES = ['UixThemedDialogTitleBar (31 px)', 'input', 'dropdown', 'dropdown.menu / dropdown.option', 'checkbox', 'button.outline / button.primary', 'bettermods.browse.row', 'bettermods.browse.logo', 'bettermods.link', 'bettermods.body', 'bettermods.status', 'label / label.muted'];
const EDITOR_CLASSES = ['UixThemedDialogTitleBar (31 px)', 'dropdown', 'dropdown.menu / dropdown.option', 'switch / switch.checked', 'slider / slider.track / slider.fill', 'input / input.invalid / input.stepper', 'button.outline / button.primary', 'bettermods.header', 'bettermods.body', 'bettermods.status', 'label.muted'];

const spec = (id, title, vanilla, controls) => ({ id, title, vanilla, controls });

const specs = [
  spec('bi-profiles', 'Mod Profiles', 'GuiDialogModProfiles (native)', PROFILE_CLASSES),
  spec('bi-rows', 'Mod Profiles: row states', 'GuiElementModCell (BetterMods row)', PROFILE_CLASSES),
  spec('bi-applied', 'Mod Profiles: other profile, notices', 'GuiDialogModProfiles (native)', PROFILE_CLASSES),
  spec('bi-long', 'Mod Profiles: long names', 'GuiDialogModProfiles (native)', PROFILE_CLASSES),
  spec('bi-version', 'Mod Profiles: version menu', 'GuiElementVersionMenu', ['bettermods.popup', 'bettermods.menu.entry', 'dropdown.option.selected', 'bettermods.highlight', 'mods.version.remote']),
  spec('bi-rename', 'Mod Profiles: rename panel', 'GuiElementRenamePanel', ['bettermods.popup', 'input / input.invalid', 'button.outline / button.danger', 'mods.note', 'bettermods.status']),
  spec('bi-empty', 'Mod Profiles: empty result', 'GuiDialogModProfiles (native)', ['mods.empty']),
  spec('bi-classic', 'Mod Profiles, classic', 'GuiDialogModProfiles (classic)', ['mods.profiletab / .viewed', 'mods.card / .off / .dim / .error', 'mods.cardbutton', 'mods.updatestatus']),
  spec('bi-classic-tabs', 'Mod Profiles, classic: tabs scrolled, small window', 'GuiDialogModProfiles (classic)', ['mods.profiletab / .viewed']),
  spec('bi-classic-low', 'Mod Profiles, classic: empty result in a low window', 'GuiDialogModProfiles (classic)', ['mods.empty']),
  spec('bi-browser', 'Mod browser', 'GuiDialogModDbBrowser', BROWSER_CLASSES),
  spec('bi-browser-states', 'Mod browser: states', 'GuiDialogModDbBrowser', BROWSER_CLASSES),
  spec('bi-browser-detail', 'Mod browser: one mod', 'GuiDialogModDbBrowser', BROWSER_CLASSES),
  spec('bi-browser-detail-states', 'Mod browser: one mod, states', 'GuiDialogModDbBrowser', BROWSER_CLASSES),
  spec('bi-editor', 'Config editor', 'GuiDialogConfigEditor', EDITOR_CLASSES),
  spec('bi-editor-states', 'Config editor: states', 'GuiDialogConfigEditor', EDITOR_CLASSES),
  spec('bi-german', 'Mod Profiles in German', 'GuiDialogModProfiles (native)', PROFILE_CLASSES),
  spec('bi-russian', 'Mod Profiles in Russian', 'GuiDialogModProfiles (native)', PROFILE_CLASSES),
  spec('bi-scale-125', 'Mod Profiles at GUI scale 1.25', 'GuiDialogModProfiles (native)', PROFILE_CLASSES),
  spec('bi-scale-200', 'Mod Profiles at GUI scale 2', 'GuiDialogModProfiles (native)', PROFILE_CLASSES),
  spec('bi-smallest', 'Mod Profiles: smallest window', 'GuiDialogModProfiles (native)', PROFILE_CLASSES),
];

let current = specs[0].id;
let lastTheme = null;

const sheetHtml = () => {
  const s = specs.find((x) => x.id === current);
  return `<figcaption>${esc(s.title)} <code>${esc(s.vanilla)}</code> · ${esc(s.controls.join(', '))}</figcaption>${S[s.id]()}`;
};

/** One sheet at a time (each holds whole game windows); the pills choose it. */
export function ingameBetterModsSection(theme) {
  lastTheme = theme;
  K.setup(theme);
  return section('BetterMods dialogs in a world (UixBetterModsIngameLayout / UixProfileAccent)',
    'BetterMods\' Mod Profiles (native and classic layout), mod browser and config editor inside a world. Paint only: BetterMods\' places, sizes, texts, order and behaviour stay. One key per dialog in ModConfig/betteruix-vanilla.json: RestyleBetterModsProfilesDialog, RestyleBetterModsBrowserDialog, RestyleBetterModsConfigDialog.',
    `<style>${css}</style><div class="uix-tabs uix-tabs--pill uix-bmp-pills"><div class="uix-tabs__list" role="tablist">${specs.map((s) => `<button type="button" class="uix-tab" role="tab" aria-selected="${s.id === current}" data-bmi-sheet="${s.id}">${esc(s.title)}</button>`).join('')}</div></div>`
    + `<div class="uix-iface-row"><figure class="uix-iface-item" data-bmi-root style="overflow:auto;max-width:100%">${sheetHtml()}</figure></div>`);
}

export function wireIngameBetterMods(root, report) {
  const host = () => root.querySelector('[data-bmi-root]');
  const finish = () => {
    if (!host()) return;
    K.layoutTitleBars(host());
    host().querySelectorAll('[data-bi-mixed]').forEach((c) => { c.indeterminate = true; });
    host().dataset.bmiReady = current;
  };
  const redraw = () => {
    if (!host()) return;
    K.setup(lastTheme);
    host().innerHTML = sheetHtml();
    finish();
  };
  finish();
  // Text is measured, so the sheet is drawn again once the theme fonts are there.
  Promise.all([400, 600, 700].flatMap((w) => [false, true].map((h) => document.fonts.load(`${w} 16px ${family(h)}`, 'a\u0416')))).then(() => { if (root.isConnected) redraw(); });
  root.addEventListener('click', (e) => {
    const tab = e.target.closest('[data-bmi-sheet]');
    if (tab) {
      current = tab.dataset.bmiSheet;
      root.querySelectorAll('[data-bmi-sheet]').forEach((b) => b.setAttribute('aria-selected', String(b === tab)));
      redraw();
      return;
    }
    const button = e.target.closest('[data-bmi-root] button');
    if (button) report(`BetterMods dialog: ${button.getAttribute('aria-label') || button.textContent.trim()} (preview only)`);
  });
}

// ---------- styles (layout; every look comes from the classes above) ----------

const css = `
.mk-bi-sheet { width: max-content; box-sizing: border-box; padding: 20px; background: var(--uix-color-background); color: var(--uix-color-text); font-family: var(--uix-font-body); }
.mk-bi-sheet > h5 { margin: 0 0 4px; font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); font-size: 20px; line-height: 26px; }
.mk-bi-sheet > p { margin: 0 0 4px; font-size: 15px; line-height: 20px; color: var(--uix-color-text-muted); }
.mk-bi-grid { display: grid; gap: 20px; margin-top: 12px; align-items: start; }
.mk-bi-cell { margin: 0; display: grid; gap: 6px; justify-items: start; }
.mk-bi-cell.is-wide { grid-column: 1 / -1; }
.mk-bi-cell > figcaption { height: 20px; font-size: 16px; line-height: 20px; white-space: nowrap; }
.mk-bi-cell > figcaption > span { color: var(--uix-color-text-muted); font-size: 15px; line-height: 1; }
.mk-bi-frame { position: relative; overflow: hidden; border-radius: var(--uix-radius-sm); outline: 1px solid color-mix(in srgb, var(--uix-color-border) 60%, transparent); }
.mk-bi-strip { background: linear-gradient(180deg, var(--uix-card-from), var(--uix-card-to)); }
.mk-bi-world { position: absolute; overflow: hidden; color: var(--uix-color-text); font-family: var(--uix-font-body); }
.mk-bi-world > * { position: absolute; box-sizing: border-box; margin: 0; }
.mk-bi-sheet .mk-abs { position: absolute; box-sizing: border-box; margin: 0; }
.mk-bi-sheet .uix-iface-titlebar__label { font-size: var(--uix-text-xs); }
.mk-bi-clip { overflow: hidden; }
.mk-bi-line { position: absolute; display: block; white-space: nowrap; box-sizing: border-box; }
.uix-btn.mk-bi-btn { position: absolute; min-width: 0; padding: 0; white-space: nowrap; line-height: 1; }
.mk-bi-off { opacity: .5; }
.mk-bi-card { position: absolute !important; inset: 0; margin: 0; padding: 0; cursor: default; }
.uix-mods-card.mk-bi-card.is-hover { border-color: color-mix(in srgb, var(--uix-color-border) 90%, white); }
.uix-bmp-row.mk-bi-card.is-hover { background: color-mix(in srgb, var(--uix-color-surface-raised) var(--bmp-row-hover), transparent); border-color: color-mix(in srgb, var(--uix-color-primary) 45%, transparent); }
.mk-bi-dim { position: absolute; border-radius: calc(var(--uix-radius-md) - 2px); background: color-mix(in srgb, var(--uix-card-to) calc((1 - var(--mods-off)) * 100%), transparent); }
.uix-badge.mk-bi-badge { display: grid; place-items: center; box-sizing: border-box; padding: 0; font-family: var(--uix-font-body); font-size: 11px; font-weight: 700; }
.uix-mods-version.mk-bi-ver { justify-content: flex-end; font-size: 14px; padding: 0 5px; }
.uix-mods-version.mk-bi-ver.is-hover, .uix-mods-iconbtn.is-hover { border-color: var(--uix-color-primary); }
.uix-checkbox.mk-bi-bulk { position: absolute; margin: 0; }
.mk-bi-rule { background: color-mix(in srgb, var(--uix-color-border) 70%, transparent); }
.mk-bi-nav { border-radius: var(--uix-radius-md); color: var(--uix-color-text-muted); }
.mk-bi-nav.is-hover { color: var(--uix-color-text); background: color-mix(in srgb, var(--uix-color-surface-raised) 60%, transparent); }
.mk-bi-nav.is-on { color: var(--uix-color-text); background: var(--uix-color-surface-raised); }
.mk-bi-strong { font-weight: 700; color: color-mix(in srgb, var(--uix-color-primary) 70%, white); }
.mk-bi-accent { background: var(--uix-color-primary); }
.uix-mods-tab__applied.mk-bi-dot { top: 11.5px; right: ${BM_INGAME.dotRight}px; }
.mk-bi-chip { position: absolute; display: flex; align-items: center; justify-content: center; gap: 6px; box-sizing: border-box; padding: 0; margin: 0; font-family: var(--uix-font-body); font-size: 14px; }
.mk-bi-chip > span { color: var(--uix-color-text-muted); }
.uix-chip.mk-bi-chip.is-hover { border-color: color-mix(in srgb, var(--uix-color-border) 70%, white); }
.mk-bi-tabs { box-shadow: inset 0 -1px 0 color-mix(in srgb, var(--uix-color-border) 70%, transparent); }
.mk-bi-tab.uix-mods-tab { position: absolute; box-sizing: border-box; padding: 0; justify-content: center; font-family: var(--uix-font-body); font-weight: 400; font-size: 16px; }
.mk-bi-tab.is-hover { color: var(--uix-color-text); background: color-mix(in srgb, var(--uix-color-surface-raised) var(--mods-hover), transparent); }
.mk-bi-field { position: absolute; box-sizing: border-box; display: flex; align-items: center; overflow: hidden; padding-left: 6px; border-radius: var(--uix-radius-md); border: 1px solid var(--uix-color-border); background: color-mix(in srgb, var(--uix-color-background) 60%, transparent); font-size: 15px; }
.mk-bi-field.is-open { border-color: var(--uix-color-primary); }
.mk-bi-field.is-focus { box-shadow: 0 0 0 1px var(--uix-color-focus-ring); border-color: var(--uix-color-focus-ring); }
.mk-bi-field.is-invalid { border-color: var(--uix-color-danger); box-shadow: none; }
.mk-bi-field > b { flex: 1; min-width: 0; font-weight: 400; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.mk-bi-caret { display: inline-block; width: 1px; height: 16px; margin-left: 1px; vertical-align: -3px; background: var(--uix-color-text); }
.mk-bi-field__chev { flex: none; width: 20px; display: grid; place-items: center; }
.mk-bi-field__step { flex: none; align-self: stretch; width: 17px; display: grid; grid-template-rows: 1fr 1fr; place-items: center; border-left: 1px solid var(--uix-color-border); color: var(--uix-color-text-muted); }
.mk-bi-menu.uix-iface-vdrop__menu { min-width: 0; max-height: none; overflow: hidden; }
.mk-bi-menu .uix-iface-vdrop__option { font-size: 15px; }
.mk-bi-popup { position: absolute; box-sizing: border-box; border-radius: var(--uix-radius-md); border: 1px solid var(--uix-color-border); box-shadow: var(--uix-elevation-3); background: linear-gradient(180deg, color-mix(in srgb, var(--uix-color-surface-raised) 98%, white), var(--uix-color-surface-raised)); }
.mk-bi-entry { position: absolute; left: 4px; right: 4px; display: flex; align-items: center; box-sizing: border-box; border-radius: var(--uix-radius-sm); font-size: 16px; white-space: nowrap; }
.mk-bi-entry > i { flex: none; display: grid; place-items: center; color: var(--uix-color-text-muted); }
.mk-bi-entry > small { margin-left: 10px; font-size: 14px; color: var(--uix-color-text-muted); }
.mk-bi-entry > .is-db { opacity: var(--mods-remote); }
.mk-bi-entry.is-sel { background: var(--uix-row-selected); }
.mk-bi-entry.is-sel > i { color: color-mix(in srgb, var(--uix-color-primary) 70%, white); }
.mk-bi-entry.is-hover { background: var(--uix-row-hover); }
.mk-bi-entry.is-sel.is-hover { background: var(--uix-row-selected-hover); }
.mk-bi-entry.is-hover > .is-db { opacity: 1; }
.mk-bi-shot { display: grid; place-items: center; border-radius: var(--uix-radius-md); color: hsl(14 55% 72%); background: radial-gradient(120% 120% at 50% 30%, hsl(14 35% 30%), hsl(14 30% 14%)); }
.mk-bi-head { font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); box-shadow: inset 0 -1px 0 color-mix(in srgb, var(--uix-color-border) 50%, transparent); }
.mk-bi-slider > .uix-iface-vslider__track, .mk-bi-slider > .uix-iface-vslider__fill { border-radius: var(--uix-radius-sm); }
.mk-bi-slider > b { position: absolute; left: 9px; top: 0; line-height: 26px; font-size: 15px; font-weight: 400; color: var(--uix-color-on-primary); }
`;
