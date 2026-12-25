// BetterMods' popups and screens restyled by BetterUIX (main menu round 3; C#: BetterUIX/Vanilla/MainMenu/ModsScreen/BetterModsPopups.cs, BetterModsControls.cs, BetterModsBrowser.cs).
// Every screen BetterMods opens on the main menu, in the BetterUIX look of the Mods / Worlds windows: one modal pattern (the frozen
// parent screen behind bettermods.scrim + a dialog card) for BetterMods' question screens, the window card with a header row for its
// two big screens (config editor, mod DB browser). All texts are BetterMods' own wording; geometry comes from
// js/mainmenu-bettermods-consts.js (BetterMods' numbers: the restyle is paint-only). Sample data only; nothing is saved.

import { btn, esc, icon, number, section, select, slider } from './_html.js';
import { initWidgets } from '../widgets/index.js';
import { applyOrnateCapShift, loadOrnatePalettes, ornateBtn, ornateShadowVars } from '../ornate.js';
import * as I from '../interfaces.js';
import { modsWindowRect } from '../mainmenu-mods-consts.js';
import { centerUnscaled } from '../pixel.js';
import {
  BM_BROWSER, BM_EDITOR, BM_MOCK, BM_POPUP, BM_STYLE, BM_TEXT, BROWSER_DEFAULT_SORT, BROWSER_SORTS, browserCountText, browserFilter,
  BROWSER_CLEAR_WIDTH, browserFacetLayout, browserLayout, browserPageCount, browserPageSize, browserPageText, browserSort, browserTocWidth, confirmButtons, confirmDialogWidth,
  editorColumns, editorSize, isTaggedFor, mismatchBody, mismatchButtons, mismatchDialogWidth, mismatchHeadline, popupBodyMaxHeight,
  popupBodyWidth, popupButtonWidth, popupKind, promptDialogWidth, rangeLine, releaseLabel,
} from '../mainmenu-bettermods-consts.js';

const CSS_HREF = new URL('../../css/mainmenu-bettermods.css', import.meta.url).href;
if (typeof document !== 'undefined' && !document.querySelector('link[data-bmp-css]')) {
  const link = document.createElement('link');
  link.rel = 'stylesheet';
  link.href = CSS_HREF;
  link.dataset.bmpCss = '';
  document.head.append(link);
}

const GAME = '1.22.7';
const W = BM_MOCK.screenWidth;
const H = BM_MOCK.screenHeight;
const MENU_BUTTONS = [['Worlds', 'worlds'], ['Settings', 'settings'], ['Mods', 'mods'], ['Quit', 'quit']];
const LOGO_ASPECT = 2322 / 1187;

// ---------- sample data ----------

const PROFILES = [
  { id: 'p1', name: 'Profile 1' }, { id: 'p2', name: 'Modded survival' }, { id: 'p3', name: 'Creative build' },
];

/** BetterMods' confirm questions (GuiScreenBetterModsConfirm), wording as BetterMods builds it; parent = the screen underneath. */
const CONFIRMS = {
  openpage: { label: 'Open mod page', parent: 'Mods', title: 'Open mod page', confirm: 'Open', extra: 'Always trust mods.vintagestory.at',
    body: 'Open this mod page in your browser?\n\nhttps://mods.vintagestory.at/carrycapacity\n\n<font opacity="0.6">Always trust mods.vintagestory.at opens mod pages on mods.vintagestory.at without asking from now on. Remove it from TrustedLinkHosts in bettermods.json to undo.</font>' },
  older: { label: 'Older-game release', parent: 'Mods', title: 'Install a release made for 1.22.6?', confirm: 'Install',
    body: '<strong>A Culinary Artillery 1.2.5</strong> is tagged for game version <strong>1.22.6</strong>, not for 1.22.7. It has not been marked as tested on this version and may not work.\n\nOnly the profile you are viewing switches to it; every other profile keeps the version it has. The installed version stays on disk.\n\nInstall it anyway?' },
  queued: { label: 'Queued installs', parent: 'Mods', title: 'Install queued mods', confirm: 'Install',
    body: 'Install the mods you queued from the in-game browser?\n\n- Primitive Survival 3.7.2\n- Butchering 1.9.0 <font opacity="0.6">(not tagged for 1.22.7)</font>\n- Xaero-style Minimap 2.1.4\n\nEach is added to the profile you are viewing (switched on); every other profile keeps what it has. Releases not tagged for your game version may not work.' },
  deps: { label: 'Fix dependencies', parent: 'Mods', title: 'Install releases made for 1.22.6?', confirm: 'Install',
    body: '<strong>expandedfoods</strong> needs a dependency that has no suitable release for game version 1.22.7. The newest releases for 1.22.6 would work:\n\n  - aculinaryartillery 1.2.5 (needs 1.2.5 or newer)\n\nAlso installed either way (made for 1.22.7): vsimgui 1.1.6\n\nThey are tagged for 1.22.6 and untested on 1.22.7. Install them anyway? Only this profile will use them.' },
  comments: { label: 'Remove comments', parent: 'Settings: Carry Capacity', title: 'Remove comments?', confirm: 'Save',
    body: 'Saving will remove 3 comments from this file.\n\nThe game\'s JSON reader cannot keep a comment that sits between settings. Every value, and comments inside lists, are kept.' },
  replace: { label: 'Replace playstyle', parent: 'Create New World', title: 'Replace playstyle?', confirm: 'Replace',
    body: 'A playstyle named <strong>Hard winters</strong> is already saved as hard-winters.json.\n\nReplace it with the current settings?' },
  delete: { label: 'Delete playstyle', parent: 'Create New World', title: 'Delete playstyle', confirm: 'Delete',
    body: 'Delete the playstyle <strong>Hard winters</strong>?\n\nThis deletes hard-winters.json from the Playstyles folder and cannot be undone. Worlds already created with it are not affected.' },
  message: { label: 'Message (OK)', parent: 'Mods', title: 'Cannot import profile', cancel: 'OK', onlyCancel: true,
    body: 'The clipboard holds more than 256 KB of text, which is not a BetterMods profile. Copy the whole exported profile (it starts with {) and try again.' },
  restart: { label: 'Restart the game', parent: 'Mods', title: 'Restart the game', confirm: 'Quit game', cancel: 'Back',
    body: 'BetterMods changed from 1.2.6 to 1.2.7. Restart the game before loading a world. Quit, then start it again the way you usually do (use the BetterMods shortcut if you have one).' },
  wait: { label: 'Please wait', parent: 'Worlds', title: 'Please wait', cancel: 'Back', onlyCancel: true,
    body: 'BetterMods is still working on a mod change. Wait for it to finish, then try again. The game may need a restart after that.' },
  picker: { label: 'Choose a profile', parent: 'Browse mods online', title: 'Choose a profile', confirm: 'Add to current',
    body: 'Which profile should <strong>Carry Capacity 1.10.0</strong> be added to?\n\nClick a profile below, or add it to the one you are viewing. Every other profile keeps what it has.\n\n<a href="bmprofile:p1">Profile 1</a>  <font opacity="0.6">(current)</font>\n<a href="bmprofile:p2">Modded survival</a>\n<a href="bmprofile:p3">Creative build</a>\n' },
};

const IMPORT_STEPS = [['chooser', 'Chooser'], ['name', 'Name'], ['plan', 'Plan'], ['result', 'Result']];
const IMPORT = {
  chooser: { title: 'Import profile', confirm: 'Paste from clipboard', extra: 'Open folder',
    body: 'Paste a profile someone shared with you, pick an exported file, or copy one of your profiles from another game version.\n\n'
      + '<strong>Files in ProfileExports</strong> (newest first):\n<a href="bmfile:0">modded-survival.json</a>  <font opacity="0.6">2026-12-04 21:14</font>\n'
      + '<a href="bmfile:1">friends-server-pack.json</a>  <font opacity="0.6">2026-11-28 18:02</font>\n<a href="bmfile:2">creative-build.json</a>  <font opacity="0.6">2026-11-02 09:41</font>\n'
      + '\n\n<strong>From another game version</strong> (migrated into a copy for Vintage Story 1.22; the original stays):\n<a href="bmstored:0">Hardcore 1.21</a>  <font opacity="0.6">Vintage Story 1.21</font>\n' },
  plan: { title: 'Import profile', confirm: 'Create and download',
    body: 'Create the profile <strong>Friends server pack</strong>?\n<font opacity="0.6">What we run on the Saturday server.</font>\n\n'
      + '<strong>Download from the Mod DB (3):</strong>\n- Primitive Survival 3.7.2\n- Butchering 1.9.0 <font opacity="0.6">(another version is installed)</font>\n- Xaero-style Minimap 2.1.4\n\n'
      + '<strong>Already installed (4):</strong> Carry Capacity, Config lib, Expanded Foods, A Culinary Artillery\n\n'
      + '<strong>Not available at that version (1):</strong> Hydrate or Diedrate 1.4.0\n<font opacity="0.6">The Mod DB cannot be asked for these versions; you will be offered the newest release instead.</font>\n\n'
      + '<strong>Off in the new profile (2)</strong> - installed here but not in the file: Better Ruins, Pixel Icons\n\n'
      + '<font opacity="0.6">Game mods and BetterMods stay as they are. Downloads are switched on in the new profile only; every other profile keeps what it has. The new profile is not applied - press Apply Profile when you want to use it.</font>' },
  result: { title: 'Some mods were not installed', confirm: 'Install latest', cancel: 'Close',
    body: 'Created <strong>Friends server pack</strong>. Not installed:\n\n- <a href="bmmod:hydrateordiedrate">Hydrate or Diedrate</a> 1.4.0 <font opacity="0.6">to</font> <strong>1.5.2</strong>\n'
      + '- <a href="bmmod:butchering">Butchering</a> 1.9.0 <font opacity="0.6">(download failed: timed out)</font> <font opacity="0.6">to</font> <strong>1.9.1</strong>\n\n'
      + '<font opacity="0.6">2 mods with unmet dependencies.</font>\n\n<font opacity="0.6">Install latest puts the release shown above into <strong>Friends server pack</strong> for each mod that has one; other profiles keep their versions. A release not tagged for your game version may not work.</font>' },
};

