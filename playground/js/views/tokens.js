import { header, section, btn, icon, esc, slider } from './_html.js';
import * as C from '../color.js';
import { COLOR_KEYS, RADIUS_KEYS, SIZE_KEYS, SPACE_STEPS, spaceName, sampleElevation, shadowCss, themeToCssVars, fontFace } from '../theme.js';
import { NAMED_EASINGS, resolveEasing } from '../easing.js';

const PAIRS = { 'on-primary': 'primary', 'on-secondary': 'secondary', 'on-danger': 'danger' };

function ratingBadge(r) {
  const tone = r >= 7 ? 'success' : r >= 4.5 ? 'success' : r >= 3 ? 'warning' : 'danger';
  const label = r >= 7 ? 'AAA' : r >= 4.5 ? 'AA' : r >= 3 ? 'AA large' : 'fail';
  return `<span class="uix-badge uix-badge--${tone}" title="WCAG contrast ratio">${r.toFixed(2)} ${label}</span>`;
}

function curvePath(fn, w = 120, h = 80, pad = 10) {
  const pts = [];
  for (let i = 0; i <= 60; i++) {
    const t = i / 60;
    pts.push(`${(pad + t * (w - 2 * pad)).toFixed(1)},${(h - pad - fn(t) * (h - 2 * pad)).toFixed(1)}`);
  }
  return `M${pts.join(' L')}`;
}

