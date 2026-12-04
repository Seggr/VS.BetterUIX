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
- **Load JSON…**, or drop a `.json` file anywhere on the page, loads a theme with the same rules as
  `UixThemeJson.Deserialize`: missing keys keep their defaults, comments and trailing commas are allowed,
  and invalid values reject the whole file.

## Put a theme in the game

1. Press **Export** in the theme editor. It downloads `betteruix-theme.json` in the exact
   `UixThemeJson.Serialize` format: kebab-case keys, C# property order, lowercase hex, CRLF line endings.
2. Copy the file to `%APPDATA%\VintagestoryData\ModConfig\betteruix-theme.json`, replacing the old one.
3. Restart the game. The mod reads the file when it starts, and the client log says
   `[BetterUIX] Loaded theme '<name>'`. If the file is invalid, the log names the error and the
   game falls back to the built-in theme.

## How it relates to the C# code

- **The C# code is what ships.** `UixButton`, `UixCard` and the focus ring in `css/controls.css` mirror
  `UixButtonStyles`, `UixCardStyles`, `UixVisual` and `uixshape.fsh`. `js/theme.js` derives the
  variant colours with the same float32 `Lighten`/`Darken`/`WithAlpha` maths. If the playground and the
  game disagree, the game is right: fix the playground.
- **The playground is the design spec for controls not built yet**: inputs, selects, tabs, toasts,
  tables and so on. Settle their look here first, then port them to C#.
- `theme.default.json` is byte-for-byte what `UixThemeJson.Serialize(UixDefaultTheme.Dark)` writes.
  When a default token changes in C#, regenerate this file.

## Files

| Path | Purpose |
|---|---|
| `index.html` | Shell: toolbar, GUI-scaled stage with the showcase dialog, theme drawer |
| `theme.default.json` | Default theme, identical to the C# serialiser output |
| `serve.ps1` | Static no-cache server (HttpListener) on port 5174 |
| `css/fonts.css` | `@font-face` for the shipped Alegreya Sans cuts |
| `css/base.css` | Page chrome, backdrop, stage, drawer |
| `css/controls.css` | Every `uix-*` control |
| `js/theme.js` | Parse, normalise and serialise like `UixThemeJson`; token → CSS variables |
| `js/color.js`, `js/easing.js` | Ports of `UixColor` and `UixEasing` |
| `js/editor.js` | Theme drawer |
| `js/widgets/*` | Behaviour of the interactive controls (sliders, selects, menus, modals…) |
| `js/views/*` | One module per showcase view |
