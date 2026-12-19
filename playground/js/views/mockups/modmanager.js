// Mod manager layouts - three alternative layouts of the main-menu "Installed mods" window (vanilla GuiScreenMods as
// extended by BetterMods: profiles, versions, updates). The approved paint-only restyle is the Interfaces view's
// "Main menu Mods window" section (views/mainmenu-mods.js); these cards only explore other arrangements of the SAME
// functionality. Design only: every look is an existing control / CSS class with its registered style class in
// data-uix-style (mods.* from UixModsScreenStyles, button.*, badge.*, chip*, input, checkbox*, switch*, label, nav,
// status.*). The local css below is layout only (flex / grid placement) plus mirrors of two registered classes that no
// shared stylesheet draws any more (mods.card.selected, mods.detail). Sample data follows the user's screenshot.
// Default export: array of window specs (see mockups.js / kit.js).

import * as K from './kit.js';
import { btn, menuItems } from '../_html.js';
import { MODS_MOCK, MODS_STYLE, MODS_MANAGER as MM, MODS_ROW } from '../../mainmenu-mods-consts.js';
import { iconCardButton } from '../mainmenu-mods.js';

const { esc, icon, rect, px } = K;

// The Mods screen classes (.uix-mods-*) live in css/mainmenu-mods.css, which views/mainmenu-mods.js injects; inject it here
// too so this module never depends on the Interfaces view having been imported first.
const CSS_HREF = new URL('../../../css/mainmenu-mods.css', import.meta.url).href;
if (typeof document !== 'undefined' && !document.querySelector('link[data-mods-css]')) {
  const link = document.createElement('link');
  link.rel = 'stylesheet';
  link.href = CSS_HREF;
  link.dataset.modsCss = '';
  document.head.append(link);
}

// ---------- geometry (window px, GUI scale 1; the restyle's footprint so the variants compare 1:1) ----------

const W = MODS_MOCK.defaultWidth;
const H = MODS_MOCK.defaultHeight;
const P = K.SHELL.padding;
const TOP = K.SHELL.contentTop;
const CW = W - 2 * P;
/** sm control height (UixButton Sm = 7 x spacing base). */
const ROW = 28;
const GAP = 8;
const FOOT_Y = H - P - ROW;

// ---------- sample data ----------

/** versions: installed, newest first; update: newer release on the mod DB; actions: card buttons BetterMods shows. */
const MODS = [
  { id: 'bettermods', name: 'BetterMods', type: 'Code', side: 'Client', icon: 'layers', hue: 205, author: 'Seggr', self: true,
    desc: 'Mod profiles for the mod manager',
    about: 'Mod profiles for the mod manager: keep several sets of mods and versions, switch between them, update installed mods and browse the mod DB without leaving the game.',
    versions: ['1.2.6', '1.2.5'], update: '1.2.7', actions: ['shortcut', 'page'] },
  { id: 'betterruins', name: 'BetterRuins', type: 'Content', side: 'Universal', icon: 'home', hue: 40, author: 'NiclAss',
    desc: 'More ruins, vaults and abandoned camps across the world', versions: ['0.6.5', '0.6.4'], actions: ['page'] },
  { id: 'betteruix', name: 'BetterUIX', type: 'Code', side: 'Client', icon: 'palette', hue: 28, author: 'BetterUIX',
    desc: 'Themed controls and the BetterUIX replacement of the vanilla windows', versions: ['0.1.0'], actions: ['settings'],
    deps: [{ name: 'BetterMods', need: '1.2.0', ok: true }] },
  { id: 'creative', name: 'Creative Mode', type: 'Code', side: 'Universal', icon: 'hammer', hue: 50, author: 'Tyron', core: true,
    desc: 'Creative game mode: the creative inventory and building tools', versions: ['1.22.7'] },
  { id: 'game', name: 'Essentials', type: 'Code', side: 'Universal', icon: 'pickaxe', hue: 30, author: 'Tyron', core: true,
    desc: 'Core game systems: blocks, items, entities and world generation', versions: ['1.22.7'] },
  { id: 'portals', name: 'Portals', type: 'Code', side: 'Universal', icon: 'compass', hue: 265, author: 'Seggr',
    desc: 'Linkable portals between far-apart places', versions: ['0.2.0'], actions: ['page'] },
  { id: 'survival', name: 'Survival Mode', type: 'Code', side: 'Universal', icon: 'sword', hue: 0, author: 'Tyron', core: true,
    desc: 'Survival game mode content and mechanics', versions: ['1.22.7'] },
  { id: 'configlib', name: 'Config lib', type: 'Code', side: 'Universal', icon: 'sliders', hue: 170, author: 'Dee Mock',
    desc: 'Library for mod configs with an in-game editor and server sync', versions: ['1.5.1'], actions: ['settings', 'page'] },
  { id: 'expandedfoods', name: 'Expanded Foods', type: 'Code', side: 'Universal', icon: 'apple', hue: 0, author: 'Eve Fixture',
    desc: 'Over a hundred new foods, drinks and preserves', versions: ['1.7.4'], actions: ['page'],
    deps: [{ name: 'A Culinary Artillery', need: '1.2.5', ok: false, why: 'not installed' }] },
  { id: 'pixelicons', name: 'Pixel Icons', type: 'Content', side: 'Client', icon: 'star', hue: 280, author: 'Hal Outline',
    desc: 'Hand-drawn pixel art for item and block icons', versions: ['2.0.0'], actions: ['page'] },
  { id: 'statushud', name: 'Status HUD', type: 'Code', side: 'Client', icon: 'clock', hue: 220, author: 'Ivy Template',
    desc: 'Configurable HUD elements: time, weather, temperature and more', versions: ['3.4.0'], actions: ['settings', 'page'] },
];
const BY_ID = Object.fromEntries(MODS.map((m) => [m.id, m]));

const ACTIONS = {
  shortcut: { label: 'Add Shortcut', icon: 'bookmark' },
  page: { label: 'Open mod page', icon: 'external-link' },
  settings: { label: 'Settings', icon: 'settings' },
};
const SORTS = ['Name', 'Enabled', 'Updates'];
const CHIPS = [['all', 'All'], ['on', 'Enabled'], ['off', 'Disabled'], ['updates', 'Updates'], ['code', 'Code'], ['content', 'Content']];

