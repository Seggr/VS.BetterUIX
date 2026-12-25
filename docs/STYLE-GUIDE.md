# BetterUIX design standard

Binding standard for every agent doing UI or visual work in this repo: controls, vanilla replacements and restyles, HUD,
main menu, pause and loading screens, playground mock-ups. Paths are repo-relative. Code is cited by **type / member
name**, not line number; locate with Grep or the filemap. Numbers marked **[C]** are computed from theme tokens (method in
§4.3); everything else was read from code on 2026-12-06.

## 0. Status, keywords, precedence

| Item | Rule |
|---|---|
| Keywords | **MUST** = blocking in review. **SHOULD** = default; deviating needs a reason in the hand-over. **MAY** = allowed |
| Precedence | root `CLAUDE.md` > DES-0012 "Legacy UI element migration rules" (read via the scribe skill) > this guide. Report conflicts, don't pick silently |
| Scope of "new code" | Rules apply in full to new and touched code. Untouched code listed under "Known deviations" is migrated on touch or by its TODO |
| Registry | Adding a theme, style class, token, config key, tool, config file, z constant or shared playground file MUST update §13 in the same change |
| Decisions | Rules that changed or were chosen between code and the previous guide are listed in Appendix A; all of them (D1-D27) were approved by the user on 2026-12-06 and are normative |
| Briefs | The orchestrator MUST pass `docs/STYLE-GUIDE.md` in every brief that touches UI |

