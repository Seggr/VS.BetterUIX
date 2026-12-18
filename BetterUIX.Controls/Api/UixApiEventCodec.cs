using System;
using System.Collections.Generic;
using System.Globalization;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Datastructures;

namespace BetterUIX.Api;

/// <summary>A parsed <see cref="BetterUixEvents.Toast"/> request (mod id as sent, not yet validated).</summary>
public sealed record UixApiToastMessage(string? ModId, UixToastRequest Request, string? ClickEvent);

/// <summary>A parsed <see cref="BetterUixEvents.ToastDismiss"/> request: one toast id, a group, or all of the mod's toasts.</summary>
public sealed record UixApiDismissMessage(string? ModId, int Id, string? Group, bool All);

/// <summary>One footer action of a <see cref="BetterUixEvents.Modal"/> request.</summary>
public sealed record UixApiModalActionMessage(string Text, UixButtonVariant Variant, UixIcon? Icon, string? Event, bool Closes);

/// <summary>A parsed <see cref="BetterUixEvents.Modal"/> request (texts already cut to the API limits, lang keys not yet resolved).</summary>
public sealed record UixApiModalMessage(
    string? ModId,
    string Title,
    string Body,
    string? TitleLangKey,
    string? BodyLangKey,
    object[]? Args,
    UixIcon? Icon,
    IReadOnlyList<UixApiModalActionMessage> Actions,
    string? CloseEvent);

/// <summary>
/// A parsed <see cref="BetterUixEvents.TitleBarReserve"/> request: the bar's width and height in unscaled GUI units, each 0 when absent,
/// not a number or not positive (the handler then assumes the label shows / vanilla's bar height).
/// </summary>
public readonly record struct UixApiTitleBarReserveMessage(float Width, float Height);

/// <summary>
/// Pure conversion between event bus trees (<see cref="ITreeAttribute"/>) and API requests / replies (see <see cref="BetterUixEvents"/>
/// for the keys). Lenient: wrong value types fall back to defaults, numbers may be int / long / float / double, strings are cut to the
/// API limits, invalid event names are dropped. Never throws for bad input (null tree included).
/// </summary>
public static class UixApiEventCodec
{
    /// <summary>Reads a toast request.</summary>
    public static UixApiToastMessage ReadToast(ITreeAttribute? tree)
    {
        if (tree is null)
        {
            return new UixApiToastMessage(null, new UixToastRequest(), null);
        }
        UixFeedbackTone tone = UixApiValidation.TryParseTone(Str(tree, BetterUixEvents.KeyTone), out UixFeedbackTone t) ? t : UixFeedbackTone.Info;
        float life = UixToastStack.DefaultLifeSeconds;
        if (tree[BetterUixEvents.KeyLife] is StringAttribute lifeText)
        {
            // GetDecimal yields 0 (= sticky) for non-numeric strings; unparsable / empty text keeps the default instead.
            life = double.TryParse(lifeText.value?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)
                ? (float)parsed
                : UixToastStack.DefaultLifeSeconds;
        }
        else if (tree.HasAttribute(BetterUixEvents.KeyLife))
        {
            try
            {
                life = (float)tree.GetDecimal(BetterUixEvents.KeyLife, UixToastStack.DefaultLifeSeconds);
            }
            catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
            {
                life = UixToastStack.DefaultLifeSeconds;
            }
        }
        var request = new UixToastRequest
        {
            Tone = tone,
            Title = Str(tree, BetterUixEvents.KeyTitle),
            Body = Str(tree, BetterUixEvents.KeyBody),
            TitleLangKey = Str(tree, BetterUixEvents.KeyTitleLangKey),
            BodyLangKey = Str(tree, BetterUixEvents.KeyBodyLangKey),
            Args = ReadArgs(tree),
            LifeSeconds = life,
            Group = UixApiValidation.NormalizeGroup(Str(tree, BetterUixEvents.KeyGroup)),
            Icon = UixApiValidation.TryParseIcon(Str(tree, BetterUixEvents.KeyIcon), out UixIcon icon) ? icon : null,
        };
        return new UixApiToastMessage(Str(tree, BetterUixEvents.KeyModId), request, EventName(tree, BetterUixEvents.KeyClickEvent));
    }

