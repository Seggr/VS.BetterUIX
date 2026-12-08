// Minor system dialogs (P3, S; vanilla-windows-inventory.md). Default export: array of window specs (format: see
// batch2-hud.js / the mockups hand-over). Contents follow the decompiled 1.22.7 composers; strings are the real English
// lang entries (start-*intro, storygenfailed-text, requireremapping-text, ...) or the hardcoded vanilla literals.
// Window children use WINDOW coordinates; the HUD piece uses SCREEN coordinates.

import * as K from './kit.js';

const { rect, esc, kbd } = K;
const P = K.SHELL.padding;
const TOP = K.SHELL.contentTop;
const IP = K.SHELL.insetPadding;
const SB_GAP = K.I.SLOT_GRID_DIALOG.scrollbarGap;
const SB_W = K.I.SLOT_GRID_DIALOG.scrollbarWidth;
const GAP = 10;

export const css = `
.mk-mn-signal { display: grid; place-items: center; }
.mk-mn-signal rect { fill: color-mix(in srgb, var(--uix-color-text-muted) 35%, transparent); }
.mk-mn-signal rect.is-on { fill: var(--uix-color-danger); }
.mk-mn-counter { font-variant-numeric: tabular-nums; color: var(--uix-color-danger); font-family: var(--uix-font-family-medium); }
.mk-mn-scroll { overflow: hidden; }
.mk-mn-log { position: absolute; inset: 0; padding: 6px 8px; overflow: hidden; margin: 0; font-family: var(--uix-font-body); font-size: var(--uix-text-sm); line-height: 1.45; white-space: pre-wrap; word-break: break-word; color: var(--uix-color-text); }
.mk-mn-log b { font-weight: normal; font-family: var(--uix-font-family-medium); }
.mk-mn-log .is-warn { color: var(--uix-color-warning); }
.mk-mn-log .is-err { color: var(--uix-color-danger); }
.mk-mn-log .is-time { color: var(--uix-color-text-muted); }
`;

// ---------- local helpers (same as batch 7; candidates for the kit) ----------

const ch = () => K.controlHeight();
const lh = () => K.lineHeight('sm');
/** Button width for a label (theme base font + padding), at least 100. */
const bw = (text) => Math.max(100, Math.ceil(K.measure(text, K.fonts().base)) + 36);

/** Greedy word wrap with the theme's sm font: number of lines text needs at width w. */
function lineCount(text, w) {
  let lines = 1;
  let cur = '';
  for (const word of String(text).split(/\s+/)) {
    const next = cur ? `${cur} ${word}` : word;
    if (cur && K.measure(next, K.fonts().sm) > w) { lines++; cur = word; } else cur = next;
  }
  return lines;
}

/**
 * Height a K.richText block (sm, line-height 1.5, paragraph margin 0.5em) needs for the given plain-text paragraphs at
 * width w (inline key caps are 22 high, so lines with one get a little extra).
 */
function richHeight(paragraphs, w, { kbdLines = 0 } = {}) {
  const size = K.theme().typography.sizes.sm;
  const line = Math.ceil(size * 1.5);
  const lines = paragraphs.reduce((n, p) => n + lineCount(p, w - 4), 0);
  return lines * line + paragraphs.length * Math.ceil(size * 0.5) + kbdLines * Math.max(0, 22 - line) + 4;
}

/** Footer row: left buttons from x0, right buttons ending at x0 + w. Items: [label, variant, report]. */
function footer(x0, y, w, { left = [], right = [] } = {}) {
  let html = '';
  let x = x0;
  for (const [t, v = 'outline', rep] of left) { const b = bw(t); html += K.button(rect(x, y, b, ch()), t, { variant: v, report: rep ?? t }); x += b + 8; }
  x = x0 + w;
  for (const [t, v = 'primary', rep] of [...right].reverse()) { const b = bw(t); x -= b; html += K.button(rect(x, y, b, ch()), t, { variant: v, report: rep ?? t }); x -= 8; }
  return html;
}

// ---------- HudDisconnected ----------

/** Connection quality glyph (IconUtil.DrawConnectionQuality stand-in): 4 rising bars, `level` lit in the danger tone. */
function signal(size, level) {
  const bars = [0, 1, 2, 3].map((i) => {
    const h = 6 + i * 5;
    return `<rect x="${1 + i * 6}" y="${24 - h}" width="4" height="${h}" rx="1"${i < level ? ' class="is-on"' : ''}/>`;
  }).join('');
  return `<svg viewBox="0 0 25 25" width="${size}" height="${size}" aria-label="Connection quality: none">${bars}</svg>`;
}

