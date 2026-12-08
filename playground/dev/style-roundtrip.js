// DEV ONLY: style export round-trip check (see style-roundtrip.html). Not imported by the playground.
//
// 1. Loads a theme preset and applies it exactly like the playground (applyTheme).
// 2. Builds one pristine source element per built-in style the playground mirrors from C# (UixButtonStyles.For for
//    every UixButtonVariant, UixCardStyles.Card for card / card.raised) with the playground's own markup, and runs the
//    real exporter on it (exportElementStyle -> the betteruix-style document written as a fixture).
// 3. Per style and state, places the ORIGINAL element (state forced with the same state markers the exporter applies:
//    .is-hover, .is-active, disabled + .is-disabled + aria-disabled) next to a RE-RENDER: a plain div with the same
//    box, text and typography whose look comes only from specToCss(exported state) (the exporter's C#-mirror path).
// 4. diff(pngDataUrl) takes a full-page screenshot (taken by the runner, style-roundtrip.mjs) and measures, per pair,
//    the max channel difference and the share of pixels differing beyond a tolerance.
// 5. semantic(): compares each exported state, evaluated, with the C# mirror values in theme.js (buttonStyles /
//    cardStyles) field by field, so visual equality is not mistaken for data equality (e.g. border-width 0 vs a
//    transparent 1px border look identical).

import * as C from '../js/color.js';
import { BUILTIN_DEFAULT, applyTheme, buttonStyles, cardStyles, parseTheme } from '../js/theme.js';
import { PRESETS } from '../js/presets.js';
import {
  STYLE_FIELDS, STYLE_KEYS, STYLE_STATES, evalColorExpression, exportElementStyle, pickableIn, serializeStyleDocument,
  specToCss,
} from '../js/style-export.js';
import { btn } from '../js/views/_html.js';

const STATES = Object.values(STYLE_STATES);
export const TOLERANCE = 2; // per-channel 0..255 difference treated as equal (gradient rasterisation noise)

const card = (cls) => `<article class="uix-card ${cls}" data-elevation="1" style="width:240px">
  <h4 class="uix-card__title">Card title</h4>
  <p class="uix-card__body">Body text for the round-trip check.</p>
</article>`;

const VARIANTS = ['primary', 'secondary', 'outline', 'ghost', 'danger'];

/**
 * Built-in styles mirrored from C#. name = the C# registry class (UixButtonStyles.ClassName / UixCardStyles.*Class).
 * Cards use .uix-card--lift: the C# class's Hover state is the lifted variant (UixCardStyles.Card), which CSS only
 * paints with hover-lift on; data-elevation="1" = the class's resting elevation.
 */
export const STYLES = [
  ...VARIANTS.map((v) => ({ name: `button.${v}`, kind: 'button', variant: v, markup: btn('Button', { variant: v, size: 'md' }) })),
  { name: 'card', kind: 'card', raised: false, markup: card('uix-card--lift') },
  { name: 'card.raised', kind: 'card', raised: true, markup: card('uix-card--raised uix-card--lift') },
];

const LAYOUT_PROPS = [
  'display', 'flex-direction', 'align-items', 'justify-content', 'row-gap', 'column-gap',
  'padding-top', 'padding-right', 'padding-bottom', 'padding-left',
  'font-family', 'font-size', 'font-weight', 'font-style', 'line-height', 'letter-spacing', 'white-space', 'text-align',
];

async function loadTheme(id) {
  const fetchText = async (url) => {
    const res = await fetch(url, { cache: 'no-store' });
    if (!res.ok) throw new Error(`${url}: HTTP ${res.status}`);
    return res.text();
  };
  // Same as main.js loadDefaultTheme + presets.js loadPreset, with paths relative to playground/dev/.
  const defaultTheme = parseTheme(await fetchText('../theme.default.json'), BUILTIN_DEFAULT);
  const preset = PRESETS.find((p) => p.id === id);
  if (!preset) throw new Error(`Unknown preset '${id}'.`);
  return preset.id === 'default' ? defaultTheme : parseTheme(await fetchText(`../${preset.file}`), defaultTheme);
}

function fromHtml(html) {
  const t = document.createElement('template');
  t.innerHTML = html.trim();
  return t.content.firstElementChild;
}

