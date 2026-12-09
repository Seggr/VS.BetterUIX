import { header, section, btn, icon } from './_html.js';

const VARIANTS = ['primary', 'secondary', 'outline', 'ghost', 'danger'];
const SIZES = ['sm', 'md', 'lg'];
const cap = (s) => s[0].toUpperCase() + s.slice(1);

function metrics(theme) {
  const b = theme.spacing.base;
  const f = theme.typography.sizes;
  const r = theme.radii;
  return {
    sm: { h: 7 * b, px: 3 * b, fs: f.sm, r: r.md },
    md: { h: 9 * b, px: 4 * b, fs: f.base, r: r.md },
    lg: { h: 11 * b, px: 6 * b, fs: f.lg, r: r.lg },
  };
}

export default {
  id: 'buttons',
  title: 'Buttons',
  icon: 'mouse-pointer',
  themeDependent: true,
  render({ theme }) {
    const m = metrics(theme);
    const matrix = `<div class="pg-matrix" style="--pg-cols:4">
      <span></span>${SIZES.map((s) => `<span class="pg-head">${s}</span>`).join('')}<span class="pg-head">disabled</span>
      ${VARIANTS.map((v) => `<span class="pg-label">${cap(v)}</span>
        ${SIZES.map((s) => btn(`${cap(v)} ${s}`, { variant: v, size: s, attrs: `data-report="${cap(v)} ${s}"` })).join('')}
        ${btn('Disabled', { variant: v, disabled: true })}`).join('')}
    </div>`;

    const states = `<div class="pg-matrix" style="--pg-cols:5">
      <span></span>${['normal', 'hover', 'active', 'focus-visible', 'disabled'].map((s) => `<span class="pg-head">${s}</span>`).join('')}
      ${VARIANTS.map((v) => `<span class="pg-label">${cap(v)}</span>
        ${btn(cap(v), { variant: v, attrs: 'tabindex="-1"' })}
        ${btn(cap(v), { variant: v, cls: 'is-hover', attrs: 'tabindex="-1"' })}
        ${btn(cap(v), { variant: v, cls: 'is-active', attrs: 'tabindex="-1"' })}
        ${btn(cap(v), { variant: v, cls: 'is-focus', attrs: 'tabindex="-1"' })}
        ${btn(cap(v), { variant: v, disabled: true })}`).join('')}
    </div>`;

    const icons = `<div class="pg-stack">
      <div class="pg-row">
        ${btn('Download', { iconName: 'download' })}
        ${btn('Settings', { variant: 'secondary', iconName: 'settings' })}
        ${btn('Open map', { variant: 'outline', iconRight: 'external-link' })}
        ${btn('More', { variant: 'ghost', iconRight: 'chevron-down' })}
        ${btn('Delete world', { variant: 'danger', iconName: 'trash' })}
        <button type="button" class="uix-btn uix-btn--primary uix-btn--md" disabled aria-busy="true">
          <svg class="uix-spinner uix-spinner--sm" viewBox="0 0 24 24" fill="none" stroke-width="3" aria-hidden="true"><circle cx="12" cy="12" r="9" stroke="currentColor" opacity=".25"/><path d="M21 12a9 9 0 0 0-9-9" stroke="currentColor" stroke-linecap="round"/></svg>
          <span>Saving…</span></button>
      </div>
      ${SIZES.map((s) => `<div class="pg-row"><span class="pg-label">Icon ${s}</span>
        ${VARIANTS.map((v) => btn('', { variant: v, size: s, iconName: ['plus', 'settings', 'edit', 'more', 'trash'][VARIANTS.indexOf(v)], attrs: `aria-label="${cap(v)} icon" data-tooltip="${cap(v)} icon button (${s})"` })).join('')}
        ${btn('', { variant: 'outline', size: s, iconName: 'copy', disabled: true, attrs: 'aria-label="Copy (disabled)"' })}
      </div>`).join('')}
    </div>`;

    const toggles = `<div class="pg-stack">
      <div class="pg-row">
        <span class="pg-label">Toggle</span>
        ${btn('', { variant: 'ghost', iconName: 'bold', cls: 'uix-toggle', attrs: 'data-uix="toggle" aria-pressed="true" aria-label="Bold" data-tooltip="Bold" data-kbd="Ctrl+B"' })}
        ${btn('', { variant: 'ghost', iconName: 'italic', cls: 'uix-toggle', attrs: 'data-uix="toggle" aria-pressed="false" aria-label="Italic" data-tooltip="Italic" data-kbd="Ctrl+I"' })}
        ${btn('', { variant: 'ghost', iconName: 'underline', cls: 'uix-toggle', attrs: 'data-uix="toggle" aria-pressed="false" aria-label="Underline" data-tooltip="Underline" data-kbd="Ctrl+U"' })}
        ${btn('Show grid', { variant: 'outline', iconName: 'table', cls: 'uix-toggle', attrs: 'data-uix="toggle" aria-pressed="true"' })}
        ${btn('Auto-sort', { variant: 'outline', cls: 'uix-toggle', attrs: 'data-uix="toggle" aria-pressed="false"' })}
        ${btn('Locked', { variant: 'outline', cls: 'uix-toggle', disabled: true, attrs: 'aria-pressed="true"' })}
      </div>
      <div class="pg-row">
        <span class="pg-label">Group (single)</span>
        <div class="uix-toggle-group" data-uix="toggle-group" data-mode="single" role="group" aria-label="Alignment">
          ${['align-left', 'align-center', 'align-right'].map((n, i) => btn('', { variant: 'outline', iconName: n, cls: 'uix-toggle', attrs: `aria-pressed="${i === 0}" aria-label="${n}" data-tooltip="${n.replace('-', ' ')}"` })).join('')}
        </div>
        <span class="pg-label">Group (multiple)</span>
        <div class="uix-toggle-group" data-uix="toggle-group" data-mode="multiple" role="group" aria-label="Text style">
          ${btn('Bold', { variant: 'outline', size: 'sm', cls: 'uix-toggle', attrs: 'aria-pressed="true"' })}
          ${btn('Italic', { variant: 'outline', size: 'sm', cls: 'uix-toggle', attrs: 'aria-pressed="false"' })}
          ${btn('Underline', { variant: 'outline', size: 'sm', cls: 'uix-toggle', attrs: 'aria-pressed="true"' })}
        </div>
      </div>
      <div class="pg-row">
        <span class="pg-label">Segmented</span>
        <div class="uix-segmented" data-uix="segmented" role="radiogroup" aria-label="Range">
          <button type="button" data-value="day">Day</button><button type="button" data-value="week" aria-checked="true">Week</button><button type="button" data-value="month">Month</button>
        </div>
        <div class="uix-segmented" data-uix="segmented" role="radiogroup" aria-label="GUI scale">
          <button type="button">1×</button><button type="button">1.25×</button><button type="button" aria-checked="true">1.5×</button><button type="button">2×</button>
        </div>
        <div class="uix-segmented" data-uix="segmented" role="radiogroup" aria-label="Quality (disabled)" aria-disabled="true">
          <button type="button" disabled>Low</button><button type="button" aria-checked="true" disabled>High</button>
        </div>
      </div>
    </div>`;

    const table = `<table class="uix-table" style="max-width:640px">
      <thead><tr><th data-nosort>Size</th><th data-nosort>Height</th><th data-nosort>Padding X</th><th data-nosort>Font</th><th data-nosort>Radius</th><th data-nosort>C#</th></tr></thead>
      <tbody>${SIZES.map((s) => `<tr><td>${s}</td><td class="is-num">${m[s].h}px</td><td class="is-num">${m[s].px}px</td><td class="is-num">${m[s].fs}px</td><td class="is-num">${m[s].r}px</td>
        <td class="pg-note">${{ sm: 'Spacing.Get(7), Get(3), Sizes.Sm, Radii.Md', md: 'Spacing.Get(9), Get(4), Sizes.Base, Radii.Md', lg: 'Spacing.Get(11), Get(6), Sizes.Lg, Radii.Lg' }[s]}</td></tr>`).join('')}</tbody>
    </table>`;

    return header('Buttons', 'UixButton is shipped: these mirror UixButtonStyles exactly (variant colours are derived with the same Lighten/Darken maths in theme.js). Active presses 1px down (OffsetY), disabled is 50% opacity, keyboard focus shows the 2px ring 2px outside.')
      + section('Variants × sizes', 'Hover, press and Tab through them. Elevation: filled 1 → hover 2 → active 0; secondary 1 → 1 → 0; outline / ghost 0.', matrix)
      + section('State snapshot', 'Forced states for side-by-side review (classes <code>is-hover</code>, <code>is-active</code>, <code>is-focus</code>).', states)
      + section('Icons, icon buttons, busy', 'Icon buttons are square (width = height). Icons are 0.95 × the size\'s font size snapped to the icon scale: sm 14, md 16, lg 20.', icons)
      + section('Toggle button, toggle group, segmented control', 'Design spec (not in C# yet): pressed toggles use a primary-tinted raised fill; the segmented thumb slides with easing-emphasized.', toggles)
      + section('Metrics', 'Unscaled pixels from the current theme (multiply by GUI scale in game).', table);
  },
  mount(root) {
    root.addEventListener('click', (e) => {
      const b = e.target.closest('.uix-btn');
      if (!b || b.disabled) return;
      const label = b.dataset.report || b.getAttribute('aria-label') || b.textContent.trim();
      root.dispatchEvent(new CustomEvent('uix-status', { bubbles: true, detail: `Last clicked: ${label}` }));
    });
  },
};
