import { btn, esc, header, icon, menuItems, search, section, select, slider, sw } from './_html.js';
import { themeToCssVars } from '../theme.js';
import { initWidgets } from '../widgets/index.js';
import * as Sc from '../widgets/scroll.js';
import { SLOT_GRID, SLOT_STYLE, SLOT_TAG, hotbarGeometry } from '../inventory.js';
import { wireChoiceGrid } from './inventory.js';
import { applyOrnateCapShift, loadOrnatePalettes, ornateBtn, ornateShadowVars } from '../ornate.js';
import * as I from '../interfaces.js';
import { BUTTON_METRICS, navListPreferredWidth, rowPlace } from '../controls-consts.js';
import { line as pxLine, roundHalfUp } from '../pixel.js';
import { mainMenuSettingsSection, wireMainMenuSettings, mainMenuSettingsWelcomeScreen } from './mainmenu-settings.js';
import { worldsSection, wireWorlds, worldsWelcomeScreen } from './mainmenu-worlds.js';
import { worldEditSection, wireWorldEdit } from './mainmenu-worldedit.js';
import { mainMenuModsSection, wireMainMenuMods, mainMenuModsWelcomeScreen } from './mainmenu-mods.js';
import { betterModsScreensSection, wireBetterModsScreens } from './mainmenu-bettermods.js';
import { betterModsWindowsSection, wireBetterModsWindows } from './mainmenu-bettermods-windows.js';
import { ingameBetterModsSection, wireIngameBetterMods } from './ingame-bettermods.js';
import { loadingScreensSection, wireLoadingScreens } from './mainmenu-loading.js';
import { pauseMenuSection, wirePauseMenu } from './ingame-pause.js';
import { mainMenuConfirmSection } from './mainmenu-confirm.js';
import { creditsColumnHtml, creditsTuningHtml, wireCreditsColumn, wireCreditsTuning } from './mainmenu-credits.js';
import { CREDITS_MOVIE } from '../mainmenu-credits-consts.js';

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
/** A clay-forming sized recipe list: 8 rows of 7, more than RECIPE_MAX_VISIBLE_ROWS, so the second demo scrolls. */
const RECIPE_SCROLL_SAMPLE = 52;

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
    label: f('sm', 'body'), // TitleBarMovableSwitch.LabelFont (sm since TY-03; also measures the sm barber note)
    sidebarLabel: f('sm', 'body'), // UixMapLayerSidebar.LabelFont
    section: f('xs', 'button'), // UixMapLayerSidebar.SectionFont
    chatTab: f('sm', 'button'), // UixChatDialog.TabFont
    chatChip: f('xs', 'button'), // UixChatDialog.ChipFont
    name: `500 ${v['--uix-text-base']} ${v['--uix-font-family-medium']}`, // UixSelectorDialogs.NameFont
    xs: theme.typography.sizes.xs,
    settingsLabel: f('base', 'button'), // UixSettingsPanel row label (Base, button weight)
    button: f('base', 'button'), // UixButton md label (UixButton.MeasureWidth)
    buttonSm: f('sm', 'button'), // UixButton sm label
    toggleLabel: f('base', 'body'), // UixToggle label (UixToggle.Measure)
    navTab: f('base', 'button'), // UixTabs label (Base, button weight): creative inventory nav width
    settingsDesc: f('sm', 'body'), // row description (Sm, muted)
    settingsLabelLine: Math.ceil(theme.typography.sizes.base * 1.35),
    settingsDescLine: Math.ceil(theme.typography.sizes.sm * 1.35),
  };
}

function measure(text, font) {
  measureCtx.font = font;
  return measureCtx.measureText(text).width;
}

/**
 * UixButton.MeasureWidth: the label at the button font (the theme's button weight: what the mod measures through the UI font weight)
 * plus the padding on both sides, rounded up. What the dialogs' button rows grow their design widths to (rowGrow / rowPlace).
 */
function buttonWidth(label, size = 'md') {
  if (!fonts || !lastTheme) return 0;
  return Math.ceil(measure(label, size === 'sm' ? fonts.buttonSm : fonts.button) + 2 * BUTTON_METRICS[`${size}PaddingStep`] * lastTheme.spacing.base);
}

/** UixToggle.Measure width of a switch: track + ToggleGap (space-2) + the label at the body font, rounded up. */
function switchWidth(label) {
  if (!fonts || !lastTheme) return 0;
  return Math.ceil(I.FORM_SWITCH.switchWidth + 2 * lastTheme.spacing.base + measure(label, fonts.toggleLabel));
}

/**
 * UixHandbookDialog.Geometry: Back, Close Handbook, Overview, Close measured (handbookLayout's *Required arguments), then navPreferred
 * (UixHandbookDialog.NavPreferredWidth: the category list without icons, or the Pause game switch with its label when wider).
 */
const handbookButtonWidths = () => [buttonWidth('Back'), buttonWidth('Close Handbook'), buttonWidth('Overview'), buttonWidth('Close'),
  handbookNavPreferred()];

function handbookNavPreferred() {
  if (!fonts || !lastTheme) return 0;
  const nav = navListPreferredWidth(HANDBOOK_TABS.map(([name]) => measure(name, fonts.navTab)), lastTheme.spacing.base, { withIcons: false });
  return Math.max(nav, switchWidth('Pause game'));
}

/**
 * UixSettingsPanel.NavPreferredWidth: the page list with every title in full (UixTabs.PreferredVerticalWidth, icons), plus the scroll
 * gutter (UixScrollView.Gutter 12) when the list overflows its column (here: the overflow variant).
 */
function settingsNavPreferred(pages, overflow) {
  if (!fonts || !lastTheme) return 0;
  const labels = pages.map((p) => measure(p.heading ?? p[0], fonts.navTab));
  return navListPreferredWidth(labels, lastTheme.spacing.base) + (overflow ? 12 : 0);
}

/** UixCharacterCreationDialog.LabelWidths: the buttons and the Show dressed switch measured. */
const ccLabelWidths = () => ({
  randomize: buttonWidth('Randomize'), lastSelection: buttonWidth('Last selection'), confirmSkin: buttonWidth('Confirm Skin'),
  confirmClass: buttonWidth('Confirm Class'), cancel: buttonWidth('Cancel'), showDressed: switchWidth('Show dressed'),
});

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

/**
 * Title bar placeholder; layoutTitleBars() positions title / status / label / switch / close (needs the theme fonts). `status` = the
 * optional muted status line (UixThemedDialogTitleBar.StatusText, class label.muted).
 */
