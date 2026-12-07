using System;
using System.Collections.Generic;

namespace BetterUIX.Api;

/// <summary>
/// Event bus names and tree keys of the modder API (<c>api.Event.PushEvent(name, tree)</c>). A mod that does not reference
/// BetterUIX copies the strings; when BetterUIX is not installed nobody listens and the push is harmless. After a request is
/// handled, BetterUIX writes <see cref="KeyHandled"/> = true and <see cref="KeyApiVersion"/> back into the same tree.
/// </summary>
public static class BetterUixEvents
{
    // ---------- Events mods push ----------

    /// <summary>
    /// Show a toast. Keys: <see cref="KeyModId"/> (required), <see cref="KeyTone"/> (info / success / warning / danger),
    /// <see cref="KeyTitle"/>, <see cref="KeyBody"/>, <see cref="KeyTitleLangKey"/>, <see cref="KeyBodyLangKey"/>, <see cref="KeyArgs"/>
    /// (string array), <see cref="KeyLife"/> (seconds, number), <see cref="KeyGroup"/>, <see cref="KeyIcon"/> (icon name, e.g.
    /// <c>bell</c>), <see cref="KeyClickEvent"/> (pushed with {<see cref="KeyId"/>, <see cref="KeyModId"/>} when the toast is clicked).
    /// Written back: <see cref="KeyHandled"/>, <see cref="KeyApiVersion"/>, <see cref="KeyId"/> (0 when not shown), <see cref="KeyError"/>.
    /// </summary>
    public const string Toast = "betteruix:toast";

    /// <summary>
    /// Dismiss own toasts. Keys: <see cref="KeyModId"/> plus one of <see cref="KeyId"/>, <see cref="KeyGroup"/> or <see cref="KeyAll"/>
    /// (bool). Written back: <see cref="KeyHandled"/>, <see cref="KeyApiVersion"/>, <see cref="KeyDismissed"/> (bool), <see cref="KeyError"/>.
    /// </summary>
    public const string ToastDismiss = "betteruix:toast-dismiss";

    /// <summary>
    /// Open a modal. Keys: <see cref="KeyModId"/>, <see cref="KeyTitle"/>, <see cref="KeyBody"/>, <see cref="KeyTitleLangKey"/>,
    /// <see cref="KeyBodyLangKey"/>, <see cref="KeyArgs"/>, <see cref="KeyIcon"/>, <see cref="KeyActions"/> (a <c>TreeArrayAttribute</c>
    /// of trees with <see cref="KeyText"/>, <see cref="KeyVariant"/>, <see cref="KeyIcon"/>, <see cref="KeyEvent"/>, <see cref="KeyCloses"/>),
    /// <see cref="KeyCloseEvent"/>. An action's event is pushed with {<see cref="KeyModId"/>, <see cref="KeyId"/> (modal id),
    /// <see cref="KeyAction"/> (index), <see cref="KeyText"/>}; the close event with {<see cref="KeyModId"/>, <see cref="KeyId"/>,
    /// <see cref="KeyReason"/>}. Written back: <see cref="KeyHandled"/>, <see cref="KeyApiVersion"/>, <see cref="KeyId"/>, <see cref="KeyError"/>.
    /// </summary>
    public const string Modal = "betteruix:modal";

    /// <summary>
    /// Theme query (push an empty tree). Written back: <see cref="KeyHandled"/>, <see cref="KeyApiVersion"/>, <see cref="KeyName"/>,
    /// <see cref="KeyColors"/> (a tree of <c>#rrggbbaa</c> strings: see <see cref="ColorKeys"/>).
    /// </summary>
    public const string Theme = "betteruix:theme";

    // ---------- Events BetterUIX pushes ----------

    /// <summary>Pushed by BetterUIX after the theme switched. Keys: <see cref="KeyName"/>, <see cref="KeyApiVersion"/>, <see cref="KeyColors"/>.</summary>
    public const string ThemeChanged = "betteruix:theme-changed";

    // ---------- Tree keys ----------

    public const string KeyModId = "modid";
    public const string KeyTone = "tone";
    public const string KeyTitle = "title";
    public const string KeyBody = "body";
    public const string KeyTitleLangKey = "titleLangKey";
    public const string KeyBodyLangKey = "bodyLangKey";
    public const string KeyArgs = "args";
    public const string KeyLife = "life";
    public const string KeyGroup = "group";
    public const string KeyIcon = "icon";
    public const string KeyClickEvent = "clickEvent";
    public const string KeyId = "id";
    public const string KeyAll = "all";
    public const string KeyActions = "actions";
    public const string KeyText = "text";
    public const string KeyVariant = "variant";
    public const string KeyEvent = "event";
    public const string KeyCloses = "closes";
    public const string KeyCloseEvent = "closeEvent";
    public const string KeyAction = "action";
    public const string KeyReason = "reason";
    public const string KeyName = "name";
    public const string KeyColors = "colors";

    // ---------- Written back ----------

    public const string KeyHandled = "handled";
    public const string KeyApiVersion = "apiVersion";
    public const string KeyError = "error";
    public const string KeyDismissed = "dismissed";

    // ---------- Error codes (KeyError) ----------

    public const string ErrorNotReady = "not-ready";
    public const string ErrorInvalidModId = "invalid-modid";
    public const string ErrorInvalidRequest = "invalid-request";
    public const string ErrorDisabled = "disabled";
    public const string ErrorRateLimited = "rate-limited";

    /// <summary>The colour tokens a theme query returns (keys of the <see cref="KeyColors"/> tree).</summary>
    public static IReadOnlyList<string> ColorKeys { get; } = Array.AsReadOnly(new[]
    {
        "background", "surface", "surfaceRaised", "primary", "onPrimary", "text", "textMuted", "border", "success", "warning", "danger",
    });
}
