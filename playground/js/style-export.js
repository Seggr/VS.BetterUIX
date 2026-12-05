// Style exporter: captures how a playground element looks in each interaction state (normal / hover / active /
// disabled) and exports it as a BetterUIX style-class document (UixVisualJson, loaded by the mod from
// ModConfig/betteruix-styles/*.json). Look only (fill, gradient, border, radius, shadow, opacity, text colour,
// lift), never layout. Everything the C# UixVisual cannot express is listed in an "unsupported / approximated"
// report, shown in the panel and written into the document's "report" key (the C# loader ignores it).
//
// State capture (getComputedStyle cannot force :hover / :active): for the duration of one synchronous capture every
// stylesheet rule whose selector uses :hover / :active / :focus* is rewritten in place (CSSStyleRule.selectorText) so
// those pseudo-classes become plain classes (.pg-force-hover / .pg-force-active / .pg-force-focus). Same specificity,
// same source position, so the cascade is unchanged; the real pointer and focus no longer leak into the capture.
// A state is then applied by adding the force classes (to the element and its ancestors, as the browser does) plus
// the playground's own state classes (.is-hover / .is-active / .is-disabled, disabled, aria-disabled). Transitions
// and animations are frozen meanwhile so the computed values are the end states. Everything is restored before
// returning (with transitions still frozen, so nothing animates back).
//
// SYNC: these constants mirror C# (C# is the source of truth; flat `export const NAME = { ... };` literals):
//   STYLE_FORMAT          <- UixVisualJson.Format, UixVisualJson.Version
//   STYLE_KEYS            <- UixVisualJson.FormatKey / VersionKey / NameKey / BaseKey / StatesKey / FillKey
//   STYLE_STATES          <- UixVisualJson.StateKeys (order)
//   STYLE_FIELDS          <- UixVisualJson.FieldKeys (order); keys = UixVisual property names in camelCase
//   STYLE_VISUAL_DEFAULTS <- new UixVisual() numeric fields
//   STYLE_COLOR_FUNCTIONS <- UixColorExpression.FunctionArity
//   STYLE_RADIUS_TOKENS   <- UixRadius (lowercase name -> enum value)
// Colour token names are theme.js COLOR_KEYS (== UixColorExpression.TokenNames); elevation levels are theme tokens.

import * as C from './color.js';
import { COLOR_KEYS, MAX_ELEVATION, formatPlainFloat, sampleElevation, shadowCss } from './theme.js';

export const STYLE_FORMAT = {
  format: 'betteruix-style',
  version: 1,
};

export const STYLE_KEYS = {
  format: 'format',
  version: 'version',
  name: 'name',
  base: 'base',
  states: 'states',
  fill: 'fill',
};

export const STYLE_STATES = {
  normal: 'normal',
  hover: 'hover',
  active: 'active',
  disabled: 'disabled',
};

export const STYLE_FIELDS = {
  fillFrom: 'fill-from',
  fillTo: 'fill-to',
  gradientAngle: 'gradient-angle',
  borderColor: 'border-color',
  borderWidth: 'border-width',
  textColor: 'text-color',
  radius: 'radius',
  elevation: 'elevation',
  offsetY: 'offset-y',
  opacity: 'opacity',
};

export const STYLE_VISUAL_DEFAULTS = {
  gradientAngle: 180,
  borderWidth: 0,
  radius: 0,
  elevation: 0,
  offsetY: 0,
  opacity: 1,
};

export const STYLE_COLOR_FUNCTIONS = {
  lighten: 2,
  darken: 2,
  alpha: 2,
  'multiply-alpha': 2,
  mix: 3,
};

export const STYLE_RADIUS_TOKENS = {
  none: 0,
  sm: 1,
  md: 2,
  lg: 3,
  full: 4,
};

const STATES = Object.values(STYLE_STATES);
const TRANSPARENT = Object.freeze({ r: 0, g: 0, b: 0, a: 0 });
const round = (v, digits = 3) => {
  const r = Number(v.toFixed(digits));
  return Object.is(r, -0) ? 0 : r;
};

// ---------------------------------------------------------------------------------------------
// Colour expressions (UixColorExpression mirror)
// ---------------------------------------------------------------------------------------------

/** Evaluates a style colour expression (#hex, transparent, token, lighten/darken/alpha/multiply-alpha/mix). */
export function evalColorExpression(text, theme) {
  const s = String(text ?? '');
  let pos = 0;
  const fail = (msg) => { throw new Error(`Invalid colour '${s}': ${msg} at position ${pos + 1}.`); };
  const ws = () => { while (pos < s.length && /\s/.test(s[pos])) pos++; };
  const expect = (ch) => { ws(); if (s[pos] !== ch) fail(`expected '${ch}'`); pos++; };
  const num = () => {
    ws();
    const m = /^[-+0-9.eE]+/.exec(s.slice(pos));
    const v = m ? Number(m[0]) : NaN;
    if (!Number.isFinite(v)) fail('expected a number');
    pos += m[0].length;
    return v;
  };
  const expr = () => {
    ws();
    if (pos >= s.length) fail('missing colour');
    if (s[pos] === '#') {
      const m = /^#[0-9a-fA-F]*/.exec(s.slice(pos));
      const c = C.tryParseHex(m[0]);
      if (!c) fail(`'${m[0]}' is not a valid hex colour`);
      pos += m[0].length;
      return c;
    }
    const m = /^[A-Za-z0-9_-]+/.exec(s.slice(pos));
    if (!m) fail('expected a colour');
    const name = m[0].toLowerCase();
    const start = pos;
    pos += m[0].length;
    ws();
    if (s[pos] === '(') {
      const arity = STYLE_COLOR_FUNCTIONS[name];
      if (!arity) { pos = start; fail(`unknown colour function '${name}'`); }
      pos++;
      const cols = [expr()];
      for (let i = 1; i < arity - 1; i++) { expect(','); cols.push(expr()); }
      expect(',');
      const n = num();
      expect(')');
      switch (name) {
        case 'lighten': return C.lighten(cols[0], n);
        case 'darken': return C.darken(cols[0], n);
        case 'alpha': return C.withAlpha(cols[0], n);
        case 'multiply-alpha': return C.multiplyAlpha(cols[0], n);
        default: return C.mix(cols[0], cols[1], n);
      }
    }
    if (name === 'transparent') return { ...TRANSPARENT };
    if (COLOR_KEYS.includes(name)) return C.parseHex(theme.colors[name]);
    pos = start;
    return fail(`unknown colour token '${name}'`);
  };
  const c = expr();
  ws();
  if (pos < s.length) fail('unexpected text after the colour');
  return c;
}

/**
 * The expression for a colour, preferring theme tokens so the exported style follows the preset. Exact matches only
 * (same #rrggbbaa as UixColor.ToHex), tried in order: transparent, token, alpha(token, a) / multiply-alpha(token, f),
 * lighten/darken(token, n) (n in 0.01 steps, optionally wrapped in alpha()), else the literal hex.
 * Tokens in preferred (e.g. 'secondary' for .uix-btn--secondary) are tried first; ties go to COLOR_KEYS order.
 */
