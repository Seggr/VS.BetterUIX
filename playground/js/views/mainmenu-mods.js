// Main-menu Mods window mock (BetterUIX restyle of vanilla GuiScreenMods with every BetterMods addition kept). SHOWCASE
// PHASE: playground only. Geometry and list logic come from js/mainmenu-mods-consts.js; the menu backdrop (ornate buttons,
// bottom bar) is context only and belongs to the main-menu mock in views/interfaces.js.

import { btn, esc, icon, section } from './_html.js';
import { applyOrnateCapShift, loadOrnatePalettes, ornateBtn, ornateShadowVars } from '../ornate.js';
import * as I from '../interfaces.js';
import {
  MODS_CARD, MODS_MOCK, MODS_STYLE, MODS_TEXT, MODS_WINDOW, SORT_LABELS, SORT_MODES, compareVersions, filterMods, fitCardButtons,
  headerStatus, masterState, modCardLayout, modCardMinRowHeight, modsCountText, modsWindowLayout, modsWindowRect, sortMods,
} from '../mainmenu-mods-consts.js';
import { safeScale } from '../pixel.js';

// Own stylesheet (kept out of the shared controls.css / index.html while in showcase phase).
const CSS_HREF = new URL('../../css/mainmenu-mods.css', import.meta.url).href;
if (typeof document !== 'undefined' && !document.querySelector('link[data-mods-css]')) {
  const link = document.createElement('link');
  link.rel = 'stylesheet';
  link.href = CSS_HREF;
  link.dataset.modsCss = '';
  document.head.append(link);
}

const GAME = '1.22.7';
const MENU_BUTTONS = [['Worlds', 'worlds'], ['Settings', 'settings'], ['Mods', 'mods'], ['Quit', 'quit']];
const MENU_BUTTON_H = 44;
const LOGO_ASPECT = 2322 / 1187;
const FIT_WIDTH = 1180;

// ---------- sample data (stand-in authors; versions and states invented for the mock) ----------

/**
 * One installed mod as BetterMods groups it (one card per mod id). versions = installed versions, newest first; loaded = the
 * version the game loaded this session (null: not loaded); db = what the update check found (latest = newest release for the
 * running game not yet installed, older = only a release for an older game, retracted = reason, releases = every DB version).
 */
const MODS = [
  { id: 'bettermods', name: 'BetterMods', type: 'Code', side: 'Client', icon: 'layers', hue: 205, self: true, early: 'hook',
    authors: ['Sam Example'], desc: 'Mod profiles, versions, updates and the mod DB inside the Mods screen.',
    versions: ['1.2.7'], loaded: '1.2.7', db: { releases: ['1.2.7', '1.2.6', '1.2.5', '1.2.4', '1.2.3'] } },
  { id: 'betteruix', name: 'BetterUIX', type: 'Code', side: 'Client', icon: 'palette', hue: 28, early: 'undo', configs: true,
    authors: ['Tobias Sample'], desc: 'Themed controls library and the BetterUIX replacement of the vanilla windows.',
    versions: ['0.9.0'], loaded: '0.9.0', deps: [{ id: 'bettermods', need: '1.2.0', state: 'ok' }] },
  { id: 'carrycapacity', name: 'Carry Capacity', type: 'Code', side: 'Universal', icon: 'grip', hue: 95, configs: true,
    authors: ['Ada Example', 'Ben Placeholder'], contributors: ['Cy Stand-in'],
    desc: 'Pick up chests, baskets and barrels with their contents and carry them on your back.',
    versions: ['1.10.0', '1.9.2'], loaded: '1.9.2', db: { releases: ['1.10.0', '1.9.2', '1.9.1', '1.9.0', '1.8.3', '1.8.2'], hints: { '1.8.3': '1.21' } } },
  { id: 'configlib', name: 'Config lib', type: 'Code', side: 'Universal', icon: 'sliders', hue: 170, configs: true,
    authors: ['Dee Mock'], desc: 'Library for mod configs with an in-game editor and server sync.',
    versions: ['1.5.1'], loaded: '1.5.1', db: { latest: '1.6.0', releases: ['1.6.0', '1.5.1', '1.5.0', '1.4.2'] } },
  { id: 'expandedfoods', name: 'Expanded Foods', type: 'Code', side: 'Universal', icon: 'apple', hue: 0,
    authors: ['Eve Fixture'], desc: 'Over a hundred new foods, drinks and preserves with new cooking steps and equipment.',
    versions: ['1.7.4'], loaded: '1.7.4', deps: [{ id: 'aculinaryartillery', need: '1.2.5', state: 'old', have: '1.2.3' }, { id: 'game', need: '1.22.0', state: 'ok' }],
    db: { releases: ['1.7.4', '1.7.3'] } },
  { id: 'aculinaryartillery', name: 'A Culinary Artillery', type: 'Code', side: 'Universal', icon: 'flame', hue: 15,
    authors: ['Fay Sample'], desc: 'Cooking framework: new mixing, simmering and juicing recipes for other mods.',
    versions: ['1.2.3'], loaded: '1.2.3', db: { older: { version: '1.2.5', game: '1.22.6' }, releases: ['1.2.5', '1.2.3'], hints: { '1.2.5': '1.22.6' } } },
  { id: 'betterruins', name: 'Better Ruins', type: 'Content', side: 'Universal', icon: 'home', hue: 40,
    authors: ['Gil Draft'], desc: 'Eighty new ruins, vaults and abandoned camps worth exploring.',
    versions: ['0.4.9'], loaded: null, db: { releases: ['0.4.9', '0.4.8'] } },
  { id: 'pixelicons', name: 'Pixel Icons', type: 'Theme', side: 'Client', icon: 'star', hue: 280, gameMismatch: '1.21.0',
    authors: ['Hal Outline'], desc: 'Replaces item and block icons with hand-drawn pixel art.', versions: ['2.0.0'], loaded: '2.0.0' },
  { id: 'statushud', name: 'Status HUD Continued', type: 'Code', side: 'Client', icon: 'clock', hue: 220, configs: true,
    authors: ['Ivy Template'], desc: 'Configurable HUD elements: time, weather, temperature, room and more.',
    versions: ['3.4.0'], loaded: '3.4.0', db: { latest: '3.4.1', retracted: 'Crashes with the 1.22.7 HUD changes; use 3.4.1.', releases: ['3.4.1', '3.4.0', '3.3.2'] } },
  { id: 'serverutilities', name: 'Server Utilities', type: 'Code', side: 'Server', icon: 'settings', hue: 120,
    authors: ['Jo Specimen'], desc: 'Homes, back, spawn and random teleport commands for servers.', versions: ['2.1.0'], loaded: '2.1.0' },
  { id: 'prospecttogether', name: 'prospecttogether_2.0.1.zip', file: true, type: 'Code', side: 'Universal', icon: 'gem', hue: 0,
    error: 'Unable to load mod. Requires dependency vsimgui v1.1.6', versions: ['2.0.1'], loaded: null },
  { id: 'instantsmelt', name: 'Instant Smelt', type: 'Code', side: 'Universal', icon: 'flame', hue: 0,
    blocked: 'Blocked by the mod DB: corrupts savegames.', versions: ['0.3.0'], loaded: null },
  { id: 'game', name: 'Essentials', type: 'Content', side: 'Universal', icon: 'pickaxe', hue: 30, core: true,
    authors: ['Anego Studios'], desc: 'The base game content: blocks, items, entities and world generation.', versions: [GAME], loaded: GAME },
  { id: 'survival', name: 'Survival Mode', type: 'Content', side: 'Universal', icon: 'sword', hue: 0, core: true,
    authors: ['Anego Studios'], desc: 'Survival game mode content and mechanics.', versions: [GAME], loaded: GAME },
  { id: 'creative', name: 'Creative Mode', type: 'Code', side: 'Universal', icon: 'hammer', hue: 50, core: true,
    authors: ['Anego Studios'], desc: 'Creative game mode: the creative inventory and building tools.', versions: [GAME], loaded: GAME },
];
const BY_ID = Object.fromEntries(MODS.map((m) => [m.id, m]));
const ALL = MODS.map((m) => m.id);

