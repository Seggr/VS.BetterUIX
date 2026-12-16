// Main-menu Settings screen (FEAT-0062; C#: BetterUIX/Vanilla/MainMenu/SettingsScreen, GuiScreenUixSettings): the in-game BetterUIX
// settings window (FEAT-0056, UixSettingsPages / UixSettingsWindowLayout) shown on the main menu, in the area right of the floating
// ornate buttons and above the bottom bar (UixMainMenuSettingsLayout). Every vanilla main-menu setting and action is present
// (GuiScreenSettings + GuiCompositeSettings with onMainScreen = true); the rows the main menu adds, changes or leaves out are marked
// (toggle above the mock). The welcome screen mock shows the same window in its Settings state (mainMenuSettingsWelcomeScreen).
// Reuses the in-game mock's row / control builders and the welcome screen's bar + sizes from ./interfaces.js (imported, not
// copied); geometry comes from js/interfaces.js (settings window ports) and ../mainmenu-settings-consts.js (main-menu layout).

import { btn, esc, icon, search, section } from './_html.js';
import { initWidgets } from '../widgets/index.js';
import { applyOrnateCapShift, loadOrnatePalettes, ornateBtn, ornateShadowVars } from '../ornate.js';
import * as I from '../interfaces.js';
import { MAIN_MENU_SETTINGS, mainMenuSettingsLayout, settingsWindowLayoutForSize } from '../mainmenu-settings-consts.js';
import {
  fonts, item, windowHtml, layoutTitleBar, settingsControl, settingsControlSize, settingsTextHeight,
  mainMenuBar, MM_SIZES, MM_SIDEBAR, MM_BUTTONS, MM_BUTTON_H, MM_FIT_WIDTH,
} from './interfaces.js';
import { safeScale } from '../pixel.js';
import { navListPreferredWidth } from '../controls-consts.js';

// ---------- sample model (labels / short descriptions = vanilla en.json; values are samples) ----------

/** Main-menu difference tags: menu = the main menu adds it, differs = behaves differently there, ingame = in game only (absent on the menu). */
const TAGS = {
  menu: 'Main menu only',
  differs: 'Differs on the main menu',
  ingame: 'In game only (not on the main menu)',
};

const sw = (id, label, desc, on, x = {}) => ({ id, label, desc, kind: 'switch', on, ...x });
const sl = (id, label, desc, min, max, step, value, format, x = {}) => ({ id, label, desc, kind: 'slider', min, max, step, value, format, ...x });
const sel = (id, label, desc, options, value, x = {}) => ({ id, label, desc, kind: 'select', options, value, ...x });
const hk = (code, label, keys, x = {}) => ({ id: `hotkey-${code}`, label, kind: 'hotkey', keys, ...x });
const note = (id, label, x = {}) => ({ id, label, kind: 'note', ...x });
const button = (id, label, desc, text, x = {}) => ({ id, label, desc, kind: 'button', text, ...x });
const menu = (tag, text) => ({ menu: { tag, text } });

const PERCENT = '{v}%';
const LEVEL = (id, label, value) => sl(id, label, null, 0, 100, 1, value, PERCENT);

