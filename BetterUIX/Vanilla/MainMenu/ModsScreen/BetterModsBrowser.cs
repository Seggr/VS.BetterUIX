using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// Round 3, group 3 (paint only; BetterMods' elements, keys, geometry and handlers stay):
/// <list type="bullet">
/// <item>Mod DB browser rows (<c>GuiElementModRow</c>, marked by <see cref="BetterModsPopups"/>' browser decorate): a compose PREFIX
/// paints the <c>bettermods.browse.row</c> card under BetterMods' row, a POSTFIX the <c>bettermods.browse.logo</c> well over its logo
/// placeholder (the logo itself still renders over it); the row's fonts are recoloured (title text, meta / subline muted, author link).
/// </item>
/// <item>The Mods screen's two popups (version picker <c>GuiElementVersionMenu</c>, rename panel <c>GuiElementRenamePanel</c>), on the
/// main menu only (the in-game Mod Profiles dialog keeps BetterMods' look): their body / hover / button bakes run with the vanilla
/// <see cref="GuiStyle"/> colours they read swapped for theme values (prefix) and restored right after (finalizer), and
/// <c>PopupChrome.ComposeFrame</c> bakes a themed border (<c>bettermods.popup</c>) instead of the dark bevel.</item>
/// </list>
/// Contract (<see cref="UixBetterModsPopupContract.ModDbBrowserMembers"/> / <see cref="UixBetterModsPopupContract.ModsPopupMembers"/>)
/// checked first; parts fail off on their own (logged once).
/// </summary>
internal static class BetterModsBrowser
{
    public const string RowPart = "mod DB browser rows restyle";
    public const string PopupPart = "Mods screen popups restyle";

    private static Type? rowType;
    private static FieldInfo?[] rowFonts = Array.Empty<FieldInfo?>();

    /// <summary>The browser row type (null: not resolved, rows stay BetterMods').</summary>
    public static Type? RowType => rowType;

    /// <summary>Patches the rows (when the browser contract held) and the popups (when theirs holds; a miss is logged). Throws on a Harmony failure.</summary>
    public static void Apply(Harmony harmony, List<(MethodBase Original, MethodInfo Patch)> applied, bool browser)
    {
        rowType = null;
        rowFonts = Array.Empty<FieldInfo?>();
        if (browser)
        {
            Type type = AccessTools.TypeByName(UixBetterModsPopupContract.ModRow);
            MethodInfo compose = AccessTools.DeclaredMethod(type, nameof(GuiElement.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) });
            MethodInfo pre = Own(nameof(RowComposePrefix));
            MethodInfo post = Own(nameof(RowComposePostfix));
            harmony.Patch(compose, prefix: new HarmonyMethod(pre), postfix: new HarmonyMethod(post));
            applied.Add((compose, pre));
            applied.Add((compose, post));
            rowFonts = new[] { "titleFont", "metaFont", "sublineFont", "authorFont" }.Select(n => AccessTools.Field(type, n)).ToArray();
            rowType = type;
        }