function titleBar(title, width, { barHeight = I.DIALOG_SHELL.titleBarHeight, movable = false, status = '' } = {}) {
  const close = I.closeIconRect(width);
  return `<div class="uix-iface-titlebar" style="width:${width}px;height:${barHeight}px" data-title="${esc(title)}" data-width="${width}" data-bar-height="${barHeight}">
    <span class="uix-iface-titlebar__title"></span>${status ? `<span class="uix-iface-titlebar__status" data-uix-style="label.muted" data-status="${esc(status)}"></span>` : ''}
    <span class="uix-iface-titlebar__label" data-toggle>Movable</span>
    <button type="button" class="uix-iface-switch" role="switch" aria-checked="${movable}" aria-label="Movable" data-toggle></button>
    <button type="button" class="uix-iface-titlebar__close" data-uix-style="button.close" style="${px(I.closeButtonRect(close))}" aria-label="Close" data-close>${icon('x', { size: 14 })}</button>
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
  const statusEl = bar.querySelector('.uix-iface-titlebar__status');
  if (statusEl) {
    // TitleBarStatusText: right-aligned in UixTitleBarMovableLayout.StatusSlot, ellipsized to it (the title wins).
    const slot = I.titleBarStatusSlot(I.TITLE_BAR.titlePaddingLeft, Math.min(measure(title, f.title), l.titleMaxWidth), l.titleMaxWidth, barHeight - 1);
    const textWidth = Math.min(Math.ceil(measure(statusEl.dataset.status, f.label)), slot.w);
    statusEl.textContent = statusEl.dataset.status;
    statusEl.hidden = slot.w <= 0;
    statusEl.style.cssText = `left:${I.titleBarStatusX(slot, textWidth)}px;width:${textWidth}px;height:${slot.h}px;line-height:${slot.h}px`;
  }
  label.hidden = !l.showLabel;
  label.style.cssText = `left:${l.label.x}px;top:${l.label.y + l.label.h / 2}px`;
  const track = bar.querySelector('.uix-iface-switch');
  track.style.cssText = `${px(l.track)};--_u:${l.unit}`;
}

function windowHtml(id, width, height, title, body, { barHeight, movable = false, extra = '', status = '' } = {}) {
  return `<div class="uix-iface-window" data-window="${id}" style="width:${width}px;height:${height}px"${extra}>
    ${title ? titleBar(title, width, { barHeight, movable, status }) : ''}${body}</div>`;
}

const item = (caption, inner) => `<figure class="uix-iface-item"><figcaption>${caption}</figcaption>${inner}</figure>`;

const text = (r, content, { muted = false, center = false, style = '' } = {}) =>
  `<p class="uix-iface-text${muted ? ' uix-iface-text--muted' : ''}${center ? ' uix-iface-text--center' : ''}" style="left:${r.x}px;top:${r.y}px;width:${r.w}px;${style}">${content}</p>`;

function arrowGauge(r, period) {
  const g = I.progressArrow({ ...r, x: 0, y: 0 });
  return `<div class="uix-iface-gauge" style="${px(r)}" data-gauge="up" data-period="${period}">
    <div class="uix-iface-gauge__track" data-uix-style="progress.track" style="${px(g.track)}"><div class="uix-iface-gauge__fill" data-uix-style="progress.bar.success"></div></div>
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
    <div class="uix-iface-gauge__flame" data-uix-style="gauge.flame" style="${px(iconRect)}">${icon('flame', { size: g.iconSize })}</div>
    <div class="uix-iface-gauge__track" data-uix-style="progress.track" style="${px(g.bar)}"><div class="uix-iface-gauge__fill uix-iface-gauge__fill--fuel" data-uix-style="gauge.fuel"></div></div></div>`;
}

const inset = (r) => `<div class="uix-iface-inset" style="${px(r)}"></div>`;

function grip(g) {
  const { dotSize, dotStep, dotRows } = I.RESIZE_GRIP;
  const r = g.grip.x + g.grip.w;
  const b = g.grip.y + g.grip.h;
  const dots = [];
  for (let a = 0; a < dotRows; a++) {
    for (let c = 0; a + c < dotRows; c++) dots.push(`<i class="uix-iface-grip" data-uix-style="window.grip" style="left:${r - dotSize - a * dotStep}px;top:${b - dotSize - c * dotStep}px;width:${dotSize}px;height:${dotSize}px"></i>`);
  }
  return dots.join('');
}

function scrollbar(g) {
  const w = I.SCROLLBAR.thumbWidth;
  const track = { x: g.scrollbar.x + (g.scrollbar.w - w) / 2, y: g.scrollbar.y, w, h: g.scrollbar.h };
  const thumb = { ...track, h: track.h * Math.max(0.05, g.visibleRows / g.rows) };
  return `<i class="uix-iface-scrollbar__track" data-uix-style="scrollbar.track" style="${px(track)}"></i><i class="uix-iface-scrollbar__thumb" data-uix-style="scrollbar.thumb" style="${px(thumb)}"></i>`;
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
  const l = I.barrelLayout(buttonWidth('Seal', 'sm'));
  const level = 10 / 50; // UixMachineGauges.LiquidFraction(1000, 100, 50)
  const t = l.contentText;
  const body = slot(l.inputSlot, ['meat', 4])
    + `<div style="${px(l.sealButton)};display:flex">${btn('Seal', { variant: 'secondary', size: 'sm', attrs: 'data-report="Barrel: Seal" style="width:100%"' })}</div>`
    + `<div class="uix-iface-liquid" data-uix-style="gauge.liquid" style="${px(l.meter)};--level:${level};--_liquid:${WATER}"><i class="uix-iface-liquid__fill"></i><i class="uix-iface-liquid__line" data-uix-style="gauge.liquid.level"></i><i class="uix-iface-liquid__rim" data-uix-style="gauge.liquid.rim"></i></div>`
    + inset(l.contentPanel)
    + text(t, 'Contents:<br>10 litres of Water')
    + text({ ...t, y: t.y + 60 }, 'Contents will seal into a recipe after the curing time.', { muted: true });
  return item('Barrel', windowHtml('barrel', l.width, l.height, 'Barrel', body));
}

/**
 * UixRecipePreview: a recipe.preview well (recipe.preview.error for a ratio error) with the text wrapping before an optional badge.info
 * lock badge (right end, vertically centred) and the label.muted empty hint. Text parsed like the C# (parseMixingBowlText).
 */
function recipePreview(r, raw) {
  const c = I.parseMixingBowlText(raw);
  const P = I.RECIPE_PREVIEW;
  const cls = c.kind === 'error' ? 'recipe.preview.error' : 'recipe.preview';
  const body = c.kind === 'empty'
    ? '<span class="uix-recipe-preview__text uix-recipe-preview__text--hint" data-uix-style="label.muted">Add ingredients</span>'
    : `<span class="uix-recipe-preview__text">${esc(c.text)}</span>`;
  const badge = c.locked ? '<span class="uix-badge uix-badge--info uix-recipe-preview__badge" data-uix-style="badge.info">Locked</span>' : '';
  return `<div class="uix-recipe-preview${c.kind === 'error' ? ' uix-recipe-preview--error' : ''}" data-uix-style="${cls}" style="${px(r)};padding:${P.paddingY}px ${P.paddingX}px;gap:${P.badgeGap}px">${body}${badge}</div>`;
}

/** An empty slot with a UixSlotHint: faint slot.hint icon, tooltip on hover. */
function hintSlot(r, tooltip, iconName) {
  return `<div class="uix-slot" style="left:${r.x}px;top:${r.y}px" data-tooltip="${esc(tooltip)}" aria-label="${esc(tooltip)}"><span class="uix-slot__hint" data-uix-style="slot.hint">${icon(iconName, { size: I.SLOT_HINT.iconSize })}</span></div>`;
}

/** A Culinary Artillery's mixing bowl as BetterUIX converts it (UixMixingBowlLayout). */
function mixingBowl() {
  const l = I.mixingBowlLayout();
  const { pitch } = I.MACHINE_DIALOG;
  const cells = [['flour', 8], ['blueberry', 2], null, null, null, null]
    .map((e, i) => slot({ x: l.ingredientSlots.x + i * pitch, y: l.ingredientSlots.y }, e)).join('');
  const body = recipePreview(l.preview, '(Locked) Will create 4 servings of honey bread dough') + cells + arrowGauge(l.progress, 4)
    + hintSlot(l.potSlot, 'Cooking container', 'cooking-pot') + slot(l.outputSlot, null);
  return item(`Mixing bowl (${l.width} x ${l.height}; hover the empty pot slot)`, windowHtml('mixing-bowl', l.width, l.height, 'Mixing bowl', body));
}

/** The other recipe preview states, each in a well of the mixing bowl's preview size. */
function recipePreviewStates() {
  const l = I.mixingBowlLayout();
  const r = { x: 0, y: 0, w: l.preview.w, h: l.preview.h };
  return [
    ['Recipe', 'Will create 4 servings of honey bread dough'],
    ['Ratio error (recipe.preview.error)', 'The item ratios are wrong for honey bread dough'],
    ['Empty (label.muted hint)', ''],
  ].map(([caption, raw]) => item(caption, `<div style="position:relative;width:${r.w}px;height:${r.h}px">${recipePreview(r, raw)}</div>`)).join('');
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
  const name = `<span class="uix-iface-name uix-iface-text--center" style="${px(l.name)}" data-hover-name data-fallback="${esc(TOOL_MODES[0][0][0])}">${esc(TOOL_MODES[0][0][0])}</span>`;
  return item('Tool mode', windowHtml('toolmode', l.width, l.height, null, cells.join('') + name));
}

/**
 * The recipe selector for count recipes (the RECIPES samples repeated). Up to RECIPE_MAX_VISIBLE_ROWS rows as before; with more, the
 * grid scrolls inside its clip (wheel over the window; the thumb follows) next to a themed scrollbar (UixRecipeSelectorLayout).
 */
function recipeSelector(count = RECIPES.length, label = 'Recipe selector') {
  const l = I.recipeSelectorLayout(count);
  const { pitch } = I.SELECTOR_DIALOG;
  const names = Array.from({ length: count }, (_, i) => RECIPES[i % RECIPES.length]);
  // Scrolling: cells relative to the clip's content (moved by the wheel), else at their dialog position.
  const origin = l.scrolls ? { x: 0, y: 0 } : { x: l.grid.x, y: l.grid.y };
  const cells = names.map((name, i) => {
    const r = { x: origin.x + (i % l.columns) * pitch, y: origin.y + Math.floor(i / l.columns) * pitch };
    return `<div class="uix-slot" style="left:${r.x}px;top:${r.y}px" data-name="${esc(name)}" title="${esc(name)}"><span class="uix-slot__item">${icon(RECIPE_ICONS[i % RECIPE_ICONS.length], { size: 26 })}</span></div>`;
  }).join('');
  const grid = l.scrolls
    ? `<div class="uix-iface-recipe-clip" data-recipe-clip data-max-scroll="${l.maxScroll}" style="position:absolute;overflow:hidden;${px(l.clip)}">`
      + `<div data-recipe-content style="position:absolute;left:0;top:0;width:${l.grid.w}px;height:${l.grid.h}px">${cells}</div></div>`
      + `<div data-recipe-scrollbar data-fraction="${l.clip.h / (l.clip.h + l.maxScroll)}">${staticScrollbar(l.scrollbar, l.clip.h / (l.clip.h + l.maxScroll))}</div>`
    : cells;
  const body = inset(l.inset) + grid
    + `<span class="uix-iface-name" style="${px(l.name)}" data-hover-name data-fallback="${esc(names[0])}">${esc(names[0])}</span>`
    + text(l.description, 'Knap a flint stone into the outlined shape.', { muted: true })
    + text(l.ingredient, 'Requires 1 x Flint');
  return item(label, windowHtml(l.scrolls ? 'recipe-scroll' : 'recipe', l.width, l.height, 'Select Recipe', body));
}

/** Mouse wheel over a scrolling recipe selector: moves the grid in its clip (clamped to maxScroll, one row per notch) and the thumb. */
function wireRecipeScroll(root) {
  root.querySelectorAll('[data-recipe-clip]').forEach((clip) => {
    const win = clip.parentElement;
    const content = clip.querySelector('[data-recipe-content]');
    const thumb = win.querySelector('[data-recipe-scrollbar] .uix-iface-scrollbar__thumb');
    const track = win.querySelector('[data-recipe-scrollbar] .uix-iface-scrollbar__track');
    const max = Number(clip.dataset.maxScroll) || 0;
    let scroll = 0;
    win.addEventListener('wheel', (e) => {
      if (max <= 0) return;
      e.preventDefault();
      scroll = Math.min(max, Math.max(0, scroll + Math.sign(e.deltaY) * I.SELECTOR_DIALOG.pitch));
      content.style.transform = `translateY(${-scroll}px)`;
      if (thumb && track) {
        const room = track.offsetHeight - thumb.offsetHeight;
        thumb.style.transform = `translateY(${room * (scroll / max)}px)`;
      }
    }, { passive: false });
  });
}

// ---------- core windows (UixInventoryDialogLayout / UixCharacterDialogLayout / UixDeathScreenLayout) ----------

/** Static themed scrollbar at a fraction (the in-game UixScrollbar; a full inert track when nothing scrolls). */
function staticScrollbar(r, fraction) {
  const w = I.SCROLLBAR.thumbWidth;
  const track = { x: r.x + (r.w - w) / 2, y: r.y, w, h: r.h };
  const thumb = fraction < 1 ? `<i class="uix-iface-scrollbar__thumb" data-uix-style="scrollbar.thumb" style="${px({ ...track, h: track.h * Math.max(0.05, fraction) })}"></i>` : '';
  return `<i class="uix-iface-scrollbar__track" data-uix-style="scrollbar.track" style="${px(track)}"></i>${thumb}`;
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
  return `<button type="button" class="uix-iface-drawer-toggle" data-uix-style="drawer.toggle" style="${px(r)}" aria-label="${open ? 'Hide' : 'Show'} stats" aria-expanded="${open}" data-report="Character window: stats drawer ${open ? 'close' : 'open'} tab">${icon(open ? 'chevron-left' : 'chevron-right', { size: I.CHARACTER_STATS_DRAWER.toggleWidth - 2 })}</button>`;
}

/** UixCharacterStatsDrawer: the drawer flush with the window's right edge (left = window width), as tall as the window. */
function statsDrawer(theme, left, windowHeight) {
  const d = I.statsDrawerLayout(windowHeight, DRAWER_ROWS.map(([kind]) => kind));
  const S = I.CHARACTER_STATS_DRAWER;
  const lineH = Math.ceil(theme.typography.sizes.sm * theme.typography['line-height']);
  const textOffset = I.statsDrawerLabelTextOffset(S.rowHeight, lineH);
  const v = d.viewport;
  const abs = (r, dy = 0) => ({ x: v.x + r.x, y: v.y + r.y + dy, w: r.w, h: r.h });
  const body = d.rows.map((r, i) => {
    const [kind, label, value] = DRAWER_ROWS[i];
    // Labels sit in one-row label boxes (UixStaticText, vanilla's 20-unit label bounds), the line centred in the box.
    const box = I.statsDrawerLabelBox(r);
    if (kind === 'header') {
      return text(abs(box, textOffset), label, { style: 'font-weight:var(--uix-weight-button)' });
    }
    const labelHtml = text(abs(box, textOffset), label, { muted: true });
    if (kind === 'bar') return labelHtml + hudStatbar(theme, label, 'food', value, DRAWER_BAR_MAX, DRAWER_BAR_MAX / 10, { size: { w: r.value.w, h: r.value.h }, at: abs(r.value) });
    return labelHtml + text(abs(r.value, textOffset), value);
  }).join('');
  return `<div class="uix-iface-window uix-iface-drawer" data-window="statsdrawer" style="position:absolute;left:${left}px;top:0;width:${d.width}px;height:${d.height}px">${body}</div>`
    + `<div style="position:absolute;left:${left}px;top:0">${drawerToggle(d.toggle, true)}</div>`;
}

/** Vanilla's environment text (lang character-envtext) with sample values. */
const ENV_SAMPLE_TEXT = 'Date: 15. May, Year 1, 08:20\nOutside Temperature: 18°C\nRainfall in this Area: Common';

/** UixCharacterEnvironment: the merged environment strip (panel, heading, label / value rows). */
function environmentStrip(theme, e, lines) {
  const lineH = Math.ceil(theme.typography.sizes.sm * theme.typography['line-height']);
  const textOffset = Math.max(0, Math.floor((I.CHARACTER_ENVIRONMENT.rowHeight - lineH) / 2));
  const off = (r) => ({ ...r, y: r.y + textOffset });
  return `<div class="uix-panel uix-iface-env" data-uix-style="panel" style="${px(e.panel)}"></div>`
    + text(off(e.header), 'Environment', { style: 'font-weight:var(--uix-weight-button)' })
    + lines.map((line, i) => (line.label ? text(off(e.rows[i].label), esc(line.label), { muted: true }) : '') + text(off(e.rows[i].value), esc(line.value))).join('');
}

function characterWindow(theme, drawerOpen) {
  const g = I.characterDialogLayout(I.CHARACTER_DIALOG.tabStripHeight, true);
  const envLines = I.environmentParse(ENV_SAMPLE_TEXT);
  const env = I.environmentLayout(g, envLines);
  const height = env.windowHeight;
  const { pitch } = I.SLOT_GRID_DIALOG;
  const column = (r, ids) => ids.map((id, i) => slot({ x: r.x, y: r.y + i * pitch }, GEAR[id] ?? null)).join('');
  const tabs = `<div class="uix-tabs uix-iface-tabs" data-uix="tabs" style="${px(g.tabs)};--uix-iface-tab-height:${I.CHARACTER_DIALOG.tabHeight}px"><div class="uix-tabs__list" role="tablist">`
    + ['Character', 'Traits'].map((name, i) => `<button type="button" class="uix-tab" role="tab" aria-selected="${i === 0}" data-report="Character window: tab ${name}">${name}</button>`).join('')
    + '</div></div>';
  const body = tabs
    + slot(g.armorHead, GEAR[12]) + slot(g.armorBody, GEAR[13]) + slot(g.armorLegs, null)
    + column(g.leftSlots, [0, 1, 2, 11, 3, 4])
    + inset(g.inset) + text({ ...g.inset, y: g.inset.y + g.inset.h / 2 - 10 }, '(player model)', { muted: true, center: true })
    + column(g.rightSlots, [6, 7, 8, 10, 5, 9])
    + environmentStrip(theme, env, envLines);
  const win = windowHtml('character', g.width, height, 'Tyron - Commoner', body);
  const drawerWidth = drawerOpen ? I.CHARACTER_STATS_DRAWER.width : 0;
  const extra = drawerOpen ? statsDrawer(theme, g.width, height) : drawerToggle(I.statsDrawerToggleRect(g.width, height), false);
  const width = g.width + drawerWidth + I.CHARACTER_STATS_DRAWER.toggleWidth;
  return item(drawerOpen ? 'Character window + stats drawer (open)' : 'Character window (stats drawer closed)',
    `<div class="uix-iface-drawer-host" style="width:${width}px;height:${height}px">${win}${extra}</div>`);
}

/** A hosted Character tab's frame (area-relative): another mod's patched ComposeCharacterTab drawing a 414 x 356 inset at y 22. */
const HOSTED_FRAME = { x: 0, y: 22, w: 414, h: 356 };
/** That tab's measured area need (extent 416 x 378 minus the 3 unit bleed, UixHostedTabLayout.AreaFor). */
const HOSTED_AREA = { w: 413, h: 375 };
/** Sample rows of a long mod / vanilla tab (Collections) and the scroll position shown. */
const SCROLL_ROWS = 28;
const SCROLL_ROW_HEIGHT = 22;
const SCROLL_OFFSET = 120;

/**
 * The fixed-size character window with a hosted Character tab (ComputeForCharacterTab: the window follows the hosted tab, the environment
 * card lines up with its frame, WithColumn), showing either that tab or a long tab scrolling in the same window (Viewport, ScrollContentHeight;
 * UixScrollView thumb in the shell padding, ScrollbarOverhang).
 */
function characterHostedWindow(theme, scrolledTab) {
  const C2 = I.CHARACTER_DIALOG;
  const g = I.characterLayoutForCharacterTab(C2.tabStripHeight, true, HOSTED_AREA.w, HOSTED_AREA.h, HOSTED_FRAME);
  const envLines = I.environmentParse(ENV_SAMPLE_TEXT);
  const env = I.environmentLayout(g, envLines);
  const height = env.windowHeight;
  const names = ['Character', 'Traits', 'Collections'];
  const selected = scrolledTab ? 2 : 0;
  const tabs = `<div class="uix-tabs uix-iface-tabs" data-uix="tabs" style="${px(g.tabs)};--uix-iface-tab-height:${C2.tabHeight}px"><div class="uix-tabs__list" role="tablist">`
    + names.map((name, i) => `<button type="button" class="uix-tab" role="tab" aria-selected="${i === selected}" data-report="Character window (fixed): tab ${name}">${name}</button>`).join('')
    + '</div></div>';
  const v = I.characterViewport(g);
  const a = I.characterAreaInViewport(g);
  let content;
  if (scrolledTab) {
    // Vanilla-convention content: rows from area y 25, laid out from the area's width; it scrolls inside the viewport.
    const extentHeight = C2.vanillaTabContentTop + SCROLL_ROWS * SCROLL_ROW_HEIGHT;
    const total = I.characterScrollContentHeight(g, extentHeight);
    const offset = Math.min(SCROLL_OFFSET, total - v.h);
    const rows = [];
    for (let i = 0; i < SCROLL_ROWS; i++) {
      rows.push(text({ x: a.x, y: a.y + C2.vanillaTabContentTop + i * SCROLL_ROW_HEIGHT - offset, w: a.w, h: SCROLL_ROW_HEIGHT }, `Collection entry ${i + 1}`, { muted: i % 2 === 1, style: 'position:absolute' }));
    }
    const edge = 2; // UixScrollView.EdgeInset
    const w = I.SCROLLBAR.thumbWidth;
    const track = v.h - 2 * edge;
    const length = Math.max(16, track * v.h / total);
    const start = (track - length) * (offset / (total - v.h));
    const thumb = { x: v.x + v.w - edge - w, y: v.y + edge + start, w, h: length };
    content = `<div style="${px(v)};position:absolute;overflow:hidden">${rows.join('')}</div>`
      + `<i class="uix-iface-scrollbar__thumb" data-uix-style="scrollbar.thumb" style="${px(thumb)}"></i>`;
  } else {
    const frame = { x: g.modTabArea.x + HOSTED_FRAME.x, y: g.modTabArea.y + HOSTED_FRAME.y, w: HOSTED_FRAME.w, h: HOSTED_FRAME.h };
    content = inset(frame) + text({ ...frame, y: frame.y + frame.h / 2 - 10 }, '(hosted Character tab: the other mod\'s layout)', { muted: true, center: true });
  }
  const body = tabs + content + environmentStrip(theme, env, envLines);
  const win = windowHtml(scrolledTab ? 'character-scroll' : 'character-hosted', g.width, height, 'Tyron - Commoner', body);
  return item(scrolledTab ? `Fixed size: a long tab scrolls (${g.width} x ${height})` : `Hosted Character tab sizes the window, card on its frame (${g.width} x ${height})`,
    `<div class="uix-iface-drawer-host" style="width:${g.width}px;height:${height}px">${win}</div>`);
}

/** A wide hosted tab (a mod's table, columns x rows) and the scroll position shown (both axes, TODO-0436). */
const WIDE_COLUMNS = 9;
const WIDE_COLUMN_WIDTH = 72;
const WIDE_ROWS = 18;
const WIDE_OFFSET = { x: 110, y: 64 };

/**
 * The fixed-size character window with a hosted tab wider and taller than its content: it scrolls both ways (UixScrollView with
 * HorizontalScroll; ScrollContentWidth / ScrollContentHeight; UixScrollAxes.Bars with no vertical bar space, the vertical thumb sits in the
 * ScrollbarOverhang): the vertical thumb in the shell padding, the horizontal thumb along the content's bottom edge, the corner left empty.
 */
function characterWideTabWindow(theme) {
  const C2 = I.CHARACTER_DIALOG;
  const g = I.characterLayoutForCharacterTab(C2.tabStripHeight, true, HOSTED_AREA.w, HOSTED_AREA.h, HOSTED_FRAME);
  const envLines = I.environmentParse(ENV_SAMPLE_TEXT);
  const env = I.environmentLayout(g, envLines);
  const height = env.windowHeight;
  const names = ['Character', 'Traits', 'Ledger'];
  const tabs = `<div class="uix-tabs uix-iface-tabs" data-uix="tabs" style="${px(g.tabs)};--uix-iface-tab-height:${C2.tabHeight}px"><div class="uix-tabs__list" role="tablist">`
    + names.map((name, i) => `<button type="button" class="uix-tab" role="tab" aria-selected="${i === 2}" data-report="Character window (wide tab): tab ${name}">${name}</button>`).join('')
    + '</div></div>';
  const v = I.characterViewport(g);
  const a = I.characterAreaInViewport(g);
  const extent = { w: WIDE_COLUMNS * WIDE_COLUMN_WIDTH, h: C2.vanillaTabContentTop + WIDE_ROWS * SCROLL_ROW_HEIGHT };
  const bars = Sc.scrollBars(I.characterScrollContentWidth(g, extent.w), I.characterScrollContentHeight(g, extent.h), v.w, v.h, true, 0);
  const ox = Math.min(WIDE_OFFSET.x, Sc.scrollMaxOffset(bars.extentWidth, v.w));
  const oy = Math.min(WIDE_OFFSET.y, Sc.scrollMaxOffset(bars.extentHeight, v.h));
  const cells = [];
  for (let r = 0; r < WIDE_ROWS; r++) {
    for (let c = 0; c < WIDE_COLUMNS; c++) {
      const cell = { x: a.x + c * WIDE_COLUMN_WIDTH - ox, y: a.y + C2.vanillaTabContentTop + r * SCROLL_ROW_HEIGHT - oy, w: WIDE_COLUMN_WIDTH, h: SCROLL_ROW_HEIGHT };
      cells.push(text(cell, c === 0 ? `Entry ${r + 1}` : `${(r + 1) * (c + 3)}`, { muted: c > 0, style: 'position:absolute' }));
    }
  }
  const edge = Sc.SCROLL_EDGE_INSET;
  const t = I.SCROLLBAR.thumbWidth;
  const vTrack = Sc.scrollVerticalTrack(v.h, bars.horizontal);
  const vLen = Sc.scrollThumbLength(v.h, bars.extentHeight, vTrack);
  const vThumb = { x: v.x + v.w - edge - t, y: v.y + edge + Sc.scrollThumbStart(oy, bars.extentHeight, v.h, vTrack, vLen), w: t, h: vLen };
  const hTrack = Sc.scrollHorizontalTrack(v.w, bars.vertical);
  const hLen = Sc.scrollThumbLength(v.w, bars.extentWidth, hTrack);
  const hThumb = { x: v.x + edge + Sc.scrollThumbStart(ox, bars.extentWidth, v.w, hTrack, hLen), y: v.y + v.h - edge - t, w: hLen, h: t };
  const content = `<div style="${px(v)};position:absolute;overflow:hidden">${cells.join('')}</div>`
    + (bars.vertical ? `<i class="uix-iface-scrollbar__thumb" data-uix-style="scrollbar.thumb" style="${px(vThumb)}"></i>` : '')
    + (bars.horizontal ? `<i class="uix-iface-scrollbar__thumb" data-uix-style="scrollbar.thumb" style="${px(hThumb)}"></i>` : '');
  const body = tabs + content + environmentStrip(theme, env, envLines);
  const win = windowHtml('character-wide', g.width, height, 'Tyron - Commoner', body);
  return item(`Fixed size: a wide tab scrolls both ways, shift + wheel sideways (${g.width} x ${height})`,
    `<div class="uix-iface-drawer-host" style="width:${g.width}px;height:${height}px">${win}</div>`);
}

/** Their gear / belt / backpack hover labels (their lang, en). */
const CO_GEAR_LABELS = ['head equipment', 'front equipment', 'back equipment', 'right shoulder equipment', 'left shoulder equipment', 'waist equipment'];
const CO_BELT_LABELS = ['belt left attachment', 'belt right attachment', 'belt back attachment', 'belt front attachment'];
const CO_BACKPACK_LABELS = ['backpack first attachment', 'backpack second attachment', 'backpack third attachment', 'backpack fourth attachment'];

/**
 * BetterUIX's native version of Overhaul lib legacy compat's Character tab (UixCombatOverhaulTabLayout, ReplaceCombatOverhaulCharacterTab):
 * one uniform grid in a panel (edge gap on every side, column gaps around the well, row gap before the belt / backpack row), the window's
 * content = the panel and the environment card on its edges. Every group shown here (CO_ALL_FLAGS, vanilla armour column included for the
 * sample). No Vanity view: unfinished in that mod (UixCombatOverhaulCompat).
 */
function combatOverhaulWindow(theme) {
  const C2 = I.CHARACTER_DIALOG;
  const { window: g, tab: t } = I.coWindowLayout(C2.tabStripHeight, true, I.CO_ALL_FLAGS);
  const envLines = I.environmentParse(ENV_SAMPLE_TEXT);
  const env = I.environmentLayout(g, envLines);
  const height = env.windowHeight;
  const { pitch } = I.SLOT_GRID_DIALOG;
  const names = ['Character', 'Traits'];
  const selected = 0;
  const tabs = `<div class="uix-tabs uix-iface-tabs" data-uix="tabs" style="${px(g.tabs)};--uix-iface-tab-height:${C2.tabHeight}px"><div class="uix-tabs__list" role="tablist">`
    + names.map((name, i) => `<button type="button" class="uix-tab" role="tab" aria-selected="${i === selected}" data-report="Combat Overhaul character tab: tab ${name}">${name}</button>`).join('')
    + '</div></div>';
  const hint = (label) => ` data-tooltip="${esc(label)}" aria-label="${esc(label)}"`;
  const column = (r, ids) => ids.map((id, i) => slot({ x: r.x, y: r.y + i * pitch }, GEAR[id] ?? null)).join('');
  let content = `<div class="uix-panel" data-uix-style="panel" style="${px(t.container)}"></div>`;
  content += slot(t.armorHead, GEAR[12]) + slot(t.armorBody, GEAR[13]) + slot(t.armorLegs, null)
    + t.misc.map((r) => slot(r, null)).join('')
    + column(t.leftSlots, [0, 1, 2, 11, 3, 4])
    + inset(t.well) + text({ ...t.well, y: t.well.y + t.well.h / 2 - 10 }, '(player model)', { muted: true, center: true })
    + column(t.rightSlots, [6, 7, 8, 10, 5, 9])
    + t.gear.map((r, i) => slot(r, null, { attrs: hint(CO_GEAR_LABELS[i]) })).join('')
    + t.belt.map((r, i) => slot(r, null, { attrs: hint(CO_BELT_LABELS[i]) })).join('')
    + t.backpack.map((r, i) => slot(r, null, { attrs: hint(CO_BACKPACK_LABELS[i]) })).join('');
  const body = tabs + content + environmentStrip(theme, env, envLines);
  const win = windowHtml('co-character', g.width, height, 'Tyron - Commoner', body);
  return item(`Combat Overhaul: native Character tab (${g.width} x ${height})`,
    `<div class="uix-iface-drawer-host" style="width:${g.width}px;height:${height}px">${win}</div>`);
}

/** Their Armor tab's texts (their lang, en). */
const CO_ARMOR_ZONES = ['Head:', 'Face:', 'Neck:', 'Torso:', 'Arms:', 'Hands:', 'Legs:', 'Feet:'];
const CO_ARMOR_MODES = ['Armor protection', 'Damage received', 'Hit chance', 'Average damage'];
/** Sample armour: [zone, column, gear entry] (column 0 Outer, 1 Middle, 2 Skin) and sample "Armor protection" stats per zone. */
const CO_ARMOR_SAMPLE = [[0, 0, GEAR[12]], [3, 0, GEAR[13]], [3, 2, GEAR[1]], [6, 2, GEAR[4]]];
const CO_ARMOR_STATS = [['62%', '58%', '41%'], ['0%', '0%', '0%'], ['0%', '0%', '0%'], ['74%', '70%', '52%'], ['12%', '12%', '8%'],
  ['0%', '0%', '0%'], ['12%', '12%', '8%'], ['0%', '0%', '0%']];
/** A slot their armour inventory reports unavailable (blocked by a worn piece): their #777777 tint (zone, column). */
const CO_ARMOR_BLOCKED = [3, 1];

/**
 * BetterUIX's native version of Overhaul lib legacy compat's Armor tab (UixCombatOverhaulArmorTabLayout, ReplaceCombatOverhaulArmorTab) in the
 * Combat Overhaul character window (the Character tab's size): a panel exactly as wide as the content (no sideways scrolling), the attack tier
 * slider and the mode button, the legends, one row per body zone (label, Outer / Middle / Skin slots, piercing / slashing / blunt). Taller than
 * the window: it scrolls vertically in the tab viewport (thumb in the shell padding); shown at the top.
 */
function combatOverhaulArmorWindow(theme) {
  const C2 = I.CHARACTER_DIALOG;
  const A = I.COMBAT_OVERHAUL_ARMOR;
  const { window: g } = I.coWindowLayout(C2.tabStripHeight, true, I.CO_ALL_FLAGS);
  const envLines = I.environmentParse(ENV_SAMPLE_TEXT);
  const env = I.environmentLayout(g, envLines);
  const height = env.windowHeight;
  const names = ['Character', 'Traits', 'Armor'];
  const tabs = `<div class="uix-tabs uix-iface-tabs" data-uix="tabs" style="${px(g.tabs)};--uix-iface-tab-height:${C2.tabHeight}px"><div class="uix-tabs__list" role="tablist">`
    + names.map((name, i) => `<button type="button" class="uix-tab" role="tab" aria-selected="${i === 2}" data-report="Combat Overhaul armor tab: tab ${name}">${name}</button>`).join('')
    + '</div></div>';
  // Measured like the C# (UixLabel.Measure at Sm, UixButton.MeasureWidth at Sm for the widest mode).
  const labelFont = fonts?.label ?? '14px sans-serif';
  const m = {
    tierLabelWidth: measure('Attack tier', labelFont),
    modeButtonWidth: Math.max(...CO_ARMOR_MODES.map((t) => buttonWidth(t, 'sm'))),
    labelColumnWidth: Math.max(...[...CO_ARMOR_ZONES, 'Body parts'].map((t) => measure(t, labelFont))),
  };
  const t = I.coArmorInViewport(g, m);
  const v = I.characterViewport(g);
  const at = (r) => ({ ...r, x: v.x + r.x, y: v.y + r.y });
  const legend = ['Piercing', 'Slashing', 'Blunt'];
  const cells = [];
  for (let zone = 0; zone < A.zones; zone++) {
    cells.push(text(at(t.zoneLabels[zone]), CO_ARMOR_ZONES[zone], { style: 'text-align:right' }));
    for (let c = 0; c < A.layers; c++) {
      const r = at(t.slots[zone * A.layers + c]);
      const sample = CO_ARMOR_SAMPLE.find(([z, col]) => z === zone && col === c);
      const id = I.coArmorSlotId(zone, c);
      cells.push(zone === CO_ARMOR_BLOCKED[0] && c === CO_ARMOR_BLOCKED[1]
        ? `<div class="uix-slot uix-slot--tinted" style="left:${r.x}px;top:${r.y}px;--slot-tint:#777777" title="Slot ${id}: unavailable (blocked by a worn piece)"><span class="uix-slot__tint" data-uix-style="slot.tinted"></span></div>`
        : slot(r, sample ? sample[2] : null, { attrs: ` data-slot-id="${id}"` }));
    }
    for (let c = 0; c < A.statColumns; c++) cells.push(text(at(t.stats[zone * A.statColumns + c]), CO_ARMOR_STATS[zone][c], { center: true }));
  }
  const header = text(at(t.tierLabel), 'Attack tier', { style: 'white-space:nowrap' })
    + `<div style="${px(at(t.tierSlider))};position:absolute">${slider({ label: 'Attack tier', min: A.minTier, max: A.maxTier, step: A.tierStep, value: A.defaultTier })}</div>`
    + `<div style="${px(at(t.modeButton))};position:absolute;display:flex" title="${esc(CO_ARMOR_MODES.join(' / '))}">${btn(CO_ARMOR_MODES[0], { variant: 'secondary', size: 'sm', attrs: 'data-report="Combat Overhaul armor tab: mode button (cycles the four modes)" style="width:100%"' })}</div>`;
  const legends = text(at(t.bodyPartsLegend), 'Body parts', { muted: true, center: true })
    + text(at(t.layersLegend), 'Layers', { muted: true, center: true })
    + legend.map((l, i) => text(at(t.damageLegends[i]), l, { muted: true, center: true })).join('');
  // Clipped to the viewport (scrolled to the top); the vertical thumb sits in the shell padding (ScrollbarOverhang).
  const total = I.coArmorScrollContentHeight(g, t);
  const edge = Sc.SCROLL_EDGE_INSET;
  const thumbW = I.SCROLLBAR.thumbWidth;
  const track = v.h - 2 * edge;
  const thumb = { x: v.x + v.w - edge - thumbW, y: v.y + edge, w: thumbW, h: Math.max(16, track * v.h / total) };
  const content = `<div style="${px({ x: 0, y: 0, w: g.width, h: v.y + v.h })};position:absolute;overflow:hidden;clip-path:inset(${v.y}px 0 0 ${v.x}px)">`
    + `<div class="uix-panel" data-uix-style="panel" style="${px(at(t.panel))}"></div>${header}${legends}${cells.join('')}</div>`
    + `<i class="uix-iface-scrollbar__thumb" data-uix-style="scrollbar.thumb" style="${px(thumb)}"></i>`;
  const body = tabs + content + environmentStrip(theme, env, envLines);
  const win = windowHtml('co-armor', g.width, height, 'Tyron - Commoner', body);
  return item(`Combat Overhaul: native Armor tab, ${t.panel.w} wide in a ${g.content.w} content, scrolls ${total - v.h}px (${g.width} x ${height})`,
    `<div class="uix-iface-drawer-host" style="width:${g.width}px;height:${height}px">${win}</div>`);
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
  // UixWaypointDialogs: the 100 design width is a minimum, grown to each measured label and fitted into the content row (UixRowFit.Row).
  const labels = edit ? ['Cancel', 'Delete', 'Save'] : ['Cancel', 'Save'];
  const row = rowPlace(labels.map(() => W.buttonWidth), labels.map((t) => buttonWidth(t)), 1, 1, P, buttonY, W.contentWidth, buttonHeight,
    I.GAP_ROLES.buttonRow);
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
    + `<div style="${at(row[0].x, buttonY, row[0].w)}">${btn('Cancel', { variant: 'outline', attrs: `data-report="${report('Cancel')}" style="width:100%"` })}</div>`
    + (edit ? `<div style="${at(row[1].x, buttonY, row[1].w)}">${btn('Delete', { variant: 'danger', attrs: `data-report="${report('Delete')}" style="width:100%"` })}</div>` : '')
    + `<div style="${at(row[row.length - 1].x, buttonY, row[row.length - 1].w)}">${btn('Save', { attrs: `data-report="${report('Save')}" style="width:100%"` })}</div>`;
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

/**
 * UixMapLayerSidebar: header + chevron, check rows, extras (divider, title, ore filter) while Prospecting is on.
 * Only the header and the layers that are off carry the map.sidebar.row marker: a layer that is on rests in the text colour, which the
 * style exporter would write as the class's rest colour (the game takes it from the theme, UixMapSidebarStyles.Blend).
 */
function renderSidebar(el, state) {
  const SB = I.MAP_SIDEBAR;
  const width = parseFloat(el.style.width);
  const rowsHeight = I.sidebarRowsHeight(state.layers.length, state.collapsed);
  const showExtras = !state.collapsed && state.layers.some((l) => l[2] && l[1]);
  const extras = Number(el.dataset.extrasHeight);
  const inner = width - 2 * SB.padding;
  const parts = [`<button type="button" class="uix-iface-sidebar__header" data-uix-style="map.sidebar.row" data-header style="left:${SB.padding / 2}px;top:${SB.padding}px;width:${width - SB.padding}px;height:${SB.headerHeight}px;padding:0 ${SB.padding / 2}px" aria-expanded="${!state.collapsed}"><span>Map layers</span>${icon(state.collapsed ? 'chevron-down' : 'chevron-up', { size: SB.chevronSize })}</button>`];
  if (!state.collapsed) {
    state.layers.forEach(([name, on], i) => parts.push(`<button type="button" class="uix-iface-sidebar__row"${on ? '' : ' data-uix-style="map.sidebar.row"'} role="checkbox" aria-checked="${on}" data-row="${i}" style="left:${SB.padding / 2}px;top:${I.sidebarRowTop(i)}px;width:${width - SB.padding}px;height:${SB.rowHeight}px;padding-left:${SB.padding / 2}px"><span class="uix-iface-sidebar__check" data-uix-style="${on ? 'checkbox.checked' : 'checkbox'}">${icon('check', { size: SB.checkSize - 2, stroke: 2 })}</span>${esc(name)}</button>`));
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
// RestyleTextButtons / RestyleSliders (TODO-0127): vanilla GuiElementTextButton (AddButton 140 x 40, AddSmallButton 110 x 30) in the
// button.secondary look, vanilla GuiElementSlider (height 20) drawn like the G13 slider. Same samples as the showcase.
const LEGACY_BUTTON = { gap: 12, width: 140, height: 40, smallWidth: 110, smallHeight: 30 };
const LEGACY_BUTTONS = [['AddButton', false, false, true], ['Small', true, false, true], ['Active', true, true, true], ['Disabled', true, false, false]];
const LEGACY_SLIDER = { width: 200, height: 20, gap: 24 };
const LEGACY_SLIDERS = [[40, null, true, 'plain'], [60, 80, true, 'alarm 80'], [30, null, false, 'disabled']];

/** The Transform Editor's first four tabs (vanilla lang keys transform-guiTransform ... transform-groundTransform; English). */
const DEV_TOOL_TAB_NAMES = ['Gui Transform', 'Third Person Hand', 'Third Person Offhand', 'Ground Transform'];
const DEV_TOOL_TABS_WIDTH = 220;

/**
 * The restyled dev tool editor tabs (UixDevToolTabs, RestyleDevToolDialogs): a rail panel (window card look, square on the window
 * side) right-aligned in the vanilla bounds, panelPadding around the items, 25 px rows with 5 px spacing; nav.item /
 * nav.item.selected items. The C# tab width is max(vanilla width, label + padding); here the column sizes to its widest label.
 */
function devToolTabs() {
  const T = I.DEV_TOOL_TABS;
  const height = DEV_TOOL_TAB_NAMES.length * (T.tabHeight + T.tabSpacing) + 2 * T.panelPadding;
  const tabs = DEV_TOOL_TAB_NAMES.map((name, i) => `<button type="button" class="uix-tab uix-tab--vertical uix-iface-devtool-tab" role="tab" aria-selected="${i === 0}" data-devtool-tab="${name}" data-uix-style="${i === 0 ? 'nav.item.selected' : 'nav.item'}" style="height:${T.tabHeight}px"><span>${name}</span></button>`).join('');
  return `<div class="uix-iface-legacy-host" style="width:${DEV_TOOL_TABS_WIDTH}px;height:${height}px"><div class="uix-iface-legacy-bg uix-iface-devtool-tabs" role="tablist" data-uix-style="card" style="right:0;top:0;padding:${T.panelPadding}px;gap:${T.tabSpacing}px">${tabs}</div></div>`;
}

// TODO-0208 form elements (RestyleDropDowns / RestyleToggleButtons / RestyleTextInputs): same samples and sizes as the showcase's
// InterfacesView.ComposeLegacyFormElements; the looks are the UixDropDown / UixToggleButton / UixNumberEditor ones (vDropDown, vToggle, numberEditor).
const LEGACY_FIELD = { width: 160, height: 30, toggleWidth: 90, textAreaHeight: 60 };
const LEGACY_DROP_OPTIONS = ['Granite', 'Andesite', 'Basalt', 'Peridotite'].map((n) => [n, n]);

/** The restyled vanilla dropdowns, toggle / icon buttons and text fields (tier B, TODO-0208). */
function legacyFormItems() {
  const F = LEGACY_FIELD;
  const gap = LEGACY_SWITCH_GAP;
  const host = (w, h, inner) => `<div class="uix-iface-legacy-host" style="width:${w}px;height:${h}px">${inner}</div>`;
  const field = (x, w, h) => ({ x, y: 0, w, h });
  const drops = host(2 * F.width + gap, F.height,
    vDropDown(field(0, F.width, F.height), LEGACY_DROP_OPTIONS, 'Andesite', { name: 'Vanilla dropdown' })
    + vDropDown(field(F.width + gap, F.width, F.height), LEGACY_DROP_OPTIONS, ['Granite'], { name: 'Vanilla multi-select dropdown', multi: true }));
  const tx = (i) => i * (F.toggleWidth + gap);
  const toggles = host(3 * F.toggleWidth + F.height + 3 * gap, F.height,
    vToggle(field(tx(0), F.toggleWidth, F.height), { label: 'Snap', name: 'Vanilla toggle button: Snap' })
    + vToggle(field(tx(1), F.toggleWidth, F.height), { label: 'Apply', toggleable: false, name: 'Vanilla toggle button: Apply (momentary)' })
    + vToggle(field(tx(2), F.height, F.height), { glyph: 'plus', toggleable: false, name: 'Vanilla icon button: plus' })
    + vToggle(field(tx(2) + F.height + gap, F.toggleWidth, F.height), { label: 'Locked', pressed: true, name: 'Locked (disabled)' })
      .replace('<button type="button"', '<button type="button" disabled'));
  const input = (x, attrs) => `<input class="uix-input" data-uix-style="input" style="${px(field(x, F.width, F.height))};position:absolute" ${attrs}>`;
  const fields = host(3 * F.width + 2 * gap, F.height,
    input(0, 'aria-label="Vanilla text input" placeholder="Waypoint name"')
    + numberEditor(field(F.width + gap, F.width, F.height), 42, 'Vanilla number input')
    + input(2 * (F.width + gap), 'aria-label="Vanilla text input (disabled)" value="Read only" disabled'));
  const areaWidth = 2 * F.width + gap;
  const area = host(areaWidth, F.textAreaHeight, `<textarea class="uix-input uix-textarea" data-uix-style="input" aria-label="Vanilla text area"`
    + ` style="${px(field(0, areaWidth, F.textAreaHeight))};position:absolute;min-height:0;resize:none">A vanilla text area: the field, focus ring and caret are themed.</textarea>`);
  return item('AddDropDown, AddMultiSelectDropDown', drops) + item('AddToggleButton, AddIconButton', toggles)
    + item('AddTextInput, AddNumberInput (+ disabled)', fields) + item('AddTextArea', area);
}

/** A restyled vanilla scrollbar (UixLegacyScrollbarLayout at hover 0 and 1; the CSS switches on :hover / dragging). */
function legacyScrollbar(r, compact, visible, total, name) {
  const inner = { x: 0, y: 0, w: r.w, h: r.h };
  const handle = I.vanillaHandleHeight(r.h, visible, total);
  const g0 = I.legacyScrollbarGeometry(inner, 0, handle, 0, compact);
  const g1 = I.legacyScrollbarGeometry(inner, 0, handle, 1, compact);
  return `<div class="uix-iface-legacy-sb" style="${px(r)};--x0:${g0.track.x}px;--w0:${g0.width}px;--x1:${g1.track.x}px;--w1:${g1.width}px" data-legacy-sb="${name}" data-handle-height="${handle}">
    <i class="uix-iface-legacy-sb__track" data-uix-style="scrollbar.track" style="height:${g0.track.h}px"></i><i class="uix-iface-legacy-sb__thumb" data-uix-style="scrollbar.thumb" style="height:${g0.thumb.h}px;top:0"></i></div>`;
}

function legacySwitch(on, enabled, name) {
  const g = I.legacySwitchGeometry(0, 0, VANILLA_SWITCH.size, VANILLA_SWITCH.padding);
  return `<div class="uix-iface-legacy-square" style="width:${VANILLA_SWITCH.size}px;height:${VANILLA_SWITCH.size}px">
    <button type="button" class="uix-iface-switch" role="switch" aria-checked="${on}" aria-label="Vanilla switch ${name}" data-legacy-switch="${name}"${enabled ? '' : ' disabled'} style="${px(g.track)};--_u:${g.unit}"></button></div>`;
}

/** The vanilla text buttons (normal, small, SetActive(true), disabled): vanilla's bounds, the button.secondary look. */
function legacyButtons() {
  const B = LEGACY_BUTTON;
  let x = 0;
  const html = LEGACY_BUTTONS.map(([label, small, active, enabled]) => {
    const w = small ? B.smallWidth : B.width;
    const h = small ? B.smallHeight : B.height;
    const r = { x, y: (B.height - h) / 2, w, h };
    x += w + B.gap;
    return btn(label, { variant: 'secondary', size: small ? 'sm' : 'md', disabled: !enabled, cls: active ? 'is-active' : '', attrs: `style="${px(r)}" data-report="Vanilla button ${label}"` });
  }).join('');
  return `<div class="uix-iface-legacy-host" style="width:${x - B.gap}px;height:${B.height}px">${html}</div>`;
}

/** The same buttons where BetterUIX knows what they do (BetterMods' dialogs in a world): one primary, the others outline. */
function knownButtons() {
  const B = LEGACY_BUTTON;
  const buttons = [['Cancel', 'outline', true], ['Open', 'primary', true], ['Accept', 'primary', false]];
  const html = buttons.map(([label, variant, enabled], i) => btn(label, { variant, size: 'sm', disabled: !enabled,
    attrs: `style="${px({ x: i * (B.smallWidth + B.gap), y: (B.height - B.smallHeight) / 2, w: B.smallWidth, h: B.smallHeight })}" data-report="Vanilla button ${label}"` })).join('');
  return `<div class="uix-iface-legacy-host" style="width:${buttons.length * (B.smallWidth + B.gap) - B.gap}px;height:${B.height}px">${html}</div>`;
}

/** The vanilla sliders (plain, alarm above 80, disabled): vanilla's 20 px bounds, the G13 slider look. */
function legacySliders() {
  const S = LEGACY_SLIDER;
  const html = LEGACY_SLIDERS.map(([value, alarm, enabled, name], i) => vSlider({ x: i * (S.width + S.gap), y: 0, w: S.width, h: S.height }, value, 0, 100,
    { name: `Vanilla slider ${name}`, unit: '%', disabled: !enabled, alarm })).join('');
  return `<div class="uix-iface-legacy-host" style="width:${LEGACY_SLIDERS.length * (S.width + S.gap) - S.gap}px;height:${S.height}px">${html}</div>`;
}

function legacyElements(theme) {
  const card = (cls, w, h) => `<div class="uix-iface-legacy-host" style="width:${w}px;height:${h}px"><div class="uix-iface-legacy-bg ${cls}" style="left:${SHADE_PADDING}px;top:${SHADE_PADDING}px;width:${w - 2 * SHADE_PADDING}px;height:${h - 2 * SHADE_PADDING}px"></div></div>`;
  const insetBox = (w, brightness) => `<div class="uix-iface-legacy-inset" style="width:${w}px;height:${LEGACY_HEIGHT}px;background:${I.legacyInsetFill(theme, brightness)}"></div>`;
  const withBar = (w, brightness, barWidth, compact, ratio, name) => `<div class="uix-iface-legacy-host" style="width:${w + LEGACY_BAR_GAP + barWidth}px;height:${LEGACY_HEIGHT}px">${insetBox(w, brightness)}${legacyScrollbar({ x: w + LEGACY_BAR_GAP, y: 0, w: barWidth, h: LEGACY_HEIGHT }, compact, LEGACY_HEIGHT, LEGACY_HEIGHT * ratio, name)}</div>`;
  const switches = `<div class="uix-iface-legacy-switches" style="gap:${LEGACY_SWITCH_GAP}px">${LEGACY_SWITCHES.map(([on, enabled, name]) => legacySwitch(on, enabled, name)).join('')}</div>`;
  const pitch = VANILLA_SLOT.size + VANILLA_SLOT.padding;
  const slots = LEGACY_SLOT_COLORS.map((hex, i) => `<div class="uix-iface-legacy-slot" style="left:${i * pitch}px;width:${VANILLA_SLOT.size}px;height:${VANILLA_SLOT.size}px;background:${I.vanillaSlotTint(theme, hex)}" title="${hex ?? 'plain slot'}"></div>`).join('');
  const grid = `<div class="uix-iface-legacy-host" style="width:${LEGACY_SLOT_COLORS.length * pitch - VANILLA_SLOT.padding}px;height:${VANILLA_SLOT.size}px">${slots}</div>`;
  return `<div class="uix-iface-row">${item('AddShadedDialogBG', card('uix-iface-legacy-bg--shaded', 200, LEGACY_HEIGHT))}${item('AddDialogBG (no shade)', card('', 200, LEGACY_HEIGHT))}${item('AddInset 0.85 + scrollbar', withBar(LEGACY_INSET_WIDTH, 0.85, VANILLA_SCROLLBAR_WIDTH, false, 3, 'vertical'))}${item('AddInset 0.5 + compact bar', withBar(LEGACY_INSET_WIDTH, 0.5, COMPACT_SCROLLBAR_WIDTH, true, 2, 'compact'))}${item('AddSwitch (4 states)', switches)}${item('AddButton / AddSmallButton (4 states)', legacyButtons())}${item("AddSmallButton in BetterMods' dialogs", knownButtons())}${item('AddSlider (plain, alarm, disabled)', legacySliders())}${legacyFormItems()}${item('AddItemSlotGrid, hex tints', grid)}${item('AddVerticalTabs (dev tool dialogs)', devToolTabs())}</div>`;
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
  // TODO-0469: an extra HUD bar (HydrateOrDiedrate's thirst) gets its own class, default = its own colour made opaque.
  ['Extra HUD bar (thirst, own class)', '#006680', 1120, 1500, 100, { rtl: true, styleClass: `${I.HUD_EXTRA_STATBAR_CLASS_PREFIX}hydrateordiedrate.thirststatsbar` }],
  ['UixStatbar (converted)', 'food', 600, 1500, 100, {}],
];
const HUD_REARM_MS = 4000;
const HUD_ERROR_TEXT = 'I cannot build or destroy here. It belongs to Tobias.';
const HUD_ERROR_LANE = { w: 600, h: 30 };
const MOUSE_SVG = (s) => `<svg viewBox="0 0 24 24" width="${s}" height="${s}" aria-hidden="true"><path d="M12 4.5h.5A4.5 4.5 0 0 1 17 9v2h-5z" fill="var(--uix-color-primary)"/><rect x="7" y="4.5" width="10" height="15" rx="5" fill="none" stroke="currentColor" stroke-width="1.6"/><path d="M7 11h10M12 4.5V11" stroke="currentColor" stroke-width="1.6"/></svg>`;

const fmtValue = (v) => (Number.isInteger(v) ? String(v) : v.toFixed(1));

function hudStatbar(theme, name, tone, value, max, interval, { prev = null, future = null, rtl = false, flash = false, pulse = false, size = HUD_BAR, at = null, styleClass = null } = {}) {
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
  return `<div class="uix-iface-hud-bar" style="${place}width:${size.w}px;height:${size.h}px;background:${p.track};border-color:${p.trackBorder}" title="${text}" data-hud-bar="${name}"${styleClass ? ` data-uix-style="${styleClass}"` : ''}${flash ? ' data-hud-flash' : ''}${pulse ? ' data-hud-pulse' : ''}>`
    + `<i class="uix-iface-hud-bar__ring" style="border-color:${p.ring};box-shadow:0 0 ${I.HUD_STATBAR_STYLE.flashGlowBlur}px ${p.glow}"></i>`
    + seg(g.ghost, p.ghost, `;opacity:${I.HUD_STATBAR_STYLE.ghostOpacity}`)
    + seg(g.fill, `linear-gradient(180deg, ${p.fillFrom}, ${p.fillTo})`)
    + seg(g.future, p.future)
    + ticks + '</div>';
}

/** Sample nutrition levels (fruit .. dairy) out of NUTRITION_MAX (same as the showcase). */
const NUTRITION_SAMPLE = [900, 420, 1250, 260, 0];
const NUTRITION_MAX = 1500;
const NUTRITION_LABELS = ['Fruit', 'Vegetables', 'Grain', 'Protein', 'Dairy'];

/** ShowNutritionBar: the satiety bar (right to left) with the stacked nutrition strip flush under it; hover for percentages. */
function hudNutrition(theme) {
  const bar = { x: 0, y: 0, w: HUD_BAR.w, h: HUD_BAR.h };
  const strip = I.nutritionStrip(bar, 1);
  const segments = I.nutritionSegments(strip, NUTRITION_SAMPLE, NUTRITION_MAX, true);
  const colors = I.nutritionColors(theme);
  const tip = NUTRITION_LABELS.map((l, i) => `${l}: ${Math.round(I.nutritionFraction(NUTRITION_SAMPLE[i], NUTRITION_MAX) * 100)}%`).join('\n');
  const segs = segments.map((r, i) => {
    const cat = I.NUTRITION_CATEGORIES[i];
    return r.w > 0 ? `<i class="uix-iface-nutrition-seg" data-uix-style="nutrition.${cat}" style="${px({ ...r, x: r.x - strip.x, y: 0 })};background:${colors[cat]}"></i>` : '';
  }).join('');
  return `<div class="uix-iface-hud-host" style="width:${bar.w}px;height:${strip.y + strip.h + I.NUTRITION_BAR.hoverExtra}px">`
    + hudStatbar(theme, 'Satiety', 'food', 1120, NUTRITION_MAX, 100, { rtl: true, at: { x: 0, y: 0 } })
    + `<div class="uix-iface-nutrition" data-uix-style="nutrition.track" title="${esc(tip)}" style="${px(strip)};background:${colors.track}">${segs}</div></div>`;
}

/** HydrateOrDiedrate deficit sample (TODO-0471; same as the showcase): 420 of NUTRITION_MAX, its flash flag toggling every 2.5 s. */
const HOD_DEFICIT_SAMPLE = 420;
const HOD_FLASH_TOGGLE_MS = 2500;

/**
 * RestyleHydrateOrDiedrateDeficitBar (TODO-0471): the HUD satiety bar with HydrateOrDiedrate loaded, split by I.satietySplit and drawn as ONE
 * bar (UixStatbarRenderer.DrawSplit): one track and border, no divider, the mod's nutrition-deficit strip filling the top third of the fill
 * area (its own class, default = its orange made opaque, pulsing ring around the bar while severe) and satiety the bottom two thirds (10 px
 * bar: 3 + 5 px of fill); the satiety ticks run through both parts. Hover the top part for the deficit, the rest for satiety
 * (I.satietySplitIsOnStrip). The nutrition bar (ShowNutritionBar) sits under it unchanged: it only reads the bar's outer bounds.
 */
function hudHodDeficit(theme) {
  const track = { x: 0, y: 0, w: HUD_BAR.w, h: HUD_BAR.h };
  const s = I.satietySplit(track, 1);
  const p = I.statbarPaint(theme, I.statbarColor(theme, 'food'));
  const d = I.statbarPaint(theme, I.hodDeficitDefaultColor());
  const b = I.HUD_STATBAR.borderWidth;
  const satiety = 1120;
  // Inner origin = (0, 0): the bar element's own border is the track border, children sit in its padding box.
  const local = (r, dx = 0, dy = 0) => ({ x: r.x - s.inner.x + dx, y: r.y - s.inner.y + dy, w: r.w, h: r.h });
  const gradientSeg = (r, q, part, attrs = '', dx = 0, dy = 0) => (r
    ? `<i class="uix-iface-hud-bar__seg uix-iface-hud-bar__seg--${part}"${attrs} style="${px(local(r, dx, dy))};background:linear-gradient(180deg, ${q.fillFrom}, ${q.fillTo})"></i>`
    : '');
  const top = I.statbarGeometryIn(s.track, s.strip, I.statbarFraction(HOD_DEFICIT_SAMPLE, 0, NUTRITION_MAX), null, null, true);
  const bottom = I.statbarGeometryIn(s.track, s.bar, I.statbarFraction(satiety, 0, NUTRITION_MAX), null, null, true);
  const ticks = I.statbarTickRects(s.inner, I.statbarTickCount(0, NUTRITION_MAX, 100))
    .map((r) => `<i style="${px(local(r))};background:${p.tick};pointer-events:none"></i>`).join('');
  // Hover areas as I.satietySplitIsOnStrip: the strip from the track's top edge (border included) to the split, satiety below it.
  const stripHover = { x: -b, y: -b, w: s.track.w, h: s.strip.h + b };
  const barHover = { x: -b, y: s.strip.h, w: s.track.w, h: s.track.h - b - s.strip.h };
  const stripTitle = `Nutrition deficit ${HOD_DEFICIT_SAMPLE} / ${NUTRITION_MAX}`;
  const barTitle = `${fmtValue(satiety)} / ${NUTRITION_MAX}`;
  // Nutrition bar under the bar, flush with its outer bottom edge (I.nutritionStrip of the unsplit bounds).
  const strip = I.nutritionStrip(track, 1);
  const colors = I.nutritionColors(theme);
  const tip = NUTRITION_LABELS.map((l, i) => `${l}: ${Math.round(I.nutritionFraction(NUTRITION_SAMPLE[i], NUTRITION_MAX) * 100)}%`).join('\n');
  const segs = I.nutritionSegments(strip, NUTRITION_SAMPLE, NUTRITION_MAX, true).map((r, i) => {
    const cat = I.NUTRITION_CATEGORIES[i];
    return r.w > 0 ? `<i class="uix-iface-nutrition-seg" data-uix-style="nutrition.${cat}" style="${px({ ...r, x: r.x - strip.x, y: 0 })};background:${colors[cat]}"></i>` : '';
  }).join('');
  return `<div class="uix-iface-hud-host" style="width:${track.w}px;height:${strip.y + strip.h + I.NUTRITION_BAR.hoverExtra}px">`
    + `<div class="uix-iface-hud-bar" style="left:0;top:0;width:${track.w}px;height:${track.h}px;background:${p.track};border-color:${p.trackBorder}" data-hud-bar="Satiety + nutrition deficit" data-hud-pulse>`
    + `<i class="uix-iface-hud-bar__ring" style="border-color:${d.ring};box-shadow:0 0 ${I.HUD_STATBAR_STYLE.flashGlowBlur}px ${d.glow}"></i>`
    // The strip's fill sits inside its hover area (origin -b, -b: offset back by the border) and carries the strip's class.
    + `<i class="uix-iface-hud-bar__hover" style="${px(stripHover)}" title="${stripTitle}">`
    + gradientSeg(top.fill, d, 'top', ` data-uix-style="${I.HOD_DEFICIT_CLASS}"`, b, b) + '</i>'
    + `<i class="uix-iface-hud-bar__hover" style="${px(barHover)}" title="${barTitle}">`
    + gradientSeg(bottom.fill, p, 'bottom', '', b, -s.strip.h) + '</i>'
    + ticks + '</div>'
    + `<div class="uix-iface-nutrition" data-uix-style="nutrition.track" title="${esc(tip)}" style="${px(strip)};background:${colors.track}">${segs}</div></div>`;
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
  const lineStart = x;
  let html = hasWell ? `<i class="uix-iface-hud-well" style="left:0;top:1px;width:${lineHeight}px;height:${lineHeight}px"></i>` : '';
  if (hasWell) x += lineHeight + spacing + 1;
  for (const key of keys) {
    const c = I.keyChip(x, 0, measure(key, font), lineHeight, textHeight, plusWidth, spacing, 10, lineStart);
    if (c.hasPlus) html += `<span class="uix-iface-hud-text" style="left:${c.plusX}px;top:${c.plusY}px;font:${font};color:${k.plus}">+</span>`;
    html += `<i class="uix-iface-hud-chip" style="${px(c.chip)};background:${k.chip};border-color:${k.chipBorder}"></i>`
      + `<span class="uix-iface-hud-text" style="left:${c.textX}px;top:${c.textY}px;font:${font}">${esc(key)}</span>`;
    x = c.advance;
  }
  // Right mouse button (vanilla DrawMouseButton: "+" once something was drawn, icon lineHeight square, advance + spacing + 1).
  if (I.hasSeparator(x, lineStart)) {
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

/** RestyleItemTooltips: the item tooltip card (itemtooltip.card: card.raised look, radius md, elevation 3, fill opaque by default). */
function hudTooltip(theme) {
  const well = I.itemTooltipWell(10, 10);
  const fill = I.itemTooltipCardFill(theme);
  const lines = ['Durability: 187 / 250', 'Tool Tier: 2', 'Mining Speed: Stone 3.2x, Ore 3.2x', 'Attack power: 1.6 damage', '', '<span style="color:var(--uix-color-text-muted)">Breaks rock with ease</span>'];
  const descX = 10 + 64 + 50;
  return `<div class="uix-iface-hud-tip" data-uix-style="${I.ITEM_TOOLTIP_CARD_CLASS}" style="width:380px;height:${well.y + well.h + 10}px;background:linear-gradient(180deg, ${fill.from}, ${fill.to}) border-box">`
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
  const font = `${v['--uix-weight-heading']} ${v['--uix-text-xl']} ${v['--uix-font-heading']}`; // TY-01: heading face
  const w = I.INGAME_DISCOVERY.textBoxWidth;
  const rules = I.discoveryRules(w / 2, 15, measure(title, font));
  const rule = (r) => `<i style="${px(r)};background:${I.discoveryRuleColor(theme)}"></i>`;
  return `<div class="uix-iface-hud-lane" style="width:${w}px;height:56px">${rule(rules.left)}${rule(rules.right)}`
    + `<p class="uix-iface-hud-discovery__text" style="top:0;color:${I.discoveryTextColor(theme)}">${esc(title)}<span class="uix-iface-hud-discovery__hint" style="color:var(--uix-color-text)">Hit J to open your Journal</span></p></div>`;
}

/** HudBosshealthBars geometry (vanilla): name box 200 x 20 at (0, 0), bar (0, 18, width x 14), line interval 1. Same sample as the showcase. */
const HUD_BOSS = { labelWidth: 200, labelHeight: 20, barTop: 18, barHeight: 14, name: 'Erel', value: 186, max: 300 };

/** RestyleBossBarLabel: the boss name (bossbar.label: theme text, medium face, Sm size, shadow outline under the fill) above a boss stat bar. */
function hudBossBar(theme) {
  const B = HUD_BOSS;
  const p = I.bossBarLabelPaint(theme);
  const stroke = p.strokeWidth > 0 ? `;-webkit-text-stroke:${p.strokeWidth}px ${p.stroke}` : '';
  const label = `<span class="uix-iface-hud-boss__name" data-uix-style="${I.BOSS_BAR_LABEL_CLASS}" style="left:0;top:0;width:${B.labelWidth}px;height:${B.labelHeight}px;color:${p.text}${stroke}">${esc(B.name)}</span>`;
  return `<div class="uix-iface-hud-lane" style="width:${HUD_BAR.w}px;height:${B.barTop + B.barHeight}px">${label}`
    + hudStatbar(theme, 'Boss bar', 'health', B.value, B.max, 1, { size: { w: HUD_BAR.w, h: B.barHeight }, at: { x: 0, y: B.barTop } })
    + '</div>';
}

/** Title card demo frame (unscaled px, 16:9; smaller than a real viewport, so the block sits a little tighter than in game). */
const HUD_TITLE_CARD = { w: 720, h: 405, title: 'The Resonance Archives', subtitle: 'a library of lost voices' };

/** Alegreya Sans line box of a single-line Cairo text texture: font extents ~1.47 x the size (UixFonts.Create comment). */
const titleCardLineHeight = (size) => Math.ceil(size * 1.47);

/**
 * CinematicTitleCards (FEAT-0078): the showcase sample card (title + subtitle; the welcome card is title-only, "Survive and then
 * Prosper, <name>", and the chat keeps the welcome line) over a bright mock scene. Scrim (titlecard.scrim, two gradient halves), title
 * (titlecard.title, heading face at 2xl x titleSizeFactor, drop shadow), rule (titlecard.rule, fading to both ends), subtitle
 * (titlecard.subtitle, medium face at lg). Positions from I.titleCardGeometry; the timeline (fade in + rise, hold, fade out, gap) runs in
 * the HUD loop (data-title-card); click to replay. Motion off snaps the fades and drops the rise, the hold stays.
 */
function hudTitleCard(theme) {
  const v = themeToCssVars(theme);
  const T = HUD_TITLE_CARD;
  const p = I.titleCardPaint(theme);
  const titleFont = `${v['--uix-weight-heading']} ${p.titleSize}px ${v['--uix-font-heading']}`;
  const subtitleSize = Number.parseFloat(v['--uix-text-lg']) || 20;
  const titleWidth = Math.ceil(measure(T.title, titleFont));
  const titleHeight = titleCardLineHeight(p.titleSize);
  const subtitleHeight = titleCardLineHeight(subtitleSize);
  const g = I.titleCardGeometry(T.w, T.h, titleWidth, titleHeight, subtitleHeight, 1, 0);
  const S = I.TITLE_CARD_CLASSES[4]; // titlecard.scrim
  const shadow = `0 ${p.shadowOffset}px 0 ${p.shadow}`;
  const clear = 'transparent';
  return `<div class="uix-iface-hud-lane uix-iface-hud-titlecard" data-title-card style="width:${T.w}px;height:${T.h}px">`
    + `<i class="uix-iface-hud-titlecard__scene"></i>`
    + `<div class="uix-iface-hud-titlecard__card">`
    + `<i data-uix-style="${S}" style="${px(g.scrimTop)};background:linear-gradient(180deg, ${clear}, ${p.scrim})"></i>`
    + `<i data-uix-style="${S}" style="${px(g.scrimBottom)};background:linear-gradient(180deg, ${p.scrim}, ${clear})"></i>`
    + `<div class="uix-iface-hud-titlecard__rise">`
    + `<p class="uix-iface-hud-titlecard__title" data-uix-style="${I.TITLE_CARD_CLASSES[0]}" style="left:0;right:0;top:${g.titleTop}px;line-height:${titleHeight}px;font-size:${p.titleSize}px;color:${p.title};text-shadow:${shadow}">${esc(T.title)}</p>`
    + `<i data-uix-style="${I.TITLE_CARD_CLASSES[3]}" style="${px(g.ruleLeft)};background:linear-gradient(90deg, ${clear}, ${p.rule})"></i>`
    + `<i data-uix-style="${I.TITLE_CARD_CLASSES[3]}" style="${px(g.ruleRight)};background:linear-gradient(90deg, ${p.rule}, ${clear})"></i>`
    + `<p class="uix-iface-hud-titlecard__subtitle" data-uix-style="${I.TITLE_CARD_CLASSES[2]}" style="left:0;right:0;top:${g.subtitleTop}px;line-height:${subtitleHeight}px;color:${p.subtitle};text-shadow:${shadow}">${esc(T.subtitle)}</p>`
    + '</div></div></div>';
}

/** Cinematic overlay demo frame (unscaled px, 16:9 like the title card demo). */
const HUD_CINEMATIC = { w: 720, h: 405 };

/**
 * CinematicFadeTransitions / CinematicLetterbox (FEAT-0077): the showcase "Trigger fade" + "Trigger letterbox" pair over a bright mock
 * scene. Fade layer (cinematic.fade, full frame, alpha from the fade timeline) and two letterbox bars (cinematic.letterbox, each
 * LETTERBOX_LAYOUT.heightFraction of the FRAME height x the eased amount, so they do not scale with the GUI). The timeline
 * (I.cinematicDemoTimeline: fade to black, hold, fade back; bars in for the showcase moment, then out) runs in the HUD loop
 * (data-cinematic); click to replay. Motion off snaps the fade and the bars, the hold and the moment stay. In game title cards draw
 * above the bars and the bars above the fade; on the death screen the fade lies under the dialog and the bars stop short of its card.
 */
function hudCinematic(theme) {
  const H = HUD_CINEMATIC;
  const p = I.cinematicPaint(theme);
  const [fadeClass, barClass] = I.CINEMATIC_CLASSES;
  return `<div class="uix-iface-hud-lane uix-iface-hud-cinematic" data-cinematic style="width:${H.w}px;height:${H.h}px">`
    + `<i class="uix-iface-hud-cinematic__scene"></i>`
    + `<i class="uix-iface-hud-cinematic__fade" data-uix-style="${fadeClass}" style="opacity:0;background:${p.fade}"></i>`
    + `<i class="uix-iface-hud-cinematic__bar is-top" data-uix-style="${barClass}" style="height:0;background:${p.letterbox}"></i>`
    + `<i class="uix-iface-hud-cinematic__bar is-bottom" data-uix-style="${barClass}" style="height:0;background:${p.letterbox}"></i>`
    + '</div>';
}


function hudElements(theme) {
  const bars = HUD_BARS.map(([caption, tone, value, max, interval, opts]) => item(caption, hudStatbar(theme, caption, tone, value, max, interval, opts))).join('');
  const panel = (w, h, kind) => `<div class="uix-iface-hud-host" style="width:${w}px;height:${h}px"><div class="uix-iface-hud-panel" style="left:0;top:0;width:${w}px;height:${h}px;background:${I.hudPanelFill(theme, kind)};border-color:${I.hudPanelBorder(theme)}"></div></div>`;
  return `<div class="uix-iface-row">${bars}`
    + item('Nutrition bar (ShowNutritionBar; hover)', hudNutrition(theme))
    + item(`HydrateOrDiedrate deficit strip (RestyleHydrateOrDiedrateDeficitBar, class ${I.HOD_DEFICIT_CLASS}; one bar with satiety, nutrition bar under it; hover)`, hudHodDeficit(theme))
    + item('Boss bar label (RestyleBossBarLabel)', hudBossBar(theme))
    + item('AddGameOverlay (coordinates)', panel(200, 58, 'default'))
    + item('AddGameOverlay light (chat, tutorial)', panel(220, 90, 'light'))
    + item('HotkeyComponent.DrawHotkey', hudChips(theme, ['Ctrl', 'Shift', 'E']))
    + item('drawHelp: Shift + right mouse', hudHelpLine(theme, ['Shift'], 'Refuel', false))
    + item('drawHelp: item well + right mouse', hudHelpLine(theme, [], 'Ignite', true))
    + item('GuiElementItemstackInfo (item tooltip, itemtooltip.card)', hudTooltip(theme))
    + item('In-game error (ReplaceIngameError; click to replay)', hudErrorLane(theme))
    + item('Discovery banner (ReplaceIngameDiscovery)', hudDiscovery(theme))
    + item('Title card (CinematicTitleCards; click to replay)', hudTitleCard(theme))
    + item('Fade through black + letterbox (CinematicFadeTransitions / CinematicLetterbox; click to replay)', hudCinematic(theme))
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

/** Native mod pages (UixModSettingsTabs): the "Mods" heading (nav.heading), BetterMods' tabs, the hand-off page; enough to overflow (nav.scroll arrows). */
const SETTINGS_MOD_PAGES = [...SETTINGS_PAGES, ['Developer', 'settings'], { heading: 'Mods' }, ['BetterMods', 'settings'], ['BetterUIX', 'settings'],
  ['Carry On', 'settings'], ['Primitive Survival', 'settings'], ['Whatevermod', 'settings'], ['Mod settings', 'layers']];
const SETTINGS_MOD = [
  { label: 'File', desc: 'This mod has more than one config file.', kind: 'select', options: ['whatevermod.json', 'whatevermod-client.json'], value: 'whatevermod.json' },
  { note: '(?) BetterMods guessed which mod these settings belong to. Matched by the file name.' },
  { header: 'General' },
  { label: 'Enabled •', desc: 'Turns the mod on or off.', kind: 'switch', on: false, reset: 'true' },
  { label: 'Spawn chance', desc: 'Chance per chunk.', kind: 'slider', min: 0, max: 1, step: 0.05, value: 0.35, format: '{v}', reset: '0.25' },
  { label: 'Max per chunk', kind: 'number', value: 4 },
  { label: 'Greeting', desc: 'Shown when you join.', kind: 'text', value: 'Hello there' },
  { header: 'Lists' },
  { label: 'Blocked items •', desc: 'Invalid JSON: expected "," at line 2.', error: true, kind: 'multiline', reset: '[]', value: '[\n  "game:stick"\n  "game:flint"\n]' },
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

/** Height of a full-width note row (UixSettingKind.Info): sm text wrapped at the rows' width. */
function settingsNoteHeight(row, width, f) {
  return Math.max(1, Math.ceil(measure(row.note, f.settingsDesc) / Math.max(1, width))) * f.settingsDescLine;
}

function settingsControlSize(row) {
  const S = I.SETTINGS_WINDOW;
  if (row.kind === 'switch') return [I.FORM_SWITCH.switchWidth, I.FORM_SWITCH.switchHeight];
  const full = S.controlWidth - (row.reset ? S.resetSlot : 0);
  if (row.kind === 'slider') return [full, 20];
  if (row.kind === 'multiline') return [0, settingsMultiLineHeight(row)];
  return [S.fieldWidth, 36];
}

/** A multi-line field's height (UixSettingsPanel.MultiLineHeight): its text's lines at the base line height (20) + the text area insets (2 x 8). */
function settingsMultiLineHeight(row) {
  return I.settingsMultiLineFieldHeight(I.settingsMultiLineLines(row.value), 20, 16);
}

/** The reset button left of the control column (ghost Sm icon button, UixSettingRow.OnReset); stacked rows: at the end of the label line. */
function settingsReset(row, geo) {
  if (!row.reset) return '';
  const S = I.SETTINGS_WINDOW;
  const r = row.kind === 'multiline'
    ? { x: geo.row.w - S.resetSize, y: geo.text.y, w: S.resetSize, h: S.resetSize }
    : { x: geo.row.w - S.controlWidth, y: geo.control.y + Math.floor((geo.control.h - S.resetSize) / 2), w: S.resetSize, h: S.resetSize };
  return `<button type="button" class="uix-btn uix-btn--ghost uix-btn--sm uix-iface-settings-reset" style="${px(r)}" data-uix-style="button.ghost" aria-label="Reset to the default (${esc(row.reset)})" title="Reset to the default (${esc(row.reset)})" data-report="Settings: reset ${esc(row.label)}">${icon('refresh')}</button>`;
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
  if (row.kind === 'number' || row.kind === 'text') {
    const type = row.kind === 'number' ? 'number' : 'text';
    return `<div class="uix-iface-settings-control" style="${style}"><input type="${type}" class="uix-input uix-iface-settings-field" data-uix-style="input" aria-label="${esc(row.label)}" value="${esc(row.value)}" data-settings-edit></div>`;
  }
  if (row.kind === 'multiline') {
    return `<div class="uix-iface-settings-control" style="${style}"><textarea class="uix-input uix-iface-settings-field uix-iface-settings-textarea" data-uix-style="${row.error ? 'input.invalid' : 'input'}" aria-label="${esc(row.label)}"${row.error ? ' aria-invalid="true"' : ''} data-settings-edit>${esc(row.value)}</textarea></div>`;
  }
  const state = row.conflict ? ' data-state="conflict"' : '';
  return `<button type="button" class="uix-iface-hotkey uix-iface-settings-control" style="${style}" data-hotkey="${esc(row.label)}" data-keys="${esc(row.keys)}"${state}>${hotkeyCaps(row.keys)}</button>`;
}

/**
 * The settings window at UixSettingsWindowLayout geometry; rows laid out by the settingsRowLayout port and scrolled natively. opts.pages: the nav
 * entries ([name, icon] or { heading }); opts.overflow: the nav.scroll arrows (UixNavOverflow); opts.bar: the Save / Revert bar
 * ({ status, kind: info|ok|warning|error, applies, dirty }).
 */
function settingsWindow(page, rows, banner, opts = {}) {
  const pages = opts.pages ?? SETTINGS_PAGES;
  // C#: the page list column's design width is a minimum, grown to the titles measured at the drawn font (UixSettingsPanel.NavPreferredWidth).
  const g = I.settingsWindowLayout(SETTINGS_SCREEN.w, SETTINGS_SCREEN.h, settingsNavPreferred(pages, opts.overflow));
  const f = fonts;
  const bannerHeight = banner ? 70 : 0;
  const split = I.settingsViewportWithBar(g.content, bannerHeight, opts.bar ? I.SETTINGS_WINDOW.actionBarHeight : 0);
  const viewport = split.viewport;
  const rowsWidth = viewport.w - 12; // UixScrollView.Gutter
  const textWidth = I.settingsTextWidth(rowsWidth);
  const items = rows.map((r) => {
    if (r.header) return { header: true };
    if (r.note) return { text: settingsNoteHeight(r, rowsWidth, f), control: 0, full: true };
    if (r.kind === 'multiline') {
      const reserve = r.reset ? I.SETTINGS_WINDOW.resetSlot : 0;
      return { text: settingsTextHeight(r, rowsWidth - reserve, f), control: settingsMultiLineHeight(r), stacked: true, reserve };
    }
    const [cw, ch] = settingsControlSize(r);
    return { text: settingsTextHeight(r, textWidth, f), control: ch, controlWidth: cw };
  });
  const layout = I.settingsRowLayout(items, rowsWidth);
  const body = layout.items.map((geo, i) => {
    const r = rows[i];
    if (r.header) return `<p class="uix-iface-settings-header" style="${px(geo.text)}">${esc(r.header)}</p>`;
    if (r.note) return `<p class="uix-iface-settings-desc" style="${px({ ...geo.text, w: rowsWidth })}">${esc(r.note)}</p>`;
    const desc = r.conflict ?? r.desc;
    const danger = r.conflict || r.error;
    return `<div class="uix-iface-settings-text${r.disabled ? ' is-disabled' : ''}" style="${px(geo.text)}"><span class="uix-iface-settings-label">${esc(r.label)}</span>${desc ? `<span class="uix-iface-settings-desc${danger ? ' is-conflict' : ''}">${esc(desc)}</span>` : ''}</div>`
      + settingsReset(r, geo) + settingsControl(r, geo.control);
  }).join('');
  const tabs = pages.map((p, i) => (p.heading
    ? `<div class="uix-tab uix-tab--vertical uix-tab--heading" role="presentation" data-uix-style="nav.heading"><span>${esc(p.heading)}</span></div>`
    : `<button type="button" class="uix-tab uix-tab--vertical" role="tab" aria-selected="${i === page}" data-report="Settings: page ${p[0]}">${icon(p[1])}<span>${p[0]}</span></button>`)).join('');
  let nav;
  if (opts.overflow) {
    const O = I.NAV_OVERFLOW;
    const up = { ...g.nav, h: O.arrowHeight };
    const down = { ...g.nav, y: g.nav.y + g.nav.h - O.arrowHeight, h: O.arrowHeight };
    const list = { ...g.nav, y: up.y + up.h + O.arrowGap, h: g.nav.h - 2 * (O.arrowHeight + O.arrowGap) };
    const arrow = (r, dir) => `<button type="button" class="uix-iface-settings-navarrow" style="${px(r)}" data-uix-style="nav.scroll" data-nav-step="${dir}" aria-label="${dir < 0 ? 'Previous' : 'Next'} page"${dir < 0 ? ' disabled' : ''}>${icon(dir < 0 ? 'chevron-up' : 'chevron-down')}</button>`;
    nav = arrow(up, -1)
      + `<div class="uix-tabs uix-tabs--vertical uix-iface-settings-nav is-overflow" style="${px(list)}" data-nav-list><div class="uix-tabs__list" role="tablist">${tabs}</div></div>`
      + arrow(down, 1);
  } else {
    nav = `<div class="uix-tabs uix-tabs--vertical uix-iface-settings-nav" style="${px(g.nav)}"><div class="uix-tabs__list" role="tablist">${tabs}</div></div>`;
  }
  let barHtml = '';
  if (opts.bar && split.bar) {
    const b = opts.bar;
    const line = [b.status, b.applies].filter(Boolean).join(' · ');
    barHtml = `<div class="uix-iface-settings-bar" style="${px(split.bar)}" data-uix-style="settings.actionbar" data-settings-bar>`
      + `<span class="uix-iface-settings-status" data-kind="${b.kind ?? 'info'}" data-uix-style="settings.status.${b.kind ?? 'info'}" data-settings-status>${esc(line)}</span>`
      + btn('Revert', { variant: 'outline', attrs: `data-settings-revert data-report="Settings: Revert"${b.dirty ? '' : ' disabled'}` })
      + btn('Save', { variant: 'primary', attrs: `data-settings-save data-report="Settings: Save"${b.dirty ? '' : ' disabled'}` })
      + '</div>';
  }
  const alert = banner
    ? `<div class="uix-alert uix-iface-settings-banner" data-tone="warning" role="status" style="${px({ ...g.content, h: bannerHeight })}">${icon('alert-triangle')}<p class="uix-alert__title">${esc(banner[0])}</p><p class="uix-alert__body">${esc(banner[1])}</p></div>`
    : '';
  const winBody = `<div class="uix-iface-settings-search" style="${px(g.search)}">${search({ label: 'Search settings', placeholder: 'Search...' })}</div>`
    + nav
    + `<div style="${px(g.back)}">${btn('Back', { variant: 'outline', cls: 'uix-iface-settings-back', attrs: 'data-report="Settings: Back"' })}</div>`
    + alert
    + `<div class="uix-iface-settings-rows" style="${px(viewport)}"><div style="position:relative;height:${layout.height}px">${body}</div></div>`
    + barHtml;
  return windowHtml(`settings-${page}`, g.width, g.height, 'Settings', winBody);
}

/**
 * The mod page demo: nav.scroll arrows scroll the list one entry per click (UixNavOverflow.Step port) and disable at the ends (the wheel
 * still scrolls); a typed edit enables Save / Revert; Save / Revert reset the bar.
 */
function wireSettingsMods(root, report) {
  root.querySelectorAll('[data-nav-list]').forEach((list) => {
    const win = list.parentElement;
    const arrows = [...win.querySelectorAll('[data-nav-step]')];
    const tabs = [...list.querySelectorAll('.uix-tab')];
    const pitch = () => (tabs.length > 1 ? tabs[1].offsetTop - tabs[0].offsetTop : 36);
    const sync = () => arrows.forEach((a) => {
      const max = list.scrollHeight - list.clientHeight;
      a.disabled = Number(a.dataset.navStep) < 0 ? list.scrollTop <= I.NAV_OVERFLOW.endTolerance : list.scrollTop >= max - I.NAV_OVERFLOW.endTolerance;
    });
    arrows.forEach((a) => a.addEventListener('click', () => {
      const p = pitch();
      list.scrollTo({ top: I.navOverflowStep(list.scrollTop, Number(a.dataset.navStep), p, 0, list.clientHeight, list.scrollHeight), behavior: 'smooth' });
      report(`Settings: nav ${Number(a.dataset.navStep) < 0 ? 'up' : 'down'}`);
    }));
    list.addEventListener('scroll', sync);
    sync();
  });
  root.querySelectorAll('[data-settings-bar]').forEach((bar) => {
    const win = bar.parentElement;
    const save = bar.querySelector('[data-settings-save]');
    const revert = bar.querySelector('[data-settings-revert]');
    const status = bar.querySelector('[data-settings-status]');
    const set = (dirty, text, kind) => {
      save.disabled = !dirty;
      revert.disabled = !dirty;
      if (text) {
        status.textContent = text;
        status.dataset.kind = kind;
        status.dataset.uixStyle = `settings.status.${kind}`;
      }
    };
    win.querySelectorAll('[data-settings-edit]').forEach((el) => el.addEventListener('input', () => set(true, 'Unsaved changes · Applies on the next world load', 'info')));
    save.addEventListener('click', () => set(false, 'Saved. · Applies on the next world load', 'ok'));
    revert.addEventListener('click', () => set(false, 'Applies on the next world load', 'info'));
  });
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
  const g = I.textInputDialogLayout(maxW, maxH, insets, theme.spacing.base * 9, ink ? tdLine(theme, 'sm') : 0, buttonWidth('Cancel'), buttonWidth('Save'));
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
  const g = I.signPostLayout(labelW, h, h, buttonWidth('Cancel'), buttonWidth('Save'));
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
  const g = I.readonlyBookLayout(lineH, BOOK_LINES, true, true, theme.spacing.base * 9, buttonWidth('Close'), buttonWidth('Transcribe'));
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
  const g = I.editableBookLayout(lineH, BOOK_LINES, insets, h, h, buttonWidth('Cancel'), buttonWidth('Sign'), buttonWidth('Save & Close'));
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
  const r = I.journalReaderLayout(theme.spacing.base * 9, l.width, buttonWidth('Previous Page'), buttonWidth('Next Page'));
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
  const g = I.confirmLayout(lines * tdLine(theme, 'base'), theme.spacing.base * 9, buttonWidth('Cancel'), buttonWidth('Confirm'));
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
/** Item category filter options (creative inventory tab names, sorted by name; "All categories" first). */
const HANDBOOK_CATEGORIES = ['All categories', 'Blocks', 'Clothing', 'Decorative', 'Flora', 'Items', 'Tools'];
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
  const g = I.handbookLayout(theme.spacing.base * 9, HANDBOOK_LIST_HEIGHT, ...handbookButtonWidths());
  const line = tdLine(theme, 'sm');
  const rows = HANDBOOK_RESULTS.map(([name, ic], n) => `<div class="uix-flatlist__row" style="top:${I.flatListRowY(n) - I.FLAT_LIST.yPad}px;height:${I.FLAT_LIST.cellHeight}px" data-report="Handbook: open ${esc(name)}"><span class="uix-flatlist__icon">${icon(ic, { size: 22, stroke: 1.6 })}</span><span>${esc(name)}</span></div>`).join('');
  const total = HANDBOOK_RESULTS.length * (I.FLAT_LIST.cellHeight + I.FLAT_LIST.cellSpacing) + I.FLAT_LIST.cellSpacing;
  const body = handbookFrame(theme, g, 'overview')
    + `<div style="${px(g.search)}">${search({ label: 'Search', placeholder: 'Search...', value: 'copper' })}</div>`
    + `<div style="${px(g.categoryFilter)}">${select({ label: 'Item category', options: HANDBOOK_CATEGORIES, value: 'all-categories' })}</div>`
    + text({ ...g.resultCount, y: g.resultCount.y + Math.floor((g.resultCount.h - line) / 2) }, `${HANDBOOK_RESULTS.length} results`, { muted: true })
    + inset(g.listWell)
    + `<div class="uix-flatlist" role="listbox" aria-label="Handbook pages" style="${px(g.list)}">${rows}</div>`
    + staticScrollbar(g.listScrollbar, g.list.h / Math.max(g.list.h, total))
    + tdButton(g.back, 'Back', 'outline', 'Handbook: Back') + tdButton(g.closeHandbook, 'Close Handbook', 'secondary', 'Handbook: Close Handbook');
  return item(`Overview (list ${I.HANDBOOK.listWidth} x listHeight, ${I.FLAT_LIST.cellHeight} px rows)`, windowHtml('handbook-overview', g.width, g.height, 'Survival Handbook', body));
}

function handbookDetail(theme) {
  const g = I.handbookLayout(theme.spacing.base * 9, HANDBOOK_LIST_HEIGHT, ...handbookButtonWidths());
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

/** EvenBetterHandbook skin (API v2): sample result tiers (SearchGroups; labels from EvenBetterHandbook) and search scopes (GetSearchScopes). */
const EBH_GROUPS = [
  ['Tutorials', [['Smelting copper', 'star']]],
  ['Title', [['Copper ingot', 'coin'], ['Copper pickaxe', 'pickaxe']]],
  ['Components', [['Tin bronze ingot', 'coin'], ['Copper chain helmet', 'shield']]],
  ['Text', [['Crafting Mechanic: Smelting', 'bookmark']]],
];
const EBH_SCOPES = ['Everything', 'Title', 'Components', 'Body'];
/** A sample build status line (GetStatus().Line while EvenBetterHandbook indexes; in game it updates in place). */
const EBH_STATUS = 'Indexing pages… 3830 / 16689';

/**
 * EvenBetterHandbook overview (EbhHandbookDialog with API v2): the converted handbook's frame and item category dropdown, the search
 * options icon INSIDE the search field (its trailing action: input.action, sliders icon, scope menu = popover / menu.item radio items;
 * UixHandbookLayout.SearchOptionsIcon), the build status as a muted line in the title bar (label.muted, right-aligned, ellipsized), and
 * grouped results: a flatlist.group header row (not clickable, not counted) before each tier when two or more have pages.
 */
function handbookEbhOverview(theme) {
  const g = I.handbookLayout(theme.spacing.base * 9, HANDBOOK_LIST_HEIGHT, ...handbookButtonWidths());
  const line = tdLine(theme, 'sm');
  let n = 0;
  let results = 0;
  const rowStyle = (i) => `top:${I.flatListRowY(i) - I.FLAT_LIST.yPad}px;height:${I.FLAT_LIST.cellHeight}px`;
  const G = I.FLAT_LIST_GROUP;
  const groupStyle = (i) => `top:${I.flatListRowY(i) - I.FLAT_LIST.yPad}px;height:${I.FLAT_LIST.cellHeight - G.dividerBottomInset}px;`
    + `left:${G.dividerInsetX}px;right:${G.dividerInsetX}px;padding:0 0 ${G.labelGap}px ${G.labelInsetX - G.dividerInsetX}px`;
  const rows = EBH_GROUPS.map(([label, pages]) => {
    const header = `<div class="uix-flatlist__group" data-uix-style="${I.FLAT_LIST_GROUP_CLASS}" role="presentation" style="${groupStyle(n++)}"><span>${esc(label)}</span></div>`;
    return header + pages.map(([name, ic]) => {
      results++;
      return `<div class="uix-flatlist__row" style="${rowStyle(n++)}" data-report="EvenBetterHandbook: open ${esc(name)}"><span class="uix-flatlist__icon">${icon(ic, { size: 22, stroke: 1.6 })}</span><span>${esc(name)}</span></div>`;
    }).join('');
  }).join('');
  const total = n * (I.FLAT_LIST.cellHeight + I.FLAT_LIST.cellSpacing) + I.FLAT_LIST.cellSpacing;
  const scopeMenu = menuItems(EBH_SCOPES.map((label, i) => ({ label, radio: 'ebh-scope', checked: i === 0 })));
  const body = handbookFrame(theme, g, 'EvenBetterHandbook overview')
    + `<div style="${px(g.search)}">${search({ label: 'Search', placeholder: 'Search...', value: 'copper', action: { icon: 'sliders', label: 'Search options', menu: scopeMenu } })}</div>`
    + `<div style="${px(g.categoryFilter)}">${select({ label: 'Item category', options: HANDBOOK_CATEGORIES, value: 'all-categories' })}</div>`
    + text({ ...g.resultCount, y: g.resultCount.y + Math.floor((g.resultCount.h - line) / 2) }, `${results} results`, { muted: true })
    + inset(g.listWell)
    + `<div class="uix-flatlist" role="listbox" aria-label="Handbook pages" style="${px(g.list)}">${rows}</div>`
    + staticScrollbar(g.listScrollbar, g.list.h / Math.max(g.list.h, total))
    + tdButton(g.back, 'Back', 'outline', 'EvenBetterHandbook: Back') + tdButton(g.closeHandbook, 'Close Handbook', 'secondary', 'EvenBetterHandbook: Close Handbook');
  return item('EvenBetterHandbook overview (API v2: result tiers with flatlist.group headers, search options icon in the field, status in the title bar)',
    windowHtml('handbook-ebh-overview', g.width, g.height, 'Survival Handbook', body, { status: EBH_STATUS }));
}

function handbookDialogs(theme) {
  return `<div class="uix-iface-row">${handbookOverview(theme)}${handbookDetail(theme)}${handbookEbhOverview(theme)}</div>`;
}

// ---------- Creative inventory (UixCreativeInventoryLayout; batch 7a) ----------

/** Vanilla creative tabs (config/creativetabs.json order: listOrder; paddingTop 15 before Flora and Items). */
const CREATIVE_TABS = [['Everything', 0], ['Flora', 15], ['Terrain', 0], ['Decorative', 0], ['Clutter', 0], ['Construction', 0], ['Mechanics', 0],
  ['Aquatic', 0], ['Items', 15], ['Liquids', 0], ['Tools', 0], ['Clothing', 0], ['Creatures', 0], ['Meta', 0]];
/** Tabs a content mod adds (vanilla would spill tab 17+ into a second column right of the window). */
const CREATIVE_MOD_TABS = [['Furniture', 15], ['Lighting', 0], ['Machines', 0], ['Pipes', 0], ['Wiring', 0], ['Vehicles', 0], ['Banners', 0],
  ['Paintings', 0], ['Rugs', 0], ['Statues', 0]];
const CREATIVE_RESULTS = ['pickaxe', 'ingot', 'nugget', 'knife', 'cobble', 'stick', 'flint', 'charcoal', 'firewood', 'bone'];
const CREATIVE_RESULT_COUNT = 137;

/** One creative inventory window (UixCreativeInventoryLayout) for a size and a tab list. */
function creativeInventoryWindow(theme, f, id, caption, size, tabs) {
  const ch = theme.spacing.base * 9;
  const navWidth = I.creativeNavWidthFor(Math.max(...tabs.map(([name]) => measure(name, f.navTab))), theme.spacing.base * 3, theme.spacing.base * 2);
  const g = I.creativeInventoryLayout(size, navWidth, ch);
  const groups = tabs.reduce((a, [, gap]) => a + gap, 0);
  const nav = I.creativeNav(tabs.length, groups, g.nav.h, theme.spacing.base * 9, 2);
  const tabHtml = tabs.map(([name, gap], i) => `<button type="button" class="uix-tab uix-tab--vertical${gap ? ' uix-tab--group' : ''}" role="tab" aria-selected="${i === 0}" style="height:${nav.tabHeight}px${gap ? `;--_gap:${gap}px` : ''}" data-report="Creative inventory: tab ${esc(name)}">${esc(name)}</button>`).join('');
  const navHtml = nav.scrolls
    ? `<div class="uix-tabs uix-tabs--vertical uix-iface-creative-nav uix-iface-creative-nav--scroll" style="${px(g.nav)}"><div class="uix-tabs__list" role="tablist" style="width:${g.nav.w - 12}px">${tabHtml}</div></div>`
    : `<div class="uix-tabs uix-tabs--vertical uix-iface-handbook-nav" style="${px(g.nav)}"><div class="uix-tabs__list" role="tablist">${tabHtml}</div></div>`;
  const { pitch } = I.SLOT_GRID_DIALOG;
  const rows = Math.ceil(CREATIVE_RESULT_COUNT / g.columns);
  const cells = [];
  for (let i = 0; i < Math.min(CREATIVE_RESULT_COUNT, g.columns * g.visibleRows); i++) {
    cells.push(slot({ x: g.clip.x + (i % g.columns) * pitch, y: g.clip.y + Math.floor(i / g.columns) * pitch }, [CREATIVE_RESULTS[i % CREATIVE_RESULTS.length], 1]));
  }
  const line = tdLine(theme, 'sm');
  const body = navHtml
    + `<div style="${px(g.search)}">${search({ label: 'Search', placeholder: 'Search...', value: 'copper' })}</div>`
    + text({ ...g.resultCount, y: g.resultCount.y + Math.floor((g.resultCount.h - line) / 2) }, `${CREATIVE_RESULT_COUNT} results`, { muted: true, style: 'text-align:right' })
    + inset(g.inset) + cells.join('') + staticScrollbar(g.scrollbar, rows > g.visibleRows ? g.visibleRows / rows : 1) + grip(g);
  return item(caption, windowHtml(id, g.width, g.height, 'Creative Inventory', body));
}

function creativeInventory(theme, f) {
  return `<div class="uix-iface-row">${creativeInventoryWindow(theme, f, 'creative', `Creative inventory (vanilla ${I.CREATIVE_INVENTORY.defaultColumns} x ${I.CREATIVE_INVENTORY.defaultVisibleRows}, search "copper")`, { columns: I.CREATIVE_INVENTORY.defaultColumns, visibleRows: I.CREATIVE_INVENTORY.defaultVisibleRows }, CREATIVE_TABS)}`
    + `${creativeInventoryWindow(theme, f, 'creative-mods', `Resized to 10 x 5 with ${CREATIVE_TABS.length + CREATIVE_MOD_TABS.length} tabs (mod tabs: the nav scrolls)`, { columns: 10, visibleRows: 5 }, [...CREATIVE_TABS, ...CREATIVE_MOD_TABS])}</div>`;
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
  const g = I.characterCreationLayout(ccRows(parts), ch, tdLine(theme, 'sm'), theme.spacing.base * 10 + 1, ccLabelWidths());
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
  const g = I.characterCreationLayout(ccRows(ccParts(false)), ch, tdLine(theme, 'sm'), theme.spacing.base * 10 + 1, ccLabelWidths());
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
  const sm = tdLine(theme, 'sm');
  const noteLines = Math.max(1, Math.ceil(measure(BARBER_NOTE, fonts.label) / I.CHARACTER_CREATION.columnWidth));
  const g = I.barberLayout(ccRows(parts), ch, sm, noteLines * sm, ccLabelWidths()); // note: sm (TY-03)
  const cost = parts.reduce((a, p) => a + (p.original !== p.names[p.selected] ? p.price : 0), 0);
  const body = parts.map((p, i) => ccPart(theme, p, g.parts[i], 'Barber', ch)).join('')
    + text(g.costLine, `Cost: <span data-cc-total>${cost}</span> gears`)
    + text(g.costNote, esc(BARBER_NOTE), { muted: true, style: 'font-size:var(--uix-text-sm);white-space:normal' })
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
  // C#: the portrait column's design width is a minimum, grown to the Goodbye label at the drawn font (UixNpcDialogue.Geometry).
  const g = I.npcDialogueLayout(heights, ch, tdLine(theme, 'base'), tdLine(theme, 'xs'), buttonWidth('Goodbye!'));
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
    .map((b, i) => `<i class="uix-iface-signal__bar${i < I.SYSTEM_DIALOGS.signalLitBars ? ' is-on' : ''}" data-uix-style="${i < I.SYSTEM_DIALOGS.signalLitBars ? 'system.signal.lit' : 'system.signal'}" style="${px(b)}"></i>`).join('');
  const body = text(g.text, 'Host not responding. Possible causes: Bad connection or server overloaded/crashed', { style: 'white-space:normal' })
    + `<div class="uix-iface-signal" style="${px(g.signal)}">${bars}</div>`
    // CO-03: the counter is plain text (label class); the connection glyph carries the danger tone.
    + text(g.counter, '<span data-sys-counter data-uix-style="label">12</span>', { center: true, style: 'color:var(--uix-color-text);font-weight:var(--uix-weight-button)' });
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

// ---------- Trader windows (UixTraderLayout; batch 6d) ----------

const TRADER_NAME = 'Rhona';
// [item, quantity, price]
const TRADER_SELLS = [['flint', 16, 2], ['stick', 32, 1], ['ingot', 4, 6], ['pickaxe', 1, 14], ['charcoal', 32, 4], ['cobble', 32, 3], ['nugget', 8, 5],
  ['knife', 1, 9], ['grain', 32, 2], ['flour', 16, 3], ['pot', 1, 12]];
const TRADER_BUYS = [['firewood', 64, 2], ['bone', 16, 1], ['flint', 16, 1], ['grass', 64, 1], ['meat', 4, 3], ['carrot', 16, 2], ['blueberry', 32, 1]];
const TRADER_SELECTION = [['flint', 16, 2], ['ingot', 4, 6]];
const TRADER_OFFER = [['firewood', 64, 2]];
// [item, quantity, price, expiry, seller]
const TRADER_AUCTIONS = [
  ['ingot', 8, 24, '2.4 days left', 'Thorvald'], ['pickaxe', 1, 18, '11 hrs left', 'Lisbeth'], ['chainmail', 1, 45, '4.1 days left', 'Mareike'],
  ['blueberry', 32, 6, '1.2 days left', 'Oskar'], ['pot', 1, 11, '5.5 days left', 'Ewan'], ['helmet', 1, 20, '3 days left', 'Lisbeth'],
];
const AUCTION_SELECTED = 1;

/** UixButton auto width (label + md padding), as the C# measures it. */
const traderButtonWidth = (label) => Math.ceil(measure(label, fonts.sidebarLabel)) + 2 * 16;

/** The currency glyph (style class currency: its text colour). */
const currency = (size) => `<span class="uix-currency" data-uix-style="currency">${icon('settings', { size, stroke: 2 })}</span>`;

/** Price tag over a trade slot (UixSlotTagLayout geometry, style classes slot.tag / currency). */
function slotTag(price) {
  const T = SLOT_TAG;
  return `<span class="uix-slot-tag" data-uix-style="slot.tag" style="left:${T.insetX}px;top:${T.insetY}px;height:${T.height}px;padding:0 ${T.paddingX}px;font-size:${T.fontSize}px;gap:${T.iconGap}px">${price}${currency(T.iconSize)}</span>`;
}

/** A trade slot grid (cols x rows) at r with its well; entries [item, quantity, price]. */
function tradeGrid(well, grid, cols, rows, entries, caption) {
  const slots = Array.from({ length: cols * rows }, (_, i) => {
    const at = { x: grid.x + (i % cols) * I.TRADER.slotPitch, y: grid.y + Math.floor(i / cols) * I.TRADER.slotPitch };
    const e = entries[i];
    const html = slot(at, e ? [e[0], e[1]] : null);
    return e ? html.replace(/<\/div>$/, `${slotTag(e[2])}</div>`).replace('title="', `title="${caption}: ${e[2]} gears - `) : html;
  }).join('');
  return inset(well) + slots;
}

