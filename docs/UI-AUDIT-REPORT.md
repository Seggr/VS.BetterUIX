# BetterUIX UI audit report

| Item | Value |
|---|---|
| Date | 2026-12-06 (revised the same day against the guide update: new D24-D27, §11 / §12 / §13.2 gaps closed; revised again after the user review, see "Review 2026-12-06") |
| Standard | `docs/STYLE-GUIDE.md` (rewrite of 2026-12-06). Rule IDs below are that guide's: `§8.1 R3` = section 8.1, rule R3; `[Dn]` cites the Appendix A decision the rule rests on (all D1-D27 approved 2026-12-06) |
| Scope | `BetterUIX.Controls` (Controls, Core, Theme, Rendering, Vanilla), `BetterUIX/Vanilla/**` (in-game windows, HUD, tier B restyles, main menu, pause, loading, Mods), `BetterUIX/Showcase`, `playground/**`, sync tests in `BetterUIX.Tests/Theme` |
| Out of scope | Tests' own correctness, deploy, `.claude/scribe` content, gitignored files (`*.bak`) |
| Method | Four area audits (in-game/HUD, main menu/pause/loading, controls library, playground) merged and de-duplicated by root cause; every finding re-cited against the new guide; all HIGH findings and a sample of MEDIUM findings re-checked at file:line on 2026-12-06 (drifted lines corrected, see "Dropped / resolved"); a targeted grep pass for rules the area audits never checked (§11 z bands, §10.3 icon sizes, §7.5 modal widths, §10.4 scrollbar set, §10.7 close buttons, §7.2/§7.3 padding and gap roles, §6 measurement, §12 literal seconds, §13.2 registry vs code) |
| Uncommitted files | `MainMenuOrnateButton.cs`, `MainMenuLogo.cs`, `playground/css/controls.css` cited as on disk; their line numbers may shift when committed |
| Line numbers | `file:line` as of 2026-12-06. Low-severity rows not individually re-verified carry the audit's line |

## Review 2026-12-06

The user reviewed a before/after page and approved all STYLE-GUIDE Appendix A decisions D1-D27 and every reviewed
finding: PX-01..07, PX-09, SC-03, SC-04, SP-01, SP-02, SP-05, TY-01, TY-02, TY-03, TY-06, TY-09, TY-10, CO-01, CO-03,
CO-04, CO-06, ST-01, ST-02, ST-03, CL-01, CL-02, CL-06, CL-10, LZ-01, LZ-02. Tracking items were recorded by the scribe
the same day. Findings that were not part of the visual review stay open as written. Approved exceptions dropped SH-04
(D16), the CL-10 lane-width part (D24) and the ST-03 sub-24-parts part (D27), see "Dropped / resolved". PX-06's fix
follows the new stacked-pitch rule STYLE-GUIDE §8.1 R13.

## Severity

| Level | Meaning |
|---|---|
| HIGH | Visible defect on many screens or at common GUI scales, or a MUST violation in a shared chokepoint / a broken pipeline tool |
| MED | MUST violation confined to one screen/control family, or a SHOULD with broad reach |
| LOW | Consistency/hygiene, a deviation the guide already lists, info |

## Counts

| Severity | Count |
|---|---|
| HIGH | 9 |
| MED | 40 |
| LOW | 26 |
| **Total** | **75** open (73 from ~123 raw audit findings after de-duplication; +3 from the guide update: TY-10, CO-06, CL-11; -1 CF-03 resolved in guide; SH-04 dropped after D16 approval; 14 dropped/resolved entries, 2 of them partial: CL-10 lanes, ST-03 sub-24 parts, whose findings stay open) |

| Primary area | HIGH | MED | LOW | Total |
|---|---|---|---|---|
| Cross-cutting (shared root, 2+ code areas) | 4 | 10 | 6 | 20 |
| In-game windows + HUD | 2 | 6 | 5 | 13 |
| Main menu / pause / loading / Mods | 2 | 9 | 1 | 12 |
| Controls library | 0 | 9 | 8 | 17 |
| Playground + tooling | 1 | 6 | 6 | 13 |

| Category | IDs | H / M / L |
|---|---|---|
| Pixel precision | PX-01..11 | 5 / 4 / 2 |
| Spacing & layout | SP-01..06 | 0 / 5 / 1 |
| Scaling / rebuild | SC-01..05 | 0 / 4 / 1 |
| Typography, icons & text fit | TY-01..10 | 1 / 5 / 4 |
| Colour / contrast / hue | CO-01..06 | 0 / 4 / 2 |
| Style classes & exporter | CL-01..11 | 3 / 5 / 3 |
| States / focus / keyboard / hit | ST-01..06 | 0 / 4 / 2 |
| Motion | MO-01..02 | 0 / 1 / 1 |
| Layering / z | LZ-01..02 | 0 / 1 / 1 |
| Playground sync & tooling | PG-01..07 | 0 / 4 / 3 |
| Config / registry / docs | CF-01..05 (CF-03 resolved, not counted) | 0 / 1 / 3 |
| Localisation | LO-01..02 | 0 / 1 / 1 |
| Showcase coverage | SH-01..03 (SH-04 dropped, D16) | 0 / 1 / 2 |

## Executive summary: top 10 root causes (by visual impact)

| # | Root cause | Findings | Fix once at |
|---|---|---|---|
| 1 | SDF shapes never pixel-snapped: rect, border, radius, focus ring at raw `x * guiScale`; every control and render-time HUD shape smears at 1.125 / 1.375 | PX-01 | `UixVisual.ToShapeStyle`, `UixFocusRing.Build`, `UixSlotStyles.ToShape` via `UixPixel.Snap` + `UixPixel.Line` (TODO-0220) |
| 2 | Cairo fill path unrounded `BorderWidth * scale` and unsnapped rect; two copy-pasted `FillVisual` | PX-02 | `UixCairo.FillVisual` / `FillShape` (R2/R3/R5); make `LegacyRestyle.FillVisual` delegate to it |
| 3 | Hairlines/dividers/strokes drawn `scale` or `max(1, scale)` or 1.5 thick (~25 sites) | PX-03 | `UixPixel.Line` + one snapped divider-rect builder next to `UixFeedbackStyles.Divider` |
| 4 | Main-menu button stack pitch alternates 60/61 px, uneven gaps (rounds size and position separately) | PX-06 | `UixMainMenuScreenLayout.Compute` rounds button height and gap to whole device px first, then accumulates the rounded pitch (R13; per-edge snapping alone still gives 11/11/12/11/11 at 1.125); button draws without re-rounding; JS mirror `mainMenuScreen()` |
| 5 | Half-unit centring and screen-px -> `fixed*` without rounding in tier C and menu layouts | PX-07, PX-08 | One R9 helper (`floor((container - size) / 2)`) + rounding inside each layout's `Bounds()` / menu `Fixed()` |
| 6 | No single rounding function: banker's `MathF.Round` (text), `(int)` truncation, 3 `RoundHalfUp` copies; icons placed unrounded | PX-05, PX-09 | `UixPixel.RoundHalfUp` in `UixTextTexture.Render` and `UixIconTexture.RenderCentered`; delete copies |
| 7 | Looks without registered style classes; literal colours and token x alpha literals in draw code | CL-01, CL-02, CL-03 | Convert `UixFeedbackStyles` / `UixSelectionStyles` helper looks to classes; extend TODO-0178 |
| 8 | Exporter cannot pick BEM-element nodes; core playground demos untagged; 4 unregistered tags | CL-06, CL-07, CL-08 | `style-export.js` `pickable()` (honour `data-uix-style` first) |
| 9 | Close buttons: danger hover, < 28 hit, mouse-only | CO-01, ST-02, ST-03 | One close-button recipe (`button.close`, neutral hover, focus) shared by title bar, greeting, Worlds, mod manager [D8]; title bar keeps 26 px with a compact 20 close and a >= 24 slop hit (decided 2026-12-07, STYLE-GUIDE §10.7; wave 3) |
| 10 | Text below floor, silent truncation, mixed game/theme fonts, decorative token | TY-01..04, TY-06 | One fit helper (ellipsis U+2026 + tooltip, `UixNavItemLayout` pattern); `UixFonts.Create` + size tokens everywhere |

Also high-leverage: MO-01 (one `UixMotion` gate for continuous motion), LZ-01 (named z bands).

## Findings by category