const PAGES = [
  {
    id: 'graphics', title: 'Graphics', icon: 'eye', sections: [
      ['', [sw('moreGfxOptions', 'Advanced Settings', null, false)]],
      ['Graphics Quality', [
        sel('graphicsPreset', 'Quality Preset', null, ['Custom', 'Very Low', 'Low', 'Medium', 'High', 'Ultra High'], 'High'),
        sl('viewDistanceSlider', 'View Distance', 'How far you can see.', 32, 1536, 32, 384, '{v} blocks',
          menu('differs', 'No multiplayer alarm zone (vanilla MaxViewDistanceAlarmValue is null on the menu) and the single player help text ("... high fps and memory cost").')),
        sw('smoothShadowsLever', 'AO+Smoothlight', 'Produces smooth shadow transitions and block-level ambient occlusion.', true, { adv: true }),
        sw('FxaaSwitch', 'FXAA', 'FXAA smoothens out the edges of the scene.', true, { adv: true }),
        sw('wavingFoliageSwitch', 'Waving Foliage', 'Toggles whether the grass should wave in the wind.', true, { adv: true }),
        sw('liquidFoamEffectSwitch', 'Foam and shiny effect', 'Toggles the reflective surfaces on various blocks and the foam, ripple and specular effects on water.', true, { adv: true }),
        sw('BloomSwitch', 'Bloom', 'Enables/Disables Block Bloom and Ambient Bloom.', true, { adv: true }),
        sel('clouds', 'Clouds', 'Off: Fastest', ['Off', 'Volumetric', 'Classic'], 'Volumetric', { adv: true }),
        sw('godraySwitch', 'God Rays', 'Toggles the crepuscular rays effect.', false, { adv: true }),
        sel('ssaoSlider', 'SSAO', 'SSAO adds ambient occlusion to fine geometry at sub-block level, giving the scene a greater sense of depth.',
          ['Off', 'Medium quality', 'High quality'], 'Medium quality',
          { adv: true, ...menu('differs', 'A change rebuilds the frame buffers and reloads the shaders at once on the menu (vanilla: only when !IsIngame; the in-game pages already branch on it).') }),
        sel('shadowsSlider', 'Shadows', 'Toggles dynamic shadows quality.', ['Off', 'Low quality', 'Medium quality', 'High quality', 'Very high quality'], 'Medium quality', { adv: true }),
        sl('particleSlider', 'Particles', 'Controls the Ambient Particle density level and sets an upper limit for the amount of particles alive at the same time.', 0, 100, 2, 80, PERCENT, { adv: true }),
        sl('dynamicLightsSlider', 'Dynamic Lights', 'Maximum number of mobile light sources, notable fps cost when using more than a dozen lights', 0, 100, 1, 20, '{v} light sources', { adv: true }),
        sl('resolutionSlider', 'Resolution', 'Lets you increase/decrease the pixel resolution.', 25, 100, 25, 100, PERCENT, { adv: true }),
      ]],
      ['Appearance / Other', [
        sl('gammaSlider', 'Gamma', 'The overall gamma of the scene.', 30, 300, 5, 110, PERCENT),
        sw('dynamicColorGradingSwitch', 'Dynamic color grading', 'Adjusts Sepia and Contrast value based on the current in-world environment.', true,
          menu('differs', 'No world on the menu: contrast and sepia show the shader uniforms once and need no per-frame refresh (in game the window ticker calls vanilla Refresh()).')),
        sl('contrastSlider', 'Contrast', 'Changes the overall contrast (lightness) of the scene.', 100, 200, 10, 120, PERCENT, { disabled: true }),
        sl('sepiaSlider', 'Sepia', 'Changes the overall sepia of the scene.', 0, 100, 5, 20, PERCENT, { disabled: true }),
        sl('ambientBloomSlider', 'Ambient Bloom', 'Requires Bloom to be on.', 0, 100, 10, 50, PERCENT),
        sl('fovSlider', 'Field of View', 'How wide you can see.', 20, 150, 1, 70, '{v}°'),
      ]],
      ['Display', [
        sel('windowModeSwitch', 'Window Mode', null, ['Windowed', 'Fullscreen', 'Maximized Borderless', 'Fullscreen + Always on top'], 'Maximized Borderless'),
        sl('maxFpsSlider', 'Max FPS', "Limits the game's max FPS, for smoother framerate even if below the maximum possible.", 15, 241, 1, 75, '{v}', { adv: true }),
        sel('vsyncMode', 'VSync Mode', 'Off: No hardware VSync.', ['Off', 'On', 'On + Sleep'], 'Off', { adv: true }),
        sel('windowBorder', 'Window Border', null, ['Resizable', 'Fixed', 'Hidden'], 'Resizable', { adv: true }),
      ]],
      ['Performance', [
        sel('optimizeRamMode', 'Optimize RAM', 'Advisable at high view distance settings, but you can disable this if you have plenty of RAM to spare.',
          ['Optimize somewhat', 'Aggressively optimize ram'], 'Optimize somewhat', { adv: true }),
        sw('occlusionCullingSwitch', 'Occlusion culling', 'Enabling this should give you better fps.', true, { adv: true }),
        sl('lodbiasfarSlider', 'Far LOD bias', 'A percentage value of view distance (capped to 640) to the player at which some geometry no longer renders.', 35, 100, 1, 67, PERCENT, { adv: true }),
      ]],
    ],
  },
  {
    id: 'mouse', title: 'Mouse', icon: 'mouse-pointer', sections: [
      ['Mouse', [
        sl('mouseSensivitySlider', 'Mouse sensitivity', null, 1, 200, 5, 50, PERCENT),
        sl('mouseSmoothingSlider', 'Mouse move smoothing', null, 0, 95, 5, 70, PERCENT),
        sl('mouseWheelSensivitySlider', 'Mouse wheel sensitivity', null, 0.1, 10, 0.1, 1, '{v}x'),
        sw('directMouseModeSwitch', 'Direct mouse mode', 'Affects how mouse movements control the camera view direction.', false),
        sw('invertYAxisSwitch', 'Invert Y Axis', null, false),
        sel('itemCollectionMode', 'Item collect mode', null, ['Always collect items', 'Only collect items when sneaking'], 'Always collect items'),
      ]],
      ['Mouse Controls', [
        note('mousecontrols-note', 'The Primary mouse button (break blocks, attack) is normally the Left button. The Second mouse button (place blocks, use) is normally the Right button.'),
        note('mousecontrols-mainmenuwarning', 'Note: Changes to the mouse button controls have no effect in the Main Menu, only in game.',
          menu('menu', 'Vanilla shows this line only on the main menu (lang mousecontrols-mainmenuwarning, AddIf(onMainscreen)).')),
        hk('primarymouse', 'Primary mouse button', 'Left mouse'),
        hk('secondarymouse', 'Secondary mouse button', 'Right mouse'),
        hk('middlemouse', 'Middle mouse button', 'Middle mouse'),
      ]],
    ],
  },
  {
    id: 'controls', title: 'Controls', icon: 'settings', sections: [
      ['Key Controls', [
        sw('separateCtrl', 'Mouse click modifiers locked to Sneak/Sprint keys', 'Affects e.g. Shift + click mouse actions - do you want to use the Shift key there or do you want to use the Sneak key?', true),
        button('resetControls', 'Reset Controls', 'Really reset key controls to default settings?', 'Reset Controls', { danger: true }),
        { id: 'macroEditor', kind: 'ingame', label: 'Open Macro Editor', ...menu('ingame', 'Vanilla adds the button only when handler.IsIngame (GuiScreenSettings.OnMacroEditor throws); the macro editor needs a world.') },
      ]],
      ['Movement controls', [
        hk('walkforward', 'Walk forward', 'W'), hk('walkbackward', 'Walk backward', 'S'), hk('walkleft', 'Walk left', 'A'), hk('walkright', 'Walk right', 'D'),
        hk('sneak', 'Sneak', 'Left Shift'), hk('sprint', 'Sprint', 'Left Control'), hk('jump', 'Jump', 'Space'),
        hk('sitdown', 'Sit down', 'E', { conflict: '(same as Open Inventory)' }),
      ]],
      ['Mouse click modifiers', [hk('shift', 'Shift-click', 'Left Shift'), hk('ctrl', 'Ctrl-click', 'Left Control')], { unlockedOnly: true }],
      ['Actions', [hk('inventorydialog', 'Open Inventory', 'E', { conflict: '(same as Sit down)' }), hk('dropitem', 'Drop one item', 'Q'), hk('dropitems', 'Drop all items', 'CTRL + Q')]],
      ['User interface & More', [
        hk('chatdialog', 'Open Chat', 'T'), hk('worldmapdialog', 'Open World Map', 'M'),
        hk('bettermods-profiles', 'Mod Profiles', '?', menu('differs', 'Mod hotkeys (here BetterMods, unbound) are listed whenever the hotkey manager holds them; mods register them in StartClientSide, so a cold main menu lists only vanilla hotkeys (same as vanilla).')),
      ]],
    ],
  },
  {
    id: 'accessibility', title: 'Accessibility', icon: 'user', sections: [
      ['Accessibility', [
        note('accessibility-notes', 'For the full experience we recommend leaving these settings unchanged, unless they cause discomfort to you.'),
        sw('toggleSprint', 'Toggle Sprint', 'Eliminates the need to keep holding down the Sprint button to sprint', false),
        sw('viewBobbingSwitch', 'View Bobbing', 'Up and Down motion of the camera while walking.', true),
        sl('cameraShakeSlider', 'Camera shake strength', 'Adjust camera shake strength for various effects such as freezing, getting hurt, after teleporting and other sources', 0, 100, 1, 100, PERCENT),
        sl('wireframethicknessSlider', 'Wireframe thickness', 'Determines the thickness of the block selection box and the gridlines when knapping, clayforming, smithing or chiseling', 0.5, 8, 0.5, 1, '{v}x'),
        sel('wireframecolorsDropdown', 'Wireframe colors', 'Determines the colors for the wireframe gridlines when knapping, clayforming, or smithing.', ['Preset 1', 'Preset 2', 'Preset 3'], 'Preset 1',
          menu('differs', 'Saved only: the live colour update (Api.ColorPreset?.OnUpdateSetting) has nothing to update on the menu.')),
        sl('instabilityWavingStrengthSlider', 'Glitch strength waviness', 'Determines the intensity of the waviness during low temporal stability situations', 0, 150, 1, 100, PERCENT),
      ]],
    ],
  },
  {
    id: 'sounds', title: 'Sound', icon: 'bell', sections: [
      ['Sound', [
        LEVEL('mastersoundLevel', 'Master Sound level', 100), LEVEL('soundLevel', 'Effects Sound level', 80), LEVEL('entitySoundLevel', 'Entity Sound level', 100),
        LEVEL('ambientSoundLevel', 'Ambient Sound level', 70), LEVEL('weatherSoundLevel', 'Weather Sound level', 80), LEVEL('musicLevel', 'Music level', 60),
        sel('musicFrequency', 'Music frequency', null, ['Rarely', 'Sometimes', 'Often', 'Very often'], 'Sometimes'),
      ]],
      ['Output', [
        sw('hrtfmode', 'Directional Audio', 'Enables HRTF audio, which can place sounds in 360° around the player.', false),
        sel('audiooutputdevice', 'Output device', null, ['Default', 'Speakers (Realtek Audio)', 'Headphones (USB Audio)'], 'Default'),
      ]],
    ],
  },
  {
    id: 'interface', title: 'Interface', icon: 'panel-top', sections: [
      ['Interface', [
        sl('guiScaleSlider', 'GUI Scale', 'Size of all GUI elements, tweak if your dialogs are too small or too big', 50, 200, 12.5, 100, PERCENT,
          menu('differs', 'Commit on release: vanilla marks every composer for recompose; the screen also rebuilds the menu sidebar (MainMenuHost.Recompose) and this window re-places itself at the new scale (it shrinks into the area). Max 24/8 when the screen is wider than 3000 px (same as in game).')),
        sel('language', 'Language', 'Set the language of the whole game.', ['English', 'Deutsch', 'Français', 'Español', 'Polski', 'Nederlands', 'Svenska'], 'English', { restart: true }),
      ]],
      ['BetterUIX', [
        sel('betteruix-theme', 'Theme', 'The BetterUIX colour theme.', ['Default (dark)', 'Ember & Ash', 'Ash & Blood'], 'Default (dark)',
          menu('differs', 'In game the theme switches through ThemeHost.Current. On the menu it goes through the menu theme host (MainMenuUi.SelectThemePreset: live, saved to betteruix-theme.json); the sidebar recomposes and this window rebuilds in the new theme.')),
      ]],
      ['Chat', [
        sw('autoChatSwitch', 'Auto show/hide chat', 'Will enable the chat hud whenever a new message appears and fade it out after 15 seconds of inactivity', true),
        sw('autoChatOpenSelectedSwitch', 'Auto open Chat only on current group', 'When Auto Show/Hide is enabled and this setting the chat window will only open when a new message in the currently selected group is received.', false),
      ]],
      ['In-game Help and Overlays', [
        sw('blockinfohudSwitch', 'Block info overlay (CTRL + B)', 'Displays a small text box at the center-top of the screen showing you the name and description of the block or entity you are currently looking at.', true),
        sw('blockinteractioninfohudSwitch', 'Block interaction help (CTRL + H)', 'Displays information on how to interact with the block or entity you are currently looking at.', true),
        sw('coordinatehudSwitch', 'Coordinate overlay (CTRL + V)', 'Displays a small text box at the top-right corner of the screen showing you the coordinates and cardinal direction of your current position and looking direction.', false),
        sw('minimaphudSwitch', 'Minimap (F6)', 'Displays a minimap at the top-right corner of the screen.', true,
          menu('differs', 'Always listed on the menu (vanilla: composer.Api is MainMenuAPI). In game only when the world allows the map; the in-game page reads capi.World, which throws on the menu, so the menu path tests MainMenuAPI first.')),
      ]],
      ['First person', [
        sw('immersiveMouseModeSwitch', 'Immersive Mouse Mode', 'Allows you to keep control of your camera while block dialogs are open, as well as displaying them above where their blocks are in-world.', false),
        sw('immersiveFpModeSwitch', 'Immersive First person Mode', 'When enabled, you can see your own body also in the first person camera mode.', false),
        sl('fpmodeYOffsetSlider', 'First person hands Y-Position', 'Allows you to lower the first person mode hands.', -100, 10, 1, -20, '{v}'),
        sl('fpmodefovSlider', 'First person hands FoV', 'Allows you to bring the first person mode hands closer or further away, essentially.', 70, 90, 1, 75, '{v}°'),
      ]],
      ['Dev', [sw('developerSwitch', 'Developer Mode', 'Enables additional settings for game developers and modders.', false)]],
    ],
  },
  {
    id: 'developer', title: 'Dev', icon: 'hammer', dev: true, sections: [
      ['Dev', [
        sw('errorReporterSwitch', 'Error Reporter', 'Launch error reporter on startup which displays any errors that may have occurred when the server launched.', false, { restart: true }),
        sw('extDbgInfoSwitch', 'Extended Debug Info', 'Displays additional debug info in the debug screen, in the frame profiler and in item stack tooltips', false),
        sw('openglDebugSwitch', 'OpenGL Debug Mode', 'Enables the OpenGL debug mode to more precisely track down such errors.', false),
        sw('openglErrorCheckingSwitch', 'OpenGL Error Checking', 'Enables additional OpenGL error checking to more precisely track down such errors.', false),
        sw('debugTextureDisposeSwitch', 'Texture Dispose Debug', 'Enable Texture Dispose Debugging to find memory leaks.', false),
        sw('debugVaoDisposeSwitch', 'VAO Dispose Debug', 'Enable VAO Dispose Debugging to find memory leaks.', false),
        sw('debugSoundDisposeSwitch', 'Sound Dispose Debug', 'Enable Sound Dispose Debugging to find memory leaks.', false),
        sw('fasterStartupSwitch', 'Slightly faster startup time', 'Improves game startup time by handling GPU texture atlas mipmap creation off-thread.', false, { restart: true }),
      ]],
    ],
  },
];

