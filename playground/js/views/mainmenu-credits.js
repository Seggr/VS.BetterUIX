// The main menu's "movie credits" column (FEAT-0057 c6; approved 2026-12-08, C# MainMenuMovieCreditsRenderer behind ShowMovieCredits).
// Mounted by the home screen of the main-menu mock in views/interfaces.js (mainMenuCredits / wireMainMenu). Geometry, fade and colours: js/mainmenu-credits-consts.js;
// content: the curated data file the mod will ship (BetterUIX/assets/betteruix/config/mainmenu-credits.json), fetched from the
// repo root. Every text carries its style class (mainmenu.credits.title / .subtitle / .heading / .subheading / .role / .name) for
// the Style exporter; the fade opacity sits on the line wrapper, never on the classed text. Narrow column (mainMenuScreen creditsMode
// 'narrow', or forced from the mock's review button): creditsMovieLayout stacked, each role centred over its centred names.

import { slider } from './_html.js';
import { themeToCssVars } from '../theme.js';
import { roundHalfUp } from '../pixel.js';
import { CREDITS_ROLL, creditsContentTop, mainMenuColors } from '../interfaces.js';
import {
  CREDITS_DATA_FILE, CREDITS_MOVIE, CREDITS_MOVIE_SIZE, CREDITS_MOVIE_WEIGHT,
  creditsBandAlpha, creditsClass, creditsFadeBand, creditsMovieColors, creditsMovieLayout, creditsMovieLines, creditsOutline,
} from '../mainmenu-credits-consts.js';

const CSS_HREF = new URL('../../css/mainmenu-credits.css', import.meta.url).href;
if (typeof document !== 'undefined' && !document.querySelector('link[data-mmc-css]')) {
  const link = document.createElement('link');
  link.rel = 'stylesheet';
  link.href = CSS_HREF;
  link.dataset.mmcCss = '';
  document.head.append(link);
}

const DATA_URL = new URL(`../../../${CREDITS_DATA_FILE}`, import.meta.url).href;

/** Review controls (playground only): fade band rows (CREDITS_MOVIE.fadeBandRows by default), pause, scrub position. */
const tune = { fadeRows: CREDITS_MOVIE.fadeBandRows, paused: false, time: 0, seek: null };

let dataPromise = null;
/** The curated data file (fetched once per page; reload the page after editing it). */
function loadCredits() {
  dataPromise ??= fetch(DATA_URL, { cache: 'no-store' }).then((r) => {
    if (!r.ok) throw new Error(`HTTP ${r.status}`);
    return r.json();
  });
  return dataPromise;
}

const esc = (s) => String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]);
const px = (r) => `left:${r.x}px;top:${r.y}px;width:${r.w}px;height:${r.h}px`;

/**
 * The column (empty until the data is loaded and laid out by wireCreditsColumn), or '' when the layout hides it. stacked: the
 * narrow column's layout (each role centred over its names).
 */
export function creditsColumnHtml(rect, s, stacked = false) {
  if (!(rect.w > 0)) return '';
  return `<div class="uix-mainmenu-credits uix-mmc" data-mm-credits data-scale="${s}"${stacked ? ' data-stacked' : ''} style="${px(rect)}"><div class="uix-mmc__content" data-mmc-content></div></div>`;
}

/** The review controls above the mock (home screen only). */
export function creditsTuningHtml() {
  return `<div class="uix-mmc-tune">`
    + `<span class="uix-mmc-tune__label">Fade band</span><div class="uix-slider-row uix-mmc-tune__slider">${slider({ label: 'Fade band (rows)', min: 0, max: 15, step: 1, value: tune.fadeRows, format: '{v} rows', output: 'mmc-fade-out' })}</div>`
    + `<output class="uix-mmc-tune__out" id="mmc-fade-out"></output>`
    + `<span class="uix-mmc-tune__label">Position</span><div class="uix-slider-row uix-mmc-tune__slider">${slider({ label: 'Scroll position', min: 0, max: 100, step: 0.5, value: 0, format: '{v} %', output: 'mmc-pos-out' })}</div>`
    + `<output class="uix-mmc-tune__out" id="mmc-pos-out"></output>`
    + `<button type="button" class="uix-btn uix-btn--ghost uix-btn--sm" data-mmc-pause>${tune.paused ? 'Play' : 'Pause'}</button>`
    + '</div>';
}

/** Canvas measuring at the scaled theme font of each line part (device px). */
function partFonts(theme, s) {
  const v = themeToCssVars(theme);
  const sizes = theme.typography.sizes;
  const out = {};
  for (const part of Object.keys(CREDITS_MOVIE_SIZE)) {
    const role = CREDITS_MOVIE_WEIGHT[part];
    out[part] = { size: sizes[CREDITS_MOVIE_SIZE[part]] * s, weight: v[`--uix-weight-${role}`], family: v[`--uix-font-${role}`], role };
    out[part].css = `${out[part].weight} ${out[part].size}px ${out[part].family}`;
  }
  return out;
}

const measureCtx = typeof document !== 'undefined' ? document.createElement('canvas').getContext('2d') : null;

/**
 * One classed text block (wrapped lines joined by <br>). The class's text outline (CREDITS_OUTLINE, C# UixTextOutline: stroke under
 * the fill) is -webkit-text-stroke with paint-order: stroke fill, so the Style exporter reads it back into the border fields.
 */
