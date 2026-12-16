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
// and animations are frozen meanwhile (a global !important rule plus inline !important on the element, its ancestors
// and descendants, which also beats an author `transition: ... !important`) so the computed values are the end
// states. Everything is restored before returning (with transitions still frozen, so nothing animates back).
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

// Colour bytes exactly as UixColor.ToHex writes them (float32 channel * 255, rounded half-to-even).
const f32 = Math.fround;
const roundHalfEven = (x) => (Math.abs(x % 1) === 0.5 ? 2 * Math.round(x / 2) : Math.round(x));
const toByte = (v) => roundHalfEven(f32(f32(Math.min(1, Math.max(0, Number.isFinite(v) ? v : 0))) * 255));
const bytesOf = (c) => [toByte(c.r), toByte(c.g), toByte(c.b), toByte(c.a)];
/**
 * Largest channel difference in bytes. A fully transparent colour keeps its rgb: C# lerps straight colours between
 * states, so alpha(surface-raised, 0) and transparent black animate differently.
 */
function byteError(a, b) {
  return Math.max(Math.abs(a[0] - b[0]), Math.abs(a[1] - b[1]), Math.abs(a[2] - b[2]), Math.abs(a[3] - b[3]));
}

/**
 * Colour-matching tolerance in bytes. The browser rounds colour maths half-up, UixColor.ToHex half-to-even, so the
 * same recipe (color-mix(X 92%, white) vs lighten(X, 0.08)) can land 1/255 apart.
 */
export const COLOR_MATCH_TOLERANCE = 1;

/**
 * Token roles per property, for ranking equally simple candidates (a token whose value another token shares, e.g.
 * text = on-secondary in the dark preset). role: what the property normally uses; on-* tokens are paired with a
 * fill and only plausible as text (or when the element names the role).
 */
const TOKEN_ROLES = {
  fill: ['background', 'surface', 'surface-raised', 'primary', 'secondary', 'danger', 'success', 'warning'],
  border: ['border', 'focus-ring'],
  text: ['text', 'text-muted'],
};

function tokenPenalty(k, role, preferred) {
  const onToken = k.startsWith('on-');
  const fits = role === 'text' || !onToken;
  if (fits && preferred.includes(k)) return -0.05;
  if ((TOKEN_ROLES[role] ?? TOKEN_ROLES.fill).includes(k)) return 0;
  if (onToken) return role === 'text' ? 0.1 : 0.3;
  return 0.15;
}

// Candidate cost: complexity class, exactness, token role, a round amount. An inexact match (1/255 off) only arises
// from colour maths in the CSS, so any exact token / alpha / lighten / darken beats it (rustbound: lighten(surface-
// raised, 0.02) exact vs secondary 1/255 off); but a 1/255-off token / alpha / shade still beats a mix() or a
// wrapped alpha(...), where a coincidental exact match among 17 x 16 x 99 candidates is the likelier explanation.
const COMPLEXITY = { token: 0, alpha: 1, shade: 2, mix: 5, wrapped: 3 };
const INEXACT_PENALTY = 2.5;
const gridPenalty = (i) => (i % 10 === 0 ? 0 : i % 5 === 0 ? 0.005 : 0.01);

/**
 * Finds the simplest theme-token expression for a colour, so the exported style follows the preset. Candidates:
 * transparent, token, alpha(token, a) / multiply-alpha(token, f), lighten/darken(token, n), mix(a, b, n) (n on a 0.01
 * grid, rounder amounts preferred), lighten/darken/mix wrapped in alpha(); each must land within
 * COLOR_MATCH_TOLERANCE of the colour (UixColor.ToHex bytes). Ranked by complexity and exactness (see COMPLEXITY),
 * then token role (role: 'fill' | 'border' | 'text'; preferred = tokens the element names), then a round amount.
 * No candidate: the literal hex.
 * Returns { expr, exact, error, complexity, tokens, literal }.
 */
