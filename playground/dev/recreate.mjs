// DEV ONLY: batch runner for recreate.html (exporter stress test with independent designer CSS). No npm dependencies:
// drives headless Microsoft Edge over CDP with Node's built-in WebSocket (Node 20: --experimental-websocket).
//
//   node --experimental-websocket playground/dev/recreate.mjs [--base http://localhost:5175] [--out <dir>]
//        [--fixtures <dir>] [--themes default,ember-ash,rustbound,grave-moss,ash-blood] [--no-fixtures]
//
// Needs the playground server running (playground/serve.ps1). Per theme preset it
//   - writes every exported document (unedited serializeStyleDocument text) to <fixtures>/<theme name>/<name>.json and
//     <fixtures>/manifest.json (default <fixtures> = BetterUIX.Tests/Fixtures/StyleExport/recreations),
//   - forces :hover / :active on the ORIGINAL elements with CDP CSS.forcePseudoState (independent of the exporter's own
//     selector rewrite), waits for transitions, screenshots the page at DPR 1 and pixel-diffs original vs re-render,
//   - field-compares every exported state with the C# target, and (other presets) the default-preset export evaluated
//     under the preset (portability),
//   - writes <out>/results.json, <out>/results.md and [original | re-render | diff x8] composites to <out>/composites/.

import { mkdir, writeFile } from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { launchEdge } from './edge-launch.mjs';

