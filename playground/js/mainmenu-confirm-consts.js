// Main-menu confirmation (run 2 item m1, key ReplaceMainMenuConfirm; built in C#: BetterUIX.Controls/Vanilla/UixMainMenuConfirm.cs +
// BetterUIX/Vanilla/MainMenu/ConfirmScreen). Vanilla's GuiScreenConfirmAction (world delete / backup / repair / upgrade, coremod
// warning, external link, game update, join via link, restart, server-entry and Vintagehosting deletes) as the library's modal card
// over the menu: modal.scrim over the whole window, card at elevation 4, title bar with icon and close button, body in label.muted
// (VTML links in bettermods.link), footer Cancel (button.outline) / Confirm (button.primary, button.danger for destructive answers, D8).
//
// SYNC: each flat `export const` block mirrors one C# constant block (keys = the C# names in camelCase):
//   MAIN_MENU_CONFIRM             -> UixMainMenuConfirm consts (SmallTextMaxChars, SmallWordMaxChars, MinBodyHeight)
//   MAIN_MENU_CONFIRM_DESTRUCTIVE -> UixMainMenuConfirm.DestructiveHandlers (handler "type.method" -> icon name)
// The functions below are ports: confirmPlainText -> UixMainMenuConfirm.PlainText, confirmPreferredWidth -> PreferredWidth,
// confirmClassify -> Classify, confirmMaxBodyHeight -> MaxBodyHeight. MODAL_LAYOUT mirrors the UixModalLayout values they use.

export const MAIN_MENU_CONFIRM = {
  smallTextMaxChars: 100,
  smallWordMaxChars: 32,
  minBodyHeight: 24,
};

export const MAIN_MENU_CONFIRM_DESTRUCTIVE = {
  'Vintagestory.Client.GuiScreenSingleplayerModify.OnDidConfirmDelete': 'trash',
  'Vintagestory.Client.GuiScreenMultiplayerModify.OnDidConfirmDelete': 'trash',
  'Vintagestory.Client.GuiScreenServerDashboard.OnDidConfirmDelete': 'trash',
  'Vintagestory.Client.GuiScreenServerDashboard.OnDidConfirmDeleteAll': 'trash',
  'Vintagestory.Client.GuiScreenServerDashboard.OnDidConfirmKillServer': 'alert-triangle',
};

/** UixModalLayout values the confirmation uses (D17 presets, paddings, screen margin). */
export const MODAL_LAYOUT = {
  smallWidth: 360,
  defaultWidth: 480,
  bodyPadding: 20,
  screenMargin: 16,
};

/** UixMainMenuConfirm.OpenUrlSubcode: the composer sub-code of vanilla's "open external link" question. */
export const OPEN_URL_SUBCODE = 'openurl';

const ENTITIES = [['&lt;', '<'], ['&gt;', '>'], ['&quot;', '"'], ['&apos;', "'"], ['&nbsp;', ' '], ['&amp;', '&']];

/** UixMainMenuConfirm.PlainText: <br> -> line break, other tags dropped, a few entities decoded; an unclosed '<' stays. */
export function confirmPlainText(vtml) {
  if (!vtml) return '';
  let out = '';
  let i = 0;
  while (i < vtml.length) {
    const ch = vtml[i];
    if (ch === '<') {
      const end = vtml.indexOf('>', i + 1);
      if (end < 0) { out += vtml.slice(i); break; }
      const tag = vtml.slice(i + 1, end).trim().replace(/\/+$/, '').trim();
      if (tag.toLowerCase() === 'br') out += '\n';
      i = end + 1;
      continue;
    }
    if (ch === '&') {
      const hit = ENTITIES.find(([name]) => vtml.startsWith(name, i));
      if (hit) { out += hit[1]; i += hit[0].length; continue; }
    }
    out += ch;
    i++;
  }
  return out;
}

/** UixMainMenuConfirm.PreferredWidth: the small preset for a short question without long words, else the default one (D17). */
export function confirmPreferredWidth(vtml) {
  const text = confirmPlainText(vtml).trim();
  if (text.length > MAIN_MENU_CONFIRM.smallTextMaxChars) return MODAL_LAYOUT.defaultWidth;
  let word = 0;
  for (const ch of text) {
    word = /\s/.test(ch) ? 0 : word + 1;
    if (word > MAIN_MENU_CONFIRM.smallWordMaxChars) return MODAL_LAYOUT.defaultWidth;
  }
  return MODAL_LAYOUT.smallWidth;
}

/** UixMainMenuConfirm.Classify: { tone: 'danger' | 'normal', icon } from the answer handler (and the composer sub-code). */
export function confirmClassify(handlerType, handlerMethod, subcode) {
  const icon = handlerType && handlerMethod ? MAIN_MENU_CONFIRM_DESTRUCTIVE[`${handlerType}.${handlerMethod}`] : undefined;
  if (icon) return { tone: 'danger', icon };
  return { tone: 'normal', icon: subcode === OPEN_URL_SUBCODE ? 'external-link' : 'alert-triangle' };
}

/** UixMainMenuConfirm.MaxBodyHeight: screen minus margins, title bar, body paddings and footer (button + bottom padding), floor 24. */
export function confirmMaxBodyHeight(screenHeight, titleBarHeight, buttonHeight) {
  const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
  const screen = Math.max(0, fin(screenHeight) - 2 * MODAL_LAYOUT.screenMargin);
  const chrome = fin(titleBarHeight) + 2 * MODAL_LAYOUT.bodyPadding + fin(buttonHeight) + MODAL_LAYOUT.bodyPadding;
  return Math.max(MAIN_MENU_CONFIRM.minBodyHeight, screen - chrome);
}
