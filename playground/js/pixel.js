// Mirror of BetterUIX.Controls.Rendering.UixPixel (docs/STYLE-GUIDE.md section 8, TODO-0220): the one pixel-snapping helper.
// Same functions in camelCase, same rules (R1 round half up, R2 snap edges, R3 line width, R5 stroke inset, R6/R7 positions,
// R9 unscaled centring, R13 stack pitch, section 9.1 scale sanitiser). Rects are { x, y, width, height } like UixRect.
//
// Flat constant block (keys = the C# names in camelCase; sync test compares it with UixPixel):
//   PIXEL <- UixPixel (MinLineWidth, FallbackScale, MinScale, RestEpsilon)
// Function ports (no JS engine in the tests; keep them line-for-line with the C#):
//   roundHalfUp, snap, line, strokeInset, position, center, centerUnscaled, safeScale, isAtRest, stack (+ stackStart, stackTotal)

/** Constants of UixPixel. */
export const PIXEL = {
  minLineWidth: 1,
  fallbackScale: 1,
  minScale: 0.01,
  restEpsilon: 0.0005,
};

/**
 * R1: halves go up (2.5 -> 3, -2.5 -> -2), computed exactly as r = floor(v); v - r >= 0.5 ? r + 1 : r (same form as the
 * C#), not floor(v + 0.5), whose addition rounds up just below a half (0.49999999999999994 + 0.5 === 1). + 0 turns -0 into 0.
 */
export function roundHalfUp(v) {
  const r = Math.floor(v);
  return v - r >= 0.5 ? r + 1 : r + 0;
}

/** R7: whether an animation scale is at rest (within restEpsilon of 1). */
export function isAtRest(animScale) {
  return Math.abs(animScale - 1) < PIXEL.restEpsilon;
}

/** R2: snaps the edges of a device-px rect (not its centre); with animScale, only at rest (R7). */
export function snap(r, animScale = 1) {
  if (!isAtRest(animScale)) return { x: r.x, y: r.y, width: r.width, height: r.height };
  const left = roundHalfUp(r.x);
  const top = roundHalfUp(r.y);
  return { x: left, y: top, width: roundHalfUp(r.x + r.width) - left, height: roundHalfUp(r.y + r.height) - top };
}

/** R3 (D2): max(1, roundHalfUp(unscaled * scale)); 0 (no line) when unscaled <= 0 or NaN; non-finite product -> 1. */
export function line(unscaled, scale) {
  if (!(unscaled > 0)) return 0;
  const px = roundHalfUp(unscaled * scale);
  return Number.isFinite(px) && px > PIXEL.minLineWidth ? px : PIXEL.minLineWidth;
}

/** R5: inset of a Cairo stroke path so the stroke lies inside a snapped edge: lw / 2 (0 for no line). */
export function strokeInset(lineWidth) {
  return lineWidth > 0 ? lineWidth * 0.5 : 0;
}

/** R6 + R7: roundHalfUp(v) at rest, v unchanged while animScale animates. */
export function position(v, animScale = 1) {
  return isAtRest(animScale) ? roundHalfUp(v) : v;
}

/** R6: top-left of something `size` px long centred on `center`: R(center - size / 2) at rest (R7). */
export function center(centerValue, size, animScale = 1) {
  return position(centerValue - size * 0.5, animScale);
}

/** R9: whole-unit offset centring `size` in `container` for fixed* bounds: floor((container - size) / 2). */
export function centerUnscaled(container, size) {
  return Math.floor((container - size) * 0.5);
}

/** Section 9.1 (D10): the GUI scale when finite and > minScale (0.01), else fallbackScale. */
export function safeScale(raw) {
  return Number.isFinite(raw) && raw > PIXEL.minScale ? raw : PIXEL.fallbackScale;
}

/** R13: stack of equal elements: origin, size and gap each rounded first, then placed by the accumulated whole-px pitch. */
export function stack(origin, unscaledSize, unscaledGap, scale) {
  const s = { origin: roundHalfUp(origin), size: roundHalfUp(unscaledSize * scale), gap: roundHalfUp(unscaledGap * scale) };
  s.pitch = s.size + s.gap;
  return s;
}

/** R13: start of element `index` of a stack from stack(): origin + index * pitch. */
export function stackStart(s, index) {
  return s.origin + index * (s.size + s.gap);
}

/** R13: extent of `count` stacked elements: count * size + (count - 1) * gap; 0 for none. */
export function stackTotal(s, count) {
  return count <= 0 ? 0 : count * s.size + (count - 1) * s.gap;
}