    /// <summary>Reads a dismiss request (<see cref="UixApiDismissMessage.Id"/> 0 when absent).</summary>
    public static UixApiDismissMessage ReadDismiss(ITreeAttribute? tree)
    {
        if (tree is null)
        {
            return new UixApiDismissMessage(null, 0, null, false);
        }
        int id = tree.HasAttribute(BetterUixEvents.KeyId) ? SafeInt(tree, BetterUixEvents.KeyId) : 0;
        bool all = tree.HasAttribute(BetterUixEvents.KeyAll) && SafeBool(tree, BetterUixEvents.KeyAll);
        return new UixApiDismissMessage(Str(tree, BetterUixEvents.KeyModId), id, UixApiValidation.NormalizeGroup(Str(tree, BetterUixEvents.KeyGroup)), all);
    }

    /// <summary>Reads a modal request (at most <see cref="UixApiValidation.MaxModalActions"/> actions; actions without text are skipped).</summary>
    public static UixApiModalMessage ReadModal(ITreeAttribute? tree)
    {
        if (tree is null)
        {
            return new UixApiModalMessage(null, string.Empty, string.Empty, null, null, null, null, Array.Empty<UixApiModalActionMessage>(), null);
        }
        var actions = new List<UixApiModalActionMessage>();
        if (tree[BetterUixEvents.KeyActions] is TreeArrayAttribute array && array.value is { } items)
        {
            foreach (TreeAttribute? item in items)
            {
                if (actions.Count >= UixApiValidation.MaxModalActions)
                {
                    break;
                }
                if (item is null)
                {
                    continue;
                }
                string text = UixApiValidation.Truncate(Str(item, BetterUixEvents.KeyText)?.Trim(), UixApiValidation.MaxActionTextLength);
                if (text.Length == 0)
                {
                    continue;
                }
                UixButtonVariant variant = UixApiValidation.TryParseVariant(Str(item, BetterUixEvents.KeyVariant), out UixButtonVariant v)
                    ? v
                    : actions.Count == 0 ? UixButtonVariant.Primary : UixButtonVariant.Secondary;
                UixIcon? icon = UixApiValidation.TryParseIcon(Str(item, BetterUixEvents.KeyIcon), out UixIcon i) ? i : null;
                bool closes = !item.HasAttribute(BetterUixEvents.KeyCloses) || SafeBool(item, BetterUixEvents.KeyCloses);
                actions.Add(new UixApiModalActionMessage(text, variant, icon, EventName(item, BetterUixEvents.KeyEvent), closes));
            }
        }
        return new UixApiModalMessage(
            Str(tree, BetterUixEvents.KeyModId),
            UixApiValidation.Truncate(Str(tree, BetterUixEvents.KeyTitle), UixApiValidation.MaxTitleLength),
            UixApiValidation.Truncate(Str(tree, BetterUixEvents.KeyBody), UixApiValidation.MaxModalBodyLength),
            Str(tree, BetterUixEvents.KeyTitleLangKey),
            Str(tree, BetterUixEvents.KeyBodyLangKey),
            ReadArgs(tree),
            UixApiValidation.TryParseIcon(Str(tree, BetterUixEvents.KeyIcon), out UixIcon modalIcon) ? modalIcon : null,
            actions,
            EventName(tree, BetterUixEvents.KeyCloseEvent));
    }

    /// <summary>Reads a title bar reserve request (see <see cref="UixApiTitleBarReserveMessage"/>).</summary>
    public static UixApiTitleBarReserveMessage ReadTitleBarReserve(ITreeAttribute? tree)
        => tree is null
            ? default
            : new UixApiTitleBarReserveMessage(PositiveFloat(tree, BetterUixEvents.KeyWidth), PositiveFloat(tree, BetterUixEvents.KeyHeight));