const ROWS = new Map(PAGES.flatMap((p) => p.sections.flatMap(([, rows]) => rows)).map((r) => [r.id, r]));
const DEV_IDS = PAGES.find((p) => p.dev).sections.flatMap(([, rows]) => rows.map((r) => r.id));

// ---------- state ----------

const state = {
  size: 0,
  page: 'graphics',
  query: '',
  marks: true,
  devMode: false,
  modal: null, // 'reset' | 'devmode'
  values: {}, // row id -> switch bool / slider number / select slug / hotkey text
};

const slug = (s) => String(s).toLowerCase().replace(/\W+/g, '-');
const valueOf = (r) => (r.id in state.values ? state.values[r.id] : r.kind === 'switch' ? r.on : r.kind === 'select' ? slug(r.value) : r.kind === 'hotkey' ? r.keys : r.value);
const visiblePages = () => PAGES.filter((p) => !p.dev || state.devMode);

/** UixSettingsRestartTracker: rows flagged restart whose value differs from the value at startup. */
function restartLabels() {
  return [...ROWS.values()].filter((r) => r.restart && valueOf(r) !== (r.kind === 'switch' ? r.on : slug(r.value))).map((r) => r.label);
}

/** UixSettingsSearch.Normalize / Tokens / Matches (label, description, id, section, page). */
const normalize = (s) => String(s ?? '').normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase().replace(/\s+/g, ' ').trim();
const tokens = (q) => normalize(q).split(' ').filter(Boolean);

