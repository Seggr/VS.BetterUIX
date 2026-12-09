// Mockup kit: HTML-string helpers for the Mockups view (how each not-yet-converted vanilla window looks after its
// tier C conversion). Everything renders at 1:1 game px (unscaled; the stage applies the GUI scale) with the live theme
// CSS variables, so the playground's theme switch restyles every mockup. Classes: the Interfaces view's .uix-iface-*
// (window shell, title bar, inset, scrollbar), the shipped controls (.uix-slot, .uix-btn, .uix-tabs, ...) and the
// .mk-* additions in css/mockups.css (HUD frame, overlays, gap elements). Mockup constants stay local: nothing here is
// synced with C# (the synced constants are only READ from js/interfaces.js and js/inventory.js).
//
// Coordinates: every rect is { x, y, w, h } relative to its container. Window children use window coordinates
// (border included, like the C# rects); HUD elements use SCREEN coordinates (see hud()).

import { btn, esc, icon, select as selectHtml, slider as sliderHtml } from '../_html.js';
import { themeToCssVars } from '../../theme.js';
import { SLOT_GRID, hotbarGeometry } from '../../inventory.js';
import * as I from '../../interfaces.js';

export { esc, icon, I };

/** Inline CSS placing a rect. */
export const px = I.at;
export const rect = (x, y, w, h) => ({ x, y, w, h });

/** Compact shell (UixDialogShellLayout): padding 10, title bar 26, content top 32, inset padding 4. */
export const SHELL = I.DIALOG_SHELL;
export const PITCH = I.SLOT_GRID_DIALOG.pitch;
export const SLOT = SLOT_GRID.slotSize;
/** Default HUD screen: a 1280 x 720 window at GUI scale 1. */
export const SCREEN = { w: 1280, h: 720 };
/** GuiStyle.DialogToScreenPadding (vanilla HUD margin). */
export const SCREEN_PADDING = 10;

/** New BetterUIX elements the conversions need (gaps of the legacy migration rules). Key -> label shown on the card. */
export const GAPS = {
  statbar: 'UixStatbar (flash, line intervals, hide when full, inverted, previous / future value)',
  richtext: 'UixRichText (VTML: links, hotkeys, item stacks, icons, fonts)',
  chatinput: 'UixChatInput (history, tab complete, prefixes)',
  togglebutton: 'UixButton toggled state (ToggleButton, icon toggle groups)',
  flatlist: 'UixFlatList (handbook item grid list)',
  itemslot: 'UixPassiveItemSlot (display-only slot, no background option)',
  itemtooltip: 'UixItemTooltip (GuiElementItemstackInfo: name, preview well, attributes)',
  entitypreview: 'UixEntityPreview (rotatable 3D entity frame)',
  compactscrollbar: 'UixScrollbar compact mode',
  hotkey: 'UixKeyHint (key caps + mouse buttons, WorldInteraction lines)',
  overlay: 'UixHudPanel (AddGameOverlay replacement: translucent HUD surface)',
};

/** Shared sample items (glyph stand-ins for the rendered items). Specs may also pass { name, icon } inline. */
export const ITEMS = {
  stick: { name: 'Stick', icon: 'leaf' },
  flint: { name: 'Flint', icon: 'gem' },
  pickaxe: { name: 'Copper pickaxe', icon: 'pickaxe' },
  axe: { name: 'Copper axe', icon: 'axe' },
  shovel: { name: 'Copper shovel', icon: 'shovel' },
  knife: { name: 'Flint knife', icon: 'sword' },
  hammer: { name: 'Copper hammer', icon: 'hammer' },
  bow: { name: 'Simple bow', icon: 'bow' },
  ingot: { name: 'Copper ingot', icon: 'coin' },
  nugget: { name: 'Native copper nugget', icon: 'gem' },
  cobble: { name: 'Granite cobblestone', icon: 'layers' },
  grain: { name: 'Spelt grain', icon: 'leaf' },
  flour: { name: 'Spelt flour', icon: 'droplet' },
  firewood: { name: 'Firewood', icon: 'flame' },
  charcoal: { name: 'Charcoal', icon: 'moon' },
  torch: { name: 'Torch', icon: 'flame' },
  bone: { name: 'Bone', icon: 'grip' },
  grass: { name: 'Dry grass', icon: 'leaf' },
  meat: { name: 'Raw red meat', icon: 'heart' },
  bread: { name: 'Spelt bread', icon: 'apple' },
  carrot: { name: 'Carrot', icon: 'apple' },
  blueberry: { name: 'Blueberry', icon: 'droplet' },
  pot: { name: 'Cooking pot', icon: 'folder' },
  basket: { name: 'Reed basket', icon: 'folder' },
  shirt: { name: 'Linen shirt', icon: 'user' },
  trousers: { name: 'Linen trousers', icon: 'user' },
  helmet: { name: 'Copper chain helmet', icon: 'shield' },
  chainmail: { name: 'Copper chain body armour', icon: 'shield' },
  gear: { name: 'Temporal gear', icon: 'settings' },
  map: { name: 'Map', icon: 'map' },
  book: { name: 'Book', icon: 'bookmark' },
};

