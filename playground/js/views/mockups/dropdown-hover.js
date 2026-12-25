// Drop-down row hover: concept render (default export: array of specs; `export const css` = this batch's styles, prefix dh-).
// APPROVED 2026-12-25: variant A, for the drop-down lists AND the popup / context menus. Built in C# (dropdown.option,
// dropdown.option.selected, menu.item) and in css/controls.css, which draws variant A here.
//
// The problem was: dropdown.option hovered with plain surface-raised, the colour the list itself has, so the row under the
// mouse was invisible; hovering the selected row even removed its tint. menu.item (popup and context menus) shared that default
// (UixSelectionStyles.ItemHighlight).
//
// Fills of variant A (LIST_ROW / rowFills in js/theme.js; the figures under the lists are computed from them):
// - hover            = surface-raised mixed 15 % to white
// - selected         = primary at 16 % over the list (unchanged)
// - selected + hover = the hover fill mixed 30 % to primary (single-select only: a ticked multi-select row has no tint)
// - disabled         = opacity .5, no hover (unchanged; UixDropDown has no disabled rows, the class only defines the look)
// Variant B (not chosen) = A plus a 1 px border inside the hovered row, border mixed 25 % to white (UixFormStyles.HoverBorder).
//
// "Before" is the look the GAME had up to 1.0.14; this module draws it itself. Row places follow UixVanillaControlLayout
// (pitch 30, inset 2, label 5, check box at 4); every sheet sets its own theme's variables, so the sheets do not depend on the
// selected preset (only the title bar of the in-context window measures with it).

import * as K from './kit.js';
import * as C from '../../color.js';
import { VANILLA_CONTROLS as V } from '../../interfaces.js';
import { PRESETS, loadPreset } from '../../presets.js';
import { BUILTIN_DEFAULT, rowFills, themeToCssVars } from '../../theme.js';

const { esc, icon, rect, px } = K;

/** The game: the font height of the 14 px list font. */
const CHECK_SIZE = 17;

/** Presets the mod ships (UixThemePresets.All), then the playground-only ones. */
export const SHIPPED = ['default', 'ember-ash', 'ash-blood'];
const THEME_ORDER = [...SHIPPED, 'rustbound', 'grave-moss'];

export const THEMES = {};
await Promise.all(THEME_ORDER.map(async (id) => {
  try {
    THEMES[id] = await loadPreset(id, BUILTIN_DEFAULT);
  } catch (err) {
    console.warn(`[dropdown-hover] theme ${id}:`, err.message);
  }
}));

const VARIANTS = [
  { v: 'before', title: 'Before (up to 1.0.14)', text: 'The hover colour was the list colour. Pointing at the selected row removed its tint.' },
  { v: 'a', title: 'Variant A (approved)', text: 'Lighter fill under the mouse. The selected row keeps its colour and gets brighter.' },
  { v: 'b', title: 'Variant B', text: 'Variant A plus a thin border around the row under the mouse.' },
];

/** Rows: [name, flags, what the row shows]. */
const SINGLE = [
  ['Copper', '', 'Normal'],
  ['Tin bronze', 'hover', 'Mouse on it'],
  ['Iron', 'sel', 'Selected'],
  ['Meteoric iron', 'sel hover', 'Selected, mouse on it'],
  ['Steel', 'off', 'Disabled'],
];
const MULTI = [
  ['Rain', '', 'Not ticked'],
  ['Snow', 'hover', 'Not ticked, mouse on it'],
  ['Hail', 'sel', 'Ticked'],
  ['Fog', 'sel hover', 'Ticked, mouse on it'],
];

// ---------- parts ----------

const themeVars = (id) => esc(Object.entries(themeToCssVars(THEMES[id])).map(([k, v]) => `${k}:${v}`).join(';'));
export const themed = (id, cls, body) => (THEMES[id] ? `<div class="dh-theme ${cls}" style="${themeVars(id)}">${body()}</div>` : `<p>Theme ${esc(id)} did not load.</p>`);

