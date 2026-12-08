// World loading / connecting screens restyled by BetterUIX (approved 2026-12-05, built in C#; mounted from views/interfaces.js).
// Vanilla: GuiScreenConnectingToServer (singleplayer world load, multiplayer connect), GuiScreenExitingServer (leaving a
// singleplayer world) and GuiScreenDisconnected, all drawn over the animated main-menu background. The mock puts them in the
// welcome-screen family: no logo (user decision 2026-12-06), the translucent greeting-box panel (loading.panel), the BetterUIX scrollbar,
// an ornate button and the full-width bar with the version. Geometry and colours: js/mainmenu-loading-consts.js. Sample data;
// buttons only report what vanilla would do.

import { btn, esc, icon, section } from './_html.js';
import { applyOrnateCapShift, loadOrnatePalettes, ornateBtn, ornateShadowVars } from '../ornate.js';
import * as I from '../interfaces.js';
import { MM_SIZES } from './interfaces.js';
import { line } from '../pixel.js';
import {
  LOADING_DISCONNECTED, LOADING_MOCK, LOADING_SCREEN, LOADING_TEXT, dotsLine, loadingColors, loadingScreenLayout, splitLogLine,
} from '../mainmenu-loading-consts.js';

const CSS_HREF = new URL('../../css/mainmenu-loading.css', import.meta.url).href;
if (typeof document !== 'undefined' && !document.querySelector('link[data-ld-css]')) {
  const link = document.createElement('link');
  link.rel = 'stylesheet';
  link.href = CSS_HREF;
  link.dataset.ldCss = '';
  document.head.append(link);
}

const VERSION = 'v1.22.7 (Stable)';
const FIT_WIDTH = 1180;

// ---------- sample data ----------

/** Story-event lines in vanilla's format ("{d.M.yyyy HH:mm:ss} [StoryEvent] {text}"); texts from ServerMain / ServerSystemSupplyChunks. */
const stamp = (i) => `5.12.2026 22:31:${String(44 + Math.floor(i / 2)).padStart(2, '0')}`;
const story = (texts) => texts.map((t, i) => `${stamp(i)} [StoryEvent] ${t}`);
const SP_LOG = story([
  'It begins...', 'It senses...', 'It remembers...', 'All that came before...', '...the carved mountains', '...the rolling hills',
  '...the vertical cliffs', '...the endless plains', '...the winter lands', '...and scorching deserts', '...spring waters',
  '...tunnels deep below', '...the luscious trees', '...the fragrant flowers', 'A world unbroken...', 'The center unfolding...',
]);
const SP_LOG_ERRORS = [
  ...SP_LOG.slice(0, 6),
  `${stamp(6)} [Error] Failed loading shape game:shapes/block/wood/barrel-open.json: unexpected end of file`,
  ...SP_LOG.slice(6, 12),
  `${stamp(13)} [Error] [BetterRuins] Schematic 'ruin-tower-03' not found, skipped`,
  ...SP_LOG.slice(12),
];
const EXIT_LOG = story(['It pauses.', 'One last gaze...', '...then all goes quiet', 'The waters recede...', 'The mountains fade...', 'The dark settles in.', 'It sighs...']);

const SCREENS = [
  ['sp', 'Singleplayer: loading a world'],
  ['mp', 'Multiplayer: connecting'],
  ['mperror', 'Multiplayer: connection error'],
  ['disc', 'Disconnected (recommended, optional)'],
  ['exit', 'Saving / leaving a world (recommended, optional)'],
];
const SP_VARIANTS = [['story', 'Story log'], ['errors', 'With [Error] lines']];
const MP_VARIANTS = [['connecting', 'Connecting'], ['queue', 'In queue'], ['downloading', 'Downloading'], ['launching', 'Launching']];
const DISC_VARIANTS = [['disconnected', 'Disconnected'], ['unable', 'Unable to connect'], ['singleplayer', 'Singleplayer failed']];

const DISCONNECTS = {
  disconnected: { title: LOADING_TEXT.serverDisconnected, error: false,
    reason: 'The server closed the connection: Server restarting for an update, back in about 5 minutes.' },
  unable: { title: LOADING_TEXT.serverUnableConnect, error: true,
    reason: 'Could not initiate connection: No such host is known. (play.example-server.net)',
    trace: 'Full Trace:\nSystem.Net.Sockets.SocketException (11001): No such host is known.\n   at System.Net.Dns.GetHostEntryOrAddressesCore(String hostName, Boolean justAddresses)\n   at Vintagestory.Client.NoObf.ClientMain.Connect()\n   at Vintagestory.Client.GuiScreenConnectingToServer.connectToGameServer()' },
  singleplayer: { title: LOADING_TEXT.singleplayerDisconnected, error: true,
    reason: 'Something went awry...please check the program logs... (The savegame was created with a newer version of the game.)' },
};
const MP_ERROR = 'No connection could be made because the target machine actively refused it. [::1]:42420';

