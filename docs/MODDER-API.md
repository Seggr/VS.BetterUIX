# BetterUIX modder API (v1)

BetterUIX lets other client mods show **themed toasts** and **modals**, read the **active theme** and register their own
**style classes**. There are two ways in, over one implementation:

| Path | You need | Best for |
|---|---|---|
| A. Typed facade `BetterUIX.Api.BetterUixApi` | a reference to `BetterUIX.dll` | mods that depend on BetterUIX, or isolate the calls (soft dependency) |
| B. Event bus (`api.Event.PushEvent`) | nothing (plain `TreeAttribute`s) | zero-reference soft dependencies; harmless when BetterUIX is absent |

Everything here is client side. Toasts and modals need a running in-game session: on the main menu or on the server the
facade returns `0` / `null` / `false` and the bus leaves `handled` unset.

## Versioning

`BetterUixApi.ApiVersion` (bus replies: `apiVersion`) is `1`. It is bumped **only for breaking changes**; new members,
events and tree keys are added without a bump. Check `ApiVersion >= 1` (or the reply's `apiVersion`) rather than equality.
Namespace `BetterUIX.Api` and the event names are stable.

## Path A: typed facade

Reference the game's copy of the mod (do not ship it): add `BetterUIX.dll` from the installed mod with
`<Private>false</Private>`, and list `"betteruix": "1.0.0"` under `dependencies` in your `modinfo.json` when BetterUIX is
required.

```csharp
using BetterUIX.Api;
using BetterUIX.Controls.Controls;   // UixFeedbackTone, UixModalOptions, UixModalAction, UixButtonVariant
using BetterUIX.Controls.Core;       // UixIcon

int id = BetterUixApi.ShowToast("mymod", new UixToastRequest
{
    Tone = UixFeedbackTone.Success,
    TitleLangKey = "mymod:toast-saved-title",      // resolved with Lang.Get at show time
    BodyLangKey = "mymod:toast-saved-body",
    Args = new object[] { worldName },
    Title = "Saved",                               // used when the lang key has no translation
    Group = "save",                                // a second "save" toast replaces this one in place
    Icon = UixIcon.CheckCircle,                    // null = the tone icon
    OnClick = () => OpenMyDialog(),                // main thread; the toast leaves after the click
});
BetterUixApi.DismissToast("mymod", id);            // only your own ids
BetterUixApi.DismissGroup("mymod", "save");
BetterUixApi.DismissAllFrom("mymod");

UixModalHandle? modal = BetterUixApi.OpenModal("mymod", new UixModalOptions
{
    Title = "Reset waypoints?",
    Body = "This removes every waypoint of this world.",
    Actions = new[]
    {
        new UixModalAction("Cancel", UixButtonVariant.Ghost),
        new UixModalAction("Reset", UixButtonVariant.Danger, OnClick: () => { ResetAll(); return true; }),
    },
    OnClosed = reason => capi.Logger.Debug("closed: {0}", reason),
});
modal?.Close();                                    // IsOpen / IsPending also available

UixTheme theme = BetterUixApi.CurrentTheme;        // colours: theme.Colors.Primary.ToHex(), ...
BetterUixApi.ThemeChanged += t => RebuildMyHud(); // subscribe in StartClientSide; cleared at session end
```

Facade surface: `ApiVersion`, `ModId` (`"betteruix"`), `IsReady`, `ModToastsAllowed`, `ShowToast`, `DismissToast`,
`DismissGroup`, `DismissAllFrom`, `OpenModal`, `CurrentTheme`, `CurrentThemeName`, `ThemeChanged`, `StyleClassName`,
`RegisterStyle` (function and `UixStyleDocument` overloads), `UnregisterStyles`, `RegisteredStyles`.

### Soft dependency with a hard reference

The runtime resolves `BetterUIX.dll` when a method that uses its types is JIT-compiled. Keep every BetterUIX call in a
separate class and only touch that class when BetterUIX is enabled:

```csharp
public override void StartClientSide(ICoreClientAPI api)
{
    if (api.ModLoader.IsModEnabled("betteruix")) UixBridge.Notify("mymod", "Hello");   // never JIT-ed without BetterUIX
    else api.TriggerIngameError(this, "mymod-hello", "Hello");
}

internal static class UixBridge   // the only class that mentions BetterUIX types
{
    public static void Notify(string modId, string text)
        => BetterUIX.Api.BetterUixApi.ShowToast(modId, new BetterUIX.Api.UixToastRequest { Title = text });
}
```

## Path B: event bus (no reference)

Push a `TreeAttribute`; BetterUIX handles it synchronously and writes its reply into the same tree. When BetterUIX is not
installed nobody listens, `handled` stays false and you fall back.

```csharp
var tree = new TreeAttribute();
tree.SetString("modid", "mymod");
tree.SetString("tone", "warning");                 // info | success | warning | danger
tree.SetString("title", "Low durability");
tree.SetString("body", "Your pickaxe is about to break.");
tree.SetString("group", "durability");
tree.SetString("clickEvent", "mymod:toast-clicked"); // optional: pushed back with {id, modid} on click
api.Event.PushEvent("betteruix:toast", tree);

if (!tree.GetBool("handled"))
{
    api.TriggerIngameError(this, "mymod-durability", "Your pickaxe is about to break.");
}
int id = tree.GetInt("id");                        // 0 when not shown; see "error"

api.Event.RegisterEventBusListener((string name, ref EnumHandling h, IAttribute data) =>
{
    int clickedId = ((ITreeAttribute)data).GetInt("id");
}, 0.5, "mymod:toast-clicked");
```

Push in or after your `StartClientSide`: BetterUIX registers its listeners early (`ExecuteOrder` 0.01), so mods with the
default order find them.

### Events and tree keys

| Event | Request keys | Reply keys written into the tree |
|---|---|---|
| `betteruix:toast` | `modid` (required), `tone`, `title`, `body`, `titleLangKey`, `bodyLangKey`, `args` (string array), `life` (seconds, any number type), `group`, `icon` (icon name, e.g. `bell`, `check-circle`), `clickEvent` | `handled`, `apiVersion`, `id`, `error` |
| `betteruix:toast-dismiss` | `modid` + one of `id`, `group`, `all` (bool) | `handled`, `apiVersion`, `dismissed` (bool), `error` |
| `betteruix:modal` | `modid`, `title`, `body`, `titleLangKey`, `bodyLangKey`, `args`, `icon`, `actions` (`TreeArrayAttribute` of trees: `text`, `variant` = primary/secondary/outline/ghost/danger, `icon`, `event`, `closes` bool default true), `closeEvent` | `handled`, `apiVersion`, `id` (modal id), `error` |
| `betteruix:theme` | (empty tree) | `handled`, `apiVersion`, `name`, `colors` (tree of `#rrggbbaa`: background, surface, surfaceRaised, primary, onPrimary, text, textMuted, border, success, warning, danger) |
| `betteruix:title-bar-reserve` | `width`, `height` (both optional, unscaled GUI units: your dialog's title bar) | `handled`, `apiVersion`, `reserve` (float, unscaled), `error` |

Events BetterUIX pushes:

| Event | Payload |
|---|---|
| your toast `clickEvent` | `id`, `modid` |
| your modal action `event` | `modid`, `id` (modal), `action` (index), `text` |
| your modal `closeEvent` | `modid`, `id` (modal), `reason` (escape, closebutton, backdrop, action, programmatic) |
| `betteruix:theme-changed` | `name`, `apiVersion`, `colors` |

`error` codes: `not-ready`, `invalid-modid`, `invalid-request`, `disabled`, `rate-limited`. A modal without actions gets
an "OK" button. Event names you hand to BetterUIX (`clickEvent`, `event`, `closeEvent`) must not start with
`betteruix:`, contain no whitespace and be at most 128 characters; invalid ones are ignored.

### Title bar reserve

BetterUIX replaces the menu icon of every vanilla dialog title bar (`AddDialogTitleBar`) with an inline "Movable" label and
switch left of the close icon (`ReplaceTitleBarMovableMenu`), so it takes more of the bar than vanilla's two icons (52
units). A mod that draws its own text into that bar (e.g. a right-aligned status line) asks how much to keep free:

```csharp
var tree = new TreeAttribute();
tree.SetFloat("width", dialogWidth);              // optional: decides whether the label fits next to the title
api.Event.PushEvent("betteruix:title-bar-reserve", tree);
float reserve = tree.GetBool("handled") ? (float)tree.GetDecimal("reserve") : 0f;
float right = dialogWidth - Math.Max(52f, reserve) - myGap;   // your text ends here
```

- `reserve` runs from the bar's right edge to the left edge of the label (of the switch when the label is hidden because
  the bar is too narrow for `width`), close icon included, no gap: keep your own. Without `width` the label is assumed to show.
