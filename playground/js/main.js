// Boot: load the default theme, restore the session, render the showcase shell and route views by hash.

import { BUILTIN_DEFAULT, applyTheme, clone, parseTheme, serializeTheme } from './theme.js';
import { initEditor } from './editor.js';
import { initStyleExporter } from './style-export.js';
import { PRESETS, findPreset, loadPreset } from './presets.js';
import { initWidgets } from './widgets/index.js';
import { closeAllFloating, closeAllModals } from './widgets/overlay.js';
import { icon } from './icons.js';
import { mountSectionNav, sectionFromHash } from './section-nav.js';
import { loadThemeFonts } from './font-load.js';

import buttons from './views/buttons.js';
import ornate from './views/ornate.js';
import cards from './views/cards.js';
import forms from './views/forms.js';
import selection from './views/selection.js';
import navigation from './views/navigation.js';
import feedback from './views/feedback.js';
import overlays from './views/overlays.js';
import data from './views/data.js';
import inventory from './views/inventory.js';
import interfaces from './views/interfaces.js';
import mockups from './views/mockups.js';
import tokens from './views/tokens.js';

// Same order as the showcase's ShowcaseViews.All (sync-tested); playground-only views are spliced in after their anchor.
const VIEWS = [buttons, ornate, cards, forms, selection, navigation, feedback, overlays, data, inventory, interfaces, tokens];
/** Playground-only views (no showcase counterpart): [view, id of the view it follows in the nav]. */
const PLAYGROUND_VIEWS = [[mockups, 'interfaces']];
const NAV_VIEWS = PLAYGROUND_VIEWS.reduce((list, [view, after]) => {
  const i = list.findIndex((v) => v.id === after);
  return [...list.slice(0, i + 1), view, ...list.slice(i + 1)];
}, VIEWS);
const THEME_KEY = 'betteruix-playground.theme';
const ENV_KEY = 'betteruix-playground.env';
const PRESET_KEY = 'betteruix-playground.preset';
const IDLE_STATUS = 'Last clicked: (nothing yet)';

const $ = (sel) => document.querySelector(sel);

const state = {
  theme: clone(BUILTIN_DEFAULT),
  defaultTheme: clone(BUILTIN_DEFAULT),
  // Selected preset: the base the editor edits on top of (Reset returns to it).
  preset: 'default',
  baseTheme: clone(BUILTIN_DEFAULT),
  env: { scale: 1, backdrop: false, dialog: 'fill', drawer: false },
  view: null,
};

function readJson(key) {
  try {
    return JSON.parse(localStorage.getItem(key) ?? 'null');
  } catch {
    return null;
  }
}

async function loadDefaultTheme() {
  try {
    const res = await fetch('theme.default.json', { cache: 'no-store' });
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    const text = await res.text();
    const parsed = parseTheme(text, BUILTIN_DEFAULT);
    if (serializeTheme(parsed) !== serializeTheme(BUILTIN_DEFAULT)) {
      console.warn('[playground] theme.default.json differs from BUILTIN_DEFAULT in js/theme.js; theme.default.json wins.');
    }
    return parsed;
  } catch (err) {
    showToolbarError(`Could not fetch theme.default.json (${err.message}). Run playground/serve.ps1 and open http://localhost:5174/.`);
    return clone(BUILTIN_DEFAULT);
  }
}

function showToolbarError(text) {
  const el = $('#toolbar-error');
  el.textContent = text;
  el.title = text;
}

// ---------------------------------------------------------------------------------------------
// Theme + environment
// ---------------------------------------------------------------------------------------------

let rerenderTimer = 0;
let persistTimer = 0;
let editor = null;