| Reader | Read | Skip |
|---|---|---|
| Orchestrator | §0, §1, §14, §17, App. A | |
| Developer (C#) | §3-§16 fully, §17 before hand-over | §2 detail |
| Playground / CSS work | §1-§7, §10-§12, §14, §17 | §8 engine detail, §15 |
| Testcase | §8 (helper tests), §9.5 matrix, §14 steps 7-8 | §2, §5 |
| Scribe | §13 (registry must match tracking items), App. A | |

## 1. Vision and pillars

Replace vanilla's cartoonish-fantasy look with a **gritty, worn, hardcore-survival** interface with a **faint suggestion of
darkness**. Nothing overtly horror.

| # | Pillar | Means | Never |
|---|---|---|---|
| P1 | Legibility first | Text and state readable at every GUI scale (§9); atmosphere is cut first | Texture, tint or vignette that drops contrast below §4 floors |
| P2 | Worn, not broken | Iron, rust, soot, bone; static wear on frames, clean interiors | Flicker, jitter, animated glitch, distressed text |
| P3 | Quiet dread | Low warm light, darkness pressing in from edges, restraint | Gore, skulls, screaming faces, jump scares, flashes |
| P4 | Modern quality | Full states, focus, keyboard, spacing, elevation, feedback (§10) | "Good enough for a game" shortcuts |
| P5 | Game-first | Specialised solutions MAY beat web conventions (slot grids, hotbar, gauges) | Web idioms that fight the game (scroll-jacking, nested modals) |
| P6 | Mock first | CSS mock-up in `playground/` before any C# element (§14) | C# drawn from imagination |
| P7 | Pixel-exact | Every edge, line and glyph lands on whole device pixels at every GUI scale (§8) | Smeared 1.125 px borders, 1 px jitter on hover/scroll |

## 2. Lore grounding

Sources: [Lore book](https://wiki.vintagestory.at/Lore_book), [Temporal Stability](https://wiki.vintagestory.at/Temporal_Stability),
[Temporal storm](https://wiki.vintagestory.at/Temporal_storm), [Resonance Archives](https://wiki.vintagestory.at/Resonance_Archives).

Vintage Story is uncompromising wilderness survival with eldritch themes: a lost being in a ruined world reclaimed by nature,
troubled by temporal disturbances. The Rot, a plague turning flesh to black sludge, toppled the kingdoms; survivors sealed
themselves underground with starvation, quarantine and lost time. The noble inventor Jonas Falx, funded by the Diet of
Kings, built the Grand Machine, eidolons, locusts, bells and the Lens; his guilt-ridden journals record creations turning
violent. His friend Tobias wakes maimed in darkness and studies for centuries. The temporal stability gauge drains; low
stability brings disturbance, and at zero the Rust World. Storms arrive as rust-orange fog ("approaching", then
"imminent"); translocators are repaired with blue-green temporal gears. The Resonance Archives are a ruined underground
library lit by gasifiers, with a rusted boiler and a resonator replaying voices.

Voice: handwritten diaries and letters, dry official records, folk tales, gappy transcripts. Register: grief, quiet dread,
faded grandeur, machines outliving their makers, persistent hope.

**Binding implications**
- Palette: iron, oxidised rust, bronze, soot/ash greys, bone/parchment off-whites, low warm candle/coal light.
- Materials: riveted, pitted metal frames with worn edges; aged stone or dark wood panels; parchment/vellum insets for
  journal/handbook/lore; small brass fittings (bolts, cog corners) only on Jonas-tech screens (machines, translocators).
- Lore screens are archival artefacts: ledgers, resonator recordings, tapestries.
- MUST NOT invent canon (Rust World landscape, Seraph or player origin, what the Machine did). No occult or demonic
  imagery (canon is alchemical and mechanical). No teal as a generic accent (§4.1).

## 3. Design tokens (single source of truth)

### 3.1 Sources

| Group | C# (`BetterUIX.Controls/Theme/UixTheme.cs`) | JSON key (kebab-case) | CSS variables (`playground/js/theme.js`) |
|---|---|---|---|
| Colours (17) | `UixColorTokens` | `colors.*` | `--uix-color-{key}` |
| Spacing | `UixSpacing.Base`, `Get(step)` = step x base | `spacing.base` | `--uix-space-base`, `--uix-space-{step}` (`SPACE_STEPS`, `.` -> `-`) |
| Radii | `UixRadii` Sm/Md/Lg/Full | `radii.sm/md/lg/full` | `--uix-radius-{none,sm,md,lg,full}` |
| Elevation | `UixElevation.Levels[0..4]`, `Sample(level)` | `elevation.levels[]` | `--uix-elevation-{0..4}` |
| Typography | `UixTypography`, `UixFontSizes` | `typography.*` | `--uix-font-*`, `--uix-weight-*`, `--uix-text-{size}`, `--uix-line-height` |
| Motion | `UixMotion`, `Seconds(UixDuration)` | `motion.*` | `--uix-motion-{fast,normal,slow}`, `--uix-ease-{standard,emphasized}` |
| GuiStyle bridge | `ApplyToGuiStyle`, `UixGuiStyleBridge` | `apply-to-gui-style` | n/a |

Derived CSS (computed from C# recipes, never hand-set): `--uix-btn-*`, `--uix-card-*`, `--uix-slot-*`, `--uix-slot-tint-*`.
Colour expressions available in style JSON: `lighten`, `darken`, `alpha`, `multiply-alpha`, `mix` (`UixColorExpression`).

- Draw code MUST read tokens from the active theme (`UixRuntime.Current.Theme`) or a registered style class. Colour
  literals are allowed **only** inside palette definitions (preset JSON, `UixDefaultTheme`, the fixed art palettes in the
  §3.2 note) and are **never** allowed in draw code (root `CLAUDE.md`). Style-class default builders derive from theme
  tokens (colour expressions are fine); the only literal defaults are the user-decided fixed looks in the §3.2 note.
  Known deviation: `UixOrnament.PanelEdgeColor` (`UixOrnateButtonStyles.cs`, black at .55) is a literal applied while
  building the ornate panel layer, outside `UixOrnatePalette` and not overridable: move it into the palette on touch.
- Presets are JSON in `playground/themes/*.json` (+ `playground/theme.default.json`); never hard-code one preset's values.
  Every preset MUST keep working when the baseline evolves.

### 3.2 Colour roles (baseline preset: Ash & Blood)

`ash-blood` is the shipped default (`ThemeConfig.DefaultPreset = UixThemePresets.AshBloodId`). Fallbacks: an unknown
`preset` id in `betteruix-theme.json` falls back to `ash-blood` with a logged warning (`UixThemeConfigJson.Parse` resolves
against the `DefaultPreset` that `ThemeConfig.Select` passes); an invalid theme file runs on the built-in `ash-blood`
preset and the file is left untouched; only a raw `UixThemePresets.TryGet` lookup of an unknown id yields the code theme
`default`. Evolve Ash & Blood toward §2 (TODO-0221).

| Token | Ash & Blood | Role | Reserved for |
|---|---|---|---|
| `background` | `#151312` | Soot base | Screen / backdrop |
| `surface` | `#211c19f2` | Panels | Window bodies |
| `surface-raised` | `#2d2622` | Raised panels | Menus, cards, tooltips, popups |
| `primary` / `on-primary` | `#b07a43` / `#140f0c` | Bronze | Interaction and selection (the generic accent) |
| `secondary` / `on-secondary` | `#3a312b` / `#e8ddcc` | Iron | Neutral controls |
| `danger` / `on-danger` | `#a94e47` / `#fff1ea` | Blood | Danger only (§4.1) |
| `success` | `#7e8f57` | Lichen | Completion, healthy |
| `warning` | `#c29a4a` | Ochre | Caution (not storms) |
| `border` | `#4e433a` | Worn iron edge | Decorative separation only (§4.2) |
| `text` / `text-muted` | `#e8ddcc` / `#ab9c89` | Bone / ash | Body / secondary text |
| `focus-ring` | `#d0a15a` | Lit brass | Keyboard focus; GuiStyle link colour |
| `overlay` / `shadow` | `#090706b8` / `#070504` | Modal dim / elevation base | |

Fixed, non-themed palettes (allowed literals, user decisions): ornate button palettes (`UixOrnatePalette`,
`playground/ornate-palettes.json`); main-menu credit names/headings (white, `UixMainMenuStyles`).

### 3.3 Spacing scale

Base 4 (all shipped presets). Use the **step**, never a raw number, in new code: `theme.Spacing.Get(step)` in C#,
`var(--uix-space-{step})` in CSS.

| Step | px | Name | Use |
|---|---|---|---|
| 0.5 | 2 | hair | Row gap inside a toast, scrollbar edge inset, ring offset |
| 1 | 4 | xxs | Badge/chip inner gap, scroll gutter gap, inset padding (compact shell), tooltip pad-y |
| 1.5 | 6 | xs | Card inner gap, shell title-to-content gap |
| 2 | 8 | sm | **Default gap between related items**: icon-label, button row, tooltip pad-x/offset, toast stack, footer gap in modals; Sm-input pad-x |
| 3 | 12 | md | Md-input / Sm-button pad-x, modal title pad-y, toast pad-y, alert pad-y, scroll view gutter |
| 4 | 16 | lg | Md-button pad-x, column gap (standard layouts), group-to-group gap, modal/screen margin |
| 5 | 20 | xl | Card padding, modal body padding, toast screen margin |
| 6 | 24 | 2xl | Lg-button pad-x, section separation in large windows, **main-menu gutter** |
| 8 | 32 | 3xl | Page-level separation; also the main-menu bar height and cull margin |

Other steps in `SPACE_STEPS` (2.5, 7, 9-24) exist for **sizes** (control heights, widths), not gaps.

### 3.4 Radii

Per preset; odd values are allowed **only** here (they are tokens, not spacing). Ash & Blood / Ember & Ash 3/4/7, Grave
Moss 3/5/8, Rustbound 2/3/5, code default 4/6/10. Role: `sm` small parts (chips, inputs inside wells, element BG via
bridge `ElementBGRadius`), `md` buttons Sm/Md and inputs, `lg` cards, modals, Lg buttons, dialog BG (bridge
`DialogBGRadius`), `full` pills (clamped by the renderer). New code MUST NOT use literal radii.

### 3.5 Elevation

| Level | Role | Ash & Blood blur / y / alpha | Code default |
|---|---|---|---|
| 0 | Flat, pressed | 0 / 0 / 0 | 0 / 0 / 0 |
| 1 | Controls, cards at rest, slider/switch thumbs | 4 / 1 / .45 | 3 / 1 / .30 |
| 2 | Hovered controls, raised cards, tooltips, static menus | 10 / 3 / .50 | 8 / 3 / .35 |
| 3 | Popovers (select/menu popups), toasts | 18 / 8 / .55 | 16 / 8 / .40 |
| 4 | Modal cards | 30 / 14 / .60 | 28 / 14 / .45 |

Fractional levels interpolate (`UixElevation.Sample`) and are allowed only while animating. Shadow colour = `shadow`.
Known deviation: the item-tooltip card uses elevation 3 (`UixItemTooltipLayout.CardElevation`) where the tooltip role is
2 (D22).

### 3.6 Typography tokens

| Token | px (unscaled) | Role |
|---|---|---|
| `xs` | 13 | Non-essential meta and badges only |
| `sm` | 15 | Secondary text, Sm controls, dense tables; **minimum for essential text** |
| `base` | 17 | Body, Md controls |
| `lg` | 20 | Lg controls, sub-headings, **window and modal titles** (`UixModal.TitleFont`, title bars) |
| `xl` | 24 | Section headings on full-screen menu / pause / loading screens; never window titles |
| `2xl` | 30 | Screen titles (one per full-screen screen) |

Weights: body Normal, heading Bold, button Medium (`UixTypography.ResolveFace`; Medium is selected by family
`Alegreya Sans Medium`). Line height 1.35. `decorative-font-family` (`Lora`) is **not shipped**: MUST NOT be used until
TODO-0020 resolves (headings use Alegreya Sans Bold). Known deviation (TODO-0020): the GuiStyle bridge still writes it
to `GuiStyle.DecorativeFontName` (`UixGuiStyleBridge.Apply`, default `UixTypography.DecorativeFontFamily = "Lora"`), so
vanilla elements that use the decorative font ask for an unshipped family. Mod-drawn text never asks for it (the discovery
banner moved to the heading face in wave 4, TY-01).

### 3.7 Motion tokens

Durations are per preset (code default, Ember & Ash, Ash & Blood, Rustbound 100/160/260; Grave Moss 110/180/300), so
code MUST use the token, never the number. Roles: `fast` (press, focus ring), `normal` (hover, state change), `slow`
(open/close, state-driven tint);
`easing-standard` ease-out (state transitions), `easing-emphasized` cubic-bezier(0.2, 0, 0, 1) (lift, open/close).
`motion.enabled = false` makes `UixMotion.Seconds` return 0: every animation MUST then snap (§12).

### 3.8 Public token contract (modder API, DES-0015)

| Surface | Exposes | Contract |
|---|---|---|
| Facade `BetterUixApi.CurrentTheme` / `ThemeChanged` | The whole `UixTheme` record | Public API: renaming/removing any `UixTheme` member or JSON key is breaking -> `BetterUixApi.ApiVersion` bump |
| Event bus `betteruix:theme`, `betteruix:theme-changed` | `name` + 11 colours: background, surface, surfaceRaised, primary, onPrimary, text, textMuted, border, success, warning, danger | Keys are frozen; new tokens are additive only |
| `BetterUixApi.RegisterStyle` | Mod classes `{modid}:{name}` | Built-in class names never contain `:`; renaming a built-in class breaks user style JSON: treat as breaking, note in `docs/MODDER-API.md` |

New tokens (e.g. `temporal`, `instability`, TODO-0224) MUST be added to `UixTheme` + every preset JSON + `theme.js` + sync
test + `docs/MODDER-API.md` (if exposed) in one change.

## 4. Colour and contrast

### 4.1 Semantic reservations (MUST)

| Hue | Only for | Notes |
|---|---|---|
| Teal / blue-green | Temporal things: stability gauge, gears, translocators, rifts | Needs token `temporal` (TODO-0224) before first use; never a literal |
| Rust-orange | Instability, storms, state-driven tint (§5.3) | Token `instability` (TODO-0224); distinct from `warning` ochre |
| `danger` | Damage, death, destructive actions, errors | Not decoration, headings, brand, "mood", **not close-button hover** (App. A D8) |
| `primary` bronze | Interaction and selection | Where other UIs use blue |
| Category hues (nutrition etc.) | Need their own non-semantic tokens | Borrowing `danger` / `focus-ring` for categories is a known deviation |

Resolved (audit CO-06, wave 5): the registered `badge.count` (`UixFeedbackStyles`, `UixBadgeVariant.Count`) uses the
neutral count look (§10.1: `surface-raised`, `text-muted`, pad-x 6, min width 20) like the nav count pill
(`UixNavigationStyles.Count*`); its 2 px cut-out ring is the `surface` colour.

### 4.2 Floors (MUST)

| Element | Minimum (WCAG 2.x) | Measured against |
|---|---|---|
| Body / essential text | 4.5:1 | Composited background (surfaces carry alpha) |
| Large text (>= 24, or >= 19 bold) | 3:1 | same |
| UI boundaries, state indicators, icons that carry meaning | 3:1 | Adjacent colour |
| Disabled labels | 3:1 against the disabled fill (§4.4) | Disabled fill composite |
| Decorative borders, dividers | none | n/a |

- A control's boundary or state MUST NOT rely on `border` alone (~1.7:1 in every preset): add a fill difference, a
  stronger edge or an icon.
- Texture, vignette and state tint MUST be re-measured at their strongest.
- Use the contrast badges in the Tokens view (playground and showcase) while designing. Palette contrast fixes are
  tracked in TODO-0223.

### 4.3 Per-preset contrast table [C]

Method: `surface` composited over `background` over black; foreground composited over that; WCAG relative luminance via
`UixColor.ContrastRatio` (`BetterUIX.Controls/Theme/UixColor.cs`). There is no standalone script: a change that edits a
preset or a [C] number MUST request (from `testcase`) a unit test that reproduces the affected [C] numbers with
`UixColor.ContrastRatio` on the composited colours. Filled pairs use the base fill (gradients shift by <= 8 %). Re-run
when a preset changes.

| Pair | `default` | `ember-ash` | `ash-blood` | Verdict |
|---|---|---|---|---|
| text / surface | 17.10 | 13.67 | 12.64 | OK |
| text-muted / surface | 6.96 | 6.59 | 6.34 | OK |
| primary / surface (as text or UI) | 4.00 | 5.42 | 4.61 | `default`: large/UI only |
| danger / surface | 4.74 | 3.62 | 3.12 | ember/ash-blood: large/UI only |
| danger / surface-raised | 3.96 | 3.17 | **2.74** | ash-blood: never danger text on raised surfaces; use an `on-danger` chip |
| success / surface | 7.83 | 6.10 | 4.81 | OK |
| warning / surface | 8.31 | 8.88 | 6.47 | OK |
| focus-ring / surface | 5.98 | 8.87 | 7.21 | OK |
| border / surface | 1.71 | 1.63 | 1.77 | Decorative only |
| on-primary / primary | 4.47 | 5.78 | 5.18 | `default` 4.47: Md+ labels only (frozen, TODO-0056) |
| on-secondary / secondary | 14.27 | 11.51 | 9.46 | OK |
| on-danger / danger | **3.76** | 4.55 | 4.92 | `default` fails body (frozen, TODO-0056) |
| GuiStyle `DisabledTextColor` (text-muted a.6) | 3.32 | 3.18 | 3.15 | OK (3:1) |

Rustbound / Grave Moss (playground only) behave like Ember & Ash; check before shipping them (TODO-0057).

### 4.4 Disabled formula (MUST)

With element opacity `o`, parent `P`, fill `F`, label `L`: `Fd = over(F, P, o)`, `Ld = over(L, Fd, o)`;
**contrast(Ld, Fd) >= 3.0**. Current recipes [C], ash-blood:

| Recipe | Result | Status |
|---|---|---|
| Filled (`button.primary`/`danger`) at opacity .5 | 1.65 (default 3.65) | **Fails** -> use the neutral disabled recipe below |
| Ghost disabled (`text-muted` at opacity .5) | 2.59 | **Fails** -> `text-muted` at opacity >= .6 (3.15) or `text` at .5 (4.14) |
| Secondary at opacity .5 | 3.91 | OK |
| Plain `text` at opacity .5 | 4.14 | OK |

Standard disabled opacities: element .5 (`UixFormStyles.DisabledOpacity`, `UixSelectionStyles.DisabledOpacity`), non-text
parts .4 (`DisabledPartOpacity`), disabled `text-muted` text .6 (`UixFormStyles.DisabledMutedOpacity`); card .6 is a
deviation. Any disabled **text** must still pass the formula.

Neutral disabled recipe for filled variants: fill `surface-raised`, label `text-muted`, elevation 0, no opacity fade
(5.56:1 [C]), `UixButtonStyles.NeutralDisabled` (App. A D7; implemented in wave 5, audit CO-04): the Disabled state of
`button.primary` and `button.danger`. Muted text at `DisabledMutedOpacity` .6: `button.ghost` (and `button.close`),
`nav.item`, `tabs.item`, `tabs.segment`, `label.muted` (toggle descriptions follow it while the control fades to .5).
New filled controls MUST use the neutral recipe, never an opacity-only disabled state. Controls that fade as a whole keep
their `text-muted` text at `label.muted`'s Disabled opacity (.6) via `UixFormStyles.DisabledMutedFade` (the element fade
rescaled): `UixSegmented` labels (track and thumb .5), disabled list rows' subtitle and meta (title .5), menu rows'
shortcut, the chip's remove mark (the chip label is `text`: 4.03:1 at .5). Ash & Blood: segmented 3.19, list subtitle
3.20, chip remove 3.05 (audit CO-04, done).

## 5. Materials, atmosphere and images

### 5.1 Allowed (static wear)

| Effect | How | Limits |
|---|---|---|
| Inner vignette | SDF shader `UixShapeStyle.VignetteColor` / `VignetteRange` (DES-0009) | Edges only; text area keeps its floor |
| Chamfered corners | Same shader (per-corner chamfer) | Frames and plates, not every chip |
| Grain, scratches, pitting, edge rust | Static raster under `BetterUIX/assets/betteruix/textures/gui/`, deterministic (no per-frame noise) | Opacity <= 25 % on frames/borders, <= 8 % on panel interiors, 0 under text areas; >= 2x raster (TODO-0222, App. A D26) |
| Rivets, brass fittings | Cairo/SDF or raster >= 2x | Jonas-tech screens only |
| Parchment insets | Lore/journal/handbook text areas | Ink >= 4.5:1 |
| Greeting-panel recipe | `surface` x .6, `border` x .7, 1 px, radius `md` (`mainmenu.greeting`) | Reused by `loading.panel`, `pause.panel`; reuse it for menu-level panels |

Every material MUST be a named style class (§14) or a theme-derived value so other presets re-skin it.

### 5.2 Banned

Decorative motion of any kind (flicker, jitter, shake, animated glitch, scrolling noise, pulsing glows), custom sound
cues, gore, body horror, skulls as decoration, screaming faces, occult symbols, jump scares, flashes, distorted text,
grunge over body text. Vanilla's own low-stability glitch effects stay vanilla's; we don't amplify them in UI.

### 5.3 State-driven tint (allowed, FEAT-0064, not built)

Frames cool and desaturate toward rust as stability falls or a storm approaches. Pure mapping (state -> colour transform)
in `BetterUIX.Controls`, unit-tested; frames/borders/vignette only, never text or semantic colours; own
`UixVanillaUiConfig` key (default true); eases over `slow` on state change, no continuous animation, instant when
`motion.enabled = false`; maximum strength: mix <= 30 % toward `instability` and desaturate <= 40 % (App. A D26);
floors (§4.2) hold at maximum tint. Anchor: hotbar stability gauge (`UixHotbarHud`,
`UixHotbarLayout.StabilityPercent`).

### 5.4 Images and user art (MUST)

| Rule | Detail |
|---|---|
| Premultiply PNGs | Any PNG decoded via `CreateBitmapFromPng` + `surface.Image` arrives as **straight** alpha in a Cairo ARGB32 surface. Pass it through `UixPixelAlpha.Premultiply` (`BetterUIX.Controls/Rendering/UixPixelAlpha.cs`) before Cairo scaling, colour keying or upload (DES-0012 c28; pattern `MainMenuLogo.PrepareAlpha`). Open: TODO-0250 (BetterMods icons) |
| `UixPixelAlpha` is not snapping | It is premultiplied-alpha handling only. Pixel snapping is §8 / TODO-0220 |
| Never crop or re-frame user art | Scale uniformly (contain) and centre. "Fit to the screen" = the whole window, UI drawn over it (c18, c21). Exception: the animated main menu background is cover-fit (user decision 2026-12-09, §9.4) |
| Check the source first | Composite user art on a dark background before chasing a render bug (c20) |
| Size requests | Check a stated size/position against every earlier request for that art; if ambiguous, ask once with pixel sizes (c21) |
| Texture filtering | `linearMag: false` for text textures, `true` for icons/shapes/art |

## 6. Typography

| Register | Use | Font | Rules |
|---|---|---|---|
| Engraved / stamped | Window titles, section headers, system and machine text, menu bar | Alegreya Sans Bold / Medium; small caps + letter spacing MAY suggest engraving | Restrained; no faux-3D bevel |
| Body | Everything interactive or informational | Alegreya Sans Regular / Medium | Always plain |
| Ink / hand | Lore only | None shipped | Needs a decision first |

- Fonts: Alegreya Sans; weight selectable by the player. `BetterUIX/assets/betteruix/fonts/` ships all 14 static cuts of one
  release (Thin, Light, Regular, Medium, Bold, ExtraBold, Black, each + Italic; v2.004, OFL) via `FontRegistrar`; playground
  `css/fonts.css`. New fonts MUST be OFL-equivalent and added to all three plus §13.
- UI font weight (`UiFontWeight` / `UiFontItalic` in `betteruix-vanilla.json`, settings window Interface > BetterUIX, applied
  live in game and on the main menu): pure rules `UixUiFontWeights` (Controls). Cairo's toy API only knows normal / bold, so
  a weight is selected by its legacy family (`Alegreya Sans Thin` / `Light` / `Medium` / `ExtraBold` / `Black`; Regular and
  Bold are `Alegreya Sans` normal / bold). The theme and `GuiStyle.StandardFontName` keep the two ROLE families whatever the
  weight (body `Alegreya Sans`, medium role `Alegreya Sans Medium`); one postfix on `CairoFont.SetupContext`
  (`FontWeightPatch`, held by `ThemeHost` while a non-default choice is active, shared by the in-game and main-menu hosts)
  turns a role into the chosen cut when text is drawn or measured (`UixUiFontWeights.Remap`), so fonts created before a change
  follow it. Body -> the chosen weight; medium role (`MediumFontFamily`: buttons, labels) one step heavier (Thin -> Light,
  Light -> Regular, Regular -> Medium, Medium -> Bold, Bold -> ExtraBold, ExtraBold / Black -> Black); body bold -> Thin ->
  Regular, Light -> Medium, Regular -> Bold, Medium -> ExtraBold, Bold / ExtraBold / Black -> Black; medium bold -> the bold
  rule applied to the medium weight. Italic applies to both roles. Other families are never touched. Default Regular upright =
  the look before the picker (no patch installed). The picker is disabled while another font replaces Alegreya Sans (language
  fonts below, or a font the player set). A change redraws at once (`UiFontLive`): a new theme instance (BetterUIX views
  re-bake), `MarkAllDialogsForRecompose` on the vanilla composers, vanilla's stack-size number cache, and on the menu the sidebar.
- Language fonts (`LanguageFonts` in `betteruix-vanilla.json`, default true): Alegreya Sans covers Latin and Cyrillic only, so
  these languages use their own family for body, medium role (no Medium cut) and decorative text, in game and on the main menu:

  | Language | Family (`assets/betteruix/fonts-lang/<code>/`) | Cuts | Vanilla's font (fallback) |
  |---|---|---|---|
  | `ja` | BetterUIX Sans JP | Regular, Bold | meiryo |
  | `ko` | BetterUIX Sans KR | Regular (Cairo synthesises bold) | Malgun Gothic |
  | `zh-cn` | not shipped (BetterUIX Sans SC) | - | Microsoft YaHei Light |
  | `zh-tw` | not shipped (BetterUIX Sans TC) | - | Microsoft JhengHei UI Light |
  | `th` | BetterUIX Sans Thai | Regular, Bold | Leelawadee UI Semilight |
  | `ar` | none: the system's `sans-serif`, base and decorative | - | - |

  Chinese starts at rule 5: its fonts would more than triple the mod's size, so they are added only on request
  ([ADDING-CHINESE-FONTS.md](ADDING-CHINESE-FONTS.md)); a `zh-*` folder that is there is used (rule 4).
  Arabic has no family of its own: the system font has every joined letter form the next point needs. Rules (`UixLanguageFonts.Decide`, Controls; host `ThemeHost.FontPlan`), first match wins:
  1. The language is the one whose text is loaded (`Lang.CurrentLocale`), never `ClientSettings.Language`: vanilla loads the
     configured language again on each world join, but reads its font settings only once at process start.
  2. A font the player set (`ClientSettings.DefaultFontName`) wins. The names vanilla writes itself (`sans-serif` and the fonts
     in the table) are not a player's choice, so English after Japanese is Alegreya Sans again without a restart. A start-up
     `GuiStyle` font of another origin wins too, for a table language or Arabic only if it has the script.
  3. Arabic: `sans-serif` for base and decorative text, not an automatic start-up font: vanilla's switch to Arabic changes only
     the decorative setting, so the base font can still be the previous language's (meiryo), and the start-up decorative one Lora.
  4. The table's family, if its files register, Cairo finds it and it draws the script's characters (`UixGlyphCheck`; measuring
     Latin text proves nothing).
  5. Vanilla's font for that language if installed, else `sans-serif` for base and decorative text (never the start-up font: it
     can be another language's, or the player's without the script). The reason is logged once; a missing shipped font also as a warning,
     a missing Chinese one (`UixLanguageFont.Shipped` false) not.

  Only the active language's folder is copied to the cache and registered (`BetterUIX/Fonts/LanguageFonts.cs`, `UixFontFiles`).
  BetterUIX family names MUST NOT be written to `ClientSettings`: without the mod the game could not draw its text. Off = the
  behaviour before language fonts (start-up font in game, Alegreya Sans on the main menu).
- Arabic text (`ArabicText` in `betteruix-vanilla.json`, default true): Cairo's toy API draws one glyph per character from left to
  right, so every string is exchanged on its way into Cairo for its presentation forms in visual order (`ArabicTextPatch`: prefixes on
  `Context.ShowText` / `TextPath` / `TextExtents`; rules `UixArabicText`, `UixBidi`). Vanilla, BetterUIX and other mods get it alike.
  - Draw and measure logical text, a whole line in ONE string. Never call `UixArabicText` in a control, never store its result, never
    draw a label letter by letter or word by word (the pieces cannot join or change places).
  - Right to left is decided per paragraph: `Lang.CurrentLocale` is a right-to-left language and the paragraph has Arabic. Rich text
    parts and wrapped lines follow it, and more than one line is lined up on the right of the widest one. Windows are NOT mirrored:
    labels, icons and controls keep their places, and spaces at the ends of a string stay on their side.
  - A text field that draws its own caret takes it from `UixArabicDrawing.CaretX`.
- Italic MAY be used in every language: Cairo borrows no characters from another font, and a font's italic cut can lack a script its
  upright cut has (Arial, Segoe UI and Times New Roman: Arabic, drawn as boxes). Such a string is drawn and measured upright, whole;
  strings the italic cut can draw keep their italics (Latin, Cyrillic, and CJK / Thai, which Windows slants). Decided from pixels per
  face and character (`UixUprightText`, `UixGlyphCheck.NeedsUpright`), by the patches of `ArabicText` (same switch), for vanilla,
  BetterUIX and other mods. Never test for a language or font name.
- Text in a language that is not the loaded one (a language's own name, `Lang.GetL`) MUST get its font from `ThemeHost.FontForText`,
  a paragraph from `ThemeHost.TextIn` (font and line-break rule), measured and drawn in that font; ask only for text about to show,
  because it can load a font. Rule: `UixLanguageFonts.ForText` (keep the UI font when it has every character).
  Text without a language (a name): `UixTextScript.LanguageOf` tells it by its characters.
- Font objects MUST come from `UixFonts.Create(theme.Typography, size, weight)`; game fonts (`CairoFont.WhiteDetailText`
  etc.) only where the element stays vanilla-drawn (tier A/B). Main-menu, loading and Mods screen text uses
  `MainMenuUi.Font(size, weight)` (`UixFonts.Create` on `MainMenuUi.Theme`, whose families fall back to the game font only
  when Cairo cannot resolve them); vanilla sizes kept there until TY-05 (`MainMenuUi.DetailFontSize` = 14 for the bar).
- **Sizes MUST be tokens** (`theme.Typography.Sizes.Get(UixTextSize.*)` / `var(--uix-text-*)`). Literal sizes only from
  the exception table.

| Exception | Size | Why | Status |
|---|---|---|---|
| Vanilla `GuiStyle` fonts in tier A/B elements | Detail 14, Small 16, Smallish 20, SubNormal 24, Normal 30, Large 40 | Vanilla-locked; bridge deliberately does not map font sizes | Allowed |
| Main-menu bar login/version text | 14 (`GuiStyle` Detail) | Vanilla-locked bar | Allowed; playground MUST match (13 today is drift) |
| Slot tag price text (`UixSlotTagLayout`) | 12 (was 10) | Fits a 48 px vanilla slot; 14 px tag kept (the centred line box leaves the ink inside); tooltip repeats the price | Allowed, non-essential; at the hard floor since wave 4 |
| Firepit output text, more than `FirepitOutputTextMaxLines` lines (`UixMachineDialogs`) | xs 13 (else sm 15) | Vanilla shrinks the long output to fit its box; the lift comes from the shrunk font | Allowed (above the 12 hard floor) |
| Ornate button labels (`UixOrnateButtonStyles.Metrics`) | Sm 13 / Md 17 / Lg 21 | Approved art: label ~38 % of the ornate heights 33 / 44 / 55 | Md 17 and Lg 21 allowed as art metrics (App. A D25); **Sm 13 is a deviation for essential labels**: essential actions use ornate Md+ until Sm is raised to 15 |
| Worlds badges / tab count (`WorldsBadge`, `WorldsPanels`) | xs 13 | Token since wave 4 (TY-02); was 11 | Resolved (CSS badges / counts on `--uix-text-xs` too) |
| Loading / pause / main-menu literals 14/16/20/24, chat 16 | | | **Deviation**: map to nearest token on touch |
| Cinematic title card title (`UixTitleCardStyles.TitleSizeFactor`) | `2xl` x 1.6 (48) | Display text of a full-screen card, above the token ramp; derived from the token, so presets scale it | Allowed (FEAT-0078); the subtitle is the `lg` token |

- Floors: essential text >= `sm` (15); `xs` (13) only for non-essential meta (and the firepit long-output exception); nothing
  below 12.
- Shrink-to-fit MAY scale display labels (ornate buttons, titles) by at most 15 % and never below their role's floor;
  then ellipsis (`UixTextFit.DisplayLabel`; `PauseText` uses it since wave 4, the 60 % shrink is gone).
- Button and tab widths come from their labels measured at the font actually drawn (the player's UI font weight included:
  Cairo measuring goes through the weight remap). A design width is a minimum, never a cap: `UixRowFit` (pure,
  `BetterUIX.Controls/Controls/UixRowFit.cs`; playground `rowGrow` / `rowFit` / `rowPlace` in `js/controls-consts.js`) grows each
  item to its content (`Grow`) and squeezes a row that does not fit its container (`Fit`: spare room first, the content width only as
  a last resort, which is the only case left for the ellipsis); `Row` does both for a dialog button row and places it (left group,
  centred middle, right group). A dialog may widen to hold its grown row instead of squeezing it. A window that bakes such widths
  recomposes when the theme instance changes (a font-weight change makes a new one); in-game dialogs re-measure on their next compose.
  Used by the Worlds window footer, back button and Singleplayer / Multiplayer tabs, the vanilla Worlds tab strip, the world edit
  screens (footer, back button, maintenance actions), the text dialogs (sign, sign post, books, journal, confirm), the handbook, the
  character creation / barber window, the barrel Seal button and the waypoint dialogs. Deliberately fixed: icon-only buttons and
  arrows, pagination squares, full-width column / stacked buttons, ornate display labels (shrink first, above).
- Text fit (one policy): wrap body text; single-line labels ellipsize with `…` (U+2026) and show the full text in a
  tooltip (`TitleBarTitleTooltip`, `UixNavItemLayout`); never truncate silently, never drop items silently. The one
  helper is `UixTextFit` (`BetterUIX.Controls/Controls/UixTextFit.cs`, pure): `Truncate`, `Label` (ellipsis + tooltip text),
  `DisplayLabel` (shrink <= `MaxShrink` 15 % to `MinDisplaySize`, then ellipsis), `TooltipFor`; rows of chips share their
  width with `UixChipLayout.ShareWidths` and a fixed-width `UixChip` ellipsizes its label with a tooltip (Worlds filter
  chips). Cuts fall on text-element boundaries (a surrogate pair or a base + combining mark is never split); when not even the
  ellipsis fits the result is "" (still flagged, the full text in the tooltip). ASCII `"..."` is not an ellipsis
  (`ModsPaint.Ellipsis` and the library strings use U+2026; the glyph is in Alegreya Sans, the game's Lora / Almendra / Montserrat
  and the system "sans-serif" fallbacks). The Mods screen records its cut texts in `ModsTextTips` (drawn text rect + full text) and
  shows them on hover. Cut texts register their drawn rect and full text with `UixTextTips` each frame (`AddCut`); a screen
  with several painters shares one `UixTextTipHost`. Never create a `UixTooltipPresenter` per text.
- Measurement (one method): unscaled width = `ceil(UixTextTexture.Measure(...) / scale)` (pattern `UixLabel`, `UixAlert`,
  `UixToasts`); wrap width in device px = `floor(unscaledBox * scale - 2 * pad * scale)`; text textures carry 2 device
  px of width slack (`UixTextLayout.WidthSlackPx`). The `+1` variant in some tier C windows and `GetTextExtents`
  measuring are deviations.
- Containers sized by design (not by measurement) MUST leave >= 4 unscaled slack for Cairo-vs-browser metric
  differences, and text fit MUST be verified in game, not only in the playground.
- Static vs dynamic text (MUST): a converted window whose surface is a `UixCard` or any other per-frame Uix element holds
  no static elements (`AddStaticText`, `AddStaticCustomDraw`): `GuiComposer.Render` draws the composer's static texture
  first and the interactive elements after it, so the card paints over them. Text there is `AddDynamicText` /
  `AddUixLabel` (§15), or `AddUixStaticText` (`UixStaticText`: a themed `GuiElementStaticText` drawn per frame through its
  style class, default `label`) where vanilla code or other mods look the window's static texts up (TODO-0370).
- Dynamic text clips to its bounds (static text does not): a label converted from static text gets width slack and at
  least one line of height, or its last glyph / descenders are cut. The pattern is `UixJsonDialogLayout.LabelTextRect`:
  width + `LabelGap` (8) x size multiplier to the right (the text is left-aligned, the slack is empty), height at least
  one line, centred on the laid-out row.
- Vertical placement: single-line labels centre the line box (half-leading from `UixTextLayout`); all-caps labels centre
  on cap height (`UixOrnateButtonStyles.LabelTop`); mixed runs share a floored baseline. Vanilla
  `GenTextTexture(text, font, maxWidth)` is banned (DES-0001 c4).
- Strings: localised via `BetterUIX/assets/betteruix/lang/en.json`, kebab-case keys grouped by area. The controls
  library's own strings go through `UixStrings.Text(key, englishDefault)` (`BetterUIX.Controls/Core/UixStrings.cs`, keys in
  the `controls--block` of `en.json`, `controls-*`); the default is used when the key has no translation.
- Lang fallback helpers return the unformatted template (`UixLang.Template(key, fallback)`,
  `BetterUIX.Controls/Core/UixLang.cs`) and the caller formats it with the real arguments; never `Lang.Get(key)` without
  arguments for a template with placeholders (the game's `string.Format` with no arguments throws inside it and logs an
  error on every call). A label the game translates too uses `UixLang.OwnOrGame` (our text for the language, else the game's).
  On the main menu before the first world the game has none of our keys: `UixLang.Files` (`UixLangFiles`, set by `MainMenuHost`)
  then reads our own lang files. So a text shown on the menu MUST go through `UixLang` / `UixStrings`, never `Lang.Get("betteruix:...")`.
- Capitals and small caps go through `UixLetterCase` (Turkish i, German sharp s; a label with Arabic, CJK, kana, hangul or Thai letters is
  drawn whole at full size), never `ToUpperInvariant` on a visible label.
- Text sent to chat or returned from commands is VTML: a raw `<` starts a tag and swallows the rest. Escape plain text
  (mod ids, owner names, method names, report lines) with `UixVtml.Escape` / `EscapeLines`
  (`BetterUIX.Controls/Core/UixVtml.cs`); chat lang strings carry no raw `<`, `>` or `&`. Log output stays plain.

## 7. Layout and spacing

### 7.1 Grid rule (MUST)

- Gaps, padding and control sizes come from the spacing scale (§3.3) or a named constant listed here. All such values
  are multiples of 2. Gaps between groups SHOULD be whole steps (multiples of 4); half steps (2, 6) are for tight
  internal gaps.
- Odd literals (3, 5, 7, 9, 15, 25, 33 ...) are banned in new code. Allowed odd values: radii tokens; vanilla-locked
  numbers (slot padding 3 / pitch 51, sidebar 303, vanilla lanes); `UixFeedbackStyles.CalloutAccentWidth` 3,
  `UixFormStyles.RadioDotInset` 3, `CountBadgePaddingX` 5; ornate heights Sm 33 / Lg 55 and ornate label sizes 13 / 21
  (approved art). This list is the allow-list for new code, **not** an inventory of existing code. Known odd-value
  deviations in existing code (migrate on touch): `UixTitleBarMovableLayout.HitSlop` 3, `UixSelectionStyles.TrackPadding`
  3, `UixSlotTagLayout.PaddingX` 3, `UixFeedbackStyles.CountBadgeOffset` 7, `UixModsScreenLayout.ScreenMargin` 15,
  `UixAlertLayout.IconOffsetY` 3, ornate
  internals (`UixOrnateButtonStyles.Metrics` cut 7, inset 3.25 and the like beyond the approved heights/labels).
- Vanilla-copied literals stay in unscaled units with a comment naming the vanilla source.

### 7.2 Padding per element family

New padding MUST be expressed as a spacing step (`theme.Spacing.Get(n)` / `var(--uix-space-n)`) so it follows
`spacing.base`; const literals do not. Existing const paddings below are migrated on touch (App. A D21); the compact
shell constants stay fixed (DES-0012).

| Family | Padding | Source |
|---|---|---|
| Panel (`panel`) | 16 (step 4) | `UixPanel.DefaultPadding` |
| Alert / callout | x 16, y 12 | `UixAlertLayout.PaddingX` / `PaddingY` |
| Button Sm / Md / Lg | x 12 / 16 / 24 | `UixButtonStyles.Metrics` |
| Input Sm / Md | x 8 / 12 | `UixFormStyles` input metrics |
| Chip Sm | l 8, r 4; Md 10 / 10 | `UixFeedbackStyles` |
| Badge | x 8 (count badge 5) | `UixBadges` |
| Tooltip | 8 x 4 | `UixTooltip` |
| Toast | y 12, l 16, r 12 | `UixToasts` |
| Card | 20, inner gap 6 | `UixCard` |
| Modal | title y 12, l 20, r 12; body 20 | `UixModal` |
| Compact dialog shell (tier C) | outer 10, inset 4 | `UixDialogShellLayout.Padding`, `InsetPadding` |
| Main-menu screens | gutter 24 | menu layouts (`UixMainMenuScreenLayout`, `UixWorldsWindowLayout`, loading, pause); deviations: `UixModsScreenLayout.ScreenMargin` 15, `UixSettingsModel.ScreenMargin` 20 |

**Dialog outer padding standard:** compact shell 10 for converted vanilla windows (DES-0012); 20 for standalone modals and
cards; 24 for full-screen menu screens. Pick by family, never mix within one window. Constants:
`UixGapRoles.CompactPadding` / `CardPadding` / `MenuGutter`. The death screen is a card (`UixDeathScreenLayout.Padding` =
`CardPadding`; kept as card (2026-12-08)).

### 7.3 Gap roles (one shared set)

The same role MUST use the same value. The shared set lives in `UixGapRoles` (`BetterUIX.Controls/Vanilla/UixGapRoles.cs`,
next to `UixDialogShellLayout`; playground `GAP_ROLES` in `interfaces.js`); layouts reference it, and a per-layout constant
may only be a named alias of its role (App. A D18).

| Role | Compact shell | Standard / menu | Constant |
|---|---|---|---|
| Scrollbar gutter gap (content to bar) | 4 | 4 | `ScrollbarGutter` |
| Button-to-button in a row | 8 | 8 | `ButtonRow` |
| Switch/checkbox to its label | 8 | 8 | `SwitchLabel` |
| Section to section | 10 | 16 | `CompactSection` / `StandardSection` |
| Column to column | 10 | 16 (menu 24) | `CompactColumn` / `StandardColumn` / `MenuColumn` |
| Content to footer | 10 | 16 | `CompactFooter` / `StandardFooter` |
| Title bar to content | 6 (`ContentGap`) | 12 | `CompactTitleContent` / `StandardTitleContent` |

The creative tool, spawner and system dialogs use `CompactFooter` 10 like every compact shell (user decision 2026-12-08;
was 16, their footers moved up 6 px).

Known button-row deviations (`ButtonGap` and kin): Mods screen / mod manager 6 (`UixModsScreenLayout`,
`UixModManagerLayout`), main menu and pause 10 (`UixMainMenu.cs`, `UixPauseMenu.cs`), BetterMods 14 / prompt 12
(`UixBetterModsScreens`), loading panel 20 (`UixLoadingScreen` `PanelButtonGap`). They are resolved with D18: move to 8,
or (for the vertical ornate menu stacks) a named menu-stack role added to this table.

### 7.4 Control size ramp and hit targets

| Size | Height | Font | Radius | Use |
|---|---|---|---|---|
| Sm | 28 | `sm` | `md` | Toolbars, dense rows, secondary actions |
| Md | 36 | `base` | `md` | **Default**; inputs, selects, footer actions |
| Lg | 44 | `lg` | `lg` | Hero actions; equals ornate Md (44), the shared main-menu / loading / pause button height |

Fixed parts: checkbox 18, switch 36 x 20 (thumb 16, inset 2), slider 20 (track 6, thumb 18), menu item 32, pill tab 32,
vertical tab 36, chip / badge 22, count badge 18, close button 28, table header 36.

**Hit targets (MUST)**
- Hit area >= drawn area, never smaller. Hit slop MAY extend it (`UixTitleBarMovableLayout.HitSlop`); slop MUST NOT
  overlap a neighbour's hit area.
- Minimum effective hit (incl. slop): 24 x 24 for icon/compact controls, 28 for close buttons (24 for the compact close
  in 26 px title bars and the greeting, §10.7), 36 tall for a dialog's primary action (use Md or Lg; Sm is never the
  primary action).
- `PointInside` ignores `renderOffset`: when a control draws offset, offset the hit rect too. Hit tests use the same
  snapped rect as the draw (§8). Cairo-baked controls hit-test the rect their texture is drawn on (`UixHitTarget.Snapped`
  at the render position, `UixHitTarget.Contains` half-open), not vanilla's fractional, right/bottom-inclusive
  `Bounds.PointInside`; hover, press and release use that one rect. A grid of small parts (colour swatches 22, gap 6)
  reaches the minimum by splitting each gap between neighbours (half each, hit 28) and adds no slop past its host's edges.
- Fixed parts drawn below 24 (switch track 20 tall, checkbox 18, slider 20, chip 22, chip-remove 16/18, count badge 18,
  colour swatch 22, version picker trigger 22)
  are exempt from the 24 minimum **only** as drawn parts: their effective hit area MUST reach 24 by including the
  label (switch, checkbox and radio rows toggle on a label click), by hit slop, or by the row they sit in (slider: the
  full control row). Chip-remove reaches 24 x 24 through slop that never overlaps a neighbouring chip (on a selectable
  chip the remove hit wins over the chip body); a count badge is not interactive (App. A D27).
- Exception (2026-12-08, App. A D27): the number-editor step halves stay 17 x (H/2 - 1), vanilla-locked
  (`UixNumberEditor`), below the 24 minimum; keyboard Up / Down and the mouse wheel (with the Ctrl / Shift multipliers) are
  the larger alternatives.

### 7.5 Dialogs: sizing, clamping, shell

| Kind | Width | Height | Clamp |
|---|---|---|---|
| Modal (`UixModalDialog`, Worlds modals) | 360 `SmallWidth` / **480** `DefaultWidth` / 640 `LargeWidth` (`UixModalLayout`) | Content-sized; body scrolls above the clamp (`UixModalDialog`, pending DES-0014); Worlds modals keep the footer at the bottom and clip the body | Width and height <= viewport - 2 x 16 (`ScreenMargin`; `UixModalLayout.Width` / `ClampHeight`, `UixWorldsModalLayout.Card`) |
| Toast | 340 (`UixFeedbackStyles.ToastWidth`) | Content | 20 from the screen edge, stack gap 8 |
| Tier C window | Content-sized from its `*Layout` | Content-sized | Fully on screen; resizable windows snap to whole slots and remember size (`DialogSizeStore`, `UixDialogSizeMemory`) |
| Menu screen | From window size (§9.4) | From window size | Gutter 24 |
| Any window on ultrawide | Cap content width (SHOULD <= 1200 unscaled) | | Never stretch content across 32:9; key HUD stays inside the centred 16:9 column (width = 16/9 x height, App. A D26) |

- Modal presets by kind: forms and wide questions M, confirmations and messages S, wide content L. Modal footer: one row
  while it fits (left button, at least 8 gap, right group); otherwise every button gets a full-width row, primary on top
  and cancel last (`UixWorldsModalLayout.Footer`).
- Third-party popups that BetterUIX only repaints (BetterMods) keep their own geometry
  (`UixBetterModsPopupLayout.ConfirmWidth` 560). Approved as a D17 exception (2026-12-08).
- Tier C shell: title bar 26 (`UixThemedDialogTitleBar` with inline Movable switch), content top 32, padding 10, inset 4
  (`UixDialogShellLayout`, via `UixMachineDialogs.BeginShell` or the window layout). Keep vanilla composer keys and
  element keys/types vanilla reads (DES-0012).
- Footer button order: primary rightmost, then secondary to its left, destructive separated on the far left; Enter
  triggers primary, Escape cancels.
- One modal at a time (`UixOverlays`); popups layer above modals (§11). Customize Playstyle uses the frozen-parent dialog
  host `WorldEditView.PresentAsDialog`. `UixModalDialog` cannot open on the main menu (DES-0014).

### 7.6 Lists, nav and bounds

- Nav/side lists reserve fixed slots (count badge right-aligned in a shared column) and fit labels to the remaining width
  (`UixNavItemLayout`, `UixTabs.PreferredVerticalWidth`).
- Bounds inside `BeginClip`/`EndClip` are clip-relative (origin 0,0); scrolling sets a negative `fixedY` (DES-0012 c23).
- Re-placing bounds composed by someone else MUST go through `UixBoundsPlacement.PlaceFixed` / `ClearAlignment`
  (`Alignment = None` does not reset `absMarginX/Y`, c27).
- Anchor in-game windows with `EnumDialogArea` + offsets, never absolute screen coordinates. Exception: main-menu
  screens and the in-game pause menu (§9.4).
- Backgrounds draw at `DrawOrder -0.1` so text-field chrome (`-0.01`) and content sit above.
- Icon / slot rows (skill item grids, mode pickers) narrower than their dialog's content width (a wider caption or
  heading, or a minimum width) MUST be centred horizontally as one block, multi-line grids included, with their caption
  centred under them: the row via `UixSelectorDialogLayout.RowOffset` (visible slots centred with
  `UixPixel.CenterUnscaled`, R9; 0 when the row sets the width), the caption via `CaptionOffset` (`UixPixel.Center`, whole
  device px, R6; vanilla dynamic texts use `UixCenteredDynamicText`). Move the grid's bounds, not only its drawing, so hit
  tests follow. Applied: tool mode, WorldEdit scroll tool mode; the recipe selector centres its grid in a full-width well.

## 8. Pixel precision

### 8.1 Rules (MUST)

| # | Rule |
|---|---|
| R1 | **One rounding function**: `RoundHalfUp(v)` = nearest whole, halves up, computed exactly as `r = floor(v); v - r >= 0.5 ? r + 1 : r` (`UixPixel.RoundHalfUp`; never `floor(v + 0.5)`, whose addition rounds 0.49999997f up). It commutes with whole-pixel translation, so a label moving with its body by n px moves exactly n px. `MathF.Round` / `Math.Round` (banker's) and `(int)` truncation (incl. `scaledi`) are banned for device-pixel positions and sizes. Deliberate `floor`/`ceil` (wrap widths, measured widths) is allowed where §6 says so |
| R2 | **Snap edges, not centres**: `left = R(x)`, `top = R(y)`, `right = R(x + w)`, `bottom = R(y + h)`, `w = right - left`. Never round a centre and derive edges; never round `w` independently of `x` |
| R3 | **Line width**: `lw = max(1, RoundHalfUp(unscaledLw * scale))` for every border, divider, ring, caret, tick, indicator and icon stroke drawn in device px. No fractional or 0.5 px lines; minimums like `max(1.5, ...)` are banned |
| R4 | **SDF shapes** (`uixshape`): the border is drawn inside the shape edge (CSS border-box). Snap the rect (R2), pass the R3 width, no half-pixel offset |
| R5 | **Cairo strokes** are centred on the path: outline a snapped rect on the path inset by `lw / 2` (odd `lw` lands on .5, crisp). Prefer filling a snapped `lw`-tall rect for straight dividers |
| R6 | **Textures** (text, icons, baked art): top-left at `R(x), R(y)`; centring computes `R(cx - w / 2)` from the texture's whole-pixel size. Icons rasterise at `ceil(size * scale)` and are position-snapped exactly like text. Scroll offsets are rounded to device px (`UixScrollView`) |
| R7 | **No snapping while scale-animating** (popup open .96 -> 1, close .98, slider drag 1.08, modal rise): draw unsnapped while `abs(scale - 1) >= 0.0005`, snapped at rest (pattern `UixTextTexture.RenderScaled`) |
| R8 | **Snap once**, at the final device-pixel step (draw call or `Bounds()`), never twice. Layout (`*Layout`) works in unscaled floats |
| R9 | Values written to `fixed*` bounds are whole unscaled units: centring uses `floor((container - size) / 2)`. **Scope (user decision 2026-12-07):** whole unscaled units apply to tier C windows; screen-pixel menus (main menu, loading, greeting, Worlds, pause) snap edges in device px, then divide by the scale (`UixFixedBounds.OfScreen`), so their `fixed*` values may be fractional units while every edge lands on a whole device pixel |
| R10 | Glow/shadow surfaces pad by `ceil(blur + 1)` (Cairo surfaces are `(int)OuterWidth`) |
| R11 | Fractional design metrics (ornate rim 2.25, line 1.25) are rounded per scale with R3 at draw time; the playground mirrors the rounding |
| R12 | Cull with the 32 unscaled margin (`UixElement` `CullMargin`) |
| R13 | **Stacked pitch** (refines R2 for stacks): for stacked repeated elements of equal size (e.g. the main-menu button stack) round the element size and the gap **each** to whole device px first (`h = R(unscaledH * s)`, `g = R(unscaledGap * s)`), then position by accumulating the rounded pitch: `top(i) = R(origin) + i * (h + g)`. Snapping each element's edges independently (R2 alone) still yields uneven gaps (11/11/12/11/11 at scale 1.125). Centre or align the stack by its rounded total `n * h + (n - 1) * g`. Audit PX-06 |

### 8.2 Helper API (TODO-0220, `UixPixel`)

A public, Harmony-free static class `UixPixel` in `BetterUIX.Controls/Rendering/UixPixel.cs` (unit tests at GUI scales 1,
1.125, 1.25, 1.375, 1.5, 2), mirrored in `playground/js/pixel.js` (same names in camelCase, const block `PIXEL`). It
replaces the former copies of `RoundHalfUp` (`UixLegacyMath`, `UixWorldEditLayout`; `UixOrnateButtonStyles.RoundHalfUp`
stays public and forwards to it) and the ad-hoc hairline variants.

| Member | Returns |
|---|---|
| `float RoundHalfUp(float v)` / `double RoundHalfUp(double v)` | Nearest whole, halves up (R1), exactly: `r = floor(v); v - r >= 0.5 ? r + 1 : r` (not `floor(v + 0.5)`, which rounds 0.49999997f up) |
| `UixRect Snap(UixRect r)` / `Snap(UixRect r, float animScale)` | Edge-snapped rect (R2); the overload snaps only at rest (R7) |
| `float Line(float unscaled, float scale)` | `max(1, RoundHalfUp(unscaled * scale))` (R3); `0` when `unscaled <= 0` (no line) |
| `float StrokeInset(float lw)` (+ double) | `lw / 2` for Cairo outlines (R5) |
| `float Position(float v, float animScale = 1)` | `RoundHalfUp(v)` at rest, `v` while animating (R6, R7) |
| `float Center(float center, float size, float animScale = 1)` | `R(center - size / 2)` at rest (R6, R7) |
| `float CenterUnscaled(float container, float size)` (+ double) | `floor((container - size) / 2)` for `fixed*` bounds (R9) |
| `float SafeScale(float raw)` / `double SafeScale(double raw)` | `raw` when finite and > `MinScale` 0.01, else `FallbackScale` 1 (the one GUI-scale sanitiser, §9.1); the double overload serves bounds maths |
| `bool IsAtRest(float animScale)` | `abs(animScale - 1) < RestEpsilon` (0.0005) (R7) |
| `UixPixelStack Stack(float origin, float unscaledSize, float unscaledGap, float scale)` | R13 stack: `R(origin)`, `R(size * s)`, `R(gap * s)` each rounded first |
| `UixPixelStack` (readonly record struct `Origin`, `Size`, `Gap`) | `Pitch` = `Size + Gap`; `Start(i)` = `Origin + i * Pitch`; `Total(n)` = `n * Size + (n - 1) * Gap`, 0 for `n <= 0` |

Constants: `MinLineWidth` 1, `FallbackScale` 1, `MinScale` 0.01, `RestEpsilon` 0.0005. `Line` and `StrokeInset` return 0 for "no line"
(width <= 0 or NaN), so a borderless visual stays borderless; `Line` uses the scale as given (pass a `SafeScale`d one).
JS mirror: `roundHalfUp`, `snap(r, animScale)`, `line`, `strokeInset`, `position`, `center`, `centerUnscaled`,
`safeScale`, `isAtRest`, `stack` (+ `stackStart`, `stackTotal` for the struct members).

Adopted (waves 1 and 2, 2026-12-07; in-game check pending):

- SDF shapes: `UixVisual.ToShapeStyle` (an `animScale` overload keeps animated popovers unsnapped), `UixShapeStyle.Solid`
  (edge-snapped; `animScale` overload) and `UixShapeStyle.Snapped(animScale)` for object-initialiser shapes,
  `UixFocusRing.Build` / `Chamfer` (an `animScale` overload for the opening `UixMenuPanel`), `UixSlotStyles.ToShape`,
  `UixStatbarStyles.FlashRing`. Only the `UixProgress` shimmer stays unsnapped on purpose (moving sweep).
- Cairo: `UixCairo.FillVisual` / `FillShape` (`LegacyRestyle.FillVisual` delegates), dialog background edges and shade width.
- Textures: `UixIconTexture.RenderCentered`, `UixTextTexture.Render`, `UixToggleButton` icon size; text-texture caches keyed
  on the GUI scale (`UixNutritionBarRenderer`, `UixChatInput` chip, `UixTextButton` label, HUD discovery / error).
- Lines (`UixPixel.Line`, PX-03): every hairline, divider, indicator, ring and stroke of the library, HUD, tier B / C
  windows, main menu, Worlds, BetterMods and showcase; ornament line, rim, bevel, cut, inset and gems (`UixOrnament.Create`,
  PX-04), mirrored in CSS (`--orn-line-w`, `--orn-*-r`, `--orn-edge-w`).
- Offsets: `UixVisual.Translate` / `OffsetPx` (whole-px `OffsetY`, the hit area follows it, PX-10).
- Stacks (R13, `Stack`): main-menu buttons, Worlds tab strip, Worlds list rows (`UixWorldsListLayout.RowStack`, device-px
  content height, hit test and scroll), pause-menu column (`UixPauseMenuLayout`, whole-px heading / status / buttons).
- `fixed*` (R9): tier C layouts centre with `CenterUnscaled`; tier C origins go through `UixFixedBounds.Of`; screen-px menus
  (main menu, loading, greeting, Worlds tabs, pause, stats drawer) through `UixFixedBounds.OfScreen` (edges snapped in device
  px, then / scale, so R13 stacks keep their pitch); `UixWorldsWindowLayout.WindowRect` returns whole units.
- Clips: `UixScissor.PixelCover` (floor / ceil edges, empty stays empty) for both `Push` and `Reapply`.
- Scale (§9.1, SC-04): every scale read goes through `UixElement.GuiScale`, `MainMenuUi.GuiScale` or `UixPixel.SafeScale`;
  `UixSettingsWindow` keeps `builtScale > 0 ? builtScale : scale` (falls back to the current scale on purpose).
- Playground: `pixel.js` port, `I.at()` edge snapping, `round()`-based centring offsets, JS mirrors of every changed layout.

Remaining follow-ups: see §8.3.

### 8.3 Known deviations (migrate via TODO-0220)

**General statement:** every remaining `MathF.Round` / `Math.Round` and every `Math.Max(1, scale)` /
`Math.Max(1f, x * s)` in code that produces device-pixel positions, sizes or line widths is a deviation from R1 / R3,
whether or not it is listed here. Wave 1 (2026-12-07) cleared the library's device-px `MathF.Round` calls; wave 2
(2026-12-07) cleared the hairline sweep (PX-03), the ornate metrics (PX-04), tier C / menu `fixed*` rounding (PX-07,
PX-08, `UixFixedBounds`), the `OffsetY` translate (PX-10), the tier B / title-bar residue (PX-11), `UixShapeStyle.Solid`
(now edge-snapped, with an `animScale` overload) and `UixShapeStyle.Snapped`, the menu-panel focus ring (R7), the
`UixPopups` scissor, the Worlds list and pause-menu stacks (R13) and the remaining raw `RuntimeEnv.GUIScale` reads; in-game
check pending. The 10 library files that still call `MathF.Round` / `Math.Round` round values, not device px (colour
bytes, cache keys, numeric fields, percentages). Remaining:

| Where | What |
|---|---|
| `LegacyInteractionHelpPatch` (`LegacyHudRestylePatch.cs`, `DrawHelp` / `DrawKey` / `DrawMouseButton`) | port of vanilla's `DrawWorldInteractionUtil` keeps vanilla's unscaled spacings (`+ 1.0`, `SymbolSpacing` 5, `2.0`); the text stroke is now rounded per scale (PX-03 (c) rest) |
| Playground Worlds list (`views/mainmenu-worlds.js`) | still lays rows out with the unscaled `worldsRowsLayout` positions; the R13 row-stack mirror (`worldsRowStack`, `worldsContentHeight`, `worldsRowAtPx`) exists but is not used by the view |
| Pause menu status rows (`UixPauseMenuLayout`) | not yet confirmed on R13: since the wave 2 review the row height and gaps are rounded each and accumulated like the buttons, (mirrored in `ingame-pause-consts.js`), but no test covers a status-row pitch yet, and two-row lines span rows (`SpanRows`); keep listed until the in-game check |
| `ModsCardPatch` (card, icon well, dim, switch) | origin `(int)b.absX` / `(int)b.absY` truncation kept on purpose: vanilla blits the cell's textures there (PX-05 rest) |
| `UixProgress` shimmer bands | drawn unsnapped on purpose (a moving gradient sweep, like R7) |
| Playground CSS centring | `left` / `top: 50%` anchors of variable-size boxes (slider tip, BetterMods dialog, settings modal, loading scrollbar parts, map markers) still land on half px when the container is odd; only the `-50%` offset is rounded (`round(-50%, 1px)`, PG-05 rest) |
| Tier C layouts not routed through an origin `Bounds()` helper | only the listed layouts use `UixPixel.CenterUnscaled`; others still rely on the `UixFixedBounds` safety net where they use it (R9) |

## 9. Scaling, resolution and responsive behaviour

### 9.1 Engine facts

- `RuntimeEnv.GUIScale` is global (HUD and dialogs share it). `GuiElement.scaled(v) = v * GUIScale`; `scaledi`
  truncates. `fixed*` bounds are unscaled, `abs*` device px; alignment is relative to the parent's inner size.
  `CairoFont` sizes and `GetTextExtents` are scaled px. Vanilla line widths are **not** scaled (our R3 scales ours).
- Composers recompose on resize / scale change (`OnComposed`); anything cached outside a composer detects the change
  itself (pattern `UixSettingsWindow` `builtFrameWidth`). Viewport in unscaled units = `FrameWidth / scale` (pattern
  `UixModal`).
- GUI-scale slider 4..16 step 1 -> 0.5..2.0 step 0.125; screens wider than 3000 px allow 24 -> 3.0
  (`UixSettingsPages`, `guiMax`).
- Effective viewport = `FrameWidth / scale` x `FrameHeight / scale`: 1920x1080 @1.5 = 1280x720; 1280x720 @2 = 640x360;
  5120x1440 @3 ~ 1707x480.
- **Scale source (MUST)**: one source everywhere: `RuntimeEnv.GUIScale`, via `UixElement.GuiScale` (library) /
  `MainMenuUi.GuiScale` (menu, `BetterUIX/Vanilla/MainMenu/MainMenuUi.cs`), both through `UixPixel.SafeScale` (§8.2;
  other in-game code `UixPixel.SafeScale(RuntimeEnv.GUIScale)`); never a copied `x > 0 ? x : 1` ternary, never an
  unguarded division. `ClientSettings.GUIScale` only as the stored setting (the settings slider read/write). Why one
  source: VS 1.22.7's `ScreenManager.registerSettingsWatchers` adds a `guiScale` watcher that sets `RuntimeEnv.GUIScale`
  synchronously when `ClientSettings.GUIScale` changes, so they agree; only a brand-new settings file's first session
  auto-picks `ClientSettings.GUIScale` before that watcher exists, leaving `RuntimeEnv` at 1 (vanilla renders at 1 too)
  until the slider moves or a restart, and menu code on `ClientSettings` would then mismatch the library controls.
  Implemented in wave 1 (SC-04, 2026-12-07; ~103 copied ternaries replaced; single source per D10 revision).
  Known deviation (App. A D10): ~40 in-game raw `RuntimeEnv.GUIScale` reads that only multiply (no division) still
  bypass `SafeScale` (follow-up). `UixSettingsWindow.cs:201` keeps its own guard on purpose: its fallback is the current
  scale, not 1.
- **cairo-sharp blur is unchecked native code.** `ImageSurface.BlurPartial(range, edge, x1, y1, x2, y2)`: the last four
  arguments are corners (x1, y1, x2, y2), **not** a width and height, and cairo-sharp (VS 1.22.7, `SurfaceTransformBlur` ->
  `GaussianBlur`) never clamps them: it indexes the raw pixel pointer `row * width + column`, so x2 > surface width or
  y2 > surface height writes past the native buffer (heap corruption, crash to desktop with no log). Each box pass also writes
  `2r + 1` pixels per row/column even when the rectangle is smaller, so a rectangle narrower or shorter than the kernel
  overruns too - vanilla's own `GuiElementDialogBackground` call does this on a tiny dialog (62x33: two rows below the title
  bar). `BlurFull` clamps its range to `min(w, h) / 2 - 1.5` only. Every blur call goes through
  `UixBlurRect.TryClamp` / `CanBlurFull` (`BetterUIX.Controls/Rendering/UixBlurRect.cs`) and skips the blur when they say no.

### 9.2 Rules (MUST)

| Topic | Rule |
|---|---|
| Units | 1 CSS px at zoom 1 = 1 unscaled unit; CSS `font-size: Npx` = unscaled size N |
| Fit budget | Fully usable at 1280x720 effective; usable (clamp/scroll/collapse) down to 1024x576; no overlap or off-screen controls at 640x360 |
| No double scaling | Never put scaled values or `GetTextExtents` results into `fixed*`: divide by scale, then `ceil` (§6 measurement) |
| Icons | Vector/Cairo at target size; raster >= 2x (ideally 3x) |
| Caches | Anything cached outside a composer invalidates on theme (`ReferenceEquals`) + scale + frame size, checked once per frame |

### 9.3 Responsive behaviour per window class

| Class | Size from | On small viewport | Rebuild when |
|---|---|---|---|
| HUD (hotbar, statbars, error toast) | Fixed unscaled sizes, anchored | Never clamps; on aspects wider than 16:9 key HUD (hotbar, statbars, stability gauge) stays inside the centred 16:9 column | Theme, scale (render-time draw needs no rebuild) |
| Tier B restyled vanilla element | Vanilla bounds | Vanilla's behaviour | Theme (baked parts recomposed next tick) |
| Tier C window | `*Layout` from content | Clamp to viewport; scrolling content area; resizable grids snap to slots | Theme, scale, resize (composer recompose) |
| Modal / toast | Width preset, content height | Clamp width/height (§7.5) | Theme, scale |
| Main-menu screen | Window size | Columns collapse per its layout; never overlap | (width, height, GUI scale, theme) key |

A window that bakes geometry from the frame size or GUI scale stores a `UixRebuildKey` (`BetterUIX.Controls.Core`;
`UixRebuildKey.Of(width, height, rawScale)`, scale `SafeScale`-sanitised, `ScaleEpsilon` 0.0001) at compose time and
rebuilds when `Matches` fails; identity checks (composer, theme) stay with the caller (death screen, SC-01; Worlds tab
strip, SC-02).

### 9.4 Main-menu screens (sanctioned exception)

Menu screens (home, Worlds, world edit, settings, mods, mod downloads, loading, message) and the pause menu compute
**absolute screen-px layouts from the window size** instead of `EnumDialogArea`. This is allowed only with all of:
- A pure layout in `BetterUIX.Controls` (`UixMainMenuScreenLayout`, `UixWorldsWindowLayout`, `UixLoadingScreenLayout`,
  `UixModDownloadsLayout`, `UixDevLogLayout`, `UixPauseMenuLayout`, ...) with a sync-tested playground mirror.
- A remembered key (width, height, GUI scale, theme) compared once per frame at a safe point outside the composer's own
  render/input dispatch; any change rebuilds from a fresh layout (DES-0012 c22; patterns `MainMenuLeftPatch`
  `EnsureCurrentLayout`, `GuiScreenUixWorlds.SizeChanged`, `PauseMenuPatch`). Alternative allowed by c22: bounds built
  only from alignment / percent sizing that vanilla's recompose recalculates need no rebuild key.
- Screen px -> `fixed*` conversion through one helper per screen, rounded (R9).
- Shared menu metrics: gutter 24, bar height 32, vanilla sidebar 303 (`UixModsScreenLayout.MenuColumn`), button height =
  ornate Md 44 (reference the metric, never the literal).
- Tested with maximize, restore, drag-resize and a live GUI-scale change.

**Home screen title (user request 2026-12-09).** The home screen's logo slot (`UixMainMenuScreen.Logo`, drawn by
`MainMenuLogoRenderer` at `HomeZ` 30 behind everything but the credits column, which it lies over: user decision 2026-12-18) shows the user's "Vintage Story" wordmark
`BetterUIX/assets/betteruix/textures/gui/mainmenu/title.png` (`MainMenuLogo.RelativePath`; playground copy
`playground/assets/mainmenu-title.png`) instead of the tree logo `logo.png`. Same transparent 2322 x 1187 canvas, so the
title sits where the tree logo's title did and the layout is unchanged: the whole canvas, contain-fitted to the whole window
and centred (user decision 2026-12-06, §5.4 "never crop"; no GUI-scale factor, the window size alone sizes it). The home
layer behind other screens draws the same image.

