// DEV ONLY: exporter stress test (see recreate.html / recreate.mjs). Not imported by the playground.
//
// Every built-in style class (and the custom-drawn controls with a distinct look) is recreated in recreate.css the way
// an outside designer would write it, from the C# recipe, with deliberately varied CSS idioms. Per recreation and state:
//   1. the REAL exporter (exportElementStyle) runs on a pristine source element -> the style document (fixture);
//   2. the ORIGINAL element is shown with its state set the way a browser would (hover / active are forced by the runner
//      through CDP CSS.forcePseudoState on the element and its ancestors, NOT through the exporter's own selector
//      rewrite; disabled uses the recreation's real mechanism: disabled attribute, aria-disabled, a sibling field ...)
//      next to a RE-RENDER that takes its look only from specToCss(exported state) -> pixel diff;
//   3. each exported state, evaluated, is compared field by field with the C# target (theme.js / inventory.js mirrors
//      where they exist, otherwise computed here from the C# recipe with color.js, which mirrors UixColor);
//   4. portability (non-default presets): the DEFAULT-preset export evaluated under this preset vs the C# target here,
//      i.e. does the exported document follow the theme the way the C# class does.

import * as C from '../js/color.js';
import { BUILTIN_DEFAULT, COLOR_KEYS, applyTheme, buttonStyles, cardStyles, hoverDarkens, parseTheme } from '../js/theme.js';
import { slotStyles } from '../js/inventory.js';
import { PRESETS } from '../js/presets.js';
import {
  STYLE_FIELDS, STYLE_KEYS, STYLE_STATES, evalColorExpression, exportElementStyle, serializeStyleDocument, specToCss,
} from '../js/style-export.js';

const STATES = Object.values(STYLE_STATES);
export const TOLERANCE = 2;
const MARGIN = 28; // px around every element in a diff cell (largest elevation blur + offset of every preset)

// ---------------------------------------------------------------------------------------------
// C# targets
// ---------------------------------------------------------------------------------------------

const CLEAR = Object.freeze({ r: 0, g: 0, b: 0, a: 0 });
const tok = (theme) => Object.fromEntries(COLOR_KEYS.map((k) => [k, C.parseHex(theme.colors[k])]));
const hx = (s) => C.parseHex(s);
/** A UixVisual (new UixVisual() defaults; TextColor null = not compared). */
const V = (o = {}) => ({ fillFrom: CLEAR, fillTo: CLEAR, angle: 180, borderColor: CLEAR, borderWidth: 0, textColor: null, radius: 0, elevation: 0, offsetY: 0, opacity: 1, ...o });
const solid = (c) => ({ fillFrom: c, fillTo: c });
const grad = (a, b, angle = 180) => ({ fillFrom: a, fillTo: b, angle });
const S4 = (n, h = n, a = h, d = n) => ({ normal: n, hover: h, active: a, disabled: d });
const uniform = (v) => S4(v, v, v, v);

function buttonTarget(theme, variant) {
  const s = buttonStyles(theme)[variant];
  const bw = variant === 'secondary' || variant === 'outline' ? 1 : 0;
  const m = (v) => V({ fillFrom: hx(v.from), fillTo: hx(v.to), borderColor: hx(v.border), borderWidth: bw, textColor: hx(v.text), radius: theme.radii.md, elevation: v.elev, offsetY: v.y, opacity: v.opacity });
  return S4(m(s.n), m(s.h), m(s.a), m(s.d));
}

function cardTarget(theme, raised) {
  const cs = cardStyles(theme);
  const c = raised ? cs.raised : cs.card;
  const n = V({ fillFrom: hx(c.from), fillTo: hx(c.to), borderColor: hx(c.border), borderWidth: 1, textColor: tok(theme).text, radius: theme.radii.lg, elevation: 1 });
  return S4(n, { ...n, elevation: 2, offsetY: -2, borderColor: hx(cs.hoverBorder) }, n, { ...n, opacity: 0.6 });
}

const well = (c) => C.withAlpha(c.background, c.background.a * 0.6); // UixFormStyles.WellFill
const mixW = (c, t) => C.mix(c, C.WHITE, t);
// UixItemStates.Pressed (audit ST-01): the hover wash darkened 20 % (alpha kept), 1 px down, elevation 0.
const pressedWash = (col) => C.darken(col, 0.2);
const pressed = (h) => ({ ...h, fillFrom: pressedWash(h.fillFrom), fillTo: pressedWash(h.fillTo), offsetY: 1, elevation: 0 });

function inputTarget(theme, invalid) {
  const c = tok(theme);
  const n = V({ ...solid(well(c)), textColor: c.text, borderColor: invalid ? c.danger : c.border, borderWidth: 1, radius: theme.radii.md });
  const h = invalid ? n : { ...n, borderColor: mixW(c.border, 0.25) };
  return S4(n, h, { ...h, ...solid(pressedWash(well(c))) }, { ...n, opacity: 0.5 }); // pressed: darker well, no move
}

function boxTarget(theme, checked, radio) {
  const c = tok(theme);
  const fillChecked = checked && !radio;
  const n = V({ ...solid(fillChecked ? c.primary : well(c)), textColor: c.text, borderColor: checked ? c.primary : mixW(c.border, 0.3), borderWidth: 1, radius: radio ? theme.radii.full : theme.radii.sm, elevation: fillChecked ? 1 : 0 });
  const h = checked ? n : { ...n, borderColor: c['focus-ring'] };
  return S4(n, h, pressed(h), { ...n, opacity: 0.5 });
}

function switchTarget(theme, checked) {
  const c = tok(theme);
  const n = V({ ...solid(checked ? c.primary : c['surface-raised']), textColor: c.text, borderColor: checked ? c.primary : c.border, borderWidth: 1, radius: theme.radii.full });
  const h = { ...n, borderColor: mixW(c.border, 0.3) };
  return S4(n, h, pressed(h), { ...n, opacity: 0.5 });
}

function textOnly(theme) {
  const n = V({ textColor: tok(theme).text });
  return S4(n, n, n, { ...n, opacity: 0.5 });
}

const fade = (col, a) => C.multiplyAlpha(col, a);

