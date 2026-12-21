using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;
using Vintagestory.Common;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// The mod manager layout's rows (<see cref="ModManagerLayout.RowMode"/>; <see cref="UixModRowLayout"/>): a 52 px row instead of
/// BetterMods' card. Icon in the <c>mods.card.icon</c> well, the name with its type / Core / update badges (<c>badge.*</c>) over
/// "author - description" (<c>mods.note</c>; a failed mod's error in the danger tone), the overflow "more" button (<c>mods.cardbutton.icon</c>, like BetterMods' icon buttons left of it; BetterMods'
/// card actions in <see cref="ModsRowMenu"/>), the version picker (<c>mods.card.version</c>, BetterMods' own picker) or label, the
/// switch in vanilla's on/off column. The cell, its on/off zone and BetterMods' handlers stay; a row's left clicks are routed to its
/// menu / version trigger here.
/// </summary>
internal static partial class ModsCardPatch
{
    /// <summary><c>GuiElementModCell.UpdateCellHeight</c> POSTFIX after <c>bettermods</c>: the row height while rows are on.</summary>
    public static void UpdateCellHeightPostfix(GuiElementModCell __instance)
    {
        if (!ModManagerLayout.RowMode || !paints.TryGetValue(__instance, out _) || !ModsScreenState.Active(ModManagerLayout.Part))
        {
            return;
        }
        try
        {
            __instance.Bounds.fixedHeight = UixModRowLayout.CellFixedHeight(__instance.Bounds.fixedPaddingY);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ModManagerLayout.Part, ex);
        }
    }

    /// <summary>
    /// <c>ModCellLayout.TryGetVersionZone</c> POSTFIX: a row's version trigger, so BetterMods' picker hangs off it (best effort: if the
    /// JIT inlined the method into a caller, the picker opens at BetterMods' own zone instead).
    /// </summary>
    public static void VersionZonePostfix(GuiElementModCell __0, ref bool __result, ref double __1, ref double __2, ref double __3, ref double __4)
    {
        try
        {
            if (__0 is null || !paints.TryGetValue(__0, out CellPaint? paint) || !paint.Row || !paint.Picker || !ModManagerLayout.RowMode)
            {
                return;
            }
            double s = ModsPaint.Scale;
            ElementBounds b = __0.Bounds;
            __1 = b.absX + paint.VersionRect.X * s;
            __2 = b.absY + paint.VersionRect.Y * s;
            __3 = paint.VersionRect.Width * s;
            __4 = paint.VersionRect.Height * s;
            __result = true;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ModManagerLayout.Part, ex);
        }
    }

    private static void RepaintRow(GuiElementModCell cell, CellPaint paint, BetterModsBridge bridge, UixRuntime rt)
    {
        ICoreClientAPI capi = elementApi!(cell);
        UixTheme theme = rt.Theme;
        ElementBounds b = cell.Bounds;
        b.CalcWorldBounds();
        int w = b.OuterWidthInt;
        int h = b.OuterHeightInt;
        if (w <= 0 || h <= 0)
        {
            return;
        }
        double s = ModsPaint.Scale;
        paint.Tips.Clear();
        UixModRowParts parts = UixModRowLayout.Compute(b.OuterWidth / s, b.OuterHeight / s, b.fixedPaddingX);
        paint.Icons.Clear();
        ModCellEntry entry = cell.cell;
        ModContainer? mod = entry?.Mod;
        ModInfo? info = mod?.Info;
        bool failed = info is null || mod!.Error.HasValue;
        UixStateStyles card = UixStyleRegistry.Resolve(failed ? UixModsScreenStyles.CardErrorClass : UixModsScreenStyles.CardClass, theme);
        UixVisual note = UixStyleRegistry.Resolve(UixModsScreenStyles.NoteClass, theme).Normal;

        IReadOnlyList<ModsCardButton> all = entry is null ? Array.Empty<ModsCardButton>() : bridge.Buttons(entry);
        // Icon buttons (BetterMods' diagnostics toggle) stay on the row left of the "more" button, in add order (the first nearest it);
        // every other framed button goes into the "more" menu, bare labels become badges.
        bool iconsOn = ModsScreenState.Active(BetterModsIconButtons.Part);
        List<ModsCardButton> icons = iconsOn ? all.Where(x => x.IsIcon).ToList() : new List<ModsCardButton>();
        List<ModsCardButton> buttons = iconsOn ? all.Where(x => !x.IsIcon).ToList() : all.ToList();
        parts = UixModRowLayout.WithIconButtons(parts, icons.Count);
        IReadOnlyList<int> menu = UixModCardActions.MenuEntries(buttons.Select(x => x.Label).ToList(), buttons.Select(x => x.IsFramed).ToList(),
            buttons.Select(x => x.ActionKind).ToList());
        string? update = buttons.Select(x => UixModCardActions.UpdateVersion(x.UpdateVersion, x.Label)).FirstOrDefault(v => v is not null);
        bool updating = buttons.Any(x => UixModCardActions.IsUpdating(x.ActionKind, x.Busy, x.Label));

        using var surface = new ImageSurface(Format.Argb32, w, h);
        using var ctx = new Context(surface);
        UixRect icon = parts.Icon;
        if (mod?.Icon is not null)
        {
            bridge.DrawIcon(surface, mod.Icon, (int)UixPixel.RoundHalfUp(icon.X * s), (int)UixPixel.RoundHalfUp(icon.Y * s), (int)(icon.Width * s), (int)(icon.Height * s));
        }

        // Title line: the name, then the badges as far as they fit (the name gives way down to a third of the text column).
        var badges = new List<(string Text, UixBadgeVariant Variant)>();
        if (info is not null)
        {
            badges.Add((TypeLabel(info.Type), UixBadgeVariant.Secondary));
            if (info.CoreMod)
            {
                badges.Add((MainMenuUi.Text("betteruix:modsscreen-badge-core", UixModManagerText.CoreBadge), UixBadgeVariant.Info));
            }
        }
        if (update is not null)
        {
            badges.Add((string.Format(MainMenuUi.Text("betteruix:modsscreen-badge-update", UixModManagerText.UpdateBadge), update), UixBadgeVariant.Success));
        }
        else if (updating)
        {
            badges.Add((MainMenuUi.Text("betteruix:modsscreen-badge-updating", UixModManagerText.UpdatingBadge), UixBadgeVariant.Info));
        }
        CairoFont badgeFont = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.ButtonWeight, UixColor.White);
        double gap = UixModRowLayout.BadgeGap * s;
        double[] badgeWidths = badges.Select(x => UixModRowLayout.BadgeWidth(ModsPaint.Width(badgeFont, x.Text) / s) * s).ToArray();
        double textX = parts.Text.X * s;
        double textW = parts.Text.Width * s;
        double badgesW = badgeWidths.Sum(x => x + gap);
        CairoFont titleFont = ModsPaint.Font(theme, theme.Typography.Sizes.Base, theme.Typography.HeadingWeight, card.Normal.TextColor);
        string name = info?.Name ?? entry?.Title ?? "";
        string shownName = ModsPaint.Elide(name, titleFont, Math.Max(textW / 3, textW - badgesW), out bool nameCut);
        double titleY = parts.TitleCentreY * s;
        ModsPaint.Line(ctx, titleFont, shownName, textX, titleY);
        if (nameCut)
        {
            paint.Tips.AddLine(titleFont, shownName, textX, titleY, name);
        }
        double bx = textX + ModsPaint.Width(titleFont, shownName) + gap;
        double bh = UixModRowLayout.BadgeHeight * s;
        for (int i = 0; i < badges.Count; i++)
        {
            if (bx + badgeWidths[i] > textX + textW)
            {
                break;
            }
            UixVisual v = UixStyleRegistry.Resolve(UixFeedbackStyles.BadgeClass(badges[i].Variant), theme).Normal;
            ModsPaint.Fill(ctx, v, bx, titleY - bh / 2, badgeWidths[i], bh);
            CairoFont f = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.ButtonWeight, v.TextColor.MultiplyAlpha(Math.Clamp(v.Opacity, 0f, 1f)));
            ModsPaint.LineCentred(ctx, f, badges[i].Text, bx, titleY - bh / 2, badgeWidths[i], bh);
            bx += badgeWidths[i] + gap;
        }

        // Second line: "author - description", or a failed mod's reason.
        string sub = failed
            ? UixModCardLayout.FirstLine(entry?.DetailText)
            : UixModCardLayout.MiddleLine(info!.Authors, info.Description);
        UixColor subColor = failed ? UixModsScreenStyles.ToneText(theme, UixModsTone.Danger) : note.TextColor;
        CairoFont subFont = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight, subColor);
        string shownSub = ModsPaint.Elide(sub, subFont, textW, out bool subCut);
        ModsPaint.Line(ctx, subFont, shownSub, textX, parts.SubCentreY * s);
        if (subCut)
        {
            paint.Tips.AddLine(subFont, shownSub, textX, parts.SubCentreY * s, sub);
        }

        // The overflow "more" button: three dots (its frame and hover are drawn per frame under the texture, RenderRowUnder). The same
        // class as the icon buttons beside it (mods.cardbutton.icon), so they read as siblings.
        if (menu.Count > 0)
        {
            UixVisual more = UixStyleRegistry.Resolve(UixModsScreenStyles.CardButtonIconClass, theme).Normal;
            UixRect m = parts.Menu;
            double cx = (m.X + m.Width / 2) * s;
            double cy = (m.Y + m.Height / 2) * s;
            UixColor dots = more.TextColor.MultiplyAlpha(Math.Clamp(more.Opacity, 0f, 1f));
            ctx.SetSourceRGBA(dots.R, dots.G, dots.B, dots.A);
            foreach (double dx in new[] { -5.0, 0.0, 5.0 })
            {
                ctx.NewSubPath();
                ctx.Arc(cx + dx * s, cy, 1.6 * s, 0, 2 * Math.PI);
            }
            ctx.Fill();
        }

        // Icon buttons: the glyph (mods.cardbutton.icon / .off, slash); the frame per frame UNDER it (RenderIconHovers); hover text in our tooltip.
        for (int i = 0; i < icons.Count; i++)
        {
            UixRect r = UixModRowLayout.IconButton(parts, i);
            UixRect px = ModsPaint.Rect(r.X * s, r.Y * s, r.Width * s, r.Height * s);
            BetterModsIconButtons.DrawGlyph(ctx, theme, icons[i].Icon!.Value, px, (float)s);
            paint.Icons.Add(new IconButtonPaint(r, icons[i]));
            if (icons[i].Tooltip is { } tip && BetterModsIconButtons.OwnsButtonTooltips)
            {
                paint.Tips.Add(px.X, px.Y, px.Width, px.Height, tip);
            }
        }

        // Version: BetterMods' picker trigger (mods.card.version + chevron) or a plain label.
        string version = entry?.RightTopText ?? "";
        bool picker = entry is not null && bridge.HasVersionPicker(entry);
        UixRect trigger = default;
        if (version.Length > 0 && version != "--")
        {
            string label = char.IsDigit(version[0]) ? "v" + version : version;
            UixVisual vv = UixStyleRegistry.Resolve(UixModsScreenStyles.CardVersionClass, theme).Normal;
            CairoFont vf = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight, picker ? vv.TextColor : note.TextColor);
            double room = (UixModRowLayout.VersionWidth - 2 * UixModRowLayout.VersionPadX - (picker ? UixModRowLayout.VersionChevronColumn : 0)) * s;
            string shown = ModsPaint.Elide(label, vf, room, out bool versionCut);
            trigger = UixModRowLayout.VersionTrigger(parts.Version, ModsPaint.Width(vf, shown) / s, picker);
            double tx = trigger.X * s;
            double ty = trigger.Y * s;
            if (picker)
            {
                ModsPaint.Fill(ctx, vv, tx, ty, trigger.Width * s, trigger.Height * s);
                ModsPaint.Line(ctx, vf, shown, tx + UixModRowLayout.VersionPadX * s, ty + trigger.Height * s / 2);
                if (versionCut)
                {
                    paint.Tips.AddLine(vf, shown, tx + UixModRowLayout.VersionPadX * s, ty + trigger.Height * s / 2, label);
                }
                double chevronX = (trigger.Right - UixModRowLayout.VersionPadX - UixModRowLayout.VersionChevronColumn / 2 + 2) * s;
                ModsPaint.Chevron(ctx, chevronX, ty + trigger.Height * s / 2, 8 * s, note.TextColor);
            }
            else
            {
                double vx = (trigger.Right - UixModRowLayout.VersionPadX) * s - ModsPaint.Width(vf, shown);
                ModsPaint.Line(ctx, vf, shown, vx, ty + trigger.Height * s / 2);
                if (versionCut)
                {
                    paint.Tips.AddLine(vf, shown, vx, ty + trigger.Height * s / 2, label);
                }
            }
        }

        capi.Gui.LoadOrUpdateCairoTexture(surface, true, ref cellTexture!(cell));
        ModsPaint.UploadBlank(capi, ref leftHighlight!(cell));
        ModsPaint.UploadBlank(capi, ref rightHighlight!(cell));
        ModsPaint.UploadBlank(capi, ref switchOn!(cell));
        paint.Row = true;
        paint.Parts = parts;
        paint.Menu = menu.Select(i => buttons[i]).ToList();
        paint.VersionRect = trigger;
        paint.Picker = picker && trigger.Width > 0;
        paint.Painted = true;
        paint.Runtime = true;
        paint.Version = MainMenuUi.Version;
    }

    /// <summary>The mod type badge, in the words of the type chips and of the Theme setting.</summary>
    private static string TypeLabel(EnumModType type) => type switch
    {
        EnumModType.Code => MainMenuUi.Text("betteruix:modsscreen-chip-code", "Code"),
        EnumModType.Content => MainMenuUi.Text("betteruix:modsscreen-chip-content", "Content"),
        EnumModType.Theme => MainMenuUi.Text("betteruix:setting-name-theme", "Theme"),
        _ => type.ToString(),
    };

    /// <summary>
    /// Per frame, under the row texture: the icon well and the "more" button's frame (<c>mods.cardbutton.icon</c>, like the icon buttons
    /// beside it: Normal at rest, blended to Hover).
    /// </summary>
    private static void RenderRowUnder(GuiElementModCell cell, CellPaint paint, UixModRowParts parts, UixRuntime rt, float dt)
    {
        UixTheme theme = rt.Theme;
        float s = (float)ModsPaint.Scale;
        ElementBounds b = cell.Bounds;
        float ox = (int)b.absX;
        float oy = (int)b.absY;
        UixVisual well = UixStyleRegistry.Resolve(UixModsScreenStyles.CardIconClass, theme).Normal;
        rt.Shapes.Draw(well.ToShapeStyle(Scaled(parts.Icon, ox, oy, s), theme, s), UixZ.Base);
        if (paint.Menu.Count == 0)
        {
            return;
        }
        ICoreClientAPI api = elementApi!(cell);
        UixMotion motion = theme.Motion;
        bool hot = Over(cell, parts.Menu, api) && !ModManagerLayout.MenuCoversRows;
        paint.MenuHover.AnimateTo(hot ? 1f : 0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        paint.MenuHover.Update(dt);
        float t = Math.Clamp(paint.MenuHover.Value, 0f, 1f);
        UixStateStyles more = UixStyleRegistry.Resolve(UixModsScreenStyles.CardButtonIconClass, theme);
        UixVisual v = UixVisual.Lerp(more.Normal, more.Hover, t);
        rt.Shapes.Draw(v.ToShapeStyle(Scaled(parts.Menu, ox, oy, s), theme, s), UixZ.Base);
    }

    /// <summary>Per frame, over the row texture: the version picker's hover border.</summary>
    private static void RenderRowOver(GuiElementModCell cell, CellPaint paint, UixModRowParts parts, UixRuntime rt, float dt)
    {
        if (!paint.Picker)
        {
            return;
        }
        UixTheme theme = rt.Theme;
        float s = (float)ModsPaint.Scale;
        ElementBounds b = cell.Bounds;
        ICoreClientAPI api = elementApi!(cell);
        UixMotion motion = theme.Motion;
        // ST-03: hover tests the same >= 24 hit as the click (OnRowLeft); the ring stays on the drawn trigger.
        bool hot = Over(cell, UixModRowLayout.VersionHit(paint.VersionRect, parts.Version), api) && !ModManagerLayout.MenuCoversRows;
        paint.VersionHover.AnimateTo(hot ? 1f : 0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        paint.VersionHover.Update(dt);
        float t = Math.Clamp(paint.VersionHover.Value, 0f, 1f);
        if (t > 0.001f)
        {
            UixVisual hover = UixStyleRegistry.Resolve(UixModsScreenStyles.CardVersionClass, theme).Hover;
            UixVisual ring = (hover with { BorderColor = hover.BorderColor.MultiplyAlpha(t) }).WithFill(UixColor.Transparent);
            rt.Shapes.Draw(ring.ToShapeStyle(Scaled(paint.VersionRect, (int)b.absX, (int)b.absY, s), theme, s), UixZ.Base);
        }
    }

    /// <summary>The switch square of a row: <see cref="UixModCardLayout.SwitchScale"/> of the base square, centred in the switch column.</summary>
    private static UixRect RowSwitchSquare(UixModRowParts parts, double s)
    {
        double side = UixModCardLayout.SwitchSquare * UixModCardLayout.SwitchScale * s;
        UixRect col = parts.Switch;
        return ModsPaint.Rect(col.CenterX * s - side / 2, col.CenterY * s - side / 2, side, side);
    }

    /// <summary>
    /// A row's left click (vanilla: left of the on/off column): the "more" button opens the row menu, the version trigger BetterMods'
    /// picker; anything else does nothing (vanilla's left handler is an empty stub). Cards keep BetterMods' handler.
    /// </summary>
    private static void OnRowLeft(GuiElementModCell cell, int index, Action<int>? previous)
    {
        if (!paints.TryGetValue(cell, out CellPaint? paint) || !paint.Row || !paint.Painted || !ModManagerLayout.RowMode
            || paint.Parts is not { } parts || ModsScreenState.Bridge is not { } bridge)
        {
            previous?.Invoke(index);
            return;
        }
        try
        {
            if (ModManagerLayout.MenuCoversRows || bridge.ClickConsumed)
            {
                return;
            }
            ICoreClientAPI api = elementApi!(cell);
            foreach (IconButtonPaint icon in paint.Icons)
            {
                if (Over(cell, icon.Rect, api))
                {
                    // BetterMods' own action (it defers its rebuild itself); a button that cannot act consumes the click.
                    if (icon.Button.Clickable)
                    {
                        icon.Button.OnClick?.Invoke();
                    }
                    return;
                }
            }
            if (paint.Menu.Count > 0 && Over(cell, parts.Menu, api))
            {
                float s = (float)ModsPaint.Scale;
                ModManagerLayout.OpenRowMenu(Scaled(parts.Menu, (int)cell.Bounds.absX, (int)cell.Bounds.absY, s), paint.Menu);
                return;
            }
            if (paint.Picker && Over(cell, UixModRowLayout.VersionHit(paint.VersionRect, parts.Version), api) && ModsScreenState.Screen is { } screen)
            {
                bridge.OpenVersionMenu(screen, cell);
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ModManagerLayout.Part, ex);
        }
    }

    private static bool Over(GuiElementModCell cell, UixRect local, ICoreClientAPI api)
    {
        double s = ModsPaint.Scale;
        double x = (api.Input.MouseX - cell.Bounds.absX) / s;
        double y = (api.Input.MouseY - cell.Bounds.absY) / s;
        return local.Width > 0 && x >= local.X && x < local.Right && y >= local.Y && y < local.Bottom
            && cell.Bounds.ParentBounds?.ParentBounds is { } clip && clip.PointInside(api.Input.MouseX, api.Input.MouseY);
    }

    private static UixRect Scaled(UixRect r, float ox, float oy, float s) => new(ox + r.X * s, oy + r.Y * s, r.Width * s, r.Height * s);
}
