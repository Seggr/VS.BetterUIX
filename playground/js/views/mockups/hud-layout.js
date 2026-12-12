// HUD layout proposal: block / entity info above the temporal gear, tool-mode icon at the crosshair. Default export:
// array of specs (one interactive card); `export const css` = this batch's styles (prefix bil-).
//
// Vanilla geometry (VintagestoryLib 1.22.7, decompiled), all unscaled units (GuiElement.scaled = x GUI scale):
// - HudElementBlockAndEntityInfo.ComposeBlockInfoHud: AutosizedMainDialog CenterTop + DialogToScreenPadding (10); title
//   500 x 24, rich text 10 below it (width = min(500, MaxLineWidth)), game overlay with padding 5. No height limit.
// - HudHotbar.OnRenderGUI: tool-mode icon = 38 x 38 at (FrameWidth / 2 + 200, 8), drawn over a 0.5-black rounded square
//   (toolModeBgTexture); only while the active slot's collectible returns tool modes (OnCheckToolMode, every 100 ms).
// - HudHotbar.renderGear: gear texture ceil(85 * scale) + 10 square, top = (H - 80 + 15) - 0.55 * texture, centred
//   (x - 1); the shader shades it below the hotbar top, so only the upper part shows between the health and satiety bars.
// - HudHotbar "iteminfoHover" (held-item name on slot switch, 3.5 s): 400 wide, CenterBottom -150 of the 850 x 80 hotbar
//   dialog; BetterUIX's popup (UixHotbarLayout.PopupRect) puts its box 74 above the slot panel (same lane), padding 10 / 4,
//   tooltip look (UixHotbarStyles.Popup = tooltip class).
// Everything below is laid out in an effective screen of (frame / GUI scale) units and zoomed by the GUI scale, so the
// whole HUD sizes with it. Geometry constants come from HUD_PLACEMENT (interfaces.js, synced with C# UixHudPlacement, the
// built "Proposed" + "Bottom fixed" + "Name beside the gear" layout); the other anchor / avoid modes stay mockup-only.

import * as K from './kit.js';
import { slider as sliderHtml, sw } from '../_html.js';
import { HUD_PLACEMENT as P, HUD_TOOL_MODE_CLASS } from '../../interfaces.js';

const { rect, anchor, hud, statbar, overlay, esc } = K;

// ---------- sample data ----------

const CHISEL = { name: 'Copper chisel', icon: 'edit' };
const HOTBAR = [['pickaxe', 1, 0.75], ['axe', 1, 0.9], [CHISEL, 1, 0.8], ['bread', 4], ['firewood', 24], ['cobble', 48], ['knife', 1, 0.4], null, ['stick', 16], ['flint', 7]];
const BACKPACK = [['basket', 1], ['basket', 1], null, null];
/** Stand-in glyph of the chisel's current mode (vanilla: the SkillItem texture of the active mode). */
const MODE_GLYPH = 'table';

const CONTENT = {
  short: { label: 'Short', title: 'Water crowfoot', lines: [] },
  medium: { label: 'Medium', title: 'Native copper ore', lines: ['Requires tool tier 2 (Copper) to break', 'Drops native copper nuggets', 'Mining speed (copper pickaxe): 3.2x'] },
  chest: {
    label: 'Tall: chest', title: 'Wooden chest',
    lines: ['Contents:', '24x Firewood', '48x Granite cobblestone', '12x Torch', '7x Flint', '16x Stick', '4x Spelt bread', '1x Copper pickaxe',
      '10x Charcoal', '3x Bone', '20x Dry grass', '6x Carrot', '9x Blueberry', '14x Native copper nugget', '5x Copper ingot', '4x Spelt flour', '2x Linen shirt'],
  },
  crop: {
    label: 'Tall: crop', title: 'Spelt (crop)',
    lines: ['Stage: 6 / 9', 'Ripe in about 3 days', 'Farmland: medium fertility', 'Nutrients: N 48 %, P 72 %, K 33 %', 'Moisture: 82 %',
      'Slowly losing nitrogen', 'Required temperature: 5 to 35°C', 'Cold damage below -5°C', 'Heat damage above 40°C', 'Weeds: none',
      'Harvest yield: 2-4 Spelt grain', 'Next crop bonus: phosphorus', 'Greenhouse: +5°C'],
  },
};

