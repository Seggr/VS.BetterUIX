// Minimal stroke icon set (24x24 viewBox, currentColor). Drawn for the playground; swap freely.
//
// Flat constant block (sync test compares it with BetterUIX.Controls.Core.UixIconScale):
//   ICON_SCALE <- UixIconScale (Xs, Sm, Md, Lg, Xl, Xxl, ViewBox)
// Function ports (keep them line-for-line with the C#): snapIconSize (Snap), iconStrokePx (StrokePx), iconViewBoxStroke (ViewBoxStroke).

import { line } from './pixel.js';

/** STYLE-GUIDE section 10.3 icon size scale (App. A D19, TY-09). */
export const ICON_SCALE = {
  xs: 12,
  sm: 14,
  md: 16,
  lg: 18,
  xl: 20,
  xxl: 24,
  viewBox: 24,
};

const ICON_STEPS = [ICON_SCALE.xs, ICON_SCALE.sm, ICON_SCALE.md, ICON_SCALE.lg, ICON_SCALE.xl, ICON_SCALE.xxl];

/** UixIconScale.Snap: the nearest scale step, halfway goes up (19 -> 20); NaN / <= 0 -> md. */
export function snapIconSize(size) {
  if (!Number.isFinite(size) || size <= 0) return ICON_SCALE.md;
  let best = ICON_STEPS[0];
  for (const step of ICON_STEPS) if (Math.abs(step - size) <= Math.abs(best - size)) best = step;
  return best;
}

/** UixIconScale.StrokePx: R3 device-px stroke of a view-box stroke on an icon devicePx wide: line(stroke, devicePx / 24). */
export function iconStrokePx(viewBoxStroke, devicePx) {
  return Number.isFinite(devicePx) && devicePx > 0 ? line(viewBoxStroke, devicePx / ICON_SCALE.viewBox) : 0;
}

/** UixIconScale.ViewBoxStroke: the view-box stroke that draws iconStrokePx device px (the stroke itself for an unusable size). */
export function iconViewBoxStroke(viewBoxStroke, devicePx) {
  const px = iconStrokePx(viewBoxStroke, devicePx);
  return px > 0 ? px * ICON_SCALE.viewBox / devicePx : viewBoxStroke;
}

