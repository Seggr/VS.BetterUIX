// Batch 2 - high-visibility HUD (vanilla-windows-inventory.md). Default export: array of window specs.
// Positions follow the vanilla composers (decompiled 1.22.7) on a 1280 x 720 screen at GUI scale 1; every rect is in
// SCREEN coordinates (K.hud crops the view). Strings are the real English lang entries.

import * as K from './kit.js';

const { rect, anchor, hud, statbar, overlay, kbd, mouse, itemChip, I } = K;
const S = K.SCREEN;

/** A typical hotbar for context (slot 3 selected). */
const HOTBAR = [['pickaxe', 1, 0.75], ['axe', 1, 0.9], ['torch', 12], ['bread', 4], ['firewood', 24], ['cobble', 48], ['knife', 1, 0.4], null, ['stick', 16], ['flint', 7]];
const BACKPACK = [['basket', 1], ['basket', 1], null, null];

/** HudStatbar.ComposeGuis: 850 x 100 box CenterBottom +5 (composer grown 20); bars 850 x 0.41 = 348.5 wide, 10 high. */
function statbarRects() {
  const box = anchor('CenterBottom', 850, 100, 0, 5);
  const w = 850 * 0.41;
  return {
    health: rect(box.x, box.y + 5, w, 10),
    oxygen: rect(box.x, box.y - 15, w, 10),
    satiety: rect(box.x + box.w - w - 1, box.y + 5, w, 10),
  };
}

// ---------- HudStatbar ----------

function statbars() {
  const r = statbarRects();
  const body = statbar(r.health, { value: 2.5, max: 15, color: 'health', lineInterval: 1, flash: true, prev: 4 })
    + statbar(r.oxygen, { value: 9000, max: 40000, color: 'oxygen', lineInterval: 1000, valueText: '9 / 40 s' })
    + statbar(r.satiety, { value: 1120, max: 1500, color: 'satiety', lineInterval: 100, inverted: true })
    + K.hotbar({ entries: HOTBAR, backpack: BACKPACK });
  return hud({ body, scene: 'water', view: rect(190, 560, 900, 160), caption: 'bottom centre, underwater' });
}

// ---------- HudMouseTools + GuiElementItemstackInfo ----------

const BACKPACK_ITEMS = [['stick', 24], ['flint', 7], ['pickaxe', 1, 0.75], ['ingot', 5], ['cobble', 32], ['grain', 12],
  ['firewood', 8], ['charcoal', 10], ['knife', 1, 0.4], ['bone', 3], ['grass', 20], ['meat', 4],
  ['carrot', 6], ['blueberry', 9], ['nugget', 14], null, ['flour', 4], null, ['torch', 12], null, null, ['bread', 4], null, null];

function mouseTools() {
  // The converted survival inventory (UixInventoryDialogLayout, CenterMiddle +20) as the backdrop.
  const g = I.inventoryDialogLayout(BACKPACK_ITEMS.length); // 28 slots minus the 4 bag slots
  const V = I.INVENTORY_DIALOG;
  const wx = Math.round((S.w - g.width) / 2 + V.centerOffsetX);
  const wy = Math.round((S.h - g.height) / 2);
  const hovered = 2;
  const slotAt = (i) => ({ x: g.grid.x + (i % V.columns) * K.PITCH, y: g.grid.y + Math.floor(i / V.columns) * K.PITCH });
  const cells = BACKPACK_ITEMS.map((e, i) => K.slot(slotAt(i), e, { cls: i === hovered ? 'is-hover' : '' })).join('');
  const crafting = K.slotGrid(g.craftingGrid.x, g.craftingGrid.y, V.craftingColumns, [['flint', 1], null, null, ['stick', 1]], { count: 9 });
  // Static crafting arrow grid -> output (I.downArrow; same classes as the Interfaces view's crafting arrow).
  const a = I.downArrow({ ...g.craftingArrow, x: 0, y: 0 });
  const arrow = `<div class="mk-abs uix-iface-gauge uix-iface-gauge--static" style="${K.px(g.craftingArrow)}">
    <div class="uix-iface-gauge__track" style="${K.px(a.track)}"></div>
    <div class="uix-iface-gauge__head" style="${K.px(a.head)}">${K.icon('chevron-down', { size: a.head.w, stroke: 3 })}</div></div>`;
  const body = K.inset(g.inset) + cells + K.scrollbar(g.scrollbar, g.scrollable ? g.visibleRows / g.rows : 1) + crafting + arrow + K.slot(g.outputSlot, ['knife', 1]);
  const inventory = `<div class="mk-abs" style="left:${wx}px;top:${wy}px">${K.win({ w: g.width, h: g.height, title: 'Inventory and Crafting', body })}</div>`;

  // Mouse over the hovered slot; held stack = passive slot without background at mouse + 5 - 12 (HudMouseTools);
  // tooltip at the held slot + (10, 45) (GuiElementItemstackInfo, BoxWidth 415, padding 10).
  const s = slotAt(hovered);
  const mx = wx + s.x + 30;
  const my = wy + s.y + 22;
  const held = K.slot({ x: mx - 7, y: my - 7 }, ['flint', 7], { bare: true, title: false });
  const tip = K.itemTooltip(mx + 3, my + 38, {
    item: 'pickaxe',
    lines: ['Durability: 187 / 250', 'Tool Tier: 2', 'Mining Speed: Stone 3.2x, Ore 3.2x', 'Attack power: 1.6 damage', 'Attack tier: 2', '', '<span class="mk-muted">Breaks rock with ease</span>'],
  });
  return hud({ body: inventory + held + K.cursor(mx, my) + tip, view: rect(370, 140, 600, 420), caption: 'over the open inventory' });
}

