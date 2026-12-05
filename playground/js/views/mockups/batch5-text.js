// Batch 5 - text dialogs. Default export: array of window specs (format: see batch2-hud.js / the mockups hand-over).
// Sources: decompiled 1.22.7 (GuiDialogTextInput + GuiDialogBlockEntityTextInput with the TextAreaConfig of signs /
// labels / chiseled blocks, GuiDialogSignPost, GuiDialogReadonlyBook, GuiDialogEditableBook, GuiDialogJournal,
// GuiDialogConfirm); strings from assets/game/lang/en.json. Book and journal page texts are sample prose.

import * as K from './kit.js';

const { rect } = K;
const SH = K.SHELL;

const val = (s) => s.toLowerCase().replace(/\W+/g, '-');
/** Inline style injected into a kit element's style attribute (kit helpers take no style option). */
const withStyle = (html, style) => html.replace('style="', `style="${style};`);
/** Greedy word wrap with the theme font (UixLabel line breaking): lines of text for width w. */
function wrapLines(text, w, font = K.fonts().sm) {
  const out = [];
  for (const para of text.split('\n')) {
    let line = '';
    for (const word of para.split(' ')) {
      const next = line ? `${line} ${word}` : word;
      if (line && K.measure(next, font) > w) { out.push(line); line = word; } else line = next;
    }
    out.push(line);
  }
  return out;
}

// ---------- GuiDialogTextInput / GuiDialogBlockEntityTextInput ----------

const FONT_SIZES = ['14', '18', '20', '24', '28', '32', '36', '40'];

/**
 * Text area of signConfig.MaxWidth + 4 x MaxHeight - 2 (the in-world text box, so it keeps its wrap width), centred
 * when the button row needs more room; Cancel / font size / Save under it (vanilla small buttons -> md controls).
 * ink: the pigment of the held item (BlockEntitySign tempColor) shown as a read-only swatch.
 */
function textInputDialog({ title, maxW = 160, maxH = 165, fontSize = 20, text = '', ink = null }) {
  const H = K.controlHeight();
  const areaW = maxW + 4;
  const areaH = maxH - 2;
  const cw = Math.max(maxW + 32, 240);
  const lh = K.lineHeight('sm');
  const ch = areaH + (ink ? 8 + lh : 0) + 12 + H;
  const s = K.shellSize(cw, ch);
  const c = K.content(s.w, s.h);
  let y = c.y;
  const out = [withStyle(K.textarea(rect(c.x + Math.floor((cw - areaW) / 2), y, areaW, areaH), text, { label: title }), `font-size:${fontSize}px;line-height:0.9`)];
  y += areaH;
  if (ink) {
    y += 8;
    out.push(K.text(rect(c.x, y, cw, lh), `<i class="mk-b5-ink" style="background:${ink.color}"></i>Ink: ${K.esc(ink.name)}`, { muted: true, center: true, nowrap: true }));
    y += lh;
  }
  y += 12;
  const sizeW = 80;
  out.push(K.button(rect(c.x, y, 76, H), 'Cancel', { report: `${title}: Cancel` }));
  out.push(K.dropdown(rect(c.x + Math.floor((cw - sizeW) / 2), y, sizeW, H), 'Font size', FONT_SIZES, val(String(fontSize))));
  out.push(K.button(rect(c.x + cw - 70, y, 70, H), 'Save', { variant: 'primary', report: `${title}: Save` }));
  return K.win({ w: s.w, h: s.h, title, body: out.join('') });
}

function textInputs() {
  return `<div class="mk-row">${
    textInputDialog({ title: 'Edit Sign text', text: 'Rivermouth\nFarmstead\n\nBread & flax\ntraded inside', ink: { name: 'Charcoal', color: '#24201d' } })
  }${textInputDialog({ title: 'Edit Label text', maxW: 200, maxH: 96, text: 'Copper ingots\n& bits' })
  }${textInputDialog({ title: 'Block name', maxW: 500, text: 'Stone archway (east gate)' })}</div>`;
}

// ---------- GuiDialogSignPost ----------

function signPost() {
  const H = K.controlHeight();
  const labelW = 90;
  const inputW = 250;
  const pitch = H + 6;
  const dirs = [['North', 'Rivermouth village'], ['Northeast', ''], ['East', 'Copper deposit 400 m'], ['Southeast', ''], ['South', 'Home'], ['Southwest', 'Old ruins'], ['West', 'Translocator'], ['Northwest', '']];
  const cw = labelW + 10 + inputW;
  const ch = dirs.length * pitch - 6 + 16 + H;
  const s = K.shellSize(cw, ch);
  const c = K.content(s.w, s.h);
  const rows = dirs.map(([dir, value], i) => {
    const y = c.y + i * pitch;
    return K.text(rect(c.x, y, labelW, H), dir, { muted: true, nowrap: true, style: `line-height:${H}px` })
      + K.input(rect(c.x + labelW + 10, y, inputW, H), value, { label: dir });
  }).join('');
  const by = c.y + dirs.length * pitch - 6 + 16;
  const body = rows + K.button(rect(c.x, by, 100, H), 'Cancel', { report: 'Sign post: Cancel' })
    + K.button(rect(c.x + cw - 100, by, 100, H), 'Save', { variant: 'primary', report: 'Sign post: Save' });
  return K.win({ w: s.w, h: s.h, title: 'Edit Sign Text', body });
}

