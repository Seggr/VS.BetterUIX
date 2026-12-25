using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Compat;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.Client.NoObf;
using Vintagestory.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// The mods in Mod Profiles: BetterMods' compact rows (native layout) and its cards (classic). <c>GuiElementModCell</c> is also the main
/// menu's row, so only cells that <c>GuiDialogModProfiles.CreateModCell</c> made are painted here (<see cref="Cells"/>).
/// <list type="bullet">
/// <item><c>GuiElementModCell.Compose</c> POSTFIX: name, badges, lines, version, buttons into the cell's texture, at BetterMods' places
/// (its version zone and placed buttons; a compact row's parts have the same numbers as the main menu's rows,
/// <see cref="UixModRowLayout"/>). The surfaces under it are not in the texture.</item>
/// <item><c>OnRenderInteractiveElements</c> PREFIX (never skips) / POSTFIX: under the texture the row's surface, icon well and button
/// frames; over it the dimming of a mod that is off, the version picker's hover ring and the switch.</item>
/// </list>
/// Hover texts, hit tests and clicks stay BetterMods'.
/// </summary>
internal static partial class BetterModsIngame
{
    private sealed class CellLook
    {
        /// <summary>The texture holds our drawing (of theme version <see cref="Version"/>).</summary>
        public bool Painted;

        public int Version = -1;

        /// <summary>Drawn at least once: from then on hovers and the switch move, before that they start where they belong.</summary>
        public bool Shown;

        /// <summary>The parts of a compact row (unscaled, from the cell's outer corner); null: a classic card.</summary>
        public UixModRowParts? Row;

        /// <summary>The version picker (render px, from the cell's outer corner); no width: none.</summary>
        public UixRect Picker;

        /// <summary>The "more" button of a compact row; no width: none.</summary>
        public UixRect More;

        /// <summary>BetterMods' icon buttons and their style class.</summary>
        public readonly List<(UixRect Rect, string ClassName)> Icons = new();

        public AnimatedValue<float> Hover { get; } = AnimatedValue.Float(0f);
        public AnimatedValue<float> PickerHover { get; } = AnimatedValue.Float(0f);
        public AnimatedValue<float> MoreHover { get; } = AnimatedValue.Float(0f);
        public AnimatedValue<float> Switch { get; } = AnimatedValue.Float(0f);
        public AnimatedValue<float> SwitchHover { get; } = AnimatedValue.Float(0f);
    }

    private static readonly ConditionalWeakTable<GuiElementModCell, CellLook> Cells = new();

    private static BetterModsBridge? cellBridge;
    private static AccessTools.FieldRef<GuiElementModCell, LoadedTexture>? cellTexture;
    private static AccessTools.FieldRef<GuiElementModCell, IAsset>? cellWarningIcon;
    private static AccessTools.FieldRef<GuiElementModCell, int>? cellLeftHover;
    private static AccessTools.FieldRef<GuiElementModCell, int>? cellRightHover;
    private static AccessTools.FieldRef<GuiElementModCell, int>? cellSwitchOn;
    private static Action<GuiElementModCell>? composeCell;
    private static System.Func<ModCellEntry, bool>? isCompact;
    private static System.Func<ModCellEntry, bool>? hasUpdateMarker;
    private static System.Func<ModCellEntry, int>? iconButtonCount;
    private static MethodInfo? cellBadges;
    private static MethodInfo? cellMenuButtons;
    private static MethodInfo? cellVersionNote;

