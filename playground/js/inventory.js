// Inventory controls (DES-0010): item slot frames, the hotbar and the choice grid.
//
// SYNC: every constant in this file mirrors a C# constant. C# is the source of truth; a sync test compares them
// (flat `export const NAME = { key: value, ... };` object literals, keys = the C# names in camelCase / kebab tokens).
//   SLOT_GRID              <- UixSlotGridLayout   (SlotSize, SlotPadding, Pitch, ItemSize, DefaultMaxVisibleRows)
//   SLOT_STYLE             <- UixSlotStyles       (every public float const)
//   SLOT_STATE_BORDER      <- UixSlotStyles.Resolve: border colour token per UixSlotState
//   SLOT_STATE_BORDER_WIDTH<- UixSlotStyles.Resolve: border width per UixSlotState
//   SLOT_STATE_FILL        <- UixSlotStyles.Resolve: fill recipe per UixSlotState (see slotStyles below)
//   HOTBAR_LAYOUT          <- UixHotbarLayout     (every public const)
//   HOTBAR_PANEL           <- UixHotbarStyles.Panel (radius token, elevation)
//   CHOICE_GRID            <- UixChoiceGrid       (every public float const)
//   WAYPOINT_CELLS         <- UixWaypointDialogLayout (ColorCell, ColorGap, IconCell, IconGap)
//   VANILLA_UI_SWITCHES    <- UixVanillaUiConfigJson.Keys (order) + UixVanillaUiConfig.Default (values)

import * as C from './color.js';

export const SLOT_GRID = {
  slotSize: 48,
  slotPadding: 3,
  pitch: 51,
  itemSize: 25.6,
  defaultMaxVisibleRows: 7,
};

export const SLOT_STYLE = {
  emphasisBorderWidth: 2,
  backgroundTintAmount: 0.12,
  tintBorderAmount: 0.55,
  tintHoverBorderAmount: 0.7,
  tintBorderWidth: 1,
  tintDisabledFactor: 0.5,
  wellAlpha: 0.85,
  wellTopMix: 0.35,
  hoverDarken: 0.15,
  highlightMix: 0.25,
};

/** UixSlotState (camelCase) -> theme colour token of the frame border. */
export const SLOT_STATE_BORDER = {
  normal: 'border',
  hover: 'text-muted',
  highlighted: 'primary',
  selected: 'focus-ring',
};

/** UixSlotState -> border width (unscaled px); 2 = SLOT_STYLE.emphasisBorderWidth. */
export const SLOT_STATE_BORDER_WIDTH = {
  normal: 1,
  hover: 1,
  highlighted: 2,
  selected: 2,
};

/**
 * UixSlotState -> fill recipe:
 *   well         = background mixed wellTopMix toward surface-raised -> background
 *   raised       = surface-raised -> surface-raised darkened by hoverDarken
 *   well-primary = both well stops mixed highlightMix toward primary
 * every stop at alpha wellAlpha, gradient top to bottom (180deg), radius = theme radius sm.
 */
export const SLOT_STATE_FILL = {
  normal: 'well',
  hover: 'raised',
  highlighted: 'well-primary',
  selected: 'raised',
};

export const HOTBAR_LAYOUT = {
  hotbarSlotCount: 10,
  backpackSlotCount: 4,
  skillSlotId: 10,
  offhandSlotId: 11,
  vanillaBarWidth: 850,
  vanillaBarHeight: 80,
  vanillaComposerGrowY: 20,
  vanillaAlignOffsetY: 5,
  vanillaSlotY: 10,
  vanillaOffhandX: 10,
  vanillaHotbarX: 110,
  vanillaBackpackRightInset: 10,
  panelPadding: 6,
  popupGap: 74,
  popupPaddingX: 10,
  popupPaddingY: 4,
  popupMaxWidth: 400,
  tooltipOffsetX: 10,
  tooltipOffsetY: 15,
  tooltipPaddingX: 8,
  tooltipPaddingY: 4,
  popupFadeInSeconds: 0.15,
  popupFadeOutSeconds: 0.35,
  popupShowSeconds: 3.5,
};

/** UixHotbarStyles.Panel = UixSelectionStyles.RaisedSurface(theme, Radii.Lg, 3): the raised-card gradient + border. */
export const HOTBAR_PANEL = {
  radius: 'lg',
  elevation: 3,
};

export const CHOICE_GRID = {
  glyphInset: 3,
  ringOffset: 2,
  ringWidth: 2,
  swatchHoverGrow: 0.08,
};

export const WAYPOINT_CELLS = {
  colorCell: 22,
  colorGap: 6,
  iconCell: 30,
  iconGap: 4,
};

/** UixSlotTagLayout (batch 6d G8): the tag over a slot's top-left corner (trader price tags; style classes slot.tag / currency). */
export const SLOT_TAG = {
  insetX: 2,
  insetY: 1,
  paddingX: 3,
  height: 14,
  fontSize: 12, // D5 hard floor (was 10)
  iconSize: 12, // UixIconScale.Xs (TY-09; was 10)
  iconGap: 1,
};