function disconnected() {
  // Composer disconnecteddialog: 380 x 60, RightTop (-10, 10), shaded BG without a title bar; text (10, 10, 330, 50),
  // connection icon 25 x 25 in the top-right corner (padding 10), seconds counter RightBottom 45 x 20.
  const text = 'Host not responding. Possible causes: Bad connection or server overloaded/crashed';
  const w = 380;
  const iconBox = 25;
  const col = 40; // icon + counter column
  const textW = w - 2 * P - col - GAP;
  const textH = lineCount(text, textW) * lh();
  const h = Math.max(P + textH + P, P + iconBox + 4 + lh() + P);
  const body = K.text(rect(P, P, textW, textH), esc(text))
    + `<div class="mk-abs mk-mn-signal" style="left:${w - P - col}px;top:${P}px;width:${col}px;height:${iconBox}px">${signal(iconBox, 1)}</div>`
    + K.text(rect(w - P - col, P + iconBox + 4, col, lh()), '<span data-mn-counter>12</span> s', { center: true, nowrap: true, style: 'color:var(--uix-color-danger)' });
  const r = K.anchor('RightTop', w, h, -K.SCREEN_PADDING, K.SCREEN_PADDING);
  const card = `<div class="mk-abs" style="left:${r.x}px;top:${r.y}px">${K.win({ w, h, title: null, body })}</div>`;
  return K.hud({ body: card, view: rect(780, 0, 500, 120), caption: 'top right, after 5 s without server packets' });
}

// ---------- GuiDialogFirstlaunchInfo ----------

const INTRO = {
  survival: {
    plain: ['New to the game? We recommend launching the first steps tutorial.',
      'At any time, press H to access the Handbook. It provides guides, tutorials and recipes and other details of all items in the game.',
      'Or you can press Shift + H to open the Handbook for the block you are currently looking at.'],
    html: `<p>New to the game? We recommend launching the <a href="#" data-report="Link: first steps tutorial">first steps tutorial</a>.</p>
      <p>At any time, press ${kbd('H')} to access the <a href="#" data-report="Link: Handbook">Handbook</a>. It provides guides, tutorials and recipes and other details of all items in the game.</p>
      <p>Or you can press ${kbd('Shift')}+${kbd('H')} to open the Handbook for the block you are currently looking at.</p>`,
    kbdLines: 2,
  },
  creative: {
    plain: ['The in-game help system for Creative building is still a work in progress, please refer to our creative mode starter guide on the wiki.',
      "If you need access to the world edit tools, hit ~ (Tilde). If that doesn't work, you can also type the command .we into the chat bar or change the key-binding in the settings."],
    html: `<p>The in-game help system for Creative building is still a work in progress, please refer to <strong><a href="#" data-report="Link: creative mode starter guide">our creative mode starter guide</a></strong> on the wiki.</p>
      <p>If you need access to the world edit tools, hit ${kbd('~')}. If that doesn't work, you can also type the command <a href="#" data-report="Link: .we">.we</a> into the chat bar or change the key-binding in the settings.</p>`,
    kbdLines: 1,
  },
};

function firstLaunch(kind) {
  // Composer helpdialog (CenterMiddle, no title bar): rich text 400 wide, then Close & never show again (left) / Close.
  const cw = 400;
  const t = INTRO[kind];
  const rh = richHeight(t.plain, cw, { kbdLines: t.kbdLines });
  const c = K.content(cw + 2 * P, 1000, { title: false });
  const fy = c.y + rh + GAP;
  const body = K.richText(rect(c.x, c.y, cw, rh), t.html)
    + footer(c.x, fy, cw, { left: [['Close & never show again.', 'ghost', 'First launch: never show again']], right: [['Close', 'primary', 'First launch: Close']] });
  const s = K.shellSize(cw, fy + ch() - c.y, { title: false });
  return K.win({ w: s.w, h: s.h, title: null, body });
}

const firstLaunchPair = () => `<div class="mk-row">${firstLaunch('survival')}${firstLaunch('creative')}</div>`;

// ---------- GuiDialogStoryGenFailed ----------