    /// <summary>
    /// Writes a title bar reserve reply: handled, api version, <see cref="BetterUixEvents.KeyReserve"/> (unscaled GUI units; NaN,
    /// infinite or negative values are written as 0), no error.
    /// </summary>
    public static void WriteTitleBarReserve(ITreeAttribute? tree, float reserve)
    {
        if (tree is null)
        {
            return;
        }
        WriteResult(tree, null, null);
        tree.SetFloat(BetterUixEvents.KeyReserve, float.IsFinite(reserve) && reserve > 0f ? reserve : 0f);
    }

    /// <summary>
    /// Writes a reply into <paramref name="tree"/>: <see cref="BetterUixEvents.KeyHandled"/> = true, <see cref="BetterUixEvents.KeyApiVersion"/>,
    /// <see cref="BetterUixEvents.KeyId"/> (when <paramref name="id"/> is not null) and <see cref="BetterUixEvents.KeyError"/> (removed when null).
    /// </summary>
    public static void WriteResult(ITreeAttribute? tree, int? id, string? error)
    {
        if (tree is null)
        {
            return;
        }
        tree.SetBool(BetterUixEvents.KeyHandled, true);
        tree.SetInt(BetterUixEvents.KeyApiVersion, BetterUixApi.ApiVersion);
        if (id is { } value)
        {
            tree.SetInt(BetterUixEvents.KeyId, value);
        }
        if (error is null)
        {
            tree.RemoveAttribute(BetterUixEvents.KeyError);
        }
        else
        {
            tree.SetString(BetterUixEvents.KeyError, error);
        }
    }

    /// <summary>Writes a theme reply: handled, api version, <see cref="BetterUixEvents.KeyName"/> and the <see cref="BetterUixEvents.KeyColors"/> tree.</summary>
    public static void WriteTheme(ITreeAttribute? tree, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        if (tree is null)
        {
            return;
        }
        WriteResult(tree, null, null);
        tree.SetString(BetterUixEvents.KeyName, theme.Name ?? string.Empty);
        tree[BetterUixEvents.KeyColors] = Colors(theme);
    }

    /// <summary>The <see cref="BetterUixEvents.ThemeChanged"/> payload for <paramref name="theme"/>.</summary>
    public static TreeAttribute ThemeChangedPayload(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var tree = new TreeAttribute();
        tree.SetInt(BetterUixEvents.KeyApiVersion, BetterUixApi.ApiVersion);
        tree.SetString(BetterUixEvents.KeyName, theme.Name ?? string.Empty);
        tree[BetterUixEvents.KeyColors] = Colors(theme);
        return tree;
    }

    /// <summary>The payload pushed on a toast's click event: {id, modid}.</summary>
    public static TreeAttribute ClickPayload(int id, string modId)
    {
        var tree = new TreeAttribute();
        tree.SetInt(BetterUixEvents.KeyId, id);
        tree.SetString(BetterUixEvents.KeyModId, modId ?? string.Empty);
        return tree;
    }

    /// <summary>The payload pushed on a modal action's event: {modid, id (modal), action (index), text}.</summary>
    public static TreeAttribute ModalActionPayload(int modalId, string modId, int actionIndex, string text)
    {
        var tree = new TreeAttribute();
        tree.SetString(BetterUixEvents.KeyModId, modId ?? string.Empty);
        tree.SetInt(BetterUixEvents.KeyId, modalId);
        tree.SetInt(BetterUixEvents.KeyAction, actionIndex);
        tree.SetString(BetterUixEvents.KeyText, text ?? string.Empty);
        return tree;
    }

