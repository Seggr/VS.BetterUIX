// Proposals - design ideas that change what vanilla shows (not 1:1 conversions). Default export: array of specs.
//
// Environment in HUD: vanilla CharacterExtraDialogs (VSEssentials) adds an "Environment" dialog under the character
// window (ComposeEnvGui; text refreshed every 2 s by On2sTick -> updateEnvText). getEnvText() is exactly
// Lang "character-envtext": "Date: {PrettyDate}\nOutside Temperature: {(int) climate.Temperature}°C\nRainfall in this
// Area: {freq-* from WorldgenRainfall}" plus whatever OnEnvText subscribers append - in vanilla only ModSystemRiftWeather
// ("Current Rift activity: {rift-activity-*}"). Body temperature and wetness are NOT in that panel: they sit in the
// sibling "Stats" dialog (ComposeStatsGui: "Body Temperature" rich text, display = 37 + (t - 37) / 10 above 37, and a
// "+Slightly wet / Wet / Soaking wet" line at wetness > 0.1 / 0.4 / 0.7). Room / cellar / greenhouse state is shown
// nowhere in vanilla (RoomRegistry runs on both sides: enclosed = ExitCount 0 or fewer skylights than non-skylights,
// cellar = IsSmallRoom, greenhouse = more skylights than non-skylights and ExitCount 0).
// Every rect is in SCREEN coordinates of a 1280 x 720 screen at GUI scale 1 (K.hud crops the view).

import * as K from './kit.js';

const { rect, anchor, hud, statbar, overlay, kbd, esc } = K;

// ---------- local icons (gap: no thermometer / snowflake / cloud / rift glyphs in js/icons.js) ----------

const PR_ICONS = {
  thermometer: '<path d="M14 14.6V5a2 2 0 0 0-4 0v9.6a4 4 0 1 0 4 0z"/><path d="M12 9.5v7"/>',
  snowflake: '<path d="M12 3v18M4.2 7.5l15.6 9M4.2 16.5l15.6-9M9.5 4.6 12 7l2.5-2.4M9.5 19.4 12 17l2.5 2.4"/>',
  cloud: '<path d="M7 18h10a4 4 0 0 0 .6-7.95A5.5 5.5 0 0 0 7 9.6 4.2 4.2 0 0 0 7 18z"/>',
  rain: '<path d="M7 14.5h10a3.5 3.5 0 0 0 .5-6.96A5 5 0 0 0 7.5 7.3 3.6 3.6 0 0 0 7 14.5z"/><path d="M9 17.5 8 20M13 17.5 12 20M17 17.5 16 20"/>',
  rift: '<path d="M12 12.5a1.5 1.5 0 1 1 1.5-1.5"/><path d="M13.5 11a3 3 0 1 1-4.6-2.5"/><path d="M8.9 8.5a5 5 0 1 1-2.6 5.2"/><path d="M6.3 13.7A7.5 7.5 0 1 1 19 16"/>',
};

/** Local icon (same stroke style as js/icons.js) or a kit icon. */
function ico(name, size = 14) {
  if (!PR_ICONS[name]) return K.icon(name, { size });
  return `<svg class="uix-icon" width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${PR_ICONS[name]}</svg>`;
}

// ---------- sample conditions ----------

/** Winter night outside in the rain: freezing body (damage), wet, temperature falling. Main scene + detail card. */
const NIGHT = { date: '3. December, Year 2, 21:40', time: '21:40', ambient: -12, ambientIn1h: -15, body: 32.6, wetness: 0.62, room: 'outside', rain: 'Common', rift: 'Low' };
/** Autumn dusk: cold body (no damage yet), wet, outside. The three visibility modes. */
const DUSK = { date: '17. October, Year 1, 18:10', time: '18:10', ambient: 2, ambientIn1h: 0, body: 34.6, wetness: 0.45, room: 'outside', rain: 'Very common', rift: 'Calm' };

const ROOMS = {
  outside: { label: 'Outside', icon: 'cloud' },
  room: { label: 'Room', icon: 'home' },
  cellar: { label: 'Cellar', icon: 'layers' },
  greenhouse: { label: 'Greenhouse', icon: 'leaf' },
};
const RIFT_HIGH = ['High', 'Very high', 'Apocalyptic'];

