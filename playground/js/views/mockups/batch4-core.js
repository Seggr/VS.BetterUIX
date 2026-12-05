// Batch 4 - core windows (remaining). Default export: array of window specs (format: see batch2-hud.js / the
// mockups hand-over). The survival inventory, the character window and the death screen are already converted (see the
// Interfaces view); this batch mocks up the rest: creative inventory, the character side panels (environment + stats),
// the Traits tab, the escape (pause) menu and the in-game settings pages (GuiCompositeSettings).
// Sources: decompiled 1.22.7 (GuiDialogInventory.ComposeCreativeInvDialog, CharacterExtraDialogs, CharacterSystem,
// GuiDialogEscapeMenu, GuiCompositeSettings, HotkeyManager); strings from assets/game/lang/en.json.

import * as K from './kit.js';

const { rect, I } = K;
const SH = K.SHELL;

/** UixSelect option value for a string option (same normalisation as _html.js select()). */
const val = (s) => s.toLowerCase().replace(/\W+/g, '-');
/** UixLabel vertically centred in a control-high row. */
const label = (r, html, opts = {}) => K.text(r, html, { nowrap: true, ...opts, style: `line-height:${r.h}px;${opts.style ?? ''}` });

// ---------- creative inventory (GuiDialogInventory, creative mode) ----------

/** config/creativetabs.json order (tabname-*), paddingTop 15 before Flora, Items and Special. */
const CREATIVE_TABS = ['Everything', 'Flora', 'Terrain', 'Decorative', 'Clutter', 'Construction', 'Mechanics', 'Aquatic', 'Items', 'Liquids', 'Tools', 'Clothing', 'Creatures', 'Special'];

/** Search "copper" over Everything: tools, parts, metal items, then the ore blocks per rock type. */
function copperResults() {
  const base = [['Copper pickaxe', 'pickaxe'], ['Copper axe', 'axe'], ['Copper shovel', 'shovel'], ['Copper hoe', 'leaf'], ['Copper saw', 'sword'],
    ['Copper chisel', 'edit'], ['Copper hammer', 'hammer'], ['Copper knife', 'sword'], ['Copper sword', 'sword'], ['Copper spear', 'arrow-up'],
    ['Copper scythe', 'leaf'], ['Copper shears', 'copy'], ['Copper prospecting pick', 'pickaxe'], ['Copper tongs', 'grip'], ['Copper cleaver', 'axe'],
    ['Copper pickaxe head', 'pickaxe'], ['Copper axe head', 'axe'], ['Copper shovel head', 'shovel'], ['Copper hoe head', 'leaf'], ['Copper saw blade', 'sword'],
    ['Copper chisel head', 'edit'], ['Copper hammer head', 'hammer'], ['Copper knife blade', 'sword'], ['Copper sword blade', 'sword'], ['Copper spear head', 'arrow-up'],
    ['Copper ingot', 'coin'], ['Copper plate', 'layers'], ['Copper bits', 'gem'], ['Native copper nugget', 'gem'], ['Malachite nugget', 'gem'],
    ['Copper chain helmet', 'shield'], ['Copper chain body armour', 'shield'], ['Copper chain leggings', 'shield'], ['Copper lantern', 'sun'], ['Copper anvil', 'hammer'],
    ['Copper bell', 'bell'], ['Copper sheet', 'layers'], ['Copper nails and strips', 'grip'], ['Copper door', 'home'], ['Copper trapdoor', 'home']];
  const rocks = ['andesite', 'basalt', 'chalk', 'chert', 'claystone', 'conglomerate', 'granite', 'limestone', 'peridotite', 'sandstone', 'shale', 'slate', 'bauxite', 'halite', 'kimberlite', 'phyllite', 'suevite', 'whitemarble', 'greenmarble', 'redmarble', 'obsidian', 'scoria', 'tuff', 'pumice', 'keratophyre', 'quartzite'];
  const out = base.map(([name, icon]) => [{ name, icon }]);
  for (const kind of ['Native copper ore', 'Malachite ore']) for (const g of ['poor', 'medium', 'rich']) for (const rock of rocks) out.push([{ name: `${g[0].toUpperCase()}${g.slice(1)} ${kind.toLowerCase()} (${rock})`, icon: kind.startsWith('Native') ? 'gem' : 'layers' }]);
  return out.slice(0, 137);
}

