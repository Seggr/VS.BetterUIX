// Batch 6 - large reworks (vanilla-windows-inventory.md). Default export: array of window specs (format: see
// batch2-hud.js / the mockups hand-over). Sizes follow the decompiled 1.22.7 composers (HudDialogChat,
// GuiDialogHandbook, GuiDialogTrader, GuiDialogConfirmPurchase, GuiDialogCreateAuction, GuiDialogueDialog,
// GuiDialogCreateCharacter, GuiDialogHairStyling) on the compact shell; strings are the real English lang entries.
//
// Local helpers (candidates for the kit): gear() rusty gear amount, toggleButton() (togglebutton gap), navTabs()
// (vertical UixTabs as a nav column), swatches() (UixChoiceGrid colour list), partPicker() (UixSelect between arrow
// buttons), numberInput() (UixNumberInput), chatInput() (chatinput gap), flatList() (flatlist gap), tradeSlot()
// (trade slot with price tag).

import * as K from './kit.js';
import { btn, select as selectHtml, number as numberHtml } from '../_html.js';
import { initWidgets } from '../../widgets/index.js';

const { rect, px, esc, icon } = K;
const S = K.SCREEN;
const P = K.SHELL;

// ---------- local helpers ----------

const slug = (s) => s.toLowerCase().replace(/\W+/g, '-');

/** Rusty gear amount (currency icon after the number), like the ItemstackTextComponent of SingleCurrencyStack. */
const gear = (n) => `<span class="mk-b6-gear">${n}${icon('settings', { size: 13, stroke: 2 })}</span>`;

/** GAP togglebutton: UixButton with a toggled state (AddToggleButton) filling r. */
const toggleButton = (r, label, pressed = false) =>
  `<div class="mk-place" style="${px(r)}">${btn(esc(label), { variant: 'outline', size: 'sm', cls: 'uix-toggle', attrs: `data-uix="toggle" aria-pressed="${pressed}" data-report="${esc(label)}" style="width:100%;height:100%"` })}</div>`;

/** Vertical UixTabs used as a nav column (VerticalTabs -> UixNavList). gapBefore: tab indices with a 20 px gap above. */
function navTabs(r, names, active, { gapBefore = [] } = {}) {
  const list = names.map((n, i) => `<button type="button" class="uix-tab uix-tab--vertical${gapBefore.includes(i) ? ' mk-b6-gapabove' : ''}" role="tab" aria-selected="${i === active}">${esc(n)}</button>`).join('');
  return `<div class="uix-tabs uix-tabs--vertical mk-b6-nav" data-uix="tabs" style="${px(r)}"><div class="uix-tabs__list" role="tablist">${list}</div></div>`;
}

/** UixChoiceGrid colour list (ColorListPicker) at r: colors = [[name, css], ...]. Cell 20, gap 4, ring padding 4. */
const SW = { cell: 20, gap: 4, pad: 4 };
function swatchesHeight(n, w) {
  const cols = Math.floor((w - 2 * SW.pad + SW.gap) / (SW.cell + SW.gap));
  const rows = Math.ceil(n / cols);
  return 2 * SW.pad + rows * SW.cell + (rows - 1) * SW.gap;
}
function swatches(r, label, colors, selected) {
  const cells = colors.map(([name, c], i) => `<button type="button" class="uix-choicegrid__cell uix-choicegrid__cell--swatch" role="radio" aria-checked="${i === selected}" tabindex="${i === selected ? 0 : -1}" aria-label="${esc(name)}" title="${esc(name)}" style="--_c:${c}"></button>`).join('');
  return `<div class="mk-abs mk-b6-swatches" style="${px({ ...r, h: swatchesHeight(colors.length, r.w) })}" data-label="${esc(label)}"><div class="uix-choicegrid" role="radiogroup" aria-label="${esc(label)}" style="--_cell:${SW.cell}px;--_gap:${SW.gap}px;padding:${SW.pad}px">${cells}</div></div>`;
}

/** Skin part picker: UixSelect between previous / next arrow buttons (cycles the variants). r.h = control height. */
function partPicker(r, label, options, value) {
  const CH = K.controlHeight();
  const step = (dir) => btn('', { variant: 'secondary', iconName: dir < 0 ? 'chevron-left' : 'chevron-right', attrs: `data-b6-step="${dir}" aria-label="${dir < 0 ? 'Previous' : 'Next'} ${esc(label)}" style="width:${CH}px;height:${CH}px;min-width:0;padding:0"` });
  return `<div class="mk-b6-picker" style="${px({ ...r, h: CH })}" data-label="${esc(label)}" data-options="${esc(options.join('|'))}" data-value="${esc(value)}">${step(-1)}<div class="mk-b6-picker__select">${selectHtml({ label: esc(label), options, value: slug(value) })}</div>${step(1)}</div>`;
}

/** UixNumberInput filling r. */
const numberInput = (r, value, label) => `<div class="mk-place mk-b6-fill" style="${px(r)}">${numberHtml({ label: esc(label), value, min: 0 })}</div>`;

/**
 * GAP chatinput (UixChatInput): themed single-line input with the target group, caret, tab-complete ghost text and
 * key hints (history / complete). Shown focused.
 */
function chatInput(r, { group, typed, ghost = '' }) {
  return `<div class="mk-abs mk-b6-chatin" style="${px(r)}" role="textbox" aria-label="Chat input">
    <span class="mk-b6-chatin__group" title="Sends to this group (tab)">${esc(group)}</span>
    <span class="mk-b6-chatin__text">${esc(typed)}<i class="mk-b6-chatin__caret"></i><span class="mk-b6-chatin__ghost">${esc(ghost)}</span></span>
    <span class="mk-b6-chatin__hint">${K.kbd('Tab')}<span>complete</span>${K.kbd('↑')}${K.kbd('↓')}<span>history</span></span></div>`;
}

/** GAP flatlist (handbook GuiElementFlatList): 40 px rows, 5 px spacing; item glyph (25) + page title. */
const FLAT = { cell: 40, spacing: 5 };
function flatList(x, y, w, rows, { hover = -1 } = {}) {
  return rows.map(([name, ic, kind], i) => `<div class="mk-b6-flat${i === hover ? ' is-hover' : ''}" style="left:${x}px;top:${y + FLAT.spacing + i * (FLAT.cell + FLAT.spacing)}px;width:${w}px;height:${FLAT.cell}px">
    <span class="mk-b6-flat__icon">${icon(ic, { size: 22, stroke: 1.6 })}</span><span class="mk-b6-flat__name">${esc(name)}</span>${kind ? `<span class="mk-b6-flat__kind">${esc(kind)}</span>` : ''}</div>`).join('');
}

/** Trade slot (ItemSlotTrade): item slot + price tag; tooltip "Price: n gears / Supply|Demand: n" (tradeitem-*). */
function tradeSlot(at, entry, { demand = false } = {}) {
  if (!entry) return K.slot(at, null);
  const [item, qty, price, stock] = entry;
  const name = typeof item === 'string' ? (K.ITEMS[item]?.name ?? item) : item.name;
  const tip = `${name}${qty > 1 ? ` x${qty}` : ''} - Price: ${price} gears, ${demand ? 'Demand' : 'Supply'}: ${stock}`;
  return K.slot(at, [item, qty], { title: false })
    .replace('<div class="uix-slot', `<div title="${esc(tip)}" class="uix-slot`)
    .replace(/<\/div>$/, `<span class="mk-b6-price">${gear(price)}</span></div>`);
}
function tradeGrid(x, y, cols, rows, entries, opts) {
  const pad = P.insetPadding;
  const g = K.gridSize(cols, rows);
  const slots = Array.from({ length: cols * rows }, (_, i) => tradeSlot({ x: x + pad + (i % cols) * K.PITCH, y: y + pad + Math.floor(i / cols) * K.PITCH }, entries[i] ?? null, opts)).join('');
  return { html: K.inset(rect(x, y, g.w + 2 * pad, g.h + 2 * pad)) + slots, w: g.w + 2 * pad, h: g.h + 2 * pad };
}

