// Interfaces (DES-0010 / DES-0011): geometry of the BetterUIX replacement windows (container, creature contents, quern,
// barrel, firepit, tool mode, recipe selector, waypoint dialogs, world map frame + layer sidebar).
//
// SYNC: every constant block below mirrors C# constants. C# is the source of truth; a sync test compares them (flat
// `export const NAME = { key: value, ... };` object literals, keys = the C# names in camelCase). Unless noted, a block
// holds EVERY public numeric const of its class.
//   DIALOG_SHELL      <- UixDialogShellLayout            (BetterUIX.Controls.Vanilla)
//   GAP_ROLES         <- UixGapRoles                     (shared spacing roles, STYLE-GUIDE 7.2 / 7.3, D18)
//   TITLE_BAR         <- UixModalLayout.TitlePaddingLeft, GuiStyle.TitleBarHeight (vanilla; key vanillaTitleBarHeight)  [subset]
//   TITLE_BAR_SWITCH  <- UixTitleBarMovableLayout        (all float consts + the string const Ellipsis)
//   FORM_SWITCH       <- UixFormMetrics                  (SwitchWidth, SwitchHeight, SwitchThumbSize, SwitchThumbInset, SwitchTravel) [subset]
//   SCROLLBAR         <- UixScrollView                   (ThumbWidth, ThumbHoverWidth) [subset]
//   RESIZE_GRIP       <- UixResizeGripLayout
//   SLOT_GRID_DIALOG  <- UixSlotGridDialogLayout
//   MACHINE_DIALOG    <- UixMachineDialogLayout
//   MIXING_BOWL       <- UixMixingBowlLayout             (A Culinary Artillery mixing bowl, converted natively; int + float consts)
//   RECIPE_PREVIEW    <- UixRecipePreviewLayout          (recipe preview well: padding, badge gap)
//   SLOT_HINT         <- UixSlotHint.IconSize, UixSlotHintStyles.RestAlpha / HoverAlpha (empty-slot hint icon) [subset; keys iconSize,
//                        restAlpha, hoverAlpha]
//   SELECTOR_DIALOG   <- UixSelectorDialogLayout
//   WAYPOINT_DIALOG   <- UixWaypointDialogLayout         (consts; DialogWidth is a property = contentWidth + 2 * padding)
//   MAP_SIZING        <- UixWorldMapSizing
//   MAP_FRAME         <- UixWorldMapFrameLayout          (float consts InsetOutset, VanillaCloseIconSize)
//   MAP_SIDEBAR       <- UixMapSidebarLayout             (all numeric consts incl. PanelOpacity, HeaderHit, NoHit)
//   LEGACY_SCROLLBAR  <- UixLegacyScrollbarLayout        (global restyle of vanilla scrollbars: compact thumb widths)
//   LEGACY_STYLES     <- UixLegacyStyles                 (global restyle paint: InsetMaxDarkness, DialogShadeAlpha)
//   INVENTORY_DIALOG  <- UixInventoryDialogLayout        (survival inventory: backpack, crafting grid, placement offsets)
//   CHARACTER_DIALOG  <- UixCharacterDialogLayout        (character window: compact tabs, columns, preview well, mod tab area)
//   CHARACTER_STATS_DRAWER <- UixCharacterStatsDrawerLayout (character window's stats drawer + toggle tab; numeric consts)
//   CHARACTER_ENVIRONMENT <- UixCharacterEnvironmentLayout (environment strip merged into the character window)
//   COMBAT_OVERHAUL_TAB <- UixCombatOverhaulTabLayout    (native version of Overhaul lib legacy compat's Character tab)
//   COMBAT_OVERHAUL_ARMOR_TAB <- UixCombatOverhaulArmorTabLayout (native version of its Armor tab: header, legends, zone rows)
//   COMBAT_OVERHAUL_ARMOR <- UixCombatOverhaulArmorCompat (numeric consts: zones, layers, stat columns, first slot id, tier range)
//   DEATH_SCREEN      <- UixDeathScreenLayout            (death screen card)
//   HUD_PANEL         <- UixHudPanelStyles               (batch 2: restyled AddGameOverlay / UixHudPanel)
//   HUD_STATBAR       <- UixStatbarLayout                (batch 2: restyled GuiElementStatbar geometry + flash timing)
//   HUD_STATBAR_STYLE <- UixStatbarStyles                (batch 2: stat bar paint)
//   HUD_EXTRA_STATBAR_CLASS_PREFIX <- UixExtraStatbarStyles.ClassPrefix (TODO-0469: an extra HUD bar's class = prefix + owner + '.' + key)
//   HUD_SATIETY_SPLIT <- UixSatietySplitLayout           (TODO-0471: HydrateOrDiedrate's deficit strip = top third of the satiety bar's fill, one bar)
//   HOD_DEFICIT_CLASS <- UixHydrateOrDiedrateDeficitStyles.ClassName (string scalar: the deficit strip's class)
//   HOD_DEFICIT_OWN_COLOR <- UixHydrateOrDiedrateDeficitStyles.OwnColor (string scalar: UixColor.ToHex() of HoD's colour; default = opaque)
//   NUTRITION_BAR     <- UixNutritionBarLayout           (HUD nutrition bar under the satiety bar: strip, hover, tooltip)
//   NUTRITION_BAR_STYLE <- UixNutritionBarStyles         (nutrition.* style class defaults: theme mixes)
//   MAIN_MENU         <- UixMainMenuLayout               (main menu welcome screen: Worlds tab strip)
//   MAIN_MENU_SCREEN  <- UixMainMenuScreenLayout         (main menu screen: buttons, logo, credits, greeting box, bottom bar)
//   CREDITS_ROLL      <- UixCreditsRoll                  (main menu credits: line heights, scroll speed, fade band)
//   MAIN_MENU_STYLE   <- UixMainMenuStyles               (mainmenu.* style class defaults: alphas / mixes)
//   ITEM_TOOLTIP      <- UixItemTooltipLayout            (batch 2: restyled GuiElementItemstackInfo well + card elevation)
//   ITEM_TOOLTIP_CARD_CLASS <- UixItemTooltipStyles.CardClass (class itemtooltip.card: card.raised look, fill opaque by default)
//   KEY_HINT          <- UixKeyHintLayout                (batch 2: key chips + interaction help pills)
//   INGAME_ERROR      <- UixIngameErrorLayout            (batch 2: in-game error toast)
//   INGAME_DISCOVERY  <- UixIngameDiscoveryLayout        (batch 2: discovery banner)
//   BLOCK_INFO_HUD    <- UixBlockInfoHudStyles           (run 2 h1: vanilla's block info HUD text sizes, the fallback only)
//   HUD_PLACEMENT     <- UixHudPlacement                 (MoveBlockInfoHud / MoveToolModeIcon / MoveHeldItemName: approved HUD layout
//                                                        mockup views/mockups/hud-layout.js; HUD_TOOL_MODE_CLASS = UixHudToolModeStyles.IconClass)
//   TUTORIAL_HUD      <- UixTutorialHudLayout            (TODO-0139: tutorial HUD box, inset, step font sizes; numeric consts)
//   TUTORIAL_HUD_STYLE <- UixTutorialHudStyles           (TODO-0139: tutorial.step / .step.done / tutorial.check defaults)
//   BOSS_BAR_LABEL    <- UixBossBarLabelStyles           (TODO-0140: boss health bar name label, class bossbar.label)
//   TITLE_CARD_TIMING <- UixTitleCardTiming              (FEAT-0078: title card fade in / hold / fade out / gap, rise, queue cap)
//   TITLE_CARD_LAYOUT <- UixTitleCardLayout              (FEAT-0078: block position, wrap width, rule, scrim reach)
//   TITLE_CARD_STYLE  <- UixTitleCardStyles              (FEAT-0078: numeric consts; TITLE_CARD_CLASSES = UixTitleCardStyles.Classes)
//   CINEMATIC_TIMING  <- UixCinematicTransitionTiming    (FEAT-0077: fade from / to black, delays, waits, letterbox ease, showcase demo)
//   LETTERBOX_LAYOUT  <- UixLetterboxLayout              (FEAT-0077: bar height fraction of the frame, keep-clear margin)
//   CINEMATIC_STYLE   <- UixCinematicStyles              (FEAT-0077: numeric consts; CINEMATIC_CLASSES = UixCinematicStyles.Classes)
//   SETTINGS_WINDOW   <- UixSettingsWindowLayout         (in-game settings window: columns, rows, control column, Save / Revert bar)
//   NAV_OVERFLOW      <- UixNavOverflow                  (nav list overflow arrows: class nav.scroll; one entry per click)
//   SETTINGS_STYLES   <- UixSettingsStyles               (numeric consts: settings.actionbar fill alpha; classes settings.status.*)
//   HOTKEY_INPUT      <- UixHotkeyInput                  (key-combination capture field: padding and key caps)
//   CHARACTER_CREATION <- UixCharacterCreationLayout     (batch 6b: character creation window + compact barber)
//   VTML_COLORS       <- UixVtmlColors                   (batch 6b: VTML trait / flavour colours mapped to theme tokens)
//   CHAT              <- UixChatLayout                   (batch 6e: chat tabs / history / input; tab strip formulas = vanilla's)
//   CREATIVE_INVENTORY <- UixCreativeInventoryLayout     (batch 7a: creative inventory, tabs inside, resizable grid)
//   JSON_DIALOG       <- UixJsonDialogLayout             (batch 7c: generic GuiJsonDialog renderer, vanilla layout and footprint)
//   SPAWNER           <- UixSpawnerLayout                (batch 7c: spawner config in two columns)
//   VANILLA_CONTROLS  <- UixVanillaControlLayout         (batch 7c: castable toggle button / dropdown / slider drawing geometry)
//   DEV_TOOL_TABS     <- UixDevToolTabsLayout            (run 2 d1: restyled vertical tabs of the dev tool editors; numeric consts,
//                                                        not the string ComposerName)
// The functions below are ports of the matching C# methods (same formulas and literals); they are not sync-tested.

import * as C from './color.js';
import { SLOT_STYLE, slotTintColor } from './inventory.js';
import { centerUnscaled, line, roundHalfUp, safeScale, stack, stackStart, stackTotal } from './pixel.js';
import { rowGrow, rowPlace, rowTotal } from './controls-consts.js';

export const DIALOG_SHELL = {
  padding: 10,
  titleBarHeight: 26,
  contentGap: 6,
  contentTop: 32,
  insetPadding: 4,
};

// Shared spacing roles. The per-window blocks below keep their own keys (C# aliases of these roles, e.g.
// SYSTEM_DIALOGS.switchLabelGap = switchLabel), so a role change shows here and in every block that uses it.
export const GAP_ROLES = {
  scrollbarGutter: 4,
  buttonRow: 8,
  switchLabel: 8,
  compactSection: 10,
  compactColumn: 10,
  compactFooter: 10,
  compactTitleContent: 6,
  standardSection: 16,
  standardColumn: 16,
  menuColumn: 24,
  standardFooter: 16,
  standardTitleContent: 12,
  compactPadding: 10,
  cardPadding: 20,
  menuGutter: 24,
};

export const TITLE_BAR = {
  titlePaddingLeft: 20,
  vanillaTitleBarHeight: 31,
};

export const TITLE_BAR_SWITCH = {
  gapToClose: 10,
  labelGap: 6,
  verticalPadding: 4,
  minUnit: 0.5,
  maxUnit: 0.7,
  minHitHeight: 22,
  titleGap: 12,
  minTitleWidth: 48,
  hitSlop: 3,
  ellipsis: '…',
};

export const FORM_SWITCH = {
  switchWidth: 36,
  switchHeight: 20,
  switchThumbSize: 16,
  switchThumbInset: 2,
  switchTravel: 16,
};

export const SCROLLBAR = {
  thumbWidth: 6,
  thumbHoverWidth: 8,
};

export const LEGACY_SCROLLBAR = {
  compactThumbWidth: 4,
  compactThumbHoverWidth: 6,
};

export const LEGACY_STYLES = {
  insetMaxDarkness: 1,
  dialogShadeAlpha: 0.45,
};

export const DEV_TOOL_TABS = {
  tabHeight: 25,
  tabSpacing: 5,
  hitSlopLeft: 3,
  panelPadding: 4,
  noHit: -1,
};

export const HUD_PANEL = {
  fillAlpha: 0.82,
  lightFillAlpha: 0.72,
  borderAlpha: 0.75,
  elevation: 2,
};

export const HUD_STATBAR = {
  maxTicks: 50,
  minFraction: 0.01,
  tickWidth: 1,
  borderWidth: 1,
  flashRingOutset: 2,
  flashSpeed: 6,
  flashRiseBoost: 3,
  jitterAmplitude: 5,
};

export const HUD_STATBAR_STYLE = {
  trackAlpha: 0.78,
  trackBorderAlpha: 0.75,
  fillHighlight: 0.3,
  fillShade: 0.2,
  foodSuccessMix: 0.3,
  oxygenWhiteMix: 0.45,
  ghostWhiteMix: 0.55,
  ghostOpacity: 0.45,
  futureAlpha: 0.45,
  tickAlpha: 0.5,
  flashRingWhiteMix: 0.2,
  flashRingWidth: 2,
  flashGlowAlpha: 0.7,
  flashGlowBlur: 12,
};

/** UixExtraStatbarStyles.ClassPrefix: an extra HUD bar's class is prefix + owner mod id + '.' + element key. */
export const HUD_EXTRA_STATBAR_CLASS_PREFIX = 'hud.statbar.';

/**
 * UixSatietySplitLayout (TODO-0471): with HydrateOrDiedrate the top 1 / stripParts of the satiety bar's fill area is its nutrition-deficit
 * strip, one bar with it (one track, no divider); each part at least max(minPartPixels, round(minPartUnits * scale)) px.
 */
export const HUD_SATIETY_SPLIT = {
  stripParts: 3,
  minPartUnits: 2,
  minPartPixels: 2,
};

/** UixHydrateOrDiedrateDeficitStyles.ClassName: the deficit strip's class (the extra HUD bar naming of HoD's element key). */
export const HOD_DEFICIT_CLASS = 'hud.statbar.hydrateordiedrate.nutritiondeficitstatbar';

/** UixHydrateOrDiedrateDeficitStyles.OwnColor as UixColor.ToHex(): HydrateOrDiedrate's 1 / 0.5 / 0 at 0.7. */
export const HOD_DEFICIT_OWN_COLOR = '#ff8000b2';

export const NUTRITION_BAR = {
  categoryCount: 5,
  thickness: 3,
  minThickness: 2,
  gap: 0,
  hoverExtra: 4,
  tooltipMouseOffset: 16,
  tooltipGap: 8,
  tooltipPadding: 6,
};

export const NUTRITION_BAR_STYLE = {
  fruitPrimaryMix: 0.35,
  grainLighten: 0.35,
  proteinWarningMix: 0.3,
  proteinDarken: 0.25,
  dairyLighten: 0.6,
  trackAlpha: 0.78,
  tooltipElevation: 2,
};

export const MAIN_MENU = {
  worldTabWidth: 160,
  worldTabHeight: 34,
  worldTabSpacing: 4,
  worldTabDialogGap: 6,
  worldTabIndent: 0,
  worldTabFontSize: 16,
  worldTabStripPadding: 4,
};

export const MAIN_MENU_SCREEN = {
  padding: 24,
  homeClickBottom: 230,
  buttonGap: 10,
  barHeight: 32,
  barPadding: 12,
  buttonsBarGap: 16,
  centerGap: 24,
  top: 24,
  greetingWidth: 490,
  greetingHeight: 210,
  greetingPadding: 20,
  greetingBarGap: 24,
  creditsWidth: 400,
  creditsNarrowWidth: 240,
  creditsMargin: 24,
  creditsMinHeight: 96,
  greetingCloseSize: 20,
  greetingCloseInset: 6,
  barFontSize: 14,
  barAccountLineHeight: 1.15,
  greetingFontSize: 15,
  greetingLineHeight: 1.1,
  greetingMinFontSize: 13,
  quoteMinFontSize: 13,
  logoTitleBottom: 0.321,
};

export const CREDITS_ROLL = {
  nameLineHeight: 24,
  headingLineHeight: 34,
  sectionGap: 22,
  scrollSpeed: 14,
  fadeHeight: 64,
  nameFontSize: 16,
  headingFontSize: 20,
};

export const MAIN_MENU_STYLE = {
  nameAlpha: 1,
  headingTextMix: 1,
  tabFillAlpha: 0.7,
  tabHoverFillAlpha: 0.5,
  tabBorderAlpha: 0.7,
  greetingFillAlpha: 0.6,
  greetingBorderAlpha: 0.7,
  barFillAlpha: 0.6,
  barBorderAlpha: 0.5,
  homeScrimAlpha: 0.75,
};

export const ITEM_TOOLTIP = {
  wellExtra: 40,
  cardElevation: 3,
};

export const KEY_HINT = {
  chipBottomBorder: 2,
  chipFillAlpha: 0.9,
  pillPaddingLeft: 6,
  pillPaddingRight: 10,
  pillFillAlpha: 0.62,
  pillExtraHeight: 2,
};

export const INGAME_ERROR = {
  visibleMs: 5000,
  fadeMs: 250,
  paddingX: 12,
  paddingY: 6,
  iconSize: 16,
  iconGap: 6,
  minHeight: 30,
  dangerMix: 0.22,
  surfaceAlpha: 0.88,
  borderAlpha: 0.7,
};

export const INGAME_DISCOVERY = {
  vanillaBoxWidth: 600,
  textBoxWidth: 700,
  ruleWidth: 40,
  ruleGap: 12,
  ruleThickness: 1,
  warningMix: 0.7,
  ruleAlpha: 0.6,
  strokeAlpha: 0.8,
};

// RestyleBlockInfoHud draws the title at the theme's base size (TitleTextSize, --uix-text-base, 17) and the detail at the theme's
// sm size (DetailTextSize, --uix-text-sm, 15) since 2026-12-09; vanilla's 20 / 14 below are only the fallback for an unusable size.
export const BLOCK_INFO_HUD = {
  vanillaTitleSize: 20,
  vanillaDetailSize: 14,
};

// Block info above the gear, tool-mode icon at the crosshair, held-item name beside the gear (UixHudPlacement, unscaled units;
// vanillaGearTexturePadding is render px). The HUD layout mockup (views/mockups/hud-layout.js) reads these.
export const HUD_PLACEMENT = {
  gap: 6,
  liftFactor: 0.5,
  nameOnlyPanelHeight: 38,
  crosshairClearance: 24,
  heightCap: 160,
  clipFadeHeight: 18,
  crosshairHalf: 7,
  toolModeIconOffsetX: 10,
  toolModeIconOffsetY: 4,
  toolModeIconSize: 24,
  toolModeGlyphInset: 2,
  heldNameGap: 6,
  interactionHelpGap: 6,
  infoPanelHalfMaxWidth: 258,
  vanillaTopPadding: 10,
  vanillaGearSize: 85,
  vanillaGearTexturePadding: 5,
  vanillaHotbarHeight: 80,
  vanillaHotbarShadeOffset: 15,
  vanillaGearAboveShade: 0.55,
  vanillaToolModeOffsetX: 200,
  vanillaToolModeY: 8,
  vanillaToolModeSize: 38,
  statusBarBandHalfWidth: 425,
};

/** UixHudToolModeStyles.IconClass: the box behind the tool-mode icon at the crosshair. */
export const HUD_TOOL_MODE_CLASS = 'hud.toolmode';

export const TUTORIAL_HUD = {
  textWidth: 300,
  textHeight: 200,
  offsetY: -225,
  rightInset: 10,
  fontSize: 18,
  doneFontSize: 15,
  lineHeightMultiplier: 1.5,
};

export const TUTORIAL_HUD_STYLE = {
  doneAlpha: 0.7,
};

export const BOSS_BAR_LABEL = {
  strokeAlpha: 0.7,
  strokeWidth: 1.5,
};

// Cinematic title cards (FEAT-0078, CinematicTitleCards): the welcome and temporal storm messages as large fading title text.
export const TITLE_CARD_TIMING = {
  defaultFadeInSeconds: 1.2,
  defaultHoldSeconds: 5,
  defaultFadeOutSeconds: 2.5,
  defaultGapSeconds: 0.4,
  defaultRiseUnits: 10,
  maxPhaseSeconds: 30,
  maxRiseUnits: 100,
  maxQueued: 5,
};

export const TITLE_CARD_LAYOUT = {
  centerYFraction: 0.22,
  maxWidthFraction: 0.7,
  maxWidthUnits: 960,
  maxTitleLines: 3,
  ruleGap: 10,
  subtitleGap: 8,
  ruleWidthFactor: 0.6,
  ruleMinWidth: 80,
  ruleMaxWidth: 360,
  ruleThickness: 1,
  scrimPadding: 48,
};

export const TITLE_CARD_STYLE = {
  shadowAlpha: 0.8,
  shadowOffset: 2,
  ruleAlpha: 0.7,
  scrimAlpha: 0.55,
  subtitleAlpha: 0.85,
  titleSizeFactor: 1.6,
};

/** UixTitleCardStyles.Classes (registration order); the demo elements carry them as data-uix-style. */
export const TITLE_CARD_CLASSES = ['titlecard.title', 'titlecard.title.storm', 'titlecard.subtitle', 'titlecard.rule', 'titlecard.scrim'];

// Cinematic transitions and letterbox (FEAT-0077, CinematicFadeTransitions / CinematicLetterbox): fade through black on world entry,
// death and respawn; letterbox bars while sleeping, on the death screen and during the welcome card.
export const CINEMATIC_TIMING = {
  defaultWorldEntryFadeSeconds: 1.5,
  defaultWorldEntryDelaySeconds: 0.25,
  defaultMaxWorldWaitSeconds: 5,
  defaultDeathFadeSeconds: 1.2,
  defaultRespawnFadeSeconds: 1.2,
  defaultRespawnDelaySeconds: 0.25,
  defaultLetterboxInSeconds: 0.8,
  defaultLetterboxOutSeconds: 0.8,
  defaultShowcaseHoldSeconds: 0.6,
  defaultShowcaseLetterboxSeconds: 4,
  maxStepSeconds: 0.1,
  maxSeconds: 30,
};

export const LETTERBOX_LAYOUT = {
  heightFraction: 0.1,
  keepClearMarginUnits: 8,
};

export const CINEMATIC_STYLE = {
  fadeAlpha: 1,
  letterboxAlpha: 1,
};

/** UixCinematicStyles.Classes (registration order); the demo elements carry them as data-uix-style. */
export const CINEMATIC_CLASSES = ['cinematic.fade', 'cinematic.letterbox'];

export const RESIZE_GRIP = {
  dotSize: 2,
  dotStep: 4,
  dotRows: 3,
};

export const SLOT_GRID_DIALOG = {
  pitch: 51,
  slotPadding: 3,
  defaultMaxVisibleRows: 7,
  maxCount: 4096,
  scrollbarGap: 4,
  scrollbarWidth: 14,
  minWidth: 160,
  gripSize: 10,
  gripInset: 3,
  cornerHitSize: 14,
  edgeHitSize: 6,
};

export const MACHINE_DIALOG = {
  padding: 10,
  contentTop: 22,
  pitch: 51,
  slotSize: 48,
  insetPadding: 4,
  creatureColumns: 4,
  creatureMargin: 10,
  creatureTop: 32,
  outputSlotX: 153,
  progressLeft: 60,
  progressRight: 141,
  progressHeight: 20,
  firepitContentWidth: 210,
  firepitOutputTextHeight: 45,
  firepitCookingTop: 67,
  firepitCookingGap: 10,
  firepitFuelOffset: 110,
  firepitCookingColumns: 4,
  sealGap: 8,
  sealWidth: 84,
  sealHeight: 28,
  barrelMeterX: 100,
  barrelMeterWidth: 40,
  barrelPanelX: 160,
  barrelPanelWidth: 160,
  barrelContentHeight: 200,
  barrelTextInset: 8,
  temperatureGap: 2,
  temperatureHeight: 20,
  fuelTemperatureWidth: 90,
  flameTop: 52,
  flameHeight: 52,
  arrowTrackHeight: 8,
  arrowHeadSize: 16,
  arrowHeadGap: 2,
  flameIconSize: 28,
  flameBarHeight: 6,
  flameGap: 6,
  flameBarInset: 4,
  maxSlotCount: 4096,
};

export const MIXING_BOWL = {
  ingredientColumns: 6,
  potColumn: 1,
  outputColumn: 4,
  previewHeight: 56,
  previewGap: 8,
  machineRowGap: 10,
  progressGap: 12,
};

export const RECIPE_PREVIEW = {
  paddingX: 8,
  paddingY: 6,
  badgeGap: 6,
};

export const SLOT_HINT = {
  iconSize: 26,
  restAlpha: 0.35,
  hoverAlpha: 0.6,
};

/** Style classes of the mixing bowl conversion (UixRecipePreviewStyles / UixSlotHintStyles; badge.info and label.muted are reused). */
export const MIXING_BOWL_CLASSES = ['recipe.preview', 'recipe.preview.error', 'slot.hint'];

export const SELECTOR_DIALOG = {
  pitch: 51,
  maxCount: 4096,
  toolModePadding: 10,
  toolModeLineGap: 5,
  toolModeLinePitch: 56,
  toolModeNameGap: 6,
  toolModeNameHeight: 25,
  recipePadding: 10,
  recipeContentTop: 22,
  recipeMaxColumns: 7,
  recipeMinContentWidth: 300,
  recipeInsetPadding: 4,
  recipeNameGap: 6,
  recipeTextGap: 4,
  recipeNameHeight: 24,
  recipeDescriptionHeight: 48,
  recipeIngredientHeight: 20,
  recipeMaxVisibleRows: 6,
  recipeScrollbarGap: 4,
  recipeScrollbarWidth: 14,
};

export const WAYPOINT_DIALOG = {
  contentWidth: 360,
  padding: 10,
  titleBarHeight: 26,
  contentTop: 32,
  closeSize: 20,
  closeRightInset: 4,
  labelWidth: 100,
  rowGap: 10,
  labelGap: 6,
  colorCell: 22,
  colorGap: 6,
  iconCell: 30,
  iconGap: 4,
  buttonWidth: 100,
};

export const MAP_SIZING = {
  vanillaMapTop: 28,
  vanillaPadding: 3,
  vanillaMapWidth: 1200,
  vanillaMapHeight: 800,
  chromeWidth: 7,
  vanillaSpacerHeight: 350,
  chromeHeight: 34,
  vanillaAlignOffsetX: 10,
  defaultScreenMargin: 16,
  minMapWidth: 320,
  minMapHeight: 200,
};

export const MAP_FRAME = {
  insetOutset: 3,
  vanillaCloseIconSize: 15,
};

export const INVENTORY_DIALOG = {
  columns: 6,
  defaultVisibleRows: 7,
  bagSlotCount: 4,
  craftingColumns: 3,
  craftingSlotCount: 9,
  outputSlotId: 9,
  craftingGap: 20,
  craftingArrowLength: 32,
  craftingArrowGap: 6,
  craftingArrowShaftWidth: 3,
  outputGap: 44,
  centerOffsetX: 20,
  immersiveOffsetX: -12,
};

export const CHARACTER_DIALOG = {
  columnGap: 10,
  insetWidth: 190,
  slotRows: 6,
  armorRowStep: 102,
  modTabContentWidth: 385,
  vanillaTabContentTop: 25,
  vanillaTabBleed: 3,
  tabHeight: 28,
  tabStripHeight: 29,
  tabsContentGap: 4,
  contentWidth: 440,
  contentHeight: 348,
  minCharacterTabAreaWidth: 385,
  minCharacterTabAreaHeight: 328,
  scrollbarOverhang: 8,
};

export const CHARACTER_STATS_DRAWER = {
  width: 260,
  padding: 10,
  rowHeight: 20,
  headerHeight: 22,
  sectionGap: 10,
  barLabelWidth: 90,
  barHeight: 8,
  valueLabelWidth: 150,
  columnGap: 8,
  toggleWidth: 14,
  toggleHeight: 48,
  toggleHitSlop: 10,
  hiddenOffset: 10000,
};

export const CHARACTER_ENVIRONMENT = {
  gap: 8,
  padding: 8,
  headerHeight: 20,
  rowHeight: 20,
  labelWidth: 150,
  columnGap: 8,
  refreshSeconds: 2,
};

export const COMBAT_OVERHAUL_TAB = {
  edgeGap: 10,
  columnGap: 10,
  rowGap: 10,
  columnRows: 6,
  attachmentSlots: 4,
  wellWidth: 190,
};

/** UixCombatOverhaulArmorTabLayout (native version of Overhaul lib legacy compat's Armor tab; every public numeric const). */
export const COMBAT_OVERHAUL_ARMOR_TAB = {
  edgeGap: 10,
  columnGap: 10,
  rowGap: 10,
  legendGap: 4,
  headerHeight: 28,
  textHeight: 20,
  tierLabelGap: 8,
  tierValueWidth: 24,
  minSliderWidth: 96,
  minLabelColumnWidth: 48,
  minStatWidth: 44,
};

/** UixCombatOverhaulArmorCompat (their Armor tab: rows, slot columns, stat columns, their first armour slot id, attack tier range). */
export const COMBAT_OVERHAUL_ARMOR = {
  zones: 8,
  layers: 3,
  statColumns: 3,
  firstArmorSlotId: 15,
  minTier: 0,
  maxTier: 12,
  tierStep: 1,
  defaultTier: 1,
};

export const DEATH_SCREEN = {
  cardWidth: 360,
  minCardWidth: 240,
  padding: 20,
  titleGap: 6,
  buttonsGap: 16,
  buttonGap: 8,
  preferredOffsetY: 40,
  screenMargin: 10,
};