// ---------- theme / measuring ----------

let T = null;
let F = null;
const measureCtx = document.createElement('canvas').getContext('2d');

/** Called by the registry before rendering (and again when the theme changes). */
export function setup(theme) {
  T = theme;
  const v = themeToCssVars(theme);
  const f = (size, role) => `${v[`--uix-weight-${role}`]} ${v[`--uix-text-${size}`]} ${v[`--uix-font-${role}`]}`;
  F = { title: f('lg', 'heading'), label: f('xs', 'body'), sm: f('sm', 'body'), base: f('base', 'body'), xs: theme.typography.sizes.xs };
}

export const theme = () => T;
/** Canvas text width (unscaled px) for a CSS font string; fonts() gives the theme's common ones. */
export function measure(text, font = F.sm) {
  measureCtx.font = font;
  return measureCtx.measureText(text).width;
}
export const fonts = () => F;
/** Line height of a theme text size (xs | sm | base | lg | xl | 2xl), like UixText line boxes. */
export const lineHeight = (size = 'sm') => Math.ceil(T.typography.sizes[size] * T.typography['line-height']);
/** md control height (UixFormMetrics: 9 x spacing base) - inputs, selects, buttons. */
export const controlHeight = () => T.spacing.base * 9;
/** Tab strip height (10 x base + 1 border), as the character window's UixTabs. */
export const tabsHeight = () => T.spacing.base * 10 + 1;

// ---------- window shell ----------

/** Outer size for a content size (compact shell). */
export function shellSize(contentW, contentH, { title = true } = {}) {
  return { w: contentW + 2 * SHELL.padding, h: (title ? SHELL.contentTop : SHELL.padding) + contentH + SHELL.padding };
}

/** Content rect of a window (inside padding, below the title bar). */
export function content(w, h, { title = true } = {}) {
  const top = title ? SHELL.contentTop : SHELL.padding;
  return rect(SHELL.padding, top, w - 2 * SHELL.padding, h - top - SHELL.padding);
}

/**
 * Converted window: UixCard + UixThemedDialogTitleBar (26 high). movable: show the inline Movable switch (vanilla
 * movable dialogs); movableOn: its state; close: close icon. title null = no title bar (tool mode style).
 */
export function win({ w, h, title = null, movable = true, movableOn = false, close = true, barHeight = SHELL.titleBarHeight, body = '', cls = '', style = '' }) {
  return `<div class="uix-iface-window mk-window ${cls}" style="width:${w}px;height:${h}px;${style}">
    ${title !== null ? titleBar(title, w, { barHeight, movable, movableOn, close }) : ''}${body}</div>`;
}

function titleBar(title, width, { barHeight, movable, movableOn, close }) {
  const c = I.closeIconRect(width);
  return `<div class="uix-iface-titlebar" style="width:${width}px;height:${barHeight}px" data-title="${esc(title)}" data-width="${width}" data-bar-height="${barHeight}"${movable ? ' data-movable' : ''}${close ? ' data-closable' : ''}>
    <span class="uix-iface-titlebar__title"></span>
    ${movable ? `<span class="uix-iface-titlebar__label" data-toggle>Movable</span><button type="button" class="uix-iface-switch" role="switch" aria-checked="${movableOn}" aria-label="Movable" data-toggle></button>` : ''}
    ${close ? `<button type="button" class="uix-iface-titlebar__close" data-uix-style="button.close" style="${px(I.closeButtonRect(c))}" aria-label="Close" data-close>${icon('x', { size: 14 })}</button>` : ''}
  </div>`;
}

