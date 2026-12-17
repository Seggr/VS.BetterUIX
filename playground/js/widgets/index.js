// Initialises every [data-uix] widget below a root exactly once.

import * as F from './forms.js';
import * as S from './select.js';
import * as N from './nav.js';
import * as D from './data.js';
import * as Sc from './scroll.js';

const INIT = {
  slider: F.initSlider,
  number: F.initNumber,
  search: F.initSearch,
  toggle: F.initToggle,
  'toggle-group': F.initToggleGroup,
  segmented: F.initSegmented,
  select: S.initSelect,
  multiselect: S.initMultiSelect,
  menu: S.initMenuButton,
  contextmenu: S.initContextMenu,
  popover: S.initPopover,
  tabs: N.initTabs,
  accordion: N.initAccordion,
  pagination: N.initPagination,
  stepper: N.initStepper,
  list: D.initList,
  table: D.initTable,
  colorpicker: D.initColorPicker,
  iconpick: D.initIconPicker,
  scrollview: Sc.initScrollView,
};

/**
 * Static demo markup -> registered C# style class (audit CL-08): tags every untagged element of the core views and widgets
 * with the class whose look it demonstrates, so the Style exporter restyles that class instead of exporting custom.*.
 * First matching rule wins; an element that already names a class keeps it. Rules must name registered classes only
 * (UixStyleRegistry, STYLE-GUIDE 13.2).
 */
const TONES = ['info', 'success', 'warning', 'danger'];
const toneOf = (el) => (TONES.includes(el?.dataset?.tone) ? el.dataset.tone : 'info');
export const STYLE_TAG_RULES = [
  ['.uix-badge', (el) => {
    const v = ['primary', 'secondary', 'outline', 'info', 'success', 'warning', 'danger', 'count']
      .find((m) => el.classList.contains(`uix-badge--${m}`));
    return `badge.${v ?? 'primary'}`;
  }],
  ['.uix-alert', (el) => `${el.classList.contains('uix-alert--callout') ? 'callout' : 'alert'}.${toneOf(el)}`],
  ['.uix-progress', () => 'progress.track'],
  ['.uix-progress__bar', (el) => `progress.bar.${toneOf(el.closest('.uix-progress'))}`],
  ['.uix-skeleton', () => 'skeleton'],
  ['.uix-panel', () => 'panel'],
  ['.uix-card', (el) => (el.classList.contains('uix-card--gradient') ? null : el.classList.contains('uix-card--raised') ? 'card.raised' : 'card')],
  ['.uix-menu--static', () => 'menu'],
  ['.uix-popover', () => 'popover'],
  ['.uix-tooltip', () => 'tooltip'],
  ['.uix-toast', () => 'toast'],
  ['.uix-modal-backdrop', () => 'modal.scrim'],
  ['.uix-segmented', () => 'tabs.track'],
  // A pill strip that may overflow carries its track on the viewport between the arrows (the list scrolls inside it).
  ['.uix-tabs--pill:not(.uix-tabs--overflow) .uix-tabs__list, .uix-tabs--pill.uix-tabs--overflow .uix-tabs__viewport', () => 'tabs.track'],
  ['.uix-tabs--pill .uix-tabs__indicator, .uix-segmented__thumb', () => 'tabs.thumb'],
  ['.uix-tabs__indicator', () => 'tabs.indicator'],
  ['.uix-tabs--vertical .uix-tab', (el) => (el.getAttribute('aria-selected') === 'true' ? 'nav.item.selected' : 'nav.item')],
  // Item interaction states (audit ST-01, wave 5): hover / pressed washes of composite controls.
  ['.uix-tabs--pill .uix-tab, .uix-segmented > button', () => 'tabs.segment'],
  ['.uix-tab:not(.uix-tab--vertical)', () => 'tabs.item'],
  ['.uix-accordion__trigger', () => 'accordion.header'],
  ['.uix-list__item', () => 'list.row'],
  ['.uix-table tbody tr', () => 'table.row'],
  // ST-01 remainder (TODO-0272): menu / popup list rows and picker cells.
  ['.uix-menu__item', (el) => (el.classList.contains('uix-menu__item--danger') ? 'menu.item.danger' : 'menu.item')],
  ['.uix-iconpick__item, .uix-choicegrid__cell--glyph', () => 'picker.cell'],
];

export function tagStyleClasses(root) {
  for (const [sel, name] of STYLE_TAG_RULES) {
    const nodes = [...root.querySelectorAll(sel)];
    if (root.matches?.(sel)) nodes.unshift(root);
    for (const el of nodes) {
      if (el.dataset.uixStyle) continue;
      const cls = name(el);
      if (cls) el.dataset.uixStyle = cls;
    }
  }
}

export function initWidgets(root) {
  tagStyleClasses(root);
  const nodes = [...root.querySelectorAll('[data-uix]')];
  if (root.matches?.('[data-uix]')) nodes.unshift(root);
  for (const el of nodes) {
    if (el.dataset.uixReady) continue;
    el.dataset.uixReady = '1';
    const fn = INIT[el.dataset.uix];
    if (!fn) {
      console.warn('Unknown widget', el.dataset.uix, el);
      continue;
    }
    try {
      fn(el, root);
    } catch (err) {
      console.error(`Widget "${el.dataset.uix}" failed`, err, el);
    }
  }
  tagStyleClasses(root); // nodes the widgets just built (segmented thumb, tab indicator ...)
  root.querySelectorAll('input[type=checkbox][data-indeterminate]').forEach((b) => { b.indeterminate = true; });
  root.querySelectorAll('input[type=checkbox][data-controls]').forEach((b) => {
    if (b.dataset.uixReady) return;
    b.dataset.uixReady = '1';
    F.initCheckAll(b, root);
  });
  if (root.dataset && !root.dataset.checkStyleReady) {
    // CL-08: checkbox / radio / switch inputs carry their checked-state class (checkbox <-> checkbox.checked ...); keep it in
    // step with the state so the Style exporter exports the class the element shows (STYLE-GUIDE 14.2 "views that swap state").
    root.dataset.checkStyleReady = '1';
    root.addEventListener('change', (e) => F.syncCheckStyles(e.target, root));
  }
  if (!root.dataset?.chipsReady && root.querySelector?.('.uix-chip')) {
    root.dataset.chipsReady = '1';
    F.initChips(root);
  }
}