export function colorToExpression(c, theme, preferred = []) {
  const hex = C.toHex(c);
  const rgb = C.toHex6(c);
  if (hex === '#00000000') return 'transparent';
  const order = [...preferred.filter((k) => COLOR_KEYS.includes(k)), ...COLOR_KEYS.filter((k) => !preferred.includes(k))];
  const tok = Object.fromEntries(COLOR_KEYS.map((k) => [k, C.parseHex(theme.colors[k])]));
  const F = formatPlainFloat; // canonical expression number text, as UixColorExpression writes it
  const alphaCandidates = (a) => [...new Set([round(a, 2), round(a, 3), F(a)].map(Number))];

  for (const k of order) if (C.toHex(tok[k]) === hex) return k;

  const withAlphaOf = (base, inner) => {
    for (const a of alphaCandidates(c.a)) if (C.toHex(C.withAlpha(base, a)) === hex) return `alpha(${inner}, ${F(a)})`;
    return null;
  };
  for (const k of order) {
    const t = tok[k];
    if (C.toHex6(t) !== rgb) continue;
    if (t.a < 1 && t.a > 0) {
      for (const f of alphaCandidates(c.a / t.a)) if (C.toHex(C.multiplyAlpha(t, f)) === hex) return `multiply-alpha(${k}, ${F(f)})`;
    }
    const e = withAlphaOf(t, k);
    if (e) return e;
  }
  // Pass 1: lighten/darken keeping the token's alpha; pass 2: the same wrapped in alpha() (e.g. a translucent token
  // made opaque), so an exact unwrapped match on any token beats a wrapped one.
  for (const wrapped of [false, true]) {
    for (const k of order) {
      const t = tok[k];
      for (let i = 1; i <= 100; i++) {
        const amount = i / 100;
        for (const fn of ['lighten', 'darken']) {
          const m = fn === 'lighten' ? C.lighten(t, amount) : C.darken(t, amount);
          if (C.toHex6(m) !== rgb) continue;
          const inner = `${fn}(${k}, ${F(amount)})`;
          if (!wrapped && C.toHex(m) === hex) return inner;
          const e = wrapped ? withAlphaOf(m, inner) : null;
          if (e) return e;
        }
      }
    }
  }
  return hex;
}

/** Other tokens whose value equals the token the expression names (for an ambiguity note), else []. */
export function tokenTwins(expression, theme) {
  if (!COLOR_KEYS.includes(expression)) return [];
  const hex = C.normalizeHex(theme.colors[expression]);
  return COLOR_KEYS.filter((k) => k !== expression && C.normalizeHex(theme.colors[k]) === hex);
}

/** Tokens named by the element's modifier classes / data attributes (e.g. uix-btn--danger, data-tone="success"). */
export function preferredTokens(el) {
  const words = [...el.classList, ...Object.values(el.dataset ?? {})].join(' ').toLowerCase();
  const named = COLOR_KEYS.filter((k) => new RegExp(`(^|[\\s_]|-)${k}($|[\\s_]|-)`).test(words));
  // A named role brings its on-colour along (uix-btn--secondary -> secondary, on-secondary).
  return [...new Set(named.flatMap((k) => [k, `on-${k}`]))].filter((k) => COLOR_KEYS.includes(k));
}

// ---------------------------------------------------------------------------------------------
// CSS value parsing
// ---------------------------------------------------------------------------------------------

/** Splits at top-level separators (outside parentheses). sep: ',' or 'ws' (whitespace). */
export function splitTop(s, sep = ',') {
  const out = [];
  let depth = 0;
  let cur = '';
  const flush = () => {
    const t = cur.trim();
    if (sep !== 'ws' || t) out.push(t);
    cur = '';
  };
  for (const ch of String(s)) {
    if (ch === '(') depth++;
    else if (ch === ')') depth--;
    if (depth === 0 && (sep === 'ws' ? /\s/.test(ch) : ch === sep)) flush();
    else cur += ch;
  }
  flush();
  return out;
}

let probeCtx = null;

/** Parses a computed CSS colour into straight-alpha channels 0..1. approx = read back through a canvas. */
export function parseCssColor(str) {
  const s = String(str ?? '').trim().toLowerCase();
  if (!s || s === 'transparent' || s === 'none') return { ...TRANSPARENT };
  const byte = (v) => Math.fround(Math.min(255, Math.max(0, Math.round(v))) / 255);
  let m = /^rgba?\((.*)\)$/.exec(s);
  if (m) {
    const parts = m[1].split(/[\s,/]+/).filter(Boolean);
    const ch = (p) => byte(p.endsWith('%') ? parseFloat(p) * 2.55 : parseFloat(p));
    const a = parts[3] === undefined ? 1 : parts[3].endsWith('%') ? parseFloat(parts[3]) / 100 : parseFloat(parts[3]);
    return { r: ch(parts[0]), g: ch(parts[1]), b: ch(parts[2]), a: Math.fround(Math.min(1, Math.max(0, a))) };
  }
  m = /^color\(srgb\s+(.*)\)$/.exec(s);
  if (m) {
    const parts = m[1].split(/[\s/]+/).filter(Boolean).map(parseFloat);
    return { r: byte(parts[0] * 255), g: byte(parts[1] * 255), b: byte(parts[2] * 255), a: Math.fround(parts[3] ?? 1) };
  }
  const hex = C.tryParseHex(s);
  if (hex) return hex;
  // Other colour spaces (oklab(), color-mix() results ...): let the browser convert to 8-bit sRGB.
  probeCtx ??= Object.assign(document.createElement('canvas'), { width: 1, height: 1 }).getContext('2d', { willReadFrequently: true });
  probeCtx.clearRect(0, 0, 1, 1);
  probeCtx.fillStyle = '#000';
  probeCtx.fillStyle = s;
  probeCtx.fillRect(0, 0, 1, 1);
  const [r, g, b, a] = probeCtx.getImageData(0, 0, 1, 1).data;
  return { r: byte(r), g: byte(g), b: byte(b), a: Math.fround(a / 255), approx: true };
}

const px = (v) => {
  const n = parseFloat(v);
  return Number.isFinite(n) ? n : 0;
};

/** Source-over of two straight-alpha colours. */
function over(top, bottom) {
  const a = top.a + bottom.a * (1 - top.a);
  if (a <= 0) return { ...TRANSPARENT };
  const ch = (t, b) => (t * top.a + b * bottom.a * (1 - top.a)) / a;
  return { r: ch(top.r, bottom.r), g: ch(top.g, bottom.g), b: ch(top.b, bottom.b), a };
}