const traderTabs = (r, active) => `<div class="uix-tabs uix-iface-tabs" data-uix="tabs" style="${px(r)}"><div class="uix-tabs__list" role="tablist">`
  + ['Local goods', 'Auction house', 'Your Auctions'].map((name, i) => `<button type="button" class="uix-tab" role="tab" aria-selected="${i === active}" data-report="Trader: tab ${esc(name)}">${esc(name)}</button>`).join('')
  + '</div></div>';

/** Offsets a pane-relative rect into the window. */
const inPane = (pane, r) => ({ x: pane.x + r.x, y: pane.y + r.y, w: r.w, h: r.h });

function traderPane(theme) {
  const ch = theme.spacing.base * 9;
  const goods = I.traderGoodsLayout(4, 4, ch, tdLine(theme, 'sm'), tdLine(theme, 'sm'), traderButtonWidth('Goodbye!'), traderButtonWidth('Buy / Sell'), 0);
  return { ch, height: I.traderPaneHeight(goods.contentHeight), shell: I.traderShellLayout(theme.spacing.base * 10 + 1, I.traderPaneHeight(goods.contentHeight)) };
}

function traderGoodsWindow(theme) {
  const { ch, height, shell } = traderPane(theme);
  const g = I.traderGoodsLayout(4, 4, ch, tdLine(theme, 'sm'), tdLine(theme, 'sm'), traderButtonWidth('Goodbye!'), traderButtonWidth('Buy / Sell'), height);
  const p = (r) => inPane(shell.pane, r);
  const column = (c, heading, goods, cartHeading, cart, total, money, demand) =>
    text(p(c.heading), heading, { style: 'font-weight:var(--uix-weight-button)' })
    + tradeGrid(p(c.gridWell), p(c.grid), 4, 4, goods, demand ? 'Demand' : 'Price')
    + text(p(c.cartHeading), cartHeading, { style: 'font-weight:var(--uix-weight-button)' })
    + tradeGrid(p(c.cartWell), p(c.cart), 4, 1, cart, demand ? 'Demand' : 'Price')
    + text(p(c.total), total) + text(p(c.money), money, { muted: true });
  const body = traderTabs(shell.tabs, 0)
    + text(p(g.notice), 'Delivery of new goods in 3 days', { muted: true, style: 'font-size:var(--uix-text-sm)' })
    + column(g.buy, 'You can Buy', TRADER_SELLS, 'Your Selection', TRADER_SELECTION, 'Total Cost: 20 Gears', 'You have 46 Gears', false)
    + column(g.sell, 'You can Sell', TRADER_BUYS, 'Your Offer', TRADER_OFFER, 'Total Gain: 2 Gears', `${TRADER_NAME} has 1204 Gears`, true)
    + `<i class="uix-iface-trade-divider" style="${px(p(g.divider))}"></i>`
    + tdButton(p(g.goodbye), 'Goodbye!', 'outline', 'Trader: Goodbye!')
    + tdButton(p(g.buySell), 'Buy / Sell', 'primary', 'Trader: Buy / Sell');
  return item(`Trader: local goods (${shell.width} x ${shell.height}, the same size on every tab)`,
    windowHtml('trader-goods', shell.width, shell.height, `Local goods - ${TRADER_NAME} the commodities merchant`, body));
}

