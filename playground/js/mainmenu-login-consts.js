// Main menu account screens restyled by BetterUIX (run 2 item m4, built in C#: BetterUIX.Controls/Vanilla/UixLoginScreen.cs +
// BetterUIX/Vanilla/MainMenu/LoginScreens, key ReplaceMainMenuLoginUpdate). Vanilla: GuiScreenLogin (composer "mainmenu-login": e-mail,
// password or TOTP code, Forgot Password?, Login, Quit, status line) and GuiScreenGetUpdate ("mainmenu-confirmaction": "Download in
// progress", status text, Cancel), recomposed as a card.raised card over the login background art (assets/betteruix/textures/gui/
// mainmenu/login-background.png, artWidth x artHeight, opaque) drawn at the home screen's logo rect (UixMainMenuScreenLayout.LogoRect:
// the whole canvas fit to the window, centred, never cropped) on the mainmenu.login.background fill (the art's edge colour #2f2824)
// over the rest of the window. Buttons: the home screen's ornate menu buttons (button.ornate.adventure, Md 44): Login across the card,
// then Forgot Password? (left half) and Quit (right half); the status line sits below them and the card grows over it only while it
// has text. The login card's top-left sits at artLeft x art width / artTop x art height from the art rect's top-left, kept edgeMargin
// inside the window; the update card stays centred. Main-menu screens are exempt from the showcase demo (STYLE-GUIDE App. A D16);
// this block only mirrors the C# geometry.
//
// SYNC: each flat `export const` block mirrors one C# constant block (keys = the C# names in camelCase):
//   LOGIN_SCREEN -> UixLoginScreenLayout (card geometry of both screens; Login / Update compute the card-relative rects,
//                   LoginCardPosition the card's place, ArtRect the background art)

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
  artWidth: 2322,
  artHeight: 1187,
  artLeft: 0.035,
  artTop: 0.493,
  edgeMargin: 16,
};