    /// <summary>The payload pushed on a modal's close event: {modid, id (modal), reason (lower-case <see cref="UixModalCloseReason"/>)}.</summary>
    public static TreeAttribute ModalClosePayload(int modalId, string modId, UixModalCloseReason reason)
    {
        var tree = new TreeAttribute();
        tree.SetString(BetterUixEvents.KeyModId, modId ?? string.Empty);
        tree.SetInt(BetterUixEvents.KeyId, modalId);
        tree.SetString(BetterUixEvents.KeyReason, reason.ToString().ToLowerInvariant());
        return tree;
    }

    /// <summary>The theme's key colour tokens as <c>#rrggbbaa</c> strings (keys: <see cref="BetterUixEvents.ColorKeys"/>).</summary>
    public static TreeAttribute Colors(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        var tree = new TreeAttribute();
        tree.SetString("background", Hex8(c.Background));
        tree.SetString("surface", Hex8(c.Surface));
        tree.SetString("surfaceRaised", Hex8(c.SurfaceRaised));
        tree.SetString("primary", Hex8(c.Primary));
        tree.SetString("onPrimary", Hex8(c.OnPrimary));
        tree.SetString("text", Hex8(c.Text));
        tree.SetString("textMuted", Hex8(c.TextMuted));
        tree.SetString("border", Hex8(c.Border));
        tree.SetString("success", Hex8(c.Success));
        tree.SetString("warning", Hex8(c.Warning));
        tree.SetString("danger", Hex8(c.Danger));
        return tree;
    }

    /// <summary>Always 8 lower-case hex digits (<c>#rrggbbaa</c>), alpha included even when opaque (unlike <see cref="UixColor.ToHex"/>).</summary>
    private static string Hex8(UixColor color)
    {
        static byte ToByte(float v) => (byte)Math.Round(Math.Clamp(float.IsNaN(v) ? 0f : v, 0f, 1f) * 255f);
        return string.Create(CultureInfo.InvariantCulture, $"#{ToByte(color.R):x2}{ToByte(color.G):x2}{ToByte(color.B):x2}{ToByte(color.A):x2}");
    }

    private static string? Str(ITreeAttribute tree, string key)
    {
        IAttribute? attr = tree[key];
        if (attr is null)
        {
            return null;
        }
        if (attr is StringAttribute s)
        {
            return s.value;
        }
        object? value = attr.GetValue();
        return value is string or IConvertible ? Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) : null;
    }

    private static int SafeInt(ITreeAttribute tree, string key)
    {
        try
        {
            return tree.GetAsInt(key);
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
        {
            return 0;
        }
    }

    /// <summary>A positive finite number (int / long / float / double or invariant-culture text), else 0.</summary>
    private static float PositiveFloat(ITreeAttribute tree, string key)
    {
        double value;
        if (tree[key] is null)
        {
            return 0f;
        }
        if (tree[key] is StringAttribute text)
        {
            if (!double.TryParse(text.value?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                return 0f;
            }
        }
        else
        {
            try
            {
                value = tree.GetDecimal(key);
            }
            catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
            {
                return 0f;
            }
        }
        float f = (float)value;
        return float.IsFinite(f) && f > 0f ? f : 0f;
    }

    private static bool SafeBool(ITreeAttribute tree, string key)
    {
        try
        {
            return tree.GetAsBool(key);
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException)
        {
            return false;
        }
    }

    private static object[]? ReadArgs(ITreeAttribute tree)
    {
        IAttribute? attr = tree[BetterUixEvents.KeyArgs];
        string[]? values = attr switch
        {
            StringArrayAttribute array => array.value,
            StringAttribute single => new[] { single.value },
            _ => null,
        };
        if (values is null || values.Length == 0)
        {
            return null;
        }
        int n = Math.Min(values.Length, UixApiValidation.MaxLangArgs);
        var args = new object[n];
        for (int i = 0; i < n; i++)
        {
            args[i] = values[i] ?? string.Empty;
        }
        return args;
    }

    private static string? EventName(ITreeAttribute tree, string key)
    {
        string? name = Str(tree, key)?.Trim();
        return UixApiValidation.IsValidEventName(name) ? name : null;
    }
}
