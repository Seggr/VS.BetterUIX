// Main menu account screens restyled by BetterUIX (run 2 item m4, built in C#: BetterUIX.Controls/Vanilla/UixLoginScreen.cs +
// BetterUIX/Vanilla/MainMenu/LoginScreens, key ReplaceMainMenuLoginUpdate). Vanilla: GuiScreenLogin (composer "mainmenu-login": e-mail,
// password or TOTP code, Forgot Password?, Login, Quit, status line) and GuiScreenGetUpdate ("mainmenu-confirmaction": "Download in
// progress", status text, Cancel), recomposed as a card.raised card over the menu background under mainmenu.home.scrim. Main-menu
// screens are exempt from the showcase demo (STYLE-GUIDE App. A D16); this block only mirrors the C# geometry.
//
// SYNC: each flat `export const` block mirrors one C# constant block (keys = the C# names in camelCase):
//   LOGIN_SCREEN -> UixLoginScreenLayout (card geometry of both screens; Login / Update compute the card-relative rects)

/** Card geometry (GUI units). top = vanilla's form top under its title logo; cardWidth = the modal M preset (App. A D17). */
export const LOGIN_SCREEN = {
  top: 160,
  cardWidth: 480,
  padding: 20,
  rowGap: 12,
  labelGap: 4,
  fieldHeight: 34,
  totpFieldWidth: 160,
  statusHeight: 44,
  updateStatusHeight: 66,
};