function textSpan(part, lines, font, color, lineHeight, style, outline) {
  const stroke = outline && outline.width > 0 ? `;-webkit-text-stroke:${outline.width}px ${outline.color};paint-order:stroke fill` : '';
  return `<span class="uix-mmc__text" data-uix-style="${creditsClass(part)}" `
    + `style="${style};font-family:var(--uix-font-${font.role});font-weight:${font.weight};font-size:${font.size}px;line-height:${lineHeight}px;color:${color}${stroke}">`
    + lines.map(esc).join('<br>') + '</span>';
}

function lineHtml(line, i, fonts, colors, stacked, outline) {
  const wrap = (inner) => `<div class="uix-mmc__line" data-mmc-line="${i}" style="top:${line.top}px;height:${line.height}px">${inner}</div>`;
  if (line.kind === 'credit' && stacked) {
    // Narrow column: the role centred from the line top, the names centred nameTop below it.
    const role = line.role.length
      ? textSpan('role', line.role, fonts.role, colors.role, line.roleLineHeight, 'left:0;top:0;right:0;text-align:center', outline)
      : '';
    const name = textSpan('name', line.name, fonts.name, colors.name, line.nameLineHeight, `left:0;top:${line.nameTop}px;right:0;text-align:center`, outline);
    return wrap(role + name);
  }
  if (line.kind === 'credit') {
    const role = line.role.length
      ? textSpan('role', line.role, fonts.role, colors.role, line.roleLineHeight, `left:0;top:${line.roleTop}px;width:${line.roleRight}px;text-align:right`, outline)
      : '';
    const name = textSpan('name', line.name, fonts.name, colors.name, line.nameLineHeight, `left:${line.nameLeft}px;top:0;right:0;text-align:left`, outline);
    return wrap(role + name);
  }
  return wrap(textSpan(line.kind, line.text, fonts[line.kind], colors[line.kind], line.lineHeight, 'left:0;top:0;right:0;text-align:center', outline));
}

/**
 * Loads the data, lays the column out at the theme fonts and runs the roll (UixCreditsRoll scroll speed and loop) with the band
 * fade while the column is connected. Safe to call again after a re-render (each call drives its own column).
 */
export async function wireCreditsColumn(root, theme) {
  const col = root.querySelector('[data-mm-credits]');
  const content = col?.querySelector('[data-mmc-content]');
  if (!col || !content) return;
  const s = Number(col.dataset.scale || 1);
  let doc;
  try {
    doc = await loadCredits();
  } catch (e) {
    content.innerHTML = `<div class="uix-mmc__error">Credits data not found (${esc(CREDITS_DATA_FILE)}: ${esc(e.message)}). In game: the parsed vanilla list.</div>`;
    return;
  }
  const fonts = partFonts(theme, s);
  if (document.fonts?.load) await Promise.all(Object.values(fonts).map((f) => document.fonts.load(`${f.weight} ${f.size}px ${f.family}`).catch(() => null)));
  if (!col.isConnected) return;
  const measure = (t, part) => { measureCtx.font = fonts[part].css; return measureCtx.measureText(t).width; };
  const W = parseFloat(col.style.width);
  const layout = creditsMovieLayout(creditsMovieLines(doc), W, s, measure, col.hasAttribute('data-stacked'));
  const colors = creditsMovieColors(theme, mainMenuColors(theme));
  const outline = creditsOutline(s);
  content.innerHTML = layout.lines.map((l, i) => lineHtml(l, i, fonts, colors, layout.stacked, outline)).join('');
  content.style.height = `${layout.height}px`;
  const wrappers = [...content.querySelectorAll('[data-mmc-line]')];
  const alphas = wrappers.map(() => -1);
  const speed = CREDITS_ROLL.scrollSpeed * s;

  let last = performance.now();
  const frame = (now) => {
    if (!col.isConnected) return;
    const dt = Math.min(0.25, Math.max(0, (now - last) / 1000));
    last = now;
    const vh = parseFloat(col.style.height);
    const band = creditsFadeBand(vh, s, tune.fadeRows);
    const cycle = layout.height + vh;
    if (tune.seek !== null) { tune.time = speed > 0 ? (tune.seek * cycle) / speed : 0; tune.seek = null; }
    // STYLE-GUIDE 12 (UixMotion.AdvanceContinuous): with motion.enabled = false the roll rests at its start.
    if (theme.motion?.enabled === false) tune.time = 0;
    else if (!tune.paused) tune.time += dt;
    // Starts with the title card just below the top band; loops once the content has left the column (UixCreditsRoll.ContentTop).
    const top = roundHalfUp(creditsContentTop(tune.time, speed, layout.height, vh, creditsFadeBand(vh, s, CREDITS_MOVIE.fadeBandRows)));
    content.style.transform = `translateY(${top}px)`;
    layout.lines.forEach((l, i) => {
      const a = creditsBandAlpha(top + l.top + l.height / 2, vh, band);
      const q = Math.round(a * 1000) / 1000;
      if (q !== alphas[i]) { alphas[i] = q; wrappers[i].style.opacity = String(q); }
    });
    requestAnimationFrame(frame);
  };
  requestAnimationFrame(frame);
}

/** Review controls: fade band rows, scrub position, pause (bubbling events from the demo root). */
export function wireCreditsTuning(root) {
  root.addEventListener('uix-change', (e) => {
    const el = e.target.closest?.('[data-uix="slider"]');
    if (!el) return;
    const label = el.getAttribute('aria-label');
    if (label === 'Fade band (rows)') tune.fadeRows = Number(e.detail.values[0]);
    else if (label === 'Scroll position') tune.seek = Number(e.detail.values[0]) / 100;
  });
  root.addEventListener('click', (e) => {
    const b = e.target.closest('[data-mmc-pause]');
    if (!b) return;
    tune.paused = !tune.paused;
    b.textContent = tune.paused ? 'Play' : 'Pause';
  });
}
