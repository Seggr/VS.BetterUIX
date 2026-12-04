import { header, section, icon, sw, slider, select, number, search } from './_html.js';

const PLAYERS = [
  ['user', 'Tyron', 'Online · Copper Crossing', '42 ms'],
  ['user', 'Saraty', 'Online · Resonance archive', '58 ms'],
  ['user', 'Elvas', 'Away · 12 min', '—'],
  ['user', 'Radfast', 'Offline · 3 days', ''],
];

const ROWS = [
  ['Copper pickaxe', 'Tool', 1, 18, 64],
  ['Flint knife', 'Tool', 1, 2, 31],
  ['Bread', 'Food', 12, 3, 100],
  ['Tin bronze ingot', 'Material', 7, 21, 100],
  ['Fire clay', 'Material', 48, 1, 100],
  ['Iron sword', 'Weapon', 1, 75, 88],
  ['Cattail roots', 'Food', 23, 1, 100],
  ['Recurve bow', 'Weapon', 1, 40, 12],
  ['Gold nugget', 'Material', 5, 30, 100],
];

export default {
  id: 'data',
  title: 'Data',
  icon: 'table',
  render() {
    const lists = `<div class="pg-grid-2">
      <div class="uix-list" data-uix="list" aria-label="Players">
        ${PLAYERS.map(([ic, t, s, m], i) => `<div class="uix-list__item"${i === 1 ? ' aria-selected="true"' : ''}${i === 3 ? ' aria-disabled="true"' : ''}>
          <span class="uix-list__avatar">${icon(ic, { size: 18 })}</span>
          <span><div class="uix-list__title">${t}</div><div class="uix-list__sub">${s}</div></span>
          <span class="uix-list__meta">${m}</span></div>`).join('')}
      </div>
      <div class="uix-list" data-uix="list" data-multiple aria-label="Mods">
        ${['BetterUIX', 'Primitive survival', 'Carry capacity', 'Expanded foods'].map((n, i) => `<div class="uix-list__item"${i < 2 ? ' aria-selected="true"' : ''}>
          <span class="uix-list__avatar">${icon(['palette', 'pickaxe', 'bookmark', 'apple'][i], { size: 18 })}</span>
          <span><div class="uix-list__title">${n}</div><div class="uix-list__sub">v${1 + i}.${i * 3}.0</div></span>
          <span class="uix-badge ${i < 2 ? 'uix-badge--success' : 'uix-badge--outline'}">${i < 2 ? 'Enabled' : 'Disabled'}</span></div>`).join('')}
      </div>
    </div>`;

    const row = (label, desc, control) => `<div class="uix-config__row"><div><div class="uix-config__label">${label}</div><div class="uix-config__desc">${desc}</div></div><div class="uix-config__control">${control}</div></div>`;
    const config = `<div class="uix-config" style="max-width:720px">
      <div class="uix-config__section">Graphics</div>
      ${row('View distance', 'Chunks rendered around the player.', `<div class="uix-slider-row" style="width:100%">${slider({ label: 'View distance', min: 64, max: 1024, step: 32, value: 256, format: '{v}', output: 'cfg-vd' })}<output id="cfg-vd"></output></div>`)}
      ${row('VSync', 'Synchronise frames with the display.', '<input type="checkbox" role="switch" class="uix-switch" checked aria-label="VSync">')}
      ${row('Max FPS', '0 = unlimited.', number({ label: 'Max FPS', value: 144, min: 0, max: 360, step: 1 }))}
      ${row('Shadow quality', 'Higher is slower.', select({ label: 'Shadow quality', options: ['Off', 'Low', 'Medium', 'High', 'Ultra'], value: 'medium' }))}
      <div class="uix-config__section">Interface</div>
      ${row('GUI scale', 'Matches the playground scale selector.', `<div class="uix-segmented" data-uix="segmented" role="radiogroup" aria-label="GUI scale"><button type="button">1</button><button type="button">1.25</button><button type="button" aria-checked="true">1.5</button><button type="button">2</button></div>`)}
      ${row('Show block info', 'HUD box for the block you look at.', sw('', { checked: true }))}
    </div>`;

    const table = `<div class="uix-table-wrap"><table class="uix-table" data-uix="table">
      <thead><tr><th>Item</th><th>Type</th><th data-type="num" class="is-num">Qty</th><th data-type="num" class="is-num">Value</th><th data-type="num">Durability</th></tr></thead>
      <tbody>${ROWS.map(([n, t, q, v, d]) => `<tr><td>${n}</td><td><span class="uix-badge uix-badge--outline">${t}</span></td><td class="is-num">${q}</td><td class="is-num" data-sort="${v}">${v} ⚙</td>
        <td data-sort="${d}"><div class="uix-progress" data-tone="${d < 25 ? 'danger' : d < 70 ? 'warning' : 'success'}" style="height:6px;min-width:90px" role="progressbar" aria-valuenow="${d}" aria-label="Durability"><div class="uix-progress__bar" style="--value:${d}%"></div></div></td></tr>`).join('')}</tbody>
    </table></div>`;

    const pickers = `<div class="pg-grid-2">
      <div class="pg-stack">
        <span class="uix-field__label">Colour picker</span>
        <div class="uix-colorpicker" data-uix="colorpicker" data-value="#6366f1"></div>
        <span class="pg-note">Value: <code data-color-out>#6366f1</code> (UixColor.ToHex format)</span>
      </div>
      <div class="pg-stack">
        <span class="uix-field__label">Icon list picker</span>
        <div class="uix-iconpick" data-uix="iconpick" data-value="pickaxe">
          ${search({ label: 'Filter icons', placeholder: 'Filter icons…' })}
          <div class="uix-iconpick__grid" role="listbox" aria-label="Icons"></div>
          <div class="pg-row" data-selected style="gap:8px"></div>
        </div>
      </div>
    </div>`;

    return header('Data', 'Lists, a settings-style config list, a sortable table and pickers (design spec).')
      + section('List / cell list', 'Single select (left, with a disabled row) and multi-select (right). ↑/↓ move, Enter/Space select.', lists)
      + section('Config list', 'Label + description on the left, control on the right, like the game\'s settings screens.', config)
      + section('Sortable data table', 'Click a header (or Enter on it) to sort; again to reverse. Sticky header, zebra rows.', table)
      + section('Colour picker & icon list picker', '', pickers);
  },
  mount(root) {
    root.addEventListener('uix-change', (e) => {
      if (e.target.matches('.uix-colorpicker')) root.querySelector('[data-color-out]').textContent = e.detail.hex;
    });
  },
};
