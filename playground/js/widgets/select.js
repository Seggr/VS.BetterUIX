// Select, multi-select, dropdown menu, context menu and content popover.
// Floating parts are cloned from a <template> next to the trigger and shown in the overlay root.

import { icon } from '../icons.js';
import { openFloating } from './overlay.js';

let uid = 0;
const nextId = (p) => `${p}-${++uid}`;
export const status = (el, text) => el.dispatchEvent(new CustomEvent('uix-status', { bubbles: true, detail: text }));

/** Keyboard roving over items inside a floating list; returns helpers. */
function rover(container, itemSel, { onActivate, focusItems = false }) {
  const items = () => [...container.querySelectorAll(itemSel)].filter((n) => n.getAttribute('aria-disabled') !== 'true');
  let active = null;
  const setActive = (n) => {
    container.querySelectorAll('.is-active').forEach((x) => x.classList.remove('is-active'));
    active = n;
    if (!n) return;
    n.classList.add('is-active');
    if (focusItems) n.focus({ preventScroll: true });
    else container.setAttribute('aria-activedescendant', n.id);
    n.scrollIntoView({ block: 'nearest' });
  };
  let typed = '';
  let typedAt = 0;
  container.addEventListener('keydown', (e) => {
    const list = items();
    const i = list.indexOf(active);
    if (e.key === 'ArrowDown') setActive(list[(i + 1) % list.length]);
    else if (e.key === 'ArrowUp') setActive(list[(i - 1 + list.length) % list.length]);
    else if (e.key === 'Home') setActive(list[0]);
    else if (e.key === 'End') setActive(list[list.length - 1]);
    else if ((e.key === 'Enter' || e.key === ' ') && active) onActivate(active, e);
    else if (e.key.length === 1 && /\S/.test(e.key)) {
      const now = performance.now();
      typed = now - typedAt > 700 ? e.key.toLowerCase() : typed + e.key.toLowerCase();
      typedAt = now;
      const hit = list.find((n) => n.textContent.trim().toLowerCase().startsWith(typed));
      if (hit) setActive(hit);
    } else return;
    e.preventDefault();
  });
  container.addEventListener('pointermove', (e) => {
    const n = e.target.closest(itemSel);
    if (n && n !== active && n.getAttribute('aria-disabled') !== 'true') setActive(n);
  });
  container.addEventListener('click', (e) => {
    const n = e.target.closest(itemSel);
    if (n && n.getAttribute('aria-disabled') !== 'true') onActivate(n, e);
  });
  return { setActive, items };
}

function readOptions(root) {
  return [...root.querySelectorAll('.uix-select__options > [data-value]')].map((o) => ({
    value: o.dataset.value,
    label: o.textContent.trim(),
    icon: o.dataset.icon,
    disabled: o.hasAttribute('data-disabled'),
    hint: o.dataset.hint,
  }));
}

function optionHtml(o, selected, id) {
  return `<div class="uix-menu__item" role="option" id="${id}" data-value="${o.value}" aria-selected="${selected}"${o.disabled ? ' aria-disabled="true"' : ''}>
    ${o.icon ? icon(o.icon) : ''}<span>${o.label}</span>${o.hint ? `<span class="uix-menu__shortcut">${o.hint}</span>` : ''}
    ${icon('check', { cls: 'uix-menu__check' })}</div>`;
}

/** Single select (listbox). */
export function initSelect(root) {
  const trigger = root.querySelector('.uix-select__trigger');
  const valueEl = trigger.querySelector('.uix-select__value');
  const options = readOptions(root);
  let value = root.dataset.value ?? null;
  let close = null;

  const render = () => {
    const o = options.find((x) => x.value === value);
    valueEl.textContent = o ? o.label : root.dataset.placeholder || 'Select…';
    valueEl.classList.toggle('is-placeholder', !o);
  };

  const open = () => {
    if (close || trigger.disabled) return;
    const list = document.createElement('div');
    list.className = 'uix-popover uix-listbox uix-menu';
    list.dataset.uixStyle = 'popover'; // UixSelectionStyles.PopoverClass (CL-01 / CL-08)
    list.setAttribute('role', 'listbox');
    list.tabIndex = -1;
    list.id = nextId('listbox');
    list.setAttribute('aria-label', root.dataset.label || 'Options');
    list.innerHTML = options.map((o) => optionHtml(o, o.value === value, nextId('opt'))).join('');
    trigger.setAttribute('aria-expanded', 'true');
    trigger.setAttribute('aria-controls', list.id);
    close = openFloating(list, trigger, {
      placement: 'bottom-start',
      matchWidth: true,
      onClose: () => {
        close = null;
        trigger.setAttribute('aria-expanded', 'false');
      },
    });
    const nav = rover(list, '[role=option]', {
      onActivate: (n) => {
        value = n.dataset.value;
        root.dataset.value = value;
        render();
        close?.('select');
        trigger.focus();
        root.dispatchEvent(new CustomEvent('uix-change', { bubbles: true, detail: { value } }));
        status(root, `${root.dataset.label || 'Select'}: ${n.textContent.trim()}`);
      },
    });
    list.addEventListener('keydown', (e) => { if (e.key === 'Tab') close?.('tab'); });
    list.focus({ preventScroll: true });
    nav.setActive(list.querySelector('[aria-selected=true]') || nav.items()[0]);
  };

  trigger.addEventListener('click', () => (close ? close('toggle') : open()));
  trigger.addEventListener('keydown', (e) => {
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); open(); }
  });
  render();
}