function creativeInventory() {
  const cols = 15;
  const visibleRows = 9;
  const results = copperResults();
  const rows = Math.ceil(results.length / cols);
  const H = K.controlHeight();
  const tabsW = 140;
  const gap = SH.padding;
  const grid = K.gridSize(cols, visibleRows);
  const panelW = grid.w + 2 * SH.insetPadding + I.SLOT_GRID_DIALOG.scrollbarGap + I.SLOT_GRID_DIALOG.scrollbarWidth;
  const panelH = grid.h + 2 * SH.insetPadding;
  const s = K.shellSize(tabsW + gap + panelW, H + gap + panelH);
  const c = K.content(s.w, s.h);
  const gx = c.x + tabsW + gap;
  const panel = K.slotPanel(gx, c.y + H + gap, cols, visibleRows, results, { scroll: visibleRows / rows, position: 0 });
  const tabCol = `<div class="mk-abs mk-b4-ctabs" style="${K.px(rect(c.x, c.y, tabsW, c.h))}">${K.tabs(rect(0, 0, tabsW, c.h), CREATIVE_TABS, { vertical: true })}</div>`;
  const body = tabCol
    + K.input(rect(gx, c.y, 250, H), 'copper', { placeholder: 'Search...', label: 'Search' })
    + label(rect(gx + 260, c.y, panel.w - 260, H), `${results.length} results`, { right: true, muted: true })
    + panel.html;
  return K.win({ w: s.w, h: s.h, title: 'Creative Inventory', body });
}

// ---------- character window (converted) with Character / Traits tabs ----------

const GEAR_LEFT = [{ name: 'Hunter cape', icon: 'user' }, { name: 'Hunter poncho', icon: 'user' }, { name: 'Hunter shirt', icon: 'user' }, null, { name: 'Hunter coat', icon: 'user' }, { name: 'Hunter leggings', icon: 'user' }];
const GEAR_RIGHT = [null, { name: 'Leather gloves', icon: 'grip' }, null, { name: 'Hunter boots', icon: 'user' }, null, null];

/**
 * Traits of the Hunter class (CharacterSystem.getClassTraitText, ordered positive first): "trait-*" name (VTML colour
 * #84ff84 / #ff8484 -> success / danger) + "traitwithattributes" (attributes or traitdesc at opacity 0.6).
 */
const TRAITS = [
  [true, 'Focused', '+20% ranged damage, +30% ranged accuracy, +20% ranged distance'],
  [true, 'Resourceful', '+10% animal loot, +25% animal harvesting speed'],
  [true, 'Fleetfooted', '+10% walk speed'],
  [true, 'Bowyer', 'Exclusive craftable <a href="#" data-report="Traits: handbooksearch://crude bow or crude arrow or recurve bow">bows and arrows</a>'],
  [false, 'Farsighted', '-15% melee damage'],
  [false, 'Claustrophobic', '-15% ore drop rate, -10% mining speed'],
];

const traitsHtml = () => TRAITS.map(([pos, name, attrs]) => `<p><span class="${pos ? 'mk-b4-pos' : 'mk-b4-neg'}">&bull; ${name}</span> <span class="mk-b4-dim">(${attrs})</span></p>`).join('');

/** Converted character window (UixCharacterDialogLayout) with live Character / Traits tabs; active = tab index. */
function characterWindow(active = 0) {
  const g = I.characterDialogLayout(K.tabsHeight(), true);
  const top = g.tabs.y + g.tabs.h;
  const local = (r) => rect(r.x - g.tabs.x, r.y - top, r.w, r.h);
  const at = (r) => ({ x: r.x - g.tabs.x, y: r.y - top });
  const column = (r, entries) => entries.map((e, i) => K.slot({ x: r.x - g.tabs.x, y: r.y - top + i * K.PITCH }, e ? [e] : null)).join('');
  const character = K.slot(at(g.armorHead), null) + K.slot(at(g.armorBody), ['chainmail', 1, 0.82]) + K.slot(at(g.armorLegs), null)
    + column(g.leftSlots, GEAR_LEFT) + K.entityPreview(local(g.inset), 'Player model') + column(g.rightSlots, GEAR_RIGHT);
  // Traits handler: rich text at (0, 25) of the vanilla padded area = the content top of the converted window, 385 wide.
  const traits = K.richText(local(rect(g.content.x, g.content.y, g.content.w, 200)), traitsHtml(), { size: 'sm' }).replace('mk-rich', 'mk-rich mk-b4-traits');
  const body = K.tabs(g.tabs, ['Character', 'Traits'], { active, panels: [character, traits], panelHeight: g.height - SH.padding - top });
  return { html: K.win({ w: g.width, h: g.height, title: 'Tyron - Hunter', body }), w: g.width, h: g.height };
}

