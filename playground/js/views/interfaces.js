import { btn, esc, header, icon, search, section, select, slider, sw } from './_html.js';
import { themeToCssVars } from '../theme.js';
import { initWidgets } from '../widgets/index.js';
import { SLOT_GRID, SLOT_STYLE, hotbarGeometry } from '../inventory.js';
import { wireChoiceGrid } from './inventory.js';
import * as I from '../interfaces.js';

// Same samples as the showcase's InterfacesView (icons are stand-ins for the rendered items). All geometry comes from
// js/interfaces.js; nothing here is synced with C# except through that module.

const CONTAINER_TITLE = 'Tree Hollow Contents of the Old Oak';
const CONTAINER_SLOTS = 18;
const CONTAINER_START = { columns: 4, visibleRows: 3 };
const CREATURE_SLOTS = 8;
/** The in-game content area is 652 wide: the container reserves 652 − creature width − 16 (= 407) x 310. */
const CONTENT_WIDTH = 652;
const ITEM_GAP = 16;
const RESERVED_HEIGHT = 310;
const HOTBAR_ACTIVE = 2;
const WATER = '#3a6ea5';

const ITEMS = {
  stick: { name: 'Stick', icon: 'leaf' },
  flint: { name: 'Flint', icon: 'gem' },
  pickaxe: { name: 'Copper pickaxe', icon: 'pickaxe' },
  ingot: { name: 'Copper ingot', icon: 'coin' },
  cobble: { name: 'Granite cobblestone', icon: 'layers' },
  grain: { name: 'Spelt grain', icon: 'leaf' },
  flour: { name: 'Spelt flour', icon: 'droplet' },
  firewood: { name: 'Firewood', icon: 'flame' },
  charcoal: { name: 'Charcoal', icon: 'moon' },
  knife: { name: 'Flint knife', icon: 'sword' },
  bone: { name: 'Bone', icon: 'grip' },
  grass: { name: 'Dry grass', icon: 'leaf' },
  meat: { name: 'Raw red meat', icon: 'heart' },
  carrot: { name: 'Carrot', icon: 'apple' },
  blueberry: { name: 'Blueberry', icon: 'droplet' },
  nugget: { name: 'Native copper nugget', icon: 'gem' },
  pot: { name: 'Cooking pot', icon: 'folder' },
  shirt: { name: 'Linen shirt', icon: 'user' },
  trousers: { name: 'Linen trousers', icon: 'user' },
  helmet: { name: 'Copper chain helmet', icon: 'shield' },
  chainmail: { name: 'Copper chain body armour', icon: 'shield' },
};

/** [item, quantity, durability?] per slot (null = empty). */
const CONTAINER = [
  ['stick', 24], ['flint', 7], ['pickaxe', 1, 0.6], ['ingot', 5], ['cobble', 32], ['grain', 12], ['firewood', 8], ['charcoal', 10],
  ['knife', 1, 0.3], ['bone', 3], ['grass', 20], ['meat', 4], ['carrot', 6], ['blueberry', 9], ['nugget', 14], null, ['flour', 4], null,
];
const CREATURE = [['grass', 32], ['stick', 16], ['firewood', 12], null, null, ['flint', 4], null, null];

const TOOL_MODES = [
  [['Single voxel', 'hammer'], ['Two voxels', 'pickaxe'], ['Four voxels', 'axe'], ['Eight voxels', 'shovel']],
  [['Rotate', 'refresh'], ['Flip', 'layers'], ['Rename', 'edit']],
];
const RECIPES = ['Knife blade', 'Axe head', 'Shovel head', 'Spear head', 'Arrowhead', 'Hoe head', 'Scythe head', 'Hammer head', 'Saw blade'];
const RECIPE_ICONS = ['sword', 'axe', 'shovel', 'arrow-up', 'arrow-up', 'leaf', 'moon', 'hammer', 'sliders'];

const WAYPOINT_COLORS = [
  '#e6194b', '#f58231', '#ffe119', '#bfef45', '#3cb44b', '#42d4f4', '#4363d8', '#911eb4', '#f032e6', '#a9a9a9', '#ffffff', '#000000',
  '#800000', '#9a6324', '#808000', '#469990', '#000075', '#fabed4', '#ffd8b1', '#fffac8', '#aaffc3', '#dcbeff',
];
const WAYPOINT_ICONS = [
  ['circle', 'info'], ['home', 'home'], ['cave', 'moon'], ['pick', 'pickaxe'], ['rocks', 'gem'], ['ruins', 'layers'],
  ['star1', 'star'], ['star2', 'sun'], ['trader', 'coin'], ['vessel', 'droplet'], ['bee', 'bell'], ['ladder', 'list'], ['spiral', 'refresh'],
];

/** Core windows: 48 backpack slots (8 rows, 7 visible: scrolls), crafting grid, character gear, death screen (3 lives, multiplayer). */
const BACKPACK_SLOTS = 48;
const CRAFTING = [['flint', 1], null, null, ['stick', 1], null, null, null, null, null];
const CRAFT_OUTPUT = ['knife', 1];
const GEAR = { 1: ['shirt', 1], 4: ['trousers', 1], 12: ['helmet', 1], 13: ['chainmail', 1] };
const DEATH_LIVES = 3;
const DEATH_BACKDROP = { maxWidth: 480, height: 330 };

const MAP_LAYERS = [['Players', true], ['Creatures', false], ['Waypoints', true], ['Prospecting', true, true], ['Translocators', false]];
const ORES = [['nativecopper', 'Native copper'], ['cassiterite', 'Cassiterite'], ['galena', 'Galena']];
const ORE_MARKERS = [[300, 60, 1], [340, 95, 1], [420, 70, 2], [470, 120, 3], [250, 200, 2], [520, 220, 1], [380, 255, 3], [210, 120, 1]];

// ---------- measuring (canvas, unscaled px: the stage applies the GUI scale) ----------

const measureCtx = document.createElement('canvas').getContext('2d');
let fonts = null;
let lastTheme = null;

function fontVars(theme) {
  const v = themeToCssVars(theme);
  const f = (size, role) => `${v[`--uix-weight-${role}`]} ${v[`--uix-text-${size}`]} ${v[`--uix-font-${role}`]}`;
  return {
    title: f('lg', 'heading'), // UixTitleBar.TitleFont
    deathTitle: f('lg', 'heading'), // UixDeathScreen title (Lg, heading weight)
    label: f('xs', 'body'), // TitleBarMovableSwitch.LabelFont
    sidebarLabel: f('sm', 'body'), // UixMapLayerSidebar.LabelFont
    section: f('xs', 'button'), // UixMapLayerSidebar.SectionFont
    name: `500 ${v['--uix-text-base']} ${v['--uix-font-family-medium']}`, // UixSelectorDialogs.NameFont
    xs: theme.typography.sizes.xs,
    settingsLabel: f('base', 'button'), // UixSettingsPanel row label (Base, button weight)
    settingsDesc: f('sm', 'body'), // row description (Sm, muted)
    settingsLabelLine: Math.ceil(theme.typography.sizes.base * 1.35),
    settingsDescLine: Math.ceil(theme.typography.sizes.sm * 1.35),
  };
}

function measure(text, font) {
  measureCtx.font = font;
  return measureCtx.measureText(text).width;
}

// ---------- building blocks ----------

const px = (r) => I.at(r);

function slot(r, entry, { cls = '', attrs = '' } = {}) {
  const [key, qty, dur] = entry ?? [];
  const item = key ? ITEMS[key] : null;
  const body = item
    ? `<span class="uix-slot__item">${icon(item.icon, { size: 26 })}</span>`
      + (qty > 1 ? `<span class="uix-slot__count">${qty}</span>` : '')
      + (dur !== undefined ? `<span class="uix-slot__durability" style="--d:${dur * 100}%;--h:${Math.round(dur * 120)}"></span>` : '')
    : '';
  const title = item ? ` title="${esc(item.name)}${qty > 1 ? ` ×${qty}` : ''}"` : '';
  return `<div class="uix-slot ${cls}" style="left:${r.x}px;top:${r.y}px"${title}${attrs}>${body}</div>`;
}

function glyphCell(r, name, glyph) {
  return `<div class="uix-slot" style="left:${r.x}px;top:${r.y}px" data-name="${esc(name)}" aria-label="${esc(name)}"><span class="uix-iface-glyph">${icon(glyph, { size: 26 })}</span></div>`;
}

/** Title bar placeholder; layoutTitleBars() positions title / label / switch / close (needs the theme fonts). */
function titleBar(title, width, { barHeight = I.DIALOG_SHELL.titleBarHeight, movable = false } = {}) {
  const close = I.closeIconRect(width);
  return `<div class="uix-iface-titlebar" style="width:${width}px;height:${barHeight}px" data-title="${esc(title)}" data-width="${width}" data-bar-height="${barHeight}">
    <span class="uix-iface-titlebar__title"></span>
    <span class="uix-iface-titlebar__label" data-toggle>Movable</span>
    <button type="button" class="uix-iface-switch" role="switch" aria-checked="${movable}" aria-label="Movable" data-toggle></button>
    <button type="button" class="uix-iface-titlebar__close" style="${px(close)}" aria-label="Close" data-close>${icon('x', { size: 14 })}</button>
  </div>`;
}

/** UixThemedDialogTitleBar layout: title ellipsized to TitleMaxWidth (tooltip with the full title), label + switch. */
function layoutTitleBar(bar, f) {
  const width = Number(bar.dataset.width);
  const barHeight = Number(bar.dataset.barHeight);
  const title = bar.dataset.title;
  const label = bar.querySelector('.uix-iface-titlebar__label');
  const labelWidth = Math.ceil(measure(label.textContent, f.label));
  const l = I.titleBarSwitchLayout(width, barHeight, labelWidth, Math.ceil(f.xs * 1.2));
  const titleEl = bar.querySelector('.uix-iface-titlebar__title');
  titleEl.textContent = title;
  titleEl.style.cssText = `left:${I.TITLE_BAR.titlePaddingLeft}px;max-width:${l.titleMaxWidth}px;height:${barHeight - 1}px;line-height:${barHeight - 1}px`;
  if (measure(title, f.title) > l.titleMaxWidth) titleEl.dataset.tooltip = title;
  else delete titleEl.dataset.tooltip;
  label.hidden = !l.showLabel;
  label.style.cssText = `left:${l.label.x}px;top:${l.label.y + l.label.h / 2}px`;
  const track = bar.querySelector('.uix-iface-switch');
  track.style.cssText = `${px(l.track)};--_u:${l.unit}`;
}

function windowHtml(id, width, height, title, body, { barHeight, movable = false, extra = '' } = {}) {
  return `<div class="uix-iface-window" data-window="${id}" style="width:${width}px;height:${height}px"${extra}>
    ${title ? titleBar(title, width, { barHeight, movable }) : ''}${body}</div>`;
}

const item = (caption, inner) => `<figure class="uix-iface-item"><figcaption>${caption}</figcaption>${inner}</figure>`;

const text = (r, content, { muted = false, center = false, style = '' } = {}) =>
  `<p class="uix-iface-text${muted ? ' uix-iface-text--muted' : ''}${center ? ' uix-iface-text--center' : ''}" style="left:${r.x}px;top:${r.y}px;width:${r.w}px;${style}">${content}</p>`;

function arrowGauge(r, period) {
  const g = I.progressArrow({ ...r, x: 0, y: 0 });
  return `<div class="uix-iface-gauge" style="${px(r)}" data-gauge="up" data-period="${period}">
    <div class="uix-iface-gauge__track" style="${px(g.track)}"><div class="uix-iface-gauge__fill"></div></div>
    <div class="uix-iface-gauge__head" style="${px(g.head)}">${icon('chevron-right', { size: g.head.w, stroke: 3 })}</div></div>`;
}

/** Static crafting arrow (UixMachineSymbols.RenderCraftingArrow): solid muted pill + chevron down, no animation. */
function craftingArrow(r) {
  const g = I.downArrow({ ...r, x: 0, y: 0 });
  return `<div class="uix-iface-gauge uix-iface-gauge--static" style="${px(r)}">
    <div class="uix-iface-gauge__track" style="${px(g.track)}"></div>
    <div class="uix-iface-gauge__head" style="${px(g.head)}">${icon('chevron-down', { size: g.head.w, stroke: 3 })}</div></div>`;
}

function flameGaugeHtml(r, period) {
  const g = I.flameGauge({ ...r, x: 0, y: 0 });
  const iconRect = { x: g.iconCenterX - g.iconSize / 2, y: g.iconCenterY - g.iconSize / 2, w: g.iconSize, h: g.iconSize };
  return `<div class="uix-iface-gauge" style="${px(r)}" data-gauge="down" data-period="${period}">
    <div class="uix-iface-gauge__flame" style="${px(iconRect)}">${icon('flame', { size: g.iconSize })}</div>
    <div class="uix-iface-gauge__track" style="${px(g.bar)}"><div class="uix-iface-gauge__fill uix-iface-gauge__fill--fuel"></div></div></div>`;
}

const inset = (r) => `<div class="uix-iface-inset" style="${px(r)}"></div>`;

function grip(g) {
  const { dotSize, dotStep } = I.RESIZE_GRIP;
  const r = g.grip.x + g.grip.w;
  const b = g.grip.y + g.grip.h;
  const dots = [];
  for (let a = 0; a < 3; a++) {
    for (let c = 0; a + c < 3; c++) dots.push(`<i class="uix-iface-grip" style="left:${r - dotSize - a * dotStep}px;top:${b - dotSize - c * dotStep}px;width:${dotSize}px;height:${dotSize}px"></i>`);
  }
  return dots.join('');
}

function scrollbar(g) {
  const w = I.SCROLLBAR.thumbWidth;
  const track = { x: g.scrollbar.x + (g.scrollbar.w - w) / 2, y: g.scrollbar.y, w, h: g.scrollbar.h };
  const thumb = { ...track, h: track.h * Math.max(0.05, g.visibleRows / g.rows) };
  return `<i class="uix-iface-scrollbar__track" style="${px(track)}"></i><i class="uix-iface-scrollbar__thumb" style="${px(thumb)}"></i>`;
}

// ---------- windows ----------

/** The resizable slot grid window body for a size (UixSlotGridDialogLayout.Compute). */
function slotGridBody(slots, size) {
  const g = I.slotGridGeometry(slots.length, size);
  const { pitch } = I.SLOT_GRID_DIALOG;
  const visible = Math.min(g.slotCount, g.columns * g.visibleRows);
  const cells = [];
  for (let i = 0; i < visible; i++) cells.push(slot({ x: g.grid.x + (i % g.columns) * pitch, y: g.grid.y + Math.floor(i / g.columns) * pitch }, slots[i]));
  return { g, html: inset(g.inset) + cells.join('') + (g.scrollable ? scrollbar(g) : '') + grip(g) };
}

function slotGridWindow(id, title, slots, size) {
  const { g, html } = slotGridBody(slots, size);
  return windowHtml(id, g.width, g.height, title, html, { extra: ` data-columns="${g.columns}" data-rows="${g.visibleRows}" data-handle="none"` });
}

function quern() {
  const l = I.quernLayout();
  return item('Quern', windowHtml('quern', l.width, l.height, 'Quern',
    arrowGauge(l.progress, 4) + slot(l.inputSlot, ['grain', 16]) + slot(l.outputSlot, ['flour', 3])));
}

function barrel() {
  const l = I.barrelLayout();
  const level = 10 / 50; // UixMachineGauges.LiquidFraction(1000, 100, 50)
  const t = l.contentText;
  const body = slot(l.inputSlot, ['meat', 4])
    + `<div style="${px(l.sealButton)};display:flex">${btn('Seal', { variant: 'secondary', size: 'sm', attrs: 'data-report="Barrel: Seal" style="width:100%"' })}</div>`
    + `<div class="uix-iface-liquid" style="${px(l.meter)};--level:${level};--_liquid:${WATER}"><i class="uix-iface-liquid__fill"></i><i class="uix-iface-liquid__line"></i></div>`
    + inset(l.contentPanel)
    + text(t, 'Contents:<br>10 litres of Water')
    + text({ ...t, y: t.y + 60 }, 'Contents will seal into a recipe after the curing time.', { muted: true });
  return item('Barrel', windowHtml('barrel', l.width, l.height, 'Barrel', body));
}

function firepit() {
  const l = I.firepitLayout(4, true);
  const { pitch } = I.MACHINE_DIALOG;
  const cooking = [['meat', 1], ['carrot', 1], ['carrot', 1], null].map((e, i) =>
    slot({ x: l.cookingSlots.x + (i % l.cookingColumns) * pitch, y: l.cookingSlots.y + Math.floor(i / l.cookingColumns) * pitch }, e));
  const body = flameGaugeHtml(l.flame, 12) + arrowGauge(l.progress, 6)
    + text(l.outputText, 'Contents: 3 ingredients. Will create 1 serving of Meat stew.')
    + cooking.join('')
    + slot(l.fuelSlot, ['firewood', 6]) + slot(l.oreSlot, ['pot', 1]) + slot(l.outputSlot, null)
    + text(l.oreTemperature, '612°C', { muted: true, center: true })
    + text(l.fuelTemperature, '740°C', { muted: true });
  return item('Firepit (with a cooking pot)', windowHtml('firepit', l.width, l.height, 'Firepit', body));
}