/** dropdown.menu with dropdown.option rows, placed like UixVanillaControlLayout.ListRowRect (the box border is 1 px). */
function list(v, rows, { multi = false, w = 170 } = {}) {
  const body = rows.map(([name, flags], i) => {
    const has = (f) => flags.split(' ').includes(f);
    const r = rect(V.listRowInset - 1, i * V.listLineHeight + V.listRowInset - 1, w - 2 * V.listRowInset, V.listLineHeight - 2 * V.listRowInset);
    const check = multi ? `<span class="uix-iface-vdrop__check dh-check" data-uix-style="${has('sel') ? 'checkbox.checked' : 'checkbox'}">${icon('check', { size: 12, stroke: 3 })}</span>` : '';
    return `<div class="uix-iface-vdrop__option dh-opt${has('hover') ? ' is-active' : ''}" data-uix-style="${has('sel') && !multi ? 'dropdown.option.selected' : 'dropdown.option'}" role="option" aria-selected="${has('sel')}"${has('off') ? ' aria-disabled="true"' : ''} style="${px(r)}">${check}<span>${esc(name)}</span></div>`;
  }).join('');
  return `<div class="dh-host"${multi ? ' data-multi' : ''}><div class="uix-iface-vdrop__menu dh-list" data-uix-style="dropdown.menu" role="listbox" data-v="${v}"${multi ? ' data-multi' : ''} style="width:${w}px;height:${rows.length * V.listLineHeight}px">${body}</div></div>`;
}

export const legend = (labels, pitch = V.listLineHeight) => `<ul class="dh-legend" style="--dh-pitch:${pitch}px">${labels.map((label) => `<li>${esc(label)}</li>`).join('')}</ul>`;
const labelled = (v, rows, multi) => `<div class="dh-pair">${list(v, rows, { multi })}${legend(rows.map((r) => r[2]))}</div>`;

/** The fills of a variant on the list background of a theme (flat, opaque). */
function fills(theme, v) {
  const box = C.parseHex(theme.colors['surface-raised']);
  const row = rowFills(theme);
  const before = v === 'before';
  return {
    box,
    hover: before ? box : row.hover,
    selected: C.flatten(row.selected, box),
    selectedHover: before ? box : row.selectedHover,
    text: C.parseHex(theme.colors.text),
  };
}

export const ratio = (n) => `${n.toFixed(2)} : 1`;

function figures(id, v) {
  const f = fills(THEMES[id], v);
  const cr = C.contrastRatio;
  const rows = [
    ['Mouse on it against the list', cr(f.hover, f.box)],
    ['Selected against the list', cr(f.selected, f.box)],
    ['Selected + mouse against selected', cr(f.selectedHover, f.selected)],
    ['Lowest text contrast', Math.min(...[f.box, f.hover, f.selected, f.selectedHover].map((c) => cr(f.text, c)))],
  ];
  return `<dl class="dh-figures">${rows.map(([k, n]) => `<dt>${k}</dt><dd>${ratio(n)}</dd>`).join('')}</dl>`;
}

const column = (id, { v, title, text }) => `<section class="dh-col"><h5>${title}</h5><p>${text}</p>
  <h6>One choice</h6>${labelled(v, SINGLE, false)}
  <h6>Several choices (check boxes)</h6>${labelled(v, MULTI, true)}${figures(id, v)}</section>`;

export const presetLabel = (id) => PRESETS.find((p) => p.id === id)?.label ?? id;
const themeSheet = (id) => themed(id, 'dh-sheet', () => `<h4>${esc(presetLabel(id))} <small>${SHIPPED.includes(id) ? 'in the mod' : 'playground only, not in the mod'}</small></h4><div class="dh-cols">${VARIANTS.map((x) => column(id, x)).join('')}</div>`);

// ---------- popup menu (menu.item) ----------

const MENU = [
  { label: 'Open', glyph: 'folder', kbd: 'Enter', says: 'Normal' },
  { label: 'Rename', glyph: 'edit', kbd: 'F2', cls: 'is-active', says: 'Mouse on it' },
  { label: 'Duplicate', glyph: 'copy', kbd: 'Ctrl+D', cls: 'is-pressed', says: 'Button held down' },
  { label: 'Share', glyph: 'external-link', off: true, says: 'Disabled' },
  { label: 'Delete', glyph: 'trash', kbd: 'Del', danger: true, says: 'Dangerous' },
  { label: 'Delete', glyph: 'trash', kbd: 'Del', danger: true, cls: 'is-active', says: 'Dangerous, mouse on it' },
];