const SCREENS = { '1280': { w: 1280, h: 720 }, '1920': { w: 1920, h: 1080 }, '1024': { w: 1024, h: 576 } };

const DEFAULTS = {
  layout: 'proposed', // vanilla | proposed | both
  content: 'medium',
  screen: '1280',
  avoid: 'beside', // stack | beside | none
  anchor: 'bottom', // bottom (panel bottom at the limit) | namelow (name = bottom row) | name (name line fixed at the top)
  heldName: true,
  modeIcon: true,
  guides: true,
  iconX: P.toolModeIconOffsetX,
  iconY: P.toolModeIconOffsetY,
  iconSize: P.toolModeIconSize,
  clearance: P.crosshairClearance,
  gap: P.gap,
  lift: P.liftFactor, // x the name-only panel height (MIN_PANEL)
  extraRows: 0, // stacked status-bar rows above health / satiety
  cap: P.heightCap,
  scale: 1,
};

// ---------- geometry (effective screen units) ----------

/** Crosshair half size (mk-hud__crosshair is 14 square). */
const CROSSHAIR_HALF = P.crosshairHalf;
/** Vanilla tool-mode icon: 38 square at (W / 2 + 200, 8). */
const VANILLA_MODE = { dx: P.vanillaToolModeOffsetX, y: P.vanillaToolModeY, size: P.vanillaToolModeSize };
/** Smallest useful info panel: the 24 high title row + padding 6 + border 1 (mk-info), i.e. the name line alone (38). */
const MIN_PANEL = P.nameOnlyPanelHeight;
/** BetterUIX held-item popup: 74 above the slot panel, padding 10 / 4 (UixHotbarLayout.PopupGap / PopupPadding*). */
const POPUP = { gap: 74, padX: 10, padY: 4 };
/**
 * Status bars (HudStatbar.ComposeGuis, decompiled 1.22.7): health LeftTop +5 and satiety RightTop (-1, +5) of the 850 x 100
 * box, 10 high; oxygen LeftTop -15, i.e. one row (20) above health, hidden while full. Vanilla has no armour or body
 * temperature bar. Extra rows: row 1 = the oxygen slot (exact), rows 2-3 = GUESSED modded bars at the same 20 pitch,
 * alternating sides (row 2 right above satiety, row 3 left above oxygen).
 */
const BAR_ROW_PITCH = 20;
const EXTRA_ROWS = [
  { side: 'left', color: 'oxygen', label: 'oxygen (vanilla slot)' },
  { side: 'right', color: 'xp', label: 'modded bar (guess)' },
  { side: 'left', color: 'color-mix(in srgb, var(--uix-color-text-muted) 60%, var(--uix-color-focus-ring))', label: 'modded bar (guess)' },
];
/** Gap between the moved held-item name and the gear / health bar ("beside" mode). */
const BESIDE_GAP = P.heldNameGap;
/** Half of the widest info panel (mk-info max-width 516). */
const INFO_HALF_MAX = P.infoPanelHalfMaxWidth;

function geometry(screen, s, extraRows = 0) {
  const H = screen.h;
  const W = screen.w;
  const bar = anchor('CenterBottom', 850, 80, 0, 5, screen); // HudHotbar dialogBounds
  const panelTop = bar.y + 10 - 6; // K.hotbar slot panel top
  const box = anchor('CenterBottom', 850, 100, 0, 5, screen); // HudStatbar
  const bw = 850 * 0.41;
  const pad = P.vanillaGearTexturePadding; // device px, not scaled
  const tex = (Math.ceil(P.vanillaGearSize * s) + 2 * pad) / s; // gear texture, back to unscaled
  const gearTop = H - P.vanillaHotbarHeight + P.vanillaHotbarShadeOffset - P.vanillaGearAboveShade * tex + pad / s; // visible disc top
  const gearSize = Math.ceil(P.vanillaGearSize * s) / s;
  const popupH = K.lineHeight('base') + 2 * POPUP.padY;
  const health = rect(box.x, box.y + 5, bw, 10);
  const satiety = rect(box.x + box.w - bw - 1, box.y + 5, bw, 10);
  const extra = EXTRA_ROWS.slice(0, Math.max(0, Math.min(3, Number(extraRows) || 0)))
    .map((row, i) => ({ ...row, r: rect(row.side === 'left' ? health.x : satiety.x, health.y - (i + 1) * BAR_ROW_PITCH, bw, 10) }));
  return {
    W, H, cx: W / 2, cy: H / 2,
    health,
    satiety,
    extra,
    barsTop: Math.min(health.y, satiety.y, ...extra.map((e) => e.r.y)), // top of the highest status bar
    gear: rect(W / 2 - gearSize / 2 - 1, gearTop, gearSize, gearSize),
    popup: { top: Math.round(panelTop - POPUP.gap), h: popupH },
  };
}