    private static void ApplyCells(Patcher patcher)
    {
        cellBridge = BetterModsBridge.TryCreate(VanillaUiHost.Current?.Logger ?? ModsScreenState.Logger, iconButtons: true)
            ?? throw new MissingMemberException("BetterMods' mod cards do not match the expected build");
        cellTexture = AccessTools.FieldRefAccess<GuiElementModCell, LoadedTexture>("modcellTexture");
        cellWarningIcon = AccessTools.FieldRefAccess<GuiElementModCell, IAsset>("warningIcon");
        cellLeftHover = AccessTools.FieldRefAccess<GuiElementModCell, int>("leftHighlightTextureId");
        cellRightHover = AccessTools.FieldRefAccess<GuiElementModCell, int>("rightHighlightTextureId");
        cellSwitchOn = AccessTools.FieldRefAccess<GuiElementModCell, int>("switchOnTextureId");
        isCompact = Method(UixBetterModsIngameContract.CellLayout, "IsCompact").CreateDelegate<System.Func<ModCellEntry, bool>>();
        cellBadges = Method(UixBetterModsIngameContract.CellLayout, "Badges");
        cellMenuButtons = Method(UixBetterModsIngameContract.Card, "MenuButtons");

        // Optional: later than BetterMods 1.2.9, or private helpers. Without them the row has no such mark.
        Type card = TypeOf(UixBetterModsIngameContract.Card);
        hasUpdateMarker = Optional<System.Func<ModCellEntry, bool>>(card, "HasUpdateMarker", typeof(ModCellEntry));
        iconButtonCount = Optional<System.Func<ModCellEntry, int>>(card, "CompactIconButtonCount", typeof(ModCellEntry));
        cellVersionNote = AccessTools.DeclaredMethod(TypeOf(UixBetterModsIngameContract.CellLayout), "TryGetVersionNote",
            new[] { typeof(GuiElementModCell), typeof(string).MakeByRefType(), typeof(CairoFont).MakeByRefType(), typeof(double).MakeByRefType() });

        patcher.Patch(Method(UixBetterModsIngameContract.ProfilesDialog, "CreateModCell"), postfix: nameof(CreateCellPostfix));
        MethodInfo compose = Method(typeof(GuiElementModCell), "Compose");
        patcher.Patch(compose, postfix: nameof(CellComposePostfix));
        composeCell = compose.CreateDelegate<Action<GuiElementModCell>>();
        patcher.Patch(Method(typeof(GuiElementModCell), nameof(GuiElementModCell.OnRenderInteractiveElements), typeof(ICoreClientAPI), typeof(float)),
            prefix: nameof(CellRenderPrefix), postfix: nameof(CellRenderPostfix));
    }

    private static T? Optional<T>(Type type, string name, params Type[] args)
        where T : Delegate
    {
        try
        {
            return AccessTools.DeclaredMethod(type, name, args)?.CreateDelegate<T>();
        }
        catch (ArgumentException)
        {
            return null; // another signature
        }
    }

    // ---------- bake ----------

    /// <summary><c>GuiDialogModProfiles.CreateModCell</c> POSTFIX: this cell is one of ours.</summary>
    public static void CreateCellPostfix(IGuiElementCell __result)
    {
        if (__result is GuiElementModCell cell)
        {
            Cells.GetValue(cell, static _ => new CellLook());
        }
    }

    public static void CellComposePostfix(GuiElementModCell __instance)
    {
        if (Cells.TryGetValue(__instance, out CellLook? look))
        {
            look.Painted = false;
            if (InProfiles(__instance) is { } rt)
            {
                TryPaint(__instance, look, rt.Theme);
            }
        }
    }

    private static void TryPaint(GuiElementModCell cell, CellLook look, UixTheme theme)
    {
        try
        {
            if (cellBridge is not { CardsEnabled: true } bridge)
            {
                return;
            }
            ElementBounds b = cell.Bounds;
            b.CalcWorldBounds();
            if (b.OuterWidthInt <= 0 || b.OuterHeightInt <= 0)
            {
                return;
            }
            ICoreClientAPI api = elementApi!(cell);
            look.Icons.Clear();
            look.Picker = default;
            look.More = default;
            look.Row = null;
            using (var surface = new ImageSurface(Format.Argb32, b.OuterWidthInt, b.OuterHeightInt))
            {
                using (var ctx = new Context(surface))
                {
                    if (isCompact!(cell.cell))
                    {
                        PaintRow(ctx, surface, cell, look, bridge, theme);
                    }
                    else
                    {
                        PaintCard(ctx, surface, cell, look, bridge, theme);
                    }
                }
                TextureUpload.Upload(api, surface, ref cellTexture!(cell));
            }
            ModsPaint.UploadBlank(api, ref cellLeftHover!(cell));
            ModsPaint.UploadBlank(api, ref cellRightHover!(cell));
            ModsPaint.UploadBlank(api, ref cellSwitchOn!(cell));
            look.Version = MainMenuUi.Version;
            look.Painted = true;
        }
        catch (Exception ex)
        {
            Unpaint(cell, look, ex);
        }
    }

    private static bool Failed(GuiElementModCell cell) => cell.cell?.Mod is not { Info: not null } mod || mod.Error.HasValue;

