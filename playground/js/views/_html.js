// Small HTML builders shared by the views (string templates; widgets attach via data-uix).

import { icon } from '../icons.js';

/** UixButton.IconSize per button size (0.95 x font snapped to the icon scale, TY-09 / D19). */
const BUTTON_ICON_SIZE = { sm: 14, md: 16, lg: 20 };

export { icon };

export const esc = (s) => String(s).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

export function header(title, text) {
  return `<header class="view-header"><h2>${title}</h2><p>${text}</p></header>`;
}

export function section(title, note, body) {
  return `<section class="pg-section"><h3>${title}</h3>${note ? `<p class="pg-note">${note}</p>` : ''}${body}</section>`;
}

/** Button variants registered in C# as button.{variant} (UixButtonStyles.ClassName). */
export const BUTTON_STYLE_VARIANTS = ['primary', 'secondary', 'outline', 'ghost', 'danger'];

/**
 * data-uix-style attribute for a registered style class (audit CL-08: every demo element names its class so the Style
 * exporter restyles it instead of exporting custom.*). Empty when cls is falsy.
 */
export const styleAttr = (cls) => (cls ? ` data-uix-style="${cls}"` : '');

/** The checked-state class of a checkbox / radio / switch input (checkbox / checkbox.checked ...). */
export const checkStyle = (kind, checked) => (checked ? `${kind}.checked` : kind);

/** UixButton: variant primary|secondary|outline|ghost|danger, size sm|md|lg. Tagged button.{variant} (unless attrs names a class). */
export function btn(label, { variant = 'primary', size = 'md', iconName, iconRight, disabled = false, cls = '', attrs = '' } = {}) {
  const iconOnly = !label && iconName;
  // An icon-only ghost "x" is a close button: the shared close recipe button.close (UixCloseButtonStyles, audit CO-01).
  const isClose = iconOnly && iconName === 'x' && variant === 'ghost';
  const tag = attrs.includes('data-uix-style') ? '' : isClose ? styleAttr('button.close')
    : BUTTON_STYLE_VARIANTS.includes(variant) ? styleAttr(`button.${variant}`) : '';
  return `<button type="button" class="uix-btn uix-btn--${variant} uix-btn--${size}${iconOnly ? ' uix-btn--icon' : ''} ${cls}"${tag} ${disabled ? 'disabled' : ''} ${attrs}>${iconName ? icon(iconName, { size: BUTTON_ICON_SIZE[size] ?? 16 }) : ''}${label ? `<span>${label}</span>` : ''}${iconRight ? icon(iconRight, { size: BUTTON_ICON_SIZE[size] ?? 16 }) : ''}</button>`;
}

export function spinner(size = '') {
  return `<svg class="uix-spinner${size ? ` uix-spinner--${size}` : ''}" viewBox="0 0 24 24" fill="none" stroke-width="3" role="status" aria-label="Loading"><circle cx="12" cy="12" r="9" stroke="currentColor" opacity=".22"/><path d="M21 12a9 9 0 0 0-9-9" stroke="currentColor" stroke-linecap="round"/></svg>`;
}

export function field(label, control, { hint = '', error = '', id = '', disabled = false } = {}) {
  return `<div class="uix-field${disabled ? ' is-disabled' : ''}">
    <label class="uix-field__label" data-uix-style="label"${id ? ` for="${id}"` : ''}>${label}</label>
    ${control}
    ${error ? `<span class="uix-field__error" data-uix-style="label.danger" id="${id}-err">${icon('x-circle', { size: 14 })}${error}</span>` : hint ? `<span class="uix-field__hint" data-uix-style="label.muted">${hint}</span>` : ''}
  </div>`;
}

/** styleClass: the trigger's class (library UixSelect = input; castable vanilla dropdowns, e.g. BetterMods = dropdown). */
export function select({ label, options, value = '', placeholder = 'Select…', disabled = false, multiple = false, styleClass = 'input' }) {
  const opts = options.map((o) => (typeof o === 'string' ? { value: o.toLowerCase().replace(/\W+/g, '-'), label: o } : o));
  const optHtml = opts.map((o) => `<div data-value="${o.value}"${o.icon ? ` data-icon="${o.icon}"` : ''}${o.hint ? ` data-hint="${o.hint}"` : ''}${o.disabled ? ' data-disabled' : ''}>${o.label}</div>`).join('');
  if (multiple) {
    return `<div class="uix-select uix-multiselect" data-uix="multiselect" data-label="${label}" data-value="${value}">
      <div class="uix-input uix-select__trigger"${styleAttr(styleClass)} role="combobox" tabindex="0" aria-haspopup="listbox" aria-expanded="false" aria-label="${label}">
        <span class="uix-multiselect__chips" data-placeholder="${placeholder}"></span>${icon('chevron-down')}
      </div>
      <div class="uix-select__options" hidden>${optHtml}</div>
    </div>`;
  }
  return `<div class="uix-select" data-uix="select" data-label="${label}" data-placeholder="${placeholder}"${value ? ` data-value="${value}"` : ''}>
    <button type="button" class="uix-input uix-select__trigger"${styleAttr(styleClass)} aria-haspopup="listbox" aria-expanded="false" aria-label="${label}" ${disabled ? 'disabled' : ''}>
      <span class="uix-select__value"></span>${icon('chevron-down')}
    </button>
    <div class="uix-select__options" hidden>${optHtml}</div>
  </div>`;
}