// ---------- pieces ----------

function gearHtml(g) {
  return `<div class="bil-gear" style="${K.px(g.gear)}">${K.icon('settings', { size: Math.round(g.gear.w), stroke: 1.4 })}</div>`;
}

function context(g) {
  return gearHtml(g)
    + statbar(g.health, { value: 12, max: 15, color: 'health', lineInterval: 1 })
    + statbar(g.satiety, { value: 1120, max: 1500, color: 'satiety', lineInterval: 100, inverted: true })
    + g.extra.map((e) => statbar(e.r, { value: 6, max: 10, color: e.color, lineInterval: 1, inverted: e.side === 'right', valueText: e.label })).join('')
    + K.hotbar({ screen: { w: g.W, h: g.H }, entries: HOTBAR, backpack: BACKPACK });
}

/** The held-item name popup (tooltip look like UixHotbarHud). mode: lane (centred, vanilla lane) | beside (left of the gear). */
function heldName(g, mode) {
  const text = esc(CHISEL.name);
  if (mode === 'beside') {
    // Left of the widest info panel (mk-info max 516), so the two never touch whatever the panel width.
    const right = g.W - (g.cx - INFO_HALF_MAX - BESIDE_GAP);
    const top = g.barsTop - BESIDE_GAP - g.popup.h; // above the highest status bar
    return `<div class="uix-tooltip bil-held" data-uix-style="tooltip" style="right:${right}px;top:${top}px">${text}</div>`;
  }
  return `<div class="uix-tooltip bil-held bil-held--lane" data-uix-style="tooltip" style="left:${g.cx}px;top:${g.popup.top}px">${text}</div>`;
}

/**
 * Info panel at x (centre). Top-anchored at y, or bottom-anchored at `bottom` (distance from the screen bottom). up = the
 * name is the bottom row and the detail lines stack upward above it, nearest first (clipping drops the farthest lines).
 */
function infoPanel(c, { x, y = 0, bottom = null, cap = null, up = false }) {
  const title = `<p class="mk-info__title" data-uix-style="label">${esc(c.title)}</p>`;
  let detail = '';
  if (up) detail = c.lines.map((l) => `<p class="mk-info__detail bil-line" data-uix-style="label.muted">${esc(l)}</p>`).join('');
  else if (c.lines.length) detail = `<p class="mk-info__detail" data-uix-style="label.muted">${c.lines.map(esc).join('<br>')}</p>`;
  const style = [cap === null ? '' : `max-height:${cap}px`, bottom === null ? '' : `top:auto;bottom:${bottom}px`].filter(Boolean).join(';');
  const cls = `mk-info bil-info${cap === null ? '' : ' bil-info--capped'}${up ? ' bil-info--up' : ''}`;
  return overlay({ x, y }, title + detail, { flow: true, cls, style });
}

function modeIcon(r, { vanilla }) {
  const glyph = K.icon(MODE_GLYPH, { size: Math.round(r.w * 0.6), stroke: 2 });
  const tag = vanilla ? '' : ` data-uix-style="${HUD_TOOL_MODE_CLASS}"`;
  return `<div class="bil-mode${vanilla ? ' bil-mode--vanilla' : ' mk-overlay'}"${tag} style="${K.px(r)}" title="Tool mode: 1 x 1 voxel (stand-in glyph)">${glyph}</div>`;
}

const guideLine = (y, w, label, tone) => `<i class="bil-guide" data-tone="${tone}" style="left:0;top:${y}px;width:${w}px"><span>${esc(label)}</span></i>`;

