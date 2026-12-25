// World map layer sidebar hover: concept render (default export: array of specs; `export const css`, prefix ms-).
// APPROVED 2026-12-25: "New, see-through". Built in C# (map.sidebar.row, UixMapSidebarStyles) and in css/controls.css, which draws
// that column here. Same problem as the drop-down rows (dropdown-hover.js, whose sheet helpers this module uses).
//
// - Before: the wash was plain surface-raised, the colour of the panel. This module draws it itself, independent of controls.css.
// - New, opaque (not chosen): rowFills(theme).hover, the fill of the drop-down rows (surface-raised mixed 15 % to white).
// - New, see-through: white at 15 % alpha (rowFills(theme).wash). On an opaque panel that is the very same colour, and over a map it
//   stays 15 % lighter than whatever the panel shows. In both, muted text (the header title, layers that are off) turns to text.
//
// The GAME draws the panel (fill, border, shadow) at MAP_SIDEBAR.panelOpacity over the map, then wash, check box and text on it at
// full opacity (WorldMapSidebarPatch.RenderThemed). So an opaque wash does not let the map through while the panel does: on a light
// map the panel gets lighter, the wash does not, and the two meet.
//
// Held down: a press toggles the layer at once (OnMouseDown > SetValue), so the held row already shows its new state; only the check
// box has a pressed look (UixItemStates.Pressed: fill darkened 20 %, 1 px down), the wash stays the hover wash. The header has none.

import * as K from './kit.js';
import * as C from '../../color.js';
import * as I from '../../interfaces.js';
import { rowFills } from '../../theme.js';
import { css as sheetCss, legend, presetLabel, ratio, SHIPPED, themed, THEMES } from './dropdown-hover.js';

const { esc, icon, px, rect } = K;
const SB = I.MAP_SIDEBAR;

/** The width of the playground's five layers: they all fit the game's minimum. */
const WIDTH = I.sidebarWidth(0, 0);

const VARIANTS = {
  before: { title: 'Before', text: 'The colour under the mouse was the panel colour.' },
  a: { title: 'New, opaque', text: 'The same fill as the drop-down rows. Muted text turns bright under the mouse.' },
  c: { title: 'New, see-through (approved)', text: 'The same colour as a see-through layer: it follows the map like the panel does.' },
};

/** Rows: [name, on, state, legend]. A real sidebar has one row under the mouse at most. */
const STATES = [
  ['Players', true, '', 'On'],
  ['Waypoints', true, 'is-hover', 'On, mouse on it'],
  ['Creatures', false, '', 'Off'],
  ['Translocators', false, 'is-hover', 'Off, mouse on it'],
  ['Prospecting', true, 'is-hover is-held', 'On, button held'],
  ['Oceans', false, 'is-hover is-held', 'Off, button held'],
];
const LAYERS = [['Players', true, ''], ['Creatures', false, 'is-hover'], ['Waypoints', true, ''], ['Prospecting', false, ''], ['Translocators', false, '']];

/** UixMapLayerSidebar without extras; positions from the panel's outer edge, like the game's. */
function sidebar(v, rows, { header = '', collapsed = false } = {}) {
  const w = WIDTH;
  const h = I.sidebarRowsHeight(rows.length, collapsed);
  const inner = (y, height) => px(rect(SB.padding / 2, y, w - SB.padding, height));
  const body = collapsed ? '' : rows.map(([name, on, state], i) => `<div class="uix-iface-sidebar__row ms-row ${state}" role="checkbox" aria-checked="${on}" style="${inner(I.sidebarRowTop(i), SB.rowHeight)}"><span class="uix-iface-sidebar__check" data-uix-style="${on ? 'checkbox.checked' : 'checkbox'}">${icon('check', { size: SB.checkSize - 2, stroke: 2 })}</span><span>${esc(name)}</span></div>`).join('');
  const real = v === 'c'; // controls.css draws the panel and the hover
  return `<div class="ms-side${real ? ' uix-iface-sidebar' : ''}" data-v="${v}" style="${px(rect(SB.inset, SB.inset, w, h))}">${real ? '' : '<i class="ms-panel"></i>'}
    <div class="uix-iface-sidebar__header ms-row ms-header ${header}" style="${inner(SB.padding, SB.headerHeight)}"><span>Map layers</span>${icon(collapsed ? 'chevron-down' : 'chevron-up', { size: SB.chevronSize })}</div>${body}</div>`;
}