/** UixTextDialogLayout (batch 5 text dialogs: sign text, sign post, books, journal, confirm). */
export const TEXT_DIALOG = {
  editorExtraWidth: 4,
  editorHeightTrim: 2,
  textInputButtonWidth: 90,
  fontSizeWidth: 80,
  textInputMinContentWidth: 290,
  buttonsGap: 12,
  inkGap: 8,
  inkSwatchSize: 12,
  inkSwatchGap: 6,
  signPostInputWidth: 250,
  signPostLabelGap: 10,
  signPostRowGap: 6,
  signPostButtonsGap: 16,
  signPostButtonWidth: 100,
  signPostMaxLabelWidth: 160,
  bookPageWidth: 400,
  bookPagePaddingX: 12,
  bookPagePaddingY: 8,
  bookTitleGap: 6,
  bookNavGap: 10,
  bookNavButtonWidth: 48,
  bookNavTextGap: 10,
  bookButtonWidth: 90,
  bookWideButtonWidth: 130,
  journalListWidth: 285,
  journalListHeight: 500,
  journalListOffsetX: 5,
  journalWindowGap: 10,
  journalPageWidth: 630,
  journalPageHeight: 450,
  journalNavGap: 12,
  journalNavButtonWidth: 130,
  journalNavTextGap: 10,
  confirmTextWidth: 500,
  confirmButtonsGap: 20,
  confirmButtonWidth: 100,
  buttonGap: 8,
  maxBox: 4096,
};

export const SETTINGS_WINDOW = {
  defaultWidth: 880,
  defaultHeight: 600,
  minWidth: 640,
  minHeight: 400,
  screenMargin: 20,
  navWidth: 184,
  navMaxWidth: 248,
  navMaxRatio: 0.3,
  columnGap: 14,
  searchHeight: 36,
  navGap: 10,
  backHeight: 36,
  bannerGap: 10,
  sectionHeaderHeight: 26,
  sectionGap: 14,
  rowPaddingY: 7,
  rowGap: 2,
  controlWidth: 272,
  labelGap: 16,
  descriptionGap: 2,
  valueLabelWidth: 92,
  valueLabelMaxWidth: 170,
  fieldWidth: 220,
  headerTextOffsetY: 4,
  noResultsTop: 8,
  actionBarHeight: 48,
  actionBarGap: 8,
  actionBarPaddingX: 12,
  resetSize: 28,
  resetSlot: 36,
  stackedGap: 6,
  multiLineMinLines: 4,
  multiLineMaxLines: 16,
  multiLineHeadroomLines: 3,
};

export const NAV_OVERFLOW = {
  arrowHeight: 24,
  arrowGap: 4,
  iconSize: 16,
  endTolerance: 0.5,
};

export const SETTINGS_STYLES = {
  actionBarFillAlpha: 0.55,
};

export const HOTKEY_INPUT = {
  defaultHeight: 32,
  paddingX: 8,
  capGap: 4,
  capPaddingX: 6,
  capHeight: 20,
  capEdge: 2,
  capClearanceY: 6,
  stateDotSize: 6,
};

export const MAP_SIDEBAR = {
  inset: 8,
  padding: 6,
  headerHeight: 22,
  rowHeight: 24,
  rowGap: 2,
  checkSize: 14,
  labelGap: 8,
  chevronSize: 14,
  minWidth: 150,
  maxWidth: 240,
  sectionGap: 6,
  extrasLabelGap: 4,
  panelOpacity: 0.88,
  headerHit: -1,
  noHit: -2,
};

// ---------- helpers ----------

const clamp = (v, lo, hi) => Math.min(hi, Math.max(lo, v));
const rect = (x, y, w, h) => ({ x, y, w, h });

/**
 * UixCloseButtonStyles (audit CO-01 / ST-03, user decision 2026-12-07): the one close-button recipe (button.close). size = the
 * standard 28 close (alert, toast, modal); compactSize = the drawn square where 28 does not fit (26 px tier C title bar,
 * greeting), its hit padded to minHit; iconSize = the close icon.
 */
export const CLOSE_BUTTON = {
  size: 28,
  compactSize: 20,
  iconSize: 14,
  minHit: 24,
};

/** UixCloseButtonStyles.CompactRect at GUI scale 1: the compact square centred on a close icon rect (whole px, R6 centring). */
export function closeButtonRect(iconRect) {
  const s = CLOSE_BUTTON.compactSize;
  const cx = iconRect.x + iconRect.w / 2;
  const cy = iconRect.y + iconRect.h / 2;
  return rect(roundHalfUp(cx - s / 2), roundHalfUp(cy - s / 2), s, s);
}

/** UixCloseButtonStyles.HitRect at GUI scale 1: the drawn rect grown evenly to at least minHit on each axis. */
export function closeHitRect(drawn, minHit = CLOSE_BUTTON.minHit) {
  const w = Math.max(drawn.w, minHit);
  const h = Math.max(drawn.h, minHit);
  return rect(drawn.x + drawn.w / 2 - w / 2, drawn.y + drawn.h / 2 - h / 2, w, h);
}
const right = (r) => r.x + r.w;
const bottom = (r) => r.y + r.h;
const fin = (v) => (Number.isFinite(v) ? v : 0);

/**
 * Inline CSS placing a rect (unscaled px; the stage applies the GUI scale). Edges snapped to whole units like C#
 * UixFixedBounds.Of (R2 edges, R9 whole units; PG-05): left = R(x), right = R(x + w), width = right - left.
 */
export const at = (r) => {
  const left = roundHalfUp(r.x);
  const top = roundHalfUp(r.y);
  return `left:${left}px;top:${top}px;width:${roundHalfUp(r.x + r.w) - left}px;height:${roundHalfUp(r.y + r.h) - top}px`;
};

// ---------- title bar (UixWorldMapFrameLayout.CloseIconRect, UixTitleBarMovableLayout.Compute; scale 1) ----------

/** Vanilla close-icon hit rect relative to the bar: (W − 15 − 12, 5, 17, 17). */
export function closeIconRect(barWidth) {
  const icon = MAP_FRAME.vanillaCloseIconSize;
  return rect(barWidth - icon - 12, 5, icon + 2, icon + 2);
}

/** UixTitleBarMovableLayout.SwitchUnit at GUI scale 1. */
export function switchUnit(barHeight) {
  const S = TITLE_BAR_SWITCH;
  if (!Number.isFinite(barHeight) || barHeight <= 0) return S.maxUnit;
  return clamp((barHeight - 2 * S.verticalPadding) / FORM_SWITCH.switchHeight, S.minUnit, S.maxUnit);
}

/** UixTitleBarMovableLayout.Compute at GUI scale 1: { track, label, hit, showLabel, unit, titleMaxWidth }. */
export function titleBarSwitchLayout(barWidth, barHeight, labelWidth, labelHeight, titleLeft = TITLE_BAR.titlePaddingLeft) {
  const S = TITLE_BAR_SWITCH;
  const unit = switchUnit(barHeight);
  const trackW = FORM_SWITCH.switchWidth * unit;
  const trackH = FORM_SWITCH.switchHeight * unit;
  const close = closeIconRect(barWidth);
  let cy = close.y + close.h / 2;
  if (barHeight >= trackH) cy = clamp(cy, trackH / 2, barHeight - trackH / 2);
  const trackRight = close.x - S.gapToClose;
  const track = rect(trackRight - trackW, cy - trackH / 2, trackW, trackH);
  let label = rect(track.x - S.labelGap - labelWidth, cy - labelHeight / 2, labelWidth, labelHeight);
  const showLabel = labelWidth > 0 && label.x - S.titleGap - titleLeft >= S.minTitleWidth;
  if (!showLabel) label = rect(track.x, cy - labelHeight / 2, 0, labelHeight);
  const contentLeft = showLabel ? label.x : track.x;
  const titleMaxWidth = Math.max(0, contentLeft - S.titleGap - titleLeft);
  let top = Math.min(Math.min(track.y, showLabel ? label.y : track.y) - S.hitSlop, cy - S.minHitHeight / 2);
  let bot = Math.max(Math.max(bottom(track), showLabel ? bottom(label) : bottom(track)) + S.hitSlop, cy + S.minHitHeight / 2);
  if (barHeight > 0) {
    top = Math.max(0, top);
    bot = Math.min(barHeight, bot);
  }
  const left = contentLeft - S.hitSlop;
  const hitRight = right(track) + Math.min(S.hitSlop, S.gapToClose / 2);
  return { track, label, hit: rect(left, top, Math.max(0, hitRight - left), Math.max(0, bot - top)), showLabel, unit, titleMaxWidth };
}

/**
 * UixTitleBarMovableLayout.StatusSlot at GUI scale 1: where a title bar's status line may go (bar-relative): from titleGap right of the
 * drawn title (no gap without a title) to the end of the title's room (titleLeft + titleMaxWidth); the full bar height; width never
 * negative (a title using all its room leaves no status).
 */
export function titleBarStatusSlot(titleLeft, titleWidth, titleMaxWidth, barHeight) {
  const fin = (v) => (Number.isFinite(v) ? v : 0);
  const left0 = Math.max(0, fin(titleLeft));
  const shown = Math.max(0, fin(titleWidth));
  const end = left0 + Math.max(0, fin(titleMaxWidth));
  const left = Math.min(shown > 0 ? left0 + shown + TITLE_BAR_SWITCH.titleGap : left0, end);
  return rect(left, 0, end - left, Math.max(0, fin(barHeight)));
}

/** UixTitleBarMovableLayout.StatusX: the left edge of right-aligned status text textWidth wide in the slot (never left of it). */
export const titleBarStatusX = (slot, textWidth) => right(slot) - clamp(Number.isFinite(textWidth) ? textWidth : 0, 0, Math.max(0, slot.w));

/** UixToggleLayout.SwitchThumbX (unscaled form-switch px). */
export const switchThumbX = (progress) => FORM_SWITCH.switchThumbInset + FORM_SWITCH.switchTravel * progress;

// ---------- slot grid window (UixSlotGridDialogLayout) ----------

export function rowsFor(slotCount, columns) {
  const G = SLOT_GRID_DIALOG;
  const n = clamp(slotCount | 0, 0, G.maxCount);
  const c = clamp(columns | 0, 1, G.maxCount);
  return Math.max(1, Math.floor((n + c - 1) / c));
}

export function clampGridSize(slotCount, size) {
  const n = clamp(slotCount | 0, 0, SLOT_GRID_DIALOG.maxCount);
  const columns = clamp(size.columns | 0, 1, Math.max(1, n));
  return { columns, visibleRows: clamp(size.visibleRows | 0, 1, rowsFor(n, columns)) };
}

export function defaultGridSize(slotCount, columns, maxVisibleRows = SLOT_GRID_DIALOG.defaultMaxVisibleRows) {
  const c = clampGridSize(slotCount, { columns, visibleRows: 1 }).columns;
  return clampGridSize(slotCount, { columns: c, visibleRows: Math.min(rowsFor(slotCount, c), Math.max(1, maxVisibleRows)) });
}

/** UixSlotGridDialogLayout.Compute: { width, height, slotCount, columns, rows, visibleRows, scrollable, inset, grid, clip, scrollbar, grip }. */
export function slotGridGeometry(slotCount, size) {
  const G = SLOT_GRID_DIALOG;
  const D = DIALOG_SHELL;
  const count = clamp(slotCount | 0, 0, G.maxCount);
  const s = clampGridSize(count, size);
  const rows = rowsFor(count, s.columns);
  const scrollable = s.visibleRows < rows;
  const pad = D.insetPadding;
  const visibleWidth = s.columns * G.pitch - G.slotPadding;
  const visibleHeight = s.visibleRows * G.pitch - G.slotPadding;
  const scrollPart = scrollable ? G.scrollbarGap + G.scrollbarWidth : 0;
  const insetWidth = Math.max(visibleWidth + 2 * pad, G.minWidth - 2 * D.padding - scrollPart);
  const inset = rect(D.padding, D.contentTop, insetWidth, visibleHeight + 2 * pad);
  const gridX = inset.x + pad + Math.floor((insetWidth - 2 * pad - visibleWidth) / 2);
  const gridY = inset.y + pad;
  const width = right(inset) + scrollPart + D.padding;
  const height = bottom(inset) + D.padding;
  return {
    width,
    height,
    slotCount: count,
    columns: s.columns,
    rows,
    visibleRows: s.visibleRows,
    scrollable,
    inset,
    grid: rect(gridX, gridY, s.columns * G.pitch, rows * G.pitch),
    clip: rect(gridX, gridY, s.columns * G.pitch, visibleHeight),
    scrollbar: rect(right(inset) + (scrollable ? G.scrollbarGap : 0), inset.y, scrollable ? G.scrollbarWidth : 0, inset.h),
    grip: rect(width - G.gripInset - G.gripSize, height - G.gripInset - G.gripSize, G.gripSize, G.gripSize),
  };
}

/** UixResizeHandle as strings: 'none' | 'right' | 'bottom' | 'corner'. */
export function slotGridHitTest(g, x, y) {
  const G = SLOT_GRID_DIALOG;
  if (!Number.isFinite(x) || !Number.isFinite(y) || x < 0 || y < 0 || x >= g.width || y >= g.height || y < DIALOG_SHELL.titleBarHeight) return 'none';
  const r = x >= g.width - G.edgeHitSize;
  const b = y >= g.height - G.edgeHitSize;
  if ((x >= g.width - G.cornerHitSize && y >= g.height - G.cornerHitSize) || (r && b)) return 'corner';
  return r ? 'right' : b ? 'bottom' : 'none';
}

export function naturalWidth(columns, withScrollbar) {
  const G = SLOT_GRID_DIALOG;
  const D = DIALOG_SHELL;
  const c = clamp(columns | 0, 1, G.maxCount);
  return 2 * D.padding + 2 * D.insetPadding + c * G.pitch - G.slotPadding + (withScrollbar ? G.scrollbarGap + G.scrollbarWidth : 0);
}

function wholeSlots(available) {
  if (!Number.isFinite(available)) return 1;
  return clamp(Math.floor(available / SLOT_GRID_DIALOG.pitch + 0.5), 1, SLOT_GRID_DIALOG.maxCount);
}

export function columnsForWidth(width, withScrollbar) {
  const G = SLOT_GRID_DIALOG;
  const D = DIALOG_SHELL;
  return wholeSlots(width - 2 * D.padding - 2 * D.insetPadding - (withScrollbar ? G.scrollbarGap + G.scrollbarWidth : 0) + G.slotPadding);
}

export function visibleRowsForHeight(height) {
  const D = DIALOG_SHELL;
  return wholeSlots(height - D.contentTop - D.padding - 2 * D.insetPadding + SLOT_GRID_DIALOG.slotPadding);
}

export function fitGridInto(slotCount, size, maxWidth, maxHeight) {
  let s = clampGridSize(slotCount, size);
  if (Number.isFinite(maxWidth) && maxWidth > 0) {
    while (s.columns > 1 && slotGridGeometry(slotCount, s).width > maxWidth) s = clampGridSize(slotCount, { ...s, columns: s.columns - 1 });
  }
  if (Number.isFinite(maxHeight) && maxHeight > 0) {
    while (s.visibleRows > 1 && slotGridGeometry(slotCount, s).height > maxHeight) s = clampGridSize(slotCount, { ...s, visibleRows: s.visibleRows - 1 });
  }
  return s;
}

/** UixSlotGridDialogLayout.Snap: the grid size while dragging `handle` by (dx, dy) from `start`. */
export function snapGridSize(slotCount, start, handle, dx, dy, maxWidth = Infinity, maxHeight = Infinity) {
  const from = clampGridSize(slotCount, start);
  if (handle === 'none') return from;
  const g = slotGridGeometry(slotCount, from);
  const horizontal = handle === 'right' || handle === 'corner';
  const vertical = handle === 'bottom' || handle === 'corner';
  const rows = vertical ? visibleRowsForHeight(g.height + fin(dy)) : from.visibleRows;
  let result;
  if (horizontal) {
    const width = naturalWidth(from.columns, g.scrollable) + fin(dx);
    result = clampGridSize(slotCount, { columns: columnsForWidth(width, false), visibleRows: rows });
    if (slotGridGeometry(slotCount, result).scrollable) result = clampGridSize(slotCount, { columns: columnsForWidth(width, true), visibleRows: rows });
  } else {
    result = clampGridSize(slotCount, { columns: from.columns, visibleRows: rows });
  }
  return fitGridInto(slotCount, result, maxWidth, maxHeight);
}

// ---------- machines (UixMachineDialogLayout) ----------

const M = MACHINE_DIALOG;
const slotAt = (x, y) => rect(M.padding + x, M.padding + y, M.pitch, M.pitch);

function progressBetween(rowTop) {
  return rect(M.padding + M.progressLeft, M.padding + rowTop + centerUnscaled(M.slotSize, M.progressHeight), M.progressRight - M.progressLeft,
    M.progressHeight);
}

export function quernLayout() {
  return {
    width: M.outputSlotX + M.pitch + 2 * M.padding,
    height: M.contentTop + M.pitch + 2 * M.padding,
    inputSlot: slotAt(0, M.contentTop),
    outputSlot: slotAt(M.outputSlotX, M.contentTop),
    progress: progressBetween(M.contentTop),
  };
}

/** Port of UixMixingBowlLayout.Compute (A Culinary Artillery mixing bowl): preview well, 6 ingredient slots, pot / arrow / output row. */
export function mixingBowlLayout() {
  const B = MIXING_BOWL;
  const rowWidth = B.ingredientColumns * M.pitch;
  const preview = rect(M.padding, M.padding + M.contentTop, rowWidth - (M.pitch - M.slotSize), B.previewHeight);
  const ingredientSlots = rect(M.padding, preview.y + preview.h + B.previewGap, rowWidth, M.pitch);
  const machineTop = ingredientSlots.y + ingredientSlots.h + B.machineRowGap;
  const potSlot = rect(M.padding + B.potColumn * M.pitch, machineTop, M.pitch, M.pitch);
  const outputSlot = rect(M.padding + B.outputColumn * M.pitch, machineTop, M.pitch, M.pitch);
  const progressLeft = potSlot.x + M.slotSize + B.progressGap;
  const progress = rect(progressLeft, machineTop + centerUnscaled(M.slotSize, M.progressHeight),
    Math.max(0, outputSlot.x - B.progressGap - progressLeft), M.progressHeight);
  return { width: rowWidth + 2 * M.padding, height: outputSlot.y + outputSlot.h + M.padding, preview, ingredientSlots, potSlot, outputSlot, progress };
}

/**
 * Port of UixRecipePreviewLayout.Compute (render px; scale 1 in the playground): text box and lock badge inside the well. The badge sits at
 * the right end, vertically centred; the text wraps badgeGap before it.
 */
export function recipePreviewGeometry(well, badgeWidth, badgeHeight, locked, scale = 1) {
  const s = safeScale(scale);
  const f = (v) => (Number.isFinite(v) ? v : 0);
  const x = f(well.x);
  const y = f(well.y);
  const w = Math.max(0, f(well.w));
  const h = Math.max(0, f(well.h));
  const padX = Math.min(Math.floor(RECIPE_PREVIEW.paddingX * s), Math.floor(w * 0.5));
  const padY = Math.min(Math.floor(RECIPE_PREVIEW.paddingY * s), Math.floor(h * 0.5));
  const left = x + padX;
  const top = y + padY;
  const right = x + w - padX;
  const innerHeight = Math.max(0, h - 2 * padY);
  let bw = Math.max(0, f(badgeWidth));
  let bh = Math.max(0, f(badgeHeight));
  if (!locked || bw <= 0 || bh <= 0) return { text: rect(left, top, Math.max(0, right - left), innerHeight), badge: rect(0, 0, 0, 0), hasBadge: false };
  bw = Math.min(Math.ceil(bw), Math.max(0, right - left));
  bh = Math.min(Math.ceil(bh), innerHeight);
  const badge = rect(right - bw, top + Math.floor((innerHeight - bh) * 0.5), bw, bh);
  const textRight = Math.max(left, badge.x - Math.floor(RECIPE_PREVIEW.badgeGap * s));
  return { text: rect(left, top, textRight - left, innerHeight), badge, hasBadge: true };
}

/**
 * Port of UixMixingBowlCompat.ParsePreview / MatchesTemplate: A Culinary Artillery's recipe text to { kind: 'empty' | 'recipe' | 'error',
 * locked, text }.
 */
export function parseMixingBowlText(text, lockedPrefix = '(Locked) ', errorTemplate = 'The item ratios are wrong for {0}') {
  let body = text ?? '';
  let locked = false;
  const marker = (lockedPrefix ?? '').trim();
  const trimmed = body.trimStart();
  if (marker.length > 0 && trimmed.startsWith(marker)) {
    locked = true;
    body = trimmed.slice(marker.length);
  }
  body = body.trim();
  if (body.length === 0) return { kind: 'empty', locked, text: '' };
  return { kind: matchesTemplate(body, errorTemplate) ? 'error' : 'recipe', locked, text: body };
}

export function matchesTemplate(text, template) {
  const t = (text ?? '').trim();
  const p = (template ?? '').trim();
  if (t.length === 0 || p.length === 0) return false;
  const slot = p.indexOf('{0}');
  if (slot < 0) return t === p;
  const head = p.slice(0, slot);
  const tail = p.slice(slot + 3);
  if (head.length === 0 && tail.length === 0) return false;
  return t.length >= head.length + tail.length && t.startsWith(head) && t.endsWith(tail);
}

/** UixMachineDialogLayout.Barrel; sealRequired = the measured Seal button (0 = not measured): sealWidth grown to it, up to sealGap short of the
 * meter. */
export function barrelLayout(sealRequired = 0) {
  const input = slotAt(0, M.contentTop);
  const seal = rect(M.padding, bottom(input) + M.sealGap, Math.min(rowGrow(M.sealWidth, sealRequired), M.barrelMeterX - M.sealGap), M.sealHeight);
  const meter = rect(M.padding + M.barrelMeterX, M.padding + M.contentTop, M.barrelMeterWidth, M.barrelContentHeight);
  const panel = rect(M.padding + M.barrelPanelX, M.padding + M.contentTop, M.barrelPanelWidth, M.barrelContentHeight);
  const ti = M.barrelTextInset;
  const contentWidth = right(panel) - M.padding;
  const contentHeight = Math.max(bottom(meter), bottom(panel)) - M.padding;
  return {
    width: contentWidth + 2 * M.padding,
    height: contentHeight + 2 * M.padding,
    inputSlot: input,
    sealButton: seal,
    meter,
    contentPanel: panel,
    contentText: rect(panel.x + ti, panel.y + ti, panel.w - 2 * ti, panel.h - 2 * ti),
  };
}

export function firepitLayout(cookingSlotCount, haveCookingContainer) {
  const count = clamp(cookingSlotCount | 0, 0, M.maxSlotCount);
  const spacingRows = Math.floor(count / M.firepitCookingColumns);
  const rows = Math.floor((count + M.firepitCookingColumns - 1) / M.firepitCookingColumns);
  const rowsTop = M.firepitCookingTop + spacingRows * M.pitch + M.firepitCookingGap;
  const ore = slotAt(0, rowsTop);
  const fuel = slotAt(0, rowsTop + M.firepitFuelOffset);
  const progress = progressBetween(rowsTop);
  const flame = rect(M.padding, ore.y + M.flameTop, M.slotSize, M.flameHeight);
  return {
    width: M.firepitContentWidth + 2 * M.padding,
    height: bottom(fuel) - M.padding + 2 * M.padding,
    hasCookingSlots: haveCookingContainer && count > 0,
    cookingColumns: M.firepitCookingColumns,
    cookingRows: rows,
    cookingSlots: rect(M.padding, M.padding + M.firepitCookingTop, M.firepitCookingColumns * M.pitch, rows * M.pitch),
    oreSlot: ore,
    fuelSlot: fuel,
    outputSlot: slotAt(M.outputSlotX, rowsTop),
    outputText: rect(M.padding, M.padding + M.contentTop, M.firepitContentWidth, M.firepitOutputTextHeight),
    oreTemperature: rect(progress.x, bottom(progress) + M.temperatureGap, progress.w, M.temperatureHeight),
    fuelTemperature: rect(M.padding + M.progressLeft, fuel.y + centerUnscaled(M.slotSize, M.temperatureHeight), M.fuelTemperatureWidth, M.temperatureHeight),
    flame,
    progress,
  };
}

/** UixMachineDialogLayout.ProgressArrow: { track, head }. */
export function progressArrow(r) {
  const w = Math.max(0, fin(r.w));
  const h = Math.max(0, fin(r.h));
  const head = Math.min(Math.min(h, M.arrowHeadSize), w);
  // R9: head floor-centred; the track centred on the head, taking its parity when both are whole (C# ProgressArrow).
  const headTop = fin(r.y) + centerUnscaled(h, head);
  let trackH = Math.min(h, M.arrowTrackHeight);
  if (Number.isInteger(head) && Number.isInteger(trackH) && trackH > 0 && (head - trackH) % 2 !== 0) trackH -= 1;
  return {
    track: rect(fin(r.x), headTop + (head - trackH) / 2, Math.max(0, w - head - M.arrowHeadGap), trackH),
    head: rect(fin(r.x) + w - head, headTop, head, head),
  };
}

/** UixMachineDialogLayout.FlameGauge: { iconCenterX, iconCenterY, iconSize, bar }. */
export function flameGauge(r) {
  const w = Math.max(0, fin(r.w));
  const h = Math.max(0, fin(r.h));
  const icon = Math.max(0, Math.min(Math.min(w, h - M.flameBarHeight - M.flameGap), M.flameIconSize));
  const gap = icon > 0 ? M.flameGap : 0;
  const barH = Math.min(M.flameBarHeight, h);
  const top = fin(r.y) + Math.max(0, centerUnscaled(h, icon + gap + barH));
  const barW = Math.max(0, w - 2 * M.flameBarInset);
  return {
    iconCenterX: fin(r.x) + w / 2,
    iconCenterY: top + icon / 2,
    iconSize: icon,
    bar: rect(fin(r.x) + centerUnscaled(w, barW), top + icon + gap, barW, barH),
  };
}

// ---------- selectors (UixSelectorDialogLayout) ----------

const SD = SELECTOR_DIALOG;

/**
 * UixSelectorDialogLayout.RowOffset (STYLE-GUIDE §7.6): left offset of a slot row rowWidth wide (last pitch ends in slotPadding
 * undrawn padding) in a content column; 0 when the row sets the width, else its visible slots centred.
 */
export function rowOffset(contentWidth, rowWidth, slotPadding) {
  if (!(rowWidth > 0) || !(contentWidth > rowWidth) || !Number.isFinite(contentWidth)) return 0;
  const visible = rowWidth - (slotPadding > 0 ? Math.min(slotPadding, rowWidth) : 0);
  return Math.max(0, centerUnscaled(contentWidth, visible));
}

/** UixSelectorDialogLayout.ToolMode: { width, height, columns, lines, name, gridOffsetX, line(k, n) }. */
export function toolModeLayout(lineItemCounts, maxNameWidth) {
  const counts = lineItemCounts ?? [];
  let columns = 1;
  for (const c of counts) columns = Math.max(columns, clamp(c | 0, 0, SD.maxCount));
  const lines = Math.max(1, counts.length);
  const nameWidth = Number.isFinite(maxNameWidth) ? Math.max(0, maxNameWidth) : 0;
  const contentWidth = Math.max(columns * SD.pitch, nameWidth + 1);
  const linesHeight = lines * SD.pitch + (lines - 1) * SD.toolModeLineGap;
  const name = rect(SD.toolModePadding, SD.toolModePadding + linesHeight + SD.toolModeNameGap, contentWidth, SD.toolModeNameHeight);
  const gridOffsetX = rowOffset(contentWidth, columns * SD.pitch, SD.pitch - 48);
  return {
    width: contentWidth + 2 * SD.toolModePadding,
    height: bottom(name) + SD.toolModePadding,
    columns,
    lines,
    name,
    gridOffsetX,
    line: (k, n) => rect(SD.toolModePadding + gridOffsetX, SD.toolModePadding + Math.max(0, k) * SD.toolModeLinePitch, Math.max(0, n) * SD.pitch, SD.pitch),
  };
}

/**
 * UixSelectorDialogLayout.RecipeSelector: at most recipeMaxVisibleRows rows show; with more the grid (all rows, unscrolled) scrolls
 * inside clip (the visible rows without the last trailing padding) and a scrollbar follows the inset. visibleRows, scrolls,
 * maxScroll (UixRecipeSelectorLayout.MaxScroll), clampScroll(o) and visibleRowRange(o) mirror the record's members.
 */