function sectionVisible(opts) {
  return !(opts?.unlockedOnly && valueOf(ROWS.get('separateCtrl')));
}

/** The flat row list of the current view: page sections (advanced rows only with Advanced Settings on) or search groups. */
function viewRows(marks) {
  const t = tokens(state.query);
  const out = [];
  if (t.length) {
    for (const page of visiblePages()) {
      for (const [title, rows, opts] of page.sections) {
        if (!sectionVisible(opts)) continue;
        const hits = rows.filter((r) => r.kind !== 'ingame' && t.every((tok) => normalize(`${r.label}\n${r.desc ?? ''}\n${r.id}\n${title}\n${page.title}`).includes(tok)));
        if (hits.length) out.push({ header: title ? `${page.title} › ${title}` : page.title }, ...hits);
      }
    }
    if (!out.length) out.push(note('no-results', `No settings match "${state.query.trim()}".`));
    return out;
  }
  const page = visiblePages().find((p) => p.id === state.page) ?? PAGES[0];
  const advanced = valueOf(ROWS.get('moreGfxOptions'));
  for (const [title, rows, opts] of page.sections) {
    if (!sectionVisible(opts)) continue;
    const shown = rows.filter((r) => (!r.adv || advanced) && (r.kind !== 'ingame' || marks));
    if (!shown.length) continue;
    if (title) out.push({ header: title });
    out.push(...shown);
  }
  return out;
}

// ---------- rendering ----------

const px = (r) => I.at(r);
const measureCtx = document.createElement('canvas').getContext('2d');
const measure = (text, font) => { measureCtx.font = font; return measureCtx.measureText(text).width; };
const lines = (text, font, width) => Math.max(1, Math.ceil(measure(text, font) / Math.max(1, width)));

/** The control HTML of the in-game mock with this row's id on its root element (value changes are matched by it). */
const tagged = (html, id) => html.replace(/^<(\w+)/, `<$1 data-mms-row="${esc(id)}"`);

function rowControl(r, rect) {
  if (r.kind === 'button') {
    return btn(r.text, { variant: r.danger ? 'danger' : 'outline', attrs: `data-mms-row="${esc(r.id)}" style="${px(rect)}"` });
  }
  const v = valueOf(r);
  const live = { ...r };
  if (r.kind === 'switch') live.on = v;
  else if (r.kind === 'slider') live.value = v;
  else if (r.kind === 'select') live.value = r.options.find((o) => slug(o) === v) ?? r.value;
  else if (r.kind === 'hotkey') live.keys = v;
  return tagged(settingsControl(live, rect), r.id);
}

/**
 * The settings window (UixSettingsWindowLayout.ComputeForSize at the size UixMainMenuSettingsLayout gives), rows via
 * settingsRowLayout; review marks only with <marks>.
 */
