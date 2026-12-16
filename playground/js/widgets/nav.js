// Tabs (underline / pill / vertical), accordion, pagination, stepper.

import { icon } from '../icons.js';
import { TAB_OVERFLOW } from '../controls-consts.js';
import { status } from './select.js';

let uid = 0;

export function initTabs(root) {
  const vertical = root.classList.contains('uix-tabs--vertical');
  const list = root.querySelector('.uix-tabs__list');
  const tabs = [...list.querySelectorAll('[role=tab]')];
  const panels = [...root.querySelectorAll(':scope > .uix-tabs__panel')];
  let indicator = list.querySelector('.uix-tabs__indicator');
  if (!indicator) {
    indicator = document.createElement('span');
    indicator.className = 'uix-tabs__indicator';
    // Pill tabs: the indicator is the sliding raised thumb (tabs.thumb); underline / vertical: the primary bar (tabs.indicator).
    indicator.dataset.uixStyle = root.classList.contains('uix-tabs--pill') ? 'tabs.thumb' : 'tabs.indicator'; // CL-01 / CL-08
    list.appendChild(indicator);
  }
  list.setAttribute('aria-orientation', vertical ? 'vertical' : 'horizontal');
  const base = `tabs-${++uid}`;
  tabs.forEach((t, i) => {
    t.id = `${base}-tab-${i}`;
    if (panels[i]) {
      panels[i].id = `${base}-panel-${i}`;
      panels[i].setAttribute('aria-labelledby', t.id);
      panels[i].tabIndex = 0;
      t.setAttribute('aria-controls', panels[i].id);
    }
  });

  const moveIndicator = (instant) => {
    const t = tabs.find((x) => x.getAttribute('aria-selected') === 'true');
    if (!t) return;
    if (instant) indicator.style.transition = 'none';
    if (vertical) {
      indicator.style.translate = `0 ${t.offsetTop}px`;
      indicator.style.height = `${t.offsetHeight}px`;
    } else {
      indicator.style.translate = `${t.offsetLeft}px 0`;
      indicator.style.width = `${t.offsetWidth}px`;
    }
    if (instant) {
      void indicator.offsetWidth;
      indicator.style.transition = '';
    }
  };

  // Overflow arrows (.uix-tabs--overflow: UixTabs + UixTabOverflow, class tabs.scroll); null for strips without a viewport.
  const overflow = vertical ? null : initTabOverflow(root, list, tabs);

  const select = (i, focus) => {
    tabs.forEach((t, j) => {
      t.setAttribute('aria-selected', String(i === j));
      if (t.dataset.uixStyle?.startsWith('nav.item')) t.dataset.uixStyle = i === j ? 'nav.item.selected' : 'nav.item';
      t.tabIndex = i === j ? 0 : -1;
      if (panels[j]) panels[j].hidden = i !== j;
    });
    if (focus) tabs[i].focus(overflow ? { preventScroll: true } : undefined);
    moveIndicator(false);
    overflow?.reveal(i);
  };
  tabs.forEach((t, i) => t.addEventListener('click', () => { if (!t.disabled) select(i, false); }));
  list.addEventListener('keydown', (e) => {
    const enabled = tabs.filter((t) => !t.disabled);
    const i = enabled.indexOf(document.activeElement);
    if (i < 0) return;
    const next = vertical ? 'ArrowDown' : 'ArrowRight';
    const prev = vertical ? 'ArrowUp' : 'ArrowLeft';
    let target = null;
    if (e.key === next) target = enabled[(i + 1) % enabled.length];
    else if (e.key === prev) target = enabled[(i - 1 + enabled.length) % enabled.length];
    else if (e.key === 'Home') target = enabled[0];
    else if (e.key === 'End') target = enabled[enabled.length - 1];
    if (!target) return;
    e.preventDefault();
    select(tabs.indexOf(target), true);
  });

  const initial = Math.max(0, tabs.findIndex((t) => t.getAttribute('aria-selected') === 'true'));
  tabs.forEach((t, j) => {
    t.setAttribute('aria-selected', String(j === initial));
    t.tabIndex = j === initial ? 0 : -1;
    if (panels[j]) panels[j].hidden = j !== initial;
  });
  requestAnimationFrame(() => { moveIndicator(true); overflow?.sync(); overflow?.reveal(initial, true); });
  new ResizeObserver(() => { moveIndicator(true); overflow?.sync(); }).observe(list);
  document.fonts?.ready.then(() => { moveIndicator(true); overflow?.sync(); });
}

