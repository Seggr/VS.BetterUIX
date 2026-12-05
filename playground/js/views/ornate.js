import { check, esc, header, section } from './_html.js';
import {
  ORNATE_CUSTOM_EXAMPLES, ORNATE_METRICS, ORNATE_SMALL_CAPS_SCALE, applyOrnateCapShift, loadOrnatePalettes, loadedOrnatePalettes, ornateBtn,
  ornatePaletteFromColor, ornatePaletteVars, ornateShadowVars,
} from '../ornate.js';

const SIZES = ['sm', 'md', 'lg'];
const SIZE_LABELS = { sm: 'Small', md: 'Medium', lg: 'Large' };

function menu(palettes) {
  return `<div class="pg-stack pg-ornate-stack">${palettes.map((p) => ornateBtn(p.label, { palette: p.name, attrs: `data-report="Ornate ${p.label} md"` })).join('')}</div>`;
}

function sizes(palettes) {
  const p = palettes.find((x) => x.name === 'quests') ?? palettes[0];
  const spells = palettes.find((x) => x.name === 'spells') ?? palettes[0];
  return `<div class="pg-stack pg-ornate-stack">
    ${SIZES.map((s) => ornateBtn(SIZE_LABELS[s], { palette: p.name, size: s, attrs: `data-report="Ornate ${p.label} ${s}"` })).join('')}
    ${ornateBtn('Disabled', { palette: spells.name, disabled: true })}
  </div>`;
}

function states(palettes) {
  const cols = ['normal', 'hover', 'active', 'focus-visible', 'disabled'];
  return `<div class="pg-matrix pg-ornate-stack" style="--pg-cols:5">
    <span></span>${cols.map((c) => `<span class="pg-head">${c}</span>`).join('')}
    ${palettes.map((p) => `<span class="pg-label">${p.label}</span>
      ${ornateBtn(p.label, { palette: p.name, size: 'sm', attrs: 'tabindex="-1"' })}
      ${ornateBtn(p.label, { palette: p.name, size: 'sm', cls: 'is-hover', attrs: 'tabindex="-1"' })}
      ${ornateBtn(p.label, { palette: p.name, size: 'sm', cls: 'is-active', attrs: 'tabindex="-1"' })}
      ${ornateBtn(p.label, { palette: p.name, size: 'sm', cls: 'is-focus', attrs: 'tabindex="-1"' })}
      ${ornateBtn(p.label, { palette: p.name, size: 'sm', disabled: true })}`).join('')}
  </div>`;
}

/** Picker state (kept across re-renders): panel, optional frame and ink (null = derived / default). */
const picker = { panel: '#6e1a22', frame: null, ink: null, frameValue: '#a9b0ba', inkValue: '#f2e6c8' };

function customExamples() {
  return `<div class="pg-stack pg-ornate-stack">${ORNATE_CUSTOM_EXAMPLES.map((x) => {
    const pal = ornatePaletteFromColor(x.panel, x.frame ?? null);
    return ornateBtn(x.label, { custom: pal, attrs: `data-report="Ornate ${x.label} (${esc(pal.name)}) md"` });
  }).join('')}</div>`;
}

const colorInput = (key, value, label) =>
  `<div class="pg-field"><label for="orn-pick-${key}">${label}</label><div class="pg-colorfield">
    <input type="color" id="orn-pick-${key}" data-orn-pick="${key}" value="${value}" aria-label="${label} colour"></div></div>`;

function pickerPreview() {
  const pal = ornatePaletteFromColor(picker.panel, picker.frame, picker.ink);
  const swatches = ['panel', 'panel-dark', 'ink', 'frame-light', 'frame-mid', 'frame-dark', 'line', 'vignette', 'gem-core', 'gem-core-dark']
    .map((k) => `<span title="${k}" style="display:inline-flex;align-items:center;gap:4px;margin-right:10px"><span style="width:14px;height:14px;border-radius:3px;border:1px solid #0006;background:var(--orn-${k})"></span><code>${k} ${pal[k]}</code></span>`)
    .join('');
  return `<div class="pg-stack pg-ornate-stack">${ornateBtn('Custom colour', { custom: pal, attrs: `data-report="Ornate custom (${esc(pal.name)})"` })}</div>
    <p class="pg-note" style="${ornatePaletteVars(pal)}">name <code>${esc(pal.name)}</code><br>${swatches}</p>`;
}

function customPicker() {
  return `<div class="pg-stack">
      <div class="pg-row">${colorInput('panel', picker.panel, 'Panel')}</div>
      <div class="pg-row">${colorInput('frame', picker.frameValue, 'Frame')}${check('Custom frame', { checked: !!picker.frame, name: 'orn-pick-frame-on' })}</div>
      <div class="pg-row">${colorInput('ink', picker.inkValue, 'Ink')}${check('Custom ink', { checked: !!picker.ink, name: 'orn-pick-ink-on' })}</div>
    </div>
    <div data-orn-preview>${pickerPreview()}</div>`;
}