function storyGenFailed() {
  // Composer storygenfailed: title bar, inset (600 x 500 rich text + 5 padding) with a vertical scrollbar, no buttons.
  const textW = 600;
  const textH = 500;
  const inset = rect(P, TOP, textW + 2 * IP, textH + 2 * IP);
  const cw = inset.w + SB_GAP + SB_W;
  const link = (cmd) => `<a href="#" data-report="Chat: ${esc(cmd)}">${esc(cmd)}</a>`;
  const html = `<p>With this update, the game automatically attempted to add the new story chapters to your world. Unfortunately, this process failed because at least one of the locations that should have been generated was blocked by player-built structure.</p>
    <p>If you want to experience the full story you will need to manually designate a suitable location for the missing ones to spawn.</p>
    <p><strong>1. Preparation:</strong><br>Switch to Creative Mode using ${link('/gamemode creative')}.<br>Enable No Clip and Fly mode by pressing ${kbd('F3')} multiple times.</p>
    <p><strong>2. Choose an area that meets these criteria:</strong><br>Appropriate travel distance as you wish.<br>Free from player-built structures within a specific range.</p>
    <p>To check the required range for a story location, use a command like:<br>${link('/wgen story setpos locationname s[]')}.<br>Replace locationname with the name of the location you want to add from the list at the very end of this dialog.<br>This command will test your current location and return the required clearance distance for the story location.<br>Verify that the required space (as determined by the command) does not overlap with any player-built structures.</p>
    <p>Now position your player where the center of the new story location will be. This area will then be replaced and regenerated with the story structure and terrain.</p>
    <p><strong>3. Set the Story Location:</strong><br>Use the following command to save the chosen location to your current position:<br>${link('/wgen story setpos locationname s[] true')}<br>Note: This command saves the location but does not regenerate chunks immediately.</p>
    <p><strong>4. Generate New Chunks:</strong><br>Based on the output of the previous command, you’ll be told how far to delete the existing chunks.<br>Run a command like /wgen delr 1 to delete the specified chunks and allow for regeneration.</p>
    <p>Note: One chunk is by default 32 blocks.</p>
    <p>You can reopen this dialog at any time using:<br>${link('/wgen story listmissing')}</p>
    <p>Missing story locations:<br>tobiascave,treasurehunter</p>`;
  const body = K.inset(inset, K.richText(rect(IP + 4, IP, textW - 8, textH), html).replace('mk-rich ', 'mk-rich mk-mn-scroll '))
    + K.scrollbar(rect(P + inset.w + SB_GAP, TOP, SB_W, inset.h), 0.55);
  const s = K.shellSize(cw, inset.h);
  return K.win({ w: s.w, h: s.h, title: 'Automatic Story Location Generation Failed', body });
}

// ---------- GuiDialogConfirmRemapping ----------

function confirmRemapping() {
  // Composer confirmremapping: rich text 500 wide, backup switch below it, Remind me later | No, Ignore + Ok, Apply now.
  const cw = 500;
  const paras = ['This save game was created with an older version of the game, to restore some of the blocks a remapping and world reload is required. This process may take a minute or two.', 'Apply remapping now?'];
  const rh = richHeight(paras, cw);
  let y = TOP;
  let body = K.richText(rect(P, y, cw, rh), paras.map((p) => `<p>${esc(p)}</p>`).join(''));
  y += rh + GAP;
  body += K.switchRow(rect(P, y, cw, 24), 'Create a backup before applying (requires plenty of free disk space)', true);
  y += 24 + GAP + 6;
  body += footer(P, y, cw, { left: [['Remind me later', 'ghost', 'Remapping: Remind me later']], right: [['No, Ignore', 'outline', 'Remapping: No, Ignore'], ['Ok, Apply now', 'primary', 'Remapping: Ok, Apply now']] });
  const s = K.shellSize(cw, y + ch() - TOP);
  return K.win({ w: s.w, h: s.h, title: 'Upgrade required', body });
}

// ---------- GuiDialogLogViewer ----------

const LOG = [
  ['18:02:09', 'Warning', "Mod 'Primitive Survival' (3.7.4) declares a dependency on game version 1.21.0, but 1.22.7 is installed. It may not work correctly."],
  ['18:02:11', 'Warning', 'Failed resolving crafting recipe ingredient with code game:ingot-tinbronze in assets/game/recipes/grid/tool/saw.json'],
  ['18:02:11', 'Warning', "Block game:clayoven-brick defines an unknown behavior 'HorizontalOrientable2'. Will ignore."],
  ['18:02:12', 'Error', "Exception thrown while trying to load mod BetterRuins (0.4.2): System.IO.FileNotFoundException: Could not load file or assembly 'protobuf-net.Core, Version=3.2.0.0'"],
  ['18:02:12', 'Warning', 'Texture asset game:textures/block/stone/rock/granite3.png not found (used by game:rock-granite)'],
  ['18:02:14', 'Warning', 'Found 3 duplicate recipe codes in assets/primitivesurvival/recipes/barrel, the later ones will override the earlier ones'],
  ['18:02:15', 'Error', 'Shape asset game:shapes/block/wood/crate/opened.json references missing texture #lid'],
];