function menuSettingsWindow(size, theme, marks) {
  const f = fonts;
  // C#: the page list column's design width is a minimum, grown to the titles measured at the drawn font (UixSettingsPanel.NavPreferredWidth
  // -> UixTabs.PreferredVerticalWidth -> UixSettingsWindowLayout.NavWidthFor). The mock's list never overflows, so no scroll gutter.
  const navPreferred = navListPreferredWidth(visiblePages().map((p) => measure(p.title, f.navTab)), theme.spacing.base);
  const g = settingsWindowLayoutForSize(size.w, size.h, navPreferred);
  const restart = restartLabels();
  const bannerHeight = restart.length ? 70 : 0;
  const viewport = I.settingsViewport(g.content, bannerHeight);
  const rowsWidth = viewport.w - 12; // UixScrollView.Gutter
  const textWidth = I.settingsTextWidth(rowsWidth);
  const base = theme.spacing.base;
  const rows = viewRows(marks);
  const items = rows.map((r) => {
    if (r.header !== undefined) return { header: true };
    if (r.kind === 'note' || r.kind === 'ingame') return { text: lines(r.label, f.settingsDesc, rowsWidth) * f.settingsDescLine, full: true };
    if (r.kind === 'button') return { text: settingsTextHeight(r, textWidth, f), control: 9 * base, controlWidth: Math.ceil(measure(r.text, f.settingsLabel) + 8 * base) };
    const [cw, ch] = settingsControlSize(r);
    return { text: settingsTextHeight(r, textWidth, f), control: ch, controlWidth: cw };
  });
  const layout = I.settingsRowLayout(items, rowsWidth);
  const body = layout.items.map((geo, i) => {
    const r = rows[i];
    if (r.header !== undefined) return `<p class="uix-iface-settings-header" style="${px(geo.text)}">${esc(r.header)}</p>`;
    const mark = marks && r.menu ? `<div class="uix-mms-mark" data-kind="${r.menu.tag}" style="${px(geo.row)}" title="${esc(`${TAGS[r.menu.tag]}: ${r.menu.text}`)}"></div>` : '';
    if (r.kind === 'note' || r.kind === 'ingame') {
      const text = r.kind === 'ingame' ? `${r.label}: in game only (vanilla hides it on the main menu).` : r.label;
      return `${mark}<p class="uix-mms-note${r.kind === 'ingame' ? ' is-ingame' : ''}" style="${px(geo.text)}">${esc(text)}</p>`;
    }
    const desc = r.conflict ?? r.desc;
    const disabled = r.disabled && valueOf(ROWS.get('dynamicColorGradingSwitch'));
    return `${mark}<div class="uix-iface-settings-text${disabled ? ' is-disabled' : ''}" style="${px(geo.text)}"><span class="uix-iface-settings-label">${esc(r.label)}</span>`
      + `${desc ? `<span class="uix-iface-settings-desc${r.conflict ? ' is-conflict' : ''}">${esc(desc)}</span>` : ''}</div>`
      + rowControl(r.disabled ? { ...r, disabled } : r, geo.control);
  }).join('');
  const searching = tokens(state.query).length > 0;
  const nav = `<div class="uix-tabs uix-tabs--vertical uix-iface-settings-nav" style="${px(g.nav)}"><div class="uix-tabs__list" role="tablist">`
    + visiblePages().map((p) => `<button type="button" class="uix-tab uix-tab--vertical" role="tab" aria-selected="${p.id === state.page}" data-mms-page="${p.id}">${icon(p.icon)}<span>${p.title}</span></button>`).join('')
    + '</div></div>';
  const alert = restart.length
    ? `<div class="uix-alert uix-iface-settings-banner" data-tone="warning" role="status" style="${px({ ...g.content, h: bannerHeight })}">${icon('alert-triangle')}`
      + `<p class="uix-alert__title">Please restart the game for changes to take effect.</p><p class="uix-alert__body">Changed: ${esc(restart.join(', '))}</p></div>`
    : '';
  const winBody = `<div class="uix-iface-settings-search" data-mms-search style="${px(g.search)}">${search({ label: 'Search settings', placeholder: 'Search...', value: esc(state.query) })}</div>`
    + nav
    + `<div style="${px(g.back)}">${btn('Back', { variant: 'outline', cls: 'uix-iface-settings-back', attrs: 'data-mms-back' })}</div>`
    + alert
    + `<div class="uix-iface-settings-rows" data-mms-rows data-mms-view="${searching ? 'search' : state.page}" style="${px(viewport)}"><div style="position:relative;height:${layout.height}px">${body}</div></div>`;
  return windowHtml('mainmenu-settings', g.width, g.height, 'Settings', winBody);
}

/**
 * The confirm modal (C#: MainMenuSettingsConfirm, the UixModalContent surface drawn by the screen over the window and the menu;
 * centred on the game window): Reset Controls / Developer Mode confirms. <attrs> marks the parts (the welcome embed).
 */
function modalHtml(s, attrs = '') {
  if (!state.modal) return '';
  const m = state.modal === 'reset'
    ? { body: 'Really reset key controls to default settings?', confirm: 'Confirm', danger: true }
    : { body: 'Really enable developer mode? This mode is meant for game developers and modders only, as it may significantly reduce game performance.', confirm: 'Confirm', danger: false };
  return `<div class="uix-modal-backdrop uix-mms-backdrop" data-mms-modal="cancel"${attrs}></div>`
    + `<section class="uix-modal uix-mms-modal" role="dialog" aria-label="Please Confirm" style="--mms-s:${s}"${attrs}>`
    + `<header class="uix-modal__titlebar">${icon('alert-triangle', { size: 18 })}<h3 class="uix-modal__title">Please Confirm</h3></header>`
    + `<div class="uix-modal__body">${esc(m.body)}</div>`
    + `<footer class="uix-modal__footer">${btn('Cancel', { variant: 'ghost', attrs: 'data-mms-modal="cancel"' })}${btn(m.confirm, { variant: m.danger ? 'danger' : 'primary', attrs: 'data-mms-modal="confirm"' })}</footer></section>`;
}

/** The positioned window (screen px from UixMainMenuSettingsLayout, drawn unscaled and scaled by the GUI scale). */
function windowAt(set, s, theme, marks, attrs) {
  return `<div class="uix-mms-win"${attrs} style="left:${set.window.x}px;top:${set.window.y}px;width:${set.size.w}px;height:${set.size.h}px;transform:scale(${s})">`
    + `${menuSettingsWindow(set.size, theme, marks)}</div>`;
}

/**
 * The welcome screen mock's Settings state (js/views/interfaces.js, "Main menu welcome screen"): the window (and an open confirm)
 * as direct children of its .uix-mainmenu screen, without review marks. Shares the state with the section below it; its
 * controls are wired by wireMainMenuSettings (delegated on the Interfaces view), Back / close / Escape go to its home screen.
 * <w>, <h>, <sidebarW> in screen px, <scale> = GUI scale.
 */
