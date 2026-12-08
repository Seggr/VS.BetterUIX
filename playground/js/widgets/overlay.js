// Floating layers inside the GUI-scaled stage: positioning, outside-click/Escape dismissal,
// tooltips, modals and toasts. Positions are computed in visual (screen) pixels and converted to the
// stage's CSS pixels by dividing by the measured zoom, so everything works at any --uix-gui-scale.

import { icon } from '../icons.js';

const stage = () => document.getElementById('stage');
export const overlayRoot = () => document.getElementById('overlay-root');

/** Effective stage zoom, measured (robust against both legacy and standardised CSS zoom). */
export function stageZoom() {
  let probe = document.getElementById('zoom-probe');
  if (!probe) {
    probe = document.createElement('div');
    probe.id = 'zoom-probe';
    probe.style.cssText = 'position:absolute;left:0;top:0;width:100px;height:0;visibility:hidden;pointer-events:none';
    overlayRoot().appendChild(probe);
  }
  return probe.getBoundingClientRect().width / 100 || 1;
}

/** Converts a visual point to stage CSS pixels. */
export function toStage(x, y) {
  const r = overlayRoot().getBoundingClientRect();
  const z = stageZoom();
  return { x: (x - r.left) / z, y: (y - r.top) / z };
}

/**
 * Places a floating element next to an anchor (Element, DOMRect or {x, y} point).
 * placement: 'bottom-start' | 'bottom' | 'bottom-end' | 'top' | 'top-start' | 'right-start' | 'point'
 */
export function place(el, anchor, { placement = 'bottom-start', offset = 6, matchWidth = false } = {}) {
  const root = overlayRoot();
  if (el.parentElement !== root) root.appendChild(el);
  const z = stageZoom();
  const rr = root.getBoundingClientRect();
  const a = anchor instanceof Element ? anchor.getBoundingClientRect()
    : 'width' in anchor ? anchor
      : { left: anchor.x, right: anchor.x, top: anchor.y, bottom: anchor.y, width: 0, height: 0 };

  el.style.left = '0px';
  el.style.top = '0px';
  if (matchWidth) el.style.minWidth = `${a.width / z}px`;
  const box = el.getBoundingClientRect();
  const w = box.width;
  const h = box.height;
  const off = offset * z;

  let [side, align] = placement.split('-');
  let x;
  let y;
  const fitsBelow = a.bottom + off + h <= rr.bottom - 4;
  const fitsAbove = a.top - off - h >= rr.top + 4;
  if (side === 'point') {
    x = a.left;
    y = a.top;
    if (x + w > rr.right - 4) x = a.left - w;
    if (y + h > rr.bottom - 4) y = a.top - h;
  } else if (side === 'right') {
    x = a.right + off;
    y = a.top;
    if (x + w > rr.right - 4) x = a.left - off - w;
  } else {
    if (side === 'bottom' && !fitsBelow && fitsAbove) side = 'top';
    else if (side === 'top' && !fitsAbove && fitsBelow) side = 'bottom';
    y = side === 'bottom' ? a.bottom + off : a.top - off - h;
    x = align === 'start' ? a.left : align === 'end' ? a.right - w : a.left + a.width / 2 - w / 2;
  }
  x = Math.min(Math.max(x, rr.left + 4), rr.right - w - 4);
  y = Math.min(Math.max(y, rr.top + 4), rr.bottom - h - 4);
  el.dataset.side = side;
  el.style.setProperty('--_origin', `${side === 'top' ? 'bottom' : 'top'} ${align === 'end' ? 'right' : align === 'start' ? 'left' : 'center'}`);
  el.style.left = `${(x - rr.left) / z}px`;
  el.style.top = `${(y - rr.top) / z}px`;

  const arrow = el.querySelector(':scope > .uix-popover__arrow');
  if (arrow) {
    const ax = (a.left + a.width / 2 - x) / z;
    arrow.style.left = `${Math.min(Math.max(ax - 5, 10), w / z - 20)}px`;
  }
  return side;
}

// --- Dismissable floating layers ------------------------------------------------------------

const open = [];

/** Shows el as a floating layer; returns close(). onClose runs once when it closes for any reason. */
export function openFloating(el, anchor, { onClose, ...placeOpts } = {}) {
  const entry = { el, anchor, onClose, closed: false };
  const close = (reason) => {
    if (entry.closed) return;
    entry.closed = true;
    const i = open.indexOf(entry);
    if (i >= 0) open.splice(i, 1);
    leave(el);
    onClose?.(reason);
  };
  entry.close = close;
  open.push(entry);
  place(el, anchor, placeOpts);
  return close;
}

export function closeAllFloating(reason = 'programmatic') {
  [...open].reverse().forEach((e) => e.close(reason));
}