// ---------- character side panels (CharacterExtraDialogs: environment + stats) ----------

function environmentPanel(width) {
  const lh = K.lineHeight('sm');
  const lines = ['Date: 14. May, Year 2, 09:41', 'Outside Temperature: 14°C', 'Rainfall in this Area: Common'];
  const s = K.shellSize(width - 2 * SH.padding, lines.length * lh);
  const c = K.content(s.w, s.h);
  return { html: K.win({ w: s.w, h: s.h, title: 'Environment', movable: false, body: K.text(c, lines.map(K.esc).join('<br>')) }), h: s.h };
}

function statsPanel(height) {
  const w = 270;
  const c = K.content(w, height);
  const lh = K.lineHeight('sm');
  const pitch = lh + 2;
  const barX = c.x + 96;
  const valueX = c.x + 160;
  let y = c.y;
  const out = [];
  const head = (t) => { out.push(K.text(rect(c.x, y, c.w, lh), t, { medium: true, heading: true })); y += lh + 4; };
  const sat = 1500;
  head('Nutrition');
  for (const [name, v] of [['Fruit', 420], ['Vegetable', 980], ['Grain', 1310], ['Protein', 610], ['Dairy', 0]]) {
    out.push(K.text(rect(c.x, y, barX - c.x - 6, lh), name, { muted: true, nowrap: true }));
    out.push(K.statbar(rect(barX, y + Math.round((lh - 10) / 2), c.x + c.w - barX, 10), { value: v, max: sat, color: 'satiety', lineInterval: sat / 10, valueText: `${v} / ${sat}` }));
    y += pitch;
  }
  y += 12;
  head('Physical');
  const rows = [['Health Points', '12.5 / 15'], ['Satiety', '1120 / 1500'], ['Body Temperature', '36.4°C'], ['', '<span class="mk-b4-wet">+Slightly wet</span>'],
    ['Walk speed', '110%'], ['Healing effectiveness', '100%'], ['Hunger rate', '100%'], ['Ranged Accuracy', '130%'], ['Ranged Charge Speed', '100%']];
  for (const [name, value] of rows) {
    if (name) {
      out.push(K.text(rect(c.x, y, valueX - c.x - 6, lh), name, { muted: true, nowrap: true }));
      out.push(K.text(rect(valueX, y, c.x + c.w - valueX, lh), value, { right: true, nowrap: true }));
    } else {
      out.push(K.text(rect(c.x, y, c.w, lh), value, { nowrap: true }));
    }
    y += pitch;
  }
  return K.win({ w, h: height, title: 'Stats', movable: false, body: out.join('') });
}

function characterPanels() {
  const ch = characterWindow(0);
  const gap = 10;
  const env = environmentPanel(ch.w);
  const statsH = ch.h + gap + env.h;
  const stats = statsPanel(statsH);
  const place = (x, y, html) => `<div class="mk-abs" style="left:${x}px;top:${y}px">${html}</div>`;
  return `<div class="mk-b4-stack" style="width:${ch.w + gap + 270}px;height:${statsH}px">${place(0, 0, ch.html)}${place(0, ch.h + gap, env.html)}${place(ch.w + gap, 0, stats)}</div>`;
}

// ---------- escape menu (GuiDialogEscapeMenu) ----------

/** buttons: [label, variant, gapBefore] (vanilla MenuButton rows: back / settings tight, LAN + guide group, leave apart). */
function escapeMenu({ heading, hosting = '', buttons }) {
  const w = 330 + 2 * SH.padding;
  const H = K.controlHeight();
  const x = SH.padding;
  let y = SH.padding;
  const out = [];
  const hl = K.lineHeight('xl');
  out.push(K.text(rect(x, y, 330, hl), K.esc(heading), { size: 'xl', heading: true, center: true }));
  y += hl + 6;
  if (hosting) {
    const sl = K.lineHeight('sm');
    out.push(K.richText(rect(x, y, 330, sl), hosting).replace('mk-rich', 'mk-rich mk-b4-center'));
    y += sl + 6;
  }
  y += 10;
  for (const [text, variant, gapBefore] of buttons) {
    y += gapBefore;
    out.push(K.button(rect(x, y, 330, H), text, { variant, report: `Escape menu: ${text}` }));
    y += H + 8;
  }
  const h = y - 8 + SH.padding;
  return K.win({ w, h, title: null, body: out.join('') });
}