const MISMATCH = {
  missing: { label: 'Missing mods + switch', worldName: 'Riverbend', activeProfileName: 'Profile 1', suggestedProfileName: 'Modded survival',
    suggestedIsExact: true, exactMatchCount: 1, suggestedIsBound: true, recordedModCount: 14,
    missing: ['primitivesurvival@3.7.2', 'butchering@1.9.0', 'hydrateordiedrate@1.4.0'],
    differences: [{ modId: 'carrycapacity', world: '1.9.2', profile: '1.10.0' }], runningTag: '1.22', runningLabel: 'Vintage Story 1.22' },
  exact: { label: 'Exact match elsewhere', worldName: 'Creative flatlands', activeProfileName: 'Profile 1', suggestedProfileName: 'Creative build',
    suggestedIsExact: true, exactMatchCount: 2, suggestedIsBound: false, recordedModCount: 4, missing: [], differences: [], runningTag: '1.22', runningLabel: 'Vintage Story 1.22' },
  migrate: { label: 'Bound to a 1.21 profile', worldName: 'Old frontier', activeProfileName: 'Profile 1', recordedModCount: 11, missing: [], differences: [],
    otherVersionBoundName: 'Hardcore 1.21', otherVersionBoundLabel: 'Vintage Story 1.21', canMigrateBound: true, runningTag: '1.22', runningLabel: 'Vintage Story 1.22' },
  applied: { label: 'Mods set by a 1.21 profile', worldName: 'Island backup', activeProfileName: 'Profile 1', recordedModCount: 9, missing: [], differences: [],
    appliedOtherVersionName: 'Hardcore 1.21', appliedOtherVersionLabel: 'Vintage Story 1.21', runningTag: '1.22', runningLabel: 'Vintage Story 1.22' },
};

/** One mod's config files (ConfigFileGroup) with the edit state the mock keeps. */
const EDITOR_FILES = [
  { name: 'carrycapacity-client.json', declared: true, comments: 3, items: [
    { heading: 'Carrying', level: 0 },
    { key: 'allowChests', title: 'Allow picking up chests', control: 'switch', value: true, def: true, hover: 'Chests can be picked up with their contents (sneak + right click with empty hands).' },
    { key: 'speed', title: 'Walk speed while carrying', control: 'slider', value: 75, def: 80, min: 10, max: 100, step: 5, unit: '%', hover: 'Movement speed multiplier while something is on your back.' },
    { key: 'backSlots', title: 'Back slot count', control: 'number', value: 1, def: 1, min: 0, max: 4, hover: 'How many carried blocks fit on your back.' },
    { key: 'mode', title: 'Pick-up mode', control: 'dropdown', value: 'sneak', def: 'sneak', options: [['sneak', 'Sneak + right click'], ['hold', 'Hold right click'], ['key', 'Own hotkey']] },
    { heading: 'Interaction', level: 1 },
    { key: 'whitelist', title: 'Blocks that can always be carried, even when another mod forbids it', control: 'list', value: 'chest-east, basket, barrel', def: '', hover: 'Block codes, wildcards allowed.' },
    { key: 'dropSound', title: 'Drop sound', control: 'text', value: 'game:sounds/block/plank', def: 'game:sounds/block/plank' },
    { key: 'interactRange', title: 'Interact range', control: 'number', value: 7.5, def: 4.5, min: 1, max: 6, error: 'Must be at most 6' },
  ] },
  { name: 'carrycapacity-legacy.json', declared: false, comments: 0, items: [
    { key: 'Version', title: 'Version', control: 'number', value: 2 },
    { key: 'EnableLegacyBackpacks', title: 'EnableLegacyBackpacks', control: 'switch', value: false },
    { key: 'ExtraCarryables', title: 'ExtraCarryables', control: 'list', value: 'vessel-*, crate' },
  ] },
];

/** The mod DB list (ModListItem): stand-in names and authors, invented numbers. */
const DB = [
  { name: 'Carry Capacity', author: 'Ada Example', summary: 'Pick up chests, baskets and barrels with their contents and carry them on your back.', ids: ['carrycapacity'], side: 'both', type: 'mod', tags: ['Utility', 'QoL'], downloads: 1840211, follows: 9120, trending: 320, updated: 20261201, comments: 1210, compat: true, icon: 'grip', hue: 95 },
  { name: 'Primitive Survival', author: 'Kay Sample', summary: 'Fishing, traps, primitive tools and a whole lot of new survival content.', ids: ['primitivesurvival'], side: 'both', type: 'mod', tags: ['Content', 'Survival'], downloads: 2210400, follows: 11003, trending: 410, updated: 20261128, comments: 2014, compat: true, icon: 'leaf', hue: 120 },
  { name: 'Expanded Foods', author: 'Eve Fixture', summary: 'Over a hundred new foods, drinks and preserves with new cooking steps and equipment.', ids: ['expandedfoods'], side: 'both', type: 'mod', tags: ['Content', 'Food'], downloads: 1502300, follows: 8820, trending: 260, updated: 20261115, comments: 980, compat: true, icon: 'apple', hue: 0 },
  { name: 'Xaero-style Minimap', author: 'Lee Draft', summary: 'A minimap in the corner with waypoints, death markers and a cave mode.', ids: ['minimapplus'], side: 'client', type: 'mod', tags: ['Utility', 'Map'], downloads: 980400, follows: 5410, trending: 380, updated: 20261203, comments: 640, compat: true, icon: 'map', hue: 205 },
  { name: 'Butchering', author: 'Mo Outline', summary: 'Skin, butcher and hang your kills; hides and meat need processing.', ids: ['butchering'], side: 'both', type: 'mod', tags: ['Content', 'Survival'], downloads: 730900, follows: 4020, trending: 120, updated: 20261012, comments: 410, compat: false, icon: 'axe', hue: 15 },
  { name: 'Config lib', author: 'Dee Mock', summary: 'Library for mod configs with an in-game editor and server sync.', ids: ['configlib'], side: 'both', type: 'mod', tags: ['Library'], downloads: 1210000, follows: 3880, trending: 90, updated: 20261120, comments: 220, compat: true, icon: 'sliders', hue: 170 },
  { name: 'Status HUD Continued', author: 'Ivy Template', summary: 'Configurable HUD elements: time, weather, temperature, room and more.', ids: ['statushud'], side: 'client', type: 'mod', tags: ['Utility', 'HUD'], downloads: 660200, follows: 3011, trending: 140, updated: 20261202, comments: 330, compat: true, icon: 'clock', hue: 220 },
  { name: 'Better Ruins', author: 'Gil Draft', summary: 'Eighty new ruins, vaults and abandoned camps worth exploring.', ids: ['betterruins'], side: 'both', type: 'mod', tags: ['Content', 'Worldgen'], downloads: 890100, follows: 6720, trending: 300, updated: 20261110, comments: 520, compat: true, icon: 'home', hue: 40 },
  { name: 'Hydrate or Diedrate', author: 'Nia Specimen', summary: 'Thirst, water quality and wells. Keep your settlers hydrated.', ids: ['hydrateordiedrate'], side: 'both', type: 'mod', tags: ['Survival'], downloads: 402300, follows: 2900, trending: 210, updated: 20261030, comments: 270, compat: true, icon: 'droplet', hue: 200 },
  { name: 'Pixel Icons', author: 'Hal Outline', summary: 'Replaces item and block icons with hand-drawn pixel art.', ids: ['pixelicons'], side: 'client', type: 'theme', tags: ['Graphics'], downloads: 120400, follows: 990, trending: 40, updated: 20260502, comments: 66, compat: false, icon: 'star', hue: 280 },
  { name: 'Server Utilities', author: 'Jo Specimen', summary: 'Homes, back, spawn and random teleport commands for servers.', ids: ['serverutilities'], side: 'server', type: 'mod', tags: ['Server', 'Utility'], downloads: 540100, follows: 2100, trending: 70, updated: 20261105, comments: 180, compat: true, icon: 'settings', hue: 120 },
  { name: 'Wildcraft Fruits', author: 'Kay Sample', summary: 'Wild fruit trees, bushes and new foraging finds across all climates.', ids: ['wildcraftfruit'], side: 'both', type: 'mod', tags: ['Content', 'Food', 'Worldgen'], downloads: 760300, follows: 5003, trending: 230, updated: 20261124, comments: 390, compat: true, icon: 'leaf', hue: 60 },
  { name: 'Map Exporter', author: 'Lee Draft', summary: 'Exports your world map as a large PNG with a web viewer.', ids: [], side: 'client', type: 'externaltool', tags: ['Tools', 'Map'], downloads: 88000, follows: 410, trending: 12, updated: 20250911, comments: 31, compat: false, icon: 'download', hue: 0 },
  { name: 'Smithing Plus', author: 'Ola Stand-in', summary: 'Smithing recipes for bits, more anvil helpers and tool repair.', ids: ['smithingplus'], side: 'both', type: 'mod', tags: ['Content', 'Crafting'], downloads: 980700, follows: 6020, trending: 280, updated: 20261127, comments: 600, compat: true, icon: 'hammer', hue: 30 },
  { name: 'Ambient Sounds', author: 'Pip Example', summary: 'More birds, insects, wind and cave ambience, all volume-configurable.', ids: ['ambientsounds'], side: 'client', type: 'mod', tags: ['Audio'], downloads: 310300, follows: 1700, trending: 60, updated: 20261001, comments: 120, compat: true, icon: 'bell', hue: 300 },
];
const INSTALLED = new Set(['carrycapacity', 'expandedfoods', 'configlib', 'statushud', 'betterruins', 'pixelicons', 'serverutilities']);
const UPDATES = new Set(['configlib', 'statushud']);
const RELEASES = [
  { version: '1.10.0', tags: ['1.22.6', '1.22.5'] }, { version: '1.9.2', tags: ['1.22.7', '1.22.6'] }, { version: '1.9.1', tags: ['1.22.4'] },
  { version: '1.8.3', tags: ['1.21.6'] }, { version: '1.8.2-rc.1', tags: [] },
];
const DESC = [
  ['Features', ['Pick up chests, baskets, barrels and crates with everything inside. Sneak and right click with empty hands; the block goes on your back and slows you a little.', 'Place it again anywhere with sneak + right click. Works with most modded containers out of the box.']],
  ['Configuration', ['Every option lives in carrycapacity-client.json and can be edited from the Mods screen (Settings on the card).']],
  ['Compatibility', ['Tested on 1.22.6. Servers need the mod too (both sides).']],
  ['Changelog', ['1.10.0: new back slot option, interact range, legacy backpack import.', '1.9.2: fixed a crash with reed baskets.']],
];