/** Plays the .is-leaving animation, then removes the element. */
export function leave(el) {
  if (!el.isConnected) return;
  el.classList.add('is-leaving');
  const done = () => el.remove();
  const dur = parseFloat(getComputedStyle(el).animationDuration) || 0;
  if (dur <= 0) done();
  else {
    el.addEventListener('animationend', done, { once: true });
    setTimeout(done, dur * 1000 + 80);
  }
}

document.addEventListener('pointerdown', (e) => {
  for (const entry of [...open].reverse()) {
    if (entry.el.contains(e.target)) return;
    if (entry.anchor instanceof Element && entry.anchor.contains(e.target)) return;
    entry.close('outside');
  }
}, true);

document.addEventListener('keydown', (e) => {
  if (e.key === 'Escape' && open.length) {
    const top = open[open.length - 1];
    top.close('escape');
    if (top.anchor instanceof Element) top.anchor.focus?.();
    e.stopImmediatePropagation(); // a modal underneath must not also close
    e.preventDefault();
  }
}, true);

// Floating layers are positioned once; close them when their anchor scrolls away.
document.addEventListener('scroll', (e) => {
  for (const entry of [...open]) {
    if (entry.el.contains(e.target)) continue;
    entry.close('scroll');
  }
}, true);
window.addEventListener('resize', () => closeAllFloating('resize'));

// --- Tooltips ------------------------------------------------------------------------------

let tipEl = null;
let tipTimer = 0;
let tipFor = null;

function showTip(target) {
  hideTip();
  tipFor = target;
  tipTimer = setTimeout(() => {
    if (!target.isConnected) return;
    tipEl = document.createElement('div');
    tipEl.className = 'uix-tooltip';
    tipEl.dataset.uixStyle = 'tooltip'; // UixFeedbackStyles.TooltipClass (CL-01 / CL-08)
    tipEl.setAttribute('role', 'tooltip');
    tipEl.id = 'uix-tooltip';
    tipEl.textContent = target.dataset.tooltip;
    if (target.dataset.kbd) {
      const k = document.createElement('kbd');
      k.textContent = target.dataset.kbd;
      tipEl.appendChild(k);
    }
    target.setAttribute('aria-describedby', 'uix-tooltip');
    place(tipEl, target, { placement: target.dataset.tooltipSide || 'top', offset: 8 });
  }, target.matches(':focus-visible') ? 0 : 450);
}

function hideTip() {
  clearTimeout(tipTimer);
  tipFor?.removeAttribute('aria-describedby');
  tipFor = null;
  tipEl?.remove();
  tipEl = null;
}

document.addEventListener('pointerover', (e) => {
  const t = e.target.closest?.('[data-tooltip]');
  if (t && t !== tipFor) showTip(t);
  else if (!t && tipFor) hideTip();
});
document.addEventListener('focusin', (e) => {
  const t = e.target.closest?.('[data-tooltip]');
  if (t && t.matches(':focus-visible')) showTip(t);
});
document.addEventListener('focusout', hideTip);
document.addEventListener('pointerdown', hideTip, true);
document.addEventListener('keydown', (e) => { if (e.key === 'Escape') hideTip(); });

// --- Modal ---------------------------------------------------------------------------------

const openModals = new Set();

/** Closes every open modal (used when the showcase switches views or closes). */
export function closeAllModals(reason = 'programmatic') {
  [...openModals].forEach((close) => close(reason));
}

/**
 * Opens a modal dialog (overlay + draggable title bar + close button). content: { title, body (html),
 * footer (html), icon }. Returns close(). Escape and the close button dismiss; focus is trapped.
 */