// ---------- scenes ----------

function vanillaScene(st, g) {
  const c = CONTENT[st.content];
  let body = context(g);
  if (st.heldName) body += heldName(g, 'lane');
  body += infoPanel(c, { x: g.cx, y: K.SCREEN_PADDING });
  if (st.modeIcon) body += modeIcon(rect(g.cx + VANILLA_MODE.dx, VANILLA_MODE.y, VANILLA_MODE.size, VANILLA_MODE.size), { vanilla: true });
  return { body, info: 'top centre, auto height; tool-mode icon fixed at centre + 200, top 8' };
}

/**
 * Proposed: the name line is fixed at max(clearance line, limit - cap), so it never moves with the content and never rises
 * above the crosshair / mode icon (+ clearance); the detail grows down to the limit (effective cap = limit - anchor, at
 * most the cap) and is clipped there. fits = false when not even the name line fits between the clearance line and the limit.
 */
function proposedLayout(st, g) {
  // base = min(gear top (or the held-name lane), highest status bar) - gap; the panel bottom sits lift x name-only height above it.
  const below = Math.min(st.avoid === 'stack' ? g.popup.top : g.gear.y, g.barsTop);
  const base = Math.round(below - st.gap);
  const lift = Math.round(st.lift * MIN_PANEL);
  const limit = base - lift;
  let reserved = g.cy + CROSSHAIR_HALF;
  if (st.modeIcon) reserved = Math.max(reserved, g.cy + st.iconY + st.iconSize);
  const clear = Math.round(reserved + st.clearance);
  const top = Math.max(clear, limit - st.cap);
  const room = limit - top;
  return { base, lift, limit, clear, top, cap: Math.min(st.cap, room), fits: Math.min(st.cap, room) >= MIN_PANEL };
}

function proposedScene(st, g) {
  const c = CONTENT[st.content];
  const p = proposedLayout(st, g);
  let body = context(g);
  const warnings = [];
  const low = st.anchor !== 'name'; // bottom-anchored modes: the zone is the cap above the limit
  const zoneTop = low ? p.limit - p.cap : p.top;
  if (st.guides) {
    if (p.fits) body += `<div class="bil-zone" style="left:${g.cx - 258}px;top:${zoneTop}px;width:516px;height:${p.cap}px"></div>`
      + (st.anchor === 'name' ? guideLine(p.top, g.W, `name anchor y ${p.top}`, 'anchor')
        : guideLine(zoneTop, g.W, `cap top y ${zoneTop}`, 'anchor'));
    const baseFrom = g.barsTop < (st.avoid === 'stack' ? g.popup.top : g.gear.y) ? 'highest bar' : st.avoid === 'stack' ? 'held-name lane' : 'gear top';
    body += guideLine(p.clear, g.W, `crosshair clearance y ${p.clear}`, 'clear')
      + guideLine(g.barsTop, g.W, `highest status bar y ${Math.round(g.barsTop)}`, 'bars')
      + guideLine(p.base, g.W, `limit y ${p.base} (${baseFrom} - ${st.gap})`, 'limit')
      + (p.lift ? guideLine(p.limit, g.W, `panel bottom y ${p.limit} (limit - lift ${p.lift})`, 'anchor') : '');
    if (st.avoid === 'stack') body += `<div class="bil-lane" style="left:${g.cx - 200}px;top:${g.popup.top}px;width:400px;height:${g.popup.h}px"><span>held-item name lane</span></div>`;
  }
  if (st.heldName) body += heldName(g, st.avoid === 'beside' ? 'beside' : 'lane');
  if (p.fits && low) {
    body += infoPanel(c, { x: g.cx, bottom: g.H - p.limit, cap: p.cap, up: st.anchor === 'namelow' });
  } else if (p.fits) {
    body += infoPanel(c, { x: g.cx, y: p.top, cap: p.cap });
  } else {
    // Not even the name line fits below the crosshair: fall back to vanilla's top-centre spot (proposal, see note).
    body += infoPanel(c, { x: g.cx, y: K.SCREEN_PADDING });
    warnings.push(`no room below the crosshair (${p.limit - p.clear} < ${MIN_PANEL} units): falls back to top centre`);
  }
  if (st.modeIcon) {
    const r = rect(g.cx + st.iconX, g.cy + st.iconY, st.iconSize, st.iconSize);
    if (r.x < g.cx + CROSSHAIR_HALF && r.y < g.cy + CROSSHAIR_HALF && r.x + r.w > g.cx - CROSSHAIR_HALF && r.y + r.h > g.cy - CROSSHAIR_HALF) warnings.push('mode icon overlaps the crosshair');
    body += modeIcon(r, { vanilla: false });
  }
  const nameLowY = p.limit - 1 - 6 - 24; // name row of a bottom-anchored panel: limit - border - padding - title row
  const ANCHOR_INFO = {
    bottom: `panel bottom fixed at y ${p.limit} (limit ${p.base} - lift ${p.lift}); it grows upward, so the name line moves with the content height; effective cap ${p.cap} (cap ${st.cap})`,
    namelow: `name line fixed as the bottom row at y ${nameLowY}; detail stacks upward, nearest first; effective cap ${p.cap} (cap ${st.cap})`,
    name: `name line fixed at y ${p.top}; detail grows down to y ${p.limit} (limit ${p.base} - lift ${p.lift}); effective cap ${p.cap} (cap ${st.cap})`,
  };
  const info = p.fits ? ANCHOR_INFO[st.anchor] : `limit y ${p.limit}, clearance line y ${p.clear}`;
  return { body, warnings, info };
}

