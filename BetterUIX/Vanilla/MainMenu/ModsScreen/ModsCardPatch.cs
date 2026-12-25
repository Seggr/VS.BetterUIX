using System;
using System.Collections.Generic;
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
using Vintagestory.Client;
using Vintagestory.Client.NoObf;
using Vintagestory.Common;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// The mod cards of BetterMods' Mods screen, repainted by BetterUIX (FEAT-0063). Paint only: the cell's bounds, BetterMods' card
/// zones, its button / version / switch hit tests and every delegate stay as BetterMods made them.
/// <list type="bullet">
/// <item><c>GuiScreenMods.createCellElem</c> POSTFIX after <c>bettermods</c>: marks the cell as one of the restyled screen's (BetterMods'
/// in-game profile dialog reuses <see cref="GuiElementModCell"/> and stays untouched). Clicks stay BetterMods' / vanilla's.</item>
/// <item><c>GuiElementModCell.Compose</c> POSTFIX after <c>bettermods</c> (never a prefix-skip or transpiler: BetterMods transpiles
/// it): the cell texture is baked again - BetterMods' own card drawing (<c>ModIconGate.DrawTitle / DrawDetail / DrawIcon</c>, so its
/// elision, version slot, update marker and status line stay exact) onto a layer that is composited without the button and version
/// trigger rects, which BetterUIX paints in their place (<c>mods.cardbutton*</c>, <c>mods.card.version</c>), plus the one-line authors +
/// description of a healthy card. Without the BetterUIX runtime the card surface, icon well and switch box are baked too
/// (<c>mods.card</c> / <c>.error</c>, <c>mods.card.icon</c>, <c>checkbox</c>) and the vanilla hover / on overlays get the theme.</item>
/// <item><c>GuiElementModCell.OnRenderInteractiveElements</c> PREFIX (never skips) / POSTFIX: with the runtime, the card surface
/// (<c>mods.card</c> / <c>.off</c> / <c>.error</c>, hover animated) and the opaque icon well (<c>mods.card.icon</c>) are drawn under the
/// texture and the BetterUIX switch (animated, <see cref="UixModCardLayout.SwitchScale"/> of its base size, right-aligned) over the
/// on/off column, a switched-off card's content dimmed to <see cref="UixModsScreenStyles.OffContentAlpha"/>. A theme switch or a runtime
/// (un)availability change re-bakes the card.</item>
/// </list>
/// </summary>
internal static partial class ModsCardPatch
{
    public const string Part = "card restyle";

    private static ConditionalWeakTable<GuiElementModCell, CellPaint> paints = new();
    private static AccessTools.FieldRef<GuiElementModCell, LoadedTexture>? cellTexture;
    private static AccessTools.FieldRef<GuiElementModCell, IAsset>? warningIcon;
    private static AccessTools.FieldRef<GuiElementModCell, int>? leftHighlight;
    private static AccessTools.FieldRef<GuiElementModCell, int>? rightHighlight;
    private static AccessTools.FieldRef<GuiElementModCell, int>? switchOn;
    private static AccessTools.FieldRef<GuiElement, ICoreClientAPI>? elementApi;
    private static Action<GuiElementModCell>? composeCell;

    /// <summary>Per-cell paint state.</summary>
    private sealed class CellPaint
    {
        public bool Painted;
        public bool Runtime;
        public int Version = -1;

        /// <summary>Drawn at least once: from then on hovers and the switch move, before that they start where they belong.</summary>
        public bool Started;

        public AnimatedValue<float> Switch { get; } = AnimatedValue.Float(0f);
        public AnimatedValue<float> Hover { get; } = AnimatedValue.Float(0f);
        public AnimatedValue<float> SwitchHover { get; } = AnimatedValue.Float(0f);

        /// <summary>Drawn as a mod manager row (<see cref="ModManagerLayout.RowMode"/>) rather than a BetterMods card.</summary>
        public bool Row;

        /// <summary>The row's parts (cell-local, outer origin, unscaled) as last painted.</summary>
        public UixModRowParts? Parts;

        /// <summary>The row's overflow menu actions (BetterMods' framed card buttons, menu order).</summary>
        public IReadOnlyList<ModsCardButton> Menu = Array.Empty<ModsCardButton>();