// ---------- books ----------

const BOOK_TITLE = 'Notes on Clay Forming';
const BOOK_PAGE = [
  'Day 14. The river bank south of the farmstead has blue clay in plenty. Fire clay sits deeper, under the gravel bar at the bend.',
  '',
  'Forming works best on a flat stone near the kiln. Lay the clay out, then shape one layer at a time; a crooked first layer ruins the whole pot.',
  '',
  'Bowls: two layers. Cooking pots: four, and the rim must be closed. Storage vessels take the most clay - bring a full stack before starting.',
  '',
  'Fire in a pit kiln: dry grass first, then sticks, then firewood over the top. Light it and walk away; it takes most of a day.',
  '',
  'Remember: unfired pottery breaks in the rain.',
].join('\n');

/** Book page metrics: 400 wide, maxLines 20 of the book font (TextInput 18 -> base). */
const PAGE_W = 400;
const PAGE_LINES = 20;

function pageNav(x, y, w, page, label) {
  const H = K.controlHeight();
  return K.button(rect(x, y, 48, H), '', { iconName: 'chevron-left', report: `${label}: previous page` })
    + K.text(rect(x + 60, y, w - 120, H), page, { center: true, style: `line-height:${H}px` })
    + K.button(rect(x + w - 48, y, 48, H), '', { iconName: 'chevron-right', report: `${label}: next page` });
}

function readonlyBook() {
  const H = K.controlHeight();
  const pageH = PAGE_LINES * K.lineHeight('base') + 2 * SH.insetPadding + 8;
  const ch = pageH + 10 + H + 12 + H;
  const s = K.shellSize(PAGE_W, ch);
  const c = K.content(s.w, s.h);
  const page = rect(c.x, c.y, PAGE_W, pageH);
  const text = BOOK_PAGE.split('\n').map((l) => (l ? `<p>${K.esc(l)}</p>` : '')).join('');
  let y = c.y + pageH + 10;
  const body = K.inset(page) + K.richText(rect(page.x + 12, page.y + 8, page.w - 24, page.h - 16), text, { size: 'base' }).replace('mk-rich', 'mk-rich mk-b5-page')
    + pageNav(c.x, y, PAGE_W, '1 / 2', 'Book');
  y += H + 12;
  return K.win({ w: s.w, h: s.h, title: BOOK_TITLE, body: body + K.button(rect(c.x, y, 90, H), 'Close', { report: 'Book: Close' }) + K.button(rect(c.x + PAGE_W - 120, y, 120, H), 'Transcribe', { report: 'Book: Transcribe' }) });
}

function editableBook() {
  const H = K.controlHeight();
  const areaH = PAGE_LINES * K.lineHeight('base') + 16;
  const ch = H + 6 + areaH + 10 + H + 12 + H;
  const s = K.shellSize(PAGE_W, ch);
  const c = K.content(s.w, s.h);
  let y = c.y;
  let body = withStyle(K.input(rect(c.x, y, PAGE_W, H), BOOK_TITLE, { placeholder: 'Book title', label: 'Book title' }), 'font-size:var(--uix-text-base)');
  y += H + 6;
  body += withStyle(K.textarea(rect(c.x, y, PAGE_W, areaH), BOOK_PAGE, { label: 'Book text' }), 'font-size:var(--uix-text-base)');
  y += areaH + 10;
  body += pageNav(c.x, y, PAGE_W, '1 / 2', 'Edit book');
  y += H + 12;
  body += K.button(rect(c.x, y, 90, H), 'Cancel', { report: 'Edit book: Cancel' })
    + K.button(rect(c.x + Math.floor((PAGE_W - 90) / 2), y, 90, H), 'Sign', { variant: 'outline', report: 'Edit book: Sign (opens the confirm dialog)' })
    + K.button(rect(c.x + PAGE_W - 130, y, 130, H), 'Save & Close', { variant: 'primary', report: 'Edit book: Save & Close' });
  return K.win({ w: s.w, h: s.h, title: 'Edit book', body });
}

// ---------- GuiDialogJournal ----------

