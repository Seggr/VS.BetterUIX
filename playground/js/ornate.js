// Ornate (fantasy menu-bar) buttons: UixOrnateButton / UixOrnateButtonStyles / UixOrnament.
// Palettes are fixed (not theme-derived) and come from ornate-palettes.json, which is byte-for-byte
// UixOrnatePaletteJson.Serialize() of UixOrnatePalette.All. Loading it installs one
// .uix-btn--ornate-<name> rule per palette (palette colours as --orn-* custom properties);
// css/controls.css draws the layers from those properties.

import { sampleElevation } from './theme.js';
import * as C from './color.js';

const PALETTE_FILE = 'ornate-palettes.json';
const PALETTE_KEYS = ['panel', 'panel-dark', 'ink', 'ink-shadow', 'ink-highlight', 'frame-light', 'frame-mid',
  'frame-dark', 'line', 'vignette', 'gem-core', 'gem-core-dark'];

/** UixOrnateButtonStyles.Metrics (unscaled px): height, min width, padding x, font, rim, cut, line inset/width, gem. */
export const ORNATE_METRICS = {
  sm: { h: 33, minW: 180, px: 24, fs: 13, rim: 2, cut: 7, lo: 3.25, lw: 1, gem: 8 },
  md: { h: 44, minW: 240, px: 30, fs: 17, rim: 2.25, cut: 10, lo: 4.25, lw: 1.25, gem: 10 },
  lg: { h: 55, minW: 300, px: 36, fs: 21, rim: 2.75, cut: 12, lo: 5.25, lw: 1.5, gem: 12 },
};

/**
 * UixOrnateButtonStyles.SmallCapsScale: small capitals are drawn at this fraction of the label size. Applied as
 * explicit spans (not synthesized font-variant: small-caps) so the ratio matches the C# bake exactly.
 */
export const ORNATE_SMALL_CAPS_SCALE = 0.70;

/** UixOrnateButtonStyles.For: elevation per state (normal / hover / active / disabled). */
export const ORNATE_ELEVATION = { n: 2, h: 3, a: 1, d: 0 };

/**
 * UixOrnatePalette.FromColor constants (same names and values as the C# consts). The built-in colours it starts
 * from (Adventure's gold frame, gems, ink and emboss; Quests' ink and reversed emboss) are ORNATE_FROM_COLOR_BASE.
 */
export const ORNATE_FROM_COLOR = {
  lightPanelLuminance: 0.18,
  darkPanelShade: 0.37,
  lightPanelShade: 0.2,
  frameLightAmount: 0.45,
  frameDarkAmount: 0.44,
  gemCoreShade: 0.15,
  gemCoreDarkShade: 0.78,
  lightLineMix: 0.5,
  lightVignetteShade: 0.1,
};

/** UixOrnatePalette.Adventure / Quests colours used by FromColor (must equal ornate-palettes.json). */
const ORNATE_FROM_COLOR_BASE = {
  frameLight: '#f3d68a', frameMid: '#c9a14a', frameDark: '#7a5a22', gemCore: '#6b4a18', gemCoreDark: '#1e1206',
  goldInk: '#e8cf8a', inkShadow: '#000000bf', inkHighlight: '#fff0c82e',
  darkInk: '#3a2a18', reversedInkShadow: '#fffae8b3', reversedInkHighlight: '#00000026',
};

/** Custom colour examples shared with the C# showcase (OrnateButtonsView). */
export const ORNATE_CUSTOM_EXAMPLES = [
  { label: 'Crimson', panel: '#6e1a22' },
  { label: 'Teal', panel: '#1d4f4f' },
  { label: 'Slate', panel: '#3a4350', frame: '#a9b0ba' },
];

const asColor = (c) => (typeof c === 'string' ? C.parseHex(c) : c);

/**
 * UixOrnatePalette.FromColor with the same maths (float32 channel ops, see color.js). Colours are hex strings or
 * { r, g, b, a } objects; frame / ink / name may be null. Returns a palette in the ornate-palettes.json shape
 * (kebab-case keys, hex values as UixColor.ToHex), so it can be compared with UixOrnatePaletteJson.Serialize.
 */