/** Lays out every title bar under root (title ellipsis + tooltip, Movable label + switch). The registry calls it. */
export function layoutTitleBars(root) {
  root.querySelectorAll('.mk-window > .uix-iface-titlebar[data-title]').forEach((bar) => {
    const width = Number(bar.dataset.width);
    const barHeight = Number(bar.dataset.barHeight);
    const title = bar.dataset.title;
    const titleEl = bar.querySelector('.uix-iface-titlebar__title');
    const label = bar.querySelector('.uix-iface-titlebar__label');
    let maxWidth;
    if (label) {
      const l = I.titleBarSwitchLayout(width, barHeight, Math.ceil(measure(label.textContent, F.label)), Math.ceil(F.xs * 1.2));
      maxWidth = l.titleMaxWidth;
      label.hidden = !l.showLabel;
      label.style.cssText = `left:${l.label.x}px;top:${l.label.y + l.label.h / 2}px`;
      bar.querySelector('.uix-iface-switch').style.cssText = `${px(l.track)};--_u:${l.unit}`;
    } else {
      const right = bar.dataset.closable !== undefined ? I.closeIconRect(width).x : width - SHELL.padding;
      maxWidth = Math.max(0, right - I.TITLE_BAR_SWITCH.titleGap - I.TITLE_BAR.titlePaddingLeft);
    }
    titleEl.textContent = title;
    titleEl.style.cssText = `left:${I.TITLE_BAR.titlePaddingLeft}px;max-width:${maxWidth}px;height:${barHeight - 1}px;line-height:${barHeight - 1}px`;
    if (measure(title, F.title) > maxWidth) titleEl.dataset.tooltip = title;
    else delete titleEl.dataset.tooltip;
  });
}

// ---------- slots ----------

const itemOf = (key) => (typeof key === 'string' ? ITEMS[key] ?? { name: key, icon: 'info' } : key);

/**
 * Item slot at r ({x, y}; 48 square). entry = null | [itemKey | {name, icon}, quantity?, durability 0..1?].
 * opts: cls ('is-selected' | 'is-highlighted' | 'is-hover'), tint (CSS colour mixed into the well), bare (no well:
 * passive slot without background).
 */
export function slot(r, entry, { cls = '', tint = '', bare = false, title = true } = {}) {
  const [key, qty, dur] = entry ?? [];
  const it = key ? itemOf(key) : null;
  const body = it
    ? `<span class="uix-slot__item">${icon(it.icon, { size: 26 })}</span>`
      + (qty > 1 ? `<span class="uix-slot__count">${qty}</span>` : '')
      + (dur !== undefined ? `<span class="uix-slot__durability" style="--d:${dur * 100}%;--h:${Math.round(dur * 120)}"></span>` : '')
    : '';
  const tip = it && title ? ` title="${esc(it.name)}${qty > 1 ? ` x${qty}` : ''}"` : '';
  const style = `left:${r.x}px;top:${r.y}px${tint ? `;--mk-tint:${tint}` : ''}`;
  return `<div class="uix-slot mk-slot${bare ? ' mk-slot--bare' : ''}${tint ? ' mk-slot--tint' : ''} ${cls}" style="${style}"${tip}>${body}</div>`;
}

/** Size of a cols x rows slot grid (51 pitch, 3 padding). */
export const gridSize = (cols, rows) => ({ w: cols * PITCH - I.SLOT_GRID_DIALOG.slotPadding, h: rows * PITCH - I.SLOT_GRID_DIALOG.slotPadding });

/** Slots of a grid at (x, y): entries fill row by row; count (default entries.length) slots; selected = slot index. */
export function slotGrid(x, y, cols, entries, { count = entries.length, selected = -1, cls = '' } = {}) {
  const out = [];
  for (let i = 0; i < count; i++) {
    out.push(slot({ x: x + (i % cols) * PITCH, y: y + Math.floor(i / cols) * PITCH }, entries[i] ?? null, { cls: i === selected ? `is-selected ${cls}` : cls }));
  }
  return out.join('');
}