function badgeTarget(theme, kind) {
  const c = tok(theme);
  let v;
  if (kind === 'success') v = V({ ...solid(fade(c.success, 0.18)), borderColor: fade(c.success, 0.45), borderWidth: 1, textColor: C.lighten(c.success, 0.35), radius: theme.radii.full });
  else v = V({ ...solid(c['surface-raised']), textColor: c['text-muted'], borderWidth: 0, radius: theme.radii.full }); // count: the neutral count pill (CO-06)
  return S4(v, v, v, { ...v, opacity: 0.5 });
}

function alertTarget(theme, callout) {
  const c = tok(theme);
  const t = callout ? c.primary : c.warning; // info -> primary
  const v = callout
    ? V({ ...solid(fade(t, 0.07)), textColor: c.text, radius: theme.radii.md })
    : V({ ...solid(C.lerp(c.surface, t, 0.11)), textColor: c.text, radius: theme.radii.md, borderWidth: 1, borderColor: fade(t, 0.45) });
  return uniform(v);
}

function chipTarget(theme, selected) {
  const c = tok(theme);
  let n = V({ ...solid(c['surface-raised']), textColor: c.text, borderColor: c.border, borderWidth: 1, radius: theme.radii.full });
  if (selected) n = { ...n, ...solid(C.lerp(c['surface-raised'], c.primary, 0.22)), borderColor: C.lerp(c.border, c.primary, 0.6) };
  const h = { ...n, borderColor: C.lerp(n.borderColor, C.WHITE, 0.3) };
  return S4(n, h, pressed(h), { ...n, opacity: 0.5 });
}

function panelTarget(theme) {
  const c = tok(theme);
  const v = V({ ...solid(fade(c['surface-raised'], 0.55)), textColor: c.text, radius: theme.radii.md, borderWidth: 1, borderColor: fade(c.border, 0.7) });
  return S4(v, v, v, { ...v, opacity: 0.5 });
}

const raisedSurface = (theme, radius, elevation) => {
  const c = tok(theme);
  return V({ ...grad(C.lighten(c['surface-raised'], 0.02), c['surface-raised']), textColor: c.text, borderColor: c.border, borderWidth: 1, radius, elevation });
};

function tabTarget(theme, selected) {
  const c = tok(theme);
  const corners = [theme.radii.sm, theme.radii.sm, 0, 0]; // UixTabs underline hover fill: UixCornerRadii(sm, sm, 0, 0)
  const hoverFill = C.withAlpha(c['surface-raised'], c['surface-raised'].a * 0.5); // UixNavigationStyles.HoverFill
  const n = V({ textColor: selected ? c.text : c['text-muted'], radius: corners });
  const h = { ...n, ...solid(hoverFill), textColor: c.text };
  return S4(n, h, pressed(h), { ...n, opacity: 0.6 }); // tabs.item (ST-01); disabled muted text at .6 (CO-04)
}

function slotTarget(theme) {
  const s = slotStyles(theme);
  const m = (st) => V({ ...grad(hx(st.from), hx(st.to)), borderColor: hx(st.border), borderWidth: st.width, radius: theme.radii.sm });
  return S4(m(s.normal), m(s.hover), m(s.hover), m(s.normal));
}

function ornateTarget() {
  // UixOrnateButtonStyles.For(Adventure): panel #4a3520 -> panel-dark #2e2012, ink #e8cf8a; brightness 1.14 / 0.82.
  const p = hx('#4a3520');
  const pd = hx('#2e2012');
  const br = (col, f) => ({ r: Math.min(1, Math.fround(col.r * f)), g: Math.min(1, Math.fround(col.g * f)), b: Math.min(1, Math.fround(col.b * f)), a: col.a });
  const n = V({ ...grad(p, pd), textColor: hx('#e8cf8a'), elevation: 2 });
  return S4(n, { ...n, ...grad(br(p, 1.14), br(pd, 1.14)), elevation: 3, offsetY: -1 }, { ...n, ...grad(br(p, 0.82), br(pd, 0.82)), elevation: 1, offsetY: 1 }, { ...n, elevation: 0, opacity: 0.5 });
}

// ---------------------------------------------------------------------------------------------
// Recreations
// ---------------------------------------------------------------------------------------------

const disableProp = (root, el) => { el.disabled = true; };
const disableAria = (root, el) => { el.setAttribute('aria-disabled', 'true'); };
const noDisable = () => {};
const BTN = 'Button';

/**
 * name: fixture name; target: C# style class or 'none' (custom-drawn); csharp: the C# factory; themed: token based
 * (run in every preset); select: the exported element inside markup (default: the markup root); disable: how a real
 * page disables it; expected(theme): C# per-state targets; ignore: fields not compared; deviations(theme): known
 * places where the CSS deliberately or necessarily differs from C# ("state.field" or "*.field" -> reason).
 */