        /// <summary>The version trigger (cell-local, unscaled) and whether it opens BetterMods' version picker.</summary>
        public UixRect VersionRect;

        public bool Picker;

        public AnimatedValue<float> MenuHover { get; } = AnimatedValue.Float(0f);
        public AnimatedValue<float> VersionHover { get; } = AnimatedValue.Float(0f);

        /// <summary>The cut texts of the last paint (cell-local render px); rects only, the tooltip is the screen's shared one (TY-06).</summary>
        public ModsTextTips Tips { get; } = new();

        /// <summary>BetterMods' icon card buttons as last painted (card or row), for their hover fill, row clicks and tooltip routing.</summary>
        public List<IconButtonPaint> Icons { get; } = new();
    }

    /// <summary>One painted icon button: its rect (cell-local, outer origin, unscaled), BetterMods' button and its hover animation.</summary>
    private sealed class IconButtonPaint
    {
        public IconButtonPaint(UixRect rect, ModsCardButton button)
        {
            Rect = rect;
            Button = button;
        }

        public UixRect Rect { get; }
        public ModsCardButton Button { get; }
        public AnimatedValue<float> Hover { get; } = AnimatedValue.Float(0f);
    }

    /// <summary>True when BetterUIX painted <paramref name="cell"/> this frame (its restyled card or a mod manager row).</summary>
    internal static bool PaintsCell(GuiElementModCell? cell)
        => cell is not null && paints.TryGetValue(cell, out CellPaint? paint) && paint.Painted && ModsScreenState.Active(Part);

