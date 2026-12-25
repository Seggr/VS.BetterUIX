// Theme model: parse / normalise / serialise exactly like BetterUIX.Controls.Theme.UixThemeJson,
// and map every token (plus the C#-derived control colours) to CSS custom properties.

import * as C from './color.js';
import { resolveEasing } from './easing.js';
import { SLOT_GRID, SLOT_STYLE, slotStyles, slotTintStrengths } from './inventory.js';

// ---------------------------------------------------------------------------------------------
// Schema (declaration order == C# property order == System.Text.Json output order)
// ---------------------------------------------------------------------------------------------

export const COLOR_KEYS = [
  'background', 'surface', 'surface-raised', 'primary', 'on-primary', 'secondary', 'on-secondary',
  'danger', 'on-danger', 'success', 'warning', 'border', 'text', 'text-muted', 'focus-ring', 'overlay', 'shadow',
];
export const RADIUS_KEYS = ['sm', 'md', 'lg', 'full'];
export const SIZE_KEYS = ['xs', 'sm', 'base', 'lg', 'xl', '2xl'];
export const WEIGHTS = ['normal', 'medium', 'bold'];
export const SHADOW_KEYS = ['blur', 'offset-y', 'alpha'];

/** Built-in defaults, identical to UixDefaultTheme.Dark. theme.default.json is the canonical copy. */
export const BUILTIN_DEFAULT = Object.freeze({
  name: 'dark',
  'apply-to-gui-style': true,
  colors: {
    background: '#09090b', surface: '#18181bf2', 'surface-raised': '#27272a', primary: '#6366f1',
    'on-primary': '#ffffff', secondary: '#27272a', 'on-secondary': '#fafafa', danger: '#ef4444',
    'on-danger': '#ffffff', success: '#22c55e', warning: '#f59e0b', border: '#3f3f46', text: '#fafafa',
    'text-muted': '#a1a1aa', 'focus-ring': '#818cf8', overlay: '#00000099', shadow: '#000000',
  },
  spacing: { base: 4 },
  radii: { sm: 4, md: 6, lg: 10, full: 9999 },
  elevation: {
    levels: [
      { blur: 0, 'offset-y': 0, alpha: 0 },
      { blur: 3, 'offset-y': 1, alpha: 0.3 },
      { blur: 8, 'offset-y': 3, alpha: 0.35 },
      { blur: 16, 'offset-y': 8, alpha: 0.4 },
      { blur: 28, 'offset-y': 14, alpha: 0.45 },
    ],
  },
  typography: {
    'font-family': 'Alegreya Sans',
    'medium-font-family': 'Alegreya Sans Medium',
    'decorative-font-family': 'Lora',
    sizes: { xs: 13, sm: 15, base: 17, lg: 20, xl: 24, '2xl': 30 },
    'body-weight': 'normal',
    'heading-weight': 'bold',
    'button-weight': 'medium',
    'line-height': 1.35,
  },
  motion: {
    'fast-ms': 100,
    'normal-ms': 160,
    'slow-ms': 260,
    'easing-standard': 'ease-out',
    'easing-emphasized': 'cubic-bezier(0.2, 0, 0, 1)',
    enabled: true,
  },
});

export const MAX_ELEVATION = 4; // UixElevation.MaxLevel

export const clone = (o) => JSON.parse(JSON.stringify(o));

// ---------------------------------------------------------------------------------------------
// Parsing (UixThemeJson.Deserialize semantics)
// ---------------------------------------------------------------------------------------------