export function matchColorExpression(c, theme, { role = 'fill', preferred = [] } = {}) {
  const safe = { r: c.r, g: c.g, b: c.b, a: c.a };
  for (const k of ['r', 'g', 'b', 'a']) if (!Number.isFinite(safe[k])) safe[k] = 0;
  const target = bytesOf(safe);
  if (target.every((b) => b === 0)) return { expr: 'transparent', exact: true, error: 0, complexity: 0, tokens: [], literal: false };
  const tok = Object.fromEntries(COLOR_KEYS.map((k) => [k, C.parseHex(theme.colors[k])]));
  const F = formatPlainFloat; // canonical expression number text, as UixColorExpression writes it
  const tv = target.map((b) => b / 255);
  let best = null;
  const consider = (expr, col, complexity, tokens, extra = 0) => {
    const error = byteError(bytesOf(col), target);
    if (error > COLOR_MATCH_TOLERANCE) return;
    const pen = tokens.reduce((m, k) => Math.max(m, tokenPenalty(k, role, preferred)), -Infinity);
    const cost = complexity + pen + (error ? INEXACT_PENALTY : 0) + extra + error * 0.001;
    if (!best || cost < best.cost - 1e-9) best = { expr, cost, exact: error === 0, error, complexity, tokens, literal: false };
  };
  // alpha() / multiply-alpha() amounts: 2 decimals preferred, then 3, then the exact float.
  const amounts = (a) => {
    const out = [];
    for (const [v, extra] of [[round(a, 2), 0], [round(a, 3), 0.01], [Number(F(a)), 0.02]]) {
      if (Number.isFinite(v) && v >= 0 && !out.some((o) => o.v === v)) out.push({ v, extra });
    }
    return out;
  };
  const wrapAlpha = (inner, col, complexity, tokens, extra) => {
    if (toByte(col.a) === target[3]) return;
    for (const { v, extra: e } of amounts(safe.a)) consider(`alpha(${inner}, ${F(v)})`, C.withAlpha(col, v), complexity + COMPLEXITY.wrapped, tokens, extra + e);
  };
  // Grid amounts i/100 around the exact solution of one channel (the one with the widest span, the most precise).
  const gridAround = (from, span, toward) => {
    if (Math.abs(span) < 4 / 255) return [];
    const n = (toward - from) / span;
    if (!(n > -0.02 && n < 1.02)) return [];
    const out = [];
    for (let i = Math.floor(n * 100) - 1; i <= Math.ceil(n * 100) + 1; i++) if (i >= 1 && i <= 99) out.push(i);
    return out;
  };
  const widest = (spans) => spans.reduce((bi, s, i) => (Math.abs(s) > Math.abs(spans[bi]) ? i : bi), 0);

  for (const k of COLOR_KEYS) consider(k, tok[k], COMPLEXITY.token, [k]);
  for (const k of COLOR_KEYS) {
    const t = tok[k];
    const translucent = t.a > 0 && t.a < 1;
    // A factor above 1 (amplifying a translucent token) is an unlikely recipe: rank it after a plain alpha().
    if (translucent) for (const { v, extra } of amounts(safe.a / t.a)) consider(`multiply-alpha(${k}, ${F(v)})`, C.multiplyAlpha(t, v), COMPLEXITY.alpha, [k], extra + (v > 1 ? 0.05 : 0));
    for (const { v, extra } of amounts(safe.a)) consider(`alpha(${k}, ${F(v)})`, C.withAlpha(t, v), COMPLEXITY.alpha, [k], extra + (translucent ? 0.005 : 0));
  }
  for (const k of COLOR_KEYS) {
    const t = tok[k];
    const ch = [t.r, t.g, t.b];
    for (const fn of ['lighten', 'darken']) {
      const spans = ch.map((v) => (fn === 'lighten' ? 1 - v : -v));
      const i0 = widest(spans);
      for (const i of gridAround(ch[i0], spans[i0], tv[i0])) {
        const m = fn === 'lighten' ? C.lighten(t, i / 100) : C.darken(t, i / 100);
        const inner = `${fn}(${k}, ${F(i / 100)})`;
        consider(inner, m, COMPLEXITY.shade, [k], gridPenalty(i));
        wrapAlpha(inner, m, COMPLEXITY.shade, [k], gridPenalty(i));
      }
    }
  }
  for (const a of COLOR_KEYS) {
    for (const b of COLOR_KEYS) {
      if (a === b) continue;
      const ta = tok[a];
      const tb = tok[b];
      const spans = [tb.r - ta.r, tb.g - ta.g, tb.b - ta.b];
      const i0 = widest(spans);
      for (const i of gridAround([ta.r, ta.g, ta.b][i0], spans[i0], tv[i0])) {
        const m = C.mix(ta, tb, i / 100);
        const inner = `mix(${a}, ${b}, ${F(i / 100)})`;
        const extra = gridPenalty(i) + (i > 50 ? 0.001 : 0); // mix(a, b, 0.2) reads better than mix(b, a, 0.8)
        consider(inner, m, COMPLEXITY.mix, [a, b], extra);
        wrapAlpha(inner, m, COMPLEXITY.mix, [a, b], extra);
      }
    }
  }
  return best ?? { expr: C.toHex(safe), exact: true, error: 0, complexity: 0, tokens: [], literal: true };
}

