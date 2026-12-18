import { header, section, btn, field, check, radio, sw, slider, number, search, select, menuItems } from './_html.js';

/** Search scopes of the trailing-action demo (UixSearchInput.ActionIcon + UixFieldActionMenu; the EvenBetterHandbook scope menu). */
const SEARCH_SCOPES = ['Everything', 'Title', 'Components', 'Body'];

export default {
  id: 'forms',
  title: 'Forms',
  icon: 'edit',
  render() {
    const checks = `<div class="pg-grid-2">
      <div class="pg-stack" role="group" aria-label="Loot filter">
        ${check('All loot', { controls: 'loot' })}
        <div class="pg-stack" style="padding-left:26px">
          ${check('Ores', { checked: true, name: 'loot' })}
          ${check('Seeds', { name: 'loot' })}
          ${check('Tools', { checked: true, name: 'loot' })}
        </div>
      </div>
      <div class="pg-stack">
        ${check('Show coordinates', { checked: true, sub: 'Displays X/Y/Z in the HUD corner.' })}
        ${check('Indeterminate (static)', { indeterminate: true })}
        ${check('Disabled', { disabled: true })}
        ${check('Disabled checked', { disabled: true, checked: true })}
      </div>
    </div>`;

    const radios = `<div class="pg-grid-2">
      <fieldset class="uix-radio-group">
        <legend class="uix-field__label">World size</legend>
        ${radio('Small', 'size', { sub: '256 000 blocks' })}
        ${radio('Medium', 'size', { checked: true, sub: '512 000 blocks' })}
        ${radio('Large', 'size', { sub: '1 024 000 blocks' })}
        ${radio('Infinite', 'size', { disabled: true, sub: 'Not available on this server' })}
      </fieldset>
      <div class="pg-stack">
        <fieldset class="uix-radio-group uix-radio-group--row">
          <legend class="uix-field__label">Difficulty</legend>
          ${radio('Peaceful', 'diff')}${radio('Normal', 'diff', { checked: true })}${radio('Hard', 'diff')}
        </fieldset>
        <span class="uix-field__label" style="margin-top:8px">Switches</span>
        ${sw('Auto-jump', { checked: true })}
        ${sw('Hold to sprint', { sub: 'Otherwise sprint toggles.' })}
        ${sw('Disabled', { disabled: true })}
        ${sw('Disabled on', { disabled: true, checked: true })}
      </div>
    </div>`;

    const sliders = `<div class="pg-grid-2">
      <div class="pg-stack">
        ${field('Field of view', `<div class="uix-slider-row">${slider({ label: 'Field of view', min: 30, max: 120, value: 90, format: '{v}°', output: 'fov-out' })}<output id="fov-out"></output></div>`, { hint: 'Tooltip shows on hover, focus and drag. Arrow keys / PageUp / Home / End.' })}
        ${field('Render distance (always-on tooltip)', `<div style="padding-top:28px">${slider({ label: 'Render distance', min: 2, max: 32, step: 2, value: 12, format: '{v} chunks', tooltip: 'always' })}</div>`)}
        ${field('Disabled', slider({ label: 'Disabled', value: 30, disabled: true }), { disabled: true })}
      </div>
      <div class="pg-stack">
        ${field('Comfortable temperature (range)', `<div class="uix-slider-row" style="padding-top:28px">${slider({ label: 'Temperature', min: -20, max: 40, value: 8, value2: 26, format: '{v} °C', tooltip: 'always', output: 'temp-out' })}</div><output id="temp-out" class="pg-note"></output>`, { hint: 'Dual thumb: the thumbs cannot cross; click the track to move the nearest one.' })}
        ${field('Price filter', `<div class="uix-slider-row">${slider({ label: 'Price', min: 0, max: 500, step: 5, value: 40, value2: 260, format: '{v} gears', output: 'price-out' })}<output id="price-out" style="min-width:16ch"></output></div>`)}
      </div>
    </div>`;

    const inputs = `<div class="pg-grid" style="--pg-min:240px">
      ${field('Player name', '<input class="uix-input" id="f-name" placeholder="e.g. Tyron" autocomplete="off">', { id: 'f-name', hint: 'Default state; focus shows the ring.' })}
      ${field('Focused (forced)', '<input class="uix-input is-focus" value="Focus ring snapshot" tabindex="-1">')}
      ${field('Server address', '<input class="uix-input" id="f-err" value="play.example:42420x" aria-invalid="true" aria-describedby="f-err-err">', { id: 'f-err', error: 'Port must be a number between 1 and 65535.' })}
      ${field('Disabled', '<input class="uix-input" value="Read only in multiplayer" disabled>', { disabled: true })}
      ${field('Small', '<input class="uix-input uix-input--sm" placeholder="sm size (h 7 × base)">')}
      ${field('Search', search({ placeholder: 'Search items…', value: 'copper' }))}
      ${field('Search with options', search({ placeholder: 'Search pages…', value: 'copper', action: { icon: 'sliders', label: 'Search options', menu: menuItems(SEARCH_SCOPES.map((label, i) => ({ label, radio: 'forms-scope', checked: i === 0 }))) } }), { hint: 'Trailing action icon inside the field (input.action) opening a menu; the clear action sits left of it.' })}
    </div>`;

    const numbers = `<div class="pg-grid" style="--pg-min:200px">
      ${field('Stack size', number({ label: 'Stack size', value: 32, min: 1, max: 64 }), { hint: '1 – 64; hold a button to repeat; ↑/↓ in the field.' })}
      ${field('Decimal step', number({ label: 'Gamma', value: 1.2, min: 0.5, max: 3, step: 0.1 }))}
      ${field('At minimum', number({ label: 'At minimum', value: 0, min: 0, max: 10 }))}
      ${field('Disabled', number({ label: 'Disabled', value: 5, disabled: true }), { disabled: true })}
    </div>`;

    const textarea = `<div class="pg-grid-2">
      ${field('Sign text', '<textarea class="uix-input uix-textarea" id="f-sign" maxlength="120" placeholder="Write something on the sign…">Welcome to the\nCopper Crossing trading post.</textarea>', { id: 'f-sign', hint: '<span data-counter="f-sign"></span>' })}
      ${field('Disabled textarea', '<textarea class="uix-input uix-textarea" disabled>Locked by the server.</textarea>', { disabled: true })}
    </div>`;

    const form = `<form class="uix-card" data-elevation="2" style="max-width:560px" onsubmit="return false">
      <h4 class="uix-card__title">Create world</h4>
      <p class="uix-card__body">A full form composed from the controls above.</p>
      <div class="uix-card__content">
        ${field('World name', '<input class="uix-input" required value="New World">')}
        <div class="pg-grid" style="--pg-min:200px">
          ${field('Game mode', select({ label: 'Game mode', options: ['Survival', 'Creative', 'Wilderness survival', { value: 'hc', label: 'Homo sapiens', disabled: true }], value: 'survival' }))}
          ${field('Seed', '<input class="uix-input" placeholder="random">')}
        </div>
        ${sw('Allow cheats', {})}
        <div class="pg-row" style="justify-content:flex-end">${btn('Cancel', { variant: 'ghost' })}${btn('Create', { attrs: 'type="submit"' })}</div>
      </div>
    </form>`;

    return header('Forms', 'Design spec for the input controls (not in C# yet). All of them use the same 2px / 2px focus ring, hairline borders inside the shape and the motion tokens.')
      + section('Checkbox', 'The parent checkbox is tri-state: it becomes indeterminate when only some children are checked.', checks)
      + section('Radio group & switch', '', radios)
      + section('Slider & range slider', 'Values snap to the step; the value tooltip fades with motion-fast and slides with easing-emphasized.', sliders)
      + section('Text input', 'States: default, focus, error (aria-invalid + message), disabled, small.', inputs)
      + section('Number input with stepper', '', numbers)
      + section('Text area', '', textarea)
      + section('Composed form', '', form);
  },
  mount(root) {
    root.querySelectorAll('[data-counter]').forEach((c) => {
      const ta = root.querySelector(`#${c.dataset.counter}`);
      const upd = () => { c.textContent = `${ta.value.length} / ${ta.maxLength}`; };
      ta.addEventListener('input', upd);
      upd();
    });
  },
};