/** UixSlotTagLayout.Compute at scale 1: the tag pill, text x, icon centre x, centre y. */
export function slotTagLayout(slot, textWidth, withIcon) {
  const T = SLOT_TAG;
  const text = Number.isFinite(textWidth) && textWidth > 0 ? textWidth : 0;
  const icon = withIcon ? T.iconSize : 0;
  const gap = withIcon && text > 0 ? T.iconGap : 0;
  const x = slot.x + T.insetX;
  const y = slot.y + T.insetY;
  const w = Math.min(T.paddingX + text + gap + icon + T.paddingX, Math.max(0, slot.w - 2 * T.insetX));
  const iconCenterX = withIcon ? Math.min(x + T.paddingX + text + gap + icon / 2, x + w - T.paddingX - icon / 2) : 0;
  return { tag: { x, y, w, h: T.height }, textX: x + T.paddingX, iconCenterX, centerY: y + T.height / 2 };
}

/** betteruix-vanilla.json switches in file order (UixVanillaUiConfigJson.Keys) with their defaults (UixVanillaUiConfig.Default). */
export const VANILLA_UI_SWITCHES = {
  replaceContainerDialog: true,
  replaceHotbar: true,
  replaceWaypointDialogs: true,
  replaceWorldMapFrame: true,
  replaceTitleBarMovableMenu: true,
  replaceMachineDialogs: true,
  replaceSelectorDialogs: true,
  replaceInventoryDialog: true,
  replaceCharacterDialog: true,
  replaceDeathScreen: true,
  replaceCharacterStatsPanel: true,
  replaceSettingsWindow: true,
  replaceTextInputDialogs: true,
  replaceBookDialogs: true,
  replaceJournalDialog: true,
  replaceConfirmDialog: true,
  replaceHandbookDialog: true,
  replaceCharacterCreation: true,
  replaceNpcDialogue: true,
  replaceSystemDialogs: true,
  replaceTraderDialogs: true,
  replaceChatDialog: true,
  replaceCreativeInventory: true,
  replaceCreativeToolDialogs: true,
  routeEscapeToPopups: true,
  replaceJsonDialogs: true,
  showNutritionBar: true,
  mergeEnvironmentPanel: true,
  replaceMainMenu: true,
  replaceMainMenuWorlds: true,
  replaceMainMenuSettings: true,
  restyleBetterModsScreen: true,
  restyleLoadingScreens: true,
  restylePauseMenu: true,
  customizePlaystyleAsDialog: true,
  showMovieCredits: true,
  replaceMainMenuWorldEdit: true,
  quickReturnHome: true,
  showHomeLayerBehindScreens: true,
  replaceMainMenuConfirm: true,
  replaceMainMenuMessage: true,
  replaceMainMenuModDownloads: true,
  replaceMainMenuLoginUpdate: true,
  replaceMainMenuServerDashboard: true,
  restyleMainMenuDevLog: true,
  skinEvenBetterHandbook: true,
  restyleBetterModsIconButtons: true,
  restyleBetterModsLicense: true,
  restyleBetterModsInstallQueue: true,
  restyleBetterModsLog: true,
  restyleBetterModsProgress: true,
  restyleBetterModsToasts: true,
  restyleBetterModsLicenseDialog: true,
  restyleBetterModsOpenPageDialog: true,
  restyleBetterModsPerformanceDialog: true,
  restyleBetterModsProfilesDialog: true,
  restyleBetterModsBrowserDialog: true,
  restyleBetterModsConfigDialog: true,
};

export const SLOT_STATES = Object.keys(SLOT_STATE_BORDER);

const rgb = (theme, token) => C.parseHex(theme.colors[token]);

/** Style class of the slot frame (UixSlotStyles.ClassName): normal / hover / active = highlighted; demo slots carry it as data-uix-style. */
export const SLOT_CLASS = 'slot';

/** Style class of a selected slot frame (UixSlotStyles.SelectedClass; its normal state is used). */
export const SLOT_SELECTED_CLASS = 'slot.selected';

/** Style class of the bag-colour tint layer (UixSlotStyles.TintedClass); the demo element carries it as data-uix-style. */
export const SLOT_TINTED_CLASS = 'slot.tinted';

/**
 * UixSlotStyles.Tinted defaults per UixSlotState: { fill, border } strengths (0..1) of the tint layer. Highlighted /
 * selected map to the class's active state (no accent, the emphasis border stays).
 */
export function slotTintStrengths() {
  const S = SLOT_STYLE;
  const fill = S.backgroundTintAmount;
  return {
    normal: { fill, border: S.tintBorderAmount },
    hover: { fill, border: S.tintHoverBorderAmount },
    highlighted: { fill, border: 0 },
    selected: { fill, border: 0 },
    disabled: { fill: Math.fround(fill * S.tintDisabledFactor), border: Math.fround(S.tintBorderAmount * S.tintDisabledFactor) },
  };
}