/** Body temperature (display value) -> state. EntityBehaviorBodyTemperature: shivering below 35, damage below 33. */
function bodyState(t) {
  if (t < 33) return { tone: 'cold', pulse: true, icon: 'snowflake', word: 'Freezing' };
  if (t < 35) return { tone: 'cold', pulse: false, icon: 'snowflake', word: 'Cold' };
  if (t >= 37.5) return { tone: 'hot', pulse: false, icon: 'flame', word: 'Hot' };
  return { tone: '', pulse: false, icon: 'user', word: 'Normal' };
}

/** Wetness 0..1 -> vanilla wetness_* word (thresholds from ComposeStatsGui). */
function wetState(w) {
  if (w > 0.7) return { tone: 'wet', word: 'Soaking wet' };
  if (w > 0.4) return { tone: 'wet', word: 'Wet' };
  if (w > 0.1) return { tone: 'wet', word: 'Slightly wet' };
  return { tone: '', word: 'Dry' };
}

const trendOf = (c) => (c.ambientIn1h - c.ambient <= -1 ? 'down' : c.ambientIn1h - c.ambient >= 1 ? 'up' : 'flat');
const deg = (v) => `${Number.isInteger(v) ? v : v.toFixed(1)}°C`;

/** Auto mode triggers: abnormal body temperature, wet, high rift activity, or outside while cold / wet. */
function reasons(c) {
  const b = bodyState(c.body);
  const out = [];
  if (b.tone) out.push(b.word);
  if (c.wetness > 0.1) out.push('Wet');
  if (c.room === 'outside' && (c.ambient <= 5 || c.wetness > 0.1 || b.tone === 'cold')) out.push('Outside');
  if (RIFT_HIGH.includes(c.rift)) out.push('Rift');
  return out;
}

// ---------- strip pieces ----------

function trendIcon(dir) {
  if (dir === 'flat') return '';
  return `<span class="mk-pr-trend" data-dir="${dir}" title="${dir === 'down' ? 'Falling' : 'Rising'}">${K.icon('arrow-down', { size: 12, stroke: 2.4 })}</span>`;
}

const item = (iconName, value, { tone = '', pulse = false, title = '', muted = false } = {}) =>
  `<span class="mk-pr-item${pulse ? ' is-pulse' : ''}${muted ? ' is-muted' : ''}"${tone ? ` data-tone="${tone}"` : ''}${title ? ` title="${esc(title)}"` : ''}>${ico(iconName)}${value}</span>`;

const ambientItem = (c) => item('thermometer', `<b>${deg(c.ambient)}</b>${trendIcon(trendOf(c))}`, { title: 'Outside Temperature' });

function bodyItem(c) {
  const b = bodyState(c.body);
  return item(b.icon, `<b>${deg(c.body)}</b>`, { tone: b.tone, pulse: b.pulse, title: `Body Temperature: ${b.word}`, muted: !b.tone });
}

function wetItem(c) {
  const w = wetState(c.wetness);
  return w.tone
    ? item('droplet', `<b>${Math.round(c.wetness * 100)}%</b>`, { tone: 'wet', title: w.word })
    : item('droplet', 'Dry', { muted: true, title: 'Dry' });
}

function roomChip(c, alert = false) {
  const r = ROOMS[c.room];
  return `<span class="mk-pr-chip" data-room="${c.room}"${alert ? ' data-alert' : ''}>${ico(r.icon, 12)}${r.label}</span>`;
}

/** Collapsed strip: row 1 = temperatures + wetness, row 2 = shelter, rift activity, time. */
function strip(c) {
  const rift = RIFT_HIGH.includes(c.rift);
  return `<div class="mk-pr-strip">
    <div class="mk-pr-strip__row">${ambientItem(c)}${bodyItem(c)}${wetItem(c)}</div>
    <div class="mk-pr-strip__row mk-pr-strip__row--sub">${roomChip(c, reasons(c).includes('Outside'))}
      ${item('rift', c.rift, { tone: rift ? 'hot' : '', title: 'Current Rift activity' })}${item('clock', c.time, { title: c.date })}</div>
  </div>`;
}