function escapeMenus() {
  const sp = escapeMenu({
    heading: 'Game is now Paused',
    buttons: [['Back to Game', 'primary', 0], ['Settings', 'secondary', 0], ['Open to LAN', 'secondary', 16], ['Survival Guide', 'secondary', 0], ['Save & Leave world', 'outline', 24]],
  });
  const lan = escapeMenu({
    heading: 'Game is still running',
    hosting: 'Hosting local game (<a href="#" data-report="Escape menu: Hosting local game at 192.168.1.24">click to reveal ip</a>)',
    buttons: [['Back to Game', 'primary', 0], ['Settings', 'secondary', 0], ['Open to Internet', 'secondary', 16], ['Command Handbook', 'secondary', 0], ['Save & Leave world', 'outline', 24]],
  });
  return `<div class="mk-row">${sp}${lan}</div>`;
}

// ---------- in-game settings (GuiCompositeSettings, not on the main screen) ----------

const SETTINGS_TABS = ['Graphics', 'Mouse', 'Controls', 'Accessibility', 'Sound', 'Interface', 'Dev'];
const SETTINGS_W = 900;
const PITCH_ROW = 42;

let outputId = 0;
/** UixSlider + value text right of it (the playground slider writes its formatted value into the output). */
function sliderRow(r, name, opts) {
  const id = `mk-b4-out-${++outputId}`;
  const ow = 84;
  return K.slider(rect(r.x, r.y, r.w - ow - 8, r.h), { label: name, ...opts, output: id })
    + `<output class="mk-abs mk-b4-out" id="${id}" style="${K.px(rect(r.x + r.w - ow, r.y, ow, r.h))};line-height:${r.h}px"></output>`;
}

/** Setting rows: [label, 'switch', on] | [label, 'slider', {min, max, step, value, format}] | [label, 'select', options, value]. */
function settingRows(x, y, w, rows, { labelW = 210 } = {}) {
  const H = K.controlHeight();
  return rows.map((row, i) => {
    const ry = y + i * PITCH_ROW;
    const [name, kind, a, b] = row;
    const c = rect(x + labelW + 12, ry, w - labelW - 12, H);
    let ctrl = '';
    if (kind === 'switch') ctrl = K.switchRow(rect(c.x, c.y, 44, H), '', a);
    else if (kind === 'slider') ctrl = sliderRow(c, name, a);
    else if (kind === 'select') ctrl = K.dropdown(c, name, a, val(b));
    return label(rect(x, ry, labelW, H), K.esc(name)) + ctrl;
  }).join('');
}

const columnHead = (x, y, w, t, extra = '') => K.text(rect(x, y, w, K.lineHeight('sm')), K.esc(t), { medium: true, heading: true, muted: true }) + extra;

function graphicsPage(w) {
  const colW = (w - 30) / 2;
  const rx = colW + 30;
  const top = K.lineHeight('sm') + 10;
  const presets = ['Custom', 'Absolute Minimum', 'Pathetic', 'Ultra Low', 'Very Low', 'Low', 'Medium', 'High', 'Very High', 'Ultra High', 'Glorious', 'Absolute Maximum'];
  const left = settingRows(0, top, colW, [
    ['Quality Preset', 'select', presets, 'High'],
    ['View Distance', 'slider', { min: 32, max: 1536, step: 32, value: 384, format: '{v} blocks' }],
    ['AO+Smoothlight', 'switch', true],
    ['FXAA', 'switch', true],
    ['Waving Foliage', 'switch', true],
    ['Bloom', 'switch', true],
    ['Clouds', 'select', ['Off', 'Volumetric', 'Classic'], 'Volumetric'],
    ['God Rays', 'switch', false],
    ['Particles', 'slider', { min: 0, max: 100, value: 70, format: '{v}%' }],
    ['Dynamic Lights', 'switch', true],
  ]);
  const right = settingRows(rx, top, colW, [
    ['Gamma', 'slider', { min: 30, max: 300, value: 110, format: '{v}%' }],
    ['Dynamic color grading', 'switch', true],
    ['Contrast', 'slider', { min: 0, max: 200, value: 100, format: '{v}%' }],
    ['Sepia', 'slider', { min: 0, max: 100, value: 20, format: '{v}%' }],
    ['Ambient Bloom', 'slider', { min: 0, max: 100, value: 20, format: '{v}%' }],
    ['Field of View', 'slider', { min: 20, max: 160, value: 90, format: '{v}°' }],
    ['Window Mode', 'select', ['Windowed', 'Fullscreen', 'Maximized Borderless', 'Fullscreen + Always on top'], 'Maximized Borderless'],
    ['Max FPS', 'slider', { min: 15, max: 361, value: 144, format: '{v}' }],
    ['VSync Mode', 'select', ['Off', 'On', 'On + Sleep'], 'Off'],
  ]);
  const more = K.richText(rect(rx + colW / 2, 0, colW / 2, K.lineHeight('sm')), '<a href="#" data-report="Settings: Advanced Settings">Advanced Settings</a>').replace('mk-rich', 'mk-rich mk-b4-right');
  return columnHead(0, 0, colW, 'Graphics Quality') + columnHead(rx, 0, colW / 2, 'Appearance / Other') + more + left + right;
}

