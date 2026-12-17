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
BetterUIX's own work except the fonts and the embedded libraries below.

| Component | Files | Owner | Licence |
|---|---|---|---|
| **Alegreya Sans** (version 2.004) - Thin, Light, Regular, Medium, Bold, ExtraBold, Black, each with its Italic (14 static cuts) | `assets/betteruix/fonts/AlegreyaSans-*.ttf` | Copyright 2013 The Alegreya Sans Project Authors (<https://github.com/huertatipografica/Alegreya-Sans>) | SIL Open Font License, Version 1.1. The full licence text ships beside the fonts in `assets/betteruix/fonts/OFL.txt`. |
| **Lucene.Net** (4.8.0-beta00018) | Embedded in `BetterUIX.dll` as the resource `BetterUIX.Deps.Lucene.Net.dll` | The Apache Software Foundation (<https://lucenenet.apache.org/>) | Apache License 2.0. Full text, including the licences of code Lucene.Net incorporates (Unicode, Python, Brics automaton, Snowball, ...), in `assets/betteruix/licenses/Lucene.Net-LICENSE.txt`; NOTICE in `assets/betteruix/licenses/Lucene.Net-NOTICE.txt` and below. |
| **Lucene.Net.Analysis.Common** (4.8.0-beta00018) | Embedded in `BetterUIX.dll` as the resource `BetterUIX.Deps.Lucene.Net.Analysis.Common.dll` | The Apache Software Foundation (<https://lucenenet.apache.org/>) | Apache License 2.0. The package ships the same LICENSE and NOTICE as Lucene.Net (same files as above). |
| **J2N** (2.1.0) | Embedded in `BetterUIX.dll` as the resource `BetterUIX.Deps.J2N.dll` | Copyright 2019-2024 J2N (author NightOwl888, <https://github.com/NightOwl888/J2N>) | Apache License 2.0. Full text in `assets/betteruix/licenses/J2N-LICENSE.txt`. The package has no NOTICE file. |
| **Microsoft.Extensions.Configuration.Abstractions** (8.0.0) | Embedded in `BetterUIX.dll` as the resource `BetterUIX.Deps.Microsoft.Extensions.Configuration.Abstractions.dll` | .NET Foundation and Contributors / Microsoft Corporation (<https://github.com/dotnet/runtime>) | MIT License. Full text in `assets/betteruix/licenses/Microsoft.Extensions-LICENSE.txt`. |
| **Microsoft.Extensions.Primitives** (8.0.0) | Embedded in `BetterUIX.dll` as the resource `BetterUIX.Deps.Microsoft.Extensions.Primitives.dll` | .NET Foundation and Contributors / Microsoft Corporation (<https://github.com/dotnet/runtime>) | MIT License. Full text in `assets/betteruix/licenses/Microsoft.Extensions-LICENSE.txt` (the same text as above). |

The fonts are redistributed unmodified and are not sold on their own.

The five libraries are the unmodified release assemblies of their NuGet packages. They are embedded as resources in
`BetterUIX.dll` (a mod must ship as one dll) and loaded from there at run time; they power the handbook search. Their
licence texts are copied unmodified from the packages into `assets/betteruix/licenses/`. The NOTICE of Lucene.Net and
Lucene.Net.Analysis.Common, as required by section 4(d) of the Apache License 2.0, reads:

```text
Apache Lucene.Net
Copyright 2006-2026 The Apache Software Foundation

This product includes software developed at
The Apache Software Foundation (http://www.apache.org/).
```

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