function toolMode(f) {
  const maxName = Math.max(...TOOL_MODES.flat().map(([name]) => measure(name, f.name)));
  const l = I.toolModeLayout(TOOL_MODES.map((line) => line.length), maxName);
  const cells = TOOL_MODES.flatMap((line, k) => {
    const r = l.line(k, line.length);
    return line.map(([name, glyph], n) => glyphCell({ x: r.x + n * I.SELECTOR_DIALOG.pitch, y: r.y }, name, glyph));
  });
  const name = `<span class="uix-iface-name" style="${px(l.name)}" data-hover-name data-fallback="${esc(TOOL_MODES[0][0][0])}">${esc(TOOL_MODES[0][0][0])}</span>`;
  return item('Tool mode', windowHtml('toolmode', l.width, l.height, null, cells.join('') + name));
}

function recipeSelector() {
  const l = I.recipeSelectorLayout(RECIPES.length);
  const { pitch } = I.SELECTOR_DIALOG;
  const cells = RECIPES.map((name, i) => {
    const r = { x: l.grid.x + (i % l.columns) * pitch, y: l.grid.y + Math.floor(i / l.columns) * pitch };
    return `<div class="uix-slot" style="left:${r.x}px;top:${r.y}px" data-name="${esc(name)}" title="${esc(name)}"><span class="uix-slot__item">${icon(RECIPE_ICONS[i], { size: 26 })}</span></div>`;
  });
  const body = inset(l.inset) + cells.join('')
    + `<span class="uix-iface-name" style="${px(l.name)}" data-hover-name data-fallback="${esc(RECIPES[0])}">${esc(RECIPES[0])}</span>`
    + text(l.description, 'Knap a flint stone into the outlined shape.', { muted: true })
    + text(l.ingredient, 'Requires 1 x Flint');
  return item('Recipe selector', windowHtml('recipe', l.width, l.height, 'Select Recipe', body));
}

// ---------- core windows (UixInventoryDialogLayout / UixCharacterDialogLayout / UixDeathScreenLayout) ----------

/** Static themed scrollbar at a fraction (the in-game UixScrollbar; a full inert track when nothing scrolls). */
function staticScrollbar(r, fraction) {
  const w = I.SCROLLBAR.thumbWidth;
  const track = { x: r.x + (r.w - w) / 2, y: r.y, w, h: r.h };
  const thumb = fraction < 1 ? `<i class="uix-iface-scrollbar__thumb" style="${px({ ...track, h: track.h * Math.max(0.05, fraction) })}"></i>` : '';
  return `<i class="uix-iface-scrollbar__track" style="${px(track)}"></i>${thumb}`;
}

function inventoryWindow() {
  const g = I.inventoryDialogLayout(BACKPACK_SLOTS);
  const { pitch } = I.SLOT_GRID_DIALOG;
  const V = I.INVENTORY_DIALOG;
  const visible = Math.min(g.slotCount, V.columns * g.visibleRows);
  const cells = [];
  for (let i = 0; i < visible; i++) cells.push(slot({ x: g.grid.x + (i % V.columns) * pitch, y: g.grid.y + Math.floor(i / V.columns) * pitch }, CONTAINER[i]));
  const crafting = CRAFTING.map((e, i) => slot({ x: g.craftingGrid.x + (i % V.craftingColumns) * pitch, y: g.craftingGrid.y + Math.floor(i / V.craftingColumns) * pitch }, e));
  const body = inset(g.inset) + cells.join('') + staticScrollbar(g.scrollbar, g.scrollable ? g.visibleRows / g.rows : 1)
    + crafting.join('') + craftingArrow(g.craftingArrow) + slot(g.outputSlot, CRAFT_OUTPUT);
  return item('Inventory and Crafting (survival)', windowHtml('inventory', g.width, g.height, 'Inventory and Crafting', body));
}

/** Stats drawer sample rows (UixCharacterStatsDrawer order; bars out of DRAWER_BAR_MAX). */
const DRAWER_ROWS = [
  ['header', 'Nutrition'], ['bar', 'Fruit', 900], ['bar', 'Vegetables', 420], ['bar', 'Grain', 1250], ['bar', 'Protein', 260], ['bar', 'Dairy', 0],
  ['header', 'Physical'], ['value', 'Health Points', '12.5 / 15'], ['value', 'Satiety', '1120 / 1500'], ['value', 'Body Temperature', '37°C'],
  ['value', 'Walk speed', '100%'], ['value', 'Healing effectiveness', '100%'], ['value', 'Hunger rate', '100%'],
  ['value', 'Ranged Accuracy', '100%'], ['value', 'Ranged Charge Speed', '100%'],
];
const DRAWER_BAR_MAX = 1500;

/** The stats drawer's open / close tab (UixDrawerToggle) at a host-relative rect. */
function drawerToggle(r, open) {
  return `<button type="button" class="uix-iface-drawer-toggle" style="${px(r)}" aria-label="${open ? 'Hide' : 'Show'} stats" aria-expanded="${open}" data-report="Character window: stats drawer ${open ? 'close' : 'open'} tab">${icon(open ? 'chevron-left' : 'chevron-right', { size: I.CHARACTER_STATS_DRAWER.toggleWidth - 2 })}</button>`;
}

/** UixCharacterStatsDrawer: the drawer flush with the window's right edge (left = window width), as tall as the window. */
function statsDrawer(theme, left, windowHeight) {
  const d = I.statsDrawerLayout(windowHeight, DRAWER_ROWS.map(([kind]) => kind));
  const S = I.CHARACTER_STATS_DRAWER;
  const lineH = Math.ceil(theme.typography.sizes.sm * theme.typography['line-height']);
  const textOffset = Math.max(0, Math.floor((S.rowHeight - lineH) / 2));
  const v = d.viewport;
  const abs = (r, dy = 0) => ({ x: v.x + r.x, y: v.y + r.y + dy, w: r.w, h: r.h });
  const body = d.rows.map((r, i) => {
    const [kind, label, value] = DRAWER_ROWS[i];
    if (kind === 'header') {
      return text(abs(r.label, Math.max(0, r.label.h - S.rowHeight) + textOffset), label, { style: 'font-weight:var(--uix-weight-button)' });
    }
    const labelHtml = text(abs(r.label, textOffset), label, { muted: true });
    if (kind === 'bar') return labelHtml + hudStatbar(theme, label, 'food', value, DRAWER_BAR_MAX, DRAWER_BAR_MAX / 10, { size: { w: r.value.w, h: r.value.h }, at: abs(r.value) });
    return labelHtml + text(abs(r.value, textOffset), value);
  }).join('');
  return `<div class="uix-iface-window uix-iface-drawer" data-window="statsdrawer" style="position:absolute;left:${left}px;top:0;width:${d.width}px;height:${d.height}px">${body}</div>`
    + `<div style="position:absolute;left:${left}px;top:0">${drawerToggle(d.toggle, true)}</div>`;
}

function characterWindow(theme, drawerOpen) {
  const g = I.characterDialogLayout(I.CHARACTER_DIALOG.tabStripHeight, true);
  const { pitch } = I.SLOT_GRID_DIALOG;
  const column = (r, ids) => ids.map((id, i) => slot({ x: r.x, y: r.y + i * pitch }, GEAR[id] ?? null)).join('');
  const tabs = `<div class="uix-tabs uix-iface-tabs" data-uix="tabs" style="${px(g.tabs)};--uix-iface-tab-height:${I.CHARACTER_DIALOG.tabHeight}px"><div class="uix-tabs__list" role="tablist">`
    + ['Character', 'Traits'].map((name, i) => `<button type="button" class="uix-tab" role="tab" aria-selected="${i === 0}" data-report="Character window: tab ${name}">${name}</button>`).join('')
    + '</div></div>';
  const body = tabs
    + slot(g.armorHead, GEAR[12]) + slot(g.armorBody, GEAR[13]) + slot(g.armorLegs, null)
    + column(g.leftSlots, [0, 1, 2, 11, 3, 4])
    + inset(g.inset) + text({ ...g.inset, y: g.inset.y + g.inset.h / 2 - 10 }, '(player model)', { muted: true, center: true })
    + column(g.rightSlots, [6, 7, 8, 10, 5, 9]);
  const win = windowHtml('character', g.width, g.height, 'Tyron - Commoner', body);
  const drawerWidth = drawerOpen ? I.CHARACTER_STATS_DRAWER.width : 0;
  const extra = drawerOpen ? statsDrawer(theme, g.width, g.height) : drawerToggle(I.statsDrawerToggleRect(g.width, g.height), false);
  const width = g.width + drawerWidth + I.CHARACTER_STATS_DRAWER.toggleWidth;
  return item(drawerOpen ? 'Character window + stats drawer (open)' : 'Character window (stats drawer closed)',
    `<div class="uix-iface-drawer-host" style="width:${width}px;height:${g.height}px">${win}${extra}</div>`);
}

function deathScreen(theme, f, contentWidth) {
  const areaWidth = Math.min(contentWidth, DEATH_BACKDROP.maxWidth);
  const lineH = (size) => Math.ceil(theme.typography.sizes[size] * theme.typography['line-height']);
  const title = `Congratulations, you died! ${DEATH_LIVES} lives left.`;
  const cardWidth = I.deathCardWidth(areaWidth);
  const content = cardWidth - 2 * I.DEATH_SCREEN.padding;
  const titleLines = Math.max(1, Math.ceil(measure(title, f.deathTitle) / content));
  const g = I.deathScreenLayout(I.deathScreenActions(DEATH_LIVES, false), titleLines * lineH('lg'), lineH('sm'), theme.spacing.base * 9,
    areaWidth, DEATH_BACKDROP.height, 1);
  const cx = Math.floor((areaWidth - g.width) / 2);
  const cy = Math.floor((DEATH_BACKDROP.height - g.height) / 2 + g.offsetY);
  const buttons = g.buttons.map((b) => {
    const respawn = b.action === 'respawn';
    const label = respawn ? 'Respawn' : 'Rage Quit';
    return `<div style="${px(b.rect)};display:flex">${btn(label, { variant: respawn ? 'primary' : 'outline', attrs: `data-report="Death screen: ${label}" style="width:100%"` })}</div>`;
  }).join('');
  const card = `<div class="uix-iface-window" data-window="death" style="left:${cx}px;top:${cy}px;width:${g.width}px;height:${g.height}px;position:absolute">
    ${text(g.title, esc(title), { center: true, style: 'font-family:var(--uix-font-heading);font-weight:var(--uix-weight-heading);font-size:var(--uix-text-lg)' })}
    ${text(g.countdown, '42 in-game minutes left for revival', { muted: true, center: true })}${buttons}</div>`;
  return `<figure class="uix-iface-item" data-death-item><figcaption>Death screen (${DEATH_LIVES} lives left)</figcaption><div class="uix-iface-backdrop" style="width:${areaWidth}px;height:${DEATH_BACKDROP.height}px">${card}</div></figure>`;
}

/** Same rows as UixWaypointDialogs.Build (the playground's controls stand in for UixTextInput / UixSwitch / UixChoiceGrid / UixButton). */
function waypoint(theme, edit) {
  const W = I.WAYPOINT_DIALOG;
  const width = W.contentWidth + 2 * W.padding;
  const line = Math.ceil(theme.typography.sizes.sm * theme.typography['line-height']);
  const inputHeight = theme.spacing.base * 9;
  const buttonHeight = theme.spacing.base * 9;
  const switchRow = Math.max(I.FORM_SWITCH.switchHeight, line);
  const gridHeight = (count, cell, gap) => {
    const cols = Math.max(1, Math.floor((W.contentWidth + gap) / (cell + gap)));
    const rows = Math.ceil(count / cols);
    return rows * cell + Math.max(0, rows - 1) * gap;
  };
  const colorHeight = gridHeight(WAYPOINT_COLORS.length, W.colorCell, W.colorGap);
  const iconHeight = gridHeight(WAYPOINT_ICONS.length, W.iconCell, W.iconGap);
  const ring = 2 + 2; // UixChoiceGrid.RingOffset + 2
  let y = W.contentTop;
  const nameY = y;
  y += inputHeight + W.rowGap;
  const switchY = y;
  y += switchRow + W.rowGap;
  const colorLabelY = y;
  y += line + W.labelGap;
  const colorY = y;
  y += colorHeight + W.rowGap + ring;
  const iconLabelY = y;
  y += line + W.labelGap;
  const iconY = y;
  y += iconHeight + W.rowGap + 4;
  const buttonY = y;
  const height = buttonY + buttonHeight + W.padding;
  const report = (what) => `${edit ? 'Edit' : 'Add'} waypoint: ${what}`;
  const grid = (swatch) => {
    const items = swatch ? WAYPOINT_COLORS : WAYPOINT_ICONS;
    const selected = swatch ? (edit ? 1 : 6) : (edit ? 3 : 1);
    const cell = swatch ? W.colorCell : W.iconCell;
    const cells = items.map((it, i) => {
      const label = swatch ? it : it[0];
      return `<button type="button" class="uix-choicegrid__cell uix-choicegrid__cell--${swatch ? 'swatch' : 'glyph'}" role="radio" aria-checked="${i === selected}" tabindex="${i === selected ? 0 : -1}" aria-label="${esc(label)}" title="${esc(label)}" data-value="${esc(label)}"${swatch ? ` style="--_c:${it}"` : ''}>${swatch ? '' : icon(it[1], { size: cell - 6 })}</button>`;
    });
    return `<div class="uix-choicegrid" role="radiogroup" aria-label="${swatch ? 'Colour' : 'Icon'}" data-choice="${edit ? 'Edit' : 'Add'} waypoint ${swatch ? 'colour' : 'icon'}" style="--_cell:${cell}px;--_gap:${swatch ? W.colorGap : W.iconGap}px;padding:0;overflow:visible">${cells.join('')}</div>`;
  };
  const P = W.padding;
  const closeRect = { x: width - W.closeRightInset - W.closeSize, y: (W.titleBarHeight - 1 - W.closeSize) / 2, w: W.closeSize, h: W.closeSize };
  const at = (x, yy, w, h) => `left:${x}px;top:${yy}px;width:${w}px${h ? `;height:${h}px` : ''}`;
  const body = `<div class="uix-iface-titlebar" style="width:${width}px;height:${W.titleBarHeight}px"><span class="uix-iface-titlebar__title" style="left:${I.TITLE_BAR.titlePaddingLeft}px;height:${W.titleBarHeight - 1}px;line-height:${W.titleBarHeight - 1}px">${edit ? 'Modify waypoint' : 'Add waypoint'}</span></div>`
    + `<div style="${at(closeRect.x, closeRect.y, closeRect.w, closeRect.h)}">${btn('', { variant: 'ghost', size: 'sm', iconName: 'x', attrs: `data-report="${report('close')}" aria-label="Close" style="width:${W.closeSize}px;height:${W.closeSize}px;min-width:0;padding:0"` })}</div>`
    + `<span class="uix-iface-text" style="${at(P, nameY + (inputHeight - line) / 2, W.labelWidth)}">Name</span>`
    + `<input class="uix-input" style="${at(P + W.labelWidth, nameY, W.contentWidth - W.labelWidth, inputHeight)}" value="${edit ? 'Copper deposit' : 'Home'}" aria-label="Name">`
    + `<div style="${at(P, switchY, W.contentWidth / 2)}">${sw('Pinned', { checked: edit })}</div>`
    + (edit ? '' : `<div style="${at(P + W.contentWidth / 2, switchY, W.contentWidth / 2)}">${sw('Suggest saved', { checked: true })}</div>`)
    + `<span class="uix-iface-text" style="${at(P, colorLabelY, W.contentWidth)}">Colour</span>`
    + `<div style="${at(P, colorY, W.contentWidth, colorHeight)}">${grid(true)}</div>`
    + `<span class="uix-iface-text" style="${at(P, iconLabelY, W.contentWidth)}">Icon</span>`
    + `<div style="${at(P, iconY, W.contentWidth, iconHeight)}">${grid(false)}</div>`
    + `<div style="${at(P, buttonY, W.buttonWidth)}">${btn('Cancel', { variant: 'outline', attrs: `data-report="${report('Cancel')}" style="width:100%"` })}</div>`
    + (edit ? `<div style="${at(P + (W.contentWidth - W.buttonWidth) / 2, buttonY, W.buttonWidth)}">${btn('Delete', { variant: 'danger', attrs: `data-report="${report('Delete')}" style="width:100%"` })}</div>` : '')
    + `<div style="${at(P + W.contentWidth - W.buttonWidth, buttonY, W.buttonWidth)}">${btn('Save', { attrs: `data-report="${report('Save')}" style="width:100%"` })}</div>`;
  return item(edit ? 'Edit waypoint' : 'Add waypoint', `<div class="uix-iface-window" data-window="waypoint-${edit ? 'edit' : 'add'}" style="width:${width}px;height:${height}px;user-select:auto">${body}</div>`);
}