/** CSS angle of a gradient direction token (deg/rad/grad/turn or "to <side|corner>") for a w x h box. */
function gradientAngle(token, w, h, notes) {
  const t = token.trim().toLowerCase();
  const m = /^(-?[\d.]+)(deg|rad|grad|turn)$/.exec(t);
  if (m) {
    const v = parseFloat(m[1]);
    const deg = m[2] === 'deg' ? v : m[2] === 'rad' ? (v * 180) / Math.PI : m[2] === 'grad' ? v * 0.9 : v * 360;
    return ((deg % 360) + 360) % 360;
  }
  const words = t.replace(/^to\s+/, '').split(/\s+/).sort().join(' ');
  const sides = { top: 0, right: 90, bottom: 180, left: 270 };
  if (words in sides) return sides[words];
  // Corners: the gradient line is perpendicular to the diagonal through the two neighbouring corners.
  const c = (Math.atan2(h || 1, w || 1) * 180) / Math.PI;
  const corners = { 'right top': c, 'bottom right': 180 - c, 'bottom left': 180 + c, 'left top': 360 - c };
  if (words in corners) {
    notes.push(`"to ${words}" depends on the box aspect; exported ${round(corners[words], 2)}deg for this element's size`);
    return corners[words];
  }
  notes.push(`unknown gradient direction "${token}"; used 180deg`);
  return 180;
}

/** Premultiplied interpolation between two stops (CSS legacy gradient interpolation). */
function mixPremul(a, b, t) {
  const pa = { r: a.r * a.a, g: a.g * a.a, b: a.b * a.a };
  const pb = { r: b.r * b.a, g: b.g * b.a, b: b.b * b.a };
  const al = a.a + (b.a - a.a) * t;
  if (al <= 0) return { ...C.lerp(a, b, t), a: 0 };
  const L = (x, y) => (x + (y - x) * t) / al;
  return { r: L(pa.r, pb.r), g: L(pa.g, pb.g), b: L(pa.b, pb.b), a: al };
}

/**
 * Parses a computed linear-gradient(...) into the 2-stop form UixVisual supports: the colours CSS paints at 0%
 * and 100% of the gradient line, plus notes for whatever that loses.
 */
export function parseLinearGradient(text, w = 1, h = 1) {
  const notes = [];
  const inner = text.slice(text.indexOf('(') + 1, text.lastIndexOf(')'));
  const parts = splitTop(inner);
  let angle = 180;
  let first = parts[0] ?? '';
  const inSpace = /(^|\s)in\s+[\w-]+(\s+(shorter|longer|increasing|decreasing)\s+hue)?/i.exec(first);
  if (inSpace) {
    notes.push(`interpolation "${inSpace[0].trim()}" not supported; the shader interpolates in sRGB`);
    first = first.replace(inSpace[0], '').trim();
    if (!first) parts.shift();
    else parts[0] = first;
  }
  if (/^to\s/i.test(first) || /^-?[\d.]+(deg|rad|grad|turn)$/i.test(first)) {
    angle = gradientAngle(first, w, h, notes);
    parts.shift();
  }
  // Gradient line length (CSS): |w sin a| + |h cos a|, to turn px stop positions into fractions.
  const rad = (angle * Math.PI) / 180;
  const lineLength = Math.abs(w * Math.sin(rad)) + Math.abs(h * Math.cos(rad)) || 1;
  const pos = (p) => (p.endsWith('%') ? parseFloat(p) / 100 : parseFloat(p) / lineLength);
  const isPos = (p) => /^-?[\d.]+(%|px)?$/.test(p);

  const stops = [];
  let hints = 0;
  for (const part of parts) {
    const tokens = splitTop(part, 'ws');
    const positions = tokens.filter(isPos);
    const colour = tokens.filter((t) => !isPos(t)).join(' ');
    if (!colour) { hints++; continue; }
    const c = parseCssColor(colour);
    if (positions.length === 0) stops.push({ c, p: null });
    for (const p of positions) stops.push({ c, p: pos(p) });
  }
  if (hints) notes.push('colour hints (midpoints) ignored');
  if (stops.length === 0) return { angle, from: { ...TRANSPARENT }, to: { ...TRANSPARENT }, notes };

  // CSS stop fix-up: first defaults to 0, last to 1, gaps evenly spaced, positions never decrease.
  if (stops[0].p === null) stops[0].p = 0;
  if (stops.length > 1 && stops[stops.length - 1].p === null) stops[stops.length - 1].p = 1;
  for (let i = 1; i < stops.length; i++) {
    if (stops[i].p === null) {
      let j = i;
      while (stops[j].p === null) j++;
      const p0 = stops[i - 1].p;
      for (let k = i; k < j; k++) stops[k].p = p0 + ((stops[j].p - p0) * (k - i + 1)) / (j - i + 1);
    }
    stops[i].p = Math.max(stops[i].p, stops[i - 1].p);
  }
  const at = (t) => {
    if (t <= stops[0].p) return stops[0].c;
    for (let i = 1; i < stops.length; i++) {
      if (t === stops[i].p) return stops[i].c;
      if (t < stops[i].p) {
        const span = stops[i].p - stops[i - 1].p;
        return span <= 0 ? stops[i].c : mixPremul(stops[i - 1].c, stops[i].c, (t - stops[i - 1].p) / span);
      }
    }
    return stops[stops.length - 1].c;
  };
  const distinct = new Set(stops.map((s) => C.toHex(s.c))).size;
  if (distinct > 2) {
    notes.push(`${stops.length} colour stops; exported the colours at 0% and 100% (middle stops lost)`);
  } else if (distinct === 2 && (stops[0].p !== 0 || stops[stops.length - 1].p !== 1)) {
    notes.push(`stops at ${round(stops[0].p * 100, 1)}% / ${round(stops[stops.length - 1].p * 100, 1)}% stretched to 0% / 100%`);
  }
  if (stops.some((s) => s.c.approx)) notes.push('a stop colour was converted to 8-bit sRGB');
  return { angle, from: at(0), to: at(1), notes };
}

/** Parses a computed box-shadow list: [{ inset, x, y, blur, spread, color }]. */
export function parseBoxShadows(text) {
  const s = String(text ?? '').trim();
  if (!s || s === 'none') return [];
  return splitTop(s).map((layer) => {
    const sh = { inset: false, x: 0, y: 0, blur: 0, spread: 0, color: null };
    const lengths = [];
    let colour = null;
    for (const t of splitTop(layer, 'ws')) {
      if (t.toLowerCase() === 'inset') sh.inset = true;
      else if (/^-?[\d.]+(px)?$/.test(t)) lengths.push(parseFloat(t));
      else colour = t;
    }
    [sh.x = 0, sh.y = 0, sh.blur = 0, sh.spread = 0] = lengths;
    sh.color = colour ? parseCssColor(colour) : { r: 0, g: 0, b: 0, a: 1 };
    return sh;
  });
}