export const RECREATIONS = [
  {
    name: 'k-cta', target: 'button.primary', csharp: 'UixButtonStyles.For(UixButtonVariant.Primary, theme)', themed: true,
    idioms: ['CSS nesting (&:hover/&:active/&:disabled)', 'color-mix(in srgb) with white/black', 'linear-gradient(to bottom, ... 0%, ... 100%)', 'var(--uix-elevation-N) shadow tokens', 'transform: translateY(1px)', ':disabled'],
    markup: `<button class="k-cta">${BTN}</button>`, disable: disableProp,
    expected: (t) => buttonTarget(t, 'primary'),
    deviations: (t) => (hoverDarkens(C.parseHex(t.colors.primary), C.parseHex(t.colors['on-primary'])) ? {} : { 'hover.fillFrom': 'CSS hard-codes the darkening hover; C# lightens when on-primary is darker (HoverDarkens)', 'hover.fillTo': 'same' }),
  },
  {
    name: 'k-btn-sec', target: 'button.secondary', csharp: 'UixButtonStyles.For(UixButtonVariant.Secondary, theme)', themed: true,
    idioms: ['rgb(from var() r g b / calc(alpha * .6))', ':is(:hover, :focus-visible)', ':not(:disabled):active', '[disabled] attribute selector', 'translate: 0 1px', 'class name without a token word (sec)'],
    markup: `<button class="k-btn-sec">${BTN}</button>`, disable: disableProp,
    expected: (t) => buttonTarget(t, 'secondary'),
  },
  {
    name: 'k-btn-line', target: 'button.outline', csharp: 'UixButtonStyles.For(UixButtonVariant.Outline, theme)', themed: true,
    idioms: ['border: thin solid', 'hover rule inside @media (hover: hover)', 'disabled rule inside @layer', 'translate property', 'color-mix(... 90%, #fff)'],
    markup: `<button class="k-btn-line">${BTN}</button>`, disable: disableProp,
    expected: (t) => buttonTarget(t, 'outline'),
  },
  {
    name: 'k-ghost', target: 'button.ghost', csharp: 'UixButtonStyles.For(UixButtonVariant.Ghost, theme)', themed: true,
    idioms: ['parent-selector hover (.wrap:hover > .btn)', 'label text in a child span (color: inherit)', 'aria-disabled', 'active lift via position: relative; top: 1px', 'background: none'],
    markup: `<span class="k-ghost-wrap"><button class="k-ghost"><span class="k-ghost__label">${BTN}</span></button></span>`, select: '.k-ghost', disable: disableAria,
    expected: (t) => buttonTarget(t, 'ghost'),
  },
  {
    name: 'k-danger', target: 'button.danger', csharp: 'UixButtonStyles.For(UixButtonVariant.Danger, theme)', themed: false,
    idioms: ['hsl() literals (no tokens)', '3-stop gradient whose middle stop is the exact midpoint', 'linear-gradient(180deg, ...)', ':not(:disabled):hover', ':active:not(:disabled)', 'inset "pressed" box-shadow', 'literal hsl()/rgb() shadows', 'border-radius in rem'],
    markup: `<button class="k-danger">${BTN}</button>`, disable: disableProp,
    expected: (t) => buttonTarget(t, 'danger'),
  },
  {
    name: 'k-card', target: 'card', csharp: 'UixCardStyles.Card(theme, raised: false) (+ WithElevation(1, hoverLift: true))', themed: true,
    idioms: ['relative colour lighten: rgb(from var() calc(r + (255 - r) * .02) ... / alpha) on a translucent token', 'linear-gradient(0.5turn, ...)', 'background-color transparent + background-image', 'rgb(from var() r g b / 70%) border', 'transform: translate3d(0,-2px,0) hover lift', 'aria-disabled', 'child h4/p (inherit)'],
    markup: '<article class="k-card"><h4>Card title</h4><p>Body text for the check.</p></article>', disable: disableAria,
    expected: (t) => cardTarget(t, false),
    deviations: () => ({ 'active.offsetY': 'CSS :active implies :hover (lifted); C# Card Active = Normal', 'active.elevation': 'same', 'active.borderColor': 'same' }),
  },
  {
    name: 'k-sheet', target: 'card.raised', csharp: 'UixCardStyles.Card(theme, raised: true)', themed: true,
    idioms: ['rules inside @supports', 'border-color with 4 values', 'border-style/border-width longhands', ':where(:hover)', 'translate: 0 -2px', ':is([aria-disabled])', 'gradient without direction'],
    markup: '<article class="k-sheet"><h4>Raised card</h4><p>Body text for the check.</p></article>', disable: disableAria,
    expected: (t) => cardTarget(t, true),
    deviations: () => ({ 'active.offsetY': 'CSS :active implies :hover (lifted); C# Card Active = Normal', 'active.elevation': 'same', 'active.borderColor': 'same' }),
  },
  {
    name: 'k-input', target: 'input', csharp: 'UixFormStyles.Input(theme, invalid: false)', themed: true,
    idioms: ['<input> element', 'color-mix(in srgb, X 60%, transparent) well', ':focus-visible outline', ':disabled'],
    markup: '<input class="k-input" value="Text value">', disable: disableProp,
    expected: (t) => inputTarget(t, false),
  },
  {
    name: 'k-input-bad', target: 'input.invalid', csharp: 'UixFormStyles.Input(theme, invalid: true)', themed: true,
    idioms: ['[aria-invalid="true"] incl. its own :hover override', 'var(--uix-color-danger)'],
    markup: '<input class="k-input" aria-invalid="true" value="Bad value">', disable: disableProp,
    expected: (t) => inputTarget(t, true),
  },
  {
    name: 'k-check', target: 'checkbox', csharp: 'UixFormStyles.Checkbox(theme, isChecked: false)', themed: true,
    idioms: ['appearance: none checkbox', ':hover:not(:checked)', 'color-mix(... 70%, #fff) border'],
    markup: '<input type="checkbox" class="k-check">', disable: disableProp,
    expected: (t) => boxTarget(t, false, false),
  },
  {
    name: 'k-check-on', target: 'checkbox.checked', csharp: 'UixFormStyles.Checkbox(theme, isChecked: true)', themed: true,
    idioms: [':checked', '::after check mark drawn with border-right/border-bottom (border-top 0) + rotate', 'elevation var on :checked'],
    markup: '<input type="checkbox" class="k-check" checked>', disable: disableProp,
    expected: (t) => boxTarget(t, true, false),
  },
  {
    name: 'k-radio', target: 'radio', csharp: 'UixFormStyles.Radio(theme, isChecked: false)', themed: true,
    idioms: ['border-radius: 50%', 'appearance: none radio'],
    markup: '<input type="radio" class="k-radio">', disable: disableProp,
    expected: (t) => boxTarget(t, false, true),
  },
  {
    name: 'k-radio-on', target: 'radio.checked', csharp: 'UixFormStyles.Radio(theme, isChecked: true)', themed: true,
    idioms: ['checked dot as radial-gradient layer over a background colour (background shorthand, 2 layers)'],
    markup: '<input type="radio" class="k-radio" checked>', disable: disableProp,
    expected: (t) => boxTarget(t, true, true),
  },
  {
    name: 'k-switch', target: 'switch', csharp: 'UixFormStyles.Switch(theme, isChecked: false)', themed: true,
    idioms: ['role=switch button', '::before thumb with background', 'disabled fades the parent row (.row:has(.switch:disabled) { opacity })', '9999px radius'],
    markup: '<label class="k-switch-row"><button class="k-switch" role="switch" aria-checked="false"></button><span>Switch</span></label>', select: '.k-switch', disable: disableProp,
    expected: (t) => switchTarget(t, false),
  },
  {
    name: 'k-switch-on', target: 'switch.checked', csharp: 'UixFormStyles.Switch(theme, isChecked: true)', themed: true,
    idioms: ['[aria-checked="true"]', '::before translate', 'parent-row disabled opacity'],
    markup: '<label class="k-switch-row"><button class="k-switch" role="switch" aria-checked="true"></button><span>Switch</span></label>', select: '.k-switch', disable: disableProp,
    expected: (t) => switchTarget(t, true),
  },
  {
    name: 'k-thumb', target: 'slider', csharp: 'UixFormStyles.SliderThumb(theme)', themed: true,
    idioms: ['border: .125rem (rem)', 'border-radius: 50%', 'hover: halo ring (0 0 0 5px) as the FIRST box-shadow layer, elevation as the second'],
    markup: '<span class="k-thumb"></span>', disable: disableAria,
    expected: (t) => {
      const c = tok(t);
      const n = V({ ...solid(c.text), textColor: c['text-muted'], borderColor: c.primary, borderWidth: 2, radius: t.radii.full, elevation: 1 });
      return S4(n, n, n, { ...n, opacity: 0.5 });
    },
  },
  {
    name: 'k-label', target: 'label', csharp: 'UixFormStyles.Label(theme)', themed: true,
    idioms: ['disabled look driven by a SIBLING field: .field:has(:disabled) .label'],
    markup: '<div class="k-field"><label class="k-label">Label</label><input class="k-input" value="x"></div>', select: '.k-label',
    disable: (root) => { root.querySelector('input').disabled = true; },
    expected: (t) => textOnly(t),
  },
  {
    name: 'k-link', target: 'nav', csharp: 'UixSelectionStyles.Nav(theme)', themed: true,
    idioms: ['<a> link', 'hover text-decoration: underline', 'aria-disabled'],
    markup: '<a class="k-link" href="#x">Navigation link</a>', disable: disableAria,
    expected: (t) => textOnly(t),
    deviations: () => ({}),
  },
  {
    name: 'k-tag-ok', target: 'badge.success', csharp: 'UixFeedbackStyles.Badge(UixBadgeVariant.Success, theme)', themed: true,
    idioms: ['color-mix(in srgb, token 18%, transparent) fill / 45% border', 'color-mix(token 65%, white) text', '999px radius', 'child dot painted with background: currentColor'],
    markup: '<span class="k-tag k-tag--ok"><i class="k-tag__dot"></i>Success</span>', disable: disableAria,
    expected: (t) => badgeTarget(t, 'success'),
  },
  {
    name: 'k-count', target: 'badge.count', csharp: 'UixFeedbackStyles.Badge(UixBadgeVariant.Count, theme)', themed: true,
    idioms: ['spread-only ring box-shadow 0 0 0 2px (count ring)', 'min-width pill'],
    markup: '<span class="k-count">3</span>', disable: disableAria,
    expected: (t) => badgeTarget(t, 'count'),
  },
  {
    name: 'k-notice', target: 'alert.warning', csharp: 'UixFeedbackStyles.Alert(UixFeedbackTone.Warning, callout: false, theme)', themed: true,
    idioms: ['color-mix(in srgb, translucent surface 89%, tone) (premultiplied mixing)', 'tone 45% border', 'child SVG icon in its own colour'],
    markup: '<div class="k-notice"><svg class="k-notice__icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M12 3 2 21h20L12 3z"/><path d="M12 10v5M12 18h.01"/></svg><span>Warning: something needs attention.</span></div>',
    disable: noDisable,
    expected: (t) => alertTarget(t, false),
  },
  {
    name: 'k-callout', target: 'callout.info', csharp: 'UixFeedbackStyles.Alert(UixFeedbackTone.Info, callout: true, theme)', themed: true,
    idioms: ['border-left: 3px accent only (per-side border)', 'rgb(from var() r g b / 7%) wash'],
    markup: '<div class="k-callout">An informational callout with an accent bar.</div>', disable: noDisable,
    expected: (t) => alertTarget(t, true),
  },
  {
    name: 'k-pill', target: 'chip', csharp: 'UixFeedbackStyles.Chip(theme, selected: false)', themed: true,
    idioms: ['custom property border (--k-pill-border) re-mixed on hover', 'BEM state class .k-pill--disabled (designer\'s own disabled class)'],
    markup: '<span class="k-pill">Chip</span>', disable: (root, el) => el.classList.add('k-pill--disabled'),
    expected: (t) => chipTarget(t, false),
  },
  {
    name: 'k-pill-on', target: 'chip.selected', csharp: 'UixFeedbackStyles.Chip(theme, selected: true)', themed: true,
    idioms: ['[aria-pressed="true"]', 'color-mix(in OKLAB, ...) fill', 'color-mix(in srgb, border 40%, accent)', 'BEM disabled class'],
    markup: '<span class="k-pill" aria-pressed="true">Chip</span>', disable: (root, el) => el.classList.add('k-pill--disabled'),
    expected: (t) => chipTarget(t, true),
  },
  {
    name: 'k-group', target: 'panel', csharp: 'UixFeedbackStyles.Panel(theme)', themed: true,
    idioms: ['<fieldset> with :disabled', 'rgb(from var() r g b / 55%) fill, / .7 border'],
    markup: '<fieldset class="k-group">Grouped settings region</fieldset>', disable: disableProp,
    expected: (t) => panelTarget(t),
  },
  {
    name: 'k-tip', target: 'none', csharp: 'UixFeedbackStyles.Tooltip(theme) (UixTooltip, custom-drawn)', themed: true,
    idioms: ['filter: drop-shadow() instead of box-shadow', '::after arrow made of borders'],
    markup: '<span class="k-tip">Tooltip text</span>', disable: noDisable,
    expected: (t) => { const c = tok(t); return uniform(V({ ...solid(c['surface-raised']), textColor: c.text, borderColor: c.border, borderWidth: 1, radius: t.radii.sm, elevation: 2 })); },
  },
  {
    name: 'k-menu', target: 'none', csharp: 'UixSelectionStyles.Popover(theme) (UixMenuPanel / popups, custom-drawn)', themed: true,
    idioms: ['NO border: a 0 0 0 1px ring box-shadow as the border, then the elevation shadow', 'linear-gradient(to top, ...) with reversed stops', 'muted shortcut text in child spans'],
    markup: '<div class="k-menu"><div class="k-menu__row"><span>Copy</span><span class="k-menu__key">Ctrl+C</span></div><div class="k-menu__row"><span>Paste</span><span class="k-menu__key">Ctrl+V</span></div></div>',
    disable: noDisable,
    expected: (t) => uniform(raisedSurface(t, t.radii.md, 3)),
  },
  {
    name: 'k-tab', target: 'none', csharp: 'UixNavigationStyles.TabItem(theme) (UixTabs underline tab: HoverFill + per-corner radii (sm, sm, 0, 0))', themed: true,
    idioms: ['per-corner radius (top corners only)', 'hover fill rgb(from var() r g b / 50%) + text colour change', ':disabled'],
    markup: '<button class="k-tab" style="display:inline-flex;align-items:center">Overview</button>', disable: disableProp,
    expected: (t) => tabTarget(t, false),
  },
  {
    name: 'k-tab-on', target: 'none', csharp: 'UixTabs (Underline variant) selected tab (indicator drawn separately)', themed: true,
    idioms: ['underline as a hard-stop gradient: linear-gradient(transparent calc(100% - 2px), accent 0)'],
    markup: '<button class="k-tab" aria-selected="true" style="display:inline-flex;align-items:center">Overview</button>', disable: disableProp,
    expected: (t) => tabTarget(t, true),
  },
  {
    name: 'k-tab-boxed', target: 'none', csharp: 'UixTabs (Pill/Vertical-like selected tab: raised fill; indicator drawn separately)', themed: true,
    idioms: ['opaque hard-stop gradient: linear-gradient(var(--raised) calc(100% - 2px), var(--accent) 0)'],
    markup: '<button class="k-tab k-tab--boxed" aria-selected="true" style="display:inline-flex;align-items:center">Overview</button>', disable: disableProp,
    expected: (t) => { const c = tok(t); const n = V({ ...solid(c['surface-raised']), textColor: c.text, radius: [t.radii.sm, t.radii.sm, 0, 0] }); return S4(n, n, n, { ...n, opacity: 0.5 }); },
    deviations: () => ({ 'hover.fillFrom': 'CSS hover rule (raised 50%) sits under the selected gradient', 'hover.fillTo': 'same' }),
  },
  {
    name: 'k-seg', target: 'none', csharp: 'UixNavigationStyles.Track(theme) (pill tabs / segmented control track)', themed: true,
    idioms: ['border-radius: calc(var(--uix-radius-md) + 3px)', 'rgb(from var() r g b / 70%)', 'selected segment painted by a child element'],
    markup: '<div class="k-seg"><span class="k-seg__item k-seg__item--on">Day</span><span class="k-seg__item">Week</span></div>', disable: noDisable,
    expected: (t) => { const c = tok(t); return uniform(V({ ...solid(C.withAlpha(c.background, c.background.a * 0.7)), borderColor: C.withAlpha(c.border, c.border.a * 0.7), borderWidth: 1, radius: t.radii.md + 3 })); },
  },
  {
    name: 'k-scroll-thumb', target: 'none', csharp: 'UixLegacyStyles.ScrollbarThumb(theme, hover) (UixScrollbar, pill)', themed: true,
    idioms: [':hover rule in a constructable stylesheet (document.adoptedStyleSheets)', '999px radius'],
    markup: '<div class="k-scroll"><div class="k-scroll__thumb"></div></div>', select: '.k-scroll__thumb', disable: noDisable, ignore: ['textColor'],
    expected: (t) => { const c = tok(t); const n = V({ ...solid(c.border), radius: t.radii.full }); const h = { ...n, ...solid(C.lighten(c.border, 0.18)) }; return S4(n, h, h, n); },
  },
  {
    name: 'k-ornate', target: 'button.ornate.adventure', csharp: 'UixOrnateButtonStyles.For(UixOrnatePalette.Adventure)', themed: false,
    idioms: ['border-image gradient frame over a transparent border', 'outline + negative outline-offset as inner line', 'clip-path chamfer', 'filter: brightness() hover / active', 'text-transform uppercase + text-shadow', 'literal rgba() shadows', 'translate lift'],
    markup: '<button class="k-ornate">Adventure</button>', disable: disableProp,
    expected: () => ornateTarget(),
  },
  {
    name: 'k-slot', target: 'none', csharp: 'UixSlotStyles.Resolve(theme, Normal / Hover) (UixItemSlotGrid, custom-drawn)', themed: true,
    idioms: ['relative colour around color-mix: rgb(from color-mix(...) r g b / .85)', 'transition: border-color .4s !important (author !important vs the capture freeze)'],
    markup: '<div class="k-slot"></div>', disable: noDisable, ignore: ['textColor'],
    expected: (t) => slotTarget(t),
  },
  {
    name: 'k-meter', target: 'none', csharp: 'UixStatbarStyles.Track(theme) (UixStatbar)', themed: true,
    idioms: ['border from the shadow token: rgb(from var(--uix-color-shadow) r g b / calc(alpha * .75))'],
    markup: '<div class="k-meter"></div>', disable: noDisable, ignore: ['textColor'],
    expected: (t) => { const c = tok(t); return uniform(V({ ...solid(fade(c.background, 0.78)), borderColor: fade(c.shadow, 0.75), borderWidth: 1, radius: t.radii.sm })); },
  },
  {
    name: 'k-meter-fill', target: 'none', csharp: 'UixStatbarStyles.Fill(theme, BarColor(Health)) (UixStatbar)', themed: true,
    idioms: ['linear-gradient(in oklch, ...) interpolation', 'color-mix stops', 'border-radius: calc(var(--uix-radius-sm) - 1px)'],
    markup: '<div class="k-meter__fill"></div>', disable: noDisable, ignore: ['textColor'],
    expected: (t) => { const c = tok(t); const bar = C.withAlpha(c.danger, 1); return uniform(V({ ...grad(C.lighten(bar, 0.3), C.darken(bar, 0.2)), radius: Math.max(0, t.radii.sm - 1) })); },
  },
  {
    name: 'k-meter-sized', target: 'none', csharp: 'UixStatbarStyles.Track(theme) + Fill(theme, danger) (two shapes in C#)', themed: true,
    idioms: ['background shorthand: gradient layer with position / background-size 64% 100% / no-repeat over a colour layer'],
    markup: '<div class="k-meter k-meter--sized"></div>', disable: noDisable, ignore: ['textColor'],
    expected: (t) => { const c = tok(t); return uniform(V({ ...solid(fade(c.background, 0.78)), borderColor: fade(c.shadow, 0.75), borderWidth: 1, radius: t.radii.sm })); },
  },
  {
    name: 'k-hud', target: 'none', csharp: 'UixHudPanelStyles.Panel(theme, Default) (UixHudPanel; registered class is "panel" but BuildStyles overrides)', themed: true,
    idioms: ['rgb(from translucent token r g b / calc(alpha * .82))', 'backdrop-filter: blur()'],
    markup: '<div class="k-hud">HUD overlay text</div>', disable: noDisable,
    expected: (t) => { const c = tok(t); return uniform(V({ ...solid(fade(c.surface, 0.82)), textColor: c.text, borderColor: fade(c.border, 0.75), borderWidth: 1, radius: t.radii.md, elevation: 2 })); },
  },
  {
    name: 'k-kbd', target: 'none', csharp: 'UixKeyHintStyles.Chip(theme) (+2px bottom border drawn by UixKeyHint)', themed: true,
    idioms: ['<kbd>', 'border-bottom-width: 2px (per-side width)', 'rgb(from var() r g b / 90%)'],
    markup: '<kbd class="k-kbd">E</kbd>', disable: noDisable,
    expected: (t) => { const c = tok(t); return uniform(V({ ...solid(fade(c['surface-raised'], 0.9)), textColor: c.text, borderColor: c.border, borderWidth: 1, radius: t.radii.sm })); },
  },
  {
    name: 'k-answer', target: 'button.ghost', csharp: 'UixAnswerButton (base class button.ghost)', themed: true,
    idioms: ['number prefix in a muted child span (own colour)', 'transform translateY(1px) active', 'left-aligned full-width button'],
    markup: '<button class="k-answer"><span class="k-answer__n">1.</span><span>An answer option</span></button>', disable: disableProp,
    expected: (t) => buttonTarget(t, 'ghost'),
  },
];