**Animated menu background (user decision 2026-12-09).** `MainMenuBackgroundFeature` replaces vanilla's still background
(`GuiCompositeMainMenuLeft.bgtex`: `mainmenu1-6.png` by week or seasonal, drawn by its `Render` with pan / zoom / parallax at
z 10, then `ParticleRenderer2D` particles) with an animated GIF / WebP played by `MainMenuBackgroundPlayer`: frames are streamed
(never pre-decoded) by a SkiaSharp worker thread into one buffer and uploaded in place into one texture on the render thread.
Default: the frame fills the whole window **cover-fit** (uniform scale, centred, overflow cropped equally:
`UixMainMenuBackground.CoverFit`; backgrounds are the one sanctioned exception to §5.4 "contain", as vanilla's own background is)
and stays still, without particles. `MainMenuBackgroundMotion` hands the frame to vanilla's pan / zoom / parallax instead;
`MainMenuBackgroundParticles` keeps the particles. Sources in order (`UixMainMenuBackground.SourceCandidates`): the configured override, then
the bundled default; the first that exists and decodes plays. A missing, unreadable or oversized override (over
`UixMainMenuBackground.MaxPixels`, 4096 x 2160) warns once and falls back to the bundled default; when nothing plays, vanilla's
background stays. Disposed with the menu (`GuiCompositeMainMenuLeft.Dispose`); a world
start freezes it (decoder freed, last frame kept for the loading screens). Frame delays of 10 ms or less play as 100 ms (browser
rule) and the file's loop count is honoured (`UixFrameTimeline`).

**Greeting box and bar text.** Text boxes on the menu are made from the measured text, never from the English one:
- The greeting box is 490 wide and as high as its text plus 20 padding on each side, at least 210 (`UixGreetingText`,
  `UixMainMenuScreenLayout.FitGreeting`). Its bottom edge stays 24 above the bar, it grows upwards, the close button moves with the
  top-right corner. Too little room: it stays below the logo's title (`LogoTitleBottom`) as long as the text can shrink (15 down to 13),
  then it may cover the title up to `Top`, then it is hidden. A box never shows with text running out of it. Text without spaces
  (Chinese) wraps after any character when it would leave the box.
- The account line is one line in the space up to the version, every part separated by ` · ` (`AccountText`), the two links included.
- The quote takes the space between the two, shrinks from 14 to 13 if that makes it fit and is left out otherwise.

**Menu continuity (user decision 2026-12-08).** A menu screen opens over the home screen instead of replacing it:
- **Home layer behind screens** (`ShowHomeLayerBehindScreens`, `MainMenuHomeLayerFeature`, pure rules `UixMainMenuHome`): the
  full-window logo and the credits roll keep drawing behind Worlds, Settings, Mods and every other screen that shows the menu,
  dimmed by `mainmenu.home.scrim` (theme `overlay` x `UixMainMenuStyles.HomeScrimAlpha` 0.75, whole window). Order: vanilla's
  background, logo, credits, scrim, then the screen's composers and the sidebar; drawn with the depth test off and as plain
  draws (no element: never hover or clicks). The roll is the home screen's renderer (keeps its clock, `motion.enabled` as on
  home). The greeting box and the bar quote stay home-only. **This reverses FEAT-0057's "other screens: no logo, no
  credits".** At wide sizes the credits column may sit beside the 900 px Worlds window (accepted).
- **Quick return home** (`QuickReturnHome`, `MainMenuUi.GoHome` -> `MainMenuHomeReturn`): close buttons, Escape's home route and
  the Settings window's leave switch back like vanilla's logo click (`ScreenManager.LoadScreen(mainScreen)`; its
  `OnScreenLoaded` clears the sidebar highlight), so the background, the sidebar and cached screens (Worlds search / selection /
  scroll, the Settings page) survive; the leaving and the home composers drop their keyboard focus first. A full
  `StartMainMenu` still runs when the `UixMainMenuReinitKey` the menu was built with changed (language, font names, disabled
  mods, mod paths, BetterMods' active profile) or was invalidated (`UixMainMenuBuildTracker`: postfixes on
  `GuiScreenMods.SwitchModStatus` and `ScreenManager.loadMods`, `MainMenuHost.Recompose`; without those hooks the switch is off),
  and after a menu screen failed (`MainMenuUi.RebuildMenu`, `MainMenuScreenGuard.GoHomeSafely`). The switch releases the mouse
  like `StartMainMenu` and disposes a leaving screen that is neither cached nor disposed by `LoadScreen`
  (`UixMainMenuHome.MustDisposeLeaving`). `StartMainMenu` itself is never patched (it is also the login / post-game / init path).
- **Main-menu confirmation** (`ReplaceMainMenuConfirm`, `MainMenuConfirmFeature` / `GuiScreenUixConfirm`, pure rules
  `UixMainMenuConfirm`): vanilla's `GuiScreenConfirmAction` is shown as the library modal card (`UixModalContent`) over the menu.
  A constructor postfix records the arguments and a `GuiScreen.OnScreenLoaded` prefix swaps in the wrapper, which falls back to
  the wrapped vanilla instance on any failure. Order: home layer, sidebar, `modal.scrim` over the whole window (depth test off,
  depth cleared), card. Width preset S (360) for a question of at most 100 plain characters with no word over 32, else M (480).
  `button.danger` only for the destructive answer handlers (D8). Escape, the close button and Cancel answer no. The modal
  registers with `UixOverlays` per frame only, so a confirm that is left without an answer leaks no modal count.
- **Message screen** (`ReplaceMainMenuMessage`, `MainMenuMessageFeature`, pure layout `UixMainMenuMessageLayout`, playground
  `mainmenu-message-consts.js`): vanilla's `GuiScreenMessage` (title, text, Back; e.g. Modify World "Unable to save changes")
  keeps its screen object and handler; its composer (code `mainmenu-message`) is replaced in place by the modal surface
  (`UixModalContent`: card, title bar with `button.close`, muted body that scrolls above the area, a Primary Back), width preset
  M 480, centred in the Settings content area on top of the home layer. Back, the close button and Escape (route
  `GuiScreenMessage` -> `OnBack`) run vanilla's `OnBack`. Rebuilt on width / height / GUI scale / sidebar width / theme version
  from a `GuiScreen.RenderToDefaultFramebuffer` prefix; finalizers on GuiScreen's render and input methods contain its
  exceptions (vanilla composer restored; crash containment below). No new style classes.
- **Account screens** (`ReplaceMainMenuLoginUpdate`, `LoginScreensFeature`, pure layout `UixLoginScreenLayout`): GuiScreenLogin /
  GuiScreenGetUpdate recomposed under their own composer codes with Uix controls whose types vanilla can cast (`UixTextEditor`
  fields under `email` / `password` / `totpcode`, `MainMenuOrnateButton` `login`, rich-text / dynamic-text `status`). Look (user
  decisions 2026-12-09): the login background art (`assets/betteruix/textures/gui/mainmenu/login-background.png`, the user's
  opaque 2322 x 1187 "Vintage Story" tree on `#2f2824`, `LoginBackgroundImage`) at exactly the home screen's logo rect and scale
  (`UixLoginScreenLayout.ArtRect` = `UixMainMenuScreenLayout.LogoRect`: the whole canvas fit to the window, centred, never cropped,
  §5.4), baked at that size with Cairo's best filter; the rest of the window shows the `mainmenu.login.background` fill (default
  the art's edge colour `#2f2824`, so the window reads as one image); both in front of vanilla's animated background (no scrim;
  `mainmenu.home.scrim` only as the fallback when the image is missing); `card.raised` card; the buttons are the home screen's
  ornate menu buttons (`button.ornate.adventure`, Md 44, gap 10 = `UixMainMenuScreenLayout.ButtonGap`): Login across the card, then
  Forgot Password? (left half) and Quit (right half); the update screen's Cancel on the right half. The login card sits at the
  art's lower left (the user's placement mockup): its top-left at `ArtLeft` 0.035 of the art width and `ArtTop` 0.493 of the art
  height from the art rect's top-left (1920 x 1080 at GUI scale 1: x 67, y 533), kept `EdgeMargin` 16 inside the window and
  centred when the window is narrower than the card plus both margins (`LoginCardPosition`, applied by `LoginCardBounds` on every
  bounds recalculation, so no rebuild key); the update card stays centred (aligned bounds). The status line sits BELOW the buttons and the card grows over it only while it has
  text (`StatusExtraHeight`: row gap + the text, at most 100), so no field or button ever moves. Password fields: the value is
  vanilla's (only drawn masked); the themed caret measures vanilla's mask characters (`UixTextEditor.VanillaMaskChar`), and Uix
  editors defer vanilla's focus overlay to their field's ring (`IUixFocusRingOwner`). Crash containment by finalizers that act only
  on our composer and on exceptions through BetterUIX code (below).
- **Server dashboard** (`ReplaceMainMenuServerDashboard`, `MainMenuServerDashboardFeature`, pure side
  `UixServerDashboardStyles`): keeps vanilla's alignment-based `dialogBase` layout (no rebuild key: DES-0012 c22's
  alternative); its frame, text buttons and close X are repainted on every vanilla compose and recompose. Escape goes home
  (user decision 2026-12-09; `UixMainMenuEscape.VanillaRoutes` `GuiScreenServerDashboard` -> Home, the same `MainMenuUi.GoHome`
  as the close X) from every sub-state (loading, region / version select, server settings, status, expired, log are all composed
  on the one screen type, so their Cancel / Back one level is not used); a focused text field or an open dropdown takes the first
  Escape as everywhere. The screens it opens keep their own routes (world customize -> its `OnBack` returns to the dashboard;
  its confirmations answer no on Escape when `ReplaceMainMenuConfirm` is on, which returns to the dashboard).
- **Developer log screen** (`RestyleMainMenuDevLog`, `DevLogScreenFeature`, pure layout `UixDevLogLayout`): developer mode's
  load / exit dialog (`ComposeDeveloperLogDialog`) is repainted in place as a log viewer window consistent with the in-game log
  viewer (compact shell metrics, 900 x 300 well shrinking to 300 x 100, scrollbar beside the well, footer Open Logs folder
  `button.ghost` left / Cancel `button.primary` right; leaving a world hides Cancel), centred above the bar on
  `loading.backdrop` (theme background, opaque; vanilla draws no menu background in developer mode). Cairo-baked like the
  other loading screens (no runtime); shares their rebuild watcher and failure switch.
- **Crash containment** (shared `MainMenuScreenGuard`, `BetterUIX/Vanilla/MainMenu/MainMenuScreenGuard.cs`; pure filter
  `UixMainMenuScreenGuard`): vanilla's `ScreenManager` calls a screen's render / input methods straight from the game loop, so
  a menu screen catches its exceptions, reports them once per feature (`Report`), switches its feature off and shows vanilla's
  screen (`GoHomeSafely` as the last resort). The in-place screens (message, mod downloads, login / update, server dashboard)
  share finalizers on `GuiScreen`'s own render and input methods (`ScreenRenderMethod` / `ScreenInputMethods` -> `Contain`):
  they act only while the screen shows the feature's composer and swallow only exceptions whose stack passed through BetterUIX
  code (`UixMainMenuScreenGuard.PassedThrough`); vanilla handlers our elements call are wrapped with
  `MainMenuScreenGuard.VanillaHandler`, so what they throw stays vanilla's and propagates as in vanilla (§15).

### 9.5 Test matrix

| Resolution | GUI scales |
|---|---|
| 1280x720 | 0.5, 1.0, 1.125, 1.5, 2.0 |
| 1366x768 | 1.0, 1.25 |
| 1920x1080 | 0.875, 1.0, 1.125, 1.375, 1.5, 2.0 |
| 2560x1440 | 1.0, 1.5, 2.0 |
| 3440x1440 | 1.0, 2.0 |
| 3840x2160 | 1.0, 2.0, 3.0 |
| 5120x1440 | 2.0, 3.0 |

Plus one windowed pass at Windows display scaling 125 % and 150 %. Per cell: fits or clamps; 1 px lines crisp (check
1.125 and 1.375 first); no clipped text; hit = drawn; glows unclipped; correct after a live GUI-scale change AND a window
resize. Playground: GUI scale via CSS `zoom: var(--uix-gui-scale)`, presets 1 / 1.25 / 1.5 / 2 (`editor.js` `SCALES`);
full steps + resolution selector TODO-0219. Until then mock-ups MUST be checked at all four presets and a 1280x720
browser viewport.

## 10. Components and states

### 10.1 State model