export function ornatePaletteFromColor(panel, frame = null, ink = null, name = null) {
  const K = ORNATE_FROM_COLOR;
  const B = Object.fromEntries(Object.entries(ORNATE_FROM_COLOR_BASE).map(([k, v]) => [k, C.parseHex(v)]));
  const p = asColor(panel);
  const fr = frame == null ? null : asColor(frame);
  const ik = ink == null ? null : asColor(ink);

  let frameLight = B.frameLight, frameMid = B.frameMid, frameDark = B.frameDark;
  let gemCore = B.gemCore, gemCoreDark = B.gemCoreDark;
  if (fr) {
    frameMid = fr;
    frameLight = C.lighten(fr, K.frameLightAmount);
    frameDark = C.darken(fr, K.frameDarkAmount);
    gemCore = C.darken(frameDark, K.gemCoreShade);
    gemCoreDark = C.darken(frameDark, K.gemCoreDarkShade);
  }

  const panelLum = C.relativeLuminance(p);
  const light = panelLum >= K.lightPanelLuminance;
  const inkColor = ik ?? (light ? B.darkInk : B.goldInk);
  const reversed = C.relativeLuminance(inkColor) < panelLum;

  const hex6 = (c) => C.toHex(c).slice(1);
  const named = typeof name === 'string' && name.trim() !== '';
  const id = named ? name : `custom-${hex6(p)}${fr ? `-frame-${hex6(fr)}` : ''}${ik ? `-ink-${hex6(ik)}` : ''}`;

  const pal = {
    name: id,
    label: named ? name : `Custom ${C.toHex(p)}`,
    panel: p,
    'panel-dark': light ? C.mix(p, frameDark, K.lightPanelShade) : C.darken(p, K.darkPanelShade),
    ink: inkColor,
    'ink-shadow': reversed ? B.reversedInkShadow : B.inkShadow,
    'ink-highlight': reversed ? B.reversedInkHighlight : B.inkHighlight,
    'frame-light': frameLight,
    'frame-mid': frameMid,
    'frame-dark': frameDark,
    line: light ? C.mix(frameMid, frameDark, K.lightLineMix) : frameMid,
    vignette: light
      ? C.withAlpha(C.darken(frameDark, K.lightVignetteShade), 0x6b / 255)
      : C.withAlpha(C.BLACK, 0x80 / 255),
    'gem-core': gemCore,
    'gem-core-dark': gemCoreDark,
  };
  for (const k of PALETTE_KEYS) pal[k] = C.toHex(pal[k]);
  return pal;
}

/** Inline --orn-* custom properties for a palette object (e.g. from ornatePaletteFromColor). */
export function ornatePaletteVars(palette) {
  return PALETTE_KEYS.map((k) => `--orn-${k}:${C.toCss(C.parseHex(palette[k]))}`).join(';');
}

let loading = null;
let loaded = null;

/** The palettes once loadOrnatePalettes() has resolved (null before). */
export const loadedOrnatePalettes = () => loaded;

/** Loads ornate-palettes.json once and installs the per-palette rules. Resolves to the palette list. */
export function loadOrnatePalettes() {
  loading ??= (async () => {
    const res = await fetch(PALETTE_FILE, { cache: 'no-store' });
    if (!res.ok) throw new Error(`${PALETTE_FILE}: HTTP ${res.status}`);
    const doc = await res.json();
    const palettes = Array.isArray(doc?.palettes) ? doc.palettes : [];
    for (const p of palettes) {
      if (typeof p.name !== 'string' || !/^[a-z0-9-]+$/.test(p.name)) throw new Error(`${PALETTE_FILE}: bad palette name '${p.name}'.`);
      for (const k of PALETTE_KEYS) {
        if (!C.tryParseHex(p[k])) throw new Error(`${PALETTE_FILE}: palette '${p.name}' has no valid '${k}'.`);
      }
    }
    installPaletteRules(palettes);
    loaded = palettes;
    return palettes;
  })();
  loading.catch(() => { loading = null; });
  return loading;
}

function installPaletteRules(palettes) {
  let sheet = document.getElementById('uix-ornate-palettes');
  if (!sheet) {
    sheet = document.createElement('style');
    sheet.id = 'uix-ornate-palettes';
    document.head.appendChild(sheet);
  }
  sheet.textContent = palettes
    .map((p) => `.uix-btn--ornate-${p.name}{${PALETTE_KEYS.map((k) => `--orn-${k}:${C.toCss(C.parseHex(p[k]))};`).join('')}}`)
    .join('\n');
}

/**
 * Elevation drop-shadows for the chamfered rim (CSS box-shadow cannot follow a clip-path, so the theme's
 * elevation tokens are re-expressed as filter: drop-shadow()). Set on a container: --orn-shadow-n/h/a/d.
 */
export function ornateShadowVars(theme) {
  const base = C.parseHex(theme.colors.shadow);
  const vars = {};
  for (const [st, level] of Object.entries(ORNATE_ELEVATION)) {
    const s = sampleElevation(theme, level);
    const color = C.withAlpha(base, base.a * s.alpha);
    vars[`--orn-shadow-${st}`] = s.alpha > 0 && color.a > 0
      ? `drop-shadow(0 ${+s['offset-y'].toFixed(3)}px ${+Math.max(s.blur, 0).toFixed(3)}px ${C.toCss(color)})`
      : 'none';
  }
  return Object.entries(vars).map(([k, v]) => `${k}:${v}`).join(';');
}

