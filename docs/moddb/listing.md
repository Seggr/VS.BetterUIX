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
| Version | 1.0.0 |
| Side | Client |
| Dependencies | BetterMods 1.2.7 or newer (`"bettermods": "1.2.7"` in `modinfo.json`). Mention it in the first line of any changelog too: the game does not load BetterUIX without it. |
| Tags | see below |
| Homepage / Wiki / Issues / Source / Donate | **Source**: `https://github.com/Seggr/VS.BetterUIX`. **Issues**: `https://github.com/Seggr/VS.BetterUIX/issues` (enabled on the repo; the description points bug reports at "the Issues tab, where linked"). Leave the rest empty rather than pointing them at placeholders. |
| Logo | `logo-480x320.png` in this folder (from `make-logo.ps1`; a 480x480 and `-plain` variants sit beside it), uploaded as a screenshot and selected as the logo |
| License | 0BSD. The mod DB has no licence field; the description ends with a License section, and every release zip carries `LICENSE` and `THIRD-PARTY-NOTICES.md` (`.github/scripts/package.sh`). |

Suggested **tags** (use whichever of these the DB's tag list offers): `GUI`, `QoL`, `Client-side`,
`Utility`, `Library` (for the modder API). Avoid tags that imply gameplay or server content.

**Changelogs** belong to each release in the **Files** tab (one per uploaded zip), not in the
description. Tag each release with the game versions it supports: `modinfo.json` declares 1.22.0 as
the minimum, CI builds and tests against **1.22.7**, and the build refuses any non-1.22 game.

## Screenshots

**None exist yet.** `description.html` already links each one at its final address on `main`:

`https://raw.githubusercontent.com/Seggr/VS.BetterUIX/main/docs/moddb/screenshots/<file>`

so once the files below are committed to `docs/moddb/screenshots/` and pushed, the page shows them with
no editing. Until then the figures show as broken images - **push the screenshots before pasting**.
Uploading them to the DB as well is still worthwhile: they fill the gallery at the top of the page, and
the logo has to be one of the uploads. The DB takes up to 12; keep each under 2 MB and 1920x1080 px.
**Keep the files at these paths on `main`** - renaming or deleting one breaks its image on the mod page.

| File | Where in `description.html` | What to capture (the caption in quotes) |
|---|---|---|
| `../logo-480x320.png` | - (select as **logo**) | Already made: `docs/moddb/logo-480x320.png` (not in `screenshots/`; the DB wants 480x480 or 480x320). Not linked from the description. |
| `01-main-menu.png` | default pane, under "Pick a section" (hero) | The home screen in Ash & Blood: new title, grouped buttons, the movie credits rolling on the right. "The themed main menu: new title, grouped menu buttons and the game's credits rolling on the right" |
| `02-worlds.png` | Main menu | The Worlds window with several singleplayer worlds, one selected, a status badge or two visible, the search box and sort. "The Worlds window: singleplayer and multiplayer in one place, with search, sort and status badges" |
| `03-inventory.png` | In-game windows and the pause menu, first | Inventory and crafting open beside the character window, the stats drawer out and the environment strip showing. "Inventory and crafting beside the character window, with its stats drawer and environment strip" |
| `04-settings.png` | In-game windows and the pause menu, before the Settings bullet | The settings window with a word typed into the search box, so the page list and matching grouped rows show. "The settings window: a page list, one search box across every setting, grouped rows" |
| `05-pause-menu.png` | In-game windows and the pause menu, last | The pause menu over a world. "The pause menu over a dimmed world" |
| `06-hud.png` | HUD and the global restyle, first | Bottom of the screen in survival: hotbar, health and satiety bars, the nutrition bar under satiety with several food groups partly filled. "The HUD: themed hotbar and stat bars, the nutrition bar under the satiety bar" |
| `07-themes.png` | Themes | One window (e.g. a chest or the handbook) in Ash & Blood, Ember & Ash and Default (dark), side by side or stacked as three crops of one size. "One window in Ash & Blood, Ember & Ash and Default (dark)" |
| `08-uixcompat.png` | Mod compatibility (yield mode) | The chat after `.uixcompat`, ideally with another UI mod installed so at least one line reads "yielded to ...". "`.uixcompat` in chat: one line per feature - applied, yielded to another mod (with the reason), no-op or disabled" |
| `09-showcase.png` | The showcase | The showcase (Ctrl+Shift+U) on a busy view such as Forms or Buttons. "The in-game showcase: every control in the active theme" |
| `10-playground.png` | Style classes and the playground | The design playground in a browser with the theme editor open, or the Style export panel showing an element's state previews. "The design playground in a browser: the theme editor and the style exporter's preview of each state" |

**Upload order** - 11 files: the logo first (then select it as the logo), then `01` to `10`,
so the gallery opens on the hero shot. One slot stays free.

Take them at a GUI scale where text is easy to read, crop to the feature with a little room around it
(no upscaling), and use the default theme (Ash & Blood) everywhere except `07`.

**BetterUIX has no `modicon.png` yet** (`package.sh` includes one only when present), so its row in the
Mods screen shows the game's generic icon. A proper `modicon.png` would also make a better logo.

### Optional - add later

Each new figure costs about 550 bytes (copy an existing one); the file has plenty of room (see below).

| Shot | What to capture | Section in `description.html` |
|---|---|---|
| World editing | Create New World inside the Worlds window, settings search in use; or Customize Playstyle as a dialog over it | "Main menu" |
| Multiplayer | The Worlds window's server side: your servers, Direct connect and the public list with details | "Main menu" |
| Trader | The trader window: tabs inside, price tags on the trade slots | "In-game windows and the pause menu" |
| NPC dialogue | The portrait column and numbered answers | "In-game windows and the pause menu" |
| Handbook | Handbook search with the result count and category tabs | "In-game windows and the pause menu" |
| Loading screen | A world loading in the themed loading screen | "Main menu" |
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
- **Size:** the file is **45,032 bytes with LF** and **45,342 bytes with CRLF** line endings (the
  working tree is CRLF per `.gitattributes`). The hard limit is 65,535 bytes, so about 20 KB is left;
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