/** UixNumberEditor: a vanilla number input with the themed chrome (input class) and the step halves (input.stepper). */
const numberEditor = (r, value, label) => `<div class="uix-input uix-numedit" style="${px(r)}"><input type="text" inputmode="numeric" value="${value}" aria-label="${esc(label)}">`
  + '<span class="uix-numedit__steps">'
  + `<button type="button" class="uix-stepper" data-uix-style="input.stepper" tabindex="-1" aria-label="Increase ${esc(label)}">${icon('chevron-up', { size: 12, stroke: 2.5 })}</button>`
  + `<button type="button" class="uix-stepper" data-uix-style="input.stepper" tabindex="-1" aria-label="Decrease ${esc(label)}">${icon('chevron-down', { size: 12, stroke: 2.5 })}</button>`
  + '</span></div>';

function auctionRows(list, rows) {
  const T = I.TRADER;
  return rows.map(([key, qty, price, expiry, seller], i) => {
    const it = ITEMS[key];
    const selected = i === AUCTION_SELECTED;
    return `<div class="uix-auction-cell${selected ? ' is-selected' : ''}" data-uix-style="auction.cell${selected ? '.selected' : ''}" data-auction-row="${i}" data-report="Auction: row ${i + 1} (${esc(it.name)})" style="left:${list.x}px;top:${list.y + i * (T.cellHeight + T.cellSpacing)}px;width:${list.w}px;height:${T.cellHeight}px">`
      + `<span class="uix-auction-icon" data-uix-style="auction.cell.icon" style="width:${T.cellIconSize}px;height:${T.cellIconSize}px">${icon(it.icon, { size: 20 })}${qty > 1 ? `<b>${qty}</b>` : ''}</span>`
      + `<span class="uix-auction-cell__name">${esc(it.name)}</span><span class="uix-auction-cell__price">${price}${currency(14)}</span>`
      + `<span class="uix-auction-cell__expire">${esc(expiry)}</span><span class="uix-auction-cell__seller">${esc(seller)}</span></div>`;
  }).join('');
}