const PRESETS = [
  { key: 'list', label: 'List' },
  { key: 'disabled', label: 'Disabled mod' },
  { key: 'restart', label: 'Restart needed' },
  { key: 'profile', label: 'Other profile' },
  { key: 'empty', label: 'Empty search' },
  { key: 'narrow', label: 'Narrow window' },
];

function initialState(preset) {
  const off = (ids) => new Set(ALL.filter((id) => !ids.includes(id)));
  const profiles = [
    { id: 'p1', name: 'Profile 1', on: off(['betterruins', 'serverutilities', 'instantsmelt']), ver: {} },
    { id: 'p2', name: 'Modded survival', on: off(['instantsmelt', 'pixelicons']), ver: {} },
    { id: 'p3', name: 'Creative build', on: new Set(['bettermods', 'betteruix', 'pixelicons', 'configlib', 'game', 'survival', 'creative']), ver: {} },
  ];
  // No card selection: BetterMods has none, and the detail pane that used it was removed (user request 2026-12-05).
  // diag: BetterMods' Diagnostics.Enabled (its diagnostics on/off icon toggle on its own card).
  const s = { preset, screen: { w: 1280, h: 720 }, profiles, active: 'p1', viewed: 'p1', filter: '', sort: 'name', menu: null, diag: true };
  if (preset === 'disabled') s.filter = 'ruins';
  if (preset === 'restart') { profiles[0].ver.carrycapacity = '1.10.0'; s.menu = 'carrycapacity'; }
  if (preset === 'profile') s.viewed = 'p2';
  if (preset === 'empty') s.filter = 'zzz';
  if (preset === 'narrow') s.screen = { w: 1024, h: 640 };
  return s;
}

let state = initialState('list');
let lastTheme = null;

// ---------- derived state ----------

const viewed = () => state.profiles.find((p) => p.id === state.viewed);
const version = (m) => viewed().ver[m.id] ?? (m.loaded && m.versions.includes(m.loaded) ? m.loaded : m.versions[0]);
const isOn = (m) => !m.blocked && viewed().on.has(m.id);
const hasPicker = (m) => !m.file && (m.versions.length > 1 || (m.db?.releases?.length ?? 0) > 1);
/** BetterMods offers a release only when it is not installed. */
const exactUpdate = (m) => (m.db?.latest && !m.versions.includes(m.db.latest) && compareVersions(m.db.latest, version(m)) > 0 ? m.db.latest : null);
const olderUpdate = (m) => (m.db?.older && !m.versions.includes(m.db.older.version) ? m.db.older : null);
const hasUpdate = (m) => !!(exactUpdate(m) || olderUpdate(m));
const depProblems = (m) => (isOn(m) ? (m.deps ?? []).filter((d) => d.state !== 'ok') : []);
/** Bulk toggle / filter "switchable": never BetterMods itself, core mods or blocked mods. */
const switchable = (m) => !m.self && !m.core && !m.blocked;
/** LoadedModVersions: a loaded code mod the viewed profile points at another version needs a restart. */
const restartVersion = (m) => m.type === 'Code' && m.loaded && isOn(m) && version(m) !== m.loaded;
/** An early-loaded mod switched off needs a restart unless it can undo its startup code (earlyUnload). */
const restartOff = (m) => m.early === 'early' && !!m.loaded && !isOn(m);

function banners() {
  const list = [];
  const changed = MODS.filter(restartVersion);
  if (changed.length) {
    list.push({ tone: 'warning', title: MODS_TEXT.restartVersion,
      body: changed.length === 1 ? `Restart the game to use the new version of ${changed[0].id}.` : `Restart the game to use the new versions of ${changed.length} mods.` });
  }
  const off = MODS.filter(restartOff);
  if (off.length) list.push({ tone: 'warning', title: MODS_TEXT.restartTurnedOff, body: `Restart the game to finish switching off ${off[0].id} (it was loaded at startup).` });
  return list;
}