/**
 * Nearest elevation level (0..MAX_ELEVATION, 0.01 steps; fractional levels blend like UixElevation.Sample) for a
 * single outer shadow, comparing blur, y offset and alpha relative to the theme's shadow colour.
 */
export function fitElevation(shadow, theme) {
  if (!shadow) return { level: 0, sampled: sampleElevation(theme, 0), targetAlpha: 0 };
  const base = C.parseHex(theme.colors.shadow);
  const targetAlpha = base.a > 0 ? shadow.color.a / base.a : shadow.color.a;
  const maxLevel = Math.max(0, Math.min(MAX_ELEVATION, theme.elevation.levels.length - 1));
  const top = sampleElevation(theme, maxLevel);
  const sb = Math.max(top.blur, 1);
  const sy = Math.max(Math.abs(top['offset-y']), 1);
  const sa = Math.max(top.alpha, 0.05);
  let best = { level: 0, err: Infinity };
  for (let i = 0; i <= maxLevel * 100; i++) {
    const level = i / 100;
    const s = sampleElevation(theme, level);
    const err = ((s.blur - shadow.blur) / sb) ** 2 + ((s['offset-y'] - shadow.y) / sy) ** 2 + ((s.alpha - targetAlpha) / sa) ** 2;
    if (err < best.err - 1e-12) best = { level, err };
  }
  return { level: round(best.level, 2), sampled: sampleElevation(theme, best.level), targetAlpha };
}

// ---------------------------------------------------------------------------------------------
// State capture
// ---------------------------------------------------------------------------------------------

const FORCE = { hover: 'pg-force-hover', active: 'pg-force-active', focus: 'pg-force-focus' };
const DYNAMIC_PSEUDO = /(?<!:):(hover|active|focus-visible|focus-within|focus)(?![\w-])/g;
const STATE_CLASSES = ['is-hover', 'is-active', 'is-disabled'];
const FORM_CONTROLS = 'button, input, select, textarea, fieldset';

const SNAPSHOT_PROPS = [
  'background-color', 'background-image', 'background-clip', 'background-blend-mode',
  ...['top', 'right', 'bottom', 'left'].flatMap((s) => [`border-${s}-width`, `border-${s}-style`, `border-${s}-color`]),
  'border-top-left-radius', 'border-top-right-radius', 'border-bottom-right-radius', 'border-bottom-left-radius',
  'box-shadow', 'opacity', 'color', 'transform', 'translate', 'scale', 'rotate',
  'text-shadow', 'filter', 'backdrop-filter', 'clip-path', 'mask-image', '-webkit-mask-image', 'mix-blend-mode',
  'outline-style', 'outline-width', 'outline-color',
];
const PSEUDO_PROPS = ['content', 'background-color', 'background-image', 'border-top-width', 'box-shadow'];

function forEachStyleRule(cb) {
  const visit = (rules) => {
    for (const r of rules) {
      if (typeof CSSImportRule !== 'undefined' && r instanceof CSSImportRule) {
        try { if (r.styleSheet) visit(r.styleSheet.cssRules); } catch { /* cross-origin */ }
        continue;
      }
      if (r instanceof CSSStyleRule) cb(r);
      if (r.cssRules?.length) visit(r.cssRules);
    }
  };
  for (const sheet of document.styleSheets) {
    let rules;
    try { rules = sheet.cssRules; } catch { continue; } // cross-origin sheet
    if (rules) visit(rules);
  }
}

/** Rewrites :hover / :active / :focus* into force classes in every rule; returns the undo function. */
function neutralizeDynamicPseudos() {
  const changed = [];
  forEachStyleRule((rule) => {
    const sel = rule.selectorText;
    if (!sel || !/(?<!:):(hover|active|focus)/.test(sel)) return;
    const next = sel.replace(DYNAMIC_PSEUDO, (_, p) => `.${p === 'hover' ? FORCE.hover : p === 'active' ? FORCE.active : FORCE.focus}`);
    rule.selectorText = next;
    if (rule.selectorText !== sel) changed.push([rule, sel]);
  });
  return () => { for (let i = changed.length - 1; i >= 0; i--) changed[i][0].selectorText = changed[i][1]; };
}

/** Removes the element's own state markers (a demo "forced hover" button etc.) so normal is really normal. */
function stripStateMarkers(el) {
  const stripped = [];
  const undo = [];
  for (const cls of STATE_CLASSES) {
    if (el.classList.contains(cls)) { el.classList.remove(cls); stripped.push(`.${cls}`); undo.push(() => el.classList.add(cls)); }
  }
  if ('disabled' in el && el.disabled) { el.disabled = false; stripped.push('disabled'); undo.push(() => { el.disabled = true; }); }
  if (el.hasAttribute('aria-disabled')) {
    const v = el.getAttribute('aria-disabled');
    el.removeAttribute('aria-disabled');
    stripped.push(`aria-disabled="${v}"`);
    undo.push(() => el.setAttribute('aria-disabled', v));
  }
  return { stripped, restore: () => undo.reverse().forEach((f) => f()) };
}

function applyState(el, state) {
  const undo = [];
  const addClass = (node, cls) => {
    if (!node.classList.contains(cls)) { node.classList.add(cls); undo.push(() => node.classList.remove(cls)); }
  };
  if (state === 'hover' || state === 'active') {
    for (let n = el; n instanceof Element; n = n.parentElement) {
      addClass(n, FORCE.hover);
      if (state === 'active') addClass(n, FORCE.active);
    }
    addClass(el, 'is-hover');
    if (state === 'active') addClass(el, 'is-active');
  } else if (state === 'disabled') {
    for (const node of [el, ...el.querySelectorAll(FORM_CONTROLS)]) {
      if ('disabled' in node && !node.disabled) { node.disabled = true; undo.push(() => { node.disabled = false; }); }
    }
    addClass(el, 'is-disabled');
    if (!el.hasAttribute('aria-disabled')) { el.setAttribute('aria-disabled', 'true'); undo.push(() => el.removeAttribute('aria-disabled')); }
  }
  return () => undo.reverse().forEach((f) => f());
}

function snapshot(el) {
  const cs = getComputedStyle(el);
  const snap = Object.fromEntries(SNAPSHOT_PROPS.map((p) => [p, cs.getPropertyValue(p).trim()]));
  const zoom = el.currentCSSZoom ?? 1;
  const rect = el.getBoundingClientRect();
  snap.box = { w: rect.width / zoom, h: rect.height / zoom, zoom, dpr: window.devicePixelRatio * zoom };
  snap.pseudo = {};
  for (const p of ['::before', '::after']) {
    const ps = getComputedStyle(el, p);
    snap.pseudo[p] = Object.fromEntries(PSEUDO_PROPS.map((k) => [k, ps.getPropertyValue(k).trim()]));
  }
  return snap;
}

/**
 * Captures the computed look of el in every state. Synchronous: nothing is painted in a forced state.
 * Returns { states: { normal, hover, active, disabled }, stripped: [markers removed for the capture] }.
 */
