import { header, section, btn, icon, spinner } from './_html.js';
import { toast } from '../widgets/overlay.js';

const TONES = [
  ['info', 'info', 'New handbook entries', 'You discovered 3 new recipes. Open the handbook (H) to read them.'],
  ['success', 'check-circle', 'World saved', 'All chunks were written to disk.'],
  ['warning', 'alert-triangle', 'Temporal storm approaching', 'Stability will drop sharply in about 2 in-game hours.'],
  ['danger', 'x-circle', 'Connection lost', 'The server stopped responding. Your progress since the last autosave may be lost.'],
];

const STATS = [
  { id: 'health', label: 'Health', tone: 'danger', icon: 'heart', value: 14, max: 20, seg: 10 },
  { id: 'satiety', label: 'Satiety', tone: 'warning', icon: 'apple', value: 1100, max: 1500, seg: 15 },
  { id: 'oxygen', label: 'Oxygen', tone: 'info', icon: 'droplet', value: 8, max: 10, seg: 10 },
  { id: 'stability', label: 'Temporal stability', tone: 'success', icon: 'clock', value: 72, max: 100, seg: 4 },
];

export default {
  id: 'feedback',
  title: 'Feedback',
  icon: 'bell',
  render() {
    const badges = `<div class="pg-stack">
      <div class="pg-row">
        <span class="uix-badge">Primary</span>
        <span class="uix-badge uix-badge--secondary">Secondary</span>
        <span class="uix-badge uix-badge--outline">Outline</span>
        <span class="uix-badge uix-badge--info"><span class="uix-badge__dot"></span>Info</span>
        <span class="uix-badge uix-badge--success"><span class="uix-badge__dot"></span>Online</span>
        <span class="uix-badge uix-badge--warning">${icon('alert-triangle')}Unstable</span>
        <span class="uix-badge uix-badge--danger">${icon('x')}Hostile</span>
      </div>
      <div class="pg-row">
        <span class="uix-badge-anchor">${btn('', { variant: 'secondary', iconName: 'bell', attrs: 'aria-label="Notifications, 3 unread" data-tooltip="Notifications"' })}<span class="uix-badge">3</span></span>
        <span class="uix-badge-anchor">${btn('Mail', { variant: 'outline', iconName: 'file' })}<span class="uix-badge">12</span></span>
        <span class="uix-chip" data-uix-style="chip">${icon('leaf')}Spring, day 4</span>
        <span class="uix-chip" data-uix-style="chip">${icon('sun')}24 °C</span>
      </div>
    </div>`;

    const alerts = `<div class="pg-stack">
      ${TONES.map(([tone, ic, title, body], i) => `<div class="uix-alert" data-tone="${tone}" role="${tone === 'danger' ? 'alert' : 'status'}">
        ${icon(ic)}<p class="uix-alert__title">${title}</p>
        ${btn('', { variant: 'ghost', size: 'sm', iconName: 'x', cls: 'uix-alert__close', attrs: 'aria-label="Dismiss" data-dismiss' })}
        <p class="uix-alert__body">${body}</p>
        ${i === 3 ? `<div class="uix-alert__actions">${btn('Reconnect', { variant: 'danger', size: 'sm', iconName: 'refresh' })}${btn('Main menu', { variant: 'ghost', size: 'sm' })}</div>` : ''}
      </div>`).join('')}
      <div class="pg-grid" style="--pg-min:220px">
        ${TONES.map(([tone, ic, title]) => `<div class="uix-alert uix-alert--callout" data-tone="${tone}">${icon(ic)}<p class="uix-alert__title">${title}</p><p class="uix-alert__body">Callout variant: left accent only.</p></div>`).join('')}
      </div>
    </div>`;

    const toasts = `<div class="pg-row">
      ${TONES.map(([tone, ic, title]) => btn(title.split(' ')[0] + '…', { variant: tone === 'danger' ? 'danger' : tone === 'info' ? 'primary' : 'secondary', size: 'sm', iconName: ic, attrs: `data-toast="${tone}"` })).join('')}
      ${btn('Burst ×4', { variant: 'outline', size: 'sm', attrs: 'data-toast="burst"' })}
    </div>
    <p class="pg-note" style="margin-top:8px">Toasts stack bottom-right of the stage (max 4), enter with motion-slow + easing-emphasized, auto-dismiss after 5 s (hover pauses the timer).</p>`;

    const progress = `<div class="pg-grid-2">
      <div class="pg-stack">
        <div><div class="uix-progress-label"><span>Smelting copper</span><span data-progress-text>40%</span></div>
          <div class="uix-progress" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-valuenow="40" data-progress><div class="uix-progress__bar" style="--value:40%"></div></div></div>
        <div class="pg-row">${btn('−10', { variant: 'outline', size: 'sm', attrs: 'data-progress-step="-10"' })}${btn('+10', { variant: 'outline', size: 'sm', attrs: 'data-progress-step="10"' })}${btn('Run', { variant: 'secondary', size: 'sm', iconName: 'refresh', attrs: 'data-progress-run' })}</div>
        <div class="uix-progress" data-tone="success" role="progressbar" aria-valuenow="100"><div class="uix-progress__bar" style="--value:100%"></div></div>
        <div class="uix-progress" data-tone="warning" role="progressbar" aria-valuenow="65"><div class="uix-progress__bar" style="--value:65%"></div></div>
        <div class="uix-progress uix-progress--lg" data-tone="danger" role="progressbar" aria-valuenow="18"><div class="uix-progress__bar" style="--value:18%"></div></div>
        <div><div class="uix-progress-label"><span>Generating world…</span><span>indeterminate</span></div>
          <div class="uix-progress uix-progress--indeterminate" role="progressbar" aria-label="Generating world"><div class="uix-progress__bar"></div></div></div>
      </div>
      <div class="pg-stack">
        <div class="pg-row">${spinner('sm')}${spinner()}${spinner('lg')}<span class="pg-note">Spinner sm / md / lg</span></div>
        <div class="uix-card" data-elevation="1" data-skeleton>
          <div class="pg-row" style="flex-wrap:nowrap">
            <span class="uix-skeleton uix-skeleton--circle" style="width:40px;height:40px;flex:none"></span>
            <div class="pg-stack" style="flex:1;gap:8px"><span class="uix-skeleton" style="width:60%"></span><span class="uix-skeleton" style="width:35%;height:12px"></span></div>
          </div>
          <span class="uix-skeleton" style="height:72px"></span>
        </div>
        <div class="pg-row">${btn('Toggle loaded', { variant: 'outline', size: 'sm', attrs: 'data-skeleton-toggle' })}</div>
      </div>
    </div>`;

    const tooltips = `<div class="pg-row">
      ${btn('Top (default)', { variant: 'outline', attrs: 'data-tooltip="Tooltips appear after 450 ms on hover, instantly on keyboard focus."' })}
      ${btn('Bottom', { variant: 'outline', attrs: 'data-tooltip="Placed below" data-tooltip-side="bottom"' })}
      ${btn('', { variant: 'secondary', iconName: 'settings', attrs: 'aria-label="Settings" data-tooltip="Settings" data-kbd="Esc"' })}
      <span class="uix-badge uix-badge--outline" tabindex="0" data-tooltip="Badges and any focusable element can carry a tooltip.">Hover / focus me</span>
    </div>`;

    const stats = `<div class="uix-card" data-elevation="1" style="max-width:560px;background:color-mix(in srgb, var(--uix-color-background) 55%, transparent)">
      <div class="pg-stack">
        ${STATS.map((s) => `<div class="uix-statbar" data-tone="${s.tone}" data-stat="${s.id}" data-value="${s.value}" data-max="${s.max}" style="--_segments:${s.seg}" role="meter" aria-label="${s.label}" aria-valuemin="0" aria-valuemax="${s.max}">
          ${icon(s.icon)}
          <div class="uix-statbar__track"><div class="uix-statbar__loss"></div><div class="uix-statbar__fill"></div><div class="uix-statbar__ticks"></div><div class="uix-statbar__text"></div></div>
          <span class="pg-note" style="min-width:8ch">${s.label}</span>
        </div>`).join('')}
      </div>
      <div class="pg-row" style="margin-top:8px">
        ${btn('Take damage', { variant: 'danger', size: 'sm', iconName: 'sword', attrs: 'data-stat-act="damage"' })}
        ${btn('Heal', { variant: 'secondary', size: 'sm', iconName: 'heart', attrs: 'data-stat-act="heal"' })}
        ${btn('Eat', { variant: 'secondary', size: 'sm', iconName: 'apple', attrs: 'data-stat-act="eat"' })}
        ${btn('Dive', { variant: 'outline', size: 'sm', iconName: 'droplet', attrs: 'data-stat-act="dive"' })}
      </div>
    </div>`;

    return header('Feedback', 'Badges, alerts, toasts, progress, spinner, skeleton, tooltip and HUD-style stat bars (design spec).')
      + section('Badge & chip', 'Tinted tones mix 18% of the tone colour into the surface; text mixes the tone towards white for contrast.', badges)
      + section('Alert / callout (4 tones)', 'Info uses primary. Danger alerts use role="alert".', alerts)
      + section('Toast stack', '', toasts)
      + section('Progress, spinner, skeleton', '', progress)
      + section('Tooltip', '', tooltips)
      + section('Stat bars', 'Health / satiety style: segmented fill, a lighter "loss" trail that catches up after a delay, and a flash on change.', stats);
  },
  mount(root) {
    root.addEventListener('click', (e) => {
      const t = e.target.closest('button');
      if (!t) return;
      if (t.dataset.dismiss !== undefined) t.closest('.uix-alert').remove();
      if (t.dataset.toast) {
        const list = t.dataset.toast === 'burst' ? TONES : TONES.filter((x) => x[0] === t.dataset.toast);
        list.forEach(([tone, , title, body], i) => setTimeout(() => toast({ tone, title, body }), i * 140));
      }
      if (t.dataset.progressStep || t.dataset.progressRun !== undefined) {
        const bar = root.querySelector('[data-progress]');
        let v = Number(bar.getAttribute('aria-valuenow'));
        const set = (nv) => {
          v = Math.min(100, Math.max(0, nv));
          bar.setAttribute('aria-valuenow', String(v));
          bar.firstElementChild.style.setProperty('--value', `${v}%`);
          root.querySelector('[data-progress-text]').textContent = `${v}%`;
        };
        if (t.dataset.progressStep) set(v + Number(t.dataset.progressStep));
        else {
          set(0);
          const timer = setInterval(() => { set(v + 7); if (v >= 100) clearInterval(timer); }, 260);
        }
      }
      if (t.dataset.skeletonToggle !== undefined) {
        const card = root.querySelector('[data-skeleton]');
        if (card.dataset.loaded) {
          card.innerHTML = card.dataset.skeletonHtml;
          delete card.dataset.loaded;
        } else {
          card.dataset.skeletonHtml = card.innerHTML;
          card.dataset.loaded = '1';
          card.innerHTML = `<div class="pg-row" style="flex-wrap:nowrap"><span class="uix-list__avatar">${icon('user')}</span>
            <div><div class="uix-list__title">Saraty</div><div class="uix-list__sub">Online · Copper Crossing</div></div></div>
            <p class="uix-card__body">Loaded content replaces the skeleton at the same size, so nothing jumps.</p>`;
        }
      }
      if (t.dataset.statAct) {
        const act = t.dataset.statAct;
        const bump = (id, d) => updateStat(root.querySelector(`[data-stat="${id}"]`), d);
        if (act === 'damage') bump('health', -3 - Math.round(Math.random() * 3));
        if (act === 'heal') bump('health', 4);
        if (act === 'eat') bump('satiety', 300);
        if (act === 'dive') bump('oxygen', -3);
      }
    });
    root.querySelectorAll('[data-stat]').forEach((s) => updateStat(s, 0));
  },
};

function updateStat(el, delta) {
  const max = Number(el.dataset.max);
  const old = Number(el.dataset.value);
  const v = Math.min(max, Math.max(0, old + delta));
  el.dataset.value = String(v);
  el.setAttribute('aria-valuenow', String(v));
  const pct = (x) => `${(x / max) * 100}%`;
  const track = el.querySelector('.uix-statbar__track');
  const loss = el.querySelector('.uix-statbar__loss');
  if (delta < 0) {
    // Loss trail: jump to the old value instantly, then shrink after its delay.
    loss.style.transition = 'none';
    loss.style.setProperty('--_loss', pct(old));
    void loss.offsetWidth;
    loss.style.transition = '';
  }
  track.style.setProperty('--_value', pct(v));
  loss.style.setProperty('--_loss', pct(v));
  el.querySelector('.uix-statbar__fill').style.setProperty('--_value', pct(v));
  el.querySelector('.uix-statbar__text').textContent = `${Math.round(v)} / ${max}`;
  if (delta) {
    el.classList.remove('is-flash');
    void el.offsetWidth;
    el.classList.add('is-flash');
  }
}