/** ModCardContent.Apply on the main menu: the card's buttons in BetterMods' order and priorities. */
function cardButtons(m) {
  const b = [];
  if (m.file || m.blocked) return b;
  // BetterMods 1.2.15+: the diagnostics on/off toggle, an icon button (ModCardButton.Icon Diagnostics / DiagnosticsOff), leftmost.
  if (m.self) b.push({ label: 'Diagnostics on/off', priority: 'normal', style: 'button', icon: state.diag ? 'on' : 'off', tooltip: diagTooltip() });
  if (m.self) b.push({ label: 'Add Shortcut', priority: 'normal', style: 'disabled', why: 'Desktop shortcut already exists: Vintage Story (BetterMods)' });
  if (m.configs) b.push({ label: 'Settings', priority: 'normal', style: 'button' });
  if (depProblems(m).length) b.push({ label: 'Fix dependencies', priority: 'normal', style: 'warning' });
  if (m.db) b.push({ label: 'Open mod page', priority: 'optional', style: 'button' });
  const older = olderUpdate(m);
  if (exactUpdate(m)) b.push({ label: `Update to ${exactUpdate(m)}`, priority: 'essential', style: 'button' });
  else if (older) b.push({ label: `Update to ${older.version} (${older.game})`, priority: 'essential', style: 'warning' });
  return b;
}

/** Badges: type and side (every mod with modinfo), then the flags. */
function flagBadges(m) {
  const f = [];
  if (m.core) f.push(['info', 'Core', 'A core mod: switching it off asks first']);
  if (m.self) f.push(['info', 'All profiles', 'Every profile shares BetterMods\' version and on/off switch']);
  if (m.early) f.push(['secondary', 'Early load', m.early === 'hook' ? 'Loaded at startup through the BetterMods hook' : 'Loaded at startup; switching it off is undone without a restart']);
  if (restartVersion(m)) f.push(['warning', 'Restart needed', `Loaded ${m.loaded} this session`]);
  if (m.gameMismatch) f.push(['warning', `Made for ${m.gameMismatch.replace(/\.0$/, '')}`, `Mod made for game ${m.gameMismatch}, running ${GAME}`]);
  if (m.blocked) f.push(['danger', 'Blocked', m.blocked]);
  if (m.error) f.push(['danger', 'Load error', m.error]);
  return f;
}

// ---------- building blocks ----------

const px = (r) => I.at(r);
const measureCtx = document.createElement('canvas').getContext('2d');
const measureButton = (label) => { measureCtx.font = '600 12px sans-serif'; return Math.ceil(measureCtx.measureText(label).width); };

const badge = (variant, label, title = '') => `<span class="uix-badge uix-badge--${variant} uix-mods-badge" data-uix-style="badge.${variant}"${title ? ` title="${esc(title)}"` : ''}>${esc(label)}</span>`;

function typeBadges(m) {
  if (m.file) return '';
  return badge('secondary', m.type, `${m.type} mod`) + badge('outline', m.side, m.side === 'Universal' ? 'Client and server' : `${m.side} side only`);
}

/** BetterMods' DiagnosticsToggleRules.Tooltip (this launch is recording when the setting was on at launch). */
const diagTooltip = () => (state.diag
  ? 'Diagnostics: on - recording this launch. Click to disable: recording stops from the next game launch. Recorded data is kept.'
  : 'Diagnostics: off - this launch keeps recording until the game is closed, then it stops. Click to enable again.');

/**
 * An icon card button (UixModCardIconButtons; mods.cardbutton.icon / .off): the framed card button look (also at rest) with the 14 activity glyph, "off" with
 * the mods.cardbutton.icon.slash slash; its hover text in the BetterUIX tooltip (BetterMods' card tooltip steps aside over it).
 */
export function iconCardButton(b, attrs = '') {
  const off = b.icon === 'off';
  return `<button type="button" class="uix-mods-iconbtn" data-uix-style="${off ? 'mods.cardbutton.icon.off' : 'mods.cardbutton.icon'}" data-off="${off}" `
    + `aria-label="${esc(b.label)}" aria-pressed="${!off}" data-tooltip="${esc(b.tooltip ?? b.label)}" ${attrs}>${icon('activity', { size: 14 })}`
    + (off ? '<span class="uix-mods-iconbtn__slash" data-uix-style="mods.cardbutton.icon.slash" aria-hidden="true"></span>' : '')
    + '</button>';
}

function cardButton(b, m) {
  if (b.icon) return iconCardButton(b, `data-mods-diag="${m.id}" style="width:${MODS_MOCK.buttonHeight}px;height:${MODS_MOCK.buttonHeight}px"`);
  const cls = b.style === 'warning' ? 'mods.cardbutton.warning' : b.style === 'disabled' ? 'mods.cardbutton.disabled' : 'mods.cardbutton';
  return `<button type="button" class="uix-mods-cardbtn" data-uix-style="${cls}" data-style="${b.style}"${b.style === 'disabled' ? ` aria-disabled="true" title="${esc(b.why ?? '')}"` : ''} `
    + `data-mods-action="${esc(b.label)}" data-mod="${m.id}">${esc(b.label)}</button>`;
}

function versionSlot(m, where) {
  const v = m.file ? '' : `v${version(m)}`;
  const note = m.db?.retracted && version(m) === m.loaded ? '<span class="uix-mods-vnote">(Retracted)</span>' : '';
  const marker = hasUpdate(m) ? `<span class="uix-mods-umark" title="${exactUpdate(m) ? 'Update available' : 'Release for an older game version available'}">${icon('alert-triangle', { size: 14 })}</span>` : '';
  if (!v) return '';
  if (!hasPicker(m)) return `${marker}<span class="uix-mods-version">${v}</span>${note}`;
  return `${marker}<button type="button" class="uix-mods-version is-picker" data-uix-style="mods.card.version" data-mods-version="${m.id}" data-where="${where}" aria-haspopup="listbox" aria-expanded="${state.menu === m.id}">${v}${icon('chevron-down', { size: 12 })}</button>${note}`;
}

function modIcon(m, size) {
  return `<span class="uix-mods-icon" data-uix-style="mods.card.icon" style="--_hue:${m.hue}">${icon(m.icon, { size })}</span>`;
}

