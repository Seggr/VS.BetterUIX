# BetterUIX design playground

An HTML/CSS mirror of the BetterUIX controls, for iterating on the look and feel in a browser without
starting Vintage Story. Plain HTML, CSS and ES modules: no npm, no build step.

## Run it

```powershell
pwsh -File playground/serve.ps1          # add -Open to launch the browser, -Port to change 5174
```

Then open <http://localhost:5174/> (it redirects to `/playground/`). The server serves the **repo root**,
so the shipped fonts load from `BetterUIX/assets/betteruix/fonts`. It sends no-cache headers, so a
plain reload picks up every edit. Stop it with Ctrl+C. In Claude Code the `.claude/launch.json`
configuration `playground` runs the same script.

Opening `index.html` from disk (`file://`) does not work: modules and the theme JSON need HTTP.

## Use it

- The sidebar mirrors the in-game showcase. The selected view is kept in the URL hash (`#/forms`).
- **Theme editor** (toolbar, top right) edits every token live: colours, spacing, radii, elevation
  levels, typography and motion. It also has the GUI scale (1, 1.25, 1.5, 2, applied as CSS `zoom`
  through `--uix-gui-scale`), a simulated, blurred game backdrop and an in-game 900×640 dialog size.
  Edits persist in `localStorage` until you press **Reset**.
- **Preset** (toolbar) picks the base theme: Default (dark) or one of the dark-fantasy presets in
  `themes/` (Ember & Ash, Rustbound, Grave Moss, Ash & Blood). The choice persists in `localStorage`; theme editor
  edits apply on top of it and **Reset** returns to it.
- **Load JSON…**, or drop a `.json` file anywhere on the page, loads a theme with the same rules as
  `UixThemeJson.Deserialize`: missing keys keep their defaults, comments and trailing commas are allowed,
  and invalid values reject the whole file.

## Put a theme in the game

1. Press **Export** in the theme editor. It downloads `betteruix-theme.json` in the exact
   `UixThemeJson.Serialize` format: kebab-case keys, C# property order, lowercase hex, CRLF line endings.
2. Copy the file to `%APPDATA%\VintagestoryData\ModConfig\betteruix-theme.json`, replacing the old one.
3. Restart the game. The mod reads the file when it starts, and the client log says
   `[BetterUIX] Loaded theme preset '<id>' ...`. If the file is invalid, the log names the error and the
   game falls back to the built-in preset.

The game's config also takes a `"preset"` key (`"default"`, `"ember-ash"` or `"ash-blood"`; Ash & Blood when absent; in game: Settings > Interface > Theme or `.uixtheme <id>`).
Every token in the file overrides that preset, so an exported full theme looks exactly like the export,
while a file with just `{ "preset": "default" }` switches the whole look. `themes/ember-ash.json` and `themes/ash-blood.json` are
embedded into `BetterUIX.Controls.dll` unchanged (see `UixThemePresets`): edit the preset here and rebuild.

## Put a styled element in the game (style export)

1. Press **Style export** in the toolbar, then **Pick element** and click a control in the showcase
   (**Parent** climbs to the enclosing element). Elements carrying `data-uix-style` (e.g. the trader's price tag
   `slot.tag`, auction rows `auction.cell`, the bag-colour tint overlay `.uix-slot__tint` = `slot.tinted` on the Inventory page,
   whose fill / border alpha are the tint strengths and whose colour is replaced per slot) default to that registered class name, so the export restyles it in game. The exporter captures the element's computed look in
   normal / hover / active / disabled without you hovering it: for one synchronous pass it rewrites every
   `:hover` / `:active` / `:focus*` selector into a force class, applies the state (plus the `.is-hover` /
   `.is-active` / `.is-disabled` / `disabled` markers), freezes transitions, reads `getComputedStyle`, and
   restores everything.