const P = {
  check: '<path d="M5 12.5l4.5 4.5L19 7.5"/>',
  minus: '<path d="M5 12h14"/>',
  plus: '<path d="M12 5v14M5 12h14"/>',
  x: '<path d="M6 6l12 12M18 6L6 18"/>',
  'chevron-down': '<path d="M6 9l6 6 6-6"/>',
  'chevron-up': '<path d="M6 15l6-6 6 6"/>',
  'chevron-left': '<path d="M15 6l-6 6 6 6"/>',
  'chevron-right': '<path d="M9 6l6 6-6 6"/>',
  'chevrons-up-down': '<path d="M7 9l5-5 5 5M7 15l5 5 5-5"/>',
  search: '<circle cx="11" cy="11" r="6.5"/><path d="M16 16l4.5 4.5"/>',
  settings: '<circle cx="12" cy="12" r="3"/><path d="M12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3M5.3 5.3l2.1 2.1M16.6 16.6l2.1 2.1M5.3 18.7l2.1-2.1M16.6 7.4l2.1-2.1"/>',
  info: '<circle cx="12" cy="12" r="9"/><path d="M12 11v5.5M12 7.6v.1"/>',
  'alert-triangle': '<path d="M12 3.5L2.5 20h19z"/><path d="M12 10v4.5M12 17.4v.1"/>',
  'check-circle': '<circle cx="12" cy="12" r="9"/><path d="M8 12.5l2.8 2.8L16.5 9.5"/>',
  'x-circle': '<circle cx="12" cy="12" r="9"/><path d="M9 9l6 6M15 9l-6 6"/>',
  heart: '<path d="M12 20s-7.5-4.6-7.5-10.2A4.3 4.3 0 0 1 12 7.2a4.3 4.3 0 0 1 7.5 2.6C19.5 15.4 12 20 12 20z"/>',
  apple: '<path d="M12 7.5c-1.5-1.4-6.5-2-7 3.5-.4 4.3 2.6 9 5 9 1 0 1.3-.5 2-.5s1 .5 2 .5c2.4 0 5.4-4.7 5-9-.5-5.5-5.5-4.9-7-3.5z"/><path d="M12 7.5c0-2 1-3.5 3-4"/>',
  droplet: '<path d="M12 3.5s6 6.3 6 10.5a6 6 0 0 1-12 0c0-4.2 6-10.5 6-10.5z"/>',
  flame: '<path d="M12 21a6 6 0 0 0 6-6c0-4-3-6-3.5-9.5C12 7 11 9.5 11 11c-1-1-1.5-2-1.5-3C7.5 9.5 6 12 6 15a6 6 0 0 0 6 6z"/>',
  sun: '<circle cx="12" cy="12" r="4"/><path d="M12 2.5v2M12 19.5v2M2.5 12h2M19.5 12h2M5.3 5.3l1.4 1.4M17.3 17.3l1.4 1.4M5.3 18.7l1.4-1.4M17.3 6.7l1.4-1.4"/>',
  moon: '<path d="M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5z"/>',
  star: '<path d="M12 3.5l2.6 5.5 6 .8-4.4 4.1 1.1 6-5.3-2.9-5.3 2.9 1.1-6L3.4 9.8l6-.8z"/>',
  bold: '<path d="M7 4.5h6a3.5 3.5 0 0 1 0 7H7zM7 11.5h7a3.8 3.8 0 0 1 0 7.5H7z"/>',
  italic: '<path d="M10 4.5h8M6 19.5h8M14.5 4.5l-5 15"/>',
  underline: '<path d="M7 4v7a5 5 0 0 0 10 0V4M5 20h14"/>',
  'align-left': '<path d="M4 6h16M4 10h10M4 14h16M4 18h10"/>',
  'align-center': '<path d="M4 6h16M7 10h10M4 14h16M7 18h10"/>',
  'align-right': '<path d="M4 6h16M10 10h10M4 14h16M10 18h10"/>',
  copy: '<rect x="8.5" y="8.5" width="11" height="11" rx="2"/><path d="M15.5 8.5V6.5a2 2 0 0 0-2-2h-7a2 2 0 0 0-2 2v7a2 2 0 0 0 2 2h2"/>',
  trash: '<path d="M4.5 7h15M9.5 7V4.5h5V7M6.5 7l1 13h9l1-13M10 11v5.5M14 11v5.5"/>',
  edit: '<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M13.5 6.5l4 4"/>',
  more: '<circle cx="5.5" cy="12" r="1.2"/><circle cx="12" cy="12" r="1.2"/><circle cx="18.5" cy="12" r="1.2"/>',
  user: '<circle cx="12" cy="8" r="4"/><path d="M4.5 20.5a7.5 7.5 0 0 1 15 0"/>',
  folder: '<path d="M3.5 6.5a2 2 0 0 1 2-2h4l2 2.5h7a2 2 0 0 1 2 2v8.5a2 2 0 0 1-2 2h-13a2 2 0 0 1-2-2z"/>',
  file: '<path d="M6.5 3.5h7l4.5 4.5v12.5h-11.5z"/><path d="M13.5 3.5V8H18"/>',
  sword: '<path d="M20 4l-10.5 10.5M20 4h-4l-9 9M20 4v4l-9 9M6 14l4 4M4 20l3-3"/>',
  pickaxe: '<path d="M4 20l9.5-9.5"/><path d="M8 5c4-2.5 8.5-1.5 11 1.5-1-1-3-1.5-5-1L19 10.5c.5-2 0-4-1-5"/>',
  axe: '<path d="M5 20L15.5 9.5"/><path d="M13 7l3-3c2 0 4 2 4 4l-3 3c-1.5 0-3.5-1.5-4-4z"/>',
  shovel: '<path d="M5 19l9-9"/><path d="M12.5 8.5l3-3 3 3-3 3zM3.5 20.5l2-2"/>',
  hammer: '<path d="M4 20l9-9"/><path d="M11 6.5l4-3 5.5 5.5-3 4z"/>',
  bow: '<path d="M6 4c8 2 12 6 14 14"/><path d="M6 4l14 14M3.5 7.5L8 3M16.5 21L21 16.5"/>',
  shield: '<path d="M12 3.5l7.5 3V12c0 4.5-3.5 7.5-7.5 9-4-1.5-7.5-4.5-7.5-9V6.5z"/>',
  map: '<path d="M3.5 6.5l5.5-2 6 2 5.5-2v13l-5.5 2-6-2-5.5 2z"/><path d="M9 4.5v13M15 6.5v13"/>',
  compass: '<circle cx="12" cy="12" r="9"/><path d="M15.5 8.5l-2 5-5 2 2-5z"/>',
  home: '<path d="M4 11l8-7 8 7v9H4z"/><path d="M10 20v-5h4v5"/>',
  leaf: '<path d="M5 19c0-9 6-14 15-14 0 9-5 15-14 15"/><path d="M5 19l8-8"/>',
  gem: '<path d="M6.5 4h11l3.5 5-9 11L3 9z"/><path d="M3 9h18M9 4l3 16 3-16"/>',
  coin: '<circle cx="12" cy="12" r="8.5"/><path d="M12 7.5v9M9.5 9.5c0-1 1-1.5 2.5-1.5s2.5.6 2.5 1.6c0 2.4-5 1.4-5 3.9 0 1 1 1.5 2.5 1.5s2.5-.6 2.5-1.5"/>',
  bell: '<path d="M6 16.5V11a6 6 0 0 1 12 0v5.5l1.5 2h-15z"/><path d="M10 20.5a2 2 0 0 0 4 0"/>',
  eye: '<path d="M2.5 12S6 5.5 12 5.5 21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12z"/><circle cx="12" cy="12" r="3"/>',
  grip: '<circle cx="9" cy="6" r="1"/><circle cx="15" cy="6" r="1"/><circle cx="9" cy="12" r="1"/><circle cx="15" cy="12" r="1"/><circle cx="9" cy="18" r="1"/><circle cx="15" cy="18" r="1"/>',
  'arrow-up': '<path d="M12 19V5M6 11l6-6 6 6"/>',
  'arrow-down': '<path d="M12 5v14M6 13l6 6 6-6"/>',
  sliders: '<path d="M4 7h10M18 7h2M4 17h2M10 17h10"/><circle cx="16" cy="7" r="2"/><circle cx="8" cy="17" r="2"/>',
  palette: '<path d="M12 3.5a8.5 8.5 0 0 0 0 17c1.2 0 1.8-.8 1.8-1.7 0-1.4-1.3-1.6-1.3-2.8 0-1 .8-1.6 1.8-1.6h2.2a4 4 0 0 0 4-4c0-3.8-3.8-6.9-8.5-6.9z"/><circle cx="8" cy="11" r="1"/><circle cx="11" cy="7.5" r="1"/><circle cx="15.5" cy="8.5" r="1"/>',
  layers: '<path d="M12 3.5l9 5-9 5-9-5z"/><path d="M3 13l9 5 9-5"/>',
  type: '<path d="M5 7V5h14v2M12 5v14M9 19h6"/>',
  'mouse-pointer': '<path d="M5 3.5l13 7-6 1.5-2 6.5z"/>',
  list: '<path d="M9 6h11M9 12h11M9 18h11"/><circle cx="4.5" cy="6" r="1"/><circle cx="4.5" cy="12" r="1"/><circle cx="4.5" cy="18" r="1"/>',
  table: '<rect x="3.5" y="4.5" width="17" height="15" rx="2"/><path d="M3.5 9.5h17M3.5 14.5h17M9.5 9.5v10"/>',
  'panel-top': '<rect x="3.5" y="4.5" width="17" height="15" rx="2"/><path d="M3.5 9.5h17"/>',
  bookmark: '<path d="M6.5 3.5h11v17L12 16.5l-5.5 4z"/>',
  download: '<path d="M12 4v11M7 10.5l5 5 5-5M4.5 19.5h15"/>',
  upload: '<path d="M12 15V4M7 8.5l5-5 5 5M4.5 19.5h15"/>',
  refresh: '<path d="M19.5 12a7.5 7.5 0 1 1-2.2-5.3M19.5 4v4.5H15"/>',
  'external-link': '<path d="M14 4.5h5.5V10M19.5 4.5l-8 8M17 14v5.5H4.5V7H10"/>',
  log: '<path d="M4 9h16M4 15h16"/><circle cx="7" cy="12" r="1"/>',
  'cooking-pot': '<path d="M3.5 11h17M5 11v6.5a2.5 2.5 0 0 0 2.5 2.5h9a2.5 2.5 0 0 0 2.5-2.5V11M8 11a4 4 0 0 1 8 0M12 6v1M2.5 13.5H5M19 13.5h2.5"/>',
  clock: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3.5 2"/>',
  // Pulse / heartbeat trace (BetterMods' diagnostics toggle on its mod card; UixIcon.Activity).
  activity: '<path d="M22 12h-4l-3 9L9 3l-3 9H2"/>',
};

export const ICON_NAMES = Object.keys(P);

/**
 * Returns an inline SVG string. The stroke follows R3 at the given size (iconViewBoxStroke, TY-09): whole px like the C# bake
 * (2 units at 16 px = 1 px); a CSS-resized icon keeps the stroke of its `size` argument, so pass the size it is drawn at.
 */
export function icon(name, { size = 16, cls = '', stroke = 2 } = {}) {
  const body = P[name] ?? P.info;
  const sw = Math.round(iconViewBoxStroke(stroke, size) * 1000) / 1000;
  return `<svg class="uix-icon ${cls}" width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="${sw}" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${body}</svg>`;
}