/** The exporter's applyState markers, minus the pg-force-* classes (only meaningful during a capture). */
function forceState(el, state) {
  if (state === 'hover' || state === 'active') el.classList.add('is-hover');
  if (state === 'active') el.classList.add('is-active');
  if (state === 'disabled') {
    if ('disabled' in el) el.disabled = true;
    el.classList.add('is-disabled');
    el.setAttribute('aria-disabled', 'true');
  }
}

function rerender(original, spec, theme) {
  const cs = getComputedStyle(original);
  const div = document.createElement('div');
  div.innerHTML = original.innerHTML;
  for (const p of LAYOUT_PROPS) div.style.setProperty(p, cs.getPropertyValue(p));
  div.style.boxSizing = 'border-box';
  // Unrounded box size (offsetWidth rounds; a 0.4px narrower re-render would shift every edge and the text).
  const box = original.getBoundingClientRect();
  div.style.width = `${box.width}px`;
  div.style.height = `${box.height}px`;
  const css = specToCss(spec, theme);
  Object.assign(div.style, {
    background: css.background,
    border: css.border,
    color: css.color,
    borderRadius: css.borderRadius,
    boxShadow: css.boxShadow,
    translate: css.translate,
    opacity: css.opacity,
  });
  // Diagnostic (?bgorigin=padding-box|border-box): override the background origin specToCss sets (border-box, like the
  // C# shader and the playground CSS).
  if (bgOrigin) div.style.backgroundOrigin = bgOrigin;
  div.className = 'rt-rerender';
  return div;
}

// ---- C# mirror expectations (theme.js buttonStyles / cardStyles are the sync-tested mirrors of the C# maths) ----

function expected(style, theme) {
  const out = {};
  if (style.kind === 'button') {
    const s = buttonStyles(theme)[style.variant];
    const bw = style.variant === 'secondary' || style.variant === 'outline' ? 1 : 0;
    // UixButton overrides every state's Radius with UixButtonStyles.Metrics(size).Radius (md -> radii.md).
    for (const [st, k] of [['normal', 'n'], ['hover', 'h'], ['active', 'a'], ['disabled', 'd']]) {
      const v = s[k];
      out[st] = { fillFrom: v.from, fillTo: v.to, borderColor: v.border, borderWidth: bw, textColor: v.text, radius: theme.radii.md, elevation: v.elev, offsetY: v.y, opacity: v.opacity };
    }
  } else {
    const cs = cardStyles(theme);
    const c = style.raised ? cs.raised : cs.card;
    const n = { fillFrom: c.from, fillTo: c.to, borderColor: c.border, borderWidth: 1, textColor: C.normalizeHex(theme.colors.text), radius: theme.radii.lg, elevation: 1, offsetY: 0, opacity: 1 };
    out.normal = n;
    out.hover = { ...n, elevation: 2, offsetY: -2, borderColor: cs.hoverBorder };
    out.active = n;
    out.disabled = { ...n, opacity: 0.6 };
  }
  return out;
}

const sameColor = (a, b) => (a.a === 0 && b.a === 0) || C.toHex(a) === C.toHex(b);

function semanticDiff(spec, exp, theme) {
  const diffs = [];
  const fill = (k) => spec[STYLE_KEYS.fill] ?? spec[STYLE_FIELDS[k]];
  const colors = [['fillFrom', fill('fillFrom')], ['fillTo', fill('fillTo')], ['borderColor', spec[STYLE_FIELDS.borderColor]], ['textColor', spec[STYLE_FIELDS.textColor]]];
  for (const [k, expr] of colors) {
    const got = evalColorExpression(expr, theme);
    const want = C.parseHex(exp[k]);
    if (!sameColor(got, want)) diffs.push(`${k}: exported ${expr} = ${C.toHex(got)}, C# ${C.toHex(want)}`);
  }
  const r = spec[STYLE_FIELDS.radius];
  const radius = typeof r === 'number' ? r : r === 'none' ? 0 : theme.radii[r];
  const nums = [['borderWidth', spec[STYLE_FIELDS.borderWidth]], ['radius', radius], ['elevation', spec[STYLE_FIELDS.elevation]], ['offsetY', spec[STYLE_FIELDS.offsetY]], ['opacity', spec[STYLE_FIELDS.opacity]]];
  for (const [k, got] of nums) {
    if (Math.abs(got - exp[k]) > 1e-3) diffs.push(`${k}: exported ${k === 'radius' ? `${JSON.stringify(r)} = ` : ''}${got}, C# ${exp[k]}`);
  }
  return diffs;
}