// ---------- state ----------

const state = { screen: 'sp', sp: 'story', mp: 'connecting', disc: 'disconnected', size: 1, shown: 0, dots: 1, kb: 0 };
let lastTheme = null;
let timer = 0;

const px = (r) => `left:${r.x}px;top:${r.y}px;width:${r.w}px;height:${r.h}px`;
const pill = (key, label, on, attr) => `<button type="button" class="uix-tab" role="tab" aria-selected="${on}" ${attr}="${key}">${esc(label)}</button>`;
const pills = (items, current, attr, cls = '') => `<div class="uix-tabs uix-tabs--pill uix-ld-pills ${cls}"><div class="uix-tabs__list" role="tablist">${items.map(([k, l]) => pill(k, l, k === current, attr)).join('')}</div></div>`;
const fmt = (s, ...args) => args.reduce((t, a, i) => t.replace(`{${i}}`, a), s);

/** The log lines of the current screen (all of them; `state.shown` says how many have arrived). */
function logLines() {
  if (state.screen === 'exit') return EXIT_LOG;
  return state.sp === 'errors' ? SP_LOG_ERRORS : SP_LOG;
}

/** Vanilla's dots tail: after the last story line the client launches ("..." / "... ..." / "... ... ..." every 500 ms; SP only). */
const launching = () => state.screen === 'sp' && state.shown >= logLines().length;

function logHtml(s, colors) {
  const L = LOADING_SCREEN;
  const lines = logLines().slice(0, state.shown).map((raw) => {
    const p = splitLogLine(raw);
    const meta = p.time ? `<span class="uix-ld-line__meta" data-uix-style="loading.logline.meta" style="color:${colors.meta}">${esc(p.time)} [${esc(p.type)}]</span> ` : '';
    const err = p.tone === 'error';
    return `<span class="uix-ld-line${err ? ' is-error' : ''}" data-uix-style="${err ? 'loading.logline.error' : 'loading.logline'}" `
      + `style="color:${colors.text};${err ? `background:${colors.errorLineFill};` : ''}min-height:${L.logLineHeight * s}px">${meta}${esc(p.text)}</span>`;
  });
  if (launching()) lines.push(`<span class="uix-ld-line is-dots" data-uix-style="loading.logline" style="color:${colors.text};min-height:${L.logLineHeight * s}px">${dotsLine(state.dots)}</span>`);
  return lines.join('');
}

function scrollbarHtml(r, s) {
  const w = I.SCROLLBAR.thumbWidth * s;
  return `<div class="uix-ld-sb" data-ld-sb style="${px(r)};--ld-thumb-hover:${I.SCROLLBAR.thumbHoverWidth * s}px">`
    + `<i class="uix-iface-scrollbar__track" data-uix-style="scrollbar.track" style="top:0;width:${w}px;height:${r.h}px"></i>`
    + `<i class="uix-iface-scrollbar__thumb" data-uix-style="scrollbar.thumb" data-ld-thumb style="top:0;width:${w}px;height:${r.h}px"></i></div>`;
}

/** Panel-relative rect. */
const inPanel = (r, panel) => ({ x: r.x - panel.x, y: r.y - panel.y, w: r.w, h: r.h });

function panelOpen(lay, colors, s, error, attrs = '') {
  return `<div class="uix-ld-panel${error ? ' is-error' : ''}" data-uix-style="${error ? 'loading.panel.error' : 'loading.panel'}" ${attrs} `
    + `style="${px(lay.panel)};border-width:${line(1, s)}px;border-color:${error ? colors.errorBorder : colors.panelBorder};background:${colors.panelFill}">`;
}

function mpMessage() {
  if (state.screen === 'mperror') return fmt(LOADING_TEXT.mpError, MP_ERROR);
  if (state.mp === 'queue') return fmt(LOADING_TEXT.mpQueue, 3);
  if (state.mp === 'downloading') return `${LOADING_TEXT.mpDownloading}\n<span class="uix-ld-message__kb" data-ld-kb>${fmt(LOADING_TEXT.mpKilobytes, state.kb)}</span>`;
  if (state.mp === 'launching') return LOADING_TEXT.mpLaunching;
  return LOADING_TEXT.mpConnecting;
}