// ---------------------------------------------------------------------------------------------
// Page
// ---------------------------------------------------------------------------------------------

async function loadTheme(id) {
  const fetchText = async (url) => {
    const res = await fetch(url, { cache: 'no-store' });
    if (!res.ok) throw new Error(`${url}: HTTP ${res.status}`);
    return res.text();
  };
  const defaultTheme = parseTheme(await fetchText('../theme.default.json'), BUILTIN_DEFAULT);
  const preset = PRESETS.find((p) => p.id === id);
  if (!preset) throw new Error(`Unknown preset '${id}'.`);
  return preset.id === 'default' ? defaultTheme : parseTheme(await fetchText(`../${preset.file}`), defaultTheme);
}

function fromHtml(html) {
  const t = document.createElement('template');
  t.innerHTML = html.trim();
  return t.content.firstElementChild;
}

const pick = (root, r) => (r.select ? root.querySelector(r.select) : root);

const ROOT_LAYOUT = [
  'display', 'flex-direction', 'align-items', 'justify-content', 'row-gap', 'column-gap',
  'padding-top', 'padding-right', 'padding-bottom', 'padding-left',
  'font-family', 'font-size', 'font-weight', 'font-style', 'line-height', 'letter-spacing', 'white-space', 'text-align',
  'text-transform', 'font-variant-caps', 'vertical-align',
];
// Child properties NOT copied into the re-render (look; the C# class draws the content in TextColor only).
const CHILD_LOOK = /^(color|background|border-.*-color|border-color|box-shadow|text-shadow|filter|backdrop-filter|opacity|outline|text-decoration|-webkit-text-fill-color|-webkit-text-stroke|caret-color|fill|stroke|mask|-webkit-mask|clip-path|mix-blend-mode|transition|animation|accent-color|column-rule-color|text-emphasis-color)/;