function worldMap(f, theme) {
  const S = I.MAP_SIZING;
  const SB = I.MAP_SIDEBAR;
  const map = { x: S.vanillaPadding, y: S.vanillaMapTop + S.vanillaPadding, w: 560, h: 300 };
  const size = I.mapDialogSize(map);
  const well = { x: map.x - I.MAP_FRAME.insetOutset, y: map.y - I.MAP_FRAME.insetOutset, w: map.w + 2 * I.MAP_FRAME.insetOutset, h: map.h + 2 * I.MAP_FRAME.insetOutset };
  const widest = Math.max(...MAP_LAYERS.map(([name]) => measure(name, f.sidebarLabel)));
  const panelWidth = I.sidebarWidth(widest, measure('Map layers', f.section));
  const titleHeight = Math.ceil(f.xs * 1.2);
  const controlHeight = theme.spacing.base * 9;
  const extras = I.sidebarExtrasHeight(titleHeight, controlHeight);
  const pct = (a, b, c, d) => `left:${a * 100}%;top:${b * 100}%;width:${c * 100}%;height:${d * 100}%`;
  const oreColors = ['var(--uix-color-warning)', 'var(--uix-color-text-muted)', 'color-mix(in srgb, var(--uix-color-danger), var(--uix-color-warning) 40%)'];
  const markers = ORE_MARKERS.map(([x, y, ore]) => `<i class="uix-iface-map__marker" data-ore="${ore}" style="left:${x}px;top:${y}px;background:${oreColors[ore - 1]}"></i>`).join('');
  const terrain = `<i class="uix-iface-map__hill" style="${pct(0.55, 0.12, 0.32, 0.38)}"></i><i class="uix-iface-map__water" style="${pct(0.38, 0.58, 0.3, 0.28)}"></i><i class="uix-iface-map__water" style="${pct(0.62, 0.48, 0.035, 0.2)}"></i>`;
  const sidebar = `<div class="uix-iface-sidebar" data-sidebar style="left:${map.x + SB.inset}px;top:${map.y + SB.inset}px;width:${panelWidth}px"
    data-extras-height="${extras}" data-title-height="${titleHeight}" data-control-height="${controlHeight}"></div>`;
  const body = `<div class="uix-iface-mapwell" style="${px(well)}"></div><div class="uix-iface-map" style="${px(map)}">${terrain}${markers}</div>${sidebar}`;
  return item('World map', windowHtml('worldmap', size.w, size.h, 'World Map', body, { barHeight: I.TITLE_BAR.vanillaTitleBarHeight }));
}

/** UixMapLayerSidebar: header + chevron, check rows, extras (divider, title, ore filter) while Prospecting is on. */
function renderSidebar(el, state) {
  const SB = I.MAP_SIDEBAR;
  const width = parseFloat(el.style.width);
  const rowsHeight = I.sidebarRowsHeight(state.layers.length, state.collapsed);
  const showExtras = !state.collapsed && state.layers.some((l) => l[2] && l[1]);
  const extras = Number(el.dataset.extrasHeight);
  const inner = width - 2 * SB.padding;
  const parts = [`<button type="button" class="uix-iface-sidebar__header" data-header style="left:${SB.padding / 2}px;top:${SB.padding}px;width:${width - SB.padding}px;height:${SB.headerHeight}px;padding:0 ${SB.padding / 2}px" aria-expanded="${!state.collapsed}"><span>Map layers</span>${icon(state.collapsed ? 'chevron-down' : 'chevron-up', { size: SB.chevronSize })}</button>`];
  if (!state.collapsed) {
    state.layers.forEach(([name, on], i) => parts.push(`<button type="button" class="uix-iface-sidebar__row" role="checkbox" aria-checked="${on}" data-row="${i}" style="left:${SB.padding / 2}px;top:${I.sidebarRowTop(i)}px;width:${width - SB.padding}px;height:${SB.rowHeight}px;padding-left:${SB.padding / 2}px"><span class="uix-iface-sidebar__check">${icon('check', { size: SB.checkSize - 2, stroke: 2 })}</span>${esc(name)}</button>`));
  }
  if (showExtras) {
    const top = I.sidebarRowsHeight(state.layers.length, false);
    const title = Number(el.dataset.titleHeight);
    parts.push(`<i class="uix-iface-sidebar__divider" style="left:${SB.padding}px;top:${top}px;width:${inner}px"></i>`);
    parts.push(`<span class="uix-iface-sidebar__title" style="left:${SB.padding}px;top:${top + SB.sectionGap}px">Prospecting</span>`);
    parts.push(`<div style="left:${SB.padding}px;top:${top + I.sidebarExtrasControlTop(title)}px;width:${inner}px">${select({ label: 'Ore filter', options: [{ value: '0', label: 'Everything' }, ...ORES.map(([, label], i) => ({ value: String(i + 1), label }))], value: String(state.ore) })}</div>`);
  }
  el.innerHTML = parts.join('');
  el.style.height = `${rowsHeight + (showExtras ? extras : 0)}px`;
}

function hotbar() {
  const g = hotbarGeometry();
  const at = (r) => ({ x: r.x, y: r.y });
  const slots = [slot(at(g.offhand), null)].concat(g.hotbar.map((r, i) => slot(at(r), CONTAINER[i], { cls: i === HOTBAR_ACTIVE ? 'is-selected' : '' })));
  return `<div style="overflow-x:auto;padding:8px 0 16px"><div class="uix-hotbar" style="width:${g.panel.w}px;height:${g.panel.h}px">${slots.join('')}</div></div>`;
}

// ---------- restyled vanilla elements (tier B global restyle) ----------

// Vanilla defaults (not BetterUIX constants): GuiElementSwitch square 30 + padding 4, GuiElementScrollbar width 20,
// GuiElementItemSlotGridBase slot 48 + padding 3. Same samples as the showcase's InterfacesView.ComposeLegacyElements.
const VANILLA_SWITCH = { size: 30, padding: 4 };
const VANILLA_SCROLLBAR_WIDTH = 20;
const COMPACT_SCROLLBAR_WIDTH = 10;
const VANILLA_SLOT = { size: 48, padding: 3 };
const LEGACY_HEIGHT = 130;
const SHADE_PADDING = 8;
const LEGACY_SLOT_COLORS = [null, '#c2ffe8', '#74ffca', '#b3975b', '#5fbed4'];
const LEGACY_INSET_WIDTH = 180;
const LEGACY_BAR_GAP = 4;
const LEGACY_SWITCH_GAP = 12;
const LEGACY_SWITCHES = [[false, true, '1 (starts off)'], [true, true, '2 (starts on)'], [false, false, '3 (disabled off)'], [true, false, '4 (disabled on)']];

/** A restyled vanilla scrollbar (UixLegacyScrollbarLayout at hover 0 and 1; the CSS switches on :hover / dragging). */
function legacyScrollbar(r, compact, visible, total, name) {
  const inner = { x: 0, y: 0, w: r.w, h: r.h };
  const handle = I.vanillaHandleHeight(r.h, visible, total);
  const g0 = I.legacyScrollbarGeometry(inner, 0, handle, 0, compact);
  const g1 = I.legacyScrollbarGeometry(inner, 0, handle, 1, compact);
  return `<div class="uix-iface-legacy-sb" style="${px(r)};--x0:${g0.track.x}px;--w0:${g0.width}px;--x1:${g1.track.x}px;--w1:${g1.width}px" data-legacy-sb="${name}" data-handle-height="${handle}">
    <i class="uix-iface-legacy-sb__track" style="height:${g0.track.h}px"></i><i class="uix-iface-legacy-sb__thumb" style="height:${g0.thumb.h}px;top:0"></i></div>`;
}

function legacySwitch(on, enabled, name) {
  const g = I.legacySwitchGeometry(0, 0, VANILLA_SWITCH.size, VANILLA_SWITCH.padding);
  return `<div class="uix-iface-legacy-square" style="width:${VANILLA_SWITCH.size}px;height:${VANILLA_SWITCH.size}px">
    <button type="button" class="uix-iface-switch" role="switch" aria-checked="${on}" aria-label="Vanilla switch ${name}" data-legacy-switch="${name}"${enabled ? '' : ' disabled'} style="${px(g.track)};--_u:${g.unit}"></button></div>`;
}

function legacyElements(theme) {
  const card = (cls, w, h) => `<div class="uix-iface-legacy-host" style="width:${w}px;height:${h}px"><div class="uix-iface-legacy-bg ${cls}" style="left:${SHADE_PADDING}px;top:${SHADE_PADDING}px;width:${w - 2 * SHADE_PADDING}px;height:${h - 2 * SHADE_PADDING}px"></div></div>`;
  const insetBox = (w, brightness) => `<div class="uix-iface-legacy-inset" style="width:${w}px;height:${LEGACY_HEIGHT}px;background:${I.legacyInsetFill(theme, brightness)}"></div>`;
  const withBar = (w, brightness, barWidth, compact, ratio, name) => `<div class="uix-iface-legacy-host" style="width:${w + LEGACY_BAR_GAP + barWidth}px;height:${LEGACY_HEIGHT}px">${insetBox(w, brightness)}${legacyScrollbar({ x: w + LEGACY_BAR_GAP, y: 0, w: barWidth, h: LEGACY_HEIGHT }, compact, LEGACY_HEIGHT, LEGACY_HEIGHT * ratio, name)}</div>`;
  const switches = `<div class="uix-iface-legacy-switches" style="gap:${LEGACY_SWITCH_GAP}px">${LEGACY_SWITCHES.map(([on, enabled, name]) => legacySwitch(on, enabled, name)).join('')}</div>`;
  const pitch = VANILLA_SLOT.size + VANILLA_SLOT.padding;
  const slots = LEGACY_SLOT_COLORS.map((hex, i) => `<div class="uix-iface-legacy-slot" style="left:${i * pitch}px;width:${VANILLA_SLOT.size}px;height:${VANILLA_SLOT.size}px;background:${I.vanillaSlotTint(theme, hex)}" title="${hex ?? 'plain slot'}"></div>`).join('');
  const grid = `<div class="uix-iface-legacy-host" style="width:${LEGACY_SLOT_COLORS.length * pitch - VANILLA_SLOT.padding}px;height:${VANILLA_SLOT.size}px">${slots}</div>`;
  return `<div class="uix-iface-row">${item('AddShadedDialogBG', card('uix-iface-legacy-bg--shaded', 200, LEGACY_HEIGHT))}${item('AddDialogBG (no shade)', card('', 200, LEGACY_HEIGHT))}${item('AddInset 0.85 + scrollbar', withBar(LEGACY_INSET_WIDTH, 0.85, VANILLA_SCROLLBAR_WIDTH, false, 3, 'vertical'))}${item('AddInset 0.5 + compact bar', withBar(LEGACY_INSET_WIDTH, 0.5, COMPACT_SCROLLBAR_WIDTH, true, 2, 'compact'))}${item('AddSwitch (4 states)', switches)}${item('AddItemSlotGrid, hex tints', grid)}</div>`;
}

// ---------- HUD (batch 2) ----------

// Same samples as the showcase's InterfacesView.ComposeHudSection (bars 300 x 10; in game 348.5 x 10). The mod colour is
// the showcase's { 0.25, 0.55, 0.85 }. Vanilla call patterns: DrawHotkey spacing 3 / padding 4 (VTML), drawHelp spacing 5 /
// padding 10, line height 30, font size 20; item tooltip padding 10, MarginTop 24, stack 64.
const HUD_BAR = { w: 300, h: 10 };
const HUD_BARS = [
  ['AddStatbar health', 'health', 2.5, 15, 1, { prev: 8, flash: true }],
  ['AddStatbar oxygen (hideable)', 'oxygen', 9000, 40000, 1000, { future: 14000 }],
  ['AddInvStatbar satiety', 'food', 1120, 1500, 100, { rtl: true }],
  ['AddStatbar mod colour', '#408cd9', 37, 50, 5, {}],
  ['UixStatbar (converted)', 'food', 600, 1500, 100, {}],
];
const HUD_REARM_MS = 4000;
const HUD_ERROR_TEXT = 'I cannot build or destroy here. It belongs to Tobias.';
const HUD_ERROR_LANE = { w: 600, h: 30 };
const MOUSE_SVG = (s) => `<svg viewBox="0 0 24 24" width="${s}" height="${s}" aria-hidden="true"><path d="M12 4.5h.5A4.5 4.5 0 0 1 17 9v2h-5z" fill="var(--uix-color-primary)"/><rect x="7" y="4.5" width="10" height="15" rx="5" fill="none" stroke="currentColor" stroke-width="1.6"/><path d="M7 11h10M12 4.5V11" stroke="currentColor" stroke-width="1.6"/></svg>`;

const fmtValue = (v) => (Number.isInteger(v) ? String(v) : v.toFixed(1));

function hudStatbar(theme, name, tone, value, max, interval, { prev = null, future = null, rtl = false, flash = false, size = HUD_BAR, at = null } = {}) {
  const color = I.statbarColor(theme, tone);
  const p = I.statbarPaint(theme, color);
  const vf = I.statbarFraction(value, 0, max);
  const ghost = prev !== null && prev > value ? I.statbarGhostFraction(vf, I.statbarFraction(prev, 0, max), 1) : null;
  const futureDelta = future !== null ? (future - value) / max : null;
  const g = I.statbarGeometry({ x: 0, y: 0, w: size.w, h: size.h }, vf, ghost, futureDelta, rtl);
  // The bar element's own border is the track border: children sit in its padding box (inner origin = 0, 0).
  const local = (r) => ({ x: r.x - g.inner.x, y: r.y - g.inner.y, w: r.w, h: r.h });
  const seg = (r, bg, extra = '') => (r ? `<i class="uix-iface-hud-bar__seg" style="${px(local(r))};background:${bg}${extra}"></i>` : '');
  const ticks = I.statbarTickRects(g.inner, I.statbarTickCount(0, max, interval))
    .map((r) => `<i style="${px(local(r))};background:${p.tick}"></i>`).join('');
  const text = `${fmtValue(value)} / ${Math.round(max)}`;
  const place = at ? `position:absolute;left:${at.x}px;top:${at.y}px;` : '';
  return `<div class="uix-iface-hud-bar" style="${place}width:${size.w}px;height:${size.h}px;background:${p.track};border-color:${p.trackBorder}" title="${text}" data-hud-bar="${name}"${flash ? ' data-hud-flash' : ''}>`
    + `<i class="uix-iface-hud-bar__ring" style="border-color:${p.ring};box-shadow:0 0 ${I.HUD_STATBAR_STYLE.flashGlowBlur}px ${p.glow}"></i>`
    + seg(g.ghost, p.ghost, `;opacity:${I.HUD_STATBAR_STYLE.ghostOpacity}`)
    + seg(g.fill, `linear-gradient(180deg, ${p.fillFrom}, ${p.fillTo})`)
    + seg(g.future, p.future)
    + ticks + '</div>';
}

/** One key chip line (HotkeyComponent.DrawHotkey pattern: x starts at 0, "+" between chips). */
function hudChips(theme, keys) {
  const v = themeToCssVars(theme);
  const font = `${v['--uix-weight-body']} ${v['--uix-text-sm']} ${v['--uix-font-body']}`;
  const lineHeight = 20;
  const textHeight = 18;
  const k = I.keyHintPaint(theme);
  const plusWidth = measure('+', font);
  let x = 0;
  let html = '';
  for (const key of keys) {
    const c = I.keyChip(x, 4, measure(key, font), lineHeight, textHeight, plusWidth, 3, 4);
    if (c.hasPlus) html += `<span class="uix-iface-hud-text" style="left:${c.plusX}px;top:${c.plusY}px;font:${font};color:${k.plus}">+</span>`;
    html += `<i class="uix-iface-hud-chip" style="${px(c.chip)};background:${k.chip};border-color:${k.chipBorder}"></i>`
      + `<span class="uix-iface-hud-text" style="left:${c.textX}px;top:${c.textY}px;font:${font}">${esc(key)}</span>`;
    x = c.advance;
  }
  return `<div class="uix-iface-hud-help" style="width:300px;height:36px">${html}</div>`;
}

