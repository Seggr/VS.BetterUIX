// Main-menu "movie credits" column (FEAT-0057 c6, user decision 2026-12-07; approved 2026-12-08 and ported to C#:
// BetterUIX.Controls/Vanilla/UixMainMenuCredits.cs, drawn by MainMenuMovieCreditsRenderer behind config key ShowMovieCredits).
// Replaces the plain name list of the home screen's credits column (UixCreditsText / UixCreditsRoll / MainMenuCredits) with a
// curated, film-style roll: a title card, department headings, two-column rows (role right-aligned left of a centred gutter,
// name left-aligned right of it; names sharing a role stack under it), name-only sections centred, a sub-heading per translator
// language, and a gradual linear fade band at the top and bottom edges. Narrow fallback (user decision 2026-12-08): when the wide
// column does not fit (mainMenuScreen creditsMode 'narrow', e.g. 1280 x 720 at GUI scale 2) the column is narrowColumnWidth wide and
// every credit row stacks: the role centred on its own line(s), the names centred below it (creditsMovieLayout stacked).
//
// Data: BetterUIX/assets/betteruix/config/mainmenu-credits.json (shipped next to the mod dll like the logo; the C# side reads the
// same file, UixCreditsData, and falls back to the parsed vanilla list when it is missing or invalid). Drift check against the game's credits:
// node playground/dev/credits-check.mjs.
//
// SYNC: each flat `export const` block mirrors a C# constant block (keys = the C# names in camelCase):
//   CREDITS_MOVIE        <- UixCreditsMovieLayout (geometry, gaps, fade band; columnWidth = UixMainMenuScreenLayout.CreditsWidth,
//                           narrowColumnWidth = UixMainMenuScreenLayout.CreditsNarrowWidth)
//   CREDITS_MOVIE_SIZE   <- UixCreditsMovieSize (text size token per line part, UixTextSize)
//   CREDITS_MOVIE_WEIGHT <- UixCreditsMovieWeight (font weight role per line part: UixTypography body / heading / button)
//   CREDITS_MOVIE_STYLE  <- UixCreditsMovieStyle (colour mixes of the mainmenu.credits.* classes built by UixMainMenuStyles)
//   CREDITS_OUTLINE      <- UixCreditsOutline (the black text outline of every mainmenu.credits.* class: border fields = outline,
//                           UixTextOutline; drawn here as -webkit-text-stroke under the fill, paint-order: stroke fill)
// MAIN_MENU_CREDITS_STYLE_CLASSES mirrors UixMainMenuStyles.CreditsClasses (same order). The scroll speed and the looping content
// top stay UixCreditsRoll.ScrollSpeed / ContentTop (CREDITS_ROLL, creditsContentTop in interfaces.js).
// The functions below are ported 1:1 to BetterUIX.Controls (public, Harmony-free, unit-tested):
//   creditsMovieLines -> UixCreditsMovieLayout.Lines, creditsWrap -> .Wrap, creditsMovieLayout -> .Layout (gapBefore -> .GapBefore),
//   creditsFadeBand -> .FadeBand, creditsBandAlpha -> .BandAlpha, creditsMovieColors -> UixMainMenuStyles.CreditsTitle / .CreditsSubtitle /
//   .CreditsSubheading / .CreditsRole.

import * as C from './color.js';
import { line, roundHalfUp, safeScale } from './pixel.js';

/** The served path of the curated data file, relative to the repo root (serve.ps1 serves the repo root). */
export const CREDITS_DATA_FILE = 'BetterUIX/assets/betteruix/config/mainmenu-credits.json';

/**
 * Column geometry (unscaled px; multiply by the GUI scale). columnWidth equals MAIN_MENU_SCREEN.creditsWidth (the source; was 240:
 * too narrow for a role and a name side by side; 400 still leaves the greeting box room at 1280 x 720); narrowColumnWidth equals
 * MAIN_MENU_SCREEN.creditsNarrowWidth (the fallback column, rows stacked, stackedRoleGap between a role and its first name). Line heights are the pitch of one
 * text line of that part (wrapped text stacks at it); gaps sit between parts. The fade band is fadeBandRows name lines tall at
 * each edge (capped at half the column) and runs linearly from fully opaque on its inner side to fadeEdgeAlpha at the edge.
 */
