import { header, section, btn, icon, sw, slider, field } from './_html.js';

const tabList = (cls, items, selected = 0) => `<div class="uix-tabs__list" role="tablist">
      ${items.map((t, i) => `<button type="button" class="uix-tab${cls.includes('vertical') ? ' uix-tab--vertical' : ''}" role="tab" aria-selected="${i === selected}"${t.disabled ? ' disabled' : ''}>${t.icon ? icon(t.icon) : ''}<span title="${t.label}">${t.label}</span>${t.count ? `<span class="uix-tab__count">${t.count}</span>` : ''}</button>`).join('')}
    </div>`;

const tabs = (cls, items, panels) => `
  <div class="uix-tabs ${cls}" data-uix="tabs">
    ${tabList(cls, items)}
    ${panels.map((p) => `<div class="uix-tabs__panel" role="tabpanel">${p}</div>`).join('')}
  </div>`;

/**
 * A horizontal strip that may overflow (UixTabs + UixTabOverflow): tabs.scroll arrows at both ends, the tabs scroll between them. cls
 * 'uix-tabs--pill': the pill strip, whose track (tabs.track) is the viewport between the arrows.
 */
const overflowTabs = (items, panels, width, selected = 0, cls = '') => {
  const arrow = (dir) => `<button type="button" class="uix-tabs__scroll" data-uix-style="tabs.scroll" data-tab-step="${dir}" aria-label="Scroll tabs ${dir < 0 ? 'left' : 'right'}">${icon(dir < 0 ? 'chevron-left' : 'chevron-right')}</button>`;
  return `
  <div class="uix-tabs${cls ? ` ${cls}` : ''} uix-tabs--overflow" data-uix="tabs" style="width:${width}px">
    <div class="uix-tabs__strip">${arrow(-1)}<div class="uix-tabs__viewport">${tabList('', items, selected)}</div>${arrow(1)}</div>
    ${panels.map((p) => `<div class="uix-tabs__panel" role="tabpanel">${p}</div>`).join('')}
  </div>`;
};

const acc = (items, multiple) => `
  <div class="uix-accordion" data-uix="accordion"${multiple ? ' data-multiple' : ''}>
    ${items.map((it, i) => `<div class="uix-accordion__item">
      <button type="button" class="uix-accordion__trigger" aria-expanded="${i === 0}"><span>${it.title}</span>${icon('chevron-down')}</button>
      <div class="uix-accordion__region"><div class="uix-accordion__inner"><div class="uix-accordion__content">${it.body}</div></div></div>
    </div>`).join('')}
  </div>`;

