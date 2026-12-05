// DEV ONLY: shared headless-Edge launcher for the playground/dev CDP runners (style-roundtrip.mjs, recreate.mjs).
//
// - Fresh temp profile per launch; DevTools on an ephemeral port (--remote-debugging-port=0). The real port and the
//   browser websocket path are read from <profile>/DevToolsActivePort, and /json/version on that port must report the
//   same websocket path, so a stale browser that happens to hold a port can never be driven by mistake.
// - close() kills the WHOLE browser (on Windows ChildProcess.kill() only ends the launcher pid and leaves the
//   browser / renderer / GPU children running). The launcher pid is tree-killed, and because msedge.exe may hand off
//   to a relaunched browser and exit (e.g. with a pending Edge update) - orphaning the real browser tree - every
//   process whose command line carries the unique profile dir is tree-killed too. close() then waits until none is
//   left and removes the profile (retrying on Windows file locks).
// - SIGINT / SIGTERM / uncaughtException / unhandledRejection / process exit also kill the tree synchronously.

import { spawn, spawnSync } from 'node:child_process';
import { rmSync } from 'node:fs';
import { mkdtemp, readFile, rm } from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const sleepSync = (ms) => Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms);
const isWin = process.platform === 'win32';

// Pids of every process (of the browser executable) whose command line contains `token` (the unique profile dir name).
function findPids(exe, token) {
  if (isWin) {
    const ps = `Get-CimInstance Win32_Process -Filter "Name='${path.basename(exe)}'" | Where-Object { $_.CommandLine -like '*${token}*' } | ForEach-Object { $_.ProcessId }`;
    const r = spawnSync('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', ps], { encoding: 'utf8', windowsHide: true });
    return (r.stdout ?? '').split(/\s+/).filter(Boolean).map(Number).filter((n) => n > 0);
  }
  const r = spawnSync('pgrep', ['-f', token], { encoding: 'utf8' });
  return (r.stdout ?? '').split(/\s+/).filter(Boolean).map(Number).filter((n) => n > 0 && n !== process.pid);
}

function killPids(pids) {
  if (!pids.length) return;
  if (isWin) spawnSync('taskkill', [...pids.flatMap((p) => ['/pid', String(p)]), '/T', '/F'], { stdio: 'ignore', windowsHide: true });
  else for (const p of pids) { try { process.kill(p, 'SIGKILL'); } catch { /* gone */ } }
}

export async function launchEdge({ exe, prefix = 'betteruix-edge', args = [], timeoutMs = 30000 }) {
  const profile = await mkdtemp(path.join(os.tmpdir(), `${prefix}-`));
  const token = path.basename(profile); // unique (mkdtemp suffix): identifies every process of this browser
  const proc = spawn(exe, [
    '--headless=new', '--remote-debugging-port=0', `--user-data-dir=${profile}`, '--no-first-run',
    '--no-default-browser-check', ...args, 'about:blank',
  ], { stdio: 'ignore', windowsHide: true });

  let exited = false;
  let spawnError = null;
  const exitP = new Promise((resolve) => {
    proc.once('exit', () => { exited = true; resolve(); });
    proc.once('error', (e) => { spawnError = e; exited = true; resolve(); });
  });

  // One kill pass: the launcher tree, then every process still carrying the profile dir. Returns the survivors seen.
  const killPass = () => {
    if (proc.pid != null && !exited) killPids([proc.pid]);
    const left = findPids(exe, token);
    killPids(left);
    return left;
  };
  let cleaned = false;
  const syncCleanup = () => {
    if (cleaned) return;
    cleaned = true;
    for (let i = 0; i < 10 && killPass().length; i++) sleepSync(300);
    try { rmSync(profile, { recursive: true, force: true, maxRetries: 10, retryDelay: 200 }); } catch { /* best effort */ }
  };
  const onSignal = (sig) => { console.error(`${sig}: killing headless Edge (pid ${proc.pid})`); syncCleanup(); process.exit(sig === 'SIGINT' ? 130 : 143); };
  const onFatal = (err) => { console.error(err); syncCleanup(); process.exit(1); };
  process.on('exit', syncCleanup);
  process.on('SIGINT', onSignal);
  process.on('SIGTERM', onSignal);
  process.on('uncaughtException', onFatal);
  process.on('unhandledRejection', onFatal);
  const detach = () => {
    process.off('exit', syncCleanup);
    process.off('SIGINT', onSignal);
    process.off('SIGTERM', onSignal);
    process.off('uncaughtException', onFatal);
    process.off('unhandledRejection', onFatal);
  };

  let closed = false;
  const close = async () => {
    if (closed) return;
    closed = true;
    let left = killPass();
    for (let i = 0; i < 30 && left.length; i++) { await sleep(300); left = killPass(); }
    if (left.length) console.warn(`edge-launch: Edge processes still alive after kill: ${left.join(', ')}`);
    await Promise.race([exitP, sleep(2000)]);
    let lastErr = null;
    for (let i = 0; i < 40; i++) { // Windows keeps profile files locked for a moment after the children die
      try { await rm(profile, { recursive: true, force: true }); lastErr = null; break; } catch (e) { lastErr = e; await sleep(250); }
    }
    if (lastErr) console.warn(`edge-launch: could not remove profile ${profile}: ${lastErr.message}`);
    cleaned = true;
    detach();
  };

  try {
    let port = 0;
    let wsPath = '';
    const deadline = Date.now() + timeoutMs;
    while (!port) {
      if (spawnError) throw new Error(`Could not start Edge (${exe}): ${spawnError.message}`);
      // No "launcher exited" check: msedge.exe may hand off to a relaunched browser and exit with the browser still starting.
      if (Date.now() > deadline) throw new Error(`Edge did not write ${path.join(profile, 'DevToolsActivePort')} within ${timeoutMs} ms.`);
      try {
        const [p, w] = (await readFile(path.join(profile, 'DevToolsActivePort'), 'utf8')).split(/\r?\n/);
        if (Number(p) > 0 && w?.startsWith('/devtools/browser/')) { port = Number(p); wsPath = w.trim(); }
      } catch { /* not written yet */ }
      if (!port) await sleep(100);
    }
    const http = `http://127.0.0.1:${port}`;
    const version = await (await fetch(`${http}/json/version`)).json();
    if (!version.webSocketDebuggerUrl?.endsWith(wsPath)) {
      throw new Error(`Port ${port} is served by a different browser (expected ${wsPath}, got ${version.webSocketDebuggerUrl}).`);
    }

    const json = async (route, method = 'GET') => (await fetch(`${http}${route}`, { method })).json();
    const pageTarget = async () => {
      for (let i = 0; i < 100; i++) {
        const page = (await json('/json/list')).find((t) => t.type === 'page');
        if (page) return page;
        await sleep(100);
      }
      throw new Error('Edge has no page target.');
    };
    return {
      pid: proc.pid, port, profile, http, browserWsUrl: version.webSocketDebuggerUrl, product: version.Browser,
      json, pageTarget,
      newTab: () => json('/json/new?about:blank', 'PUT'),
      closeTab: (id) => fetch(`${http}/json/close/${id}`).catch(() => {}),
      close,
    };
  } catch (e) {
    await close();
    throw e;
  }
}
