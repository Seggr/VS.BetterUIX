# Adding the Chinese fonts

BetterUIX has fonts for Simplified and Traditional Chinese ready, but does not ship them. This page says why, what happens without
them, and how to add them.

## Decision (2026-12-20)

The two fonts are 36 MB (about 22 MB zipped); the whole mod without them is a 10 MB zip. They are added when somebody asks for them.
The Chinese translations (`assets/betteruix/lang/zh-cn.json`, `zh-tw.json`) are shipped.

## What happens now

- Chinese text uses the game's own font for the language: Microsoft YaHei Light (`zh-cn`) or Microsoft JhengHei UI Light (`zh-tw`),
  titles in the regular cut. Both are part of Windows. Where the font is missing (Linux, macOS), it is `sans-serif`. This holds in game,
  on the main menu, for the restart notice and for names in the credits.
- The log says so in one line, without a warning: `no BetterUIX font for this language; using the game's font '...'`.
- `zh-cn` and `zh-tw` are still in the font table (`BetterUIX.Controls/Theme/UixLanguageFonts.cs`), marked `Shipped: false`. If
  `assets/betteruix/fonts-lang/zh-cn/` or `zh-tw/` is in the mod, the font is used. The code needs no other change.

## The files

| File | SHA-256 |
|---|---|
| `zh-cn/BetterUIXSansSC-Regular.ttf` | `44e457411052797383df2e744bbe6977dc1bd8ba086463bb2a4ae52d0c3175b8` |
| `zh-cn/BetterUIXSansSC-Bold.ttf` | `12bc6d705fe5400105433d13aa5f0e06cdf231f84db291a2ee2c64920f310fa6` |
| `zh-tw/BetterUIXSansTC-Regular.ttf` | `18c41bed8fd318720e81c134ec812144a79fbcd164ce331839fc6e070c3f15b6` |
| `zh-tw/BetterUIXSansTC-Bold.ttf` | `98bb02ea8fe5eb98e8e15db30a3f4b48c90b5ae4f8b5ef183c8df31f5c56367c` |

Finished copies, each folder with its `OFL.txt`, are in `.claude/font-packs/chinese/` of the maintainer's working copy. That folder is
git-ignored, so it exists on that PC only. Without it, build them again (Python 3.8, a few minutes, about 50 MB of downloads):

```powershell
cd tools\fonts-lang
python -m venv cache\venv
cache\venv\Scripts\python -m pip install -r requirements.txt
cache\venv\Scripts\python -I build_fonts.py --chinese --out cache\zh
Get-FileHash cache\zh\*\*.ttf
```

The sources are pinned in `sources.json`, so the result is byte-identical and the hashes must match the table.

## Way 1: put them in the mod

1. Copy the folders `zh-cn` and `zh-tw`, each with its two `.ttf` files and `OFL.txt`, to `BetterUIX/assets/betteruix/fonts-lang/`.
2. In `BetterUIX.Controls/Theme/UixLanguageFonts.cs`, remove `, Shipped: false` from the `zh-cn` and `zh-tw` lines. A missing font is then
   a warning in the log, as for the other languages.
3. In `THIRD-PARTY-NOTICES.md`, section "Language fonts (modified)", write "Japanese, Korean, Chinese and Thai" and add to the table:

   ```markdown
   | **BetterUIX Sans SC** - Regular, Bold | `assets/betteruix/fonts-lang/zh-cn/` | **Noto Sans SC**; characters merged from Noto Sans | Copyright 2014-2021 Adobe (<http://www.adobe.com/>), with Reserved Font Name 'Source'<br>Copyright 2022 The Noto Project Authors (<https://github.com/notofonts/latin-greek-cyrillic>) |
   | **BetterUIX Sans TC** - Regular, Bold | `assets/betteruix/fonts-lang/zh-tw/` | **Noto Sans TC**; characters merged from Noto Sans SC, JP, KR and Noto Sans | Copyright 2014-2021 Adobe (<http://www.adobe.com/>), with Reserved Font Name 'Source'<br>Copyright 2022 The Noto Project Authors (<https://github.com/notofonts/latin-greek-cyrillic>) |
   ```

