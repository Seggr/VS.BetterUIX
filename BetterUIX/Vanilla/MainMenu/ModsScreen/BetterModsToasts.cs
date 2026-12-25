using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// BetterMods' notifications in the bottom right corner of the main menu (<c>BetterModsToast</c>), key
/// <see cref="UixVanillaUiConfig.RestyleBetterModsToasts"/>, classes <c>bettermods.toast*</c>.
/// <para>
/// PAINT ONLY: BetterMods bakes a notification into one picture (size, line breaks) and draws, fades, times and clicks it. The picture is
/// baked again in the same size after BetterMods did (<see cref="BakePostfix"/>). An error notification can be clicked and gets a hover
/// look: when the mouse enters or leaves it, its picture is marked as out of date, and BetterMods bakes it anew in the same frame
/// (<see cref="RenderPrefix"/>). A frame without such a change allocates nothing.
/// </para>
/// </summary>
internal static class BetterModsToasts
{
    public const string Part = "notifications restyle";

    private sealed record Fields(object Gate, IList Toasts, int ErrorKind, AccessTools.FieldRef<object, int> Kind, AccessTools.FieldRef<object, string> Text,
        AccessTools.FieldRef<object, string?> Detail, AccessTools.FieldRef<object, LoadedTexture> Texture, AccessTools.FieldRef<object, double> BakedScale,
        AccessTools.FieldRef<object, double> X, AccessTools.FieldRef<object, double> Y, AccessTools.FieldRef<object, double> Width,
        AccessTools.FieldRef<object, double> Height);

    private static Fields? fields;

    /// <summary>The notifications the mouse is on (an entry = hovered).</summary>
    private static ConditionalWeakTable<object, object> hovered = new();
    private static readonly object Hovered = new();

    public static void Apply(Harmony harmony, ILogger logger, List<MethodBase> patched)
    {
        Reset();
        if (!MainMenuHost.Config.RestyleBetterModsToasts)
        {
            return;
        }
        BetterModsPatcher.Apply(harmony, logger, patched, "notifications", UixBetterModsPopupContract.Toast, UixBetterModsPopupContract.ToastMembers, p =>
        {
            Type item = p.Type(UixBetterModsPopupContract.ToastItem);
            Type kind = AccessTools.Field(item, "Kind").FieldType;
            fields = new Fields(Static(p.Main, "Gate"), (IList)Static(p.Main, "Toasts"), Convert.ToInt32(Enum.Parse(kind, "Error")),
                AccessTools.FieldRefAccess<int>(item, "Kind"), AccessTools.FieldRefAccess<string>(item, "Text"),
                AccessTools.FieldRefAccess<string?>(item, "Detail"), AccessTools.FieldRefAccess<LoadedTexture>(item, "Texture"),
                AccessTools.FieldRefAccess<double>(item, "BakedScale"), AccessTools.FieldRefAccess<double>(item, "X"),
                AccessTools.FieldRefAccess<double>(item, "Y"), AccessTools.FieldRefAccess<double>(item, "Width"),
                AccessTools.FieldRefAccess<double>(item, "Height"));
            p.Postfix(p.Method(p.Main, "Bake", typeof(ICoreClientAPI), item, typeof(double)), typeof(BetterModsToasts), nameof(BakePostfix));
            p.Prefix(p.Method(p.Main, "Render", typeof(ScreenManager), typeof(float)), typeof(BetterModsToasts), nameof(RenderPrefix));
        });
    }

