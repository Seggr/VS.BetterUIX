// Boot: load the default theme, restore the session, render the showcase shell and route views by hash.

import { BUILTIN_DEFAULT, applyTheme, clone, parseTheme, serializeTheme } from './theme.js';
import { initEditor } from './editor.js';
import { initWidgets } from './widgets/index.js';
import { closeAllFloating, closeAllModals } from './widgets/overlay.js';
import { icon } from './icons.js';

import buttons from './views/buttons.js';
import cards from './views/cards.js';
import forms from './views/forms.js';
import selection from './views/selection.js';
import navigation from './views/navigation.js';
import feedback from './views/feedback.js';
import overlays from './views/overlays.js';
import data from './views/data.js';
import tokens from './views/tokens.js';

const VIEWS = [buttons, cards, forms, selection, navigation, feedback, overlays, data, tokens];
const THEME_KEY = 'betteruix-playground.theme';
const ENV_KEY = 'betteruix-playground.env';
const IDLE_STATUS = 'Last clicked: (nothing yet)';

const $ = (sel) => document.querySelector(sel);

const state = {
  theme: clone(BUILTIN_DEFAULT),
  defaultTheme: clone(BUILTIN_DEFAULT),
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

function setTheme(theme, reason) {
  state.theme = theme;
  applyTheme(theme);
  document.body.dataset.motion = theme.motion.enabled ? 'on' : 'off';
  $('#toolbar-theme').textContent = `theme “${theme.name}”`;
  clearTimeout(persistTimer);
  persistTimer = setTimeout(() => localStorage.setItem(THEME_KEY, serializeTheme(theme, '\n')), 250);
  if (state.view?.themeDependent && reason !== 'init') {
    clearTimeout(rerenderTimer);
    rerenderTimer = setTimeout(() => renderView(state.view, { keepScroll: true }), 120);
  }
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
  nav.innerHTML = VIEWS.map((v) => `<a href="#/${v.id}" class="uix-btn uix-btn--ghost uix-btn--md" data-view="${v.id}"><span>${v.title}</span></a>`).join('');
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
  const id = location.hash.replace(/^#\/?/, '');
  return VIEWS.find((v) => v.id === id) ?? VIEWS[0];
}

function renderView(view, { keepScroll = false } = {}) {
  const content = $('#view');
  const scroll = keepScroll ? content.scrollTop : 0;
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
  let theme = clone(state.defaultTheme);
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
  initEditor({
    getTheme: () => state.theme,
    setTheme,
    getDefault: () => state.defaultTheme,
    getEnv: () => state.env,
    setEnv,
  });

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

  window.addEventListener('hashchange', () => renderView(viewFromHash()));
  setStatus(IDLE_STATUS);
  renderView(viewFromHash());
  await document.fonts?.ready;
  document.body.classList.add('is-ready');
}

boot();