function card(m, width) {
  const L = modCardLayout(width);
  const on = isOn(m);
  const style = m.error || m.blocked ? 'mods.card.error' : !on ? 'mods.card.off' : 'mods.card';
  const buttons = fitCardButtons(cardButtons(m), L.buttonRow.w * 0.62, measureButton).map((b) => cardButton(b, m)).join('');
  const flags = flagBadges(m).filter(([v]) => v !== 'danger').map(([v, label, t]) => badge(v, label, t)).join('');
  const middle = m.error || m.blocked
    ? `<span class="uix-mods-card__error">${esc(m.error ?? m.blocked)}</span>`
    : `<span class="uix-mods-card__by">${esc((m.authors ?? []).join(', '))}</span> ${esc(m.desc ?? '')}`;
  const sw = `<input type="checkbox" role="switch" class="uix-switch" data-uix-style="${on ? 'switch.checked' : 'switch'}" aria-label="${esc(m.name)} on in ${esc(viewed().name)}"${on ? ' checked' : ''}${m.blocked ? ' disabled' : ''} data-mods-toggle="${m.id}">`;
  return `<div class="uix-mods-card" data-uix-style="${style}" data-state="${m.error || m.blocked ? 'error' : on ? 'on' : 'off'}" `
    + `data-mods-card="${m.id}" role="listitem" style="height:${L.height}px">`
    + `<div class="uix-mods-card__icon" style="${px(L.icon)}">${modIcon(m, 40)}</div>`
    + `<div class="uix-mods-card__top" style="${px(L.topLine)}"><b class="uix-mods-card__title">${esc(m.name)}</b>${typeBadges(m)}<span class="uix-mods-card__spacer"></span>${versionSlot(m, 'card')}</div>`
    + `<div class="uix-mods-card__mid" style="${px(L.middle)}">${middle}</div>`
    + `<div class="uix-mods-card__bottom" style="${px(L.buttonRow)}"><span class="uix-mods-card__flags">${flags}</span><span class="uix-mods-card__buttons">${buttons}</span></div>`
    // UixModCardLayout.Switch: MODS_CARD.switchScale (75 %) of the 36 px base square, right-aligned in the on/off column.
    + `<div class="uix-mods-card__switch" style="${px(L.switchSquare)}">${sw}</div>`
    // Off: the mods.card.dim veil over the content half (UixModCardLayout.DimRect: inset MODS_CARD.dimInset, right edge at
    // clickSplit), like ModsCardPatch draws it; the switch column stays full strength.
    + (style === 'mods.card.off'
      ? `<span class="uix-mods-card__dim" data-uix-style="mods.card.dim" aria-hidden="true" style="left:${MODS_CARD.dimInset}px;top:${MODS_CARD.dimInset}px;width:${Math.max(0, L.clickSplit - MODS_CARD.dimInset)}px;bottom:${MODS_CARD.dimInset}px"></span>`
      : '')
    + '</div>';
}

function depLine(d) {
  const dep = BY_ID[d.id];
  const name = dep ? `${dep.name} (${d.id})` : d.id;
  if (d.state === 'ok') return `<li class="uix-mods-dep" data-uix-style="status.ok">${icon('check-circle', { size: 14 })}<span>${esc(name)} ${esc(d.need)} or newer</span></li>`;
  const why = d.state === 'old' ? `${d.have} is too old` : d.state === 'missing' ? 'not installed' : 'switched off';
  return `<li class="uix-mods-dep is-problem" data-uix-style="status.error">${icon('alert-triangle', { size: 14 })}<span>${esc(name)} ${esc(d.need)} or newer: ${esc(why)}</span></li>`;
}

/** Stand-in for BetterMods' card hover tooltip (BetterMods draws it; BetterUIX does not touch it since 2026-12-05). */
function tooltipBody(m) {
  const updates = [];
  if (exactUpdate(m)) updates.push(`<p class="uix-mods-note" data-tone="success">Update available: ${exactUpdate(m)} (Update all, above)</p>`);
  if (olderUpdate(m)) updates.push(`<p class="uix-mods-note" data-tone="warning">Release for game ${olderUpdate(m).game} available: ${olderUpdate(m).version} (untested here, not part of Update all)</p>`);
  if (m.db?.retracted) updates.push(`<p class="uix-mods-note" data-tone="warning">The installed release was retracted on the mod DB: ${esc(m.db.retracted)}</p>`);
  if (m.db && !hasUpdate(m)) updates.push(`<p class="uix-mods-note">No newer release for ${GAME}.</p>`);
  const flags = flagBadges(m).map(([v, label, t]) => badge(v, label, t)).join('');
  const head = `<div class="uix-mods-tip__head">${modIcon(m, 30)}<div><b class="uix-mods-tip__name">${esc(m.name)}</b>`
    + `<span class="uix-mods-tip__id">${m.file ? 'no modinfo' : esc(m.id)}</span></div></div>`;
  return head + `<div class="uix-mods-tip__badges">${typeBadges(m)}${flags}</div>`
    + (m.error || m.blocked ? `<p class="uix-mods-note" data-tone="danger">${esc(m.error ?? m.blocked)}</p>` : `<p class="uix-mods-tip__desc">${esc(m.desc ?? '')}</p>`)
    + (m.deps?.length ? `<ul class="uix-mods-deps">${m.deps.map(depLine).join('')}</ul>` : '') + updates.join('');
}

/** BetterMods' version drop-down (GuiElementVersionMenu): installed versions white, DB-only greyed with a download mark. */
function versionMenu(m) {
  const current = version(m);
  const rels = [...new Set([...(m.db?.releases ?? []), ...m.versions])].sort((a, b) => compareVersions(b, a));
  const shown = rels.slice(0, 6);
  const rows = shown.map((v) => {
    const installed = m.versions.includes(v);
    const hint = m.db?.hints?.[v] ? `(${m.db.hints[v]})` : v === m.loaded ? 'loaded' : '';
    return `<div class="uix-menu__item uix-mods-vrow${installed ? '' : ' is-remote'}" role="menuitemradio" aria-checked="${v === current}" data-uix-style="${installed ? 'dropdown.option' : 'mods.version.remote'}" data-mods-pick="${v}" data-mod="${m.id}">`
      + `${v === current ? icon('check', { size: 14 }) : installed ? '<span class="uix-mods-vrow__pad"></span>' : icon('download', { size: 14 })}<span>${v}</span>`
      + `${hint ? `<span class="uix-menu__shortcut">${esc(hint)}</span>` : ''}</div>`;
  }).join('');
  const more = rels.length > shown.length ? `<div class="uix-menu__item uix-mods-vrow is-remote" data-mods-pick="all" data-mod="${m.id}"><span class="uix-mods-vrow__pad"></span><span>Show all ${rels.length} versions</span></div>` : '';
  return `<div class="uix-menu uix-menu--static uix-mods-vmenu" role="listbox" data-uix-style="dropdown.menu" data-mods-menu="${m.id}">${rows}${more}</div>`;
}