const SCREENS = [
  ['confirm', 'Confirm questions'], ['import', 'Import profile'], ['prompt', 'Text prompt'], ['mismatch', 'Profile mismatch'],
  ['editor', 'Config editor'], ['browser', 'Mod DB browser'], ['panels', 'Mods-screen popups'],
];

// ---------- state ----------

function freshEditor() {
  return { file: 0, files: EDITOR_FILES.map((f) => ({ ...f, items: f.items.map((i) => ({ ...i })) })), status: null, tone: 'neutral', nested: false };
}
function freshBrowser() {
  return { view: 'list', search: '', sort: BROWSER_DEFAULT_SORT, side: '', type: '', tags: new Set(), installed: 'all', compat: false, page: 0, author: null, detail: null, version: '1.9.2', status: null, popup: null };
}
const state = {
  screen: 'confirm', backdrop: 'frozen', confirm: 'openpage', importStep: 'chooser', mismatch: 'missing',
  prompt: { name: 'Hard winters', desc: 'Long winters, scarce food.', error: '' }, importName: { name: 'Friends server pack', error: '' },
  editor: freshEditor(), browser: freshBrowser(), panel: 'normal',
};
let lastTheme = null;

// ---------- small builders ----------

const px = (r) => `left:${r.x}px;top:${r.y}px;width:${r.w}px;height:${r.h}px`;
const pill = (key, label, on, attr) => `<button type="button" class="uix-tab" role="tab" aria-selected="${on}" ${attr}="${key}">${esc(label)}</button>`;
const pills = (items, current, attr, cls = '') => `<div class="uix-tabs uix-tabs--pill uix-bmp-pills ${cls}"><div class="uix-tabs__list" role="tablist">${items.map(([k, l]) => pill(k, l, k === current, attr)).join('')}</div></div>`;
const measure = document.createElement('canvas').getContext('2d');
const inkWidth = (text) => { measure.font = '600 15px sans-serif'; return Math.ceil(measure.measureText(text).width); };

/** BetterMods' VTML subset (sample strings only): strong, font opacity, a href, newlines. */
export function vtml(s) {
  return esc(s)
    .replace(/&lt;strong&gt;/g, '<b>').replace(/&lt;\/strong&gt;/g, '</b>')
    .replace(/&lt;font opacity=&quot;0\.6&quot;&gt;/g, '<span class="uix-bmp-dim">').replace(/&lt;\/font&gt;/g, '</span>')
    .replace(/&lt;a href=&quot;([^&]*)&quot;&gt;/g, '<a href="#" class="uix-bmp-link" data-uix-style="bettermods.link" data-bmp-link="$1">').replace(/&lt;\/a&gt;/g, '</a>')
    .replace(/\n/g, '<br>');
}

function button(b, attrs = '') {
  const cls = b.variant === 'danger' ? 'button.danger' : b.variant === 'primary' ? 'button.primary' : 'button.outline';
  return btn(esc(b.label), { variant: b.variant, size: 'md', attrs: `data-uix-style="${cls}" data-bmp-btn="${esc(b.label)}" data-key="${b.key}" ${attrs}` });
}

/** The button row as BetterMods places it: left (Cancel), centre (profile mismatch Play), right (extra, then confirm). */
function buttonRow(buttons) {
  const group = (a) => buttons.filter((b) => b.align === a).map((b) => button(b)).join('');
  return `<div class="uix-bmp-buttons" style="height:${BM_POPUP.buttonRowHeight}px"><span>${group('left')}</span><span class="is-centre">${group('center')}</span><span class="is-right">${group('right')}</span></div>`;
}

function titleRow(title, height) {
  const k = popupKind(title);
  return `<div class="uix-bmp-title" data-tone="${k.tone}" style="height:${height}px;gap:${BM_POPUP.titleIconGap}px">${k.icon ? icon(k.icon, { size: BM_POPUP.titleIconSize }) : ''}<b>${esc(title)}</b></div>`;
}

/** The dialog card centred on the full window (BetterMods hides the sidebar and re-centres on the window: MenuLayout.Centre). */
function popupCard(contentW, inner, label) {
  const P = BM_POPUP;
  const outerW = contentW + 2 * P.dialogPadding;
  return `<div class="uix-bmp-dialog" role="dialog" aria-modal="true" aria-label="${esc(label)}" data-uix-style="bettermods.popup" data-bmp-dialog `
    + `style="width:${outerW}px;padding:${P.dialogPadding}px;left:${(W - outerW) / 2}px;top:50%">${inner}</div>`;
}

/** GuiScreenBetterModsConfirm in the BetterUIX look: title (icon by kind), scrolling body well, BetterMods' button row. */
function confirmPopup(c) {
  const P = BM_POPUP;
  const buttons = confirmButtons({ title: c.title, confirmLabel: c.confirm, extraLabel: c.extra, cancelLabel: c.cancel, onlyCancel: c.onlyCancel });
  const rowW = buttons.reduce((sum, b, i) => sum + popupButtonWidth(inkWidth(b.label)) + (i ? P.buttonSpacing : 0), 0);
  const w = confirmDialogWidth(W, 1, rowW);
  const inner = titleRow(c.title, P.titleHeight)
    + `<div class="uix-bmp-body uix-iface-inset" data-uix-style="bettermods.body" style="margin-top:${P.titleGap}px;max-height:${popupBodyMaxHeight(H, 1)}px">`
    + `<div class="uix-bmp-body__text" style="width:${popupBodyWidth(w)}px">${vtml(c.body)}</div></div>`
    + `<div style="height:${P.buttonGap}px"></div>${buttonRow(buttons)}`;
  return popupCard(w, inner, c.title);
}

/** GuiScreenBetterModsTextPrompt: title, intro, labelled inputs, error line (danger), Cancel | confirm. */
function promptPopup({ title, intro, nameLabel, name, descLabel, desc, confirm, error }) {
  const P = BM_POPUP;
  const w = promptDialogWidth(W, 1);
  const field = (label, value, key) => `<label class="uix-bmp-label" style="height:${P.promptLabelHeight}px">${esc(label)}</label>`
    + `<input class="uix-input uix-bmp-input" data-uix-style="input${key === 'name' && error ? '.invalid' : ''}"${key === 'name' && error ? ' aria-invalid="true"' : ''} style="height:${P.promptInputHeight}px" value="${esc(value)}" aria-label="${esc(label)}" data-bmp-field="${key}">`;
  const inner = titleRow(title, P.titleHeight)
    + (intro ? `<p class="uix-bmp-intro">${esc(intro)}</p>` : '')
    + field(nameLabel, name, 'name')
    + (descLabel ? `<div style="height:${P.promptFieldGap}px"></div>${field(descLabel, desc, 'desc')}` : '')
    + `<p class="uix-bmp-error" role="alert" style="height:${P.promptErrorHeight}px">${error ? `${icon('x-circle', { size: 14 })}${esc(error)}` : ''}</p>`
    + `<div style="height:${P.promptButtonGap}px"></div>`
    + buttonRow([{ key: 'bettermods-prompt-cancel', label: 'Cancel', align: 'left', variant: 'outline' }, { key: 'bettermods-prompt-ok', label: confirm, align: 'right', variant: 'primary' }]);
  return popupCard(w, inner, title);
}

function mismatchPopup(p) {
  const P = BM_POPUP;
  const w = mismatchDialogWidth(W, 1);
  const title = mismatchHeadline(p);
  const inner = titleRow(title, P.titleHeight)
    + `<div class="uix-bmp-body uix-iface-inset" data-uix-style="bettermods.body" style="margin-top:${P.titleGap}px;max-height:${popupBodyMaxHeight(H, 1)}px">`
    + `<div class="uix-bmp-body__text" style="width:${popupBodyWidth(w)}px">${vtml(mismatchBody(p))}</div></div>`
    + `<div style="height:${P.buttonGap}px"></div>${buttonRow(mismatchButtons(p))}`;
  return popupCard(w, inner, title);
}

// ---------- backdrops ----------