function menu(v) {
  const rows = MENU.map((m) => `<div class="uix-menu__item dh-item${m.danger ? ' uix-menu__item--danger' : ''} ${m.cls ?? ''}" data-uix-style="menu.item${m.danger ? '.danger' : ''}" role="menuitem"${m.off ? ' aria-disabled="true"' : ''}>${icon(m.glyph, { size: 16 })}<span>${m.label}</span>${m.kbd ? `<span class="uix-menu__shortcut">${m.kbd}</span>` : ''}</div>`).join('');
  return `<div class="dh-pair"><div class="uix-menu uix-menu--static dh-menu" data-uix-style="popover" data-v="${v}">${rows}</div>${legend(MENU.map((m) => m.says), 33)}</div>`;
}

/** The version menu mock-up of the BetterMods windows (branch feature/bettermods-ingame-windows, .mk-bi-entry). */
const VERSIONS = [['1.6.0-rc.1', '', 'download', 'Normal'], ['1.5.0', 'is-hover', 'download', 'Mouse on it'], ['1.4.0', 'is-sel', 'check', 'Selected'], ['1.3.2', '', '', '']];
function versionMenu() {
  const rows = VERSIONS.map(([name, cls, glyph], i) => `<div class="dh-entry ${cls}" style="top:${4 + i * 30}px"><i>${glyph ? icon(glyph, { size: 14 }) : ''}</i><span>${name}</span></div>`).join('');
  return `<div class="dh-pair"><div class="dh-versions" style="height:${VERSIONS.length * 30 + 10}px">${rows}</div>${legend(VERSIONS.map((r) => r[3]))}</div>`;
}

const menuSheet = (id) => themed(id, 'dh-sheet dh-sheet--menu', () => `<h4>${esc(presetLabel(id))}</h4><div class="dh-cols">
  <section class="dh-col"><h5>Popup menu before</h5><p>The hover colour was the menu colour.</p>${menu('before')}</section>
  <section class="dh-col"><h5>Popup menu with variant A's hover</h5><p>Held down is the hover fill darkened 20 %, the same rule as before. Dangerous rows stay as they were.</p>${menu('a')}</section>
  <section class="dh-col"><h5>For reference: the version menu</h5><p>Mock-up from the BetterMods windows. Its hover fill is the same as variant A's.</p>${versionMenu()}</section>
</div>`);

// ---------- in context ----------

const LANGUAGES = [['English', 'sel'], ['Deutsch', ''], ['Español', 'hover'], ['Français', ''], ['Italiano', ''], ['Polski', '']];

const closed = (r, value, open) => `<div class="uix-iface-vdrop-wrap" style="${px(r)}"><button type="button" class="uix-iface-vdrop" data-uix-style="dropdown" tabindex="-1" aria-expanded="${open}"><span class="uix-iface-vdrop__value">${esc(value)}</span><span class="uix-iface-vdrop__chevron">${icon('chevron-down', { size: V.dropDownChevronSize })}</span></button></div>`;

/** An example window (not a vanilla one) with an open drop-down; the drawn cursor points at one row. */
function context() {
  const w = 460;
  const h = 330;
  const at = K.anchor('CenterMiddle', w, h, 0, -40);
  const field = rect(200, 46, 240, 30);
  const rows = [['Language', ''], ['Text size', 'Normal'], ['Date format', 'Day, month, year'], ['Map colours', 'Medieval'], ['Units', 'Metric']];
  const body = rows.map(([label, value], i) => {
    const y = field.y + i * 42;
    return K.text(rect(22, y + 5, 170, 20), label) + (value ? closed(rect(field.x, y, field.w, field.h), value, false) : '');
  }).join('');
  const win = K.win({ w, h, title: 'Interface options', movable: false, body: `${body}${closed(field, 'English', true)}<div class="dh-popup" style="left:${field.x}px;top:${field.y + field.h}px">${list('a', LANGUAGES, { w: field.w })}</div>${K.button(rect(w - 120, h - 50, 100, 36), 'Close', { variant: 'primary' })}` });
  const hovered = LANGUAGES.findIndex(([, f]) => f === 'hover');
  return themed('default', 'dh-context', () => K.hud({
    body: `${K.hotbar({ entries: [['pickaxe', 1, 0.75], ['axe', 1, 0.9], ['bread', 4], ['torch', 12], ['cobble', 48]] })}<div class="mk-abs" style="left:${at.x}px;top:${at.y}px">${win}</div>`
      + K.cursor(at.x + field.x + 128, at.y + field.y + field.h + hovered * V.listLineHeight + 12),
  }));
}

