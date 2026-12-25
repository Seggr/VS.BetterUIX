import { header, section, btn, field, select, menuItems, icon } from './_html.js';

const ITEMS = [
  { value: 'copper', label: 'Copper ingot', icon: 'coin', hint: '×24' },
  { value: 'tin', label: 'Tin bismuth', icon: 'gem', hint: '×8' },
  { value: 'bronze', label: 'Tin bronze', icon: 'shield', hint: '×3' },
  { value: 'iron', label: 'Iron bloom', icon: 'hammer', hint: '×0', disabled: true },
  { value: 'gold', label: 'Gold nugget', icon: 'star', hint: '×12' },
  { value: 'silver', label: 'Silver nugget', icon: 'star', hint: '×5' },
];

const MENU = [
  'Item',
  { label: 'Open', icon: 'folder', kbd: 'Enter' },
  { label: 'Rename', icon: 'edit', kbd: 'F2' },
  { label: 'Duplicate', icon: 'copy', kbd: 'Ctrl+D' },
  { label: 'Share (offline)', icon: 'external-link', disabled: true },
  '-',
  { label: 'Pin to hotbar', checkbox: true },
  { label: 'Show tooltip', checkbox: false },
  '-',
  { label: 'Delete', icon: 'trash', kbd: 'Del', danger: true },
];

export default {
  id: 'selection',
  title: 'Selection',
  icon: 'list',
  render() {
    const selects = `<div class="pg-grid" style="--pg-min:230px">
      ${field('Language', select({ label: 'Language', options: ['English', 'Deutsch', 'Français', 'Español', 'Polski', 'Русский', '日本語'], placeholder: 'Choose a language' }), { hint: 'Placeholder state. Type to jump; ↑/↓, Enter, Esc.' })}
      ${field('Material', select({ label: 'Material', options: ITEMS, value: 'bronze' }), { hint: 'Icons, hints, a disabled option.' })}
      ${field('Disabled', select({ label: 'Disabled', options: ['Survival'], value: 'survival', disabled: true }), { disabled: true })}
    </div>`;

    const multi = `<div class="pg-grid-2">
      ${field('Allowed metals', select({ label: 'Allowed metals', options: ITEMS, value: 'copper,gold', multiple: true, placeholder: 'Pick metals…' }), { hint: 'Options toggle without closing; chips remove with × or Backspace.' })}
      <div class="pg-stack">
        <span class="uix-field__label">Filter chips</span>
        <div class="pg-row" style="gap:6px">
          ${['Ores', 'Tools', 'Food', 'Seeds', 'Blocks'].map((c, i) => `<button type="button" class="uix-chip" aria-pressed="${i < 2}" data-uix-style="${i < 2 ? 'chip.selected' : 'chip'}">${i < 2 ? icon('check') : ''}${c}</button>`).join('')}
        </div>
        <span class="uix-field__label">Removable chips</span>
        <div class="pg-row" style="gap:6px">
          ${['Tyron', 'Saraty', 'Elvas', 'Radfast'].map((c) => `<span class="uix-chip" data-uix-style="chip">${icon('user')}${c}<button type="button" class="uix-chip__remove" aria-label="Remove ${c}">${icon('x', { size: 12, stroke: 2.5 })}</button></span>`).join('')}
          <span class="uix-chip" data-uix-style="chip" aria-disabled="true">${icon('user')}Locked<button type="button" class="uix-chip__remove" aria-label="Remove Locked" disabled>${icon('x', { size: 12, stroke: 2.5 })}</button></span>
        </div>
      </div>
    </div>`;

    const menus = `<div class="pg-row pg-row--top" style="gap:32px">
      <div class="pg-stack">
        <span class="uix-field__label">List menu (static)</span>
        <div class="uix-menu uix-menu--static" role="menu" aria-label="Item actions" data-static-menu>${menuItems(MENU)}</div>
      </div>
      <div class="pg-stack" style="flex:1;min-width:260px">
        <span class="uix-field__label">Dropdown menu</span>
        <div class="pg-row">
          ${btn('Actions', { variant: 'outline', iconRight: 'chevron-down', attrs: 'data-uix="menu"' })}
          <template>${menuItems(MENU)}</template>
          ${btn('', { variant: 'ghost', iconName: 'more', attrs: 'data-uix="menu" data-placement="bottom-end" aria-label="More options" data-tooltip="More options"' })}
          <template>${menuItems(['Sort by', { label: 'Name', radio: 'sort', checked: true }, { label: 'Quantity', radio: 'sort' }, { label: 'Value', radio: 'sort' }, '-', { label: 'Group stacks', checkbox: true }])}</template>
        </div>
        <span class="uix-field__label" style="margin-top:12px">Context menu</span>
        <div class="uix-context-target" data-uix="contextmenu" tabindex="0" aria-label="Context menu area">
          <span>Right-click here (or focus + Shift+F10)</span>
          <template>${menuItems(['Block', { label: 'Inspect', icon: 'eye' }, { label: 'Copy coordinates', icon: 'copy', kbd: 'Ctrl+C' }, { label: 'Waypoint here', icon: 'map' }, '-', { label: 'Break block', icon: 'pickaxe', danger: true }])}</template>
        </div>
      </div>
    </div>`;

    return header('Selection', 'Select, multi-select with chips, list menus, dropdown and context menus. Floating layers use elevation 3, the raised-card gradient, radius-md and open with easing-emphasized (motion-normal).')
      + section('Select / dropdown', '', selects)
      + section('Multi-select & chips', '', multi)
      + section('Menus', 'Items: hover/keyboard highlight is surface-raised lightened 15 % (the menu itself is surface-raised); danger items tint red; checkbox / radio items show a primary check.', menus);
  },
  mount(root) {
    const menu = root.querySelector('[data-static-menu]');
    const items = [...menu.querySelectorAll('.uix-menu__item')].filter((n) => n.getAttribute('aria-disabled') !== 'true');
    items.forEach((n, i) => { n.tabIndex = i === 0 ? 0 : -1; });
    menu.addEventListener('keydown', (e) => {
      const i = items.indexOf(document.activeElement);
      const d = e.key === 'ArrowDown' ? 1 : e.key === 'ArrowUp' ? -1 : 0;
      if (i >= 0 && d) {
        e.preventDefault();
        const n = items[(i + d + items.length) % items.length];
        items.forEach((x) => { x.tabIndex = x === n ? 0 : -1; });
        n.focus();
      } else if (i >= 0 && (e.key === 'Enter' || e.key === ' ')) {
        e.preventDefault();
        items[i].click();
      }
    });
    menu.addEventListener('click', (e) => {
      const n = e.target.closest('.uix-menu__item');
      if (!n || n.getAttribute('aria-disabled') === 'true') return;
      if (n.getAttribute('role') === 'menuitemcheckbox') n.setAttribute('aria-checked', String(n.getAttribute('aria-checked') !== 'true'));
      root.dispatchEvent(new CustomEvent('uix-status', { bubbles: true, detail: `Menu: ${n.querySelector('span')?.textContent.trim()}` }));
    });
    // Filter chips: swap the check icon in/out.
    root.addEventListener('click', (e) => {
      const chip = e.target.closest('button.uix-chip[aria-pressed]');
      if (!chip) return;
      requestAnimationFrame(() => {
        const on = chip.getAttribute('aria-pressed') === 'true';
        chip.querySelector('.uix-icon')?.remove();
        if (on) chip.insertAdjacentHTML('afterbegin', icon('check'));
      });
    });
  },
};