/** Auto mode: one row with only the abnormal values (empty when everything is normal). */
function autoStrip(c) {
  const why = reasons(c);
  if (!why.length) return '';
  const parts = [];
  if (bodyState(c.body).tone) parts.push(bodyItem(c));
  if (why.includes('Wet')) parts.push(wetItem(c));
  if (why.includes('Outside')) parts.push(roomChip(c, true));
  if (why.includes('Rift')) parts.push(item('rift', c.rift, { tone: 'hot', title: 'Current Rift activity' }));
  return `<div class="mk-pr-strip__row">${parts.join('')}</div>`;
}

// ---------- detail card ----------

function entry(iconName, label, value, why, tone = '') {
  return `<div class="mk-pr-entry"${tone ? ` data-tone="${tone}"` : ''}>${ico(iconName, 16)}<span class="mk-pr-entry__label">${esc(label)}</span>
    <span class="mk-pr-entry__value">${value}</span><p class="mk-pr-entry__why">${why}</p></div>`;
}

/** Expanded card: the 4 vanilla Environment lines (left column), body + shelter (right column), why it shows. */
function detail(c, mode) {
  const b = bodyState(c.body);
  const w = wetState(c.wetness);
  const r = ROOMS[c.room];
  const dir = trendOf(c);
  const why = reasons(c);
  const entries = [
    entry('clock', 'Date', esc(c.date.split(', ').slice(0, 2).join(', ')), `Calendar date and time of day (${esc(c.time)}); nights are colder.`),
    entry('thermometer', 'Outside Temperature', `${deg(c.ambient)}${trendIcon(dir)}`,
      dir === 'flat' ? 'Air temperature at your position; steady for the next hour.' : `Air temperature at your position; ${dir === 'down' ? 'falling' : 'rising'} to about ${deg(c.ambientIn1h)} in 1 hour.`),
    entry('rain', 'Rainfall in this Area', esc(c.rain), 'Regional climate from world generation, not the current weather.'),
    entry('rift', 'Current Rift activity', esc(c.rift), 'Higher activity spawns more drifters out of rifts.', RIFT_HIGH.includes(c.rift) ? 'hot' : ''),
    entry(b.icon, 'Body Temperature', deg(c.body), 'Below 35°C you shiver; below 33°C you take damage. Find a fire or a room.', b.tone),
    entry('droplet', 'Wetness', w.tone ? `${esc(w.word)} · ${Math.round(c.wetness * 100)}%` : 'Dry', 'Soaked clothes feel up to 13.5°C colder; dries faster near a fire.', w.tone),
    entry(r.icon, 'Shelter', r.label, c.room === 'outside' ? 'Wind chills you out here; an enclosed room slowly warms you back up.' : 'Enclosed: no wind chill, body temperature recovers.'),
    entry('eye', 'Auto', why.length ? why.join(' · ') : 'hidden',
      mode === 'auto' ? 'Shown for these; hides again once every value is back to normal.' : 'Auto mode would show the strip for these; hidden when all is normal.'),
  ];
  return `<div class="mk-pr-detail">
    <div class="mk-pr-detail__head">${ico('thermometer', 16)}<span class="mk-pr-detail__title">Environment</span>
      <span class="uix-badge uix-badge--outline">${mode === 'auto' ? 'Auto' : 'Always'}</span><span class="mk-pr-detail__hint">hold ${kbd('Alt')}</span></div>
    <div class="mk-pr-detail__grid">${entries.join('')}</div>
  </div>`;
}

/**
 * The climate HUD panel (one UixHudPanel), RightTop stack: right edge 10 px from the screen like the minimap and the
 * coordinates, top = y. mode always | auto | off; expanded = detail card; live = hover / Alt expands it in the browser.
 */