/** Tab panel body: children in panel coordinates, PANE_TOP below the strip (absolute children skip the panel padding). */
const PANE_TOP = 10;
const pane = (w, h, html) => `<div class="mk-b6-pane" style="left:0;top:${PANE_TOP}px;width:${w}px;height:${h}px">${html}</div>`;

/** Vertical hairline (border 70 %). */
const vdivider = (x, y, h) => `<i class="mk-b6-vdiv" style="left:${x}px;top:${y}px;height:${h}px"></i>`;

/** Updates a converted window's title (title bars are laid out by the kit). */
function setTitle(card, title) {
  const bar = card.querySelector('.mk-window > .uix-iface-titlebar[data-title]');
  if (!bar) return;
  bar.dataset.title = title;
  K.layoutTitleBars(card);
}

/** Live tab -> title switching (vanilla recomposes with a per-tab title). */
function tabTitles(card, titles) {
  card.querySelectorAll('.mk-window > .uix-tabs [role=tab]').forEach((t, i) => t.addEventListener('click', () => setTitle(card, titles[i])));
}

/** Arrow buttons cycle the part picker; swatches select. */
function mountPickers(card, report) {
  card.addEventListener('click', (e) => {
    const step = e.target.closest('[data-b6-step]');
    if (step) {
      const pick = step.closest('.mk-b6-picker');
      const opts = pick.dataset.options.split('|');
      const next = opts[(opts.indexOf(pick.dataset.value) + Number(step.dataset.b6Step) + opts.length) % opts.length];
      pick.dataset.value = next;
      const holder = pick.querySelector('.mk-b6-picker__select');
      holder.innerHTML = selectHtml({ label: esc(pick.dataset.label), options: opts, value: slug(next) });
      initWidgets(holder);
      report(`${pick.dataset.label}: ${next}`);
      return;
    }
    const cell = e.target.closest('.mk-b6-swatches .uix-choicegrid__cell');
    if (cell) {
      cell.parentElement.querySelectorAll('.uix-choicegrid__cell').forEach((c) => {
        c.setAttribute('aria-checked', String(c === cell));
        c.tabIndex = c === cell ? 0 : -1;
      });
      report(`${cell.closest('.mk-b6-swatches').dataset.label}: ${cell.title}`);
    }
  });
}

// ---------- HudDialogChat ----------

const CHAT_LOG = [
  ['sys', 'Lisbeth joined. Say hi :)'],
  ['msg', 'Thorvald', 'welcome back! the bridge over to the copper mine is finally done'],
  ['msg', 'Lisbeth', 'nice. anyone got spare flax fibers? I need 12 for a sail'],
  ['msg', 'Thorvald', 'chest left of the loom, take what you need'],
  ['warn', 'A light temporal storm is approaching'],
  ['msg', 'Mareike', 'everyone get inside, I am closing the gate'],
  ['msg', 'Lisbeth', 'on my way, marked the ore vein: <a href="#">Copper deposit</a>'],
  ['sys', 'The next temporal storm is in 0.12 days'],
];

function chat() {
  const TH = K.tabsHeight();
  // ComposeChatGuis: horPadding 6 + ChatWindowWidth 700 + scrollbar 10 + 6; tabs, verPadding 3, ChatWindowHeight 200.
  const W = 6 + 700 + 10 + 6;
  const histTop = TH + 3;
  const histH = 200;
  const inH = 30;
  const H = histTop + histH + 4 + inH + 6;
  const box = rect(K.SCREEN_PADDING, S.h - H - 100, W, H); // LeftBottom (DialogToScreenPadding, -bottomOffset 100)
  const tabs = K.tabs(rect(6, 0, W - 12, TH), ['General', 'Damage log', 'Info log', 'Homestead'], { active: 0 })
    .replace('>Damage log</button>', '>Damage log<span class="uix-tab__count" title="Unread (alarm tab)">3</span></button>');
  const lines = CHAT_LOG.map(([kind, a, b]) => (kind === 'msg' ? `<p><b>${esc(a)}:</b> ${b}</p>` : `<p class="is-${kind}">${esc(a)}</p>`)).join('');
  const log = `<div class="mk-abs mk-b6-chatlog" style="${px(rect(6, histTop, 700, histH))}">${lines}</div>`;
  const bar = K.scrollbar(rect(W - 6 - 10, histTop + 1, 10, histH - 2), 0.35, 1, { compact: true });
  const input = chatInput(rect(6, H - 6 - inH, W - 12, inH), { group: 'General', typed: '/wayp', ghost: 'oint' });
  const body = K.overlay(box, tabs + log + bar + input, { cls: 'mk-b6-chat' });
  return K.hud({ body, view: rect(0, box.y - 20, 760, H + 120), caption: 'bottom left, focused (typing a command)' });
}

// ---------- GuiDialogSurvivalHandbook (overview / detail) ----------

/** Scrollbar lane right of an inset (gap 4, width 14), as K.slotPanel. */
const I_SB = { gap: 4, w: 14 };

const HB = {
  navW: 180, gap: 12,
  listW: 500, listH: 500, // GuiDialogHandbook.listHeight; flat list 500 wide
  tabs: ['Tutorials', 'Everything', 'Guides', 'Blocks and Items'],
};

/** Shared frame: nav column (category tabs + Pause game toggle) left, main area right, button row at the bottom. */
function handbookFrame() {
  const CH = K.controlHeight();
  const mainW = HB.listW + 2 * P.insetPadding + I_SB.gap + I_SB.w;
  const mainH = CH + 8 + HB.listH + 2 * P.insetPadding;
  const s = K.shellSize(HB.navW + HB.gap + mainW, mainH + 10 + CH);
  const c = K.content(s.w, s.h);
  const mx = c.x + HB.navW + HB.gap;
  const by = c.y + mainH + 10;
  const nav = navTabs(rect(c.x, c.y, HB.navW, 4 * CH + 3 * 2 + 20), HB.tabs, 1, { gapBefore: [1] })
    + toggleButton(rect(c.x, by, HB.navW, CH), 'Pause game', true);
  return { s, c, mx, by, mainW, mainH, CH, nav };
}
const HB_RESULTS = [
  ['Copper ingot', 'coin'], ['Native copper nugget', 'gem'], ['Native copper ore (Granite)', 'layers'],
  ['Copper pickaxe', 'pickaxe'], ['Copper axe', 'axe'], ['Copper shovel', 'shovel'], ['Copper hammer', 'hammer'],
  ['Copper saw', 'sword'], ['Copper chain helmet', 'shield'], ['Copper chain body armour', 'shield'],
  ['Crafting Mechanic: Smelting', 'bookmark', 'Guide'],
];

function handbookOverview() {
  const f = handbookFrame();
  const { c, mx, by, CH } = f;
  const search = K.input(rect(mx, c.y, 300, CH), 'copper', { placeholder: 'Search...', label: 'Search' });
  const count = K.text(rect(mx + 312, c.y + (CH - K.lineHeight('sm')) / 2, 200), '38 results', { muted: true });
  const ly = c.y + CH + 8;
  const ib = rect(mx, ly, HB.listW + 2 * P.insetPadding, HB.listH + 2 * P.insetPadding);
  const list = K.inset(ib) + flatList(ib.x + P.insetPadding, ib.y + P.insetPadding, HB.listW, HB_RESULTS, { hover: 3 })
    + K.scrollbar(rect(ib.x + ib.w + I_SB.gap, ly, I_SB.w, ib.h), 0.29, 0);
  const buttons = K.button(rect(mx, by, 110, CH), 'Back', { report: 'Handbook: back' })
    + K.button(rect(mx + f.mainW - 150, by, 150, CH), 'Close Handbook', { report: 'Handbook: close' });
  return K.win({ w: f.s.w, h: f.s.h, title: 'Survival Handbook', body: f.nav + search + count + list + buttons });
}