function metricsTable() {
  return `<table class="uix-table" style="max-width:720px">
    <thead><tr><th data-nosort>Size</th><th data-nosort>Height</th><th data-nosort>Min width</th><th data-nosort>Padding X</th><th data-nosort>Font</th><th data-nosort>Small caps</th><th data-nosort>Rim</th><th data-nosort>Cut</th><th data-nosort>Line inset / width</th><th data-nosort>Gem</th></tr></thead>
    <tbody>${SIZES.map((s) => {
      const m = ORNATE_METRICS[s];
      return `<tr><td>${s}</td><td class="is-num">${m.h}px</td><td class="is-num">${m.minW}px</td><td class="is-num">${m.px}px</td><td class="is-num">${m.fs}px</td><td class="is-num">${+(m.fs * ORNATE_SMALL_CAPS_SCALE).toFixed(2)}px</td><td class="is-num">${m.rim}px</td><td class="is-num">${m.cut}px</td><td class="is-num">${m.lo}px / ${m.lw}px</td><td class="is-num">${m.gem}px</td></tr>`;
    }).join('')}</tbody>
  </table>`;
}

function content(palettes) {
  return section('Menu (md)', 'Every built-in palette. Hover brightens the panel (1.14) and lifts it 1px; press darkens it (0.82) and moves it 1px down; Tab shows the chamfered frame-light focus ring.', menu(palettes))
    + section('Sizes and disabled', 'sm / md / lg at their minimum (auto) width, about 5:1, and a disabled md bar (50% opacity).', sizes(palettes))
    + section('Custom colours', 'UixOrnatePalette.FromColor(panel, frame?, ink?): everything else is derived from the panel (frame defaults to the built-in gold; ink to gold on dark panels, dark brown with the reversed emboss on light ones). C#: <code>button.SetColor(panel, frame, ink)</code> or <code>AddUixOrnateButton(text, onClick, bounds, color)</code>. Same examples as the showcase.', customExamples())
    + section('Colour picker', 'Live FromColor preview (same maths as C#). Leave frame / ink unticked for the derived defaults.', customPicker())
    + section('State snapshot', 'Forced states (classes <code>is-hover</code>, <code>is-active</code>, <code>is-focus</code>) at sm.', states(palettes))
    + section('Metrics', `UixOrnateButtonStyles.Metrics in unscaled pixels (multiplied by the GUI scale in game). Fixed, not theme tokens. Small caps = font &times; <code>SmallCapsScale</code> (${ORNATE_SMALL_CAPS_SCALE}).`, metricsTable());
}

export default {
  id: 'ornate-buttons',
  title: 'Ornate buttons',
  icon: 'gem',
  // The palettes are fixed, but the rim's drop-shadow uses the theme's elevation tokens.
  themeDependent: true,
  render({ theme }) {
    const palettes = loadedOrnatePalettes();
    return `<div class="pg-ornate" style="${ornateShadowVars(theme)}">`
      + header('Ornate buttons', `UixOrnateButton: fixed-palette fantasy menu bars (not theme-derived) from <code>ornate-palettes.json</code> = <code>UixOrnatePaletteJson.Serialize()</code>. Chamfered two-tone bevelled frame, vignetted panel, thin inset line, diamond gems and an embossed small-caps label (each word's first letter a full capital, the rest capitals at <code>SmallCapsScale</code> = ${ORNATE_SMALL_CAPS_SCALE}&times;, drawn as explicit spans); no icons. Style classes <code>button.ornate.{palette}</code>; custom colours via <code>UixOrnatePalette.FromColor</code>.`)
      + `<div data-ornate-body>${palettes ? content(palettes) : '<p class="pg-note">Loading ornate-palettes.json…</p>'}</div>`
      + '</div>';
  },
  async mount(root) {
    root.addEventListener('click', (e) => {
      const b = e.target.closest('.uix-btn--ornate');
      if (!b || b.disabled) return;
      const label = b.dataset.report || b.textContent.trim();
      root.dispatchEvent(new CustomEvent('uix-status', { bubbles: true, detail: `Last clicked: ${label}` }));
    });
    const update = () => {
      const preview = root.querySelector('[data-orn-preview]');
      if (preview) { preview.innerHTML = pickerPreview(); applyOrnateCapShift(preview); }
    };
    root.addEventListener('input', (e) => {
      const key = e.target.dataset?.ornPick;
      if (!key) return;
      if (key === 'panel') picker.panel = e.target.value;
      if (key === 'frame') { picker.frameValue = e.target.value; if (picker.frame) picker.frame = e.target.value; }
      if (key === 'ink') { picker.inkValue = e.target.value; if (picker.ink) picker.ink = e.target.value; }
      update();
    });
    root.addEventListener('change', (e) => {
      if (e.target.name === 'orn-pick-frame-on') { picker.frame = e.target.checked ? picker.frameValue : null; update(); }
      if (e.target.name === 'orn-pick-ink-on') { picker.ink = e.target.checked ? picker.inkValue : null; update(); }
    });
    if (loadedOrnatePalettes()) { applyOrnateCapShift(root); return; }
    const body = root.querySelector('[data-ornate-body]');
    try {
      const palettes = await loadOrnatePalettes();
      if (body.isConnected) { body.innerHTML = content(palettes); applyOrnateCapShift(body); }
    } catch (err) {
      body.innerHTML = `<p class="pg-note">Could not load ornate-palettes.json: ${String(err.message)}</p>`;
    }
  },
};