/** One interaction help line (drawHelp port): optional item well, key chips, right mouse icon, ": action", pill behind. */
function hudHelpLine(theme, keys, action, hasWell) {
  const v = themeToCssVars(theme);
  const font = `500 20px ${v['--uix-font-family-medium']}`;
  const lineHeight = 30;
  const textHeight = 24;
  const spacing = 5;
  const k = I.keyHintPaint(theme);
  const plusWidth = measure('+', font);
  let x = I.helpContentStart(hasWell);
  let html = hasWell ? `<i class="uix-iface-hud-well" style="left:0;top:1px;width:${lineHeight}px;height:${lineHeight}px"></i>` : '';
  if (hasWell) x += lineHeight + spacing + 1;
  for (const key of keys) {
    const c = I.keyChip(x, 0, measure(key, font), lineHeight, textHeight, plusWidth, spacing, 10);
    if (c.hasPlus) html += `<span class="uix-iface-hud-text" style="left:${c.plusX}px;top:${c.plusY}px;font:${font};color:${k.plus}">+</span>`;
    html += `<i class="uix-iface-hud-chip" style="${px(c.chip)};background:${k.chip};border-color:${k.chipBorder}"></i>`
      + `<span class="uix-iface-hud-text" style="left:${c.textX}px;top:${c.textY}px;font:${font}">${esc(key)}</span>`;
    x = c.advance;
  }
  // Right mouse button (vanilla DrawMouseButton: "+" first when x > 0, icon lineHeight square, advance + spacing + 1).
  if (x > 0) {
    html += `<span class="uix-iface-hud-text" style="left:${Math.trunc(x) + spacing}px;top:${Math.trunc((lineHeight - textHeight) / 2) + 2}px;font:${font};color:${k.plus}">+</span>`;
    x += plusWidth + 2 * spacing;
  }
  html += `<span class="uix-iface-hud-text" style="left:${x}px;top:1px">${MOUSE_SVG(lineHeight)}</span>`;
  x += lineHeight + spacing + 1;
  const text = `: ${action}`;
  html += `<span class="uix-iface-hud-text" style="left:${x - 4}px;top:${(lineHeight - textHeight) / 2 + 2}px;font:${font}">${esc(text)}</span>`;
  const pill = I.helpPill(x + measure(text, font), 0, lineHeight);
  return `<div class="uix-iface-hud-help" style="width:${Math.ceil(pill.w)}px;height:${pill.h}px"><i class="uix-iface-hud-pill" style="${px(pill)};background:${k.pill}"></i>${html}</div>`;
}

function hudTooltip() {
  const well = I.itemTooltipWell(10, 10);
  const lines = ['Durability: 187 / 250', 'Tool Tier: 2', 'Mining Speed: Stone 3.2x, Ore 3.2x', 'Attack power: 1.6 damage', '', '<span style="color:var(--uix-color-text-muted)">Breaks rock with ease</span>'];
  const descX = 10 + 64 + 50;
  return `<div class="uix-iface-hud-tip" style="width:380px;height:${well.y + well.h + 10}px">`
    + `<p class="uix-iface-hud-tip__name" style="left:10px;top:10px">Copper pickaxe</p>`
    + `<div class="uix-iface-hud-tip__well" style="${px(well)}">${icon('pickaxe', { size: 64, stroke: 1.4 })}</div>`
    + `<div class="uix-iface-hud-tip__lines" style="left:${descX}px;top:34px;width:${380 - descX - 10}px">${lines.map((l) => `<p>${l || '&nbsp;'}</p>`).join('')}</div></div>`;
}

function hudErrorLane(theme) {
  const v = themeToCssVars(theme);
  const font = `${v['--uix-weight-button']} ${v['--uix-text-sm']} ${v['--uix-font-button']}`;
  const lane = { x: 0, y: 0, w: HUD_ERROR_LANE.w, h: HUD_ERROR_LANE.h };
  const g = I.ingameErrorGeometry(lane, measure(HUD_ERROR_TEXT, font), 18);
  const p = I.ingameErrorPaint(theme);
  const local = (x, y) => `left:${x - g.toast.x}px;top:${y - g.toast.y}px`;
  const size = I.INGAME_ERROR.iconSize;
  return `<div class="uix-iface-hud-lane" style="width:${lane.w}px;height:${lane.h}px"><div class="uix-iface-hud-toast" data-hud-error style="${px(g.toast)};background:${p.fill};border-color:${p.border}">`
    + `<span class="uix-iface-hud-toast__icon" style="position:absolute;${local(g.iconCenterX - size / 2, g.iconCenterY - size / 2)};width:${size}px;height:${size}px">${icon('alert-triangle', { size })}</span>`
    + `<span class="uix-iface-hud-text" style="position:absolute;${local(g.textX, g.textY)};font:${font}">${esc(HUD_ERROR_TEXT)}</span></div></div>`;
}

function hudDiscovery(theme) {
  const v = themeToCssVars(theme);
  const title = "Discovered lore 'Blind Bat Rickhart', Part 2 / 6";
  const font = `${v['--uix-text-xl']} ${v['--uix-font-decorative']}`;
  const w = I.INGAME_DISCOVERY.textBoxWidth;
  const rules = I.discoveryRules(w / 2, 15, measure(title, font));
  const rule = (r) => `<i style="${px(r)};background:${I.discoveryRuleColor(theme)}"></i>`;
  return `<div class="uix-iface-hud-lane" style="width:${w}px;height:56px">${rule(rules.left)}${rule(rules.right)}`
    + `<p class="uix-iface-hud-discovery__text" style="top:0;color:${I.discoveryTextColor(theme)}">${esc(title)}<span class="uix-iface-hud-discovery__hint" style="color:var(--uix-color-text)">Hit J to open your Journal</span></p></div>`;
}

function hudElements(theme) {
  const bars = HUD_BARS.map(([caption, tone, value, max, interval, opts]) => item(caption, hudStatbar(theme, caption, tone, value, max, interval, opts))).join('');
  const panel = (w, h, kind) => `<div class="uix-iface-hud-host" style="width:${w}px;height:${h}px"><div class="uix-iface-hud-panel" style="left:0;top:0;width:${w}px;height:${h}px;background:${I.hudPanelFill(theme, kind)};border-color:${I.hudPanelBorder(theme)}"></div></div>`;
  return `<div class="uix-iface-row">${bars}`
    + item('AddGameOverlay (coordinates)', panel(200, 58, 'default'))
    + item('AddGameOverlay light (chat, tutorial)', panel(220, 90, 'light'))
    + item('HotkeyComponent.DrawHotkey', hudChips(theme, ['Ctrl', 'Shift', 'E']))
    + item('drawHelp: Shift + right mouse', hudHelpLine(theme, ['Shift'], 'Refuel', false))
    + item('drawHelp: item well + right mouse', hudHelpLine(theme, [], 'Ignite', true))
    + item('GuiElementItemstackInfo (item tooltip)', hudTooltip())
    + item('In-game error (ReplaceIngameError; click to replay)', hudErrorLane(theme))
    + item('Discovery banner (ReplaceIngameDiscovery)', hudDiscovery(theme))
    + '</div>';
}

// ---------- view ----------

// ---------- Settings window (UixSettingsWindowLayout / UixHotkeyInput) ----------

/** The preview "screen" (the window comes out at 880 x 440; in game up to 880 x 600). */
const SETTINGS_SCREEN = { w: 920, h: 480 };
const SETTINGS_PAGES = [['Graphics', 'eye'], ['Mouse', 'mouse-pointer'], ['Controls', 'settings'], ['Accessibility', 'user'], ['Sound', 'bell'], ['Interface', 'panel-top']];
const SETTINGS_GRAPHICS = [
  { header: 'Graphics Quality' },
  { label: 'Quality Preset', kind: 'select', options: ['Custom', 'Low', 'Medium', 'High', 'Ultra High'], value: 'High' },
  { label: 'View Distance', desc: 'How far you can see.', kind: 'slider', min: 32, max: 1536, step: 32, value: 384, format: '{v} blocks', alarm: 512 },
  { label: 'FXAA', desc: 'FXAA smoothens out the edges of the scene.', kind: 'switch', on: true },
  { header: 'Appearance / Other' },
  { label: 'Gamma', desc: 'The overall gamma of the scene.', kind: 'slider', min: 30, max: 300, step: 5, value: 110, format: '{v}%' },
  { label: 'Dynamic color grading', desc: 'Adjusts Sepia and Contrast value based on the current in-world environment.', kind: 'switch', on: true },
  { label: 'Contrast', desc: 'Changes the overall contrast (lightness) of the scene.', kind: 'slider', min: 100, max: 200, step: 10, value: 120, format: '{v}%', disabled: true },
  { label: 'Window Mode', kind: 'select', options: ['Windowed', 'Fullscreen', 'Maximized Borderless', 'Fullscreen + Always on top'], value: 'Maximized Borderless' },
];
const SETTINGS_CONTROLS = [
  { header: 'Movement controls' },
  { label: 'Walk forward', kind: 'hotkey', keys: 'W' },
  { label: 'Walk backward', kind: 'hotkey', keys: 'S' },
  { label: 'Sneak', kind: 'hotkey', keys: 'Left Shift' },
  { label: 'Sprint', kind: 'hotkey', keys: 'Left Control' },
  { label: 'Jump', kind: 'hotkey', keys: 'Space' },
  { label: 'Sit down', kind: 'hotkey', keys: 'E', conflict: '(same as Open Inventory)' },
  { header: 'Actions' },
  { label: 'Open Inventory', kind: 'hotkey', keys: 'E', conflict: '(same as Sit down)' },
  { label: 'Drop one item', kind: 'hotkey', keys: 'Q' },
  { label: 'Drop all items', kind: 'hotkey', keys: 'CTRL + Q' },
];

let settingsOutput = 0;

/** Text height of a row (label + description wrapped at width), measured with the theme fonts like UixLabel.Measure. */
function settingsTextHeight(row, width, f) {
  const lines = (txt, font) => Math.max(1, Math.ceil(measure(txt, font) / Math.max(1, width)));
  let h = lines(row.label, f.settingsLabel) * f.settingsLabelLine;
  const desc = row.conflict ?? row.desc;
  if (desc) h += I.SETTINGS_WINDOW.descriptionGap + lines(desc, f.settingsDesc) * f.settingsDescLine;
  return h;
}

function settingsControlSize(row) {
  const S = I.SETTINGS_WINDOW;
  if (row.kind === 'switch') return [I.FORM_SWITCH.switchWidth, I.FORM_SWITCH.switchHeight];
  if (row.kind === 'slider') return [S.controlWidth, 20];
  return [S.fieldWidth, 36];
}

const hotkeyCaps = (keys) => (keys ? keys.split(' + ') : []).map((k) => `<kbd class="uix-iface-hotkey__cap">${esc(k)}</kbd>`).join('');

function settingsControl(row, r) {
  const style = px(r);
  if (row.kind === 'switch') {
    return `<label class="uix-iface-settings-control" style="${style}"><input type="checkbox" role="switch" class="uix-switch" aria-label="${esc(row.label)}"${row.on ? ' checked' : ''} data-report="Settings: ${esc(row.label)}"></label>`;
  }
  if (row.kind === 'slider') {
    const id = `uix-iface-settings-out-${++settingsOutput}`;
    const alarm = row.alarm ? `<span class="uix-iface-settings-alarm" style="--_from:${(row.alarm - row.min) / (row.max - row.min)}"></span>` : '';
    return `<div class="uix-iface-settings-control uix-iface-settings-slider" style="${style};--_label:${I.SETTINGS_WINDOW.valueLabelWidth}px">${alarm}${slider({ label: row.label, min: row.min, max: row.max, step: row.step, value: row.value, format: row.format, disabled: row.disabled, output: id })}<output id="${id}" class="uix-iface-settings-value"></output></div>`;
  }
  if (row.kind === 'select') {
    const options = row.options.map((o) => ({ value: o.toLowerCase().replace(/\W+/g, '-'), label: o }));
    return `<div class="uix-iface-settings-control" style="${style}">${select({ label: row.label, options, value: row.value.toLowerCase().replace(/\W+/g, '-') })}</div>`;
  }
  const state = row.conflict ? ' data-state="conflict"' : '';
  return `<button type="button" class="uix-iface-hotkey uix-iface-settings-control" style="${style}" data-hotkey="${esc(row.label)}" data-keys="${esc(row.keys)}"${state}>${hotkeyCaps(row.keys)}</button>`;
}

/** The settings window at UixSettingsWindowLayout geometry; rows laid out by the settingsRowLayout port and scrolled natively. */
function settingsWindow(page, rows, banner) {
  const g = I.settingsWindowLayout(SETTINGS_SCREEN.w, SETTINGS_SCREEN.h);
  const f = fonts;
  const bannerHeight = banner ? 70 : 0;
  const viewport = I.settingsViewport(g.content, bannerHeight);
  const rowsWidth = viewport.w - 12; // UixScrollView.Gutter
  const textWidth = I.settingsTextWidth(rowsWidth);
  const items = rows.map((r) => {
    if (r.header) return { header: true };
    const [cw, ch] = settingsControlSize(r);
    return { text: settingsTextHeight(r, textWidth, f), control: ch, controlWidth: cw };
  });
  const layout = I.settingsRowLayout(items, rowsWidth);
  const body = layout.items.map((geo, i) => {
    const r = rows[i];
    if (r.header) return `<p class="uix-iface-settings-header" style="${px(geo.text)}">${esc(r.header)}</p>`;
    const desc = r.conflict ?? r.desc;
    return `<div class="uix-iface-settings-text${r.disabled ? ' is-disabled' : ''}" style="${px(geo.text)}"><span class="uix-iface-settings-label">${esc(r.label)}</span>${desc ? `<span class="uix-iface-settings-desc${r.conflict ? ' is-conflict' : ''}">${esc(desc)}</span>` : ''}</div>`
      + settingsControl(r, geo.control);
  }).join('');
  const nav = `<div class="uix-tabs uix-tabs--vertical uix-iface-settings-nav" style="${px(g.nav)}"><div class="uix-tabs__list" role="tablist">`
    + SETTINGS_PAGES.map(([name, ic], i) => `<button type="button" class="uix-tab uix-tab--vertical" role="tab" aria-selected="${i === page}" data-report="Settings: page ${name}">${icon(ic)}<span>${name}</span></button>`).join('')
    + '</div></div>';
  const alert = banner
    ? `<div class="uix-alert uix-iface-settings-banner" data-tone="warning" role="status" style="${px({ ...g.content, h: bannerHeight })}">${icon('alert-triangle')}<p class="uix-alert__title">${esc(banner[0])}</p><p class="uix-alert__body">${esc(banner[1])}</p></div>`
    : '';
  const winBody = `<div class="uix-iface-settings-search" style="${px(g.search)}">${search({ label: 'Search settings', placeholder: 'Search...' })}</div>`
    + nav
    + `<div style="${px(g.back)}">${btn('Back', { variant: 'outline', cls: 'uix-iface-settings-back', attrs: 'data-report="Settings: Back"' })}</div>`
    + alert
    + `<div class="uix-iface-settings-rows" style="${px(viewport)}"><div style="position:relative;height:${layout.height}px">${body}</div></div>`;
  return windowHtml(`settings-${page}`, g.width, g.height, 'Settings', winBody);
}

/** Key capture like UixHotkeyInput: click, press a combination (modifiers + key), release to finish; Escape cancels. */
function wireHotkeys(root, report) {
  let active = null;
  let pressed = [];
  const finish = (cancel) => {
    if (!active) return;
    const el = active;
    active = null;
    delete el.dataset.capturing;
    if (!cancel && pressed.length) el.dataset.keys = pressed.join(' + ');
    el.innerHTML = hotkeyCaps(el.dataset.keys);
    report(cancel ? `Settings: ${el.dataset.hotkey} capture cancelled` : `Settings: ${el.dataset.hotkey} = ${el.dataset.keys}`);
  };
  const keyName = (e) => ({ Control: 'CTRL', Shift: 'SHIFT', Alt: 'ALT', ' ': 'Space' }[e.key] ?? (e.key.length === 1 ? e.key.toUpperCase() : e.key));
  root.addEventListener('click', (e) => {
    const el = e.target.closest('[data-hotkey]');
    if (!el || active) return;
    active = el;
    pressed = [];
    el.dataset.capturing = '';
    el.innerHTML = '<span class="uix-iface-hotkey__prompt">Press a key...</span>';
  });
  const doc = root.ownerDocument;
  const onDown = (e) => {
    if (!active) return;
    if (!root.isConnected) { doc.removeEventListener('keydown', onDown); return; }
    e.preventDefault();
    if (e.key === 'Escape') { finish(true); return; }
    const k = keyName(e);
    if (!pressed.includes(k)) pressed = ['CTRL', 'ALT', 'SHIFT'].includes(k) ? [k, ...pressed] : [...pressed, k];
    active.innerHTML = hotkeyCaps(pressed.join(' + '));
  };
  const onUp = (e) => {
    if (!root.isConnected) { doc.removeEventListener('keyup', onUp); return; }
    if (!active || !pressed.length) return;
    // UixHotkeyCaptureLogic: the capture ends 150 ms after the release (so a modifier still held can join).
    setTimeout(() => finish(false), 150);
  };
  doc.addEventListener('keydown', onDown);
  doc.addEventListener('keyup', onUp);
}

