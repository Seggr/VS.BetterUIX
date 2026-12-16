// Main menu round 2: the merged WORLDS window (FEAT-0061; approved mock, built in C# as GuiScreenUixWorlds). Singleplayer and
// Multiplayer in ONE window:
// one shell (compact title bar "Worlds" + close = Escape, Singleplayer | Multiplayer underline tabs), one size policy, the
// same toolbar (search, count, sort) / list (one row design) / footer (utilities left, create + primary right) pattern in
// every mode, the same click = select, double-click / Enter / row button / footer primary = act model, the same empty
// states and one modal pattern (worlds.scrim + dialog card) for forms, confirmations and messages.
// Replaces the two first-round sections (mainmenu-worlds-sp.js / mainmenu-worlds-mp.js). Geometry, sort / filter / format
// logic and style alphas: js/mainmenu-worlds-consts.js. Everything only reports what the game would do.
//
// Used by views/interfaces.js: worldsSection(theme) (one section), wireWorlds(root, report) (in mount) and
// worldsWelcomeScreen(theme, size) (the welcome-screen mock's Worlds state).

import { btn, esc, icon, search, section, select } from './_html.js';
import { initWidgets } from '../widgets/index.js';
import { applyOrnateCapShift, loadOrnatePalettes, ornateBtn, ornateShadowVars } from '../ornate.js';
import * as I from '../interfaces.js';
import * as W from '../mainmenu-worlds-consts.js';
import { safeScale } from '../pixel.js';
import { themeToCssVars } from '../theme.js';
import { BUTTON_METRICS, rowGrow } from '../controls-consts.js';

// Own stylesheet (kept out of the shared controls.css / index.html while in showcase phase).
const CSS_HREF = new URL('../../css/mainmenu-worlds.css', import.meta.url).href;
if (typeof document !== 'undefined' && !document.querySelector('link[data-wd-css]')) {
  const link = document.createElement('link');
  link.rel = 'stylesheet';
  link.href = CSS_HREF;
  link.dataset.wdCss = '';
  document.head.appendChild(link);
}

// ---------- sample data ----------

/** "Now" of the mock, so the relative dates stay stable. */
const NOW = '2026-12-05T18:00:00';
const MB = 1024 * 1024;
const CLIENT_VERSION = '1.22.7';

/** Playstyle -> icon (in game: the playstyle's own icon if it has one, else a generic glyph). */
const PLAYSTYLE_ICON = { survival: 'pickaxe', exploration: 'compass', homosapiens: 'leaf', creative: 'hammer' };

/**
 * Sample saves. state: ok | corrupt (no savegame, writable) | inuse (no savegame, no write access) | chunkversion (chunk
 * data newer than this game). config: the world-config lines vanilla's getHoverText lists. bm: what BetterMods'
 * getHoverText postfix appends (null = nothing recorded -> nothing appended).
 */
const WORLDS = [
  { name: 'server-copy.vcdbs', file: 'server-copy.vcdbs', state: 'inuse', lastPlayed: '2026-12-05T17:55:00', sizeBytes: 210 * MB },
  {
    name: 'Rivermouth', file: 'Rivermouth.vcdbs', state: 'ok', playstyle: 'survival', playstyleName: 'Standard Survival',
    seconds: 148320, lastPlayed: '2026-12-05T14:05:00', sizeBytes: 312 * MB,
    config: [['Temporal storms', 'Rare'], ['Spawn radius', '5000 blocks']],
    bm: { profile: 'Rivermouth modded', mods: ['betteruix@0.1.0', 'bettermods@1.4.2', 'carryon@1.10.4', 'expandedfoods@1.7.3', 'primitivesurvival@3.7.6', 'xskills@0.8.12'], missing: 0 },
  },
  {
    name: 'Copper Hills', file: 'Copper Hills.vcdbs', state: 'ok', playstyle: 'homosapiens', playstyleName: 'Homo sapiens',
    seconds: 44100, lastPlayed: '2026-12-03T21:40:00', sizeBytes: 96 * MB,
    config: [['Player lives', '1'], ['Body temperature resistance', '-10°C']], worldHeight: 384,
    bm: { profile: 'Hardcore', mods: ['bettermods@1.4.2', 'hydrateordiedrate@2.1.0', 'primitivesurvival@3.7.6'], missing: 1 },
  },
  {
    name: 'Creative test', file: 'Creative test.vcdbs', state: 'ok', playstyle: 'creative', playstyleName: 'Creative Building',
    seconds: 7520, lastPlayed: '2026-11-28T10:12:00', sizeBytes: 18.4 * MB, config: [], bm: null,
  },
  {
    name: 'Northreach', file: 'northreach.vcdbs', state: 'ok', playstyle: 'exploration', playstyleName: 'Exploration Mode',
    seconds: 260000, lastPlayed: '2026-11-20T19:30:00', sizeBytes: 1.4 * 1024 * MB, dbUpgrade: 2,
    config: [['Temporal stability', 'Off']], bm: { profile: null, mods: [], missing: 0 },
  },
  {
    name: 'Frostfall', file: 'Frostfall.vcdbs', state: 'ok', playstyle: 'survival', playstyleName: 'Standard Survival',
    seconds: 21000, lastPlayed: '2026-11-02T16:20:00', sizeBytes: 50 * MB, newerVersion: '1.23.0-rc.2', config: [], bm: null,
  },
  { name: 'Old seed test.vcdbs', file: 'Old seed test.vcdbs', state: 'chunkversion', lastPlayed: '2026-10-11T09:00:00', sizeBytes: 64 * MB },
  { name: 'island-backup.vcdbs', file: 'island-backup.vcdbs', state: 'corrupt', lastPlayed: '2026-09-30T12:00:00', sizeBytes: 4.2 * MB },
];

/** 28 saves for the scroll state (deterministic values). */
const MANY_NAMES = ['Ashford', 'Bramblewood', 'Cinder Vale', 'Duskmoor', 'Elderglen', 'Fenwick Marsh', 'Glimmerdeep', 'Hollowmere', 'Ironcliff',
  'Juniper Rise', 'Kettle Lake', 'Lowfield', 'Mossbank', 'Nettlecombe', 'Oakshade', 'Pebblebrook', 'Quarry Hollow', 'Redfern',
  'Saltmarsh', 'Thornbury', 'Umberlee', 'Vintner Hill', 'Westmarch', 'Yarrowdale', 'Zephyr Point', 'Amberly', 'Brightwater', 'Coldharbour'];
const MANY_STYLES = [['survival', 'Standard Survival'], ['exploration', 'Exploration Mode'], ['homosapiens', 'Homo sapiens'], ['creative', 'Creative Building']];
/** Deterministic 0..1 per (i, salt) (integer hash), so the sample never changes between reloads. */
const rand = (i, salt) => {
  let x = Math.imul((i + 1) * 374761393 + salt * 668265263, 1274126177);
  x = Math.imul(x ^ (x >>> 13), 1274126177);
  return ((x ^ (x >>> 16)) >>> 0) / 4294967296;
};
const MANY = MANY_NAMES.map((name, i) => {
  const [playstyle, playstyleName] = MANY_STYLES[Math.floor(rand(i, 1) * 4)];
  const day = new Date(Date.parse(NOW) - (i * 2.3 + 0.2) * 86400000);
  return {
    name, file: `${name}.vcdbs`, state: 'ok', playstyle, playstyleName,
    seconds: Math.round(300 + rand(i, 2) ** 2 * 400000), lastPlayed: day.toISOString(), sizeBytes: Math.round((4 + rand(i, 3) ** 2 * 1400) * MB),
    config: i % 3 === 0 ? [['Temporal storms', i % 2 ? 'Off' : 'Frequent']] : [], bm: null,
  };
});

/**
 * ClientSettings "multiplayerservers" (fictional; documentation IP ranges and example.org). Saved servers are NOT matched
 * against the public list (decision 6): a row shows the name, the lock for a saved password and the address only.
 */
const SAVED = [
  { name: 'Homestead Friends', host: '203.0.113.24:42420', password: 'hearth' },
  { name: 'Tops & Trails Survival', host: 'tops-and-trails.example.org', password: '' },
  { name: 'Rustbound Roleplay [EU]', host: '198.51.100.7:42421', password: '' },
  { name: "LAN - Tobias' PC", host: '192.168.1.20', password: '' },
  { name: 'Creative build team', host: 'build.example.org:42500', password: 'blueprint' },
];

/** Master server list entries (ServerListEntry). mods = count; modIds = the ids the detail shows. */
const PUBLIC = [
  { name: 'Tops & Trails Survival', ip: 'tops-and-trails.example.org', players: 41, maxPlayers: 64, version: '1.22.7', password: false, whitelisted: false, mods: 38, playstyle: 'Standard', desc: 'Friendly long-term survival. Weekly events, shared roads, no griefing. Discord in the welcome message.', modIds: ['carryon', 'expandedfoods', 'primitivesurvival', 'betterruins', 'stonequarry', 'butchering', 'hydrateordiedrate', 'smithingplus', 'xskills', 'xlib', 'medievalexpansion', 'wildcraftfruit', 'wildcrafttree', 'vsvillage', 'th3dungeon', 'playermodellib', 'configlib', 'autoconfiglib', 'em', 'fieldsofgold', 'ancienttools', 'bricklayers'] },
  { name: 'Aurora Wilds | Wilderness Survival', ip: '203.0.113.90', players: 33, maxPlayers: 50, version: '1.22.7', password: false, whitelisted: false, mods: 0, playstyle: 'Wilderness Survival', desc: 'Pure vanilla, wilderness survival preset. Map resets never.', modIds: [] },
  { name: 'Rustbound Roleplay [EU]', ip: '198.51.100.7:42421', players: 12, maxPlayers: 40, version: '1.22.5', password: false, whitelisted: true, mods: 64, playstyle: 'Homo sapiens', desc: 'Lore-friendly roleplay. Apply on the website to be whitelisted.', modIds: ['rpvoicechat', 'carryon', 'expandedfoods', 'butchering', 'medievalexpansion', 'xskills', 'xlib', 'th3dungeon', 'configlib', 'em', 'smithingplus', 'stonequarry', 'betterruins', 'wildcraftfruit', 'wildcrafttree', 'vsvillage', 'playermodellib', 'autoconfiglib', 'fieldsofgold', 'ancienttools', 'bricklayers', 'butcheringplus'] },
  { name: 'Old Gods Hardcore', ip: '198.51.100.41', players: 9, maxPlayers: 20, version: '1.22.7', password: true, whitelisted: false, mods: 12, playstyle: 'Wilderness Survival', desc: 'One life. Password in our forum thread.', modIds: ['hardcoredeath', 'xskills', 'xlib', 'butchering', 'primitivesurvival', 'carryon', 'hydrateordiedrate', 'em', 'configlib', 'stonequarry', 'betterruins', 'th3dungeon'] },
  { name: 'Copperfield Community', ip: 'copperfield.example.org', players: 7, maxPlayers: 32, version: '1.22.6', password: false, whitelisted: false, mods: 0, playstyle: 'Standard', desc: '', modIds: [] },
  { name: 'Temporal Rift PvP', ip: '203.0.113.150:42430', players: 5, maxPlayers: 100, version: '1.22.7', password: false, whitelisted: false, mods: 4, playstyle: 'Exploration', desc: 'PvP enabled outside the spawn town.', modIds: ['pvparena', 'carryon', 'xskills', 'xlib'] },
  { name: 'Stonehearth Village (NA)', ip: '198.51.100.88', players: 3, maxPlayers: 24, version: '1.22.7', password: true, whitelisted: false, mods: 0, playstyle: 'Standard', desc: 'Small village server for working adults.', modIds: [] },
  { name: 'Vintage Story Server', ip: '203.0.113.201', players: 0, maxPlayers: 16, version: '1.22.7', password: false, whitelisted: false, mods: 0, playstyle: 'Standard', desc: '', modIds: [] },
];
const ORDERED = W.publicServerOrder(PUBLIC);