function newState() {
  return {
    profiles: [
      { id: 'p1', name: 'Profile 1', on: new Set(['bettermods', 'betteruix', 'creative', 'game', 'survival', 'portals']), ver: {} },
      { id: 'p2', name: 'withVer', on: new Set(['bettermods', 'betterruins', 'betteruix', 'game', 'survival', 'configlib']), ver: { bettermods: '1.2.5', betterruins: '0.6.4' } },
    ],
    active: 'p1', viewed: 'p1', filter: '', sort: 0, chip: 'all', selected: 'bettermods',
    // BetterMods' Diagnostics.Enabled: the icon toggle on its own row (UixModRowLayout.IconButton, left of the "more" button).
    diag: true,
  };
}
/** One state per variant (kept across theme re-renders). */
const STATE = { a: newState(), b: newState(), c: newState() };

// ---------- derived ----------

const viewedOf = (s) => s.profiles.find((p) => p.id === s.viewed);
const isOn = (s, m) => viewedOf(s).on.has(m.id);
const verOf = (s, m) => viewedOf(s).ver[m.id] ?? m.versions[0];
/** BetterMods' bulk switch never touches BetterMods itself or the core mods. */
const switchable = (m) => !m.self && !m.core;
const UPDATES = MODS.filter((m) => m.update).length;

function chipMatch(s, m, chip) {
  switch (chip) {
    case 'on': return isOn(s, m);
    case 'off': return !isOn(s, m);
    case 'updates': return !!m.update;
    case 'code': return m.type === 'Code';
    case 'content': return m.type === 'Content';
    default: return true;
  }
}

function shownMods(s, chip = 'all') {
  const q = s.filter.trim().toLowerCase();
  const byName = (a, b) => a.name.localeCompare(b.name);
  const sort = SORTS[s.sort];
  return MODS.filter((m) => (!q || m.name.toLowerCase().includes(q) || m.id.includes(q)) && chipMatch(s, m, chip))
    .sort((a, b) => (sort === 'Enabled' ? isOn(s, b) - isOn(s, a) : sort === 'Updates' ? !!b.update - !!a.update : 0) || byName(a, b));
}

const onCount = (s) => MODS.filter((m) => isOn(s, m)).length;

// ---------- building blocks (existing classes only) ----------

const badge = (variant, label, title = '') =>
  `<span class="uix-badge uix-badge--${variant} uix-mods-badge" data-uix-style="badge.${variant}"${title ? ` title="${esc(title)}"` : ''}>${esc(label)}</span>`;

const typeBadge = (m) => badge('secondary', m.type, `${m.type} mod`);
const updateBadge = (m, text = `${m.update}`) => (m.update ? badge('success', text, `Update available: ${m.update} (Update all, above)`) : '');

/** mods.card.icon: the opaque vanilla-brown icon well (hue = stand-in for the mod's icon.png). */
const modIcon = (m, box, size) =>
  `<span class="uix-mods-icon" data-uix-style="mods.card.icon" style="--_hue:${m.hue};width:${box}px;height:${box}px">${icon(m.icon, { size })}</span>`;

const title = (m, size = '') => `<b class="uix-mods-card__title"${size ? ` style="font-size:var(--uix-text-${size})"` : ''}>${esc(m.name)}</b>`;

/** Version: mods.card.version picker (UixMenuButton -> dropdown.menu) for multi-version mods, a plain label otherwise. */
function version(s, m) {
  const v = verOf(s, m);
  if (m.versions.length < 2) return `<span class="uix-mods-version" data-uix-style="label">v${esc(v)}</span>`;
  const rows = [...(m.update ? [m.update] : []), ...m.versions].map((x) => ({
    label: x === m.update ? `${x} (download)` : x, radio: `mm-ver-${m.id}`, checked: x === v,
  }));
  return `<button type="button" class="uix-mods-version is-picker" data-uix-style="mods.card.version" data-uix="menu" data-placement="bottom-end" aria-label="${esc(m.name)} version">`
    + `v${esc(v)}${icon('chevron-down', { size: 12 })}</button><template>${menuItems(['Version in ' + viewedOf(s).name, ...rows])}</template>`;
}

/** UixSwitch at the restyle's 75 % (direct child of the card, so an off card dims everything but the switch). */
function modSwitch(s, m) {
  const on = isOn(s, m);
  return `<span class="uix-mods-card__switch mk-mm-sw"><input type="checkbox" role="switch" class="uix-switch" data-uix-style="${on ? 'switch.checked' : 'switch'}" `
    + `aria-label="${esc(m.name)} on in ${esc(viewedOf(s).name)}"${on ? ' checked' : ''} data-mm-toggle="${m.id}"></span>`;
}

/** Ghost icon button (UixIconButton, button.ghost) with a UixTooltip. */
const iconAction = (m, key) => btn('', {
  variant: 'ghost', size: 'sm', iconName: ACTIONS[key].icon,
  attrs: `data-uix-style="button.ghost" aria-label="${ACTIONS[key].label}" data-tooltip="${ACTIONS[key].label}" data-report="${esc(m.name)}: ${ACTIONS[key].label}"`,
});

const button = (label, variant, iconName, extra = '') =>
  btn(label, { variant, size: 'sm', iconName, attrs: `data-uix-style="button.${variant}" ${extra}` });

const reportBtn = (label, variant, iconName) => button(label, variant, iconName, `data-report="${esc(label)}"`);

const card = (s, m, cls, body, extra = '') => {
  const on = isOn(s, m);
  return `<div class="uix-mods-card ${cls}" role="listitem" data-uix-style="${on ? 'mods.card' : 'mods.card.off'}" data-state="${on ? 'on' : 'off'}" data-mod="${m.id}"${extra}>${body}</div>`;
};

const statusText = () => `<span class="uix-mods-status mk-mm-status" data-tone="success" data-uix-style="mods.updatestatus">${UPDATES} update${UPDATES === 1 ? '' : 's'} available</span>`;
const updateAll = () => button('Update all', 'primary', 'download', 'data-report="Update all (BetterMods downloads every exact update)"');
const browse = () => reportBtn('Find New Mods', 'outline', 'compass');