    private static object Static(Type type, string name)
        => type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)
            ?? throw new MissingFieldException(type.Name, name);

    /// <summary>
    /// Forgets the notifications. Pictures already baked stay as they are until BetterMods bakes them again (a notification lives 5 to 10 s).
    /// </summary>
    public static void Reset()
    {
        fields = null;
        hovered = new ConditionalWeakTable<object, object>();
    }

    /// <summary>Before BetterMods draws: error notifications whose hover changed since the last frame are baked again.</summary>
    public static void RenderPrefix(ScreenManager __0)
    {
        if (fields is not { } f || f.Toasts.Count == 0 || !ModsScreenState.Active(Part) || __0?.api?.Input is not { } input)
        {
            return;
        }
        try
        {
            int mouseX = input.MouseX;
            int mouseY = input.MouseY;
            lock (f.Gate)
            {
                for (int i = 0; i < f.Toasts.Count; i++)
                {
                    if (f.Toasts[i] is not { } toast || f.Kind(toast) != f.ErrorKind)
                    {
                        continue;
                    }
                    double x = f.X(toast);
                    double y = f.Y(toast);
                    bool over = mouseX >= x && mouseX < x + f.Width(toast) && mouseY >= y && mouseY < y + f.Height(toast);
                    if (over == hovered.TryGetValue(toast, out _))
                    {
                        continue;
                    }
                    if (over)
                    {
                        hovered.Add(toast, Hovered);
                    }
                    else
                    {
                        hovered.Remove(toast);
                    }
                    f.BakedScale(toast) = 0;
                }
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>
    /// After BetterMods baked a notification: the same texts in the same places in the theme's looks. The size, and with it the wrapping,
    /// stays BetterMods'.
    /// </summary>
    public static void BakePostfix(ICoreClientAPI __0, object __1, double __2)
    {
        if (fields is not { } f || __1 is null || !ModsScreenState.Active(Part))
        {
            return;
        }
        try
        {
            ref LoadedTexture texture = ref f.Texture(__1);
            if (texture is not { TextureId: not 0 })
            {
                return; // BetterMods could not draw it
            }
            using var surface = new ImageSurface(Format.Argb32, texture.Width, texture.Height);
            using Context ctx = GuiElement.GenContext(surface);
            Paint(ctx, texture.Width, texture.Height, __2, f.Text(__1), f.Detail(__1), f.Kind(__1) == f.ErrorKind, hovered.TryGetValue(__1, out _),
                MainMenuUi.Theme);
            __0.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    private static void Paint(Context ctx, int width, int height, double scale, string text, string? detail, bool error, bool hover, UixTheme theme)
    {
        UixStateStyles styles = UixStyleRegistry.Resolve(error ? UixBetterModsStyles.ToastErrorClass : UixBetterModsStyles.ToastClass, theme);
        UixVisual look = hover ? styles.Hover : styles.Normal;
        ModsPaint.Fill(ctx, look, 0, 0, width, height);
        ModsPaint.Fill(ctx, UixStyleRegistry.Resolve(error ? UixBetterModsStyles.ToastErrorAccentClass : UixBetterModsStyles.ToastAccentClass, theme).Normal,
            UixBetterModsToastLayout.AccentInsetPx, UixBetterModsToastLayout.AccentInsetPx, UixBetterModsToastLayout.Accent * scale,
            height - 2 * UixBetterModsToastLayout.AccentInsetPx);

        var draw = new TextDrawUtil();
        double left = UixBetterModsToastLayout.TextLeft * scale;
        double top = UixBetterModsToastLayout.Pad * scale;
        double textWidth = UixBetterModsToastLayout.TextWidth(width, scale, error);
        CairoFont font = CairoFont.WhiteSmallText().WithWeight(FontWeight.Bold).WithColor(look.TextColor.ToDoubles());
        double textHeight = draw.GetMultilineTextHeight(font, text, textWidth);
        font.SetupContext(ctx);
        draw.AutobreakAndDrawMultilineTextAt(ctx, font, text, left, top, textWidth);
        if (detail is not null)
        {
            CairoFont detailFont = CairoFont.WhiteDetailText().WithColor(theme.Colors.TextMuted.ToDoubles());
            detailFont.SetupContext(ctx);
            draw.AutobreakAndDrawMultilineTextAt(ctx, detailFont, detail, left, top + textHeight + UixBetterModsToastLayout.DetailGap * scale, textWidth);
        }
        if (error)
        {
            UixRect close = UixBetterModsToastLayout.CloseBox(width, scale);
            UixStateStyles mark = UixCloseButtonStyles.Resolve(theme);
            ModsPaint.CloseMark(ctx, close.X, close.Y, close.Width, (hover ? mark.Hover : mark.Normal).TextColor);
        }
    }
}