/** MODS_STYLE as CSS custom properties (the UixModsScreenStyles defaults the CSS mixes with the theme). */
const styleVars = () => `--mods-off:${MODS_STYLE.offContentAlpha};--mods-err-mix:${MODS_STYLE.errorFillMix * 100}%;--mods-ring:${MODS_STYLE.selectedRingAlpha * 100}%;`
  + `--mods-hover:${MODS_STYLE.hoverFillAlpha * 100}%;--mods-icon-bg:${MODS_MOCK.iconBackground};--mods-remote:${MODS_STYLE.remoteVersionAlpha}`;

function modsWindow(win) {
  const bs = banners();
  const L = modsWindowLayout(win.w, win.h, { padding: I.DIALOG_SHELL.padding, contentTop: I.DIALOG_SHELL.contentTop, banners: bs.length });
  const p = viewed();
  const shown = sortMods(filterMods(MODS, state.filter), state.sort, isOn, hasUpdate);
  const filtering = state.filter.trim().length > 0;
  const onCount = MODS.filter(isOn).length;
  const exact = MODS.filter((m) => exactUpdate(m)).length;
  const older = MODS.filter((m) => !exactUpdate(m) && olderUpdate(m)).length;
  const status = headerStatus(exact, older, GAME);
  const close = I.closeIconRect(win.w);
  const title = `<div class="uix-iface-titlebar" style="width:${win.w}px;height:${I.DIALOG_SHELL.titleBarHeight}px">`
    + `<span class="uix-iface-titlebar__title" style="left:${I.TITLE_BAR.titlePaddingLeft}px;height:${I.DIALOG_SHELL.titleBarHeight - 1}px;line-height:${I.DIALOG_SHELL.titleBarHeight - 1}px">Mods</span>`
    + `<button type="button" class="uix-iface-titlebar__close" data-uix-style="button.close" style="${px(I.closeButtonRect(close))}" aria-label="Close (Escape)" title="Close (Escape): back to the home screen" data-mods-close>${icon('x', { size: 14 })}</button></div>`;
  const header = `<div class="uix-mods-header" style="${px(L.header)}"><b class="uix-mods-heading">${MODS_TEXT.heading}</b>`
    + `<span class="uix-mods-status" data-tone="${status.tone}" data-uix-style="mods.updatestatus" title="${esc(status.text)}">${esc(status.text)}</span>`
    + btn(status.button, { variant: status.button === 'Update all' ? 'primary' : 'outline', size: 'sm', attrs: `data-uix-style="${status.button === 'Update all' ? 'button.primary' : 'button.outline'}" data-mods-action="${status.button}"` })
    + btn('Other configs', { variant: 'outline', size: 'sm', iconName: 'file', attrs: 'data-uix-style="button.outline" data-mods-action="Other configs"' })
    + btn('Browse mods online', { variant: 'outline', size: 'sm', iconName: 'external-link', attrs: 'data-uix-style="button.outline" data-mods-action="Browse mods online"' })
    + '</div>';
  const tabs = `<div class="uix-mods-tabs" role="tablist" style="${px(L.tabs)}">`
    + state.profiles.map((pr) => {
      const on = pr.id === state.viewed;
      const applied = pr.id === state.active ? `<span class="uix-mods-tab__applied" data-uix-style="mods.profiletab.applied" title="Active profile: the one the game loads"></span>` : '';
      return `<button type="button" class="uix-mods-tab" role="tab" aria-selected="${on}" data-uix-style="${on ? 'mods.profiletab.viewed' : 'mods.profiletab'}" data-mods-tab="${pr.id}" title="Left-click: view and edit · right-click: rename / delete">${applied}${esc(pr.name)}</button>`;
    }).join('')
    + `<button type="button" class="uix-mods-tab uix-mods-tab--add" data-uix-style="mods.profiletab" data-mods-tab="+" title="New profile: a copy of the one you are viewing">${icon('plus', { size: 14 })}</button>`
    + `<span class="uix-mods-tabs__hint">${p.id === state.active ? 'Viewing the active profile: changes apply at once' : 'Viewing <b>' + esc(p.name) + '</b>: changes apply on Apply Profile'}</span></div>`;
  const bannerHtml = bs.map((b, i) => `<div class="uix-alert uix-mods-banner" data-tone="${b.tone}" data-uix-style="alert.${b.tone}" role="status" style="${px(L.banners[i])}">`
    + `${icon('alert-triangle')}<p class="uix-alert__title">${esc(b.title)}</p><p class="uix-alert__body">${esc(b.body)}</p></div>`).join('');
  const master = masterState(shown, switchable, isOn);
  const toolbar = `<div class="uix-mods-toolbar" style="${px(L.toolbar)}">`
    + `<div class="uix-input-group uix-mods-filter" style="width:${MODS_MOCK.filterWidth}px">${icon('search')}<input type="search" class="uix-mods-filter__input" data-uix-style="input" placeholder="${MODS_TEXT.filterPlaceholder}" aria-label="Filter mods" value="${esc(state.filter)}" data-mods-filter></div>`
    + btn(SORT_LABELS[state.sort], { variant: 'outline', size: 'sm', iconRight: 'chevrons-up-down', cls: 'uix-mods-sort', attrs: `style="width:${MODS_MOCK.sortWidth}px" data-uix-style="button.outline" data-mods-sort title="Cycles Name, Enabled first, Updates first (not saved)"` })
    + `<span class="uix-mods-count" data-uix-style="label">${esc(modsCountText(onCount, MODS.length, shown.length, filtering))}</span></div>`
    + `<span class="uix-mods-master" style="left:${L.masterX + (MODS_CARD.switchColumn - 18) / 2}px;top:${L.toolbar.y + (L.toolbar.h - 18) / 2}px" title="Switch every shown mod (never BetterMods, core or blocked mods)">`
    + `<input type="checkbox" class="uix-checkbox" data-uix-style="${master === 'none' ? 'checkbox' : master === 'some' ? 'mods.bulk.mixed' : 'checkbox.checked'}" aria-label="Switch all shown mods" data-mods-master="${master}"${master === 'all' ? ' checked' : ''}></span>`;
  const cards = shown.length
    ? shown.map((m) => card(m, L.cardWidth)).join('')
    : `<div class="uix-mods-empty" data-uix-style="mods.empty">${icon('search', { size: 30 })}<p>No mods match "${esc(state.filter.trim())}"</p><small>The filter looks at mod names and mod ids.</small>`
      + btn('Clear filter', { variant: 'outline', size: 'sm', attrs: 'data-uix-style="button.outline" data-mods-clear' }) + '</div>';
  // The list scrolls with the BetterUIX scrollbar look (in game: vanilla's "scrollbar" element, drawn by UixScrollbar.DrawThemed).
  const list = `<div class="uix-iface-inset uix-mods-list" style="${px(L.list)}" role="list" aria-label="Installed mods"><div class="uix-mods-list__scroll" style="padding:${MODS_MOCK.listPadding}px">${cards}</div></div>`;
  const apply = btn(MODS_TEXT.apply, { variant: 'primary', size: 'sm', disabled: state.viewed === state.active, attrs: `data-uix-style="button.primary" data-mods-apply title="${state.viewed === state.active ? 'Already the active profile' : 'Make the viewed profile the one the game loads'}"` });
  const footer = `<div class="uix-mods-footer" style="${px(L.footer)}"><span class="uix-mods-footer__side">`
    + btn('Export profile', { variant: 'outline', size: 'sm', iconName: 'upload', attrs: 'data-uix-style="button.outline" data-mods-action="Export profile"' })
    + btn('Import profile', { variant: 'outline', size: 'sm', iconName: 'download', attrs: 'data-uix-style="button.outline" data-mods-action="Import profile"' })
    + `</span>${apply}<span class="uix-mods-footer__side uix-mods-footer__side--right">`
    + btn('Reload Mods', { variant: 'outline', size: 'sm', iconName: 'refresh', attrs: 'data-uix-style="button.outline" data-mods-action="Reload Mods"' })
    + btn('Open Mods Folder', { variant: 'outline', size: 'sm', iconName: 'folder', attrs: 'data-uix-style="button.outline" data-mods-action="Open Mods Folder"' })
    + '</span></div>';
  const menu = state.menu && BY_ID[state.menu] ? versionMenu(BY_ID[state.menu]) : '';
  const tip = '<div class="uix-mods-tip" data-mods-tip hidden></div>';
  return `<div class="uix-iface-window uix-mods-window" data-mods-window data-w="${win.w}" style="${px(win)};${styleVars()}">`
    + title + header + tabs + bannerHtml + toolbar + list + footer + menu + tip + '</div>';
}

