import { esc, header, icon, section } from './_html.js';
import {
  CHOICE_GRID, HOTBAR_LAYOUT, SLOT_CLASS, SLOT_GRID, SLOT_SELECTED_CLASS, SLOT_STATES, SLOT_STYLE, SLOT_TINTED_CLASS, VANILLA_UI_SWITCHES, WAYPOINT_CELLS, choiceColumns,
  hotbarGeometry,
} from '../inventory.js';

// Same sample as the showcase's InventoryView (slot ids 0-based; icons are stand-ins for the rendered items).
const SAMPLE_SLOTS = 16;
const SAMPLE_COLUMNS = 8;
const HIGHLIGHTED_SLOT = 3;
const ACTIVE_SLOT = 5;
const TINTED_SLOT = 7;
const TINT_HEX = '#8a5a2b';
// Vanilla slot colours: bag item attribute backpack.slotBgColor (survival itemtypes/wearable/bag) and the character
// window's gear-slot hint (GuiDialogCharacter, while holding a wearable).
const BAG_TINTS = [
  ['Sturdy mining bag', '#74ffca'],
  ['Mining bag', '#c2ffe8'],
  ['Quiver', '#b3975b'],
  ['Gear slot hint', '#5fbed4'],
];
const HOTBAR_ACTIVE = 2;

const SAMPLES = {
  0: { name: 'Stick', icon: 'leaf', qty: 24 },
  1: { name: 'Flint', icon: 'gem', qty: 7 },
  2: { name: 'Copper pickaxe', icon: 'pickaxe', qty: 1, dur: 0.4 },
  3: { name: 'Copper felling axe', icon: 'axe', qty: 1, dur: 0.8 },
  4: { name: 'Copper ingot', icon: 'coin', qty: 5 },
  5: { name: 'Granite cobblestone', icon: 'layers', qty: 32 },
  8: { name: 'Flint knife', icon: 'sword', qty: 1, dur: 0.15 },
};

const SWATCHES = ['#e6194b', '#f58231', '#ffe119', '#bfef45', '#3cb44b', '#42d4f4', '#4363d8', '#911eb4', '#f032e6', '#a9a9a9', '#ffffff', '#000000'];
const SWATCH_SELECTED = 6;

// Waypoint icon names (the game draws its own "wp…" icons) with playground stand-in glyphs.
const WAYPOINT_ICONS = [
  ['circle', 'info'], ['home', 'home'], ['cave', 'moon'], ['pick', 'pickaxe'], ['rocks', 'gem'], ['ruins', 'layers'],
  ['star1', 'star'], ['star2', 'sun'], ['trader', 'coin'], ['vessel', 'droplet'], ['bee', 'bell'], ['ladder', 'list'], ['spiral', 'refresh'],
];
const ICON_SELECTED = 1;

const pascal = (k) => k[0].toUpperCase() + k.slice(1);
const pct = (x) => `${Math.round(x * 100)}%`;

/**
 * One slot: optional item stand-in, stack count (> 1) and vanilla durability bar (< 1). tint = the slot's own colour
 * (ItemSlot.HexBackgroundColor): a .uix-slot__tint overlay carrying the slot.tinted style class (exportable).
 */
function slot(id, { cls = '', style = '', tint = null } = {}) {
  const item = SAMPLES[id];
  const overlay = tint ? `<span class="uix-slot__tint" data-uix-style="${SLOT_TINTED_CLASS}"></span>` : '';
  if (tint) {
    cls = `${cls} uix-slot--tinted`.trim();
    style = `${style ? `${style};` : ''}--slot-tint:${tint}`;
  }
  const body = overlay + (item
    ? `<span class="uix-slot__item">${icon(item.icon, { size: 26 })}</span>`
      + (item.qty > 1 ? `<span class="uix-slot__count">${item.qty}</span>` : '')
      + (item.dur !== undefined ? `<span class="uix-slot__durability" style="--d:${item.dur * 100}%;--h:${Math.round(item.dur * 120)}"></span>` : '')
    : '');
  const title = item ? ` title="${esc(item.name)}${item.qty > 1 ? ` ×${item.qty}` : ''}"` : '';
  // Frame class (exportable): slot, or slot.selected for the selected state (UixSlotStyles.ResolveRegistered).
  const frameClass = /is-selected/.test(cls) ? SLOT_SELECTED_CLASS : SLOT_CLASS;
  return `<div class="uix-slot ${cls}" data-uix-style="${frameClass}"${style ? ` style="${style}"` : ''}${title}>${body}</div>`;
}