- `0` when the switch is off or its patch is not active (vanilla's icons stay). Never reserve less than vanilla's icons.
- The label is the localized "Movable" in the theme's small body font: ask again whenever you compose (it changes with
  language and theme; the value is in unscaled units, so the GUI scale barely moves it).
- Main thread only (`error` = `not-ready` and no `reserve` elsewhere).

## Rules and limits

- **Mod id**: your modinfo id (trimmed, lower-cased; a-z then a-z/0-9, max 64). Invalid ids are rejected.
- **Ownership**: a mod can only dismiss its own toasts; groups are per mod.
- **Text**: titles are cut at 120 characters, toast bodies at 500, modal bodies at 4000, action texts at 48 (with an
  ellipsis); at most 4 modal actions and 16 lang args. A toast needs a title or body (raw or lang key).
- **Lang keys**: resolved with `Lang.Get(key, args)` when shown. If the key has no translation the raw text is used
  (the key itself when there is none).
- **Life**: default 5 s, clamped to 1.5 .. 60 s; `0` keeps the toast until the player or your mod dismisses it (useful
  with a `group` for progress-style updates).
- **Groups**: showing a toast with the same mod + group while the previous one is still on screen replaces it in place
  (same id, timer restarts); otherwise a new toast appears. The stack shows at most 4 toasts.