/** The menu column and the bottom bar (context only; shown under screens that keep ShowMainMenu, e.g. the mod DB browser). */
function menuColumn(active) {
  const lay = I.mainMenuScreen(W, H, 1, BM_BROWSER.sidebarWidth, MENU_BUTTONS.length, 44, LOGO_ASPECT);
  const sc = lastTheme ? I.mainMenuScreenColors(lastTheme) : { barFill: '#222', barBorder: '#444', barText: '#ccc' };
  const buttons = MENU_BUTTONS.map(([label, key], i) => `<div class="uix-mainmenu__btn" style="${px(lay.buttons[i])};--mm-s:1">`
    + ornateBtn(label, { palette: 'adventure', size: 'md', cls: key === active ? 'is-active' : '', attrs: `data-uix-style="button.ornate.adventure" data-bmp-ctx="Main menu: ${label}"` }) + '</div>').join('');
  return buttons + `<div class="uix-mainmenu__bar" data-uix-style="mainmenu.bar" style="${px(lay.bar)};${I.mainMenuBarStyle(1, sc)}">`
    + '<span class="uix-mainmenu__account">Logged in as <b>Tobias</b></span><span class="uix-mainmenu__quote"></span><span class="uix-mainmenu__version">v1.22.7</span></div>';
}

/** The parent screen, frozen (painted, not interactive) under the scrim: a skeleton of the Mods / Worlds window. */
function ghostWindow(title) {
  const r = modsWindowRect(W, H, BM_MOCK.barHeight);
  const rows = Array.from({ length: BM_MOCK.ghostRows }, (_, i) => `<div class="uix-bmp-ghost__row" style="top:${132 + i * 70}px"><i></i><span style="width:${38 + ((i * 17) % 30)}%"></span><span style="width:${22 + ((i * 29) % 40)}%"></span></div>`).join('');
  return `<div class="uix-iface-window uix-bmp-ghost" aria-hidden="true" style="${px(r)}">`
    + `<div class="uix-iface-titlebar" style="width:${r.w}px;height:${I.DIALOG_SHELL.titleBarHeight}px"><span class="uix-iface-titlebar__title" style="left:${I.TITLE_BAR.titlePaddingLeft}px;line-height:${I.DIALOG_SHELL.titleBarHeight - 1}px">${esc(title)}</span></div>`
    + `<div class="uix-bmp-ghost__bar" style="left:10px;top:40px;width:${r.w - 20}px"></div><div class="uix-bmp-ghost__bar is-short" style="left:10px;top:80px;width:${(r.w - 20) * 0.6}px"></div>`
    + `<div class="uix-iface-inset uix-bmp-ghost__list" style="left:10px;top:120px;width:${r.w - 20}px;height:${r.h - 175}px">${rows}</div>`
    + `<div class="uix-bmp-ghost__bar is-foot" style="left:10px;top:${r.h - 42}px;width:${r.w - 20}px"></div></div>`;
}

/** A modal BetterMods screen: frozen parent + bettermods.scrim (recommended), or BetterMods' own plain menu background. */
function modalStage(parent, popupHtml, parentHtml = null) {
  const frozen = state.backdrop === 'frozen';
  const under = frozen ? (parentHtml ?? ghostWindow(parent)) : '';
  const scrim = `<div class="uix-bmp-scrim${frozen ? '' : ' is-plain'}" data-uix-style="bettermods.scrim" style="left:0;top:0;width:${W}px;height:${H}px"></div>`;
  return under + scrim + popupHtml;
}

// ---------- config editor ----------

function editorControl(it, w) {
  const id = `data-bmp-setting="${it.key}"`;
  switch (it.control) {
    case 'switch':
      return `<input type="checkbox" role="switch" class="uix-switch" data-uix-style="${it.value ? 'switch.checked' : 'switch'}" aria-label="${esc(it.title)}"${it.value ? ' checked' : ''} ${id}>`;
    case 'slider':
      return `<div class="uix-bmp-slider" ${id}>${slider({ label: it.title, min: it.min, max: it.max, step: it.step, value: it.value, format: `{v}${it.unit ?? ''}` })}</div>`;
    case 'number':
      return `<div ${id} data-uix-style="input${it.error ? '.invalid' : ''}">${number({ label: it.title, value: it.value, min: it.min ?? '', max: it.max ?? '', step: Number.isInteger(it.value) ? 1 : 0.5, invalid: !!it.error })}</div>`;
    case 'dropdown':
      return `<div ${id}>${select({ styleClass: 'dropdown', label: it.title, options: it.options.map(([value, label]) => ({ value, label })), value: it.value })}</div>`;
    default:
      return `<input class="uix-input" data-uix-style="input" style="width:${w}px" value="${esc(it.value)}" aria-label="${esc(it.title)}" ${id}>`;
  }
}

function editorRows(file, innerW) {
  const E = BM_EDITOR;
  const resetW = file.items.some((i) => i.def !== undefined) ? popupButtonWidth(inkWidth('Reset')) - 6 : 0;
  const cols = editorColumns(innerW, resetW);
  let html = '';
  for (const it of file.items) {
    if (it.heading) {
      html += `<div class="uix-bmp-ed__heading${it.level > 0 ? ' is-sub' : ''}" style="height:${it.level > 0 ? 24 : 28}px">${esc(it.heading)}</div>`;
      continue;
    }
    const range = rangeLine(it.min, it.max);
    const changed = it.def !== undefined && String(it.value) !== String(it.def);
    const notes = (it.control === 'list' ? `<small class="uix-bmp-ed__note">${BM_TEXT.listHint}</small>` : '') + (range ? `<small class="uix-bmp-ed__note">${range}</small>` : '');
    html += `<div class="uix-bmp-ed__row" style="grid-template-columns:${cols.labelWidth}px ${cols.controlX - cols.labelWidth}px ${cols.controlWidth}px ${resetW ? `8px ${resetW}px` : ''};min-height:${E.rowHeight}px">`
      + `<div class="uix-bmp-ed__label"><span${it.hover ? ` class="has-tip" data-tooltip="${esc(it.hover)}"` : ''} style="-webkit-line-clamp:${E.maxLabelLines}">${esc(it.title)}</span>${notes}</div><span></span>`
      + `<div class="uix-bmp-ed__control" style="height:${E.rowHeight}px">${editorControl(it, cols.controlWidth)}</div>`
      + (resetW ? `<span></span>${it.def !== undefined ? btn('Reset', { variant: 'outline', size: 'sm', cls: 'uix-bmp-ed__reset', disabled: !changed, attrs: `data-uix-style="button.outline" data-bmp-reset="${it.key}" title="${changed ? `Back to ${esc(String(it.def))}` : 'Already the default'}"` }) : '<span></span>'}` : '')
      + '</div>'
      + (it.error ? `<p class="uix-bmp-ed__error">${icon('x-circle', { size: 13 })}${esc(it.title)}: ${esc(it.error)}</p>` : '');
  }
  return html;
}

function editorWindow() {
  const E = BM_EDITOR;
  const ed = state.editor;
  const file = ed.files[ed.file];
  const { width, contentHeight } = editorSize(W, H, 1);
  const P = BM_POPUP;
  const outerW = width + 2 * P.dialogPadding;
  const outerH = contentHeight + 2 * P.dialogPadding;
  const fileRow = ed.files.length > 1
    ? `<div class="uix-bmp-ed__file"><span>File:</span><div style="width:${Math.max(120, Math.min(width - 48, E.fileDropdownMaxWidth))}px" data-bmp-file>${select({ styleClass: 'dropdown', label: 'File', options: ed.files.map((f, i) => ({ value: String(i), label: f.name })), value: String(ed.file) })}</div></div>`
    : `<p class="uix-bmp-ed__filename">${esc(file.name)}</p>`;
  const note = !file.declared ? `<p class="uix-bmp-ed__notice">${icon('info', { size: 14 })}${esc(BM_TEXT.undeclaredNote)}</p>` : '';
  const innerW = width - E.scrollbarGutter - 6 - 20;
  const status = ed.status ? `<p class="uix-bmp-status" data-tone="${ed.tone}" data-uix-style="bettermods.status">${icon(ed.tone === 'success' ? 'check-circle' : ed.tone === 'danger' ? 'x-circle' : 'info', { size: 14 })}${esc(ed.status)}</p>` : `<p class="uix-bmp-status"></p>`;
  return `<div class="uix-bmp-window uix-bmp-editor" data-uix-style="bettermods.popup" data-bmp-editor style="left:${centerUnscaled(W, outerW)}px;top:${centerUnscaled(H, outerH)}px;width:${outerW}px;height:${outerH}px;padding:${P.dialogPadding}px">`
    + `<div class="uix-bmp-header" data-uix-style="bettermods.header" style="height:${E.titleHeight}px"><b>${esc(BM_TEXT.editorTitlePrefix)}Carry Capacity</b>`
    + `<button type="button" class="uix-iface-titlebar__close uix-bmp-close" data-uix-style="button.close" aria-label="Close (Escape = Cancel)" title="Close (Escape): Cancel, back to the Mods screen" data-bmp-btn="Cancel">${icon('x', { size: 14 })}</button></div>`
    + `<div class="uix-bmp-ed__top" style="margin-top:${E.titleGap}px">${fileRow}${note}</div>`
    + `<div class="uix-iface-inset uix-bmp-ed__list" data-uix-style="bettermods.body"><div class="uix-bmp-ed__rows" style="padding:${E.listPadding}px">${editorRows(file, innerW)}</div></div>`
    + status
    + `<div class="uix-bmp-buttons" style="height:${E.buttonHeight + 4}px"><span>${button({ key: 'bettermods-config-cancel', label: 'Cancel', variant: 'outline' })}</span><span class="is-centre"></span>`
    + `<span class="is-right">${button({ key: 'bettermods-config-save', label: 'Save', variant: 'primary' })}</span></div></div>`;
}

// ---------- mod DB browser ----------

const browserOuter = () => browserLayout(W, H, 1, true);
const count = (n) => (n >= 1e6 ? `${(n / 1e6).toFixed(1)}M` : n >= 1e3 ? `${Math.round(n / 1e3)}k` : String(n));
const facetLabel = { both: 'Universal', client: 'Client', server: 'Server', mod: 'Mod', theme: 'Theme', externaltool: 'External tool' };