export function slider({ label, min = 0, max = 100, step = 1, value = 50, value2, format = '{v}', tooltip = '', disabled = false, output = '' }) {
  return `<div class="uix-slider" data-uix="slider" aria-label="${label}" data-min="${min}" data-max="${max}" data-step="${step}" data-value="${value}"${value2 !== undefined ? ` data-value2="${value2}"` : ''} data-format="${format}"${tooltip ? ` data-tooltip="${tooltip}"` : ''}${disabled ? ' data-disabled' : ''}${output ? ` data-output="${output}"` : ''}></div>`;
}

export function check(label, { checked = false, disabled = false, indeterminate = false, sub = '', name = '', controls = '' } = {}) {
  return `<label class="uix-check"><input type="checkbox" class="uix-checkbox"${styleAttr(checkStyle('checkbox', checked))}${checked ? ' checked' : ''}${disabled ? ' disabled' : ''}${indeterminate ? ' data-indeterminate' : ''}${name ? ` name="${name}"` : ''}${controls ? ` data-controls="${controls}"` : ''}><span>${label}${sub ? `<small>${sub}</small>` : ''}</span></label>`;
}

export function radio(label, name, { checked = false, disabled = false, sub = '' } = {}) {
  return `<label class="uix-check"><input type="radio" class="uix-radio"${styleAttr(checkStyle('radio', checked))} name="${name}"${checked ? ' checked' : ''}${disabled ? ' disabled' : ''}><span>${label}${sub ? `<small>${sub}</small>` : ''}</span></label>`;
}

export function sw(label, { checked = false, disabled = false, sub = '' } = {}) {
  return `<label class="uix-check"><input type="checkbox" role="switch" class="uix-switch"${styleAttr(checkStyle('switch', checked))}${checked ? ' checked' : ''}${disabled ? ' disabled' : ''}><span>${label}${sub ? `<small>${sub}</small>` : ''}</span></label>`;
}

export function number({ label, value = 0, min = '', max = '', step = 1, disabled = false, invalid = false }) {
  return `<div class="uix-input-group uix-number${disabled ? ' is-disabled' : ''}" data-uix="number"${styleAttr(invalid ? 'input.invalid' : 'input')}${invalid ? ' aria-invalid="true"' : ''}>
    <button type="button" class="uix-number__step" data-uix-style="input.stepper" tabindex="-1" aria-label="Decrease">${icon('minus', { size: 14 })}</button>
    <input type="number" aria-label="${label}" value="${value}" min="${min}" max="${max}" step="${step}"${disabled ? ' disabled' : ''}>
    <button type="button" class="uix-number__step" data-uix-style="input.stepper" tabindex="-1" aria-label="Increase">${icon('plus', { size: 14 })}</button>
  </div>`;
}

/**
 * Search input (UixSearchInput): leading search icon, the clear action (input.action) while it has text, and optionally a trailing
 * action icon at the right end (`action`: { icon, label, menu } = UixSearchInput.ActionIcon + UixFieldActionMenu: an input.action
 * button opening `menu` (menuItems html) at bottom-end); the clear action then sits left of it.
 */
export function search({ label = 'Search', placeholder = 'Search…', value = '', action = null } = {}) {
  const trailing = action
    ? `<button type="button" class="uix-input-group__action" data-uix-style="input.action" data-uix="menu" data-placement="bottom-end" aria-label="${action.label}" data-tooltip="${action.label}">${icon(action.icon)}</button><template>${action.menu}</template>`
    : '';
  return `<div class="uix-input-group" data-uix="search" data-uix-style="input" role="search">
    ${icon('search')}
    <input type="search" aria-label="${label}" placeholder="${placeholder}" value="${value}">
    <button type="button" class="uix-input-group__action" data-uix-style="input.action" data-clear aria-label="Clear search">${icon('x', { size: 14 })}</button>${trailing}
  </div>`;
}

export function menuItems(items) {
  return items.map((it) => {
    if (it === '-') return '<div class="uix-menu__sep" role="separator"></div>';
    if (typeof it === 'string') return `<div class="uix-menu__label">${it}</div>`;
    const role = it.checkbox !== undefined ? 'menuitemcheckbox' : it.radio ? 'menuitemradio' : 'menuitem';
    const checked = it.checkbox !== undefined ? ` aria-checked="${!!it.checkbox}"` : it.radio ? ` aria-checked="${!!it.checked}" data-group="${it.radio}"` : '';
    return `<div class="uix-menu__item${it.danger ? ' uix-menu__item--danger' : ''}" role="${role}"${checked}${it.disabled ? ' aria-disabled="true"' : ''}>
      ${it.checkbox !== undefined || it.radio ? icon('check', { cls: 'uix-menu__check' }) : it.icon ? icon(it.icon) : ''}
      <span>${it.label}</span>${it.kbd ? `<span class="uix-menu__shortcut">${it.kbd}</span>` : ''}
    </div>`;
  }).join('');
}
