# Third-party notices

## Scope

This file lists the third-party material that BetterUIX ships, the components it builds against or works with,
and the material used only for development. BetterUIX's own work is released under the Zero-Clause BSD licence
(SPDX `0BSD`, see [`LICENSE`](LICENSE)). That licence covers **BetterUIX's own work only** and grants **no rights**
in anything listed below: those components belong to their own owners and come with their own licences and terms,
which anyone using, modifying or redistributing BetterUIX must also follow.

## What BetterUIX redistributes

A release zip (`Releases/betteruix_<version>.zip`) holds an allowlist only: `BetterUIX.dll`, `BetterUIX.pdb`,
`modinfo.json`, `modicon.png` (when present), `LICENSE`, this file and the `assets/` folder. Everything in it is
BetterUIX's own work except the fonts below.

| Component | Files | Owner | Licence |
|---|---|---|---|
| **Alegreya Sans** (version 2.004) - Thin, Light, Regular, Medium, Bold, ExtraBold, Black, each with its Italic (14 static cuts) | `assets/betteruix/fonts/AlegreyaSans-*.ttf` | Copyright 2013 The Alegreya Sans Project Authors (<https://github.com/huertatipografica/Alegreya-Sans>) | SIL Open Font License, Version 1.1. The full licence text ships beside the fonts in `assets/betteruix/fonts/OFL.txt`. |

The Alegreya Sans fonts are redistributed unmodified.

### Language fonts (modified)

The fonts for Japanese, Korean, Chinese and Thai are **modified versions** of the fonts below, all under the SIL Open Font
License, Version 1.1. The full licence text, with the copyright notices, ships beside each of them as `OFL.txt`.

| Font as shipped | Files | Made from | Owners |
|---|---|---|---|
| **BetterUIX Sans JP** - Regular, Bold | `assets/betteruix/fonts-lang/ja/` | **Zen Kaku Gothic Antique**; characters merged from Noto Sans JP and Noto Sans | Copyright 2022 The Zen Kaku Gothic Project Authors (<https://github.com/googlefonts/zen-kakugothic>)<br>Copyright 2014-2021 Adobe (<http://www.adobe.com/>), with Reserved Font Name 'Source'<br>Copyright 2022 The Noto Project Authors (<https://github.com/notofonts/latin-greek-cyrillic>) |
| **BetterUIX Sans KR** - Regular | `assets/betteruix/fonts-lang/ko/` | **Gowun Dodum**; characters merged from Noto Sans KR, TC and JP | Copyright 2021 The Gowun Dodum Project Authors (<https://github.com/yangheeryu/Gowun-Dodum>)<br>Copyright 2014-2021 Adobe (<http://www.adobe.com/>), with Reserved Font Name 'Source' |
| **BetterUIX Sans SC** - Regular, Bold | `assets/betteruix/fonts-lang/zh-cn/` | **Noto Sans SC**; characters merged from Noto Sans | Copyright 2014-2021 Adobe (<http://www.adobe.com/>), with Reserved Font Name 'Source'<br>Copyright 2022 The Noto Project Authors (<https://github.com/notofonts/latin-greek-cyrillic>) |
| **BetterUIX Sans TC** - Regular, Bold | `assets/betteruix/fonts-lang/zh-tw/` | **Noto Sans TC**; characters merged from Noto Sans SC, JP, KR and Noto Sans | Copyright 2014-2021 Adobe (<http://www.adobe.com/>), with Reserved Font Name 'Source'<br>Copyright 2022 The Noto Project Authors (<https://github.com/notofonts/latin-greek-cyrillic>) |
| **BetterUIX Sans Thai** - Regular, Bold | `assets/betteruix/fonts-lang/th/` | **Noto Sans Thai Looped**; characters merged from Noto Sans and Noto Sans SC | Copyright 2022 The Noto Project Authors (<https://github.com/notofonts/thai>)<br>Copyright 2022 The Noto Project Authors (<https://github.com/notofonts/latin-greek-cyrillic>)<br>Copyright 2014-2021 Adobe (<http://www.adobe.com/>), with Reserved Font Name 'Source' |

What was changed: renamed; static weights cut from the variable Noto fonts; characters added from the Noto fonts named above;
line height set to that of Alegreya Sans; layout and vertical-metrics tables removed; in the Thai font the tone marks are drawn
higher. None of the names uses the Reserved Font Name 'Source'. The original files come from
<https://github.com/google/fonts> and <https://github.com/notofonts/notofonts.github.io>; the exact commits, checksums and the build
script are in `tools/fonts-lang/` of the source repository.

None of the fonts is sold on its own.

## Components BetterUIX builds against but does not redistribute

Every assembly reference in `BetterUIX/BetterUIX.csproj` is marked `<Private>false</Private>`, so none of them is
copied into the build output or the release zip. They are loaded at run time from the player's own Vintage Story
install. The versions below are those of the Vintage Story 1.22.7 install the mod is built against. Licences can
change; the linked source is authoritative, not this summary.

| Component | Owner | Licence / terms | Source |
|---|---|---|---|
| **Vintage Story** - the game, its program files and all of its assets (art, sounds, models, text, translations) | Anego Studios SIA | Proprietary. Use is governed by Anego Studios' own terms. | <https://www.vintagestory.at/tos.html> |
| **VintagestoryAPI** (`VintagestoryAPI.dll`) | Anego Studios | Proprietary, "All rights reserved". The published source may be used as a basis for Vintage Story mods; it may not be sold, or copied, compiled or distributed in unmodified form. | <https://github.com/anegostudios/vsapi/blob/master/license.txt> |
| **VintagestoryLib** (`VintagestoryLib.dll`) | Anego Studios | Proprietary, part of the game; falls under the game's terms above. | <https://www.vintagestory.at/tos.html> |
| **Official content mods** (`VSEssentials.dll`, `VSSurvivalMod.dll`) | Anego Studios | Proprietary, "All rights reserved" - the same terms as VintagestoryAPI. | <https://github.com/anegostudios/vsessentialsmod/blob/master/license.txt><br><https://github.com/anegostudios/vssurvivalmod/blob/master/license.txt> |
| **Harmony** (Lib.Harmony, `0Harmony.dll`, 2.4.2, shipped with Vintage Story) | Andreas Pardeike | MIT License | <https://github.com/pardeike/Harmony/blob/master/LICENSE> |
| **cairo-sharp** (`cairo-sharp.dll`, shipped with Vintage Story) | Not stated in the binary | **Not verified.** The copy shipped with the game carries no product, company or copyright information. See the terms that come with Vintage Story, which ships it. | `Lib\cairo-sharp.dll` in the Vintage Story install |
| **SkiaSharp** (`SkiaSharp.dll`, 3.119.1, shipped with Vintage Story) | Microsoft Corporation | MIT License | <https://github.com/mono/SkiaSharp/blob/main/LICENSE.md> |
| **OpenTK** (`OpenTK.Graphics.dll`, 4.9.4, shipped with Vintage Story) | The Open Toolkit library authors | MIT License | <https://github.com/opentk/opentk/blob/master/LICENSE.md> |
| **.NET runtime and base class libraries** (`net10.0`) | .NET Foundation and contributors | MIT License | <https://github.com/dotnet/runtime/blob/main/LICENSE.TXT> |

## BetterMods

BetterUIX integrates with **BetterMods** (by Seggr, Zero-Clause BSD licence, SPDX `0BSD`): it lists BetterMods as a
required dependency and declares its early-load entry points in `modinfo.json`, and restyles BetterMods' screens. No
BetterMods code or binary is shipped. Some UI strings and layout values are reproduced from BetterMods so the
restyled screens match its own; 0BSD permits this without attribution, and this note is given as a courtesy.

## Code derived from published techniques

- `assets/betteruix/shaders/uixshape.fsh`: the rounded-box signed distance formula (`sdRoundBox`) follows Inigo
  Quilez's published 2D distance functions, <https://iquilezles.org/articles/distfunctions2d/>.

## Development-only material (not shipped)

The test project (`BetterUIX.Tests`) uses the packages below. They are restored from NuGet for development and are
never part of the release zip. Licences as declared in each package's `.nuspec`.

| Package | Version | Owner | Licence |
|---|---|---|---|
| **xunit** | 2.9.2 | .NET Foundation (authors: jnewkirk, bradwilson) | Apache-2.0 |
| **xunit.runner.visualstudio** | 2.8.2 | .NET Foundation (authors: jnewkirk, bradwilson) | Apache-2.0 |
| **Microsoft.NET.Test.Sdk** | 17.11.1 | Microsoft Corporation | MIT |

Other notes:

- Where code comments name or quote parts of Vintage Story's code, that code remains Anego Studios' property.
- Screenshots and mock-ups in this repository's documentation and playground show or imitate Vintage Story's
  interface and artwork; what they depict remains Anego Studios' property (and, for third-party mods shown, their
  authors').