function climate(c, y, { mode = 'always', expanded = false, live = false } = {}) {
  if (mode === 'off') return '';
  if (mode === 'auto' && !expanded) {
    const row = autoStrip(c);
    return row ? `<div class="mk-overlay mk-overlay--flow mk-pr-climate mk-pr-climate--auto" style="right:${K.SCREEN_PADDING}px;top:${y}px">${row}</div>` : '';
  }
  return `<div class="mk-overlay mk-overlay--flow mk-pr-climate${expanded ? ' is-expanded' : ''}"${live ? ' data-climate-live' : ''} style="right:${K.SCREEN_PADDING}px;top:${y}px">${strip(c)}${detail(c, mode)}</div>`;
}

// ---------- context (restyled batch 2 HUD) ----------

const HOTBAR = [['pickaxe', 1, 0.75], ['axe', 1, 0.9], ['torch', 12], ['bread', 4], ['firewood', 24], ['cobble', 48], ['knife', 1, 0.4], null, ['stick', 16], ['flint', 7]];
const BACKPACK = [['basket', 1], ['basket', 1], null, null];

/** Minimap (worldmapHUD 250 + 2 padding, RightTop -10 / +10) and coordinates (200 x 58, 10 below). Returns the stack bottom. */
function rightStack() {
  const frame = anchor('RightTop', 254, 254, -K.SCREEN_PADDING, K.SCREEN_PADDING);
  const pct = (a, b, c, d) => `left:${a}%;top:${b}%;width:${c}%;height:${d}%`;
  const terrain = `<i class="uix-iface-map__hill" style="${pct(52, 8, 40, 36)}"></i><i class="uix-iface-map__water" style="${pct(6, 58, 46, 26)}"></i>`;
  const player = `<i class="mk-map__player" style="left:50%;top:50%">${K.icon('arrow-up', { size: 14, stroke: 3 })}</i>`;
  const map = `<div class="mk-minimap mk-abs" style="${K.px(frame)}"><div class="uix-iface-map mk-minimap__map">${terrain}${player}</div><span class="mk-minimap__n">N</span></div>`;
  const cr = { ...anchor('RightTop', 200, 58, -K.SCREEN_PADDING, 0), y: frame.y + frame.h + K.SCREEN_PADDING };
  const coords = overlay(cr, '<p class="mk-coords__xyz">-1204, 112, 873</p><p class="mk-coords__facing">North</p>', { flow: true, cls: 'mk-coords' });
  return { html: map + coords, bottom: cr.y + cr.h };
}

/** HudStatbar bounds (850 x 100 box CenterBottom +5, bars 348.5 x 10) + the converted hotbar. Cold: health dropping. */
function bottomHud() {
  const box = anchor('CenterBottom', 850, 100, 0, 5);
  const w = 850 * 0.41;
  return statbar(rect(box.x, box.y + 5, w, 10), { value: 9, max: 15, color: 'health', lineInterval: 1, prev: 9.5 })
    + statbar(rect(box.x + box.w - w - 1, box.y + 5, w, 10), { value: 980, max: 1500, color: 'satiety', lineInterval: 100, inverted: true })
    + K.hotbar({ entries: HOTBAR, backpack: BACKPACK });
}

// ---------- pieces ----------

function mainScene(stack) {
  const body = stack.html + climate(NIGHT, stack.bottom + K.SCREEN_PADDING, { live: true }) + bottomHud();
  return hud({ body, crosshair: true, view: rect(190, 0, 1090, 720), caption: 'Always mode, winter night outside - hover the strip or hold Alt to expand' });
}

function expandedScene(stack) {
  const body = stack.html + climate(NIGHT, stack.bottom + K.SCREEN_PADDING, { expanded: true }) + bottomHud();
  return figure('Expanded', `hold ${kbd('Alt')} (or hover while the cursor is free): the strip becomes the detail card in place; clears the stat bars.`,
    hud({ body, view: rect(700, 240, 580, 440) }));
}

const figure = (title, caption, html) => `<figure class="mk-pr-fig"><figcaption><b>${title}</b> ${caption}</figcaption>${html}</figure>`;

function modeScenes(stack) {
  const view = rect(1000, 240, 280, 180);
  const one = (mode, title, caption) => figure(title, caption, hud({ body: stack.html + climate(DUSK, stack.bottom + K.SCREEN_PADDING, { mode }), view }));
  return one('always', 'Always', 'every value, all the time.')
    + one('auto', 'Auto', 'only abnormal values (here cold, wet, outside); hidden when all is normal.')
    + one('off', 'Off', `nothing; holding ${kbd('Alt')} still peeks the detail card.`);
}

