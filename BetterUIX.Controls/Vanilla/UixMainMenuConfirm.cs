using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;

namespace BetterUIX.Controls.Vanilla;

/// <summary>Tone of a main-menu confirmation: <see cref="Danger"/> only for destructive answers (App. A D8).</summary>
public enum UixMainMenuConfirmTone
{
    Normal,
    Danger,
}

/// <summary>What a footer button of a main-menu confirmation answers.</summary>
public enum UixMainMenuConfirmRole
{
    /// <summary>Vanilla's cancel / back button (answers false).</summary>
    Cancel,

    /// <summary>Vanilla's confirm button (answers true).</summary>
    Confirm,
}

/// <summary>Title icon and tone of a main-menu confirmation.</summary>
public readonly record struct UixMainMenuConfirmLook(UixMainMenuConfirmTone Tone, UixIcon Icon)
{
    /// <summary>The confirm button's variant: <c>button.danger</c> for a destructive answer, else <c>button.primary</c>.</summary>
    public UixButtonVariant ConfirmVariant => Tone == UixMainMenuConfirmTone.Danger ? UixButtonVariant.Danger : UixButtonVariant.Primary;
}

/// <summary>One footer button of a main-menu confirmation, in footer order (right-aligned, the last one rightmost).</summary>
public readonly record struct UixMainMenuConfirmButton(UixMainMenuConfirmRole Role, UixButtonVariant Variant);

/// <summary>
/// Pure rules of the main-menu confirmation (run 2 item m1, <see cref="UixVanillaUiConfig.ReplaceMainMenuConfirm"/>): vanilla's
/// <c>GuiScreenConfirmAction</c> (world delete / backup / repair / upgrade, coremod warning, external link, game update, join via link,
/// restart, server-entry and Vintagehosting deletes) drawn as a themed modal card over the menu (<see cref="UixModalContent"/>).
/// <para>
/// Vanilla passes no tone, so a destructive question is recognised by its answer handler (the delegate's declaring type and method, a
/// method group in every destructive call site of VS 1.22.7): those get the <c>button.danger</c> confirm and a trash / alert icon; every
/// other question keeps the primary confirm (D8: danger is for destructive actions only). The card width follows the D17 presets:
/// <see cref="UixModalLayout.SmallWidth"/> for a short question, else <see cref="UixModalLayout.DefaultWidth"/>.
/// </para>
/// </summary>
public static class UixMainMenuConfirm
{
    /// <summary>Full name of vanilla's confirmation screen (internal in VintagestoryLib).</summary>
    public const string VanillaScreenTypeName = "Vintagestory.Client.GuiScreenConfirmAction";

    /// <summary>Composer sub-code of vanilla's "open external link" question (<c>MainMenuGuiAPI.OpenLink</c>).</summary>
    public const string OpenUrlSubcode = "openurl";

    /// <summary>A question at most this many characters long (VTML tags removed, trimmed) can use the small card.</summary>
    public const int SmallTextMaxChars = 100;

    /// <summary>... and only when no word (e.g. a URL or a host name) is longer than this.</summary>
    public const int SmallWordMaxChars = 32;

    /// <summary>The body never gets less than this unscaled height before it scrolls (very small windows).</summary>
    public const float MinBodyHeight = 24f;

    /// <summary>
    /// Answer handlers of the destructive questions (VS 1.22.7: <c>"declaring type full name.method"</c>) and their title icon. Every one
    /// is a method group, so the delegate names it exactly.
    /// </summary>
    public static IReadOnlyDictionary<string, UixIcon> DestructiveHandlers { get; } = new Dictionary<string, UixIcon>(StringComparer.Ordinal)
    {
        ["Vintagestory.Client.GuiScreenSingleplayerModify.OnDidConfirmDelete"] = UixIcon.Trash,
        ["Vintagestory.Client.GuiScreenMultiplayerModify.OnDidConfirmDelete"] = UixIcon.Trash,
        ["Vintagestory.Client.GuiScreenServerDashboard.OnDidConfirmDelete"] = UixIcon.Trash,
        ["Vintagestory.Client.GuiScreenServerDashboard.OnDidConfirmDeleteAll"] = UixIcon.Trash,
        ["Vintagestory.Client.GuiScreenServerDashboard.OnDidConfirmKillServer"] = UixIcon.AlertTriangle,
    };

