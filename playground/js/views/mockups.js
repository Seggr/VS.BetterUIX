// Mockups view (playground only, no showcase counterpart): how every not-yet-converted vanilla window looks after its
// BetterUIX conversion. One section per batch, one card per window. The specs live in one module per batch under
// ./mockups/ (default export = array of window specs); the shared helpers in ./mockups/kit.js. Spec format, kit API and
// conventions: see mockups-handover.md in the session notes (and the header of kit.js).

import { esc, header, icon } from './_html.js';
import * as K from './mockups/kit.js';
import * as batch2 from './mockups/batch2-hud.js';
import * as batch4 from './mockups/batch4-core.js';
import * as batch5 from './mockups/batch5-text.js';
import * as batch6 from './mockups/batch6-large.js';
import * as batch7 from './mockups/batch7-admin.js';
import * as minor from './mockups/minor.js';
import * as proposals from './mockups/proposals.js';
import * as modmanager from './mockups/modmanager.js';
import * as hudlayout from './mockups/hud-layout.js';
import * as dropdownHover from './mockups/dropdown-hover.js';
import * as mapSidebarHover from './mockups/map-sidebar-hover.js';
import { sectionFromHash } from '../section-nav.js';

const BATCHES = [
  { id: 'batch2', label: 'Batch 2', title: 'High-visibility HUD', mod: batch2,
    note: 'HUD elements keep their vanilla screen anchoring and sizes; shown over a dim game-scene placeholder of a 1280 x 720 screen at GUI scale 1 (cropped to the relevant region). Hover a stat bar for its value.' },
  { id: 'batch4', label: 'Batch 4', title: 'Core windows (remaining)', mod: batch4,
    note: 'Creative inventory, character side panels + traits tab, escape menu and in-game settings. Survival inventory, character window and death screen are done (Interfaces view).' },
  { id: 'batch5', label: 'Batch 5', title: 'Text dialogs', mod: batch5, note: 'Sign / label text input, sign post, books, journal, confirm.' },
  { id: 'batch6', label: 'Batch 6', title: 'Large reworks', mod: batch6, note: 'Chat, handbook, trader, NPC dialogue, character creation and hair styling.' },
  { id: 'batch7', label: 'Batch 7', title: 'Creative / admin / dev', mod: batch7, note: 'Macro editor, command handbook, command blocks, spawner, randomizers, dungeon, teleporters, NPC activity editor, WorldEdit.' },
  { id: 'minor', label: 'Minor', title: 'Minor system dialogs', mod: minor, note: 'Disconnected, first launch info, story generation failed, confirm remapping, log viewer.' },
  { id: 'proposals', label: 'Proposals', title: 'Design proposals', mod: proposals,
    note: 'Ideas that change what vanilla shows (not 1:1 conversions): each card says what the vanilla window contains and what the proposal moves where. Same 1280 x 720 HUD frame at GUI scale 1 as batch 2.' },
  { id: 'hudlayout', label: 'HUD layout', title: 'Block info above the gear, tool mode at the crosshair', mod: hudlayout,
    note: 'Interactive layout proposal: vanilla top-centre block info + tool-mode icon vs. the icon beside the crosshair and the info panel above the temporal gear (fixed name line, height cap, held-item name lane). Pick the layout, panel content, screen and GUI scale; drag the sliders. Deep links: #/mockups/hudlayout, #/mockups/pr-blockinfo-crosshair.' },
  { id: 'modmanager', label: 'Mod manager', title: 'Installed mods: alternative layouts', mod: modmanager,
    note: 'Three alternative arrangements of the main-menu Mods window (vanilla GuiScreenMods as extended by BetterMods; the approved paint-only restyle is in Interfaces > Main menu Mods window). Every variant keeps all of its functions: update status + Update all, Find New Mods, profile tabs (applied dot, + copies, right-click rename), filter, Sort, count + bulk switch, per-mod version / switch / actions, Export / Import / Apply Profile, Open Mods Folder, Reload Mods. Design only: existing controls and registered style classes; highlighted labels are gaps. Window 920 x 640 (same footprint as the restyle), GUI scale 1, sample data; nothing is saved. Deep links: #/mockups/modmanager, #/mockups/mm-a, mm-b, mm-c.' },
  { id: 'dropdown-hover', label: 'List hover', title: 'Drop-down and menu rows: a hover you can see', mod: dropdownHover,
    note: 'Approved 2026-12-25: variant A, for drop-downs and popup / context menus (built). The old look against two variants, in every theme. Hover = surface-raised mixed 15 % to white; selected = primary 16 % (unchanged); selected with the mouse on it = the hover fill mixed 30 % to primary. Deep links: #/mockups/dropdown-hover, #/mockups/dh-default.' },
  { id: 'map-sidebar-hover', label: 'Map sidebar', title: 'World map layer sidebar: the same hover', mod: mapSidebarHover,
    note: 'Approved 2026-12-25: the see-through hover (built). Hover = a white wash at 15 % over the panel, and muted text turns to the text colour under the mouse. Composited like the game: only the panel is see-through (88 %). Deep links: #/mockups/map-sidebar-hover, #/mockups/ms-maps.' },
];

