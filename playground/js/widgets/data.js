// Selectable list, sortable table, colour picker, icon list picker.

import { icon, ICON_NAMES } from '../icons.js';
import * as C from '../color.js';
import { COLOR_KEYS } from '../theme.js';
import { status } from './select.js';

const clamp01 = (v) => Math.min(Math.max(v, 0), 1);

/** Listbox with roving focus. data-multiple for multi-select. */
export function initList(list) {
  const multiple = list.hasAttribute('data-multiple');
  list.setAttribute('role', 'listbox');
  if (multiple) list.setAttribute('aria-multiselectable', 'true');
  const items = () => [...list.querySelectorAll('.uix-list__item')].filter((n) => n.getAttribute('aria-disabled') !== 'true');
  const all = [...list.querySelectorAll('.uix-list__item')];
  all.forEach((n) => {
    n.setAttribute('role', 'option');
    if (!n.hasAttribute('aria-selected')) n.setAttribute('aria-selected', 'false');
    n.tabIndex = -1;
  });
  (all.find((n) => n.getAttribute('aria-selected') === 'true') || items()[0]).tabIndex = 0;

  const choose = (n) => {
    if (multiple) n.setAttribute('aria-selected', String(n.getAttribute('aria-selected') !== 'true'));
    else all.forEach((x) => x.setAttribute('aria-selected', String(x === n)));
    status(list, `Selected: ${n.querySelector('.uix-list__title')?.textContent ?? n.textContent.trim()}`);
  };
  const focus = (n) => {
    all.forEach((x) => { x.tabIndex = x === n ? 0 : -1; });
    n.focus();
  };
  list.addEventListener('click', (e) => {
    const n = e.target.closest('.uix-list__item');
    if (!n || n.getAttribute('aria-disabled') === 'true') return;
    focus(n);
    choose(n);
  });
  list.addEventListener('keydown', (e) => {
    const its = items();
    const i = its.indexOf(document.activeElement);
    if (i < 0) return;
    if (e.key === 'ArrowDown') focus(its[Math.min(i + 1, its.length - 1)]);
    else if (e.key === 'ArrowUp') focus(its[Math.max(i - 1, 0)]);
    else if (e.key === 'Home') focus(its[0]);
    else if (e.key === 'End') focus(its[its.length - 1]);
    else if (e.key === 'Enter' || e.key === ' ') choose(its[i]);
    else return;
    e.preventDefault();
  });
}

/** Sortable table: th[data-type="num"|"text"] become sort buttons; cells may carry data-sort. */
export function initTable(table) {
  const ths = [...table.querySelectorAll('thead th')];
  const tbody = table.tBodies[0];
  ths.forEach((th, col) => {
    if (th.hasAttribute('data-nosort')) return;
    const label = th.textContent.trim();
    th.innerHTML = `<button type="button">${label}${icon('chevrons-up-down', { size: 14 })}</button>`;
    th.setAttribute('aria-sort', th.getAttribute('aria-sort') || 'none');
    th.querySelector('button').addEventListener('click', () => {
      const dir = th.getAttribute('aria-sort') === 'ascending' ? 'descending' : 'ascending';
      ths.forEach((h) => {
        if (h.hasAttribute('aria-sort')) h.setAttribute('aria-sort', 'none');
        const ic = h.querySelector('button .uix-icon');
        if (ic) ic.outerHTML = icon('chevrons-up-down', { size: 14 });
      });
      th.setAttribute('aria-sort', dir);
      th.querySelector('button .uix-icon').outerHTML = icon(dir === 'ascending' ? 'arrow-up' : 'arrow-down', { size: 14 });
      const num = th.dataset.type === 'num';
      const key = (tr) => {
        const td = tr.cells[col];
        const raw = td.dataset.sort ?? td.textContent.trim();
        return num ? Number(raw) : raw.toLowerCase();
      };
      const rows = [...tbody.rows].sort((a, b) => {
        const ka = key(a);
        const kb = key(b);
        const r = num ? ka - kb : ka.localeCompare(kb);
        return dir === 'ascending' ? r : -r;
      });
      tbody.append(...rows);
      status(table, `Sorted by ${label} (${dir})`);
    });
  });
}