/**
 * UixLetterCase.SmallCaps: uppercased runs [{ text, small }]. In each whitespace-separated word the first letter is full size
 * and every following letter is small; non-letters are full size; same-size neighbours merge. A label with letters of a script
 * without case (Arabic, Chinese, Japanese, Korean, Thai) is one full-size run as written.
 */
export function smallCapsRuns(text, language = 'en') {
  const label = String(text ?? '');
  if (/(?![\u00aa\u00ba])\p{Lo}/u.test(label)) return [{ text: label, small: false }];
  const runs = [];
  let word = false;
  for (const ch of label) {
    const last = runs[runs.length - 1];
    let small = false;
    if (/\s/u.test(ch)) word = false;
    else if (/\p{L}/u.test(ch)) { small = word; word = true; }
    else if (/[\p{M}\p{Cf}]/u.test(ch)) small = last?.small ?? false;
    if (last && last.small === small) last.text += ch.toLocaleUpperCase(language);
    else runs.push({ text: ch.toLocaleUpperCase(language), small });
  }
  return runs;
}

/** True when CSS text-box trimming centres the label on its capitals by itself (css/controls.css). */
const TEXT_BOX_TRIM = typeof CSS !== 'undefined' && CSS.supports('text-box', 'trim-both cap alphabetic');

/**
 * Cap-height centring fallback for browsers without text-box (UixOrnateButtonStyles.LabelTop): sets
 * --orn-cap-shift on every ornate label under root, the distance (px, positive = down) that moves the midpoint of
 * the baseline and the cap top from the centre of the line-height:1 box to its centre. With the font's ascent A,
 * descent D and cap height C, the box centre is (D - A) / 2 below the baseline, so the shift is (C - A + D) / 2.
 * No-op where text-box is supported.
 */
export async function applyOrnateCapShift(root) {
  if (TEXT_BOX_TRIM || !root) return;
  await document.fonts?.ready;
  const ctx = document.createElement('canvas').getContext('2d');
  for (const el of root.querySelectorAll('.uix-ornate__label')) {
    const cs = getComputedStyle(el);
    ctx.font = `${cs.fontWeight} ${cs.fontSize} ${cs.fontFamily}`;
    const m = ctx.measureText('H');
    const shift = (m.actualBoundingBoxAscent - m.fontBoundingBoxAscent + m.fontBoundingBoxDescent) / 2;
    el.style.setProperty('--orn-cap-shift', `${+shift.toFixed(3)}px`);
  }
}

const escHtml = (s) => s.replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

/** The small-caps label markup: full-size text as-is, small runs in .uix-ornate__sc spans. */
export function smallCapsHtml(text) {
  return smallCapsRuns(text)
    .map((r) => (r.small ? `<span class="uix-ornate__sc">${escHtml(r.text)}</span>` : escHtml(r.text)))
    .join('');
}

/**
 * One ornate button: palette name, size sm|md|lg. No icon. The label (plain text) is shown in small caps.
 * `custom` (a palette object, e.g. from ornatePaletteFromColor) is applied as inline --orn-* properties instead of a
 * palette class (UixOrnateButton.SetColor / the AddUixOrnateButton colour overload).
 */
export function ornateBtn(label, { palette = 'adventure', custom = null, size = 'md', disabled = false, cls = '', attrs = '' } = {}) {
  const paletteClass = custom ? 'uix-btn--ornate-custom' : `uix-btn--ornate-${palette}`;
  const style = `--orn-sc:${ORNATE_SMALL_CAPS_SCALE}${custom ? `;${ornatePaletteVars(custom)}` : ''}`;
  // CL-08: the registered class button.ornate.{palette} (UixOrnateButtonStyles.ClassName); custom palettes have none.
  const tag = custom || attrs.includes('data-uix-style') ? '' : ` data-uix-style="button.ornate.${palette}"`;
  return `<button type="button" class="uix-btn--ornate ${paletteClass} ${cls}"${tag} data-size="${size}" style="${style}" ${disabled ? 'disabled' : ''} ${attrs}>`
    + '<span class="uix-ornate__rim"></span><span class="uix-ornate__panel"></span><span class="uix-ornate__line"></span>'
    + '<span class="uix-ornate__gem uix-ornate__gem--top"></span><span class="uix-ornate__gem uix-ornate__gem--bottom"></span>'
    + `<span class="uix-ornate__label">${smallCapsHtml(label)}</span></button>`;
}