function browserRows(b, pageItems) {
  const B = BM_BROWSER;
  return pageItems.map((m, i) => {
    const installed = INSTALLED.has(m.ids[0]);
    return `<div class="uix-bmp-row" role="button" tabindex="0" data-uix-style="bettermods.browse.row" data-bmp-open="${esc(m.name)}" style="height:${B.rowHeight}px;margin-bottom:${B.rowGap}px">`
      + `<span class="uix-bmp-row__logo" data-uix-style="bettermods.browse.logo" style="width:${B.logoBox}px;height:${B.logoBox}px;--_hue:${m.hue}">${icon(m.icon, { size: 22 })}</span>`
      + `<span class="uix-bmp-row__text"><span class="uix-bmp-row__top">${installed ? '<span class="uix-badge uix-badge--success" data-uix-style="badge.success">Installed</span>' : ''}<b>${esc(m.name)}</b>`
      + `<span class="uix-bmp-row__meta">${icon('download', { size: 13 })}${count(m.downloads)} downloads</span></span>`
      + `<span class="uix-bmp-row__sub">by <a href="#" class="uix-bmp-link" data-uix-style="bettermods.link" data-bmp-author="${esc(m.author)}">${esc(m.author)}</a> - ${esc(m.summary)}</span></span></div>`;
  }).join('') + (pageItems.length ? '' : `<div class="uix-bmp-empty" data-uix-style="mods.empty">${icon('search', { size: 28 })}<p>No mods match the search and filters.</p>${btn('Clear filters', { variant: 'outline', size: 'sm', attrs: 'data-uix-style="button.outline" data-bmp-clear' })}</div>`);
}

function facet(f, key, options, value, multiple = false) {
  return `<span class="uix-bmp-facet" style="left:${f.x}px;top:${f.y}px"><span class="uix-bmp-facet__label" style="width:${f.labelWidth}px">${f.label}</span>`
    + `<div style="width:${f.width}px" data-bmp-facet="${key}">${select({ styleClass: 'dropdown', label: f.label, options, value, multiple, placeholder: 'Any tag' })}</div></span>`;
}

function browserList(b, lay) {
  const B = BM_BROWSER;
  const width = lay.width;
  const filtered = browserFilter(DB, b.search, { side: b.side, type: b.type, tags: b.tags, installed: b.installed, compat: b.compat, author: b.author }, INSTALLED, UPDATES);
  const sorted = browserSort(filtered, b.sort);
  const filtering = !!b.search.trim() || !!(b.side || b.type || b.tags.size || b.installed !== 'all' || b.compat || b.author);
  const fl = browserFacetLayout(width);
  const listTop = fl.listTop;
  const footerY = lay.height - B.footerHeight;
  const size = browserPageSize(footerY - 8 - listTop);
  const pages = browserPageCount(sorted.length, size);
  b.page = Math.max(0, Math.min(b.page, pages - 1));
  const items = sorted.slice(b.page * size, b.page * size + size);
  const searchW = Math.min(width * B.searchWidthFactor, B.searchMaxWidth);
  const sides = ['both', 'client', 'server'].map((v) => ({ value: v, label: facetLabel[v] }));
  const types = ['mod', 'theme', 'externaltool'].map((v) => ({ value: v, label: facetLabel[v] }));
  const tags = [...new Set(DB.flatMap((m) => m.tags))].sort();
  const bar = `<div class="uix-bmp-bar" style="top:${B.controlsY}px;height:${B.barRowHeight}px">`
    + `<div class="uix-input-group uix-bmp-search" style="width:${searchW}px">${icon('search')}<input type="search" data-uix-style="input" placeholder="Search mods" aria-label="Search the mod DB" value="${esc(b.search)}" data-bmp-search></div>`
    + `<span class="uix-bmp-facet__label">Sort</span><div style="width:${B.sortWidth}px" data-bmp-facet="sort">${select({ styleClass: 'dropdown', label: 'Sort', options: BROWSER_SORTS.map(([l], i) => ({ value: String(i), label: l })), value: String(b.sort) })}</div>`
    + `<span class="uix-bmp-count" data-uix-style="label">${b.author ? `<span class="uix-badge uix-badge--info" data-uix-style="badge.info">by ${esc(b.author)}</span>` : ''}${esc(browserCountText(filtered.length, DB.length, filtering))}</span></div>`
    + `<div class="uix-bmp-facets" style="top:${fl.rowTop}px;height:${fl.listTop - fl.rowTop - B.barRowGap}px">`
    + facet(fl.facets[0], 'side', [{ value: 'all', label: 'All sides' }, ...sides], b.side || 'all')
    + facet(fl.facets[1], 'type', [{ value: 'all', label: 'All types' }, ...types], b.type || 'all')
    + facet(fl.facets[2], 'tags', tags, [...b.tags].map((t) => t.toLowerCase().replace(/\W+/g, '-')).join(','), true)
    + facet(fl.facets[3], 'installed', [{ value: 'all', label: 'All mods' }, { value: 'installed', label: 'Installed only' }, { value: 'update', label: 'Has update only' }, { value: 'notinstalled', label: 'Not installed' }], b.installed)
    + facet(fl.facets[4], 'compat', [{ value: 'all', label: 'Any game version' }, { value: 'compat', label: 'Compatible only' }], b.compat ? 'compat' : 'all')
    + `<span class="uix-bmp-facet" style="left:${fl.clear.x}px;top:${fl.clear.y}px;width:${BROWSER_CLEAR_WIDTH}px">`
    + btn('Clear filters', { variant: 'outline', size: 'sm', disabled: !filtering, attrs: 'data-uix-style="button.outline" data-bmp-clear' }) + '</span></div>';
  const list = `<div class="uix-bmp-list" style="top:${listTop}px;height:${footerY - 8 - listTop}px" role="list" aria-label="Mods on the mod DB">${browserRows(b, items)}</div>`;
  const status = b.status ? `<p class="uix-bmp-status uix-bmp-browser__status" data-tone="${b.status.tone}" data-uix-style="bettermods.status" style="top:${footerY - 8 - 20}px">${esc(b.status.text)}</p>` : '';
  const footer = `<div class="uix-bmp-footer" style="top:${footerY}px;height:${B.footerHeight}px">`
    + btn('Back', { variant: 'outline', size: 'sm', iconName: 'chevron-left', attrs: 'data-uix-style="button.outline" data-bmp-btn="Back"' })
    + btn('Refresh', { variant: 'outline', size: 'sm', iconName: 'refresh', attrs: 'data-uix-style="button.outline" data-bmp-btn="Refresh"' })
    + `<span class="uix-bmp-page" data-uix-style="label">${browserPageText(b.page, pages)}</span>`
    + btn('Prev', { variant: 'outline', size: 'sm', iconName: 'chevron-left', disabled: b.page === 0, attrs: 'data-uix-style="button.outline" data-bmp-page="-1"' })
    + btn('Next', { variant: 'outline', size: 'sm', iconRight: 'chevron-right', disabled: b.page >= pages - 1, attrs: 'data-uix-style="button.outline" data-bmp-page="1"' }) + '</div>';
  return bar + list + status + footer;
}

function browserDetail(b, lay) {
  const B = BM_BROWSER;
  const m = DB.find((x) => x.name === b.detail);
  const width = lay.width;
  const footerY = lay.height - B.footerHeight;
  const statusY = footerY - 22;
  const installY = statusY - 36;
  const bodyTop = B.detailBodyTop;
  const bodyH = Math.max(80, installY - 10 - bodyTop);
  const toc = browserTocWidth(width, DESC.length);
  const header = `<p class="uix-bmp-detailhead" style="top:${B.detailHeaderY}px">by <a href="#" class="uix-bmp-link" data-uix-style="bettermods.link" data-bmp-author="${esc(m.author)}">${esc(m.author)}</a>`
    + `<span>${icon('download', { size: 13 })}${count(m.downloads)} downloads</span><span>${icon('heart', { size: 13 })}${count(m.follows)} follows</span>`
    + `<a href="#" class="uix-bmp-link" data-uix-style="bettermods.link" data-bmp-link="drama">${icon('external-link', { size: 13 })}${BM_TEXT.dramaLink}</a></p>`;
  const tocHtml = `<nav class="uix-bmp-toc" data-uix-style="nav" style="top:${bodyTop}px;width:${toc}px;height:${bodyH}px"><b>Contents</b>`
    + DESC.map(([h], i) => `<a href="#" class="uix-bmp-toc__item" data-bmp-toc="${i}">${esc(h)}</a>`).join('') + '</nav>';
  const desc = `<div class="uix-iface-inset uix-bmp-desc" data-uix-style="bettermods.body" data-bmp-desc style="left:${toc + B.columnGap}px;top:${bodyTop}px;width:${width - toc - B.columnGap}px;height:${bodyH}px">`
    + `<div class="uix-bmp-desc__shot" style="--_hue:${m.hue}">${icon(m.icon, { size: 40 })}<span>screenshot 1 of 3</span></div>`
    + DESC.map(([h, ps], i) => `<h4 data-bmp-sec="${i}">${esc(h)}</h4>${ps.map((p) => `<p>${esc(p)}</p>`).join('')}`).join('') + '</div>';
  const rel = RELEASES.find((r) => r.version === b.version) ?? RELEASES[1];
  const untagged = !isTaggedFor(rel.tags, GAME);
  const installing = b.status?.installing;
  const install = `<div class="uix-bmp-install" style="top:${installY}px">${untagged && !installing ? `<span class="uix-bmp-install__note">${icon('alert-triangle', { size: 13 })}This version is not tagged for ${GAME}; you will be asked to confirm first.</span>` : '<span></span>'}`
    + `<span class="uix-bmp-facet__label">Version</span><div style="width:${B.installDropdownWidth}px" data-bmp-facet="version">${select({ styleClass: 'dropdown', label: 'Version', options: RELEASES.map((r) => ({ value: r.version, label: releaseLabel(r.version, r.tags, GAME) })), value: rel.version })}</div>`
    + btn(installing ? 'Installing...' : 'Install', { variant: 'primary', size: 'sm', iconName: 'download', disabled: installing, attrs: `data-uix-style="button.primary" data-bmp-install style="width:${B.installButtonWidth}px"` }) + '</div>';
  const status = b.status ? `<p class="uix-bmp-status uix-bmp-browser__status" data-tone="${b.status.tone}" data-uix-style="bettermods.status" style="top:${statusY}px">${esc(b.status.text)}</p>` : '';
  const footer = `<div class="uix-bmp-footer" style="top:${footerY}px;height:${B.footerHeight}px">`
    + btn('Back', { variant: 'outline', size: 'sm', iconName: 'chevron-left', attrs: 'data-uix-style="button.outline" data-bmp-btn="Back"' })
    + '<span class="uix-bmp-page"></span>' + btn('Open mod page', { variant: 'outline', size: 'sm', iconName: 'external-link', attrs: 'data-uix-style="button.outline" data-bmp-btn="Open mod page"' }) + '</div>';
  return header + tocHtml + install + status + footer + desc;
}