/** Removes // and /* *\/ comments and trailing commas outside strings (ReadCommentHandling.Skip + AllowTrailingCommas). */
export function stripJsonExtensions(text) {
  let out = '';
  let i = 0;
  const n = text.length;
  while (i < n) {
    const ch = text[i];
    if (ch === '"') {
      let j = i + 1;
      while (j < n && text[j] !== '"') j += text[j] === '\\' ? 2 : 1;
      out += text.slice(i, j + 1);
      i = j + 1;
    } else if (ch === '/' && text[i + 1] === '/') {
      while (i < n && text[i] !== '\n') i++;
    } else if (ch === '/' && text[i + 1] === '*') {
      const end = text.indexOf('*/', i + 2);
      i = end < 0 ? n : end + 2;
    } else {
      out += ch;
      i++;
    }
  }
  // Trailing commas: ",  }" / ", ]" (strings are already intact; a comma inside a string never precedes } directly
  // after whitespace-only in valid JSON keys/values, but guard by re-scanning outside strings).
  let res = '';
  let inStr = false;
  for (let k = 0; k < out.length; k++) {
    const c = out[k];
    if (inStr) {
      res += c;
      if (c === '\\') { res += out[++k] ?? ''; continue; }
      if (c === '"') inStr = false;
      continue;
    }
    if (c === '"') { inStr = true; res += c; continue; }
    if (c === ',') {
      let m = k + 1;
      while (m < out.length && /\s/.test(out[m])) m++;
      if (out[m] === '}' || out[m] === ']') continue;
    }
    res += c;
  }
  return res;
}

class ThemeError extends Error {}

/** Case-insensitive property lookup (PropertyNameCaseInsensitive = true). Returns [found, value]. */
function prop(obj, key) {
  const lower = key.toLowerCase();
  let found = false;
  let value;
  for (const k of Object.keys(obj)) {
    if (k.toLowerCase() === lower) { found = true; value = obj[k]; } // last one wins, like STJ
  }
  return [found, value];
}

const isObj = (v) => v !== null && typeof v === 'object' && !Array.isArray(v);

function readGroup(src, key, path) {
  const [found, v] = prop(src, key);
  if (!found || v === null) return null; // null group -> defaults (Normalize)
  if (!isObj(v)) throw new ThemeError(`${path}${key}: expected an object.`);
  return v;
}

function readNumber(src, key, fallback, path) {
  const [found, v] = prop(src, key);
  if (!found) return fallback;
  if (typeof v !== 'number' || !Number.isFinite(v)) throw new ThemeError(`${path}${key}: expected a number but found ${JSON.stringify(v)}.`);
  return f32(v);
}

function readBool(src, key, fallback, path) {
  const [found, v] = prop(src, key);
  if (!found) return fallback;
  if (typeof v !== 'boolean') throw new ThemeError(`${path}${key}: expected true/false but found ${JSON.stringify(v)}.`);
  return v;
}

/** Strings: null keeps the default only where Normalize does so (mode 'null' / 'blank'). */
function readString(src, key, fallback, path, mode) {
  const [found, v] = prop(src, key);
  if (!found) return fallback;
  if (v === null) return fallback;
  if (typeof v !== 'string') throw new ThemeError(`${path}${key}: expected a string but found ${JSON.stringify(v)}.`);
  if (mode === 'blank' && v.trim() === '') return fallback;
  return v;
}

function readColor(src, key, fallback, path) {
  const [found, v] = prop(src, key);
  if (!found) return fallback;
  if (typeof v !== 'string') throw new ThemeError(`${path}${key}: expected a hex colour string but found ${JSON.stringify(v)}.`);
  const c = C.tryParseHex(v);
  if (!c) throw new ThemeError(`${path}${key}: '${v}' is not a valid hex colour (#RGB, #RGBA, #RRGGBB or #RRGGBBAA).`);
  return C.toHex(c);
}

function readWeight(src, key, fallback, path) {
  const [found, v] = prop(src, key);
  if (!found) return fallback;
  if (typeof v === 'number' && Number.isInteger(v) && v >= 0 && v < WEIGHTS.length) return WEIGHTS[v];
  if (typeof v === 'string') {
    const k = v.trim().toLowerCase();
    if (WEIGHTS.includes(k)) return k;
  }
  throw new ThemeError(`${path}${key}: expected one of ${WEIGHTS.join(', ')} but found ${JSON.stringify(v)}.`);
}

/**
 * Parses theme JSON like UixThemeJson.Deserialize: missing keys keep defaults, null groups become
 * defaults, invalid values throw (the game then keeps the built-in theme and logs the error).
 */
