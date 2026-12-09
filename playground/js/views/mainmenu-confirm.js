// Main-menu confirmation (run 2 item m1, ReplaceMainMenuConfirm): vanilla's GuiScreenConfirmAction as the library's modal card over
// the menu. Static snapshots of the three shapes it takes in game; constants and ports in ../mainmenu-confirm-consts.js.

import { btn, esc, icon, section } from './_html.js';
import { confirmClassify, confirmPlainText, confirmPreferredWidth } from '../mainmenu-confirm-consts.js';

/** Vanilla's English texts (game lang en.json) of three typical questions, for the mock only (C# keeps Lang.Get). */
const SAMPLES = [
  {
    title: 'Please Confirm',
    text: "Really delete world 'Riverlands'?",
    cancel: 'Cancel',
    confirm: 'Confirm',
    handler: ['Vintagestory.Client.GuiScreenSingleplayerModify', 'OnDidConfirmDelete'],
    note: 'Destructive (answer handler in the destructive table): trash icon, button.danger confirm, small preset.',
  },
  {
    title: 'Please Confirm',
    text: 'Do you wish to update to version 1.22.8 now?<br><br>The change log can be found on <a href="https://www.vintagestory.at/blog.html/">our website</a>',
    cancel: 'Cancel',
    confirm: 'Confirm',
    handler: ['Vintagestory.Client.GuiCompositeMainMenuLeft+<>c__DisplayClass', '<onUpdateGame>b__0'],
    note: 'Neutral question with a VTML link (bettermods.link; a click opens the "open external link" question).',
  },
  {
    title: 'Please Confirm',
    text: 'Have no write access to this file, it seems in use. Make sure no other client or server is currently using this savegame.',
    cancel: 'Cancel',
    onlyCancel: true,
    handler: ['Vintagestory.Client.GuiScreenSingleplayerModify+<>c__DisplayClass', '<OnRunRepairMode>b__0'],
    note: 'Cancel-only notice (onlyCancel): its one button is the primary; longer than 100 characters, so the default preset.',
  },
];

/** The VTML body as HTML: <br> line breaks, links in bettermods.link; any other tag shown as plain text. */
function bodyHtml(vtml) {
  const parts = [];
  const re = /<a href="([^"]*)">(.*?)<\/a>/g;
  let last = 0;
  let m;
  while ((m = re.exec(vtml))) {
    parts.push(esc(confirmPlainText(vtml.slice(last, m.index))));
    parts.push(`<a href="#" data-uix-style="bettermods.link" title="${esc(m[1])}" style="color:var(--uix-color-primary)">${esc(m[2])}</a>`);
    last = m.index + m[0].length;
  }
  parts.push(esc(confirmPlainText(vtml.slice(last))));
  return parts.join('').replace(/\n/g, '<br>');
}

function card(s) {
  const look = confirmClassify(s.handler[0], s.handler[1], s.subcode);
  const width = confirmPreferredWidth(s.text);
  const buttons = s.onlyCancel
    ? btn(s.cancel, { variant: 'primary', attrs: 'data-uix-style="button.primary" tabindex="-1"' })
    : btn(s.cancel, { variant: 'outline', attrs: 'data-uix-style="button.outline" tabindex="-1"' })
      + btn(s.confirm, { variant: look.tone === 'danger' ? 'danger' : 'primary', attrs: `data-uix-style="button.${look.tone === 'danger' ? 'danger' : 'primary'}" tabindex="-1"` });
  return `<figure style="margin:0;display:flex;flex-direction:column;gap:8px;align-items:center">
    <div class="pg-demo-surface" style="position:relative;padding:24px;min-width:${width + 48}px">
      <div class="uix-modal-backdrop" data-uix-style="modal.scrim" style="animation:none"></div>
      <section class="uix-modal" style="position:relative;animation:none;margin:0 auto;width:${width}px" data-uix-style="card" aria-label="${esc(s.title)}">
        <header class="uix-modal__titlebar">${icon(look.icon, { size: 18 })}<h3 class="uix-modal__title">${esc(s.title)}</h3>${btn('', { variant: 'ghost', size: 'sm', iconName: 'x', attrs: 'data-uix-style="button.close" aria-label="Close" tabindex="-1"' })}</header>
        <div class="uix-modal__body" data-uix-style="label.muted">${bodyHtml(s.text)}</div>
        <footer class="uix-modal__footer">${buttons}</footer>
      </section>
    </div>
    <figcaption class="pg-note">${esc(s.note)} Width ${width} px.</figcaption>
  </figure>`;
}

export function mainMenuConfirmSection() {
  return section('Main-menu confirmation (UixMainMenuConfirm / UixModalContent)',
    'Run 2 item m1 (ReplaceMainMenuConfirm, only with BetterMods and the main-menu rework on; needs the BetterUIX runtime on the menu, else vanilla\'s dialog). '
    + 'Vanilla\'s GuiScreenConfirmAction (world delete / backup / repair / upgrade, coremod warning, external link, game update, join via link, restart, '
    + 'server-entry and Vintagehosting deletes) as the library\'s modal card: modal.scrim over the whole window (sidebar included), card at elevation 4 '
    + 'centred a little above the middle, title bar with icon (alert, external link for the link question, trash for deletes) and close button, the vanilla '
    + 'VTML text in label.muted (links bettermods.link), footer Cancel (button.outline) / Confirm (button.primary; button.danger only for destructive answers, D8). '
    + 'Width: the small preset (360) for a short question (at most 100 characters, no word over 32), else the default (480); a text taller than the window scrolls. '
    + 'Escape, the close button and Cancel answer no; Cancel has the focus, like vanilla. Static snapshots: in game it fades in like the in-game modal.',
    `<div class="pg-row" style="align-items:flex-start;flex-wrap:wrap;gap:24px">${SAMPLES.map(card).join('')}</div>`);
}