function slotGrid() {
  const cells = Array.from({ length: SAMPLE_SLOTS }, (_, i) => slot(i, {
    cls: i === ACTIVE_SLOT ? 'is-selected' : i === HIGHLIGHTED_SLOT ? 'is-highlighted' : '',
    tint: i === TINTED_SLOT ? TINT_HEX : null,
  }));
  return `<div class="uix-slotgrid" style="--cols:${SAMPLE_COLUMNS}" aria-label="Sample inventory">${cells.join('')}</div>`;
}

const STATE_CLASSES = { normal: '', hover: 'is-hover', highlighted: 'is-highlighted', selected: 'is-selected' };

function slotStates() {
  return `<div class="uix-slot-states">${SLOT_STATES.map((s) => `<figure>${slot(-1, { cls: STATE_CLASSES[s] })}<figcaption>${pascal(s)}</figcaption></figure>`).join('')}</div>`;
}

/** Vanilla bag colours (slotBgColor) on themed wells, each in every slot state; one row of items in the sturdy mining bag. */
function slotTints() {
  const rows = BAG_TINTS.map(([name, hex]) => `<figure><div class="uix-slot-states">${SLOT_STATES.map((s, i) => slot(i === 0 ? 1 : -1, { cls: STATE_CLASSES[s], tint: hex })).join('')}</div><figcaption>${esc(name)} <code>${hex}</code></figcaption></figure>`);
  return `<div class="pg-stack">${rows.join('')}</div>`;
}

function hotbar() {
  const g = hotbarGeometry();
  const at = (r) => `left:${r.x}px;top:${r.y}px`;
  const slots = [slot(-1, { style: at(g.offhand) })]
    .concat(g.hotbar.map((r, i) => slot(i, { cls: i === HOTBAR_ACTIVE ? 'is-selected' : '', style: at(r) })));
  return `<div style="overflow-x:auto;padding:8px 0 16px"><div class="uix-hotbar" style="width:${g.panel.w}px;height:${g.panel.h}px">${slots.join('')}</div></div>`;
}

function choiceGrid(kind) {
  const swatch = kind === 'color';
  const cell = swatch ? WAYPOINT_CELLS.colorCell : WAYPOINT_CELLS.iconCell;
  const gap = swatch ? WAYPOINT_CELLS.colorGap : WAYPOINT_CELLS.iconGap;
  const items = swatch ? SWATCHES : WAYPOINT_ICONS;
  const selected = swatch ? SWATCH_SELECTED : ICON_SELECTED;
  const cells = items.map((it, i) => {
    const checked = i === selected;
    const label = swatch ? it : it[0];
    const inner = swatch ? '' : icon(it[1], { size: cell - 2 * CHOICE_GRID.glyphInset });
    return `<button type="button" class="uix-choicegrid__cell uix-choicegrid__cell--${swatch ? 'swatch' : 'glyph'}" role="radio" aria-checked="${checked}" tabindex="${checked ? 0 : -1}" aria-label="${esc(label)}" title="${esc(label)}" data-value="${esc(label)}"${swatch ? ` style="--_c:${it}"` : ''}>${inner}</button>`;
  });
  return `<div class="uix-choicegrid" role="radiogroup" aria-label="${swatch ? 'Colour' : 'Icon'}" data-choice="${swatch ? 'Colour' : 'Icon'}" style="--_cell:${cell}px;--_gap:${gap}px">${cells.join('')}</div>`;
}

function vanillaSwitches() {
  return `<dl class="uix-kv">${Object.entries(VANILLA_UI_SWITCHES).map(([k, v]) => `<dt>${pascal(k)}</dt><dd>${v} (default; the showcase shows the live value and whether the patch applied)</dd>`).join('')}</dl>`;
}

/** Keyboard + click behaviour of a .uix-choicegrid (UixChoiceGrid: arrows / Home / End move, Enter / Space / click choose). */
export function wireChoiceGrid(grid, report) {
  const cells = () => [...grid.querySelectorAll('.uix-choicegrid__cell')];
  const choose = (cell) => {
    if (cell.getAttribute('aria-checked') === 'true') return;
    cells().forEach((c) => { c.setAttribute('aria-checked', String(c === cell)); });
    report(`${grid.dataset.choice}: ${cell.dataset.value}`);
  };
  const focusCell = (cell) => {
    cells().forEach((c) => { c.tabIndex = c === cell ? 0 : -1; });
    cell.focus();
  };
  grid.addEventListener('click', (e) => {
    const cell = e.target.closest('.uix-choicegrid__cell');
    if (cell) { focusCell(cell); choose(cell); }
  });
  grid.addEventListener('keydown', (e) => {
    const list = cells();
    const i = list.indexOf(document.activeElement);
    if (i < 0) return;
    const cs = getComputedStyle(grid);
    const width = grid.clientWidth - parseFloat(cs.paddingLeft) - parseFloat(cs.paddingRight);
    const cols = choiceColumns(width, parseFloat(cs.getPropertyValue('--_cell')), parseFloat(cs.getPropertyValue('--_gap')));
    const move = { ArrowRight: 1, ArrowLeft: -1, ArrowDown: cols, ArrowUp: -cols }[e.key];
    let next = -1;
    if (move !== undefined) next = Math.min(list.length - 1, Math.max(0, i + move));
    else if (e.key === 'Home') next = 0;
    else if (e.key === 'End') next = list.length - 1;
    else if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); choose(list[i]); return; }
    if (next < 0) return;
    e.preventDefault();
    focusCell(list[next]);
  });
}