/** The stage (one window size): status line, panel, button, logs link, bar (no logo). */
function stageInner(size, theme) {
  const s = size.scale;
  const colors = loadingColors(theme);
  const sc = I.mainMenuScreenColors(theme);
  const L = LOADING_SCREEN;
  const scr = state.screen;
  const kind = scr === 'sp' || scr === 'exit' ? 'log' : scr === 'disc' ? 'disconnected' : 'message';
  const disc = DISCONNECTS[state.disc];
  const lay = loadingScreenLayout(size.w, size.h, s, {
    kind, status: kind === 'log', button: scr !== 'exit', logsLink: kind === 'log',
    // In game the disconnected panel fits the reason text (panelHeight .. panelMaxHeight; the reason scrolls beyond); the mock picks per sample.
    panelHeight: kind === 'disconnected' && disc.trace ? LOADING_DISCONNECTED.panelMaxHeight : 0,
  });
  let html = '';
  if (lay.status.w > 0) {
    const text = scr === 'exit' ? LOADING_MOCK.savingStatus : LOADING_TEXT.loading;
    html += `<div class="uix-ld-status" data-uix-style="loading.status" style="${px(lay.status)};font-size:${L.statusFontSize * s}px;color:${colors.status}">${esc(text)}</div>`;
  }
  if (kind === 'log') {
    html += panelOpen(lay, colors, s, false, 'data-ld-panel')
      + `<div class="uix-ld-log" data-ld-log style="${px(inPanel(lay.content, lay.panel))};font-size:${L.logFontSize * s}px;line-height:${L.logLineHeight * s}px">${logHtml(s, colors)}</div>`
      + scrollbarHtml(inPanel(lay.scrollbar, lay.panel), s) + '</div>';
  } else if (kind === 'message') {
    const err = scr === 'mperror';
    const pad = L.panelPaddingX * s;
    html += panelOpen(lay, colors, s, err)
      + `<div class="uix-ld-message" data-uix-style="loading.message" style="left:${pad}px;top:0;width:${lay.panel.w - 2 * pad}px;height:100%;`
      + `font-size:${L.messageFontSize * s}px;line-height:${L.messageLineHeight * s}px;color:${colors.text}">`
      + (err ? `<span class="uix-ld-message__icon">${icon('x-circle', { size: 24 * s })}</span>` : '') + `<span>${mpMessage().split('\n').map((l) => (l.startsWith('<span') ? l : esc(l))).join('\n')}</span></div></div>`;
  } else {
    const D = LOADING_DISCONNECTED;
    const c = lay.content;
    const rel = inPanel(c, lay.panel);
    const titleH = D.titleHeight * s;
    const reasonTop = rel.y + titleH + D.titleGap * s;
    const reasonH = Math.max(0, rel.h - titleH - D.titleGap * s);
    const trace = disc.trace ? `<span class="uix-ld-reason__trace" style="color:${colors.meta}">${esc(disc.trace)}</span>` : '';
    html += panelOpen(lay, colors, s, disc.error, 'data-ld-panel')
      + `<div class="uix-ld-title" data-uix-style="loading.title" style="left:${rel.x}px;top:${rel.y}px;width:${rel.w}px;height:${titleH}px;font-size:${D.titleFontSize * s}px;color:${colors.text}">`
      + (disc.error ? icon('x-circle', { size: 20 * s }) : '') + `<span>${esc(disc.title)}</span></div>`
      + `<div class="uix-ld-reason uix-ld-log" data-uix-style="loading.reason" data-ld-log data-ld-static style="left:${rel.x}px;top:${reasonTop}px;width:${rel.w}px;height:${reasonH}px;`
      + `font-size:${D.reasonFontSize * s}px;line-height:${D.reasonLineHeight * s}px;color:${colors.text}">${esc(disc.reason)}${trace}</div>`
      + scrollbarHtml({ ...inPanel(lay.scrollbar, lay.panel), y: reasonTop, h: reasonH }, s) + '</div>';
  }
  if (lay.button.w > 0) {
    const label = kind === 'disconnected' ? LOADING_TEXT.backToMainMenu : LOADING_TEXT.cancel;
    const what = kind === 'disconnected' ? 'Back to main menu: home screen (Escape does the same, vanilla)'
      : scr === 'sp' ? 'Cancel: stops the world (GuiScreenExitingServer, then the main menu)' : 'Cancel: back to the Worlds window (multiplayer)';
    html += `<div class="uix-mainmenu__btn" style="${px(lay.button)};--mm-s:${s}">`
      + ornateBtn(label, { palette: 'adventure', size: 'md', attrs: `data-uix-style="button.ornate.adventure" data-ld-report="${esc(what)}"` }) + '</div>';
  }
  if (lay.link.w > 0) {
    html += `<div class="uix-ld-link" style="${px(lay.link)};--mm-s:${s}">`
      + btn(esc(LOADING_TEXT.openLogs), { variant: 'ghost', size: 'sm', attrs: 'data-uix-style="button.ghost" data-ld-report="Open Logs folder: opens the game\'s Logs folder (vanilla logsButton)"' }) + '</div>';
  }
  html += `<div class="uix-mainmenu__bar" data-uix-style="mainmenu.bar" style="${px(lay.bar)};font-size:${13 * s}px;padding:0 ${I.MAIN_MENU_SCREEN.barPadding * s}px;`
    + `background:${sc.barFill};border-top:${Math.max(1, s)}px solid ${sc.barBorder};color:${sc.barText}"><span class="uix-ld-bar__spacer"></span><span class="uix-mainmenu__version">${VERSION}</span></div>`;
  return html;
}