function traderAuctionWindow(theme) {
  const { ch, height, shell } = traderPane(theme);
  const minW = Math.ceil(measure('Min Price:', fonts.sidebarLabel));
  const maxW = Math.ceil(measure('Max Price:', fonts.sidebarLabel));
  const g = I.traderAuctionsLayout(true, height, ch, minW, maxW, traderButtonWidth('Goodbye!'), traderButtonWidth('Buy'), 0);
  const p = (r) => inPane(shell.pane, r);
  const sm = tdLine(theme, 'sm');
  const label = (r, t) => text({ ...p(r), y: p(r).y + Math.floor((r.h - sm) / 2), h: sm }, t, { style: 'white-space:nowrap' });
  const glyph = (r) => `<span class="uix-iface-trade-glyph" style="${px(p(r))}">${currency(I.TRADER.currencySize)}</span>`;
  const body = traderTabs(shell.tabs, 1)
    + tdBox(p(g.search), search({ label: 'Search', placeholder: 'Search for item or player' }))
    + label(g.minLabel, 'Min Price:') + numberEditor(p(g.minInput), 0, 'Min price') + glyph(g.minCurrency)
    + label(g.maxLabel, 'Max Price:') + numberEditor(p(g.maxInput), 10000, 'Max price') + glyph(g.maxCurrency)
    + tdButton(p(g.reset), '×', 'ghost', 'Auction search: reset')
    + inset(p(g.listWell)) + auctionRows(p(g.list), TRADER_AUCTIONS) + staticScrollbar(p(g.scrollbar), 1)
    + tdButton(p(g.goodbye), 'Goodbye!', 'outline', 'Trader: Goodbye!')
    + tdButton(p(g.primary), 'Buy', 'primary', 'Auction: Buy (opens Purchase this item?)');
  return item(`Trader: auction house (${shell.width} x ${shell.height}; click a row to select it)`,
    windowHtml('trader-auctions', shell.width, shell.height, 'Active Auctions', body));
}

function confirmPurchaseWindow(theme) {
  const ch = theme.spacing.base * 9;
  const sm = tdLine(theme, 'sm');
  const desc = 'Mining tool. Breaks stone and ore faster than by hand.';
  const itemHeight = Math.max(60, sm + smLines(desc, I.TRADER.smallContentWidth - 70) * tdLine(theme, 'sm'));
  const g = I.confirmPurchaseLayout(itemHeight, sm, sm + 4, ch, traderButtonWidth('Cancel'), traderButtonWidth('Purchase'));
  const sg = I.legacySwitchGeometry(0, 0, I.TRADER.switchSize, 4);
  const body = `<div class="uix-iface-trade-item" style="${px(g.item)}"><span class="uix-auction-icon" data-uix-style="auction.cell.icon">${icon('pickaxe', { size: 30 })}</span>`
    + `<span><b>Copper pickaxe</b><br><span class="uix-iface-trade-desc">${esc(desc)}</span></span></div>`
    + `<div class="uix-iface-legacy-square" style="${px(g.switch)};position:absolute"><button type="button" class="uix-iface-switch" role="switch" aria-checked="true" aria-label="Deliver" data-legacy-switch="deliver to current trader" style="${px(sg.track)};--_u:${sg.unit}"></button></div>`
    + text(g.switchLabel, 'Deliver to current trader')
    + text(g.deliveryCost, `Delivery: 5 ${currency(14)}`)
    + text(g.totalCost, `Total Cost: 23 ${currency(14)}`, { style: 'font-weight:var(--uix-weight-button)' })
    + tdButton(g.cancel, 'Cancel', 'outline', 'Purchase: Cancel')
    + tdButton(g.purchase, 'Purchase', 'primary', 'Purchase: Purchase');
  return item(`Purchase this item? (${g.width} x ${g.height})`, windowHtml('trader-purchase', g.width, g.height, 'Purchase this item?', body));
}

function createAuctionWindow(theme) {
  const ch = theme.spacing.base * 9;
  const sm = tdLine(theme, 'sm');
  const g = I.createAuctionLayout(sm, sm + 4, ch, traderButtonWidth('Cancel'), traderButtonWidth('Create Auction'));
  const body = inset(g.slotWell) + slot({ x: g.slot.x, y: g.slot.y }, ['pickaxe', 1, 0.92])
    + text(g.priceLabel, 'Price in rusty gears') + numberEditor(g.price, 28, 'Price in rusty gears')
    + text(g.durationLabel, 'Duration')
    + tdBox(g.duration, select({ label: 'Duration', options: ['1 week', '2 weeks', '3 weeks', '4 weeks', '5 weeks'], value: '2-weeks' }))
    + text(g.deposit, `Deposit: 2 ${currency(14)}`)
    + text(g.cut, `Trader cut on sale (10%): 3 ${currency(14)}`)
    + tdButton(g.cancel, 'Cancel', 'outline', 'Create auction: Cancel')
    + tdButton(g.create, 'Create Auction', 'primary', 'Create auction: Create Auction');
  return item(`Create Auction (${g.width} x ${g.height})`, windowHtml('trader-createauction', g.width, g.height, 'Create Auction', body));
}

function traderDialogs(theme) {
  return `<div class="uix-iface-row">${traderGoodsWindow(theme)}</div><div class="uix-iface-row">${traderAuctionWindow(theme)}</div>`
    + `<div class="uix-iface-row">${confirmPurchaseWindow(theme)}${createAuctionWindow(theme)}</div>`;
}

/** Auction rows select on click (the selected row switches to auction.cell.selected). */
function wireTrader(root) {
  root.querySelectorAll('[data-auction-row]').forEach((rowEl) => rowEl.addEventListener('click', () => {
    rowEl.parentElement.querySelectorAll('[data-auction-row]').forEach((r) => {
      const on = r === rowEl;
      r.classList.toggle('is-selected', on);
      r.dataset.uixStyle = on ? 'auction.cell.selected' : 'auction.cell';
    });
  }));
}

// ---------- Chat (UixChatLayout; batch 6e) ----------

const CHAT_TABS = ['General', 'Damage log', 'Info log', 'Homestead'];
const CHAT_UNREAD = 2;
/** History of the previews (the game uses ChatWindowWidth x ChatWindowHeight, default 700 x 200; the showcase uses the same 460 x 120). */
const CHAT_PREVIEW = { w: 460, h: 120 };
const CHAT_LOG = [
  ['sys', 'Lisbeth joined. Say hi :)'],
  ['msg', 'Thorvald', 'welcome back! the bridge over to the copper mine is finally done'],
  ['msg', 'Lisbeth', 'nice. anyone got spare flax fibers? I need 12 for a sail'],
  ['msg', 'Thorvald', 'chest left of the loom, take what you need'],
  ['sys', 'A light temporal storm is approaching'],
  ['msg', 'Mareike', 'everyone get inside, I am closing the gate'],
];

/** Vanilla tab width: (int)(text width + 2 * padding + 1) with the themed padding. */
const chatTabWidth = (name) => Math.trunc(measure(name, fonts.chatTab) + 2 * I.CHAT.tabPadding + 1);

/** One chat preview: tabs (chat.tab / chat.tab.active + chat.unread), backdrop, history, compact scrollbar, input (chat.input + chat.input.group). */
function chatPreview(theme, { faded, active, typed }) {
  const g = I.chatLayout(CHAT_PREVIEW.w, CHAT_PREVIEW.h);
  const widths = CHAT_TABS.map(chatTabWidth);
  const tabs = CHAT_TABS.map((name, i) => {
    const r = { x: g.tabs.x + I.chatTabX(widths, i), y: g.tabs.y, w: widths[i], h: g.tabs.h };
    const on = i === active;
    const dot = i === CHAT_UNREAD ? I.chatUnreadDot({ x: 0, y: 0, w: r.w, h: r.h }) : null;
    return `<button type="button" class="uix-chat-tab" role="tab" aria-selected="${on}" data-uix-style="${on ? 'chat.tab.active' : 'chat.tab'}" data-chat-tab="${i}" style="${px(r)};font:${fonts.chatTab}">${esc(name)}`
      + (dot ? `<i class="uix-chat-unread" data-uix-style="chat.unread" title="Unread (vanilla alarm tab)" style="${px(dot)}"></i>` : '') + '</button>';
  }).join('');
  const lane = I.chatChipLane(Math.max(...CHAT_TABS.map((n) => measure(n, fonts.chatChip))), g.input.w);
  const text = I.chatInputText(g.input, lane);
  const local = { x: 0, y: 0, w: g.input.w, h: g.input.h };
  const chip = I.chatChip(local, Math.ceil(measure(CHAT_TABS[active], fonts.chatChip)), lane);
  const input = `<div class="uix-chat-input" data-uix-style="chat.input" style="${px(g.input)}">`
    + `<input type="text" value="${esc(typed)}" aria-label="Chat input" style="${px({ x: text.x - g.input.x, y: 0, w: text.w, h: text.h })}">`
    + `<span class="uix-chat-chip" data-uix-style="chat.input.group" data-chat-chip title="Sends to this group" style="${px(chip)};font:${fonts.chatChip}">${esc(CHAT_TABS[active])}</span></div>`;
  const lines = CHAT_LOG.map(([kind, a, b]) => (kind === 'msg' ? `<p><b>${esc(a)}:</b> ${esc(b)}</p>` : `<p class="is-sys">${esc(a)}</p>`)).join('');
  const panel = `<div class="uix-chat-panel" style="${px(g.panel)};background:${I.hudPanelFill(theme, 'light')};border-color:${I.hudPanelBorder(theme)}"></div>`;
  const body = panel + tabs + `<div class="uix-chat-log" style="${px(g.history)}">${lines}</div>`
    + legacyScrollbar(g.scrollbar, true, g.history.h, g.history.h * 1.6, faded ? 'chat-faded' : 'chat') + input;
  return item(`Chat: ${faded ? 'unfocused (faded to 50 %, vanilla lastAlpha)' : 'typing'} (${g.width} x ${g.height})`,
    `<div class="uix-chat${faded ? ' uix-chat--faded' : ''}" data-chat style="width:${g.width}px;height:${g.height}px">${body}</div>`);
}

function chatDialogs(theme) {
  return `<div class="uix-iface-row">${chatPreview(theme, { faded: false, active: 0, typed: '/waypoint add' })}${chatPreview(theme, { faded: true, active: 0, typed: '' })}</div>`;
}

/** Tab clicks select the tab (chat.tab.active), clear its unread dot and retarget the chip, like vanilla's OnTabClicked. */
function wireChat(root, report) {
  root.querySelectorAll('[data-chat]').forEach((chat) => chat.addEventListener('click', (e) => {
    const tab = e.target.closest('[data-chat-tab]');
    if (!tab) return;
    chat.querySelectorAll('[data-chat-tab]').forEach((t) => {
      const on = t === tab;
      t.setAttribute('aria-selected', String(on));
      t.dataset.uixStyle = on ? 'chat.tab.active' : 'chat.tab';
    });
    tab.querySelector('.uix-chat-unread')?.remove();
    const chip = chat.querySelector('[data-chat-chip]');
    if (chip) chip.textContent = tab.textContent;
    report(`Chat: tab ${tab.textContent} (preview only)`);
  }));
}

// ---------- Main menu welcome screen (UixMainMenuScreenLayout / UixCreditsRoll / UixMainMenuStyles; FEAT-0057) ----------

/** Window sizes to preview (CSS-scaled to fit): the in-game checks at GUI scale 1 and 2. */
const MM_SIZES = [
  { w: 1280, h: 720, scale: 1, label: '1280 x 720' },
  { w: 1920, h: 1080, scale: 1, label: '1920 x 1080' },
  { w: 2000, h: 800, scale: 1, label: '2000 x 800 (maximized)' },
  { w: 1920, h: 1080, scale: 2, label: '1920 x 1080, GUI scale 2' },
  { w: 1280, h: 720, scale: 2, label: '1280 x 720, GUI scale 2 (narrow credits)' },
  { w: 2560, h: 1440, scale: 2, label: '2560 x 1440, GUI scale 2' },
];
/** The mock is scaled (CSS transform) to the room the row has, like a screenshot; this width until it was measured. */
const MM_FIT_WIDTH = 1180;
/** Vanilla sidebar width: logo 230 + 2 x 30 padding + 13 wood plank (BetterMods derives the same 303); only the column remains. */
const MM_SIDEBAR = 303;
/** Vanilla's "click the logo to go home" zone (GuiCompositeMainMenuLeft.OnMouseDown): x < 260, 50 px < y < 230 (unscaled). */
const MM_HOME_ZONE = { w: 260, top: 50, bottom: 230 };
/** The shipped title image (assets/betteruix/textures/gui/mainmenu/title.png = C# MainMenuLogo.RelativePath: the user's "Vintage Story" wordmark on the full 2322 x 1187 canvas, transparent, never cropped; replaced the tree logo.png 2026-12-09) and its aspect; drawn with object-fit: contain (uniform scale, centred). */
const MM_LOGO_SRC = 'assets/mainmenu-title.png';
const MM_LOGO_ASPECT = 2322 / 1187;
/** Ornate Md bar height (UixOrnateButtonStyles.Metrics(Md).Height). */
const MM_BUTTON_H = 44;
const MM_BUTTONS = [['Worlds', 'worlds'], ['Settings', 'settings'], ['Mods', 'mods'], ['Quit', 'quit']];
const MM_WORLDS = [
  ['Rivermouth', 'Survival · 41 days · 312 MB'],
  ['Copper Hills', 'Survival · 12 days · 96 MB'],
  ['Creative test', 'Creative · 2 days · 18 MB'],
];
const MM_SERVERS = [['Homestead Friends', '3 / 16 players · 42 ms'], ['Public Survival EU', '58 / 80 players · 31 ms']];
const MM_SCREEN_NAMES = { home: 'Home', worlds: 'Worlds', settings: 'Settings', mods: 'Mods' };

let mmSize = 0;
let mmScreen = 'home';
let mmTab = 0;
/** The greeting box closed ("hide until the message changes": in game the hash of the text is stored in betteruix-mainmenu.json). */
let mmGreetingDismissed = false;
/** Review only: show the narrow (stacked) credits column where the wide one fits. */
let mmForceNarrow = false;

/**
 * The edge-to-edge bottom bar (mainmenu.bar): the account text inline on the left (mainmenu.footer; moved out of the sidebar),
 * vanilla's quote in the middle (home screen only, like vanilla) and the version number on the right.
 */
function mainMenuBar(rectBar, s, colors, screenColors, home) {
  const account = `<span class="uix-mainmenu__account" data-uix-style="mainmenu.footer" style="color:${colors.footer};line-height:${I.MAIN_MENU_SCREEN.barAccountLineHeight}">`
    + `Logged in as <b>Tobias</b> · <a role="link" tabindex="0" data-report="Main menu: Account Settings">Account Settings</a> · `
    + `<a role="link" tabindex="0" data-report="Main menu: Logout">Logout</a></span>`;
  const quote = `<span class="uix-mainmenu__quote">${home ? '"Quote (vanilla, home screen only)"' : ''}</span>`;
  const version = `<span class="uix-mainmenu__version">v1.22.7</span>`;
  return `<div class="uix-mainmenu__bar" data-uix-style="mainmenu.bar" style="${px(rectBar)};${I.mainMenuBarStyle(s, screenColors)}">${account}${quote}${version}</div>`;
}

/** The right screen of a non-home button (vanilla, unobstructed): the Worlds dialog under our tab strip, or a stand-in panel. */
function mainMenuRightScreen(size, colors) {
  const s = size.scale;
  const left = MM_SIDEBAR * s;
  // Worlds: the merged Worlds window (FEAT-0061, views/mainmenu-worlds.js) replaces the vanilla screens and the tab strip.
  if (mmScreen === 'worlds') return worldsWelcomeScreen(lastTheme, { w: size.w, h: size.h, scale: s, sidebarW: left, barH: I.MAIN_MENU_SCREEN.barHeight * s });
  // Settings: the BetterUIX settings window (FEAT-0062, views/mainmenu-settings.js).
  if (mmScreen === 'settings') return mainMenuSettingsWelcomeScreen(lastTheme, { w: size.w, h: size.h, scale: s, sidebarW: left });
  // Mods: BetterMods' Mods screen restyled by BetterUIX (FEAT-0063, views/mainmenu-mods.js).
  if (mmScreen === 'mods') return mainMenuModsWelcomeScreen(lastTheme, { w: size.w, h: size.h, scale: s, barH: I.MAIN_MENU_SCREEN.barHeight * s });
  // Vanilla's dialogs right of the sidebar (stand-in geometry).
  const dialog = { x: left + 15 * s + 40 * s, y: 110 * s, w: Math.min(820 * s, size.w - left - 110 * s), h: size.h - 190 * s };
  if (mmScreen !== 'worlds') {
    return `<div class="uix-mainmenu__dialog" style="${px(dialog)};font-size:${14 * s}px;padding:${16 * s}px ${20 * s}px"><b style="font-size:${18 * s}px">${MM_SCREEN_NAMES[mmScreen]}</b>`
      + `<p>Vanilla ${MM_SCREEN_NAMES[mmScreen].toLowerCase()} screen (stand-in), drawn over the dimmed home layer (logo and credits under mainmenu.home.scrim).</p></div>`;
  }
  const labels = ['Singleplayer', 'Multiplayer'];
  // C# WorldsTabsPatch: each tab grows to its label at the drawn font (theme body weight, worldTabFontSize) + space-3 on both sides.
  const v = lastTheme ? themeToCssVars(lastTheme) : null;
  const contents = labels.map((l) => (v
    ? measure(l, `${v['--uix-weight-body']} ${I.MAIN_MENU.worldTabFontSize}px ${v['--uix-font-body']}`) + 6 * lastTheme.spacing.base
    : 0));
  const tabs = I.mainMenuWorldTabs(dialog, contents, s);
  const strip = I.mainMenuWorldTabStrip(tabs, s);
  const tabHtml = tabs.map((r, i) => {
    const on = i === mmTab;
    return `<button type="button" class="uix-mainmenu-tab" role="tab" aria-selected="${on}" data-uix-style="${on ? 'mainmenu.worldtab.active' : 'mainmenu.worldtab'}" data-mm-tab="${i}" `
      + `style="left:${r.x - strip.x}px;top:${r.y - strip.y}px;width:${r.w}px;height:${r.h}px;font-size:${I.MAIN_MENU.worldTabFontSize * s}px;`
      + `--mm-tab-text:${colors.tabText};--mm-tab-hover:${colors.tabHover};--mm-tab-active:${colors.tabActiveText};--mm-tab-indicator:${colors.tabIndicator};--mm-ind:${pxLine(2, s)}px">${labels[i]}</button>`;
  }).join('');
  // Base line: whole px (C# WorldsTabsPatch.DrawTabs, PX-03 / PG-05): R(bottom) - line(1, s), edges rounded.
  const hair = pxLine(1, s);
  const lineX = roundHalfUp(tabs[0].x - strip.x);
  const line = { x: lineX, y: roundHalfUp(tabs[0].y + tabs[0].h - strip.y) - hair, w: roundHalfUp(tabs[1].x + tabs[1].w - strip.x) - lineX, h: hair };
  const rows = (mmTab ? MM_SERVERS : MM_WORLDS).map(([name, info]) => `<div class="uix-mainmenu__row" style="padding:${8 * s}px ${12 * s}px"><b>${esc(name)}</b><span>${esc(info)}</span></div>`).join('');
  return `<div class="uix-mainmenu-tabs" role="tablist" data-uix-style="mainmenu.worldtabs" style="${px(strip)};background:${colors.stripFill};border-color:${colors.stripBorder}">`
    + `<span class="uix-mainmenu-tabs__line" style="${px(line)};background:${colors.stripBorder}"></span>${tabHtml}</div>`
    + `<div class="uix-mainmenu__dialog" style="${px(dialog)};font-size:${14 * s}px;padding:${16 * s}px ${20 * s}px"><b style="font-size:${18 * s}px">${mmTab ? 'Your Servers' : 'Your Worlds'}</b>`
    + `<p>${mmTab ? "Vanilla server list (BetterMods' Connect hook unchanged)." : "Vanilla world list (BetterMods' save tooltip and Play hooks unchanged)."}</p>${rows}</div>`;
}

/**
 * The scrolling credits column, FEAT-0057 movie credits (views/mainmenu-credits.js: title card, departments, role / name
 * rows, translators by language, band fade; mainmenu.credits.*), or '' when the layout hides it. Filled in by wireMainMenu.
 * stacked: the narrow column (creditsMode 'narrow'): each role centred over its names.
 */
function mainMenuCredits(rectCredits, s, stacked) {
  return creditsColumnHtml(rectCredits, s, stacked);
}

/**
 * The whole main menu (one window size, I.mainMenuScreen): no sidebar panel; the left column holds only the
 * floating ornate buttons (button.ornate.adventure); the bottom bar (mainmenu.bar) runs edge to edge with the account text
 * (mainmenu.footer), the quote and the version. Home screen: the static logo fitted to the whole window (contain, centred,
 * never cropped) BEHIND everything (first child, no pointer events: clicks reach the buttons, links and the home zone),
 * vanilla's greeting box (translucent, mainmenu.greeting) over it, the credits (mainmenu.credits.*) in a column on the right
 * down to the bar. Other screens (user decision 2026-12-08, ShowHomeLayerBehindScreens): the same logo and credits behind them under
 * the mainmenu.home.scrim overlay, the screen's window on top; no greeting box, no quote.
 */