const LORE = ['Blind Bat Rickhart', 'Diet of Kings', 'Brief Discussions with the Traveler', "Dmetri's Notes", 'Letters', 'Reflection', 'The Morning',
  'An Inconvenience', 'Tapestry', 'Wall Carving', 'The Weight of Stone', 'In Memoriam', 'The Spy and the Sparrow', 'Admirer of the Miller',
  'Breakdown', 'Confession', 'Return', 'Whinging', 'The Patronage of Tibalt Amaro'];

const LORE_TEXT = [
  '<p><em>Part 1</em></p>',
  '<p>The elders would tell it by the fire whenever a child wandered too close to the old mine: a boy from the river villages, bored of the harvest, who slipped away one autumn to find something more exciting than wheat.</p>',
  '<p>He found a cave mouth in the hills, built himself a fire there and, when night fell, decided to see which would give out first - his courage or the cave.</p>',
  '<p><em>Part 2</em></p>',
  '<p>He walked until the firelight was a speck behind him, and then a little further. Somewhere below he heard a sound like breathing, slow and enormous, and the air turned cold against his face.</p>',
  '<p class="mk-text--muted"><em>Find more pieces of this story in the world to continue reading.</em></p>',
].join('');

function journal() {
  const H = K.controlHeight();
  const D = K.I.SLOT_GRID_DIALOG;
  // Reading pane ("loreItem"): rich text 630 x 450, Previous Page / "1 / 3" / Next Page under it.
  const readW = 630;
  const readH = 450;
  const rs = K.shellSize(readW, readH + 12 + H);
  const rc = K.content(rs.w, rs.h);
  const nav = K.button(rect(rc.x, rc.y + readH + 12, 130, H), 'Previous Page', { disabled: true, report: 'Journal: Previous Page' })
    + K.text(rect(rc.x + 140, rc.y + readH + 12, readW - 280, H), '1 / 3', { center: true, style: `line-height:${H}px` })
    + K.button(rect(rc.x + readW - 130, rc.y + readH + 12, 130, H), 'Next Page', { report: 'Journal: Next Page' });
  const reading = K.win({ w: rs.w, h: rs.h, title: LORE[0], body: K.richText(rect(rc.x, rc.y, readW, readH), LORE_TEXT, { size: 'base' }).replace('mk-rich', 'mk-rich mk-b5-page') + nav });

  // Entry list ("loreList", key "journallist" container): one left-aligned text button per entry in an inset, scrollbar.
  const listW = 285 + 2 * SH.insetPadding;
  const ls = K.shellSize(listW + D.scrollbarGap + D.scrollbarWidth, rs.h - SH.contentTop - SH.padding);
  const lc = K.content(ls.w, ls.h);
  const pitch = 34;
  const inner = rect(lc.x + SH.insetPadding, lc.y + SH.insetPadding, 285, lc.h - 2 * SH.insetPadding);
  const entries = LORE.map((t, i) => K.button(rect(0, i * pitch, 285, pitch - 4), K.esc(t), { variant: i === 0 ? 'secondary' : 'ghost', size: 'sm', report: `Journal: open ${t}` })).join('');
  const list = K.win({
    w: ls.w, h: ls.h, title: 'Journal Inventory',
    body: K.inset(rect(lc.x, lc.y, listW, lc.h)) + `<div class="mk-abs mk-b5-list" style="${K.px(inner)}">${entries}</div>`
      + K.scrollbar(rect(lc.x + listW + D.scrollbarGap, lc.y, D.scrollbarWidth, lc.h), inner.h / (LORE.length * pitch), 0),
  });
  return `<div class="mk-row">${list}${reading}</div>`;
}

// ---------- GuiDialogConfirm ----------

/** Confirm card: title bar "Please Confirm", text 500 wide, Cancel left / Confirm right; extra = optional switch row. */
function confirmDialog(text, { extra = '' } = {}) {
  const H = K.controlHeight();
  const w = 500;
  const lh = K.lineHeight('sm');
  const textH = wrapLines(text, w).length * lh;
  const extraH = extra ? H + 12 : 0;
  const s = K.shellSize(w, textH + 20 + extraH + H);
  const c = K.content(s.w, s.h);
  let body = K.text(rect(c.x, c.y, w, textH), K.esc(text).replace(/\n/g, '<br>'));
  let y = c.y + textH + 20;
  if (extra) { body += K.switchRow(rect(c.x, y - 8, w, H), extra, false); y += extraH; }
  body += K.button(rect(c.x, y, 100, H), 'Cancel', { report: 'Confirm: Cancel' }) + K.button(rect(c.x + w - 100, y, 100, H), 'Confirm', { variant: 'primary', report: 'Confirm: Confirm' });
  return K.win({ w: s.w, h: s.h, title: 'Please Confirm', body });
}