/** Context only (owned by the main-menu mock): the menu backdrop, the ornate column with Mods active and the bottom bar. */
function backdrop(theme, w, h) {
  const lay = I.mainMenuScreen(w, h, 1, MODS_WINDOW.menuColumn, MENU_BUTTONS.length, MENU_BUTTON_H, LOGO_ASPECT);
  const sc = I.mainMenuScreenColors(theme);
  const buttons = MENU_BUTTONS.map(([label, key], i) => `<div class="uix-mainmenu__btn" style="${px(lay.buttons[i])};--mm-s:1">`
    + ornateBtn(label, { palette: 'adventure', size: 'md', cls: key === 'mods' ? 'is-active' : '', attrs: `data-uix-style="button.ornate.adventure" data-report="Main menu: ${label} (context)"` }) + '</div>').join('');
  const bar = `<div class="uix-mainmenu__bar" data-uix-style="mainmenu.bar" style="${px(lay.bar)};${I.mainMenuBarStyle(1, sc)}">`
    + '<span class="uix-mainmenu__account">Logged in as <b>Tobias</b></span><span class="uix-mainmenu__quote"></span><span class="uix-mainmenu__version">v1.22.7</span></div>';
  return { html: buttons + bar, barHeight: lay.bar.h };
}

function modsDemo(theme) {
  const { w, h } = state.screen;
  const ctx = backdrop(theme, w, h);
  const win = modsWindowRect(w, h, ctx.barHeight);
  const presets = `<div class="uix-tabs uix-tabs--pill uix-mods-presets"><div class="uix-tabs__list" role="tablist">`
    + PRESETS.map((p) => `<button type="button" class="uix-tab" role="tab" aria-selected="${p.key === state.preset}" data-mods-preset="${p.key}">${p.label}</button>`).join('')
    + '</div></div>';
  const fit = Math.min(1, FIT_WIDTH / w);
  return `<figure class="uix-iface-item uix-mods-demo" data-mods-demo><figcaption>Mods window on a ${w} x ${h} main menu (GUI scale 1): ${PRESETS.find((p) => p.key === state.preset).label}. Hover a card for BetterMods' tooltip; click switches, tabs, the version arrow, Sort; type in the filter; Escape closes.</figcaption>${presets}`
    + `<div class="uix-mainmenu-frame" data-mods-frame data-w="${w}" data-h="${h}" style="width:${w * fit}px;height:${h * fit}px">`
    + `<div class="uix-mainmenu" data-mods-screen style="width:${w}px;height:${h}px;transform:scale(${fit});${ornateShadowVars(theme)}">${ctx.html}${modsWindow(win)}</div></div></figure>`;
}

// ---------- public: section + wiring ----------