function mainMenuMock(theme) {
  const size = MM_SIZES[mmSize];
  const s = size.scale;
  const colors = I.mainMenuColors(theme);
  const screenColors = I.mainMenuScreenColors(theme);
  const lay = I.mainMenuScreen(size.w, size.h, s, MM_SIDEBAR * s, MM_BUTTONS.length, MM_BUTTON_H, MM_LOGO_ASPECT);
  const home = mmScreen === 'home';
  const fit = Math.min(1, MM_FIT_WIDTH / size.w);
  const buttons = MM_BUTTONS.map(([label, key], i) => {
    const active = key === mmScreen;
    return `<div class="uix-mainmenu__btn" style="${px(lay.buttons[i])};--mm-s:${s}">`
      + ornateBtn(label, { palette: 'adventure', size: 'md', cls: active ? 'is-active' : '', attrs: `data-uix-style="button.ornate.adventure" data-mm-nav="${key}" data-report="Main menu: ${esc(label)}"` })
      + '</div>';
  }).join('');
  const homeZone = `<div class="uix-mainmenu__homezone" data-mm-home title="Vanilla's invisible home-click zone (click: home screen)" `
    + `style="left:0;top:${MM_HOME_ZONE.top * s}px;width:${MM_HOME_ZONE.w * s}px;height:${(MM_HOME_ZONE.bottom - MM_HOME_ZONE.top) * s}px"></div>`;
  let right;
  let logo = '';
  if (home) {
    logo = lay.logo.w > 0
      ? `<img class="uix-mainmenu__logo" data-mm-logo data-scale="${s}" src="${MM_LOGO_SRC}" alt="Vintage Story" title="title.png (transparent), fitted to the whole window behind everything" style="${px(lay.logo)}">`
      : '';
    // The close button sits in the box's top-right corner (lay.greetingClose, relative to the box here).
    const close = lay.greetingClose.w > 0
      ? `<button type="button" class="uix-mainmenu__greeting-close" data-uix-style="mainmenu.greeting.close" data-mm-greeting-close `
        + `title="Hide until the message changes" aria-label="Hide until the message changes" `
        + `style="left:${lay.greetingClose.x - lay.greeting.x}px;top:${lay.greetingClose.y - lay.greeting.y}px;width:${lay.greetingClose.w}px;height:${lay.greetingClose.h}px;`
        + `--mm-close-text:${screenColors.closeText};--mm-close-hover:${screenColors.closeHoverFill};--mm-close-hover-text:${screenColors.closeHoverText};`
        + `--mm-close-active:${screenColors.closeActiveFill};--mm-close-stroke:${pxLine(1.6, s)}px">`
        // ST-03 / D27: invisible hit pad to CLOSE_BUTTON.minHit (UixCloseButtonStyles.HitRect).
        + `<span class="uix-hit" aria-hidden="true" style="inset:${-Math.max(0, (I.CLOSE_BUTTON.minHit * s - lay.greetingClose.w) / 2)}px"></span></button>`
      : '';
    const greeting = lay.greeting.w > 0 && !mmGreetingDismissed
      // C# MainMenuScreen greeting text: GreetingFontSize, line height GreetingLineHeight, GreetingPadding each side (PG-01: was 14 / 1.3).
      ? `<div class="uix-mainmenu__greeting" data-uix-style="mainmenu.greeting" style="${px(lay.greeting)};font-size:${I.MAIN_MENU_SCREEN.greetingFontSize * s}px;`
        + `line-height:${I.MAIN_MENU_SCREEN.greetingLineHeight};padding:${I.MAIN_MENU_SCREEN.greetingPadding * s}px;`
        + `background:${screenColors.greetingFill};border:${pxLine(1, s)}px solid ${screenColors.greetingBorder};color:${screenColors.greetingText}">`
        + `<b>Welcome, fellow player!</b><br>Vanilla greeting box (game lang entry mainmenu-greeting, translucent over the logo): forum, Discord and issue tracker links.${close}</div>`
      : '';
    // Narrow fallback (creditsMode 'narrow'); the review button forces it where the wide column fits (same right margin, the
    // greeting stays where the wide column put it).
    const forced = mmForceNarrow && lay.creditsMode === 'wide';
    const creditsRect = forced
      ? { x: size.w - (I.MAIN_MENU_SCREEN.creditsMargin + I.MAIN_MENU_SCREEN.creditsNarrowWidth) * s, y: 0, w: I.MAIN_MENU_SCREEN.creditsNarrowWidth * s, h: lay.credits.h }
      : lay.credits;
    // C# MainMenuHomePatch.DrawLayer: the credits first, then the logo over them (the title lies over the credits where they
    // overlap, user decision 2026-12-18); the logo takes no pointer events, so the credits stay hoverable under it.
    logo = mainMenuCredits(creditsRect, s, forced || lay.creditsMode === 'narrow') + logo;
    right = greeting;
  } else {
    // The home layer behind the other screens (C# MainMenuHomeLayerFeature, key ShowHomeLayerBehindScreens, user decision
    // 2026-12-08, reverses FEAT-0057's "other screens: no logo, no credits"): vanilla's background, the same credits roll and logo
    // over it (as on home), then the mainmenu.home.scrim overlay over the whole window, then the screen's own window on top (draw
    // only in game). No greeting box, no quote.
    const layerLogo = lay.logo.w > 0
      ? `<img class="uix-mainmenu__logo" data-mm-logo data-scale="${s}" src="${MM_LOGO_SRC}" alt="" title="title.png behind the screen (home layer, dimmed)" style="${px(lay.logo)}">`
      : '';
    const scrim = `<div class="uix-mainmenu__homescrim" data-uix-style="mainmenu.home.scrim" title="mainmenu.home.scrim: dims the home layer behind this screen" `
      + `style="left:0;top:0;width:${size.w}px;height:${size.h}px;background:${screenColors.homeScrim}"></div>`;
    logo = mainMenuCredits(lay.credits, s, lay.creditsMode === 'narrow') + layerLogo + scrim;
    right = mainMenuRightScreen(size, colors);
  }
  const sizeTabs = `<div class="uix-tabs uix-tabs--pill uix-mainmenu-sizes"><div class="uix-tabs__list" role="tablist">`
    + MM_SIZES.map((z, i) => `<button type="button" class="uix-tab" role="tab" aria-selected="${i === mmSize}" data-mm-size="${i}">${z.label}</button>`).join('')
    + '</div></div>';
  const screen = `<div class="uix-mainmenu" data-mm-screen style="width:${size.w}px;height:${size.h}px;transform:scale(${fit});${ornateShadowVars(theme)}">`
    + logo + homeZone + right + buttons + mainMenuBar(lay.bar, s, colors, screenColors, home) + '</div>';
  const hidden = home ? [lay.greeting.w > 0 ? '' : 'greeting hidden (does not fit)', lay.greeting.w > 0 && mmGreetingDismissed ? 'greeting closed until the message changes' : '',
    lay.credits.w > 0 ? '' : 'credits hidden', lay.creditsMode === 'narrow' ? 'narrow credits column, roles stacked' : '',
    lay.creditsMode === 'wide' && mmForceNarrow ? 'narrow credits forced for review' : ''].filter(Boolean).join(', ') : '';
  const forceNarrow = home && lay.creditsMode === 'wide'
    ? `<button type="button" class="uix-btn uix-btn--ghost uix-btn--sm" data-mm-force-narrow aria-pressed="${mmForceNarrow}">${mmForceNarrow ? 'Show the wide credits column' : 'Force the narrow credits column (stacked)'}</button>` : '';
  const restore = home && mmGreetingDismissed
    ? '<button type="button" class="uix-btn uix-btn--ghost uix-btn--sm" data-mm-greeting-restore>Show the greeting again (new message)</button>' : '';
  return item(`Main menu at ${size.label}, ${MM_SCREEN_NAMES[mmScreen]} screen${hidden ? ` (${hidden})` : ''}: click Worlds / Settings / Mods; the top-left corner goes home`,
    `<div class="uix-mainmenu-demo" data-mm-demo>${sizeTabs}${home && lay.credits.w > 0 ? creditsTuningHtml() : ''}${forceNarrow}${restore}<div class="uix-mainmenu-frame" data-mm-frame data-w="${size.w}" data-h="${size.h}" style="width:${size.w * fit}px;height:${size.h * fit}px">${screen}</div></div>`);
}

function mainMenuScreens(theme) {
  return `<div class="uix-iface-row" data-mm-root>${mainMenuMock(theme)}</div>`;
}

/**
 * Credits (FEAT-0057 movie credits, views/mainmenu-credits.js: UixCreditsRoll scroll and loop, band fade, review controls)
 * while mounted (the logo is static); buttons, tabs and sizes re-render the mock.
 */
function wireMainMenu(root, report) {
  const animate = () => {
    const host = root.querySelector('[data-mm-root]');
    if (host && lastTheme) wireCreditsColumn(host, lastTheme);
  };
  wireCreditsTuning(root);
  // Scale the whole window mock to the width the row has (the frame keeps the scaled size in the layout).
  const fit = () => {
    const host = root.querySelector('[data-mm-root]');
    const frame = host?.querySelector('[data-mm-frame]');
    const screen = frame?.querySelector('[data-mm-screen]');
    if (!frame || !screen) return;
    const w = Number(frame.dataset.w);
    const h = Number(frame.dataset.h);
    const k = Math.min(1, Math.max(0.2, (host.clientWidth - 40) / w));
    frame.style.width = `${w * k}px`;
    frame.style.height = `${h * k}px`;
    screen.style.transform = `scale(${k})`;
  };
  const rerender = () => {
    const host = root.querySelector('[data-mm-root]');
    if (!host || !lastTheme) return;
    host.innerHTML = mainMenuMock(lastTheme);
    fit();
    applyOrnateCapShift(host);
    initWidgets(host);
    animate();
  };
  const host0 = root.querySelector('[data-mm-root]');
  if (host0 && typeof ResizeObserver !== 'undefined') new ResizeObserver(fit).observe(host0);
  fit();
  root.addEventListener('click', (e) => {
    const demo = e.target.closest('[data-mm-demo]');
    if (!demo) return;
    const size = e.target.closest('[data-mm-size]');
    const nav = e.target.closest('[data-mm-nav]');
    const tab = e.target.closest('[data-mm-tab]');
    if (size) { mmSize = Number(size.dataset.mmSize); rerender(); return; }
    if (e.target.closest('[data-mm-greeting-close]')) { mmGreetingDismissed = true; rerender(); report('Main menu: greeting hidden until the message changes (preview only)'); return; }
    if (e.target.closest('[data-mm-force-narrow]')) { mmForceNarrow = !mmForceNarrow; rerender(); return; }
    if (e.target.closest('[data-mm-greeting-restore]')) { mmGreetingDismissed = false; rerender(); report('Main menu: greeting shown again (a new message, preview only)'); return; }
    if (e.target.closest('[data-mm-home]')) { mmScreen = 'home'; rerender(); report("Main menu: vanilla's top-left home-click zone (home screen, preview only)"); return; }
    if (nav && nav.dataset.mmNav in MM_SCREEN_NAMES) { mmScreen = nav.dataset.mmNav; rerender(); return; }
    if (tab) { mmTab = Number(tab.dataset.mmTab); rerender(); report(`Worlds: ${tab.textContent} tab (preview only)`); }
  });
  loadOrnatePalettes().then(() => { if (root.isConnected) applyOrnateCapShift(root.querySelector('[data-mm-root]')); }).catch(() => {});
  animate();
}

// ---------- Creative / admin tool dialogs (UixCreativeToolDialogLayout; batch 7b) ----------

const CT_COMMANDS = '/time set day\n/weather set clear\n/announce The arena opens in 5 minutes!\n/tp p[name=Lisbeth] 512040 121 511960';
const CT_LATCH_HELP = 'If latching is enabled, a repeatedly ticked Conditional Block only activates neibouring Command Block once, each time the condition changes';
const CT_TILE_HELP = 'Empty target means it only accepts connections but does not actively connect to anything. The opposite happens when name field is empty.';
const CT_LOOT = [['ingot', 3, 30], ['nugget', 8, 25], ['pot', 1, 5], ['flour', 2, 15], ['firewood', 6, 10], ['flint', 4, 7], ['bone', 2, 0], null, null, null];
const CT_MACROS = [['Morning setup', 'sun'], ['Clear weather', 'droplet'], ['Build mode', 'hammer']];
const CT_SCROLL_MODES = [['Move', 'move'], ['MoveNear', 'chevron-down'], ['MoveFar', 'chevrons-down'], ['Rotate', 'rotate-cw'], ['Flip', 'flip-horizontal']];
const CT_ACCEPT_TEXT = "The server wants to send you the schematic file 'castle-gate.json' (12 KB). Accept it into your WorldEdit folder?";

const ctButtonWidth = (label, iconName) => I.toolButtonWidth(Math.ceil(measure(label, fonts.sidebarLabel)) + 2 * 16 + (iconName ? 16 + 8 : 0));
const ctLabelWidth = (label) => Math.ceil(measure(label, fonts.sidebarLabel)) + 1;
const ctInsets = (theme) => { const f = fieldInsets(theme); return { left: f.l, top: f.t, right: f.r, bottom: f.b }; };
const ctLabel = (r, label, opts) => text(r, esc(label), opts);

/** The vanilla switch (restyled by tier B) in its 25 px square. */
function ctSwitch(r, on, name) {
  const sg = I.legacySwitchGeometry(0, 0, I.CREATIVE_TOOLS.switchSize, 4);
  return `<div class="uix-iface-legacy-square" style="${px(r)};position:absolute"><button type="button" class="uix-iface-switch" role="switch" aria-checked="${on}" aria-label="${esc(name)}" data-legacy-switch="${esc(name)}" style="${px(sg.track)};--_u:${sg.unit}"></button></div>`;
}

/** The commands text area (UixTextArea chrome, vanilla editor inside) with its scrollbar lane. */
const ctCommands = (g, theme, value) => tdField(g.field, fieldInsets(theme), value, 'font-size:var(--uix-text-base);line-height:1.25;white-space:pre')
  + staticScrollbar(g.scrollbar, 1);

function commandEditorDialog(theme, conditional) {
  const sm = tdLine(theme, 'sm');
  const ch = theme.spacing.base * 9;
  const switchLabel = conditional ? 'Latching' : 'Execute silently';
  const g = I.commandEditorLayout(conditional, sm, ch, ctInsets(theme), ctLabelWidth(switchLabel), ctButtonWidth('Copy to clipboard', 'copy'),
    ctButtonWidth('Cancel'), ctButtonWidth('Save'));
  const what = conditional ? 'Conditional' : 'Command';
  let body = ctLabel(g.heading, conditional ? 'Condition (e.g. e[type=gazelle,range=10])' : 'Commands')
    + ctCommands(g, theme, conditional ? 'e[type=wolf-eurasian*,range=16,alive=true]' : CT_COMMANDS);
  if (conditional) {
    const status = I.conditionStatus('Ok');
    body += ctLabel(g.statusHeading, 'Condition syntax status')
      + `<div class="uix-iface-tool-status is-${status}" data-uix-style="status.${status}" data-ct-status style="${px(g.status)}"></div>`
      + `<span class="uix-iface-tool-status__icon" data-ct-status-icon style="${px(g.statusIcon)}">${icon('check-circle', { size: I.CREATIVE_TOOLS.statusIconSize })}</span>`
      + `<p class="uix-iface-text uix-iface-tool-status__text" data-ct-status-text style="left:${g.statusText.x}px;top:${g.statusText.y}px;width:${g.statusText.w}px">Ok</p>`;
  }
  body += ctSwitch(g.switch, !conditional, switchLabel) + ctLabel(g.switchLabel, switchLabel);
  if (conditional) {
    body += `<span class="uix-iface-tool-info" data-uix-style="hint.info" tabindex="0" role="img" aria-label="Latching help" data-tooltip="${esc(CT_LATCH_HELP)}" style="${px(g.info)}">${icon('info', { size: I.CREATIVE_TOOLS.infoIconSize })}</span>`;
  }
  body += tdButton(g.copy, 'Copy to clipboard', 'ghost', `${what} block: Copy to clipboard`, 'copy')
    + tdButton(g.cancel, 'Cancel', 'outline', `${what} block: Cancel`) + tdButton(g.save, 'Save', 'primary', `${what} block: Save`);
  return item(`${what} block (${g.width} x ${g.height}${conditional ? '; type to re-check the status' : ''})`,
    windowHtml(conditional ? 'conditional-block' : 'command-block', g.width, g.height, conditional ? 'Conditional block' : 'Command block', body,
      { extra: conditional ? ' data-ct-conditional' : '' }));
}

function tickerDialog(theme) {
  const g = I.tickerLayout(tdLine(theme, 'sm'), theme.spacing.base * 9, ctLabelWidth('Timer (ms)'), ctLabelWidth('Active'), ctButtonWidth('Cancel'), ctButtonWidth('Save'));
  const body = ctLabel(g.label, 'Timer (ms)') + numberEditor(g.input, 2000, 'Timer (ms)') + ctSwitch(g.switch, true, 'Active') + ctLabel(g.switchLabel, 'Active')
    + tdButton(g.cancel, 'Cancel', 'outline', 'Ticker: Cancel') + tdButton(g.save, 'Save', 'primary', 'Ticker: Save');
  return item(`Ticker block (${g.width} x ${g.height})`, windowHtml('ticker-block', g.width, g.height, 'Ticker Block', body));
}

function lootRandomizerDialog(theme) {
  const g = I.lootRandomizerLayout(theme.spacing.base * 9, ctButtonWidth('Close'), ctButtonWidth('Save'));
  const total = CT_LOOT.reduce((s, e) => s + (e ? e[2] : 0), 0);
  const slots = CT_LOOT.map((e, i) => slot({ x: g.grid.x + i * I.CREATIVE_TOOLS.slotPitch, y: g.grid.y }, e ? [e[0], e[1]] : null)).join('');
  const chances = CT_LOOT.map((e, i) => numberEditor(g.chances[i], e ? e[2] : '', `Chance ${i + 1}`)).join('');
  const body = inset(g.well) + slots + chances
    + tdButton(g.close, 'Close', 'outline', 'Loot randomizer: Close')
    + text({ ...g.total, y: g.total.y + (g.total.h - tdLine(theme, 'sm')) / 2 }, `<span data-ct-total>Total chance: ${total}%</span>`, { center: true })
    + tdButton(g.save, 'Save', 'primary', 'Loot randomizer: Save');
  return item(`Loot / block randomizer (${g.width} x ${g.height}; type a chance)`,
    windowHtml('loot-randomizer', g.width, g.height, 'Item Loot Randomizer', body, { extra: ' data-ct-loot' }));
}

function stackRandomizerDialog(theme) {
  const label = 'Chance for any loot to appear:';
  const g = I.stackRandomizerLayout(tdLine(theme, 'sm'), theme.spacing.base * 9, ctLabelWidth(label), ctButtonWidth('Close'), ctButtonWidth('Save'));
  const body = ctLabel(g.label, label) + numberEditor(g.input, 35, 'Chance')
    + tdButton(g.close, 'Close', 'outline', 'Stack randomizer: Close') + tdButton(g.save, 'Save', 'primary', 'Stack randomizer: Save');
  return item(`Stack randomizer (${g.width} x ${g.height})`, windowHtml('stack-randomizer', g.width, g.height, 'Item Stack Randomizer', body));
}

function tiledDungeonDialog(theme) {
  const sm = tdLine(theme, 'sm');
  const g = I.tiledDungeonLayout(sm, theme.spacing.base * 9, smLines(CT_TILE_HELP, I.CREATIVE_TOOLS.tileContentWidth) * sm, ctButtonWidth('Close'), ctButtonWidth('Save'));
  const body = ctLabel(g.nameLabel, 'Name') + `<input class="uix-input" style="${px(g.name)}" value="corridor-north" aria-label="Name">`
    + ctLabel(g.targetLabel, 'Target') + `<input class="uix-input" style="${px(g.target)}" value="" disabled aria-label="Target (disabled: the block has none)">`
    + text(g.help, esc(CT_TILE_HELP), { muted: true, style: 'white-space:normal' })
    + tdButton(g.close, 'Close', 'outline', 'Tile constraint: Close') + tdButton(g.save, 'Save', 'primary', 'Tile constraint: Save');
  return item(`Dungeon tile constraint (${g.width} x ${g.height}; Target disabled like vanilla when the block has none)`,
    windowHtml('tile-constraint', g.width, g.height, 'Dungeon Tile Constraint', body));
}

function macroEditorDialog(theme) {
  const T = I.CREATIVE_TOOLS;
  const sm = tdLine(theme, 'sm');
  const ch = theme.spacing.base * 9;
  const g = I.macroEditorLayout(sm, ch, Math.ceil(theme.typography.sizes.base * 1.2), ctInsets(theme), ctButtonWidth('Delete'), ctButtonWidth('Save'));
  const cells = Array.from({ length: T.macroColumns * T.macroRows }, (_, i) => {
    const r = { x: g.grid.x + (i % T.macroColumns) * T.slotPitch, y: g.grid.y + Math.floor(i / T.macroColumns) * T.slotPitch };
    const m = CT_MACROS[i];
    return m ? glyphCell(r, m[0], m[1]).replace('class="uix-slot"', `class="uix-slot${i === 0 ? ' is-selected' : ''}" data-ct-macro="${i}"`)
      : `<div class="uix-slot" style="left:${r.x}px;top:${r.y}px" data-ct-macro="${i}" aria-label="Empty macro slot ${i + 1}"></div>`;
  }).join('');
  const hotkey = `<div class="uix-iface-tool-hotkey" data-uix-style="hotkey.well" tabindex="0" role="button" aria-label="Hotkey (click, then press the combination)" data-ct-hotkey style="${px(g.hotkeyWell)}"><span style="${px({ x: g.hotkeyText.x - g.hotkeyWell.x, y: g.hotkeyText.y - g.hotkeyWell.y, w: g.hotkeyText.w, h: g.hotkeyText.h })}">CTRL + M</span></div>`;
  const body = inset(g.gridWell) + cells
    + ctLabel(g.nameLabel, 'Name') + ctLabel(g.hotkeyLabel, 'Hotkey')
    + `<input class="uix-input" style="${px(g.name)}" value="Morning setup" aria-label="Macro name" data-ct-macro-name>` + hotkey
    + ctLabel(g.commandsLabel, 'Commands') + ctCommands(g, theme, '/time set morning\n/weather setprecip 0\n/gamemode survival')
    + tdButton(g.delete, 'Delete', 'outline', 'Macro editor: Delete') + tdButton(g.save, 'Save', 'primary', 'Macro editor: Save');
  return item(`Macro editor (${g.width} x ${g.height}; click a slot or the hotkey well)`, windowHtml('macro-editor', g.width, g.height, 'Macro Editor', body,
    { extra: ' data-ct-macro-editor' }));
}

function scrollToolModeDialog(theme) {
  const heading = 'WorldEdit Scroll tool mode';
  const line = Math.ceil(theme.typography.sizes.base * theme.typography['line-height']);
  const maxName = Math.max(...CT_SCROLL_MODES.map(([n]) => Math.ceil(measure(n, fonts.name)) + 1));
  const g = I.scrollToolModeLayout(CT_SCROLL_MODES.length, Math.ceil(measure(heading, fonts.name)) + 1, line, maxName, line);
  const cells = CT_SCROLL_MODES.map(([n, glyph], i) => glyphCell({ x: g.grid.x + i * I.CREATIVE_TOOLS.slotPitch, y: g.grid.y }, n, glyph)).join('');
  const body = `<span class="uix-iface-name" style="${px(g.heading)}">${heading}</span>` + cells
    + `<span class="uix-iface-name uix-iface-text--muted uix-iface-text--center" style="${px(g.name)}" data-hover-name data-fallback="${CT_SCROLL_MODES[1][0]}">${CT_SCROLL_MODES[1][0]}</span>`;
  return item(`WorldEdit scroll tool mode (${g.width} x ${g.height}, no title bar; VSCreativeMod)`, windowHtml('we-scrolltool', g.width, g.height, null, body));
}

function confirmAcceptFileDialog(theme) {
  const sm = tdLine(theme, 'sm');
  const g = I.confirmAcceptFileLayout(smLines(CT_ACCEPT_TEXT, I.CREATIVE_TOOLS.acceptTextWidth) * sm, theme.spacing.base * 9, ctButtonWidth('Ignore all files'),
    ctButtonWidth('Accept next 10 files'), ctButtonWidth('Accept file'));
  const body = text(g.text, esc(CT_ACCEPT_TEXT), { style: 'white-space:normal' })
    + tdButton(g.ignore, 'Ignore all files', 'outline', 'File confirmation: Ignore all files')
    + tdButton(g.acceptNext, 'Accept next 10 files', 'secondary', 'File confirmation: Accept next 10 files')
    + tdButton(g.accept, 'Accept file', 'primary', 'File confirmation: Accept file');
  return item(`WorldEdit file confirmation (${g.width} x ${g.height}; VSCreativeMod)`, windowHtml('we-acceptfile', g.width, g.height, 'Please Confirm', body));
}

function creativeToolDialogs(theme) {
  return `<div class="uix-iface-row">${commandEditorDialog(theme, false)}${commandEditorDialog(theme, true)}</div>`
    + `<div class="uix-iface-row">${tickerDialog(theme)}${stackRandomizerDialog(theme)}${tiledDungeonDialog(theme)}</div>`
    + `<div class="uix-iface-row">${lootRandomizerDialog(theme)}${macroEditorDialog(theme)}</div>`
    + `<div class="uix-iface-row">${scrollToolModeDialog(theme)}${confirmAcceptFileDialog(theme)}</div>`;
}

/** Conditional status (typing re-checks: empty = panel, a "[" selector = ok, anything else = error), loot total, macro slots, hotkey capture. */
function wireCreativeTools(root, report) {
  const cond = root.querySelector('[data-ct-conditional]');
  const area = cond?.querySelector('textarea');
  if (area) {
    area.addEventListener('input', () => {
      const v = area.value.trim();
      const msg = !v ? '' : /^(e|isBlock)\[.*\]$/.test(v) ? 'Ok' : 'Unknown selector, expected e[...] or isBlock[...]';
      const status = I.conditionStatus(msg);
      const well = cond.querySelector('[data-ct-status]');
      well.className = `uix-iface-tool-status is-${status}`;
      well.dataset.uixStyle = status === 'none' ? 'panel' : `status.${status}`;
      cond.querySelector('[data-ct-status-icon]').innerHTML = status === 'none' ? '' : icon(status === 'ok' ? 'check-circle' : 'x-circle', { size: I.CREATIVE_TOOLS.statusIconSize });
      cond.querySelector('[data-ct-status-text]').textContent = msg;
    });
  }
  const loot = root.querySelector('[data-ct-loot]');
  if (loot) {
    const inputs = [...loot.querySelectorAll('.uix-numedit input')];
    inputs.forEach((el) => el.addEventListener('input', () => {
      const total = inputs.reduce((s, i) => s + (parseFloat(i.value) || 0), 0);
      loot.querySelector('[data-ct-total]').textContent = `Total chance: ${Math.round(total)}%`;
    }));
  }
  const macro = root.querySelector('[data-ct-macro-editor]');
  if (macro) {
    const cells = [...macro.querySelectorAll('[data-ct-macro]')];
    cells.forEach((cell) => cell.addEventListener('click', () => {
      cells.forEach((c) => c.classList.toggle('is-selected', c === cell));
      const m = CT_MACROS[Number(cell.dataset.ctMacro)];
      macro.querySelector('[data-ct-macro-name]').value = m ? m[0] : '';
      report(`Macro editor: slot ${Number(cell.dataset.ctMacro) + 1}${m ? ` (${m[0]})` : ' (empty)'}`);
    }));
    const hk = macro.querySelector('[data-ct-hotkey]');
    const label = hk?.querySelector('span');
    hk?.addEventListener('click', () => { label.textContent = '?'; hk.focus(); });
    hk?.addEventListener('keydown', (e) => {
      if (label.textContent !== '?' && !label.dataset.capturing) return;
      e.preventDefault();
      label.dataset.capturing = '1';
      const parts = [e.ctrlKey && 'CTRL', e.altKey && 'ALT', e.shiftKey && 'SHIFT'].filter(Boolean);
      if (!['Control', 'Alt', 'Shift'].includes(e.key)) {
        parts.push(e.key.length === 1 ? e.key.toUpperCase() : e.key.toUpperCase());
        delete label.dataset.capturing;
      }
      label.textContent = parts.join(' + ') || '?';
    });
  }
}

// ---------- JSON dialogs, castable vanilla controls, spawner (UixJsonDialogLayout / UixSpawnerLayout / UixVanillaControlLayout; batch 7c) ----------

const JD_TOOLS = [['None', 'x'], ['Move', 'grip'], ['Repeat/Mirror', 'copy'], ['Select', 'mouse-pointer'], ['Paint brush', 'edit'], ['Air brush', 'droplet'],
  ['Line', 'minus'], ['Eraser', 'trash'], ['Flood Fill', 'layers'], ['Raise/Lower', 'chevrons-up-down'], ['Grow/Shrink', 'plus'], ['Erode', 'sliders'],
  ['Import', 'download'], ['Tree', 'leaf'], ['Chisel Brush', 'hammer']];
const JD_CREATURES = [['wolf-eurasian-adult-male', 'Wolf (male)'], ['wolf-eurasian-adult-female', 'Wolf (female)'], ['fox-red-adult-male', 'Fox (male)'],
  ['sheep-mouflon-adult-male', 'Mouflon ram'], ['chicken-rooster', 'Rooster']];