/** Multi-select with removable chips in the trigger. */
export function initMultiSelect(root) {
  const trigger = root.querySelector('.uix-select__trigger');
  const chips = trigger.querySelector('.uix-multiselect__chips');
  const options = readOptions(root);
  const selected = new Set((root.dataset.value || '').split(',').filter(Boolean));
  let close = null;
  let list = null;

  const render = () => {
    chips.innerHTML = options.filter((o) => selected.has(o.value)).map((o) => `
      <span class="uix-chip uix-chip--sm" data-uix-style="chip" data-value="${o.value}">${o.label}
        <span class="uix-chip__remove" role="button" tabindex="0" aria-label="Remove ${o.label}">${icon('x', { size: 12, stroke: 2.5 })}</span>
      </span>`).join('');
    list?.querySelectorAll('[role=option]').forEach((n) => n.setAttribute('aria-selected', String(selected.has(n.dataset.value))));
    root.dataset.value = [...selected].join(',');
  };
  const toggle = (v) => {
    if (selected.has(v)) selected.delete(v); else selected.add(v);
    render();
    root.dispatchEvent(new CustomEvent('uix-change', { bubbles: true, detail: { values: [...selected] } }));
  };

  chips.addEventListener('click', (e) => {
    const rm = e.target.closest('.uix-chip__remove');
    if (!rm) return;
    e.stopPropagation();
    toggle(rm.closest('.uix-chip').dataset.value);
    trigger.focus();
  });
  chips.addEventListener('keydown', (e) => {
    const rm = e.target.closest('.uix-chip__remove');
    if (rm && (e.key === 'Enter' || e.key === ' ' || e.key === 'Backspace' || e.key === 'Delete')) {
      e.preventDefault();
      e.stopPropagation();
      toggle(rm.closest('.uix-chip').dataset.value);
      trigger.focus();
    }
  });

  const open = () => {
    if (close) return;
    list = document.createElement('div');
    list.className = 'uix-popover uix-listbox uix-menu';
    list.dataset.uixStyle = 'popover'; // UixSelectionStyles.PopoverClass (CL-01 / CL-08)
    list.setAttribute('role', 'listbox');
    list.setAttribute('aria-multiselectable', 'true');
    list.tabIndex = -1;
    list.innerHTML = options.map((o) => optionHtml(o, selected.has(o.value), nextId('opt'))).join('');
    trigger.setAttribute('aria-expanded', 'true');
    close = openFloating(list, trigger, {
      placement: 'bottom-start',
      matchWidth: true,
      onClose: () => { close = null; list = null; trigger.setAttribute('aria-expanded', 'false'); },
    });
    const nav = rover(list, '[role=option]', { onActivate: (n) => toggle(n.dataset.value) });
    list.addEventListener('keydown', (e) => { if (e.key === 'Tab') close?.('tab'); });
    list.focus({ preventScroll: true });
    nav.setActive(nav.items()[0]);
  };
  trigger.addEventListener('click', (e) => {
    if (e.target.closest('.uix-chip__remove')) return;
    if (close) close('toggle'); else open();
  });
  trigger.addEventListener('keydown', (e) => {
    if (e.target !== trigger) return;
    if (e.key === 'ArrowDown') { e.preventDefault(); open(); }
    if (e.key === 'Backspace' && selected.size) { toggle([...selected].pop()); }
  });
  render();
}

