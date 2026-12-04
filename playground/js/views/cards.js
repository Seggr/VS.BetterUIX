import { header, section, btn, icon } from './_html.js';

const card = ({ title, body = '', footer = '', elevation = 1, cls = '', content = '', attrs = '' }) => `
  <article class="uix-card ${cls}" data-elevation="${elevation}" ${attrs}>
    ${title ? `<h4 class="uix-card__title">${title}</h4>` : ''}
    ${body ? `<p class="uix-card__body">${body}</p>` : ''}
    ${content ? `<div class="uix-card__content">${content}</div>` : ''}
    ${footer ? `<p class="uix-card__footer">${footer}</p>` : ''}
  </article>`;

export default {
  id: 'cards',
  title: 'Cards & Surfaces',
  icon: 'layers',
  render() {
    const elev = `<div class="pg-grid" style="--pg-min:170px">
      ${[0, 1, 2, 3, 4].map((e) => card({ title: `Elevation ${e}`, body: ['Flat, border only.', 'Resting card (default).', 'Raised / hover.', 'Menus, popovers.', 'Dialogs, modals.'][e], elevation: e })).join('')}
    </div>`;

    const lift = `<div class="pg-grid" style="--pg-min:220px">
      ${card({ title: 'Hover me', body: 'hover-lift: elevation +1, 2px up, border Lighten(0.12). Normal duration, easing-standard.', cls: 'uix-card--lift', attrs: 'tabindex="0"' })}
      ${card({ title: 'Raised + lift', body: 'card.raised uses surface-raised and the full-strength border.', cls: 'uix-card--raised uix-card--lift', elevation: 2, attrs: 'tabindex="0"' })}
      ${card({ title: 'Gradient', body: 'Primary-tinted 135° wash (showcase "Gradient" card).', cls: 'uix-card--gradient uix-card--lift', elevation: 2 })}
      ${card({ title: 'Disabled', body: 'Disabled cards drop to 60% opacity (UixCardStyles).', cls: 'is-disabled' })}
    </div>`;

    const anatomy = `<div class="pg-grid-2">
      ${card({
        title: 'Trader: Wandering merchant',
        body: 'Title (text-lg, heading weight), body (text-base, muted), content slot and footer (text-sm, muted). Padding space-5, gap space-1.5.',
        content: `<div class="pg-row">${btn('Trade', { size: 'sm', iconName: 'coin' })}${btn('Talk', { variant: 'secondary', size: 'sm' })}${btn('Leave', { variant: 'ghost', size: 'sm' })}</div>`,
        footer: 'Stock refreshes in 2 days',
        elevation: 2,
      })}
      <article class="uix-card" data-elevation="1">
        <h4 class="uix-card__title">Surfaces inside a card</h4>
        <div class="uix-panel pg-stack">
          <strong>Panel</strong>
          <span class="pg-note">Grouped region: raised tint, hairline border, radius-md, no shadow.</span>
          <div class="uix-inset pg-row" style="justify-content:space-between">
            <span>Inset well</span><span class="pg-note">recessed, inner shadow</span>
          </div>
        </div>
        <p class="uix-card__footer">Use panels to group, insets for slots / read-only values.</p>
      </article>
    </div>`;

    const dividers = `<div class="uix-card" data-elevation="0">
      <span>Above a plain divider</span>
      <hr class="uix-divider">
      <div class="uix-divider uix-divider--label" role="separator">or continue with</div>
      <div class="pg-row" style="align-items:stretch">
        <span>Left</span><span class="uix-divider uix-divider--vertical" role="separator" aria-orientation="vertical"></span>
        <span>Middle</span><span class="uix-divider uix-divider--vertical" role="separator" aria-orientation="vertical"></span>
        <span>Right</span>
      </div>
    </div>`;

    const shadowNote = `<div class="uix-alert uix-alert--callout" data-tone="info">${icon('info')}
      <p class="uix-alert__title">Shadow mapping</p>
      <p class="uix-alert__body">Each elevation level (blur, offset-y, alpha) becomes <code>box-shadow: 0 offset-y blur 0 rgba(shadow, shadow.a × alpha)</code>. The SDF shader is 50% at the shape edge and fades over ±blur with smoothstep; a CSS blur radius is a Gaussian with σ = blur / 2 over the same ±blur band, so the falloff is very close but not identical (CSS is slightly softer in the tail).</p>
    </div>`;

    return header('Cards & Surfaces', 'UixCard is shipped: gradient fill Lighten(0.02) → surface, hairline border at 70% alpha, radius-lg, elevation 1. Panels, insets and dividers are the design spec.')
      + section('Elevation 0–4', 'Shadows are only visible outside the shape (the translucent surface never shows its own shadow through it).', elev)
      + section('Hover-lift, raised, gradient, disabled', '', lift)
      + section('Anatomy, panel & inset', '', anatomy)
      + section('Divider', '', dividers)
      + section('How elevation maps to CSS', '', shadowNote);
  },
};