function legend() {
  const b = (t) => item(bodyState(t).icon, `<b>${deg(t)}</b>`, { tone: bodyState(t).tone, pulse: bodyState(t).pulse, muted: !bodyState(t).tone, title: bodyState(t).word });
  const w = (v) => wetItem({ wetness: v });
  const rooms = Object.keys(ROOMS).map((k) => roomChip({ room: k }, k === 'outside')).join('');
  return figure('States', 'chip looks (hot = theme danger; cold / wet = fixed blues mixed 20-25 % with the theme text, see open questions).', `<div class="mk-pr-legend mk-pr-tones">
    <div class="mk-pr-legend__row"><span>Body: normal · cold &lt; 35 · freezing &lt; 33 (pulses) · hot</span>${b(37)}${b(34.6)}${b(32.4)}${b(37.6)}</div>
    <div class="mk-pr-legend__row"><span>Wetness: dry · slightly wet · wet · soaking (vanilla thresholds)</span>${w(0)}${w(0.25)}${w(0.55)}${w(0.9)}</div>
    <div class="mk-pr-legend__row"><span>Shelter (RoomRegistry, new strings)</span>${rooms}</div>
    <div class="mk-pr-legend__row"><span>Outside temperature trend (1 h ahead)</span>${ambientItem({ ambient: -12, ambientIn1h: -15 })}${ambientItem({ ambient: 8, ambientIn1h: 8 })}${ambientItem({ ambient: 14, ambientIn1h: 17 })}</div>
  </div>`);
}

function envProposal() {
  const stack = rightStack();
  return `<div class="mk-pr-stack">
    <div class="mk-pr-line">${mainScene(stack)}</div>
    <div class="mk-pr-line">${expandedScene(stack)}${legend()}</div>
    <div class="mk-pr-line">${modeScenes(stack)}</div>
  </div>`;
}

// ---------- styles (proposal-only; prefix mk-pr-) ----------

