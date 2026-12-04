// Initialises every [data-uix] widget below a root exactly once.

import * as F from './forms.js';
import * as S from './select.js';
import * as N from './nav.js';
import * as D from './data.js';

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
};

export function initWidgets(root) {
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
  root.querySelectorAll('input[type=checkbox][data-indeterminate]').forEach((b) => { b.indeterminate = true; });
  root.querySelectorAll('input[type=checkbox][data-controls]').forEach((b) => {
    if (b.dataset.uixReady) return;
    b.dataset.uixReady = '1';
    F.initCheckAll(b, root);
  });
  if (!root.dataset?.chipsReady && root.querySelector?.('.uix-chip')) {
    root.dataset.chipsReady = '1';
    F.initChips(root);
  }
}