export function parseTheme(text, defaults = BUILTIN_DEFAULT) {
  if (typeof text !== 'string' || text.trim() === '') return clone(defaults);
  let raw;
  try {
    raw = JSON.parse(stripJsonExtensions(text));
  } catch (e) {
    throw new ThemeError(`Malformed JSON: ${e.message}`);
  }
  if (raw === null) return clone(defaults);
  if (!isObj(raw)) throw new ThemeError('The theme must be a JSON object.');
  return normalizeObject(raw, defaults);
}

function normalizeObject(raw, d) {
  const t = clone(d);
  t.name = readString(raw, 'name', d.name, '', 'null');
  t['apply-to-gui-style'] = readBool(raw, 'apply-to-gui-style', d['apply-to-gui-style'], '');

  const colors = readGroup(raw, 'colors', '');
  if (colors) for (const k of COLOR_KEYS) t.colors[k] = readColor(colors, k, d.colors[k], 'colors.');

  const spacing = readGroup(raw, 'spacing', '');
  if (spacing) t.spacing.base = readNumber(spacing, 'base', d.spacing.base, 'spacing.');

  const radii = readGroup(raw, 'radii', '');
  if (radii) for (const k of RADIUS_KEYS) t.radii[k] = readNumber(radii, k, d.radii[k], 'radii.');

  const elevation = readGroup(raw, 'elevation', '');
  if (elevation) {
    const [found, levels] = prop(elevation, 'levels');
    if (found && levels !== null) {
      if (!Array.isArray(levels)) throw new ThemeError('elevation.levels: expected an array.');
      t.elevation.levels = levels
        .filter((l) => l !== null) // NormalizeLevels drops null entries
        .map((l, i) => {
          if (!isObj(l)) throw new ThemeError(`elevation.levels[${i}]: expected an object.`);
          const p = `elevation.levels[${i}].`;
          // A UixShadowToken built by the deserializer starts at (0, 0, 0), not at the default level.
          return { blur: readNumber(l, 'blur', 0, p), 'offset-y': readNumber(l, 'offset-y', 0, p), alpha: readNumber(l, 'alpha', 0, p) };
        });
    }
  }

  const ty = readGroup(raw, 'typography', '');
  if (ty) {
    const dt = d.typography;
    t.typography['font-family'] = readString(ty, 'font-family', dt['font-family'], 'typography.', 'blank');
    t.typography['medium-font-family'] = readString(ty, 'medium-font-family', dt['medium-font-family'], 'typography.', 'null');
    t.typography['decorative-font-family'] = readString(ty, 'decorative-font-family', dt['decorative-font-family'], 'typography.', 'blank');
    const sizes = readGroup(ty, 'sizes', 'typography.');
    if (sizes) for (const k of SIZE_KEYS) t.typography.sizes[k] = readNumber(sizes, k, dt.sizes[k], 'typography.sizes.');
    t.typography['body-weight'] = readWeight(ty, 'body-weight', dt['body-weight'], 'typography.');
    t.typography['heading-weight'] = readWeight(ty, 'heading-weight', dt['heading-weight'], 'typography.');
    t.typography['button-weight'] = readWeight(ty, 'button-weight', dt['button-weight'], 'typography.');
    t.typography['line-height'] = readNumber(ty, 'line-height', dt['line-height'], 'typography.');
  }

  const mo = readGroup(raw, 'motion', '');
  if (mo) {
    const dm = d.motion;
    t.motion['fast-ms'] = readNumber(mo, 'fast-ms', dm['fast-ms'], 'motion.');
    t.motion['normal-ms'] = readNumber(mo, 'normal-ms', dm['normal-ms'], 'motion.');
    t.motion['slow-ms'] = readNumber(mo, 'slow-ms', dm['slow-ms'], 'motion.');
    t.motion['easing-standard'] = readString(mo, 'easing-standard', dm['easing-standard'], 'motion.', 'blank');
    t.motion['easing-emphasized'] = readString(mo, 'easing-emphasized', dm['easing-emphasized'], 'motion.', 'blank');
    t.motion.enabled = readBool(mo, 'enabled', dm.enabled, 'motion.');
  }
  return t;
}

// ---------------------------------------------------------------------------------------------
// Serialising (UixThemeJson.Serialize: System.Text.Json, WriteIndented, kebab-case, CRLF on Windows)
// ---------------------------------------------------------------------------------------------

