# BetterUIX

A themed UI for Vintage Story 1.22 (client side). BetterUIX is a controls library with a dark-fantasy look
(SDF-rendered shapes, design tokens, animated states) and a mod that uses it to restyle or replace the game's own
windows. Every replacement can be switched off on its own, and other mods can use the library through a small,
stable API.

## Features

- **Themed controls**: buttons, tabs, inputs, switches, sliders, scrollbars, progress and stat bars, badges,
  tooltips, toasts and modals, all drawn from one set of theme tokens.
- **Themes**: built-in presets (Ember & Ash, Ash & Blood), switchable in game; colours, spacing, radii, typography
  and motion come from a theme JSON file.
- **UI font weight**: the bundled Alegreya Sans in any of its seven weights (Thin to Black), upright or italic, picked
  in the settings window next to the theme and applied live, in game and on the main menu; buttons and labels sit one
  step heavier and text drawn bold uses a heavier cut.
- **Languages**: BetterUIX's own texts, the credits included, in every language of the game (not yet checked by native
  speakers). Japanese, Korean and Thai have their own bundled fonts; Chinese uses the game's font
  ([why, and how to add ours](docs/ADDING-CHINESE-FONTS.md)). Arabic is drawn joined and from right to left. The font
  follows the loaded language, and a font set in the game's settings wins.
- **Vanilla UI replacement**: main menu, worlds and world-edit screens, settings, pause menu, loading screens,
  inventory, character, container, machine, trader, handbook, map, chat, death screen and more, plus a restyle of
  scrollbars, slots, stat bars, item tooltips and key hints. Each one sits behind its own key in
  `ModConfig/betteruix-vanilla.json` (all on by default); a failed patch falls back to the vanilla window.
- **Style overrides**: every look resolves through a named style class, so a style document exported from the
  design playground (`ModConfig/betteruix-styles/*.json`) can restyle it without code.
- **BetterMods integration**: BetterMods (1.2.9 or newer) is a required dependency (`modinfo.json`): the game loads it
  first and does not load BetterUIX without it. BetterUIX restyles BetterMods' screens and uses its early load for the
  main menu.
- **Modder API**: themed toasts and modals, the active theme and custom style classes for other client mods.

## For modders

See [`docs/MODDER-API.md`](docs/MODDER-API.md): a typed facade (`BetterUIX.Api.BetterUixApi`) for mods that
reference `BetterUIX.dll`, and an event-bus path that needs no reference at all and is harmless when BetterUIX is not
installed. The art direction and the style-class registry are in [`docs/STYLE-GUIDE.md`](docs/STYLE-GUIDE.md).

## Building

Requirements: the .NET 10 SDK and a Vintage Story 1.22 install (the build refuses any other game version).

```sh
# Point VINTAGE_STORY at the game folder (the one holding VintagestoryAPI.dll), then:
dotnet build BetterUIX/BetterUIX.csproj -c Release
```

The mod folder is written to `BetterUIX/bin/Release/Mods/betteruix/`. `BetterUIX.Controls` is compiled into
`BetterUIX.dll`, so the mod ships exactly one assembly. `BetterUIX.sln` also builds the standalone controls library
and the unit tests (`BetterUIX.Tests`, xUnit).

The design playground (`playground/`) is a browser mirror of the controls for iterating on the look without starting
the game; see [`playground/README.md`](playground/README.md).

## Releases

GitHub Releases are built automatically: pushing a version tag (`vX.Y.Z`, matching `BetterUIX/modinfo.json` and the
`<Version>` in `BetterUIX/BetterUIX.csproj`) on `main` builds the mod zip (`betteruix_X.Y.Z.zip`) and attaches it to a
new release. Uploading that zip to the mod DB is done by hand.

## License

BetterUIX is released under the [Zero-Clause BSD licence](LICENSE) (SPDX `0BSD`): use, copy, modify and distribute it
for any purpose, no attribution required. That covers BetterUIX's own work only - Vintage Story,
its API, the bundled Alegreya Sans fonts (SIL OFL 1.1), Harmony and everything else it builds against or works with
stay under their own licences and terms; see [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).
