# BetterUIX - mod DB publishing kit

Everything needed to fill in the BetterUIX page on mods.vintagestory.at. The page body is
`description.html` in this folder.

## Summary (required, max 100 characters)

Shown on listing cards and link previews, not on the page itself. Pick one:

| # | Summary | Chars |
|---|---|---|
| 1 | `A dark, worn look for the whole UI: main menu, windows, HUD. Every change has its own switch.` | 93 |
| 2 | `Themed main menu, in-game windows and HUD in a gritty survival look. Steps aside for other UI mods.` | 99 |
| 3 | `Replaces the vanilla UI with a dark-fantasy theme: menus, windows and HUD. Client-side.` | 87 |
| 4 | `Gritty themed main menu, windows and HUD, three live-switchable themes and a modder API.` | 88 |

Recommendation: **2** - it says what the player gets and answers the first question UI-mod users ask
(does it fight my other mods?). **1** leads with the per-window switches, **4** with themes and the API.

## Fields

| Field | Value |
|---|---|
| Name | BetterUIX |
| Mod id | `betteruix` (must match `BetterUIX/modinfo.json`) |
| Version | 1.0.13 |
| Side | Client |
| Dependencies | BetterMods 1.2.9 or newer (`"bettermods": "1.2.9"` in `modinfo.json`; 1.2.9 is the first that reads the early-load declaration from `custom.betterMods`, the only place the DB's modinfo validator accepts it). Mention it in the first line of any changelog too: the game does not load BetterUIX without it. |
| Tags | see below |
| Homepage / Wiki / Issues / Source / Donate | **Source**: `https://github.com/Seggr/VS.BetterUIX`. **Issues**: `https://github.com/Seggr/VS.BetterUIX/issues` (enabled on the repo; the description points bug reports at "the Issues tab, where linked"). Leave the rest empty rather than pointing them at placeholders. |
| Logo | Live: `logo-480x320-showcase.png` in this folder (not built by `make-logo.ps1` and not committed). `make-logo.ps1` builds `logo-480x320.png` plus a 480x480 and `-plain` variants beside it |
| License | 0BSD. The mod DB has no licence field; the description ends with a License section, and every release zip carries `LICENSE` and `THIRD-PARTY-NOTICES.md` (`.github/scripts/package.sh`). |

Suggested **tags** (use whichever of these the DB's tag list offers): `GUI`, `QoL`, `Client-side`,
`Utility`, `Library` (for the modder API). Avoid tags that imply gameplay or server content.

**Changelogs** belong to each release in the **Files** tab (one per uploaded zip), not in the
description. Tag each release with the game versions it supports: `modinfo.json` declares 1.22.0 as
the minimum, CI builds and packages against that same **1.22.0**, local builds and tests (`build.ps1`, `test.ps1`)
use the **1.22.8** install by default, and the build refuses any non-1.22 game.

## Screenshots

The twelve files in `docs/moddb/screenshots/` are built by `make-screenshots.ps1` from the raw captures in
`screenshots-src/` (git-ignored; keep them locally to rebuild). Each entry in the script names the
capture, the output file, the crop (the window plus a few pixels of world around its corners), the
longest side (1920 px, never upscaled) and the format: JPG (quality 86-90) for everything with the
world behind it - the translucent windows make PNG three to four times bigger - and PNG for the small
flat theme-setting crop. Rerun it after changing a capture or a crop:

```powershell
pwsh -File docs/moddb/make-screenshots.ps1            # add -Compare to see what the other format would weigh
```

`description.html` links each one at its final address on `main`:

`https://raw.githubusercontent.com/Seggr/VS.BetterUIX/main/docs/moddb/screenshots/<file>`

so once `docs/moddb/screenshots/` is committed and pushed, the page shows them with no editing. Until
then the figures show as broken images - **push the screenshots before pasting**. Uploading them to the
DB as well is still worthwhile: they fill the gallery at the top of the page, and the logo has to be one
of the uploads. The DB takes up to 12; keep each under 2 MB and 1920x1080 px (all of these are; the
largest is 434 KB, the twelve together about 1.7 MB). **Keep the files at these paths on `main`** -
renaming or deleting one breaks its image on the mod page.

| Upload | File | Size | Where in `description.html` | Caption |
|---|---|---|---|---|
| 1 | `../logo-480x320-showcase.png` | 480x320 | - (select as **logo**) | The live logo (not in `screenshots/`, not committed; `make-logo.ps1` builds only `logo-480x320.png` and the other variants). Shown as the page's logo and preview image, not in the gallery strip. Not linked from the description. |
| 2 | `01-main-menu.jpg` | 1920x951, 434 KB | default pane, under "Pick a section" (hero) | "The themed main menu: grouped menu buttons on the left, the game's credits rolling on the right" |
| 3 | `02-worlds.jpg` | 1249x945, 111 KB | Main menu, before the Worlds bullet | "The Worlds window: singleplayer and multiplayer tabs, search, sort and a badge on every world" |
| 4 | `03-loading.jpg` | 1560x687, 190 KB | Main menu, last | "The themed loading screen while a world loads" |
| 5 | `04-creative-inventory.jpg` | 1347x769, 230 KB | In-game windows and the pause menu, first | "The creative inventory: category tabs inside the window, themed search with a result count" |
| 6 | `05-handbook.jpg` | 1019x885, 104 KB | In-game windows and the pause menu, before the Handbook bullet | "The survival handbook: category tabs, search with a filter and the result count" |
| 7 | `06-commands-handbook.jpg` | 1025x891, 70 KB | In-game windows and the pause menu, after `05` | "The command handbook, built the same way: server and client commands as tabs" |
| 8 | `07-settings.jpg` | 1321x1033, 120 KB | In-game windows and the pause menu, before the Settings bullet | "The settings window: a page list, one search box across every setting, grouped rows with themed sliders and switches" |
| 9 | `08-hud.jpg` | 1367x357, 96 KB | HUD and the global restyle, first | "The HUD: themed hotbar and stat bars, with the nutrition bar's food groups on hover" |
| 10 | `09-theme-setting.png` | 1012x120, 33 KB | Themes, first | "The theme picker under Settings > Interface, in the BetterUIX group" |
| 11 | `10-showcase.jpg` | 1249x891, 154 KB | The showcase | "The in-game showcase on its Feedback page: callouts, toasts, the modder API demos and progress bars" |
| 12 | `11-login.jpg` | 1920x1080, 137 KB | Main menu, after the "Everything else on the menu" bullet (which names the login screen) | "The login screen: a themed card with the e-mail and password fields and the Login, Forgot Password? and Quit buttons" |
| - | `12-font-weight.jpg` | 1287x417, 56 KB | Themes, last, after the Alegreya Sans font bullet | "The font weight picker under Settings > Interface: each option, Thin to Black, drawn in its own weight" |

**Upload order** - 12 files as numbered above (the live page, checked 2026-12-11): the logo first (then
select it as the logo), then `01` to `11` in file order, so the gallery opens on the hero shot and
`11-login.jpg` comes last. `12-font-weight.jpg` is description-only: it needs pushing, not uploading.

New captures: a GUI scale where text is easy to read, the default theme (Ash & Blood), windows
captured whole with a little world around them; add an entry to `make-screenshots.ps1` and a figure to
`description.html` (copy an existing one).

**BetterUIX has no `modicon.png` yet** (`package.sh` includes one only when present), so its row in the
Mods screen shows the game's generic icon. A proper `modicon.png` would also make a better logo.

### Optional - add later

Each new figure costs about 550 bytes (copy an existing one); the file has plenty of room (see below).
The gallery has no upload slot left, but a figure in the description only needs its file pushed to
`screenshots/`, not uploaded.

The first five had figures in the description before the captures existed; those figures were removed
rather than left as broken images.

| Shot | What to capture (suggested caption in quotes) | Section in `description.html` |
|---|---|---|
| Inventory and character | Inventory and crafting beside the character window, the stats drawer out and the environment strip showing. "Inventory and crafting beside the character window, with its stats drawer and environment strip" | "In-game windows and the pause menu", first |
| Pause menu | The pause menu over a world. "The pause menu over a dimmed world" | "In-game windows and the pause menu", last |
| Themes side by side | One window (e.g. a chest or the handbook) in Ash & Blood, Ember & Ash and Default (dark), as three crops of one size. "One window in Ash & Blood, Ember & Ash and Default (dark)" | "Themes" |
| `.uixcompat` | The chat after `.uixcompat`, ideally with another UI mod installed so a line reads "yielded to ...". "`.uixcompat` in chat: one line per feature - applied, yielded to another mod (with the reason), no-op or disabled" | "Mod compatibility (yield mode)", after the Known overlaps list |
| Playground | The design playground in a browser with the theme editor open, or the Style export panel's state previews. "The design playground in a browser: the theme editor and the style exporter's preview of each state" | "Style classes and the playground" |
| World editing | Create New World inside the Worlds window, settings search in use; or Customize Playstyle as a dialog over it | "Main menu" |
| Multiplayer | The Worlds window's server side: your servers, Direct connect and the public list with details | "Main menu" |
| Trader | The trader window: tabs inside, price tags on the trade slots | "In-game windows and the pause menu" |
| NPC dialogue | The portrait column and numbered answers | "In-game windows and the pause menu" |
| BetterMods' Mods screen | The Mods screen with BetterUIX's restyle | "Main menu" or "Features" |
| Global restyle | Another mod's window with themed scrollbars, buttons and inputs | "HUD and the global restyle" |
| Toast and modal | A toast and a modal shown through the modder API (the showcase has demos) | "For modders: the API" |

## Previewing

```powershell
pwsh -File docs/moddb/preview.ps1 -Open               # writes docs/moddb/preview.html and opens it
pwsh -File docs/moddb/preview.ps1 -LocalShots -Open   # images from docs/moddb/screenshots/ before they are pushed
```

`preview.html` wraps the description in the mod DB's background, font, 960px column and spoiler
behaviour (click toggles `expanded`, nothing else). It is git-ignored (`docs/moddb/.gitignore`) and is
never what you paste. `-LocalShots` warns for each screenshot that is not there yet.

## Pasting the description

1. Push `main` to GitHub first, so every image the description links to is there.
2. Upload the screenshots to the mod's edit page (the **Screenshots** section), logo first, and
   select the logo. These feed the gallery and the logo; the description does not depend on them.
3. On the edit page, switch the description editor to its **source code** view (the `<>` /
   "Source code" button in the editor toolbar).
4. Select everything in the source view, delete it, paste the whole of `description.html`, and switch
   back to the normal view to check that the images load. The spoilers save collapsed, which is
   intended. Never paste an image as a `data:` URI - it counts against the 65,535-byte limit.
5. Fill in the **Summary** (one of the options above) and the link fields, then **Save**.
6. Open the public page and check: the callout box at the top, every image showing, each section
   on the left opening in the right-hand pane, the nested "Every switch" and "Example" spoilers, and the
   tables and code blocks readable.

Notes for later edits:

- The layout is BetterMods' "spoilers as left navigation": a two-column grid whose spoilers use
  `display: contents`, so each toggle sits in the left column and its text in the shared right-hand
  area (`grid-area: 2 / 2 / 22`). The grid has 20 auto rows: **at most 20 sections**; there are 15.
  A section lower in the list covers the ones above it when both are open - the orange note says so.
- The editor strips `<script>`, `<style>` blocks, `<link>`, forms, `on*` attributes and most embeds.
  Keep styling inline, as the file does, and use only the markup it already uses.
- **Do not add HTML comments** - the site turns them into visible text.
- **Size:** the file is **54,154 bytes with LF** and **54,485 bytes with CRLF** line endings (the
  working tree is CRLF per `.gitattributes`). The hard limit is 65,535 bytes, so about 11 KB is left;
  stay under 62 KB. Measure the byte count (not characters) after every edit, in both line endings.
- Inline `<code>` of 20 characters or fewer leaves out `overflow-wrap: anywhere;`; keep it on longer
  ones. Write styles as `name: value;` with the spaces - the editor re-serialises them that way.
- If the editor rewrites something on save, edit `description.html` here to match so the next paste
  does not undo it.
- Keep the page in step with the code: the switch table under "Settings and switches" lists every key
  of `UixVanillaUiConfig` (registry: `docs/STYLE-GUIDE.md` section 13.3), and "Mod compatibility" names
  the default `IncompatibleMods` / `HotbarIncompatibleMods` lists (`UixCompatFeatures.DefaultIncompatibleMods`,
  `UixVanillaUiConfig.DefaultHotbarIncompatibleMods`). A new key or default needs a line here.

What the page leaves out on purpose: the per-window feature ids (only two examples; `.uixcompat`
lists them), the yield rules' implementation details (priorities, runtime gates), main-menu layout
numbers, and the full style-class list (linked to the style guide). The animated menu background is
described as bring-your-own: no bundled background file is in the repo today, so a missing file falls
back to vanilla's background. If a bundled default ships, add "BetterUIX ships a default; " to that
bullet.

## Publishing a release

The GitHub Release is built by `.github/workflows/release.yml`; the mod DB upload is manual (the DB
has no upload API).

1. Bump `"version"` in `BetterUIX/modinfo.json` and `<Version>` in `BetterUIX/BetterUIX.csproj` (they
   must match), and `dependencies.game` if the target game version changed.
2. Commit it on `main` and tag that commit `vX.Y.Z`, matching the new version exactly.
3. Push `main`, then the tag: `git push origin main`, `git push origin vX.Y.Z`.
4. Wait for the **Release** workflow; it attaches `betteruix_X.Y.Z.zip` to a new GitHub Release.
5. On the mod page's add-release form, upload the zip, tick the supported game versions, paste the
   release notes as the changelog, and save. The DB reads the version from the zip and refuses one it
   already has.
6. If the version appears on the page (the second badge at the top of `description.html`), update it
   and paste the description again.
