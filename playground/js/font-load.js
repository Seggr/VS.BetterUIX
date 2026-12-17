// Web fonts and text measuring: the views measure labels on a canvas (button / nav / switch widths, like the mod's Cairo
// measure), and a canvas measures with the fallback font until the theme's web font is loaded. Neither a canvas measure nor
// document.fonts.ready starts that load (fonts load when the DOM first uses them, after the render), so the first render of a
// fresh page measured the fallback font (TODO-0435: settings nav 203 px instead of 187). Shared by main.js and the views.

import { themeToCssVars } from './theme.js';

/** The fonts a theme measures with (CSS font shorthands): every role's face (body, heading, button), the base family and the medium family. */
export function themeFontSpecs(theme) {
  const v = themeToCssVars(theme);
  const specs = new Set([`400 16px ${v['--uix-font-family']}`, `500 16px ${v['--uix-font-family-medium']}`]);
  for (const role of ['body', 'heading', 'button']) specs.add(`${v[`--uix-weight-${role}`]} 16px ${v[`--uix-font-${role}`]}`);
  return [...specs];
}

/**
 * Loads the given fonts (FontFaceSet.load: starts the download, unlike a canvas measure) and waits for them, at most timeoutMs
 * (a missing or broken font never holds a render back). Resolves true when at least one of them was not loaded yet.
 */
export function loadFonts(specs, timeoutMs = 3000) {
  const set = typeof document !== 'undefined' ? document.fonts : null;
  if (!set?.load) return Promise.resolve(false);
  const missing = specs.filter((spec) => { try { return !set.check(spec); } catch { return false; } });
  if (!missing.length) return Promise.resolve(false);
  const loads = Promise.all(missing.map((spec) => set.load(spec).catch(() => null)));
  return Promise.race([loads, new Promise((resolve) => setTimeout(resolve, timeoutMs))]).then(() => true);
}

/** Loads a theme's measure fonts (themeFontSpecs + loadFonts): await it before rendering a view that measures text. */
export const loadThemeFonts = (theme, timeoutMs) => loadFonts(themeFontSpecs(theme), timeoutMs);

/**
 * Lays measured parts out again in place once the web fonts are loaded (document.fonts.ready): relayout(host) for every host that is
 * still in the page and does not hold the focus (nothing moves under the user; a focused part measures again at its next re-render).
 * hosts: an element list or a function returning one (evaluated when the fonts are ready).
 */
export function relayoutWhenFontsReady(hosts, relayout) {
  if (typeof document === 'undefined' || !document.fonts?.ready) return;
  document.fonts.ready.then(() => {
    for (const host of typeof hosts === 'function' ? hosts() : hosts) {
      if (host?.isConnected && !host.contains(document.activeElement)) relayout(host);
    }
  });
}
