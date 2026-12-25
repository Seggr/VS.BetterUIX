using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BetterUIX.Compat;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla;

/// <summary>
/// The in-game mod browser: its texts, its buttons (Queue install is the primary one) and the rows of the list. A row's content is baked by
/// BetterMods into the window's static texture, where nothing can be drawn under it later. Its restyle bakes the content into a texture of
/// its own instead and draws the row's surface under it each frame, so that the pointer changes the surface and not the text. Nothing here
/// depends on where the detail view's parts are or which of them exist.
/// </summary>
internal static partial class BetterModsIngame
{
    private sealed class RowLook
    {
        public LoadedTexture? Content;
        public AnimatedValue<float> Hover { get; } = AnimatedValue.Float(0f);
    }

    private static readonly ConditionalWeakTable<GuiElement, RowLook> Rows = new();

    /// <summary>The rows that hold a texture: freed when the window composes again and at the end of the session.</summary>
    private static readonly List<RowLook> BakedRows = new();

    private static string? browserComposer;
    private static string? browserTitleKey;
    private static string? installKey;

    /// <summary>Optional: the key of the list's status line, and that line in the window composed last.</summary>
    private static string? browserStatusKey;

    private static GuiElement? browserStatus;
    private static Type? rowType;
    private static AccessTools.FieldRef<object, CairoFont>[] rowFonts = Array.Empty<AccessTools.FieldRef<object, CairoFont>>();
    private static AccessTools.FieldRef<object, int>? rowLinkColor;
    private static AccessTools.FieldRef<object, System.Func<bool>>? rowSuppressHover;
    private static bool bakingRow;

    private static void ApplyBrowser(Patcher patcher)
    {
        browserComposer = BetterModsPatcher.Constant(TypeOf(UixBetterModsIngameContract.BrowserDialog), "ComposerName");
        Type ui = TypeOf(UixBetterModsPopupContract.ModDbBrowserUi);
        browserTitleKey = BetterModsPatcher.Constant(ui, "TitleKey");
        installKey = BetterModsPatcher.Constant(ui, "InstallKey");
        browserStatusKey = AccessTools.DeclaredField(ui, "StatusKey") is { IsStatic: true } status ? status.GetValue(null) as string : null;
        rowType = TypeOf(UixBetterModsPopupContract.ModRow);
        rowFonts = new[] { "titleFont", "metaFont", "sublineFont", "authorFont" }.Select(n => Field<CairoFont>(UixBetterModsPopupContract.ModRow, n)).ToArray();
        rowLinkColor = Field<int>(UixBetterModsPopupContract.ModRow, "authorLinkArgb");
        rowSuppressHover = Field<System.Func<bool>>(UixBetterModsPopupContract.ModRow, "suppressHover");

        patcher.Patch(ComposerCompose(), prefix: nameof(BrowserComposePrefix));
        patcher.Patch(Method(rowType, nameof(GuiElement.ComposeElements), ComposeArgs), prefix: nameof(RowComposePrefix));
        patcher.Patch(Method(rowType, nameof(GuiElement.RenderInteractiveElements), typeof(float)), prefix: nameof(RowRenderPrefix), finalizer: nameof(RowRenderFinalizer));
    }

    public static void BrowserComposePrefix(GuiComposer __instance)
        => Decorate(BrowserName, BrowserOn, __instance, browserComposer, static (composer, theme, undo) =>
        {
            FreeRows();
            Dictionary<string, GuiElement> statics = staticElements!(composer);
            Dictionary<string, GuiElement> interactive = interactiveElements!(composer);
            if (!statics.ContainsKey(browserTitleKey!) && !interactive.ContainsKey(browserTitleKey!))
            {
                return false;
            }
            Buttons(interactive, installKey, undo);
            browserStatus = browserStatusKey is null ? null : statics.GetValueOrDefault(browserStatusKey) ?? interactive.GetValueOrDefault(browserStatusKey);
            foreach (GuiElement element in statics.Values.Concat(interactive.Values))
            {
                if (element.GetType() == rowType)
                {
                    DecorateRow(element, theme, undo);
                }
                else
                {
                    Text(element, theme, undo);
                }
            }
            return true;
        });

    private static void DecorateRow(GuiElement row, UixTheme theme, ComposerUndo undo)
    {
        UixColor link = Look(UixBetterModsStyles.LinkClass, theme).TextColor;
        UixColor muted = theme.Colors.TextMuted;
        UixColor[] colors = { theme.Colors.Text, muted, muted, link };
        for (int i = 0; i < rowFonts.Length; i++)
        {
            CairoFont font = rowFonts[i](row);
            double[] before = font.Color;
            undo.Add(() => font.Color = before);
            font.Color = colors[i].ToDoubles();
        }
        int argb = rowLinkColor!(row);
        undo.Add(() => rowLinkColor(row) = argb);
        rowLinkColor(row) = UixBetterModsIngameLayout.Argb(link);
        Rows.GetValue(row, static _ => new RowLook());
    }