/**
 * Slot grid inside a UixPanel inset (inset padding 4), optional scrollbar right of the inset (gap 4, width 14).
 * Returns { html, w, h } (outer size incl. scrollbar). scroll: fraction visible (< 1 shows a thumb), position 0..1.
 */
export function slotPanel(x, y, cols, rows, entries, { scroll = null, position = 0, selected = -1 } = {}) {
  const p = SHELL.insetPadding;
  const g = gridSize(cols, rows);
  const box = rect(x, y, g.w + 2 * p, g.h + 2 * p);
  const D = I.SLOT_GRID_DIALOG;
  const bar = scroll !== null ? scrollbar(rect(x + box.w + D.scrollbarGap, y, D.scrollbarWidth, box.h), scroll, position) : '';
  return {
    html: inset(box) + slotGrid(x + p, y + p, cols, entries, { count: cols * rows, selected }) + bar,
    w: box.w + (scroll !== null ? D.scrollbarGap + D.scrollbarWidth : 0),
    h: box.h,
  };
}

// ---------- containers / chrome ----------

/** UixPanel inset well (raised surface 55 %, border 70 %, radius md). */
export const inset = (r, body = '') => `<div class="uix-iface-inset mk-inset" style="${px(r)}">${body}</div>`;

/** Static UixScrollbar in a 14-wide lane r: visible fraction (>= 1: inert track only) and thumb position 0..1. */
export function scrollbar(r, fraction = 1, position = 0, { compact = false } = {}) {
  const w = compact ? I.LEGACY_SCROLLBAR.compactThumbWidth : I.SCROLLBAR.thumbWidth;
  const track = rect(r.x + (r.w - w) / 2, r.y, w, r.h);
  const th = track.h * Math.max(0.05, Math.min(1, fraction));
  const thumb = fraction < 1 ? `<i class="uix-iface-scrollbar__thumb mk-abs" style="${px({ ...track, y: track.y + (track.h - th) * position, h: th })}"></i>` : '';
  return `<i class="uix-iface-scrollbar__track mk-abs" style="${px(track)}"></i>${thumb}`;
}

/** Hairline divider (border 70 %). */
export const divider = (x, y, w) => `<i class="mk-divider" style="left:${x}px;top:${y}px;width:${w}px"></i>`;

/**
 * UixTabs strip at r (r.h = tabsHeight()). With panels (array of HTML, children placed relative to the panel's top-left,
 * the panel starts below the strip) the tabs switch live. vertical: UixNavList-like vertical tabs.
 */
export function tabs(r, names, { active = 0, panels = null, panelHeight = 0, vertical = false } = {}) {
  const list = names.map((n, i) => `<button type="button" class="uix-tab${vertical ? ' uix-tab--vertical' : ''}" role="tab" aria-selected="${i === active}">${esc(n)}</button>`).join('');
  const body = panels ? panels.map((p, i) => `<div class="uix-tabs__panel mk-tabpanel" style="height:${panelHeight}px"${i === active ? '' : ' hidden'}>${p}</div>`).join('') : '';
  return `<div class="uix-tabs uix-iface-tabs mk-tabs${vertical ? ' uix-tabs--vertical' : ''}" data-uix="tabs" style="left:${r.x}px;top:${r.y}px;width:${r.w}px${panels ? '' : `;height:${r.h}px`}"><div class="uix-tabs__list" role="tablist">${list}</div>${body}</div>`;
}

// ---------- controls (placed) ----------

const place = (r, inner, extra = '') => `<div class="mk-place" style="${px(r)}${extra}">${inner}</div>`;

/** UixButton filling r. variant primary | secondary | outline | ghost | danger; size sm | md | lg. */
export function button(r, label, { variant = 'secondary', size = 'md', iconName, disabled = false, report = '' } = {}) {
  return place(r, btn(label, { variant, size, iconName, disabled, attrs: `style="width:100%;height:100%"${report ? ` data-report="${esc(report)}"` : ''}` }));
}