export function recipeSelectorLayout(recipeCount) {
  const count = clamp(recipeCount | 0, 1, SD.maxCount);
  const columns = Math.min(count, SD.recipeMaxColumns);
  const rows = Math.floor((count + columns - 1) / columns);
  const visibleRows = Math.min(rows, SD.recipeMaxVisibleRows);
  const scrolls = rows > visibleRows;
  const gridWidth = columns * SD.pitch;
  const gridHeight = rows * SD.pitch;
  const visibleGridHeight = visibleRows * SD.pitch;
  const scrollPart = scrolls ? SD.recipeScrollbarGap + SD.recipeScrollbarWidth : 0;
  const contentWidth = Math.max(SD.recipeMinContentWidth, gridWidth + 2 * SD.recipeInsetPadding + scrollPart);
  const insetWidth = contentWidth - scrollPart;
  const inset = rect(SD.recipePadding, SD.recipePadding + SD.recipeContentTop, insetWidth, visibleGridHeight + 2 * SD.recipeInsetPadding);
  const visibleWidth = gridWidth - (SD.pitch - 48);
  const grid = rect(inset.x + centerUnscaled(insetWidth, visibleWidth), inset.y + SD.recipeInsetPadding, gridWidth, gridHeight);
  const clip = scrolls ? rect(grid.x, grid.y, gridWidth, visibleGridHeight - (SD.pitch - 48)) : grid;
  const scrollbar = rect(inset.x + inset.w + (scrolls ? SD.recipeScrollbarGap : 0), inset.y, scrolls ? SD.recipeScrollbarWidth : 0, inset.h);
  const name = rect(SD.recipePadding, bottom(inset) + SD.recipeNameGap, contentWidth, SD.recipeNameHeight);
  const description = rect(SD.recipePadding, bottom(name) + SD.recipeTextGap, contentWidth, SD.recipeDescriptionHeight);
  const ingredient = rect(SD.recipePadding, bottom(description) + SD.recipeTextGap, contentWidth, SD.recipeIngredientHeight);
  const maxScroll = scrolls ? (rows - visibleRows) * SD.pitch : 0;
  const clampScroll = (o) => (Number.isNaN(o) ? 0 : Math.min(maxScroll, Math.max(0, o)));
  const visibleRowRange = (o) => {
    if (!scrolls) return { first: 0, end: rows };
    const sc = clampScroll(o);
    const first = clamp(Math.floor(sc / SD.pitch), 0, rows);
    return { first, end: clamp(Math.ceil((sc + clip.h) / SD.pitch), first, rows) };
  };
  return {
    width: contentWidth + 2 * SD.recipePadding, height: bottom(ingredient) + SD.recipePadding, columns, rows, visibleRows, scrolls,
    inset, grid, clip, scrollbar, name, description, ingredient, maxScroll, clampScroll, visibleRowRange,
  };
}

// ---------- world map (UixWorldMapSizing, UixMapSidebarLayout) ----------

/** UixWorldMapSizing.DialogSize with the BetterUIX spacer: (map + chrome). */
export const mapDialogSize = (map) => ({ w: map.w + MAP_SIZING.chromeWidth, h: map.h + MAP_SIZING.chromeHeight });

const SB = MAP_SIDEBAR;

export function sidebarWidth(widestLabel, headerTitleWidth) {
  const label = Number.isFinite(widestLabel) && widestLabel > 0 ? widestLabel : 0;
  const title = Number.isFinite(headerTitleWidth) && headerTitleWidth > 0 ? headerTitleWidth : 0;
  const row = 2 * SB.padding + SB.checkSize + SB.labelGap + label;
  const header = 2 * SB.padding + title + SB.labelGap + SB.chevronSize;
  return clamp(Math.ceil(Math.max(row, header)), SB.minWidth, SB.maxWidth);
}

export const sidebarRowTop = (i) => SB.padding + SB.headerHeight + SB.rowGap + Math.max(0, i) * (SB.rowHeight + SB.rowGap);

export function sidebarRowsHeight(count, collapsed) {
  const n = collapsed ? 0 : Math.max(0, count);
  return n === 0 ? 2 * SB.padding + SB.headerHeight : sidebarRowTop(n - 1) + SB.rowHeight + SB.padding;
}

export const sidebarExtrasHeight = (titleHeight, controlHeight) => SB.sectionGap + titleHeight + SB.extrasLabelGap + controlHeight + SB.padding;

export const sidebarExtrasControlTop = (titleHeight) => SB.sectionGap + titleHeight + SB.extrasLabelGap;

// ---------- Global restyle of legacy vanilla elements (tier B: UixLegacyScrollbarLayout, UixLegacySwitchLayout,
// UixLegacyStyles, UixSlotStyles.VanillaSlotTint) ----------

/** UixLegacyScrollbarLayout.ThumbWidth: unscaled thumb width for hover 0..1. */
export function legacyThumbWidth(compact, hover) {
  const h = clamp(fin(hover), 0, 1);
  const rest = compact ? LEGACY_SCROLLBAR.compactThumbWidth : SCROLLBAR.thumbWidth;
  const wide = compact ? LEGACY_SCROLLBAR.compactThumbHoverWidth : SCROLLBAR.thumbHoverWidth;
  return rest + (wide - rest) * h;
}

/** UixLegacyScrollbarLayout.Compute (scale 1): track + thumb inside vanilla's inner scrollbar rect. */
export function legacyScrollbarGeometry(inner, handlePosition, handleHeight, hover, compact) {
  const innerW = Math.max(0, inner.w);
  const innerH = Math.max(0, inner.h);
  // Whole px (R2, PX-11): width and left edge rounded half up (C# UixLegacyScrollbarLayout.Compute).
  const width = Math.min(Math.floor(innerW), roundHalfUp(legacyThumbWidth(compact, hover)));
  const x = roundHalfUp(inner.x + (innerW - width) / 2);
  const height = clamp(fin(handleHeight), 0, innerH);
  const top = clamp(fin(handlePosition), 0, Math.max(0, innerH - height));
  return {
    track: rect(x, inner.y, width, innerH),
    thumb: rect(x, inner.y + top, width, height),
    width,
    canScroll: innerH > fin(handleHeight) + 0.001,
  };
}

/** Vanilla GuiElementScrollbar.SetNewTotalHeight: handle height (min 10) for a visible / total ratio. */
export const vanillaHandleHeight = (innerHeight, visible, total) => Math.max(10, clamp(visible / total, 0, 1) * innerHeight);

/** UixLegacySwitchLayout.Compute: the compact switch track inside vanilla's switch square, and its unit. */
export function legacySwitchGeometry(x, y, size, padding) {
  const edge = Math.max(0, size);
  const pad = clamp(padding, 0, edge / 2);
  const inner = edge - 2 * pad;
  const unit = inner / FORM_SWITCH.switchWidth;
  const height = FORM_SWITCH.switchHeight * unit;
  return { track: rect(x + pad, y + (edge - height) / 2, inner, height), unit };
}

/** UixLegacySwitchLayout.Thumb. */
export function legacySwitchThumb(g, progress) {
  const size = FORM_SWITCH.switchThumbSize * g.unit;
  return rect(g.track.x + switchThumbX(clamp(progress, 0, 1)) * g.unit, g.track.y + FORM_SWITCH.switchThumbInset * g.unit, size, size);
}

/** UixLegacyStyles.InsetDarkness: vanilla paints black at 1 - brightness. */
export const insetDarkness = (brightness) => (Number.isFinite(brightness) ? clamp(1 - brightness, 0, 1) * LEGACY_STYLES.insetMaxDarkness : 0.15);

/** UixLegacyStyles.Inset fill (panel fill pulled toward the background and the well alpha), as a hex colour. */
export function legacyInsetFill(theme, brightness) {
  const fill = C.multiplyAlpha(C.parseHex(theme.colors['surface-raised']), 0.55);
  const d = insetDarkness(brightness);
  const dark = C.mix(fill, C.parseHex(theme.colors.background), d);
  return C.toHex(C.withAlpha(dark, fill.a + (Math.max(fill.a, SLOT_STYLE.wellAlpha) - fill.a) * d));
}

/** UixSlotStyles.VanillaSlotBack: the bridged GuiStyle.DialogSlotBackColor (middle of the well gradient). */
export function vanillaSlotBack(theme) {
  const bg = C.parseHex(theme.colors.background);
  const raised = C.parseHex(theme.colors['surface-raised']);
  return C.withAlpha(C.mix(bg, raised, SLOT_STYLE.wellTopMix * 0.5), SLOT_STYLE.wellAlpha);
}

/**
 * UixSlotStyles.VanillaSlotTint: the restyled fill of a vanilla slot with HexBackgroundColor (null hex = plain slot): the
 * colour composited over the slot back at the slot.tinted fill strength (no accent border on vanilla grids).
 */
export function vanillaSlotTint(theme, hex) {
  const back = vanillaSlotBack(theme);
  const color = hex ? C.tryParseHex(hex) : null;
  return C.toHex(color ? slotTintColor(back, color, SLOT_STYLE.backgroundTintAmount) : back);
}

// ---------- HUD (batch 2: UixHudPanelStyles, UixStatbarLayout / UixStatbarStyles, UixItemTooltipLayout, UixKeyHintLayout,
// UixIngameErrorLayout, UixIngameDiscoveryLayout); scale 1 ----------

const tok = (theme, key) => C.parseHex(theme.colors[key]);

/** UixHudPanelStyles.Panel fill for kind 'default' | 'light' (hex). */
export const hudPanelFill = (theme, kind = 'default') =>
  C.toHex(C.multiplyAlpha(tok(theme, 'surface'), kind === 'light' ? HUD_PANEL.lightFillAlpha : HUD_PANEL.fillAlpha));

/** UixHudPanelStyles.Panel border (hex). */
export const hudPanelBorder = (theme) => C.toHex(C.multiplyAlpha(tok(theme, 'border'), HUD_PANEL.borderAlpha));

/** UixStatbarLayout.Fraction: vanilla value / (max - min), clamped. */
export function statbarFraction(value, min, max) {
  const range = max - min;
  if (!Number.isFinite(value) || !Number.isFinite(range) || range <= 0) return 0;
  return clamp(value / range, 0, 1);
}

/** UixStatbarLayout.TickCount: min(50, (int)((max - min) / interval)) segments. */
export function statbarTickCount(min, max, interval) {
  const range = max - min;
  if (!Number.isFinite(range) || !Number.isFinite(interval) || range <= 0 || interval <= 0) return 0;
  const n = range / interval;
  return !Number.isFinite(n) || n >= HUD_STATBAR.maxTicks ? HUD_STATBAR.maxTicks : Math.max(0, Math.trunc(n));
}

/** UixStatbarLayout.TickRects (scale 1): one line at inner.w * i / count for i = 1 .. count - 1. */
export function statbarTickRects(inner, count) {
  if (count < 2 || !(inner.w > 0) || !(inner.h > 0)) return [];
  const w = line(HUD_STATBAR.tickWidth, 1);
  return Array.from({ length: count - 1 }, (_, k) => rect(roundHalfUp(inner.x + (inner.w * (k + 1)) / count - w / 2), inner.y, w, inner.h));
}

/** UixStatbarLayout.GhostFraction. */
export function statbarGhostFraction(valueFraction, previousFraction, previousSize) {
  const v = clamp(fin(valueFraction), 0, 1);
  const p = clamp(fin(previousFraction), 0, 1);
  return p <= v ? v : v + (p - v) * clamp(fin(previousSize), 0, 1);
}

/** UixStatbarLayout.Inner: the bar inset by the track border (borderWidth * scale, not rounded); size at least 0. */
export function statbarInner(bar, scale = 1) {
  const b = HUD_STATBAR.borderWidth * safeScale(scale);
  return rect(bar.x + b, bar.y + b, Math.max(0, bar.w - 2 * b), Math.max(0, bar.h - 2 * b));
}

/** UixStatbarLayout.Compute (scale 1): { track, inner, fill, ghost, future } (null = not drawn). */
export function statbarGeometry(bar, valueFraction, ghostFraction, futureDelta, rightToLeft) {
  return statbarGeometryIn(bar, statbarInner(bar, 1), valueFraction, ghostFraction, futureDelta, rightToLeft);
}

/** UixStatbarLayout.ComputeIn: the segments span the given fill area (one part of a split bar), track as given. */
export function statbarGeometryIn(track, innerRect, valueFraction, ghostFraction, futureDelta, rightToLeft) {
  const iw = Math.max(0, innerRect.w);
  const ih = Math.max(0, innerRect.h);
  const inner = rect(innerRect.x, innerRect.y, iw, ih);
  const v = clamp(fin(valueFraction), 0, 1);
  const seg = (from, to) => {
    const a = clamp(from, 0, 1);
    const c = clamp(to, 0, 1);
    return c <= a ? null : rect(rightToLeft ? right(inner) - c * iw : inner.x + a * iw, inner.y, (c - a) * iw, ih);
  };
  const m = HUD_STATBAR.minFraction;
  return {
    track,
    inner,
    fill: v > m ? seg(0, v) : null,
    ghost: ghostFraction != null && ghostFraction > m ? seg(v, ghostFraction) : null,
    future: futureDelta != null && Number.isFinite(futureDelta) && futureDelta > m ? seg(v, v + futureDelta) : null,
  };
}

/** UixStatbarLayout.AdvanceFlash: { shouldFlash, flashTime, alpha }. */
export function statbarFlash(shouldFlash, flashTime, dt) {
  if (!shouldFlash) return { shouldFlash: false, flashTime, alpha: 0 };
  let time = fin(flashTime) + HUD_STATBAR.flashSpeed * Math.max(0, fin(dt));
  let a = Math.sin(time);
  let flash = true;
  if (a < 0) {
    flash = false;
    time = 0;
  }
  if (time < Math.PI / 2) a = Math.min(1, a * HUD_STATBAR.flashRiseBoost);
  return { shouldFlash: flash, flashTime: time, alpha: clamp(a, 0, 1) };
}

/** UixStatbarStyles.BarColor for tone 'health' | 'food' | 'oxygen' | 'xp', or a custom hex kept as is (hex). */
export function statbarColor(theme, tone) {
  const S = HUD_STATBAR_STYLE;
  switch (tone) {
    case 'health': return C.toHex(C.withAlpha(tok(theme, 'danger'), 1));
    case 'food': return C.toHex(C.withAlpha(C.mix(tok(theme, 'warning'), tok(theme, 'success'), S.foodSuccessMix), 1));
    case 'oxygen': return C.toHex(C.withAlpha(C.mix(tok(theme, 'focus-ring'), C.WHITE, S.oxygenWhiteMix), 1));
    case 'xp': return C.toHex(C.withAlpha(tok(theme, 'warning'), 1));
    default: return tone;
  }
}

/** UixStatbarStyles paint for a bar colour (hex in): track, border, fill gradient, ghost, future, tick, flash ring + glow (hex). */
export function statbarPaint(theme, barHex) {
  const S = HUD_STATBAR_STYLE;
  const bar = C.parseHex(barHex);
  return {
    track: C.toHex(C.multiplyAlpha(tok(theme, 'background'), S.trackAlpha)),
    trackBorder: C.toHex(C.multiplyAlpha(tok(theme, 'shadow'), S.trackBorderAlpha)),
    fillFrom: C.toHex(C.lighten(bar, S.fillHighlight)),
    fillTo: C.toHex(C.darken(bar, S.fillShade)),
    ghost: C.toHex(C.mix(bar, C.WHITE, S.ghostWhiteMix)),
    future: C.toHex(C.multiplyAlpha(tok(theme, 'success'), S.futureAlpha)),
    tick: C.toHex(C.multiplyAlpha(tok(theme, 'shadow'), S.tickAlpha)),
    ring: C.toHex(C.withAlpha(C.mix(bar, C.WHITE, S.flashRingWhiteMix), 1)),
    glow: C.toHex(C.withAlpha(bar, S.flashGlowAlpha)),
  };
}

/** UixSatietySplitLayout.MinPartHeight: max(minPartPixels, round half up(minPartUnits * scale)) (2 at scale 1). */
export function satietySplitMinPart(scale = 1) {
  return Math.max(HUD_SATIETY_SPLIT.minPartPixels, roundHalfUp(HUD_SATIETY_SPLIT.minPartUnits * safeScale(scale)));
}

/**
 * UixSatietySplitLayout.Compute: { track, inner, strip, bar, isSplit }. Track = the bar (one track), inner = its fill area (statbarInner);
 * strip = top max(minPart, round half up(inner.h / stripParts)) of inner, bar = the rest of inner (10 px bar at scale 1: 3 + 5). Not split
 * (strip null, bar = inner) when the rest would be under minPart; an empty bar: inner and bar null.
 */
export function satietySplit(bar, scale = 1) {
  const ok = [bar.x, bar.y, bar.w, bar.h].every(Number.isFinite) && bar.w > 0 && bar.h > 0;
  if (!ok) return { track: bar, inner: null, strip: null, bar: null, isSplit: false };
  const inner = statbarInner(bar, scale);
  const min = satietySplitMinPart(scale);
  const strip = Math.max(min, roundHalfUp(inner.h / HUD_SATIETY_SPLIT.stripParts));
  const rest = inner.h - strip;
  if (rest < min || !(inner.w > 0)) return { track: bar, inner, strip: null, bar: inner, isSplit: false };
  return { track: bar, inner, strip: rect(inner.x, inner.y, inner.w, strip), bar: rect(inner.x, inner.y + strip, inner.w, rest), isSplit: true };
}

/** UixSatietySplitLayout.IsOnStrip: across the track, from its top edge down to the strip's bottom (left / top in, right / bottom out). */
export function satietySplitIsOnStrip(split, x, y) {
  return !!split?.isSplit && x >= split.track.x && x < right(split.track) && y >= split.track.y && y < split.strip.y + split.strip.h;
}

/**
 * UixDeficitFlash.Advance: each rise of the owner's flag (HydrateOrDiedrate toggles it every 2.5 s while the deficit is severe) starts one
 * vanilla flash pulse (statbarFlash from 0); ring only, no jitter. state = { ownerFlag, flashing, flashTime, alpha }.
 */
export function deficitFlash(state, ownerFlag, dt) {
  const prev = state ?? { ownerFlag: false, flashing: false, flashTime: 0, alpha: 0 };
  const start = ownerFlag && !prev.ownerFlag;
  const f = statbarFlash(prev.flashing || start, start ? 0 : prev.flashTime, dt);
  return { ownerFlag, flashing: f.shouldFlash, flashTime: f.flashTime, alpha: f.alpha };
}

/** UixHydrateOrDiedrateDeficitStyles.DefaultColor: HydrateOrDiedrate's orange made opaque (hex). */
export const hodDeficitDefaultColor = () => C.toHex(C.withAlpha(C.parseHex(HOD_DEFICIT_OWN_COLOR), 1));

/** The nutrition categories in UixNutritionCategory order (style class suffixes). */
export const NUTRITION_CATEGORIES = ['fruit', 'vegetable', 'grain', 'protein', 'dairy'];

/** UixNutritionBarLayout.Fraction: level / max clamped 0..1; max <= 0 or non-finite input -> 0. */
export function nutritionFraction(level, max) {
  if (!Number.isFinite(level) || !Number.isFinite(max) || max <= 0) return 0;
  return clamp(level / max, 0, 1);
}

/** UixNutritionBarLayout.Strip: under the satiety bar, flush, same x / width, max(minThickness, round(thickness * scale)) tall. */
export function nutritionStrip(bar, scale = 1) {
  const N = NUTRITION_BAR;
  const s = safeScale(scale);
  return rect(bar.x, bar.y + bar.h + N.gap * s, Number.isFinite(bar.w) ? Math.max(0, bar.w) : 0, Math.max(N.minThickness, roundHalfUp(N.thickness * s)));
}

/**
 * UixNutritionBarLayout.Compute: five segment rects (fruit .. dairy) laid end to end, boundaries = cumulative fraction / 5 of the
 * width rounded to whole pixels; rtl mirrors from the right edge (fruit rightmost). levels = [fruit, vegetable, grain, protein, dairy].
 */
export function nutritionSegments(strip, levels, max, rtl = false) {
  const n = NUTRITION_BAR.categoryCount;
  let sum = 0;
  let start = 0;
  const out = [];
  for (let i = 0; i < n; i++) {
    sum += nutritionFraction(levels[i] ?? 0, max);
    const end = roundHalfUp(strip.w * sum / n);
    out.push(rect(rtl ? strip.x + strip.w - end : strip.x + start, strip.y, end - start, strip.h));
    start = end;
  }
  return out;
}

/** UixNutritionBarStyles defaults (hex): { fruit, vegetable, grain, protein, dairy, track }. */
export function nutritionColors(theme) {
  const S = NUTRITION_BAR_STYLE;
  const one = (c) => C.toHex(C.withAlpha(c, 1));
  return {
    fruit: one(C.mix(tok(theme, 'danger'), tok(theme, 'primary'), S.fruitPrimaryMix)),
    vegetable: one(tok(theme, 'success')),
    grain: one(C.lighten(tok(theme, 'warning'), S.grainLighten)),
    protein: one(C.darken(C.mix(tok(theme, 'danger'), tok(theme, 'warning'), S.proteinWarningMix), S.proteinDarken)),
    dairy: one(C.lighten(tok(theme, 'focus-ring'), S.dairyLighten)),
    track: C.toHex(C.multiplyAlpha(tok(theme, 'background'), S.trackAlpha)),
  };
}

/** UixItemTooltipLayout.Well (scale 1): the preview well at the content origin, marginTop below it. */
export function itemTooltipWell(contentX, contentY, marginTop = 24, itemStackSize = 64) {
  const size = Math.floor(Math.max(0, itemStackSize) + ITEM_TOOLTIP.wellExtra);
  return rect(contentX, contentY + marginTop, size, size);
}

/** Style class of the item tooltip card (UixItemTooltipStyles.CardClass); the demo element carries it as data-uix-style. */
export const ITEM_TOOLTIP_CARD_CLASS = 'itemtooltip.card';

/**
 * UixItemTooltipStyles.Card (class default): the card.raised gradient (surface-raised lightened 0.02 -> surface-raised) with both
 * stops forced OPAQUE (alpha 1) at opacity 1; { from, to } hex. Opaque because in game the card writes depth over later composers
 * (STYLE-GUIDE "Depth writes"): a translucent override of the class shows the world through wherever another window lies under it.
 */
export function itemTooltipCardFill(theme) {
  const fill = tok(theme, 'surface-raised');
  const opaque = (c) => C.toHex(C.withAlpha(c, 1));
  return { from: opaque(C.lighten(fill, 0.02)), to: opaque(fill) };
}

/** UixKeyHintLayout.HasSeparator: a "+" only once the pen has moved past the line's first symbol position. */
export const hasSeparator = (penX, lineStart = 0) => penX > (Number.isFinite(lineStart) ? lineStart : 0);

/** UixKeyHintLayout.Chip (scale 1): vanilla HotkeyComponent.DrawHotkey geometry and advance. */
export function keyChip(x, y, textWidth, lineHeight, textHeight, plusWidth, symbolSpacing, leftRightPadding, lineStart = 0) {
  const plus = hasSeparator(x, lineStart);
  const plusX = x + symbolSpacing;
  const plusY = y + (lineHeight - textHeight) / 2 + 2;
  if (plus) x += plusWidth + 2 * symbolSpacing;
  return {
    hasPlus: plus,
    plusX,
    plusY,
    chip: rect(x + 1, y + 1, Math.trunc(textWidth + leftRightPadding * 2), lineHeight),
    textX: Math.trunc(x + 1 + leftRightPadding),
    textY: Math.trunc(y + (lineHeight - textHeight) / 2 + 1),
    advance: Math.trunc(x + symbolSpacing + textWidth + leftRightPadding * 2),
  };
}

/** UixKeyHintLayout.HelpContentStart / HelpPill (scale 1). */
export const helpContentStart = (hasItemWell) => (hasItemWell ? 0 : KEY_HINT.pillPaddingLeft);
export const helpPill = (contentEnd, drawY, lineHeight) =>
  rect(0, drawY, Math.max(0, contentEnd) + KEY_HINT.pillPaddingRight, lineHeight + KEY_HINT.pillExtraHeight);

/** UixKeyHintStyles: chip fill + border, "+" colour, pill fill (hex). */
export const keyHintPaint = (theme) => ({
  chip: C.toHex(C.multiplyAlpha(tok(theme, 'surface-raised'), KEY_HINT.chipFillAlpha)),
  chipBorder: theme.colors.border,
  plus: theme.colors['text-muted'],
  pill: C.toHex(C.multiplyAlpha(tok(theme, 'surface'), KEY_HINT.pillFillAlpha)),
});

/** UixIngameErrorLayout.Alpha. */
export function ingameErrorAlpha(elapsedMs) {
  const E = INGAME_ERROR;
  if (elapsedMs < 0 || elapsedMs >= E.visibleMs) return 0;
  const left = E.visibleMs - elapsedMs;
  return left >= E.fadeMs ? 1 : left / E.fadeMs;
}

/** UixIngameErrorLayout.Compute (scale 1): { toast, iconCenterX, iconCenterY, textX, textY }. */
export function ingameErrorGeometry(lane, textWidth, textHeight) {
  const E = INGAME_ERROR;
  const tw = Math.max(0, fin(textWidth));
  const th = Math.max(0, fin(textHeight));
  const width = Math.min(Math.max(0, lane.w), tw + 2 * E.paddingX + E.iconSize + E.iconGap);
  const height = Math.max(E.minHeight, th + 2 * E.paddingY);
  const toast = rect(roundHalfUp(lane.x + (lane.w - width) / 2), roundHalfUp(lane.y + (lane.h - height) / 2), roundHalfUp(width), roundHalfUp(height));
  const cy = toast.y + toast.h / 2;
  return {
    toast,
    iconCenterX: toast.x + E.paddingX + E.iconSize / 2,
    iconCenterY: cy,
    textX: roundHalfUp(toast.x + E.paddingX + E.iconSize + E.iconGap),
    textY: roundHalfUp(cy - th / 2),
  };
}

/** UixIngameErrorLayout.Toast paint: fill + border (hex). */
export const ingameErrorPaint = (theme) => ({
  fill: C.toHex(C.mix(C.multiplyAlpha(tok(theme, 'surface'), INGAME_ERROR.surfaceAlpha), tok(theme, 'danger'), INGAME_ERROR.dangerMix)),
  border: C.toHex(C.multiplyAlpha(tok(theme, 'danger'), INGAME_ERROR.borderAlpha)),
});

/** UixIngameDiscoveryLayout.CenteredTextX: (600 - 700) / 2. */
export const discoveryCenteredX = () => (INGAME_DISCOVERY.vanillaBoxWidth - INGAME_DISCOVERY.textBoxWidth) / 2;

/** UixIngameDiscoveryLayout.Rules (scale 1): the two rules flanking a line centred on (centerX, centerY). */
export function discoveryRules(centerX, centerY, textWidth) {
  const D = INGAME_DISCOVERY;
  const half = Math.max(0, fin(textWidth)) / 2;
  const h = line(D.ruleThickness, 1);
  const y = roundHalfUp(centerY - h / 2);
  return {
    left: rect(roundHalfUp(centerX - half - D.ruleGap - D.ruleWidth), y, D.ruleWidth, h),
    right: rect(roundHalfUp(centerX + half + D.ruleGap), y, D.ruleWidth, h),
  };
}

/** UixIngameDiscoveryLayout.TextColor / RuleColor (hex). */
export const discoveryTextColor = (theme) => C.toHex(C.withAlpha(C.mix(tok(theme, 'text'), tok(theme, 'warning'), INGAME_DISCOVERY.warningMix), 1));
export const discoveryRuleColor = (theme) => C.toHex(C.multiplyAlpha(tok(theme, 'warning'), INGAME_DISCOVERY.ruleAlpha));

/** UixTutorialHudLayout.StepFontSize: finished steps doneFontSize, the others fontSize. */
export const tutorialStepFontSize = (complete) => (complete ? TUTORIAL_HUD.doneFontSize : TUTORIAL_HUD.fontSize);

/** Style class of the boss bar name label (UixBossBarLabelStyles.LabelClass); the demo element carries it as data-uix-style. */
export const BOSS_BAR_LABEL_CLASS = 'bossbar.label';

/**
 * UixBossBarLabelStyles.Paint (class default, Opacity 1): { text, stroke } hex colours and the outline width in px at scale s
 * (theme text; theme shadow x strokeAlpha; line(strokeWidth, s), drawn under the glyph fill). Font: the theme's medium face at
 * the Sm size.
 */
export function bossBarLabelPaint(theme, s = 1) {
  const stroke = C.multiplyAlpha(tok(theme, 'shadow'), BOSS_BAR_LABEL.strokeAlpha);
  return {
    text: C.toHex(tok(theme, 'text')),
    stroke: C.toHex(stroke),
    strokeWidth: stroke.a > 0 ? line(BOSS_BAR_LABEL.strokeWidth, safeScale(s)) : 0,
  };
}

// ---------- cinematic title cards (UixTitleCardRules / UixTitleCardQueue / UixTitleCardLayout / UixTitleCardStyles) ----------

/** UixHudFadeRules.Ease: smoothstep 3p^2 - 2p^3 (NaN = 0). */
const smoothstep = (p) => {
  const v = Number.isNaN(p) ? 0 : clamp(p, 0, 1);
  return v * v * (3 - 2 * v);
};

/** UixTitleCardRules.Alpha: smoothstep in during 'fadeIn', 1 in 'hold', smoothstep down in 'fadeOut', 0 otherwise. */
export function titleCardAlpha(phase, progress) {
  const p = Number.isNaN(progress) ? 0 : clamp(progress, 0, 1);
  if (phase === 'fadeIn') return smoothstep(p);
  if (phase === 'hold') return 1;
  if (phase === 'fadeOut') return smoothstep(1 - p);
  return 0;
}

/** UixTitleCardRules.Rise: (1 - p)^3 * distance during 'fadeIn' (ease-out into place), else 0. */
export function titleCardRise(phase, progress, distance) {
  if (phase !== 'fadeIn' || !Number.isFinite(distance) || distance <= 0) return 0;
  const rest = 1 - (Number.isNaN(progress) ? 0 : clamp(progress, 0, 1));
  return rest * rest * rest * distance;
}

/**
 * One card's timeline at t seconds since it started (UixTitleCardQueue for a single card, then the gap): { phase, alpha, rise }.
 * motion = false snaps the fades and drops the rise (UixTitleCardTiming.WithMotion(false)); the hold and the gap stay.
 */
export function titleCardTimeline(t, motion = true) {
  const T = TITLE_CARD_TIMING;
  const fadeIn = motion ? T.defaultFadeInSeconds : 0;
  const fadeOut = motion ? T.defaultFadeOutSeconds : 0;
  const rise = motion ? T.defaultRiseUnits : 0;
  const phases = [['fadeIn', fadeIn], ['hold', T.defaultHoldSeconds], ['fadeOut', fadeOut], ['gap', T.defaultGapSeconds]];
  let rest = Math.max(0, fin(t));
  for (const [phase, duration] of phases) {
    if (duration > 0 && rest < duration) {
      const p = rest / duration;
      return { phase, alpha: titleCardAlpha(phase, p), rise: titleCardRise(phase, p, rise) };
    }
    rest -= duration;
  }
  return { phase: 'idle', alpha: 0, rise: 0 };
}