### Pixel precision

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| PX-01 | HIGH | §8.1 R2, R3, R4; §8.3; P7 | **Status: fixed in wave 1 (2026-12-07), in-game check pending.** SDF path passes raw scaled floats: `BorderWidth * guiScale`, `Radius * guiScale`, unsnapped rect; focus ring width/grow/cut unrounded; `LayoutRect` raw `renderX`/`OuterWidth`. Every control border/ring and every render-time HUD shape is 1.125-1.375 px at fractional scales. verify in-game | `BetterUIX.Controls/Core/UixVisual.cs:65-85` (:73 radius, :78 border), `:107,116,130` (UixFocusRing); `Controls/UixSlotStyles.cs:269-278`; `Core/UixElement.cs:164-165`; `Rendering/SdfShapeRenderer.cs:80-130`. Reach: title bar, hotbar slots, popups, item tooltip card `BetterUIX/Vanilla/LegacyHudRestylePatch.cs:237,240`, error toast `HudReplacementPatch.cs:102`, liquid meter `UixMachineGaugeElements.cs:345-362`, map sidebar `WorldMapSidebarPatch.cs:736,772`, Mods card dim `ModsCardPatch.cs:454` | TODO-0220 `UixPixel.Snap` + `Line` inside the three builders; remove per-control workarounds; tests at 1, 1.125, 1.25, 1.375, 1.5, 2 |
| PX-02 | HIGH | §8.1 R2, R3, R5; §16 one helper | **Status: fixed in wave 1 (2026-12-07), in-game check pending.** Cairo fills: `bw = BorderWidth * scale` unrounded, stroke centred at `x + bw * 0.5` on unsnapped x/y; `FillShape` strokes raw `shape.BorderWidth`. Two identical `FillVisual` copies | `BetterUIX/Vanilla/LegacyRestyle.cs:105-131` (:122, :126) used by `LegacyStaticRestylePatch.cs:55,140` (every unconverted dialog bg + inset) and `ModsPaint.Fill`; `BetterUIX.Controls/Controls/UixKeyHint.cs:168-196` (`UixCairo.FillVisual`, :186, :190), `:231-300` (`FillShape`, :291-297) used by `MainMenuOrnateButton` baked states, greeting box `MainMenuScreen.cs:401`, Worlds strip `WorldsTabsPatch.cs:257`, key hints | Snap rect, `lw = UixPixel.Line`, inset `lw/2` on snapped edges; `LegacyRestyle.FillVisual` -> `UixCairo.FillVisual` |
| PX-03 | HIGH | §8.1 R3 (no `max(1, scale)`, no `max(1.5, ...)`, no 0.5 px) | **Status: partially fixed in wave 1 (2026-12-07), in-game check pending: (b) hairlines on `UixPixel.Line` at `UixAlert:433`, `UixModal:249`, `UixTextEditors:42`, `UixConfigList:196`, `UixMenuPanel:309`, `UixNumberEditor:223`, `UixTable:376`, `UixHudRestyle:201,767`, `WorldsListElement:430`, `InterfacePreviews:247,891`, `WorldEditElements:132`, `WorldsPanels:189`, `SlotGridWindow:333`, `UixCharacterStatsDrawer:554`, `UixThemedDialogTitleBar:419`, `WorldMapSidebarPatch:786`; (a), (b) rest and (c) fixed in wave 2 (2026-12-07), in-game check pending: `UixTabs` underline / rail / indicators, `UixAccordion` box + separators, stepper connector + dot border, `UixTextFields` stepper, toast timer, `UixFlatList`, `WorldsTabsPatch` base line + indicator, `WorldsPanels` indicator, `UixTraderDialogs` divider, gauge liquid line (`UixMachineGaugeElements`, showcase), greeting-close X (`MainMenuScreen`), BetterMods X stroke, BetterMods stepper halves (whole px), signal bars, discovery / interaction-help text strokes (`UixPixel.Line` per scale), `UixHotkeyInput` / BetterMods focus ring 1.5 (rounded by `ToShapeStyle` / `FillVisual`); open: `LegacyHudRestylePatch` interaction-help keeps vanilla's unscaled spacings (STYLE-GUIDE §8.3).** Hand-drawn lines with non-whole thickness | (a) thickness = raw scale: `UixTabs.cs:470` underline, `:504` rail; `UixAccordion.cs:326`; `UixPagination.cs:495-496`; `UixTextFields.cs:464`; `UixToasts.cs:317-320` (timer, inset `Radii.Lg*0.5`); `BetterUIX/Vanilla/UixFlatList.cs:140` (`BorderWidth = scale`); `WorldsTabsPatch.cs:262-264`. (b) `max(1, scale)` unrounded: `UixConfigList.cs:196`; `UixMenuPanel.cs:309`; `UixTable.cs:376`; `UixNumberEditor.cs:223`; `UixTraderDialogs.cs:378`; `WorldsListElement.cs:430` (new); `WorldsTabsPatch.cs:286`; `WorldsPanels.cs:227`. (c) fractional constants: `UixMachineGaugeElements.cs:350` `max(1, 1.5*s)`; `MainMenuScreen.cs:463` `max(1.5, 1.6*s)`; `BetterModsPopups.cs:883` `max(1.5, size/12)`, `:715` ring 1.5; `UixHotkeyInput.cs:375` 1.5; `UixSystemDialogs.cs:325` radius `max(0.5, s)`; `BetterModsControls.cs:372-373` half-px offsets; `LegacyHudRestylePatch.cs:348,405-507` unscaled 1.5; `HudReplacementPatch.cs:248` text stroke 2.0 unscaled. Correct references: `UixAlert.cs:433`, `UixModal.cs:249`, `WorldsPanels.cs:189`, `MainMenuScreen.cs:606` | `UixPixel.Line(unscaled, s)` + snapped y; mechanical sweep |
| PX-04 | MED | §8.1 R11 [D2] | **Status: partially fixed in wave 1 (2026-12-07), in-game check pending: ornament `LineWidth` / `PanelEdgeWidth` / `GemBorderWidth` via `UixPixel.Line`, emboss offsets round half up; playground line width rounds per scale (`--orn-s`, `--orn-line-w`). Rest fixed in wave 2 (2026-12-07), in-game check pending: `UixOrnament.Create` rounds rim (`Line`), bevel (`Line(rim * .45, 1)`), cut / line inset / gem (`RoundHalfUp`) and the gem core (same parity as the gem); gems centred with `UixPixel.Center`; CSS mirror `--orn-*-r`, panel edge / gem border `--orn-edge-w` per scale, gems placed by `round()` instead of `translate(-50%)`.** Ornate button fractional metrics (Md rim 2.25, line offset 4.25, width 1.25; Lg 2.75 / 1.5) reach the renderer unrounded; playground mirrors raw values | `UixOrnateButtonStyles.cs:56-58`; `playground/css/controls.css:452-511`; menu/loading/pause buttons, `OrnateButtonsView` | Round per scale with R3 at draw; mirror the rounding in CSS/JS |
| PX-05 | MED | §8.1 R1 [text: D1]; §16 | **Status: fixed in wave 1 (2026-12-07), in-game check pending.** Banker's rounding and truncation for device px; 3 `RoundHalfUp` copies | `UixText.cs:260` (`UixTextTexture.Render` `MathF.Round`); 158 `Math(F).Round` calls (top: `MainMenuScreen.cs` 11, `WorldsPanels.cs` 10, `WorldEditElements.cs` 10, `LoadingElements.cs` 9, `MainMenuOrnateButton.cs:77-78,171,222-223,240`, `UixSliderControl.cs:197`; numeric value rounding such as `UixFormLogic` is exempt); copies `UixOrnateButtonStyles.cs:84`, `UixLegacyRestyle.cs:222`, `UixWorldEdit.cs:230`; `(int)` truncation `UixHotbarHud.cs:305,310`, `UixTextDialogs.cs:269`, `ModsCardPatch.cs:454`; floors `UixMainMenuSettingsLayout.cs:83,85` | `UixPixel.RoundHalfUp` everywhere device px are produced; delete copies |
| PX-06 | HIGH | §8.1 R2, R8, R13; §8.3 | **Status: fixed in wave 1 (2026-12-07), in-game check pending.** Main-menu button stack: `bh = 44*s`, `gap = 10*s`, `buttonsTop` unsnapped; each button then rounds its own size and position -> pitch 60/61 at 1.125, banker's at 1.375. verify in-game | `BetterUIX.Controls/Vanilla/UixMainMenu.cs:497-506`; `MainMenuOrnateButton.cs:77-78,171`; mirror `playground/js/interfaces.js:2997` `mainMenuScreen()` | In `Compute` round `bh` and `gap` each to whole device px first, then place button i at `R(buttonsTop) + i * (bh + gap)` (R13; snapping each edge independently still yields 11/11/12/11/11 at 1.125); button draws the snapped rect without re-rounding; same in `mainMenuScreen()` |
| PX-07 | HIGH | §8.1 R9 | **Status: fixed in wave 2 (2026-12-07), in-game check pending: listed layouts centre with `UixPixel.CenterUnscaled` (floor), every tier C origin `Bounds()` goes through `UixFixedBounds.Of` (edge-snapped whole units), waypoint suggest switch floored.** Half-unit centring / raw floats into `ElementBounds.Fixed`. verify in-game | `UixMachineDialogs.cs:339` (`Bounds()`); `UixCreativeToolDialogLayout.cs:298-334,375-398,430`; `UixSpawnerLayout.cs:105,152-156,198`; `UixSystemDialogLayout.cs:183,185,232`; `UixChatLayout.cs:136`; `UixCharacterCreationLayout.cs:249,286,306`; `UixHandbookLayout.cs:147`; `UixNpcDialogueLayout.cs:185`; `UixSelectorDialogLayout.cs:146`; `UixMachineDialogLayout.cs:210,250-254,276-279,298-299`; `UixWaypointDialogs.cs:257` (`contentWidth / 2`). Correct: `UixTextDialogLayout.cs:184-200,334`, `UixTraderLayout.cs:230,242,268`, `UixDrawerPlacement.cs:73-74` | Shared `Center(container, size) = floor(...)`; round inside each `Bounds()` |
| PX-08 | MED | §8.1 R9; §9.4 bullet 3 | **Status: fixed in wave 2 (2026-12-07), in-game check pending: one conversion `UixFixedBounds.OfScreen` per screen (main menu, loading, greeting, Worlds tabs, pause home / confirm, stats drawer): edges snapped in device px, then / scale, so R13 stacks keep their pitch; `UixWorldsWindowLayout.WindowRect` returns whole units.** Screen px -> `fixed*` via `rect / scale` without rounding (menu, pause, drawer) | `UixPauseMenuBuilder.cs:135,202,212-216,231,281-302`; `UixPauseMenu.cs:181-183,324,339`; `UixCharacterStatsDrawer.cs:258-259,451-461`; `MainMenuLeftPatch.cs:461-462`; `LoadingElements.cs:32`; `MainMenuScreen.cs:275,283`; `WorldsTabsPatch.cs:220`; `UixWorldsWindowLayout.cs:101`; `UixLoadingScreenLayout.Compute` `:168-193`; `UixMainMenuLayout.WorldTabs` `:297-301` (settings floors: OK) | One rounded `Fixed()` per screen (R9) |
| PX-09 | MED | §8.1 R6 | **Status: fixed in wave 1 (2026-12-07), in-game check pending.** Textures centred at unrounded positions; icon/label pairs misalign up to 0.5 px. verify in-game | `Core/UixIcon.cs:323-335` (`RenderCentered`, library-wide); spinner `UixProgress.cs:185,219`; `WorldsDrawing.cs:89`; `ModsScreenPatch.cs:507`; `ModManagerElements.cs:134` | `R(cx - w/2)` in `UixIconTexture.RenderCentered` |
| PX-10 | LOW | §8.1 R2; §7.4 last bullet | **Status: fixed in wave 2 (2026-12-07), in-game check pending: `UixVisual.Translate` shifts by `OffsetPx` = `RoundHalfUp(OffsetY * s)`; `UixElement.IsPositionInside` also accepts the offset rect (union with the rest rect, no edge flicker).** `OffsetY * guiScale` translate (press +1, card lift -2) fractional; hit rect doesn't follow the offset | `UixVisual.cs:62`; `UixButtonStyles.cs:105,121,136,149,179` | Round the translated rect; offset hit rect |
| PX-11 | LOW | §8.1 R2, R3 | **Status: fixed in wave 2 (2026-12-07), in-game check pending: legacy scrollbar width and left edge whole px (playground mirror), title-bar divider edges snapped + named `DividerInset`, icon hover square `IconHoverPad` centred whole px, dialog background edges snapped (vanilla's -1 kept as one whole px), shade width `Line(ShadowWidth, s)`; switch restyle snapped by `ToShapeStyle` at draw.** Tier B/title-bar residue: compact scrollbar thumb `4*scale` at fractional x; switch restyle unit fractional by design; title-bar divider thickness rounded but edges `x + scale`, `width - 2*scale` fractional, unnamed `6f * scale`; shade `LineWidth = ShadowWidth` unscaled (verify in-game) | `UixLegacyRestyle.cs:45-46,82-84,107`; `UixThemedDialogTitleBar.cs:420,457`; `LegacyStaticRestylePatch.cs:114` (-1.0 px), `:127` | Snap all four edges; adopt `UixPixel` |

### Spacing & layout

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| SP-01 | MED | §7.3 [switch-label value: D18]; §7.2 "never mix" | Gap roles redeclared per layout: `ScrollbarGap` 4 x7, `SwitchLabelGap` 10 x4 (rule 8), `ButtonGap` 8 x5, `FooterGap` 16 x3, `SectionGap` 10 x4; same role 8/12/16/20; death-screen padding 20 inside the compact family (10) | tier C `*Layout` files under `BetterUIX.Controls/Vanilla/`; `UixCoreWindowLayout.cs:614` | Shared gap-role constants next to `UixDialogShellLayout`; reference them |
| SP-02 | MED | §7.1 (odd literals banned in new code; existing = deviation) | Odd / off-grid spacing literals | In-game: `UixChatLayout.cs:45,54,60`; `UixJsonDialogLayout.cs:74`; `UixNpcDialogueLayout.cs:91`; `UixSelectorDialogLayout.cs:65`; `UixSettingsModel.cs:592`; `UixNutritionBar.cs:64`. Menu: `UixLoadingScreen.cs:70` (317); `UixModManagerLayout.cs:61,87,393` (3, 25, 9); `UixModsScreenLayout.cs` 15/5/15/25/3/5/73 (`:157,160` ...; vanilla-copied ones need a vanilla-source comment); `WorldsDrawing.cs:167` GlyphGap 3. Controls: `UixSelectionStyles.cs:204` (3); `UixFeedbackStyles.cs:54` (7); `UixDataStyles.cs:18` (3); `UixFormStyles.cs:51` (5); `UixChoiceGrid.cs:30` (3); `UixSlotTagLayout.cs:38` + InsetY 1 / PaddingX 3 | Map to steps or document as vanilla-locked |
| SP-03 | MED | §7.1; §9.4 "reference the metric, never the literal"; §14.1 step 6 | Hand-placed magic numbers in mod-side layout/draw; duplicated modal card layout | `UixMachineDialogLayout.cs:179-212`; `UixSettingsPanel.cs:162,175`; `SlotGridWindow.cs:236-237`; `UixSystemDialogs.cs:372`; `GuiScreenUixWorlds.cs:313,1945` (303 literal; also `WorldEditView.cs:123,572`; use `UixModsScreenLayout.MenuColumn`), `:425,456,496,509,536,543,1327,1358-1370,1383-1385,1416,1461,1494`; modal card `GuiScreenUixWorlds.cs:1323-1495` duplicated in `WorldEditView.cs:359-397`; `WorldsListElement.cs:166-178`; `WorldEditElements.cs:118-158,229-244,307-333,395,433-472,642-711`; `WorldEditModifyView.cs:118,135,146,222-231`; `WorldEditNewWorldView.cs:183,194,411-417`; `MainMenuScreen.cs:272`; `MainMenuLeftPatch.cs:364`; `LoadingScreenBuilder.cs:170`; `LoadingElements.cs:511,538`; literal 44 in `UixLoadingScreenLayout` / `UixPauseMenuLayout`. Controls: `UixAlert.cs:257` vs `UixToasts.cs:294` (3 vs 2 nudge); `UixAccordion.cs:276`; `UixTabs.cs:415-416,833`; `UixHotkeyInput.cs:392,415`; `UixColorPicker.cs:393,401,453`; `UixChoiceGrid.cs:355,364`; `UixMenuPanel.cs:282,335`; `UixTextEditors.cs:42` | Named consts in `*Layout` / `*Metrics`; shared `UixWorldsModalLayout.Card(...)` |
| SP-04 | LOW | §7.2 [D21] | Const paddings that ignore `spacing.base` (card uses `Spacing.Get(5)`, the rest don't) | `UixAlert.cs:20-21,340`; `UixToasts.cs:78-80`; `UixModal.cs:82-88`; `UixTooltip.cs:136-137`; `UixHotbarLayout.cs:99-100`; vs `UixCard.cs:154` | Migrate on touch to steps |
| SP-05 | MED | §7.5 [D17] (new check) | Modal widths outside 360/480/640; clamp not `viewport - 32`; height unbounded | `UixWorldsWindow.cs:347-348` (Form 460, Confirm 400); `GuiScreenUixWorlds.cs:1327` (`w - 24`), `:1458-1495` (no height clamp, right buttons can hit left); `UixBetterModsScreens.cs:27` (Confirm 560) | Use presets; clamp both axes |
| SP-06 | MED | §7.6 bullet 3 (DES-0012 c27) | Stats drawer re-places bounds with `Alignment = None` (does not reset `absMarginX/Y`) | `UixCharacterStatsDrawer.cs:457` (TODO-0240) | `UixBoundsPlacement.PlaceFixed` |

### Scaling / rebuild

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| SC-01 | MED | §9.3 tier C rebuild on resize/scale | Death screen bakes card width/offset from `FrameWidth` at compose; no rebuild on resize/scale. verify in-game | `UixDeathScreen.cs:73,83`; pattern `PauseMenuPatch.cs:243-275` | Size key + recompose |
| SC-02 | MED | §9.4 rebuild key | Worlds tab strip rebuilds only on composer/theme change, not size/scale (Worlds window off). verify in-game | `WorldsTabsPatch.cs:196`; pattern `GuiScreenUixWorlds.SizeChanged` `:1942-1948` | (w, h, scale, theme) key |
| SC-03 | MED | §9.2 units / no double scaling | **Status: fixed in wave 2 (2026-12-07), in-game check pending: inset `UixModCardLayout.DimInset` (2, playground `MODS_CARD.dimInset`) rounded per scale inside the snapped card rect; the card origin keeps vanilla's `(int)absX`.** Mods card dim inset `+2 / -4` render px, unscaled, `(int)` truncation: wrong at every scale != 1 | `ModsCardPatch.cs:454` | Scale + snap the inset |
| SC-04 | MED | §9.1 scale source MUST [D10] | **Status: fixed in wave 1 (2026-12-07), in-game check pending: `MainMenuUi.GuiScale` + `UixPixel.SafeScale`; single source `RuntimeEnv.GUIScale` everywhere (D10 revised 2026-12-07; `ClientSettings.GUIScale` only in the settings slider); the ~40 multiply-only raw `RuntimeEnv.GUIScale` reads now go through `UixElement.GuiScale` / `UixPixel.SafeScale` (wave 2, 2026-12-07); `UixSettingsWindow` keeps `builtScale > 0 ? builtScale : scale` (falls back to the current scale on purpose).** 41 copied `GUIScale > 0 ? : 1` ternaries; menu code mixes `RuntimeEnv.GUIScale` with `ClientSettings.GUIScale`; unguarded divisions | Menu on `RuntimeEnv`: `MainMenuOrnateButton.cs:73`, `ModsPaint.cs:21`, Worlds, Settings; unguarded: `MainMenuSettingsConfirm.cs:69-71,96`, `WorldsDrawing.cs:214`, `WorldsListElement.cs:165,318`, `WorldsPanels.cs:342,505,526`, `UixSelectorDialogs.cs:90`, `UixJsonDialogs.cs:77,86`, `UixTextDialogs.cs:429`, `UixMachineDialogs.cs:233` | `UixPixel.SafeScale` (in-game) + one `MainMenuUi.GuiScale` (menu) |
| SC-05 | LOW | §9.2 caches; P7 | Logo renderer rebakes a full-window texture (Filter.Best) per size step: ~29 MB Cairo work at 5120x1440; drag-resize stutter? verify in-game | `MainMenuOrnateButton.cs:228-235` (uncommitted) | Debounce or cap bake size |

### Typography, icons & text fit

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| TY-01 | HIGH | §3.6 MUST NOT (TODO-0020) | **Status: fixed in wave 4 (2026-12-07), in-game check pending: the banner font is `UixFonts.Create` with the heading weight (Alegreya Sans Bold) at vanilla's medium size, vanilla line box kept; playground `hudDiscovery` / `.uix-iface-hud-discovery__text` / `.mk-discovery__title` on the heading face.** Discovery banner uses `DecorativeFontFamily` (Lora) | `BetterUIX/Vanilla/HudReplacementPatch.cs:246` | Heading font (Alegreya Sans Bold) via `UixFonts.Create` |
| TY-02 | MED | §6 floors + exception table ("Worlds badges 11: deviation, raise to >= 12") | **Status: fixed in wave 4 (2026-12-07), in-game check pending: `WorldsBadge` text (Worlds + world edit) and the Worlds tab counts on the `xs` token (13); CSS badges / counts listed here on `--uix-text-xs`, auction stack count and mock-up caption 12 px; slot-tag price text 10 -> 12 (C# `UixSlotTagLayout.FontSize`, `inventory.js`, mock-up) after review.** Fonts below 12 (slot tag 10 is the only sanctioned one) | C#: `WorldsDrawing.cs:164` (`WorldsBadge.FontSize` 11, used by Worlds and world edit); `WorldsPanels.cs:128` tab count 11. CSS: `mainmenu-mods.css:85` (11); `mainmenu-worldedit.css:38,125` (11), `:73,113,161` (10); `mainmenu-worlds.css:25,94` (11); `controls.css:4023` (10 stack count); `mockups.css:281` (10) | >= 12 (xs 13 preferred) in C# and CSS together |
| TY-03 | MED | §6 floor: essential >= `sm` 15 [D5] | **Status: fixed in wave 4 (2026-12-07), in-game check pending: every listed site on `sm` (field helper / error + `HelperBlockHeight`, key caps, select chips, chips of both sizes, slider value tip, config section headings, firepit output (sm; vanilla's shrink for long output kept at xs 13 as a section 6 exception, lift from the shrunk font), trader notice + goods line height + purchase detail, barber cost note + its measure, Movable label); playground mirrors (`controls.css` field hint / error, slider tip, `chip--sm`, config section, title-bar label, hotkey cap, trade desc; `interfaces.js` label font, barber note, trader layout / notice).** Essential text at `xs` (13) | `UixTextFieldBase.cs:270` (field helper/error); `UixHotkeyInput.cs:325` (key caps); `UixSelect.cs:305` (selected chips); `UixBadges.cs:356`; `UixSlider.cs:236` (value tip); `UixConfigList.cs:57` (section headings); `UixMachineDialogs.cs:234` (firepit output); `UixTraderDialogs.cs:367,502`; `UixCharacterCreationDialog.cs:575`; `UixThemedDialogTitleBar.cs:82` (Movable label) | `sm` for errors/values; keep `xs` only for meta |
| TY-04 | MED | §6 "Font objects MUST come from `UixFonts.Create`" | **Status: fixed in wave 4 (2026-12-07), in-game check pending: new `MainMenuUi.Font` (`UixFonts.Create` on the menu theme with its game-font fallback per family) at every listed site; sizes unchanged (TY-05), so only the face changes. Kept on purpose: `LoadingGhostButton` base font (vanilla fallback drawing only), `ModManagerLayout.ButtonWidth` vanilla measure, the Mods card detail font's size / colour (BetterMods' choice, face now the theme's).** Mod-drawn menu text uses game fonts while sibling screens use theme fonts; runtime falls back only when family unresolves (contradicts `MainMenuOrnateButton.cs:24-25`). verify in-game (Alegreya on cold start) | `MainMenuOrnateButton.cs:61`; `MainMenuScreen.cs:270,353,617`; `MainMenuLeftPatch.cs:360,413,467`; `MainMenuCredits.cs:213`; `WorldsTabsPatch.cs:293`; `LoadingScreenBuilder.cs:59,61,107,139,142`; `LoadingElements.cs:714,774`; `GuiScreenUixWorlds.cs:1628`; `WorldEditModifyView.cs:101`; `WorldEditNewWorldView.cs:237,390`; `ModsCardPatch.cs:222`; `ModManagerLayout.cs:881`; `MainMenuUixRuntime.cs:285-297` (bar text stays GuiStyle Detail 14 per §6 exception) | `UixFonts.Create(theme.Typography, ...)` |
| TY-05 | LOW | §6 sizes MUST be tokens (table: menu/loading/pause/chat literals = deviation) | Literal font sizes | `MainMenuScreen.cs:270` (15); `UixTextDialogs.cs:101` (17); `WorldMapSidebarPatch.cs:386-387` (17); `LoadingElements.cs:705` (14); loading/pause 14/16/20/24; chat 16; CSS `mainmenu-bettermods.css:46,140` (15px), `controls.css:4064` (17px) | Nearest token on touch |
| TY-06 | MED | §6 text fit (one policy) [shrink part: D6] | **Status: partially fixed in wave 4 (2026-12-07), in-game check pending: one helper `UixTextFit` (`Truncate`, `Label`, `DisplayLabel` with `MaxShrink` 15 %, `TooltipFor`) + `UixChipLayout.ShareWidths`; `PauseText` shrinks <= 15 % (floor `sm`) then ellipsis + tooltip (60 % shrink gone); `ModsPaint.Ellipsis` is U+2026 and `Elide` uses the helper, its card / row / profile / group-label / status-bar sites show the full text on hover (`ModsTextTips`); cuts are text-element safe and give "" when not even the ellipsis fits; Worlds filter chips share the row instead of being dropped (never narrower than 1 unit), a fixed-width `UixChip` ellipsizes with a tooltip. Open: tooltips for `UixList` / `UixTable` / `UixSelect` / `WorldsFonts.Fit`, hotkey caps drop, button / label clip, slot-tag price, Worlds tabs 160, "Show" 60, credits clip, ornate label fit.** Silent truncation / overflow / non-standard fit | Library: ellipsis without tooltip `UixList.cs:206`, `UixTable.cs:189`, `UixSelect.cs:147`; caps dropped `UixHotkeyInput.cs:397-400`; no clip `UixButton.cs:188`, `UixLabel.cs:135`; slot tag price not truncated under currency icon `UixSlotTagLayout.cs:53-58`. Menu: tabs fixed 160 no ellipsis `WorldsTabsPatch.cs:293-300`, `WorldsPanels.cs:118,231-237`; filter chips silently dropped `GuiScreenUixWorlds.cs:502-505`; fixed 60 "Show" label `:456,496`; credits not clipped `MainMenuCredits.cs:205`; ornate label unfitted `MainMenuOrnateButton.cs:135`; `PauseText` shrinks to 60 % `PauseMenuElements.cs:103,139`; ASCII `"..."` `ModsPaint.cs:19,70`; `WorldsFonts.Fit`. verify in-game (non-English) | One helper: wrap body, `…` + tooltip for labels, shrink <= 15 % for display labels |
| TY-07 | LOW | §6 measurement (one method) [`+1`: D11] | Three measuring methods; no `ceil` after `/scale`; `+1` variant | `GetTextExtents`: `UixButton.cs:97`, `UixOrnateButton.cs:142`, `UixChatInput.cs:217`, `UixKeyHint.cs:35`, `TitleBarMovablePatch.cs:167,169`, `UixThemedDialogTitleBar.cs:323`, `UixSelectorDialogs.cs:90`, `UixJsonDialogs.cs:86`, `LegacyHudRestylePatch.cs:396,458`, `ModsPaint.cs:60`, `WorldsTabsPatch.cs:296`, `LoadingScreenBuilder.cs:163`, `ModManagerLayout.cs:881`, `ModsNoticeBanners.cs:79`; XAdvance `UixTextFields.cs:356`; no ceil `UixJsonDialogs.cs:77`, `UixTextDialogs.cs:429`, `UixCreativeToolDialogs.cs:775`, `UixMachineDialogs.cs:233`; `+1` `UixCreativeToolDialogs.cs:506,509,829`; menu text via vanilla `GenTextTexture(text, font)` (not the banned 3-arg form, but bypasses `UixTextTexture` slack) `MainMenuCredits.cs:200`, `MainMenuScreen.cs:355,619` | `ceil(UixTextTexture.Measure / scale)` |
| TY-08 | LOW | §6 / §7.4 ramp | Same role, different weight/size: item titles ButtonWeight vs alert/toast HeadingWeight; ornate hard-codes Bold; menu rows Sm vs select Base; `UixSelect` always Md | `UixAccordion.cs:117`, `UixList.cs:121`, `UixTabs.cs:150`, `UixConfigList.cs:51` vs `UixAlert.cs:107`, `UixToasts.cs:397`; `UixOrnateButton.cs:119`; `UixSelect.cs:115,143` | Pick per role |
| TY-09 | MED | §10.3 icon scale 12/14/16/18/20/24, strokes per R3 [Lg 19 -> 20: D19] (new check) | **Status: fixed in wave 4 (2026-12-07), in-game check pending: `UixIconScale` (scale constants, `Snap`, R3 `StrokePx` / `ViewBoxStroke`); `UixButton.IconSize` snapped (Lg 20); number-editor chevrons 12, slot-tag icon 12, Worlds badge glyph 12, pause status icon 16, loading error icon 24; strokes R3 in `UixIconTexture.Generate`, `WorldsGlyphCache`, `LoadingDraw.Icon`, BetterMods popup title icon; playground `ICON_SCALE` / `iconViewBoxStroke` in `icon()`, button icons 14 / 16 / 20. Firepit flame 28 kept as gauge art (§10.3 deviation note).** Icon sizes off the scale; fixed 2.0 strokes in a /24 view box (1.33 px at 16) | `UixButton.cs:85` (`MathF.Round(font * .95)` = 19, banker's); `UixNumberEditor.cs:30` (10); `UixSlotTagLayout.cs:35` (10); `WorldsDrawing.cs:166` (GlyphSize 11); `UixPauseMenuBuilder.cs:45` (15); `LoadingElements.cs:351` (26); `UixMachineDialogLayout.cs:124` (flame 28; art?); strokes `WorldsDrawing.cs:102-106`, `LoadingElements.cs:79-82`, `BetterModsPopups.cs:797-800`, `Core/UixIcon.cs:232-246` | Snap sizes to the scale; stroke `UixPixel.Line(2, size/24 * scale)` |
| TY-10 | LOW | §6 exception table (ornate labels) [D25] (guide update) | Ornate Sm label 13 is below the essential floor `sm` 15 (Md 17 / Lg 21 are allowed art metrics under D25); deviation wherever ornate Sm carries an essential action. No shipped menu/loading/pause use found (they use ornate Md 44); reachable through `UixOrnateButton` at `UixButtonSize.Sm` | `BetterUIX.Controls/Controls/UixOrnateButtonStyles.cs:56` (`Metrics(Sm)` font 13); mirror `playground/css/controls.css` ornate Sm | Essential actions use ornate Md+; or raise Sm label to 15 and mirror |

### Colour / contrast / hue reservations

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| CO-01 | MED | §4.1 danger reservation; §10.7 neutral hover [D8] | **Status: fixed in wave 3 (2026-12-07), in-game check pending: one recipe `button.close` (`UixCloseButtonStyles`: neutral hover, muted icon, pressed darken) used by alert, toast, modal, tier C title bar, Worlds shell, greeting (`mainmenu.greeting.close` defaults to it), mod manager, BetterMods header close; playground mirrors (`CLOSE_BUTTON`, `closeButtonRect`).** Close buttons tint to `danger` on hover | `UixThemedDialogTitleBar.cs:433`; `UixMainMenu.cs:651` (`mainmenu.greeting.close`); `WorldsPanels.cs:201` | `surface-raised` fill + `text` icon (shared recipe, see ST-03) |
| CO-02 | LOW | §4.1 category hues (listed known deviation) | Nutrition categories borrow `danger` / `focus-ring`; discovery banner tinted `warning` (not a caution) | `UixNutritionBar.cs:227-231`; `UixHudRestyle.cs:778` | Non-semantic category tokens (TODO-0224 family) |
| CO-03 | MED | §4.3 (danger/surface 3.12 on ash-blood = large/UI only); §4.2 | Disconnected counter: `danger` text at `sm` | `UixSystemDialogs.cs:316` | `on-danger` chip or `text` + danger icon |
| CO-04 | MED | §4.4 formula [D7] | Opacity-only disabled fails: ghost / `nav.item` `text-muted` at .5 = 2.59:1; filled at .5 = 1.65:1; card .6 deviates. verify in-game (Tokens contrast badges) | `UixSelectionStyles.cs:285-287`; `UixButtonStyles.cs:150,180`; toggle description `UixToggle.cs:250` | Neutral disabled recipe; ghost `text-muted` >= .6 |
| CO-05 | LOW | §4.1 teal = temporal; §5.2 | Literal teal/blue/red hues and pulsing glow in proposals; showcase demo colours | `playground/js/views/mockups/proposals.js:255-257,279-283`; `OrnateButtonsView.cs:30` (#1d4f4f), `ornate.js:56`; `DataView.cs:186` (#6366f1); `controls.css:3455` map water | Tokens; temporal waits for TODO-0224 |
| CO-06 | MED | §4.1 `danger` reservation (listed known deviation) (guide update) | Registered `badge.count` fills with `danger` + `on-danger` text for a plain count; the nav count pill already uses the neutral count look (§10.1) | `BetterUIX.Controls/Controls/UixFeedbackStyles.cs:157` (`UixBadgeVariant.Count`); `UixBadges.cs:166,216`; public entry `UixComposerExtensions.Feedback.cs:108-110`; mod manager reuses `badge.*` | Move `badge.count` default to the neutral count look (`UixNavigationStyles.Count*`); update `UixFeedbackStylesTests.cs:178` |

### Style classes & exporter coverage

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| CL-01 | HIGH | CLAUDE.md named-class rule; §3.1; §5.1; §14.1 step 4; §13.2 | **Status: library part fixed in wave 3 (2026-12-07), in-game check pending: registered `tooltip`, `toast`, `progress.track`, `progress.bar.{tone}`, `skeleton`, `skeleton.shimmer`, `divider`, `popover`, `menu`, `menu.context`, `tabs.track`, `tabs.thumb`, `tabs.indicator`, `modal.scrim` (draw code resolves them; multi-select chips resolve `chip`, scroll-view thumbs `scrollbar.*`); mod side: gauge parts, resize grip, signal bars, close hover (see CL-03, CO-01). Open: error toast, discovery, TODO-0178 set (`UixHudRestyle`, `UixLegacyRestyle`, `UixFlatListLayout`, `UixHotbarLayout`), drawer toggle, map-sidebar checkbox (ST-04), accordion frame, stepper, slider range, hotkey caps, menu-row highlight.** Looks drawn from tokens with no registered class (not overridable by style JSON) | Mod side (listed in §13.2 "Not registered yet"): error toast `UixHudRestyle.cs:711-724`; discovery `:773-786`; gauge parts `UixMachineGaugeElements.cs:194,207,226-238,317,344,350-362`; drawer toggle `UixCharacterStatsDrawer.cs:484,547-557` (declares nav, ignores it); map-sidebar checkbox `WorldMapSidebarPatch.cs:766-779`; resize grip `SlotGridWindow.cs:319`; close hover `UixThemedDialogTitleBar.cs:433`; signal bars `UixSystemDialogs.cs:328`; TODO-0178 set `UixHudRestyle.cs:31,312,487,593`, `UixLegacyRestyle.cs:114`, `UixFlatListLayout.cs:69`, `UixHotbarLayout.cs:393`. Library (now listed in §13.2 "Library looks drawn through helper methods"; code unchanged): `UixFeedbackStyles.cs:216-271` (Tooltip, Toast, ProgressTrack/Bar, Skeleton, Shimmer, Divider; used `UixTooltip.cs:241`, `UixToasts.cs:289`, `UixProgress.cs:79-81,175,275-284`, `UixTable.cs:474-478`, `UixModal.cs:250`); `UixSelectionStyles.cs:108-181` (Popover, StaticMenu, RaisedSurface, Chip, ContextArea; `UixPopupElement.cs:363`, `UixMenus.cs:274,447`, `UixSelect.cs:445`); tabs track/thumb/underline `UixTabs.cs:470-517,847-852`; accordion frame `UixAccordion.cs:305-351`; stepper `UixPagination.cs:496-548`; slider parts `UixSlider.cs:434-509`; hotkey caps/capture/dot `UixHotkeyInput.cs:360-419`; modal backdrop `UixModal.cs:637` | Classes `tooltip`, `toast`, `progress.track`, `progress.bar.{tone}`, `skeleton`, `popover`, `menu`, `menu.item`, `tabs.*`, `slider.range`, `scrollview.*`, `modal.scrim`, plus the mod-side ones; extend TODO-0178 |
| CL-02 | HIGH | §3.1 colour literals banned; CLAUDE.md; §10.1 focus via `UixFocusRing` | **Status: fixed in wave 3 (2026-12-07), in-game check pending: `bettermods.dropdown.highlight` (dropdown hover), `bettermods.input.focus` (focus ring width `UixFocusRing.Width` 2 + primary wash), `bettermods.highlight` (GuiStyle `DialogHighlightColor` / `ActiveButtonTextColor`) registered in `UixBetterModsStyles`; playground parts strip + `BM_STYLE` keys.** BetterMods draw code: literal `(1,1,1,.06)`; inline focus ring (1.5 px, `Primary * .06`); writes `Primary.Lighten(.3)` / `Primary * .25` into GuiStyle statics | `ModsScreen/BetterModsControls.cs:342`; `BetterModsPopups.cs:715-716,864`; `BetterModsBrowser.cs:174-175` | `bettermods.dropdown.highlight`, `bettermods.input.focus` (or reuse `dropdown.option`); `UixFocusRing`; register in `UixBetterModsStyles` |
| CL-03 | MED | CLAUDE.md; §5.1 | **Status: fixed in wave 3 (2026-12-07), in-game check pending: `worlds.tab.count`, `worlds.modal.error`, `mods.card.dim` (playground veil replaces the opacity dim), `gauge.flame` / `gauge.fuel` / `gauge.liquid(.level/.empty)`, `window.grip`, `system.signal(.lit)` (`UixWindowPartStyles`). Open: Worlds detail glyph at .8 of its text colour (`WorldsListElement`).** New looks as token x literal alpha (no class) | `WorldsPanels.cs:241-245` (count pill), `:587`; `WorldsListElement.cs:483,500,507,556`; `ModsCardPatch.cs:303,308,452-454`; `SlotGridWindow.cs:319` (.55); `UixMachineGaugeElements.cs:228,317,354`; `UixSystemDialogs.cs:328` (.35); CSS `mainmenu-worlds.css:181` | `worlds.tab.count`, `worlds.modal.error`, `mods.card.dim`, gauge classes |
| CL-04 | MED | §13.2 overrides; MODDER-API | **Status: fixed in wave 3 (2026-12-07), in-game check pending: `label.muted` / `label.danger` registered; `UixLabel` tone selects the class and draws `visual.TextColor`; alert title and accordion titles draw their class text colour; alert / panel bodies and toggle descriptions resolve `label.muted`.** Controls ignore their own class `TextColor` (exported text overrides do nothing) | `UixAlert.cs:259-262,430`; `UixLabel.cs:146-151` (no `label.muted` / `label.danger`); `UixToggle.cs:250`; `UixAccordion.cs:349` | Read `visual.TextColor`; add variant classes |
| CL-05 | LOW | MODDER-API `StyleClass` | On nav-class composites (Tabs, List, Table, Accordion, pickers, Progress) `StyleClass` changes only text colour + disabled opacity; `docs/MODDER-API.md:160-177` silent | `UixElement.StyleClass` | Document or resolve with CL-01 |
| CL-06 | HIGH | §14.1 steps 1/3; §14.3 fix the tool | **Status: fixed in wave 3 (2026-12-07), in-game check pending: `pickableIn()` returns the first ancestor-or-self that names `data-uix-style` (BEM element and non-uix nodes included) before the BEM-block test; dev-runner cases `style-roundtrip.js` `PICK_CASES` / `pickCases()` (printed and failing the run in `style-roundtrip.mjs`).** `pickable()` returns the nearest node with a non-`__` `uix-` class and skips nodes whose classes are all BEM elements, even when they carry `data-uix-style` -> parent exported as `custom.*` or wrong class | `playground/js/style-export.js:1232-1240`; unreachable: `inventory.js:53` (`slot.tinted`), `views/interfaces.js:221,305-306,551` (`scrollbar.*`), `:2123-2141` (`dropdown.*`, `checkbox`, `slider.*`), `:1664,1669,1753,1760` (`mainmenu.footer/bar/greeting/greeting.close`), `mainmenu-mods.js:286` (`mods.profiletab.applied`) | Return first ancestor-or-self with `data-uix-style` before the BEM test; golden/dev-runner case |
| CL-07 | MED | §14.2 registered classes | **Status: fixed in wave 3 (2026-12-07), in-game check pending: remapped `dialog` -> `bettermods.popup` (BetterMods) / `card.raised` (Worlds, world edit modals), `window` -> `bettermods.popup` / `card`, `select` wrappers dropped (the trigger carries `dropdown` via `select({ styleClass })`), `alert` -> `alert.info`.** `data-uix-style` values not registered in C#: `dialog`, `window`, `select`, `alert` | `views/mainmenu-bettermods.js:207,294,332,337,367,389,432,448`; `mainmenu-worldedit.js:306,496,610`; `mainmenu-worlds.js:447,568` | Map to `card.raised` / `panel` / `dropdown` / `alert.info` or register |
| CL-08 | MED | §14.1 step 1; §14.2 | **Status: fixed in wave 3 (2026-12-07), in-game check pending: `_html.js` tags buttons (`button.{variant}`, icon-only ghost x = `button.close`), field label / hint / error, select triggers, checkbox / radio / switch (state-synced), number / search groups, steppers; widgets tag slider thumb, chips (state-synced), popovers, tooltip, toast, modal scrim, tab indicator / thumb, segmented thumb; `ornate.js` tags `button.ornate.{palette}`; `widgets/index.js` `STYLE_TAG_RULES` tags badges, alerts / callouts, progress, skeleton, panels, cards, static menus, tabs (vertical items `nav.item(.selected)`). Not tagged: gradient card and the modal panel (no class of their own), `nutrition.tooltip` (no core demo).** Core views and widgets carry zero `data-uix-style` -> exports fall back to `custom.*`; never tagged anywhere: `button.secondary`, `button.ornate.{quests,inventory,map,spells}`, `card`, `input.invalid`, `radio(.checked)`, `badge.{primary,outline,warning,danger,count}`, `alert.{info,danger}`, `callout.*`, `nutrition.tooltip` | `playground/js/views/{buttons,cards,data,feedback,forms,navigation,overlays,selection,ornate}.js`, `views/_html.js`, `widgets/*.js` (0 hits each); fallback `style-export.js:1212-1222` | Tag demo elements in `_html.js` / widgets |
| CL-09 | LOW | §14.3 exporter limits; TODO-0225 | Looks the exporter drops (inset-shadow indicators, `filter: brightness`, spread shadow); goldens cover only `button.*` / `card*`, no `ash-blood` set | `controls.css:4246,4157,4177`; `mainmenu-mods.css:32`; `mainmenu-worldedit.css:27`; `mainmenu-worlds.css:75`; `BetterUIX.Tests/Fixtures/StyleExport/manifest.json:11-281` | Exporter TODOs (TODO-0183..0201) + goldens |
| CL-10 | MED | §10.4 one set, classes `scrollbar.*` [widths: D13] (partly new check) | **Status: fixed in wave 3 (2026-12-07), in-game check pending: `UixScrollView` (track + thumb) and `UixMenuPanel` (compact thumb, named `UixMenuMetrics.ScrollbarInset` 2) resolve `scrollbar.*`; lanes named `UixScrollbarStyles.FullLane` 14 / `CompactLane` 10 and referenced by the 7 tier C layouts, chat and `UixVanillaControlLayout`; loading gutter 16 -> 12 (C# + `LOADING` mirror). Not changed: BetterMods gutters 40 / 26 mirror BetterMods' own constants (pinned by `UixBetterModsScreensTests.NumericPins`; BetterUIX repaints without moving), needs a BetterMods-side change or a recorded exception.** Three scrollbar looks and extra widths/gutters (lane widths 14 / 10 dropped as compliant under D24, see "Dropped / resolved") | Inline colours/widths `UixScrollView.cs:198-208` (`Border * .25`, `Lighten(.18)`); `UixMenuPanel.cs:281-283` (4 + magic 2); only `UixScrollbar.cs:101-104` uses `UixScrollbarStyles` (§10.4 known deviation). Gutter deviations (§10.4 lists them): BetterMods gutter 40 / 26 `UixBetterModsScreens.cs:24,70`; loading gutter 16 `UixLoadingScreen.cs:85` | Route all through `UixScrollbarStyles`; keep 14 / 10 as named lanes (D24); BetterMods and loading gutters to 12 |
| CL-11 | LOW | §3.1 colour literals only in palettes (listed known deviation) (guide update) | `UixOrnament.PanelEdgeColor` (black at .55) is a literal applied while building the ornate panel layer, outside `UixOrnatePalette`, not overridable by style JSON | `BetterUIX.Controls/Controls/UixOrnateButtonStyles.cs:205` (declared), `:295` (used as `BorderColor`) | Move into `UixOrnatePalette` on touch |

### States / focus / keyboard / hit targets

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| ST-01 | MED | §10.1 Pressed: Active MUST differ from Hover | No visible pressed state | Press tracked only for activation: `UixTabs.cs:674,785-794`; `UixAccordion.cs:41,219-232`; `UixList.cs:280`; `UixChoiceGrid.cs:249`; `UixIconPicker.cs:251`; table/menu-panel rows. Active = Hover classes: `UixFormStyles.cs:199,224,241,269`; chip `UixFeedbackStyles.cs:181`. Drawer toggle `UixCharacterStatsDrawer.cs:547-557`; Worlds tabs `WorldsTabsPatch.cs:138-186,271` | Darken + `OffsetY` +1, elevation 0 |
| ST-02 | MED | §10.1 Cairo-baked controls MUST bake focus-visible; §10.2 keyboard | Mouse-only / no focus ring | `MainMenuOrnateButton.cs:89-92,166` (4 states, no focus; playground has one `controls.css:655-669`); greeting close `MainMenuScreen.cs:412-560`; Worlds tab strip `WorldsTabsPatch.cs:138-186`; map-sidebar rows `WorldMapSidebarPatch.cs:637-649`. verify in-game (vanilla menu Tab focus) | 5th baked texture from `UixFocusRing`; Enter/Space; arrows on tabs |
| ST-03 | MED | §7.4 hit targets [D4] | **Status: close part and drawer toggle fixed in wave 3 (2026-12-07), in-game check pending: compact close 20 drawn, hit >= 24 by slop (title bar ring around vanilla's 17 rect, Worlds, greeting `IsPositionInside`, mod manager 20 + `HitSlop` 2), title bar stays 26 (user decision 2026-12-07); `UixElement.HitSlop` (D27); stats-drawer toggle 14 wide hits 24 through outward-only slop 10 (`ToggleHitSlop` 10, `ToggleHitRect`: away from the host, never over its content). Open: version trigger 22, swatch 22, mods detail buttons 26 (interactivity / role to confirm), `MainMenuOrnateButton` fractional `PointInside`, number-editor step halves (vanilla-locked).** Hit below minimum (close 28, compact 24, primary 36); D27 sub-24 fixed parts dropped, see "Dropped / resolved" | Close: greeting 20 `UixMainMenu.cs:470`; mod manager 22 `UixModManagerLayout.cs:64`; title-bar icon 14 `UixThemedDialogTitleBar.cs:192` (hit vanilla, verify in-game; 28 vs 26 px bar is an open point, STYLE-GUIDE §10.7). Compact: drawer toggle 14 wide `UixCoreWindowLayout.cs:461`; version trigger 22 `UixModManagerLayout.cs:435` (if interactive); swatch 22 `UixDataStyles.cs:45` (verify). Primary: mods detail buttons 26 `UixModsScreenLayout.cs:50` (if primary). Hit vs draw: `MainMenuOrnateButton` fractional `PointInside` vs rounded draw (<= 0.5 px); offset not followed (PX-10). Vanilla-locked: number-editor step halves 17 wide `UixNumberEditor.cs:26` | Slop or larger parts; hit = snapped draw rect |
| ST-04 | MED | §4.2 (not `border` alone); §10.1; §13.2 | Map-sidebar checkbox re-implemented instead of `checkbox` / `checkbox.checked`; unchecked state is `border` only (~1.8:1); hover-only rows | `WorldMapSidebarPatch.cs:766-779,637-649` | Use the classes + focus |
| ST-05 | LOW | §10.1 Focus [D23] | Focus geometry: inset for tabs/segmented/accordion is now sanctioned; accordion ring radius 0 inside a rounded box | `UixAccordion.cs:276-277` | Follow container radius |
| ST-06 | LOW | §10.5 (listed deviations) | Tooltips bypass `UixTooltip` | `UixHotbarHud.cs:372-404` (stability); `NutritionBarPatch.cs:140` | Port to `UixTooltipPresenter` |

### Motion

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| MO-01 | MED | §12 continuous-motion exceptions MUST stop when `motion.enabled = false`; §3.7 [breathe ban: D15] | Nothing outside `UixMotion.Seconds` reads `Enabled` (`UixTheme.cs:237-244`); spinner, indeterminate bar, shimmer keep animating; hotkey "breathe" pulse never stops | `UixProgress.cs:84,201,282`; `UixHotkeyInput.cs:358-371`; `UixHotbarLayout`, `UixMachineDialogLayout` (no check) | One gate on `UixMotion`; static off-states per §12 table; static capture state |
| MO-02 | LOW | §12 literal seconds; §5.2 | Literal durations (listed deviations) and playground infinite animations outside the motion-off overrides; mod-drawn caret blink is now a §12 exception (`UixCaret.HalfPeriod`), its steady off-state is unverified | `UixHotbarLayout.cs:103-104`; `UixMachineDialogLayout.cs:315`; `UixTextEditors.cs:18` (caret .53: allowed, verify off-state); `controls.css:3903-3905` (breathe), `mockups.css:393` (`mk-statbar-flash`), overrides `controls.css:3849-3862`; `proposals.js` pulse | Tokens; caret steady when `motion.enabled = false` |

### Layering / z (new check)

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| LZ-01 | MED | §11 "literal z in draw calls is banned"; named constants only; §11 deviation rows: Modal scrim 40, HUD / menu base 50, HUD overlays 59-99, Screen tooltips 300 (slider bubble), Top HUD tooltips 1000-2000 | Literal z in draw calls. The guide now lists every value below as a named deviation in its §11 row (bands exist; the code still uses literals); the slider bubble 300 still collides with the screen-tooltip band | `UixMachineGaugeElements.cs:164,167,170,345,354,362` (50); `HudReplacementPatch.cs:102` (99), `:223-224` (59); `LegacyHudRestylePatch.cs:237,240` (1000 / 1000.5); `UixModal.cs:637` and `MainMenuSettingsConfirm.cs:187` (scrim 40); `UixSliderControl.cs:196` (value bubble 300 = screen-tooltip band); Mods 50 literals `ModsCardPatch.cs:411,420,454,482,483`, `ModsCardPatch.Rows.cs:223,238,262`, `ModsScreenPatch.cs:501`, `ModManagerLayout.cs:727,731`, `ModManagerElements.cs:130-141,341`; default `z = 50f` `Core/UixIcon.cs:316` | `composer.zDepth` + named offsets; one named const per §11 band (scrim 40, HUD base 50, discovery 59, error toast 99, tooltip card 1000); slider bubble into the popup band |
| LZ-02 | LOW | §11 table (Slot tags row: deviation); §0 registry rule | Named z constants are now all in §11 (Dropdown list 310, Main-menu buttons 30, HUD / menu base 50); remaining code deviation per the §11 Slot tags row: `TagZ` 250 is absolute, not owner + 250 like the popup band | `UixSlotGridRenderer.cs:153` (TagZ 250); now-listed consts (no code change needed): `UixDropDown.cs:243` (ListZ 310), `MainMenuOrnateButton.cs:216` (HomeZ 30), `MainMenuCredits.cs:97` (50), `NutritionBarPatch.cs:38` (50), `UixHotbarHud.cs:40` (PanelZ 50) | Make `TagZ` owner-relative |

### Playground sync & tooling

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| PG-01 | MED | CLAUDE.md mirrors; §6 exception ("playground MUST match") | Drift outside synced blocks: bar text 13 vs C# 14; greeting 14 vs C# 15 (lh 1.1); bar border `max(1, s)` vs C# rounded; world-edit badges 10 px / 17 tall / pad 5 vs C# `WorldsBadge` 11 / 18 / 6 (new) | `views/interfaces.js:1669,1760,1761`; `mainmenu-worlds.js:605`; `mainmenu-loading.js:181`; `mainmenu-mods.js:326`; `mainmenu-bettermods.js:259`; `mainmenu-worldedit.css:73,113,161`; C# `MainMenuScreen.cs:270,353,606,617`, `MainMenuLeftPatch.cs:441`, `WorldsDrawing.cs:163-165` | C# consts -> exported blocks -> sync rows |
| PG-02 | MED | §14.1 step 7 (private consts a mock mirrors MUST be public + synced) | Private unmirrored consts; playground repeats literals | `LoadingElements.cs:348,351,705`; `LoadingScreenBuilder.cs:32-34`; `WorldsDrawing.cs:163-167`; `WorldsPanels.cs:38-39,303-305`; `GuiScreenUixWorlds.cs:53-60` + `WorldEditNewWorldView.cs:36-38` (dup tooltip padding); `WorldsListElement.cs:60-65`; `UixHotbarHud.cs:45` (PopupMaxWidth 400); `UixTooltip.cs:136-137`; JS `mainmenu-loading.js:154,165` | Public consts in `*Layout` / `*Styles`; mirror |
| PG-03 | MED | CLAUDE.md; §14.1 step 7 | No sync for core control metrics (comments cite `controls.css`, no mirror, no drift guard) | `UixButtonStyles.Metrics`, `UixMenuMetrics`, `UixNavigationStyles`, `UixFeedbackStyles`, `UixDataMetrics`, rest of `UixFormMetrics`, `UixAlertLayout`, `UixToastMetrics`, `UixModalLayout`; existing rows `InterfacesPlaygroundJsSyncTests.cs:166-213` | Export blocks + rows (testcase) |
| PG-04 | MED | §13.4 sync tests; §14.2 const blocks | Guard gaps: no `AssertNoUnsyncedBlocks` for `inventory.js`, `ornate.js`, `style-export.js`; guard regex only `= {` (`MainMenuPlaygroundJsSyncTests.cs:145`), arrays/scalars skipped; JS function ports untested except `tooltipPlace` (`:195-233`); ports duplicate literals (`mainmenu-mods-consts.js:231`; `mainmenu-bettermods-consts.js:316-317,404`); no JS test runner; untested-but-matching mirrors (`ORNATE_ELEVATION` `ornate.js:28`, `NUTRITION_CATEGORIES` `interfaces.js:1023`, `SLOT_TINTED_CLASS` `inventory.js:182`) | `BetterUIX.Tests/Theme/*PlaygroundJsSyncTests.cs` | Extend guards (testcase) |
| PG-05 | LOW | §14.2 pixel parity | **Status: fixed in wave 2 (2026-12-07): `I.at()` snaps edges to whole units, centring offsets `round(-50%, 1px)` / fixed-size `round(50% - h/2, 1px)`, BetterMods editor floor-centred, menu mock strokes via `line()`; open: `50%` anchors of variable-size boxes (STYLE-GUIDE §8.3).** `I.at()` doesn't round; sub-pixel `translate(-50%)` / `scale()` on text; unrounded strokes in menu mocks | `playground/js/interfaces.js:515`; `mainmenu-bettermods.js:337`; `mainmenu-bettermods.css:34,80`; `controls.css:1145,1179,3122,3459-3464,4180,4207`; `mainmenu-settings.css:34`; `mainmenu-mods.css:105`; `mainmenu-loading.css:55`; `views/interfaces.js:1670,1696,1698,1757,1761` | Round in `I.at()`; port `UixPixel` to JS |
| PG-06 | LOW | §14.2 tokens in CSS; §3.3 | `999px` radii; ~319 raw px vs ~189 token uses; odd px; `SPACE_STEPS` 0.5/1.5/2.5 fractional for odd bases; inconsistent stylesheet loading; theme-less measuring font; stale comments | `controls.css:3456,4168,4173,4229`; `mainmenu-settings.css:43`; odd px `controls.css:385,1234,1518,1855,4029,4076,4137,4153,4180`, `mainmenu-bettermods.css:24,45,63,127,173`, `mainmenu-mods.css:86,88`, `mainmenu-worldedit.css:73,111,113,122`; `theme.js:413`; `index.html:11`; `dev/style-roundtrip.html:13-15`; `mainmenu-mods.js:171`; stale: `controls.css:7`, `README.md:74`, `forms.js:93`, `buttons.js:102`, `ingame-pause.css:2`, `mainmenu-loading.css:2`, `mainmenu-worldedit.js:2`, `mainmenu-bettermods-consts.js:5`, `mainmenu-worlds-consts.js:6,146,304,385` | Hygiene pass |
| PG-07 | LOW | info | Playground-only (by design): mockups, boss bars/tutorial HUD, mm-a/mm-b, b7-activity, `fantasy-buttons.html`; JS-only `BROWSER_FACETS`/`BROWSER_SORTS`/`fitCardButtons` (`mainmenu-bettermods-consts.js:359-411`, `mainmenu-mods-consts.js:355`); `VIEWS` order test checks only Interfaces | — | Confirm intent |

### Config keys / registry / docs

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| CF-01 | MED | CLAUDE.md own key per replacement; §14.1 step 5 [D12] | New/Modify/Customize world edit has no key (gated on `ReplaceMainMenuWorlds`) | `MainMenuWorldEditFeature.cs:192-194`; `MainMenuHost.cs:55-65` | `ReplaceMainMenuWorldEdit` (default true) + JSON lists |
| CF-02 | LOW | §14.1 step 5 "every independently patched piece" | Shared keys: creature contents under `ReplaceContainerDialog`; spawner under `ReplaceCreativeToolDialogs`; map size/sidebar/prospecting under `ReplaceWorldMapFrame` | `VanillaUiHost.cs:59-63,82-91,197` | Split keys (additive) |
| CF-03 | resolved in guide 2026-12-06 (not counted) | §0 registry; §13 | Closed: §11 now lists the z constants and literal-z deviations, §12 the caret / spinner periods, §13.2 the unregistered library helper looks. Original finding: guide gaps: §13.2 "not registered yet" omits the library helper looks (CL-01 library list); §11 omits LZ-02 bands and z 40; §12 omits mod caret blink | `docs/STYLE-GUIDE.md` §11, §12, §13.2 | Doc update with the fixes |
| CF-04 | LOW | §16 one helper per concern | Duplicate helpers: `RoundedRect` x4 (`LegacyRestyle.cs:138`, `UixDataDrawing.cs:81`, `UixKeyHint.cs:151`, `UixCairo.RoundedRect`); `FillVisual` x2 (PX-02); `RoundHalfUp` x3 (PX-05); truncation x3 (TY-06); scrollbar looks x3 (CL-10); count-badge pad 5 vs tab count pad 6, chip remove 16 vs 18, `IconSize` 16 twice, `ChipPaddingLeft` dup (`UixFeedbackStyles.cs:48`, `UixSelectionStyles.cs:214`) | as listed | Consolidate with the owning finding |
| CF-05 | LOW | hygiene | Dead/odd: `MetaTextAlpha = 1f` no-op `UixLoadingScreen.cs:417`; "OWNED BY THE SETTINGS AGENT" comment in `UixMainMenuSettingsStyles`; API asymmetry `DismissGroup`/`DismissAllFrom` void vs `DismissToast` bool + bus `dismissed` (`Api/BetterUixApi.cs:84-98`, `MODDER-API.md:121`); `MainMenuLogo.FallbackAspect` 2000/1022 untested vs shipped PNG (`MainMenuLogo.cs:28`, uncommitted) | as listed | Clean up / test |

### Localisation

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| LO-01 | MED | §6 strings via `en.json` | **Status: fixed in wave 4 (2026-12-07), in-game check pending: `UixStrings.Text(key, default)` + `controls--block` in `en.json` (`controls-modal-close`, `-modal-close-hint`, `-select-placeholder`, `-hotkey-prompt`, `-iconpicker-filter`, `-stepper-next` / `-finish` / `-restart`); English values identical to the old literals except the hotkey prompt, now "Press a key…" (U+2026, D6); texts re-read at compose / sync, not cached at construction; `UixStepperLogic.NextLabelKey` keeps `NextLabel` pure.** Library hard-codes English (reaches modder-API modals); `"Press a key..."` also ASCII ellipsis | `UixModal.cs:334` ("Close"/"Esc"); `UixSelect.cs:43,230` ("Select…"); `UixHotkeyInput.cs:94`; `UixComposerExtensions.Data.cs:107` ("Filter icons…"); `UixNavigationLogic.cs:435` (Next/Finish/Restart) | Lang keys with English default |
| LO-02 | LOW | §6 strings | Mod-side English literals (vanilla also hard-codes some) | `UixCreativeToolDialogs.cs:156,408,622-672`; `UixSpawnerDialog.cs:63-75`; `UixSystemDialogs.cs:81`; `GuiScreenUixWorlds.cs:1359` placeholder (acceptable) | Lang keys |

### Showcase coverage

| ID | Sev | Rule | Finding | Call sites | Fix |
|---|---|---|---|---|---|
| SH-01 | MED | §14.1 step 8 ("the pause menu is in-game and needs a demo") | Pause menu has no showcase demo (only the toggle) | `BetterUIX/Showcase/Views/InventoryView.cs:209` | Demo from `UixPauseMenuBuilder` |
| SH-02 | LOW | §14.1 step 8 | Missing demos: `UixHudPanel`, `UixTextButton`, `UixItemSlotGridExcl`; `UixSkillItemGrid` only indirect (`InterfacesView.CreativeTools.cs:98-110`); `UixScrollView` no demo in showcase or playground | `BetterUIX/Showcase/Views/` | Add demos |
| SH-03 | LOW | §7.1 | Showcase views own off-grid gaps (20/18/16/14, 10, 6, 26) | `ButtonsView.cs:15-17`; `FormsView.cs:19-30`; `InterfacesView.cs:30-31`; `DataView.cs:18-19`; `FeedbackView.cs:34-38`; `InventoryView.cs:23-24` | Shared showcase spacing consts |

## Dropped / resolved (no longer a violation or no longer reproduces)

| Source finding | Status | Why |
|---|---|---|
| Controls H3 / playground M3: slot-tag font 10 (`UixSlotTagLayout.cs:32`, `inventory.js:120`) | Resolved by guide | §6 exception table allows 10 for the slot tag; the untruncated-price part is kept in TY-06 (downgraded HIGH -> MED) |
| Main-menu L8: absolute screen coords instead of `EnumDialogArea` | Resolved by guide | §9.4 sanctions it (D9); residual rounding/rebuild in PX-08, SC-02 |
| Main-menu L4: credit names/headings pure white | Resolved by guide | §3.2 fixed palettes |
| Main-menu M11, playground M6, controls L9: §9.2 registry / landmarks stale (`scrollbar.*`, `worldedit.*`, `bettermods.*`, `mmsettings`, `MainMenuPlaygroundJsSyncTests`, `mainmenu-worldedit.js`, `UixPixelAlpha`, PNG premultiply) | Resolved by rewrite | Present in §13.2, §13.4, §13.5, §13.6, §5.4; residual guide gaps were CF-03 (now resolved, below) |
| CF-03: guide gaps (§11 z constants, §12 caret / spinner periods, §13.2 unregistered helper looks) | Resolved in guide 2026-12-06 | Guide update added them; the code findings stay (LZ-01, LZ-02, MO-02, CL-01) |
| Controls L7: Ash & Blood radii 3/4/7 vs "multiples of 2" | Resolved by guide | §3.4 allows odd radii as tokens |
| In-game L11 (naming part): `ShowNutritionBar` / `MergeEnvironmentPanel` verbs | Resolved by guide | §14.1 step 5 (D12); granularity kept as CF-02 |
| Allowed odd consts: `CalloutAccentWidth` 3, `RadioDotInset` 3, `CountBadgePaddingX` 5, ornate Sm 33 / Lg 55 | Resolved by guide | §7.1 allowed list |
| Mod manager header controls 28 (`UixModManagerLayout.cs:41`) | Resolved by guide | >= 24 compact minimum (§7.4) |
| Controls L5 / in-game: inset focus rings on tabs/segmented | Resolved by guide | D23; only the accordion radius remains (ST-05) |
| `UixMainMenuSettingsStyles` registers nothing | Resolved by guide | §13.2 records "none yet"; comment kept in CF-05 |
| SH-04 (was main-menu L7): main-menu screens have no showcase demo | Dropped 2026-12-06: approved D16 | Exception approved and DES-0012 updated: main-menu screens need a playground section + sync rows + an in-game menu check instead (STYLE-GUIDE §14.1 step 8) |
| CL-10, lane-width part: tier C full lane `ScrollbarWidth` 14 x7 (`UixCreativeInventoryLayout.cs:102`, `UixCreativeToolDialogLayout.cs:171`, `UixHandbookLayout.cs:96`, `UixNpcDialogueLayout.cs:64`, `UixSlotGridDialogLayout.cs:129`, `UixSystemDialogLayout.cs:108`, `UixTraderLayout.cs:109`); chat compact lane 10 `UixChatLayout.cs:42` | Dropped 2026-12-06: approved D24 (partial; CL-10 stays open for looks and gutters) | Vanilla scrollbar hit lanes 14 / 10 are a named concept separate from drawn widths (STYLE-GUIDE §10.4) |
| ST-03, sub-24 fixed parts: chip remove 16/18 (`UixFeedbackStyles.cs:61-62`, `UixSelectionStyles.cs:38`), checkbox 18, switch 20, slider 20, chip 22 | Dropped 2026-12-06: approved D27 (partial; ST-03 stays open for close, compact and primary hits) | Exempt as drawn parts; the effective hit area must reach 24 via label, slop or row, which stays in "Items needing in-game verification" (chip-remove slop must not overlap a neighbouring chip) |

No HIGH or sampled MED finding failed to reproduce. Line drift corrected: error toast `HudReplacementPatch.cs:101` -> `:102`; `UixNumberEditor.StepperWidth` `:27` -> `:26`; playground `mainMenuScreen()` `interfaces.js:3015-3021` -> `:2997`; `UixJsonDialogs` measure `:77` (line height) plus `:86` (label width); `MainMenuWorldEditFeature` gate `:193` -> `:192-194`. Reclassified: `UixCreativeToolDialogs.cs:506,509` was the in-game audit's "correct pattern", now the `+1` deviation [D11].

## Per-screen index

### In-game windows and HUD

| Screen / element | Findings |
|---|---|
| Tier C shell + title bar (all converted windows) | PX-01, PX-07, PX-11, SP-01, SP-03, CO-01, ST-03, CL-01, TY-03 (Movable label), TY-07 |
| Container / chest / slot grid | PX-01, PX-07, CL-01 (resize grip), CL-03 |
| Machines (quern, barrel, firepit) | PX-01, PX-03, PX-07, SP-03, TY-03, TY-07, TY-09, CL-01, CL-03, LZ-01, MO-02 |
| Tool mode / recipe selector | PX-07, SP-02, TY-07, SC-04 |
| Waypoint dialogs | PX-07 |
| World map frame / sidebar | PX-01, ST-02, ST-04, CL-01, LZ-02, TY-05 |
| Survival inventory / character / stats drawer | PX-08, SP-06, ST-01, ST-03, CL-01 |
| Death screen | SC-01, SP-01 |
| In-game settings | SP-02, SP-03 |
| Text / sign / book / journal / confirm | PX-05, TY-05, TY-07 |
| Handbook (`UixFlatList`) | PX-03, PX-07, CL-01 |
| Character creation | PX-07, TY-03 |
| NPC dialogue | PX-07, SP-02, CL-10 |
| System dialogs (incl. disconnected HUD) | PX-03, PX-07, CO-03, CL-01, CL-03, LO-02, CL-10 |
| Trader / auction | PX-03, TY-03, TY-06, TY-09, CL-10 |
| Chat | PX-07, SP-02, CL-10, TY-05 |
| Creative inventory / tools / spawner | PX-07, TY-07, LO-02, CL-10 |
| JSON dialogs | SP-02, TY-07, SC-04 |
| Pause menu | PX-04, PX-08, TY-06, TY-09, SH-01 |
| Hotbar (+ stability tooltip) | PX-01, PX-05, ST-06, CL-01, MO-01, MO-02, PG-02, LZ-02 |
| Error toast | PX-01, LZ-01, CL-01 |
| Discovery banner | TY-01, PX-03, CO-02, CL-01, LZ-01 |
| Nutrition bar (+ tooltip) | CO-02, ST-06, SP-02, LZ-02 |
| Item tooltips | PX-01, LZ-01 |
| Key hints / interaction help | PX-02, PX-03, CL-01, TY-07 |
| Tier B restyles (dialog bgs, insets, scrollbars, switches) | PX-02, PX-11, CL-01 |

### Main menu, loading, Mods

| Screen | Findings |
|---|---|
| Home (sidebar, buttons, bar, logo, greeting, credits) | PX-02, PX-03, PX-04, PX-06, PX-08, CO-01, ST-02, ST-03, TY-04, TY-05, TY-06, PG-01, SC-04, SC-05, LZ-02 |
| Worlds tab strip | PX-03, PX-08, SC-02, ST-01, ST-02, TY-04, TY-06 |
| Worlds window (lists, servers, modals) | PX-03, PX-09, SP-03, SP-05, TY-02, TY-06, CO-01, CL-03, CL-07, PG-02, SC-04 |
| World edit (New / Modify / Customize) | CF-01, SP-03, TY-02, PG-01, PX-05, CL-07 |
| Main-menu settings | PX-08, SC-04, LZ-01 (confirm scrim) |
| Mods / BetterMods / mod manager | CL-02, CL-03, PX-02, PX-03, PX-09, SC-03, SP-02, SP-05, ST-03, TY-06, TY-07, LZ-01, CL-07, CL-10, CO-06 (`badge.*` reuse) |
| Loading (load / connect / disconnected) | PX-03, PX-08, SP-02, TY-04, TY-05, TY-09, PG-02, CL-10 |

### Controls library

| Family | Findings |
|---|---|
| Buttons, ornate, toggle | PX-01, PX-04, PX-10, TY-07, TY-09, TY-10, CO-04, PG-03, CL-08, CL-11 |
| Forms (input, checkbox, radio, switch, slider, number editor, hotkey) | PX-03, ST-01, ST-03, TY-03, TY-06, TY-09, MO-01, CL-01, LO-01, LZ-01 |
| Selection (select, multi-select, menus, popovers) | PX-03, TY-06, TY-08, CL-01, CL-10, LO-01 |
| Navigation (tabs, accordion, pagination, stepper, segmented) | PX-03, ST-01, ST-05, CL-01, CL-05, LO-01, TY-08 |
| Feedback (badges, chips, alerts, toasts, progress, spinner, skeleton, tooltip) | PX-03, PX-09, CL-01, CL-04, CO-06, MO-01, SP-04, ST-03, TY-03 |
| Overlays (modal) | CL-01, LO-01, LZ-01, SP-04 |
| Data (list, table, config list, pickers, swatch) | PX-03, ST-01, ST-03, TY-06, CL-01 |
| Scroll view / scrollbar | CL-10, SH-02 |
| Slot grids, slot tag | PX-01, TY-06, TY-09, LZ-02 |

### Playground

| View / tool | Findings |
|---|---|
| Core views (buttons ... data, ornate) + widgets | CL-08, PG-03, PX-04 |
| `views/interfaces.js` (window mocks, main-menu home) | PX-06, PG-01, PG-05, CL-06 |
| `mainmenu-*` / `ingame-pause` views + CSS | CL-07, TY-02, TY-05, PG-01, PG-02, PG-04, PG-05, PG-06, CL-09 |
| `style-export.js`, goldens | CL-06, CL-08, CL-09 |
| Mockups / proposals | CO-05, MO-02, TY-02 |
| Sync tests | PG-03, PG-04 |

## Suggested fix order (waves)

| Wave | Content | Findings |
|---|---|---|
| 0 | **Done 2026-12-06**: user approved all Appendix A decisions D1-D27 (exceptions D16 / D24 / D27 dropped SH-04, the CL-10 lanes and the ST-03 sub-24 parts) | — |
| 1 | **Implemented 2026-12-07 (uncommitted), in-game check pending; PX-03 / PX-04 partly done ahead of wave 2.** **TODO-0220 `UixPixel` helper first** (RoundHalfUp, Snap, Line, StrokeInset, Position, SafeScale) + tests + JS port; adopt at the chokepoints in §8.2 order | PX-01, PX-02, PX-05, PX-09, PX-06, SC-04 |
| 2 | **Implemented 2026-12-07 (uncommitted), in-game check pending; wave 1 leftovers included (snapped `UixShapeStyle.Solid` / `Snapped`, menu-panel focus ring R7, `UixPopups` scissor, Worlds list and pause stacks R13, raw `RuntimeEnv.GUIScale` reads, `UixToggleButton` icon size).** Pixel sweep using the helper | PX-03, PX-04, PX-07, PX-08, PX-10, PX-11, SC-03, PG-05 |
| 3 | **Implemented 2026-12-07 (uncommitted), in-game check pending; CL-01 / CL-03 / CL-10 / ST-03 partly (see their status).** Tool first, then classes: fix `pickable()`, tag demos, register classes, shared close-button recipe (user decision 2026-12-07: 26 px title bar kept, compact 20 close with a >= 24 hit by slop; STYLE-GUIDE §8.1 R9 scope note for screen-px menus) | CL-06, CL-07, CL-08, CL-01, CL-02, CL-03, CL-04, CL-10, CO-01, ST-03 |
| 4 | **Implemented 2026-12-07 (uncommitted), in-game check pending; TY-06 partly (see its status).** Text and icons: one text-fit helper (`UixTextFit`), icon scale + R3 strokes (`UixIconScale`), library lang keys (`UixStrings`), theme fonts on the main menu (`MainMenuUi.Font`) | TY-01, TY-02, TY-03, TY-04, TY-06, TY-09, LO-01 |
| 5 | States, motion, z, contrast | ST-01, ST-02, ST-04, MO-01, LZ-01, CO-03, CO-04, CO-06 |
| 6 | Layout, rebuild, config, sync, showcase | SP-01, SP-03, SP-05, SP-06, SC-01, SC-02, CF-01, PG-01, PG-02, PG-03, PG-04, SH-01 |
| 7 | LOW hygiene (on touch) | remaining LOW items (incl. TY-10, CL-11) |

## Suggested tracking items (recorded by the scribe 2026-12-06)

List as handed to the scribe; the PX-06, ST-03 and SH-04 lines were adjusted afterwards to the review outcome (R13
stacked pitch, D27 and D16 approved).

- Extend TODO-0220: name chokepoints `UixVisual.ToShapeStyle`, `UixFocusRing.Build`, `UixSlotStyles.ToShape`, `UixCairo.FillVisual/FillShape`, `LegacyRestyle.FillVisual`, `UixTextTexture.Render`, `UixIconTexture.RenderCentered`, `*Layout.Compute`; add `SafeScale`; link this report (PX-01/02/05/09, SC-04)
- Pixel: hairline/divider sweep to `UixPixel.Line` (PX-03)
- Pixel: main-menu button stack by stacked pitch (STYLE-GUIDE §8.1 R13): round button height and gap to whole device px first, then accumulate the rounded pitch; button draws without re-rounding; playground mirror (PX-06)
- Pixel: shared R9 centring / rounded `Fixed()` for tier C and menu screens (PX-07, PX-08)
- Pixel: ornate fractional metrics rounded per scale + CSS mirror (PX-04) [D2]
- Extend TODO-0178 with library helper looks and token-alpha looks (CL-01, CL-03)
- BetterMods: replace literal colours / inline focus ring with classes (CL-02)
- Exporter: `pickable()` honours `data-uix-style` on BEM element nodes (CL-06)
- Playground: tag core demos; register or remap `dialog` / `window` / `select` / `alert` (CL-07, CL-08)
- Scrollbars: route `UixScrollView` / `UixMenuPanel` through `scrollbar.*`; name lanes 14 / 10; BetterMods / loading gutters to 12 (CL-10) [D13, D24]
- Close buttons: shared neutral-hover 28 px recipe with focus (CO-01, ST-03) [D8, D4]; title-bar fit 28 vs 26 px decided with the fix (STYLE-GUIDE §10.7 open point); D27 sub-24 parts: in-game hit check only
- `badge.count` to the neutral count look (CO-06); `UixOrnament.PanelEdgeColor` into `UixOrnatePalette` (CL-11)
- Ornate Sm label 13: essential actions on ornate Md+ or raise Sm to 15 (TY-10) [D25]
- Main menu: bake focus-visible ornate state; keyboard for greeting close and Worlds tabs (ST-02)
- Discovery banner off the decorative font (TY-01)
- Text fit: one ellipsis + tooltip helper; retire 60 % `PauseText` shrink, ASCII ellipsis, silent chip drop (TY-06) [D6]
- Fonts: badges/tab counts >= 12; essential `xs` text to `sm` (TY-02, TY-03) [D5]
- Main menu: `UixFonts.Create` for mod-drawn menu text (TY-04)
- Icons: snap sizes to the §10.3 scale; Lg button icon 20 (TY-09) [D19]
- Motion: continuous animations honour `motion.enabled`; remove hotkey breathe (MO-01) [D15]
- Z: named constants for gauges, HUD, Mods, modal scrim, slider bubble per the §11 deviation rows; owner-relative `TagZ` (LZ-01, LZ-02)
- Pressed state for tabs / accordion / list / table / chip / form classes (ST-01)
- Map-sidebar checkbox -> `checkbox` classes + focus (ST-04)
- Disabled recipe per §4.4 (CO-04) [D7]
- Disconnected counter off danger text (CO-03)
- Spacing: extract shared gap-role constants (SP-01) [D18]
- Modal widths/clamps to presets for Worlds and BetterMods (SP-05) [D17]
- Rebuild on resize/scale: death screen, Worlds tab strip (SC-01, SC-02)
- ModsCardPatch dim-inset scaling bug (SC-03)
- Config: `ReplaceMainMenuWorldEdit` key (CF-01); split shared keys (CF-02)
- Sync: playground drift (bar 14, greeting 15, world-edit badges) (PG-01); mirror private consts (PG-02); core control metrics rows (PG-03); guard gaps (PG-04)
- Localisation: library strings to lang keys (LO-01)
- Showcase: pause-menu demo (SH-01) (SH-04 dropped: D16 approved, DES-0012 updated)
- Link SP-06 to existing TODO-0240

## Items needing in-game verification

Matrix per §9.5; columns are GUI scales at 1920x1080 plus a live GUI-scale change and a window drag-resize. `x` = check.

| Item | What to look at | 0.5 | 1.0 | 1.125 | 1.375 | Resize / live scale |
|---|---|---|---|---|---|---|
| PX-01 SDF borders, focus rings (controls showcase, title bar, hotbar slots, tooltips) | 1 px border crisp and even on all four sides | x | x | x | x | |
| PX-02 tier B dialog bg + insets; ornate baked states; greeting; key hints | Border crisp, not 1.125-1.5 px smear | x | x | x | x | |
| PX-03 tab underline, accordion separators, table/menu dividers, toast timer | Exactly 1 px (2 at 1.5+), not 0.5 / 1.125 | x | x | x | x | |
| PX-06 main-menu button stack | Equal gaps between all buttons | | x | x | x | x |
| PX-07 / PX-08 tier C and menu/pause element placement | No half-pixel blur on text/edges; centred elements symmetric | x | x | x | x | x |
| PX-09 icon + label pairs (buttons, nav, Worlds glyphs) | Icon and text baselines aligned, no 0.5 px blur | | x | x | x | |
| PX-11 compact scrollbar thumb, switch restyle, title-bar divider, shade line | Crisp edges | x | x | x | x | |
| SC-01 death screen | Card width/position after resize and scale change | | x | x | | x |
| SC-02 Worlds tab strip (Worlds window off) | Strip follows resize and scale change | | x | x | | x |
| SC-03 Mods card dim overlay | Inset matches card at every scale | x | x | x | x | |
| SC-05 main-menu logo | Drag-resize stutter at 5120x1440 | | x | | | x |
| TY-04 main-menu fonts | Alegreya Sans resolves on a cold start through the BetterMods shortcut | | x | | | |
| TY-06 tabs, filter chips, credits, ornate labels, pause text | No overflow/clipping/silent drops in a long-string language | x | x | x | x | |
| ST-02 vanilla main-menu Tab focus on ornate buttons | Focus visible | | x | | | |
| ST-03 title-bar close (vanilla hit rect), swatch, checkbox/switch label hit, slider row hit, chip-remove slop [D27] | Hit area >= drawn, >= minimums (24 effective for D27 parts) | | x | x | | |
| CO-04 disabled ghost / nav items / filled buttons (Tokens contrast badges) | >= 3:1 per §4.4 on all shipped presets | | x | | | |
| MO-01 spinner, shimmer, indeterminate, hotkey capture with `motion.enabled = false` | All static | | x | | | |

Also open (not checked by any audit): empty/loading/error states per list (§10.2), keyboard tab order per window (§10.2), tooltip delay/width/placement (§10.5), popup max heights (§10.6), footer button order (§7.5), R7 unsnapped-while-animating, R10 glow padding, R12 cull margin, caches invalidating on frame size (§9.2), contrast on `rustbound` / `grave-moss` (TODO-0057).