export const css = `
.mk-pr-stack { display: flex; flex-direction: column; gap: var(--uix-space-4); width: max-content; }
.mk-pr-line { display: flex; align-items: flex-start; gap: var(--uix-space-4); }
.mk-pr-fig { margin: 0; display: flex; flex-direction: column; gap: 6px; }
.mk-pr-fig > figcaption { max-width: 100%; width: 0; min-width: 100%; font-size: var(--uix-text-sm); color: var(--uix-color-text-muted); line-height: 1.6; }
.mk-pr-fig > figcaption b { font-weight: normal; font-family: var(--uix-font-family-medium); color: var(--uix-color-text); }
.mk-pr-climate, .mk-pr-tones {
  --_cold: color-mix(in srgb, #5aaeff 80%, var(--uix-color-text));
  --_wet: color-mix(in srgb, #1097b4 75%, var(--uix-color-text));
  --_hot: var(--uix-color-danger);
}
.mk-pr-climate { width: 254px; height: 60px; padding: 6px 7px; overflow: hidden; font-size: var(--uix-text-sm); font-variant-numeric: tabular-nums; }
.mk-pr-climate.is-expanded { width: 520px; height: 274px; padding: 8px 10px; }
.mk-pr-climate--auto { width: auto; height: 36px; }
.mk-pr-climate .mk-pr-detail, .mk-pr-climate.is-expanded .mk-pr-strip { display: none; }
.mk-pr-climate.is-expanded .mk-pr-detail { display: flex; }
.mk-pr-strip { display: flex; flex-direction: column; gap: 4px; }
.mk-pr-strip__row { display: flex; align-items: center; justify-content: space-between; gap: 6px; height: 24px; }
.mk-pr-strip__row--sub { height: 20px; font-size: var(--uix-text-xs); }
.mk-pr-climate--auto .mk-pr-strip__row { justify-content: flex-end; }
.mk-pr-item { --_tone: var(--uix-color-text); display: inline-flex; align-items: center; gap: 4px; height: 22px; padding: 0 5px; border-radius: var(--uix-radius-sm); white-space: nowrap; color: var(--uix-color-text); }
.mk-pr-strip__row--sub .mk-pr-item { height: 20px; color: var(--uix-color-text-muted); }
.mk-pr-item b { font-weight: normal; font-family: var(--uix-font-family-medium); }
.mk-pr-item.is-muted { color: var(--uix-color-text-muted); }
.mk-pr-item[data-tone="cold"] { --_tone: var(--_cold); }
.mk-pr-item[data-tone="wet"] { --_tone: var(--_wet); }
.mk-pr-item[data-tone="hot"] { --_tone: var(--_hot); }
.mk-pr-item[data-tone], .mk-pr-strip__row--sub .mk-pr-item[data-tone] {
  color: var(--_tone); background: color-mix(in srgb, var(--_tone) 16%, transparent);
  box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--_tone) 50%, transparent);
}
.mk-pr-item.is-pulse { animation: mk-pr-pulse 1.4s ease-in-out infinite; }
@keyframes mk-pr-pulse {
  0%, 100% { box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--_tone) 50%, transparent), 0 0 0 0 transparent; }
  50% { box-shadow: inset 0 0 0 1px var(--_tone), 0 0 6px 1px color-mix(in srgb, var(--_tone) 70%, transparent); background: color-mix(in srgb, var(--_tone) 30%, transparent); }
}
@media (prefers-reduced-motion: reduce) { .mk-pr-item.is-pulse { animation: none; box-shadow: inset 0 0 0 2px var(--_tone); } }
.mk-pr-trend { display: inline-grid; color: var(--uix-color-text-muted); }
.mk-pr-trend[data-dir="down"] { rotate: -45deg; }
.mk-pr-trend[data-dir="up"] { rotate: -135deg; }
.mk-pr-chip { display: inline-flex; align-items: center; gap: 4px; height: 18px; padding: 0 7px; border-radius: var(--uix-radius-full); white-space: nowrap;
  border: 1px solid var(--uix-color-border); background: color-mix(in srgb, var(--uix-color-surface-raised) 85%, transparent); color: var(--uix-color-text); font-size: var(--uix-text-xs); }
.mk-pr-chip[data-room="room"], .mk-pr-chip[data-room="greenhouse"] { border-color: color-mix(in srgb, var(--uix-color-success) 60%, var(--uix-color-border)); color: color-mix(in srgb, var(--uix-color-success) 55%, var(--uix-color-text)); }
.mk-pr-chip[data-room="cellar"] { border-color: color-mix(in srgb, var(--uix-color-focus-ring) 55%, var(--uix-color-border)); }
.mk-pr-chip[data-alert] { border-color: color-mix(in srgb, var(--uix-color-warning) 70%, var(--uix-color-border)); color: var(--uix-color-warning); }
.mk-pr-detail { flex-direction: column; gap: 6px; height: 100%; }
.mk-pr-detail__head { display: flex; align-items: center; gap: 6px; height: 24px; flex: none; }
.mk-pr-detail__title { margin-right: auto; font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); font-size: var(--uix-text-base); }
.mk-pr-detail__hint { font-size: var(--uix-text-xs); color: var(--uix-color-text-muted); }
.mk-pr-detail__grid { display: grid; grid-template-columns: 1fr 1fr; grid-template-rows: repeat(4, 54px); grid-auto-flow: column; gap: 4px 10px; }
.mk-pr-entry { --_tone: var(--uix-color-text); display: grid; grid-template-columns: 16px minmax(0, 1fr) auto; grid-template-rows: 20px 30px; column-gap: 6px; align-items: center;
  padding: 1px 5px; border-radius: var(--uix-radius-sm); background: color-mix(in srgb, var(--uix-color-surface-raised) 45%, transparent); }
.mk-pr-entry[data-tone="cold"] { --_tone: var(--_cold); }
.mk-pr-entry[data-tone="wet"] { --_tone: var(--_wet); }
.mk-pr-entry[data-tone="hot"] { --_tone: var(--_hot); }
.mk-pr-entry[data-tone] { background: color-mix(in srgb, var(--_tone) 13%, transparent); box-shadow: inset 2px 0 0 var(--_tone); }
.mk-pr-entry > .uix-icon { color: var(--_tone); }
.mk-pr-entry__label { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; color: var(--uix-color-text-muted); font-size: var(--uix-text-xs); }
.mk-pr-entry__value { display: inline-flex; align-items: center; gap: 2px; white-space: nowrap; font-family: var(--uix-font-family-medium); color: var(--_tone); }
.mk-pr-entry__why { grid-column: 2 / 4; align-self: start; margin: 0; height: 30px; overflow: hidden; font-size: var(--uix-text-xs); line-height: 15px; color: var(--uix-color-text-muted);
  display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; }
.mk-pr-legend { box-sizing: border-box; width: 360px; padding: 10px 12px; display: flex; flex-direction: column; gap: 10px; border-radius: var(--uix-radius-md);
  border: 1px solid color-mix(in srgb, var(--uix-color-border) 75%, transparent); background: color-mix(in srgb, var(--uix-color-surface) 82%, transparent); color: var(--uix-color-text);
  font-size: var(--uix-text-sm); font-variant-numeric: tabular-nums; }
.mk-pr-legend__row { display: flex; flex-wrap: wrap; align-items: center; gap: 6px; }
.mk-pr-legend__row > span:first-child { width: 100%; font-size: var(--uix-text-xs); color: var(--uix-color-text-muted); }
`;