/** The exported look only: a div with the element's box / typography and specToCss(spec); children in TextColor. */
function rerender(orig, spec, theme, box) {
  const cs = getComputedStyle(orig);
  const div = document.createElement('div');
  if (orig instanceof HTMLInputElement) {
    if (!['checkbox', 'radio'].includes(orig.type)) div.textContent = orig.value;
  } else {
    for (const child of orig.childNodes) div.appendChild(cloneChild(child));
  }
  for (const p of ROOT_LAYOUT) div.style.setProperty(p, cs.getPropertyValue(p));
  if (orig instanceof HTMLInputElement && div.textContent) { div.style.display = 'flex'; div.style.alignItems = 'center'; }
  div.style.boxSizing = 'border-box';
  div.style.width = `${box.width}px`;
  div.style.height = `${box.height}px`;
  div.style.overflow = 'hidden';
  const css = specToCss(spec, theme);
  Object.assign(div.style, { background: css.background, border: css.border, color: css.color, borderRadius: css.borderRadius, boxShadow: css.boxShadow, translate: css.translate, opacity: css.opacity });
  return div;
}

function cloneChild(node) {
  if (node.nodeType !== Node.ELEMENT_NODE) return node.cloneNode(true);
  const clone = node.cloneNode(false);
  clone.removeAttribute('class');
  clone.removeAttribute('id');
  const cs = getComputedStyle(node);
  for (let i = 0; i < cs.length; i++) {
    const p = cs[i];
    if (CHILD_LOOK.test(p)) continue;
    clone.style.setProperty(p, cs.getPropertyValue(p));
  }
  clone.style.color = 'inherit';
  clone.style.borderColor = 'transparent';
  clone.style.background = 'none';
  for (const c of node.childNodes) clone.appendChild(cloneChild(c));
  return clone;
}