function mousePage(w) {
  return settingRows(0, 0, Math.min(w, 640), [
    ['Mouse sensitivity', 'slider', { min: 1, max: 200, value: 50, format: '{v}%' }],
    ['Mouse move smoothing', 'slider', { min: 0, max: 95, value: 0, format: '{v}%' }],
    ['Mouse wheel sensitivity', 'slider', { min: 1, max: 100, value: 10, format: '{v}' }],
    ['Direct mouse mode', 'switch', false],
    ['Invert Y Axis', 'switch', false],
    ['Item collect mode', 'select', ['Always collect items', 'Only collect items when sneaking'], 'Always collect items'],
  ], { labelW: 230 });
}

/** HotkeyManager defaults grouped like LoadKeyCombinations (mouse click modifiers hidden while locked to sneak / sprint). */
const KEY_GROUPS = [
  ['Movement controls', [['Walk forward', 'W'], ['Walk backward', 'S'], ['Walk left', 'A'], ['Walk right', 'D'], ['Sneak', 'Left Shift'], ['Sprint', 'Left Ctrl'], ['Jump', 'Space'], ['Sit down', 'G']]],
  ['Actions', [['Open Inventory', 'E'], ['Open character Inventory', 'C'], ['Drop one item', 'Q'], ['Drop all items', 'Ctrl+Q'], ['Select Tool Mode', 'F']]],
  ['In-game Help and Overlays', [['Show/Hide distance to spawn', 'Ctrl+V'], ['Show/Hide block and entity info overlay', 'Ctrl+B'], ['Show/Hide block and entity interaction info overlay', 'Ctrl+N']]],
  ['User interface', [['Show/Hide escape menu dialog', 'Escape'], ['Hide/Show HUD', 'F4'], ['First-, Third-person or Overhead camera', 'F5'], ['Chat: Begin Typing', 'T'], ['Chat: Show/Hide chat dialog', 'Tab'], ['Open Macro Editor', 'Ctrl+M'], ['Take screenshot', 'F12']]],
  ['Hotkeys', [['Flip left/right hand contents', 'X'], ['Select Hotbar Slot 1', '1'], ['Select Hotbar Slot 2', '2'], ['Select Hotbar Slot 3', '3']]],
];

const keyCaps = (combo) => combo.split('+').map(K.kbd).join('<span class="mk-plus">+</span>');

/** Local stand-in for UixConfigList (key controls list): group headings + name / key rows, clipped in an inset with a scrollbar. */
function configList(r, groups, { active = '' } = {}) {
  const D = I.SLOT_GRID_DIALOG;
  const box = rect(r.x, r.y, r.w - D.scrollbarGap - D.scrollbarWidth, r.h);
  const rows = groups.map(([title, items]) => `<p class="mk-b4-cfg__head">${K.esc(title)}</p>`
    + items.map(([name, key]) => `<div class="mk-b4-cfg__row${name === active ? ' is-active' : ''}" data-report="Key controls: ${K.esc(name)}"><span>${K.esc(name)}</span><span>${keyCaps(key)}</span></div>`).join('')).join('');
  const count = groups.reduce((n, [, items]) => n + items.length + 1, 0);
  const rowH = 30;
  const fraction = Math.min(1, (r.h - 2 * SH.insetPadding) / (count * rowH));
  return K.inset(box) + `<div class="mk-abs mk-b4-cfg" style="${K.px(rect(box.x + SH.insetPadding, box.y + SH.insetPadding, box.w - 2 * SH.insetPadding, box.h - 2 * SH.insetPadding))}">${rows}</div>`
    + K.scrollbar(rect(box.x + box.w + D.scrollbarGap, r.y, D.scrollbarWidth, r.h), fraction, 0);
}