function controls() {
  const sc = state.screen;
  let sub = '';
  if (sc === 'sp') sub = pills(SP_VARIANTS, state.sp, 'data-ld-sp', 'is-sub');
  if (sc === 'mp') sub = pills(MP_VARIANTS, state.mp, 'data-ld-mp', 'is-sub');
  if (sc === 'disc') sub = pills(DISC_VARIANTS, state.disc, 'data-ld-disc', 'is-sub');
  const replay = sc === 'sp' || sc === 'exit' ? btn('Replay the log', { variant: 'outline', size: 'sm', attrs: 'data-ld-replay' }) : '';
  return `${pills(SCREENS, sc, 'data-ld-screen')}<div class="uix-ld-subbar">${sub}${replay}${pills(MM_SIZES.map((z, i) => [String(i), z.label]), String(state.size), 'data-ld-size', 'is-sub')}</div>`;
}

const CAPTIONS = {
  sp: 'GuiScreenConnectingToServer, singleplayer (composer "startingspserver", ComposePlayerLogDialog): the status line (vanilla "Loading...", a keyless dynamic text) above the log panel. Vanilla appends a story-event line every 400 ms and keeps the log scrolled to the bottom; once the world data is in, "..." dots cycle under it until the game starts. Timestamps and the [StoryEvent] tag are dimmed (loading.logline.meta); [Error] / [Fatal] lines (vanilla shows those too) get a faint danger fill (loading.logline.error). Wheel over the log to scroll; Replay restarts the log.',
  mp: 'GuiScreenConnectingToServer, multiplayer (composer "connectingtoserver"): vanilla has no log here, only one message in the box (key "centertext"), updated every 150 ms: connecting, the queue position, downloading with the kilobyte counter, launching. No status line and no logs button (vanilla has neither); Cancel goes back to the Worlds window.',
  mperror: 'The same multiplayer screen once the connection fails (Connectdata.ErrorMessage): vanilla keeps the screen and writes "Unable to connect to server." + the error into "centertext". The panel switches to loading.panel.error (danger border) with an error icon; the message text keeps the text colour (danger as body text is below 4.5:1). Cancel goes back to the Worlds window.',
  disc: 'Recommended, optional: GuiScreenDisconnected (composer "mainmenu-disconnected"; title = rich text "centertext", reason = rich text "centertextreason", MaxHeight 450) in the same family instead of vanilla\'s shaded box: title (loading.title) and reason (loading.reason; scrolls when long, e.g. the full trace) in the panel, "Back to main menu" as the ornate button. The two "Unable to..." titles get loading.panel.error and an icon. Links in the reason stay vanilla links.',
  exit: 'Recommended, optional: GuiScreenExitingServer (composer "exitingspserver", the same ComposePlayerLogDialog) after leaving a singleplayer world: "It pauses." and the save-and-close story lines. Vanilla still says "Loading..." here; the mock proposes "Saving the world..." (new BetterUIX lang key). Vanilla\'s Cancel on this screen only reloads the same screen, so the mock hides it; Open Logs folder stays.',
};