    /// <summary>A mod's badges as BetterMods words them, with our badge class.</summary>
    private static List<(string Text, UixBadgeVariant Variant)> Badges(ModCellEntry entry)
    {
        var badges = new List<(string, UixBadgeVariant)>();
        foreach (object? item in (IEnumerable)cellBadges!.Invoke(null, new object[] { entry })!)
        {
            if (item is ITuple { Length: >= 2 } badge && badge[0] is string { Length: > 0 } text)
            {
                badges.Add((text, UixBetterModsIngameLayout.BadgeOf(Convert.ToInt32(badge[1]))));
            }
        }
        return badges;
    }

    /// <summary>
    /// The name and, as far as they fit, the badges after it on the line <paramref name="centreY"/>. The name gives way down to a third of
    /// the width before a badge is left out.
    /// </summary>
    private static void PaintTitle(Context ctx, UixTheme theme, string name, float size, UixColor color, IReadOnlyList<(string Text, UixBadgeVariant Variant)> badges,
        double x, double width, double centreY)
    {
        double s = ModsPaint.Scale;
        CairoFont badgeFont = ModsPaint.Font(theme, UixBetterModsIngameLayout.BadgeSize, theme.Typography.HeadingWeight, UixColor.White);
        double gap = UixModRowLayout.BadgeGap * s;
        double[] widths = badges.Select(b => UixModRowLayout.BadgeWidth(ModsPaint.Width(badgeFont, b.Text) / s) * s).ToArray();
        CairoFont font = ModsPaint.Font(theme, size, theme.Typography.HeadingWeight, color);
        string shown = ModsPaint.Elide(name, font, Math.Max(width / 3, width - widths.Sum(w => w + gap)));
        ModsPaint.Line(ctx, font, shown, x, centreY);
        double left = x + ModsPaint.Width(font, shown) + gap;
        double height = UixModRowLayout.BadgeHeight * s;
        for (int i = 0; i < badges.Count && left + widths[i] <= x + width; i++)
        {
            UixVisual v = Look(UixFeedbackStyles.BadgeClass(badges[i].Variant), theme);
            ModsPaint.Fill(ctx, v, left, centreY - height / 2, widths[i], height);
            ModsPaint.LineCentred(ctx, ModsPaint.Font(theme, UixBetterModsIngameLayout.BadgeSize, theme.Typography.HeadingWeight, Ink(v)), badges[i].Text,
                left, centreY - height / 2, widths[i], height);
            left += widths[i] + gap;
        }
    }