export default {
  id: 'tokens',
  title: 'Typography & Tokens',
  icon: 'palette',
  themeDependent: true,
  render({ theme }) {
    const col = (k) => C.parseHex(theme.colors[k]);
    const bg = col('background');
    const surfaceFlat = C.flatten(col('surface'), bg);

    const swatches = `<div class="pg-grid" style="--pg-min:200px">
      ${COLOR_KEYS.map((k) => {
        const c = col(k);
        const flat = C.flatten(c, bg);
        const vsBg = C.contrastRatio(flat, bg);
        const vsSurface = C.contrastRatio(C.flatten(c, surfaceFlat), surfaceFlat);
        const pair = PAIRS[k] ? C.contrastRatio(flat, C.flatten(col(PAIRS[k]), bg)) : null;
        return `<div class="uix-panel" style="padding:10px;display:grid;gap:6px">
          <div class="pg-checker" style="height:56px;border-radius:var(--uix-radius-md);overflow:hidden;border:1px solid var(--uix-color-border)">
            <div style="height:100%;background:var(--uix-color-${k});display:grid;place-items:center;color:${C.relativeLuminance(flat) > 0.4 ? '#000' : '#fff'};font-size:13px">${PAIRS[k] ? `<span style="background:var(--uix-color-${PAIRS[k]});color:var(--uix-color-${k});padding:2px 8px;border-radius:4px">Aa on ${PAIRS[k]}</span>` : ''}</div>
          </div>
          <div class="pg-row" style="justify-content:space-between"><strong>${k}</strong><code class="pg-code">${C.toHex(c)}</code></div>
          <code class="pg-code" style="justify-self:start;font-size:11px">--uix-color-${k}</code>
          <div class="pg-row" style="gap:4px;font-size:12px"><span class="pg-note">vs bg</span>${ratingBadge(vsBg)}<span class="pg-note">vs surface</span>${ratingBadge(vsSurface)}</div>
          ${pair ? `<div class="pg-row" style="gap:4px"><span class="pg-note">vs ${PAIRS[k]}</span>${ratingBadge(pair)}</div>` : ''}
        </div>`;
      }).join('')}
    </div>`;

    const base = theme.spacing.base;
    const spacing = `<div class="pg-stack" style="gap:6px">
      ${SPACE_STEPS.filter((n) => n > 0).map((n) => `<div class="pg-row" style="flex-wrap:nowrap">
        <code class="pg-code" style="width:120px">--uix-space-${spaceName(n)}</code>
        <span class="pg-note" style="width:56px;text-align:right">${+(n * base).toFixed(2)}px</span>
        <span style="height:12px;width:var(--uix-space-${spaceName(n)});background:var(--uix-color-primary);border-radius:2px"></span>
      </div>`).join('')}
    </div>`;

    const radii = `<div class="pg-row" style="gap:16px">
      ${['none', ...RADIUS_KEYS].map((k) => `<div class="pg-stack" style="align-items:center;gap:6px">
        <div style="width:88px;height:64px;border-radius:var(--uix-radius-${k});border:1px solid var(--uix-color-border);background:var(--uix-color-surface-raised)"></div>
        <code class="pg-code">--uix-radius-${k}</code><span class="pg-note">${k === 'none' ? 0 : theme.radii[k]}px${k === 'full' ? ' (pill)' : ''}</span>
      </div>`).join('')}
    </div>`;

    const elevation = `<div class="pg-stack">
      <div class="pg-grid" style="--pg-min:150px">
        ${theme.elevation.levels.map((l, i) => `<div class="pg-stack" style="gap:8px">
          <div style="height:72px;border-radius:var(--uix-radius-lg);background:var(--uix-color-surface-raised);box-shadow:${shadowCss(theme, i)};display:grid;place-items:center;font-weight:700">${i}</div>
          <span class="pg-note">blur ${l.blur} · y ${l['offset-y']} · α ${l.alpha}</span>
        </div>`).join('')}
      </div>
      <div class="uix-panel pg-stack">
        <span class="uix-field__label">Fractional level (UixElevation.Sample, used while animating)</span>
        <div class="uix-slider-row">${slider({ label: 'Elevation level', min: 0, max: Math.max(1, theme.elevation.levels.length - 1), step: 0.05, value: 1.5, format: '{v}', output: 'elev-out' })}<output id="elev-out"></output></div>
        <div class="pg-row" style="flex-wrap:nowrap;gap:24px">
          <div data-elev-demo style="flex:none;width:140px;height:72px;border-radius:var(--uix-radius-lg);background:var(--uix-color-surface-raised)"></div>
          <code class="pg-code" data-elev-css style="white-space:normal"></code>
        </div>
      </div>
    </div>`;

    const ty = theme.typography;
    const sizes = `<div class="pg-stack" style="gap:4px">
      ${[...SIZE_KEYS].reverse().map((k) => `<div class="pg-row" style="flex-wrap:nowrap;align-items:baseline">
        <code class="pg-code" style="width:120px;flex:none">--uix-text-${k}</code><span class="pg-note" style="width:44px;flex:none">${ty.sizes[k]}px</span>
        <span style="font-size:var(--uix-text-${k});white-space:nowrap;overflow:hidden;text-overflow:ellipsis">The wolves howl beneath a copper moon</span>
      </div>`).join('')}
    </div>`;
    const face = (w) => fontFace(theme, w);
    const weights = `<div class="pg-grid" style="--pg-min:220px">
      ${[['Normal', 400, 'normal'], ['Medium', 500, 'medium'], ['Bold', 700, 'bold']].map(([n, w, key]) => `<div class="uix-panel">
        <div style="font-size:var(--uix-text-xl);font-weight:${w};font-family:${key === 'medium' ? 'var(--uix-font-family-medium)' : 'var(--uix-font-family)'}">${n} Aa Gg 0123</div>
        <div style="font-size:var(--uix-text-lg);font-weight:${w};font-style:italic;font-family:${key === 'medium' ? 'var(--uix-font-family-medium)' : 'var(--uix-font-family)'}">${key === 'medium' ? 'Medium (no italic cut)' : `${n} italic`}</div>
        <div class="pg-note">Cairo face: “${esc(face(key).family)}”${key === 'bold' ? ' + bold' : ''}</div>
      </div>`).join('')}
    </div>
    <div class="pg-grid" style="--pg-min:220px;margin-top:16px">
      <div class="uix-panel"><div class="pg-note">Heading role (${ty['heading-weight']})</div><div style="font-family:var(--uix-font-heading);font-weight:var(--uix-weight-heading);font-size:var(--uix-text-2xl);line-height:1.15">Temporal Gear</div></div>
      <div class="uix-panel"><div class="pg-note">Button role (${ty['button-weight']})</div><div style="font-family:var(--uix-font-button);font-weight:var(--uix-weight-button);font-size:var(--uix-text-base)">Craft · Smelt · Trade</div></div>
      <div class="uix-panel"><div class="pg-note">Decorative (${esc(ty['decorative-font-family'])} — not shipped, falls back to a serif)</div><div style="font-family:var(--uix-font-decorative);font-size:var(--uix-text-xl)">Vintage Story</div></div>
    </div>
    <p style="max-width:68ch;margin-top:16px">Body text at text-base with line-height ${ty['line-height']}: the rust-coloured hills roll toward a horizon of pine, and somewhere beyond them the translocator hums. Long paragraphs wrap at roughly 68 characters for comfortable reading inside dialogs.</p>`;

    const m = theme.motion;
    const std = resolveEasing(m['easing-standard']);
    const emp = resolveEasing(m['easing-emphasized']);
    const motionRows = [['fast', m['fast-ms']], ['normal', m['normal-ms']], ['slow', m['slow-ms']]];
    const motion = `<div class="pg-stack">
      ${!m.enabled ? '<div class="uix-alert" data-tone="warning">' + icon('alert-triangle') + '<p class="uix-alert__title">motion.enabled = false</p><p class="uix-alert__body">All durations resolve to 0 (UixMotion.Seconds), so these demos snap.</p></div>' : ''}
      ${!std.valid ? `<div class="uix-alert" data-tone="danger">${icon('x-circle')}<p class="uix-alert__title">Invalid easing-standard</p><p class="uix-alert__body">“${esc(m['easing-standard'])}” is not understood by UixEasing; the game falls back to ease-out.</p></div>` : ''}
      ${!emp.valid ? `<div class="uix-alert" data-tone="danger">${icon('x-circle')}<p class="uix-alert__title">Invalid easing-emphasized</p><p class="uix-alert__body">“${esc(m['easing-emphasized'])}” falls back to ease-out.</p></div>` : ''}
      <div class="pg-row">${btn('Play all', { iconName: 'refresh', size: 'sm', attrs: 'data-motion-play' })}<span class="pg-note">Each track moves its dot with the duration × easing shown.</span></div>
      <div class="pg-matrix" style="--pg-cols:2;grid-template-columns:auto 1fr 1fr;width:100%">
        <span></span><span class="pg-head">easing-standard · <code class="pg-code">${esc(m['easing-standard'])}</code></span><span class="pg-head">easing-emphasized · <code class="pg-code">${esc(m['easing-emphasized'])}</code></span>
        ${motionRows.map(([n, ms]) => `<span class="pg-label">${n} · ${ms}ms</span>
          ${['standard', 'emphasized'].map((e) => `<div class="pg-motion-track" style="position:relative;height:28px;border-radius:var(--uix-radius-full);background:var(--uix-color-surface-raised)">
            <span data-motion-dot style="position:absolute;top:4px;left:4px;width:20px;height:20px;border-radius:50%;background:var(--uix-color-primary);box-shadow:var(--uix-elevation-1);transition:left var(--uix-motion-${n}) var(--uix-ease-${e})"></span></div>`).join('')}`).join('')}
      </div>
      <span class="uix-field__label" style="margin-top:12px">Named curves (UixEasing) and their exact CSS</span>
      <div class="pg-grid" style="--pg-min:170px">
        ${Object.entries(NAMED_EASINGS).map(([name, e]) => `<div class="uix-panel" style="padding:10px">
          <svg viewBox="0 0 120 80" width="100%" height="80" aria-hidden="true">
            <rect x="10" y="10" width="100" height="60" fill="none" stroke="var(--uix-color-border)" stroke-dasharray="2 3"/>
            <path d="${curvePath(e.fn)}" fill="none" stroke="${name === m['easing-standard'] ? 'var(--uix-color-success)' : 'var(--uix-color-primary)'}" stroke-width="2"/>
          </svg>
          <div><strong>${name}</strong>${name === m['easing-standard'] ? ' <span class="uix-badge uix-badge--success">standard</span>' : ''}</div>
          <code class="pg-code" style="display:block;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;font-size:11px" title="${esc(e.css)}">${esc(e.css)}</code>
        </div>`).join('')}
        <div class="uix-panel" style="padding:10px">
          <svg viewBox="0 0 120 80" width="100%" height="80" aria-hidden="true">
            <rect x="10" y="10" width="100" height="60" fill="none" stroke="var(--uix-color-border)" stroke-dasharray="2 3"/>
            <path d="${curvePath(emp.fn)}" fill="none" stroke="var(--uix-color-warning)" stroke-width="2"/>
          </svg>
          <div><strong>easing-emphasized</strong></div>
          <code class="pg-code" style="display:block;font-size:11px">${esc(emp.css)}</code>
        </div>
      </div>
    </div>`;

    const vars = themeToCssVars(theme);
    const varTable = `<details class="uix-panel"><summary style="cursor:pointer">All ${Object.keys(vars).length} generated CSS custom properties</summary>
      <div class="pg-row" style="margin:8px 0">${btn('Copy as CSS', { variant: 'outline', size: 'sm', iconName: 'copy', attrs: 'data-copy-vars' })}</div>
      <div class="uix-table-wrap" style="max-height:320px"><table class="uix-table"><thead><tr><th data-nosort style="padding:0 12px">Property</th><th data-nosort style="padding:0 12px">Value</th></tr></thead>
      <tbody>${Object.entries(vars).map(([k, v]) => `<tr><td><code class="pg-code">${k}</code></td><td><code class="pg-code" style="white-space:normal">${esc(v)}</code></td></tr>`).join('')}</tbody></table></div>
    </details>`;

    return header('Typography & Tokens', 'Every token of the active theme, as the CSS custom properties the playground generates from it. Contrast ratios use the same WCAG maths as UixColor.ContrastRatio (translucent tokens are flattened onto the background first).')
      + section('Colours', '', swatches)
      + section('Spacing scale', `Step n = n × spacing.base (${base}px).`, spacing)
      + section('Radii', '', radii)
      + section('Elevation', 'box-shadow: 0 offset-y blur 0 rgba(shadow × alpha).', elevation)
      + section('Font sizes', '', sizes)
      + section('Weights & roles', 'Alegreya Sans from the mod assets. Medium is a separate family for Cairo; CSS registers it under both names.', weights)
      + section('Motion', 'State changes use motion-normal (motion-fast when the target state is Active) with easing-standard.', motion)
      + section('CSS variables', '', varTable);
  },
  mount(root, { theme }) {
    const demo = root.querySelector('[data-elev-demo]');
    const css = root.querySelector('[data-elev-css]');
    const slider = root.querySelector('.uix-slider[aria-label="Elevation level"]');
    const upd = () => {
      const lvl = Number(slider.dataset.value);
      const s = sampleElevation(theme, lvl);
      const v = shadowCss(theme, lvl);
      demo.style.boxShadow = v;
      css.textContent = `Sample(${lvl}) = blur ${+s.blur.toFixed(2)}, y ${+s['offset-y'].toFixed(2)}, α ${+s.alpha.toFixed(3)} → box-shadow: ${v}`;
    };
    slider.addEventListener('uix-change', upd);
    upd();

    root.querySelector('[data-motion-play]').addEventListener('click', () => {
      root.querySelectorAll('[data-motion-dot]').forEach((d) => {
        const track = d.parentElement;
        const far = d.style.left && d.style.left !== '4px';
        d.style.left = far ? '4px' : `${track.clientWidth - 24}px`;
      });
    });
    const copyBtn = root.querySelector('[data-copy-vars]');
    copyBtn.addEventListener('click', async () => {
      const text = `:root {\n${Object.entries(themeToCssVars(theme)).map(([k, v]) => `  ${k}: ${v};`).join('\n')}\n}\n`;
      const label = copyBtn.querySelector('span');
      try {
        await navigator.clipboard.writeText(text);
        label.textContent = 'Copied';
      } catch {
        label.textContent = 'Clipboard blocked';
      }
    });
  },
};