function handbookDetail() {
  const f = handbookFrame();
  const { c, mx, by, CH } = f;
  const ib = rect(mx, c.y, HB.listW + 2 * P.insetPadding, f.mainH);
  const g = K.gridSize(3, 3);
  const recipeSlots = K.slotGrid(0, 0, 3, [null, [{ name: 'Flint knife blade', icon: 'sword' }, 1], null, null, ['stick', 1], null], { count: 9 })
    + `<span class="mk-b6-recipe__arrow" style="left:${g.w + 8}px;top:${g.h / 2 - 12}px">${icon('chevron-right', { size: 24 })}</span>`
    + K.slot({ x: g.w + 40, y: (g.h - K.SLOT) / 2 }, ['knife', 1], { cls: 'is-highlighted' });
  const page = `<div class="mk-b6-pagehead"><div class="mk-b6-well">${icon('sword', { size: 56, stroke: 1.3 })}</div>
      <div><h5>Flint knife</h5><p>Durability: 70 / 70<br>Attack power: 1.5 damage<br>Attack tier: 1</p><p class="mk-muted">Useful for cutting tall grass</p></div></div>
    <h6>Created by</h6><p class="mk-b6-sub">Crafting</p>
    <div class="mk-b6-recipe" style="width:${g.w + 40 + K.SLOT}px;height:${g.h}px">${recipeSlots}</div>
    <p class="mk-b6-sub">${K.itemChip({ name: 'Flint knife blade', icon: 'sword' })} is made by <a href="#">knapping</a>: with flint in your active hand, look at the ground and hold ${K.kbd('Shift')} + ${K.mouse('right')} to place a knapping surface.</p>
    <h6>Storable in</h6><p class="mk-b6-sub">• <a href="#">Ground</a> &nbsp; • Display containers &nbsp; • Tool rack</p>
    <h6>Ingredient for</h6><p class="mk-b6-sub">${K.itemChip({ name: 'Bandage', icon: 'heart' })} ${K.itemChip({ name: 'Bamboo shoots', icon: 'leaf' })} ${K.itemChip({ name: 'Improvised wood armor', icon: 'shield' })} <span class="mk-muted">(as a tool)</span></p>`;
  const body = K.inset(ib, `<div class="mk-rich mk-b6-page" style="${px(rect(12, 10, HB.listW - 16, ib.h - 20))}">${page}</div>`)
    + K.scrollbar(rect(ib.x + ib.w + I_SB.gap, c.y, I_SB.w, ib.h), 0.82, 0);
  const buttons = K.button(rect(mx, by, 110, CH), 'Back', { report: 'Handbook: back' })
    + K.button(rect(mx + (f.mainW - 130) / 2, by, 130, CH), 'Overview', { report: 'Handbook: overview' })
    + K.button(rect(mx + f.mainW - 110, by, 110, CH), 'Close', { report: 'Handbook: close' });
  return K.win({ w: f.s.w, h: f.s.h, title: 'Survival Handbook', body: f.nav + body + buttons });
}

// ---------- GuiDialogTrader ----------

const TRADER = 'Rhona';
const TRADER_TITLES = [`Local goods - ${TRADER} the commodities merchant`, 'Active Auctions', 'Your purchased, selling and expired auctions'];
const it = (name, ic) => ({ name, icon: ic });
const SALT = it('Salt', 'droplet');
const RESIN = it('Resin', 'droplet');
const BEESWAX = it('Beeswax', 'sun');
const TIN = it('Tin ingot', 'coin');
const FLAX = it('Flax fibers', 'leaf');
const LINEN = it('Linen', 'layers');
const LIME = it('Lime', 'gem');
const CLAY = it('Blue clay', 'layers');
const BORAX = it('Borax', 'gem');
const HIDE = it('Raw hide (medium)', 'shield');

// [item, qty, price, stock]
const T_SELLS = [[SALT, 16, 2, 6], [RESIN, 8, 3, 4], [BEESWAX, 6, 2, 3], ['charcoal', 32, 4, 5], ['ingot', 4, 6, 3], [TIN, 2, 9, 2],
  [FLAX, 24, 2, 8], [LINEN, 6, 3, 4], [LIME, 12, 3, 5], [CLAY, 30, 2, 6], [BORAX, 6, 5, 2]];
const T_BUYS = [['firewood', 64, 2, 10], ['bone', 16, 1, 12], ['flint', 16, 1, 8], [HIDE, 4, 3, 6], ['grain', 32, 2, 10],
  [BEESWAX, 8, 3, 4], ['cobble', 64, 1, 20], ['nugget', 16, 4, 6]];
const T_SELECTION = [[SALT, 16, 2, 6], ['ingot', 4, 6, 3]];
const T_OFFER = [['firewood', 64, 2, 10], ['bone', 16, 1, 12]];

function localGoods(CW, PH) {
  const CH = K.controlHeight();
  const LH = K.lineHeight('sm');
  const half = (CW - 20) / 2;
  const g4 = K.gridSize(4, 4).w + 2 * P.insetPadding;
  const bx = [Math.round((half - g4) / 2), Math.round(half + 20 + (half - g4) / 2)];
  const out = [K.text(rect(0, 0, CW), 'Delivery of new goods in 3 days', { muted: true, size: 'xs' }), vdivider(Math.round(half + 10), 28, 360)];
  const cols = [
    ['You can Buy', T_SELLS, 'Your Selection', T_SELECTION, false, `Total Cost: ${gear(8)}`, `You have ${gear(46)}`],
    ['You can Sell', T_BUYS, 'Your Offer', T_OFFER, true, `Total Gain: ${gear(3)}`, `${TRADER} has ${gear(1204)}`],
  ];
  cols.forEach(([top, goods, sel, picked, demand, total, money], i) => {
    const x = bx[i];
    const grid = tradeGrid(x, 52, 4, 4, goods, { demand });
    const row = tradeGrid(x, 295, 4, 1, picked, { demand });
    out.push(K.text(rect(x, 28, g4), top, { medium: true }), grid.html,
      K.text(rect(x, 271, g4), sel, { medium: true }), row.html,
      K.text(rect(x, 364, g4), total), K.text(rect(x, 364 + LH + 4, g4), money, { muted: true }));
  });
  out.push(K.button(rect(0, PH - CH, 120, CH), 'Goodbye!', { report: 'Trader: goodbye' }),
    K.button(rect(CW - 120, PH - CH, 120, CH), 'Buy / Sell', { variant: 'primary', report: 'Trader: buy / sell' }));
  return out.join('');
}

// [item, qty, price, expire html, seller]
const AUCTIONS = [
  [it('Iron ingot', 'coin'), 8, 24, '2.4 days left', 'Thorvald'],
  ['gear', 1, 60, '11 hrs left', 'Lisbeth'],
  [it('Bear hide (huge)', 'shield'), 1, 18, '4.1 days left', 'Mareike'],
  ['chainmail', 1, 45, '6.8 days left', 'Thorvald'],
  [it('Honeycomb', 'droplet'), 12, 9, '1.2 days left', 'Oskar'],
  ['bread', 16, 6, '38 min left', 'Mareike'],
  [it('Copper lantern', 'flame'), 2, 11, '5.5 days left', 'Ewan'],
  [it('Tin bronze ingot', 'coin'), 4, 20, '3 days left', 'Lisbeth'],
];
const OWN_AUCTIONS = [
  ['pickaxe', 1, 14, 'Sold to Thorvald, delivered to <a href="#">trader</a>.', 'Ewan'],
  ['charcoal', 64, 12, 'Sold to Mareike, en route to <a href="#">trader</a>. 9 hrs left', 'Ewan'],
  ['flint', 32, 3, 'Expired, returned to owner.', 'Ewan'],
  [it('Copper lantern', 'flame'), 2, 11, '5.5 days left', 'Ewan'],
];