function frame(st, which) {
  const base = SCREENS[st.screen];
  const s = st.scale;
  const screen = { w: base.w / s, h: base.h / s };
  const g = geometry(screen, s, st.extraRows);
  const sc = which === 'vanilla' ? vanillaScene(st, g) : proposedScene(st, g);
  const title = which === 'vanilla' ? 'Vanilla (top centre)' : 'Proposed (icon at crosshair, info above gear)';
  const warn = (sc.warnings ?? []).map((w) => ` <b class="bil-warn">${esc(w)}</b>`).join('');
  return `<figure class="bil-fig" data-bil-frame="${which}">
    <figcaption><b>${title}</b> ${base.w} x ${base.h}, GUI scale ${s} (${Math.round(screen.w)} x ${Math.round(screen.h)} units) · ${esc(sc.info)} · <span data-bil-clip></span>${warn}</figcaption>
    <div class="bil-screen" data-w="${base.w}" style="width:${base.w}px;height:${base.h}px"><div class="bil-zoom" style="zoom:${s}">
      ${hud({ body: sc.body, screen, crosshair: true })}
    </div></div></figure>`;
}

function stage(st) {
  if (st.layout === 'both') return `<div class="bil-both">${frame(st, 'vanilla')}${frame(st, 'proposed')}</div>`;
  return frame(st, st.layout);
}

// ---------- controls ----------

function seg(key, label, options, value) {
  const buttons = options.map(([v, t]) => `<button type="button" data-value="${v}"${v === value ? ' aria-checked="true"' : ''}>${esc(t)}</button>`).join('');
  return `<div class="bil-ctl"><span class="bil-ctl__label">${esc(label)}</span><div class="uix-segmented" data-uix="segmented" role="radiogroup" aria-label="${esc(label)}" data-bil-key="${key}">${buttons}</div></div>`;
}

function range(key, label, min, max, step, value, format) {
  return `<div class="bil-ctl bil-ctl--slider"><span class="bil-ctl__label">${esc(label)} <output id="bil-out-${key}"></output></span><div data-bil-key="${key}">${sliderHtml({ label, min, max, step, value, format, output: `bil-out-${key}` })}</div></div>`;
}

