# Language fonts

Builds the fonts BetterUIX uses for the languages Alegreya Sans has no glyphs for:
`BetterUIX/assets/betteruix/fonts-lang/<lang>/*.ttf` plus each folder's `OFL.txt`. The generated files are committed; run this
only to change them. The two Chinese fonts are not shipped and only built on request:
[`docs/ADDING-CHINESE-FONTS.md`](../../docs/ADDING-CHINESE-FONTS.md).

| Language | Family | Made from | Styles |
|---|---|---|---|
| `ja` | BetterUIX Sans JP | Zen Kaku Gothic Antique | Regular, Bold |
| `ko` | BetterUIX Sans KR | Gowun Dodum (has no bold; the system emboldens it) | Regular |
| `zh-cn` (not shipped) | BetterUIX Sans SC | Noto Sans SC | Regular, Bold |
| `zh-tw` (not shipped) | BetterUIX Sans TC | Noto Sans TC | Regular, Bold |
| `th` | BetterUIX Sans Thai | Noto Sans Thai Looped | Regular, Bold |

Arabic keeps the system font: it has the joined letter forms (Arabic Presentation Forms) that BetterUIX draws Arabic with.

## Run

```powershell
python -m venv cache\venv
cache\venv\Scripts\python -m pip install -r requirements.txt
cache\venv\Scripts\python -I build_fonts.py                              # the shipped languages, takes minutes
cache\venv\Scripts\python -I build_fonts.py --only th                    # one language
cache\venv\Scripts\python -I build_fonts.py --chinese --out cache\zh    # only the two Chinese fonts, outside the mod
```

The sources are downloaded into `cache/` (git-ignored) from the pinned commits in `sources.json` and checked against its
SHA-256 values. The same inputs give byte-identical fonts.

## What the build changes

- **Static weights** of the variable Noto fonts: Cairo's text API only reaches the regular and bold member of a family.
- **Merged characters.** The game has no font fallback, so a character the font lacks is a box or a blank. `merge/<lang>.txt`
  lists what each font borrows from Noto Sans JP / KR / SC / TC and Noto Sans, at the weight that matches its stems.
- **Line metrics**: 1.45 em, the line height of Alegreya Sans, so layouts do not change with the language.
- **Thai tone marks** sit 0.185 em higher. The game ignores mark positioning, so they would overlap the upper vowels.
- **Tables** the text path never reads (layout, vertical metrics) are dropped. Hinting stays, except on the moved tone marks.
- **Names**: own family names, so an installed copy of the original cannot be picked instead. Keep them under 32 characters
  (a GDI limit). Copyright and licence records stay, with the copyright of every merged font added.

## The merge lists

`find_gaps.py` writes them. It needs Windows and the game:

```powershell
cache\venv\Scripts\python -I find_gaps.py --sources cache --game A:\Vintagestory-1.22.7
```

A font must have every character of the game's language files, and every character vanilla's Windows font for that language
has within GB2312, Big5, JIS X 0208, KS X 1001, Latin-1, Latin Extended-A, Cyrillic and Greek. For Japanese, vanilla's font
(meiryo) is an optional Windows feature, so the list is all of JIS X 0208 plus the joyo and jinmeiyo kanji and those alphabets.

Not covered: U+2252 (`zh-cn`, `zh-tw`) and U+223C (`zh-tw`), which none of the Noto sources has, and everything beyond U+FFFF,
which the game's text path cannot draw with any font.