export function mainMenuSettingsWelcomeScreen(theme, { w, h, scale, sidebarW }) {
  const s = safeScale(scale);
  const set = mainMenuSettingsLayout(w, h, s, sidebarW);
  embedSize = { w, h, scale: s, sidebarW };
  setTimeout(() => {
    const win = document.querySelector('[data-mms-embed]');
    if (win) afterRender(win);
  }, 0);
  return windowAt(set, s, theme, false, ' data-mms-embed') + modalHtml(s, ' data-mms-embed-part');
}

/** The welcome embed's last size (for re-rendering it in place). */
let embedSize = null;

/** The main menu at one window size with the Settings screen open: buttons (Settings current), bar, settings window, modal. */
function mock(theme) {
  const size = MM_SIZES[state.size];
  const s = size.scale;
  const colors = I.mainMenuColors(theme);
  const screenColors = I.mainMenuScreenColors(theme);
  const lay = I.mainMenuScreen(size.w, size.h, s, MM_SIDEBAR * s, MM_BUTTONS.length, MM_BUTTON_H, 1);
  const set = mainMenuSettingsLayout(size.w, size.h, s, MM_SIDEBAR * s);
  const fit = Math.min(1, MM_FIT_WIDTH / size.w);
  const buttons = MM_BUTTONS.map(([label, key], i) => `<div class="uix-mainmenu__btn" style="${px(lay.buttons[i])};--mm-s:${s}">`
    + ornateBtn(label, { palette: 'adventure', size: 'md', cls: key === 'settings' ? 'is-active' : '', attrs: `data-uix-style="button.ornate.adventure" data-mms-nav="${key}"` })
    + '</div>').join('');
  const area = `<div class="uix-mms-area" title="Settings area (MAIN_MENU_SETTINGS)" style="${px(set.area)}"></div>`;
  const win = windowAt(set, s, theme, state.marks, '');
  const screen = `<div class="uix-mainmenu" data-mms-screen style="width:${size.w}px;height:${size.h}px;transform:scale(${fit});${ornateShadowVars(theme)}">`
    + (state.marks ? area : '') + buttons + mainMenuBar(lay.bar, s, colors, screenColors, false) + win + modalHtml(s) + '</div>';
  const sizeTabs = `<div class="uix-tabs uix-tabs--pill uix-mainmenu-sizes"><div class="uix-tabs__list" role="tablist">`
    + MM_SIZES.map((z, i) => `<button type="button" class="uix-tab" role="tab" aria-selected="${i === state.size}" data-mms-size="${i}">${z.label}</button>`).join('')
    + '</div></div>';
  const caption = `Main menu at ${size.label}, Settings screen: window ${set.size.w} x ${set.size.h}${set.fits ? '' : ' (larger than the area: kept out of the button gap while it fits on screen)'}`;
  return item(caption, `<div class="uix-mainmenu-demo uix-mms-demo">${sizeTabs}`
    + `<div class="uix-mainmenu-frame" data-mms-frame data-w="${size.w}" data-h="${size.h}" style="width:${size.w * fit}px;height:${size.h * fit}px">${screen}</div></div>`);
}

/** Every row the main menu adds, changes or leaves out, by page (the review list under the mock). */
function differences() {
  const items = PAGES.flatMap((p) => p.sections.flatMap(([title, rows]) => rows.filter((r) => r.menu).map((r) => ({ p, title, r }))));
  const general = [
    ['differs', 'Window', `Sits in the area right of the buttons (vanilla: a 950 x 740 dialog centred on the screen, header toggle buttons). The area clamped to max ${MAIN_MENU_SETTINGS.maxWidth} x ${MAIN_MENU_SETTINGS.maxHeight}, min ${MAIN_MENU_SETTINGS.minWidth} x ${MAIN_MENU_SETTINGS.minHeight} (in game the cap stays ${I.SETTINGS_WINDOW.defaultWidth} x ${I.SETTINGS_WINDOW.defaultHeight}); it shrinks so it never reaches into the gap next to the buttons (1920 x 1080 at GUI scale 2). Fixed: the Movable switch is hidden.`],
    ['menu', 'Back / close / Escape', 'Return to the home screen (vanilla has no Back on the menu: LeaveSettingsMenu → ScreenManager.StartMainMenu). Escape first cancels a key capture, then closes a confirm, then an open select list, then leaves.'],
    ['differs', 'Confirms', 'Drawn by the Settings screen over the window and the menu (the menu has no dialog manager for UixModalDialog); same look and behaviour as in game.'],
    ['differs', 'Developer page', 'Listed only while Developer Mode is on (same as in game; switching it on asks first).'],
    ['differs', 'Language', 'Restart banner like in game; the community-translation note shows when the game started in another language than English.'],
  ];
  const li = (tag, where, text) => `<li data-kind="${tag}"><span class="uix-mms-diffs__tag">${TAGS[tag]}</span><b>${esc(where)}</b> ${esc(text)}</li>`;
  return `<ul class="uix-mms-diffs">${general.map(([t, w, x]) => li(t, w, x)).join('')}`
    + items.map(({ p, title, r }) => li(r.menu.tag, `${p.title} › ${title}: ${r.label}`, r.menu.text)).join('') + '</ul>';
}

function toolbar() {
  const legend = Object.entries(TAGS).map(([k, v]) => `<span data-kind="${k}"><i></i>${v}</span>`).join('');
  return `<div class="uix-mms-toolbar"><label class="uix-check"><input type="checkbox" role="switch" class="uix-switch" data-mms-marks${state.marks ? ' checked' : ''}><span>Mark main-menu differences</span></label>`
    + `<div class="uix-mms-legend">${legend}</div></div>`;
}

function body(theme) {
  return `<div class="uix-mms" data-mms-root>${toolbar()}<div class="uix-iface-row" data-mms-host>${mock(theme)}</div>${differences()}</div>`;
}