// ---------- HudElementInteractionHelp (DrawWorldInteractionUtil) ----------

function interactionHelp() {
  // Looking at an unlit firepit with fuel: BlockFirepit interactions (Open, Ignite with a torch / firestarter, Refuel).
  const lines = [
    `${mouse('right')}<span>: Open</span>`,
    `${itemChip('torch')}${mouse('right')}<span>: Ignite</span>`,
    `${kbd('Shift')}<span class="mk-plus">+</span>${mouse('right')}<span>: Refuel</span>`,
  ];
  // Line pitch 30 + 8; the box is centred on the projected point and sits 80 % above it.
  const h = lines.length * 38 - 8;
  const proj = { x: S.w / 2, y: 330 };
  const help = `<div class="mk-abs mk-help" style="left:${proj.x}px;top:${proj.y - h * 0.8}px">${lines.map((l) => `<div class="mk-help__line">${l}</div>`).join('')}</div>`;
  const block = `<div class="mk-hud__block" style="left:${S.w / 2 - 36}px;top:354px;width:72px;height:36px"></div>`;
  return hud({ body: block + help, crosshair: true, view: rect(340, 200, 600, 240), caption: 'projected above the looked-at block' });
}

// ---------- HudElementBlockAndEntityInfo ----------

function blockInfo() {
  // CenterTop + DialogToScreenPadding; title (smallish) + rich text detail (detail font), max 500 wide, overlay padding.
  // RestyleBlockInfoHud keeps vanilla's sizes (I.BLOCK_INFO_HUD): title medium face (label), detail body face (label.muted).
  const b = I.BLOCK_INFO_HUD;
  const box = overlay({ x: S.w / 2, y: K.SCREEN_PADDING },
    `<p class="mk-info__title" data-uix-style="label" style="font-size:${b.vanillaTitleSize}px">Native copper ore</p>`
    + `<p class="mk-info__detail" data-uix-style="label.muted" style="font-size:${b.vanillaDetailSize}px">Requires tool tier 2 (Copper) to break</p>`,
    { flow: true, cls: 'mk-info' });
  return hud({ body: box, view: rect(340, 0, 600, 120), caption: 'top centre' });
}

// ---------- HudElementCoordinates ----------

/** 190 x 48 text + padding 5 = 200 x 58, RightTop (-10, y). */
function coordsBox(y) {
  const r = anchor('RightTop', 200, 58, -K.SCREEN_PADDING, 0);
  return overlay({ ...r, y }, '<p class="mk-coords__xyz">-1204, 112, 873</p><p class="mk-coords__facing">North</p>', { flow: true, cls: 'mk-coords' });
}

function coordinates() {
  return hud({ body: coordsBox(K.SCREEN_PADDING), view: rect(880, 0, 400, 110), caption: 'top right' });
}

// ---------- HudIngameError ----------