export function mainMenuModsSection(theme) {
  lastTheme = theme;
  const W = MODS_WINDOW;
  const K = MODS_MOCK;
  const C = MODS_CARD;
  return section('Main menu Mods window (UixModsScreenLayout / UixModCardLayout / UixModsScreenStyles; with BetterMods)',
    `FEAT-0063, approved (round 2 decisions) and built in C# as a paint-only restyle of BetterMods' Mods screen, only while BetterMods is installed and enabled (without it vanilla GuiScreenMods stays vanilla). BetterMods' geometry, keys and click zones stay; BetterUIX repaints after BetterMods. The mock window (${K.defaultWidth} x ${K.defaultHeight}) sits right of the ${W.menuColumn} px menu column, centred above the bar. Rows: heading with the update status and its button, Other configs, Browse mods online; the profile tabs (viewed tab underlined, dot = active profile, + = copy); BetterMods' notices as banners (alert.*); the toolbar (filter, Sort cycling, count, master checkbox over the switch column); the card list at full width with the BetterUIX scrollbar look (vanilla's scrollbar element, restyled; user request 2026-12-05: no detail pane, BetterMods' own hover tooltip as BetterMods draws it); footer Export / Import profile, Apply Profile (centred), Reload Mods, Open Mods Folder. Cards keep BetterMods' zones (${modCardMinRowHeight(1)} px + ${C.cellPadding} px padding, ${C.iconSize} px icon on an opaque ${K.iconBackground} well = the brown vanilla's Mods screen shows under an icon, top line with title / version picker / (Retracted), one-line authors + description, the card buttons at the bottom, the switch at ${C.switchScale * 100} % of its ${C.switchSquare} px base, right-aligned in the ${C.switchColumn} px column); every card button runs BetterMods' own action. BetterMods' popups are restyled in the next round. Sample data; nothing is saved. Pick a card, badge, tab, banner or button with the Style exporter.`,
    `<div class="uix-iface-row" data-mods-root>${modsDemo(theme)}</div>`);
}

/**
 * The Mods screen inside the welcome-screen mock (views/interfaces.js, "Main menu welcome screen", Mods state): the same window and
 * state as the section, sized for that menu (w x h px at GUI scale `scale`), wired by wireMainMenuMods.
 */
export function mainMenuModsWelcomeScreen(theme, { w, h, scale = 1, barH } = {}) {
  if (theme) lastTheme = theme;
  const s = safeScale(scale);
  const bar = (barH ?? I.MAIN_MENU_SCREEN.barHeight * s) / s;
  return `<div class="uix-mods-embed" data-mods-embed data-w="${w / s}" data-h="${h / s}" data-bar="${bar}" `
    + `style="width:${w / s}px;height:${h / s}px;transform:scale(${s});${styleVars()}">${embedWindow(w / s, h / s, bar)}</div>`;
}

const embedWindow = (w, h, bar) => modsWindow(modsWindowRect(w, h, bar));

