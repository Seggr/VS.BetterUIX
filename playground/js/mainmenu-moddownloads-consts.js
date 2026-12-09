// Vanilla's mod download screen restyled by BetterUIX (main menu run 2, built in C#: BetterUIX.Controls/Vanilla/UixModDownloads.cs +
// BetterUIX/Vanilla/MainMenu/ModDownloads, key ReplaceMainMenuModDownloads). Vanilla: GuiScreenDownloadMods (the mods a server
// needs, missing mod dependencies, a vintagestorymodinstall:// link), composers "mainmenu-downloadmods" (disclaimer) and
// "downloadmods" (install list). Two cards over the home layer, built only from existing looks (card, modal title bar, button.close,
// label / label.muted / label.danger, alert.warning / alert.danger, card.raised rows, progress.track + progress.bar.*, button.*).
//
// SYNC: the flat `export const` block mirrors one C# constant block (keys = the C# names in camelCase):
//   MOD_DOWNLOADS -> UixModDownloadsLayout

/**
 * Card and row geometry (GUI units). Disclaimer card: the M preset (480), title bar, request text + vanilla's disclaimer (at least
 * bodyMinHeight: a ModDB error replaces it), footer Cancel | Download mods. Install card: the L preset (640), title bar, the retraction
 * alert (when a release was retracted), the scrolling list of rows (rowGap apart, at least one row tall), footer Cancel | Install
 * Anyways, Join Server / Continue. Row: mod id over version (nameColumnWidth), then the ModDB error line (if any) and the status line,
 * and the progress bar along the bottom; rowHeight = 2 * rowPaddingY + 2 * lineHeight + progressGap + progressHeight.
 */
export const MOD_DOWNLOADS = {
  disclaimerWidth: 480,
  listWidth: 640,
  padding: 20,
  blockGap: 12,
  bodyMinHeight: 72,
  rowGap: 8,
  rowPaddingX: 12,
  rowPaddingY: 10,
  lineHeight: 22,
  progressGap: 4,
  nameColumnWidth: 200,
  columnGap: 12,
  progressHeight: 8,
  rowHeight: 76,
  listMinHeight: 76,
};
