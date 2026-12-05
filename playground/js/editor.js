// Theme editor drawer: live token editing, load / reset / export, environment (GUI scale, backdrop).

import * as C from './color.js';
import { COLOR_KEYS, RADIUS_KEYS, SIZE_KEYS, WEIGHTS, clone, f32, parseTheme, serializeTheme } from './theme.js';
import { NAMED_EASINGS, resolveEasing } from './easing.js';

const SCALES = [1, 1.25, 1.5, 2];
const esc = (s) => String(s).replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

/**
 * store: { getTheme(), setTheme(theme, reason), getDefault(), getBase() -> { theme, label }, getEnv(), setEnv(patch) }
 * getDefault() is theme.default.json (fallback for missing keys when loading); getBase() is the selected preset.
 */
export function initEditor(store) {
  const drawer = document.getElementById('drawer');
  const body = drawer.querySelector('.pg-drawer__body');
  const statusEl = drawer.querySelector('.pg-drawer__status');
  const fileInput = drawer.querySelector('input[type=file]');
  let statusTimer = 0;

  const setStatus = (text, kind = '') => {
    statusEl.textContent = text;
    statusEl.className = `pg-drawer__status${kind ? ` is-${kind}` : ''}`;
    clearTimeout(statusTimer);
    if (kind === 'ok') statusTimer = setTimeout(() => setStatus(''), 4000);
  };

  // ---- open / close ----
  const toggleBtn = document.getElementById('drawer-toggle');
  const setOpen = (open) => {
    document.body.dataset.drawer = open ? 'open' : 'closed';
    toggleBtn.setAttribute('aria-expanded', String(open));
    drawer.inert = !open;
    store.setEnv({ drawer: open });
  };
  toggleBtn.addEventListener('click', () => setOpen(document.body.dataset.drawer !== 'open'));
  drawer.querySelector('[data-act=close]').addEventListener('click', () => { setOpen(false); toggleBtn.focus(); });
  setOpen(!!store.getEnv().drawer);

  // ---- actions ----
  const loadText = (text, source) => {
    try {
      const t = parseTheme(text, store.getDefault());
      store.setTheme(t, 'load');
      render();
      setStatus(`Loaded “${t.name}” from ${source}.`, 'ok');
    } catch (err) {
      // The game would log this and keep the built-in theme; the playground keeps the current one.
      setStatus(`Not loaded: ${err.message}`, 'error');
    }
  };
  drawer.querySelector('[data-act=load]').addEventListener('click', () => fileInput.click());
  fileInput.addEventListener('change', async () => {
    const f = fileInput.files[0];
    if (f) loadText(await f.text(), f.name);
    fileInput.value = '';
  });
  drawer.querySelector('[data-act=reset]').addEventListener('click', () => {
    const base = store.getBase();
    store.setTheme(clone(base.theme), 'reset');
    render();
    setStatus(`Reset to the “${base.label}” preset.`, 'ok');
  });
  drawer.querySelector('[data-act=export]').addEventListener('click', () => {
    const blob = new Blob([serializeTheme(store.getTheme())], { type: 'application/json' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = 'betteruix-theme.json';
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(a.href), 1000);
    setStatus('Exported betteruix-theme.json — copy it to %APPDATA%\\VintagestoryData\\ModConfig\\.', 'ok');
  });
  drawer.querySelector('[data-act=copy]').addEventListener('click', async () => {
    try {
      await navigator.clipboard.writeText(serializeTheme(store.getTheme()));
      setStatus('Theme JSON copied to the clipboard.', 'ok');
    } catch {
      setStatus('Clipboard access was blocked by the browser.', 'error');
    }
  });

  // ---- drag & drop anywhere ----
  let dragDepth = 0;
  const hasFiles = (e) => [...(e.dataTransfer?.types || [])].includes('Files');
  window.addEventListener('dragenter', (e) => {
    if (!hasFiles(e)) return;
    dragDepth++;
    setOpen(true);
    drawer.classList.add('is-dragover');
  });
  window.addEventListener('dragleave', (e) => {
    if (!hasFiles(e)) return;
    dragDepth = Math.max(0, dragDepth - 1);
    if (!dragDepth) drawer.classList.remove('is-dragover');
  });
  window.addEventListener('dragover', (e) => { if (hasFiles(e)) e.preventDefault(); });
  window.addEventListener('drop', async (e) => {
    if (!hasFiles(e)) return;
    e.preventDefault();
    dragDepth = 0;
    drawer.classList.remove('is-dragover');
    const f = e.dataTransfer.files[0];
    if (f) loadText(await f.text(), f.name);
  });

  // ---- fields ----
  const num = (path, v, { step = 1, min = '' } = {}) =>
    `<input type="number" data-path="${path}" value="${v}" step="${step}" min="${min}">`;

  const colorField = (k, hex) => {
    const c = C.parseHex(hex);
    return `<div class="pg-field"><label for="c-${k}">${k}</label><div class="pg-colorfield" data-color="${k}">
      <input type="color" id="c-${k}" value="${C.toHex6(c)}" aria-label="${k} colour">
      <input type="range" min="0" max="255" value="${Math.round(c.a * 255)}" aria-label="${k} alpha" title="alpha">
      <input type="text" value="${C.toHex(c)}" spellcheck="false" aria-label="${k} hex"></div></div>`;
  };

  function render() {
    const t = store.getTheme();
    const env = store.getEnv();
    const ty = t.typography;
    const m = t.motion;
    const easingList = `<datalist id="easing-names">${Object.keys(NAMED_EASINGS).map((n) => `<option value="${n}">`).join('')}<option value="cubic-bezier(0.2, 0, 0, 1)"></datalist>`;
    const open = new Set([...body.querySelectorAll('details[open]')].map((d) => d.dataset.sec));
    if (!body.children.length) ['env', 'colors'].forEach((s) => open.add(s));
    const det = (id, title, inner) => `<details data-sec="${id}"${open.has(id) ? ' open' : ''}><summary>${title}</summary>${inner}</details>`;

    body.innerHTML = easingList
      + det('env', 'Environment', `
        <div class="pg-field"><span>GUI scale</span><div class="pg-seg" data-env="scale">${SCALES.map((s) => `<button type="button" data-v="${s}" aria-pressed="${env.scale === s}">${s}</button>`).join('')}</div></div>
        <div class="pg-field"><label for="env-backdrop">Simulate game backdrop</label><input type="checkbox" class="pg-switch" id="env-backdrop" data-env="backdrop"${env.backdrop ? ' checked' : ''}></div>
        <div class="pg-field"><span>Dialog size</span><div class="pg-seg" data-env="dialog"><button type="button" data-v="fill" aria-pressed="${env.dialog !== 'game'}">Fill</button><button type="button" data-v="game" aria-pressed="${env.dialog === 'game'}">Game 900×640</button></div></div>`)
      + det('meta', 'Theme', `
        <div class="pg-field"><label for="t-name">name</label><input type="text" id="t-name" data-path="name" value="${esc(t.name)}"></div>
        <div class="pg-field"><label for="t-agui">apply-to-gui-style <small>(writes vanilla GuiStyle)</small></label><input type="checkbox" class="pg-switch" id="t-agui" data-path="apply-to-gui-style"${t['apply-to-gui-style'] ? ' checked' : ''}></div>`)
      + det('colors', 'Colours', COLOR_KEYS.map((k) => colorField(k, t.colors[k])).join(''))
      + det('spacing', 'Spacing & radii', `
        <div class="pg-field"><span>spacing.base <small>px</small></span>${num('spacing.base', t.spacing.base, { step: 0.5, min: 0 })}</div>
        ${RADIUS_KEYS.map((k) => `<div class="pg-field"><span>radii.${k} <small>px</small></span>${num(`radii.${k}`, t.radii[k], { min: 0 })}</div>`).join('')}`)
      + det('elevation', 'Elevation', `
        <div class="pg-levels"><span></span><span>blur</span><span>offset-y</span><span>alpha</span>
        ${t.elevation.levels.map((l, i) => `<span>${i}</span>${num(`elevation.levels.${i}.blur`, l.blur, { min: 0 })}${num(`elevation.levels.${i}.offset-y`, l['offset-y'])}${num(`elevation.levels.${i}.alpha`, l.alpha, { step: 0.01, min: 0 })}`).join('')}
        </div>
        <div class="pg-row" style="display:flex;gap:6px;margin:8px 0">
          <button type="button" class="pg-btn" data-act="add-level">+ level</button>
          <button type="button" class="pg-btn" data-act="remove-level"${t.elevation.levels.length ? '' : ' disabled'}>− level</button>
        </div>
        <p style="color:#71717a;font-size:13px;margin:0 0 8px">Controls use levels 0–4; missing levels clamp to the last one (UixElevation.Sample).</p>`)
      + det('type', 'Typography', `
        <div class="pg-field"><label for="ty-f">font-family</label><input type="text" id="ty-f" data-path="typography.font-family" value="${esc(ty['font-family'])}"></div>
        <div class="pg-field"><label for="ty-m">medium-font-family</label><input type="text" id="ty-m" data-path="typography.medium-font-family" value="${esc(ty['medium-font-family'])}"></div>
        <div class="pg-field"><label for="ty-d">decorative-font-family</label><input type="text" id="ty-d" data-path="typography.decorative-font-family" value="${esc(ty['decorative-font-family'])}"></div>
        ${SIZE_KEYS.map((k) => `<div class="pg-field"><span>sizes.${k} <small>px</small></span>${num(`typography.sizes.${k}`, ty.sizes[k], { min: 1 })}</div>`).join('')}
        ${['body', 'heading', 'button'].map((r) => `<div class="pg-field"><label for="ty-${r}">${r}-weight</label><select id="ty-${r}" data-path="typography.${r}-weight">${WEIGHTS.map((w) => `<option${ty[`${r}-weight`] === w ? ' selected' : ''}>${w}</option>`).join('')}</select></div>`).join('')}
        <div class="pg-field"><span>line-height</span>${num('typography.line-height', ty['line-height'], { step: 0.05, min: 0 })}</div>`)
      + det('motion', 'Motion', `
        ${['fast', 'normal', 'slow'].map((d) => `<div class="pg-field"><span>${d}-ms</span>${num(`motion.${d}-ms`, m[`${d}-ms`], { step: 10, min: 0 })}</div>`).join('')}
        <div class="pg-field"><label for="mo-s">easing-standard</label><input type="text" id="mo-s" list="easing-names" data-path="motion.easing-standard" data-easing value="${esc(m['easing-standard'])}"></div>
        <div class="pg-field"><label for="mo-e">easing-emphasized</label><input type="text" id="mo-e" list="easing-names" data-path="motion.easing-emphasized" data-easing value="${esc(m['easing-emphasized'])}"></div>
        <div class="pg-field"><label for="mo-en">enabled</label><input type="checkbox" class="pg-switch" id="mo-en" data-path="motion.enabled"${m.enabled ? ' checked' : ''}></div>`)
      + det('json', 'JSON (exact UixThemeJson output)', `
        <textarea data-json spellcheck="false" style="width:100%;height:260px;margin-top:4px;background:#09090b;color:#e4e4e7;border:1px solid #3f3f46;border-radius:6px;font:12px/1.4 ui-monospace,Consolas,monospace;padding:8px">${esc(serializeTheme(t, '\n'))}</textarea>
        <div style="display:flex;gap:6px;margin:6px 0 10px"><button type="button" class="pg-btn" data-act="apply-json">Apply JSON</button><span style="color:#71717a;font-size:13px;align-self:center">Paste a theme (comments + trailing commas allowed).</span></div>`);
    body.querySelectorAll('[data-easing]').forEach(validateEasing);
  }

  const validateEasing = (inp) => {
    const ok = resolveEasing(inp.value).valid;
    inp.classList.toggle('is-invalid', !ok);
    inp.title = ok ? '' : 'Unknown easing: the game falls back to ease-out';
  };

  const setPath = (t, path, value) => {
    const keys = path.split('.');
    let o = t;
    for (let i = 0; i < keys.length - 1; i++) o = o[keys[i]];
    o[keys[keys.length - 1]] = value;
  };

  const refreshJson = () => {
    const ta = body.querySelector('[data-json]');
    if (ta && document.activeElement !== ta) ta.value = serializeTheme(store.getTheme(), '\n');
  };

  const commit = (mutate) => {
    const t = clone(store.getTheme());
    mutate(t);
    store.setTheme(t, 'edit');
    refreshJson();
  };

  body.addEventListener('input', (e) => {
    const el = e.target;
    const cf = el.closest('[data-color]');
    if (cf) {
      const key = cf.dataset.color;
      const [picker, alpha, text] = cf.querySelectorAll('input');
      let c;
      if (el === text) {
        c = C.tryParseHex(text.value);
        text.classList.toggle('is-invalid', !c);
        if (!c) return;
        picker.value = C.toHex6(c);
        alpha.value = String(Math.round(c.a * 255));
      } else {
        c = { ...C.parseHex(picker.value), a: Number(alpha.value) / 255 };
        text.value = C.toHex(c);
        text.classList.remove('is-invalid');
      }
      commit((t) => { t.colors[key] = C.toHex(c); });
      return;
    }
    const path = el.dataset.path;
    if (!path) return;
    if (el.type === 'number') {
      const v = el.valueAsNumber;
      const bad = !Number.isFinite(v);
      el.classList.toggle('is-invalid', bad);
      if (bad) return;
      commit((t) => setPath(t, path, f32(v)));
    } else if (el.type === 'checkbox') {
      commit((t) => setPath(t, path, el.checked));
    } else if (el.tagName === 'SELECT' || el.type === 'text') {
      if (el.dataset.easing !== undefined) validateEasing(el);
      commit((t) => setPath(t, path, el.value));
    }
  });
  body.addEventListener('change', (e) => {
    if (e.target.dataset.env === 'backdrop') store.setEnv({ backdrop: e.target.checked });
  });
  body.addEventListener('click', (e) => {
    const b = e.target.closest('button');
    if (!b) return;
    const seg = b.closest('[data-env]');
    if (seg) {
      const key = seg.dataset.env;
      const v = key === 'scale' ? Number(b.dataset.v) : b.dataset.v;
      seg.querySelectorAll('button').forEach((x) => x.setAttribute('aria-pressed', String(x === b)));
      store.setEnv({ [key]: v });
      return;
    }
    if (b.dataset.act === 'add-level') {
      commit((t) => {
        const last = t.elevation.levels[t.elevation.levels.length - 1] ?? { blur: 0, 'offset-y': 0, alpha: 0 };
        t.elevation.levels.push({ ...last });
      });
      render();
    } else if (b.dataset.act === 'remove-level') {
      commit((t) => { t.elevation.levels.pop(); });
      render();
    } else if (b.dataset.act === 'apply-json') {
      loadText(body.querySelector('[data-json]').value, 'the JSON box');
    }
  });

  render();
  return { render, setStatus, setOpen };
}