function profileTabs(s) {
  return s.profiles.map((p) => {
    const on = p.id === s.viewed;
    const applied = p.id === s.active ? '<span class="uix-mods-tab__applied" data-uix-style="mods.profiletab.applied" title="Applied: the profile the game loads"></span>' : '';
    return `<button type="button" class="uix-mods-tab" role="tab" aria-selected="${on}" data-uix-style="${on ? 'mods.profiletab.viewed' : 'mods.profiletab'}" data-mm-tab="${p.id}" `
      + `title="Left-click: view and edit · right-click: rename / delete">${applied}${esc(p.name)}</button>`;
  }).join('')
    + `<button type="button" class="uix-mods-tab uix-mods-tab--add" data-uix-style="mods.profiletab" data-mm-tab="+" aria-label="New profile" data-tooltip="New profile (a copy of the viewed one)">${icon('plus', { size: 14 })}</button>`;
}

const filterInput = (s, w) => `<div class="uix-input-group uix-mods-filter mk-mm-filter" style="width:${w}px">${icon('search')}`
  + `<input type="search" class="uix-mods-filter__input" data-uix-style="input" placeholder="Filter mods" aria-label="Filter mods" value="${esc(s.filter)}" data-mm-filter></div>`;

const sortButton = (s) => btn(`Sort: ${SORTS[s.sort]}`, { variant: 'outline', size: 'sm', iconRight: 'chevrons-up-down', cls: 'uix-mods-sort',
  attrs: 'data-uix-style="button.outline" data-mm-sort title="Cycles Name, Enabled first, Updates first (not saved)"' });

/** "6 of 11 on" + the bulk switch (UixCheckbox, indeterminate when only some shown mods are on). */
function counter(s, list) {
  const sw = list.filter(switchable);
  const n = sw.filter((m) => isOn(s, m)).length;
  const st = n === 0 ? 'none' : n === sw.length ? 'all' : 'some';
  const filtered = list.length !== MODS.length ? ` · ${list.length} shown` : '';
  return `<span class="uix-mods-count" data-uix-style="label">${onCount(s)} of ${MODS.length} on${filtered}</span>`
    + `<input type="checkbox" class="uix-checkbox mk-mm-master" data-uix-style="${st === 'none' ? 'checkbox' : 'checkbox.checked'}" aria-label="Switch all shown mods" `
    + `data-tooltip="Switch every shown mod (never BetterMods or core mods)" data-mm-master="${st}"${st === 'all' ? ' checked' : ''}${st === 'some' ? ' data-indeterminate' : ''}>`;
}

const applyButton = (s, extra = '') => button('Apply Profile', 'primary', 'check',
  `data-mm-apply ${s.viewed === s.active ? 'disabled title="Already the applied profile"' : 'title="Make the viewed profile the one the game loads"'} ${extra}`);

const emptyList = (s) => `<div class="uix-mods-empty" data-uix-style="mods.empty">${icon('search', { size: 30 })}<p>No mods match “${esc(s.filter.trim())}”</p>`
  + '<small>The filter matches mod names and mod ids.</small></div>';

/** UixPanel inset + UixScrollbar look (the restyle's list well), scrolling body. */
const listWell = (r, body, cls = '') =>
  `<div class="uix-iface-inset uix-mods-list mk-abs" style="${px(r)}" role="list"><div class="uix-mods-list__scroll ${cls}">${body}</div></div>`;

const styleVars = () => `--mods-off:${MODS_STYLE.offContentAlpha};--mods-err-mix:${MODS_STYLE.errorFillMix * 100}%;--mods-ring:${MODS_STYLE.selectedRingAlpha * 100}%;`
  + `--mods-hover:${MODS_STYLE.hoverFillAlpha * 100}%;--mods-icon-bg:${MODS_MOCK.iconBackground};--mods-remote:${MODS_STYLE.remoteVersionAlpha}`;

const shell = (variant, body) => K.win({ w: W, h: H, title: 'Mods', movable: false, body, cls: `uix-mods-window mk-mm`, style: `${styleVars()}` })
  .replace('class="uix-iface-window', `data-mm="${variant}" class="uix-iface-window`);

// ---------- A: refined list ----------

function variantA() {
  const s = STATE.a;
  const list = shownMods(s);
  const head = `<div class="uix-mods-tabs mk-mm-head mk-abs" role="tablist" style="${px(rect(P, TOP, CW, 32))}">`
    + `<b class="uix-mods-heading">Installed mods</b>${profileTabs(s)}<span class="mk-mm-spacer"></span>${statusText()}${updateAll()}`
    + btn('', { variant: 'outline', size: 'sm', iconName: 'compass', attrs: 'data-uix-style="button.outline" aria-label="Find New Mods" data-tooltip="Find New Mods" data-report="Find New Mods"' })
    + '</div>';
  const toolY = TOP + 32 + GAP;
  const toolbar = `<div class="mk-mm-flex mk-abs" style="${px(rect(P, toolY, CW, ROW))}">${filterInput(s, 260)}${sortButton(s)}<span class="mk-mm-spacer"></span>${counter(s, list)}</div>`;
  const rows = list.map((m) => card(s, m, 'mk-mm-arow',
    modIcon(m, 40, 22)
    + `<span class="mk-mm-text"><span class="mk-mm-line">${title(m)}${typeBadge(m)}${updateBadge(m, `Update ${m.update}`)}</span>`
    + `<span class="mk-mm-sub"><span class="uix-mods-card__by">${esc(m.author)}</span> - ${esc(m.desc)}</span></span>`
    + `<span class="mk-mm-actions"><span class="mk-mm-reveal">${(m.actions ?? []).map((a) => iconAction(m, a)).join('')}</span></span>`
    + `<span class="mk-mm-ver">${version(s, m)}</span>`
    + modSwitch(s, m))).join('');
  const listY = toolY + ROW + GAP;
  const well = listWell(rect(P, listY, CW, FOOT_Y - GAP - listY), list.length ? `<div class="mk-mm-stack">${rows}</div>` : emptyList(s));
  const footer = `<div class="mk-mm-flex mk-abs" style="${px(rect(P, FOOT_Y, CW, ROW))}">`
    + `<span class="mk-mm-grouplabel" data-uix-style="label">Profile</span>${reportBtn('Export profile', 'outline', 'upload')}${reportBtn('Import profile', 'outline', 'download')}${applyButton(s)}`
    + `<span class="mk-mm-spacer"></span>${reportBtn('Open Mods Folder', 'outline', 'folder')}${reportBtn('Reload Mods', 'outline', 'refresh')}</div>`;
  return shell('a', head + toolbar + well + footer);
}

