# BetterMods' remaining windows

Approved by the user on 2026-12-24, except picture 43. The pictures are the approved mock-ups (theme Ash & Blood), not screenshots of the game.
The playground shows the same sheets as the mirror of the shipped look: Interfaces view, "BetterMods' other windows"
(`playground/js/views/mainmenu-bettermods-windows.js`) for pictures 01 to 19 and "BetterMods dialogs in a world"
(`playground/js/views/ingame-bettermods.js`) for pictures 20 to 43.

| Picture | Shows | Config key (`ModConfig/betteruix-vanilla.json`) |
|---|---|---|
| 01 - 05 | License window on the main menu: states, low window, languages, stacked over another window | `RestyleBetterModsLicense` |
| 06 | License dialog in a world | `RestyleBetterModsLicenseDialog` |
| 07, 08 | Install queue | `RestyleBetterModsInstallQueue` |
| 09 | Log | `RestyleBetterModsLog` |
| 10 | Progress | `RestyleBetterModsProgress` |
| 11 | Notifications of the main menu | `RestyleBetterModsToasts` |
| 12 | "Open mod page" dialog in a world | `RestyleBetterModsOpenPageDialog` |
| 13 | Performance dialog in a world | `RestyleBetterModsPerformanceDialog` |
| 14 | Config editor rows on the main menu | `RestyleBetterModsScreen` |
| 15 | The four questions and the row menu | `RestyleBetterModsScreen` |
| 16 | Optional additions | see the choices |
| 17 - 19 | License window at GUI scale 0.5, 1.25 and 2 | |
| 20 - 27 | Mod Profiles in a world: native layout, row states, notices, long names, version menu, rename panel, empty filter | `RestyleBetterModsProfilesDialog` |
| 28, 29 | Mod Profiles in a world: classic layout | `RestyleBetterModsProfilesDialog` |
| 30 - 34 | Mod browser in a world | `RestyleBetterModsBrowserDialog` |
| 35 - 37 | Config editor in a world | `RestyleBetterModsConfigDialog` |
| 38 - 42 | Mod Profiles in German and Russian, at GUI scale 1.25 and 2, in the smallest window | `RestyleBetterModsProfilesDialog` |
| 43 (**not approved yet**) | Mod Profiles in a world, classic layout in a low window: an empty filter without the icon | `RestyleBetterModsProfilesDialog` |

## Choices for pictures 01 to 19

- License, queue and log get the header of picture 16: icon, line and X. The X does what Escape does. Progress gets none.
- Config editor rows: the larger switch, and the tall slider with the value on the bar.
- Notifications: the look under the mouse yes, the extra icon of picture 16 no.
- Questions: icon and tone as in picture 15. Purge has the danger button, the other three a yellow icon. They are
  recognised by BetterMods' own language entries, in every language, never by their English text; BetterMods versions after
  1.2.18 give them an id, which then decides.
- Small error text is a lighter red (danger mixed with 30 % white, at least 4.5:1), also in the BetterMods popups that were
  themed before.
- Log: "Copy error" is the primary button; the colours of the lines and the monospace font stay.
- Row menu: icons for copying the Steam options and for purging versions.

## Choices for pictures 20 to 42

- The viewed profile gets the accent bar (picture 23, "Variant"), in a world and in the main menu's profile list.
- A filter without a match says "No mods match ..." in the list (picture 27, right side).
- Primary buttons: Apply Profile, Queue install, Save.
- The "Queued" line over the note (picture 34) is BetterMods' own fault and is fixed there, not here. The restyle does not depend on
  the note.
- The weak hover of drop-down options is not part of this work.

## Corrections to the pictures

- Picture 15 leaves out the second form of the purge question, "Uninstall ...?", which BetterMods asks when no copy of the
  mod would be left. It looks the same as Purge. The playground sheet shows both.
- Pictures 01 - 05 say that license texts are never translated. That is wrong: BetterMods shows a translated text when the
  mod has one. The playground caption is corrected.
- Picture 16 shows a notification icon that was not chosen, and picture 14 also shows the smaller switch and the thin
  slider that were not chosen.
- Where BetterMods' own drawing decides, the game differs: notifications have no drop shadow, a slider's value moves to the
  right of the thumb while the bar is too short for it, and a title that is too long ends in an ellipsis.
- Pictures 20 to 42, where the game differs because BetterMods or the game draws the part: the rename field has the game's own focus
  highlight, not a ring; the rows of the mod browser keep BetterMods' faint dark plate under ours, as on the main menu; classic
  cards have badges for the type and for "Core" only, the rest is in the note, the marker and the buttons.
- The chosen entry of the version menu has the same highlight as the drop-down lists on the main menu (primary at 25 %), a little
  stronger than in picture 25.
- Picture 29, lower part: newer BetterMods lowers the classic list until the dialog fits the window, so its edges are no longer cut.