// ---- page ----

const params = new URLSearchParams(location.search);
const themeId = params.get('theme') ?? 'default';
const bgOrigin = params.get('bgorigin');
const state = { theme: null, docs: [], pairs: [] };

async function build() {
  const theme = await loadTheme(themeId);
  state.theme = theme;
  applyTheme(theme);
  await document.fonts.ready;

  const levels = theme.elevation.levels;
  const margin = Math.ceil(Math.max(...levels.map((l) => l.blur + Math.abs(l['offset-y'])), 0)) + 6;
  document.documentElement.style.setProperty('--rt-m', `${margin}px`);

  const source = document.getElementById('rt-source');
  const grid = document.getElementById('rt-grid');
  grid.innerHTML = `<span></span>${STATES.map((s) => `<span class="rt-colhead">${s} (original | re-render)</span>`).join('')}`;

  // Attach every source element first and only then wait for fonts: the faces they use (e.g. the medium button face)
  // start loading when the elements are styled, and measuring before they arrive gives fallback-font box sizes.
  const sources = STYLES.map((style) => source.appendChild(fromHtml(style.markup)));
  void source.offsetWidth;
  await document.fonts.ready;

  for (const [i, style] of STYLES.entries()) {
    const src = sources[i];
    const { doc } = exportElementStyle(src, theme, { name: style.name });
    const exp = expected(style, theme);
    state.docs.push({ style: style.name, doc, text: serializeStyleDocument(doc), element: doc.source.element });

    const label = document.createElement('span');
    label.className = 'rt-label';
    label.textContent = style.name;
    grid.appendChild(label);

    for (const st of STATES) {
      const orig = fromHtml(style.markup);
      forceState(orig, st);
      const pair = document.createElement('div');
      pair.className = 'rt-pair';
      const cellA = document.createElement('div');
      const cellB = document.createElement('div');
      for (const c of [cellA, cellB]) {
        c.className = 'rt-cell';
        // Whole-pixel cells so both halves of a pair sit on the same sub-pixel phase.
        const box = src.getBoundingClientRect();
        c.style.width = `${Math.ceil(box.width) + 2 * margin}px`;
        c.style.height = `${Math.ceil(box.height) + 2 * margin}px`;
      }
      cellA.appendChild(orig);
      pair.append(cellA, cellB);
      grid.appendChild(pair);
      cellB.appendChild(rerender(orig, doc.states[st], theme));
      const losses = doc.report.filter((r) => r.kind !== 'info' && (r.states.length === 0 || r.states.includes(st)));
      state.pairs.push({ style: style.name, state: st, cellA, cellB, losses, semantic: semanticDiff(doc.states[st], exp[st], theme) });
    }
  }
  document.getElementById('rt-head').textContent = `Theme "${theme.name}" (preset ${themeId}). Left of each pair: original playground element with the state forced; right: specToCss(exported state). Backdrop is a neutral grey so shadows and translucency are visible.`;
}

function loadImage(url) {
  return new Promise((resolve, reject) => {
    const img = new Image();
    img.onload = () => resolve(img);
    img.onerror = () => reject(new Error('screenshot decode failed'));
    img.src = url;
  });
}

const docRect = (el) => {
  const r = el.getBoundingClientRect();
  return { x: Math.round(r.left + scrollX), y: Math.round(r.top + scrollY), w: Math.round(r.width), h: Math.round(r.height) };
};