function ingameError() {
  // 600 x 5 box CenterBottom; text bounds (0, -155, 600, 30). Shakes for a moment when shown.
  const box = anchor('CenterBottom', 600, 5);
  const r = rect(box.x, box.y - 155, 600, 30);
  const sb = statbarRects();
  const body = statbar(sb.health, { value: 15, max: 15, lineInterval: 1 }) + statbar(sb.satiety, { value: 1310, max: 1500, color: 'satiety', lineInterval: 100, inverted: true })
    + K.hotbar({ entries: HOTBAR, backpack: BACKPACK })
    + `<div class="mk-abs mk-error-lane" style="${K.px(r)}"><div class="mk-error" data-shake>${K.icon('alert-triangle', { size: 16 })}<span>I cannot build or destroy here. It belongs to Lisbeth</span></div></div>`;
  return hud({ body, view: rect(190, 520, 900, 200), caption: 'bottom centre, click the toast to shake' });
}

// ---------- HudIngameDiscovery ----------

function discovery() {
  // 600 x 5 box CenterMiddle; text bounds (0, -155, 700, 30); decorative font, discovery colour; 6 s fade.
  const box = anchor('CenterMiddle', 600, 5);
  const r = rect(S.w / 2 - 350, box.y - 155, 700, 30);
  const body = `<div class="mk-abs mk-discovery" style="left:${r.x}px;top:${r.y}px;width:${r.w}px">
    <p class="mk-discovery__title">Discovered lore 'Blind Bat Rickhart', Part 2 / 6</p>
    <p class="mk-discovery__hint">Hit ${kbd('J')} to open your Journal</p></div>`;
  return hud({ body, crosshair: true, view: rect(290, 150, 700, 230), caption: 'above screen centre' });
}

// ---------- HudBosshealthBars ----------

function bossBars() {
  // CenterFixed 850 wide, y = 10 + index * 25, offset +5; name (small text, 200 x 20) + statbar (0, 18, 850, 14).
  const top = 10 + 5;
  const x = (S.w - 850) / 2;
  const body = `<p class="mk-text mk-boss__name" data-uix-style="bossbar.label" style="left:${x}px;top:${top}px;width:300px">Mad Crow</p>`
    + statbar(rect(x, top + 18, 850, 14), { value: 186, max: 300, color: 'boss', lineInterval: 10, prev: 201 });
  return hud({ body, view: rect(190, 0, 900, 70), caption: 'top centre' });
}

// ---------- HudTutorial ----------

function tutorial() {
  // UixTutorialHudLayout: RightMiddle, rightInset off the right edge, offsetY up; rich text textWidth x textHeight + padding 10.
  // Vanilla order (GetTutorialSteps reversed): the current step first; a finished step (smaller, tutorial.step.done, check) after it.
  const T = I.TUTORIAL_HUD;
  const pad = 10;
  const r = anchor('RightMiddle', T.textWidth + 2 * pad, T.textHeight + 2 * pad, -T.rightInset, T.offsetY);
  const fs = (complete) => `font-size:${I.tutorialStepFontSize(complete)}px`;
  const current = `<p class="mk-tut__now" data-uix-style="tutorial.step" style="${fs(false)}">Nice! Now find 3 ${itemChip('stick')} sticks, found on the ground in forests or when breaking leaves with branches inside.</p>`;
  const done = `<p class="mk-tut__done" data-uix-style="tutorial.step.done" style="${fs(true)}"><span class="mk-tut__check" data-uix-style="tutorial.check">${K.icon('check', { size: 14 })}</span> Find 3 ${itemChip('flint')} knappable stones found loosely on the ground. Collect them using ${mouse('right')} or ${mouse('left')}</p>`;
  const body = overlay(r, K.richText(rect(pad, pad, T.textWidth, T.textHeight), current + done), { cls: 'mk-tut' });
  return hud({ body, view: rect(900, 0, 380, 280), caption: 'right, above middle' });
}

// ---------- World map HUD mode (minimap) ----------