const scales = () => themed('default', 'dh-sheet', () => `<h4>Variant A at four GUI scales</h4><div class="dh-cols dh-scales">${[0.5, 1, 1.25, 2].map((s) => `<section class="dh-col"><h5>${s}</h5><div class="dh-zoom" style="zoom:${s}">${list('a', SINGLE)}${list('a', MULTI, { multi: true })}</div></section>`).join('')}</div>`);

/** Same lists without forced states: they react to the real mouse. */
const calm = (rows) => rows.map(([name, flags]) => [name, flags.startsWith('sel') ? 'sel' : '']);
const live = () => themed('default', 'dh-sheet dh-live', () => `<h4>Try it with the mouse</h4><div class="dh-cols">${VARIANTS.map(({ v, title }) => `<section class="dh-col"><h5>${title}</h5><div class="dh-pair">${list(v, calm(LANGUAGES))}${list(v, calm(MULTI), { multi: true, w: 120 })}</div></section>`).join('')}</div>`);

// ---------- specs ----------

const option = { vanilla: 'dropdown.option', priority: 'P2', difficulty: 'S', controls: ['UixDropDown'] };

export default [
  { ...option, id: 'dh-context', title: 'In a window: variant A, GUI scale 1, 1280 x 720', render: context, note: 'Example window, default theme. The mouse is on "Español"; "English" is selected.' },
  { ...option, id: 'dh-live', title: 'Try it', render: live },
  ...THEME_ORDER.map((id) => ({
    ...option, id: `dh-${id}`, title: `All states: ${presetLabel(id)}`, render: () => themeSheet(id),
    note: 'A real list has one row under the mouse and, with one choice, one selected row. The game\'s lists have no disabled rows; the style only defines their look.',
  })),
  { ...option, id: 'dh-menu', title: 'Popup and context menus: the same hover', vanilla: 'menu.item', controls: ['UixMenuPanel'], render: () => `<div class="dh-stack">${menuSheet('default')}${menuSheet('ash-blood')}</div>`, note: 'Approved together with the drop-downs.' },
  { ...option, id: 'dh-scales', title: 'GUI scales', render: scales },
];