function controls(st) {
  return `<div class="bil-controls">
    <div class="bil-controls__row">
      ${seg('layout', 'Layout', [['vanilla', 'Vanilla (top centre)'], ['proposed', 'Proposed'], ['both', 'Side by side']], st.layout)}
      ${seg('content', 'Panel content', Object.entries(CONTENT).map(([k, c]) => [k, c.label]), st.content)}
      ${seg('screen', 'Screen', [['1280', '1280 x 720'], ['1920', '1920 x 1080'], ['1024', '1024 x 576']], st.screen)}
    </div>
    <div class="bil-controls__row">
      ${seg('extraRows', 'Extra status bars', [['0', 'None'], ['1', '1 row'], ['2', '2 rows'], ['3', '3 rows']], String(st.extraRows))}
      ${seg('anchor', 'Panel anchor', [['bottom', 'Bottom fixed'], ['namelow', 'Name fixed low'], ['name', 'Name fixed (top)']], st.anchor)}
      ${seg('avoid', 'Held-item name vs info panel', [['stack', 'Info above its lane'], ['beside', 'Name beside the gear'], ['none', 'No avoidance']], st.avoid)}
      <div class="bil-ctl bil-ctl--switches" data-bil-switches>
        <span data-bil-key="heldName">${sw('Held-item name shown', { checked: st.heldName })}</span>
        <span data-bil-key="modeIcon">${sw('Holding an item with modes (icon)', { checked: st.modeIcon })}</span>
        <span data-bil-key="guides">${sw('Guides', { checked: st.guides })}</span>
      </div>
    </div>
    <div class="bil-controls__row">
      ${range('iconX', 'Icon offset x', -40, 80, 1, st.iconX, '{v} px')}
      ${range('iconY', 'Icon offset y', -40, 80, 1, st.iconY, '{v} px')}
      ${range('iconSize', 'Icon size', 16, 38, 1, st.iconSize, '{v} px')}
      ${range('clearance', 'Crosshair clearance', 0, 80, 1, st.clearance, '{v} px')}
      ${range('gap', 'Gap above limit', 0, 60, 1, st.gap, '{v} px')}
      ${range('cap', 'Height cap', 40, 400, 2, st.cap, '{v} px')}
      ${range('lift', 'Lift (x name-only height)', 0, 2, 0.25, st.lift, '{v}x')}
      ${range('scale', 'GUI scale', 0.5, 2, 0.125, st.scale, '{v}x')}
    </div>
  </div>`;
}

function render() {
  const st = { ...DEFAULTS };
  return `<div class="bil-root" data-bil-root>${controls(st)}<div class="bil-stage" data-bil-stage>${stage(st)}</div></div>`;
}

/** Marks clipped info panels and writes how many detail lines the cap hides. */
function measureClip(root) {
  const lh = K.lineHeight('sm');
  root.querySelectorAll('[data-bil-frame]').forEach((fig) => {
    const panel = fig.querySelector('.bil-info');
    const out = fig.querySelector('[data-bil-clip]');
    if (!panel || !out) return;
    const hidden = panel.scrollHeight - panel.clientHeight;
    const clipped = panel.classList.contains('bil-info--capped') && hidden > 1;
    panel.classList.toggle('is-clipped', clipped);
    out.textContent = clipped ? `${Math.ceil(hidden / lh)} detail line(s) clipped` : 'nothing clipped';
  });
}

/** Zooms every frame down (never up) so the whole screen fits the card width; side by side shares the width. */
const BOTH_GAP = 16;
function fitFrames(host) {
  const screens = [...host.querySelectorAll('.bil-screen')];
  if (!screens.length) return;
  const avail = host.clientWidth - BOTH_GAP * (screens.length - 1);
  const w = Number(screens[0].dataset.w);
  const z = Math.min(1, avail / (screens.length * w));
  screens.forEach((el) => {
    el.style.zoom = String(z);
    el.closest('.bil-fig').style.width = `${Math.floor(w * z)}px`;
  });
}

function mount(card, report) {
  const root = card.querySelector('[data-bil-root]');
  const host = root?.querySelector('[data-bil-stage]');
  if (!root || !host) return;
  const st = { ...DEFAULTS };
  const redraw = () => {
    host.innerHTML = stage(st);
    fitFrames(host);
    measureClip(host);
  };
  fitFrames(host);
  new ResizeObserver(() => { if (host.isConnected) fitFrames(host); }).observe(host);
  root.addEventListener('uix-change', (e) => {
    const keyEl = e.target.closest('[data-bil-key]');
    if (!keyEl || !root.contains(keyEl)) return;
    const key = keyEl.dataset.bilKey;
    st[key] = e.detail.values ? e.detail.values[0] : e.detail.value;
    redraw();
    report(`Block info layout: ${key} = ${st[key]}`);
  });
  root.querySelector('[data-bil-switches]')?.addEventListener('change', (e) => {
    const keyEl = e.target.closest('[data-bil-key]');
    if (!keyEl) return;
    st[keyEl.dataset.bilKey] = e.target.checked;
    redraw();
  });
  measureClip(host);
  document.fonts?.ready.then(() => { if (host.isConnected) measureClip(host); });
}

