// DEV ONLY: batch runner for style-roundtrip.html. No npm dependencies: drives headless Microsoft Edge over the
// Chrome DevTools Protocol with Node's built-in WebSocket (Node 20: run with --experimental-websocket; Node 22+: no flag).
//
//   node --experimental-websocket playground/dev/style-roundtrip.mjs [--base http://localhost:5174] [--out <dir>]
//        [--fixtures <dir>] [--themes default,ember-ash,rustbound,grave-moss] [--edge <msedge.exe>]
//
// Needs the playground server running (playground/serve.ps1). Per theme preset it
//   - writes every exported style document (exactly the exporter's serializeStyleDocument text) to
//     <fixtures>/<theme name>/<style class>.json, plus <fixtures>/manifest.json,
//   - takes a full-page screenshot at device pixel ratio 1 (<out>/<theme>-page.png),
//   - pixel-diffs every original / re-render pair in the page and writes <out>/results.json + <out>/results.md,
//   - writes [original | re-render | diff x8] composites for every pair beyond tolerance plus a few passes.

import { spawn } from 'node:child_process';
import { mkdir, writeFile, rm } from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const repo = path.resolve(here, '..', '..');
const arg = (name, fallback) => {
  const i = process.argv.indexOf(`--${name}`);
  return i > 0 ? process.argv[i + 1] : fallback;
};
const BASE = arg('base', 'http://localhost:5174');
const OUT = path.resolve(arg('out', path.join(os.tmpdir(), 'betteruix-style-check')));
const FIXTURES = path.resolve(arg('fixtures', path.join(repo, 'BetterUIX.Tests', 'Fixtures', 'StyleExport')));
const THEMES = arg('themes', 'default,ember-ash,rustbound,grave-moss').split(',');
const EDGE = arg('edge', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe');
const QUERY = arg('query', ''); // extra page query, e.g. bgorigin=border-box (diagnostic re-render variant)
const WRITE_FIXTURES = !process.argv.includes('--no-fixtures');
const PORT = 9339;
const PASS_SAMPLES = ['button.primary/hover', 'card/normal'];

if (typeof WebSocket === 'undefined') {
  console.error('No global WebSocket: run with node --experimental-websocket (Node 20) or Node 22+.');
  process.exit(2);
}

const CSHARP = {
  'button.primary': 'UixButtonStyles.For(UixButtonVariant.Primary, theme)',
  'button.secondary': 'UixButtonStyles.For(UixButtonVariant.Secondary, theme)',
  'button.outline': 'UixButtonStyles.For(UixButtonVariant.Outline, theme)',
  'button.ghost': 'UixButtonStyles.For(UixButtonVariant.Ghost, theme)',
  'button.danger': 'UixButtonStyles.For(UixButtonVariant.Danger, theme)',
  card: 'UixCardStyles.Card(theme, raised: false)',
  'card.raised': 'UixCardStyles.Card(theme, raised: true)',
};
const NOTES = {
  button: 'Exported from <button class="uix-btn uix-btn--<variant> uix-btn--md">. The C# class leaves Radius at 0; UixButton overrides every state with UixButtonStyles.Metrics(Md).Radius (= radii.md), which is what the playground paints and the export carries.',
  card: 'Exported from <article class="uix-card[ uix-card--raised] uix-card--lift" data-elevation="1">: the C# class Hover is the lifted variant, which CSS only paints with hover-lift.',
};
const THEME_FILES = { default: 'playground/theme.default.json' };

async function waitForTarget() {
  for (let i = 0; i < 100; i++) {
    try {
      const list = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json();
      const page = list.find((t) => t.type === 'page');
      if (page) return page.webSocketDebuggerUrl;
    } catch { /* not up yet */ }
    await new Promise((r) => setTimeout(r, 100));
  }
  throw new Error('Edge DevTools endpoint did not come up.');
}

function connect(url) {
  const ws = new WebSocket(url);
  let id = 0;
  const pending = new Map();
  const waiters = [];
  ws.onmessage = (e) => {
    const m = JSON.parse(e.data);
    if (m.id && pending.has(m.id)) {
      const { resolve, reject } = pending.get(m.id);
      pending.delete(m.id);
      if (m.error) reject(new Error(`${m.error.message} ${m.error.data ?? ''}`)); else resolve(m.result);
    } else if (m.method) {
      for (let i = waiters.length - 1; i >= 0; i--) if (waiters[i].method === m.method) waiters.splice(i, 1)[0].resolve(m.params);
    }
  };
  const send = (method, params = {}) => new Promise((resolve, reject) => {
    const i = ++id;
    pending.set(i, { resolve, reject });
    ws.send(JSON.stringify({ id: i, method, params }));
  });
  const once = (method) => new Promise((resolve) => waiters.push({ method, resolve }));
  const evaluate = async (expression) => {
    const r = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
    if (r.exceptionDetails) throw new Error(`page: ${r.exceptionDetails.exception?.description ?? r.exceptionDetails.text}`);
    return r.result.value;
  };
  return new Promise((resolve, reject) => {
    ws.onopen = () => resolve({ send, once, evaluate, close: () => ws.close() });
    ws.onerror = (e) => reject(new Error(`WebSocket: ${e.message ?? e}`));
  });
}

const fmt = (v) => (v === 0 ? '0' : String(v));
const cell = (s) => String(s).replace(/\|/g, '\\|');

async function main() {
  const profile = path.join(os.tmpdir(), `betteruix-rt-edge-${process.pid}`);
  const edge = spawn(EDGE, [
    '--headless=new', `--remote-debugging-port=${PORT}`, `--user-data-dir=${profile}`, '--no-first-run',
    '--force-device-scale-factor=1', '--hide-scrollbars', '--force-color-profile=srgb', '--window-size=1600,1200', 'about:blank',
  ], { stdio: 'ignore' });
  try {
    const cdp = await connect(await waitForTarget());
    await cdp.send('Page.enable');
    await mkdir(OUT, { recursive: true });
    await mkdir(FIXTURES, { recursive: true });
    const manifest = [];
    const all = [];
    const shots = [];

    for (const themeId of THEMES) {
      await cdp.send('Emulation.setDeviceMetricsOverride', { width: 1600, height: 1200, deviceScaleFactor: 1, mobile: false });
      const loaded = cdp.once('Page.loadEventFired');
      await cdp.send('Page.navigate', { url: `${BASE}/playground/dev/style-roundtrip.html?theme=${encodeURIComponent(themeId)}${QUERY ? `&${QUERY}` : ''}` });
      await loaded;
      await cdp.evaluate('window.roundtrip.ready');
      const themeName = await cdp.evaluate('window.roundtrip.themeName');

      for (const f of WRITE_FIXTURES ? await cdp.evaluate('window.roundtrip.fixtures()') : []) {
        const rel = `${themeName}/${f.style}.json`;
        await mkdir(path.join(FIXTURES, themeName), { recursive: true });
        await writeFile(path.join(FIXTURES, rel), f.text, 'utf8');
        const kind = f.style.startsWith('button.') ? 'button' : 'card';
        manifest.push({
          file: rel, theme: themeName, preset: themeId,
          themeFile: THEME_FILES[themeId] ?? `playground/themes/${themeId}.json`,
          builtin: f.style, csharp: CSHARP[f.style], element: f.element, notes: NOTES[kind],
        });
      }

      // Viewport = whole document, so every pair is inside the screenshot.
      const w = Math.max(1600, await cdp.evaluate('window.roundtrip.pageWidth()'));
      await cdp.send('Emulation.setDeviceMetricsOverride', { width: w, height: 1200, deviceScaleFactor: 1, mobile: false });
      const h = await cdp.evaluate('window.roundtrip.pageHeight()');
      await cdp.send('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: 1, mobile: false });
      await cdp.evaluate('new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r)))');
      const shot = await cdp.send('Page.captureScreenshot', { format: 'png' });
      const pagePng = path.join(OUT, `${themeName}-page.png`);
      await writeFile(pagePng, Buffer.from(shot.data, 'base64'));
      shots.push(pagePng);

      // Composites for every pair; only the interesting ones are written below.
      const { results, images } = await cdp.evaluate(
        `window.roundtrip.diff(${JSON.stringify(`data:image/png;base64,${shot.data}`)}, window.roundtrip.pairKeys())`,
      );
      for (const r of results) {
        r.theme = themeName;
        all.push(r);
        const key = `${r.style}/${r.state}`;
        // Composites for the first theme only (the page screenshots cover the rest).
        const keep = themeId === THEMES[0] && (r.pctOverTol > 0 || r.semantic.length > 0 || PASS_SAMPLES.includes(key));
        if (keep && images[key]) {
          const file = path.join(OUT, `${themeName}__${r.style}__${r.state}.png`);
          await writeFile(file, Buffer.from(images[key].split(',')[1], 'base64'));
          r.composite = file;
          shots.push(file);
        }
      }
      console.log(`${themeName}: ${results.length} pairs, ${results.filter((r) => r.pctOverTol > 0).length} beyond tolerance`);
    }

    if (WRITE_FIXTURES) await writeFile(path.join(FIXTURES, 'manifest.json'), `${JSON.stringify({
      generator: 'playground/dev/style-roundtrip.mjs (exportElementStyle on playground markup, headless Edge, DPR 1)',
      generated: new Date().toISOString(),
      notes: 'Exporter output is unedited. report/source keys are exporter metadata (ignored by UixVisualJson). Only dark presets exist in the playground (no light theme).',
      fixtures: manifest,
    }, null, 2)}\n`, 'utf8');

    for (const r of all) r.verdict = r.pctOverTol === 0 ? 'PASS' : r.losses.length ? 'EXPLAINED' : 'UNEXPLAINED';
    await writeFile(path.join(OUT, 'results.json'), JSON.stringify(all, null, 2), 'utf8');
    const lines = [
      '# Style export round-trip: pixel diff results',
      '',
      `Original playground element (state forced) vs specToCss(exported state), headless Edge, DPR 1, tolerance 2/255 per channel (TOLERANCE in style-roundtrip.js).${QUERY ? ` Page variant: ${QUERY}.` : ''}`,
      'Verdict: PASS = no pixel beyond tolerance; EXPLAINED = diff and the export report lists a loss for that state; UNEXPLAINED = diff without a reported loss.',
      '',
      '| theme | style | state | max diff | % px > tol | % px any | verdict | report losses | semantic diff vs C# mirror |',
      '|---|---|---|---|---|---|---|---|---|',
    ];
    for (const r of all) {
      lines.push(`| ${r.theme} | ${r.style} | ${r.state} | ${fmt(r.maxDiff)} | ${fmt(r.pctOverTol)} | ${fmt(r.pctAny)} | ${r.verdict} | ${cell(r.losses.join('; ') || '-')} | ${cell(r.semantic.join('; ') || '-')} |`);
    }
    const count = (v) => all.filter((r) => r.verdict === v).length;
    lines.push('', `Totals: ${all.length} pairs; PASS ${count('PASS')}, EXPLAINED ${count('EXPLAINED')}, UNEXPLAINED ${count('UNEXPLAINED')}; semantic mismatches in ${all.filter((r) => r.semantic.length).length} pairs.`, '');
    lines.push('Screenshots:', '', ...shots.map((s) => `- ${s}`), '');
    await writeFile(path.join(OUT, 'results.md'), lines.join('\n'), 'utf8');
    console.log(`fixtures: ${manifest.length} -> ${FIXTURES}`);
    console.log(`results: ${path.join(OUT, 'results.md')}`);
    cdp.close();
  } finally {
    edge.kill();
    await new Promise((r) => setTimeout(r, 500));
    await rm(profile, { recursive: true, force: true }).catch(() => {});
  }
}

main().catch((err) => { console.error(err); process.exitCode = 1; });