- **Rate limits** (rolling window, per mod): **8 toasts per 10 s** (group replacements count) and **3 modals per 10 s**.
  Extra calls are dropped (`0` / `null` / `rate-limited`) and logged once per window.
- **Player switch**: `AllowModToasts` in `ModConfig/betteruix-vanilla.json` (default `true`). When `false`, API toasts are
  suppressed (`disabled`); BetterUIX's own toasts and the modal API are unaffected.
- **Threads**: every facade call and bus event is safe from any thread (`betteruix:title-bar-reserve` answers only on the main
  thread). Work runs on the main thread (queued with
  `EnqueueMainThreadTask` when needed); toast ids are reserved up front, so the returned id is valid immediately. Your
  callbacks (`OnClick`, modal actions, `OnClosed`, `ThemeChanged`) run on the main thread; their exceptions are logged,
  never thrown into the game.
- **Errors**: the facade never throws for bad input; it returns `0` / `false` / `null` and logs a warning once.

## Style classes

Register looks that follow the active theme and can be restyled by players with `ModConfig/betteruix-styles/*.json`
(the playground's style exporter, `UixVisualJson`):

```csharp
BetterUixApi.RegisterStyle("mymod", "mymod:panel", theme => UixCardStyles.Card(theme, raised: true));
BetterUixApi.RegisterStyle("mymod", UixVisualJson.Parse(json));   // document named "mymod:badge"
```

- **Naming rule**: `{modid}:{name}`, the name of a-z, 0-9, `.`, `-`, `_` (case-insensitive), 128 characters in all.
  Built-in classes never contain a colon, so a mod cannot replace a built-in or another mod's class.
  `BetterUixApi.StyleClassName("mymod", "panel")` builds the name; it returns an empty string (never throws) when the
  mod id or the name breaks the rules.
- Registering the same name again replaces your class. API classes survive `UixStyleRegistry.ResetToBuiltIns` (which
  otherwise drops custom classes); `UnregisterStyles("mymod")` removes yours.
- A build function that throws is logged once and draws the card style instead.
- Registration needs no session (works from `Start` / `StartClientSide`).

## Fallback without BetterUIX

Vanilla's in-game error HUD is themed by BetterUIX when present and works without it, so it is the natural fallback:

- client: `capi.TriggerIngameError(this, "mymod-code", Lang.Get("mymod:message"))`
- server: `serverPlayer.SendIngameError("mymod-code", Lang.Get("mymod:message"))`

## Not in v1

Settings-page registration, server-to-client toasts, and public access to the title bar and font helpers.