/** The section for the Interfaces view (registered after the main menu welcome screen). */
export function mainMenuSettingsSection(theme) {
  return section('Main-menu settings screen (UixSettingsWindowLayout on the main menu; UixMainMenuSettingsLayout)',
    `FEAT-0062 (ReplaceMainMenuSettings, only with BetterMods and the main-menu rework on; needs the BetterUIX runtime on the menu, else vanilla's screen). The main menu's Settings button opens the same window as escape menu → Settings in game (FEAT-0056: search across pages, page list and Back on the left, restart banner, grouped rows, key capture, confirm modals), placed in the area right of the floating ornate buttons (${MM_SIDEBAR} px column + ${MAIN_MENU_SETTINGS.columnGap} px) from ${MAIN_MENU_SETTINGS.top} px below the window top down to ${MAIN_MENU_SETTINGS.barGap} px above the bottom bar (mainmenu.bar): the area clamped to max ${MAIN_MENU_SETTINGS.maxWidth} × ${MAIN_MENU_SETTINGS.maxHeight}, min ${MAIN_MENU_SETTINGS.minWidth} × ${MAIN_MENU_SETTINGS.minHeight} (unscaled), centred, never in the gap next to the buttons while it fits on screen. Fixed (no Movable switch). Every vanilla main-menu setting and action is here (nothing dropped); rows the main menu adds (the mouse-controls warning), changes (no MP view-distance zone, SSAO rebuild, minimap always listed, the theme through the menu theme host, ...) or leaves out (Macro editor) are marked: hover a marked row, or read the list under the mock. The welcome screen mock above shows this window in its Settings state. Try: Advanced Settings (graphics), search ("bloom", "jump"), Language (restart banner), Developer Mode (confirm → Dev page), Reset Controls (confirm), the locked-modifiers switch (shows Mouse click modifiers), key fields (click, press, release; Escape cancels). Preview only: nothing is saved.`,
    body(theme));
}

// ---------- behaviour ----------

let reportFn = () => {};
let themeFn = () => null;
let sectionRootEl = null;

/** Widgets, title bars and ornate caps of a freshly inserted window (section mock or welcome embed). */
function afterRender(el) {
  initWidgets(el);
  el.querySelectorAll('.uix-iface-titlebar[data-title]').forEach((bar) => layoutTitleBar(bar, fonts));
}

/** Fits the section's mock frame to the row width. */
function fitSection() {
  const h = sectionRootEl?.querySelector('[data-mms-host]');
  const frame = h?.querySelector('[data-mms-frame]');
  const screen = frame?.querySelector('[data-mms-screen]');
  if (!frame || !screen) return;
  const w = Number(frame.dataset.w);
  const k = Math.min(1, Math.max(0.2, (h.clientWidth - 40) / w));
  frame.style.width = `${w * k}px`;
  frame.style.height = `${Number(frame.dataset.h) * k}px`;
  screen.style.transform = `scale(${k})`;
}

/** Remembers captured keys (wireHotkeys writes data-keys) and the scroll offset of a window before it is replaced. */
function saveWindow(el) {
  el.querySelectorAll('[data-hotkey][data-mms-row]').forEach((k) => { state.values[k.dataset.mmsRow] = k.dataset.keys; });
  const rows = el.querySelector('[data-mms-rows]');
  return rows ? [rows.dataset.mmsView, rows.scrollTop] : null;
}

function restoreWindow(el, scroll, focusSearch) {
  const rows = el.querySelector('[data-mms-rows]');
  if (scroll && rows && rows.dataset.mmsView === scroll[0]) rows.scrollTop = scroll[1];
  if (focusSearch) {
    const input = el.querySelector('[data-mms-search] input');
    input?.focus();
    input?.setSelectionRange(input.value.length, input.value.length);
  }
}

/** Re-renders the section mock and the welcome embed (they share the state); <ctx> = where the change happened (focus goes there). */
function rerenderAll({ keepScroll = true, focusSearch = false, ctx = null } = {}) {
  const theme = themeFn();
  if (!theme) return;
  const host = sectionRootEl?.isConnected ? sectionRootEl.querySelector('[data-mms-host]') : null;
  if (host) {
    const scroll = keepScroll ? saveWindow(host) : null;
    host.innerHTML = mock(theme);
    afterRender(host);
    restoreWindow(host, scroll, focusSearch && ctx === 'section');
    fitSection();
    applyOrnateCapShift(host);
    const list = sectionRootEl.querySelector('.uix-mms-diffs');
    if (list) list.hidden = !state.marks;
  }
  const embed = document.querySelector('[data-mms-embed]');
  const screen = embed?.parentElement;
  if (embed && screen && embedSize) {
    const scroll = keepScroll ? saveWindow(embed) : null;
    screen.querySelectorAll('[data-mms-embed-part]').forEach((n) => n.remove());
    embed.insertAdjacentHTML('afterend', mainMenuSettingsWelcomeScreenNow(theme));
    embed.remove();
    const fresh = screen.querySelector('[data-mms-embed]');
    if (fresh) {
      afterRender(fresh);
      restoreWindow(fresh, scroll, focusSearch && ctx === 'embed');
    }
  }
}

/** The welcome embed's HTML at its last size (without scheduling a second widget pass). */
function mainMenuSettingsWelcomeScreenNow(theme) {
  const { w, h, scale, sidebarW } = embedSize;
  const set = mainMenuSettingsLayout(w, h, scale, sidebarW);
  return windowAt(set, scale, theme, false, ' data-mms-embed') + modalHtml(scale, ' data-mms-embed-part');
}

/** Which mock an event belongs to: 'section', 'embed' (welcome screen) or null. */
function contextOf(target) {
  if (target.closest('[data-mms-root]')) return 'section';
  if (target.closest('[data-mms-embed], [data-mms-embed-part]')) return 'embed';
  return null;
}