// ---------- Text dialogs (UixTextDialogLayout; batch 5) ----------

const SIGN_TEXT = 'Rivermouth\nFarmstead\n\nBread & flax\ntraded inside';
const FONT_SIZES = ['14', '18', '20', '24', '28', '32', '36', '40'];
const SIGN_POST = ['Rivermouth village', '', 'Copper deposit 400 m', '', 'Home', 'Old ruins', 'Translocator', ''];
const SIGN_POST_DIRS = ['North', 'Northeast', 'East', 'Southeast', 'South', 'Southwest', 'West', 'Northwest'];
const BOOK_TITLE = 'Notes on Clay Forming';
const BOOK_PAGE = 'Day 14. The river bank south of the farmstead has blue clay in plenty. Fire clay sits deeper, under the gravel bar at the bend.\n\nForming works best on a flat stone near the kiln. Lay the clay out, then shape one layer at a time; a crooked first layer ruins the whole pot.\n\nBowls: two layers. Cooking pots: four, and the rim must be closed.';
const BOOK_LINES = 20;
const JOURNAL = ['Blind Bat Rickhart', 'Diet of Kings', 'Brief Discussions with the Traveler', "Dmetri's Notes", 'Letters', 'Reflection', 'The Morning',
  'An Inconvenience', 'Tapestry', 'Wall Carving', 'The Weight of Stone', 'In Memoriam', 'The Spy and the Sparrow', 'Admirer of the Miller',
  'Breakdown', 'Confession', 'Return', 'Whinging', 'The Patronage of Tibalt Amaro'];
const JOURNAL_PAGE = 'Part 1\n\nThe elders would tell it by the fire whenever a child wandered too close to the old mine: a boy from the river villages, bored of the harvest, who slipped away one autumn to find something more exciting than wheat.\n\nHe found a cave mouth in the hills, built himself a fire there and, when night fell, decided to see which would give out first - his courage or the cave.';
const CONFIRM_TEXT = 'Save and sign book now? It can not be edited afterwards.';
const SCROLL_GUTTER = 12; // UixScrollView.Gutter

/** UixTextArea.EditorInsets at GUI scale 1: left = padding x - the 3 px vanilla text inset, top / bottom = spacing 2, right = spacing 3. */
function fieldInsets(theme) {
  const s = theme.spacing.base;
  return { l: 3 * s - 3, t: 2 * s, r: 3 * s, b: 2 * s };
}

const tdLine = (theme, size) => Math.ceil(theme.typography.sizes[size] * theme.typography['line-height']);
const tdBox = (r, html) => `<div style="${px(r)};display:flex">${html}</div>`;
const tdButton = (r, label, variant, report, iconName) =>
  tdBox(r, btn(label, { variant, iconName, attrs: `data-report="${esc(report)}" style="width:100%;height:100%"` }));
const tdField = (r, insets, inner, style = '') =>
  `<textarea class="uix-input uix-textarea uix-iface-field" style="${px(r)};min-height:0;resize:none;padding:${insets.t}px ${insets.r}px ${insets.b}px ${insets.l + 3}px;${style}" aria-label="Text">${esc(inner)}</textarea>`;

/** Sign / label / block name text: the vanilla editor box in a field, the ink row (signs: the held pigment), Cancel / font size / Save. */
function signTextDialog(theme, { title, maxW, maxH, fontSize, text: value, ink }) {
  const insets = fieldInsets(theme);
  const g = I.textInputDialogLayout(maxW, maxH, insets, theme.spacing.base * 9, ink ? tdLine(theme, 'sm') : 0);
  const body = tdField(g.field, insets, value, `font-size:${fontSize}px;line-height:1.15`)
    + (g.hasInk ? `<span class="uix-iface-ink" style="${px(g.inkSwatch)};background:${ink.color}"></span>${text(g.inkText, `Ink: ${esc(ink.name)}`, { muted: true })}` : '')
    + tdButton(g.cancel, 'Cancel', 'outline', `${title}: Cancel`)
    + `<div style="${px(g.fontSize)}">${select({ label: 'Font size', options: FONT_SIZES, value: String(fontSize) })}</div>`
    + tdButton(g.save, 'Save', 'primary', `${title}: Save`);
  return item(`${title} (${maxW} x ${maxH})`, windowHtml(`text-${title}`, g.width, g.height, title, body));
}

/** Sign post: label left of each of the eight direction inputs, Cancel / Save. */
function signPostDialog(theme) {
  const labelW = Math.ceil(Math.max(...SIGN_POST_DIRS.map((d) => measure(d, fonts.sidebarLabel))));
  const h = theme.spacing.base * 9;
  const g = I.signPostLayout(labelW, h, h);
  const line = tdLine(theme, 'sm');
  const rows = SIGN_POST_DIRS.map((dir, i) => {
    const l = g.labels[i];
    return text({ x: l.x, y: l.y + Math.floor((l.h - line) / 2), w: l.w, h: line }, dir, { muted: true })
      + `<input class="uix-input" style="${px(g.inputs[i])}" value="${esc(SIGN_POST[i])}" aria-label="${dir}">`;
  }).join('');
  const body = rows + tdButton(g.cancel, 'Cancel', 'outline', 'Sign post: Cancel') + tdButton(g.save, 'Save', 'primary', 'Sign post: Save');
  return item('Sign post', windowHtml('signpost', g.width, g.height, 'Edit Sign Text', body));
}

function bookPageRow(g, label, pageNumber, theme) {
  const line = tdLine(theme, 'sm');
  const n = g.pageNumber;
  return (g.previous.w ? tdButton(g.previous, '', 'outline', `${label}: previous page`, 'chevron-left') : '')
    + text({ x: n.x, y: n.y + Math.floor((n.h - line) / 2), w: n.w, h: line }, pageNumber, { center: true })
    + (g.next.w ? tdButton(g.next, '', 'outline', `${label}: next page`, 'chevron-right') : '');
}

/** Reading a book: page well + text (book font: text input 18), page row, Close / Transcribe. */
function readBookDialog(theme) {
  const lineH = Math.ceil(18 * 1.2);
  const g = I.readonlyBookLayout(lineH, BOOK_LINES, true, true, theme.spacing.base * 9);
  const paras = BOOK_PAGE.split('\n').map((p) => (p ? esc(p) : '&nbsp;')).join('<br>');
  const body = inset(g.page)
    + `<p class="uix-iface-text uix-iface-book" style="${px(g.text)};font-size:18px;line-height:${lineH}px">${paras}</p>`
    + bookPageRow(g, 'Book', '1/2', theme)
    + tdButton(g.close, 'Close', 'outline', 'Book: Close') + tdButton(g.action, 'Transcribe', 'secondary', 'Book: Transcribe');
  return item('Book (read)', windowHtml('book-read', g.width, g.height, BOOK_TITLE, body));
}

/** Writing a book: title input, text field (400 wide editor), page row, Cancel / Sign / Save. */
function editBookDialog(theme) {
  const lineH = Math.ceil(18 * 1.2);
  const insets = fieldInsets(theme);
  const h = theme.spacing.base * 9;
  const g = I.editableBookLayout(lineH, BOOK_LINES, insets, h, h);
  const body = `<input class="uix-input" style="${px(g.title)}" value="${esc(BOOK_TITLE)}" placeholder="Book title" aria-label="Book title">`
    + tdField(g.page, insets, BOOK_PAGE, `font-size:18px;line-height:${lineH}px`)
    + bookPageRow(g, 'Edit book', '1/2', theme)
    + tdButton(g.close, 'Cancel', 'outline', 'Edit book: Cancel') + tdButton(g.sign, 'Sign', 'secondary', 'Edit book: Sign (opens the confirm dialog)')
    + tdButton(g.action, 'Save & Close', 'primary', 'Edit book: Save & Close');
  return item('Book (write)', windowHtml('book-edit', g.width, g.height, 'Edit book', body));
}

/** Journal: entry list (UixList in a scroll view inside a well) and the reading window beside it. */
function journalDialogs(theme) {
  const l = I.journalListLayout(SCROLL_GUTTER);
  const r = I.journalReaderLayout(theme.spacing.base * 9, l.width);
  const rows = JOURNAL.map((t, i) => `<div class="uix-list__item" role="option" aria-selected="${i === 0}" data-report="Journal: open ${esc(t)}"><span>${esc(t)}</span></div>`).join('');
  const list = inset(l.panel)
    + `<div class="uix-list uix-iface-journal-list" role="listbox" aria-label="Journal" style="${px({ x: l.viewport.x, y: l.viewport.y, w: l.listWidth, h: l.viewport.h })}">${rows}</div>`;
  const line = tdLine(theme, 'sm');
  const n = r.pageNumber;
  const reader = `<p class="uix-iface-text uix-iface-book" style="${px(r.page)};font-size:17px;line-height:1.15">${JOURNAL_PAGE.split('\n').map((p) => (p ? esc(p) : '&nbsp;')).join('<br>')}</p>`
    + tdButton(r.previous, 'Previous Page', 'outline', 'Journal: Previous Page')
    + text({ x: n.x, y: n.y + Math.floor((n.h - line) / 2), w: n.w, h: line }, '1 / 3', { center: true })
    + tdButton(r.next, 'Next Page', 'outline', 'Journal: Next Page');
  return item(`Journal (list + reading window, ${r.offsetX - l.width - I.TEXT_DIALOG.journalListOffsetX}px apart)`,
    `<div class="uix-iface-row" style="gap:${I.TEXT_DIALOG.journalWindowGap}px;flex-wrap:nowrap">${windowHtml('journal-list', l.width, l.height, 'Journal Inventory', list)}${windowHtml('journal-reader', r.width, r.height, JOURNAL[0], reader)}</div>`);
}

/** Confirm: the question (500 wide) and Cancel / Confirm. */
function confirmDialog(theme) {
  const lines = Math.max(1, Math.ceil(measure(CONFIRM_TEXT, fonts.settingsDesc) / I.TEXT_DIALOG.confirmTextWidth));
  const g = I.confirmLayout(lines * tdLine(theme, 'base'), theme.spacing.base * 9);
  const body = text(g.text, esc(CONFIRM_TEXT), { style: 'font-size:var(--uix-text-base)' })
    + tdButton(g.cancel, 'Cancel', 'outline', 'Confirm: Cancel') + tdButton(g.confirm, 'Confirm', 'primary', 'Confirm: Confirm');
  return item('Confirm', windowHtml('confirm', g.width, g.height, 'Please Confirm', body));
}

function textDialogs(theme) {
  return `<div class="uix-iface-row">${signTextDialog(theme, { title: 'Edit Sign text', maxW: 160, maxH: 165, fontSize: 20, text: SIGN_TEXT, ink: { name: 'Charcoal', color: '#24201d' } })}`
    + `${signTextDialog(theme, { title: 'Edit Label text', maxW: 200, maxH: 96, fontSize: 20, text: 'Copper ingots\n& bits' })}`
    + `${signTextDialog(theme, { title: 'Block name', maxW: 500, maxH: 165, fontSize: 20, text: 'Stone archway (east gate)' })}`
    + `${signPostDialog(theme)}${readBookDialog(theme)}${editBookDialog(theme)}${confirmDialog(theme)}</div>`
    + `<div class="uix-iface-row">${journalDialogs(theme)}</div>`;
}

// ---------- Survival handbook (UixHandbookLayout / UixFlatListLayout; batch 6a) ----------

const HANDBOOK_TABS = [['Tutorials', 0], ['Everything', 20], ['Guides', 0], ['Blocks and Items', 0]];
const HANDBOOK_RESULTS = [
  ['Copper ingot', 'coin'], ['Native copper nugget', 'gem'], ['Native copper ore (Granite)', 'layers'], ['Copper pickaxe', 'pickaxe'],
  ['Copper axe', 'axe'], ['Copper shovel', 'shovel'], ['Copper hammer', 'hammer'], ['Copper saw', 'sword'], ['Copper chain helmet', 'shield'],
  ['Copper chain body armour', 'shield'], ['Crafting Mechanic: Smelting', 'bookmark'],
];
/** The list height shown here (vanilla 500; the preview keeps it shorter so the section fits the page). */
const HANDBOOK_LIST_HEIGHT = 360;

/** Category nav (UixNavList with group gaps: GuiTab.PaddingTop -> UixTabItem.GapBefore) + Pause game switch. */
function handbookFrame(theme, g, page) {
  const tabH = I.handbookNavTabHeight(HANDBOOK_TABS.length, HANDBOOK_TABS.reduce((a, [, gap]) => a + gap, 0), g.nav.h, theme.spacing.base * 9, 2);
  const tabs = HANDBOOK_TABS.map(([name, gap], i) => `<button type="button" class="uix-tab uix-tab--vertical${gap ? ' uix-tab--group' : ''}" role="tab" aria-selected="${i === 1}" style="height:${tabH}px${gap ? `;--_gap:${gap}px` : ''}" data-report="Handbook (${page}): tab ${name}">${esc(name)}</button>`).join('');
  return `<div class="uix-tabs uix-tabs--vertical uix-iface-handbook-nav" style="${px(g.nav)}"><div class="uix-tabs__list" role="tablist">${tabs}</div></div>`
    + `<div style="${px(g.pause)};display:flex;align-items:center">${sw('Pause game', { checked: true })}</div>`;
}

function handbookOverview(theme) {
  const g = I.handbookLayout(theme.spacing.base * 9, HANDBOOK_LIST_HEIGHT);
  const line = tdLine(theme, 'sm');
  const rows = HANDBOOK_RESULTS.map(([name, ic], n) => `<div class="uix-flatlist__row" style="top:${I.flatListRowY(n) - I.FLAT_LIST.yPad}px;height:${I.FLAT_LIST.cellHeight}px" data-report="Handbook: open ${esc(name)}"><span class="uix-flatlist__icon">${icon(ic, { size: 22, stroke: 1.6 })}</span><span>${esc(name)}</span></div>`).join('');
  const total = HANDBOOK_RESULTS.length * (I.FLAT_LIST.cellHeight + I.FLAT_LIST.cellSpacing) + I.FLAT_LIST.cellSpacing;
  const body = handbookFrame(theme, g, 'overview')
    + `<div style="${px(g.search)}">${search({ label: 'Search', placeholder: 'Search...', value: 'copper' })}</div>`
    + text({ ...g.resultCount, y: g.resultCount.y + Math.floor((g.resultCount.h - line) / 2) }, `${HANDBOOK_RESULTS.length} results`, { muted: true })
    + inset(g.listWell)
    + `<div class="uix-flatlist" role="listbox" aria-label="Handbook pages" style="${px(g.list)}">${rows}</div>`
    + staticScrollbar(g.listScrollbar, g.list.h / Math.max(g.list.h, total))
    + tdButton(g.back, 'Back', 'outline', 'Handbook: Back') + tdButton(g.closeHandbook, 'Close Handbook', 'secondary', 'Handbook: Close Handbook');
  return item(`Overview (list ${I.HANDBOOK.listWidth} x listHeight, ${I.FLAT_LIST.cellHeight} px rows)`, windowHtml('handbook-overview', g.width, g.height, 'Survival Handbook', body));
}

function handbookDetail(theme) {
  const g = I.handbookLayout(theme.spacing.base * 9, HANDBOOK_LIST_HEIGHT);
  const page = '<h5>Flint knife</h5><p>Durability: 70 / 70<br>Attack power: 1.5 damage<br>Attack tier: 1</p><p class="uix-iface-text--muted">Useful for cutting tall grass</p>'
    + '<h6>Created by</h6><p>Knapping: with flint in your active hand, look at the ground and hold Shift + right mouse to place a knapping surface.</p>'
    + '<h6>Storable in</h6><p>Ground, display containers, tool rack</p><h6>Ingredient for</h6><p>Bandage, bamboo shoots, improvised wood armor (as a tool)</p>';
  const body = handbookFrame(theme, g, 'detail')
    + inset(g.pageWell)
    + `<div class="uix-iface-text uix-iface-handbook-page" style="${px({ ...g.page, y: g.page.y + 3 })}">${page}</div>`
    + staticScrollbar(g.pageScrollbar, 0.82)
    + tdButton(g.back, 'Back', 'outline', 'Handbook: Back') + tdButton(g.overview, 'Overview', 'secondary', 'Handbook: Overview')
    + tdButton(g.close, 'Close', 'secondary', 'Handbook: Close');
  return item('Detail page (vanilla VTML page in the themed frame)', windowHtml('handbook-detail', g.width, g.height, 'Survival Handbook', body));
}

function handbookDialogs(theme) {
  return `<div class="uix-iface-row">${handbookOverview(theme)}${handbookDetail(theme)}</div>`;
}

// ---------- Character creation / barber (UixCharacterCreationLayout; batch 6b) ----------