export default {
  id: 'inventory',
  title: 'Inventory',
  icon: 'pickaxe',
  themeDependent: true,
  render({ theme }) {
    const g = hotbarGeometry();
    return header('Inventory', 'The vanilla-replacement controls (DES-0010): UixItemSlotGrid frames, the themed hotbar and UixChoiceGrid. Geometry and the slot style recipe live in <code>js/inventory.js</code> (synced with C#).')
      + section('Item slot grid (UixItemSlotGrid)', `Display-only sample inventory: ${SAMPLE_SLOTS} slots, ${SAMPLE_COLUMNS} columns, ${SLOT_GRID.slotSize}px slots + ${SLOT_GRID.slotPadding}px padding = ${SLOT_GRID.pitch}px pitch. Slot ${HIGHLIGHTED_SLOT + 1} highlighted, slot ${ACTIVE_SLOT + 1} active (selected), slot ${TINTED_SLOT + 1} tinted by its background colour <code>${TINT_HEX}</code> (UixSlotStyles.Tint). Hover any slot.`, slotGrid())
      + section(`Slot frame states (style classes ${SLOT_CLASS} / ${SLOT_SELECTED_CLASS})`, `Forced states; priority selected &gt; highlighted &gt; hover &gt; normal. Borders: border / text-muted / primary (2px) / focus-ring (2px). Class <code>${SLOT_CLASS}</code>: normal, hover, active = highlighted; <code>${SLOT_SELECTED_CLASS}</code>: the selected frame. The same frames draw BetterUIX slot grids and, with RestyleSlotGrids, vanilla and mod slot grids. Export a slot to restyle its class.`, slotStates())
      + section(`Bag-tinted slots (style class ${SLOT_TINTED_CLASS})`, `A slot with its own colour (ItemSlot.HexBackgroundColor: bags, quiver, gear hint) keeps the themed well; the colour is composited over the fill at ${pct(SLOT_STYLE.backgroundTintAmount)} plus a ${SLOT_STYLE.tintBorderWidth}px accent over the border at ${pct(SLOT_STYLE.tintBorderAmount)} (hover ${pct(SLOT_STYLE.tintHoverBorderAmount)}; highlighted / selected keep their emphasis border). States per row: normal, hover, highlighted, selected. Export the <code>.uix-slot__tint</code> overlay to restyle <code>${SLOT_TINTED_CLASS}</code>: only its fill / border alpha (strengths) and border width are used, the colour comes from each slot.`, slotTints())
      + section('Hotbar (UixHotbarStyles / UixHotbarLayout)', `Static preview: offhand, ${g.offhandGap}px skill-item gap, ${HOTBAR_LAYOUT.hotbarSlotCount} slots, slot ${HOTBAR_ACTIVE + 1} active; panel = raised surface, radius lg, elevation 3, ${HOTBAR_LAYOUT.panelPadding}px padding. Backpack slots omitted (they sit at the far right of the ${HOTBAR_LAYOUT.vanillaBarWidth}px bar).`, hotbar())
      + section('Choice grid (UixChoiceGrid)', 'Colour swatches (22px, gap 6) and glyphs (30px, gap 4) like the waypoint dialogs. Arrows move, Home / End jump, Enter / Space / click choose. Glyphs here are stand-ins for the game\'s waypoint icons.',
        `<div class="pg-grid-2"><div class="pg-stack"><span class="uix-field__label">Colour</span>${choiceGrid('color')}</div><div class="pg-stack"><span class="uix-field__label">Icon</span>${choiceGrid('icon')}</div></div>`)
      + section('Vanilla UI replacement (betteruix-vanilla.json)', 'Read at game start from ModConfig; edit the file and restart to change.', vanillaSwitches());
  },
  mount(root) {
    const report = (text) => root.dispatchEvent(new CustomEvent('uix-status', { bubbles: true, detail: `Last clicked: ${text}` }));
    root.querySelectorAll('.uix-choicegrid').forEach((g) => wireChoiceGrid(g, report));
  },
};