export default {
  id: 'navigation',
  title: 'Navigation',
  icon: 'compass',
  render() {
    const horiz = tabs('', [
      { label: 'Inventory', icon: 'bookmark', count: 36 },
      { label: 'Crafting', icon: 'hammer' },
      { label: 'Character', icon: 'user' },
      { label: 'Locked', disabled: true },
    ], [
      '<p class="pg-note">The indicator slides between tabs (motion-normal, easing-emphasized). ←/→, Home/End move and activate.</p>',
      '<p class="pg-note">Crafting grid goes here.</p>',
      '<p class="pg-note">Character sheet goes here.</p>',
      '',
    ]);
    const pill = tabs('uix-tabs--pill', [{ label: 'Overview' }, { label: 'Statistics' }, { label: 'Achievements' }], [
      '<p class="pg-note">Pill tabs reuse the segmented-control look with a measured, sliding thumb.</p>',
      '<p class="pg-note">Statistics panel.</p>',
      '<p class="pg-note">Achievements panel.</p>',
    ]);
    const characterTabs = ['Character', 'Traits', 'Armor', 'Collections', 'Gourmand', 'Journal', 'Skills'].map((label) => ({ label }));
    const overflow = `<div class="pg-stack">
      ${overflowTabs(characterTabs, characterTabs.map((t) => `<p class="pg-note">${t.label} tab.</p>`), 380)}
      ${overflowTabs(characterTabs.slice(0, 3), characterTabs.slice(0, 3).map((t) => `<p class="pg-note">${t.label} tab: everything fits, no arrows.</p>`), 380)}
      ${overflowTabs(characterTabs, characterTabs.map((t) => `<p class="pg-note">${t.label} tab (pill): the track stays between the arrows, the tabs and thumb scroll inside it.</p>`), 380, 0, 'uix-tabs--pill')}
      ${overflowTabs(characterTabs.slice(0, 3), characterTabs.slice(0, 3).map((t) => `<p class="pg-note">${t.label} tab (pill): everything fits, no arrows; the track spans the strip.</p>`), 380, 0, 'uix-tabs--pill')}
    </div>`;
    const vert = tabs('uix-tabs--vertical', [
      { label: 'Graphics', icon: 'eye' }, { label: 'Sound', icon: 'bell' }, { label: 'Controls', icon: 'mouse-pointer' }, { label: 'Interface', icon: 'panel-top' },
    ], [
      `<div class="pg-stack">${field('Brightness', slider({ label: 'Brightness', value: 60, format: '{v}%' }))}${sw('Bloom', { checked: true })}${sw('Wave water', {})}</div>`,
      `<div class="pg-stack">${field('Master volume', slider({ label: 'Master volume', value: 80, format: '{v}%' }))}${sw('Mute when unfocused', { checked: true })}</div>`,
      '<p class="pg-note">Key bindings list.</p>',
      `<div class="pg-stack">${sw('Show block info HUD', { checked: true })}${sw('Compact chat', {})}</div>`,
    ]);

    const accordions = `<div class="pg-grid-2">
      ${acc([
        { title: 'How do I craft a firepit?', body: 'Place sticks and firewood on the ground, then ignite with a firestarter. Height animates via grid-template-rows 0fr → 1fr over motion-slow.' },
        { title: 'What is temporal stability?', body: 'A measure of how firmly you are anchored in reality. Single mode: opening one closes the others.' },
        { title: 'Where do I find copper?', body: 'Look for surface copper nuggets in loose stones.' },
      ], false)}
      ${acc([
        { title: 'Multiple open (data-multiple)', body: 'Any number of sections can be open.' },
        { title: 'Second section', body: 'Arrow keys move between headers.' },
        { title: 'Third section', body: 'Content is inert while collapsed so it is skipped by Tab.' },
      ], true)}
    </div>`;

    const pagination = `<div class="pg-stack">
      <nav class="uix-pagination" data-uix="pagination" data-pages="5" data-page="2"></nav>
      <nav class="uix-pagination" data-uix="pagination" data-pages="24" data-page="7"></nav>
    </div>`;

    const stepper = `<div class="uix-card" data-elevation="1" data-uix="stepper" data-current="1">
      <ol class="uix-stepper">
        ${[['Gather', 'Collect resources'], ['Craft', 'Use the grid'], ['Smelt', 'Fire the bloomery'], ['Smith', 'Anvil work']].map(([l, s]) => `
          <li class="uix-step"><span class="uix-step__dot"></span><span class="uix-step__label">${l}</span><span class="uix-step__sub">${s}</span></li>`).join('')}
      </ol>
      <div class="pg-row" style="justify-content:flex-end;margin-top:12px">
        ${btn('Back', { variant: 'ghost', size: 'sm', attrs: 'data-step-prev' })}${btn('Next', { size: 'sm', attrs: 'data-step-next' })}
      </div>
    </div>`;

    return header('Navigation', 'Tabs, accordion, pagination and a stepper (design spec). The showcase sidebar itself is a column of ghost md buttons where the selected one keeps the hover look.')
      + section('Horizontal tabs', '', horiz)
      + section('Tab overflow arrows', 'Tabs wider than the strip scroll between a left and a right arrow (tabs.scroll, UixTabOverflow / TAB_OVERFLOW): a click scrolls by one tab and aligns it at that edge, an arrow is disabled at its end, the wheel scrolls, the selected or keyboard-focused tab is scrolled into view. No arrows while everything fits. Underline strips first, then pill strips (the track is the viewport between the arrows).', overflow)
      + section('Pill tabs', '', pill)
      + section('Vertical tabs', '', vert)
      + section('Accordion', '', accordions)
      + section('Pagination', 'Ghost sm icon buttons; the current page uses the outline look with a focus-ring coloured border.', pagination)
      + section('Stepper', '', stepper);
  },
};
