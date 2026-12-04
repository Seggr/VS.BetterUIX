import { header, section, btn, icon, field, select, sw } from './_html.js';
import { openModal, toast } from '../widgets/overlay.js';

const waypointForm = `
  <h4>Add waypoint</h4>
  <p class="pg-note" style="margin:0 0 12px">Content popover: elevation 3, arrow, closes on outside click / Esc.</p>
  <div class="pg-stack">
    ${field('Name', '<input class="uix-input uix-input--sm" value="Copper deposit">')}
    <div class="pg-row" style="gap:6px">${['#ef4444', '#f59e0b', '#22c55e', '#6366f1', '#a1a1aa'].map((c, i) => `<button type="button" class="uix-swatch-btn" style="--_c:${c}" aria-label="Colour ${c}"${i === 1 ? ' aria-pressed="true"' : ''}></button>`).join('')}</div>
    <div class="pg-row" style="justify-content:flex-end">${btn('Cancel', { variant: 'ghost', size: 'sm', attrs: 'data-close' })}${btn('Save', { size: 'sm', attrs: 'data-close' })}</div>
  </div>`;

export default {
  id: 'overlays',
  title: 'Overlays',
  icon: 'panel-top',
  render() {
    const modals = `<div class="pg-row">
      ${btn('Open modal', { iconName: 'layers', attrs: 'data-open="settings"' })}
      ${btn('Confirm delete…', { variant: 'danger', iconName: 'trash', attrs: 'data-open="danger"' })}
      ${btn('Long content', { variant: 'secondary', attrs: 'data-open="long"' })}
    </div>
    <p class="pg-note" style="margin-top:8px">Drag the title bar to move. Esc, the × button or a click on the overlay closes it. Tab is trapped inside; focus returns to the opener.</p>`;

    const staticModal = `<div class="pg-demo-surface" style="position:relative">
      <section class="uix-modal" style="position:relative;animation:none;margin:0 auto" aria-label="Static modal snapshot">
        <header class="uix-modal__titlebar">${icon('layers', { size: 18 })}<h3 class="uix-modal__title">Static snapshot</h3>${btn('', { variant: 'ghost', size: 'sm', iconName: 'x', attrs: 'aria-label="Close" tabindex="-1"' })}</header>
        <div class="uix-modal__body">The modal surface is the card style at elevation 4 with a title bar (drag handle, title in text-lg heading weight, ghost sm close button) and a right-aligned footer.</div>
        <footer class="uix-modal__footer">${btn('Cancel', { variant: 'ghost', attrs: 'tabindex="-1"' })}${btn('Confirm', { attrs: 'tabindex="-1"' })}</footer>
      </section>
    </div>`;

    const popovers = `<div class="pg-row">
      ${btn('Add waypoint', { variant: 'outline', iconName: 'map', attrs: 'data-uix="popover"' })}<template>${waypointForm}</template>
      ${btn('Info (top)', { variant: 'ghost', iconName: 'info', attrs: 'data-uix="popover" data-placement="top"' })}<template><h4>Popover above</h4><p class="pg-note" style="margin:0">Flips to the other side automatically when there is no room.</p></template>
    </div>`;

    return header('Overlays', 'Modal dialog and popover (design spec). Overlays live in the GUI-scaled stage, so they scale with it; the modal scrim is the overlay colour token.')
      + section('Modal', '', modals)
      + section('Modal (static snapshot)', '', staticModal)
      + section('Popover', '', popovers);
  },
  mount(root) {
    root.addEventListener('click', (e) => {
      const b = e.target.closest('[data-open]');
      if (!b) return;
      const kind = b.dataset.open;
      if (kind === 'settings') {
        openModal({
          title: 'World settings',
          iconName: 'settings',
          body: `<div class="pg-stack">
            ${field('World name', '<input class="uix-input" value="New World" autofocus>')}
            ${field('Season', select({ label: 'Season', options: ['Spring', 'Summer', 'Autumn', 'Winter'], value: 'summer' }), { hint: 'The select popover layers above the modal.' })}
            ${sw('Temporal storms', { checked: true })}
          </div>`,
          footer: `${btn('Cancel', { variant: 'ghost', attrs: 'data-close' })}${btn('Save', { attrs: 'data-close data-save' })}`,
          onClose: (r) => r === 'button' && toast({ title: 'Settings dialog closed', tone: 'info', life: 2500 }),
        });
      } else if (kind === 'danger') {
        openModal({
          title: 'Delete world?',
          iconName: 'alert-triangle',
          width: 420,
          body: '<p style="margin:0">“New World” and all of its chunks will be permanently deleted. This cannot be undone.</p>',
          footer: `${btn('Cancel', { variant: 'ghost', attrs: 'data-close autofocus' })}${btn('Delete', { variant: 'danger', iconName: 'trash', attrs: 'data-close' })}`,
        });
      } else {
        openModal({
          title: 'Changelog',
          iconName: 'file',
          body: `<div style="max-height:260px;overflow:auto" tabindex="0">${Array.from({ length: 14 }, (_, i) => `<p>Entry ${i + 1}: long modal content scrolls inside the body while the title bar and footer stay put.</p>`).join('')}</div>`,
          footer: btn('Close', { variant: 'secondary', attrs: 'data-close' }),
        });
      }
    });
  },
};