/** HSV + alpha colour picker. data-value="#rrggbb[aa]". Emits uix-change { hex }. */
export function initColorPicker(root) {
  const start = C.tryParseHex(root.dataset.value || '#6366f1') ?? C.parseHex('#6366f1');
  let { h, s, v } = C.rgbToHsv(start);
  let a = start.a;
  root.innerHTML = `
    <div class="uix-colorpicker__area" tabindex="0" role="slider" aria-label="Saturation and brightness"><span class="uix-colorpicker__handle"></span></div>
    <div class="uix-colorpicker__bar uix-colorpicker__bar--hue" tabindex="0" role="slider" aria-label="Hue" aria-valuemin="0" aria-valuemax="360"><span class="uix-colorpicker__handle"></span></div>
    <div class="uix-colorpicker__bar uix-colorpicker__bar--alpha" tabindex="0" role="slider" aria-label="Alpha" aria-valuemin="0" aria-valuemax="100"><span class="uix-colorpicker__handle"></span></div>
    <div class="uix-colorpicker__row">
      <span class="uix-colorpicker__preview"></span>
      <input class="uix-input uix-input--sm uix-colorpicker__hex" spellcheck="false" aria-label="Hex colour">
    </div>
    <div class="uix-swatches" role="group" aria-label="Theme colours"></div>`;
  const area = root.querySelector('.uix-colorpicker__area');
  const hue = root.querySelector('.uix-colorpicker__bar--hue');
  const alpha = root.querySelector('.uix-colorpicker__bar--alpha');
  const hex = root.querySelector('.uix-colorpicker__hex');
  const swatches = root.querySelector('.uix-swatches');

  const current = () => ({ ...C.hsvToRgb(h, s, v), a });
  const render = (fromInput = false) => {
    const c = current();
    const css = C.toCss(c);
    root.style.setProperty('--_hue', String(h));
    root.style.setProperty('--_color', css);
    root.style.setProperty('--_rgb', C.toHex6(c));
    const [ah, hh, alh] = [area, hue, alpha].map((n) => n.querySelector('.uix-colorpicker__handle'));
    ah.style.left = `${s * 100}%`;
    ah.style.top = `${(1 - v) * 100}%`;
    ah.style.background = C.toHex6(c);
    hh.style.left = `${(h / 360) * 100}%`;
    hh.style.background = `hsl(${h} 100% 50%)`;
    alh.style.left = `${a * 100}%`;
    hue.setAttribute('aria-valuenow', String(Math.round(h)));
    alpha.setAttribute('aria-valuenow', String(Math.round(a * 100)));
    area.setAttribute('aria-valuetext', `saturation ${Math.round(s * 100)}%, brightness ${Math.round(v * 100)}%`);
    if (!fromInput) hex.value = C.toHex(c);
    hex.classList.remove('is-invalid');
    hex.removeAttribute('aria-invalid');
    root.dataset.value = C.toHex(c);
    root.dispatchEvent(new CustomEvent('uix-change', { bubbles: true, detail: { hex: C.toHex(c) } }));
  };

  const drag = (el, apply) => {
    el.addEventListener('pointerdown', (e) => {
      if (e.button !== 0) return;
      e.preventDefault();
      el.focus({ preventScroll: true });
      el.setPointerCapture(e.pointerId);
      const at = (ev) => {
        const r = el.getBoundingClientRect();
        apply(clamp01((ev.clientX - r.left) / r.width), clamp01((ev.clientY - r.top) / r.height));
        render();
      };
      at(e);
      const up = () => { el.removeEventListener('pointermove', at); el.removeEventListener('pointerup', up); };
      el.addEventListener('pointermove', at);
      el.addEventListener('pointerup', up);
    });
  };
  drag(area, (x, y) => { s = x; v = 1 - y; });
  drag(hue, (x) => { h = x * 360; });
  drag(alpha, (x) => { a = Math.round(x * 255) / 255; });

  const keys = (el, fn) => el.addEventListener('keydown', (e) => {
    const step = e.shiftKey ? 0.1 : 0.01;
    const dx = e.key === 'ArrowRight' ? step : e.key === 'ArrowLeft' ? -step : 0;
    const dy = e.key === 'ArrowUp' ? step : e.key === 'ArrowDown' ? -step : 0;
    if (!dx && !dy) return;
    e.preventDefault();
    fn(dx, dy);
    render();
  });
  keys(area, (dx, dy) => { s = clamp01(s + dx); v = clamp01(v + dy); });
  keys(hue, (dx, dy) => { h = Math.min(Math.max(h + (dx + dy) * 360, 0), 360); });
  keys(alpha, (dx, dy) => { a = clamp01(a + dx + dy); });

  hex.addEventListener('input', () => {
    const c = C.tryParseHex(hex.value);
    if (!c) {
      hex.classList.add('is-invalid');
      hex.setAttribute('aria-invalid', 'true');
      return;
    }
    ({ h, s, v } = C.rgbToHsv(c));
    a = c.a;
    render(true);
  });
  hex.addEventListener('blur', () => { hex.value = root.dataset.value; });

  const css = getComputedStyle(document.documentElement);
  swatches.innerHTML = COLOR_KEYS.filter((k) => !['shadow', 'overlay'].includes(k)).map((k) => {
    const val = css.getPropertyValue(`--uix-color-${k}`).trim();
    return `<button class="uix-swatch-btn" style="--_c:${val}" data-hex="${val}" data-tooltip="${k} ${val}" aria-label="${k}"></button>`;
  }).join('');
  swatches.addEventListener('click', (e) => {
    const b = e.target.closest('[data-hex]');
    if (!b) return;
    const c = C.parseHex(b.dataset.hex);
    ({ h, s, v } = C.rgbToHsv(c));
    a = c.a;
    swatches.querySelectorAll('[aria-pressed]').forEach((x) => x.removeAttribute('aria-pressed'));
    b.setAttribute('aria-pressed', 'true');
    render();
  });
  render();
}