export const CREDITS_MOVIE = {
  columnWidth: 400,
  narrowColumnWidth: 240,
  gutter: 24,
  titleLineHeight: 40,
  subtitleLineHeight: 24,
  headingLineHeight: 32,
  subheadingLineHeight: 24,
  nameLineHeight: 24,
  roleLineHeight: 20,
  titleGap: 56,
  sectionGap: 48,
  headingGap: 10,
  groupGap: 16,
  subheadingGap: 2,
  roleGap: 8,
  stackedRoleGap: 2,
  fadeBandRows: 9,
  fadeEdgeAlpha: 0.1,
};

/** Text size token per line part (STYLE-GUIDE 3.6: 2xl screen title, xl section heading on a full-screen menu, sm >= floor). */
export const CREDITS_MOVIE_SIZE = {
  title: '2xl',
  subtitle: 'base',
  heading: 'xl',
  subheading: 'base',
  role: 'sm',
  name: 'base',
};

/** Font weight role per line part (UixTypography: heading = Bold, button = Medium, body = Regular). */
export const CREDITS_MOVIE_WEIGHT = {
  title: 'heading',
  subtitle: 'body',
  heading: 'heading',
  subheading: 'button',
  role: 'body',
  name: 'body',
};

/**
 * Colour mixes of the new classes (theme-derived; the name and heading keep MAIN_MENU_STYLE's mainmenu.credits.name / .heading
 * defaults): title = primary lightened by titleTextMix, sub-heading = primary lightened by subheadingTextMix, subtitle and role =
 * text-muted at subtitleAlpha / roleAlpha.
 */
export const CREDITS_MOVIE_STYLE = {
  titleTextMix: 0.35,
  subheadingTextMix: 0.25,
  subtitleAlpha: 1,
  roleAlpha: 1,
};

/**
 * The default text outline of every credits class (user request 2026-12-15: legible over the busy background): black at alpha,
 * width unscaled (rounded per GUI scale like every hairline, R3). In C# the classes carry it in their border fields (UixTextOutline).
 */
export const CREDITS_OUTLINE = {
  width: 1.5,
  alpha: 1,
};

/** UixTextOutline.Of for the default credits outline at GUI scale s: { color (rgba hex), width (device px) }. */
export function creditsOutline(s) {
  return { color: C.toHex(C.withAlpha(C.parseHex('#000000'), CREDITS_OUTLINE.alpha)), width: line(CREDITS_OUTLINE.width, safeScale(s)) };
}

/** The style classes of the column, in line-part order (reused: .heading, .name; new: .title, .subtitle, .subheading, .role). */
export const MAIN_MENU_CREDITS_STYLE_CLASSES = [
  'mainmenu.credits.title',
  'mainmenu.credits.subtitle',
  'mainmenu.credits.heading',
  'mainmenu.credits.subheading',
  'mainmenu.credits.role',
  'mainmenu.credits.name',
];

/** Style class per line part. */
export const creditsClass = (part) => `mainmenu.credits.${part}`;

const text = (v) => (typeof v === 'string' ? v.trim() : '');

/**
 * The data file -> lines in roll order: { kind: 'title' | 'subtitle' | 'heading' | 'subheading' | 'credit' | 'name', text?,
 * role?, name?, roleStart? }. A row with a role becomes one 'credit' line per name (the role on the first only, roleStart);
 * a row without one becomes centred 'name' lines. Empty texts are skipped; a section or group without names is dropped.
 */