// ---------- B: master-detail ----------

function depsList(m) {
  const deps = [{ name: 'Game', need: '1.22.0', ok: true }, ...(m.deps ?? [])];
  return '<ul class="uix-mods-deps">' + deps.map((d) => (d.ok
    ? `<li class="uix-mods-dep" data-uix-style="status.ok">${icon('check-circle', { size: 14 })}<span>${esc(d.name)} ${esc(d.need)} or newer</span></li>`
    : `<li class="uix-mods-dep is-problem" data-uix-style="status.error">${icon('alert-triangle', { size: 14 })}<span>${esc(d.name)} ${esc(d.need)} or newer: ${esc(d.why)}</span></li>`)).join('')
    + '</ul>';
}

function detail(s, m) {
  if (!m) return `<div class="uix-mods-empty" data-uix-style="mods.empty">${icon('list', { size: 30 })}<p>No mod selected</p><small>Pick a mod on the left.</small></div>`;
  const on = isOn(s, m);
  const flags = (m.core ? badge('info', 'Core', 'A core mod: switching it off asks first') : '') + (m.self ? badge('info', 'All profiles', "Every profile shares BetterMods' version and switch") : '');
  const actions = (m.actions ?? []).map((a) => reportBtn(ACTIONS[a].label, 'outline', ACTIONS[a].icon).replace('data-report="', `data-report="${esc(m.name)}: `)).join('');
  const update = m.update
    ? `<p class="uix-mods-note" data-tone="success">Update available: ${esc(m.update)}</p><button type="button" class="uix-mods-cardbtn" data-uix-style="mods.cardbutton" data-style="button" data-report="${esc(m.name)}: Update to ${esc(m.update)}">Update to ${esc(m.update)}</button>`
    : '<p class="uix-mods-note">No newer release for 1.22.7</p>';
  return `<div class="mk-mm-dhead">${modIcon(m, 88, 44)}`
    + `<div class="mk-mm-text"><span class="mk-mm-dname">${esc(m.name)}</span>`
    + `<span class="mk-mm-line">${typeBadge(m)}${badge('outline', m.side, m.side === 'Universal' ? 'Client and server' : `${m.side} side only`)}${flags}</span>`
    + `<span class="mk-mm-sub">by <span class="uix-mods-card__by">${esc(m.author)}</span> · <code>${esc(m.id)}</code></span></div>`
    + `<label class="uix-check mk-mm-dswitch"><input type="checkbox" role="switch" class="uix-switch" data-uix-style="${on ? 'switch.checked' : 'switch'}" data-mm-toggle="${m.id}"${on ? ' checked' : ''}>`
    + `<span>${on ? 'On' : 'Off'} in ${esc(viewedOf(s).name)}</span></label></div>`
    + `<div class="mk-mm-flex"><span class="mk-mm-grouplabel" data-uix-style="label">Version</span>${version(s, m)}${update}</div>`
    + `<p class="mk-mm-desc">${esc(m.about ?? m.desc)}</p>`
    + (actions ? `<div class="mk-mm-flex mk-mm-wrap">${actions}</div>` : '<p class="uix-mods-note">Core game mod: no settings, mod page or shortcut.</p>')
    + `<i class="mk-mm-rule"></i><div class="mk-mm-dsection"><span class="mk-mm-grouplabel" data-uix-style="label">Dependencies (modinfo; placeholder)</span>${depsList(m)}</div>`;
}

function variantB() {
  const s = STATE.b;
  const list = shownMods(s);
  if (!list.some((m) => m.id === s.selected)) s.selected = list[0]?.id ?? null;
  const head = `<div class="uix-mods-header mk-abs" style="${px(rect(P, TOP, CW, ROW))}"><b class="uix-mods-heading">Installed mods</b>`
    + `${statusText().replace('mk-mm-status', '')}${updateAll()}${browse()}</div>`;
  const tabsY = TOP + ROW + 6;
  const viewing = s.viewed === s.active ? 'Viewing the applied profile: changes apply at once' : `Viewing <b>${esc(viewedOf(s).name)}</b>: changes apply on Apply Profile`;
  const tabs = `<div class="uix-mods-tabs mk-abs" role="tablist" style="${px(rect(P, tabsY, CW, 32))}">${profileTabs(s)}<span class="uix-mods-tabs__hint">${viewing}</span></div>`;
  const bodyY = tabsY + 32 + GAP;
  const bodyH = FOOT_Y - GAP - bodyY;
  const LW = 300;
  const filter = `<div class="mk-mm-flex mk-abs" style="${px(rect(P, bodyY, LW, ROW))}">${filterInput(s, LW)}</div>`;
  const tool = `<div class="mk-mm-flex mk-abs" style="${px(rect(P, bodyY + ROW + 6, LW, ROW))}">${sortButton(s)}<span class="mk-mm-spacer"></span>${counter(s, list)}</div>`;
  const listY = bodyY + 2 * ROW + 12;
  const rows = list.map((m) => card(s, m, 'mk-mm-brow',
    modIcon(m, 28, 16) + `<span class="mk-mm-line mk-mm-grow">${title(m, 'sm')}${updateBadge(m)}</span>` + modSwitch(s, m),
    ` data-mm-select="${m.id}" tabindex="0" aria-selected="${m.id === s.selected}"${m.id === s.selected ? ' data-selected' : ''}`)
    .replace(/data-uix-style="mods\.card(\.off)?"/, (x) => (m.id === s.selected ? 'data-uix-style="mods.card.selected"' : x))).join('');
  const well = listWell(rect(P, listY, LW, bodyY + bodyH - listY), list.length ? `<div class="mk-mm-stack">${rows}</div>` : emptyList(s));
  const pane = `<div class="mk-mm-detail mk-abs" data-uix-style="mods.detail" style="${px(rect(P + LW + 10, bodyY, CW - LW - 10, bodyH))}">${detail(s, BY_ID[s.selected])}</div>`;
  const footer = `<div class="uix-mods-footer mk-abs" style="${px(rect(P, FOOT_Y, CW, ROW))}"><span class="uix-mods-footer__side">`
    + `${reportBtn('Export profile', 'outline', 'upload')}${reportBtn('Import profile', 'outline', 'download')}</span>${applyButton(s)}`
    + `<span class="uix-mods-footer__side uix-mods-footer__side--right">${reportBtn('Reload Mods', 'outline', 'refresh')}${reportBtn('Open Mods Folder', 'outline', 'folder')}</span></div>`;
  return shell('b', head + tabs + filter + tool + well + pane + footer);
}