function setTheme(theme, reason) {
  state.theme = theme;
  applyTheme(theme);
  document.body.dataset.motion = theme.motion.enabled ? 'on' : 'off';
  const edited = serializeTheme(theme) !== serializeTheme(state.baseTheme);
  $('#toolbar-theme').textContent = `theme “${theme.name}”${edited ? ' (edited)' : ''}`;
  clearTimeout(persistTimer);
  persistTimer = setTimeout(() => localStorage.setItem(THEME_KEY, serializeTheme(theme, '\n')), 250);
  if (state.view?.themeDependent && reason !== 'init') {
    clearTimeout(rerenderTimer);
    // The view measures text at the theme's fonts: load them first (a font change would otherwise measure the fallback font).
    rerenderTimer = setTimeout(() => loadThemeFonts(theme).then(() => {
      if (state.theme === theme) renderView(state.view, { keepScroll: true });
    }), 120);
  }
}

async function selectPreset(id) {
  const select = $('#preset-select');
  try {
    const base = await loadPreset(id, state.defaultTheme);
    state.preset = id;
    state.baseTheme = base;
    localStorage.setItem(PRESET_KEY, id);
    setTheme(clone(base), 'preset');
    editor?.render();
    editor?.setStatus(`Preset “${findPreset(id).label}” applied; edits now apply on top of it.`, 'ok');
  } catch (err) {
    select.value = state.preset;
    showToolbarError(`Could not load preset: ${err.message}`);
  }
}

function buildPresetSelect() {
  const select = $('#preset-select');
  select.innerHTML = PRESETS.map((p) => `<option value="${p.id}">${p.label}</option>`).join('');
  select.value = state.preset;
  select.addEventListener('change', () => selectPreset(select.value));
}

function applyEnv() {
  const { env } = state;
  document.documentElement.style.setProperty('--uix-gui-scale', String(env.scale));
  document.body.dataset.backdrop = env.backdrop ? 'game' : 'plain';
  document.body.dataset.dialog = env.dialog;
  $('#toolbar-scale').textContent = `GUI scale ${env.scale}`;
}

function setEnv(patch) {
  const scaleChanged = 'scale' in patch && patch.scale !== state.env.scale;
  Object.assign(state.env, patch);
  applyEnv();
  localStorage.setItem(ENV_KEY, JSON.stringify(state.env));
  if (scaleChanged) {
    closeAllFloating('scale');
    window.dispatchEvent(new Event('resize'));
  }
}

// ---------------------------------------------------------------------------------------------
// Shell + routing
// ---------------------------------------------------------------------------------------------

function buildNav() {
  const nav = $('#nav');
  nav.innerHTML = NAV_VIEWS.map((v) => `<a href="#/${v.id}" class="uix-btn uix-btn--ghost uix-btn--md" data-view="${v.id}"><span>${v.title}</span></a>`).join('');
  // Up/down arrow navigation in the sidebar.
  nav.addEventListener('keydown', (e) => {
    const links = [...nav.querySelectorAll('a')];
    const i = links.indexOf(document.activeElement);
    const d = e.key === 'ArrowDown' ? 1 : e.key === 'ArrowUp' ? -1 : 0;
    if (i < 0 || !d) return;
    e.preventDefault();
    links[(i + d + links.length) % links.length].focus();
  });
}

