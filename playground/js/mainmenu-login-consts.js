// Main menu account screens restyled by BetterUIX (run 2 item m4, built in C#: BetterUIX.Controls/Vanilla/UixLoginScreen.cs +
// BetterUIX/Vanilla/MainMenu/LoginScreens, key ReplaceMainMenuLoginUpdate). Vanilla: GuiScreenLogin (composer "mainmenu-login": e-mail,
// password or TOTP code, Forgot Password?, Login, Quit, status line) and GuiScreenGetUpdate ("mainmenu-confirmaction": "Download in
// progress", status text, Cancel), recomposed as a card.raised card over the login background image (assets/betteruix/textures/gui/
// mainmenu/login-background.png, cover-fitted to the window). Buttons: the home screen's ornate menu buttons (button.ornate.adventure,
// Md 44): Login across the card, then Forgot Password? (left half) and Quit (right half); the status line sits below them and the card
// grows over it only while it has text. The login card sits leftInset from the left, downShift below the vertical centre, kept
// edgeMargin inside the window; the update card stays centred. Main-menu screens are exempt from the showcase demo (STYLE-GUIDE
// App. A D16); this block only mirrors the C# geometry.
//
// SYNC: each flat `export const` block mirrors one C# constant block (keys = the C# names in camelCase):
//   LOGIN_SCREEN -> UixLoginScreenLayout (card geometry of both screens; Login / Update compute the card-relative rects,
//                   LoginCardPosition the card's place, CoverRect the background)

/** Card geometry (GUI units). cardWidth = the modal M preset (App. A D17); buttonGap = the home column's ornate button gap. */
export const LOGIN_SCREEN = {
  cardWidth: 480,
  padding: 20,
  rowGap: 12,
  labelGap: 4,
  fieldHeight: 34,
  totpFieldWidth: 160,
  buttonGap: 10,
  statusMaxHeight: 100,
  updateStatusHeight: 66,
  leftInset: 64,
  downShift: 40,
  edgeMargin: 16,
};