/** Opens a menu built from a template; items with data-action report via status. */
function openMenu(tpl, anchor, placement, reportTo) {
  const menu = document.createElement('div');
  menu.className = 'uix-popover uix-menu';
  menu.dataset.uixStyle = 'popover'; // UixSelectionStyles.PopoverClass (CL-01 / CL-08)
  menu.setAttribute('role', 'menu');
  menu.appendChild(tpl.content.cloneNode(true));
  menu.querySelectorAll('.uix-menu__item').forEach((n) => {
    if (!n.getAttribute('role')) n.setAttribute('role', 'menuitem');
    n.tabIndex = -1;
  });
  let close = null;
  if (anchor instanceof Element) anchor.setAttribute('aria-expanded', 'true');
  close = openFloating(menu, anchor, {
    placement,
    onClose: () => { if (anchor instanceof Element) anchor.setAttribute('aria-expanded', 'false'); },
  });
  const nav = rover(menu, '.uix-menu__item', {
    focusItems: true,
    onActivate: (n) => {
      if (n.getAttribute('role') === 'menuitemcheckbox') {
        n.setAttribute('aria-checked', String(n.getAttribute('aria-checked') !== 'true'));
        status(reportTo, `${n.textContent.trim()}: ${n.getAttribute('aria-checked') === 'true' ? 'on' : 'off'}`);
        return;
      }
      if (n.getAttribute('role') === 'menuitemradio') {
        menu.querySelectorAll(`[role=menuitemradio][data-group="${n.dataset.group}"]`).forEach((x) => x.setAttribute('aria-checked', 'false'));
        n.setAttribute('aria-checked', 'true');
      }
      close('select');
      if (anchor instanceof Element) anchor.focus();
      status(reportTo, `Menu: ${n.querySelector('span')?.textContent.trim() ?? n.textContent.trim()}`);
    },
  });
  menu.addEventListener('keydown', (e) => { if (e.key === 'Tab') close('tab'); });
  nav.setActive(nav.items()[0]);
  return close;
}

/** Dropdown menu button: button[data-uix=menu] + following <template>. */
export function initMenuButton(btn) {
  const tpl = btn.nextElementSibling;
  btn.setAttribute('aria-haspopup', 'menu');
  btn.setAttribute('aria-expanded', 'false');
  let close = null;
  const open = () => {
    close = openMenu(tpl, btn, btn.dataset.placement || 'bottom-start', btn);
  };
  btn.addEventListener('click', () => {
    if (btn.getAttribute('aria-expanded') === 'true') close?.('toggle');
    else open();
  });
  btn.addEventListener('keydown', (e) => { if (e.key === 'ArrowDown') { e.preventDefault(); open(); } });
}

/** Context menu: element[data-uix=contextmenu] containing a <template>. */
export function initContextMenu(area) {
  const tpl = area.querySelector('template');
  let close = null;
  area.addEventListener('contextmenu', (e) => {
    e.preventDefault();
    close?.('reopen');
    close = openMenu(tpl, { x: e.clientX, y: e.clientY }, 'point', area);
  });
  area.addEventListener('keydown', (e) => {
    if (e.key === 'ContextMenu' || (e.shiftKey && e.key === 'F10')) {
      e.preventDefault();
      const r = area.getBoundingClientRect();
      close = openMenu(tpl, { x: r.left + r.width / 2, y: r.top + r.height / 2 }, 'point', area);
    }
  });
}

/** Content popover: button[data-uix=popover] + following <template>. */
export function initPopover(btn) {
  const tpl = btn.nextElementSibling;
  btn.setAttribute('aria-haspopup', 'dialog');
  btn.setAttribute('aria-expanded', 'false');
  let close = null;
  btn.addEventListener('click', () => {
    if (close) { close('toggle'); return; }
    const pop = document.createElement('div');
    pop.className = 'uix-popover uix-popover--content';
    pop.dataset.uixStyle = 'popover';
    pop.setAttribute('role', 'dialog');
    pop.innerHTML = '<span class="uix-popover__arrow"></span>';
    pop.appendChild(tpl.content.cloneNode(true));
    btn.setAttribute('aria-expanded', 'true');
    close = openFloating(pop, btn, {
      placement: btn.dataset.placement || 'bottom',
      offset: 10,
      onClose: () => { close = null; btn.setAttribute('aria-expanded', 'false'); },
    });
    pop.addEventListener('click', (e) => {
      if (e.target.closest('[data-close]')) { close?.('button'); btn.focus(); }
    });
    // Popover content may contain widgets.
    pop.dispatchEvent(new CustomEvent('uix-mount', { bubbles: true }));
    pop.querySelector('input, button:not([data-close]), [tabindex="0"]')?.focus({ preventScroll: true });
  });
}