| Concept | Implementation | Rule |
|---|---|---|
| Visual states | `UixStateStyles` Normal / Hover / Active / Disabled | Every class defines all four |
| Focus | Resolves to Normal + shared ring (`UixFocusRing`: width 2, `focus-ring`, follows chamfers, fades `fast`) | Keyboard focus only; never clipped by the parent. A composer focuses its first focusable element on every `Compose()`: tab strips (`UixTabs`) therefore show the ring only after the keyboard was used (Tab into the strip, arrows, Home / End, Enter / Space), never for the selection alone (the underline / thumb / rail marks selection); a programmatic focus also hides vanilla's overlay. **Outset** (offset 2 outside the edge) by default; **inset** (drawn inside the item) for list rows, nav items and tabs, where neighbours or the scroll clip would cut an outset ring. The inset variant is `UixFocusRing.Inset` (App. A D23; wave 5), used by the Worlds tab strip and the map layer sidebar; the library's list rows, nav items and tabs still draw the outset ring (clipping there is a known deviation until they move to `Inset`) |
| Pressed | Active MUST differ from Hover on every interactive element (darken + `OffsetY` +1, elevation 0; `UixItemStates.Pressed`: the hover wash darkened 20 %) | Non-interactive cards may map Active = Normal. Exception: `map.sidebar.row` has Active = Hover, because a press switches the layer at once and the check box in the row shows the pressed look. Hit area: buttons and hover-lift cards also hit on the offset rect (PX-10); the item-press looks (checkbox, radio, switch, chip) hit-test on the rest rect (`UixElement.HitFollowsOffset` false). Composite controls resolve per-item classes (`tabs.item`, `tabs.segment`, `nav.item*`, `accordion.header`, `list.row`, `table.row`, `menu.item`, `menu.item.danger`, `picker.cell`, `drawer.toggle`, `mainmenu.worldtab`, `map.sidebar.row`) through `UixItemStates.Blend` (Normal -> Hover by the item's hover, -> Active by its press, `fast`); underline tabs, accordion headers and table rows keep the wash in place and move the content. Text fields darken without moving (the editor draws text and caret). Menu rows, picker cells, the stats-drawer tab and the Worlds tabs keep the wash in place and move only the content; a pressed choice-grid swatch drops its hover grow and moves 1 px inside its ring. Worlds tabs switch on release over the pressed tab (on press only when a screen overrides `OnMouseUp`; App. A D28). The slider's press is its drag emphasis (thumb x1.08 + halo; the castable vanilla slider too) |
| Selected / checked / on / invalid | Separate classes (`chip.selected`, `checkbox.checked`, `toggle.on`, `input.invalid`) | Never a 5th state slot |
| Transitions | Active `fast`, others `normal`, `easing-standard` (`UixElement`) | Via `AnimatedValue` / `Tween` / `UixEasing` |
| Cairo-baked controls (main menu, no shader) | Bake one texture per state at compose | MUST also bake a focus-visible state (ring from `UixFocusRing` geometry). Done (wave 5, ST-02): `MainMenuOrnateButton` (5th texture: chamfered ring in the palette's frame-light, Space activates like Enter), greeting close (Tab stop, Enter / Space). Focus-visible = focus gained without a pointer press. Vanilla's own `GuiElement.RenderFocusOverlay` (translucent white rectangle at z 800 after Tab) is hidden for elements that draw their own ring (`IUixFocusRingOwner`: every UixElement, themed `UixDropDown` / `UixNumberEditor`, main-menu ornate buttons and greeting close, the map layer sidebar) by `FocusOverlayPatch`, config key `HideVanillaFocusOverlay`; plain vanilla elements keep it. Vanilla dropdowns and text fields drawn by the global restyle (`RestyleDropDowns`, `RestyleTextInputs`) also draw their own focus ring; `FocusOverlayPatch` hides vanilla's overlay for them while they do (`LegacyFormRestyle.DrawsOwnFocusRing`). Vanilla toggle buttons keep vanilla's overlay, like `UixToggleButton` |

Recipes to reuse (`UixButtonStyles`): filled = 2-stop gradient lighten .08 / darken .06, elevation 1; hover shifts away
from the label (`HoverDarkens`), elevation 2; active darkens, elevation 0, `OffsetY` +1; card hover lift `OffsetY` -2,
elevation +1. Neutral fills: hover = `surface-raised` at 100 %, pressed = `surface-raised` darken .2, resting wells and
panels = `surface-raised` at 55 % alpha (`button.ghost`, `UixFormStyles`, `panel`); hover border = `border` mixed 25-30 %
toward white.
Rows on a raised surface (popups, menus, drop-down lists) MUST NOT hover with plain `surface-raised`: it is the colour they lie
on. Hover = `surface-raised` lighten .15 (`UixSelectionStyles.ItemHighlight`; pressed = that darken .2); selected = `primary` at
16 %; selected + hover = the hover fill mixed 30 % to `primary` (`dropdown.option.selected`); rows with a check box stay neutral.
Playground `LIST_ROW` / `--uix-row-*`. Tests hold the hover at >= 1.4:1 against the list in every shipped theme.
Rows on a see-through panel (the map layer sidebar, 88 % over the map) hover with a white wash at .15 alpha (`map.sidebar.row`),
not with that opaque fill: light content behind lightens the panel but not the fill, and the hover vanishes. On an opaque panel
both are the same colour. Muted row text turns to `text` on hover (muted on the hover fill is below 4.5:1). Check such panels over
light and dark content.
Neutral count pill (the target look for every plain count): 18 tall, min width 20, pad-x 6, radius h/2,
`surface-raised`, `text-muted`, `xs` (`UixNavigationStyles.CountHeight` / `CountMinWidth` / `CountPaddingX`). The
registered `badge.count` uses it too (wave 5, CO-06; overlay offset 7, 2 px `surface` cut-out ring).

Converting vanilla elements: the **castable subclass** pattern is the model: subclass the vanilla element, override drawing
only, resolve every part through `UixStyleRegistry.Resolve(class)` per state, fall back to vanilla drawing on failure
(`UixDropDown`, `UixToggleButton`, `UixSliderControl`).

### 10.2 Quality bar (every element)

| Area | Requirement |
|---|---|
| Keyboard | Tab / Shift+Tab in reading order; Enter/Space activate; arrows in lists, grids, tabs, segmented; Escape closes the top-most popup first (`UixEscapeRouting`, `RouteEscapeToPopups`), then the modal, then the window |
| Disabled | §4.4; tooltip says why when not obvious |
| Empty / loading / error | Every list, table and remote view has all three (`AddUixSkeleton`, `AddUixSpinner`, `AddUixAlert`); empty state = muted icon 24 + one `sm` line + optional action |
| Feedback | Press state within one frame; a result (toast, inline status, value change); activation plays vanilla `menubutton_press` (no custom sounds) |
| Robustness | Input/world state only through guarded accessors (`UixSafeApi`); every patch/screen latches failure: log once, fall back to vanilla |
| Reuse | Existing `AddUix*` helpers (§13.6) before new controls |

### 10.3 Icons

| Size (unscaled) | Use |
|---|---|
| 12 | Badge icons, chip remove |
| 14 | Chip, checkbox tick, action icons, Sm button, sort |
| 16 | Default inline: inputs, menus, nav items, Md button |
| 18 | Alerts, modal/toast titles, avatars |
| 20 | Lg button (`UixButton.IconSize` = 0.95 x font snapped, D19), data cards |
| 24 | Empty states, feature icons |

- Lucide-style stroke icons, 24-unit view box, stroke 2 (3 for check/dash, 2.5 for chip remove) (`UixIcon`,
  DES-0005); baked with `linearMag: true`; at device size the stroke follows R3: `UixIconScale.StrokePx` =
  `UixPixel.Line(stroke, devicePx / 24)` (2 units at 16 px = 1 px, at 24 px = 2 px), applied by `UixIconTexture.Generate`
  and every Cairo icon path (`UixIconScale.ViewBoxStroke`; playground `icons.js` `iconViewBoxStroke`).
- Sizes come from `UixIconScale` (`Xs` 12 .. `Xxl` 24, `Snap` = nearest step, halfway up; playground `ICON_SCALE` /
  `snapIconSize`). Known deviation: the firepit flame (`UixMachineDialogLayout` 28) is gauge art, not an icon.
- Colour by role: `text` default, `text-muted` decorative/secondary, `primary` interactive emphasis, semantic tone
  colours only with their meaning. Sizes outside the table (10, 11, 28) are deviations.

### 10.4 Scrollbars (one set)

| Variant | Thumb rest / hover | Gutter | Used by |
|---|---|---|---|
| Full | 6 / 8 | 12 (`UixScrollView.Gutter`), edge inset 2 | `UixScrollView`, `UixScrollbar`, restyled `GuiElementScrollbar` |
| Compact | 4 / 6 | vanilla lane | Select/menu popups (`UixSelectionStyles.ScrollbarWidth`), chat, restyled `GuiElementCompactScrollbar` (`UixLegacyScrollbarLayout`) |

Min thumb length 24 (`UixScrollLogic.MinThumb`). Classes `scrollbar.track` / `scrollbar.thumb`. Scroll views draw at
`DrawOrder 5`. No other **drawn** widths.

**Two axes** (TODO-0436): `UixScrollView.HorizontalScroll` (opt-in, default off = the vertical-only view, unchanged) adds a
horizontal bar along the bottom edge, same widths, edge inset and classes (no separate horizontal class). A bar shows only while
its axis overflows (`overflow: auto`); while shown it takes room from the other axis (`VerticalBarSpace` / `HorizontalBarSpace`,
default the 12 gutter), the tracks stop a gutter short of the corner where they meet, and the empty corner takes presses for
neither bar. Shift + wheel scrolls horizontally (the plain wheel too while only that axis overflows; key state through
`UixSafeApi.IsKeyDown`); keyboard focus follow covers both axes. Content width: measured from the children (rightmost edge) or
`ContentWidth`. Pure maths: `UixScrollAxes` (`Bars`, `VerticalTrack` / `HorizontalTrack`, `HitTest`, `WheelAxis`,
`VisibleLength`) over the one-axis `UixScrollLogic`; playground `widgets/scroll.js` (port + live `data-uix="scrollview"` demo,
Cards & Surfaces).

**Vanilla scrollbar lanes** (bounds handed to a vanilla scrollbar element, which the tier B restyle draws as the full or
compact thumb centred in the lane; hit testing stays vanilla), App. A D24:

| Lane | Width | Used by |
|---|---|---|
| Full lane | 14 | tier C `*Layout.ScrollbarWidth`: Trader, Handbook, SlotGridDialog, SystemDialog, NpcDialogue, CreativeInventory, CreativeToolDialog |
| Compact lane | 10 | `UixChatLayout.ScrollbarWidth`, `UixVanillaControlLayout.ListScrollbarWidth` |

Lane widths are hit lanes, not drawn widths, named `UixScrollbarStyles.FullLane` (14) / `CompactLane` (10) and referenced by
every layout above; content-to-lane gap is the shared gutter gap 4. Other lane or gutter values are deviations, with one
**pinned exception**: the BetterMods screens (Confirm and ProfileMismatch gutter 40, config editor gutter 26;
`UixBetterModsPopupLayout` / `UixBetterModsEditorLayout.ScrollbarGutter`, pinned to BetterMods' own constants by
`UixBetterModsLayoutPinTests.NumericPins`). These gutters are not BetterUIX geometry. BetterMods uses vanilla's stock
`ElementStdBounds.VerticalScrollbar` lane (20 + 2x2 padding, 3 px from the content inset) and works out its content width
from the gutter before composing: body text is measured at that width and editor rows are placed from it. BetterUIX
repaints those screens without moving them. Narrowing the gutter would re-wrap measured text, unplace the editor rows and
shrink the vanilla hit lane below the 14 full lane, and BetterMods' constants are compiled into its code, so they can't be
safely patched. The restyle draws the full thumb centred in BetterMods' lane, like every other restyled vanilla scrollbar,
so the content-to-thumb gap is already 12. Only the space beyond the thumb differs (16 / 8). A change has to come from
BetterMods (its own lane width, gutter derived from it); BetterUIX then updates the pins and the `BM_POPUP` / `BM_EDITOR`
mirrors (audit CL-10, TODO-0289). Every BetterUIX-drawn scrollbar resolves `scrollbar.track` / `scrollbar.thumb` (`UixScrollbar`, `UixScrollView`,
`UixMenuPanel` compact thumb, the tier B restyle; audit CL-10, wave 3); the loading log gutter is 12 (was 16).

### 10.5 Tooltips

`UixTooltip` / `UixTooltipPresenter` only (no hand-drawn tooltips): delay 450 ms, keyboard focus also shows it, max width
260, padding 8 x 4, key-hint gap 8, offset 8 from the anchor, fully on screen (flip or clamp), z 350 / `DrawOrder 11`,
`surface-raised` + elevation 2. Never the only place essential info lives. Main-menu tooltips only when the menu runtime
is available. Deviations: stability tooltip (`UixHotbarHud`), nutrition tooltip (`NutritionBarPatch`). The `UixTooltip` box
resolves the registered class `tooltip` (default `UixFeedbackStyles.Tooltip`; audit CL-01, wave 3).

### 10.6 Popups, menus, modals, toasts

- Popups: companion `UixPopupLayer` (draw order 10, owner z + 250), open scale .96 -> 1, close -> .98, clamp to screen
  (`UixPopupElement`); undrawn popup expires after 300 ms; dialog close closes all popups (DES-0004).
- Menu item height 32, popup max height 280 (`UixSelectionStyles`).
- Modals: elevation 4, `overlay` scrim (z 40, §11), rise 8 px on open, Tab cycles inside, Escape closes after popups; dialogs never
  close inside a render pass (queue on the main thread) (DES-0006).
- Toasts: z 60, stack gap 8, timer bar 2, rate limits for mod toasts per DES-0015.

### 10.7 Close buttons

One recipe, the registered class `button.close` (`UixCloseButtonStyles`, audit CO-01 / ST-03, wave 3): the `button.ghost`
look with a `text-muted` icon at rest, neutral hover (`surface-raised` fill, `text` icon), pressed `surface-raised` darkened 20 %
and `OffsetY` +1, icon 14 (the Sm button icon size), radius md, focus ring per §10.1 where the button takes keyboard focus.
Danger hover is banned (App. A D8). Used by every close button: alert, toast, modal, tier C title bar
(`UixThemedDialogTitleBar.DrawCloseButton`), Worlds shell, main-menu greeting (`mainmenu.greeting.close` defaults to the
recipe), mod manager, BetterMods header close, BetterMods' own Mods-screen X (repainted).

| Variant | Drawn | Hit | Used by |
|---|---|---|---|
| Standard | 28 x 28 (`UixCloseButtonStyles.Size`, button Sm) | 28 | Alert, toast, modal |
| Compact | 20 x 20 (`CompactSize`), centred on the old icon position | >= 24 (`MinHit`) through slop (`HitRect`, `UixElement.HitSlop`; App. A D27), never smaller than vanilla's own rect | 26 px tier C title bar, Worlds shell, greeting (20), mod manager (20 + slop 2), BetterMods header close (24; config editor, license, install queue, log) |

**Decision (user, 2026-12-07; replaces the former open point):** keep the 26 px tier C title bar; the close button draws the
compact 20 px square with the 14 icon and pads its invisible hit area to at least 24 px (D27 slop). Existing window
layouts do not move. The 28 hit minimum of §7.4 applies to the standard variant; the compact variant meets the 24 compact
minimum.

**Placement and the Mods window (2026-12-08).** A window close sits where vanilla's title bar puts its icon: the compact 20
square centred on `UixWorldMapFrameLayout.CloseIconRect` (window x W - 28, y 4 at scale 1; `UixModManagerLayout.WindowCloseRect`),
the same for Worlds, Settings and the Mods window. The Mods window shows exactly one X:

| BetterMods | Mods window close |
|---|---|
| 1.2.8+ (`NativeModManagerLayout.CloseKey` / `HasOwnClose`, read as optional members by `BetterModsBridge`) | BetterMods' own X (`bettermods-close`, both arrangements), left in place with its 24 click area, tooltip, focus and action, painted with this recipe by `BetterModsCloseRestyle` (paint-only Harmony prefix / postfix on its compose / render; never vanilla's red hover). No BetterUIX X, the window does not grow. In BetterUIX's mod manager layout the X is moved onto the title bar's close spot (24 click area centred on it, `UixModManagerLayout.OwnCloseHitRect`); the title bar is not draggable and sits under it |
| 1.2.7 and older (no own X) | BetterUIX's: in the mod manager layout its title bar close; over BetterMods' arrangement a 26 title strip ("Mods" + this close, the window grows by 22 and the content moves down as one block, `UixModManagerLayout.TitleStrip`), or, when the grown window would cover the main menu bar or the background is not fixed-size, the close alone over the top right corner (`OverlayCloseRect`) |
| `RestyleBetterModsScreen` false | Nothing from BetterUIX: 1.2.8+ shows BetterMods' X in its own look, 1.2.7 has no X (as BetterMods ships it) |
| Restyle part failed this activation (logged once) | 1.2.8+: BetterMods' X in its own look. 1.2.7: the title strip / overlay still runs (its own part, `window title bar`) |

## 11. Layering and z-order

Z MUST come from a named constant in this table (or `composer.zDepth` + a named offset); literal z in draw calls is banned
in new code. Add new bands here. Shared band constants live in `UixZ` (`Core/UixZ.cs`, audit LZ-01 / LZ-02, wave 5).

| Band | z | Draw order | Who (symbol) |
|---|---|---|---|
| Backgrounds | owner | -0.1 | `UixCard`, `UixAlert`, `UixHudPanel`; text-field chrome -0.01 |
| Main-menu credits | 25 | | `MainMenuLogoRenderer.CreditsZ`: both credits renderers (`MainMenuCredits`), drawn before the title logo so it lies over them (user decision 2026-12-18) |
| Main-menu title logo | 30 | | `MainMenuLogoRenderer.HomeZ` (in `MainMenuOrnateButton.cs`) |
| Modal scrim | 40 | | `UixZ.ModalScrim`: `UixModal` backdrop, `MainMenuSettingsConfirm` scrim, `mainmenu.home.scrim` (`MainMenuHomeLayerFeature`; the home layer behind menu screens draws with the depth test off, painter's order: credits `CreditsZ` 25, logo `HomeZ` 30, scrim) |
| Dialog content | composer `zDepth` (50 default) | 0 | `UixElement.ZDepth` (default `UixZ.Base`) |
| HUD / menu base | 50 | | `UixZ.Base`: machine gauge parts, Mods screen / mod manager draws, the default z of `SdfShapeRenderer.Draw`, `UixTextTexture.Render`, `UixIconTexture.RenderCentered`; named locals: hotbar panel `UixHotbarHud.PanelZ`, nutrition bar `NutritionBarPatch` `Z` |
| Scroll view | owner | 5 | `UixScrollView`; popups and tooltips (10, 11) render outside its clip |
| HUD overlays | 59-99 | | discovery 59 (`UixZ.Discovery`), hotbar popup 60 (`UixHotbarHud.PopupZ`), toasts 60 (`UixToasts`), map sidebar 80 / 90 (`WorldMapSidebarPatch.PanelZ` / `ExtrasZ`), cinematic fade 90 (`UixZ.CinematicFade`) and letterbox 92 (`UixZ.CinematicLetterbox`), title cards 95 (`UixZ.TitleCard`); all three from the one cinematic overlay HUD dialog (`UixCinematicOverlayHud`) at draw order 0.11, after the default-order HUDs and dialogs, depth writes off, drawn fade, then bars, then cards; on the death screen the fade is drawn instead from the death dialog's own render, before its composers, at 40 (`UixZ.CinematicFadeUnderDialog` = `ModalScrim`), error toast 99 (`UixZ.ErrorToast`) |
| Vanilla scrollbars (tier B) | 200 + `zOffset` | | kept vanilla (DES-0012) |
| Vanilla text buttons / sliders (tier B) | 50 (`UixLegacyTextButtonStyle.Z`, `UixZ.Base`) | | kept vanilla's 50; slider value bubble in the popup band (`UixZ.Popup`, 300) |
| Slot tags | owner + 200 (250 at the base 50) | | `UixZ.Tag(ownerZ)` = grid `ZDepth` + `UixZ.SlotTagOffset` (`UixSlotGridRenderer`): tags and vanilla's "unavailable" cross; `UixItemSlotGrid(Excl).ZDepth` (default `UixZ.Base`) |
| Popup layer | owner + 250 | 10 | `UixZ.Popup(ownerZ)` = owner + `UixZ.PopupOffset`: `UixPopupElement` panels, `UixPopups.LayerDrawOrder`, the slider value bubble (`UixSliderControl`, 300 at the base depth) |
| Screen tooltips (menu, hotbar) | 300 | | `UixZ.ScreenTooltip`; named locals `GuiScreenUixWorlds` / `WorldEditNewWorldView` `TipZ`, `UixHotbarHud.TooltipZ` |
| Dropdown list | 310 | | `UixDropDown` `ListZ` |
| Tooltips | 350 | 11 | `UixTooltip.ZDepth`, `TooltipDrawOrder` |
| Top HUD tooltips | 1000-2000 | | item tooltip card `UixZ.TopHudTooltip` 1000 / well `UixZ.TopHudTooltipInner` 1000.5 (`LegacyHudRestylePatch`), nutrition tooltip 2000 (`NutritionBarPatch.TooltipZ`, `UixNutritionBarRenderer`) |

Private constants (`ListZ`, `TagZ`, `PanelZ`, the nutrition `Z`) count as named; they are listed here so the bands stay
complete.

Depth writes: GUI draws keep the depth test on, so whatever a shape writes at its z hides LATER draws at a lower z (composers
render in order; a tooltip drawn inside one dialog's render precedes the next composer). Shadows therefore never write depth:
`SdfShapeRenderer.Draw` draws an elevated shape's shadow in its own pass with depth writes off (`UixShapeStyle.ShadowOnly`), then
the body (`BodyOnly`) with the caller's state (identical pixels at opacity 1; below 1 the ~1 px anti-aliased ring differs by
`o(1 - o) a H`, accepted). A body that writes depth above other UI must be opaque where vanilla's texture is, or the world shows
through the hole it leaves: make that the style class DEFAULT so documents can still override it (the item tooltip card,
`itemtooltip.card`, defaults to an opaque fill at opacity 1). Trade-off: a translucent override of such a class brings the
see-through hole back wherever another composer lies under it.

Equal z: text and icons share their panel's z and pass the depth test (LEQUAL) reliably only when both depths are equal. A custom
shader therefore takes z through the model-view matrix like vanilla's `Render2DTexture` (`UixDepthMatrix.TranslateZ`, vertex z 0),
never as a vertex z: that can round differently on some GPUs / drivers and can hide the text. Same inputs give equal depths when both
programs evaluate them alike; the order of multiplication does not matter, but fused multiply-add in only one of them can still
differ by one 24-bit depth step. No depth bias either (it breaks shapes drawn over vanilla textures at the same z).

Modal stacking: one modal at a time, popups above it, hover suppressed beneath (`UixOverlays`); unified host DES-0014.

## 12. Motion

| Kind | Rule |
|---|---|
| Functional transitions (hover, press, focus, open/close, expand, toast in/out) | Theme tokens only (`UixMotion.Seconds`, `UixEasing.Resolve`); 0 s when `motion.enabled = false` |
| Fixed functional constants | Popup .96 / .98 scale, modal 8 px rise, slider drag 1.08: allowed as named consts; their duration is a token |
| Literal seconds | Banned in new code; existing ones are deviations: hotbar popup .15 / .35 s (show 3.5 s timing is allowed), machine gauge smoothing .5 s (snap on jumps > 25 %), ingame error fade 250 ms (vanilla-matched), cinematic HUD / chat fade 150 ms in / 600 ms out (user-specified, `UixCinematicHudSettings.DefaultFadeInSeconds` / `DefaultFadeOutSeconds`, snapped by `WithMotion(false)`; the hotbar slide follows the same eased progress, so it snaps too), cinematic title cards 1.2 s in
(rising 10 units) / 5 s hold / 2.5 s out / .4 s gap (user-specified after the in-game test, `UixTitleCardTiming`; at most 5 queued; `WithMotion(false)` snaps the fades and drops
the rise, the hold and the gap stay), cinematic transitions (FEAT-0077, user-specified, `UixCinematicTransitionTiming`): world entry fade from black 1.5 s after a .25 s black
hold once the player's chunk is loaded (at most 5 s wait), death fade to black 1.2 s, respawn fade from black 1.2 s after .25 s, letterbox bars .8 s in / .8 s out, showcase
demo .6 s black hold and 4 s of bars; frame deltas capped at .1 s; `WithMotion(false)` snaps the fades and the bars, every delay, hold and wait stays (the states are kept) |
| Decorative motion | Banned (§5.2) |

**Continuous-motion exceptions** (functional "working / listening" signals). Each MUST stop when `motion.enabled = false`.
One gate (audit MO-01, wave 5): `UixMotion.ContinuousEnabled()` and the clock `UixMotion.AdvanceContinuous` (rests at 0
when off); the off-states are pure (`UixProgressLogic.SpinnerDegrees(s, animate)`, `IndeterminateSegment(s, animate)` /
`IndeterminateStatic`, `ShimmerBand(s, animate)`):

| Motion | Period | Off-state | Status |
|---|---|---|---|
| Spinner (`UixProgressLogic.SpinnerPeriod`) | 0.8 s per turn | Static ring segment (0 degrees) | Gated (wave 5); in-game check pending |
| Skeleton shimmer (`UixProgressLogic.ShimmerPeriod`, file `UixFeedbackLogic.cs`) | 1.6 s | Flat skeleton (no band) | Gated (wave 5); in-game check pending |
| Indeterminate progress (`UixProgressLogic.IndeterminatePeriod`) | 1.4 s | Static 40 % bar at the track start | Gated (wave 5); in-game check pending |
| Text caret blink, vanilla fields | vanilla | vanilla | Vanilla-owned |
| Text caret blink, BetterUIX-drawn fields (`UixCaret.HalfPeriod` in `UixTextEditors.cs`) | .53 s half-period | Caret shown steadily | Allowed as a functional signal; gated (wave 5) |
| Main-menu credits roll (`UixCreditsRoll.ScrollSpeed`; clock `MainMenuCreditsClock` via `UixMotion.AdvanceContinuous`; movie credits and plain list) | 14 px/s, loops | Rests at its start (first lines just below the top fade) | User-requested (FEAT-0057); gated (movie-credits port); in-game check pending |

Not an exception: the hotkey-capture "breathe" pulse is removed (wave 5, App. A D15): `UixHotkeyInput` shows the capture
statically (focus ring while capturing + steady `primary` well edge + "Press a key" text; playground: no animation). The
literal-seconds deviations obey the switch: `UixMotion.Gate(seconds)` snaps the machine gauge smoothing
(`UixMachineGaugeElements`), `UixHotbarPopupTimer.MotionEnabled` snaps the hotbar popup fades (show time 3.5 s kept).

## 13. Registry of established things

**Search here before creating anything. Update in the same change.**

### 13.1 Themes

| Id | Source of truth | Shipped | Notes |
|---|---|---|---|
| `default` | `playground/theme.default.json` = `UixDefaultTheme.Dark` | yes (code) | Frozen; only the raw `UixThemePresets.TryGet` fallback (config files fall back to `ash-blood`, §3.2) |
| `ember-ash` | `playground/themes/ember-ash.json` | embedded | |
| `ash-blood` | `playground/themes/ash-blood.json` | embedded | **Default** (`ThemeConfig.DefaultPreset`) |
| `rustbound` | `playground/themes/rustbound.json` | playground only | TODO-0057 |
| `grave-moss` | `playground/themes/grave-moss.json` | playground only | TODO-0057 |

Embedding: `BetterUIX.Controls/BetterUIX.Controls.csproj` `EmbeddedResource`. Registry `UixThemePresets` (`DefaultId`,
`EmberAshId`, `AshBloodId`); playground list `playground/js/presets.js`; sync `PlaygroundSyncTests`; design DES-0008.
Switching: `ThemeHost.SelectAndSave` -> `UixRuntime.SetTheme` / `ThemeChanged` -> `ModConfig/betteruix-theme.json`;
entry points `.uixtheme`, Settings > Interface > Theme, showcase Tokens view.

### 13.2 Style classes (`UixStyleRegistry`)

Naming: lowercase dot path `area.part[.state]`. Registration: `UixStyleRegistry.RegisterBuiltIns` (`Core/UixStyles.cs`)
or a feature hook called from it (`UixWorldsStyles`, `UixMainMenuSettingsStyles`, `UixModsScreenStyles`,
`UixBetterModsStyles`, `UixLoadingScreenStyles`, `UixPauseMenuStyles`, `UixWindowPartStyles`, `UixTutorialHudStyles`,
`UixBossBarLabelStyles`, `UixHudToolModeStyles`, `UixTitleCardStyles`, `UixCinematicStyles`; `UixWorldEditStyles` via `UixWorldsStyles`).
Overrides: `ModConfig/betteruix-styles/*.json` (`UixVisualJson`, `StyleConfig`); a document using a built-in name
restyles that class. Mod classes `{modid}:{name}` via `BetterUixApi.RegisterStyle`, tracked per mod and re-applied after
`ResetToBuiltIns`. Paths below are under `BetterUIX.Controls/`.

| `*Styles` class (file) | Classes |
|---|---|
| `UixButtonStyles` (`Controls/UixButtonStyles.cs`) | `button.{primary,secondary,outline,ghost,danger}` |
| `UixCloseButtonStyles` (`Controls/UixCloseButtonStyles.cs`) | `button.close` (the one close-button recipe, §10.7) |
| `UixOrnateButtonStyles` (`Controls/UixOrnateButtonStyles.cs`) | `button.ornate.{adventure,quests,inventory,map,spells}` (one per `UixOrnatePalette.All`) |
| `UixCardStyles` (`Controls/UixButtonStyles.cs`) | `card`, `card.raised` |
| `UixFormStyles` (`Controls/UixFormStyles.cs`) | `input`, `input.invalid`, `input.action` (an action inside a field: the search clear button and the trailing action icon of `UixSearchInput` (`ActionIcon`, menu `UixFieldActionMenu`); fill + icon colour per state, transparent at rest, pressed while its menu is open; playground `.uix-input-group__action`), `checkbox`, `checkbox.checked`, `radio`, `radio.checked`, `switch`, `switch.checked`, `slider`, `label`, `label.muted` (secondary text: muted labels, alert / panel bodies, toggle descriptions; also the block info HUD title (`label`) and detail (`label.muted`) via `UixBlockInfoHudStyles`), `label.danger` |
| `UixNumberEditor` (`Controls/UixNumberEditor.cs`) | `input.stepper` |
| `UixSelectionStyles` (`Controls/UixSelectionStyles.cs`) | `nav`, `popover` (popup lists, dropdown / context menus), `menu` (static list menu), `menu.context` (context-menu target area), `menu.item`, `menu.item.danger` (menu-panel rows: hover / pressed wash; hover recipe §10.1 "Rows on a raised surface") |
| `UixNavigationStyles` (`Controls/UixSelectionStyles.cs`) | `nav.item`, `nav.item.selected` (vertical tab / nav list items: vertical `UixTabs`, `UixNavList`, the Mods screen's profile list), `tabs.track`, `tabs.thumb` (pill tabs / segmented), `tabs.indicator` (underline / rail indicator: fill colour), `tabs.item` (underline tab: hover / pressed wash, text), `tabs.segment` (pill tab / segment: text, pressed wash), `accordion.header` (header hover / pressed wash and press offset), `nav.heading` (non-clickable group heading in a vertical nav list, `UixTabItem.Heading`: text colour only; the settings window's "Mods" heading), `nav.scroll` (a nav list's overflow arrows `UixNavScrollArrow`, pure `UixNavOverflow`: wash + chevron, disabled at the list's ends), `tabs.scroll` (a horizontal `UixTabs` strip's overflow arrows, left and right of tabs wider than the strip, pure `UixTabOverflow`: by default the `nav.scroll` look, disabled at the strip's ends; playground `.uix-tabs__scroll`) |
| `UixSettingsStyles` (`Vanilla/UixSettingsStyles.cs`) | `settings.actionbar` (the settings window's Save / Revert bar under a page with pending edits: raised surface 55 %, 1 px border frame, radius md; drawn by the generic `UixStyledBox`), `settings.status.{info,ok,warning,error}` (its status line: muted / success / warning / error text) |
| `UixDataStyles` (`Controls/UixDataStyles.cs`) | `list.row` (`UixList` row hover / pressed wash), `table.row` (`UixTable` body row hover / pressed wash), `picker.cell` (choice grid / icon picker cells: hover / pressed) |
| `UixModalStyles` (`Controls/UixModal.cs`) | `modal.scrim` (fill colour; the modal panel is `card` at elevation 4) |
| `UixStatusBarStyles` (`Controls/UixStatusBarStyles.cs`) | `statusbar` (window status bar strip: top rule = border colour / width, muted text; ghost buttons on it) |
| `UixFeedbackStyles` (`Controls/UixFeedbackStyles.cs`) | `badge.{primary,secondary,outline,info,success,warning,danger,count}` (`badge.count` = the neutral count pill, CO-06), `alert.{info,success,warning,danger}`, `callout.{info,success,warning,danger}`, `chip`, `chip.selected`, `panel`, `tooltip`, `toast`, `progress.track`, `progress.bar.{info,success,warning,danger}`, `skeleton`, `skeleton.shimmer` (fill colour), `divider` (fill colour) |
| `UixScrollbarStyles` (`Controls/UixScrollbarStyles.cs`) | `scrollbar.track`, `scrollbar.thumb` (every BetterUIX-drawn scrollbar; lanes `FullLane` 14 / `CompactLane` 10) |
| `UixSlotStyles` (`Controls/UixSlotStyles.cs`) | `slot` (slot frame: Normal, Hover, Active = highlighted / drag-distribute; Disabled unused; drawn by `UixItemSlotGrid`, `UixItemSlotGridExcl` and vanilla / mod grids restyled by `RestyleSlotGrids`), `slot.selected` (keyboard-selected slot / a bar's active slot; Normal used), `slot.tinted` |
| `UixTradeStyles` (`Controls/UixTradeStyles.cs`) | `slot.tag`, `currency`, `auction.cell`, `auction.cell.selected`, `auction.cell.icon` |
| `UixChatStyles` (`Controls/UixChatStyles.cs`) | `chat.tab`, `chat.tab.active`, `chat.unread`, `chat.input`, `chat.input.group` |
| `UixToolDialogStyles` (`Controls/UixToolDialogStyles.cs`) | `hint.info`, `hotkey.well`, `status.ok`, `status.error` |
| `UixRecipePreviewStyles` (`Controls/UixRecipePreview.cs`) | `recipe.preview` (read-only recipe text well of `UixRecipePreview`: input well fill, 1 px border, radius md, TextColor = recipe text; the `hotkey.well` look without hover), `recipe.preview.error` (the same well while the text is a recipe error; TextColor = warning). Reused: `badge.info` (lock badge), `label.muted` (empty hint text). First user: A Culinary Artillery's mixing bowl (`ReplaceMixingBowlDialog`); playground `.uix-recipe-preview`, `MIXING_BOWL_CLASSES` |
| `UixSlotHintStyles` (`Controls/UixSlotHint.cs`) | `slot.hint` (empty-slot hint icon of `UixItemSlotGrid.EmptySlotHint`: TextColor = icon colour, Normal text-muted x 0.35 = the background-icon alpha, Hover x 0.6 while the empty slot is hovered; a slot's own vanilla `BackgroundIcon` wins; playground `.uix-slot__hint`) |
| `UixMapSidebarStyles` (`Vanilla/UixMapSidebarStyles.cs`) | `map.sidebar.row` (header and layer rows of the world map's layer sidebar: Normal no fill, text-muted; Hover white at .15 alpha, text; Active = Hover, §10.1; a layer that is on rests in `text`; playground `.uix-iface-sidebar__header` / `__row`, export from the header or a layer that is off) |
| `UixVanillaControlStyles` (`Controls/UixVanillaControlStyles.cs`) | `toggle`, `toggle.on`, `dropdown`, `dropdown.menu`, `dropdown.option`, `dropdown.option.selected` (the selected row of a single-select list: Normal, Hover; derived from `dropdown.option` as registered, so a document for that class alone restyles it too; a document of its own wins and is not derived again), `slider.track`, `slider.fill`, `slider.value`, `slider.alarm` |
| `UixNutritionBarStyles` (`Vanilla/UixNutritionBar.cs`) | `nutrition.{fruit,vegetable,grain,protein,dairy}`, `nutrition.track`, `nutrition.tooltip` |
| `UixItemTooltipStyles` (`Vanilla/UixHudRestyle.cs`) | `itemtooltip.card` (restyled vanilla item tooltip card, `RestyleItemTooltips`; Normal drawn: the `card.raised` look at radius md, elevation 3, its fill forced opaque at opacity 1 by default because the card writes depth over later composers; a translucent override brings the see-through hole back, see "Depth writes" under the z table) |
| `UixMainMenuStyles` (`Vanilla/UixMainMenu.cs`) | `mainmenu.credits.name`, `mainmenu.credits.heading` (every `mainmenu.credits.*` class: BorderColor / BorderWidth = the text outline under the fill, `UixTextOutline`; default black 1.5 rounded per scale, `UixCreditsOutline`, playground `CREDITS_OUTLINE` as `-webkit-text-stroke`; department heading; the movie credits draw it at the theme `xl` size, heading weight), `mainmenu.credits.title`, `mainmenu.credits.subtitle` (title card), `mainmenu.credits.subheading` (translator language), `mainmenu.credits.role` (FEAT-0057 movie credits; list `UixMainMenuStyles.CreditsClasses` = playground `MAIN_MENU_CREDITS_STYLE_CLASSES`, mixes `UixCreditsMovieStyle`; the roll's fade is a per-line draw tint, never part of a class), `mainmenu.footer`, `mainmenu.greeting`, `mainmenu.greeting.close`, `mainmenu.bar`, `mainmenu.worldtabs`, `mainmenu.worldtab`, `mainmenu.worldtab.active`, `mainmenu.home.scrim` (the dim overlay over the logo and credits behind the other menu screens: theme `overlay` x `HomeScrimAlpha` 0.75; playground `MAIN_MENU_STYLE.homeScrimAlpha`, mock element `.uix-mainmenu__homescrim`), `mainmenu.login.background` (the login / update screens' fill around the login background art: opaque `UixMainMenuStyles.LoginBackgroundHex` `#2f2824`, the art's edge colour, theme-independent; no playground mock, D16) |
| `UixWorldsStyles` (`Vanilla/UixWorldsStyles.cs`) | `worlds.list`, `worlds.row`, `worlds.row.selected`, `worlds.row.error`, `worlds.row.icon`, `worlds.tooltip`, `worlds.empty`, `worlds.scrim`, `worlds.tab.count`, `worlds.modal.error` |
| `UixWorldEditStyles` (`Vanilla/UixWorldEditStyles.cs`) | `worldedit.header`, `worldedit.section`, `worldedit.row`, `worldedit.row.disabled`, `worldedit.row.mod`, `worldedit.facts`, `worldedit.playstyle`, `worldedit.playstyle.selected`, `worldedit.playstyle.disabled` |
| `UixMainMenuSettingsStyles` (`Vanilla/UixMainMenuSettingsStyles.cs`) | none yet (hook exists; menu settings reuse in-game settings classes; add `mmsettings.*` here) |
| `UixModsScreenStyles` (`Vanilla/UixModsScreenStyles.cs`) | `mods.card`, `mods.card.selected`, `mods.card.off`, `mods.card.error`, `mods.card.icon`, `mods.card.version`, `mods.cardbutton`, `mods.cardbutton.warning`, `mods.cardbutton.disabled`, `mods.profiletab`, `mods.profiletab.viewed`, `mods.profiletab.applied`, `mods.detail`, `mods.empty`, `mods.version.remote`, `mods.updatestatus`, `mods.note` (mod manager layout notes / group label), `mods.card.dim` (veil over a switched-off card), `mods.cardbutton.icon` / `mods.cardbutton.icon.off` (square icon card buttons: BetterMods' icon card buttons, e.g. its diagnostics toggle, and the mod manager row's "more" button; the framed `mods.cardbutton` look, also at rest, 14 `activity` glyph; off = muted glyph) and `mods.cardbutton.icon.slash` (the off slash: danger text, background halo; `UixModCardIconButtons`), `mods.profile.accent` (bar at the left edge of the viewed profile in a profile list, `UixProfileAccent`: 3 wide, 3 from the edge, 6 from top and bottom; main menu and Mod Profiles in a world), `mods.bulk.mixed` (toggle-all box while only some of the shown mods are on, `BulkClass`; the box is `checkbox` / `checkbox.checked` otherwise). In a world BetterMods' Mod Profiles uses the same classes, plus `nav.item*`, `chip*`, `badge.*` |
| `UixBetterModsStyles` (`Vanilla/UixBetterModsStyles.cs`) | `bettermods.scrim`, `bettermods.body`, `bettermods.link`, `bettermods.header`, `bettermods.status`, `bettermods.popup`, `bettermods.browse.row`, `bettermods.browse.logo`, `bettermods.dropdown.highlight`, `bettermods.input.focus`, `bettermods.highlight`, `bettermods.toast` / `bettermods.toast.error` (notifications on the main menu: raised surface; error = danger mixed in, 14 % to 10 %; its Hover 24 % to 20 % with a lighter danger border), `bettermods.toast.accent` / `bettermods.toast.error.accent` (the bar at their left edge), `bettermods.menu.entry` (entry of a BetterMods popup menu in a world, e.g. the version menu: no fill; Hover = raised surface lightened 15 %; the chosen entry is `dropdown.option.selected`, its check mark the text colour of `bettermods.highlight`). Small error text on these screens is `UixBetterModsStyles.ErrorText` (danger mixed with 30 % white, at least 4.5:1 in every preset) |
| `UixLoadingScreenStyles` (`Vanilla/UixLoadingScreen.cs`) | `loading.panel`, `loading.panel.error`, `loading.status`, `loading.logline`, `loading.logline.meta`, `loading.logline.error`, `loading.message`, `loading.title`, `loading.reason`, `loading.backdrop` (full-window backdrop of the developer log screen: theme background, opaque) |
| `UixPauseMenuStyles` (`Vanilla/UixPauseMenu.cs`) | `pause.scrim`, `pause.panel`, `pause.heading`, `pause.status`, `pause.status.ok`, `pause.status.warn`, `pause.body` |
| `UixWindowPartStyles` (`Vanilla/UixWindowPartStyles.cs`) | `gauge.flame` (Normal low / Active full / Disabled out), `gauge.fuel`, `gauge.liquid` (well under the liquid: the `panel` look), `gauge.liquid.rim` (border-colour rim over the liquid), `gauge.liquid.level`, `gauge.liquid.empty`, `window.grip`, `system.signal`, `system.signal.lit`, `drawer.toggle` (stats-drawer tab: hover / pressed) |
| `UixTutorialHudStyles` (`Vanilla/UixTutorialHud.cs`) | `tutorial.step` (current step text), `tutorial.step.done` (finished step text, text x `DoneAlpha` 0.7), `tutorial.check` (checkmark before a finished step, success x 0.7); text classes: Normal TextColor with the class opacity folded in (`UixTutorialHudStyles.TextOf`) |
| `UixFlatListGroupStyles` (`Vanilla/UixFlatListGroup.cs`) | `flatlist.group` (non-clickable group header row of the themed flat list, `UixFlatListGroupHeader`; first user: the EvenBetterHandbook skin's result tiers Tutorials / Title / Components / Text. A row class, not a text class: TextColor = label (default text-muted), BorderColor / BorderWidth = the divider under it (default border, 1), no fill, uniform; label size Sm at the theme heading weight; geometry `UixFlatListGroupLayout`; playground `FLAT_LIST_GROUP` / `FLAT_LIST_GROUP_CLASS`, demo `.uix-flatlist__group`) |
| `UixBossBarLabelStyles` (`Vanilla/UixBossBarLabel.cs`) | `bossbar.label` (HudBosshealthBars name label, `RestyleBossBarLabel`: TextColor = glyphs, BorderColor / BorderWidth = outline under the fill, theme shadow x 0.7, 1.5 rounded per scale; font = theme medium face at the Sm size; playground `BOSS_BAR_LABEL`, demo `.uix-iface-hud-boss__name`) |
| `UixTitleCardStyles` (`Vanilla/UixTitleCards.cs`) | `titlecard.title` (welcome / custom card title: TextColor = glyphs, theme text; BorderColor / BorderWidth = the drop shadow straight down, theme shadow x 0.8, 2 rounded per scale), `titlecard.title.storm` (storm cards; same default until the `instability` token exists, TODO-0224), `titlecard.subtitle` (theme text x 0.85, same shadow fields), `titlecard.rule` (colour-only: the thin rule under the title, theme text-muted x 0.7, fading out to both ends), `titlecard.scrim` (colour-only: the soft full-width band behind the card, theme shadow x 0.55 on its centre line, fading out above and below); fonts: heading face at `2xl` x 1.6, subtitle the medium face at `lg` (FEAT-0078, `CinematicTitleCards`; playground `TITLE_CARD_STYLE` / `TITLE_CARD_CLASSES`, demo `.uix-iface-hud-titlecard` in the Interfaces HUD section) |
| `UixCinematicStyles` (`Vanilla/UixCinematicTransitions.cs`) | `cinematic.fade` (colour-only: the fade-through-black layer at full coverage, theme shadow x 1, opaque black by default; a translucent override leaves the world dimly visible at full coverage, under the death screen too), `cinematic.letterbox` (colour-only: both letterbox bars, theme shadow x 1) (FEAT-0077, `CinematicFadeTransitions` / `CinematicLetterbox`; playground `CINEMATIC_STYLE` / `CINEMATIC_CLASSES`, demo `.uix-iface-hud-cinematic` in the Interfaces HUD section, next to the title card) |
| `UixHudToolModeStyles` (`Vanilla/UixHudPlacement.cs`) | `hud.toolmode` (box behind the tool-mode icon at the crosshair, `MoveToolModeIcon`: the HUD overlay panel look of `UixHudPanelStyles.Panel` (default kind) at radius sm; the mode texture is drawn on top, inset `UixHudPlacement.ToolModeGlyphInset`; playground `HUD_TOOL_MODE_CLASS`, demo `.bil-mode` in `views/mockups/hud-layout.js`) |
| `UixExtraStatbarStyles` (`Vanilla/UixExtraStatbars.cs`) | `hud.statbar.{owner}.{key}` (one class per extra HUD status bar, TODO-0469: a `GuiElementStatbar` with its own caller colour in another HUD than vanilla `HudStatbar`, in the hotbar band of the lower screen half, e.g. `hud.statbar.hydrateordiedrate.thirststatsbar`; owner = the HUD type's mod id, key = the element key, sanitized by `UixExtraStatbarStyles.ClassName`; registered on first sight, default = the bar's own colour at alpha 1 (`DefaultColor`), drawn colour = the class's Normal `FillFrom`, from which the restyled bar derives gradient, ghost, ring and glow like the built-in bars; `RestyleStatbars`; playground `HUD_EXTRA_STATBAR_CLASS_PREFIX`, demo bar "Extra HUD bar" in the Interfaces view, showcase Interfaces > HUD) |
| `UixHydrateOrDiedrateDeficitStyles` (`Vanilla/UixHydrateOrDiedrateDeficit.cs`) | `hud.statbar.hydrateordiedrate.nutritiondeficitstatbar` (TODO-0471, `RestyleHydrateOrDiedrateDeficitBar`: HydrateOrDiedrate's nutrition-deficit bar drawn in the top third of the HUD satiety bar's fill area, ONE bar with it: one track and border (the theme's stat bar track), no border or divider between the parts, colour alone tells them apart, the parts' segments square where they meet (`UixSatietySplitLayout` `StripRadii` / `BarRadii`, `UixStatbarRenderer.DrawSplit`); the split is computed on the fill area (border removed once; 10-unit bar at scale 1: 8 px fill = 3 px strip + 5 px satiety, each part at least `MinPartHeight` = max(2 px, round(2 x scale))); the satiety ticks run through both parts (same max saturation, so they line up); built-in, default = HoD's own orange 1 / 0.5 / 0 made opaque (`OwnColor`, `DefaultColor`), drawn colour = the class's Normal `FillFrom` (gradient and flash ring derive from it like the stat bars; its ring goes around the whole bar); the nutrition bar (`ShowNutritionBar`) stays flush under the bar's outer edge; playground `HUD_SATIETY_SPLIT` / `HOD_DEFICIT_CLASS` / `HOD_DEFICIT_OWN_COLOR`, demo "HydrateOrDiedrate deficit strip" (with the nutrition bar) in the Interfaces view, showcase Interfaces > HUD) |

Colour-only classes (`divider`, `skeleton.shimmer`, `tabs.indicator`, `modal.scrim`, `gauge.liquid.*`, `system.signal*`,
`bettermods.dropdown.highlight`) draw their Normal fill colour with the class opacity folded in (`UixFeedbackStyles.FillOf`).
Playground tagging (audit CL-08): `views/_html.js` builders, `widgets/*` and `ornate.js` tag the core demos;
`widgets/index.js` `STYLE_TAG_RULES` tags the remaining static markup (badges, alerts, progress, skeleton, panels, cards,
menus, tabs) and keeps checked / selected state classes in step.
Common reuse: menu/loading/pause buttons `button.ornate.adventure`; Worlds / world-edit windows `card`, their modals
`card.raised`; BetterMods dialogs and windows `bettermods.popup`, their dropdowns `dropdown`; loading `scrollbar.*`, `button.ghost`, `mainmenu.bar`;
pause `switch.checked`; mod manager (`UixModManagerLayout`, mockup `mm-c`) `nav.item*`, `statusbar`, `chip*`, `badge.*`,
`button.*`, `checkbox*`; main-menu confirmation / message `modal.scrim` (confirm), `card`, `button.close`, `button.danger`
(destructive answers only); login / update `card.raised` over the login art on `mainmenu.login.background` (`mainmenu.home.scrim`
without the art); server dashboard `card`, `button.*`,
`button.close`; mod downloads existing classes only; restyled vanilla text buttons `button.secondary`, sliders `slider*`,
dropdowns / toggles / inputs `dropdown*`, `toggle*`, `input` / `input.stepper`; dev tool tabs `card` rail (elevation 0) +
`nav.item*`.

**Not registered yet (hard-coded looks, TODO-0178)**, convert before restyling: `UixDataStyles` remainder
(`Controls/UixDataStyles.cs`: well, avatar, selected row, config rows, table header, icon cells), `UixHotbarStyles`
(`Controls/UixHotbarLayout.cs`), `UixNavigationStyles` remainder (accordion frame, pagination), `UixFlatListStyles`
(`Vanilla/UixFlatListLayout.cs`), `UixHudPanelStyles`, `UixStatbarStyles`, `UixItemTooltipStyles`, `UixKeyHintStyles` (all
`Vanilla/UixHudRestyle.cs`), `UixLegacyStyles` (`Vanilla/UixLegacyRestyle.cs`). Also classless today: error toast and
discovery banner (`UixHudRestyle`), the static crafting arrow / progress-arrow head (`UixMachineGaugeElements`, token lerps).
The stats-drawer toggle resolves `drawer.toggle` (TODO-0272). The map-sidebar check boxes resolve `checkbox` / `checkbox.checked` (wave 5, ST-04), its header and rows `map.sidebar.row`.

Library looks still drawn through helper methods, not registered classes (not overridable by style JSON; same TODO):
`RaisedSurface` uses outside the registered popover / menu / tabs classes, spinner
(`UixProgress`), item-tooltip card (`UixItemTooltipStyles`, listed above), accordion frame,
pagination stepper, slider range parts (`UixSlider`), hotkey caps / capture well (`UixHotkeyInput`). Proposed class names
when converted: `slider.range`, `accordion`, `stepper.*`, `hotkey.cap`. Converted in wave 3 (audit CL-01):
`tooltip`, `toast`, `progress.*`, `skeleton*`, `divider`, `popover`, `menu`, `menu.context`, `tabs.*`, `modal.scrim`
(the modal shell is `card`; multi-select chips resolve `chip`; scroll-view thumbs `scrollbar.*`). Converted in wave 5
(audit ST-01): `tabs.item` (underline-tab hover fill), `tabs.segment`, `accordion.header`, `list.row`, `table.row`.
Converted in the ST-01 follow-up (TODO-0272): `menu.item`, `menu.item.danger` (menu-row highlight; `ItemHighlight` is its
Hover fill), `picker.cell`, `drawer.toggle`.

### 13.3 Config (`%APPDATA%/VintagestoryData/ModConfig/`)

| File | Owner | Content |
|---|---|---|
| `betteruix-vanilla.json` | `UixVanillaUiConfig` + `UixVanillaUiConfigJson` (Controls), loader `BetterUIX/Vanilla/VanillaUiConfig.cs` | Keys below, default true except `MainMenuBackgroundMotion` / `MainMenuBackgroundParticles` (false), `MainMenuBackgroundFile` (string, `""`), `UiFontWeight` (weight name, `"Regular"`) and `UiFontItalic` (false); `LanguageFonts` and `ArabicText` (§6); yield-mode objects / lists `CompatModes`, `CompatIgnoreOwners`, `IncompatibleMods` |
| `betteruix-theme.json` | `BetterUIX/ThemeConfig.cs` | `preset` + token overrides |
| `betteruix-dialogsizes.json` | `BetterUIX/Vanilla/DialogSizeStore.cs` | Remembered window sizes |
| `betteruix-mainmenu.json` | `UixMainMenuPrefs`, `UixGreetingDismissal`; store `MainMenuPrefsStore` | `dismissedGreetingHash`: SHA-256 of the greeting text the player closed (shown again when the text changes) |
| `betteruix-worlds.json` | `WorldsPrefsStore` | Worlds window prefs (sort, mode) |
| `betteruix-styles/*.json` | `BetterUIX/StyleConfig.cs` | Data-defined style classes (exporter output) |
| `betteruix-backgrounds/` | `MainMenuBackgroundFeature` (folder created when the menu feature applies), pure side `UixMainMenuBackground` | Animated main menu background files (GIF / WebP); the one played is named by `MainMenuBackgroundFile` |

Mod dependency (`BetterUIX/modinfo.json`): `"bettermods": "1.2.9"`, a minimum (the game loads a mod only when the
dependency is enabled and `SemVer(installed) >= 1.2.9`; 1.2.7 brought the early-load contract, 1.2.9 is the first BetterMods
that reads the declaration from `"custom": { "betterMods": { "earlyLoad", "earlyUnload" } }`). The block sits under
`custom` because the mod DB rejects unknown root keys in `modinfo.json` (its validator ignores everything inside `custom`). The
main-menu gate (`MainMenuEarlyEntry.LoadFromModSystem`: `IsModEnabled("bettermods")`) and the bridges' optional-member
checks stay as guards.

`UixVanillaUiConfig` keys:
- **Replace** (tier C / HUD): `ReplaceContainerDialog`, `ReplaceHotbar`, `ReplaceWaypointDialogs`, `ReplaceWorldMapFrame`,
  `ReplaceTitleBarMovableMenu`, `ReplaceMachineDialogs`, `ReplaceSelectorDialogs`, `ReplaceInventoryDialog`,
  `ReplaceCharacterDialog`, `ReplaceDeathScreen`, `ReplaceCharacterStatsPanel`, `ReplaceSettingsWindow`,
  `ReplaceTextInputDialogs`, `ReplaceBookDialogs`, `ReplaceJournalDialog`, `ReplaceConfirmDialog`,
  `ReplaceHandbookDialog`, `ReplaceCharacterCreation`, `ReplaceNpcDialogue`, `ReplaceSystemDialogs`,
  `ReplaceTraderDialogs`, `ReplaceChatDialog`, `ReplaceCreativeInventory`, `ReplaceCreativeToolDialogs`,
  `ReplaceJsonDialogs`, `ReplaceMainMenu`, `ReplaceMainMenuWorlds`, `ReplaceMainMenuWorldEdit` (New / Modify / Customize world edit inside the Worlds window; needs
  `ReplaceMainMenuWorlds`; off = vanilla's full-page screens),
  `ReplaceMainMenuSettings`, `ReplaceMainMenuConfirm` (vanilla's main-menu confirmation as a themed modal card, §9.4; off =
  vanilla's dialog; needs `ReplaceMainMenu`), `ReplaceMainMenuMessage` (vanilla's message screen as a themed card, §9.4; needs
  `ReplaceMainMenu`; off = vanilla's page), `ReplaceMainMenuModDownloads` (vanilla's mod download screen `GuiScreenDownloadMods`:
  the disclaimer and install-list cards over the home layer, built from existing classes, vanilla's handlers and download tasks
  untouched; needs `ReplaceMainMenu`; off = vanilla's screen), `ReplaceMainMenuLoginUpdate` (login form and update download as a
  themed card over the menu background; vanilla keys, handlers and credential handling kept; a login screen cached before the
  menu patches stays vanilla; needs `ReplaceMainMenu`), `ReplaceMainMenuServerDashboard` (the Vintagehosting server dashboard,
  vanilla `GuiScreenServerDashboard`, repainted in place: frame `card`, text buttons `button.*` per
  `UixServerDashboardStyles.ButtonVariant`, close X `button.close` going home; vanilla's sub-screens, keys and probes unchanged;
  needs `ReplaceMainMenu`), `ReplaceIngameError`, `ReplaceIngameDiscovery`, `MoveBlockInfoHud` (the block / entity info HUD above
  the temporal gear instead of the top centre: bottom at min(gear top, highest status bar) - gap - lift, growing upward, capped at
  min(height cap, bottom - crosshair clearance line), extra lines clipped with a fade, vanilla's top centre when not even the name
  line fits; geometry `UixHudPlacement`, live positions `HudPlacementProbe`; approved mockup `views/mockups/hud-layout.js`; while
  the moved panel is visible the held-item interaction help is lifted so its bottom sits `UixHudPlacement.InteractionHelpGap` above
  the panel top whenever they would overlap, `UixHudPlacement.InteractionHelpTop`, TODO-0468),
  `MoveToolModeIcon` (the tool-mode icon next to the crosshair on a `hud.toolmode` box instead of centre + 200 / top 8),
  `MoveHeldItemName` (the held-item name popup beside the gear, left of the widest info panel and above the highest status bar;
  BetterUIX hotbar only, needs `ReplaceHotbar`). The three are `HudKeys`; no numeric tunables in the file (gap, lift, clearance,
  cap and icon offset are `UixHudPlacement` consts).
- **Restyle** (tier B / screens): `RestyleBetterModsScreen`, `RestyleBetterModsIconButtons` (BetterMods 1.2.15+ icon card buttons
  - its diagnostics on/off toggle - as BetterUIX icon buttons in all three Mods screen layouts: restyled card, BetterUIX row beside
  "more", and BetterMods' native layout through its `ModCardIcons` paint contract v1 (`Draw` / `DrawFrame` / `DrawHover` prefixes,
  painting only); needs `RestyleBetterModsScreen`; off = elided label / row menu entry / BetterMods' own look),
  `RestyleBetterModsLicense`, `RestyleBetterModsInstallQueue`, `RestyleBetterModsLog`, `RestyleBetterModsProgress` (BetterMods' windows of
  these names on the main menu, `docs/concepts/bettermods-windows/`) and `RestyleBetterModsToasts` (its notifications there); all need `RestyleBetterModsScreen`;
  `RestyleBetterModsLicenseDialog`, `RestyleBetterModsOpenPageDialog`, `RestyleBetterModsPerformanceDialog` (its dialogs in a world:
  which button is primary, plus two text tones, on top of the global restyles; need `RestyleTextButtons`); each off = without that
  part; a BetterMods without the window: nothing happens, nothing is logged;
  `RestyleBetterModsProfilesDialog` (its Mod Profiles window in a world, native and classic layout: profile list / tabs, chips, toggle-all
  box, rows and cards, version menu, rename panel, notices, the "No mods match" text), `RestyleBetterModsBrowserDialog` (its mod browser in a
  world: rows, logos, links, text tones, primary "Queue install") and `RestyleBetterModsConfigDialog` (its config editor in a world: large
  switch, tall slider with its value, invalid fields, section headings, primary "Save"); paint only, recognised by dialog name, element type
  and key, never by text; an unexpected layout leaves that window in today's look and logs once; independent of
  `RestyleBetterModsScreen` (these run in a world, the menu's marks are not read); the eleven are last in `Keys`,
  `RestyleLoadingScreens`, `RestyleMainMenuDevLog` (developer
  mode's loading dialog as a themed log viewer, §9.4; needs the main-menu gate; independent of `RestyleLoadingScreens`; the key
  lives in the main-menu `Keys` list), `RestylePauseMenu`,
  `RestyleScrollbars`, `RestyleSlotTints`, `RestyleInsets`, `RestyleSwitches`, `RestyleDialogBackgrounds`,
  `RestyleGameOverlays`, `RestyleStatbars`, `RestyleItemTooltips`, `RestyleKeyHints`, `HideVanillaFocusOverlay` (restyle
  group: hides vanilla's Tab focus overlay for `IUixFocusRingOwner` elements, §10.1; one reference-counted prefix shared by both
  hosts, `FocusOverlayPatch.Acquire` / `Release`, removed by its own patch method only), `RestyleBlockInfoHud` (block / entity
  info HUD text: theme faces at the theme text sizes (user decision 2026-12-09: title `UixTextSize.Base` 17, detail
  `UixTextSize.Sm` 15 instead of vanilla's 20 / 14; vanilla still measures the box with the swapped fonts), title `label`
  medium, detail `label.muted`, VTML colours mapped; the panel stays
  `RestyleGameOverlays`), `RestyleTutorialHud` (tutorial HUD: 10 px off the right edge, step text from the `tutorial.*` classes;
  replacing prefix on `HudTutorial.loadHud`, `TutorialHudPatch`), `RestyleBossBarLabel` (boss health bar name label: themed
  font via `bossbar.label`; element, text and bounds stay vanilla; TODO-0140), `RestyleDevToolDialogs` (themed vertical tabs
  of the Transform / Block Hitbox editors, composer `transformeditor`: window-card rail (`card`, elevation 0) + `nav.item` /
  `nav.item.selected`, vanilla geometry; drawing only), `RestyleTextButtons` (vanilla `AddButton` / `AddSmallButton` in the
  `button.secondary` look over vanilla's bounds, font and text placement; text-only `EnumButtonStyle.None` buttons stay
  vanilla; Mods-screen-marked buttons keep the Mods look), `RestyleSliders` (vanilla `AddSlider` drawn like
  `UixSliderControl`: `slider.track`, `slider.fill`, `slider`, `slider.value`, `slider.alarm`), `RestyleDropDowns`,
  `RestyleToggleButtons`, `RestyleTextInputs` (TODO-0208: vanilla dropdowns incl. their list, toggle / icon buttons and text /
  number / area inputs drawn with the `UixDropDown` / `UixListMenu`, `UixToggleButton` and `UixNumberEditor` looks; castable
  BetterUIX subclasses are skipped via `LegacyRestyle.DrawsLikeVanilla`; BetterMods-marked elements keep the Mods screen paint),
  `RestyleSlotGrids` (vanilla and mod item slot grids, `GuiElementItemSlotGrid` / `GuiElementItemSlotGridExcl` and other
  `GuiElementItemSlotGridBase` subclasses that keep vanilla's `RenderInteractiveElements`, drawn by BetterUIX's slot renderer like
  `UixItemSlotGrid`: classes `slot` / `slot.selected`, a slot's own `HexBackgroundColor` through `slot.tinted`; replacing render-time prefix
  `LegacySlotGridPatch`, drawing only: clicks, packets, tooltips, items and overlays stay vanilla; yield feature `RestyleSlotGrids`:
  steps aside (every grid draws vanilla, one Notification per foreign owner) for a foreign transpiler on `RenderInteractiveElements`, a
  foreign prefix on it that runs after ours, or any foreign patch on the skipped callee `DrawSlotBackgrounds` (role
  `UixTargetRole.Skipped`); foreign postfixes on `RenderInteractiveElements` coexist; re-checked on the first draw, at world join and
  at most every 5 s while grids draw; off = vanilla slot textures, still tinted by `RestyleSlotTints`).
- File order: `Keys` (replacements and feature toggles; the main-menu tail runs `... ShowHomeLayerBehindScreens`,
  `ReplaceMainMenuConfirm`, `ReplaceMainMenuMessage`, `ReplaceMainMenuModDownloads`, `ReplaceMainMenuLoginUpdate`,
  `ReplaceMainMenuServerDashboard`, `RestyleMainMenuDevLog`, `SkinEvenBetterHandbook`, `RestyleBetterModsIconButtons`, then the eleven `RestyleBetterMods*` window keys from
  `RestyleBetterModsLicense` to `RestyleBetterModsConfigDialog`), then `RestyleKeys` (`RestyleScrollbars` ...
  `HideVanillaFocusOverlay`, `RestyleBlockInfoHud`, `RestyleTutorialHud`, `RestyleBossBarLabel`, `RestyleDevToolDialogs`,
  `RestyleTextButtons`, `RestyleSliders`, `RestyleDropDowns`, `RestyleToggleButtons`, `RestyleTextInputs`, `RestyleSlotGrids`), `HudKeys`
  (`ReplaceIngameError`, `ReplaceIngameDiscovery`, `MoveBlockInfoHud`, `MoveToolModeIcon`, `MoveHeldItemName`),
  `ModApiKeys`, `ModWorkaroundKeys`, `CinematicKeys` (`CinematicHudFade`, `CinematicChatFade`, `CinematicTitleCards`,
  `CinematicWelcomeText`, `CinematicFadeTransitions`, `CinematicLetterbox`, `CinematicHudIdleSeconds`, `CinematicHudHealthCritical`, `CinematicHudSatietyCritical`), `VanillaFixKeys`
  (`CoalesceCraftingGridMatching`, `CapMainMenuGcCatchUp`), `ChatKeys` (`ChatCopy`, `ChatCopyHistoryMax`), `HotbarIncompatibleMods`, then `MainMenuBackgroundKeys` (`AnimatedMainMenuBackground`,
  `MainMenuBackgroundMotion`, `MainMenuBackgroundParticles`), the string `MainMenuBackgroundFile`, then `FontKeys`
  (`UiFontWeight`: `"Thin"` / `"Light"` / `"Regular"` / `"Medium"` / `"Bold"` / `"ExtraBold"` / `"Black"`, `UiFontItalic`, `LanguageFonts`, `ArabicText`), then
  `CompatKeys` (`CompatModes`, `CompatIgnoreOwners`, `IncompatibleMods`) (`UixVanillaUiConfigJson`).
- When keys apply: like every key, the file is read when a host starts: the in-game host at client session start (a change applies
  on the next world join) and the main-menu host when it activates (once per game run: a change applies after a game restart).
  There is no live re-read; `HideVanillaFocusOverlay` follows the same rule. Exception: `UiFontWeight` / `UiFontItalic` are written
  by the settings window (`VanillaUiConfig.SaveFontChoice`) and applied live, in game and on the main menu (`UiFontLive`,
  `ThemeHost.SetFontChoice`; the choice is process-wide, so the menu and the next world share it).
- **Feature toggles**: `SkinEvenBetterHandbook` (with the mod EvenBetterHandbook, mod id `evenbetterhandbook`: BetterUIX's handbook
  window registered as its presenter through its reflection API, contract v1 or v2; EvenBetterHandbook keeps the hotkeys and links; no
  Harmony, no hotkey or command of our own; off or without that mod = EvenBetterHandbook's own window / nothing),
  `RouteEscapeToPopups`, `ShowNutritionBar`, `MergeEnvironmentPanel`, `CustomizePlaystyleAsDialog` (needs `ReplaceMainMenuWorldEdit`),
  `ShowMovieCredits` (main-menu movie credits from `assets/betteruix/config/mainmenu-credits.json`, falling back to the game's
  credits in the same look; off = the plain list of the game's names; needs `ReplaceMainMenu`),
  `QuickReturnHome` (going home switches back like vanilla's logo click instead of rebuilding the menu, §9.4; also patches its
  invalidation hooks; off = every way home runs `StartMainMenu`; needs `ReplaceMainMenu`), `ShowHomeLayerBehindScreens` (the logo and credits behind the other menu
  screens under `mainmenu.home.scrim`, §9.4; off = vanilla's background only; needs `ReplaceMainMenu`);
  modder API group (`ModApiKeys`): `AllowModToasts` (off = toasts from other mods via the API / event bus are
  suppressed); other-mod workaround group (`ModWorkaroundKeys`, each patched only while that mod is loaded, `ModCompat` rules):
  `FixGourmandSummaryAlignment` (Gourmand 1.9.7's character tab summary value column, misaligned at GUI scale != 1, is realigned by
  `GourmandSummaryAlignmentPatch`; off = Gourmand's own layout), `BridgeHydrateOrDiedrateStats` (compat bridge, not a
  workaround: the stats drawer calls HydrateOrDiedrate 2.5.11's row builder itself and lays its thirst rows out on the drawer's
  columns, so its transpiler on `ComposeStatsGui` is honoured instead of a yield reason, `HydrateOrDiedrateStatsBridge`; off = the
  drawer yields to that transpiler as before), `SettingsModTabsPage` (compat bridge, generic: acts while any other mod patches
  `GuiCompositeSettings`' header or page builders, e.g. BetterMods 1.2.10's per-mod config tabs; the settings window, in game and on
  the main menu, gets a "Mod settings" page (`ModSettingsLink`, pure rules `UixForeignSettingsTabs`) listing those mods with a button
  that shows vanilla's settings window once, and a void prefix on `OpenSettingsMenu` is honoured instead of a yield reason; off = no
  page, and such a prefix makes the in-game window yield as before), `SettingsNativeModTabs` (compat bridge: acts while BetterMods
  publishes `BetterMods.Api.SettingsTabsApi` v1, found by reflection only, `BetterModsSettingsApi`; its per-mod config tabs become native
  pages of the settings window (in game and on the main menu) under a non-clickable "Mods" heading after Interface / Developer / Komet,
  with BetterUIX rows, a File select, a "(?)" hint for guessed tabs, reset buttons and a Save / Revert bar (`ModSettingsBridge`, pure
  `UixModSettingsTabs`); BetterMods then leaves the "Mod settings" page, which stays for other mods and as the fallback when the API is
  missing, has another version or fails (one Warning); off = BetterMods on the hand-off page as before), `HostForeignCharacterTab`
  (compat bridge, generic: acts while any other Harmony owner patches `GuiDialogCharacter.ComposeCharacterTab`, e.g. overhaulliblegacycompat
  1.2.18; the BetterUIX character window stays and its Character tab is the dialog's real, patched method hosted in the tab area like
  other mods' tabs (`CharacterTabHosting`, pure `UixHostedTabLayout`), its patches are honoured hooks instead of a yield reason, one
  Notification per session names the hosted owners; a hosting failure gives the window back to vanilla for the session; off = such a patch
  makes the whole window yield as before; patches on `ComposeGuis` itself and `playerinventorylib` still yield), `ReplaceMixingBowlDialog`
  (native conversion of another mod's window, not a workaround: registered only while A Culinary Artillery `aculinaryartillery` is loaded;
  its mixing bowl dialog becomes a BetterUIX window like the quern, `MixingBowlDialogPatch` + `UixMixingBowlDialog`, pure
  `UixMixingBowlLayout` / `UixMixingBowlCompat` (built against ACA 2.0.0-dev.33): recipe preview well with a lock badge
  (`UixRecipePreview`), themed progress arrow, cooking pot hint on the empty pot slot (`UixSlotHint`); ACA's element keys `outputText`,
  `symbolDrawer`, `inputSlot`, `outputslot`, `ingredSlots` are kept with castable types; a missing ACA member keeps ACA's dialog, one
  Warning with ACA's version; yield feature of the same name; off = ACA's own dialog), `ReplaceCombatOverhaulCharacterTab` (native
  version of another mod's Character tab, not a workaround: acts only while Overhaul lib legacy compat `overhaulliblegacycompat` is loaded
  (pulled in by the Combat Overhaul fork / armoryfork) and its `CharacterTabPatch` prefix is the only foreign patch on
  `ComposeCharacterTab`; `CombatOverhaulCharacterTab`, pure `UixCombatOverhaulTabLayout` / `UixCombatOverhaulCompat` (built against
  1.2.18): its vanilla armour / misc / gear / belt / backpack slots, bound to the character inventory with the dialog's `SendInvPacket`
  and its element keys (`armorSlots*`, `miscSlot1-3`, `leftSlots`, `rightSlots`, `gearSlots1-6`, `additionalSlots10-13` / `20-23`), on
  one uniform grid in a `panel` (10 from the panel edge on every side, 10 between columns and around the model well, 10 before the
  belt / backpack row; their hover labels as tooltips); the window content is the panel (442 x 381 with every group, window 462 wide)
  and the environment card follows it; its prefix is an honoured hook; another foreign patch there or a missing member (one
  Warning with its version) hosts its own tab instead (`HostForeignCharacterTab`); off = its own tab, hosted), `ReplaceCombatOverhaulArmorTab`
  (native version of the same mod's Armor tab, not a workaround: acts only while `overhaulliblegacycompat` is loaded and adds its
  "Armor" tab (Combat Overhaul or its fork present), the current tab's handler is its `GuiDialogPatches.composeArmorTab` (matched by
  method) and no foreign mod patches that handler; `CombatOverhaulArmorTab`, pure `UixCombatOverhaulArmorTabLayout` /
  `UixCombatOverhaulArmorCompat` (built against 1.2.18): a `panel` exactly as wide as the window content in the tab viewport (vertical
  scrolling only, never a sideways scrollbar), the attack tier `UixSlider` (0..12, their `_currentAttackTier`) and mode `UixButton`
  (`button.secondary`, their `_calculationType`, both read and written so the choice is shared with their tab), legends and zone labels
  as `UixStaticText` (`label.muted` / `label`, aligned like theirs; their lang keys and hover texts), the Outer / Middle / Skin slots per
  zone (their `IndexFromArmorType`, client-network packets) and the piercing / slashing / blunt stats from their
  `GetDamageReductionFactor`, formatted like their `SetStatsValues`, refreshed on the slider, the button and their inventory's
  `OnSlotModified`; a foreign patch on the handler (one Notification) or a missing member (one Warning with its version) hosts its own
  tab; a failure turns it off for the session and hosts its tab in the same compose; off = its own tab, hosted),
  `RestyleHydrateOrDiedrateDeficitBar` (restyle of another mod's HUD element, not a workaround, TODO-0471: registered only while
  HydrateOrDiedrate `hydrateordiedrate` is loaded and `RestyleStatbars` is on; checked against 2.5.12; `HydrateOrDiedrateDeficitStrip`, pure
  `UixSatietySplitLayout` / `UixDeficitFlash` / `UixHydrateOrDiedrateDeficit`: the HUD satiety bar stays one bar (one track, no divider) whose
  fill area is split: satiety in the bottom two thirds, the mod's nutrition-deficit strip in the top third, the satiety ticks through both,
  always reserved while the mod's element renders (empty track without a deficit), value
  min(deficit, saturation) / max saturation as the mod computes it, class `hud.statbar.hydrateordiedrate.nutritiondeficitstatbar`, one ring
  pulse per rise of the mod's `CustomShouldFlash`, the mod's hover value over the strip; the mod's own baked fill and ticks are skipped
  (Priority.Last prefix on its element's render, bypassed hooks logged once per owner) while the strip is drawn; fades and slides with the
  vitals; off = full-height satiety bar and the mod's own bar), `FixOverhaulLibUnpatchAll`
  (workaround, `ModCompat` rules: only while `overhaulliblegacycompat` is loaded; found in 1.2.18, whose `CombatOverhaulSystem.Dispose`
  runs `new Harmony("OverhaulLib:Transpilers").UnpatchAll(null)` on world exit and so removes every mod's Harmony patches, BetterUIX's
  process-lifetime main menu / loading screen patches included; `OverhaulLibUnpatchAllScope`, a process-lifetime prefix on HarmonyLib's
  `Harmony.UnpatchAll(string)` installed at `StartClientSide`, pure `UixUnpatchAllScope`: that one call is scoped to its own id, every
  other `UnpatchAll` runs unchanged; workaround id `olc-unpatchall-null`; off = the call runs as written and the main menu's world exit
  re-check heals afterwards). Groups `HudKeys` / `ModApiKeys` / `ModWorkaroundKeys` report
  missing keys (`MissingRestyleKeys`, `MissingHudKeys`, `MissingModApiKeys`, `MissingModWorkaroundKeys`) and the host rewrites
  the file.
- **Vanilla fixes** (`VanillaFixKeys`, written after `CinematicKeys`; a missing one sets `MissingVanillaFixKeys` and the host rewrites
  the file; not UI looks, no style class): `CoalesceCraftingGridMatching` (switch, default true: VS 1.22.7 client-side backport of VS
  1.23's crafting grid multi-update batching. A left-drag even split across the crafting grid runs vanilla's private
  `GuiElementItemSlotGridBase.RedistributeStacks`, whose item moves each trigger a full `InventoryCraftingGrid.FindMatchingRecipe` scan
  per changed slot (about 72 for a 9-slot sweep); with the switch on the changes of one split step are deferred and the grid matches
  once afterwards (`CraftingGridBatchPatch`, pure state `UixCraftingMatchBatch`; client thread only, never the output slot, never the
  singleplayer server). Not applied when the game has `InventoryBase.BeginMultiUpdate` (VS 1.23+, reported as no-op); yields to
  `itemsyncfixes` (default `IncompatibleMods` entry; a file from before the key gets that entry added) and to foreign prefixes /
  transpilers on the two patched methods; other mods' hooks on the deferred callees are logged once per owner
  (`UixBypassedHooks.CoalescedMessage`); off = vanilla's per-change matching), `CapMainMenuGcCatchUp` (switch, default true; needs
  the main-menu gate, applied through `MainMenuHost`'s feature table: vanilla's home screen `GuiScreenMainRight.ensureLOHCompacted`
  adds the uncapped frame time to a timer that starts at -5 s and forces a full compacting GC each time it passes 1 s, heap over
  300 MB and RAM optimisation on, at most 7 times; the first menu frame after leaving a world carries the whole exit freeze and every
  collection's long frame triggers the next, so they chain on consecutive frames. A transpiler on `GuiScreenMainRight.Render`
  (`MainMenuGcCatchUpFeature`, pure `UixMainMenuGcCatchUp`) caps the `dt` that one call gets at
  `UixMainMenuGcCatchUp.MaxFrameSeconds` = 0.25 s; the threshold, the attempt limit and the 1 s period stay vanilla's; the first
  capped frame logs one Notification; off = vanilla's timing).
- **Cinematic mode** (`CinematicKeys`, written after `ModWorkaroundKeys`; a missing one sets `MissingCinematicKeys` and the host
  rewrites the file): `CinematicHudFade` (switch, default true: the contextual HUD fade, `CinematicHudFadePatch`, pure side
  `UixCinematicHudFade`; vitals (`HudStatbar`, plus every other HUD holding an extra status bar in the hotbar band,
  `HudExtraStatbars`, TODO-0469: its values wake the vitals like satiety, `UixExtraStatbars.ShouldWake`, and its own flash does too) and hotbar (`HudHotbar`) fade per group after the idle delay and come back on a vitals
  change (vitals only; satiety wakes them when it crosses one of the bar's segment lines, every 100 raw units =
  `UixCinematicHudSettings.SatietyLineInterval`, or jumps more than 10 %), a hotbar slot switch or contents change (hotbar and vitals together, one-way: a hotbar wake always brings the
  vitals back and restarts both idle timers, a vitals wake never brings the hotbar back; `UixCinematicHudFade.WakeHotbar`), an open
  dialog (a real `Dialog`-type GUI, never the chat), a free cursor (only once the mouse was grabbed this session) or the held peek key
  `betteruix-cinematic-peek` (default Z); a critical vital holds the vitals. World entry: both start hidden (alpha 0, fully slid,
  `UixCinematicHudFade.StartHidden`; the first sample wakes nothing) and stay hidden through the world-entry intro
  (`UixCinematicDirector.IsIntroActive` -> `UixCinematicHudFade.Intro`: from the first world frame until the entry fade is clear and the
  welcome card has finished, or none is expected; a welcome waited for at most 3 s): no trigger or wake during it counts, only critical
  vitals and a real open dialog (`IntroHolds`) show them; after it the normal triggers bring them back. The hotbar slides down as it fades (`UixHudFadeRules.SlideOffset`, up to
  `UixCinematicHudSettings.HotbarSlideDistance(spacing step 2)` = 65 - 8 = 57 unscaled units x GUI scale at base 4, rounded to whole
  pixels, a model-view translate, no recompose: the lowest slid element, the gear's cut line 65 above the bottom (vanilla shade line),
  ends one sm step above the screen bottom, the vitals bars 18 above it; the faded hotbar ends just above the edge) and the vitals bars
  follow it into its place; the temporal gear slides with it but never fades (needs the `ReplaceHotbar` transpiler, otherwise nothing
  slides); crosshair, minimap and the tool-mode icon are never faded or moved), `CinematicChatFade` (switch, default true: the chat
  fades out into vanilla's 15 s AutoChat close instead of a hard cut and fades in when it opens or a message arrives; focused = fully
  shown; world entry: hidden (`UixChatFade.Suppress`), lines arriving during the world-entry intro (welcome, first-storm countdown, any
  other) go into the history but do not show the chat; after the intro the next new line or a fresh open shows it (AutoChat off: the
  intro's end); the player opening the chat shows it fully at once, intro or not; `CinematicChatFadePatch`, pure side `UixChatFade`), `CinematicTitleCards` (switch, default true, FEAT-0078: the join welcome
  and the temporal storm messages (approaching, imminent, waning, the first-storm countdown, and a "has begun" card from the storm state)
  as large fading title text in the upper third, queued one after another; the cards are shown in addition, every chat line
  (welcome and storm lines included) stays in the chat as the server sent it; `CinematicTitleCardPatch` + the title card layer of the overlay `UixCinematicOverlayHud`, pure side `UixTitleCardQueue` / `UixWelcomeText` /
  `UixStormMessages`), `CinematicWelcomeText` (switch, default true; only with title cards: vanilla's default welcome
  `survive-and-star-trek` shows as lang `betteruix:titlecard-welcome` "Survive and then Prosper, {0}" (player name in the title, no subtitle); a
  custom server welcome is always shown as sent), `CinematicFadeTransitions` (switch, default true, FEAT-0077: fade from black on world
  entry once the player's chunk is loaded, to black on death, from black on respawn; the death black is drawn below the death screen,
  which stays fully visible and clickable; no sleep fade, vanilla's eye overlay already darkens the screen), `CinematicLetterbox`
  (switch, default true, FEAT-0077: black bars of 10 % of the frame height each, not GUI-scaled, while sleeping in a bed, while the
  death screen is up (each bar stops 8 units short of the death card) and during the welcome card; never for storm cards; the welcome and
  sleep bars step aside while another real GUI dialog is open (`Dialog`-type and focusable; the chat HUD never counts, even while
  typing; the overlay draws above default-order dialogs); while they are
  wanted the cinematic HUD fade hides the HUD, `UixCinematicHudFade.ForceHidden`, its holds still win, and lifting them wakes the HUD
  (not inside the world-entry intro);
  both switches (and title cards alone, for the intro): `CinematicTransitionPatch` + the overlay `UixCinematicOverlayHud`, pure side `UixCinematicDirector` /
  `UixCinematicFade` / `UixLetterbox` / `UixLetterboxLayout`) and the HUD fade's numeric tunables, the first numbers in this file (out of
  range = clamped with a warning, not a number = default with a warning): `CinematicHudIdleSeconds` (4, 0.5 to 600),
  `CinematicHudHealthCritical` (0.30), `CinematicHudSatietyCritical` (0.20), fractions 0 to 1. Fade durations are not configurable
  (§12). Retired keys (`UixVanillaUiConfigJson.RetiredKeys`: `CinematicHudStabilityCritical`, dropped 2026-12-12 with the gear fade)
  are ignored without a warning and dropped by a rewrite (`HasRetiredKeys`).
- **Chat copy** (`ChatKeys`, written after `VanillaFixKeys`; a missing one sets `MissingChatKeys` and the host rewrites the file;
  only with the BetterUIX chat, `ReplaceChatDialog`): `ChatCopy` (switch, default true: right-click a message in the chat history for
  "Copy message" / "Copy all (this tab)", plain text to the clipboard (`UixVtml.ToPlainText`), a Success toast confirms; the menu is an
  invisible `UixContextMenuArea` (`Overlay`) using the existing menu / popover classes, no new style class; `ChatCopyFeature`, pure
  `UixChatCopy` / `UixChatLog`), `ChatCopyHistoryMax` (whole number, default 500, clamped 30 to 5000 with a warning, fractions rounded:
  lines per chat group of BetterUIX's own session-only chat log, filled from `capi.Event.ChatMessage` from mod load; never written to disk).
- **Main menu background** (`MainMenuBackgroundKeys` + `MainMenuBackgroundFile`, user decision 2026-12-09, §9.4; needs
  `ReplaceMainMenu`): `AnimatedMainMenuBackground` (true: an animated GIF / WebP replaces vanilla's still menu background; no
  file or a bad file = vanilla's background), `MainMenuBackgroundMotion` (false: the animation is still and cover-fit; true:
  vanilla's pan / zoom / parallax move it), `MainMenuBackgroundParticles` (false: vanilla's floating particles are hidden over
  the animation), `MainMenuBackgroundFile` (`""` = the bundled default
  `assets/betteruix/textures/gui/backgrounds/mainmenu-animated.webp`, then `.gif`; else a bare file name inside
  `ModConfig/betteruix-backgrounds/`, tried first: missing or undecodable = one warning naming it, then the bundled default,
  then vanilla's background; paths are rejected with a warning). A missing key
  of the group sets `MissingMainMenuBackgroundKeys` and the host rewrites the file. Motion and particles never change
  vanilla's own background.
- **Yield mode** (`CompatKeys`, written last, after `MainMenuBackgroundFile`; a missing one sets `MissingCompatKeys` and the
  host rewrites the file): BetterUIX applies its UI changes but, per feature, forfeits to vanilla + the other mod when another
  mod changes the same target. Feature ids: `UixCompatFeatures` (Controls; mostly the switch key, sub-features
  `ReplaceCreatureContents`, `ReplaceQuernDialog` / `ReplaceBarrelDialog` / `ReplaceFirepitDialog` (switch
  `ReplaceMachineDialogs`), `RestyleInteractionHelp` (switch `RestyleKeyHints`), and `GuiStyleBridge`). Converted dialogs
  (TODO-0345), one id per window under its switch (`UixCompatFeatures.ConfigKeyOf`):
  - `ReplaceCreativeToolDialogs`: `ReplaceCommandBlockDialog`, `ReplaceConditionalBlockDialog`, `ReplaceTickerBlockDialog`,
    `ReplaceLootRandomizerDialog`, `ReplaceStackRandomizerDialog`, `ReplaceTiledDungeonDialog`, `ReplaceMacroEditorDialog`,
    `ReplaceScrollToolModeDialog`, `ReplaceConfirmAcceptFileDialog`, `ReplaceSpawnerDialog`;
  - `ReplaceTextInputDialogs`: `ReplaceTextInputDialog`, `ReplaceSignPostDialog`;
  - `ReplaceBookDialogs`: `ReplaceReadonlyBookDialog`, `ReplaceEditableBookDialog`;
  - `ReplaceTraderDialogs`: `ReplaceTraderDialog`, `ReplaceAuctionPurchaseDialog`, `ReplaceCreateAuctionDialog`;
  - `ReplaceSystemDialogs`: `ReplaceFirstLaunchDialog`, `ReplaceStoryGenFailedDialog`, `ReplaceConfirmRemappingDialog`,
    `ReplaceLogViewerDialog`, `ReplaceDisconnectedHud`;
  - `ReplaceSelectorDialogs`: `ReplaceToolModeDialog`, `ReplaceRecipeSelectorDialog`;
  - `ReplaceWaypointDialogs`: `ReplaceAddWaypointDialog`, `ReplaceEditWaypointDialog`;
  - own switch (id = key): `ReplaceChatDialog`, `ReplaceCreativeInventory`, `ReplaceJournalDialog`, `ReplaceConfirmDialog`,
    `ReplaceJsonDialogs`, `ReplaceCharacterCreation`, `ReplaceCharacterStatsPanel`, `MergeEnvironmentPanel`.

  Adding a feature: one switch covering several independent windows gets a per-window sub-feature id (so one patched
  window yields alone) mapped in `ConfigKeyOf`; a patched method that reads element keys our composer renames or drops is
  a `UixTargetRole.Compose` target (a foreign postfix there would read our composer = yield); foreign postfixes on
  `Render` / `Other` targets coexist.
  `CompatModes` (object, feature id -> `"Auto"` | `"Force"` | `"Off"`; default `{}` = Auto everywhere; a mode for a switch
  key covers its sub-features; a switch set to false is always Off; switch keys themselves take only true / false - any other value
  there is an error (`UixVanillaUiConfigResult.Errors`, logged at Error; the key keeps its default) built by
  `UixCompatHints.SwitchValueError`, which quotes the value and for a mode word shows the nested `CompatModes` form), `CompatIgnoreOwners` (list of Harmony ids whose patches
  never cause a yield; default `[]`), `IncompatibleMods` (object, feature id -> mod ids that make the feature yield while
  enabled, Auto only; default `UixCompatFeatures.DefaultIncompatibleMods`: `fancyhud` for `RestyleBlockInfoHud` /
  `RestyleInteractionHelp`, `fancyhud` and `hudui` for `MoveBlockInfoHud` / `MoveToolModeIcon` / `MoveHeldItemName`, `betterhandbook` for `ReplaceHandbookDialog`, `betterdialogue` for `ReplaceNpcDialogue`,
  `playerinventorylib` for `ReplaceInventoryDialog` / `ReplaceCharacterDialog`, `esconfiggui` for `RestyleSlotTints` /
  `RestyleItemTooltips` / `RestyleDialogBackgrounds`, `itemsyncfixes` for `CoalesceCraftingGridMatching`; the hotbar keeps `HotbarIncompatibleMods`, an `IncompatibleMods`
  entry for `ReplaceHotbar` is added to it). Rules (`UixCompatClassifier`): a foreign prefix or transpiler on a feature's
  target = yield; a foreign postfix on a compose method BetterUIX replaces = yield; postfixes on render / other targets and
  finalizers coexist; a hook a compat bridge reproduces is honoured (`UixHonouredHook`, owner + kind + target, read from
  `Harmony.GetPatchInfo` at each evaluation; `VanillaUiHost.AddCompatHonouredSource`) and is no yield reason, every other
  patch of that owner still is. Host side: `VanillaCompat` (`VanillaUiHost.ShouldYield` / `ShouldYieldOnOpen`); dialog features are
  re-evaluated per open, render-path features once (re-evaluated at world join, `LevelFinalize`). Skip-original prefixes
  run `Priority.Last` and honour `__runOriginal`; transpilers stay in place and gate at runtime. The GuiStyle bridge writes
  field by field (`UixGuiStyleWriter`): a field another mod changed since startup / our last write is left to it.
  Session end (TODO-0348): BetterUIX disposes first (`ExecuteOrder` 0.01) and `ThemeHost` restores vanilla then; a mod
  disposed later that restores a GuiStyle snapshot taken after our write (ConfiGUI, `esconfiggui`) can put our theme back
  for the menu screens. `GuiStyleSessionEndReset` (process-lifetime postfix on `ClientMain.Dispose`, after every mod
  system's dispose, before any menu screen composes) therefore resets only the fields still holding a value BetterUIX wrote
  (`UixGuiStyleWriter.RestoreOursToVanilla`), in every compat mode (Auto, Force, Off); another mod's values stay; skipped
  while a GuiStyle-writing `ThemeHost` (`WritesGuiStyle`) is current.
  Report: one `Compat report` log line per feature at world join and the `.uixcompat` chat command.

### 13.4 Tools

| Tool | Location | Use |
|---|---|---|
| Build / tests / deploy | `build.ps1`, `test.ps1`, `deploy.ps1` (`-Detailed`, `-Target`) | Only way; deploy only when asked (single dll, DES-0013) |
| Playground server | `playground/serve.ps1` (port 5174) | Local playground |
| Style exporter | `playground/js/style-export.js` | CSS -> `UixVisualJson`; unsupported/approximated report |
| Round-trip runner | `playground/dev/style-roundtrip.mjs` (+ `.html/.js`) | Headless Edge; golden fixtures + pixel diffs per preset |
| Recreation runner | `playground/dev/recreate.mjs` (+ `.html/.js/.css`) | Independent designer CSS stress test; fixtures in `.../StyleExport/recreations` |
| Edge launcher | `playground/dev/edge-launch.mjs` | Shared CDP launcher (Node 20+ with `--experimental-websocket`, Node 22+ none) |
| Credits drift check | `playground/dev/credits-check.mjs` (+ `vanilla-credits-1.22.7.tsv`, the game's credits screen) | `node playground/dev/credits-check.mjs`: every vanilla name is in `BetterUIX/assets/betteruix/config/mainmenu-credits.json` (or its `omitted` list, with a reason), none invented; re-export the TSV when the game's credits change. A new heading, role or translator language also needs its `credits-heading-` / `credits-role-` / `credits-language-<slug>` key (`UixCreditsTexts.Slug` of the English text) in every lang file; without one it stays English |
| Golden fixtures | `BetterUIX.Tests/Fixtures/StyleExport/` (`dark`, `ember-ash`, `rustbound`, `grave-moss`, `recreations/`, `manifest.json`) | `StyleExportGoldenTests`, `StyleExportRecreationTests`; no `ash-blood` set (TODO-0225) |
| Sync tests | `BetterUIX.Tests/Theme/`: `PlaygroundSyncTests`, `InterfacesPlaygroundJsSyncTests`, `InventoryPlaygroundJsSyncTests`, `OrnatePlaygroundJsSyncTests`, `StyleExportPlaygroundJsSyncTests`, `MainMenuPlaygroundJsSyncTests`, `ControlsPlaygroundJsSyncTests` (`controls-consts.js`), `IconsPlaygroundJsSyncTests`, `PixelPlaygroundJsSyncTests`, `StatesPlaygroundJsSyncTests` | Parse only flat `export const NAME = {...};` blocks. Unsynced-block guards (`MainMenuPlaygroundJsSyncTests.AssertNoUnsyncedBlocks` / `ExportedBlockNames`) cover every exported UPPER_CASE binding (objects, arrays, scalars, expressions); each must be synced or listed as playground-only with a reason. The guard runs for the menu / pause const files, `interfaces.js`, `inventory.js`, `ornate.js`, `style-export.js`; `controls-consts.js` is covered by `ControlsPlaygroundJsSyncTests`. Still without the guard (deviation: add it): `theme.js`, `presets.js`, `color.js`, `easing.js`, `icons.js` |
| Tracking | scribe skill | Only way to touch `.claude/scribe/` |

### 13.5 Playground files

| File | Role |
|---|---|
| `playground/index.html`, `js/main.js` | Shell; `VIEWS` / `PLAYGROUND_VIEWS` register views |
| `js/views/*.js` | One view = default export `{ id, title, icon, themeDependent, render }`; helpers `views/_html.js` |
| `js/widgets/*.js` | Shared interactive widgets (data, forms, nav, overlay, select, scroll); `widgets/scroll.js` ports `UixScrollLogic` / `UixScrollAxes` (`scroll*` functions) and mirrors `UixScrollView.Gutter` / `EdgeInset`, `UixScrollLogic.MinThumb` / `WheelStep` / `PageFraction` as scalar `SCROLL_*` exports (not sync-tested yet: deviation, add a guard) |
| `js/views/mockups.js` + `views/mockups/` | Window mock-ups per batch (`kit.js` helpers); not sync-tested |
| `js/views/mainmenu-{worlds,worldedit,settings,mods,bettermods,loading,confirm}.js`, `views/ingame-pause.js` | Menu / pause sections, mounted from `views/interfaces.js` |
| `js/mainmenu-*-consts.js`, `js/ingame-pause-consts.js` | Synced const mirrors (`MainMenuPlaygroundJsSyncTests`); `mainmenu-mods-consts.js` `MODS_MANAGER` / `MODS_ROW` / `STATUS_BAR` mirror `UixModManagerLayout` / `UixModRowLayout` / `UixStatusBarStyles` (approved mockup `mm-c`); `WORLDS_BADGE` <- `UixWorldsBadgeLayout` (the compact badge of worlds rows and world edit rows / facts / cards); every menu bar style comes from `interfaces.js` `mainMenuBarStyle` (`MAIN_MENU_SCREEN.barFontSize`, `line(1, s)`); `mainmenu-loading-consts.js` `LOADING_DEVLOG` <- `UixDevLogLayout` (developer log screen); `mainmenu-message-consts.js` `MAIN_MENU_MESSAGE` <- `UixMainMenuMessageLayout` (message screen card); `mainmenu-moddownloads-consts.js` `MOD_DOWNLOADS` <- `UixModDownloadsLayout` (no view; main-menu screen, D16) |
| `js/mainmenu-confirm-consts.js` | `MAIN_MENU_CONFIRM`, `MAIN_MENU_CONFIRM_DESTRUCTIVE`, `MODAL_LAYOUT`, `OPEN_URL_SUBCODE` <- `UixMainMenuConfirm` / `UixModalLayout`; demo `views/mainmenu-confirm.js` |
| `js/mainmenu-login-consts.js` | `LOGIN_SCREEN` <- `UixLoginScreenLayout` (login / update card: M width 480, label-above-field rows, ornate button gap 10, status below the buttons up to 100, art canvas 2322 x 1187, login card at art left 0.035 / art top 0.493 of the art rect, edge margin 16; no demo, D16) |
| `js/mainmenu-credits-consts.js`, `js/views/mainmenu-credits.js`, `css/mainmenu-credits.css` | FEAT-0057 movie credits (approved; C# `Vanilla/UixMainMenuCredits.cs`): `CREDITS_MOVIE` <- `UixCreditsMovieLayout` (column width 400 = `MAIN_MENU_SCREEN.creditsWidth`; narrow fallback 240 = `MAIN_MENU_SCREEN.creditsNarrowWidth` when the wide column would reach the button column, `mainMenuScreen` `creditsMode` / C# `UixMainMenuCreditsMode`, rows stacked role over names with `stackedRoleGap`; gaps, `fadeBandRows` 9, `fadeEdgeAlpha` 0.1), `CREDITS_MOVIE_SIZE` <- `UixCreditsMovieSize`, `CREDITS_MOVIE_WEIGHT` <- `UixCreditsMovieWeight`, `CREDITS_MOVIE_STYLE` <- `UixCreditsMovieStyle`, `CREDITS_OUTLINE` <- `UixCreditsOutline` (text outline of every credits class, drawn as `-webkit-text-stroke` with `paint-order: stroke fill`; the Style exporter reads a text stroke back into the border fields); reads the shipped data file `BetterUIX/assets/betteruix/config/mainmenu-credits.json` (C# `UixCreditsData`); mounted by the main-menu home mock in `views/interfaces.js` |
| `playground/fantasy-buttons.html` | Standalone source mock-up of the ornate button art (`UixOrnatePalette`, `button.ornate.*`); playground-only by design, uses web font Cinzel which is not shipped; `ornate-palettes.json` + `OrnatePlaygroundJsSyncTests` carry the synced values |
| `js/interfaces.js`, `inventory.js`, `ornate.js` | Synced const mirrors (windows + legacy restyle, slots, ornate); `interfaces.js` `GAP_ROLES` <- `UixGapRoles` (§7.3), `BLOCK_INFO_HUD` <- `UixBlockInfoHudStyles`, `TUTORIAL_HUD` / `TUTORIAL_HUD_STYLE` <- `UixTutorialHudLayout` / `UixTutorialHudStyles` (Interfaces > HUD), `BOSS_BAR_LABEL` / `BOSS_BAR_LABEL_CLASS` <- `UixBossBarLabelStyles`, `HUD_PLACEMENT` / `HUD_TOOL_MODE_CLASS` <- `UixHudPlacement` / `UixHudToolModeStyles` (read by the HUD layout mockup `views/mockups/hud-layout.js`), `DEV_TOOL_TABS` <- `UixDevToolTabsLayout` (Interfaces view: Restyled vanilla elements, 'AddVerticalTabs (dev tool dialogs)'), `MIXING_BOWL` / `RECIPE_PREVIEW` / `SLOT_HINT` / `MIXING_BOWL_CLASSES` <- `UixMixingBowlLayout` / `UixRecipePreviewLayout` / `UixSlotHint` + `UixSlotHintStyles` / the classes `recipe.preview`, `recipe.preview.error`, `slot.hint` (ports `mixingBowlLayout`, `recipePreviewGeometry`, `parseMixingBowlText`; Interfaces view: 'Mod machines'), `COMBAT_OVERHAUL_TAB` <- `UixCombatOverhaulTabLayout` (ports `coWindowLayout`, `coTabLayout`, `coContainerSize`; Interfaces view: 'Core windows', Combat Overhaul Character tab; reuses `panel`, `slot`, `tabs.*` and tooltip classes), `FLAT_LIST_GROUP` / `FLAT_LIST_GROUP_CLASS` <- `UixFlatListGroupLayout` / `UixFlatListGroupStyles` (Interfaces view: 'Survival handbook', EvenBetterHandbook overview: search options icon inside the field via `_html.js` `search({ action })`, build status in the title bar), ports `titleBarStatusSlot` / `titleBarStatusX` <- `UixTitleBarMovableLayout.StatusSlot` / `StatusX` (title bar status line, `windowHtml(..., { status })`); `HUD_SATIETY_SPLIT` <- `UixSatietySplitLayout`, `HOD_DEFICIT_CLASS` / `HOD_DEFICIT_OWN_COLOR` <- `UixHydrateOrDiedrateDeficitStyles` (`satietySplit`, `satietySplitMinPart`, `satietySplitIsOnStrip`, `statbarInner` / `statbarGeometryIn` <- `UixStatbarLayout.Inner` / `ComputeIn`, `deficitFlash`, `hodDeficitDefaultColor`; TODO-0471) |
| `js/mainmenu-bettermods-consts.js`, `js/views/mainmenu-bettermods.js`, `js/views/mainmenu-bettermods-windows.js` (+ `-text.js`) | BetterMods' windows (Interfaces view). `BM_WINDOW` / `BM_QUEUE` / `BM_TOAST` / `BM_SLIDER` <- `UixBetterModsWindowLayout` / `UixBetterModsQueueCardLayout` / `UixBetterModsToastLayout` / `UixTallSliderLayout`, `QUESTION_KINDS` <- `UixBetterModsQuestions.Kinds` / `Ids`, `BM_STYLE` <- `UixBetterModsStyles`; approved pictures and choices: `docs/concepts/bettermods-windows/` |
| `js/ingame-bettermods-consts.js`, `js/views/ingame-bettermods.js` (+ `-text.js`) | BetterMods' Mod Profiles, mod browser and config editor in a world (Interfaces view: 'BetterMods dialogs in a world'). `BM_INGAME` <- `UixBetterModsIngameLayout`, `BM_ACCENT` <- `UixProfileAccent` (ports `profileAccent`, `profileTextRight`, `emptyPlaces`); showcase: Interfaces > Restyled vanilla elements, "Rows of BetterMods' config editor" and "BetterMods' Mod Profiles (parts)"; approved pictures 20 to 42 (43: not approved yet) and choices: `docs/concepts/bettermods-windows/` |
| `js/controls-consts.js` | Synced mirrors of the core control metric classes (PG-03, `ControlsPlaygroundJsSyncTests`): `BUTTON_METRICS` <- `UixButtonStyles`, `MENU_METRICS` <- `UixMenuMetrics`, `NAVIGATION_METRICS` <- `UixNavigationStyles`, `FEEDBACK_METRICS` <- `UixFeedbackStyles`, `DATA_METRICS` <- `UixDataMetrics`, `FORM_METRICS` <- `UixFormMetrics` (switch values in `interfaces.js` `FORM_SWITCH`), `ALERT_LAYOUT`, `TOAST_METRICS`, `MODAL_LAYOUT`, `TOOLTIP_PRESENTER`, `TAB_OVERFLOW` <- `UixTabOverflow` (tab strip overflow arrows; the `tabOverflowStep` / `tabOverflowScrollIntoView` ports live in `js/widgets/nav.js`); controls.css still writes the values as tokens / px |
| `js/theme.js`, `presets.js`, `color.js`, `easing.js`, `icons.js`, `editor.js`, `section-nav.js` | Theme maths (float32 mirror), presets, colour, easing, icons (`ICON_SCALE` const block + `snapIconSize` / `iconStrokePx` / `iconViewBoxStroke`, port of `UixIconScale`), toolbar, section nav |
| `js/pixel.js` | Port of `UixPixel` (§8.2): `PIXEL` const block + `roundHalfUp`, `snap`, `line`, `strokeInset`, `position`, `center`, `centerUnscaled`, `safeScale`, `isAtRest`, `stack` |
| `css/base.css`, `controls.css`, `mockups.css`, `fonts.css`, `ingame-pause.css`, `mainmenu-*.css` | Styles |
| `playground/README.md` | Shipped C# wins on disagreement; playground is spec for unbuilt controls |

### 13.6 Code landmarks

- Composer helpers `AddUix*` (`Controls/UixComposerExtensions*.cs`; `AddUixChoiceGrid` lives in `Controls/UixChoiceGrid.cs`):
  Accordion, Alert, AnswerButton, Badge, Button, Card, Checkbox, Chip, ChoiceGrid, ColorPicker, ConfigList,
  ContextMenuArea, CountBadge, DropDown, HotkeyCaptureGuard, HotkeyInput, HudPanel, Icon/IconButton,
  IconToggleButtons/TextToggleButtons, IconPicker, ItemSlotGrid/ItemSlotGridExcl, Label, List, MenuButton/MenuList,
  MultiSelect, MultiSelectDropDown, NavList, NumberEditor/NumberInput, OrnateButton, Pagination, Panel, Progress,
  RadioGroup, RangeSlider, Scrollbar, SearchInput, Segmented, Select, Skeleton, SkillItemGrid, Slider, SliderControl,
  Spinner, Statbar, Stepper, Swatch, Switch, Table, Tabs, TextArea, TextButton, TextInput, TitleBar, ToggleButton,
  Tooltip, TooltipForLast.
- Rendering (`BetterUIX.Controls/Rendering/`): `SdfShapeRenderer` (`AmbientOpacity`: a group opacity multiplied into every draw,
  set and restored by whoever fades drawers it does not own, e.g. the cinematic HUD fade), `UixShapeStyle`, `Tween`, `AnimatedValue`, `UixEasing`,
  `UixGlStateGuard`, `UixPixelAlpha`, `UixDepthMatrix` (z into the model-view matrix, §11), `UixPixel` (pixel snapping, §8.2),
  `UixFrameTimeline` (animated image clock: browser short-delay rule, Skia loop count, elapsed -> frame); shaders `BetterUIX/assets/betteruix/shaders/uixshape.{vsh,fsh}`.
- Core: `UixSafeApi`, `UixEscapeRouting`, `UixOverlays`, `UixPopups` (+ `UixScissor.PixelCover`), `UixTextTexture` /
  `UixTextLayout`, `UixIconTexture`, `UixIconScale` (§10.3 sizes + R3 strokes), `UixStrings` (library lang keys, §6),
  `UixLang.Template` (unformatted lang template with fallback, §6), `UixVtml` (`Escape` / `EscapeLines`, chat VTML, §6),
  `UixFixedBounds` (layout rect -> `ElementBounds.Fixed`: `Of` whole units for tier C,
  `OfScreen` / `FromScreen` for screen-px menus, §8.1 R9, §9.4), `UixRebuildKey` (frame size + GUI scale rebuild key,
  §9.3; SC-01 / SC-02), `UixHitTarget` (`Snapped` / `Contains`: hit = snapped draw rect, §7.4).
- Vanilla helpers (Controls): `UixDialogShellLayout`, `UixGapRoles` (spacing roles, §7.2 / §7.3; playground `GAP_ROLES`),
  `UixBoundsPlacement`, `UixComposeFallback`, `UixVtmlColors`, `UixJsonDialogLayout` (`LabelTextRect`: dynamic label
  clipping slack, §6), yield mode `UixCompatClassifier` / `UixCompatFeatures` / `UixStaticValueOwnership`
  (`Vanilla/UixCompat.cs`, §13.3; other mods' handlers on a vanilla event count as foreign hooks: `UixEventSubscribers`,
  `UixPatchKind.EventHandler`, `VanillaUiHost.AddCompatHookSource`; hooks a compat bridge reproduces: `UixHonouredHook`,
  `UixCompatClassifier.IsHonoured`, `VanillaUiHost.AddCompatHonouredSource`), foreign stats rows on the drawer's columns
  `UixForeignStatRowLayout` / `UixForeignStatRow` and the HydrateOrDiedrate bridge's keys `UixHydrateOrDiedrateStats`
  (`Vanilla/UixForeignStatRows.cs`) and its user hints `UixCompatHints`
  (`Vanilla/UixCompatHints.cs`) with `UixGuiStyleWriter` (`Theme/UixGuiStyleBridge.cs`, per-field GuiStyle writes, §15;
  `RestoreOursToVanilla`: session-end reset of fields still holding our values, §13.3),
  `UixDialogSizeMemory`, `UixLegacyScrollbarLayout`, `UixNavItemLayout`, `UixScrollLogic`, `UixResizeGripLayout` (the grip
  dots), `UixPatchOwnership` (which Harmony patch entries an apply step added, §16), `UixTutorialHudLayout` /
  `UixTutorialHudStyles` (playground `TUTORIAL_HUD` / `TUTORIAL_HUD_STYLE`), `UixLegacyTextButtonStyle` (the tier B text-button
  look and z), `UixLegacyFormRestyle` (`BetterUIX.Controls/Vanilla`): state mappings and step-column geometry shared by the tier B
  form restyle; `UixListMenu.TryInstall` themes the list of a plain vanilla dropdown.
- Vanilla API faces of Uix controls (Controls): `UixHorizontalTabsBridge` (`Controls/UixHorizontalTabsBridge.cs`): a draw-less,
  input-less `GuiElementHorizontalTabs` under vanilla's key next to a `UixTabs` strip (the look stays the strip's `tabs.item` /
  `tabs.indicator`), so `GetHorizontalTabs(key)`, `SetValue`, `activeElement` and `tabs` work for mods; selection kept in step
  by the pure `UixTabSelectionSync`. Used by the character window (key `tabs`, `SetValue(i, true)` queued to vanilla's
  `OnTabClicked`). Mod tab parent area: `UixCharacterDialogLayout.ModTabArea` (`VanillaTabContentTop` 25, `VanillaTabBleed` 3;
  playground `CHARACTER_DIALOG`, `characterModTabArea`): content width − 6 by content height + 22 (434 x 370; content `ContentWidth` 440 x `ContentHeight` 348, the Character tab's
  vanilla-sized block centred in it; window 460 x 423), not vanilla's
  373 x 326; it keeps vanilla's convention (content from y 25, sized from `fixedWidth` / `fixedHeight`, small bleed past them).
  Fixed window size: every tab uses the Character tab's size (switching tabs never resizes the window). BetterUIX's own Character
  tab: 460 x 423 (+ environment card). A hosted Character tab (another mod's patched `ComposeCharacterTab`) sizes it to its measured
  area (`ComputeForCharacterTab`, area at least `MinCharacterTabAreaWidth` 385 x `MinCharacterTabAreaHeight` 328, at most the screen;
  e.g. a 414 x 356 frame at y 22, extent 416 x 378: area 413 x 375, content 419 x 353, window 439 x 428 + card) and the environment
  card follows its frame (`UixHostedTabLayout.Frame`: the largest inset covering 80 % of the extent; `WithColumn`, geometry `Column`),
  so the card's left and right edges line up with the frame. Hosted tabs scroll in a `UixScrollView` over
  `UixCharacterDialogLayout.Viewport` (content, 3 above it, `ScrollbarOverhang` 8 right of it so the thumb sits in the shell padding;
  range `ScrollContentHeight` from the measured extent; content wider than the content area scrolls horizontally too,
  `HorizontalScroll` with range `ScrollContentWidth` = extent right + `ScrollbarOverhang`, `VerticalBarSpace` 0 since the vertical
  thumb already sits in the overhang, horizontal thumb along the content's bottom edge, shift + wheel; scroll kept per tab and
  axis for the session); outside the viewport (both axes) and over its shown bars hosted content gets no pointer
  (`HostedInputGuard`, pure `UixHostedTabLayout.HidesPointer`, `UixScrollView.IsOverScrollbar`) and its static texture is clipped
  and scrolled on both axes (`ComposerStaticLayer`). Known limits stay: vanilla `PushScissor` does not stack (a hosted tab's own
  clip replaces ours while it draws) and elements with a high draw order draw outside the clip. Playground:
  `characterLayoutForCharacterTab`, `characterWithColumn`, `characterViewport`, `characterAreaInViewport`,
  `characterScrollContentHeight`, `characterScrollContentWidth` (Core windows: "a wide tab scrolls both ways").
  Overhaul lib legacy compat's Character tab (`ReplaceCombatOverhaulCharacterTab`): rebuilt natively by `CombatOverhaulCharacterTab`
  (`BetterUIX/Vanilla`; reflection into the mod's own assembly, honoured-hook source, per-session failure switch) at
  `UixCombatOverhaulTabLayout.Window` (pure: `EdgeGap` / `ColumnGap` / `RowGap` 10 = compact section / column roles, `WellWidth` 190,
  content = the panel via `UixCharacterDialogLayout.ComputeForContent`, `Column` = the panel); slot ids, keys, lang keys and the patch
  check in `UixCombatOverhaulCompat`. Playground `COMBAT_OVERHAUL_TAB`, `coWindowLayout`, `coTabLayout`.
  Vanity is not supported: overhaulliblegacycompat 1.2.18 never registers its VanityInventory (CombatOverhaulSystem.cs:184-199), so the
  feature does nothing in the source mod. Revisit if a later version registers it.
  Overhaul lib legacy compat's Armor tab (`ReplaceCombatOverhaulArmorTab`): rebuilt natively by `CombatOverhaulArmorTab`
  (`BetterUIX/Vanilla`; reflection into the mod's own assembly, foreign patch check on its handler, per-session failure switch with a
  hosted fallback, bypassed-hook report of its callees) inside the window's tab viewport (`UixCharacterDialogLayout.Viewport`, the
  scroll view under `ScrollKey`, `HorizontalScroll` off) at `UixCombatOverhaulArmorTabLayout.InViewport` (pure: `EdgeGap` /
  `ColumnGap` / `RowGap` 10 = compact section / column roles, `LegendGap` 4, `HeaderHeight` 28, `TextHeight` 20, `TierLabelGap` 8 =
  switch label role, `TierValueWidth` 24, `MinSliderWidth` 96, `MinLabelColumnWidth` 48, `MinStatWidth` 44; panel = the content width,
  stat columns share what is left after the measured label column and the 150 wide slots, the label column gives way first, content
  487 high); slot ids, lang keys, mode cycle and stat formatting in `UixCombatOverhaulArmorCompat`. No new style class (`panel`,
  `label`, `label.muted`, `button.secondary`, the slider and slot classes). `UixStaticText.Orientation` (Left / Center / Right) added
  for the aligned texts. Playground `COMBAT_OVERHAUL_ARMOR_TAB`, `COMBAT_OVERHAUL_ARMOR`, `coArmorTabLayout`, `coArmorInViewport`,
  `coArmorScrollContentHeight`, `coArmorSlotId` (Core windows: "Combat Overhaul: native Armor tab").
- Modal card: `UixWorldsModalLayout.Card(preferredWidth, contentHeight, area)` / `Footer(...)`: the one modal card layout
  of the Worlds window and the world edit screens (clamped by `UixModalLayout.Width` / `ClampHeight`, §7.5).
  `UixFocusRing.ShrinkFor`: an inset focus ring at a CSS outline-offset.
- Text fit (Controls): `UixTextFit` / `UixFittedText` (§6 one policy), `UixChipLayout.ShareWidths` (chip rows),
  `UixTextTips` / `UixTextTipHost` (`BetterUIX.Controls/Controls/UixTextTips.cs`): cut-text tooltips.
- States, motion, z (wave 5): `UixItemStates` (per-item hover / pressed of composite controls, §10.1), `UixFocusRing.Inset`
  (D23), `UixMotion.ContinuousEnabled` / `AdvanceContinuous` / `Gate` (§12), `UixZ` (§11 band constants, `Tag` / `Popup`),
  `IUixFocusRingOwner` + `FocusOverlayPatch` (vanilla focus overlay hidden for our rings, key `HideVanillaFocusOverlay`),
  `UixButtonStyles.NeutralDisabled` / `UixFormStyles.DisabledMutedOpacity` (§4.4).
- Harmony (`BetterUIX/Vanilla/`): `VanillaUiHost` (`HarmonyId = "betteruix.vanilla"`, `TryPatch` / `TryPatchMany`);
  `VanillaUiPatching` (early menu load; `TryPatch(..., owned)` / `Unpatch` / `RollBack`, §16); tier C kit `VanillaDialogPatchKit` (`IsExact`, `TrySetAside`);
  `GuiStyleSessionEndReset` (`BetterUIX/Vanilla/GuiStyleSessionEndReset.cs`, installed from `BetterUixModSystem.StartClientSide`:
  process-lifetime postfix on `ClientMain.Dispose`, never recorded in a host's owned patches, never removed; §13.3);
  `ThemeHost.WritesGuiStyle` (false for the main menu's host);
  `UixThemedDialogTitleBar` (optional `StatusText`: a muted status line between title and switch, `TitleBarStatusText`),
  `TitleBarTitleTooltip`, `DialogSizeStore`; `TutorialHudPatch` (`AddStep` / `StepFont` reusable for
  the handbook tutorial page); `DevToolTabsPatch` / `UixDevToolTabs` (`BetterUIX/Vanilla/DevToolTabsPatch.cs`, prefix on
  `AddVerticalTabs`; pure side `UixDevToolTabsLayout` in `BetterUIX.Controls/Vanilla/UixDevToolDialogs.cs`); HUD placement:
  `BlockInfoHudPatch.Placement` (transpiled `Compose` call + postfixes, bounds only), `ToolModeIconPatch` (transpiler gate on
  `HudHotbar.OnRenderGUI`), `HudPlacementProbe` (live gear / status bar / tool-mode reads), pure side `UixHudPlacement`
  (`BetterUIX.Controls/Vanilla/UixHudPlacement.cs`); cinematic HUD fade `CinematicHudFadePatch` (`BetterUIX/Vanilla/CinematicHudFadePatch.cs`:
  prefix + finalizer on `HudStatbar` / `HudHotbar.OnRenderGUI` (alpha; vitals model-view slide) and `HudHotbar.renderGear` (gear slide via
  a scoped `dialogBounds.absInnerHeight` change), `RenderAlpha`, `HotbarSlidePixels` / `HotbarComposerSlide` (the hotbar's translate in
  `HotbarPatch.RenderComposers`), peek hotkey), cinematic chat fade `CinematicChatFadePatch` (`BetterUIX/Vanilla/CinematicChatFadePatch.cs`:
  transpiler on the one `Color.W` store + prefix + finalizer on `HudDialogChat.OnRenderGUI`, postfix on `OnGuiOpened`, `ChatRenderAlpha`
  read by `LegacyScrollbarPatch`), pure side `UixCinematicHudFade` / `UixHudFadeTrack` / `UixHudFadeRules` / `UixCinematicHudSettings` /
  `UixChatFade` (`BetterUIX.Controls/Vanilla/UixCinematicHud.cs`); cinematic title cards `CinematicTitleCardPatch`
  (`BetterUIX/Vanilla/CinematicTitleCardPatch.cs`: observing prefix on `ClientEventManager.TriggerNewServerChatLine` only (the chat
  keeps every line unchanged; no replacing prefix), tick listener for the storm state)
  and the shared cinematic overlay `UixCinematicOverlayHud` (`BetterUIX/Vanilla/UixCinematicOverlayHud.cs`: one focus-less HUD dialog, draw
  order 0.11, drawing fade, letterbox and title cards in that order; `Shared` / `ResetShared`), pure side
  `UixTitleCardQueue` / `UixTitleCardTiming` / `UixTitleCardRules` / `UixTitleCardLayout` / `UixTitleCardStyles` / `UixTitleCardText` /
  `UixWelcomeText` / `UixWelcomeWatch` / `UixStormMessages` / `UixStormStateWatch` (`BetterUIX.Controls/Vanilla/UixTitleCards.cs`);
  cinematic transitions and letterbox `CinematicTransitionPatch` (`BetterUIX/Vanilla/CinematicTransitionPatch.cs`: observing prefix on
  `GuiDialog.OnRenderGUI` acting only for the exact `GuiDialogDead` (fade drawn below its composers, death card bounds as the letterbox's
  keep-clear rect), per-frame `Before` ticker sampling the own player (alive, bed, chunk loaded) and opening the overlay on the first
  world frame; also patched with title cards alone, for the world-entry intro `IsIntroActive` the HUD and chat fades read), pure side
  `UixCinematicDirector` / `UixCinematicFade` / `UixLetterbox` / `UixLetterboxLayout` /
  `UixCinematicTransitionTiming` / `UixCinematicStyles` (`BetterUIX.Controls/Vanilla/UixCinematicTransitions.cs`).
- Main menu (`BetterUIX/Vanilla/MainMenu/`): `MainMenuApiFixes` (white-vertex quad, mouse state), `MainMenuUixRuntime`,
  `MainMenuUi.Font` (theme fonts for mod-drawn menu text, §6),
  `MainMenuScreen`, `MainMenuLeftPatch`, `MainMenuHomeLayer` (`MainMenuHomeLayerFeature`), `MainMenuHomeReturn` (pure side
  `Vanilla/UixMainMenuHome.cs`), `MainMenuLogo` (home title image `assets/betteruix/textures/gui/mainmenu/title.png`, §9.4), `MainMenuCredits` (+ `MainMenuMovieCreditsRenderer` /
  `MainMenuCreditsRenderer`; pure side `Vanilla/UixMainMenuCredits.cs`: `UixCreditsData`, `UixCreditsTexts`, `UixCreditsMovieLayout`, `UixCreditsLineBreak`), `WorldsWindow/*`, `SettingsScreen/*`, `ModsScreen/*`,
  `LoadingScreens/*` (incl. `DevLogScreenFeature`; pure side `Vanilla/UixDevLogScreen.cs`: `UixDevLogLayout`), `ModDownloads/*`
  (`MainMenuModDownloadsFeature`, `ModDownloadsBuilder`, `ModDownloadsState`; pure side `Vanilla/UixModDownloads.cs`:
  `UixModDownloadsLayout`, `UixModDownloadStatus`), `ServerDashboard/*` (pure side `Vanilla/UixServerDashboard.cs`:
  `UixServerDashboardStyles`), `ConfirmScreen/*` (`MainMenuConfirmFeature`, `GuiScreenUixConfirm`; pure side
  `Vanilla/UixMainMenuConfirm.cs`), `LoginScreens/*` (`LoginScreensFeature`, `LoginScreenBuilder`, `LoginElements`:
  `MenuCardBackdrop`, `LoginBackgroundImage` (asset `assets/betteruix/textures/gui/mainmenu/login-background.png`, drawn at
  `UixMainMenuScreenLayout.LogoRect`),
  `LoginCardBounds`, `LoginStatusText`; pure side `Vanilla/UixLoginScreen.cs`: `UixLoginScreenLayout`), `MainMenuMessageFeature` (pure side `Vanilla/UixMainMenuMessage.cs`: `UixMainMenuMessageLayout`),
  `MainMenuScreenGuard` (shared crash containment, §9.4; pure filter `Vanilla/UixMainMenuScreenGuard.cs`),
  `MainMenuBackgroundFeature` + `MainMenuBackgroundPlayer` (animated menu background, SkiaSharp streaming decode, §9.4; pure side
  `Vanilla/UixMainMenuBackground.cs` and `Rendering/UixFrameTimeline.cs`); pause `PauseMenuPatch`.
- Showcase: `BetterUIX/Showcase/UixShowcaseDialog.cs`, views `BetterUIX/Showcase/Views/`.
- Modder API (`BetterUIX.Controls/Api/`, namespace `BetterUIX.Api`): `BetterUixApi`, `BetterUixEvents`,
  `UixApiValidation`, `UixApiRateLimiter`, `UixApiToastLedger`, `UixApiEventCodec`, `UixApiText`; started/stopped by
  `BetterUixModSystem`; guide `docs/MODDER-API.md`; showcase demo in the Feedback view, "Modder API" section.
- EvenBetterHandbook skin (`SkinEvenBetterHandbook`, `BetterUIX/Vanilla/EvenBetterHandbook/`): `EvenBetterHandbookApi` (reflection
  adapter over `EvenBetterHandbook.Api.HandbookApi`, contract v1 or v2, typed delegates bound once, optional bookmark members; v2 adds
  the optional `GetCategories` / `GetSearchScopes` / `SearchGroups`), `EbhHandbookSkin`
  (presenter registration per session, re-registered when EvenBetterHandbook's slot is empty, never displacing another mod's
  presenter), `EbhHandbookDialog` (composers `betteruix-ebh-overview` / `-detail`), `EbhHandbookListItem` (guarded row around an
  EvenBetterHandbook page), `UixFlatListGroupHeader` (`BetterUIX/Vanilla/`, group header row, `IUixFlatListPassiveRow`: `UixFlatList`
  neither counts, highlights nor clicks it). Pure: `UixEvenBetterHandbook` (ids, versions, presenter step, tab lookup, scope resolve,
  grouped list rows `ListRows`, scroll anchor by page code `AnchorScroll`, empty-list count text `EmptyCountText`, item category
  gate `ItemCategoryAppliesTo` (Everything, Blocks and Items, Bookmarks, Guides), the Guides dropdown lists the `mod:` entries only,
  `CategoriesFor` / `IsModCategory`), `UixSearchKeys` (`BetterUIX.Controls/Controls/`, search field keys: Down opens the trailing
  action's menu, its navigation keys routed while open), `UixHandbookBrowseHistory`
  (vanilla Back / Overview / search history), `UixHandbookLayout.WithDetailHeader` (detail header row), `UixHandbookLayout.SearchOptionsIcon`
  (the search options icon inside the search field), `UixTitleBarMovableLayout.StatusSlot` / `StatusX` (title bar status line),
  `UixFlatListGroupLayout`. Visuals: the converted
  handbook's builders and classes (`UixHandbookDialog.AddFrame` / `AddOverviewContent` / `AddDetailContent`, `UixFlatList`); the
  bookmark toggle reuses `button.outline` / `button.primary`; with API v2 the item category dropdown is the converted handbook's
  (`UixSelect`, `input` / `popover`; EvenBetterHandbook's item and `mod:<modid>` categories, codes passed through), the search options
  icon the search field's trailing action (`UixSearchInput.ActionIcon` `Sliders`, class `input.action`, menu `UixFieldActionMenu`: radio
  items `menu.item` in a `popover`; keyboard through the field, `UixFieldActionMenu.HandleFieldKey`), the build status (while the
  build runs; nothing once it settled) a muted title bar line on the overview and detail pages (`UixThemedDialogTitleBar.StatusText` /
  `TitleBarStatusText`, reuses `label.muted`; the count slot reads "n results", "Loading…" for an empty list while the build runs), and
  the group header rows the new class `flatlist.group`. Client settings `betteruixEbhCategoryCode`,
  `betteruixEbhItemCategory`, `betteruixEbhSearchScope`. Lang keys `ebh-bookmark`, `ebh-bookmarked`, `ebh-searchoptions`.

- Language fonts (§6): `UixLanguageFonts` (table and `Decide`), `UixFontFiles` (one language's files from a mod folder or zip to
  `Cache/betteruix/fonts/lang/<code>/`), `UixGlyphCheck` (Controls, pure); `BetterUIX/Fonts/LanguageFonts.cs` (process-wide
  registration), `ThemeHost.FontPlan` / `SyncLanguageFont`. Files: `BetterUIX/assets/betteruix/fonts-lang/<code>/` (OFL; `ja`, `ko`,
  `th`), built by `tools/fonts-lang`. Adding the Chinese ones: [ADDING-CHINESE-FONTS.md](ADDING-CHINESE-FONTS.md).
- Arabic text (§6): `UixArabicText` (letter forms, one line in visual order, `UixVisualLine` for carets), `UixBidi` (UAX #9 for a line),
  `UixTextLineOrder` (lines made of parts), `UixArabicDrawing` / `UixArabicRichText` (Cairo and vanilla's rich text; Controls);
  `UixUprightText` (italic text whose italic cut lacks the script; `UixFaceGlyphs`: what a face can draw);
  `BetterUIX/Vanilla/ArabicTextPatch.cs` (process-lifetime patches, also re-applied by the main menu's world-exit check).

### 13.7 Design items (scribe only)

DES-0001 architecture · 0002 text fields · 0003 numeric rounding · 0004 popup layering · 0005 icons from SVG · 0006
clipping/overlays/modal · 0007 data controls · 0008 theme presets · **0009 SDF chamfer + vignette** · 0010 Harmony
replacement · 0011 windows rework order · **0012 legacy UI migration rules** (tiers A GuiStyle bridge / B global
restyle / C per-window conversion) · 0013 single dll · 0014 unified modal host
(proposed) · **0015 modder API contract** · 0016 public repo, CI, release.
TODOs: 0020 decorative font, 0056 default danger contrast, 0057 ship presets, 0178 unregistered looks, 0219 playground
scale/resolution, **0220 pixel-snap helper**, 0183-0201 exporter gaps, 0221 evolve Ash & Blood, 0222 wear layer, 0223
border/danger contrast, 0224 temporal/instability tokens, 0225 ash-blood goldens, 0240 stats-drawer placement, 0250
BetterMods icon alpha. Features: FEAT-0064 state-driven tint.

## 14. Workflow: CSS first

### 14.1 Pipeline (MUST, in order)

1. **Mock** in `playground/` with theme CSS variables only (`--uix-space-*`, `--uix-text-*`, `--uix-radius-*`, no px
   literals for tokens). Every element that gets a class carries `data-uix-style="area.part[.state]"` (else the exporter
   falls back to `custom.{block}.{modifier}`). Geometry consts in flat `export const NAME = { ... };` blocks. Window
   mock-ups for conversions in `views/mockups/`.
2. **Review**: user approval at GUI scale 1 / 1.25 / 1.5 / 2 against Ash & Blood and `default`. Until approval, a new
   const block of the mock is named in its sync test's `playgroundOnly` list (or the file has no sync row yet); the
   real sync row replaces it after approval.
3. **Export**: run the Style exporter; read the unsupported/approximated report (`UixVisualJson`, `betteruix-style` v1).
   Anything dropped is either redesigned in CSS or a tool gap fixed per §14.3.
4. **Register** the class: const + default `UixStateStyles` builder in a `*Styles` class, registered via
   `RegisterBuiltIns` or the feature hook. Defaults derive from the theme. Reuse existing classes (§13.2).
5. **Config key**: `Replace*` for a replacement, `Restyle*` for a restyle, other verbs (`Show*`, `Merge*`, `Route*`,
   `Allow*`, `*As*`) only for feature toggles that are neither; default true; added to `UixVanillaUiConfigJson` key lists
   and parse/serialize. Every independently patched piece gets its own key (world edit has `ReplaceMainMenuWorldEdit`
   since 2026-12-08, audit CF-01).
6. **C#**: pure logic (`*Layout`, colours, parsing) in `BetterUIX.Controls` (public, Harmony-free); glue in
   `BetterUIX/Vanilla/` (`*Patch.cs` via `VanillaUiHost.TryPatch[Many]`, tiers per DES-0012). Visuals via
   `UixStyleRegistry`; z per §11; pixels per §8.
7. **Tests + sync**: report to `testcase`: `*Tests` per pure helper, sync row per mirrored const, goldens if the exporter
   changed. Private consts that a mock mirrors MUST become public and synced.
8. **Showcase demo** in `BetterUIX/Showcase/Views/` from the real element (and the playground view for new controls),
   as DES-0012 TESTING RULES and root `CLAUDE.md` require. **Exception (App. A D16, approved 2026-12-06; DES-0012
   updated to match):** main-menu screens cannot render in the in-game showcase, so they need no showcase demo;
   instead they MUST have a playground section, sync rows and an in-game menu check. The pause menu is in-game and
   needs a demo (done: Interfaces view, `InterfacesView.PauseMenu.cs`, composed by `UixPauseMenuBuilder.ComposeHome` /
   `ComposeConfirm` at a `PauseMenuOrigin`, like the handbook / trader origins).
9. **Hand-over** (§17) lists new style class names, new config keys, new tokens, §13 updates and in-game checks still
   open; scribe records them and any decisions.

### 14.2 Playground rules (MUST)

| Rule | Detail |
|---|---|
| Registered classes | Every demo element carries `data-uix-style` naming a class that is registered in C# (or registered in the same change). Generic shells (dialog, window, select, alert wrappers) without a class are deviations |
| State capture | Force states with the exporter markers `.is-hover`, `.is-active`, `.is-disabled`; views that swap state swap `dataset.uixStyle` too |
| Const blocks | Exported flat blocks are sync-tested; where the file's test has the unsynced-block guard (§13.4) it fails on unsynced blocks, and new const files MUST get that guard; playground-only blocks (`*_MOCK`, `*_TEXT`) MUST be named in the test's `playgroundOnly` list; `*_STYLE_CLASSES` arrays mirror the C# class lists |
| Colours | From theme variables or computed in JS from the theme (menu views: `pauseColors`, `loadingColors`, `BM_STYLE` -> `--mm-*`, `--wd-*`, `--bmp-*`); section CSS files hold no colour literals. Literal colours only for scene backdrops standing in for the game world |
| Tokens in CSS | `--uix-radius-full`, never `999px`; `color-mix(in srgb, X n%, white/black)` only as the documented stand-in for `Lighten`/`Darken` |
| Pixel parity | Absolute layout via `I.at()` in unscaled px, rounded; no sub-pixel `translate(-50%)` or `scale()` on text; GUI scale only via stage `zoom` (menu sections: `--mm-s`) |
| Structure | One view module per area, own stylesheet via `CSS_HREF`; long views opt into `sectionNav`; `VIEWS` order = `ShowcaseViews.All`; mock-up modules keep CSS in `.mk-*` strings |

### 14.3 Fix the tool, don't work around it (MUST)

When the exporter, a dev runner or a sync test can't express something: fix the tool (`style-export.js`,
`playground/dev/*`, the `UixVisualJson` reader) and add a golden fixture; don't hand-edit exported JSON, hard-code the
look "for now" or drop a state silently; if out of scope, record an `Exporter: ...` TODO via scribe and say so in the
hand-over. Golden fixtures live in `BetterUIX.Tests/Fixtures/StyleExport/` (`StyleExportGoldenTests`,
`StyleExportRecreationTests`).
Current exporter limits (TODO-0183..0201, search "Exporter:"): one 2-stop linear gradient; one radius; shadows map to the
nearest elevation (no inset / spread / x offset); uniform borders; dashed -> solid; vertical translate only; no filters,
masks, outlines, pseudo-elements, border-image, ancestor opacity; fixed state list; child paint (icons, dots) ignored.
Design within these or fix the tool.

## 15. Platform pitfalls (from DES-0012 lessons)

| Area | Rule |
|---|---|
| Main-menu render path | Not the in-game path: different quad mesh, shaders and API. Tinted texture draws need `MainMenuApiFixes`' white-vertex quad. Everything drawn on the menu MUST be checked on the menu (c19) |
| Main-menu API | Members of `MainMenuAPI` / `MainMenuInputAPI` etc. may throw or be null; every input/world/state read goes through `UixSafeApi`; audit reachable API members before running Uix code on the menu (c18). Members known to throw on the menu (`MouseButton`, `OpenedGuis`, ...) are read only through `UixSafeApi` (`IsMouseButtonDown`, `OpenedGuis`), never directly |
| Menu robustness | Each menu screen contains its own exceptions (render, mouse, key): log once, fall back to the vanilla screen (c18.3); shared rules in `MainMenuScreenGuard` (§9.4) |
| Same-code composer | `GuiComposers.Create` with vanilla's composer code disposes vanilla's composer. Every failure path therefore restores vanilla's composer unconditionally (re-`Compose()` it; `Compose()` after `Dispose` is valid in 1.22.7), never only when ours was installed |
| Vanilla handlers called by our elements | Wrap them with `MainMenuScreenGuard.VanillaHandler`: what they throw is marked as vanilla's own, so crash guards (finalizers, `Contain`) rethrow it instead of swallowing it as ours |
| BetterMods marks | BetterMods marks its elements after their first compose; a restyle that depends on the mark (`ModsScreenState.IsMarked`) decides at render time, never at compose time |
| Repainted screens with worker threads | Repainting a vanilla screen whose worker threads write into its elements (`GuiScreenDownloadMods`): keep every key and castable type vanilla reads; point captured element fields (`StatusEl`) at our elements only after our composer is installed; forward writes that land on a replaced composer's elements (threads that captured them before the swap) to the current element of the same key, once per frame |
| Menu "done" | Pure-logic tests cannot catch API availability or patch order. A main-menu feature is "not verified in game" until a launch through the BetterMods shortcut reached the screen without error; say so in the hand-over. Prefer a reflection test that fails when menu code references a main-menu API member known to be unimplemented (c18.4) |
| Menu theme / styles | The menu MUST load the theme and the style registry through the same path as in game; before shipping, compare one known style-class value on the menu and in game (c18.7) |
| Window-size layouts | Bounds computed from the window size remember (width, height, GUI scale, theme) and rebuild on change, or use alignment / percent bounds that vanilla's recompose recalculates; test maximize, restore, drag-resize and a GUI-scale change (c22, §9.4) |
| Colour wrong on screen | Trace the colour through the renderer at draw time before touching theme/style code (c19) |
| Harmony inlining | Never remove an element/key vanilla or another mod reads: hide it. Don't rely on a prefix of a small callee when a caller may be patched by others (c18) |
| Tier B restyle | Drawing only; skip without runtime or for overriding subclasses (`LegacyRestyle.DrawsLikeVanilla`); keep vanilla z; render-time SDF preferred; no per-frame allocations; failure latch per patch |
| Tier C conversion | Exact dialog type only; keep composer key and read element keys; set-aside fallback for constructor-composed dialogs (`VanillaDialogPatchKit.TrySetAside`, `UixComposeFallback.TryCompose`); recompose on `ThemeChanged` |
| Static elements under a Uix surface | `GuiComposer.Render` draws the static texture first, interactive elements after; a per-frame surface (`UixCard`, panels drawn each frame) covers every `AddStaticText` / `AddStaticCustomDraw` on it. Use `AddDynamicText` / `AddUixLabel`, sized for clipping (§6, `UixJsonDialogLayout.LabelTextRect`). Foreign content we cannot rewrite (mod tabs hosted in the character window): `ComposerStaticLayer` turns the composer's static pass off (`OnlyDynamic`) and draws its static texture at draw order −0.05, right after the card (−0.1) and before content (0) |
| Hosted foreign tabs | Foreign compose code called with our composer (character window mod tabs, a patched `ComposeCharacterTab`): the area keeps vanilla's convention (content from y 25, laid out from the area's fixed size, 3 units of bleed room); after the handler, unbalanced `BeginClip` / `BeginChildElements` are closed (`CharacterTabHosting.CloseOpenScopes`, back to the scrolled content); the window has ONE size for every tab, the Character tab's: only a hosted Character tab is measured (element bounds under the area, clip boxes instead of their scrolled content, minus the bleed; `UixHostedTabLayout`, `UixCharacterDialogLayout.ComputeForCharacterTab`, at most the screen) and rebuilt once when the first guess was wrong (growth in a row capped, `UixHostedTabLayout.MaxGrowths`); every hosted tab sits in a `UixScrollView` over the content (`Viewport`), taller content scrolls (wheel, thumb; inner vanilla scrollbars get the wheel over their parent first, `HandOffWheel`), elements left without a clip after a foreign `EndClip` get the viewport (`CharacterTabHosting.AdoptClip`), presses and hover moves outside the viewport or over its shown scrollbars are hidden from the hosted elements (`HostedInputGuard` pair around them; moves with a button held pass so drags work) and the baked static texture is scissored and scrolled with it. Content above the viewport (a mod button at y < 22 in the area) is clipped; wider content scrolls horizontally (`HorizontalScroll`, `ScrollContentWidth`, shift + wheel; TODO-0436) |
| Panels mods extend | A converted composer that mods extend through public API (e.g. `ComposeExtraGuis` handlers on `"playerstats"`) keeps vanilla's contract instead of yielding: the composer exists in every state (collapsed = built, disabled, off-screen), labels are `UixStaticText` with vanilla's lang text in vanilla-sized boxes, rows share one content parent left open on the composer's parent stack (late adds land in the scrolling clip), chrome sits at `fixedY` 0 or in the fixed offset (mods shift by `fixedY`), the clip end and tabs draw after order 0, the composer is `OnlyDynamic` and foreign static texts get an `UixAdoptedStaticText`; the scroll range grows by what foreign rows need (`UixCharacterStatsDrawer.AfterExtraGuis`, TODO-0370). A mod that adds rows by patching the replaced compose (HydrateOrDiedrate's transpiler) gets a compat bridge: the drawer calls its row builder (composer marked uncomposed for the call, vanilla's add helpers skip composed composers) and moves its rows onto the drawer's columns below the last row (`UixForeignStatRowLayout`) |
| Chat and command text | VTML, not plain text: escape with `UixVtml.Escape` / `EscapeLines`; no raw `<` `>` `&` in chat lang strings (§6) |
| Lang templates | Fallback helpers return `UixLang.Template` (unformatted); callers format with the real arguments, never `Lang.Get` of a placeholder template without arguments (§6) |
| Tracking GuiStyle values | Vanilla mutates some `GuiStyle` arrays in place (`GuiElementListMenu` writes `GuiStyle.DialogHighlightColor[3]` when it composes a dropdown's hover texture). Code that tracks GuiStyle values compares against copies taken at write / capture time (`UixStaticValueOwnership.Snapshot` / `SameValue`, `UixGuiStyleWriter`), never against the instance it wrote |
| Scrollbar compose order | `GuiElementScrollbar.SetHeights` fires the scrollbar's value handler (e.g. `HudDialogChat.OnNewScrollbarValue`), which may read sibling composers of the dialog. In a converted dialog with several composers, set scrollbar heights only after all composers are installed |
| Stale dll | `deploy.ps1` clears the BetterMods unpack cache |

## 16. Conventions

- Prefix `Uix*` for library types. `*Styles` = style classes; `*Layout` = pure geometry in `BetterUIX.Controls`, tested by
  `*LayoutTests` in the same-named `BetterUIX.Tests` folder (e.g. `Vanilla/UixChatLayout.cs` ->
  `BetterUIX.Tests/Vanilla/UixChatLayoutTests.cs`).
- `BetterUIX.Controls` stays Harmony-free; pure logic there is public and unit-testable. Every replacement / restyle has
  its own config key, default true (§14.1 step 5).
- Mod side: `*Patch.cs` Harmony patch, `Uix*Dialog(s).cs` replacement windows, `Legacy*Patch.cs` tier B restyles.
- Harmony only in `BetterUIX`, id `betteruix.vanilla`; failures log and fall back, never `UnpatchAll`.
- Hosts sharing the id `betteruix.vanilla` record the exact entries (original + patch method) each apply step added
  (`VanillaUiPatching.TryPatch(..., owned)`) and remove only those (`VanillaUiPatching.Unpatch`); rollbacks of a partial
  apply use `VanillaUiPatching.RollBack(harmony, patched, typeof(OwnPatchClass))` (or the overload taking a collection of
  own patch classes when one apply step uses several), never
  `Unpatch(original, HarmonyPatchType.All, id)`. Two owners never share one patch method on one original.
- Tier B patches that share a vanilla method with another owner (`LegacyTextButtonPatch`, `LegacySliderPatch`; e.g. the
  Mods screen's `GuiElementTextButton.ComposeElements` postfix) use their own patch method, record owned entries and roll back with `RollBack(typeof(OwnClass))`; precedence is
  decided by state (marked elements are skipped), never by patch order.
- No colour literals, z literals, font-size literals, spacing literals or ad-hoc rounding in new draw code (§3, §6-§8, §11).
- One helper per concern: rounding/snapping (`UixPixel`), GUI scale (`SafeScale` / `MainMenuUi.GuiScale`), truncation (ellipsis +
  tooltip), divider colour (`UixFeedbackStyles.Divider`), bounds re-placement (`UixBoundsPlacement`), chat / command text
  escaping (`UixVtml`), lang fallback templates (`UixLang.Template`).
- Lang keys kebab-case in `en.json`; element/composer keys prefixed `betteruix-`.
- Fonts: Alegreya Sans; weight selectable by the player (`UixUiFontWeights`, §6). Shader `uixshape` only.
- A feature change touches together: pure logic + tests + sync rows + playground mirror + showcase demo + scribe.
- Build only via `build.ps1`, tests only via `test.ps1`, deploy only via `deploy.ps1` when asked.

## 17. Hand-over checklist

**Do**
- [ ] Playground mock approved before C#; checked at GUI scale 1 / 1.25 / 1.5 / 2 and two presets.
- [ ] Every new look has a named, registered class with `data-uix-style`; **new class names listed**; §13 updated;
      playground rules §14.2 (state markers, `playgroundOnly` blocks, no colour literals, rounded `I.at()`).
- [ ] Exporter report read; gaps fixed in the tool (with fixture) or recorded as `Exporter:` TODO.
- [ ] Tokens only: colours, spacing steps (§3.3), radii, font sizes (§3.6 or §6 exception), motion durations.
- [ ] Spacing uses the shared gap roles (§7.3) and the right family padding (§7.2); no odd literals.
- [ ] Hues: teal = temporal, rust = instability, `danger` = danger only (not close hover, not categories).
- [ ] Contrast: body >= 4.5, large/UI >= 3, disabled per §4.4 formula; checked on all shipped presets with §4.3 method
      and with texture/tint at max.
- [ ] Pixel precision: `RoundHalfUp` only; edges snapped (not centres); line widths `max(1, R(lw * s))`; textures at
      whole px; stacks by rounded pitch (R13); no snapping during scale animation; checked at GUI scale 1.125 and 1.375.
- [ ] Icon sizes from §10.3; strokes per R3.
- [ ] Z from the §11 table / named constant; draw order correct (backgrounds -0.1).
- [ ] Hit area >= drawn, minimums per §7.4; primary action Md+.
- [ ] All states incl. focus-visible (baked too, on the menu) and empty/loading/error; keyboard path; tooltips via
      `UixTooltip`.
- [ ] Text fit: wrap or ellipsis + tooltip; nothing below its floor; dynamic text sized with clipping slack, no static
      elements under a per-frame Uix surface (§6); chat / command text VTML-escaped.
- [ ] Motion: tokens only; continuous motion stops with `motion.enabled = false`.
- [ ] Scaling: §9.2 rules; rebuild key for window-size layouts; in-game matrix §9.5 run or listed as open.
- [ ] Config key (default true), lang keys, showcase demo (main-menu screens: playground section + sync rows + in-game
      menu check instead, D16),
      sync rows, tests requested from `testcase`.
- [ ] PNGs premultiplied; user art contain-fit.

**Don't**
- [ ] Decorative motion, sound cues, gore, skulls, occult imagery, invented canon, the `Lora` decorative token.
- [ ] Hard-coded colours / z / font sizes, hand-edited exporter JSON, Harmony in `BetterUIX.Controls`.
- [ ] Scaled values in `fixed*`, fractional or 0.5 px lines, banker's rounding, hit rect smaller than drawn, clipped glows.
- [ ] `border` as the only state cue, texture under body text, opacity-only disabled on filled controls.
- [ ] Essential text below `sm` (15), colour literals in draw code, "done" on the main menu without an in-game launch.

## Appendix A. Decisions

**Status: all decisions D1-D27 approved by the user on 2026-12-06** (before/after review); D28 and the D17 / D27
exceptions approved on 2026-12-08. Each row is normative; the
alternative column is kept as the rejected option. Each: chosen rule / alternative / why.

| # | Decision | Alternative | Why |
|---|---|---|---|
| D1 | One rounding function `RoundHalfUp` for all device px, incl. text (`UixTextTexture.Render` moves off banker's) | Keep `MathF.Round` for text | Banker's sends halves to even: labels jitter 0/2 px against frames that move by 1 px |
| D2 | All lines `max(1, RoundHalfUp(lw * s))`, ornate fractional metrics (2.25 / 1.25) rounded per scale at draw | Redesign ornate metrics in whole px | Keeps the approved ornate art; removes smear at every scale |
| D3 | Spacing from tokens (multiples of 2); odd values only for radii and listed vanilla-locked/approved numbers; compact-shell 10 sanctioned | Strict multiples of 4 | Shell 10 is DES-0012 and vanilla-proximate; 4-only would force re-layout of approved windows |
| D4 | Hit area >= drawn (slop allowed), minimum 24 / close 28 / primary action Md 36 | Old "hit = drawn", primary >= 32 | Title-bar slop and Sm 28 buttons are deliberate; equality forbade useful slop |
| D5 | Font sizes tokens only; essential floor `sm` 15, meta `xs` 13, hard floor 12 except slot tag 10 | Old floor 14 essential / 12 badges | No 14 token exists; 14 stays only for vanilla-locked GuiStyle text |
| D6 | One text-fit policy: wrap body; ellipsis + tooltip for labels; shrink-to-fit only display labels, max 15 %, never below floor | Allow per-screen strategies (60 % shrink, `Fit`, ASCII ellipsis) | Three helpers today; 60 % shrink reaches 12 px |
| D7 | Opacity-only disabled fails §4.4 on filled/ghost buttons; filled disabled = `surface-raised` + `text-muted`, ghost disabled `text-muted` >= .6 | Keep opacity .5 and relax the disabled floor | Computed 1.65:1 / 2.59:1 on Ash & Blood |
| D8 | Close buttons hover neutral, not `danger` | Keep danger-on-hover as a menu convention | `danger` is reserved for destructive actions; closing is not destructive |
| D9 | Main-menu screens may use absolute screen-px layouts with a (w, h, scale, theme) rebuild key | Force `EnumDialogArea` | Deliberate (c22); vanilla composes the menu once |
| D10 | **Revised 2026-12-07 (user decision).** Scale source: one source everywhere, `RuntimeEnv.GUIScale` via `UixElement.GuiScale` (library) / `MainMenuUi.GuiScale` (menu), both through `UixPixel.SafeScale`; `ClientSettings.GUIScale` only as the stored setting (slider) | Split source: in-game `RuntimeEnv.GUIScale`, menu `ClientSettings.GUIScale` (previous D10) | VS 1.22.7 `ScreenManager.registerSettingsWatchers` sets `RuntimeEnv.GUIScale` synchronously from a `guiScale` watcher, so both agree; only a new settings file's first session auto-picks `ClientSettings.GUIScale` before the watcher exists, leaving `RuntimeEnv` at 1 like vanilla, where a split source would mismatch menu and library controls; stops ~15 copied ternaries and unguarded divisions |
| D11 | One measure method `ceil(UixTextTexture.Measure / scale)` (no `+1`); designed containers keep >= 4 slack | `ceil + 1` (tier C idiom) or old ">= 4 slack" everywhere | Library controls already use it and the texture has 2 px slack; 4 px still needed where browser metrics drove the mock |
| D12 | Config verbs beyond `Replace*` / `Restyle*` allowed for pure feature toggles; world edit gets its own key later (done 2026-12-08: `ReplaceMainMenuWorldEdit`, audit CF-01) | Rename existing keys | Renaming breaks user config files |
| D13 | Scrollbars: two sets only (full 6/8 gutter 12, compact 4/6), min thumb 24 | One width everywhere | Popups and chat need compact; vanilla lane 10 is a hit lane |
| D14 | Z bands table with named constants; HUD 59-99, screen tooltips 300, tooltips 350, top HUD 1000-2000 | Collapse HUD values into fewer bands | Documents current values first; consolidation can follow |
| D15 | Continuous motion allowed only for spinner, shimmer, indeterminate progress, caret (static when `motion.enabled = false`); hotkey-capture pulse banned, capture shown statically | Allow the pulse as a functional "listening" cue | §5.2 bans pulsing; a static highlight carries the state |
| D16 | **Approved exception (2026-12-06)**: showcase demo not required for main-menu screens (playground section + sync rows + in-game menu check instead). DES-0012 TESTING RULES updated to match, so there is no precedence conflict (§0) | Build a menu preview host | Menu screens cannot render in the in-game showcase |
| D17 | Modal width presets 360 / 480 / 640, height clamp viewport - 32, ultrawide content cap 1200 . Exception (2026-12-08): third-party popups that BetterUIX only repaints (BetterMods Confirm 560) keep their own geometry (§7.5) | Free widths per caller | Presets `UixModalLayout.SmallWidth` / `DefaultWidth` / `LargeWidth` + `ClampHeight` (wave 6, SP-05); presets make DES-0014 concrete |
| D18 | Shared gap-role set (§7.3) extracted as constants next to `UixDialogShellLayout`; compact section/column/footer = 10, standard 16, button row 8, switch-label 8 (was 10) | Keep per-layout constants | Same role varies 6-20 today. Values that change: switch-label 10 -> 8, and the button-row gaps 6 (`UixModsScreenLayout`, `UixModManagerLayout`), 10 (`UixMainMenu.cs`, `UixPauseMenu.cs`), 12 / 14 (`UixBetterModsScreens`), 20 (loading panel) -> 8, unless a named menu-stack role is added (§7.3) |
| D19 | Icon size scale 12/14/16/18/20/24; Lg button icon to 20 (is 19) | Keep `round(font * .95)` | Off-scale 19 and banker's rounding |
| D20 | Danger text never on `surface-raised` in Ash & Blood (2.74:1) | Darken surface-raised | Smallest change; palette evolution is TODO-0221/0223 |
| D21 | New padding as spacing steps (follows `spacing.base`); existing const paddings (tooltip 8x4, toast 12/16, modal 20) migrate on touch; compact shell stays const | Keep const px paddings | Literal consts ignore a preset's `spacing.base` |
| D22 | Elevation per role from code: tooltips/static menus 2, popovers/toasts 3, modal 4 | Previous guide: popups/menus/tooltips all 3 | Matches shipped recipes; tooltips are lighter than popovers |
| D23 | Focus ring outset 2+2 by default, inset for list rows / nav items / tabs (inset variant not built yet: `UixFocusRing` is outset only) | Outset everywhere | Outset rings are clipped by scroll views and overlap neighbours in dense lists |
| D24 | Vanilla scrollbar lanes are a named, separate concept from drawn widths: full lane 14 (tier C windows), compact lane 10 (chat, vanilla lists); the restyle draws the full / compact thumb inside | Unify tier C on the 12 gutter, or treat 14 as a deviation | The 14 / 10 values are bounds handed to vanilla scrollbar elements whose hit testing stays vanilla; changing them re-lays-out seven converted windows for no visual gain |
| D25 | Ornate label sizes 17 / 21 allowed as approved-art metrics (not tokens); ornate Sm label 13 is a deviation for essential labels (use ornate Md+ or raise Sm to 15) | Force ornate labels onto tokens 15 / 17 / 20 | Labels are ~38 % of the approved 33 / 44 / 55 art; only Sm drops below the essential floor |
| D26 | Numbers for previously vague rules: wear texture opacity <= 25 % frames / <= 8 % interiors / 0 under text; state tint <= 30 % mix toward `instability`, desaturation <= 40 %; key HUD inside the centred 16:9 column; window/modal titles `lg`, `xl` only for full-screen screen headings; close-button icon 14; neutral hover `surface-raised` 100 %, resting wells 55 % | Leave as judgement calls | Unmeasurable rules can't be reviewed; wear, tint and HUD values are approved limits for features not built yet, the rest match shipped code |
| D27 | Fixed parts below 24 (switch 20, checkbox 18, slider 20, chip 22, chip-remove 16/18) are exempt only as drawn parts; their effective hit area reaches 24 via label, slop or row. Exception (2026-12-08): number-editor step halves 17 x (H/2 - 1), vanilla-locked; keyboard Up / Down and wheel stepping (Ctrl / Shift multipliers) are the larger alternatives (§7.4) | Grow the drawn parts to 24 | Keeps approved proportions while meeting the hit minimum |
| D28 | **2026-12-08.** Tab strips (Worlds tabs included) activate on release over the pressed tab, not on press | Switch on mouse-down like vanilla's horizontal tabs | Pressed state must be visible (ST-01), library tabs and vanilla buttons act on release |

### Decisions record (2026-12-08)

The user decided the open points of wave 6 and its follow-ups on 2026-12-08:

1. **Compact footer gap** (audit SP-01, §7.3): 10 per D18 (`UixGapRoles.CompactFooter`); the creative tool, spawner and
   system dialogs moved from 16 (footers up 6 px).
2. **Death screen padding** (audit SP-01, §7.2): kept as card (20, `UixGapRoles.CardPadding`).
3. **Number-editor step halves** (TODO-0290, audit ST-03, §7.4): accepted as a D27 exception; keyboard Up / Down and the
   wheel (Ctrl / Shift multipliers) are the larger alternatives.
4. **BetterMods popup width 560** (audit SP-05, §7.5): D17 exception for repaint-only third-party popups.
5. **Worlds tabs switch on release** (TODO-0272, audit ST-01, §10.1): approved as D28.
6. **Main menu continuity** (§9.4): going home switches back like vanilla's logo click (`QuickReturnHome`; a full rebuild only
   for a language / font / mod / mod-profile change or after a screen failure), and the home layer (logo + credits) keeps
   drawing behind the other menu screens under `mainmenu.home.scrim` (`ShowHomeLayerBehindScreens`). This reverses FEAT-0057's
   "other screens: no logo, no credits"; the greeting box and the quote stay home-only.