function auctionCells(x, y, w, rows, selected) {
  return rows.map(([item, qty, price, expire, seller], i) => {
    const t = typeof item === 'string' ? K.ITEMS[item] : item;
    return `<div class="mk-b6-cell${i === selected ? ' is-selected' : ''}" style="left:${x}px;top:${y + i * 40}px;width:${w}px;height:36px">
      <span class="mk-b6-cell__icon">${icon(t.icon, { size: 20 })}${qty > 1 ? `<b>${qty}</b>` : ''}</span>
      <span class="mk-b6-cell__name">${esc(t.name)}</span><span>${gear(price)}</span>
      <span class="mk-b6-cell__expire">${expire}</span><span class="mk-b6-cell__seller">${esc(seller)}</span></div>`;
  }).join('');
}

function auctions(CW, PH, own) {
  const CH = K.controlHeight();
  const LH = K.lineHeight('sm');
  const F = K.fonts();
  const minW = Math.ceil(K.measure('Min Price:', F.sm));
  const maxW = Math.ceil(K.measure('Max Price:', F.sm));
  const numW = 120;
  // right to left: reset button, gear, max number, label, gear, min number, label; the search field takes the rest
  let x = CW - CH;
  const reset = `<div class="mk-place" style="${px(rect(x, 0, CH, CH))}">${btn('', { variant: 'secondary', iconName: 'x', attrs: `data-report="Auction search: reset" data-tooltip="Reset the search" aria-label="Reset the search" style="width:100%;height:100%;min-width:0;padding:0"` })}</div>`;
  const ty = (CH - LH) / 2;
  const parts = [];
  const coin = (cx) => `<span class="mk-abs mk-b6-coin" style="left:${cx}px;top:${(CH - 16) / 2}px">${icon('settings', { size: 16, stroke: 2 })}</span>`;
  x -= 12 + 16; parts.push(coin(x));
  x -= 4 + numW; parts.push(numberInput(rect(x, 0, numW, CH), 0, 'Max price'));
  x -= 6 + maxW; parts.push(K.text(rect(x, ty, maxW), 'Max Price:', { nowrap: true }));
  x -= 14 + 16; parts.push(coin(x));
  x -= 4 + numW; parts.push(numberInput(rect(x, 0, numW, CH), 0, 'Min price'));
  x -= 6 + minW; parts.push(K.text(rect(x, ty, minW), 'Min Price:', { nowrap: true }));
  const search = K.input(rect(0, 0, x - 12, CH), '', { placeholder: 'Search for item or player', label: 'Search' });
  const listW = CW - I_SB.gap - I_SB.w;
  const ly = CH + 8;
  const lh = PH - CH - 10 - ly;
  const rows = own ? OWN_AUCTIONS : AUCTIONS;
  const list = K.inset(rect(0, ly, listW, lh)) + auctionCells(P.insetPadding, ly + P.insetPadding, listW - 2 * P.insetPadding, rows, own ? 0 : 1)
    + K.scrollbar(rect(listW + I_SB.gap, ly, I_SB.w, lh), own ? 1 : 0.85, 0);
  const by = PH - CH;
  const buttons = K.button(rect(0, by, 120, CH), 'Goodbye!', { report: 'Trader: goodbye' })
    + (own
      ? K.button(rect(CW - 300, by, 150, CH), 'Collect Funds', { report: 'Auction: collect funds' })
        + K.button(rect(CW - 140, by, 140, CH), 'Place Auction', { variant: 'primary', report: 'Auction: place (opens Create Auction)' })
      : K.button(rect(CW - 120, by, 120, CH), 'Buy', { variant: 'primary', report: 'Auction: buy (opens Purchase this item?)' }));
  return search + parts.join('') + reset + list + buttons;
}

function trader() {
  const TH = K.tabsHeight();
  const CW = 760 + I_SB.gap + I_SB.w; // auction cell list 770 wide in vanilla
  const PH = 452;
  const w = CW + 2 * P.padding;
  const h = P.contentTop + TH + PANE_TOP + PH + P.padding;
  const c = K.content(w, h);
  const panels = [localGoods(CW, PH), auctions(CW, PH, false), auctions(CW, PH, true)].map((p) => pane(CW, PH, p));
  const body = K.tabs(rect(c.x, c.y, c.w, TH), ['Local goods', 'Auction house', 'Your Auctions'], { panels, panelHeight: PH + PANE_TOP });
  return K.win({ w, h, title: TRADER_TITLES[0], body });
}

// ---------- GuiDialogConfirmPurchase + GuiDialogCreateAuction ----------

function confirmPurchase() {
  const CH = K.controlHeight();
  const LH = K.lineHeight('sm');
  const CW = 300;
  const by = 196;
  const s = K.shellSize(CW, by + CH);
  const c = K.content(s.w, s.h);
  const o = (x, y, w, hh) => rect(c.x + x, c.y + y, w, hh);
  const head = `<div class="mk-abs mk-b6-stack" style="${px(o(0, 0, CW, 92))}"><div class="mk-b6-well mk-b6-well--sm">${icon('settings', { size: 34, stroke: 1.4 })}</div>
    <div><p class="mk-b6-stack__name">Temporal gear</p><p class="mk-b6-stack__desc">Can be shattered to create a 'returning point'. Can be used with a knife to restore temporal stability, with some pain involved.</p></div></div>`;
  const body = head
    + K.switchRow(o(0, 104, CW, 24), 'Deliver to current trader', true)
    + K.text(o(0, 138, CW), `Delivery: ${gear(5)}`)
    + K.text(o(0, 138 + LH + 4, CW), `Total Cost: ${gear(65)}`, { medium: true })
    + K.button(o(0, by, 110, CH), 'Cancel', { report: 'Purchase: cancel' })
    + K.button(o(CW - 110, by, 110, CH), 'Purchase', { variant: 'primary', report: 'Purchase: confirm' });
  return K.win({ w: s.w, h: s.h, title: 'Purchase this item?', body });
}

function createAuction() {
  const CH = K.controlHeight();
  const LH = K.lineHeight('sm');
  const CW = 300;
  const by = 270;
  const s = K.shellSize(CW, by + CH);
  const c = K.content(s.w, s.h);
  const o = (x, y, w, hh) => rect(c.x + x, c.y + y, w, hh);
  const body = K.slot(o(0, 0), ['pickaxe', 1, 0.92])
    + K.text(o(60, (K.SLOT - LH) / 2, CW - 60), 'Copper pickaxe', { medium: true })
    + K.text(o(0, 60, CW), 'Price in rusty gears')
    + numberInput(o(0, 60 + LH + 4, 150, CH), 28, 'Price in rusty gears')
    + K.text(o(0, 136, CW), 'Duration')
    + K.dropdown(o(0, 136 + LH + 4, 200, CH), 'Duration', ['1 week', '2 weeks', '3 weeks', '4 weeks', '5 weeks'], '2-weeks')
    + K.text(o(0, 212, CW), `Deposit: ${gear(2)}`)
    + K.text(o(0, 212 + LH + 4, CW), `Trader cut on sale (10%): ${gear(3)}`, { muted: true })
    + K.button(o(0, by, 110, CH), 'Cancel', { report: 'Create auction: cancel' })
    + K.button(o(CW - 140, by, 140, CH), 'Create Auction', { variant: 'primary', report: 'Create auction: confirm' });
  return K.win({ w: s.w, h: s.h, title: 'Create Auction', body });
}

// ---------- GuiDialogueDialog ----------

const ANSWERS = ["What's your name?", 'What do you do?', 'Can you repair my gear?', 'What is this place?', 'What have you got to trade?', "I'm looking for work. Do you need anything?"];