/** Shortest round-trip text of a float32, like .NET's float formatting in System.Text.Json. */
export function formatFloat(v) {
  const f = Math.fround(v);
  if (Object.is(f, -0)) return '-0';
  for (let p = 1; p <= 9; p++) {
    const s = f.toPrecision(p);
    if (Math.fround(Number(s)) === f) {
      return String(Number(s)).replace('e', 'E');
    }
  }
  return String(f);
}

/**
 * Canonical number text of style colour expressions (UixNumberText.Format): the float32's shortest round-trip digits
 * as a plain decimal, never exponent form, no trailing zeros, -0 as "0" (0.00001, 0.08, 1, -0.5).
 */
export function formatPlainFloat(v) {
  const f = Math.fround(v);
  if (!Number.isFinite(f)) throw new RangeError(`Only finite numbers have a canonical text: ${v}`);
  if (f === 0) return '0';
  let s = String(f);
  for (let p = 1; p <= 9; p++) {
    const t = f.toPrecision(p);
    if (Math.fround(Number(t)) === f) { s = t; break; }
  }
  const m = /^(-?)(\d+)(?:\.(\d*))?(?:e([-+]?\d+))?$/i.exec(s);
  const digits = m[2] + (m[3] ?? '');
  const point = m[2].length + Number(m[4] ?? 0);
  let out = point <= 0 ? `0.${'0'.repeat(-point)}${digits}`
    : point >= digits.length ? digits + '0'.repeat(point - digits.length)
      : `${digits.slice(0, point)}.${digits.slice(point)}`;
  if (out.includes('.')) out = out.replace(/0+$/, '').replace(/\.$/, '');
  out = out.replace(/^0+(?=\d)/, '');
  return m[1] + out;
}

/** Rounds to the nearest float32 and back to its shortest decimal (what the C# float property holds). */
export const f32 = (v) => Number(formatFloat(v));

/** JavaScriptEncoder.Default escaping: non-ASCII, control and HTML-sensitive characters become \uXXXX. */
function jsonString(s) {
  let out = '"';
  for (const ch of s) {
    const code = ch.codePointAt(0);
    if (ch === '\\') out += '\\\\';
    else if (ch === '\n') out += '\\n';
    else if (ch === '\r') out += '\\r';
    else if (ch === '\t') out += '\\t';
    else if (ch === '\b') out += '\\b';
    else if (ch === '\f') out += '\\f';
    else if (code < 0x20 || code > 0x7e || '"&\'+<>`'.includes(ch)) {
      // Astral characters are written as a UTF-16 surrogate pair.
      for (let i = 0; i < ch.length; i++) out += '\\u' + ch.charCodeAt(i).toString(16).toUpperCase().padStart(4, '0');
    } else out += ch;
  }
  return out + '"';
}

function writeValue(v, indent, nl) {
  const pad = '  '.repeat(indent);
  const pad1 = '  '.repeat(indent + 1);
  if (typeof v === 'number') return formatFloat(v);
  if (typeof v === 'boolean') return v ? 'true' : 'false';
  if (typeof v === 'string') return jsonString(v);
  if (v === null) return 'null';
  if (Array.isArray(v)) {
    if (v.length === 0) return '[]';
    return `[${nl}${v.map((x) => pad1 + writeValue(x, indent + 1, nl)).join(`,${nl}`)}${nl}${pad}]`;
  }
  const keys = Object.keys(v);
  if (keys.length === 0) return '{}';
  return `{${nl}${keys.map((k) => `${pad1}${jsonString(k)}: ${writeValue(v[k], indent + 1, nl)}`).join(`,${nl}`)}${nl}${pad}}`;
}