// ---------- contrast ----------

/** The playground's map ground (.uix-iface-map), opaque. */
const playgroundMap = (theme) => C.mix(C.parseHex(theme.colors.background), C.parseHex(theme.colors.success), 0.28);

/** What the game shows on an opaque map colour (the panel's flat colour, without its 2 % lighter top). */
function shown(theme, v, map) {
  const raised = C.parseHex(theme.colors['surface-raised']);
  const panel = C.flatten(C.withAlpha(raised, SB.panelOpacity), map);
  const hover = { before: raised, a: rowFills(theme).hover, c: C.flatten(rowFills(theme).wash, panel) }[v];
  const text = C.parseHex(theme.colors.text);
  const muted = C.parseHex(theme.colors['text-muted']);
  return { panel, hover, hoverText: v === 'before' ? muted : text, muted };
}

function figures(id, v, map) {
  const s = shown(THEMES[id], v, map);
  const rows = [
    ['Mouse on it against the panel', C.contrastRatio(s.hover, s.panel)],
    ['Text of an off layer, mouse on it', C.contrastRatio(s.hoverText, s.hover)],
  ];
  return `<dl class="dh-figures">${rows.map(([k, n]) => `<dt>${k}</dt><dd>${ratio(n)}</dd>`).join('')}</dl>`;
}

// ---------- all states ----------

/** The playground's map picture (interfaces.js worldMap), in a frame of w x h. */
const terrain = (w, h, body) => `<div class="uix-iface-map ms-map" style="width:${w}px;height:${h}px"><i class="uix-iface-map__hill" style="left:58%;top:8%;width:60%;height:34%"></i><i class="uix-iface-map__water" style="left:-12%;top:62%;width:80%;height:30%"></i>${body}</div>`;

function column(id, v) {
  const h = I.sidebarRowsHeight(STATES.length, false) + 2 * SB.inset;
  const headerHeight = I.sidebarRowsHeight(0, true) + 2 * SB.inset;
  const w = WIDTH + 2 * SB.inset + 24;
  return `<section class="dh-col"><h5>${VARIANTS[v].title}</h5><p>${VARIANTS[v].text}</p>
    <div class="dh-pair">${terrain(w, h, sidebar(v, STATES))}<div class="ms-legend"><p style="height:${SB.headerHeight}px;line-height:${SB.headerHeight}px">Header</p>${legend(STATES.map((s) => s[3]), SB.rowHeight + SB.rowGap)}</div></div>
    <div class="dh-pair ms-second">${terrain(w, headerHeight, sidebar(v, [], { header: 'is-hover', collapsed: true }))}<div class="ms-legend"><p style="height:${SB.headerHeight}px;line-height:${SB.headerHeight}px">Header, mouse on it</p></div></div>
    ${figures(id, v, playgroundMap(THEMES[id]))}</section>`;
}

const themeSheet = (id) => themed(id, 'dh-sheet', () => `<h4>${esc(presetLabel(id))}</h4><div class="dh-cols">${['before', 'c'].map((v) => column(id, v)).join('')}</div>`);

// ---------- over a light and a dark map ----------

/** Ground colours of the game's map (ChunkMapLayer.hexColorsByCode; hill shading and unexplored land left out). */
const GROUNDS = [
  { title: 'Light: ice and snow', color: '#E0E0C0', patches: ['#CCC890', '#C4A468'] },
  { title: 'Plain land', color: '#AC8858', patches: ['#98844C', '#CCC890'] },
  { title: 'Dark: ink lines, dense', color: '#483018', patches: ['#98844C', '#856844'] },
];