function viewFromHash() {
  // #/<view> or #/<view>/<section> (the in-view section nav's sub-anchor).
  const id = location.hash.replace(/^#\/?/, '').split('/')[0];
  return NAV_VIEWS.find((v) => v.id === id) ?? NAV_VIEWS[0];
}

let sectionNavCleanup = null;

function renderView(view, { keepScroll = false } = {}) {
  const content = $('#view');
  const scroll = keepScroll ? content.scrollTop : 0;
  sectionNavCleanup?.();
  sectionNavCleanup = null;
  closeAllFloating('navigate');
  if (!keepScroll) closeAllModals('navigate');
  state.view = view;
  const ctx = { theme: state.theme };
  // A fresh host per render, so listeners a view's mount() adds never outlive the view.
  const host = document.createElement('div');
  host.className = 'view-host';
  host.dataset.view = view.id;
  content.replaceChildren(host);
  try {
    host.innerHTML = view.render(ctx);
    initWidgets(host);
    view.mount?.(host, ctx);
    // Opt-in (view.sectionNav): sticky in-view list of the view's sections.
    if (view.sectionNav) sectionNavCleanup = mountSectionNav(host, content, { viewId: view.id, title: view.title, jumpTo: keepScroll ? '' : sectionFromHash() });
  } catch (err) {
    // Like the showcase: a broken view never takes the shell down.
    console.error(err);
    content.innerHTML = `<div class="uix-alert" data-tone="danger">${icon('x-circle')}<p class="uix-alert__title">View “${view.title}” failed</p><p class="uix-alert__body">${String(err.message)}</p></div>`;
  }
  content.scrollTop = scroll;
  document.querySelectorAll('#nav a').forEach((a) => {
    if (a.dataset.view === view.id) a.setAttribute('aria-current', 'page');
    else a.removeAttribute('aria-current');
  });
  document.title = `${view.title} · BetterUIX playground`;
}

function setStatus(text) {
  $('#status').textContent = text;
}

// ---------------------------------------------------------------------------------------------
// Boot
// ---------------------------------------------------------------------------------------------

async function boot() {
  Object.assign(state.env, readJson(ENV_KEY) ?? {});
  applyEnv();

  state.defaultTheme = await loadDefaultTheme();
  state.baseTheme = clone(state.defaultTheme);
  const presetId = localStorage.getItem(PRESET_KEY);
  if (presetId && presetId !== 'default' && findPreset(presetId)) {
    try {
      state.baseTheme = await loadPreset(presetId, state.defaultTheme);
      state.preset = presetId;
    } catch (err) {
      showToolbarError(`Could not load preset: ${err.message}`);
    }
  }
  // The stored theme already holds the preset plus any edits made on top of it.
  let theme = clone(state.baseTheme);
  const saved = localStorage.getItem(THEME_KEY);
  if (saved) {
    try {
      theme = parseTheme(saved, state.defaultTheme);
    } catch (err) {
      console.warn('[playground] stored theme ignored:', err.message);
    }
  }
  setTheme(theme, 'init');

  buildNav();
  buildPresetSelect();
  editor = initEditor({
    getTheme: () => state.theme,
    setTheme,
    getDefault: () => state.defaultTheme,
    getBase: () => ({ theme: state.baseTheme, label: findPreset(state.preset)?.label ?? state.preset }),
    getEnv: () => state.env,
    setEnv,
  });

  // Style exporter: capture an element's per-state look as a BetterUIX style class (ModConfig/betteruix-styles/).
  initStyleExporter({ getTheme: () => state.theme });

  document.addEventListener('uix-status', (e) => setStatus(e.detail));
  document.addEventListener('uix-mount', (e) => initWidgets(e.target));

  // Close / reopen (the in-game Close button hides the dialog).
  const dialog = $('#showcase');
  const reopen = $('#reopen');
  $('#close-showcase').addEventListener('click', () => {
    closeAllFloating('close');
    closeAllModals('close');
    dialog.hidden = true;
    reopen.hidden = false;
    reopen.focus();
  });
  reopen.addEventListener('click', () => {
    dialog.hidden = false;
    reopen.hidden = true;
    $(`#nav a[data-view="${state.view.id}"]`)?.focus();
  });

  window.addEventListener('hashchange', () => {
    const view = viewFromHash();
    // A typed / pasted section sub-anchor of the open view only scrolls; no re-render.
    const target = view === state.view && sectionFromHash() && $("#view").querySelector(`.pg-secnav a[data-section="${CSS.escape(sectionFromHash())}"]`);
    if (target) target.click();
    else renderView(view);
  });
  setStatus(IDLE_STATUS);
  // Views measure labels on a canvas at the theme's web fonts, which nothing has loaded yet on a fresh page (TODO-0435).
  await loadThemeFonts(state.theme);
  renderView(viewFromHash());
  await document.fonts?.ready;
  document.body.classList.add('is-ready');
}

boot();