/** Each batch module: default export = array of window specs; optional `export const css` = batch-only styles. */
for (const b of BATCHES) b.specs = b.mod.default ?? [];

const PRIORITY_TONE = { P1: 'danger', P2: 'warning', P3: 'secondary' };

function card(batch, spec) {
  let stage;
  try {
    stage = spec.render();
  } catch (err) {
    console.error(`[mockups] ${spec.id}:`, err);
    stage = `<div class="uix-alert" data-tone="danger">${icon('x-circle')}<p class="uix-alert__title">Mockup failed</p><p class="uix-alert__body">${esc(err.message)}</p></div>`;
  }
  const gaps = (spec.gaps ?? []).map((g) => `<span class="mk-gap" title="${esc(K.GAPS[g] ?? g)}">${esc(K.GAPS[g] ? K.GAPS[g].split(' (')[0] : g)}</span>`).join('');
  return `<article class="mk-card" data-mockup="${esc(spec.id)}">
    <header class="mk-card__head">
      <h4 class="mk-card__title">${esc(spec.title)}</h4><code>${esc(spec.vanilla)}</code>
      <span class="uix-badge uix-badge--outline">${esc(batch.label)}${spec.assembly ? ` · ${esc(spec.assembly)}` : ''}</span>
      <span class="uix-badge uix-badge--${PRIORITY_TONE[spec.priority] ?? 'secondary'}">${esc(spec.priority ?? '?')}</span>
      <span class="uix-badge uix-badge--secondary" title="Difficulty">${esc(spec.difficulty ?? '?')}</span>
    </header>
    <p class="mk-card__uses"><b>Uses</b> ${esc((spec.controls ?? []).join(', ') || '-')}${gaps ? ` · <b>New</b> ${gaps}` : ''}</p>
    <div class="mk-card__stage">${stage}</div>
    ${spec.note ? `<p class="mk-card__note">${spec.note}</p>` : ''}
  </article>`;
}

function batchSection(batch) {
  const body = batch.specs.length
    ? `<div class="mk-cards">${batch.specs.map((s) => card(batch, s)).join('')}</div>`
    : `<div class="mk-coming">Mockups coming - ${esc(batch.note)}</div>`;
  const css = batch.mod.css ? `<style data-batch-css="${batch.id}">${batch.mod.css}</style>` : '';
  return `${css}<section class="mk-batch" data-batch="${batch.id}"><h3>${esc(batch.label)}: ${esc(batch.title)} <small>${batch.specs.length} window${batch.specs.length === 1 ? '' : 's'}</small></h3>
    ${batch.specs.length ? `<p class="pg-note">${batch.note}</p>` : ''}${body}</section>`;
}

export default {
  id: 'mockups',
  title: 'Mockups',
  icon: 'layers',
  // Title bars are laid out with the theme fonts.
  themeDependent: true,
  render({ theme }) {
    K.setup(theme);
    const total = BATCHES.reduce((n, b) => n + b.specs.length, 0);
    return header('Mockups', `How each vanilla window that is not converted yet will look after its tier C conversion (legacy migration rules: compact shell, themed title bar with the Movable switch, BetterUIX controls). 1:1 game px, live theme. ${total} mockups so far; highlighted <span class="mk-gap">labels</span> are new elements the design needs. Display only.`)
      + BATCHES.map(batchSection).join('');
  },
  mount(root) {
    const report = (detail) => root.dispatchEvent(new CustomEvent('uix-status', { bubbles: true, detail: `Last clicked: ${detail}` }));
    K.layoutTitleBars(root);
    // #/mockups/<batch id | mockup id>: scroll that batch or card into view (the view has no section nav).
    const jump = sectionFromHash();
    if (jump) requestAnimationFrame(() => root.querySelector(`[data-batch="${CSS.escape(jump)}"], [data-mockup="${CSS.escape(jump)}"]`)?.scrollIntoView({ block: 'start' }));
    document.fonts?.ready.then(() => { if (root.isConnected) K.layoutTitleBars(root); });

    root.addEventListener('click', (e) => {
      const toggle = e.target.closest('[data-toggle]');
      if (toggle) {
        const bar = toggle.closest('.uix-iface-titlebar');
        const sw = bar.querySelector('.uix-iface-switch');
        const on = sw.getAttribute('aria-checked') !== 'true';
        sw.setAttribute('aria-checked', String(on));
        report(`${bar.dataset.title}: ${on ? 'Movable' : 'Fixed'} (mockup)`);
        return;
      }
      if (e.target.closest('[data-close]')) {
        report(`${e.target.closest('.uix-iface-titlebar').dataset.title}: close (mockup)`);
        return;
      }
      const btnEl = e.target.closest('[data-report]');
      if (btnEl) report(`${btnEl.dataset.report} (mockup)`);
    });

    // Per-spec light interactivity.
    for (const batch of BATCHES) {
      for (const spec of batch.specs) {
        if (!spec.mount) continue;
        const el = root.querySelector(`[data-mockup="${CSS.escape(spec.id)}"]`);
        try {
          if (el) spec.mount(el, report);
        } catch (err) {
          console.error(`[mockups] ${spec.id} mount:`, err);
        }
      }
    }
  },
};