function ground({ color, patches }, v) {
  const h = I.sidebarRowsHeight(LAYERS.length, false) + 2 * SB.inset;
  const w = 338;
  const hovered = LAYERS.findIndex((l) => l[2]);
  return `<div class="ms-map ms-ground" style="width:${w}px;height:${h}px;background:${color}"><i style="left:206px;top:-20px;width:190px;height:96px;background:${patches[0]}"></i><i style="left:228px;top:104px;width:86px;height:58px;background:${patches[1]}"></i>${sidebar(v, LAYERS)}${K.cursor(SB.inset + 122, SB.inset + I.sidebarRowTop(hovered) + 10)}</div>`;
}

const mapSheet = (id) => themed(id, 'dh-sheet', () => `<h4>${esc(presetLabel(id))} <small>the mouse is on "Creatures", which is off</small></h4><div class="dh-cols">${Object.keys(VARIANTS).map((v) => `<section class="dh-col"><h5>${VARIANTS[v].title}</h5><p>${VARIANTS[v].text}</p>
  ${GROUNDS.map((g) => `<h6>${g.title}</h6>${ground(g, v)}${figures(id, v, C.parseHex(g.color))}`).join('')}</section>`).join('')}</div>`);

// ---------- specs ----------

const spec = { vanilla: 'GuiDialogWorldMap tabs', priority: 'P2', difficulty: 'S', controls: ['UixMapLayerSidebar'] };

export default [
  ...SHIPPED.map((id) => ({ ...spec, id: `ms-${id}`, title: `Map layer sidebar: ${presetLabel(id)}`, render: () => themeSheet(id), note: 'Over the playground\'s map picture. A layer switches as soon as the button goes down; while it is held, only the check box looks pressed.' })),
  { ...spec, id: 'ms-maps', title: 'Map layer sidebar over a light and a dark map', render: () => mapSheet('default'), note: 'Ground colours of the game\'s map. The panel is slightly see-through; the hover fill of the first two columns is not.' },
];

export const css = `${sheetCss}
.ms-map { position: relative; flex: none; overflow: hidden; border-radius: var(--uix-radius-md); }
.ms-map > i { position: absolute; }
.ms-ground > i { border-radius: 45%; }
.ms-second { margin-top: 10px; }
.ms-legend { padding-top: ${SB.inset + SB.padding}px; }
.dh-sheet .ms-legend > p { margin: 0 0 ${SB.rowGap}px; color: var(--uix-color-text-muted); }
/* The approved column is controls.css (.uix-iface-sidebar) alone. The other two draw their panel and hover here. */
.ms-side { position: absolute; }
.ms-panel { position: absolute; inset: 0; box-sizing: border-box; opacity: ${SB.panelOpacity}; border-radius: var(--uix-radius-md); border: 1px solid var(--uix-color-border); box-shadow: var(--uix-elevation-2); background: linear-gradient(180deg, color-mix(in srgb, var(--uix-color-surface-raised), white 2%), var(--uix-color-surface-raised)) border-box; }
.ms-row { position: absolute; box-sizing: border-box; pointer-events: none; }
.ms-header > .uix-icon { color: var(--uix-color-text-muted); }
.ms-header.is-hover > .uix-icon { color: var(--uix-color-text); }
.ms-side[data-v="before"] .ms-row.is-hover { background: var(--uix-color-surface-raised); color: var(--uix-color-text-muted); }
.ms-side[data-v="before"] .ms-row.is-hover[aria-checked="true"] { color: var(--uix-color-text); }
.ms-side[data-v="a"] .ms-row.is-hover { background: var(--uix-row-hover); color: var(--uix-color-text); }
/* checkbox / checkbox.checked: hover and pressed. */
.ms-row.is-hover:not([aria-checked="true"]) .uix-iface-sidebar__check { border-color: var(--uix-color-focus-ring); }
.ms-row.is-held .uix-iface-sidebar__check { translate: 0 1px; }
.ms-row.is-held:not([aria-checked="true"]) .uix-iface-sidebar__check { background: color-mix(in srgb, color-mix(in srgb, var(--uix-color-background) 80%, black) 60%, transparent); }
.ms-row.is-held[aria-checked="true"] .uix-iface-sidebar__check { background: color-mix(in srgb, var(--uix-color-primary) 80%, black); box-shadow: none; }
`;