const CC_SKIN = [['Glacial blue', '#a9c6d8'], ['Turquoise', '#6fb3b0'], ['Sky blue', '#8fb6db'], ['Coral teal', '#5f9e98'], ['Pale violet', '#b9a7cf'],
  ['Taro', '#a493b5'], ['Wisteria', '#9d8cc2'], ['Twilight', '#6e6a92'], ['Lily white', '#e8e3dc'], ['Alabaster', '#e6dccb'], ['Amber', '#c79a62'],
  ['Bronze', '#9a6c43'], ['Snow', '#f1f1f1'], ['Cloud', '#c9ccd1'], ['Gravel', '#8b8c8f'], ['Charcoal', '#4a4a4f'], ['Pale sage', '#b7c4a7'],
  ['Celadon', '#9dbf9f'], ['Olivine', '#8a9a5b'], ['Pine needle', '#4e6b4a']];
const CC_EYES = [['Acid green', '#a8d32a'], ['Aquamarine', '#6fe0c8'], ['Azure', '#2f7fe0'], ['Bitter lemon', '#d8e030'], ['Cadmium orange', '#e8862a'],
  ['Citron', '#c8c23a'], ['Dark green', '#2a5a2a'], ['Forest green', '#2f7a3a'], ['Goldenrod', '#d8a530'], ['Jade', '#3aa877'], ['Lavender', '#b6a0e0'],
  ['Malachite', '#1f9e6a'], ['Mantis', '#6fbf5a'], ['Midnight', '#2a2f5a'], ['Phthalo blue', '#1a2f8a'], ['Purple', '#7a3aa8'], ['Sand', '#c8b088'],
  ['Sapphire', '#2a4fa8']];
const CC_HAIR = [['Light gray', '#c8c8c8'], ['Silver chalice', '#aaa9ad'], ['Slate gray', '#708090'], ['Eerie black', '#1b1b1b'], ['Moss green', '#8a9a5b'],
  ['Sea green', '#2e8b57'], ['Steel blue', '#4682b4'], ['Indigo dye', '#00416a'], ['Palatinate purple', '#682860'], ['Wheat', '#f5deb3'],
  ['Ecru', '#c2b280'], ['Harvest gold', '#da9100'], ['Cordovan', '#893f45'], ['Russet', '#80461b'], ['Liver', '#674c47'], ['Dark lava', '#483c32'],
  ['Gunmetal', '#2a3439'], ['Pine green', '#01796f']];
/** Same sample as the showcase: [code, label, options, selected, colBreak, barber price]. */
const CC_PICKERS = [
  ['underwear', 'Underwear', ['Two-piece', 'Leotard', 'Breeches'], 2, false, 0],
  ['voicetype', 'Voice Type', ['Alto flute', 'Harmonica', 'Oboe', 'Clarinet', 'Accordion', 'Trumpet', 'Sax', 'Tuba'], 2, false, 0],
  ['voicepitch', 'Voice pitch', ['Very low', 'Low', 'Medium', 'High', 'Very high'], 2, true, 0],
  ['hairbase', 'Hair type', ['Bald', 'Combed', 'Layered', 'Long flowing', 'Short', 'Short, parted', 'Tonsure'], 3, false, 4],
  ['hairextra', 'Hair extra', ['None', 'Back bun', 'Braided up', 'Neat braid', 'Ponytail', 'Side braids', 'Top knot'], 3, false, 2],
  ['facialexpression', 'Facial expression', ['Neutral', 'Kind', 'Grin', 'Serious', 'Tired', 'Smirk'], 0, false, 0],
  ['mustache', 'Mustache', ['None', 'Pencil', 'Sheriff', 'Horseshoe', 'Neat walrus', 'Whisk broom'], 0, false, 2],
  ['beard', 'Beard', ['None', 'Stubble', 'Goatee', 'Chin curtain', 'Short box', 'Trimmed full'], 0, false, 3],
];
const CC_TRAITS = [
  ['pos', 'Focused', '+20% ranged damage, +30% ranged accuracy'], ['pos', 'Resourceful', '+10% animal loot'], ['pos', 'Fleetfooted', '+10% walk speed'],
  ['neg', 'Farsighted', '-15% melee damage'], ['neg', 'Claustrophobic', '-15% ore drop rate, -10% mining speed'],
];

/** Sample parts: { code, label, swatches, count, colBreak, names, colors, selected, price, original }. */
function ccParts(barber) {
  const swatch = (code, label, colors, selected) => ({ code, label, swatches: true, count: colors.length, colBreak: false,
    names: colors.map(([n]) => n), colors: colors.map(([, c]) => c), selected });
  const picker = ([code, label, options, selected, colBreak, price], sel = selected) => ({ code, label, swatches: false, count: options.length, colBreak,
    names: options, selected: sel, price: barber ? price : 0,
    original: barber ? options[code === 'hairbase' || code === 'beard' ? (sel + 1) % options.length : sel] : null,
    desc: code === 'voicetype' ? "The instrument your character's voice sounds like" : '' });
  if (barber) {
    return CC_PICKERS.filter(([c]) => ['hairbase', 'hairextra', 'mustache', 'beard'].includes(c)).map((p) => picker(p, p[0] === 'beard' ? 2 : p[3]));
  }
  return [swatch('baseskin', 'Skin tone', CC_SKIN, 2), swatch('eyecolor', 'Eye color', CC_EYES, 9), ...CC_PICKERS.map((p) => picker(p)),
    swatch('haircolor', 'Hair Color', CC_HAIR, 13)];
}

/** One part: label (+ barber cost badge), then a UixChoiceGrid swatch list or an arrow picker (UixSelect between icon buttons). */
function ccPart(theme, part, slot, window, ch) {
  const C2 = I.CHARACTER_CREATION;
  const changed = part.price && part.original !== part.names[part.selected];
  const label = `<span class="uix-iface-text uix-iface-cc-label" style="${px(slot.label)}"${part.desc ? ` title="${esc(part.desc)}"` : ''}>${esc(part.label)}</span>`
    + (part.price ? `<span class="uix-badge uix-badge--warning uix-iface-cc-cost" style="left:${slot.label.x + slot.label.w}px;top:${slot.label.y + slot.label.h / 2}px${changed ? '' : ';display:none'}" data-cc-cost="${esc(part.original)}" title="Changed: costs ${part.price} gears">${icon('settings')}+${part.price}</span>` : '');
  if (part.swatches) {
    const cells = part.colors.map((c, i) => `<button type="button" class="uix-choicegrid__cell uix-choicegrid__cell--swatch" role="radio" aria-checked="${i === part.selected}" tabindex="${i === part.selected ? 0 : -1}" aria-label="${esc(part.names[i])}" title="${esc(part.names[i])}" data-value="${esc(part.names[i])}" style="--_c:${c}"></button>`).join('');
    return label + `<div style="${px(slot.control)}"><div class="uix-choicegrid" role="radiogroup" aria-label="${esc(part.label)}" data-choice="${esc(window)}: ${esc(part.label)}" style="--_cell:${C2.swatchCell}px;--_gap:${C2.swatchGap}px;padding:0;overflow:visible">${cells}</div></div>`;
  }
  const p = I.ccPickerParts({ x: 0, y: 0, w: slot.control.w, h: slot.control.h }, ch);
  const step = (r, dir) => `<div style="${px(r)};display:flex">${btn('', { variant: 'secondary', iconName: dir < 0 ? 'chevron-left' : 'chevron-right', attrs: `data-cc-step="${dir}" aria-label="${dir < 0 ? 'Previous' : 'Next'} ${esc(part.label)}" style="width:100%;height:100%;min-width:0;padding:0"` })}</div>`;
  return label + `<div class="uix-iface-cc-picker" style="${px(slot.control)}" data-label="${esc(window)}: ${esc(part.label)}" data-options="${esc(part.names.join('|'))}" data-value="${esc(part.names[part.selected])}">`
    + step(p.prev, -1) + `<div class="uix-iface-cc-select" style="${px(p.select)}">${select({ label: esc(part.label), options: part.names, value: part.names[part.selected].toLowerCase().replace(/\W+/g, '-') })}</div>` + step(p.next, 1) + '</div>';
}

const ccRows = (parts) => parts.map((p) => ({ swatches: p.swatches, count: p.count, colBreak: p.colBreak }));
const ccWell = (r, caption) => inset(r) + text({ ...r, y: r.y + r.h / 2 - 10, h: 20 }, caption, { muted: true, center: true });
const ccTabs = (g, active) => `<div class="uix-tabs uix-iface-tabs" data-uix="tabs" style="${px(g.tabs)}"><div class="uix-tabs__list" role="tablist">`
  + ['Skin & Voice', 'Class'].map((name, i) => `<button type="button" class="uix-tab" role="tab" aria-selected="${i === active}" data-report="Create character: tab ${esc(name)}">${esc(name)}</button>`).join('')
  + '</div></div>';

function ccSkinWindow(theme) {
  const ch = theme.spacing.base * 9;
  const parts = ccParts(false);
  const g = I.characterCreationLayout(ccRows(parts), ch, tdLine(theme, 'sm'), theme.spacing.base * 10 + 1);
  const body = ccTabs(g, 0) + parts.map((p, i) => ccPart(theme, p, g.parts[i], 'Create character', ch)).join('')
    + ccWell(g.preview, '(player model)')
    + `<div style="${px(g.showDressed)};display:flex;align-items:center;justify-content:center">${sw('Show dressed')}</div>`
    + tdButton(g.randomize, 'Randomize', 'secondary', 'Create character: Randomize')
    + tdButton(g.lastSelection, 'Last selection', 'outline', 'Create character: Last selection')
    + tdButton(g.confirmSkin, 'Confirm Skin', 'primary', 'Create character: Confirm Skin');
  return item(`Create character: Skin &amp; Voice (${g.width} x ${g.height})`, windowHtml('createcharacter-skin', g.width, g.height, 'Customize Skin', body));
}

function ccClassWindow(theme) {
  const ch = theme.spacing.base * 9;
  const g = I.characterCreationLayout(ccRows(ccParts(false)), ch, tdLine(theme, 'sm'), theme.spacing.base * 10 + 1);
  const arrow = (r, dir) => tdButton(r, '', 'secondary', `Create character: ${dir < 0 ? 'previous' : 'next'} class`, dir < 0 ? 'chevron-left' : 'chevron-right');
  const lg = tdLine(theme, 'lg');
  const xs = tdLine(theme, 'xs');
  const desc = `<p class="uix-iface-cc-quote"><i>Loose the arrow, kill the beast. Take it home to your dying child.</i></p>`
    + '<p>Hunters are ranged specialists that excel in the wild forests, plains, and mountains. They struggle in the confined tunnels of the underground.</p>'
    + `<p><strong>Traits</strong><br>${CC_TRAITS.map(([k, n, a]) => `<span class="uix-iface-cc-${k}">• ${esc(n)}</span> <span class="uix-iface-cc-attr">(${esc(a)})</span>`).join('<br>')}</p>`;
  const body = ccTabs(g, 1) + ccWell(g.classPreview, '(dressed model)')
    + arrow(g.classPrev, -1) + inset(g.className)
    + `<span class="uix-iface-text uix-iface-cc-classname" style="${px({ ...g.className, y: g.className.y + Math.floor((ch - lg) / 2), h: lg })}">Hunter</span>`
    + arrow(g.classNext, 1)
    + text({ ...g.classCounter, y: g.classCounter.y + Math.floor((ch - xs) / 2), h: xs }, '2 / 6', { muted: true, style: 'font-size:var(--uix-text-xs)' })
    + `<div class="uix-iface-text uix-iface-cc-desc" style="${px(g.classDescription)};--_mix:${I.VTML_COLORS.flavourFocusMix * 100}%">${desc}</div>`
    + tdButton(g.confirmClass, 'Confirm Class', 'primary', 'Create character: Confirm Class');
  return item('Create character: Class (same frame)', windowHtml('createcharacter-class', g.width, g.height, 'Select character class', body));
}

const BARBER_NOTE = 'Unchanged parts are free. Closing without confirming restores your old look.';

function barberWindow(theme) {
  const ch = theme.spacing.base * 9;
  const parts = ccParts(true);
  const xs = tdLine(theme, 'xs');
  const noteLines = Math.max(1, Math.ceil(measure(BARBER_NOTE, fonts.label) / I.CHARACTER_CREATION.columnWidth));
  const g = I.barberLayout(ccRows(parts), ch, tdLine(theme, 'sm'), noteLines * xs);
  const cost = parts.reduce((a, p) => a + (p.original !== p.names[p.selected] ? p.price : 0), 0);
  const body = parts.map((p, i) => ccPart(theme, p, g.parts[i], 'Barber', ch)).join('')
    + text(g.costLine, `Cost: <span data-cc-total>${cost}</span> gears`)
    + text(g.costNote, esc(BARBER_NOTE), { muted: true, style: 'font-size:var(--uix-text-xs);white-space:normal' })
    + ccWell(g.preview, '(player model)')
    + `<div style="${px(g.showDressed)};display:flex;align-items:center;justify-content:center">${sw('Show dressed')}</div>`
    + tdButton(g.cancel, 'Cancel', 'outline', 'Barber: Cancel')
    + tdButton(g.confirm, 'Confirm Skin', 'primary', 'Barber: Confirm Skin (pays)');
  return item(`Barber (compact, ${g.width} x ${g.height})`, windowHtml('hairstyling', g.width, g.height, 'Customize Skin', body));
}

function characterCreationDialogs(theme) {
  return `<div class="uix-iface-row">${ccSkinWindow(theme)}${ccClassWindow(theme)}${barberWindow(theme)}</div>`;
}

/** Arrow pickers cycle (I.ccStep); barber badges and the cost line follow the picked values. */
function wireCharacterCreation(root, report) {
  root.addEventListener('click', (e) => {
    const step = e.target.closest('[data-cc-step]');
    if (!step) return;
    const pick = step.closest('.uix-iface-cc-picker');
    const opts = pick.dataset.options.split('|');
    const next = opts[I.ccStep(opts.indexOf(pick.dataset.value), Number(step.dataset.ccStep), opts.length)];
    pick.dataset.value = next;
    const holder = pick.querySelector('.uix-iface-cc-select');
    holder.innerHTML = select({ label: esc(pick.dataset.label), options: opts, value: next.toLowerCase().replace(/\W+/g, '-') });
    initWidgets(holder);
    const badge = pick.previousElementSibling?.matches('[data-cc-cost]') ? pick.previousElementSibling : null;
    if (badge) {
      badge.style.display = badge.dataset.ccCost === next ? 'none' : '';
      const win = pick.closest('.uix-iface-window');
      const total = [...win.querySelectorAll('[data-cc-cost]')].filter((b) => b.style.display !== 'none')
        .reduce((a, b) => a + Number(b.textContent.replace(/\D/g, '')), 0);
      const out = win.querySelector('[data-cc-total]');
      if (out) out.textContent = String(total);
    }
    report(`${pick.dataset.label}: ${next} (preview only)`);
  });
}

// ---------- NPC dialogue + minor system dialogs (UixNpcDialogueLayout / UixSystemDialogLayout; batch 6c) ----------

const NPC_ANSWERS = [["What's your name?", true], ['What do you do?', true], ['Can you repair my gear?', false], ['What is this place?', false],
  ['What have you got to trade?', false], ["I'm looking for work. Do you need anything?", false]];
const NPC_LINE = "Mostly what I do is be busy. I'm a blacksmith, the only one around for a fair distance. The orders I have are piling even higher as we talk. If you want something I've already made, have a look.";

/** Lines a text needs at width w with the theme's sm body font (greedy word wrap, like Cairo's). */
function smLines(value, w) {
  let lines = 1;
  let cur = '';
  for (const word of String(value).split(/\s+/)) {
    const next = cur ? `${cur} ${word}` : word;
    if (cur && measure(next, fonts.sidebarLabel) > w) { lines++; cur = word; } else cur = next;
  }
  return lines;
}