const here = path.dirname(fileURLToPath(import.meta.url));
const repo = path.resolve(here, '..', '..');
const arg = (name, fallback) => {
  const i = process.argv.indexOf(`--${name}`);
  return i > 0 ? process.argv[i + 1] : fallback;
};
const BASE = arg('base', 'http://localhost:5175');
const OUT = path.resolve(arg('out', path.join(os.tmpdir(), 'betteruix-recreate-check')));
const FIXTURES = path.resolve(arg('fixtures', path.join(repo, 'BetterUIX.Tests', 'Fixtures', 'StyleExport', 'recreations')));
const THEMES = arg('themes', 'default,ember-ash,rustbound,grave-moss,ash-blood').split(',');
const EDGE = arg('edge', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe');
const WRITE_FIXTURES = !process.argv.includes('--no-fixtures');
const THEME_FILES = { default: 'playground/theme.default.json' };

if (typeof WebSocket === 'undefined') {
  console.error('No global WebSocket: run with node --experimental-websocket (Node 20) or Node 22+.');
  process.exit(2);
}

function connect(url) {
  const ws = new WebSocket(url);
  let id = 0;
  const pending = new Map();
  const waiters = [];
  const consoleLog = [];
  ws.onmessage = (e) => {
    const m = JSON.parse(e.data);
    if (m.id && pending.has(m.id)) {
      const { resolve, reject } = pending.get(m.id);
      pending.delete(m.id);
      if (m.error) reject(new Error(`${m.error.message} ${m.error.data ?? ''}`)); else resolve(m.result);
    } else if (m.method) {
      if (m.method === 'Runtime.exceptionThrown') consoleLog.push(`exception: ${m.params.exceptionDetails?.exception?.description ?? m.params.exceptionDetails?.text}`);
      if (m.method === 'Runtime.consoleAPICalled' && ['error', 'warning'].includes(m.params.type)) consoleLog.push(`${m.params.type}: ${m.params.args.map((a) => a.value ?? a.description).join(' ')}`);
      for (let i = waiters.length - 1; i >= 0; i--) if (waiters[i].method === m.method) waiters.splice(i, 1)[0].resolve(m.params);
    }
  };
  const send = (method, params = {}) => new Promise((resolve, reject) => {
    const i = ++id;
    const timer = setTimeout(() => { pending.delete(i); reject(new Error(`CDP ${method} timed out`)); }, 90000);
    pending.set(i, { resolve: (v) => { clearTimeout(timer); resolve(v); }, reject: (e) => { clearTimeout(timer); reject(e); } });
    ws.send(JSON.stringify({ id: i, method, params }));
  });
  const once = (method) => new Promise((resolve) => waiters.push({ method, resolve }));
  const evaluate = async (expression) => {
    const r = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
    if (r.exceptionDetails) throw new Error(`page: ${r.exceptionDetails.exception?.description ?? r.exceptionDetails.text}`);
    return r.result.value;
  };
  return new Promise((resolve, reject) => {
    ws.onopen = () => resolve({ send, once, evaluate, consoleLog, close: () => ws.close() });
    ws.onerror = (e) => reject(new Error(`WebSocket: ${e.message ?? e}`));
  });
}

const cell = (s) => String(s).replace(/\|/g, '\\|').replace(/\n/g, ' ');
const fmtField = (f) => `${f.field}: got ${f.got}, C# ${f.want}${f.near ? ' (near)' : ''}`;

async function forceStates(cdp) {
  const { root } = await cdp.send('DOM.getDocument', { depth: -1 });
  const { nodeIds } = await cdp.send('DOM.querySelectorAll', { nodeId: root.nodeId, selector: '[data-rc-force]' });
  for (const nodeId of nodeIds) {
    const { attributes } = await cdp.send('DOM.getAttributes', { nodeId });
    const i = attributes.indexOf('data-rc-force');
    const forced = attributes[i + 1].split(/\s+/).filter(Boolean);
    await cdp.send('CSS.forcePseudoState', { nodeId, forcedPseudoClasses: forced });
  }
  return nodeIds.length;
}

const step = (m) => console.log(`[${new Date().toISOString().slice(11, 19)}] ${m}`);

async function main() {
  let edge = null;
  try {
    edge = await launchEdge({
      exe: EDGE, prefix: 'betteruix-rc-edge',
      args: ['--force-device-scale-factor=1', '--hide-scrollbars', '--force-color-profile=srgb', '--window-size=1600,1200'],
    });
    step(`edge: pid ${edge.pid}, devtools port ${edge.port}, ${edge.product}`);
    await edge.pageTarget();
    const consoleAll = [];
    await mkdir(path.join(OUT, 'composites'), { recursive: true });
    if (WRITE_FIXTURES) await mkdir(FIXTURES, { recursive: true });
    const manifest = [];
    const all = [];
    const items = [];
    const port = [];
    const meta = {};
    let defaultDocs = null;

    for (const themeId of THEMES) {
      // A fresh tab per preset (one long-lived tab stalled on the second CSS.enable / forcePseudoState round).
      const tab = await edge.newTab();
      const cdp = await connect(tab.webSocketDebuggerUrl);
      await cdp.send('Page.enable');
      await cdp.send('Runtime.enable');
      await cdp.send('Network.enable');
      await cdp.send('Network.setCacheDisabled', { cacheDisabled: true }); // always serve the current playground JS
      await cdp.send('Emulation.setDeviceMetricsOverride', { width: 1600, height: 1200, deviceScaleFactor: 1, mobile: false });
      const loaded = cdp.once('Page.loadEventFired');
      await cdp.send('Page.navigate', { url: `${BASE}/playground/dev/recreate.html?theme=${encodeURIComponent(themeId)}` });
      await loaded;
      step(`${themeId}: loaded`);
      await cdp.evaluate('window.rc.ready');
      step(`${themeId}: built`);
      const themeName = await cdp.evaluate('window.rc.themeName');
      meta[themeId] = { themeName, hoverMedia: await cdp.evaluate('window.rc.hoverMedia()'), userAgent: await cdp.evaluate('navigator.userAgent') };

      const its = await cdp.evaluate('window.rc.items()');
      for (const it of its) {
        items.push({ theme: themeName, preset: themeId, ...it, text: undefined });
        if (!WRITE_FIXTURES || !it.text) continue;
        const rel = `${themeName}/${it.name}.json`;
        await mkdir(path.join(FIXTURES, themeName), { recursive: true });
        await writeFile(path.join(FIXTURES, rel), it.text, 'utf8');
        manifest.push({
          file: rel, theme: themeName, preset: themeId, themeFile: THEME_FILES[themeId] ?? `playground/themes/${themeId}.json`,
          target: it.target, csharp: it.csharp, element: it.element, idioms: it.idioms,
          notes: it.target === 'none' ? 'Custom-drawn control (no UixVisual style class); exported to document what the exporter does with it.' : `Recreation of the built-in class ${it.target} with independent designer CSS (playground/dev/recreate.css).`,
        });
      }
      if (themeId === 'default') defaultDocs = await cdp.evaluate('window.rc.docs()');
      else if (defaultDocs) {
        for (const p of await cdp.evaluate(`window.rc.portability(${JSON.stringify(defaultDocs)})`)) port.push({ theme: themeName, ...p });
      }

      step(`${themeId}: fixtures + portability done`);
      const w = Math.max(1600, await cdp.evaluate('window.rc.pageWidth()'));
      await cdp.send('Emulation.setDeviceMetricsOverride', { width: w, height: 1200, deviceScaleFactor: 1, mobile: false });
      const h = await cdp.evaluate('window.rc.pageHeight()');
      await cdp.send('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: 1, mobile: false });
      await cdp.send('DOM.enable');
      await cdp.send('CSS.enable');
      meta[themeId].forcedNodes = await forceStates(cdp);
      await new Promise((r) => setTimeout(r, 1200)); // let transitions (incl. the !important one) settle
      await cdp.evaluate('new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r)))');
      step(`${themeId}: forced, screenshot`);
      const shot = await cdp.send('Page.captureScreenshot', { format: 'png' });
      await writeFile(path.join(OUT, `${themeName}-page.png`), Buffer.from(shot.data, 'base64'));
      const { results, images } = await cdp.evaluate(
        `window.rc.diff(${JSON.stringify(`data:image/png;base64,${shot.data}`)}, window.rc.pairKeys())`,
      );
      for (const r of results) {
        r.theme = themeName;
        all.push(r);
        const key = `${r.name}/${r.state}`;
        if (images[key] && (r.pctOverTol > 0 || themeId === 'default')) {
          const file = path.join(OUT, 'composites', `${themeName}__${r.name}__${r.state}.png`);
          await writeFile(file, Buffer.from(images[key].split(',')[1], 'base64'));
          r.composite = file;
        }
      }
      consoleAll.push(...cdp.consoleLog.map((c) => `${themeName}: ${c}`));
      cdp.close();
      await edge.closeTab(tab.id);
      console.log(`${themeName}: ${results.length} pairs, ${results.filter((r) => r.pctOverTol > 0).length} beyond tolerance, ${meta[themeId].forcedNodes} forced nodes`);
    }

    if (WRITE_FIXTURES) await writeFile(path.join(FIXTURES, 'manifest.json'), `${JSON.stringify({
      generator: 'playground/dev/recreate.mjs (exportElementStyle on independent designer CSS playground/dev/recreate.css, headless Edge, DPR 1)',
      generated: new Date().toISOString(),
      notes: 'Exporter output is unedited (report/source keys included). These are stress-test recreations, NOT golden values: several exports are known to differ from the C# class (see the exporter stress-test findings). target "none" = custom-drawn control without a UixVisual style class.',
      fixtures: manifest,
    }, null, 2)}\n`, 'utf8');

    for (const r of all) r.verdict = r.pctOverTol === 0 ? 'PASS' : r.losses.length ? 'EXPLAINED' : 'UNEXPLAINED';
    await writeFile(path.join(OUT, 'results.json'), JSON.stringify({ meta, items, pairs: all, portability: port, console: consoleAll }, null, 2), 'utf8');
    const lines = [
      '# Exporter stress test: designer recreations',
      '',
      `Meta: ${JSON.stringify(meta)}`,
      '',
      '| theme | element | state | max | %px>tol | verdict | report losses | field diffs vs C# | known deviations |',
      '|---|---|---|---|---|---|---|---|---|',
    ];
    for (const r of all) {
      lines.push(`| ${r.theme} | ${r.name} | ${r.state} | ${r.maxDiff} | ${r.pctOverTol} | ${r.verdict}${r.rerenderError ? ` ${r.rerenderError}` : ''} | ${cell(r.losses.join('; ') || '-')} | ${cell(r.fields.map(fmtField).join('; ') || '-')} | ${cell(r.deviations.map(fmtField).join('; ') || '-')} |`);
    }
    lines.push('', '## Portability (default-preset export evaluated under another preset, new diffs only)', '');
    for (const p of port) lines.push(`- ${p.theme} ${p.name}/${p.state}: ${p.diffs.map(fmtField).join('; ')}`);
    lines.push('', '## Export errors', '', ...items.filter((i) => i.error).map((i) => `- ${i.theme} ${i.name}: ${i.error}`), '');
    lines.push('## Console', '', ...consoleAll.map((c) => `- ${c}`), '');
    await writeFile(path.join(OUT, 'results.md'), lines.join('\n'), 'utf8');
    console.log(`fixtures: ${manifest.length} -> ${FIXTURES}`);
    console.log(`results: ${path.join(OUT, 'results.md')}`);
  } finally {
    await edge?.close();
  }
}

main().catch((err) => { console.error(err); process.exitCode = 1; });