// ---------- C: profiles sidebar + mod list ----------

function variantC() {
  const s = STATE.c;
  const list = shownMods(s, s.chip);
  const head = `<div class="uix-mods-header mk-abs" style="${px(rect(P, TOP, CW, ROW))}"><b class="uix-mods-heading">Installed mods</b>`
    + `${statusText().replace('mk-mm-status', '')}${updateAll()}${browse()}</div>`;
  // C# UixModManagerLayout (MODS_MANAGER): status bar strip at the bottom, sidebar + main area above it.
  const barY = H - P - MM.statusBarHeight;
  const sideY = TOP + MM.headerHeight + MM.gap;
  const SW = MM.sidebarWidth;
  // nav.item / nav.item.selected (UixNavigationStyles): the generic vertical list item classes (TODO-0178), applied dot = mods.profiletab.applied.
  const profiles = s.profiles.map((p) => {
    const on = p.id === s.viewed;
    const applied = p.id === s.active ? '<span class="uix-mods-tab__applied" data-uix-style="mods.profiletab.applied" title="Applied: the profile the game loads"></span>' : '';
    return `<button type="button" class="uix-tab uix-tab--vertical" role="tab" aria-selected="${on}" data-uix-style="${on ? 'nav.item.selected' : 'nav.item'}" data-mm-tab="${p.id}" title="Left-click: view and edit · right-click: rename / delete">`
      + `${icon(on ? 'check-circle' : 'list', { size: 14 })}<span>${esc(p.name)}</span>${applied}</button>`;
  }).join('');
  const viewing = s.viewed === s.active ? 'Viewing the applied profile: changes apply at once.' : `Viewing ${esc(viewedOf(s).name)}: changes apply on Apply Profile.`;
  const side = `<div class="mk-mm-side mk-abs" style="${px(rect(P, sideY, SW, barY - MM.gap - sideY))}">`
    + `<span class="mk-mm-grouplabel" data-uix-style="mods.note">Profiles</span><div class="mk-mm-vtabs" role="tablist" aria-orientation="vertical">${profiles}</div>`
    + btn('New profile', { variant: 'ghost', size: 'sm', iconName: 'plus', cls: 'uix-btn--block mk-mm-left', attrs: 'data-uix-style="button.ghost" data-mm-tab="+" title="A copy of the viewed profile"' })
    + `<span class="mk-mm-spacer"></span><p class="uix-mods-note" data-uix-style="mods.note">${viewing}</p>`
    + applyButton(s, '').replace('uix-btn--sm', 'uix-btn--sm uix-btn--block')
    + button('Export profile', 'outline', 'upload', 'data-report="Export profile"').replace('uix-btn--sm', 'uix-btn--sm uix-btn--block')
    + button('Import profile', 'outline', 'download', 'data-report="Import profile"').replace('uix-btn--sm', 'uix-btn--sm uix-btn--block')
    + '</div>';
  const MX = P + SW + MM.sidebarGap;
  const MW = W - P - MX;
  const tool = `<div class="mk-mm-flex mk-abs" style="${px(rect(MX, sideY, MW, MM.controlHeight))}">${filterInput(s, MM.filterWidth)}${sortButton(s)}<span class="mk-mm-spacer"></span>${counter(s, list)}</div>`;
  const chipY = sideY + MM.controlHeight + MM.gap;
  // Single-select chips: C# UixChip.Exclusive (clicking the selected chip keeps it); counts stay live (UixChip.SetText).
  const chips = `<div class="mk-mm-flex mk-mm-chips mk-abs" role="radiogroup" aria-label="Show" style="${px(rect(MX, chipY, MW, MM.chipRowHeight))}">`
    + CHIPS.map(([k, label]) => {
      const n = MODS.filter((m) => chipMatch(s, m, k)).length;
      const sel = s.chip === k;
      return `<button type="button" class="uix-chip" role="radio" aria-checked="${sel}" aria-pressed="${sel}" data-uix-style="${sel ? 'chip.selected' : 'chip'}" data-mm-chip="${k}">${sel ? icon('check') : ''}${label} <span class="mk-mm-n">${n}</span></button>`;
    }).join('') + '</div>';
  const rows = list.map((m) => {
    // The overflow "more" button: mods.cardbutton.icon (the framed square of the icon buttons beside it, so they read as siblings).
    const menu = (m.actions ?? []).length
      ? `<button type="button" class="uix-mods-iconbtn" data-uix="menu" data-placement="bottom-end" data-uix-style="mods.cardbutton.icon" aria-label="${esc(m.name)} actions" data-tooltip="Actions">${icon('more', { size: 14 })}</button>`
        + `<template>${menuItems([m.name, ...m.actions.map((a) => ({ label: ACTIONS[a].label, icon: ACTIONS[a].icon }))])}</template>`
      : '';
    // BetterMods' own row: its diagnostics on/off icon button on the row (never in the menu), MODS_ROW.iconButtonGap left of "more".
    const diag = m.self
      ? iconCardButton({ label: 'Diagnostics on/off', icon: s.diag ? 'on' : 'off',
        tooltip: s.diag ? 'Diagnostics: on - recording this launch. Click to disable: recording stops from the next game launch. Recorded data is kept.'
          : 'Diagnostics: off - this launch keeps recording until the game is closed, then it stops. Click to enable again.' },
      `data-mm-diag style="margin-right:${MODS_ROW.iconButtonGap}px"`)
      : '';
    // Same row as A (mk-mm-arow), the action column holding the overflow menu (always visible) instead of hover-revealed icons.
    return card(s, m, 'mk-mm-arow',
      modIcon(m, 40, 22)
      + `<span class="mk-mm-text"><span class="mk-mm-line">${title(m)}${typeBadge(m)}${m.core ? badge('info', 'Core', 'A core mod: switching it off asks first') : ''}${updateBadge(m, `Update ${m.update}`)}</span>`
      + `<span class="mk-mm-sub"><span class="uix-mods-card__by">${esc(m.author)}</span> - ${esc(m.desc)}</span></span>`
      + `<span class="mk-mm-menu">${diag}${menu}</span>`
      + `<span class="mk-mm-ver">${version(s, m)}</span>`
      + modSwitch(s, m));
  }).join('');
  const listY = chipY + MM.chipRowHeight + MM.gap;
  const well = listWell(rect(MX, listY, MW, barY - MM.gap - listY), list.length ? `<div class="mk-mm-stack">${rows}</div>` : emptyList(s));
  // statusbar (UixStatusBarStyles): top hairline rule, muted status text; Open Mods Folder / Reload Mods as ghost buttons.
  const bar = `<div class="mk-mm-statusbar mk-abs" data-uix-style="statusbar" style="${px(rect(P, barY, CW, MM.statusBarHeight))}">`
    + `<span class="mk-mm-statustext">${onCount(s)} of ${MODS.length} mods on · ${UPDATES} update available · ${esc(s.profiles.find((p) => p.id === s.active).name)} applied</span>`
    + `<span class="mk-mm-spacer"></span>${reportBtn('Open Mods Folder', 'ghost', 'folder')}${reportBtn('Reload Mods', 'ghost', 'refresh')}</div>`;
  return shell('c', head + side + tool + chips + well + bar);
}