function demo() {
  const size = MM_SIZES[state.size];
  const fit = Math.min(1, FIT_WIDTH / size.w);
  return `<figure class="uix-iface-item uix-ld-demo" data-ld-demo><figcaption>${esc(CAPTIONS[state.screen])}</figcaption>${controls()}`
    + `<div class="uix-mainmenu-frame" data-ld-frame data-w="${size.w}" data-h="${size.h}" style="width:${size.w * fit}px;height:${size.h * fit}px">`
    + `<div class="uix-mainmenu uix-ld-stage" data-ld-stage tabindex="-1" style="width:${size.w}px;height:${size.h}px;transform:scale(${fit});${ornateShadowVars(lastTheme)}">`
    + `${stageInner(size, lastTheme)}</div></div></figure>`;
}

const NOTES = '<ul class="uix-ld-notes">'
  + '<li><b>No logo</b> (user decision 2026-12-06): neither the user\'s logo nor vanilla\'s green text logo (GuiCompositeMainMenuLeft.RenderBg draws it at 70 % of the window width on these screens; BetterUIX blanks it while a restyled screen shows).</li>'
  + `<li><b>Height policy</b> (loadingScreenLayout): the panel takes its preferred height and shrinks (to ${LOADING_SCREEN.panelMinHeight}) when the window is short. The panel is vanilla's ${LOADING_SCREEN.panelWidth} wide (clamped to the window); the whole stack (status line, panel, button, logs link) is centred vertically between the top and the bar.</li>`
  + '<li><b>No progress bar:</b> vanilla exposes no progress fraction (singleplayer: story lines only; multiplayer: kilobytes received without a total), so none is drawn.</li>'
  + '<li><b>Bar:</b> mainmenu.bar edge to edge with the version on the right (vanilla draws only the version number on these screens; no account text, no quote).</li>'
  + '</ul>';

export function loadingScreensSection(theme) {
  lastTheme = theme;
  return section('World loading screens (UixLoadingScreenLayout / UixLoadingScreenStyles; with BetterMods)',
    'Approved 2026-12-05 with the recommendations and built in C# (key RestyleLoadingScreens; in game the version stays the vanilla text bottom right): the world loading / connecting screen in the welcome-screen look, with BetterMods installed and enabled (same gate as the main menu rework). Vanilla\'s animated menu background stays; there is no logo (vanilla\'s green text logo is blanked; decision 2026-12-06), the dark box becomes the translucent greeting-box panel (loading.panel), the legacy brown scrollbar the BetterUIX scrollbar (scrollbar.track / .thumb), Cancel an ornate button (button.ornate.adventure), and the version sits in the full-width bar (mainmenu.bar). Pick a state: singleplayer load, multiplayer connect (four phases) and the connection error are the screen itself; Disconnected and Saving / leaving are sibling screens, recommended and optional. Pick any part with the Style exporter.',
    `<div class="uix-iface-row" data-ld-root>${demo()}</div>${NOTES}`);
}

// ---------- wiring ----------

/** Thumb from the log's scroll position (BetterUIX scrollbar; full inert track when nothing scrolls). */
function syncThumb(panel) {
  const log = panel?.querySelector('[data-ld-log]');
  const sb = panel?.querySelector('[data-ld-sb]');
  const thumb = sb?.querySelector('[data-ld-thumb]');
  if (!log || !thumb) return;
  const trackH = sb.clientHeight;
  const fraction = log.scrollHeight > 0 ? Math.min(1, log.clientHeight / log.scrollHeight) : 1;
  thumb.style.display = fraction >= 1 ? 'none' : '';
  const h = Math.max(trackH * 0.08, trackH * fraction);
  const range = Math.max(1, log.scrollHeight - log.clientHeight);
  thumb.style.height = `${h}px`;
  thumb.style.top = `${(trackH - h) * (log.scrollTop / range)}px`;
}