/** Rebuilds the object in canonical C# property order so the output matches Serialize() byte-for-byte. */
export function canonical(t) {
  const ty = t.typography;
  return {
    name: t.name,
    'apply-to-gui-style': t['apply-to-gui-style'],
    colors: Object.fromEntries(COLOR_KEYS.map((k) => [k, C.normalizeHex(t.colors[k])])),
    spacing: { base: t.spacing.base },
    radii: Object.fromEntries(RADIUS_KEYS.map((k) => [k, t.radii[k]])),
    elevation: { levels: t.elevation.levels.map((l) => ({ blur: l.blur, 'offset-y': l['offset-y'], alpha: l.alpha })) },
    typography: {
      'font-family': ty['font-family'],
      'medium-font-family': ty['medium-font-family'],
      'decorative-font-family': ty['decorative-font-family'],
      sizes: Object.fromEntries(SIZE_KEYS.map((k) => [k, ty.sizes[k]])),
      'body-weight': ty['body-weight'],
      'heading-weight': ty['heading-weight'],
      'button-weight': ty['button-weight'],
      'line-height': ty['line-height'],
    },
    motion: {
      'fast-ms': t.motion['fast-ms'],
      'normal-ms': t.motion['normal-ms'],
      'slow-ms': t.motion['slow-ms'],
      'easing-standard': t.motion['easing-standard'],
      'easing-emphasized': t.motion['easing-emphasized'],
      enabled: t.motion.enabled,
    },
  };
}

/** UixThemeJson.Serialize output. newline defaults to CRLF (Environment.NewLine on Windows); no trailing newline. */
export function serializeTheme(t, newline = '\r\n') {
  return writeValue(canonical(t), 0, newline);
}

// ---------------------------------------------------------------------------------------------
// Token helpers mirroring the C# records
// ---------------------------------------------------------------------------------------------

/** UixElevation.Sample: fractional levels interpolate, clamped to the defined range. */
export function sampleElevation(theme, level) {
  const levels = theme.elevation.levels;
  if (levels.length === 0) return { blur: 0, 'offset-y': 0, alpha: 0 };
  const clamped = Math.min(Math.max(level, 0), levels.length - 1);
  const lo = Math.floor(clamped);
  const hi = Math.min(lo + 1, levels.length - 1);
  const f = clamped - lo;
  const a = levels[lo];
  const b = levels[hi];
  const L = (x, y) => x + (y - x) * f;
  return { blur: L(a.blur, b.blur), 'offset-y': L(a['offset-y'], b['offset-y']), alpha: L(a.alpha, b.alpha) };
}

/**
 * Shadow token -> CSS box-shadow. The shader's shadow is 50% at the (offset) shape edge and fades over
 * [-blur, +blur] with smoothstep; a CSS blur radius B is a Gaussian (sigma = B/2) that also spans
 * [-B, +B] with 50% at the edge, so blur maps 1:1. Spread is always 0, x offset always 0.
 */
export function shadowCss(theme, level) {
  const s = sampleElevation(theme, level);
  const base = C.parseHex(theme.colors.shadow);
  const color = C.withAlpha(base, base.a * s.alpha);
  return `0 ${+s['offset-y'].toFixed(3)}px ${+Math.max(s.blur, 0).toFixed(3)}px 0 ${C.toCss(color)}`;
}

export function fontFace(theme, weight) {
  const ty = theme.typography;
  // UixTypography.ResolveFace: medium is selected by family (Cairo only knows normal/bold).
  if (weight === 'medium') {
    const fam = ty['medium-font-family'] && ty['medium-font-family'].trim() ? ty['medium-font-family'] : ty['font-family'];
    return { family: fam, css: 500 };
  }
  return { family: ty['font-family'], css: weight === 'bold' ? 700 : 400 };
}

const cssFamily = (name) => `"${name.replace(/["\\]/g, '\\$&')}"`;
const fontStack = (name, base) => [cssFamily(name), cssFamily(base), '"Alegreya Sans"', 'system-ui', 'sans-serif'].join(', ');

export const SPACE_STEPS = [0, 0.5, 1, 1.5, 2, 2.5, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 16, 20, 24];
export const spaceName = (n) => String(n).replace('.', '-');

// ---------------------------------------------------------------------------------------------
// C#-derived control styles (UixButtonStyles / UixCardStyles), resolved to exact colours
// ---------------------------------------------------------------------------------------------

/**
 * Hover direction for a filled control (UixButtonStyles.HoverDarkens): darken the fill when the text is lighter
 * than it (lightening would cut the text contrast, e.g. light text on red danger), otherwise lighten.
 */