/** Seconds one card takes including the gap (the demo's loop period). */
export const titleCardCycleSeconds = () => TITLE_CARD_TIMING.defaultFadeInSeconds + TITLE_CARD_TIMING.defaultHoldSeconds
  + TITLE_CARD_TIMING.defaultFadeOutSeconds + TITLE_CARD_TIMING.defaultGapSeconds;

/**
 * UixTitleCardStyles.Paint (class defaults, scale s): hex colours { title, subtitle, shadow, rule, scrim }, the shadow offset (whole px),
 * the title size (theme 2xl x titleSizeFactor) and the subtitle size key ('lg').
 */
export function titleCardPaint(theme, s = 1) {
  const S = TITLE_CARD_STYLE;
  const shadow = C.multiplyAlpha(tok(theme, 'shadow'), S.shadowAlpha);
  const xxl = Number.parseFloat(theme.typography?.sizes?.['2xl'] ?? theme.typography?.sizes?.xxl) || 30;
  return {
    title: C.toHex(tok(theme, 'text')),
    subtitle: C.toHex(C.multiplyAlpha(tok(theme, 'text'), S.subtitleAlpha)),
    shadow: C.toHex(shadow),
    shadowOffset: shadow.a > 0 ? Math.max(1, roundHalfUp(S.shadowOffset * safeScale(s))) : 0,
    rule: C.toHex(C.multiplyAlpha(tok(theme, 'text-muted'), S.ruleAlpha)),
    scrim: C.toHex(C.multiplyAlpha(tok(theme, 'shadow'), S.scrimAlpha)),
    titleSize: xxl * S.titleSizeFactor,
  };
}

/** UixTitleCardLayout.MaxTextWidthPx. */
export const titleCardMaxTextWidth = (frameWidth, s = 1) => Math.max(1, Math.floor(Math.min(Math.max(0, fin(frameWidth)) * TITLE_CARD_LAYOUT.maxWidthFraction,
  TITLE_CARD_LAYOUT.maxWidthUnits * safeScale(s))));

/**
 * UixTitleCardLayout.Compute: { centerX, titleTop, ruleLeft, ruleRight, subtitleTop, scrimTop, scrimBottom } in px for a frame fw x fh,
 * the widest title line / summed title height / subtitle height (px), scale s and the remaining rise (unscaled).
 */
export function titleCardGeometry(fw, fh, titleWidth, titleHeight, subtitleHeight, s = 1, rise = 0) {
  const L = TITLE_CARD_LAYOUT;
  const sc = safeScale(s);
  const pos = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
  const [w, h, tw, th, sh] = [pos(fw), pos(fh), pos(titleWidth), pos(titleHeight), pos(subtitleHeight)];
  const ruleHeight = line(L.ruleThickness, sc);
  const ruleGap = roundHalfUp(L.ruleGap * sc);
  const subtitleGap = sh > 0 ? roundHalfUp(L.subtitleGap * sc) : 0;
  const blockHeight = th + ruleGap + ruleHeight + subtitleGap + sh;
  const blockTop = roundHalfUp(h * L.centerYFraction - blockHeight / 2);
  const shift = Number.isFinite(rise) && rise > 0 ? roundHalfUp(rise * sc) : 0;
  const centerX = roundHalfUp(w / 2);
  const titleTop = blockTop + shift;
  const ruleTop = titleTop + th + ruleGap;
  const half = roundHalfUp(clamp(tw * L.ruleWidthFactor, L.ruleMinWidth * sc, L.ruleMaxWidth * sc) / 2);
  const pad = roundHalfUp(L.scrimPadding * sc);
  const upperHeight = roundHalfUp((blockHeight + 2 * pad) / 2);
  return {
    centerX,
    titleTop,
    ruleLeft: rect(centerX - half, ruleTop, half, ruleHeight),
    ruleRight: rect(centerX, ruleTop, half, ruleHeight),
    subtitleTop: ruleTop + ruleHeight + subtitleGap,
    scrimTop: rect(0, blockTop - pad, w, upperHeight),
    scrimBottom: rect(0, blockTop - pad + upperHeight, w, blockHeight + 2 * pad - upperHeight),
  };
}

// ---------- cinematic transitions (UixCinematicFade / UixLetterbox / UixLetterboxLayout / UixCinematicStyles) ----------

/** UixLetterboxLayout.BarHeight: round(frameHeight x heightFraction x eased amount), whole px (frame-relative, not GUI-scaled). */
export function letterboxBarHeight(frameHeight, amount) {
  const h = Number.isFinite(frameHeight) && frameHeight > 0 ? frameHeight : 0;
  const a = Number.isNaN(amount) ? 0 : clamp(amount, 0, 1);
  return roundHalfUp(h * LETTERBOX_LAYOUT.heightFraction * a);
}

/**
 * The showcase demo timeline at t seconds since a trigger (UixCinematicDirector.ShowcaseFade + ShowcaseLetterbox fired together):
 * { fade, bars } = the fade layer alpha (fade to black over the death duration, hold, fade from black over the respawn duration;
 * UixCinematicFade, smoothstep) and the eased letterbox amount (in over letterboxIn while the showcase moment lasts, then out).
 * motion = false snaps every fade and the bars (UixCinematicTransitionTiming.WithMotion(false)); the hold and the moment length stay.
 */
export function cinematicDemoTimeline(t, motion = true) {
  const T = CINEMATIC_TIMING;
  const out = motion ? T.defaultDeathFadeSeconds : 0;
  const back = motion ? T.defaultRespawnFadeSeconds : 0;
  const barsIn = motion ? T.defaultLetterboxInSeconds : 0;
  const barsOut = motion ? T.defaultLetterboxOutSeconds : 0;
  const s = Math.max(0, fin(t));
  let fade = 0;
  if (s < out) fade = s / out;
  else if (s < out + T.defaultShowcaseHoldSeconds) fade = 1;
  else if (back > 0 && s < out + T.defaultShowcaseHoldSeconds + back) fade = 1 - (s - out - T.defaultShowcaseHoldSeconds) / back;
  const hold = T.defaultShowcaseLetterboxSeconds;
  let bars;
  if (s < hold) bars = barsIn > 0 ? Math.min(1, s / barsIn) : 1;
  else {
    const reached = barsIn > 0 ? Math.min(1, hold / barsIn) : 1;
    bars = barsOut > 0 ? Math.max(0, reached - (s - hold) / barsOut) : 0;
  }
  return { fade: smoothstep(fade), bars: smoothstep(bars) };
}

/** Seconds the demo loop takes (the longer of the fade-through and the letterbox moment plus its ease out, then a short rest). */
export const cinematicDemoCycleSeconds = () => Math.max(
  CINEMATIC_TIMING.defaultDeathFadeSeconds + CINEMATIC_TIMING.defaultShowcaseHoldSeconds + CINEMATIC_TIMING.defaultRespawnFadeSeconds,
  CINEMATIC_TIMING.defaultShowcaseLetterboxSeconds + CINEMATIC_TIMING.defaultLetterboxOutSeconds) + 1;

/** UixCinematicStyles (class defaults): hex colours { fade, letterbox } = theme shadow x fadeAlpha / letterboxAlpha. */
export function cinematicPaint(theme) {
  return {
    fade: C.toHex(C.multiplyAlpha(tok(theme, 'shadow'), CINEMATIC_STYLE.fadeAlpha)),
    letterbox: C.toHex(C.multiplyAlpha(tok(theme, 'shadow'), CINEMATIC_STYLE.letterboxAlpha)),
  };
}


// ---------- core windows (UixInventoryDialogLayout / UixCharacterDialogLayout / UixDeathScreenLayout) ----------

/**
 * UixInventoryDialogLayout.Compute: { width, height, slotCount, rows, visibleRows, scrollable, inset, grid, clip, scrollbar,
 * craftingGrid, outputSlot } for backpack slots WITHOUT the bag slots.
 */
export function inventoryDialogLayout(slotCount, visibleRows = INVENTORY_DIALOG.defaultVisibleRows) {
  const G = SLOT_GRID_DIALOG;
  const D = DIALOG_SHELL;
  const V = INVENTORY_DIALOG;
  const pad = D.insetPadding;
  const count = clamp(slotCount | 0, 0, G.maxCount);
  const rows = rowsFor(count, V.columns);
  const visible = clamp(visibleRows | 0, 1, G.maxCount);
  const visibleWidth = V.columns * G.pitch - G.slotPadding;
  const visibleHeight = visible * G.pitch - G.slotPadding;
  const inset = rect(D.padding, D.contentTop, visibleWidth + 2 * pad, visibleHeight + 2 * pad);
  const scrollbar = rect(right(inset) + G.scrollbarGap, D.contentTop, G.scrollbarWidth, inset.h);
  const craftX = right(scrollbar) + V.craftingGap;
  const craftingGrid = rect(craftX, D.contentTop + pad, V.craftingColumns * G.pitch, V.craftingColumns * G.pitch);
  const craftingBottom = craftingGrid.y + craftingGrid.h - G.slotPadding;
  const outputSlot = rect(craftX + Math.floor((V.craftingColumns - 1) / 2) * G.pitch, craftingBottom + V.outputGap, G.pitch, G.pitch);
  const arrowCenterX = outputSlot.x + (G.pitch - G.slotPadding) / 2;
  const craftingArrow = rect(arrowCenterX - M.arrowHeadSize / 2, craftingBottom + V.craftingArrowGap, M.arrowHeadSize, V.craftingArrowLength);
  return {
    width: craftX + V.craftingColumns * G.pitch - G.slotPadding + D.padding,
    height: Math.max(bottom(inset), outputSlot.y + G.pitch - G.slotPadding) + D.padding,
    slotCount: count,
    rows,
    visibleRows: visible,
    scrollable: rows > visible,
    inset,
    grid: rect(D.padding + pad, D.contentTop + pad, V.columns * G.pitch, rows * G.pitch),
    clip: rect(D.padding + pad, D.contentTop + pad, V.columns * G.pitch, visibleHeight),
    scrollbar,
    craftingGrid,
    outputSlot,
    craftingArrow,
  };
}

/** UixInventoryDialogLayout.DownArrow: { track (shaft, top to the head centre), head (square at the bottom) }. */
export function downArrow(r) {
  const w = Math.max(0, fin(r.w));
  const h = Math.max(0, fin(r.h));
  const head = Math.min(Math.min(w, M.arrowHeadSize), h);
  const cx = fin(r.x) + w / 2;
  const trackW = Math.min(w, INVENTORY_DIALOG.craftingArrowShaftWidth);
  return {
    track: rect(cx - trackW / 2, fin(r.y), trackW, Math.max(0, h - head / 2)),
    head: rect(cx - head / 2, fin(r.y) + h - head, head, head),
  };
}

/** UixCharacterDialogLayout.ColumnsWidth: armour column (optional), left column, preview well, right column. */
export function characterColumnsWidth(showArmorSlots) {
  const C2 = CHARACTER_DIALOG;
  const slot = SLOT_GRID_DIALOG.pitch - SLOT_GRID_DIALOG.slotPadding;
  const width = slot + C2.columnGap + C2.insetWidth + C2.columnGap + slot;
  return showArmorSlots ? width + slot + C2.columnGap : width;
}

/** UixCharacterDialogLayout.ModTabArea: the mod tab handlers' parent, inset by the vanilla bleed, y 25 above the content. */
export function characterModTabArea(content) {
  const C2 = CHARACTER_DIALOG;
  const top = content.y - C2.vanillaTabContentTop;
  return rect(content.x + C2.vanillaTabBleed, top, Math.max(0, content.w - 2 * C2.vanillaTabBleed),
    Math.max(0, bottom(content) - C2.vanillaTabBleed - top));
}

/**
 * UixCharacterDialogLayout.Compute: { width, height, tabs, content, modTabArea, showArmorSlots, armorHead/Body/Legs, leftSlots, inset, rightSlots,
 * column } (column empty: the environment card follows the content).
 */
export function characterDialogLayout(tabsHeight, showArmorSlots) {
  const G = SLOT_GRID_DIALOG;
  const D = DIALOG_SHELL;
  const C2 = CHARACTER_DIALOG;
  const slot = G.pitch - G.slotPadding;
  const tabsH = Number.isFinite(tabsHeight) ? Math.max(0, tabsHeight) : 0;
  const columns = characterColumnsWidth(showArmorSlots);
  const contentWidth = Math.max(C2.contentWidth, Math.max(C2.modTabContentWidth + 2 * C2.vanillaTabBleed, columns));
  const columnsHeight = C2.slotRows * G.pitch - G.slotPadding;
  const contentHeight = Math.max(C2.contentHeight, columnsHeight);
  const tabs = rect(D.padding, D.contentTop, contentWidth, tabsH);
  const content = rect(D.padding, bottom(tabs) + C2.tabsContentGap, contentWidth, contentHeight);
  // The Character tab's block keeps its vanilla size, centred in the content both ways.
  let x = content.x + Math.floor((contentWidth - columns) / 2);
  const y = content.y + Math.max(0, Math.floor((contentHeight - columnsHeight) / 2));
  const empty = rect(0, 0, 0, 0);
  let armorHead = empty;
  let armorBody = empty;
  let armorLegs = empty;
  if (showArmorSlots) {
    armorHead = rect(x, y, G.pitch, G.pitch);
    armorBody = rect(x, y + C2.armorRowStep, G.pitch, G.pitch);
    armorLegs = rect(x, y + 2 * C2.armorRowStep, G.pitch, G.pitch);
    x += slot + C2.columnGap;
  }
  const inset = rect(x + slot + C2.columnGap, y, C2.insetWidth, columnsHeight);
  return {
    width: contentWidth + 2 * D.padding,
    height: bottom(content) + D.padding,
    tabs,
    content,
    modTabArea: characterModTabArea(content),
    showArmorSlots,
    armorHead,
    armorBody,
    armorLegs,
    leftSlots: rect(x, y, G.pitch, C2.slotRows * G.pitch),
    inset,
    rightSlots: rect(right(inset) + C2.columnGap, y, G.pitch, C2.slotRows * G.pitch),
    column: rect(0, 0, 0, 0),
  };
}

/**
 * UixCharacterDialogLayout.ComputeForCharacterTab (no screen limit): the fixed window when a hosted Character tab sizes it. areaW x areaH
 * (whole units up) at least MinCharacterTabArea; content = area + bleed on both sides, area top 25 above the content, bottom the bleed
 * above it; then characterWithColumn for frame (area-relative, or null).
 */
export function characterLayoutForCharacterTab(tabsHeight, showArmorSlots, areaW, areaH, frame = null) {
  const C2 = CHARACTER_DIALOG;
  const up = (v) => (Number.isFinite(v) && v > 0 ? Math.ceil(v) : 0);
  const w = Math.max(up(areaW), C2.minCharacterTabAreaWidth);
  const h = Math.max(up(areaH), C2.minCharacterTabAreaHeight);
  const min = characterDialogLayout(tabsHeight, showArmorSlots);
  const g = w === min.modTabArea.w && h === min.modTabArea.h ? min
    : characterDialogResized(min, w + 2 * C2.vanillaTabBleed, h - C2.vanillaTabContentTop + C2.vanillaTabBleed);
  return characterWithColumn(g, frame);
}

/**
 * UixCharacterDialogLayout.Build at another content size, from Compute's geometry: content, tabs, mod tab area and window resized, the
 * Character tab's block re-centred in the new content (same floors as Compute).
 */
function characterDialogResized(g, contentWidth, contentHeight) {
  const D = DIALOG_SHELL;
  const columns = characterColumnsWidth(g.showArmorSlots);
  const columnsHeight = g.inset.h;
  const dx = Math.floor((contentWidth - columns) / 2) - Math.floor((g.content.w - columns) / 2);
  const dy = Math.max(0, Math.floor((contentHeight - columnsHeight) / 2)) - Math.max(0, Math.floor((g.content.h - columnsHeight) / 2));
  const move = (r) => (r.w > 0 ? rect(r.x + dx, r.y + dy, r.w, r.h) : r);
  const content = rect(g.content.x, g.content.y, contentWidth, contentHeight);
  return {
    ...g,
    width: contentWidth + 2 * D.padding,
    height: bottom(content) + D.padding,
    tabs: rect(g.tabs.x, g.tabs.y, contentWidth, g.tabs.h),
    content,
    modTabArea: characterModTabArea(content),
    armorHead: move(g.armorHead),
    armorBody: move(g.armorBody),
    armorLegs: move(g.armorLegs),
    leftSlots: move(g.leftSlots),
    inset: move(g.inset),
    rightSlots: move(g.rightSlots),
  };
}

/** UixCharacterDialogLayout.WithColumn: the environment card's column = frame (area-relative) moved into the window, clipped to the content. */
export function characterWithColumn(g, frame) {
  if (!frame || !Number.isFinite(frame.x) || !Number.isFinite(frame.w) || frame.w <= 0) return g;
  const left = Math.max(g.content.x, g.modTabArea.x + frame.x);
  const r = Math.min(right(g.content), g.modTabArea.x + frame.x + frame.w);
  return r - left <= 0 ? g : { ...g, column: rect(left, g.content.y, r - left, g.content.h) };
}

/** UixCharacterDialogLayout.Viewport: the hosted tabs' scroll clip (content, bleed above it, scrollbar overhang right of it). */
export function characterViewport(g) {
  const C2 = CHARACTER_DIALOG;
  const c = g.content;
  return rect(c.x, c.y - C2.vanillaTabBleed, c.w + C2.scrollbarOverhang, c.h + C2.vanillaTabBleed);
}

/** UixCharacterDialogLayout.AreaInViewport: the mod tab area relative to the viewport's top-left. */
export function characterAreaInViewport(g) {
  const v = characterViewport(g);
  return rect(g.modTabArea.x - v.x, g.modTabArea.y - v.y, g.modTabArea.w, g.modTabArea.h);
}

/** UixCharacterDialogLayout.ScrollContentHeight: viewport top to the measured extent's bottom, at least the viewport height. */
export function characterScrollContentHeight(g, extentHeight) {
  const v = characterViewport(g);
  const h = Number.isFinite(extentHeight) ? Math.max(0, extentHeight) : 0;
  return Math.max(v.h, characterAreaInViewport(g).y + h);
}

/**
 * UixCharacterDialogLayout.ScrollContentWidth: viewport left to the measured extent's right plus the scrollbar overhang (the vertical thumb's
 * strip), at least the viewport width; it scrolls horizontally only when the content reaches past the content's right edge.
 */
export function characterScrollContentWidth(g, extentWidth) {
  const v = characterViewport(g);
  const w = Number.isFinite(extentWidth) ? Math.max(0, extentWidth) : 0;
  return Math.max(v.w, characterAreaInViewport(g).x + w + CHARACTER_DIALOG.scrollbarOverhang);
}

/** UixCombatOverhaulTabLayout.SlotsWidth: visible width of n slots in a row (the last slot's trailing padding excluded). */
export function coSlotsWidth(count) {
  return count <= 0 ? 0 : count * SLOT_GRID_DIALOG.pitch - SLOT_GRID_DIALOG.slotPadding;
}

/** UixCombatOverhaulSlotFlags with every optional group (the sample). Keys: vanillaArmor, misc, belt, backpack, gear[6]. */
export const CO_ALL_FLAGS = { vanillaArmor: true, misc: true, belt: true, backpack: true, gear: [true, true, true, true, true, true] };

const coAnyGear = (f) => f.gear.some(Boolean);
const coFirstColumn = (f) => f.vanillaArmor || f.misc;
const coAttachmentRow = (f) => f.belt || f.backpack;

/** UixCombatOverhaulTabLayout.ContainerSize: inner size (the wider of the columns and the attachment row) plus the edge gap on every side. */
export function coContainerSize(f) {
  const T = COMBAT_OVERHAUL_TAB;
  const slot = SLOT_GRID_DIALOG.pitch - SLOT_GRID_DIALOG.slotPadding;
  let columns = slot + T.columnGap + T.wellWidth + T.columnGap + slot;
  if (coFirstColumn(f)) columns += slot + T.columnGap;
  if (coAnyGear(f)) columns += T.columnGap + slot;
  const group = coSlotsWidth(T.attachmentSlots);
  const row = f.belt && f.backpack ? group + T.columnGap + group : coAttachmentRow(f) ? group : 0;
  const inner = Math.max(columns, row);
  const innerH = coSlotsWidth(T.columnRows) + (coAttachmentRow(f) ? T.rowGap + slot : 0);
  return { w: inner + 2 * T.edgeGap, h: innerH + 2 * T.edgeGap };
}

/**
 * UixCombatOverhaulTabLayout.Compute: { container, armorHead/Body/Legs, misc[3], leftSlots, well, rightSlots, gear[6], belt[4], backpack[4] }
 * with the panel's top-left at (x, y); missing groups are empty rects.
 */
export function coTabLayout(f, x, y) {
  const T = COMBAT_OVERHAUL_TAB;
  const G = SLOT_GRID_DIALOG;
  const slot = G.pitch - G.slotPadding;
  const empty = rect(0, 0, 0, 0);
  const size = coContainerSize(f);
  const container = rect(x, y, size.w, size.h);
  const left = x + T.edgeGap;
  const top = y + T.edgeGap;
  const innerRight = right(container) - T.edgeGap;
  const cell = (cx, row) => rect(cx, top + row * G.pitch, G.pitch, G.pitch);
  let cursor = left;
  let armorHead = empty; let armorBody = empty; let armorLegs = empty;
  const misc = [empty, empty, empty];
  if (coFirstColumn(f)) {
    if (f.vanillaArmor) { armorHead = cell(cursor, 0); armorBody = cell(cursor, 1); armorLegs = cell(cursor, 2); }
    if (f.misc) for (let i = 0; i < 3; i++) misc[i] = cell(cursor, 3 + i);
    cursor += slot + T.columnGap;
  }
  const leftSlots = rect(cursor, top, G.pitch, T.columnRows * G.pitch);
  cursor += slot + T.columnGap;
  const well = rect(cursor, top, T.wellWidth, coSlotsWidth(T.columnRows));
  cursor = right(well) + T.columnGap;
  const rightSlots = rect(cursor, top, G.pitch, T.columnRows * G.pitch);
  cursor += slot + T.columnGap;
  const gear = f.gear.map((on, i) => (on ? cell(cursor, i) : empty));
  const belt = [empty, empty, empty, empty];
  const backpack = [empty, empty, empty, empty];
  if (coAttachmentRow(f)) {
    const rowY = top + coSlotsWidth(T.columnRows) + T.rowGap;
    if (f.belt) for (let i = 0; i < T.attachmentSlots; i++) belt[i] = rect(left + i * G.pitch, rowY, G.pitch, G.pitch);
    if (f.backpack) {
      const rowX = f.belt ? innerRight - coSlotsWidth(T.attachmentSlots) : left;
      for (let i = 0; i < T.attachmentSlots; i++) backpack[i] = rect(rowX + i * G.pitch, rowY, G.pitch, G.pitch);
    }
  }
  return { container, armorHead, armorBody, armorLegs, misc, leftSlots, well, rightSlots, gear, belt, backpack };
}

/**
 * UixCombatOverhaulTabLayout.Window: the character window whose content is exactly the panel (at least the mod tab width plus the bleed;
 * UixCharacterDialogLayout.ComputeForContent) and the tab; column = the panel (the environment card follows it).
 */
export function coWindowLayout(tabsHeight, showArmorSlots, f) {
  const C2 = CHARACTER_DIALOG;
  const size = coContainerSize(f);
  const contentW = Math.ceil(Math.max(size.w, C2.modTabContentWidth + 2 * C2.vanillaTabBleed));
  const g = characterDialogResized(characterDialogLayout(tabsHeight, showArmorSlots), contentW, Math.ceil(size.h));
  const tab = coTabLayout(f, g.content.x, g.content.y);
  return { window: { ...g, column: tab.container }, tab };
}

/** UixCombatOverhaulArmorCompat.SlotId: their slot id of zone row z (0 Head .. 7 Feet) and slot column c (0 Outer, 1 Middle, 2 Skin); out of range -1. */
export function coArmorSlotId(zone, column) {
  const A = COMBAT_OVERHAUL_ARMOR;
  return zone >= 0 && zone < A.zones && column >= 0 && column < A.layers ? A.firstArmorSlotId + (A.layers - 1 - column) * A.zones + zone : -1;
}

/** UixCombatOverhaulArmorTabLayout.SlotsWidth / RowsHeight / ContentHeight: 150, 405, 487. */
export function coArmorSlotsWidth() {
  return COMBAT_OVERHAUL_ARMOR.layers * SLOT_GRID_DIALOG.pitch - SLOT_GRID_DIALOG.slotPadding;
}
export function coArmorRowsHeight() {
  return COMBAT_OVERHAUL_ARMOR.zones * SLOT_GRID_DIALOG.pitch - SLOT_GRID_DIALOG.slotPadding;
}
export function coArmorContentHeight() {
  const T = COMBAT_OVERHAUL_ARMOR_TAB;
  return T.edgeGap + T.headerHeight + T.rowGap + T.textHeight + T.legendGap + coArmorRowsHeight() + T.edgeGap;
}

/**
 * UixCombatOverhaulArmorTabLayout.Compute: the Armor tab with its panel's top-left at (x, y), exactly `width` wide (floored), at least
 * `minHeight` high. `m` = { tierLabelWidth, modeButtonWidth, labelColumnWidth } (measured). Returns { panel, tierLabel, tierSlider, modeButton,
 * bodyPartsLegend, layersLegend, damageLegends[3], damageLegendSpan, zoneLabels[8], slots[24] (zone * 3 + column), stats[24], statColumnWidth, fits }.
 */
export function coArmorTabLayout(x, y, width, minHeight, m) {
  const T = COMBAT_OVERHAUL_ARMOR_TAB;
  const A = COMBAT_OVERHAUL_ARMOR;
  const G = SLOT_GRID_DIALOG;
  const up = (v) => (Number.isFinite(v) && v > 0 ? Math.ceil(v) : 0);
  const sliderHeight = 20; // UixFormMetrics.SliderHeight
  const slot = G.pitch - G.slotPadding;
  const w = Number.isFinite(width) && width > 0 ? Math.floor(width) : 0;
  const left = x + T.edgeGap;
  const rightEdge = Math.max(left, x + w - T.edgeGap);
  const inner = rightEdge - left;
  const top = y + T.edgeGap;

  const tierWidth = Math.min(up(m.tierLabelWidth), inner);
  let buttonWidth = up(m.modeButtonWidth);
  const sliderX = left + tierWidth + T.tierLabelGap;
  let sliderWidth = rightEdge - T.columnGap - buttonWidth - sliderX;
  if (sliderWidth < T.minSliderWidth) {
    buttonWidth = Math.max(0, buttonWidth - (T.minSliderWidth - sliderWidth));
    sliderWidth = Math.max(0, rightEdge - T.columnGap - buttonWidth - sliderX);
  }
  const headerTextY = top + Math.floor((T.headerHeight - T.textHeight) / 2);
  const tierLabel = rect(left, headerTextY, tierWidth, T.textHeight);
  const tierSlider = rect(sliderX, top + Math.floor((T.headerHeight - sliderHeight) / 2), sliderWidth, sliderHeight);
  const modeButton = rect(rightEdge - buttonWidth, top, buttonWidth, T.headerHeight);

  const measuredLabel = Math.max(T.minLabelColumnWidth, up(m.labelColumnWidth));
  let labelWidth = measuredLabel;
  const statWidthFor = (label) => Math.floor(Math.max(0, rightEdge - (left + label + T.columnGap + coArmorSlotsWidth() + T.columnGap)) / A.statColumns);
  let statWidth = statWidthFor(labelWidth);
  if (statWidth < T.minStatWidth) {
    const deficit = (T.minStatWidth - statWidth) * A.statColumns;
    labelWidth = Math.max(T.minLabelColumnWidth, labelWidth - deficit);
    statWidth = statWidthFor(labelWidth);
  }
  const slotsX = left + labelWidth + T.columnGap;
  const statsX = slotsX + coArmorSlotsWidth() + T.columnGap;
  const fits = statWidth >= T.minStatWidth && labelWidth >= measuredLabel && sliderWidth >= T.minSliderWidth && buttonWidth >= up(m.modeButtonWidth);

  const legendY = top + T.headerHeight + T.rowGap;
  const bodyPartsLegend = rect(left, legendY, labelWidth, T.textHeight);
  const layersLegend = rect(slotsX, legendY, coArmorSlotsWidth(), T.textHeight);
  const damageLegends = [0, 1, 2].map((i) => rect(statsX + i * statWidth, legendY, statWidth, T.textHeight));
  const damageLegendSpan = rect(statsX, legendY, A.statColumns * statWidth, T.textHeight);

  const bodyTop = legendY + T.textHeight + T.legendGap;
  const textOffset = Math.floor((slot - T.textHeight) / 2);
  const zoneLabels = [];
  const slots = [];
  const stats = [];
  for (let zone = 0; zone < A.zones; zone++) {
    const rowY = bodyTop + zone * G.pitch;
    zoneLabels.push(rect(left, rowY + textOffset, labelWidth, T.textHeight));
    for (let c = 0; c < A.layers; c++) slots.push(rect(slotsX + c * G.pitch, rowY, G.pitch, G.pitch));
    for (let c = 0; c < A.statColumns; c++) stats.push(rect(statsX + c * statWidth, rowY + textOffset, statWidth, T.textHeight));
  }
  const height = Math.max(coArmorContentHeight(), up(minHeight));
  return { panel: rect(x, y, w, height), tierLabel, tierSlider, modeButton, bodyPartsLegend, layersLegend, damageLegends, damageLegendSpan,
    zoneLabels, slots, stats, statColumnWidth: statWidth, fits };
}