4. In `playground/css/fonts.css`, add this rule four times: `SC` with `zh-cn` and `TC` with `zh-tw`, each as `Regular` with weight 400 and
   as `Bold` with weight 700. Correct the comment above the language fonts.

   ```css
   @font-face {
     font-family: "BetterUIX Sans SC";
     src: url("../../BetterUIX/assets/betteruix/fonts-lang/zh-cn/BetterUIXSansSC-Regular.ttf") format("truetype");
     font-weight: 400;
     font-style: normal;
     font-display: block;
   }
   ```

5. In `docs/STYLE-GUIDE.md` §6, give the `zh-cn` and `zh-tw` rows their family and cuts and remove the sentence "Chinese starts at rule 5";
   correct the file list in §13.6. Then correct `tools/fonts-lang/README.md`, the default languages of `build_fonts.py` (`SHIPPED`), the
   summary of `UixVanillaUiConfig.LanguageFonts`, and what `README.md` and `docs/moddb/` say about Chinese.
6. Run `test.ps1 -Target LanguageFonts`, then all tests. `UixShippedLanguageFontsTests` fails while a folder lacks a file, its licence, its
   notices row or its css rules, or while the flag and the folders disagree. It also checks the characters of the game's Chinese texts.
7. Check the zip size with `build.ps1 -DevPackage`: about 32 MB.

**For:** works for every Chinese player at once, on every system and on the main menu; no further code.
**Against:** every player downloads 22 MB more with each update, and git keeps the 36 MB for good, again for each changed version. Before
the first commit, consider Git LFS for `fonts-lang/zh-*/*.ttf`. It needs `git lfs track`, `lfs: true` on the `actions/checkout` steps in
`.github/workflows/`, and Git LFS on every PC that builds the mod; without it the build packs small text files in place of the fonts.

## Way 2: a separate add-on mod

A content mod (for example `betteruixchinese`, depending on `betteruix`) with only `modinfo.json`, a notices file and
`assets/betteruix/fonts-lang/zh-cn/` and `zh-tw/`. Only the players who want the fonts download them. **This does not work yet:**
`Load` in `BetterUIX/Fonts/LanguageFonts.cs` looks in two places only, the folder of `BetterUIX.dll` and BetterUIX's own mod folder or zip
(`modSource`). What must change:

1. `LanguageFonts`: search the add-on too. Turn the single `modSource` into a list of sources, and let a new source give fonts that were not
   found another try, as `SetModSource` does now. `UixFontFiles` already reads folders and zips and needs no change.
2. In game: before `themeHost.Theme` is read in `BetterUixModSystem`, add the add-on's path, `api.ModLoader.GetMod("betteruixchinese")?.SourcePath`.
3. Main menu: `ModLoader.GetMod` finds nothing there (no mod is started yet). The enabled mods are in `CrashReporter.LoadedMods`, see
   `ModSettingsLink.DisplayName`. Add the path before `MainMenuHost` loads its theme host, and again when the player changes the mods.
4. `Shipped: false`, the notices, the css and the style guide of BetterUIX stay as they are; the add-on carries its own notices and `OFL.txt`.
5. Tests for the search order (add-on absent, folder, zip, installed later), and a check of both places in the game.

**For:** BetterUIX stays small, and the fonts are downloaded once. They need no place in this repository.
**Against:** players must find a second mod, there is a second listing and release to look after, and the code above must be written.

## Known limits of the fonts

- Missing: U+2252 (both) and U+223C (`zh-tw`). None of the sources has them.
- Nothing beyond U+FFFF: the game's text drawing cannot show it with any font. The `zh-cn` texts of the game have one such character, U+2B695.

## Check in the game

For each of Chinese Simplified and Chinese Traditional:

1. Pick the language in the settings **without** restarting and join a world, then restart and look at the main menu and a world.
   No boxes or blanks; the font is the same everywhere, titles included.
2. `client-main.log`: `Registered 2/2 font files for language 'zh-cn'` and `UI font: language 'zh-cn': 'BetterUIX Sans SC'`.
3. Main menu buttons, the settings window (the font weight is off, with a note), the handbook, an item tooltip, the chat.
4. Bold text looks bold, and no text is cut off at the top or bottom.
5. Back in English: the language list, the restart notice after picking Chinese, and the Chinese translators in the credits.
6. Start Japanese, switch to Chinese without a restart: still the Chinese font.