export const hoverDarkens = (fill, text) => C.relativeLuminance(text) > C.relativeLuminance(fill);

// SYNC: flat mirrors of C# constants (C# is the source of truth; sync rows in BetterUIX.Tests).
// UixItemStates (audit ST-01): pressed = the hover wash darkened pressDarken (alpha kept), pressOffsetY down, elevation 0.
export const ITEM_STATES = {
  pressDarken: 0.2,
  pressOffsetY: 1,
};

// Rows of popup lists, menus and drop-downs (they lie on surface-raised): hover = surface-raised mixed itemHoverLighten to white
// (UixSelectionStyles); a selected drop-down row = primary at optionSelectedTint, under the pointer = the hover fill mixed
// optionSelectedHoverTint to primary (UixVanillaControlStyles). Rows on a see-through panel (map layer sidebar, UixMapSidebarStyles)
// hover with a white wash at itemHoverLighten alpha instead: the same colour on an opaque panel. CSS: --uix-row-*.
export const LIST_ROW = {
  itemHoverLighten: 0.15,
  optionSelectedTint: 0.16,
  optionSelectedHoverTint: 0.3,
};

// UixFormStyles disabled opacities (STYLE-GUIDE 4.4, audit CO-04): element, non-text part, muted text.
export const FORM_DISABLED = {
  disabledOpacity: 0.5,
  disabledPartOpacity: 0.4,
  disabledMutedOpacity: 0.6,
};

export function buttonStyles(theme) {
  const c = Object.fromEntries(COLOR_KEYS.map((k) => [k, C.parseHex(theme.colors[k])]));
  const CLEAR = { r: 0, g: 0, b: 0, a: 0 };
  const T = C.toHex;
  const out = {};

  const filled = (fill, text) => {
    // UixVisual's BorderColor defaults to transparent black (BorderWidth 0) for filled buttons.
    const n = { from: C.lighten(fill, 0.08), to: C.darken(fill, 0.06), border: CLEAR, text, elev: 1, y: 0, opacity: 1 };
    return {
      n,
      // Hover shifts away from the text colour; the darkening gradient mirrors the lightening one (lighter top kept).
      h: hoverDarkens(fill, text)
        ? { ...n, from: C.darken(fill, 0.02), to: C.darken(fill, 0.16), elev: 2 }
        : { ...n, from: C.lighten(fill, 0.16), to: C.lighten(fill, 0.02), elev: 2 },
      a: { ...n, from: C.darken(fill, 0.12), to: C.darken(fill, 0.04), elev: 0, y: 1 },
      // UixButtonStyles.NeutralDisabled (STYLE-GUIDE 4.4, D7, audit CO-04): surface-raised + text-muted, elevation 0, no fade.
      d: { ...n, from: c['surface-raised'], to: c['surface-raised'], text: c['text-muted'], elev: 0, opacity: 1 },
    };
  };
  out.primary = filled(c.primary, c['on-primary']);
  out.danger = filled(c.danger, c['on-danger']);

  {
    const border = C.multiplyAlpha(c.border, 0.6);
    const n = { from: c.secondary, to: c.secondary, border, text: c['on-secondary'], elev: 1, y: 0, opacity: 1 };
    const hv = C.lighten(c.secondary, 0.08);
    const ac = C.darken(c.secondary, 0.15);
    out.secondary = {
      n,
      h: { ...n, from: hv, to: hv, elev: 1 },
      a: { ...n, from: ac, to: ac, elev: 0, y: 1 },
      d: { ...n, elev: 0, opacity: 0.5 },
    };
  }
  {
    const clear = C.withAlpha(c.background, 0);
    const n = { from: clear, to: clear, border: c.border, text: c.text, elev: 0, y: 0, opacity: 1 };
    const ac = C.darken(c['surface-raised'], 0.2);
    out.outline = {
      n,
      h: { ...n, from: c['surface-raised'], to: c['surface-raised'], border: C.lighten(c.border, 0.1) },
      a: { ...n, from: ac, to: ac, y: 1 },
      d: { ...n, opacity: 0.5 },
    };
  }
  {
    const clear = C.withAlpha(c['surface-raised'], 0);
    const n = { from: clear, to: clear, border: CLEAR, text: c.text, elev: 0, y: 0, opacity: 1 };
    const ac = C.darken(c['surface-raised'], 0.2);
    out.ghost = {
      n,
      h: { ...n, from: c['surface-raised'], to: c['surface-raised'] },
      a: { ...n, from: ac, to: ac, y: 1 },
      d: { ...n, text: c['text-muted'], opacity: FORM_DISABLED.disabledMutedOpacity }, // CO-04
    };
  }
  // hex-ify
  for (const v of Object.values(out)) {
    for (const s of Object.values(v)) {
      s.from = T(s.from); s.to = T(s.to); s.border = T(s.border); s.text = T(s.text);
    }
  }
  return out;
}