function browserWindow() {
  const b = state.browser;
  const lay = browserOuter();
  const B = BM_BROWSER;
  const title = b.view === 'detail' ? b.detail : BM_TEXT.browserTitle;
  const content = b.view === 'detail' ? browserDetail(b, lay) : browserList(b, lay);
  // Children use content coordinates: the content box sits inside dialogBase's padding, like BetterMods' composer.
  return `<div class="uix-bmp-window uix-bmp-browser" data-uix-style="bettermods.popup" data-bmp-browser style="${px(lay.outer)};padding:${BM_POPUP.dialogPadding}px">`
    + `<div class="uix-bmp-content" style="left:${BM_POPUP.dialogPadding}px;top:${BM_POPUP.dialogPadding}px;width:${lay.width}px;height:${lay.height}px">`
    + `<div class="uix-bmp-header" data-uix-style="bettermods.header" style="left:0;top:0;width:${lay.width}px;height:${B.titleHeight}px">`
    + (b.view === 'detail' ? `<span class="uix-badge uix-badge--secondary" data-uix-style="badge.secondary">Mod DB</span>` : `${icon('external-link', { size: 16 })}`)
    + `<b>${esc(title)}</b><button type="button" class="uix-iface-titlebar__close uix-bmp-close" data-uix-style="button.close" aria-label="Back (Escape)" title="Back (Escape)" data-bmp-btn="Back">${icon('x', { size: 14 })}</button></div>`
    + content + '</div></div>';
}

// ---------- Mods-screen popups (rename panel) ----------

function renamePanel() {
  const st = state.panel;
  const name = st === 'blank' ? '' : 'Modded survival';
  const del = st === 'armed'
    ? btn('Confirm', { variant: 'danger', size: 'sm', iconName: 'trash', attrs: 'data-uix-style="button.danger" data-bmp-rename="confirm"' })
    : btn('Delete', { variant: 'outline', size: 'sm', iconName: 'trash', attrs: 'data-uix-style="button.outline" data-bmp-rename="delete"' });
  const status = st === 'blank' ? `<span class="uix-bmp-rename__status" data-tone="danger">${BM_TEXT.renameBlank}</span>`
    : st === 'armed' ? `<span class="uix-bmp-rename__status" data-tone="danger">${BM_TEXT.renameArmed}</span>` : `<span class="uix-bmp-rename__status">${BM_TEXT.renameHint}</span>`;
  const tabs = PROFILES.map((p, i) => `<span class="uix-bmp-tab${i === 1 ? ' is-viewed' : ''}" data-uix-style="${i === 1 ? 'mods.profiletab.viewed' : 'mods.profiletab'}">${i === 0 ? '<i class="uix-bmp-tab__dot" data-uix-style="mods.profiletab.applied"></i>' : ''}${esc(p.name)}</span>`).join('')
    + `<span class="uix-bmp-tab" data-uix-style="mods.profiletab">${icon('plus', { size: 13 })}</span>`;
  return `<div class="uix-bmp-panels"><div class="uix-bmp-tabs">${tabs}</div>`
    + `<div class="uix-bmp-rename" role="dialog" aria-label="Rename profile" data-uix-style="bettermods.popup">`
    + `<input class="uix-input${st === 'blank' ? ' is-invalid' : ''}" data-uix-style="input${st === 'blank' ? '.invalid' : ''}" aria-label="Profile name" value="${esc(name)}" data-bmp-rename-input>`
    + `<div class="uix-bmp-rename__row">${del}${status}</div></div></div>`;
}

// ---------- stage + section ----------

function stageInner() {
  const s = state.screen;
  if (s === 'confirm') {
    const c = CONFIRMS[state.confirm];
    return modalStage(c.parent, confirmPopup(c));
  }
  if (s === 'import') {
    if (state.importStep === 'name') {
      return modalStage('Mods', promptPopup({ title: 'Import profile', intro: '"Friends server pack" lists 9 mods, exported on Vintage Story 1.22.7 with BetterMods 1.2.7. It becomes a new profile; your other profiles are not changed.',
        nameLabel: 'Name of the new profile', name: state.importName.name, confirm: 'Next', error: state.importName.error }));
    }
    return modalStage('Mods', confirmPopup(IMPORT[state.importStep]));
  }
  if (s === 'prompt') {
    const p = state.prompt;
    return modalStage('Create New World', promptPopup({ title: 'Save playstyle', intro: 'Saves the selected playstyle\'s settings, including anything changed under Customize, and the world height. The seed and world name are not saved.',
      nameLabel: 'Name', name: p.name, descLabel: 'Description (optional)', desc: p.desc, confirm: 'Save', error: p.error }));
  }
  if (s === 'mismatch') return modalStage('Worlds', mismatchPopup(MISMATCH[state.mismatch]));
  if (s === 'editor') {
    const ed = editorWindow();
    if (state.editor.nested) return modalStage('Mods', confirmPopup(CONFIRMS.comments), ed);
    return modalStage('Mods', ed);
  }
  if (s === 'browser') {
    const win = browserWindow();
    const b = state.browser;
    const base = menuColumn('mods') + win;
    if (!b.popup) return base;
    const scrim = `<div class="uix-bmp-scrim" data-uix-style="bettermods.scrim" style="left:0;top:0;width:${W}px;height:${H}px"></div>`;
    const c = b.popup === 'older'
      ? { title: 'Install a release for another game version?', confirm: 'Install', body: `<strong>Carry Capacity ${b.version}</strong> is tagged for game version <strong>${RELEASES.find((r) => r.version === b.version)?.tags[0] ?? '?'}</strong>, not for ${GAME}. It has not been marked as tested on this version and may not work.\n\nOnly the profile you are viewing switches to it; every other profile keeps the version it has.\n\nInstall it anyway?` }
      : { ...CONFIRMS.picker, body: CONFIRMS.picker.body.replace('1.10.0', b.version) };
    // BetterMods' popups hide the sidebar (ShowMainMenu = false): the frozen browser stays, the menu column does not.
    return (state.backdrop === 'frozen' ? win : '') + `<div class="uix-bmp-scrim${state.backdrop === 'frozen' ? '' : ' is-plain'}" data-uix-style="bettermods.scrim" style="left:0;top:0;width:${W}px;height:${H}px"></div>` + confirmPopup(c);
  }
  return `<div class="uix-bmp-panelstage">${renamePanel()}</div>`;
}

function controls() {
  const s = state.screen;
  let sub = '';
  if (s === 'confirm') sub = pills(Object.entries(CONFIRMS).map(([k, c]) => [k, c.label]), state.confirm, 'data-bmp-confirm', 'is-sub');
  if (s === 'import') sub = pills(IMPORT_STEPS, state.importStep, 'data-bmp-import', 'is-sub');
  if (s === 'mismatch') sub = pills(Object.entries(MISMATCH).map(([k, m]) => [k, m.label]), state.mismatch, 'data-bmp-mismatch', 'is-sub');
  if (s === 'panels') sub = pills([['normal', 'Rename'], ['blank', 'Empty name'], ['armed', 'Delete armed']], state.panel, 'data-bmp-panel', 'is-sub');
  const backdrop = s === 'panels' ? '' : pills([['frozen', 'Parent behind a scrim (recommended)'], ['plain', 'Plain menu background (BetterMods today)']], state.backdrop, 'data-bmp-backdrop', 'is-sub');
  return `${pills(SCREENS, s, 'data-bmp-screen')}<div class="uix-bmp-subbar">${sub}${backdrop}</div>`;
}