// ---- field compare ----

const byte = (v) => Math.round(Math.min(1, Math.max(0, v)) * 255);
function colorDelta(a, b) {
  if (a.a <= 0.002 && b.a <= 0.002) return 0;
  return Math.max(Math.abs(byte(a.r) - byte(b.r)), Math.abs(byte(a.g) - byte(b.g)), Math.abs(byte(a.b) - byte(b.b)), Math.abs(byte(a.a) - byte(b.a)));
}

function evalSpec(spec, theme) {
  const ev = (e) => evalColorExpression(e, theme);
  const from = spec[STYLE_KEYS.fill] ?? spec[STYLE_FIELDS.fillFrom];
  const to = spec[STYLE_KEYS.fill] ?? spec[STYLE_FIELDS.fillTo];
  const r = spec[STYLE_FIELDS.radius];
  return {
    fillFrom: ev(from), fillTo: ev(to), angle: spec[STYLE_FIELDS.gradientAngle],
    borderColor: ev(spec[STYLE_FIELDS.borderColor]), borderWidth: spec[STYLE_FIELDS.borderWidth],
    textColor: ev(spec[STYLE_FIELDS.textColor] ?? 'transparent'), // omitted = new UixVisual() default (no base class here)
    radius: typeof r === 'number' ? r : r === 'none' ? 0 : theme.radii[r], radiusRaw: r,
    elevation: spec[STYLE_FIELDS.elevation], offsetY: spec[STYLE_FIELDS.offsetY], opacity: spec[STYLE_FIELDS.opacity],
  };
}