function dialogue() {
  const CH = K.controlHeight();
  const PW = 160;
  const TW = 600; // vanilla rich text 600 x 470
  const TH = 268;
  const aH = CH - 4;
  const ansY = TH + 10;
  const by = ansY + ANSWERS.length * (aH + 4) + 6;
  const s = K.shellSize(PW + 12 + TW + I_SB.gap + I_SB.w, by + CH);
  const c = K.content(s.w, s.h);
  const tx = c.x + PW + 12;
  const said = (t) => `<p class="is-said">${esc(t)}</p>`;
  const npc = (t) => `<p>${esc(t)}</p>`;
  const transcript = npc('What can I do for you?') + said("1. What's your name?") + npc('Agnieszka.') + said('2. What do you do?')
    + npc("Mostly what I do is be busy. I'm a blacksmith, the only one around for a fair distance. The orders I have are piling even higher as we talk. If you want something I've already made, have a look. Otherwise, I hope you don't mind the sparks and hammering while we chat.");
  // one flex column: every answer row is aH high (more when a long answer wraps), 4 apart; the key cap and the text
  // share a centred 22 px line, the text wraps with a hanging indent under its own left edge (not under the cap)
  const answers = `<div class="mk-abs mk-b6-answers" style="${px(rect(tx, c.y + ansY, TW + I_SB.gap + I_SB.w, ANSWERS.length * (aH + 4) - 4))}">${ANSWERS.map((a, i) => btn(`${K.kbd(String(i + 1))}<span class="mk-b6-answer__text">${esc(a)}</span>`, { variant: 'ghost', size: 'sm', cls: 'mk-b6-answer', attrs: `data-report="Answer ${i + 1}: ${esc(a)}" style="min-height:${aH}px"` })).join('')}</div>`;
  const body = K.entityPreview(rect(c.x, c.y, PW, 200), 'NPC')
    + K.text(rect(c.x, c.y + 208, PW), 'Agnieszka', { heading: true, size: 'base' })
    + K.text(rect(c.x, c.y + 208 + K.lineHeight('base') + 2, PW), 'Blacksmith, Nadiya', { muted: true, size: 'xs' })
    + K.inset(rect(tx, c.y, TW, TH), `<div class="mk-rich mk-b6-dlg" style="${px(rect(10, 8, TW - 20, TH - 16))}">${transcript}</div>`)
    + K.scrollbar(rect(tx + TW + I_SB.gap, c.y, I_SB.w, TH), 0.6, 1)
    + answers
    + K.button(rect(c.x, c.y + by, PW, CH), 'Goodbye!', { report: 'Dialogue: goodbye' });
  return K.win({ w: s.w, h: s.h, title: 'Agnieszka', body });
}

// ---------- GuiDialogCreateCharacter / GuiDialogHairStyling ----------

const COL_W = 220;
const PREVIEW_W = 265; // insetSlotBounds width (skin tab)
const COL_GAP = 16;

const SKIN = [['Glacial blue', '#a9c6d8'], ['Turquoise', '#6fb3b0'], ['Sky blue', '#8fb6db'], ['Coral teal', '#5f9e98'], ['Pale violet', '#b9a7cf'],
  ['Taro', '#a493b5'], ['Wisteria', '#9d8cc2'], ['Twilight', '#6e6a92'], ['Lily white', '#e8e3dc'], ['Alabaster', '#e6dccb'], ['Amber', '#c79a62'],
  ['Bronze', '#9a6c43'], ['Snow', '#f1f1f1'], ['Cloud', '#c9ccd1'], ['Gravel', '#8b8c8f'], ['Charcoal', '#4a4a4f'], ['Pale sage', '#b7c4a7'],
  ['Celadon', '#9dbf9f'], ['Olivine', '#8a9a5b'], ['Pine needle', '#4e6b4a']];
const EYES = [['Acid green', '#a8d32a'], ['Aquamarine', '#6fe0c8'], ['Azure', '#2f7fe0'], ['Bitter lemon', '#d8e030'], ['Cadmium orange', '#e8862a'],
  ['Citron', '#c8c23a'], ['Dark green', '#2a5a2a'], ['Forest green', '#2f7a3a'], ['Goldenrod', '#d8a530'], ['Jade', '#3aa877'], ['Lavender', '#b6a0e0'],
  ['Malachite', '#1f9e6a'], ['Mantis', '#6fbf5a'], ['Midnight', '#2a2f5a'], ['Phthalo blue', '#1a2f8a'], ['Purple', '#7a3aa8'], ['Sand', '#c8b088'],
  ['Sapphire', '#2a4fa8'], ['Amethyst', '#9a5ac8'], ['Black opal', '#2a2a3a'], ['Citrine', '#e0b030'], ['Opal', '#c8d8e0'], ['Rose quartz', '#e0a8b8'],
  ['Smoky quartz', '#7a6a5a']];
const HAIR = [['Light gray', '#c8c8c8'], ['Silver chalice', '#aaa9ad'], ['Slate gray', '#708090'], ['Eerie black', '#1b1b1b'], ['Moss green', '#8a9a5b'],
  ['Sea green', '#2e8b57'], ['Wintergreen dream', '#56887d'], ['Steel blue', '#4682b4'], ['Queen blue', '#436b95'], ['Indigo dye', '#00416a'],
  ['Heliotrope gray', '#aa98a9'], ['Palatinate purple', '#682860'], ['Dark purple', '#301934'], ['Wheat', '#f5deb3'], ['Ecru', '#c2b280'],
  ['Sand dune', '#967117'], ['Harvest gold', '#da9100'], ['Cordovan', '#893f45'], ['Rosewood', '#65000b'], ['Russet', '#80461b'], ['Liver', '#674c47'],
  ['Black olive', '#3b3c36'], ['Dark lava', '#483c32'], ['Dim lavender', '#8f84a8'], ['Gunmetal', '#2a3439'], ['Opal', '#a8c3bc'], ['Pine green', '#01796f'],
  ['Old burgundy', '#43302e']];
const PARTS = {
  underwear: ['Underwear', ['Two-piece', 'Leotard', 'Breeches'], 'Breeches'],
  voicetype: ['Voice Type', ['Alto flute', 'Harmonica', 'Oboe', 'Clarinet', 'Accordion', 'Trumpet', 'Sax', 'Tuba'], 'Oboe'],
  voicepitch: ['Voice pitch', ['Very low', 'Low', 'Medium', 'High'], 'Medium'],
  hairbase: ['Hair type', ['Bald', 'Combed', 'Layered', 'Long flowing', 'Medium length with bangs', 'Short', 'Short, parted', 'Tonsure'], 'Long flowing'],
  hairextra: ['Hair extra', ['None', 'Back bun', 'Braided up', 'Neat braid', 'Ponytail', 'Side braids', 'Top knot'], 'Neat braid'],
  facialexpression: ['Facial expression', ['Neutral', 'Kind', 'Determined', 'Thoughtful', 'Weary', 'Fierce'], 'Determined'],
  mustache: ['Mustache', ['None', 'Pencil', 'Sheriff', 'Horseshoe', 'Neat walrus', 'Whisk broom'], 'None'],
  beard: ['Beard', ['None', 'Stubble', 'Goatee', 'Chin curtain', 'Short box', 'Trimmed full'], 'None'],
};

/** Stacks labelled part rows (label + swatches or arrow picker) down a column; returns { html, y }. */
function partColumn(x, y0, w, items, { extra = {}, values = {} } = {}) {
  const CH = K.controlHeight();
  const LH = K.lineHeight('sm');
  let y = y0;
  const out = [];
  for (const item of items) {
    const [label, a, b] = item.swatch ? [item.label, item.colors, item.selected] : [PARTS[item][0], PARTS[item][1], values[item] ?? PARTS[item][2]];
    const ex = extra[item.swatch ? item.label : item] ?? '';
    out.push(K.text(rect(x, y, w), `${esc(label)}${ex}`, { medium: true }));
    y += LH + 2;
    if (item.swatch) {
      out.push(swatches(rect(x - SW.pad, y, w + SW.pad, 0), label, a, b));
      y += swatchesHeight(a.length, w + SW.pad) + 8;
    } else {
      out.push(partPicker(rect(x, y, w, CH), label, a, b));
      y += CH + 10;
    }
  }
  return { html: out.join(''), y };
}