// ---------- interaction (light; nothing is saved) ----------

const RENDER = { a: variantA, b: variantB, c: variantC };

function wire(key, cardEl, report) {
  const say = (t) => report(`Mod manager ${key.toUpperCase()}: ${t}`);
  const stage = () => cardEl.querySelector('.mk-card__stage');
  const rerender = (focusFilter = false) => {
    const st = stage();
    const caret = focusFilter ? st.querySelector('[data-mm-filter]')?.selectionStart : null;
    const scroll = st.querySelector('.uix-mods-list__scroll')?.scrollTop ?? 0;
    st.innerHTML = RENDER[key]();
    K.layoutTitleBars(st);
    st.dispatchEvent(new CustomEvent('uix-mount', { bubbles: true }));
    st.querySelectorAll('input[data-indeterminate]').forEach((b) => { b.indeterminate = true; });
    const sc = st.querySelector('.uix-mods-list__scroll');
    if (sc) sc.scrollTop = scroll;
    if (focusFilter) {
      const input = st.querySelector('[data-mm-filter]');
      input?.focus();
      if (input && caret != null) input.setSelectionRange(caret, caret);
    }
  };
  const s = STATE[key];
  stage()?.querySelectorAll('input[data-indeterminate]').forEach((b) => { b.indeterminate = true; });

  cardEl.addEventListener('click', (e) => {
    const t = e.target;
    if (!t.closest('[data-mm]') || t.closest('[data-uix="menu"]')) return;
    const tab = t.closest('[data-mm-tab]');
    if (tab) {
      if (tab.dataset.mmTab === '+') {
        const src = viewedOf(s);
        const id = `p${s.profiles.length + 1}`;
        s.profiles.push({ id, name: `Profile ${s.profiles.length + 1}`, on: new Set(src.on), ver: { ...src.ver } });
        s.viewed = id;
        say(`new profile (copy of ${src.name})`);
      } else s.viewed = tab.dataset.mmTab;
      rerender();
      return;
    }
    if (t.closest('[data-mm-sort]')) { s.sort = (s.sort + 1) % SORTS.length; rerender(); return; }
    if (t.closest('[data-mm-diag]')) { s.diag = !s.diag; say(`BetterMods diagnostics ${s.diag ? 'on' : 'off'} (next game launch)`); rerender(); return; }
    const chip = t.closest('[data-mm-chip]');
    if (chip) { s.chip = chip.dataset.mmChip; rerender(); return; }
    if (t.closest('[data-mm-apply]')) {
      if (s.viewed !== s.active) { s.active = s.viewed; say(`Apply Profile: ${viewedOf(s).name} is applied`); rerender(); }
      return;
    }
    const sel = t.closest('[data-mm-select]');
    if (sel && !t.closest('.mk-mm-sw, [data-uix="menu"], .uix-mods-version')) { s.selected = sel.dataset.mmSelect; rerender(); }
  });
  cardEl.addEventListener('keydown', (e) => {
    const sel = e.target.closest?.('[data-mm-select]');
    if (!sel || e.target !== sel) return;
    const rows = [...stage().querySelectorAll('[data-mm-select]')];
    const i = rows.indexOf(sel);
    const d = e.key === 'ArrowDown' ? 1 : e.key === 'ArrowUp' ? -1 : 0;
    if (d && rows[i + d]) {
      e.preventDefault();
      s.selected = rows[i + d].dataset.mmSelect;
      rerender();
      stage().querySelector(`[data-mm-select="${s.selected}"]`)?.focus();
    } else if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); s.selected = sel.dataset.mmSelect; rerender(); }
  });
  cardEl.addEventListener('change', (e) => {
    const t = e.target;
    const tog = t.closest?.('[data-mm-toggle]');
    if (tog) {
      const m = BY_ID[tog.dataset.mmToggle];
      const p = viewedOf(s);
      const on = !p.on.has(m.id);
      if (m.self) s.profiles.forEach((pr) => (on ? pr.on.add(m.id) : pr.on.delete(m.id)));
      else if (on) p.on.add(m.id); else p.on.delete(m.id);
      say(`${m.name} ${on ? 'on' : 'off'} in ${p.name}${m.core && !on ? ' (core mod: the game asks first)' : ''}`);
      rerender();
      return;
    }
    if (t.closest?.('[data-mm-master]')) {
      const list = shownMods(s, key === 'c' ? s.chip : 'all').filter(switchable);
      const all = list.every((m) => isOn(s, m));
      list.forEach((m) => (all ? viewedOf(s).on.delete(m.id) : viewedOf(s).on.add(m.id)));
      say(`${all ? 'off' : 'on'}: ${list.length} shown mods in ${viewedOf(s).name}`);
      rerender();
    }
  });
  cardEl.addEventListener('input', (e) => {
    if (!e.target.closest?.('[data-mm-filter]')) return;
    s.filter = e.target.value;
    rerender(true);
  });
  cardEl.addEventListener('contextmenu', (e) => {
    const tab = e.target.closest('[data-mm-tab]');
    if (!tab || tab.dataset.mmTab === '+') return;
    e.preventDefault();
    say(`rename / delete "${tab.textContent.trim()}" (BetterMods' rename panel)`);
  });
}

