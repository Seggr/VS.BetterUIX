// Mirror of BetterUIX.Controls.Rendering.UixEasing: same names, same curves, same fallback (ease-out).
// resolveEasing(name) returns { fn, css, valid } where css is an exact CSS <easing-function>:
//   * CSS keywords map to themselves (UixEasing uses the CSS-spec control points),
//   * the polynomial in/out curves are exactly representable as cubic-beziers,
//   * piecewise / overshooting curves use CSS linear() sampled from the C# formula.

const clamp01 = (t) => (t < 0 ? 0 : t > 1 ? 1 : t);

/** Same Newton-Raphson + bisection solver as UixEasing.CubicBezier (WebKit UnitBezier). */
export function cubicBezier(x1, y1, x2, y2) {
  const cx = 3 * x1;
  const bx = 3 * (x2 - x1) - cx;
  const ax = 1 - cx - bx;
  const cy = 3 * y1;
  const by = 3 * (y2 - y1) - cy;
  const ay = 1 - cy - by;
  const sampleX = (s) => ((ax * s + bx) * s + cx) * s;
  const sampleY = (s) => ((ay * s + by) * s + cy) * s;
  const sampleDx = (s) => (3 * ax * s + 2 * bx) * s + cx;

  function solveX(x) {
    const eps = 1e-7;
    let s = x;
    for (let i = 0; i < 8; i++) {
      const err = sampleX(s) - x;
      if (Math.abs(err) < eps) return s;
      const d = sampleDx(s);
      if (Math.abs(d) < 1e-6) break;
      s -= err / d;
    }
    let lo = 0;
    let hi = 1;
    s = x;
    for (let i = 0; i < 64 && lo < hi; i++) {
      const sx = sampleX(s);
      if (Math.abs(sx - x) < eps) return s;
      if (x > sx) lo = s;
      else hi = s;
      s = (lo + hi) * 0.5;
    }
    return s;
  }

  return (t) => (t <= 0 ? 0 : t >= 1 ? 1 : sampleY(solveX(t)));
}

const easeInOutQuad = (t) => {
  t = clamp01(t);
  return t < 0.5 ? 2 * t * t : 1 - Math.pow(-2 * t + 2, 2) / 2;
};
const easeInOutCubic = (t) => {
  t = clamp01(t);
  return t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2;
};
const easeOutBack = (t) => {
  t = clamp01(t);
  const c1 = 1.70158;
  const c3 = c1 + 1;
  return 1 + c3 * Math.pow(t - 1, 3) + c1 * Math.pow(t - 1, 2);
};

/** CSS linear() approximation of an arbitrary curve, sampled finely enough to be visually exact. */
function linearCss(fn, samples = 40) {
  const pts = [];
  for (let i = 0; i <= samples; i++) pts.push(+fn(i / samples).toFixed(4));
  return `linear(${pts.join(', ')})`;
}

const B = (x1, y1, x2, y2) => ({ fn: cubicBezier(x1, y1, x2, y2), css: `cubic-bezier(${x1}, ${y1}, ${x2}, ${y2})` });
const third = 1 / 3;
const twoThirds = 2 / 3;
const fmt = (v) => +v.toFixed(6);

/** The named curves of UixEasing.TryResolve, in the same order. */
export const NAMED_EASINGS = {
  linear: { fn: clamp01, css: 'linear' },
  ease: { fn: cubicBezier(0.25, 0.1, 0.25, 1), css: 'ease' },
  'ease-in': { fn: cubicBezier(0.42, 0, 1, 1), css: 'ease-in' },
  'ease-out': { fn: cubicBezier(0, 0, 0.58, 1), css: 'ease-out' },
  'ease-in-out': { fn: cubicBezier(0.42, 0, 0.58, 1), css: 'ease-in-out' },
  // x(s) = s for P1.x = 1/3, P2.x = 2/3, so these Beziers reproduce t^2 / t^3 exactly.
  'ease-in-quad': { fn: (t) => clamp01(t) ** 2, css: B(fmt(third), 0, fmt(twoThirds), fmt(third)).css },
  'ease-out-quad': { fn: (t) => 1 - (1 - clamp01(t)) ** 2, css: B(fmt(third), fmt(twoThirds), fmt(twoThirds), 1).css },
  'ease-in-out-quad': { fn: easeInOutQuad, css: linearCss(easeInOutQuad) },
  'ease-in-cubic': { fn: (t) => clamp01(t) ** 3, css: B(fmt(third), 0, fmt(twoThirds), 0).css },
  'ease-out-cubic': { fn: (t) => 1 - (1 - clamp01(t)) ** 3, css: B(fmt(third), 1, fmt(twoThirds), 1).css },
  'ease-in-out-cubic': { fn: easeInOutCubic, css: linearCss(easeInOutCubic) },
  'ease-out-back': { fn: easeOutBack, css: linearCss(easeOutBack) },
};

const FALLBACK = 'ease-out';

/**
 * UixEasing.TryResolve semantics: trimmed + lower-cased; "cubic-bezier(" prefix and ")" suffix;
 * exactly 4 finite numbers; x1 and x2 within [0, 1]. Anything else is invalid and falls back to ease-out.
 */
export function resolveEasing(name) {
  if (typeof name !== 'string' || name.trim() === '') return { ...NAMED_EASINGS[FALLBACK], valid: false };
  const key = name.trim().toLowerCase();
  if (key.startsWith('cubic-bezier(') && key.endsWith(')')) {
    const parts = key.slice('cubic-bezier('.length, -1).split(',');
    if (parts.length === 4) {
      const v = parts.map((p) => (/^[+-]?(\d+\.?\d*|\.\d+)(e[+-]?\d+)?$/i.test(p.trim()) ? Number(p.trim()) : NaN));
      if (v.every(Number.isFinite) && v[0] >= 0 && v[0] <= 1 && v[2] >= 0 && v[2] <= 1) {
        return { fn: cubicBezier(...v), css: `cubic-bezier(${v.join(', ')})`, valid: true };
      }
    }
    return { ...NAMED_EASINGS[FALLBACK], valid: false };
  }
  const named = NAMED_EASINGS[key];
  return named ? { ...named, valid: true } : { ...NAMED_EASINGS[FALLBACK], valid: false };
}