    private static bool RowApplies(GuiElement row, out RowLook look, out UixRuntime runtime)
    {
        look = null!;
        runtime = null!;
        if (!Rows.TryGetValue(row, out RowLook? found) || Session(BrowserName, BrowserOn, elementApi!(row)) is not { } rt)
        {
            return false;
        }
        look = found;
        runtime = rt;
        return true;
    }

    /// <summary>
    /// <c>GuiElementModRow.ComposeElements</c> PREFIX: runs the same method (with every patch on it) into the row's own texture and skips
    /// the static one. BetterMods records there where the author's name can be clicked; that is relative to the row, so it stays right.
    /// </summary>
    public static bool RowComposePrefix(GuiElement __instance)
    {
        if (bakingRow || !RowApplies(__instance, out RowLook look, out UixRuntime rt))
        {
            return true;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            UixTheme theme = rt.Theme;
            LoadedTexture content = look.Content ?? new LoadedTexture(elementApi!(__instance));
            using (var surface = new ImageSurface(Format.Argb32, Math.Max(1, b.OuterWidthInt), Math.Max(1, b.OuterHeightInt)))
            {
                using (var ctx = new Context(surface))
                {
                    bakingRow = true;
                    ctx.Save();
                    ctx.Translate(-b.drawX, -b.drawY);
                    __instance.ComposeElements(ctx, surface);
                    ctx.Restore();
                    double pad = GuiElement.scaled(UixBetterModsBrowserLayout.RowPad);
                    double box = GuiElement.scaled(UixBetterModsBrowserLayout.LogoBox);
                    ModsPaint.Fill(ctx, Look(UixBetterModsStyles.BrowseLogoClass, theme), pad - 1, pad - 1, box + 2, box + 2);
                }
                TextureUpload.Upload(elementApi!(__instance), surface, ref content);
            }
            if (look.Content is null)
            {
                BakedRows.Add(look);
            }
            look.Content = content;
            return false;
        }
        catch (Exception ex)
        {
            Fail(BrowserName, ex);
            return true;
        }
        finally
        {
            bakingRow = false;
        }
    }

    /// <summary>
    /// <c>GuiElementModRow.RenderInteractiveElements</c> PREFIX (never skips): the row's surface and content; BetterMods then draws the
    /// logo and the line under a hovered author, but not its white wash over the whole row.
    /// </summary>
    public static void RowRenderPrefix(GuiElement __instance, float __0, ref bool ___hovering, out bool __state)
    {
        __state = false;
        if (!RowApplies(__instance, out RowLook look, out UixRuntime rt) || look.Content is not { TextureId: not 0 } content)
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            ElementBounds b = __instance.Bounds;
            bool hovered = ___hovering && __instance is not GuiElementControl { Enabled: false } && rowSuppressHover!(__instance)?.Invoke() != true;
            UixStateStyles row = UixStyleRegistry.Resolve(UixBetterModsStyles.BrowseRowClass, theme);
            UixVisual v = UixVisual.Lerp(row.Normal, row.Hover, Animate(look.Hover, hovered, theme, __0));
            float x = (int)b.renderX;
            float y = (int)b.renderY;
            double height = UixBetterModsIngameLayout.BrowseRowHeight(b.absY, b.OuterHeight, browserStatus?.Bounds.absY);
            Draw(rt, v, ModsPaint.Rect(x, y, b.OuterWidth, height), (float)ModsPaint.Scale);
            elementApi!(__instance).Render.Render2DTexturePremultipliedAlpha(content.TextureId, x, y, content.Width, content.Height);
            __state = ___hovering;
            ___hovering = false;
        }
        catch (Exception ex)
        {
            Fail(BrowserName, ex);
        }
    }

    /// <summary>Gives BetterMods its "pointer is over the row" back.</summary>
    public static void RowRenderFinalizer(ref bool ___hovering, bool __state)
    {
        if (__state)
        {
            ___hovering = true;
        }
    }

    private static void FreeRows()
    {
        foreach (RowLook row in BakedRows)
        {
            row.Content?.Dispose();
            row.Content = null;
        }
        BakedRows.Clear();
    }

    private static void ResetBrowser()
    {
        FreeRows();
        Rows.Clear();
        browserStatus = null;
    }
}