/** Field differences between an exported state and a C# target: [{ field, got, want, delta, near }]. */
function compareFields(spec, exp, theme, box, ignore = []) {
  const got = evalSpec(spec, theme);
  const out = [];
  const add = (field, g, w, delta, near = false) => { if (!ignore.includes(field)) out.push({ field, got: g, want: w, delta, near }); };
  // Fill: a gradient and its 180deg-turned twin with swapped stops paint the same.
  let gf = got.fillFrom;
  let gt = got.fillTo;
  const solidGot = colorDelta(gf, gt) === 0;
  const solidExp = colorDelta(exp.fillFrom, exp.fillTo) === 0;
  if (!solidGot && !solidExp && Math.abs(Math.abs(got.angle - exp.angle) - 180) < 0.5) [gf, gt] = [gt, gf];
  for (const [k, g, w] of [['fillFrom', gf, exp.fillFrom], ['fillTo', gt, exp.fillTo]]) {
    const d = colorDelta(g, w);
    if (d > 1) add(k, C.toHex(g), C.toHex(w), d, d <= 3);
  }
  if (!solidGot && !solidExp) {
    const da = Math.abs(got.angle - exp.angle) % 180;
    if (Math.min(da, 180 - da) > 0.5) add('angle', got.angle, exp.angle, da);
  }
  if (got.borderWidth > 0 || exp.borderWidth > 0) {
    const d = colorDelta(got.borderColor, exp.borderColor);
    if (d > 1) add('borderColor', C.toHex(got.borderColor), C.toHex(exp.borderColor), d, d <= 3);
  }
  if (Math.abs(got.borderWidth - exp.borderWidth) > 0.01) add('borderWidth', got.borderWidth, exp.borderWidth, Math.abs(got.borderWidth - exp.borderWidth));
  if (exp.textColor) {
    const d = colorDelta(got.textColor, exp.textColor);
    if (d > 1) add('textColor', C.toHex(got.textColor), C.toHex(exp.textColor), d, d <= 3);
  }
  const pillMin = Math.min(box.width, box.height) / 2 - 0.01;
  const radiusEq = (a, b) => Math.abs(a - b) < 0.01 || (a >= pillMin && b >= pillMin);
  if (Array.isArray(exp.radius)) {
    if (!exp.radius.every((x) => radiusEq(got.radius, x))) add('radius', JSON.stringify(got.radiusRaw), `per-corner ${exp.radius.join('/')}`, null);
  } else if (!radiusEq(got.radius, exp.radius)) add('radius', `${JSON.stringify(got.radiusRaw)} (${got.radius}px)`, exp.radius, Math.abs(got.radius - exp.radius));
  for (const [k, tol] of [['elevation', 0.05], ['offsetY', 0.01], ['opacity', 0.01]]) {
    if (Math.abs(got[k] - exp[k]) > tol) add(k, got[k], exp[k], Math.abs(got[k] - exp[k]));
  }
  return out;
}

function deviationFor(r, theme, state, field) {
  const dev = r.deviations ? r.deviations(theme) : {};
  return dev[`${state}.${field}`] ?? dev[`*.${field}`] ?? null;
}

// ---- build ----

const params = new URLSearchParams(location.search);
const themeId = params.get('theme') ?? 'default';
const state = { theme: null, items: [], pairs: [] };

function installAdoptedSheet() {
  // The designer's CSS-in-JS / web-component style: a constructable stylesheet holding the thumb's :hover rule.
  const sheet = new CSSStyleSheet();
  sheet.replaceSync('.k-scroll__thumb:hover { background: color-mix(in srgb, var(--k-line) 82%, white); }');
  document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet];
}

async function build() {
  const theme = await loadTheme(themeId);
  state.theme = theme;
  applyTheme(theme);
  installAdoptedSheet();
  await document.fonts.ready;

  const list = RECREATIONS.filter((r) => themeId === 'default' || r.themed);
  const source = document.getElementById('rc-source');
  const grid = document.getElementById('rc-grid');
  grid.innerHTML = `<span></span>${STATES.map((s) => `<span class="rc-colhead">${s} (original | re-render)</span>`).join('')}`;

  const roots = list.map((r) => source.appendChild(fromHtml(r.markup)));
  void source.offsetWidth;
  await document.fonts.ready;

  for (const [i, r] of list.entries()) {
    const el = pick(roots[i], r);
    const item = { name: r.name, target: r.target, csharp: r.csharp, themed: r.themed, idioms: r.idioms, error: null, doc: null, text: null, element: null };
    state.items.push(item);
    const label = document.createElement('span');
    label.className = 'rc-label';
    label.textContent = `${r.name} → ${r.target}`;
    grid.appendChild(label);
    let doc;
    try {
      doc = exportElementStyle(el, theme, { name: r.name }).doc;
      item.doc = doc;
      item.text = serializeStyleDocument(doc);
      item.element = doc.source.element;
    } catch (err) {
      item.error = `exportElementStyle threw: ${err.message}`;
      console.error(err);
    }
    const box = el.getBoundingClientRect();
    item.box = { width: box.width, height: box.height };
    const exp = r.expected(theme);
    for (const st of STATES) {
      const pair = document.createElement('div');
      pair.className = 'rc-pair';
      const cellA = document.createElement('div');
      const cellB = document.createElement('div');
      const rootA = fromHtml(r.markup);
      cellA.appendChild(rootA);
      for (const c of [cellA, cellB]) {
        c.className = 'rc-cell';
        c.style.width = `${Math.ceil(Math.max(box.width, roots[i].getBoundingClientRect().width)) + 2 * MARGIN}px`;
        c.style.height = `${Math.ceil(Math.max(box.height, roots[i].getBoundingClientRect().height)) + 2 * MARGIN}px`;
      }
      pair.append(cellA, cellB);
      grid.appendChild(pair);
      const elA = pick(rootA, r);
      if (st === 'hover' || st === 'active') {
        for (let n = elA; n && n !== cellA; n = n.parentElement) n.dataset.rcForce = st === 'active' ? 'hover active' : 'hover';
      } else if (st === 'disabled') r.disable(rootA, elA);
      const p = { name: r.name, state: st, cellA, cellB, losses: [], fields: [], deviations: [], rerenderError: null };
      if (doc) {
        const a = elA.getBoundingClientRect();
        const ca = cellA.getBoundingClientRect();
        try {
          const div = rerender(elA, doc.states[st], theme, a);
          div.style.position = 'absolute';
          div.style.left = `${a.left - ca.left}px`;
          div.style.top = `${a.top - ca.top}px`;
          div.style.margin = '0';
          cellB.appendChild(div);
        } catch (err) {
          p.rerenderError = `specToCss/re-render threw: ${err.message}`;
        }
        p.losses = doc.report.filter((x) => x.kind !== 'info' && (x.states.length === 0 || x.states.includes(st))).map((x) => `${x.kind} ${x.property}: ${x.message}`);
        p.infos = doc.report.filter((x) => x.kind === 'info' && (x.states.length === 0 || x.states.includes(st))).map((x) => `${x.property}: ${x.message}`);
        try {
          for (const f of compareFields(doc.states[st], exp[st], theme, box, r.ignore)) {
            const dev = deviationFor(r, theme, st, f.field);
            (dev ? p.deviations : p.fields).push({ ...f, ...(dev ? { reason: dev } : {}) });
          }
        } catch (err) {
          p.fields.push({ field: 'evaluate', got: err.message, want: '', delta: null });
        }
        p.spec = doc.states[st];
      }
      state.pairs.push(p);
    }
  }
  document.getElementById('rc-head').textContent = `Theme "${theme.name}" (preset ${themeId}), ${list.length} recreations. Left: designer CSS (hover/active forced by CDP, disabled by the real mechanism); right: specToCss(exported state).`;
}