const JD_RANGE_MODES = [['0', 'Ignore player'], ['1', 'Spawn only when player is within minum range'], ['2', 'Spawn only when player is outside maximum range'],
  ['3', 'Spawn only when player is outside minimum range but within maximum range']];
const JD_CLIMATE_MODES = [['0', 'Ignore climate conditions'], ['1', 'Season affected climate conditions'], ['2', 'Worldgen climate values']];
const SP_SPAWN_COUNT = "Spawn 'x' entities, then remove block. Also used when worldgen climate is not suitable. Put 0 for infinite";

/** survival/dialog/tpmanager.json (padding 8) with sample values; Target Location is a dynamicselect. */
const JD_TP = {
  code: 'tpManager', padding: 8, m: 1, rows: [
    { elements: [{ type: 'input', code: 'name', width: 300, label: 'Name', tip: 'Name of this Location', value: 'Riverside outpost' }] },
    { elements: [{ type: 'select', code: 'targetlocation', width: 300, label: 'Target Location', tip: 'Name of the target location',
      options: [['0', 'Copper mine'], ['1', 'Home base'], ['2', 'Spawn'], ['3', 'Village market']], value: '1' }] },
    { elements: [{ type: 'button', code: 'cancel', width: 200, text: 'Cancel' }, { type: 'button', code: 'save', width: 200, text: 'Save' }] },
  ],
};

/** creative/dialog/worldedit-controls.json (padding 8). */
const JD_WE_CONTROLS = {
  code: 'worldedit-controls', padding: 8, m: 1, rows: [
    { elements: [{ type: 'button', code: 'undo', width: 30, icon: 'refresh', tip: 'Undo' }, { type: 'button', code: 'redo', width: 30, icon: 'refresh', tip: 'Redo' },
      { type: 'switch', code: 'std.settingsRsp', width: 60, label: 'RSP:', tip: 'Right Settings Panel visibility', on: false },
      { type: 'select', code: 'std.settingsAxisLock', width: 120, label: 'SAL:', tip: 'Scroll Axis Lock', options: [['0', '-'], ['1', 'X'], ['2', 'Y'], ['3', 'Z'], ['4', 'Horizontal']], value: '0' }] },
    { elements: [{ type: 'numberinput', code: 'std.stepSize', width: 120, label: 'Step:', value: 1 },
      { type: 'select', code: 'std.constrain', width: 150, label: 'Constrain:', tip: 'Constrain worldedit actions to the selection', options: [['None', 'Off'], ['Selection', 'On']], value: 'None' }] },
  ],
};

/** creative/dialog/worldedit-tooloptions-move.json (padding 5, FixedTop at x 330). */
const JD_WE_MOVE = {
  code: 'worldedit-tooloptions-move', padding: 5, m: 1, rows: [
    { elements: [['North', 'N', 40, 10], ['South', 'S', 40, 10], ['East', 'E', 35, 20], ['West', 'W', 40, 0], ['Up', 'U', 24, 13], ['Down', 'D', 30, 0],
      ['Look direction', 'L', 30, 25], ['Preview', 'P', 30, 25], ['Commit', 'C', 30, 35]]
      .map(([tip, t, width, paddingLeft]) => ({ type: 'button', code: tip.toLowerCase(), width, paddingLeft, text: t, tip })) },
    { elements: [{ type: 'select', code: 'std.moveToolOrigin', width: 290, label: 'Origin', options: [['0', 'Selection start'], ['1', 'Selection center'], ['2', 'Player position']], value: '0' },
      { type: 'button', code: 'rotatecw', width: 100, paddingLeft: 10, text: 'Rotate 90°', tip: 'Rotate clockwise' },
      { type: 'button', code: 'rotateccw', width: 100, text: 'Rotate -90°', tip: 'Rotate counter-clockwise' }] },
  ],
};

/** A part of creative/dialog/worldedit-settings.json (size multiplier 0.75, padding 5): heading, dropdowns, switches, sliders. */
const JD_WE_SETTINGS = {
  code: 'worldedit-settings', padding: 5, m: 0.75, rows: [
    { topPadding: 10, bottomPadding: 3, elements: [{ type: 'text', width: 350, text: 'Controls' }] },
    { elements: [{ type: 'select', code: 'flymode', width: 350, label: 'Fly mode', options: [['0', 'Off'], ['1', 'On'], ['2', 'No clip']], value: '1' }] },
    { elements: [{ type: 'switch', code: 'liquidselectable', width: 350, label: 'Liquids selectable', on: true }] },
    { topPadding: 10, bottomPadding: 3, elements: [{ type: 'text', width: 350, text: 'Ambient' }] },
    { elements: [{ type: 'slider', code: 'timeofday', width: 350, label: 'Time of day', min: 0, max: 24, value: 14 }] },
    { elements: [{ type: 'slider', code: 'foglevel', width: 350, label: 'Fog density', min: 0, max: 200, value: 40 }] },
    { elements: [{ type: 'slider', code: 'fogred', width: 350, height: 20, label: 'Fog red', min: 0, max: 255, value: 160 }] },
  ],
};

/** creative/dialog/worldedit-toolbar.json: one column of 15 icon toggle buttons (30 x 518; padding 5). */
const JD_WE_TOOLBAR = {
  code: 'worldedit-toolbar', padding: 5, m: 1, rows: [
    { elements: [{ type: 'toggles', code: 'tooltype', width: 30, height: 518, icons: JD_TOOLS.map(([, g]) => g), tips: JD_TOOLS.map(([n]) => n), value: 4 }] },
  ],
};

const jdKind = (e) => (e.type === 'switch' ? 'switch' : e.type === 'button' && !e.icon ? 'textButton' : e.type === 'toggles' ? 'toggleGroup' : 'control');

/** G11: a toggle / icon button (toggle, toggle.on); momentary buttons only show the pressed look. */
function vToggle(r, { label = '', glyph = '', pressed = false, toggleable = true, name = '', report = '', group = '', index = 0, size = 18 } = {}) {
  const ir = I.toggleIconRect({ x: 0, y: 0, w: r.w, h: r.h });
  const inner = glyph ? `<span class="uix-iface-vtoggle__icon" style="${px(ir)}">${icon(glyph, { size: Math.min(size, ir.w, ir.h) })}</span>` : esc(label);
  return `<button type="button" class="uix-iface-vtoggle" data-uix-style="${toggleable && pressed ? 'toggle.on' : 'toggle'}" style="${px(r)}"`
    + ` aria-label="${esc(name || label)}"${toggleable ? ` aria-pressed="${pressed}"` : ''}${name ? ` data-tooltip="${esc(name)}"` : ''}`
    + `${group ? ` data-vgroup="${esc(group)}" data-vindex="${index}"` : ''}${toggleable && !group ? ' data-vtoggle' : ''} data-report="${esc(report || name || label)}">${inner}</button>`;
}

/** Style class of a drop-down row: only single-select rows have a selected look (check box rows stay neutral). */
const optionStyle = (selected, multi) => (selected && !multi ? 'dropdown.option.selected' : 'dropdown.option');

/** G12: the closed dropdown (dropdown) with its list (dropdown.menu / dropdown.option / dropdown.option.selected); multi = check boxes. */
function vDropDown(r, options, selected, { name = '', multi = false } = {}) {
  const sel = new Set([].concat(selected));
  const names = options.filter(([v]) => sel.has(v)).map(([, n]) => n);
  const value = multi && names.length > 1 ? names.join(', ') : names[0] ?? '';
  const rows = options.map(([v, n]) => `<div class="uix-iface-vdrop__option" data-uix-style="${optionStyle(sel.has(v), multi)}" role="option" aria-selected="${sel.has(v)}" data-value="${esc(v)}">`
    + `${multi ? `<span class="uix-iface-vdrop__check" data-uix-style="${sel.has(v) ? 'checkbox.checked' : 'checkbox'}">${icon('check', { size: 11, stroke: 3 })}</span>` : ''}<span>${esc(n)}</span></div>`).join('');
  return `<div class="uix-iface-vdrop-wrap" style="${px(r)}" data-vdrop${multi ? ' data-multi' : ''} data-name="${esc(name)}">`
    + `<button type="button" class="uix-iface-vdrop" data-uix-style="dropdown" aria-haspopup="listbox" aria-expanded="false" aria-label="${esc(name)}">`
    + `<span class="uix-iface-vdrop__value">${esc(value)}</span><span class="uix-iface-vdrop__chevron">${icon('chevron-down', { size: I.VANILLA_CONTROLS.dropDownChevronSize })}</span></button>`
    + `<div class="uix-iface-vdrop__menu" data-uix-style="dropdown.menu" role="listbox" hidden>${rows}</div></div>`;
}

/** G13: the slider (slider.track, slider.fill, thumb = slider, value bubble = slider.value) over vanilla's mouse range. */
function vSlider(r, value, min, max, { name = '', unit = '', disabled = false, alarm = null } = {}) {
  const V = I.VANILLA_CONTROLS;
  const g = I.sliderControlGeometry({ x: 0, y: 0, w: r.w, h: r.h }, V.sliderPadding, V.sliderHandleWidth, value, min, max, V.sliderTrackHeight, V.sliderThumbSize);
  const wash = alarm !== null ? `<span class="uix-iface-vslider__alarm" data-uix-style="slider.alarm" style="${px({ ...g.track, x: g.track.x + g.track.w * I.sliderFraction(alarm, min, max), w: g.track.w * (1 - I.sliderFraction(alarm, min, max)) })}"></span>` : '';
  return `<div class="uix-iface-vslider${disabled ? ' is-disabled' : ''}" style="${px(r)}" data-vslider data-min="${min}" data-max="${max}" data-unit="${esc(unit)}" data-name="${esc(name)}"`
    + ` role="slider" aria-label="${esc(name)}" aria-valuemin="${min}" aria-valuemax="${max}" aria-valuenow="${value}"${disabled ? ' aria-disabled="true"' : ' tabindex="0"'}>`
    + `<span class="uix-iface-vslider__track" data-uix-style="slider.track" style="${px(g.track)}"></span>${wash}`
    + `<span class="uix-iface-vslider__fill" data-uix-style="slider.fill" style="${px(g.fill)}"></span>`
    + `<span class="uix-iface-vslider__thumb" data-uix-style="slider" style="${px(g.thumb)}"></span>`
    + `<span class="uix-iface-vslider__bubble" data-uix-style="slider.value" style="left:${g.thumbCenterX}px">${value}${esc(unit)}</span></div>`;
}

/** The vanilla switch (tier B restyle) in its square (JSON: 30 x m, spawner 25). */
function vSwitch(r, on, name) {
  const sg = I.legacySwitchGeometry(0, 0, r.w, Math.round(r.w / 6));
  return `<div class="uix-iface-legacy-square" style="${px(r)};position:absolute"><button type="button" class="uix-iface-switch" role="switch" aria-checked="${on}" aria-label="${esc(name)}" data-legacy-switch="${esc(name)}" style="${px(sg.track)};--_u:${sg.unit}"></button></div>`;
}

/** GuiJsonDialog in vanilla's layout and footprint (UixJsonDialogLayout): a card without a title bar. */
function jsonDialog(theme, spec) {
  const m = spec.m;
  const lh = tdLine(theme, 'sm') * m;
  const rows = spec.rows.map((row) => ({
    topPadding: row.topPadding ?? 0, bottomPadding: row.bottomPadding ?? 10,
    elements: row.elements.map((e) => ({ width: e.width, height: e.height ?? 30, paddingLeft: e.paddingLeft ?? 0,
      labelWidth: e.label ? I.jsonLabelWidth(measure(e.label, fonts.sidebarLabel) * m, 1, m) : 0, kind: jdKind(e), toggleCount: e.icons?.length ?? 0 })),
  }));
  const g = I.jsonDialogLayout(rows, m, spec.padding, lh);
  const els = spec.rows.flatMap((row) => row.elements);
  const fontStyle = m !== 1 ? `font-size:calc(var(--uix-text-sm) * ${m})` : '';
  const body = els.map((e, i) => {
    const geo = g.elements[i];
    const n = geo.key;
    const r = geo.control;
    let html = '';
    if (e.label) {
      html += text(geo.label, e.tip ? `<span class="uix-iface-json__tip" data-tooltip="${esc(e.tip)}">${esc(e.label)}</span>` : esc(e.label),
        { style: `white-space:nowrap;${fontStyle}` });
    }
    const report = `${spec.code}: ${e.code}`;
    switch (e.type) {
      case 'input': return html + `<input class="uix-input" style="${px(r)};font-size:var(--uix-text-sm)" value="${esc(e.value)}" aria-label="${esc(e.label)} (input-${n})" data-vreport="${esc(report)}">`;
      case 'numberinput': return html + numberEditor(r, e.value, `${e.label} (numberinput-${n})`);
      case 'switch': return html + vSwitch(r, e.on, `${e.label} (switch-${n})`);
      case 'select': return html + vDropDown(r, e.options, e.value, { name: `${e.label ?? e.code} (dropdown-${n})` });
      case 'slider': return html + vSlider(r, e.value, e.min, e.max, { name: `${e.label} (slider-${n})` });
      case 'text': return html + text(r, esc(e.text), { style: 'font-weight:500;white-space:nowrap' });
      case 'toggles': return html + e.icons.map((glyph, t) => vToggle(geo.toggles[t], { glyph, pressed: t === e.value, name: e.tips[t], group: `${spec.code}-${n}`, index: t,
        report: `${spec.code}: togglebuttons-${n}-${t} (${e.tips[t]})` })).join('');
      case 'button':
        return html + (e.icon ? vToggle(r, { glyph: e.icon, toggleable: false, name: e.tip, report })
          : `<div style="${px(r)};display:flex"${e.tip ? ` data-tooltip="${esc(e.tip)}"` : ''}>${btn(e.text, { variant: 'secondary', size: 'sm', attrs: `data-report="${esc(report)}" style="width:100%;height:100%;padding:0 4px"` })}</div>`);
      default: return html;
    }
  }).join('');
  return { width: g.cardWidth, height: g.cardHeight, html: windowHtml(`json-${spec.code}`, g.cardWidth, g.cardHeight, null, body) };
}

function castableControls() {
  const w = 440;
  const h = 232;
  const icons = [['None', 'x'], ['Move', 'grip'], ['Select', 'mouse-pointer'], ['Paint brush', 'edit'], ['Eraser', 'trash'], ['Flood fill', 'layers']];
  let body = icons.map(([n, glyph], i) => vToggle({ x: 10 + i * 34, y: 10, w: 30, h: 30 }, { glyph, pressed: i === 3, name: n, group: 'g11-tools', index: i,
    report: `Toggle group: ${n} (GetToggleButton("tools-${i}"))` })).join('');
  body += vToggle({ x: 240, y: 10, w: 30, h: 30 }, { glyph: 'refresh', toggleable: false, name: 'Undo', report: 'Icon button: undo (momentary)' })
    + vToggle({ x: 274, y: 10, w: 30, h: 30 }, { glyph: 'refresh', toggleable: false, name: 'Redo', report: 'Icon button: redo (momentary)' })
    + vToggle({ x: 316, y: 10, w: 104, h: 30 }, { label: 'Snap', pressed: false, report: 'Toggle button: Snap' });
  body += vDropDown({ x: 10, y: 54, w: 200, h: 30 }, [['0', 'Fill'], ['1', 'Replace non-air'], ['2', 'Replace air'], ['3', 'Replace selected block']], '1', { name: 'Brush mode (GetDropDown)' })
    + vDropDown({ x: 230, y: 54, w: 200, h: 30 }, JD_CREATURES, ['wolf-eurasian-adult-male', 'wolf-eurasian-adult-female'], { name: 'Entities (multi select)', multi: true });
  body += vSlider({ x: 10, y: 104, w: 420, h: 30 }, 14, 0, 24, { name: 'Time of day (GetSlider)', unit: ' h' })
    + vSlider({ x: 10, y: 154, w: 200, h: 22 }, 60, 0, 100, { name: 'With alarm above 80', unit: '%', alarm: 80 })
    + vSlider({ x: 230, y: 154, w: 200, h: 22 }, 30, 0, 100, { name: 'Disabled', disabled: true });
  return item(`Castable vanilla controls (G11 / G12 / G13, ${w} x ${h})`, windowHtml('castable-controls', w, h, null, body));
}

function spawnerDialog(theme) {
  const sm = tdLine(theme, 'sm');
  const ch = theme.spacing.base * 9;
  const area = Math.max(...['X1', 'Y1', 'Z1', 'X2', 'Y2', 'Z2'].map(ctLabelWidth));
  const climate = Math.max(...['MinRain', 'MaxRain', 'MinTemp', 'MaxTemp'].map(ctLabelWidth));
  const g = I.spawnerLayout(sm, ch, smLines(SP_SPAWN_COUNT, I.SPAWNER.columnWidth) * sm, area, climate, ctButtonWidth('Close'), ctButtonWidth('Save'));
  const areaValues = [-8, 0, -8, 8, 3, 8];
  const climate4 = [['MinRain', 0.2], ['MaxRain', 1], ['MinTemp', -10], ['MaxTemp', 20]];
  let body = ctLabel(g.entitiesLabel, 'Entities to spawn')
    + vDropDown(g.entities, JD_CREATURES, ['wolf-eurasian-adult-male', 'wolf-eurasian-adult-female'], { name: 'Entities to spawn (entityCode)', multi: true })
    + ctLabel(g.areaLabel, 'Spawn area dimensions')
    + ['X1', 'Y1', 'Z1', 'X2', 'Y2', 'Z2'].map((l, i) => ctLabel(g.areaLabels[i], l) + numberEditor(g.areaInputs[i], areaValues[i], l)).join('')
    + ctLabel(g.rangeModeLabel, 'Player range mode') + vDropDown(g.rangeMode, JD_RANGE_MODES, '3', { name: 'Player range mode (playerRangeMode)' })
    + ctLabel(g.minRangeLabel, 'Minimum player range') + numberEditor(g.minRange, 24, 'Minimum player range')
    + ctLabel(g.maxRangeLabel, 'Maximum player range') + numberEditor(g.maxRange, 96, 'Maximum player range')
    + ctLabel(g.climateModeLabel, 'Climate conditions') + vDropDown(g.climateMode, JD_CLIMATE_MODES, '2', { name: 'Climate conditions (climateMode)' })
    + climate4.map(([l, v], i) => ctLabel(g.climateLabels[i], l) + numberEditor(g.climateInputs[i], v, l)).join('');
  body += ctLabel(g.intervalLabel, 'Spawn Interval (ingame hours)') + numberEditor(g.interval, 24, 'Spawn Interval')
    + ctLabel(g.maxEntitiesLabel, 'Max concurrent entities to spawn') + numberEditor(g.maxEntities, 3, 'Max concurrent entities')
    + text(g.spawnCountLabel, esc(SP_SPAWN_COUNT), { style: 'white-space:normal' }) + numberEditor(g.spawnCount, 0, 'Spawn count')
    + vSwitch(g.primerSwitch, false, 'Begin spawning only after being imported (primerSwitch)') + ctLabel(g.primerLabel, 'Begin spawning only after being imported')
    + vSwitch(g.rechargeSwitch, true, 'Slowly recharge (rechargeMode)') + ctLabel(g.rechargeLabel, 'Slowly recharge before spawning more entities')
    + ctLabel(g.maxChargeLabel, 'Max charge') + numberEditor(g.maxCharge, 6, 'Max charge')
    + ctLabel(g.rechargeRateLabel, 'Recharge rate per hour') + numberEditor(g.rechargeRate, 0.25, 'Recharge rate per hour')
    + tdButton(g.close, 'Close', 'outline', 'Spawner: Close') + tdButton(g.save, 'Save', 'primary', 'Spawner: Save');
  return item(`Spawner config (${g.width} x ${g.height}, two columns; approved deviation)`, windowHtml('spawner', g.width, g.height, 'Spawner config', body));
}

function jsonDialogs(theme) {
  const panel = (caption, spec) => {
    const d = jsonDialog(theme, spec);
    return item(`${caption} (${Math.round(d.width)} x ${Math.round(d.height)})`, d.html);
  };
  return `<div class="uix-iface-row">${castableControls()}${panel('Teleporter manager (tpmanager.json)', JD_TP)}${panel('WorldEdit controls', JD_WE_CONTROLS)}</div>`
    + `<div class="uix-iface-row">${panel('WorldEdit move tool options', JD_WE_MOVE)}${panel('WorldEdit settings (part, size x 0.75)', JD_WE_SETTINGS)}${panel('WorldEdit tool bar', JD_WE_TOOLBAR)}</div>`
    + `<div class="uix-iface-row">${spawnerDialog(theme)}</div>`;
}

/** Toggle groups (radio), toggles, dropdown lists (single: pick and close; multi: check), sliders (drag / keys), reports. */
function wireJsonDialogs(root, report) {
  root.querySelectorAll('[data-vgroup]').forEach((b) => b.addEventListener('click', () => {
    root.querySelectorAll(`[data-vgroup="${b.dataset.vgroup}"]`).forEach((o) => {
      const on = o === b;
      o.setAttribute('aria-pressed', String(on));
      o.dataset.uixStyle = on ? 'toggle.on' : 'toggle';
    });
  }));
  root.querySelectorAll('[data-vtoggle]').forEach((b) => b.addEventListener('click', () => {
    const on = b.getAttribute('aria-pressed') !== 'true';
    b.setAttribute('aria-pressed', String(on));
    b.dataset.uixStyle = on ? 'toggle.on' : 'toggle';
  }));
  const closeAll = (except) => root.querySelectorAll('[data-vdrop]').forEach((d) => {
    if (d === except) return;
    d.querySelector('.uix-iface-vdrop__menu').hidden = true;
    d.querySelector('.uix-iface-vdrop').setAttribute('aria-expanded', 'false');
  });
  root.querySelectorAll('[data-vdrop]').forEach((d) => {
    const button = d.querySelector('.uix-iface-vdrop');
    const menu = d.querySelector('.uix-iface-vdrop__menu');
    const multi = d.hasAttribute('data-multi');
    const refresh = () => {
      const names = [...menu.querySelectorAll('[aria-selected="true"]')].map((o) => o.textContent);
      d.querySelector('.uix-iface-vdrop__value').textContent = multi && names.length > 1 ? names.join(', ') : names[0] ?? '';
    };
    button.addEventListener('click', () => {
      const open = menu.hidden;
      closeAll(d);
      menu.hidden = !open;
      button.setAttribute('aria-expanded', String(open));
    });
    menu.addEventListener('click', (e) => {
      const opt = e.target.closest('[data-value]');
      if (!opt) return;
      if (multi) {
        const on = opt.getAttribute('aria-selected') !== 'true';
        opt.setAttribute('aria-selected', String(on));
        opt.querySelector('.uix-iface-vdrop__check').dataset.uixStyle = on ? 'checkbox.checked' : 'checkbox';
      }
      else {
        menu.querySelectorAll('[data-value]').forEach((o) => {
          o.setAttribute('aria-selected', String(o === opt));
          o.dataset.uixStyle = optionStyle(o === opt, multi);
        });
        menu.hidden = true;
        button.setAttribute('aria-expanded', 'false');
      }
      refresh();
      report(`${d.dataset.name}: ${opt.dataset.value}${multi ? ` ${opt.getAttribute('aria-selected') === 'true' ? 'on' : 'off'}` : ''}`);
    });
    d.addEventListener('keydown', (e) => {
      if (e.key === 'Escape' && !menu.hidden) {
        e.stopPropagation();
        menu.hidden = true;
        button.setAttribute('aria-expanded', 'false');
      }
    });
  });
  root.querySelectorAll('[data-vslider]:not(.is-disabled)').forEach((s) => {
    const V = I.VANILLA_CONTROLS;
    const min = Number(s.dataset.min);
    const max = Number(s.dataset.max);
    const set = (value) => {
      const v = Math.min(max, Math.max(min, Math.round(value)));
      const g = I.sliderControlGeometry({ x: 0, y: 0, w: s.offsetWidth, h: s.offsetHeight }, V.sliderPadding, V.sliderHandleWidth, v, min, max, V.sliderTrackHeight, V.sliderThumbSize);
      s.querySelector('.uix-iface-vslider__fill').style.width = `${g.fill.w}px`;
      s.querySelector('.uix-iface-vslider__thumb').style.left = `${g.thumb.x}px`;
      const bubble = s.querySelector('.uix-iface-vslider__bubble');
      bubble.style.left = `${g.thumbCenterX}px`;
      bubble.textContent = `${v}${s.dataset.unit}`;
      if (String(v) !== s.getAttribute('aria-valuenow')) {
        s.setAttribute('aria-valuenow', String(v));
        report(`${s.dataset.name}: ${v}`);
      }
    };
    // Vanilla's mouse range: [x + padding, x + padding + range], range = width - 2 padding - handle / 2.
    const fromPointer = (e) => {
      const box = s.getBoundingClientRect();
      const range = box.width - 2 * V.sliderPadding - V.sliderHandleWidth / 2;
      set(min + (max - min) * Math.min(1, Math.max(0, (e.clientX - box.left - V.sliderPadding) / range)));
    };
    s.addEventListener('pointerdown', (e) => { s.setPointerCapture(e.pointerId); s.classList.add('is-dragging'); fromPointer(e); });
    s.addEventListener('pointermove', (e) => { if (s.hasPointerCapture(e.pointerId)) fromPointer(e); });
    s.addEventListener('pointerup', () => s.classList.remove('is-dragging'));
    s.addEventListener('keydown', (e) => {
      const v = Number(s.getAttribute('aria-valuenow'));
      if (e.key === 'ArrowLeft') set(v - 1);
      else if (e.key === 'ArrowRight') set(v + 1);
    });
  });
}

// Shared with the main-menu settings screen section (js/views/mainmenu-settings.js; imported there, not copied).
export { fonts, item, windowHtml, layoutTitleBar, settingsControl, settingsControlSize, settingsTextHeight, mainMenuBar, MM_SIZES, MM_SIDEBAR, MM_BUTTONS, MM_BUTTON_H, MM_FIT_WIDTH };