/** Icon list picker: filterable grid (listbox, 2D arrow keys). */
export function initIconPicker(root) {
  const input = root.querySelector('input');
  const grid = root.querySelector('.uix-iconpick__grid');
  const out = root.querySelector('[data-selected]');
  let selected = root.dataset.value || 'heart';
  const draw = () => {
    const q = input.value.trim().toLowerCase();
    const names = ICON_NAMES.filter((n) => n.includes(q));
    grid.innerHTML = names.length
      ? names.map((n) => `<button type="button" class="uix-iconpick__item" role="option" aria-selected="${n === selected}" data-name="${n}" data-tooltip="${n}" aria-label="${n}" tabindex="${n === selected ? 0 : -1}">${icon(n, { size: 20 })}</button>`).join('')
      : `<div class="uix-iconpick__empty">No icons match “${input.value}”.</div>`;
    const first = grid.querySelector('[aria-selected=true]') || grid.querySelector('.uix-iconpick__item');
    if (first) first.tabIndex = 0;
  };
  const choose = (n) => {
    selected = n.dataset.name;
    grid.querySelectorAll('.uix-iconpick__item').forEach((x) => {
      x.setAttribute('aria-selected', String(x === n));
      x.tabIndex = x === n ? 0 : -1;
    });
    out.innerHTML = `${icon(selected, { size: 18 })}<span>${selected}</span>`;
    status(root, `Icon: ${selected}`);
  };
  grid.addEventListener('click', (e) => {
    const n = e.target.closest('.uix-iconpick__item');
    if (n) choose(n);
  });
  grid.addEventListener('keydown', (e) => {
    const items = [...grid.querySelectorAll('.uix-iconpick__item')];
    const i = items.indexOf(document.activeElement);
    if (i < 0) return;
    const cols = Math.max(1, Math.round(grid.clientWidth / items[0].offsetWidth) || 1);
    const per = getComputedStyle(grid).gridTemplateColumns.split(' ').length || cols;
    const d = { ArrowRight: 1, ArrowLeft: -1, ArrowDown: per, ArrowUp: -per }[e.key];
    if (d) {
      e.preventDefault();
      const n = items[Math.min(Math.max(i + d, 0), items.length - 1)];
      items.forEach((x) => { x.tabIndex = x === n ? 0 : -1; });
      n.focus();
    } else if (e.key === 'Enter' || e.key === ' ') {
      e.preventDefault();
      choose(items[i]);
    }
  });
  input.addEventListener('input', draw);
  draw();
  out.innerHTML = `${icon(selected, { size: 18 })}<span>${selected}</span>`;
}