// ---------- layout-only styles ----------

export const css = `
.mk-mm .uix-mods-card > * { position: static; }
.mk-mm .uix-mods-card { margin: 0; box-sizing: border-box; }
.mk-mm .uix-mods-icon { flex: none; }
.mk-mm .uix-mods-card__switch .uix-switch { margin: 0; }
.mk-mm .mk-mm-flex { display: flex; align-items: center; gap: 8px; min-width: 0; }
.mk-mm .mk-mm-wrap { flex-wrap: wrap; }
.mk-mm .mk-mm-spacer { flex: 1 1 auto; }
.mk-mm .mk-mm-grow { flex: 1 1 auto; }
.mk-mm .mk-mm-filter { height: 28px; flex: none; }
.mk-mm .uix-mods-status.mk-mm-status { flex: none; margin: 0 2px 0 0; }
.mk-mm .mk-mm-master { margin: 0 2px 0 4px; flex: none; }
.mk-mm .mk-mm-grouplabel { flex: none; font-size: var(--uix-text-xs); color: var(--uix-color-text-muted); white-space: nowrap; }
.mk-mm .mk-mm-stack { display: flex; flex-direction: column; gap: 4px; padding: 4px; }
.mk-mm .mk-mm-text { display: flex; flex-direction: column; justify-content: center; gap: 3px; min-width: 0; }
.mk-mm .mk-mm-line { display: flex; align-items: center; gap: 6px; min-width: 0; white-space: nowrap; }
.mk-mm .mk-mm-sub { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; color: var(--uix-color-text-muted); }
.mk-mm .mk-mm-sub code { font-size: var(--uix-text-xs); }
/* mods.card.selected (UixModsScreenStyles.CardSelected): primary ring at selectedRingAlpha, selectedRingWidth 2 (border + inset 1). */
.mk-mm .uix-mods-card[data-selected] { border-color: color-mix(in srgb, var(--uix-color-primary) var(--mods-ring), transparent); box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--uix-color-primary) var(--mods-ring), transparent); }
.mk-mm .uix-mods-card[data-selected]:hover { border-color: var(--uix-color-primary); box-shadow: inset 0 0 0 1px var(--uix-color-primary); }
.mk-mm .uix-mods-card[data-mm-select] { cursor: pointer; }
.mk-mm .uix-mods-card[data-mm-select]:focus-visible { outline: 2px solid var(--uix-color-focus-ring); outline-offset: 1px; }

/* A: refined list rows */
.mk-mm-head.uix-mods-tabs { gap: 4px; }
.mk-mm-head > .uix-mods-heading, .mk-mm-head > .uix-btn, .mk-mm-head > .uix-mods-status { align-self: center; }
.mk-mm-head > .uix-mods-heading { margin-right: 10px; padding-left: 2px; }
.mk-mm-head > .uix-btn { margin-left: 4px; }
.mk-mm .mk-mm-arow { display: grid; grid-template-columns: 40px minmax(0, 1fr) auto 64px 36px; align-items: center; column-gap: 10px; height: 52px; padding: 0 4px 0 6px; }
.mk-mm .mk-mm-ver { display: flex; justify-content: flex-end; }
.mk-mm .mk-mm-reveal { display: flex; gap: 2px; opacity: 0; transition: opacity var(--uix-motion-fast) var(--uix-ease-standard); }
.mk-mm .mk-mm-arow:hover .mk-mm-reveal, .mk-mm .mk-mm-arow:focus-within .mk-mm-reveal { opacity: 1; }

/* B: master-detail */
.mk-mm .mk-mm-brow { display: flex; align-items: center; gap: 8px; height: 40px; padding: 0 0 0 6px; }
.mk-mm .mk-mm-brow .uix-mods-card__switch { width: 36px; display: grid; place-items: center; }
/* mods.detail (UixModsScreenStyles.Detail): well, background 35 %, border 60 %, radius md, text colour. */
.mk-mm .mk-mm-detail { display: flex; flex-direction: column; gap: 12px; padding: 14px 16px; overflow: auto; border-radius: var(--uix-radius-md);
  border: 1px solid color-mix(in srgb, var(--uix-color-border) 60%, transparent); background: color-mix(in srgb, var(--uix-color-background) 35%, transparent); color: var(--uix-color-text); }
.mk-mm .mk-mm-dhead { display: grid; grid-template-columns: 88px minmax(0, 1fr) auto; gap: 14px; align-items: start; }
.mk-mm .mk-mm-dname { font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); font-size: var(--uix-text-xl); line-height: 1.15; }
.mk-mm .mk-mm-dswitch { white-space: nowrap; }
.mk-mm .mk-mm-desc { margin: 0; line-height: 1.45; }
.mk-mm .mk-mm-rule { display: block; height: 1px; flex: none; background: color-mix(in srgb, var(--uix-color-border) 70%, transparent); }
.mk-mm .mk-mm-dsection { display: flex; flex-direction: column; gap: 6px; }

/* C: sidebar + list */
.mk-mm .mk-mm-side { display: flex; flex-direction: column; gap: 6px; padding-right: 12px; border-right: 1px solid color-mix(in srgb, var(--uix-color-border) 70%, transparent); }
.mk-mm .mk-mm-vtabs { display: flex; flex-direction: column; gap: 2px; }
.mk-mm .mk-mm-vtabs .uix-tab--vertical { width: 100%; font-size: var(--uix-text-sm); padding-right: 26px; }
.mk-mm .mk-mm-vtabs .uix-mods-tab__applied { top: 50%; right: 10px; translate: 0 -50%; }
.mk-mm .mk-mm-left { justify-content: flex-start; }
.mk-mm .mk-mm-side .mk-mm-flex > .uix-btn { flex: 1 1 0; }
.mk-mm .mk-mm-n { color: var(--uix-color-text-muted); font-variant-numeric: tabular-nums; }
.mk-mm .mk-mm-menu { display: flex; min-width: 28px; justify-content: center; }
.mk-mm .mk-mm-statusbar { display: flex; align-items: center; gap: 4px; padding-top: 2px; border-top: 1px solid color-mix(in srgb, var(--uix-color-border) 70%, transparent); }
.mk-mm .mk-mm-statustext { font-size: var(--uix-text-xs); color: var(--uix-color-text-muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; min-width: 0; }
`;

// ---------- specs ----------