// ---- results ----

function loadImage(url) {
  return new Promise((resolve, reject) => {
    const img = new Image();
    img.onload = () => resolve(img);
    img.onerror = () => reject(new Error('screenshot decode failed'));
    img.src = url;
  });
}
const docRect = (el) => {
  const r = el.getBoundingClientRect();
  return { x: Math.round(r.left + scrollX), y: Math.round(r.top + scrollY), w: Math.round(r.width), h: Math.round(r.height) };
};

async function diff(pngDataUrl, composites = []) {
  const img = await loadImage(pngDataUrl);
  const canvas = document.createElement('canvas');
  canvas.width = img.naturalWidth;
  canvas.height = img.naturalHeight;
  const ctx = canvas.getContext('2d', { willReadFrequently: true });
  ctx.drawImage(img, 0, 0);
  const results = [];
  const images = {};
  for (const p of state.pairs) {
    const a = docRect(p.cellA);
    const b = docRect(p.cellB);
    const w = Math.min(a.w, b.w);
    const h = Math.min(a.h, b.h);
    const da = ctx.getImageData(a.x, a.y, w, h).data;
    const db = ctx.getImageData(b.x, b.y, w, h).data;
    let max = 0; let over = 0;
    const heat = new Uint8ClampedArray(da.length);
    for (let i = 0; i < da.length; i += 4) {
      const d = Math.max(Math.abs(da[i] - db[i]), Math.abs(da[i + 1] - db[i + 1]), Math.abs(da[i + 2] - db[i + 2]));
      if (d > max) max = d;
      if (d > TOLERANCE) over++;
      const v = Math.min(255, d * 8);
      heat[i] = v; heat[i + 1] = d > TOLERANCE ? 0 : v; heat[i + 2] = d > TOLERANCE ? 0 : v; heat[i + 3] = 255;
    }
    const key = `${p.name}/${p.state}`;
    results.push({
      name: p.name, state: p.state, width: w, height: h, maxDiff: max, pctOverTol: +(100 * over / (w * h)).toFixed(3),
      losses: p.losses, infos: p.infos ?? [], fields: p.fields, deviations: p.deviations, rerenderError: p.rerenderError, spec: p.spec,
    });
    if (composites.includes(key)) {
      const out = document.createElement('canvas');
      out.width = w * 3;
      out.height = h;
      const o = out.getContext('2d');
      o.putImageData(new ImageData(da.slice(), w, h), 0, 0);
      o.putImageData(new ImageData(db.slice(), w, h), w, 0);
      o.putImageData(new ImageData(heat, w, h), 2 * w, 0);
      images[key] = out.toDataURL('image/png');
    }
  }
  return { results, images };
}

/** Portability: the default-preset documents evaluated under this preset vs the C# targets for this preset. */
function portability(defaultDocs) {
  const out = [];
  const theme = state.theme;
  for (const r of RECREATIONS.filter((x) => x.themed)) {
    const doc = defaultDocs[r.name];
    const own = state.items.find((i) => i.name === r.name)?.doc;
    if (!doc || !own) continue;
    const exp = r.expected(theme);
    const box = state.items.find((i) => i.name === r.name).box;
    for (const st of STATES) {
      let ownDiffs = [];
      let diffs = [];
      try {
        ownDiffs = compareFields(own.states[st], exp[st], theme, box, r.ignore).map((f) => f.field);
        diffs = compareFields(doc.states[st], exp[st], theme, box, r.ignore).filter((f) => !ownDiffs.includes(f.field) && !deviationFor(r, theme, st, f.field));
      } catch (err) {
        diffs = [{ field: 'evaluate', got: err.message }];
      }
      if (diffs.length) out.push({ name: r.name, state: st, diffs, defaultSpec: doc.states[st], ownSpec: own.states[st] });
    }
  }
  return out;
}

window.rc = {
  themeId,
  get themeName() { return state.theme?.name; },
  ready: build().then(() => true, (err) => { document.getElementById('rc-head').textContent = `Failed: ${err.message}`; console.error(err); throw err; }),
  items: () => state.items.map(({ doc, ...rest }) => rest),
  docs: () => Object.fromEntries(state.items.filter((i) => i.doc).map((i) => [i.name, i.doc])),
  diff,
  portability,
  pairKeys: () => state.pairs.map((p) => `${p.name}/${p.state}`),
  hoverMedia: () => matchMedia('(hover: hover)').matches,
  pageHeight: () => Math.ceil(document.documentElement.scrollHeight),
  pageWidth: () => Math.ceil(document.documentElement.scrollWidth),
};