const CAPTIONS = {
  confirm: 'GuiScreenBetterModsConfirm (composer mainmenu-bettermods-confirm): one screen for every BetterMods question. Title icon / tone and the confirm button variant follow the title (POPUP_KINDS); Cancel left, the extra button left of the confirm button, as BetterMods places them. Links in the body are BetterMods\' VTML links (bettermods.link).',
  import: 'Import profile flow (ProfileShareUi): the chooser (files and other-version profiles as links), the name prompt (GuiScreenBetterModsTextPrompt), the plan and the result. Every step goes back to the Mods screen before the next one, so the frozen parent is always the Mods window.',
  prompt: 'GuiScreenBetterModsTextPrompt from BetterMods\' Save playstyle button on Create New World: name + optional description, the error line shows when the name is empty (try it), Enter = Save, Escape = Cancel.',
  mismatch: 'GuiScreenProfileMismatch, asked on world start (ConnectToSingleplayer). Headline and body are a port of BetterMods\' wording; Cancel left, Play centre (right when alone), Switch / Copy right as the primary action.',
  editor: 'GuiScreenConfigEditor + ConfigEditor (card Settings / Other configs): header row instead of the plain title, file drop-down, rows with BetterMods\' column maths (label 2 lines max, range / list notes, Reset, error line), status line, Cancel | Save. Save with comments in the file asks "Remove comments?" over the frozen editor.',
  browser: 'GuiScreenModDbBrowser (composer bettermods-moddbbrowser, keeps the sidebar). BetterMods\' size and centring right of the 303 px column, its two control rows, rows (GuiElementModRow) as BetterUIX cards, page footer. Click a row for the detail view; click an author to filter; Install asks first for an untagged release, then which profile.',
  panels: 'In-screen popups on the Mods screen (elements, not screens): the profile rename panel (GuiElementRenamePanel, right-click a tab). The version picker (GuiElementVersionMenu) is in the Mods window section above. Both float in raw screen pixels with BetterMods\' PopupChrome frame, painted here as one popup card.',
};

function demo() {
  const fit = Math.min(1, BM_MOCK.fitWidth / W);
  const browser = state.screen === 'browser';
  return `<figure class="uix-iface-item uix-bmp-demo" data-bmp-demo><figcaption>${esc(CAPTIONS[state.screen])}</figcaption>${controls()}`
    + `<div class="uix-mainmenu-frame" data-bmp-frame data-w="${W}" data-h="${H}" style="width:${W * fit}px;height:${H * fit}px">`
    + `<div class="uix-mainmenu uix-bmp-stage${browser ? ' has-menu' : ''}" data-bmp-stage tabindex="-1" style="width:${W}px;height:${H}px;transform:scale(${fit});${lastTheme ? ornateShadowVars(lastTheme) : ''};${styleVars()}">${stageInner()}</div></div></figure>`;
}

export const styleVars = () => `--bmp-scrim:${BM_STYLE.scrimAlpha * 100}%;--bmp-dim:${BM_STYLE.dimTextAlpha};--bmp-link-ul:${BM_STYLE.linkUnderlineAlpha * 100}%;`
  + `--bmp-row:${BM_STYLE.rowFillAlpha * 100}%;--bmp-row-hover:${BM_STYLE.rowHoverFillAlpha * 100}%;--bmp-logo:${BM_STYLE.logoWellAlpha * 100}%;--bmp-rule:${BM_STYLE.headerRuleAlpha * 100}%;`
  + `--bmp-dd-hl:${BM_STYLE.dropDownHighlightAlpha * 100}%;--bmp-focus-wash:${BM_STYLE.inputFocusWashAlpha * 100}%;--bmp-hl:${BM_STYLE.highlightFillAlpha * 100}%;--bmp-hl-text:${BM_STYLE.highlightTextLighten * 100}%;--bmp-error:${BM_STYLE.errorLighten * 100}%`;

/**
 * Audit CL-02 parts (UixBetterModsStyles): the looks BetterUIX bakes into BetterMods' own controls, shown as swatches so the
 * Style exporter can pick them: the dropdown value hover highlight, the focused text field (focus ring + primary wash) and the
 * GuiStyle selection highlight (fill + active text).
 */
function partsStrip() {
  return `<div class="uix-bmp-parts" style="${styleVars()}">`
    + `<span class="uix-bmp-part"><span class="uix-bmp-part__dd" data-uix-style="bettermods.dropdown.highlight">Dropdown hover</span></span>`
    + `<span class="uix-bmp-part"><span class="uix-input uix-bmp-part__focus" data-uix-style="bettermods.input.focus">Focused field</span></span>`
    + `<span class="uix-bmp-part"><span class="uix-bmp-part__hl" data-uix-style="bettermods.highlight">Selected entry</span></span>`
    + '</div>';
}

export function betterModsScreensSection(theme) {
  lastTheme = theme;
  return section('BetterMods popups and screens (UixBetterModsPopupLayout / UixBetterModsStyles; with BetterMods)',
    'Main menu round 3 mock (not approved yet): every screen and popup BetterMods opens on the main menu, restyled from BetterUIX only while BetterMods is installed and enabled, paint-only (BetterMods\' screens, composers, keys, geometry and handlers stay; BetterUIX repaints them after BetterMods and falls back to BetterMods\' look on any contract miss). Question screens use one modal pattern like the Worlds window: the parent screen frozen behind bettermods.scrim and a dialog card with a title icon by kind, a scrolling body well (bettermods.body) and BetterMods\' button row (Cancel outline, confirm primary or danger). The config editor and the mod DB browser get the window card with a header row (bettermods.header) and the Mods-window controls. Toggle the backdrop to compare with BetterMods\' plain screen. Sample data; buttons report what BetterMods would do. Pick any part with the Style exporter.',
    `<div class="uix-iface-row" data-bmp-root>${demo()}</div>${partsStrip()}`);
}

// ---------- wiring ----------