/** UixTextInput filling r. */
export const input = (r, value = '', { placeholder = '', label = 'Text' } = {}) =>
  `<input class="uix-input mk-abs" style="${px(r)}" value="${esc(value)}" placeholder="${esc(placeholder)}" aria-label="${esc(label)}">`;

/** UixTextArea filling r. */
export const textarea = (r, value = '', { label = 'Text' } = {}) =>
  `<textarea class="uix-input mk-abs mk-textarea" style="${px(r)}" aria-label="${esc(label)}">${esc(value)}</textarea>`;

/** UixSwitch row (form switch 36 x 20 + label) at r. */
export const switchRow = (r, label, on = false, { disabled = false } = {}) =>
  place(r, `<label class="uix-check"><input type="checkbox" role="switch" class="uix-switch"${on ? ' checked' : ''}${disabled ? ' disabled' : ''}><span>${esc(label)}</span></label>`);

/** UixCheckbox row at r. */
export const checkbox = (r, label, on = false) =>
  place(r, `<label class="uix-check"><input type="checkbox" class="uix-checkbox"${on ? ' checked' : ''}><span>${esc(label)}</span></label>`);

/** UixSelect at r. options: strings or { value, label }. */
export const dropdown = (r, label, options, value = '') => place({ ...r, h: r.h ?? controlHeight() }, selectHtml({ label, options, value }));

/** UixSlider at r (playground slider widget). */
export const slider = (r, opts) => place(r, sliderHtml(opts));

/** UixProgress at r: fraction 0..1, tone '' | success | warning | danger. */
export const progress = (r, fraction, { tone = '' } = {}) =>
  `<div class="uix-progress mk-abs"${tone ? ` data-tone="${tone}"` : ''} style="${px(r)}"><div class="uix-progress__bar" style="width:${fraction * 100}%"></div></div>`;

/** UixLabel at r: html content; size xs | sm | base | lg | xl; muted, center, right, heading, medium, nowrap, color. */
export function text(r, html, { size = 'sm', muted = false, center = false, right = false, heading = false, medium = false, nowrap = false, color = '', style = '' } = {}) {
  const cls = ['mk-text', muted && 'mk-text--muted', center && 'mk-text--center', right && 'mk-text--right', heading && 'mk-text--heading', medium && 'mk-text--medium', nowrap && 'mk-text--nowrap'].filter(Boolean).join(' ');
  return `<p class="${cls}" style="left:${r.x}px;top:${r.y}px;width:${r.w}px${r.h ? `;height:${r.h}px` : ''};font-size:var(--uix-text-${size})${color ? `;color:${color}` : ''};${style}">${html}</p>`;
}

/** Key cap (inline). */
export const kbd = (label) => `<kbd class="mk-kbd">${esc(label)}</kbd>`;

/** Mouse button glyph (inline): which = left | right | middle | wheel. */
export function mouse(which = 'right') {
  const hl = { left: '<path d="M12 4.5h-0.5A4.5 4.5 0 0 0 7 9v2h5z" class="mk-mouse__hl"/>', right: '<path d="M12 4.5h.5A4.5 4.5 0 0 1 17 9v2h-5z" class="mk-mouse__hl"/>', middle: '<rect x="11" y="6.5" width="2" height="4" rx="1" class="mk-mouse__hl"/>', wheel: '<rect x="11" y="6.5" width="2" height="4" rx="1" class="mk-mouse__hl"/>' }[which] ?? '';
  return `<svg class="mk-mouse" viewBox="0 0 24 24" width="18" height="18" aria-label="${which} mouse button">${hl}<rect x="7" y="4.5" width="10" height="15" rx="5" fill="none" stroke="currentColor" stroke-width="1.6"/><path d="M7 11h10M12 4.5V11" stroke="currentColor" stroke-width="1.6"/></svg>`;
}

/** Inline item chip for rich text (icon + name), like VTML <itemstack>. */
export const itemChip = (key) => { const it = itemOf(key); return `<span class="mk-itemchip">${icon(it.icon, { size: 14 })}${esc(it.name)}</span>`; };

