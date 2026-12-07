// In-view section navigation: a sticky left column listing a view's sections (.pg-section > h3), built from the
// rendered DOM so new sections appear automatically. Clicking smooth-scrolls to the section and records it as a
// sub-anchor of the route (#/<view>/<section-id>, which viewFromHash in main.js tolerates); the section in view is
// highlighted (aria-current="location") through an IntersectionObserver on the scrolling content element.

const slug = (text) => text.toLowerCase().replace(/\(.*?\)/g, '').replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '') || 'section';

/** Short nav label: the heading without its trailing "(UixFooLayout ...)" class list. */
const label = (text) => text.replace(/\s*\([^)]*\)\s*$/, '').trim() || text.trim();

/** The section sub-anchor of the current hash (#/<view>/<id>), or ''. */
export function sectionFromHash() {
  return decodeURIComponent(location.hash.replace(/^#\/?/, '').split('/')[1] ?? '');
}

/**
 * Wraps the view host's children in a nav + body layout. Returns a cleanup function (disconnects the observers);
 * call it before the host is replaced.
 */
export function mountSectionNav(host, scroller, { viewId, title = 'Sections', jumpTo = '' } = {}) {
  const sections = [...host.querySelectorAll('.pg-section')].filter((s) => s.querySelector(':scope > h3'));
  if (sections.length < 2) return () => {};

  const used = new Set();
  const entries = sections.map((section) => {
    const heading = section.querySelector(':scope > h3').textContent.trim();
    let id = section.id || `sec-${slug(heading)}`;
    for (let n = 2; used.has(id); n++) id = `${section.id || `sec-${slug(heading)}`}-${n}`;
    used.add(id);
    section.id = id;
    section.tabIndex = -1; // focus target after a jump (keyboard users land in the section)
    return { section, id, heading };
  });

  const nav = document.createElement('nav');
  nav.className = 'pg-secnav';
  nav.setAttribute('aria-label', `${title}: sections`);
  nav.innerHTML = `<p class="pg-secnav__title">${title}</p>`
    + entries.map((e) => `<a href="#/${viewId}/${e.id}" class="uix-btn uix-btn--ghost uix-btn--sm" data-section="${e.id}" title="${e.heading.replace(/"/g, '&quot;')}"><span>${label(e.heading)}</span></a>`).join('');

  const body = document.createElement('div');
  body.className = 'pg-secnav-body';
  body.append(...host.childNodes);
  const sentinel = document.createElement('div');
  sentinel.className = 'pg-secnav-sentinel';
  sentinel.setAttribute('aria-hidden', 'true');
  body.append(sentinel);
  const layout = document.createElement('div');
  layout.className = 'pg-secnav-layout';
  layout.append(nav, body);
  host.classList.add('pg-secnav-host');
  host.append(layout);

  const links = new Map([...nav.querySelectorAll('a')].map((a) => [a.dataset.section, a]));
  let active = '';
  const setActive = (id) => {
    if (id === active) return;
    links.get(active)?.removeAttribute('aria-current');
    active = id;
    const a = links.get(id);
    if (!a) return;
    a.setAttribute('aria-current', 'location');
    // Keep the active item visible in a long (scrolling) nav without moving the page.
    const nr = nav.getBoundingClientRect();
    const ar = a.getBoundingClientRect();
    if (ar.top < nr.top || ar.bottom > nr.bottom) nav.scrollTop += ar.top - nr.top - nr.height / 2 + ar.height / 2;
    else if (ar.left < nr.left || ar.right > nr.right) nav.scrollLeft += ar.left - nr.left - nr.width / 2 + ar.width / 2;
  };

  // Active = the last section whose top has passed the reading line (30 % down the scroller); at the very end of the
  // content the last section wins (short trailing sections never reach the line).
  let atEnd = false;
  let pending = 0;
  let locked = false; // during a click's smooth scroll the clicked section stays active
  const pick = () => {
    pending = 0;
    if (!host.isConnected || locked) return;
    if (atEnd) { setActive(entries[entries.length - 1].id); return; }
    const line = scroller.getBoundingClientRect().top + scroller.clientHeight * 0.3;
    let id = entries[0].id;
    for (const e of entries) {
      if (e.section.getBoundingClientRect().top <= line) id = e.id;
      else break;
    }
    setActive(id);
  };
  const schedule = () => { if (!pending) pending = requestAnimationFrame(pick); };

  // Fires whenever a section edge crosses the reading band (top 30 % of the scroller).
  const bandObserver = new IntersectionObserver(schedule, { root: scroller, rootMargin: '0px 0px -70% 0px', threshold: 0 });
  entries.forEach((e) => bandObserver.observe(e.section));
  const endObserver = new IntersectionObserver((records) => {
    atEnd = records[records.length - 1].isIntersecting && scroller.scrollHeight > scroller.clientHeight;
    schedule();
  }, { root: scroller, threshold: 0 });
  endObserver.observe(sentinel);

  // The sticky nav never grows past the scroller's visible height (it scrolls on its own instead).
  const fitHeight = () => nav.style.setProperty('--pg-secnav-max', `${scroller.clientHeight}px`);
  const resizeObserver = new ResizeObserver(fitHeight);
  resizeObserver.observe(scroller);
  fitHeight();

  const jump = (id, smooth) => {
    const entry = entries.find((e) => e.id === id);
    if (!entry) return false;
    const reduce = document.body.dataset.motion === 'off' || matchMedia('(prefers-reduced-motion: reduce)').matches;
    locked = true;
    let timer = 0;
    const release = () => { locked = false; clearTimeout(timer); scroller.removeEventListener('scrollend', release); };
    scroller.addEventListener('scrollend', release);
    timer = setTimeout(release, 3000); // safety: no scroll needed (already there) or no scrollend support
    entry.section.scrollIntoView({ behavior: smooth && !reduce ? 'smooth' : 'auto', block: 'start' });
    entry.section.focus({ preventScroll: true });
    setActive(id);
    return true;
  };

  nav.addEventListener('click', (e) => {
    const a = e.target.closest('a[data-section]');
    if (!a || e.button !== 0 || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) return;
    e.preventDefault();
    // replaceState: no hashchange (no re-render), no history entry per jump; the URL still deep-links the section.
    history.replaceState(null, '', a.getAttribute('href'));
    jump(a.dataset.section, true);
  });
  // Up/down (and left/right when stacked) arrow navigation, like the showcase sidebar.
  nav.addEventListener('keydown', (e) => {
    const all = [...links.values()];
    const i = all.indexOf(document.activeElement);
    const d = e.key === 'ArrowDown' || e.key === 'ArrowRight' ? 1 : e.key === 'ArrowUp' || e.key === 'ArrowLeft' ? -1 : 0;
    if (i < 0 || !d) return;
    e.preventDefault();
    all[(i + d + all.length) % all.length].focus();
  });

  // Deep link (#/<view>/<section>): jump once the layout is in place.
  if (jumpTo && entries.some((e) => e.id === jumpTo)) requestAnimationFrame(() => jump(jumpTo, false));
  else schedule();

  return () => {
    bandObserver.disconnect();
    endObserver.disconnect();
    resizeObserver.disconnect();
    if (pending) cancelAnimationFrame(pending);
  };
}