    /// <summary>The version picker's box: label, chevron, and its rect for the hover ring.</summary>
    private static void PaintPicker(Context ctx, UixTheme theme, CellLook look, string label, UixRect box, double padX, double chevronColumn)
    {
        double s = ModsPaint.Scale;
        UixVisual v = Look(UixModsScreenStyles.CardVersionClass, theme);
        ModsPaint.Fill(ctx, v, box.X, box.Y, box.Width, box.Height);
        CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight, Ink(v));
        ModsPaint.Line(ctx, font, ModsPaint.Elide(label, font, box.Width - padX - chevronColumn), box.X + padX, box.CenterY);
        ModsPaint.Chevron(ctx, box.Right - padX - chevronColumn / 2 + 2 * s, box.CenterY, 8 * s, Look(UixModsScreenStyles.NoteClass, theme).TextColor);
        look.Picker = box;
    }

    private static UixRect PickerRect(BetterModsBridge bridge, GuiElementModCell cell)
        => bridge.TryGetVersionZone(cell, out double x, out double y, out double w, out double h)
            ? ModsPaint.Rect(x - cell.Bounds.absX, y - cell.Bounds.absY, w, h)
            : default;

    // ---------- compact row ----------

    private static void PaintRow(Context ctx, ImageSurface surface, GuiElementModCell cell, CellLook look, BetterModsBridge bridge, UixTheme theme)
    {
        double s = ModsPaint.Scale;
        ElementBounds b = cell.Bounds;
        ModCellEntry entry = cell.cell;
        bool failed = Failed(cell);
        int iconCount = iconButtonCount?.Invoke(entry) ?? 0;
        List<ModsCardButton> icons = iconCount == 0 ? new List<ModsCardButton>() : bridge.Buttons(entry).Where(x => x.IsIcon).Take(iconCount).ToList();
        UixModRowParts parts = UixModRowLayout.WithIconButtons(UixModRowLayout.Compute(b.OuterWidth / s, b.OuterHeight / s, b.absPaddingX / s), iconCount);
        look.Row = parts;

        if (entry.Mod?.Icon is { } picture)
        {
            UixRect icon = Px(parts.Icon, s);
            bridge.DrawIcon(surface, picture, (int)UixPixel.RoundHalfUp(icon.X), (int)UixPixel.RoundHalfUp(icon.Y), (int)icon.Width, (int)icon.Height);
        }

        UixVisual card = Look(failed ? UixModsScreenStyles.CardErrorClass : UixModsScreenStyles.CardClass, theme);
        double x = parts.Text.X * s;
        double width = parts.Text.Width * s;
        PaintTitle(ctx, theme, Name(entry), theme.Typography.Sizes.Base, card.TextColor, Badges(entry), x, width, parts.TitleCentreY * s);

        UixColor muted = Look(UixModsScreenStyles.NoteClass, theme).TextColor;
        string sub = failed ? UixModCardLayout.FirstLine(entry.DetailText) : UixModCardLayout.MiddleLine(entry.Mod!.Info.Authors, entry.Mod.Info.Description);
        CairoFont subFont = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight,
            failed ? UixModsScreenStyles.ToneText(theme, UixModsTone.Danger) : muted);
        ModsPaint.Line(ctx, subFont, ModsPaint.Elide(sub, subFont, width), x, parts.SubCentreY * s);

        if (((IEnumerable)cellMenuButtons!.Invoke(null, new object[] { entry })!).Cast<object>().Any())
        {
            look.More = Px(parts.Menu, s);
            UixColor dots = Ink(Look(UixModsScreenStyles.CardButtonIconClass, theme));
            ctx.SetSourceRGBA(dots.R, dots.G, dots.B, dots.A);
            for (int i = -1; i <= 1; i++)
            {
                ctx.NewSubPath();
                ctx.Arc(look.More.CenterX + 5 * i * s, look.More.CenterY, Math.Max(1, 1.6 * s), 0, 2 * Math.PI);
            }
            ctx.Fill();
        }
        for (int i = 0; i < icons.Count; i++)
        {
            PaintIconButton(ctx, theme, look, icons[i].Icon!.Value, Px(UixModRowLayout.IconButton(parts, i), s));
        }

        string version = (entry.RightTopText ?? "").Trim();
        if (version.Length == 0 || version == "--")
        {
            return;
        }
        string label = char.IsDigit(version[0]) ? "v" + version : version;
        if (PickerRect(bridge, cell) is { Width: > 0 } picker)
        {
            PaintPicker(ctx, theme, look, label, picker, UixModRowLayout.VersionPadX * s, UixModRowLayout.VersionChevronColumn * s);
            return;
        }
        CairoFont versionFont = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight, muted);
        string shown = ModsPaint.Elide(label, versionFont, (UixModRowLayout.VersionWidth - 2 * UixModRowLayout.VersionPadX) * s);
        ModsPaint.Line(ctx, versionFont, shown, (parts.Version.Right - UixModRowLayout.VersionPadX) * s - ModsPaint.Width(versionFont, shown), parts.Version.CenterY * s);
    }

    private static string Name(ModCellEntry entry)
        => entry.Mod?.Info?.Name is { } name && !string.IsNullOrWhiteSpace(name) ? name : UixModCardLayout.FirstLine(entry.Title);

    private static UixRect Px(UixRect r, double s) => ModsPaint.Rect(r.X * s, r.Y * s, r.Width * s, r.Height * s);

    private static void PaintIconButton(Context ctx, UixTheme theme, CellLook look, UixModCardIconLook icon, UixRect rect)
    {
        BetterModsIconButtons.DrawGlyph(ctx, theme, icon, rect, (float)ModsPaint.Scale);
        look.Icons.Add((rect, icon.ClassName));
    }

    // ---------- classic card ----------

    private static void PaintCard(Context ctx, ImageSurface surface, GuiElementModCell cell, CellLook look, BetterModsBridge bridge, UixTheme theme)
    {
        double s = ModsPaint.Scale;
        ElementBounds b = cell.Bounds;
        ModCellEntry entry = cell.cell;
        bool failed = Failed(cell);
        if (entry.Mod?.Icon is { } picture)
        {
            UixRect icon = UixModCardLayout.Icon(b.absPaddingX, b.absPaddingY, s);
            bridge.DrawIcon(surface, picture, (int)icon.X, (int)icon.Y, (int)icon.Width, (int)icon.Height);
        }

        // Top line, from its right end: version note, version, "update available", then the name in what is left.
        double centreY = UixModCardLayout.TopLineCentre(b.absPaddingY, s);
        double right = UixModCardLayout.ContentRight(b.absPaddingX, b.InnerWidth, s);
        UixColor muted = Look(UixModsScreenStyles.NoteClass, theme).TextColor;
        object?[] note = { cell, null, null, 0.0 };
        if (cellVersionNote?.Invoke(null, note) is true && note[1] is string noteText && note[2] is CairoFont noteLike)
        {
            double noteLeft = (double)note[3]!;
            CairoFont font = ModsPaint.Font(theme, (float)noteLike.UnscaledFontsize, theme.Typography.BodyWeight,
                UixBetterModsStyles.ToneColor(theme, UixBetterModsTone.Warning));
            string shown = ModsPaint.Elide(noteText, font, right - noteLeft + 1);
            ModsPaint.Line(ctx, font, shown, right - ModsPaint.Width(font, shown), centreY);
            right = noteLeft - GuiElement.scaled(UixBetterModsIngameLayout.VersionNoteGap);
        }
        string version = entry.RightTopText ?? "";
        if (version.Length > 0 && PickerRect(bridge, cell) is { Width: > 0 } picker)
        {
            PaintPicker(ctx, theme, look, version, picker, UixModCardLayout.TriggerPadX * s, UixModRowLayout.VersionChevronColumn * s);
            right = picker.X;
        }
        else if (version.Length > 0)
        {
            CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight, muted);
            string shown = ModsPaint.Elide(version, font, GuiElement.scaled(UixModCardLayout.VersionMaxWidth));
            right -= ModsPaint.Width(font, shown);
            ModsPaint.Line(ctx, font, shown, right, centreY);
        }
        if (hasUpdateMarker?.Invoke(entry) == true)
        {
            double size = GuiElement.scaled(UixBetterModsIngameLayout.UpdateMarker);
            right -= GuiElement.scaled(UixBetterModsIngameLayout.UpdateMarkerGap) + size;
            ModsPaint.Icon(ctx, UixIcon.AlertTriangle, right, centreY - size / 2, size, UixBetterModsStyles.ToneColor(theme, UixBetterModsTone.Warning));
        }

        // The other badges say what the note, the marker and the buttons already show on a card.
        List<(string Text, UixBadgeVariant Variant)> badges = entry.Mod?.Info is { } info ? Badges(entry).Take(info.CoreMod ? 2 : 1).ToList() : new();
        UixVisual card = Look(failed ? UixModsScreenStyles.CardErrorClass : UixModsScreenStyles.CardClass, theme);
        double x = UixModCardLayout.TextIndent(b.absPaddingX, entry.Mod?.Icon is not null, s);
        PaintTitle(ctx, theme, Name(entry), UixBetterModsIngameLayout.CardTitleSize, card.TextColor, badges, x,
            Math.Max(0, right - GuiElement.scaled(UixBetterModsIngameLayout.CardTitleGap) - x), centreY);

        IReadOnlyList<ModsPlacedButton> buttons = bridge.PlacedButtons(cell, out double rowTop, out double rowHeight);
        foreach (ModsPlacedButton p in buttons)
        {
            if (p.Button.Icon is { } icon)
            {
                PaintIconButton(ctx, theme, look, icon, ModsPaint.Rect(p.X, rowTop, p.Width, rowHeight));
            }
            else
            {
                ModsCardPatch.DrawCardButton(ctx, theme, p.Button, p.Text, p.X, rowTop, p.Width, rowHeight, UixInteractionState.Normal);
            }
        }

        string status = UixModCardLayout.FirstLine(entry.DetailText);
        if (status.Length > 0)
        {
            CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight,
                failed ? UixModsScreenStyles.ToneText(theme, UixModsTone.Danger) : muted);
            double end = UixModCardLayout.ContentRight(b.absPaddingX, b.InnerWidth, s);
            ModsPaint.Line(ctx, font, ModsPaint.Elide(status, font, end - x), x,
                UixModCardLayout.MiddleCentre(b.absPaddingY, b.OuterHeight, buttons.Count > 0 && rowTop >= 0 ? rowTop : null, s));
        }

        if (cellWarningIcon!(cell) is { } warning)
        {
            // The game's own mark (a mod made for another game version), where the game puts it: under the switch.
            double boxX = b.absPaddingX + b.InnerWidth - (UixModCardLayout.SwitchBox + 4) * s;
            elementApi!(cell).Gui.DrawSvg(warning, surface, (int)(boxX - 3 * s), (int)(2 * b.absPaddingY + 35 * s), (int)(30 * s), (int)(30 * s), null);
        }
    }

    // ---------- per frame ----------

    /// <summary>
    /// The game composes a cell in its first render, which is after <see cref="CellRenderPrefix"/>. A cell without a texture is composed
    /// here, so that its first frame already has everything that lies under the texture.
    /// </summary>
    private static bool ComposeFirst(GuiElementModCell cell, CellLook look)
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
        return look.Painted;
    }

    public static void CellRenderPrefix(GuiElementModCell __instance, ICoreClientAPI __0, float __1)
    {
        if (!Cells.TryGetValue(__instance, out CellLook? look))
        {
            return;
        }
        if (Session(ProfilesName, ProfilesOn, __0) is not { } rt)
        {
            if (look.Painted)
            {
                Unpaint(__instance, look, null);
            }
            return;
        }
        if (!look.Painted && !ComposeFirst(__instance, look))
        {
            return;
        }
        if (look.Version != MainMenuUi.Version)
        {
            look.Painted = false;
            TryPaint(__instance, look, rt.Theme);
            if (!look.Painted)
            {
                return;
            }
        }
        try
        {
            UixTheme theme = rt.Theme;
            float s = (float)ModsPaint.Scale;
            ElementBounds b = __instance.Bounds;
            float ox = (int)b.absX;
            float oy = (int)b.absY;
            int mx = __0.Input.MouseX;
            int my = __0.Input.MouseY;
            bool hovered = b.PointInside(mx, my) && b.ParentBounds?.ParentBounds is { } clip && clip.PointInside(mx, my) && !ProfilesPopupOpen();
            string cls = Failed(__instance) ? UixModsScreenStyles.CardErrorClass : __instance.On ? UixModsScreenStyles.CardClass : UixModsScreenStyles.CardOffClass;
            UixStateStyles card = UixStyleRegistry.Resolve(cls, theme);
            Draw(rt, UixVisual.Lerp(card.Normal, card.Hover, Animate(look.Hover, hovered, theme, __1, look.Shown)), ModsPaint.Rect(ox, oy, b.OuterWidth, b.OuterHeight), s);

            // A compact row shows an empty well for a mod without an icon, a card does not (its text starts at the left then).
            if (look.Row is not null || __instance.cell?.Mod?.Icon is not null)
            {
                UixRect well = look.Row is { } row ? Px(row.Icon, s) : UixModCardLayout.Icon(b.absPaddingX, b.absPaddingY, s);
                Draw(rt, Look(UixModsScreenStyles.CardIconClass, theme), Offset(well, ox, oy), s);
            }
            if (look.More.Width > 0)
            {
                UixStateStyles more = UixStyleRegistry.Resolve(UixModsScreenStyles.CardButtonIconClass, theme);
                bool hot = hovered && Inside(look.More, mx - b.absX, my - b.absY);
                Draw(rt, UixVisual.Lerp(more.Normal, more.Hover, Animate(look.MoreHover, hot, theme, __1, look.Shown)), Offset(look.More, ox, oy), s);
            }
            foreach ((UixRect rect, string className) in look.Icons)
            {
                Draw(rt, Look(className, theme), Offset(rect, ox, oy), s); // BetterMods washes the hovered one itself
            }
        }
        catch (Exception ex)
        {
            Unpaint(__instance, look, ex);
        }
    }

    public static void CellRenderPostfix(GuiElementModCell __instance, ICoreClientAPI __0, float __1)
    {
        if (!Cells.TryGetValue(__instance, out CellLook? look) || !look.Painted || Session(ProfilesName, ProfilesOn, __0) is not { } rt)
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            double s = ModsPaint.Scale;
            ElementBounds b = __instance.Bounds;
            float ox = (int)b.absX;
            float oy = (int)b.absY;
            int mx = __0.Input.MouseX;
            int my = __0.Input.MouseY;
            bool hovered = b.PointInside(mx, my) && b.ParentBounds?.ParentBounds is { } clip && clip.PointInside(mx, my) && !ProfilesPopupOpen();
            double split = UixModCardLayout.ClickSplit(b.InnerWidth, s);
            if (!__instance.On && !Failed(__instance))
            {
                Draw(rt, Look(UixModsScreenStyles.CardDimClass, theme),
                    UixModCardLayout.DimRect(ox, oy, (float)b.OuterWidth, (float)b.OuterHeight, (float)split, s), (float)s);
            }
            if (look.Picker.Width > 0)
            {
                float t = Animate(look.PickerHover, hovered && Inside(look.Picker, mx - b.absX, my - b.absY), theme, __1, look.Shown);
                if (t > 0.001f)
                {
                    UixVisual hover = UixStyleRegistry.Resolve(UixModsScreenStyles.CardVersionClass, theme).Hover;
                    Draw(rt, (hover with { BorderColor = hover.BorderColor.MultiplyAlpha(t) }).WithFill(UixColor.Transparent), Offset(look.Picker, ox, oy), (float)s);
                }
            }

            float target = __instance.On ? 1f : 0f;
            if (!look.Shown)
            {
                look.Switch.SnapTo(target);
            }
            look.Switch.AnimateTo(target, theme.Motion.Seconds(UixDuration.Normal), UixEasing.Resolve(theme.Motion.EasingStandard));
            look.Switch.Update(__1);
            bool enabled = __instance.OnMouseDownOnCellRight is not null;
            float over = Animate(look.SwitchHover, enabled && hovered && mx - b.absX > split, theme, __1, look.Shown);
            UixRect square = look.Row is { } row
                ? UixBetterModsIngameLayout.RowSwitch(row, s)
                : UixModCardLayout.Switch(b.absPaddingX, b.absPaddingY, b.InnerWidth, s);
            UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(ox + square.X, oy + square.Y, square.Width, 0f);
            if (g.Unit > 0f)
            {
                float p = Math.Clamp(look.Switch.Value, 0f, 1f);
                Draw(rt, UixLegacyStyles.SwitchTrack(theme, p, over, enabled), g.Track, g.Unit);
                Draw(rt, UixLegacyStyles.SwitchThumb(theme, p, enabled), UixLegacySwitchLayout.Thumb(g, p), g.Unit);
            }
            look.Shown = true;
        }
        catch (Exception ex)
        {
            Unpaint(__instance, look, ex);
        }
    }

    private static void Draw(UixRuntime rt, in UixVisual v, UixRect rect, float unit) => rt.Shapes.Draw(v.ToShapeStyle(rect, rt.Theme, unit), UixZ.Base);

    private static UixRect Offset(UixRect r, float x, float y) => new(r.X + x, r.Y + y, r.Width, r.Height);

    private static bool Inside(UixRect r, double x, double y) => x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom;

    /// <summary>
    /// Moves a hover animation on by one frame; its progress from 0 to 1. With <paramref name="shown"/> false (never drawn yet) it starts at
    /// its end: the filter makes all cells anew on each letter, and the one under the pointer must not fade in each time.
    /// </summary>
    private static float Animate(AnimatedValue<float> value, bool on, UixTheme theme, float dt, bool shown = true)
    {
        if (!shown)
        {
            value.SnapTo(on ? 1f : 0f);
        }
        value.AnimateTo(on ? 1f : 0f, theme.Motion.Seconds(UixDuration.Fast), UixEasing.Resolve(theme.Motion.EasingStandard));
        value.Update(dt);
        return Math.Clamp(value.Value, 0f, 1f);
    }

    /// <summary>Drops our texture, so that the game bakes the cell again as BetterMods draws it.</summary>
    private static void Unpaint(GuiElementModCell cell, CellLook look, Exception? ex)
    {
        look.Painted = false;
        if (ex is not null)
        {
            Fail(ProfilesName, ex);
        }
        cellTexture!(cell)?.Dispose();
    }

    private static void ResetCells()
    {
        Cells.Clear();
        cellBridge = null;
        composeCell = null;
    }
}