const sw = (label, colors, selected) => ({ swatch: true, label, colors, selected });

function skinPanel(CW, PH) {
  const CH = K.controlHeight();
  const left = partColumn(0, 0, COL_W, [sw('Skin tone', SKIN, 2), sw('Eye color', EYES, 9), 'underwear', 'voicetype', 'voicepitch']);
  const right = partColumn(COL_W + COL_GAP + PREVIEW_W + COL_GAP, 0, COL_W, ['hairbase', 'hairextra', 'facialexpression', 'mustache', 'beard', sw('Hair Color', HAIR, 19)]);
  const px0 = COL_W + COL_GAP;
  const by = PH - CH;
  const ph = by - 12 - 32 - 8;
  return left.html + right.html
    + K.entityPreview(rect(px0, 0, PREVIEW_W, ph), 'Player model')
    + toggleButton(rect(px0 + (PREVIEW_W - 150) / 2, ph + 8, 150, 32), 'Show dressed', false)
    + K.button(rect(0, by, 120, CH), 'Randomize', { report: 'Create character: randomize' })
    + K.button(rect(128, by, 140, CH), 'Last selection', { report: 'Create character: last selection' })
    + K.button(rect(CW - 140, by, 140, CH), 'Confirm Skin', { variant: 'primary', report: 'Create character: confirm skin' });
}

const TRAITS = [
  ['pos', 'Focused', '+20% ranged damage, +30% ranged accuracy, +20% ranged distance'],
  ['pos', 'Resourceful', '+10% animal loot, +25% animal harvesting speed'],
  ['pos', 'Fleetfooted', '+10% walk speed'],
  ['pos', 'Bowyer', 'Exclusive craftable <a href="#">bows and arrows</a>'],
  ['neg', 'Farsighted', '-15% melee damage'],
  ['neg', 'Claustrophobic', '-15% ore drop rate, -10% mining speed'],
];

function classPanel(CW, PH) {
  const CH = K.controlHeight();
  const PV = 190; // class tab preview inset width
  const x = PV + COL_GAP;
  const nameW = 200;
  const desc = `<p class="mk-b6-quote">Loose the arrow, kill the beast. Take it home to your dying child. Eventually your child will die and you'll find yourself providing for someone else's dying child.</p>
    <p>Hunters are ranged specialists that excel in the wild forests, plains, and mountains. They struggle in the confined tunnels of the underground.</p>
    <p><strong>Traits</strong><br>${TRAITS.map(([k, n, a]) => `<span class="mk-b6-${k}">• ${n}</span> <span class="mk-b6-attr">(${a})</span>`).join('<br>')}</p>`;
  const arrow = (ax, dir) => `<div class="mk-place" style="${px(rect(ax, 0, CH, CH))}">${btn('', { variant: 'secondary', iconName: dir < 0 ? 'chevron-left' : 'chevron-right', attrs: `data-report="Class: ${dir < 0 ? 'previous' : 'next'}" aria-label="${dir < 0 ? 'Previous' : 'Next'} class" style="width:100%;height:100%;min-width:0;padding:0"` })}</div>`;
  return K.entityPreview(rect(0, 0, PV, PH - CH - 12), 'Dressed (class outfit)')
    + arrow(x, -1)
    + K.inset(rect(x + CH + 8, 0, nameW, CH), K.text(rect(0, (CH - K.lineHeight('lg')) / 2 - 1, nameW - 2), 'Hunter', { size: 'lg', center: true, medium: true }))
    + arrow(x + CH + 8 + nameW + 8, 1)
    + K.text(rect(x + CH + 8 + nameW + 8 + CH + 12, (CH - K.lineHeight('xs')) / 2, CW - (x + 2 * CH + nameW + 28)), '2 / 6', { muted: true, size: 'xs' })
    + K.richText(rect(x, CH + 16, CW - x, PH - CH - 12 - CH - 28), desc)
    + K.button(rect(CW - 140, PH - CH, 140, CH), 'Confirm Class', { variant: 'primary', report: 'Create character: confirm class' });
}

const CC_TITLES = ['Customize Skin', 'Select character class'];

function createCharacter() {
  const TH = K.tabsHeight();
  const CW = 2 * COL_W + 2 * COL_GAP + PREVIEW_W; // 737: vanilla 717 + padding
  const PH = 512;
  const w = CW + 2 * P.padding;
  const h = P.contentTop + TH + PANE_TOP + PH + P.padding;
  const c = K.content(w, h);
  const panels = [skinPanel(CW, PH), classPanel(CW, PH)].map((p) => pane(CW, PH, p));
  const body = K.tabs(rect(c.x, c.y, c.w, TH), ['Skin & Voice', 'Class'], { panels, panelHeight: PH + PANE_TOP });
  return K.win({ w, h, title: CC_TITLES[0], body });
}

const HAIR_COST = { hairbase: 4, hairextra: 2, mustache: 2, beard: 3 };

function hairStyling() {
  const CH = K.controlHeight();
  const LH = K.lineHeight('sm');
  const CW = COL_W + COL_GAP + PREVIEW_W;
  const by = 400;
  const s = K.shellSize(CW, by + CH);
  const c = K.content(s.w, s.h);
  const delta = (n) => ` <span class="mk-b6-delta" title="Changed: costs ${n} gears">+${n}${icon('settings', { size: 11, stroke: 2 })}</span>`;
  const col = partColumn(c.x, c.y, COL_W, ['hairbase', 'hairextra', 'mustache', 'beard'], {
    values: { hairbase: 'Short, parted', beard: 'Goatee' },
    extra: { hairbase: delta(HAIR_COST.hairbase), beard: delta(HAIR_COST.beard) },
  });
  const ph = by - 12 - 32 - 8;
  const px0 = c.x + COL_W + COL_GAP;
  const body = col.html
    + K.divider(c.x, col.y + 2, COL_W)
    + K.text(rect(c.x, col.y + 12, COL_W), `Cost: ${gear(HAIR_COST.hairbase + HAIR_COST.beard)}`, { medium: true })
    + K.text(rect(c.x, col.y + 12 + LH + 2, COL_W), 'Unchanged parts are free. Closing without confirming restores your old look.', { muted: true, size: 'xs' })
    + K.entityPreview(rect(px0, c.y, PREVIEW_W, ph), 'Player model')
    + toggleButton(rect(px0 + (PREVIEW_W - 150) / 2, c.y + ph + 8, 150, 32), 'Show dressed', false)
    + K.button(rect(c.x, c.y + by, 110, CH), 'Cancel', { report: 'Hair styling: cancel' })
    + K.button(rect(c.x + CW - 140, c.y + by, 140, CH), 'Confirm Skin', { variant: 'primary', report: 'Hair styling: confirm (pays)' });
  return K.win({ w: s.w, h: s.h, title: 'Customize Skin', body });
}

// ---------- batch styles ----------