export const css = `
.dh-theme { color: var(--uix-color-text); font-family: var(--uix-font-body); font-weight: var(--uix-weight-body); font-size: var(--uix-text-sm); line-height: var(--uix-line-height); }
.dh-stack { display: grid; gap: 16px; width: max-content; }
.dh-sheet { width: max-content; box-sizing: border-box; padding: 16px 20px 18px; border-radius: var(--uix-radius-lg); border: 1px solid var(--uix-color-border); background: linear-gradient(var(--uix-color-surface), var(--uix-color-surface)), var(--uix-color-background); }
.dh-sheet :is(h4, h5, h6, p) { margin: 0; }
.dh-sheet h4 { margin-bottom: 12px; font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); font-size: var(--uix-text-lg); }
.dh-sheet h4 small { margin-left: 8px; font-family: var(--uix-font-body); font-weight: 400; font-size: var(--uix-text-sm); color: var(--uix-color-text-muted); }
.dh-cols { display: flex; align-items: flex-start; gap: 24px; }
.dh-col { width: 338px; }
.dh-col h5 { font-family: var(--uix-font-family-medium); font-weight: 500; font-size: var(--uix-text-base); }
.dh-sheet .dh-col > p { min-height: 42px; margin-top: 2px; color: var(--uix-color-text-muted); }
.dh-sheet--menu .dh-col > p { margin-bottom: 10px; }
.dh-sheet .dh-col h6 { margin: 12px 0 6px; font-weight: inherit; font-size: var(--uix-text-sm); color: var(--uix-color-text-muted); }
.dh-pair { display: flex; align-items: flex-start; gap: 12px; }
.dh-legend { list-style: none; margin: 0; padding: 0; font-size: var(--uix-text-sm); color: var(--uix-color-text-muted); }
.dh-legend > li { height: var(--dh-pitch); line-height: var(--dh-pitch); white-space: nowrap; }
.dh-figures { display: grid; grid-template-columns: 1fr auto; gap: 2px 12px; margin: 14px 0 0; padding-top: 10px; border-top: 1px solid var(--uix-color-border); }
.dh-figures dt { color: var(--uix-color-text-muted); }
.dh-figures dd { margin: 0; text-align: right; font-variant-numeric: tabular-nums; }
/* The list: the real classes (variant A = controls.css alone); places from the game's layout. */
.dh-list.uix-iface-vdrop__menu { position: relative; left: auto; top: auto; flex: none; min-width: 0; max-height: none; overflow: hidden; }
.dh-opt.uix-iface-vdrop__option { position: absolute; margin: 0; padding: 0 0 0 ${V.listTextInset}px; gap: ${V.listCheckGap}px; pointer-events: none; }
.dh-list[data-multi] .dh-opt.uix-iface-vdrop__option { padding-left: ${V.listCheckInset}px; }
.dh-check.uix-iface-vdrop__check { width: ${CHECK_SIZE}px; height: ${CHECK_SIZE}px; }
.dh-live .dh-opt.uix-iface-vdrop__option { pointer-events: auto; }
.dh-host .dh-list[data-v="before"] .dh-opt.uix-iface-vdrop__option:is(.is-active, :hover) { background: var(--uix-color-surface-raised); }
.dh-list[data-v="b"] .dh-opt:is(.is-active, :hover) { box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--uix-color-border) 75%, white); }
/* menu.item */
.dh-menu.uix-menu--static { flex: none; width: 184px; }
.dh-menu + .dh-legend, .dh-versions + .dh-legend { padding-top: 5px; }
.dh-menu .dh-item { box-sizing: border-box; pointer-events: none; }
.dh-menu .dh-item.is-pressed { background: var(--uix-row-pressed); }
.dh-menu .dh-item.is-pressed > * { translate: 0 1px; }
.dh-menu[data-v="before"] .dh-item.is-active:not(.uix-menu__item--danger) { background: var(--uix-color-surface-raised); }
.dh-menu[data-v="before"] .dh-item.is-pressed { background: color-mix(in srgb, var(--uix-color-surface-raised) 80%, black); }
/* The version menu's own look, for reference. */
.dh-versions { position: relative; flex: none; width: 170px; box-sizing: border-box; border-radius: var(--uix-radius-md); border: 1px solid var(--uix-color-border); box-shadow: var(--uix-elevation-3); background: linear-gradient(180deg, color-mix(in srgb, var(--uix-color-surface-raised) 98%, white), var(--uix-color-surface-raised)); }
.dh-entry { position: absolute; left: 4px; right: 4px; height: 30px; padding-left: 10px; display: flex; align-items: center; box-sizing: border-box; border-radius: var(--uix-radius-sm); font-size: 16px; }
.dh-entry > i { width: 14px; margin-right: 7px; display: grid; place-items: center; color: var(--uix-color-text-muted); }
.dh-entry.is-sel { background: color-mix(in srgb, var(--uix-color-primary) 16%, transparent); }
.dh-entry.is-sel > i { color: color-mix(in srgb, var(--uix-color-primary) 70%, white); }
.dh-entry.is-hover { background: color-mix(in srgb, var(--uix-color-surface-raised) 85%, white); }
/* in context + scales */
.dh-popup { position: absolute; z-index: 3; }
.dh-scales .dh-col { width: auto; }
.dh-zoom { display: grid; gap: 10px; justify-items: start; margin-top: 8px; }
`;