/** UixCombatOverhaulArmorTabLayout.InViewport: the tab viewport-relative (characterViewport), the panel on the window content. */
export function coArmorInViewport(g, m) {
  const v = characterViewport(g);
  return coArmorTabLayout(g.content.x - v.x, g.content.y - v.y, g.content.w, g.content.h, m);
}

/** UixCombatOverhaulArmorTabLayout.ScrollContentHeight: down to the panel's bottom, at least the viewport. */
export function coArmorScrollContentHeight(g, tab) {
  return Math.max(characterViewport(g).h, bottom(tab.panel));
}

/** UixCharacterStatsDrawerLayout.ToggleRect: the toggle tab just outside the host's right edge, vertically centred (floored). */
export function statsDrawerToggleRect(hostWidth, hostHeight) {
  const S = CHARACTER_STATS_DRAWER;
  const fin0 = (v) => (Number.isFinite(v) ? Math.max(0, v) : 0);
  return rect(fin0(hostWidth), Math.floor((fin0(hostHeight) - S.toggleHeight) / 2), S.toggleWidth, S.toggleHeight);
}

/**
 * UixCharacterStatsDrawerLayout.Compute: { width, height, viewport, contentHeight, scrollable, scrollbar, rows: [{ kind, row, label, value }], toggle }
 * for kinds 'header' | 'bar' | 'value' | 'note' (row rects in content coordinates, i.e. relative to the viewport at scroll 0).
 * extraContentHeight (default 0; negative / non-finite -> 0): room below the rows for rows other mods add through the vanilla
 * contract; counts for contentHeight and the scroll decision, the rows do not move.
 */
export function statsDrawerLayout(windowHeight, kinds, extraContentHeight = 0) {
  const S = CHARACTER_STATS_DRAWER;
  const G = SLOT_GRID_DIALOG;
  const p = S.padding;
  const height = Math.max(Number.isFinite(windowHeight) ? Math.max(0, windowHeight) : 0, 2 * p);
  const viewportHeight = height - 2 * p;
  const list = kinds ?? [];
  let contentHeight = 0;
  list.forEach((k, i) => { contentHeight += (k === 'header' ? S.headerHeight : S.rowHeight) + (k === 'header' && i > 0 ? S.sectionGap : 0); });
  contentHeight += Number.isFinite(extraContentHeight) ? Math.max(0, extraContentHeight) : 0;
  const scrollable = contentHeight > viewportHeight;
  const fullWidth = S.width - 2 * p;
  const contentWidth = scrollable ? fullWidth - G.scrollbarWidth - G.scrollbarGap : fullWidth;
  let y = 0;
  const rows = list.map((kind, i) => {
    if (kind === 'header' && i > 0) y += S.sectionGap;
    const h = kind === 'header' ? S.headerHeight : S.rowHeight;
    const row = rect(0, y, contentWidth, h);
    let out;
    if (kind === 'bar') out = { kind, row, label: { ...row, w: S.barLabelWidth }, value: rect(S.barLabelWidth + S.columnGap, y + (h - S.barHeight) / 2, Math.max(0, contentWidth - S.barLabelWidth - S.columnGap), S.barHeight) };
    else if (kind === 'value') out = { kind, row, label: { ...row, w: S.valueLabelWidth }, value: rect(S.valueLabelWidth + S.columnGap, y, Math.max(0, contentWidth - S.valueLabelWidth - S.columnGap), h) };
    else out = { kind, row, label: row, value: rect(0, 0, 0, 0) };
    y += h;
    return out;
  });
  return {
    width: S.width,
    height,
    viewport: rect(p, p, contentWidth, viewportHeight),
    contentHeight,
    scrollable,
    scrollbar: scrollable ? rect(S.width - p - G.scrollbarWidth, p, G.scrollbarWidth, viewportHeight) : rect(0, 0, 0, 0),
    rows,
    toggle: statsDrawerToggleRect(S.width, height),
  };
}

/**
 * UixCharacterStatsDrawerLayout.LabelBox: a row's label box (content coordinates), one rowHeight high; a heading's is the bottom
 * rowHeight of its taller row (mods lay out from these 20-unit boxes like vanilla's).
 */
export function statsDrawerLabelBox(row) {
  const S = CHARACTER_STATS_DRAWER;
  const top = row.kind === 'header' ? row.label.y + Math.max(0, row.label.h - S.rowHeight) : row.label.y;
  return rect(row.label.x, top, row.label.w, S.rowHeight);
}

/** UixCharacterStatsDrawerLayout.LabelTextOffset: a text line centred (floored) in a one-line box, top (0) in a box of two lines or more. */
export function statsDrawerLabelTextOffset(boxHeight, lineHeight) {
  const fin0 = (v) => (Number.isFinite(v) ? Math.max(0, v) : 0);
  const box = fin0(boxHeight);
  const line = fin0(lineHeight);
  if (line <= 0 || box >= 2 * line) return 0;
  return Math.max(0, Math.floor((box - line) / 2));
}

/** UixCharacterEnvironmentLayout.Parse: [{ label, value }] per non-blank line, split at the first ": " (or "\uff1a"); no separator = note (label ''). */
export function environmentParse(text) {
  if (!text || !text.trim()) return [];
  const out = [];
  for (const raw of text.split('\n')) {
    const line = raw.replace(/\r+$/, '').trim();
    if (!line) continue;
    const ascii = line.indexOf(': ');
    const wide = line.indexOf('\uff1a');
    const at = ascii < 0 ? wide : wide < 0 ? ascii : Math.min(ascii, wide);
    const length = at === ascii && ascii >= 0 ? 2 : 1;
    const label = at > 0 ? line.slice(0, at).trim() : '';
    out.push(label ? { label, value: line.slice(at + length).trim() } : { label: '', value: line });
  }
  return out;
}

/**
 * UixCharacterEnvironmentLayout.Compute for a character window geometry (characterDialogLayout) and its lines:
 * { windowHeight, panel, header, rows: [{ label, value }] } (window-relative; a note row's value spans the inner width).
 */
export function environmentLayout(window, lines) {
  const E = CHARACTER_ENVIRONMENT;
  const c = window.content;
  // The card follows the window's column (a hosted Character tab's frame, characterWithColumn), else the content.
  const col = window.column && window.column.w > 0 ? window.column : c;
  const innerWidth = Math.max(0, col.w - 2 * E.padding);
  const labelWidth = Math.min(E.labelWidth, innerWidth);
  const valueX = labelWidth + E.columnGap;
  const valueWidth = Math.max(0, innerWidth - valueX);
  const list = lines ?? [];
  const panel = rect(col.x, c.y + c.h + E.gap, col.w, 2 * E.padding + E.headerHeight + list.length * E.rowHeight);
  const x = panel.x + E.padding;
  const header = rect(x, panel.y + E.padding, innerWidth, E.headerHeight);
  const rows = list.map((line, i) => {
    const y = header.y + header.h + i * E.rowHeight;
    return line.label
      ? { label: rect(x, y, labelWidth, E.rowHeight), value: rect(x + valueX, y, valueWidth, E.rowHeight) }
      : { label: rect(x, y, 0, E.rowHeight), value: rect(x, y, innerWidth, E.rowHeight) };
  });
  return { windowHeight: panel.y + panel.h + DIALOG_SHELL.padding, panel, header, rows };
}

/** UixDeathScreenLayout.Actions: 'respawn' (lives left or unlimited), 'deleteWorld' (no lives, single player), 'rageQuit'. */
export function deathScreenActions(livesLeft, singleplayer) {
  const actions = [];
  if (livesLeft !== 0) actions.push('respawn');
  if (livesLeft === 0 && singleplayer) actions.push('deleteWorld');
  actions.push('rageQuit');
  return actions;
}

/** UixDeathScreenLayout.Width / OffsetY. */
export const deathCardWidth = (availableWidth) => (Number.isFinite(availableWidth)
  ? clamp(availableWidth - 2 * DEATH_SCREEN.screenMargin, DEATH_SCREEN.minCardWidth, DEATH_SCREEN.cardWidth) : DEATH_SCREEN.cardWidth);

export const deathOffsetY = (availableHeight, cardHeight) => (Number.isFinite(availableHeight) && Number.isFinite(cardHeight)
  ? clamp((availableHeight - cardHeight) / 2 - DEATH_SCREEN.screenMargin, 0, DEATH_SCREEN.preferredOffsetY) : DEATH_SCREEN.preferredOffsetY);

/** UixDeathScreenLayout.Compute: { width, height, offsetY, title, countdown, buttons: [{ action, rect }] } (frame in render px). */
export function deathScreenLayout(actions, titleHeight, countdownHeight, buttonHeight, frameWidth, frameHeight, guiScale = 1) {
  const S = DEATH_SCREEN;
  const scale = safeScale(guiScale);
  const cleanH = (v) => (Number.isFinite(v) ? Math.max(0, v) : 0);
  const width = deathCardWidth(frameWidth / scale);
  const content = Math.max(0, width - 2 * S.padding);
  const title = rect(S.padding, S.padding, content, cleanH(titleHeight));
  const countdown = rect(S.padding, bottom(title) + S.titleGap, content, cleanH(countdownHeight));
  const buttons = [];
  let y = bottom(countdown) + S.buttonsGap;
  actions.forEach((action, i) => {
    if (i > 0) y += S.buttonGap;
    buttons.push({ action, rect: rect(S.padding, y, content, cleanH(buttonHeight)) });
    y += cleanH(buttonHeight);
  });
  const height = (actions.length > 0 ? y : bottom(countdown)) + S.padding;
  return { width, height, offsetY: deathOffsetY(frameHeight / scale, height), title, countdown, buttons };
}

// ---------- Settings window (UixSettingsWindowLayout) ----------

/** UixSettingsWindowLayout.Size: the window size for an unscaled screen, clamped to [min, default]. */
export function settingsWindowSize(screenWidth, screenHeight) {
  const S = SETTINGS_WINDOW;
  const w = Number.isFinite(screenWidth) ? screenWidth - 2 * S.screenMargin : S.defaultWidth;
  const h = Number.isFinite(screenHeight) ? screenHeight - 2 * S.screenMargin : S.defaultHeight;
  const clamp = (v, lo, hi) => Math.min(Math.max(v, lo), hi);
  return { w: Math.floor(clamp(w, S.minWidth, S.defaultWidth)), h: Math.floor(clamp(h, S.minHeight, S.defaultHeight)) };
}

/**
 * UixSettingsWindowLayout.NavWidthFor: the left column for a page list that needs `preferred` (measured; rounded up), at least navWidth,
 * at most navMaxWidth and navMaxRatio of the window width. Not finite / <= 0 = not measured: navWidth.
 */
export function settingsNavWidth(windowWidth, preferred) {
  const S = SETTINGS_WINDOW;
  if (!Number.isFinite(preferred) || preferred <= 0) return S.navWidth;
  const win = Number.isFinite(windowWidth) && windowWidth > 0 ? windowWidth : 0;
  const max = Math.max(S.navWidth, Math.min(S.navMaxWidth, roundHalfUp(win * S.navMaxRatio)));
  return Math.min(Math.max(Math.ceil(preferred), S.navWidth), max);
}

/**
 * UixSettingsWindowLayout.Compute: search, page list, Back (left column) and the content area (window coordinates). navPreferred: the
 * width the measured page list needs (0 = not measured), see settingsNavWidth.
 */
export function settingsWindowLayout(screenWidth, screenHeight, navPreferred = 0) {
  const S = SETTINGS_WINDOW;
  const D = DIALOG_SHELL;
  const { w: width, h: height } = settingsWindowSize(screenWidth, screenHeight);
  const pad = D.padding;
  const top = D.contentTop;
  const bottom = height - pad;
  const navW = settingsNavWidth(width, navPreferred);
  const search = rect(pad, top, navW, S.searchHeight);
  const back = rect(pad, bottom - S.backHeight, navW, S.backHeight);
  const navTop = search.y + search.h + S.navGap;
  const nav = rect(pad, navTop, navW, Math.max(0, back.y - S.navGap - navTop));
  const contentX = pad + navW + S.columnGap;
  const content = rect(contentX, top, Math.max(0, width - pad - contentX), Math.max(0, bottom - top));
  return { width, height, search, nav, back, content };
}

/** UixSettingsWindowLayout.Viewport: the rows' viewport below a restart banner (0 = none). */
export function settingsViewport(content, bannerHeight) {
  if (!(bannerHeight > 0)) return content;
  const offset = Math.min(content.h, bannerHeight + SETTINGS_WINDOW.bannerGap);
  return rect(content.x, content.y + offset, content.w, content.h - offset);
}

/** Port of UixNavOverflow.Step: the scroll offset after one arrow click (one entry, aligned to entry tops, clamped). */
export function navOverflowStep(offset, direction, itemHeight, gap, viewportHeight, contentHeight) {
  const max = Math.max(0, contentHeight - viewportHeight);
  const current = Number.isFinite(offset) ? Math.min(Math.max(offset, 0), max) : 0;
  const pitch = Math.max(0, itemHeight) + Math.max(0, gap);
  if (!direction || pitch <= 0) return current;
  const index = current / pitch;
  const tol = NAV_OVERFLOW.endTolerance / pitch;
  const target = direction > 0 ? (Math.floor(index + tol) + 1) * pitch : (Math.ceil(index - tol) - 1) * pitch;
  return Math.min(Math.max(target, 0), max);
}

/** Port of UixSettingsWindowLayout.MultiLineLines: text lines + headroom, clamped; a longer text keeps every line (+1). */
export function settingsMultiLineLines(text) {
  const S = SETTINGS_WINDOW;
  const lines = (text ?? '').split(/\r\n|\r|\n/).length;
  if (lines >= S.multiLineMaxLines) return lines + 1;
  return Math.min(Math.max(lines + S.multiLineHeadroomLines, S.multiLineMinLines), S.multiLineMaxLines);
}

/** Port of UixSettingsWindowLayout.MultiLineFieldHeight: lines x line height + insets, rounded up to an even unit. */
export function settingsMultiLineFieldHeight(lines, lineHeight, insetsY) {
  const h = Math.ceil(Math.max(0, lines) * Math.max(0, lineHeight) + Math.max(0, insetsY));
  return h % 2 === 0 ? h : h + 1;
}

/** Port of UixSettingsWindowLayout.ViewportWithBar: the rows' viewport and the Save / Revert bar pinned under it. */
export function settingsViewportWithBar(content, bannerHeight, barHeight) {
  const viewport = settingsViewport(content, bannerHeight);
  if (!(barHeight > 0) || !Number.isFinite(barHeight)) return { viewport, bar: null };
  const bar = Math.min(barHeight, viewport.h);
  const rows = Math.max(0, viewport.h - bar - SETTINGS_WINDOW.actionBarGap);
  return { viewport: { ...viewport, h: rows }, bar: { x: viewport.x, y: viewport.y + viewport.h - bar, w: viewport.w, h: bar } };
}

/** UixSettingsWindowLayout.TextWidth. */
export const settingsTextWidth = (rowWidth) => Math.max(0, rowWidth - SETTINGS_WINDOW.controlWidth - SETTINGS_WINDOW.labelGap);

/**
 * UixSettingsWindowLayout.LayoutRows: items are { header: true } or { text, control, controlWidth?, full? } (unscaled heights);
 * returns { items: [{ row, text, control }], height }.
 */
export function settingsRowLayout(items, width) {
  const S = SETTINGS_WINDOW;
  width = Number.isFinite(width) ? Math.max(0, width) : 0;
  const textWidth = settingsTextWidth(width);
  const placed = [];
  let y = 0;
  let previousWasRow = false;
  items.forEach((item, i) => {
    if (item.header) {
      if (i > 0) y += S.sectionGap;
      const header = rect(0, y, width, S.sectionHeaderHeight);
      placed.push({ row: header, text: header, control: rect(0, 0, 0, 0) });
      y += S.sectionHeaderHeight;
      previousWasRow = false;
      return;
    }
    if (previousWasRow) y += S.rowGap;
    const text = Math.max(0, item.text ?? 0);
    if (item.stacked) {
      // Port of the stacked branch: text on top (less the reserve on its right), the field across the row below.
      const field = Math.max(0, item.control ?? 0);
      const reserve = Math.min(Math.max(item.reserve ?? 0, 0), width);
      const row = rect(0, y, width, text + S.stackedGap + field + 2 * S.rowPaddingY);
      placed.push({ row, text: rect(0, y + S.rowPaddingY, width - reserve, text), control: rect(0, y + S.rowPaddingY + text + S.stackedGap, width, field) });
      y += row.h;
      previousWasRow = true;
      return;
    }
    const control = item.full ? 0 : Math.max(0, item.control ?? 0);
    const inner = Math.max(text, control);
    const row = rect(0, y, width, inner + 2 * S.rowPaddingY);
    const textRect = rect(0, y + S.rowPaddingY + (inner - text) * 0.5, item.full ? width : textWidth, text);
    const cw = Math.min(S.controlWidth, Math.max(0, item.controlWidth > 0 ? item.controlWidth : S.controlWidth));
    const controlRect = item.full ? rect(0, 0, 0, 0) : rect(width - cw, y + S.rowPaddingY + (inner - control) * 0.5, cw, control);
    placed.push({ row, text: textRect, control: controlRect });
    y += row.h;
    previousWasRow = true;
  });
  return { items: placed, height: y };
}

// ---------- Text dialogs (UixTextDialogLayout) ----------

const tdSize = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
const tdClampInt = (v) => Math.min(Math.max(Number.isFinite(v) ? Math.trunc(v) : 0, 0), TEXT_DIALOG.maxBox);
const tdEmpty = () => rect(0, 0, 0, 0);

/**
 * UixTextDialogLayout.TextInput: editor = maxWidth + 4 x maxHeight - 2 in a field (insets {l, t, r, b}); ink row; Cancel / font size / Save.
 * cancelRequired / saveRequired: measured button widths (0 = not measured; design widths are minimums, the dialog widens: rowPlace).
 */
export function textInputDialogLayout(maxWidth, maxHeight, insets, controlHeight, inkLineHeight, cancelRequired = 0, saveRequired = 0) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const h = tdSize(controlHeight);
  const editorW = Math.max(1, tdClampInt(maxWidth) + T.editorExtraWidth);
  const editorH = Math.max(1, tdClampInt(maxHeight) - T.editorHeightTrim);
  const l = tdSize(insets.l);
  const t = tdSize(insets.t);
  const fieldW = editorW + l + tdSize(insets.r);
  const fieldH = editorH + t + tdSize(insets.b);
  const design = [T.textInputButtonWidth, T.fontSizeWidth, T.textInputButtonWidth];
  const required = [cancelRequired, T.fontSizeWidth, saveRequired];
  const cw = Math.max(fieldW, T.textInputMinContentWidth, rowTotal(rowGrow(design, required), T.buttonGap));
  const field = rect(P + Math.floor((cw - fieldW) / 2), DIALOG_SHELL.contentTop, fieldW, fieldH);
  const editor = rect(field.x + l, field.y + t, editorW, editorH);
  let y = bottom(field);
  const ink = tdSize(inkLineHeight);
  let inkSwatch = tdEmpty();
  let inkText = tdEmpty();
  if (ink > 0) {
    y += T.inkGap;
    inkSwatch = rect(P, y + Math.floor((ink - T.inkSwatchSize) / 2), T.inkSwatchSize, T.inkSwatchSize);
    inkText = rect(P + T.inkSwatchSize + T.inkSwatchGap, y, cw - T.inkSwatchSize - T.inkSwatchGap, ink);
    y += ink;
  }
  y += T.buttonsGap;
  const [cancel, fontSize, save] = rowPlace(design, required, 1, 1, P, y, cw, h, T.buttonGap);
  return { width: cw + 2 * P, height: y + h + P, field, editor, hasInk: ink > 0, inkSwatch, inkText, cancel, fontSize, save };
}

/** UixTextDialogLayout.SignPost: eight label + input rows, Cancel / Save (design widths grown to the measured ones, 0 = not measured). */
export function signPostLayout(labelWidth, inputHeight, buttonHeight, cancelRequired = 0, saveRequired = 0) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const lw = Math.min(tdSize(labelWidth), T.signPostMaxLabelWidth);
  const ih = tdSize(inputHeight);
  const bh = tdSize(buttonHeight);
  const labels = [];
  const inputs = [];
  let y = DIALOG_SHELL.contentTop;
  for (let i = 0; i < 8; i++) {
    labels.push(rect(P, y, lw, ih));
    inputs.push(rect(P + lw + T.signPostLabelGap, y, T.signPostInputWidth, ih));
    y += ih + (i < 7 ? T.signPostRowGap : 0);
  }
  const cw = lw + T.signPostLabelGap + T.signPostInputWidth;
  y += T.signPostButtonsGap;
  const [cancel, save] = rowPlace([T.signPostButtonWidth, T.signPostButtonWidth], [cancelRequired, saveRequired], 1, 1, P, y, cw, bh, T.buttonGap);
  return { width: cw + 2 * P, height: y + bh + P, labels, inputs, cancel, save };
}

/** UixTextDialogLayout.BookTextHeight: (maxLines (+2 for a paged read-only book)) x lineHeight + 1. */
export function bookTextHeight(lineHeight, maxLines, extraLines) {
  return (tdClampInt(maxLines) + (extraLines ? 2 : 0)) * tdSize(lineHeight) + 1;
}

function bookPageRow(y, cw, h, arrows) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const inner = T.bookNavButtonWidth + T.bookNavTextGap;
  return {
    previous: arrows ? rect(P, y, T.bookNavButtonWidth, h) : tdEmpty(),
    pageNumber: rect(P + inner, y, Math.max(0, cw - 2 * inner), h),
    next: arrows ? rect(P + cw - T.bookNavButtonWidth, y, T.bookNavButtonWidth, h) : tdEmpty(),
  };
}

/**
 * UixTextDialogLayout.ReadonlyBook: page well + rich text, page row, Close / Transcribe. closeRequired / transcribeRequired: measured
 * button widths (0 = not measured); the dialog widens (page centred) when the row needs it.
 */
export function readonlyBookLayout(lineHeight, maxLines, paged, transcribe, buttonHeight, closeRequired = 0, transcribeRequired = 0) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const h = tdSize(buttonHeight);
  const textH = bookTextHeight(lineHeight, maxLines, paged);
  const pageW = T.bookPageWidth + 2 * T.bookPagePaddingX;
  const design = transcribe ? [T.bookButtonWidth, T.bookWideButtonWidth] : [T.bookButtonWidth];
  const required = transcribe ? [closeRequired, transcribeRequired] : [closeRequired];
  const cw = Math.max(pageW, rowTotal(rowGrow(design, required), T.buttonGap));
  const page = rect(P + Math.floor((cw - pageW) / 2), DIALOG_SHELL.contentTop, pageW, textH + 2 * T.bookPagePaddingY);
  const text = rect(page.x + T.bookPagePaddingX, page.y + T.bookPagePaddingY, T.bookPageWidth, textH);
  let y = bottom(page) + T.bookNavGap;
  const row = bookPageRow(y, cw, h, paged);
  y += h + T.buttonsGap;
  const buttons = rowPlace(design, required, 1, transcribe ? 1 : 0, P, y, cw, h, T.buttonGap);
  return { width: cw + 2 * P, height: y + h + P, page, text, ...row, close: buttons[0], action: transcribe ? buttons[1] : tdEmpty() };
}

/**
 * UixTextDialogLayout.EditableBook: title input, text field around the 400-wide editor, page row, Cancel / Sign / Save.
 * cancelRequired / signRequired / saveRequired: measured button widths (0 = not measured); the dialog widens (field centred) when needed.
 */
export function editableBookLayout(lineHeight, maxLines, insets, inputHeight, buttonHeight, cancelRequired = 0, signRequired = 0, saveRequired = 0) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const h = tdSize(buttonHeight);
  const textH = bookTextHeight(lineHeight, maxLines, false);
  const l = tdSize(insets.l);
  const t = tdSize(insets.t);
  const fieldW = T.bookPageWidth + l + tdSize(insets.r);
  const design = [T.bookButtonWidth, T.bookButtonWidth, T.bookWideButtonWidth];
  const required = [cancelRequired, signRequired, saveRequired];
  const cw = Math.max(fieldW, rowTotal(rowGrow(design, required), T.buttonGap));
  const title = rect(P, DIALOG_SHELL.contentTop, cw, tdSize(inputHeight));
  const page = rect(P + Math.floor((cw - fieldW) / 2), bottom(title) + T.bookTitleGap, fieldW, textH + t + tdSize(insets.b));
  const text = rect(page.x + l, page.y + t, T.bookPageWidth, textH);
  let y = bottom(page) + T.bookNavGap;
  const row = bookPageRow(y, cw, h, true);
  y += h + T.buttonsGap;
  const [close, sign, action] = rowPlace(design, required, 1, 1, P, y, cw, h, T.buttonGap);
  return { width: cw + 2 * P, height: y + h + P, title, page, text, ...row, close, sign, action };
}

/** UixTextDialogLayout.JournalList: a well around the scroll viewport (list + UixScrollView.Gutter). */
export function journalListLayout(gutter) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const inset = DIALOG_SHELL.insetPadding;
  const viewport = rect(P + inset, DIALOG_SHELL.contentTop + inset, T.journalListWidth + gutter, T.journalListHeight);
  const panel = rect(P, DIALOG_SHELL.contentTop, viewport.w + 2 * inset, viewport.h + 2 * inset);
  return { width: panel.w + 2 * P, height: bottom(panel) + P, panel, viewport, listWidth: T.journalListWidth };
}

/**
 * UixTextDialogLayout.JournalReader: page 630 x 450, Previous Page / page number / Next Page; offset right of the list. previousRequired /
 * nextRequired: measured button widths (0 = not measured; design widths are minimums); the page number fills the room between.
 */
export function journalReaderLayout(buttonHeight, listWidth, previousRequired = 0, nextRequired = 0) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const h = tdSize(buttonHeight);
  const page = rect(P, DIALOG_SHELL.contentTop, T.journalPageWidth, T.journalPageHeight);
  const y = bottom(page) + T.journalNavGap;
  const [previous, next] = rowPlace([T.journalNavButtonWidth, T.journalNavButtonWidth], [previousRequired, nextRequired], 1, 1, P, y,
    T.journalPageWidth, h, 2 * T.journalNavTextGap);
  const numberX = previous.x + previous.w + T.journalNavTextGap;
  return {
    width: T.journalPageWidth + 2 * P, height: y + h + P, offsetX: T.journalListOffsetX + tdSize(listWidth) + T.journalWindowGap, page,
    previous, pageNumber: rect(numberX, y, Math.max(0, next.x - T.journalNavTextGap - numberX), h), next,
  };
}

/** UixTextDialogLayout.Confirm: the question (500 wide) and Cancel / Confirm (design widths grown to the measured ones, 0 = not measured). */
export function confirmLayout(textHeight, buttonHeight, cancelRequired = 0, confirmRequired = 0) {
  const T = TEXT_DIALOG;
  const P = DIALOG_SHELL.padding;
  const h = tdSize(buttonHeight);
  const text = rect(P, DIALOG_SHELL.contentTop, T.confirmTextWidth, tdSize(textHeight));
  const y = bottom(text) + T.confirmButtonsGap;
  const [cancel, confirm] = rowPlace([T.confirmButtonWidth, T.confirmButtonWidth], [cancelRequired, confirmRequired], 1, 1, P, y,
    T.confirmTextWidth, h, T.buttonGap);
  return { width: T.confirmTextWidth + 2 * P, height: y + h + P, text, cancel, confirm };
}

// ---------- Survival handbook (UixHandbookLayout / UixFlatListLayout; batch 6a) ----------

/** UixHandbookLayout (batch 6a survival handbook: overview and detail page in one frame, category tabs inside). */
export const HANDBOOK = {
  navWidth: 180,
  navMaxWidth: 248,
  navGap: 12,
  listWidth: 500,
  defaultListHeight: 500,
  maxListHeight: 4096,
  searchWidth: 230,
  categoryGap: 8,
  categoryWidth: 180,
  searchGap: 8,
  resultGap: 12,
  scrollbarGap: 4,
  scrollbarWidth: 14,
  buttonRowGap: 10,
  backWidth: 110,
  closeHandbookWidth: 150,
  overviewWidth: 130,
  closeWidth: 110,
  minNavTabHeight: 24,
};

/** UixFlatListLayout (vanilla GuiElementFlatList row geometry: 40 px rows, 5 px spacing, hover band 8 px above the row y). */
export const FLAT_LIST = {
  rowTopOffset: 5,
  cullMargin: 50,
  cellHeight: 40,
  cellSpacing: 5,
  yPad: 8,
};

/**
 * UixFlatListGroupLayout (a group header row of the flat list, e.g. the EvenBetterHandbook skin's result tiers): a divider across the
 * row (inset 2 px left / right) whose bottom edge is 4 px above the row band's bottom, the label (inset 10 px) 4 px above the divider;
 * the space above the label is the gap between the groups.
 */
export const FLAT_LIST_GROUP = {
  labelInsetX: 10,
  dividerBottomInset: 4,
  labelGap: 4,
  dividerInsetX: 2,
};

/** UixFlatListGroupStyles.GroupClass: the group header row's style class (label = text colour, divider = border). */
export const FLAT_LIST_GROUP_CLASS = 'flatlist.group';

/** UixFlatListStyles (hovered row: raised surface 75 %, border 60 %, inset 2 px). */
export const FLAT_LIST_STYLE = {
  hoverFillAlpha: 0.75,
  hoverBorderAlpha: 0.6,
  highlightInsetX: 2,
};

/**
 * UixHandbookLayout.Compute: nav column + Pause switch left, search / list well (overview) or page well (detail), button row. The
 * *Required widths are measured buttons (0 = not measured): design widths are minimums, fitted into the main column (rowPlace).
 * navPreferred: the width the measured category list (and Pause switch) needs (0 = not measured), see handbookNavWidth.
 */