/**
 * Horizontal tab strip overflow (port of UixTabs + UixTabOverflow): when the tabs are wider than the strip (.uix-tabs__strip), the root
 * gets .is-overflowing, the two tabs.scroll arrows show, the tabs scroll in .uix-tabs__viewport between them (underline and pill strips;
 * a pill strip's track is the viewport, class tabs.track, and stays put while the tabs scroll inside it). An arrow click scrolls by one
 * tab (tabOverflowStep), an arrow is disabled at its end, the wheel scrolls freely (UixScrollLogic.WheelStep 48 per notch), a selected or
 * keyboard-focused tab is scrolled into view (tabOverflowScrollIntoView). Returns null when the markup has no viewport.
 */
function initTabOverflow(root, list, tabs) {
  const strip = root.querySelector(':scope > .uix-tabs__strip');
  const viewport = strip?.querySelector('.uix-tabs__viewport');
  if (!viewport) return null;
  const arrows = [...strip.querySelectorAll('[data-tab-step]')];
  const tol = TAB_OVERFLOW.endTolerance;
  const starts = () => tabs.map((t) => t.offsetLeft);
  const sizes = () => tabs.map((t) => t.offsetWidth);
  const content = () => list.scrollWidth;
  // Pill strips: the track's border (on the viewport) frames the scrolling tabs; C# counts it in the tabs' extent (TrackInset = border +
  // padding), so it counts here too. 0 for underline strips.
  const frame = () => viewport.offsetWidth - viewport.clientWidth;
  const sync = () => {
    root.classList.toggle('is-overflowing', content() + frame() > strip.clientWidth + tol);
    const max = Math.max(0, content() - viewport.clientWidth);
    for (const a of arrows) {
      a.disabled = Number(a.dataset.tabStep) < 0 ? viewport.scrollLeft <= tol : viewport.scrollLeft >= max - tol;
    }
  };
  const reveal = (i, instant) => {
    if (!root.classList.contains('is-overflowing')) return;
    const left = tabOverflowScrollIntoView(viewport.scrollLeft, i, starts(), sizes(), viewport.clientWidth, content());
    viewport.scrollTo({ left, behavior: instant ? 'instant' : 'smooth' });
  };
  arrows.forEach((a) => a.addEventListener('click', () => {
    const left = tabOverflowStep(viewport.scrollLeft, Number(a.dataset.tabStep), starts(), sizes(), viewport.clientWidth, content());
    viewport.scrollTo({ left, behavior: 'smooth' });
  }));
  strip.addEventListener('wheel', (e) => {
    if (!root.classList.contains('is-overflowing') || !e.deltaY) return;
    e.preventDefault();
    viewport.scrollBy({ left: Math.sign(e.deltaY) * 48, behavior: 'smooth' });
  }, { passive: false });
  viewport.addEventListener('scroll', sync);
  new ResizeObserver(sync).observe(strip);
  return { sync, reveal };
}

/** Port of UixTabOverflow.Step: one arrow click; the next cut-off tab aligned at that edge (first tab 0, last tab the end), clamped. */
export function tabOverflowStep(offset, direction, starts, sizes, viewportWidth, contentWidth) {
  const tol = TAB_OVERFLOW.endTolerance;
  const max = Math.max(0, contentWidth - Math.max(0, viewportWidth));
  const current = Number.isFinite(offset) ? Math.min(Math.max(offset, 0), max) : 0;
  const count = Math.min(starts.length, sizes.length);
  if (!direction || !count) return current;
  if (direction > 0) {
    for (let i = 0; i < count; i++) {
      const end = starts[i] + sizes[i];
      if (end > current + viewportWidth + tol) return i === count - 1 ? max : Math.min(Math.max(end - viewportWidth, 0), max);
    }
    return max;
  }
  for (let i = count - 1; i >= 0; i--) {
    if (starts[i] < current - tol) return i === 0 ? 0 : Math.min(Math.max(starts[i], 0), max);
  }
  return 0;
}

/** Port of UixTabOverflow.ScrollIntoView: the smallest scroll that shows tab i completely (first tab from 0, last tab to the end). */
export function tabOverflowScrollIntoView(offset, i, starts, sizes, viewportWidth, contentWidth) {
  const max = Math.max(0, contentWidth - Math.max(0, viewportWidth));
  const current = Number.isFinite(offset) ? Math.min(Math.max(offset, 0), max) : 0;
  const count = Math.min(starts.length, sizes.length);
  if (i < 0 || i >= count) return current;
  const start = i === 0 ? 0 : starts[i];
  const end = i === count - 1 ? Math.max(starts[i] + sizes[i], contentWidth) : starts[i] + sizes[i];
  let o = current;
  if (start < o || end - start > viewportWidth) o = start;
  else if (end > o + viewportWidth) o = end - viewportWidth;
  return Math.min(Math.max(o, 0), max);
}