function controlsPage(w, h) {
  const H = K.controlHeight();
  const listY = 2 * PITCH_ROW;
  const listH = h - listY - H - 10;
  return K.switchRow(rect(0, 0, w, H), 'Mouse click modifiers locked to Sneak/Sprint keys', true)
    + label(rect(0, PITCH_ROW, 120, H), 'Key Controls')
    + K.input(rect(130, PITCH_ROW, 300, H), '', { placeholder: 'Search...', label: 'Search key controls' })
    + configList(rect(0, listY, w, listH), KEY_GROUPS, { active: 'Sit down' })
    + K.button(rect(0, h - H, 150, H), 'Reset Controls', { report: 'Settings: Reset Controls' })
    + K.button(rect(w - 170, h - H, 170, H), 'Open Macro Editor', { report: 'Settings: Open Macro Editor' });
}

function accessibilityPage(w) {
  const lh = K.lineHeight('sm');
  return K.text(rect(0, 0, w, lh), 'For the full experience we recommend leaving these settings unchanged, unless they cause discomfort to you.', { muted: true })
    + settingRows(0, lh + 14, Math.min(w, 640), [
      ['Toggle Sprint', 'switch', false],
      ['View Bobbing', 'switch', true],
      ['Camera shake strength', 'slider', { min: 0, max: 100, value: 100, format: '{v}%' }],
      ['Wireframe thickness', 'slider', { min: 1, max: 16, value: 2, format: '{v}' }],
      ['Wireframe colors', 'select', ['Preset 1', 'Preset 2', 'Preset 3'], 'Preset 1'],
      ['Glitch strength waviness', 'slider', { min: 0, max: 100, value: 100, format: '{v}%' }],
    ], { labelW: 230 });
}

function soundPage(w) {
  const pct = (value) => ({ min: 0, max: 100, value, format: '{v}%' });
  return settingRows(0, 0, Math.min(w, 640), [
    ['Master Sound level', 'slider', pct(100)],
    ['Effects Sound level', 'slider', pct(90)],
    ['Entity Sound level', 'slider', pct(100)],
    ['Ambient Sound level', 'slider', pct(80)],
    ['Weather Sound level', 'slider', pct(100)],
    ['Music level', 'slider', pct(55)],
    ['Music frequency', 'select', ['Rarely', 'Sometimes', 'Often', 'Very often'], 'Sometimes'],
    ['Directional Audio', 'switch', true],
    ['Output device', 'select', ['Default device', 'Speakers (Realtek(R) Audio)', 'Headphones (USB Audio)'], 'Default device'],
  ], { labelW: 230 });
}

function interfacePage(w) {
  const colW = (w - 30) / 2;
  return settingRows(0, 0, colW, [
    ['GUI Scale', 'slider', { min: 50, max: 400, step: 25, value: 150, format: '{v}%' }],
    ['Language', 'select', ['English', 'Deutsch', 'Français', 'Español', 'Polski', 'Русский'], 'English'],
    ['Auto show/hide chat', 'switch', true],
    ['Auto open Chat only on current group', 'switch', false],
    ['Block info overlay', 'switch', true],
    ['Block interaction help', 'switch', true],
  ], { labelW: 250 }) + settingRows(colW + 30, 0, colW, [
    ['Coordinate overlay', 'switch', false],
    ['Minimap', 'switch', true],
    ['Immersive Mouse Mode', 'switch', false],
    ['Immersive First person Mode', 'switch', false],
    ['First person hands Y-Position', 'slider', { min: -100, max: 100, value: 0, format: '{v}' }],
    ['First person hands FoV', 'slider', { min: 60, max: 110, value: 75, format: '{v}°' }],
    ['Developer Mode', 'switch', true],
  ], { labelW: 230 });
}