export function handbookLayout(controlHeight, listHeight, backRequired = 0, closeHandbookRequired = 0, overviewRequired = 0, closeRequired = 0,
  navPreferred = 0) {
  const H = HANDBOOK;
  const P = DIALOG_SHELL.padding;
  const top = DIALOG_SHELL.contentTop;
  const ip = DIALOG_SHELL.insetPadding;
  const ch = tdSize(controlHeight);
  const lh = Math.min(tdSize(listHeight), H.maxListHeight);
  const navW = handbookNavWidth(navPreferred);
  const mainX = P + navW + H.navGap;
  const wellW = H.listWidth + 2 * ip;
  const mainW = wellW + H.scrollbarGap + H.scrollbarWidth;
  const wellH = lh + 2 * ip;
  const mainH = ch + H.searchGap + wellH;
  const wellY = top + ch + H.searchGap;
  const by = top + mainH + H.buttonRowGap;
  const scrollX = mainX + wellW + H.scrollbarGap;
  const right = mainX + mainW;
  const categoryX = mainX + H.searchWidth + H.categoryGap;
  const countX = categoryX + H.categoryWidth + H.resultGap;
  const listRow = rowPlace([H.backWidth, H.closeHandbookWidth], [backRequired, closeHandbookRequired], 1, 1, mainX, by, mainW, ch,
    GAP_ROLES.buttonRow);
  const pageRow = rowPlace([H.backWidth, H.overviewWidth, H.closeWidth], [backRequired, overviewRequired, closeRequired], 1, 1, mainX, by, mainW, ch,
    GAP_ROLES.buttonRow);
  return {
    width: right + P, height: by + ch + P,
    nav: rect(P, top, navW, mainH), pause: rect(P, by, navW, ch),
    search: rect(mainX, top, H.searchWidth, ch), categoryFilter: rect(categoryX, top, H.categoryWidth, ch), resultCount: rect(countX, top, Math.max(0, right - countX), ch),
    listWell: rect(mainX, wellY, wellW, wellH), list: rect(mainX + ip, wellY + ip, H.listWidth, lh), listScrollbar: rect(scrollX, wellY, H.scrollbarWidth, wellH),
    back: listRow[0].w <= pageRow[0].w ? listRow[0] : pageRow[0], closeHandbook: listRow[1],
    pageWell: rect(mainX, top, wellW, mainH), page: rect(mainX + ip, top + ip, H.listWidth, Math.max(0, mainH - 2 * ip)),
    pageScrollbar: rect(scrollX, top, H.scrollbarWidth, mainH),
    overview: pageRow[1], close: pageRow[2],
  };
}

/** UixHandbookCategoryFilter.AppliesTo: the item category filter works on Everything (null) and Blocks and Items ("stack"). */
export const handbookCategoryFilterApplies = (navCategoryCode) => navCategoryCode == null || navCategoryCode === 'stack';

/** UixHandbookLayout.NavWidthFor: the measured nav column (rounded up), navWidth .. navMaxWidth; not finite / <= 0 = navWidth. */
export const handbookNavWidth = (preferred) => (Number.isFinite(preferred) && preferred > 0
  ? Math.min(Math.max(Math.ceil(preferred), HANDBOOK.navWidth), HANDBOOK.navMaxWidth) : HANDBOOK.navWidth);

/** UixHandbookLayout.NavTabHeight: the theme's tab height unless the tabs do not fit the column (never below minNavTabHeight). */
export function handbookNavTabHeight(count, groupGaps, available, themeTabHeight, tabGap) {
  const theme = tdSize(themeTabHeight);
  if (count <= 0) return theme;
  const fit = Math.floor((tdSize(available) - tdSize(groupGaps) - tdSize(tabGap) * (count - 1)) / count);
  return Math.min(theme, Math.max(fit, HANDBOOK.minNavTabHeight));
}

/** UixFlatListLayout: render-pixel y of visible row n (vanilla 5 + list y + inside y + n * (cell + spacing)) at GUI scale 1, inside y = 3 + padding 5. */
export function flatListRowY(n, scroll = 0) {
  const F = FLAT_LIST;
  return F.rowTopOffset + (3 - scroll) + F.cellSpacing + n * (F.cellHeight + F.cellSpacing);
}

// ---------- Creative inventory (UixCreativeInventoryLayout; batch 7a) ----------

/** UixCreativeInventoryLayout (batch 7a creative inventory: tabs inside as a nav column, search row, resizable slot grid). */
export const CREATIVE_INVENTORY = {
  defaultColumns: 15,
  defaultVisibleRows: 9,
  minColumns: 8,
  maxColumns: 40,
  minVisibleRows: 3,
  maxVisibleRows: 40,
  vanillaTabsPerColumn: 16,
  minNavWidth: 130,
  maxNavWidth: 240,
  navGap: 10,
  searchWidth: 250,
  searchGap: 10,
  resultGap: 10,
  scrollbarGap: 4,
  scrollbarWidth: 14,
  minNavTabHeight: 24,
};

/** UixCreativeInventoryLayout.Clamp: columns / visible rows into their min..max. */
export const creativeClampSize = (size) => ({
  columns: clamp(size.columns, CREATIVE_INVENTORY.minColumns, CREATIVE_INVENTORY.maxColumns),
  visibleRows: clamp(size.visibleRows, CREATIVE_INVENTORY.minVisibleRows, CREATIVE_INVENTORY.maxVisibleRows),
});

/** UixCreativeInventoryLayout.ClampNavWidth (NaN -> min). */
export const creativeClampNavWidth = (w) => (Number.isNaN(w) ? CREATIVE_INVENTORY.minNavWidth : clamp(w, CREATIVE_INVENTORY.minNavWidth, CREATIVE_INVENTORY.maxNavWidth));

/** UixCreativeInventoryLayout.NavWidthFor: widest label + tab padding x 2 + nav right padding + 1 px rail, rounded up, clamped. */
export const creativeNavWidthFor = (maxLabelWidth, tabPaddingX, railPadding) =>
  creativeClampNavWidth(Math.ceil(tdSize(maxLabelWidth) + 2 * tdSize(tabPaddingX) + tdSize(railPadding) + 1));

/** UixCreativeInventoryLayout.Compute: nav column left; search + result count, then the grid well + scrollbar on the right. */
export function creativeInventoryLayout(size, navWidth, controlHeight) {
  const C2 = CREATIVE_INVENTORY;
  const S = SLOT_GRID_DIALOG;
  const P = DIALOG_SHELL.padding;
  const top = DIALOG_SHELL.contentTop;
  const ip = DIALOG_SHELL.insetPadding;
  const s = creativeClampSize(size);
  const nav = creativeClampNavWidth(navWidth);
  const ch = tdSize(controlHeight);
  const mainX = P + nav + C2.navGap;
  const visibleW = s.columns * S.pitch - S.slotPadding;
  const visibleH = s.visibleRows * S.pitch - S.slotPadding;
  const insetY = top + ch + C2.searchGap;
  const insetR = rect(mainX, insetY, visibleW + 2 * ip, visibleH + 2 * ip);
  const scrollbarR = rect(insetR.x + insetR.w + C2.scrollbarGap, insetY, C2.scrollbarWidth, insetR.h);
  const right = scrollbarR.x + scrollbarR.w;
  const searchR = rect(mainX, top, Math.min(C2.searchWidth, insetR.w), ch);
  const countX = searchR.x + searchR.w + C2.resultGap;
  const width = right + P;
  const height = insetR.y + insetR.h + P;
  return {
    width, height, columns: s.columns, visibleRows: s.visibleRows, navWidth: nav,
    nav: rect(P, top, nav, height - P - top), search: searchR, resultCount: rect(countX, top, Math.max(0, right - countX), ch),
    inset: insetR, clip: rect(mainX + ip, insetY + ip, s.columns * S.pitch, visibleH), scrollbar: scrollbarR,
    grip: rect(width - S.gripInset - S.gripSize, height - S.gripInset - S.gripSize, S.gripSize, S.gripSize),
  };
}

/** UixCreativeInventoryLayout.Nav: tab height shrunk to fit the column (min minNavTabHeight, max the theme's), content height, scrolls. */
export function creativeNav(count, groupGaps, navHeight, themeTabHeight, tabGap) {
  const n = Math.max(0, count);
  const theme = tdSize(themeTabHeight);
  const gap = tdSize(tabGap);
  const groups = tdSize(groupGaps);
  const available = tdSize(navHeight);
  let tab = theme;
  if (n > 0) tab = Math.min(theme, Math.max(Math.floor((available - groups - gap * (n - 1)) / n), CREATIVE_INVENTORY.minNavTabHeight));
  const content = n === 0 ? 0 : n * tab + gap * (n - 1) + groups;
  return { tabHeight: tab, contentHeight: content, scrolls: content > available + 0.001 };
}

/** UixCreativeInventoryLayout.TabOrder: vanilla inserts each tab before the first placed one whose listOrder is not smaller. */
export function creativeTabOrder(listOrders) {
  const ordered = [];
  listOrders.forEach((order, i) => {
    let at = 0;
    while (at < ordered.length && listOrders[ordered[at]] < order) at++;
    ordered.splice(at, 0, i);
  });
  return ordered;
}

// ---------- Character creation / barber (UixCharacterCreationLayout / UixVtmlColors; batch 6b) ----------

/** UixCharacterCreationLayout (batch 6b: character creation window with the tabs inside, compact barber). */
export const CHARACTER_CREATION = {
  columnWidth: 220,
  columnGap: 16,
  previewWidth: 265,
  classPreviewWidth: 190,
  paneGap: 10,
  minPaneHeight: 512,
  labelGap: 2,
  swatchCell: 20,
  swatchGap: 4,
  swatchPadding: 4,
  swatchRowGap: 8,
  pickerRowGap: 10,
  pickerArrowGap: 4,
  buttonRowGap: 12,
  toggleWidth: 150,
  toggleHeight: 32,
  toggleGap: 8,
  randomizeWidth: 120,
  lastSelectionWidth: 140,
  buttonGap: 8,
  confirmWidth: 140,
  cancelWidth: 110,
  classNameWidth: 200,
  arrowGap: 8,
  counterGap: 12,
  descriptionGap: 16,
  barberMinBodyHeight: 400,
  costGap: 16,
  noteGap: 2,
};

/** UixVtmlColors (VTML #84ff84 -> success, #ff8484 -> danger, #99c9f9 -> text mixed towards the focus ring). */
export const VTML_COLORS = {
  flavourFocusMix: 0.65,
  matchTolerance: 2,
};

/** UixCharacterCreationLayout.SwatchHeight: swatch grid height in a part column (ring room excluded). */
export function ccSwatchHeight(count) {
  const C2 = CHARACTER_CREATION;
  const cols = Math.max(1, Math.floor((C2.columnWidth + C2.swatchGap) / (C2.swatchCell + C2.swatchGap)));
  const rows = count <= 0 ? 0 : Math.ceil(count / cols);
  return rows <= 0 ? 0 : rows * C2.swatchCell + (rows - 1) * C2.swatchGap;
}

/** UixCharacterCreationLayout.PartHeight / RowGap. part = { swatches: bool, count: number, colBreak: bool }. */
const ccPartHeight = (part, ch, lh) => lh + CHARACTER_CREATION.labelGap
  + (part.swatches ? 2 * CHARACTER_CREATION.swatchPadding + ccSwatchHeight(part.count) : ch);
const ccRowGap = (part) => (part.swatches ? CHARACTER_CREATION.swatchRowGap : CHARACTER_CREATION.pickerRowGap);

function ccStack(parts, columns, columnX, top, ch, lh) {
  const C2 = CHARACTER_CREATION;
  const next = new Map();
  let tallest = 0;
  const slots = parts.map((part, i) => {
    const c = columns[i];
    const y = next.has(c) ? next.get(c) : top;
    const x = columnX(c);
    const label = rect(x, y, C2.columnWidth, lh);
    const controlY = y + lh + C2.labelGap;
    const control = part.swatches
      ? rect(x, controlY + C2.swatchPadding, C2.columnWidth, ccSwatchHeight(part.count))
      : rect(x, controlY, C2.columnWidth, ch);
    const bottom = y + ccPartHeight(part, ch, lh);
    tallest = Math.max(tallest, bottom - top);
    next.set(c, bottom + ccRowGap(part));
    return { column: c, label, control };
  });
  return { slots, tallest };
}

/**
 * UixCharacterCreationLayout.ShowDressedRect: the Show dressed switch grown to its measured width (0 = not measured), at most the
 * preview's width, centred under the preview.
 */
export function ccShowDressedRect(previewX, previewBottom, required) {
  const C2 = CHARACTER_CREATION;
  const w = Math.min(rowGrow(C2.toggleWidth, required), C2.previewWidth);
  return rect(previewX + centerUnscaled(C2.previewWidth, w), previewBottom + C2.toggleGap, w, C2.toggleHeight);
}

/**
 * UixCharacterCreationLayout.Create: part columns around the 265 preview, Show dressed, button row; class tab in the same pane. labels
 * (UixCharacterCreationLabelWidths): measured widths { randomize, lastSelection, confirmSkin, confirmClass, cancel, showDressed } (missing = 0).
 */
export function characterCreationLayout(parts, controlHeight, labelHeight, tabStripHeight, labels = {}) {
  const C2 = CHARACTER_CREATION;
  const P = DIALOG_SHELL.padding;
  const top = DIALOG_SHELL.contentTop;
  const ch = tdSize(controlHeight);
  const tabs = tdSize(tabStripHeight);
  const paneTop = tabs > 0 ? top + tabs + C2.paneGap : top;
  const previewX = P + C2.columnWidth + C2.columnGap;
  const right1 = previewX + C2.previewWidth + C2.columnGap;
  let column = 0;
  const columns = parts.map((p) => { const c = column; if (p.colBreak) column++; return c; });
  const used = Math.max(1, ...columns.map((c) => c + 1));
  const columnX = (c) => (c === 0 ? P : right1 + (c - 1) * (C2.columnWidth + C2.columnGap));
  const { slots, tallest } = ccStack(parts, columns, columnX, paneTop, ch, tdSize(labelHeight));
  const contentWidth = C2.columnWidth + C2.columnGap + C2.previewWidth + Math.max(1, used - 1) * (C2.columnGap + C2.columnWidth);
  const right = P + contentWidth;
  const paneHeight = Math.max(C2.minPaneHeight, tallest + C2.buttonRowGap + ch);
  const by = paneTop + paneHeight - ch;
  const preview = rect(previewX, paneTop, C2.previewWidth, Math.max(0, paneHeight - ch - C2.buttonRowGap - C2.toggleHeight - C2.toggleGap));
  const classX = P + C2.classPreviewWidth + C2.columnGap;
  const nameX = classX + ch + C2.arrowGap;
  const nextX = nameX + C2.classNameWidth + C2.arrowGap;
  const counterX = nextX + ch + C2.counterGap;
  const descY = paneTop + ch + C2.descriptionGap;
  const [randomize, lastSelection, confirmSkin] = rowPlace([C2.randomizeWidth, C2.lastSelectionWidth, C2.confirmWidth],
    [labels.randomize ?? 0, labels.lastSelection ?? 0, labels.confirmSkin ?? 0], 2, 1, P, by, contentWidth, ch, C2.buttonGap);
  const [confirmClass] = rowPlace([C2.confirmWidth], [labels.confirmClass ?? 0], 0, 1, P, by, contentWidth, ch, C2.buttonGap);
  return {
    width: right + P, height: paneTop + paneHeight + P, tabs: rect(P, top, contentWidth, tabs), paneTop, paneHeight,
    preview, showDressed: ccShowDressedRect(previewX, preview.y + preview.h, labels.showDressed ?? 0),
    randomize, lastSelection, confirmSkin, parts: slots,
    classPreview: rect(P, paneTop, C2.classPreviewWidth, Math.max(0, paneHeight - ch - C2.buttonRowGap)),
    classPrev: rect(classX, paneTop, ch, ch), className: rect(nameX, paneTop, C2.classNameWidth, ch), classNext: rect(nextX, paneTop, ch, ch),
    classCounter: rect(counterX, paneTop, Math.max(0, right - counterX), ch),
    classDescription: rect(classX, descY, Math.max(0, right - classX), Math.max(0, by - C2.buttonRowGap - descY)),
    confirmClass,
  };
}

/** UixCharacterCreationLayout.Barber: one part column (column breaks ignored), cost line + note, the preview, Cancel / Confirm (labels as above). */
export function barberLayout(parts, controlHeight, labelHeight, noteHeight, labels = {}) {
  const C2 = CHARACTER_CREATION;
  const P = DIALOG_SHELL.padding;
  const top = DIALOG_SHELL.contentTop;
  const ch = tdSize(controlHeight);
  const lh = tdSize(labelHeight);
  const { slots, tallest } = ccStack(parts, parts.map(() => 0), () => P, top, ch, lh);
  const cost = rect(P, top + tallest + (parts.length > 0 ? C2.costGap : 0), C2.columnWidth, lh);
  const note = rect(P, cost.y + cost.h + C2.noteGap, C2.columnWidth, tdSize(noteHeight));
  const body = Math.max(C2.barberMinBodyHeight, note.y + note.h - top + C2.buttonRowGap);
  const by = top + body;
  const previewX = P + C2.columnWidth + C2.columnGap;
  const right = previewX + C2.previewWidth;
  const preview = rect(previewX, top, C2.previewWidth, Math.max(0, body - C2.buttonRowGap - C2.toggleHeight - C2.toggleGap));
  const [cancel, confirm] = rowPlace([C2.cancelWidth, C2.confirmWidth], [labels.cancel ?? 0, labels.confirmSkin ?? 0], 1, 1, P, by, right - P, ch,
    C2.buttonGap);
  return {
    width: right + P, height: by + ch + P, parts: slots, costLine: cost, costNote: note, preview,
    showDressed: ccShowDressedRect(previewX, preview.y + preview.h, labels.showDressed ?? 0), cancel, confirm,
  };
}

/** UixCharacterCreationLayout.PickerParts: previous button, select, next button of an arrow picker row. */
export function ccPickerParts(control, controlHeight) {
  const g = CHARACTER_CREATION.pickerArrowGap;
  const ch = Math.min(tdSize(controlHeight), Math.max(0, Math.floor((control.w - 2 * g) / 2)));
  return {
    prev: rect(control.x, control.y, ch, ch),
    select: rect(control.x + ch + g, control.y, Math.max(0, control.w - 2 * (ch + g)), ch),
    next: rect(control.x + control.w - ch, control.y, ch, ch),
  };
}

/** UixCharacterCreationLayout.Step: the arrow picker's next index (wraps; none selected -> first / last; empty -> -1). */
export function ccStep(index, delta, count) {
  if (count <= 0) return -1;
  if (index < 0 || index >= count) return delta >= 0 ? 0 : count - 1;
  const next = (index + delta) % count;
  return next < 0 ? next + count : next;
}

// ---------- NPC dialogue (UixNpcDialogueLayout; batch 6c) ----------

/** UixNpcDialogueLayout (GuiDialogueDialog: portrait column, transcript well, numbered answer buttons). */
export const NPC_DIALOGUE = {
  portraitWidth: 160,
  portraitMaxWidth: 220,
  portraitHeight: 200,
  columnGap: 12,
  transcriptWidth: 600,
  scrollbarGap: 4,
  scrollbarWidth: 14,
  textPaddingX: 10,
  textPaddingY: 8,
  nameGap: 8,
  professionGap: 2,
  answersGap: 10,
  answerGap: 4,
  answerHeightReduction: 4,
  answerPaddingX: 8,
  answerPaddingY: 5,
  keyCapWidth: 24,
  keyCapHeight: 22,
  keyCapGap: 8,
  bodyHeight: 536,
  minTranscriptHeight: 120,
  maxNumberedAnswers: 8,
  portraitVisibleFraction: 0.6,
  portraitTopMargin: 0.06,
  defaultEntityHeight: 1.85,
};

/** UixNpcDialogueLayout.AnswerWidth / AnswerTextWidth. */
export const npcAnswerWidth = () => NPC_DIALOGUE.transcriptWidth + NPC_DIALOGUE.scrollbarGap + NPC_DIALOGUE.scrollbarWidth;
export const npcAnswerTextWidth = () => npcAnswerWidth() - 2 * NPC_DIALOGUE.answerPaddingX - NPC_DIALOGUE.keyCapWidth - NPC_DIALOGUE.keyCapGap;

/** UixNpcDialogueLayout.AnswerHeight. */
export function npcAnswerHeight(textHeight, controlHeight) {
  const N = NPC_DIALOGUE;
  return Math.max(tdSize(controlHeight) - N.answerHeightReduction, 2 * N.answerPaddingY + Math.max(N.keyCapHeight, tdSize(textHeight)));
}

/** UixNpcDialogueLayout.PortraitColumnWidth: portraitWidth grown to the measured Goodbye button (rowGrow), at most portraitMaxWidth. */
export const npcPortraitColumnWidth = (goodbyeRequired) => Math.min(rowGrow(NPC_DIALOGUE.portraitWidth, goodbyeRequired), NPC_DIALOGUE.portraitMaxWidth);

/**
 * UixNpcDialogueLayout.Compute: the window for these answer text heights, control height and name / profession lines. goodbyeRequired:
 * the Goodbye button measured (0 = not measured); the portrait column is npcPortraitColumnWidth wide and the window grows with it.
 */
export function npcDialogueLayout(answerTextHeights, controlHeight, nameHeight, professionHeight, goodbyeRequired = 0) {
  const N = NPC_DIALOGUE;
  const P = DIALOG_SHELL.padding;
  const top = DIALOG_SHELL.contentTop;
  const ch = tdSize(controlHeight);
  const nh = tdSize(nameHeight);
  const ph = tdSize(professionHeight);
  const cw = npcPortraitColumnWidth(goodbyeRequired);
  const portrait = rect(P, top, cw, N.portraitHeight);
  const name = nh > 0 ? rect(P, bottom(portrait) + N.nameGap, cw, nh) : rect(P, bottom(portrait), 0, 0);
  const profTop = nh > 0 ? bottom(name) + N.professionGap : bottom(portrait) + N.nameGap;
  const profession = rect(P, profTop, ph > 0 ? cw : 0, ph);
  const columnNeeds = Math.max(bottom(name), bottom(profession)) - top + N.answersGap + ch;
  const heights = answerTextHeights.map((h) => npcAnswerHeight(h, ch));
  const answersTotal = heights.reduce((a, h, i) => a + h + (i > 0 ? N.answerGap : 0), 0);
  const answersBlock = heights.length > 0 ? N.answersGap + answersTotal : 0;
  const body = Math.max(N.bodyHeight, Math.max(N.minTranscriptHeight + answersBlock, columnNeeds));
  const th = body - answersBlock;
  const x = P + cw + N.columnGap;
  const transcript = rect(x, top, N.transcriptWidth, th);
  const answers = [];
  let y = bottom(transcript) + N.answersGap;
  for (const h of heights) {
    answers.push(rect(x, y, npcAnswerWidth(), h));
    y += h + N.answerGap;
  }
  return {
    width: x + npcAnswerWidth() + P, height: top + body + P, portrait, name, profession, transcript,
    text: rect(x + N.textPaddingX, top + N.textPaddingY, N.transcriptWidth - 2 * N.textPaddingX, Math.max(0, th - 2 * N.textPaddingY)),
    scrollbar: rect(x + N.transcriptWidth + N.scrollbarGap, top, N.scrollbarWidth, th),
    answers, goodbye: rect(P, top + body - ch, cw, ch),
  };
}

/** UixNpcDialogueLayout.AnswerParts: key cap (top left) and text box of an answer button. */
export function npcAnswerParts(answer, lineHeight) {
  const N = NPC_DIALOGUE;
  const lh = tdSize(lineHeight);
  const cap = rect(answer.x + N.answerPaddingX, answer.y + N.answerPaddingY, N.keyCapWidth, N.keyCapHeight);
  const textX = cap.x + cap.w + N.keyCapGap;
  const textY = cap.y + centerUnscaled(N.keyCapHeight, lh);
  return { keyCap: cap, text: rect(textX, textY, Math.max(0, answer.x + answer.w - N.answerPaddingX - textX), Math.max(0, answer.y + answer.h - N.answerPaddingY - textY)) };
}

// ---------- Minor system dialogs (UixSystemDialogLayout; batch 6c) ----------

/** UixSystemDialogLayout (first launch info, story generation failed, confirm remapping, log viewer, host not responding). */
export const SYSTEM_DIALOGS = {
  firstLaunchTextWidth: 400,
  storyTextWidth: 600,
  storyTextHeight: 500,
  remapTextWidth: 500,
  switchSize: 25,
  switchLabelGap: 8,
  logTextWidth: 900,
  logTextHeight: 300,
  headingGap: 6,
  sectionGap: 10,
  footerGap: 10,
  buttonGap: 8,
  minButtonWidth: 100,
  textInsetX: 4,
  scrollbarGap: 4,
  scrollbarWidth: 14,
  disconnectedWidth: 380,
  signalColumnWidth: 40,
  signalSize: 25,
  signalCounterGap: 4,
  signalBarCount: 4,
  signalLitBars: 1,
  signalGrid: 25,
  signalBarWidth: 4,
  signalBarStep: 6,
  signalBarBase: 6,
  signalBarRise: 5,
};

/** UixSystemDialogLayout.ButtonWidth: measured auto width, at least minButtonWidth, whole pixels. */
export const systemButtonWidth = (measured) => Math.max(SYSTEM_DIALOGS.minButtonWidth, Number.isFinite(measured) ? Math.ceil(measured) : 0);

/** UixSystemDialogLayout.FirstLaunch (no title bar). */
export function firstLaunchLayout(textHeight, controlHeight, neverWidth, closeWidth) {
  const S = SYSTEM_DIALOGS;
  const P = DIALOG_SHELL.padding;
  const ch = tdSize(controlHeight);
  const nw = tdSize(neverWidth);
  const cw = tdSize(closeWidth);
  const content = Math.max(S.firstLaunchTextWidth, nw + S.buttonGap + cw);
  const text = rect(P, P, content, tdSize(textHeight));
  const y = bottom(text) + S.sectionGap;
  return { width: content + 2 * P, height: y + ch + P, text, never: rect(P, y, nw, ch), close: rect(P + content - cw, y, cw, ch) };
}

/** UixSystemDialogLayout.StoryGenFailed. */
export function storyGenFailedLayout() {
  const S = SYSTEM_DIALOGS;
  const P = DIALOG_SHELL.padding;
  const ip = DIALOG_SHELL.insetPadding;
  const well = rect(P, DIALOG_SHELL.contentTop, S.storyTextWidth + 2 * ip, S.storyTextHeight + 2 * ip);
  const text = rect(well.x + ip + S.textInsetX, well.y + ip, S.storyTextWidth - 2 * S.textInsetX, S.storyTextHeight);
  const scrollbar = rect(well.x + well.w + S.scrollbarGap, DIALOG_SHELL.contentTop, S.scrollbarWidth, well.h);
  return { width: scrollbar.x + scrollbar.w + P, height: bottom(well) + P, well, text, scrollbar };
}

/** UixSystemDialogLayout.ConfirmRemapping. */
export function confirmRemappingLayout(textHeight, labelHeight, controlHeight, remindWidth, ignoreWidth, applyWidth) {
  const S = SYSTEM_DIALOGS;
  const P = DIALOG_SHELL.padding;
  const ch = tdSize(controlHeight);
  const [rw, iw, aw] = [remindWidth, ignoreWidth, applyWidth].map(tdSize);
  const content = Math.max(S.remapTextWidth, rw + S.buttonGap + iw + S.buttonGap + aw);
  const text = rect(P, DIALOG_SHELL.contentTop, content, tdSize(textHeight));
  const rowY = bottom(text) + S.sectionGap;
  const lh = tdSize(labelHeight);
  const row = Math.max(S.switchSize, lh);
  const sw = rect(P, rowY + centerUnscaled(row, S.switchSize), S.switchSize, S.switchSize);
  const labelX = sw.x + sw.w + S.switchLabelGap;
  const y = rowY + row + S.footerGap;
  const apply = rect(P + content - aw, y, aw, ch);
  return {
    width: content + 2 * P, height: y + ch + P, text, switch: sw, switchLabel: rect(labelX, rowY + centerUnscaled(row, lh), P + content - labelX, lh),
    remind: rect(P, y, rw, ch), ignore: rect(apply.x - S.buttonGap - iw, y, iw, ch), apply,
  };
}

/** UixSystemDialogLayout.LogViewer. */
export function logViewerLayout(headingHeight, controlHeight, closeWidth) {
  const S = SYSTEM_DIALOGS;
  const P = DIALOG_SHELL.padding;
  const ip = DIALOG_SHELL.insetPadding;
  const ch = tdSize(controlHeight);
  const cw = tdSize(closeWidth);
  const heading = rect(P, DIALOG_SHELL.contentTop, S.logTextWidth + 2 * ip, tdSize(headingHeight));
  const well = rect(P, bottom(heading) + S.headingGap, S.logTextWidth + 2 * ip, S.logTextHeight);
  const text = rect(well.x + ip + S.textInsetX, well.y + ip, S.logTextWidth - 2 * S.textInsetX, S.logTextHeight - 2 * ip);
  const scrollbar = rect(well.x + well.w + S.scrollbarGap, well.y, S.scrollbarWidth, well.h);
  const y = bottom(well) + S.footerGap;
  return { width: scrollbar.x + scrollbar.w + P, height: y + ch + P, heading, well, text, scrollbar, close: rect(scrollbar.x + scrollbar.w - cw, y, cw, ch) };
}

/** UixSystemDialogLayout.DisconnectedTextWidth. */
export const disconnectedTextWidth = () => SYSTEM_DIALOGS.disconnectedWidth - 2 * DIALOG_SHELL.padding - SYSTEM_DIALOGS.signalColumnWidth - SYSTEM_DIALOGS.sectionGap;