        IReadOnlyList<string> miss = UixBetterModsPopupContract.Missing(UixBetterModsPopupContract.ModsPopupMembers, BetterModsPopups.MemberExists);
        if (miss.Count > 0)
        {
            ModsScreenState.Logger.Warning("[BetterUIX] BetterMods' Mods screen popups: BetterMods does not match the expected build (missing {0}); they keep BetterMods' look.",
                string.Join(", ", miss));
            return;
        }
        MethodInfo frame = AccessTools.DeclaredMethod(AccessTools.TypeByName(UixBetterModsPopupContract.PopupChrome), "ComposeFrame");
        MethodInfo framePrefix = Own(nameof(FramePrefix));
        harmony.Patch(frame, prefix: new HarmonyMethod(framePrefix));
        applied.Add((frame, framePrefix));
        MethodInfo swap = Own(nameof(SwapPrefix));
        MethodInfo restore = Own(nameof(SwapFinalizer));
        foreach ((string type, string member) in UixBetterModsPopupContract.ModsPopupMembers.Skip(1))
        {
            MethodInfo bake = AccessTools.DeclaredMethod(AccessTools.TypeByName(type), member);
            harmony.Patch(bake, prefix: new HarmonyMethod(swap), finalizer: new HarmonyMethod(restore));
            applied.Add((bake, swap));
            applied.Add((bake, restore));
        }
    }

    private static MethodInfo Own(string name) => AccessTools.DeclaredMethod(typeof(BetterModsBrowser), name);

    // ---------- browser rows ----------

    /// <summary>Marks a browser row and recolours its fonts (title text, meta / subline muted, author = link colour). False: not a row.</summary>
    public static bool TryDecorateRow(GuiElement element, UixTheme theme)
    {
        if (rowType is null || element.GetType() != rowType || !ModsScreenState.Active(RowPart))
        {
            return false;
        }
        UixColor link = UixStyleRegistry.Resolve(UixBetterModsStyles.LinkClass, theme).Normal.TextColor;
        UixColor[] colors = { theme.Colors.Text, theme.Colors.TextMuted, theme.Colors.TextMuted, link };
        for (int i = 0; i < rowFonts.Length; i++)
        {
            if (rowFonts[i]?.GetValue(element) is CairoFont font)
            {
                double alpha = font.Color is { Length: >= 4 } c ? c[3] : 1.0;
                font.Color = colors[i].WithAlpha((float)(colors[i].A * alpha)).ToDoubles();
            }
        }
        ModsScreenState.Mark(element);
        return true;
    }

    private static bool RowApplies(GuiElement row) => ModsScreenState.IsMarked(row) && ModsScreenState.Active(RowPart);

    /// <summary>The row card under BetterMods' row content (into the composer's static texture, like BetterMods' row).</summary>
    public static void RowComposePrefix(GuiElement __instance, Context __0)
    {
        if (!RowApplies(__instance))
        {
            return;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            UixVisual card = UixStyleRegistry.Resolve(UixBetterModsStyles.BrowseRowClass, MainMenuUi.Theme).Normal;
            ModsPaint.Fill(__0, card, b.drawX, b.drawY, b.OuterWidth, b.OuterHeight);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(RowPart, ex);
        }
    }

    /// <summary>The logo well over BetterMods' logo placeholder (the logo renders on top per frame).</summary>
    public static void RowComposePostfix(GuiElement __instance, Context __0)
    {
        if (!RowApplies(__instance))
        {
            return;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            double pad = GuiElement.scaled(UixBetterModsBrowserLayout.RowPad);
            double box = GuiElement.scaled(UixBetterModsBrowserLayout.LogoBox);
            UixVisual well = UixStyleRegistry.Resolve(UixBetterModsStyles.BrowseLogoClass, MainMenuUi.Theme).Normal;
            ModsPaint.Fill(__0, well, b.drawX + pad - 1, b.drawY + pad - 1, box + 2, box + 2);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(RowPart, ex);
        }
    }

    // ---------- Mods screen popups ----------

    /// <summary>The menu API (not the in-game one): these popups are restyled on the main menu only.</summary>
    private static bool OnMenu(ICoreClientAPI? api)
        => api is not null && api.GetType().Name == "MainMenuAPI" && ModsScreenState.Active(PopupPart);

    /// <summary>The vanilla GuiStyle values the popups' bakes read, swapped for the duration of one bake.</summary>
    private sealed record Saved(double[] StrongBg, double Radius, double[] Active, double[] Highlight, double[] Error, double[] Text, double[] DarkBrown);

    public static void SwapPrefix(ICoreClientAPI ___api, out object? __state)
    {
        __state = null;
        if (!OnMenu(___api))
        {
            return;
        }
        try
        {
            UixTheme theme = MainMenuUi.Theme;
            UixColorTokens c = theme.Colors;
            UixVisual surface = UixStyleRegistry.Resolve(UixBetterModsStyles.PopupClass, theme).Normal;
            __state = new Saved(GuiStyle.DialogStrongBgColor, GuiStyle.ElementBGRadius, GuiStyle.ActiveButtonTextColor, GuiStyle.DialogHighlightColor,
                GuiStyle.ErrorTextColor, GuiStyle.DialogDefaultTextColor, GuiStyle.DarkBrownColor);
            GuiStyle.DialogStrongBgColor = surface.FillFrom.WithAlpha(1f).ToDoubles();
            GuiStyle.ElementBGRadius = GuiElement.scaled(surface.Radius);
            UixVisual highlight = UixStyleRegistry.Resolve(UixBetterModsStyles.HighlightClass, theme).Normal; // bettermods.highlight (CL-02)
            GuiStyle.ActiveButtonTextColor = highlight.TextColor.ToDoubles();
            GuiStyle.DialogHighlightColor = highlight.FillFrom.ToDoubles();
            GuiStyle.ErrorTextColor = UixBetterModsStyles.ErrorText(theme).ToDoubles();
            GuiStyle.DialogDefaultTextColor = c.Text.ToDoubles();
            GuiStyle.DarkBrownColor = c.Border.ToDoubles();
        }
        catch (Exception ex)
        {
            if (__state is Saved saved)
            {
                Restore(saved);
                __state = null;
            }
            ModsScreenState.Fail(PopupPart, ex);
        }
    }

    public static Exception? SwapFinalizer(Exception? __exception, object? __state)
    {
        if (__state is Saved saved)
        {
            Restore(saved);
        }
        return __exception;
    }

    private static void Restore(Saved s)
    {
        GuiStyle.DialogStrongBgColor = s.StrongBg;
        GuiStyle.ElementBGRadius = s.Radius;
        GuiStyle.ActiveButtonTextColor = s.Active;
        GuiStyle.DialogHighlightColor = s.Highlight;
        GuiStyle.ErrorTextColor = s.Error;
        GuiStyle.DialogDefaultTextColor = s.Text;
        GuiStyle.DarkBrownColor = s.DarkBrown;
    }

    /// <summary>The popups' frame: a themed hairline border (<c>bettermods.popup</c> border, its radius) instead of the dark bevel.</summary>
    public static bool FramePrefix(GuiElement owner, ICoreClientAPI api, double widthPx, double heightPx, ref LoadedTexture texture)
    {
        if (!OnMenu(api))
        {
            return true;
        }
        try
        {
            int width = (int)widthPx;
            int height = (int)heightPx;
            if (width < 4 || height < 4)
            {
                return false;
            }
            UixTheme theme = MainMenuUi.Theme;
            UixVisual surface = UixStyleRegistry.Resolve(UixBetterModsStyles.PopupClass, theme).Normal;
            UixVisual border = new UixVisual
            {
                Radius = surface.Radius,
                BorderColor = theme.Colors.Border,
                BorderWidth = 1f,
            }.WithFill(UixColor.Transparent);
            using var image = new ImageSurface(Format.Argb32, width, height);
            using var ctx = new Context(image);
            ModsPaint.Fill(ctx, border, 0, 0, width, height);
            api.Gui.LoadOrUpdateCairoTexture(image, true, ref texture);
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(PopupPart, ex);
            return true;
        }
    }
}