/** The expression string for a colour (see matchColorExpression). */
export function colorToExpression(c, theme, preferred = [], role = 'fill') {
  return matchColorExpression(c, theme, { role, preferred }).expr;
}

/** Other tokens whose value equals the token the expression names (for an ambiguity note), else []. */
export function tokenTwins(expression, theme) {
  if (!COLOR_KEYS.includes(expression)) return [];
  const hex = C.normalizeHex(theme.colors[expression]);
  return COLOR_KEYS.filter((k) => k !== expression && C.normalizeHex(theme.colors[k]) === hex);
}

/**
 * Role words in class names / data values / ARIA state that name a token without spelling it (designer
 * abbreviations): .btn-sec -> secondary, .tag--ok -> success, .err -> danger ... (.count is no hint: badge.count is the neutral
 * count pill since audit CO-06).
 */
const TOKEN_HINTS = {
  sec: 'secondary', second: 'secondary',
  pri: 'primary', prim: 'primary', cta: 'primary', accent: 'primary', info: 'primary', brand: 'primary',
  warn: 'warning', caution: 'warning',
  err: 'danger', error: 'danger', bad: 'danger', invalid: 'danger', destructive: 'danger', delete: 'danger',
  ok: 'success', good: 'success', positive: 'success',
  muted: 'text-muted', dim: 'text-muted',
};