/** UixSystemDialogLayout.Disconnected (no title bar). */
export function disconnectedLayout(textHeight, lineHeight) {
  const S = SYSTEM_DIALOGS;
  const P = DIALOG_SHELL.padding;
  const column = S.disconnectedWidth - P - S.signalColumnWidth;
  const text = rect(P, P, disconnectedTextWidth(), tdSize(textHeight));
  const signal = rect(column + centerUnscaled(S.signalColumnWidth, S.signalSize), P, S.signalSize, S.signalSize);
  const counter = rect(column, bottom(signal) + S.signalCounterGap, S.signalColumnWidth, tdSize(lineHeight));
  return { width: S.disconnectedWidth, height: Math.max(bottom(text), bottom(counter)) + P, text, signal, counter };
}

/** UixSystemDialogLayout.SignalBars: the glyph's rising bars inside box. */
export function signalBars(box) {
  const S = SYSTEM_DIALOGS;
  const s = tdSize(box.w) / S.signalGrid;
  return Array.from({ length: S.signalBarCount }, (_, i) => {
    const h = S.signalBarBase + i * S.signalBarRise;
    return rect(box.x + (1 + i * S.signalBarStep) * s, box.y + (S.signalGrid - 1 - h) * s, S.signalBarWidth * s, h * s);
  });
}

// ---------- Trader windows (UixTraderLayout; batch 6d) ----------

/** UixTraderLayout (GuiDialogTrader / GuiDialogConfirmPurchase / GuiDialogCreateAuction: tabs inside, one fixed size, auction list). */
export const TRADER = {
  slotPitch: 51,
  slotPadding: 3,
  listWidth: 760,
  scrollbarGap: 4,
  scrollbarWidth: 14,
  minPaneHeight: 452,
  paneGap: 10,
  columnGap: 20,
  sectionGap: 10,
  labelGap: 4,
  lineGap: 4,
  footerGap: 10,
  searchGap: 8,
  numberWidth: 120,
  currencySize: 16,
  currencyGap: 4,
  filterGap: 12,
  labelInputGap: 6,
  searchFilterGap: 12,
  buttonGap: 8,
  smallContentWidth: 300,
  itemMinHeight: 60,
  switchSize: 25,
  switchLabelGap: 8,
  priceWidth: 150,
  durationWidth: 200,
  cellHeight: 35,
  cellSpacing: 5,
  cellIconSize: 35,
};

/** UixTraderLayout.PaneWidth: list well, gap, scrollbar. */
export const traderPaneWidth = () => TRADER.listWidth + TRADER.scrollbarGap + TRADER.scrollbarWidth;

/** UixTraderLayout.GridExtent / GridWell: a slot grid's outer well (inset padding around). */
export const traderGridExtent = (count) => (count > 0 ? count * TRADER.slotPitch - TRADER.slotPadding : 0);
export const traderGridWell = (columns, rows) => ({
  w: traderGridExtent(columns) + 2 * DIALOG_SHELL.insetPadding, h: traderGridExtent(rows) + 2 * DIALOG_SHELL.insetPadding,
});

const traderInner = (well) => {
  const ip = DIALOG_SHELL.insetPadding;
  return rect(well.x + ip, well.y + ip, Math.max(0, well.w - 2 * ip), Math.max(0, well.h - 2 * ip));
};

/** UixTraderLayout.PaneHeight. */
export const traderPaneHeight = (goodsContentHeight) => Math.max(TRADER.minPaneHeight, tdSize(goodsContentHeight));

/** UixTraderLayout.Shell: the tab strip under the title bar, the pane below it. */
export function traderShellLayout(tabStripHeight, paneHeight) {
  const P = DIALOG_SHELL.padding;
  const ts = tdSize(tabStripHeight);
  const w = traderPaneWidth();
  const tabs = rect(P, DIALOG_SHELL.contentTop, w, ts);
  const pane = rect(P, DIALOG_SHELL.contentTop + ts + (ts > 0 ? TRADER.paneGap : 0), w, tdSize(paneHeight));
  return { width: w + 2 * P, height: bottom(pane) + P, tabs, pane };
}

/** UixTraderLayout.Goods ("Local goods", pane-relative). */
export function traderGoodsLayout(columns, rows, controlHeight, lineHeight, noticeHeight, goodbyeWidth, buySellWidth, paneHeight) {
  const T = TRADER;
  const cols = Math.max(1, columns);
  const rws = Math.max(1, rows);
  const ch = tdSize(controlHeight);
  const lh = tdSize(lineHeight);
  const nh = tdSize(noticeHeight);
  const w = traderPaneWidth();
  const half = (w - T.columnGap) / 2;
  const column = (columnX) => {
    const well = traderGridWell(cols, rws);
    const cart = traderGridWell(cols, 1);
    const x = columnX + roundHalfUp((half - well.w) / 2);
    const textW = columnX + half - x;
    const heading = rect(x, nh + T.sectionGap, textW, lh);
    const gridWell = rect(x, bottom(heading) + T.labelGap, well.w, well.h);
    const cartHeading = rect(x, bottom(gridWell) + T.sectionGap, textW, lh);
    const cartWell = rect(x, bottom(cartHeading) + T.labelGap, cart.w, cart.h);
    const total = rect(x, bottom(cartWell) + T.sectionGap, textW, lh);
    const money = rect(x, bottom(total) + T.lineGap, textW, lh);
    return { heading, gridWell, grid: traderInner(gridWell), cartHeading, cartWell, cart: traderInner(cartWell), total, money };
  };
  const buy = column(0);
  const sell = column(half + T.columnGap);
  const divider = rect(Math.floor(half + T.columnGap / 2), buy.heading.y, 1, bottom(buy.money) - buy.heading.y);
  const contentHeight = bottom(buy.money) + T.footerGap + ch;
  const ph = Math.max(tdSize(paneHeight), contentHeight);
  const by = ph - ch;
  const bw = tdSize(buySellWidth);
  return { notice: rect(0, 0, w, nh), buy, sell, divider, goodbye: rect(0, by, tdSize(goodbyeWidth), ch), buySell: rect(w - bw, by, bw, ch), contentHeight };
}

/** UixTraderLayout.Auctions (auction tabs, pane-relative). */
export function traderAuctionsLayout(hasSearch, paneHeight, controlHeight, minLabelWidth, maxLabelWidth, goodbyeWidth, primaryWidth, secondaryWidth) {
  const T = TRADER;
  const ip = DIALOG_SHELL.insetPadding;
  const ch = tdSize(controlHeight);
  const ph = tdSize(paneHeight);
  const w = traderPaneWidth();
  const none = rect(0, 0, 0, 0);
  const g = { hasSearch, search: none, minLabel: none, minInput: none, minCurrency: none, maxLabel: none, maxInput: none, maxCurrency: none, reset: none };
  let listTop = 0;
  if (hasSearch) {
    const cy = roundHalfUp((ch - T.currencySize) / 2);
    let x = w - ch;
    g.reset = rect(x, 0, ch, ch);
    x -= T.filterGap + T.currencySize; g.maxCurrency = rect(x, cy, T.currencySize, T.currencySize);
    x -= T.currencyGap + T.numberWidth; g.maxInput = rect(x, 0, T.numberWidth, ch);
    const maxW = tdSize(maxLabelWidth);
    x -= T.labelInputGap + maxW; g.maxLabel = rect(x, 0, maxW, ch);
    x -= T.filterGap + T.currencySize; g.minCurrency = rect(x, cy, T.currencySize, T.currencySize);
    x -= T.currencyGap + T.numberWidth; g.minInput = rect(x, 0, T.numberWidth, ch);
    const minW = tdSize(minLabelWidth);
    x -= T.labelInputGap + minW; g.minLabel = rect(x, 0, minW, ch);
    g.search = rect(0, 0, Math.max(0, x - T.searchFilterGap), ch);
    listTop = ch + T.searchGap;
  }
  const by = Math.max(listTop, ph - ch);
  const listHeight = Math.max(0, by - T.footerGap - listTop);
  const pw = tdSize(primaryWidth);
  const primary = rect(w - pw, by, pw, ch);
  const sw = tdSize(secondaryWidth);
  return {
    ...g,
    listWell: rect(0, listTop, T.listWidth, listHeight),
    list: rect(ip, listTop + ip, T.listWidth - 2 * ip, Math.max(0, listHeight - 2 * ip)),
    scrollbar: rect(T.listWidth + T.scrollbarGap, listTop, T.scrollbarWidth, listHeight),
    goodbye: rect(0, by, tdSize(goodbyeWidth), ch), primary, secondary: rect(primary.x - T.buttonGap - sw, by, sw, ch),
  };
}

/** UixTraderLayout.ConfirmPurchase. */
export function confirmPurchaseLayout(itemHeight, lineHeight, costHeight, controlHeight, cancelWidth, purchaseWidth) {
  const T = TRADER;
  const P = DIALOG_SHELL.padding;
  const cw = T.smallContentWidth;
  const ch = tdSize(controlHeight);
  const lh = tdSize(lineHeight);
  const rh = tdSize(costHeight);
  const item = rect(P, DIALOG_SHELL.contentTop, cw, Math.max(T.itemMinHeight, tdSize(itemHeight)));
  const sw = rect(P, bottom(item) + T.sectionGap, T.switchSize, T.switchSize);
  const switchLabel = rect(sw.x + sw.w + T.switchLabelGap, sw.y + (T.switchSize - lh) / 2, cw - T.switchSize - T.switchLabelGap, lh);
  const deliveryCost = rect(P, Math.max(bottom(sw), bottom(switchLabel)) + T.sectionGap, cw, rh);
  const totalCost = rect(P, bottom(deliveryCost) + T.lineGap, cw, rh);
  const by = bottom(totalCost) + T.footerGap + T.sectionGap;
  const pw = tdSize(purchaseWidth);
  return {
    width: cw + 2 * P, height: by + ch + P, item, switch: sw, switchLabel, deliveryCost, totalCost,
    cancel: rect(P, by, tdSize(cancelWidth), ch), purchase: rect(P + cw - pw, by, pw, ch),
  };
}

/** UixTraderLayout.CreateAuction. */
export function createAuctionLayout(lineHeight, costHeight, controlHeight, cancelWidth, createWidth) {
  const T = TRADER;
  const P = DIALOG_SHELL.padding;
  const cw = T.smallContentWidth;
  const ch = tdSize(controlHeight);
  const lh = tdSize(lineHeight);
  const rh = tdSize(costHeight);
  const wellSize = traderGridWell(1, 1);
  const slotWell = rect(P, DIALOG_SHELL.contentTop, wellSize.w, wellSize.h);
  const priceLabel = rect(P, bottom(slotWell) + T.sectionGap, cw, lh);
  const price = rect(P, bottom(priceLabel) + T.labelGap, T.priceWidth, ch);
  const durationLabel = rect(P, bottom(price) + T.sectionGap, cw, lh);
  const duration = rect(P, bottom(durationLabel) + T.labelGap, T.durationWidth, ch);
  const deposit = rect(P, bottom(duration) + T.sectionGap, cw, rh);
  const cut = rect(P, bottom(deposit) + T.lineGap, cw, rh);
  const by = bottom(cut) + T.footerGap + T.sectionGap;
  const cr = tdSize(createWidth);
  return {
    width: cw + 2 * P, height: by + ch + P, slotWell, slot: traderInner(slotWell), priceLabel, price, durationLabel, duration, deposit, cut,
    cancel: rect(P, by, tdSize(cancelWidth), ch), create: rect(P + cw - cr, by, cr, ch),
  };
}

// ---------- Chat (UixChatLayout; batch 6e) ----------

/** UixChatLayout (HudDialogChat: group tabs, history ChatWindowWidth x ChatWindowHeight, input with the target group chip). */
export const CHAT = {
  tabsHeight: 24,
  inputHeight: 28,
  horPadding: 6,
  verPadding: 4,
  scrollbarWidth: 10,
  scrollbarGap: 3,
  bottomOffset: 100,
  tabSpacing: 4,
  tabPadding: 9,
  unreadDotSize: 6,
  unreadDotInset: 3,
  inputPaddingX: 6,
  chipGap: 6,
  chipPaddingX: 6,
  chipHeight: 18,
  chipMaxFraction: 0.35,
};

const chatNonNegative = (v) => (Number.isFinite(v) && v > 0 ? v : 0);

/** UixChatLayout.Compute: tabs on top, the panel below them (history + scrollbar, input at the bottom). */
export function chatLayout(innerWidth, innerHeight) {
  const C2 = CHAT;
  const w = chatNonNegative(innerWidth);
  const h = chatNonNegative(innerHeight);
  const width = C2.horPadding + w + C2.scrollbarGap + C2.scrollbarWidth + C2.horPadding;
  const historyTop = C2.tabsHeight + C2.verPadding;
  const inputTop = historyTop + h + C2.verPadding;
  const height = inputTop + C2.inputHeight + C2.verPadding;
  const history = rect(C2.horPadding, historyTop, w, h);
  return {
    width, height,
    tabs: rect(0, 0, width, C2.tabsHeight),
    panel: rect(0, C2.tabsHeight, width, height - C2.tabsHeight),
    history,
    scrollbar: rect(history.x + history.w + C2.scrollbarGap, historyTop, C2.scrollbarWidth, h),
    input: rect(C2.horPadding, inputTop, width - 2 * C2.horPadding, C2.inputHeight),
    historyBottomOffset: C2.bottomOffset + (height - bottom(history)),
  };
}

/** UixChatLayout.ChipLane: widest group name + chip padding, at most chipMaxFraction of the input; 0 without names. */
export function chatChipLane(maxLabelWidth, inputWidth) {
  const label = chatNonNegative(maxLabelWidth);
  if (label <= 0) return 0;
  return Math.min(label + 2 * CHAT.chipPaddingX, chatNonNegative(inputWidth) * CHAT.chipMaxFraction);
}

/** UixChatLayout.InputText: the editable text area left of the chip lane. */
export function chatInputText(input, chipLane) {
  const lane = chatNonNegative(chipLane);
  const reserved = lane > 0 ? lane + CHAT.chipGap : 0;
  return rect(input.x + CHAT.inputPaddingX, input.y, Math.max(0, input.w - 2 * CHAT.inputPaddingX - reserved), input.h);
}

/** UixChatLayout.Chip (scale 1): right-aligned at the lane end, label + padding wide (at most the lane), vertically centred. */
export function chatChip(chrome, labelWidth, chipLane) {
  const label = chatNonNegative(labelWidth);
  const lane = chatNonNegative(chipLane);
  const height = Math.min(CHAT.chipHeight, chrome.h);
  const y = chrome.y + centerUnscaled(chrome.h, height);
  const right = chrome.x + chrome.w - CHAT.inputPaddingX;
  if (label <= 0 || lane <= 0) return rect(right, y, 0, height);
  const width = Math.min(label + 2 * CHAT.chipPaddingX, lane);
  return rect(right - width, y, width, height);
}

/** UixChatLayout.TabX: spacing + the tabs before it (each + spacing) - scroll. */
export function chatTabX(widths, index, spacing = CHAT.tabSpacing, scroll = 0) {
  let x = spacing;
  for (let i = 0; i < Math.min(Math.max(index, 0), widths.length); i++) x += widths[i] + spacing;
  return x - scroll;
}

/** UixChatLayout.UnreadDot (scale 1): unreadDotSize square, unreadDotInset from the tab's top-right. */
export const chatUnreadDot = (tab) => rect(tab.x + tab.w - CHAT.unreadDotInset - CHAT.unreadDotSize, tab.y + CHAT.unreadDotInset, CHAT.unreadDotSize, CHAT.unreadDotSize);

// ---------- Creative / admin tool dialogs (UixCreativeToolDialogLayout; batch 7b) ----------

/** UixCreativeToolDialogLayout constants (every public const; synced by InterfacesPlaygroundJsSyncTests). */
export const CREATIVE_TOOLS = {
  commandContentWidth: 700,
  commandAreaHeight: 200,
  conditionContentWidth: 600,
  conditionAreaHeight: 80,
  headingGap: 6,
  sectionGap: 10,
  footerGap: 10,
  buttonGap: 8,
  minButtonWidth: 100,
  scrollbarGap: 4,
  scrollbarWidth: 14,
  switchSize: 25,
  switchLabelGap: 8,
  statusHeight: 30,
  statusInsetX: 8,
  statusIconSize: 14,
  statusIconGap: 6,
  infoIconSize: 16,
  infoIconGap: 6,
  tickerContentWidth: 400,
  tickerInputWidth: 130,
  labelColumnGap: 12,
  slotSize: 48,
  slotPitch: 51,
  slotPadding: 3,
  lootSlotCount: 10,
  chanceGap: 6,
  totalWidth: 160,
  stackContentWidth: 340,
  stackInputWidth: 110,
  tileContentWidth: 500,
  tileLabelWidth: 100,
  tileInputWidth: 350,
  macroColumns: 8,
  macroRows: 2,
  macroAreaHeight: 120,
  hotkeyPaddingX: 8,
  scrollToolMinSlots: 2,
  scrollToolGap: 6,
  acceptTextWidth: 500,
};

const ctInset = (r, ins) => rect(r.x + ins.left, r.y + ins.top, Math.max(0, r.w - ins.left - ins.right), Math.max(0, r.h - ins.top - ins.bottom));

/** UixCreativeToolDialogLayout.ButtonWidth: measured auto width, at least minButtonWidth, whole pixels. */
export const toolButtonWidth = (measured) => Math.max(CREATIVE_TOOLS.minButtonWidth, Number.isFinite(measured) ? Math.ceil(measured) : 0);

/** UixCreativeToolDialogLayout.GridExtent: pitch x count minus the trailing padding (0 for no slots). */
export const toolGridExtent = (count) => (count > 0 ? count * CREATIVE_TOOLS.slotPitch - CREATIVE_TOOLS.slotPadding : 0);

/** UixCreativeToolDialogLayout.StatusOf: '' = none, 'Ok' = ok, anything else = error. */
export function conditionStatus(text) {
  const t = String(text ?? '').trim();
  if (!t) return 'none';
  return t === 'Ok' ? 'ok' : 'error';
}

/** UixCreativeToolDialogLayout.TextAreaContentHeight: lines x line height, at least the visible height. */
export const textAreaContentHeight = (lines, lineHeight, visible) => Math.max(tdSize(visible), Math.max(0, lines) * tdSize(lineHeight));

/** UixCreativeToolDialogLayout.CommandEditor (editorInsets = { left, top, right, bottom }). */
export function commandEditorLayout(conditional, labelHeight, controlHeight, editorInsets, switchLabelWidth, copyWidth, cancelWidth, saveWidth) {
  const T = CREATIVE_TOOLS;
  const P = DIALOG_SHELL.padding;
  const [lh, ch, lw, cpw, cw0, sw0] = [labelHeight, controlHeight, switchLabelWidth, copyWidth, cancelWidth, saveWidth].map(tdSize);
  const info = conditional ? T.infoIconGap + T.infoIconSize : 0;
  const content = Math.max(conditional ? T.conditionContentWidth : T.commandContentWidth,
    Math.max(T.switchSize + T.switchLabelGap + lw + info + T.buttonGap + cpw, cw0 + T.buttonGap + sw0));
  const area = conditional ? T.conditionAreaHeight : T.commandAreaHeight;
  const heading = rect(P, DIALOG_SHELL.contentTop, content, lh);
  let y = bottom(heading) + T.headingGap;
  const field = rect(P, y, content - T.scrollbarGap - T.scrollbarWidth, area);
  const scrollbar = rect(P + content - T.scrollbarWidth, y, T.scrollbarWidth, area);
  y = bottom(field) + T.sectionGap;
  const empty = rect(0, 0, 0, 0);
  let statusHeading = empty;
  let status = empty;
  let statusIcon = empty;
  let statusText = empty;
  if (conditional) {
    statusHeading = rect(P, y, content, lh);
    y = bottom(statusHeading) + T.headingGap;
    status = rect(P, y, content, T.statusHeight);
    statusIcon = rect(status.x + T.statusInsetX, status.y + centerUnscaled(T.statusHeight, T.statusIconSize), T.statusIconSize, T.statusIconSize);
    const tx = statusIcon.x + statusIcon.w + T.statusIconGap;
    statusText = rect(tx, status.y + centerUnscaled(T.statusHeight, lh), Math.max(0, status.x + status.w - T.statusInsetX - tx), lh);
    y = bottom(status) + T.sectionGap;
  }
  const row = Math.max(ch, T.switchSize, lh);
  const sw = rect(P, y + centerUnscaled(row, T.switchSize), T.switchSize, T.switchSize);
  const label = rect(sw.x + sw.w + T.switchLabelGap, y + centerUnscaled(row, lh), lw, lh);
  const info2 = conditional ? rect(label.x + label.w + T.infoIconGap, y + centerUnscaled(row, T.infoIconSize), T.infoIconSize, T.infoIconSize) : empty;
  const copy = rect(P + content - cpw, y + centerUnscaled(row, ch), cpw, ch);
  y += row + T.footerGap;
  return {
    width: content + 2 * P, height: y + ch + P, heading, field, editor: ctInset(field, editorInsets), scrollbar, statusHeading, status, statusIcon,
    statusText, switch: sw, switchLabel: label, info: info2, copy, cancel: rect(P, y, cw0, ch), save: rect(P + content - sw0, y, sw0, ch),
  };
}

/** UixCreativeToolDialogLayout.Ticker. */
export function tickerLayout(labelHeight, controlHeight, labelWidth, switchLabelWidth, cancelWidth, saveWidth) {
  const T = CREATIVE_TOOLS;
  const P = DIALOG_SHELL.padding;
  const [lh, ch, lw, slw, cw0, sw0] = [labelHeight, controlHeight, labelWidth, switchLabelWidth, cancelWidth, saveWidth].map(tdSize);
  const content = Math.max(T.tickerContentWidth,
    Math.max(lw + T.labelColumnGap + T.tickerInputWidth + T.sectionGap + T.switchSize + T.switchLabelGap + slw, cw0 + T.buttonGap + sw0));
  const row = Math.max(ch, T.switchSize, lh);
  let y = DIALOG_SHELL.contentTop;
  const label = rect(P, y + centerUnscaled(row, lh), lw, lh);
  const input = rect(label.x + label.w + T.labelColumnGap, y + centerUnscaled(row, ch), T.tickerInputWidth, ch);
  const switchLabel = rect(P + content - slw, y + centerUnscaled(row, lh), slw, lh);
  const sw = rect(switchLabel.x - T.switchLabelGap - T.switchSize, y + centerUnscaled(row, T.switchSize), T.switchSize, T.switchSize);
  y += row + T.footerGap;
  return { width: content + 2 * P, height: y + ch + P, label, input, switch: sw, switchLabel, cancel: rect(P, y, cw0, ch), save: rect(P + content - sw0, y, sw0, ch) };
}

/** UixCreativeToolDialogLayout.LootRandomizer. */
export function lootRandomizerLayout(controlHeight, closeWidth, saveWidth) {
  const T = CREATIVE_TOOLS;
  const P = DIALOG_SHELL.padding;
  const ip = DIALOG_SHELL.insetPadding;
  const [ch, cw0, sw0] = [controlHeight, closeWidth, saveWidth].map(tdSize);
  const extent = toolGridExtent(T.lootSlotCount);
  const content = Math.max(extent + 2 * ip, cw0 + T.buttonGap + T.totalWidth + T.buttonGap + sw0);
  const well = rect(P, DIALOG_SHELL.contentTop, extent + 2 * ip, T.slotSize + 2 * ip);
  const grid = rect(well.x + ip, well.y + ip, extent, T.slotSize);
  let y = bottom(well) + T.chanceGap;
  const chanceY = y;
  const chances = Array.from({ length: T.lootSlotCount }, (_, i) => rect(grid.x + i * T.slotPitch, chanceY, T.slotSize, ch));
  y += ch + T.footerGap;
  return {
    width: content + 2 * P, height: y + ch + P, well, grid, chances, close: rect(P, y, cw0, ch),
    total: rect(P + roundHalfUp((content - T.totalWidth) / 2), y, T.totalWidth, ch), save: rect(P + content - sw0, y, sw0, ch),
  };
}

/** UixCreativeToolDialogLayout.StackRandomizer. */
export function stackRandomizerLayout(labelHeight, controlHeight, labelWidth, closeWidth, saveWidth) {
  const T = CREATIVE_TOOLS;
  const P = DIALOG_SHELL.padding;
  const top = DIALOG_SHELL.contentTop;
  const [lh, ch, lw, cw0, sw0] = [labelHeight, controlHeight, labelWidth, closeWidth, saveWidth].map(tdSize);
  const content = Math.max(T.stackContentWidth, Math.max(lw + T.labelColumnGap + T.stackInputWidth, cw0 + T.buttonGap + sw0));
  const row = Math.max(ch, lh);
  const label = rect(P, top + centerUnscaled(row, lh), lw, lh);
  const input = rect(label.x + label.w + T.labelColumnGap, top + centerUnscaled(row, ch), T.stackInputWidth, ch);
  const y = top + row + T.footerGap;
  return { width: content + 2 * P, height: y + ch + P, label, input, close: rect(P, y, cw0, ch), save: rect(P + content - sw0, y, sw0, ch) };
}

/** UixCreativeToolDialogLayout.TiledDungeon. */
export function tiledDungeonLayout(labelHeight, controlHeight, helpHeight, closeWidth, saveWidth) {
  const T = CREATIVE_TOOLS;
  const P = DIALOG_SHELL.padding;
  const [lh, ch, hh, cw0, sw0] = [labelHeight, controlHeight, helpHeight, closeWidth, saveWidth].map(tdSize);
  const content = Math.max(T.tileContentWidth, cw0 + T.buttonGap + sw0);
  const row = Math.max(ch, lh);
  let y = DIALOG_SHELL.contentTop;
  const nameLabel = rect(P, y + centerUnscaled(row, lh), T.tileLabelWidth, lh);
  const name = rect(P + T.tileLabelWidth, y + centerUnscaled(row, ch), T.tileInputWidth, ch);
  y += row + T.sectionGap;
  const targetLabel = rect(P, y + centerUnscaled(row, lh), T.tileLabelWidth, lh);
  const target = rect(P + T.tileLabelWidth, y + centerUnscaled(row, ch), T.tileInputWidth, ch);
  y += row + T.sectionGap;
  const help = rect(P, y, content, hh);
  y = bottom(help) + T.footerGap;
  return { width: content + 2 * P, height: y + ch + P, nameLabel, name, targetLabel, target, help, close: rect(P, y, cw0, ch), save: rect(P + content - sw0, y, sw0, ch) };
}

/** UixCreativeToolDialogLayout.MacroEditor. */
export function macroEditorLayout(labelHeight, controlHeight, hotkeyTextHeight, editorInsets, deleteWidth, saveWidth) {
  const T = CREATIVE_TOOLS;
  const P = DIALOG_SHELL.padding;
  const ip = DIALOG_SHELL.insetPadding;
  const [lh, ch, dw, sw0] = [labelHeight, controlHeight, deleteWidth, saveWidth].map(tdSize);
  const th = Math.min(tdSize(hotkeyTextHeight), ch);
  const well = rect(P, DIALOG_SHELL.contentTop, toolGridExtent(T.macroColumns) + 2 * ip, toolGridExtent(T.macroRows) + 2 * ip);
  const grid = rect(well.x + ip, well.y + ip, toolGridExtent(T.macroColumns), toolGridExtent(T.macroRows));
  const content = Math.max(well.w, dw + T.buttonGap + sw0);
  const half = Math.floor((content - T.sectionGap) / 2);
  const right = P + content - half;
  let y = bottom(well) + T.sectionGap;
  const nameLabel = rect(P, y, half, lh);
  const hotkeyLabel = rect(right, y, half, lh);
  y += lh + T.headingGap;
  const name = rect(P, y, half, ch);
  const hotkeyWell = rect(right, y, half, ch);
  const hotkeyText = rect(right + T.hotkeyPaddingX, y + centerUnscaled(ch, th), Math.max(0, half - 2 * T.hotkeyPaddingX), th);
  y += ch + T.sectionGap;
  const commandsLabel = rect(P, y, content, lh);
  y += lh + T.headingGap;
  const field = rect(P, y, content - T.scrollbarGap - T.scrollbarWidth, T.macroAreaHeight);
  const scrollbar = rect(P + content - T.scrollbarWidth, y, T.scrollbarWidth, T.macroAreaHeight);
  y = bottom(field) + T.footerGap;
  return {
    width: content + 2 * P, height: y + ch + P, gridWell: well, grid, nameLabel, name, hotkeyLabel, hotkeyWell, hotkeyText, commandsLabel, field,
    editor: ctInset(field, editorInsets), scrollbar, delete: rect(P, y, dw, ch), save: rect(P + content - sw0, y, sw0, ch),
  };
}

/** UixCreativeToolDialogLayout.ScrollToolMode (no title bar). */
export function scrollToolModeLayout(modeCount, headingWidth, headingHeight, maxNameWidth, nameHeight) {
  const T = CREATIVE_TOOLS;
  const P = DIALOG_SHELL.padding;
  const count = Math.max(0, modeCount);
  const gridWidth = count * T.slotPitch;
  const content = Math.max(Math.max(T.scrollToolMinSlots * T.slotPitch, gridWidth), Math.max(tdSize(headingWidth), tdSize(maxNameWidth)));
  const heading = rect(P, P, content, tdSize(headingHeight));
  const grid = rect(P + rowOffset(content, gridWidth, T.slotPadding), bottom(heading) + T.scrollToolGap, gridWidth, count > 0 ? T.slotPitch : 0);
  const name = rect(P, bottom(grid) + T.scrollToolGap, content, tdSize(nameHeight));
  return { width: content + 2 * P, height: bottom(name) + P, heading, grid, name };
}