function minimap() {
  // GuiDialogWorldMap HUD composer: map 250 x 250 + padding 2, RightTop (-10, 10) by default; the coordinates HUD
  // stacks below other RightTop dialogs (y = 10 + their bottom).
  const frame = anchor('RightTop', 254, 254, -K.SCREEN_PADDING, K.SCREEN_PADDING);
  const pct = (a, b, c, d) => `left:${a}%;top:${b}%;width:${c}%;height:${d}%`;
  const terrain = `<i class="uix-iface-map__hill" style="${pct(52, 8, 40, 36)}"></i><i class="uix-iface-map__water" style="${pct(6, 58, 46, 26)}"></i><i class="uix-iface-map__water" style="${pct(60, 62, 5, 30)}"></i>`;
  const waypoints = [[70, 30, '#e6194b', 'home'], [24, 22, '#3cb44b', 'pickaxe'], [82, 78, '#4363d8', 'star']]
    .map(([x, y, c, ic]) => `<i class="mk-map__wp" style="left:${x}%;top:${y}%;--_c:${c}">${K.icon(ic, { size: 10, stroke: 2.4 })}</i>`).join('');
  const player = `<i class="mk-map__player" style="left:50%;top:50%">${K.icon('arrow-up', { size: 14, stroke: 3 })}</i>`;
  const map = `<div class="mk-minimap mk-abs" style="${K.px(frame)}"><div class="uix-iface-map mk-minimap__map">${terrain}${waypoints}${player}</div><span class="mk-minimap__n">N</span></div>`;
  return hud({ body: map + coordsBox(frame.y + frame.h + K.SCREEN_PADDING), view: rect(960, 0, 320, 360), caption: 'top right, with coordinates below' });
}

// ---------- specs ----------