2. The panel previews each exported state, lists everything that is **unsupported** (dropped) or
   **approximated** (changed), and shows the style JSON (`UixVisualJson`): colours become theme-token
   expressions where they match exactly (`primary`, `alpha(border, 0.6)`, `lighten(primary, 0.08)`), the
   shadow becomes the nearest elevation level, the radius a radius token when it matches. Look only, never layout.
3. **Download** (or **Copy**) and put the file in `%APPDATA%\VintagestoryData\ModConfig\betteruix-styles\`.
   On start the mod registers every `*.json` there as a style class under its `"name"` (a built-in name
   restyles that class); a bad file is logged and skipped. Re-capture after changing the theme.

## How it relates to the C# code

- **The C# code is what ships.** `UixButton`, `UixCard` and the focus ring in `css/controls.css` mirror
  `UixButtonStyles`, `UixCardStyles`, `UixVisual` and `uixshape.fsh`. `js/theme.js` derives the
  variant colours with the same float32 `Lighten`/`Darken`/`WithAlpha` maths. If the playground and the
  game disagree, the game is right: fix the playground.
- Filled buttons (primary, danger) shift away from their text colour on hover (`hoverDarkens` /
  `UixButtonStyles.HoverDarkens`): darker under light text, lighter under dark text, so hover never
  lowers the text contrast.
- **The playground is the design spec for controls not built yet**: inputs, selects, tabs, toasts,
  tables and so on. Settle their look here first, then port them to C#.
- `theme.default.json` is byte-for-byte what `UixThemeJson.Serialize(UixDefaultTheme.Dark)` writes.
  When a default token changes in C#, regenerate this file.
- `ornate-palettes.json` is byte-for-byte `UixOrnatePaletteJson.Serialize()` (the five fixed palettes of
  `UixOrnatePalette.All`). The **Ornate buttons** view (`js/views/ornate.js`, `js/ornate.js`,
  `.uix-btn--ornate` in `css/controls.css`) mirrors `UixOrnateButton`. `fantasy-buttons.html` is the
  original stand-alone mock-up (with icons, noise, sheen and flourishes the shipped style leaves out).
- The **Inventory** view (`js/views/inventory.js`; `.uix-slot`, `.uix-slotgrid`, `.uix-hotbar` and
  `.uix-choicegrid` in `css/controls.css`) mirrors `UixItemSlotGrid` / `UixSlotStyles`, the themed hotbar
  (`UixHotbarStyles` / `UixHotbarLayout`) and `UixChoiceGrid`. **Every value that must match C#** (slot size 48
  + padding 3 = pitch 51, item size, the slot style mixing constants and state → token mapping, every
  `UixHotbarLayout` constant, the choice-grid and waypoint cell sizes, the `betteruix-vanilla.json` switches)
  lives only in `js/inventory.js`, as flat `export const NAME = { ... };` literals; `theme.js` turns the slot
  styles into `--uix-slot-*` variables.
- The **Interfaces** view (`js/views/interfaces.js`; `.uix-iface-*` in `css/controls.css`) previews the BetterUIX
  replacement windows like the showcase's Interfaces view: the compact window frame and themed title bar (ellipsized
  title with tooltip, Movable switch), the resizable container / creature windows (drag the right edge, bottom edge or
  grip; snaps to whole slots), quern / barrel / firepit, tool mode / recipe selector, the core windows (survival
  inventory, character window with compact tabs, its stats drawer open / closed and the merged environment strip,
  death screen card on its backdrop),
  the in-game settings window (search, page list, restart banner, rows laid out by the `UixSettingsWindowLayout` port, key
  fields that capture like `UixHotkeyInput`; `.uix-iface-settings-*`, `.uix-iface-hotkey*`), the batch-5 text dialogs (sign /
  label / block name text with the ink row, sign post, books, journal list + reading window, confirm; `UixTextDialogLayout`
  ports, `.uix-iface-ink`, `.uix-iface-book`), the batch-6a survival handbook (overview + detail page in one frame, nav
  column with the tab group gap `.uix-tab--group`, the themed flat list `.uix-flatlist__row`; `UixHandbookLayout` /
  `UixFlatListLayout` ports), the batch-6b character creation and barber (skin tab with swatch grids and arrow pickers,
  class tab with the theme-mapped VTML traits, compact barber with cost badges; `UixCharacterCreationLayout` ports,
  `.uix-iface-cc-*`), the batch-6c NPC dialogue (portrait column, transcript well, numbered `UixAnswerButton`s with key
  caps; `UixNpcDialogueLayout` ports, `.uix-iface-answer*`, `.uix-iface-npc-*`) and minor system dialogs (first launch info,
  host not responding, confirm remapping, story generation failed, log viewer; `UixSystemDialogLayout` ports,
  `.uix-iface-sys-*`, `.uix-iface-signal*`), the batch-6d trader windows (tabs inside, one fixed size, price tags on
  trade slots `.uix-slot-tag`, auction rows `.uix-auction-cell`, number editors `.uix-numedit` / `.uix-stepper`, purchase and
  create auction; `UixTraderLayout` / `UixSlotTagLayout` ports), the batch-6e chat (group tabs `.uix-chat-tab` with the unread
  dot `.uix-chat-unread`, input `.uix-chat-input` with the target group chip `.uix-chat-chip`, unfocused fade; `UixChatLayout`
  ports `chatLayout` / `chatChipLane` / `chatInputText` / `chatChip` / `chatTabX` / `chatUnreadDot`), the batch-7a creative
  inventory (tabs inside as a nav column that shrinks and scrolls with many mod tabs `.uix-iface-creative-nav`, search + result
  count, resizable grid; `UixCreativeInventoryLayout` ports `creativeInventoryLayout` / `creativeNav` / `creativeTabOrder` /
  `creativeNavWidthFor`), the batch-7b creative tool dialogs (command / conditional / ticker block editors, loot and stack
  randomizers, dungeon tile constraint, macro editor, WorldEdit scroll tool mode and file confirmation; status well
  `.uix-iface-tool-status` = `status.ok` / `status.error`, info icon `.uix-iface-tool-info` = `hint.info`, hotkey well
  `.uix-iface-tool-hotkey` = `hotkey.well`; `UixCreativeToolDialogLayout` ports in the `CREATIVE_TOOLS` block), the batch-7c castable
  vanilla controls (toggle / icon buttons `.uix-iface-vtoggle` = `toggle` / `toggle.on`, dropdowns `.uix-iface-vdrop*` = `dropdown` /
  `dropdown.menu` / `dropdown.option` / `dropdown.option.selected`, sliders `.uix-iface-vslider*` = `slider.track` / `slider.fill` / `slider.value`; ports
  `sliderControlGeometry` / `toggleIconRect` / `dropDownArrowRect` / `listRowRect` in `VANILLA_CONTROLS`), the generic JSON dialogs
  in vanilla's layout and footprint (teleporter manager, WorldEdit controls / move tool options / settings / tool bar; `jsonDialogLayout`,
  `jsonLabelWidth`, `jsonDialogAllowed`, `splitDynamicSelect` in `JSON_DIALOG`) and the two-column spawner config (`spawnerLayout` /
  `spawnerCells` in `SPAWNER`), the waypoint dialogs, the world
  map frame with the layer sidebar (`.uix-iface-sidebar__header` / `__row` = `map.sidebar.row`, marked on the header and the layers that are off) and ore filter, the hotbar, and the restyled vanilla elements of the global restyle
  (tier B: dialog backgrounds, insets, full and compact scrollbars, switches, hex-tinted slots; `.uix-iface-legacy-*`),
  and the batch-2 HUD restyle (stat bars incl. the nutrition strip under the satiety bar (`nutrition.*` classes), game overlay panels, key chips and interaction help pills, the item tooltip,
  the in-game error toast and discovery banner; `.uix-iface-hud-*`).
  **Every value that must match C#** (the `UixDialogShellLayout`, `UixTitleBarMovableLayout`, `UixSlotGridDialogLayout`,
  `UixMachineDialogLayout`, `UixSelectorDialogLayout`, `UixWaypointDialogLayout`, `UixWorldMapSizing`,
  `UixMapSidebarLayout`, `UixLegacyScrollbarLayout`, `UixLegacyStyles`, `UixInventoryDialogLayout`,
  `UixCharacterDialogLayout`, `UixCharacterStatsDrawerLayout`, `UixDeathScreenLayout`, `UixHudPanelStyles`, `UixStatbarLayout`, `UixStatbarStyles`,
  `UixItemTooltipLayout`, `UixKeyHintLayout`, `UixIngameErrorLayout` and `UixIngameDiscoveryLayout` constants, the compact
  switch size) lives only
  in `js/interfaces.js`, as flat `export const NAME = { ... };` literals, next to JS ports of the layout methods.
- The **Mockups** view (playground only, listed after Interfaces; `js/views/mockups.js`, one module per batch in
  `js/views/mockups/`, shared helpers in `js/views/mockups/kit.js`, styles in `css/mockups.css`) shows how each vanilla
  window that is not converted yet will look after its conversion: 1:1 game px, live theme, HUD elements over a dim
  game-scene placeholder. Mockup constants stay local to those modules (nothing there is synced with C#). The **Mod manager**
  batch (`mockups/modmanager.js`) holds three alternative layouts of the main-menu Installed mods window (A refined list,
  B master-detail, C profiles sidebar + mod list) built only from existing controls and `mods.*` classes. `#/mockups/<batch or card id>`
  (e.g. `#/mockups/modmanager`, `#/mockups/mm-b`) scrolls to that batch or card.