/** Fills of a list row on the raised surface (LIST_ROW; colours of color.js). */
export function rowFills(theme) {
  const primary = C.parseHex(theme.colors.primary);
  const hover = C.lighten(C.parseHex(theme.colors['surface-raised']), LIST_ROW.itemHoverLighten);
  return {
    hover,
    pressed: C.darken(hover, ITEM_STATES.pressDarken),
    selected: C.multiplyAlpha(primary, LIST_ROW.optionSelectedTint),
    selectedHover: C.mix(hover, primary, LIST_ROW.optionSelectedHoverTint),
    wash: C.withAlpha(C.WHITE, LIST_ROW.itemHoverLighten),
  };
}

export function cardStyles(theme) {
  const c = Object.fromEntries(COLOR_KEYS.map((k) => [k, C.parseHex(theme.colors[k])]));
  const mk = (raised) => {
    const fill = raised ? c['surface-raised'] : c.surface;
    return {
      from: C.toHex(C.lighten(fill, 0.02)),
      to: C.toHex(fill),
      border: C.toHex(raised ? c.border : C.multiplyAlpha(c.border, 0.7)),
    };
  };
  return { card: mk(false), raised: mk(true), hoverBorder: C.toHex(C.lighten(c.border, 0.12)) };
}

// ---------------------------------------------------------------------------------------------
// Token -> CSS custom properties
// ---------------------------------------------------------------------------------------------