/**
 * UixSlotStyles.TintColor: tint composited (source-over) onto base at amount; the tint's alpha is ignored. Out alpha
 * amount + base.a * (1 - amount); amount <= 0 returns base. float32 like the C# maths.
 */
export function slotTintColor(base, tint, amount) {
  const f = Math.fround;
  const clamp01 = (v) => (v < 0 ? 0 : v > 1 ? 1 : v);
  if (!(amount > 0)) return base;
  const a = f(Math.min(amount, 1));
  const baseWeight = f(f(clamp01(base.a)) * f(1 - a));
  const outA = f(a + baseWeight);
  const ch = (t, b) => f(f(f(clamp01(t) * a) + f(b * baseWeight)) / outA);
  return { r: ch(tint.r, base.r), g: ch(tint.g, base.g), b: ch(tint.b, base.b), a: outA };
}

/**
 * UixSlotStyles.Resolve for every state: { [state]: { from, to, border, width } } (hex colours, unscaled width).
 * Same float32 colour maths as C# (color.js). With tintHex, UixSlotStyles.Tint with the default slot.tinted layers is
 * applied (the slot's own colour, ItemSlot.HexBackgroundColor, composited over both fill stops and, as the accent, over
 * the border). The playground demo draws the tint as a .uix-slot__tint overlay instead (same result, exportable).
 */
export function slotStyles(theme, tintHex = null) {
  const S = SLOT_STYLE;
  const bg = rgb(theme, 'background');
  const raised = rgb(theme, 'surface-raised');
  const primary = rgb(theme, 'primary');
  const tint = tintHex ? C.tryParseHex(tintHex) : null;
  const strengths = slotTintStrengths();
  const wellTop = C.withAlpha(C.mix(bg, raised, S.wellTopMix), S.wellAlpha);
  const wellBottom = C.withAlpha(bg, S.wellAlpha);
  const fills = {
    well: [wellTop, wellBottom],
    raised: [C.withAlpha(raised, S.wellAlpha), C.withAlpha(C.darken(raised, S.hoverDarken), S.wellAlpha)],
    'well-primary': [
      C.withAlpha(C.mix(wellTop, primary, S.highlightMix), S.wellAlpha),
      C.withAlpha(C.mix(wellBottom, primary, S.highlightMix), S.wellAlpha),
    ],
  };
  const out = {};
  for (const state of SLOT_STATES) {
    const [from, to] = fills[SLOT_STATE_FILL[state]];
    const k = strengths[state];
    const tinted = (c, amount) => (tint ? slotTintColor(c, tint, amount) : c);
    const width = SLOT_STATE_BORDER_WIDTH[state];
    out[state] = {
      from: C.toHex(tinted(from, k.fill)),
      to: C.toHex(tinted(to, k.fill)),
      border: C.toHex(tinted(rgb(theme, SLOT_STATE_BORDER[state]), k.border)),
      width: tint && k.border > 0 ? Math.max(width, S.tintBorderWidth) : width,
    };
  }
  return out;
}

/**
 * The hotbar preview geometry (mirrors the showcase's ShowcaseHotbarPreview.Geometry, built on
 * UixHotbarLayout.VanillaFallback + PanelRect): unscaled px, panel at (0, 0), offhand + 10 hotbar slots inside it.
 * withBackpack adds the 4 backpack slots right-aligned like vanilla (the in-game preview omits them).
 */
export function hotbarGeometry({ withBackpack = false } = {}) {
  const H = HOTBAR_LAYOUT;
  const { slotSize: size, pitch } = SLOT_GRID;
  const pad = H.panelPadding;
  const slot = (x) => ({ x, y: 0, w: size, h: size });
  const offhand = slot(H.vanillaOffhandX);
  const hotbar = Array.from({ length: H.hotbarSlotCount }, (_, i) => slot(H.vanillaHotbarX + i * pitch));
  const backpackLeft = H.vanillaBarWidth - H.backpackSlotCount * pitch - H.vanillaBackpackRightInset;
  const backpack = withBackpack ? Array.from({ length: H.backpackSlotCount }, (_, i) => slot(backpackLeft + i * pitch)) : [];
  const all = [offhand, ...hotbar, ...backpack];
  const left = Math.min(...all.map((r) => r.x));
  const right = Math.max(...all.map((r) => r.x + r.w));
  const move = (r) => ({ ...r, x: r.x - left + pad, y: r.y + pad });
  return {
    panel: { x: 0, y: 0, w: right - left + 2 * pad, h: size + 2 * pad },
    offhand: move(offhand),
    hotbar: hotbar.map(move),
    backpack: backpack.map(move),
    offhandGap: H.vanillaHotbarX - H.vanillaOffhandX - size, // UixHotbarLayout.OffhandGap: 52
  };
}

/** UixChoiceGrid.ColumnsFor: cells per row (at least 1); negative / NaN / infinite gap = 0. */
export function choiceColumns(width, cell, gap) {
  if (!(cell > 0) || !(width > 0)) return 1;
  const g = Number.isFinite(gap) && gap > 0 ? gap : 0;
  return Math.max(1, Math.floor((width + g) / (cell + g)));
}
