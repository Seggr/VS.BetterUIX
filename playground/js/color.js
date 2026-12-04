// Mirror of BetterUIX.Controls.Theme.UixColor: straight-alpha sRGB, channels 0..1.
// Every function here matches the C# maths so derived colours (Lighten/Darken/WithAlpha) are identical:
// channel arithmetic is done in float32 (Math.fround after each operation) and bytes are rounded
// half-to-even, like (byte)Math.Round(float * 255f) in UixColor.ToHex.

const f = Math.fround;
const clamp01 = (v) => (v < 0 ? 0 : v > 1 ? 1 : v);

/** Math.Round default (MidpointRounding.ToEven). */
function roundHalfEven(x) {
  const r = Math.round(x);
  return Math.abs(x % 1) === 0.5 ? 2 * Math.round(x / 2) : r;
}

/** Parses #RGB, #RGBA, #RRGGBB or #RRGGBBAA (leading # optional). Returns null when invalid. */
export function tryParseHex(hex) {
  if (typeof hex !== 'string') return null;
  let s = hex.trim();
  if (s.startsWith('#')) s = s.slice(1);
  if (s.length === 3 || s.length === 4) s = [...s].map((c) => c + c).join('');
  else if (s.length !== 6 && s.length !== 8) return null;
  if (!/^[0-9a-fA-F]+$/.test(s)) return null;
  const byte = (i) => f(parseInt(s.slice(i, i + 2), 16) / 255);
  return {
    r: byte(0),
    g: byte(2),
    b: byte(4),
    a: s.length === 8 ? byte(6) : 1,
  };
}

export function parseHex(hex) {
  const c = tryParseHex(hex);
  if (!c) throw new Error(`'${hex}' is not a valid hex colour (#RGB, #RGBA, #RRGGBB or #RRGGBBAA).`);
  return c;
}

const toByte = (v) => roundHalfEven(f(f(clamp01(v)) * 255));
const hex2 = (n) => n.toString(16).padStart(2, '0');

/** UixColor.ToHex(): lowercase #rrggbb when opaque, otherwise #rrggbbaa. */
export function toHex(c) {
  const rgb = `#${hex2(toByte(c.r))}${hex2(toByte(c.g))}${hex2(toByte(c.b))}`;
  const a = toByte(c.a);
  return a === 255 ? rgb : rgb + hex2(a);
}

/** Opaque #rrggbb (for <input type=color>). */
export function toHex6(c) {
  return `#${hex2(toByte(c.r))}${hex2(toByte(c.g))}${hex2(toByte(c.b))}`;
}

/** Normalises any accepted hex spelling to the C# ToHex() form. */
export function normalizeHex(hex) {
  return toHex(parseHex(hex));
}

/** CSS rgb()/rgba() string for a colour. */
export function toCss(c) {
  const a = Math.round(clamp01(c.a) * 1000) / 1000;
  return a >= 1
    ? `rgb(${toByte(c.r)} ${toByte(c.g)} ${toByte(c.b)})`
    : `rgb(${toByte(c.r)} ${toByte(c.g)} ${toByte(c.b)} / ${a})`;
}

export const withAlpha = (c, a) => ({ ...c, a: clamp01(f(a)) });
export const multiplyAlpha = (c, factor) => ({ ...c, a: clamp01(f(c.a * f(factor))) });

export function lerp(a, b, t) {
  t = clamp01(f(t));
  const L = (x, y) => f(x + f(f(y - x) * t));
  return { r: L(a.r, b.r), g: L(a.g, b.g), b: L(a.b, b.b), a: L(a.a, b.a) };
}

/** Mixes RGB towards other, keeping this alpha (UixColor.Mix). */
export const mix = (c, other, amount) => ({ ...lerp(c, other, amount), a: c.a });
export const WHITE = { r: 1, g: 1, b: 1, a: 1 };
export const BLACK = { r: 0, g: 0, b: 0, a: 1 };
export const lighten = (c, amount) => mix(c, WHITE, amount);
export const darken = (c, amount) => mix(c, BLACK, amount);

/** WCAG relative luminance (alpha ignored), same 0.03928 threshold as the C# code. */
export function relativeLuminance(c) {
  const lin = (v) => (v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4));
  return 0.2126 * lin(c.r) + 0.7152 * lin(c.g) + 0.0722 * lin(c.b);
}

export function contrastRatio(a, b) {
  const la = relativeLuminance(a);
  const lb = relativeLuminance(b);
  return (Math.max(la, lb) + 0.05) / (Math.min(la, lb) + 0.05);
}

/** Source-over composite of a straight-alpha colour onto an opaque backdrop (for contrast of translucent tokens). */
export function flatten(c, backdrop) {
  return {
    r: c.r * c.a + backdrop.r * (1 - c.a),
    g: c.g * c.a + backdrop.g * (1 - c.a),
    b: c.b * c.a + backdrop.b * (1 - c.a),
    a: 1,
  };
}

// --- HSV helpers for the colour picker -------------------------------------------------------

export function rgbToHsv({ r, g, b }) {
  const max = Math.max(r, g, b);
  const min = Math.min(r, g, b);
  const d = max - min;
  let h = 0;
  if (d > 0) {
    if (max === r) h = ((g - b) / d) % 6;
    else if (max === g) h = (b - r) / d + 2;
    else h = (r - g) / d + 4;
    h *= 60;
    if (h < 0) h += 360;
  }
  return { h, s: max === 0 ? 0 : d / max, v: max };
}

export function hsvToRgb(h, s, v) {
  const f = (n) => {
    const k = (n + h / 60) % 6;
    return v - v * s * Math.max(0, Math.min(k, 4 - k, 1));
  };
  return { r: f(5), g: f(3), b: f(1) };
}