/** GAP richtext: a rich text block at r (VTML stand-in: <a>, kbd(), mouse(), itemChip(), <strong>, <br>). */
export const richText = (r, html, { size = 'sm' } = {}) => `<div class="mk-rich mk-abs" style="${px(r)};font-size:var(--uix-text-${size})">${html}</div>`;

/** GAP entitypreview: an entity / player model frame (UixPanel well + a figure stand-in + rotate hint). */
export const entityPreview = (r, label = 'Player model') =>
  `<div class="uix-iface-inset mk-entity mk-abs" style="${px(r)}"><span class="mk-entity__figure">${icon('user', { size: Math.round(Math.min(r.w, r.h) * 0.55), stroke: 1.2 })}</span><span class="mk-entity__label">${esc(label)} - drag to rotate</span></div>`;

/** Mouse pointer glyph whose tip is at (x, y). */
export const cursor = (x, y) => `<svg class="mk-cursor" style="left:${x}px;top:${y}px" viewBox="0 0 16 22" width="16" height="22" aria-hidden="true"><path d="M1 1v17l4.5-4.2 3 6.7 2.8-1.2-3-6.6H14z" fill="#fff" stroke="#000" stroke-width="1.2" stroke-linejoin="round"/></svg>`;

/** Generic UixTooltip bubble at (x, y). */
export const hoverText = (x, y, html, { maxWidth = 260 } = {}) => `<div class="uix-tooltip mk-tooltip" style="left:${x}px;top:${y}px;max-width:${maxWidth}px">${html}</div>`;

// ---------- gap elements ----------

/** Theme-mapped stat bar colours (HealthBarColor / FoodBarColor / OxygenBarColor -> theme tokens). */
export const STAT_COLORS = {
  health: 'var(--uix-color-danger)',
  satiety: 'color-mix(in srgb, var(--uix-color-warning) 70%, var(--uix-color-success))',
  oxygen: 'color-mix(in srgb, var(--uix-color-focus-ring) 55%, white)',
  boss: 'var(--uix-color-danger)',
  xp: 'var(--uix-color-warning)',
};

/**
 * GAP statbar (GuiElementStatbar parity): r (vanilla bounds, 10 high on the HUD), value / max, color (STAT_COLORS key or
 * CSS colour), lineInterval (tick every N, max 50 ticks), flash (low-value pulse), inverted (fills right to left),
 * prev (previous value ghost after damage), future (regeneration target), valueText (hover text, default "v / max").
 */
export function statbar(r, { value, max, color = 'health', lineInterval = 10, flash = false, inverted = false, prev = null, future = null, valueText = null } = {}) {
  const c = STAT_COLORS[color] ?? color;
  const f = (v) => Math.max(0, Math.min(1, v / max));
  const ticks = Math.max(1, Math.min(50, Math.floor(max / lineInterval)));
  const side = inverted ? 'right' : 'left';
  const seg = (cls, from, to) => `<i class="${cls}" style="${side}:${from * 100}%;width:${(to - from) * 100}%"></i>`;
  const parts = [
    prev !== null && prev > value ? seg('mk-statbar__prev', f(value), f(prev)) : '',
    seg('mk-statbar__fill', 0, f(value)),
    future !== null && future > value ? seg('mk-statbar__future', f(value), f(future)) : '',
    `<i class="mk-statbar__ticks" style="--n:${ticks}${inverted ? ';transform:scaleX(-1)' : ''}"></i>`,
    `<span class="mk-statbar__value">${esc(valueText ?? `${fmt(value)} / ${fmt(max)}`)}</span>`,
  ];
  return `<div class="mk-statbar${flash ? ' is-flash' : ''}" style="${px(r)};--_c:${c}" title="${esc(valueText ?? `${fmt(value)} / ${fmt(max)}`)}">${parts.join('')}</div>`;
}

const fmt = (v) => (Number.isInteger(v) ? String(v) : v.toFixed(1));

/**
 * GAP itemtooltip (GuiElementItemstackInfo): box at (x, y), width <= 415 (BoxWidth), padding 10; bold name, a 104 x 104
 * preview well (passive item slot, item at 2.5 x) under the name (MarginTop 24), description lines right of it.
 * lines: HTML strings (one per line; '' = blank line).
 */