// ---------- specs ----------

export default [
  {
    id: 'pr-env-hud', title: 'Environment in HUD (proposal)', vanilla: 'CharacterExtraDialogs (environment + stats lines)', assembly: 'Ess', priority: 'P2', difficulty: 'M',
    controls: ['UixHudPanel', 'UixChip', 'UixBadge', 'UixIconView', 'UixLabel', 'UixKeyHint', 'UixStatbar (context)', 'UixHotbar (context)'],
    gaps: ['UixClimateHud', 'peek hotkey', 'weather icons', 'cold / info colour token'],
    note: 'Removes the <code>environment</code> composer under the character window. Vanilla shows only <em>Date</em>, <em>Outside Temperature</em> (int °C), <em>Rainfall in this Area</em> (worldgen rainfall -> freq-*) and, via OnEnvText, <em>Current Rift activity</em>; body temperature and the wetness line come from the sibling Stats panel, the shelter state (room / cellar / greenhouse) is new (RoomRegistry, client side). '
      + 'Strip = one UixHudPanel in the RightTop stack, 254 wide (minimap width), 10 below the coordinates, 2 s refresh like vanilla. Rainfall is static per region, so it lives in the detail card only; the date shrinks to the time. '
      + 'Trend = climate 1 h ahead (GetClimateAt ForSuppliedDate_TemperatureOnly). New gaps: <code>UixClimateHud</code> (strip + detail card + mode), a rebindable hold hotkey (Alt proposed), thermometer / snowflake / cloud / rift glyphs, and a theme token for cold / info (the theme has none: cold uses a fixed blue, wet the vanilla #1097b4, both mixed with the theme text; hot = danger). Config: <code>EnvironmentHud: Always | Auto | Off</code>.',
    render: envProposal,
    mount(card, report) {
      const live = [...card.querySelectorAll('[data-climate-live]')];
      const set = (on) => live.forEach((el) => el.classList.toggle('is-expanded', on));
      live.forEach((el) => {
        el.addEventListener('mouseenter', () => set(true));
        el.addEventListener('mouseleave', () => set(false));
      });
      const onKey = (e) => {
        if (!card.isConnected) {
          window.removeEventListener('keydown', onKey);
          window.removeEventListener('keyup', onKey);
          return;
        }
        if (e.key !== 'Alt') return;
        e.preventDefault();
        set(e.type === 'keydown');
        if (e.type === 'keydown' && !e.repeat) report('Environment HUD: hold Alt -> detail card');
      };
      window.addEventListener('keydown', onKey);
      window.addEventListener('keyup', onKey);
      window.addEventListener('blur', () => set(false), { once: true });
    },
  },
];