/** Pixel diff of every pair against a full-page screenshot (device pixel ratio 1). composites: "style/state" keys. */
async function diff(pngDataUrl, composites = []) {
  const img = await loadImage(pngDataUrl);
  const canvas = document.createElement('canvas');
  canvas.width = img.naturalWidth;
  canvas.height = img.naturalHeight;
  const ctx = canvas.getContext('2d', { willReadFrequently: true });
  ctx.drawImage(img, 0, 0);
  const results = [];
  const images = {};
  for (const p of state.pairs) {
    const a = docRect(p.cellA);
    const b = docRect(p.cellB);
    const w = Math.min(a.w, b.w);
    const h = Math.min(a.h, b.h);
    const da = ctx.getImageData(a.x, a.y, w, h).data;
    const db = ctx.getImageData(b.x, b.y, w, h).data;
    let max = 0;
    let over = 0;
    let any = 0;
    const heat = new Uint8ClampedArray(da.length);
    for (let i = 0; i < da.length; i += 4) {
      const d = Math.max(Math.abs(da[i] - db[i]), Math.abs(da[i + 1] - db[i + 1]), Math.abs(da[i + 2] - db[i + 2]));
      if (d > max) max = d;
      if (d > 0) any++;
      if (d > TOLERANCE) over++;
      const v = Math.min(255, d * 8);
      heat[i] = v; heat[i + 1] = d > TOLERANCE ? 0 : v; heat[i + 2] = d > TOLERANCE ? 0 : v; heat[i + 3] = 255;
    }
    const n = w * h;
    const key = `${p.style}/${p.state}`;
    results.push({
      style: p.style, state: p.state, width: w, height: h,
      maxDiff: max, pctOverTol: +(100 * over / n).toFixed(3), pctAny: +(100 * any / n).toFixed(3),
      losses: p.losses.map((l) => `${l.kind} ${l.property}: ${l.message}`),
      semantic: p.semantic,
    });
    if (composites.includes(key)) {
      // [original | re-render | diff x8 (red = beyond tolerance)]
      const out = document.createElement('canvas');
      out.width = w * 3;
      out.height = h;
      const o = out.getContext('2d');
      o.putImageData(new ImageData(da.slice(), w, h), 0, 0);
      o.putImageData(new ImageData(db.slice(), w, h), w, 0);
      o.putImageData(new ImageData(heat, w, h), 2 * w, 0);
      images[key] = out.toDataURL('image/png');
    }
  }
  return { results, images };
}

/**
 * Exporter pick cases (audit CL-06): which element a click selects. Each case: markup inside a detached stage, the
 * clicked node ([data-click]) and the expected pick ([data-expect]). Returns [{ name, ok, got }].
 */
export const PICK_CASES = [
  { name: 'tagged BEM element wins over its block', html: '<div class="uix-select"><div class="uix-select__menu" data-uix-style="dropdown.menu" data-expect><span data-click>Item</span></div></div>' },
  { name: 'tagged non-uix node (main-menu close)', html: '<div class="mm-greeting" data-uix-style="mainmenu.greeting"><button class="mm-greeting__close" data-uix-style="mainmenu.greeting.close" data-expect><i data-click></i></button></div>' },
  { name: 'nearest node wins: untagged block inside tagged card', html: '<article class="uix-card" data-uix-style="card"><button class="uix-btn uix-btn--primary" data-expect><span class="uix-btn__label" data-click>OK</span></button></article>' },
  { name: 'untagged BEM element falls through to its block', html: '<div class="uix-alert uix-alert--info" data-expect><p class="uix-alert__body" data-click>Text</p></div>' },
  { name: 'tagged self', html: '<span class="uix-badge__dot" data-uix-style="badge.primary" data-expect data-click></span>' },
  { name: 'the stage itself picks nothing', html: '', stage: true },
];

export function pickCases() {
  return PICK_CASES.map((c) => {
    const stage = document.createElement('div');
    stage.innerHTML = c.html;
    document.body.appendChild(stage);
    try {
      const got = pickableIn(c.stage ? stage : stage.querySelector('[data-click]'), stage);
      const ok = c.stage ? got === null : got === stage.querySelector('[data-expect]');
      return { name: c.name, ok, got: got ? `${got.tagName.toLowerCase()}.${[...got.classList].join('.')}` : 'null' };
    } finally {
      stage.remove();
    }
  });
}

/** The exported documents, as the panel would download them (serializeStyleDocument text). */
const fixtures = () => state.docs.map((d) => ({ style: d.style, element: d.element, text: d.text }));

window.roundtrip = {
  themeId,
  get themeName() { return state.theme?.name; },
  ready: build().then(() => true, (err) => { document.getElementById('rt-head').textContent = `Failed: ${err.message}`; console.error(err); throw err; }),
  fixtures,
  pickCases,
  diff,
  pairKeys: () => state.pairs.map((p) => `${p.style}/${p.state}`),
  pageHeight: () => Math.ceil(document.documentElement.scrollHeight),
  pageWidth: () => Math.ceil(document.documentElement.scrollWidth),
};