function devPage(w) {
  return settingRows(0, 0, Math.min(w, 520), [
    ['Error Reporter', 'switch', false],
    ['Extended Debug Info', 'switch', false],
    ['OpenGL Debug Mode', 'switch', false],
    ['OpenGL Error Checking', 'switch', true],
    ['Texture Dispose Debug', 'switch', false],
    ['VAO Dispose Debug', 'switch', false],
    ['Sound Dispose Debug', 'switch', false],
    ['Slightly faster startup time', 'switch', false],
  ], { labelW: 260 });
}

/** In-game settings frame: header UixTabs (vanilla toggle-button row) + Back, one page per tab (switched in mount). */
function settings(active) {
  const H = K.controlHeight();
  const c = K.content(SETTINGS_W, 0, { title: false });
  const backW = 90;
  const strip = rect(c.x, c.y, c.w - backW - 12, K.tabsHeight());
  const pageY = strip.y + strip.h + 14;
  const pageH = 11 * PITCH_ROW - 6;
  const h = pageY + pageH + SH.padding;
  const pages = [graphicsPage(c.w), mousePage(c.w), controlsPage(c.w, pageH), accessibilityPage(c.w), soundPage(c.w), interfacePage(c.w), devPage(c.w)];
  const body = K.tabs(strip, SETTINGS_TABS, { active })
    + K.button(rect(c.x + c.w - backW, strip.y + Math.round((strip.h - H) / 2), backW, H), 'Back', { variant: 'outline', report: 'Settings: Back (to the escape menu)' })
    + pages.map((p, i) => `<div class="mk-abs mk-b4-page" data-b4-page="${i}" style="${K.px(rect(c.x, pageY, c.w, pageH))}"${i === active ? '' : ' hidden'}>${p}</div>`).join('');
  return K.win({ w: SETTINGS_W, h, title: null, body, cls: 'mk-b4-settings' });
}

function mountSettings(card) {
  card.querySelectorAll('.mk-b4-settings').forEach((win) => {
    const pages = [...win.querySelectorAll('[data-b4-page]')];
    win.querySelectorAll('.uix-tabs [role=tab]').forEach((tab, i) => tab.addEventListener('click', () => pages.forEach((p, j) => { p.hidden = j !== i; })));
  });
}

// ---------- specs ----------

export const css = `
.mk-b4-stack { position: relative; flex: none; }
.mk-b4-ctabs .uix-tabs--vertical { display: block; height: 100%; }
.mk-b4-ctabs .uix-tabs__list { height: 100%; box-sizing: border-box; }
.mk-b4-ctabs .uix-tab--vertical { width: 100%; height: calc(var(--uix-space-base) * 7.5); flex: none; }
.mk-b4-ctabs .uix-tab:nth-of-type(2), .mk-b4-ctabs .uix-tab:nth-of-type(9), .mk-b4-ctabs .uix-tab:nth-of-type(14) { margin-top: calc(var(--uix-space-base) * 2.5); }
.mk-b4-traits p { margin: 0 0 0.35em; }
.mk-b4-pos { color: var(--uix-color-success); }
.mk-b4-neg { color: var(--uix-color-danger); }
.mk-b4-dim { opacity: 0.6; }
.mk-b4-wet { color: var(--uix-color-focus-ring); }
.mk-b4-center { text-align: center; }
.mk-b4-right { text-align: right; }
.mk-b4-page > .mk-place { align-items: center; }
.mk-b4-page > .uix-iface-inset { position: absolute; box-sizing: border-box; }
.mk-b4-out { text-align: right; font-size: var(--uix-text-sm); font-variant-numeric: tabular-nums; color: var(--uix-color-text-muted); white-space: nowrap; }
.mk-b4-cfg { overflow: hidden; font-size: var(--uix-text-sm); }
.mk-b4-cfg__head { margin: 0; height: 30px; line-height: 30px; padding: 0 8px; color: var(--uix-color-text-muted); font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); }
.mk-b4-cfg__row { display: flex; align-items: center; justify-content: space-between; gap: 12px; height: 30px; padding: 0 8px 0 20px; border-radius: var(--uix-radius-sm); cursor: pointer; }
.mk-b4-cfg__row:hover { background: color-mix(in srgb, var(--uix-color-surface-raised) 70%, transparent); }
.mk-b4-cfg__row.is-active { background: color-mix(in srgb, var(--uix-color-primary) 22%, transparent); box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--uix-color-primary) 55%, transparent); }
.mk-b4-cfg__row > span:last-child { display: inline-flex; align-items: center; gap: 2px; }
`;