export function wireBetterModsScreens(root, report) {
  const say = (t) => report(`BetterMods: ${t} (preview only)`);
  const host = () => root.querySelector('[data-bmp-root]');
  const fit = () => {
    const h = host();
    const frame = h?.querySelector('[data-bmp-frame]');
    const stage = frame?.querySelector('[data-bmp-stage]');
    if (!frame || !stage) return;
    const k = Math.min(1, Math.max(0.2, (h.clientWidth - 8) / W));
    frame.style.width = `${W * k}px`;
    frame.style.height = `${H * k}px`;
    stage.style.transform = `scale(${k})`;
  };
  const rerender = (focus) => {
    const h = host();
    if (!h || !lastTheme) return;
    h.innerHTML = demo();
    initWidgets(h);
    fit();
    applyOrnateCapShift(h);
    if (focus) {
      const el = h.querySelector(focus);
      el?.focus();
      if (el?.setSelectionRange && typeof el.value === 'string') el.setSelectionRange(el.value.length, el.value.length);
    }
  };
  const ed = () => state.editor;
  const edFile = () => ed().files[ed().file];
  const findSetting = (key) => edFile().items.find((i) => i.key === key);

  const h0 = host();
  if (h0) initWidgets(h0);
  if (h0 && typeof ResizeObserver !== 'undefined') new ResizeObserver(fit).observe(h0);
  fit();
  loadOrnatePalettes().then(() => { if (root.isConnected) applyOrnateCapShift(host()); }).catch(() => {});

  /** A popup button: what BetterMods does with the answer (the mock walks the flows). */
  function answer(label) {
    const s = state.screen;
    if (s === 'import') {
      const step = state.importStep;
      if (step === 'chooser') {
        if (label === 'Paste from clipboard') { state.importStep = 'name'; rerender('[data-bmp-field="name"]'); return; }
        say(label === 'Open folder' ? 'opens the ProfileExports folder, back to Mods' : 'Cancel: back to the Mods screen');
        return;
      }
      if (step === 'name') {
        if (label === 'Next') {
          if (!state.importName.name.trim()) { state.importName.error = 'Enter a name.'; rerender('[data-bmp-field="name"]'); return; }
          state.importName.error = '';
          state.importStep = 'plan';
          rerender();
          return;
        }
        say('Cancel: back to the Mods screen');
        return;
      }
      if (step === 'plan') {
        if (label.startsWith('Create')) { state.importStep = 'result'; say('creates the profile, downloads 3 releases'); rerender(); return; }
        say('Cancel: back to the Mods screen');
        return;
      }
      say(label === 'Install latest' ? 'installs Hydrate or Diedrate 1.5.2 and Butchering 1.9.1 into Friends server pack' : 'Close: back to the Mods screen');
      return;
    }
    if (s === 'prompt') {
      if (label === 'Save') {
        if (!state.prompt.name.trim()) { state.prompt.error = 'Enter a name.'; rerender('[data-bmp-field="name"]'); return; }
        state.prompt.error = '';
        say(`Save: asks "Replace playstyle?" when "${state.prompt.name}" exists, else saves and returns to Create New World`);
        state.screen = 'confirm';
        state.confirm = 'replace';
        rerender();
        return;
      }
      say('Cancel: back to Create New World');
      return;
    }
    if (s === 'editor') {
      if (ed().nested) {
        ed().nested = false;
        if (label === 'Save') { ed().status = BM_TEXT.savedRestart; ed().tone = 'success'; } else { ed().status = 'Not saved.'; ed().tone = 'neutral'; }
        rerender();
        return;
      }
      if (label === 'Save') {
        const anyChange = edFile().items.some((i) => i.def !== undefined && String(i.value) !== String(i.def));
        const bad = edFile().items.find((i) => i.error);
        if (bad) { ed().status = `Could not save: ${bad.title}: ${bad.error}`; ed().tone = 'danger'; rerender(); return; }
        if (!anyChange) { ed().status = BM_TEXT.noChanges; ed().tone = 'neutral'; rerender(); return; }
        if (edFile().comments) { ed().nested = true; rerender(); return; }
        ed().status = BM_TEXT.savedRestart;
        ed().tone = 'success';
        rerender();
        return;
      }
      say('Cancel: back to the Mods screen (edits dropped)');
      return;
    }
    if (s === 'browser') {
      const b = state.browser;
      if (b.popup) {
        const was = b.popup;
        b.popup = null;
        if (was === 'older' && label === 'Install') { b.popup = 'picker'; rerender(); return; }
        if (was === 'picker' && label !== 'Cancel') {
          b.status = { tone: 'neutral', text: `Installing ${b.version}...`, installing: true };
          rerender();
          setTimeout(() => { if (state.browser === b) { b.status = { tone: 'success', text: `Installed carrycapacity ${b.version}. Open the mods list to enable it.` }; rerender(); } }, 1200);
          return;
        }
        rerender();
        return;
      }
      if (label === 'Back') {
        if (b.view === 'detail') { b.view = 'list'; rerender(); return; }
        say('Back: to the Mods screen');
        return;
      }
      if (label === 'Refresh') { b.status = { tone: 'neutral', text: 'Loading the mod list from the mod DB...' }; rerender(); setTimeout(() => { if (state.browser === b) { b.status = null; rerender(); } }, 900); return; }
      say(label === 'Open mod page' ? 'Open mod page: asks "Open mod page" for an untrusted host' : label);
      return;
    }
    if (s === 'confirm' && state.confirm === 'replace' && label === 'Replace') { say('saved hard-winters.json; back to Create New World'); return; }
    say(`${label}: ${label === 'Cancel' || label === 'Back' || label === 'Close' || label === 'OK' ? 'back to the screen underneath' : 'BetterMods runs the action, then returns'}`);
  }

  root.addEventListener('click', (e) => {
    if (!e.target.closest('[data-bmp-demo]')) return;
    const t = e.target;
    const hit = (sel) => t.closest(sel);
    let el;
    if ((el = hit('[data-bmp-screen]'))) { state.screen = el.dataset.bmpScreen; rerender(); return; }
    if ((el = hit('[data-bmp-confirm]'))) { state.confirm = el.dataset.bmpConfirm; rerender(); return; }
    if ((el = hit('[data-bmp-import]'))) { state.importStep = el.dataset.bmpImport; rerender(); return; }
    if ((el = hit('[data-bmp-mismatch]'))) { state.mismatch = el.dataset.bmpMismatch; rerender(); return; }
    if ((el = hit('[data-bmp-panel]'))) { state.panel = el.dataset.bmpPanel; rerender(); return; }
    if ((el = hit('[data-bmp-backdrop]'))) { state.backdrop = el.dataset.bmpBackdrop; rerender(); return; }
    if ((el = hit('[data-bmp-link]'))) {
      e.preventDefault();
      const href = el.dataset.bmpLink;
      if (href.startsWith('bmprofile:')) {
        const p = PROFILES.find((x) => x.id === href.slice(10));
        if (state.screen === 'browser') { state.browser.popup = 'picker'; answer(p.name); return; }
        say(`installs into ${p?.name}`);
        return;
      }
      if (href.startsWith('bmfile:') || href.startsWith('bmstored:')) { state.importStep = 'name'; rerender('[data-bmp-field="name"]'); return; }
      say(href === 'drama' ? 'Engage In Mod Drama: opens the mod page (comments) after the trust question' : `link ${href}`);
      return;
    }
    if ((el = hit('[data-bmp-author]'))) {
      e.preventDefault();
      e.stopPropagation();
      const b = state.browser;
      b.author = el.dataset.bmpAuthor;
      b.view = 'list';
      b.page = 0;
      rerender();
      return;
    }
    if ((el = hit('[data-bmp-open]'))) {
      const b = state.browser;
      b.view = 'detail';
      b.detail = el.dataset.bmpOpen;
      b.version = '1.9.2';
      b.status = null;
      rerender();
      return;
    }
    if ((el = hit('[data-bmp-clear]'))) { const keep = state.browser.view; state.browser = { ...freshBrowser(), view: keep }; rerender(); return; }
    if ((el = hit('[data-bmp-page]'))) { state.browser.page += Number(el.dataset.bmpPage); rerender(); return; }
    if ((el = hit('[data-bmp-install]'))) {
      const b = state.browser;
      const rel = RELEASES.find((r) => r.version === b.version);
      b.popup = isTaggedFor(rel?.tags, GAME) ? 'picker' : 'older';
      rerender();
      return;
    }
    if ((el = hit('[data-bmp-toc]'))) {
      e.preventDefault();
      host()?.querySelector(`[data-bmp-sec="${el.dataset.bmpToc}"]`)?.scrollIntoView({ block: 'nearest' });
      return;
    }
    if ((el = hit('[data-bmp-reset]'))) {
      const it = findSetting(el.dataset.bmpReset);
      if (it) { it.value = it.def; it.error = undefined; }
      rerender();
      return;
    }
    if ((el = hit('[data-bmp-rename]'))) {
      if (el.dataset.bmpRename === 'delete') { state.panel = 'armed'; rerender(); return; }
      say('profile "Modded survival" deleted (the panel closes)');
      state.panel = 'normal';
      rerender();
      return;
    }
    if ((el = hit('[data-bmp-setting]')) && el.matches('input[type="checkbox"]')) {
      const it = findSetting(el.dataset.bmpSetting);
      if (it) it.value = el.checked;
      el.dataset.uixStyle = el.checked ? 'switch.checked' : 'switch';
      return;
    }
    if ((el = hit('[data-bmp-btn]'))) { answer(el.dataset.bmpBtn); return; }
    if ((el = hit('[data-bmp-ctx]'))) say(`${el.dataset.bmpCtx} (context)`);
  });

  root.addEventListener('uix-change', (e) => {
    if (!e.target.closest?.('[data-bmp-demo]')) return;
    const fac = e.target.closest('[data-bmp-facet]');
    const b = state.browser;
    if (fac) {
      const key = fac.dataset.bmpFacet;
      const v = e.detail?.value;
      if (key === 'sort') b.sort = Number(v);
      else if (key === 'side') b.side = v && v !== 'all' ? v : '';
      else if (key === 'type') b.type = v && v !== 'all' ? v : '';
      else if (key === 'installed') b.installed = v ?? 'all';
      else if (key === 'compat') b.compat = v === 'compat';
      else if (key === 'tags') { const tags = [...new Set(DB.flatMap((m) => m.tags))]; b.tags = new Set((e.detail?.values ?? []).map((x) => tags.find((t) => t.toLowerCase().replace(/\W+/g, '-') === String(x)) ?? x)); }
      else if (key === 'version') b.version = v;
      if (key !== 'version') b.page = 0;
      rerender();
      return;
    }
    if (e.target.closest('[data-bmp-file]')) { ed().file = Number(e.detail?.value ?? 0); ed().status = null; rerender(); return; }
    const set = e.target.closest('[data-bmp-setting]');
    if (set) {
      const it = findSetting(set.dataset.bmpSetting);
      if (it && e.detail?.value !== undefined) it.value = e.detail.value;
    }
  });

  root.addEventListener('input', (e) => {
    if (!e.target.closest?.('[data-bmp-demo]')) return;
    const t = e.target;
    if (t.matches('[data-bmp-search]')) { state.browser.search = t.value; state.browser.page = 0; rerender('[data-bmp-search]'); return; }
    if (t.matches('[data-bmp-field]')) {
      const target = state.screen === 'import' ? state.importName : state.prompt;
      target[t.dataset.bmpField === 'name' ? 'name' : 'desc'] = t.value;
      return;
    }
    if (t.matches('[data-bmp-rename-input]')) {
      const blank = !t.value.trim();
      if (blank !== (state.panel === 'blank')) { state.panel = blank ? 'blank' : 'normal'; rerender('[data-bmp-rename-input]'); }
      return;
    }
    const set = t.closest('[data-bmp-setting]');
    if (set) {
      const it = findSetting(set.dataset.bmpSetting);
      if (!it) return;
      if (it.control === 'number') {
        const n = Number(t.value);
        it.value = t.value;
        it.error = it.max != null && n > it.max ? `Must be at most ${it.max}` : it.min != null && n < it.min ? `Must be at least ${it.min}` : undefined;
      } else if (it.control !== 'switch') {
        it.value = t.value;
      }
    }
  });

  root.addEventListener('keydown', (e) => {
    if (!e.target.closest?.('[data-bmp-demo]')) return;
    if (e.key === 'Escape') {
      if (state.screen === 'editor' && ed().nested) { answer('Cancel'); return; }
      if (state.screen === 'browser' && state.browser.popup) { state.browser.popup = null; rerender(); return; }
      if (state.screen === 'browser' && state.browser.view === 'detail') { state.browser.view = 'list'; rerender(); return; }
      if (state.screen === 'panels') { say('Esc: the rename panel closes, nothing changed'); return; }
      const cancel = (state.screen === 'confirm' ? CONFIRMS[state.confirm].cancel : state.screen === 'import' ? IMPORT[state.importStep]?.cancel : null) ?? 'Cancel';
      answer(state.screen === 'browser' ? 'Back' : cancel);
      return;
    }
    if (e.key === 'Enter' && e.target.matches?.('[data-bmp-field]')) {
      e.preventDefault();
      answer(state.screen === 'import' ? 'Next' : 'Save');
      return;
    }
    if (e.key === 'Enter' && e.target.matches?.('[data-bmp-rename-input]')) { say(state.panel === 'blank' ? 'Enter refused: name cannot be empty' : 'Enter: renamed'); return; }
    if ((e.key === 'Enter' || e.key === ' ') && e.target.matches?.('[data-bmp-open]')) { e.preventDefault(); e.target.click(); }
  });
}

/** New style classes (proposed UixBetterModsStyles; for the hand-over and the exporter). */
export const BETTERMODS_STYLE_CLASSES = [
  'bettermods.scrim', 'bettermods.body', 'bettermods.link', 'bettermods.header', 'bettermods.status', 'bettermods.popup',
  'bettermods.browse.row', 'bettermods.browse.logo', 'bettermods.dropdown.highlight', 'bettermods.input.focus', 'bettermods.highlight',
  'bettermods.toast', 'bettermods.toast.error', 'bettermods.toast.accent', 'bettermods.toast.error.accent',
  'bettermods.menu.entry',
];