/** Tokens named by the element's classes / data attributes / ARIA state (uix-btn--danger, data-tone="success", .btn-sec). */
export function preferredTokens(el) {
  const words = [...el.classList, ...Object.values(el.dataset ?? {})].join(' ').toLowerCase();
  const named = COLOR_KEYS.filter((k) => new RegExp(`(^|[\\s_]|-)${k}($|[\\s_]|-)`).test(words));
  const parts = words.split(/[\s_-]+/).filter(Boolean);
  for (const w of parts) if (TOKEN_HINTS[w]) named.push(TOKEN_HINTS[w]);
  if (el.getAttribute?.('aria-invalid') === 'true') named.push('danger');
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

/**
 * Parses a computed CSS colour into straight-alpha channels 0..1. approx = read back through a canvas. Never returns
 * non-finite channels: text that is not one whole colour (e.g. "rgb(...) calc(100% - 2px)") or does not parse comes
 * back transparent with invalid: true.
 */
export function parseCssColor(str) {
  const s = String(str ?? '').trim().toLowerCase();
  if (!s || s === 'transparent' || s === 'none') return { ...TRANSPARENT };
  const invalid = () => ({ ...TRANSPARENT, invalid: true });
  // One balanced token only: "rgb(...) calc(...)" splits into two top-level tokens.
  if (splitTop(s, 'ws').length !== 1) return invalid();
  const byte = (v) => Math.fround(Math.min(255, Math.max(0, Math.round(v))) / 255);
  const finite = (...v) => v.every(Number.isFinite);
  let m = /^rgba?\(([^()]*)\)$/.exec(s);
  if (m) {
    const parts = m[1].split(/[\s,/]+/).filter(Boolean);
    const num = (p) => (p === 'none' ? 0 : p.endsWith('%') ? parseFloat(p) * 2.55 : parseFloat(p));
    const a = parts[3] === undefined ? 1 : parts[3] === 'none' ? 0 : parts[3].endsWith('%') ? parseFloat(parts[3]) / 100 : parseFloat(parts[3]);
    const rgb = parts.slice(0, 3).map(num);
    if (rgb.length !== 3 || !finite(...rgb, a)) return invalid();
    return { r: byte(rgb[0]), g: byte(rgb[1]), b: byte(rgb[2]), a: Math.fround(Math.min(1, Math.max(0, a))) };
  }
  m = /^color\(srgb\s+([^()]*)\)$/.exec(s);
  if (m) {
    const parts = m[1].split(/[\s/]+/).filter(Boolean).map((p) => (p === 'none' ? 0 : p.endsWith('%') ? parseFloat(p) / 100 : parseFloat(p)));
    const a = parts[3] ?? 1;
    if (parts.length < 3 || !finite(parts[0], parts[1], parts[2], a)) return invalid();
    return { r: byte(parts[0] * 255), g: byte(parts[1] * 255), b: byte(parts[2] * 255), a: Math.fround(Math.min(1, Math.max(0, a))) };
  }
  const hex = C.tryParseHex(s);
  if (hex) return hex;
  // Other colour spaces (oklab(), color-mix() results ...): let the browser convert to 8-bit sRGB.
  if (typeof CSS !== 'undefined' && CSS.supports && !CSS.supports('color', s)) return invalid();
  probeCtx ??= Object.assign(document.createElement('canvas'), { width: 1, height: 1 }).getContext('2d', { willReadFrequently: true });
  probeCtx.clearRect(0, 0, 1, 1);
  probeCtx.fillStyle = '#000';
  probeCtx.fillStyle = s;
  probeCtx.fillRect(0, 0, 1, 1);
  const [r, g, b, a] = probeCtx.getImageData(0, 0, 1, 1).data;
  return { r: byte(r), g: byte(g), b: byte(b), a: Math.fround(a / 255), approx: true };
}

/**
 * Evaluates a gradient stop position (number%, px, or calc() / min() / max() / clamp() over them) to px along a
 * gradient line of the given length. Returns null when it cannot (another unit, a syntax it does not know).
 */
export function evalStopLength(text, lineLength) {
  const s = String(text).trim().toLowerCase();
  let pos = 0;
  const ws = () => { while (pos < s.length && /\s/.test(s[pos])) pos++; };
  const fail = () => { throw new SyntaxError(s); };
  const primary = () => {
    ws();
    if (s[pos] === '(') { pos++; const v = sum(); ws(); if (s[pos] !== ')') fail(); pos++; return v; }
    const fn = /^(calc|min|max|clamp)\(/.exec(s.slice(pos));
    if (fn) {
      pos += fn[0].length;
      const args = [sum()];
      for (ws(); s[pos] === ','; ws()) { pos++; args.push(sum()); }
      if (s[pos] !== ')') fail();
      pos++;
      if (fn[1] === 'calc') { if (args.length !== 1) fail(); return args[0]; }
      if (fn[1] === 'clamp') { if (args.length !== 3) fail(); return Math.max(args[0], Math.min(args[1], args[2])); }
      return fn[1] === 'min' ? Math.min(...args) : Math.max(...args);
    }
    const m = /^([-+]?(?:\d+\.?\d*|\.\d+)(?:e[-+]?\d+)?)(%|px)?/.exec(s.slice(pos));
    if (!m) fail();
    pos += m[0].length;
    const v = Number(m[1]);
    return m[2] === '%' ? (v / 100) * lineLength : v; // unitless only appears as a calc() factor (or 0)
  };
  const product = () => {
    let v = primary();
    for (ws(); s[pos] === '*' || s[pos] === '/'; ws()) {
      const op = s[pos++];
      const r = primary();
      v = op === '*' ? v * r : v / r;
    }
    return v;
  };
  const sum = () => {
    let v = product();
    // CSS requires whitespace around + and - inside calc(); a sign glued to a number belongs to the number.
    for (ws(); (s[pos] === '+' || s[pos] === '-') && /\s/.test(s[pos + 1] ?? ''); ws()) {
      const op = s[pos++];
      const r = product();
      v = op === '+' ? v + r : v - r;
    }
    return v;
  };
  try {
    const v = sum();
    ws();
    return pos === s.length && Number.isFinite(v) ? v : null;
  } catch {
    return null;
  }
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
 * and 100% of the gradient line, plus notes (approximations) and lost (unsupported) for whatever that loses.
 * A hard colour stop (two stops at one position: stripes, an underline) cannot be drawn by a 2-stop gradient
 * (N-stop gradients: TODO-0156): the dominant region between hard stops is exported instead.
 */
export function parseLinearGradient(text, w = 1, h = 1) {
  const notes = [];
  const lost = [];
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
  const isPos = (p) => /^[-+]?(\d+\.?\d*|\.\d+)(e[-+]?\d+)?(%|px)?$/i.test(p) || /^(calc|min|max|clamp)\(/i.test(p);
  const pos = (p) => {
    const px = evalStopLength(p, lineLength);
    return px === null ? null : px / lineLength;
  };

  const stops = [];
  let hints = 0;
  for (const part of parts) {
    // Tokens are whole balanced values: a colour (rgb(...), color(...), a name) or a position (12%, calc(...)).
    const tokens = splitTop(part, 'ws');
    const positions = tokens.filter(isPos);
    const colours = tokens.filter((t) => !isPos(t));
    if (colours.length === 0) { hints++; continue; }
    const c = colours.length === 1 ? parseCssColor(colours[0]) : { ...TRANSPARENT, invalid: true };
    if (c.invalid) {
      lost.push(`unparsed colour stop "${part}" dropped`);
      continue;
    }
    if (positions.length === 0) stops.push({ c, p: null });
    for (const p of positions) {
      const v = pos(p);
      if (v === null) lost.push(`stop position "${p}" not understood; the stop was spaced evenly instead`);
      stops.push({ c, p: v });
    }
  }
  if (hints) notes.push('colour hints (midpoints) ignored');
  if (stops.length === 0) return { angle, from: { ...TRANSPARENT }, to: { ...TRANSPARENT }, notes, lost };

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
  const pct = (p) => `${round(p * 100, 1)}%`;
  if (stops.some((s) => s.c.approx)) notes.push('a stop colour was converted to 8-bit sRGB');

  // Hard stops inside the box: two stops at one position with different colours.
  const EPS = 1e-6;
  const hard = [];
  for (let i = 1; i < stops.length; i++) {
    const p = stops[i].p;
    if (p > EPS && p < 1 - EPS && Math.abs(p - stops[i - 1].p) < EPS && C.toHex(stops[i].c) !== C.toHex(stops[i - 1].c)) {
      if (!hard.some((x) => Math.abs(x - p) < EPS)) hard.push(p);
    }
  }
  if (hard.length) {
    const edges = [0, ...hard, 1];
    let s0 = edges[0];
    let s1 = edges[1];
    for (let i = 2; i < edges.length; i++) {
      if (edges[i] - edges[i - 1] > s1 - s0 + EPS) { s0 = edges[i - 1]; s1 = edges[i]; }
    }
    const from = at(Math.min(1, s0 + EPS));
    const to = at(Math.max(0, s1 - EPS));
    const solid = C.toHex(from) === C.toHex(to);
    lost.push(`hard colour stop at ${hard.map(pct).join(', ')} (stripe / underline) needs an N-stop gradient (TODO-0156); `
      + `exported only the dominant region ${pct(s0)}–${pct(s1)} as the ${solid ? 'fill' : 'gradient'}, the rest is lost`);
    return { angle, from, to, notes, lost };
  }

  const distinct = new Set(stops.map((s) => C.toHex(s.c))).size;
  if (distinct > 2) {
    notes.push(`${stops.length} colour stops; exported the colours at 0% and 100% (middle stops lost)`);
  } else if (distinct === 2 && (stops[0].p !== 0 || stops[stops.length - 1].p !== 1)) {
    notes.push(`stops at ${pct(stops[0].p)} / ${pct(stops[stops.length - 1].p)} stretched to 0% / 100%`);
  }
  return { angle, from: at(0), to: at(1), notes, lost };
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
  '-webkit-text-stroke-width', '-webkit-text-stroke-color',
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
  // Freeze motion: a global !important rule (covers pseudo-elements) plus inline !important on the element, its
  // ancestors and descendants: an author `transition: ... !important` outranks the global rule by specificity, but
  // nothing outranks an inline !important declaration.
  const freeze = document.createElement('style');
  freeze.textContent = '*, *::before, *::after { transition: none !important; animation: none !important; }';
  document.head.appendChild(freeze);
  const unfreezeInline = freezeInline(el);
  const restoreRules = neutralizeDynamicPseudos();
  const marks = stripStateMarkers(el);
  const states = {};
  try {
    for (const state of STATES) {
      const undo = applyState(el, state);
      try {
        settleAnimations(el);
        states[state] = snapshot(el);
      } finally { undo(); }
    }
  } finally {
    marks.restore();
    restoreRules();
    // Recompute styles while transitions are still frozen, so nothing animates back from the last forced state.
    void document.documentElement.offsetWidth;
    getComputedStyle(el).opacity;
    settleAnimations(el);
    unfreezeInline();
    freeze.remove();
  }
  return { states, stripped: marks.stripped };
}

/** Inline `transition / animation: none !important` on el, its ancestors and descendants; returns the undo. */
function freezeInline(el) {
  const nodes = [...el.querySelectorAll('*')];
  for (let n = el; n instanceof Element; n = n.parentElement) nodes.push(n);
  const saved = [];
  for (const n of nodes) {
    if (!n.style) continue;
    saved.push([n, n.getAttribute('style')]);
    n.style.setProperty('transition', 'none', 'important');
    n.style.setProperty('animation', 'none', 'important');
  }
  return () => {
    for (const [n, s] of saved) if (s === null) n.removeAttribute('style'); else n.setAttribute('style', s);
  };
}

/**
 * Jumps any CSS transition still running on el's subtree or ancestors to its end value (belt and braces for the
 * inline freeze; CSS animations are already removed by animation: none).
 */
function settleAnimations(el) {
  if (typeof el.getAnimations !== 'function' || typeof CSSTransition === 'undefined') return;
  const anims = el.getAnimations({ subtree: true });
  for (let n = el.parentElement; n; n = n.parentElement) anims.push(...n.getAnimations());
  for (const a of anims) {
    if (a instanceof CSSTransition) {
      try { a.finish(); } catch { a.cancel(); }
    }
  }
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
    g.lost.forEach((n) => report('background-image', 'unsupported', n));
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

  // ---- shadow: one outer drop shadow, as an elevation level; rings (0 0 0 Npx) as the border ----
  const shadows = parseBoxShadows(snap['box-shadow']).filter((s) => s.color.a > 0 && (s.blur || s.x || s.y || s.spread));
  const inset = shadows.filter((s) => s.inset);
  const outerAll = shadows.filter((s) => !s.inset);
  if (inset.length) report('box-shadow', 'unsupported', `${inset.length} inset shadow(s) not exported`);
  // A zero-offset, zero-blur, spread-only layer is a solid ring around the box (a border drawn outside), not depth.
  const isRing = (s) => !s.x && !s.y && !s.blur && s.spread > 0;
  const rings = outerAll.filter(isRing);
  const outer = outerAll.filter((s) => !isRing(s));
  const ringText = (s) => `0 0 0 ${round(s.spread)}px ${C.toHex(s.color)}`;
  if (rings.length) {
    const [ring, ...rest] = rings;
    if (!visible.length) {
      v.borderWidth = round(ring.spread);
      v.borderColor = ring.color;
      report('box-shadow', 'approximated', `ring shadow ${ringText(ring)} exported as a ${round(ring.spread)}px border (drawn inside the box, the ring paints outside it)`);
    } else {
      report('box-shadow', 'unsupported', `ring shadow ${ringText(ring)} not exported (the element already has a border; UixVisual has one)`);
    }
    rest.forEach((s) => report('box-shadow', 'unsupported', `ring shadow ${ringText(s)} not exported (only one ring maps to the border)`));
  }
  // A text outline (-webkit-text-stroke) on an element without a border: text classes draw their border fields as the glyph outline
  // (C# UixTextOutline: mainmenu.credits.*, bossbar.label), so it is exported there.
  const strokeW = px(snap['-webkit-text-stroke-width'] ?? '0');
  const strokeC = strokeW > 0 ? parseCssColor(snap['-webkit-text-stroke-color'] ?? 'transparent') : null;
  if (strokeC && strokeC.a > 0) {
    if (v.borderWidth === 0) {
      v.borderWidth = round(strokeW);
      v.borderColor = strokeC;
      report('-webkit-text-stroke', 'info', `text outline ${round(strokeW)}px ${C.toHex(strokeC)} exported as the border (a text class draws its border as the glyph outline)`);
    } else {
      report('-webkit-text-stroke', 'unsupported', 'text outline not exported (the element already has a border; UixVisual has one)');
    }
  }
  // Elevation from the layer with the most depth (largest blur, then offset); the others are dropped.
  const depth = (s) => s.blur + Math.abs(s.y) + Math.abs(s.x);
  const sh = outer.reduce((a, b) => (!a || depth(b) > depth(a) ? b : a), null) ?? undefined;
  if (outer.length > 1) {
    const dropped = outer.filter((s) => s !== sh).map((s) => `${round(s.x)}px ${round(s.y)}px ${round(s.blur)}px ${round(s.spread)}px`);
    report('box-shadow', 'approximated', `${outer.length} outer shadows; only the deepest (0 ${round(sh.y)}px ${round(sh.blur)}px) exported, dropped ${dropped.join('; ')}`);
  }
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
    if (v[k].invalid) report(k, 'unsupported', 'computed colour could not be parsed; exported transparent');
  }
  return v;
}

/**
 * True when the element paints text of its own: a non-blank text node in a rendered descendant, a text-like
 * input's value / placeholder, or ::before / ::after text content. Text-less controls (a checkbox box, a switch
 * track, a slider thumb) only inherit the browser's default colour, which says nothing about the design.
 */
export function hasRenderedText(el) {
  if (el instanceof HTMLInputElement) {
    if (['checkbox', 'radio', 'range', 'color', 'file', 'hidden', 'image'].includes(el.type)) return false;
    return !!(el.value || el.placeholder);
  }
  if (el instanceof HTMLTextAreaElement || el instanceof HTMLSelectElement) return true;
  const textContent = (node, p) => {
    const c = getComputedStyle(node, p).content;
    return /^(".*\S.*"|'.*\S.*')$/.test(c) || /\b(counter|counters|attr)\(/.test(c);
  };
  if (textContent(el, '::before') || textContent(el, '::after')) return true;
  const walker = document.createTreeWalker(el, NodeFilter.SHOW_TEXT);
  for (let n = walker.nextNode(); n; n = walker.nextNode()) {
    if (!n.data.trim()) continue;
    const parent = n.parentElement;
    if (!parent || parent.getClientRects().length === 0) continue;
    if (getComputedStyle(parent).visibility !== 'hidden') return true;
  }
  return false;
}

/**
 * The text-colour token a text-less control uses in C#: thumbs / handles text-muted (UixFormStyles.SliderThumb),
 * everything else text (checkbox / radio / switch TextColor = Text, the label colour).
 */
export function textlessTextToken(el) {
  const words = [...el.classList, ...Object.values(el.dataset ?? {})].join(' ').toLowerCase();
  return /(^|[\s_-])(thumb|handle|knob|slider)($|[\s_-])/.test(words) ? 'text-muted' : 'text';
}

/**
 * UixVisual values -> the JSON object of one state (colours as expressions, radius as a token when it matches).
 * options.textless: the element paints no text of its own; { omit: true } leaves text-color out (the base class
 * supplies it), { token } exports that role token instead of the meaningless computed colour.
 */
export function visualToSpec(v, theme, preferred = [], report = () => {}, { textless = null } = {}) {
  const col = (c, role, property) => {
    const m = matchColorExpression(c, theme, { role, preferred });
    if (m.literal) {
      report(property, 'info', `no theme-token expression within ${COLOR_MATCH_TOLERANCE}/255 of ${m.expr}; exported as a literal (does not follow other presets)`);
    } else if (m.complexity > 0) {
      report(property, 'info', `"${m.expr}" derived from the theme token${m.tokens.length > 1 ? 's' : ''} ${m.tokens.join(', ')}${m.exact ? '' : ` (within ${m.error}/255 of the computed colour: browser and C# round differently)`}`);
    } else if (!m.exact) {
      report(property, 'info', `"${m.expr}" matched within ${m.error}/255 of the computed colour (browser and C# round differently)`);
    }
    // Every ambiguity, also when the role default won: another token has the same value in this theme only.
    for (const k of m.tokens) {
      const twins = tokenTwins(k, theme);
      if (!twins.length) continue;
      const why = preferred.includes(k) ? 'the element\'s class / data hint'
        : (TOKEN_ROLES[role] ?? []).includes(k) ? `the ${role} role default` : `token-role ranking for ${role}`;
      report(property, 'info', `"${k}" has the same value as ${twins.join(', ')} in this theme; picked by ${why}, check it is the intended token`);
    }
    return m.expr;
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
  if (textless?.omit) {
    report(STYLE_FIELDS.textColor, 'info', `the element paints no text; text-color omitted so the base class supplies it (the computed ${C.toHex(v.textColor)} is only the inherited default)`);
  } else if (textless?.token) {
    spec[STYLE_FIELDS.textColor] = textless.token;
    report(STYLE_FIELDS.textColor, 'info', `the element paints no text; exported the role default "${textless.token}" instead of the inherited ${C.toHex(v.textColor)} (set a base class to inherit its text colour instead)`);
  } else {
    spec[STYLE_FIELDS.textColor] = col(v.textColor, 'text', STYLE_FIELDS.textColor);
  }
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
    // No text-color (a text-less control with a base class): the preview shows the theme text colour.
    color: col(spec[STYLE_FIELDS.textColor] ?? 'text'),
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
  const textless = hasRenderedText(el) ? null : base ? { omit: true } : { token: textlessTextToken(el) };
  const entries = new Map();
  const states = {};
  const reporters = {};
  for (const state of STATES) {
    const snap = capture.states[state];
    const report = (property, kind, message) => {
      const key = `${kind}|${property}|${message}`;
      const e = entries.get(key) ?? { states: [], property, kind, message };
      if (!e.states.includes(state)) e.states.push(state);
      entries.set(key, e);
    };
    reporters[state] = report;
    states[state] = visualToSpec(mapSnapshot(snap, theme, report), theme, preferred, report, { textless });
  }
  noteShadeDirection(states, reporters);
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

/**
 * Hover / active fills exported as lighten() / darken() of the normal fill bake one direction into the document,
 * while built-in C# classes can pick it per theme (UixButtonStyles.HoverDarkens: the primary hover darkens in the
 * dark preset and lightens in others). The format cannot express that rule, so say so.
 */
function noteShadeDirection(states, reporters) {
  const fills = (spec) => [spec[STYLE_KEYS.fill] ?? spec[STYLE_FIELDS.fillFrom], spec[STYLE_KEYS.fill] ?? spec[STYLE_FIELDS.fillTo]];
  // The token the normal fill is built on: a plain token, or lighten / darken of one (a gradient's ends).
  const baseToken = (expr) => (COLOR_KEYS.includes(expr) ? expr : /^(?:lighten|darken)\(([\w-]+), [\d.]+\)$/.exec(expr ?? '')?.[1]);
  const base = fills(states.normal);
  for (const state of ['hover', 'active']) {
    const shaded = [];
    fills(states[state]).forEach((expr, i) => {
      const m = /(lighten|darken)\(([\w-]+), [\d.]+\)/.exec(expr ?? '');
      if (m && expr !== base[i] && m[2] === baseToken(base[i]) && !shaded.includes(expr)) shaded.push(expr);
    });
    if (shaded.length) {
      reporters[state](STYLE_KEYS.fill, 'info', `${shaded.map((e) => `"${e}"`).join(' / ')} shades the normal fill in one fixed direction in every theme; built-in classes may pick lighten or darken per theme (UixButtonStyles.HoverDarkens: the primary hover darkens in the dark preset, lightens in others), so check this state under other presets`);
    }
  }
}

export function serializeStyleDocument(doc) {
  return JSON.stringify(doc, null, 2);
}

export function describeElement(el) {
  const cls = [...el.classList].filter((c) => !c.startsWith('pg-force-')).map((c) => `.${c}`).join('');
  return `${el.tagName.toLowerCase()}${el.id ? `#${el.id}` : ''}${cls}`;
}

/**
 * The registered C# style class when the element names it (data-uix-style="slot.tag": exports restyle that class directly),
 * else custom.{block}.{modifier} from BEM classes, e.g. uix-btn uix-btn--danger -> custom.btn.danger.
 */
export function defaultStyleName(el) {
  if (el.dataset?.uixStyle) return el.dataset.uixStyle;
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

/**
 * The element a click on target selects inside stage: walking up from target, the first node that names a registered
 * style class (data-uix-style, honoured on any node, including BEM element nodes such as .uix-select__menu or non-uix
 * markup such as .mm-greeting__close), else the first BEM block / modifier element (uix-*, no __ part). Audit CL-06:
 * the old walk skipped tagged __ nodes and exported their parent as custom.* or as the wrong class.
 * Pure (no document lookups) so the dev runner can check it: style-roundtrip.js pickCases().
 */
export function pickableIn(target, stage) {
  if (!(target instanceof Element) || !stage?.contains(target) || target === stage || target.closest('.pg-drawer, .pg-toolbar')) return null;
  for (let n = target; n && n !== stage; n = n.parentElement) {
    if (n.dataset?.uixStyle) return n;
    if ([...n.classList].some((c) => c.startsWith('uix-') && !c.includes('__'))) return n;
  }
  return target;
}

/** The element a click on target selects in the playground stage (pickableIn). */
function pickable(target) {
  return pickableIn(target, document.getElementById('stage'));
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