export const css = `
.mk-b6-gear { display: inline-flex; align-items: center; gap: 2px; font-variant-numeric: tabular-nums; white-space: nowrap; }
.mk-b6-gear .uix-icon, .mk-b6-coin, .mk-b6-delta .uix-icon { color: var(--uix-color-warning); }
.mk-b6-coin { display: grid; }
.mk-b6-vdiv { position: absolute; width: 1px; background: color-mix(in srgb, var(--uix-color-border) 70%, transparent); }
.mk-b6-fill > * { flex: 1; min-width: 0; }
.mk-b6-pane > * { position: absolute; box-sizing: border-box; margin: 0; }

/* chat */
.mk-b6-chatlog { display: flex; flex-direction: column; justify-content: flex-end; overflow: hidden; font-family: var(--uix-font-body); font-size: var(--uix-text-sm); line-height: 1.45; color: var(--uix-color-text); }
.mk-b6-chatlog p { margin: 0; }
.mk-b6-chatlog b { font-weight: 600; }
.mk-b6-chatlog .is-sys { color: var(--uix-color-text-muted); }
.mk-b6-chatlog .is-warn { color: var(--uix-color-warning); }
.mk-b6-chatlog a { color: var(--uix-color-focus-ring); text-decoration: underline; text-underline-offset: 2px; }
.mk-b6-chat .uix-tab__count { background: color-mix(in srgb, var(--uix-color-danger) 80%, transparent); color: var(--uix-color-text); }
.mk-b6-chatin { display: flex; align-items: center; gap: 8px; padding: 0 8px 0 4px; border-radius: var(--uix-radius-md); border: 1px solid var(--uix-color-focus-ring); background: color-mix(in srgb, var(--uix-color-background) 72%, transparent); box-shadow: 0 0 0 2px color-mix(in srgb, var(--uix-color-focus-ring) 25%, transparent); font-family: var(--uix-font-body); font-size: var(--uix-text-sm); color: var(--uix-color-text); }
.mk-b6-chatin__group { padding: 1px 6px; border-radius: var(--uix-radius-sm); background: color-mix(in srgb, var(--uix-color-primary) 24%, transparent); font-size: var(--uix-text-xs); white-space: nowrap; }
.mk-b6-chatin__text { flex: 1; min-width: 0; overflow: hidden; white-space: nowrap; }
.mk-b6-chatin__caret { display: inline-block; width: 1px; height: 1.1em; margin: 0 1px; vertical-align: -3px; background: var(--uix-color-text); animation: mk-b6-blink 1s steps(1) infinite; }
.mk-b6-chatin__ghost { color: var(--uix-color-text-muted); }
.mk-b6-chatin__hint > span { margin: 0 6px 0 5px; line-height: 1; }
.mk-b6-chatin__hint > span:last-child { margin-right: 0; }
.mk-b6-chatin__hint { display: flex; align-items: center; gap: 3px; font-size: var(--uix-text-xs); color: var(--uix-color-text-muted); white-space: nowrap; }
@keyframes mk-b6-blink { 50% { opacity: 0; } }
@media (prefers-reduced-motion: reduce) { .mk-b6-chatin__caret { animation: none; } }

/* handbook */
.mk-b6-nav.uix-tabs--vertical { display: block; }
.mk-b6-nav .uix-tabs__list { padding-right: var(--uix-space-2); }
.mk-b6-nav .uix-tab.mk-b6-gapabove { margin-top: 20px; }
.mk-b6-flat { position: absolute; display: flex; align-items: center; gap: 10px; padding: 0 10px; box-sizing: border-box; border-radius: var(--uix-radius-sm); font-family: var(--uix-font-body); font-size: var(--uix-text-sm); color: var(--uix-color-text); }
.mk-b6-flat.is-hover { background: color-mix(in srgb, var(--uix-color-surface-raised) 75%, transparent); box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--uix-color-border) 60%, transparent); }
.mk-b6-flat__icon { display: grid; place-items: center; width: 30px; height: 30px; color: var(--uix-color-text-muted); }
.mk-b6-flat__kind { margin-left: auto; font-size: var(--uix-text-xs); color: var(--uix-color-text-muted); }
.mk-b6-page { position: absolute; overflow: hidden; font-size: var(--uix-text-sm); }
.mk-b6-page h5 { margin: 0 0 4px; font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); font-size: var(--uix-text-lg); }
.mk-b6-page h6 { margin: 14px 0 4px; font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); font-size: var(--uix-text-base); }
.mk-b6-page .mk-muted { color: var(--uix-color-text-muted); }
.mk-b6-sub { margin: 0 0 6px 10px !important; }
.mk-b6-pagehead { display: flex; gap: 14px; align-items: flex-start; }
.mk-b6-pagehead p { margin: 0 0 4px; }
.mk-b6-well { flex: none; display: grid; place-items: center; width: 92px; height: 92px; border-radius: var(--uix-radius-md); border: 1px solid color-mix(in srgb, var(--uix-color-border) 70%, transparent); background: color-mix(in srgb, var(--uix-color-surface-raised) 55%, transparent); color: var(--uix-color-text-muted); }
.mk-b6-well--sm { width: 60px; height: 60px; }
.mk-b6-recipe { position: relative; margin: 2px 0 8px 10px; }
.mk-b6-recipe > * { position: absolute; }
.mk-b6-recipe__arrow { color: var(--uix-color-text-muted); }

/* trader */
.mk-b6-price { position: absolute; left: 2px; top: 1px; display: inline-flex; padding: 0 3px; border-radius: var(--uix-radius-sm); background: color-mix(in srgb, var(--uix-color-background) 70%, transparent); font-size: 10px; line-height: 14px; color: var(--uix-color-text); pointer-events: none; }
.mk-b6-price .uix-icon { width: 10px; height: 10px; }
.mk-b6-cell { position: absolute; display: grid; grid-template-columns: 36px 220px 70px 1fr 110px; align-items: center; gap: 10px; padding: 0 10px 0 2px; box-sizing: border-box; border-radius: var(--uix-radius-sm); font-family: var(--uix-font-body); font-size: var(--uix-text-sm); color: var(--uix-color-text); }
.mk-b6-cell.is-selected { background: color-mix(in srgb, var(--uix-color-primary) 18%, transparent); box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--uix-color-primary) 50%, transparent); }
.mk-b6-cell__icon { position: relative; display: grid; place-items: center; width: 34px; height: 34px; border-radius: var(--uix-radius-sm); background: color-mix(in srgb, var(--uix-color-surface-raised) 60%, transparent); color: var(--uix-color-text-muted); }
.mk-b6-cell__icon b { position: absolute; right: 2px; bottom: 0; font-size: 10px; font-weight: 600; color: var(--uix-color-text); }
.mk-b6-cell__name, .mk-b6-cell__seller { overflow: hidden; white-space: nowrap; text-overflow: ellipsis; }
.mk-b6-cell__expire { font-size: var(--uix-text-xs); color: var(--uix-color-text-muted); }
.mk-b6-cell__seller { text-align: right; }
.mk-b6-cell a { color: var(--uix-color-focus-ring); text-decoration: underline; text-underline-offset: 2px; }
.mk-b6-stack { display: flex; gap: 10px; }
.mk-b6-stack p { margin: 0; }
.mk-b6-stack__name { font-family: var(--uix-font-heading); font-weight: var(--uix-weight-heading); font-size: var(--uix-text-base); color: var(--uix-color-text); }
.mk-b6-stack__desc { font-size: var(--uix-text-xs); line-height: 1.4; color: var(--uix-color-text-muted); }

/* dialogue */
.mk-b6-dlg { position: absolute; overflow: hidden; display: flex; flex-direction: column; justify-content: flex-end; font-size: var(--uix-text-sm); }
.mk-b6-dlg p { margin: 0 0 8px; }
.mk-b6-dlg .is-said { padding-left: 10px; border-left: 2px solid color-mix(in srgb, var(--uix-color-primary) 55%, transparent); color: var(--uix-color-text-muted); }
.mk-b6-answers { display: flex; flex-direction: column; gap: 4px; }
.uix-btn.mk-b6-answer { flex: none; width: 100%; height: auto; padding-block: 4px; justify-content: flex-start; text-align: left; white-space: normal; font-weight: var(--uix-weight-body); }
.mk-b6-answer > span { flex: 1; min-width: 0; display: flex; align-items: flex-start; gap: 8px; }
.mk-b6-answer .mk-kbd { flex: none; min-width: 24px; }
.mk-b6-answer__text { flex: 1; min-width: 0; line-height: 22px; overflow-wrap: anywhere; }

/* character creation / hair styling */
.mk-b6-picker { display: flex; gap: 4px; }
.mk-b6-picker__select { flex: 1; min-width: 0; }
.mk-b6-picker__select > .uix-select { width: 100%; }
.mk-b6-swatches .uix-choicegrid { overflow: visible; }
.mk-b6-quote { font-style: italic; color: color-mix(in srgb, var(--uix-color-focus-ring) 65%, var(--uix-color-text)); }
.mk-b6-pos { color: var(--uix-color-success); }
.mk-b6-neg { color: var(--uix-color-danger); }
.mk-b6-attr { color: var(--uix-color-text-muted); }
.mk-b6-delta { display: inline-flex; align-items: center; gap: 1px; margin-left: 4px; padding: 0 5px; border-radius: var(--uix-radius-sm); background: color-mix(in srgb, var(--uix-color-warning) 18%, transparent); font-size: var(--uix-text-xs); font-variant-numeric: tabular-nums; vertical-align: 1px; }
`;