export function captureStates(el) {
  const freeze = document.createElement('style');
  freeze.textContent = '*, *::before, *::after { transition: none !important; animation: none !important; }';
  document.head.appendChild(freeze);
  const restoreRules = neutralizeDynamicPseudos();
  const marks = stripStateMarkers(el);
  const states = {};
  try {
    for (const state of STATES) {
      const undo = applyState(el, state);
      try { states[state] = snapshot(el); } finally { undo(); }
    }
  } finally {
    marks.restore();
    restoreRules();
    // Recompute styles while transitions are still frozen, so nothing animates back from the last forced state.
    void document.documentElement.offsetWidth;
    getComputedStyle(el).opacity;
    freeze.remove();
  }
  return { states, stripped: marks.stripped };
}

// ---------------------------------------------------------------------------------------------
// Computed style -> UixVisual
// ---------------------------------------------------------------------------------------------

const isNone = (v) => !v || v === 'none' || v === 'normal' || v === 'auto';

/**
 * Chrome snaps computed border widths down to whole device pixels (1px at devicePixelRatio 1.25 reads 0.8px).
 * Recovers the authored width: the smallest whole (then half) CSS pixel value that snaps to the computed one.
 */
export function unsnapBorderWidth(w, dpr = 1) {
  if (!(w > 0) || !dpr || dpr === 1) return w;
  const snapped = (x) => Math.max(1, Math.floor(x * dpr + 1e-6)) / dpr;
  for (const step of [1, 0.5]) {
    for (let x = step; x <= 64; x += step) {
      if (Math.abs(snapped(x) - w) < 0.01) return x;
    }
  }
  return w;
}

/**
 * Maps one state's snapshot to UixVisual values (colours as {r,g,b,a}, radius in px). report(property, kind,
 * message) receives every loss; kind is 'unsupported' (dropped), 'approximated' (changed) or 'info'.
 */