export function creditsMovieLines(doc) {
  const lines = [];
  if (!doc || typeof doc !== 'object') return lines;
  const title = text(doc.title?.title);
  const subtitle = text(doc.title?.subtitle);
  if (title) lines.push({ kind: 'title', text: title });
  if (subtitle) lines.push({ kind: 'subtitle', text: subtitle });
  const rowLines = (rows) => {
    const out = [];
    for (const row of Array.isArray(rows) ? rows : []) {
      const names = (Array.isArray(row?.names) ? row.names : []).map(text).filter(Boolean);
      const role = text(row?.role);
      names.forEach((name, i) => out.push(role ? { kind: 'credit', role: i === 0 ? role : '', name, roleStart: i === 0 } : { kind: 'name', text: name }));
    }
    return out;
  };
  for (const section of Array.isArray(doc.sections) ? doc.sections : []) {
    const body = rowLines(section?.rows);
    for (const group of Array.isArray(section?.groups) ? section.groups : []) {
      const groupLines = rowLines(group?.rows);
      const sub = text(group?.subheading);
      if (groupLines.length) body.push(...(sub ? [{ kind: 'subheading', text: sub }] : []), ...groupLines);
    }
    const heading = text(section?.heading);
    if (body.length) lines.push(...(heading ? [{ kind: 'heading', text: heading }] : []), ...body);
  }
  return lines;
}

/** Greedy word wrap of text to maxWidth (device px) with measure(text) -> width; a word wider than the line keeps its own line. */
export function creditsWrap(value, maxWidth, measure) {
  const words = text(value).split(/\s+/).filter(Boolean);
  if (!words.length) return [];
  const out = [];
  let line = words[0];
  for (const word of words.slice(1)) {
    const next = `${line} ${word}`;
    if (measure(next) <= maxWidth) line = next;
    else { out.push(line); line = word; }
  }
  out.push(line);
  return out;
}

/** Gap (unscaled) above a line after prev. */
function gapBefore(prev, line) {
  const M = CREDITS_MOVIE;
  if (!prev) return 0;
  if (line.kind === 'heading') return prev.kind === 'title' || prev.kind === 'subtitle' ? M.titleGap : M.sectionGap;
  if (prev.kind === 'heading') return M.headingGap;
  if (line.kind === 'subheading') return M.groupGap;
  if (prev.kind === 'subheading') return M.subheadingGap;
  if (line.kind === 'credit' && line.roleStart) return M.roleGap;
  if (line.kind === 'name' && prev.kind === 'credit') return M.roleGap;
  return 0;
}

/**
 * Lays the lines out in a column columnWidth device px wide at GUI scale s -> { lines, height, width, roleRight, nameLeft, gutter,
 * stacked }; every line gets top / height (whole device px, stacked: rounded pitches and gaps, R13) and its wrapped text: centred
 * parts .text[] across the column; 'credit' lines .role[] right-aligned in [0, roleRight] and .name[] left-aligned in
 * [nameLeft, columnWidth], the first role line centred on the first name line (roleTop). stacked (the narrow column,
 * creditsMode 'narrow'): no gutter (roleRight = width, nameLeft 0); a 'credit' line wraps .role[] and .name[] across the whole
 * width, both centred: the role from the line top (roleTop 0), the name nameTop = role lines * role pitch + rounded stackedRoleGap
 * below (0 without a role), height nameTop + name lines; other kinds and gaps unchanged. measure(text, part) -> width in device px
 * at the scaled font of that part.
 */