export function wireLoadingScreens(root, report) {
  const host = () => root.querySelector('[data-ld-root]');
  const say = (t) => report(`Loading screen: ${t} (preview only)`);
  const fit = () => {
    const h = host();
    const frame = h?.querySelector('[data-ld-frame]');
    const stage = frame?.querySelector('[data-ld-stage]');
    if (!frame || !stage) return;
    const w = Number(frame.dataset.w);
    const hh = Number(frame.dataset.h);
    const k = Math.min(1, Math.max(0.2, (h.clientWidth - 8) / w));
    frame.style.width = `${w * k}px`;
    frame.style.height = `${hh * k}px`;
    stage.style.transform = `scale(${k})`;
  };
  const panel = () => host()?.querySelector('[data-ld-panel]');
  const refreshLog = () => {
    const p = panel();
    const log = p?.querySelector('[data-ld-log]:not([data-ld-static])');
    if (!log || !lastTheme) return;
    log.innerHTML = logHtml(MM_SIZES[state.size].scale, loadingColors(lastTheme));
    log.scrollTop = log.scrollHeight; // vanilla: ScrollToBottom whenever the text changed
    syncThumb(p);
  };
  const stop = () => { clearInterval(timer); timer = 0; };
  /** Vanilla's timing: a log line per 400 ms poll, dots every 500 ms, multiplayer text every 150 ms. */
  const start = () => {
    stop();
    const sc = state.screen;
    if (sc === 'sp' || sc === 'exit') {
      timer = setInterval(() => {
        if (!root.isConnected) { stop(); return; }
        if (state.shown < logLines().length) {
          state.shown++;
          refreshLog();
          if (state.shown >= logLines().length) start(); // switch to the dots period (or stop on the exit screen)
          return;
        }
        if (!launching()) { stop(); return; }
        state.dots = (state.dots % 3) + 1;
        refreshLog();
      }, state.shown < logLines().length ? LOADING_MOCK.logIntervalMs : LOADING_MOCK.dotsIntervalMs);
    } else if (sc === 'mp' && state.mp === 'downloading') {
      timer = setInterval(() => {
        const kb = host()?.querySelector('[data-ld-kb]');
        if (!root.isConnected || !kb) { stop(); return; }
        state.kb += LOADING_MOCK.kilobytesPerTick;
        kb.textContent = fmt(LOADING_TEXT.mpKilobytes, state.kb);
      }, 150);
    }
  };
  const rerender = () => {
    const h = host();
    if (!h || !lastTheme) return;
    h.innerHTML = demo();
    fit();
    applyOrnateCapShift(h);
    const p = panel();
    const log = p?.querySelector('[data-ld-log]');
    if (log && !log.hasAttribute('data-ld-static')) log.scrollTop = log.scrollHeight;
    syncThumb(p);
    start();
  };
  const restartLog = () => { state.shown = 1; state.dots = 1; };

  const h0 = host();
  if (h0 && typeof ResizeObserver !== 'undefined') new ResizeObserver(fit).observe(h0);
  restartLog();
  rerender();
  loadOrnatePalettes().then(() => { if (root.isConnected) applyOrnateCapShift(host()); }).catch(() => {});

  root.addEventListener('click', (e) => {
    if (!e.target.closest('[data-ld-demo]')) return;
    const t = (sel) => e.target.closest(sel);
    let el;
    if ((el = t('[data-ld-screen]'))) { state.screen = el.dataset.ldScreen; restartLog(); state.kb = 0; rerender(); return; }
    if ((el = t('[data-ld-sp]'))) { state.sp = el.dataset.ldSp; restartLog(); rerender(); return; }
    if ((el = t('[data-ld-mp]'))) { state.mp = el.dataset.ldMp; state.kb = 0; rerender(); return; }
    if ((el = t('[data-ld-disc]'))) { state.disc = el.dataset.ldDisc; rerender(); return; }
    if ((el = t('[data-ld-size]'))) { state.size = Number(el.dataset.ldSize); rerender(); return; }
    if (t('[data-ld-replay]')) { restartLog(); rerender(); return; }
    if ((el = t('[data-ld-report]'))) say(el.dataset.ldReport);
  });
  root.addEventListener('wheel', (e) => {
    const p = e.target.closest('[data-ld-stage] [data-ld-panel]');
    const log = p?.querySelector('[data-ld-log]');
    if (!log || log.scrollHeight <= log.clientHeight) return;
    e.preventDefault();
    log.scrollTop += e.deltaY;
    syncThumb(p);
  }, { passive: false });
  root.addEventListener('keydown', (e) => {
    if (e.key !== 'Escape' || !e.target.closest?.('[data-ld-stage]')) return;
    if (state.screen === 'disc') say('Escape: home screen (vanilla GuiScreenDisconnected)');
  });
}

/** New style classes (proposed UixLoadingScreenStyles; for the hand-over and the exporter). Reused: scrollbar.track, scrollbar.thumb, button.ornate.adventure, button.ghost, mainmenu.bar. */
export const LOADING_STYLE_CLASSES = [
  'loading.panel', 'loading.panel.error', 'loading.status', 'loading.logline', 'loading.logline.meta', 'loading.logline.error',
  'loading.message', 'loading.title', 'loading.reason',
];