export default [
  {
    id: 'b4-creative', title: 'Creative inventory', vanilla: 'GuiDialogInventory (creative)', assembly: 'Lib', priority: 'P1', difficulty: 'L',
    controls: ['UixCard', 'UixNavList', 'UixTextInput', 'UixItemSlotGrid', 'UixScrollbar', 'UixLabel'], gaps: [],
    note: 'Composer <code>inventory-creative</code>, keys kept: <code>verticalTabs</code> / <code>verticalTabsR</code> (&gt; 16 tabs), <code>slotgrid</code> (15 cols, 9 visible rows), <code>scrollbar</code>, <code>searchbox</code>, <code>searchResults</code>. The vertical tabs move from outside the left edge into the card (group gaps from creativetabs.json paddingTop); the "N results" text sits right of the search box.',
    render: creativeInventory,
  },
  {
    id: 'b4-charpanels', title: 'Character side panels (environment + stats)', vanilla: 'CharacterExtraDialogs', assembly: 'Ess', priority: 'P1', difficulty: 'S-M',
    controls: ['UixCard', 'UixLabel', 'UixTabs', 'UixItemSlotGrid'], gaps: ['statbar', 'richtext', 'entitypreview'],
    note: 'Composers <code>environment</code> (key <code>dyntext</code>) below the converted character window and <code>playerstats</code> right of it, spanning both; no Movable switch (they follow the character window), close = the character dialog close. Nutrition bars keep keys <code>fruitBar</code>..<code>dairyBar</code> with a tick every max saturation / 10; <code>bodytemp</code> stays rich text, the wetness line maps #1097b4 to the focus-ring token.',
    render: characterPanels,
  },
  {
    id: 'b4-traits', title: 'Traits tab', vanilla: 'CharacterSystem (composeTraitsTab)', assembly: 'Surv', priority: 'P1', difficulty: 'S',
    controls: ['UixCard', 'UixTabs'], gaps: ['richtext'],
    note: 'Mod tab handler inside the converted character window: one VTML line per trait (positive first), the trait colours #84ff84 / #ff8484 map to success / danger, attributes at 60 % opacity, handbook search link in the Bowyer line. Switch tabs live.',
    render: () => characterWindow(1).html,
  },
  {
    id: 'b4-escape', title: 'Escape menu', vanilla: 'GuiDialogEscapeMenu', assembly: 'Lib', priority: 'P1', difficulty: 'M',
    controls: ['UixCard', 'UixLabel', 'UixButton'], gaps: ['richtext'],
    note: 'No title bar (vanilla), 330 wide. Left: singleplayer survival (paused). Right: opened to LAN in creative ("still running", hosting rich text with the reveal-ip link, Open to Internet, Command Handbook). Groups keep the vanilla MenuButton spacing; Back to Game primary, Save &amp; Leave outline.',
    render: escapeMenus,
  },
  {
    id: 'b4-settings', title: 'In-game settings (graphics)', vanilla: 'GuiCompositeSettings (in-game)', assembly: 'Lib', priority: 'P1', difficulty: 'L',
    controls: ['UixCard', 'UixTabs', 'UixButton', 'UixLabel', 'UixSwitch', 'UixSlider', 'UixSelect'], gaps: [],
    note: 'Composer <code>gamesettings-*ingame</code>, no title bar. The toggle-button row (keys graphics / mouse / controls / accessibility / sounds / interface / developer) becomes UixTabs with Back at its right end; Dev only in developer mode. Pages: label column + control column, two columns where vanilla has two. All tabs switch live.',
    render: () => settings(0),
    mount: mountSettings,
  },
  {
    id: 'b4-settings-controls', title: 'In-game settings (controls)', vanilla: 'GuiCompositeSettings (controls page)', assembly: 'Lib', priority: 'P1', difficulty: 'L',
    controls: ['UixTabs', 'UixSwitch', 'UixTextInput', 'UixConfigList', 'UixPanel', 'UixScrollbar', 'UixButton'], gaps: [],
    note: 'Key controls: <code>separateCtrl</code> switch, <code>searchField</code>, <code>configlist</code> in an inset with <code>scrollbar</code> (groups from HotkeyManager; Mouse click modifiers hidden while locked to Sneak/Sprint), Reset Controls / Open Macro Editor (in-game only). The highlighted row is waiting for a key (hotkey capture).',
    render: () => settings(2),
    mount: mountSettings,
  },
];