// ---------- specs ----------

export default [
  {
    id: 'b6-chat', title: 'Chat', vanilla: 'HudDialogChat', assembly: 'Lib', priority: 'P1', difficulty: 'L',
    controls: ['UixTabs', 'UixLabel'], gaps: ['chatinput', 'richtext', 'compactscrollbar', 'overlay'],
    note: 'Keeps the chatdialog / chat-group-* composers and the ChatWindowWidth / Height settings (700 x 200), LeftBottom (10, -100). One HUD panel holds the group tabs (alarm tabs get an unread count), the per-group rich text history and the new <b>UixChatInput</b>: target group chip, tab-complete ghost text, caret, key hints; focus ring while typing. Unfocused, the panel fades like vanilla (lastAlpha).',
    render: chat,
  },
  {
    id: 'b6-handbook-overview', title: 'Handbook - overview', vanilla: 'GuiDialogSurvivalHandbook (overview)', assembly: 'Surv', priority: 'P1', difficulty: 'L',
    controls: ['UixCard', 'UixTabs (vertical)', 'UixTextInput', 'UixPanel', 'UixScrollbar', 'UixButton'], gaps: ['flatlist', 'togglebutton'],
    note: 'Composer handbook-overview: search field (focused on open), the flat list (500 x listHeight 500, 40 px rows), Back / Close Handbook. The category tabs (verticalTabs, hung 200 px left of the dialog in vanilla) move inside as a nav column, Everything keeps its 20 px gap; the Pause game toggle (single player only) sits under them. Result count is new.',
    render: handbookOverview,
  },
  {
    id: 'b6-handbook-detail', title: 'Handbook - detail page', vanilla: 'GuiDialogSurvivalHandbook (detail)', assembly: 'Surv', priority: 'P1', difficulty: 'L',
    controls: ['UixCard', 'UixTabs (vertical)', 'UixPanel', 'UixScrollbar', 'UixItemSlotGrid', 'UixButton'], gaps: ['richtext', 'itemslot', 'togglebutton'],
    note: 'Composer handbook-detail, same frame as the overview so switching does not jump. The page (composePageHandler) is rich text: item well + name + attributes + description, "Created by" sections with the crafting grid (slideshow of GridRecipes, output highlighted), links, item chips, key hints. Back / Overview / Close.',
    render: handbookDetail,
  },
  {
    id: 'b6-trader', title: 'Trader', vanilla: 'GuiDialogTrader', assembly: 'Surv', priority: 'P2', difficulty: 'L',
    controls: ['UixCard', 'UixTabs', 'UixItemSlotGrid', 'UixPanel', 'UixTextInput', 'UixNumberInput', 'UixScrollbar', 'UixButton', 'UixTable (cell list)'], gaps: ['richtext'],
    note: 'Composer traderdialog-&lt;id&gt;, RightMiddle. Tabs move from above the title bar into the window and switch live (vanilla recomposes; the title follows the tab). One size for all tabs (the 770 wide auction list) so nothing jumps. Local goods: the four slot grids keep their keys (traderSellingSlots, playerBuyingSlots, traderBuyingSlots, playerSellingSlots); new price tags on trade slots (vanilla shows the price only in the tooltip). Auctions: search + min / max price, cell list rows (icon, name, price, expiry rich text, seller), Buy or Collect Funds / Place Auction.',
    render: trader,
    mount(card) { tabTitles(card, TRADER_TITLES); },
  },
  {
    id: 'b6-trader-dialogs', title: 'Auction: purchase / create', vanilla: 'GuiDialogConfirmPurchase + GuiDialogCreateAuction', assembly: 'Surv', priority: 'P2', difficulty: 'S',
    controls: ['UixCard', 'UixSwitch', 'UixNumberInput', 'UixSelect', 'UixItemSlotGrid', 'UixButton'], gaps: ['richtext', 'itemslot'],
    note: 'Both CenterMiddle, 300 wide. Purchase: item stack + name + description, the delivery switch updates Delivery / Total Cost (gear icon). Create: auction slot (auctionSlotInv), price (1 - 10000, errors as in-game toasts), duration dropdown (weeks x DurationWeeksMul), deposit and the 10 % trader cut. The slot gets the item name beside it (new).',
    render: () => `<div class="mk-row">${confirmPurchase()}${createAuction()}</div>`,
  },
  {
    id: 'b6-dialogue', title: 'NPC dialogue', vanilla: 'GuiDialogueDialog', assembly: 'Surv', priority: 'P2', difficulty: 'M',
    controls: ['UixCard', 'UixPanel', 'UixScrollbar', 'UixButton', 'UixLabel'], gaps: ['entitypreview', 'richtext', 'hotkey'],
    note: 'Composer dialogue-&lt;id&gt; keeps the 600 wide dialogueText rich text (scrolls to the bottom on EmitDialogue). New: a portrait column (entity preview, name, profession from the entity code) and the player answers (DlgTalkComponent link lines "1. ...") pulled out of the transcript into numbered answer buttons with key caps (1 - 8 still trigger them); chosen answers stay in the transcript as muted quotes, older links are disabled like vanilla.',
    render: dialogue,
  },
  {
    id: 'b6-createcharacter', title: 'Create character', vanilla: 'GuiDialogCreateCharacter', assembly: 'Surv', priority: 'P1', difficulty: 'L',
    controls: ['UixCard', 'UixTabs', 'UixChoiceGrid', 'UixSelect', 'UixButton', 'UixPanel', 'UixLabel'], gaps: ['entitypreview', 'togglebutton', 'richtext'],
    note: 'Composer createcharacter, 757 wide like vanilla; tabs (Skin &amp; Voice / Class, only when class selection is allowed) move inside and the title follows. Colour parts use UixChoiceGrid swatches (colour name tooltip), dropdown parts become arrow pickers (previous / next cycle, the select opens the full list). Column break after Voice pitch as in seraph skinnableParts. Class tab: arrows + class name, description with traits (VTML colours mapped to success / danger / focus ring tokens, attributes muted). Click the arrows / swatches.',
    render: createCharacter,
    mount(card, report) { tabTitles(card, CC_TITLES); mountPickers(card, report); },
  },
  {
    id: 'b6-hairstyling', title: 'Barber (hair styling)', vanilla: 'GuiDialogHairStyling', assembly: 'Surv', priority: 'P1', difficulty: 'M',
    controls: ['UixCard', 'UixSelect', 'UixButton', 'UixPanel', 'UixLabel'], gaps: ['entitypreview', 'togglebutton'],
    note: 'Subclass of the character dialog (no tabs, no Randomize): only Hair type, Hair extra, Mustache and Beard. Compact width (vanilla keeps the empty 757 frame). Changed parts show their hairStylingCost next to the label; the costline (cost-gear-amount) sits under the pickers; Confirm Skin pays (Not enough money error toast), Cancel / close restores the old look.',
    render: hairStyling,
    mount(card, report) { mountPickers(card, report); },
  },
];