export function initAccordion(root) {
  const multiple = root.hasAttribute('data-multiple');
  const triggers = [...root.querySelectorAll('.uix-accordion__trigger')];
  triggers.forEach((t) => {
    const region = t.nextElementSibling;
    region.id = `acc-${++uid}`;
    region.setAttribute('role', 'region');
    region.setAttribute('aria-labelledby', (t.id = `${region.id}-t`));
    t.setAttribute('aria-controls', region.id);
    if (!t.hasAttribute('aria-expanded')) t.setAttribute('aria-expanded', 'false');
    region.inert = t.getAttribute('aria-expanded') !== 'true';
    t.addEventListener('click', () => {
      const open = t.getAttribute('aria-expanded') !== 'true';
      if (!multiple && open) {
        triggers.forEach((o) => {
          o.setAttribute('aria-expanded', 'false');
          o.nextElementSibling.inert = true;
        });
      }
      t.setAttribute('aria-expanded', String(open));
      region.inert = !open;
    });
  });
  root.addEventListener('keydown', (e) => {
    const i = triggers.indexOf(document.activeElement);
    if (i < 0) return;
    const d = e.key === 'ArrowDown' ? 1 : e.key === 'ArrowUp' ? -1 : 0;
    if (!d) return;
    e.preventDefault();
    triggers[(i + d + triggers.length) % triggers.length].focus();
  });
}

/** Page list with ellipses: 1 … p-1 p p+1 … N (always 7 slots when N > 7). */
export function pageItems(page, pages) {
  if (pages <= 7) return Array.from({ length: pages }, (_, i) => i + 1);
  if (page <= 4) return [1, 2, 3, 4, 5, '…', pages];
  if (page >= pages - 3) return [1, '…', pages - 4, pages - 3, pages - 2, pages - 1, pages];
  return [1, '…', page - 1, page, page + 1, '…', pages];
}

export function initPagination(nav) {
  const pages = Number(nav.dataset.pages || 10);
  let page = Number(nav.dataset.page || 1);
  nav.setAttribute('aria-label', nav.getAttribute('aria-label') || 'Pagination');
  const render = (focusSel) => {
    const btn = (label, p, extra = '', disabled = false) =>
      `<button class="uix-btn uix-btn--ghost uix-btn--sm uix-btn--icon" data-page="${p}" ${extra} ${disabled ? 'disabled' : ''}>${label}</button>`;
    nav.innerHTML = btn(icon('chevron-left'), page - 1, 'aria-label="Previous page" data-nav="prev"', page <= 1)
      + pageItems(page, pages).map((p) => (p === '…'
        ? '<span class="uix-pagination__ellipsis" aria-hidden="true">…</span>'
        : btn(String(p), p, `aria-label="Page ${p}"${p === page ? ' aria-current="page"' : ''}`)))
        .join('')
      + btn(icon('chevron-right'), page + 1, 'aria-label="Next page" data-nav="next"', page >= pages);
    // Current page uses the outline look.
    nav.querySelectorAll('[aria-current=page]').forEach((b) => b.classList.replace('uix-btn--ghost', 'uix-btn--outline'));
    if (focusSel) (nav.querySelector(focusSel) || nav.querySelector('[aria-current=page]'))?.focus();
  };
  nav.addEventListener('click', (e) => {
    const b = e.target.closest('button[data-page]');
    if (!b || b.disabled) return;
    page = Number(b.dataset.page);
    nav.dataset.page = String(page);
    render(b.dataset.nav ? `[data-nav=${b.dataset.nav}]:not(:disabled)` : '[aria-current=page]');
    nav.dispatchEvent(new CustomEvent('uix-change', { bubbles: true, detail: { page } }));
    status(nav, `Page ${page} of ${pages}`);
  });
  render();
}

export function initStepper(root) {
  const steps = [...root.querySelectorAll('.uix-step')];
  let current = Number(root.dataset.current || 0);
  const prev = root.querySelector('[data-step-prev]');
  const next = root.querySelector('[data-step-next]');
  const render = () => {
    steps.forEach((s, i) => {
      const state = i < current ? 'complete' : i === current ? 'current' : 'upcoming';
      s.dataset.state = state;
      s.querySelector('.uix-step__dot').innerHTML = state === 'complete' ? icon('check', { size: 16, stroke: 3 }) : String(i + 1);
      if (state === 'current') s.setAttribute('aria-current', 'step'); else s.removeAttribute('aria-current');
    });
    if (prev) prev.disabled = current <= 0;
    if (next) next.textContent = current >= steps.length ? 'Restart' : current === steps.length - 1 ? 'Finish' : 'Next';
  };
  prev?.addEventListener('click', () => { current = Math.max(0, current - 1); render(); });
  next?.addEventListener('click', () => {
    current = current >= steps.length ? 0 : current + 1;
    render();
    if (current === steps.length) status(root, 'Stepper: all steps complete');
  });
  render();
}