function npcDialogue(theme) {
  const ch = theme.spacing.base * 9;
  const sm = tdLine(theme, 'sm');
  const heights = NPC_ANSWERS.map(([a]) => smLines(a, I.npcAnswerTextWidth()) * sm);
  const g = I.npcDialogueLayout(heights, ch, tdLine(theme, 'base'), tdLine(theme, 'xs'));
  const answers = NPC_ANSWERS.map(([label, used], i) => {
    const r = g.answers[i];
    const p = I.npcAnswerParts({ x: 0, y: 0, w: r.w, h: r.h }, sm);
    return `<button type="button" class="uix-btn uix-btn--ghost uix-btn--sm uix-iface-answer${used ? ' is-used' : ''}" style="${px(r)}" data-report="NPC dialogue: answer ${i + 1} (${esc(label)})">`
      + `<span class="uix-iface-answer__cap" style="${px(p.keyCap)}">${i < I.NPC_DIALOGUE.maxNumberedAnswers ? i + 1 : ''}</span>`
      + `<span class="uix-iface-answer__text" style="left:${p.text.x}px;top:${p.text.y}px;width:${p.text.w}px">${esc(label)}</span></button>`;
  }).join('');
  const transcript = `<p class="uix-iface-npc-quote">» What do you do?</p><p>${esc(NPC_LINE)}</p>`;
  const body = inset(g.portrait)
    + `<div class="uix-iface-npc-portrait" style="${px(g.portrait)}">${icon('user', { size: 110, stroke: 1.2 })}</div>`
    + text(g.name, 'Agnieszka', { style: 'font-size:var(--uix-text-base);font-weight:var(--uix-weight-button)' })
    + text(g.profession, 'Commodities trader', { muted: true, style: 'font-size:var(--uix-text-xs)' })
    + inset(g.transcript)
    + `<div class="uix-iface-text uix-iface-npc-transcript" style="${px(g.text)}">${transcript}</div>`
    + staticScrollbar(g.scrollbar, 1)
    + answers
    + tdButton(g.goodbye, 'Goodbye!', 'outline', 'NPC dialogue: Goodbye!');
  return item(`NPC dialogue (${g.width} x ${g.height}, ${NPC_ANSWERS.length} answers; keys 1 - ${I.NPC_DIALOGUE.maxNumberedAnswers})`,
    windowHtml('npc-dialogue', g.width, g.height, 'Agnieszka', body));
}

const FIRST_LAUNCH = ['New to the game? We recommend launching the <a href="#" data-report="First launch: link first steps tutorial">first steps tutorial</a>.',
  'At any time, press <kbd>H</kbd> to access the <a href="#" data-report="First launch: link Handbook">Handbook</a>. It provides guides, tutorials and recipes and other details of all items in the game.',
  'Or you can press <kbd>Shift</kbd> + <kbd>H</kbd> to open the Handbook for the block you are currently looking at.'];
const plain = (html) => html.replace(/<[^>]*>/g, '');

const sysButtonWidth = (label) => I.systemButtonWidth(Math.ceil(measure(label, fonts.sidebarLabel)) + 2 * 16);

function firstLaunchDialog(theme) {
  const sm = tdLine(theme, 'sm');
  const S = I.SYSTEM_DIALOGS;
  const lines = FIRST_LAUNCH.reduce((a, p) => a + smLines(plain(p), S.firstLaunchTextWidth), 0) + FIRST_LAUNCH.length - 1;
  const never = 'Close &amp; never show again.';
  const g = I.firstLaunchLayout(lines * sm, theme.spacing.base * 9, sysButtonWidth(plain(never)), sysButtonWidth('Close'));
  const body = `<div class="uix-iface-text uix-iface-sys-rich" style="${px(g.text)}">${FIRST_LAUNCH.map((p) => `<p>${p}</p>`).join('')}</div>`
    + tdButton(g.never, never, 'ghost', 'First launch: Close & never show again') + tdButton(g.close, 'Close', 'primary', 'First launch: Close');
  return item(`First launch info (${g.width} x ${g.height}, no title bar)`, windowHtml('firstlaunch', g.width, g.height, null, body));
}

function disconnectedHud(theme) {
  const message = 'Host not responding. Possible causes: Bad connection or server overloaded/crashed';
  const g = I.disconnectedLayout(smLines(message, I.disconnectedTextWidth()) * tdLine(theme, 'sm'), tdLine(theme, 'sm'));
  const bars = I.signalBars({ x: 0, y: 0, w: g.signal.w, h: g.signal.h })
    .map((b, i) => `<i class="uix-iface-signal__bar${i < I.SYSTEM_DIALOGS.signalLitBars ? ' is-on' : ''}" style="${px(b)}"></i>`).join('');
  const body = text(g.text, 'Host not responding. Possible causes: Bad connection or server overloaded/crashed', { style: 'white-space:normal' })
    + `<div class="uix-iface-signal" style="${px(g.signal)}">${bars}</div>`
    + text(g.counter, '<span data-sys-counter>12</span>', { center: true, style: 'color:var(--uix-color-danger);font-weight:var(--uix-weight-button)' });
  return item(`Host not responding (${g.width} x ${g.height}, HUD top right)`, windowHtml('disconnected', g.width, g.height, null, body));
}

const REMAP_TEXT = ['This save game was created with an older version of the game, to restore some of the blocks a remapping and world reload is required. This process may take a minute or two.', 'Apply remapping now?'];
const REMAP_BACKUP = 'Create a backup before applying (requires plenty of free disk space)';

function confirmRemappingDialog(theme) {
  const S = I.SYSTEM_DIALOGS;
  const sm = tdLine(theme, 'sm');
  const lines = REMAP_TEXT.reduce((a, p) => a + smLines(p, S.remapTextWidth), 0) + 1;
  const labelLines = smLines(REMAP_BACKUP, S.remapTextWidth - S.switchSize - S.switchLabelGap);
  const g = I.confirmRemappingLayout(lines * sm, labelLines * sm, theme.spacing.base * 9, sysButtonWidth('Remind me later'), sysButtonWidth('No, Ignore'),
    sysButtonWidth('Ok, Apply now'));
  const sg = I.legacySwitchGeometry(0, 0, S.switchSize, 4);
  const body = `<div class="uix-iface-text uix-iface-sys-rich" style="${px(g.text)}">${REMAP_TEXT.map((p) => `<p>${esc(p)}</p>`).join('')}</div>`
    + `<div class="uix-iface-legacy-square" style="${px(g.switch)};position:absolute"><button type="button" class="uix-iface-switch" role="switch" aria-checked="false" aria-label="Backup" data-legacy-switch="remap backup" style="${px(sg.track)};--_u:${sg.unit}"></button></div>`
    + text(g.switchLabel, esc(REMAP_BACKUP), { style: 'white-space:normal' })
    + tdButton(g.remind, 'Remind me later', 'ghost', 'Confirm remapping: Remind me later')
    + tdButton(g.ignore, 'No, Ignore', 'outline', 'Confirm remapping: No, Ignore')
    + tdButton(g.apply, 'Ok, Apply now', 'primary', 'Confirm remapping: Ok, Apply now');
  return item(`Confirm remapping (${g.width} x ${g.height}; switch = the vanilla element, restyled)`, windowHtml('confirmremapping', g.width, g.height, 'Upgrade required', body));
}

function storyGenFailedDialog() {
  const g = I.storyGenFailedLayout();
  const cmd = (c) => `<a href="#" data-report="Story generation failed: ${esc(c)}">${esc(c)}</a>`;
  const page = '<p>With this update, the game automatically attempted to add the new story chapters to your world. Unfortunately, this process failed because at least one of the locations that should have been generated was blocked by a player-built structure.</p>'
    + '<p>If you want to experience the full story you will need to manually designate a suitable location for the missing ones to spawn.</p>'
    + `<p><strong>1. Preparation:</strong><br>Switch to Creative Mode using ${cmd('/gamemode creative')}.<br>Enable No Clip and Fly mode by pressing <kbd>F3</kbd> multiple times.</p>`
    + `<p><strong>2. Choose an area</strong> free from player-built structures. To check the required range use ${cmd('/wgen story setpos locationname s[]')}.</p>`
    + `<p><strong>3. Set the Story Location:</strong> ${cmd('/wgen story setpos locationname s[] true')}</p>`
    + `<p>You can reopen this dialog at any time using ${cmd('/wgen story listmissing')}</p><p>Missing story locations:<br>tobiascave,treasurehunter</p>`;
  const body = inset(g.well) + `<div class="uix-iface-text uix-iface-sys-rich" style="${px(g.text)};overflow:hidden">${page}</div>` + staticScrollbar(g.scrollbar, 0.55);
  return item(`Story generation failed (${g.width} x ${g.height})`, windowHtml('storygenfailed', g.width, g.height, 'Automatic Story Location Generation Failed', body));
}

const LOG_LINES = [
  ['18:02:09', 'Warning', "Mod 'Primitive Survival' (3.7.4) declares a dependency on game version 1.21.0, but 1.22.7 is installed."],
  ['18:02:11', 'Warning', 'Failed resolving crafting recipe ingredient with code game:ingot-tinbronze in assets/game/recipes/grid/tool/saw.json'],
  ['18:02:11', 'Warning', "Block game:clayoven-brick defines an unknown behavior 'HorizontalOrientable2'. Will ignore."],
  ['18:02:12', 'Error', 'Exception thrown while trying to load mod BetterRuins (0.4.2): System.IO.FileNotFoundException'],
  ['18:02:12', 'Warning', 'Texture asset game:textures/block/stone/rock/granite3.png not found (used by game:rock-granite)'],
];

function logViewerDialog(theme) {
  const g = I.logViewerLayout(tdLine(theme, 'sm'), theme.spacing.base * 9, sysButtonWidth('Close'));
  const lines = LOG_LINES.map(([t, lvl, msg]) => esc(`4.12.2026 ${t} [${lvl}] ${msg}`)).join('\n');
  const body = text(g.heading, 'The following warnings and errors were reported during startup:', { muted: true })
    + inset(g.well) + `<pre class="uix-iface-text uix-iface-sys-log" style="${px(g.text)}">${lines}</pre>` + staticScrollbar(g.scrollbar, 1)
    + tdButton(g.close, 'Close', 'primary', 'Log viewer: Close');
  return item(`Log viewer (${g.width} x ${g.height}, vanilla's 900 wide log)`, windowHtml('logviewer', g.width, g.height, 'Log Viewer', body));
}

function systemDialogs(theme) {
  return `<div class="uix-iface-row">${firstLaunchDialog(theme)}${disconnectedHud(theme)}${confirmRemappingDialog(theme)}</div>`
    + `<div class="uix-iface-row">${storyGenFailedDialog()}${logViewerDialog(theme)}</div>`;
}

/** The disconnected counter counts up (vanilla writes the seconds every frame). */
function wireSystemDialogs(root) {
  const el = root.querySelector('[data-sys-counter]');
  if (!el) return;
  let n = 12;
  const id = setInterval(() => { if (!el.isConnected) { clearInterval(id); return; } n = n >= 59 ? 5 : n + 1; el.textContent = String(n); }, 1000);
}