export default [
  {
    id: 'hud-statbar', title: 'Stat bars', vanilla: 'HudStatbar', assembly: 'Lib', priority: 'P1', difficulty: 'S-M',
    controls: ['UixHotbar (converted, context)'], gaps: ['statbar'],
    note: 'Composer key <code>statbar</code> keeps the vanilla bounds; health flashes below 20 % (previous value fading after a hit), oxygen only shows while not full (HideWhenFull), satiety fills right to left (AddInvStatbar). Ticks every 1 hp / 1000 ms / 100 sat. Bar colours map to theme tokens (danger / warning-success / focus ring). <em>Built (RestyleStatbars):</em> the hover value keeps the baked vanilla chip next to the mouse (bridged colours) instead of a chip above the bar, and the flash keeps the small vanilla jitter.',
    render: statbars,
  },
  {
    id: 'hud-mousetools', title: 'Held stack + item tooltip', vanilla: 'HudMouseTools', assembly: 'Lib', priority: 'P1', difficulty: 'M',
    controls: ['UixCard', 'UixItemSlotGrid', 'UixScrollbar'], gaps: ['itemslot', 'itemtooltip'],
    note: 'GuiElementItemstackInfo content: bold name, 104 px preview well (item at 2.5 x), the GetHeldItemInfo lines (durability, tool tier, mining speed, attack) and the item description. Flips left / up at the screen edge like vanilla. <em>Built (RestyleItemTooltips):</em> the name and lines are the vanilla rich text (no muted description styling).',
    render: mouseTools,
  },
  {
    id: 'hud-interactionhelp', title: 'Interaction help', vanilla: 'HudElementInteractionHelp', assembly: 'Lib', priority: 'P1', difficulty: 'M',
    controls: ['UixIcon'], gaps: ['hotkey', 'overlay'],
    note: 'DrawWorldInteractionUtil lines (shared with the hotbar held-item help): optional item stack, key caps / mouse buttons, ": action". Each line gets a translucent pill instead of bare text so it reads on bright terrain. <em>Built (RestyleKeyHints):</em> the held stack sits in a round slot well at the start of the pill (vanilla renders the item there; no inline item chip), mouse buttons are the one-colour vanilla icons in the theme text colour.',
    render: interactionHelp,
  },
  {
    id: 'hud-blockinfo', title: 'Block / entity info', vanilla: 'HudElementBlockAndEntityInfo', assembly: 'Lib', priority: 'P1', difficulty: 'M',
    controls: ['UixLabel'], gaps: ['overlay', 'richtext'],
    note: 'Rebuilt when the target changes: title + GetPlacedBlockInfo / GetInfoText rich text, auto width up to 500. <em>Built (RestyleGameOverlays):</em> the overlay is baked in the static compose, so it has no drop shadow in game. <em>Built (RestyleBlockInfoHud):</em> the text keeps vanilla content, sizes (20 / 14) and auto layout; title in the theme medium face (label), detail in the body face (label.muted), VTML trait / flavour colours mapped to the theme, links and icons vanilla.',
    render: blockInfo,
  },
  {
    id: 'hud-coordinates', title: 'Coordinates', vanilla: 'HudElementCoordinates', assembly: 'Lib', priority: 'P2', difficulty: 'S',
    controls: ['UixLabel'], gaps: ['overlay'],
    note: 'Position relative to spawn, facing (lang facing-*); 190 x 48 + padding 5, stacks below other top-right HUDs.',
    render: coordinates,
  },
  {
    id: 'hud-ingameerror', title: 'In-game error', vanilla: 'HudIngameError', assembly: 'Lib', priority: 'P2', difficulty: 'S',
    controls: ['UixToasts (danger look)', 'UixIcon'], gaps: [],
    note: 'Same lane as vanilla (600 wide, 155 above the bottom); a danger-tinted toast instead of red stroked text, shakes when shown, hides after 5 s like vanilla (the earlier 3 s was wrong: HudIngameError.OnGameTick hides at 5000 ms) with a 250 ms fade (ReplaceIngameError).',
    render: ingameError,
    mount(card) {
      card.querySelectorAll('[data-shake]').forEach((el) => el.addEventListener('click', () => {
        el.classList.remove('is-shaking');
        void el.offsetWidth;
        el.classList.add('is-shaking');
      }));
    },
  },
  {
    id: 'hud-discovery', title: 'Discovery banner', vanilla: 'HudIngameDiscovery', assembly: 'Lib', priority: 'P2', difficulty: 'S',
    controls: ['UixLabel'], gaps: ['richtext', 'hotkey'],
    note: 'ingamediscovery-* text (VTML with a smaller second line); decorative theme font, warning-tinted, centred on the screen (vanilla centres in a 700 box offset to the right); fades over 6 s. <em>Built (ReplaceIngameDiscovery):</em> the whole VTML text takes the warning tint (the hint line too, unless the lang string sets a colour).',
    render: discovery,
  },
  {
    id: 'hud-bossbars', title: 'Boss health bars', vanilla: 'HudBosshealthBars', assembly: 'Surv', priority: 'P2', difficulty: 'S',
    controls: ['UixLabel'], gaps: ['statbar'],
    note: 'One composer per boss (bosshealthbar-&lt;entity id&gt;), 25 px apart; name from EntityBehaviorBoss.BossName. <em>Built (RestyleBossBarLabel, TODO-0140):</em> the name keeps the vanilla element and its 200 x 20 box and gets the bossbar.label font (theme medium face, Sm size, theme text) with a thin shadow outline instead of a soft drop shadow (Cairo static text has no blur); the bar is RestyleStatbars.',
    render: bossBars,
  },
  {
    id: 'hud-tutorial', title: 'Tutorial', vanilla: 'HudTutorial', assembly: 'Surv', priority: 'P2', difficulty: 'S',
    controls: [], gaps: ['overlay', 'richtext', 'hotkey'],
    note: 'ModSystemTutorial page text (tutorial-firststeps-*): finished steps smaller (15 vs 18 px, vanilla) and faded with a check, the current step full size. Kept 10 px off the right edge (vanilla sits flush). <em>Built (RestyleTutorialHud, TODO-0139):</em> a replacing loadHud prefix keeps the vanilla composer, overlay (RestyleGameOverlays) and rich text, moves the box 10 px in and builds the steps from the theme body face in tutorial.step / tutorial.step.done with a tutorial.check checkmark (vanilla: VTML green); the step texts (VTML, items, hotkeys, links) stay vanilla. In game the HUD normally shows only the current step (vanilla drops finished steps there); the handbook tutorial page lists them all and is not restyled.',
    render: tutorial,
  },
  {
    id: 'hud-minimap', title: 'World map HUD (minimap)', vanilla: 'GuiDialogWorldMap (HUD mode)', assembly: 'Ess', priority: 'P2', difficulty: 'S',
    controls: ['UixCard'], gaps: [],
    note: 'Composer worldmapHUD: 250 x 250 map, no title bar, corner from the minimapHudPosition setting (default top right). Themed frame instead of the shaded dialog background; same map element and layers as the converted world map.',
    render: minimap,
  },
];