function confirms() {
  return `<div class="mk-row">${confirmDialog('Save and sign book now? It can not be edited afterwards.')}${confirmDialog(
    'Do you want to allow other remote players to connect to your server?\n\nUpon confirmation, the server will search for a UPnP enabled device and set up the port forwarding. If sucessful, you will see the external ip address in the escape menu that you can give to other players to connect to.',
    { extra: 'Publicly advertise the server for everyone to join' },
  )}</div>`;
}

// ---------- specs ----------

export const css = `
.mk-b5-ink { display: inline-block; width: 12px; height: 12px; margin-right: 6px; vertical-align: -1px; border-radius: var(--uix-radius-sm); box-shadow: 0 0 0 1px color-mix(in srgb, var(--uix-color-border) 80%, transparent); }
.mk-b5-page p { margin: 0 0 0.6em; }
.mk-b5-page em { color: var(--uix-color-text-muted); }
.mk-b5-list { overflow: hidden; }
.mk-b5-list .uix-btn { justify-content: flex-start; padding-left: var(--uix-space-3); }
.mk-b5-list .uix-btn > span { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
`;

export default [
  {
    id: 'b5-textinput', title: 'Sign / label / block name text', vanilla: 'GuiDialogBlockEntityTextInput', assembly: 'Surv', priority: 'P2', difficulty: 'S',
    controls: ['UixCard', 'UixTextArea', 'UixSelect', 'UixButton', 'UixLabel'], gaps: [],
    note: 'One class, three TextAreaConfigs: sign 160 x 165 (font from the block, here 20), label chest 200 x 96, chiseled block name 500 wide. Keys <code>text</code> (+ <code>scrollbar</code> when WithScrollbar) kept; the area keeps the in-world wrap width and is centred when the button row needs more room (content min 240). The ink swatch (held pigment, applied on save) is a proposed read-only addition - vanilla shows no colour.',
    render: textInputs,
  },
  {
    id: 'b5-signpost', title: 'Sign post', vanilla: 'GuiDialogSignPost', assembly: 'Surv', priority: 'P2', difficulty: 'S',
    controls: ['UixCard', 'UixLabel', 'UixTextInput', 'UixButton'], gaps: [],
    note: 'Eight direction inputs <code>text0</code>..<code>text7</code> (N, NE, E ... NW), vanilla LeftTop (70, 10). Labels move left of the inputs (vanilla stacks them above), which halves the height.',
    render: signPost,
  },
  {
    id: 'b5-book-read', title: 'Book (read)', vanilla: 'GuiDialogReadonlyBook', assembly: 'Surv', priority: 'P2', difficulty: 'M',
    controls: ['UixCard', 'UixPanel', 'UixButton', 'UixLabel'], gaps: ['richtext'],
    note: 'Title bar = book title; <code>text</code> rich text page (400 wide, 20 lines) in a panel well, <code>pageNum</code> between the &lt; / &gt; buttons (only when paged), Close and Transcribe (when transcribing is possible).',
    render: readonlyBook,
  },
  {
    id: 'b5-book-edit', title: 'Book (write)', vanilla: 'GuiDialogEditableBook', assembly: 'Surv', priority: 'P2', difficulty: 'M',
    controls: ['UixCard', 'UixTextInput', 'UixTextArea', 'UixButton', 'UixLabel'], gaps: [],
    note: 'Keys <code>title</code> (placeholder "Book title"), <code>text</code> (20 lines, pages flow on caret moves), <code>pageNum</code>; Cancel / Sign (opens the confirm below) / Save &amp; Close.',
    render: editableBook,
  },
  {
    id: 'b5-journal', title: 'Journal', vanilla: 'GuiDialogJournal', assembly: 'Surv', priority: 'P2', difficulty: 'M',
    controls: ['UixCard', 'UixPanel', 'UixButton', 'UixScrollbar', 'UixLabel'], gaps: ['richtext'],
    note: 'Composers <code>loreList</code> ("Journal Inventory": left-aligned entry buttons in container <code>journallist</code>, <code>scrollbar</code>) and <code>loreItem</code> (title = entry, <code>page</code> rich text 630 x 450, <code>currentpage</code>, Previous / Next Page). Opened entry uses the secondary look; both windows share their height.',
    render: journal,
  },
  {
    id: 'b5-confirm', title: 'Confirm', vanilla: 'GuiDialogConfirm', assembly: 'API', priority: 'P3', difficulty: 'S',
    controls: ['UixCard', 'UixLabel', 'UixButton', 'UixSwitch'], gaps: [],
    note: 'Text 500 wide, Cancel / Confirm. Right: the same layout for the escape menu\'s open-to-LAN / internet confirm (GuiDialogEscapeMenu.RequireConfirm, vanilla has a heading instead of a title bar) with its advertise switch.',
    render: confirms,
  },
];