export function themeToCssVars(theme) {
  const v = {};
  for (const k of COLOR_KEYS) v[`--uix-color-${k}`] = C.normalizeHex(theme.colors[k]);

  const base = theme.spacing.base;
  v['--uix-space-base'] = `${base}px`;
  for (const n of SPACE_STEPS) v[`--uix-space-${spaceName(n)}`] = `${+(n * base).toFixed(3)}px`;

  v['--uix-radius-none'] = '0px';
  for (const k of RADIUS_KEYS) v[`--uix-radius-${k}`] = `${theme.radii[k]}px`;

  for (let i = 0; i <= MAX_ELEVATION; i++) v[`--uix-elevation-${i}`] = shadowCss(theme, i);

  const ty = theme.typography;
  v['--uix-font-family'] = fontStack(ty['font-family'], ty['font-family']);
  v['--uix-font-family-medium'] = fontStack(fontFace(theme, 'medium').family, ty['font-family']);
  v['--uix-font-decorative'] = `${cssFamily(ty['decorative-font-family'])}, Lora, Georgia, "Times New Roman", serif`;
  for (const k of SIZE_KEYS) v[`--uix-text-${k}`] = `${ty.sizes[k]}px`;
  v['--uix-line-height'] = String(ty['line-height']);
  for (const role of ['body', 'heading', 'button']) {
    const face = fontFace(theme, ty[`${role}-weight`]);
    v[`--uix-font-${role}`] = fontStack(face.family, ty['font-family']);
    v[`--uix-weight-${role}`] = String(face.css);
  }

  const m = theme.motion;
  // UixMotion.Seconds: 0 when disabled; negatives clamp to 0.
  const ms = (x) => `${m.enabled ? Math.max(0, x) : 0}ms`;
  v['--uix-motion-fast'] = ms(m['fast-ms']);
  v['--uix-motion-normal'] = ms(m['normal-ms']);
  v['--uix-motion-slow'] = ms(m['slow-ms']);
  v['--uix-ease-standard'] = resolveEasing(m['easing-standard']).css;
  v['--uix-ease-emphasized'] = resolveEasing(m['easing-emphasized']).css;

  // Derived control styles (exact C# colour maths).
  const btn = buttonStyles(theme);
  for (const [variant, states] of Object.entries(btn)) {
    for (const [st, s] of Object.entries(states)) {
      const p = `--uix-btn-${variant}-${st}`;
      v[`${p}-from`] = s.from;
      v[`${p}-to`] = s.to;
      v[`${p}-border`] = s.border;
      v[`${p}-text`] = s.text;
      v[`${p}-shadow`] = shadowCss(theme, s.elev);
      v[`${p}-y`] = `${s.y}px`;
      v[`${p}-opacity`] = String(s.opacity);
    }
  }
  const card = cardStyles(theme);
  v['--uix-card-from'] = card.card.from;
  v['--uix-card-to'] = card.card.to;
  v['--uix-card-border'] = card.card.border;
  v['--uix-card-raised-from'] = card.raised.from;
  v['--uix-card-raised-to'] = card.raised.to;
  v['--uix-card-raised-border'] = card.raised.border;
  v['--uix-card-hover-border'] = card.hoverBorder;

  // Popup / menu / drop-down rows (menu.item, dropdown.option, dropdown.option.selected).
  const row = rowFills(theme);
  v['--uix-row-hover'] = C.toHex(row.hover);
  v['--uix-row-pressed'] = C.toHex(row.pressed);
  v['--uix-row-selected'] = C.toHex(row.selected);
  v['--uix-row-selected-hover'] = C.toHex(row.selectedHover);
  v['--uix-row-wash'] = C.toHex(row.wash);

  // Inventory slot frames (UixSlotStyles.Resolve) and slot geometry (UixSlotGridLayout); see js/inventory.js.
  v['--uix-slot-size'] = `${SLOT_GRID.slotSize}px`;
  v['--uix-slot-padding'] = `${SLOT_GRID.slotPadding}px`;
  v['--uix-slot-item'] = `${SLOT_GRID.itemSize}px`;
  for (const [state, s] of Object.entries(slotStyles(theme))) {
    v[`--uix-slot-${state}-from`] = s.from;
    v[`--uix-slot-${state}-to`] = s.to;
    v[`--uix-slot-${state}-border`] = s.border;
    v[`--uix-slot-${state}-bw`] = `${s.width}px`;
  }
  // Bag-colour tint layer (style class slot.tinted, UixSlotStyles.Tinted): strengths as color-mix percentages.
  const pct = (x) => `${Math.round(x * 10000) / 100}%`;
  for (const [state, k] of Object.entries(slotTintStrengths())) {
    v[`--uix-slot-tint-${state}-fill`] = pct(k.fill);
    v[`--uix-slot-tint-${state}-border`] = pct(k.border);
  }
  v['--uix-slot-tint-bw'] = `${SLOT_STYLE.tintBorderWidth}px`;
  return v;
}

/**
 * Per-variant state variables for .uix-btn (the "computed style" UixButtonStyles.For produces).
 * controls.css reads --_n-* / --_h-* / --_a-* / --_d-* (normal / hover / active / disabled).
 */
export function derivedStyleSheet() {
  const props = ['from', 'to', 'border', 'text', 'shadow', 'y', 'opacity'];
  let css = '';
  for (const variant of ['primary', 'secondary', 'outline', 'ghost', 'danger']) {
    css += `.uix-btn--${variant}{`;
    for (const st of ['n', 'h', 'a', 'd']) {
      for (const p of props) css += `--_${st}-${p}:var(--uix-btn-${variant}-${st}-${p});`;
    }
    css += '}\n';
  }
  return css;
}

export function applyTheme(theme, el = document.documentElement) {
  const vars = themeToCssVars(theme);
  for (const [k, val] of Object.entries(vars)) el.style.setProperty(k, val);
  let sheet = document.getElementById('uix-derived');
  if (!sheet) {
    sheet = document.createElement('style');
    sheet.id = 'uix-derived';
    document.head.appendChild(sheet);
  }
  sheet.textContent = derivedStyleSheet();
  return vars;
}

export { ThemeError };
