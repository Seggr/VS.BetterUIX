# BetterUIX style guide: art direction, workflow, scaling, registry

Binding rules for every agent doing UI or visual work in this repo (controls, vanilla replacements and restyles,
HUD, main menu, playground mock-ups). Paths are repo-relative; line numbers were verified on 2026-12-05 and may drift,
so locate by the symbol named next to them.

Rule keywords: **MUST** = blocking for review, **SHOULD** = default unless the hand-over says why not, **MAY** = allowed.

---

## 0. How to use this guide

| Reader | Read | Skip |
|---|---|---|
| Orchestrator | §1, §7, §11; pass this file's path in every UI brief | |
| Developer (C#) | §3-§10 fully, §11 before hand-over | §2 detail |
| Playground / CSS mock-up work | §1-§7, §8 rules, §11 | §8 engine facts |
| Testcase | §8 test matrix, §7 steps 6-7 (sync rows, goldens) | §2-§5 |
| Scribe | §9 (registry must match tracking items) | |

- The orchestrator MUST include `docs/STYLE-GUIDE.md` in every brief that touches UI.
- This guide sits next to the root `CLAUDE.md` rules and the DES item "Legacy UI element migration rules"
  (DES-0012, read via the scribe skill). On conflict: `CLAUDE.md` > DES-0012 > this guide; report the conflict.
- Adding a theme, style class, tool, config file or shared playground file MUST update §9 in the same change.

---

## 1. Vision and pillars

Goal: replace vanilla's cartoonish-fantasy look with a **gritty, worn, hardcore-survival** interface that carries a
**faint suggestion of darkness**. Nothing overtly horror.

| # | Pillar | Means | Never |
|---|---|---|---|
| P1 | Legibility first | Text and state always readable at every scale (§8); atmosphere is the first thing cut | Grunge, texture or tint under body text that drops contrast below §3 floors |
| P2 | Worn, not broken | Iron, rust, soot, bone; static wear on frames, clean interiors | Flicker, jitter, animated glitch, distressed text |
| P3 | Quiet dread | Low, warm light; darkness pressing in from edges (vignette); restraint | Gore, skulls, screaming faces, jump scares, flashes |
| P4 | Modern quality | Every element meets current web-UI quality: states, focus, spacing, elevation, feedback, keyboard (§6) | "Good enough for a game" shortcuts |
| P5 | Game-first | Specialised solutions MAY beat web conventions when they serve play (slot grids, hotbar, gauges) | Web idioms that fight the game (scroll-jacking, nested modals) |
| P6 | Mock first | CSS mock-up in `playground/` ALWAYS before any C# element (§7) | C# drawn from imagination |

---

## 2. Lore grounding

Sources: [Lore book](https://wiki.vintagestory.at/Lore_book), [Temporal Stability](https://wiki.vintagestory.at/Temporal_Stability),
[Temporal storm](https://wiki.vintagestory.at/Temporal_storm), [Resonance Archives](https://wiki.vintagestory.at/Resonance_Archives).

Vintage Story pitches itself as uncompromising wilderness survival inspired by eldritch themes: a lost being in a ruined
world reclaimed by nature, troubled by temporal disturbances. The Rot, a plague turning flesh to black sludge, toppled the
kingdoms; survivors sealed themselves underground with starvation, quarantine and lost time. The noble inventor Jonas
Falx, funded by the Diet of Kings, built the Grand Machine plus eidolons, locusts, bells and the Lens; his guilt-ridden
journals record creations turning violent. His friend Tobias wakes maimed in darkness and studies for centuries. The
temporal stability gauge drains; low stability brings disturbance, and at zero the Rust World. Temporal storms arrive as
rust-orange fog, announced "approaching" then "imminent". Translocators are repaired with blue-green temporal gears. The
Resonance Archives are a ruined underground library lit by gasifiers, with a rusted boiler and a resonator replaying voices.

Voice: handwritten diaries and letters, dry official records, folk tales, gappy transcripts. Register: grief, quiet
dread, faded grandeur, machines outliving their makers, persistent hope.

**Design implications (binding)**
- Palette: iron, oxidised rust, bronze, soot/ash greys, bone/parchment off-whites, low warm candle/coal light.
- Materials: riveted, pitted metal frames with worn edges; aged stone or dark wood panels; parchment/vellum insets for
  journal/handbook/lore; small brass fittings (bolts, cog corners) only on Jonas-tech screens (machines, translocators).
- Lore screens are framed as archival artefacts: ledgers, resonator recordings, tapestries.
- MUST NOT invent canon: the Rust World landscape, Seraph or player origin, and what the Machine did are unresolved. No
  occult or demonic imagery (canon is alchemical and mechanical). No teal as a generic accent (§3).

---

## 3. Colour

### 3.1 Baseline: Ash & Blood

`ash-blood` is the default preset (`BetterUIX/ThemeConfig.cs:21`, `DefaultPreset = UixThemePresets.AshBloodId`).
Source of truth: `playground/themes/ash-blood.json` (embedded into the dll, see §9.1). Evolve this preset toward the §2 palette (TODO-0221); other presets
stay as alternatives and MUST keep working (never hard-code Ash & Blood values in draw code).

| Token | Value | Role | Reserved for |
|---|---|---|---|
| `background` | `#151312` | Soot base | Screen/backdrop |
| `surface` | `#211c19f2` | Panels | Window bodies |
| `surface-raised` | `#2d2622` | Raised panels, popups | Menus, cards, tooltips |
| `primary` / `on-primary` | `#b07a43` / `#140f0c` | Bronze: primary action, selection | Interactive emphasis |
| `secondary` / `on-secondary` | `#3a312b` / `#e8ddcc` | Iron: secondary action | Neutral controls |
| `danger` / `on-danger` | `#a94e47` / `#fff1ea` | Blood | **Danger only**: damage, death, destructive actions, errors |
| `success` | `#7e8f57` | Lichen green | Completion, healthy states |
| `warning` | `#c29a4a` | Ochre | Caution (not storms, see 3.2) |
| `border` | `#4e433a` | Worn iron edge | Decorative separation |
| `text` / `text-muted` | `#e8ddcc` / `#ab9c89` | Bone / ash | Body / secondary text |
| `focus-ring` | `#d0a15a` | Lit brass | Keyboard focus only |
| `overlay` / `shadow` | `#090706b8` / `#070504` | Modal dim / elevation | |

Spacing base 4, radii sm/md/lg = 3/4/7, elevation levels 0-4 heavy (alpha 0.45-0.6), motion fast/normal/slow =
100/160/260 ms.

### 3.2 Semantic reservations (MUST)

| Hue family | Only for | Notes |
|---|---|---|
| Teal / blue-green | Temporal things: stability gauge, temporal gears, translocators, rifts | No theme token yet: add a `temporal` token (TODO-0224; UixTheme + all preset JSONs + `playground/js/theme.js` + sync test) before first use; never a literal |
| Rust-orange | Instability, temporal storms, state-driven tint (§4.3) | Distinct from `warning` ochre; same token rule as above (`instability`, TODO-0224) |
| Blood red (`danger`) | Danger only | Not for decoration, headings, brand accents or "dark mood" |
| Bronze (`primary`) | Interaction and selection | The generic accent; use it where other UIs would use blue |

### 3.3 Contrast (MUST)

- Body text >= 4.5:1 (WCAG AA); large text (>= 24 unscaled, or >= 19 bold) and UI component boundaries / state
  indicators >= 3:1. Measure against the composited background (surfaces have alpha).
- Ash & Blood measured on `surface` (approx.): text 12.6, text-muted 6.3, primary-on-surface 4.6, on-primary 5.2,
  on-danger 4.9, focus-ring 7.2, **danger as text 3.1 (large/UI only)**, **border 1.8 (decorative only)**. Contrast fix tracked: TODO-0223.
- Consequence: a control's boundary or state MUST NOT rely on `border` alone; add a fill difference, a stronger edge
  (e.g. `lighten(border, ...)`) or an icon. Texture/vignette/tint MUST be re-measured at their strongest.
- The `default` preset's danger is 3.76:1 against white text (TODO-0056, defaults frozen): don't copy it.
- The Tokens view (playground and showcase) shows contrast badges; use them.

---

## 4. Materials, texture and atmosphere

### 4.1 Allowed (static wear)

| Effect | How | Limits |
|---|---|---|
| Inner panel vignette | SDF shader: `UixShapeStyle.VignetteColor` / `VignetteRange` (`BetterUIX.Controls/Rendering/UixShapeStyle.cs`, `BetterUIX/assets/betteruix/shaders/uixshape.fsh`); design DES-0009 | Edges only; text area keeps its AA contrast |
| Chamfered / cut corners | Same shader (chamfer per corner, DES-0009) | Frames and plates, not every chip |
| Grain, scratches, pitting, rust on edges | Static raster overlay under `BetterUIX/assets/betteruix/textures/gui/`, deterministic (no per-frame noise) | Low opacity; frames and borders first, interiors near-clean; >= 2x raster (§8). Tracked: TODO-0222 |
| Riveted frames, brass fittings | Drawn (Cairo/SDF) or raster at >= 2x | Brass fittings on Jonas-tech screens only |
| Parchment/vellum insets | Lore/journal/handbook text areas | Ink colour must still meet 4.5:1 |

Every new material MUST be a named style class (§7) or a theme-derived value, so other presets re-skin it.

### 4.2 Banned

Decorative motion of any kind (flicker, jitter, shake, animated glitch, scrolling noise, pulsing glows), custom sound
cues, gore/blood splatter, body horror, skulls as decoration, screaming faces, occult symbols, jump scares, flashes,
distorted or "corrupted" text, grunge over body text. Vanilla's own low-stability glitch effects stay vanilla's; we
don't amplify them in UI.

### 4.3 State-driven tint (allowed, not built yet)

The UI MAY subtly react to game state: as temporal stability falls or a storm approaches/is imminent, frames cool and
desaturate toward rust. Rules for the implementation (FEAT-0064):
- Pure mapping (state -> colour transform) in `BetterUIX.Controls`, unit-tested; mod side only reads game state.
- Applies to frames/borders/vignette, never to text or semantic colours (danger stays danger).
- Behind its own `UixVanillaUiConfig` key (default true) and respects `motion.enabled`.
- Changes ease with theme motion tokens (`slow-ms`) when the state changes; no continuous animation.
- Contrast floors (§3.3) hold at maximum tint.
- Existing anchor: the temporal-stability gauge lives in the hotbar (`BetterUIX/Vanilla/UixHotbarHud.cs`,
  `UixHotbarLayout.StabilityPercent` in `BetterUIX.Controls/Controls/UixHotbarLayout.cs`).

### 4.4 Functional motion (allowed)

Hover, press, open/close, expand, toast in/out: use theme motion tokens (`fast-ms`, `normal-ms`, `slow-ms`,
`easing-standard`, `easing-emphasized`) via `BetterUIX.Controls/Rendering/Tween.cs` / `AnimatedValue.cs` /
`UixEasing.cs`; honour `motion.enabled = false` (instant).

---

## 5. Typography

| Register | Use | Font (today) | Rules |
|---|---|---|---|
| Engraved / stamped | Window titles, section headers, system and machine text, menu bar | Alegreya Sans Bold / Medium; small caps + letter spacing MAY suggest engraving | Restrained; no faux-3D bevel text |
| Body | Everything interactive or informational | Alegreya Sans Regular / Medium | Always plain and legible |
| Ink / hand | Lore text only (journals, letters, resonator transcripts) | None shipped | Needs a decision first (below) |

- Shipped fonts: `BetterUIX/assets/betteruix/fonts/` (Alegreya Sans Regular/Italic/Medium/Bold/BoldItalic, OFL),
  registered by `BetterUIX/Fonts/FontRegistrar.cs`; playground `playground/css/fonts.css`.
- The theme's `decorative-font-family` is `Lora`, which is NOT shipped (TODO-0020). Do not use the decorative token
  until TODO-0020 is resolved. A new font (serif header or ink register) MUST be OFL or equivalent, added to the fonts
  folder + `FontRegistrar.cs` + `playground/css/fonts.css`, and recorded in §9.
- Sizes (unscaled units, §8): floor 14 for anything essential, body 16-17 (`base` = 17), 12-13 only for non-essential
  badges/meta (`xs` = 13 is badge/meta only). Theme sizes: xs 13, sm 15, base 17, lg 20, xl 24, 2xl 30.
- Line height 1.35 (theme). Never truncate essential text silently: wrap, or ellipsis + tooltip.

---

## 6. Modern quality bar (every element)

| Area | Requirement |
|---|---|
| States | normal, hover, active/pressed, focus-visible, disabled; plus selected / checked / invalid where meaningful. Style classes carry Normal/Hover/Active/Disabled (`UixStateStyles`); focus uses the shared ring (`UixFocusRing`, `BetterUIX.Controls/Core/UixVisual.cs`) |
| Focus | Visible ring on keyboard focus only, `focus-ring` token, never clipped by the parent |
| Keyboard | Tab / Shift+Tab order follows reading order; Enter/Space activate; arrows move in lists, grids, tabs, segmented; Escape closes the top-most popup first (`UixEscapeRouting`, config `RouteEscapeToPopups`) |
| Disabled | Visibly disabled and still readable (>= 3:1 for the label); tooltip says why when not obvious |
| Empty / loading / error | Every list, table and remote-data view has all three; use `AddUixSkeleton` / `AddUixSpinner` / `AddUixAlert` |
| Feedback | Every action gives feedback within one frame (press state) and a result (toast, inline status, value change) |
| Tooltips | `UixTooltip` (450 ms hover delay); keyboard focus also shows it; never the only place essential info lives |
| Spacing | Multiples of the 4 px base (§8); consistent inner padding per element family |
| Elevation | Theme elevation levels 0-4 only: 0 flat, 1 controls, 2 cards/panels, 3 popups/menus, 4 modals |
| Hit targets | Hit bounds = drawn bounds; sizes per §8 |
| Overlays | One modal at a time; popups layer above (DES-0004, DES-0006) |
| Text | Localised via `BetterUIX/assets/betteruix/lang/en.json` (kebab-case keys grouped by area), no hard-coded strings |

Reuse existing controls before building new ones (§9.6 lists the composer helpers).

---

## 7. Workflow: CSS first

### 7.1 Pipeline (MUST, in order)

1. **Mock in the playground.** Build the element/window in `playground/` (view module, §9.5) using theme CSS variables
   only. Give every element that will get a style class `data-uix-style="area.part[.state]"`; without it the exporter
   falls back to `custom.{block}.{modifier}` from BEM classes (`playground/js/style-export.js` ~1212). Put geometry
   constants in a flat `export const NAME = { ... };` block (the only shape sync tests parse). Window mock-ups for vanilla
   conversions go in `playground/js/views/mockups/` (one module per batch, helpers in `kit.js`).
2. **Review.** Look approved by the user in the playground at several GUI scales and against at least two presets
   (Ash & Blood + `default`). Main-menu style consts stay in "showcase phase" until approval (see
   `playground/js/mainmenu-worlds-consts.js` header); the sync test row is added after approval.
3. **Export.** Run the Style exporter on the element: read its unsupported / approximated report. Anything dropped is
   either redesigned in CSS or a tool gap (7.2). Output format: `UixVisualJson` (`betteruix-style` v1).
4. **Register the style class.** Add the class-name const + default `UixStateStyles` builder in a `*Styles` class in
   `BetterUIX.Controls`, registered in `UixStyleRegistry.RegisterBuiltIns` (`BetterUIX.Controls/Core/UixStyles.cs:143`),
   or in the feature's own `RegisterBuiltIns()` hook (pattern: `UixWorldsStyles`). Defaults derive from the theme, never
   literals. Reuse an existing class when the look exists (§9.2).
5. **Config key.** New replacement -> `Replace*`, new restyle -> `Restyle*` bool in
   `BetterUIX.Controls/Vanilla/UixVanillaUiConfig.cs` (default true), added to `UixVanillaUiConfigJson` key lists and
   parse/serialize.
6. **C# implementation.** Pure logic (geometry `*Layout`, colours, parsing) in `BetterUIX.Controls` (public, no Harmony);
   game glue in `BetterUIX/Vanilla/` (`*Patch.cs` via `VanillaUiHost.TryPatch` / `TryPatchMany`; tier rules DES-0012).
   Draw code resolves visuals via `UixStyleRegistry`, never hard-coded colours.
7. **Tests + sync row.** Report needed tests to `testcase`: `*Tests` in the same-named `BetterUIX.Tests` folder for
   every pure helper, a sync-test row for every mirrored playground const, golden fixtures if the exporter changed.
8. **Showcase demo.** Add/extend a view in `BetterUIX/Showcase/Views/` (and the playground view for new controls).
9. **Scribe + hand-over.** Hand-over lists: new style class names, new config keys, new tokens, §9 updates, in-game
   checks still open. Scribe records them.

### 7.2 Fix the tool, don't work around it (MUST)

When the exporter, a dev runner or a sync test can't express something:
- Fix the tool (`playground/js/style-export.js`, `playground/dev/*`, the `UixVisualJson` reader) and add a golden
  fixture/test that reproduces the edge case (`BetterUIX.Tests/Fixtures/StyleExport/`, checked by
  `StyleExportGoldenTests` / `StyleExportRecreationTests`).
- Don't hand-edit exported JSON, don't hard-code the look in C# "for now", don't drop the state silently.
- If the fix is out of scope, record a TODO (via scribe) titled `Exporter: ...` and say so in the hand-over.

Current exporter limits (open TODO-0183..0201 range, search "Exporter:"): single 2-stop linear gradient; one radius;
shadows map to the nearest elevation level (no inset/spread/x offset); uniform borders; dashed -> solid; vertical
translate only; no filters, masks, outlines, pseudo-elements, border-image, ancestor opacity; fixed state list; child
paint (icons, dots) ignored. Design within these or fix the tool.

---

## 8. Scaling and resolution

### 8.1 Engine facts (brief)

- `RuntimeEnv.GUIScale` is global; `GuiElement.scaled(v) = v * GUIScale`, `scaledi` truncates. HUD and dialogs share it.
- Settings slider 4..16 step 1 -> scale 0.5..2.0 step 0.125; screens > 3000 px wide allow up to 24 -> 3.0
  (`BetterUIX/Vanilla/UixSettingsPages.cs:615`).
- `fixed*` bounds are unscaled; `abs*` are scaled device px. Alignment is relative to the parent's inner size.
- `CairoFont` sizes are scaled; `GetTextExtents` returns scaled px. `GuiStyle` font sizes are unscaled: Detail 14,
  Small 16, Smallish 20, SubNormal 24, Normal 30, Large 40. Vanilla line widths are not scaled.
- Composers recompose on resize/scale change (`OnComposed`); anything cached outside a composer must detect
  `GUIScale` / `FrameWidth` / `FrameHeight` changes itself.
- Effective unscaled viewport = `FrameWidth / GUIScale` x `FrameHeight / GUIScale`:
  1920x1080 @1.5 = 1280x720; 1280x720 @2.0 = 640x360; 5120x1440 @3.0 ~ 1707x480.

Repo practice to copy: `UixElement.GuiScale` (`BetterUIX.Controls/Core/UixElement.cs:159`); text measured unscaled via
`/ RuntimeEnv.GUIScale` (`BetterUIX.Controls/Controls/UixButton.cs:97`); viewport `FrameWidth / scale`
(`BetterUIX.Controls/Controls/UixModal.cs:474`); rebuild on frame change (`BetterUIX/Vanilla/UixSettingsWindow.cs:107`,
`builtFrameWidth` :156); popup screen clamp (`BetterUIX.Controls/Controls/UixPopupElement.cs:104`); `linearMag: false`
for text textures, `true` for icons/shapes; main menu uses `ClientSettings.GUIScale` with fallback 1
(`BetterUIX/Vanilla/MainMenu/MainMenuScreen.cs:124`). No pixel-snap helper exists yet (TODO-0220).

### 8.2 Rules (MUST)

| Topic | Rule |
|---|---|
| Units | 1 CSS px in the playground at zoom 1 = 1 VS unscaled unit; CSS `font-size: Npx` = unscaled font size N |
| Fit budget | Fully usable at 1280x720 unscaled; usable (clamp / scroll / collapse) down to 1024x576; no breakage (overlap, off-screen controls) at 640x360 |
| Anchoring | `EnumDialogArea` + offsets, never absolute screen coordinates |
| Ultrawide | Keep key HUD near centre; cap panel/window widths; don't stretch content across 32:9 |
| Lines | Borders 1-2 px in CSS. C#: `lw = Math.Max(1, Math.Round(unscaledLw * GUIScale))`; snap edges (round; +0.5 for odd strokes). No 0.5 px hairlines |
| Grid | Spacing, padding, radii in multiples of 2 (prefer 4) |
| Hit targets | >= 32 unscaled for primary controls, >= 24 for compact/icon; hit bounds = drawn bounds (`PointInside` ignores `renderOffset`: offset the hit rect too) |
| Fonts | Floor 14 unscaled (essential), body 16+, 12 only for non-essential badges |
| Icons | Vector/Cairo at target size; raster >= 2x (ideally 3x) |
| No double scaling | Never put scaled values or `GetTextExtents` results into `fixed*`; divide by `GUIScale`, then `Math.Ceiling` |
| Truncation | Avoid `scaledi` for sizes that must not shrink; round deliberately |
| Glows/shadows | Cairo surfaces are `(int)OuterWidth`: pad by `ceil(shadowBlur + 1)` or the glow clips |
| Caches | Anything cached outside a composer re-checks scale/frame size each frame and rebuilds |
| Text metrics | Cairo and browser metrics differ: verify text fit in game, leave >= 4 unscaled slack |

### 8.3 Test matrix

| Resolution | GUI scales |
|---|---|
| 1280x720 | 0.5, 1.0, 1.125, 1.5, 2.0 |
| 1366x768 | 1.0, 1.25 |
| 1920x1080 | 0.875, 1.0, 1.375, 1.5, 2.0 |
| 2560x1440 | 1.0, 1.5, 2.0 |
| 3440x1440 | 1.0, 2.0 |
| 3840x2160 | 1.0, 2.0, 3.0 |
| 5120x1440 | 2.0, 3.0 |

Plus one windowed pass at Windows display scaling 125% and 150%.

Check per cell: fits or clamps; 1 px lines crisp; no clipped text; hit = drawn; glows/shadows unclipped; correct after
moving the GUI-scale slider live AND after a window resize (recompose).

Playground today: GUI scale via CSS `zoom: var(--uix-gui-scale)` (`playground/css/base.css:179`) with presets 1 / 1.25 /
1.5 / 2 only (`playground/js/editor.js:7`); resolution presets exist only in the main-menu sections. Full scale steps +
a global resolution selector are TODO-0219. Until then, mock-ups MUST at least be checked at all four presets and at a
1280x720 browser viewport.

---

## 9. Registry of established things

**Keep this section current: whoever adds a theme, style class, tool, config file, shared playground file or DES item
updates this section in the same change.** Search here before creating anything new.

### 9.1 Themes

| Id | Source of truth | Shipped | Notes |
|---|---|---|---|
| `default` | `playground/theme.default.json` = `UixDefaultTheme.Dark` (`BetterUIX.Controls/Theme/UixDefaultTheme.cs`) | yes (code) | Frozen defaults |
| `ember-ash` | `playground/themes/ember-ash.json` | yes (embedded) | |
| `ash-blood` | `playground/themes/ash-blood.json` | yes (embedded) | **Default** (`BetterUIX/ThemeConfig.cs:21`); art-direction baseline |
| `rustbound` | `playground/themes/rustbound.json` | no (playground only) | TODO-0057 |
| `grave-moss` | `playground/themes/grave-moss.json` | no (playground only) | TODO-0057 |

- Playground JSON is the single source of truth. Embedding: `BetterUIX.Controls/BetterUIX.Controls.csproj`
  (`EmbeddedResource` lines for `playground/themes/*.json`). Registry: `BetterUIX.Controls/Theme/UixThemePresets.cs`
  (`DefaultId`, `EmberAshId`, `AshBloodId`). Playground list: `playground/js/presets.js`. Sync:
  `BetterUIX.Tests/Theme/PlaygroundSyncTests.cs`. Design: DES-0008.
- Tokens: `BetterUIX.Controls/Theme/UixTheme.cs` (JSON kebab-case, parsed by `UixThemeJson.cs`): colors, spacing.base,
  radii sm/md/lg/full, elevation.levels[0..4], typography, motion, apply-to-gui-style (`UixGuiStyleBridge.cs`).
- Runtime switching: `BetterUIX/ThemeHost.cs` `SelectAndSave` (:77) -> `UixRuntime.SetTheme` / `ThemeChanged`
  (`BetterUIX.Controls/Core/UixRuntime.cs`) -> `ModConfig/betteruix-theme.json`. Entry points: `.uixtheme` command,
  Settings > Interface > Theme, showcase Tokens view.
- Ornate button palettes are fixed, not themed: `BetterUIX.Controls/Theme/UixOrnatePalette.cs`, `playground/ornate-palettes.json`.

### 9.2 Style classes (registered in `UixStyleRegistry`)

Naming: lowercase dot path `area.part[.state]`. Registration: `BetterUIX.Controls/Core/UixStyles.cs` `RegisterBuiltIns`
(:143). Data overrides: `ModConfig/betteruix-styles/*.json` (`UixVisualJson`, loaded by `BetterUIX/StyleConfig.cs`; a
built-in name restyles that class). Other mods register classes through the modder API
(`BetterUixApi.RegisterStyle`, `docs/MODDER-API.md`): those are named `{modid}:{name}` (built-ins never contain a colon, so
a mod can never replace one), tracked per mod and re-applied after `UixStyleRegistry.ResetToBuiltIns`.

| `*Styles` class (file) | Classes |
|---|---|
| `UixButtonStyles` (`Controls/UixButtonStyles.cs`) | `button.primary`, `button.secondary`, `button.outline`, `button.ghost`, `button.danger` |
| `UixOrnateButtonStyles` (`Controls/UixOrnateButtonStyles.cs`) | `button.ornate.{adventure,quests,inventory,map,spells}` (one per `UixOrnatePalette.All`) |
| `UixCardStyles` (`Controls/UixButtonStyles.cs`) | `card`, `card.raised` |
| `UixFormStyles` (`Controls/UixFormStyles.cs`) | `input`, `input.invalid`, `checkbox`, `checkbox.checked`, `radio`, `radio.checked`, `switch`, `switch.checked`, `slider`, `label` |
| `UixNumberEditor` (`Controls/UixNumberEditor.cs`) | `input.stepper` |
| `UixSelectionStyles` (`Controls/UixSelectionStyles.cs`) | `nav` |
| `UixNavigationStyles` (`Controls/UixSelectionStyles.cs`) | `nav.item`, `nav.item.selected` (vertical tab / nav list items: vertical `UixTabs`, `UixNavList`, the Mods screen's profile list) |
| `UixStatusBarStyles` (`Controls/UixStatusBarStyles.cs`) | `statusbar` (window status bar strip: top rule = border colour / width, muted text; ghost buttons on it) |
| `UixFeedbackStyles` (`Controls/UixFeedbackStyles.cs`) | `badge.{primary,secondary,outline,info,success,warning,danger,count}`, `alert.{info,success,warning,danger}`, `callout.{info,success,warning,danger}`, `chip`, `chip.selected`, `panel` |
| `UixSlotStyles` (`Controls/UixSlotStyles.cs`) | `slot.tinted` |
| `UixTradeStyles` (`Controls/UixTradeStyles.cs`) | `slot.tag`, `currency`, `auction.cell`, `auction.cell.selected`, `auction.cell.icon` |
| `UixChatStyles` (`Controls/UixChatStyles.cs`) | `chat.tab`, `chat.tab.active`, `chat.unread`, `chat.input`, `chat.input.group` |
| `UixToolDialogStyles` (`Controls/UixToolDialogStyles.cs`) | `hint.info`, `hotkey.well`, `status.ok`, `status.error` |
| `UixVanillaControlStyles` (`Controls/UixVanillaControlStyles.cs`) | `toggle`, `toggle.on`, `dropdown`, `dropdown.menu`, `dropdown.option`, `slider.track`, `slider.fill`, `slider.value`, `slider.alarm` |
| `UixNutritionBarStyles` (`Vanilla/UixNutritionBar.cs`) | `nutrition.{fruit,vegetable,grain,protein,dairy}`, `nutrition.track`, `nutrition.tooltip` |
| `UixMainMenuStyles` (`Vanilla/UixMainMenu.cs`) | `mainmenu.credits.name`, `mainmenu.credits.heading`, `mainmenu.footer`, `mainmenu.greeting`, `mainmenu.greeting.close`, `mainmenu.bar`, `mainmenu.worldtabs`, `mainmenu.worldtab`, `mainmenu.worldtab.active`; buttons reuse `button.ornate.adventure` |
| `UixLoadingScreenStyles` (`Vanilla/UixLoadingScreen.cs`) | `loading.panel`, `loading.panel.error`, `loading.status`, `loading.logline`, `loading.logline.meta`, `loading.logline.error`, `loading.message`, `loading.title`, `loading.reason`; reuses `scrollbar.track` / `scrollbar.thumb`, `button.ornate.adventure`, `button.ghost`, `mainmenu.bar` |
| `UixPauseMenuStyles` (`Vanilla/UixPauseMenu.cs`) | `pause.scrim`, `pause.panel`, `pause.heading`, `pause.status`, `pause.status.ok`, `pause.status.warn`, `pause.body`; reuses `button.ornate.adventure`, `switch.checked` |
| `UixWorldsStyles` / `UixMainMenuSettingsStyles` (`Vanilla/`) | `worlds.*`, `mmsettings.*` (see the class summaries) |
| `UixModsScreenStyles` (`Vanilla/UixModsScreenStyles.cs`) | `mods.card`, `mods.card.selected`, `mods.card.off`, `mods.card.error`, `mods.card.icon`, `mods.card.version`, `mods.cardbutton`, `mods.cardbutton.warning`, `mods.cardbutton.disabled`, `mods.profiletab`, `mods.profiletab.viewed`, `mods.profiletab.applied`, `mods.detail`, `mods.empty`, `mods.version.remote`, `mods.updatestatus`, `mods.note` (mod manager layout notes / group label); the mod manager layout (`UixModManagerLayout`, mockup `mm-c`) reuses `nav.item*`, `statusbar`, `chip*`, `badge.*`, `button.*`, `checkbox*` |

Paths above are under `BetterUIX.Controls/`.

**Not registered yet (hard-coded looks, TODO-0178)** - convert before restyling them: `UixDataStyles`
(`Controls/UixDataStyles.cs`), `UixHotbarStyles` (`Controls/UixHotbarLayout.cs`), `UixNavigationStyles` (the rest:
underline / pill tabs, accordion, pagination; vertical items are `nav.item*` now), `UixFlatListStyles` (`Vanilla/UixFlatListLayout.cs`), `UixHudPanelStyles`,
`UixStatbarStyles`, `UixItemTooltipStyles`, `UixKeyHintStyles` (all `Vanilla/UixHudRestyle.cs`), `UixLegacyStyles`
(`Vanilla/UixLegacyRestyle.cs`).

### 9.3 Config files (`%APPDATA%/VintagestoryData/ModConfig/`)

| File | Owner | Content |
|---|---|---|
| `betteruix-vanilla.json` | `BetterUIX.Controls/Vanilla/UixVanillaUiConfig.cs` (+ `UixVanillaUiConfigJson`), loader `BetterUIX/Vanilla/VanillaUiConfig.cs` | One bool per replacement/restyle: `Replace*` (container, hotbar, waypoints, map frame, machines, selectors, inventory, character, death screen, stats panel, settings, text/book/journal/confirm, handbook, character creation, NPC dialogue, system, trader, chat, creative inventory/tools, JSON dialogs, main menu / worlds / settings, ingame error/discovery), `Restyle*` (BetterMods screen, loading screens, pause menu, scrollbars, slot tints, insets, switches, dialog backgrounds, game overlays, statbars, item tooltips, key hints), `RouteEscapeToPopups`, `ShowNutritionBar`, `MergeEnvironmentPanel`; modder API group (`UixVanillaUiConfigJson.ModApiKeys`): `AllowModToasts` (off = toasts from other mods via the API / event bus are suppressed) |
| `betteruix-theme.json` | `BetterUIX/ThemeConfig.cs` | `preset` + token overrides |
| `betteruix-dialogsizes.json` | `BetterUIX/Vanilla/DialogSizeStore.cs` | Remembered window sizes |
| `betteruix-mainmenu.json` | `BetterUIX.Controls/Vanilla/UixMainMenu.cs` (`UixMainMenuPrefs`, `UixGreetingDismissal`), store `BetterUIX/Vanilla/MainMenu/MainMenuPrefsStore.cs` | `dismissedGreetingHash`: SHA-256 of the main-menu greeting text the player closed (shown again when the text changes) |
| `betteruix-styles/*.json` | `BetterUIX/StyleConfig.cs` | Data-defined style classes (exporter output) |

### 9.4 Tools

| Tool | Location | Use |
|---|---|---|
| Build | `build.ps1` (`-Detailed`, `-Target <project>`) | Only way to build; single-dll output (DES-0013) |
| Tests | `test.ps1` (`-Detailed`, `-Target <filter>`) | Only way to run tests (testcase agent) |
| Deploy | `deploy.ps1` | Only when explicitly asked |
| Playground server | `playground/serve.ps1` (port 5174) | Serve the playground locally |
| Style exporter | `playground/js/style-export.js` | CSS -> `UixVisualJson`; state capture; unsupported/approximated report |
| Exporter round-trip runner | `playground/dev/style-roundtrip.mjs` (+ `.html/.js`) | Headless Edge; writes golden fixtures + pixel diffs per preset |
| Exporter recreation runner | `playground/dev/recreate.mjs` (+ `.html/.js/.css`) | Independent designer CSS stress test; fixtures in `.../StyleExport/recreations` |
| Edge launcher | `playground/dev/edge-launch.mjs` | Shared CDP launcher (Node 20+ with `--experimental-websocket`, Node 22+ none) |
| Golden fixtures | `BetterUIX.Tests/Fixtures/StyleExport/` (`dark`, `ember-ash`, `rustbound`, `grave-moss`, `recreations/`) | Checked by `BetterUIX.Tests/Theme/StyleExportGoldenTests.cs`, `StyleExportRecreationTests.cs`. No `ash-blood` set yet (TODO-0225) |
| Sync tests | `BetterUIX.Tests/Theme/*SyncTests.cs` (`PlaygroundSyncTests`, `InterfacesPlaygroundJsSyncTests`, `InventoryPlaygroundJsSyncTests`, `OrnatePlaygroundJsSyncTests`, `StyleExportPlaygroundJsSyncTests`) | Parse only flat `export const NAME = {...};` blocks |
| Tracking | scribe skill | Only way to read/write `.claude/scribe/` |

### 9.5 Playground files

| File | Role |
|---|---|
| `playground/index.html`, `playground/js/main.js` | Shell; `VIEWS` / `PLAYGROUND_VIEWS` (:27-29) register views |
| `playground/js/views/*.js` | One view = default export `{ id, title, icon, themeDependent, render }`; helpers in `views/_html.js` |
| `playground/js/views/mockups/` + `views/mockups.js` | Window mock-ups per conversion batch (`kit.js` helpers); not sync-tested |
| `playground/js/views/mainmenu-{worlds,settings,mods,bettermods,loading}.js` | Main-menu sections, mounted from `views/interfaces.js` |
| `playground/js/views/ingame-pause.js`, `js/ingame-pause-consts.js`, `css/ingame-pause.css` | In-game pause menu (approved 2026-12-06, built: `BetterUIX/Vanilla/PauseMenuPatch.cs`, key `RestylePauseMenu`, classes `pause.*` in `UixPauseMenuStyles`), mounted from `views/interfaces.js` |
| `playground/js/section-nav.js` | Section navigation |
| `playground/js/theme.js`, `presets.js`, `color.js`, `editor.js` | Theme maths (mirrors C# float32), preset list, colour helpers, toolbar (GUI scale) |
| `playground/js/interfaces.js`, `inventory.js`, `ornate.js` | Synced C# constant mirrors |
| `playground/js/mainmenu-*-consts.js` | Main-menu constants, showcase phase (sync row after approval); `mainmenu-mods-consts.js` `MODS_MANAGER` / `MODS_ROW` / `STATUS_BAR` mirror `UixModManagerLayout` / `UixModRowLayout` / `UixStatusBarStyles` (mod manager layout, approved mockup `mm-c`) |
| `playground/css/base.css`, `controls.css`, `mockups.css`, `fonts.css`, `mainmenu-*.css` | Styles |
| `playground/README.md` | Playground rules: shipped C# wins on disagreement (:70); playground is spec for unbuilt controls (:74) |

### 9.6 Code landmarks

- Composer helpers `AddUix*` (`BetterUIX.Controls/Controls/UixComposerExtensions*.cs`): Accordion, Alert, Badge,
  Button, Card, Checkbox, Chip, ChoiceGrid, ColorPicker, ConfigList, DropDown, HotkeyInput, HudPanel, Icon/IconButton,
  IconPicker, ItemSlotGrid, Label, List, MenuButton/MenuList, MultiSelect, NavList, NumberEditor/NumberInput,
  OrnateButton, Pagination, Panel, Progress, RadioGroup, RangeSlider, Scrollbar, SearchInput, Segmented, Select,
  Skeleton, SkillItemGrid, Slider, Spinner, Statbar, Stepper, Swatch, Switch, Table, Tabs, TextArea, TextInput,
  TitleBar, ToggleButton, Tooltip.
- Rendering: `BetterUIX.Controls/Rendering/` (`SdfShapeRenderer`, `UixShapeStyle`, `Tween`, `AnimatedValue`,
  `UixEasing`, `UixGlStateGuard`); shaders `BetterUIX/assets/betteruix/shaders/uixshape.{vsh,fsh}`.
- Harmony: `BetterUIX/Vanilla/VanillaUiHost.cs` (`HarmonyId = "betteruix.vanilla"`, `TryPatch` / `TryPatchMany`);
  early main-menu load `BetterUIX/Vanilla/VanillaUiPatching.cs` (no VSSurvivalMod/VSEssentials refs); tier C windows
  `BetterUIX/Vanilla/VanillaDialogPatchKit.cs`.
- Showcase: `BetterUIX/Showcase/UixShowcaseDialog.cs`, views in `BetterUIX/Showcase/Views/`.
- Modder API: `BetterUIX.Controls/Api/` (namespace `BetterUIX.Api`): facade `BetterUixApi`, event names/keys
  `BetterUixEvents`, pure helpers `UixApiValidation`, `UixApiRateLimiter`, `UixApiToastLedger`, `UixApiEventCodec`,
  `UixApiText`; started/stopped by `BetterUixModSystem`. Guide: `docs/MODDER-API.md`. Showcase demo: Feedback view,
  "Modder API" section.

### 9.7 Design items (read via scribe only)

DES-0001 architecture · DES-0002 text fields · DES-0003 numeric rounding · DES-0004 popup layering · DES-0005 icons
from SVG · DES-0006 clipping/overlays/modal · DES-0007 data controls · DES-0008 theme presets · **DES-0009 SDF chamfer +
vignette** (wear) · DES-0010 Harmony replacement · DES-0011 windows rework order · **DES-0012 legacy UI migration rules**
(tiers A GuiStyle bridge / B global restyle / C per-window conversion) · DES-0013 single dll.
Related TODOs: 0020 decorative font, 0056 default danger contrast, 0057 ship presets, 0178 unregistered looks,
0219 playground scale/resolution, 0220 pixel-snap helper, 0183-0201 exporter gaps, 0221 evolve Ash & Blood palette,
0222 static wear/texture layer, 0223 border/danger contrast, 0224 temporal + instability tokens, 0225 ash-blood golden
fixtures. Related features: FEAT-0064 state-driven tint.

---

## 10. Conventions

- Prefix `Uix*` for all types. `*Styles` = style classes; `*Layout` = pure geometry in `BetterUIX.Controls`, tested by
  `*LayoutTests` in the same-named folder of `BetterUIX.Tests` (e.g. `Vanilla/UixChatLayout.cs` ->
  `BetterUIX.Tests/Vanilla/UixChatLayoutTests.cs`).
- Mod side (`BetterUIX/Vanilla/`): `*Patch.cs` = Harmony patch, `Uix*Dialog(s).cs` = replacement windows,
  `Legacy*Patch.cs` = tier B global restyles. Harmony only here, id `betteruix.vanilla`; on failure log and fall back to
  vanilla, never `UnpatchAll`.
- `BetterUIX.Controls` stays Harmony-free; pure logic there is public and unit-testable.
- Every replacement/restyle has its own config key, default true (§7 step 5).
- Draw code resolves visuals through `UixStyleRegistry` or theme tokens; no colour literals.
- Lang keys kebab-case, grouped by area, in `BetterUIX/assets/betteruix/lang/en.json`.
- Fonts: Alegreya Sans only until §5's decision. Shader: `uixshape` only.
- A feature change touches together: pure logic + tests + sync rows + playground mirror + showcase view + scribe.
- Build only via `build.ps1`, tests only via `test.ps1`, deploy only via `deploy.ps1` and only when asked.

---

## 11. Hand-over checklist

**Do**
- [ ] Playground mock-up existed and was approved before C#; checked at GUI scale 1 / 1.25 / 1.5 / 2 and two presets.
- [ ] Every new look has a named style class with `data-uix-style` in the mock; **list the new class names**.
- [ ] Exporter report read; dropped features fixed in the tool (with fixture) or recorded as `Exporter:` TODO.
- [ ] Colours from tokens only; teal = temporal, rust = instability, red = danger only.
- [ ] Contrast: body >= 4.5:1, large/UI >= 3:1, re-measured with texture/vignette/tint at max.
- [ ] All states (hover, active, focus-visible, disabled, selected/invalid; empty/loading/error) and keyboard path.
- [ ] Scaling rules §8.2 followed; in-game matrix §8.3 run or listed as an open check.
- [ ] New config key (default true), lang keys, showcase demo, sync row, tests requested from `testcase`.
- [ ] §9 registry updated for anything new.

**Don't**
- [ ] Decorative motion, sound cues, gore, skulls, occult imagery, invented canon.
- [ ] Hard-coded colours, hand-edited exporter JSON, Harmony in `BetterUIX.Controls`.
- [ ] Scaled values in `fixed*`, 0.5 px hairlines, hit rect != drawn rect, clipped glows.
- [ ] Body text below 14 unscaled, texture under body text, `border` as the only state cue.