export function creditsMovieLayout(lines, columnWidth, scale, measure, stacked = false) {
  const M = CREDITS_MOVIE;
  const s = safeScale(scale);
  const W = Math.max(0, roundHalfUp(columnWidth));
  const gutter = stacked ? 0 : roundHalfUp(M.gutter * s);
  const roleRight = stacked ? W : Math.max(0, roundHalfUp((W - gutter) / 2));
  const nameLeft = stacked ? 0 : Math.min(W, roleRight + gutter);
  const stackGap = roundHalfUp(M.stackedRoleGap * s);
  const pitch = (unscaled) => Math.max(1, roundHalfUp(unscaled * s));
  const lh = { title: pitch(M.titleLineHeight), subtitle: pitch(M.subtitleLineHeight), heading: pitch(M.headingLineHeight), subheading: pitch(M.subheadingLineHeight), name: pitch(M.nameLineHeight), role: pitch(M.roleLineHeight) };
  const out = [];
  let y = 0;
  let prev = null;
  for (const line of Array.isArray(lines) ? lines : []) {
    y += roundHalfUp(gapBefore(prev, line) * s);
    let laid;
    if (line.kind === 'credit' && stacked) {
      // Stacked: the role centred from the line top, the name centred under it (stackedRoleGap between them).
      const role = line.role ? creditsWrap(line.role, W, (t) => measure(t, 'role')) : [];
      const name = creditsWrap(line.name, W, (t) => measure(t, 'name'));
      const nameTop = role.length ? role.length * lh.role + stackGap : 0;
      laid = { ...line, top: y, height: nameTop + name.length * lh.name, role, name, roleTop: 0, nameTop, roleRight, nameLeft, roleLineHeight: lh.role, nameLineHeight: lh.name };
    } else if (line.kind === 'credit') {
      const role = line.role ? creditsWrap(line.role, roleRight, (t) => measure(t, 'role')) : [];
      const name = creditsWrap(line.name, W - nameLeft, (t) => measure(t, 'name'));
      const roleTop = Math.max(0, roundHalfUp((lh.name - lh.role) / 2));
      const height = Math.max(name.length * lh.name, role.length ? roleTop + role.length * lh.role : 0);
      laid = { ...line, top: y, height, role, name, roleTop, roleRight, nameLeft, roleLineHeight: lh.role, nameLineHeight: lh.name };
    } else {
      const part = line.kind;
      const wrapped = creditsWrap(line.text, W, (t) => measure(t, part));
      laid = { ...line, top: y, height: wrapped.length * lh[part], text: wrapped, lineHeight: lh[part] };
    }
    out.push(laid);
    y += laid.height;
    prev = line;
  }
  return { lines: out, height: y, width: W, roleRight, nameLeft, gutter, stacked: !!stacked };
}

/** The fade band height (device px) of a viewportHeight column at GUI scale s: fadeBandRows name lines, at most half the column. */
export function creditsFadeBand(viewportHeight, scale, rows = CREDITS_MOVIE.fadeBandRows) {
  const vh = Number.isFinite(viewportHeight) && viewportHeight > 0 ? viewportHeight : 0;
  const r = Number.isFinite(rows) && rows > 0 ? rows : 0;
  return Math.min(vh / 2, r * CREDITS_MOVIE.nameLineHeight * safeScale(scale));
}

/**
 * Opacity of a line centred at centerY in a viewportHeight column: 0 outside the column; 1 at least band from both edges; inside
 * a band linear from 1 (inner side) to edgeAlpha (the edge). band <= 0: 1 everywhere inside (no fade).
 */
export function creditsBandAlpha(centerY, viewportHeight, band, edgeAlpha = CREDITS_MOVIE.fadeEdgeAlpha) {
  if (!Number.isFinite(centerY) || !(viewportHeight > 0) || centerY < 0 || centerY > viewportHeight) return 0;
  if (!(band > 0)) return 1;
  const edge = Math.min(1, Math.max(0, Number.isFinite(edgeAlpha) ? edgeAlpha : 0));
  const d = Math.min(centerY, viewportHeight - centerY);
  const t = Math.min(1, Math.max(0, d / band));
  return edge + (1 - edge) * t;
}

const tok = (theme, key) => C.parseHex(theme.colors[key]);

/**
 * UixMainMenuStyles defaults (hex) of the movie-credits classes; name / heading are passed in from mainMenuColors (the existing
 * mainmenu.credits.name / .heading defaults, unchanged).
 */
export function creditsMovieColors(theme, base) {
  const S = CREDITS_MOVIE_STYLE;
  return {
    title: C.toHex(C.withAlpha(C.lighten(tok(theme, 'primary'), S.titleTextMix), 1)),
    subtitle: C.toHex(C.multiplyAlpha(tok(theme, 'text-muted'), S.subtitleAlpha)),
    heading: base.heading,
    subheading: C.toHex(C.withAlpha(C.lighten(tok(theme, 'primary'), S.subheadingTextMix), 1)),
    role: C.toHex(C.multiplyAlpha(tok(theme, 'text-muted'), S.roleAlpha)),
    name: base.name,
  };
}