    /// <summary>True when (<paramref name="mouseX"/>, <paramref name="mouseY"/>) is over one of the icon buttons BetterUIX painted on <paramref name="cell"/>.</summary>
    internal static bool OverIconButton(GuiElementModCell? cell, int mouseX, int mouseY)
    {
        if (cell is null || !PaintsCell(cell) || !paints.TryGetValue(cell, out CellPaint? paint) || paint.Icons.Count == 0)
        {
            return false;
        }
        double s = ModsPaint.Scale;
        double x = (mouseX - cell.Bounds.absX) / s;
        double y = (mouseY - cell.Bounds.absY) / s;
        foreach (IconButtonPaint icon in paint.Icons)
        {
            UixRect r = icon.Rect;
            if (r.Width > 0 && x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The element's client API (BetterUIX reads it from vanilla's private field).</summary>
    internal static ICoreClientAPI? Api(GuiElement element) => elementApi is null ? null : elementApi(element);

    /// <summary>Resolves the vanilla cell fields the restyle reads (false: a game build that does not match; nothing is patched).</summary>
    public static bool ResolveFields(ILogger logger)
    {
        try
        {
            cellTexture = AccessTools.FieldRefAccess<GuiElementModCell, LoadedTexture>("modcellTexture");
            warningIcon = AccessTools.FieldRefAccess<GuiElementModCell, IAsset>("warningIcon");
            leftHighlight = AccessTools.FieldRefAccess<GuiElementModCell, int>("leftHighlightTextureId");
            rightHighlight = AccessTools.FieldRefAccess<GuiElementModCell, int>("rightHighlightTextureId");
            switchOn = AccessTools.FieldRefAccess<GuiElementModCell, int>("switchOnTextureId");
            elementApi = AccessTools.FieldRefAccess<GuiElement, ICoreClientAPI>("api");
            composeCell = (AccessTools.DeclaredMethod(typeof(GuiElementModCell), "Compose", Type.EmptyTypes)
                ?? throw new MissingMethodException(nameof(GuiElementModCell), "Compose")).CreateDelegate<Action<GuiElementModCell>>();
            return true;
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Mods screen restyle: GuiElementModCell does not look like 1.22.7 ({0}); keeping BetterMods' cards.", ex.Message);
            return false;
        }
    }

    // ---------- createCellElem: mark ----------

    public static void CreateCellPostfix(IGuiElementCell __result)
    {
        if (!ModsScreenState.Active(Part) || __result is not GuiElementModCell cell || ModsScreenState.Bridge is null)
        {
            return;
        }
        try
        {
            ModsScreenState.Mark(cell);
            paints.GetValue(cell, _ => new CellPaint());
            if (ModManagerLayout.Manager is not null)
            {
                // Row clicks: the menu and version trigger of a row (BetterMods' card zones are not where a row draws them); BetterMods'
                // own left handler (card buttons, version zone) runs only for cards. Nothing reaches a row under the open row menu.
                Action<int>? left = cell.OnMouseDownOnCellLeft;
                cell.OnMouseDownOnCellLeft = index => OnRowLeft(cell, index, left);
                if (cell.OnMouseDownOnCellRight is { } right)
                {
                    cell.OnMouseDownOnCellRight = index =>
                    {
                        if (!ModManagerLayout.RowMode || !ModManagerLayout.MenuCoversRows)
                        {
                            right(index);
                        }
                    };
                }
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    // ---------- Compose: re-bake ----------

    public static void ComposePostfix(GuiElementModCell __instance)
    {
        if (!paints.TryGetValue(__instance, out CellPaint? paint))
        {
            return;
        }
        paint.Painted = false;
        // BetterMods' native layout draws its own compact rows: no card art over them.
        if (!ModsScreenState.Active(Part) || ModsScreenState.Bridge is not { } bridge || !bridge.CardsEnabled || BetterModsNativeLayout.Active)
        {
            return;
        }
        try
        {
            Paint(__instance, paint, bridge);
        }
        catch (Exception ex)
        {
            paint.Painted = false;
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>Paints the cell as a row (mod manager layout) or as a card.</summary>
    private static void Paint(GuiElementModCell cell, CellPaint paint, BetterModsBridge bridge)
    {
        if (ModManagerLayout.RowMode && ModsScreenState.Active(ModManagerLayout.Part) && MainMenuUi.TryGetRuntime(elementApi!(cell), out UixRuntime? rt))
        {
            RepaintRow(cell, paint, bridge, rt);
            return;
        }
        paint.Row = false;
        Repaint(cell, paint, bridge);
    }

    private static void Repaint(GuiElementModCell cell, CellPaint paint, BetterModsBridge bridge)
    {
        paint.Tips.Clear();
        paint.Icons.Clear();
        ICoreClientAPI capi = elementApi!(cell);
        int version = MainMenuUi.Version;
        bool runtime = MainMenuUi.TryGetRuntime(capi, out UixRuntime? rt);
        UixTheme theme = rt?.Theme ?? MainMenuUi.Theme;
        ElementBounds b = cell.Bounds;
        b.CalcWorldBounds();
        int w = b.OuterWidthInt;
        int h = b.OuterHeightInt;
        if (w <= 0 || h <= 0)
        {
            return;
        }
        double s = ModsPaint.Scale;
        ModCellEntry entry = cell.cell;
        ModContainer? mod = entry?.Mod;
        bool failed = mod?.Info is null || mod.Error.HasValue;
        bool hasIcon = mod?.Icon is not null;
        UixStateStyles card = UixStyleRegistry.Resolve(failed ? UixModsScreenStyles.CardErrorClass : UixModsScreenStyles.CardClass, theme);
        UixRect icon = UixModCardLayout.Icon(b.absPaddingX, b.absPaddingY, s);
        double box = UixModCardLayout.SwitchBox * s;
        double boxX = b.absPaddingX + b.InnerWidth - box - 4 * s;
        double boxY = 2 * b.absPaddingY;

        using var surface = new ImageSurface(Format.Argb32, w, h);
        using var ctx = new Context(surface);
        if (!runtime)
        {
            ModsPaint.Fill(ctx, card.Normal, 0, 0, w, h);
            if (hasIcon)
            {
                ModsPaint.Fill(ctx, UixStyleRegistry.Resolve(UixModsScreenStyles.CardIconClass, theme).Normal, icon.X, icon.Y, icon.Width, icon.Height);
            }
            ModsPaint.Fill(ctx, UixStyleRegistry.Resolve(UixFormStyles.CheckboxClass, theme).Normal, boxX, boxY, box, box);
        }
        if (hasIcon)
        {
            bridge.DrawIcon(surface, mod!.Icon, (int)icon.X, (int)icon.Y, (int)icon.Width, (int)icon.Height);
        }

        // BetterMods' own card drawing (title, version slot, note, update marker, buttons, status line) on a layer.
        using var layer = new ImageSurface(Format.Argb32, w, h);
        using (var layerCtx = new Context(layer))
        {
            CairoFont title = ModsPaint.Font(theme, theme.Typography.Sizes.Base, theme.Typography.HeadingWeight, card.Normal.TextColor);
            bridge.DrawTitle(cell, layerCtx, title, entry?.Title ?? "");
            // TY-04: the theme face at the entry's size and colour (vanilla / BetterMods choose those).
            CairoFont source = entry?.DetailTextFont ?? CairoFont.WhiteSmallText();
            CairoFont detail = ModsPaint.Font(theme, (float)source.UnscaledFontsize, theme.Typography.BodyWeight, UixColor.White);
            if (source.Color is { Length: 4 } sourceColor)
            {
                detail.Color = (double[])sourceColor.Clone();
            }
            bridge.DrawDetail(cell, layerCtx, detail, entry?.DetailText ?? "");
        }
        IReadOnlyList<ModsPlacedButton> placed = bridge.PlacedButtons(cell, out double rowTop, out double rowHeight);
        bool hasZone = bridge.TryGetVersionZone(cell, out double zx, out double zy, out double zw, out double zh);
        zx -= b.absX;
        zy -= b.absY;

        ctx.Save();
        ctx.NewPath();
        ctx.Rectangle(0, 0, w, h);
        foreach (ModsPlacedButton p in placed)
        {
            ctx.Rectangle(p.X, rowTop, p.Width, rowHeight);
        }
        if (hasZone)
        {
            ctx.Rectangle(zx, zy, zw, zh);
        }
        ctx.FillRule = FillRule.EvenOdd;
        ctx.Clip();
        ctx.SetSourceSurface(layer, 0, 0);
        ctx.Paint();
        ctx.Restore();

        // The one-line authors + description of a healthy card (BetterMods leaves the middle line empty for it).
        if (!failed && UixModCardLayout.FirstLine(entry?.DetailText).Length == 0)
        {
            string line = UixModCardLayout.MiddleLine(mod!.Info.Authors, mod.Info.Description);
            CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight, theme.Colors.TextMuted);
            double x = UixModCardLayout.TextIndent(b.absPaddingX, hasIcon, s);
            double right = UixModCardLayout.ContentRight(b.absPaddingX, b.InnerWidth, s);
            double cy = UixModCardLayout.MiddleCentre(b.absPaddingY, b.OuterHeight, rowTop >= 0 ? rowTop : null, s);
            string shownLine = ModsPaint.Elide(line, font, right - x, out bool lineCut);
            ModsPaint.Line(ctx, font, shownLine, x, cy);
            if (lineCut)
            {
                paint.Tips.AddLine(font, shownLine, x, cy, line);
            }
        }

        foreach (ModsPlacedButton p in placed)
        {
            if (p.Button.Icon is { } look && ModsScreenState.Active(BetterModsIconButtons.Part))
            {
                // An icon button (BetterMods' own rect, its hit test): the glyph only, its frame per frame UNDER it (RenderIconHovers);
                // without the runtime the resting frame is baked under the glyph instead.
                if (!runtime)
                {
                    ModsPaint.Fill(ctx, UixStyleRegistry.Resolve(look.ClassName, theme).Normal, p.X, rowTop, p.Width, rowHeight);
                }
                BetterModsIconButtons.DrawGlyph(ctx, theme, look, ModsPaint.Rect(p.X, rowTop, p.Width, rowHeight), (float)s);
                paint.Icons.Add(new IconButtonPaint(ModsPaint.Rect(p.X / s, rowTop / s, p.Width / s, rowHeight / s), p.Button));
            }
            else
            {
                DrawCardButton(ctx, theme, p.Button, p.Text, p.X, rowTop, p.Width, rowHeight, UixInteractionState.Normal, tips: paint.Tips);
            }
            if (p.Button.Tooltip is { } tip && BetterModsIconButtons.OwnsButtonTooltips)
            {
                paint.Tips.Add(p.X, rowTop, p.Width, rowHeight, tip);
            }
        }

        if (hasZone)
        {
            UixVisual v = UixStyleRegistry.Resolve(UixModsScreenStyles.CardVersionClass, theme).Normal;
            ModsPaint.Fill(ctx, v, zx, zy, zw, zh);
            CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight, v.TextColor);
            double arrow = UixModCardLayout.TriggerArrowColumn * s;
            double pad = UixModCardLayout.TriggerPadX * s;
            string versionText = entry?.RightTopText ?? "";
            string shownVersion = ModsPaint.Elide(versionText, font, zw - pad - arrow, out bool versionCut);
            ModsPaint.Line(ctx, font, shownVersion, zx + pad, zy + zh / 2);
            if (versionCut)
            {
                paint.Tips.AddLine(font, shownVersion, zx + pad, zy + zh / 2, versionText);
            }
            ModsPaint.Chevron(ctx, zx + zw - pad - 4.5 * s, zy + zh / 2, 9 * s, theme.Colors.TextMuted);
        }

        if (warningIcon!(cell) is { } warning)
        {
            capi.Gui.DrawSvg(warning, surface, (int)(boxX - 3 * s), (int)(boxY + 35 * s), (int)(30 * s), (int)(30 * s), null);
        }

        capi.Gui.LoadOrUpdateCairoTexture(surface, true, ref cellTexture!(cell));
        if (runtime)
        {
            ModsPaint.UploadBlank(capi, ref leftHighlight!(cell));
            ModsPaint.UploadBlank(capi, ref rightHighlight!(cell));
            ModsPaint.UploadBlank(capi, ref switchOn!(cell));
        }
        else
        {
            BakeFallbackOverlays(capi, cell, theme, w, h);
        }
        paint.Painted = true;
        paint.Runtime = runtime;
        paint.Version = version;
    }

    /// <summary>
    /// Without the runtime: vanilla's hover halves (also its "off" dim, both halves) in the theme background, and its "on" square in
    /// the primary colour (drawn by vanilla inside the switch box).
    /// </summary>
    private static void BakeFallbackOverlays(ICoreClientAPI capi, GuiElementModCell cell, UixTheme theme, int w, int h)
    {
        double s = ModsPaint.Scale;
        double split = UixModCardLayout.ClickSplit(cell.Bounds.InnerWidth, s);
        UixColor dim = theme.Colors.Background.WithAlpha(1f - UixModsScreenStyles.OffContentAlpha);
        foreach (bool left in new[] { true, false })
        {
            using var surface = new ImageSurface(Format.Argb32, w, h);
            using var ctx = new Context(surface);
            ctx.SetSourceRGBA(dim.R, dim.G, dim.B, dim.A * 0.5);
            if (left)
            {
                ctx.Rectangle(0, 0, split, h);
            }
            else
            {
                ctx.Rectangle(split, 0, w - split, h);
            }
            ctx.Fill();
            if (left)
            {
                ModsPaint.Upload(capi, surface, ref leftHighlight!(cell));
            }
            else
            {
                ModsPaint.Upload(capi, surface, ref rightHighlight!(cell));
            }
        }
        int on = Math.Max(2, (int)(17 * s));
        using (var surface = new ImageSurface(Format.Argb32, on, on))
        using (var ctx = new Context(surface))
        {
            UixVisual check = UixStyleRegistry.Resolve(UixFormStyles.CheckboxCheckedClass, theme).Normal;
            ModsPaint.Fill(ctx, check, 0, 0, on, on);
            ModsPaint.Upload(capi, surface, ref switchOn!(cell));
        }
    }

    /// <summary>
    /// One card button: framed buttons by style class, bare labels in their tone colour. A cut label is recorded in
    /// <paramref name="tips"/> (drawn text rect, full text) when given.
    /// </summary>
    internal static void DrawCardButton(Context ctx, UixTheme theme, ModsCardButton button, string text, double x, double y, double w, double h,
        UixInteractionState state, bool centreLabels = false, ModsTextTips? tips = null)
    {
        double s = ModsPaint.Scale;
        if (button.IsFramed)
        {
            string cls = button.Kind switch
            {
                ModsCardButtonKind.WarningButton => UixModsScreenStyles.CardButtonWarningClass,
                ModsCardButtonKind.DisabledButton => UixModsScreenStyles.CardButtonDisabledClass,
                _ => UixModsScreenStyles.CardButtonClass,
            };
            UixVisual v = UixStyleRegistry.Resolve(cls, theme).Resolve(state);
            ModsPaint.Fill(ctx, v, x, y, w, h);
            UixColor color = v.TextColor.MultiplyAlpha(Math.Clamp(v.Opacity, 0f, 1f));
            CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.ButtonWeight, color);
            string label = ModsPaint.Elide(text, font, w - 2 * UixModCardLayout.ButtonPadX * s, out bool cut);
            ModsPaint.LineCentred(ctx, font, label, x, y, w, h);
            if (cut)
            {
                tips?.AddLine(font, label, x + Math.Max(0, (w - ModsPaint.Width(font, label)) / 2), y + h / 2, text);
            }
            return;
        }
        UixModsTone tone = button.Kind == ModsCardButtonKind.Info ? UixModsTone.Success : UixModsTone.Warning;
        CairoFont labelFont = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.ButtonWeight, UixModsScreenStyles.ToneText(theme, tone));
        string bare = ModsPaint.Elide(text, labelFont, w, out bool bareCut);
        double tw = ModsPaint.Width(labelFont, bare);
        double bareX = centreLabels ? x + (w - tw) / 2 : x + w - tw;
        ModsPaint.Line(ctx, labelFont, bare, bareX, y + h / 2);
        if (bareCut)
        {
            tips?.AddLine(labelFont, bare, bareX, y + h / 2, text);
        }
    }

    // ---------- per frame ----------

    /// <summary>
    /// The game composes a cell in its first render, which is after <see cref="RenderPrefix"/>. A cell without a texture is composed here,
    /// so that its first frame already has everything that lies under the texture.
    /// </summary>
    private static bool ComposeFirst(GuiElementModCell cell, CellPaint paint)
    {
        if (cellTexture!(cell) is not { TextureId: 0 })
        {
            return false;
        }
        try
        {
            composeCell!(cell);
        }
        catch (Exception)
        {
            return false; // the game composes it itself now, with the same outcome
        }
        return paint.Painted;
    }

    /// <summary>Moves a hover animation on by one frame; its progress from 0 to 1. In a cell's first frame it starts at its end.</summary>
    private static float Animate(CellPaint paint, AnimatedValue<float> value, bool on, UixMotion motion, float dt)
    {
        if (!paint.Started)
        {
            value.SnapTo(on ? 1f : 0f);
        }
        value.AnimateTo(on ? 1f : 0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        value.Update(dt);
        return Math.Clamp(value.Value, 0f, 1f);
    }

    public static void RenderPrefix(GuiElementModCell __instance, ICoreClientAPI __0, float __1)
    {
        if (!paints.TryGetValue(__instance, out CellPaint? paint))
        {
            return;
        }
        if (!ModsScreenState.Active(Part) || ModsScreenState.Bridge is not { } bridge || (!paint.Painted && !ComposeFirst(__instance, paint)))
        {
            return;
        }
        if (BetterModsNativeLayout.Active)
        {
            // Painted for a build before BetterMods switched to its native layout: drop the card art; vanilla re-composes the cell
            // (BetterMods' compact row) because its texture is gone.
            paint.Painted = false;
            DropTexture(__instance);
            return;
        }
        try
        {
            if (paint.Version != MainMenuUi.Version || paint.Row != (ModManagerLayout.RowMode && ModsScreenState.Active(ModManagerLayout.Part)))
            {
                Paint(__instance, paint, bridge);
            }
            if (!paint.Runtime || !MainMenuUi.TryGetRuntime(__0, out UixRuntime? rt))
            {
                return;
            }
            UixTheme theme = rt.Theme;
            ElementBounds b = __instance.Bounds;
            ModContainer? mod = __instance.cell?.Mod;
            bool failed = mod?.Info is null || mod.Error.HasValue;
            int mx = __0.Input.MouseX;
            int my = __0.Input.MouseY;
            bool hovered = b.PointInside(mx, my) && !(ModsScreenState.Screen is { } screen && bridge.PopupOpen(screen));
            string cls = failed ? UixModsScreenStyles.CardErrorClass
                : __instance.On ? UixModsScreenStyles.CardClass : UixModsScreenStyles.CardOffClass;
            UixStateStyles styles = UixStyleRegistry.Resolve(cls, theme);
            UixVisual v = UixVisual.Lerp(styles.Normal, styles.Hover, Animate(paint, paint.Hover, hovered, theme.Motion, __1));
            float scale = (float)ModsPaint.Scale;
            rt.Shapes.Draw(v.ToShapeStyle(ModsPaint.Rect((int)b.absX, (int)b.absY, b.OuterWidth, b.OuterHeight), theme, scale), UixZ.Base);
            if (paint.Row && paint.Parts is { } parts)
            {
                RenderRowUnder(__instance, paint, parts, rt, __1);
            }
            else if (mod?.Icon is not null)
            {
                UixRect icon = UixModCardLayout.Icon(b.absPaddingX, b.absPaddingY, scale);
                UixVisual well = UixStyleRegistry.Resolve(UixModsScreenStyles.CardIconClass, theme).Normal;
                rt.Shapes.Draw(well.ToShapeStyle(ModsPaint.Rect((int)b.absX + icon.X, (int)b.absY + icon.Y, icon.Width, icon.Height), theme, scale), UixZ.Base);
            }
            RenderIconHovers(__instance, paint, rt, hovered, __1);
        }
        catch (Exception ex)
        {
            Unpaint(__instance, paint, ex);
        }
    }

    public static void RenderPostfix(GuiElementModCell __instance, ICoreClientAPI __0, float __1)
    {
        if (!paints.TryGetValue(__instance, out CellPaint? paint) || !paint.Painted || !ModsScreenState.Active(Part))
        {
            return;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            double s = ModsPaint.Scale;
            if (!paint.Runtime || !MainMenuUi.TryGetRuntime(__0, out UixRuntime? rt))
            {
                return;
            }
            UixTheme theme = rt.Theme;
            UixMotion motion = theme.Motion;
            System.Func<float, float> easing = UixEasing.Resolve(motion.EasingStandard);
            ModContainer? mod = __instance.cell?.Mod;
            bool failed = mod?.Info is null || mod.Error.HasValue;
            double split = UixModCardLayout.ClickSplit(b.InnerWidth, s);
            // Full text of the cut names / labels on hover (TY-06), drawn at the tooltip depth.
            paint.Tips.Render(__0, rt, (int)b.absX, (int)b.absY, TipsAllowed(__instance, __0), __1);
            if (!__instance.On && !failed)
            {
                // CL-03: the veil is the mods.card.dim class (style documents apply).
                UixVisual dim = UixStyleRegistry.Resolve(UixModsScreenStyles.CardDimClass, theme).Normal;
                // SC-03: the inset scales with the GUI scale and is whole device px (R1, R2); the card's own origin stays vanilla's
                // (int)absX / (int)absY (vanilla blits the cell's textures there).
                UixRect dimRect = UixModCardLayout.DimRect((int)b.absX, (int)b.absY, (float)b.OuterWidth, (float)b.OuterHeight, (float)split, s);
                rt.Shapes.Draw(dim.ToShapeStyle(dimRect, theme, (float)s), UixZ.Base);
            }

            float target = __instance.On ? 1f : 0f;
            if (!paint.Started)
            {
                paint.Switch.SnapTo(target);
            }
            paint.Switch.AnimateTo(target, motion.Seconds(UixDuration.Normal), easing);
            paint.Switch.Update(__1);
            bool enabled = __instance.OnMouseDownOnCellRight is not null;
            Vintagestory.API.MathTools.Vec2d? local = b.PositionInside(__0.Input.MouseX, __0.Input.MouseY);
            float over = Animate(paint, paint.SwitchHover, enabled && local is not null && local.X > split, motion, __1);
            UixRect square = paint.Row && paint.Parts is { } rowParts
                ? RowSwitchSquare(rowParts, s)
                : UixModCardLayout.Switch(b.absPaddingX, b.absPaddingY, b.InnerWidth, s);
            if (paint.Row && paint.Parts is { } overParts)
            {
                RenderRowOver(__instance, paint, overParts, rt, __1);
            }
            paint.Started = true;
            UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute((float)((int)b.absX + square.X), (float)((int)b.absY + square.Y), square.Width, 0f);
            if (g.Unit <= 0f)
            {
                return;
            }
            float p = Math.Clamp(paint.Switch.Value, 0f, 1f);
            rt.Shapes.Draw(UixLegacyStyles.SwitchTrack(theme, p, over, enabled).ToShapeStyle(g.Track, theme, g.Unit), UixZ.Base);
            rt.Shapes.Draw(UixLegacyStyles.SwitchThumb(theme, p, enabled).ToShapeStyle(UixLegacySwitchLayout.Thumb(g, p), theme, g.Unit), UixZ.Base);
        }
        catch (Exception ex)
        {
            Unpaint(__instance, paint, ex);
        }
    }

    /// <summary>
    /// Per frame, under the cell texture (so under the glyph): each painted icon button's frame (<c>mods.cardbutton.icon</c> /
    /// <c>.off</c>), Normal blended to Hover by its hover animation (like the row's "more" button). Hover needs the cell hovered (no popup
    /// / row menu over it) and a clickable button.
    /// </summary>
    private static void RenderIconHovers(GuiElementModCell cell, CellPaint paint, UixRuntime rt, bool cellHovered, float dt)
    {
        if (paint.Icons.Count == 0)
        {
            return;
        }
        UixTheme theme = rt.Theme;
        float s = (float)ModsPaint.Scale;
        ICoreClientAPI api = elementApi!(cell);
        float ox = (int)cell.Bounds.absX;
        float oy = (int)cell.Bounds.absY;
        foreach (IconButtonPaint icon in paint.Icons)
        {
            bool hot = cellHovered && icon.Button.Clickable && !ModManagerLayout.MenuCoversRows && Over(cell, icon.Rect, api);
            UixStateStyles styles = UixStyleRegistry.Resolve(icon.Button.Icon?.ClassName ?? UixModsScreenStyles.CardButtonIconClass, theme);
            UixVisual v = UixVisual.Lerp(styles.Normal, styles.Hover, Animate(paint, icon.Hover, hot, theme.Motion, dt));
            rt.Shapes.Draw(v.ToShapeStyle(Scaled(icon.Rect, ox, oy, s), theme, s), UixZ.Base);
        }
    }

    /// <summary>
    /// Whether the pointer may show a cell's text tooltips: over the cell and inside the list's real clip (the screen's
    /// <c>clippingBounds</c>, <see cref="ModsScreenPatch.ListClip"/>; unknown clip = no tips), no popup / row menu over it, and
    /// BetterMods' own card tooltip not showing for that cell (<see cref="BetterModsBridge.CardTooltipShowing"/>; when its visibility
    /// cannot be read, our tips stay off on every card that has BetterMods hover text, where BetterMods may show its tooltip).
    /// </summary>
    private static bool TipsAllowed(GuiElementModCell cell, ICoreClientAPI api)
    {
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        if (!cell.Bounds.PointInside(mx, my) || ModManagerLayout.MenuCoversRows)
        {
            return false;
        }
        if (ModsScreenState.Screen is not { } screen || ModsScreenPatch.ListClip(screen) is not { } clip || !clip.PointInside(mx, my))
        {
            return false;
        }
        if (ModsScreenState.Bridge is not { } bridge || bridge.PopupOpen(screen))
        {
            return false;
        }
        bool? theirs = bridge.CardTooltipShowing(screen);
        return theirs is null ? string.IsNullOrEmpty(cell.cell?.HoverText) : !theirs.Value;
    }

    /// <summary>A failure while drawing: the part goes off and the cell is rebuilt as BetterMods draws it.</summary>
    private static void Unpaint(GuiElementModCell cell, CellPaint paint, Exception ex)
    {
        paint.Painted = false;
        ModsScreenState.Fail(Part, ex);
        DropTexture(cell);
    }

    /// <summary>Disposes the cell's baked texture so vanilla re-composes it on its next render (texture id 0).</summary>
    private static void DropTexture(GuiElementModCell cell)
    {
        try
        {
            if (cellTexture is { } texture)
            {
                texture(cell)?.Dispose();
            }
        }
        catch (Exception)
        {
            // Vanilla re-composes when the texture id is 0; nothing else to do.
        }
    }

    /// <summary>Drops the per-cell state.</summary>
    public static void Reset()
    {
        paints = new ConditionalWeakTable<GuiElementModCell, CellPaint>();
        ModsTooltipHost.Reset();
    }
}