function logViewer() {
  // Composer dialogviewer (CenterMiddle): heading, inset (900 x 300 dynamic text, padding 3) + scrollbar, Close right.
  const textW = 900;
  const textH = 300;
  let y = TOP;
  let body = K.text(rect(P, y, textW, lh()), 'The following warnings and errors were reported during startup:', { nowrap: true });
  y += lh() + 6;
  const inset = rect(P, y, textW + 2 * IP, textH);
  const cw = inset.w + SB_GAP + SB_W;
  const lines = LOG.map(([t, lvl, msg]) => `<span class="is-time">4.12.2026 ${t}</span> <b class="${lvl === 'Error' ? 'is-err' : 'is-warn'}">[${lvl}]</b> ${esc(msg)}`).join('\n');
  body += K.inset(inset, `<pre class="mk-mn-log">${lines}</pre>`) + K.scrollbar(rect(P + inset.w + SB_GAP, y, SB_W, textH), 1);
  y += textH + GAP + 6;
  body += footer(P, y, cw, { right: [['Close', 'primary', 'Log viewer: Close']] });
  const s = K.shellSize(cw, y + ch() - TOP);
  return K.win({ w: s.w, h: s.h, title: 'Log Viewer', body });
}

// ---------- specs ----------

export default [
  {
    id: 'mn-disconnected', title: 'Host not responding', vanilla: 'HudDisconnected', assembly: 'Lib', priority: 'P3', difficulty: 'S',
    controls: ['UixCard', 'UixLabel'], gaps: [],
    note: 'Composer <code>disconnecteddialog</code>, 380 wide, RightTop (-10, 10), never closable (TryClose false); shown after 5 s without packets with the seconds counter (key <code>countertext</code>, text colour; the glyph carries the danger tone, audit CO-03) and the connection quality glyph. "Server overloaded or crashed" replaces the cause while the integrated server runs.',
    render: disconnected,
    mount(card) {
      const el = card.querySelector('[data-mn-counter]');
      let n = 12;
      const id = setInterval(() => { if (!el.isConnected) { clearInterval(id); return; } n = n >= 59 ? 5 : n + 1; el.textContent = String(n); }, 1000);
    },
  },
  {
    id: 'mn-firstlaunch', title: 'First launch info', vanilla: 'GuiDialogFirstlaunchInfo', assembly: 'Lib', priority: 'P3', difficulty: 'S',
    controls: ['UixCard', 'UixButton'], gaps: ['richtext', 'hotkey'],
    note: 'Composer <code>helpdialog</code> without a title bar: start-survivalintro (left) or start-creativeintro (right, creativebuilding playstyle) as VTML 400 wide; hotkeys render as key caps (H = handbook, Tilde = worldedit by default). "Close &amp; never show again." becomes a ghost button.',
    render: firstLaunchPair,
  },
  {
    id: 'mn-storygenfailed', title: 'Story generation failed', vanilla: 'GuiDialogStoryGenFailed', assembly: 'Surv', priority: 'P3', difficulty: 'S',
    controls: ['UixPanel', 'UixScrollbar'], gaps: ['richtext'],
    note: 'Composer <code>storygenfailed</code>: storygenfailed-text + the missing structure codes in a 600 x 500 scrolling rich text inset (chattype:// links fill the chat input). Title ellipsizes with a tooltip only when the window is narrowed.',
    render: storyGenFailed,
  },
  {
    id: 'mn-confirmremapping', title: 'Confirm remapping', vanilla: 'GuiDialogConfirmRemapping', assembly: 'Lib', priority: 'P3', difficulty: 'S',
    controls: ['UixSwitch', 'UixButton'], gaps: ['richtext'],
    note: 'Composer <code>confirmremapping</code> (500 wide): requireremapping-text, the backup switch (key <code>switch</code>, remapper-backup), then Remind me later | No, Ignore / Ok, Apply now (primary).',
    render: confirmRemapping,
  },
  {
    id: 'mn-logviewer', title: 'Log viewer', vanilla: 'GuiDialogLogViewer', assembly: 'Ess', priority: 'P3', difficulty: 'S',
    controls: ['UixLabel', 'UixPanel', 'UixScrollbar', 'UixButton'], gaps: [],
    note: 'Composer <code>dialogviewer</code>, opened by ErrorReporter with the startup warnings / errors: 900 x 300 text inset (key <code>text</code>) + scrollbar, Close. Levels tinted warning / danger, timestamps muted (sample log lines).',
    render: logViewer,
  },
];