// ---------- styles (batch-only; prefix bil-) ----------

export const css = `
.mk-card[data-mockup="pr-blockinfo-crosshair"] { flex: 1 1 100%; }
.bil-root { display: flex; flex-direction: column; gap: var(--uix-space-3); width: 100%; min-width: 0; }
.bil-controls { display: flex; flex-direction: column; gap: var(--uix-space-2); padding: var(--uix-space-2) var(--uix-space-3);
  border: 1px solid var(--uix-color-border); border-radius: var(--uix-radius-md); background: var(--uix-color-surface); }
.bil-controls__row { display: flex; flex-wrap: wrap; align-items: flex-end; gap: var(--uix-space-2) var(--uix-space-4); }
.bil-ctl { display: flex; flex-direction: column; gap: var(--uix-space-1); }
.bil-ctl__label { font-size: var(--uix-text-xs); color: var(--uix-color-text-muted); }
.bil-ctl__label output { color: var(--uix-color-text); font-variant-numeric: tabular-nums; }
.bil-ctl--slider { width: 150px; }
.bil-ctl--switches { flex-direction: row; flex-wrap: wrap; gap: var(--uix-space-3); align-self: center; }
.bil-stage { width: 100%; min-width: 0; overflow: hidden; }
.bil-both { display: flex; gap: var(--uix-space-4); align-items: flex-start; }
.bil-fig { margin: 0; display: flex; flex-direction: column; gap: 6px; }
.bil-fig > figcaption { font-size: var(--uix-text-sm); color: var(--uix-color-text-muted); line-height: 1.6; }
.bil-fig > figcaption b { font-weight: normal; font-family: var(--uix-font-family-medium); color: var(--uix-color-text); }
.bil-fig > figcaption .bil-warn { color: var(--uix-color-warning); }
.bil-screen { position: relative; overflow: hidden; flex: none; }
.bil-zoom > .mk-hud { border: 0; border-radius: 0; }
/* Vanilla temporal gear (context only, not restyled): a dim disc whose lower part hides behind the hotbar. */
.bil-gear { display: grid; place-items: center; border-radius: var(--uix-radius-full);
  background: color-mix(in srgb, var(--uix-color-surface) 85%, transparent); color: var(--uix-color-text-muted); }
/* Info panel: the RestyleBlockInfoHud look (mk-info: label / label.muted on the HUD overlay); capped = clipped at the limit. */
.bil-info--capped { overflow: hidden; }
/* Name fixed low: name = bottom row, detail lines above it nearest first; overflow (the farthest lines) is clipped at the top. */
.mk-overlay--flow.bil-info--up { display: flex; flex-direction: column-reverse; }
.bil-info--up > .bil-line { margin: 0; }
.bil-info--up > .mk-info__title + .bil-line { margin-bottom: 4px; }
.bil-info--up.is-clipped::after { top: 1px; bottom: auto; border-radius: var(--uix-radius-md) var(--uix-radius-md) 0 0;
  background: linear-gradient(color-mix(in srgb, var(--uix-color-surface) 95%, transparent), transparent); }
.bil-info.is-clipped::after { content: ""; position: absolute; left: 1px; right: 1px; bottom: 1px; height: 18px; border-radius: 0 0 var(--uix-radius-md) var(--uix-radius-md);
  background: linear-gradient(transparent, color-mix(in srgb, var(--uix-color-surface) 95%, transparent)); }
/* Held-item name: the hotbar popup (tooltip class, theme heading face at the base size, padding 10 / 4). */
.bil-held { z-index: 1; max-width: 400px; padding: 4px 10px; white-space: nowrap; animation: none;
  font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); font-size: var(--uix-text-base); line-height: var(--uix-line-height); }
.bil-held--lane { translate: -50% 0; }
/* Tool-mode icon: vanilla = 0.5 black rounded square; proposed = class hud.toolmode (UixHudToolModeStyles: the HUD overlay surface, radius sm). */
.bil-mode { display: grid; place-items: center; z-index: 2; color: var(--uix-color-text); }
.bil-mode.mk-overlay { border-radius: var(--uix-radius-sm); }
.bil-mode--vanilla { border-radius: 2px; background: rgb(0 0 0 / 0.5); color: #fff; }
/* Guides (proposal only). */
.bil-zone { border: 1px dashed color-mix(in srgb, var(--uix-color-focus-ring) 70%, transparent); border-radius: var(--uix-radius-md); pointer-events: none; }
.bil-lane { border: 1px dotted color-mix(in srgb, var(--uix-color-text-muted) 70%, transparent); pointer-events: none; }
.bil-lane > span, .bil-guide > span { position: absolute; left: 4px; top: -15px; font-size: 11px; line-height: 14px; font-style: normal; white-space: nowrap;
  color: var(--uix-color-text-muted); text-shadow: 0 1px 2px rgb(0 0 0 / 0.8); }
.bil-guide { height: 0; border-top: 1px dashed var(--_c, var(--uix-color-text-muted)); pointer-events: none; }
.bil-guide > span { left: auto; right: 6px; color: var(--_c); }
.bil-guide[data-tone="anchor"] { --_c: var(--uix-color-focus-ring); }
.bil-guide[data-tone="limit"] { --_c: var(--uix-color-warning); }
.bil-guide[data-tone="clear"] { --_c: var(--uix-color-text-muted); }
.bil-guide[data-tone="bars"] { --_c: var(--uix-color-danger); }
`;