    /// <summary>
    /// The look of a question: a destructive answer handler (<see cref="DestructiveHandlers"/>) gives <see cref="UixMainMenuConfirmTone.Danger"/>
    /// with its icon; else the external-link question (<see cref="OpenUrlSubcode"/>) shows <see cref="UixIcon.ExternalLink"/> and every
    /// other one <see cref="UixIcon.AlertTriangle"/>, both <see cref="UixMainMenuConfirmTone.Normal"/>. Null inputs count as unknown.
    /// </summary>
    public static UixMainMenuConfirmLook Classify(string? handlerType, string? handlerMethod, string? composerSubcode)
    {
        if (!string.IsNullOrEmpty(handlerType) && !string.IsNullOrEmpty(handlerMethod)
            && DestructiveHandlers.TryGetValue(handlerType + "." + handlerMethod, out UixIcon icon))
        {
            return new UixMainMenuConfirmLook(UixMainMenuConfirmTone.Danger, icon);
        }
        return string.Equals(composerSubcode, OpenUrlSubcode, StringComparison.Ordinal)
            ? new UixMainMenuConfirmLook(UixMainMenuConfirmTone.Normal, UixIcon.ExternalLink)
            : new UixMainMenuConfirmLook(UixMainMenuConfirmTone.Normal, UixIcon.AlertTriangle);
    }

    /// <summary>
    /// The footer buttons in order: vanilla's cancel-only notice (<paramref name="onlyCancel"/>: "no write access") has its one button as
    /// the primary; otherwise cancel (<c>button.outline</c>) then confirm (<see cref="UixMainMenuConfirmLook.ConfirmVariant"/> of
    /// <paramref name="tone"/>), the confirm rightmost.
    /// </summary>
    public static UixMainMenuConfirmButton[] Footer(bool onlyCancel, UixMainMenuConfirmTone tone)
    {
        if (onlyCancel)
        {
            return new[] { new UixMainMenuConfirmButton(UixMainMenuConfirmRole.Cancel, UixButtonVariant.Primary) };
        }
        return new[]
        {
            new UixMainMenuConfirmButton(UixMainMenuConfirmRole.Cancel, UixButtonVariant.Outline),
            new UixMainMenuConfirmButton(UixMainMenuConfirmRole.Confirm,
                tone == UixMainMenuConfirmTone.Danger ? UixButtonVariant.Danger : UixButtonVariant.Primary),
        };
    }

    /// <summary>
    /// The card width preset for a question (D17): <see cref="UixModalLayout.SmallWidth"/> when its plain text (<see cref="PlainText"/>,
    /// trimmed) is at most <see cref="SmallTextMaxChars"/> characters and no word is longer than <see cref="SmallWordMaxChars"/>; else
    /// <see cref="UixModalLayout.DefaultWidth"/>. The caller clamps it to the screen (<see cref="UixModalLayout.Width"/>).
    /// </summary>
    public static float PreferredWidth(string? vtml)
    {
        string text = PlainText(vtml).Trim();
        if (text.Length > SmallTextMaxChars)
        {
            return UixModalLayout.DefaultWidth;
        }
        int word = 0;
        foreach (char ch in text)
        {
            word = char.IsWhiteSpace(ch) ? 0 : word + 1;
            if (word > SmallWordMaxChars)
            {
                return UixModalLayout.DefaultWidth;
            }
        }
        return UixModalLayout.SmallWidth;
    }

    /// <summary>
    /// The visible text of a VTML question (<see cref="UixVtml.ToPlainText"/> without hotkey mapping): <c>&lt;br&gt;</c> (any case, with or
    /// without a slash) becomes a line break, every other tag is dropped, and the entities <c>&amp;lt;</c> <c>&amp;gt;</c> <c>&amp;quot;</c>
    /// <c>&amp;apos;</c> <c>&amp;nbsp;</c> <c>&amp;amp;</c> are decoded. An unclosed <c>&lt;</c> stays as text. Null gives "".
    /// </summary>
    public static string PlainText(string? vtml) => UixVtml.ToPlainText(vtml);

    /// <summary>
    /// The tallest body (unscaled) before it scrolls: the screen height clamped by <see cref="UixModalLayout.ClampHeight"/> minus the
    /// title bar (<paramref name="titleBarHeight"/>), the body's two paddings and the footer (<see cref="UixModalLayout.FooterHeight"/> of
    /// <paramref name="buttonHeight"/>), never below <see cref="MinBodyHeight"/>. Non-finite inputs count as 0.
    /// </summary>
    public static float MaxBodyHeight(float screenHeight, float titleBarHeight, float buttonHeight)
    {
        float screen = UixModalLayout.ClampHeight(float.MaxValue, Finite(screenHeight));
        float chrome = Finite(titleBarHeight) + 2f * UixModalLayout.BodyPadding + UixModalLayout.FooterHeight(Finite(buttonHeight), true);
        return Math.Max(MinBodyHeight, screen - chrome);
    }

    private static float Finite(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