export function mapSnapshot(snap, theme, report) {
  const { w, h } = snap.box;
  const v = { ...STYLE_VISUAL_DEFAULTS };

  // ---- fill: background-color + at most one 2-stop linear gradient ----
  const bg = parseCssColor(snap['background-color']);
  if (bg.approx) report('background-color', 'approximated', 'converted to 8-bit sRGB');
  v.fillFrom = bg;
  v.fillTo = bg;
  const layers = isNone(snap['background-image']) ? [] : splitTop(snap['background-image']);
  const linear = layers.filter((l) => /^linear-gradient\(/i.test(l));
  for (const l of layers.filter((x) => !/^linear-gradient\(/i.test(x))) {
    const kind = /^([\w-]+)\(/.exec(l)?.[1] ?? 'image';
    report('background-image', 'unsupported', `${kind} layer not exported (only one linear-gradient is supported)`);
  }
  if (linear.length > 1) report('background-image', 'approximated', `${linear.length} gradient layers; only the top one exported`);
  if (linear.length) {
    const g = parseLinearGradient(linear[0], w, h);
    g.notes.forEach((n) => report('background-image', 'approximated', n));
    v.gradientAngle = round(g.angle, 2);
    v.fillFrom = g.from;
    v.fillTo = g.to;
    if (bg.a > 0 && (g.from.a < 1 || g.to.a < 1)) {
      v.fillFrom = over(g.from, bg);
      v.fillTo = over(g.to, bg);
      report('background', 'approximated', 'translucent gradient composited over background-color');
    }
  }
  if (snap['background-clip'] === 'text') report('background-clip', 'unsupported', 'background-clip: text');
  if (snap['background-blend-mode'].split(',').some((m) => !isNone(m.trim()))) report('background-blend-mode', 'unsupported', snap['background-blend-mode']);

  // ---- border: one uniform inner border ----
  const sides = ['top', 'right', 'bottom', 'left'].map((s) => {
    const computed = px(snap[`border-${s}-width`]);
    const w = unsnapBorderWidth(computed, snap.box.dpr);
    if (Math.abs(w - computed) > 0.001) {
      report('border-width', 'info', `computed ${round(computed, 3)}px ${s} border read as ${w}px (Chrome snaps borders to whole device pixels at devicePixelRatio ${snap.box.dpr})`);
    }
    return { side: s, w, style: snap[`border-${s}-style`], color: parseCssColor(snap[`border-${s}-color`]) };
  });
  const drawn = sides.filter((s) => s.w > 0 && s.style !== 'none' && s.style !== 'hidden');
  // A fully transparent side paints nothing: count it as width 0, as the C# recipes do (BorderWidth 0).
  const visible = drawn.filter((s) => s.color.a > 0);
  const clearSides = drawn.filter((s) => s.color.a <= 0);
  if (clearSides.length) {
    const where = clearSides.length === 4 && clearSides.every((s) => s.w === clearSides[0].w)
      ? `${clearSides[0].w}px` : clearSides.map((s) => `${s.side} ${s.w}px`).join(', ');
    report('border', 'info', `transparent border (${where}) paints nothing; exported as border-width 0`);
  }
  // No visible border: UixVisual's default border (transparent black, width 0) rather than the unused CSS colour.
  v.borderColor = { ...TRANSPARENT };
  v.borderWidth = 0;
  if (visible.length) {
    const pick = visible.reduce((a, b) => (b.w > a.w ? b : a));
    v.borderWidth = round(pick.w);
    v.borderColor = pick.color;
    const uniform = visible.length === 4 && visible.every((s) => s.w === pick.w && C.toHex(s.color) === C.toHex(pick.color));
    if (!uniform) {
      const desc = sides.map((s) => `${s.side} ${s.style === 'none' ? 0 : s.w}px ${C.toHex(s.color)}`).join(', ');
      report('border', 'approximated', `per-side border (${desc}) exported as a uniform ${pick.w}px ${pick.side} border`);
    }
    const styles = [...new Set(visible.map((s) => s.style).filter((s) => s !== 'solid'))];
    if (styles.length) report('border-style', 'approximated', `${styles.join(', ')} drawn as solid`);
  }

  // ---- radius: one radius for all corners ----
  const corners = ['top-left', 'top-right', 'bottom-right', 'bottom-left'].map((k) => {
    const parts = snap[`border-${k}-radius`].split(/\s+/);
    const res = (p, size) => (p.endsWith('%') ? (parseFloat(p) / 100) * size : px(p));
    const rx = res(parts[0] ?? '0', w);
    const ry = res(parts[1] ?? parts[0] ?? '0', h);
    if (Math.abs(rx - ry) > 0.01) report('border-radius', 'approximated', `elliptical ${k} corner (${round(rx)}px / ${round(ry)}px) exported as circular`);
    return Math.min(rx, ry);
  });
  const radius = Math.max(...corners);
  if (corners.some((c) => Math.abs(c - radius) > 0.01)) {
    report('border-radius', 'approximated', `per-corner radii (${corners.map((c) => round(c)).join(' / ')}px) exported as one radius of ${round(radius)}px; the renderer supports per-corner radii but UixVisual does not`);
  }
  v.radius = round(radius);
  v.radiusIsPill = radius > 0 && w > 0 && h > 0 && radius >= Math.min(w, h) / 2 - 0.01;

  // ---- shadow: one outer drop shadow, as an elevation level ----
  const shadows = parseBoxShadows(snap['box-shadow']).filter((s) => s.color.a > 0 && (s.blur || s.x || s.y || s.spread));
  const inset = shadows.filter((s) => s.inset);
  const outer = shadows.filter((s) => !s.inset);
  if (inset.length) report('box-shadow', 'unsupported', `${inset.length} inset shadow(s) not exported`);
  if (outer.length > 1) report('box-shadow', 'approximated', `${outer.length} outer shadows; only the first one exported`);
  const sh = outer[0];
  const fit = fitElevation(sh, theme);
  v.elevation = fit.level;
  if (sh) {
    const s = fit.sampled;
    const off = Math.abs(s.blur - sh.blur) > 0.5 || Math.abs(s['offset-y'] - sh.y) > 0.5 || Math.abs(s.alpha - fit.targetAlpha) > 0.02;
    if (off) {
      report('box-shadow', 'approximated', `shadow 0 ${round(sh.y)}px ${round(sh.blur)}px alpha ${round(fit.targetAlpha)} mapped to elevation ${fit.level} (0 ${round(s['offset-y'])}px ${round(s.blur)}px alpha ${round(s.alpha)})`);
    }
    if (sh.x) report('box-shadow', 'unsupported', `shadow x offset ${round(sh.x)}px (elevation shadows have none)`);
    if (sh.spread) report('box-shadow', 'unsupported', `shadow spread ${round(sh.spread)}px`);
    if (C.toHex6(sh.color) !== C.toHex6(C.parseHex(theme.colors.shadow))) {
      report('box-shadow', 'approximated', `shadow colour ${C.toHex(sh.color)} replaced by the theme shadow colour`);
    }
  }

  // ---- opacity, text colour ----
  v.opacity = round(Math.min(1, Math.max(0, parseFloat(snap.opacity) || 0)));
  v.textColor = parseCssColor(snap.color);

  // ---- lift: translate / transform -> offsetY ----
  let y = 0;
  const tr = isNone(snap.translate) ? [] : snap.translate.split(/\s+/).map(px);
  if (tr[0]) report('translate', 'unsupported', `translateX ${round(tr[0])}px`);
  y += tr[1] ?? 0;
  if (!isNone(snap.transform)) {
    const m = /^matrix\(([^)]+)\)$/.exec(snap.transform);
    const n = m ? m[1].split(',').map(Number) : null;
    if (n && n[0] === 1 && n[1] === 0 && n[2] === 0 && n[3] === 1) {
      if (n[4]) report('transform', 'unsupported', `translateX ${round(n[4])}px`);
      y += n[5];
    } else report('transform', 'unsupported', `${snap.transform} (only a vertical translation is supported)`);
  }
  if (!isNone(snap.scale)) report('scale', 'unsupported', `scale: ${snap.scale}`);
  if (!isNone(snap.rotate)) report('rotate', 'unsupported', `rotate: ${snap.rotate}`);
  v.offsetY = round(y);

  // ---- everything else the shader cannot draw ----
  for (const p of ['text-shadow', 'filter', 'backdrop-filter', 'clip-path', 'mix-blend-mode']) {
    if (!isNone(snap[p])) report(p, 'unsupported', `${p}: ${snap[p]}`);
  }
  const mask = isNone(snap['mask-image']) ? snap['-webkit-mask-image'] : snap['mask-image'];
  if (!isNone(mask)) report('mask', 'unsupported', `mask-image: ${mask}`);
  if (!isNone(snap['outline-style']) && px(snap['outline-width']) > 0 && parseCssColor(snap['outline-color']).a > 0) {
    report('outline', 'unsupported', `outline ${snap['outline-width']} ${snap['outline-style']} (focus rings are drawn separately)`);
  }
  for (const [p, ps] of Object.entries(snap.pseudo)) {
    if (isNone(ps.content)) continue;
    const paints = parseCssColor(ps['background-color']).a > 0 || !isNone(ps['background-image'])
      || px(ps['border-top-width']) > 0 || !isNone(ps['box-shadow']);
    if (paints) report(p, 'unsupported', `${p} pseudo-element decoration not exported`);
  }
  for (const k of ['fillFrom', 'fillTo', 'borderColor', 'textColor']) {
    if (v[k].approx) report(k, 'approximated', 'colour converted to 8-bit sRGB');
  }
  return v;
}

/** UixVisual values -> the JSON object of one state (colours as expressions, radius as a token when it matches). */
export function visualToSpec(v, theme, preferred = [], report = () => {}) {
  // Role defaults break ties between equal tokens (text vs on-secondary are both #fafafa in the dark theme).
  const ROLE = { fill: [], border: ['border'], text: ['text', 'text-muted'] };
  const col = (c, role, property) => {
    const wanted = [...preferred, ...ROLE[role]];
    const expr = colorToExpression(c, theme, wanted);
    const twins = wanted.includes(expr) ? [] : tokenTwins(expr, theme);
    if (twins.length) report(property, 'info', `"${expr}" has the same value as ${twins.join(', ')} in this theme; check the token is the intended one`);
    return expr;
  };
  const spec = {};
  const from = col(v.fillFrom, 'fill', STYLE_FIELDS.fillFrom);
  const to = col(v.fillTo, 'fill', STYLE_FIELDS.fillTo);
  if (from === to) spec[STYLE_KEYS.fill] = from;
  else {
    spec[STYLE_FIELDS.fillFrom] = from;
    spec[STYLE_FIELDS.fillTo] = to;
  }
  spec[STYLE_FIELDS.gradientAngle] = v.gradientAngle;
  spec[STYLE_FIELDS.borderColor] = col(v.borderColor, 'border', STYLE_FIELDS.borderColor);
  spec[STYLE_FIELDS.borderWidth] = v.borderWidth;
  spec[STYLE_FIELDS.textColor] = col(v.textColor, 'text', STYLE_FIELDS.textColor);
  const exactToken = v.radius === 0 ? 'none'
    : ['sm', 'md', 'lg', 'full'].find((k) => Math.abs(theme.radii[k] - v.radius) < 0.001);
  const radiusToken = exactToken ?? (v.radiusIsPill ? 'full' : null);
  if (!exactToken && radiusToken) {
    report(STYLE_FIELDS.radius, 'info', `${v.radius}px radius fully rounds this element, so it was exported as "full" (a pill at any size)`);
  }
  spec[STYLE_FIELDS.radius] = radiusToken ?? v.radius;
  spec[STYLE_FIELDS.elevation] = v.elevation;
  spec[STYLE_FIELDS.offsetY] = v.offsetY;
  spec[STYLE_FIELDS.opacity] = v.opacity;
  return spec;
}

/** Resolves one exported state back to CSS (for the preview; proves every expression evaluates). */
export function specToCss(spec, theme) {
  const col = (e) => C.toCss(evalColorExpression(e, theme));
  const from = spec[STYLE_KEYS.fill] ?? spec[STYLE_FIELDS.fillFrom];
  const to = spec[STYLE_KEYS.fill] ?? spec[STYLE_FIELDS.fillTo];
  const r = spec[STYLE_FIELDS.radius];
  const radius = typeof r === 'number' ? r : r === 'none' ? 0 : theme.radii[r];
  return {
    // border-box (origin and clip): the gradient spans the border like the CSS controls and the shader; the default
    // padding-box origin would repeat the gradient tile under a translucent border.
    background: `linear-gradient(${spec[STYLE_FIELDS.gradientAngle]}deg, ${col(from)}, ${col(to)}) border-box`,
    border: `${spec[STYLE_FIELDS.borderWidth]}px solid ${col(spec[STYLE_FIELDS.borderColor])}`,
    color: col(spec[STYLE_FIELDS.textColor]),
    borderRadius: `${Math.min(radius, 9999)}px`,
    boxShadow: shadowCss(theme, spec[STYLE_FIELDS.elevation]),
    translate: `0 ${spec[STYLE_FIELDS.offsetY]}px`,
    opacity: String(spec[STYLE_FIELDS.opacity]),
  };
}

/**
 * Captures el and builds the style document. Returns { doc, report } where report entries are
 * { states: [...], property, kind, message } (identical losses in several states merged).
 */
export function exportElementStyle(el, theme, { name, base } = {}) {
  const capture = captureStates(el);
  const preferred = preferredTokens(el);
  const entries = new Map();
  const states = {};
  for (const state of STATES) {
    const snap = capture.states[state];
    const report = (property, kind, message) => {
      const key = `${kind}|${property}|${message}`;
      const e = entries.get(key) ?? { states: [], property, kind, message };
      if (!e.states.includes(state)) e.states.push(state);
      entries.set(key, e);
    };
    states[state] = visualToSpec(mapSnapshot(snap, theme, report), theme, preferred, report);
  }
  const info = [];
  if (capture.stripped.length) {
    info.push({ states: [], property: 'element', kind: 'info', message: `state markers ${capture.stripped.join(', ')} removed for the capture` });
  }
  const order = { unsupported: 0, approximated: 1, info: 2 };
  const report = [...entries.values(), ...info].sort((a, b) => order[a.kind] - order[b.kind]);
  const doc = {
    [STYLE_KEYS.format]: STYLE_FORMAT.format,
    [STYLE_KEYS.version]: STYLE_FORMAT.version,
    [STYLE_KEYS.name]: name || defaultStyleName(el),
    ...(base ? { [STYLE_KEYS.base]: base } : {}),
    [STYLE_KEYS.states]: states,
    report,
    source: {
      element: describeElement(el),
      theme: theme.name,
      exported: new Date().toISOString(),
    },
  };
  return { doc, report };
}

export function serializeStyleDocument(doc) {
  return JSON.stringify(doc, null, 2);
}

export function describeElement(el) {
  const cls = [...el.classList].filter((c) => !c.startsWith('pg-force-')).map((c) => `.${c}`).join('');
  return `${el.tagName.toLowerCase()}${el.id ? `#${el.id}` : ''}${cls}`;
}

/** custom.{block}.{modifier} from BEM classes, e.g. uix-btn uix-btn--danger -> custom.btn.danger. */
export function defaultStyleName(el) {
  const classes = [...el.classList];
  const block = classes.find((c) => /^uix-[a-z0-9-]+$/.test(c) && !c.includes('--'));
  const SIZES = ['xs', 'sm', 'md', 'lg', 'xl'];
  const mod = block && classes.map((c) => c.startsWith(`${block}--`) ? c.slice(block.length + 2) : null)
    .find((m) => m && !SIZES.includes(m));
  return ['custom', block ? block.slice(4) : el.tagName.toLowerCase(), mod].filter(Boolean).join('.');
}

// ---------------------------------------------------------------------------------------------
// Panel
// ---------------------------------------------------------------------------------------------

const esc = (s) => String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

/** The element a click on target selects: the nearest BEM block / modifier element (uix-*, no __ part). */
function pickable(target) {
  if (!(target instanceof Element)) return null;
  const stage = document.getElementById('stage');
  if (!stage?.contains(target) || target.closest('.pg-drawer, .pg-toolbar')) return null;
  for (let n = target; n && n !== stage; n = n.parentElement) {
    if ([...n.classList].some((c) => c.startsWith('uix-') && !c.includes('__'))) return n;
  }
  return target;
}

/** store: { getTheme() } */
export function initStyleExporter(store) {
  const panel = document.getElementById('exporter');
  const toggle = document.getElementById('exporter-toggle');
  const body = panel.querySelector('.pg-drawer__body');
  const statusEl = panel.querySelector('.pg-drawer__status');
  const $ = (sel) => panel.querySelector(sel);
  let selected = null;
  let current = null;
  let statusTimer = 0;

  const setStatus = (text, kind = '') => {
    statusEl.textContent = text;
    statusEl.className = `pg-drawer__status${kind ? ` is-${kind}` : ''}`;
    clearTimeout(statusTimer);
    if (kind === 'ok') statusTimer = setTimeout(() => setStatus(''), 4000);
  };

  const setOpen = (open) => {
    document.body.dataset.exporter = open ? 'open' : 'closed';
    toggle.setAttribute('aria-expanded', String(open));
    panel.inert = !open;
    if (!open) stopPick();
  };
  toggle.addEventListener('click', () => setOpen(document.body.dataset.exporter !== 'open'));
  $('[data-act=close]').addEventListener('click', () => { setOpen(false); toggle.focus(); });

  body.innerHTML = `
    <div class="pg-field"><span>Element</span><code class="pg-exporter__el" data-el>(none — click “Pick element”)</code></div>
    <div class="pg-field"><label for="sx-name">name</label><input type="text" id="sx-name" data-name spellcheck="false" placeholder="custom.btn.primary"></div>
    <div class="pg-field"><label for="sx-base">base <small>(optional class)</small></label><input type="text" id="sx-base" data-base spellcheck="false" placeholder="button.primary"></div>
    <p class="pg-exporter__hint">Captures normal / hover / active / disabled without hovering. Look only: fill, gradient, border, radius, shadow (as elevation), opacity, text colour, lift.</p>
    <div class="pg-exporter__preview" data-preview></div>
    <h3 class="pg-exporter__h">Unsupported / approximated</h3>
    <ul class="pg-exporter__report" data-report><li data-kind="info">Nothing captured yet.</li></ul>
    <h3 class="pg-exporter__h">Style JSON <small>(ModConfig/betteruix-styles/)</small></h3>
    <textarea class="pg-exporter__json" data-json spellcheck="false" readonly></textarea>
    <div class="pg-exporter__actions">
      <button type="button" class="pg-btn pg-btn--accent" data-act="download" disabled>Download</button>
      <button type="button" class="pg-btn" data-act="copy" disabled>Copy</button>
    </div>`;

  const nameInput = $('[data-name]');
  const baseInput = $('[data-base]');

  const render = () => {
    const theme = store.getTheme();
    const ready = !!current;
    $('[data-act=download]').disabled = !ready;
    $('[data-act=copy]').disabled = !ready;
    $('[data-act=parent]').disabled = !selected?.parentElement || selected.parentElement.id === 'stage';
    $('[data-act=recapture]').disabled = !selected;
    $('[data-el]').textContent = selected ? describeElement(selected) : '(none — click “Pick element”)';
    if (!current) return;
    const doc = { ...current.doc, [STYLE_KEYS.name]: nameInput.value.trim() || current.doc[STYLE_KEYS.name] };
    if (baseInput.value.trim()) doc[STYLE_KEYS.base] = baseInput.value.trim();
    else delete doc[STYLE_KEYS.base];
    // Keep key order: format, version, name, base, states, report, source.
    const ordered = Object.fromEntries(['format', 'version', 'name', 'base', 'states', 'report', 'source']
      .filter((k) => k in doc).map((k) => [k, doc[k]]));
    current.text = serializeStyleDocument(ordered);
    current.name = ordered.name;
    $('[data-json]').value = current.text;

    $('[data-preview]').innerHTML = STATES.map((st) => {
      let css;
      try { css = specToCss(current.doc.states[st], theme); } catch (err) { return `<div class="pg-exporter__cell"><div class="pg-exporter__swatch is-error" title="${esc(err.message)}">!</div><span>${st}</span></div>`; }
      const style = `background:${css.background};border:${css.border};color:${css.color};border-radius:${css.borderRadius};box-shadow:${css.boxShadow};translate:${css.translate};opacity:${css.opacity}`;
      return `<div class="pg-exporter__cell"><div class="pg-exporter__swatch" style="${esc(style)}">Aa</div><span>${st}</span></div>`;
    }).join('');

    $('[data-report]').innerHTML = current.report.length
      ? current.report.map((r) => `<li data-kind="${r.kind}"><b>${esc(r.kind)}</b> ${esc(r.property)}${r.states.length && r.states.length < STATES.length ? ` <small>(${esc(r.states.join(', '))})</small>` : ''}: ${esc(r.message)}</li>`).join('')
      : '<li data-kind="ok">Everything maps exactly.</li>';
  };

  const capture = () => {
    if (!selected) return;
    if (!selected.isConnected) {
      setStatus('The element is gone (the view re-rendered); pick it again.', 'error');
      selected = null;
      current = null;
      render();
      return;
    }
    try {
      const { doc, report } = exportElementStyle(selected, store.getTheme(), {});
      current = { doc, report };
      if (!nameInput.dataset.touched) nameInput.value = doc[STYLE_KEYS.name];
      render();
      setStatus(`Captured ${describeElement(selected)} with theme “${store.getTheme().name}”.`, 'ok');
    } catch (err) {
      console.error(err);
      setStatus(`Capture failed: ${err.message}`, 'error');
    }
  };

  const select = (el) => {
    selected = el;
    delete nameInput.dataset.touched;
    capture();
  };

  // ---- pick mode ----
  const highlight = document.createElement('div');
  highlight.className = 'pg-pick-highlight';
  highlight.hidden = true;
  document.body.appendChild(highlight);
  let picking = false;

  const showHighlight = (el) => {
    if (!el) { highlight.hidden = true; return; }
    const r = el.getBoundingClientRect();
    Object.assign(highlight.style, { left: `${r.left}px`, top: `${r.top}px`, width: `${r.width}px`, height: `${r.height}px` });
    highlight.dataset.label = describeElement(el);
    highlight.hidden = false;
  };
  const onMove = (e) => showHighlight(pickable(e.target));
  const swallow = (e) => {
    if (!pickable(e.target)) return;
    e.preventDefault();
    e.stopPropagation();
  };
  const onClick = (e) => {
    const el = pickable(e.target);
    if (!el) return;
    e.preventDefault();
    e.stopPropagation();
    stopPick();
    select(el);
  };
  const onKey = (e) => {
    if (e.key === 'Escape') { e.preventDefault(); stopPick(); setStatus('Pick cancelled.'); }
  };
  function startPick() {
    if (picking) return;
    picking = true;
    document.body.classList.add('is-picking');
    $('[data-act=pick]').setAttribute('aria-pressed', 'true');
    window.addEventListener('pointermove', onMove, true);
    for (const t of ['pointerdown', 'mousedown', 'pointerup', 'mouseup']) window.addEventListener(t, swallow, true);
    window.addEventListener('click', onClick, true);
    window.addEventListener('keydown', onKey, true);
    setStatus('Click an element in the showcase (Esc cancels).');
  }
  function stopPick() {
    if (!picking) return;
    picking = false;
    document.body.classList.remove('is-picking');
    $('[data-act=pick]').setAttribute('aria-pressed', 'false');
    window.removeEventListener('pointermove', onMove, true);
    for (const t of ['pointerdown', 'mousedown', 'pointerup', 'mouseup']) window.removeEventListener(t, swallow, true);
    window.removeEventListener('click', onClick, true);
    window.removeEventListener('keydown', onKey, true);
    highlight.hidden = true;
  }

  // ---- actions ----
  $('[data-act=pick]').addEventListener('click', () => (picking ? stopPick() : startPick()));
  $('[data-act=parent]').addEventListener('click', () => {
    if (selected?.parentElement && selected.parentElement.id !== 'stage') select(selected.parentElement);
  });
  $('[data-act=recapture]').addEventListener('click', capture);
  nameInput.addEventListener('input', () => { nameInput.dataset.touched = '1'; render(); });
  baseInput.addEventListener('input', render);
  const fileName = () => `${(current?.name || 'style').replace(/[^\w.-]+/g, '-')}.json`;
  $('[data-act=download]').addEventListener('click', () => {
    if (!current) return;
    const blob = new Blob([current.text], { type: 'application/json' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = fileName();
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(a.href), 1000);
    setStatus(`Exported ${fileName()} — copy it to %APPDATA%\\VintagestoryData\\ModConfig\\betteruix-styles\\.`, 'ok');
  });
  $('[data-act=copy]').addEventListener('click', async () => {
    if (!current) return;
    try {
      await navigator.clipboard.writeText(current.text);
      setStatus('Style JSON copied to the clipboard.', 'ok');
    } catch {
      setStatus('Clipboard access was blocked by the browser.', 'error');
    }
  });

  setOpen(false);
  render();
  return { setOpen, capture, render };
}