export function itemTooltip(x, y, { item, lines = [], width = 415 } = {}) {
  const it = itemOf(item);
  return `<div class="mk-itemtip" style="left:${x}px;top:${y}px;max-width:${width}px">
    <p class="mk-itemtip__name">${esc(it.name)}</p>
    <div class="mk-itemtip__body"><div class="mk-itemtip__well">${icon(it.icon, { size: 64, stroke: 1.4 })}</div>
    <div class="mk-itemtip__lines">${lines.map((l) => `<p>${l || '&nbsp;'}</p>`).join('')}</div></div></div>`;
}

/** GAP overlay: HUD panel (AddGameOverlay replacement) at r (h optional: auto). Children are absolutely placed unless flow. */
export const overlay = (r, body, { flow = false, cls = '', style = '' } = {}) =>
  `<div class="mk-overlay${flow ? ' mk-overlay--flow' : ''} ${cls}" style="left:${r.x}px;top:${r.y}px${r.w ? `;width:${r.w}px` : ''}${r.h ? `;height:${r.h}px` : ''};${style}">${body}</div>`;

// ---------- HUD frame ----------

/**
 * Screen-anchored rect (EnumDialogArea + fixed alignment offset, like ElementBounds): area LeftTop | CenterTop |
 * RightTop | LeftMiddle | CenterMiddle | RightMiddle | LeftBottom | CenterBottom | RightBottom; offsets add (+y = down).
 */
export function anchor(area, w, h, offX = 0, offY = 0, screen = SCREEN) {
  const hx = area.startsWith('Left') ? 0 : area.startsWith('Right') ? screen.w - w : (screen.w - w) / 2;
  const vy = area.endsWith('Top') ? 0 : area.endsWith('Bottom') ? screen.h - h : (screen.h - h) / 2;
  return rect(Math.round(hx + offX), Math.round(vy + offY), w, h);
}

/**
 * HUD frame: a dim game-scene placeholder of the screen (default 1280 x 720) showing only the view rect (screen px).
 * body uses SCREEN coordinates. crosshair: draw the centre crosshair. caption: small top-left label. scene: '' (land)
 * | 'water' (underwater tint).
 */
export function hud({ body, view = null, screen = SCREEN, crosshair = false, caption = '', scene = '' }) {
  const v = view ?? rect(0, 0, screen.w, screen.h);
  return `<div class="mk-hud" style="width:${v.w}px;height:${v.h}px">
    <div class="mk-hud__screen" style="left:${-v.x}px;top:${-v.y}px;width:${screen.w}px;height:${screen.h}px">
      <div class="mk-hud__scene${scene ? ` mk-hud__scene--${scene}` : ''}"></div>${body}${crosshair ? `<i class="mk-hud__crosshair" style="left:${screen.w / 2}px;top:${screen.h / 2}px"></i>` : ''}
    </div>${caption ? `<span class="mk-hud__caption">${esc(caption)}</span>` : ''}</div>`;
}

/**
 * The converted hotbar (UixHotbarStyles) where HudHotbar puts it: 850 x 80 bar CenterBottom +5, slots 10 below its top;
 * offhand + 10 hotbar slots + 4 backpack slots. For context in bottom HUD crops.
 */
export function hotbar({ screen = SCREEN, entries = [], selected = 2, offhand = null, backpack = [] } = {}) {
  const g = hotbarGeometry({ withBackpack: true });
  const bar = anchor('CenterBottom', 850, 80, 0, 5, screen);
  const left = bar.x + 10 - 6;
  const top = bar.y + 10 - 6;
  const at = (r) => ({ x: r.x, y: r.y });
  const slots = [slot(at(g.offhand), offhand)]
    .concat(g.hotbar.map((r, i) => slot(at(r), entries[i] ?? null, { cls: i === selected ? 'is-selected' : '' })))
    .concat(g.backpack.map((r, i) => slot(at(r), backpack[i] ?? null)));
  return `<div class="uix-hotbar mk-abs" style="left:${left}px;top:${top}px;width:${g.panel.w}px;height:${g.panel.h}px">${slots.join('')}</div>`;
}