export default {
  id: 'interfaces',
  title: 'Interfaces',
  icon: 'panel-top',
  // Title-bar and sidebar layouts are measured with the theme fonts.
  themeDependent: true,
  render({ theme }) {
    fonts = fontVars(theme);
    lastTheme = theme;
    const D = I.DIALOG_SHELL;
    const creatureWidth = I.naturalWidth(4, false);
    const containerWidth = Math.max(I.SLOT_GRID_DIALOG.minWidth, CONTENT_WIDTH - creatureWidth - ITEM_GAP);
    const containerSize = I.fitGridInto(CONTAINER_SLOTS, CONTAINER_START, containerWidth, RESERVED_HEIGHT);
    const creatureSize = I.fitGridInto(CREATURE_SLOTS, I.defaultGridSize(CREATURE_SLOTS, 4, Infinity), creatureWidth, RESERVED_HEIGHT);
    const reserve = (id, caption, w, title, slots, size) => item(caption,
      `<div class="uix-iface-reserve" data-reserve="${id}" data-max-width="${w}" data-max-height="${RESERVED_HEIGHT}" data-title="${esc(title)}" style="width:${w}px;height:${RESERVED_HEIGHT}px">${slotGridWindow(id, title, slots, size)}</div>`);
    return header('Interfaces', 'The BetterUIX replacement windows (DES-0010 / DES-0011) at the geometry of the C# layout classes; every synced constant lives in <code>js/interfaces.js</code>. Display only: sample items are stand-ins, nothing is saved.')
      + section('Window shell (UixDialogShellLayout)', `Compact frame: padding ${D.padding}, title bar ${D.titleBarHeight}, content at ${D.contentTop}, inset padding ${D.insetPadding} (vanilla 20 / 31 / 50 / 6). Long titles end in … (hover for the full title); the Movable switch is ${I.FORM_SWITCH.switchWidth * I.TITLE_BAR_SWITCH.maxUnit} × ${I.FORM_SWITCH.switchHeight * I.TITLE_BAR_SWITCH.maxUnit}. Container / creature: drag the right edge, bottom edge or corner grip; it snaps to whole slots and shows a scrollbar when rows are hidden.`,
        `<div class="uix-iface-row">${reserve('container', 'Container (resizable)', containerWidth, CONTAINER_TITLE, CONTAINER, containerSize)}${reserve('creature', 'Creature contents', creatureWidth, 'Pack goat', CREATURE, creatureSize)}</div>`)
      + section('Machines (UixMachineDialogLayout)', 'Quern progress arrow, barrel liquid meter + Seal, firepit fuel flame, cooking arrow and temperatures (gauges loop).',
        `<div class="uix-iface-row">${quern()}${barrel()}${firepit()}</div>`)
      + section('Selectors (UixSelectorDialogLayout)', 'Tool modes (no title bar; hover a mode for its name) and the recipe selector (hover a recipe).',
        `<div class="uix-iface-row">${toolMode(fonts)}${recipeSelector()}</div>`)
      + section('Core windows (UixInventoryDialogLayout / UixCharacterDialogLayout / UixDeathScreenLayout)', `Survival inventory: backpack ${I.INVENTORY_DIALOG.columns} x ${I.INVENTORY_DIALOG.defaultVisibleRows} visible (bag slots excluded) with its scrollbar, crafting grid and output slot. Character window: compact ${I.CHARACTER_DIALOG.tabHeight}px tabs right under the title bar (mod tabs keep their own content, vanilla y 25 lands ${I.CHARACTER_DIALOG.tabsContentGap}px under the tab line), armour + gear columns, player model well ${I.CHARACTER_DIALOG.insetWidth} wide; the stats panel is a ${I.CHARACTER_STATS_DRAWER.width} wide drawer on the window's right edge (shown open and closed; the edge tab toggles it in game and the state is remembered). Death screen: centred card on the overlay backdrop, ${I.DEATH_SCREEN.preferredOffsetY} below centre when the screen allows.`,
        `<div class="uix-iface-row">${inventoryWindow()}${characterWindow(theme, true)}${characterWindow(theme, false)}${deathScreen(theme, fonts, CONTENT_WIDTH)}</div>`)
      + section('Settings window (UixSettingsWindowLayout / UixHotkeyInput)', `In-game settings (escape menu → Settings; the main-menu screen stays vanilla): search across all pages, page list ${I.SETTINGS_WINDOW.navWidth}px wide and Back on the left; on the right the restart banner and the rows (section headers; label + short description, the control right-aligned in a ${I.SETTINGS_WINDOW.controlWidth}px column; in game hover a label for the full help). At most ${I.SETTINGS_WINDOW.defaultWidth} × ${I.SETTINGS_WINDOW.defaultHeight} (fits 1280 × 720 at GUI scale 1), shown here for a ${SETTINGS_SCREEN.w} × ${SETTINGS_SCREEN.h} screen. Key fields capture like the game: click, press a combination, release; Escape cancels; a conflict gets a warning border and a note. Preview only: nothing is saved.`,
        `<div class="uix-iface-row">${item('Settings: graphics page (restart banner)', settingsWindow(0, SETTINGS_GRAPHICS, ['Please restart the game for changes to take effect.', 'Changed: Language']))}${item('Settings: controls page (key capture, one conflict)', settingsWindow(2, SETTINGS_CONTROLS, null))}</div>`)
      + section('Text dialogs (UixTextDialogLayout)', `Batch 5: sign / label / block name text (the editor keeps vanilla's box, MaxWidth + ${I.TEXT_DIALOG.editorExtraWidth} x MaxHeight - ${I.TEXT_DIALOG.editorHeightTrim}, so the in-world wrap is unchanged; signs show the held ink), the sign post (labels left of the eight direction inputs), books (page ${I.TEXT_DIALOG.bookPageWidth} wide, ${BOOK_LINES} lines: vanilla's pagination), the journal (entry list + reading window ${I.TEXT_DIALOG.journalPageWidth} x ${I.TEXT_DIALOG.journalPageHeight}) and the confirm dialog (text ${I.TEXT_DIALOG.confirmTextWidth} wide). Buttons only report the click.`,
        textDialogs(theme))
      + section('Survival handbook (UixHandbookLayout / UixFlatListLayout)', `Batch 6a: overview and detail page share one frame (no jump when switching). The category tabs (vanilla hangs them ${I.HANDBOOK.navWidth + 20}px left of the window) are a nav column inside with the group gap after Tutorials, the Pause game switch under them (single player). Overview: search, result count, the themed flat list (vanilla row geometry, ${I.FLAT_LIST.cellHeight} px rows, ${I.FLAT_LIST.cellSpacing} px spacing; rows drawn by the pages themselves), scrollbar, Back / Close Handbook. Detail: the page stays vanilla (VTML, ${I.HANDBOOK.listWidth} px wide, mods' custom pages too) in a well, Back / Overview / Close. List height ${HANDBOOK_LIST_HEIGHT} here (vanilla listHeight ${I.HANDBOOK.defaultListHeight}). Buttons only report the click.`,
        handbookDialogs(theme))
      + section('Character creation and barber (UixCharacterCreationLayout)', `Batch 6b: the Skin &amp; Voice / Class tabs (vanilla hangs them above the window) move inside and the title follows the tab; both tabs share one ${I.CHARACTER_CREATION.columnWidth * 2 + I.CHARACTER_CREATION.columnGap * 2 + I.CHARACTER_CREATION.previewWidth + 20} wide frame (vanilla 757). Colour parts are swatch grids (hover for the colour name), dropdown parts arrow pickers (the arrows cycle, the select opens the full list); the column break after Voice pitch is vanilla's colbreak, a column that does not fit grows the window. The model wells keep vanilla's widths (${I.CHARACTER_CREATION.previewWidth} / ${I.CHARACTER_CREATION.classPreviewWidth}: vanilla renders the player at fixed offsets from them). Class tab: arrows around the class name, counter, the vanilla VTML description with #84ff84 / #ff8484 mapped to success / danger and the quote to the focus ring. The barber is compact (one column) with a cost badge on each changed part and vanilla's cost line. Clicks only report.`,
        characterCreationDialogs(theme))
      + section('NPC dialogue (UixNpcDialogueLayout)', `Batch 6c: a ${I.NPC_DIALOGUE.portraitWidth} px portrait column (in game the NPC is rendered live in the well, upper body; name and profession under it, Goodbye at the bottom), the transcript stays vanilla rich text (${I.NPC_DIALOGUE.transcriptWidth} wide well, quest mods' components and inline links keep working) and the player's answer links become numbered answer buttons (keys 1 - ${I.NPC_DIALOGUE.maxNumberedAnswers} still answer; answers given before are muted). After an answer the next transcript starts with it as a muted quote (vanilla clears the transcript). The body keeps ${I.NPC_DIALOGUE.bodyHeight} px: the transcript gives way to the answers (at least ${I.NPC_DIALOGUE.minTranscriptHeight}). Clicks only report.`,
        `<div class="uix-iface-row">${npcDialogue(theme)}</div>`)
      + section('System dialogs (UixSystemDialogLayout)', `Batch 6c: first launch info (no title bar, like vanilla; .firstlaunchinfo), the "host not responding" HUD (top right after 5 s without server packets; vanilla writes the seconds counter every frame), confirm remapping (old saves; the backup switch is the vanilla element, restyled by tier B), story generation failed (scrolling ${I.SYSTEM_DIALOGS.storyTextWidth} x ${I.SYSTEM_DIALOGS.storyTextHeight} well) and the startup log viewer (.errorreporter; vanilla's ${I.SYSTEM_DIALOGS.logTextWidth} x ${I.SYSTEM_DIALOGS.logTextHeight} log). Rich texts keep vanilla VTML in the theme text colour. Clicks only report.`,
        systemDialogs(theme))
      + section('Waypoints (UixWaypointDialogLayout)', 'Add / edit waypoint with the same rows as the game; buttons only report the click.',
        `<div class="uix-iface-row">${waypoint(theme, false)}${waypoint(theme, true)}</div>`)
      + section('World map (UixWorldMapSizing / UixMapSidebarLayout)', 'Layer sidebar inside the map: click rows to toggle, the header to collapse; Prospecting shows the ore filter.',
        `<div class="uix-iface-row">${worldMap(fonts, theme)}</div>`)
      + section('Hotbar (UixHotbarStyles / UixHotbarLayout)', `Themed panel, offhand, skill-item gap, 10 slots, slot ${HOTBAR_ACTIVE + 1} active (backpack slots omitted); ${SLOT_GRID.pitch}px pitch.`, hotbar())
      + section('Restyled vanilla elements (global restyle, tier B)', `In game these are REAL vanilla elements (AddShadedDialogBG / AddDialogBG, AddInset, AddVerticalScrollbar, AddCompactVerticalScrollbar, AddSwitch, AddItemSlotGrid) drawn by the RestyleX switches of betteruix-vanilla.json in every unconverted vanilla or mod window; a switch set to false shows vanilla's look. Shaded BG: stroke 5, alpha 0.75. Scrollbars: drag or hover the thumb (it widens; compact ${I.LEGACY_SCROLLBAR.compactThumbWidth} → ${I.LEGACY_SCROLLBAR.compactThumbHoverWidth}px). Switches: off, on, disabled off, disabled on (click to toggle), in vanilla's ${VANILLA_SWITCH.size}px square. Slots: plain, mining bag, sturdy mining bag, quiver and gear colours mixed ${SLOT_STYLE.backgroundTintAmount * 100}% into the themed well.`,
        legacyElements(theme))
      + section('HUD (batch 2: global restyle + HUD replacements)', `In game these are REAL vanilla HUD elements drawn through RestyleStatbars / RestyleGameOverlays / RestyleKeyHints / RestyleItemTooltips (UixStatbar is the themed bar for converted windows), and the in-game error / discovery HUDs replaced by ReplaceIngameError / ReplaceIngameDiscovery. Bars keep vanilla bounds: ticks every line interval (max ${I.HUD_STATBAR.maxTicks}), the health bar flashes every ${HUD_REARM_MS / 1000} s with a previous-value ghost, oxygen shows a future value, satiety fills right to left, the blue bar keeps a mod's own colour (hover for the value). Key chips keep vanilla's exact advance; help lines get a pill. The error toast hides after ${I.INGAME_ERROR.visibleMs / 1000} s (vanilla) and fades over the last ${I.INGAME_ERROR.fadeMs} ms; the discovery text box is re-centred (fixed x ${I.discoveryCenteredX()}).`,
        hudElements(theme));
  },
  mount(root) {
    const report = (detail) => root.dispatchEvent(new CustomEvent('uix-status', { bubbles: true, detail: `Last clicked: ${detail}` }));
    const layoutAll = () => {
      root.querySelectorAll('.uix-iface-titlebar[data-title]').forEach((bar) => layoutTitleBar(bar, fonts));
    };
    // The death card's title height is measured with the theme font: re-lay it out once the web fonts are loaded.
    const layoutDeath = () => {
      const fig = root.querySelector('[data-death-item]');
      if (!fig || !lastTheme) return;
      const html = deathScreen(lastTheme, fonts, CONTENT_WIDTH);
      if (fig.outerHTML !== html) fig.outerHTML = html;
    };
    layoutAll();
    layoutDeath();
    wireHotkeys(root, report);
    wireCharacterCreation(root, report);
    wireSystemDialogs(root);
    document.fonts?.ready.then(() => { if (root.isConnected) { layoutAll(); layoutDeath(); } });

    // Title bars: Movable switch (local), close (reports only).
    root.addEventListener('click', (e) => {
      const toggle = e.target.closest('[data-toggle]');
      if (toggle) {
        const bar = toggle.closest('.uix-iface-titlebar');
        const sw2 = bar.querySelector('.uix-iface-switch');
        const on = sw2.getAttribute('aria-checked') !== 'true';
        sw2.setAttribute('aria-checked', String(on));
        report(`${bar.dataset.title}: ${on ? 'Movable' : 'Fixed'} (preview only)`);
        return;
      }
      if (e.target.closest('[data-close]')) {
        report(`${e.target.closest('.uix-iface-titlebar').dataset.title}: close (preview only, nothing closes)`);
        return;
      }
      const btnEl = e.target.closest('[data-report]');
      if (btnEl) report(`${btnEl.dataset.report} (preview only)`);
    });

    // Hover names (tool mode / recipe selector "name" text).
    root.querySelectorAll('.uix-iface-window').forEach((win) => {
      const name = win.querySelector('[data-hover-name]');
      if (!name) return;
      win.addEventListener('pointerover', (e) => {
        const cell = e.target.closest('[data-name]');
        name.textContent = cell ? cell.dataset.name : name.dataset.fallback;
      });
      win.addEventListener('pointerleave', () => { name.textContent = name.dataset.fallback; });
    });

    root.querySelectorAll('.uix-choicegrid').forEach((g) => wireChoiceGrid(g, (t) => report(`${t} (preview only)`)));

    // Resizable slot grid windows (UixSlotGridDialogLayout.HitTest / Snap).
    const samples = { container: CONTAINER, creature: CREATURE };
    root.querySelectorAll('[data-reserve]').forEach((reserve) => {
      const id = reserve.dataset.reserve;
      const slots = samples[id];
      const maxW = Number(reserve.dataset.maxWidth);
      const maxH = Number(reserve.dataset.maxHeight);
      let win = reserve.querySelector('.uix-iface-window');
      let size = { columns: Number(win.dataset.columns), visibleRows: Number(win.dataset.rows) };
      let drag = null;
      const local = (e) => {
        const r = win.getBoundingClientRect();
        const k = r.width / I.slotGridGeometry(slots.length, size).width; // GUI scale (CSS zoom) factor
        return { x: (e.clientX - r.left) / k, y: (e.clientY - r.top) / k, k };
      };
      const apply = (next) => {
        if (next.columns === size.columns && next.visibleRows === size.visibleRows) return;
        size = next;
        const movable = win.querySelector('.uix-iface-switch')?.getAttribute('aria-checked') === 'true';
        reserve.innerHTML = slotGridWindow(id, reserve.dataset.title, slots, size);
        win = reserve.querySelector('.uix-iface-window');
        win.querySelector('.uix-iface-switch')?.setAttribute('aria-checked', String(movable));
        layoutTitleBar(win.querySelector('.uix-iface-titlebar'), fonts);
        if (drag) win.classList.add('is-resizing');
      };
      reserve.addEventListener('pointermove', (e) => {
        if (drag) {
          const { k } = local(e);
          apply(I.snapGridSize(slots.length, drag.start, drag.handle, (e.clientX - drag.x) / k, (e.clientY - drag.y) / k, maxW, maxH));
          win.dataset.handle = drag.handle;
          return;
        }
        const p = local(e);
        win.dataset.handle = e.target.closest('.uix-iface-window') ? I.slotGridHitTest(I.slotGridGeometry(slots.length, size), p.x, p.y) : 'none';
      });
      reserve.addEventListener('pointerleave', () => { if (!drag) win.dataset.handle = 'none'; });
      reserve.addEventListener('pointerdown', (e) => {
        if (e.button !== 0 || !e.target.closest('.uix-iface-window')) return;
        const p = local(e);
        const handle = I.slotGridHitTest(I.slotGridGeometry(slots.length, size), p.x, p.y);
        if (handle === 'none') return;
        e.preventDefault();
        reserve.setPointerCapture(e.pointerId);
        drag = { handle, start: size, x: e.clientX, y: e.clientY };
        win.classList.add('is-resizing');
      });
      const end = () => {
        if (!drag) return;
        drag = null;
        win.classList.remove('is-resizing');
        win.dataset.handle = 'none';
        report(`Window size: ${size.columns} x ${size.visibleRows} slots (preview only, not saved)`);
      };
      reserve.addEventListener('pointerup', end);
      reserve.addEventListener('pointercancel', end);
    });

    // World map sidebar.
    const sidebar = root.querySelector('[data-sidebar]');
    if (sidebar) {
      const state = { layers: MAP_LAYERS.map((l) => [...l]), collapsed: false, ore: 0 };
      const markers = root.querySelectorAll('.uix-iface-map__marker');
      const syncMarkers = () => {
        const prospecting = state.layers.some((l) => l[2] && l[1]);
        markers.forEach((m) => { m.hidden = !prospecting || (state.ore !== 0 && Number(m.dataset.ore) !== state.ore); });
      };
      const sync = () => {
        renderSidebar(sidebar, state);
        initWidgets(sidebar);
        syncMarkers();
      };
      // The select reports itself in the footer ("Ore filter: ..."); only the markers follow it.
      sidebar.addEventListener('uix-change', (e) => {
        state.ore = Number(e.detail?.value ?? 0);
        syncMarkers();
      });
      sidebar.addEventListener('click', (e) => {
        if (e.target.closest('[data-header]')) {
          state.collapsed = !state.collapsed;
          sync();
          report(`Map layers: ${state.collapsed ? 'collapsed' : 'expanded'}`);
          return;
        }
        const row = e.target.closest('[data-row]');
        if (row) {
          const layer = state.layers[Number(row.dataset.row)];
          layer[1] = !layer[1];
          sync();
          report(`Map layer ${layer[0]}: ${layer[1] ? 'on' : 'off'}`);
        }
      });
      sync();
    }

    // Restyled vanilla switches (local toggle) and scrollbars (drag the thumb; vanilla value logic).
    root.addEventListener('click', (e) => {
      const legacy = e.target.closest('[data-legacy-switch]');
      if (!legacy || legacy.disabled) return;
      const on = legacy.getAttribute('aria-checked') !== 'true';
      legacy.setAttribute('aria-checked', String(on));
      report(`Vanilla switch ${legacy.dataset.legacySwitch}: ${on ? 'on' : 'off'}`);
    });
    root.querySelectorAll('[data-legacy-sb]').forEach((bar) => {
      const thumb = bar.querySelector('.uix-iface-legacy-sb__thumb');
      const handle = Number(bar.dataset.handleHeight);
      let drag = null;
      const scaleOf = (r) => r.height / bar.offsetHeight || 1; // GUI scale (CSS zoom) factor
      const move = (e) => {
        const r = bar.getBoundingClientRect();
        const max = Math.max(0, bar.offsetHeight - handle);
        const top = Math.min(max, Math.max(0, (e.clientY - r.top) / scaleOf(r) - drag));
        thumb.style.top = `${top}px`;
      };
      bar.addEventListener('pointerdown', (e) => {
        if (e.button !== 0) return;
        e.preventDefault();
        bar.setPointerCapture(e.pointerId);
        const r = bar.getBoundingClientRect();
        const y = (e.clientY - r.top) / scaleOf(r);
        const top = parseFloat(thumb.style.top) || 0;
        drag = y >= top && y <= top + handle ? y - top : handle / 2;
        bar.classList.add('is-dragging');
        move(e);
      });
      bar.addEventListener('pointermove', (e) => { if (drag !== null) move(e); });
      const end = () => {
        if (drag === null) return;
        drag = null;
        bar.classList.remove('is-dragging');
      };
      bar.addEventListener('pointerup', end);
      bar.addEventListener('pointercancel', end);
    });

    // HUD: the health bar's flash (UixStatbarLayout.AdvanceFlash: ring opacity + jitter) re-armed every HUD_REARM_MS, and the
    // error toast's 5 s life (UixIngameErrorLayout.Alpha), replayed with a shake on click.
    const flashBars = [...root.querySelectorAll('[data-hud-flash]')].map((el) => ({ el, ring: el.querySelector('.uix-iface-hud-bar__ring'), state: { shouldFlash: true, flashTime: 0 } }));
    const toast = root.querySelector('[data-hud-error]');
    let errorStart = performance.now();
    toast?.addEventListener('click', () => {
      errorStart = performance.now();
      toast.classList.remove('is-shaking');
      void toast.offsetWidth;
      toast.classList.add('is-shaking');
      report('In-game error replayed');
    });
    let lastArm = performance.now();
    let lastFrame = performance.now();
    const hudTick = (now) => {
      const dt = Math.min(0.1, (now - lastFrame) / 1000);
      lastFrame = now;
      if (now - lastArm >= HUD_REARM_MS) {
        lastArm = now;
        flashBars.forEach((b) => { b.state = { shouldFlash: true, flashTime: 0 }; });
      }
      for (const b of flashBars) {
        const f = I.statbarFlash(b.state.shouldFlash, b.state.flashTime, dt);
        b.state = f;
        const j = I.HUD_STATBAR.jitterAmplitude * f.alpha;
        b.ring.style.opacity = f.alpha.toFixed(3);
        b.el.style.translate = f.alpha > 0 ? `${Math.trunc((Math.random() * 2 - 1) * j)}px ${Math.trunc((Math.random() * 2 - 1) * j)}px` : '';
      }
      if (toast) {
        // Replays every 6 s so the fade is visible without clicking.
        if (now - errorStart > I.INGAME_ERROR.visibleMs + 1000) errorStart = now;
        toast.style.opacity = I.ingameErrorAlpha(now - errorStart).toFixed(3);
      }
    };

    // Gauge loop (quern / firepit): value = (t mod period) / period, fuel counts down.
    const gauges = [...root.querySelectorAll('[data-gauge]')];
    const start = performance.now();
    const tick = (now) => {
      if (!root.isConnected) return;
      hudTick(now);
      const t = (now - start) / 1000;
      for (const g of gauges) {
        const p = Number(g.dataset.period);
        const v = g.dataset.gauge === 'down' ? 1 - (t % p) / p : (t % p) / p;
        g.style.setProperty('--v', v.toFixed(4));
        g.toggleAttribute('data-out', v < 0.001);
      }
      requestAnimationFrame(tick);
    };
    requestAnimationFrame(tick);
  },
};