const VANILLA = 'GuiScreenMods + BetterMods (Installed mods)';

export default [
  {
    id: 'mm-a', title: 'A: Refined list', vanilla: VANILLA, assembly: 'BetterMods', priority: 'P3', difficulty: 'S',
    controls: ['UixThemedDialogTitleBar', 'mods.profiletab / .viewed / .applied', 'mods.updatestatus', 'UixButton (button.primary / outline / ghost icon)',
      'UixSearchInput (input)', 'UixCheckbox (checkbox / checkbox.checked, indeterminate)', 'UixLabel (label)', 'UixPanel inset + UixScrollbar', 'mods.card / mods.card.off',
      'mods.card.icon', 'UixBadge (badge.secondary / badge.success)', 'mods.card.version + UixMenuButton (dropdown.menu)', 'UixSwitch (switch / switch.checked)', 'UixTooltip', 'mods.empty'],
    gaps: ['hover-reveal row actions'],
    note: 'Same single column as the restyle, tightened: the heading shares one strip with the profile tabs (the tab underline runs under the whole row) and the update group; Find New Mods becomes an icon button with a tooltip. '
      + 'Rows are 52 px instead of the card\'s 88 px icon + three lines: 40 px icon, name + type badge (+ update badge) over one "Author - description" line, then the row actions as ghost icon buttons (Add Shortcut / Open mod page / Settings), the version (picker for multi-version mods, plain label otherwise) and the switch in fixed right-aligned columns. Off rows dim like mods.card.off. '
      + 'Footer split into the profile group (Export / Import / Apply Profile) on the left and the app group (Open Mods Folder / Reload Mods) on the right. '
      + 'Gap: the action icons appear only while the row is hovered or has keyboard focus; neither UixList nor the mods.card row has a hover-revealed action group (the icon buttons themselves exist). Without it the icons would simply stay visible. '
      + 'Try: switches, tabs (+ copies, right-click = rename), Sort, the bulk checkbox, the filter, a version picker.',
    render: variantA,
    mount: (el, report) => wire('a', el, report),
  },
  {
    id: 'mm-b', title: 'B: Master-detail', vanilla: VANILLA, assembly: 'BetterMods', priority: 'P3', difficulty: 'M',
    controls: ['UixThemedDialogTitleBar', 'mods.profiletab / .viewed / .applied', 'mods.updatestatus', 'UixButton (button.primary / outline)', 'UixSearchInput (input)',
      'UixCheckbox', 'UixLabel (label)', 'UixPanel inset + UixScrollbar', 'mods.card / mods.card.off / mods.card.selected', 'mods.card.icon', 'mods.detail',
      'UixBadge (badge.secondary / outline / info / success)', 'mods.card.version + UixMenuButton', 'mods.cardbutton', 'UixSwitch', 'status.ok / status.error', 'mods.empty'],
    gaps: ['compact row + detail geometry (layout only)'],
    note: 'Left: a 300 px searchable list of compact 40 px rows (icon, name, update badge, switch) with Sort, the count and the bulk checkbox above it; click or Up / Down selects (mods.card.selected ring). '
      + 'Right: the selected mod in a mods.detail well: 88 px icon, name, type / side / core badges, author and mod id, its switch for the viewed profile, the version picker with the update line and Update to, the full description, the actions (Settings / Open mod page / Add Shortcut) and a dependencies placeholder (status.ok / status.error rows). Profile tabs run across the top, the footer is the restyle\'s. '
      + 'Every look exists: mods.card.selected and mods.detail are still registered in UixModsScreenStyles from the detail pane removed on 2026-12-05 (user request). What is new is only geometry: UixModCardLayout / UixModsScreenLayout have no compact-row or split-pane layout (a new *Layout, not a new look). '
      + 'BetterMods shows no per-mod selection today; this variant adds one, and the description is no longer only in the hover tooltip.',
    render: variantB,
    mount: (el, report) => wire('b', el, report),
  },
  {
    id: 'mm-c', title: 'C: Profiles sidebar + mod list', vanilla: VANILLA, assembly: 'BetterMods', priority: 'P3', difficulty: 'L',
    controls: ['UixThemedDialogTitleBar', 'nav.item / nav.item.selected (vertical list)', 'mods.profiletab.applied', 'mods.note', 'statusbar', 'mods.updatestatus', 'UixButton (button.primary / outline / ghost)',
      'UixSearchInput (input)', 'UixCheckbox', 'UixChip (chip / chip.selected)', 'UixLabel (label)', 'UixPanel inset + UixScrollbar', 'mods.card / mods.card.off', 'mods.card.icon',
      'UixBadge', 'mods.card.version + UixMenuButton', 'UixMenuButton (overflow, dropdown.menu)', 'UixSwitch', 'UixTooltip', 'mods.empty'],
    gaps: [],
    note: 'APPROVED (2026-12-06, user) and built in C# as the mod manager layout of the BetterMods Mods screen (UixModManagerLayout / UixModRowLayout, key RestyleBetterModsScreen; a window too small for it keeps the paint-only restyle). Browse mods online is renamed Find New Mods. '
      + 'Left sidebar: the profiles as a vertical list (nav.item / nav.item.selected, applied dot on the applied one), New profile, then the viewed-profile hint (mods.note), Apply Profile, Export profile and Import profile. '
      + 'Main area: filter, Sort, count + bulk checkbox; single-select filter chips (All / Enabled / Disabled / Updates / Code / Content with counts; UixChip, chip.selected); a single-column list of mod rows with the row look of A (40 px icon, name + type / Core / update badges over the author - description line, an always-visible overflow menu with Settings / Open mod page / Add Shortcut, the version picker or label, the switch; off rows dim). '
      + 'Footer becomes a status bar: "6 of 11 mods on · 1 update available · Profile 1 applied" with Open Mods Folder / Reload Mods as ghost buttons. '
      + 'Closed gaps: the vertical list items have registered classes (nav.item, nav.item.selected; vertical UixTabs / UixNavList draw through them too), the strip is the generic statusbar class, and UixChip.Exclusive makes a chip group single-select. '
      + 'In game the row menu also holds a mod\'s Update to / Fix dependencies actions (BetterMods\' card buttons); bare BetterMods labels (x available, Updating...) become badges.',
    render: variantC,
    mount: (el, report) => wire('c', el, report),
  },
];