const DATASETS = { sample: WORLDS, many: MANY, empty: [] };
const DATASET_LABELS = [['sample', 'Sample data'], ['many', `Many worlds (${MANY.length})`], ['empty', 'No worlds / servers'], ['offline', 'Offline mode']];
const SP_SORT = [['lastPlayed', 'Last played'], ['name', 'Name'], ['timePlayed', 'Time played'], ['size', 'Size on disk']];
const MP_SORT = [['savedOrder', 'Saved order'], ['name', 'Name']];
const FILTERS = [['openForAll', 'Open for all'], ['password', 'Password protected'], ['whitelisted', 'Whitelisted'], ['modded', 'Modded']];

/** Vanilla lang (English) for the texts and messages. */
const T = {
  title: 'Worlds',
  noWorlds: 'No worlds found', // singleplayer-noworldsfound
  newWorld: 'Create New World', // singleplayer-newworld
  openFolder: 'Open Saves Folder',
  corrupt: 'Invalid or corrupted savegame',
  inuse: 'Unable to load savegame and no write access, likely already opened elsewhere.',
  chunk: 'This world was saved with a newer chunk format and cannot be opened in this version.', // versionmismatch-chunk (approx.)
  newer: 'This world was last saved in a newer game version.', // versionmismatch-savegame (approx.)
  noConfig: 'No custom configurations',
  allDefault: 'All other configurations are default values',
  readonlyMsg: 'Have no write access to this file, it seems in use. Make sure no other client or server is currently using this savegame.',
  repairMsg: 'This savegame seems to be corrupt. Do you want to try to start it in repair mode?', // savegame-corrupt-confirmrepair (approx.)
  upgradeMsg: 'This world uses an old file format and needs to be upgraded before it can be played. Back up first if unsure. Upgrade now?', // (approx.)
  offline: 'You are in offline mode, connecting to online servers might not work.', // offlinemultiplayerwarning
  lanHint: "If you want to host a world, start a singleplayer world and click 'Open To LAN'.", // multiplayer-help
  masterDown: 'Could not connect to master server',
};

// ---------- small builders ----------

const px = (r) => I.at(r);

/** Glyphs the shared icon set lacks (same 24 px stroke style as js/icons.js). */
const GLYPHS = {
  lock: '<rect x="5" y="10.5" width="14" height="9.5" rx="2"/><path d="M8 10.5V8a4 4 0 0 1 8 0v2.5"/>',
  globe: '<circle cx="12" cy="12" r="8.5"/><path d="M3.5 12h17M12 3.5c2.6 2.4 3.8 5.3 3.8 8.5s-1.2 6.1-3.8 8.5c-2.6-2.4-3.8-5.3-3.8-8.5S9.4 5.9 12 3.5z"/>',
  server: '<rect x="4" y="4.5" width="16" height="6" rx="1.5"/><rect x="4" y="13.5" width="16" height="6" rx="1.5"/><path d="M7.5 7.5h.01M7.5 16.5h.01"/>',
  users: '<circle cx="9" cy="8.5" r="3.2"/><path d="M3.5 19c.6-3.2 2.8-5 5.5-5s4.9 1.8 5.5 5"/><path d="M15.5 5.6a3 3 0 0 1 0 5.8M17.5 14.3c1.6.6 2.7 2.2 3 4.7"/>',
  play: '<path d="M8 5.5v13l10.5-6.5z" fill="currentColor"/>',
  'wifi-off': '<path d="M3.5 3.5l17 17M8.5 16.2a5 5 0 0 1 7 0M5.2 12.8a9.5 9.5 0 0 1 4.3-2.3M14.6 10.6a9.5 9.5 0 0 1 4.2 2.2M2 9.4a14 14 0 0 1 4.3-2.7M11 5.6a14 14 0 0 1 11 3.8M12 19.5h.01"/>',
  plug: '<path d="M9 3.5v5M15 3.5v5M6.5 8.5h11v3a5.5 5.5 0 0 1-11 0zM12 17v3.5"/>',
  puzzle: '<path d="M9 4.5h4v2a1.5 1.5 0 0 0 3 0v-2h3.5V9h-2a1.5 1.5 0 0 0 0 3h2v7.5H15v-2a1.5 1.5 0 0 0-3 0v2H4.5V15h2a1.5 1.5 0 0 0 0-3h-2V4.5z"/>',
};
const glyph = (name, size = 16) => `<svg class="uix-icon" width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${GLYPHS[name]}</svg>`;
/** An icon from the shared set or a local glyph. */
const ico = (name, size = 16) => (GLYPHS[name] ? glyph(name, size) : icon(name, { size }));
/** A button with any icon (shared set or local glyph); label '' = icon button (its label goes to the tooltip). */
const measureCtx = typeof document !== 'undefined' ? document.createElement('canvas').getContext('2d') : null;

/**
 * Width (unscaled px) of text at the theme's font role ('body' / 'heading' / 'button', the weight the theme draws) and size: what the
 * mod measures (its Cairo measure goes through the UI font weight). 0 before the first render or without a canvas.
 */
function textWidth(text, role, size) {
  if (!measureCtx || !lastTheme || !text) return 0;
  const v = themeToCssVars(lastTheme);
  measureCtx.font = `${v[`--uix-weight-${role}`]} ${size}px ${v[`--uix-font-${role}`]}`;
  return measureCtx.measureText(text).width;
}

/** UixButton.MeasureWidth (Md): label at the button role + icon and its gap (space-2) + the padding on both sides, rounded up. */
function buttonWidth(label, hasIcon) {
  if (!lastTheme) return 0;
  const base = lastTheme.spacing.base;
  const fs = lastTheme.typography.sizes.base;
  const iconPart = hasIcon ? 16 + 2 * base : 0; // Md icon 16 (UixIconScale.Snap(fs * iconFontRatio))
  return Math.ceil(textWidth(label, 'button', fs) + iconPart + 2 * BUTTON_METRICS.mdPaddingStep * base);
}