## Files

| Path | Purpose |
|---|---|
| `index.html` | Shell: toolbar, GUI-scaled stage with the showcase dialog, theme drawer |
| `theme.default.json` | Default theme, identical to the C# serialiser output |
| `themes/*.json` | Theme presets (same schema and byte format as `theme.default.json`) |
| `serve.ps1` | Static no-cache server (HttpListener) on port 5174 |
| `css/fonts.css` | `@font-face` for the shipped Alegreya Sans cuts |
| `css/base.css` | Page chrome, backdrop, stage, drawer |
| `css/controls.css` | Every `uix-*` control |
| `css/mockups.css` | Mockups view: cards, HUD frame, gap-element mockups (`mk-*`) |
| `js/theme.js` | Parse, normalise and serialise like `UixThemeJson`; token → CSS variables |
| `js/color.js`, `js/easing.js` | Ports of `UixColor` and `UixEasing` |
| `js/pixel.js` | Port of `UixPixel` (pixel snapping: round half up, edge snap, line width, centring, stack pitch); `PIXEL` constants synced with C# |
| `js/editor.js` | Theme drawer |
| `js/style-export.js` | Style exporter panel: per-state capture, CSS -> `UixVisualJson` mapping, report; constants synced with C# |
| `js/presets.js` | Preset list and loader for the toolbar preset picker |
| `js/inventory.js` | Inventory constants synced with C# (slot grid, slot styles, hotbar, choice grid) and their maths |
| `js/interfaces.js` | Replacement-window constants synced with C# (dialog shell, title bar switch, slot grid window, machine / selector / waypoint dialogs, core windows, settings window + key field, text dialogs, handbook + flat list, character creation + VTML colours, NPC dialogue, system dialogs, trader windows, chat, creative inventory, world map, legacy restyle, batch-2 HUD) and the layout / restyle ports |
| `js/widgets/*` | Behaviour of the interactive controls (sliders, selects, menus, modals…) |
| `js/views/*` | One module per showcase view |
| `js/views/mockups/*` | Mockups view: `kit.js` helpers + one window-spec module per conversion batch |