/** UixCreativeToolDialogLayout.ConfirmAcceptFile. */
export function confirmAcceptFileLayout(textHeight, controlHeight, ignoreWidth, acceptNextWidth, acceptWidth) {
  const T = CREATIVE_TOOLS;
  const P = DIALOG_SHELL.padding;
  const [th, ch, iw, nw, aw] = [textHeight, controlHeight, ignoreWidth, acceptNextWidth, acceptWidth].map(tdSize);
  const content = Math.max(T.acceptTextWidth, iw + T.buttonGap + nw + T.buttonGap + aw);
  const text = rect(P, DIALOG_SHELL.contentTop, content, th);
  const y = bottom(text) + T.footerGap;
  const accept = rect(P + content - aw, y, aw, ch);
  return { width: content + 2 * P, height: y + ch + P, text, ignore: rect(P, y, iw, ch), acceptNext: rect(accept.x - T.buttonGap - nw, y, nw, ch), accept };
}

// ---------- Batch 7c: JSON dialogs, spawner, castable vanilla controls ----------

export const JSON_DIALOG = {
  elementGap: 20,
  labelGap: 8,
  labelExtra: 1,
  buttonPaddingX: 8,
  switchSize: 30,
  switchPadding: 5,
  toggleGap: 4,
  dialogMargin: 10,
  defaultPadding: 10,
  tooltipMaxWidth: 350,
};

export const SPAWNER = {
  columnWidth: 400,
  columnGap: 20,
  labelGap: 6,
  rowGap: 10,
  cellRowGap: 8,
  cellGap: 12,
  cellLabelGap: 6,
  pairGap: 20,
  countInputWidth: 140,
  switchSize: 25,
  switchLabelGap: 8,
  footerGap: 10,
  areaCells: 3,
  climateCells: 2,
};

export const VANILLA_CONTROLS = {
  toggleIconInset: 4,
  dropDownArrowWidth: 20,
  dropDownChevronSize: 12,
  listLineHeight: 30,
  listTextInset: 5,
  listRowInset: 2,
  listCheckGap: 10,
  listCheckInset: 4,
  listScrollbarWidth: 10,
  sliderPadding: 4,
  sliderHandleWidth: 15,
  sliderTrackHeight: 6,
  sliderThumbSize: 16,
  sliderBubbleGap: 6,
  sliderBubblePaddingX: 7,
  sliderBubblePaddingY: 3,
};

const finiteOr = (v, d) => (Number.isFinite(v) ? v : d);

/** UixJsonDialogLayout.IsAllowed: tpManager and worldedit-* (case-insensitive); other JSON dialogs stay vanilla. */
export function jsonDialogAllowed(code) {
  if (!code) return false;
  const c = String(code).toLowerCase();
  return c === 'tpmanager' || (c.length > 'worldedit-'.length && c.startsWith('worldedit-'));
}

/** UixJsonDialogLayout.LabelWidth: measured px / (GUI scale x multiplier) + labelExtra. */
export function jsonLabelWidth(measuredPx, guiScale = 1, sizeMultiplier = 1) {
  const px0 = Number.isFinite(measuredPx) && measuredPx > 0 ? measuredPx : 0;
  const gs = safeScale(guiScale);
  const m = Number.isFinite(sizeMultiplier) && sizeMultiplier > 0 ? sizeMultiplier : 1;
  return px0 / (gs * m) + JSON_DIALOG.labelExtra;
}

/** UixJsonDialogLayout.SplitDynamicSelect: "v1||v2\nn1||n2\ncurrent". */
export function splitDynamicSelect(value) {
  const parts = String(value).split('\n');
  return { values: parts[0].split('||'), names: parts[1].split('||'), current: parts[2] };
}

/**
 * UixJsonDialogLayout.Compute. rows: [{ topPadding, bottomPadding, elements: [{ width, height, paddingLeft, labelWidth, kind, toggleCount }] }],
 * kind: 'control' | 'textButton' | 'switch' | 'toggleGroup' | 'none'. Card coordinates (padding included); the dialog adds dialogMargin around it.
 */
export function jsonDialogLayout(rows, sizeMultiplier, padding, labelLineHeight) {
  const J = JSON_DIALOG;
  const m = Number.isFinite(sizeMultiplier) && sizeMultiplier > 0 ? sizeMultiplier : 1;
  const p = Number.isFinite(padding) && padding >= 0 ? padding : J.defaultPadding;
  const lh = Number.isFinite(labelLineHeight) && labelLineHeight > 0 ? labelLineHeight : 0;
  const elements = [];
  let maxX = p;
  let maxY = p;
  const extend = (r) => { maxX = Math.max(maxX, r.x + r.w); maxY = Math.max(maxY, r.y + r.h); };
  let y = 0;
  let key = 1;
  (rows ?? []).forEach((row, ri) => {
    if (!row) return;
    y += finiteOr(row.topPadding ?? 0, 0);
    let rowHeight = 0;
    let x = 0;
    (row.elements ?? []).forEach((e, ci) => {
      const w = finiteOr(e.width, 0);
      const h = finiteOr(e.height, 0);
      rowHeight = Math.max(rowHeight, h);
      x += finiteOr(e.paddingLeft ?? 0, 0);
      const labelW = Math.max(0, finiteOr(e.labelWidth ?? 0, 0));
      let num = 0;
      let label = rect(0, 0, 0, 0);
      let hover = rect(0, 0, 0, 0);
      const top = p + y * m;
      if (labelW > 0) {
        const line = lh > 0 ? Math.min(lh, h * m) : h * m;
        label = rect(p + x * m, top + Math.max(0, (h * m - line) / 2), labelW * m, line);
        hover = rect(p + x * m, top, labelW * m, h * m);
        num = labelW + J.labelGap;
        extend(hover);
      }
      const cxu = (x + num) * m;
      const cyu = y * m;
      const cwu = Math.max(0, (w - num) * m);
      const chu = h * m;
      const kind = e.kind ?? 'control';
      const control = kind === 'textButton' ? rect(p + cxu, p + cyu, cwu + 2 * J.buttonPaddingX, chu)
        : kind === 'switch' ? rect(p + cxu, p + cyu, J.switchSize * m, J.switchSize * m)
          : kind === 'none' ? rect(p + cxu, p + cyu, 0, 0)
            : rect(p + cxu, p + cyu, cwu, chu);
      const toggles = [];
      if (kind === 'toggleGroup' && e.toggleCount > 0) {
        const n = e.toggleCount;
        const per = Math.trunc((Math.trunc(h) - 4 * n) / n);
        for (let i = 0; i < n; i++) {
          const t = rect(p + cxu * m, p + cyu * m + i * (J.toggleGap + per), Math.max(0, cwu * m), Math.max(0, (per - 4) * m));
          toggles.push(t);
          extend(t);
        }
      } else if (kind !== 'none' && kind !== 'toggleGroup') {
        extend(control);
      }
      elements.push({ row: ri, column: ci, key, label, labelHover: hover, control, toggles });
      key++;
      x += w + J.elementGap;
    });
    y += rowHeight + finiteOr(row.bottomPadding ?? 0, 0);
  });
  return { elements, cardWidth: maxX + p, cardHeight: maxY + p, padding: p };
}

const spSize = (v) => (Number.isFinite(v) && v > 0 ? v : 0);

/** UixSpawnerLayout.Cells: equal cells (short label + field) over the column. */
export function spawnerCells(x, y, count, labelWidth, labelHeight, controlHeight) {
  const S = SPAWNER;
  if (count <= 0) return { labels: [], inputs: [] };
  const [lw, lh, ch] = [labelWidth, labelHeight, controlHeight].map(spSize);
  const cell = (S.columnWidth - S.cellGap * (count - 1)) / count;
  const labels = [];
  const inputs = [];
  for (let i = 0; i < count; i++) {
    const cx = roundHalfUp(x + i * (cell + S.cellGap));
    const field = Math.floor(Math.max(0, cell - lw - S.cellLabelGap));
    labels.push(rect(cx, y + centerUnscaled(ch, lh), lw, lh));
    inputs.push(rect(cx + lw + S.cellLabelGap, y, field, ch));
  }
  return { labels, inputs };
}

/** UixSpawnerLayout.Compute (two columns). */
export function spawnerLayout(labelHeight, controlHeight, spawnCountLabelHeight, areaLabelWidth, climateLabelWidth, closeWidth, saveWidth) {
  const S = SPAWNER;
  const lh = spSize(labelHeight);
  const ch = spSize(controlHeight);
  const scl = Math.max(lh, spSize(spawnCountLabelHeight));
  const P = DIALOG_SHELL.padding;
  const lx = P;
  const rx = P + S.columnWidth + S.columnGap;
  const half = Math.floor((S.columnWidth - S.pairGap) / 2); // whole units (R9)
  const g = {};
  let ly = DIALOG_SHELL.contentTop;
  g.entitiesLabel = rect(lx, ly, S.columnWidth, lh);
  g.entities = rect(lx, ly + lh + S.labelGap, S.columnWidth, ch);
  ly += lh + S.labelGap + ch + S.rowGap;
  g.areaLabel = rect(lx, ly, S.columnWidth, lh);
  ly += lh + S.labelGap;
  const a1 = spawnerCells(lx, ly, S.areaCells, areaLabelWidth, lh, ch);
  ly += ch + S.cellRowGap;
  const a2 = spawnerCells(lx, ly, S.areaCells, areaLabelWidth, lh, ch);
  ly += ch + S.rowGap;
  g.areaLabels = [...a1.labels, ...a2.labels];
  g.areaInputs = [...a1.inputs, ...a2.inputs];
  g.rangeModeLabel = rect(lx, ly, S.columnWidth, lh);
  g.rangeMode = rect(lx, ly + lh + S.labelGap, S.columnWidth, ch);
  ly += lh + S.labelGap + ch + S.rowGap;
  g.minRangeLabel = rect(lx, ly, half, lh);
  g.maxRangeLabel = rect(lx + half + S.pairGap, ly, half, lh);
  g.minRange = rect(lx, ly + lh + S.labelGap, half, ch);
  g.maxRange = rect(lx + half + S.pairGap, ly + lh + S.labelGap, half, ch);
  ly += lh + S.labelGap + ch + S.rowGap;
  g.climateModeLabel = rect(lx, ly, S.columnWidth, lh);
  g.climateMode = rect(lx, ly + lh + S.labelGap, S.columnWidth, ch);
  ly += lh + S.labelGap + ch + S.rowGap;
  const c1 = spawnerCells(lx, ly, S.climateCells, climateLabelWidth, lh, ch);
  ly += ch + S.cellRowGap;
  const c2 = spawnerCells(lx, ly, S.climateCells, climateLabelWidth, lh, ch);
  ly += ch;
  g.climateLabels = [...c1.labels, ...c2.labels];
  g.climateInputs = [...c1.inputs, ...c2.inputs];
  let ry = DIALOG_SHELL.contentTop;
  g.intervalLabel = rect(rx, ry, S.columnWidth, lh);
  g.interval = rect(rx, ry + lh + S.labelGap, S.countInputWidth, ch);
  ry += lh + S.labelGap + ch + S.rowGap;
  g.maxEntitiesLabel = rect(rx, ry, S.columnWidth, lh);
  g.maxEntities = rect(rx, ry + lh + S.labelGap, S.countInputWidth, ch);
  ry += lh + S.labelGap + ch + S.rowGap;
  g.spawnCountLabel = rect(rx, ry, S.columnWidth, scl);
  g.spawnCount = rect(rx, ry + scl + S.labelGap, S.countInputWidth, ch);
  ry += scl + S.labelGap + ch + S.rowGap;
  const switchRow = Math.max(S.switchSize, lh);
  const labelX = rx + S.switchSize + S.switchLabelGap;
  const labelW = S.columnWidth - S.switchSize - S.switchLabelGap;
  g.primerSwitch = rect(rx, ry + centerUnscaled(switchRow, S.switchSize), S.switchSize, S.switchSize);
  g.primerLabel = rect(labelX, ry + centerUnscaled(switchRow, lh), labelW, lh);
  ry += switchRow + S.rowGap;
  g.rechargeSwitch = rect(rx, ry + centerUnscaled(switchRow, S.switchSize), S.switchSize, S.switchSize);
  g.rechargeLabel = rect(labelX, ry + centerUnscaled(switchRow, lh), labelW, lh);
  ry += switchRow + S.rowGap;
  g.maxChargeLabel = rect(rx, ry, half, lh);
  g.rechargeRateLabel = rect(rx + half + S.pairGap, ry, half, lh);
  g.maxCharge = rect(rx, ry + lh + S.labelGap, half, ch);
  g.rechargeRate = rect(rx + half + S.pairGap, ry + lh + S.labelGap, half, ch);
  ry += lh + S.labelGap + ch;
  const content = 2 * S.columnWidth + S.columnGap;
  const footerY = Math.max(ly, ry) + S.footerGap;
  const cw0 = spSize(closeWidth);
  const sw0 = spSize(saveWidth);
  g.close = rect(P, footerY, cw0, ch);
  g.save = rect(P + content - sw0, footerY, sw0, ch);
  g.width = content + 2 * P;
  g.height = footerY + ch + P;
  return g;
}

/** UixVanillaControlLayout.SliderFraction. */
export function sliderFraction(value, min, max) {
  if (max <= min) return 0;
  return Math.min(1, Math.max(0, (value - min) / (max - min)));
}

/** UixVanillaControlLayout.Slider: track over vanilla's mouse range, fill to the thumb, thumb on the value (render pixels = CSS px here). */
export function sliderControlGeometry(bounds, padding, handleWidth, value, min, max, trackHeight, thumbSize) {
  const pad = Math.max(0, finiteOr(padding, 0));
  const range = Math.max(0, bounds.w - 2 * pad - Math.max(0, finiteOr(handleWidth, 0)) / 2);
  const fraction = sliderFraction(value, min, max);
  const left = bounds.x + pad;
  const th = Math.min(Math.max(0, finiteOr(trackHeight, 0)), Math.max(0, bounds.h));
  const cy = bounds.y + bounds.h / 2;
  const track = rect(left, cy - th / 2, range, th);
  const thumbX = left + range * fraction;
  const ts = Math.max(0, finiteOr(thumbSize, 0));
  return { track, fill: rect(left, cy - th / 2, range * fraction, th), thumb: rect(thumbX - ts / 2, cy - ts / 2, ts, ts), thumbCenterX: thumbX, fraction };
}

/** UixVanillaControlLayout.ToggleIconRect. */
export function toggleIconRect(bounds, unit = 1) {
  const inset = VANILLA_CONTROLS.toggleIconInset * finiteOr(unit, 1);
  return rect(bounds.x + inset, bounds.y + inset, Math.max(0, bounds.w - 2 * inset), Math.max(0, bounds.h - 2 * inset));
}

/** UixVanillaControlLayout.DropDownArrowRect. */
export function dropDownArrowRect(bounds, unit = 1) {
  const w = Math.min(Math.max(0, bounds.w), VANILLA_CONTROLS.dropDownArrowWidth * finiteOr(unit, 1));
  return rect(bounds.x + bounds.w - w, bounds.y, w, bounds.h);
}

/** UixVanillaControlLayout.ListRowRect. */
export function listRowRect(left, top, width, index, unit = 1, scroll = 0, scrolls = false) {
  const V = VANILLA_CONTROLS;
  const u = finiteOr(unit, 1);
  const pitch = V.listLineHeight * u;
  const inset = V.listRowInset * u;
  const lane = scrolls ? V.listScrollbarWidth * u : 0;
  return rect(left + inset, top + index * pitch - finiteOr(scroll, 0) + inset, Math.max(0, width - 2 * inset - lane), Math.max(0, pitch - 2 * inset));
}

// ---------- Main menu welcome screen (UixMainMenuLayout / UixCreditsRoll / UixMainMenuStyles; FEAT-0057) ----------

/** UixCreditsRoll.LineHeight: heading or name line height (unscaled). */
export const creditsLineHeight = (kind) => (kind === 'heading' ? CREDITS_ROLL.headingLineHeight : CREDITS_ROLL.nameLineHeight);

/** UixCreditsRoll.LineTops: top of every line ([{ kind, text }]) plus the content height last; SectionGap above every heading but the first. */
export function creditsLineTops(lines, scale = 1) {
  const s = safeScale(scale);
  const tops = [];
  let y = 0;
  lines.forEach((line, i) => {
    if (i > 0 && line.kind === 'heading') y += CREDITS_ROLL.sectionGap * s;
    tops.push(y);
    y += creditsLineHeight(line.kind) * s;
  });
  tops.push(y);
  return tops;
}

/** UixCreditsRoll.ContentTop: content top after t seconds at speed px/s, starting at startTop, looping (content + viewport). */
export function creditsContentTop(t, speed, contentHeight, viewportHeight, startTop) {
  const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
  const content = fin(contentHeight);
  const viewport = fin(viewportHeight);
  const cycle = content + viewport;
  if (cycle <= 0) return 0;
  const start = clamp(Number.isFinite(startTop) ? startTop : 0, -content, viewport);
  const travelled = Math.max(0, Number.isFinite(t) ? t : 0) * fin(speed) + (viewport - start);
  const inCycle = ((travelled % cycle) + cycle) % cycle;
  return viewport - inCycle;
}

/** UixCreditsRoll.FadeAlpha: 1 in the middle, smoothstep to 0 over fadeHeight at both edges, 0 outside. */
export function creditsFadeAlpha(centerY, viewportHeight, fadeHeight) {
  if (!Number.isFinite(centerY) || !(viewportHeight > 0) || centerY < 0 || centerY > viewportHeight) return 0;
  if (!(fadeHeight > 0)) return 1;
  const smooth = (t) => { const c = clamp(t, 0, 1); return c * c * (3 - 2 * c); };
  return Math.min(smooth(centerY / fadeHeight), smooth((viewportHeight - centerY) / fadeHeight));
}

/**
 * UixMainMenuLayout.WorldTabs: tabs inside a strip panel above the dialog (panel padding around them), never above y 0. countOrWidths:
 * a tab count (every tab worldTabWidth) or the tabs' content widths (unscaled label at the drawn font + side padding): each tab
 * worldTabWidth grown to its content (UixRowFit.Grow), so a heavier font weight widens it instead of cutting the label.
 */
export function mainMenuWorldTabs(dialog, countOrWidths, scale = 1) {
  const s = safeScale(scale);
  const M = MAIN_MENU;
  const contents = Array.isArray(countOrWidths) ? countOrWidths : Array.from({ length: Math.max(0, countOrWidths | 0) }, () => 0);
  const pad = M.worldTabStripPadding * s;
  // Top and bottom edges snapped (R2); each width and the spacing rounded, accumulated on whole px (R13: every space equal).
  const y = roundHalfUp(Math.max(0, dialog.y - (M.worldTabDialogGap + M.worldTabStripPadding + M.worldTabHeight) * s - pad) + pad);
  const h = roundHalfUp(y + M.worldTabHeight * s) - y;
  let x = roundHalfUp(dialog.x + (M.worldTabIndent + M.worldTabStripPadding) * s);
  const gap = roundHalfUp(M.worldTabSpacing * s);
  return contents.map((c) => {
    const w = roundHalfUp(rowGrow(M.worldTabWidth, c) * s);
    const r = rect(x, y, w, h);
    x += w + gap;
    return r;
  });
}

/** UixMainMenuLayout.WorldTabStrip: the mainmenu.worldtabs panel, the tabs' bounding box grown by the strip padding. */
export function mainMenuWorldTabStrip(tabs, scale = 1) {
  if (!tabs.length) return rect(0, 0, 0, 0);
  const pad = roundHalfUp(MAIN_MENU.worldTabStripPadding * safeScale(scale));
  const x = Math.min(...tabs.map((t) => t.x));
  const y = Math.min(...tabs.map((t) => t.y));
  const r = Math.max(...tabs.map((t) => t.x + t.w));
  const b = Math.max(...tabs.map((t) => t.y + t.h));
  return rect(x - pad, y - pad, r - x + 2 * pad, b - y + 2 * pad);
}

/**
 * UixMainMenuScreenLayout.Compute: the whole main menu (screen px) for a window w x h, the GUI scale, vanilla's sidebar
 * width, count buttons buttonHeight high (unscaled) and a logo of aspect w / h -> { bar, buttons[], credits, logo, greeting,
 * greetingClose, creditsMode } (w 0 = hidden; creditsMode 'wide' | 'narrow' | 'hidden' = UixMainMenuCreditsMode). A function of the current window size and GUI scale only (the mod re-lays out on every resize).
 * - Bar: edge to edge along the window bottom (always the full window width, barHeight); it holds the account text, vanilla's
 *   quote and the version.
 * - Left column: the buttons vertically centred in the window, buttonsBarGap clear of the bar and not above top (only a window too
 *   short for the stack moves them). They may sit in vanilla's invisible home-click zone: a click on a button reaches the button.
 * - Credits: a column at the right edge from the window top down to the bar: creditsWidth wide when that clears the left column
 *   (centerGap), else creditsNarrowWidth wide when that does (narrow fallback, user decision 2026-12-08: rows stacked), else hidden;
 *   hidden too when shorter than creditsMinHeight.
 * - Logo (user decision 2026-12-06): the whole image scaled uniformly to fit the whole window (contain, never cropped), centred
 *   on the window; static, behind everything else (buttons, credits, greeting box and bar draw over it).
 * - Greeting (vanilla's box): greetingHeight high (unscaled; the mod measures the text and gives at least M.greetingHeight, the box grows
 *   upwards, UixMainMenuScreenLayout.FitGreeting), horizontally centred between the window centre and the credits' left edge (the window's right edge
 *   without credits), greetingBarGap above the bar; shifted left to stay centerGap clear of the credits; hidden when it does not
 *   fit between the column and the credits (centerGap each side) or would reach above top.
 * - Greeting close button: greetingCloseSize square, greetingCloseInset in from the box's top-right corner.
 */
export function mainMenuScreen(windowWidth, windowHeight, scale, sidebarWidth, count, buttonHeight, logoAspect, greetingHeight = MAIN_MENU_SCREEN.greetingHeight) {
  const M = MAIN_MENU_SCREEN;
  const s = safeScale(scale);
  const fin = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
  const W = fin(windowWidth);
  const H = fin(windowHeight);
  const side = fin(sidebarWidth);
  const empty = rect(0, 0, 0, 0);

  // The bottom bar, edge to edge.
  const barH = Math.min(H, M.barHeight * s);
  const barTop = H - barH;
  const bar = rect(0, barTop, W, barH);

  // Left column: the buttons only, on whole device px (R13: button height and gap rounded each, then stacked by the whole-px
  // pitch, so every gap is equal; R2 for the column's left and right edges).
  const colLeft = roundHalfUp(M.padding * s);
  const colW = Math.max(0, roundHalfUp(side - M.padding * s) - colLeft);
  const n = Math.max(0, count | 0);
  const total = stackTotal(stack(0, fin(buttonHeight), M.buttonGap, s), n);
  // Vertically centred in the window by the rounded total; a window too short for that keeps the stack clear of the bar, then
  // below top.
  const latest = barTop - M.buttonsBarGap * s - total;
  const buttonsTop = Math.max(M.top * s, Math.min(H / 2 - total / 2, latest));
  const column = stack(buttonsTop, fin(buttonHeight), M.buttonGap, s);
  const buttons = Array.from({ length: n }, (_, i) => rect(colLeft, stackStart(column, i), colW, column.size));

  // Right: the credits column, from the window top to the bar: wide when it clears the left column, else narrow, else none.
  const cg = M.centerGap * s;
  const creditsX = W - (M.creditsMargin + M.creditsWidth) * s;
  const narrowX = W - (M.creditsMargin + M.creditsNarrowWidth) * s;
  const tallEnough = barTop >= M.creditsMinHeight * s;
  const creditsMode = !tallEnough ? 'hidden' : creditsX >= side + cg ? 'wide' : narrowX >= side + cg ? 'narrow' : 'hidden';
  const credits = creditsMode === 'wide' ? rect(creditsX, 0, M.creditsWidth * s, barTop)
    : creditsMode === 'narrow' ? rect(narrowX, 0, M.creditsNarrowWidth * s, barTop) : empty;

  // The logo: the whole image, uniformly scaled to fit the whole window (contain, never cropped), centred on it; the buttons,
  // credits, greeting box and bar draw over it.
  const aspect = Number.isFinite(logoAspect) && logoAspect > 0 ? logoAspect : 0;
  const logoH = aspect > 0 ? Math.min(W / aspect, H) : 0;
  const logoW = logoH * aspect;
  const logo = logoW > 0 && logoH > 0 ? rect((W - logoW) / 2, (H - logoH) / 2, logoW, logoH) : empty;

  // The greeting box: centred between the window centre and the credits' left edge (the window's right edge without credits),
  // greetingBarGap above the bar; shifted left to stay centerGap clear of the credits, never into the button column; hidden
  // when the zone between them is too narrow or the box would reach above top.
  const creditsLeft = credits.w > 0 ? credits.x : W;
  const zoneLeft = side + cg;
  const zoneRight = creditsLeft - cg;
  const zoneW = Math.max(0, zoneRight - zoneLeft);
  const cx = (W / 2 + creditsLeft) / 2;

  const gw = M.greetingWidth * s;
  const gh = Math.max(M.greetingHeight, fin(greetingHeight)) * s;
  const greetingBottom = barTop - M.greetingBarGap * s;
  const greeting = gw > 0 && gw <= zoneW && greetingBottom - gh >= M.top * s
    ? rect(clamp(cx - gw / 2, zoneLeft, zoneRight - gw), greetingBottom - gh, gw, gh)
    : empty;
  const cs = M.greetingCloseSize * s;
  const ci = M.greetingCloseInset * s;
  const greetingClose = greeting.w > 0 ? rect(greeting.x + greeting.w - ci - cs, greeting.y + ci, cs, cs) : empty;
  return { bar, buttons, credits, logo, greeting, greetingClose, creditsMode };
}

/**
 * UixMainMenuStyles.Greeting / Bar defaults (hex): mainmenu.greeting (vanilla's welcome box,
 * translucent: the theme surface at greetingFillAlpha so the logo shows through, border hairline, text colour) and mainmenu.bar
 * (the edge-to-edge bottom bar: theme background at barFillAlpha, top hairline).
 */
export function mainMenuScreenColors(theme) {
  const S = MAIN_MENU_STYLE;
  return {
    greetingFill: C.toHex(C.multiplyAlpha(tok(theme, 'surface'), S.greetingFillAlpha)),
    greetingBorder: C.toHex(C.multiplyAlpha(tok(theme, 'border'), S.greetingBorderAlpha)),
    greetingText: C.toHex(tok(theme, 'text')),
    // mainmenu.greeting.close = the shared close recipe (UixCloseButtonStyles.Close, CO-01 / D8): muted "x", hover raised surface +
    // text "x" (never danger), pressed raised surface darkened 20 %.
    closeText: C.toHex(tok(theme, 'text-muted')),
    closeHoverFill: C.toHex(tok(theme, 'surface-raised')),
    closeHoverText: C.toHex(tok(theme, 'text')),
    closeActiveFill: C.toHex(C.darken(tok(theme, 'surface-raised'), 0.2)),
    barFill: C.toHex(C.multiplyAlpha(tok(theme, 'background'), S.barFillAlpha)),
    barBorder: C.toHex(C.multiplyAlpha(tok(theme, 'border'), S.barBorderAlpha)),
    barText: C.toHex(tok(theme, 'text-muted')),
    // mainmenu.home.scrim (UixMainMenuStyles.HomeScrim): the theme overlay at homeScrimAlpha over the logo and credits behind the
    // other menu screens (ShowHomeLayerBehindScreens, user decision 2026-12-08).
    homeScrim: C.toHex(C.multiplyAlpha(tok(theme, 'overlay'), S.homeScrimAlpha)),
  };
}

/**
 * Inline style of the edge-to-edge bottom bar (mainmenu.bar) at GUI scale s, shared by the home mock and every menu section
 * (PG-01: the sections drew 13 px text and a max(1, s) / 1 px top line): C# MainMenuBarElement (text BarFontSize, content inset
 * and least gap BarPadding, top line max(1, roundHalfUp(1 x s)) = line(1, s)). sc = mainMenuScreenColors(theme). No rect.
 */
export function mainMenuBarStyle(s, sc) {
  const M = MAIN_MENU_SCREEN;
  return `font-size:${M.barFontSize * s}px;padding:0 ${M.barPadding * s}px;gap:${M.barPadding * s}px;`
    + `background:${sc.barFill};border-top:${line(1, s)}px solid ${sc.barBorder};color:${sc.barText}`;
}

/**
 * UixMainMenuStyles defaults (hex): credit name / heading text (white; headings bold and larger), footer text, the Worlds tab strip panel (mainmenu.worldtabs) and its
 * tabs (mainmenu.worldtab hover fill, mainmenu.worldtab.active underline).
 */
export function mainMenuColors(theme) {
  const S = MAIN_MENU_STYLE;
  return {
    name: C.toHex(C.withAlpha(C.WHITE, S.nameAlpha)),
    heading: C.toHex(C.withAlpha(C.lighten(tok(theme, 'primary'), S.headingTextMix), 1)),
    footer: C.toHex(tok(theme, 'text-muted')),
    stripFill: C.toHex(C.multiplyAlpha(tok(theme, 'background'), S.tabFillAlpha)),
    stripBorder: C.toHex(C.multiplyAlpha(tok(theme, 'border'), S.tabBorderAlpha)),
    tabText: C.toHex(tok(theme, 'text-muted')),
    tabHover: C.toHex(C.multiplyAlpha(tok(theme, 'surface-raised'), S.tabHoverFillAlpha)),
    tabActiveText: C.toHex(tok(theme, 'text')),
    tabIndicator: C.toHex(tok(theme, 'primary')),
  };
}