const ibtn = (label, iconName, { variant = 'primary', size = 'md', disabled = false, cls = '', attrs = '', tip = '' } = {}) => {
  const html = btn(label, { variant, size, disabled, cls, attrs: `data-uix-style="button.${variant}"${tip ? ` data-tooltip="${esc(tip)}"` : ''}${!label && tip ? ` aria-label="${esc(tip)}"` : ''} ${attrs}`, iconName: GLYPHS[iconName] ? undefined : iconName });
  if (!GLYPHS[iconName]) return html;
  return label ? html.replace('<span>', `${glyph(iconName)}<span>`) : html.replace(/(<button[^>]*class="[^"]*)("[^>]*>)/, '$1 uix-btn--icon$2').replace('></button>', `>${glyph(iconName)}</button>`);
};
const badge = (variant, text, title = '', iconName = '') => `<span class="uix-badge uix-badge--${variant}" data-uix-style="badge.${variant}"${title ? ` title="${esc(title)}"` : ''}>${iconName ? ico(iconName, W.WORLDS_BADGE.glyphSize) : ''}${text}</span>`;
const versionBadge = (v) => (v === CLIENT_VERSION
  ? badge('secondary', `v${esc(v)}`, 'Same game version as yours')
  : badge('warning', `v${esc(v)}`, `Different game version: you have v${CLIENT_VERSION}`, 'alert-triangle'));

function styleVars() {
  const S = W.WORLDS_STYLE;
  const p = (a) => `${Math.round(a * 100)}%`;
  return `--wd-list-fill:${p(S.listFillAlpha)};--wd-list-border:${p(S.listBorderAlpha)};--wd-row-fill:${p(S.rowFillAlpha)};`
    + `--wd-row-hover:${p(S.rowHoverFillAlpha)};--wd-row-pressed:${p(S.rowPressedFillAlpha)};--wd-sel-fill:${p(S.selectedFillAlpha)};`
    + `--wd-sel-border:${p(S.selectedBorderAlpha)};--wd-err-fill:${p(S.errorFillAlpha)};--wd-err-border:${p(S.errorBorderAlpha)};`
    + `--wd-icon-fill:${p(S.iconFillAlpha)};--wd-icon-mix:${p(S.iconPrimaryMix)};--wd-tip-fill:${p(S.tooltipFillAlpha)};--wd-dim:${S.dimTextAlpha};`
    + `--wd-scrim:${p(S.scrimAlpha)};--wd-tip-w:${W.WORLDS_TOOLTIP.width}px;` + worldsMetricVars();
}

/** Geometry the stylesheet reads (C# WorldsBadge / list element / shell / detail panel / hover text, PG-01 / PG-02). */
function worldsMetricVars() {
  const B = W.WORLDS_BADGE;
  const L = W.WORLDS_LIST;
  const P = W.WORLDS_PUBLIC;
  const T = W.WORLDS_TOOLTIP;
  return `--wd-badge-h:${B.height}px;--wd-badge-pad:${B.paddingX}px;--wd-badge-glyph:${B.glyphSize}px;--wd-badge-glyph-gap:${B.glyphGap}px;`
    + `--wd-detail-gap:${L.detailGap}px;--wd-detail-glyph-gap:${L.detailGlyphGap}px;--wd-line-gap:${L.lineGap}px;--wd-empty-body-w:${L.emptyMaxBodyWidth}px;`
    + `--wd-tab-gap:${W.WORLDS_WINDOW.tabInnerGap}px;--wd-pd-pad:${P.detailPanelPadding}px;--wd-pd-gap:${P.detailPanelGap}px;--wd-pd-label-gap:${P.detailPanelLabelGap}px;`
    + `--wd-tip-pad-x:${T.paddingX}px;--wd-tip-pad-y:${T.paddingY}px`;
}

// ---------- state ----------

/** Live state per window instance (the context mock + the fixed state galleries). */
const instances = new Map();

/**
 * What the game remembers in ModConfig/betteruix-worlds.json (decisions 2 + 4: the mode and both sorts; vanilla stores neither).
 * The interactive windows (the context frame and the welcome-screen mock) open with it and update it; the galleries are fixed.
 */
const REMEMBERED = { mode: 'sp', spSort: 'lastPlayed', mpSort: 'savedOrder' };
const REMEMBERING = new Set(['ctx', 'mm']);

function instance(id, init = {}) {
  if (!instances.has(id)) {
    const r = REMEMBERING.has(id) ? REMEMBERED : { mode: 'sp', spSort: 'lastPlayed', mpSort: 'savedOrder' };
    instances.set(id, {
      id, mode: r.mode, view: 'saved', dataset: 'sample', offline: false, modal: null, timer: 0,
      sp: { query: '', sort: r.spSort, selected: null, pinned: null },
      mp: { query: '', sort: r.mpSort, selected: null },
      pub: { state: 'loading', query: '', filters: { openForAll: true, password: true, whitelisted: true, modded: true }, selected: null, password: '', pinLoading: false },
      ...init,
      ...(init.sp ? { sp: { query: '', sort: 'lastPlayed', selected: null, pinned: null, ...init.sp } } : {}),
      ...(init.mp ? { mp: { query: '', sort: 'savedOrder', selected: null, ...init.mp } } : {}),
      ...(init.pub ? { pub: { state: 'ready', query: '', filters: { openForAll: true, password: true, whitelisted: true, modded: true }, selected: null, password: '', pinLoading: false, ...init.pub } } : {}),
    });
  }
  return instances.get(id);
}

const allWorlds = (st) => DATASETS[st.dataset === 'offline' ? 'sample' : st.dataset] ?? WORLDS;
const allServers = (st) => (st.dataset === 'empty' ? [] : SAVED);
const visibleWorlds = (st) => W.sortWorlds(W.filterWorlds(allWorlds(st), st.sp.query), st.sp.sort);
const visibleServers = (st) => W.sortServers(W.filterServers(allServers(st), st.mp.query), st.mp.sort);
const visiblePublic = (st) => ORDERED.map((e, i) => ({ ...e, index: i })).filter((e) => W.publicServerVisible(e, st.pub.filters, st.pub.query));
const selectedWorld = (st) => allWorlds(st).find((w) => w.file === st.sp.selected);
const selectedServer = (st) => (st.mp.selected == null ? null : allServers(st)[st.mp.selected] ?? null);
const selectedPublic = (st) => (st.pub.state === 'ready' && visiblePublic(st).some((e) => e.index === st.pub.selected) ? ORDERED[st.pub.selected] : null);
/** Which list the window shows: sp | saved | public. */
const listKind = (st) => (st.mode === 'sp' ? 'sp' : st.view === 'public' ? 'public' : 'saved');

// ---------- rows (one design: icon well, name + badges, detail line, row button, pen in vanilla's right box) ----------

function rowHtml(o) {
  const lay = W.worldsRowLayout(o.r.w, o.editable);
  const cls = `uix-wd-row${o.selected ? ' is-selected' : ''}${o.error ? ' is-error' : ''}`;
  const style = o.error ? 'worlds.row.error' : o.selected ? 'worlds.row.selected' : 'worlds.row';
  return `<div class="${cls}" role="option" aria-selected="${o.selected}" data-uix-style="${style}" data-wd-row="${esc(o.key)}" style="${px(o.r)}">`
    + `<span class="uix-wd-row__icon" data-uix-style="worlds.row.icon" style="${px(lay.icon)}">${o.icon}</span>`
    + `<span class="uix-wd-row__text" style="${px(lay.text)}"><span class="uix-wd-row__name"><b>${esc(o.name)}</b>${o.badges ?? ''}</span>`
    + `<span class="uix-wd-row__detail">${o.detail}</span></span>`
    + (o.playLabel ? `<button type="button" class="uix-btn uix-btn--ghost uix-btn--sm uix-btn--icon uix-wd-row__play" data-uix-style="button.ghost" data-wd-play aria-label="${esc(o.playLabel)}" title="${esc(o.playLabel)}" style="${px(lay.play)}">${glyph('play', 16)}</button>` : '')
    + (o.editable ? `<button type="button" class="uix-btn uix-btn--ghost uix-btn--sm uix-btn--icon uix-wd-row__edit" data-uix-style="button.ghost" data-wd-edit aria-label="${esc(o.editLabel)}" title="${esc(o.editLabel)}" style="${px(lay.edit)}">${icon('edit', { size: 16 })}</button>` : '')
    + '</div>';
}

function worldRow(w, r, selected) {
  const error = w.state !== 'ok';
  const action = W.worldPrimaryAction(w);
  const status = [];
  if (w.state === 'corrupt') status.push(['danger', 'Corrupted']);
  if (w.state === 'inuse') status.push(['danger', 'In use']);
  if (w.state === 'chunkversion') status.push(['danger', 'Incompatible']);
  if (w.dbUpgrade) status.push(['warning', 'Needs upgrade']);
  if (w.newerVersion) status.push(['warning', 'Newer version']);
  if (w.readOnly) status.push(['warning', 'Read-only']);
  const badges = (w.playstyleName ? badge('outline', esc(w.playstyleName)) : '') + status.map(([v, t]) => badge(v, t)).join('');
  const detail = error
    ? `<span class="uix-wd-row__error">${esc(w.state === 'corrupt' ? T.corrupt : w.state === 'inuse' ? T.inuse : T.chunk)}</span>`
    : `<span>${icon('clock', { size: W.WORLDS_LIST.detailGlyphSize })}Time played: ${esc(W.prettyTime(w.seconds))}</span>`
      + `<span>${icon('refresh', { size: W.WORLDS_LIST.detailGlyphSize })}${esc(W.formatLastPlayed(w.lastPlayed, NOW))}</span>`
      + `<span>${icon('folder', { size: W.WORLDS_LIST.detailGlyphSize })}${esc(W.formatSize(w.sizeBytes))}</span>`;
  return rowHtml({
    key: w.file, r, selected, error, badges, detail, editable: true, editLabel: 'Edit world (rename, backup, delete, customize)',
    icon: icon(error ? 'alert-triangle' : PLAYSTYLE_ICON[w.playstyle] ?? 'map', { size: 20 }), name: w.name,
    playLabel: { play: 'Play', upgrade: 'Upgrade and play', repair: 'Repair', readonly: 'Play' }[action],
  });
}

/** A server's monogram (UixWorldListFormat.ServerMonogram: the first letter of the name), or the LAN glyph for local addresses. */
function monogram(name, host) {
  const m = W.serverMonogram(name, host);
  return m ? esc(m) : glyph('server', 18);
}

function savedRow(s, r, selected) {
  const badges = s.password ? badge('outline', '', 'Password saved with this entry', 'lock') : '';
  const detail = `<span class="uix-wd-row__host">${esc(s.host)}</span>`;
  return rowHtml({ key: String(s.index), r, selected, badges, detail, editable: true, editLabel: `Edit ${s.name}`, icon: monogram(s.name, s.host), name: s.name, playLabel: 'Join server' });
}

function publicRow(e, r, selected) {
  const badges = (e.password ? badge('outline', '', 'Password protected', 'lock') : '')
    + (e.whitelisted ? badge('outline', '', 'Whitelisted players only', 'shield') : '')
    + (e.mods > 0 ? badge('outline', String(e.mods), `${e.mods} mods`, 'puzzle') : '')
    + versionBadge(e.version);
  return rowHtml({ key: String(e.index), r, selected, badges, detail: `<span>${esc(W.publicServerDetail(e))}</span>`, editable: false, icon: monogram(e.name, e.ip), name: e.name, playLabel: 'Join server' });
}

// ---------- empty states (worlds.empty: icon circle, title, text, actions) ----------

function emptyHtml(iconName, title, text, actions, hint = '') {
  const L = W.WORLDS_LIST;
  return `<div class="uix-wd-empty" data-uix-style="worlds.empty" style="padding:${L.emptySideMargin}px;gap:${L.emptyStackGap}px"><span class="uix-wd-empty__icon" style="width:${L.emptyIconSize}px;height:${L.emptyIconSize}px">${ico(iconName, 24)}</span>`
    + `<b>${title}</b><p style="max-width:${L.emptyMaxBodyWidth}px">${text}</p><span class="uix-wd-empty__actions" style="gap:${L.emptyButtonGap}px">${actions}</span>${hint ? `<span class="uix-wd-empty__hint">${hint}</span>` : ''}</div>`;
}

const clearSearchBtn = () => ibtn('Clear search', 'x', { variant: 'ghost', attrs: 'data-wd-act="clear-search"' });

// ---------- hover text (singleplayer: vanilla getHoverText + BetterMods' appended block) ----------

function tooltipHtml(w) {
  const dim = (s) => `<span class="uix-wd-tip__dim">${s}</span>`;
  let body = '';
  if (w.state === 'ok') {
    const lines = (w.config ?? []).map(([k, v]) => `<div>${dim(`${esc(k)}:`)} ${esc(v)}</div>`);
    if (w.worldHeight && w.worldHeight !== 256) lines.push(`<div>World height: ${w.worldHeight} blocks</div>`);
    body += lines.length ? `${lines.join('')}<div><i>${dim(T.allDefault)}</i></div>` : `<div><i>${dim(T.noConfig)}</i></div>`;
    if (w.dbUpgrade) body += `<div class="uix-wd-tip__warn">Requires file format upgrade (DB v${w.dbUpgrade})</div>`;
    if (w.newerVersion) body += `<div class="uix-wd-tip__warn">${esc(T.newer)} (${esc(w.newerVersion)})</div>`;
    if (w.bm) {
      const max = W.WORLDS_TOOLTIP.maxListedMods;
      const mods = [...w.bm.mods].sort((a, b) => a.toLowerCase().localeCompare(b.toLowerCase()));
      let bm = w.bm.profile ? `<div>${dim('BetterMods profile:')} ${esc(w.bm.profile)}</div>` : '';
      bm += `<div>${dim(mods.length ? `Last loaded with ${mods.length} ${mods.length === 1 ? 'mod' : 'mods'}:` : 'Last loaded with no mods')}</div>`;
      bm += mods.slice(0, max).map((m) => `<div>${esc(m)}</div>`).join('');
      if (mods.length > max) bm += `<div>${dim(`+${mods.length - max} more`)}</div>`;
      if (w.bm.missing) bm += `<div>${dim(`${w.bm.missing} ${w.bm.missing === 1 ? 'mod' : 'mods'} not enabled by the active profile`)}</div>`;
      body += `<div class="uix-wd-tip__bm" title="Appended by BetterMods (getHoverText postfix)">${bm}</div>`;
    }
  }
  body += `<div class="uix-wd-tip__file">${dim(`${esc(w.file)} · ${esc(W.formatSize(w.sizeBytes))}`)}</div>`;
  return `<div class="uix-wd-tip__title">${esc(w.name)}</div>${body}`;
}

// ---------- lists ----------

function listInner(st, list) {
  const kind = listKind(st);
  if (kind === 'sp') {
    const worlds = visibleWorlds(st);
    if (!worlds.length) {
      return allWorlds(st).length === 0
        ? emptyHtml('map', T.noWorlds, 'Create a world to start playing. Saves live in the saves folder; copy a .vcdbs file there and it shows up here.',
          ibtn(T.newWorld, 'plus', { attrs: 'data-wd-act="new-world"' }) + ibtn(T.openFolder, 'folder', { variant: 'outline', attrs: 'data-wd-act="open-folder"' }))
        : emptyHtml('search', `No worlds match "${esc(st.sp.query.trim())}"`, 'Search looks at the world name, the file name and the playstyle.', clearSearchBtn());
    }
    const g = W.worldsRowsLayout(worlds.length, list.w, list.h);
    return `<div class="uix-wd-rows" style="height:${g.contentHeight}px">${worlds.map((w, i) => worldRow(w, g.rows[i], st.sp.selected === w.file)).join('')}</div>`;
  }
  if (kind === 'saved') {
    const servers = visibleServers(st);
    if (!servers.length) {
      return allServers(st).length === 0
        ? emptyHtml('server', 'No saved servers yet', 'Add a server by its address, pick one from the public list, or connect directly.',
          ibtn('Add server', 'plus', { attrs: 'data-wd-act="add"' }) + ibtn('Public servers', 'globe', { variant: 'outline', attrs: 'data-wd-act="browse"' }), esc(T.lanHint))
        : emptyHtml('search', `No servers match "${esc(st.mp.query.trim())}"`, 'Search looks at the server name and the address.', clearSearchBtn());
    }
    const g = W.worldsRowsLayout(servers.length, list.w, list.h);
    return `<div class="uix-wd-rows" style="height:${g.contentHeight}px">${servers.map((s, i) => savedRow(s, g.rows[i], st.mp.selected === s.index)).join('')}</div>`;
  }
  const L = W.WORLDS_LIST;
  if (st.pub.state === 'loading') {
    return `<div class="uix-wd-loading" aria-busy="true" style="gap:${L.rowGap}px;padding:${L.listPadding}px">${Array.from({ length: W.WORLDS_PUBLIC.loadingRows }, () => `<span class="uix-skeleton" style="height:${L.rowHeight}px"></span>`).join('')}</div>`;
  }
  if (st.pub.state === 'down') {
    const r = W.worldsRowsLayout(1, list.w, list.h).rows[0];
    const lay = W.worldsRowLayout(r.w, false);
    return `<div class="uix-wd-rows" style="height:${list.h - 2}px"><div class="uix-wd-row uix-wd-row--static is-error" data-uix-style="worlds.row.error" style="${px(r)}">`
      + `<span class="uix-wd-row__icon" data-uix-style="worlds.row.icon" style="${px(lay.icon)}">${icon('x-circle', { size: 20 })}</span>`
      + `<span class="uix-wd-row__text" style="${px({ ...lay.text, w: r.w - lay.text.x - 110 })}"><span class="uix-wd-row__name"><b>${T.masterDown}</b></span><span class="uix-wd-row__detail"><span>The public list could not be loaded. Saved servers and direct connect still work.</span></span></span>`
      + `<span style="right:10px;top:${(L.rowHeight - 30) / 2}px;height:30px;display:flex">${ibtn('Retry', 'refresh', { variant: 'outline', size: 'sm', attrs: 'data-wd-act="reload"' })}</span></div></div>`;
  }
  const rows = visiblePublic(st);
  if (!rows.length) {
    return emptyHtml('search', 'No server matches', 'Nothing matches the search and the filters.',
      ibtn('Reset search and filters', 'refresh', { variant: 'ghost', attrs: 'data-wd-act="reset-filters"' }));
  }
  const g = W.worldsRowsLayout(rows.length, list.w, list.h);
  return `<div class="uix-wd-rows" style="height:${g.contentHeight}px">${rows.map((e, i) => publicRow(e, g.rows[i], st.pub.selected === e.index)).join('')}</div>`;
}

function countText(st) {
  const kind = listKind(st);
  if (kind === 'sp') {
    const all = allWorlds(st).length;
    const shown = visibleWorlds(st).length;
    return shown === all ? `${all} ${all === 1 ? 'world' : 'worlds'}` : `${shown} of ${all} worlds`;
  }
  if (kind === 'saved') {
    const all = allServers(st).length;
    const shown = visibleServers(st).length;
    return shown === all ? `${all} ${all === 1 ? 'server' : 'servers'}` : `${shown} of ${all} servers`;
  }
  if (st.pub.state !== 'ready') return st.pub.state === 'loading' ? 'Loading public servers...' : '';
  const players = ORDERED.reduce((n, e) => n + e.players, 0);
  return `${players} players on ${ORDERED.length} servers total`;
}

// ---------- detail panel (public browser: vanilla GuiScreenPublicServerView, merged into the view) ----------

function detailInner(st) {
  const e = selectedPublic(st);
  if (!e) {
    const text = st.pub.state === 'loading' ? 'Loading the public server list...' : st.pub.state === 'down' ? 'No server details while the master server is unreachable.' : 'Select a server to see its description, playstyle, mods and version.';
    return `<div class="uix-wd-detail uix-wd-detail--none" data-uix-style="panel">${glyph('globe', 28)}<span>${text}</span></div>`;
  }
  const config = [e.password ? 'Password protected' : '', e.whitelisted ? 'Whitelisted players only' : ''].filter(Boolean).join(', ');
  const dl = (k, v) => `<dt>${k}</dt><dd>${v}</dd>`;
  const pw = e.password
    ? `<label class="uix-wd-detail__pw"><span>Password</span><input type="password" class="uix-input uix-input--sm" data-uix-style="input" aria-label="Server password" placeholder="Required to join" value="${esc(st.pub.password)}" data-wd-field="public-password"></label>`
    : '';
  return `<div class="uix-wd-detail" data-uix-style="panel"><b class="uix-wd-detail__name">${esc(e.name)}</b>${pw}<dl class="uix-wd-detail__list">`
    + dl('Description', e.desc ? esc(e.desc) : '<i>No description</i>')
    + dl('Playstyle', esc(e.playstyle))
    + dl('Online', `${e.players} / ${e.maxPlayers}`)
    + (config ? dl('Configuration', config) : '')
    + dl('Version', versionBadge(e.version))
    + dl(`Mods (${e.mods})`, `<span class="uix-wd-detail__mods">${esc(W.publicModsLine(e))}</span>`)
    + '</dl></div>';
}

// ---------- footer (utilities left, create + primary right) ----------

function footerInner(st, footer) {
  const B = W.WORLDS_BUTTONS;
  const kind = listKind(st);
  let left;
  let right;
  if (kind === 'sp') {
    const w = selectedWorld(st);
    const a = W.worldPrimaryAction(w);
    const label = { play: 'Play', readonly: 'Play', upgrade: 'Upgrade...', repair: 'Repair...' }[a] ?? 'Play';
    left = [[B.openFolderWidth, T.openFolder, 'folder', 'open-folder']];
    right = [
      [B.createWidth, ibtn(T.newWorld, 'plus', { variant: 'secondary', attrs: 'data-wd-act="new-world"' }), T.newWorld],
      [B.primaryWidth, ibtn(label, 'play', { disabled: !w || a === 'none', attrs: 'data-wd-act="primary"' }), label],
    ];
  } else if (kind === 'saved') {
    left = [[B.publicServersWidth, 'Public servers', 'globe', 'browse'], [B.directConnectWidth, 'Direct connect', 'plug', 'direct'],
      [W.WORLDS_WINDOW.iconButtonSize, '', 'external-link', 'guide', 'Guide: Host your own server (vintagestory.at/multiplayer)']];
    right = [
      [B.addServerWidth, ibtn('Add server', 'plus', { variant: 'secondary', attrs: 'data-wd-act="add"' }), 'Add server'],
      [B.primaryWidth, ibtn('Join server', 'play', { disabled: !selectedServer(st), attrs: 'data-wd-act="primary"' }), 'Join server'],
    ];
  } else {
    const e = selectedPublic(st);
    left = [[B.saveServerWidth, 'Add to my servers', 'star', 'favorite', 'Add to Favorites (vanilla): saves name, address and the typed password', !e]];
    right = [[B.primaryWidth, ibtn('Join server', 'play', { disabled: !e, attrs: 'data-wd-act="primary"' }), 'Join server']];
  }
  // C# AddFooter: every design width is a minimum, grown to the label measured at the drawn font (UixRowFit.Grow); the footer squeezes
  // the right group only when it cannot hold it with the utilities collapsed.
  const leftWidths = left.map(([pref, label, iconName]) => (label ? rowGrow(pref, buttonWidth(label, !!iconName)) : pref));
  const rightRequired = right.map(([, , label]) => buttonWidth(label, true));
  const g = W.worldsFooterLayout(footer, leftWidths, rowGrow(right.map((b) => b[0]), rightRequired), rightRequired);
  const leftHtml = left.map(([, label, iconName, act, tip, disabled], i) => {
    const iconOnly = g.compact || !label;
    return `<div class="uix-wd-slot" style="${px(g.left[i])}">${ibtn(iconOnly ? '' : label, iconName, { variant: label ? 'outline' : 'ghost', disabled, tip: iconOnly ? tip || label : tip, attrs: `data-wd-act="${act}"` })}</div>`;
  }).join('');
  return leftHtml + right.map(([, html], i) => `<div class="uix-wd-slot" style="${px(g.right[i])}">${html}</div>`).join('');
}

// ---------- modals (worlds.scrim + dialog card) ----------

function modalShell(title, width, body, buttons, iconHtml = '') {
  const M = W.WORLDS_MODAL;
  return `<div class="uix-wd-modal" role="dialog" aria-modal="true" aria-label="${esc(title)}" data-uix-style="card.raised" style="width:${width}px;padding:${M.padding}px;gap:${M.rowGap}px">`
    + `<b class="uix-wd-modal__title">${iconHtml}${esc(title)}</b>${body}<div class="uix-wd-modal__buttons">${buttons}</div></div>`;
}

function formRow(label, control) {
  const M = W.WORLDS_MODAL;
  return `<div class="uix-wd-form__row" style="grid-template-columns:${M.labelWidth}px 1fr;min-height:${M.fieldHeight}px"><label>${label}</label>${control}</div>`;
}

function modalHtml(st) {
  const m = st.modal;
  if (!m) return '';
  const M = W.WORLDS_MODAL;
  const spacer = '<span class="uix-wd-modal__spacer"></span>';
  const v = m.values ?? {};
  const pwField = (value) => `<span class="uix-input-group uix-wd-pw" data-uix-style="input"><input type="${m.showPassword ? 'text' : 'password'}" aria-label="Server Password" placeholder="(if any)" value="${esc(value ?? '')}" data-wd-field="password">`
    + `<button type="button" class="uix-input-group__action" data-wd-act="eye" aria-label="${m.showPassword ? 'Hide' : 'Show'} password" data-tooltip="${m.showPassword ? 'Hide' : 'Show'} password">${icon('eye', { size: 14 })}</button></span>`;
  const hostField = (value, copy) => `<span class="uix-wd-form__host"><input class="uix-input" data-uix-style="input${m.error ? '.invalid' : ''}"${m.error ? ' aria-invalid="true"' : ''} aria-label="Host / IP Address" placeholder="play.example.org:42420" value="${esc(value ?? '')}" data-wd-field="host">`
    + (copy ? ibtn('', 'copy', { variant: 'outline', cls: 'uix-wd-copy', tip: 'Copies the server address to your clipboard', attrs: `data-wd-act="copy" style="width:${M.copyButtonSize}px;height:${M.copyButtonSize}px"` }) : '') + '</span>';
  const error = `<p class="uix-wd-form__error" data-uix-style="worlds.modal.error" role="alert">${m.error ? `${icon('x-circle', { size: 14 })}${esc(m.error)}` : ''}</p>`;
  let card = '';
  if (m.kind === 'add' || m.kind === 'edit') {
    const edit = m.kind === 'edit';
    const body = formRow('Server Name', `<input class="uix-input" data-uix-style="input" aria-label="Server Name" placeholder="(defaults to the address)" value="${esc(v.name ?? '')}" data-wd-field="name">`)
      + formRow('Host / IP Address', hostField(v.host, edit)) + formRow('Server Password', pwField(v.password)) + error;
    const buttons = edit
      ? ibtn('Cancel', '', { variant: 'outline', attrs: 'data-wd-act="modal-cancel"' }) + spacer
        + ibtn('Delete', 'trash', { variant: 'danger', attrs: 'data-wd-act="delete"' }) + ibtn('Save', '', { attrs: 'data-wd-act="save"' })
      : ibtn('Back', '', { variant: 'outline', attrs: 'data-wd-act="modal-cancel"' }) + spacer + ibtn('Create', 'plus', { attrs: 'data-wd-act="create"' });
    card = modalShell(edit ? 'Modify Server' : 'Add New Server', M.formWidth, body, buttons);
  } else if (m.kind === 'direct') {
    const body = formRow('Host / IP Address', hostField(v.host, false)) + formRow('Server Password', pwField(v.password))
      + `<p class="uix-wd-form__note">Connects once without saving the server (vanilla has no direct connect).</p>` + error;
    card = modalShell('Direct connect', M.formWidth, body,
      ibtn('Cancel', '', { variant: 'outline', attrs: 'data-wd-act="modal-cancel"' }) + spacer
      + ibtn('Save as server', 'plus', { variant: 'outline', attrs: 'data-wd-act="direct-save"' }) + ibtn('Connect', 'play', { attrs: 'data-wd-act="direct-connect"' }), glyph('plug', 18));
  } else if (m.kind === 'delete') {
    const s = allServers(st)[m.index];
    card = modalShell('Delete server', M.confirmWidth, `<p class="uix-wd-modal__text">Really delete server entry '${esc(s?.name ?? '')}'?</p>`,
      ibtn('Cancel', '', { variant: 'outline', attrs: 'data-wd-act="delete-cancel"' }) + spacer + ibtn('Delete', 'trash', { variant: 'danger', attrs: 'data-wd-act="delete-confirm"' }), icon('trash', { size: 18 }));
  } else if (m.kind === 'confirm') {
    const w = allWorlds(st).find((x) => x.file === m.file);
    const text = { repair: T.repairMsg, upgrade: T.upgradeMsg, readonly: T.readonlyMsg }[m.action];
    const buttons = m.action === 'readonly'
      ? spacer + ibtn('Ok', '', { attrs: 'data-wd-act="modal-cancel"' })
      : ibtn('Cancel', '', { variant: 'outline', attrs: 'data-wd-act="modal-cancel"' }) + spacer
        + ibtn(m.action === 'repair' ? 'Start in repair mode' : 'Upgrade and play', 'play', { attrs: 'data-wd-act="confirm-ok"' });
    card = modalShell(m.action === 'readonly' ? 'No write access' : m.action === 'repair' ? 'Repair world' : 'Upgrade world', M.confirmWidth,
      `<p class="uix-wd-modal__text"><b>${esc(w?.name ?? '')}</b>: ${esc(text)}</p>`, buttons, icon('alert-triangle', { size: 18 }));
  }
  return card;
}

// ---------- the window ----------

/** Title bar of the shell: title + close (Escape); the main-menu window is not movable (no Movable switch). */
function titleBarHtml(w) {
  const close = I.closeIconRect(w);
  const D = I.DIALOG_SHELL;
  return `<div class="uix-iface-titlebar" style="width:${w}px;height:${D.titleBarHeight}px">`
    + `<span class="uix-iface-titlebar__title" style="left:${I.TITLE_BAR.titlePaddingLeft}px;height:${D.titleBarHeight - 1}px;line-height:${D.titleBarHeight - 1}px">${T.title}</span>`
    + `<button type="button" class="uix-iface-titlebar__close" data-uix-style="button.close" style="${px(I.closeButtonRect(close))}" aria-label="Close (Escape)" title="Close (Escape): back to the home screen" data-wd-act="close">${icon('x', { size: 14 })}</button></div>`;
}

/** Singleplayer | Multiplayer: underline tabs on a hairline (mainmenu.worldtab / .active, inside the window: no strip panel). */
function tabsHtml(st, r, colors) {
  const M = I.MAIN_MENU;
  const items = [['sp', 'Singleplayer', 'user', allWorlds(st).length], ['mp', 'Multiplayer', 'globe', allServers(st).length]];
  // C# WorldsShellElement: each tab is its content measured at the drawn font (at least worldTabWidth), squeezed only when the
  // strip cannot hold them (UixWorldsWindowLayout.Tabs), so a heavier font weight widens the tab instead of cutting its label.
  const ty = lastTheme?.typography;
  const side = 3 * (lastTheme?.spacing.base ?? 4);
  const contents = items.map(([, label, , count]) => (ty
    ? W.worldsTabContentWidth(side, textWidth(label, 'button', ty.sizes.base), textWidth(String(count), 'button', ty.sizes.xs))
    : 0));
  const rects = W.worldsTabsLayout({ x: 0, y: 0, w: r.w, h: r.h }, contents);
  const tabs = items.map(([mode, label, iconName, count], i) => {
    const on = st.mode === mode;
    return `<button type="button" class="uix-mainmenu-tab" role="tab" aria-selected="${on}" data-uix-style="${on ? 'mainmenu.worldtab.active' : 'mainmenu.worldtab'}" data-wd-mode="${mode}" `
      + `style="left:${rects[i].x}px;top:0;width:${rects[i].w}px;height:${r.h}px;font-size:${M.worldTabFontSize}px">${ico(iconName, W.WORLDS_WINDOW.tabGlyphSize)}${label}<span class="uix-tab__count" data-uix-style="worlds.tab.count">${count}</span></button>`;
  }).join('');
  return `<div class="uix-wd-tabs" role="tablist" style="${px(r)};--mm-tab-text:${colors.tabText};--mm-tab-hover:${colors.tabHover};--mm-tab-active:${colors.tabActiveText};`
    + `--mm-tab-indicator:${colors.tabIndicator};--mm-ind:2px;--wd-hairline:${colors.stripBorder}">${tabs}</div>`;
}

function paneHtml(st, w, h) {
  const kind = listKind(st);
  const Wn = W.WORLDS_WINDOW;
  const extraHeight = kind === 'public' ? W.WORLDS_PUBLIC.filtersHeight : kind === 'saved' && st.dataset === 'offline' ? Wn.alertHeight : 0;
  const g = W.worldsPaneLayout(w, h, { extraHeight, detail: kind === 'public' });
  const isPub = kind === 'public';
  const tb = W.worldsToolbarLayout(g.toolbar, isPub
    ? { leadWidth: W.WORLDS_BUTTONS.backWidth, searchWidth: W.WORLDS_PUBLIC.searchWidth, trailingWidth: Wn.iconButtonSize }
    : {});
  const query = kind === 'sp' ? st.sp.query : kind === 'saved' ? st.mp.query : st.pub.query;
  const searchLabel = { sp: 'Search worlds', saved: 'Search your servers', public: 'Search public servers' }[kind];
  let html = '';
  if (isPub) html += `<div class="uix-wd-slot" style="${px(tb.lead)}">${ibtn('Your servers', 'chevron-left', { variant: 'ghost', attrs: 'data-wd-act="back"', tip: 'Back to your servers (Escape)' })}</div>`;
  html += `<div class="uix-wd-search" style="${px(tb.search)}" data-uix-style="input">${search({ label: searchLabel, placeholder: `${searchLabel}...`, value: esc(query) })}</div>`;
  html += `<span class="uix-wd-count" data-wd-count style="${px(tb.count)}">${countText(st)}</span>`;
  if (isPub) {
    html += `<div class="uix-wd-slot" style="${px(tb.trailing)}">${ibtn('', 'refresh', { variant: 'ghost', tip: 'Reload the list (new; vanilla reloads when the screen is reopened)', attrs: 'data-wd-act="reload"' })}</div>`;
  } else {
    const opts = kind === 'sp' ? SP_SORT : MP_SORT;
    const value = kind === 'sp' ? st.sp.sort : st.mp.sort;
    html += `<div class="uix-wd-sort" style="${px(tb.trailing)}" data-uix-style="dropdown" title="Sort">${select({ label: kind === 'sp' ? 'Sort worlds' : 'Sort servers', options: opts.map(([v, label]) => ({ value: v, label })), value })}</div>`;
  }
  if (extraHeight && kind === 'saved') {
    html += `<div class="uix-alert uix-wd-alert" data-tone="warning" role="status" data-uix-style="alert.warning" style="${px(g.extra)}">${glyph('wifi-off', 18)}<p class="uix-alert__title">${T.offline}</p></div>`;
  }
  if (isPub) {
    const F = st.pub.filters;
    html += `<div class="uix-wd-filters" style="${px(g.extra)}"><span class="uix-wd-filters__label">Show</span>`
      + FILTERS.map(([key, label]) => `<button type="button" class="uix-chip" aria-pressed="${F[key]}" data-uix-style="${F[key] ? 'chip.selected' : 'chip'}" data-wd-filter="${key}"${st.pub.state !== 'ready' ? ' disabled' : ''}>${F[key] ? icon('check') : ''}${label}</button>`).join('')
      + '</div>';
  }
  const listLabel = { sp: 'Worlds', saved: 'Your servers', public: 'Public servers' }[kind];
  html += `<div class="uix-wd-list" role="listbox" tabindex="0" aria-label="${listLabel}" data-uix-style="worlds.list" data-wd-list="${kind}" data-w="${g.list.w}" data-h="${g.list.h}" style="${px(g.list)};padding:0">${listInner(st, g.list)}</div>`;
  if (isPub) html += `<div class="uix-wd-slot" data-wd-detail style="${px(g.detail)}">${detailInner(st)}</div>`;
  html += `<div class="uix-wd-footer" data-wd-footer data-x="${g.footer.x}" data-y="${g.footer.y}" data-fw="${g.footer.w}" data-fh="${g.footer.h}" style="left:0;top:0;width:0;height:0">${footerInner(st, g.footer)}</div>`;
  return `<div class="uix-wd-pane" style="left:0;top:0;width:${w}px;height:${h}px">${html}</div>`;
}

/** The whole window (GUI units). */
function windowHtml(theme, st, w, h) {
  const shell = W.worldsShellLayout(w, h);
  const colors = I.mainMenuColors(theme);
  const D = I.DIALOG_SHELL;
  const modal = modalHtml(st);
  const label = st.mode === 'sp' ? 'Singleplayer' : st.view === 'public' ? 'Multiplayer, public servers' : 'Multiplayer, your servers';
  return `<div class="uix-iface-window uix-worlds" data-uix-style="card" data-wd="${st.id}" data-w="${w}" data-h="${h}" tabindex="-1" aria-label="Worlds window: ${label}" style="width:${w}px;height:${h}px;${styleVars()}">`
    + titleBarHtml(w) + tabsHtml(st, shell.tabs, colors) + paneHtml(st, w, h)
    + (modal ? `<div class="uix-wd-scrim" data-uix-style="worlds.scrim" style="left:0;top:${D.titleBarHeight}px;width:${w}px;height:${h - D.titleBarHeight}px">${modal}</div>` : '')
    + `<div class="uix-wd-tip" data-uix-style="worlds.tooltip" data-wd-tip hidden></div></div>`;
}

// ---------- main-menu context frame ----------

const SIZES = [
  { w: 1280, h: 720, scale: 1, label: '1280 x 720' },
  { w: 1920, h: 1080, scale: 1, label: '1920 x 1080' },
  { w: 1920, h: 1080, scale: 2, label: '1920 x 1080, GUI scale 2' },
  { w: 2560, h: 1440, scale: 2, label: '2560 x 1440, GUI scale 2' },
];
const SIDEBAR = 303; // vanilla sidebar width (BetterMods' 303 px maths); only the button column is drawn
const BUTTON_H = 44; // ornate Md
const LOGO_ASPECT = 2322 / 1187;
const MENU_BUTTONS = [['Worlds', 'worlds'], ['Settings', 'settings'], ['Mods', 'mods'], ['Quit', 'quit']];

let ctxSize = 0;
let ctxDataset = 'sample';
/** Window rects of every rendered window id (GUI units), so a re-render keeps the size. */
const sizes = new Map();

function contextFrame(theme) {
  const size = SIZES[ctxSize];
  const s = size.scale;
  const lay = I.mainMenuScreen(size.w, size.h, s, SIDEBAR * s, MENU_BUTTONS.length, BUTTON_H, LOGO_ASPECT);
  const screenColors = I.mainMenuScreenColors(theme);
  const colors = I.mainMenuColors(theme);
  const win = W.worldsWindowRect(size.w, size.h, s, SIDEBAR * s, lay.bar.h);
  const st = instance('ctx');
  st.dataset = ctxDataset;
  sizes.set('ctx', { w: win.w, h: win.h });
  const buttons = MENU_BUTTONS.map(([label, key], i) => `<div class="uix-mainmenu__btn" style="${px(lay.buttons[i])};--mm-s:${s}">`
    + ornateBtn(label, { palette: 'adventure', size: 'md', cls: key === 'worlds' ? 'is-active' : '', attrs: `data-uix-style="button.ornate.adventure" data-report="Main menu: ${label} (not this section's)"` })
    + '</div>').join('');
  const bar = `<div class="uix-mainmenu__bar" data-uix-style="mainmenu.bar" style="${px(lay.bar)};${I.mainMenuBarStyle(s, screenColors)}">`
    + `<span class="uix-mainmenu__account" data-uix-style="mainmenu.footer" style="color:${colors.footer}">Logged in as <b>Tobias</b></span><span class="uix-mainmenu__quote"></span><span class="uix-mainmenu__version">v${CLIENT_VERSION}</span></div>`;
  const fit = Math.min(1, 1180 / size.w);
  const host = `<div class="uix-wd-ctx__win" data-wd-host="ctx" style="left:${win.x * s}px;top:${win.y * s}px;transform:scale(${s})">${windowHtml(theme, st, win.w, win.h)}</div>`;
  const screen = `<div class="uix-mainmenu" style="width:${size.w}px;height:${size.h}px;transform:scale(${fit});${ornateShadowVars(theme)}">${buttons}${host}${bar}</div>`;
  const pills = (items, cur, attr) => `<div class="uix-tabs uix-tabs--pill"><div class="uix-tabs__list" role="tablist">`
    + items.map(([v, label]) => `<button type="button" class="uix-tab" role="tab" aria-selected="${v === cur}" ${attr}="${v}">${label}</button>`).join('') + '</div></div>';
  const caption = `Worlds window on the main menu at ${size.label}: ${win.w} x ${win.h} GUI units (${Math.round(win.w * s)} x ${Math.round(win.h * s)} px). `
    + 'Switch Singleplayer / Multiplayer, search, sort, click a row to select, double-click / Enter / the row button / the footer button to play or join, '
    + "the pen (vanilla's right box) to edit; Public servers opens the browser (Escape or Your servers goes back); Escape or X closes";
  return `<figure class="uix-iface-item uix-wd-ctx"><figcaption>${caption}</figcaption>`
    + `<div class="uix-wd-ctx__bar">${pills(SIZES.map((z, i) => [String(i), z.label]), String(ctxSize), 'data-wd-size')}${pills(DATASET_LABELS, ctxDataset, 'data-wd-dataset')}</div>`
    + `<div class="uix-mainmenu-frame uix-wd-ctx__frame" data-w="${size.w}" data-h="${size.h}" style="width:${size.w * fit}px;height:${size.h * fit}px">${screen}</div></figure>`;
}

// ---------- fixed state galleries (1:1) ----------

/** The gallery windows use the window size of a 1280 x 720 screen at GUI scale 1.25 (673 x 496 GUI units). */
function demoSize() {
  const s = 1.25;
  const r = W.worldsWindowRect(1280, 720, s, SIDEBAR * s, I.MAIN_MENU_SCREEN.barHeight * s);
  return { w: r.w, h: r.h };
}

function demo(theme, id, caption, init) {
  const { w, h } = demoSize();
  const st = instance(id, init);
  sizes.set(id, { w, h });
  return `<figure class="uix-iface-item"><figcaption>${caption}</figcaption><div class="uix-wd-demo" data-wd-host="${id}" style="width:${w}px;height:${h}px">${windowHtml(theme, st, w, h)}</div></figure>`;
}

/** The theme of the last render (the view re-renders on a theme change). */
let lastTheme = null;

export function worldsSection(theme) {
  lastTheme = theme;
  const { w, h } = demoSize();
  const Wn = W.WORLDS_WINDOW;
  const L = W.WORLDS_LIST;
  const editServer = { name: SAVED[2].name, host: 'rustbound.example.org:99999', password: '' };
  const note = 'Main menu round 2 (FEAT-0061, approved; C#: GuiScreenUixWorlds behind ReplaceMainMenuWorlds, needs the menu UixRuntime, else vanilla screens + tab strip): Singleplayer and Multiplayer world selection merged into ONE Worlds window (replaces the separate Singleplayer / Multiplayer screens and the tab strip above them). The window remembers the mode and both sorts (ModConfig/betteruix-worlds.json). '
    + `One shell (compact title bar "Worlds" + close = Escape; Singleplayer | Multiplayer underline tabs with counts: mainmenu.worldtab / .active), one size policy (${Wn.minWidth}-${Wn.maxWidth} x ${Wn.minHeight}-${Wn.maxHeight}, centred right of the button column above the bar, ${Wn.screenMargin} clear; 1920 x 1080 at GUI scale 2 gives 609 x 460). `
    + `Every mode has the same toolbar (search, count, sort), the same list well (worlds.list) with one ${L.rowHeight} px row design (worlds.row / .selected / .error, icon well worlds.row.icon: playstyle glyph or server monogram; name + badges, detail line, row play / join button, the pen in vanilla's ${L.editZoneWidth} px right box) and the same footer (utilities left, collapsing to icon buttons when narrow; create + primary right). `
    + 'Same interaction everywhere: click selects, double-click / Enter / row button / footer primary plays or joins, Up / Down move, Delete asks to delete a saved server, Escape closes the top layer. Same empty states (worlds.empty) and one modal pattern (worlds.scrim + dialog) for Add / Modify / Delete server, Direct connect and the singleplayer repair / upgrade / no-write-access prompts ("in use" worlds only get the message). Saved servers are not matched against the public list. '
    + `Singleplayer keeps vanilla's hover text + BetterMods' block (worlds.tooltip), Open Saves Folder, Create New World, the pen (GuiScreenSingleplayerModify). Multiplayer keeps saved servers (add / modify / delete), join, the public browser (list | detail, search, the four filters as chips, password, Add to Favorites), the hosting guide, offline mode and the master-server-down state. Galleries at ${w} x ${h} (1280 x 720, GUI scale 1.25). Only reports what the game would do.`;
  const spRow = `<div class="uix-iface-row"><h4 class="uix-wd-gallery-title">Singleplayer states</h4>`
    + demo(theme, 'sp-hover', 'Hover text (pinned on Copper Hills; BetterMods block at the bottom)', { sp: { pinned: 'Copper Hills.vcdbs' } })
    + demo(theme, 'sp-selected', 'Selected (Rivermouth): Play enabled; the error and warning rows', { sp: { selected: 'Rivermouth.vcdbs' } })
    + demo(theme, 'sp-empty', 'Empty: no saves (Create New World, Open Saves Folder)', { dataset: 'empty' })
    + demo(theme, 'sp-many', `Many worlds (${MANY.length}, scrolls), sorted by Name`, { dataset: 'many', sp: { sort: 'name', selected: 'Hollowmere.vcdbs' } })
    + demo(theme, 'sp-repair', 'Repair prompt (vanilla confirm, here as the shared modal)', { sp: { selected: 'island-backup.vcdbs' }, modal: { kind: 'confirm', action: 'repair', file: 'island-backup.vcdbs' } })
    + '</div>';
  const mpRow = `<div class="uix-iface-row"><h4 class="uix-wd-gallery-title">Multiplayer states</h4>`
    + demo(theme, 'mp-saved', 'Your servers: selected (Join enabled), hover shows the row join button', { mode: 'mp', mp: { selected: 1 } })
    + demo(theme, 'mp-empty', 'Your servers: empty', { mode: 'mp', dataset: 'empty' })
    + demo(theme, 'mp-offline', 'Offline mode (vanilla offlinemultiplayerwarning)', { mode: 'mp', dataset: 'offline', mp: { selected: 3 } })
    + demo(theme, 'mp-add', 'Add New Server (modal)', { mode: 'mp', modal: { kind: 'add', values: {} } })
    + demo(theme, 'mp-edit', 'Modify Server with vanilla\'s error line', { mode: 'mp', mp: { selected: 2 }, modal: { kind: 'edit', index: 2, values: editServer, error: W.serverHostError(editServer.host) } })
    + demo(theme, 'mp-delete', 'Delete confirmation', { mode: 'mp', mp: { selected: 2 }, modal: { kind: 'delete', index: 2 } })
    + demo(theme, 'mp-direct', 'Direct connect (new)', { mode: 'mp', modal: { kind: 'direct', values: { host: 'play.example.org:42420' } } })
    + demo(theme, 'pub-loading', 'Public servers: loading', { mode: 'mp', view: 'public', pub: { state: 'loading', pinLoading: true } })
    + demo(theme, 'pub-ready', 'Public servers: selected (password field), Whitelisted hidden', { mode: 'mp', view: 'public', pub: { selected: 3, filters: { openForAll: true, password: true, whitelisted: false, modded: true } } })
    + demo(theme, 'pub-down', 'Public servers: master server down', { mode: 'mp', view: 'public', pub: { state: 'down' } })
    + '</div>';
  const body = `<div class="uix-iface-row" data-wd-ctx-root>${contextFrame(theme)}</div>${spRow}${mpRow}`;
  return section('Worlds window (main menu round 2, merged Singleplayer + Multiplayer mock)', note, body);
}

/**
 * The welcome-screen mock's Worlds state (views/interfaces.js "Main menu welcome screen"): this window at its main-menu rect
 * (UixWorldsWindowLayout.WindowRect right of the button column, above the bar), instance 'mm' (remembers the mode and the
 * sorts like the game). size = { w, h, scale, sidebarW, barH } in screen pixels.
 */
export function worldsWelcomeScreen(theme, { w, h, scale, sidebarW, barH }) {
  if (theme) lastTheme = theme;
  const s = safeScale(scale);
  const win = W.worldsWindowRect(w, h, s, sidebarW, barH);
  const st = instance('mm');
  sizes.set('mm', { w: win.w, h: win.h });
  // The welcome mock inserts this HTML itself: bring the widgets (search, sort) to life and start the public list's load.
  setTimeout(() => {
    const host = document.querySelector('[data-wd-host="mm"]');
    if (!host) return;
    initWidgets(host);
    afterRender('mm');
    document.fonts?.ready.then(() => relayout(host));
  }, 0);
  return `<div class="uix-wd-ctx__win" data-wd-host="mm" style="left:${win.x * s}px;top:${win.y * s}px;transform:scale(${s})">${windowHtml(lastTheme ?? theme, st, win.w, win.h)}</div>`;
}

// ---------- behaviour ----------

const reports = { fn: () => {} };
const say = (msg) => reports.fn(`Worlds: ${msg} (preview only)`);

/** Re-renders one window in its host and restores the focus (selector inside the window). */
function rerender(id, focus) {
  const st = instances.get(id);
  const host = document.querySelector(`[data-wd-host="${id}"]`);
  const size = sizes.get(id);
  if (!st || !host || !size || !lastTheme) return;
  hideTip(id, true);
  host.innerHTML = windowHtml(lastTheme, st, size.w, size.h);
  initWidgets(host);
  afterRender(id);
  const el = focus ? host.querySelector(focus) : null;
  if (el) {
    el.focus({ preventScroll: true });
    if (el.setSelectionRange && typeof el.value === 'string') el.setSelectionRange(el.value.length, el.value.length);
  }
}

/**
 * Lays a window out again in place once the theme's web fonts are loaded: the toolbar and footer button widths are measured at those
 * fonts (a first render before they load measures the fallback font). No focus moves (unlike rerender, nothing was interacted with): a
 * window the user already focused into keeps its layout until its next re-render, which measures again.
 */
function relayout(host) {
  const id = host.dataset.wdHost;
  const st = instances.get(id);
  const size = sizes.get(id);
  if (!host.isConnected || !st || !size || !lastTheme || host.contains(document.activeElement)) return;
  hideTip(id, true);
  host.innerHTML = windowHtml(lastTheme, st, size.w, size.h);
  initWidgets(host);
  afterRender(id);
}

/** After a render: keep the selection in view, pin the gallery tooltip, start the public list's (mock) load. */
function afterRender(id) {
  const st = instances.get(id);
  const win = document.querySelector(`[data-wd="${id}"]`);
  if (!st || !win) return;
  W.stackModalButtons(win.querySelector('.uix-wd-modal__buttons'));
  const list = win.querySelector('[data-wd-list]');
  const sel = list?.querySelector('.is-selected');
  if (sel) {
    // The page may hide the view while it loads (a hidden element loses its scroll offset): centre again once it has a size.
    const centre = () => { if (list.clientHeight && sel.offsetTop + sel.offsetHeight > list.scrollTop + list.clientHeight) list.scrollTop = Math.max(0, sel.offsetTop - list.clientHeight / 2 + sel.offsetHeight / 2); };
    centre();
    if (typeof ResizeObserver !== 'undefined') {
      const ro = new ResizeObserver(centre);
      ro.observe(list);
      ['pointerdown', 'wheel', 'keydown'].forEach((t) => list.addEventListener(t, () => ro.disconnect(), { once: true }));
    }
  }
  if (st.mode === 'sp' && st.sp.pinned) {
    const row = list?.querySelector(`[data-wd-row="${CSS.escape(st.sp.pinned)}"]`);
    if (row) {
      row.classList.add('is-hover');
      requestAnimationFrame(() => {
        const r = row.getBoundingClientRect();
        const k = scaleOf(win);
        showTip(id, allWorlds(st).find((x) => x.file === st.sp.pinned), r.left + 120 * k, r.top + 20 * k);
      });
    }
  }
  if (st.mode === 'mp' && st.view === 'public' && st.pub.state === 'loading' && !st.pub.pinLoading) {
    clearTimeout(st.timer);
    st.timer = setTimeout(() => {
      if (st.view !== 'public' || st.pub.state !== 'loading' || !document.querySelector(`[data-wd="${id}"]`)) return;
      st.pub.state = 'ready';
      rerender(id);
      say(`public list loaded: ${ORDERED.length} servers (GET ClientSettings.MasterserverUrl + "list")`);
    }, 900);
  }
}

// Hover text (singleplayer): follows the pointer after a short delay (vanilla AddHoverText); not over the row buttons, and never
// reaching into the rows' play / pen column (W.tooltipPlace), so the hovered and the selected row always show their play button.
const tipTimers = new Map();
const scaleOf = (win) => win.getBoundingClientRect().width / Number(win.dataset.w) || 1;

function placeTip(win, tip, clientX, clientY) {
  const r = win.getBoundingClientRect();
  const k = scaleOf(win);
  const play = win.querySelector('[data-wd-row] [data-wd-play]');
  const column = play ? (play.getBoundingClientRect().left - r.left) / k : Infinity;
  const { x, y } = W.tooltipPlace((clientX - r.left) / k, (clientY - r.top) / k, tip.offsetWidth, tip.offsetHeight,
    Number(win.dataset.w), Number(win.dataset.h), column);
  tip.style.left = `${x}px`;
  tip.style.top = `${y}px`;
}

function showTip(id, w, clientX, clientY) {
  const win = document.querySelector(`[data-wd="${id}"]`);
  const tip = win?.querySelector('[data-wd-tip]');
  if (!tip || !w) return;
  const html = tooltipHtml(w);
  // No content, no box (the C# window shows nothing rather than an empty panel).
  if (!html.trim()) { tip.hidden = true; return; }
  tip.innerHTML = html;
  tip.dataset.file = w.file;
  tip.hidden = false;
  placeTip(win, tip, clientX, clientY);
}

function hideTip(id, force = false) {
  clearTimeout(tipTimers.get(id));
  const st = instances.get(id);
  if (st?.sp.pinned && !force) return;
  const tip = document.querySelector(`[data-wd="${id}"] [data-wd-tip]`);
  if (tip) tip.hidden = true;
}

/** Selection without a re-render (keeps double-click on the same element): rows, footer, detail panel. */
function selectRow(id, key) {
  const st = instances.get(id);
  const win = document.querySelector(`[data-wd="${id}"]`);
  if (!st || !win) return;
  const kind = listKind(st);
  if (kind === 'sp') st.sp.selected = key;
  else if (kind === 'saved') st.mp.selected = key == null ? null : Number(key);
  else {
    const next = key == null ? null : Number(key);
    if (next !== st.pub.selected) st.pub.password = '';
    st.pub.selected = next;
  }
  win.querySelectorAll('[data-wd-row]').forEach((r) => {
    const on = r.dataset.wdRow === String(key);
    r.classList.toggle('is-selected', on);
    r.setAttribute('aria-selected', String(on));
    if (!r.classList.contains('is-error')) r.dataset.uixStyle = on ? 'worlds.row.selected' : 'worlds.row';
  });
  refreshParts(win, st);
}

/** Re-renders the parts that follow the list state: count, footer, detail panel. */
function refreshParts(win, st) {
  const footer = win.querySelector('[data-wd-footer]');
  if (footer) footer.innerHTML = footerInner(st, { x: Number(footer.dataset.x), y: Number(footer.dataset.y), w: Number(footer.dataset.fw), h: Number(footer.dataset.fh) });
  const detail = win.querySelector('[data-wd-detail]');
  if (detail) detail.innerHTML = detailInner(st);
  const count = win.querySelector('[data-wd-count]');
  if (count) count.textContent = countText(st);
}

/** Search typing: re-render the list, count, footer (the input keeps its focus). */
function refreshList(id) {
  const st = instances.get(id);
  const win = document.querySelector(`[data-wd="${id}"]`);
  const list = win?.querySelector('[data-wd-list]');
  if (!st || !list) return;
  hideTip(id, true);
  list.innerHTML = listInner(st, { w: Number(list.dataset.w), h: Number(list.dataset.h) });
  list.scrollTop = 0;
  refreshParts(win, st);
}

function openModal(id, modal, focus) {
  const st = instances.get(id);
  st.modal = modal;
  rerender(id, focus ?? '.uix-wd-modal input, .uix-wd-modal .uix-btn:last-child');
}

function closeModal(id) {
  const st = instances.get(id);
  st.modal = null;
  rerender(id, '[data-wd-list]');
}

/** The primary action of the selected (or given) row: play / repair / upgrade / message, or join. */
function primary(id, key) {
  const st = instances.get(id);
  const kind = listKind(st);
  if (kind === 'sp') {
    const w = key != null ? allWorlds(st).find((x) => x.file === key) : selectedWorld(st);
    if (!w) return;
    const a = W.worldPrimaryAction(w);
    if (a === 'play') say(`Play "${w.name}": ScreenManager.ConnectToSingleplayer (BetterMods: restart gate + profile check, may show its mismatch prompt)`);
    else if (a === 'none') say(`"${w.name}": chunk data too new, vanilla does nothing`);
    else openModal(id, { kind: 'confirm', action: a, file: w.file });
    return;
  }
  if (kind === 'saved') {
    const s = key != null ? allServers(st)[Number(key)] : selectedServer(st);
    if (s) say(`Join "${s.name}": ScreenManager.ConnectToMultiplayer("${s.host}", ${s.password ? '"(saved password)"' : 'null'}) (BetterMods restart gate runs)`);
    return;
  }
  const e = key != null ? ORDERED[Number(key)] : selectedPublic(st);
  if (!e) return;
  if (e.password && !st.pub.password) {
    const win = document.querySelector(`[data-wd="${id}"]`);
    win?.querySelector('[data-wd-field="public-password"]')?.focus();
    say(`"${e.name}" is password protected: type the password in the detail panel first (vanilla would connect and fail with "Password is invalid")`);
    return;
  }
  say(`Join "${e.name}": ScreenManager.ConnectToMultiplayer("${e.ip}", ${e.password ? '"(typed password)"' : 'null'})`);
}

function editRow(id, key) {
  const st = instances.get(id);
  if (st.mode === 'sp') {
    const w = allWorlds(st).find((x) => x.file === key);
    if (!w) return;
    if (W.worldEditAction(w) === 'readonly') openModal(id, { kind: 'confirm', action: 'readonly', file: w.file });
    else say(`edit "${w.name}": GuiScreenSingleplayerModify(${w.file}), vanilla screen: name, file name, seed, backup, delete, customize, repair`);
    return;
  }
  const i = Number(key);
  const s = allServers(st)[i];
  if (!s) return;
  st.mp.selected = i;
  openModal(id, { kind: 'edit', index: i, values: { name: s.name, host: s.host, password: s.password } });
}

/** Reads the modal's fields (the mock keeps typed values across re-renders). */
function modalValues(win) {
  const get = (f) => win.querySelector(`[data-wd-field="${f}"]`)?.value ?? '';
  return { name: get('name').trim(), host: get('host').trim(), password: get('password') };
}

function moveSelection(id, delta, toEnd = 0) {
  const st = instances.get(id);
  const kind = listKind(st);
  const keys = kind === 'sp' ? visibleWorlds(st).map((w) => w.file)
    : kind === 'saved' ? visibleServers(st).map((s) => String(s.index))
      : st.pub.state === 'ready' ? visiblePublic(st).map((e) => String(e.index)) : [];
  if (!keys.length) return;
  const cur = String(kind === 'sp' ? st.sp.selected : kind === 'saved' ? st.mp.selected : st.pub.selected);
  const i = keys.indexOf(cur);
  const next = toEnd ? (toEnd < 0 ? 0 : keys.length - 1) : Math.max(0, Math.min(keys.length - 1, i < 0 ? 0 : i + delta));
  selectRow(id, keys[next]);
  document.querySelector(`[data-wd="${id}"] [data-wd-list] .is-selected`)?.scrollIntoView({ block: 'nearest' });
}

function onAction(id, act, el) {
  const st = instances.get(id);
  const win = document.querySelector(`[data-wd="${id}"]`);
  switch (act) {
    case 'close': goHome(id, 'close, back to the home screen (same as Escape)'); break;
    case 'primary': primary(id); break;
    case 'open-folder': say('Open Saves Folder: NetUtil.OpenUrlInBrowser(GamePaths.Saves)'); break;
    case 'new-world': say('Create New World: GuiScreenSingleplayerNewWorld (vanilla screen; BetterMods custom playstyles)'); break;
    case 'clear-search':
      if (st.mode === 'sp') st.sp.query = ''; else st.mp.query = '';
      rerender(id, '.uix-wd-search input');
      break;
    case 'browse':
      st.view = 'public';
      st.pub.state = 'loading';
      st.pub.selected = null;
      rerender(id, '[data-wd-list]');
      say('Public servers: GET ClientSettings.MasterserverUrl + "list" (loading)');
      break;
    case 'back': st.view = 'saved'; rerender(id, '[data-wd-list]'); say('back to your servers'); break;
    case 'reload': st.pub.state = 'loading'; st.pub.pinLoading = false; rerender(id); say('reload the public list'); break;
    case 'reset-filters':
      st.pub.query = '';
      Object.keys(st.pub.filters).forEach((k) => { st.pub.filters[k] = true; });
      rerender(id, '.uix-wd-search input');
      break;
    case 'guide': say('Guide: opens https://www.vintagestory.at/multiplayer in the browser (vanilla)'); break;
    case 'add': openModal(id, { kind: 'add', values: {} }); say('Add server: form over the list (vanilla GuiScreenMultiplayerNewServer)'); break;
    case 'direct': openModal(id, { kind: 'direct', values: {} }); break;
    case 'favorite': {
      const e = selectedPublic(st);
      if (e) say(`Add to Favorites: appends "${W.serializeServerEntry(e.name, e.ip, st.pub.password)}" to multiplayerservers`);
      break;
    }
    case 'eye': st.modal.values = modalValues(win); st.modal.showPassword = !st.modal.showPassword; rerender(id, '[data-wd-field="password"]'); break;
    case 'copy': say('copied the server address to the clipboard'); break;
    case 'modal-cancel': closeModal(id); break;
    case 'delete': st.modal = { kind: 'delete', index: st.modal.index, back: st.modal }; rerender(id, '.uix-wd-modal .uix-btn:last-child'); break;
    case 'delete-cancel': st.modal = st.modal.back ?? null; rerender(id, st.modal ? '.uix-wd-modal input' : '[data-wd-list]'); break;
    case 'delete-confirm': say(`deleted '${allServers(st)[st.modal.index]?.name}' from multiplayerservers (ClientSettings.Save; the sample keeps it)`); closeModal(id); break;
    case 'confirm-ok': {
      const w = allWorlds(st).find((x) => x.file === st.modal.file);
      say(st.modal.action === 'repair'
        ? `"${w?.name}": ScreenManager.ConnectToSingleplayer in repair mode`
        : `"${w?.name}": upgrade the file format, then ScreenManager.ConnectToSingleplayer`);
      closeModal(id);
      break;
    }
    case 'create': case 'save': case 'direct-connect': case 'direct-save': {
      const v = modalValues(win);
      const error = W.serverHostError(v.host);
      if (error) { st.modal = { ...st.modal, values: v, error }; rerender(id, '[data-wd-field="host"]'); say(`the form shows "${error}" and stays open (vanilla)`); break; }
      const name = v.name || v.host;
      if (act === 'direct-connect') say(`Direct connect: ScreenManager.ConnectToMultiplayer("${v.host}", ${v.password ? '"(typed)"' : 'null'}) without saving`);
      else if (act === 'save') say(`Save: rewrites multiplayerservers[${st.modal.index}] = "${W.serializeServerEntry(name, v.host, v.password)}" (ClientSettings.Save)`);
      else say(`appends "${W.serializeServerEntry(name, v.host, v.password)}" to multiplayerservers`);
      closeModal(id);
      break;
    }
    default: break;
  }
  void el;
}

function onEscape(id) {
  const st = instances.get(id);
  if (st.modal) {
    if (st.modal.kind === 'delete' && st.modal.back) onAction(id, 'delete-cancel');
    else closeModal(id);
    return;
  }
  if (st.mode === 'mp' && st.view === 'public') { onAction(id, 'back'); return; }
  goHome(id, 'Escape closes the Worlds window, back to the home screen');
}

/** Close / Escape: the welcome-screen mock goes home (its vanilla home-click zone); elsewhere only reported. */
function goHome(id, msg) {
  const screen = document.querySelector(`[data-wd="${id}"]`)?.closest('[data-mm-screen]');
  const home = screen?.querySelector('[data-mm-home]');
  if (home) home.click();
  else say(msg);
}

/** Wires every window (event delegation on the view root) and the context frame (size / data pills, fit to the row). */
export function wireWorlds(root, report) {
  const ctxRoot = root.querySelector('[data-wd-ctx-root]');
  if (!ctxRoot) return;
  reports.fn = report;
  const idOf = (el) => el.closest('[data-wd]')?.dataset.wd;

  const fit = () => {
    const frame = ctxRoot.querySelector('.uix-wd-ctx__frame');
    if (!frame) return;
    const w = Number(frame.dataset.w);
    const h = Number(frame.dataset.h);
    const k = Math.min(1, Math.max(0.2, ctxRoot.clientWidth / w));
    frame.style.width = `${w * k}px`;
    frame.style.height = `${h * k}px`;
    frame.firstElementChild.style.transform = `scale(${k})`;
  };
  const rerenderCtx = () => {
    if (!lastTheme) return;
    ctxRoot.innerHTML = contextFrame(lastTheme);
    initWidgets(ctxRoot);
    applyOrnateCapShift(ctxRoot);
    afterRender('ctx');
    fit();
  };

  root.addEventListener('click', (e) => {
    if (!e.target.closest('[data-wd-ctx-root], [data-wd]')) return;
    const size = e.target.closest('[data-wd-size]');
    const ds = e.target.closest('[data-wd-dataset]');
    if (size || ds) {
      if (size) ctxSize = Number(size.dataset.wdSize);
      if (ds) {
        ctxDataset = ds.dataset.wdDataset;
        const st = instances.get('ctx');
        if (st) {
          st.sp.selected = null; st.sp.query = ''; st.mp.selected = null; st.mp.query = ''; st.modal = null;
          if (ctxDataset === 'offline') { st.mode = 'mp'; st.view = 'saved'; }
        }
      }
      rerenderCtx();
      return;
    }
    const id = idOf(e.target);
    if (!id) return;
    const st = instances.get(id);
    const act = e.target.closest('[data-wd-act]');
    if (act && !act.disabled) { onAction(id, act.dataset.wdAct, act); return; }
    const mode = e.target.closest('[data-wd-mode]');
    if (mode) {
      if (st.mode !== mode.dataset.wdMode) {
        st.mode = mode.dataset.wdMode;
        st.modal = null;
        if (REMEMBERING.has(id)) { REMEMBERED.mode = st.mode; say(`mode ${st.mode === 'sp' ? 'Singleplayer' : 'Multiplayer'} remembered (ModConfig/betteruix-worlds.json)`); }
        rerender(id, `[data-wd-mode="${st.mode}"]`);
      }
      return;
    }
    const filter = e.target.closest('[data-wd-filter]');
    if (filter && !filter.disabled) {
      const k = filter.dataset.wdFilter;
      st.pub.filters[k] = !st.pub.filters[k];
      rerender(id, `[data-wd-filter="${k}"]`);
      say(`filter ${k}: ${st.pub.filters[k] ? 'shown' : 'hidden'} (vanilla stores it in ClientSettings.Show*Servers)`);
      return;
    }
    if (e.target.closest('.uix-wd-scrim') && !e.target.closest('.uix-wd-modal')) return; // the scrim blocks the window, like a modal
    const row = e.target.closest('[data-wd-row]');
    if (!row) return;
    const key = row.dataset.wdRow;
    if (e.target.closest('[data-wd-edit]')) { editRow(id, key); return; }
    selectRow(id, key);
    row.closest('[data-wd-list]')?.focus({ preventScroll: true });
    if (e.target.closest('[data-wd-play]')) primary(id, key);
  });

  root.addEventListener('dblclick', (e) => {
    const row = e.target.closest('[data-wd] [data-wd-row]');
    if (!row || e.target.closest('button')) return;
    primary(idOf(row), row.dataset.wdRow);
  });

  root.addEventListener('keydown', (e) => {
    const id = idOf(e.target);
    if (!id) return;
    const st = instances.get(id);
    if (e.key === 'Escape') {
      if (e.defaultPrevented) return; // the search field cleared itself first
      e.preventDefault();
      onEscape(id);
      return;
    }
    if (st.modal) {
      if (e.key === 'Enter' && e.target.matches('input')) {
        e.preventDefault();
        document.querySelector(`[data-wd="${id}"] .uix-wd-modal__buttons .uix-btn:last-child`)?.click();
      }
      return;
    }
    if (e.target.matches('[data-wd-field="public-password"]')) {
      if (e.key === 'Enter') { e.preventDefault(); primary(id); }
      return;
    }
    if (!e.target.matches('[data-wd-list]')) return;
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); moveSelection(id, e.key === 'ArrowDown' ? 1 : -1); }
    else if (e.key === 'Home' || e.key === 'End') { e.preventDefault(); moveSelection(id, 0, e.key === 'Home' ? -1 : 1); }
    else if (e.key === 'Enter') { e.preventDefault(); primary(id); }
    else if (e.key === 'Delete' && listKind(st) === 'saved' && st.mp.selected != null) { e.preventDefault(); openModal(id, { kind: 'delete', index: st.mp.selected }); }
  });

  root.addEventListener('input', (e) => {
    const id = idOf(e.target);
    if (!id) return;
    const st = instances.get(id);
    if (e.target.matches('[data-wd-field="public-password"]')) { st.pub.password = e.target.value; return; }
    if (!e.target.closest('.uix-wd-search')) return;
    const kind = listKind(st);
    if (kind === 'sp') st.sp.query = e.target.value;
    else if (kind === 'saved') st.mp.query = e.target.value;
    else st.pub.query = e.target.value;
    refreshList(id);
  });

  root.addEventListener('uix-change', (e) => {
    const sort = e.target.closest('.uix-wd-sort');
    const id = sort && idOf(sort);
    if (!id) return;
    const st = instances.get(id);
    const value = e.detail?.value;
    if (st.mode === 'sp') st.sp.sort = value ?? 'lastPlayed'; else st.mp.sort = value ?? 'savedOrder';
    if (REMEMBERING.has(id)) { REMEMBERED.spSort = st.sp.sort; REMEMBERED.mpSort = st.mp.sort; }
    refreshList(id);
    say(`sort by ${[...SP_SORT, ...MP_SORT].find(([k]) => k === value)?.[1]}${REMEMBERING.has(id) ? ' (remembered)' : ''}`);
  });

  // Hover text (singleplayer rows only).
  root.addEventListener('pointermove', (e) => {
    const list = e.target.closest('[data-wd-list="sp"]');
    if (!list) return;
    const id = idOf(list);
    const st = instances.get(id);
    if (st.sp.pinned || st.modal) return;
    const row = e.target.closest('[data-wd-row]');
    if (!row || e.target.closest('button')) { hideTip(id); return; }
    const win = list.closest('[data-wd]');
    const tip = win.querySelector('[data-wd-tip]');
    if (!tip.hidden && tip.dataset.file === row.dataset.wdRow) { placeTip(win, tip, e.clientX, e.clientY); return; }
    hideTip(id);
    const { clientX, clientY } = e;
    const w = allWorlds(st).find((x) => x.file === row.dataset.wdRow);
    tipTimers.set(id, setTimeout(() => showTip(id, w, clientX, clientY), W.WORLDS_TOOLTIP.showDelayMs));
  });
  root.addEventListener('pointerout', (e) => {
    const list = e.target.closest('[data-wd-list="sp"]');
    if (list && !list.contains(e.relatedTarget)) hideTip(idOf(list));
  });
  root.addEventListener('scroll', (e) => {
    if (e.target instanceof Element && e.target.matches('[data-wd-list="sp"]')) hideTip(idOf(e.target));
  }, true);

  instances.forEach((_, id) => afterRender(id));
  document.fonts?.ready.then(() => {
    if (root.isConnected) root.querySelectorAll('[data-wd-host]').forEach(relayout);
  });
  applyOrnateCapShift(ctxRoot);
  loadOrnatePalettes().then(() => { if (root.isConnected) applyOrnateCapShift(ctxRoot); }).catch(() => {});
  fit();
  if (typeof ResizeObserver !== 'undefined') new ResizeObserver(fit).observe(ctxRoot);
}