// ---------- spec ----------

export default [
  {
    id: 'pr-blockinfo-crosshair', title: 'Block info above the gear, tool mode at the crosshair (proposal)',
    vanilla: 'HudElementBlockAndEntityInfo + HudHotbar (tool-mode icon, held-item name)', assembly: 'Lib', priority: 'P2', difficulty: 'M',
    controls: ['UixHudPanel (overlay)', 'UixLabel (label / label.muted)', 'tooltip (held-item popup)', 'UixStatbar (context)', 'UixHotbar (context)'],
    gaps: ['held-name lane reservation (vanilla hotbar only)'],
    note: 'Vanilla: the info panel sits top centre (CenterTop + 10, auto height, no limit) and HudHotbar draws the tool-mode icon on its own at '
      + '<code>FrameWidth / 2 + scaled(200)</code>, <code>y = scaled(8)</code>, 38 square, whenever the held item has modes (it is not tied to the info panel). '
      + '<em>Proposal:</em> the icon floats at the crosshair + (x, y) offset (top-left corner; it must stay clear of the 14 px crosshair, the caption warns when it overlaps); '
      + 'the info panel moves to bottom centre, anchored by <em>Panel anchor</em>: <b>Bottom fixed</b> (default) keeps the panel bottom on the limit and grows upward, so the name moves with the content height; <b>Name fixed low</b> makes the name the bottom row just above the limit with the detail stacking upward, nearest first (the name never moves); both are capped at min(cap, limit - clearance line). The <b>limit</b> is min(gear top, highest status bar) - gap (health / satiety, plus the <em>Extra status bars</em> rows: row 1 = vanilla oxygen, rows 2-3 guessed modded bars at the same 20 pitch); <b>Lift</b> raises the panel bottom by lift x the name-only panel height (38 units). <b>Name fixed (top)</b>, the earlier variant: the name line is fixed at <code>max(clearance line, limit - cap)</code> (clearance line = crosshair / icon bottom + clearance) so it never jumps and never rises to the crosshair; detail lines grow down to the limit (effective cap = limit - anchor) and are clipped there (fade + count). When not even the name line fits (small effective screens) it falls back to top centre. '
      + 'The limit is the held-item name lane (<em>Info above its lane</em>: the lane stays reserved, so neither element moves when the name pops up) or the gear top (<em>Name beside the gear</em>: the held name moves left of the gear, above the health bar; <em>No avoidance</em> shows the collision). '
      + 'GUI scale zooms the whole effective screen (frame / scale units), so every distance scales with it; the frame is zoomed down to fit the card width (1:1 when it fits). Sample content and glyphs are stand-ins; nothing is saved.',
    render,
    mount,
  },
];