export function openModal({ title, body, footer = '', iconName = 'layers', width, onClose } = {}) {
  const root = overlayRoot();
  const prevFocus = document.activeElement;
  const backdrop = document.createElement('div');
  backdrop.className = 'uix-modal-backdrop';
  backdrop.dataset.uixStyle = 'modal.scrim'; // UixModalStyles.ScrimClass (CL-01 / CL-08)
  const modal = document.createElement('section');
  modal.className = 'uix-modal';
  modal.setAttribute('role', 'dialog');
  modal.setAttribute('aria-modal', 'true');
  const titleId = `modal-title-${Math.random().toString(36).slice(2, 8)}`;
  modal.setAttribute('aria-labelledby', titleId);
  if (width) modal.style.width = `${width}px`;
  modal.innerHTML = `
    <header class="uix-modal__titlebar" data-drag-handle title="Drag to move">
      ${icon(iconName, { size: 18 })}
      <h3 class="uix-modal__title" id="${titleId}">${title}</h3>
      <button class="uix-btn uix-btn--ghost uix-btn--sm uix-btn--icon" data-close aria-label="Close" data-tooltip="Close" data-kbd="Esc">${icon('x')}</button>
    </header>
    <div class="uix-modal__body">${body}</div>
    ${footer ? `<footer class="uix-modal__footer">${footer}</footer>` : ''}`;
  root.append(backdrop, modal);
  closeAllFloating();
  modal.dispatchEvent(new CustomEvent('uix-mount', { bubbles: true }));

  // Centre in the stage.
  const z = stageZoom();
  const rr = root.getBoundingClientRect();
  const mr = modal.getBoundingClientRect();
  modal.style.left = `${Math.max(8, (rr.width - mr.width) / 2 / z)}px`;
  modal.style.top = `${Math.max(8, (rr.height - mr.height) / 2.4 / z)}px`;

  let closed = false;
  const close = (reason) => {
    if (closed) return;
    closed = true;
    openModals.delete(close);
    document.removeEventListener('keydown', onKey, true);
    leave(modal);
    leave(backdrop);
    prevFocus?.focus?.();
    onClose?.(reason);
  };
  const onKey = (e) => {
    if (e.key === 'Escape') {
      if (document.querySelector('.uix-popover:not(.is-leaving)')) return; // inner popover closes first
      e.preventDefault();
      e.stopPropagation();
      close('escape');
    } else if (e.key === 'Tab') {
      const f = [...modal.querySelectorAll('button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])')]
        .filter((n) => !n.disabled && n.offsetParent !== null);
      if (!f.length) return;
      const first = f[0];
      const last = f[f.length - 1];
      if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
      else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
    }
  };
  document.addEventListener('keydown', onKey, true);
  openModals.add(close);
  backdrop.addEventListener('pointerdown', () => close('backdrop'));
  modal.addEventListener('click', (e) => {
    if (e.target.closest('[data-close]')) close('button');
  });

  // Dragging by the title bar (clamped so the title bar stays reachable).
  const handle = modal.querySelector('[data-drag-handle]');
  handle.addEventListener('pointerdown', (e) => {
    if (e.button !== 0 || e.target.closest('button')) return;
    e.preventDefault();
    handle.setPointerCapture(e.pointerId);
    handle.classList.add('is-dragging');
    const zz = stageZoom();
    const startX = e.clientX;
    const startY = e.clientY;
    const left0 = parseFloat(modal.style.left);
    const top0 = parseFloat(modal.style.top);
    const bounds = root.getBoundingClientRect();
    const mw = modal.getBoundingClientRect().width;
    const move = (ev) => {
      let l = left0 + (ev.clientX - startX) / zz;
      let t = top0 + (ev.clientY - startY) / zz;
      l = Math.min(Math.max(l, -mw / zz + 80), bounds.width / zz - 80);
      t = Math.min(Math.max(t, 0), bounds.height / zz - 48);
      modal.style.left = `${l}px`;
      modal.style.top = `${t}px`;
    };
    const up = () => {
      handle.classList.remove('is-dragging');
      handle.removeEventListener('pointermove', move);
      handle.removeEventListener('pointerup', up);
      handle.removeEventListener('pointercancel', up);
    };
    handle.addEventListener('pointermove', move);
    handle.addEventListener('pointerup', up);
    handle.addEventListener('pointercancel', up);
  });

  const auto = modal.querySelector('[autofocus]') || modal.querySelector('.uix-modal__footer .uix-btn') || modal.querySelector('[data-close]');
  requestAnimationFrame(() => auto?.focus({ preventScroll: true }));
  return close;
}

// --- Toasts --------------------------------------------------------------------------------

const TONE_ICON = { info: 'info', success: 'check-circle', warning: 'alert-triangle', danger: 'x-circle' };

export function toast({ title, body = '', tone = 'info', life = 5000 } = {}) {
  let region = document.querySelector('.uix-toast-region');
  if (!region) {
    region = document.createElement('div');
    region.className = 'uix-toast-region';
    region.setAttribute('role', 'region');
    region.setAttribute('aria-label', 'Notifications');
    overlayRoot().appendChild(region);
  }
  const el = document.createElement('div');
  el.className = 'uix-toast';
  el.dataset.uixStyle = 'toast'; // UixFeedbackStyles.ToastClass (CL-01 / CL-08)
  el.dataset.tone = tone;
  el.setAttribute('role', tone === 'danger' ? 'alert' : 'status');
  el.style.setProperty('--_life', `${life}ms`);
  el.innerHTML = `${icon(TONE_ICON[tone] ?? 'info')}
    <div class="uix-toast__title">${title}</div>
    <button class="uix-btn uix-btn--ghost uix-btn--sm uix-btn--icon uix-toast__close" data-uix-style="button.close" aria-label="Dismiss">${icon('x')}</button>
    ${body ? `<div class="uix-toast__body">${body}</div>` : ''}
    <div class="uix-toast__timer"></div>`;
  region.appendChild(el);
  const live = [...region.children].filter((n) => !n.classList.contains('is-leaving'));
  live.slice(0, Math.max(0, live.length - 4)).forEach(leave);
  const dismiss = () => leave(el);
  el.querySelector('.uix-toast__close').addEventListener('click', dismiss);
  el.querySelector('.uix-toast__timer').addEventListener('animationend', dismiss);
  return dismiss;
}