/** Wires the section and the welcome embed (called once from the Interfaces view's mount; key capture is the view's wireHotkeys). */
export function wireMainMenuSettings(root, report, getTheme) {
  reportFn = report;
  themeFn = getTheme;
  sectionRootEl = root.querySelector('[data-mms-root]');
  if (sectionRootEl) {
    const host = sectionRootEl.querySelector('[data-mms-host]');
    if (typeof ResizeObserver !== 'undefined' && host) new ResizeObserver(fitSection).observe(host);
    fitSection();
    sectionRootEl.querySelector('.uix-mms-diffs').hidden = !state.marks;
    loadOrnatePalettes().then(() => { if (root.isConnected) applyOrnateCapShift(host); }).catch(() => {});
  }

  const leave = (ctx, how) => {
    if (ctx === 'embed') {
      // The welcome mock's own home navigation (its top-left home zone).
      const zone = document.querySelector('[data-mms-embed]')?.closest('[data-mm-screen]')?.querySelector('[data-mm-home]');
      if (zone) { zone.click(); return; }
    }
    reportFn(`Main-menu settings: ${how} → home screen (MainMenuUi.GoHome → ScreenManager.StartMainMenu; preview only)`);
  };
  root.addEventListener('click', (e) => {
    const t = e.target;
    const ctx = contextOf(t);
    if (!ctx) return;
    const size = ctx === 'section' && t.closest('[data-mms-size]');
    if (size) { state.size = Number(size.dataset.mmsSize); rerenderAll({ keepScroll: false }); return; }
    const page = t.closest('[data-mms-page]');
    if (page) {
      state.page = page.dataset.mmsPage;
      state.query = '';
      rerenderAll({ keepScroll: false });
      reportFn(`Main-menu settings: page ${page.textContent.trim()} (preview only)`);
      return;
    }
    const modal = t.closest('[data-mms-modal]');
    if (modal) {
      const confirm = modal.dataset.mmsModal === 'confirm';
      if (confirm && state.modal === 'reset') {
        Object.keys(state.values).filter((k) => k.startsWith('hotkey-')).forEach((k) => delete state.values[k]);
        document.querySelectorAll('[data-hotkey][data-mms-row]').forEach((el) => { el.dataset.keys = ROWS.get(el.dataset.mmsRow)?.keys ?? el.dataset.keys; });
        reportFn('Main-menu settings: controls reset to defaults (preview only)');
      } else if (confirm && state.modal === 'devmode') {
        state.devMode = true;
        state.values.developerSwitch = true;
        state.page = 'developer';
        state.query = '';
        reportFn('Main-menu settings: developer mode on, Dev page (preview only)');
      } else {
        reportFn('Main-menu settings: confirm cancelled');
      }
      state.modal = null;
      rerenderAll({ keepScroll: !confirm });
      return;
    }
    if (t.closest('[data-mms-row="resetControls"]')) { state.modal = 'reset'; rerenderAll(); return; }
    if (t.closest('[data-mms-back]')) { leave(ctx, 'Back'); return; }
    const nav = ctx === 'section' && t.closest('[data-mms-nav]');
    if (nav) {
      reportFn(nav.dataset.mmsNav === 'settings'
        ? 'Main-menu settings: Settings is the current screen'
        : `Main menu: ${nav.textContent.trim()} (this mock shows only the Settings screen; see the welcome screen mock)`);
    }
  });
  // Capture phase on the view root (before the generic mount handler): the title bar close must not report "nothing closes".
  root.addEventListener('click', (e) => {
    const close = e.target.closest('[data-close]');
    if (!close) return;
    if (close.closest('[data-mms-frame]')) { e.stopImmediatePropagation(); leave('section', 'title bar close'); }
    else if (close.closest('[data-mms-embed]')) { e.stopImmediatePropagation(); leave('embed', 'title bar close'); }
  }, true);

  root.addEventListener('change', (e) => {
    const t = e.target;
    if (!contextOf(t)) return;
    if (t.matches('[data-mms-marks]')) { state.marks = t.checked; rerenderAll(); return; }
    const row = t.closest('[data-mms-row]');
    if (!row || !t.matches('input[type=checkbox]')) return;
    const id = row.dataset.mmsRow;
    if (id === 'developerSwitch') {
      if (t.checked) {
        t.checked = false; // stays off until confirmed (vanilla confirm page / the confirm modal)
        state.modal = 'devmode';
      } else {
        state.devMode = false;
        state.values.developerSwitch = false;
        DEV_IDS.forEach((k) => delete state.values[k]); // vanilla: off resets the developer switches
        if (state.page === 'developer') state.page = 'interface';
      }
      rerenderAll();
      return;
    }
    state.values[id] = t.checked;
    reportFn(`Main-menu settings: ${ROWS.get(id)?.label ?? id} ${t.checked ? 'on' : 'off'} (preview only)`);
    // Rows whose change rebuilds the page (advanced rows, contrast / sepia enabled, Mouse click modifiers, restart banner).
    if (['moreGfxOptions', 'dynamicColorGradingSwitch', 'separateCtrl'].includes(id) || ROWS.get(id)?.restart) rerenderAll();
  });
  root.addEventListener('uix-change', (e) => {
    if (!contextOf(e.target)) return;
    const row = e.target.closest('[data-mms-row]');
    if (!row) return;
    const r = ROWS.get(row.dataset.mmsRow);
    if (!r) return;
    const before = restartLabels().join();
    state.values[r.id] = r.kind === 'slider' ? e.detail?.values?.[0] : e.detail?.value;
    if (r.id === 'betteruix-theme') reportFn(`Main-menu settings: theme ${e.detail?.value ?? ''} (MainMenuUi.SelectThemePreset: live + saved, the menu recomposes; preview only)`);
    if (restartLabels().join() !== before) rerenderAll();
  });
  let searchTimer = 0;
  root.addEventListener('input', (e) => {
    const ctx = contextOf(e.target);
    if (!ctx || !e.target.closest('[data-mms-search]')) return;
    state.query = e.target.value;
    clearTimeout(searchTimer);
    // UixSettingsWindow: search rebuild debounced 160 ms, focus and caret kept in the box.
    searchTimer = setTimeout(() => rerenderAll({ keepScroll: false, focusSearch: true, ctx }), 160);
  });
  root.addEventListener('keydown', (e) => {
    const ctx = contextOf(e.target);
    if (!ctx || e.key !== 'Escape' || e.defaultPrevented) return; // the search box clears itself first (initSearch)
    if (document.querySelector('[data-mms-root] [data-capturing], [data-mms-embed] [data-capturing]')) return; // wireHotkeys cancels the capture
    if (state.modal) { e.preventDefault(); state.modal = null; rerenderAll(); reportFn('Main-menu settings: confirm cancelled (Escape)'); return; }
    if (ctx === 'embed' || e.target.closest('[data-mms-frame]')) leave(ctx, 'Escape');
  });
}