export function wireMainMenuMods(root, report) {
  const say = (t) => report(`Mods: ${t} (preview only)`);
  const host = () => root.querySelector('[data-mods-root]');
  const fit = () => {
    const h = host();
    const frame = h?.querySelector('[data-mods-frame]');
    const screen = frame?.querySelector('[data-mods-screen]');
    if (!frame || !screen) return;
    const w = Number(frame.dataset.w);
    const hh = Number(frame.dataset.h);
    const k = Math.min(1, Math.max(0.2, (h.clientWidth - 8) / w));
    frame.style.width = `${w * k}px`;
    frame.style.height = `${hh * k}px`;
    screen.style.transform = `scale(${k})`;
  };
  const placeMenu = () => {
    const h = host();
    const menu = h?.querySelector('[data-mods-menu]');
    const win = h?.querySelector('[data-mods-window]');
    if (!menu || !win) return;
    const trigger = h.querySelector(`[data-mods-version="${menu.dataset.modsMenu}"]`);
    if (!trigger) return;
    const wr = win.getBoundingClientRect();
    const tr = trigger.getBoundingClientRect();
    const k = wr.width / Number(win.dataset.w);
    const W = Number(win.dataset.w);
    const H = wr.height / k;
    const left = Math.min(W - menu.offsetWidth - 8, Math.max(8, (tr.right - wr.left) / k - menu.offsetWidth));
    const below = (tr.bottom - wr.top) / k + 4;
    // Flips above the trigger when it would leave the window (PopupChrome.Place keeps BetterMods' popups on screen too).
    const top = below + menu.offsetHeight > H - 8 ? (tr.top - wr.top) / k - 4 - menu.offsetHeight : below;
    menu.style.left = `${left}px`;
    menu.style.top = `${Math.max(8, top)}px`;
  };
  const after = () => {
    const h = host();
    const master = h?.querySelector('[data-mods-master]');
    if (master) master.indeterminate = master.dataset.modsMaster === 'some';
    fit();
    placeMenu();
    applyOrnateCapShift(h);
  };
  const rerender = (focusFilter = false) => {
    root.querySelectorAll('[data-mods-embed]').forEach((embed) => {
      const { w, h: eh, bar } = embed.dataset;
      embed.innerHTML = embedWindow(Number(w), Number(eh), Number(bar));
    });
    const h = host();
    if (!h || !lastTheme) return;
    const caret = focusFilter ? h.querySelector('[data-mods-filter]')?.selectionStart : null;
    h.innerHTML = modsDemo(lastTheme);
    after();
    if (focusFilter) {
      const input = h.querySelector('[data-mods-filter]');
      input?.focus();
      if (input && caret != null) input.setSelectionRange(caret, caret);
    }
  };
  const toggle = (m, value) => {
    if (m.blocked) return;
    const p = viewed();
    const on = value ?? !p.on.has(m.id);
    if (m.core && !on) say(`switching off core mod ${m.id} asks first (the game's own warning)`);
    if (m.self) state.profiles.forEach((pr) => (on ? pr.on.add(m.id) : pr.on.delete(m.id)));
    else if (on) p.on.add(m.id); else p.on.delete(m.id);
    say(`${m.name} ${on ? 'on' : 'off'} in ${p.name}${p.id === state.active ? ' (goes straight to the game)' : ' (applies on Apply Profile)'}`);
  };

  const h0 = host();
  if (h0 && typeof ResizeObserver !== 'undefined') new ResizeObserver(fit).observe(h0);
  after();
  loadOrnatePalettes().then(() => { if (root.isConnected) applyOrnateCapShift(host()); }).catch(() => {});

  root.addEventListener('click', (e) => {
    if (!e.target.closest('[data-mods-demo], [data-mods-embed]')) return;
    const t = e.target;
    const preset = t.closest('[data-mods-preset]');
    if (preset) { state = initialState(preset.dataset.modsPreset); rerender(); return; }
    const pick = t.closest('[data-mods-pick]');
    if (pick) {
      const m = BY_ID[pick.dataset.mod];
      const v = pick.dataset.modsPick;
      state.menu = null;
      if (v === 'all') { say(`${m.name}: Show all versions`); rerender(); return; }
      if (!m.versions.includes(v)) { say(`${m.name}: download and install ${v}, then switch ${viewed().name} to it${m.db?.hints?.[v] ? ' (asks first: made for another game version)' : ''}`); rerender(); return; }
      if (m.self) state.profiles.forEach((pr) => { pr.ver[m.id] = v; }); else viewed().ver[m.id] = v;
      if (!isOn(m)) viewed().on.add(m.id);
      say(`${m.name} ${v} in ${m.self ? 'every profile' : viewed().name}`);
      rerender();
      return;
    }
    const vbtn = t.closest('[data-mods-version]');
    if (vbtn) {
      const id = vbtn.dataset.modsVersion;
      state.menu = state.menu === id ? null : id;
      rerender();
      return;
    }
    if (state.menu && !t.closest('[data-mods-menu]')) { state.menu = null; rerender(); }
    if (t.closest('[data-mods-toggle]')) {
      e.preventDefault();
      toggle(BY_ID[t.closest('[data-mods-toggle]').dataset.modsToggle]);
      rerender();
      return;
    }
    const masterEl = t.closest('[data-mods-master]');
    if (masterEl) {
      e.preventDefault();
      const shown = filterMods(MODS, state.filter).filter(switchable);
      const all = masterState(shown, switchable, isOn) === 'all';
      shown.forEach((m) => (all ? viewed().on.delete(m.id) : viewed().on.add(m.id)));
      say(`${all ? 'off' : 'on'}: ${shown.length} shown mods in ${viewed().name}`);
      rerender();
      return;
    }
    const tab = t.closest('[data-mods-tab]');
    if (tab) {
      if (tab.dataset.modsTab === '+') {
        const src = viewed();
        const id = `p${state.profiles.length + 1}`;
        state.profiles.push({ id, name: `Profile ${state.profiles.length + 1}`, on: new Set(src.on), ver: { ...src.ver } });
        state.viewed = id;
        say(`new profile (copy of ${src.name})`);
      } else {
        state.viewed = tab.dataset.modsTab;
      }
      rerender();
      return;
    }
    if (t.closest('[data-mods-apply]')) {
      if (state.viewed !== state.active) { state.active = state.viewed; say(`Apply Profile: ${viewed().name} is active`); rerender(); }
      return;
    }
    if (t.closest('[data-mods-sort]')) { state.sort = SORT_MODES[(SORT_MODES.indexOf(state.sort) + 1) % SORT_MODES.length]; rerender(); return; }
    if (t.closest('[data-mods-clear]')) { state.filter = ''; rerender(); return; }
    if (t.closest('[data-mods-close]')) { say('close: back to the home screen'); return; }
    if (t.closest('[data-mods-diag]')) {
      e.stopPropagation();
      state.diag = !state.diag;
      say(`Diagnostics ${state.diag ? 'on' : 'off'} (BetterMods' setting; takes effect at the next game launch)`);
      rerender();
      return;
    }
    const action = t.closest('[data-mods-action]');
    if (action) {
      e.stopPropagation();
      if (action.getAttribute('aria-disabled') === 'true' || action.disabled) { say(`${action.dataset.modsAction} is disabled: ${action.title}`); return; }
      const m = BY_ID[action.dataset.mod];
      say(`${action.dataset.modsAction}${m ? ` on ${m.name}` : ''}`);
    }
  });
  root.addEventListener('contextmenu', (e) => {
    const tab = e.target.closest('[data-mods-demo] [data-mods-tab], [data-mods-embed] [data-mods-tab]');
    if (!tab || tab.dataset.modsTab === '+') return;
    e.preventDefault();
    say(`rename panel under "${tab.textContent.trim()}" (name field, Delete, Enter saves, Esc cancels)`);
  });
  root.addEventListener('input', (e) => {
    const input = e.target.closest('[data-mods-demo] [data-mods-filter], [data-mods-embed] [data-mods-filter]');
    if (!input) return;
    state.filter = input.value;
    rerender(true);
  });
  root.addEventListener('keydown', (e) => {
    if (!e.target.closest?.('[data-mods-demo], [data-mods-embed]')) return;
    if (e.key === 'Escape') {
      if (state.menu) { state.menu = null; rerender(); return; }
      say('Escape closes the Mods window (back to the home screen)');
    }
  });
  // BetterMods' card hover tooltip (BetterMods draws it in game; BetterUIX leaves it alone).
  root.addEventListener('pointermove', (e) => {
    const tip = host()?.querySelector('[data-mods-tip]');
    if (!tip) return;
    const cardEl = e.target.closest?.('[data-mods-card]');
    if (!cardEl || e.target.closest('.uix-mods-card__switch, [data-mods-action], [data-mods-version], [data-mods-diag]')) { tip.hidden = true; return; }
    const win = host().querySelector('[data-mods-window]');
    const wr = win.getBoundingClientRect();
    const k = wr.width / Number(win.dataset.w);
    if (tip.dataset.mod !== cardEl.dataset.modsCard) { tip.dataset.mod = cardEl.dataset.modsCard; tip.innerHTML = tooltipBody(BY_ID[cardEl.dataset.modsCard]); }
    tip.hidden = false;
    const x = (e.clientX - wr.left) / k + 16;
    const y = (e.clientY - wr.top) / k + 16;
    tip.style.left = `${Math.min(x, Number(win.dataset.w) - tip.offsetWidth - 8)}px`;
    tip.style.top = `${Math.min(y, wr.height / k - tip.offsetHeight - 8)}px`;
  });
}

/**
 * Style class names of the feature (UixModsScreenStyles.AllClasses; for the hand-over / exporter). mods.card.selected and mods.detail
 * are no longer shown (card selection and detail pane removed 2026-12-05) but stay registered in C#.
 */
export const MODS_STYLE_CLASSES = [
  'mods.card', 'mods.card.selected', 'mods.card.off', 'mods.card.error', 'mods.card.icon', 'mods.card.version',
  'mods.cardbutton', 'mods.cardbutton.warning', 'mods.cardbutton.disabled', 'mods.profiletab', 'mods.profiletab.viewed',
  'mods.profiletab.applied', 'mods.detail', 'mods.empty', 'mods.version.remote', 'mods.updatestatus', 'mods.note',
  'mods.card.dim', 'mods.cardbutton.icon', 'mods.cardbutton.icon.off', 'mods.cardbutton.icon.slash',
  'mods.profile.accent', 'mods.bulk.mixed',
];