export default {
  id: 'interfaces',
  title: 'Interfaces',
  icon: 'panel-top',
  // Title-bar and sidebar layouts are measured with the theme fonts.
  themeDependent: true,
  // Long page: main.js adds the sticky in-view section list (js/section-nav.js).
  sectionNav: true,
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
      + section('Mod machines (UixMixingBowlLayout, A Culinary Artillery)', 'The mixing bowl of A Culinary Artillery, converted natively like the quern: the recipe text in a recipe.preview well ("(Locked)" becomes a badge.info badge, a ratio error turns the well to recipe.preview.error, no text shows the label.muted hint), the empty pot slot shows a faint slot.hint cooking pot (hover: "Cooking container") and the mixing arrow loops. Pick a well, the badge or the hint icon with the Style exporter.',
        `<div class="uix-iface-row">${mixingBowl()}</div><div class="uix-iface-row">${recipePreviewStates()}</div>`)
      + section('Selectors (UixSelectorDialogLayout)', `Tool modes (no title bar; hover a mode for its name) and the recipe selector (hover a recipe). The recipe selector shows at most ${I.SELECTOR_DIALOG.recipeMaxVisibleRows} rows; with more recipes the grid scrolls (mouse wheel over the window, themed scrollbar right of the inset).`,
        `<div class="uix-iface-row">${toolMode(fonts)}${recipeSelector()}${recipeSelector(RECIPE_SCROLL_SAMPLE, `Recipe selector, ${RECIPE_SCROLL_SAMPLE} recipes (${I.SELECTOR_DIALOG.recipeMaxVisibleRows} rows shown, scrolls)`)}</div>`)
      + section('Core windows (UixInventoryDialogLayout / UixCharacterDialogLayout / UixDeathScreenLayout)', `Survival inventory: backpack ${I.INVENTORY_DIALOG.columns} x ${I.INVENTORY_DIALOG.defaultVisibleRows} visible (bag slots excluded) with its scrollbar, crafting grid and output slot. Character window: compact ${I.CHARACTER_DIALOG.tabHeight}px tabs right under the title bar (mod tabs keep their own content, vanilla y 25 lands ${I.CHARACTER_DIALOG.tabsContentGap}px under the tab line), armour + gear columns, player model well ${I.CHARACTER_DIALOG.insetWidth} wide; the stats panel is a ${I.CHARACTER_STATS_DRAWER.width} wide drawer on the window's right edge (shown open and closed; the edge tab toggles it in game and the state is remembered); vanilla's separate Environment window is merged as a strip under the content (MergeEnvironmentPanel: date, temperature, rainfall and mod lines, refreshed every ${I.CHARACTER_ENVIRONMENT.refreshSeconds} s). The window keeps the Character tab's size for every tab: a hosted Character tab (another mod's patched ComposeCharacterTab) sizes it (area at least ${I.CHARACTER_DIALOG.minCharacterTabAreaWidth} x ${I.CHARACTER_DIALOG.minCharacterTabAreaHeight}) and the environment card lines up with its frame; longer tabs scroll inside the content (thumb ${I.CHARACTER_DIALOG.scrollbarOverhang}px into the right padding). With Overhaul lib legacy compat (Combat Overhaul fork, armoryfork) its Character tab is rebuilt natively (ReplaceCombatOverhaulCharacterTab): its armour / misc / gear / belt / backpack slots on one grid in a panel (${I.COMBAT_OVERHAUL_TAB.edgeGap}px from the panel edge on every side, ${I.COMBAT_OVERHAUL_TAB.columnGap}px between columns and around the well, ${I.COMBAT_OVERHAUL_TAB.rowGap}px before the belt / backpack row; hover a gear, belt or backpack slot for its label) and the environment card on the panel's edges (its unfinished Vanity view is not rebuilt). Its Armor tab is rebuilt natively too (ReplaceCombatOverhaulArmorTab): a panel exactly as wide as the content (never a sideways scrollbar) with the attack tier slider (${I.COMBAT_OVERHAUL_ARMOR.minTier}..${I.COMBAT_OVERHAUL_ARMOR.maxTier}) and the mode button, the legends, and one row per body zone (label, Outer / Middle / Skin slots ${I.SLOT_GRID_DIALOG.slotPadding}px apart, ${I.COMBAT_OVERHAUL_ARMOR_TAB.columnGap}px between the columns, the piercing / slashing / blunt stats sharing the rest); taller than the window, it scrolls vertically (a grey slot = unavailable, their tint). Death screen: centred card on the overlay backdrop, ${I.DEATH_SCREEN.preferredOffsetY} below centre when the screen allows.`,
        `<div class="uix-iface-row">${inventoryWindow()}${characterWindow(theme, true)}${characterWindow(theme, false)}${characterHostedWindow(theme, false)}${characterHostedWindow(theme, true)}${characterWideTabWindow(theme)}${combatOverhaulWindow(theme)}${combatOverhaulArmorWindow(theme)}${deathScreen(theme, fonts, CONTENT_WIDTH)}</div>`)
      + section('Settings window (UixSettingsWindowLayout / UixHotkeyInput)', `In-game settings (escape menu → Settings; the main-menu screen stays vanilla): search across all pages, page list ${I.SETTINGS_WINDOW.navWidth}px wide and Back on the left; on the right the restart banner and the rows (section headers; label + short description, the control right-aligned in a ${I.SETTINGS_WINDOW.controlWidth}px column; in game hover a label for the full help). At most ${I.SETTINGS_WINDOW.defaultWidth} × ${I.SETTINGS_WINDOW.defaultHeight} (fits 1280 × 720 at GUI scale 1), shown here for a ${SETTINGS_SCREEN.w} × ${SETTINGS_SCREEN.h} screen. Key fields capture like the game: click, press a combination, release; Escape cancels; a conflict gets a warning border and a note. Preview only: nothing is saved.`,
        `<div class="uix-iface-row">${item('Settings: graphics page (restart banner)', settingsWindow(0, SETTINGS_GRAPHICS, ['Please restart the game for changes to take effect.', 'Changed: Language']))}${item('Settings: controls page (key capture, one conflict)', settingsWindow(2, SETTINGS_CONTROLS, null))}${item('Settings: a BetterMods tab as a native page ("Mods" heading nav.heading, overflow arrows nav.scroll, File select, (?) hint, reset buttons, a JSON error, Save / Revert bar settings.actionbar + settings.status.*)', settingsWindow(12, SETTINGS_MOD, null, { pages: SETTINGS_MOD_PAGES, overflow: true, bar: { status: 'Unsaved changes', kind: 'warning', applies: 'Applies on the next world load', dirty: true } }))}</div>`)
      + section('Text dialogs (UixTextDialogLayout)', `Batch 5: sign / label / block name text (the editor keeps vanilla's box, MaxWidth + ${I.TEXT_DIALOG.editorExtraWidth} x MaxHeight - ${I.TEXT_DIALOG.editorHeightTrim}, so the in-world wrap is unchanged; signs show the held ink), the sign post (labels left of the eight direction inputs), books (page ${I.TEXT_DIALOG.bookPageWidth} wide, ${BOOK_LINES} lines: vanilla's pagination), the journal (entry list + reading window ${I.TEXT_DIALOG.journalPageWidth} x ${I.TEXT_DIALOG.journalPageHeight}) and the confirm dialog (text ${I.TEXT_DIALOG.confirmTextWidth} wide). Buttons only report the click.`,
        textDialogs(theme))
      + section('Survival handbook (UixHandbookLayout / UixFlatListLayout)', `Batch 6a: overview and detail page share one frame (no jump when switching). The category tabs (vanilla hangs them ${I.HANDBOOK.navWidth + 20}px left of the window) are a nav column inside with the group gap after Tutorials, the Pause game switch under them (single player). Overview: search, an item category dropdown (creative inventory tabs of the item pages, sorted by name; only on Everything and Blocks and Items), result count, the themed flat list (vanilla row geometry, ${I.FLAT_LIST.cellHeight} px rows, ${I.FLAT_LIST.cellSpacing} px spacing; rows drawn by the pages themselves), scrollbar, Back / Close Handbook. Detail: the page stays vanilla (VTML, ${I.HANDBOOK.listWidth} px wide, mods' custom pages too) in a well, Back / Overview / Close. List height ${HANDBOOK_LIST_HEIGHT} here (vanilla listHeight ${I.HANDBOOK.defaultListHeight}). EvenBetterHandbook skin (API v2, third window): results in tiers (Tutorials, Title, Components, Text) with a non-clickable ${I.FLAT_LIST_GROUP_CLASS} header row before each tier when two or more have pages or the only one is a search tier (a plain browse has none; not counted in the results), the item category dropdown in its usual place (EvenBetterHandbook's item and mod categories; enabled on Everything, Blocks and Items, Bookmarks and Guides), a search options icon inside the search field (its trailing action, input.action, sliders icon; the text stops short of it) opening the scope menu (Everything / Title / Components / Body, check on the current one), and the index / build status as a muted line in the title bar (label.muted, right-aligned before the Movable switch, ellipsized, updated in place; the count slot reads n results, Loading… while the list is empty and the build runs). Buttons only report the click.`,
        handbookDialogs(theme))
      + section('Creative inventory (UixCreativeInventoryLayout)', `Batch 7a: the category tabs (vanilla hangs them outside the left edge and spills tab ${I.CREATIVE_INVENTORY.vanillaTabsPerColumn + 1}+ into a second column on the right) are a nav column inside the window, in creativetabs.json order with its group gaps; the tabs shrink to fit (min ${I.CREATIVE_INVENTORY.minNavTabHeight}) and the nav scrolls beyond that (mods adding tabs). Search (${I.CREATIVE_INVENTORY.searchWidth} wide) with the result count, the slot grid in its well with the scrollbar; resizable in whole slots (${I.CREATIVE_INVENTORY.minColumns}-${I.CREATIVE_INVENTORY.maxColumns} columns, ${I.CREATIVE_INVENTORY.minVisibleRows}-${I.CREATIVE_INVENTORY.maxVisibleRows} rows; corner grip), remembered per window. Vanilla keys kept (slotgrid, scrollbar, searchbox, searchResults); clicking the grid with a held stack deletes it like vanilla. Display only.`,
        creativeInventory(theme, fonts))
      + section('Creative tool dialogs (UixCreativeToolDialogLayout)', `Batch 7b: the creative / admin tool dialogs on the compact shell with vanilla's element keys and types. Command / conditional / ticker block editors keep vanilla's widths (${I.CREATIVE_TOOLS.commandContentWidth} / ${I.CREATIVE_TOOLS.conditionContentWidth} / ${I.CREATIVE_TOOLS.tickerContentWidth}); the commands text area scrolls in game; the switches are the vanilla element (restyled); the conditional block's syntax status sits in a status.ok / status.error well (empty = panel) and its Latching help is a hint.info icon (hover). The loot / block randomizer has a chance field under each slot; the tile constraint keeps vanilla's ${I.CREATIVE_TOOLS.tileLabelWidth} px label column and a field vanilla disables stays disabled. The macro editor keeps vanilla's hotkey capture (dynamic text) in a hotkey.well. With VSCreativeMod: the WorldEdit scroll tool mode (no title bar) and the file confirmation. Pick a well or the info icon with the Style exporter: it exports the registered class. Clicks only report.`,
        creativeToolDialogs(theme))
      + section('JSON dialogs, castable controls and spawner (UixJsonDialogLayout / UixSpawnerLayout / UixVanillaControlLayout)', `Batch 7c: G11 toggle / icon buttons (toggle, toggle.on; in game vanilla's icon codes such as worldedit/chiselbrush), G12 dropdowns (dropdown, dropdown.menu, dropdown.option, dropdown.option.selected; single and multi select, the list registers for Escape) and G13 sliders (slider.track, slider.fill, thumb = slider, slider.value bubble) are the vanilla element classes in game, so GetToggleButton / GetDropDown / GetSlider and ReloadValues keep working; hit areas stay vanilla's (the slider track spans exactly vanilla's mouse range). The generic JSON dialog (teleporter manager, WorldEdit tool bar / settings / controls / tool options) keeps vanilla's layout, footprint (WorldEdit's panels sit side by side), size multiplier and <code>&lt;type&gt;-&lt;n&gt;</code> keys; no title bar, labels measured in the theme font + ${I.JSON_DIALOG.labelGap}. Only tpManager and worldedit-* convert; other mods' JSON dialogs stay vanilla. The spawner config splits into two ${I.SPAWNER.columnWidth} wide columns (approved). Icons are stand-ins; clicks only report.`,
        jsonDialogs(theme))
      + section('Character creation and barber (UixCharacterCreationLayout)', `Batch 6b: the Skin &amp; Voice / Class tabs (vanilla hangs them above the window) move inside and the title follows the tab; both tabs share one ${I.CHARACTER_CREATION.columnWidth * 2 + I.CHARACTER_CREATION.columnGap * 2 + I.CHARACTER_CREATION.previewWidth + 20} wide frame (vanilla 757). Colour parts are swatch grids (hover for the colour name), dropdown parts arrow pickers (the arrows cycle, the select opens the full list); the column break after Voice pitch is vanilla's colbreak, a column that does not fit grows the window. The model wells keep vanilla's widths (${I.CHARACTER_CREATION.previewWidth} / ${I.CHARACTER_CREATION.classPreviewWidth}: vanilla renders the player at fixed offsets from them). Class tab: arrows around the class name, counter, the vanilla VTML description with #84ff84 / #ff8484 mapped to success / danger and the quote to the focus ring. The barber is compact (one column) with a cost badge on each changed part and vanilla's cost line. Clicks only report.`,
        characterCreationDialogs(theme))
      + section('NPC dialogue (UixNpcDialogueLayout)', `Batch 6c: a ${I.NPC_DIALOGUE.portraitWidth} px portrait column (in game the NPC is rendered live in the well, upper body; name and profession under it, Goodbye at the bottom), the transcript stays vanilla rich text (${I.NPC_DIALOGUE.transcriptWidth} wide well, quest mods' components and inline links keep working) and the player's answer links become numbered answer buttons (keys 1 - ${I.NPC_DIALOGUE.maxNumberedAnswers} still answer; answers given before are muted). After an answer the next transcript starts with it as a muted quote (vanilla clears the transcript). The body keeps ${I.NPC_DIALOGUE.bodyHeight} px: the transcript gives way to the answers (at least ${I.NPC_DIALOGUE.minTranscriptHeight}). Clicks only report.`,
        `<div class="uix-iface-row">${npcDialogue(theme)}</div>`)
      + section('System dialogs (UixSystemDialogLayout)', `Batch 6c: first launch info (no title bar, like vanilla; .firstlaunchinfo), the "host not responding" HUD (top right after 5 s without server packets; vanilla writes the seconds counter every frame), confirm remapping (old saves; the backup switch is the vanilla element, restyled by tier B), story generation failed (scrolling ${I.SYSTEM_DIALOGS.storyTextWidth} x ${I.SYSTEM_DIALOGS.storyTextHeight} well) and the startup log viewer (.errorreporter; vanilla's ${I.SYSTEM_DIALOGS.logTextWidth} x ${I.SYSTEM_DIALOGS.logTextHeight} log). Rich texts keep vanilla VTML in the theme text colour. Clicks only report.`,
        systemDialogs(theme))
      + section('Trader (UixTraderLayout / UixSlotTagLayout)', `Batch 6d: the Local goods / Auction house / Your Auctions tabs (vanilla hangs them above the window) move inside and every tab keeps one ${I.traderPaneWidth() + 20} wide frame (approved: fixed size). Trade slots show a price tag (style classes slot.tag and currency; vanilla shows the price only in the tooltip). The auction list keeps vanilla's ${I.TRADER.cellHeight} px rows ${I.TRADER.cellSpacing} apart with the themed row (auction.cell / auction.cell.selected, item well auction.cell.icon); the min / max price fields stay vanilla number inputs (UixNumberEditor: value left, step halves input.stepper right, wheel / Up / Down step). The search row appears only above the auction count threshold (vanilla). Purchase this item? (delivery switch = the vanilla element, restyled) and Create Auction (duration = select) sit on the compact shell. Pick a tag, a row or a step half with the Style exporter: it exports the registered class. Clicks only report.`,
        traderDialogs(theme))
      + section('Chat (UixChatLayout)', `Batch 6e: the chat keeps vanilla's composers, element keys and types (input, compact scrollbar, tabs, one history per group) so vanilla's key handling (Enter, ↑ / ↓ history, the chatkeydownpre / post events of drunk typing), links and mods keep working; another mod patching the chat keeps it vanilla. Group tabs are chat.tab / chat.tab.active with an unread dot (chat.unread = vanilla's alarm flag, cleared when the tab is opened); the history stays vanilla rich text in the theme text colour (${I.CHAT.tabsHeight} px tabs, history ChatWindowWidth x ChatWindowHeight = .chatsize, ${CHAT_PREVIEW.w} x ${CHAT_PREVIEW.h} here); the input chrome is chat.input (focused: the focus-ring border) with the target group chip chat.input.group at its right end. Unfocused, vanilla fades the chat to 50 %: the backdrop, tabs and input follow, the history does not (vanilla). Pick a tab, the dot, the input or the chip with the Style exporter. Click a tab; type into the input.`,
        chatDialogs(theme))
      + section('Waypoints (UixWaypointDialogLayout)', 'Add / edit waypoint with the same rows as the game; buttons only report the click.',
        `<div class="uix-iface-row">${waypoint(theme, false)}${waypoint(theme, true)}</div>`)
      + section('World map (UixWorldMapSizing / UixMapSidebarLayout)', 'Layer sidebar inside the map: click rows to toggle, the header to collapse; Prospecting shows the ore filter.',
        `<div class="uix-iface-row">${worldMap(fonts, theme)}</div>`)
      + section('Hotbar (UixHotbarStyles / UixHotbarLayout)', `Themed panel, offhand, skill-item gap, 10 slots, slot ${HOTBAR_ACTIVE + 1} active (backpack slots omitted); ${SLOT_GRID.pitch}px pitch.`, hotbar())
      + section('Restyled vanilla elements (global restyle, tier B)', `In game these are REAL vanilla elements (AddShadedDialogBG / AddDialogBG, AddInset, AddVerticalScrollbar, AddCompactVerticalScrollbar, AddSwitch, AddButton / AddSmallButton, AddSlider, AddDropDown, AddToggleButton / AddIconButton, AddTextInput / AddNumberInput / AddTextArea, AddItemSlotGrid) drawn by the RestyleX switches of betteruix-vanilla.json in every unconverted vanilla or mod window; a switch set to false shows vanilla's look. Shaded BG: stroke 5, alpha 0.75. Scrollbars: drag or hover the thumb (it widens; compact ${I.LEGACY_SCROLLBAR.compactThumbWidth} → ${I.LEGACY_SCROLLBAR.compactThumbHoverWidth}px). Switches: off, on, disabled off, disabled on (click to toggle), in vanilla's ${VANILLA_SWITCH.size}px square. Text buttons (RestyleTextButtons): AddButton, AddSmallButton, SetActive(true) and disabled in the button.secondary look over vanilla's bounds, font and text placement; text-only buttons (EnumButtonStyle.None) stay vanilla. Sliders (RestyleSliders): the G13 look (slider.track, slider.fill, slider, slider.value, slider.alarm) over vanilla's mouse range. Dropdowns, toggle / icon buttons and text / number inputs take the UixDropDown, UixToggleButton and UixNumberEditor looks (dropdown, toggle, toggle.on, input, input.stepper; TODO-0208). Slots: plain, mining bag, sturdy mining bag, quiver and gear colours mixed ${SLOT_STYLE.backgroundTintAmount * 100}% into the themed well.`,
        legacyElements(theme))
      + section('HUD (batch 2: global restyle + HUD replacements)', `In game these are REAL vanilla HUD elements drawn through RestyleStatbars / RestyleGameOverlays / RestyleKeyHints / RestyleItemTooltips (UixStatbar is the themed bar for converted windows), and the in-game error / discovery HUDs replaced by ReplaceIngameError / ReplaceIngameDiscovery. Bars keep vanilla bounds: ticks every line interval (max ${I.HUD_STATBAR.maxTicks}), the health bar flashes every ${HUD_REARM_MS / 1000} s with a previous-value ghost, oxygen shows a future value, satiety fills right to left (with the stacked nutrition strip flush under it: ShowNutritionBar, one nutrition.* class per food category; with HydrateOrDiedrate the top third of its fill is that mod's nutrition-deficit strip, still one bar: one track, no divider, the satiety ticks through both parts, RestyleHydrateOrDiedrateDeficitBar, class ${I.HOD_DEFICIT_CLASS}, a ring pulse each time the mod flags a severe deficit; hover the top part for the deficit), the blue bar keeps a mod's own colour (hover for the value). Key chips keep vanilla's exact advance; help lines get a pill. The error toast hides after ${I.INGAME_ERROR.visibleMs / 1000} s (vanilla) and fades over the last ${I.INGAME_ERROR.fadeMs} ms; the discovery text box is re-centred (fixed x ${I.discoveryCenteredX()}). Title cards (CinematicTitleCards, FEAT-0078: the welcome and temporal storm messages) fade in over ${I.TITLE_CARD_TIMING.defaultFadeInSeconds} s rising ${I.TITLE_CARD_TIMING.defaultRiseUnits} px, hold ${I.TITLE_CARD_TIMING.defaultHoldSeconds} s and fade out over ${I.TITLE_CARD_TIMING.defaultFadeOutSeconds} s (queued cards follow after ${I.TITLE_CARD_TIMING.defaultGapSeconds} s); the block is centred at ${Math.round(I.TITLE_CARD_LAYOUT.centerYFraction * 100)} % of the frame height over a soft full-width scrim.`,
        hudElements(theme))
      + section('Main menu welcome screen (UixMainMenuScreenLayout / UixCreditsRoll / UixMainMenuStyles)', `FEAT-0057, only with BetterMods installed and enabled (ReplaceMainMenu = false keeps vanilla). Vanilla GuiElements and Cairo only. Vanilla's brown sidebar panel is gone: the left column (vanilla's ${MM_SIDEBAR} px sidebar width, ${I.MAIN_MENU_SCREEN.padding} px padding) holds only the floating ornate buttons (button.ornate.adventure, Md, ${I.MAIN_MENU_SCREEN.buttonGap} px apart, vertically centred in the window at every size; a click on a button reaches it even inside vanilla's invisible ${I.MAIN_MENU_SCREEN.homeClickBottom} px home-click zone). A ${I.MAIN_MENU_SCREEN.barHeight} px bar (mainmenu.bar) runs edge to edge along the bottom: vanilla's account text inline on the left (mainmenu.footer), vanilla's quote in the middle (home screen only) and the version on the right. Home screen: the transparent logo fills the whole window behind everything (uniform scale, centred, never cropped; static, no motion), vanilla's greeting box sits over it, centred between the window centre and the credits column, ${I.MAIN_MENU_SCREEN.greetingBarGap} px above the bar, with a close button (mainmenu.greeting.close: hides it until the message text changes), translucent (mainmenu.greeting: the theme surface at ${Math.round(I.MAIN_MENU_STYLE.greetingFillAlpha * 100)} %; hidden when it is wider than that space, e.g. 1920 x 1080 at GUI scale 2), and the credits scroll up at ${I.CREDITS_ROLL.scrollSpeed} px/s in a column on the right from the window top down to the bar. <b>Movie credits (FEAT-0057 c6; C# UixCreditsMovieLayout, key ShowMovieCredits, off = the plain list of the game's names):</b> the curated data file the mod ships (BetterUIX/assets/betteruix/config/mainmenu-credits.json, every name of the game's credits screen; missing or invalid in game: the game's own credits in this look; check: node playground/dev/credits-check.mjs) in a ${I.MAIN_MENU_SCREEN.creditsWidth} px column (a ${I.MAIN_MENU_SCREEN.creditsNarrowWidth} px column with each role stacked over its centred names when the wide one would reach the buttons, e.g. 1280 x 720 at GUI scale 2; the review button forces it): title card (mainmenu.credits.title / .subtitle), department headings (mainmenu.credits.heading), rows with the role right-aligned left of a ${CREDITS_MOVIE.gutter} px centred gutter (mainmenu.credits.role) and the name left-aligned right of it (mainmenu.credits.name; names sharing a role stack under it), name-only sections centred, a sub-heading per translator language (mainmenu.credits.subheading), and a linear fade band ${CREDITS_MOVIE.fadeBandRows} name rows tall at both edges, from 100 % to ${Math.round(CREDITS_MOVIE.fadeEdgeAlpha * 100)} % at the edge (CREDITS_MOVIE.fadeBandRows; tune it, scrub the roll or pause it with the controls above the mock). Other screens (Worlds, Settings, Mods; user decision 2026-12-08, key ShowHomeLayerBehindScreens, reverses the earlier "no logo, no credits"): the logo and the scrolling credits keep drawing behind the screen, dimmed by mainmenu.home.scrim (the theme overlay at ${Math.round(I.MAIN_MENU_STYLE.homeScrimAlpha * 100)} %), so its window reads as drawn on top of the home screen (in game a plain draw: no hover, no clicks); the greeting box and the quote stay home-only. Going home (a window's close button, Escape) switches back to the home screen like vanilla's logo click instead of rebuilding the menu (key QuickReturnHome: the background, the sidebar and the Worlds / Settings / Mods state stay); a language, font, mod or mod-profile change still rebuilds it. Worlds opens vanilla's Singleplayer screen with a tab strip (mainmenu.worldtabs panel, mainmenu.worldtab / .active underline tabs) that switches to Multiplayer. Pick a button, credit line, the greeting, the bar, the account text or a tab with the Style exporter.`,
        mainMenuScreens(theme))
      + worldsSection(theme)
      + worldEditSection(theme)
      + mainMenuModsSection(theme)
      + betterModsScreensSection(theme)
      + betterModsWindowsSection(theme)
      + ingameBetterModsSection(theme)
      + loadingScreensSection(theme)
      + pauseMenuSection(theme)
      + mainMenuSettingsSection(theme)
      + mainMenuConfirmSection();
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
    wireSettingsMods(root, report);
    wireCharacterCreation(root, report);
    wireSystemDialogs(root);
    wireRecipeScroll(root);
    wireTrader(root);
    wireCreativeTools(root, report);
    wireJsonDialogs(root, report);
    wireChat(root, report);
    wireMainMenu(root, report);
    wireWorlds(root, report);
    wireWorldEdit(root, report);
    wireMainMenuMods(root, report);
    wireBetterModsScreens(root, report);
    wireBetterModsWindows(root, report);
    wireIngameBetterMods(root, report);
    wireLoadingScreens(root, report);
    wirePauseMenu(root, report);
    wireMainMenuSettings(root, report, () => lastTheme);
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
    // Restyled dev tool editor tabs: select on press like vanilla (one active tab).
    root.addEventListener('pointerdown', (e) => {
      const tab = e.target.closest('[data-devtool-tab]');
      if (!tab) return;
      tab.parentElement.querySelectorAll('[data-devtool-tab]').forEach((t) => {
        const on = t === tab;
        t.setAttribute('aria-selected', String(on));
        t.dataset.uixStyle = on ? 'nav.item.selected' : 'nav.item';
      });
      report(`Dev tool tab: ${tab.dataset.devtoolTab}`);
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
    // HydrateOrDiedrate deficit strip (TODO-0471): one ring pulse per rise of the mod's flag (toggled every 2.5 s), no jitter.
    const pulseBars = [...root.querySelectorAll('[data-hud-pulse]')].map((el) => ({ ring: el.querySelector('.uix-iface-hud-bar__ring'), state: null }));
    const toast = root.querySelector('[data-hud-error]');
    let errorStart = performance.now();
    toast?.addEventListener('click', () => {
      errorStart = performance.now();
      toast.classList.remove('is-shaking');
      void toast.offsetWidth;
      toast.classList.add('is-shaking');
      report('In-game error replayed');
    });
    // Title card (CinematicTitleCards): the one-card timeline (I.titleCardTimeline), looping, restarted on click; motion off snaps.
    const titleCard = root.querySelector('[data-title-card]');
    const titleCardBody = titleCard?.querySelector('.uix-iface-hud-titlecard__card');
    const titleCardRise = titleCard?.querySelector('.uix-iface-hud-titlecard__rise');
    let titleCardStart = performance.now();
    titleCard?.addEventListener('click', () => {
      titleCardStart = performance.now();
      report('Title card replayed');
    });
    // Cinematic overlay (CinematicFadeTransitions / CinematicLetterbox): the showcase demo timeline (I.cinematicDemoTimeline), looping,
    // restarted on click; the bars are LETTERBOX_LAYOUT.heightFraction of the demo frame height (frame-relative); motion off snaps.
    const cinematic = root.querySelector('[data-cinematic]');
    const cinematicFade = cinematic?.querySelector('.uix-iface-hud-cinematic__fade');
    const cinematicBars = cinematic ? [...cinematic.querySelectorAll('.uix-iface-hud-cinematic__bar')] : [];
    let cinematicStart = performance.now();
    cinematic?.addEventListener('click', () => {
      cinematicStart = performance.now();
      report('Fade and letterbox replayed');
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
      const ownerFlag = Math.floor(now / HOD_FLASH_TOGGLE_MS) % 2 === 0;
      for (const b of pulseBars) {
        b.state = I.deficitFlash(b.state, ownerFlag, dt);
        b.ring.style.opacity = b.state.alpha.toFixed(3);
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
      if (cinematicFade) {
        const t = ((now - cinematicStart) / 1000) % I.cinematicDemoCycleSeconds();
        const f = I.cinematicDemoTimeline(t, document.body.dataset.motion !== 'off');
        cinematicFade.style.opacity = f.fade.toFixed(3);
        const bar = I.letterboxBarHeight(HUD_CINEMATIC.h, f.bars);
        cinematicBars.forEach((el) => { el.style.height = `${bar}px`; });
      }
      if (titleCardBody && titleCardRise) {
        const t = ((now - titleCardStart) / 1000) % I.titleCardCycleSeconds();
        const f = I.titleCardTimeline(t, document.body.dataset.motion !== 'off');
        titleCardBody.style.opacity = f.alpha.toFixed(3);
        titleCardRise.style.translate = `0 ${roundHalfUp(f.rise)}px`;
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
